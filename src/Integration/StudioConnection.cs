using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed partial class StudioForm {
 SoftwareWave recoveryWave;
 bool waitingForController, restoringLightingView,checkNativeConnection;
 System.Windows.Forms.Timer reconnectTimer;
 IntPtr connectionNotification,displayNotification;
 static readonly Guid SessionDisplayStatus=new Guid("2b84c20e-ad23-4ddf-93db-05ffbd7efca5");
 readonly WaveRestartPolicy waveRestart=new WaveRestartPolicy();
 SoftwareWave wakeWave;
 DateTime wakeAfter;

 [StructLayout(LayoutKind.Sequential)]
 struct InterfaceFilter {
  public int Size, DeviceType, Reserved;
  public Guid ClassGuid;
  public char Name;
 }
 [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
 static extern IntPtr RegisterDeviceNotification(IntPtr window, ref InterfaceFilter filter, int flags);
 [DllImport("user32.dll")]
 static extern bool UnregisterDeviceNotification(IntPtr registration);
 [DllImport("user32.dll")]
 static extern IntPtr RegisterPowerSettingNotification(IntPtr window,ref Guid setting,int flags);
 [DllImport("user32.dll")]
 static extern bool UnregisterPowerSettingNotification(IntPtr registration);

 protected override void OnHandleCreated(EventArgs e) {
  base.OnHandleCreated(e);
  BindKeyboardScenes();
  var filter=new InterfaceFilter{
   Size=Marshal.SizeOf(typeof(InterfaceFilter)), DeviceType=5,
   ClassGuid=new Guid("4d1e55b2-f16f-11cf-88cb-001111000030")
  };
  connectionNotification=RegisterDeviceNotification(Handle,ref filter,0);
  var displaySetting=SessionDisplayStatus;
  displayNotification=RegisterPowerSettingNotification(Handle,ref displaySetting,0);
 }
 void StopConnectionNotifications() {
  if(displayNotification!=IntPtr.Zero){
   UnregisterPowerSettingNotification(displayNotification);
   displayNotification=IntPtr.Zero;
  }
  if(connectionNotification==IntPtr.Zero)return;
  UnregisterDeviceNotification(connectionNotification);
  connectionNotification=IntPtr.Zero;
 }
 void ObserveConnectionChange(Message message) {
  const int DeviceChange=0x219, RemovalComplete=0x8004, InterfaceType=5, NameOffset=28;
  if(message.Msg!=DeviceChange || message.WParam.ToInt64()!=RemovalComplete || message.LParam==IntPtr.Zero)return;
  var wave=softwareWave;
  int size=Marshal.ReadInt32(message.LParam);
  if(size<NameOffset+2 || size>8192 || Marshal.ReadInt32(message.LParam,4)!=InterfaceType)return;
  var path=Marshal.PtrToStringUni(IntPtr.Add(message.LParam,NameOffset),(size-NameOffset)/2).TrimEnd('\0');
  if(wave!=null)wave.NotifyDeviceRemoved(path);
  else if(path.IndexOf("vid_0817&pid_d18a",StringComparison.OrdinalIgnoreCase)>=0)
   checkNativeConnection=true;
 }

 void ObserveDisplayPower(Message message){
  const int PowerBroadcast=0x218, SettingChange=0x8013, ResumeAutomatic=0x12;
  if(message.Msg!=PowerBroadcast)return;
  long kind=message.WParam.ToInt64();
  bool awake=kind==ResumeAutomatic;
  if(kind==SettingChange&&message.LParam!=IntPtr.Zero&&
     Marshal.ReadInt32(message.LParam,16)==4&&
     (Guid)Marshal.PtrToStructure(message.LParam,typeof(Guid))==SessionDisplayStatus)
   awake=waveRestart.DisplayChanged(Marshal.ReadInt32(message.LParam,20));
  if(!awake||softwareWave==null)return;
  wakeWave=softwareWave;
  wakeAfter=DateTime.UtcNow.AddSeconds(1);
 }

 async Task CheckLightingRecovery(){
  if(busy||exit||waitingForController||OwnedForms.Any(form=>form.Visible))return;
  var wave=softwareWave;
  if(wave==null){wakeWave=null;return;}
  bool woke=ReferenceEquals(wakeWave,wave)&&DateTime.UtcNow>=wakeAfter;
  if(wave.Failure==null&&!wave.FrameOverdue&&!woke)return;
  wakeWave=null;
  Log("ANIMATION RECOVERY: "+(wave.Failure!=null?wave.Failure.Message:
   woke?"display or system resumed":"no confirmed frame for five seconds"));
  restoringLightingView=true;
  try{await Run(LoadAndResumeLighting,L10n.T("Восстанавливаю подсветку…"),keepPagePainted:true,showError:false);}
  finally{restoringLightingView=false;}
 }

 void StartConnectionMonitor() {
  reconnectTimer=new System.Windows.Forms.Timer{Interval=1500};
  reconnectTimer.Tick+=async delegate {
   if(checkNativeConnection&&!waitingForController&&!busy&&!exit&&editor.Snapshot!=null){
    checkNativeConnection=false;
    try{Backups.Device(editor.Snapshot.Serial);}
    catch(Exception error){if(ControllerConnection.IsDisconnected(error))WaitForController(error);else Log(error.Message);}
   }
   if(!waitingForController || busy || exit || OwnedForms.Any(f=>f.Visible))return;
   busy=true;
   try {
    Backups.Device();
    status.Text=L10n.T("Контроллер подключён. Проверяю настройки…");
    if(recoveryWave!=null){await recoveryWave.RestorePending();recoveryWave=null;}
    await LoadAndResumeLighting();
    status.Text=L10n.T("✓ Контроллер снова подключён")+(softwareWave==null?L10n.T(" · настройки перечитаны"):" · "+softwareWave.Config.Name+L10n.T(" снова работает"));
    Log("RECONNECTED VERIFIED: controller settings read");
   } catch(Exception e) {
    if(ControllerConnection.IsDisconnected(e))waitingForController=true;
    else{waitingForController=false;status.Text=L10n.T("Восстановление остановлено: ")+e.Message;Error(e);}
   } finally {
    busy=false;
    UpdateControllerPageAccess();
    if(waitingForController)ShowDisconnectedStatus();
   }
  };
  reconnectTimer.Start();
 }
 async Task LoadAndResumeLighting() {
  restoringLightingView=true;
  try {
   await editor.Load();
   if(editor.FirmwareVerified){
    var requested=lightingPreferences.Pending?StoredPreset():null;
    if(lightingPreferences.CanApply(requested,editor.Snapshot.Serial,editor.FirmwareVerified,topology!=null)){
     waitingForController=false;
     RefreshAll();
     await ApplyConnectedPreset(requested,lightingPreferences.Speed,false);
     return;
    }
    var selected=ProfileLightingFor(editor.Snapshot.Profile);
    await RestoreProfileLighting(selected);
    if(selected.LastWave!=null)await ResumeVerifiedWave(selected.LastWave);
   }
   waitingForController=false;
  } finally {
   restoringLightingView=false;
  }
  RefreshAll();
  RenderLighting();
 }
 async Task ResumeVerifiedWave(WaveConfig config) {
  await StartSoftwareWave(config);
  var firstFrame=softwareWave.FirstFrame;
  bool received=await Task.WhenAny(firstFrame,Task.Delay(5000))==firstFrame&&await firstFrame;
  if(!received) {
   var failure=softwareWave.Failure??new TimeoutException(L10n.T("Пад не подтвердил первый кадр подсветки."));
   await StopWave();
   throw failure;
  }
  Log("ANIMATION RESUMED: "+softwareWave.Config.Name);
 }
 async Task ResumeLastWave() {
  if(softwareWave!=null||drafts==null||drafts.LastWave==null||!editor.FirmwareVerified)return;
  await ResumeVerifiedWave(drafts.LastWave);
  SyncLightFromDraft();
 }
 void UpdateControllerPageAccess(){
  bool connected=!waitingForController&&editor.Snapshot!=null;
  tabs.Enabled=true;
  profile.Enabled=connected;
  tabs.TabPages[0].Enabled=connected;
  tabs.TabPages[2].Enabled=connected;
  lightingInspector.Enabled=connected;
  if(!connected&&(tabs.SelectedIndex==0||tabs.SelectedIndex==2))tabs.SelectedIndex=3;
 }
 void ShowDisconnectedStatus() {
  UpdateAutoProfileButton();
  status.Text=L10n.T("Контроллер отключён · ожидаю подключения…");
  string effect=drafts==null||drafts.LastWave==null?L10n.T("Ожидаю подключения контроллера"):drafts.LastWave.Name+L10n.T(" · ждёт подключения");
  if(lightReadSummary!=null)lightReadSummary.Text=L10n.T("НЕТ СВЯЗИ\r\n")+effect;
  if(quickPresets!=null)ShowOfflineScene();
  if(lightingCanvasState!=null)lightingCanvasState.Text=effect;
 }
 void WaitForController(Exception e) {
  waitingForController=true;
  offlineLighting=true;
  StopWebsiteInput();
  ShowDisconnectedStatus();
  Log("WAITING DEVICE: "+e.Message);
 }
}
}
