using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace MacroPadStudio {
sealed class LenovoLampArray:IDisposable {
 const int LampsPerReport=8;
 const int LampReportSize=51;
 const int OwnerReportSize=960;
 readonly SafeFileHandle lamps,controller;
 readonly Lamp[] lampMap;

 bool ownsLamps;

 sealed class Lamp {
  internal ushort Id;
  internal uint X,Y;
  internal byte Red,Green,Blue,Intensity;
  internal bool Key;
  internal int SceneRow,SceneColumn;
 }

 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
 [DllImport("hid.dll",SetLastError=true)]
 [return:MarshalAs(UnmanagedType.U1)]
 static extern bool HidD_GetFeature(SafeFileHandle handle,byte[] report,int length);
 [DllImport("hid.dll",SetLastError=true)]
 [return:MarshalAs(UnmanagedType.U1)]
 static extern bool HidD_SetFeature(SafeFileHandle handle,byte[] report,int length);

 internal int LampCount {get{return lampMap.Length;}}
 internal int KeyCount {get{return lampMap.Count(lamp=>lamp.Key);}}
 internal int IntervalMs {get;private set;}

 internal LenovoLampArray() {
  var lampDevice=Hid.EnumerateInterfaces("vid_048d&pid_c193&mi_01#")
   .SingleOrDefault(d=>d.Vid==0x048d&&d.Pid==0xc193&&d.UsagePage==0x59&&d.Usage==1&&d.FeatureLength==LampReportSize);
  var ownerDevice=Hid.EnumerateInterfaces("vid_048d&pid_c197&col02#")
   .SingleOrDefault(d=>d.Vid==0x048d&&d.Pid==0xc197&&d.UsagePage==0xff89&&d.Usage==7&&d.FeatureLength==OwnerReportSize);
  if(lampDevice==null||ownerDevice==null)throw new IOException(L10n.T("Поддерживаемая клавиатура Lenovo не найдена."));
  lamps=Open(lampDevice.Path);
  try {
   var info=Get(lamps,LampReportSize,1);
   int count=U16(info,1);
   if(count<100||count>400)throw new IOException(L10n.T("Неожиданная карта подсветки Lenovo."));
   IntervalMs=Math.Max(40,(int)Math.Min(1000,Math.Ceiling(U32(info,19)/1000.0)));

   var startRequest=new byte[LampReportSize];
   startRequest[0]=2;
   Set(lamps,startRequest);
   var discovered=new Lamp[count];
   for(int i=0;i<count;i++) {
    var attributes=Get(lamps,LampReportSize,3);
    if(U16(attributes,1)!=i) {
     var request=new byte[LampReportSize];
     request[0]=2;
     PutId(request,1,i);
     Set(lamps,request);
     attributes=Get(lamps,LampReportSize,3);
    }
    if(U16(attributes,1)!=i)throw new IOException(L10n.T("Неожиданная карта подсветки Lenovo."));
    if(attributes[27]==0||attributes[23]<2||attributes[24]<2||attributes[25]<2)continue;
    discovered[i]=new Lamp{Id=(ushort)i,X=U32(attributes,3),Y=U32(attributes,7),
     Red=(byte)(attributes[23]-1),Green=(byte)(attributes[24]-1),Blue=(byte)(attributes[25]-1),
     Intensity=(byte)(attributes[26]>1?attributes[26]-1:1),Key=(U32(attributes,19)&1)!=0};
   }
   lampMap=discovered.Where(lamp=>lamp!=null).ToArray();
   var keys=lampMap.Where(lamp=>lamp.Key).ToArray();
   if(keys.Length<50)throw new IOException(L10n.T("Неожиданная карта подсветки Lenovo."));
   // The LampArray reports positions in micrometers. Use letter-key pitch so
   // wide keys and the navigation gaps don't stretch adjacent tiles.
   var rows=keys.GroupBy(lamp=>lamp.Y).Where(row=>row.Count()>=8).OrderBy(row=>row.Key).ToArray();
   if(rows.Length!=6)throw new IOException(L10n.T("Неожиданная карта подсветки Lenovo."));
   double left=rows[1].Min(lamp=>lamp.X);
   var centers=rows[2].Select(lamp=>lamp.X).OrderBy(x=>x).ToArray();
   var gaps=centers.Skip(1).Select((x,i)=>x-centers[i]).OrderBy(gap=>gap).ToArray();
   double pitch=gaps[gaps.Length/2];
   if(pitch<=0)throw new IOException(L10n.T("Неожиданная карта подсветки Lenovo."));
   foreach(var lamp in lampMap){
    int row=0;
    for(int i=1;i<rows.Length;i++)
     if(Math.Abs((double)lamp.Y-rows[i].Key)<Math.Abs((double)lamp.Y-rows[row].Key))row=i;
    int column=(int)Math.Round((lamp.X-left)/pitch);
    lamp.SceneRow=row;
    lamp.SceneColumn=column;
   }
   controller=Open(ownerDevice.Path);
  }catch{
   lamps.Dispose();
   throw;
  }
 }

 internal void Write(ChromaFrame frame) {
  if(!ownsLamps) {
   SetOwner(false);
   ownsLamps=true;
   SetAutonomous(false);
  }

  var scene=frame.Scene(KeyboardLayout.Laptop);
  byte[] data=new byte[LampReportSize];
  data[0]=4;
  for(int start=0;start<lampMap.Length;start+=LampsPerReport) {
   int count=Math.Min(LampsPerReport,lampMap.Length-start);
   data[1]=(byte)count;
   data[2]=(byte)(start+count==lampMap.Length?1:0);
   for(int i=0;i<count;i++) {
    var lamp=lampMap[start+i];
    PutId(data,3+2*i,lamp.Id);
    int color=ChromaLayout.KeyboardColor(frame,scene,lamp.SceneRow,lamp.SceneColumn,!lamp.Key);
    int at=3+2*LampsPerReport+4*i;
    data[at]=Scale((byte)color,lamp.Red);
    data[at+1]=Scale((byte)(color>>8),lamp.Green);
    data[at+2]=Scale((byte)(color>>16),lamp.Blue);
    data[at+3]=lamp.Intensity;
   }
   Set(lamps,data);
  }
 }

 void SetOwner(bool firmware){
  var report=new byte[OwnerReportSize];
  report[0]=7;
  report[1]=0xaa;
  report[2]=2;
  report[4]=(byte)(firmware?1:0);
  Set(controller,report);
 }
 void SetAutonomous(bool enabled){
  var report=new byte[LampReportSize];
  report[0]=6;
  report[1]=(byte)(enabled?1:0);
  Set(lamps,report);
 }
 public void Dispose(){
  try{
   if(ownsLamps){
    try{SetAutonomous(true);}finally{SetOwner(true);}
   }
  }finally{controller.Dispose();lamps.Dispose();}
 }
 static SafeFileHandle Open(string path){
  var handle=CreateFile(path,0xc0000000,3,IntPtr.Zero,3,0,IntPtr.Zero);
  if(!handle.IsInvalid)return handle;
  int error=Marshal.GetLastWin32Error();
  handle.Dispose();
  throw new Win32Exception(error);
 }
 static byte[] Get(SafeFileHandle handle,int size,byte id){
  var report=new byte[size];
  report[0]=id;
  if(!HidD_GetFeature(handle,report,size))throw new Win32Exception(Marshal.GetLastWin32Error());
  if(report[0]!=id)throw new IOException(L10n.T("Неожиданный ответ подсветки Lenovo."));
  return report;
 }
 static void Set(SafeFileHandle handle,byte[] report){
  if(!HidD_SetFeature(handle,report,report.Length))throw new Win32Exception(Marshal.GetLastWin32Error());
 }
 static void PutId(byte[] report,int at,int id){report[at]=(byte)id;report[at+1]=(byte)(id>>8);}
 static ushort U16(byte[] b,int at){return BitConverter.ToUInt16(b,at);}
 static uint U32(byte[] b,int at){return BitConverter.ToUInt32(b,at);}
 static byte Scale(byte channel,byte maximum){return (byte)((channel*(int)maximum+127)/255);}
}
}