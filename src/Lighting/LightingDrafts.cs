using System;
using System.Linq;
using System.Collections.Generic;
namespace MacroPadStudio {
public sealed class LightingDraftState {public WaveConfig Wave;public byte[] Light;public Dictionary<string,byte[]> Rgb;public string Name;public Dictionary<string,byte[]> PresetBaseRgb;}
public static class LightingDrafts {
 public static LightingDraftState Capture(LocalDrafts d){return new LightingDraftState{Wave=d.Wave==null?null:d.Wave.Copy(),Light=d.Light==null?null:d.Light.ToArray(),Rgb=d.Rgb.ToDictionary(p=>p.Key,p=>p.Value.ToArray()),Name=d.LightingName,PresetBaseRgb=d.PresetBaseRgb==null?null:d.PresetBaseRgb.ToDictionary(p=>p.Key,p=>p.Value.ToArray())};}
 public static void Remember(LocalDrafts d){d.LightingUndo=Capture(d);}
 public static void Undo(LocalDrafts d){if(d.LightingUndo==null)return;var previous=d.LightingUndo;d.LightingUndo=Capture(d);d.Wave=previous.Wave==null?null:previous.Wave.Copy();d.Light=previous.Light==null?null:previous.Light.ToArray();d.Rgb=previous.Rgb.ToDictionary(p=>p.Key,p=>p.Value.ToArray());d.LightingName=previous.Name;d.PresetBaseRgb=previous.PresetBaseRgb==null?null:previous.PresetBaseRgb.ToDictionary(p=>p.Key,p=>p.Value.ToArray());}
 public static void ClearPresetColors(LocalDrafts d){if(d.PresetBaseRgb!=null){d.Rgb=d.PresetBaseRgb.ToDictionary(p=>p.Key,p=>p.Value.ToArray());d.PresetBaseRgb=null;}}
 public static void Preset(LocalDrafts d,LightingPreset preset,byte[] basis,Func<int,int> wire){Remember(d);ClearPresetColors(d);d.Light=preset.Light(basis);d.Wave=preset.SoftwareWave?(preset.SavedWave??d.LastWave??new WaveConfig{Red=preset.Colors[0].R,Green=preset.Colors[0].G,Blue=preset.Colors[0].B,Speed=preset.Speed}).Copy():null;if(preset.Mode==5&&!preset.SoftwareWave){d.PresetBaseRgb=d.Rgb.ToDictionary(p=>p.Key,p=>p.Value.ToArray());for(int i=0;i<16;i++){var c=preset.KeyColor(i);d.Rgb[wire(i).ToString()]=new[]{c.R,c.G,c.B};}}if(d.Wave!=null)d.Wave.SourcePreset=preset.Name;d.LightingName=preset.Name;}
 public static void Color(LocalDrafts d,int wire,byte[] rgb){if(wire<0||wire>=16||rgb==null||rgb.Length!=3)throw new InvalidOperationException(L10n.T("Выберите клавишу на схеме"));Remember(d);if(d.PresetBaseRgb!=null)d.PresetBaseRgb[wire.ToString()]=rgb.ToArray();d.Rgb[wire.ToString()]=rgb.ToArray();d.LightingName="Моя расцветка";}
}
}
