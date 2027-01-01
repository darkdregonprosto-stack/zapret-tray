using System;
using System.Diagnostics;
using System.Windows.Forms;

partial class Tray {
 static void CloseOlderPanels(){
  Version current=new Version(Application.ProductVersion);
  string ownPath=Process.GetCurrentProcess().MainModule.FileName;
  foreach(Process process in Process.GetProcesses()){
   try{
    if(process.Id==Process.GetCurrentProcess().Id)continue;
    string name=process.ProcessName;
    if(!name.Equals("ZapretTray",StringComparison.OrdinalIgnoreCase)&&
       !name.StartsWith("ZapretTray-",StringComparison.OrdinalIgnoreCase))continue;
    var info=process.MainModule.FileVersionInfo;
    if(!string.Equals(info.ProductName,"Zapret Tray",StringComparison.OrdinalIgnoreCase))continue;
    Version older;
    if(!Version.TryParse(info.ProductVersion,out older))continue;
    if(older>current)continue;
    if(older==current&&string.Equals(process.MainModule.FileName,ownPath,StringComparison.OrdinalIgnoreCase))continue;
    process.Kill();
    if(!process.WaitForExit(5000))throw new TimeoutException("The previous Zapret Tray process did not exit.");
   }catch(ArgumentException){}catch(InvalidOperationException){}
   finally{process.Dispose();}
  }
 }
}
