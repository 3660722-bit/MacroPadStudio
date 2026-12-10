using System;
using System.Linq;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace MacroPadStudio {
sealed partial class StudioForm {
 ComboBox wavePattern;Label wavePatternCaption;Button waveBackground;
 volatile SoftwareWave softwareWave;Button stopWave;TableLayoutPanel lightingInspector;Label rgbSectionTitle;bool waveClosing;Label waveHelp;
 WaveConfig WaveInEditor(){if(lightMode.SelectedIndex!=6)return null;return drafts.Wave??(softwareWave==null?new WaveConfig():softwareWave.Config);}
 void AddWaveControls(FlowLayoutPanel stack){stopWave=WideButton(L10n.T("Остановить эффект"),async delegate{await Run(()=>{drafts.LastWave=null;drafts.Save();SyncLightFromDraft();return Task.FromResult(0);},L10n.T("Останавливаю волну и возвращаю подсветку…"),keepPagePainted:true);});stopWave.Visible=false;waveHelp=TextLabel(L10n.T("Эффект работает и в трее. После остановки вернётся предыдущая подсветка."),300);stack.Controls.Add(waveHelp);}
 void BuildWavePatterns(FlowLayoutPanel stack){wavePatternCaption=TextLabel(L10n.T("Рисунок движения"),300);stack.Controls.Add(wavePatternCaption);wavePattern=Combo();wavePattern.Items.AddRange(WavePatterns.Names.Select(L10n.Caption).Cast<object>().ToArray());wavePattern.SelectedIndex=0;stack.Controls.Add(wavePattern);waveBackground=WideButton(L10n.T("Цвет фона…"),delegate{EditEffectBackground();});waveBackground.Visible=false;waveBackground.Margin=new Padding(2,6,0,9);stack.Controls.Add(waveBackground);wavePattern.SelectedIndexChanged+=delegate{if(!loading&&editor.Snapshot!=null&&lightMode.SelectedIndex==6)StageWave();};}
 void StageWave(){LightingDrafts.Remember(drafts);var cfg=(drafts.Wave??(softwareWave==null?new WaveConfig():softwareWave.Config)).Copy();if(wavePattern.SelectedIndex>=0&&cfg.Pattern!=(WavePattern)wavePattern.SelectedIndex){cfg.Pattern=(WavePattern)wavePattern.SelectedIndex;cfg.SourcePreset=null;cfg.PaletteName=null;cfg.BackgroundArgb=null;}if(PaletteEffects.RequiresPalette(cfg.Pattern)&&cfg.Palette==null)cfg.Palette=PaletteEffects.DefaultPalette();cfg.Speed=(int)speed.Value;cfg.Brightness=(int)brightness.Value;if(colorDirty){cfg.Red=color.R;cfg.Green=color.G;cfg.Blue=color.B;}cfg.Validate();drafts.Wave=cfg;LightingDrafts.ClearPresetColors(drafts);var light=editor.Snapshot.Light.ToArray();light[2]=5;light[3]=4;light[6]=0;drafts.Light=light;drafts.LightingName=cfg.Name;drafts.Save();colorDirty=false;showDraftLights.Checked=true;RefreshDraftLabel();SyncLightingControls();RenderLighting();}
 void SyncWaveUi(){var cfg=drafts.Wave??(drafts.Light==null&&softwareWave!=null?softwareWave.Config:null);if(cfg==null)return;bool previous=loading;loading=true;lightMode.SelectedIndex=6;wavePattern.SelectedIndex=(int)cfg.Pattern;brightness.Value=cfg.Brightness;speed.Value=cfg.Speed;single.Checked=true;color=cfg.Color;colorDirty=false;loading=previous;}
 async Task StartSoftwareWave(WaveConfig cfg) {
  softwareWave=new SoftwareWave(editor,cfg,Enumerable.Range(0,16).Select(PhysicalWire).ToArray());
  try {await softwareWave.Start();} catch {if(softwareWave.NeedsRestore)recoveryWave=softwareWave;softwareWave=null;throw;}
 }
 async Task StartWave(){var cfg=WaveInEditor().Copy();await ResumeVerifiedWave(cfg);drafts.LastWave=cfg.Copy();drafts.Wave=null;drafts.Light=null;drafts.LightingUndo=null;drafts.PresetBaseRgb=null;drafts.Save();SyncLightFromDraft();}
 async Task StopWave(bool forSwitch=false,byte[] nextNative=null){if(softwareWave==null)return;var previous=softwareWave;try{await previous.Stop(forSwitch,nextNative);}catch{if(previous.NeedsRestore)recoveryWave=previous;throw;}finally{softwareWave=null;}if(previous.Failure!=null)Log(L10n.T("Подсветка остановлена, исходные настройки проверены: ")+previous.Failure.Message);}
 void UpdateWaveControls(WaveConfig config){
  stopWave.Visible=softwareWave!=null;
  bool waveChosen=config!=null;
  wavePattern.Visible=wavePatternCaption.Visible=waveHelp.Visible=waveChosen;
  waveBackground.Visible=waveChosen&&PaletteEffects.HasBackground(config.Pattern);
  saveLighting.Text=waveChosen?(softwareWave==null?L10n.T("Запустить эффект"):L10n.T("Применить эффект")):L10n.T("Применить к паду");
 }
 Color WaveColorAt(int physical,double seconds){if(showDraftLights.Checked&&drafts.Wave!=null){var frame=WaveRenderer.Frame(drafts.Wave,seconds);return Color.FromArgb(frame[physical*3],frame[physical*3+1],frame[physical*3+2]);}if(softwareWave!=null&&!showDraftLights.Checked){var frame=softwareWave.LastFrame;if(frame!=null)return Color.FromArgb(frame[physical*3],frame[physical*3+1],frame[physical*3+2]);}return Color.Empty;}
}
}
