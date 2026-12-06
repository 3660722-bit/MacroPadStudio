using System.Drawing;
namespace MacroPadStudio {
static class RasterArrows {
 static readonly Image Cw=Read("CwNormal"),Ccw=Read("CcwNormal"),CwSelected=Read("CwSelected"),CcwSelected=Read("CcwSelected");
 public static readonly Image Up=Read("Up"),Down=Read("Down");
 static Image Read(string name){using(var s=typeof(RasterArrows).Assembly.GetManifestResourceStream("MacroPadStudio.Arrow"+name)){using(var image=Image.FromStream(s))return new Bitmap(image);}}
 public static Image Get(bool clockwise,bool selected){return clockwise?(selected?CwSelected:Cw):(selected?CcwSelected:Ccw);}
}
}
