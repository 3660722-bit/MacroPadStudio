using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;

namespace MacroPadStudio {
public static class StudioIcon {
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
 static GraphicsPath Round(RectangleF r,float radius){var p=new GraphicsPath();float d=radius*2;p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
 public static Icon Create(){using(var bitmap=new Bitmap(64,64))using(var g=Graphics.FromImage(bitmap)){g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.Transparent);using(var p=Round(new RectangleF(4,6,56,53),10))using(var b=new SolidBrush(Color.FromArgb(25,25,25)))g.FillPath(b,p);using(var p=Round(new RectangleF(7,5,50,49),9))using(var pen=new Pen(Color.FromArgb(232,232,232),3))g.DrawPath(pen,p);using(var p=Round(new RectangleF(13,10,38,35),5))using(var b=new SolidBrush(Color.FromArgb(52,52,52)))g.FillPath(b,p);using(var f=new Font("Segoe UI",23,FontStyle.Bold,GraphicsUnit.Pixel))using(var b=new SolidBrush(Color.White))using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})g.DrawString("M",f,b,new RectangleF(12,8,40,37),format);using(var pen=new Pen(Color.FromArgb(68,214,44),4)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;g.DrawLine(pen,20,50,44,50);}IntPtr handle=bitmap.GetHicon();try{using(var icon=Icon.FromHandle(handle))return (Icon)icon.Clone();}finally{DestroyIcon(handle);}}}
 public static void Save(string path){Directory.CreateDirectory(Path.GetDirectoryName(path));using(var icon=Create())using(var stream=File.Create(path))icon.Save(stream);}
}
}
