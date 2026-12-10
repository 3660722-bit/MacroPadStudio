using System;
using System.Drawing;

namespace MacroPadStudio {
enum KeyboardLayout { Full, Laptop, Compact }

sealed partial class KeyboardScene {
 internal static int Width(KeyboardLayout layout) {
  return layout==KeyboardLayout.Full?22:layout==KeyboardLayout.Laptop?18:17;
 }

 readonly WaveConfig config;
 readonly WavePattern pattern;
 readonly Color background;
 readonly double phase,brightness;
 readonly int width;
 readonly int stormIndex;
 readonly double stormAge,shootingStarAge;
 readonly int shootingStarIndex;

 internal KeyboardScene(WaveConfig config,double phase,KeyboardLayout layout) {
  this.config=config;
  this.phase=phase;
  pattern=config.Pattern;
  brightness=config.Brightness/4.0;
  background=PaletteEffects.Background(config);
  width=Width(layout);
  if(pattern==WavePattern.Lightning)stormIndex=FindStorm(phase,out stormAge);
  if(pattern==WavePattern.Starfield){
   shootingStarIndex=(int)Math.Floor(phase/29);
   shootingStarAge=Wrap(phase,29)-(5+Hash(shootingStarIndex+17)*17);
  }
 }

 internal int ColorAt(int row,int column,bool accent) {
  int col=Math.Max(0,Math.Min(width-1,column)), line=Math.Max(0,Math.Min(5,row));
  double hue, level;
  if(pattern>=WavePattern.PixelShapes&&pattern<=WavePattern.PixelDice)
   level=Figure(line,col,out hue);
  else
   level=Effect(line,col,out hue);
  level=Clamp(level);
  Color ink=ForegroundInk(hue);
  double ambientHue;
  double ambient=Clamp(Atmosphere(line,col,out ambientHue));
  Color canvas=background.IsEmpty?Color.Black:background;
  if(ambient>0){
   Color glow=config.Palette==null?config.Color:PaletteEffects.At(config.Palette,ambientHue);
   canvas=PaletteEffects.Mix(canvas,glow,ambient);
  }
  ink=PaletteEffects.Mix(canvas,ink,level);
  double gain=brightness*(accent?.48:1);
  return (int)Math.Round(ink.R*gain)|((int)Math.Round(ink.G*gain)<<8)|((int)Math.Round(ink.B*gain)<<16);
 }

 Color ForegroundInk(double hue) {
  if(pattern==WavePattern.PixelFrog){
   if(hue==FrogFlyHue)return Color.Gold;
   if(hue==FrogTongueHue)return Color.HotPink;
   if(hue==FrogSplashHue)return Color.Turquoise;
  }
  return config.Palette==null?config.Color:PaletteEffects.At(config.Palette,hue);
 }

