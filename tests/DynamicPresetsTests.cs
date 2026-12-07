using System;
using System.Linq;
using System.Drawing;
using System.Web.Script.Serialization;
using MacroPadStudio;
class DynamicPresetsTests {
 static int checks;static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
 static int Main(){try{
  var presets=LightingPreset.All().Where(p=>p.SavedWave!=null&&p.SavedWave.Pattern>=WavePattern.Plasma&&p.SavedWave.Pattern<WavePattern.Radar).ToArray();
  Check(presets.Length==11,"Eleven new presets");Check(presets.Select(p=>p.SavedWave.Pattern).Distinct().Count()==8,"Eight distinct motions");
  foreach(var preset in presets){var cfg=preset.SavedWave.Copy();cfg.Validate();Check(cfg.Name==preset.Name,"Preset name");var colors=cfg.Palette.Select(Color.FromArgb).ToArray();
   for(int speed=0;speed<=4;speed++){cfg.Speed=speed;bool moved=false;
    var start=WaveRenderer.Frame(cfg,0);
    for(int n=0;n<300;n++){double t=n*.137;var frame=WaveRenderer.Frame(cfg,t);var next=WaveRenderer.Frame(cfg,t+.000001);moved|=!start.SequenceEqual(frame);
     Check(frame.Zip(next,(a,b)=>Math.Abs(a-b)).Max()<=1,"Smooth motion "+preset.Name);
     for(int i=0;i<16;i++)for(int c=0;c<3;c++){int channel=c;var values=colors.Select(v=>channel==0?v.R:channel==1?v.G:v.B);Check(frame[i*3+c]>=(cfg.Pattern==WavePattern.Starfield||cfg.Pattern==WavePattern.Lightning?0:values.Min())&&frame[i*3+c]<=values.Max(),"Within selected palette");}
    }Check(moved,"Moves at every speed");
   }
   var roundtrip=new JavaScriptSerializer().Deserialize<WaveConfig>(new JavaScriptSerializer().Serialize(cfg));Check(WaveRenderer.Frame(cfg,3).SequenceEqual(WaveRenderer.Frame(roundtrip,3)),"Saving retains animation");
   cfg.Brightness=0;Check(WaveRenderer.Frame(cfg,3).All(c=>c==0),"Brightness zero");
  }
  Console.WriteLine("PASS "+checks+" new-preset motion, all speeds, palette bounds, continuity, saving and brightness checks");return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}
