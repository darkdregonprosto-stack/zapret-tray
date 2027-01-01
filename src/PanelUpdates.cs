using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Diagnostics;

partial class Tray {
 bool AutoCheckEnabled(){
  return string.Equals(Registry.GetValue(pref,"AutoCheckUpdates","0") as string,"1",StringComparison.Ordinal);
 }
 void SetAutoCheck(bool value){
  Registry.SetValue(pref,"AutoCheckUpdates",value?"1":"0");
 }
 void ToggleAutoCheck(){
  SetAutoCheck(!AutoCheckEnabled());
  UpdateAutoCheckLabel();
  Note(AutoCheckEnabled()?Tr("Автопроверка включена.","Automatic update checks are enabled."):Tr("Автопроверка отключена.","Automatic update checks are disabled."));
 }
 void UpdateAutoCheckLabel(){
  autoCheckButton.Text=Tr("Проверка обновлений: ","Check for updates: ")+(AutoCheckEnabled()?Tr("вкл.","On"):Tr("выкл.","Off"));
 }
 async void CheckPanelUpdate(bool automatic){
  try{
   var latest=await Task.Run(()=>LatestPanelRelease());
   Version current=new Version(Application.ProductVersion),available;
   if(!Version.TryParse(latest.tag_name.TrimStart('v'),out available)||available<=current){
    if(!automatic)Note(Tr("Установлена последняя версия панели.","Zapret Tray is up to date."));
    return;
   }
   if(automatic&&AutoCheckEnabled()){
    var answer=MessageBox.Show(this,
      Tr("Доступна Zapret Tray ","Zapret Tray ")+latest.tag_name+Tr(". Открыть страницу загрузки?"," is available. Open its download page?"),
      Tr("Обновление панели","Panel update"),MessageBoxButtons.YesNo,MessageBoxIcon.Information);
    if(answer==DialogResult.Yes)Process.Start(latest.html_url);
   }else if(!automatic)Process.Start(latest.html_url);
  }catch(Exception e){if(!automatic)Note(Tr("Не удалось проверить обновления панели.","Could not check for panel updates.")+" "+e.Message);}
 }
 static PanelRelease LatestPanelRelease(){
  using(var response=Connect("https://api.github.com/repos/darkdregonprosto-stack/zapret-tray/releases/latest"))
  using(var reader=new System.IO.StreamReader(response.GetResponseStream())){
   var release=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<PanelRelease>(reader.ReadToEnd());
   if(release==null||string.IsNullOrEmpty(release.tag_name)||string.IsNullOrEmpty(release.html_url))
    throw new IOException("Invalid GitHub release response.");
   return release;
  }
 }
 public class PanelRelease {public string tag_name {get;set;} public string html_url {get;set;}}
}


