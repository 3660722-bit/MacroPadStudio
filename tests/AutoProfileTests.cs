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
   var disabled=AutoProfileSettings.Load(file,4);
   Check(!disabled.Enabled&&disabled.DefaultProfile==4,"Missing settings stay disabled and use the current bank");
   var settings=new AutoProfileSettings{Enabled=true,DefaultProfile=2};
   settings.Applications["Work.exe"]=0;
   settings.Applications["chrome.exe"]=1;
   settings.Applications["msedge.exe"]=1;
   settings.SetColor(0,0x00ff00);
   settings.SetColor(1,0x0000ff);
   settings.SetColor(2,0);
   settings.SetColor(6,0x010101);
   settings.SetColor(4,0x1000000);
   settings.Save(file);
   settings=AutoProfileSettings.Load(file,4);
   Check(settings.Enabled&&settings.ProfileFor("CHROME.EXE")==1&&settings.ProfileFor("unknown.exe")==2,"Saved app rules, case-insensitive matches and fallback");
   Check(SettingsCodec.LightReadback(settings.LightFor(0)).SequenceEqual(new byte[]{1,0,1,4,0,0,1,255,85,255,255}),"Green mode and hue");
   Check(SettingsCodec.LightReadback(settings.LightFor(1)).SequenceEqual(new byte[]{1,0,1,4,0,0,1,255,170,255,255}),"Blue mode and hue");
   Check(settings.LightFor(2).SequenceEqual(new byte[]{1,0,0,0,0,0,0,0,0,0,0}),"Off mode has no color or brightness");
   Check(settings.LightFor(3)==null&&settings.LightFor(4)==null&&settings.LightFor(6)==null,"Unconfigured and invalid colors do not replace lighting");
   var focus=new AutoProfileFocus();
   Check(!focus.Observe("work.exe",settings,2,0).HasValue,"Wait for stable focus");
   Check(!focus.Observe("chrome.exe",settings,2,150).HasValue,"Discard the previous candidate");
   Check(!focus.Observe("chrome.exe",settings,2,349).HasValue,"Debounce the latest profile");
   Check(focus.Observe("msedge.exe",settings,2,350)==1,"Browsers targeting the same profile share the debounce");
   Check(!focus.Observe("chrome.exe",settings,2,800).HasValue,"Do not retry indefinitely for the same focus");
   Check(!focus.Observe("msedge.exe",settings,1,850).HasValue&&
    !focus.Observe("msedge.exe",settings,1,1200).HasValue,"Several browsers can use the same bank");
   Check(!focus.Observe(null,settings,1,1400).HasValue,"Studio or an unavailable window keeps the last profile");
   Check(!focus.Observe("other.exe",settings,1,1500).HasValue&&
    focus.Observe("other.exe",settings,1,1800)==2,"Apply the chosen default to an unlisted app");
   int active=2;
   for(int attempt=0;attempt<60;attempt++){
    int expected=attempt%2;
    string app=expected==0?"Work.exe":"Chrome.exe";
    long first=3000+attempt*500;
    Check(!focus.Observe(app,settings,active,first).HasValue,"Wait for stable focus before a switch");
    Check(focus.Observe(app,settings,active,first+200)==expected,"Automatic switching stays available");
    active=expected;
   }
   settings.Enabled=false;
   Check(!focus.Observe("work.exe",settings,2,2500).HasValue,"Pausing blocks automatic switches");
   settings.Save(file);
   Check(!AutoProfileSettings.Load(file,5).Enabled,"Saved disabled state");
   File.WriteAllText(file,"{\"Enabled\":true,\"DefaultProfile\":2,\"Applications\":{\"chrome.exe\":1}}");
   var legacy=AutoProfileSettings.Load(file,4);
   Check(legacy.Enabled&&legacy.ProfileFor("Chrome.exe")==1&&legacy.LightFor(1)==null,"Existing rules without lighting still work");
   Console.WriteLine("PASS profile lighting, saved and legacy rules, debounce, shared browser profile and 60 automatic transitions");
  }finally{
   if(File.Exists(file))File.Delete(file);
   if(File.Exists(file+".tmp"))File.Delete(file+".tmp");
   if(Directory.Exists(folder))Directory.Delete(folder);
  }
 }
}
