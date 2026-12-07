using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MacroPadStudio {
static class StudioTheme {
 public static readonly Color Background=Color.FromArgb(21,21,21),Panel=Color.FromArgb(32,32,32),Card=Color.FromArgb(41,41,41),Input=Color.FromArgb(52,52,52),Border=Color.FromArgb(65,65,65),Text=Color.FromArgb(241,241,241),Secondary=Color.FromArgb(167,167,167),Accent=Color.FromArgb(68,214,44),Draft=Color.FromArgb(242,189,96);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int attribute,ref int value,int size);
 public static void Apply(Control root){bool neon=StudioNeon.UsesTheme(root),inspector=StudioNeon.InInspector(root);root.ForeColor=Text;if(root is Form){root.BackColor=Background;int dark=1;DwmSetWindowAttribute(root.Handle,20,ref dark,4);int caption=0x151515,text=0xf1f1f1;DwmSetWindowAttribute(root.Handle,35,ref caption,4);DwmSetWindowAttribute(root.Handle,36,ref text,4);}else if(root is TabPage||root is TableLayoutPanel||root is FlowLayoutPanel)root.BackColor=Background;else if(root is Panel)root.BackColor=Panel;
  if(inspector&&root is Panel)root.BackColor=Background;
  if(root is StudioNeonCard)root.BackColor=root.Parent==null?Background:root.Parent.BackColor;
  var label=root as Label;if(label!=null){label.BackColor=Color.Transparent;label.ForeColor=label.Font.Bold?Text:Secondary;if(neon&&Equals(label.Tag,"neon-heading"))label.ForeColor=StudioNeon.SoftAccent;else if(neon&&Equals(label.Tag,"neon-value"))label.ForeColor=Text;}
  var button=root as Button;if(button!=null&&!(button is PadElement)&&!(button is StudioNavButton)){StyleButton(button);button.EnabledChanged+=delegate{StyleButton(button);};}
  if(root is ComboBox||root is NumericUpDown||root is TextBox){root.BackColor=neon?StudioNeon.Field:Input;root.ForeColor=Text;}
  var combo=root as ComboBox;if(combo!=null){combo.FlatStyle=FlatStyle.Flat;combo.DrawMode=DrawMode.OwnerDrawFixed;combo.ItemHeight=32;combo.DropDownHeight=260;
   if(inspector)combo.Margin=new Padding(0,4,0,13);
   if(neon)StudioNeonPopup.Attach(combo);
   combo.DrawItem+=delegate(object sender,DrawItemEventArgs e){
    bool selected=(e.State&DrawItemState.Selected)!=0;
    Color fill=selected?Color.FromArgb(38,60,34):neon?StudioNeon.Field:Input;
    using(var b=new SolidBrush(fill))e.Graphics.FillRectangle(b,e.Bounds);
    string itemText=e.Index>=0?combo.Items[e.Index].ToString():combo.Text;
    var textBounds=e.Bounds;
    if(neon){
     if(selected&&e.Index>=0)using(var b=new SolidBrush(Accent))e.Graphics.FillRectangle(b,e.Bounds.X,e.Bounds.Y+4,2,e.Bounds.Height-8);
     textBounds.Inflate(-8,0);
    }
    TextRenderer.DrawText(e.Graphics,itemText,combo.Font,textBounds,Text,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
   };}
  var check=root as CheckBox;if(check!=null){check.FlatStyle=FlatStyle.Flat;check.FlatAppearance.BorderColor=neon?StudioNeon.Outline:Border;check.FlatAppearance.CheckedBackColor=Accent;check.BackColor=Background;}
  var grid=root as DataGridView;if(grid!=null){grid.BackgroundColor=neon?StudioNeon.Surface:Panel;grid.GridColor=neon?Color.FromArgb(50,68,50):Border;grid.EnableHeadersVisualStyles=false;grid.BorderStyle=BorderStyle.None;grid.RowHeadersVisible=false;grid.ColumnHeadersHeight=40;grid.ColumnHeadersDefaultCellStyle.BackColor=neon?StudioNeon.Field:Card;grid.ColumnHeadersDefaultCellStyle.ForeColor=neon?StudioNeon.SoftAccent:Text;grid.DefaultCellStyle.BackColor=neon?StudioNeon.Surface:Panel;grid.DefaultCellStyle.ForeColor=Text;grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(38,60,34);grid.DefaultCellStyle.SelectionForeColor=Text;grid.RowTemplate.Height=38;grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;grid.ColumnHeadersDefaultCellStyle.Font=new Font("Segoe UI",9,FontStyle.Bold);foreach(DataGridViewColumn column in grid.Columns){var comboColumn=column as DataGridViewComboBoxColumn;if(comboColumn!=null){comboColumn.FlatStyle=FlatStyle.Flat;comboColumn.DisplayStyle=DataGridViewComboBoxDisplayStyle.Nothing;}}grid.EditingControlShowing+=delegate(object sender,DataGridViewEditingControlShowingEventArgs e){e.Control.BackColor=neon?StudioNeon.Field:Input;e.Control.ForeColor=Text;var list=e.Control as ComboBox;if(list!=null&&neon){list.FlatStyle=FlatStyle.Flat;StudioNeonPopup.Attach(list);}};}
  var tab=root as TabControl;if(tab!=null&&!(tab is StudioTabs)){tab.DrawMode=TabDrawMode.OwnerDrawFixed;tab.ItemSize=new Size(150,38);tab.DrawItem+=delegate(object sender,DrawItemEventArgs e){bool selected=e.Index==tab.SelectedIndex;using(var b=new SolidBrush(Background))e.Graphics.FillRectangle(b,e.Bounds);TextRenderer.DrawText(e.Graphics,tab.TabPages[e.Index].Text,tab.Font,e.Bounds,selected?Accent:Secondary,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);if(selected)using(var p=new Pen(Accent,3))e.Graphics.DrawLine(p,e.Bounds.Left+10,e.Bounds.Bottom-2,e.Bounds.Right-10,e.Bounds.Bottom-2);};}
  var device=root as DeviceView;if(device!=null){device.BackColor=Background;foreach(var element in device.Elements)element.Accent=Accent;return;}
  foreach(Control child in root.Controls)Apply(child);if(root.Tag as string=="canvas")root.BackColor=Background;if(root.Tag as string=="card")root.BackColor=Panel;if(root.Tag as string=="sidebar")root.BackColor=Color.FromArgb(17,17,17);
 }
 public static void Restyle(Button b){StyleButton(b);}
 static void StyleButton(Button button){bool primary=button.Tag as string=="primary";button.BackColor=primary&&button.Enabled?Accent:Input;button.ForeColor=primary&&button.Enabled?Color.Black:button.Enabled?Text:Secondary;button.FlatStyle=FlatStyle.Flat;button.FlatAppearance.BorderColor=primary&&button.Enabled?Accent:Border;button.FlatAppearance.BorderSize=0;button.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(94,231,69):Color.FromArgb(63,63,63);}
}
sealed class StudioToolTip:ToolTip {
 bool disposed;
 public StudioToolTip(){InitialDelay=400;UseAnimation=false;UseFading=false;}
 public void Track(Control control){
  control.MouseEnter+=delegate{if(!disposed)Active=true;};
  control.MouseLeave+=delegate{if(!disposed)Active=false;};
 }
 protected override void Dispose(bool disposing){
  if(disposing)disposed=true;
  base.Dispose(disposing);
 }
}
sealed class StudioTabs:TabControl {
 public StudioTabs(){Appearance=TabAppearance.FlatButtons;SizeMode=TabSizeMode.Fixed;ItemSize=new Size(1,1);}
 public override Rectangle DisplayRectangle {get{return new Rectangle(0,0,ClientSize.Width,ClientSize.Height);}}
 protected override void WndProc(ref Message m){if(m.Msg==0x1328){m.Result=(IntPtr)1;return;}base.WndProc(ref m);}
}
sealed class StudioNavButton:Button {
 public bool Selected;public int Symbol;
 public StudioNavButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;TabStop=true;}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.Clear(Color.FromArgb(17,17,17));if(Selected){Drawing.Fill(g,new RectangleF(0,0,Width-2,Height-2),8,Color.FromArgb(34,44,31));Drawing.Fill(g,new RectangleF(0,10,3,Height-22),1,StudioTheme.Accent);}var ink=Selected?StudioTheme.Accent:StudioTheme.Secondary;using(var pen=new Pen(ink,1.5f)){float x=17,y=16;if(Symbol==0){for(int r=0;r<2;r++)for(int c=0;c<2;c++)g.DrawRectangle(pen,x+c*8,y+r*8,5,5);}else if(Symbol==1){g.DrawEllipse(pen,x,y,15,15);g.DrawLine(pen,x+7,y-4,x+7,y-1);g.DrawLine(pen,x+7,y+18,x+7,y+21);}else if(Symbol==2){g.DrawLine(pen,x,y,x+14,y);g.DrawLine(pen,x,y+7,x+10,y+7);g.DrawLine(pen,x,y+14,x+14,y+14);}else if(Symbol==3){g.DrawRectangle(pen,x,y,15,15);g.DrawLine(pen,x+4,y+5,x+11,y+5);g.DrawLine(pen,x+4,y+10,x+11,y+10);}else{g.DrawEllipse(pen,x,y,6,6);g.DrawEllipse(pen,x+11,y+11,6,6);g.DrawLine(pen,x+5,y+5,x+12,y+12);}}TextRenderer.DrawText(g,Text,Font,new Rectangle(46,0,Width-48,Height),Selected?StudioTheme.Text:StudioTheme.Secondary,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);}
}
sealed class StudioButton:Button {
 bool hover,pressed,selectedAccent;
 public bool SelectedAccent {get{return selectedAccent;}set{if(value!=selectedAccent){selectedAccent=value;Invalidate();}}}
 public override Size GetPreferredSize(Size proposedSize){var textSize=TextRenderer.MeasureText(Text,Font);return new Size(Math.Max(MinimumSize.Width,textSize.Width+32),Math.Max(40,textSize.Height+18));}

