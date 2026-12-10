using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed partial class StudioForm {
 [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr hwnd,int id);
 const int CycleNext=0x6A10,CyclePrevious=0x6A11,CyclePcNext=0x6A12,CyclePcPrevious=0x6A13;
 int cycleVirtualKey;
 bool cycleBindingsReady;
 void UnbindCycleKeys(){
  if(IsHandleCreated)foreach(int id in new[]{CycleNext,CyclePrevious,CyclePcNext,CyclePcPrevious})UnregisterHotKey(Handle,id);
  cycleVirtualKey=0;
  cycleBindingsReady=false;
 }
 void RebindCycleKeys(){
  int vk=topology==null||editor.Snapshot==null?0:PresetCycleSettings.VirtualKey(At(topology.WireForPhysical[16]));
  if(vk==(int)Keys.F&&drafts!=null&&drafts.AppliedAssignmentPreset=="Unreal Engine")vk=0;
  if(!IsHandleCreated||cycleBindingsReady&&cycleVirtualKey==vk)return;
  UnbindCycleKeys();
  RegisterHotKey(Handle,CyclePcNext,0x4003,0x22);
  RegisterHotKey(Handle,CyclePcPrevious,0x4003,0x21);
  if(vk!=0){
   bool next=RegisterHotKey(Handle,CycleNext,0x4001,(uint)vk);
   bool previous=RegisterHotKey(Handle,CyclePrevious,0x4005,(uint)vk);
   if(!next||!previous)Log("Lighting cycle: Alt hotkey registration failed");
  }
  cycleVirtualKey=vk;
  cycleBindingsReady=true;
 }
 protected override void OnHandleDestroyed(EventArgs e){StopWebsiteInput();StopConnectionNotifications();UnbindKeyboardScenes();UnbindCycleKeys();base.OnHandleDestroyed(e);}
 protected override void WndProc(ref Message m){
  ObserveConnectionChange(m);
  ObserveDisplayPower(m);
  if(m.Msg==0xff&&websiteInput!=null)websiteInput.Process(m.LParam);
  if(m.Msg==0x312){
   int id=m.WParam.ToInt32();
   if(shortcutDialog!=null&&shortcutDialog.Listening){
    int data=unchecked((int)m.LParam.ToInt64());
    shortcutDialog.Captured((data>>16)&255,data&0xffff);
    return;
   }
   if(ProcessKeyboardScene(id))return;
   if(id>=CycleNext&&id<=CyclePcPrevious){
    if(!IsDisposed&&!Disposing)BeginInvoke((Action)(async delegate{
     try{await CycleLighting(id==CyclePrevious||id==CyclePcPrevious?-1:1);}catch(Exception e){Log(e.ToString());}
    }));
    return;
   }
  }
  base.WndProc(ref m);
 }
 async Task CycleLighting(int direction){
  if(busy||exit||waitingForController||editor.Snapshot==null||OwnedForms.Any(f=>f.Visible))return;
  var list=quickPresets.CyclePresets();
  if(list.Length==0)return;
  int next=PresetCycleSettings.NextIndex(list.Select(p=>p.Name).ToArray(),separateEnvironment?OutputSceneName():quickPresets.ActiveName,direction);
  await ApplySceneChoice(list[next]);
 }
}
}
