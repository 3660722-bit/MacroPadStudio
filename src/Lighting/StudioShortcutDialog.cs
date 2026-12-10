using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed partial class StudioForm {
 sealed class CaptureDialog:Form {
  internal bool Listening;
  internal Action<int,int> Captured;
  protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
   if(!Listening)return base.ProcessCmdKey(ref msg,keyData);
   Keys key=keyData&Keys.KeyCode;
   if(key==Keys.ControlKey||key==Keys.ShiftKey||key==Keys.Menu)return true;
   int mods=((keyData&Keys.Control)!=0?2:0)|((keyData&Keys.Alt)!=0?1:0)|((keyData&Keys.Shift)!=0?4:0);
   Captured((int)key,mods);
   return true;
  }
 }
 CaptureDialog shortcutDialog;
 sealed class SceneShortcutRow {
  internal int Physical=-1;
  internal KeyboardSceneBinding Keyboard;
  internal string Preset,Label;
  public override string ToString(){return Label+"   →   "+L10n.Caption(Preset);}
 }
 string PhysicalShortcutLabel(int physical){
  return physical<16?L10n.T("Ряд ")+(physical/4+1)+L10n.T(" · клавиша ")+(physical%4+1):
   RegulatorNames[(physical-16)/3]+" · "+RegulatorGestures[(physical-16)%3];
 }
 void OpenLightingShortcuts(){
  if(busy||shortcutDialog!=null)return;
  BindKeyboardScenes();
  bool padAvailable=editor.Snapshot!=null&&!waitingForController&&topology!=null;
  using(var dialog=new CaptureDialog{Text=L10n.T("Горячие клавиши схем"),Icon=Icon,Font=Font,AutoScaleMode=AutoScaleMode.Dpi,
    AutoScaleDimensions=new SizeF(96,96),StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(620,500),
    MinimizeBox=false,MaximizeBox=false,ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
   var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=8,Padding=new Padding(18),Tag="neon-header"};
   root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   foreach(int height in new[]{40,42,45,48,48,29,0,44})root.RowStyles.Add(new RowStyle(height==0?SizeType.Percent:SizeType.Absolute,height==0?100:height));
   dialog.Controls.Add(root);
   var source=Combo();source.Items.Add(L10n.T("Клавиатура ПК"));
   if(padAvailable)source.Items.Add(L10n.T("Макропад")+" · "+L10n.T("Профиль ")+(drafts.Profile+1));
   var scheme=Combo();foreach(var choice in sharedScenePicker.Items.Cast<SharedChoice>().Where(c=>c.Preset!=null))scheme.Items.Add(choice);
   scheme.SelectedItem=sharedScenePicker.SelectedItem;
   if(scheme.SelectedIndex<0&&scheme.Items.Count>0)scheme.SelectedIndex=0;
   var padKey=Combo();
   if(padAvailable)for(int i=0;i<28;i++)padKey.Items.Add(PhysicalShortcutLabel(i));
   if(padKey.Items.Count>0)padKey.SelectedIndex=0;
   var record=Btn(L10n.T("Нажмите для записи сочетания"),delegate{});
   Action<string,Control,int> field=(name,control,row)=>{
    var label=new Label{AutoSize=true,Anchor=AnchorStyles.Left,Text=L10n.T(name),Margin=new Padding(0,0,14,0)};
    root.Controls.Add(label,0,row);
    control.Dock=DockStyle.Fill;control.Margin=new Padding(0,2,0,6);control.AccessibleName=label.Text;
    root.Controls.Add(control,1,row);
   };
   field("Устройство",source,0);field("Схема подсветки",scheme,1);field("Клавиша",record,2);
   padKey.Dock=DockStyle.Fill;padKey.Margin=record.Margin;padKey.AccessibleName=L10n.T("Элемент пада");
   // Both alternatives share a host so TableLayoutPanel never advances the hidden one into the next row.
   root.Controls.Remove(record);
   var keyHost=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0,2,0,6)};
   keyHost.Controls.Add(record);keyHost.Controls.Add(padKey);root.Controls.Add(keyHost,1,2);
   var hint=new Label{Dock=DockStyle.Fill,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,ForeColor=StudioTheme.Secondary};
   root.Controls.Add(hint,0,3);root.SetColumnSpan(hint,2);
   var save=Btn(L10n.T("Назначить"),delegate{});save.Tag="primary";save.Anchor=AnchorStyles.Left;
   root.Controls.Add(save,0,4);root.SetColumnSpan(save,2);
   var title=TextLabel(L10n.T("Назначенные сочетания"),560,true);root.Controls.Add(title,0,5);root.SetColumnSpan(title,2);
   var rows=new ListBox{Dock=DockStyle.Fill,HorizontalScrollbar=true,IntegralHeight=false,AccessibleName=title.Text,
    BackColor=StudioNeon.Surface,ForeColor=StudioTheme.Text,BorderStyle=BorderStyle.FixedSingle};
   root.Controls.Add(rows,0,6);root.SetColumnSpan(rows,2);
   var remove=Btn(L10n.T("Снять назначение"),delegate{});remove.Anchor=AnchorStyles.Left;
   root.Controls.Add(remove,0,7);root.SetColumnSpan(remove,2);

   KeyboardSceneBinding chord=null;
   bool saving=false;
   Action refreshEditor=delegate{
    bool pad=source.SelectedIndex==1;
    record.Visible=!pad;padKey.Visible=pad;
    if(pad&&padKey.SelectedIndex>=0&&drafts!=null&&editor.Snapshot!=null){
     int wire=PhysicalWire(padKey.SelectedIndex);
     var rule=PadSceneAt(wire);
     hint.Text=rule==null?L10n.T("Будет заменено назначение: ")+HumanAction(At(wire))+L10n.T(". При снятии оно восстановится."):
      L10n.T("Сейчас: ")+L10n.Caption(rule.Preset);
    }else hint.Text=L10n.T("Работает в других приложениях, пока Studio открыта или свёрнута в трей.");
    record.Text=dialog.Listening?L10n.T("Нажмите сочетание…"):chord==null?L10n.T("Нажмите для записи сочетания"):chord.Caption();
    save.Enabled=!saving&&scheme.SelectedIndex>=0&&(pad?padAvailable:chord!=null)&&!dialog.Listening;
    remove.Enabled=!saving&&rows.SelectedItem!=null;
   };
   Action refreshList=delegate{
    rows.BeginUpdate();rows.Items.Clear();
    foreach(var key in keyboardScenes.Values.OrderBy(k=>k.Code))
     rows.Items.Add(new SceneShortcutRow{Keyboard=key,Preset=key.Preset,Label=L10n.T("Клавиатура ПК")+" · "+key.Caption()+
      (registeredScenes.Contains(key.Code)?"":L10n.T(" (занято)"))});
    if(padAvailable&&drafts!=null&&editor.Snapshot!=null)for(int i=0;i<28;i++){
     PadSceneBinding item;
     if(drafts.SceneKeys.TryGetValue(PhysicalWire(i).ToString(),out item)&&item!=null)
      rows.Items.Add(new SceneShortcutRow{Physical=i,Preset=item.Preset,Label=L10n.T("Макропад")+" · "+PhysicalShortcutLabel(i)+
       (PadSceneAt(PhysicalWire(i))==null?L10n.T(" (неактивно)"):"")});
    }
    rows.EndUpdate();refreshEditor();
   };
   dialog.Captured=(key,mods)=>{
    if(key==(int)Keys.Escape&&mods==0){dialog.Listening=false;refreshEditor();return;}
    if(!KeyboardSceneBinding.Allowed(key,mods)){
     hint.Text=L10n.T("Используйте Ctrl или Alt с клавишей либо F1–F11 без модификаторов.");return;
    }
    chord=new KeyboardSceneBinding{Key=key,Modifiers=mods};dialog.Listening=false;refreshEditor();
   };
   record.Click+=delegate{dialog.Listening=true;refreshEditor();record.Focus();};
   source.SelectedIndexChanged+=delegate{dialog.Listening=false;refreshEditor();};
   scheme.SelectedIndexChanged+=delegate{refreshEditor();};
   padKey.SelectedIndexChanged+=delegate{refreshEditor();};
   rows.SelectedIndexChanged+=delegate{
    var row=rows.SelectedItem as SceneShortcutRow;
    if(row!=null){
     dialog.Listening=false;source.SelectedIndex=row.Physical<0?0:1;
     if(row.Physical>=0)padKey.SelectedIndex=row.Physical;else chord=row.Keyboard;
     scheme.SelectedItem=scheme.Items.Cast<SharedChoice>().FirstOrDefault(c=>c.Preset.Name==row.Preset);
    }
    refreshEditor();
   };
   Func<bool,Task> apply=async deleting=>{
    if(saving)return;
    var row=rows.SelectedItem as SceneShortcutRow;
    var choice=scheme.SelectedItem as SharedChoice;
    if(deleting?row==null:choice==null)return;
    saving=true;root.Enabled=false;dialog.Listening=false;
    try{
     bool pad=deleting?row.Physical>=0:source.SelectedIndex==1;
     if(pad)await SavePadScene(deleting?row.Physical:padKey.SelectedIndex,choice==null?null:choice.Preset,deleting);
     else{
      var trigger=deleting?row.Keyboard:chord;
      SaveKeyboardScene(new KeyboardSceneBinding{Key=trigger.Key,Modifiers=trigger.Modifiers,Preset=deleting?row.Preset:choice.Preset.Name},deleting);
     }
     refreshList();
     hint.Text=deleting?L10n.T("Назначение снято."):L10n.T("Назначено: ")+L10n.Caption(choice.Preset.Name);
    }catch(Exception error){hint.Text=L10n.Caption(error.Message);}
    finally{saving=false;root.Enabled=true;save.Enabled=scheme.SelectedIndex>=0&&(source.SelectedIndex==1||chord!=null);remove.Enabled=rows.SelectedIndex>=0;}
   };
   save.Click+=async delegate{await apply(false);};remove.Click+=async delegate{await apply(true);};
   dialog.FormClosing+=delegate(object sender,FormClosingEventArgs e){if(saving)e.Cancel=true;};
   source.SelectedIndex=0;refreshList();StudioTheme.Apply(dialog);
   shortcutDialog=dialog;
   try{dialog.ShowDialog(this);}finally{shortcutDialog=null;}
  }
 }
}
}
