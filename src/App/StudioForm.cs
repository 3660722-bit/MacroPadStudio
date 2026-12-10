using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace MacroPadStudio {
sealed partial class StudioForm:Form {
 Label rgbTarget; Button macroAssign; LocalDrafts drafts; Label draftBadge,modeHelp,lightingCanvasState; Button macroSave,macroClear; Control actionPanel; CheckBox showDraftLights; System.Windows.Forms.Timer lightingTimer; DateTime lightingEpoch=DateTime.UtcNow; byte[] lightBasis; int assignMacroPending=-1; TableLayoutPanel rootLayout; Control macroSettingsLabel,movePanel,modifierPanel,shortcutPanel,captureButton; FlowLayoutPanel editorStack; readonly DeviceEditor editor=new DeviceEditor();VerifiedCalibration topology {get{return editor.Topology;}}
 DeviceView device;Label status,target,current,preview,lightColor;TabControl tabs;ComboBox profile,category,choice,macroMode,lightMode,macroSlot,addMacroKey;CheckBox ctrl,shift,alt,win,single;NumericUpDown repeat,moveX,moveY,brightness,speed;RadioButton press,ccw,cw;Button apply,colorButton;DataGridView timeline;TextBox history;NotifyIcon tray;System.Windows.Forms.Timer showTimer;bool exit,busy,loading,hidden,colorDirty;int selected,part,loadedSlot;Color color=Color.White;List<MacroEvent>[] macroData;
 public StudioForm(bool startHidden){
  SuspendLayout();
  AutoScaleDimensions=new SizeF(96,96);
  AutoScaleMode=AutoScaleMode.Dpi;
  hidden=startHidden;Icon=StudioIcon.Create();Text="MacroPad Studio";Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(246,243,252);ForeColor=Color.FromArgb(48,40,66);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;SizeGripStyle=SizeGripStyle.Hide;Size=DesignWindowSize;StartPosition=FormStartPosition.CenterScreen;
  var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(24),ColumnCount=1,RowCount=4};root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,50));root.RowStyles.Add(new RowStyle(SizeType.Absolute,27));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,0));rootLayout=root;var shell=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Padding=Padding.Empty,Margin=Padding.Empty};shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,168));shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));var side=new TableLayoutPanel{Tag="sidebar",Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(12,24,12,18),BackColor=Color.FromArgb(17,17,17)};side.RowStyles.Add(new RowStyle(SizeType.Absolute,90));side.RowStyles.Add(new RowStyle(SizeType.Percent,100));side.RowStyles.Add(new RowStyle(SizeType.Absolute,90));var sideTitle=new Label{Text="MACROPAD\r\nSTUDIO",Dock=DockStyle.Fill,Font=new Font("Segoe UI",15,FontStyle.Bold),ForeColor=Color.White,Padding=new Padding(12,0,0,0)};side.Controls.Add(sideTitle,0,0);var navigation=new FlowLayoutPanel{Tag="sidebar",Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false};side.Controls.Add(navigation,0,1);side.Controls.Add(new Label{Text=L10n.T("SDCX 16 + 4\r\nУправление по USB"),Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),Padding=new Padding(8,18,0,0),ForeColor=Color.Gray},0,2);shell.Controls.Add(side,0,0);shell.Controls.Add(root,1,0);Controls.Add(shell);
  var heading=new TableLayoutPanel{Tag="neon-header",Dock=DockStyle.Fill,ColumnCount=4,RowCount=1,Margin=Padding.Empty};
  heading.RowStyles.Add(new RowStyle(SizeType.Percent,100));heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));var headerProfileColumn=new ColumnStyle(SizeType.Absolute,0);heading.ColumnStyles.Add(headerProfileColumn);heading.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,132));heading.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,80));var headingText=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};
  headingText.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
  headingText.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  headingText.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  var brand=new Label{Text=L10n.T("SDCX / КОНТРОЛЛЕР"),AutoSize=true,Dock=DockStyle.Fill,Font=new Font("Segoe UI",11),TextAlign=ContentAlignment.MiddleLeft,Margin=new Padding(0,0,18,0)};
  var sectionTitle=new Label{Text=L10n.T("Назначения"),Dock=DockStyle.Fill,AutoEllipsis=true,Font=new Font("Segoe UI",17,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft,Margin=Padding.Empty};
  headingText.Controls.Add(brand,0,0);
  headingText.Controls.Add(sectionTitle,1,0);
  heading.Controls.Add(headingText,0,0);
  profile=Combo();profile.AccessibleName=L10n.T("Активный профиль");profile.Visible=false;profile.Dock=DockStyle.Fill;profile.Margin=new Padding(0,5,12,5);for(int i=1;i<=6;i++)profile.Items.Add(L10n.T("Профиль ")+i);profile.SelectedIndexChanged+=async delegate{if(profile.SelectedIndex>=0)await SelectProfile(profile.SelectedIndex);};heading.Controls.Add(profile,1,0);var reread=Btn(L10n.T("Перечитать"),async delegate{await Run(async()=>{await editor.Load();RefreshAll();},L10n.T("Читаю устройство…"));});reread.AutoSize=false;reread.Dock=DockStyle.Fill;reread.Margin=new Padding(0,5,12,5);heading.Controls.Add(reread,2,0);var options=Btn(L10n.T("Меню"),delegate{});options.AccessibleName=L10n.T("Меню контроллера");options.AutoSize=false;options.Dock=DockStyle.Fill;options.Margin=new Padding(0,5,0,5);var toolsMenu=new ContextMenuStrip{Renderer=new StudioMenuRenderer(),ShowImageMargin=false,Font=Font};toolsMenu.Items.Add(L10n.T("Показать / скрыть подробности"),null,delegate{rootLayout.RowStyles[3].Height=rootLayout.RowStyles[3].Height==0?LogicalToDeviceUnits(92):0;});toolsMenu.Items.Add(L10n.T("Свернуть в трей"),null,delegate{FlushDrafts();Hide();});AddAutoProfilePauseMenu(toolsMenu);AddLanguageMenu(toolsMenu);toolsMenu.Items.Add(L10n.T("Выход"),null,delegate{exit=true;Close();});options.Click+=delegate{toolsMenu.Show(options,new Point(options.Width,options.Height+3),ToolStripDropDownDirection.BelowLeft);};heading.Controls.Add(options,3,0);root.Controls.Add(heading,0,0);draftBadge=new Label{Dock=DockStyle.Right,Width=260,TextAlign=ContentAlignment.MiddleRight,AutoEllipsis=true};
  status=new Label{Dock=DockStyle.Fill,Text=L10n.T("Подключение к SDCX…"),AutoEllipsis=true};var stateRow=new Panel{Tag="canvas",Dock=DockStyle.Fill,Margin=Padding.Empty};status.Dock=DockStyle.Fill;status.TextAlign=ContentAlignment.MiddleLeft;stateRow.Controls.Add(status);stateRow.Controls.Add(draftBadge);root.Controls.Add(stateRow,0,1);tabs=new StudioTabs{Dock=DockStyle.Fill};tabs.SelectedIndexChanged+=delegate{FlushDrafts();};tabs.Margin=Padding.Empty;root.Controls.Add(tabs,0,2);BuildAssignments();BuildLights();BuildMacros();BuildIntegration();string[] navNames={L10n.T("Назначения"),L10n.T("Подсветка"),L10n.T("Макросы"),L10n.T("Интеграция")};for(int i=0;i<navNames.Length;i++){int index=i;var nav=new StudioNavButton{Text=navNames[i],Width=142,Height=48,Font=new Font("Segoe UI",10,FontStyle.Bold),Margin=new Padding(0,0,0,8),Selected=i==0,Symbol=i==3?4:i};nav.Click+=delegate{if(!busy&&tabs.TabPages[index].Enabled)tabs.SelectedIndex=index;};navigation.Controls.Add(nav);}tabs.SelectedIndexChanged+=delegate{
   int selectedPage=tabs.SelectedIndex;
   if(selectedPage<0)return;
   sectionTitle.Text=navNames[selectedPage];
   bool showHeaderProfile=selectedPage!=0;
   heading.SuspendLayout();
   headerProfileColumn.Width=showHeaderProfile?LogicalToDeviceUnits(150):0;
   profile.Visible=showHeaderProfile;
   heading.ResumeLayout();
   for(int i=0;i<navigation.Controls.Count;i++){
    var n=(StudioNavButton)navigation.Controls[i];
    n.Selected=selectedPage==i;
    n.Invalidate();
   }
  };
  history=new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical,BackColor=Color.FromArgb(237,232,246),ForeColor=Color.FromArgb(104,92,126),Font=new Font("Consolas",8)};root.Controls.Add(history,0,3);
  var menu=new ContextMenuStrip();menu.Items.Add(L10n.T("Открыть MacroPad Studio"),null,delegate{Show();WindowState=FormWindowState.Normal;Activate();});AddAutoProfilePauseMenu(menu);menu.Items.Add(L10n.T("Выход"),null,delegate{exit=true;Close();});tray=new NotifyIcon{Icon=StudioIcon.Create(),Text="MacroPad Studio",Visible=true,ContextMenuStrip=menu};tray.DoubleClick+=delegate{Show();Activate();};showTimer=new System.Windows.Forms.Timer{Interval=32};showTimer.Tick+=async delegate{if(Program.ShowRequest.WaitOne(0)){Show();Activate();}else await ApplyForegroundProfile();};showTimer.Start();
  Shown+=async delegate{FitToScreen();if(hidden)Hide();InitializeSharedLighting();await WaitForDeviceAtStartup();await Run(LoadAndResumeLighting,L10n.T("Читаю настройки и проверяю резервную копию…"));};StudioTheme.Apply(this);lightingTimer=new System.Windows.Forms.Timer{Interval=100};lightingTimer.Tick+=async delegate{RenderLighting();RefreshChromaStatus();RefreshProfileLightingPreview();await CheckLightingRecovery();};lightingTimer.Start();StartConnectionMonitor();FormClosing+=async delegate(object s,FormClosingEventArgs e){if(busy){e.Cancel=true;exit=false;status.Text=L10n.T("Дождитесь завершения проверки устройства.");return;}if((exit||e.CloseReason!=CloseReason.UserClosing)&&softwareWave!=null&&!waveClosing){e.Cancel=true;waveClosing=true;try{await StopWave();}catch(Exception problem){Error(problem);}finally{waveClosing=false;}Close();return;}if((exit||e.CloseReason!=CloseReason.UserClosing)&&(chromaMirror!=null||lenovoMirror!=null)){e.Cancel=true;if(!closingLightingOutputs&&!stoppingChroma&&!stoppingLenovo){await StopLightingOutputs();Close();}return;}if(busy){e.Cancel=true;exit=false;status.Text=L10n.T("Дождитесь завершения проверки устройства.");return;}FlushDrafts();if(!exit&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}else{lightingTimer.Dispose();reconnectTimer.Dispose();showTimer.Dispose();tray.Visible=false;tray.Dispose();}};
  FormClosed+=delegate{Program.RestartForLanguage=restartLanguage;};
  DpiChanged+=delegate{BeginInvoke((Action)FitToScreen);};
  ResizeEnd+=delegate{FitToScreen();};
  ResumeLayout(true);
 }
 static ComboBox Combo(){return new StudioComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=285,Margin=new Padding(0,4,0,12)};}
 static NumericUpDown Number(int min,int max,int value){return new NumericUpDown{Minimum=min,Maximum=max,Value=Math.Max(min,Math.Min(max,value)),Width=100,Margin=new Padding(0,4,0,12)};}
 Button Btn(string text,EventHandler click){var b=new StudioButton{Tag=text==L10n.T("Сохранить в контроллер")||text.StartsWith(L10n.T("Сохранить M"))||text==L10n.T("Записать макрос…")?"primary":"secondary",Text=text,AutoSize=true,Height=38,Padding=new Padding(9,3,9,3),Margin=new Padding(0,4,8,8),BackColor=Color.White,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};b.FlatAppearance.BorderColor=Color.FromArgb(213,202,232);b.Click+=click;return b;}
 TabPage Page(string name){var p=new TabPage(name){BackColor=BackColor,Padding=new Padding(16),AutoScroll=true};tabs.TabPages.Add(p);return p;}
 FlowLayoutPanel Stack(Control parent,int width=340){var p=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(12)};parent.Controls.Add(p);if(parent is StudioInspectorLayout){p.Margin=Padding.Empty;AlignInspectorColumn(p);return p;}bool fitting=false;Action fit=delegate{if(fitting)return;fitting=true;try{int available=Math.Max(80,p.ClientSize.Width-p.Padding.Horizontal-6);foreach(Control c in p.Controls){var label=c as Label;if(label!=null){label.MaximumSize=new Size(available,0);label.Width=available;}else if(c is ComboBox||c is TextBox||c is FlowLayoutPanel||c is Panel)c.Width=available;else if(c is Button){c.AutoSize=false;c.Width=available;c.Height=40;}}}finally{fitting=false;}};p.SizeChanged+=delegate{fit();};p.ControlAdded+=delegate{fit();};return p;}
 void AlignInspectorColumn(FlowLayoutPanel column){
  bool fitting=false;
  Action fit=delegate{
   if(fitting)return;
   fitting=true;
   try{
    int width=Math.Max(1,column.ClientSize.Width-column.Padding.Horizontal-LogicalToDeviceUnits(4));
    foreach(Control field in column.Controls){
     var margin=field.Margin;
     if(margin.Left!=0||margin.Right!=0)field.Margin=new Padding(0,margin.Top,0,margin.Bottom);
     var label=field as Label;
     if(label!=null){
      label.MaximumSize=new Size(width,0);
      if(!label.AutoSize)label.Width=width;
     }else{
      var button=field as Button;
      if(button!=null){button.AutoSize=false;button.Height=LogicalToDeviceUnits(40);}
      field.Width=width;
     }
    }
   }finally{fitting=false;}
  };
  column.ControlAdded+=delegate{fit();};
  column.SizeChanged+=delegate{fit();};
  column.PaddingChanged+=delegate{fit();};
  fit();
 }
 Label TextLabel(string text,int width=310,bool bold=false){return new Label{Text=text,Width=width,AutoSize=true,MaximumSize=new Size(width,0),Height=46,Font=new Font("Segoe UI",bold?11:9,bold?FontStyle.Bold:FontStyle.Regular),Margin=new Padding(0,4,0,6)};}
 Control BuildModifierPanel(){
  var panel=new TableLayoutPanel{Width=305,Height=38,ColumnCount=4,RowCount=1,Margin=new Padding(0,0,0,6)};
  panel.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  ctrl=new StudioModifierToggle{Text="Ctrl"};
  shift=new StudioModifierToggle{Text="Shift"};
  alt=new StudioModifierToggle{Text="Alt"};
  win=new StudioModifierToggle{Text="Win"};
  var toggles=new[]{ctrl,shift,alt,win};
  for(int i=0;i<toggles.Length;i++){
   var toggle=toggles[i];
   panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));
   toggle.Dock=DockStyle.Fill;
   toggle.Margin=new Padding(0,0,i==toggles.Length-1?0:4,0);
   toggle.CheckedChanged+=delegate{Preview();};
   panel.Controls.Add(toggle,i,0);
  }
  return panel;
 }
 int Wire {get{int physical=selected<16?selected:16+(selected-16)*3+part;return topology==null?physical:topology.WireForPhysical[physical];}}
 Assignment At(int wire){return DeviceEditor.ReadKey(editor.Snapshot.Map,wire);}
 string ElementName(){if(selected<16)return L10n.T("Клавиша «")+device.Elements[selected].Caption+L10n.T("»");return selected==16?L10n.T("Верхний левый регулятор"):selected==17?L10n.T("Верхний правый регулятор"):selected==18?L10n.T("Верхний большой диск"):L10n.T("Нижний большой диск");}
 void BuildAssignments(){var page=Page(L10n.T("Назначения"));page.Padding=new Padding(0,12,16,16);var workspace=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Margin=Padding.Empty};workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));workspace.RowStyles.Add(new RowStyle(SizeType.Absolute,70));workspace.RowStyles.Add(new RowStyle(SizeType.Percent,100));workspace.RowStyles.Add(new RowStyle(SizeType.Absolute,46));page.Controls.Add(workspace);BuildProfileBar(workspace);var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,340));workspace.Controls.Add(layout,0,1);lightingCanvasState=new Label{Text=L10n.T("Текущая подсветка"),AutoEllipsis=true,ForeColor=StudioTheme.Secondary};
  device=new DeviceView(lightingCanvasState,BuildProfileLightingPreview()){Dock=DockStyle.Fill};
  var assignmentSurface=new Panel{Tag="canvas",Dock=DockStyle.Fill,Margin=Padding.Empty};
  assignmentSurface.Controls.Add(device);
  BuildAssignmentList(assignmentSurface);
  layout.Controls.Add(assignmentSurface,0,0);
  var pane=new StudioInspectorLayout{Dock=DockStyle.Fill,ColumnCount=1,RowCount=1,Margin=Padding.Empty,Padding=new Padding(8)};pane.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));pane.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.Controls.Add(pane,1,0);var stack=Stack(pane);stack.Padding=new Padding(12,10,12,8);editorStack=stack;target=TextLabel(L10n.T("Выберите элемент"),300,true);target.Tag="neon-heading";stack.Controls.Add(target);var actions=new FlowLayoutPanel{Width=310,Height=46,FlowDirection=FlowDirection.LeftToRight,WrapContents=false};actionPanel=actions;press=new StudioActionRadio{Text=L10n.T("Нажатие"),Width=86,Checked=true};ccw=new StudioActionRadio{Text=L10n.T("Против\r\nчасовой"),Width=110};cw=new StudioActionRadio{Text=L10n.T("По\r\nчасовой"),Width=100};actions.Controls.AddRange(new Control[]{ccw,press,cw});actions.SizeChanged+=delegate{int available=actions.ClientSize.Width-12;ccw.Width=(int)(available*.37);press.Width=(int)(available*.28);cw.Width=available-ccw.Width-press.Width;};foreach(var r in new[]{press,ccw,cw})r.CheckedChanged+=delegate{if(!loading){part=ccw.Checked?1:cw.Checked?2:0;LoadSelection();}};stack.Controls.Add(actions);regulatorOverview=TextLabel("",300);stack.Controls.Add(regulatorOverview);current=TextLabel(L10n.T("Текущее назначение"));stack.Controls.Add(current);stack.Controls.Add(Btn(L10n.T("Описание действия…"),delegate{EditAssignmentDescription(SelectedPhysical);}));
  category=Combo();category.Items.AddRange(new object[]{L10n.T("Клавиатура / сочетание"),L10n.T("Мультимедиа"),L10n.T("Мышь / колесо"),L10n.T("Движение мыши"),L10n.T("Функция контроллера"),L10n.T("Макрос"),L10n.T("Системная команда"),L10n.T("Отключить"),L10n.T("Открыть сайт")});category.SelectedIndexChanged+=delegate{PopulateChoices();};stack.Controls.Add(category);choice=Combo();choice.AccessibleName=L10n.T("Клавиша или действие");choice.SelectedIndexChanged+=delegate{Preview();};stack.Controls.Add(choice);modifierPanel=BuildModifierPanel();stack.Controls.Add(modifierPanel);stack.Controls.Add(captureButton=Btn(L10n.T("Ввести сочетание с клавиатуры"),delegate{using(var recorder=new MacroRecorder()){if(recorder.ShowDialog(this)==DialogResult.OK){var keys=recorder.Recorded.Where(e=>e.Press).Select(e=>e.Code).Distinct().ToArray();var main=keys.Where(x=>x<224).ToArray();if(main.Length!=1){StudioDialogs.Show(this,L10n.T("Для последовательности из нескольких клавиш используйте вкладку «Макросы»."));return;}category.SelectedIndex=0;SelectChoice(32,0,(byte)main[0],0);ctrl.Checked=keys.Contains(224)||keys.Contains(228);shift.Checked=keys.Contains(225)||keys.Contains(229);alt.Checked=keys.Contains(226)||keys.Contains(230);win.Checked=keys.Contains(227)||keys.Contains(231);Preview();}}}));
  var shortcuts=new FlowLayoutPanel{Width=305,Height=154,WrapContents=false,FlowDirection=FlowDirection.TopDown};
  shortcutPanel=shortcuts;
  var quickShortcuts=new TableLayoutPanel{Width=305,Height=50,ColumnCount=5,RowCount=1,Margin=Padding.Empty};
  string[] shortcutsText={"Ctrl+C","Ctrl+V","Ctrl+Z"};
  byte[] shortcutCodes={6,25,29};
  for(int i=0;i<shortcutsText.Length;i++){
   byte code=shortcutCodes[i];
   var button=Btn(shortcutsText[i],delegate{SetShortcut(code);});
   button.AutoSize=false;
   button.Dock=DockStyle.Fill;
   button.Margin=new Padding(0,4,0,6);
   quickShortcuts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/shortcutsText.Length));
   if(i<shortcutsText.Length-1)quickShortcuts.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,7));
   quickShortcuts.Controls.Add(button,i*2,0);
  }
  shortcuts.Controls.Add(quickShortcuts);
  var shortcutPresets=Combo();shortcutPresets.Width=305;shortcutPresets.AccessibleName=L10n.T("Готовые сочетания");shortcutPresets.Items.Add(L10n.T("Выбрать сочетание…"));shortcutPresets.Items.AddRange(ShortcutPreset.All().Cast<object>().ToArray());shortcutPresets.SelectedIndex=0;shortcuts.Controls.Add(shortcutPresets);var shortcutHint=TextLabel(L10n.T("Готовые действия для Windows, браузера и редактора"),285);shortcutHint.MaximumSize=new Size(285,38);shortcutPresets.SelectedIndexChanged+=delegate{var preset=shortcutPresets.SelectedItem as ShortcutPreset;if(loading||preset==null)return;var a=preset.Value();category.SelectedIndex=0;SelectChoice(32,a.A,a.B,0);ctrl.Checked=(a.A&1)!=0;shift.Checked=(a.A&2)!=0;alt.Checked=(a.A&4)!=0;win.Checked=(a.A&8)!=0;shortcutHint.Text=L10n.Caption(preset.Description);Preview();};shortcuts.Controls.Add(shortcutHint);shortcutHint.Margin=new Padding(0,5,0,0);shortcuts.SizeChanged+=delegate{int width=Math.Max(1,shortcuts.ClientSize.Width);quickShortcuts.Width=shortcutPresets.Width=width;shortcutHint.MaximumSize=new Size(width,LogicalToDeviceUnits(56));};stack.Controls.Add(shortcuts);stack.Controls.Add(macroSettingsLabel=TextLabel(L10n.T("Макрос: режим запуска / число повторов"),300));macroMode=Combo();macroMode.Items.AddRange(new object[]{L10n.T("Заданное число повторов"),L10n.T("До отпускания клавиши"),L10n.T("До нажатия любой клавиши"),L10n.T("До повторного нажатия")});macroMode.SelectedIndex=0;macroMode.SelectedIndexChanged+=delegate{Preview();};repeat=Number(1,255,1);repeat.ValueChanged+=delegate{Preview();};stack.Controls.Add(macroMode);stack.Controls.Add(repeat);modeHelp=TextLabel("",300);stack.Controls.Add(modeHelp);var move=new FlowLayoutPanel{Width=305,Height=42};movePanel=move;moveX=Number(-255,255,0);moveY=Number(-255,255,0);move.Controls.Add(new Label{Text="X",AutoSize=true});move.Controls.Add(moveX);move.Controls.Add(new Label{Text="Y",AutoSize=true});move.Controls.Add(moveY);stack.Controls.Add(move);moveX.ValueChanged+=delegate{Preview();};moveY.ValueChanged+=delegate{Preview();};preview=TextLabel(L10n.T("Новое назначение"),300,true);stack.Controls.Add(preview);BuildWebsiteEditor(stack);apply=Btn(L10n.T("Сохранить в контроллер"),async delegate{try{var value=Draft();int wire=Wire;if(StudioDialogs.Show(this,ElementName()+" · "+GestureName()+"\r\n"+L10n.Caption(At(wire).Name)+" → "+L10n.Caption(value.Name)+L10n.T("\r\nПрофиль: ")+(editor.Snapshot.Profile+1)+" · "+GestureName()+L10n.T("\r\n\r\nПеред записью будет создана копия текущего профиля."),L10n.T("Запись в контроллер"),MessageBoxButtons.OKCancel)!=DialogResult.OK)return;await Run(async()=>{await editor.ApplyKey(wire,value);drafts.Websites.Remove(wire.ToString());drafts.SceneKeys.Remove(wire.ToString());drafts.Assignments.Remove(wire.ToString());drafts.Save();RefreshAll();},L10n.T("Записываю и проверяю назначение…"));}catch(Exception e){Error(e);}});stack.Controls.Add(apply);stack.Controls.Add(Btn(L10n.T("Отменить черновик элемента"),delegate{if(drafts==null)return;drafts.Assignments.Remove(Wire.ToString());drafts.Save();LoadSelection();}));
  discardAssignment=stack.Controls[stack.Controls.Count-1];BuildPresetActions(stack);
  for(int i=0;i<20;i++){int index=i;device.Elements[i].SelectionPrompt="";device.Elements[i].Accent=StudioTheme.Accent;device.Elements[i].Click+=delegate{SelectAssignmentElement(index,device.Elements[index].ActionPart);};}
 }
 void SetShortcut(byte code){category.SelectedIndex=0;SelectChoice(32,0,code,0);ctrl.Checked=true;shift.Checked=alt.Checked=win.Checked=false;Preview();}
 void PopulateChoices(){if(choice==null)return;choice.Items.Clear();List<KeyOption> options;switch(category.SelectedIndex){case 0:options=KeyCatalog.Keyboard();break;case 1:options=KeyCatalog.Media();break;case 2:options=KeyCatalog.Mouse();break;case 4:options=KeyCatalog.Device();break;case 5:options=Enumerable.Range(0,16).Select(i=>new KeyOption{Label=L10n.T("Макрос M")+i,Type=96,A=(byte)i,B=1}).ToList();break;case 6:options=new List<KeyOption>{new KeyOption{Label=L10n.T("Сон"),Type=64,A=2},new KeyOption{Label=L10n.T("Пробуждение"),Type=64,A=4},new KeyOption{Label=L10n.T("Выключение компьютера"),Type=64,A=1}};break;default:options=new List<KeyOption>{new KeyOption{Label=L10n.T("Без действия"),Type=19}};break;}choice.Items.AddRange(options.Cast<object>().ToArray());if(choice.Items.Count>0)choice.SelectedIndex=0;Preview();}
 void SelectChoice(byte type,byte a,byte b,byte c){foreach(KeyOption option in choice.Items){if(option.Type==type&&(type==32?option.B==b:type==96?option.A==a:option.A==a&&option.B==b&&option.C==c)){choice.SelectedItem=option;return;}}}
 void LoadSelection(){if(editor.Snapshot==null)return;loading=true;foreach(var e in device.Elements){e.Selected=false;e.Invalidate();}device.Elements[selected].Selected=true;device.Elements[selected].SelectedPart=part;device.Elements[selected].Invalidate();target.Text=ElementName();actionPanel.Visible=selected>=16;regulatorOverview.Visible=selected>=16;if(selected>=16){int p=16+(selected-16)*3;regulatorOverview.Text=L10n.T("Нажатие: ")+HumanAction(At(PhysicalWire(p)))+L10n.T("\r\nПротив часовой: ")+HumanAction(At(PhysicalWire(p+1)))+L10n.T("\r\nПо часовой: ")+HumanAction(At(PhysicalWire(p+2)));}press.Enabled=ccw.Enabled=cw.Enabled=selected>=16;var a=At(Wire);var website=WebsiteAt(Wire);websiteAddress.Text=website==null?"":website.Url;var sceneAssignment=PadSceneAt(Wire);current.Text=L10n.T("Сейчас: ")+(sceneAssignment!=null?L10n.Caption(sceneAssignment.Preset):website==null?HumanAction(a):L10n.T("Открыть сайт")+" · "+WebsiteUri(website.Url).Host);if(drafts!=null&&drafts.Assignments.ContainsKey(Wire.ToString()))a=drafts.Assignments[Wire.ToString()];ctrl.Checked=(a.A&1)!=0&&a.Type==32;shift.Checked=(a.A&2)!=0&&a.Type==32;alt.Checked=(a.A&4)!=0&&a.Type==32;win.Checked=(a.A&8)!=0&&a.Type==32;category.SelectedIndex=website!=null&&!drafts.Assignments.ContainsKey(Wire.ToString())?8:a.Type==32?0:a.Type==48?1:a.Type==16?2:a.Type==17?3:a.Type==31?4:a.Type==96?5:a.Type==64?6:a.Type==128?8:7;PopulateChoices();SelectChoice(a.Type,a.A,a.B,a.C);macroMode.SelectedIndex=a.Type==96?Math.Min(3,(int)a.C):0;repeat.Value=a.Type==96?Math.Max(1,(int)a.B):1;if(a.Type==17){moveX.Value=(a.A&128)!=0?-a.B:a.B;moveY.Value=(a.A&8)!=0?-a.C:a.C;}loading=false;if(editorStack!=null)editorStack.AutoScrollPosition=Point.Empty;UpdateAssignmentListSelection();Preview(false);}
 Assignment Draft(){if(category.SelectedIndex==3){int x=(int)moveX.Value,y=(int)moveY.Value;return new Assignment{Type=17,A=(byte)((x<0?128:0)|(y<0?8:0)),B=(byte)Math.Abs(x),C=(byte)Math.Abs(y)};}var option=choice.SelectedItem as KeyOption;if(option==null)throw new InvalidOperationException(L10n.T("Выберите действие"));var a=option.Assignment();if(a.Type==32)a.A=(byte)((ctrl.Checked?1:0)|(shift.Checked?2:0)|(alt.Checked?4:0)|(win.Checked?8:0));if(a.Type==96){if(selected>=16&&part!=0&&macroMode.SelectedIndex==1)throw new InvalidOperationException(L10n.T("Для поворота выберите другой режим остановки макроса."));a.B=(byte)repeat.Value;a.C=(byte)macroMode.SelectedIndex;}return a;}
 void Preview(bool updateDraft=true){if(loading||preview==null)return;modifierPanel.Visible=shortcutPanel.Visible=captureButton.Visible=category.SelectedIndex==0;macroSettingsLabel.Visible=macroMode.Visible=modeHelp.Visible=category.SelectedIndex==5;repeat.Visible=category.SelectedIndex==5&&macroMode.SelectedIndex==0;modeHelp.Text=selected>=16&&part!=0&&macroMode.SelectedIndex==1?L10n.T("Для поворота отпускание не подтверждено. Выберите число повторов или остановку любой клавишей."):macroMode.SelectedIndex==0?L10n.T("Выполнится указанное число раз."):macroMode.SelectedIndex==1?L10n.T("Остановится при отпускании этой кнопки."):macroMode.SelectedIndex==2?L10n.T("Остановится при нажатии любой клавиши."):L10n.T("Остановится при повторном нажатии этой кнопки.");movePanel.Visible=category.SelectedIndex==3;if(UpdateWebsiteEditor())return;try{var a=updateDraft?Draft():DisplayedAssignment(SelectedPhysical);preview.Text=a.Hex==At(Wire).Hex?L10n.T("Без изменений"):L10n.T("Новое: ")+HumanAction(a);if(updateDraft&&drafts!=null){var original=At(Wire);string id=Wire.ToString();if(a.Type==original.Type&&a.A==original.A&&a.B==original.B&&a.C==original.C){drafts.Assignments.Remove(id);preview.Text=L10n.T("Без изменений");}else drafts.Assignments[id]=a;drafts.Save();UpdateDraftBadge();}if(apply!=null)apply.Enabled=editor.Snapshot!=null&&topology!=null&&drafts!=null&&drafts.AssignmentPresetName==null&&drafts.Assignments.ContainsKey(Wire.ToString());UpdateAssignmentDraftRow();}catch(Exception e){preview.Text=e.Message;if(apply!=null)apply.Enabled=false;}}
 void BuildMacros(){var page=Page(L10n.T("Макросы"));var root=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=4,ColumnCount=1};root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,62));root.RowStyles.Add(new RowStyle(SizeType.Absolute,112));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,126));page.Controls.Add(root);macroWorkflow=new Label{Dock=DockStyle.Fill,Font=new Font("Segoe UI",11,FontStyle.Bold),Text=L10n.T("1. Запись   /   2. Проверка   /   3. Сохранение   /   4. Назначение"),Margin=new Padding(0,4,0,12),Tag="neon-heading"};root.Controls.Add(macroWorkflow,0,0);var actions=new FlowLayoutPanel{Dock=DockStyle.Fill};macroSlot=Combo();macroSlot.Width=150;for(int i=0;i<16;i++)macroSlot.Items.Add(L10n.T("Макрос M")+i);macroSlot.SelectedIndexChanged+=delegate{if(loading||macroData==null)return;int requested=macroSlot.SelectedIndex;try{StoreGrid();loadedSlot=requested;LoadGrid();}catch(Exception e){loading=true;macroSlot.SelectedIndex=loadedSlot;loading=false;Error(e);}};actions.Controls.Add(macroSlot);
  actions.Controls.Add(recordMacro=Btn(L10n.T("Записать макрос…"),delegate{if(macroData==null)return;if(timeline.Rows.Count>0&&StudioDialogs.Show(this,L10n.T("Заменить события в черновике M")+loadedSlot+L10n.T(" новой записью? На устройстве макрос пока не изменится."),L10n.T("Новая запись"),MessageBoxButtons.OKCancel)!=DialogResult.OK)return;using(var recorder=new MacroRecorder())if(recorder.ShowDialog(this)==DialogResult.OK){RememberMacro();macroData[loadedSlot]=recorder.Recorded;drafts.Macros[loadedSlot.ToString()]=MacroEditing.Rows(recorder.Recorded);drafts.Save();LoadGrid();UpdateDraftBadge();}}));
  addMacroKey=Combo();addMacroKey.Width=150;addMacroKey.Items.AddRange(KeyCatalog.Keyboard().Cast<object>().ToArray());addMacroKey.SelectedIndex=0;actions.Controls.Add(addMacroKey);actions.Controls.Add(Btn(L10n.T("Добавить клавишу"),delegate{if(macroData==null)return;RememberMacro();var key=(KeyOption)addMacroKey.SelectedItem;timeline.Rows.Add(L10n.T("Клавиша"),key.Label,L10n.T("Нажать"),30);timeline.Rows.Add(L10n.T("Клавиша"),key.Label,L10n.T("Отпустить"),0);}));var moveUp=Btn("",delegate{MoveRow(-1);});moveUp.Image=RasterArrows.Up;moveUp.AccessibleName=L10n.T("Переместить событие вверх");actions.Controls.Add(moveUp);var moveDown=Btn("",delegate{MoveRow(1);});moveDown.Image=RasterArrows.Down;moveDown.AccessibleName=L10n.T("Переместить событие вниз");actions.Controls.Add(moveDown);actions.Controls.Add(Btn(L10n.T("Удалить пару"),delegate{RemoveMacroPair();}));macroClear=Btn(L10n.T("Очистить события"),delegate{RememberMacro();timeline.Rows.Clear();});actions.Controls.Add(macroClear);var commands=actions.Controls.Cast<Control>().ToArray();actions.Controls.Clear();var commandRows=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2};commandRows.RowStyles.Add(new RowStyle(SizeType.Absolute,54));commandRows.RowStyles.Add(new RowStyle(SizeType.Absolute,54));var firstCommands=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true};var secondCommands=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true};foreach(int index in new[]{0,1,7})firstCommands.Controls.Add(commands[index]);foreach(int index in new[]{2,3,4,5,6})secondCommands.Controls.Add(commands[index]);undoMacro=Btn(L10n.T("Отменить шаг"),delegate{UndoMacro();});firstCommands.Controls.Add(undoMacro);commandRows.Controls.Add(firstCommands,0,0);commandRows.Controls.Add(secondCommands,0,1);root.Controls.Add(commandRows,0,1);
  timeline=new StudioTimeline{Dock=DockStyle.Fill,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,AllowUserToAddRows=false,EditMode=DataGridViewEditMode.EditOnEnter,SelectionMode=DataGridViewSelectionMode.FullRowSelect};var kind=new DataGridViewComboBoxColumn{Name="Kind",HeaderText=L10n.T("Событие")};kind.Items.AddRange(L10n.T("Клавиша"),L10n.T("Кнопка мыши"),L10n.T("Колесо ↑↓"),L10n.T("Колесо ←→"));timeline.Columns.Add(kind);timeline.Columns.Add("Key",L10n.T("Клавиша / кнопка / направление"));var action=new DataGridViewComboBoxColumn{Name="Action",HeaderText=L10n.T("Действие")};action.Items.AddRange(L10n.T("Нажать"),L10n.T("Отпустить"),L10n.T("Прокрутить"));timeline.Columns.Add(action);timeline.Columns.Add("Delay",L10n.T("Пауза после, мс"));timeline.CellValueChanged+=delegate{SaveMacroDraft();};timeline.RowsRemoved+=delegate{SaveMacroDraft();};timeline.RowsAdded+=delegate{SaveMacroDraft();};timeline.DataError+=delegate(object sender,DataGridViewDataErrorEventArgs e){e.ThrowException=false;if(e.RowIndex>=0)timeline.Rows[e.RowIndex].ErrorText=L10n.T("Выберите значение из списка");};timeline.CellBeginEdit+=delegate{RememberMacro();};timeline.CellEndEdit+=delegate(object sender,DataGridViewCellEventArgs e){if(e.ColumnIndex==3&&e.RowIndex>=0){int ms;if(int.TryParse(Convert.ToString(timeline.Rows[e.RowIndex].Cells[3].Value),out ms)&&ms>=0&&ms<=65535)timeline.Rows[e.RowIndex].Cells[3].Value=ms.ToString();}SaveMacroDraft();};root.Controls.Add(timeline,0,2);
  var footer=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true};macroSave=Btn(L10n.T("Сохранить M0 в пад"),async delegate{try{StoreGrid();MacroEditing.Balanced(macroData[loadedSlot]);var slots=SettingsCodec.DecodeMacros(editor.Snapshot.Macros);slots[loadedSlot]=macroData[loadedSlot];var blob=SettingsCodec.EncodeMacros(slots);if(StudioDialogs.Show(this,L10n.T("Сохранить M")+loadedSlot+L10n.T(" — событий: ")+slots[loadedSlot].Count+L10n.T("? Назначение кнопкам не изменится."),L10n.T("Сохранение макроса"),MessageBoxButtons.OKCancel)!=DialogResult.OK)return;int slot=loadedSlot;await Run(async()=>{await editor.ApplyMacros(blob);drafts.Macros.Remove(slot.ToString());drafts.Save();RefreshAll();},L10n.T("Сохраняю M")+slot+L10n.T(" без изменения назначений…"));}catch(Exception e){Error(e);}});footer.Controls.Add(macroSave);footer.Controls.Add(macroAssign=Btn(L10n.T("Назначить кнопке / регулятору"),delegate{if(editor.Snapshot==null)return;if(drafts.Macros.ContainsKey(loadedSlot.ToString())){StudioDialogs.Show(this,L10n.T("Сначала сохраните макрос в контроллер."));return;}if(SettingsCodec.DecodeMacros(editor.Snapshot.Macros)[loadedSlot].Count==0){StudioDialogs.Show(this,L10n.T("Сначала создайте и сохраните макрос."));return;}assignMacroPending=loadedSlot;tabs.SelectedIndex=0;status.Text=L10n.T("Выберите на схеме кнопку или направление регулятора для M")+loadedSlot+L10n.T(". Затем сохраните назначение.");}));footer.Controls.Add(Btn(L10n.T("Отменить черновик M"),delegate{if(drafts==null)return;drafts.Macros.Remove(loadedSlot.ToString());drafts.Save();macroData=SettingsCodec.DecodeMacros(editor.Snapshot.Macros);LoadGrid();UpdateDraftBadge();}));macroValidation=TextLabel(L10n.T("Запишите макрос или добавьте клавишу. До сохранения пад не изменяется."),780);footer.Controls.Add(macroValidation);root.Controls.Add(footer,0,3);
 }
 void MoveRow(int delta){if(timeline.CurrentRow==null||timeline.CurrentRow.IsNewRow)return;int at=timeline.CurrentRow.Index,to=at+delta;if(to<0||to>=timeline.Rows.Count-(timeline.AllowUserToAddRows?1:0))return;RememberMacro();object[] values=timeline.Rows[at].Cells.Cast<DataGridViewCell>().Select(x=>x.Value).ToArray();timeline.Rows.RemoveAt(at);timeline.Rows.Insert(to,values);timeline.CurrentCell=timeline.Rows[to].Cells[0];}
 void LoadGrid(){bool wasLoading=loading;loading=true;timeline.Rows.Clear();if(macroData!=null){List<MacroDraftRow> rows=drafts!=null&&drafts.Macros.ContainsKey(loadedSlot.ToString())?drafts.Macros[loadedSlot.ToString()]:MacroEditing.Rows(macroData[loadedSlot]);foreach(var row in rows){int delay;string text=int.TryParse(row.Delay,out delay)?delay.ToString():row.Delay;timeline.Rows.Add(L10n.T(row.Kind),row.Kind=="Клавиша"?row.Key:L10n.T(row.Key),L10n.T(row.Action),text);}}if(macroSave!=null)macroSave.Text=L10n.T("Сохранить M")+loadedSlot+L10n.T(" в пад");if(macroClear!=null)macroClear.Text=L10n.T("Очистить M")+loadedSlot;loading=wasLoading;UpdateMacroStatus();}
 List<MacroDraftRow> GridRows(){
  var rows=new List<MacroDraftRow>();
  foreach(DataGridViewRow row in timeline.Rows){
   if(row.IsNewRow)continue;
   string kind=L10n.MacroKind(Convert.ToString(row.Cells[0].Value));
   rows.Add(new MacroDraftRow{
    Kind=kind,Key=L10n.MacroKey(kind,Convert.ToString(row.Cells[1].Value)),
    Action=L10n.MacroAction(Convert.ToString(row.Cells[2].Value)),Delay=Convert.ToString(row.Cells[3].Value)
   });
  }
  return rows;
 }
 void StoreGrid(){if(macroData==null)return;timeline.EndEdit();SaveMacroDraft();macroData[loadedSlot]=MacroEditing.Parse(GridRows());}
 void SaveMacroDraft(){if(loading||drafts==null||timeline==null||macroData==null||editor.Snapshot==null)return;var rows=GridRows();var baseline=MacroEditing.Rows(SettingsCodec.DecodeMacros(editor.Snapshot.Macros)[loadedSlot]);var serializer=new JavaScriptSerializer();if(serializer.Serialize(rows)==serializer.Serialize(baseline))drafts.Macros.Remove(loadedSlot.ToString());else drafts.Macros[loadedSlot.ToString()]=rows;drafts.Save();UpdateDraftBadge();}
 void RefreshAll(){loading=true;var s=editor.Snapshot;drafts=LocalDrafts.Load(s.Profile,s.Serial);IdentifyAppliedAssignmentPreset();DeviceAutoProfiles().Bind(s.Profile,drafts.ProcessBinding(false));SyncWebsiteInput();showDraftLights.Checked=drafts.Light!=null||drafts.Rgb.Count>0;profile.SelectedIndex=s.Profile;for(int i=0;i<16;i++){device.Elements[i].Caption=PadSceneAt(PhysicalWire(i))!=null?L10n.Caption(PadSceneAt(PhysicalWire(i)).Preset):WebsiteAt(PhysicalWire(i))!=null?L10n.T("Сайт"):L10n.Caption(At(PhysicalWire(i)).Name).Replace("Num ","").Replace("Enter","↵");device.Elements[i].Invalidate();}for(int d=0;d<4;d++){int p=16+d*3;device.Elements[16+d].Caption=Short(At(PhysicalWire(p)).Name);device.Elements[16+d].LeftCaption="↶ "+Short(At(topology==null?p+1:topology.WireForPhysical[p+1]).Name);device.Elements[16+d].RightCaption="↷ "+Short(At(topology==null?p+2:topology.WireForPhysical[p+2]).Name);device.Elements[16+d].Invalidate();}lightBasis=(drafts.Light??s.Light).ToArray();lightMode.SelectedIndex=lightBasis[2];brightness.Value=lightBasis[3];speed.Value=lightBasis[4];single.Checked=lightBasis[6]==1;color=LightingColor.Picker(lightBasis);colorButton.BackColor=color;colorButton.ForeColor=color.GetBrightness()>.5?Color.Black:Color.White;colorDirty=false;SyncWaveUi();SyncLightingControls();try{macroData=SettingsCodec.DecodeMacros(s.Macros);macroSlot.Enabled=true;macroSlot.SelectedIndex=loadedSlot;LoadGrid();}catch(Exception e){macroData=null;macroSlot.Enabled=false;Log(L10n.T("Редактирование макросов заблокировано: ")+e.Message);}backupStatus.Text=ArchiveSummary();RefreshAssignmentList();UpdateAssignmentPresetStatus();loading=false;UpdateDraftBadge();LoadSelection();status.Text=L10n.T("● SDCX 0817:D18A подключён");RebindCycleKeys();}
 byte[] BuildLightValue(){byte[] value=(lightBasis??editor.Snapshot.Light).ToArray();int oldBrightness=value[3];value[2]=(byte)lightMode.SelectedIndex;value[3]=(byte)brightness.Value;if(speed.Value<NativeSpeeds.Length)value[4]=(byte)speed.Value;value[6]=(byte)(single.Checked?1:0);if(colorDirty){LightingColor.Encode(color,value);}else if(oldBrightness!=value[3])value[10]=(byte)(oldBrightness==0?255*value[3]/4:Math.Min(255,value[10]*value[3]/oldBrightness));if(value[2]==0||value[2]==5)value[6]=0;return value;}
 void RefreshDraftLabel(){if(draftBadge==null||drafts==null)return;draftBadge.Text=drafts.Count==0?L10n.T("✓ Всё применено"):L10n.T("● Есть неприменённые изменения");draftBadge.ForeColor=drafts.Count==0?StudioTheme.Accent:StudioTheme.Draft;}
 void UpdateDraftBadge(){if(draftBadge==null||drafts==null)return;RefreshDraftLabel();UpdateLightingSummary();UpdateMacroStatus();UpdateProfileCards();if(macroAssign!=null)macroAssign.Enabled=macroData!=null&&!drafts.Macros.ContainsKey(loadedSlot.ToString())&&SettingsCodec.DecodeMacros(editor.Snapshot.Macros)[loadedSlot].Count>0;}
 void FlushDrafts(){if(loading||drafts==null||editor.Snapshot==null)return;if(timeline!=null){timeline.EndEdit();SaveMacroDraft();}drafts.Save();}
 int PhysicalWire(int physical){return topology==null?physical:topology.WireForPhysical[physical];}
 static string Short(string text){return text.Replace("Backspace","Bksp").Replace(L10n.T("Пробел"),"Space").Replace(L10n.T("Громкость +"),"Vol+").Replace(L10n.T("Громкость −"),"Vol−").Replace(L10n.T("Без звука"),"Mute").Replace("Num Lock","NumLock");}
 async Task Run(Func<Task> action,string message,bool keepSoftwareWave=false,bool keepPagePainted=false,bool showError=true,bool pauseAutoProfileOnError=false,bool quickProfileStop=false){
  if(busy)return;
  if(!keepPagePainted||timeline!=null&&timeline.IsCurrentCellInEditMode)FlushDrafts();
  bool reloadAfterSwitchFailure=false;
  busy=true;
  var inputBlock=keepPagePainted?new PresetInputBlock(this):null;
  if(inputBlock==null){tabs.Enabled=false;profile.Enabled=false;}
  else Application.AddMessageFilter(inputBlock);
  status.Text=message;
  try{
   if(recoveryWave!=null){await recoveryWave.RestorePending();recoveryWave=null;}
   if(softwareWave!=null&&!keepSoftwareWave)await StopWave(quickProfileStop);
   await action();
   waitingForController=false;
   await ResumeLastWave();
   Log(L10n.T("Готово: ")+message);
   status.Text=DeviceReadyText();
  }catch(Exception e){
   if(editor.Snapshot!=null&&profile.SelectedIndex!=editor.Snapshot.Profile){bool previous=loading;loading=true;profile.SelectedIndex=editor.Snapshot.Profile;loading=previous;}
   if(ControllerConnection.IsDisconnected(e))WaitForController(e);
   else{
    if(pauseAutoProfileOnError){
     SetAutoProfilePause(true);
     reloadAfterSwitchFailure=true;
    }
    status.Text=L10n.T("Операция остановлена: ")+e.Message;
    if(showError)Error(e);else Log(e.ToString());
   }
  }finally{
   if(inputBlock!=null)Application.RemoveMessageFilter(inputBlock);
   busy=false;
   UpdateControllerPageAccess();
  }
  // A profile command may already have succeeded when a later read fails.
  if(reloadAfterSwitchFailure&&!exit)
   await Run(LoadAndResumeLighting,L10n.T("Восстанавливаю подсветку…"),keepPagePainted:true,showError:false);
 }

 sealed class PresetInputBlock:IMessageFilter {
  readonly StudioForm form;
  public PresetInputBlock(StudioForm form){this.form=form;}
  public bool PreFilterMessage(ref Message message){
   int id=message.Msg;
   bool keyboard=id>=0x100&&id<=0x109;
   bool mouseAction=id>=0x201&&id<=0x20e;
   if(!keyboard&&!mouseAction)return false;
   var control=Control.FromChildHandle(message.HWnd);
   return control!=null&&control.FindForm()==form;
  }
 }
 void Error(Exception e){Log(e.ToString());StudioDialogs.Show(this,L10n.Caption(e.Message),"MacroPad Studio",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 void Log(string text){if(history!=null)history.AppendText(DateTime.Now.ToString("HH:mm:ss")+" "+text+"\r\n");File.AppendAllText(Path.Combine(Program.Data,"editor.log"),DateTimeOffset.Now.ToString("o")+" "+text+"\r\n");}
}
}
