using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
sealed partial class ModelView {
 public bool carbon;
 readonly Dictionary<string,Batch> xboxParts=new Dictionary<string,Batch>();
 void LoadCarbon(){
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Carbon.mesh"))
  using(var r=new BinaryReader(stream))while(stream.Position<stream.Length){
   string name=r.ReadString();int n=r.ReadInt32(),m=r.ReadInt32();
   var b=new Batch{v=new float[n*6],projected=new V[n],indices=new int[m]};
   Buffer.BlockCopy(r.ReadBytes(n*24),0,b.v,0,n*24);
   Buffer.BlockCopy(r.ReadBytes(m*4),0,b.indices,0,m*4);
   xboxParts.Add(name,b);
  }
 }
 void CarbonMesh(){
  if(xboxParts.Count==0)LoadCarbon();
  foreach(var entry in xboxParts){
   string name=entry.Key;var b=entry.Value;var pts=b.projected;var raw=b.v;
   int col=0x393b40,button=0,stick=0,trigger=0;bool press=false,letter=false;
   switch(name){
    case "Face":col=0x52555b;break;
    case "Back":case "Battery":col=0x414349;break;
    case "LeftGrip":case "RightGrip":col=0x3c3f44;break;
    case "InkA":letter=true;col=0x93ef43;button=32;break;
    case "InkB":letter=true;col=0xff4742;button=64;break;
    case "InkX":letter=true;col=0x48abff;button=16;break;
    case "InkY":letter=true;col=0xffda35;button=128;break;
    case "A":button=32;break;case "B":button=64;break;case "X":button=16;break;case "Y":button=128;break;
    case "Hybrid":col=0x303337;press=(data[8]&15)<8;break;
    case "Menu":case "MenuLines":press=Hit(9,32);break;
    case "View":case "Windows":press=Hit(9,16);break;
    case "Guide":col=0xeeeef3;break;case "SphereX":col=0x121519;break;
    case "LStick":case "LPivot":stick=1;press=Hit(9,64);break;
    case "RStick":case "RPivot":stick=3;press=Hit(9,128);break;
    case "LB":press=Hit(9,1);break;case "RB":press=Hit(9,2);break;
    case "LT":trigger=5;break;case "RT":trigger=6;break;
    case "USB-CDark":case "AccessoryDark":col=0x111317;break;
    case "USB-C":case "Accessory":col=0x939497;break;
   }
   if(button!=0){press=Hit(8,button);if(!letter)col=0x222428;}
   if(stick!=0)col=0x2c3035;
   if(press||trigger!=0&&data[trigger]>12)col=mint.ToArgb()&0xffffff;
   if(press&&letter)col=0x131717;
   if(name=="Arrow"||name=="Tray"||name=="Windows"||name=="MenuLines")col=press?0x111111:0xf4f5f8;
   double angle=trigger==0?0:data[trigger]*.42/255.0,ca=Math.Cos(angle),sa=Math.Sin(angle);
   double hat=(data[8]&15)*Math.PI/4,hx=Math.Sin(hat),hy=-Math.Cos(hat);
   for(int i=0,j=0;i<pts.Length;i++,j+=6){
    double x=raw[j],y=raw[j+1],z=raw[j+2],nx=raw[j+3],ny=raw[j+4],nz=raw[j+5];
    if(stick!=0){double f=Math.Max(0,(z-52)/63);x+=f*(data[stick]-128)*.105;y+=f*(data[stick+1]-128)*.105;if(press)z-=4;}
    else if(trigger!=0){double u=y+169,v=z+11;y=-169+u*ca-v*sa;z=-11+u*sa+v*ca;double old=ny;ny=ny*ca-nz*sa;nz=old*sa+nz*ca;}
    else if(press){
     if(name=="Hybrid")z-=2+.091*((x+83)*hx+(y+4)*hy);
     else if(name=="LB"||name=="RB")y+=5;else z-=4;
    }
    double face=(nz*co-nx*si)*ct-ny*st,side=nx*co+nz*si;
    double l=.54+.37*face-.31*ny-.16*side+.28*Math.Pow(Math.Max(0,.79*face-.46*ny-.36*side),12);
    if(name=="Hybrid"){
     double a=Math.Abs(x+79.6),d=Math.Abs(y+4);
     l*=Math.Min(a,d)<16?1.24:.64;
     if(press)l*=Math.Max(.38,Math.Min(1,.62+((x+79.6)*hx+(y+4)*hy)*.018));
    }
    pts[i]=Vertex(x,y-9,z,letter?1:Math.Min(1,Math.Max(.25,l)));
   }
   var fcs=b.indices;
   for(int h=0;h<fcs.Length;h+=3){
    V p=pts[fcs[h]],q=pts[fcs[h+1]],t=pts[fcs[h+2]];
    if((q.x-p.x)*(t.y-p.y)-(q.y-p.y)*(t.x-p.x)<0)Tri(p,q,t,null,col);
   }
  }
 }
}