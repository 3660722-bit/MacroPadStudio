using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed class QuickPresetStrip:Panel {
 static readonly string[] Featured={
  "Бегущая волна","Змейка","Диагональная волна","Случайные огоньки",
  "Круги от центра","Спираль","Северное сияние","Киберпанк"
 };
 static readonly string[] NextSet={
  "Плазменная туманность","Лавовая плазма","Звёзды","Молнии",
  "Спираль 2","Космический вихрь","Неоновый дождь","Голограмма",
  "Радар","Шахматный пульс","Встречные кометы","Маяки","Капли дождя","Неоновые створки","Блоки аркады",
  OrbitLights.PresetName,"Циклоп","Краб","Летучая мышь","Робот-маяк","Лягушка","Пиксельный портал","Игральный кубик"
 };
 const int Columns=6, Rows=7;
 internal const int PickerColumns=4,PickerRows=6;
 readonly int columns,visibleRows;
 readonly bool picker;
 int PageSize {get{return columns*visibleRows;}}
 const int RailWidth=14,RailGap=6,MaximumCardSide=90;
 const int RailSpace=RailWidth+RailGap;
 const int MaximumTileSide=MaximumCardSide+2*QuickPresetTile.CardInset;
 internal static readonly Size PreferredGallerySize=new Size(Columns*MaximumTileSide+RailSpace,Rows*MaximumTileSide);
 int widthLimit=int.MaxValue;
 internal int WidthLimit {
  set {if(widthLimit!=value){widthLimit=value;PerformLayout();}}
 }
 internal static int BlockWidth(int availableWidth) {
  int tileSide=Math.Min(MaximumTileSide,Math.Max(1,(availableWidth-RailSpace)/Columns));
  return Columns*tileSide+RailSpace;
 }
 readonly List<QuickPresetTile> tiles=new List<QuickPresetTile>();
 readonly Panel viewport=new Panel();
 readonly Panel content=new Panel();
 readonly PresetScrollRail rail=new PresetScrollRail();
 int offset, pageHeight=1;
 readonly Label title, position;
 readonly PresetPageArrow back, forward;
 readonly StudioToolTip tips=new StudioToolTip{OwnerDraw=true,ReshowDelay=120};
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly Timer previewTimer=new Timer{Interval=33};
 internal const int CycleSize=Columns*3;
 readonly PresetOrder order;
 public LightingPreset[] CyclePresets(){return presets.Take(CycleSize).ToArray();}
 public string ActiveName {get{return active;}}
 QuickPresetTile dragged,dropTarget;
 Point startDrag;
 long lastDragScroll;
 public event Action<Exception> OrderError;
 LightingPreset[] presets;
 internal IEnumerable<LightingPreset> Catalog {get{return presets;}}
 internal void ShowSharedScene(string name){readActiveFrame=null;SetSelection(null);if(active!=name)HighlightActive(name);}

 string selected,active;
 Func<byte[]> readActiveFrame;
 internal int? PreviewSpeed {get;set;}
 public event Action<LightingPreset> Chosen;


 public QuickPresetStrip():this(null,null){}
 internal QuickPresetStrip(LightingPreset[] catalog,string heading) {
  picker=catalog!=null;
  columns=picker?PickerColumns:Columns;
  visibleRows=picker?PickerRows:Rows;
  if(!picker)order=PresetOrder.Load();
  Dock=DockStyle.Fill;
  Margin=Padding.Empty;
  Tag="canvas";
  title=new Label{AutoEllipsis=true,Text=heading??L10n.T("Быстрые пресеты"),Font=new Font("Segoe UI",10,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft};
  position=new Label{TextAlign=ContentAlignment.MiddleCenter,AccessibleName=L10n.T("Номер набора пресетов")};
  back=Arrow(L10n.T("Предыдущий набор пресетов"),-1);
  forward=Arrow(L10n.T("Следующий набор пресетов"),1);
  if(picker){
   BackColor=viewport.BackColor=content.BackColor=StudioTheme.Background;
   title.ForeColor=StudioTheme.Text;
   position.ForeColor=StudioTheme.Secondary;
  }
  viewport.Tag="canvas";
  content.Tag="canvas";
  if(!picker){WireDrop(content);WireDrop(viewport);}
  viewport.Controls.Add(content);
  Controls.AddRange(new Control[]{title,position,back,forward,viewport,rail});
  viewport.MouseWheel+=delegate(object sender,MouseEventArgs args){ScrollWheel(args);};
  content.MouseWheel+=delegate(object sender,MouseEventArgs args){ScrollWheel(args);};
  rail.MouseWheel+=delegate(object sender,MouseEventArgs args){ScrollWheel(args);};
  rail.Scrolled+=SetOffset;
  tips.Popup+=delegate(object sender,PopupEventArgs args){
   var size=TextRenderer.MeasureText(tips.GetToolTip(args.AssociatedControl),Font);
   args.ToolTipSize=new Size(size.Width+16,size.Height+10);
  };
  tips.Draw+=delegate(object sender,DrawToolTipEventArgs args){
   args.Graphics.Clear(StudioTheme.Card);
   using(var pen=new Pen(StudioTheme.Border))args.Graphics.DrawRectangle(pen,0,0,args.Bounds.Width-1,args.Bounds.Height-1);
   TextRenderer.DrawText(args.Graphics,args.ToolTipText,Font,args.Bounds,StudioTheme.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
  };
  if(picker)SetCatalog(catalog);else Reload();
  previewTimer.Tick+=delegate{
   var form=FindForm();
   if(picker||form!=null&&form.WindowState!=FormWindowState.Minimized)Animate();
  };
  VisibleChanged+=delegate{previewTimer.Enabled=Visible;};
  previewTimer.Enabled=Visible;
 }
 PresetPageArrow Arrow(string caption,int direction) {
  var button=new PresetPageArrow(direction){AccessibleName=caption,Size=new Size(32,28)};
  tips.SetToolTip(button,caption);
  tips.Track(button);
  button.Click+=delegate{ScrollSet(direction);};
  return button;
 }
 int Pages {get{return Math.Max(1,(presets.Length+PageSize-1)/PageSize);}}
 internal static Size PickerSize(int side){return new Size(side*PickerColumns+RailSpace,36+side*PickerRows);}
 public void Reload() {
  List<LightingPreset> library;
  var builtIn=PresetLibrary.BuiltIn();
  try{library=PresetLibrary.All();}catch(System.IO.IOException){library=builtIn;}
  catch(ArgumentException){library=builtIn;}
  catch(InvalidOperationException){library=builtIn;}
  var showcase=builtIn.Where(p=>p.SavedWave!=null&&p.SavedWave.Pattern>=WavePattern.Campfire);
  var front=Featured.Select(n=>builtIn.FirstOrDefault(p=>p.Name==n))
   .Concat(NextSet.Select(n=>library.FirstOrDefault(p=>p.Name==n))).Where(p=>p!=null).Concat(showcase);
  SetCatalog(order.Apply(front.Concat(library.OrderByDescending(p=>p.SoftwareWave))).ToArray());
 }
 void SetCatalog(LightingPreset[] catalog){
  presets=catalog;
  int previousOffset=offset;
  viewport.SuspendLayout();
  content.SuspendLayout();
  foreach(var tile in tiles)tile.Dispose();
  tiles.Clear();
  foreach(var preset in presets){
   var tile=new QuickPresetTile();
   tile.SetPreset(preset);
   tile.Click+=delegate{if(Chosen!=null)Chosen(preset);};
   if(!picker)WireDrag(tile);
   else tile.PreviewKeyDown+=delegate(object sender,PreviewKeyDownEventArgs e){
    if(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down||e.KeyCode==Keys.Left||e.KeyCode==Keys.Right)e.IsInputKey=true;
   };
   if(picker)tile.KeyDown+=PickerKeyDown;
   tile.MouseWheel+=delegate(object sender,MouseEventArgs args){ScrollWheel(args);};
   tile.Enter+=delegate{
    if(tile.Top<offset)SetOffset(tile.Top);
    else if(tile.Bottom>offset+viewport.ClientSize.Height)SetOffset(tile.Bottom-viewport.ClientSize.Height);
   };
   tips.SetToolTip(tile,L10n.Caption(preset.Name)+PresetFrames.PreviewNote(preset));
   tips.Track(tile);
   tiles.Add(tile);
   content.Controls.Add(tile);
  }
  content.ResumeLayout(false);
  viewport.ResumeLayout(false);
  SetSelection(selected);
  HighlightActive(active);
  PerformLayout();
  SetOffset(previousOffset);
 }
 void PickerKeyDown(object sender,KeyEventArgs e){
  int index=tiles.IndexOf((QuickPresetTile)sender);
  switch(e.KeyCode){
   case Keys.Up:index-=columns;break;
   case Keys.Down:index+=columns;break;
   case Keys.Left:index--;break;
   case Keys.Right:index++;break;
   case Keys.PageUp:index-=PageSize;break;
   case Keys.PageDown:index+=PageSize;break;
   case Keys.Home:index=0;break;
   case Keys.End:index=tiles.Count-1;break;
   default:return;
  }
  e.SuppressKeyPress=true;
  tiles[Math.Max(0,Math.Min(tiles.Count-1,index))].Focus();
 }
 void WireDrag(QuickPresetTile tile){
  WireDrop(tile);
  tile.MouseDown+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)startDrag=tile.PointToScreen(e.Location);};
  tile.MouseMove+=delegate(object sender,MouseEventArgs e){
   if(e.Button!=MouseButtons.Left||!tile.Capture||dragged!=null)return;
   var threshold=new Rectangle(startDrag,SystemInformation.DragSize);
   threshold.Offset(-threshold.Width/2,-threshold.Height/2);
   if(threshold.Contains(tile.PointToScreen(e.Location)))return;
   dragged=tile;
   tile.SuppressClick();
   tips.Hide(tile);
   try{tile.DoDragDrop(tile,DragDropEffects.Move);}
   finally{SetDropTarget(null);dragged=null;}
  };
 }
 void WireDrop(Control surface){
  surface.AllowDrop=true;
  surface.DragEnter+=TrackDrop;
  surface.DragOver+=TrackDrop;
  surface.DragLeave+=delegate{SetDropTarget(null);};
  surface.DragDrop+=delegate(object sender,DragEventArgs e){
   var target=TileAt(e.X,e.Y);
   if(dragged==null||target==null||target==dragged)return;
   var reordered=tiles.ToList();
   int index=reordered.IndexOf(target);
   reordered.Remove(dragged);
   reordered.Insert(index,dragged);
   try{order.Save(reordered.Select(t=>t.Preset.Name));}
   catch(Exception error){if(OrderError!=null)OrderError(error);return;}
   tiles.Clear();
   tiles.AddRange(reordered);
   presets=tiles.Select(t=>t.Preset).ToArray();
   PerformLayout();
  };
 }
 void TrackDrop(object sender,DragEventArgs e){
  if(dragged==null||!e.Data.GetDataPresent(typeof(QuickPresetTile)))return;
  var point=viewport.PointToClient(new Point(e.X,e.Y));
  if(clock.ElapsedMilliseconds-lastDragScroll>=125&&(point.Y<22||point.Y>=viewport.Height-22)){
   lastDragScroll=clock.ElapsedMilliseconds;
   SetOffset(offset+(point.Y<22?-50:50));
  }
  var target=TileAt(e.X,e.Y);
  e.Effect=target!=null&&target!=dragged?DragDropEffects.Move:DragDropEffects.None;
  SetDropTarget(target==dragged?null:target);
 }
 QuickPresetTile TileAt(int x,int y) {
  var screen=new Point(x,y);
  return viewport.ClientRectangle.Contains(viewport.PointToClient(screen))
   ?content.GetChildAtPoint(content.PointToClient(screen)) as QuickPresetTile:null;
 }
 void SetDropTarget(QuickPresetTile tile){
  if(dropTarget==tile)return;
  if(dropTarget!=null)dropTarget.SetDropTarget(false);
  dropTarget=tile;
  if(dropTarget!=null)dropTarget.SetDropTarget(true);
 }
 int MaxOffset {get{return Math.Max(0,content.Height-viewport.ClientSize.Height);}}
 int CurrentSet {
  get {
   return MaxOffset>0&&offset>=MaxOffset?Pages-1:Math.Min(Pages-1,offset/pageHeight);
  }
 }
 void UpdatePosition() {
  position.Text=(CurrentSet+1)+" / "+Pages;
  back.Available=offset>0;
  forward.Available=offset<MaxOffset;
 }
 void ScrollSet(int direction) {
  int target=direction>0?(offset/pageHeight+1)*pageHeight:((Math.Max(0,offset-1))/pageHeight)*pageHeight;
  SetOffset(target);
 }
 void ScrollWheel(MouseEventArgs args) {
  var handled=args as HandledMouseEventArgs;
  if(handled!=null)handled.Handled=true;
  SetOffset(offset-args.Delta/2);
 }
 void SetOffset(int target) {
  offset=Math.Max(0,Math.Min(MaxOffset,target));
  content.Top=-offset;
  rail.UpdateRange(offset,MaxOffset,viewport.ClientSize.Height);
  UpdatePosition();
 }
 public void SetSelection(string name) {
  selected=name;
  foreach(var tile in tiles)tile.SetSelected(tile.Preset!=null && string.Equals(tile.Preset.Name,name,StringComparison.OrdinalIgnoreCase));
 }
 public string SetActive(WaveConfig wave,DeviceSnapshot snapshot,string lastNative,Func<int,int> wire,Func<byte[]> liveFrame) {
  var current=ActiveLightingPreset.Resolve(presets,wave,snapshot,lastNative,wire);
  readActiveFrame=liveFrame;
  HighlightActive(current);
  return current;
 }
 internal void RevealActive(string name,Func<byte[]> frame){
  readActiveFrame=frame;
  HighlightActive(name);
  int index=Array.FindIndex(presets,p=>p.Name==name);
  if(index>=0)SetOffset(index/PageSize*pageHeight);
  if(picker&&tiles.Count>0)tiles[Math.Max(0,index)].Focus();
  Animate();
 }
 public void ClearActive(){readActiveFrame=null;HighlightActive(null);}
 void HighlightActive(string name){
  active=name;
  foreach(var tile in tiles)tile.SetActive(string.Equals(tile.Preset.Name,name,StringComparison.OrdinalIgnoreCase));
 }
 void Animate() {
  if(!Visible)return;
  double seconds=clock.Elapsed.TotalSeconds;
  int top=offset;
  int bottom=top+viewport.ClientSize.Height;
  foreach(var tile in tiles)if(tile.Bottom>top&&tile.Top<bottom){
   bool live=readActiveFrame!=null&&string.Equals(tile.Preset.Name,active,StringComparison.OrdinalIgnoreCase);
   tile.Animate(seconds,PreviewSpeed,live?readActiveFrame():null);
  }
 }
 protected override void OnLayout(LayoutEventArgs e) {
  base.OnLayout(e);
  if(forward==null || presets==null)return;
  int blockWidth=picker?Math.Max(RailSpace+columns,ClientSize.Width):BlockWidth(Math.Min(ClientSize.Width,widthLimit));
  int gridWidth=blockWidth-RailSpace;
  int tileSide=gridWidth/columns;
  int gridStart=Math.Max(0,(ClientSize.Width-blockWidth)/2);
  int gridEnd=gridStart+gridWidth;
  title.SetBounds(gridStart,0,Math.Max(0,gridWidth-134),28);
  forward.SetBounds(Math.Max(gridStart,gridEnd-32),0,32,28);
  position.SetBounds(Math.Max(gridStart,gridEnd-91),0,55,28);
  back.SetBounds(Math.Max(gridStart,gridEnd-127),0,32,28);
  pageHeight=visibleRows*tileSide;
  viewport.SetBounds(gridStart,36,gridWidth,Math.Max(0,Math.Min(ClientSize.Height-36,pageHeight)));
  rail.SetBounds(gridEnd+RailGap,36,RailWidth,viewport.Height);
  int rows=(tiles.Count+columns-1)/columns;
  content.Size=new Size(gridWidth,rows*tileSide);
  for(int i=0;i<tiles.Count;i++){
   tiles[i].TabIndex=i;
   tiles[i].SetBounds(i%columns*tileSide,i/columns*tileSide,tileSide,tileSide);
  }
  SetOffset(offset);
 }
 protected override void Dispose(bool disposing){if(disposing){previewTimer.Dispose();tips.Dispose();}base.Dispose(disposing);}
}

