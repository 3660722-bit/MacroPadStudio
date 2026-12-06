using System;
using System.Drawing;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed partial class StudioForm {
 bool restartLanguage;
 static readonly Size DesignWindowSize=new Size(1400,1172);

 void AddLanguageMenu(ContextMenuStrip menu){
  var languages=new ToolStripMenuItem(L10n.T("Язык"));
  foreach(var language in new[]{new{Code="ru",Name="Русский"},new{Code="en",Name="English"}}){
   var item=new ToolStripMenuItem(language.Name){Checked=L10n.Language==language.Code};
   item.Click+=delegate{
    if(busy||L10n.Language==language.Code)return;
    try{L10n.Save(language.Code);}
    catch(Exception error){Error(error);return;}
    restartLanguage=true;
    exit=true;
    Close();
   };
   languages.DropDownItems.Add(item);
  }
  languages.DropDown.Renderer=menu.Renderer;
  menu.Items.Add(languages);
 }

 internal static Size WindowSizeFor(Size workingArea,int dpi){
  int margin=(int)Math.Round(12*dpi/96.0);
  return new Size(
   Math.Min((int)Math.Round(DesignWindowSize.Width*dpi/96.0),Math.Max(1,workingArea.Width-2*margin)),
   Math.Min((int)Math.Round(DesignWindowSize.Height*dpi/96.0),Math.Max(1,workingArea.Height-2*margin)));
 }
 void FitToScreen(){
  if(WindowState!=FormWindowState.Normal)return;
  var area=Screen.FromHandle(Handle).WorkingArea;
  var expected=WindowSizeFor(area.Size,DeviceDpi);
  if(Size!=expected)Size=expected;
  if(!area.Contains(Bounds))Location=new Point(
   Math.Max(area.Left,Math.Min(Left,area.Right-Width)),
   Math.Max(area.Top,Math.Min(Top,area.Bottom-Height)));
 }
}
}
