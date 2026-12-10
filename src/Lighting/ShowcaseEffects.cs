using System;

namespace MacroPadStudio {
static class ShowcaseEffects {
 // Each glyph is read from its least significant bit, left to right.
 static readonly int[] Arrow={4,8,31,8};
 static readonly int[] Shapes={0x0660,0x6996,0xf99f,0x9669,0x6ff6};
 static readonly int[] Signals={0,2,4,7,11,15,20,22,24};

 public static double Level(WavePattern pattern,int row,int col,double phase) {
  switch(pattern){
   case WavePattern.Campfire:
    double flicker=Math.Sin(phase*1.44+col*1.8)*.46+Math.Sin(phase*2.17-col*2.6)*.22;
    double flame=1.65+(col==1||col==2?.72:0)+flicker;
    return .06+Smooth(flame-(3-row)+.25)*(.65+.29*Math.Sin(phase*.8-row*1.1+col));
   case WavePattern.Hourglass:
    return Hourglass(row,col,phase);
   case WavePattern.Equalizer:
    double height=2.15+1.18*Math.Sin(phase*(.56+col*.076)+col*1.7)+.65*Math.Sin(phase*.91-col*2.1);
    return .035+.965*Smooth(height-(3-row)+.3);
   case WavePattern.Kaleidoscope:
    double x=Math.Min(col,3-col),y=Math.Min(row,3-row);
    double orbit=.5+.5*Math.Cos(phase*.69+(x*2+y)*Math.PI/2);
    return .10+.90*orbit*orbit;
   case WavePattern.Sos:
    double time=Wrap(phase*1.2,33);
    if(row!=1&&row!=2)return .035;
    for(int i=0;i<Signals.Length;i++){
     double duration=i>=3&&i<=5?2.55:.85;
     double age=time-Signals[i];
     if(age>=0&&age<duration&&(duration>1||col==1||col==2))return .035+.965*Smooth(age/.24)*Smooth((duration-age)/.30);
    }
    return .035;
   case WavePattern.ReflectingScanner:
    double beam=3-3*Math.Cos(phase*.63);
    return .04+.96*Glow(col+row-beam,.67);
   case WavePattern.ArrowMarquee:
    double position=col-Wrap(phase*.85,10)+5;
    int sample=(int)Math.Floor(position);
    double blend=Smooth(position-sample);
    return .025+.975*(Glyph(Arrow[row],sample,5)*(1-blend)+Glyph(Arrow[row],sample+1,5)*blend);
   case WavePattern.TeslaArc:
    double arc=1.5+Math.Sin(phase*1.6-row*1.55)*.95+Math.Sin(phase*.69+row*2.3)*.36;
    return .025+Glow(col-arc,.37)*(.71+.255*Math.Sin(phase*2.6+row*.95));
   case WavePattern.CityWindows:
    int physical=row*4+col;
    double cycle=8+(physical*7%9);
    double window=Wrap(phase+physical*2.37,cycle);
    return .05+.95*Smooth(window-.2)*Smooth(4.4-window);
   case WavePattern.PixelShapes:
    double shapeProgress=Wrap(phase*.27,Shapes.Length);
    int shape=(int)shapeProgress,bit=row*4+col;
    double fade=Smooth((shapeProgress-shape-.62)/.38);
    return .05+.95*(Glyph(Shapes[shape],bit,16)*(1-fade)+Glyph(Shapes[(shape+1)%Shapes.Length],bit,16)*fade);
   default:throw new InvalidOperationException(L10n.T("Неизвестный рисунок эффекта"));
  }
 }

 public static double ColorPosition(WavePattern pattern,int row,int col,double phase) {
  switch(pattern){
   case WavePattern.Campfire:return (3-row)*.68+Math.Abs(col-1.5)*-.20+.25*Math.Sin(phase*1.3+col);
   case WavePattern.Hourglass:return row==1||row==2?2:1;
   case WavePattern.Equalizer:return (3-row)+.08*Math.Sin(phase*.5+col);
   case WavePattern.Kaleidoscope:return phase*.31+Math.Min(col,3-col)*1.2+Math.Min(row,3-row)*.8;
   case WavePattern.Sos:return col==1||col==2?2:1;
   case WavePattern.ReflectingScanner:return 1+Math.Sin(phase*.63);
   case WavePattern.ArrowMarquee:return col*.58;
   case WavePattern.TeslaArc:return 1.5+.5*Math.Sin(phase*1.4-row*.65);
   case WavePattern.CityWindows:return row==0?.25:((row*4+col)*7)%3;
   case WavePattern.PixelShapes:return phase*.27;
   default:throw new InvalidOperationException(L10n.T("Неизвестный рисунок эффекта"));
  }
 }

 static double Hourglass(int row,int col,double phase){
  double cycle=Wrap(phase,36);
  double time=cycle%18;
  int top=cycle<18?row:3-row;
  double turn=Smooth((time-14)/4);
  return GlassLevel(top,col,time)*(1-turn)+GlassLevel(3-top,col,0)*turn;
 }
 static double GlassLevel(int row,int col,double time){
  if(row==0)return .14+.76*(1-Smooth((time-col*.98-1)/2.2));
  if(row==3)return .14+.76*Smooth((time-col*.90-4.4)/2.4);
  double grain=Wrap(time*.76-row*.44,2);
  double falling=Smooth(1-Math.Abs(grain-.65)/.56)*(1-Smooth((time-10)/3));
  return col==1||col==2?.07+falling*.82:.035;
 }
 static int Glyph(int bits,int at,int width){return at>=0&&at<width?(bits>>at)&1:0;}
 static double Wrap(double value,double period){return (value%period+period)%period;}
 static double Glow(double delta,double width){return Math.Exp(-delta*delta/(2*width*width));}
 static double Smooth(double value){value=Math.Max(0,Math.Min(1,value));return value*value*(3-2*value);}
}
}
