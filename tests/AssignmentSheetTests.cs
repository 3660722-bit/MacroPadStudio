using System;
using System.IO;
using System.Linq;
using MacroPadStudio;

class AssignmentSheetTests {
 static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
 static void Reject(string csv){
  try{AssignmentSheet.Read(csv);}catch(InvalidDataException){return;}
  throw new Exception("Invalid sheet accepted");
 }
 static void Main(string[] args){
  if(args.Length==1){
   var rows=AssignmentSheet.Read(File.ReadAllText(args[0]));
   Console.WriteLine(rows.Length+" CSV rows, "+rows.Count(row=>!string.IsNullOrEmpty(row.Description))+" descriptions.");
   return;
  }
  int count=0;
  foreach(var preset in AssignmentPreset.All){
   var rows=preset.Actions.Select((action,physical)=>new AssignmentSheetRow{
    Physical=physical,Value=action.Value,Description=action.Title
   }).ToArray();
   foreach(char separator in new[]{',',';'}){
    var output=AssignmentSheet.Write(rows,i=>"Элемент "+i,separator);
    var converted=AssignmentSheet.Read("\uFEFF"+output);
    Check(converted.Length==28,"Expected all elements");
    Check(converted.Select(row=>row.Value.Hex).SequenceEqual(rows.Select(row=>row.Value.Hex)),"HID round trip");
    Check(converted.Select(row=>row.Description).SequenceEqual(rows.Select(row=>row.Description)),"Description round trip");
    string process;
    foreach(string lang in new[]{"ru","en"}){
     L10n.Use(lang);
     var bound=AssignmentSheet.Write(rows,i=>"K",separator,preset.Executable);
     Check(AssignmentSheet.Read(bound,out process).Length==28&&process==preset.Executable,"Layout process round trip");
    }
    L10n.Use("ru");
    AssignmentSheet.Read(output,out process);
    Check(process==null,"Older CSV preserves the current process");
    count+=rows.Length;
   }
  }
  var special=new AssignmentSheetRow{Physical=0,Value=new Assignment{Type=32,A=9,B=46},Description="=пример; \"в кавычках\""};
  var csv=AssignmentSheet.Write(new[]{special},i=>"Клавиша");
  Check(csv.Contains("\"'="),"Literal equals & formula description protected for Excel");
  var restored=AssignmentSheet.Read(csv).Single();
  Check(restored.Description==special.Description&&restored.Value.Hex==special.Value.Hex,"Quoted partial selection round trip");
  var pair=new[]{special,new AssignmentSheetRow{Physical=1,Value=special.Value,Description="test"}};
  string conflicting=AssignmentSheet.Write(pair,i=>"K",';',"chrome.exe");
  int last=conflicting.LastIndexOf("chrome.exe",StringComparison.Ordinal);
  Reject(conflicting.Substring(0,last)+conflicting.Substring(last).Replace("chrome.exe","msedge.exe"));
  Reject(conflicting.Replace("chrome.exe","*.exe"));
  Reject(csv.Replace("\"K01\"","\"K90\""));
  Reject(csv+csv.Substring(csv.IndexOf('\n')+1));
  Reject(csv.Replace("Ctrl + Win","Ctrl + Super"));
  Reject(csv.TrimEnd().Substring(0,csv.TrimEnd().Length-1));
  Console.WriteLine("PASS "+count+" CSV rows, both separators, UTF-8 BOM, partial rows, notes, formula escaping and invalid data.");
 }
}
