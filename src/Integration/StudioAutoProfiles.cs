using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed partial class StudioForm {
 readonly ForegroundApplication foregroundApplication=new ForegroundApplication();
 readonly AutoProfileFocus autoProfileFocus=new AutoProfileFocus();
 readonly Stopwatch focusClock=Stopwatch.StartNew();
 AutoProfileSettings autoProfiles;
 string autoProfilesSerial;
 bool autoProfilePaused;

 static string AutoProfileFile(string serial){
  return Path.Combine(DeviceIdentity.DirectoryFor(serial,"Preferences"),"AutoProfiles.json");
 }
 AutoProfileSettings DeviceAutoProfiles(){
  string serial=editor.Snapshot.Serial;
  if(autoProfiles==null||!DeviceIdentity.Matches(autoProfilesSerial,serial)){
   autoProfiles=AutoProfileSettings.Load(AutoProfileFile(serial));
   for(int i=1;i<6;i++)autoProfiles.Bind(i,LocalDrafts.Load(i,serial).ProcessBinding(false));
   autoProfilesSerial=serial;
   autoProfilePaused=false;
   autoProfileFocus.Reset();
   SetEnvironmentMode(autoProfiles.Enabled);
  }
  return autoProfiles;
 }
 LocalDrafts ProfileLightingFor(int profile){
  var snapshot=editor.Snapshot;
  var saved=LocalDrafts.Load(profile,snapshot.Serial);
  if(saved.ProfileLight!=null)return saved;
  var previousColor=saved.LastWave==null?DeviceAutoProfiles().LightFor(profile):null;
  if(previousColor==null){
   if(profile!=snapshot.Profile)return saved;
   RememberProfileLighting(saved);
  }
  else{
   saved.ProfileLight=SettingsCodec.LightReadback(previousColor);
   saved.LastWave=null;
   saved.ActiveNativePreset=null;
  }
  saved.Save();
  return saved;
 }
 void RememberProfileLighting(LocalDrafts profile){
  var snapshot=editor.Snapshot;
  profile.ProfileLight=snapshot.Light.ToArray();
  profile.ProfileRgb=snapshot.Light[2]==5?snapshot.Rgb.ToArray():null;
 }
 bool NativeProfileLightingMatches(LocalDrafts profile){
  var snapshot=editor.Snapshot;
  var light=profile.ProfileLight;
  if(light==null)return true;
  if(light[2]==5)return snapshot.Light[2]==5&&snapshot.Light[3]==light[3]&&snapshot.Light[6]==light[6]
   &&(profile.ProfileRgb==null||snapshot.Rgb.Take(profile.ProfileRgb.Length).SequenceEqual(profile.ProfileRgb));
  return snapshot.Light.SequenceEqual(SettingsCodec.LightReadback(SettingsCodec.PrepareLight(light,snapshot.Light)));
 }
 bool ProfileLightingMatches(LocalDrafts profile){
  if(profile.LastWave!=null)return softwareWave!=null&&softwareWave.Running&&softwareWave.Failure==null;
  return softwareWave==null&&NativeProfileLightingMatches(profile);
 }
 async Task RestoreProfileLighting(LocalDrafts profile){
  if(profile.ProfileLight==null){
   if(profile.Profile!=editor.Snapshot.Profile)throw new InvalidOperationException(L10n.T("Переключение профиля не подтверждено"));
   RememberProfileLighting(profile);
   profile.Save();
   return;
  }
  if(NativeProfileLightingMatches(profile))return;
  var colors=new Dictionary<int,byte[]>();
  if(profile.ProfileLight[2]==5&&profile.ProfileRgb!=null){
   for(int i=0;i<profile.ProfileRgb.Length/3;i++){
    var target=profile.ProfileRgb.Skip(i*3).Take(3).ToArray();
    if(!target.SequenceEqual(editor.Snapshot.Rgb.Skip(i*3).Take(3)))colors.Add(i,target);
   }
  }
  await editor.ApplyLighting(profile.ProfileLight,colors);
 }
 void SetAutoProfilePause(bool paused){
  autoProfilePaused=paused;
  autoProfileFocus.Reset();
  UpdateAutoProfileButton();
  if(!busy&&editor.Snapshot!=null&&!waitingForController)status.Text=DeviceReadyText();
 }
 bool AutoProfileAvailable(){
  return !waitingForController&&editor.Snapshot!=null&&editor.FirmwareVerified;
 }
 void UpdateAutoProfileButton(){
  if(autoProfileButton==null)return;
  bool available=AutoProfileAvailable();
  bool enabled=available&&DeviceAutoProfiles().Enabled;
  bool active=enabled&&!autoProfilePaused;
  autoProfileButton.Enabled=available;
  string style=active?"primary":"secondary";
  if(!Equals(autoProfileButton.Tag,style)){
   autoProfileButton.Tag=style;
   StudioTheme.Restyle(autoProfileButton);
   autoProfileButton.Invalidate();
  }
  string action=L10n.T(active?"Выключить автовыбор":
   enabled?"Возобновить автовыбор":"Включить автовыбор");
  autoProfileButton.AccessibleDescription=action;
  autoProfileTip.SetToolTip(autoProfileButton,action);
 }
 void ToggleAutoProfile(){
  if(busy||!AutoProfileAvailable())return;
  var settings=DeviceAutoProfiles();
  bool enabled=!settings.Enabled||autoProfilePaused;
  bool previous=settings.Enabled;
  try{
   settings.Enabled=enabled;
   settings.Save(AutoProfileFile(editor.Snapshot.Serial));
  }catch(Exception error){settings.Enabled=previous;Error(error);return;}
  SetEnvironmentMode(enabled);
  SetAutoProfilePause(false);
 }
 string DeviceReadyText(){
  if(!editor.FirmwareVerified)return L10n.T("Только чтение · прошивка не проверена для записи");
  if(!DeviceAutoProfiles().Enabled)return L10n.T("✓ Настройки прочитаны и проверены");
  string mode=L10n.T(autoProfilePaused?"Автовыбор на паузе":"✓ Автовыбор включён");
  return mode+" · "+L10n.T("Профиль ")+(editor.Snapshot.Profile+1);
 }
 async Task ApplyForegroundProfile(){
  if(exit||busy||loading||waveClosing||stoppingChroma||websiteCheckingProfile)return;
  if(waitingForController||editor.Snapshot==null||!editor.FirmwareVerified){
   autoProfileFocus.Reset();
   return;
  }
  var settings=DeviceAutoProfiles();
  if(!settings.Enabled||autoProfilePaused)return;
  if(OwnedForms.Any(form=>form.Visible)){autoProfileFocus.Reset();return;}
  int current=editor.Snapshot.Profile;
  if(drafts!=null&&drafts.ProfileLight!=null&&!ProfileLightingMatches(drafts))current=-1;
  int? target=autoProfileFocus.Observe(foregroundApplication.Read(true),settings,current,focusClock.ElapsedMilliseconds);
  if(target.HasValue)await SelectProfile(target.Value,automatic:true);
 }
 bool ForegroundStillRequests(int profile){
  if(exit||waitingForController||autoProfilePaused||!DeviceAutoProfiles().Enabled)return false;
  string application=foregroundApplication.Read(true);
  return application!=null&&autoProfiles.ProfileFor(application)==profile;
 }
 void AddAutoProfilePauseMenu(ContextMenuStrip menu){
  var item=new ToolStripMenuItem();
  item.Click+=delegate{SetAutoProfilePause(!autoProfilePaused);};
  menu.Opening+=delegate{
   item.Visible=editor.Snapshot!=null&&DeviceAutoProfiles().Enabled;
   item.Enabled=!busy&&!waitingForController;
   item.Text=L10n.T(autoProfilePaused?"Возобновить автовыбор":"Приостановить автовыбор");
  };
  menu.Items.Add(item);
 }

}
}
