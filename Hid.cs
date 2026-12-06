using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace MacroPadStudio {
public sealed class HidDevice {
 public string Path, Serial, Product, Manufacturer;
 public ushort Vid, Pid, UsagePage, Usage, InputLength, OutputLength, FeatureLength;
 public bool Target { get { return Vid==0x0817 && Pid==0xd18a && !string.IsNullOrWhiteSpace(Serial) && Path!=null && Path.IndexOf("&mi_02#",StringComparison.OrdinalIgnoreCase)>=0 && UsagePage==0xff00 && Usage==2 && InputLength==65 && OutputLength==65; } }
 public override string ToString() { return string.Format("{0:X4}:{1:X4} | {2} | {3} | SN={4}\r\nUsage={5:X4}:{6:X4}, Input={7}, Output={8}, Feature={9}\r\n{10}\r\nПроверка цели: {11}",Vid,Pid,Manufacturer,Product,Serial,UsagePage,Usage,InputLength,OutputLength,FeatureLength,Path,Target ? "ПРОЙДЕНА" : L10n.T("не целевой интерфейс")); }
}
public static partial class Hid {
 [DllImport("hid.dll",SetLastError=true)] static extern bool HidD_SetOutputReport(SafeFileHandle handle,byte[] report,int length);
 // Bounded alternative-path probe: the already validated RGB20 packet, index0 only.
 internal static void WriteControlRgbDiagnostic(HidDevice d,byte red){if(!d.Target)throw new InvalidOperationException();using(var handle=CreateFile(d.Path,0xc0000000,3,IntPtr.Zero,3,0,IntPtr.Zero)){if(handle.IsInvalid)throw new System.ComponentModel.Win32Exception();var request=new byte[65];request[1]=6;request[2]=20;request[3]=3;request[9]=red;if(!HidD_SetOutputReport(handle,request,request.Length))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());}}
 // Exactly the first16 RGB entries in one vendor bulk18 packet; no tail writes.
 internal static async Task WriteKeyFrameDiagnostic(HidDevice d,byte[] frame){if(!d.Target||frame==null||frame.Length!=48)throw new InvalidOperationException();await SendOnly(d,18,new byte[]{48,0,0,0,0,0}.Concat(frame).ToArray());}
  // Experimental v100-only RAM path recovered from handler3CA0. Caller must
  // verify the installed ROM signature and own the device gate. No flash call.
  // Intended span123..155 was NOT honoured in the soak. Disabled: stale B8
  // and post-decrement73 can overrun the intended count. Never repeat as-is.
  internal static Task WriteRamLedFrameDiagnostic(HidDevice d,byte[] bgr){throw new NotSupportedException(L10n.T("RAM32 отключён: длительный тест выявил повреждение рабочего состояния. ACK не доказывает границы копирования."));}
  // Counter-compensated v100 RAM transport; verified offline and on real hardware.
  // Actual v100 handler omits B8 initialization and decrements B8 after copying.
  // Prime with an unchanged, verified RGB84 write: final block leaves B8=28.
  internal sealed class RamRgbWriter:IDisposable {
   readonly HidDevice device;readonly bool continuous;int counter=28;long frames;bool failed,disposed,inFlight;
   RamRgbWriter(HidDevice d,bool continuousSession){device=d;continuous=continuousSession;}
   internal static async Task<RamRgbWriter> Prime(HidDevice d,byte[] unchangedRgb,bool continuousSession=false){if(!d.Target)throw new InvalidOperationException();await FirmwareRgbProfile.Verify(d);await WriteRgbTable(d,unchangedRgb);return new RamRgbWriter(d,continuousSession);}
   internal async Task Write(byte[] bgr,CancellationToken cancellation=default(CancellationToken)){if(disposed||failed||inFlight||(!continuous&&frames>=512)||bgr==null||bgr.Length!=51)throw new InvalidOperationException(L10n.T("RAM-сеанс остановлен"));inFlight=true;try{byte length=(byte)((counter+51)&255);var reply=await Exchange(device,32,new byte[]{length,0x23,0xff}.Concat(bgr).ToArray(),cancellation);if(reply[2]!=1||reply[3]!=0x23||reply[4]!=0xff)throw new IOException(L10n.T("RAM ACK не совпал"));counter=(counter-1)&255;frames++;}catch{failed=true;throw;}finally{inFlight=false;}}
   public void Dispose(){disposed=true;}
  }
  // Recovery of the backed-up settings page only. Never accepts code addresses.
  internal static async Task RestoreSettingsPageDiagnostic(HidDevice d,byte[] page){if(!d.Target||page==null||page.Length!=256||page[0]!=0xaa)throw new InvalidOperationException(L10n.T("Неверная копия страницы настроек"));for(int p=0;p<256;p+=56){var block=page.Skip(p).Take(Math.Min(56,256-p)).ToArray();int offset=0x7f00+p-0x67e0;await SendOnly(d,18,new byte[]{(byte)block.Length,(byte)offset,(byte)(offset>>8),0,0,0}.Concat(block).ToArray());await Task.Delay(150);}}
 // Read-only ROM audit through the existing RGB read19 path. Address wraps in
 // the firmware's 16-bit (RGB base + offset) arithmetic. No bootloader command.
 internal static async Task<byte[]> ReadRomAuditBlock(HidDevice d,int address){if(!d.Target||address<0||address>32712)throw new InvalidOperationException("ROM audit address");int offset=(address-0x67e0)&65535;var response=await Exchange(d,19,new byte[]{58,(byte)offset,(byte)(offset>>8)});if(response[2]!=58||(response[3]|response[4]<<8)!=offset)throw new IOException("ROM audit reply mismatch");return response.Skip(8).Take(56).ToArray();}
 internal static async Task<byte[]> ReadControlInfoDiagnostic(HidDevice d){if(!d.Target)throw new InvalidOperationException(L10n.T("Неверный контроллер"));using(var handle=CreateFile(d.Path,0xc0000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero)){if(handle.IsInvalid)throw new System.ComponentModel.Win32Exception();using(var stream=new FileStream(handle,FileAccess.ReadWrite,65,true)){if(!HidD_FlushQueue(handle))throw new IOException(L10n.T("Очередь HID не очищена"));var request=new byte[65];request[1]=6;request[2]=5;if(!HidD_SetOutputReport(handle,request,request.Length))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());var response=new byte[65];var read=stream.ReadAsync(response,0,65);if(await Task.WhenAny(read,Task.Delay(1800))!=read)throw new TimeoutException(L10n.T("Нет ответа на управляющий запрос"));if(await read!=65||response[0]!=0||response[1]!=0xaa||response[2]!=5)throw new IOException(L10n.T("Неожиданный управляющий ответ: ")+BitConverter.ToString(response));return response.Skip(1).ToArray();}}}
 // Isolated diagnostic transport: only command20 for RGB index0; not used by effects.
 internal sealed class SingleRgbDiagnosticWriter:IDisposable {
  readonly FileStream stream;readonly SafeFileHandle handle;
  internal SingleRgbDiagnosticWriter(HidDevice d){if(!d.Target)throw new InvalidOperationException(L10n.T("Неверный контроллер"));handle=CreateFile(d.Path,0xc0000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);if(handle.IsInvalid){handle.Dispose();throw new System.ComponentModel.Win32Exception();}stream=new FileStream(handle,FileAccess.ReadWrite,65,true);}
  internal async Task Write(byte red){var report=new byte[65];report[1]=6;report[2]=20;report[3]=3;report[9]=red;var sent=stream.WriteAsync(report,0,65);if(await Task.WhenAny(sent,Task.Delay(1500))!=sent)throw new TimeoutException(L10n.T("Тайм-аут диагностической записи"));await sent;}
  internal async Task WriteChangedKey(int index,byte[] rgb){if(index<0||index>=16||rgb==null||rgb.Length!=3)throw new InvalidOperationException();if(!HidD_FlushQueue(handle))throw new IOException(L10n.T("Не очищена очередь"));var report=new byte[65];report[1]=6;report[2]=20;report[3]=3;report[4]=(byte)(index*3);Array.Copy(rgb,0,report,9,3);var sent=stream.WriteAsync(report,0,65);if(await Task.WhenAny(sent,Task.Delay(1500))!=sent)throw new TimeoutException("RGB send");await sent;var deadline=DateTime.UtcNow.AddMilliseconds(1800);while(DateTime.UtcNow<deadline){var response=new byte[65];var read=stream.ReadAsync(response,0,65);if(await Task.WhenAny(read,Task.Delay(Math.Max(1,(int)(deadline-DateTime.UtcNow).TotalMilliseconds)))!=read)throw new TimeoutException("RGB ACK");if(await read!=65||response[0]!=0)throw new IOException(L10n.T("Размер RGB ACK"));if(response[1]==0xaa&&response[2]==0xfa)continue;if(response[1]!=0xaa||response[2]!=20||response[3]!=1||response[4]!=index*3||!response.Skip(9).Take(3).SequenceEqual(rgb))throw new IOException(L10n.T("RGB ACK не совпал"));return;}throw new TimeoutException("RGB ACK");}
  internal async Task<byte[]> ObserveWriteReply(byte red){if(!HidD_FlushQueue(handle))throw new IOException(L10n.T("Не очищена диагностическая очередь"));await Write(red);var deadline=DateTime.UtcNow.AddMilliseconds(1800);while(DateTime.UtcNow<deadline){var report=new byte[65];var read=stream.ReadAsync(report,0,65);if(await Task.WhenAny(read,Task.Delay(Math.Max(1,(int)(deadline-DateTime.UtcNow).TotalMilliseconds)))!=read)throw new TimeoutException(L10n.T("RGB-запись не прислала ответ"));if(await read!=65||report[0]!=0)throw new IOException(L10n.T("Неверный входной отчёт"));if(report[1]==0xaa&&report[2]==0xfa)continue;return report;}throw new TimeoutException(L10n.T("Ответ RGB не получен"));}
  public void Dispose(){stream.Dispose();}
 }
 internal static SingleRgbDiagnosticWriter OpenSingleRgbDiagnostic(HidDevice d){return new SingleRgbDiagnosticWriter(d);}
 internal sealed class RgbFrameWriter:IDisposable {
  readonly HidDevice device;readonly DeviceSnapshot expected;readonly RamRgbWriter transport;bool disposed;
  internal RgbFrameWriter(HidDevice d,DeviceSnapshot snapshot,RamRgbWriter ram){device=d;expected=snapshot;transport=ram;}
  internal async Task Write(byte[] frame,int[] wires,CancellationToken cancellation){if(disposed||frame==null||frame.Length!=48||wires==null||wires.Length!=16||wires.Distinct().Count()!=16||wires.Any(x=>x<0||x>=16))throw new InvalidOperationException(L10n.T("Неверный кадр"));var bgr=new byte[51];for(int i=0;i<16;i++){int at=FirmwareRgbProfile.LedMap[wires[i]]*3;bgr[at]=frame[i*3+2];bgr[at+1]=frame[i*3+1];bgr[at+2]=frame[i*3];}await transport.Write(bgr,cancellation);await Task.Delay(4,cancellation);if(!expected.Info.SequenceEqual(await Query(device,5,cancellation)))throw new IOException(L10n.T("Изменился профиль или состояние пада. Передача остановлена."));var light=await Query(device,10,cancellation);if(!expected.Light.SequenceEqual(light.Skip(5).Take(11)))throw new IOException(L10n.T("Изменились параметры подсветки. Передача остановлена."));}
  public void Dispose(){disposed=true;transport.Dispose();}
 }
 internal static RgbFrameWriter OpenRgbFrames(HidDevice d,byte[] obsolete){throw new NotSupportedException(L10n.T("Старые сравнения flash-передачи отключены. Используйте проверенный RAM-транспорт."));}
 internal static async Task<RgbFrameWriter> OpenRgbFrames(HidDevice d,DeviceSnapshot snapshot){if(!d.Target||snapshot==null||snapshot.Rgb==null||snapshot.Rgb.Length!=84)throw new InvalidOperationException(L10n.T("Неверная копия RGB"));return new RgbFrameWriter(d,snapshot,await RamRgbWriter.Prime(d,snapshot.Rgb,true));}
 [StructLayout(LayoutKind.Sequential)] struct InterfaceData { public int Size; public Guid ClassGuid; public int Flags; public IntPtr Reserved; }
 [StructLayout(LayoutKind.Sequential)] struct Attributes { public int Size; public ushort Vendor, Product, Version; }
 [StructLayout(LayoutKind.Sequential)] struct Caps { public ushort Usage, UsagePage, Input, Output, Feature; [MarshalAs(UnmanagedType.ByValArray,SizeConst=17)] public ushort[] Reserved; public ushort A,B,C,D,E,F,G,H,I,J; }
 [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr SetupDiGetClassDevs(ref Guid g,string e,IntPtr w,uint flags);
 [DllImport("setupapi.dll",SetLastError=true)] static extern bool SetupDiEnumDeviceInterfaces(IntPtr s,IntPtr d,ref Guid g,uint i,ref InterfaceData data);
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr s,ref InterfaceData d,IntPtr detail,int size,out int required,IntPtr info);
 [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
 [DllImport("hid.dll")] static extern bool HidD_GetAttributes(SafeFileHandle h,ref Attributes a);
 [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h,out IntPtr p);
 [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
 [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p,out Caps c);
 [DllImport("hid.dll")] static extern bool HidD_GetSerialNumberString(SafeFileHandle h,byte[] b,int n);
 [DllImport("hid.dll")] static extern bool HidD_GetProductString(SafeFileHandle h,byte[] b,int n);
 [DllImport("hid.dll")] static extern bool HidD_GetManufacturerString(SafeFileHandle h,byte[] b,int n);
 [DllImport("hid.dll")] static extern bool HidD_FlushQueue(SafeFileHandle h);
 static string Str(SafeFileHandle h,int kind) { byte[] b=new byte[512]; bool ok=kind==0 ? HidD_GetSerialNumberString(h,b,b.Length) : kind==1 ? HidD_GetProductString(h,b,b.Length) : HidD_GetManufacturerString(h,b,b.Length); return ok ? Encoding.Unicode.GetString(b).TrimEnd('\0') : ""; }
 public static List<HidDevice> Enumerate() {
  var result=new List<HidDevice>(); Guid g; HidD_GetHidGuid(out g); IntPtr set=SetupDiGetClassDevs(ref g,null,IntPtr.Zero,18);
  if(set==new IntPtr(-1)) throw new System.ComponentModel.Win32Exception();
  try { for(uint i=0;;i++) { InterfaceData d=new InterfaceData(); d.Size=Marshal.SizeOf(d); if(!SetupDiEnumDeviceInterfaces(set,IntPtr.Zero,ref g,i,ref d)) { if(Marshal.GetLastWin32Error()!=259) throw new System.ComponentModel.Win32Exception(); break; }
   int n; SetupDiGetDeviceInterfaceDetail(set,ref d,IntPtr.Zero,0,out n,IntPtr.Zero); IntPtr mem=Marshal.AllocHGlobal(n);
   try { Marshal.WriteInt32(mem,IntPtr.Size==8?8:6); if(!SetupDiGetDeviceInterfaceDetail(set,ref d,mem,n,out n,IntPtr.Zero)) throw new System.ComponentModel.Win32Exception(); string path=Marshal.PtrToStringUni(IntPtr.Add(mem,4));
    if(!path.ToLowerInvariant().Contains("vid_0817&pid_d18a")) continue;
    using(var h=CreateFile(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero)) { if(h.IsInvalid) throw new System.ComponentModel.Win32Exception(); Attributes a=new Attributes(); a.Size=Marshal.SizeOf(a); if(!HidD_GetAttributes(h,ref a)) throw new IOException("HID attributes unavailable"); IntPtr p; Caps c; if(!HidD_GetPreparsedData(h,out p)) throw new IOException("HID descriptor unavailable"); try { if(HidP_GetCaps(p,out c)!=0x110000) throw new IOException("HID caps failed"); } finally { HidD_FreePreparsedData(p); }
     result.Add(new HidDevice { Path=path,Vid=a.Vendor,Pid=a.Product,Serial=Str(h,0),Product=Str(h,1),Manufacturer=Str(h,2),Usage=c.Usage,UsagePage=c.UsagePage,InputLength=c.Input,OutputLength=c.Output,FeatureLength=c.Feature }); }
   } finally { Marshal.FreeHGlobal(mem); }
  }} finally { SetupDiDestroyDeviceInfoList(set); } return result;
 }
 // Fixed info/light queries and separately bounded D18A map reads. No generic send API.
 public static Task<byte[]> Query(HidDevice d,byte command){return Query(d,command,CancellationToken.None);}
 static async Task<byte[]> Query(HidDevice d,byte command,CancellationToken cancellation) {
  if(!d.Target || (command!=5 && command!=10)) throw new InvalidOperationException(L10n.T("Команда или устройство запрещены"));
  return await Exchange(d,command,new byte[0],cancellation);
 }
 public static async Task<byte[]> ReadMapBlock(HidDevice d,int offset) {
  if(!d.Target || (offset!=0 && offset!=56)) throw new InvalidOperationException(L10n.T("Недопустимый блок D18A"));
  var response=await Exchange(d,8,new byte[]{58,(byte)offset,0,0,0});
  if(response[2]!=58 || (response[3]|response[4]<<8)!=offset)throw new IOException(L10n.T("Не совпали длина/смещение блока: ")+BitConverter.ToString(response));
  return response;
 }
 public static async Task<byte[]> ReadRegionBlock(HidDevice d,string area,int offset) {
  if(!d.Target)throw new InvalidOperationException(L10n.T("Устройство не подтверждено"));
  byte command;int total;bool table=false;
  switch(area){case "rgb":command=19;total=84;table=true;break;case "macros":command=12;total=4096;break;case "url":command=65;total=128;break;case "factory":command=7;total=576;break;default:throw new InvalidOperationException(L10n.T("Область запрещена"));}
  if(offset<0||offset>=total||offset%56!=0)throw new InvalidOperationException(L10n.T("Смещение запрещено"));
  int length=Math.Min(56,total-offset);var response=await Exchange(d,command,new byte[]{(byte)(table?58:area=="factory"?56:length),(byte)offset,(byte)(offset>>8)});
  if(response[2]!=(table?58:area=="factory"?56:length))throw new IOException(L10n.T("Длина области не совпала"));
  if((response[3]|response[4]<<8)!=offset)throw new IOException(L10n.T("Смещение ответа не совпало: ")+BitConverter.ToString(response));
  return response;
 }
 internal static async Task SelectProfileForBackup(HidDevice d,int profile){if(!d.Target||profile<0||profile>5)throw new InvalidOperationException(L10n.T("Недопустимый профиль"));await SendOnly(d,251,new byte[]{(byte)profile});await Task.Delay(100);var info=await Query(d,5);if(info[16]!=profile)throw new IOException(L10n.T("Переключение профиля не подтверждено"));}
 public static async Task<byte[]> ReadLightDefaults(HidDevice d,int mode){if(!d.Target||mode<0||mode>5)throw new InvalidOperationException(L10n.T("Неподдерживаемый режим подсветки"));var payload=await Exchange(d,22,new byte[]{0,0,0,1,0,(byte)mode});if(payload[2]<11)throw new IOException(L10n.T("Неполные параметры режима подсветки"));var config=payload.Skip(5).Take(11).ToArray();config[2]=(byte)mode;SettingsCodec.ValidateLight(config);return config;}
 internal static async Task WriteKeyMap(HidDevice device,byte[] table){
  const int blockLength=56;
  if(!device.Target||table==null||table.Length!=112)throw new InvalidOperationException(L10n.T("Неверная таблица назначений"));
  for(int offset=0;offset<table.Length;offset+=blockLength){
   var block=table.Skip(offset).Take(blockLength).ToArray();
   // D18A v100 subtracts three from the length and starts copying at payload byte 8.
   await SendOnly(device,9,new byte[]{(byte)(block.Length+3),(byte)offset,0,0,0,0}.Concat(block).ToArray());
   await Task.Delay(100);
   var readback=await ReadMapBlock(device,offset);
   if(!block.SequenceEqual(readback.Skip(8).Take(block.Length)))throw new IOException(L10n.T("Пад не подтвердил блок назначений: ")+offset);
  }
 }
 internal static async Task WriteRgb(HidDevice d,int index,byte[] rgb){if(!d.Target||index<0||index>=28||rgb==null||rgb.Length!=3)throw new InvalidOperationException(L10n.T("Неверный цвет элемента"));await SendOnly(d,20,new byte[]{3,(byte)(index*3),0,0,0,0,rgb[0],rgb[1],rgb[2]});}
 internal static async Task WriteRgbTable(HidDevice d,byte[] table,int settle=100){if(settle!=20&&settle!=100)throw new InvalidOperationException(L10n.T("Неверный интервал RGB"));if(!d.Target||table==null||table.Length!=84)throw new InvalidOperationException(L10n.T("Неверная таблица RGB"));for(int offset=0;offset<84;offset+=56){var block=table.Skip(offset).Take(Math.Min(56,84-offset)).ToArray();await SendOnly(d,18,new byte[]{(byte)block.Length,(byte)offset,0,0,0,0}.Concat(block).ToArray());await Task.Delay(settle);var check=await ReadRegionBlock(d,"rgb",offset);if(!block.SequenceEqual(check.Skip(8).Take(block.Length)))throw new IOException(L10n.T("Устройство не подтвердило блок RGB. Запись остановлена."));}}
 internal static async Task WriteLight(HidDevice d,byte[] light){SettingsCodec.ValidateLight(light);if(!d.Target)throw new InvalidOperationException();await SendOnly(d,11,new byte[]{11,0,0}.Concat(light).ToArray());}
 internal static async Task WriteMacros(HidDevice d,byte[] blob){if(!d.Target||blob==null||blob.Length!=4096)throw new InvalidOperationException(L10n.T("Неверная область макросов"));for(int p=0;p<4096;p+=59){var block=blob.Skip(p).Take(Math.Min(59,4096-p)).ToArray();await SendOnly(d,13,new byte[]{(byte)block.Length,(byte)p,(byte)(p>>8)}.Concat(block).ToArray());await Task.Delay(60);}}
 static async Task SendOnly(HidDevice d,byte command,byte[] arguments){using(var h=CreateFile(d.Path,0xc0000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero)){if(h.IsInvalid)throw new System.ComponentModel.Win32Exception();using(var stream=new FileStream(h,FileAccess.ReadWrite,65,true)){byte[] request=new byte[65];request[1]=6;request[2]=command;Array.Copy(arguments,0,request,3,arguments.Length);await CompleteHidIo(h,stream.WriteAsync(request,0,65),1500,CancellationToken.None,L10n.T("Передача не подтверждена; состояние требует повторного чтения"));}}}
 static async Task<byte[]> Exchange(HidDevice d,byte command,byte[] arguments,CancellationToken cancellation=default(CancellationToken)) {
  cancellation.ThrowIfCancellationRequested();
  using(var h=CreateFile(d.Path,0xc0000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero)) {
   if(h.IsInvalid) throw new System.ComponentModel.Win32Exception();
   using(var stream=new FileStream(h,FileAccess.ReadWrite,65,true)) {
    if(!HidD_FlushQueue(h)) throw new IOException(L10n.T("Не удалось очистить очередь HID"));
    byte[] request=new byte[65]; request[1]=6; request[2]=command;Array.Copy(arguments,0,request,3,arguments.Length);
    await CompleteHidIo(h,stream.WriteAsync(request,0,65,cancellation),1500,cancellation,L10n.T("Тайм-аут отправки запроса"));
    var replyClock=System.Diagnostics.Stopwatch.StartNew();
    while(replyClock.ElapsedMilliseconds<1800) {
     byte[] response=new byte[65];
     var read=stream.ReadAsync(response,0,65,cancellation);
     await CompleteHidIo(h,read,Math.Max(1,1800-(int)replyClock.ElapsedMilliseconds),cancellation,L10n.T("Нет ответа HID"));
     int count=await read;
     if(count!=65 || response[0]!=0) throw new IOException(L10n.T("Неверный размер или Report ID"));
     if(response[1]==0xaa && response[2]==0xfa) continue;
     if(response[1]!=0xaa || response[2]!=(command==8?7:command)) throw new IOException(L10n.T("Неожиданный ответ: ")+BitConverter.ToString(response));
     byte[] payload=new byte[64]; Array.Copy(response,1,payload,0,64); return payload;
    } throw new TimeoutException();
   }
  }
 }
 [DllImport("kernel32.dll",SetLastError=true)]
 static extern bool CancelIoEx(SafeFileHandle handle,IntPtr overlapped);

 static async Task CompleteHidIo(SafeFileHandle handle,Task operation,int timeout,CancellationToken cancellation,string message){
  if(operation.IsCompleted){await operation;cancellation.ThrowIfCancellationRequested();return;}
  using(var deadline=CancellationTokenSource.CreateLinkedTokenSource(cancellation)){
   deadline.CancelAfter(timeout);
   // Wait for the driver to finish cancellation before this handle can be reused or closed.
   using(deadline.Token.Register(()=>CancelIoEx(handle,IntPtr.Zero))){
    try{await operation.ConfigureAwait(false);}
    catch{
     cancellation.ThrowIfCancellationRequested();
     if(deadline.IsCancellationRequested)throw new TimeoutException(message);
     throw;
    }
   }
   cancellation.ThrowIfCancellationRequested();
   if(deadline.IsCancellationRequested)throw new TimeoutException(message);
  }
 }
}
}
