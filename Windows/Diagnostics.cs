using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// Preserve device counts alongside the display coordinates. Positive Y points up.
struct StickPoint {
 public readonly int RawX,RawY;
 public readonly double X,Y;
 public double Radius {get{return Math.Sqrt(X*X+Y*Y);}}
 StickPoint(int x,int y,double nx,double ny){RawX=x;RawY=y;X=nx;Y=ny;}
 static double Scale(int value,int half){return value/(double)(value<0?half:half-1);}
 public static StickPoint Sony(byte x,byte y){
  return new StickPoint(x,y,Scale(x-128,128),-Scale(y-128,128));
 }
 public static StickPoint Xbox(short x,short y){
  return new StickPoint(x,y,Scale(x,32768),Scale(y,32768));
 }
}

sealed class StickStats {
 public StickPoint Current;
 public double MinX,MaxX,MinY,MaxY,Peak;
 public int Samples,RestSamples,Covered;
 double restSum;
 public double Mean {get{return RestSamples==0?double.NaN:restSum/RestSamples;}}
 public bool OutsideZone(double zone){return RestSamples>0&&Mean>zone;}
 public const int Sectors=36;
 public readonly StickPoint[] Rim=new StickPoint[Sectors];
 public double Error {
  get {
   if(Covered!=Sectors)return double.NaN;
   double total=0;
   foreach(var point in Rim)total+=Math.Abs(point.Radius-1);
   return total/Sectors;
  }
 }
 public void ClearCenter(){RestSamples=0;restSum=Peak=0;}
 public void CopyTo(StickStats view){
  view.Current=Current;view.Samples=Samples;
  view.MinX=MinX;view.MaxX=MaxX;view.MinY=MinY;view.MaxY=MaxY;
  view.Peak=Peak;view.restSum=restSum;view.RestSamples=RestSamples;
  view.Covered=Covered;Array.Copy(Rim,view.Rim,Sectors);
 }
 public void ClearCircle(){Array.Clear(Rim,0,Sectors);Covered=0;}
 public void Add(StickPoint p,bool center,bool circle){
  Current=p;
  if(Samples++==0){MinX=MaxX=p.X;MinY=MaxY=p.Y;}
  MinX=Math.Min(MinX,p.X);MaxX=Math.Max(MaxX,p.X);
  MinY=Math.Min(MinY,p.Y);MaxY=Math.Max(MaxY,p.Y);
  if(!center&&!circle)return;
  double radius=p.Radius;
  if(center){RestSamples++;restSum+=radius;Peak=Math.Max(Peak,radius);}
  // One observed outermost point per direction. Do not limit diagonal travel.
  if(circle&&radius>=.25){
   double angle=Math.Atan2(p.Y,p.X);
   int sector=(int)Math.Floor((angle+Math.PI)*Sectors/(2*Math.PI))%Sectors;
   if(radius>Rim[sector].Radius){
    if(Rim[sector].Radius==0)Covered++;
    Rim[sector]=p;
   }
  }
 }
}

sealed class TriggerStats {
 public int Current=-1,Peak;
 int sum,count;
 public double Rest {get{return count==0?double.NaN:(double)sum/count;}}
 public void ClearRest(){sum=count=0;}
 public void CopyTo(TriggerStats view){
  view.Current=Current;view.Peak=Peak;view.sum=sum;view.count=count;
 }
 public void Add(byte value,bool resting){
  Current=value;Peak=Math.Max(Peak,value);
  if(resting){sum+=value;count++;}
 }
 public bool Active(decimal threshold){return Current*100>=threshold*255;}
}

