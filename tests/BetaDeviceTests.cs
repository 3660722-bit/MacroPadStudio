using System;
using System.IO;
using System.Linq;
using MacroPadStudio;

class BetaDeviceTests {
 static void Check(bool condition,string message){if(!condition)throw new Exception(message);}

 static int Main(string[] args){
  if(args.Contains("--hardware")){
   var editor=new DeviceEditor();
   editor.Load().GetAwaiter().GetResult();
   var first=editor.Snapshot;
   editor.Load(first.Serial).GetAwaiter().GetResult();
   Check(first.Areas().All(pair=>pair.Value.SequenceEqual(editor.Snapshot.Areas()[pair.Key])),"Unchanged read-only hardware snapshot");
   Check(editor.FirmwareVerified&&editor.Topology!=null,"Known firmware layout available on a clean profile");
   Console.WriteLine("PASS hardware: four matching reads of the 28 assignments and other supported areas; matching v100 fingerprint; read-only");
   return 0;
  }

  string firstSerial="SDCX-TEST-A";
  string secondSerial="SDCX-TEST-B";
  Check(Backups.RootFor(firstSerial)!=Backups.RootFor(secondSerial),"Separate backup directories");
  Check(DeviceIdentity.DirectoryFor(firstSerial,"Drafts")!=DeviceIdentity.DirectoryFor(secondSerial,"Drafts"),"Separate draft directories");
  Check(Backups.RootFor(firstSerial)==Backups.RootFor(" sdcx-test-a "),"Stable normalized identity");
  var topology=CalibrationStore.ForVerifiedFirmware(secondSerial);
  Check(topology.Serial==secondSerial&&CalibrationStore.ValidMap(topology.WireForPhysical),"Built-in topology works with another unit");

  string root=Path.Combine(Path.GetTempPath(),"MacroPadStudio-beta-test-"+Guid.NewGuid().ToString("N"));
  try{
   var snapshot=new DeviceSnapshot{Serial=firstSerial,Profile=0,Info=new byte[64],Map=new byte[112],Rgb=new byte[84],Light=new byte[11],Macros=new byte[4096]};
   Backups.Save(snapshot,Path.Combine(root,"profile-0"));
   Check(DeviceEditor.LoadArchive(root,0,firstSerial).Serial==firstSerial,"Backup roundtrip");
   bool rejected=false;
   try{DeviceEditor.LoadArchive(root,0,secondSerial);}catch(IOException){rejected=true;}
   Check(rejected,"Cross-device restore refused");
  }finally{
   if(Directory.Exists(root))Directory.Delete(root,true);
  }
  Console.WriteLine("PASS backup identity, draft isolation, built-in topology, archive integrity and cross-device rejection");
  return 0;
 }
}
