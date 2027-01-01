using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.ServiceProcess;

partial class Tray {
 static string gameFile=root+@"utils\game_filter.enabled",wsFile=root+@"utils\youtube_ws.enabled",ipFile=root+@"lists\ipset-all.txt",ipBackup=ipFile+".backup",dcFile=root+@"bin\ACTIVE_DISCORD_UDP.bin",playFile=root+@"bin\ACTIVE_GAME_UDP.bin";
 static readonly string[] modes={"disabled","all","tcp","udp"},wsModes={"disabled","ws-fake","ws-disorder","ws-disorder2"},ipModes={"loaded","none","any"};
 Panel settings=new Panel(),report=new Panel();
 ComboBox game,ws,ipset,discord,play;
 TextBox tcp,udp,output;
 Label hint,reportTitle;
 Button save,goBack,web;
 Dictionary<string,byte[]> original;
 string[] initial;
 ComboBox ListAt(int x,int y,int width,string[] entries){
  var c=Add(settings,new ComboBox(),x,y,width,28);
  c.DropDownStyle=ComboBoxStyle.DropDownList;c.FlatStyle=FlatStyle.Flat;c.MaxDropDownItems=12;c.IntegralHeight=false;c.DropDownHeight=240;
  c.Items.AddRange(entries);return c;
 }
 void SettingsUI(){
  Txt(settings,10,42,"Настройки Zapret",16,true).Width=360;
  Btn(settings,22,538,560,"Скачать и выбрать официальный Zapret",InstallOfficial);
  Btn(settings,424,14,158,"Отмена",()=>Page(null));
  Txt(settings,69,32,"Игровой фильтр",12,true).Width=224;
  game=ListAt(251,72,331,new[]{"Отключён","TCP и UDP","Только TCP","Только UDP"});
  Txt(settings,113,27,"Порты TCP",10,true).Width=110;
  tcp=Add(settings,new TextBox(),143,114,439,27);
  Txt(settings,150,27,"Порты UDP",10,true).Width=110;
  udp=Add(settings,new TextBox(),143,151,439,27);
  foreach(var t in new[]{tcp,udp}){t.BorderStyle=BorderStyle.FixedSingle;t.MaxLength=512;}
  Txt(settings,183,30,"Порты от 1 до 65535. Пример ввода — 443,1024-1934,1936-65535.",9);
  Btn(settings,22,218,273,"Скопировать TCP в UDP",()=>udp.Text=tcp.Text);
  Btn(settings,308,218,274,"Вернуть 1024–65535",()=>tcp.Text=udp.Text="1024-65535");
  Txt(settings,273,30,"Фильтр IPSet",12,true).Width=222;
  ipset=ListAt(251,276,331,new[]{"loaded  ·  адреса из списка","none  ·  ни одного адреса","any  ·  все адреса","Нет файла"});
  Txt(settings,315,30,"YouTube WS",12,true).Width=222;
  ws=ListAt(251,318,331,new[]{"disabled  ·  отключён","ws-fake","ws-disorder","ws-disorder2"});
  Txt(settings,365,30,"Активные фейки UDP",12,true);
  Txt(settings,405,30,"Discord",10,true).Width=124;
  Txt(settings,447,30,"Игры",10,true).Width=124;
  discord=ListAt(144,406,438,new string[0]);play=ListAt(144,448,438,new string[0]);
  hint=Txt(settings,489,74,"",10);
  save=Btn(settings,22,584,560,"Сохранить изменения",SaveSettings);
  Txt(report,12,42,"",16,true).Width=380;
  reportTitle=(Label)report.Controls[0];
  goBack=Btn(report,438,16,144,"Назад",()=>Page(null));
  output=Add(report,new TextBox(),22,72,560,488);
  output.Multiline=true;output.ReadOnly=true;output.ScrollBars=ScrollBars.Vertical;output.BorderStyle=BorderStyle.None;output.Font=new Font("Segoe UI",11);
  Btn(report,22,586,245,"Копировать результат",()=>{try{if(output.Text.Length>0)Clipboard.SetText(output.Text);}catch(Exception ex){MessageBox.Show(this,ex.Message);}});
  web=Btn(report,280,586,302,"Открыть страницу релиза",()=>Process.Start("https://github.com/Flowseal/zapret-discord-youtube/releases/latest"));
 }
 static byte[] ReadBytes(string file){return File.Exists(file)?File.ReadAllBytes(file):null;}
 static bool Same(byte[] a,byte[] b){return a==null?b==null:b!=null&&a.SequenceEqual(b);}
 static string Value(byte[] data,string key,string fallback){
  if(data==null)return fallback;
  var m=Regex.Match(Encoding.UTF8.GetString(data).TrimStart('\ufeff'),@"(?im)^"+key+@"=([^\r\n]+)");
  return m.Success?m.Groups[1].Value.Trim().ToLowerInvariant():fallback;
 }
 static int IpMode(byte[] data){
  if(data==null)return 3;
  var s=Encoding.UTF8.GetString(data).TrimStart('\ufeff');
  return string.IsNullOrWhiteSpace(s)?2:s.Contains("203.0.113.113/32")?1:0;
 }
 string[] Fields(){return new[]{game.Text,tcp.Text,udp.Text,ipset.Text,ws.Text,discord.Text,play.Text};}
 void PopulateSettings(){
  original=new[]{gameFile,wsFile,ipFile,ipBackup,dcFile,playFile}.ToDictionary(f=>f,ReadBytes);
  game.SelectedIndex=Math.Max(0,Array.IndexOf(modes,Value(original[gameFile],"mode","disabled")));
  tcp.Text=Value(original[gameFile],"tcp","1024-65535");
  udp.Text=Value(original[gameFile],"udp","1024-65535");
  ipset.Items.Clear();ipset.Items.AddRange(new[]{"loaded  ·  адреса из списка","none  ·  ни одного адреса","any  ·  все адреса"});
  int index=IpMode(original[ipFile]);if(index==3)ipset.Items.Add("Нет файла");
  ipset.SelectedIndex=index;
  ws.SelectedIndex=Math.Max(0,Array.IndexOf(wsModes,Value(original[wsFile],"mode","ws-disorder")));
  var files=Directory.GetFiles(root+"bin","*.bin").Where(f=>!Path.GetFileName(f).StartsWith("ACTIVE_",StringComparison.OrdinalIgnoreCase)).OrderBy(f=>f).ToArray();
  foreach(var box in new[]{discord,play}){
   box.Items.Clear();box.Items.Add("Оставить текущий файл");box.SelectedIndex=0;
   var current=original[box==discord?dcFile:playFile];
   foreach(string file in files){
    int i=box.Items.Add(Path.GetFileName(file));
    if(Same(current,ReadBytes(file)))box.SelectedIndex=i;
   }
   if(box.SelectedIndex!=0)box.Items[0]="Не менять";
  }
  initial=Fields();
  hint.Text="Если Zapret уже включён, после сохранения переустановите службу, чтобы применить новые параметры.";
  hint.ForeColor=muted;
  Accent(save,blue);
 }
 void OpenSettings(int n){
  PopulateSettings();Page(settings);
  var field=n==4?game:n==5?ipset:n==7?ws:discord;
  field.Focus();field.DroppedDown=true;
 }
 static string Ports(string text,string name){
  string s=text.Replace(" ","");
  foreach(string part in s.Split(',')){
   if(Regex.IsMatch(part,@"\A[1-9][0-9]{0,4}(-[1-9][0-9]{0,4})?\z")){
    int[] p=part.Split('-').Select(int.Parse).ToArray();
    if(p.First()<=p.Last()&&p.Last()<=65535)continue;
   }
   throw new Exception("Проверьте порты "+name+". Используйте числа от 1 до 65535 и диапазоны по возрастанию через запятую.");
  }
  return s;
 }
 static byte[] Bytes(string s){return Encoding.ASCII.GetBytes(s);}
 static void WriteOne(string path,byte[] data){
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){stream.Write(data,0,data.Length);stream.Flush(true);}
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static void Commit(Dictionary<string,byte[]> snapshot,Dictionary<string,byte[]> edits){
  var done=new Stack<string>();
  foreach(var item in snapshot)if(!Same(item.Value,ReadBytes(item.Key)))throw new IOException("Файлы изменились. Откройте настройки заново.");
  try{
   foreach(var item in edits){
    if(Same(snapshot[item.Key],item.Value))continue;
    WriteOne(item.Key,item.Value);done.Push(item.Key);
   }
  }catch{
   foreach(string path in done)if(snapshot[path]!=null)WriteOne(path,snapshot[path]);else File.Delete(path);
   throw;
  }
 }
 Dictionary<string,byte[]> Changes(){
  var edits=new Dictionary<string,byte[]>();
  if(!Fields().Take(3).SequenceEqual(initial.Take(3))){
   edits[gameFile]=Bytes("mode="+modes[game.SelectedIndex]+"\r\ntcp="+Ports(tcp.Text,"TCP")+"\r\nudp="+Ports(udp.Text,"UDP")+"\r\n");
  }
  if(ws.Text!=initial[4])edits[wsFile]=Bytes("mode="+wsModes[ws.SelectedIndex]+"\r\n");
  if(ipset.Text!=initial[3]){
   if(IpMode(original[ipFile])==0)edits[ipBackup]=original[ipFile];
   if(ipset.SelectedIndex==0&&IpMode(original[ipBackup])!=0)throw new Exception("Нет сохранённого списка IPSet. Вернитесь на главный экран и нажмите «Обновить IPSet».");
   edits[ipFile]=ipset.SelectedIndex==0?original[ipBackup]:ipset.SelectedIndex==1?Bytes("203.0.113.113/32\r\n"):new byte[0];
  }
  foreach(var box in new[]{discord,play})if(box.SelectedIndex>0&&box.Text!=initial[box==discord?5:6]){
   edits[box==discord?dcFile:playFile]=File.ReadAllBytes(Path.Combine(root+"bin",(string)box.SelectedItem));
  }
  return edits;
 }
 void SaveSettings(){
  try{
   var changes=Changes();if(changes.Count>0)Commit(original,changes);
   Page(null);
   Note(changes.Count==0?"Настройки не изменились.":active?"Настройки сохранены. Нажмите «Переустановить», чтобы применить их.":"Настройки сохранены. Они применятся при следующем запуске Zapret.");
  }catch(Exception e){hint.ForeColor=ink;hint.Text=e.Message;}
 }
 static string Fetch(string name){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  var req=(HttpWebRequest)WebRequest.Create("https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/"+name+"?t="+DateTime.UtcNow.Ticks);
  req.Timeout=18000;req.ReadWriteTimeout=18000;req.AllowAutoRedirect=false;
  using(var res=(HttpWebResponse)req.GetResponse())using(var stream=res.GetResponseStream())using(var buf=new MemoryStream()){
   if(res.StatusCode!=HttpStatusCode.OK)throw new IOException("Не удалось получить файл Flowseal.");
   int n;var bytes=new byte[16384];
   while((n=stream.Read(bytes,0,bytes.Length))>0){if(buf.Length+n>16777216)throw new IOException("Слишком большой файл.");buf.Write(bytes,0,n);}
   if(res.ContentLength>=0&&res.ContentLength!=buf.Length)throw new IOException("Файл загружен частично.");
   return new UTF8Encoding(false,true).GetString(buf.ToArray()).TrimStart('\ufeff');
  }
 }
 static string UpdateList(){
  var before=new[]{ipFile,ipBackup}.ToDictionary(f=>f,ReadBytes);
  string list=Fetch("refs/heads/main/.service/ipset-service.txt");
  int count=0;
  foreach(string s in list.Split('\n')){
   string line=s.Split('#')[0].Trim();if(line=="")continue;
   var parts=line.Split('/');IPAddress address;int bits;
   if(parts.Length>2||!IPAddress.TryParse(parts[0],out address)||!parts[0].Contains(".")&&!parts[0].Contains(":")||
     (parts.Length==2&&(!int.TryParse(parts[1],out bits)||bits<1||bits>address.GetAddressBytes().Length*8)))
    throw new IOException("Неверная запись IPSet. Прежний список сохранён.");
   count++;
  }
  byte[] bytes=Encoding.UTF8.GetBytes(list);
  if(count<1||IpMode(bytes)!=0)throw new IOException("Не удалось получить список IPSet.");
  var edits=new Dictionary<string,byte[]>();
  if(IpMode(before[ipFile])==0&&!Same(bytes,before[ipFile]))edits[ipBackup]=before[ipFile];
  edits[ipFile]=bytes;Commit(before,edits);
  return "IPSet обновлён. Записей — "+count+". Включён режим loaded.";
 }
 static string StatusReport(){
  var text=new StringBuilder();
  foreach(string name in new[]{"zapret","WinDivert","WinDivert14"}){
   string status="не установлена";
   if(Installed(name))using(var sc=new ServiceController(name)){
    var value=sc.Status;status=value==ServiceControllerStatus.Running?"работает":value==ServiceControllerStatus.Stopped?"остановлена":value.ToString();
   }
   text.AppendLine(name+"   —   "+status);
  }
  string current=Current();
  text.AppendLine("\r\nСтратегия службы   —   "+(current==""?"не задана":current));
  text.AppendLine("winws2.exe   —   "+(ProcessOn("winws2")?"запущен":"не запущен"));
  text.AppendLine("WinDivert64.sys   —   "+(File.Exists(root+@"bin\WinDivert64.sys")?"найден":"не найден"));
  return text.ToString();
 }
 void ShowReport(int n,string text,bool link=false){
  reportTitle.Text=actions[n];output.Text=text;output.SelectionStart=0;output.ScrollToCaret();web.Visible=link;Page(report);
 }
}


