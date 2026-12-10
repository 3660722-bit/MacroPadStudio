using System;
using System.Linq;
using MacroPadStudio;

static class ProfileLightingTransitionTests {
 static void Main(){
  var off=LightingPreset.All().Single(p=>p.Name=="Без подсветки");
  foreach(byte mode in new byte[]{0,1,5}){
   var original=new byte[]{1,0,mode,4,2,0,0,7,85,255,255};
   var saved=original.ToArray();
   var standby=SoftwareWave.StandbyLight(original);
   if(standby[2]!=5||standby[3]!=0||!original.SequenceEqual(saved))
    throw new Exception("Stored key colors must stay dark until the first scene frame");
   var target=SettingsCodec.LightReadback(off.Light(standby));
   if(target.Skip(1).Any(b=>b!=0))throw new Exception("Off must go directly to native darkness");
  }
  var selected=LightingPreset.All().First(p=>p.SoftwareWave);
  if(!WaveRenderer.Frame(selected.SavedWave,1).Any(b=>b!=0))throw new Exception("Standby must not mute generated colors");
  Console.WriteLine("PASS dark native standby, direct off and independent frame brightness");
 }
}
