using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
namespace MacroPadStudio {
sealed partial class StudioForm {
 void EditEffectBackground(){var current=WaveInEditor();if(current==null||!PaletteEffects.HasBackground(current.Pattern))return;using(var picker=new ColorDialog{Color=PaletteEffects.Background(current),FullOpen=true}){if(picker.ShowDialog(this)!=DialogResult.OK)return;LightingDrafts.Remember(drafts);var updated=current.Copy();updated.BackgroundArgb=picker.Color.ToArgb();drafts.Wave=updated;var light=editor.Snapshot.Light.ToArray();light[2]=5;light[3]=4;light[6]=0;drafts.Light=light;drafts.LightingName=updated.Name;drafts.Save();showDraftLights.Checked=true;SyncLightFromDraft();}}
 void EditEffectPalette(){var current=WaveInEditor();if(current==null||current.Palette==null)return;var colors=current.Palette.ToArray();using(var dialog=new Form{Text=L10n.T("Цвета палитры · ")+L10n.Caption(current.Name),Size=new Size(560,350),StartPosition=FormStartPosition.CenterParent,Font=Font,Icon=StudioIcon.Create(),MinimizeBox=false,MaximizeBox=false}){
  var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(24),ColumnCount=1,RowCount=3};root.RowStyles.Add(new RowStyle(SizeType.Absolute,54));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,48));dialog.Controls.Add(root);root.Controls.Add(new Label{Dock=DockStyle.Fill,Text=L10n.T("Нажмите цвет, чтобы заменить его. Переливы проходят\r\nтолько между цветами этой палитры.")},0,0);var swatches=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,WrapContents=true};root.Controls.Add(swatches,0,1);
  for(int i=0;i<colors.Length;i++){int at=i;var swatch=new KeyColorSwatch{ColorValue=Color.FromArgb(colors[i]),Width=66,Height=66,Margin=new Padding(0,0,10,10),AccessibleName=L10n.T("Цвет палитры ")+(i+1)};swatch.Click+=delegate{using(var picker=new ColorDialog{Color=Color.FromArgb(colors[at]),FullOpen=true})if(picker.ShowDialog(dialog)==DialogResult.OK){colors[at]=picker.Color.ToArgb();swatch.ColorValue=picker.Color;swatch.Invalidate();}};swatches.Controls.Add(swatch);}
  var save=WideButton(L10n.T("Применить к предпросмотру"),delegate{});save.Dock=DockStyle.Fill;save.DialogResult=DialogResult.OK;root.Controls.Add(save,0,2);dialog.AcceptButton=save;StudioTheme.Apply(dialog);if(dialog.ShowDialog(this)!=DialogResult.OK)return;
 }LightingDrafts.Remember(drafts);var updated=current.Copy();updated.Palette=colors;drafts.Wave=updated;var light=editor.Snapshot.Light.ToArray();light[2]=5;light[3]=4;light[6]=0;drafts.Light=light;drafts.LightingName=updated.Name;drafts.Save();showDraftLights.Checked=true;SyncLightFromDraft();}
}
}
