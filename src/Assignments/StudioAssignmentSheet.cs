using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed partial class StudioForm {
 readonly string SheetFileFilter=L10n.T("Таблица раскладки CSV (*.csv)|*.csv");

 void ExportAssignmentSheet(){
  if(busy||drafts==null||editor.Snapshot==null||topology==null)return;
  try{
   using(var dialog=new SaveFileDialog{Filter=SheetFileFilter,DefaultExt="csv",FileName="MacroPad-profile-"+(drafts.Profile+1)+".csv"}){
    if(dialog.ShowDialog(this)!=DialogResult.OK)return;
    var rows=Enumerable.Range(0,28).Select(physical=>new AssignmentSheetRow{
     Physical=physical,Value=DisplayedAssignment(physical),Description=AssignmentDescription(physical)
    });
    char separator=System.Globalization.CultureInfo.CurrentCulture.TextInfo.ListSeparator==","?',':';';
    File.WriteAllText(dialog.FileName,AssignmentSheet.Write(rows,physical=>assignmentList.Items[physical].Text,separator,drafts.ProcessBinding(true)),new UTF8Encoding(true));
    status.Text=L10n.T("Таблица назначений выгружена.");
   }
  }catch(Exception error){Error(error);}
 }

 void ImportAssignmentSheet(){
  if(busy||drafts==null||editor.Snapshot==null||topology==null)return;
  try{
   using(var dialog=new OpenFileDialog{Filter=SheetFileFilter,CheckFileExists=true}){
    if(dialog.ShowDialog(this)!=DialogResult.OK)return;
    if(new FileInfo(dialog.FileName).Length>196608)throw new InvalidDataException(L10n.T("Таблица слишком большая."));
    string process;
    var rows=AssignmentSheet.Read(File.ReadAllText(dialog.FileName,new UTF8Encoding(false,true)),out process);
    var changes=new Dictionary<string,Assignment>();
    var descriptions=new Dictionary<string,string>();
    foreach(var row in rows){
     int wire=PhysicalWire(row.Physical);
     if(At(wire).Hex!=row.Value.Hex){
      SettingsCodec.ValidateKey(wire,row.Value);
      row.Value.Index=wire;
      changes.Add(wire.ToString(),row.Value);
     }
     descriptions.Add(AssignmentNoteKey(row.Physical,row.Value),row.Description);
    }
    StageAssignmentChanges("Таблица CSV",changes,descriptions,process);
   }
  }catch(Exception error){Error(error);}
 }
}
}
