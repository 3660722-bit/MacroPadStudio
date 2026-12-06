using System;
using System.Drawing;

namespace MacroPadStudio {
sealed class PresetFrames {
 static readonly byte[] Basis={1,0,1,4,2,0,1,0,0,255,255};
 readonly WaveConfig wave;
 readonly byte[] light,rgb,still;
 internal bool Animated {get{return wave!=null||light!=null&&light[3]>0&&light[6]==1&&(light[2]==2||light[2]==4);}}
 internal PresetFrames(LightingPreset preset){
  if(preset.SoftwareWave){
   wave=preset.SavedWave;
   wave.Validate();
   return;
  }
  light=preset.Light(Basis);
  rgb=new byte[84];
  if(light[2]==5){
   for(int i=0;i<16;i++){
    var c=preset.KeyColor(i);
    rgb[i*3]=c.R;rgb[i*3+1]=c.G;rgb[i*3+2]=c.B;
   }
  }
  if(!Animated)still=Frame(0);
 }
 internal static string PreviewNote(LightingPreset preset){
  if(preset.SoftwareWave)return "";
  if(preset.CustomLight!=null&&preset.Mode>0&&preset.Mode<5&&preset.CustomLight[6]==0)return L10n.T(" · встроенная палитра");
  if(preset.Mode==3)return L10n.T(" · свет при нажатии, показан цвет");
  if(preset.Mode==2||preset.Mode==4)return L10n.T(" · движение зависит от прошивки");
  return "";
 }
 internal byte[] Frame(double seconds){
  if(wave!=null)return WaveRenderer.Frame(wave,seconds);
  if(still!=null)return still;
  var frame=new byte[48];
  if(light[2]==0||light[3]==0)return frame;
  double level=Animated?.12+.88*(1+Math.Cos(seconds*(.9+light[4]*.55)))/2:1;
  for(int i=0;i<16;i++){
   Color color=LightingPreview.At(light,rgb,i,0);
   if(light[2]==3&&(i/4!=1||i%4!=1))continue;
   frame[i*3]=(byte)Math.Round(color.R*level);
   frame[i*3+1]=(byte)Math.Round(color.G*level);
   frame[i*3+2]=(byte)Math.Round(color.B*level);
  }
  return frame;
 }
 internal byte[] FrameAtPhase(double seconds,double phase){
  return wave==null?Frame(seconds):WaveRenderer.FrameAtPhase(wave,phase);
 }
}
}
