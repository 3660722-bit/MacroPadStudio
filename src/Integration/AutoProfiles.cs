using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;

namespace MacroPadStudio {
sealed class AutoProfileSettings {
 public bool Enabled {get;set;}
 public int DefaultProfile {get;set;}
 public Dictionary<string,int> Applications {get;set;}
 public Dictionary<string,int> ProfileColors {get;set;}

 public AutoProfileSettings(){
  Applications=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
  ProfileColors=new Dictionary<string,int>(StringComparer.Ordinal);
 }
 public int ProfileFor(string executable){
  int profile;
  return Applications.TryGetValue(executable,out profile)?profile:DefaultProfile;
 }
 internal int? ColorFor(int profile){
  int rgb;
  return ProfileColors.TryGetValue(profile.ToString(),out rgb)?rgb:(int?)null;
 }
 internal void SetColor(int profile,int? rgb){
  string key=profile.ToString();
  if(rgb.HasValue)ProfileColors[key]=rgb.Value;
  else ProfileColors.Remove(key);
 }
 internal byte[] LightFor(int profile){
  int? rgb=ColorFor(profile);
  if(!rgb.HasValue)return null;
  if(rgb==0)return new byte[]{1,0,0,0,0,0,0,0,0,0,0};
  var light=new byte[]{1,0,1,4,0,0,1,0,0,0,0};
  LightingColor.Encode(Color.FromArgb(rgb.Value|unchecked((int)0xff000000)),light);
  return light;
 }
 internal static AutoProfileSettings Load(string file,int activeProfile){
  var settings=new AutoProfileSettings{DefaultProfile=activeProfile};
  if(!File.Exists(file))return settings;
  try{
   var loaded=new JavaScriptSerializer().Deserialize<AutoProfileSettings>(File.ReadAllText(file));
   if(loaded==null||!ValidProfile(loaded.DefaultProfile))return settings;
   settings.Enabled=loaded.Enabled;
   settings.DefaultProfile=loaded.DefaultProfile;
   if(loaded.Applications!=null)foreach(var rule in loaded.Applications)
    if(ValidProfile(rule.Value)&&IsExecutableName(rule.Key))settings.Applications[rule.Key]=rule.Value;
   if(loaded.ProfileColors!=null)foreach(var entry in loaded.ProfileColors){
    int profile;
    if(int.TryParse(entry.Key,out profile)&&ValidProfile(profile)&&entry.Value>=0&&entry.Value<=0xffffff)
     settings.SetColor(profile,entry.Value);
   }
  }catch(IOException){}
  catch(UnauthorizedAccessException){}
  catch(ArgumentException){}
  catch(InvalidOperationException){}
  return settings;
 }
 internal void Save(string file){
  Directory.CreateDirectory(Path.GetDirectoryName(file));
  string temporary=file+".tmp";
  File.WriteAllText(temporary,new JavaScriptSerializer().Serialize(this));
  if(File.Exists(file))File.Replace(temporary,file,null);
  else File.Move(temporary,file);
 }
 static bool ValidProfile(int profile){return profile>=0&&profile<6;}
 static bool IsExecutableName(string name){
  return !string.IsNullOrWhiteSpace(name)&&name.Length>4&&name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&
   name.IndexOfAny(Path.GetInvalidFileNameChars())<0;
 }
}

sealed class AutoProfileFocus {
 const int MinimumFocusMs=200;
 int? candidate;
 long since;
 bool applied;
 internal long FirstSeenAt {get{return since;}}

 internal int? Observe(string current,AutoProfileSettings settings,int activeProfile,long now){
  if(current==null||!settings.Enabled){Reset();return null;}
  int target=settings.ProfileFor(current);
  if(candidate!=target){
   candidate=target;
   since=now;
   applied=false;
  }
  if(applied||now-since<MinimumFocusMs)return null;
  applied=true;
  return target==activeProfile?(int?)null:target;
 }
 internal void Reset(){candidate=null;applied=false;}
}

sealed class ForegroundApplication {
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
 static readonly int StudioProcessId=GetStudioProcessId();
 static readonly HashSet<string> TransientApplications=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
  "StartMenuExperienceHost.exe","ShellExperienceHost.exe","SearchHost.exe","SearchApp.exe",
  "TextInputHost.exe","LockApp.exe","LogonUI.exe","CredentialUIBroker.exe"
 };
 IntPtr lastWindow;
 uint lastProcess;
 string lastExecutable;

 internal string Read(){
  IntPtr window=GetForegroundWindow();
  if(window==IntPtr.Zero)return null;
  uint process;
  GetWindowThreadProcessId(window,out process);
  if(process==0||process==StudioProcessId)return null;
  if(lastExecutable!=null&&lastWindow==window&&lastProcess==process)return ProfileApplication(lastExecutable);
  lastWindow=window;
  lastProcess=process;
  lastExecutable=null;
  try{
   using(var active=Process.GetProcessById((int)process))lastExecutable=active.ProcessName+".exe";
  }catch(ArgumentException){}
  catch(InvalidOperationException){}
  catch(System.ComponentModel.Win32Exception){}
  return ProfileApplication(lastExecutable);
 }
 static string ProfileApplication(string executable){return TransientApplications.Contains(executable)?null:executable;}
 static int GetStudioProcessId(){using(var current=Process.GetCurrentProcess())return current.Id;}
}
}
