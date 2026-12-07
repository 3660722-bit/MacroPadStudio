using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed class InputObservation {
 public byte Type,A,B,C;public string Path,Raw,Description;
 public bool Released;
 public bool Matches(Assignment a){return a.Type==Type && a.A==A && a.B==B && a.C==C;}
}
sealed class InputMonitor:IDisposable {
 [StructLayout(LayoutKind.Sequential)]struct Registration{public ushort Page,Usage;public uint Flags;public IntPtr Target;}
 [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterRawInputDevices(Registration[] devices,uint count,uint size);
 [DllImport("user32.dll",SetLastError=true)]static extern uint GetRawInputData(IntPtr input,uint cmd,IntPtr data,ref uint size,uint header);
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern uint GetRawInputDeviceInfo(IntPtr device,uint cmd,StringBuilder name,ref uint size);
 readonly HashSet<string> paths;bool registered;readonly bool includeReleases;
 public event Action<InputObservation> Observed;
 public InputMonitor(IntPtr window,bool releases,string serial){includeReleases=releases;var devices=Hid.Enumerate();var controller=Backups.SelectDevice(devices,serial);paths=new HashSet<string>(devices.Where(d=>DeviceIdentity.Matches(d.Serial,controller.Serial)).Select(d=>Normalize(d.Path)),StringComparer.OrdinalIgnoreCase);var regs=Registrations(0x100,window);if(!RegisterRawInputDevices(regs,(uint)regs.Length,(uint)Marshal.SizeOf(typeof(Registration))))throw new System.ComponentModel.Win32Exception();registered=true;}
 static Registration[] Registrations(uint flags,IntPtr target){return new[]{new Registration{Page=1,Usage=6,Flags=flags,Target=target},new Registration{Page=12,Usage=1,Flags=flags,Target=target},new Registration{Page=1,Usage=2,Flags=flags,Target=target}};}
 static string Normalize(string path){int guid=path.IndexOf("#{",StringComparison.Ordinal);return guid>=0?path.Substring(0,guid):path;}
 public void Process(IntPtr handle){uint size=0,header=(uint)(IntPtr.Size==8?24:16);if(GetRawInputData(handle,0x10000003,IntPtr.Zero,ref size,header)!=0 || size<header || size>8192)return;IntPtr data=Marshal.AllocHGlobal((int)size);try {if(GetRawInputData(handle,0x10000003,data,ref size,header)!=size)return;int kind=Marshal.ReadInt32(data);IntPtr device=Marshal.ReadIntPtr(data,8);uint length=0;GetRawInputDeviceInfo(device,0x20000007,null,ref length);if(length==0||length>4096)return;var name=new StringBuilder((int)length+1);if(GetRawInputDeviceInfo(device,0x20000007,name,ref length)==uint.MaxValue)return;string path=name.ToString();if(!paths.Contains(Normalize(path)))return;int at=(int)header;
  if(kind==1 && size>=header+16){ushort scan=(ushort)Marshal.ReadInt16(data,at),flags=(ushort)Marshal.ReadInt16(data,at+2);bool released=(flags&1)!=0;if(released&&!includeReleases)return;int vk=(ushort)Marshal.ReadInt16(data,at+6);byte usage=vk>=0x7c&&vk<=0x87?(byte)(104+vk-0x7c):ScanUsage(scan,(flags&2)!=0);byte[] raw=new byte[16];Marshal.Copy(IntPtr.Add(data,at),raw,0,16);Emit(new InputObservation{Type=32,A=0,B=usage,C=0,Released=released,Path=path,Raw=BitConverter.ToString(raw),Description=usage==0?"Клавиатура: неизвестный scan "+scan.ToString("X2"):Assignment.Key(usage)});
  }else if(kind==2 && size>=header+8){int bytes=Marshal.ReadInt32(data,at),count=Marshal.ReadInt32(data,at+4);if(bytes<1||bytes>256||count<1||count>32||header+8+(long)bytes*count>size)return;for(int i=0;i<count;i++){byte[] raw=new byte[bytes];Marshal.Copy(IntPtr.Add(data,at+8+i*bytes),raw,0,bytes);if(path.IndexOf("col03",StringComparison.OrdinalIgnoreCase)>=0 && bytes==3){int usage=raw[1]|raw[2]<<8;if(usage==0)continue;var a=new Assignment{Type=48,A=raw[1],B=raw[2],C=0};Emit(new InputObservation{Type=48,A=a.A,B=a.B,C=0,Path=path,Raw=BitConverter.ToString(raw),Description=a.Name});}}}
 }finally{Marshal.FreeHGlobal(data);}}
 void Emit(InputObservation o){var handler=Observed;if(handler!=null)handler(o);}
 // Set-1 scan positions, independent of Num Lock and the Windows keyboard layout.
 static byte ScanUsage(ushort scan,bool ext){if(ext){switch(scan){case 0x1c:return 88;case 0x35:return 84;case 0x47:return 74;case 0x48:return 82;case 0x49:return 75;case 0x4b:return 80;case 0x4d:return 79;case 0x4f:return 77;case 0x50:return 81;case 0x51:return 78;case 0x52:return 73;case 0x53:return 76;}return 0;}switch(scan){case 0x47:return 95;case 0x48:return 96;case 0x49:return 97;case 0x4a:return 86;case 0x4b:return 92;case 0x4c:return 93;case 0x4d:return 94;case 0x4e:return 87;case 0x4f:return 89;case 0x50:return 90;case 0x51:return 91;case 0x52:return 98;case 0x53:return 99;case 0x37:return 85;case 0x45:return 83;case 0x0e:return 42;case 0x39:return 44;case 0x1c:return 40;}return 0;}
 public void Dispose(){if(registered){var regs=Registrations(1,IntPtr.Zero);RegisterRawInputDevices(regs,(uint)regs.Length,(uint)Marshal.SizeOf(typeof(Registration)));registered=false;}}
}
}
