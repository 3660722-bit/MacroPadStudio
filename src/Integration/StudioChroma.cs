using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed partial class StudioForm {
 ChromaMirror chromaMirror;
 LenovoMirror lenovoMirror;
 bool stoppingChroma,stoppingLenovo,closingLightingOutputs,outputsReady;
 Label chromaStatus,lenovoStatus,padLightingStatus;
 Label sceneHeading,sceneHint;
 ComboBox sharedScenePicker;
 CheckBox razerEnabled,lenovoEnabled;
 volatile KeyboardLayout razerLayout;
 volatile SharedLightingScene sharedScene;
 volatile SharedLightingScene environmentScene;
 volatile bool separateEnvironment;
 volatile bool offlineLighting;
 DeviceSnapshot displayedNative;
 WaveConfig displayedWave;
 static string RazerLayoutPreference {get{return Path.Combine(Program.Data,"chroma-keyboard-layout.txt");}}
 static string SharedLightingFile {get{return Path.Combine(Program.Data,"shared-lighting.json");}}
 readonly SharedLightingPreferences lightingPreferences=SharedLightingPreferences.Load(SharedLightingFile);

 sealed class SharedChoice {
  internal readonly LightingPreset Preset;
  internal SharedChoice(LightingPreset preset){Preset=preset;}
  public override string ToString(){return Preset==null?L10n.T("Выберите схему…"):L10n.Caption(Preset.Name);}
 }

 void AddChromaControls(FlowLayoutPanel stack){
  sceneHeading=TextLabel(L10n.T("Общая схема подсветки"),620,true);
  stack.Controls.Add(sceneHeading);
  sharedScenePicker=Combo();
  sharedScenePicker.AccessibleName=L10n.T("Общая схема подсветки");
  sharedScenePicker.Items.Add(new SharedChoice(null));
  foreach(var preset in quickPresets.Catalog.OrderBy(p=>L10n.Caption(p.Name),StringComparer.CurrentCultureIgnoreCase))
   sharedScenePicker.Items.Add(new SharedChoice(preset));
  sharedScenePicker.SelectedIndex=0;
  sharedScenePicker.SelectionChangeCommitted+=async delegate{
   var choice=sharedScenePicker.SelectedItem as SharedChoice;
   if(choice!=null&&choice.Preset!=null)await ApplySceneChoice(choice.Preset);
   RefreshChromaStatus();
  };
  stack.Controls.Add(sharedScenePicker);
  sceneHint=TextLabel(L10n.T("Выбранная схема сразу включается на подключённых устройствах."),760);
  stack.Controls.Add(sceneHint);
  padLightingStatus=TextLabel("",640);
  chromaStatus=TextLabel("",640);
  lenovoStatus=TextLabel("",640);
  padLightingStatus.Margin=new Padding(3,15,3,3);
  stack.Controls.AddRange(new Control[]{padLightingStatus,chromaStatus,lenovoStatus});
  stack.Controls.Add(Btn(L10n.T("Горячие клавиши схем…"),delegate{OpenLightingShortcuts();}));

  Button more=Btn(L10n.T("Настройки устройств"),delegate{});
  more.Margin=new Padding(0,16,0,8);
  stack.Controls.Add(more);
  var settings=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,
   FlowDirection=FlowDirection.TopDown,WrapContents=false,Visible=false,Margin=Padding.Empty};
  stack.Controls.Add(settings);
  more.Click+=delegate{
   settings.Visible=!settings.Visible;
   more.Text=L10n.T(settings.Visible?"Скрыть настройки устройств":"Настройки устройств");
  };
  razerEnabled=new CheckBox{AutoSize=true,Text="Razer Chroma",Checked=lightingPreferences.Razer};
  lenovoEnabled=new CheckBox{AutoSize=true,Text="Lenovo Legion",Checked=lightingPreferences.Lenovo};
  settings.Controls.AddRange(new Control[]{razerEnabled,lenovoEnabled});
  razerEnabled.CheckedChanged+=async delegate{
   lightingPreferences.Razer=razerEnabled.Checked;SaveSharedPreferences();
   if(razerEnabled.Checked)StartLightingOutputs();else await StopChroma();
  };
  lenovoEnabled.CheckedChanged+=async delegate{
   lightingPreferences.Lenovo=lenovoEnabled.Checked;SaveSharedPreferences();
   if(lenovoEnabled.Checked)StartLightingOutputs();else await StopLenovo();
  };
  var layouts=Combo();
  layouts.AccessibleName=L10n.T("Раскладка клавиатуры Razer");
  layouts.Items.AddRange(new object[]{L10n.T("Полная · с нампадом"),L10n.T("Ноутбучная · с нампадом"),L10n.T("Короткая · без нампада")});
  try{
   int saved;
   if(File.Exists(RazerLayoutPreference)&&int.TryParse(File.ReadAllText(RazerLayoutPreference),out saved)&&
      Enum.IsDefined(typeof(KeyboardLayout),saved))razerLayout=(KeyboardLayout)saved;
  }catch(IOException){}catch(UnauthorizedAccessException){}
  layouts.SelectedIndex=(int)razerLayout;
  layouts.SelectedIndexChanged+=delegate{
   razerLayout=(KeyboardLayout)layouts.SelectedIndex;
   try{File.WriteAllText(RazerLayoutPreference,layouts.SelectedIndex.ToString());}
   catch(IOException error){Error(error);}catch(UnauthorizedAccessException error){Error(error);}
  };
  settings.Controls.Add(TextLabel(layouts.AccessibleName,360));settings.Controls.Add(layouts);
  settings.Controls.Add(Btn(L10n.T("Настройки подсветки Windows"),delegate{System.Diagnostics.Process.Start("ms-settings:personalization-lighting");}));
  string razer=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Razer","RazerAppEngine","RazerAppEngine.exe");
  if(File.Exists(razer))settings.Controls.Add(Btn(L10n.T("Открыть Razer"),delegate{System.Diagnostics.Process.Start(razer);}));
 }

 void SaveSharedPreferences(){
  try{lightingPreferences.Save(SharedLightingFile);}
  catch(IOException error){Log(error.Message);}catch(UnauthorizedAccessException error){Log(error.Message);}
 }
 LightingPreset StoredPreset(){
  return quickPresets.Catalog.FirstOrDefault(p=>string.Equals(p.Name,lightingPreferences.Preset,StringComparison.OrdinalIgnoreCase));
 }
 void InitializeSharedLighting(){
  LoadSceneShortcuts();
  var saved=StoredPreset();
  offlineLighting=true;
  if(saved!=null)sharedScene=SharedLightingScene.FromPreset(saved,lightingPreferences.Speed);
  else if(lightingPreferences.Pending)RememberSharedChoice(null,null,false,null);
  if(!string.IsNullOrEmpty(lightingPreferences.BaseSerial))environmentScene=SharedLightingScene.Restore(lightingPreferences.Environment);
  SetEnvironmentMode(lightingPreferences.SeparateEnvironment);
  outputsReady=true;
  StartLightingOutputs();
 }
 void SetEnvironmentMode(bool enabled){
  bool routeChanged=separateEnvironment!=enabled;
  bool changed=lightingPreferences.SeparateEnvironment!=enabled;
  separateEnvironment=enabled;
  lightingPreferences.SeparateEnvironment=enabled;
  if(enabled&&editor.Snapshot!=null)LoadBaseEnvironment(editor.Snapshot.Serial);
  if(changed)SaveSharedPreferences();
  if(routeChanged&&outputsReady&&!waitingForController&&editor.Snapshot!=null&&drafts!=null)SyncWebsiteInput();
 }
 void RememberBaseScene(string serial,SharedLightingScene scene){
  if(scene==null)return;
  var next=scene.SaveSettings();
  var serializer=new System.Web.Script.Serialization.JavaScriptSerializer();
  if(environmentScene!=null&&DeviceIdentity.Matches(lightingPreferences.BaseSerial,serial)&&
   serializer.Serialize(lightingPreferences.Environment)==serializer.Serialize(next))return;
  environmentScene=scene;
  lightingPreferences.Environment=next;
  lightingPreferences.BaseSerial=serial;
  SaveSharedPreferences();
 }
 void LoadBaseEnvironment(string serial){
  var saved=LocalDrafts.Load(0,serial);
  if(saved.LastWave!=null){
   RememberBaseScene(serial,new SharedLightingScene(saved.LastWave.SourcePreset??saved.LastWave.Name,saved.LastWave,0));
   return;
  }
  DeviceSnapshot basis=null;
  if(saved.ProfileLight!=null&&(saved.ProfileLight[2]!=5||saved.ProfileRgb!=null))
   basis=new DeviceSnapshot{Light=saved.ProfileLight,Rgb=saved.ProfileRgb};
  else if(editor.Snapshot.Profile==0)basis=editor.Snapshot;
  else{
   try{basis=DeviceEditor.LoadArchive(DeviceEditor.Archive(serial),0,serial);}
   catch(IOException error){Log(error.Message);}
  }
  if(basis!=null){
   var map=CalibrationStore.ForVerifiedFirmware(serial).WireForPhysical;
   string name=ActiveLightingPreset.Resolve(quickPresets.Catalog,null,basis,saved.ActiveNativePreset,i=>map[i]);
   RememberBaseScene(serial,SharedLightingScene.FromDevice(name,basis,i=>map[i]));
  }else if(!DeviceIdentity.Matches(serial,lightingPreferences.BaseSerial)){
   environmentScene=null;
   lightingPreferences.Environment=null;
   lightingPreferences.BaseSerial=serial;
   SaveSharedPreferences();
  }
 }
 async Task ApplySceneChoice(LightingPreset preset){
  if(busy)return;
  if(!separateEnvironment||(!waitingForController&&editor.Snapshot!=null&&editor.Snapshot.Profile==0)){
   await ApplyPreset(preset);
   return;
  }
  try{SaveBasePreset(preset,null);RefreshChromaStatus();}
  catch(Exception error){Error(error);}
 }
 void SaveBasePreset(LightingPreset preset,int? speed){
  string serial=editor.Snapshot==null?lightingPreferences.BaseSerial:editor.Snapshot.Serial;
  if(string.IsNullOrEmpty(serial))throw new InvalidOperationException(L10n.T("Подключите пад, чтобы выбрать базовый профиль."));
  var saved=drafts!=null&&drafts.Profile==0&&DeviceIdentity.Matches(drafts.Serial,serial)?drafts:LocalDrafts.Load(0,serial);
  var scene=SharedLightingScene.FromPreset(preset,speed);
  saved.LastWave=scene.SaveSettings().Wave;
  if(saved.LastWave==null){
   byte[] basis=saved.ProfileLight??new byte[]{1,0,0,0,0,0,0,0,0,0,0};
   saved.ProfileLight=SettingsCodec.LightReadback(SettingsCodec.PrepareLight(preset.Light(basis),basis));
   saved.ActiveNativePreset=preset.Name;
   if(preset.Mode==5){
    var map=CalibrationStore.ForVerifiedFirmware(serial).WireForPhysical;
    if(saved.ProfileRgb==null)saved.ProfileRgb=new byte[48];
    for(int i=0;i<16;i++){
     var color=preset.KeyColor(i);
     int index=3*map[i];
     saved.ProfileRgb[index]=color.R;saved.ProfileRgb[index+1]=color.G;saved.ProfileRgb[index+2]=color.B;
    }
   }
  }
  saved.Save();
  RememberBaseScene(serial,scene);
  if(!waitingForController&&editor.Snapshot!=null&&drafts!=null)SyncWebsiteInput();
 }
 string OutputSceneName(){
  var scene=separateEnvironment?environmentScene:sharedScene;
  return scene==null?null:scene.Name;
 }
 void StartLightingOutputs(){
  if(!outputsReady||exit||closingLightingOutputs)return;
  if(lightingPreferences.Razer&&!stoppingChroma&&chromaMirror==null)
   chromaMirror=new ChromaMirror(CurrentChromaFrame,()=>razerLayout);
  if(lightingPreferences.Lenovo&&!stoppingLenovo&&lenovoMirror==null)
   lenovoMirror=new LenovoMirror(CurrentChromaFrame);
 }
 void RememberSharedChoice(string name,int? speed,bool pending,string serial){
  if(name==lightingPreferences.Preset&&speed==lightingPreferences.Speed&&pending==lightingPreferences.Pending&&serial==lightingPreferences.Serial)return;
  lightingPreferences.Preset=name;lightingPreferences.Speed=speed;lightingPreferences.Pending=pending;
  lightingPreferences.Serial=serial;SaveSharedPreferences();
 }
 void SelectOfflineScene(LightingPreset preset,int? speed){
  if(separateEnvironment){
   try{SaveBasePreset(preset,speed);sharedScene=environmentScene;ShowOfflineScene();RefreshChromaStatus();}
   catch(Exception error){Error(error);}
   return;
  }
  sharedScene=SharedLightingScene.FromPreset(preset,speed);
  offlineLighting=true;
  RememberSharedChoice(preset.Name,speed,true,editor.Snapshot==null?null:editor.Snapshot.Serial);
  ShowOfflineScene();
  RefreshChromaStatus();
 }
 void ShowOfflineScene(){
  var scene=sharedScene;
  if(scene==null){quickPresets.ClearActive();return;}
  quickPresets.ShowSharedScene(scene.Name);
  lightReadSummary.Text=L10n.T("Общая схема подсветки")+"\r\n"+L10n.Caption(scene.Name??L10n.T("Текущие настройки"));
  lightDraftSummary.Text=L10n.T("Пад отключён");
 }
 void CapturePadLighting(){
  var snapshot=editor.Snapshot;
  if(waitingForController||snapshot==null||busy||drafts==null||lightingPreferences.Pending)return;
  var wave=softwareWave;
  if(wave!=null){
   var frame=wave.LastChromaFrame;
   if(!wave.Running||wave.Failure!=null||frame==null)return;
   if(!ReferenceEquals(frame.Settings,displayedWave)||offlineLighting){
    displayedWave=frame.Settings;
    string name=displayedWave.SourcePreset??quickPresets.ActiveName??displayedWave.Name;
    sharedScene=new SharedLightingScene(name,displayedWave,frame.Phase);
    if(separateEnvironment&&snapshot.Profile==0&&drafts.Profile==0)RememberBaseScene(snapshot.Serial,sharedScene);
    RememberSharedChoice(name,displayedWave.Speed,false,null);
    displayedNative=null;
   }
  }else if(!ReferenceEquals(snapshot,displayedNative)||displayedWave!=null||offlineLighting){
   displayedNative=snapshot;displayedWave=null;
   string name=ActiveLightingPreset.Resolve(quickPresets.Catalog,null,snapshot,drafts.ActiveNativePreset,topology==null?null:(Func<int,int>)PhysicalWire);
   sharedScene=SharedLightingScene.FromDevice(name,snapshot,topology==null?null:(Func<int,int>)PhysicalWire);
   if(separateEnvironment&&snapshot.Profile==0&&drafts.Profile==0&&drafts.LastWave==null)RememberBaseScene(snapshot.Serial,sharedScene);
   RememberSharedChoice(name,null,false,null);
  }
  offlineLighting=false;
 }
 ChromaFrame CurrentChromaFrame(){
  if(separateEnvironment){
   var main=environmentScene;
   return main==null?null:main.Frame();
  }
  var wave=softwareWave;
  if(!offlineLighting&&wave!=null&&wave.Running&&wave.Failure==null&&!wave.FrameOverdue&&wave.LastChromaFrame!=null)return wave.LastChromaFrame;
  var scene=sharedScene;
  return scene==null?null:scene.Frame();
 }

 async Task StopChroma(){
  if(stoppingChroma||chromaMirror==null)return;
  stoppingChroma=true;razerEnabled.Enabled=false;
  try{await chromaMirror.Stop();}
  finally{chromaMirror=null;stoppingChroma=false;razerEnabled.Enabled=true;RefreshChromaStatus();}
 }
 async Task StopLenovo(){
  if(stoppingLenovo||lenovoMirror==null)return;
  stoppingLenovo=true;lenovoEnabled.Enabled=false;
  try{await lenovoMirror.Stop();}
  finally{lenovoMirror=null;stoppingLenovo=false;lenovoEnabled.Enabled=true;RefreshChromaStatus();}
 }
 async Task StopLightingOutputs(){
  closingLightingOutputs=true;
  try{await Task.WhenAll(StopLenovo(),StopChroma());}
  finally{closingLightingOutputs=false;}
 }

 void RefreshChromaStatus(){
  if(sharedScenePicker==null||!outputsReady||exit)return;
  CapturePadLighting();
  bool connected=editor.Snapshot!=null&&!waitingForController;
  string name=OutputSceneName();
  SetStatusText(sceneHeading,L10n.T(separateEnvironment?"Общая подсветка · профиль 1":"Общая схема подсветки"));
  sharedScenePicker.AccessibleName=sceneHeading.Text;
  SetStatusText(sceneHint,L10n.T(separateEnvironment?"Эта схема сохраняется в профиле 1. При наведении на приложение меняется только подсветка пада.":"Выбранная схема сразу включается на подключённых устройствах."));
  if(!busy&&!sharedScenePicker.DroppedDown){
   var current=sharedScenePicker.SelectedItem as SharedChoice;
   if(current==null||(current.Preset==null?null:current.Preset.Name)!=name){
    var match=sharedScenePicker.Items.Cast<SharedChoice>().FirstOrDefault(c=>c.Preset!=null&&c.Preset.Name==name);
    sharedScenePicker.SelectedIndex=match==null?0:sharedScenePicker.Items.IndexOf(match);
   }
  }
  string padStatus=!connected?L10n.T("Макропад · ожидает подключения"):lightingPreferences.Pending?L10n.T("Макропад · схема ожидает совместимого устройства"):
   separateEnvironment?L10n.T("Макропад")+" · "+L10n.T("Профиль ")+(editor.Snapshot.Profile+1)+(sharedScene==null||sharedScene.Name==null?"":" · "+L10n.Caption(sharedScene.Name)):L10n.T("Макропад · подключён");
  SetStatusText(padLightingStatus,padStatus);
  SetStatusText(chromaStatus,"Razer Chroma · "+(chromaMirror==null?L10n.T("Синхронизация выключена"):chromaMirror.Status));
  SetStatusText(lenovoStatus,lenovoMirror==null?L10n.T("Синхронизация Lenovo выключена"):lenovoMirror.Status);
 }
 static void SetStatusText(Label label,string value){if(label.Text!=value)label.Text=value;}
}
}
