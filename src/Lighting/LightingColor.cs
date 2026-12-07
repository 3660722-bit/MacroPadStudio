using System;
using System.Drawing;
namespace MacroPadStudio {
public static class LightingColor {
 // Color.GetSaturation() is HSL saturation; the device uses HSV.
 public static void Encode(Color color,byte[] light){if(light==null||light.Length!=11)throw new ArgumentException("light");double max=Math.Max(color.R,Math.Max(color.G,color.B)),min=Math.Min(color.R,Math.Min(color.G,color.B));light[7]=0;light[8]=(byte)Math.Round(color.GetHue()/360.0*255);light[9]=(byte)Math.Round(max==0?0:(max-min)/max*255);light[10]=(byte)Math.Round(max*light[3]/4.0);}
 public static Color Picker(byte[] light){return LightingPreview.Hsv(light[8]*360.0/255,light[9]/255.0,Math.Min(1,light[10]/255.0*(light[3]>0?4.0/light[3]:1)));}
}
}
