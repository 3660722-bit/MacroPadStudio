using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;

namespace MacroPadStudio {
sealed class AutoProfileSettings {
 public bool Enabled {get;set;}
 readonly string[] processes=new string[6];
 public Dictionary<string,int> ProfileColors {get;set;}

 public AutoProfileSettings(){
  ProfileColors=new Dictionary<string,int>(StringComparer.Ordinal);
 }
 public int ProfileFor(string executable){
  if(!string.IsNullOrEmpty(executable))for(int i=1;i<processes.Length;i++)
   if(string.Equals(executable,processes[i],StringComparison.OrdinalIgnoreCase))return i;
  return 0;
 }
 internal void Bind(int slot,string executable){
  if(slot>0&&slot<processes.Length)processes[slot]=executable;
 }
 internal static string NormalizeProcess(string name){
  name=(name??"").Trim();
  if(name.Length==0)return "";
  if(name.Length>255||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||name.StartsWith(".")||name.EndsWith("."))
   throw new FormatException(L10n.T("Введите имя процесса, например chrome.exe."));
  return Path.HasExtension(name)?name:name+".exe";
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
 internal static AutoProfileSettings Load(string file){
  var settings=new AutoProfileSettings();
  if(!File.Exists(file))return settings;
  try{
   var loaded=new JavaScriptSerializer().Deserialize<AutoProfileSettings>(File.ReadAllText(file));
   if(loaded==null)return settings;
   settings.Enabled=loaded.Enabled;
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
}

sealed class AutoProfileFocus {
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
  if(applied)return null;
  applied=true;
  return target==activeProfile?(int?)null:target;
 }
 internal void Reset(){candidate=null;applied=false;}
}

sealed class ForegroundApplication {
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern bool GetCursorPos(out Point point);
 [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point point);
 [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr window,uint flag);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr window,StringBuilder name,int size);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
 static readonly int StudioProcessId=GetStudioProcessId();
 static readonly HashSet<string> TransientApplications=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
  "StartMenuExperienceHost.exe","ShellExperienceHost.exe","SearchHost.exe","SearchApp.exe",
  "TextInputHost.exe","LockApp.exe","LogonUI.exe","CredentialUIBroker.exe"
 };
 IntPtr lastWindow;
 uint lastProcess;
 bool lastByPointer;
 string lastExecutable;

 static IntPtr WindowUnderPointer(){
  Point point;
  if(!GetCursorPos(out point))return IntPtr.Zero;
  var window=WindowFromPoint(point);
  if(window==IntPtr.Zero)return IntPtr.Zero;
  return GetAncestor(window,2); // GA_ROOT resolves child controls to their application's window.
 }
 static bool IsTransientWindow(IntPtr window){
  var name=new StringBuilder(128);
  GetClassName(window,name,name.Capacity);
  switch(name.ToString()){
   case "Shell_TrayWnd":case "Shell_SecondaryTrayWnd":case "NotifyIconOverflowWindow":
   case "tooltips_class32":case "#32768":return true;
   default:return false;
  }
 }
 internal string Read(bool byPointer){
  IntPtr window=byPointer?WindowUnderPointer():GetForegroundWindow();
  if(window==IntPtr.Zero)return null;
  uint process;
  GetWindowThreadProcessId(window,out process);
  if(process==0||process==StudioProcessId)return null;
  if(lastWindow==window&&lastProcess==process&&lastByPointer==byPointer)return lastExecutable;
  lastByPointer=byPointer;
  lastWindow=window;
  lastProcess=process;
  lastExecutable=null;
  if(byPointer&&IsTransientWindow(window))return null;
  try{
   using(var active=Process.GetProcessById((int)process)){
    lastExecutable=active.ProcessName+".exe";
    try{lastExecutable=Path.GetFileName(active.MainModule.FileName);}
    catch(System.ComponentModel.Win32Exception){}
   }
  }catch(ArgumentException){}
  catch(InvalidOperationException){}
  catch(System.ComponentModel.Win32Exception){}
  lastExecutable=ProfileApplication(lastExecutable);
  return lastExecutable;
 }
 static string ProfileApplication(string executable){return TransientApplications.Contains(executable)?null:executable;}
 static int GetStudioProcessId(){using(var current=Process.GetCurrentProcess())return current.Id;}
}
}