 double Effect(int row,int col,out double hue) {
  double x=col/(width-1.0),y=row/5.0,u=x*2-1,v=y*2-1;
  double radius=Math.Sqrt(u*u+v*v),angle=Math.Atan2(v,u);
  double t=phase,p=t*.28;
  int id=row*width+col;
  hue=x*2+y*.7+t*.08;
  switch(pattern) {
   case WavePattern.Rows: return G(Distance(id,t*3,width*6),2.6);
   case WavePattern.Snake:
    return G(Distance(row*width+(row%2==0?col:width-1-col),t*3,width*6),3.2);
   case WavePattern.Diagonal: return G(Distance(col+row*1.5,t*1.15,width+8),1.65);
   case WavePattern.Random: return Particles(id,t,1.45,5.6,4);
   case WavePattern.Horizontal: return G(Distance(col,t*1.4,width),1.5);
   case WavePattern.Vertical: return G(Distance(row,t*.68,6),.65);
   case WavePattern.Rings: return G(Distance(radius,t*.20,1.62),.13);
   case WavePattern.Spiral: return G(Distance(angle/Math.PI+radius*.85,p*.42,1),.085);
   case WavePattern.Spiral2: return G(Distance(angle/Math.PI-radius*1.2,p*.47,1),.095)*(.65+.35*Pulse(t*.23+radius*5));
   case WavePattern.Stars: return Math.Pow(Pulse(t*(.35+Hash(id+4)*.65)+Hash(id)*24),5);
   case WavePattern.PaletteFlow: return PaletteLandscape(row,col,x,y,out hue);
   case WavePattern.CyberpunkFlow:
    hue=x*4-y*1.4+p+.62*Math.Sin(y*3+x*4-p);
    return .44+.56*Pulse(x*16+y*5-p*3);
   case WavePattern.Plasma:
    if(config.PaletteName=="Жидкий металл")return LiquidMetal(x,y,out hue);
    if(config.PaletteName=="Лавовая плазма")return Magma(x,y,out hue);
    hue=2+p*.7+.8*Math.Sin(x*7+p*2)+.7*Math.Sin(y*6-p*1.6)+.6*Math.Sin(radius*8-p);
    return .82+.18*Pulse(radius*7-p*2);
   case WavePattern.Vortex:
    if(config.PaletteName=="Солнечный вихрь"){
     double corona=radius-.58-.12*Math.Sin(angle*5+t*.6);
     hue=radius*2+.4*Math.Sin(angle*3-p);
     return .13+.74*G(corona,.13)+.38*G(radius,.39)*Pulse(radius*14+t);
    }
    hue=angle/Math.PI*1.7+radius*1.8-p;return .31+.69*Pulse(angle*2-radius*8+p*3);
   case WavePattern.ColorRain:
    hue=Hash(col+3)*6+p*.45;return .10+.90*Math.Pow(Pulse((y- t*(.12+.15*Hash(col)))*6+Hash(col)*12),5);
   case WavePattern.Interference:
    hue=1.4+Math.Sin(x*14-p*2)+Math.Cos(y*8+p*1.9);
    return .26+.74*Pulse((x+y)*12+p*2)*Pulse((x-y)*13-p*1.7);
   case WavePattern.LavaFlow:
    hue=1.4+1.15*Math.Sin(x*10+p)+.9*Math.Cos(y*5+x*4+p*1.9);
    return .34+.66*Math.Pow(Pulse(y*5+x*4+p*1.9),1.5);
   case WavePattern.AuroraFlow:
    hue=x*2.2+p*.55;return .10+.90*G(Distance(y,.42+.28*Math.Sin(x*8-p),1.1),.17);
   case WavePattern.Starfield: hue=Hash(id+71)*3;return Starfield(row,col,id,t);
   case WavePattern.Lightning: hue=1.8+y*.45;return Bolt(row,col);
   case WavePattern.Radar: return Math.Exp(-Wrap(t*.56-angle,2*Math.PI)*1.65)*(.68+.32*Pulse(radius*9));
   case WavePattern.Checkerboard: hue=(row+col)&1;return .08+.92*Math.Pow(Pulse(t*.75+hue*Math.PI),2);
   case WavePattern.Comets: return Orbit(row,col,t*.86,true);
   case WavePattern.Beacon:
    int corner=(y>.5?2:0)+(x>.5?1:0);
    hue=corner;return G(Distance(t,corner*3,12),1.05)*Math.Exp(-4*Math.Min(x,1-x)-3*Math.Min(y,1-y));
   case WavePattern.RainDrops:
    double fall=Wrap(t+Hash(col)*15,6+Hash(col+55)*13);
    hue=col*.44;return G(fall-y*4,.46)*(fall<4.8?1:0);
   case WavePattern.NeonShutters:
    hue=x<.5?0:2;return G(Math.Abs(u)-(.16+.74*Pulse(t*.67)),.092)*(.7+.3*Pulse(y*7-t*.5));
   case WavePattern.ArcadeBlocks: return FallingBlock(row,col,t,out hue);
   case WavePattern.Campfire:
    hue=(1-y)*2.3+.45*Pulse(x*14+t*1.3);
    double flame=.2+.8*Pulse(x*17+Math.Sin(x*7-t)+t*.85);
    return y>.80?.56+.44*Pulse(t+col):G(y-1,.17+.33*flame)*(.65+.35*flame);
   case WavePattern.Hourglass:
    double fill=Wrap(t,13)/13;
    hue=y>.5?1.8:.25;
    bool inside=Math.Abs(u)<.85*Math.Abs(v)+.08;
    bool sand=y<.5?y>fill*.5:y>1-fill*.49;
    return Math.Abs(u)<.065&&Math.Abs(v)<.65?.25+.7*Pulse(y*24-t*6):inside&&sand?.85:inside?.12:0;
   case WavePattern.Equalizer:
    double bar=.15+.85*Pulse(t*(.42+Hash(col+437)) + Hash(col)*14)*Pulse(t*.28+col*.46);
    hue=(1-y)*2.8;return Clamp((bar-(1-y))*8+.35);
   case WavePattern.Kaleidoscope:
    hue=Math.Abs(u)*2+Math.Abs(v)+p*.6;
    return .10+.90*Pulse(Math.Abs(u)*12+Math.Cos(Math.Abs(v)*10-t*.85)+t*.66);
   case WavePattern.Sos: return KineticEffects.Level(pattern,2,1,t)*(.55+.45*(1-radius*.5));
   case WavePattern.ReflectingScanner:
    hue=p+x*1.3;return G(x-.5+.5*Math.Cos(t*.64)+v*.16,.07);
   case WavePattern.ArrowMarquee:
    double point=Wrap(col-t*2,width);
    hue=y*1.2;return Math.Max(G(point-Math.Abs(row-2.5)*1.65,.52),row==2||row==3?G(point-4.0,2):0);
   case WavePattern.TeslaArc:
    hue=1.5+.42*Math.Sin(t+row);
    return G(x-.5-.24*Math.Sin(y*6+t)-.10*Math.Sin(y*19-t*2.6),.047)*(.62+.38*Pulse(t*10+y));
   case WavePattern.CityWindows:
    int cycle=(int)Math.Floor((t+Hash(id)*14)/5);
    hue=.12+Hash(id+19)*2.7;
    return (col%4!=3&&row>0?1:.17)*(.08+.86*Hash(id+cycle*419))*G(Wrap(t+Hash(id)*14,5)-2.5,1.95);
   case WavePattern.FourOrbitLights: return Orbit(row,col,t*1.22,false);
   default: throw new ArgumentOutOfRangeException("pattern");
  }
 }

