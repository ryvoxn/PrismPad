using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
partial class Prism {
 void Branding(){
  var assembly=typeof(Prism).Assembly;
  using(Stream stream=assembly.GetManifestResourceStream("PrismPad.ico"))
  using(Icon icon=new Icon(stream,32,32))Icon=(Icon)icon.Clone();
  using(Stream stream=assembly.GetManifestResourceStream("Original.png"))
  using(Bitmap original=new Bitmap(stream)){
   Bitmap brand=original.Clone(new Rectangle(99,112,1056,1056),original.PixelFormat);
   AboutPage(brand);
   SetupStage(brand);
  }
 }
}


