using System;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using MacroPadStudio;

class AssignmentPresetTests {
 static void Check(bool result,string reason){if(!result)throw new Exception(reason);}
 static void Main(){
  var presets=AssignmentPreset.All;
  Check(presets.Length==52&&ApplicationAssignmentPresets.All.Length==48,"Fifty apps and two system layouts");
  Check(presets.Select(p=>p.Name).Distinct().Count()==52,"Unique names");
  Check(presets.GroupBy(p=>p.Category).Count()==7,"Seven menu categories");
  var numpad=AssignmentPreset.Find("Нампад");
  Check(numpad.Actions.Take(16).Select(a=>(int)a.Value.B).SequenceEqual(new[]{95,96,97,86,92,93,94,87,89,90,91,84,85,98,99,88}),"Numpad uses dedicated HID keypad keys in physical order");
  Check(numpad.Actions[16].Value.B==83,"Num Lock on left regulator press");
  var wireOrder=Enumerable.Range(0,28).Reverse().ToArray();
  var blank=new byte[112];
  var editable=KeyCatalog.Keyboard().Concat(KeyCatalog.Mouse()).Concat(KeyCatalog.Media()).ToArray();
  foreach(var preset in presets){
   Check(preset.Actions.Length==28&&preset.Actions.All(a=>!string.IsNullOrEmpty(a.Title)),"All physical actions are named");
   Check(preset.Actions.Select(p=>p.Value.Hex).Distinct().Count()>=22,"Complete layout with distinct actions in "+preset.Name);
   Check(preset.Description(0,preset.Actions[0].Value).Contains(preset.Actions[0].Title),"App command is visible");
   Check(preset.Description(0,new Assignment{Type=19})==null,"Changed mapping does not claim the preset command");
   var mapped=preset.Differences(blank,wireOrder);
   Check(mapped.Count==28,"All 28 slots mapped");
   var data=new byte[112];
   for(int i=0;i<28;i++){
    var wire=wireOrder[i];
    var a=mapped[wire.ToString()];
    Check(a.Hex==preset.Actions[i].Value.Hex,"Uses physical-to-wire map");
    Check(editable.Any(item=>item.Type==a.Type&&(a.Type==32?item.B==a.B:item.A==a.A&&item.B==a.B&&item.C==a.C)),"Editable in Studio");
    Array.Copy(new byte[]{a.Type,a.A,a.B,a.C},0,data,wire*4,4);
   }
   Check(preset.Differences(data,wireOrder).Count==0,"Existing assignments are omitted from write");
   var previous=new Dictionary<string,Assignment>{{"14",new Assignment{Type=32,A=1,B=6}}};
   var draft=new LocalDrafts{Profile=0,AssignmentPresetName=preset.Name,BeforeAssignmentPreset=previous,Assignments=mapped};
   draft.AssignmentNotes["0:"+preset.Actions[0].Value.Hex]="Личное описание";
   var json=new JavaScriptSerializer();
   var restored=json.Deserialize<LocalDrafts>(json.Serialize(draft));
   Check(restored.AssignmentPresetName==preset.Name&&restored.BeforeAssignmentPreset["14"].Hex==previous["14"].Hex,"Previous draft survives restart");
   Check(restored.AssignmentNotes.Values.Single()=="Личное описание","Custom description survives restart");
  }
  try{presets[0].Differences(blank,Enumerable.Repeat(0,28).ToArray());}
  catch(InvalidOperationException){Console.WriteLine("PASS 52 layouts, 1456 mappings, preset and custom descriptions, changed-only writes and draft persistence");return;}
  throw new Exception("Duplicated wire indices accepted");
 }
}
