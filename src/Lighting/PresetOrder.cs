using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace MacroPadStudio {
sealed class PresetOrder {
 readonly string path;
 string[] names;
 internal PresetOrder(string path,string[] names){this.path=path;this.names=names;}
 internal static PresetOrder Load(){
  string path=Path.Combine(Program.Data,"LightingPresetOrder.json");
  string[] names=null;
  try{if(File.Exists(path))names=new JavaScriptSerializer().Deserialize<string[]>(File.ReadAllText(path));}
  catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(InvalidOperationException){}
  return new PresetOrder(path,names??new string[0]);
 }
 internal IEnumerable<LightingPreset> Apply(IEnumerable<LightingPreset> defaults){
  var unique=defaults.GroupBy(p=>p.Name,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).ToArray();
  var byName=unique.ToDictionary(p=>p.Name,StringComparer.OrdinalIgnoreCase);
  var retained=new List<LightingPreset>();
  foreach(var savedName in names){
   string name=OrbitLights.CurrentName(savedName);
   LightingPreset preset;
   if(name!=null&&byName.TryGetValue(name,out preset)){
    byName.Remove(name);
    retained.Add(preset);
   }
  }
  var added=unique.Where(p=>byName.ContainsKey(p.Name));
  return retained.Take(QuickPresetStrip.CycleSize).Concat(added).Concat(retained.Skip(QuickPresetStrip.CycleSize));
 }
 internal void Save(IEnumerable<string> order){
  var updated=order.ToArray();
  string temp=path+".tmp";
  File.WriteAllText(temp,new JavaScriptSerializer().Serialize(updated));
  if(File.Exists(path))File.Replace(temp,path,path+".previous");
  else File.Move(temp,path);
  names=updated;
 }
}
}
