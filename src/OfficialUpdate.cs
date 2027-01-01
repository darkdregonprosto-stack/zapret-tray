using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

partial class Tray {
 const string Project="Flowseal/zapret-discord-youtube";
 public class Release {
  public string tag_name {get;set;}
  public Asset[] assets {get;set;}
 }
 public class Asset {
  public string name {get;set;}
  public string digest {get;set;}
  public long size {get;set;}
 }
 static string LocalVersion(){
  var match=Regex.Match(File.ReadAllText(root+"service.bat"),@"(?im)LOCAL_VERSION=v?([0-9]+(?:\.[0-9]+){1,3})");
  return match.Success?match.Groups[1].Value:Tr("не определена","unknown");
 }
 static HttpWebResponse Connect(string url){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  var req=(HttpWebRequest)WebRequest.Create(url);
  req.UserAgent="ZapretTray";req.Timeout=30000;req.ReadWriteTimeout=30000;
  return (HttpWebResponse)req.GetResponse();
 }
 static Release Latest(){
  using(var response=Connect("https://api.github.com/repos/"+Project+"/releases/latest"))
  using(var reader=new StreamReader(response.GetResponseStream())){
   var release=new JavaScriptSerializer().Deserialize<Release>(reader.ReadToEnd());
   if(release==null||!Regex.IsMatch(release.tag_name??"", @"\Av?\d+(\.\d+){1,3}\z")||release.assets==null)
    throw new IOException(Tr("GitHub вернул неизвестный формат релиза.","Unexpected GitHub release format."));
   return release;
  }
 }
 static string InstallZip(Release release,string parent){
  string name="zapret-discord-youtube-"+release.tag_name.TrimStart('v');
  var asset=release.assets.SingleOrDefault(a=>a.name==name+".zip");
  if(asset==null||asset.size<=0||asset.size>134217728||!Regex.IsMatch(asset.digest??"",@"^sha256:[a-f0-9]{64}$"))
   throw new IOException(Tr("В релизе отсутствует подходящий ZIP с контрольной суммой.","The release has no matching ZIP with a checksum."));
  string id=Guid.NewGuid().ToString("N");
  string stage=Path.Combine(parent,".zapret-stage-"+id);
  string dest=Path.Combine(parent,name);
  if(Directory.Exists(dest))dest+="-"+id.Substring(0,8);
  Directory.CreateDirectory(stage);
  try{
   string archive=Path.Combine(stage,"download.zip");
   using(var res=Connect("https://github.com/"+Project+"/releases/download/"+release.tag_name+"/"+asset.name))
   using(var stream=res.GetResponseStream())
   using(var file=new FileStream(archive,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)){
    byte[] buffer=new byte[65536];int n;
    while((n=stream.Read(buffer,0,buffer.Length))>0){
     if(file.Position+n>asset.size)throw new IOException(Tr("Размер архива превышает заявленный.","The archive exceeds the expected size."));
     file.Write(buffer,0,n);
    }
    file.Position=0;
    using(var sha=SHA256.Create()){
     string actual=BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant();
     if(file.Length!=asset.size||"sha256:"+actual!=asset.digest)throw new IOException(Tr("Проверка архива по SHA-256 завершилась ошибкой.","Archive SHA-256 verification failed."));
    }
   }
   string unpack=Path.Combine(stage,"files");
   using(var zip=ZipFile.OpenRead(archive)){
    if(zip.Entries.Count>10000||zip.Entries.Sum(e=>e.Length)>536870912L)throw new IOException(Tr("Превышен размер распаковки.","The archive exceeds extraction limits."));
    foreach(var e in zip.Entries)
     if(e.FullName.Contains(":")||e.FullName.Replace('\\','/').Split('/').Contains("..")||Path.IsPathRooted(e.FullName))
      throw new IOException(Tr("Некорректный путь в ZIP.","Invalid path in ZIP."));
    zip.ExtractToDirectory(unpack);
   }
   string folder=Path.Combine(unpack,name);
   if(!ValidRoot(folder))folder=unpack;
   if(!ValidRoot(folder)||!Directory.GetFiles(folder,"general*.bat").Any()||
      !Directory.GetFiles(Path.Combine(folder,"bin"),"winws*.exe").Any())
    throw new IOException(Tr("В ZIP отсутствуют необходимые файлы Windows-сборки.","The ZIP is missing required Windows files."));
   Directory.Move(folder,dest);
   return dest+Path.DirectorySeparatorChar;
  }finally{
   try{Directory.Delete(stage,true);}catch(IOException){}catch(UnauthorizedAccessException){}
  }
 }
 async void InstallOfficial(){await CheckFlowseal(true);}
 async Task CheckFlowseal(bool install){
  if(busy)return;
  busy=true;
  foreach(Control c in Controls)if(c is Button||c==profile)c.Enabled=false;
  toggle.Enabled=quit.Enabled=false;
  string result=Tr("Обновление отменено.","Update canceled.");
  try{
   string local=LocalVersion();
   footer.Text=Tr("Flowseal · установлена ","Flowseal · installed ")+local+Tr(" · проверка GitHub…"," · checking GitHub…");
   var release=await Task.Run(()=>Latest());
   string latest=release.tag_name.TrimStart('v');
   string comparison=Tr("Flowseal · установлена ","Flowseal · installed ")+local+Tr(" · доступна "," · available ")+latest;
   Version current;
   bool knownVersion=Version.TryParse(local,out current);
   if(knownVersion&&current>=new Version(latest)){
    result=current.Equals(new Version(latest))?Tr("Flowseal · установлена последняя версия ","Flowseal · already up to date · ")+local+".":comparison+Tr(". Понижение версии пропущено.",". Downgrade skipped.");
    return;
   }
   if(!install){result=comparison+Tr(". Нажмите «Обновить Zapret».",". Click Update Zapret.");return;}
   if(MessageBox.Show(this,comparison+Tr("\r\nСкачать ZIP со стратегиями и выбрать новую папку?","\r\nDownload the strategy ZIP and switch to the new folder?"),Tr("Обновить Zapret","Update Zapret"),MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   footer.Text="Flowseal · "+local+" → "+latest+Tr(" · загрузка и проверка ZIP…"," · downloading and verifying ZIP…");
   string parent=Directory.GetParent(root.TrimEnd('\\')).FullName;
   string path=await Task.Run(()=>InstallZip(release,parent));
   SwitchInstallation(path);
   result=Tr("Выбрана сборка Flowseal ","Selected Flowseal ")+latest+". "+(active?Tr("Работает прежняя служба. Для перехода переустановите её.","The previous service is active. Reinstall it to switch."):Tr("Папка выбрана.","Folder selected."));
   if(!Compatible())result+=Tr(" Управление через штатный Service."," Use the original Service menu.");
  }catch(Exception e){
   result=Tr("Обновление Flowseal завершилось ошибкой.","Flowseal update failed.");
   MessageBox.Show(this,result+"\r\n"+e.Message,"Zapret Tray");
  }finally{
   busy=false;
   foreach(Control c in Controls)if(c is Button||c==profile)c.Enabled=true;
   quit.Enabled=true;UpdateState();Note(result);
  }
 }
}