sealed class PresetScrollRail:Control {
 int offset, maximum, viewHeight, grab;
 bool hover;
 public event Action<int> Scrolled;

 public PresetScrollRail() {
  SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
  SetStyle(ControlStyles.Selectable,false);
  Cursor=Cursors.Hand;
 }
 public void UpdateRange(int value,int max,int view) {
  offset=value;
  maximum=max;
  viewHeight=view;
  Invalidate();
 }
 int ThumbHeight {
  get {return Math.Min(Height,Math.Max(28,(int)((double)Height*viewHeight/Math.Max(1,maximum+viewHeight))));}
 }
 int ThumbTop {get{return maximum==0?0:(int)Math.Round((Height-ThumbHeight)*(double)offset/maximum);}}
 protected override void OnPaint(PaintEventArgs e) {
  var g=e.Graphics;
  g.Clear(StudioTheme.Background);
  if(maximum==0||Height<2)return;
  g.SmoothingMode=SmoothingMode.AntiAlias;
  float middle=Width/2f;
  Drawing.Fill(g,new RectangleF(middle-2,0,4,Height),2,StudioTheme.Card);
  var color=hover||Capture?StudioTheme.Accent:Color.FromArgb(75,139,65);
  Drawing.Fill(g,new RectangleF(middle-3,ThumbTop,6,ThumbHeight),3,color);
 }
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnMouseDown(MouseEventArgs e) {
  base.OnMouseDown(e);
  if(e.Button!=MouseButtons.Left||maximum==0)return;
  int top=ThumbTop;
  grab=e.Y>=top&&e.Y<top+ThumbHeight?e.Y-top:ThumbHeight/2;
  Capture=true;
  DragTo(e.Y);
 }
 protected override void OnMouseMove(MouseEventArgs e) {
  base.OnMouseMove(e);
  if(Capture)DragTo(e.Y);
 }
 protected override void OnMouseUp(MouseEventArgs e) {
  if(e.Button==MouseButtons.Left)Capture=false;
  base.OnMouseUp(e);
 }
 protected override void OnMouseCaptureChanged(EventArgs e){Invalidate();base.OnMouseCaptureChanged(e);}
 void DragTo(int y) {
  int travel=Height-ThumbHeight;
  if(travel>0&&Scrolled!=null)Scrolled((int)Math.Round((y-grab)*(double)maximum/travel));
 }
}

