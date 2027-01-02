using Microsoft.Win32;
using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows.Forms;

partial class Tray {
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string RunValue="ZapretTray";
 const string TaskName="ZapretTray";
 const int TaskCreateOrUpdate=6,TaskLogonInteractiveToken=3,TaskRunLevelHighest=1;

 static bool LegacyAutoStartEnabled(){
  using(var key=Registry.CurrentUser.OpenSubKey(RunKey,false))return key!=null&&key.GetValue(RunValue)!=null;
 }
 static void RemoveLegacyAutoStart(){
  using(var key=Registry.CurrentUser.OpenSubKey(RunKey,true))if(key!=null)key.DeleteValue(RunValue,false);
 }
 static dynamic TaskService(){
  var type=Type.GetTypeFromProgID("Schedule.Service",true);
  dynamic service=Activator.CreateInstance(type);
  service.Connect();
  return service;
 }
 static dynamic TaskFolder(){return TaskService().GetFolder(@"\");}
 static dynamic RegisteredAutoStartTask(dynamic folder){
  try{return folder.GetTask(TaskName);}
  catch(FileNotFoundException){return null;}
  catch(COMException e){
   if((uint)e.ErrorCode==0x80070002u||(uint)e.ErrorCode==0x8004130fu)return null;
   throw;
  }
 }
 static bool AutoStartEnabled(){
  try{
   dynamic task=RegisteredAutoStartTask(TaskFolder());
   return task!=null && (bool)task.Enabled;
  }catch(Exception){return false;}
 }
 static string AutoStartTarget(dynamic task){
  if(task==null || !(bool)task.Enabled)return null;
  return (string)task.Definition.Actions.Item(1).Path;
 }
 static void RegisterAutoStart(string executable){
  dynamic service=TaskService();
  dynamic folder=service.GetFolder(@"\");
  dynamic definition=service.NewTask(0);
  string user=WindowsIdentity.GetCurrent().Name;
  definition.RegistrationInfo.Description="Start Zapret Tray when this user signs in.";
  definition.Principal.UserId=user;
  definition.Principal.LogonType=TaskLogonInteractiveToken;
  definition.Principal.RunLevel=TaskRunLevelHighest;
  definition.Settings.Enabled=true;
  definition.Settings.StartWhenAvailable=true;
  definition.Settings.DisallowStartIfOnBatteries=false;
  definition.Settings.StopIfGoingOnBatteries=false;
  definition.Settings.ExecutionTimeLimit="PT0S";
  definition.Settings.MultipleInstances=2;
  dynamic trigger=definition.Triggers.Create(9);
  trigger.UserId=user;
  dynamic action=definition.Actions.Create(0);
  action.Path=executable;
  action.WorkingDirectory=Path.GetDirectoryName(executable);
  folder.RegisterTaskDefinition(TaskName,definition,TaskCreateOrUpdate,user,null,TaskLogonInteractiveToken,null);
  dynamic created=RegisteredAutoStartTask(folder);
  if(created==null || !(bool)created.Enabled ||
     (int)created.Definition.Principal.RunLevel!=TaskRunLevelHighest ||
     !string.Equals(AutoStartTarget(created),executable,StringComparison.OrdinalIgnoreCase))
   throw new IOException("The Windows startup task could not be verified.");
 }
 static void SetAutoStart(bool enabled){
  dynamic folder=TaskFolder();
  if(enabled){
   RegisterAutoStart(Process.GetCurrentProcess().MainModule.FileName);
   RemoveLegacyAutoStart();
  }else{
   if(RegisteredAutoStartTask(folder)!=null)folder.DeleteTask(TaskName,0);
   RemoveLegacyAutoStart();
  }
 }
 void RefreshAutoStart(){
  dynamic task=RegisteredAutoStartTask(TaskFolder());
  bool legacy=LegacyAutoStartEnabled();
  if(legacy || task!=null && (bool)task.Enabled &&
     !string.Equals(AutoStartTarget(task),Process.GetCurrentProcess().MainModule.FileName,StringComparison.OrdinalIgnoreCase))SetAutoStart(true);
  UpdateAutoStartLabel();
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
