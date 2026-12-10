using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace MacroPadStudio {
public sealed class DeviceSnapshot {
 public int Profile;public string Serial;public byte[] Info,Map,Rgb,Light,Macros;public string Folder;
 public static string Sha(byte[] data){using(var s=SHA256.Create())return BitConverter.ToString(s.ComputeHash(data)).Replace("-","");}
 public Dictionary<string,byte[]> Areas(){return new Dictionary<string,byte[]>{{"info",Info},{"map",Map},{"rgb",Rgb},{"light",Light},{"macros",Macros}};}
}
public static class Backups {
 internal static string RootFor(string serial){return DeviceIdentity.DirectoryFor(serial,"Backups");}
 public static DeviceSnapshot Current;public static string LatestFolder;
 public static HidDevice Device(string expectedSerial=null){return SelectDevice(Hid.Enumerate(),expectedSerial);}
 public static HidDevice SelectDevice(IEnumerable<HidDevice> devices,string expectedSerial=null){var ds=devices.Where(x=>x.Target).ToArray();if(ds.Length==0)throw new ControllerUnavailableException();if(ds.Length>1)throw new IOException(L10n.T("Найдено несколько управляющих интерфейсов SDCX. Операция остановлена, чтобы не выбрать неверный."));if(expectedSerial!=null&&!DeviceIdentity.Matches(expectedSerial,ds[0].Serial))throw new IOException(L10n.T("Подключён другой пад. Перечитайте устройство перед изменениями."));return ds[0];}
 static async Task<byte[]> ReadArea(HidDevice d,string area,int size){byte[] b=new byte[size];for(int p=0;p<size;p+=56){var response=area=="map"?await Hid.ReadMapBlock(d,p):await Hid.ReadRegionBlock(d,area,p);Array.Copy(response,8,b,p,Math.Min(56,size-p));}return b;}
 internal static async Task<byte[]> ReadLight(HidDevice device){
  var response=await Hid.Query(device,10);
  if(response[2]!=11)throw new IOException(L10n.T("Неверная подсветка"));
  return response.Skip(5).Take(11).ToArray();
 }
 internal static async Task<bool> MatchesWaveLighting(HidDevice device,DeviceSnapshot expected){
  // A handoff restores only the lighting. Fresh full configuration is required
  // on entry to the destination bank and before all assignment/macro writes.
  return expected.Info.SequenceEqual(await Hid.Query(device,5))&&
   expected.Light.SequenceEqual(await ReadLight(device))&&
   expected.Rgb.SequenceEqual(await ReadArea(device,"rgb",expected.Rgb.Length))&&
   expected.Map.SequenceEqual(await ReadArea(device,"map",expected.Map.Length))&&
   expected.Info.SequenceEqual(await Hid.Query(device,5));
 }
 static async Task<DeviceSnapshot> ReadPass(HidDevice device,byte[] info){
  return new DeviceSnapshot{Serial=device.Serial,Profile=info[16],Info=info,
   Light=await ReadLight(device),Map=await ReadArea(device,"map",112),
   Rgb=await ReadArea(device,"rgb",84),Macros=await ReadArea(device,"macros",4096)};
 }
 public static Task<DeviceSnapshot> Read(HidDevice device){return ReadConfirmed(device,null);}
 // A previous double-read is usable only if every area still matches a fresh read.
 internal static async Task<DeviceSnapshot> ReadConfirmed(HidDevice device,DeviceSnapshot previous){
  var info=await Hid.Query(device,5);
  if(info[2]<14||(info[7]|info[8]<<8)!=0xd18a||info[15]!=6||info[16]>=6||info[17]!=1)
   throw new IOException(L10n.T("Неверные сведения устройства"));
  var live=await ReadPass(device,info);
  if(previous==null||previous.Profile!=live.Profile||!DeviceIdentity.Matches(previous.Serial,device.Serial)){
   var second=await ReadPass(device,info);
   var secondAreas=second.Areas();
   foreach(var pair in live.Areas())
    if(!pair.Value.SequenceEqual(secondAreas[pair.Key]))throw new IOException(L10n.T("Два чтения не совпали: ")+pair.Key);
  }else{
   var known=previous.Areas();
   foreach(var pair in live.Areas()){
    if(pair.Key=="info"||pair.Value.SequenceEqual(known[pair.Key]))continue;
    var again=pair.Key=="light"?await ReadLight(device):await ReadArea(device,pair.Key,pair.Value.Length);
    if(!pair.Value.SequenceEqual(again))throw new IOException(L10n.T("Два чтения не совпали: ")+pair.Key);
   }
  }
  if(!info.SequenceEqual(await Hid.Query(device,5)))throw new IOException(L10n.T("Состояние изменилось во время чтения"));
  return live;
 }
 public static void Save(DeviceSnapshot s,string folder){if(string.IsNullOrWhiteSpace(s.Serial))throw new IOException(L10n.T("Копия без идентификатора устройства"));Directory.CreateDirectory(folder);s.Folder=folder;var hashes=new Dictionary<string,string>();var sizes=new Dictionary<string,int>();foreach(var pair in s.Areas()){File.WriteAllBytes(Path.Combine(folder,pair.Key+".bin"),pair.Value);hashes[pair.Key]=DeviceSnapshot.Sha(pair.Value);sizes[pair.Key]=pair.Value.Length;}
  File.WriteAllText(Path.Combine(folder,"manifest.json"),new JavaScriptSerializer().Serialize(new{Format=1,Serial=s.Serial,Vid="0817",Pid="D18A",Profile=s.Profile,Layer=0,CreatedUtc=DateTime.UtcNow.ToString("o"),VerifiedDoubleRead=true,Hashes=hashes,Sizes=sizes,Excluded="URL/OEM read timed out on this firmware; auto-sleep not present in 14-byte info. These writes are disabled.",FullFirmwareImage=false}));
  foreach(var pair in s.Areas())if(!pair.Value.SequenceEqual(File.ReadAllBytes(Path.Combine(folder,pair.Key+".bin"))))throw new IOException(L10n.T("Проверка сохранённого файла не прошла"));}
 public static async Task<string> CreateAll(Action<string> progress,string expectedSerial=null){using(var gate=new System.Threading.Semaphore(1,1,"Local\\MacroPadStudioRead")){if(!gate.WaitOne(0))throw new IOException(L10n.T("Устройство занято другой операцией"));try{var d=Device(expectedSerial);await FirmwareRgbProfile.Verify(d);var root=RootFor(d.Serial);var original=await Hid.Query(d,5);if(original[15]!=6||original[17]!=1)throw new IOException(L10n.T("Неожиданное число профилей/слоёв; обход остановлен"));int origin=original[16];string folder=Path.Combine(root,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));Directory.CreateDirectory(folder);LatestFolder=folder;File.WriteAllText(Path.Combine(folder,"status.txt"),"IN PROGRESS; original profile="+origin);progress(L10n.T("Читаю исходный профиль дважды…"));var baseline=await Read(d);Save(baseline,Path.Combine(folder,"profile-"+origin));Current=baseline;
  Exception failure=null;try{for(int profile=0;profile<6;profile++){if(profile==origin)continue;progress(L10n.T("Резервная копия: профиль ")+(profile+1)+L10n.T(" из 6…"));File.AppendAllText(Path.Combine(folder,"profile-journal.txt"),DateTime.UtcNow.ToString("o")+" select "+profile+"\r\n");await Hid.SelectProfileForBackup(d,profile);var snapshot=await Read(d);if(snapshot.Profile!=profile)throw new IOException(L10n.T("Профиль при копировании изменился"));Save(snapshot,Path.Combine(folder,"profile-"+profile));}}
  catch(Exception e){failure=e;}{progress(L10n.T("Возвращаю исходный профиль…"));await Hid.SelectProfileForBackup(d,origin);var restored=await Read(d);foreach(var pair in baseline.Areas())if(!pair.Value.SequenceEqual(restored.Areas()[pair.Key]))throw new IOException(L10n.T("Исходный профиль после обхода не совпал: ")+pair.Key);Current=restored;Current.Folder=baseline.Folder;}
  if(failure!=null){File.WriteAllText(Path.Combine(folder,"status.txt"),"PARTIAL; original profile restored. "+failure);throw failure;}
  File.WriteAllText(Path.Combine(folder,"status.txt"),"VERIFIED: six profiles, double read, saved files checked; original profile restored. URL/OEM and unsupported sleep settings excluded. No assignment/RGB/macro changes.");File.WriteAllText(Path.Combine(root,"latest.txt"),folder);progress(L10n.T("Резервная копия шести профилей готова. Исходный профиль восстановлен."));return folder;
 }finally{gate.Release();}}}
}
}
