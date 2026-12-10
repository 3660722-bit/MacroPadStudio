using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed partial class StudioForm {
 const int SceneHotkeyBase=0x5100;
 readonly Dictionary<int,KeyboardSceneBinding> keyboardScenes=new Dictionary<int,KeyboardSceneBinding>();
 readonly HashSet<int> registeredScenes=new HashSet<int>();
 readonly HashSet<byte> heldSceneKeys=new HashSet<byte>();
 bool sceneKeysLoaded,sceneStoreFailed;
 static string KeyboardScenesPath {get{return Path.Combine(Program.Data,"lighting-shortcuts.json");}}

 void LoadSceneShortcuts(){
  try{
   foreach(var item in KeyboardSceneBinding.Read(KeyboardScenesPath))keyboardScenes.Add(item.Code,item);
   sceneKeysLoaded=true;
   BindKeyboardScenes();
  }catch(Exception error){sceneStoreFailed=true;Error(error);}
 }
 void BindKeyboardScenes(){
  if(!sceneKeysLoaded||!IsHandleCreated)return;
  foreach(var item in keyboardScenes.Values){
   if(registeredScenes.Contains(item.Code))continue;
   if(RegisterHotKey(Handle,SceneHotkeyBase+item.Code,(uint)(0x4000|item.Modifiers),(uint)item.Key))registeredScenes.Add(item.Code);
  }
 }
 void UnbindKeyboardScenes(){
  if(IsHandleCreated)foreach(var code in registeredScenes)UnregisterHotKey(Handle,SceneHotkeyBase+code);
  registeredScenes.Clear();
 }
 void SaveKeyboardScene(KeyboardSceneBinding binding,bool remove){
  if(sceneStoreFailed)throw new IOException(L10n.T("Некорректный файл горячих клавиш подсветки."));
  bool cycleShortcut=binding.Modifiers==3&&(binding.Key==(int)Keys.PageUp||binding.Key==(int)Keys.PageDown)||
   cycleVirtualKey!=0&&binding.Key==cycleVirtualKey&&(binding.Modifiers==1||binding.Modifiers==5);
  if(!remove&&cycleShortcut)throw new InvalidOperationException(L10n.T("Сочетание занято. Выберите другое."));
  bool wasRegistered=registeredScenes.Contains(binding.Code);
  if(!remove&&!wasRegistered&&!RegisterHotKey(Handle,SceneHotkeyBase+binding.Code,(uint)(0x4000|binding.Modifiers),(uint)binding.Key))
   throw new InvalidOperationException(L10n.T("Сочетание занято. Выберите другое."));
  var updated=keyboardScenes.Values.Where(k=>k.Code!=binding.Code).ToList();
  if(!remove)updated.Add(binding);
  try{KeyboardSceneBinding.Write(KeyboardScenesPath,updated);}
  catch{if(!remove&&!wasRegistered)UnregisterHotKey(Handle,SceneHotkeyBase+binding.Code);throw;}
  if(remove){
   if(wasRegistered)UnregisterHotKey(Handle,SceneHotkeyBase+binding.Code);
   keyboardScenes.Remove(binding.Code);registeredScenes.Remove(binding.Code);
  }else{keyboardScenes[binding.Code]=binding;registeredScenes.Add(binding.Code);}
 }
 async Task TriggerScene(string presetName){
  if(busy||exit||OwnedForms.Any(f=>f.Visible))return;
  var preset=quickPresets.Catalog.FirstOrDefault(p=>p.Name==presetName);
  if(preset!=null&&(separateEnvironment?OutputSceneName():quickPresets.ActiveName)!=preset.Name)await ApplySceneChoice(preset);
 }
 bool ProcessKeyboardScene(int id){
  KeyboardSceneBinding item;
  if(!IsHandleCreated||!registeredScenes.Contains(id-SceneHotkeyBase)||!keyboardScenes.TryGetValue(id-SceneHotkeyBase,out item))return false;
  if(!IsDisposed&&!Disposing)BeginInvoke((Action)(async delegate{
   try{await TriggerScene(item.Preset);}catch(Exception error){Log(error.ToString());}
  }));
  return true;
 }
 PadSceneBinding PadSceneAt(int wire){
  PadSceneBinding item;
  return drafts!=null&&drafts.SceneKeys!=null&&drafts.SceneKeys.TryGetValue(wire.ToString(),out item)&&
   item!=null&&item.Matches(At(wire))?item:null;
 }
 async void HandlePadSceneKey(InputObservation key){
  if(key.Type!=32||key.B<104||key.B>115)return;
  if(key.Released){heldSceneKeys.Remove(key.B);return;}
  if(!heldSceneKeys.Add(key.B)||busy||exit||waitingForController||websiteCheckingProfile||drafts==null||OwnedForms.Any(f=>f.Visible))return;
  var matching=Enumerable.Range(0,28).Where(i=>At(i).Type==32&&At(i).B==key.B).Take(2).ToArray();
  if(matching.Length!=1)return;
  var binding=PadSceneAt(matching[0]);
  if(binding==null||WebsiteAt(matching[0])!=null)return;
  var snapshot=editor.Snapshot;
  var wave=softwareWave;
  websiteCheckingProfile=true;
  try{
   bool verified=wave!=null?await wave.ConfirmNextFrame():await editor.ConfirmCurrentProfile(snapshot);
   if(verified&&!waitingForController&&ReferenceEquals(snapshot,editor.Snapshot)&&ReferenceEquals(wave,softwareWave))
    await TriggerScene(binding.Preset);
  }catch(Exception error){Log(error.ToString());}
  finally{websiteCheckingProfile=false;}
 }
 async Task SavePadScene(int physical,LightingPreset preset,bool remove){
  if(busy||waitingForController||editor.Snapshot==null||topology==null||drafts==null||physical<0||physical>=28)
   throw new InvalidOperationException(L10n.T("Для назначения подключите пад с проверенной раскладкой."));
  int wire=PhysicalWire(physical);
  string index=wire.ToString();
  if(drafts.AssignmentPresetName!=null||drafts.Assignments.ContainsKey(index))
   throw new InvalidOperationException(L10n.T("Сначала завершите редактирование назначения этой кнопки."));
  PadSceneBinding saved;
  drafts.SceneKeys.TryGetValue(index,out saved);
  var active=PadSceneAt(wire);
  if(remove&&saved==null)return;
  byte trigger=0;
  if(!remove){
   trigger=active!=null?active.Trigger:PadSceneBinding.FreeTrigger(Enumerable.Range(0,28).Select(At),drafts.SceneKeys.Values);
   if(trigger==0)throw new InvalidOperationException(L10n.T("Все сигналы F13–F24 заняты в этом профиле."));
   StartWebsiteInput();
  }
  var before=At(wire);
  if(!remove&&active==null)SettingsCodec.ValidateKey(wire,before);
  var after=remove?(active==null?before:active.Original):new Assignment{Type=32,B=trigger};
  var rule=remove?null:new PadSceneBinding{Preset=preset.Name,Trigger=trigger,Original=active==null?before:active.Original};
  string serial=editor.Snapshot.Serial;
  int profileId=editor.Snapshot.Profile;
  Exception failure=null;
  await Run(async delegate{
   try{
    if(!DeviceIdentity.Matches(serial,editor.Snapshot.Serial)||profileId!=editor.Snapshot.Profile||At(wire).Hex!=before.Hex)
     throw new InvalidOperationException(L10n.T("Профиль изменился. Выберите кнопку ещё раз."));
    // Store the original action before installing the trigger. A rule is inert
    // unless the verified hardware assignment still matches it.
    if(!remove){drafts.SceneKeys[index]=rule;try{drafts.Save();}catch{if(saved==null)drafts.SceneKeys.Remove(index);else drafts.SceneKeys[index]=saved;throw;}}
    if(before.Hex!=after.Hex)await editor.ApplyKey(wire,after);
    if(remove){drafts.SceneKeys.Remove(index);drafts.Save();}
    RefreshAll();
   }catch(Exception error){failure=error;throw;}
  },L10n.T("Обновляю горячую клавишу пада…"),keepPagePainted:true,showError:false);
  if(failure!=null)throw failure;
  if(waitingForController||drafts==null||
   (remove?drafts.SceneKeys.ContainsKey(index):PadSceneAt(wire)==null||PadSceneAt(wire).Preset!=preset.Name))
   throw new InvalidOperationException(L10n.T("Назначение не подтверждено. Проверьте подключение пада."));
 }
}
}
