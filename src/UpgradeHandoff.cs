using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

partial class Tray {
 static void CloseOlderPanels(){
  Version current=new Version(Application.ProductVersion);
  string myPath=Process.GetCurrentProcess().MainModule.FileName;
  foreach(Process process in Process.GetProcesses()){
   try{
    if(process.Id==Process.GetCurrentProcess().Id)continue;
    string path=process.MainModule.FileName;
    string name=Path.GetFileName(path);
    if(!Regex.IsMatch(name,@"\AZapretTray(?: \([0-9]+\))?\.exe\z",RegexOptions.IgnoreCase))continue;
    if(string.Equals(path,myPath,StringComparison.OrdinalIgnoreCase))continue;
    Version older;
    if(!Version.TryParse(process.MainModule.FileVersionInfo.ProductVersion,out older)||older>=current)continue;
    Console.WriteLine("Closing older Zapret Tray: "+path);
    process.Kill();
    process.WaitForExit(5000);
   }catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
   finally{process.Dispose();}
  }
 }
}

