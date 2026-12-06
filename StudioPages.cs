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
 ToolStripMenuItem backupStatus;
 string ArchiveSummary(){try{string path=DeviceEditor.Archive(editor.Snapshot.Serial);DateTime date;string stamp=Path.GetFileName(path);if(!DateTime.TryParseExact(stamp,"yyyyMMdd-HHmmss-fff",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out date))date=Directory.GetCreationTime(path);return L10n.T("6 профилей защищены · копия от ")+date.ToString("dd.MM.yyyy HH:mm");}catch{return L10n.T("Резервная копия недоступна");}}
 Panel InfoCard(string title,string text,int height){var panel=new StudioNeonCard{Height=height,Width=800,Padding=new Padding(16),Margin=new Padding(0,0,0,16)};var heading=new Label{Text=title,Dock=DockStyle.Top,Height=32,Tag="neon-heading",Font=new Font("Segoe UI",12,FontStyle.Bold)};var body=new Label{Text=text,Dock=DockStyle.Fill,Font=new Font("Segoe UI",10)};panel.Controls.Add(body);panel.Controls.Add(heading);return panel;}
 void BuildProfileBar(TableLayoutPanel workspace){
  var bar=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=11,RowCount=2,Margin=new Padding(0,0,0,14)};
  bar.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  bar.RowStyles.Add(new RowStyle(SizeType.Absolute,0));
  bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,103));
  for(int i=0;i<6;i++)bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,46));
  bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,138));
  bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,124));
  bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,172));
  var title=new Label{Text=L10n.T("Профили"),Tag="neon-heading",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,Font=new Font("Segoe UI",11,FontStyle.Bold),Margin=Padding.Empty};
  bar.Controls.Add(title,0,0);
  for(int i=0;i<6;i++){
   int index=i;
   var button=(StudioButton)Btn((i+1).ToString(),async delegate{await SelectProfile(index);});
   button.AccessibleName=L10n.T("Профиль ")+(i+1);
   button.AutoSize=false;
   button.Dock=DockStyle.Fill;
   button.Margin=new Padding(0,0,6,0);
   profileButtons.Add(button);
   bar.Controls.Add(button,i+1,0);
  }
  assignmentViewButton=Btn(L10n.T("Список"),delegate{ToggleAssignmentList();});
  assignmentViewButton.AccessibleName=L10n.T("Показать все назначения");
  assignmentViewButton.AutoSize=false;
  assignmentViewButton.Dock=DockStyle.Fill;
  assignmentViewButton.Margin=new Padding(8,0,0,0);
  bar.Controls.Add(assignmentViewButton,7,0);
  BuildPresetMenu(bar);
  var backup=Btn(L10n.T("Резервные копии  ▾"),delegate{});
  backup.AutoSize=false;
  backup.Dock=DockStyle.Fill;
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
   var prompt=L10n.T("Профиль назначения: ")+(editor.Snapshot.Profile+1)+L10n.T("\r\nИсточник: ")+ArchiveSummary()+L10n.T("\r\n\r\nБудут восстановлены назначения, RGB, общий эффект и макросы. URL и неподтверждённые настройки сна не затрагиваются.");
   if(StudioDialogs.Show(this,prompt,L10n.T("Восстановление профиля"),MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
   await Run(async()=>{await editor.RestoreCurrent();RefreshAll();},L10n.T("Восстанавливаю профиль с проверкой…"));
  });
  menu.Items.Add(L10n.T("Экспорт выбранного профиля в JSON…"),null,delegate{
   if(editor.Snapshot==null||busy)return;
   using(var dialog=new SaveFileDialog{Filter=L10n.T("Профиль MacroPad Studio|*.json"),FileName="MacroPad-profile-"+(editor.Snapshot.Profile+1)+".json"})
    if(dialog.ShowDialog(this)==DialogResult.OK)File.WriteAllText(dialog.FileName,new JavaScriptSerializer{MaxJsonLength=1000000}.Serialize(editor.Snapshot));
  });
  menu.Items.Add(new ToolStripSeparator());
  const string runKey="Software\\Microsoft\\Windows\\CurrentVersion\\Run";
  bool autoRun=false;
  var startup=new ToolStripMenuItem();
  menu.Items.Add(startup);
  menu.Opening+=delegate{
   using(var key=Registry.CurrentUser.OpenSubKey(runKey))autoRun=key!=null&&key.GetValue(Program.AutoRunValue)!=null;
   startup.Text=autoRun?L10n.T("Выключить автозапуск Windows"):L10n.T("Включить автозапуск Windows");
  };
  startup.Click+=delegate{
   using(var key=Registry.CurrentUser.CreateSubKey(runKey)){
    if(autoRun)key.DeleteValue(Program.AutoRunValue,false);
    else key.SetValue(Program.AutoRunValue,"\""+Application.ExecutablePath+"\" --tray");
   }
  };
  backup.Click+=delegate{if(!busy)menu.Show(backup,new Point(backup.Width,backup.Height+3),ToolStripDropDownDirection.BelowLeft);};
  bar.Controls.Add(backup,10,0);
  workspace.Controls.Add(bar,0,0);
  Action fit=delegate{
   bool compact=bar.ClientSize.Width<LogicalToDeviceUnits(830);
   bar.SuspendLayout();
   try{
    bar.ColumnStyles[7].Width=compact?0:LogicalToDeviceUnits(138);
    bar.ColumnStyles[8].Width=compact?0:LogicalToDeviceUnits(124);
    bar.ColumnStyles[10].Width=compact?0:LogicalToDeviceUnits(172);
    PositionProfileAction(bar,assignmentViewButton,compact,7,0,2);
    PositionProfileAction(bar,assignmentPresets,compact,8,2,3);
    PositionProfileAction(bar,backup,compact,10,5,6);
    bar.RowStyles[1].Height=compact?LogicalToDeviceUnits(45):0;
    workspace.RowStyles[0].Height=LogicalToDeviceUnits(compact?109:62);
   }finally{bar.ResumeLayout();}
  };
  bar.SizeChanged+=delegate{fit();};
  bar.DpiChangedAfterParent+=delegate{fit();};
 }
 static void PositionProfileAction(TableLayoutPanel bar,Control action,bool compact,int wideColumn,int narrowColumn,int narrowSpan){
  bar.SetColumnSpan(action,1);
  bar.SetCellPosition(action,new TableLayoutPanelCellPosition(compact?narrowColumn:wideColumn,compact?1:0));
  if(compact)bar.SetColumnSpan(action,narrowSpan);
 }
 async Task SelectProfile(int index){
  if(loading||busy||editor.Snapshot==null||editor.Snapshot.Profile==index)return;
  await Run(async()=>{
   await editor.SwitchProfile(index);
   assignMacroPending=-1;
   RefreshAll();
  },L10n.T("Открываю профиль ")+(index+1)+"…",keepPagePainted:true);
 }
 void UpdateProfileCards(){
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
