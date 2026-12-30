using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
sealed partial class ModelView {
 public bool carbon; public Color[] xboxPaint=new Color[7];
 readonly Dictionary<string,Batch> xboxParts=new Dictionary<string,Batch>();
 int[] xboxTexture,blackControls;
 int xboxWidth;
 void LoadCarbon(){
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Carbon.mesh"))
  using(var r=new BinaryReader(stream)){
   int height;
   using(var ms=new MemoryStream(r.ReadBytes(r.ReadInt32())))
   using(var image=new Bitmap(ms)){
    xboxWidth=image.Width;height=image.Height;
    xboxTexture=new int[xboxWidth*height];
    var bits=image.LockBits(new Rectangle(0,0,xboxWidth,height),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
    System.Runtime.InteropServices.Marshal.Copy(bits.Scan0,xboxTexture,0,xboxTexture.Length);
    image.UnlockBits(bits);
    // Keep the original atlas intact for the shell and ABXY.
    blackControls=new int[xboxTexture.Length];
    for(int i=0;i<xboxTexture.Length;i++){
     int red=(xboxTexture[i]>>16)&255;
     int gray=red<128?220-red:18+red/24;
     blackControls[i]=gray*0x010101;
    }
   }
   while(stream.Position<stream.Length){
    string key=r.ReadString();int n=r.ReadInt32(),m=r.ReadInt32();
    var b=new Batch{v=new float[n*8],projected=new V[n],indices=new int[m]};
    for(int k=0;k<6;k+=3)for(int i=0;i<n;i++){
     float f=k==0?115:1;
     b.v[i*8+k]=r.ReadSingle()*f;b.v[i*8+k+1]=-r.ReadSingle()*f;b.v[i*8+k+2]=r.ReadSingle()*f;
    }
    for(int i=0;i<n;i++){
     b.v[i*8+6]=1+Math.Max(0,Math.Min(1,r.ReadSingle()))*(xboxWidth-3);
     b.v[i*8+7]=1+Math.Max(0,Math.Min(1,r.ReadSingle()))*(height-3);
    }
    for(int i=0;i<m;i++)b.indices[i]=r.ReadUInt16();
    xboxParts.Add(key,b);
   }
  }
 }
 void CarbonMesh(){
  if(xboxParts.Count==0)LoadCarbon();
  foreach(var entry in xboxParts){
   string name=entry.Key.Substring(0,entry.Key.LastIndexOf('-'));var b=entry.Value;var pts=b.projected;var raw=b.v;
   int stick=0,trigger=0;bool press=false;
   switch(name){
    case "cross":press=Hit(8,32);break;case "circle":press=Hit(8,64);break;
    case "square":press=Hit(8,16);break;case "triangle":press=Hit(8,128);break;
    case "up":case "down":case "left":case "right":case "dpad":name="Hybrid";press=(data[8]&15)<8;break;
    case "options":press=Hit(9,32);break;case "create":press=Hit(9,16);break;
    case "left-stick":stick=1;press=Hit(9,64);break;
    case "right-stick":stick=3;press=Hit(9,128);break;
    case "l1":press=Hit(9,1);break;case "r1":press=Hit(9,2);break;
    case "l2":trigger=5;break;case "r2":trigger=6;break;
   }
   bool active=press||trigger!=0&&data[trigger]>12;
   double angle=trigger==0?0:data[trigger]*.42/255.0,ca=Math.Cos(angle),sa=Math.Sin(angle);
   double hat=(data[8]&15)*Math.PI/4,hx=Math.Sin(hat),hy=-Math.Cos(hat);
   for(int i=0,j=0;i<pts.Length;i++,j+=8){
    double x=raw[j],y=raw[j+1],z=raw[j+2],nx=raw[j+3],ny=raw[j+4],nz=raw[j+5];
    if(stick!=0){double f=Math.Max(0,(z-40)/55);x+=f*(data[stick]-128)*.105;y+=f*(data[stick+1]-128)*.105;if(press)z-=4;}
    else if(trigger!=0){double u=y+169,v=z+11;y=-169+u*ca-v*sa;z=-11+u*sa+v*ca;double old=ny;ny=ny*ca-nz*sa;nz=old*sa+nz*ca;}
    else if(press){
     if(name=="Hybrid")z-=2+.091*((x+83)*hx+(y+4)*hy);
     else if(name=="l1"||name=="r1")y+=5;else z-=4;
    }
    double face=(nz*co-nx*si)*ct-ny*st,side=nx*co+nz*si;
    double l=.54+.37*face-.31*ny-.16*side+.28*Math.Pow(Math.Max(0,.79*face-.46*ny-.36*side),12);
    pts[i]=Vertex(x,y,z,Math.Min(1,Math.Max(.35,l+.11)));pts[i].u=raw[j+6];pts[i].v=raw[j+7];
   }
   int[] surface=xboxTexture;
   if(stick!=0||name=="options"||name=="create"||name=="share"||name=="ps")surface=blackControls;
   int part=entry.Key=="shell-14249"?0:entry.Key=="shell-46718"?1:stick!=0?2:name=="Hybrid"?3:name=="l1"||name=="r1"?4:trigger!=0?5:name=="share"||name=="create"||name=="options"?6:-1;
   int mark=name=="share"?-1:name=="create"?-2:name=="options"?-3:0;
   Color paintColor=part<0?Color.Empty:xboxPaint[part];
   if(mark!=0){
    for(int i=0;i<pts.Length;i++){
     pts[i].u=raw[i*8]+(mark==-2?44:mark==-3?-40:0);
     pts[i].v=raw[i*8+1]+(mark==-1?74:mark==-2?105:106);
    }
    if(paintColor.IsEmpty)paintColor=Color.FromArgb(27,28,31);
   }
   if(!paintColor.IsEmpty)surface=null;
   Color tint=active?mint:paintColor;
   int ink=tint.GetBrightness()>.55?0x151619:0xffffff;
   var fcs=b.indices;
   for(int h=0;h<fcs.Length;h+=3){
    V p=pts[fcs[h]],q=pts[fcs[h+1]],t=pts[fcs[h+2]];
    if((q.x-p.x)*(t.y-p.y)-(q.y-p.y)*(t.x-p.x)<0)Tri(p,q,t,active?null:surface,tint.ToArgb(),mark,ink,xboxWidth);
   }
  }
 }
}