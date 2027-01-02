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
 readonly string[] actions={Tr("Выход","Exit"),Tr("Установить службу","Install service"),Tr("Удалить службы","Remove services"),Tr("Проверить статус","Check status"),Tr("Игровой фильтр","Game filter"),Tr("Фильтр IPSet","IPSet filter"),Tr("Автопроверка обновлений","Auto-check for updates"),"YouTube WS",Tr("Заменить активные фейки","Replace active fakes"),Tr("Обновить IPSet","Update IPSet"),Tr("Обновить hosts","Update hosts"),"",Tr("Диагностика","Diagnostics"),Tr("Тесты стратегий","Strategy tests")};
 static string[] labels={"","service_install","service_remove","service_status","game_switch","ipset_switch","check_updates_switch","youtube_ws_switch","replace_active_fakes","ipset_update","hosts_update","","service_diagnostics","run_tests"};
 static string Script(int n,string file){
  byte[] data=File.ReadAllBytes(root+"service.bat");
  using(var hash=SHA256.Create())
   if(BitConverter.ToString(hash.ComputeHash(data)).Replace("-","")!="B3882E9B22B4015C0415CF7A6541A9C9378E4E86F43ED3A3F82C5CF396F01ACB")
    throw new Exception(Tr("service.bat изменился. Для этой сборки нужна исходная версия 2.0.0.","The service.bat file differs from the supported 2.0.0 revision."));
  string s=Encoding.GetEncoding(28591).GetString(data);
  int a=s.IndexOf("\n:menu"), b=s.IndexOf("set \"menu_choice=null\""),c=s.IndexOf(":: LOAD USER LISTS");
  s=s.Substring(0,a)+"\r\n"+s.Substring(a+6,b-a-6)+"goto "+labels[n]+"\r\n:menu\r\nexit /b\r\n"+s.Substring(c);
  if(n==1){
   if(!Regex.IsMatch(file,@"\Ageneral[ A-Za-z0-9()_-]*\.bat\z") || !File.Exists(root+file)) throw new Exception(Tr("Стратегия не найдена.","Strategy not found."));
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
 ToolStripMenuItem toggle=new ToolStripMenuItem(),quit=new ToolStripMenuItem(Tr("Выйти из панели","Exit panel"));
 Button power;
 Button[] buttons=new Button[14];
 Label state,details,footer,appSubtitle;
 ComboBox profile=new ComboBox();
 Timer timer=new Timer{Interval=3000};
 bool busy,active,leaving,known;
 Panel gear;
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
  buttons[i]=B(x,y,w,36,actions[i],()=>Run(i));
 }
 static Color Mix(Color a,Color b,int percent){return Color.FromArgb((a.R*(100-percent)+b.R*percent)/100,(a.G*(100-percent)+b.G*percent)/100,(a.B*(100-percent)+b.B*percent)/100);}
 void Card(Graphics g,Rectangle r,Color color){
  using(var path=new GraphicsPath())using(var brush=new SolidBrush(color))using(var pen=new Pen(Mix(color,ink,12))){
   int radius=18;path.AddArc(r.Left,r.Top,radius,radius,180,90);path.AddArc(r.Right-radius,r.Top,radius,radius,270,90);path.AddArc(r.Right-radius,r.Bottom-radius,radius,radius,0,90);path.AddArc(r.Left,r.Bottom-radius,radius,radius,90,90);path.CloseFigure();g.FillPath(brush,path);g.DrawPath(pen,path);
  }
 }
 void DrawGear(object sender,PaintEventArgs e){
  var button=(Control)sender;
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  float cx=button.ClientSize.Width/2f,cy=button.ClientSize.Height/2f;
  var teeth=new PointF[24];
  for(int i=0;i<teeth.Length;i++){
   double angle=Math.PI*i/12-Math.PI/2;
   float radius=i%3==0||i%3==1?10.5f:8f;
   teeth[i]=new PointF(cx+(float)Math.Cos(angle)*radius,cy+(float)Math.Sin(angle)*radius);
  }
  using(var brush=new SolidBrush(ink))e.Graphics.FillPolygon(brush,teeth);
  using(var hole=new SolidBrush(button.BackColor))e.Graphics.FillEllipse(hole,cx-3.5f,cy-3.5f,7,7);
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  Card(e.Graphics,new Rectangle(20,68,564,124),Mix(bg,tile,45));
  Card(e.Graphics,new Rectangle(20,280,274,241),Mix(bg,tile,28));
  Card(e.Graphics,new Rectangle(304,280,280,241),Mix(bg,tile,28));
  using(var p=new Pen(Mix(bg,ink,16)))e.Graphics.DrawLine(p,22,59,582,59);
 }
 Tray(){
  root=SelectRoot(); gameFile=root+@"utils\game_filter.enabled";wsFile=root+@"utils\youtube_ws.enabled";ipFile=root+@"lists\ipset-all.txt";ipBackup=ipFile+".backup";dcFile=root+@"bin\ACTIVE_DISCORD_UDP.bin";playFile=root+@"bin\ACTIVE_GAME_UDP.bin";reportDir=root+@"utils\test results";
  SuspendLayout();DoubleBuffered=true;AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
  Text=Tr("Zapret  •  Панель управления","Zapret • Control panel")+" v"+Application.ProductVersion;ClientSize=new Size(604,646);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(239,243,249);
  L(22,6,180,28,"Zapret",16,true);
  appSubtitle=L(23,36,180,18,Tr("ПАНЕЛЬ УПРАВЛЕНИЯ","CONTROL PANEL"),8,true);appSubtitle.ForeColor=muted;
  gear=Put(new Panel(),216,12,44,40,"",10,false);gear.AccessibleName=Tr("Настройки","Settings");gear.AccessibleRole=AccessibleRole.PushButton;gear.Cursor=Cursors.Hand;gear.Click+=(s,e)=>Page(theme);gear.Paint+=DrawGear;gear.MouseEnter+=(s,e)=>gear.BackColor=Mix(tile,blue,16);gear.MouseLeave+=(s,e)=>gear.BackColor=tile;new ToolTip().SetToolTip(gear,Tr("Оформление и автозапуск","Appearance and startup"));
  B(270,13,146,38,Tr("Обновить Zapret","Update Zapret"),InstallOfficial);
  B(424,13,68,38,English?"RU":"EN",SwitchLanguage);
  B(500,13,82,38,Tr("В трей","To tray"),Hide);
  state=L(36,80,312,36,Tr("Проверка…","Checking…"),17,true);
  details=L(36,125,520,20,"",10);details.ForeColor=muted;details.AutoEllipsis=true;
  power=B(366,83,200,40,"",Switch);power.ForeColor=Color.White;
  L(36,151,100,30,Tr("Стратегия","Strategy"),10,true);
  Put(profile,137,150,429,30,"",10,false);profile.DropDownStyle=ComboBoxStyle.DropDownList;
  var files=Directory.GetFiles(root,"general*.bat").Select(x=>Path.GetFileName(x)).OrderBy(x=>x=="general.bat"?"":Regex.Replace(x,@"\d+",m=>m.Value.PadLeft(8,'0'))).ToArray();
  if(files.Length==0)throw new Exception(Tr("Не найдены файлы стратегий.","No strategy files found."));
  profile.Items.AddRange(files);
  string saved=Current();saved=saved==""?(string)Registry.GetValue(pref,"Profile","general.bat")??"general.bat":saved+".bat";
  profile.SelectedIndex=Math.Max(0,profile.Items.IndexOf(saved));
  profile.FlatStyle=FlatStyle.Flat;
  profile.SelectedIndexChanged+=delegate{if(profile.SelectedItem!=null)Registry.SetValue(pref,"Profile",(string)profile.SelectedItem);};
  L(22,199,180,25,Tr("УПРАВЛЕНИЕ СЛУЖБОЙ","SERVICE CONTROL"),9,true).ForeColor=muted;
  for(int i=1;i<=3;i++)ActionButton(i,22+(i-1)*189,230,i==3?182:181);
  L(34,288,250,28,Tr("ФИЛЬТРЫ И НАСТРОЙКИ","FILTERS AND SETTINGS"),9,true).ForeColor=muted;
  L(318,288,250,28,Tr("ОБНОВЛЕНИЯ И ПРОВЕРКА","UPDATES AND CHECKS"),9,true).ForeColor=muted;
  for(int i=4;i<=8;i++)ActionButton(i,32,319+(i-4)*40,250);
  for(int i=9;i<=10;i++)ActionButton(i,316,319+(i-9)*40,256);
  ActionButton(12,316,399,256);
  ActionButton(13,316,439,256);
  L(318,480,252,30,Tr("Отчёты сохраняются в папке Zapret","Reports are saved in the Zapret folder"),9).ForeColor=muted;
  footer=L(23,529,558,40,"",10);footer.ForeColor=muted;
  L(23,569,558,24,Tr("Левый клик по значку — вкл. / выкл.     Правый — меню.","Left-click the tray icon to toggle Zapret. Right-click for the menu."),9).ForeColor=muted;
  B(22,603,180,31,Tr("Папка Zapret","Zapret folder"),()=>Process.Start("explorer.exe",root));
  B(212,603,180,31,Tr("Версия / папка","Version / folder"),ChangeRoot);
  B(402,603,180,31,Tr("Выйти из панели","Exit panel"),LeaveApp);
  var menu=new ContextMenuStrip();
  menu.Items.Add(Tr("Тесты стратегий","Strategy tests"),null,delegate{Reveal();if(!busy)Page(tests);});
  menu.Items.Add(Tr("Открыть панель","Open panel"),null,delegate{Reveal();});menu.Items.Add(toggle);toggle.Click+=delegate{Switch();};
  menu.Items.Add(new ToolStripSeparator());menu.Items.Add(quit);quit.Click+=delegate{LeaveApp();};

  tray.ContextMenuStrip=menu;tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Switch();};
  FormClosing+=(s,e)=>{if(!leaving&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
  Resize+=delegate{if(WindowState==FormWindowState.Minimized)Hide();};
  FormClosed+=delegate{timer.Stop();tray.Visible=false;tray.Dispose();};
  timer.Tick+=delegate{if(!busy)UpdateState();};
  BuildPages();Palette((string)Registry.GetValue(pref,"Colors",dark)??dark,false);ResumeLayout(true);UpdateState();tray.Visible=true;timer.Start();
  Shown+=delegate{
   try{RefreshAutoStart();}catch(Exception e){Note(Tr("Не удалось обновить автозапуск: ","Could not update startup: ")+e.Message);}
   if(AutoCheckEnabled())CheckPanelUpdate(true);
  };
 }
 static bool English, reopen;
 static string Tr(string russian,string english){
  return English ? english : russian;
 }
 void SwitchLanguage(){
  if(busy)return;
  Registry.SetValue(pref,"Language",English?"ru":"en");
  English=!English;
  reopen=true;
  LeaveApp();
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
   state.Text=active?Tr("Zapret включён","Zapret is on"):installed?Tr("Служба остановлена","Service stopped"):Tr("Zapret выключен","Zapret is off");
   state.ForeColor=active?green:muted;
   details.Text=residue?Tr("WinDivert остался в системе. Проверьте статус перед запуском VPN.","WinDivert is still installed. Check status before starting your VPN."):current!=""?Tr("Установлена стратегия   ","Installed strategy   ")+current:active?Tr("Запущен процесс без сохранённой стратегии","Running without a saved strategy"):Tr("Включение установит службу с автозапуском Windows.","Starting Zapret installs a service that starts with Windows.");
   power.Text=active?Tr("Остановить Zapret","Stop Zapret"):Tr("Включить Zapret","Start Zapret");
   Accent(power,active?red:blue);
   buttons[1].Text=installed?Tr("Переустановить","Reinstall"):actions[1];
   toggle.Text=power.Text;
   tray.Text=state.Text;Icon badge=active?on:off;if(tray.Icon!=badge)tray.Icon=Icon=badge;
   buttons[4].Text=actions[4]+"  ·  "+Mode("game_filter",Tr("выкл.","off"));
   string ip=root+@"lists\ipset-all.txt";
   buttons[5].Text=actions[5]+"  ·  "+(!File.Exists(ip)?Tr("нет файла","missing"):new FileInfo(ip).Length==0?"any":File.ReadLines(ip).Any(x=>x.Contains("203.0.113.113/32"))?"none":"loaded");
   buttons[6].Text=Tr("Автопроверка  ·  ","Auto-check  ·  ")+(File.Exists(root+@"utils\check_updates.enabled")?Tr("вкл.","on"):Tr("выкл.","off"));
   buttons[7].Text=actions[7]+"  ·  "+Mode("youtube_ws","ws-disorder");
   if(footer.Text=="")footer.Text=Tr("Выключение удаляет службы Zapret и WinDivert, как Remove Services. Закрытие окна оставляет панель в трее.","Stopping removes the Zapret and WinDivert services. Closing the window keeps the panel in the tray.");
  }catch(Exception e){known=false;state.Text=Tr("Статус неизвестен","Status unknown");details.Text=e.Message;tray.Icon=off;tray.Text=Tr("Zapret • статус неизвестен","Zapret • status unknown");}
  toggle.Enabled=power.Enabled=known;
 }
 async void Run(int n){
  if(busy)return;
  if(n==11)return;
  if(!Compatible()){OpenOriginal();return;}
  if(n==13){Page(tests);return;}
  if(n==4||n==5||n==7||n==8){
   try{OpenSettings(n);}catch(Exception e){MessageBox.Show(this,e.Message,Tr("Настройки Zapret","Zapret settings"));}
   return;
  }
  if(n==9&&MessageBox.Show(this,Tr("Загрузить список Flowseal и включить режим loaded? Текущий список будет заменён.","Download the Flowseal list and switch to loaded mode? This replaces the current list."),Tr("Обновить IPSet","Update IPSet"),MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  if(n==12){ShowReport(n,Tr("Выполняется диагностика…\r\n","Running diagnostics…\r\n"));goBack.Enabled=false;}
  string chosen=(string)profile.SelectedItem;
  if(n==2){
   string prev=Current()+".bat";
   if(profile.Items.Contains(prev))profile.SelectedItem=prev;
   Registry.SetValue(pref,"Profile",(string)profile.SelectedItem);
  }
  busy=true;foreach(Control c in Controls)if(c is Button || c==profile)c.Enabled=false;
  toggle.Enabled=quit.Enabled=false;
  state.Text=Tr("Выполняется…","Working…");state.ForeColor=muted;tray.Icon=wait;tray.Text="Zapret • "+actions[n];
  footer.Text=actions[n]+"…";
  string result="",log="";
  try{
   bool before=File.Exists(root+@"utils\check_updates.enabled");
   if(n==3){ShowReport(n,StatusReport());result=Tr("Статус обновлён.","Status updated.");return;}
   if(n==9){result=await Task.Run(()=>UpdateList());return;}
   if(n==10){result=await Task.Run(()=>UpdateHosts());return;}
   log=await Task.Run(()=>Execute(n,chosen));
   if(n<=2){
    bool done=false;
    for(int i=0;i<75;i++){
     await Task.Delay(400);
     if(n==1){
      using(var sc=new ServiceController("zapret"))
       done=Installed("zapret") && Running("zapret") && sc.Status==ServiceControllerStatus.Running && Current()+".bat"==chosen && (ProcessOn("winws2") || i>15);
     }else done=!Active()&&!Installed("zapret")&&!Driver();
     if(done)break;
    }
    if(!done)throw new Exception(n==1?Tr("Не удалось подтвердить запуск службы.","Could not confirm service startup."):Tr("Не все службы или процессы остановлены. Проверьте статус до запуска VPN.","Some services or processes are still active. Check status before starting your VPN."));
    if(n==1)Registry.SetValue(pref,"Profile",chosen);
    result=n==1?Tr("Zapret включён. Стратегия — ","Zapret started. Strategy — ")+chosen:Tr("Zapret и WinDivert отключены. Можно запускать VPN.","Zapret and WinDivert stopped. You can start your VPN.");
   }else if(n==6){
    if(before==File.Exists(root+@"utils\check_updates.enabled"))throw new Exception(Tr("Настройка не изменилась.","The setting did not change."));
    result=Tr("Автоматическая проверка обновлений ","Automatic update checks ")+(before?Tr("отключена.","disabled."):Tr("включена.","enabled."));
   }else if(n==12){result=Tr("Диагностика завершена.","Diagnostics complete.");ShowReport(n,log.Trim());}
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
   CloseOlderPanels();
   English=string.Equals(Registry.GetValue(pref,"Language","ru") as string,"en");
   bool first;
   using(var show=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\ZapretTray200Open",out first)){
    if(!first){show.Set();return;}
    do {
     reopen=false;
     using(var panel=new Tray()){
    panel.timer.Tick+=delegate{if(show.WaitOne(0))panel.Reveal();};
      Application.Run(panel);
     }
    } while(reopen);
   }
  }catch(OperationCanceledException){}catch(Exception e){MessageBox.Show(e.Message,"Zapret Tray");}
 }
}