sealed class StickSession {
 public StickStats Left=new StickStats(),Right=new StickStats();
 public TriggerStats LT=new TriggerStats(),RT=new TriggerStats();
 public bool Centering,Circling,TestingTriggers;
 public bool Live {get{return owner!=null;}}
 public const int RestMs=2000;
 object owner;
 long last,started;
 public void CopyTo(StickSession view){
  view.owner=owner;view.Centering=Centering;view.Circling=Circling;view.TestingTriggers=TestingTriggers;
  Left.CopyTo(view.Left);Right.CopyTo(view.Right);LT.CopyTo(view.LT);RT.CopyTo(view.RT);
 }
 public void Reset(){
  owner=null;Centering=Circling=TestingTriggers=false;
  Left=new StickStats();Right=new StickStats();
  LT=new TriggerStats();RT=new TriggerStats();
 }
 public void StartCenter(bool triggers=false){
  if(!Live||Circling)return;
  TestingTriggers=triggers;
  if(triggers){LT.ClearRest();RT.ClearRest();}
  else{Left.ClearCenter();Right.ClearCenter();}
  Centering=true;started=-1;
 }
 public void ToggleCircle(){
  if(!Live||Centering)return;
  Circling=!Circling;
  if(Circling){Left.ClearCircle();Right.ClearCircle();}
 }
 public void Observe(object device,long now,StickPoint left,StickPoint right,byte lt=0,byte rt=0){
  if(device==null){if(Live)Reset();return;}
  if(Live&&(!object.Equals(device,owner)||now-last>500))Reset();
  owner=device;last=now;
  if(Centering&&started<0)started=now;
  Left.Add(left,Centering&&!TestingTriggers,Circling);
  Right.Add(right,Centering&&!TestingTriggers,Circling);
  LT.Add(lt,Centering&&TestingTriggers);
  RT.Add(rt,Centering&&TestingTriggers);
  if(Centering&&now-started>=RestMs)Centering=false;
 }
}

