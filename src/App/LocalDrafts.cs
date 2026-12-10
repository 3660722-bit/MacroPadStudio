using System;
using System.IO;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace MacroPadStudio {
public sealed class MacroDraftRow {public string Kind,Key,Action,Delay;}
public sealed class LocalDrafts {
 public int Version=1,Profile;
 public string Serial;
 public Dictionary<string,Assignment> Assignments=new Dictionary<string,Assignment>();
 public Dictionary<string,Assignment> BeforeAssignmentPreset;
 public Dictionary<string,string> PendingSheetDescriptions;
 public string LayoutExecutable,PendingLayoutExecutable;
 internal string ProcessBinding(bool includeDraft){
  if(includeDraft&&AssignmentPresetName!=null&&PendingLayoutExecutable!=null)return PendingLayoutExecutable;
  var preset=AssignmentPreset.Find(includeDraft&&AssignmentPresetName!=null?AssignmentPresetName:AppliedAssignmentPreset);
  if(includeDraft&&AssignmentPresetName!=null&&preset!=null)return preset.Executable;
  if(preset==null)preset=AssignmentPreset.Find(AppliedAssignmentPreset);
  return LayoutExecutable??(preset==null?"":preset.Executable);
 }
 public string AssignmentPresetName,AppliedAssignmentPreset;
 public Dictionary<string,string> AssignmentNotes=new Dictionary<string,string>();
 public Dictionary<string,byte[]> Rgb=new Dictionary<string,byte[]>();
 public Dictionary<string,List<MacroDraftRow>> Macros=new Dictionary<string,List<MacroDraftRow>>();
 public WaveConfig Wave,LastWave;public byte[] Light;public LightingDraftState LightingUndo;public string LightingName,ActiveNativePreset;public Dictionary<string,byte[]> PresetBaseRgb;
 public byte[] ProfileLight,ProfileRgb;
 public Dictionary<string,WebsiteBinding> Websites=new Dictionary<string,WebsiteBinding>();
 public Dictionary<string,PadSceneBinding> SceneKeys=new Dictionary<string,PadSceneBinding>();
 public int Count {get{return Assignments.Count+Rgb.Count+Macros.Count+(Light==null?0:1)+(Wave==null?0:1)+(PendingSheetDescriptions==null?0:PendingSheetDescriptions.Count);}}
 static string FilePath(int profile,string serial){if(profile<0||profile>5)throw new InvalidOperationException(L10n.T("Неверный профиль черновика"));return Path.Combine(DeviceIdentity.DirectoryFor(serial,"Drafts"),"profile-"+profile+".json");}
#if !PUBLIC_BETA
 public static LocalDrafts Load(int profile){return Load(profile,Backups.Device().Serial);}
#endif
 public static LocalDrafts Load(int profile,string serial){string path=FilePath(profile,serial);if(!File.Exists(path))return new LocalDrafts{Profile=profile,Serial=serial};if(new FileInfo(path).Length>1000000)throw new IOException(L10n.T("Черновик слишком большой"));var d=new JavaScriptSerializer{MaxJsonLength=1000000}.Deserialize<LocalDrafts>(File.ReadAllText(path));if(d==null||d.Profile!=profile||!DeviceIdentity.Matches(d.Serial,serial)||d.Version!=1||d.Assignments==null||d.Rgb==null||d.Macros==null)throw new IOException(L10n.T("Черновик повреждён. Исходный файл сохранён: ")+path);if(d.SceneKeys==null)d.SceneKeys=new Dictionary<string,PadSceneBinding>();if(d.AssignmentNotes==null)d.AssignmentNotes=new Dictionary<string,string>();OrbitLights.UpgradeSavedWave(d.Wave);OrbitLights.UpgradeSavedWave(d.LastWave);return d;}
 public void Save(){string path=FilePath(Profile,Serial);Directory.CreateDirectory(Path.GetDirectoryName(path));string text=new JavaScriptSerializer{MaxJsonLength=1000000}.Serialize(this);string temp=path+".tmp";File.WriteAllText(temp,text);if(File.Exists(path)){string previous=path+".previous";File.Replace(temp,path,previous);}else File.Move(temp,path);}
}
public sealed class WebsiteBinding { public string Url; public byte Trigger; }
}
