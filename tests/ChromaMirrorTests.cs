using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using MacroPadStudio;

class ChromaMirrorTests {
 static void Check(bool condition,string message){if(!condition)throw new Exception(message);}

 static bool IsPink(int color){
  return (color&255)>200&&(color>>8&255)<150&&(color>>16)>130;
 }

 static int Intensity(int color){return Math.Max(color&255,Math.Max(color>>8&255,color>>16));}

 static int Main(string[] args){
  var patterns=(WavePattern[])Enum.GetValues(typeof(WavePattern));
  CheckSharedLighting();
  foreach(var pattern in patterns){
   var config=new WaveConfig{Pattern=pattern,Palette=PaletteEffects.DefaultPalette()};
   for(int tick=0;tick<80;tick++){
    double seconds=tick*.08;
    var frame=ChromaFrame.FromAnimation(WaveRenderer.Frame(config,seconds),config,seconds*WaveRenderer.PhasePerSecond(config.Speed));
    var keyboard=ChromaLayout.Keyboard(frame);
    var mouse=ChromaLayout.Mouse(frame);
    var extended=ChromaLayout.KeyboardUnderglow(frame);
    var headset=ChromaLayout.Headset(frame);
    Check(keyboard.Length==6&&keyboard.All(row=>row.Length==22),"Keyboard matrix dimensions");
    Check(mouse.Length==9&&mouse.All(row=>row.Length==7),"Mouse matrix dimensions");
    Check(headset.Length==5,"Headset channel count");
    Check(extended.Length==8&&extended.All(row=>row.Length==24),"Extended matrix dimensions");
    Check(keyboard.SelectMany(row=>row).Concat(mouse.SelectMany(row=>row)).Concat(headset).Concat(extended.SelectMany(row=>row))
     .All(color=>color>=0&&color<=0xffffff),"Invalid BGR for "+pattern);
   }
  }
  foreach(KeyboardLayout layout in Enum.GetValues(typeof(KeyboardLayout))){
   int width=KeyboardScene.Width(layout);
   var signatures=new System.Collections.Generic.HashSet<string>();
   foreach(var pattern in patterns){
    var config=new WaveConfig{Pattern=pattern,Palette=PaletteEffects.DefaultPalette()};
    var seen=new System.Collections.Generic.HashSet<string>();
    for(int tick=0;tick<32;tick++){
     double phase=tick*.67;
     var frame=ChromaFrame.FromAnimation(WaveRenderer.FrameAtPhase(config,phase),config,phase);
     var cells=ChromaLayout.Keyboard(frame,layout);
     Check(cells.All(row=>row.Skip(width).All(color=>color==0)),"Inactive keyboard slots stay dark");
     var scene=frame.Scene(layout);
     for(int r=0;r<6;r++)for(int c=0;c<width;c++)
      Check(scene.ColorAt(r,c,false)==cells[r][c],"Raw lighting and Chroma use the same scene");
     seen.Add(string.Join(",",cells.SelectMany(row=>row)));
    }
    Check(seen.Count>1,"No animation in "+layout+" / "+pattern);
    Check(signatures.Add(string.Join("/",seen.OrderBy(key=>key))),"Duplicate animation: "+pattern);
    config.Brightness=0;
    var dark=ChromaFrame.FromAnimation(new byte[48],config,8);
    Check(ChromaLayout.Keyboard(dark,layout).SelectMany(row=>row).All(c=>c==0),"Blackout honors brightness");
   }
   var runner=new WaveConfig{Pattern=WavePattern.PixelChomper,Palette=new[]{0xffffd700,0xffff8000,0xff00ddcc}.Select(c=>unchecked((int)c)).ToArray()};
   var early=new KeyboardScene(runner,2.35,layout);
   var later=new KeyboardScene(runner,3.75,layout);
   var earlyKeys=Enumerable.Range(0,width).Where(col=>Intensity(early.ColorAt(2,col,false))>125).ToArray();
   var laterKeys=Enumerable.Range(0,width).Where(col=>Intensity(later.ColorAt(2,col,false))>125).ToArray();
   Check(earlyKeys.Length>0&&laterKeys.Length>0&&earlyKeys.Min()<laterKeys.Min(),"Runner travels across the playfield");
   var frog=PresetLibrary.BuiltIn().Single(p=>p.SavedWave!=null&&p.SavedWave.Pattern==WavePattern.PixelFrog).SavedWave;
   var crouched=new KeyboardScene(frog,0,layout);
   var jumping=new KeyboardScene(frog,1,layout);
   var catching=new KeyboardScene(frog,4.15,layout);
   Check(Enumerable.Range(1,width/2).Any(col=>Intensity(jumping.ColorAt(0,col,false))>150)&&
    Enumerable.Range(0,width).All(col=>Intensity(crouched.ColorAt(0,col,false))<150),"Frog leaves the ground");
   Check(IsPink(catching.ColorAt(3,width/2+4,false)),"Frog reaches a fly with its tongue");
   var edgeCatch=new KeyboardScene(frog,11.26,layout);
   Check(IsPink(edgeCatch.ColorAt(3,width-8,false)),"Frog turns inward to catch a fly at the edge");
   foreach(var pattern in new[]{WavePattern.PixelFrog,WavePattern.PixelRocket,WavePattern.PixelButterfly,
    WavePattern.PixelGhost,WavePattern.Random,WavePattern.Starfield,WavePattern.Lightning,WavePattern.FourOrbitLights}){
    var config=PresetLibrary.BuiltIn().First(p=>p.SavedWave!=null&&p.SavedWave.Pattern==pattern).SavedWave;
    var minimum=Enumerable.Repeat(255,width*6).ToArray();
    var maximum=new int[width*6];
    for(int tick=0;tick<120;tick++){
     var scene=new KeyboardScene(config,tick*.41,layout);
     for(int i=0;i<minimum.Length;i++){
      int light=Intensity(scene.ColorAt(i/width,i%width,false));
      minimum[i]=Math.Min(minimum[i],light);
      maximum[i]=Math.Max(maximum[i],light);
     }
    }
    for(int third=0;third<3;third++){
     int moving=Enumerable.Range(0,width*6).Count(i=>(i%width)*3/width==third&&maximum[i]-minimum[i]>=24);
     Check(moving>=2,"Movement reaches each third: "+pattern+" / "+layout);
    }
   }
   var namedMotion=new System.Collections.Generic.Dictionary<string,string>();
   foreach(var preset in PresetLibrary.BuiltIn().Where(p=>p.SavedWave!=null)){
    var cfg=preset.SavedWave;
    var active=Enumerable.Range(0,32).Select(tick=>{
     var scene=new KeyboardScene(cfg,tick*.7,layout);
     return Enumerable.Range(0,width*6).Count(i=>Intensity(scene.ColorAt(i/width,i%width,false))>=20);
    }).Average();
    Check(active>=width*.80,"Sparse keyboard lighting: "+preset.Name+" / "+layout);
    // Compare light and dark geometry with all palette and background differences removed.
    var neutral=cfg.Copy();
    neutral.Palette=Enumerable.Repeat(unchecked((int)0xffffffff),3).ToArray();
    neutral.BackgroundArgb=unchecked((int)0xff000000);
    var shape=new System.Text.StringBuilder();
    for(int tick=0;tick<16;tick++){
     var scene=new KeyboardScene(neutral,tick*.93,layout);
     for(int r=0;r<6;r++)for(int c=0;c<width;c++)
      shape.Append((char)(Intensity(scene.ColorAt(r,c,false))/16));
    }
    string signature=shape.ToString(),other;
    Check(!namedMotion.TryGetValue(signature,out other),"Identical preset motion in "+layout+": "+preset.Name+" and "+other);
    namedMotion.Add(signature,preset.Name);
   }
  }
  var grey=Enumerable.Repeat((byte)128,48).ToArray();
  var solid=ChromaLayout.Keyboard(new ChromaFrame(grey));
  Check(solid.SelectMany(row=>row).All(c=>c==0x808080),"Static color follows the pad");

  var off=new ChromaFrame(new byte[48]);
  Check(ChromaLayout.Keyboard(off).SelectMany(r=>r).All(c=>c==0)&&
   ChromaLayout.Mouse(off).SelectMany(r=>r).All(c=>c==0)&&ChromaLayout.Headset(off).All(c=>c==0)&&
   ChromaLayout.KeyboardUnderglow(off).SelectMany(r=>r).All(c=>c==0),"Black frame");
  Check(ChromaMirror.SessionUri("http://localhost:1234/chromasdk").IsLoopback,"Local session accepted");
  bool refused=false;
  try{ChromaMirror.SessionUri("http://example.com:1234/chromasdk");}catch(IOException){refused=true;}
  Check(refused,"Non-local session rejected");
  Console.WriteLine("PASS conversion: "+patterns.Length+" patterns across 3 keyboard layouts, motion, masks, blackout and local session validation");
  if(args.Contains("--chroma"))Live();
  return 0;
 }

