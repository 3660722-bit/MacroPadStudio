using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed class LightingSpeedSlider:Control,IMessageFilter {
 const int Inset=15;
 readonly Timer wheelCommit=new Timer{Interval=110};
 int value=2,wheelDelta;
 bool dragging;
 internal event Action PreviewChanged,Committed;

 internal LightingSpeedSlider(){
  SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|
   ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
  TabStop=true;
  Height=38;
  Margin=new Padding(0,0,0,8);
  Cursor=Cursors.Hand;
  AccessibleName=L10n.T("Скорость анимации");
  AccessibleDescription=L10n.T("Десять ступеней. Используйте стрелки или колесо мыши.");
  wheelCommit.Tick+=delegate{wheelCommit.Stop();Commit();};
 }
 internal int Step {
  get{return value;}
  set{
   int next=Math.Max(0,Math.Min(WaveRenderer.SpeedCount-1,value));
   if(this.value==next)return;
   this.value=next;
   Invalidate();
   AccessibilityNotifyClients(AccessibleEvents.ValueChange,-1);
  }
 }
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Application.AddMessageFilter(this);}
 protected override void OnHandleDestroyed(EventArgs e){Application.RemoveMessageFilter(this);wheelCommit.Stop();base.OnHandleDestroyed(e);}
 protected override void Dispose(bool disposing){base.Dispose(disposing);if(disposing)wheelCommit.Dispose();}
 float TrackWidth {get{return Math.Max(1,Width-Inset*2);}}
 float Position(int index){return Inset+index*TrackWidth/(WaveRenderer.SpeedCount-1);}
 void SelectStep(int index){
  int previous=Step;
  Step=index;
  if(Step!=previous&&PreviewChanged!=null)PreviewChanged();
 }
 void SelectPointer(int x){SelectStep((int)Math.Round((x-Inset)/TrackWidth*(WaveRenderer.SpeedCount-1)));}
 void Commit(){if(Committed!=null)Committed();}
 protected override void OnMouseDown(MouseEventArgs e){
  base.OnMouseDown(e);
  if(e.Button!=MouseButtons.Left)return;
  wheelCommit.Stop();
  Focus();
  dragging=true;
  Capture=true;
  SelectPointer(e.X);
 }
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(dragging)SelectPointer(e.X);}
 protected override void OnMouseUp(MouseEventArgs e){
  base.OnMouseUp(e);
  if(e.Button==MouseButtons.Left&&dragging){SelectPointer(e.X);Capture=false;}
 }
 protected override void OnMouseCaptureChanged(EventArgs e){
  base.OnMouseCaptureChanged(e);
  if(dragging&&!Capture){dragging=false;Commit();}
 }
 public bool PreFilterMessage(ref Message message){
  const int MouseWheel=0x020a;
  var form=FindForm();
  if(message.Msg!=MouseWheel||!Visible||!Enabled||form!=Form.ActiveForm||
     !ClientRectangle.Contains(PointToClient(MousePosition)))return false;
  wheelDelta+=(short)((message.WParam.ToInt64()>>16)&0xffff);
  int ticks=wheelDelta/SystemInformation.MouseWheelScrollDelta;
  wheelDelta%=SystemInformation.MouseWheelScrollDelta;
  if(ticks!=0){
   SelectStep(Step+ticks);
   wheelCommit.Stop();
   wheelCommit.Start();
  }
  return true;
 }
 protected override bool IsInputKey(Keys keyData){
  switch(keyData&Keys.KeyCode){
   case Keys.Left:case Keys.Right:case Keys.Up:case Keys.Down:case Keys.Home:case Keys.End:return true;
   default:return base.IsInputKey(keyData);
  }
 }
 protected override void OnKeyDown(KeyEventArgs e){
  base.OnKeyDown(e);
  int next;
  switch(e.KeyCode){
   case Keys.Left:case Keys.Down:next=Step-1;break;
   case Keys.Right:case Keys.Up:next=Step+1;break;
   case Keys.Home:next=0;break;
   case Keys.End:next=WaveRenderer.SpeedCount-1;break;
   default:return;
  }
  SelectStep(next);
  wheelCommit.Stop();
  wheelCommit.Start();
  e.Handled=true;
 }
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
 protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
 protected override AccessibleObject CreateAccessibilityInstance(){return new SliderAccessibility(this);}
 sealed class SliderAccessibility:ControlAccessibleObject {
  readonly LightingSpeedSlider slider;
  internal SliderAccessibility(LightingSpeedSlider slider):base(slider){this.slider=slider;}
  public override AccessibleRole Role {get{return AccessibleRole.Slider;}}
  public override string Value {
   get{return (slider.Step+1)+L10n.T(" из ")+WaveRenderer.SpeedCount;}
   set{int level;if(int.TryParse(value,out level)&&slider.Enabled){slider.SelectStep(level-1);slider.Commit();}}
  }
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;
  g.SmoothingMode=SmoothingMode.AntiAlias;
  float y=Height/2f-2, x=Position(Step);
  using(var rail=new Pen(Color.FromArgb(125,169,133),2)){
   rail.StartCap=rail.EndCap=LineCap.Round;
   g.DrawLine(rail,Position(0),y,Position(WaveRenderer.SpeedCount-1),y);
  }
  using(var active=new Pen(Color.FromArgb(186,254,170),3)){
   active.StartCap=active.EndCap=LineCap.Round;
   if(Step>0)g.DrawLine(active,Position(0),y,x,y);
  }
  using(var tick=new Pen(Color.FromArgb(139,183,143),1)){
   for(int step=0;step<WaveRenderer.SpeedCount;step++){
    float mark=Position(step);
    g.DrawLine(tick,mark,y+7,mark,y+(step==2?13:11));
   }
  }
  for(int radius=14;radius>6;radius-=2){
   using(var halo=new SolidBrush(Color.FromArgb(12+(14-radius)*4,StudioTheme.Accent)))
    g.FillEllipse(halo,x-radius,y-radius,radius*2,radius*2);
  }
  using(var knob=new LinearGradientBrush(new RectangleF(x-7,y-7,14,14),
   Color.FromArgb(192,255,171),Color.FromArgb(67,203,50),LinearGradientMode.Vertical))
   g.FillEllipse(knob,x-7,y-7,14,14);
  if(Focused)using(var rim=new Pen(Color.FromArgb(205,252,199),1))
   g.DrawEllipse(rim,x-8,y-8,16,16);
 }
}
}
