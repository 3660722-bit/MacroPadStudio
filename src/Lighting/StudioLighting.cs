using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace MacroPadStudio {
sealed partial class StudioForm {
 QuickPresetStrip quickPresets;
 readonly object[] NativeSpeeds={L10n.T("Очень медленно"),L10n.T("Медленно"),L10n.T("Средне"),L10n.T("Быстро"),L10n.T("Очень быстро")};
 LightingSpeedSlider softwareSpeed;
 Label lightReadSummary,lightDraftSummary,lightingSaveSummary,presetName;ComboBox brightnessLevels,speedLevels;Button saveLighting,undoLighting,rgbPicker;int rgbPhysical=-1;
 void FitPresetAndSchematicWidth(){
  int room=Math.Min(quickPresets.ClientSize.Width,device.MaximumChassisWidth);
  if(room<=0)return;
  int width=QuickPresetStrip.BlockWidth(room);
  quickPresets.WidthLimit=width;
  device.WidthLimit=width;
 }
 void BuildLights(){
  var page=Page(L10n.T("Подсветка"));var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,340));page.Controls.Add(layout);
  var left=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Margin=new Padding(0,0,16,0)};left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));left.RowStyles.Add(new RowStyle(SizeType.Absolute,78));left.RowStyles.Add(new RowStyle(SizeType.Percent,100));left.RowStyles.Add(new RowStyle(SizeType.Absolute,38));layout.Controls.Add(left,0,0);
  var comparison=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,Margin=Padding.Empty};comparison.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));comparison.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));lightReadSummary=new Label{Dock=DockStyle.Fill,Margin=new Padding(0,4,12,4),Font=new Font("Segoe UI",10)};lightDraftSummary=new Label{Dock=DockStyle.Fill,Margin=new Padding(0,4,0,4),Font=new Font("Segoe UI",10)};comparison.Controls.Add(lightReadSummary,0,0);comparison.Controls.Add(lightDraftSummary,1,0);left.Controls.Add(comparison,0,0);
  quickPresets=new QuickPresetStrip();
  quickPresets.Chosen+=async preset=>await ApplyPreset(preset);
  quickPresets.OrderError+=Error;

  left.Controls.Add(quickPresets,0,1);
  device.SizeChanged+=delegate{FitPresetAndSchematicWidth();};
  quickPresets.SizeChanged+=delegate{FitPresetAndSchematicWidth();};
  FitPresetAndSchematicWidth();
  showDraftLights=new CheckBox{Text=L10n.T("Показать выбранный вариант · пад пока не изменён"),AutoSize=true,Margin=new Padding(0,8,0,0)};showDraftLights.CheckedChanged+=delegate{if(!loading)RenderLighting();};left.Controls.Add(showDraftLights,0,2);
  var inspector=new StudioInspectorLayout{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty,Padding=new Padding(8)};inspector.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));inspector.RowStyles.Add(new RowStyle(SizeType.Percent,100));inspector.RowStyles.Add(new RowStyle(SizeType.Absolute,224));lightingInspector=inspector;layout.Controls.Add(inspector,1,0);var stack=Stack(inspector);inspector.SetRow(stack,0);stack.Padding=new Padding(12,8,12,8);
  var heading=TextLabel(L10n.T("Параметры подсветки"),300,true);
  heading.Tag="neon-heading";
  heading.Margin=new Padding(3,4,0,10);
  stack.Controls.Add(heading);
  presetName=TextLabel(L10n.T("Текущие настройки"),300);
  presetName.Tag="neon-value";
  presetName.Margin=new Padding(3,0,0,8);
  stack.Controls.Add(presetName);
  stack.Controls.Add(Btn(L10n.T("Горячие клавиши схем…"),delegate{OpenLightingShortcuts();}));
  var customColors=new LinkLabel{Text=L10n.T("Цвета отдельных клавиш"),AutoSize=true,LinkColor=StudioNeon.SoftAccent,ActiveLinkColor=StudioTheme.Accent,LinkBehavior=LinkBehavior.HoverUnderline,Margin=new Padding(3,0,0,17)};
  customColors.LinkClicked+=delegate{if(editor.Snapshot!=null&&topology!=null)lightMode.SelectedIndex=5;};
  stack.Controls.Add(customColors);
  lightMode=Combo();lightMode.Items.AddRange(new object[]{L10n.T("Выключена"),L10n.T("Постоянный цвет"),L10n.T("Дыхание"),L10n.T("При нажатии"),L10n.T("Прилив (встроенный)"),L10n.T("Индивидуальные цвета"),L10n.T("Анимация (программа)")});lightMode.Visible=false;stack.Controls.Add(lightMode);BuildWavePatterns(stack);BuildKeyColors(stack);
  brightness=Number(0,4,4);speed=Number(0,WaveRenderer.SpeedCount-1,2);stack.Controls.Add(TextLabel(L10n.T("Яркость"),300));brightnessLevels=Combo();brightnessLevels.Items.AddRange(new object[]{L10n.T("Выключена · 0%"),"25%","50%","75%","100%"});stack.Controls.Add(brightnessLevels);speedCaption=TextLabel(L10n.T("Скорость"),300);stack.Controls.Add(speedCaption);speedLevels=Combo();speedLevels.Items.AddRange(NativeSpeeds);stack.Controls.Add(speedLevels);
  softwareSpeed=new LightingSpeedSlider{Visible=false};
  softwareSpeed.PreviewChanged+=delegate{quickPresets.PreviewSpeed=softwareSpeed.Step;};
  softwareSpeed.Committed+=async delegate{await CommitSoftwareSpeed();};
  stack.Controls.Add(softwareSpeed);
  single=new CheckBox{Text=L10n.T("Один цвет"),AutoSize=true,Margin=new Padding(0,4,0,8)};single.Visible=false;stack.Controls.Add(single);
  colorButton=WideButton(L10n.T("Изменить цвет…"),delegate{var cfg=WaveInEditor();if(cfg!=null&&cfg.Palette!=null){EditEffectPalette();return;}using(var picker=new ColorDialog{Color=color,FullOpen=true})if(picker.ShowDialog(this)==DialogResult.OK){color=picker.Color;colorDirty=true;bool wasLoading=loading;loading=true;single.Checked=true;loading=wasLoading;StageLight();}});colorButton.Margin=new Padding(2,6,0,9);stack.Controls.Add(colorButton);lightColor=TextLabel(L10n.T("Все изменения пока только на экране."),300);stack.Controls.Add(lightColor);
  AddWaveControls(stack);
  lightMode.SelectedIndexChanged+=delegate{if(loading)return;StageLight();};brightnessLevels.SelectedIndexChanged+=delegate{if(!loading&&brightnessLevels.SelectedIndex>=0){brightness.Value=brightnessLevels.SelectedIndex;StageLight();}};speedLevels.SelectedIndexChanged+=delegate{if(!loading&&speedLevels.SelectedIndex>=0){speed.Value=speedLevels.SelectedIndex;StageLight();}};single.CheckedChanged+=delegate{StageLight();};
  var footer=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(12,8,12,0),Margin=Padding.Empty};AlignInspectorColumn(footer);lightingSaveSummary=TextLabel(L10n.T("Читаю параметры…"),300);footer.Controls.Add(lightingSaveSummary);saveLighting=WideButton(L10n.T("Применить к паду"),async delegate{if(editor.Snapshot==null||drafts.Light==null&&drafts.Rgb.Count==0)return;if(lightMode.SelectedIndex==6&&drafts.Wave!=null){await Run(async()=>{await StartWave();},L10n.T("Запускаю программную волну…"),keepPagePainted:true);return;}var light=(drafts.Light??editor.Snapshot.Light).ToArray();var colors=drafts.Rgb.ToDictionary(p=>int.Parse(p.Key),p=>p.Value.ToArray());await Run(async()=>{await editor.ApplyLighting(light,colors);RememberProfileLighting(drafts);SyncWebsiteInput();drafts.ActiveNativePreset=drafts.LightingName;drafts.LastWave=null;drafts.Light=null;drafts.Rgb.Clear();drafts.LightingUndo=null;drafts.PresetBaseRgb=null;drafts.Save();SyncLightFromDraft();},L10n.T("Применяю подсветку с резервной копией и проверкой…"),keepPagePainted:true);});saveLighting.Tag="primary";footer.Controls.Add(saveLighting);footer.Controls.Add(stopWave);var secondary=new TableLayoutPanel{Width=292,Height=40,ColumnCount=2,RowCount=1,Margin=Padding.Empty};secondary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));secondary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));undoLighting=Btn(L10n.T("Отменить шаг"),delegate{LightingDrafts.Undo(drafts);drafts.Save();SyncLightFromDraft();});secondary.Controls.Add(undoLighting,0,0);var resetLighting=Btn(L10n.T("Как в паде"),delegate{LightingDrafts.Remember(drafts);drafts.Wave=null;drafts.Light=null;drafts.Rgb.Clear();drafts.PresetBaseRgb=null;drafts.LightingName=null;drafts.Save();SyncLightFromDraft();});secondary.Controls.Add(resetLighting,1,0);undoLighting.Dock=resetLighting.Dock=DockStyle.Fill;undoLighting.Margin=new Padding(0,0,4,0);resetLighting.Margin=new Padding(4,0,0,0);footer.Controls.Add(secondary);footer.Paint+=delegate(object sender,PaintEventArgs e){using(var pen=new Pen(StudioTheme.Card))e.Graphics.DrawLine(pen,12,0,footer.ClientSize.Width-16,0);};inspector.Controls.Add(footer,0,1);
 }
 Button WideButton(string text,EventHandler click){var b=Btn(text,click);b.AutoSize=false;b.Width=292;b.Height=40;b.Margin=new Padding(0,0,0,8);return b;}

 async Task ApplyPreset(LightingPreset preset,bool currentProfileOnly=false){
  if(busy)return;
  if(editor.Snapshot==null||waitingForController){
   if(!currentProfileOnly)SelectOfflineScene(preset,quickPresets.PreviewSpeed);
   return;
  }
  if(drafts==null)return;
  if(preset.Mode==5&&topology==null){StudioDialogs.Show(this,L10n.T("Для этого пресета нужна проверенная карта клавиш."));return;}
  bool turnOff=!preset.SoftwareWave&&preset.Mode==0;
  bool reuse=preset.SoftwareWave&&softwareWave!=null&&softwareWave.Running&&softwareWave.Failure==null;
  int? requestedSpeed=quickPresets.PreviewSpeed;
  await Run(()=>ApplyConnectedPreset(preset,requestedSpeed,reuse),
   L10n.T("Включаю «")+L10n.Caption(preset.Name)+L10n.T("»…"),reuse||turnOff,keepPagePainted:true);
  if(waitingForController){if(!currentProfileOnly)SelectOfflineScene(preset,requestedSpeed);}
  else RefreshChromaStatus();
 }
 async Task ApplyConnectedPreset(LightingPreset preset,int? requestedSpeed,bool reuse){
   if(preset.SoftwareWave){
    var config=preset.SavedWave.Copy();
    config.SourcePreset=preset.Name;
    if(requestedSpeed.HasValue)config.Speed=requestedSpeed.Value;
    if(reuse)await softwareWave.UpdateConfigVerified(config);
    else await ResumeVerifiedWave(config);
    drafts.LastWave=config;
   }else{
    var light=preset.Light(editor.Snapshot.Light);
    if(preset.Mode==0&&softwareWave!=null)await StopWave(true,light);
    var colors=new Dictionary<int,byte[]>();
    if(preset.Mode==5)for(int i=0;i<16;i++){
     var c=preset.KeyColor(i);
     colors.Add(PhysicalWire(i),new[]{c.R,c.G,c.B});
    }
    if(preset.Mode!=0||!editor.Snapshot.Light.SequenceEqual(SettingsCodec.LightReadback(light)))
     await editor.ApplyLighting(light,colors);
    RememberProfileLighting(drafts);
    drafts.LastWave=null;
    drafts.ActiveNativePreset=preset.Name;
   }
   drafts.LightingName=preset.Name;
   drafts.Wave=null;
   drafts.Light=null;
   drafts.Rgb.Clear();
   drafts.LightingUndo=null;
   drafts.PresetBaseRgb=null;
   drafts.Save();
   SyncWebsiteInput();
   displayedNative=null;
   displayedWave=null;
   RememberSharedChoice(preset.Name,preset.SavedWave==null?null:(int?)drafts.LastWave.Speed,false,null);
   SyncLightFromDraft();
 }
 void SyncLightFromDraft(){
  if(editor.Snapshot==null)return;
  var children=lightingInspector.Controls.Cast<Control>().ToArray();
  lightingInspector.SuspendLayout();
  foreach(var child in children)child.SuspendLayout();
  bool previous=loading;
  try{
   loading=true;
   lightBasis=(drafts.Light??editor.Snapshot.Light).ToArray();
   lightMode.SelectedIndex=lightBasis[2];
   brightness.Value=lightBasis[3];
   speed.Value=lightBasis[4];
   single.Checked=lightBasis[6]==1;
   color=LightingColor.Picker(lightBasis);
   colorDirty=false;
   SyncWaveUi();
   showDraftLights.Checked=drafts.Light!=null||drafts.Rgb.Count>0||drafts.Wave!=null;
   SyncLightingControls();
   RefreshDraftLabel();
  }finally{
   loading=previous;
   foreach(var child in children)child.ResumeLayout(true);
   lightingInspector.ResumeLayout(true);
  }
  RenderLighting();
 }
 void SyncLightingControls(){
  if(brightnessLevels==null)return;
  bool previous=loading;
  loading=true;
  brightnessLevels.SelectedIndex=(int)brightness.Value;
  int mode=lightMode.SelectedIndex;
  if(mode==6)softwareSpeed.Step=(int)speed.Value;
  else speedLevels.SelectedIndex=Math.Min(NativeSpeeds.Length-1,(int)speed.Value);
  quickPresets.PreviewSpeed=mode==6?(int?)softwareSpeed.Step:null;
  brightnessLevels.Enabled=mode>0;
  speedLevels.Enabled=mode>=2&&mode<=4;
  single.Enabled=mode>=1&&mode<=4;
  colorButton.Enabled=mode>=1&&mode<=4||mode==6;
  loading=previous;
  UpdateLightingSummary();
 }
 async Task CommitSoftwareSpeed(){
  int next=softwareSpeed.Step;
  if(loading||lightMode.SelectedIndex!=6||drafts==null)return;
  if(busy||waitingForController){
   softwareSpeed.Step=(int)speed.Value;
   quickPresets.PreviewSpeed=softwareSpeed.Step;
   return;
  }
  if(next==(int)speed.Value)return;
  speed.Value=next;
  var wave=softwareWave;
  if(wave==null||!wave.Running||wave.Failure!=null){StageWave();return;}
  var cfg=wave.Config;
  cfg.Speed=next;
  await Run(async()=>{
   await wave.UpdateConfigVerified(cfg);
   drafts.LastWave=cfg;
   if(drafts.Wave!=null)drafts.Wave.Speed=next;
   drafts.Save();
   UpdateActivePreset(cfg,drafts.Wave!=null);
  },L10n.T("Меняю скорость анимации…"),keepSoftwareWave:true,keepPagePainted:true);
  if(drafts.LastWave!=null&&drafts.LastWave.Speed!=next){
   speed.Value=softwareSpeed.Step=drafts.LastWave.Speed;
   quickPresets.PreviewSpeed=softwareSpeed.Step;
  }
 }
 void StageLight(){if(loading||editor.Snapshot==null||drafts==null)return;if(lightMode.SelectedIndex==6){StageWave();return;}try{drafts.Wave=null;var value=BuildLightValue();SettingsCodec.ValidateLight(value);LightingDrafts.Remember(drafts);if(value[2]!=5)LightingDrafts.ClearPresetColors(drafts);drafts.Light=value.SequenceEqual(editor.Snapshot.Light)&&softwareWave==null?null:value;drafts.LightingName="Свой вариант";lightBasis=value.ToArray();colorDirty=false;drafts.Save();showDraftLights.Checked=true;lightColor.Text=L10n.T("Изменено в предпросмотре. Нажмите «Применить к паду».");SyncLightingControls();RefreshDraftLabel();}catch(Exception e){lightColor.Text=e.Message;}}
 void UpdateLightingSummary(){
  if(saveLighting==null||editor.Snapshot==null||drafts==null)return;
  var actual=editor.Snapshot.Light;
  var desired=drafts.Light??actual;
  var running=softwareWave;
  var live=running==null?null:running.Config;
  var cfg=WaveInEditor();
  bool changed=drafts.Light!=null||drafts.Wave!=null||drafts.Rgb.Count>0;
  UpdateActivePreset(live,changed);
  string nativeName=lightMode.Items[actual[2]].ToString();
  string desiredName=lightMode.Items[desired[2]].ToString();
  string activeName=quickPresets.ActiveName??(live==null?nativeName:live.Name);
  if(!waitingForController)lightReadSummary.Text=L10n.T("НА ПАДЕ\r\n")+(live==null?L10n.Caption(activeName)+" · "+actual[3]*25+"%":L10n.Caption(live.Name)+L10n.T(" · программа"));
  lightDraftSummary.Text=L10n.T("ВЫБРАНО\r\n")+(cfg!=null?L10n.Caption(cfg.Name)+" · "+cfg.Brightness*25+"%":desiredName+" · "+desired[3]*25+"%"+(drafts.Rgb.Count>0?L10n.T("\r\nЦветов изменено: ")+drafts.Rgb.Count:""));
  lightDraftSummary.ForeColor=changed?StudioTheme.Draft:StudioTheme.Secondary;
  presetName.Text=changed?L10n.Caption(drafts.LightingName??L10n.T("Изменённые параметры")):L10n.Caption(activeName);
  colorButton.Text=cfg!=null&&cfg.Palette!=null?L10n.T("Изменить палитру…"):L10n.T("Изменить цвет…");
  lightColor.Text=cfg!=null?L10n.Caption(WavePatterns.Descriptions[(int)cfg.Pattern]):changed?L10n.T("Изменения параметров ещё не применены."):"";
  lightingSaveSummary.Text=cfg!=null
   ?L10n.Caption(cfg.Name)+(cfg.Palette==null?L10n.T(" · цвет #")+cfg.Red.ToString("X2")+cfg.Green.ToString("X2")+cfg.Blue.ToString("X2"):L10n.T(" · цветов: ")+cfg.Palette.Length)
    +"\r\n"+(drafts.Wave!=null?L10n.T("Готово к запуску"):live!=null?L10n.T("Работает на паде"):L10n.T("Выберите настройки"))
   :L10n.T("Профиль ")+(editor.Snapshot.Profile+1)+" · "+desiredName+" · "+desired[3]*25+"%"
    +(drafts.Rgb.Count>0?L10n.T("\r\nИзменены цвета клавиш: ")+drafts.Rgb.Count:changed?L10n.T("\r\nГотово к применению"):L10n.T("\r\nУже применено"));
  showDraftLights.Enabled=changed;
  showDraftLights.Text=changed?L10n.T("Предпросмотр на вкладке «Назначения»"):L10n.T("Неприменённых изменений нет");
  saveLighting.Enabled=cfg!=null?drafts.Wave!=null&&topology!=null:changed&&(drafts.Rgb.Count==0||topology!=null);
  saveLighting.Visible=changed;
  undoLighting.Enabled=drafts.LightingUndo!=null;
  UpdateWaveControls(cfg);
  SyncKeyColorControls();
 }
 void UpdateActivePreset(WaveConfig live,bool hasDraft){
  quickPresets.SetSelection(hasDraft?drafts.LightingName:null);
  var running=softwareWave;
  if(waitingForController||running!=null&&(!running.Running||running.Failure!=null)){
   quickPresets.ClearActive();
   return;
  }
  quickPresets.SetActive(live,editor.Snapshot,drafts.ActiveNativePreset,topology==null?null:(Func<int,int>)PhysicalWire,
   running==null?null:(Func<byte[]>)(()=>running.LastFrame));
 }
 void RenderLighting(){if(busy||waitingForController||restoringLightingView)return;if(editor.Snapshot==null||device==null||!device.Visible||drafts==null)return;bool previewing=showDraftLights!=null&&showDraftLights.Checked;byte[] light=previewing&&drafts.Light!=null?drafts.Light:editor.Snapshot.Light;byte[] rgb=editor.Snapshot.Rgb;if(previewing&&drafts.Rgb.Count>0){rgb=rgb.ToArray();foreach(var p in drafts.Rgb){int i;if(int.TryParse(p.Key,out i)&&i>=0&&i<28&&p.Value.Length==3)Array.Copy(p.Value,0,rgb,i*3,3);}}double seconds=(DateTime.UtcNow-lightingEpoch).TotalSeconds;for(int i=0;i<16;i++){Color c=WaveColorAt(i,seconds);if(c.IsEmpty)c=LightingPreview.At(light,rgb,PhysicalWire(i),seconds);device.Elements[i].Lighting=c;device.Elements[i].Invalidate();}device.Invalidate();string label=(previewing?L10n.T("ПРЕДПРОСМОТР"):L10n.T("В ПАДЕ"))+" · "+lightMode.Items[light[2]]+" · "+(light[3]*25)+L10n.T("%\r\nЦвет эффекта · анимация выполняется на паде");if(light[2]==5)label=(previewing?L10n.T("ПРЕДПРОСМОТР"):L10n.T("В ПАДЕ"))+L10n.T(" · Индивидуальные цвета · ")+(light[3]*25)+L10n.T("%\r\nЦвет клавиши можно изменить на вкладке «Подсветка».");if(light[2]>0&&light[2]<5&&light[6]==0)label+=L10n.T(" · палитра не считывается");if((previewing&&drafts.Wave!=null)||(!previewing&&softwareWave!=null))label=(previewing?L10n.T("ПРЕДПРОСМОТР"):L10n.T("НА ПАДЕ"))+" · "+L10n.Caption((previewing?drafts.Wave:softwareWave.Config).Name)+L10n.T(" · программа\r\n")+L10n.Caption(WavePatterns.Descriptions[(int)(previewing?drafts.Wave:softwareWave.Config).Pattern]);if(lightingCanvasState!=null)lightingCanvasState.Text=label;}
}
}
