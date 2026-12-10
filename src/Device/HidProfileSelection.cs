using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace MacroPadStudio {
public static partial class Hid {
 internal static List<HidDevice> EnumerateInterfaces(string hardwareId) {
  var result=new List<HidDevice>(); Guid g; HidD_GetHidGuid(out g); IntPtr set=SetupDiGetClassDevs(ref g,null,IntPtr.Zero,18);
  if(set==new IntPtr(-1)) throw new System.ComponentModel.Win32Exception();
  try { for(uint i=0;;i++) { InterfaceData d=new InterfaceData(); d.Size=Marshal.SizeOf(d); if(!SetupDiEnumDeviceInterfaces(set,IntPtr.Zero,ref g,i,ref d)) { if(Marshal.GetLastWin32Error()!=259) throw new System.ComponentModel.Win32Exception(); break; }
   int n; SetupDiGetDeviceInterfaceDetail(set,ref d,IntPtr.Zero,0,out n,IntPtr.Zero); IntPtr mem=Marshal.AllocHGlobal(n);
   try { Marshal.WriteInt32(mem,IntPtr.Size==8?8:6); if(!SetupDiGetDeviceInterfaceDetail(set,ref d,mem,n,out n,IntPtr.Zero)) throw new System.ComponentModel.Win32Exception(); string path=Marshal.PtrToStringUni(IntPtr.Add(mem,4));
    if(path.IndexOf(hardwareId,StringComparison.OrdinalIgnoreCase)<0) continue;
    using(var h=CreateFile(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero)) { if(h.IsInvalid) throw new System.ComponentModel.Win32Exception(); Attributes a=new Attributes(); a.Size=Marshal.SizeOf(a); if(!HidD_GetAttributes(h,ref a)) throw new IOException("HID attributes unavailable"); IntPtr p; Caps c; if(!HidD_GetPreparsedData(h,out p)) throw new IOException("HID descriptor unavailable"); try { if(HidP_GetCaps(p,out c)!=0x110000) throw new IOException("HID caps failed"); } finally { HidD_FreePreparsedData(p); }
     result.Add(new HidDevice { Path=path,Vid=a.Vendor,Pid=a.Product,Serial=Str(h,0),Product=Str(h,1),Manufacturer=Str(h,2),Usage=c.Usage,UsagePage=c.UsagePage,InputLength=c.Input,OutputLength=c.Output,FeatureLength=c.Feature }); }
   } finally { Marshal.FreeHGlobal(mem); }
  }} finally { SetupDiDestroyDeviceInfoList(set); } return result;
 }
 internal static async Task SelectProfile(HidDevice device,int profile,bool automatic){
  if(!device.Target||profile<0||profile>=6)throw new InvalidOperationException(L10n.T("Недопустимый профиль"));
  await SendOnly(device,251,new byte[]{(byte)profile});
  await Task.Delay(automatic?40:100);
  var watch=System.Diagnostics.Stopwatch.StartNew();
  do{
   var info=await Query(device,5);
   if(info[2]>=14&&info[15]==6&&info[16]==profile&&info[17]==1)return;
   await Task.Delay(16);
  }while(watch.ElapsedMilliseconds<400);
  throw new IOException(L10n.T("Переключение профиля не подтверждено"));
 }
}
}
