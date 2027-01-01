using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.ServiceProcess;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Win32;
using System.Security.Cryptography;

using System.Collections.Generic;
using System.Threading;
using Timer=System.Windows.Forms.Timer;
partial class Tray : Form {
 static string root=@"C:\Zapret\zapret-discord-youtube-2.0.0\";
 const string key=@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\zapret";
 const string pref=@"HKEY_CURRENT_USER\Software\ZapretTray";
 static string[] actions={"Выход","Установить службу","Удалить службы","Проверить статус","Игровой фильтр","Фильтр IPSet","Автопроверка обновлений","YouTube WS","Заменить активные фейки","Обновить IPSet","Обновить hosts","Проверить обновления","Диагностика","Тесты стратегий"};
 static string[] labels={"","service_install","service_remove","service_status","game_switch","ipset_switch","check_updates_switch","youtube_ws_switch","replace_active_fakes","ipset_update","hosts_update","service_check_updates","service_diagnostics","run_tests"};
 static string Script(int n,string file){
  byte[] data=File.ReadAllBytes(root+"service.bat");
  using(var hash=SHA256.Create())
   if(BitConverter.ToString(hash.ComputeHash(data)).Replace("-","")!="B3882E9B22B4015C0415CF7A6541A9C9378E4E86F43ED3A3F82C5CF396F01ACB")
    throw new Exception("service.bat изменился. Для этой сборки нужна исходная версия 2.0.0.");
  string s=Encoding.GetEncoding(28591).GetString(data);
  int a=s.IndexOf("\n:menu"), b=s.IndexOf("set \"menu_choice=null\""),c=s.IndexOf(":: LOAD USER LISTS");
  s=s.Substring(0,a)+"\r\n"+s.Substring(a+6,b-a-6)+"goto "+labels[n]+"\r\n:menu\r\nexit /b\r\n"+s.Substring(c);
  if(n==1){
   if(!Regex.IsMatch(file,@"\Ageneral[ A-Za-z0-9()_-]*\.bat\z") || !File.Exists(root+file)) throw new Exception("Стратегия не найдена.");
   a=s.IndexOf(":: Searching for"); b=s.IndexOf(":: Parsing args");
   s=s.Substring(0,a)+"set \"choice=1\"\r\nset \"file1="+file+"\"\r\nset \"selectedFile="+file+"\"\r\n"+s.Substring(b);
  }
  if(n==12)s=DiagnosticScript(s);
  s=Regex.Replace(s,@"(?im)^([ \t]*)pause[ \t]*\r?$","$1rem pause\r");
  return s;
 }
 string Execute(int n,string file){
  var enc=Encoding.GetEncoding(28591);
  byte[] bytes=enc.GetBytes(Script(n,file));
  string name="service-tray-"+Guid.NewGuid().ToString("N")+".bat";
  if(n!=1&&n!=2&&n!=6&&n!=12)throw new InvalidOperationException();
  var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"cmd.exe"),"/d /c "+name+" admin"){
   WorkingDirectory=root, UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true
  };
  using(var f=new FileStream(root+name,FileMode.CreateNew,FileAccess.Write,FileShare.Read)){
   try{
    f.Write(bytes,0,bytes.Length); f.Flush();
    using(var p=Process.Start(info)){
     if(n!=12)p.StandardInput.Close();
     var err=p.StandardError.ReadToEndAsync();
     string output=n==12?ReadDiagnostics(p):p.StandardOutput.ReadToEnd();
     p.WaitForExit();
     return output+"\r\n"+err.Result;
    }
   }finally{f.Close(); File.Delete(root+name);}
  }
 }
 static string Current(){return (string)Registry.GetValue(key,"zapret-discord-youtube","")??"";}
 static bool Running(string name){
  using(var sc=new ServiceController(name)){
   try{return sc.Status!=ServiceControllerStatus.Stopped;}
   catch(InvalidOperationException e){var w=e.InnerException as System.ComponentModel.Win32Exception;if(w!=null && w.NativeErrorCode==1060)return false;throw;}
  }
 }
 static bool ProcessOn(string name){
  var ps=Process.GetProcessesByName(name);foreach(var p in ps)p.Dispose();return ps.Length>0;
 }
 static bool Installed(string name){using(var k=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\"+name))return k!=null;}
 static bool Active(){return Running("zapret")||ProcessOn("winws2")||ProcessOn("winws");}
 static bool Driver(){return Installed("WinDivert")||Installed("WinDivert14")||Running("WinDivert")||Running("WinDivert14");}
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);
 static Icon Badge(Color color){
  using(var b=new Bitmap(64,64))using(var g=Graphics.FromImage(b))using(var brush=new SolidBrush(color))using(var pen=new Pen(Color.White,7)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.FillEllipse(brush,1,1,62,62);
   g.DrawLines(pen,new[]{new Point(17,18),new Point(45,18),new Point(19,46),new Point(47,46)});
   var h=b.GetHicon();try{return (Icon)Icon.FromHandle(h).Clone();}finally{DestroyIcon(h);}
  }
 }
 static Color ink=Color.FromArgb(29,43,66),muted=Color.FromArgb(79,98,122),blue=Color.FromArgb(35,85,199),green=Color.FromArgb(0,132,93),red=Color.FromArgb(180,56,54);
 Icon off=Badge(muted),on=Badge(green),wait=Badge(Color.DarkOrange);
 NotifyIcon tray=new NotifyIcon();
 ToolStripMenuItem toggle=new ToolStripMenuItem(),quit=new ToolStripMenuItem("Выйти из панели");
 Button power;
 Button[] buttons=new Button[14];
 Label state,details,footer;
 ComboBox profile=new ComboBox();
 Timer timer=new Timer{Interval=3000};
 bool busy,active,leaving,known;
 T Put<T>(T item,int x,int y,int w,int h,string text,float size,bool bold) where T:Control{
  item.SetBounds(x,y,w,h); item.Text=text;item.Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular);item.ForeColor=ink;
  Controls.Add(item);return item;
 }
 Label L(int x,int y,int w,int h,string s,float size,bool bold=false){
  var l=Put(new Label(),x,y,w,h,s,size,bold);l.TextAlign=ContentAlignment.MiddleLeft;return l;
 }
 Button B(int x,int y,int w,int h,string text,Action click){
  var b=Put(new Button(),x,y,w,h,text,10,true);b.BackColor=Color.White;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.Cursor=Cursors.Hand;b.Click+=delegate{click();};return b;
 }
 void ActionButton(int i,int x,int y,int w){
  buttons[i]=B(x,y,w,40,actions[i],()=>Run(i));
 }
 Tray(){
  root=SelectRoot(); gameFile=root+@"utils\game_filter.enabled";wsFile=root+@"utils\youtube_ws.enabled";ipFile=root+@"lists\ipset-all.txt";ipBackup=ipFile+".backup";dcFile=root+@"bin\ACTIVE_DISCORD_UDP.bin";playFile=root+@"bin\ACTIVE_GAME_UDP.bin";reportDir=root+@"utils\test results";
  SuspendLayout();DoubleBuffered=true;AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
  Text="Zapret  •  Панель управления";ClientSize=new Size(604,646);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(239,243,249);
  L(22,10,222,38,"Zapret",16,true);
  B(258,14,162,34,"Оформление",()=>Page(theme));
  B(358,14,208,34,"Скачать официальный Zapret",InstallOfficial);\n  B(432,14,150,34,"Скрыть в трей",Hide);
  state=L(22,59,326,38,"Проверка…",17,true);
  details=L(23,97,552,28,"",10);details.ForeColor=muted;
  power=B(365,58,217,40,"",Switch);power.ForeColor=Color.White;
  L(23,133,142,32,"Стратегия",11,true);
  Put(profile,164,134,418,32,"",11,false);profile.DropDownStyle=ComboBoxStyle.DropDownList;
  var files=Directory.GetFiles(root,"general*.bat").Select(x=>Path.GetFileName(x)).OrderBy(x=>x=="general.bat"?"":Regex.Replace(x,@"\d+",m=>m.Value.PadLeft(8,'0'))).ToArray();
  if(files.Length==0)throw new Exception("Не найдены файлы стратегий.");
  profile.Items.AddRange(files);
  string saved=Current();saved=saved==""?(string)Registry.GetValue(pref,"Profile","general.bat")??"general.bat":saved+".bat";
  profile.SelectedIndex=Math.Max(0,profile.Items.IndexOf(saved));
  profile.FlatStyle=FlatStyle.Flat;
  profile.SelectedIndexChanged+=delegate{if(profile.SelectedItem!=null)Registry.SetValue(pref,"Profile",(string)profile.SelectedItem);};
  for(int i=1;i<=3;i++)ActionButton(i,22+(i-1)*189,181,i==3?182:181);
  L(22,235,266,32,"Настройки",12,true);L(306,235,270,32,"Обновления и проверка",12,true);
  for(int i=4;i<=13;i++)ActionButton(i,i<9?22:306,274+(i-4)%5*47,276);
  footer=L(22,511,560,48,"",10);footer.ForeColor=muted;
  L(22,560,560,30,"Левый клик по значку — вкл. / выкл.     Правый — меню.",10).ForeColor=muted;
  B(22,598,180,34,"Папка Zapret",()=>Process.Start("explorer.exe",root));
  B(212,598,180,34,"Версия / папка",ChangeRoot);
  B(402,598,180,34,"Выйти из панели",LeaveApp);
  var menu=new ContextMenuStrip();
  menu.Items.Add("Тесты стратегий",null,delegate{Reveal();if(!busy)Page(tests);});
  menu.Items.Add("Открыть панель",null,delegate{Reveal();});menu.Items.Add(toggle);toggle.Click+=delegate{Switch();};
  menu.Items.Add(new ToolStripSeparator());menu.Items.Add(quit);quit.Click+=delegate{LeaveApp();};
  tray.ContextMenuStrip=menu;tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Switch();};
  FormClosing+=(s,e)=>{if(!leaving&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
  Resize+=delegate{if(WindowState==FormWindowState.Minimized)Hide();};
  FormClosed+=delegate{timer.Stop();tray.Visible=false;tray.Dispose();};
  timer.Tick+=delegate{if(!busy)UpdateState();};
  BuildPages();ResumeLayout(true);UpdateState();tray.Visible=true;timer.Start();
 }
 void LeaveApp(){if(!busy){leaving=true;Close();}}
 void Reveal(){Show();WindowState=FormWindowState.Normal;Activate();}
 void Switch(){if(!busy){UpdateState();if(known)Run(active?2:1);}}
 void Note(string msg){
  footer.Text=msg;
  if(!Visible)tray.ShowBalloonTip(3500,"Zapret",msg,ToolTipIcon.Info);
 }
 static string Mode(string file,string fallback){
  string path=root+@"utils\"+file+".enabled";
  if(!File.Exists(path))return fallback;
  var line=File.ReadLines(path).FirstOrDefault(x=>x.StartsWith("mode="));
  return line==null?fallback:line.Substring(5);
 }
 void UpdateState(){
  try{
   active=Active();known=true;
   bool installed=Installed("zapret"),residue=!active&&Driver();
   string current=Current();
   state.Text=active?"Zapret включён":installed?"Служба остановлена":"Zapret выключен";
   state.ForeColor=active?green:muted;
   details.Text=residue?"WinDivert остался в системе. Проверьте статус перед запуском VPN.":current!=""?"Установлена стратегия   "+current:active?"Запущен процесс без сохранённой стратегии":"Включение установит службу с автозапуском Windows.";
   power.Text=active?"Остановить Zapret":"Включить Zapret";
   Accent(power,active?red:blue);
   buttons[1].Text=installed?"Переустановить":actions[1];
   toggle.Text=power.Text;
   tray.Text=state.Text;Icon badge=active?on:off;if(tray.Icon!=badge)tray.Icon=Icon=badge;
   buttons[4].Text=actions[4]+"  ·  "+Mode("game_filter","выкл.");
   string ip=root+@"lists\ipset-all.txt";
   buttons[5].Text=actions[5]+"  ·  "+(!File.Exists(ip)?"нет файла":new FileInfo(ip).Length==0?"any":File.ReadLines(ip).Any(x=>x.Contains("203.0.113.113/32"))?"none":"loaded");
   buttons[6].Text="Автопроверка  ·  "+(File.Exists(root+@"utils\check_updates.enabled")?"вкл.":"выкл.");
   buttons[7].Text=actions[7]+"  ·  "+Mode("youtube_ws","ws-disorder");
   if(footer.Text=="")footer.Text="Выключение удаляет службы Zapret и WinDivert, как Remove Services. Закрытие окна оставляет панель в трее.";
  }catch(Exception e){known=false;state.Text="Статус неизвестен";details.Text=e.Message;tray.Icon=off;tray.Text="Zapret • статус неизвестен";}
  toggle.Enabled=power.Enabled=known;
 }
 async void Run(int n){
  if(busy)return;
  if(!Compatible()){OpenOriginal();return;}
  if(n==13){Page(tests);return;}
  if(n==4||n==5||n==7||n==8){
   try{OpenSettings(n);}catch(Exception e){MessageBox.Show(this,e.Message,"Настройки Zapret");}
   return;
  }
  if(n==9&&MessageBox.Show(this,"Загрузить список Flowseal и включить режим loaded? Текущий список будет заменён.","Обновить IPSet",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  if(n==12){ShowReport(n,"Выполняется диагностика…\r\n");goBack.Enabled=false;}
  string chosen=(string)profile.SelectedItem;
  if(n==2){
   string prev=Current()+".bat";
   if(profile.Items.Contains(prev))profile.SelectedItem=prev;
   Registry.SetValue(pref,"Profile",(string)profile.SelectedItem);
  }
  busy=true;foreach(Control c in Controls)if(c is Button || c==profile)c.Enabled=false;
  toggle.Enabled=quit.Enabled=false;
  state.Text="Выполняется…";state.ForeColor=muted;tray.Icon=wait;tray.Text="Zapret • "+actions[n];
  footer.Text=actions[n]+"…";
  string result="",log="";
  try{
   bool before=File.Exists(root+@"utils\check_updates.enabled");
   if(n==3){ShowReport(n,StatusReport());result="Статус обновлён.";return;}
   if(n==9){result=await Task.Run(()=>UpdateList());return;}
   if(n==11){
    string version=(await Task.Run(()=>Fetch("main/.service/version.txt"))).Trim();
    if(!Regex.IsMatch(version,@"^v?[0-9]+(\.[0-9]+){1,3}([.-][a-zA-Z0-9-]+)*$"))throw new IOException("Не удалось прочитать номер версии.");
    bool same=version.TrimStart('v')=="2.0.0";
    result=same?"Установлена актуальная версия Zapret.":"Версия на GitHub — "+version+".";
    ShowReport(n,"Установленная версия Zapret   —   2.0.0\r\nВерсия на GitHub   —   "+version+"\r\n\r\n"+(same?result:"Открыть страницу релиза можно кнопкой ниже. Установка обновления вручную может потребовать обновить панель."),true);
    return;
   }
   if(n==10){result=await Task.Run(()=>UpdateHosts());return;}
   log=await Task.Run(()=>Execute(n,chosen));
   if(n<=2){
    bool done=false;
    for(int i=0;i<16;i++){
     await Task.Delay(400);
     if(n==1){
      using(var sc=new ServiceController("zapret"))
       done=Installed("zapret") && Running("zapret") && sc.Status==ServiceControllerStatus.Running && ProcessOn("winws2") && Current()+".bat"==chosen;
     }else done=!Active()&&!Installed("zapret")&&!Driver();
     if(done)break;
    }
    if(!done)throw new Exception(n==1?"Не удалось подтвердить запуск службы.":"Не все службы или процессы остановлены. Проверьте статус до запуска VPN.");
    if(n==1)Registry.SetValue(pref,"Profile",chosen);
    result=n==1?"Zapret включён. Стратегия — "+chosen:"Zapret и WinDivert отключены. Можно запускать VPN.";
   }else if(n==6){
    if(before==File.Exists(root+@"utils\check_updates.enabled"))throw new Exception("Настройка не изменилась.");
    result="Автоматическая проверка обновлений "+(before?"отключена.":"включена.");
   }else if(n==12){result="Диагностика завершена.";ShowReport(n,log.Trim());}
  }catch(Exception ex){
   result=ex.Message;if(n==12)output.Text+=Environment.NewLine+result;
   Reveal();
   MessageBox.Show(this,result+(log==""?"":"\r\n\r\n"+log.Substring(Math.Max(0,log.Length-650))),"Zapret",MessageBoxButtons.OK,MessageBoxIcon.Warning);
  }finally{
   goBack.Enabled=true;busy=false;foreach(Control c in Controls)c.Enabled=true;quit.Enabled=true;UpdateState();Note(result);
  }
 }
 [STAThread] static void Main(){
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  try{
   bool first;
   using(var show=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\ZapretTray200Open",out first)){
    if(!first){show.Set();return;}
    var panel=new Tray();
    panel.timer.Tick+=delegate{if(show.WaitOne(0))panel.Reveal();};
    Application.Run(panel);
   }
  }catch(OperationCanceledException){}catch(Exception e){MessageBox.Show(e.Message,"Zapret Tray");}
 }
}







