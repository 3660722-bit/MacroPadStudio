using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Web.Script.Serialization;
namespace MacroPadStudio {
public sealed class SavedLightingPreset {public WaveConfig Wave;public string Name;public byte[] Light,Rgb;}
public static class PresetLibrary {
 static string PathName {get{return Path.Combine(Program.Data,"MyLightingPresets.json");}}
 internal static List<LightingPreset> BuiltIn(){return LightingPreset.All().Where(p=>p.SoftwareWave||p.Mode!=2&&p.Mode!=4).ToList();}
 public static List<LightingPreset> All(){var all=BuiltIn();if(!File.Exists(PathName))return all;var saved=new JavaScriptSerializer().Deserialize<List<SavedLightingPreset>>(File.ReadAllText(PathName));foreach(var p in saved){if(p==null||string.IsNullOrWhiteSpace(p.Name))continue;try{SettingsCodec.ValidateLight(p.Light);if(p.Wave!=null)p.Wave.Validate();}catch(InvalidOperationException){continue;}if(p.Rgb==null||p.Rgb.Length!=48)continue;var colors=Enumerable.Range(0,16).Select(i=>Color.FromArgb(p.Rgb[i*3],p.Rgb[i*3+1],p.Rgb[i*3+2])).ToArray();all.Insert(0,new LightingPreset{SoftwareWave=p.Wave!=null,SavedWave=p.Wave,Name=p.Name,Mode=p.Light[2],Speed=p.Light[4],CustomLight=p.Light,PerKeyColors=p.Light[2]==5&&p.Wave==null?colors:null,Colors=p.Wave!=null?(p.Wave.Palette==null?new[]{p.Wave.Color}:p.Wave.Palette.Select(Color.FromArgb).ToArray()):p.Light[2]==5?colors:new[]{LightingPreview.Hsv(p.Light[8]*360.0/255,p.Light[9]/255.0,p.Light[2]==0?0:p.Light[10]/255.0)},Description="Ваш пресет · сохранён на этом компьютере"});}return all;}
 public static string UniqueName(string name,IEnumerable<string> existing){name=name.Trim();var names=new HashSet<string>(existing,StringComparer.OrdinalIgnoreCase);if(!names.Contains(name))return name;string stem=name.Length>52?name.Substring(0,52):name;for(int i=2;i<10000;i++){string candidate=stem+" ("+i+")";if(!names.Contains(candidate))return candidate;}throw new InvalidOperationException(L10n.T("Слишком много пресетов с одинаковым названием"));}
 public static string Save(string name,byte[] light,byte[] rgb,WaveConfig wave=null){if(string.IsNullOrWhiteSpace(name)||name.Length>60||rgb.Length!=48)throw new InvalidOperationException(L10n.T("Введите название до 60 символов"));SettingsCodec.ValidateLight(light);var saved=File.Exists(PathName)?new JavaScriptSerializer().Deserialize<List<SavedLightingPreset>>(File.ReadAllText(PathName)):new List<SavedLightingPreset>();name=UniqueName(name,saved.Select(p=>p.Name));saved.Add(new SavedLightingPreset{Wave=wave==null?null:wave.Copy(),Name=name,Light=light.ToArray(),Rgb=rgb.ToArray()});string temp=PathName+".tmp";File.WriteAllText(temp,new JavaScriptSerializer().Serialize(saved));if(File.Exists(PathName))File.Replace(temp,PathName,PathName+".previous");else File.Move(temp,PathName);return name;}
}
}
