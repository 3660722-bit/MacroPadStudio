using System;
using System.Drawing;
using System.IO;
using System.Linq;
using MacroPadStudio;

class PresetPreviewAuditTests {
 static void Check(bool passed,string reason){if(!passed)throw new Exception(reason);}
 [STAThread] static void Main(){
  var catalog=PresetLibrary.BuiltIn();
  Check(catalog.All(p=>p.CustomLight!=null||p.SoftwareWave||p.Mode!=2&&p.Mode!=4),"Factory single-color pulses are absent from the gallery");
  var basis=new byte[]{1,0,1,4,2,0,1,0,0,255,255};
  var rgb=new byte[84];
  int software=0,native=0,samples=0,offKeys=0;
  foreach(var preset in catalog){
   var preview=new PresetFrames(preset);
   if(preset.SoftwareWave){
    software++;
    var config=preset.SavedWave;
    var background=PaletteEffects.Background(config);
    foreach(double time in new[]{0.0,.08,.64,1.23,2.4,5.6,13.2,31.9}){
     var rendered=WaveRenderer.Frame(config,time);
     Check(preview.Frame(time).SequenceEqual(rendered),preset.Name+" preview vs transmitted frame");
     double phase=time*WaveRenderer.PhasePerSecond(config.Speed);
     for(int i=0;i<16;i++){
      if(WavePatterns.Level(config.Pattern,i,phase)!=0)continue;
      if(background.IsEmpty)offKeys++;
      double brightness=config.Brightness/4.0;
      Check(rendered[i*3]==Math.Round(background.R*brightness) &&
       rendered[i*3+1]==Math.Round(background.G*brightness) &&
       rendered[i*3+2]==Math.Round(background.B*brightness),preset.Name+" inactive key uses only its configured background");
     }
     samples++;
    }
    continue;
   }
   native++;
   var command=preset.Light(basis);
   var confirmed=SettingsCodec.LightReadback(SettingsCodec.PrepareLight(command,basis));
   Check(confirmed[2]==preset.Mode,preset.Name+" mode");
   if(preset.Mode==5){
    for(int i=0;i<16;i++){
     var c=preset.KeyColor(i);
     rgb[3*i]=c.R;rgb[3*i+1]=c.G;rgb[3*i+2]=c.B;
    }
   }
   var frame=preview.Frame(0);
   if(preset.Mode==0)Check(frame.All(c=>c==0)&&confirmed.Skip(1).All(c=>c==0),preset.Name+" firmware clears inactive fields");
   else if(confirmed[3]==0)Check(frame.All(c=>c==0),preset.Name+" lights off");
   else for(int i=0;i<16;i++){
    Color color=LightingPreview.At(confirmed,rgb,i,0);
    if(preset.Mode==3&&i!=5)color=Color.Black;
    Check(frame[3*i]==color.R&&frame[3*i+1]==color.G&&frame[3*i+2]==color.B,preset.Name+" encoded color");
   }
   if(preset.Mode==2||preset.Mode==4){
    var later=preview.Frame(1.7);
    Check(Enumerable.Range(0,16).All(i=>later.Take(3).SequenceEqual(later.Skip(3*i).Take(3))),preset.Name+" whole pad pulse");
    Check(new[]{.6,1.7,2.4}.Any(t=>!frame.SequenceEqual(preview.Frame(t))),preset.Name+" animates");
   }
  }
  Check(offKeys>0,"Sampled unlit software keys with no background");
  var lavender=new byte[]{1,0,4,4,2,0,1,255,184,125,219};
  var palette=lavender.ToArray();
  palette[6]=0;
  var normalized=SettingsCodec.LightReadback(SettingsCodec.PrepareLight(palette,lavender));
  Check(normalized.SequenceEqual(new byte[]{1,0,4,4,2,0,0,7,184,125,219}),"Firmware palette switch preserves inactive HSV and uses palette index 7");
  string path=Path.Combine(Path.GetTempPath(),"macropad-order-"+Guid.NewGuid()+".json");
  try{
   var order=new PresetOrder(path,new string[0]);
   var defaults=catalog.GroupBy(p=>p.Name,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).ToArray();
   int cycle=QuickPresetStrip.CycleSize;
   Check(cycle==18,"Six columns and three hotkey rows");
   var next=defaults[cycle];
   var moved=defaults.Skip(cycle).Take(1).Concat(defaults.Take(cycle)).Concat(defaults.Skip(cycle+1)).Select(p=>p.Name).ToArray();
   order.Save(moved);
   var restored=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<string[]>(File.ReadAllText(path));
   var ordered=new PresetOrder(path,restored).Apply(defaults).ToArray();
   Check(ordered.Length==defaults.Length&&ordered[0]==next&&ordered.Select(p=>p.Name).SequenceEqual(moved),"User reorder persists");
   var firstThree=ordered.Take(cycle).Select(p=>p.Name).ToArray();
   Check(PresetCycleSettings.NextIndex(firstThree,firstThree[cycle-1],1)==0,"Forward wraps after the first three rows");
   Check(PresetCycleSettings.NextIndex(firstThree,firstThree[0],-1)==cycle-1,"Reverse wraps within the first three rows");
   Check(PresetCycleSettings.NextIndex(firstThree,ordered[cycle].Name,1)==0,"Outside the first three rows starts at first tile");
   var existing=defaults.Take(30).ToArray();
   var extended=new PresetOrder(path,existing.Select(p=>p.Name).ToArray()).Apply(existing.Concat(defaults.Skip(30))).ToArray();
   Check(extended.Take(cycle).SequenceEqual(existing.Take(cycle))&&extended[cycle]==defaults[30],"New items follow the first three customized rows");
  }finally{File.Delete(path);}
  using(var strip=new QuickPresetStrip())Check(strip.CyclePresets().Length==QuickPresetStrip.CycleSize,"Gallery supplies only its first three rows to the hotkey");
  Console.WriteLine("PASS "+catalog.Count+" catalog entries, "+software+" software / "+samples+" frame comparisons, "+native+" native configurations; drag order and 18-slot wrap");
 }
}
