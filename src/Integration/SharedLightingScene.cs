using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;

namespace MacroPadStudio {
sealed class SharedLightingPreferences {
 public bool Razer=true,Lenovo=true,Pending;
 public bool SeparateEnvironment;
 public EnvironmentSceneSettings Environment;
 public string Preset,Serial,BaseSerial;
 public int? Speed;
 internal static SharedLightingPreferences Load(string path){
  if(!File.Exists(path))return new SharedLightingPreferences();
  try{
   var prefs=new JavaScriptSerializer().Deserialize<SharedLightingPreferences>(File.ReadAllText(path))??new SharedLightingPreferences();
   if(prefs.Speed<0||prefs.Speed>=WaveRenderer.SpeedCount)prefs.Speed=null;
   return prefs;
  }
  catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(InvalidOperationException){}
  return new SharedLightingPreferences();
 }
 internal bool CanApply(LightingPreset preset,string serial,bool verified,bool mapped){
  return Pending&&preset!=null&&verified&&(Serial==null||DeviceIdentity.Matches(Serial,serial))&&(preset.Mode!=5||mapped);
 }
 internal void Save(string path){
  string temp=path+".tmp";
  File.WriteAllText(temp,new JavaScriptSerializer().Serialize(this));
  if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
 }
}

sealed class EnvironmentSceneSettings {
 public string Name;
 public WaveConfig Wave;
 public byte[] Pixels;
 public int Mode,Speed;
}

// The pad supplies the clock when its software renderer is live. This clock keeps
// the same scheme playing on the other devices while the hub is disconnected.
sealed class SharedLightingScene {
 internal readonly string Name;
 readonly WaveConfig wave;
 readonly ChromaFrame native;
 readonly int mode,speed;
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly double initialPhase;
 long lastPress=-1;
 internal bool Reactive {get{return mode==3;}}

 internal EnvironmentSceneSettings SaveSettings(){
  return new EnvironmentSceneSettings{Name=Name,Wave=wave==null?null:wave.Copy(),
   Mode=mode,Speed=speed,Pixels=native==null?null:(byte[])native.Pixels.Clone()};
 }
 SharedLightingScene(EnvironmentSceneSettings saved){
  Name=saved.Name;mode=saved.Mode;speed=saved.Speed;
  if(saved.Pixels!=null)native=new ChromaFrame((byte[])saved.Pixels.Clone(),mode==5?(WavePattern?)WavePattern.PixelShapes:null);
 }
 internal static SharedLightingScene Restore(EnvironmentSceneSettings saved){
  if(saved==null)return null;
  if(saved.Wave!=null){
   try{return new SharedLightingScene(saved.Name,saved.Wave,0);}catch(InvalidOperationException){return null;}
  }
  if(saved.Mode<0||saved.Mode>5||saved.Speed<0||saved.Speed>4||(saved.Pixels!=null&&saved.Pixels.Length!=48))return null;
  return new SharedLightingScene(saved);
 }

 internal SharedLightingScene(string name,WaveConfig settings,double phase){
  Name=name;
  wave=settings.Copy();
  wave.Validate();
  initialPhase=phase;
 }
 SharedLightingScene(string name,byte[] light,Func<int,Color> keyColor){
  Name=name;
  mode=light[2];speed=light[4];
  if(light[3]>0&&mode!=0&&mode!=5&&light[6]!=1)return;
  var pixels=new byte[48];
  for(int i=0;i<16&&mode!=0&&light[3]!=0;i++){
   var c=mode==5?keyColor(i):LightingColor.Picker(light);
   double gain=light[3]/4.0;
   pixels[3*i]=(byte)Math.Round(c.R*gain);
   pixels[3*i+1]=(byte)Math.Round(c.G*gain);
   pixels[3*i+2]=(byte)Math.Round(c.B*gain);
  }
  native=new ChromaFrame(pixels,mode==5?(WavePattern?)WavePattern.PixelShapes:null);
 }
 internal static SharedLightingScene FromPreset(LightingPreset preset,int? requestedSpeed){
  if(preset.SavedWave!=null){
   var config=preset.SavedWave.Copy();config.SourcePreset=preset.Name;
   if(requestedSpeed.HasValue)config.Speed=requestedSpeed.Value;
   return new SharedLightingScene(preset.Name,config,0);
  }
  return new SharedLightingScene(preset.Name,preset.Light(new byte[]{1,0,1,4,2,0,1,0,0,255,255}),preset.KeyColor);
 }
 internal static SharedLightingScene FromDevice(string name,DeviceSnapshot snapshot,Func<int,int> wire){
  if(snapshot.Light[2]==5&&wire==null)return null;
  return new SharedLightingScene(name,snapshot.Light,i=>{
   int pos=wire(i)*3;
   return Color.FromArgb(snapshot.Rgb[pos],snapshot.Rgb[pos+1],snapshot.Rgb[pos+2]);
  });
 }
 internal void PulseKey(){if(mode==3)Interlocked.Exchange(ref lastPress,clock.ElapsedTicks);}
 internal ChromaFrame Frame(){
  if(wave!=null){
   double phase=initialPhase+clock.Elapsed.TotalSeconds*WaveRenderer.PhasePerSecond(wave.Speed);
   return ChromaFrame.FromAnimation(WaveRenderer.FrameAtPhase(wave,phase),wave,phase);
  }
  if(native==null||mode<2||mode>4)return native;
  double gain;
  if(mode==3){
   long start=Interlocked.Read(ref lastPress);
   gain=start<0?0:Math.Max(0,1-(clock.ElapsedTicks-start)/(Stopwatch.Frequency*.55));
  }else gain=.12+.88*(1+Math.Cos(clock.Elapsed.TotalSeconds*(.9+speed*.55)))/2;
  return new ChromaFrame(Array.ConvertAll(native.Pixels,b=>(byte)Math.Round(b*gain)));
 }
}
}
