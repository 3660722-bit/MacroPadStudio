using System;
using System.Drawing;

namespace MacroPadStudio {
public static class LightingPreview {
 public static Color Hsv(double hue,double saturation,double value){hue=((hue%360)+360)%360;double c=value*saturation,x=c*(1-Math.Abs(hue/60%2-1)),m=value-c;double r=0,g=0,b=0;if(hue<60){r=c;g=x;}else if(hue<120){r=x;g=c;}else if(hue<180){g=c;b=x;}else if(hue<240){g=x;b=c;}else if(hue<300){r=x;b=c;}else{r=c;b=x;}return Color.FromArgb((int)Math.Round((r+m)*255),(int)Math.Round((g+m)*255),(int)Math.Round((b+m)*255));}
 public static Color At(byte[] light,byte[] rgb,int index,double seconds){if(light==null||rgb==null||index<0||index>=28)return Color.Transparent;int mode=light[2];if(mode==0||light[3]==0)return Color.FromArgb(20,20,20);double brightness=light[3]/4.0;if(mode==5)return Color.FromArgb((int)(rgb[index*3]*brightness),(int)(rgb[index*3+1]*brightness),(int)(rgb[index*3+2]*brightness));if(light[6]!=1)return Color.FromArgb(60,60,60);return Hsv(light[8]*360.0/255,light[9]/255.0,light[10]/255.0);}
}
}
