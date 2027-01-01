using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Threading;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Security.Cryptography;

partial class Tray {
 Panel theme=new Panel(),tests=new Panel(),pick=new Panel();
 Color bg,tile;
 Button[] swatch=new Button[4];
 Button start,cancel,apply,select,back,autoStartButton,autoCheckButton;
 Label progress,summary,caption;
 Panel bar,fill;
 DataGridView grid=new DataGridView();
 ComboBox kind=new ComboBox(),history=new ComboBox();
 CheckedListBox choices=new CheckedListBox();
 TextBox detail=new TextBox();
 EventWaitHandle stop;
 string reportDir=root+@"utils\test results";
 bool loading;
 void Page(Panel page){
  foreach(Control c in Controls)if(c!=theme&&c!=tests&&c!=pick&&c!=settings&&c!=report)c.Visible=page==null;foreach(var p in new[]{theme,tests,pick,settings,report})p.Visible=p==page;
  if(page==null&&!busy)UpdateState();if(page!=null){page.BringToFront();page.SelectNextControl(null,true,true,true,true);}
 }
 T Add<T>(Panel p,T c,int x,int y,int w,int h) where T:Control{
  c.SetBounds(x,y,w,h);c.Font=new Font("Segoe UI",10);p.Controls.Add(c);return c;
 }
 Button Btn(Panel p,int x,int y,int w,string s,Action a){
  var b=B(x,y,w,36,s,a);p.Controls.Add(b);return b;
 }
 Label Txt(Panel p,int y,int h,string s,float size=10,bool bold=false){
  var l=L(22,y,560,h,s,size,bold);p.Controls.Add(l);return l;
 }
 static Color Contrast(Color c){return c.R*299+c.G*587+c.B*114>149000?Color.FromArgb(16,21,31):Color.White;}
 void Accent(Button b,Color c){b.BackColor=c;b.ForeColor=Contrast(c);}
 void PaintPanel(Control parent){
  foreach(Control c in parent.Controls){
   c.BackColor=c is Label?(parent==this?Color.Transparent:bg):c is Panel?bg:tile;c.ForeColor=ink;
   if(c==tests||c==theme||c==pick||c==settings||c==report)PaintPanel(c);
  }
 }
 const string dark="10151F 202B3B E8EEF8 78B5FF";
 void Palette(string colors,bool save=true){
  if(!Regex.IsMatch(colors,@"\A([A-F0-9]{6} ){3}[A-F0-9]{6}\z"))colors=dark;
  Color[] cs=colors.Split(' ').Select(x=>ColorTranslator.FromHtml("#"+x)).ToArray();
  bg=cs[0];tile=cs[1];ink=cs[2];blue=cs[3];muted=Color.FromArgb((ink.R*4+bg.R)/5,(ink.G*4+bg.G)/5,(ink.B*4+bg.B)/5);
  green=Contrast(bg)==Color.White?Color.FromArgb(91,225,173):Color.FromArgb(0,114,82);
  BackColor=bg;PaintPanel(this);
  foreach(Control c in Controls)if(c is Button){var button=(Button)c;button.FlatAppearance.MouseOverBackColor=Mix(tile,blue,18);button.FlatAppearance.MouseDownBackColor=Mix(tile,blue,28);}
  if(gear!=null){gear.BackColor=tile;gear.Invalidate();}
  for(int i=0;i<4;i++)if(swatch[i]!=null){Accent(swatch[i],cs[i]);swatch[i].Text="#"+colors.Split(' ')[i];swatch[i].FlatAppearance.BorderSize=1;swatch[i].FlatAppearance.BorderColor=muted;}
  foreach(var l in new[]{footer,details,caption,appSubtitle})l.ForeColor=muted;
  bar.BackColor=tile;fill.BackColor=blue;
  grid.BackgroundColor=tile;grid.GridColor=bg;grid.DefaultCellStyle.BackColor=tile;grid.DefaultCellStyle.ForeColor=ink;
  grid.DefaultCellStyle.SelectionBackColor=blue;grid.DefaultCellStyle.SelectionForeColor=Contrast(blue);
  grid.ColumnHeadersDefaultCellStyle.BackColor=bg;grid.ColumnHeadersDefaultCellStyle.ForeColor=muted;
  grid.ColumnHeadersDefaultCellStyle.SelectionBackColor=bg;
  foreach(var b in new[]{start,apply,buttons[13]})if(b!=null)Accent(b,blue);
  if(power!=null)Accent(power,active?red:blue);if(state!=null)state.ForeColor=active?green:muted;
  if(save)Registry.SetValue(pref,"Colors",colors);
  Invalidate(true);
 }
 void ChooseColor(int i){
  using(var d=new ColorDialog{FullOpen=true,Color=swatch[i].BackColor}){
   if(d.ShowDialog(this)!=DialogResult.OK)return;
   var a=swatch.Select(b=>b.Text.Substring(1)).ToArray();a[i]=(d.Color.ToArgb()&0xffffff).ToString("X6");
   Palette(string.Join(" ",a));
  }
 }
 void BuildPages(){
  foreach(var p in new[]{theme,tests,pick,settings,report}){p.Visible=false;p.Dock=DockStyle.Fill;Controls.Add(p);}
  theme.AutoScroll=true;
  SettingsUI();
  Txt(theme,12,42,Tr("Оформление","Appearance"),17,true).Width=375;Btn(theme,433,16,149,Tr("Назад","Back"),()=>Page(null));
  Txt(theme,73,32,Tr("Готовые темы","Themes"),12,true);
  Btn(theme,22,116,180,Tr("Тёмная","Dark"),()=>Palette(dark));
  Btn(theme,212,116,180,Tr("Светлая","Light"),()=>Palette("EFF3F9 FFFFFF 1D2B42 2355C7"));
  Btn(theme,402,116,180,Tr("Графит","Graphite"),()=>Palette("18181B 2B2B30 F4F4F5 63DCBD"));
  Txt(theme,188,36,Tr("Своя палитра","Custom colors"),12,true);
  string[] names={Tr("Фон окна","Window background"),Tr("Кнопки и списки","Buttons and lists"),Tr("Текст","Text"),Tr("Акцент и выделение","Accent and selection")};
  for(int i=0;i<4;i++){
   int j=i;Txt(theme,236+55*i,36,names[i],11).Width=320;
   swatch[i]=Btn(theme,386,236+55*i,196,"",()=>ChooseColor(j));
  }
  Txt(theme,448,44,Tr("Нажмите на цвет, чтобы изменить его. Панель запомнит палитру для следующего запуска.","Click a color to change it. Your palette will be saved for the next launch."));
  Btn(theme,22,500,270,Tr("Вернуть тёмную тему","Restore dark theme"),()=>Palette(dark));
  Btn(theme,312,500,270,English?"Язык · Русский":"Language · English",SwitchLanguage);
  autoStartButton=Btn(theme,22,544,560,"",ToggleAutoStart);
  autoCheckButton=Btn(theme,22,588,560,"",ToggleAutoCheck);
  Txt(pick,14,42,Tr("Выбор стратегий","Select strategies"),16,true);
  Add(pick,choices,22,72,560,480);choices.CheckOnClick=true;choices.BorderStyle=BorderStyle.None;
  foreach(string f in profile.Items)choices.Items.Add(f,true);
  Btn(pick,22,582,125,Tr("Все","All"),()=>Mark(true));Btn(pick,158,582,125,Tr("Снять все","Clear all"),()=>Mark(false));
  Btn(pick,374,582,208,Tr("Готово","Done"),()=>{select.Text=Tr("Стратегии · ","Strategies · ")+choices.CheckedItems.Count;Page(tests);});
  Txt(tests,9,42,Tr("Тесты стратегий","Strategy tests"),16,true).Width=367;
  back=Btn(tests,448,12,134,Tr("Назад","Back"),()=>Page(null));
  Add(tests,kind,22,67,177,30);kind.Items.AddRange(new[]{Tr("HTTP и ping","HTTP and ping"),"DPI"});kind.SelectedIndex=0;
  select=Btn(tests,209,62,160,Tr("Стратегии · ","Strategies · ")+choices.Items.Count,()=>Page(pick));
  start=Btn(tests,379,62,203,Tr("Начать тест","Start test"),BeginTests);
  cancel=Btn(tests,379,62,203,Tr("Остановить","Stop"),()=>{if(stop!=null){stop.Set();cancel.Enabled=false;progress.Text=Tr("Остановка после текущей стратегии…","Stopping after the current strategy…");}});cancel.Visible=false;
  progress=Txt(tests,104,31,Tr("Перед тестом отключите VPN и выключите Zapret.","Disconnect your VPN and stop Zapret before testing."));
  bar=Add(tests,new Panel(),22,140,560,5);fill=new Panel{Width=0,Dock=DockStyle.Left};bar.Controls.Add(fill);
  Add(tests,history,22,159,560,28);
  foreach(var c in new[]{kind,history}){c.DropDownStyle=ComboBoxStyle.DropDownList;c.FlatStyle=FlatStyle.Flat;}
  history.SelectedIndexChanged+=delegate{if(!loading&&history.SelectedItem!=null)LoadReport(((Report)history.SelectedItem).Path);};
  summary=Txt(tests,192,36,Tr("Здесь появится рейтинг по результатам теста","Rankings will appear after the test"),11,true);summary.AutoEllipsis=true;
  Add(tests,grid,22,234,560,212);grid.ReadOnly=true;grid.MultiSelect=false;grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
  grid.AllowUserToAddRows=grid.AllowUserToDeleteRows=grid.AllowUserToResizeRows=grid.RowHeadersVisible=grid.EnableHeadersVisualStyles=false;
  grid.BorderStyle=BorderStyle.None;grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
  grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;grid.ColumnHeadersHeight=29;grid.RowTemplate.Height=28;
  grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
  foreach(string title in new[]{"№",Tr("Стратегия","Strategy"),"OK",Tr("Ошибки","Errors"),Tr("Н/Д","N/A"),"Ping"}){int i=grid.Columns.Add("c"+grid.Columns.Count,title);grid.Columns[i].FillWeight=new[]{36,252,50,75,48,71}[i];grid.Columns[i].SortMode=DataGridViewColumnSortMode.NotSortable;}
  grid.SelectionChanged+=delegate{ShowResult();};
  caption=Txt(tests,451,35,Tr("OK — успешные проверки. Н/Д — протокол не поддерживается.","OK counts successful checks. N/A means unsupported."),9);
  Add(tests,detail,22,490,560,89);detail.Multiline=true;detail.WordWrap=false;detail.ScrollBars=ScrollBars.Both;detail.ReadOnly=true;detail.BorderStyle=BorderStyle.None;detail.Font=new Font("Consolas",9);
  Btn(tests,22,592,179,Tr("Папка отчётов","Report folder"),()=>{Directory.CreateDirectory(reportDir);Process.Start("explorer.exe","\""+reportDir+"\"");});
  apply=Btn(tests,213,592,369,Tr("Выбрать стратегию для запуска","Select strategy for startup"),UseResult);apply.Enabled=false;
  UpdateAutoStartLabel();
  UpdateAutoCheckLabel();
  RefreshReports(null);
 }
 void Mark(bool yes){for(int i=0;i<choices.Items.Count;i++)choices.SetItemChecked(i,yes);}
 class Report{public string Path,Title;public override string ToString(){return Title;}}
 class Row{public string File,Text;public int OK,Err,NA,Extra,Fail,Rank;public bool Bad;}
 void RefreshReports(string path){
  loading=true;history.Items.Clear();
  try{
   if(Directory.Exists(reportDir))foreach(var f in new DirectoryInfo(reportDir).GetFiles("test_results_*.txt").OrderByDescending(x=>x.LastWriteTime)){
    var r=new Report{Path=f.FullName,Title=f.LastWriteTime.ToString("dd.MM.yyyy  HH:mm:ss")+"     ·     "+f.Name};
    history.Items.Add(r);if(f.FullName==path)history.SelectedItem=r;
   }
   if(history.SelectedIndex<0&&history.Items.Count>0)history.SelectedIndex=0;
  }finally{loading=false;}
  if(history.SelectedItem!=null)LoadReport(((Report)history.SelectedItem).Path);
 }
 void LoadReport(string path){
  grid.Rows.Clear();detail.Clear();apply.Enabled=false;
  try{
   string raw=File.ReadAllText(path).Replace("\r","");
   bool dpi=Regex.IsMatch(raw,@"(?im)^Test type\s*:\s*dpi");
   var list=new List<Row>();
   foreach(Match m in Regex.Matches(raw,@"(?im)^(.+?\.bat)\s*:\s*(?:HTTP )?OK:\s*(\d+),\s*(?:ERR|FAIL):\s*(\d+),\s*UNSUP:\s*(\d+),\s*(?:Ping OK|BLOCKED):\s*(\d+)(?:,\s*Fail:\s*(\d+))?")){
    var g=m.Groups;
    var row=new Row{File=g[1].Value,OK=int.Parse(g[2].Value),Err=int.Parse(g[3].Value),NA=int.Parse(g[4].Value),Extra=int.Parse(g[5].Value),Fail=g[6].Success?int.Parse(g[6].Value):0};
    row.Text=Regex.Match(raw,@"(?ms)^Config: "+Regex.Escape(row.File)+@" \(Type: [^)]+\)\n(.*?)(?=^Config: |^===|\z)").Groups[1].Value.TrimEnd().Replace("\n","\r\n");
    list.Add(row);
   }
   foreach(Match m in Regex.Matches(Regex.Match(raw,@"(?ms)^=== STRATEGIES THAT FAILED TO START ===\n(.*?)(?:\n\n|\z)").Groups[1].Value,@"(?m)^.+\.bat$"))
    list.Add(new Row{File=m.Value,Bad=true,Text=Tr("Не удалось запустить стратегию. В рейтинг она не входит.","The strategy failed to start and is excluded from the ranking.")});
   var rows=list.OrderBy(x=>x.Bad).ThenByDescending(x=>x.OK).ThenByDescending(x=>dpi?0:x.Extra).ThenBy(x=>x.File).ToList();
   grid.Columns[5].HeaderText=dpi?Tr("Блок.","Blocked"):"Ping";
   Row prev=null;
   foreach(var r in rows){
    r.Rank=prev!=null&&prev.OK==r.OK&&(dpi||prev.Extra==r.Extra)?prev.Rank:grid.Rows.Count+1;
    int i=grid.Rows.Add(r.Bad?"—":r.Rank.ToString(),Path.GetFileNameWithoutExtension(r.File),r.Bad?"—":r.OK.ToString(),r.Bad?Tr("Сбой","Failed"):r.Err.ToString(),r.Bad?"—":r.NA.ToString(),r.Bad?"—":dpi?r.Extra.ToString():r.Extra+"/"+(r.Extra+r.Fail));
    grid.Rows[i].Tag=r;prev=r;
   }
   int first=rows.Count(x=>!x.Bad&&x.Rank==1);
   summary.Text=(dpi?"DPI":"HTTP")+"   /   "+(first==0?Tr("Нет данных для рейтинга","No data to rank"):rows[0].OK==0?Tr("Нет успешных проверок","No successful checks"):first>1?Tr("Стратегий на первом месте — ","Strategies tied for first — ")+first:Tr("Лидер — ","Best — ")+Path.GetFileNameWithoutExtension(rows[0].File));
   caption.Text=dpi?Tr("По числу OK. Блок. — вероятная блокировка. Н/Д — нет поддержки.","Ranked by OK. Blocked means likely blocked. N/A means unsupported."):Tr("Сначала по числу OK, затем по успешным ping. Н/Д — нет поддержки.","Ranked by OK, then successful pings. N/A means unsupported.");
   if(rows.Count>0)grid.CurrentCell=grid.Rows[0].Cells[1];ShowResult();
  }catch(Exception e){summary.Text=Tr("Не удалось прочитать отчёт","Could not read the report");detail.Text=e.Message;}
 }
 Row Selected(){return grid.CurrentRow==null?null:grid.CurrentRow.Tag as Row;}
 void ShowResult(){
  var r=Selected();detail.Text=r==null?"":r.Text;detail.SelectionStart=0;detail.ScrollToCaret();
  apply.Enabled=!busy&&r!=null&&!r.Bad&&profile.Items.Contains(r.File);
 }
 void UseResult(){
  var r=Selected();if(r==null||busy||!profile.Items.Contains(r.File))return;
  profile.SelectedItem=r.File;Page(null);Note(Tr("Выбрана ","Selected ")+r.File+Tr(". Для применения включите или переустановите службу.",". Start or reinstall the service to apply."));
 }
 string TestCode(){
  string path=root+@"utils\test zapret.ps1";
  var data=File.ReadAllBytes(path);
  using(var hash=SHA256.Create())if(BitConverter.ToString(hash.ComputeHash(data)).Replace("-","")!="4A514CACEBC58547677DF5A931D673C2C906E96875F9692100148349389B5C0E")throw new Exception(Tr("Файл тестов отличается от версии Zapret 2.0.0.","The test script differs from the supported Zapret 2.0.0 revision."));
  string s=Encoding.UTF8.GetString(data).TrimStart('\ufeff').Replace("\r\n","\n");
  s=s.Replace("$rootDir = Split-Path $PSScriptRoot","$rootDir = $env:ZT_HOME\n$cancel = [Threading.EventWaitHandle]::OpenExisting($env:ZT_STOP)");
  s=s.Substring(0,s.IndexOf("function Wait-AnyKey"))+"function Wait-AnyKey {param($message)}\n"+s.Substring(s.IndexOf("trap {"));
  s=s.Substring(0,s.IndexOf("$testType = Read-TestType"))+@"
$testType = $env:ZT_MODE
$selected = $env:ZT_FILES.Split('|')
$batFiles = @($batFiles | Where-Object { $selected -contains $_.Name })
if ($batFiles.Count -ne $selected.Count) { throw 'Missing configuration' }
"+s.Substring(s.IndexOf("if ($testType -eq 'dpi') {",s.IndexOf("$testType = Read-TestType")));
  s=s.Replace("$dpiTargets = @(Build-DpiTargets -CustomHost $dpiCustomHost)","$dpiTargets = @(Build-DpiTargets -CustomHost $dpiCustomHost)\nif (!$dpiTargets.Count) { throw 'DPI targets unavailable' }");
  s=s.Replace("    $configNum++",@"
    if ($cancel.WaitOne(0)) { break }
    $configNum++
    [Console]::WriteLine(('ZTSTEP|' + $configNum + '|' + $file.Name))
");
  int a=s.IndexOf("    $proc = Start-Process -FilePath"),b=s.IndexOf("    # Wait init",a);
  s=s.Substring(0,a)+@"
    $tempBat = Join-Path $rootDir ('service-test-' + [guid]::NewGuid().ToString('N') + '.bat')
    $bat = [IO.File]::ReadAllText($file.FullName,[Text.Encoding]::UTF8)
    $bat = $bat.Replace(' /min ""%BIN%winws2.exe""',' /b ""%BIN%winws2.exe""')
    [IO.File]::WriteAllText($tempBat,$bat,(New-Object Text.UTF8Encoding($false)))
    try {
        $proc = Start-Process -FilePath $env:ComSpec -ArgumentList ('/d /c ' + [IO.Path]::GetFileName($tempBat)) -WorkingDirectory $targetDir -PassThru -WindowStyle Hidden
        if (!$proc.WaitForExit(15000)) { $proc.Kill(); throw 'Startup timed out' }
    } finally { Remove-Item -LiteralPath $tempBat -ErrorAction SilentlyContinue }
"+s.Substring(b);
  s=s.Replace("    Write-Host \"Results saved to $resultFile\" -ForegroundColor Green","    [Console]::WriteLine(('ZTREPORT|' + $resultFile))");
  s=s.Replace("    Write-Host \"[ERROR] An error occurred","    [Console]::WriteLine(('ZTERROR|' + $_.Exception.Message))\n    Write-Host \"[ERROR] An error occurred");
  s=s.Replace("    Write-Host \"[ERROR] Script interrupted","    [Console]::WriteLine(('ZTERROR|' + $_.Exception.Message))\n    Write-Host \"[ERROR] Script interrupted");
  return s;
 }
 string Worker(string code,string[] files,string mode,string signal){
  string ps=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
  var info=new ProcessStartInfo(ps,@"-NoLogo -NoProfile -NonInteractive -Command ""[Console]::OutputEncoding=[Text.Encoding]::UTF8; & ([ScriptBlock]::Create([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String([Console]::In.ReadToEnd()))))"""){
   UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=root
  };
  info.EnvironmentVariables["ZT_HOME"]=root.TrimEnd('\\');info.EnvironmentVariables["ZT_MODE"]=mode;
  info.EnvironmentVariables["ZT_FILES"]=string.Join("|",files);info.EnvironmentVariables["ZT_STOP"]=signal;
  string report=null,error=null;
  using(var p=Process.Start(info)){
   var stderr=p.StandardError.ReadToEndAsync();
   p.StandardInput.Write(Convert.ToBase64String(Encoding.UTF8.GetBytes(code)));p.StandardInput.Close();
   string line;
   while((line=p.StandardOutput.ReadLine())!=null){
    if(line.StartsWith("ZTSTEP|")){
     var x=line.Split('|');int i=int.Parse(x[1]);string file=x[2];
     BeginInvoke((Action)delegate{if(stop!=null&&!stop.WaitOne(0))progress.Text=i+Tr(" из "," of ")+files.Length+"   ·   "+file;fill.Width=bar.Width*(i-1)/files.Length;});
    }
    if(line.StartsWith("ZTREPORT|"))report=line.Substring(9);
    if(line.StartsWith("ZTERROR|")||line.Contains("[ERROR]")&&error==null)error=line;
   }
   p.WaitForExit();string err=stderr.Result;
   if(report==null||!File.Exists(report))throw new Exception(error??(err.Length>0?err.Substring(0,Math.Min(err.Length,1200)):Tr("Тест не создал отчёт. Проверьте curl.exe и доступность адресов.","No report was created. Check curl.exe and network connectivity.")));
  }
  return report;
 }
 async void BeginTests(){
  if(busy)return;
  string[] files=choices.CheckedItems.Cast<string>().ToArray();
  if(files.Length==0){progress.Text=Tr("Сначала выберите хотя бы одну стратегию.","Select at least one strategy.");return;}
  if(!known||Installed("zapret")||Active()){progress.Text=Tr("Выключите Zapret через «Удалить службы», затем повторите.","Click Remove services to stop Zapret, then try again.");return;}
  bool dpi=kind.SelectedIndex==1;
  if(MessageBox.Show(this,Tr("Стратегий для проверки — ","Strategies to test — ")+files.Length+Tr(". Отключите VPN. Тест по очереди запустит стратегии и проверит доступ к внешним адресам.",". Disconnect your VPN. Each strategy will run in turn and connect to external targets.")+(dpi?Tr(" IPSet временно переключится в режим any."," IPSet will temporarily switch to any."):"")+Tr("\n\nНачать проверку?","\n\nStart testing?"),Tr("Тесты Zapret","Zapret tests"),MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  string signal=@"Local\ZTStop"+Guid.NewGuid().ToString("N");
  stop=new EventWaitHandle(false,EventResetMode.ManualReset,signal);
  busy=true;start.Visible=false;cancel.Visible=true;cancel.Enabled=true;
  back.Enabled=history.Enabled=select.Enabled=kind.Enabled=apply.Enabled=toggle.Enabled=quit.Enabled=false;
  tray.Icon=wait;tray.Text=Tr("Zapret • тестирование","Zapret • testing");progress.Text=Tr("Подготовка…","Preparing…");fill.Width=0;
  grid.Rows.Clear();detail.Clear();summary.Text=Tr("Рейтинг появится после завершения теста.","Rankings will appear when testing finishes.");
  try{
   string code=TestCode();
   string path=await Task.Run(()=>Worker(code,files,dpi?"dpi":"standard",signal));
   RefreshReports(path);
   bool stopped=stop.WaitOne(0);
   fill.Width=stopped?bar.Width*grid.Rows.Count/files.Length:bar.Width;
   progress.Text=stopped?Tr("Тест остановлен. Показан частичный результат.","Test stopped. Showing partial results."):Tr("Тест завершён. Выберите строку для просмотра подробностей.","Test complete. Select a row for details.");
   Note(progress.Text);
  }catch(Exception e){progress.Text=Tr("Не удалось завершить тест.","Could not complete the test.");summary.Text=Tr("Проверьте сообщение ниже","See the message below");detail.Text=e.Message;Note(progress.Text);}
  finally{
   busy=false;stop.Dispose();stop=null;
   cancel.Visible=false;start.Visible=true;back.Enabled=history.Enabled=select.Enabled=kind.Enabled=quit.Enabled=true;
   if(grid.Rows.Count>0)ShowResult();else history.SelectedIndex=-1;
   UpdateState();
  }
 }
}



