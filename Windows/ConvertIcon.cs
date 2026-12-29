using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
class ConvertIcon {
 static void Main(){
  using(var source=new Bitmap("Original.png"))
  using(var emblem=source.Clone(new Rectangle(298,345,656,349),source.PixelFormat))
  using(var file=new BinaryWriter(File.Create("PrismPad.ico"))){
   int[] sizes={16,20,24,32,40,48,64,96,128,256};
   file.Write((ushort)0);file.Write((ushort)1);file.Write((ushort)sizes.Length);
   int offset=6+16*sizes.Length;
   var images=new System.Collections.Generic.List<byte[]>();
   foreach(int size in sizes){
    using(var bitmap=new Bitmap(size,size))
    using(var g=Graphics.FromImage(bitmap))
    using(var memory=new MemoryStream()){
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.PixelOffsetMode=PixelOffsetMode.HighQuality;
     int height=(int)Math.Round(size*349.0/656);
     g.DrawImage(emblem,new Rectangle(0,(size-height)/2,size,height));
     bitmap.Save(memory,ImageFormat.Png);
     if(size==128)bitmap.Save("IconPreview.png",ImageFormat.Png);
     byte[] data=memory.ToArray();images.Add(data);
     file.Write((byte)size);file.Write((byte)size);file.Write((ushort)0);
     file.Write((ushort)1);file.Write((ushort)32);file.Write(data.Length);file.Write(offset);offset+=data.Length;
    }
   }
   foreach(byte[] data in images)file.Write(data);
  }
 }
}
