using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows.Forms;
namespace MacroPadStudio {
public sealed class PresetCycleSettings {
 public int Version=1;public bool Enabled=true;public string ActiveName;
 public List<string> Names=new List<string>{"Плазменная туманность","Лавовая плазма","Киберпанк","Звёзды","Молнии","Спираль","Спираль 2","Змейка","Космический вихрь","Неоновый дождь"};
 public static string PathName {get{return Path.Combine(Program.Data,"LightingCycle.json");}}
 public void Validate(){if(Version!=1||Names==null||Names.Count<2||Names.Count>200||Names.Any(string.IsNullOrWhiteSpace)||Names.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=Names.Count)throw new InvalidOperationException(L10n.T("В списке переключения нужны минимум два разных пресета."));}
 public static PresetCycleSettings Load(){if(!File.Exists(PathName))return new PresetCycleSettings();var s=new JavaScriptSerializer().Deserialize<PresetCycleSettings>(File.ReadAllText(PathName));if(s==null)throw new InvalidOperationException(L10n.T("Не удалось прочитать список подсветки."));s.Validate();return s;}
 public void Save(){Validate();string temp=PathName+".tmp";File.WriteAllText(temp,new JavaScriptSerializer().Serialize(this));if(File.Exists(PathName))File.Replace(temp,PathName,PathName+".previous");else File.Move(temp,PathName);}
 public List<LightingPreset> Resolve(IEnumerable<LightingPreset> available){var all=available.Where(p=>p.SoftwareWave&&p.SavedWave!=null).ToList();return Names.Select(n=>all.FirstOrDefault(p=>p.Name.Equals(n,StringComparison.OrdinalIgnoreCase))).Where(p=>p!=null).ToList();}
 public static int NextIndex(IList<string> names,string current,int direction){if(names==null||names.Count==0)throw new InvalidOperationException(L10n.T("В списке нет доступных пресетов."));int index=-1;for(int i=0;i<names.Count;i++)if(string.Equals(names[i],current,StringComparison.OrdinalIgnoreCase)){index=i;break;}return index<0?(direction<0?names.Count-1:0):(index+(direction<0?-1:1)+names.Count)%names.Count;}
 public static int VirtualKey(Assignment a){if(a==null||a.Type!=32||a.A!=0||a.B==0||a.C!=0)return 0;for(int v=1;v<=254;v++)if(KeyCatalog.Usage((Keys)v)==a.B)return v;return 0;}
}
}
