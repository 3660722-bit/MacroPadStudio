using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed partial class StudioForm {
 QuickPresetTile profileLightingPreview;
 ToolStripDropDown profileLightingMenu;
 string pickerSerial,previewCaption;
 int pickerProfile;
 byte[] profilePreviewFrame;
 static readonly byte[] unknownPaletteFrame=Enumerable.Repeat((byte)60,48).ToArray();
 readonly StudioToolTip profileLightingTip=new StudioToolTip();

 Control BuildProfileLightingPreview(){
  profileLightingPreview=new QuickPresetTile{
   OpensPicker=true,Enabled=false,AccessibleRole=AccessibleRole.ButtonDropDown,
   AccessibleName=L10n.T("Выбрать подсветку профиля")
  };
  profileLightingPreview.Click+=delegate{OpenProfileLightingPicker();};
  profileLightingPreview.PreviewKeyDown+=delegate(object sender,PreviewKeyDownEventArgs e){if(e.KeyCode==Keys.Down)e.IsInputKey=true;};
  profileLightingPreview.KeyDown+=delegate(object sender,KeyEventArgs e){
   if(e.KeyCode==Keys.Down){e.SuppressKeyPress=true;OpenProfileLightingPicker();}
  };
  profileLightingTip.Track(profileLightingPreview);
  profileLightingPreview.VisibleChanged+=delegate{
   if(!profileLightingPreview.Visible&&profileLightingMenu!=null)profileLightingMenu.Close();
  };
  Disposed+=delegate{if(profileLightingMenu!=null)profileLightingMenu.Dispose();profileLightingTip.Dispose();};
  return profileLightingPreview;
 }

 bool PickerProfileIsCurrent(){
  var snap=editor.Snapshot;
  return !waitingForController&&snap!=null&&snap.Profile==pickerProfile&&DeviceIdentity.Matches(snap.Serial,pickerSerial);
 }
 void RefreshProfileLightingPreview(){
  if(profileLightingPreview==null)return;
  if(profileLightingMenu!=null&&(busy||!PickerProfileIsCurrent()))profileLightingMenu.Close();
  if(!profileLightingPreview.Visible)return;
  var snapshot=editor.Snapshot;
  bool connected=!waitingForController&&snapshot!=null&&drafts!=null&&drafts.Profile==snapshot.Profile;
  profileLightingPreview.Enabled=connected&&editor.FirmwareVerified&&!busy;
  if(busy)return;
  profileLightingPreview.SetActive(connected);
  var wave=softwareWave;
  var live=connected&&wave!=null&&wave.Running&&wave.Failure==null?wave.LastChromaFrame:null;
  var native=connected&&wave==null&&ReferenceEquals(snapshot,displayedNative)?sharedScene:null;
  var frame=live??(native==null?null:native.Frame());
  if(frame!=null)profilePreviewFrame=frame.Pixels;
  else if(connected&&wave==null&&ReferenceEquals(snapshot,displayedNative)&&snapshot.Light[2]>0&&snapshot.Light[6]==0&&snapshot.Light[2]!=5){
   // The firmware does not report its built-in palette. Use the gallery's neutral swatch.
   profilePreviewFrame=unknownPaletteFrame;
  }else profilePreviewFrame=null;
  profileLightingPreview.ShowFrame(profilePreviewFrame);
  string name=live!=null?(live.Settings.SourcePreset??live.Settings.Name):native==null?null:native.Name;
  string caption=!connected?L10n.T("Пад отключён"):
   L10n.T("Профиль ")+(snapshot.Profile+1)+" · "+L10n.Caption(name??L10n.T("Текущие настройки"));
  if(ReferenceEquals(profilePreviewFrame,unknownPaletteFrame))caption+=L10n.T(" · палитра не считывается");
  if(previewCaption!=caption){
   previewCaption=caption;
   profileLightingPreview.AccessibleDescription=caption;
   profileLightingTip.SetToolTip(profileLightingPreview,caption+"\r\n"+L10n.T("Выбрать подсветку профиля"));
  }
 }

 void OpenProfileLightingPicker(){
  if(profileLightingMenu!=null){profileLightingMenu.Close();return;}
  if(busy||waitingForController||editor.Snapshot==null||!editor.FirmwareVerified||drafts==null)return;
  pickerProfile=editor.Snapshot.Profile;
  pickerSerial=editor.Snapshot.Serial;
  var work=Screen.FromControl(profileLightingPreview).WorkingArea;
  var anchor=profileLightingPreview.RectangleToScreen(profileLightingPreview.ClientRectangle);
  int inset=LogicalToDeviceUnits(7);
  int side=Math.Min(LogicalToDeviceUnits(64),Math.Min(
   (work.Width-2*inset-20)/QuickPresetStrip.PickerColumns,
   (Math.Max(work.Bottom-anchor.Bottom,anchor.Top-work.Top)-2*inset-36)/QuickPresetStrip.PickerRows));
  side=Math.Max(24,side);
  var grid=new QuickPresetStrip(quickPresets.Catalog.ToArray(),L10n.T("Профиль ")+(pickerProfile+1)){
   Size=QuickPresetStrip.PickerSize(side),PreviewSpeed=quickPresets.PreviewSpeed,Font=Font
  };
  var host=new ToolStripControlHost(grid){AutoSize=false,Size=grid.Size,Margin=Padding.Empty,Padding=Padding.Empty};
  var popup=new ToolStripDropDown{AutoSize=false,Padding=new Padding(inset),Margin=Padding.Empty,
   BackColor=StudioTheme.Background,Renderer=new StudioMenuRenderer(),DropShadowEnabled=true,
   Size=new Size(grid.Width+2*inset,grid.Height+2*inset)};
  popup.Items.Add(host);
  profileLightingMenu=popup;
  grid.Chosen+=async preset=>{
   bool current=PickerProfileIsCurrent()&&!busy&&drafts!=null&&drafts.Profile==pickerProfile;
   popup.Close();
   if(current)await ApplyPreset(preset,true);
  };
  popup.Closed+=delegate{
   profileLightingMenu=null;
   if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)popup.Dispose);else popup.Dispose();
  };
  int x=Math.Max(work.Left,Math.Min(work.Right-popup.Width,anchor.Right-popup.Width));
  int y=anchor.Bottom+popup.Height<=work.Bottom?anchor.Bottom:anchor.Top-popup.Height;
  popup.Show(new Point(x,Math.Max(work.Top,y)));
  grid.RevealActive(quickPresets.ActiveName,()=>profilePreviewFrame);
 }
}
}
