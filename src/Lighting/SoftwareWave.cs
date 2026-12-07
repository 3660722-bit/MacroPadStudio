using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
namespace MacroPadStudio {
public sealed class WaveConfig {
 public WavePattern Pattern;
 public int[] Palette;public string PaletteName,SourcePreset;public int? BackgroundArgb;
 public string Name {get{
  string name=Pattern==WavePattern.FourOrbitLights?OrbitLights.CurrentName(PaletteName):PaletteName;
  return string.IsNullOrWhiteSpace(name)?WavePatterns.Names[(int)Pattern]:name+(PaletteEffects.RequiresPalette(Pattern)?"":" · "+WavePatterns.Names[(int)Pattern]);
 }}
 public int Red=147,Green=112,Blue=219,Speed=2,Brightness=4;
 public WaveConfig Copy(){var copy=(WaveConfig)MemberwiseClone();copy.Palette=Palette==null?null:Palette.ToArray();return copy;}
 public void Validate(){if(!Enum.IsDefined(typeof(WavePattern),Pattern)||Red<0||Red>255||Green<0||Green>255||Blue<0||Blue>255||Speed<0||Speed>=WaveRenderer.SpeedCount||Brightness<0||Brightness>4)throw new InvalidOperationException(L10n.T("Неверные параметры эффекта"));if(Palette!=null&&(Palette.Length<2||Palette.Length>16||Palette.Any(c=>((uint)c>>24)!=255)))throw new InvalidOperationException(L10n.T("Палитра должна содержать от 2 до 16 цветов"));if(BackgroundArgb.HasValue&&((uint)BackgroundArgb.Value>>24)!=255)throw new InvalidOperationException(L10n.T("Фон должен быть непрозрачным цветом"));if(PaletteEffects.RequiresPalette(Pattern)&&Palette==null)throw new InvalidOperationException(L10n.T("Выберите цвета палитры"));}
 public Color Color {get{return Color.FromArgb(Red,Green,Blue);}}
}
public static class WaveRenderer {
 static readonly double[] Rates={1.25,2,3,4,5,6,7,8,9,10};
 internal static int SpeedCount {get{return Rates.Length;}}
 internal static double PhasePerSecond(int speed){return Rates[speed];}
 public static byte[] Frame(WaveConfig config,double seconds){
  config.Validate();
  return FrameAtPhase(config,seconds*PhasePerSecond(config.Speed));
 }
 internal static byte[] FrameAtPhase(WaveConfig config,double phase){
  var frame=new byte[48];
  double brightness=config.Brightness/4.0;
  var background=PaletteEffects.Background(config);
  for(int i=0;i<16;i++){
   double shape=WavePatterns.Level(config.Pattern,i,phase);
   var color=config.Palette==null?config.Color:PaletteEffects.Motion(config.Pattern,config.Palette,i,phase);
   double level=brightness;
   if(background.IsEmpty)level*=shape;
   else color=PaletteEffects.Mix(background,color,shape);
   frame[i*3]=(byte)Math.Round(color.R*level);
   frame[i*3+1]=(byte)Math.Round(color.G*level);
   frame[i*3+2]=(byte)Math.Round(color.B*level);
  }
  return frame;
 }
}
// Owns the normal device-operation gate while frames are in flight. Configuration writes
// resume only after the original snapshot has been restored and verified.
public sealed class SoftwareWave {
 readonly DeviceEditor editor;volatile WaveConfig config,displayedConfig;readonly int[] wires;DeviceSnapshot original,custom;
 Hid.RgbFrameWriter writer;Semaphore gate;CancellationTokenSource cancel;Task loop;readonly Stopwatch watch=new Stopwatch();
 long lastConfirmedFrame;
 volatile byte[] lastFrame;readonly TaskCompletionSource<bool> firstFrame=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);string folder;volatile Exception failure;volatile string devicePath;volatile bool deviceRemoved;public int Frames {get;private set;}
 internal bool FrameOverdue {get{return WaveRestartPolicy.FrameOverdue(Interlocked.Read(ref lastConfirmedFrame),Stopwatch.GetTimestamp());}}
 internal async Task<bool> ConfirmNextFrame(){
  long previous=Interlocked.Read(ref lastConfirmedFrame);
  var wait=Stopwatch.StartNew();
  while(Running&&failure==null&&wait.ElapsedMilliseconds<750){
   if(Interlocked.Read(ref lastConfirmedFrame)>previous)return true;
   await Task.Delay(16);
  }
  return false;
 }
 public bool Running {get{return loop!=null&&!loop.IsCompleted;}}public WaveConfig Config {get{return config.Copy();}}
 internal Task<bool> FirstFrame {get{return firstFrame.Task;}} public byte[] LastFrame {get{var f=lastFrame;return f==null?null:f.ToArray();}}public Exception Failure {get{return failure;}}
 public void UpdateConfig(WaveConfig settings){if(settings==null)throw new ArgumentNullException("settings");settings.Validate();if(!Running||failure!=null)throw new InvalidOperationException(L10n.T("Анимация сейчас не работает"));config=settings.Copy();}
 internal async Task UpdateConfigVerified(WaveConfig settings){
  UpdateConfig(settings);
  var target=config;
  var timeout=Stopwatch.StartNew();
  while(displayedConfig!=target){
   if(failure!=null)throw failure;
   if(!Running||timeout.ElapsedMilliseconds>=4500)throw new IOException(L10n.T("Пад не подтвердил кадр нового пресета."));
   await Task.Delay(20);
  }
 }
 public SoftwareWave(DeviceEditor deviceEditor,WaveConfig settings,int[] physicalWires){settings.Validate();if(physicalWires==null||physicalWires.Length!=16||physicalWires.Distinct().Count()!=16||physicalWires.Any(x=>x<0||x>=16))throw new InvalidOperationException(L10n.T("Нужна проверенная карта 16 клавиш"));editor=deviceEditor;config=settings.Copy();wires=physicalWires.ToArray();}
 public async Task Start(){if(loop!=null)throw new InvalidOperationException(L10n.T("Волна уже запускалась"));await editor.Load(editor.Snapshot==null?null:editor.Snapshot.Serial);original=editor.Snapshot;folder=Path.Combine(DeviceIdentity.DirectoryFor(original.Serial,"SoftwareWave"),DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));Backups.Save(original,folder);File.WriteAllText(Path.Combine(folder,"state.txt"),"PREPARED");var light=original.Light.ToArray();light[2]=5;light[3]=4;light[6]=0;await editor.ApplyLight(light);custom=editor.Snapshot;Exception startError=null;try{gate=new Semaphore(1,1,"Local\\MacroPadStudioRead");if(!gate.WaitOne(0)){gate.Dispose();gate=null;throw new IOException(L10n.T("Устройство занято"));}var device=Backups.Device(original.Serial);var current=await Backups.Read(device);CompareExceptRgb(custom,current);if(!custom.Rgb.SequenceEqual(current.Rgb))throw new IOException(L10n.T("Цвета изменены другой программой"));devicePath=device.Path;writer=await Hid.OpenRgbFrames(device,custom);cancel=new CancellationTokenSource();File.WriteAllText(Path.Combine(folder,"state.txt"),"RUNNING RAM32 COUNTERED; RGB flash unchanged during frames; per-frame runtime checks; stop restores original effect");watch.Start();Interlocked.Exchange(ref lastConfirmedFrame,Stopwatch.GetTimestamp());loop=Task.Run((Func<Task>)RenderLoop);}catch(Exception e){startError=e;}if(startError!=null){if(gate!=null){if(cancel==null)cancel=new CancellationTokenSource();await Stop();}throw startError;}}
 internal void NotifyDeviceRemoved(string path) {
  if(string.Equals(devicePath,path,StringComparison.OrdinalIgnoreCase) && devicePath!=null)deviceRemoved=true;
 }
 async Task RenderLoop(){
  double phase=0, previousSeconds=0;
  int previousSpeed=config.Speed;
  try{
   while(!cancel.IsCancellationRequested){
    if(deviceRemoved)throw new ControllerUnavailableException();
    var tick=watch.Elapsed;
    var current=config;
    phase+=(tick.TotalSeconds-previousSeconds)*WaveRenderer.PhasePerSecond(previousSpeed);
    previousSeconds=tick.TotalSeconds;
    previousSpeed=current.Speed;
    byte[] frame=WaveRenderer.FrameAtPhase(current,phase);
    await writer.Write(frame,wires,cancel.Token);
    Interlocked.Exchange(ref lastConfirmedFrame,Stopwatch.GetTimestamp());
    lastFrame=frame;displayedConfig=current;Frames++;firstFrame.TrySetResult(true);
    int interval=current.Pattern==WavePattern.FourOrbitLights?45:80;
    int delay=Math.Max(1,interval-(int)(watch.Elapsed-tick).TotalMilliseconds);
    await Task.Delay(delay,cancel.Token);
   }
  }catch(OperationCanceledException){}
  catch(Exception e){failure=e;File.AppendAllText(Path.Combine(folder,"state.txt"),"\r\nFRAME ERROR: "+e.Message);}
  finally{if(!firstFrame.Task.IsCompleted)firstFrame.TrySetResult(false);}
 }
 static async Task<DeviceSnapshot> ReadAfterFrames(HidDevice d){DeviceSnapshot result=null;Exception first=null;try{result=await Backups.Read(d);}catch(Exception e){first=e;}if(first==null)return result;if(!(first is IOException)&&!(first is TimeoutException))throw first;await Task.Delay(500);return await Backups.Read(d);}
 static void CompareExceptRgb(DeviceSnapshot expected,DeviceSnapshot actual){foreach(var pair in expected.Areas())if(pair.Key!="rgb"&&!pair.Value.SequenceEqual(actual.Areas()[pair.Key]))throw new IOException(L10n.T("Во время волны изменилась область ")+pair.Key+L10n.T(". Автоматическое восстановление остановлено; копия сохранена."));}
 public bool NeedsRestore {get;private set;}
 async Task RestoreSaved(){var d=Backups.Device(original.Serial);var current=await ReadAfterFrames(d);if(original.Areas().All(p=>p.Value.SequenceEqual(current.Areas()[p.Key]))){editor.Snapshot=current;Backups.Save(current,Path.Combine(folder,"restored"));NeedsRestore=false;File.AppendAllText(Path.Combine(folder,"state.txt"),"\r\nRESTORED VERIFIED: device already matches original");return;}if(deviceRemoved && custom.Areas().Any(p=>!p.Value.SequenceEqual(current.Areas()[p.Key]))) {
  editor.Snapshot=current;
  NeedsRestore=false;
  File.AppendAllText(Path.Combine(folder,"state.txt"),"\r\nRECONNECTED: fresh device state verified; previous snapshot retained");
  return;
 }
 CompareExceptRgb(custom,current);if(!custom.Rgb.SequenceEqual(current.Rgb))throw new IOException(L10n.T("Сохранённые цвета изменились во время RAM-эффекта. Восстановление остановлено; копия сохранена."));Backups.Save(current,Path.Combine(folder,"last-read"));File.AppendAllText(Path.Combine(folder,"state.txt"),"\r\nFRAMES SENT: "+Frames+"; RGB FLASH UNCHANGED");
 // Palette modes ignore HSV writes; seed the saved HSV through steady single-color first.
 if(original.Light[2]>0&&original.Light[2]<5&&original.Light[6]==0){var seed=original.Light.ToArray();seed[2]=1;seed[6]=1;seed[7]=0;await Hid.WriteLight(d,seed);await Task.Delay(80);}
 await Hid.WriteLight(d,original.Light);await Task.Delay(100);var restored=await ReadAfterFrames(d);foreach(var pair in original.Areas())if(!pair.Value.SequenceEqual(restored.Areas()[pair.Key]))throw new IOException(L10n.T("Не подтверждено восстановление ")+pair.Key+L10n.T("; копия: ")+folder);editor.Snapshot=restored;Backups.Save(restored,Path.Combine(folder,"restored"));File.AppendAllText(Path.Combine(folder,"state.txt"),"\r\nRESTORED VERIFIED: all regions match original");NeedsRestore=false;}
 public async Task RestorePending(){if(!NeedsRestore)return;if(cancel!=null){await Stop();return;}using(var pendingGate=new Semaphore(1,1,"Local\\MacroPadStudioRead")){if(!pendingGate.WaitOne(0))throw new IOException(L10n.T("Устройство занято"));try{await RestoreSaved();}finally{pendingGate.Release();}}}
 public async Task Stop(){
  if(cancel==null){if(NeedsRestore)await RestorePending();return;}
  NeedsRestore=true;
  cancel.Cancel();
  if(loop!=null){
   if(await Task.WhenAny(loop,Task.Delay(5000))!=loop)
    throw new TimeoutException(L10n.T("Windows ещё завершает предыдущий USB-запрос подсветки."));
   await loop;
  }
  if(writer!=null){writer.Dispose();writer=null;}
  watch.Stop();
  await Task.Delay(300);
  try{await RestoreSaved();}
  catch(Exception e){if(ControllerConnection.IsDisconnected(e))File.AppendAllText(Path.Combine(folder,"state.txt"),"\r\nWAITING DEVICE: original lighting restore pending");throw;}
  finally{if(gate!=null){gate.Release();gate.Dispose();gate=null;}cancel.Dispose();cancel=null;}
 }
}
}
