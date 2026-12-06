using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
namespace MacroPadStudio {
sealed partial class StudioForm {
 FlowLayoutPanel keyColorsBox;Label speedCaption;ComboBox colorKey;
 void BuildKeyColors(FlowLayoutPanel stack){keyColorsBox=new FlowLayoutPanel{Width=300,AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Margin=Padding.Empty,Padding=Padding.Empty};stack.Controls.Add(keyColorsBox);rgbSectionTitle=TextLabel(L10n.T("Цвета отдельных клавиш"),292,true);keyColorsBox.Controls.Add(rgbSectionTitle);colorKey=Combo();colorKey.AccessibleName=L10n.T("Клавиша для настройки цвета");colorKey.SelectedIndexChanged+=delegate{if(!loading&&colorKey.SelectedIndex>=0){rgbPhysical=colorKey.SelectedIndex;SyncKeyColorControls();}};keyColorsBox.Controls.Add(colorKey);rgbTarget=TextLabel(L10n.T("Цвет клавиши"),292);rgbTarget.Height=48;keyColorsBox.Controls.Add(rgbTarget);
 var swatches=new FlowLayoutPanel{Width=292,Height=76,WrapContents=true,Margin=new Padding(0,0,0,8)};Color[] colors={Color.Red,Color.Orange,Color.Gold,Color.Lime,Color.Turquoise,Color.Cyan,Color.DodgerBlue,Color.Blue,Color.BlueViolet,Color.Purple,Color.Magenta,Color.HotPink,Color.White,Color.LightGray,Color.Gray,Color.Black};string[] names={L10n.T("Красный"),L10n.T("Оранжевый"),L10n.T("Жёлтый"),L10n.T("Зелёный"),L10n.T("Бирюзовый"),L10n.T("Голубой"),L10n.T("Синий"),L10n.T("Тёмно-синий"),L10n.T("Фиолетовый"),L10n.T("Пурпурный"),L10n.T("Маджента"),L10n.T("Розовый"),L10n.T("Белый"),L10n.T("Светло-серый"),L10n.T("Серый"),L10n.T("Выключить")};for(int i=0;i<colors.Length;i++){var colorValue=colors[i];var swatch=new KeyColorSwatch{ColorValue=colorValue,Width=32,Height=32,Margin=new Padding(0,0,4,6),AccessibleName=L10n.T("Цвет клавиши: ")+names[i]};swatch.Click+=delegate{SetKeyColor(colorValue,false);};swatches.Controls.Add(swatch);}keyColorsBox.Controls.Add(swatches);
 rgbPicker=WideButton(L10n.T("Выбрать другой цвет…"),delegate{PickKeyColor(false);});keyColorsBox.Controls.Add(rgbPicker);keyColorsBox.Controls.Add(WideButton(L10n.T("Один цвет для всех 16 клавиш…"),delegate{PickKeyColor(true);}));}
 void PickKeyColor(bool all){if(editor.Snapshot==null||busy||topology==null||!all&&(rgbPhysical<0||rgbPhysical>=16))return;int wire=PhysicalWire(all?0:rgbPhysical);var rgb=drafts.Rgb.ContainsKey(wire.ToString())?drafts.Rgb[wire.ToString()]:editor.Snapshot.Rgb.Skip(wire*3).Take(3).ToArray();using(var picker=new ColorDialog{Color=Color.FromArgb(rgb[0],rgb[1],rgb[2]),FullOpen=true})if(picker.ShowDialog(this)==DialogResult.OK)SetKeyColor(picker.Color,all);}
 void SetKeyColor(Color value,bool all){if(editor.Snapshot==null||busy||topology==null||!all&&(rgbPhysical<0||rgbPhysical>=16))return;if(all){LightingDrafts.Remember(drafts);for(int p=0;p<16;p++){string wire=PhysicalWire(p).ToString();var rgb=new[]{value.R,value.G,value.B};drafts.Rgb[wire]=rgb;if(drafts.PresetBaseRgb!=null)drafts.PresetBaseRgb[wire]=rgb.ToArray();}drafts.LightingName="Моя расцветка";}else LightingDrafts.Color(drafts,PhysicalWire(rgbPhysical),new[]{value.R,value.G,value.B});drafts.Wave=null;var light=(drafts.Light??editor.Snapshot.Light).ToArray();light[2]=5;light[6]=0;drafts.Light=light;drafts.Save();SyncLightFromDraft();}
 void SyncKeyColorControls(){if(keyColorsBox==null)return;int mode=lightMode.SelectedIndex;bool custom=mode==5;keyColorsBox.Visible=custom;softwareSpeed.Visible=mode==6;speedLevels.Visible=mode>=2&&mode<=4;speedCaption.Visible=mode>=2&&mode<=4||mode==6;colorButton.Visible=!custom&&mode>0;lightColor.Visible=!custom;if(custom){if(rgbPhysical<0)rgbPhysical=0;var names=Enumerable.Range(0,16).Select(i=>L10n.T("Ряд ")+(i/4+1)+L10n.T(", клавиша ")+(i%4+1)+" · "+device.Elements[i].Caption).ToArray();
 bool wasLoading=loading;
 loading=true;
 if(!colorKey.Items.Cast<string>().SequenceEqual(names)){colorKey.Items.Clear();colorKey.Items.AddRange(names);}
 colorKey.SelectedIndex=rgbPhysical;
 loading=wasLoading;int wire=PhysicalWire(rgbPhysical);var rgb=drafts.Rgb.ContainsKey(wire.ToString())?drafts.Rgb[wire.ToString()]:editor.Snapshot.Rgb.Skip(wire*3).Take(3).ToArray();rgbTarget.Text=L10n.T("Клавиша «")+device.Elements[rgbPhysical].Caption+"» · #"+rgb[0].ToString("X2")+rgb[1].ToString("X2")+rgb[2].ToString("X2");rgbPicker.Enabled=topology!=null;}}
}
sealed class KeyColorSwatch:Button {
 public Color ColorValue;
 protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(StudioTheme.Background);using(var brush=new SolidBrush(ColorValue))e.Graphics.FillRectangle(brush,3,3,Width-6,Height-6);using(var pen=new Pen(Focused?StudioTheme.Accent:StudioTheme.Secondary,Focused?2:1))e.Graphics.DrawRectangle(pen,2,2,Width-5,Height-5);}
}
}