 static void CheckSharedLighting(){
  var catalog=PresetLibrary.BuiltIn();
  foreach(var preset in catalog){
   var scene=SharedLightingScene.FromPreset(preset,null);
   var frame=scene.Frame();
   Check(frame!=null&&frame.Pixels.Length==48,"Offline frame: "+preset.Name);
   Check(ChromaLayout.Keyboard(frame).Length==6&&ChromaLayout.Mouse(frame).Length==9&&ChromaLayout.Headset(frame).Length==5,"Shared outputs: "+preset.Name);
   if(preset.Mode==3){
    Check(frame.Pixels.All(b=>b==0),"Reactive scene rests between presses");
    scene.PulseKey();
    Check(scene.Frame().Pixels.Any(b=>b>0),"Reactive scene follows pad press");
   }
   if(preset.SavedWave!=null){
    var connected=preset.SavedWave.Copy();
    var after=SharedLightingScene.FromPreset(preset,7).Frame();
    Check(after.Settings.Speed==7&&after.Settings.Pattern==connected.Pattern&&after.Settings.SourcePreset==preset.Name,"Disconnected scene identity and speed");
   }
  }
  var dragon=catalog.Single(p=>p.Name=="Дракон");
  var pref=new SharedLightingPreferences{Preset=dragon.Name,Speed=4,Pending=true,Serial="TEST-ONE",Razer=false};
  var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")));
  string file=Path.Combine(dir.FullName,"preferences.json");
  try{
   pref.Save(file);
   var saved=SharedLightingPreferences.Load(file);
   Check(saved.CanApply(dragon,"TEST-ONE",true,true)&&!saved.CanApply(dragon,"TEST-TWO",true,true),"Rejoin the selected pad");
   Check(!saved.CanApply(dragon,"TEST-ONE",false,true)&&!saved.CanApply(dragon,"TEST-ONE",true,false),"Rejoin requires verified firmware and mapping");
   Check(saved.Preset==dragon.Name&&saved.Speed==4&&!saved.Razer&&saved.Lenovo,"Offline choice and device preferences survive restart");
   saved.Pending=false;saved.Save(file);
   Check(!SharedLightingPreferences.Load(file).CanApply(dragon,"TEST-ONE",true,true),"Successful handoff is consumed once");
  }finally{if(File.Exists(file))File.Delete(file);dir.Delete();}
 }
 static void Live(){
  var patterns=new[]{WavePattern.FourOrbitLights,WavePattern.PixelInvader,WavePattern.Lightning};
  var clock=Stopwatch.StartNew();
  var configs=patterns.Select(pattern=>new WaveConfig{Pattern=pattern,Palette=PaletteEffects.DefaultPalette()}).ToArray();
  var mirror=new ChromaMirror(()=>{
   var config=configs[Math.Min(configs.Length-1,(int)(clock.Elapsed.TotalSeconds/4))];
   double seconds=clock.Elapsed.TotalSeconds;
   return ChromaFrame.FromAnimation(WaveRenderer.Frame(config,seconds),config,seconds*WaveRenderer.PhasePerSecond(config.Speed));
  });
  try{
   while(clock.ElapsedMilliseconds<3500&&mirror.Status.Count(ch=>ch=='✓')<3)Thread.Sleep(100);
   Console.WriteLine(mirror.Status);
   Check(mirror.Status.Count(ch=>ch=='✓')==3,"Chroma did not accept all three device effects");
   for(int i=1;i<patterns.Length;i++){
    while(clock.Elapsed.TotalSeconds<4*i+2)Thread.Sleep(100);
    Check(mirror.Status.Count(ch=>ch=='✓')==3,"Chroma stopped accepting an effect: "+mirror.Status);
    Console.WriteLine(patterns[i]+": "+mirror.Status);
   }
  }finally{mirror.Stop().GetAwaiter().GetResult();}
 }
}
