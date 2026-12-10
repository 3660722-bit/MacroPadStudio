using System;
using System.IO;
using System.Linq;
using MacroPadStudio;

static class AutoProfileTests {
 static void Check(bool passed,string reason){if(!passed)throw new InvalidOperationException(reason);}

 static void Main(){
  string folder=Path.Combine(Path.GetTempPath(),"macropad-auto-profile-"+Guid.NewGuid().ToString("N"));
  string file=Path.Combine(folder,"rules.json");
  try{
   var settings=AutoProfileSettings.Load(file);
   Check(!settings.Enabled&&settings.ProfileFor("anything.exe")==0,"Base bank handles all unmatched windows");
   settings.Enabled=true;
   settings.SetColor(0,0x00ff00);
   settings.SetColor(1,0x0000ff);
   settings.SetColor(2,0);
   settings.SetColor(6,0x010101);
   settings.SetColor(4,0x1000000);
   settings.Save(file);
   settings=AutoProfileSettings.Load(file);
   var layout=new LocalDrafts{AppliedAssignmentPreset="Google Chrome"};
   Check(layout.ProcessBinding(false)=="chrome.exe","Built-in browser layout works without selecting an executable");
   layout.AssignmentPresetName="Blender";
   Check(layout.ProcessBinding(true)=="blender.exe"&&layout.ProcessBinding(false)=="chrome.exe","Preview does not change active routing");
   layout.PendingLayoutExecutable="custom.exe";
   Check(layout.ProcessBinding(true)=="custom.exe","Staged override");
   layout.AssignmentPresetName=null;layout.LayoutExecutable="other.exe";
   Check(layout.ProcessBinding(false)=="other.exe","Manual override of a preset");
   typeof(Program).GetField("Data").SetValue(null,folder);
   layout.Profile=1;layout.Serial="AUTO-TEST";
   layout.Save();
   Check(LocalDrafts.Load(1,"AUTO-TEST").ProcessBinding(false)=="other.exe","Manual process name survives restart");
   layout.LayoutExecutable="";
   Check(layout.ProcessBinding(false)=="","Explicitly unbinding a preset is supported");
   settings.Bind(4,"chrome.exe");settings.Bind(1,"chrome.exe");
   Check(settings.Enabled&&settings.ProfileFor("CHROME.EXE")==1&&settings.ProfileFor("unknown.exe")==0,"First matching layout wins");
   settings.Bind(1,"work.exe");
   Check(settings.ProfileFor("chrome.exe")==4,"Editing a process releases its old match");
   settings.Bind(1,"chrome.exe");
   Check(SettingsCodec.LightReadback(settings.LightFor(0)).SequenceEqual(new byte[]{1,0,1,4,0,0,1,255,85,255,255}),"Green mode and hue");
   Check(SettingsCodec.LightReadback(settings.LightFor(1)).SequenceEqual(new byte[]{1,0,1,4,0,0,1,255,170,255,255}),"Blue mode and hue");
   Check(settings.LightFor(2).SequenceEqual(new byte[]{1,0,0,0,0,0,0,0,0,0,0}),"Off mode has no color or brightness");
   Check(settings.LightFor(3)==null&&settings.LightFor(4)==null&&settings.LightFor(6)==null,"Unconfigured and invalid colors do not replace lighting");
   var focus=new AutoProfileFocus();
   Check(focus.Observe("chrome.exe",settings,0,0)==1,"Immediately select the hovered layout");
   Check(!focus.Observe("Chrome.exe",settings,1,10).HasValue,"Repeated observations do not select the same profile");
   Check(focus.Observe("work.exe",settings,1,20)==0,"Moving to a different app immediately selects the base");
   Check(!focus.Observe(null,settings,0,30).HasValue,"Studio and the taskbar keep the current slot");
   int active=2;
   for(int attempt=0;attempt<60;attempt++){
    int expected=attempt%2;
    string app=expected==0?"Work.exe":"Chrome.exe";
    Check(focus.Observe(app,settings,active,3000+attempt*32)==expected,"First observation selects the new slot");
    active=expected;
   }
   settings.Enabled=false;
   Check(!focus.Observe("work.exe",settings,2,2500).HasValue,"Pausing blocks automatic switches");
   settings.Save(file);
   Check(!AutoProfileSettings.Load(file).Enabled,"Saved disabled state");
   File.WriteAllText(file,"{\"Enabled\":true,\"DefaultProfile\":2,\"Applications\":{\"chrome.exe\":1}}");
   var legacy=AutoProfileSettings.Load(file);
   Check(legacy.Enabled&&legacy.ProfileFor("Chrome.exe")==0&&legacy.LightFor(1)==null,"Old manual rules cannot override layout metadata");
   legacy.Bind(1,AssignmentPreset.Find("Google Chrome").Executable);
   focus.Reset();
   Check(focus.Observe("chrome.exe",legacy,2,0)==1,"Immediate hover also works after migration");
   Check(!focus.Observe(null,legacy,1,600).HasValue,"Hover over Studio or a taskbar keeps the bank");
   Console.WriteLine("PASS layout-based routing, stored overrides, duplicate priority, legacy migration, immediate hover and 60 transitions");
  }finally{
   if(File.Exists(file))File.Delete(file);
   if(File.Exists(file+".tmp"))File.Delete(file+".tmp");
   if(Directory.Exists(folder))Directory.Delete(folder,true);
  }
 }
}
