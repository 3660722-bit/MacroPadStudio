using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace MacroPadStudio {
public sealed class DeviceEditor {
 public DeviceSnapshot Snapshot;
 readonly DeviceSnapshot[] verifiedProfiles=new DeviceSnapshot[6];
 public bool FirmwareVerified {get;private set;}
 internal VerifiedCalibration Topology {get{return FirmwareVerified&&Snapshot!=null?CalibrationStore.ForVerifiedFirmware(Snapshot.Serial):null;}}
 internal static string Archive(string serial){
  string root=Backups.RootFor(serial);
  string index=Path.Combine(root,"latest.txt");if(!File.Exists(index))throw new IOException(L10n.T("Сначала нужна резервная копия шести профилей"));string path=Path.GetFullPath(File.ReadAllText(index).Trim());if(!path.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException(L10n.T("Неверный путь к копии устройства"));if(!File.ReadAllText(Path.Combine(path,"status.txt")).StartsWith("VERIFIED:"))throw new IOException(L10n.T("Резервная копия не подтверждена"));for(int profile=0;profile<6;profile++)LoadArchive(path,profile,serial);return path;}
 public static DeviceSnapshot LoadArchive(string root,int profile,string expectedSerial){string folder=Path.Combine(root,"profile-"+profile);var m=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(Path.Combine(folder,"manifest.json")));if(!DeviceIdentity.Matches((string)m["Serial"],expectedSerial)||(string)m["Vid"]!="0817"||(string)m["Pid"]!="D18A"||Convert.ToInt32(m["Profile"])!=profile||!Convert.ToBoolean(m["VerifiedDoubleRead"]))throw new IOException(L10n.T("Копия другого устройства или профиля"));var hashes=(Dictionary<string,object>)m["Hashes"];var s=new DeviceSnapshot{Serial=(string)m["Serial"],Profile=profile,Folder=folder,Info=File.ReadAllBytes(Path.Combine(folder,"info.bin")),Map=File.ReadAllBytes(Path.Combine(folder,"map.bin")),Rgb=File.ReadAllBytes(Path.Combine(folder,"rgb.bin")),Light=File.ReadAllBytes(Path.Combine(folder,"light.bin")),Macros=File.ReadAllBytes(Path.Combine(folder,"macros.bin"))};if(s.Info.Length!=64||s.Map.Length!=112||s.Rgb.Length!=84||s.Light.Length!=11||s.Macros.Length!=4096)throw new IOException(L10n.T("Неполная копия"));foreach(var pair in s.Areas())if(DeviceSnapshot.Sha(pair.Value)!=(string)hashes[pair.Key])throw new IOException(L10n.T("Повреждён файл копии: ")+pair.Key);return s;}
 public async Task Load(string expectedSerial=null){using(var gate=new System.Threading.Semaphore(1,1,"Local\\MacroPadStudioRead")){if(!gate.WaitOne(0))throw new IOException(L10n.T("Устройство занято"));try{var device=Backups.Device(expectedSerial);var snapshot=await Backups.Read(device);FirmwareVerified=await FirmwareRgbProfile.IsVerified(device,snapshot.Info);Snapshot=snapshot;}finally{gate.Release();}}}
 public async Task SwitchProfile(int profile){await SwitchProfile(profile,null,null,null,null);}
 internal async Task<bool> ConfirmCurrentProfile(DeviceSnapshot expected){
  using(var gate=new System.Threading.Semaphore(1,1,"Local\\MacroPadStudioRead")){
   if(!gate.WaitOne(0))return false;
   try{
    var info=await Hid.Query(Backups.Device(expected.Serial),5);
    return info.SequenceEqual(expected.Info);
   }finally{gate.Release();}
  }
 }
 internal async Task<bool> SwitchProfile(int profile,byte[] light,Func<bool> stillRequested,Action confirmed,Action lightConfirmed,SoftwareWave incoming=null){
  var gate=new System.Threading.Semaphore(1,1,"Local\\MacroPadStudioRead");
  bool transferred=false;
  if(!gate.WaitOne(0)){gate.Dispose();throw new IOException(L10n.T("Устройство занято"));}
   try{
    if(Snapshot==null||!FirmwareVerified)throw new IOException(L10n.T("Для этой прошивки доступно только чтение."));
    var device=Backups.Device(Snapshot.Serial);
    if(light!=null||incoming!=null){
     var archive=Archive(device.Serial);
     if(verifiedProfiles[profile]==null||!DeviceIdentity.Matches(verifiedProfiles[profile].Serial,device.Serial))
      verifiedProfiles[profile]=LoadArchive(archive,profile,device.Serial);
    }
    await FirmwareRgbProfile.Verify(device);
    var info=await Hid.Query(device,5);
    if(stillRequested!=null&&!stillRequested())return false;
    if(info[16]!=profile)await Hid.SelectProfile(device,profile,stillRequested!=null);
    if(confirmed!=null)confirmed();

    byte[] expected=null;
    if(light!=null&&incoming==null){
     var response=await Hid.Query(device,10);
     if(response[2]!=11)throw new IOException(L10n.T("Неверная подсветка"));
     var current=response.Skip(5).Take(11).ToArray();
     var command=SettingsCodec.PrepareLight(light,current);
     expected=SettingsCodec.LightReadback(command);
     if(!current.SequenceEqual(expected))await WriteLightConfirmed(device,command,expected);
     if(lightConfirmed!=null)lightConfirmed();
    }
    var verified=await Task.Run(()=>Backups.ReadConfirmed(device,verifiedProfiles[profile]));
    Snapshot=verified;
    if(verified.Profile!=profile||expected!=null&&!verified.Light.SequenceEqual(expected))
     throw new IOException(L10n.T("Не подтверждены профиль и подсветка."));
    verifiedProfiles[profile]=verified;
    if(incoming!=null){
     byte[] returnLight=light==null?null:SettingsCodec.LightReadback(SettingsCodec.PrepareLight(light,verified.Light));
     await incoming.StartSelected(device,verified,gate,returnLight);
     transferred=true;
    }
    return true;
   }finally{if(!transferred){gate.Release();gate.Dispose();}}
 }
 internal static async Task WriteLightConfirmed(HidDevice device,byte[] command,byte[] expected){
  await Hid.WriteLight(device,command);
  // The D18A can discard a pending settings write when it receives an early query.
  await Task.Delay(40);
  var watch=System.Diagnostics.Stopwatch.StartNew();
  do{
   var response=await Hid.Query(device,10);
   if(response[2]==11&&expected.SequenceEqual(response.Skip(5).Take(11)))return;
   await Task.Delay(8);
  }while(watch.ElapsedMilliseconds<500);
  throw new IOException(L10n.T("Не подтверждены профиль и подсветка."));
 }
 public Task ApplyKey(int index,Assignment value){return ApplyKeys(new Dictionary<int,Assignment>{{index,value}});}
 internal static Assignment ReadKey(byte[] map,int index){
  int offset=index*4;
  return new Assignment{Index=index,Type=map[offset],A=map[offset+1],B=map[offset+2],C=map[offset+3]};
 }
 public Task ApplyKeys(IDictionary<int,Assignment> assignments){
  if(Snapshot==null||Topology==null)throw new InvalidOperationException(L10n.T("Нужна проверенная карта пада."));
  if(assignments==null||assignments.Count==0)throw new ArgumentException(L10n.T("В раскладке нет изменений."));
  var keys=assignments.Keys.OrderBy(key=>key).ToArray();
  var changes=new Dictionary<int,Assignment>();
  foreach(int key in keys){
   var value=assignments[key];
   SettingsCodec.ValidateKey(key,value);
   changes.Add(key,new Assignment{Type=value.Type,A=value.A,B=value.B,C=value.C});
  }
  var table=Snapshot.Map.ToArray();
  foreach(int key in keys){
   var value=changes[key];
   Array.Copy(new[]{value.Type,value.A,value.B,value.C},0,table,key*4,4);
  }
  string label=keys.Length==1?"key-"+keys[0]:"assignment-preset";
  return Change(label,device=>Hid.WriteKeyMap(device,table),state=>state.Map=table,keys);
 }
 public Task ApplyRgb(int index,byte[] color){return ApplyRgbBatch(new Dictionary<int,byte[]>{{index,color}});}
 public Task ApplyRgbBatch(Dictionary<int,byte[]> colors,bool enableCustom=false){if(colors.Count>0&&Topology==null)throw new InvalidOperationException(L10n.T("Для цветов клавиш нужна проверенная карта устройства"));foreach(var p in colors)if(p.Key<0||p.Key>27||p.Value==null||p.Value.Length!=3)throw new InvalidOperationException(L10n.T("Неверный цвет"));if(enableCustom){var light=Snapshot.Light.ToArray();light[2]=5;light[6]=0;return ApplyLighting(light,colors);}var table=Snapshot.Rgb.ToArray();foreach(var p in colors)Array.Copy(p.Value,0,table,p.Key*3,3);return Change("rgb-selection",d=>Hid.WriteRgbTable(d,table),state=>{foreach(var p in colors)Array.Copy(p.Value,0,state.Rgb,p.Key*3,3);});}
 public Task ApplyLighting(byte[] light,Dictionary<int,byte[]> colors){light=SettingsCodec.PrepareLight(light,Snapshot.Light);SettingsCodec.ValidateLight(light);if(colors.Count>0&&Topology==null)throw new InvalidOperationException(L10n.T("Для цветов клавиш нужна проверенная карта устройства"));foreach(var pair in colors)if(pair.Key<0||pair.Key>27||pair.Value==null||pair.Value.Length!=3)throw new InvalidOperationException(L10n.T("Неверный цвет"));var table=Snapshot.Rgb.ToArray();foreach(var pair in colors)Array.Copy(pair.Value,0,table,pair.Key*3,3);return Change("lighting-preset",async d=>{if(colors.Count>0)await Hid.WriteRgbTable(d,table);await Hid.WriteLight(d,light);},s=>{foreach(var pair in colors)Array.Copy(pair.Value,0,s.Rgb,pair.Key*3,3);s.Light=SettingsCodec.LightReadback(light);});}
 public Task ApplyLight(byte[] light){light=SettingsCodec.PrepareLight(light,Snapshot.Light);SettingsCodec.ValidateLight(light);return Change("lighting",d=>Hid.WriteLight(d,light),s=>s.Light=SettingsCodec.LightReadback(light));}
 public Task ApplyMacros(byte[] blob){if(blob==null||blob.Length!=4096)throw new InvalidOperationException();foreach(var events in SettingsCodec.DecodeMacros(blob))MacroEditing.Balanced(events);return Change("macros",d=>Hid.WriteMacros(d,blob),s=>s.Macros=blob.ToArray());}
 public Task RestoreCurrent(){var saved=LoadArchive(Archive(Snapshot.Serial),Snapshot.Profile,Snapshot.Serial);for(int i=0;i<28;i++)SettingsCodec.ValidateKey(i,new Assignment{Type=saved.Map[4*i],A=saved.Map[4*i+1],B=saved.Map[4*i+2],C=saved.Map[4*i+3]});SettingsCodec.ValidateLight(saved.Light);SettingsCodec.DecodeMacros(saved.Macros);return Change("restore-profile",async d=>{await Hid.WriteKeyMap(d,saved.Map);await Hid.WriteRgbTable(d,saved.Rgb);await Hid.WriteLight(d,saved.Light);await Hid.WriteMacros(d,saved.Macros);},s=>{s.Map=saved.Map.ToArray();s.Rgb=saved.Rgb.ToArray();s.Light=saved.Light.ToArray();s.Macros=saved.Macros.ToArray();});}
 async Task Change(string label,Func<HidDevice,Task> write,Action<DeviceSnapshot> mutate,int[] restoreKeys=null){
  using(var gate=new System.Threading.Semaphore(1,1,"Local\\MacroPadStudioRead")){
   if(!gate.WaitOne(0))throw new IOException(L10n.T("Устройство занято"));
   try{
    if(Snapshot==null)throw new IOException(L10n.T("Сначала прочитайте устройство"));
    if(!FirmwareVerified)throw new IOException(L10n.T("Для этой прошивки доступно только чтение."));
    var device=Backups.Device(Snapshot.Serial);
    Archive(device.Serial);
    await FirmwareRgbProfile.Verify(device);
    var before=await Backups.Read(device);
    foreach(var pair in Snapshot.Areas())
     if(!pair.Value.SequenceEqual(before.Areas()[pair.Key]))throw new IOException(L10n.T("Настройки изменены другой программой. Перечитайте устройство."));
    string folder=Path.Combine(Backups.RootFor(device.Serial),"BeforeChanges",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+label);
    Backups.Save(before,folder);
    var expected=new DeviceSnapshot{Info=before.Info.ToArray(),Map=before.Map.ToArray(),Rgb=before.Rgb.ToArray(),Light=before.Light.ToArray(),Macros=before.Macros.ToArray(),Profile=before.Profile};
    mutate(expected);
    if((label=="lighting"||label=="lighting-preset")&&expected.Light[2]==5){
     var modeDefaults=await Hid.ReadLightDefaults(device,5);
     Array.Copy(modeDefaults,8,expected.Light,8,3);
    }
    string operation=Path.Combine(folder,"operation.txt");
    File.WriteAllText(operation,label+"\r\nStatus: starting");
    Exception failure=null;
    try{
     await write(device);
     await Task.Delay(100);
     var after=await Backups.Read(device);
     Backups.Save(after,Path.Combine(folder,"after"));
     foreach(var pair in expected.Areas())
      if(!pair.Value.SequenceEqual(after.Areas()[pair.Key]))
       throw new IOException(L10n.T("Запись не прошла проверку области ")+pair.Key+L10n.T(". Копия: ")+folder);
     Snapshot=after;
    }catch(Exception error){failure=error;}
    if(failure!=null){
     File.AppendAllText(operation,"\r\nFAILED: "+failure.Message);
     if(restoreKeys==null||ControllerConnection.IsDisconnected(failure))System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
     try{
      await RestoreKeyBatch(device,before,expected,restoreKeys);
     }catch(Exception rollback){
      throw new IOException(L10n.T("Раскладка не записалась. Восстановление не подтверждено. Копия: ")+folder,new AggregateException(failure,rollback));
     }
     File.AppendAllText(operation,"\r\nRESTORED: original assignments and other areas verified");
     throw new IOException(L10n.T("Раскладка не записалась. Прежние назначения восстановлены и проверены. Копия: ")+folder,failure);
    }
    File.AppendAllText(operation,"\r\nVERIFIED: intended change and all other areas match");
   }finally{gate.Release();}
  }
 }
 async Task RestoreKeyBatch(HidDevice device,DeviceSnapshot before,DeviceSnapshot expected,int[] keys){
  var observed=await Backups.Read(device);
  if(observed.Profile!=before.Profile||before.Areas().Any(pair=>pair.Key!="map"&&!pair.Value.SequenceEqual(observed.Areas()[pair.Key])))
   throw new IOException(L10n.T("На паде изменился профиль или данные вне раскладки."));
  for(int i=0;i<28;i++){
   var value=ReadKey(observed.Map,i).Hex;
   if(value!=ReadKey(before.Map,i).Hex&&(!keys.Contains(i)||value!=ReadKey(expected.Map,i).Hex))
    throw new IOException(L10n.T("Пад вернул неожиданные назначения."));
  }
  if(!observed.Map.SequenceEqual(before.Map))await Hid.WriteKeyMap(device,before.Map);
  var restored=await Backups.Read(device);
  if(before.Areas().Any(pair=>!pair.Value.SequenceEqual(restored.Areas()[pair.Key])))throw new IOException(L10n.T("Восстановленная раскладка отличается от резервной копии."));
  Snapshot=restored;
 }
}
}
