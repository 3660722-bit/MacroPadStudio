using System;
using System.Linq;
using MacroPadStudio;
class StarsLightningTests {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static int Main(){try{
  var lava=LightingPreset.All().Single(p=>p.Name=="Лавовая плазма").SavedWave;
  var plasma=LightingPreset.All().Single(p=>p.Name=="Плазменная туманность").SavedWave;
  Check(lava.Pattern==plasma.Pattern&&lava.Speed==plasma.Speed,"Lava retains plasma motion and speed");
  Check(!lava.Palette.SequenceEqual(plasma.Palette),"Lava has its own warm palette");
  int maxStars=0,maxBolt=0;bool quiet=false,branch=false;bool[] seenStars=new bool[16];
  for(int n=0;n<6000;n++){
   double phase=n*.02;int stars=0,bolt=0;
   for(int i=0;i<16;i++){
    double a=WavePatterns.Level(WavePattern.Starfield,i,phase),b=WavePatterns.Level(WavePattern.Lightning,i,phase);
    Check(a>=0&&a<=1&&b>=0&&b<=1,"Bounded brightness");
    if(a>.7){stars++;seenStars[i]=true;}if(b>.15)bolt++;
   }
   maxStars=Math.Max(maxStars,stars);maxBolt=Math.Max(maxBolt,bolt);quiet|=bolt==0;branch|=bolt>=3;
  }
  Check(seenStars.All(v=>v),"Every key gets a star");Check(maxStars<=4,"Stars do not pulse together");
  Check(quiet&&branch&&maxBolt<12,"Bolts have branches and quiet intervals without full-pad strobe");
  foreach(int speed in new[]{0,1,2,3,4}){
   var cfg=LightingPreset.All().Single(p=>p.Name=="Молнии").SavedWave.Copy();cfg.Speed=speed;
   for(int n=0;n<1000;n++){double t=n*.033;var a=WaveRenderer.Frame(cfg,t);var b=WaveRenderer.Frame(cfg,t+.000001);Check(a.Zip(b,(x,y)=>Math.Abs(x-y)).Max()<=1,"Continuous bolt envelope");}
  }
  Console.WriteLine("PASS lava uses unchanged plasma motion; stars independent on16 keys; lightning branches, quiet intervals, bounded brightness and continuous envelopes; peak active stars="+maxStars+", bolt="+maxBolt);return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}
