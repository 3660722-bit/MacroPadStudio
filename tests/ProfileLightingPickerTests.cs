using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MacroPadStudio;

static class ProfileLightingPickerTests {
 static void Check(bool ok,string message){
  if(!ok)throw new InvalidOperationException(message);
 }

 [STAThread] static void Main(){
  var catalog=PresetLibrary.BuiltIn().ToArray();
  using(var picker=new QuickPresetStrip(catalog,"Profile 2")){
   foreach(int side in new[]{40,64,96}){
    picker.Size=QuickPresetStrip.PickerSize(side);
    picker.PerformLayout();
    var viewport=picker.Controls.OfType<Panel>().Single();
    var content=viewport.Controls.OfType<Panel>().Single();
    var tiles=content.Controls.OfType<QuickPresetTile>().ToArray();
    Check(viewport.Size==new Size(4*side,6*side),"Four columns, six complete rows");
    Check(tiles.Select(t=>t.Preset).SequenceEqual(catalog),"Catalog order");
    picker.RevealActive(catalog[0].Name,null);
    Check(content.Top==0,"First page");
    for(int i=0;i<24;i++){
     Check(tiles[i].Bounds==new Rectangle(i%4*side,i/4*side,side,side),"Tile geometry");
    }
    var next=picker.Controls.OfType<PresetPageArrow>().OrderBy(a=>a.Left).Last();
    next.PerformClick();
    Check(content.Top==-6*side,"Next page advances 24 cards");
    picker.RevealActive(catalog.Last().Name,null);
    Check(tiles.Last().Bottom+content.Top<=viewport.Height,"Active preset visible on last page");
   }
   int choices=0;
   picker.Chosen+=p=>{Check(p==catalog[0],"Chosen preset identity");choices++;};
   picker.RevealActive(catalog[0].Name,null);
   var tile=picker.Controls.OfType<Panel>().Single().Controls.OfType<Panel>().Single().Controls.OfType<QuickPresetTile>().First();
   Check(choices==0,"Browsing cannot apply presets");
   tile.PerformClick();
   Check(choices==1,"One click, one choice");
  }
  var caption=new Label();
  var thumbnail=new QuickPresetTile{OpensPicker=true};
  using(var view=new DeviceView(caption,thumbnail)){
   foreach(var size in new[]{new Size(380,480),new Size(650,735),new Size(800,890)}){
    view.Size=size;
    Check(view.ClientRectangle.Contains(thumbnail.Bounds)&&thumbnail.Height>0,"Preview fits");
    Check(caption.Right<thumbnail.Left&&caption.Top==thumbnail.Top,"Caption and preview share footer");
    Check(view.Elements.All(e=>e.Bottom<thumbnail.Top),"Footer stays below controls");
   }
  }
  Console.WriteLine("PASS profile preview layout, 4x6 grid, paging, active preset and single-click selection");
 }
}
