using System;
using System.Collections.Generic;
using System.Linq;

namespace MacroPadStudio {
static class ActiveLightingPreset {
 public static string Resolve(IEnumerable<LightingPreset> presets,WaveConfig wave,DeviceSnapshot snapshot,string lastNative,Func<int,int> wire) {
  if(wave!=null){
   var software=presets.Where(p=>p.SoftwareWave&&p.SavedWave!=null&&p.SavedWave.Pattern==wave.Pattern);
   string source=wave.Pattern==WavePattern.FourOrbitLights?OrbitLights.CurrentName(wave.SourcePreset):wave.SourcePreset;
   var named=software.FirstOrDefault(p=>SameName(p.Name,source))
          ??software.FirstOrDefault(p=>SameName(p.Name,wave.Name));
   if(named!=null)return named.Name;
   return UniqueName(software.Where(p=>SameWave(p.SavedWave,wave)));
  }
  var native=presets.Where(p=>!p.SoftwareWave&&p.Mode==snapshot.Light[2]&&MatchesNative(p,snapshot,wire)).ToList();
  var last=native.FirstOrDefault(p=>SameName(p.Name,lastNative));
  return last==null?UniqueName(native):last.Name;
 }
 static bool SameName(string a,string b){return string.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
 static string UniqueName(IEnumerable<LightingPreset> matches) {
  var pair=matches.Take(2).ToArray();
  return pair.Length==1?pair[0].Name:null;
 }
 static bool SameWave(WaveConfig a,WaveConfig b) {
  return a.Speed==b.Speed&&a.Brightness==b.Brightness&&a.Color==b.Color&&a.BackgroundArgb==b.BackgroundArgb
   &&(a.Palette??new int[0]).SequenceEqual(b.Palette??new int[0]);
 }
 static bool MatchesNative(LightingPreset preset,DeviceSnapshot snapshot,Func<int,int> wire) {
  var actual=snapshot.Light;
  if(preset.Mode==0)return true;
  var expected=SettingsCodec.LightReadback(SettingsCodec.PrepareLight(preset.Light(actual),actual));
  if(expected[3]!=actual[3]||expected[5]!=actual[5]||expected[6]!=actual[6])return false;
  if(preset.Mode==5){
   if(wire==null)return false;
   for(int i=0;i<16;i++){
    int offset=wire(i)*3;
    var color=preset.KeyColor(i);
    if(snapshot.Rgb[offset]!=color.R||snapshot.Rgb[offset+1]!=color.G||snapshot.Rgb[offset+2]!=color.B)return false;
   }
   return true;
  }
  if(preset.Mode!=1&&expected[4]!=actual[4])return false;
  if(actual[6]==0)return expected.Skip(7).SequenceEqual(actual.Skip(7));
  return expected.Skip(8).SequenceEqual(actual.Skip(8));
 }
}
}
