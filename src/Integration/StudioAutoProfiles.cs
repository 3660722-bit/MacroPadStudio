using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed partial class StudioForm {
 readonly ForegroundApplication foregroundApplication=new ForegroundApplication();
 readonly AutoProfileFocus autoProfileFocus=new AutoProfileFocus();
 readonly Stopwatch focusClock=Stopwatch.StartNew();
 AutoProfileSettings autoProfiles;
 string autoProfilesSerial;
 bool autoProfilePaused;

 static string AutoProfileFile(string serial){
  return Path.Combine(DeviceIdentity.DirectoryFor(serial,"Preferences"),"AutoProfiles.json");
 }
 AutoProfileSettings DeviceAutoProfiles(){
  string serial=editor.Snapshot.Serial;
  if(autoProfiles==null||!DeviceIdentity.Matches(autoProfilesSerial,serial)){
   autoProfiles=AutoProfileSettings.Load(AutoProfileFile(serial),editor.Snapshot.Profile);
   autoProfilesSerial=serial;
   autoProfilePaused=false;
   autoProfileFocus.Reset();
  }
  return autoProfiles;
 }
 LocalDrafts ProfileLightingFor(int profile){
  var snapshot=editor.Snapshot;
  var saved=LocalDrafts.Load(profile,snapshot.Serial);
  if(saved.ProfileLight!=null)return saved;
  var previousColor=DeviceAutoProfiles().LightFor(profile);
  if(previousColor==null){
   if(profile!=snapshot.Profile)return saved;
   RememberProfileLighting(saved);
  }
  else{
   saved.ProfileLight=SettingsCodec.LightReadback(previousColor);
   saved.LastWave=null;
   saved.ActiveNativePreset=null;
  }
  saved.Save();
  return saved;
 }
 void RememberProfileLighting(LocalDrafts profile){
  var snapshot=editor.Snapshot;
  profile.ProfileLight=snapshot.Light.ToArray();
  profile.ProfileRgb=snapshot.Light[2]==5?snapshot.Rgb.ToArray():null;
 }
 bool NativeProfileLightingMatches(LocalDrafts profile){
  var snapshot=editor.Snapshot;
  var light=profile.ProfileLight;
  if(light==null)return true;
  if(light[2]==5)return snapshot.Light[2]==5&&snapshot.Light[3]==light[3]&&snapshot.Light[6]==light[6]
   &&(profile.ProfileRgb==null||snapshot.Rgb.SequenceEqual(profile.ProfileRgb));
  return snapshot.Light.SequenceEqual(SettingsCodec.LightReadback(SettingsCodec.PrepareLight(light,snapshot.Light)));
 }
 bool ProfileLightingMatches(LocalDrafts profile){
  if(profile.LastWave!=null)return softwareWave!=null&&softwareWave.Running&&softwareWave.Failure==null;
  return softwareWave==null&&NativeProfileLightingMatches(profile);
 }
 async Task RestoreProfileLighting(LocalDrafts profile){
  if(profile.ProfileLight==null){
   if(profile.Profile!=editor.Snapshot.Profile)throw new InvalidOperationException(L10n.T("Переключение профиля не подтверждено"));
   RememberProfileLighting(profile);
   profile.Save();
   return;
  }
  if(NativeProfileLightingMatches(profile))return;
  var colors=new Dictionary<int,byte[]>();
  if(profile.ProfileLight[2]==5&&profile.ProfileRgb!=null){
   for(int i=0;i<28;i++){
    var target=profile.ProfileRgb.Skip(i*3).Take(3).ToArray();
    if(!target.SequenceEqual(editor.Snapshot.Rgb.Skip(i*3).Take(3)))colors.Add(i,target);
   }
  }
  await editor.ApplyLighting(profile.ProfileLight,colors);
 }
 void SetAutoProfilePause(bool paused){
  autoProfilePaused=paused;
  autoProfileFocus.Reset();
  UpdateAutoProfileButton();
  if(!busy&&editor.Snapshot!=null&&!waitingForController)status.Text=DeviceReadyText();
 }
 bool AutoProfileAvailable(){
  return !waitingForController&&editor.Snapshot!=null&&editor.FirmwareVerified;
 }
 void UpdateAutoProfileButton(){
  if(autoProfileButton==null)return;
  bool available=AutoProfileAvailable();
  bool enabled=available&&DeviceAutoProfiles().Enabled;
  bool active=enabled&&!autoProfilePaused;
  autoProfileButton.Enabled=available;
  autoProfileSettingsButton.Enabled=available;
  string style=active?"primary":"secondary";
  if(!Equals(autoProfileButton.Tag,style)){
   autoProfileButton.Tag=style;
   StudioTheme.Restyle(autoProfileButton);
   autoProfileButton.Invalidate();
  }
  string action=L10n.T(active?"Приостановить автовыбор":
   enabled?"Возобновить автовыбор":"Включить автовыбор");
  autoProfileButton.AccessibleDescription=action;
  autoProfileTip.SetToolTip(autoProfileButton,action);
 }
 void ToggleAutoProfile(){
  if(busy||!AutoProfileAvailable())return;
  var settings=DeviceAutoProfiles();
  if(settings.Enabled){SetAutoProfilePause(!autoProfilePaused);return;}
  if(settings.Applications.Count==0&&settings.ProfileColors.Count==0){EditAutoProfiles(enable:true);return;}
  try{
   if(settings.ProfileColors.Count>0)DeviceEditor.Archive(editor.Snapshot.Serial);
   settings.Enabled=true;
   settings.Save(AutoProfileFile(editor.Snapshot.Serial));
  }catch(Exception error){
   settings.Enabled=false;
   Error(error);
   return;
  }
  SetAutoProfilePause(false);
 }
 string DeviceReadyText(){
  if(!editor.FirmwareVerified)return L10n.T("Только чтение · прошивка не проверена для записи");
  if(!DeviceAutoProfiles().Enabled)return L10n.T("✓ Настройки прочитаны и проверены");
  string mode=L10n.T(autoProfilePaused?"Автовыбор на паузе":"✓ Автовыбор включён");
  return mode+" · "+L10n.T("Профиль ")+(editor.Snapshot.Profile+1);
 }
 async Task ApplyForegroundProfile(){
  if(exit||busy||loading||waveClosing||stoppingChroma||websiteCheckingProfile)return;
  if(waitingForController||editor.Snapshot==null||!editor.FirmwareVerified){
   autoProfileFocus.Reset();
   return;
  }
  var settings=DeviceAutoProfiles();
  if(!settings.Enabled||autoProfilePaused)return;
  if(OwnedForms.Any(form=>form.Visible)){autoProfileFocus.Reset();return;}
  int current=editor.Snapshot.Profile;
  if(drafts!=null&&drafts.ProfileLight!=null&&!ProfileLightingMatches(drafts))current=-1;
  int? target=autoProfileFocus.Observe(foregroundApplication.Read(),settings,current,focusClock.ElapsedMilliseconds);
  if(target.HasValue)await SelectProfile(target.Value,automatic:true);
 }
 bool ForegroundStillRequests(int profile){
  if(exit||waitingForController||autoProfilePaused||!DeviceAutoProfiles().Enabled)return false;
  string application=foregroundApplication.Read();
  return application!=null&&autoProfiles.ProfileFor(application)==profile;
 }
 void AddAutoProfileMenu(ContextMenuStrip menu){
  var item=new ToolStripMenuItem(L10n.T("Автопрофиль…"));
  item.Click+=delegate{if(!Visible){Show();Activate();}EditAutoProfiles();};
  menu.Opening+=delegate{
   bool available=!busy&&AutoProfileAvailable();
   item.Enabled=available;
   item.Checked=available&&DeviceAutoProfiles().Enabled;
  };
  menu.Items.Add(item);
 }
 void AddAutoProfilePauseMenu(ContextMenuStrip menu){
  var item=new ToolStripMenuItem();
  item.Click+=delegate{SetAutoProfilePause(!autoProfilePaused);};
  menu.Opening+=delegate{
   item.Visible=editor.Snapshot!=null&&DeviceAutoProfiles().Enabled;
   item.Enabled=!busy&&!waitingForController;
   item.Text=L10n.T(autoProfilePaused?"Возобновить автовыбор":"Приостановить автовыбор");
  };
  menu.Items.Add(item);
 }

 void EditAutoProfiles(bool enable=false){
  if(busy||!AutoProfileAvailable())return;
  string serial=editor.Snapshot.Serial;
  var saved=DeviceAutoProfiles();
  var draft=new AutoProfileSettings{
   Enabled=enable||saved.Enabled,DefaultProfile=saved.DefaultProfile,
   Applications=new Dictionary<string,int>(saved.Applications,StringComparer.OrdinalIgnoreCase),
   ProfileColors=new Dictionary<string,int>(saved.ProfileColors,StringComparer.Ordinal)
  };
  using(var dialog=new Form{
   Text=L10n.T("Автопрофиль"),ClientSize=new Size(680,470),FormBorderStyle=FormBorderStyle.FixedDialog,
   AutoScaleDimensions=new SizeF(96,96),AutoScaleMode=AutoScaleMode.Dpi,StartPosition=FormStartPosition.CenterParent,
   Font=Font,Icon=Icon,ShowInTaskbar=false,MaximizeBox=false,MinimizeBox=false
  }){
   var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(18),ColumnCount=1,RowCount=7,Tag="neon-header"};
   root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   foreach(int height in new[]{36,48,0,52,52,38,50})
    root.RowStyles.Add(new RowStyle(height==0?SizeType.Percent:SizeType.Absolute,height==0?100:height));
   dialog.Controls.Add(root);
   var enabled=new CheckBox{Text=L10n.T("Переключать профиль по активному приложению"),Checked=draft.Enabled,AutoSize=true,Anchor=AnchorStyles.Left};
   root.Controls.Add(enabled,0,0);
   var defaults=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};
   defaults.RowStyles.Add(new RowStyle(SizeType.Percent,100));
   defaults.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   defaults.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,180));
   var defaultProfile=ProfilePicker(L10n.T("Для остальных приложений"),draft.DefaultProfile);
   defaults.Controls.Add(new Label{Text=defaultProfile.AccessibleName,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Margin=Padding.Empty},0,0);
   defaults.Controls.Add(defaultProfile,1,0);
   root.Controls.Add(defaults,0,1);

   var rules=new DataGridView{
    Dock=DockStyle.Fill,Margin=new Padding(0,4,0,4),AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,
    ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,
    MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect
   };
   rules.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=L10n.T("Приложение"),FillWeight=65,SortMode=DataGridViewColumnSortMode.NotSortable});
   rules.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=L10n.T("Профиль"),FillWeight=35,SortMode=DataGridViewColumnSortMode.NotSortable});
   root.Controls.Add(rules,0,2);
   var selectedProfile=ProfilePicker(L10n.T("Профиль выбранного приложения"),0);
   var remove=Btn(L10n.T("Удалить привязку"),delegate{
    if(rules.CurrentRow==null)return;
    var row=rules.CurrentRow;
    draft.Applications.Remove((string)row.Tag);
    rules.Rows.Remove(row);
   });
   bool changingRule=false;
   Action syncSelection=delegate{
    changingRule=true;
    var row=rules.CurrentRow;
    int value;
    bool available=row!=null&&row.Tag is string&&draft.Applications.TryGetValue((string)row.Tag,out value);
    remove.Enabled=selectedProfile.Enabled=available;
    selectedProfile.SelectedIndex=available?draft.Applications[(string)row.Tag]:-1;
    changingRule=false;
   };
   rules.SelectionChanged+=delegate{syncSelection();};
   selectedProfile.SelectedIndexChanged+=delegate{
    if(changingRule||rules.CurrentRow==null||selectedProfile.SelectedIndex<0)return;
    var row=rules.CurrentRow;
    draft.Applications[(string)row.Tag]=selectedProfile.SelectedIndex;
    row.Cells[1].Value=selectedProfile.SelectedItem;
   };
   Action<string,int> addRow=(name,index)=>{
    var row=rules.Rows.Cast<DataGridViewRow>().FirstOrDefault(r=>string.Equals((string)r.Tag,name,StringComparison.OrdinalIgnoreCase));
    if(row==null){
     draft.Applications[name]=index;
     row=rules.Rows[rules.Rows.Add(name,defaultProfile.Items[index])];
     row.Tag=name;
    }
    rules.CurrentCell=row.Cells[0];
    syncSelection();
   };
   foreach(var rule in saved.Applications.OrderBy(p=>p.Key,StringComparer.OrdinalIgnoreCase))addRow(rule.Key,rule.Value);
   syncSelection();

   var runningApps=Combo();
   runningApps.AccessibleName=L10n.T("Запущенное приложение");
   runningApps.Dock=DockStyle.Top;
   runningApps.Margin=new Padding(0,10,8,0);
   runningApps.Items.Add(L10n.T("Выбрать запущенное приложение…"));
   runningApps.Items.AddRange(RunningApplicationNames().Cast<object>().ToArray());
   runningApps.SelectedIndex=0;
   var add=Btn(L10n.T("Добавить"),delegate{
    if(runningApps.SelectedIndex>0)addRow((string)runningApps.SelectedItem,defaultProfile.SelectedIndex);
   });
   add.Enabled=false;
   runningApps.SelectedIndexChanged+=delegate{add.Enabled=runningApps.SelectedIndex>0;};
   var browse=Btn(L10n.T("Выбрать файл .exe…"),delegate{
    using(var picker=new OpenFileDialog{Filter=L10n.T("Приложения Windows")+" (*.exe)|*.exe",CheckFileExists=true}){
     if(picker.ShowDialog(dialog)==DialogResult.OK)addRow(Path.GetFileName(picker.FileName),defaultProfile.SelectedIndex);
    }
   });
   var additions=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=1,Margin=Padding.Empty};
   additions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   additions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
   additions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
   additions.Controls.Add(runningApps,0,0);
   additions.Controls.Add(add,1,0);
   additions.Controls.Add(browse,2,0);
   root.Controls.Add(additions,0,3);

   var edit=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Margin=Padding.Empty};
   edit.Controls.Add(new Label{Text=selectedProfile.AccessibleName,AutoSize=true,Margin=new Padding(0,13,12,0)});
   edit.Controls.Add(selectedProfile);
   edit.Controls.Add(remove);
   root.Controls.Add(edit,0,4);
   var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,FlowDirection=FlowDirection.RightToLeft,Margin=Padding.Empty};
   var save=Btn(L10n.T("Сохранить"),delegate{});
   var cancel=Btn(L10n.T("Отмена"),delegate{});
   save.Tag="primary";
   save.DialogResult=DialogResult.OK;
   cancel.DialogResult=DialogResult.Cancel;
   actions.Controls.AddRange(new Control[]{save,cancel});
   root.Controls.Add(new Label{Text=L10n.T("Подсветка берётся из выбранного профиля."),
    Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Margin=Padding.Empty},0,5);
   root.Controls.Add(actions,0,6);
   dialog.AcceptButton=save;
   dialog.CancelButton=cancel;
   StudioTheme.Apply(dialog);
   rules.ColumnHeadersDefaultCellStyle.SelectionBackColor=rules.ColumnHeadersDefaultCellStyle.BackColor;
   rules.ColumnHeadersDefaultCellStyle.SelectionForeColor=rules.ColumnHeadersDefaultCellStyle.ForeColor;
   if(dialog.ShowDialog(this)!=DialogResult.OK)return;
   draft.Enabled=enabled.Checked;
   draft.DefaultProfile=defaultProfile.SelectedIndex;
   try{
    draft.Save(AutoProfileFile(serial));
    autoProfiles=draft;
    autoProfilesSerial=serial;
    SetAutoProfilePause(false);
   }catch(Exception error){Error(error);}
  }
 }

 ComboBox ProfilePicker(string label,int index){
  var combo=Combo();
  combo.AccessibleName=label;
  combo.Width=160;
  combo.Margin=new Padding(0,10,12,0);
  for(int i=1;i<=6;i++)combo.Items.Add(L10n.T("Профиль ")+i);
  combo.SelectedIndex=index;
  return combo;
 }
 static string[] RunningApplicationNames(){
  var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  int currentId;
  using(var current=Process.GetCurrentProcess())currentId=current.Id;
  foreach(var application in Process.GetProcesses())using(application)try{
   if(application.Id!=currentId&&application.MainWindowHandle!=IntPtr.Zero)
    names.Add(application.ProcessName+".exe");
  }catch(InvalidOperationException){}
  catch(System.ComponentModel.Win32Exception){}
  return names.OrderBy(name=>name,StringComparer.OrdinalIgnoreCase).ToArray();
 }
}
}