sealed class PresetPageArrow:Button {
 readonly int direction;
 bool hover,available;
 public bool Available {
  get{return available;}
  set{
   if(available==value)return;
   available=value;
   TabStop=value;
   Cursor=value?Cursors.Hand:Cursors.Default;
   Invalidate();
  }
 }
 public PresetPageArrow(int direction) {
  this.direction=direction;
  TabStop=false;
  Cursor=Cursors.Default;
  SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
 }
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnClick(EventArgs e){if(Available)base.OnClick(e);}
 protected override void OnPaint(PaintEventArgs e) {
  var g=e.Graphics;
  g.Clear(StudioTheme.Background);
  g.SmoothingMode=SmoothingMode.AntiAlias;
  var box=new RectangleF(1,1,Width-3,Height-3);
  Drawing.Fill(g,box,5,hover&&Enabled&&Available?Color.FromArgb(34,48,30):StudioTheme.Panel);
  Drawing.Border(g,box,5,Enabled&&Available&&(Focused||hover)?StudioTheme.Accent:StudioTheme.Border,1);
  float x=Width/2f,y=Height/2f;
  using(var pen=new Pen(Enabled&&Available?(hover?StudioTheme.Accent:StudioTheme.Text):StudioTheme.Secondary,1.8f)) {
   pen.StartCap=pen.EndCap=LineCap.Round;
   pen.LineJoin=LineJoin.Round;
   g.DrawLines(pen,new[]{new PointF(x-4.5f,y-2.5f*direction),new PointF(x,y+2*direction),new PointF(x+4.5f,y-2.5f*direction)});
  }
 }
}

