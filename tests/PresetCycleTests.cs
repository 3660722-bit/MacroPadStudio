using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using MacroPadStudio;
class PresetCycleTests {
 static int checks;static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
 static int Main(){try{
  var settings=new PresetCycleSettings();settings.Validate();var available=LightingPreset.All();
  available.Add(new LightingPreset{Name="Спираль 2",SoftwareWave=true,SavedWave=new WaveConfig{Pattern=WavePattern.Spiral2}});
  var list=settings.Resolve(available);Check(list.Count==10,"Default favorites all resolve");
  var names=list.Select(p=>p.Name).ToList();
  Check(PresetCycleSettings.NextIndex(names,names.Last(),1)==0,"Next wraps");Check(PresetCycleSettings.NextIndex(names,names.First(),-1)==9,"Previous wraps");Check(PresetCycleSettings.NextIndex(names,"unknown",1)==0,"Unknown starts first");Check(PresetCycleSettings.NextIndex(names,"unknown",-1)==9,"Unknown previous starts last");
  for(int n=0;n<100;n++)Check(PresetCycleSettings.NextIndex(names,names[n%10],1)==(n+1)%10,"Repeated rotation");
  Check(PresetCycleSettings.VirtualKey(new Assignment{Type=32,B=83})==0x90,"NumLock knob maps to Windows NumLock");
  Check(PresetCycleSettings.VirtualKey(new Assignment{Type=32,A=1,B=83})==0,"Modified assignment rejected");Check(PresetCycleSettings.VirtualKey(new Assignment{Type=48,A=233})==0,"Non-keyboard binding rejected");
  var roundtrip=new JavaScriptSerializer().Deserialize<PresetCycleSettings>(new JavaScriptSerializer().Serialize(settings));Check(roundtrip.Names.SequenceEqual(settings.Names),"Order survives saving");
  roundtrip.Names.Add(roundtrip.Names[0]);bool rejected=false;try{roundtrip.Validate();}catch(InvalidOperationException){rejected=true;}Check(rejected,"Duplicate favorites rejected");
  var absent=new PresetCycleSettings{Names=new System.Collections.Generic.List<string>{"not found","Плазменная туманность","Матрица"}};Check(absent.Resolve(available).Count==1,"Missing and native presets skipped");
  var editor=new DeviceEditor();var wave=new SoftwareWave(editor,new WaveConfig(),Enumerable.Range(0,16).ToArray());
  var running=new TaskCompletionSource<int>();typeof(SoftwareWave).GetField("loop",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(wave,running.Task);
  foreach(var preset in list){var config=preset.SavedWave.Copy();wave.UpdateConfig(config);Check(wave.Config.Pattern==config.Pattern,"Running effect switches");
   if(config.Palette!=null){int original=config.Palette[0];config.Palette[0]=0;Check(wave.Config.Palette[0]==original,"Caller cannot mutate running palette");}
   Check(WaveRenderer.Frame(wave.Config,1).Length==48,"New config renders correctly");
  }
  var previous=wave.Config;rejected=false;try{wave.UpdateConfig(new WaveConfig{Brightness=50});}catch(InvalidOperationException){rejected=true;}Check(rejected&&wave.Config.Pattern==previous.Pattern,"Invalid update leaves running config intact");
  running.SetResult(0);rejected=false;try{wave.UpdateConfig(new WaveConfig());}catch(InvalidOperationException){rejected=true;}Check(rejected,"Stopped effect cannot update");
  Console.WriteLine("PASS "+checks+" cycle order, wrap, unavailable presets, Alt-knob key resolution, settings persistence, live config switching and owned palette copies; no hardware IO");return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}
