using System.Drawing.Imaging;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Collections.Generic;

sealed partial class ModelView : Control {
 public byte[] input;
 public bool live,alternate,yellow;
 public Color light;
 public string device=(Lang.T(306));
 public string connection="";
 public bool gameSir,empty;public double rotation,tilt=.19;
 double co,si;
 static Color Ink(int r,int g,int b){return Color.FromArgb(r,g,b);}
 Color paper=Ink(208,219,236),edge=Ink(110,129,161),dark=Ink(23,30,45),mint=Ink(79,232,204);
 Graphics g;
 public ModelView(){DoubleBuffered=true;ResizeRedraw=true;BackColor=Ink(13,17,27);}
 PointF P(double x,double y,double z){
  return new PointF((float)(x*co),(float)y);
 
 }
 void LabelAt(string title,float x,float y,float size,Color color,bool bold){
  using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var b=new SolidBrush(color))using(var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})g.DrawString(title,f,b,x,y,sf);
 }
 void Poly(Color c,params PointF[] pts){using(var b=new SolidBrush(c))g.FillPolygon(b,pts);}
 void Line(Color c,float w,params PointF[] pts){using(var pen=new Pen(c,w){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})g.DrawLines(pen,pts);}
 PointF[] Ring(double x,double y,double z,double rx,double ry){
  PointF[] p=new PointF[44];
  for(int i=0;i<p.Length;i++){double a=i*2*Math.PI/p.Length;p[i]=P(x+rx*Math.Cos(a),y+ry*Math.Sin(a),z);}
  return p;
 }
 void Disc(double x,double y,double z,double r,Color c){Poly(c,Ring(x,y,z,r,r));}
 void Key(double x,double y,double z,double r,string name,bool down){
  Disc(x,y,z,r+3,Ink(9,14,26));Disc(x,y,z+4,r,down?mint:Ink(57,68,91));
  if(Math.Abs(co)>.52){PointF p=P(x,y,z+4);LabelAt(name,p.X,p.Y,(float)Math.Min(20,r*1.13),down?dark:paper,true);}
 }
 void Stick(int x,int y,int offset,bool press){
  Disc(x,y,42,56,Ink(12,18,30));Disc(x,y,43,49,edge);Disc(x,y,44,46,dark);
 }
 static readonly byte[] neutral={0,128,128,128,128,0,0,0,8,0,0};
 byte[] data;
 bool Hit(int n,int mask){return (data[n]&mask)!=0;}
 void OffsetFront(){
  for(int s=-1;s<=1;s+=2){
   Poly(Ink(35,41,54),P(s*273,-43,41),P(s*289,10,41),P(s*300,82,41),P(s*294,145,41),P(s*274,160,41),P(s*241,130,41),P(s*207,81,41));
   Line(edge,2,P(s*271,-38,42),P(s*206,80,42));
   for(int j=0;j<9;j++)Line(Ink(65,73,86),2,P(s*(230+j*4),80+j*5,43),P(s*(267+j*2),8+j*12,43));
   Key(s*59,-57,46,13,s<0?"⧉":"≡",Hit(9,s<0?16:32));
  }
  Disc(0,-95,46,24,dark);Disc(0,-95,47,19,paper);
  Line(dark,4,P(-13,-107,48),P(0,-99,48),P(12,-83,48));
  Line(dark,4,P(13,-107,48),P(0,-99,48),P(-12,-83,48));
  Key(0,-30,46,11,"•",false);
  if(gameSir)Key(0,38,46,12,"M",false);
  Disc(-109,23,43,53,dark);
  int hat=data[8]&15;
  for(int i=0;i<4;i++){
   Direction(i,hat<8&&((hat-i*2+8)%8<=1||(hat-i*2+8)%8==7));
   double a=i*Math.PI/2;
   FaceButton(i,198+(int)(Math.Sin(a)*44),-56-(int)(Math.Cos(a)*44),Hit(8,new[]{128,64,32,16}[i]));
  }
  Stick(-200,-64,1,Hit(9,64));Stick(109,23,3,Hit(9,128));
 }
 void Direction(int i,bool pressed){
  int x=alternate?-109:-216,y=alternate?23:-53;
  double a=i*Math.PI/2,c=Math.Cos(a),s=Math.Sin(a);
  Func<double,double,PointF> D=(u,v)=>P(x+u*c+v*s,y+u*s-v*c,pressed?44:49);
  PointF[] shape={D(0,5),D(-15,20),D(-15,43),D(-12,48),D(12,48),D(15,43),D(15,20),D(0,5)};
  Line(dark,5,shape);Poly(pressed?mint:Ink(216,224,238),shape);
  Poly(Ink(89,99,119),D(-7,30),D(7,30),D(0,39));
 }
 void FaceButton(int i,int x,int y,bool pressed){
  if(alternate){Key(x,y,45,19,new[]{"Y","B","A","X"}[i],pressed);return;}
  int z=pressed?44:49;
  Disc(x,y+2,43,21,dark);Disc(x,y,z,19,Ink(156,168,187));
  Disc(x,y-1,z,17.6,pressed?mint:Ink(236,241,248));
  Func<int,int,PointF> Q=(u,v)=>P(x+u,y-1+v,z);
  Color k=pressed?dark:Ink(74,84,104);
  switch(i){
   case 0:Line(k,2.2f,Q(0,-10),Q(10,7),Q(-10,7),Q(0,-10));break;
   case 1:Line(k,2.2f,Ring(x,y-1,z,9,9));break;
   case 2:Line(k,2.4f,Q(-7,-7),Q(7,7));Line(k,2.4f,Q(7,-7),Q(-7,7));break;
   case 3:Line(k,2.2f,Q(-8,-8),Q(8,-8),Q(8,8),Q(-8,8),Q(-8,-8));break;
  }
 }
 void Front(){
  if(alternate){OffsetFront();return;}
  for(int side=-1;side<=1;side+=2){
   Poly(Ink(30,34,45),P(side*144,-124,41),P(side*129,-24,41),P(side*177,57,41),P(side*186,69,41),P(side*156,71,41),P(side*74,66,41));
  }
  Poly(dark,P(-148,-129,41),P(148,-129,41),P(116,33,41),P(75,68,41),P(-75,68,41),P(-116,33,41));
  Color glow=light;
  for(int s=-1;s<=1;s+=2){
   var pts=new[]{P(138*s,-115,44),P(116*s,-38,44),P(96*s,-28,44)};
   Line(Color.FromArgb(68,glow),19,pts);Line(glow,7,pts);
   Line(dark,15,P(155*s,-114,45),P(155*s,-99,45));
   Line(Hit(9,s<0?16:32)?mint:paper,11,P(155*s,-114,45),P(155*s,-99,45));
   for(int k=-1;k<=1;k++)Line(dark,1.8f,P(155*s+k*5,-133,45),P(155*s+k*7,-139,45));
  }
  Poly(Hit(10,2)?mint:Ink(52,65,88),P(-129,-122,45),P(129,-122,45),P(109,-39,45),P(91,-32,45),P(-91,-32,45),P(-109,-39,45));
  for(int row=0;row<3;row++)for(int col=-5+row;col<=5-row;col++)Disc(col*6,-26+row*5,46,1.6,Ink(5,8,12));
  Color home=Hit(10,1)?mint:Ink(160,167,181);
  Poly(home,P(-6,-9,47),P(4,-6,47),P(9,-3,47),P(10,1,47),P(9,5,47),P(6,6,47),P(3,5,47),P(3,-2,47),P(2,-4,47),P(1,-4,47),P(0,-3,47),P(0,17,47),P(-6,15,47));
  Poly(home,P(-8,4,47),P(-18,8,47),P(-20,10,47),P(-18,12,47),P(-12,14,47),P(-8,14,47),P(-8,11,47),P(-13,11,47),P(-14,10,47),P(-8,8,47));
  Poly(home,P(2,9,47),P(9,7,47),P(15,7,47),P(20,9,47),P(20,11,47),P(17,13,47),P(3,18,47),P(2,15,47),P(14,11,47),P(14,10,47),P(10,10,47),P(2,13,47));if(!alternate){
   Line(Ink(7,11,19),14,P(-16,34,45),P(16,34,45));
   Line(yellow?Color.Yellow:Ink(163,175,193),8,P(-16,34,46),P(16,34,46));
   Color mark=Ink(186,197,217);
   Line(mark,4,P(0,47,45),P(0,52,45));
   Line(mark,1.5f,P(-5,51,45),P(-4,55,45),P(0,57,45),P(4,55,45),P(5,51,45));
   Line(mark,1.5f,P(0,57,45),P(0,60,45));
   Line(mark,1.7f,P(-7,59,45),P(7,45,45));
  }
  int hat=data[8]&15;
  for(int i=0;i<4;i++){
   double a=i*Math.PI/2;
   int dx=(int)(Math.Sin(a)*42),dy=(int)(-Math.Cos(a)*42);
   Direction(i,hat<8&&((hat-i*2+8)%8<=1||(hat-i*2+8)%8==7));
   FaceButton(i,216+dx,-53+dy,Hit(8,new[]{128,64,32,16}[i]));
  }
  Stick(alternate?-210:-100,alternate?-85:26,1,Hit(9,64));Stick(100,26,3,Hit(9,128));
 }
 void DualBack(){
  Color seam=Ink(137,147,166),shell=Ink(224,228,236);
  for(int s=-1;s<=1;s+=2){
   Func<double,double,PointF> B=(x,y)=>P(s*x,y,-43);
   PointF[] grip={B(169,-61),B(197,-50),B(245,-57),B(271,-81),B(284,-41),B(298,20),B(307,88),B(305,137),B(291,166),B(267,166),B(237,141),B(191,76),B(162,46),B(145,5),B(146,-30)};
   Poly(Ink(203,210,222),grip);
   Line(seam,2,B(268,-83),B(249,-58),B(219,-49),B(176,-54),B(155,-39),B(147,-12),B(153,23),B(173,54),B(202,85),B(233,135));
   for(int j=0;j<37;j++){
    double y=-39+j*5,lo=174+Math.Max(0,y)*.68,hi=275+(y+39)*.13;
    for(double x=lo+(j%2)*2.5;x<hi;x+=5){var dot=B(x,y);g.FillEllipse(Brushes.LightSlateGray,dot.X,dot.Y,.85f,.85f);}
   }
   Line(shell,4,B(269,-61),B(281,-13),B(293,63),B(293,120));
   Line(seam,2,B(28,-108),B(98,-109),B(143,-116),B(167,-126));
   Poly(Ink(121,132,151),B(151,-125),B(172,-144),B(242,-141),B(265,-107),B(257,-78),B(240,-65),B(190,-65),B(166,-75));
   Line(dark,22,B(175,-128),B(241,-128));
   Line(Ink(64,71,85),4,B(175,-136),B(238,-136));
  }
  Line(seam,18,P(-13,-113,-45),P(13,-113,-45));
  Line(dark,12,P(-13,-113,-46),P(13,-113,-46));
  Line(edge,3,P(-10,-113,-47),P(10,-113,-47));
  Disc(-101,-12,-45,4,seam);Disc(-101,-12,-46,2.3,dark);
  if(co<-.72){
   Color print=Ink(109,118,135);
   PointF m=P(0,-72,-45);
   LabelAt("SONY",m.X,m.Y,17,print,true);
   m=P(0,-50,-45);LabelAt("DualSense  Wireless Controller",m.X,m.Y,9,print,true);
   m=P(0,-36,-45);LabelAt("PS5",m.X,m.Y,8,print,false);
   for(int j=0;j<4;j++)for(int k=-3;k<=3;k++)Line(seam,1,P(k*22-8,-23+j*4,-45),P(k*22+7,-23+j*4,-45));
   m=P(0,8,-45);LabelAt("•   •   •",m.X,m.Y,10,print,true);
  }
  Line(seam,10,P(-27,48,-43),P(27,48,-43));
  Line(dark,6,P(-25,48,-44),P(25,48,-44));
  for(int i=-1;i<=1;i++)Disc(i*8,48,-45,2,Ink(208,175,114));
 }
 void Back(){
  if(!alternate){DualBack();return;}
  Poly(Ink(87,105,137),P(-135,-63,-42),P(135,-63,-42),P(101,43,-42),P(-101,43,-42));
  for(int s=-1;s<=1;s+=2){
   Line(edge,4,P(198*s,31,-42),P(245*s,102,-42),P(274*s,155,-42));
   Disc(170*s,-18,-42,6,dark);Disc(278*s,137,-42,6,dark);

  }
  if(gameSir)for(int s=-1;s<=1;s+=2){Line(dark,28,P(s*165,-49,-49),P(s*195,32,-49));Line(edge,4,P(s*165,-49,-50),P(s*195,32,-50));}
  if(co<-.6)LabelAt(gameSir?"G7 PRO":alternate?"XINPUT":"DualSense",0,-18,15,paper,true);
 }
 // Software triangle rasterizer. Depth and UV coordinates belong to the same model at all angles.
 const int W=840,H=520,TW=720,TH=440;
 int[] pixels=new int[W*H],skin=new int[TW*TH],rearSkin=new int[TW*TH];
 float[] depth=new float[W*H];
 Bitmap frame=new Bitmap(W,H),map=new Bitmap(TW,TH);
 int cachedBack=-1;
 double ct,st;
 struct V {public int finish;public float x,y,z,u,v,l,hue,shine;}
 V Vertex(double x,double y,double z,double brightness){
  double a=x*co+z*si,b=z*co-x*si,d=b*ct-y*st,k=1950/(1950-d);
  return new V{x=(float)(420+a*k),y=(float)(260+(y*ct+b*st)*k),z=(float)(d+600),u=(float)(360+x),v=(float)(220+y),l=(float)brightness};
 }
 void Tri(V a,V b,V c,int[] tex,int color,int cap=0,int ink=0,int stride=TW){
  float bx=b.x-a.x,by=b.y-a.y,cx=c.x-a.x,cy=c.y-a.y,det=bx*cy-cx*by;
  if(Math.Abs(det)<.001)return;
  int left=Math.Max(0,(int)Math.Min(a.x,Math.Min(b.x,c.x))),right=Math.Min(W-1,(int)Math.Max(a.x,Math.Max(b.x,c.x)));
  int top=Math.Max(0,(int)Math.Min(a.y,Math.Min(b.y,c.y))),bottom=Math.Min(H-1,(int)Math.Max(a.y,Math.Max(b.y,c.y)));
  float du=cy/det,dv=-by/det;
  for(int y=top;y<=bottom;y++){
   float u=((left-a.x)*cy-(y-a.y)*cx)/det,v=((y-a.y)*bx-(left-a.x)*by)/det;
   for(int x=left;x<=right;x++,u+=du,v+=dv){
    if(u<-.0002f||v<-.0002f||u+v>1.0002f)continue;
    float w=1-u-v,z=a.z*w+b.z*u+c.z*v;int i=y*W+x;
    if(depth[i]>=z)continue;
    depth[i]=z;
    int rgb=tex==null?color:tex[(int)(a.v*w+b.v*u+c.v*v)*stride+(int)(a.u*w+b.u*u+c.u*v)];
    if(a.hue>0){
     float h=a.hue*w+b.hue*u+c.hue*v-1,gloss=a.shine*w+b.shine*u+c.shine*v;
     rgb=FinishPixel(a.finish,rgb,h,gloss,a.u*w+b.u*u+c.u*v,a.v*w+b.v*u+c.v*v);    }
    if(cap==-4)rgb=TouchPixel(a.u*w+b.u*u+c.u*v,a.v*w+b.v*u+c.v*v,rgb);else if(cap!=0&&Mark(cap,a.u*w+b.u*u+c.u*v,a.v*w+b.v*u+c.v*v))rgb=ink;
    int l=(int)(255*(a.l*w+b.l*u+c.l*v));
    pixels[i]=unchecked((int)0xff000000)|((((rgb&0xff00ff)*l)>>8)&0xff00ff)|((((rgb&0xff00)*l)>>8)&0xff00);
   }
  }
 }
 void Quad(V a,V b,V c,V d,int[] tex,int color){Tri(a,b,c,tex,color);Tri(a,c,d,tex,color);}
 void PaintMap(bool back){
  double save=co;Graphics old=g;co=back?-1:1;
  using(var canvas=Graphics.FromImage(map)){
   g=canvas;g.SmoothingMode=SmoothingMode.AntiAlias;
   g.Clear(alternate?Ink(84,91,105):Ink(244,246,251));g.TranslateTransform(360,220);
   if(back)Back();else Front();
  }
  co=save;g=old;
  var bits=map.LockBits(new Rectangle(0,0,TW,TH),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
  Marshal.Copy(bits.Scan0,back?rearSkin:skin,0,TW*TH);map.UnlockBits(bits);
  if(back)for(int j=0;j<TH;j++)Array.Reverse(rearSkin,j*TW,TW);
 }
 static double[] xpos={0,75,107,140,160,177,199,222,243,261,279,294,305,315,321,324};
 static double[] upper={-136,-137,-139,-144,-149,-152,-154,-151,-143,-128,-100,-56,-11,37,86,115};
 static double[] lower={64,74,78,77,72,69,88,122,153,174,184,185,181,169,151,115};
 static double Eval(double x,double[] values){
  int i=1;while(i<xpos.Length-1&&x>xpos[i])i++;
  double f=(x-xpos[i-1])/(xpos[i]-xpos[i-1]);return values[i-1]+f*(values[i]-values[i-1]);
 }
 static double Pow(double x,double p){return Math.Sign(x)*Math.Pow(Math.Abs(x),p);}
 void Shell3(){
  const int N=60;V[] old=new V[N+1],row=new V[N+1];
  for(int j=-81;j<=81;j++){
   double x=j*4,r=Math.Abs(x),top=Eval(r,upper),bottom=Eval(r,lower);
   double rim=Math.Sqrt(Math.Max(0,1-Math.Pow(r/324,14)));
   double grip=Math.Min(1,Math.Max(0,(r-140)/95));
   for(int i=0;i<=N;i++){
    double a=Math.PI*2*i/N,ny=Pow(-Math.Cos(a),.66),nz=Pow(Math.Sin(a),.65);
    double y=top+(ny+1)*.5*(bottom-top);
    double bend=grip*Math.Pow(Math.Max(0,(y+40)/225),1.52);
    double z=(43+grip*23-19*bend)*rim*nz-94*bend;
    double light=.52+.44*Math.Abs(nz)-.09*ny+.04*Math.Cos(a*4);
    row[i]=Vertex(x,y,z,Math.Min(1,light*(.61+.39*rim)));
    if(j>-81&&i>0)Quad(old[i-1],old[i],row[i],row[i-1],i<=N/2?skin:rearSkin,0);
   }
   var tmp=old;old=row;row=tmp;
  }
 }
 void Part(double x,double y,double z,double rx,double ry,double rz,double angle,Color color,double power){
  V[] prev=new V[29],row=new V[29];double ca=Math.Cos(angle),sa=Math.Sin(angle);
  for(int j=0;j<=10;j++){
   double b=(j-5)*Math.PI/10,r=Math.Pow(Math.Max(0,Math.Cos(b)),power),h=Pow(Math.Sin(b),power);
   for(int i=0;i<=28;i++){
    double a=i*Math.PI/14,u=Pow(Math.Cos(a),power)*r,v=Pow(Math.Sin(a),power)*r;
    row[i]=Vertex(x+u*rx,y+v*ry*ca-h*rz*sa,z+v*ry*sa+h*rz*ca,Math.Min(1,.72+.19*Math.Abs(h)-.18*v-.08*u));
    if(i>0&&j>0)Quad(prev[i-1],prev[i],row[i],row[i-1],null,color.ToArgb());
   }
   var tmp=prev;prev=row;row=tmp;
  }
 }
 void Hardware(int s){
  bool left=s<0,offset=alternate&&left;
  int n=left?1:3;double x=offset?-200:105*s,y=offset?-64:26;
  double dx=(data[n]-128)*.135,dy=(data[n+1]-128)*.135;
  bool click=Hit(9,left?64:128);
  double baseZ=offset?61:43,cap=baseZ+(click?28:36);
  Part(x+dx*.5,y+dy*.5,baseZ+9,23,23,22,0,dark,1);
  Part(x+dx,y+dy,cap,36,36,12,0,click?mint:Ink(64,74,95),.72);
  Part(x+dx,y+dy,cap+11,29,29,3,0,Ink(35,42,57),.8);
  Part(x+dx,y+dy,cap+14,24,24,2,0,Ink(60,68,83),.9);
  double pull=data[left?5:6]/255.0;
  bool bump=Hit(9,left?1:2);
  Part(205*s,-148+(bump?6:0),23,51,24,25,-.17,bump?mint:Ink(48,53,66),.54);
  Part(204*s,-126+pull*14,-59+pull*18,44,49,29,.42+pull*.58,Ink(40,46,60),.62);
  Part(204*s,-156+pull*33,-77+pull*2,36,5,7,.42+pull*.58,pull>.01?mint:edge,.65);
 }
 void DrawModel(){
  double pitch=tilt-.13;ct=Math.Cos(pitch);st=Math.Sin(pitch);
  if(NeedsFrame()){
  if(alternate&&!carbon)PaintMap(false);int style=alternate?(gameSir?2:1):0;if(alternate&&!carbon&&cachedBack!=style){PaintMap(true);cachedBack=style;}
  Array.Clear(depth,0,depth.Length);Array.Clear(pixels,0,pixels.Length);
  if(carbon)CarbonMesh();else if(alternate){Shell3();Hardware(-1);Hardware(1);}else DualMesh();
  var bits=frame.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
  Marshal.Copy(pixels,0,bits.Scan0,W*H);frame.UnlockBits(bits);}
  float zoom=(float)(1-.12*Math.Abs(si)-.77*Math.Abs(si*st)-.22*Math.Abs(st));
  var state=g.Save();if(!alternate){zoom*=.92f;g.TranslateTransform(0,-12);}g.ScaleTransform(zoom,zoom);
  g.DrawImage(frame,-420,-260,840,520);
  if(alternate&&!carbon&&Math.Abs(co)>.65)for(int s=-1;s<=1;s+=2){
   bool front=co>0;
   double v=data[s<0?5:6]/255.0;
   V m=front?Vertex(s*205,-156+(Hit(9,s<0?1:2)?6:0),47,1):Vertex(s*204,-125+v*12,-87+v*17,1);
   LabelAt((s<0?"L":"R")+(alternate?(front?"B":"T"):(front?"1":"2")),m.x-420,m.y-260,front?11:14,paper,true);
  }
  g.Restore(state);
 }
 protected override void Dispose(bool disposing){if(disposing){frame.Dispose();map.Dispose();}base.Dispose(disposing);}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);if(Width<40||Height<40)return;
  g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  data=input??neutral;co=Math.Cos(rotation);si=Math.Sin(rotation);
  float scale=Math.Min(Width/840f,Height/648f);
  g.TranslateTransform(Width/2f,Height/2f);g.ScaleTransform(scale,scale);
  LabelAt(device,0,-290,29,paper,true);
  LabelAt(connection,0,-249,17,input==null?edge:mint,false);
  using(var pen=new Pen(Color.FromArgb(30,121,167,218),1)){
   for(int j=-3;j<=3;j++)g.DrawLine(pen,-375,j*65,375,j*65);
   for(int j=-5;j<=5;j++)g.DrawLine(pen,j*65,-195,j*65,195);
  }
  if(empty)return;
  DrawModel();
  for(int s=-1;s<=1;s+=2){
   int x=s*(co<0?-241:241),v=data[s<0?5:6],offset=s<0?1:3;
   LabelAt((alternate?(s<0?"LT   ":"RT   "):(s<0?"L2   ":"R2   "))+(input==null?"--":Math.Round(v*100/255.0)+"%"),x,225,19,paper,true);
   Line(dark,9,new PointF(x-103,252),new PointF(x+103,252));
   if(v>0)Line(mint,9,new PointF(x-103,252),new PointF(x-103+206*v/255f,252));
   LabelAt(input==null?"":string.Format("X  {0,4}    Y  {1,4}",data[offset]-128,data[offset+1]-128),x,285,16,edge,false);
  }
  LabelAt(live?(Lang.T(315)):alternate?"XINPUT":(Lang.T(316)),0,226,15,edge,true);
  Line(light,12,new PointF(-55,253),new PointF(55,253));
  LabelAt(alternate?(Lang.T(317)):ColorTranslator.ToHtml(light),0,285,16,paper,true);
 }
}
partial class Prism {
 [StructLayout(LayoutKind.Sequential)] struct XState { public uint packet;public ushort keys;public byte lt,rt;public short lx,ly,rx,ry; }
 [DllImport("xinput1_4.dll")] static extern uint XInputGetState(uint slot,out XState state);
 [StructLayout(LayoutKind.Sequential)] struct XBattery { public byte type,level; }
 [StructLayout(LayoutKind.Sequential,Size=20)] struct XCapabilities { public byte type,subtype;public ushort flags; }
 [DllImport("xinput1_4.dll")] static extern uint XInputGetBatteryInformation(uint slot,byte device,out XBattery battery);
 [DllImport("xinput1_4.dll")] static extern uint XInputGetCapabilities(uint slot,uint flags,out XCapabilities caps);
 static XBattery ReadBattery(uint slot,out bool wireless){
  wireless=false;
  var battery=new XBattery();
  try{
   if(XInputGetBatteryInformation(slot,0,out battery)!=0)battery=new XBattery();
   if(battery.type==2||battery.type==3)wireless=true;
   else if(battery.type!=1){
    XCapabilities caps;
    wireless=XInputGetCapabilities(slot,0,out caps)==0&&(caps.flags&0x0002)!=0;
   }
  }catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
  return battery;
 }
 void RecordXbox(InputCapture run,XState x,long now){
  lock(run){
   run.Timing.Add(Stopwatch.GetTimestamp());
   run.Samples.Observe(run,testing?now:animation.ElapsedMilliseconds,StickPoint.Xbox(x.lx,x.ly),StickPoint.Xbox(x.rx,x.ry),x.lt,x.rt);
  }
 }
 void StartXbox(int slot){
  ClearReadings();
  var run=new InputCapture(slot);
  capture=run;
  if(!testing)PollXbox(run,XInputGetState);
 }
 delegate uint XboxRead(uint slot,out XState state);
 void PollXbox(InputCapture run,XboxRead read){
  int busy=0;
  xboxTimer=new System.Threading.Timer(delegate{
   if(capture!=run||System.Threading.Interlocked.Exchange(ref busy,1)!=0)return;
   try{
    XState x;
    if(read((uint)(run.Slot-1),out x)==0)RecordXbox(run,x,animation.ElapsedMilliseconds);
   }finally{System.Threading.Interlocked.Exchange(ref busy,0);}
  },null,4,4);
 }
 byte[] ReadSlot(uint slot){
  var run=capture;
  XState x;var bytes=ReadSlot(slot,out x);
  if(bytes!=null&&run!=null&&run.Slot==slot+1)RecordXbox(run,x,animation.ElapsedMilliseconds);
  return bytes;
 }
 static byte[] ReadSlot(uint slot,out XState x){
  x=new XState();
  try{if(XInputGetState(slot,out x)!=0)return null;}catch(DllNotFoundException){return null;}
  byte[] b=new byte[11];
  b[1]=(byte)((x.lx+32768)>>8);b[2]=(byte)((32767-x.ly)>>8);b[3]=(byte)((x.rx+32768)>>8);b[4]=(byte)((32767-x.ry)>>8);
  b[5]=x.lt;b[6]=x.rt;
  int[] directions={8,0,4,8,6,7,5,8,2,1,3,8,8,8,8,8};
  b[8]=(byte)(directions[x.keys&15]|((x.keys&0x1000)!=0?32:0)|((x.keys&0x2000)!=0?64:0)|((x.keys&0x4000)!=0?16:0)|((x.keys&0x8000)!=0?128:0));
  b[9]=(byte)(((x.keys>>8)&3)|((x.keys&16)<<1)|((x.keys&32)>>1)|(x.keys&192));return b;
 }
 ModelView view=new ModelView();Panel stage=new Panel(),settingsPanel=new Panel();
 ComboBox source=new ComboBox();Button full;
 Timer redraw=new Timer{Interval=30};
 volatile Pad readerPad;string watching;
 bool fullScreen;Rectangle normalBounds;FormWindowState previousState;
 Stopwatch animation=Stopwatch.StartNew();double from,goal,tiltFrom=.19,tiltGoal=.19;long startTime,nextRead;
 protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
  if(keyData==Keys.F11||(keyData==Keys.Escape&&fullScreen)){ToggleFull();return true;}
  return base.ProcessCmdKey(ref msg,keyData);
 }
 void ToggleFull(){
  if(!fullScreen){
   previousState=WindowState;normalBounds=WindowState==FormWindowState.Normal?Bounds:RestoreBounds;
   Rectangle screen=Screen.FromControl(this).Bounds;
   WindowState=FormWindowState.Normal;FormBorderStyle=FormBorderStyle.None;Bounds=screen;
  }else{FormBorderStyle=FormBorderStyle.Sizable;Bounds=normalBounds;WindowState=previousState;}
  fullScreen=!fullScreen;full.Text=fullScreen?Lang.T(319):Lang.T(320);
 }
 void SetupStage(Bitmap brand){
  SuspendLayout();
  FormBorderStyle=FormBorderStyle.Sizable;MaximizeBox=true;
  var area=Screen.PrimaryScreen.WorkingArea;
  MinimumSize=new Size(Math.Min(area.Width,930),Math.Min(area.Height,660));
  ClientSize=new Size(Math.Min(1290,area.Width-25),Math.Min(768,area.Height- 50));
  Controls.Remove(tabs);
  settingsPanel.Dock=DockStyle.Right;settingsPanel.Width=506;settingsPanel.BackColor=BackColor;
  settingsPanel.Controls.Add(tabs);tabs.Dock=DockStyle.None;tabs.Size=new Size(506,604);
  settingsPanel.Resize+=delegate{tabs.Top=Math.Max(50,(settingsPanel.Height-tabs.Height+50)/2);};
  stage.BackColor=view.BackColor;stage.Dock=DockStyle.Fill;
  var top=new Panel{Height=92,Dock=DockStyle.Top,BackColor=view.BackColor};
  top.Controls.Add(new PictureBox{Image=brand,Bounds=new Rectangle(10,-23,140,140),SizeMode=PictureBoxSizeMode.Zoom,AccessibleName="PrismPad"});
  source.SetBounds(161,32,190,32);source.DropDownStyle=ComboBoxStyle.DropDownList;
  source.Items.AddRange(new string[]{"DualSense","","","",""});source.DropDownWidth=245;source.SelectedIndex=0;
  source.SelectedIndexChanged+=delegate{if(syncSlots||source.SelectedIndex<0)return;if(source.SelectedIndex>0&&source.Text.Length==0){source.SelectedIndex=streamSlot;return;}streamSlot=source.SelectedIndex;StopWatching();RestartCapture();triggers.Enabled=hair.Enabled=source.SelectedIndex==0;};
  top.Controls.Add(source);Lang.Install(top,this);
  full=ActionButton(Lang.T(320),0,25,152,blue,delegate{ToggleFull();});top.Controls.Add(full);
  top.Resize+=delegate{full.Left=top.Width-164;source.Width=Math.Min(202,Math.Max(105,full.Left-175));};
  var foot=new Label{Text=(Lang.T(326)),Height=48,Dock=DockStyle.Bottom,TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.LightSteelBlue};
  view.Dock=DockStyle.Fill;stage.Controls.Add(view);stage.Controls.Add(top);stage.Controls.Add(foot);
  Controls.Add(stage);Controls.Add(settingsPanel);stage.BringToFront();ResumeLayout(true);BuildStudio();
  bool dragging=false;Point origin=Point.Empty;double yaw=0,pitch=0;
  view.Cursor=Cursors.Hand;
  Action reset=delegate{
   dragging=false;view.Capture=false;
   from=view.rotation;tiltFrom=view.tilt;tiltGoal=.19;
   double dest=tabs.SelectedTab==triggers||tabs.SelectedTab==hair?Math.PI:0;
   goal=from+Math.IEEERemainder(dest-from,Math.PI*2);
   startTime=animation.ElapsedMilliseconds;
  };
  view.MouseDown+=(sender,e)=>{
   if(e.Button!=MouseButtons.Left)return;
   if(e.Clicks==2){reset();return;}
   dragging=true;origin=e.Location;view.Capture=true;
   yaw=from=goal=view.rotation;pitch=tiltFrom=tiltGoal=view.tilt;
  };
  view.MouseMove+=(sender,e)=>{
   if(!dragging)return;
   from=goal=view.rotation=yaw+(e.X-origin.X)*2*Math.PI/Math.Max(240,view.Width);
   tiltFrom=tiltGoal=view.tilt=Math.Max(-.24,Math.Min(.52,pitch+(e.Y-origin.Y)*1.4/view.Height));
   view.Invalidate();
  };
  view.MouseUp+=delegate{dragging=false;view.Capture=false;};
  view.MouseCaptureChanged+=delegate{if(!view.Capture)dragging=false;};
  tabs.SelectedIndexChanged+=delegate{reset();};  redraw.Tick+=delegate{RefreshStage();};redraw.Start();
 }
 Endpoint micWatch;long micCheck;bool? lastMute;bool lampFailed;
 void RefreshMute(long now,Target selected){
  bool pressed=readerPad.TakeMicPress();
  if(pressed||now>=micCheck){
   micCheck=now+350;
   try{
    if(micWatch==null){
     micWatch=new Endpoint(Controllers.AudioIds(selected)[1],1);
     if(!micWatch.Ready)throw new InvalidOperationException();
    }
    micWatch.Read();
    // Respect an endpoint change already made by another handler of this press.
    if(pressed && !readerPad.lost && lastMute.HasValue && lastMute.Value==micWatch.muted)
     micWatch.Toggle();
    if(lastMute!=micWatch.muted)lampFailed=!readerPad.SetMicLamp(micWatch.muted);
    lastMute=micWatch.muted;
   }catch{
    if(micWatch!=null)micWatch.Dispose();
    micWatch=null;lastMute=null;micCheck=now+3000;
   }
  }
  view.yellow=lastMute==true;
  view.connection+=lastMute==null?("   "+Lang.T(327)):view.yellow?("   "+Lang.T(328)):("   "+Lang.T(329));
  if(lampFailed)view.connection+=("   "+Lang.T(330));
 }
 void StopWatching(){
  if(micWatch!=null)micWatch.Dispose();
  micWatch=null;micCheck=0;lastMute=null;view.yellow=false;
  if(readerPad!=null)readerPad.Dispose();readerPad=null;watching=null;nextRead=0;view.input=null;
 }
 long nextSlotCheck;
 static bool UseCarbon(int index,Target device,bool studio){
  return !studio&&(index>0||device!=null&&!device.sony&&!device.receiver&&device.xbox);
 }
 bool syncSlots;
 static string SlotLabel(int mask,int i){return (mask&(1<<(i-1)))==0?"":"XInput "+i+" · Series X";}
 void SyncSlots(long now){
  if(now<nextSlotCheck||source.DroppedDown)return;
  nextSlotCheck=now+750;
  int mask=0;
  for(int i=0;i<4;i++)if(ReadSlot((uint)i)!=null)mask|=1<<i;
  syncSlots=true;
  try{
   for(int i=1;i<=4;i++){
    string label=SlotLabel(mask,i);
    if((string)source.Items[i]!=label)source.Items[i]=label;
   }
  }finally{syncSlots=false;}
  int active=streamSlot;
  if(active>0&&SlotLabel(mask,active)=="")active=0;
  if(active==0&&!known.Exists(d=>d.sony)&&mask!=0){
   active=1;while(SlotLabel(mask,active)=="")active++;
  }
  if(source.SelectedIndex!=active)source.SelectedIndex=active;
 }
 void RefreshStage(){
  if(WindowState==FormWindowState.Minimized && source.SelectedIndex>0){
   if(capture!=null)ClearReadings();
   return;
  }
  long now=animation.ElapsedMilliseconds;
  double t=Math.Min(1,(now-startTime)/650.0);view.tilt=tiltFrom+(tiltGoal-tiltFrom)*t*t*(3-2*t);view.rotation=from+(goal-from)*t*t*(3-2*t);
  SyncSlots(now);
  Target selected=this.selected!=null&&this.selected.sony?this.selected:known.Find(d=>d.sony);
  view.carbon=view.studio?xboxStudio:UseCarbon(source.SelectedIndex,selected,view.studio);
  view.gameSir=!view.carbon&&selected!=null&&!selected.receiver&&selected.name.StartsWith("GameSir G7 Pro");
  view.empty=selected==null&&source.SelectedIndex==0;
  view.alternate=source.SelectedIndex>0||selected!=null&&!selected.sony;
  view.live=false;view.light=Color.FromArgb(61,73,97);
  if(source.SelectedIndex>0){
   XState raw;
   view.input=ReadSlot((uint)(streamSlot-1),out raw);
   UpdateDiagnostics(now,streamSlot,raw,view.input!=null,null);
   view.device=view.carbon?source.Text:view.gameSir?(Lang.T(331)+"   ")+source.Text:source.Text+("   "+Lang.T(332));
   view.empty=view.input==null;view.connection=view.input==null?(Lang.T(333)):(Lang.T(334));
  }else{
   string id=selected!=null&&selected.sony?selected.id:null;
   bool collectDiagnostics=diagnostics.Visible&&WindowState!=FormWindowState.Minimized;
   if(id!=watching)StopWatching();
   else if(readerPad!=null&&readerPad.lost){
    // Back off if a paired device remains enumerated but cannot be read.
    StopWatching();watching=id;nextRead=now+1000;
   }
   if(id!=null&&readerPad==null&&now>=nextRead){
    watching=id;nextRead=now+2400;readerPad=Pad.Find(true,id);
    if(readerPad==null)readerPad=Pad.FindBluetoothInput(id);
    if(readerPad!=null){
     readerPad.track=true;
     if(collectDiagnostics)StartHid(readerPad);
     readerPad.Listen();
    }
   }
   view.device=selected==null?(Lang.T(335)):selected.name;
   view.input=readerPad==null?null:readerPad.buttons;
   UpdateDiagnostics(now,0,new XState(),false,readerPad);
   view.connection=readerPad!=null&&readerPad.Bluetooth?(view.input==null?Lang.T(493):view.input.Length==11?Lang.T(547):Lang.T(492)):
    view.input!=null?(Lang.T(336)):id!=null?(Lang.T(337)):(Lang.T(338));
   if(view.input!=null&&!readerPad.Bluetooth)RefreshMute(now,selected);else view.yellow=false;
   if(id!=null&&lights.ContainsKey(id)){
    Light l=lights[id];view.live=l.handle!=null;view.light=view.live?l.last:selected==this.selected?current:l.style.color;
   }
  }
  if(view.studio){
    if(view.alternate!=xboxStudio)view.input=null;
    view.empty=false;view.alternate=xboxStudio;view.device=xboxStudio?"Xbox":"DualSense";view.connection=(Lang.T(339));view.live=false;view.light=view.studioLight;
   }else if(view.empty){view.device=(Lang.T(338));view.connection="";}
   if(WindowState!=FormWindowState.Minimized)view.Invalidate();
 }
}



















