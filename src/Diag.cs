using System;
using System.Diagnostics;
using System.Windows.Forms;
using System.Text;
using System.Text.RegularExpressions;
using System.IO;

partial class Tray {
 static string DiagnosticScript(string s){
  s=Regex.Replace(s,@"(?m)^ *set /p ""CHOICE=Do you want to remove[^\r\n]*","    call :ztAsk conflicts !found_conflicts!");
  s=Regex.Replace(s,@"(?m)^set /p ""CHOICE=Do you want to clear[^\r\n]*","call :ztAsk cache");
  s=s.Replace("if \"!CHOICE!\"==\"\" set \"CHOICE=Y\"","if \"!CHOICE!\"==\"\" set \"CHOICE=N\"");
  s=s.Replace("    call :PrintYellow \"[?] TCP timestamps are disabled.", "    call :ztAsk tcp\r\n    if /i not \"!CHOICE!\"==\"Y\" goto ztAfterTcp\r\n    call :PrintYellow \"[?] TCP timestamps are disabled.")
     .Replace(":: AdguardSvc.exe",":ztAfterTcp\r\n:: AdguardSvc.exe");
  s=s.Replace("    call :PrintYellow \"[?] winws2.exe is not running", "    call :ztAsk driver\r\n    if /i not \"!CHOICE!\"==\"Y\" goto ztAfterDriver\r\n    call :PrintYellow \"[?] winws2.exe is not running")
     .Replace(":: Conflicting bypasses",":ztAfterDriver\r\n:: Conflicting bypasses");
  if(!s.Contains("call :ztAsk cache")||!s.Contains("call :ztAsk conflicts")||!s.Contains("call :ztAsk driver")||!s.Contains("call :ztAsk tcp"))
   throw new Exception(Tr("Не удалось подготовить диагностику.","Could not prepare diagnostics."));
  return s+@"
:ztAsk
set ""CHOICE=N""
echo ZTQUESTION %*
set /p ""CHOICE=""
if /i not ""!CHOICE!""==""Y"" echo [Skipped] %*
exit /b
";
 }
 bool Consent(string key){
  string message;
  if(key=="tcp")message=Tr("TCP timestamps отключены. Включить их в настройках Windows?","TCP timestamps are off. Enable them in Windows?");
  else if(key=="driver")message=Tr("WinDivert активен без winws2. Остановить и удалить драйвер WinDivert? Если это не удастся, диагностика также попытается удалить службу GoodbyeDPI. Это может повлиять на другие программы.","WinDivert is active without winws2. Stop and remove WinDivert? If removal fails, diagnostics will also try to remove GoodbyeDPI. This may affect other applications.");
  else if(key.StartsWith("conflicts "))message=Tr("Удалить конфликтующие службы ","Remove these conflicting services — ")+key.Substring(10)+Tr(", а также WinDivert и WinDivert14? Это может прервать работу других программ."," — along with WinDivert and WinDivert14? This may interrupt other applications.");
  else if(key=="cache")message=Tr("Закрыть Discord и очистить его кэш для всех установленных версий (Stable, PTB, Canary, Development)?","Close Discord and clear the cache for all installed editions (Stable, PTB, Canary, Development)?");
  else return false;
  Reveal();
  return MessageBox.Show(this,message,Tr("Диагностика Zapret","Zapret diagnostics"),MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
 }
 string ReadDiagnostics(Process p){
  var text=new StringBuilder();string line;
  while((line=p.StandardOutput.ReadLine())!=null){
   string row=line.Trim();
   if(row.StartsWith("ZTQUESTION ")){
    bool yes=(bool)Invoke(new Func<string,bool>(Consent),row.Substring(11).Trim());
    p.StandardInput.WriteLine(yes?"Y":"N");p.StandardInput.Flush();
   }else if(row!=""&&!row.StartsWith("Started with admin rights")){
    text.AppendLine(row);
    BeginInvoke((Action)(()=>{output.AppendText(row+Environment.NewLine);output.ScrollToCaret();}));
   }
  }
  return text.ToString();
 }
}
