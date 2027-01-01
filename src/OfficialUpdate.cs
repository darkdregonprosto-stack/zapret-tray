using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.IO.Compression;

partial class Tray {
 class OfficialRelease {public string Tag,Url;}
 static string JsonString(string json,string key){
  string pattern="\""+Regex.Escape(key)+"\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"";
  var m=Regex.Match(json,pattern);
  if(!m.Success)throw new IOException("GitHub response is missing "+key+".");
  return Regex.Unescape(m.Groups[1].Value);
 }
 static string OfficialLatest(){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  var req=(HttpWebRequest)WebRequest.Create("https://api.github.com/repos/bol-van/zapret/releases/latest");
  req.Timeout=20000;req.UserAgent="ZapretTray/0.1.0";req.Accept="application/vnd.github+json";
  using(var response=(HttpWebResponse)req.GetResponse())
  using(var reader=new StreamReader(response.GetResponseStream(),Encoding.UTF8)){
   string json=reader.ReadToEnd(),tag=JsonString(json,"tag_name"),url=JsonString(json,"tarball_url");
   if(!Regex.IsMatch(tag,@"\Av[0-9]+(?:\.[0-9]+)*\z")||!url.StartsWith("https://api.github.com/repos/bol-van/zapret/"))
    throw new IOException("Unexpected latest release response.");
   return tag+"|"+url;
  }
 }
 static string DownloadOfficial(string tag,string url){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ZapretTray","official");
  Directory.CreateDirectory(home);
  string final=Path.Combine(home,tag);
  if(Directory.Exists(final)&&Directory.GetFiles(final,"zapret-winws*.bat",SearchOption.AllDirectories).Length>0)return FindOfficialBatch(final);
  string temp=Path.Combine(home,tag+"-"+Guid.NewGuid().ToString("N"));
  string archive=temp+".tar.gz";Directory.CreateDirectory(temp);
  try{
   var req=(HttpWebRequest)WebRequest.Create(url);req.Timeout=30000;req.ReadWriteTimeout=30000;req.UserAgent="ZapretTray/0.1.0";
   using(var response=(HttpWebResponse)req.GetResponse())
   using(var input=response.GetResponseStream())
   using(var output=File.Create(archive)){
    byte[] buffer=new byte[65536];int count;long total=0;
    while((count=input.Read(buffer,0,buffer.Length))>0){total+=count;if(total>1500000000L)throw new IOException("Archive exceeds 1.5 GB.");output.Write(buffer,0,count);}
   }
   ExtractTarGzip(archive,temp);
   string stage=Path.Combine(home,tag+".new-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(stage);
   foreach(string item in Directory.GetFileSystemEntries(temp)){
    if(item==archive)continue;
    CopyTree(item,Path.Combine(stage,Path.GetFileName(item)));
   }
   if(Directory.Exists(final))Directory.Move(final,final+".previous-"+DateTime.Now.ToString("yyyyMMddHHmmss"));
   Directory.Move(stage,final);
   return FindOfficialBatch(final);
  }finally{try{if(File.Exists(archive))File.Delete(archive);if(Directory.Exists(temp))Directory.Delete(temp,true);}catch{}}
 }
 static string FindOfficialBatch(string root){
  var files=Directory.GetFiles(root,"zapret-winws*.bat",SearchOption.AllDirectories);
  if(files.Length==0)throw new IOException("Official Windows strategy batch files were not found in the release archive.");
  return files.OrderBy(x=>x.Length).First();
 }
 static void CopyTree(string source,string target){
  if(File.Exists(source)){File.Copy(source,target);return;}
  Directory.CreateDirectory(target);
  foreach(string f in Directory.GetFiles(source))File.Copy(f,Path.Combine(target,Path.GetFileName(f)));
  foreach(string d in Directory.GetDirectories(source))CopyTree(d,Path.Combine(target,Path.GetFileName(d)));
 }
 static void ExtractTarGzip(string path,string target){
  using(var file=File.OpenRead(path))using(var gzip=new GZipStream(file,CompressionMode.Decompress))using(var reader=new BinaryReader(gzip)){
   while(true){
    byte[] h=reader.ReadBytes(512);if(h.Length==0||h.Length!=512||h.All(x=>x==0))break;
    string name=Ascii(h,0,100),prefix=Ascii(h,345,155);if(prefix!="")name=prefix+"/"+name;
    char type=(char)h[156];string raw=Ascii(h,124,12).Trim('\0',' ');long size=raw==""?0:Convert.ToInt64(raw,8);
    name=name.Replace('\\','/');if(name.StartsWith("/")||Regex.IsMatch(name,@"(^|/)\.\.(/|$)"))throw new IOException("Unsafe path in archive.");
    string full=Path.GetFullPath(Path.Combine(target,name.Replace('/',Path.DirectorySeparatorChar)));
    if(!full.StartsWith(Path.GetFullPath(target)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException("Invalid archive path.");
    if(type=='5')Directory.CreateDirectory(full);
    else if(type=='0'||type=='\0'){
     Directory.CreateDirectory(Path.GetDirectoryName(full));
     using(var dest=File.Create(full)){long left=size;byte[] b=new byte[65536];while(left>0){int n=gzip.Read(b,0,(int)Math.Min(left,b.Length));if(n<=0)throw new IOException("Truncated archive.");dest.Write(b,0,n);left-=n;}}
    }else if(size>0){long left=size;byte[] b=new byte[8192];while(left>0){int n=gzip.Read(b,0,(int)Math.Min(left,b.Length));if(n<=0)throw new IOException("Truncated archive.");left-=n;}}
    int pad=(int)((512-size%512)%512);if(pad>0){byte[] skip=new byte[pad];int got=0;while(got<pad){int n=gzip.Read(skip,got,pad-got);if(n<=0)throw new IOException("Truncated archive.");got+=n;}}
   }
  }
 }
 static string Ascii(byte[] data,int offset,int length){int n=0;while(n<length&&data[offset+n]!=0)n++;return Encoding.ASCII.GetString(data,offset,n);}
 async void InstallOfficial(){
  if(busy)return;
  busy=true;footer.Text="Checking the latest official Zapret release…";
  try{
   string[] release=(await Task.Run(()=>OfficialLatest())).Split('|');
   if(MessageBox.Show(this,"Download and extract official Zapret "+release[0]+"? The panel will select its Windows strategy folder.","Official Zapret update",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
   footer.Text="Downloading and extracting "+release[0]+"…";
   string batch=await Task.Run(()=>DownloadOfficial(release[0],release[1]));
   string dir=Path.GetDirectoryName(batch);
   SwitchInstallation(dir);
   MessageBox.Show(this,"Zapret "+release[0]+" is downloaded and selected.\r\nReview the official Windows strategy batch in the selected installation before installing its service.","Zapret Tray",MessageBoxButtons.OK,MessageBoxIcon.Information);
  }catch(Exception e){MessageBox.Show(this,"Official Zapret download failed.\r\n"+e.Message,"Zapret Tray",MessageBoxButtons.OK,MessageBoxIcon.Error);}
  finally{busy=false;UpdateState();}
 }
}
