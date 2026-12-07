using System;
using System.Linq;
using System.Web.Script.Serialization;
using MacroPadStudio;
class WavePatternsTests {
 static int checks;
 static void Check(bool ok,string reason){checks++;if(!ok)throw new Exception(reason);}
 static int Main(){try{
  var config=new WaveConfig();for(int n=0;n<100;n++){double seconds=n*.137;var actual=WaveRenderer.Frame(config,seconds);double head=seconds*3%16;for(int i=0;i<16;i++){double d=(i-head+24)%16-8,w=(d>0?1:1.6)*.85;double level=Math.Exp(-d*d/(2*w*w));Check(actual[i*3]==(byte)Math.Round(147*level)&&actual[i*3+2]==(byte)Math.Round(219*level),"Baseline wave changed");}}
  foreach(WavePattern pattern in Enum.GetValues(typeof(WavePattern))){config.Pattern=pattern;config.Palette=PaletteEffects.RequiresPalette(pattern)?PaletteEffects.DefaultPalette():null;for(int n=0;n<200;n++){double seconds=n*.113;var a=WaveRenderer.Frame(config,seconds);var b=WaveRenderer.Frame(config,seconds+.000001);Check(a.Length==48,"Frame length");Check(a.Zip(b,(x,y)=>Math.Abs(x-y)).Max()<=1,"Abrupt change: "+pattern);}
   config.Brightness=0;Check(WaveRenderer.Frame(config,1).All(x=>x==0),"Zero brightness "+pattern);config.Brightness=4;
   var restored=new JavaScriptSerializer().Deserialize<WaveConfig>(new JavaScriptSerializer().Serialize(config));Check(restored.Pattern==pattern,"Pattern serialization");
  }
  config.Pattern=WavePattern.Snake;config.Palette=null;string labels="789-456+123/*0,=";string userCycle="789-+654123/=,0*123/+6547";int[] path=userCycle.Take(userCycle.Length-1).Select(c=>labels.IndexOf(c)).ToArray();Check(path.Length==24,"User cycle length");for(int i=0;i<path.Length*3;i++){var frame=WaveRenderer.Frame(config,i/WaveRenderer.PhasePerSecond(config.Speed));Check(Enumerable.Range(0,16).OrderByDescending(k=>frame[k*3+2]).First()==path[i%path.Length],"Exact user sequence with repeated middle rows");int current=path[i%path.Length],next=path[(i+1)%path.Length];Check(Math.Abs(current/4-next/4)+Math.Abs(current%4-next%4)==1,"Snake jumps, including wrap");}for(int cycle=1;cycle<=3;cycle++){var before=WaveRenderer.Frame(config,(cycle*path.Length/WaveRenderer.PhasePerSecond(config.Speed))-.000001);var after=WaveRenderer.Frame(config,(cycle*path.Length/WaveRenderer.PhasePerSecond(config.Speed))+.000001);Check(before.Zip(after,(x,y)=>Math.Abs(x-y)).Max()<=1,"Snake wrap brightness discontinuity");}
  var presets=LightingPreset.All().Where(p=>p.SoftwareWave&&p.SavedWave.Palette==null).ToArray();Check(presets.Length==9,"Nine animated presets");foreach(var p in presets){var d=new LocalDrafts{Profile=0,LastWave=new WaveConfig{Pattern=WavePattern.Stars}};LightingDrafts.Preset(d,p,new byte[]{1,0,1,4,2,0,1,0,0,255,255},i=>i);Check(d.Wave.Pattern==p.SavedWave.Pattern,"Preset keeps its own pattern");}
  Check(new JavaScriptSerializer().Deserialize<WaveConfig>("{\"Red\":147,\"Green\":112,\"Blue\":219,\"Speed\":2,\"Brightness\":4}").Pattern==WavePattern.Rows,"Old saved wave compatibility");
  var clockwise=new[]{0,1,2,3,7,11,15,14,13,12,8,4};
  var orbit=LightingPreset.All().Single(p=>p.SavedWave!=null&&p.SavedWave.Pattern==WavePattern.FourOrbitLights);
  var legacyOrbit=orbit.SavedWave.Copy();
  legacyOrbit.PaletteName=legacyOrbit.SourcePreset="Четыре огонька";
  legacyOrbit.Speed=5;
  Check(legacyOrbit.Name==orbit.Name&&ActiveLightingPreset.Resolve(new[]{orbit},legacyOrbit,null,null,null)==orbit.Name&&legacyOrbit.Speed==5,"Old orbit displays its new name and keeps its speed");
  legacyOrbit.Palette=legacyOrbit.Palette.Concat(legacyOrbit.Palette).ToArray();
  OrbitLights.UpgradeSavedWave(legacyOrbit);
  Check(legacyOrbit.Palette.SequenceEqual(orbit.SavedWave.Palette)&&legacyOrbit.PaletteName==orbit.Name&&legacyOrbit.Speed==5,"Old preset retains the colors for its two remaining lights");
  for(int step=0;step<24;step++){
   double phase=step/2.0;
   var frame=WaveRenderer.FrameAtPhase(orbit.SavedWave,phase);
   var levels=Enumerable.Range(0,16).Select(i=>OrbitLights.Level(i,phase)).ToArray();
   Check(levels.Count(x=>x==1)==2&&levels.Count(x=>x==.5)==2&&levels.Count(x=>x==0)==12,"Exactly two opposite lights and two half-bright tails");
   for(int light=0;light<2;light++){
    int head=clockwise[(step+light*6)%12],tail=clockwise[(step+light*6+11)%12];
    Check(levels[head]==1&&levels[tail]==.5,"Tail follows its light clockwise");
    for(int channel=0;channel<3;channel++)
     Check(frame[tail*3+channel]==Math.Round(frame[head*3+channel]*.5),"Tail uses the same hue at half brightness");
   }
   foreach(int i in new[]{5,6,9,10})Check(frame.Skip(i*3).Take(3).All(value=>value==0),"Inner keys stay dark");
   var halfway=Enumerable.Range(0,16).Select(i=>OrbitLights.Level(i,phase+.25)).ToArray();
   Check(halfway.Count(x=>x==.75)==2&&halfway.Count(x=>x==.5)==2&&halfway.Count(x=>x==.25)==2&&halfway.Count(x=>x==0)==10,"Brightness crossfades during each step");
   var before=WaveRenderer.FrameAtPhase(orbit.SavedWave,phase-.000001);
   Check(before.Zip(frame,(a,b)=>Math.Abs(a-b)).Max()<=1,"Orbit continuity at every boundary");
  }
  foreach(var pattern in Enum.GetValues(typeof(WavePattern)).Cast<WavePattern>().Where(p=>p>=WavePattern.PixelCyclops&&p<=WavePattern.PixelDice)){
   var figure=LightingPreset.All().Single(p=>p.SavedWave!=null&&p.SavedWave.Pattern==pattern);
   var poses=Enumerable.Range(0,20).Select(t=>Convert.ToBase64String(WaveRenderer.Frame(figure.SavedWave,t*.32)));
   Check(poses.Distinct().Count()>=3,"Figure visibly changes: "+pattern);
  }
  Console.WriteLine("PASS "+checks+" renderer, continuity, snake route, orbit geometry and figure checks");return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}
