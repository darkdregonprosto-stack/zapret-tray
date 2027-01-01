using System;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

partial class Tray {
 static void CloseOlderPanels(){
  Version current=new Version(Application.ProductVersion);
  foreach(var process in Process.GetProcesses()){
   try{
    if(process.Id==Process.GetCurrentProcess().Id)continue;
    var info=process.MainModule.FileVersionInfo;
    if(info.ProductName!="Zapret Tray")continue;
    Version running;
    if(Version.TryParse(info.ProductVersion,out running)&&running<current){
     process.Kill();
     process.WaitForExit(5000);
    }
   }catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
   finally{process.Dispose();}
  }
 }
}