sealed class QuickPresetTile:Button {
 internal const int CardInset=4;
 double time,phase;
 PresetFrames preview;
 byte[] liveFrame;
 bool hover,selected,active,dropTarget,suppressClick;
 internal bool OpensPicker {get;set;}
 internal void ShowFrame(byte[] frame){
  if(ReferenceEquals(liveFrame,frame))return;
  liveFrame=frame;
  Invalidate();
 }
 public LightingPreset Preset {get;private set;}
 public QuickPresetTile() {
  SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
  Cursor=Cursors.Hand;
 }
 public void SetPreset(LightingPreset preset){
  Preset=preset;
  preview=new PresetFrames(preset);
  time=phase=0;
  AccessibleName=preset==null?"":L10n.T("Пресет «")+L10n.Caption(preset.Name)+L10n.T("»");
  Invalidate();
 }
 public void SetSelected(bool value){if(selected!=value){selected=value;Invalidate();}}
 public void SetActive(bool value){if(active!=value){active=value;liveFrame=null;Invalidate();}}
 public void SuppressClick(){suppressClick=true;}
 public void SetDropTarget(bool value){dropTarget=value;Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){suppressClick=false;base.OnMouseDown(e);}
 protected override void OnKeyDown(KeyEventArgs e){suppressClick=false;base.OnKeyDown(e);}
 protected override void OnClick(EventArgs e){if(!suppressClick)base.OnClick(e);}
 public void Animate(double seconds,int? speed,byte[] frame){
  if(preview==null)return;
  if(!preview.Animated){ShowFrame(frame);return;}
  liveFrame=frame;
  if(Preset.SoftwareWave)phase+=(seconds-time)*WaveRenderer.PhasePerSecond(speed??Preset.SavedWave.Speed);
  time=seconds;
  Invalidate();
 }
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnPaint(PaintEventArgs e) {
  var g=e.Graphics;
  g.Clear(StudioTheme.Background);
  if((Preset==null&&!OpensPicker)||Width<12)return;
  g.SmoothingMode=SmoothingMode.AntiAlias;
  float side=Math.Min(Width,Height)-2*CardInset;
  if(side<12)return;
  float left=(Width-side)/2, top=(Height-side)/2;
  var card=new RectangleF(left,top,side,side);
  Drawing.Fill(g,card,8,active?Color.FromArgb(27,41,25):hover?StudioTheme.Card:Color.FromArgb(28,28,28));
  if(active){
   for(int inset=-1;inset<=3;inset++){
    var halo=card;halo.Inflate(-inset,-inset);
    Drawing.Border(g,halo,8-inset,Color.FromArgb(55-10*Math.Abs(inset),StudioTheme.Accent),2);
   }
  }
  var border=dropTarget?StudioTheme.Text:active?StudioTheme.Accent:selected?StudioTheme.Draft:hover||Focused?StudioTheme.Secondary:StudioTheme.Border;
  Drawing.Border(g,card,8,border,dropTarget?2:active||selected?1.5f:1);
  if(active&&selected){
   var inset=card;inset.Inflate(-3,-3);
   Drawing.Border(g,inset,6,StudioTheme.Draft,1);
  }
  if(OpensPicker){
   using(var pen=new Pen(Focused?StudioTheme.Accent:StudioTheme.Secondary,1.5f)){
    float cx=card.Right-10,cy=card.Top+8;
    g.DrawLines(pen,new[]{new PointF(cx-3,cy-1),new PointF(cx,cy+2),new PointF(cx+3,cy-1)});
   }
  }
  byte[] frame=liveFrame??(preview==null?null:preview.FrameAtPhase(time,phase));
  float grid=side*.69f, spacing=grid/4, key=spacing*.70f, start=(side-grid)/2+(spacing-key)/2;
  for(int i=0;i<16;i++){
   Color color=frame==null?Color.Black:Color.FromArgb(frame[i*3],frame[i*3+1],frame[i*3+2]);
   var keyRect=new RectangleF(left+start+i%4*spacing,top+start+i/4*spacing,key,key);
   int intensity=Math.Max(color.R,Math.Max(color.G,color.B));
   if(intensity>10){
    var glow=keyRect;glow.Inflate(1.7f,1.7f);
    Drawing.Fill(g,glow,3,Color.FromArgb(52,color));
   }
   Drawing.Fill(g,keyRect,2,Color.FromArgb(49,49,49));
   if(intensity>0)Drawing.Fill(g,keyRect,2,Color.FromArgb(Math.Min(255,105+intensity),color));
  }
 }
}
}
