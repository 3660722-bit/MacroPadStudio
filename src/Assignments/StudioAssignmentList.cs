using System;
using System.Drawing;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed partial class StudioForm {
 Panel assignmentTable;
 TextBox processField;
 Label processHint;
 Button saveProcess;
 ListView assignmentList;
 Button assignmentViewButton;
 bool assignmentListShown,selectingListRow;
 readonly StudioToolTip assignmentTips=new StudioToolTip();
 readonly string[] RegulatorNames={L10n.T("Верхний левый регулятор"),L10n.T("Верхний правый регулятор"),L10n.T("Верхний диск"),L10n.T("Нижний диск")};
 readonly string[] RegulatorGestures={L10n.T("Нажатие"),L10n.T("Против часовой"),L10n.T("По часовой")};
 int SelectedPhysical {get{return selected<16?selected:16+(selected-16)*3+part;}}

 void BuildAssignmentList(Panel surface){
  assignmentList=new ListView{
   View=View.Details,Dock=DockStyle.Fill,OwnerDraw=true,BackColor=StudioNeon.Surface,
   FullRowSelect=true,MultiSelect=false,HideSelection=false,ShowItemToolTips=true,BorderStyle=BorderStyle.None,
   HeaderStyle=ColumnHeaderStyle.Nonclickable,AccessibleName=L10n.T("Назначения кнопок и регуляторов")
  };
  assignmentList.Columns.Add(L10n.T("Элемент"),215);
  assignmentList.Columns.Add(L10n.T("Назначение"),180);
  assignmentList.Columns.Add(L10n.T("Описание"),280);
  assignmentList.SizeChanged+=delegate{
   int available=Math.Max(320,assignmentList.ClientSize.Width);
   assignmentList.Columns[0].Width=available*34/100;
   assignmentList.Columns[1].Width=available*24/100;
   assignmentList.Columns[2].Width=available-assignmentList.Columns[0].Width-assignmentList.Columns[1].Width;
  };
  assignmentList.DrawColumnHeader+=delegate(object sender,DrawListViewColumnHeaderEventArgs e){
   using(var fill=new SolidBrush(StudioNeon.Field))e.Graphics.FillRectangle(fill,e.Bounds);
   DrawAssignmentText(e.Graphics,e.Header.Text,e.Bounds,StudioNeon.SoftAccent);
  };
  assignmentList.DrawSubItem+=delegate(object sender,DrawListViewSubItemEventArgs e){
   var fill=e.Item.Selected?Color.FromArgb(38,60,34):StudioNeon.Surface;
   using(var brush=new SolidBrush(fill))e.Graphics.FillRectangle(brush,e.Bounds);
   using(var line=new Pen(StudioNeon.Outline))e.Graphics.DrawLine(line,e.Bounds.Left,e.Bounds.Bottom-1,e.Bounds.Right,e.Bounds.Bottom-1);
   var ink=e.ColumnIndex==1&&e.Item.Tag is int&&HasAssignmentDraft((int)e.Item.Tag)?StudioTheme.Draft:StudioTheme.Text;
   DrawAssignmentText(e.Graphics,e.SubItem.Text,e.Bounds,ink);
  };
  assignmentList.ItemSelectionChanged+=delegate(object sender,ListViewItemSelectionChangedEventArgs e){
   if(!e.IsSelected||selectingListRow||!assignmentListShown)return;
   int wire=(int)e.Item.Tag;
   SelectAssignmentElement(wire<16?wire:16+(wire-16)/3,wire<16?0:(wire-16)%3);
  };
  assignmentList.MouseDoubleClick+=delegate(object sender,MouseEventArgs e){
   var hit=assignmentList.HitTest(e.Location);
   if(e.Button==MouseButtons.Left&&hit.Item!=null&&hit.SubItem==hit.Item.SubItems[2])EditAssignmentDescription((int)hit.Item.Tag);
  };
  assignmentList.KeyDown+=delegate(object sender,KeyEventArgs e){
   if(e.KeyCode!=Keys.F2||assignmentList.SelectedItems.Count!=1)return;
   e.SuppressKeyPress=true;
   EditAssignmentDescription((int)assignmentList.SelectedItems[0].Tag);
  };
  var editMenu=new ContextMenuStrip{Renderer=new StudioMenuRenderer(),ShowImageMargin=false};
  editMenu.Items.Add(L10n.T("Изменить описание…"),null,delegate{EditAssignmentDescription(SelectedPhysical);});
  assignmentList.ContextMenuStrip=editMenu;
  Disposed+=delegate{editMenu.Dispose();};
  assignmentTable=new Panel{Dock=DockStyle.Fill,Visible=false};
  var binding=new TableLayoutPanel{Dock=DockStyle.Top,Height=68,ColumnCount=3,RowCount=2,Margin=Padding.Empty};
  binding.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
  binding.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  binding.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
  binding.RowStyles.Add(new RowStyle(SizeType.Percent,60));
  binding.RowStyles.Add(new RowStyle(SizeType.Percent,40));
  var label=new Label{Text=L10n.T("Процесс"),Anchor=AnchorStyles.Left,AutoSize=true,Margin=new Padding(0,0,10,0)};
  processField=new TextBox{AccessibleName=L10n.T("Процесс приложения"),Anchor=AnchorStyles.Left|AnchorStyles.Right,MaxLength=255};
  saveProcess=Btn(L10n.T("Сохранить"),delegate{SaveProcessBinding();});
  saveProcess.Anchor=AnchorStyles.Right;
  processHint=new Label{Dock=DockStyle.Fill,AutoEllipsis=true,ForeColor=StudioTheme.Secondary,Margin=Padding.Empty};
  binding.Controls.Add(label,0,0);binding.Controls.Add(processField,1,0);binding.Controls.Add(saveProcess,2,0);
  binding.Controls.Add(processHint,0,1);binding.SetColumnSpan(processHint,3);
  processField.TextChanged+=delegate{saveProcess.Enabled=drafts!=null&&processField.Enabled&&processField.Text!=drafts.ProcessBinding(true);};
  processField.KeyDown+=delegate(object sender,KeyEventArgs e){
   if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;SaveProcessBinding();}
   if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;RefreshProcessBinding();}
  };
  assignmentTable.Controls.Add(assignmentList);
  assignmentTable.Controls.Add(binding);
  surface.Controls.Add(assignmentTable);
  foreach(var element in device.Elements)assignmentTips.Track(element);
  Disposed+=delegate{assignmentTips.Dispose();};
 }

 void DrawAssignmentText(Graphics g,string text,Rectangle bounds,Color color){
  bounds.Inflate(-8,0);
  TextRenderer.DrawText(g,text,Font,bounds,color,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
 }

 void ToggleAssignmentList(){
  assignmentListShown=!assignmentListShown;
  assignmentTable.Visible=assignmentListShown;
  device.Visible=!assignmentListShown;
  assignmentViewButton.Text=assignmentListShown?L10n.T("Схема пада"):L10n.T("Список");
  assignmentViewButton.AccessibleName=assignmentListShown?L10n.T("Показать схему пада"):L10n.T("Показать все назначения");
  if(assignmentListShown){
   assignmentTable.BringToFront();
   RefreshProcessBinding();
   UpdateAssignmentListSelection();
   assignmentList.Focus();
  }else{
   UpdateAssignmentListSelection();
   RenderLighting();
  }
 }

 bool SaveProcessBinding(){
  if(busy||drafts==null||drafts.Profile==0)return false;
  try{
   string value=AutoProfileSettings.NormalizeProcess(processField.Text);
   if(drafts.AssignmentPresetName!=null)drafts.PendingLayoutExecutable=value;
   else drafts.LayoutExecutable=value;
   drafts.Save();
   if(drafts.AssignmentPresetName==null){
    DeviceAutoProfiles().Bind(drafts.Profile,value);
    autoProfileFocus.Reset();
   }
   RefreshProcessBinding();
   return true;
  }catch(Exception error){Error(error);return false;}
 }
 void RefreshProcessBinding(){
  if(processField==null||drafts==null)return;
  bool baseProfile=drafts.Profile==0;
  string value=drafts.ProcessBinding(true);
  processField.Enabled=!baseProfile;
  processField.Text=baseProfile?L10n.T("Все остальные окна"):value;
  saveProcess.Enabled=false;
  if(baseProfile)processHint.Text=L10n.T("Профиль 1 задаёт общую подсветку и работает во всех остальных окнах.");
  else if(drafts.AssignmentPresetName!=null)processHint.Text=L10n.T("Черновик. Auto начнёт использовать этот процесс после записи раскладки.");
  else{
   int first=DeviceAutoProfiles().ProfileFor(value);
   processHint.Text=first>0&&first<drafts.Profile?L10n.T("Этот процесс уже использует профиль ")+(first+1):
    L10n.T("Auto выбирает этот профиль при наведении на окно приложения.");
  }
 }

 void RefreshAssignmentList(){
  if(assignmentList==null||editor.Snapshot==null)return;
  RefreshProcessBinding();
  selectingListRow=true;
  assignmentList.BeginUpdate();
  try{
   assignmentList.Items.Clear();
   for(int i=0;i<16;i++){
    string element=L10n.T("Ряд ")+(i/4+1)+L10n.T(" · клавиша ")+(i%4+1);
    AddAssignmentRow(i,element);
    UpdateSchemeHint(i);
   }
   for(int d=0;d<4;d++){
    for(int g=0;g<3;g++)AddAssignmentRow(16+d*3+g,RegulatorNames[d]+" · "+RegulatorGestures[g]);
    UpdateSchemeHint(16+d);
   }
  }finally{
   assignmentList.EndUpdate();
   selectingListRow=false;
  }
  UpdateAssignmentListSelection();
 }

 void AddAssignmentRow(int physical,string element){
  var item=new ListViewItem(new[]{element,"",""}){Tag=physical};
  UpdateAssignmentRow(item,physical);
  assignmentList.Items.Add(item);
 }

 void UpdateAssignmentRow(ListViewItem item,int physical){
  item.SubItems[1].Text=AssignmentListAction(physical);
  string description=AssignmentDescription(physical);
  item.SubItems[2].Text=description.Length==0?"—":description;
  item.ToolTipText=item.Text+"\r\n"+AssignmentHint(physical)+L10n.T("\r\nДвойной щелчок по описанию или F2 — изменить");
 }

 string AssignmentHint(int physical){
  string description=AssignmentDescription(physical);
  string action=AssignmentListAction(physical)+(HasAssignmentDraft(physical)?L10n.T(" · черновик"):"");
  return description.Length==0?action:description+" · "+action;
 }

 void UpdateSchemeHint(int element){
  string tip;
  if(element<16)tip=AssignmentHint(element);
  else{
   int dial=element-16;
   tip=RegulatorNames[dial];
   for(int gesture=0;gesture<3;gesture++)
    tip+="\r\n"+RegulatorGestures[gesture]+" — "+AssignmentHint(16+dial*3+gesture);
  }
  assignmentTips.SetToolTip(device.Elements[element],tip);
  device.Elements[element].AccessibleDescription=tip;
 }

 void EditAssignmentDescription(int physical){
  if(busy||drafts==null||editor.Snapshot==null||physical<0||physical>=assignmentList.Items.Count)return;
  string key=AssignmentNoteKey(physical,DisplayedAssignment(physical));
  string current;
  var notes=drafts.PendingSheetDescriptions??drafts.AssignmentNotes;
  notes.TryGetValue(key,out current);
  string description=StudioDialogs.EditDescription(this,assignmentList.Items[physical].Text,current,AssignmentDescription(physical));
  if(description==null)return;
  if(description.Length==0&&drafts.PendingSheetDescriptions==null)notes.Remove(key);
  else notes[key]=description;
  try{drafts.Save();RefreshAssignmentList();}catch(Exception error){Error(error);}
 }

 void UpdateAssignmentListSelection(){
  if(assignmentList==null||!assignmentListShown||assignmentList.Items.Count!=28)return;
  int physical=selected<16?selected:16+(selected-16)*3+part;
  selectingListRow=true;
  try{
   var item=assignmentList.Items[physical];
   if(!item.Selected)item.Selected=true;
   item.Focused=true;
   item.EnsureVisible();
  }finally{selectingListRow=false;}
 }

 void SelectAssignmentElement(int index,int gesture){
  if(editor.Snapshot==null||busy)return;
  selected=index;
  part=selected<16?0:gesture;
  loading=true;
  press.Checked=part==0;
  ccw.Checked=part==1;
  cw.Checked=part==2;
  loading=false;
  LoadSelection();
  if(assignMacroPending<0)return;
  int macro=assignMacroPending;
  assignMacroPending=-1;
  category.SelectedIndex=5;
  SelectChoice(96,(byte)macro,1,0);
  macroMode.SelectedIndex=0;
  repeat.Value=1;
  Preview();
 }
}
}
