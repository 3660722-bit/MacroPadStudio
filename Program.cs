using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace MacroPadStudio {
static class Program {
 public static System.Threading.EventWaitHandle ShowRequest;
 internal static bool RestartForLanguage;
#if PUBLIC_BETA
 public static readonly string Data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MacroPadStudio.Beta");
 internal const string AutoRunValue="MacroPadStudio.Beta";
#else
 public static readonly string Data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MacroPadStudio");
 internal const string AutoRunValue="MacroPadStudio";
#endif
 [STAThread] static void Main(string[] args) {
  Directory.CreateDirectory(Data);
  #if !PUBLIC_BETA
  if(args.Length>0 && args[0]=="--backup-all"){try{var folder=Backups.CreateAll(t=>File.AppendAllText(Path.Combine(Data,"backup-progress.txt"),t+"\r\n")).GetAwaiter().GetResult();File.WriteAllText(Path.Combine(Data,"backup-result.txt"),folder);Environment.Exit(0);}catch(Exception e){File.WriteAllText(Path.Combine(Data,"backup-error.txt"),e.ToString());Environment.Exit(1);}return;}
  if(args.Length>0 && args[0]=="--backup-probe"){try{var d=Hid.Enumerate().Single(x=>x.Target);foreach(string area in new[]{"rgb","macros","url","factory"}){try{var raw=Hid.ReadRegionBlock(d,area,0).GetAwaiter().GetResult();File.WriteAllBytes(Path.Combine(Data,"probe-"+area+".bin"),raw);File.WriteAllText(Path.Combine(Data,"probe-"+area+".txt"),BitConverter.ToString(raw));}catch(Exception e){File.WriteAllText(Path.Combine(Data,"probe-"+area+".txt"),e.ToString());break;}}}catch(Exception e){File.WriteAllText(Path.Combine(Data,"backup-probe-error.txt"),e.ToString());}return;}
  if(args.Length>0 && args[0]=="--read-map") {try {File.WriteAllText(Path.Combine(Data,"assignments-latest.txt"),Assignments.ReadCurrent().GetAwaiter().GetResult());Environment.Exit(0);}catch(Exception e){File.WriteAllText(Path.Combine(Data,"assignments-error.txt"),e.ToString());Environment.Exit(1);}return;}
  if(args.Length>0 && args[0]=="--diagnose") { try { File.WriteAllText(Path.Combine(Data,"hardware.txt"),string.Join("\r\n\r\n",Hid.Enumerate().Select(x=>x.ToString()).ToArray())); Environment.Exit(0); } catch(Exception e) {File.WriteAllText(Path.Combine(Data,"hardware-error.txt"),e.ToString());Environment.Exit(1);} return; }
  if(args.Length>0 && args[0]=="--probe") { try { Probe().GetAwaiter().GetResult(); Environment.Exit(0); } catch(Exception e) { File.WriteAllText(Path.Combine(Data,"probe-error.txt"),e.ToString());Environment.Exit(1); } return; }
  if(args.Length>0 && args[0]=="--self-test") { try { int tests=0; var fake=new HidDevice {Vid=0x0817,Pid=0xd18a,Serial="SDCX-TEST",Path="test&mi_02#device",UsagePage=0xff00,Usage=2,InputLength=65,OutputLength=65}; for(int cmd=0;cmd<256;cmd++) {if(cmd==5 || cmd==10)continue; try {Hid.Query(fake,(byte)cmd).GetAwaiter().GetResult();throw new Exception("Guard failure");}catch(InvalidOperationException){tests++;}} foreach(byte cmd in new byte[]{5,10}) {try {Hid.Query(new HidDevice(),cmd).GetAwaiter().GetResult();throw new Exception("Target guard failure");}catch(InvalidOperationException){tests++;}} File.WriteAllText(Path.Combine(Data,"self-test.txt"),"PASS: "+tests+" command/target rejection cases; no hardware IO during guard tests.");Environment.Exit(0);} catch {Environment.Exit(1);} return; }
  #endif
  bool created;
  using(ShowRequest=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\MacroPadStudioShow"))
  using(var mutex=new System.Threading.Mutex(true,"Local\\MacroPadStudio",out created)){
   if(!created){ShowRequest.Set();return;}
   Application.EnableVisualStyles();
   Application.SetCompatibleTextRenderingDefault(false);
   L10n.Load();
   Application.Run(new StudioForm(args.Contains("--tray")));
   mutex.ReleaseMutex();
  }
  if(RestartForLanguage)System.Diagnostics.Process.Start(Application.ExecutablePath);
 }
 public static async Task<string> Probe() {
  using(var gate=new System.Threading.Semaphore(1,1,"Local\\MacroPadStudioRead")) {if(!gate.WaitOne(0)) throw new IOException("Другое чтение уже выполняется"); try {return await ProbeCore();}finally {gate.Release();}}
 }
 static async Task<string> ProbeCore() {
  var devices=Hid.Enumerate().Where(x=>x.Target).ToArray(); if(devices.Length!=1) throw new Exception("Ожидался один точно совпадающий MI_02; найдено: "+devices.Length);
  var d=devices[0]; byte[] a=await Hid.Query(d,5); File.WriteAllBytes(Path.Combine(Data,"info-response.bin"),a);
  if(a[2]<14 || (a[7]|a[8]<<8)!=0xd18a) throw new IOException("Ответ не подтверждает PID/длину конфигурации: "+BitConverter.ToString(a));
  byte[] b=await Hid.Query(d,5); if(!a.SequenceEqual(b)) throw new IOException("Повторное чтение info нестабильно; остановлено");
  byte[] light=await Hid.Query(d,10); if(light[2]!=11) throw new IOException("Неверная длина подсветки"); File.WriteAllBytes(Path.Combine(Data,"light-response.bin"),light);
  byte[] light2=await Hid.Query(d,10); if(!light.SequenceEqual(light2)) throw new IOException("Подсветка изменилась между чтениями");
  string text=d+"\r\nINFO A: "+BitConverter.ToString(a)+"\r\nINFO B: "+BitConverter.ToString(b)+"\r\nLIGHT: "+BitConverter.ToString(light)+"\r\nЧтение info повторяемо. Прочитана подсветка. Это НЕ резервная копия назначений/макросов.";
  File.WriteAllText(Path.Combine(Data,"probe.txt"),text); return text;
 }
}
sealed class MainForm:Form {
 NotifyIcon tray; TextBox log; Label status,instruction; Button probe,calibrate; Calibration calibration; DeviceView deviceView; System.Windows.Forms.Timer showTimer; bool exiting,busy,startHidden; string selected="не выбран"; string[] labels=new string[20]; PadElement[] elements; VerifiedCalibration verified;
 string NotesPath {get {return Path.Combine(Program.Data,"local-labels.json");}}
 public MainForm(bool hidden) {
  startHidden=hidden; Text="MacroPad Studio"; Size=new Size(1080,900); MinimumSize=new Size(980,820); StartPosition=FormStartPosition.CenterScreen; Font=new Font("Segoe UI",10); BackColor=Color.FromArgb(246,243,252); ForeColor=Color.FromArgb(40,38,54);
  try { if(File.Exists(NotesPath)) labels=new JavaScriptSerializer().Deserialize<string[]>(File.ReadAllText(NotesPath)); if(labels==null || labels.Length!=20) labels=new string[20]; } catch {labels=new string[20];}
  var root=new TableLayoutPanel {Dock=DockStyle.Fill,Padding=new Padding(30,22,30,22),ColumnCount=1,RowCount=6}; root.RowStyles.Add(new RowStyle(SizeType.Absolute,48));root.RowStyles.Add(new RowStyle(SizeType.Absolute,35));root.RowStyles.Add(new RowStyle(SizeType.Absolute,430));root.RowStyles.Add(new RowStyle(SizeType.Absolute,68));root.RowStyles.Add(new RowStyle(SizeType.Absolute,52));root.RowStyles.Add(new RowStyle(SizeType.Percent,100)); Controls.Add(root);
  root.Controls.Add(new Label {Text="MacroPad Studio",Font=new Font("Segoe UI",24,FontStyle.Bold),Dock=DockStyle.Fill},0,0);
  status=new Label {Text="Обнаружение…",Dock=DockStyle.Fill};root.Controls.Add(status,0,1);
  deviceView=new DeviceView {Dock=DockStyle.Fill};elements=deviceView.Elements;
  for(int i=0;i<20;i++){int index=i;elements[i].Caption=labels[i]??"";elements[i].Click+=delegate{foreach(var element in elements){element.Selected=false;element.Invalidate();}elements[index].Selected=true;elements[index].Invalidate();int wireIndex=index<16?index:16+(index-16)*3+elements[index].ActionPart;if(verified!=null)wireIndex=verified.WireForPhysical[wireIndex];if(Assignments.Current!=null)Append(Assignments.Position(wireIndex)+" → "+Assignments.Current[wireIndex].Name+" ["+Assignments.Current[wireIndex].Hex+"] · положение по карте производителя");};}root.Controls.Add(deviceView,0,2);
  instruction=new Label{Text="Сначала читаем назначения. Затем подтвердим физические элементы.",TextAlign=ContentAlignment.TopCenter,ForeColor=Color.FromArgb(87,72,126),Dock=DockStyle.Fill,Font=new Font("Segoe UI",10,FontStyle.Bold)};root.Controls.Add(instruction,0,3);
  var actions=new FlowLayoutPanel {Dock=DockStyle.Fill}; var scan=ActionButton("Обновить HID",delegate {Scan();}); actions.Controls.Add(scan);probe=ActionButton("Прочитать назначения",async delegate {if(busy)return;busy=true;probe.Enabled=false;try {Append(await Assignments.ReadCurrent());UpdateAssignments();}catch(Exception e){Append("Чтение остановлено: "+e.Message);}finally{busy=false;probe.Enabled=true;}});actions.Controls.Add(probe);
  calibrate=ActionButton("Проверить физически",delegate{StartCalibration();});calibrate.Enabled=false;actions.Controls.Add(calibrate);
  actions.Controls.Add(ActionButton("В трей",delegate {Hide();})); actions.Controls.Add(ActionButton("Выход",delegate {exiting=true;Close();}));
  var auto=new CheckBox {Text="Автозапуск",AutoSize=true,Padding=new Padding(4,7,0,0)}; using(var key=Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run")) auto.Checked=key!=null && key.GetValue("MacroPadStudio")!=null;
  auto.CheckedChanged+=delegate {try {using(var key=Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run")) {if(auto.Checked) key.SetValue("MacroPadStudio","\""+Application.ExecutablePath+"\" --tray");else key.DeleteValue("MacroPadStudio",false);} Append(auto.Checked?"Автозапуск включён пользователем":"Автозапуск выключен");}catch(Exception e){Append(e.Message);}};actions.Controls.Add(auto); root.Controls.Add(actions,0,4);
  log=new TextBox {Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,BorderStyle=BorderStyle.None,BackColor=Color.FromArgb(237,232,246),ForeColor=Color.FromArgb(106,99,125),Font=new Font("Consolas",8)};root.Controls.Add(log,0,5);
  var menu=new ContextMenuStrip();menu.Items.Add("Открыть MacroPad Studio",null,delegate {Show();WindowState=FormWindowState.Normal;Activate();});menu.Items.Add("Диагностика HID",null,delegate {Show();Scan();});menu.Items.Add("Выход",null,delegate {exiting=true;Close();});tray=new NotifyIcon {Icon=SystemIcons.Application,Text="MacroPad Studio — только чтение",Visible=true,ContextMenuStrip=menu};tray.DoubleClick+=delegate {Show();Activate();};
  showTimer=new System.Windows.Forms.Timer {Interval=350};showTimer.Tick+=delegate {if(Program.ShowRequest.WaitOne(0)){Show();WindowState=FormWindowState.Normal;Activate();}};showTimer.Start();
  Shown+=async delegate {Scan();if(startHidden){Hide();return;}try{Append(await Assignments.ReadCurrent());UpdateAssignments();if(verified==null)StartCalibration();}catch(Exception e){Append(e.Message);instruction.Text="Чтение не завершено. Проверьте USB и нажмите «Прочитать назначения».";}};FormClosing+=delegate(object s,FormClosingEventArgs e) {if(!exiting && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}else {if(calibration!=null)calibration.Dispose();showTimer.Stop();showTimer.Dispose();tray.Visible=false;tray.Dispose();}};
 }
 static string ShortName(string s){return s.Replace("Backspace","Bksp").Replace("Пробел","Space").Replace("Громкость −","Vol−").Replace("Громкость +","Vol+").Replace("Без звука","Mute").Replace("Num Lock","NumLock");}
 void UpdateAssignments(){var a=Assignments.Current;for(int i=0;i<16;i++){elements[i].Caption=a[i].Name.Replace("Num ","").Replace("Enter","↵");elements[i].Invalidate();}for(int d=0;d<4;d++){int i=16+d*3;elements[16+d].Caption=ShortName(a[i].Name);elements[16+d].LeftCaption="A: "+ShortName(a[i+1].Name);elements[16+d].RightCaption="B: "+ShortName(a[i+2].Name);elements[16+d].Invalidate();}verified=CalibrationStore.Load();if(verified!=null)for(int d=0;d<4;d++){elements[16+d].LeftCaption="↶ "+ShortName(a[verified.WireForPhysical[17+d*3]].Name);elements[16+d].RightCaption="↷ "+ShortName(a[verified.WireForPhysical[18+d*3]].Name);}calibrate.Enabled=true;instruction.Text="Назначения прочитаны дважды. A/B — ветви по карте; направление подтвердим физически.";if(verified!=null){instruction.Text="Проверка пройдена: все 28 действий подтверждены дважды. Направления сохранены.";calibrate.Text="Повторить проверку";}BeginInvoke((Action)delegate{using(var bmp=new Bitmap(deviceView.Width,deviceView.Height)){deviceView.DrawToBitmap(bmp,deviceView.ClientRectangle);bmp.Save(Path.Combine(Program.Data,"our-controller.png"),System.Drawing.Imaging.ImageFormat.Png);}});}
 void StartCalibration(){if(calibration!=null){bool wasActive=calibration.Active;calibration.Dispose();calibration=null;if(wasActive){calibrate.Text="Проверить физически";instruction.Text="Проверка остановлена. Нажмите «Проверить физически», чтобы начать заново.";return;}}try{calibration=new Calibration(Handle,ShowStep,Append);calibration.Start();calibrate.Text="Остановить проверку";}catch(Exception e){if(calibration!=null)calibration.Dispose();calibration=null;Append(e.Message);}}
 void ShowStep(int index,string text){instruction.Text=text;if(index==-1){verified=CalibrationStore.Load();BeginInvoke((Action)UpdateAssignments);}if(calibration!=null)for(int d=0;d<4;d++)if(calibration.DirectionChecked(d)){elements[16+d].LeftCaption="↶ "+ShortName(Assignments.Current[calibration.ObservedWire(17+d*3)].Name);elements[16+d].RightCaption="↷ "+ShortName(Assignments.Current[calibration.ObservedWire(18+d*3)].Name);}foreach(var element in elements){element.Selected=false;element.Invalidate();}if(index>=0){int element=index<16?index:16+(index-16)/3;elements[element].Selected=true;elements[element].Invalidate();}}
 protected override void WndProc(ref Message m){if(m.Msg==0xff&&calibration!=null)try{calibration.Process(m.LParam);}catch(Exception e){Append("Ошибка наблюдения: "+e.Message);calibration.Dispose();calibration=null;calibrate.Text="Проверить физически";}base.WndProc(ref m);}
 protected override bool ProcessCmdKey(ref Message msg,Keys keyData){if(calibration!=null&&calibration.Active){if(keyData==Keys.Escape)StartCalibration();return true;}return base.ProcessCmdKey(ref msg,keyData);}
 static string ElementName(int i) {return i<16?"Клавиша "+(i+1):"◉ Регулятор "+(i-15)+"   ↶  ●  ↷";}
 Button ActionButton(string text,EventHandler action) {var b=new Button {Text=text,AutoSize=true,Height=36,Padding=new Padding(9,3,9,3),Margin=new Padding(0,3,8,3),FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=Color.FromArgb(68,58,96),Cursor=Cursors.Hand};b.FlatAppearance.BorderColor=Color.FromArgb(220,212,233);b.FlatAppearance.MouseOverBackColor=Color.FromArgb(232,224,250);b.Click+=action;return b;}
 void Append(string text) {log.AppendText(DateTime.Now.ToString("HH:mm:ss")+" "+text+"\r\n\r\n"); File.AppendAllText(Path.Combine(Program.Data,"session.log"),DateTimeOffset.Now.ToString("o")+" "+text+"\r\n");}
 void Scan() {try {var ds=Hid.Enumerate();status.Text=ds.Any(x=>x.Target)?"Подключён: SDCX • MI_02 • режим только чтения":"Целевой MI_02 не подтверждён. Проверьте подключение.";Append(string.Join("\r\n\r\n",ds.Select(x=>x.ToString()).ToArray()));}catch(Exception e){status.Text="Ошибка обнаружения";Append(e.ToString());}}
 void EditLabel(int i) {using(var dialog=new Form {Text=selected+" — локальная подпись",Size=new Size(480,190),StartPosition=FormStartPosition.CenterParent,BackColor=BackColor,ForeColor=ForeColor}) {var hint=new Label {Text="Подпись хранится на ПК. Назначение устройства не меняется.",Dock=DockStyle.Top,Height=36};var input=new TextBox {Text=labels[i]??"",Dock=DockStyle.Top};var save=new Button {Text="Сохранить на ПК",Dock=DockStyle.Bottom,Height=36,DialogResult=DialogResult.OK};dialog.Controls.Add(input);dialog.Controls.Add(hint);dialog.Controls.Add(save);dialog.AcceptButton=save;if(dialog.ShowDialog(this)==DialogResult.OK){labels[i]=input.Text;File.WriteAllText(NotesPath,new JavaScriptSerializer().Serialize(labels));elements[i].Caption=labels[i];elements[i].Invalidate();Append("Локальная подпись: "+selected);}}}
}
}
