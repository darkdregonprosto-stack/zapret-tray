using Microsoft.Win32;
using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;

partial class Tray {
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string RunValue="ZapretTray";
 static bool AutoStartEnabled(){
  using(var key=Registry.CurrentUser.OpenSubKey(RunKey,false)){
   return key!=null&&key.GetValue(RunValue)!=null;
  }
 }
 static void SetAutoStart(bool enabled){
  using(var key=Registry.CurrentUser.CreateSubKey(RunKey)){
   if(key==null)throw new IOException("Could not open the current-user startup registry key.");
   if(enabled){
    string executable=Process.GetCurrentProcess().MainModule.FileName;
    key.SetValue(RunValue,"\""+executable+"\"");
   }else key.DeleteValue(RunValue,false);
  }
 }
 void ToggleAutoStart(){
  try{
   bool enabled=!AutoStartEnabled();
   SetAutoStart(enabled);
   Note(enabled?Tr("Автозапуск включён.","Start with Windows is enabled."):Tr("Автозапуск отключён.","Start with Windows is disabled."));
   UpdateAutoStartLabel();
  }catch(Exception e){
   MessageBox.Show(this,Tr("Не удалось изменить автозапуск.\r\n","Could not change startup setting.\r\n")+e.Message,Tr("Автозапуск","Startup"),MessageBoxButtons.OK,MessageBoxIcon.Error);
  }
 }
 void UpdateAutoStartLabel(){
  autoStartButton.Text=Tr("Автозапуск Windows: ","Start with Windows: ")+(AutoStartEnabled()?Tr("вкл.","On"):Tr("выкл.","Off"));
 }
}