class DiagnosticPlot : Control {
 public Color Accent;
 public bool Measuring;
 protected static readonly Color Muted=Color.FromArgb(175,189,215);
 protected static readonly Color Amber=Color.FromArgb(255,190,96);
 public DiagnosticPlot(){
  DoubleBuffered=true;BackColor=Color.FromArgb(28,35,53);ForeColor=Color.White;
 }
 protected void Row(Graphics g,int y,string text,Color color){
  TextRenderer.DrawText(g,text,Font,new Rectangle(2,y,Width-4,23),color,
   TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
 }
 protected static string Percent(double x){return (100*x).ToString("0.0")+"%";}
}

sealed class TriggerPlot : DiagnosticPlot {
 public TriggerStats Stats;
 public readonly NumericUpDown Zone=new NumericUpDown{Value=5},Threshold=new NumericUpDown{Minimum=1,Value=50};
 public TriggerPlot(string name){
  AccessibleName=name;
  AddSetting(Zone,529,209);AddSetting(Threshold,530,245);
 }
 void AddSetting(NumericUpDown field,int id,int y){
  var label=new Label{Text=Lang.T(id),Bounds=new Rectangle(8,y+3,145,24)};
  field.SetBounds(154,y,66,26);field.AccessibleName=AccessibleName+" "+label.Text;
  field.ValueChanged+=delegate{Invalidate();};
  Controls.AddRange(new Control[]{label,field});
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;var s=Stats;
  Row(g,6,AccessibleName,Accent);
  if(s==null||s.Current<0){Row(g,84,Lang.T(470),Muted);return;}
  int width=Width-24;
  Row(g,35,s.Current+" / 255    "+Percent(s.Current/255.0),ForeColor);
  g.FillRectangle(Brushes.DarkSlateGray,12,70,width,24);
  using(var fill=new SolidBrush(Accent))g.FillRectangle(fill,12,70,width*s.Current/255f,24);
  using(var zone=new SolidBrush(Color.FromArgb(155,Amber)))g.FillRectangle(zone,12,70,width*(float)Zone.Value/100,24);
  float mark=12+width*(float)Threshold.Value/100;
  g.DrawLine(Pens.White,mark,64,mark,100);
  bool active=s.Active(Threshold.Value);
  Row(g,104,Lang.T(active?531:532),active?Accent:Muted);
  string rest=Measuring?"…":double.IsNaN(s.Rest)?"—":Percent(s.Rest/255);
  Row(g,137,Lang.T(527)+"   "+rest,!Measuring&&s.Rest*100>(double)Zone.Value*255?Amber:ForeColor);
  Row(g,166,Lang.T(528)+"   "+Percent(s.Peak/255.0),ForeColor);
 }
}

// Render only observed values. In particular, an empty plot has no center marker.
sealed class StickPlot : DiagnosticPlot {
 public StickStats Stats;
 public double Zone;
 protected override void OnPaint(PaintEventArgs e){
  var s=Stats;if(s==null)return;
  Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  Row(g,0,AccessibleName,Accent);
  const float r=60,y=87;
  float x=Width/2f,z=(float)Zone*r;
  using(var grid=new Pen(Color.FromArgb(72,87,114)))
  using(var edge=new Pen(Color.FromArgb(143,162,196),1.5f))
  using(var zone=new SolidBrush(Color.FromArgb(65,Amber)))
  using(var mark=new SolidBrush(Accent)){
   g.DrawRectangle(grid,x-r,y-r,2*r,2*r);
   g.DrawLine(grid,x-r,y,x+r,y);g.DrawLine(grid,x,y-r,x,y+r);
   g.DrawEllipse(edge,x-r,y-r,2*r,2*r);
   if(z>0){g.FillEllipse(zone,x-z,y-z,2*z,2*z);g.DrawEllipse(Pens.Goldenrod,x-z,y-z,2*z,2*z);}
   foreach(var a in s.Rim)if(a.Radius>0)
    g.FillEllipse(mark,x+(float)a.X*r-2,y-(float)a.Y*r-2,4,4);
   if(s.Samples>0){
    float px=x+(float)s.Current.X*r,py=y-(float)s.Current.Y*r;
    using(var line=new Pen(Accent,2))g.DrawLine(line,x,y,px,py);
    g.FillEllipse(Brushes.White,px-6,py-6,12,12);
    g.FillEllipse(mark,px-4,py-4,8,8);
   }
  }
  if(s.Samples==0){Row(g,164,Lang.T(470),Muted);return;}
  Row(g,151,"X "+s.Current.RawX+"     Y "+s.Current.RawY,ForeColor);
  Row(g,172,"X "+Percent(s.Current.X)+"    Y "+Percent(s.Current.Y),Accent);
  Row(g,193,"X   "+Percent(s.MinX)+" … "+Percent(s.MaxX),Muted);
  Row(g,214,"Y   "+Percent(s.MinY)+" … "+Percent(s.MaxY),Muted);
  string drift=Lang.T(471)+"  ";
  if(Measuring)drift+="…";
  else if(s.RestSamples==0)drift+="—";
  else drift+=Percent(s.Mean)+"  /  "+Percent(s.Peak);
  bool warning=!Measuring&&s.OutsideZone(Zone);
  Row(g,235,(warning?"!  ":"")+drift,warning?Amber:ForeColor);
  string circle=s.Covered==StickStats.Sectors?Lang.T(488)+"  "+Percent(s.Error):
   Lang.T(472)+"  "+s.Covered+"/"+StickStats.Sectors;
  Row(g,256,circle,Accent);
 }
}

// One accumulator per selected source. Only the UI touches the display copy.
sealed class InputCapture {
 public readonly int Slot;
 public readonly StickSession Samples=new StickSession();
 public readonly InputTiming Timing=new InputTiming();
 public InputCapture(int slot){Slot=slot;}
 public void Hid(byte[] b,long tick){
  lock(this){
   Timing.Add(tick);
   Samples.Observe(this,(long)(tick*(1000.0/Stopwatch.Frequency)),StickPoint.Sony(b[1],b[2]),StickPoint.Sony(b[3],b[4]),b[5],b[6]);
  }
 }
}

sealed class InputTiming {
 const int Capacity=128;
 readonly Queue<double> intervals=new Queue<double>(Capacity);
 long last=-1;
 public void Add(long tick){
  lock(intervals){
   if(last>=0){
    double ms=(tick-last)*1000.0/Stopwatch.Frequency;
    if(ms>500||ms<0)intervals.Clear();
    else{
     if(intervals.Count==Capacity)intervals.Dequeue();
     intervals.Enqueue(ms);
    }
   }
   last=tick;
  }
 }
 public double[] Snapshot(){lock(intervals)return intervals.ToArray();}
 public static double Jitter(double[] values,double mean){
  return Math.Sqrt(values.Average(v=>(v-mean)*(v-mean)));
 }
}

sealed class TimingPlot : Control {
 double[] values;
 public TimingPlot(){
  DoubleBuffered=true;BackColor=Color.FromArgb(28,35,53);ForeColor=Color.White;
 }
 public void ShowTiming(InputTiming timing,bool hid){
  values=timing==null?null:timing.Snapshot();
  string title=Lang.T(timing==null?494:hid?497:498);
  string details="—";
  if(values!=null&&values.Length>0){
   double mean=values.Average();
   if(mean>0)title+="   "+(1000/mean).ToString("0.0")+" Hz";
   details=Lang.T(499)+" "+mean.ToString("0.00")+" ms";
   if(values.Length>1)details+="   "+Lang.T(500)+" "+InputTiming.Jitter(values,mean).ToString("0.00")+" ms";
   details+="\n"+Lang.T(502)+"   "+values.Min().ToString("0.00")+" / "+values.Max().ToString("0.00")+" ms";
  }
  Text=AccessibleName=title+"\n"+details;
  Invalidate();
 }
 protected override void OnPaint(PaintEventArgs e){
  TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(7,3,288,65),ForeColor,
   TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
  if(values==null||values.Length<2)return;
  double scale=(Height-14)/Math.Max(.01,values.Max());
  var points=new PointF[values.Length];
  for(int i=0;i<points.Length;i++)
   points[i]=new PointF(300+i*(Width-308f)/(points.Length-1),Height-7-(float)(values[i]*scale));
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  using(var line=new Pen(Color.FromArgb(86,222,238),1.6f))e.Graphics.DrawLines(line,points);
 }
}

partial class Prism {
 readonly Label powerStatus=new Label();
 long nextBattery;
 static string DualSensePower(int status){
  int state=status>>4,level=status&15;
  string value=Lang.T(506);
  if(state==2)value="100%";
  else if((state==0||state==1)&&level<=10)
   value=level==10?"100%":(level*10)+"–"+(level*10+9)+"%";
  int message;
  switch(state){
   case 0:message=507;break;
   case 1:message=508;break;
   case 2:message=509;break;
   case 10:message=510;break;
   case 11:message=511;break;
   case 15:message=512;break;
   default:message=513;break;
  }
  return Lang.T(505)+" "+value+"   ·   "+Lang.T(message);
 }
 static string XInputPower(XBattery battery){
  if(battery.type==1)return Lang.T(514)+"   ·   "+Lang.T(513);
  string value=Lang.T(506);
  if(battery.type==2||battery.type==3){
   string level=battery.level<=3?Lang.T(515+battery.level):Lang.T(506);
   value=(battery.type==2?Lang.T(519):"NiMH")+" · "+level;
  }
  return Lang.T(505)+" "+value+"   ·   "+Lang.T(513);
 }
 readonly TimingPlot timingPlot=new TimingPlot();
 volatile InputCapture capture;
 InputTiming timing {get{return capture==null?null:capture.Timing;}}
 Pad timingPad;
 System.Threading.Timer xboxTimer;
 readonly TabPage diagnostics=new TabPage();
 readonly StickSession sticks=new StickSession();
 readonly StickPlot leftPlot=new StickPlot(),rightPlot=new StickPlot();
 readonly TriggerPlot triggerLeft=new TriggerPlot("L2 / LT"),triggerRight=new TriggerPlot("R2 / RT");
 readonly Label zoneLabel=new Label();
 Button switchPlot;
 bool triggerMode;
 string diagnosticSource;
 readonly Label stickStatus=new Label(),stickHint=new Label();
 readonly NumericUpDown deadzone=new NumericUpDown();
 Button centerTest,circleTest,clearTest;
 byte[] lastHidFrame;
 void BuildDiagnostics(){
  diagnostics.Text=Lang.T(469);diagnostics.BackColor=BackColor;diagnostics.AutoScroll=true;
  tabs.TabPages.Add(diagnostics);
  stickStatus.SetBounds(13,0,465,23);stickStatus.AutoEllipsis=true;
  diagnostics.Controls.Add(stickStatus);
  powerStatus.SetBounds(13,23,465,23);powerStatus.ForeColor=Color.PaleTurquoise;
  diagnostics.Controls.Add(powerStatus);
  timingPlot.SetBounds(12,48,466,70);diagnostics.Controls.Add(timingPlot);
  leftPlot.SetBounds(12,124,228,281);rightPlot.SetBounds(250,124,228,281);
  leftPlot.Accent=Color.FromArgb(86,222,238);rightPlot.Accent=Color.FromArgb(190,164,255);
  leftPlot.AccessibleName=Lang.T(473);rightPlot.AccessibleName=Lang.T(474);
  diagnostics.Controls.AddRange(new Control[]{leftPlot,rightPlot});
  triggerLeft.Bounds=leftPlot.Bounds;triggerRight.Bounds=rightPlot.Bounds;
  triggerLeft.Accent=leftPlot.Accent;triggerRight.Accent=rightPlot.Accent;
  diagnostics.Controls.AddRange(new Control[]{triggerLeft,triggerRight});
  switchPlot=ActionButton(Lang.T(525),12,408,164,gray,delegate{SelectPlot(!triggerMode);});
  switchPlot.Height=29;diagnostics.Controls.Add(switchPlot);
  zoneLabel.SetBounds(184,411,202,26);
  deadzone.SetBounds(387,408,89,28);deadzone.Maximum=100;deadzone.Value=10;
  deadzone.AccessibleName=Lang.T(475);
  diagnostics.Controls.AddRange(new Control[]{zoneLabel,deadzone});
  centerTest=ActionButton(Lang.T(476),12,441,164,blue,delegate{lock(capture)capture.Samples.StartCenter(triggerMode);RefreshSamples();});
  circleTest=ActionButton(Lang.T(477),184,441,171,gray,delegate{lock(capture)capture.Samples.ToggleCircle();RefreshSamples();});
  clearTest=ActionButton(Lang.T(479),363,441,115,gray,delegate{RestartCapture();});
  diagnostics.Controls.AddRange(new Control[]{centerTest,circleTest,clearTest});
  stickHint.SetBounds(13,488,463,75);stickHint.ForeColor=Color.LightSteelBlue;
  diagnostics.Controls.Add(stickHint);
  diagnostics.VisibleChanged+=delegate{
   RestartCapture();
   if(!diagnostics.Visible&&readerPad!=null&&readerPad.Bluetooth)StopWatching();
   if(diagnostics.Visible)nextRead=0;
  };
  deadzone.ValueChanged+=delegate{ShowReadings();};
  SelectPlot(false);
  ClearReadings();
 }
 void StopCapture(){
  if(xboxTimer!=null){xboxTimer.Dispose();xboxTimer=null;}
  if(timingPad!=null)timingPad.Capture=null;
  timingPad=null;capture=null;
 }
 void StartHid(Pad reader){
  ClearReadings();
  timingPad=reader;capture=new InputCapture(0);
  reader.Capture=capture;
 }
 void RestartCapture(){
  if(diagnostics.Visible&&streamSlot>0&&WindowState!=FormWindowState.Minimized)StartXbox(streamSlot);
  else if(diagnostics.Visible&&readerPad!=null)StartHid(readerPad);
  else ClearReadings();
 }
 void RefreshSamples(){
  lock(capture)capture.Samples.CopyTo(sticks);
  ShowReadings();
 }
 void ClearReadings(){
  StopCapture();
  nextBattery=0;powerStatus.Text=DualSensePower(-1);
  timingPlot.ShowTiming(null,false);
  lastHidFrame=null;sticks.Reset();stickStatus.Text=Lang.T(470);ShowReadings();
 }
 void SelectPlot(bool triggers){
  triggerMode=triggers;
  switchPlot.Text=Lang.T(triggerMode?526:525);
  leftPlot.Visible=rightPlot.Visible=deadzone.Visible=circleTest.Visible=!triggerMode;
  triggerLeft.Visible=triggerRight.Visible=triggerMode;
  zoneLabel.Text=Lang.T(triggerMode?533:534);
  centerTest.Text=Lang.T(triggerMode?535:476);
  centerTest.Width=triggerMode?343:164;
  ShowReadings();
 }
 void ShowReadings(){
  if(sticks.Live)stickStatus.Text=diagnosticSource+" · "+Lang.T(triggerMode?525:484);
  switchPlot.Enabled=!sticks.Centering&&!sticks.Circling;
  centerTest.Enabled=sticks.Live&&!sticks.Centering&&!sticks.Circling;
  circleTest.Enabled=sticks.Live&&!sticks.Centering;
  clearTest.Enabled=sticks.Live;
  circleTest.Text=Lang.T(sticks.Circling?478:477);
  int hint=triggerMode?(sticks.Centering?536:537):(sticks.Centering?481:sticks.Circling?482:483);
  stickHint.Text=Lang.T(sticks.Live?hint:493);
  triggerLeft.Stats=sticks.LT;triggerRight.Stats=sticks.RT;
  triggerLeft.Measuring=triggerRight.Measuring=sticks.Centering&&sticks.TestingTriggers;
  if(triggerMode){triggerLeft.Invalidate();triggerRight.Invalidate();}
  leftPlot.Stats=sticks.Left;rightPlot.Stats=sticks.Right;
  leftPlot.Measuring=rightPlot.Measuring=sticks.Centering;
  leftPlot.Zone=rightPlot.Zone=(double)deadzone.Value/100;
  leftPlot.Invalidate();rightPlot.Invalidate();
 }
 void UpdateDiagnostics(long now,int slot,XState x,bool available,Pad reader){
  if(!diagnostics.Visible)return;
  if(WindowState==FormWindowState.Minimized){if(capture!=null)ClearReadings();return;}
  byte[] b;int power;
  if(slot>0&&available){
   if(capture==null||slot!=capture.Slot)StartXbox(slot);
   RecordXbox(capture,x,now);
   if(now>=nextBattery){
    nextBattery=now+2000;
    bool wireless;
    var battery=ReadBattery((uint)(slot-1),out wireless);
    diagnosticSource="XInput "+slot+" · "+Lang.T(wireless?520:battery.type==1?521:522);
    powerStatus.Text=XInputPower(battery);
   }
  }else if(slot==0&&reader!=null&&!reader.lost){
   if(reader!=timingPad)StartHid(reader);
   if(!reader.FreshReport(out b,out power)){
    if(sticks.Live)StartHid(reader);
    return;
   }
   if(b==lastHidFrame)return;
   lastHidFrame=b;
   powerStatus.Text=DualSensePower(power);
   diagnosticSource=reader.Bluetooth?"DualSense Bluetooth":"DualSense USB";
  }else{
   if(capture!=null)ClearReadings();
   return;
  }
  timingPlot.ShowTiming(timing,slot==0);
  RefreshSamples();
 }
}
