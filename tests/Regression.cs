using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Prism {
 sealed partial class InputWindow {
  public void VerifyPause(){
   for(int layout=0;layout<3;layout++){
    requestedMode=layout;
    held[0]=true;dx=dy=wheel=9;scroll=true;pad=new byte[11];
    Sample(true);
    Regression.Check(paused&&!focus&&!held.Any(x=>x)&&pad==null&&dx==0&&dy==0&&wheel==0&&!scroll,"paused state");
    game=new GameChoice{window=new IntPtr(-1)};
    requestedMode=(layout+1)%3;
    Sample(true);Sample(false);
    Regression.Check(paused&&!registered,"held across source and layout change");
    Sample(true);Sample(false);
    Regression.Check(!paused&&!focus,"resume out of focus");
   }
  }
 }
 static void VerifyMath(){
  var sony=StickPoint.Sony(0,255);
  var xbox=StickPoint.Xbox(32767,-32768);
  Regression.Check(sony.X==-1&&sony.Y==-1&&xbox.X==1&&xbox.Y==-1,"asymmetric lower limits");
  sony=StickPoint.Sony(255,0);xbox=StickPoint.Xbox(-32768,32767);
  Regression.Check(sony.X==1&&sony.Y==1&&xbox.X==-1&&xbox.Y==1,"upper limits and polarity");
  Regression.Check(StickPoint.Sony(128,128).Radius==0&&StickPoint.Xbox(0,0).Radius==0,"center");
  var session=new StickSession();
  var zero=StickPoint.Xbox(0,0);
  session.Observe(1,0,sony,xbox);
  Regression.Check(session.Left.MinX==1&&session.Right.MaxX==-1,"no artificial center");
  session.StartCenter();
  for(int i=0;i<=20;i++){
   session.Observe(1,100+i*100,StickPoint.Xbox((short)(i==0?-8192:-4096),0),zero);
   Regression.Check(session.Centering==(i<20),"two second test");
  }
  Regression.Check(session.Left.Peak==.25&&session.Left.Mean==2.75/21&&session.Right.Mean==0,"independent drift");
  Regression.Check(session.Left.OutsideZone(.1)&&!session.Left.OutsideZone(.15)&&!session.Right.OutsideZone(0),"drift warning");
  session.Observe(1,2120,zero,sony);
  Regression.Check(session.Left.MinX==-.25&&session.Left.MaxX==1&&session.Left.RestSamples==21,"range and frozen center");
  session.ToggleCircle();
  session.Observe(1,2150,zero,zero);
  Regression.Check(session.Left.Covered==0,"center cannot fill a sector");
  for(int i=0;i<StickStats.Sectors;i++){
   double angle=(i+.5)*Math.PI*2/StickStats.Sectors;
   short x=(short)Math.Round(32767*Math.Cos(angle)),y=(short)Math.Round(32767*Math.Sin(angle));
   Regression.Check(double.IsNaN(session.Left.Error),"incomplete circle");
   session.Observe(1,2200+i*30,StickPoint.Xbox(x,y),StickPoint.Xbox((short)(x/2),(short)(y/2)));
  }
  Regression.Check(session.Left.Error<.0001&&Math.Abs(session.Right.Error-.5)<.0001,"known circularity");
  session.Observe(1,3300,StickPoint.Xbox(32767,32767),zero);
  Regression.Check(session.Left.Error>.011&&session.Left.Covered==36,"diagonals exceed unit radius");
  session.ToggleCircle();
  double frozen=session.Left.Error;
  session.Observe(1,3330,StickPoint.Xbox(-32768,-32768),zero);
  Regression.Check(session.Left.Error==frozen,"freeze circle");
  session.ToggleCircle();
  Regression.Check(session.Left.Covered==0&&session.Left.RestSamples==21,"circle retest");
  session.Observe(2,3350,zero,zero);
  Regression.Check(!session.Circling&&session.Left.Samples==1&&double.IsNaN(session.Left.Mean),"slot isolation");
  session.StartCenter();
  session.Observe(2,4000,zero,zero);
  Regression.Check(!session.Centering&&session.Left.Samples==1,"sampling gap");
 }
 void VerifyPower(){
  Regression.Check(DualSensePower(0).Contains("0–9%")&&DualSensePower(9).Contains("90–99%")&&
   DualSensePower(10).Contains("100%")&&DualSensePower(0x20).Contains(Lang.T(509)),"reported bands and full");
  Regression.Check(DualSensePower(0x1f).Contains(Lang.T(506))&&DualSensePower(0x1f).Contains(Lang.T(508))&&
   DualSensePower(0x37)==DualSensePower(-1),"reserved level and status");
  Regression.Check(DualSensePower(0xa5).Contains(Lang.T(510))&&DualSensePower(0xb5).Contains(Lang.T(511))&&
   DualSensePower(0xf5).Contains(Lang.T(512))&&!DualSensePower(0xf5).Contains("%"),"charging faults");
  for(byte level=0;level<4;level++){
   var text=XInputPower(new XBattery{type=2,level=level});
   Regression.Check(text.Contains(Lang.T(519))&&text.Contains(Lang.T(515+level))&&text.Contains(Lang.T(513))&&!text.Contains("%"),"XInput named levels only");
  }
  Regression.Check(XInputPower(new XBattery{type=3,level=5}).Contains("NiMH · "+Lang.T(506))&&
   XInputPower(new XBattery{type=1,level=3}).Contains(Lang.T(514))&&
   XInputPower(new XBattery{type=255,level=3})==XInputPower(new XBattery()),"unknown and wired XInput");
 }
 void VerifyBluetooth(){
  var hardware=Controllers.HardwareCode(@"HID\{00001124-0000-1000-8000-00805F9B34FB}_VID&0002054C_PID&0CE6");
  var wired=Controllers.HardwareCode(@"HID\VID_054C&PID_0CE6&MI_03");
  Regression.Check(hardware.Groups[1].Value=="054C"&&hardware.Groups[2].Value=="0CE6"&&
    wired.Groups[1].Value=="054C"&&wired.Groups[2].Value=="0CE6","Bluetooth and USB device IDs");
  Regression.Check(Pad.IsBluetoothInput(78,547)&&Pad.IsBluetoothInput(78,78)&&Pad.IsBluetoothInput(10,78)&&
    !Pad.IsBluetoothInput(64,63)&&!Pad.IsBluetoothInput(78,48),"transport capability filter");

  // Static, independent CRC vectors from zlib.crc32(header + first 74 bytes).
  byte[] full=new byte[78];
  new byte[]{0x31,0x92,7,253,131,20,93,201}.CopyTo(full,0);
  full[54]=0x16;
  new byte[]{0xe5,0xdc,0x33,0x6d}.CopyTo(full,74);
  var output=Pad.Report(78,2,System.Drawing.Color.FromArgb(13,27,42),false);
  Regression.Check(BitConverter.ToUInt32(output,74)==0xa9a5c98e,"unchanged lighting CRC");
  var fx=Pad.TriggerReport(78,3,1,2,0,0);
  Regression.Check(fx.Length==78&&fx[0]==49&&fx[1]==48&&fx[2]==16&&fx[3]==12&&fx[4]==0&&fx[13]==5&&fx[24]==33,"Bluetooth trigger-only fields");
  var off=Pad.TriggerReport(78,4,0,0,0,0);
  Regression.Check(off[13]==5&&off[24]==5,"Bluetooth restore");
  byte[] simple={1,255,0,128,129,8,0,0,17,88};
  byte[] data;int power;
  using(var compact=new Pad(10){track=true}){
   compact.Receive(simple,10);
   Regression.Check(compact.FreshReport(out data,out power)&&power==-1&&data[1]==255&&data[4]==129,"short Bluetooth input");
   Regression.Check(compact.buttons[8]==8&&compact.buttons.Length==11,"basic wireless buttons");Regression.Check(data[5]==17&&data[6]==88,"short Bluetooth triggers");
  }
  using(var bt=new Pad(78){track=true})
  using(var usb=new Pad{track=true}){
   bt.Receive(null,78);bt.Receive(simple,78);bt.Receive(simple,9);bt.Receive(full,77);
   bt.Receive(new byte[78],78);bt.Receive(output,78);
   var broken=(byte[])full.Clone();broken[54]^=1;
   bt.Receive(broken,78);
   var wiredFrame=new byte[64];wiredFrame[0]=1;wiredFrame[1]=56;
   bt.Receive(wiredFrame,64);usb.Receive(full,78);usb.Receive(simple,10);
   Regression.Check(!bt.FreshReport(out data,out power)&&!usb.FreshReport(out data,out power),"reject bad lengths, IDs, CRC and wrong transport");

   var padded=new byte[78];simple.CopyTo(padded,0);padded[54]=0x20;
   StartHid(bt);bt.Receive(padded,78);
   UpdateDiagnostics(10,0,new XState(),false,bt);
   Regression.Check(sticks.LT.Current==17&&sticks.RT.Current==88,"padded Bluetooth triggers");
   Regression.Check(powerStatus.Text==DualSensePower(-1),"ignore basic report padding");
   Regression.Check(stickStatus.Text.Contains("Bluetooth")&&sticks.Left.Current.X==1&&sticks.Left.Current.Y==1&&
    sticks.Right.Current.X==0&&sticks.Right.Current.RawY==129,"padded basic report");
   centerTest.PerformClick();
   bt.Receive(simple,10);
   bt.Receive(full,78);Regression.Check(bt.buttons[8]==0&&bt.buttons[5]==93,"extended wireless buttons");full[2]=127;full[6]=0;
   UpdateDiagnostics(40,0,new XState(),false,bt);
   Regression.Check(sticks.Left.Current.RawX==7&&sticks.Left.Current.RawY==253&&sticks.Right.Current.RawX==131&&
    sticks.Right.Current.RawY==20&&sticks.Left.RestSamples==2,"extended offset, snapshot and drift");
   bt.Receive(broken,78);
   UpdateDiagnostics(70,0,new XState(),false,bt);
   Regression.Check(sticks.LT.Current==93&&sticks.RT.Current==201,"extended Bluetooth trigger snapshot");
   Regression.Check(powerStatus.Text.Contains("60–69%")&&powerStatus.Text.Contains(Lang.T(508)),"only CRC-valid extended power");
   Regression.Check(timing.Snapshot().Length==2&&timingPlot.Text.Contains(Lang.T(497)),"basic and extended Bluetooth timing excludes corrupt frames");
   Regression.Check(sticks.Left.RestSamples==2&&sticks.Left.Samples==3,"corrupt data never refreshes measurements");
   bt.Receive(simple,10);UpdateDiagnostics(80,0,new XState(),false,bt);
   Regression.Check(sticks.RT.Peak==201&&sticks.RT.Current==88&&sticks.Left.MinX<-.9&&sticks.Left.MaxX==1,"Bluetooth extrema survive release");
   Regression.Check(bt.buttons!=null&&bt.buttons[8]==8&&bt.sample==-1&&bt.jack==-1&&!bt.TakeMicPress(),"Bluetooth buttons without USB actions");
   Regression.Check(!bt.FreshReportAt(unchecked(Environment.TickCount+1000),out data,out power),"Bluetooth timeout");
   StartHid(bt);
   full[2]=7;full[6]=93;
   bt.Receive(simple,10);bt.Receive(full,78);bt.Receive(broken,78);bt.Receive(simple,10);
   UpdateDiagnostics(90,0,new XState(),false,bt);
   Regression.Check(sticks.Left.Samples==3&&sticks.Left.MinX<-.9&&sticks.Left.Current.RawX==255&&
    sticks.LT.Peak==93&&sticks.RT.Peak==201&&sticks.RT.Current==88,"extended Bluetooth peak between basic frames before first paint");

   StartHid(usb);wiredFrame[53]=4;wiredFrame[54]=3;usb.Receive(wiredFrame,64);wiredFrame[53]=0;
   UpdateDiagnostics(100,0,new XState(),false,usb);
   Regression.Check(powerStatus.Text.Contains("40–49%")&&powerStatus.Text.Contains(Lang.T(507))&&usb.jack==3,"USB power snapshot independent of jack");
   Regression.Check(stickStatus.Text.Contains("USB")&&!sticks.Centering&&sticks.Left.Samples==1&&sticks.Left.Current.RawX==56,"Bluetooth to USB");
   StartHid(bt);bt.Receive(simple,10);
   UpdateDiagnostics(130,0,new XState(),false,bt);
   Regression.Check(powerStatus.Text==DualSensePower(-1),"basic Bluetooth clears USB power");
   circleTest.PerformClick();
   bt.Receive(simple,10);
   UpdateDiagnostics(160,0,new XState(),false,bt);
   Regression.Check(sticks.Left.Covered==1&&sticks.Right.Covered==0,"Bluetooth circle and independent sticks");
   UpdateDiagnostics(190,3,new XState{lx=-12345},true,bt);
   Regression.Check(!sticks.Circling&&sticks.Left.Samples==1&&sticks.Left.Current.RawX==-12345,"Bluetooth to XInput");
   StartHid(bt);bt.Receive(simple,10);UpdateDiagnostics(220,0,new XState(),false,bt);
   bt.lost=true;UpdateDiagnostics(250,0,new XState(),false,bt);
   Regression.Check(!sticks.Live&&!centerTest.Enabled,"Bluetooth disconnect");
  }
  using(var bt=new Pad(78){track=true}){
   readerPad=bt;StartHid(bt);bt.Receive(simple,10);
   UpdateDiagnostics(280,0,new XState(),false,bt);
   tabs.SelectedIndex=0;
   Regression.Check(!sticks.Live&&readerPad==bt&&bt.FreshReport(out data,out power),"shared Bluetooth reader stays active");StopWatching();
  }
 }
 void VerifyTiming(){
  long hz=System.Diagnostics.Stopwatch.Frequency;
  var samples=new InputTiming();
  samples.Add(0);samples.Add(hz/1000);samples.Add(hz/250);
  var values=samples.Snapshot();
  Regression.Check(Math.Abs(values.Average()-2)<.001&&Math.Abs(InputTiming.Jitter(values,values.Average())-1)<.001,"1 and 3 ms intervals");
  timingPlot.ShowTiming(samples,true);
  Regression.Check(timingPlot.Text.Contains(500.0.ToString("0.0")+" Hz")&&timingPlot.Text.Contains(Lang.T(497)),"HID rate from elapsed time");
  using(var bitmap=new System.Drawing.Bitmap(timingPlot.Width,timingPlot.Height)){
   timingPlot.DrawToBitmap(bitmap,timingPlot.ClientRectangle);
   Regression.Check(Enumerable.Range(0,bitmap.Height).Any(y=>bitmap.GetPixel(380,y).G>100),"live interval trace");
  }
  for(int i=1;i<=128;i++)samples.Add(hz/250+i*hz/250);
  values=samples.Snapshot();
  Regression.Check(values.Length==128&&Math.Abs(values.Min()-4)<.001&&InputTiming.Jitter(values,values.Average())<.001,"rolling steady cadence");
  samples.Add(2*hz);
  Regression.Check(samples.Snapshot().Length==0,"gap resets timing");
  UpdateDiagnostics(0,2,new XState(),true,null);
  UpdateDiagnostics(1,2,new XState(),true,null);
  Regression.Check(nextBattery==2000&&powerStatus.Text.Contains(Lang.T(513)),"XInput power query throttled");
  Regression.Check(timingPlot.Text.Contains(Lang.T(498))&&timing.Snapshot().Length==1,"unchanged XInput software polls");
  UpdateDiagnostics(2,1,new XState(),true,null);
  Regression.Check(timing.Snapshot().Length==0&&nextBattery==2002,"slot change refreshes power");
  UpdateDiagnostics(2002,1,new XState(),true,null);
  Regression.Check(nextBattery==4002,"periodic battery update");
  ClearReadings();
  Regression.Check(nextBattery==0&&powerStatus.Text==DualSensePower(-1),"power reset");
 }
 void VerifyTriggers(){
  switchPlot.PerformClick();
  Regression.Check(triggerMode&&triggerLeft.Visible&&!leftPlot.Visible&&!circleTest.Visible,"trigger view");
  var x=new XState{lt=127,rt=128};
  UpdateDiagnostics(0,1,x,true,null);
  Regression.Check(!sticks.LT.Active(50)&&sticks.RT.Active(50),"exact half travel boundary");
  triggerLeft.Zone.Value=60;triggerLeft.Threshold.Value=40;
  Regression.Check(sticks.LT.Active(triggerLeft.Threshold.Value)&&sticks.LT.Current==127&&
   triggerRight.Zone.Value==5&&triggerRight.Threshold.Value==50,"independent display settings");
  using(var bitmap=new System.Drawing.Bitmap(triggerRight.Width,triggerRight.Height)){
   triggerRight.DrawToBitmap(bitmap,triggerRight.ClientRectangle);
   var accent=triggerRight.Accent;
   Regression.Check(bitmap.GetPixel(60,80).ToArgb()==accent.ToArgb()&&
    bitmap.GetPixel(180,80).ToArgb()!=accent.ToArgb(),"live pressure bar");
  }
  centerTest.PerformClick();
  Regression.Check(sticks.Centering&&!switchPlot.Enabled,"rest test locks mode");
  for(int i=0;i<=20;i++)UpdateDiagnostics(10+i*100,1,new XState{lt=(byte)i,rt=3},true,null);
  Regression.Check(!sticks.Centering&&sticks.LT.Rest==10&&sticks.RT.Rest==3&&sticks.Left.RestSamples==0,"two-second trigger means only");
  UpdateDiagnostics(2050,1,new XState{lt=255},true,null);
  UpdateDiagnostics(2080,1,new XState(),true,null);
  Regression.Check(sticks.LT.Peak==255&&sticks.RT.Peak==128&&sticks.LT.Current==0&&sticks.LT.Rest==10,"peak retained after release");
  UpdateDiagnostics(2100,2,new XState{rt=51},true,null);
  Regression.Check(sticks.LT.Peak==0&&sticks.RT.Active(20)&&double.IsNaN(sticks.RT.Rest),"inclusive threshold and source isolation");
  clearTest.PerformClick();
  Regression.Check(sticks.RT.Current==-1&&triggerLeft.Zone.Value==60&&triggerLeft.Threshold.Value==40,"reset preserves trigger settings");
  switchPlot.PerformClick();
 }
 void VerifyBursts(){
  using(var pad=new Pad{track=true}){
   StartHid(pad);
   var rest=new byte[64];rest[0]=1;rest[1]=rest[2]=rest[3]=rest[4]=128;
   var peak=(byte[])rest.Clone();
   peak[1]=0;peak[2]=255;peak[3]=255;peak[4]=0;peak[5]=253;peak[6]=237;
   pad.Receive(rest,64);UpdateDiagnostics(0,0,new XState(),false,pad);
   centerTest.PerformClick();
   var worker=new System.Threading.Thread(delegate(){
    pad.Receive(peak,64);
    for(int i=0;i<2000;i++)pad.Receive(rest,64);
   });
   worker.Start();worker.Join();
   Regression.Check(sticks.LT.Peak==0&&sticks.Left.Samples==1,"reader never writes UI statistics");
   UpdateDiagnostics(900,0,new XState(),false,pad);
   Regression.Check(sticks.Left.Samples==2002&&sticks.Left.RestSamples==2001&&sticks.Left.Peak>1.4&&
    sticks.Left.MinX==-1&&sticks.Left.MinY==-1&&sticks.Right.MaxX==1&&sticks.Right.MaxY==1&&
    sticks.LT.Peak==253&&sticks.RT.Peak==237&&sticks.LT.Current==0&&sticks.Right.Current.X==0,"USB burst exceeds timing history and survives delayed paint");
   StartHid(pad);UpdateDiagnostics(910,0,new XState(),false,pad);
   Regression.Check(!sticks.Live&&sticks.LT.Peak==0,"cached report cannot seed reset");
   pad.Receive(rest,64);UpdateDiagnostics(920,0,new XState(),false,pad);
   circleTest.PerformClick();pad.Receive(peak,64);pad.Receive(rest,64);
   circleTest.PerformClick();
   Regression.Check(sticks.Left.Covered==1&&sticks.Right.Covered==1,"circle captures brief excursion before stop");
  }
  UpdateDiagnostics(0,1,new XState(),true,null);
  var old=capture;
  RecordXbox(old,new XState{lx=32767,ly=-32768,rx=-32768,ry=32767,lt=255,rt=231},1);
  RecordXbox(old,new XState{lx=-32768,ly=32767,rx=32767,ry=-32768},2);
  for(int i=3;i<900;i+=20)RecordXbox(old,new XState(),i);
  UpdateDiagnostics(900,1,new XState(),true,null);
  Regression.Check(sticks.Left.MinX==-1&&sticks.Left.MaxX==1&&sticks.Left.MinY==-1&&sticks.Left.MaxY==1&&
   sticks.Right.MinX==-1&&sticks.Right.MaxX==1&&sticks.Right.MinY==-1&&sticks.Right.MaxY==1&&
   sticks.LT.Peak==255&&sticks.RT.Peak==231&&sticks.RT.Current==0,"XInput extrema across UI stall");
  UpdateDiagnostics(901,2,new XState(),true,null);
  RecordXbox(old,new XState{lt=255},902);
  UpdateDiagnostics(903,2,new XState(),true,null);
  Regression.Check(sticks.LT.Peak==0&&sticks.Left.Samples==2,"late callback isolated from new slot");
  using(var done=new System.Threading.ManualResetEvent(false)){
   int calls=0;
   PollXbox(capture,delegate(uint slot,out XState state){
    state=new XState();
    if(++calls==1){state.lt=255;return 1167;}
    if(calls==2&&slot==1){state.lt=212;state.ry=-32768;}
    if(calls==4)done.Set();
    return 0;
   });
   Regression.Check(done.WaitOne(3000),"independent XInput timer ran while UI blocked");
   RefreshSamples();
   Regression.Check(sticks.LT.Peak==212&&sticks.LT.Current==0&&sticks.Right.MinY==-1,"timer captures peak and ignores failed read");
  }
  ClearReadings();
  Regression.Check(xboxTimer==null&&capture==null,"timer detached");
 }
 void VerifyDiagnostics(){
  tabs.SelectedTab=diagnostics;
  VerifyPower();
  VerifyTiming();
  VerifyBursts();
  VerifyTriggers();
  Regression.Check(diagnostics.Visible&&!centerTest.Enabled&&!circleTest.Enabled,"disconnected");
  var input=new XState{lx=1,ly=-2,rx=32760,ry=-32768};
  UpdateDiagnostics(1,1,input,true,null);
  Regression.Check(sticks.Left.Current.X==1.0/32767&&sticks.Left.Current.RawY==-2&&sticks.Right.Current.RawX==32760,"XInput precision");
  deadzone.Value=35;
  Regression.Check(leftPlot.Zone==.35&&rightPlot.Zone==.35&&sticks.Left.Current.RawX==1&&sticks.Left.Samples==1,"visual zone only");
  centerTest.PerformClick();
  Regression.Check(sticks.Centering&&!circleTest.Enabled,"mutually exclusive tests");
  UpdateDiagnostics(2,1,input,false,null);
  Regression.Check(!sticks.Live&&!sticks.Centering&&sticks.Left.Samples==0,"missing XInput");
  using(var pad=new Pad{track=true}){
   StartHid(pad);
   var bytes=new byte[64];
   pad.Receive(bytes,64);bytes[0]=1;pad.Receive(bytes,11);
   Regression.Check(pad.buttons==null,"invalid HID reports");
   bytes[1]=128;bytes[2]=0;bytes[3]=255;bytes[4]=127;bytes[5]=9;bytes[6]=10;
   pad.Receive(bytes,64);bytes[1]=8;
   UpdateDiagnostics(3,0,input,false,pad);
   Regression.Check(sticks.LT.Current==9&&sticks.RT.Current==10&&pad.buttons[5]==9&&pad.buttons[6]==10,"USB raw triggers unchanged");
   Regression.Check(sticks.Left.Current.RawX==128&&sticks.Left.Current.Y==1&&sticks.Right.Current.RawY==127&&
    sticks.Right.Current.X==1&&pad.sample==2569,"USB axes and unchanged triggers");
   byte[] stale;int power;
   Regression.Check(!pad.FreshReportAt(unchecked(Environment.TickCount+1000),out stale,out power)&&power==-1&&stale==null,"USB timeout");
   UpdateDiagnostics(4,0,input,false,pad);
   Regression.Check(sticks.Left.Samples==1,"cached USB frame ignored");
   circleTest.PerformClick();
   pad.Receive(bytes,64);pad.Receive(bytes,64);pad.Receive(bytes,11);
   pad.Receive(bytes,64);
   UpdateDiagnostics(4,0,input,false,pad);
   Regression.Check(timing.Snapshot().Length==3&&timingPlot.Text.Contains(Lang.T(497)),"all valid USB reports between UI ticks");
   Regression.Check(sticks.Left.Covered==1&&sticks.Circling,"circle control");
   using(var second=new Pad{track=true}){
    StartHid(second);second.Receive(bytes,64);
    UpdateDiagnostics(5,0,input,false,second);
    Regression.Check(pad.Capture==null&&timing.Snapshot().Length==0,"reader timing isolation");
    Regression.Check(sticks.Left.Samples==1&&!sticks.Circling,"USB reader isolation");
    second.lost=true;UpdateDiagnostics(6,0,input,false,second);
   }
   Regression.Check(!sticks.Live&&!sticks.Circling&&timing==null,"HID loss");
  }
  UpdateDiagnostics(6,4,input,true,null);
  clearTest.PerformClick();
  Regression.Check(!sticks.Live&&timing==null&&sticks.Right.Samples==0&&deadzone.Value==35,"reset clears timing and preserves zone");
  UpdateDiagnostics(7,4,input,true,null);
  tabs.SelectedIndex=0;
  Regression.Check(!sticks.Live,"hidden tab");
  tabs.SelectedTab=diagnostics;
  VerifyBluetooth();
  using(var touch=new Pad{track=true}){
   byte[] r=new byte[64];r[0]=1;r[33]=3;r[34]=127;r[35]=119;r[36]=67;r[37]=128;
   touch.Receive(r,64);int x,y;
   Regression.Check(Pad.Contact(touch.buttons,0,out x,out y)&&x==1919&&y==1079,"touch bottom right");
   Regression.Check(!Pad.Contact(touch.buttons,1,out x,out y),"lifted second finger");
   r[37]=4;r[33]=128;touch.Receive(r,64);
   Regression.Check(!Pad.Contact(touch.buttons,0,out x,out y)&&Pad.Contact(touch.buttons,1,out x,out y)&&x==0&&y==0,"second finger top left");
   r[38]=255;r[39]=255;touch.Receive(r,64);
   Regression.Check(!Pad.Contact(touch.buttons,1,out x,out y)&&!Pad.Contact(new byte[11],0,out x,out y),"invalid or basic touch");
  }
 }
 internal static void VerifyUI(){
  VerifyMath();
  using(var app=new Prism()){
   app.testing=true;
   app.Show();
   app.VerifyDiagnostics();
   using(var window=new InputWindow(app,new GameChoice{window=new IntPtr(-1)},0,false)){
    window.VerifyPause();
   }
   var page=app.tabs.TabPages.Cast<TabPage>().Single(p=>p.Text==Lang.T(226));
   app.tabs.SelectedTab=page;
   var labels=page.Controls.OfType<Label>().ToArray();
   Regression.Check(labels.Any(l=>l.Visible&&l.Text=="PrismPad     v"+CurrentVersion),"version label");
   Regression.Check(typeof(Prism).Assembly.GetName().Version.ToString(3)==CurrentVersion,"assembly");
   Regression.Check(labels.Where(l=>l.Text.StartsWith(Lang.T(236)+" ")).Select(l=>l.Text)
      .SequenceEqual(History[0].Skip(1).Select(t=>Lang.T(236)+" "+t)),"current notes only");
   page.ScrollControlIntoView(labels.Last());
   Regression.Check(page.AutoScrollPosition.Y<0,"history scroll");
   app.tabs.SelectedIndex=0;
   app.Merge(new Target[0]);
   Regression.Check(app.lightingPassed,"controller tabs and profiles");
   var auto=new AutoLayout();
   byte[] pad={0,128,128,128,128,0,0,0,24,0,0};
   Regression.Check(auto.Update(pad,false,false)&&!auto.Update(pad,true,false),"keyboard priority");
   app.Close();
  }
 }
}
class Regression {
 internal static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 [STAThread] static int Main(){
  try {
   var toggle=new Prism.PauseSwitch();
   Check(!toggle.Update(false)&&toggle.Update(true)&&toggle.Update(true)&&toggle.Update(false)
       &&!toggle.Update(true)&&!toggle.Update(true),"F10 edges");
   var prefix=Path.Combine(Application.StartupPath,Guid.NewGuid().ToString("N")+"-");
   string legacy=prefix+"posición2.txt",canonical=prefix+"slot2.txt";
   File.WriteAllText(legacy,"-1,0,55,2,2");
   Check(Prism.SlotPath(prefix,2,false)==legacy&&Prism.SlotPath(prefix,2,true)==canonical,"Spanish");
   File.WriteAllText(canonical,"-1,0,99,2,2");
   Check(Style.Read(Prism.SlotPath(prefix,2,false)).level==99&&Style.Read(legacy).level==55,"precedence");
   File.WriteAllText(prefix+"custom1.txt","-1,0,66,2,1");
   Check(Style.Read(Prism.SlotPath(prefix,1,false)).level==66,"legacy custom");
   Application.EnableVisualStyles();
   Application.SetCompatibleTextRenderingDefault(false);
   Prism.VerifyUI();
   Console.WriteLine("Windows regression passed");
   return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
}