 public StudioButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);MinimumSize=new Size(38,38);}
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}protected override void OnMouseLeave(EventArgs e){hover=pressed=false;Invalidate();base.OnMouseLeave(e);}protected override void OnMouseDown(MouseEventArgs e){pressed=true;Invalidate();base.OnMouseDown(e);}protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;
  if(StudioNeon.UsesTheme(this)){
   bool primary=Equals(Tag,"primary");
   StudioNeon.PaintControl(g,ClientSize,Parent.BackColor,Enabled,hover||Focused||SelectedAccent,primary,pressed);
   if(Image!=null){g.DrawImage(Image,(Width-20)/2,(Height-20)/2,20,20);return;}
   var ink=!Enabled?Color.FromArgb(134,145,135):primary?Color.FromArgb(14,27,15):SelectedAccent?StudioNeon.SoftAccent:StudioTheme.Text;
   TextRenderer.DrawText(g,Text,Font,new Rectangle(8,0,Width-16,Height),ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
   return;
  }
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.Clear(Parent==null?StudioTheme.Background:Parent.BackColor);Color fill=!Enabled?Color.FromArgb(35,35,35):pressed?ControlPaint.Dark(BackColor):hover?ControlPaint.Light(BackColor,.15f):BackColor;Drawing.Fill(g,new RectangleF(0,0,Width-1,Height-1),7,fill);if(Focused)Drawing.Border(g,new RectangleF(1,1,Width-3,Height-3),6,StudioTheme.Accent,1);if(Image!=null){g.DrawImage(Image,(Width-20)/2,(Height-20)/2,20,20);return;}TextRenderer.DrawText(g,Text,Font,new Rectangle(9,3,Width-18,Height-6),Enabled?ForeColor:Color.FromArgb(125,125,125),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);}
}
sealed class StudioComboBox:ComboBox {
 [StructLayout(LayoutKind.Sequential)]
 struct PaintState {
  public IntPtr Dc;
  public int Erase,Left,Top,Right,Bottom,Restore,IncUpdate;
  public int Reserved0,Reserved1,Reserved2,Reserved3,Reserved4,Reserved5,Reserved6,Reserved7;
 }
 [DllImport("user32.dll")]static extern IntPtr BeginPaint(IntPtr hwnd,out PaintState paint);
 [DllImport("user32.dll")]static extern bool EndPaint(IntPtr hwnd,ref PaintState paint);
 bool hover;
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnDropDown(EventArgs e){Invalidate();base.OnDropDown(e);}
 protected override void OnDropDownClosed(EventArgs e){Invalidate();base.OnDropDownClosed(e);}
 protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
 protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
 protected override void WndProc(ref Message m){
  bool neon=StudioNeon.UsesTheme(this);
  if(neon&&IsHandleCreated&&DropDownStyle==ComboBoxStyle.DropDownList&&(m.Msg==0x000f||m.Msg==0x0318)){
   if(m.Msg==0x0318){
    if(m.WParam!=IntPtr.Zero)using(var g=Graphics.FromHdc(m.WParam))PaintNeon(g);
   }else{
    PaintState paint;
    var dc=BeginPaint(Handle,out paint);
    try{if(dc!=IntPtr.Zero)using(var g=Graphics.FromHdc(dc))PaintNeon(g);}
    finally{EndPaint(Handle,ref paint);}
   }
   return;
  }
  base.WndProc(ref m);if(m.Msg==15&&IsHandleCreated){using(var g=Graphics.FromHwnd(Handle)){
  if(neon){PaintNeon(g);return;}
  using(var b=new SolidBrush(StudioTheme.Input))g.FillRectangle(b,Width-20,1,19,Height-2);using(var p=new Pen(StudioTheme.Secondary,1.5f))g.DrawLines(p,new[]{new Point(Width-14,Height/2-2),new Point(Width-10,Height/2+2),new Point(Width-6,Height/2-2)});using(var p=new Pen(Focused?StudioTheme.Accent:StudioTheme.Border))g.DrawRectangle(p,0,0,Width-1,Height-1);}}}
 void PaintNeon(Graphics g){
  bool highlighted=hover||Focused||DroppedDown;
  StudioNeon.PaintControl(g,ClientSize,Parent.BackColor,Enabled,highlighted,false,false);
  var ink=Enabled?StudioTheme.Text:StudioTheme.Secondary;
  if(DropDownStyle==ComboBoxStyle.DropDownList)TextRenderer.DrawText(g,Text,Font,new Rectangle(11,0,Width-43,Height-1),ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
  using(var separator=new Pen(StudioNeon.Outline))g.DrawLine(separator,Width-30,8,Width-30,Height-10);
  using(var pen=new Pen(Enabled?StudioNeon.SoftAccent:StudioTheme.Secondary,1.6f)){
   pen.StartCap=pen.EndCap=System.Drawing.Drawing2D.LineCap.Round;
   pen.LineJoin=System.Drawing.Drawing2D.LineJoin.Round;
   int direction=DroppedDown?-1:1,y=Height/2;
   g.DrawLines(pen,new[]{new Point(Width-21,y-2*direction),new Point(Width-16,y+2*direction),new Point(Width-11,y-2*direction)});
  }
 }
}
sealed class StudioTimeline:DataGridView {
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;if(StudioNeon.UsesTheme(this)&&Width>2&&Height>2)using(var stroke=new Pen(StudioNeon.Outline))g.DrawRectangle(stroke,0,0,Width-1,Height-1);if(Rows.Count!=0)return;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;float cx=Width/2f,cy=ColumnHeadersHeight+(Height-ColumnHeadersHeight)/2f-30;Drawing.Fill(g,new RectangleF(cx-33,cy-47,66,47),9,Color.FromArgb(44,47,43));using(var p=new Pen(StudioTheme.Accent,1.5f)){for(int row=0;row<2;row++)for(int col=0;col<4;col++)g.DrawRectangle(p,cx-22+col*12,cy-36+row*11,7,6);g.DrawLine(p,cx-19,cy-11,cx+20,cy-11);}using(var title=new Font("Segoe UI",15,FontStyle.Bold))TextRenderer.DrawText(g,L10n.T("Макрос пока пуст"),title,new Rectangle(20,(int)cy+19,Width-40,36),StudioTheme.Text,TextFormatFlags.HorizontalCenter);using(var hint=new Font("Segoe UI",10))TextRenderer.DrawText(g,L10n.T("Начните запись или добавьте клавишу из списка выше"),hint,new Rectangle(20,(int)cy+57,Width-40,48),StudioTheme.Secondary,TextFormatFlags.HorizontalCenter|TextFormatFlags.WordBreak);}
}

