using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MacroPadStudio;

static class LightingShortcutTests {
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr window,int id);
 const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static object Call(StudioForm form,string name,params object[] args){
  return typeof(StudioForm).GetMethod(name,Private).Invoke(form,args);
 }
 static StudioForm OfflineForm(){
  var form=new StudioForm(false);
  foreach(var name in new[]{"showTimer","lightingTimer","reconnectTimer"})
   ((Timer)typeof(StudioForm).GetField(name,Private).GetValue(form)).Stop();
  Check(form.Handle!=IntPtr.Zero,"Main window ready");
  return form;
 }
 static void CheckEnvironment(string scratch){
  var file=Path.Combine(scratch,"shared-lighting.json");
  new SharedLightingPreferences{Razer=false,Lenovo=false,Preset="Дракон",Speed=6}.Save(file);
  var butterfly=PresetLibrary.BuiltIn().Single(p=>p.Name=="Бабочка");
  using(var form=OfflineForm()){
   Call(form,"InitializeSharedLighting");
   var config=PresetLibrary.BuiltIn().Single(p=>p.Name=="Дракон").SavedWave.Copy();
   config.SourcePreset="Дракон";config.Speed=6;
   new LocalDrafts{Profile=0,Serial="TEST",LastWave=config}.Save();
   var fake=(DeviceEditor)typeof(StudioForm).GetField("editor",Private).GetValue(form);
   fake.Snapshot=new DeviceSnapshot{Serial="TEST",Profile=2};
   Call(form,"SetEnvironmentMode",true);
   var start=(ChromaFrame)Call(form,"CurrentChromaFrame");
   var editor=(DeviceEditor)typeof(StudioForm).GetField("editor",Private).GetValue(form);
   var auto=new AutoProfileSettings();auto.SetColor(0,0x00ff00);auto.SetColor(1,0x0000ff);auto.SetColor(2,0);
   for(int profile=0;profile<3;profile++){
    editor.Snapshot=new DeviceSnapshot{Profile=profile,Serial="TEST",Map=new byte[112],Rgb=new byte[84],Light=SettingsCodec.LightReadback(auto.LightFor(profile))};
    typeof(StudioForm).GetField("drafts",Private).SetValue(form,new LocalDrafts{Profile=profile,Serial="TEST",LastWave=profile==0?config:null});
    Call(form,"RefreshChromaStatus");
    var frame=(ChromaFrame)Call(form,"CurrentChromaFrame");
    Check(frame.Settings==start.Settings&&frame.Phase>=start.Phase&&frame.Settings.Speed==6,"Pad profile change preserves the environment renderer and its speed");
   }
   ((System.Threading.Tasks.Task)Call(form,"ApplySceneChoice",butterfly)).GetAwaiter().GetResult();
   Check(((ChromaFrame)Call(form,"CurrentChromaFrame")).Settings.SourcePreset=="Бабочка"&&editor.Snapshot.Light[2]==0,"Choosing a main scene leaves the pad profile dark");
   Check(LocalDrafts.Load(0,"TEST").LastWave.SourcePreset=="Бабочка","Choosing environment updates base layout");
   Call(form,"SetEnvironmentMode",false);
   Check(((ChromaFrame)Call(form,"CurrentChromaFrame")).Pixels.All(b=>b==0),"Disabling Auto resumes pad mirroring");
   Call(form,"SetEnvironmentMode",true);
  }
  using(var form=OfflineForm()){
   Call(form,"InitializeSharedLighting");
   Check(((ChromaFrame)Call(form,"CurrentChromaFrame")).Settings.SourcePreset=="Бабочка","Offline startup restores the independent environment");
   var prefs=SharedLightingPreferences.Load(file);
   Check(prefs.SeparateEnvironment&&!prefs.Pending&&prefs.Environment.Name=="Бабочка","Environment changes do not queue a hardware write");
  }
 }
 [STAThread] static int Main(){
  Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
  var keys=Enumerable.Range(104,11).Select(b=>new Assignment{Type=32,B=(byte)b}).ToArray();
  Check(PadSceneBinding.FreeTrigger(keys,new PadSceneBinding[0])==115,"Free signal skips other assignments");
  var rule=new PadSceneBinding{Trigger=115,Original=keys[0],Preset="Дракон"};
  Check(PadSceneBinding.FreeTrigger(keys,new[]{rule})==0,"Exhaustion never reuses a signal");
  Check(rule.Matches(new Assignment{Type=32,B=115})&&!rule.Matches(keys[0])&&!rule.Matches(new Assignment{Type=32,A=2,B=115}),"Remapped controls are inert");
  Check(PadSceneBinding.FreeTrigger(new Assignment[0],new[]{rule})==105,"Protect the original action when restoring a second binding");
  Check(!KeyboardSceneBinding.Allowed((int)Keys.A,0)&&!KeyboardSceneBinding.Allowed((int)Keys.F13,0)&&
   KeyboardSceneBinding.Allowed((int)Keys.F1,0)&&KeyboardSceneBinding.Allowed((int)Keys.D1,3),"Validate PC shortcut input");
  string scratch=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"MacroPadShortcuts-"+Guid.NewGuid().ToString("N"))).FullName;
  typeof(Program).GetField("Data").SetValue(null,scratch);
  var prefs=new SharedLightingPreferences{Razer=false,Lenovo=false};
  prefs.Save(Path.Combine(scratch,"shared-lighting.json"));
  var file=Path.Combine(scratch,"lighting-shortcuts.json");
  var binding=new KeyboardSceneBinding{Preset="Дракон",Key=(int)Keys.F11,Modifiers=7};
  using(var form=OfflineForm()){
   Call(form,"InitializeSharedLighting");
   Call(form,"SaveKeyboardScene",binding,false);
   Check(KeyboardSceneBinding.Read(file).Single().Code==binding.Code,"Serialized PC shortcut");
   using(var other=new Form()){
    var taken=new KeyboardSceneBinding{Key=(int)Keys.F10,Modifiers=7,Preset="Бабочка"};
    Check(RegisterHotKey(other.Handle,1,0x4007,(uint)taken.Key),"Second window reserves a test shortcut");
    try{
     bool rejected=false;
     try{Call(form,"SaveKeyboardScene",taken,false);}catch(TargetInvocationException error){rejected=error.InnerException is InvalidOperationException;}
     Check(rejected&&KeyboardSceneBinding.Read(file).Single().Code==binding.Code,"Occupied shortcut leaves the saved rule intact");
    }finally{UnregisterHotKey(other.Handle,1);}
   }
   Check((bool)Call(form,"ProcessKeyboardScene",0x5100+binding.Code),"Windows message routes to the scene");
   Application.DoEvents();
   var frame=(ChromaFrame)Call(form,"CurrentChromaFrame");
   Check(frame.Settings.SourcePreset=="Дракон","PC shortcut activates selected scheme offline");
   binding.Preset="Бабочка";Call(form,"SaveKeyboardScene",binding,false);
   Check(KeyboardSceneBinding.Read(file).Single().Preset=="Бабочка","Reassign without duplicate shortcuts");
  }
  using(var form=OfflineForm()){
   Call(form,"InitializeSharedLighting");
   Check((bool)Call(form,"ProcessKeyboardScene",0x5100+binding.Code),"Persist across restart");
   Application.DoEvents();
   Check(((ChromaFrame)Call(form,"CurrentChromaFrame")).Settings.SourcePreset=="Бабочка","Reassigned scheme plays after restart");
   Call(form,"SaveKeyboardScene",binding,true);
   Check(!(bool)Call(form,"ProcessKeyboardScene",0x5100+binding.Code)&&KeyboardSceneBinding.Read(file).Count==0,"Removed shortcut stays removed");
  }
  CheckEnvironment(scratch);
  Console.WriteLine("PASS shortcuts, independent environment across green/blue/off profiles, continuous animation, manual scene changes and offline restart");
  return 0;
 }
}
