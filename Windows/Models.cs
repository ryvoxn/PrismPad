using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using System.Reflection;
sealed partial class ModelView {
 class Batch{
  public float cx,cy;public Color tone;public int id;public float[] v;public V[] projected;public int[] indices;
 }
 List<Batch> parts=new List<Batch>();
 public Color[] paint={Color.FromArgb(235,238,246),Color.FromArgb(205,210,225),Color.FromArgb(46,49,61),Color.FromArgb(220,223,232),Color.FromArgb(52,55,65),Color.FromArgb(36,38,47),Color.FromArgb(66,70,84),Color.FromArgb(145,150,163)};
 public bool studio;
 public Color studioLight=Color.DeepSkyBlue;
 void LoadDual(){
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Dual.mesh"))
  using(var r=new BinaryReader(stream))while(stream.Position<stream.Length){
   var b=new Batch();b.id=r.ReadInt32();int count=r.ReadInt32();int indexCount=r.ReadInt32();
   b.v=new float[count*6];b.projected=new V[count];b.indices=new int[indexCount];
   Buffer.BlockCopy(r.ReadBytes(count*24),0,b.v,0,count*24);
   Buffer.BlockCopy(r.ReadBytes(indexCount*4),0,b.indices,0,indexCount*4);if(b.id==14)SplitShoulder(b);else if(b.id==2)SplitButtons(b);else parts.Add(b);
  }
 }
 float fit=1,center=260;
 public Color bumper=Color.FromArgb(48,51,62);
 // Clip the original joined shoulder at the groove, closing each cut with a dark inset.
 void SplitShoulder(Batch source){
  for(int side=0;side<2;side++)for(int kind=0;kind<2;kind++){
   bool front=kind==1;var vertices=new List<float>(source.v);var indices=new List<int>();
   Func<int,float> distance=i=>(vertices[i*6+2]+40)*(front?1:-1)-1.6f;
   int hub=vertices.Count/6;
   vertices.AddRange(new float[]{side==0?-187:187,-140,front?-38.4f:-41.6f,0,0,front?-1:1});
   for(int i=0;i<source.indices.Length;i+=3){
    if((source.v[source.indices[i]*6]<0)!=(side==0))continue;
    int[] face=new int[4];int count=0,first=-1,last=-1;
    for(int j=0;j<3;j++){
     int a=source.indices[i+j],b=source.indices[i+(j+1)%3];float da=distance(a),db=distance(b);
     if(da>=0)face[count++]=a;
     if((da>=0)==(db>=0))continue;
     float f=da/(da-db);int cut=vertices.Count/6;
     for(int k=0;k<6;k++)vertices.Add(vertices[a*6+k]*(1-f)+vertices[b*6+k]*f);
     face[count++]=cut;if(da>=0)first=cut;else last=cut;
    }
    for(int j=2;j<count;j++)indices.AddRange(new[]{face[0],face[j-1],face[j]});
    if(first>=0&&last>=0)indices.AddRange(new[]{last,first,hub});
   }
   var remap=new Dictionary<int,int>();var unique=new List<float>();
   for(int j=0;j<indices.Count;j++){
    int old=indices[j],index;
    if(!remap.TryGetValue(old,out index)){
     index=unique.Count/6;remap.Add(old,index);for(int k=0;k<6;k++)unique.Add(vertices[6*old+k]);
    }
    indices[j]=index;
   }
   parts.Add(new Batch{id=20+side*2+kind,v=unique.ToArray(),indices=indices.ToArray(),projected=new V[unique.Count/6]});
  }
 }
 // Partition by mesh connectivity, never by the changing screen position.
 void SplitButtons(Batch b){
  int[] parent=new int[b.projected.Length];for(int i=0;i<parent.Length;i++)parent[i]=i;
  Func<int,int> root=i=>{while(parent[i]!=i)i=parent[i];return i;};
  for(int i=0;i<b.indices.Length;i+=3){
   int h=root(b.indices[i]);parent[root(b.indices[i+1])]=h;parent[root(b.indices[i+2])]=h;
  }
  var groups=new Dictionary<int,List<int>>();
  for(int i=0;i<b.indices.Length;i++){int k=root(b.indices[i]);if(!groups.ContainsKey(k))groups[k]=new List<int>();groups[k].Add(b.indices[i]);}
  foreach(var group in groups.Values){
   var remap=new Dictionary<int,int>();var points=new List<float>();float x0=500,x1=-500,y0=500,y1=-500;
   for(int j=0;j<group.Count;j++){
    int old=group[j],index;
    if(!remap.TryGetValue(old,out index)){
     index=points.Count/6;remap.Add(old,index);for(int k=0;k<6;k++)points.Add(b.v[6*old+k]);
     float x=b.v[6*old],y=b.v[6*old+1];x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y);
    }
    group[j]=index;
   }
   float cx=(x0+x1)/2,cy=(y0+y1)/2,dx=cx<0?cx+195:cx-192,dy=cy+102;
   int dir=Math.Abs(dx)>Math.Abs(dy)?(dx>0?1:3):(dy>0?2:0);
   parts.Add(new Batch{id=(cx<0?30:34)+dir,v=points.ToArray(),indices=group.ToArray(),projected=new V[points.Count/6],cx=cx,cy=cy});
  }
 }
 bool Down(int id){
  int k=(id-30)%4,hat=data[8]&15;
  if(id>=34)return Hit(8,128>>k);
  if(id>=30)return hat<8&&((hat-k*2+9)%8<=2);
  if(id>=20&&id<=23)return (id%2==1)?Hit(9,id==21?1:2):data[id==20?5:6]>4;
  return false;
 }
 static bool Mark(int id,float x,float y){
  float ax=Math.Abs(x),ay=Math.Abs(y);
  switch(id){
   case -1:return (ax<1.35&&y>=-7&&y<=2)||(ax<=5&&Math.Abs(y+7-ax)<1.6)||(ax<=9&&y>=0&&y<=7&&(ax>=6.7||y>=4.7));
   case -2:return (Math.Abs(x-3)<=7&&Math.Abs(y-2)<=6&&(Math.Abs(x-3)>=4.6||Math.Abs(y-2)>=3.6))||((x< -4||y< -4)&&Math.Abs(x+3)<=7&&Math.Abs(y+2)<=6&&(Math.Abs(x+3)>=4.6||Math.Abs(y+2)>=3.6));
   case -3:return ax<=8&&(ay<1.3||Math.Abs(ay-5)<1.25);
   case 34:return y>=-11&&y<=9&&(Math.Abs(ax-(y+10)*.56f)<1.45f||y>6&&ax<11);
   case 35:float r=x*x+y*y;return r>69&&r<130;
   case 36:return Math.Abs(ax-ay)<2&&ax<9&&ay<9;
   case 37:return Math.Max(ax,ay)>7&&Math.Max(ax,ay)<10;
   default:float d=id==30?-y:id==31?x:id==32?y:-x;return d>=-3&&d<9&&(id%2==0?ax:ay)<(9-d)*.68;
  }
 }
 // PlayStation US DualSense (Lang.T(341)). Display colors are approximations.
 public static readonly string[] Styles={(Lang.T(342)),(Lang.T(343)),(Lang.T(344)),(Lang.T(345)),(Lang.T(346)),(Lang.T(347)),(Lang.T(348)),(Lang.T(349)),(Lang.T(350)),(Lang.T(351)),(Lang.T(352)),(Lang.T(353)),(Lang.T(354)),(Lang.T(355)),(Lang.T(356)),(Lang.T(357)),(Lang.T(358)),(Lang.T(359)),(Lang.T(360))};
 static readonly int[] colors={0xebeef6,0x303139,0xbd1647,0x36c1f2,0xff3994,0x7444c6,0x797b80,0x2156d5,0xe22c30,0xc7ccd4,0x4b42bf,0xf7e6d8,0x28bda8,0xff263c,0x86fa23,0x1695ff,0xff7022,0x595b65,0x0bae70};
 public static Color Swatch(int i){return Color.FromArgb(colors[i]>>16,(colors[i]>>8)&255,colors[i]&255);}
 static Color Shade(Color c,double f){return Ink((int)(c.R*f),(int)(c.G*f),(int)(c.B*f));}
 public void Finish(int i){
  if(i==10){Indigo();return;}
  Color c=Swatch(i),black=Ink(30,31,40);
  bool neon=i>=13&&i<=15;
  paint=new Color[]{c,Shade(c,.89),black,neon||i==6?Ink(46,48,56):Shade(c,.88),Ink(42,43,50),Ink(32,33,41),neon?Ink(24,25,34):Shade(c,.97),Ink(173,175,189)};
  if(i==0){paint[1]=Ink(205,210,225);paint[3]=Ink(220,223,232);}
  bumper=Ink(48,51,62);studioLight=i==0||i==1||i==6||i==9?Color.DeepSkyBlue:c;
 }
 int FinishFor(int id,Color c){
  if(id!=6&&id!=7&&id!=17)return -1;
  for(int i=6;i<Styles.Length;i++){
   Color s=Swatch(i);
   if(c.ToArgb()==(id==6?s:id==7?Shade(s,.89):Shade(s,.97)).ToArgb())return i;
  }
  return -1;
 }
 static readonly int[] camo=MakeCamo();
 static int[] MakeCamo(){
  var random=new Random(1513);
  using(var b=new Bitmap(TW,TH))
  using(var canvas=Graphics.FromImage(b)){
   canvas.Clear(Ink(114,116,121));
   for(int j=0;j<248;j++){
    int x=random.Next(TW),y=random.Next(TH),shade=new[]{61,87,149,179}[j%4];
    var p=new Point[13];double r=random.Next(18,50);
    for(int i=0;i<p.Length;i++){
     double a=i*2*Math.PI/p.Length,d=r*(.45+random.NextDouble()*.73);
     p[i]=new Point(x+(int)(d*(Math.Cos(a)+.35*Math.Sin(a))),y+(int)(d*Math.Sin(a)*.73));
    }
    using(var brush=new SolidBrush(Ink(shade,shade+2,shade+6)))canvas.FillPolygon(brush,p);
   }
   var pixels=new int[TW*TH];var bits=b.LockBits(new Rectangle(0,0,TW,TH),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
   System.Runtime.InteropServices.Marshal.Copy(bits.Scan0,pixels,0,pixels.Length);b.UnlockBits(bits);return pixels;
  }
 } static int FinishPixel(int style,int rgb,float h,float gloss,float x,float y){
  int r=(rgb>>16)&255,g=(rgb>>8)&255,b=rgb&255;
  if(style==6)return camo[Math.Max(0,Math.Min(TW*TH-1,(int)y*TW+(int)x))];
  if(style==10){r=(int)(39+100*h);g=(int)(103-55*h);b=(int)(221-28*h);}
  if(style==11){r=255;g=(int)(244-55*h);b=(int)(210+30*h);}
  if(style==12){r=(int)(25+72*h);g=(int)(160+65*h);b=(int)(197-83*h);}
  if(style>=13&&style<=15){
   float f=Math.Max(0,Math.Min(1,(y-90)/230));f=f*f*(3-2*f);
   r=(int)(18+(r-18)*f);g=(int)(18+(g-18)*f);b=(int)(26+(b-26)*f);
  }
  int shine=(int)(gloss*(style>=16?157:100));
  return (Math.Min(255,r+shine)<<16)|(Math.Min(255,g+shine)<<8)|Math.Min(255,b+shine);
 }
 public void Indigo(){
  paint=new Color[]{Ink(75,66,191),Ink(63,57,168),Ink(25,23,48),Ink(65,55,138),Ink(39,37,60),Ink(30,28,49),Ink(62,54,164),Ink(170,165,224)};
  bumper=Ink(39,35,63);studioLight=Ink(117,119,255);
 }
 int renderKey;bool rendered;
 readonly PointF[] contacts=new PointF[2];
 int contactMask;
 void PositionContacts(){
  contactMask=0;
  if(alternate||carbon)return;
  for(int i=0;i<2;i++){
   int x,y;if(!Pad.Contact(data,i,out x,out y))continue;
   float fy=y/1079f;
   contacts[i]=new PointF(360+(2*x/1919f-1)*(110-15*fy),220-189+100*fy);
   contactMask|=1<<i;
  }
 }
 int TouchPixel(float u,float v,int color){
  for(int i=0;i<2;i++){
   if((contactMask&(1<<i))==0)continue;
   float x=u-contacts[i].X,y=v-contacts[i].Y,d=x*x+y*y;
   if(d<49)return i==0?0x38ffca:0xffbe46;
   if(d<81)return 0xffffff;
   if(d<121)return 0x101426;
  }
  return color;
 }
 bool NeedsFrame(){
  PositionContacts();
  int key=rotation.GetHashCode()^tilt.GetHashCode()*31;
  key=key*17+(alternate?1:0)+(gameSir?2:0)+(yellow?4:0);
  key=key*31+(carbon?1:0);key=key*31+light.ToArgb();key=key*31+bumper.ToArgb();
  foreach(var c in paint)key=key*31+c.ToArgb();
  for(int i=1;i<=10;i++)if(i!=7)key=key*31+data[i];
  key=key*31+contactMask;
  for(int i=0;i<2;i++)if((contactMask&(1<<i))!=0){
   key=key*31+(int)(contacts[i].X*4);key=key*31+(int)(contacts[i].Y*4);
  }
  if(rendered&&key==renderKey)return false;renderKey=key;rendered=true;return true;
 } void DualMesh(){
  if(parts.Count==0)LoadDual();
  float lo=1000,hi=-1000;
  foreach(var b in parts){
   int id=b.id;
   if(id==1)continue;
   Color c=paint[2];
   switch(id){
    case 0:c=yellow?Color.Yellow:paint[7];break;
    case 6:c=paint[0];break;
    case 7:c=paint[1];break;
    case 9:c=studio?studioLight:light;break;
    case 11:c=Hit(10,1)?mint:paint[7];break;
    case 12:case 13:c=paint[4];break;
    case 20:case 22:c=paint[5];break;
    case 21:case 23:c=bumper;break;
    case 17:c=Hit(10,2)?mint:paint[6];break;
    case 18:case 2:c=paint[3];break;
   }
   if(id>=30)c=paint[3];
   bool depressed=Down(id);
   int style=FinishFor(id,c);if(id==7&&c==Ink(63,57,168)||id==17&&c==Ink(62,54,164))style=10;
   b.tone=c;var pts=b.projected;var raw=b.v;
   for(int i=0,j=0;i<pts.Length;i++,j+=6){
    float x=raw[j],y=raw[j+1],z=raw[j+2];int stick=x<0?1:3;
    if(id==12||id==13){x+=(data[stick]-128)*.118f;y+=(data[stick+1]-128)*.118f;if(Hit(9,stick==1?64:128))z-=6;}
    if(id==20||id==22){
     double travel=data[id==20?5:6]/255.0,angle=-.10*travel;
     float a=y+105,d=z+45;
     y=(float)(-105+travel*15+a*Math.Cos(angle)-d*Math.Sin(angle));z=(float)(-45+a*Math.Sin(angle)+d*Math.Cos(angle));
    }
    if((id==21||id==23)&&depressed)y+=8;
    if(id>=30&&depressed){z-=5;y+=1;}
    double nx=raw[j+3],ny=raw[j+4],nz=raw[j+5];
    double facing=(nz*co-nx*si)*ct-ny*st;
    double diffuse=.61+.27*facing-.25*ny-.14*(nx*co+nz*si);
    pts[i]=Vertex(x,y,z,id==9?1:Math.Min(1,Math.Max(.32,diffuse)));
    if(style>=6){pts[i].finish=style;
     double side=nx*co+nz*si;
     double phase=.48+.33*side+.31*si+.18*x/310-.14*y/215+.18*(1-facing);
     pts[i].hue=(float)(1+Math.Max(0,Math.Min(1,phase)));
     double sheen=Math.Max(0,.86*facing-.36*side-.36*ny);
     pts[i].shine=(float)Math.Min(1,Math.Pow(sheen,16)*.86);
    }
   }
   for(int j=0;j<pts.Length;j++){if(pts[j].y<lo)lo=pts[j].y;if(pts[j].y>hi)hi=pts[j].y;}
  }
  fit=Math.Min(1,480/(hi-lo));center=(lo+hi)/2;
  foreach(var b in parts){
   int id=b.id;if(id==1)continue;
   var pts=b.projected;var raw=b.v;Color c=b.tone;
   for(int j=0;j<pts.Length;j++){pts[j].y=260+(pts[j].y-center)*fit;pts[j].x=420+(pts[j].x-420)*fit;}
   int[] f=b.indices;bool pressed=Down(id);int ink=(pressed||paint[3].GetBrightness()>.5?Ink(50,57,71):paper).ToArgb();
   for(int h=0;h<f.Length;h+=3){
    int a=f[h],u=a*6;V p=pts[a],q=pts[f[h+1]],t=pts[f[h+2]];
    if((q.x-p.x)*(t.y-p.y)-(q.y-p.y)*(t.x-p.x)>=0)continue;
    float x=raw[u],y=raw[u+1];
    bool active=pressed||id==18&&Hit(9,x<0?16:32)||id==13&&Hit(9,x<0?64:128);
    if(id>=30&&raw[u+5]+raw[f[h+1]*6+5]+raw[f[h+2]*6+5]>1.35f){
     p.u=x-b.cx;p.v=y-b.cy;
     int j=f[h+1]*6,k=f[h+2]*6;
     q.u=raw[j]-b.cx;q.v=raw[j+1]-b.cy;t.u=raw[k]-b.cx;t.v=raw[k+1]-b.cy;
     Tri(p,q,t,null,active?mint.ToArgb():c.ToArgb(),id,ink);
    }else Tri(p,q,t,null,active?mint.ToArgb():c.ToArgb(),id==17&&contactMask!=0?-4:0);
   }
  }
 }
}
partial class Prism {
 Panel designer=new Panel(),accessories=new Panel();
 Label accessoryInfo=new Label();
 void AccessoriesFor(Target[] items){
  string s="";
  foreach(var d in items)if(d.receiver)s+=d.name+("\n"+Lang.T(361)+"\n\n");
  accessoryInfo.Text=s==""?(Lang.T(362)):s;
 }
 internal static readonly string[] XboxStyles={"Original","Carbon Black","Robot White","Shock Blue","Pulse Red","Electric Volt","Deep Pink","Velocity Green","Astral Purple","Sky Cipher","Fire Vapor","Arctic Camo"};
 internal static Color[] XboxScheme(int index){
  if(index==0)return new Color[7];
  int[] fronts={0,0x25262a,0xf4f5f6,0x125ae8,0xe91529,0xd3fa25,0xef2183,0x169648,0x6632ae,0x43b8ff,0xe34828,0xdde5ea};
  int[] backs={0,0x202125,0xf4f5f6,0xf5f5f6,0xf5f5f6,0xf5f5f6,0xf5f5f6,0xf5f5f6,0xf5f5f6,0x153765,0x6b2020,0x525a64};
  Color dark=Color.FromArgb(25,26,29),accent=index==9?Color.Silver:index==10?Color.Maroon:index==11?Color.SlateGray:dark;
  return new[]{Color.FromArgb(fronts[index]|unchecked((int)0xff000000)),Color.FromArgb(backs[index]|unchecked((int)0xff000000)),dark,accent,dark,accent,dark};
 }
 bool xboxStudio;
 Panel xboxPanel=new Panel();
 void ChooseStudio(bool xbox){
  xboxStudio=xbox;
  designer.Visible=view.studio&&!xbox;
  xboxPanel.Visible=view.studio&&xbox;
 }
 void BuildStudio(){
  source.SelectedIndexChanged+=delegate{if(view.studio)ChooseStudio(source.SelectedIndex>0);};
  var nav=new Panel{Dock=DockStyle.Top,Height=50,BackColor=view.BackColor};
  var pages=new Control[]{tabs,designer,accessories,streamPage};var buttons=new Button[4];
  for(int i=0;i<4;i++){
   int j=i;
   buttons[i]=ActionButton(new[]{(Lang.T(363)),(Lang.T(364)),(Lang.T(365)),(Lang.T(366))}[i],5+i*125,6,120,i==0?blue:Color.FromArgb(42,49,67),delegate{
    for(int k=0;k<4;k++){pages[k].Visible=k==j;buttons[k].BackColor=k==j?blue:Color.FromArgb(42,49,67);}
    view.studio=j==1;ChooseStudio(source.SelectedIndex>0);if(j==2)ScanDevices();
    from=view.rotation;goal=from+Math.IEEERemainder((j==0&&(tabs.SelectedTab==triggers||tabs.SelectedTab==hair)?Math.PI:0)-from,2*Math.PI);startTime=animation.ElapsedMilliseconds;
   });nav.Controls.Add(buttons[i]);
  }
  foreach(Panel p in new[]{designer,accessories,streamPage,xboxPanel}){
   p.Bounds=new Rectangle(0,54,506,settingsPanel.Height-54);p.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Bottom;p.AutoScroll=true;p.Visible=false;settingsPanel.Controls.Add(p);
  }
  BuildStream();
  designer.Controls.Add(ActionButton("Xbox",22,456,146,blue,delegate{ChooseStudio(true);}));
  var xp=xboxPanel;
  xp.Controls.Add(new Label{Text="Xbox",Bounds=new Rectangle(22,20,240,40),Font=new Font("Segoe UI",18),ForeColor=Color.White});
  xp.Controls.Add(ActionButton("DualSense",300,14,166,blue,delegate{ChooseStudio(false);}));
  xp.Controls.Add(new Label{Text=Lang.T(372),Bounds=new Rectangle(22,66,450,36),ForeColor=Color.LightSteelBlue});
  var labels=new[]{Lang.T(374),Lang.T(375),Lang.T(378),"D-pad",Lang.T(382),Lang.T(37),Lang.T(461)};
  var xboxDefaults=new[]{Color.Red,Color.White,Color.FromArgb(26,26,26),Color.Black,Color.Black,Color.Black,Color.FromArgb(27,28,31)};
  var schemes=new ComboBox{AccessibleName=Lang.T(463)};
  List(schemes,177,232,293,XboxStyles);xp.Controls.Add(schemes);
  xp.Controls.Add(new Label{Text=Lang.T(463),Bounds=new Rectangle(177,205,290,25),ForeColor=Color.LightSteelBlue});
  var sw=new Button[7];
  Action updateXbox=delegate{for(int i=0;i<7;i++){
   Color c=view.xboxPaint[i].IsEmpty?xboxDefaults[i]:view.xboxPaint[i];
   sw[i].BackColor=c;sw[i].ForeColor=c.GetBrightness()>.6?Color.Black:Color.White;
  }};
  for(int i=0;i<7;i++){
   int index=i;
   sw[i]=ActionButton(labels[i],22+i%3*152,110+i/3*57,144,blue,delegate{
    using(var dlg=new ColorDialog{Color=sw[index].BackColor,FullOpen=true}){
     if(dlg.ShowDialog(this)==DialogResult.OK){schemes.SelectedIndex=-1;view.xboxPaint[index]=dlg.Color;updateXbox();}
    }
   });sw[i].Height=48;xp.Controls.Add(sw[i]);
  }
  updateXbox();
  schemes.SelectedIndexChanged+=delegate{if(schemes.SelectedIndex>=0){view.xboxPaint=XboxScheme(schemes.SelectedIndex);updateXbox();}};
  var xs=new ComboBox();List(xs,22,306,150,Lang.T(384),Lang.T(385),Lang.T(386),Lang.T(387));xp.Controls.Add(xs);
  var notice=new Label{Bounds=new Rectangle(22,435,440,70),ForeColor=Color.LightSteelBlue};xp.Controls.Add(notice);
  Action<bool> storeXbox=save=>{try{
   string path=Path.Combine(Application.StartupPath,"Xbox-Design-"+xs.SelectedIndex+".txt");
   if(save)File.WriteAllLines(path,Array.ConvertAll(view.xboxPaint,c=>c.IsEmpty?"default":c.ToArgb().ToString()));
   else{
    var lines=File.ReadAllLines(path);if(lines.Length!=7)throw new InvalidDataException();
    schemes.SelectedIndex=-1;view.xboxPaint=Array.ConvertAll(lines,line=>line=="default"?Color.Empty:Color.FromArgb(int.Parse(line)));updateXbox();
   }
   notice.Text=xs.Text+" "+Lang.T(save?390:391);
  }catch{notice.Text=Lang.T(save?392:393);}};
  xp.Controls.Add(ActionButton(Lang.T(97),184,300,134,blue,delegate{storeXbox(true);}));
  xp.Controls.Add(ActionButton(Lang.T(98),328,300,136,blue,delegate{storeXbox(false);}));
  xp.Controls.Add(ActionButton(Lang.T(394),22,366,210,blue,delegate{schemes.SelectedIndex=0;view.xboxPaint=new Color[7];updateXbox();notice.Text=Lang.T(395);}));
  xp.Controls.Add(ActionButton(Lang.T(396),244,366,220,blue,delegate{from=view.rotation;goal=from+Math.PI;startTime=animation.ElapsedMilliseconds;}));
  settingsPanel.Controls.Add(nav);nav.BringToFront();
  Action<Panel,string,int,int> title=(p,s,y,size)=>p.Controls.Add(new Label{Text=s,Bounds=new Rectangle(22,y,456,39),Font=new Font("Segoe UI",size),ForeColor=Color.White});
  title(accessories,(Lang.T(365)),17,19);
  title(accessories,(Lang.T(367)),72,12);
  accessoryInfo.Bounds=new Rectangle(24,116,450,184);accessoryInfo.ForeColor=Color.LightSteelBlue;accessories.Controls.Add(accessoryInfo);
  AccessoriesFor(new Target[0]);
  title(accessories,(Lang.T(368)),310,12);
  accessories.Controls.Add(new Label{Bounds=new Rectangle(24,354,452,130),ForeColor=Color.LightSteelBlue,Text=(Lang.T(369))});
  accessories.Controls.Add(ActionButton((Lang.T(370)),24,474,210,blue,delegate{ScanDevices();}));
  title(designer,(Lang.T(371)),16,17);
  title(designer,(Lang.T(372)),60,10);
  var presets=new ComboBox{AccessibleName=(Lang.T(373)),DropDownStyle=ComboBoxStyle.DropDownList,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=26,IntegralHeight=false,DropDownHeight=332,BackColor=Color.FromArgb(36,41,58),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
  presets.SetBounds(185,18,288,34);presets.Items.AddRange(ModelView.Styles);
  string[] names={(Lang.T(374)),(Lang.T(375)),(Lang.T(376)),(Lang.T(377)),(Lang.T(378)),(Lang.T(37)),(Lang.T(379)),(Lang.T(380)),(Lang.T(381)),(Lang.T(382))};
  var defaults=(Color[])view.paint.Clone();var chips=new Button[10];
  Action sync=delegate{for(int i=0;i<10;i++){
   Color c=i==9?view.bumper:i==8?view.studioLight:view.paint[i];chips[i].BackColor=c;chips[i].ForeColor=c.GetBrightness()>.6?Color.Black:Color.White;
  }};
  for(int i=0;i<10;i++){
   int j=i;
   chips[i]=ActionButton(names[i],22+(i%3)*154,96+54*(i/3),144,blue,delegate{
    using(var d=new ColorDialog{Color=chips[j].BackColor,FullOpen=true}){
     if(d.ShowDialog(this)!=DialogResult.OK)return;
     presets.SelectedIndex=-1;if(j==9)view.bumper=d.Color;else if(j==8)view.studioLight=d.Color;else view.paint[j]=d.Color;sync();
    }
   });chips[i].Height=46;designer.Controls.Add(chips[i]);
  }
  designer.Controls.Add(new Label{Text=(Lang.T(383)),Bounds=new Rectangle(176,276,292,26),ForeColor=Color.LightSteelBlue,TextAlign=ContentAlignment.MiddleRight});
  var slot=new ComboBox();List(slot,22,333,152,(Lang.T(384)),(Lang.T(385)),(Lang.T(386)),(Lang.T(387)));designer.Controls.Add(slot);
  var msg=new Label{Bounds=new Rectangle(23,510,440,65),ForeColor=Color.LightSteelBlue,Text=(Lang.T(388))};designer.Controls.Add(msg);
  Func<string> file=()=>Path.Combine(Application.StartupPath,"DualSense-Design-"+slot.SelectedIndex+".txt");
  Action<bool> profile=save=>{try{
   if(save){var a=Array.ConvertAll(chips,b=>b.BackColor.ToArgb().ToString());File.WriteAllLines(file(),a);}
   else{var a=File.ReadAllLines(file());if(a.Length!=9&&a.Length!=10)throw new InvalidDataException();
    var colors=Array.ConvertAll(a,x=>Color.FromArgb(int.Parse(x)));presets.SelectedIndex=-1;Array.Copy(colors,view.paint,8);view.studioLight=colors[8];view.bumper=a.Length==10?colors[9]:colors[5];sync();}
   msg.Text=slot.Text+(save?(" "+Lang.T(390)):(" "+Lang.T(391)));
  }catch{msg.Text=save?(Lang.T(392)):(Lang.T(393));}};
  designer.Controls.Add(ActionButton((Lang.T(97)),188,327,138,blue,delegate{profile(true);}));
  designer.Controls.Add(ActionButton((Lang.T(98)),336,327,138,blue,delegate{profile(false);}));
  designer.Controls.Add(ActionButton((Lang.T(394)),22,394,210,Color.FromArgb(47,53,72),delegate{presets.SelectedIndex=0;Array.Copy(defaults,view.paint,8);view.studioLight=Color.DeepSkyBlue;view.bumper=Color.FromArgb(48,51,62);sync();msg.Text=(Lang.T(395));}));
  designer.Controls.Add(ActionButton((Lang.T(396)),245,394,229,blue,delegate{from=view.rotation;goal=from+Math.PI;startTime=animation.ElapsedMilliseconds;}));
  presets.DrawItem+=(sender,e)=>{
   e.DrawBackground();if(e.Index<0){TextRenderer.DrawText(e.Graphics,(Lang.T(397)),e.Font,e.Bounds,e.ForeColor);return;}
   using(var brush=new SolidBrush(ModelView.Swatch(e.Index)))e.Graphics.FillEllipse(brush,e.Bounds.Left+8,e.Bounds.Top+4,17,17);
   TextRenderer.DrawText(e.Graphics,ModelView.Styles[e.Index],e.Font,new Point(e.Bounds.Left+33,e.Bounds.Top+3),e.ForeColor);
   e.DrawFocusRectangle();
  };
  presets.SelectionChangeCommitted+=delegate{
   int i=presets.SelectedIndex;if(i<0)return;
   view.Finish(i);sync();
   msg.Text=ModelView.Styles[i]+(i>=16?("   "+Lang.T(398)):i>=10&&i<=12?("   "+Lang.T(399)):("   "+Lang.T(400)));
  };
  designer.Controls.Add(presets);presets.BringToFront();presets.SelectedIndex=10;
  msg.Text=(Lang.T(401));
  view.Indigo();sync();
 }
}