sealed class StudioModifierToggle:CheckBox {
 bool hover;
 public StudioModifierToggle(){
  SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
  AutoSize=false;
  Appearance=Appearance.Button;
  Cursor=Cursors.Hand;
 }
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
 protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
 protected override void OnCheckedChanged(EventArgs e){base.OnCheckedChanged(e);Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  var background=Parent==null?StudioTheme.Background:Parent.BackColor;
  StudioNeon.PaintControl(e.Graphics,ClientSize,background,Enabled,hover||Focused,Checked,false);
  var ink=!Enabled?StudioTheme.Secondary:Checked?Color.FromArgb(14,27,15):StudioTheme.Text;
  TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,ink,
   TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
 }
}

sealed class StudioActionRadio:RadioButton {
 public StudioActionRadio(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);AutoSize=false;Size=new Size(94,38);Font=new Font("Segoe UI",9);Margin=new Padding(0,0,4,0);Cursor=Cursors.Hand;Appearance=Appearance.Button;FlatStyle=FlatStyle.Flat;}
 bool hover;
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnCheckedChanged(EventArgs e){base.OnCheckedChanged(e);Invalidate();}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;
  if(StudioNeon.UsesTheme(this)){
   StudioNeon.PaintControl(g,ClientSize,Parent.BackColor,Enabled,Checked||hover||Focused,false,false);
   TextRenderer.DrawText(g,Text,Font,ClientRectangle,Checked?StudioNeon.SoftAccent:StudioTheme.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
   return;
  }
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.Clear(Parent==null?StudioTheme.Background:Parent.BackColor);Drawing.Fill(g,new RectangleF(0,0,Width-1,Height-1),6,Checked?Color.FromArgb(38,60,34):StudioTheme.Input);if(Checked)Drawing.Border(g,new RectangleF(1,1,Width-3,Height-3),5,StudioTheme.Accent,1);TextRenderer.DrawText(g,Text,Font,ClientRectangle,Checked?StudioTheme.Accent:StudioTheme.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);}
}

}
