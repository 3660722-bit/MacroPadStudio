using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed class StudioNeonPopup:NativeWindow {
 static readonly ConditionalWeakTable<ComboBox,StudioNeonPopup> popups=new ConditionalWeakTable<ComboBox,StudioNeonPopup>();
 const int Paint=0x000f, NonClientPaint=0x0085, NonClientActivate=0x0086, WindowPositionChanged=0x0047;

 [StructLayout(LayoutKind.Sequential)]
 struct NativeRect {public int Left,Top,Right,Bottom;}

 [StructLayout(LayoutKind.Sequential)]
 struct ComboBoxInfo {
  public int Size;
  public NativeRect Item,Button;
  public int ButtonState;
  public IntPtr Combo,Edit,List;
 }

 [DllImport("user32.dll")]static extern bool GetComboBoxInfo(IntPtr combo,ref ComboBoxInfo info);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr window,out NativeRect bounds);
 [DllImport("user32.dll")]static extern IntPtr GetWindowDC(IntPtr window);
 [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr window,IntPtr dc);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);

 internal static void Attach(ComboBox combo){popups.GetValue(combo,control=>new StudioNeonPopup(control));}

 StudioNeonPopup(ComboBox combo){
  combo.DropDown+=delegate{Bind(combo);};
  combo.HandleDestroyed+=delegate{if(Handle!=IntPtr.Zero)ReleaseHandle();};
 }

 void Bind(ComboBox combo){
  var info=new ComboBoxInfo{Size=Marshal.SizeOf(typeof(ComboBoxInfo))};
  if(!GetComboBoxInfo(combo.Handle,ref info)||info.List==IntPtr.Zero)return;
  if(Handle!=info.List){
   if(Handle!=IntPtr.Zero)ReleaseHandle();
   AssignHandle(info.List);
  }
  PaintBorder();
 }

 protected override void WndProc(ref Message m){
  base.WndProc(ref m);
  if(m.Msg==Paint||m.Msg==NonClientPaint||m.Msg==NonClientActivate||m.Msg==WindowPositionChanged)PaintBorder();
 }

 void PaintBorder(){
  IntPtr window=Handle;
  NativeRect rect;
  if(window==IntPtr.Zero||!IsWindowVisible(window)||!GetWindowRect(window,out rect))return;
  int width=rect.Right-rect.Left,height=rect.Bottom-rect.Top;
  if(width<4||height<4)return;
  IntPtr dc=GetWindowDC(window);
  if(dc==IntPtr.Zero)return;
  try{
   using(var g=Graphics.FromHdc(dc))
   using(var edge=new Pen(StudioTheme.Accent))
   using(var inner=new Pen(StudioNeon.Outline)){
    g.DrawRectangle(edge,0,0,width-1,height-1);
    g.DrawRectangle(inner,1,1,width-3,height-3);
   }
  }finally{ReleaseDC(window,dc);}
 }
}

sealed class StudioMenuRenderer:ToolStripProfessionalRenderer {
 public StudioMenuRenderer(){RoundedEdges=false;}
 protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(StudioNeon.Surface);}
 protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
  using(var edge=new Pen(StudioNeon.Outline))e.Graphics.DrawRectangle(edge,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
 }
 protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
  if(!e.Item.Selected||!e.Item.Enabled)return;
  var area=new Rectangle(3,0,e.Item.Width-6,e.Item.Height);
  using(var fill=new SolidBrush(Color.FromArgb(38,60,34)))e.Graphics.FillRectangle(fill,area);
  using(var accent=new SolidBrush(StudioTheme.Accent))e.Graphics.FillRectangle(accent,area.Left,3,2,area.Height-6);
 }
 protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
  e.TextColor=!e.Item.Enabled?StudioTheme.Secondary:e.Item.Selected?StudioNeon.SoftAccent:StudioTheme.Text;
  base.OnRenderItemText(e);
 }
}
}
