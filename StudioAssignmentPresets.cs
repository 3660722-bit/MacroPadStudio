using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed partial class StudioForm {
 TableLayoutPanel assignmentInspector;
 Button assignmentPresets,applyAssignmentPreset;
 Control discardAssignment;
 Label assignmentPresetStatus;
 FlowLayoutPanel assignmentPresetActions;

 void BuildPresetMenu(TableLayoutPanel profileBar){
  assignmentPresets=Btn(L10n.T("Пресеты  ▾"),delegate{});
  assignmentPresets.AccessibleName=L10n.T("Пресеты раскладки");
  assignmentPresets.AutoSize=false;
  assignmentPresets.Dock=DockStyle.Fill;
  assignmentPresets.Margin=new Padding(7,0,0,0);
  assignmentPresets.Enabled=false;
  var menu=new ContextMenuStrip{Renderer=new StudioMenuRenderer(),ShowImageMargin=false,Font=Font};
  foreach(var group in AssignmentPreset.All.GroupBy(preset=>preset.Category).OrderBy(group=>group.Key)){
   var section=new ToolStripMenuItem(L10n.Caption(group.Key));
   foreach(var preset in group.OrderBy(preset=>preset.Name))
    section.DropDownItems.Add(L10n.Caption(preset.Name),null,delegate{StageAssignmentPreset(preset);});
   section.DropDown.Renderer=menu.Renderer;
   ((ToolStripDropDownMenu)section.DropDown).ShowImageMargin=false;
   menu.Items.Add(section);
  }
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add(L10n.T("Выгрузить таблицу CSV…"),null,delegate{ExportAssignmentSheet();});
  menu.Items.Add(L10n.T("Загрузить таблицу CSV…"),null,delegate{ImportAssignmentSheet();});
  assignmentPresets.Click+=delegate{
   if(!busy)menu.Show(assignmentPresets,new Point(assignmentPresets.Width,assignmentPresets.Height+3),ToolStripDropDownDirection.BelowLeft);
  };
  profileBar.Controls.Add(assignmentPresets,8,0);
 }

 void BuildPresetActions(FlowLayoutPanel footer){
  assignmentPresetActions=new FlowLayoutPanel{Height=156,FlowDirection=FlowDirection.TopDown,WrapContents=false,Margin=Padding.Empty,Visible=false};
  AlignInspectorColumn(assignmentPresetActions);
  assignmentPresetStatus=TextLabel("",300,true);
  assignmentPresetActions.Controls.Add(assignmentPresetStatus);
  applyAssignmentPreset=Btn(L10n.T("Записать раскладку в пад"),async delegate{await ApplyAssignmentPreset();});
  applyAssignmentPreset.Tag="primary";
  assignmentPresetActions.Controls.Add(applyAssignmentPreset);
  assignmentPresetActions.Controls.Add(Btn(L10n.T("Отменить пресет"),delegate{CancelAssignmentPreset();}));
  footer.Controls.Add(assignmentPresetActions);
 }

 void StageAssignmentPreset(AssignmentPreset preset){
  if(busy||drafts==null||editor.Snapshot==null||topology==null)return;
  try{
   var changes=preset.Differences(editor.Snapshot.Map,topology.WireForPhysical);
   StageAssignmentChanges(preset.Name,changes,null);
  }catch(Exception error){Error(error);}
 }

 void StageAssignmentChanges(string name,Dictionary<string,Assignment> changes,Dictionary<string,string> descriptions){
  if(drafts.AssignmentPresetName==null)drafts.BeforeAssignmentPreset=new Dictionary<string,Assignment>(drafts.Assignments);
  drafts.Assignments=changes;
  drafts.AssignmentPresetName=name;
  drafts.PendingSheetDescriptions=descriptions;
  drafts.Save();
  UpdateDraftBadge();
  if(!assignmentListShown)ToggleAssignmentList();
  RefreshAssignmentList();
  LoadSelection();
  UpdateAssignmentPresetStatus();
  status.Text=L10n.T("Черновик «")+L10n.Caption(name)+L10n.T("» · Профиль ")+(drafts.Profile+1);
 }

 void CancelAssignmentPreset(){
  if(busy||drafts==null||drafts.AssignmentPresetName==null)return;
  try{
   drafts.Assignments=drafts.BeforeAssignmentPreset??new Dictionary<string,Assignment>();
   drafts.BeforeAssignmentPreset=null;
   drafts.AssignmentPresetName=null;
   drafts.PendingSheetDescriptions=null;
   drafts.Save();
   UpdateDraftBadge();
   RefreshAssignmentList();
   LoadSelection();
   UpdateAssignmentPresetStatus();
   status.Text=L10n.T("Черновик пресета отменён");
  }catch(Exception error){Error(error);}
 }

 async Task ApplyAssignmentPreset(){
  if(busy||drafts==null||editor.Snapshot==null||topology==null||drafts.AssignmentPresetName==null)return;
  var name=drafts.AssignmentPresetName;
  var changes=drafts.Assignments.ToDictionary(pair=>int.Parse(pair.Key),pair=>pair.Value);
  if(changes.Count==0){
   if(drafts.PendingSheetDescriptions==null)return;
   try{FinishAssignmentChanges(null);status.Text=L10n.T("Описания сохранены на компьютере.");}
   catch(Exception error){Error(error);}
   return;
  }
  string prompt=L10n.T("Раскладка «")+L10n.Caption(name)+L10n.T("» · Профиль ")+(drafts.Profile+1)+"\r\n"
   +L10n.T("Будет изменено назначений: ")+changes.Count+L10n.T(" из 28.\r\nПеред записью Studio сделает резервную копию текущего профиля.");
  if(StudioDialogs.Show(this,prompt,L10n.T("Запись раскладки"),MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
  await Run(async()=>{
   await editor.ApplyKeys(changes);
   FinishAssignmentChanges(name);
  },L10n.T("Записываю раскладку «")+L10n.Caption(name)+L10n.T("»…"),keepPagePainted:true);
 }

 void FinishAssignmentChanges(string applied){
  if(applied!=null&&drafts.PendingSheetDescriptions==null)drafts.AppliedAssignmentPreset=applied;
  if(drafts.PendingSheetDescriptions!=null)foreach(var description in drafts.PendingSheetDescriptions){
   if(description.Value.Length==0)drafts.AssignmentNotes.Remove(description.Key);
   else drafts.AssignmentNotes[description.Key]=description.Value;
  }
  drafts.PendingSheetDescriptions=null;
  drafts.AssignmentPresetName=null;
  drafts.BeforeAssignmentPreset=null;
  drafts.Assignments.Clear();
  drafts.Save();
  RefreshAll();
 }

 void UpdateAssignmentPresetStatus(){
  if(assignmentPresets==null||assignmentPresetActions==null)return;
  assignmentPresets.Enabled=topology!=null&&editor.Snapshot!=null;
  bool staged=drafts!=null&&drafts.AssignmentPresetName!=null;
  assignmentPresetActions.Visible=staged;
  assignmentInspector.RowStyles[1].Height=LogicalToDeviceUnits(staged?202:170);
  if(preview!=null)preview.Visible=!staged;
  if(apply!=null)apply.Visible=!staged;
  if(discardAssignment!=null)discardAssignment.Visible=!staged;
  if(!staged)return;
  bool descriptionsOnly=drafts.Assignments.Count==0&&drafts.PendingSheetDescriptions!=null;
  assignmentPresetStatus.Text=drafts.AssignmentPresetName+"\n"+(descriptionsOnly?L10n.T("Изменения только в описаниях"):L10n.T("Назначений к записи: ")+drafts.Assignments.Count+L10n.T(" из 28"));
  applyAssignmentPreset.Text=descriptionsOnly?L10n.T("Сохранить описания"):L10n.T("Записать раскладку в пад");
  applyAssignmentPreset.Enabled=drafts.Assignments.Count>0||descriptionsOnly;
 }

 bool HasAssignmentDraft(int physical){
  return drafts!=null&&drafts.Assignments.ContainsKey(PhysicalWire(physical).ToString());
 }

 Assignment DisplayedAssignment(int physical){
  int wire=PhysicalWire(physical);
  Assignment staged;
  return drafts!=null&&drafts.Assignments.TryGetValue(wire.ToString(),out staged)?staged:At(wire);
 }

 string AssignmentListAction(int physical){
  return HumanAction(DisplayedAssignment(physical));
 }

 string AssignmentDescription(int physical){
  if(drafts==null)return "";
  var value=DisplayedAssignment(physical);
  string note;
  string key=AssignmentNoteKey(physical,value);
  if(drafts.PendingSheetDescriptions!=null&&drafts.PendingSheetDescriptions.TryGetValue(key,out note))return note;
  if(drafts.AssignmentNotes.TryGetValue(key,out note)&&!string.IsNullOrWhiteSpace(note))return note;
  string presetName=drafts.PendingSheetDescriptions==null?drafts.AssignmentPresetName??drafts.AppliedAssignmentPreset:drafts.AppliedAssignmentPreset;
  var preset=AssignmentPreset.Find(presetName);
  return preset==null?"":L10n.Caption(preset.Description(physical,value))??"";
 }

 static string AssignmentNoteKey(int physical,Assignment value){return physical.ToString()+":"+value.Hex;}

 void UpdateAssignmentDraftRow(){
  if(assignmentList==null||assignmentList.Items.Count!=28||editor.Snapshot==null||drafts==null)return;
  int physical=selected<16?selected:16+(selected-16)*3+part;
  UpdateAssignmentRow(assignmentList.Items[physical],physical);
  UpdateSchemeHint(physical<16?physical:16+(physical-16)/3);
  UpdateAssignmentPresetStatus();
 }
}
}
