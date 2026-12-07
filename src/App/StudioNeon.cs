using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MacroPadStudio {
static class StudioNeon {
 internal static readonly Color Surface=Color.FromArgb(22,27,23);
 internal static readonly Color Field=Color.FromArgb(24,35,26);
 internal static readonly Color Outline=Color.FromArgb(60,102,58);
 internal static readonly Color SoftAccent=Color.FromArgb(146,232,127);

 internal static bool UsesTheme(Control control){
  for(var parent=control.Parent;parent!=null;parent=parent.Parent)
   if(parent is TabPage||Equals(parent.Tag,"neon-header"))return true;
  return false;
 }

 internal static bool InInspector(Control control){
  for(var parent=control.Parent;parent!=null;parent=parent.Parent)
   if(parent is StudioInspectorLayout)return true;
  return false;
 }

 internal static void PaintFrame(Graphics g,Size size,bool highlighted){
  if(size.Width<12||size.Height<12)return;
  g.SmoothingMode=SmoothingMode.AntiAlias;
  var glow=highlighted?Color.FromArgb(80,StudioTheme.Accent):Color.FromArgb(44,75,42);
  Drawing.Border(g,new RectangleF(2,2,size.Width-5,size.Height-5),13,glow,2);
  var body=new RectangleF(4,4,size.Width-9,size.Height-9);
  Drawing.Fill(g,body,11,Surface);
  Drawing.Border(g,body,11,highlighted?StudioTheme.Accent:Outline,1);
  if(highlighted)Drawing.Fill(g,new RectangleF(3,19,3,28),1.5f,StudioTheme.Accent);
 }

 internal static void PaintControl(Graphics g,Size size,Color background,bool enabled,bool highlighted,bool primary,bool pressed){
  g.Clear(background);
  if(size.Width<8||size.Height<8)return;
  g.SmoothingMode=SmoothingMode.AntiAlias;
  var body=new RectangleF(2,2,size.Width-5,size.Height-5);
  Color fill=enabled?Field:Surface;
  if(enabled&&primary)fill=highlighted?SoftAccent:StudioTheme.Accent;
  else if(enabled&&highlighted)fill=Color.FromArgb(31,53,29);
  if(enabled&&pressed)fill=ControlPaint.Dark(fill,.12f);
  if(enabled&&(highlighted||primary))
   Drawing.Border(g,new RectangleF(1,1,size.Width-3,size.Height-3),8,Color.FromArgb(50,StudioTheme.Accent),2);
  Drawing.Fill(g,body,7,fill);
  Drawing.Border(g,body,7,enabled?(highlighted||primary?StudioTheme.Accent:Outline):Color.FromArgb(53,66,54),1);
 }
}

sealed class StudioInspectorLayout:TableLayoutPanel {
 public StudioInspectorLayout(){SetStyle(ControlStyles.OptimizedDoubleBuffer,true);}
}

sealed class StudioNeonCard:Panel {
 bool active;
 public bool Active {get{return active;}set{if(active!=value){active=value;Invalidate();}}}
 public StudioNeonCard(){SetStyle(ControlStyles.OptimizedDoubleBuffer,true);}
 protected override void OnPaintBackground(PaintEventArgs e){base.OnPaintBackground(e);StudioNeon.PaintFrame(e.Graphics,ClientSize,Active);}
}
}
