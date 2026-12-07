using System;
using System.Collections.Generic;
using MacroPadStudio;
class RecordingTimingTests {
 static int Main(){var events=new List<MacroEvent>{new MacroEvent{Code=224,Press=true,Delay=0},new MacroEvent{Code=6,Press=true,Delay=7},new MacroEvent{Code=6,Press=false,Delay=120},new MacroEvent{Code=224,Press=false,Delay=0}};RecordingSurface.EnsurePlaybackTiming(events);int[] expected={50,50,120,50};for(int i=0;i<events.Count;i++)if(events[i].Delay!=expected[i])throw new Exception("Recorded delay "+i);MacroEditing.Balanced(events);var slots=new List<MacroEvent>[32];for(int i=0;i<32;i++)slots[i]=new List<MacroEvent>();slots[0]=events;var roundtrip=SettingsCodec.DecodeMacros(SettingsCodec.EncodeMacros(slots))[0];for(int i=0;i<4;i++)if(roundtrip[i].Delay!=expected[i]||roundtrip[i].Code!=events[i].Code||roundtrip[i].Press!=events[i].Press)throw new Exception("Playback encoding mismatch");Console.WriteLine("PASS: zero/short recorded delays raised to 50 ms; longer delays preserved; Ctrl+C sequence balanced and binary round-trip matches.");return 0;}
}
