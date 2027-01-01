using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;

partial class Tray {
 const string HostsUrl="https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/refs/heads/main/.service/hosts";
 const string Legacy="# --- Zapret hosts ---";
 const string BeginBlock="# BEGIN ZapretTray Flowseal ";
 const string EndBlock="# END ZapretTray Flowseal";
 static string DownloadHosts(){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  var req=(HttpWebRequest)WebRequest.Create(HostsUrl+"?t="+DateTime.UtcNow.Ticks);
  req.AllowAutoRedirect=false;req.Timeout=15000;req.ReadWriteTimeout=15000;req.UserAgent="ZapretTray/2.0";
  using(var resp=(HttpWebResponse)req.GetResponse()){
   if(resp.StatusCode!=HttpStatusCode.OK)throw new IOException(Tr("Сервер не вернул список hosts.","The server did not return the hosts list."));
   using(var src=resp.GetResponseStream())using(var buffer=new MemoryStream()){
    byte[] bytes=new byte[4096];int n;
    while((n=src.Read(bytes,0,bytes.Length))>0){
     if(buffer.Length+n>131072)throw new IOException(Tr("Список hosts слишком большой.","The hosts list is too large."));
     buffer.Write(bytes,0,n);
    }
    if(resp.ContentLength>=0&&buffer.Length!=resp.ContentLength)throw new IOException(Tr("Список загружен не полностью.","The download is incomplete."));
    return new UTF8Encoding(false,true).GetString(buffer.ToArray()).TrimStart('\ufeff');
   }
  }
 }
 static bool AllowedHost(string host){
  return Regex.IsMatch(host,@"\A(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)*(?:discord\.com|discordapp\.(?:com|net)|telegram\.(?:org|me|dog|space)|t\.me|tg\.dev|telesco\.pe)\z");
 }
 static bool ValidAddress(string ip){
  IPAddress addr;
  if(!IPAddress.TryParse(ip,out addr)||addr.ToString()!=ip)return false;
  byte[] a=addr.GetAddressBytes();
  if(a.Length==16)return (a[0]&224)==32 && !ip.StartsWith("2001:db8:") && !ip.StartsWith("2002:");
  return a[0]!=0&&a[0]!=10&&a[0]!=127&&a[0]<224&&!(a[0]==169&&a[1]==254)&&!(a[0]==172&&a[1]>=16&&a[1]<=31)&&!(a[0]==192&&a[1]==168)&&!(a[0]==100&&a[1]>=64&&a[1]<=127);
 }
 static List<string> ParseHosts(string source){
  var rows=new List<string>();var names=new HashSet<string>();
  foreach(string line in source.Split('\n')){
   string s=line.Split('#')[0].Trim();if(s=="")continue;
   var parts=Regex.Split(s,@"[ \t]+");
   if(parts.Length!=2||!AllowedHost(parts[1])||!ValidAddress(parts[0]))throw new IOException(Tr("Неожиданная запись в списке Flowseal. Обновление отменено.","Unexpected Flowseal entry. Update canceled."));
   names.Add(parts[1]);rows.Add(parts[0]+" "+parts[1]);
  }
  if(!names.Contains("discord.com")||!names.Contains("api.telegram.org")||!names.Contains("cdn.discordapp.com")||names.Count<30)
   throw new IOException(Tr("Список Flowseal неполный или изменился. Файл hosts не изменён.","The Flowseal list is incomplete or has changed. The hosts file was preserved."));
  return rows.Distinct().ToList();
 }
 static string Digest(string s){
  using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.ASCII.GetBytes(s.Replace("\r\n","\n")))).Replace("-","");
 }
 static byte[] MergeHosts(byte[] original,List<string> rows,out int skipped){
  Encoding enc=Encoding.GetEncoding(28591);
  string s=enc.GetString(original);
  if(s.Contains("\0"))throw new IOException(Tr("Неподдерживаемая кодировка hosts.","Unsupported hosts file encoding."));
  string bom=s.StartsWith("\u00ef\u00bb\u00bf",StringComparison.Ordinal)?s.Substring(0,3):"";
  s=s.Substring(bom.Length);
  string nl=s.Contains("\r\n")||!s.Contains("\n")?"\r\n":"\n";
  var lines=Regex.Matches(s,@"[^\n]*\n|[^\n]+\z").Cast<Match>().Select(m=>m.Value).ToList();
  int start=lines.FindIndex(l=>l.StartsWith(BeginBlock)),end=lines.FindIndex(l=>l.TrimEnd()==EndBlock);
  int pos=lines.Count;
  if(start>=0||end>=0){
   if(start<0||end<=start||lines.Count(l=>l.StartsWith(BeginBlock))!=1||lines.Count(l=>l.TrimEnd()==EndBlock)!=1||
      lines[start].TrimEnd()!=BeginBlock+Digest(string.Concat(lines.Skip(start+1).Take(end-start-1))))
     throw new IOException(Tr("Блок ZapretTray изменён вручную. Во избежание потери записей обновление отменено.","The ZapretTray block was edited manually. Update canceled to preserve your entries."));
   pos=start;lines.RemoveRange(start,end-start+1);
  }else{
   int old=lines.FindIndex(l=>l.Trim()==Legacy);
   if(old>=0){
    pos=old;lines.RemoveAt(old);
    for(int i=lines.Count-1;i>=old;i--){
     string[] p=Regex.Split(lines[i].Trim(),@"\s+");
     if(p.Length==2&&AllowedHost(p[1])&&Regex.IsMatch(p[0],@"^(149\.154\.167\.220|162\.159\.(138\.232|137\.232|128\.233|135\.232))$"))lines.RemoveAt(i);
    }
   }
  }
  var custom=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(string line in lines)foreach(string alias in Regex.Split(line.Split('#')[0].Trim(),@"\s+").Skip(1))custom.Add(alias.TrimEnd('.'));
  var managed=rows.Where(r=>!custom.Contains(r.Split(' ')[1])).ToList();
  skipped=rows.Count-managed.Count;
  if(managed.Count==0)throw new IOException(Tr("Все домены уже заданы вне блока ZapretTray. Ваши записи сохранены.","All domains have custom entries outside the ZapretTray block."));
  string body=string.Join(nl,managed)+nl;
  string prefix=string.Concat(lines.Take(pos));
  if(prefix!=""&&!prefix.EndsWith("\n"))prefix+=nl;
  return enc.GetBytes(bom+prefix+BeginBlock+Digest(body)+nl+body+EndBlock+nl+string.Concat(lines.Skip(pos)));
 }
 static string InstallHosts(string path,string src){
  var rows=ParseHosts(src);
  if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException(Tr("hosts является ссылкой. Обновление отменено.","The hosts file is a link. Update canceled."));
  byte[] original=File.ReadAllBytes(path);int skip;
  byte[] next=MergeHosts(original,rows,out skip);
  string info=skip==0?"":Tr(" Пропущено из-за личных записей: "," Custom entries skipped — ")+skip+".";
  if(original.SequenceEqual(next))return Tr("Файл hosts уже актуален.","The hosts file is up to date.")+info;
  string backup=path+".zapret-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".bak";
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
   try{
    f.Write(next,0,next.Length);f.Flush(true);f.Close();
    if(!File.ReadAllBytes(path).SequenceEqual(original))throw new IOException(Tr("Файл hosts изменился во время обновления. Повторите попытку.","The hosts file changed during the update. Try again."));
    File.Replace(tmp,path,backup);
   }finally{f.Close();if(File.Exists(tmp))File.Delete(tmp);}
  }
  return Tr("Обновлено записей в hosts — ","Hosts entries updated — ")+(rows.Count-skip)+Tr(". Копия рядом с hosts — ",". Backup beside hosts — ")+Path.GetFileName(backup)+"."+info;
 }
 static string UpdateHosts(){
  return InstallHosts(Path.Combine(Environment.SystemDirectory,@"drivers\etc\hosts"),DownloadHosts());
 }
}
