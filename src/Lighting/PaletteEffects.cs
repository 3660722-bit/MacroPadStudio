using System;
using System.Drawing;
namespace MacroPadStudio {
public static class PaletteEffects {
 public static bool HasBackground(WavePattern pattern){return pattern==WavePattern.Starfield||pattern==WavePattern.Lightning||PixelFigureEffects.IsFigure(pattern);}
 public static Color Background(WaveConfig config){
  if(!HasBackground(config.Pattern))return Color.Empty;
  if(config.BackgroundArgb.HasValue)return Color.FromArgb(config.BackgroundArgb.Value);
  if(PixelFigureEffects.IsFigure(config.Pattern))return PixelFigureEffects.Background(config.Pattern);
  return config.Pattern==WavePattern.Starfield?Color.FromArgb(3,5,20):Color.FromArgb(9,3,22);
 }
 public static Color Mix(Color a,Color b,double amount){return Color.FromArgb((int)Math.Round(a.R+(b.R-a.R)*amount),(int)Math.Round(a.G+(b.G-a.G)*amount),(int)Math.Round(a.B+(b.B-a.B)*amount));}
 public static int[] DefaultPalette(){return new[]{Color.Cyan.ToArgb(),Color.BlueViolet.ToArgb(),Color.DeepPink.ToArgb()};}
 public static Color Cyberpunk(int[] palette,int physical,double phase){double x=physical%4,y=physical/4;double drift=phase*.30;double bend=.20*Math.Sin(phase*.65+y*.9)+.14*Math.Sin(phase*.43-x*.8);double position=(x*.58+y*.42+drift+bend)*palette.Length/3.0;return At(palette,position);}
 public static bool RequiresPalette(WavePattern pattern){return pattern==WavePattern.PaletteFlow||pattern==WavePattern.CyberpunkFlow||pattern>=WavePattern.Plasma;}
 public static Color Motion(WavePattern pattern,int[] palette,int physical,double phase){
  if(PixelFigureEffects.IsFigure(pattern))return At(palette,PixelFigureEffects.ColorPosition(pattern,physical,phase));
  double x=physical%4,y=physical/4,px=x-1.5,py=y-1.5,position;
  switch(pattern){
   case WavePattern.FourOrbitLights:return At(palette,OrbitLights.ColorPosition(physical,phase));
   case WavePattern.CyberpunkFlow:return Cyberpunk(palette,physical,phase);
   case WavePattern.Starfield:return At(palette,physical*.73);
   case WavePattern.Lightning:return At(palette,physical*.19+phase*.06);
   case WavePattern.Plasma:position=phase*.16+.55*Math.Sin(x*1.1+phase*.55)+.5*Math.Sin(y*1.3-phase*.43)+.35*Math.Sin((x+y)*.9+phase*.31);break;
   case WavePattern.Vortex:position=palette.Length*(Math.Atan2(py,px)/(Math.PI*2)-phase*.065)+Math.Sqrt(px*px+py*py)*.42;return At(palette,position);
   case WavePattern.ColorRain:position=y*.65-phase*(.27+x*.055)+x*.9+.13*Math.Sin(y*.8+phase*.7+x);break;
   case WavePattern.Interference:position=phase*.20+.70*Math.Sin(x*1.2-phase*.55)+.70*Math.Sin(y*1.2+phase*.47);break;
   case WavePattern.LavaFlow:position=y*.40+phase*.15+.65*Math.Sin(x*1.3+phase*.26)+.3*Math.Sin(y*.9-phase*.38);break;
   case WavePattern.AuroraFlow:position=x*.48+y*.22+phase*.18+.45*Math.Sin(y*.9+phase*.43)+.18*Math.Sin(x*.8-phase*.3);break;
   default:return pattern>=WavePattern.Radar?At(palette,KineticEffects.ColorPosition(pattern,(int)y,(int)x,phase)):At(palette,phase*.12+(x+y*.6)*.22);
  }
  return At(palette,position*palette.Length/3.0);
 }
 public static Color At(int[] palette,double phase){double position=(phase%palette.Length+palette.Length)%palette.Length;int index=(int)Math.Floor(position);double fraction=position-index;fraction=fraction*fraction*(3-2*fraction);var a=Color.FromArgb(palette[index]);var b=Color.FromArgb(palette[(index+1)%palette.Length]);return Color.FromArgb((int)Math.Round(a.R+(b.R-a.R)*fraction),(int)Math.Round(a.G+(b.G-a.G)*fraction),(int)Math.Round(a.B+(b.B-a.B)*fraction));}
}
}
