using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
static partial class Controllers {
 [StructLayout(LayoutKind.Sequential)] struct Node {public int size;public Guid cls;public uint dev;public IntPtr reserved;}
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(IntPtr cls,string enumerator,IntPtr window,int flags);
 [DllImport("setupapi.dll",SetLastError=true)] static extern bool SetupDiEnumDeviceInfo(IntPtr set,int index,ref Node node);
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern bool SetupDiGetDeviceRegistryProperty(IntPtr set,ref Node node,int key,out uint type,byte[] bytes,int size,out int required);
 [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_ID(uint dev,StringBuilder id,int size,int flags);
 [DllImport("cfgmgr32.dll")] static extern int CM_Get_Parent(out uint parent,uint dev,int flags);
 static string Property(IntPtr set,Node node,int key){
  uint kind;int needed;byte[] data=new byte[4096];
  if(!SetupDiGetDeviceRegistryProperty(set,ref node,key,out kind,data,data.Length,out needed))return "";
  return Encoding.Unicode.GetString(data,0,needed).TrimEnd('\0').Replace('\0',' ').ToUpperInvariant();
 }
 static string Id(uint dev){
  StringBuilder id=new StringBuilder(512);
  return CM_Get_Device_ID(dev,id,512,0)==0?id.ToString().ToUpperInvariant():"";
 }
 // Windows Bluetooth HID IDs use VID&0002054C_PID&0CE6.
 internal static Match HardwareCode(string chain){
  return Regex.Match(chain,@"VID[_&](?:[A-F0-9]{4})?([A-F0-9]{4})[_&]PID[_&]([A-F0-9]{4})");
 }
 public static Target[] Scan(){
  var groups=new SortedDictionary<string,Target>();
  IntPtr set=SetupDiGetClassDevs(IntPtr.Zero,null,IntPtr.Zero,6);
  if(set==new IntPtr(-1))throw new IOException();
  try{
   Node node=new Node();node.size=Marshal.SizeOf(typeof(Node));
   for(int i=0;;i++){
    if(!SetupDiEnumDeviceInfo(set,i,ref node)){
     if(Marshal.GetLastWin32Error()!=259)throw new IOException();
     break;
    }
    string id=Id(node.dev);
    if(!(id.StartsWith(@"HID\")||id.StartsWith(@"USB\")||id.StartsWith(@"XUSB\")||id.StartsWith(@"GIP\")))continue;
    string hw=Property(set,node,1);
    bool game=Regex.IsMatch(hw,@"UP:0001_U:000[458]\b|HID_DEVICE_SYSTEM_GAME\b");
    string svc=Property(set,node,4);
    if(!game&&svc!="XUSB22"&&svc!="XUSB21"&&svc!="DC1-CONTROLLER"&&svc!="XBOXGIP")continue;
    string chain=id;uint dev=node.dev,parent;
    for(int j=0;j<10&&CM_Get_Parent(out parent,dev,0)==0;j++){
     dev=parent;string ancestor=Id(dev);
     if(ancestor.StartsWith("HTREE")||ancestor.StartsWith("PCI\\")||ancestor.StartsWith("ACPI"))break;
     chain+=" "+ancestor;
    }
    Match m=HardwareCode(chain);
    string code=m.Success?m.Groups[1].Value+":"+m.Groups[2].Value:(Lang.T(13));
    bool virt=Regex.IsMatch(chain,@"VIGEM|VJOY|VIRTUAL|ROOT\\|SWD\\|VUSB");
    bool bt=chain.Contains("BTH");
    string link=virt?(Lang.T(16)):bt?"Bluetooth":chain.Contains(@"USB\VID_")?"USB":(Lang.T(20));
    string name=Property(set,node,12);if(name=="")name=Property(set,node,0);
    bool xbox=Target.XboxIdentity(name,svc,chain)||code=="3537:10A9";
    string lighting=(Lang.T(21));
    if(code=="054C:0CE6"){name="Sony DualSense";if(!virt)lighting=(Lang.T(24));}
    if(code=="3537:10A8"){name=(Lang.T(25));if(!virt)link=(Lang.T(26));}
    if(code=="3537:10A9"){name="GameSir G7 Pro (XInput)";if(!virt)link=(Lang.T(28));}
    if(code=="3537:10A7"||code=="3537:6701")name="GameSir G7 Pro";
    string key=Property(set,node,36);
    Guid container;
    if(!Guid.TryParse(key,out container)||container==Guid.Empty||container.ToString()=="00000000-0000-0000-ffff-ffffffffffff")key=id;
    bool sony=game&&!virt&&code=="054C:0CE6"&&id.StartsWith(@"HID\");
    string group=sony?id:key;
    Target prior;
    if(groups.TryGetValue(group,out prior)){xbox|=prior.xbox;prior.xbox=xbox;}
    if(prior==null||game)groups[group]=new Target{xbox=xbox,id=id,key=key,name=name,receiver=code=="3537:10A8",sony=sony,detail=name+"   |   "+code+Environment.NewLine+link+"   /   "+lighting};
   }
  }finally{SetupDiDestroyDeviceInfoList(set);}
  var rows=new List<Target>(groups.Values);
  var keys=rows.ConvertAll(d=>d.key);
  foreach(Target d in rows)if(keys.FindAll(k=>k==d.key).Count>1)d.key=d.id;
  return rows.ToArray();
 }
}
class Pad : IDisposable {
 [StructLayout(LayoutKind.Sequential)] struct Device {public IntPtr handle; public uint type;}
 [DllImport("user32.dll")] static extern uint GetRawInputDeviceList([Out] Device[] list,ref uint count,uint size);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint GetRawInputDeviceInfo(IntPtr h,uint what,IntPtr buf,ref uint size);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,uint mode,uint flags,IntPtr template);
 [DllImport("hid.dll")] static extern bool HidD_GetAttributes(SafeFileHandle h,[In,Out] byte[] attr);
 [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h,out IntPtr data);
 [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr data);
 [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data,[Out] ushort[] caps);
 [DllImport("kernel32.dll")] static extern bool WriteFile(SafeFileHandle h,byte[] data,int size,out int written,IntPtr ov);
 SafeFileHandle file;
 int length,seq,outputCapacity;
 readonly int inputLength;
 public Pad():this(64){}
 internal Pad(int reportLength){inputLength=reportLength;}
 public bool Bluetooth {get{return length==78||inputLength==78||inputLength==10;}}
 string devicePath;
 volatile bool closing;
 public volatile int sample=-1,jack=-1;
 public bool track;
 sealed class ReportSnapshot {
  public readonly byte[] Data;
  public readonly int Power;
  public readonly int Tick=Environment.TickCount;
  public ReportSnapshot(byte[] report,int axesOffset){
   // DualSense status[0] follows 52 payload bytes. Basic Bluetooth has no status.
   Power=axesOffset==1?-1:report[axesOffset==0?53:54];
   if(axesOffset==0){
    Data=new byte[19];Array.Copy(report,Data,11);
   }else{
    // Normalize basic and extended wireless reports for the model and overlay.
    Data=new byte[axesOffset==1?11:19];Data[0]=report[0];Array.Copy(report,axesOffset,Data,1,4);
    // Basic Bluetooth puts three button bytes before L2/R2.
    Array.Copy(report,axesOffset==1?8:6,Data,5,2);Array.Copy(report,axesOffset==1?5:9,Data,8,3);Data[10]&=3;
   }
   // Two packed 4-byte contacts at common payload offset 32.
   if(axesOffset!=1)Array.Copy(report,axesOffset==0?33:34,Data,11,8);
  }
 }
 internal static bool Contact(byte[] frame,int index,out int x,out int y){
  x=y=0;
  if(frame==null||frame.Length<19||(uint)index>1)return false;
  int p=11+4*index;
  if((frame[p]&128)!=0)return false;
  x=frame[p+1]|((frame[p+2]&15)<<8);
  y=(frame[p+2]>>4)|(frame[p+3]<<4);
  return x<1920&&y<1080;
 }
 volatile ReportSnapshot latest;
 internal volatile InputCapture Capture;
 public byte[] buttons {get{var report=latest;return report==null||lost||closing||(Bluetooth&&unchecked(Environment.TickCount-report.Tick)>500)?null:report.Data;}}
 public bool FreshReport(out byte[] data,out int power){
  return FreshReportAt(Environment.TickCount,out data,out power);
 }
 internal bool FreshReportAt(int tick,out byte[] data,out int power){
  var report=latest;
  data=null;power=-1;
  if(closing||lost||report==null||unchecked(tick-report.Tick)>500)return false;
  data=report.Data;power=report.Power;return true;
 }
 internal void Receive(byte[] b,int n){
  if(closing||lost||b==null||n<=0||n>b.Length||n>inputLength)return;
  var run=Capture;
  long tick=run==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
  int offset;
  if(Bluetooth){
   if(!track)return;
   // Simple 0x01 may be padded by Windows to the maximum HID input length.
   if(b[0]==1&&(n==10||n==78))offset=1;
   else if(b[0]==0x31&&n==78&&BitConverter.ToUInt32(b,74)==BluetoothCrc(0xa1,b))
    offset=2;
   else return;
  }else{
   if(n!=64||b[0]!=1)return;
   sample=b[5]+256*b[6];jack=b[54]&3;
   if(!track)return;
   ObserveMic(b[10]);offset=0;
  }
  var report=new ReportSnapshot(b,offset);
  if(run!=null)run.Hid(report.Data,tick);
  latest=report;
 }
 bool releasedMic;int pendingMic;
 public void ObserveMic(byte keys){
  if((keys&4)==0){releasedMic=true;return;}
  if(releasedMic)System.Threading.Interlocked.Increment(ref pendingMic);
  releasedMic=false;
 }
 public bool TakeMicPress(){return (System.Threading.Interlocked.Exchange(ref pendingMic,0)&1)!=0;}public volatile bool lost;
 // Linux hid-playstation dualsense_output_report_common: valid_flag1 bit 0, mute_button_led only.
 public static byte[] MicLampReport(int size,bool muted){
  if(size!=48&&size!=63)throw new ArgumentException();
  byte[] b=new byte[size];b[0]=2;b[2]=1;b[9]=(byte)(muted?1:0);return b;
 }
 public bool SetMicLamp(bool muted){
  if(Bluetooth||lost)return false;
  byte[] b=MicLampReport(length,muted);int n;
  return WriteFile(file,b,length,out n,IntPtr.Zero)&&n==length;
 }
 SafeFileHandle reader;
 [DllImport("kernel32.dll")] static extern bool ReadFile(SafeFileHandle h,[Out] byte[] data,int size,out int read,IntPtr ov);
 [DllImport("kernel32.dll")] static extern bool CancelIoEx(SafeFileHandle h,IntPtr ov);
 public void Listen(){
  reader=CreateFile(devicePath,0x80000000,3,IntPtr.Zero,3,0,IntPtr.Zero);
  if(reader.IsInvalid){lost=true;return;}
  System.Threading.Thread thread=new System.Threading.Thread(new System.Threading.ThreadStart(delegate{
   byte[] b=new byte[inputLength];int n;
   try{
    while(!closing&&ReadFile(reader,b,b.Length,out n,IntPtr.Zero)){
     Receive(b,n);
    }
   }catch(ObjectDisposedException){}
   finally{lost=true;}
  }));
  thread.IsBackground=true;thread.Start();
 }
 public void Dispose(){
  closing=true;
  if(reader!=null){if(!reader.IsInvalid)CancelIoEx(reader,IntPtr.Zero);reader.Dispose();}
  if(file!=null)file.Dispose();
 }
 // USB common report offset 10 = right, 21 = left. Feedback across 10 zones.
 static void Feedback(byte[] b,int pos,int zone,int strength){
  if(strength==0){b[pos]=5;return;}
  if(strength<1||strength>4||zone<0||zone>9)throw new ArgumentOutOfRangeException();
  b[pos]=0x21;
  int mask=0,forces=0;
  for(int j=zone;j<10;j++){mask|=1<<j;forces|=(strength-1)<<(3*j);}
  b[pos+1]=(byte)mask;b[pos+2]=(byte)(mask>>8);
  BitConverter.GetBytes(forces).CopyTo(b,pos+3);
 }
 public static byte[] Effects(int size,int left,int ls,int right,int rs){
  byte[] b=new byte[size];b[0]=2;b[1]=12;
  Feedback(b,11,right,rs);Feedback(b,22,left,ls);return b;
 }
 internal static byte[] TriggerReport(int size,int sequence,int left,int ls,int right,int rs){
  if(size!=78)return Effects(size,left,ls,right,rs);
  // Same DualSense common payload as USB. Enable only the two trigger fields.
  byte[] payload=Effects(48,left,ls,right,rs);
  byte[] b=new byte[78];b[0]=0x31;b[1]=(byte)((sequence&15)<<4);b[2]=0x10;
  Array.Copy(payload,1,b,3,47);
  BitConverter.GetBytes(BluetoothCrc(0xa2,b)).CopyTo(b,74);
  return b;
 }
 public bool Trigger(int left,int ls,int right,int rs){
  if(Bluetooth&&outputCapacity==0)return false;
  return WriteOutput(TriggerReport(length,seq++,left,ls,right,rs));
 }
 internal static bool IsBluetoothInput(int input,int output){
  return (input==78||input==10)&&(output==78||output==547);
 }
 public static Pad Find(bool wired,string target){
  return OpenTarget(target,wired?Access.Usb:Access.Output);
 }
 public static Pad FindBluetoothInput(string target){
  return OpenTarget(target,Access.BluetoothInput);
 }
 enum Access {Usb,Output,BluetoothInput}
 static Pad OpenTarget(string target,Access access){
  uint n=0,s=(uint)Marshal.SizeOf(typeof(Device));
  GetRawInputDeviceList(null,ref n,s);
  Device[] list=new Device[n];
  if(GetRawInputDeviceList(list,ref n,s)==uint.MaxValue)return null;
  foreach(Device d in list){
   if(d.type!=2)continue;
   IntPtr buf=Marshal.AllocHGlobal(8192);
   string path;
   try{
    uint chars=4096;
    if(GetRawInputDeviceInfo(d.handle,0x20000007,buf,ref chars)==uint.MaxValue)continue;
    path=Marshal.PtrToStringUni(buf).ToLowerInvariant();
   }finally{Marshal.FreeHGlobal(buf);}
   if(!path.StartsWith(@"\\?\hid#")||!path.Contains("054c")||!path.Contains("0ce6"))continue;
   string[] pieces=path.Substring(4).Split('#');
   if(pieces.Length!=4||!string.Equals(string.Join("\\",pieces,0,3),target,StringComparison.OrdinalIgnoreCase))continue;
   // Query-only access for Bluetooth input. Listen opens the read handle.
   SafeFileHandle h=CreateFile(path,access==Access.BluetoothInput?0u:0x40000000u,3,IntPtr.Zero,3,0,IntPtr.Zero);
   if(h.IsInvalid){h.Dispose();continue;}
   byte[] a=new byte[12];a[0]=12;
   IntPtr p;
   if(HidD_GetAttributes(h,a)&&BitConverter.ToUInt16(a,4)==0x54c&&BitConverter.ToUInt16(a,6)==0xce6&&HidD_GetPreparsedData(h,out p)){
    ushort[] c=new ushort[32];
    try{
     if(HidP_GetCaps(p,c)==0x110000&&c[0]==5&&c[1]==1){
      if(access==Access.BluetoothInput){
       if(IsBluetoothInput(c[2],c[3]))return new Pad(c[2]){devicePath=path,file=h,length=c[3]};
      }else if(access==Access.Output&&IsBluetoothInput(c[2],c[3])){
       // HID caps list the longest output, but light report 0x31 is always 78 bytes.
       return new Pad(c[2]){devicePath=path,file=h,length=78,outputCapacity=c[3]};
      }else if(c[2]==64&&(c[3]==48||c[3]==63))
       return new Pad{devicePath=path,file=h,length=c[3]};
     }
    }finally{HidD_FreePreparsedData(p);}
   }
   h.Dispose();
  }
  return null;
 }
 // DualSense common report: only lightbar control or lightbar setup.
 public static byte[] Report(int size,int sequence,Color color,bool setup){
  byte[] b=new byte[size]; bool bt=size==78; int i=bt?3:1;
  b[0]=(byte)(bt?49:2);
  if(setup){b[i+38]=2;b[i+41]=2;}
  else{b[i+1]=4;b[i+44]=color.R;b[i+45]=color.G;b[i+46]=color.B;}
  if(bt){
   b[1]=(byte)((sequence&15)<<4);b[2]=16;
   BitConverter.GetBytes(BluetoothCrc(0xa2,b)).CopyTo(b,74);
  }
  return b;
 }
 static uint BluetoothCrc(uint header,byte[] b){
  uint crc=0xffffffff;
  for(int j=-1;j<74;j++){
   crc^=j<0?header:b[j];
   for(int k=0;k<8;k++)crc=(crc>>1)^((crc&1)==1?0xedb88320u:0u);
  }
  return ~crc;
 }
 // Linux hid-playstation.c dualsense_output_report_common. USB only.
 // Select R -> speaker with moderate speaker gain, or L/R -> jack.
 public bool RouteSpeaker(bool speaker,int gain=85){
  // hid-playstation.c reports 0x3d through 0x64. Leave preamp untouched.
  if(gain<61||gain>100)return false;
  if(Bluetooth||lost||(speaker&&jack!=0))return false;
  byte[] b=new byte[length];b[0]=2;b[1]=(byte)(speaker?0xa0:0x80);
  if(speaker){b[6]=(byte)gain;b[8]=0x30;}
  int n;return WriteFile(file,b,length,out n,IntPtr.Zero)&&n==length;
 }
 public bool Send(Color color,bool setup){
  return WriteOutput(Report(length,seq++,color,setup));
 }
 bool WriteOutput(byte[] b){int n;
  // Windows HID requires an OutputReportByteLength buffer. CRC covers only report 0x31.
  if(outputCapacity>b.Length)Array.Resize(ref b,outputCapacity);
  return WriteFile(file,b,b.Length,out n,IntPtr.Zero)&&n==b.Length;
 }
}
partial class Prism : Form {
 Label status,hex,level,rate;
 Panel strip=new Panel();
 TrackBar brightness=new TrackBar(),speed=new TrackBar();
 ComboBox mode=new ComboBox(),slot=new ComboBox();
 Color tint=Color.FromArgb(32,170,255),current;
 Timer timer=new Timer();
 double phase;

 Label Caption(string t,int x,int y,int w,int font){
  Label l=new Label{Text=t,Font=new Font("Segoe UI",font),ForeColor=ForeColor};
  l.SetBounds(x,y,w,34);Controls.Add(l);return l;
 }
 Button ActionButton(string t,int x,int y,int w,Color color,EventHandler click){
  Button b=new Button{Text=t,FlatStyle=FlatStyle.Flat,BackColor=color,ForeColor=Color.White};
  b.FlatAppearance.BorderSize=0;b.SetBounds(x,y,w,38);b.Click+=click;Controls.Add(b);return b;
 }
 void List(ComboBox c,int x,int y,int w,params string[] items){
  c.DropDownStyle=ComboBoxStyle.DropDownList;c.Items.AddRange(items);c.SelectedIndex=0;
  c.SetBounds(x,y,w,32);Controls.Add(c);
 }
 void Slider(TrackBar b,int y,int min,int max,int value){
  b.Minimum=min;b.Maximum=max;b.Value=value;b.TickStyle=TickStyle.None;
  b.SetBounds(23,y,448,40);Controls.Add(b);
 }
 Color gray=Color.FromArgb(50,56,76),blue=Color.FromArgb(66,85,206);
 TabControl tabs=new TabControl();
 TabPage triggers=new TabPage((Lang.T(37)));
 Pad usb; bool active;
 Label info;
 NumericUpDown[] zone=new NumericUpDown[2],force=new NumericUpDown[2],threshold=new NumericUpDown[2];
 ProgressBar[] bars=new ProgressBar[2];Label[] readings=new Label[2];
 Button applyEffect,clearEffect;
 NumericUpDown Number(int x,int y,int min,int max,int value){
  NumericUpDown n=new NumericUpDown{Minimum=min,Maximum=max,Value=value};
  n.SetBounds(x,y,104,30);triggers.Controls.Add(n);return n;
 }
 Label Note(string text,int x,int y,int w,int size){
  Label l=Caption(text,x,y,w,size);triggers.Controls.Add(l);return l;
 }
 TabPage hair=new TabPage((Lang.T(38)));
 NumericUpDown[] point=new NumericUpDown[2],gap=new NumericUpDown[2];
 Label[] readout=new Label[2];
 CheckBox preview=new CheckBox();
 int[] output=new int[2];
 static int Map(int raw,int press,int margin,int previous){
  int cutoff=previous==255?Math.Max(1,press-margin):press;
  return raw>=cutoff?255:0;
 }
 void HairNote(string t,int x,int y,int w,int font){
  hair.Controls.Add(Caption(t,x,y,w,font));
 }
 void HairTab(){
  hair.BackColor=BackColor;tabs.TabPages.Add(hair);
  HairNote((Lang.T(38)),22,14,450,17);
  HairNote((Lang.T(39)),23,58,460,11);
  preview.Text=(Lang.T(40));preview.SetBounds(25,95,300,32);hair.Controls.Add(preview);
  preview.CheckedChanged+=delegate{UpdateTest(-1);};
  for(int j=0;j<2;j++){
   int y=142+140*j;
   readout[j]=Caption("",24,y,455,11);hair.Controls.Add(readout[j]);
   HairNote((Lang.T(41)),24,y+40,185,10);
   HairNote((Lang.T(42)),245,y+40,215,10);
   point[j]=Number(28,y+72,1,255,1);gap[j]=Number(250,y+72,0,10,0);
   hair.Controls.Add(point[j]);hair.Controls.Add(gap[j]);
   point[j].ValueChanged+=delegate{UpdateTest(-1);};
   gap[j].ValueChanged+=delegate{UpdateTest(-1);};
  }
  HairNote((Lang.T(43)),23,426,464,10);
  HairNote((Lang.T(44)),23,461,460,10);
  HairNote((Lang.T(45)),23,495,460,10);
  hair.Controls.Add(ActionButton((Lang.T(46)),26,529,185,gray,delegate{Connect();}));
  UpdateTest(-1);
 }
 void UpdateTest(int sample){
  for(int j=0;j<2;j++){
   int raw=(sample>>(8*j))&255;
   output[j]=!preview.Checked||sample<0?0:Map(raw,(int)point[j].Value,(int)gap[j].Value,output[j]);
   readout[j].Text=(j==0?"L2    ":"R2    ")+(!preview.Checked?(Lang.T(47)):sample<0?(Lang.T(48)):(Lang.T(49)+" ")+raw+(" "+Lang.T(50)+" ")+output[j]+" / 255");
  }
 }
 bool CheckMapping(){
  tabs.SelectedTab=hair;preview.Checked=true;
  UpdateTest(1);bool pass=output[0]==255&&output[1]==0;
  point[1].Value=5;gap[1].Value=2;
  UpdateTest(4<<8);pass&=output[0]==0&&output[1]==0;
  UpdateTest(5<<8);pass&=output[1]==255;
  UpdateTest(3<<8);pass&=output[1]==255;
  UpdateTest(2<<8);pass&=output[1]==0;
  UpdateTest(65535);pass&=output[0]==255&&output[1]==255;
  UpdateTest(-1);pass&=output[0]==0&&output[1]==0;
  UpdateTest(65535);preview.Checked=false;pass&=output[0]==0&&output[1]==0;
  for(int p=1;p<=255;p++)for(int m=0;m<=10;m++)for(int raw=0;raw<=255;raw++){
   if(Map(raw,p,m,0)!=(raw>=p?255:0)||Map(raw,p,m,255)!=(raw>0&&raw+m>=p?255:0))return false;
  }
  return pass;
 }
 TabPage devices=new TabPage((Lang.T(51)));
 Label updated;
 TextBox inventory;
 Button refresh;
 Timer poll=new Timer();
 bool scanning,scanFailed;
 int scans;
 Panel deviceCards=new Panel();
 void DrawDevices(Target[] found){
  deviceCards.SuspendLayout();
  try{
   while(deviceCards.Controls.Count>0)deviceCards.Controls[0].Dispose();
   int top=0;
   foreach(Target d in found){
    string[] parts=d.detail.Split(new[]{Environment.NewLine},StringSplitOptions.None);
    string link=d.receiver?(Lang.T(52)):parts[parts.Length-1].Split('/')[0].Trim();
    string title=d.receiver?"GameSir G7 Pro":d.name.Replace(" (XInput)","");
    var card=new Panel{BackColor=Color.FromArgb(34,40,58),Bounds=new Rectangle(0,top,428,88)};
    var accent=d.sony?Color.Aquamarine:Color.FromArgb(185,194,219);
    card.Controls.Add(new Panel{BackColor=accent,Bounds=new Rectangle(0,0,4,88)});
    card.Controls.Add(new Label{Text=title,UseMnemonic=false,AutoEllipsis=true,Font=new Font("Segoe UI",12,FontStyle.Bold),Bounds=new Rectangle(16,11,396,30)});
    card.Controls.Add(new Label{Text=link,AutoEllipsis=true,Bounds=new Rectangle(17,50,201,27),ForeColor=Color.LightSteelBlue});
    card.Controls.Add(new Label{Text=d.sony?(Lang.T(54)):(Lang.T(21)),ForeColor=accent,TextAlign=ContentAlignment.TopRight,Bounds=new Rectangle(216,50,194,27)});
    deviceCards.Controls.Add(card);top+=100;
   }
   if(top==0)deviceCards.Controls.Add(new Label{Text=(Lang.T(55)),AutoSize=true,Location=new Point(8,14)});
  }finally{deviceCards.ResumeLayout();}
 }
 void DeviceTab(){
  devices.BackColor=BackColor;tabs.TabPages.Add(devices);
  devices.Controls.Add(Caption((Lang.T(56)),22,18,440,17));
  updated=Caption("",24,67,300,10);devices.Controls.Add(updated);
  refresh=ActionButton((Lang.T(57)),340,54,130,blue,delegate{ScanDevices();});devices.Controls.Add(refresh);
  inventory=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.None,BackColor=gray,ForeColor=Color.White,Font=new Font("Segoe UI",11)};
  deviceCards.SetBounds(23,111,452,351);deviceCards.AutoScroll=true;devices.Controls.Add(deviceCards);
  devices.Controls.Add(Caption((Lang.T(58)),22,480,460,10));
  devices.Controls.Add(Caption((Lang.T(59)),22,518,460,10));
  poll.Interval=3000;poll.Tick+=delegate{ScanDevices();};poll.Start();
 }
 void ScanDevices(){
  if(scanning)return;
  scanning=true;refresh.Enabled=false;
  var worker=new System.ComponentModel.BackgroundWorker();
  worker.DoWork+=delegate(object sender,System.ComponentModel.DoWorkEventArgs e){e.Result=Controllers.Scan();};
  worker.RunWorkerCompleted+=delegate(object sender,System.ComponentModel.RunWorkerCompletedEventArgs e){
   worker.Dispose();if(IsDisposed||Disposing)return;
   scanning=false;refresh.Enabled=true;
   if(e.Error!=null){scanFailed=true;updated.Text=(Lang.T(60));inventory.Clear();DrawDevices(new Target[0]);return;}
   scans++;
   Target[] found=(Target[])e.Result;
   Merge(found);AccessoriesFor(found);
   string[] rows=Array.ConvertAll(found,d=>d.detail);
   string currentList=rows.Length==0?(Lang.T(61)):string.Join(Environment.NewLine+Environment.NewLine,rows);
   if(inventory.Text!=currentList){inventory.Text=currentList;DrawDevices(found);}
   updated.Text=rows.Length+(rows.Length==1?(" "+Lang.T(62)):(" "+Lang.T(63)))+("    "+Lang.T(64)+" ")+DateTime.Now.ToString("HH:mm:ss");
  };worker.RunWorkerAsync();
 }
 void BuildTabs(){
  TabPage rgb=new TabPage((Lang.T(66)));
  rgb.BackColor=triggers.BackColor=BackColor;
  while(Controls.Count>0)rgb.Controls.Add(Controls[0]);
  ClientSize=new Size(506,604);tabs.Dock=DockStyle.Fill;tabs.TabPages.Add(rgb);tabs.TabPages.Add(triggers);Controls.Add(tabs);
  Note((Lang.T(67)),22,12,445,17);
  Note((Lang.T(68)),23,53,465,10);
  for(int j=0;j<2;j++){
   int y=88+j*155;
   Note(j==0?"L2":"R2",23,y,55,13);
   readings[j]=Note((Lang.T(69)),90,y+3,372,10);
   bars[j]=new ProgressBar{Maximum=255};bars[j].SetBounds(26,y+35,437,12);triggers.Controls.Add(bars[j]);
   Note((Lang.T(70)),23,y+61,145,10);
   Note((Lang.T(71)),180,y+61,140,10);
   Note((Lang.T(72)),342,y+61,133,10);
   zone[j]=Number(26,y+94,0,9,1);force[j]=Number(184,y+94,0,4,0);threshold[j]=Number(345,y+94,1,100,15);
  }
  Note((Lang.T(73)),23,395,460,10);
  applyEffect=ActionButton((Lang.T(74)),26,433,210,blue,delegate{SetEffect(false);});
  clearEffect=ActionButton((Lang.T(75)),249,433,214,gray,delegate{SetEffect(true);});
  triggers.Controls.Add(applyEffect);triggers.Controls.Add(clearEffect);
  info=Note((Lang.T(76)),23,487,455,10);
  Button retry=ActionButton((Lang.T(46)),26,521,172,gray,delegate{Connect();});
  triggers.Controls.Add(retry);
  HairTab();DeviceTab();
  tabs.SelectedIndexChanged+=delegate{if(tabs.SelectedTab==devices)ScanDevices();else if((tabs.SelectedTab==hair||tabs.SelectedTab==triggers)&&usb==null)Connect();};
 }
 bool Release(){
  bool ok=true;
  if(usb!=null){
   if(active)ok=usb.Trigger(0,0,0,0);
   usb.Dispose();usb=null;
  }
  active=false;return ok;
 }
 void Connect(){
  bool released=Release();usb=selected!=null&&selected.sony?Pad.Find(false,selected.id):null;
  if(usb!=null&&!usb.Bluetooth)usb.Listen();
  info.Text=!released?(Lang.T(77)):usb==null?(Lang.T(78)):(Lang.T(79));
 }
 void SetEffect(bool clear){
  if(clear)force[0].Value=force[1].Value=0;
  if(usb==null)Connect();
  if(usb==null)return;
  int l=(int)force[0].Value,r=(int)force[1].Value;
  if(usb.Trigger((int)zone[0].Value,l,(int)zone[1].Value,r)){
   active=l+r>0;info.Text=active?(Lang.T(80)+" ")+l+("    "+Lang.T(81)+" ")+r:(Lang.T(82));
  }else{active=true;Release();info.Text=(Lang.T(83));}
 }
 void MonitorInput(){
  if(usb!=null&&usb.lost){Release();info.Text=(Lang.T(84));}
  int v=usb==null?-1:usb.sample;
  if(usb!=null&&usb.Bluetooth&&selected!=null&&selected.id==watching&&readerPad!=null&&readerPad.Bluetooth){
   byte[] snapshot=readerPad.buttons;
   if(snapshot!=null)v=snapshot[5]+256*snapshot[6];
  }
  UpdateTest(v);
  for(int j=0;j<2;j++){
   int raw=v<0?0:(v>>(8*j))&255;
   bars[j].Value=raw;
   readings[j].Text=v<0?(Lang.T(48)):(raw*100/255)+"%   /   "+(raw*100>=255*threshold[j].Value?(Lang.T(85)):(Lang.T(86)));
  }
 }
 public Prism(){
  Text="PrismPad";Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(19,22,33);
  ForeColor=Color.WhiteSmoke;ClientSize=new Size(496,560);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  StartPosition=FormStartPosition.CenterScreen;
  status=Caption((Lang.T(88)),16,12,335,10);
  strip.SetBounds(30,101,436,12);Controls.Add(strip);
  hex=Caption("",28,131,135,12);
  List(mode,171,130,145,(Lang.T(89)),(Lang.T(90)),(Lang.T(91)));
  ActionButton((Lang.T(92)),328,125,138,gray,delegate{
   Target opening=selected;
   using(ColorDialog dialog=new ColorDialog{Color=tint,FullOpen=true}){
    if(dialog.ShowDialog()==DialogResult.OK&&selected==opening)Pick(dialog.Color);
   }
  });
  int x=30;
  foreach(int rgb in new[]{0x20aaff,0x694fff,0xcc34ff,0xff326c,0xff8526,0x20dea0,0xffffff}){
   Color swatch=Color.FromArgb(rgb>>16,(rgb>>8)&255,rgb&255);
   ActionButton("",x,182,52,swatch,delegate{Pick(swatch);}).AccessibleName=ColorTranslator.ToHtml(swatch);x+=64;
  }
  level=Caption("",28,241,440,11);Slider(brightness,270,0,100,70);
  rate=Caption("",28,315,440,11);Slider(speed,345,1,20,5);
  List(slot,30,402,155,(Lang.T(93)),(Lang.T(94)),(Lang.T(95)),(Lang.T(96)));
  saveButton=ActionButton((Lang.T(97)),198,397,128,gray,delegate{Profile(true);});
  loadButton=ActionButton((Lang.T(98)),338,397,128,gray,delegate{Profile(false);});
  ActionButton((Lang.T(99)),30,456,208,blue,delegate{Apply();});
  ActionButton((Lang.T(100)),250,456,216,gray,delegate{Stop();status.Text=(Lang.T(101));});
  SelectionUI();
  BuildTabs();BuildAudio();BuildDiagnostics();Branding();timer.Interval=40;timer.Tick+=delegate{Frame();MonitorInput();};timer.Start();
  editor.Enabled=false;Frame();
 }
 void Pick(Color c){tint=c;if(mode.SelectedIndex==1)mode.SelectedIndex=0;}
 static Color Wheel(double p){
  double h=p*6;int a=(int)((h-(int)h)*255),b=255-a;
  switch((int)h){
   case 0:return Color.FromArgb(255,a,0);case 1:return Color.FromArgb(b,255,0);
   case 2:return Color.FromArgb(0,255,a);case 3:return Color.FromArgb(0,b,255);
   case 4:return Color.FromArgb(a,0,255);default:return Color.FromArgb(255,0,b);
  }
 }
 void Frame(){
  phase=(phase+0.04/speed.Value)%1;
  Color c=mode.SelectedIndex==1?Wheel(phase):tint;
  double f=brightness.Value/100.0;
  if(mode.SelectedIndex==2)f*=0.55+0.45*Math.Cos(phase*2*Math.PI);
  Color next=mode.SelectedIndex==0?Color.FromArgb(c.R*brightness.Value/100,c.G*brightness.Value/100,c.B*brightness.Value/100):Color.FromArgb((int)(c.R*f),(int)(c.G*f),(int)(c.B*f));
  current=next;
  strip.BackColor=current;hex.Text=ColorTranslator.ToHtml(current);
  level.Text=(Lang.T(102)+"     ")+brightness.Value+"%";
  rate.Text=(Lang.T(103)+"     ")+speed.Value+(" "+Lang.T(104));speed.Enabled=mode.SelectedIndex!=0;
  Output();
 }
 protected override void OnFormClosed(FormClosedEventArgs e){redraw.Dispose();StopCapture();StopWatching();soundClock.Dispose();CloseSound();poll.Dispose();timer.Dispose();Release();foreach(Light l in lights.Values)l.Close();base.OnFormClosed(e);}
 [STAThread] static int Main(string[] args){
  if(args.Length==0)return Run(args);
  if(args.Length!=1||Array.IndexOf(new[]{"--check","--rgb-preview","--devices","--audio-check"},args[0])<0)return 2;
  Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
  try{return Run(args);}catch(Exception error){Console.Error.WriteLine(error.GetType().Name);return 1;}
 }
 static int Run(string[] args){
  int resultCode=args.Length==0?0:1;
  if(args.Length==1&&args[0]=="--audio-check")return InspectAudio();
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  using(Prism app=new Prism()){
   app.testing=args.Length!=0;
   if(args.Length==0)app.Shown+=delegate{app.ScanDevices();};
   if(args.Length==1&&args[0]=="--devices"){
    app.Shown+=delegate{
     app.tabs.SelectedTab=app.devices;
     Timer verify=new Timer{Interval=150};
     int stage=0,count=0;bool valid=false;string log="";
     verify.Tick+=delegate{
      if(app.scanFailed||++count>80){verify.Stop();app.Close();return;}
      if(app.scanning)return;
      if(stage==0){log=app.BindingCheck(out valid)+app.updated.Text+"\r\n"+app.inventory.Text;stage++;app.refresh.PerformClick();return;}
      if(stage==1){log+="\r\nManual "+app.updated.Text;stage++;return;}
      if(count<30||app.scans<3)return;
      verify.Stop();File.WriteAllText(Path.Combine(Application.StartupPath,"controllers-test.txt"),log+"\r\nAuto "+app.updated.Text+"\r\n"+app.inventory.Text);
      resultCode=valid&&app.lightingPassed?0:1;app.Close();
     };verify.Start();
    };
   }
   if(args.Length==1&&args[0]=="--check"){
    app.Shown+=delegate{
     bool pass=app.CheckMapping();
     string log="Mapping checks "+pass;
     app.tabs.SelectedIndex=1;app.tabs.SelectedIndex=0;
     File.WriteAllText(Path.Combine(Application.StartupPath,"mapping-test.txt"),log);
     resultCode=pass?0:1;
     app.Close();
    };
   }
   if(args.Length==1&&args[0]=="--rgb-preview"){
    app.Shown+=delegate{
     app.Merge(Controllers.Scan());string result=app.status.Text;
     app.mode.SelectedIndex=1;app.Frame();Color first=app.current;app.Frame();
     result+=" "+first+" "+app.current;bool ok=first!=app.current;app.mode.SelectedIndex=2;app.Frame();
     Color breath=app.current;ok&=breath.B<179;app.mode.SelectedIndex=0;app.Frame();
     byte[] report=Pad.Report(48,0,app.current,false);
     result+=" "+breath+" "+app.current;ok&=report[0]==2&&report[2]==4&&report[45]==22&&report[46]==119&&report[47]==178;
     app.tabs.SelectedIndex=1;
     byte[] fx=Pad.Effects(48,1,2,0,0);
     bool layout=fx[1]==12&&fx[11]==5&&fx[22]==33&&fx[23]==254&&fx[24]==3&&fx[25]==72;
     ok&=layout&&app.lightingPassed;
     result+=" | Trigger layout "+layout;
     result+=" | USB available "+(app.usb!=null);
     File.WriteAllText(Path.Combine(Application.StartupPath,"test.txt"),"UI and effect checks "+ok+" | "+result);
     resultCode=ok?0:1;
     app.Close();
    };
   }
   Application.Run(app);
  }
  return resultCode;
 }
}























