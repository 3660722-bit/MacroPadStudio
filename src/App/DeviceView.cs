using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MacroPadStudio {
static class Drawing {
 public static GraphicsPath Round(RectangleF r,float radius) { var p=new GraphicsPath();float d=radius*2; p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p; }
 public static void Fill(Graphics g,RectangleF r,float radius,Color c) {using(var p=Round(r,radius)) using(var b=new SolidBrush(c))g.FillPath(b,p);}
 public static void Border(Graphics g,RectangleF r,float radius,Color c,float width) {using(var p=Round(r,radius)) using(var pen=new Pen(c,width))g.DrawPath(pen,p);}
}
sealed class DeviceView:Panel {
 const float VisualScale=.828f;
 const float ChassisLeft=8;
 const float ChassisDesignWidth=919;
 const float SmallKnobWidth=145;
 const float SmallKnobStep=150;
 static readonly RectangleF ChassisInnerBounds=new RectangleF(21,18,893,800);
 static readonly RectangleF PortsBounds=new RectangleF(61,39,538,152);
 internal int ChassisWidth {get;private set;}
 int widthLimit=int.MaxValue;
 internal int WidthLimit {
  set {if(widthLimit!=value){widthLimit=value;LayoutSchematic();}}
 }
 internal int MaximumChassisWidth {
  get{return Math.Max(0,Math.Min(ClientSize.Width-LogicalToDeviceUnits(32),(int)(HeightScale*ChassisDesignWidth)));}
 }
 int TopInset {get{return LogicalToDeviceUnits(lightingCaption==null?12:8);}}
 int CaptionHeight {get{return lightingCaption==null?0:2*lightingCaption.Font.Height+LogicalToDeviceUnits(8);}}
 readonly Control presetPreview;
 int PreviewSide {get{return presetPreview==null?0:LogicalToDeviceUnits(74);}}
 int CaptionGap {get{return lightingCaption==null?0:LogicalToDeviceUnits(8);}}
 float HeightScale {get{return (ClientSize.Height-TopInset-Math.Max(CaptionHeight,PreviewSide)-CaptionGap)/850f;}}
 readonly Label lightingCaption;
 public readonly PadElement[] Elements=new PadElement[20]; RectangleF body;
 public DeviceView(Label lightingCaption=null,Control preview=null) {presetPreview=preview;DoubleBuffered=true;BackColor=Color.FromArgb(21,21,21);this.lightingCaption=lightingCaption;for(int i=0;i<20;i++){var e=new PadElement {Number=i<16?i+1:i-15,Knob=i>=16,Disk=i>=18,AccessibleName=i<16?L10n.T("Клавиша ")+(i+1):i<18?L10n.T("Верхний регулятор ")+(i-15):L10n.T("Диск ")+(i-17)};Elements[i]=e;Controls.Add(e);}if(lightingCaption!=null)Controls.Add(lightingCaption);if(preview!=null)Controls.Add(preview);}
 protected override void OnResize(EventArgs e) {base.OnResize(e);LayoutSchematic();}
 void LayoutSchematic(){
  float s=lightingCaption==null
   ?Math.Max(.1f,Math.Min((ClientSize.Width-LogicalToDeviceUnits(32))/935f,HeightScale))*VisualScale
   :Math.Min(MaximumChassisWidth,widthLimit)/ChassisDesignWidth;
  ChassisWidth=(int)Math.Round(ChassisDesignWidth*s);
  float w=935*s,h=850*s;
  int left=lightingCaption==null?(ClientSize.Width-ChassisWidth)/2:LogicalToDeviceUnits(4);
  float x=left-ChassisLeft*s;
  float y=lightingCaption==null?(Height-h)/2:TopInset;
  body=new RectangleF(x,y,w,h);
  if(lightingCaption!=null){
   int captionTop=(int)Math.Ceiling(body.Bottom)+CaptionGap;
   int right=Math.Min(ClientSize.Width,left+ChassisWidth);
   int captionWidth=right;
   if(presetPreview!=null){
    int side=Math.Min(PreviewSide,Math.Max(0,ClientSize.Height-captionTop));
    presetPreview.SetBounds(Math.Max(0,right-side),captionTop,side,side);
    captionWidth=Math.Max(0,presetPreview.Left-LogicalToDeviceUnits(8));
   }
   lightingCaption.SetBounds(0,captionTop,captionWidth,
    Math.Max(0,Math.Min(CaptionHeight,ClientSize.Height-captionTop)));
  }
  float smallKnobsLeft=(PortsBounds.Right+ChassisInnerBounds.Right-SmallKnobWidth-SmallKnobStep)/2;
  for(int i=0;i<20;i++){
   float px,py,pw,ph;
   if(i<16){px=62+(i%4)*132;py=225+(i/4)*143;pw=125;ph=135;}
   else if(i<18){px=smallKnobsLeft+(i-16)*SmallKnobStep;py=35;pw=SmallKnobWidth;ph=184;}
   else{px=602;py=240+(i-18)*280;pw=300;ph=268;}
   Elements[i].Bounds=Rectangle.Round(new RectangleF(x+px*s,y+py*s,pw*s,ph*s));
  }
  Invalidate();
 }
 public void PaintSurface(Graphics g){g.SmoothingMode=SmoothingMode.AntiAlias;using(var b=new SolidBrush(BackColor))g.FillRectangle(b,ClientRectangle);if(body.Width<=0)return;var saved=g.Save();g.TranslateTransform(body.Left,body.Top);g.ScaleTransform(body.Width/935f,body.Height/850f);
  Drawing.Fill(g,new RectangleF(12,17,911,826),57,Color.FromArgb(8,9,11));var chassis=new RectangleF(ChassisLeft,6,ChassisDesignWidth,826);using(var p=Drawing.Round(chassis,53))using(var b=new LinearGradientBrush(chassis,Color.FromArgb(49,51,53),Color.FromArgb(26,28,30),65))g.FillPath(b,p);Drawing.Border(g,chassis,53,Color.FromArgb(93,96,99),2);Drawing.Border(g,ChassisInnerBounds,43,Color.FromArgb(12,14,16),4);
  Drawing.Fill(g,PortsBounds,15,Color.FromArgb(22,24,26));Drawing.Border(g,PortsBounds,15,Color.FromArgb(64,67,70),1);
  for(int i=0;i<3;i++){float x=92+i*79;var slot=new RectangleF(x,65,43,77);Drawing.Fill(g,slot,5,Color.FromArgb(5,8,11));Drawing.Border(g,slot,5,Color.FromArgb(116,120,123),2);Drawing.Fill(g,new RectangleF(x+8,81,11,47),1,Color.FromArgb(29,90,128));}
  Drawing.Fill(g,new RectangleF(330,78,20,59),9,Color.FromArgb(4,7,9));Drawing.Border(g,new RectangleF(331,79,18,57),8,Color.FromArgb(142,146,147),2);
  Drawing.Fill(g,new RectangleF(381,77,178,14),2,Color.FromArgb(5,7,8));Drawing.Border(g,new RectangleF(380,76,180,16),2,Color.FromArgb(105,107,104),1);Drawing.Fill(g,new RectangleF(414,111,110,7),2,Color.FromArgb(8,10,11));
  Color glow=Elements[0].Lighting;if(glow.A!=0){for(int n=12;n>=1;n--)Drawing.Fill(g,new RectangleF(65,198-n/2f,526,9+n),4,Color.FromArgb(6,glow));Drawing.Fill(g,new RectangleF(68,199,520,5),2,Color.FromArgb(140,glow));}
  g.Restore(saved);}
 protected override void OnPaint(PaintEventArgs e){PaintSurface(e.Graphics);base.OnPaint(e);}
}
sealed class PadElement:Button {
 public bool Knob,Disk,Selected;public int Number,ActionPart,SelectedPart;public Color Accent=Color.FromArgb(118,100,231),Lighting=Color.Transparent;public string Caption="",LeftCaption="A",RightCaption="B",SelectionPrompt=L10n.T("НАЖМИТЕ");bool hover,down;
 int pressedPart=-1;
 bool releasingMouse;
 public PadElement(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;UseVisualStyleBackColor=false;}
 protected override void OnPaintBackground(PaintEventArgs e){var surface=Parent as DeviceView;if(surface==null){base.OnPaintBackground(e);return;}var state=e.Graphics.Save();e.Graphics.TranslateTransform(-Left,-Top);surface.PaintSurface(e.Graphics);e.Graphics.Restore(state);}
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}protected override void OnMouseLeave(EventArgs e){hover=false;down=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnMouseDown(MouseEventArgs e){
  if(e.Button==MouseButtons.Left){
   pressedPart=PartAt(e.Location);
   down=pressedPart>=0;
  }
  Invalidate();
  base.OnMouseDown(e);
 }
 protected override void OnMouseMove(MouseEventArgs e){
  if(Knob)Cursor=PartAt(e.Location)>=0?Cursors.Hand:Cursors.Default;
  base.OnMouseMove(e);
 }
 protected override void OnClick(EventArgs e){
  if(Knob&&releasingMouse){
   if(pressedPart<0)return;
   ActionPart=pressedPart;
  }else ActionPart=Knob?SelectedPart:0;
  base.OnClick(e);
 }
 protected override void OnMouseUp(MouseEventArgs e){
  down=false;
  Invalidate();
  releasingMouse=e.Button==MouseButtons.Left;
  if(releasingMouse&&PartAt(e.Location)!=pressedPart)pressedPart=-1;
  try{base.OnMouseUp(e);}
  finally{releasingMouse=false;pressedPart=-1;}
 }
 protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
 float KnobWidth {get{return Disk?375f:207f;}}
 float KnobScale {get{return Math.Min(Width/KnobWidth,Height/(Disk?335f:260f));}}
 float KnobCenterY {get{return Disk?163:122;}}
 RectangleF PressBounds {
  get{
   float size=Disk?64:62;
   return new RectangleF((KnobWidth-size)/2,KnobCenterY-size/2,size,size);
  }
 }
 RectangleF TurnBounds(int part){
  float inset=Disk?35:2;
  float width=Disk?140:96;
  float left=part==1?inset:KnobWidth-inset-width;
  return new RectangleF(left,Disk?13:18,width,Disk?90:62);
 }
 int PartAt(Point location){
  if(!Knob)return 0;
  if(KnobScale<=0)return -1;
  var point=new PointF(location.X/KnobScale,location.Y/KnobScale);
  if(TurnBounds(1).Contains(point))return 1;
  if(TurnBounds(2).Contains(point))return 2;
  return PressBounds.Contains(point)?0:-1;
 }
 void DrawKeyLegend(Graphics graphics,RectangleF face,bool hasPrompt){
  string text=string.IsNullOrWhiteSpace(Caption)?Number.ToString("00"):Caption;
  // Only split combination separators. A literal key such as “Num +” stays on one line.
  var lines=text.Split(new[]{" + "},StringSplitOptions.None);
  var bounds=new RectangleF(face.Left+4,face.Top+2,face.Width-8,face.Height-(hasPrompt?18:4));
  float lineHeight=Math.Min(27,bounds.Height/lines.Length);
  float fontSize=Math.Min(lines.Length==1?24:18,lineHeight-2);
  using(var format=new StringFormat(StringFormat.GenericTypographic){
   Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,
   Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap
  })
  using(var ink=new SolidBrush(Color.FromArgb(240,239,246))){
   float widest=0;
   using(var measureFont=new Font("Segoe UI",fontSize,FontStyle.Bold,GraphicsUnit.Pixel))
    foreach(string line in lines)widest=Math.Max(widest,graphics.MeasureString(line,measureFont,PointF.Empty,format).Width);
   if(widest>bounds.Width)fontSize=Math.Max(6,fontSize*bounds.Width/widest);
   using(var font=new Font("Segoe UI",fontSize,FontStyle.Bold,GraphicsUnit.Pixel)){
    float top=bounds.Top+(bounds.Height-lines.Length*lineHeight)/2;
    foreach(string line in lines){
     var row=new RectangleF(bounds.Left,top,bounds.Width,lineHeight);
     graphics.DrawString(line,font,ink,row,format);
     top+=lineHeight;
    }
   }
  }
 }
 protected override void OnPaint(PaintEventArgs e){OnPaintBackground(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float s=Knob?KnobScale:Math.Min(Width,Height)/80f;if(s<=0)return;g.ScaleTransform(s,s);Color accent=Accent;bool active=Selected;
  if(!Knob){Drawing.Fill(g,new RectangleF(1,3,77,76),10,Color.FromArgb(30,31,36));using(var shoulder=new LinearGradientBrush(new RectangleF(4,4,71,69),Color.FromArgb(72,75,79),Color.FromArgb(17,19,22),65))g.FillPolygon(shoulder,new[]{new PointF(13,6),new PointF(66,6),new PointF(76,75),new PointF(3,75)});
   var face=new RectangleF(9,6+(down?3:0),61,58);using(var p=Drawing.Round(face,6))using(var b=new LinearGradientBrush(face,active?Color.FromArgb(49,68,44):hover?Color.FromArgb(72,74,82):Color.FromArgb(61,63,70),Color.FromArgb(34,35,42),80))g.FillPath(b,p);
   Drawing.Border(g,face,6,active?accent:Color.FromArgb(103,104,113),active?2:1);
   if(Lighting.A!=0){Drawing.Border(g,new RectangleF(2,4,75,73),9,Color.FromArgb(45,Lighting),7);Drawing.Fill(g,face,6,Color.FromArgb(45,Lighting));Drawing.Border(g,new RectangleF(2,4,75,73),9,Color.FromArgb(220,Lighting),2);Drawing.Fill(g,new RectangleF(15,67,48,5),2,Lighting);}
   string caption=Selected?SelectionPrompt:"";
   DrawKeyLegend(g,face,caption.Length>0);using(var f=new Font("Segoe UI",6.5f,FontStyle.Bold))using(var b=new SolidBrush(Color.FromArgb(173,175,187)))using(var fmt=new StringFormat {Alignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(caption,f,b,new RectangleF(10,47+(down?3:0),59,15),fmt);
  }else{
   float cx=KnobWidth/2,cy=KnobCenterY,r=Disk?120:78;
   using(var b=new SolidBrush(Color.FromArgb(12,13,15)))g.FillEllipse(b,cx-r-3,cy-r+1,(r+3)*2,(r+3)*2);
   var metal=new RectangleF(cx-r,cy-r,r*2,r*2);using(var brush=new LinearGradientBrush(metal,Color.FromArgb(110,115,123),Color.FromArgb(28,31,36),45))g.FillEllipse(brush,metal);
   for(int n=0;n<(Disk?64:48);n++){double angle=n*Math.PI*2/(Disk?64:48);using(var pen=new Pen(n%2==0?Color.FromArgb(32,35,40):Color.FromArgb(142,146,154),1))g.DrawLine(pen,cx+(float)Math.Cos(angle)*(r-4),cy+(float)Math.Sin(angle)*(r-4),cx+(float)Math.Cos(angle)*(r-1),cy+(float)Math.Sin(angle)*(r-1));}
   var top=new RectangleF(cx-r+5,cy-r+5,(r-5)*2,(r-5)*2);using(var brush=new LinearGradientBrush(top,Color.FromArgb(65,69,77),Color.FromArgb(29,32,38),70))g.FillEllipse(brush,top);using(var pen=new Pen(Color.FromArgb(95,100,111),1))g.DrawEllipse(pen,top);
   if(Disk){foreach(float radius in new[]{r-7,r-10})using(var pen=new Pen(Color.FromArgb(44,48,56),1))g.DrawEllipse(pen,cx-radius,cy-radius,radius*2,radius*2);var center=new RectangleF(cx-44,cy-44,88,88);using(var brush=new LinearGradientBrush(center,Color.FromArgb(51,57,66),Color.FromArgb(19,22,27),90))g.FillEllipse(brush,center);using(var pen=new Pen(active&&SelectedPart==0?accent:Color.FromArgb(113,120,134),1.5f))g.DrawEllipse(pen,center);}
   else {using(var pen=new Pen(active&&SelectedPart==0?accent:Color.FromArgb(208,214,224),3)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;g.DrawLine(pen,cx,cy-r+12,cx,cy-r+29);}}
   if(active&&SelectedPart==0)using(var pen=new Pen(accent,2))g.DrawEllipse(pen,cx-r-4,cy-r-4,(r+4)*2,(r+4)*2);
   if(Disk){for(int n=0;n<24;n++){double a=n*Math.PI/12;using(var tick=new Pen(Color.FromArgb(145,149,151),1.5f))g.DrawLine(tick,cx+(float)Math.Sin(a)*(r-20),cy-(float)Math.Cos(a)*(r-20),cx+(float)Math.Sin(a)*(r-26),cy-(float)Math.Cos(a)*(r-26));}}
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   for(int part=1;part<=2;part++){
    bool highlighted=(active&&SelectedPart==part)||(down&&pressedPart==part);
    g.DrawImage(RasterArrows.Get(part==2,highlighted),TurnBounds(part));
   }
   bool pressHighlighted=(active&&SelectedPart==0)||(down&&pressedPart==0);
   g.DrawImage(RasterArrows.Press(pressHighlighted),PressBounds);

  }
 }
}
}