 double Particles(int id,double time,double interval,double lifetime,int count) {
  int latest=(int)Math.Floor(time/interval);
  double strength=0;
  for(int n=0;n<count;n++){
   int birth=latest-n;
   if((int)(Hash(birth+524)*width*6)!=id)continue;
   double age=time-birth*interval;
   if(age>=lifetime)continue;
   double envelope=Clamp(age/(lifetime*.19))*Clamp((lifetime-age)/(lifetime*.24));
   strength=Math.Max(strength,envelope*(.58+.42*Pulse(age*2.2+Hash(birth)*8)));
  }
  return strength;
 }

 double Starfield(int row,int col,int id,double time) {
  bool passing=shootingStarAge>0&&shootingStarAge<2.6;
  double twinkle=Particles(id,time,7,20,passing?2:4);
  if(!passing)return twinkle;
  double direction=Hash(shootingStarIndex+83)>.5?1:-1;
  double head=Hash(shootingStarIndex+53)*(width-10)+shootingStarAge*3.6;
  double x=direction>0?head:width-1-head;
  double y=.45+shootingStarAge*1.67;
  double meteor=G(col-x,.48)*G(row-y,.42);
  double tail=.38*G(col-x+direction*1.4,.77)*G(row-y+.66,.57);
  return Math.Max(twinkle,Math.Max(meteor,tail)*Math.Sin(shootingStarAge*Math.PI/2.6));
 }

 const int StormCount=64;
 static readonly double[] StormStarts=BuildStormStarts();

 static double[] BuildStormStarts() {
  var starts=new double[StormCount+1];
  for(int i=1;i<starts.Length;i++)starts[i]=starts[i-1]+5.2+Hash(i*79+41)*8.6;
  return starts;
 }

 static int FindStorm(double time,out double age) {
  double local=Wrap(time,StormStarts[StormCount]);
  int index=Array.BinarySearch(StormStarts,local);
  if(index<0)index=~index-1;
  age=local-StormStarts[index]-.42;
  return index;
 }

 double StormPulse(double delay,double width,double power) {
  int flashes=1+(int)(Hash(stormIndex+14)*5);
  double position=0,level=0;
  for(int i=0;i<flashes;i++){
   double strength=i==0?1:.68+Hash(stormIndex*47+i*29)*.32;
   level=Math.Max(level,G(stormAge-delay-position,width)*strength*power);
   position+=.31+Hash(stormIndex*37+i*41+27)*.48;
  }
  return level;
 }

 double Bolt(int row,int col) {
  double start=Hash(stormIndex+33)*(width-1);
  double core=start+Math.Sin(row*1.8+stormIndex)*1.15+(Hash(stormIndex+95)-.5)*row*1.25;
  double branch=core+(Hash(stormIndex+7)>.5?1:-1)*(row-2)*1.16;
  return StormPulse(row*.12,.19,1)*Math.Max(G(col-core,.57),row>=2?.58*G(col-branch,.64):0);
 }

 double FallingBlock(int row,int col,double time,out double hue) {
  int lane=col/4;
  double t=time+lane*2.3;
  int drop=(int)Math.Floor(t/7);
  int left=lane*4+(int)(Hash(drop+lane*63)*3);
  hue=Hash(drop*11+lane)*5;
  return col>=left&&col<left+2?G(row-(Wrap(t,7)*1.15-1),.78):0;
 }

 double Orbit(int row,int col,double head,bool comet) {
  if(row!=0&&row!=5&&col!=0&&col!=width-1)return 0;
  double period=2*(width+4);
  int rank=row==0?col:col==width-1?width-1+row:row==5?2*(width-1)+5-col:2*(width-1)+10-row;
  double a=Wrap(head-rank,period);
  double b=Wrap(comet?head+rank+period/2:head-rank+period/2,period);
  if(comet)return Math.Max(G(a-1,1.3),G(b-1,1.3));
  return Math.Max(Math.Max(G(Distance(rank,head,period),.40),.5*G(Distance(rank,head-1,period),.43)),
   Math.Max(G(Distance(rank,head+period/2,period),.40),.5*G(Distance(rank,head+period/2-1,period),.43)));
 }

 static double Clamp(double value){return Math.Max(0,Math.Min(1,value));}
 static double Pulse(double angle){return .5+.5*Math.Cos(angle);}
 static double G(double delta,double spread){return Math.Exp(-.5*delta*delta/(spread*spread));}
 static double Wrap(double value,double period){return (value%period+period)%period;}
 static double Distance(double a,double b,double period){return Wrap(a-b+period*.5,period)-period*.5;}
 static double Hash(int seed){
  unchecked{uint n=(uint)seed+0x9e3779b9;n=(n^(n>>16))*0x85ebca6b;n=(n^(n>>13))*0xc2b2ae35;
   return (n^(n>>16))/4294967296.0;}
 }
}
}
