using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using Microsoft.Win32;

partial class Tray {
 static bool ValidRoot(string path){return Directory.Exists(path)&&File.Exists(Path.Combine(path,"service.bat"))&&Directory.Exists(Path.Combine(path,"bin"));}
 static string SelectRoot(){
  string saved=Registry.GetValue(pref,"Root",null) as string;
  if(ValidRoot(saved))return saved;
  if(ValidRoot(root))return root;
  string selected=PickService(null);
  if(selected==null)throw new OperationCanceledException();
  Registry.SetValue(pref,"Root",selected);
  return selected;
 }
 static string PickService(IWin32Window owner){
  using(var picker=new OpenFileDialog{
   Title=Tr("Выберите service.bat из папки Zapret","Select service.bat from your Zapret folder"),
   Filter="Service Zapret (service.bat)|service.bat",
   CheckFileExists=true,
   Multiselect=false
  }){
   while(picker.ShowDialog(owner)==DialogResult.OK){
    string directory=Path.GetDirectoryName(picker.FileName);
    if(string.Equals(Path.GetFileName(picker.FileName),"service.bat",StringComparison.OrdinalIgnoreCase)&&ValidRoot(directory))
     return Path.GetFullPath(directory).TrimEnd((char)92)+"\\";
    MessageBox.Show(owner,Tr("Выберите service.bat из распакованной установки Zapret с папкой bin.","Select service.bat in an extracted Zapret installation with a bin folder."),Tr("Установка Zapret","Zapret installation"));
   }
   return null;
  }
 }
 static bool Compatible(){
  using(var hash=SHA256.Create())
   return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(root+"service.bat"))).Replace("-","")=="B3882E9B22B4015C0415CF7A6541A9C9378E4E86F43ED3A3F82C5CF396F01ACB";
 }
 void OpenOriginal(){
  Process.Start(new ProcessStartInfo(Path.Combine(root,"service.bat")){UseShellExecute=true,WorkingDirectory=root});
  Note(Tr("Открыт Service выбранной версии. Встроенные настройки доступны для совместимой версии 2.0.0.","Opened the original Service menu. Integrated settings require a supported 2.0.0 revision."));
 }
 void ChangeRoot(){
  if(busy)return;
  using(var dialog=new Form{Text=Tr("Выберите установку Zapret","Select a Zapret installation"),Width=720,Height=390,StartPosition=FormStartPosition.CenterParent,BackColor=bg,ForeColor=ink}){
   var list=new ListBox{Left=16,Top=16,Width=670,Height=230,BackColor=tile,ForeColor=ink};
   var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   Action<string> add=path=>{if(ValidRoot(path))paths.Add(Path.GetFullPath(path).TrimEnd((char)92)+"\\");};
   add(root);
   var bases=new[]{@"C:\Zapret",Path.GetDirectoryName(root.TrimEnd((char)92)),AppDomain.CurrentDomain.BaseDirectory};
   foreach(string parent in bases)if(Directory.Exists(parent)){
    add(parent);
    try{foreach(string path in Directory.GetDirectories(parent))add(path);}catch(UnauthorizedAccessException){}
   }
   foreach(string path in paths)list.Items.Add(path);
   list.SelectedItem=root;
   var browse=new Button{Left=16,Top=262,Width=200,Height=38,Text=Tr("Добавить папку…","Add folder…")};
   var fileBrowse=new Button{Left=230,Top=262,Width=240,Height=38,Text=Tr("Выбрать service.bat…","Select service.bat…")};
   fileBrowse.Click+=delegate{
    string path=PickService(dialog);
    if(path==null)return;
    if(!list.Items.Contains(path))list.Items.Add(path);
    list.SelectedItem=path;
   };
   var choose=new Button{Left=486,Top=262,Width=200,Height=38,Text=Tr("Использовать","Use")};
   var label=new Label{Left=16,Top=310,Width=670,Height=34,Text=Tr("Для других форматов Service команды открываются в штатном окне версии.","Other Service revisions open their original menu.")};
   browse.Click+=delegate{
    using(var picker=new FolderBrowserDialog{Description=Tr("Папка Zapret с service.bat","Zapret folder containing service.bat")}){
     if(picker.ShowDialog(dialog)!=DialogResult.OK)return;
     if(!ValidRoot(picker.SelectedPath)){MessageBox.Show(dialog,Tr("В папке нужны service.bat и bin.","The folder must contain service.bat and bin."));return;}
     string path=Path.GetFullPath(picker.SelectedPath).TrimEnd((char)92)+"\\";
     if(!list.Items.Contains(path))list.Items.Add(path);list.SelectedItem=path;
    }
   };
   choose.Click+=delegate{
    if(list.SelectedItem==null)return;
    dialog.DialogResult=DialogResult.OK;
   };
   dialog.Controls.AddRange(new Control[]{list,browse,fileBrowse,choose,label});
   if(dialog.ShowDialog(this)==DialogResult.OK){
    SwitchInstallation((string)list.SelectedItem);
   }
  }
 }
 void SwitchInstallation(string directory){
  var files=Directory.GetFiles(directory,"general*.bat").Select(Path.GetFileName).OrderBy(x=>x).ToArray();
  if(files.Length==0){MessageBox.Show(this,Tr("В выбранной папке нет стратегий general*.bat.","No general*.bat strategies found in this folder."));return;}
  root=directory;
  gameFile=root+@"utils\game_filter.enabled";
  wsFile=root+@"utils\youtube_ws.enabled";
  ipFile=root+@"lists\ipset-all.txt";
  ipBackup=ipFile+".backup";
  dcFile=root+@"bin\ACTIVE_DISCORD_UDP.bin";
  playFile=root+@"bin\ACTIVE_GAME_UDP.bin";
  reportDir=root+@"utils\test results";
  string prior=profile.Text;
  profile.Items.Clear();profile.Items.AddRange(files);
  profile.SelectedIndex=Math.Max(0,Array.IndexOf(files,prior));
  choices.Items.Clear();foreach(string file in files)choices.Items.Add(file,true);
  select.Text=Tr("Стратегии · ","Strategies · ")+files.Length;
  RefreshReports(null);
  Page(null);
  Note(Tr("Выбрана установка ","Selected installation ")+directory);
  Registry.SetValue(pref,"Root",directory);
 }

}

