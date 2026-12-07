using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Microsoft.Win32;
namespace MacroPadStudio {
sealed partial class StudioForm {
 readonly List<StudioButton> profileButtons=new List<StudioButton>();
 readonly StudioToolTip autoProfileTip=new StudioToolTip();
 StudioButton autoProfileButton;
 Button autoProfileSettingsButton;
 ToolStripMenuItem backupStatus;
 string ArchiveSummary(){try{string path=DeviceEditor.Archive(editor.Snapshot.Serial);DateTime date;string stamp=Path.GetFileName(path);if(!DateTime.TryParseExact(stamp,"yyyyMMdd-HHmmss-fff",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out date))date=Directory.GetCreationTime(path);return L10n.T("6 профилей защищены · копия от ")+date.ToString("dd.MM.yyyy HH:mm");}catch{return L10n.T("Резервная копия недоступна");}}
 Panel InfoCard(string title,string text,int height){var panel=new StudioNeonCard{Height=height,Width=800,Padding=new Padding(16),Margin=new Padding(0,0,0,16)};var heading=new Label{Text=title,Dock=DockStyle.Top,Height=32,Tag="neon-heading",Font=new Font("Segoe UI",12,FontStyle.Bold)};var body=new Label{Text=text,Dock=DockStyle.Fill,Font=new Font("Segoe UI",10)};panel.Controls.Add(body);panel.Controls.Add(heading);return panel;}
 void BuildProfileBar(TableLayoutPanel workspace){
  const int autoColumn=7,listColumn=8,presetsColumn=9;
  var bar=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=11,RowCount=1,Margin=new Padding(0,0,0,8)};
  bar.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,96));
  for(int i=0;i<6;i++)bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,43));
  bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,175));
  bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,101));
  bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,270));
  bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  var title=new Label{Text=L10n.T("Профили"),Tag="neon-heading",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,Font=new Font("Segoe UI",11,FontStyle.Bold),Margin=new Padding(0,15,0,0)};
  bar.Controls.Add(title,0,0);
  for(int i=0;i<6;i++){
   int index=i;
   var button=(StudioButton)Btn((i+1).ToString(),async delegate{await SelectProfile(index);});
   button.AccessibleName=L10n.T("Профиль ")+(i+1);
   button.AutoSize=false;
   button.Dock=DockStyle.Fill;
   button.Margin=new Padding(0,15,6,0);
   profileButtons.Add(button);
   bar.Controls.Add(button,i+1,0);
  }
  var autoGroup=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,
   Padding=new Padding(4),Margin=new Padding(0,15,6,0)};
  autoGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,58));
  autoGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  autoGroup.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  autoGroup.Paint+=delegate(object sender,PaintEventArgs e){
   if(autoGroup.Width<12||autoGroup.Height<12)return;
   e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   Drawing.Border(e.Graphics,new RectangleF(.5f,.5f,autoGroup.Width-1,autoGroup.Height-1),8,StudioNeon.Outline,1);
  };
  bar.Controls.Add(autoGroup,autoColumn,0);
  autoProfileButton=(StudioButton)Btn("Auto",delegate{ToggleAutoProfile();});
  autoProfileButton.AutoSize=false;
  autoProfileButton.Dock=DockStyle.Fill;
  autoProfileButton.Margin=new Padding(0,0,4,0);
  autoProfileTip.Track(autoProfileButton);
  autoProfileButton.Disposed+=delegate{autoProfileTip.Dispose();};
  autoGroup.Controls.Add(autoProfileButton,0,0);
  autoProfileSettingsButton=Btn(L10n.T("Настроить"),delegate{EditAutoProfiles();});
  autoProfileSettingsButton.AccessibleName=L10n.T("Настроить автовыбор");
  autoProfileSettingsButton.AutoSize=false;
  autoProfileSettingsButton.Dock=DockStyle.Fill;
  autoProfileSettingsButton.Margin=Padding.Empty;
  autoGroup.Controls.Add(autoProfileSettingsButton,1,0);
  UpdateAutoProfileButton();
  assignmentViewButton=Btn(L10n.T("Список"),delegate{ToggleAssignmentList();});
  assignmentViewButton.AccessibleName=L10n.T("Показать все назначения");
  assignmentViewButton.AutoSize=false;
  assignmentViewButton.Dock=DockStyle.Fill;
  assignmentViewButton.Margin=new Padding(8,15,0,0);
  bar.Controls.Add(assignmentViewButton,listColumn,0);
  bar.Controls.Add(BuildPresetMenu(),presetsColumn,0);
  var backup=Btn(L10n.T("Импорт / Экспорт  ▾"),delegate{});
  backup.AutoSize=false;
  backup.Anchor=AnchorStyles.Left;
  backup.Size=new Size(172,38);
  backup.Margin=Padding.Empty;
  var menu=new ContextMenuStrip{Renderer=new StudioMenuRenderer(),ShowImageMargin=false,Font=Font};
  backupStatus=new ToolStripMenuItem(ArchiveSummary()){Enabled=false};
  menu.Items.Add(backupStatus);
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add(L10n.T("Создать резервную копию"),null,async delegate{
   await Run(async()=>{if(editor.Snapshot==null||!editor.FirmwareVerified)throw new IOException(L10n.T("Для этой прошивки доступно только чтение."));await Backups.CreateAll(t=>status.Text=t,editor.Snapshot.Serial);await editor.Load();RefreshAll();},L10n.T("Читаю шесть профилей для копии…"));
  });
  menu.Items.Add(L10n.T("Открыть папку копий"),null,delegate{if(editor.Snapshot!=null){var folder=Backups.RootFor(editor.Snapshot.Serial);Directory.CreateDirectory(folder);System.Diagnostics.Process.Start("explorer.exe",folder);}});
  menu.Items.Add(L10n.T("Восстановить выбранный профиль…"),null,async delegate{
   if(editor.Snapshot==null||busy)return;
   var prompt=L10n.T("Профиль назначения: ")+(editor.Snapshot.Profile+1)+L10n.T("\r\nИсточник: ")+ArchiveSummary()+L10n.T("\r\n\r\nБудут восстановлены назначения, RGB, общий эффект и макросы. URL и неподтверждённые настройки сна не затрагиваются.")+"\r\n"+L10n.T("Локальные ссылки и текущий программный эффект этого профиля будут сброшены.");
   if(StudioDialogs.Show(this,prompt,L10n.T("Восстановление профиля"),MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
   await Run(async()=>{
    await editor.RestoreCurrent();
    RememberProfileLighting(drafts);
    drafts.LastWave=drafts.Wave=null;
    drafts.Light=null;
    drafts.LightingUndo=null;
    drafts.ActiveNativePreset=drafts.LightingName=null;
    drafts.PresetBaseRgb=null;
    drafts.Rgb.Clear();
    drafts.Websites.Clear();
    drafts.AppliedAssignmentPreset=null;
    drafts.Save();
    RefreshAll();
   },L10n.T("Восстанавливаю профиль с проверкой…"));
  });
  menu.Items.Add(L10n.T("Экспорт выбранного профиля в JSON…"),null,delegate{
   if(editor.Snapshot==null||busy)return;
   using(var dialog=new SaveFileDialog{Filter=L10n.T("Профиль MacroPad Studio|*.json"),FileName="MacroPad-profile-"+(editor.Snapshot.Profile+1)+".json"})
    if(dialog.ShowDialog(this)==DialogResult.OK)File.WriteAllText(dialog.FileName,new JavaScriptSerializer{MaxJsonLength=1000000}.Serialize(editor.Snapshot));
  });
  const string runKey="Software\\Microsoft\\Windows\\CurrentVersion\\Run";
  var startup=new CheckBox{Text=L10n.T("Запускать при входе в Windows"),AutoSize=true,AutoCheck=false,
   Anchor=AnchorStyles.Left,Margin=new Padding(14,0,0,0)};
  using(var key=Registry.CurrentUser.OpenSubKey(runKey))
   startup.Checked=key!=null&&key.GetValue(Program.AutoRunValue)!=null;
  startup.Click+=delegate{
   try{
    using(var key=Registry.CurrentUser.CreateSubKey(runKey)){
     if(key.GetValue(Program.AutoRunValue)!=null)key.DeleteValue(Program.AutoRunValue,false);
     else key.SetValue(Program.AutoRunValue,"\""+Application.ExecutablePath+"\" --tray");
     startup.Checked=key.GetValue(Program.AutoRunValue)!=null;
    }
   }catch(Exception error){Error(error);}
  };
  backup.Click+=delegate{if(!busy)menu.Show(backup,new Point(0,-3),ToolStripDropDownDirection.AboveRight);};
  var footer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};
  footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
  footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  footer.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  footer.Controls.Add(backup,0,0);
  footer.Controls.Add(startup,1,0);
  workspace.Controls.Add(footer,0,2);
  workspace.Controls.Add(bar,0,0);
 }
 async Task SelectProfile(int index,bool automatic=false){
  if(loading||busy||websiteCheckingProfile||editor.Snapshot==null)return;
  if(!automatic&&DeviceAutoProfiles().Enabled)SetAutoProfilePause(true);
  if(!editor.FirmwareVerified)return;
  var selectedLighting=ProfileLightingFor(index);
  if(editor.Snapshot.Profile==index&&ProfileLightingMatches(selectedLighting))return;
  var savedLight=selectedLighting.ProfileLight;
  var light=savedLight!=null&&savedLight[2]!=5&&!NativeProfileLightingMatches(selectedLighting)?savedLight:null;
  long observedAt=automatic?autoProfileFocus.FirstSeenAt:0;
  Action confirmed=null,lightConfirmed=null;
  Func<bool> stillRequested=null;
  if(automatic)confirmed=()=>Log("AUTO PROFILE CONFIRMED slot="+(index+1)+" observed_ms="+(focusClock.ElapsedMilliseconds-observedAt));
  if(automatic)stillRequested=()=>ForegroundStillRequests(index);
  if(automatic&&light!=null)lightConfirmed=()=>Log("AUTO PROFILE LIGHT slot="+(index+1)+" observed_ms="+
   (focusClock.ElapsedMilliseconds-observedAt)+" mode="+light[2]+" hue="+light[8]);
  await Run(async()=>{
   if(automatic&&!ForegroundStillRequests(index)){
    autoProfileFocus.Reset();
    return;
   }
   if(!await editor.SwitchProfile(index,light,stillRequested,confirmed,lightConfirmed)){
    autoProfileFocus.Reset();
    return;
   }
   await RestoreProfileLighting(selectedLighting);
   assignMacroPending=-1;
   RefreshAll();
   if(automatic)Log("AUTO PROFILE READY slot="+(index+1)+" observed_ms="+(focusClock.ElapsedMilliseconds-observedAt));
  },L10n.T(automatic?"Автопрофиль · открываю профиль ":"Открываю профиль ")+(index+1)+"…",
   keepPagePainted:true,showError:!automatic,pauseAutoProfileOnError:automatic);
 }
 void UpdateProfileCards(){
  UpdateAutoProfileButton();
  if(editor.Snapshot==null)return;
  for(int i=0;i<profileButtons.Count;i++){
   bool active=editor.Snapshot.Profile==i;
   profileButtons[i].SelectedAccent=active;
   profileButtons[i].AccessibleDescription=active?L10n.T("Текущий профиль"):L10n.T("Профиль в памяти пада");
  }
 }
 void BuildIntegration(){var page=Page(L10n.T("Интеграция"));var stack=Stack(page);stack.Padding=Padding.Empty;var sync=InfoCard("Lenovo Legion Space",L10n.T("Подсветка SDCX настраивается в MacroPad Studio отдельно от подсветки устройств Lenovo."),100);stack.Controls.Add(sync);AddChromaControls(stack);var tools=new FlowLayoutPanel{Height=56,Width=800,WrapContents=true,Margin=new Padding(0,0,0,16)};tools.Controls.Add(Btn(L10n.T("Настройки подсветки Windows"),delegate{System.Diagnostics.Process.Start("ms-settings:personalization-lighting");}));string razer="C:\\Program Files\\Razer\\RazerAppEngine\\RazerAppEngine.exe";var openRazer=Btn(L10n.T("Открыть Razer"),delegate{if(File.Exists(razer))System.Diagnostics.Process.Start(razer);else StudioDialogs.Show(this,L10n.T("Приложение Razer не найдено."));});openRazer.Enabled=File.Exists(razer);tools.Controls.Add(openRazer);stack.Controls.Add(tools);stack.Controls.Add(TextLabel(L10n.T("Откройте приложение производителя для его собственных настроек."),760));stack.SizeChanged+=delegate{foreach(Control c in stack.Controls)c.Width=Math.Max(300,stack.ClientSize.Width-24);};}
}
}
