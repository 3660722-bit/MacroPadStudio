using System;
using System.Linq;

namespace MacroPadStudio {
sealed class ChromaFrame {
 internal readonly byte[] Pixels;
 internal readonly WavePattern? Pattern;
 readonly WaveConfig config;
 readonly double phase;
 internal WaveConfig Settings {get{return config;}}
 internal double Phase {get{return phase;}}
 readonly Lazy<KeyboardScene> full,laptop,compact;

 internal ChromaFrame(byte[] pixels,WavePattern? pattern=null) {
  Pixels=pixels;
  Pattern=pattern;
 }

 ChromaFrame(byte[] pixels,WaveConfig config,double phase):this(pixels,config.Pattern) {
  this.config=config;
  this.phase=phase;
  full=new Lazy<KeyboardScene>(()=>new KeyboardScene(config,phase,KeyboardLayout.Full));
  laptop=new Lazy<KeyboardScene>(()=>new KeyboardScene(config,phase,KeyboardLayout.Laptop));
  compact=new Lazy<KeyboardScene>(()=>new KeyboardScene(config,phase,KeyboardLayout.Compact));
 }

 internal static ChromaFrame FromAnimation(byte[] pixels,WaveConfig config,double phase) {
  return new ChromaFrame(pixels,config,phase);
 }

 internal KeyboardScene Scene(KeyboardLayout layout) {
  if(config==null)return null;
  return (layout==KeyboardLayout.Full?full:layout==KeyboardLayout.Laptop?laptop:compact).Value;
 }

 internal bool Matches(ChromaFrame other) {
  if(ReferenceEquals(this,other))return true;
  if(other==null||Pattern!=other.Pattern)return false;
  if(config!=null||other.config!=null)return ReferenceEquals(config,other.config)&&phase==other.phase;
  return Pixels.SequenceEqual(other.Pixels);
 }
}

static class ChromaLayout {
 internal static bool IsPixelArt(WavePattern? pattern) {
  return pattern.HasValue && (pattern.Value>=WavePattern.PixelShapes && pattern.Value<=WavePattern.PixelDice
   || pattern.Value==WavePattern.ArcadeBlocks || pattern.Value==WavePattern.Checkerboard
   || pattern.Value==WavePattern.NeonShutters || pattern.Value==WavePattern.ArrowMarquee);
 }

 static bool IsAccent(WavePattern? pattern) {
  switch(pattern) {
   case WavePattern.Rows: case WavePattern.Snake: case WavePattern.Spiral: case WavePattern.Spiral2:
   case WavePattern.Stars: case WavePattern.Starfield: case WavePattern.Lightning: case WavePattern.TeslaArc:
   case WavePattern.Comets: case WavePattern.FourOrbitLights: case WavePattern.Random:
   case WavePattern.Beacon: case WavePattern.RainDrops: case WavePattern.Sos:
    return true;
   default: return false;
  }
 }

 internal static int[][] Keyboard(ChromaFrame frame,KeyboardLayout layout=KeyboardLayout.Full) {
  int width=KeyboardScene.Width(layout);
  var scene=frame.Scene(layout);
  return Grid(6,22,(row,column)=>column<width?KeyboardColor(frame,scene,row,column):0);
 }

 internal static int[][] KeyboardUnderglow(ChromaFrame frame,KeyboardLayout layout=KeyboardLayout.Full) {
  int width=KeyboardScene.Width(layout);
  var scene=frame.Scene(layout);
  return Grid(8,24,(row,column)=>{
   if(row==6&&column<18) {
    int sideRow=(int)Math.Round((column%9)*5.0/8);
    return KeyboardColor(frame,scene,sideRow,column<9?0:width-1,true);
   }
   if(row==7)return column<=width?KeyboardColor(frame,scene,5,Math.Min(column,width-1),true):0;
   return column<=width?KeyboardColor(frame,scene,Math.Min(5,row),Math.Max(0,column-1),true):0;
  });
 }

 internal static int KeyboardColor(ChromaFrame frame,KeyboardScene scene,int row,int column,bool accent=false) {
  if(scene!=null)return scene.ColorAt(row,column,accent);
  int color=At(frame.Pixels,((row-1)&3)*4+(column&3));
  return accent?Scale(color,.48):color;
 }

 internal static int[][] Mouse(ChromaFrame frame) {
  bool accent=IsAccent(frame.Pattern)||IsPixelArt(frame.Pattern);
  int focus=Focus(frame.Pixels,accent);
  return Grid(9,7,(row,column)=>{
   double x=column/6.0,y=row/8.0;
   return Blend(Sample(frame.Pixels,x,y,accent),focus,accent?.55:.30);
  });
 }

 internal static int[] Headset(ChromaFrame frame) {
  var colors=new int[5];
  bool accent=IsAccent(frame.Pattern)||IsPixelArt(frame.Pattern);
  int focus=Focus(frame.Pixels,accent);
  for(int i=0;i<colors.Length;i++)
   colors[i]=Scale(Blend(Sample(frame.Pixels,i/4.0,.5,accent),focus,accent?.74:.56),.88);
  return colors;
 }

 internal static int MouseFallback(ChromaFrame frame) {
  return Focus(frame.Pixels,IsAccent(frame.Pattern)||IsPixelArt(frame.Pattern));
 }

 static int[][] Grid(int rows,int columns,Func<int,int,int> color) {
  var result=new int[rows][];
  for(int row=0;row<rows;row++) {
   result[row]=new int[columns];
   for(int column=0;column<columns;column++)result[row][column]=color(row,column);
  }
  return result;
 }

 static int Sample(byte[] frame,double x,double y,bool accent) {
  x=3*Math.Max(0,Math.Min(1,x));
  y=3*Math.Max(0,Math.Min(1,y));
  int left=(int)x, top=(int)y, right=Math.Min(left+1,3), bottom=Math.Min(top+1,3);
  double tx=x-left, ty=y-top;
  if(accent) {
   tx=tx*tx*(3-2*tx);
   ty=ty*ty*(3-2*ty);
  }
  return Blend(Blend(At(frame,top*4+left),At(frame,top*4+right),tx),
               Blend(At(frame,bottom*4+left),At(frame,bottom*4+right),tx),ty);
 }

 static int Focus(byte[] frame,bool accent) {
  int total=0,red=0,green=0,blue=0,brightest=0,peak=0;
  for(int i=0;i<frame.Length;i+=3) {
   int level=Math.Max(frame[i],Math.Max(frame[i+1],frame[i+2]));
   if(level>brightest){brightest=level;peak=Pack(frame[i],frame[i+1],frame[i+2]);}
   total+=level;
   red+=frame[i]*level;green+=frame[i+1]*level;blue+=frame[i+2]*level;
  }
  if(total==0)return 0;
  int average=Pack(red/total,green/total,blue/total);
  return accent?Blend(average,peak,.6):average;
 }

 static int Blend(int a,int b,double t) {
  return Pack(BlendChannel(a,b,t),BlendChannel(a>>8,b>>8,t),BlendChannel(a>>16,b>>16,t));
 }

 static int BlendChannel(int a,int b,double t) {return (int)Math.Round((a&255)*(1-t)+(b&255)*t);}
 static int Scale(int color,double scale) {return Blend(0,color,scale);}
 static int At(byte[] frame,int i) {return Pack(frame[i*3],frame[i*3+1],frame[i*3+2]);}
 static int Pack(int r,int g,int b) {return r|(g<<8)|(b<<16);}
}
}
