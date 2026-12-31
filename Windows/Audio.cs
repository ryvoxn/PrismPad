using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using System.IO;

// Windows MMDevice, endpoint volume and shared-mode WASAPI. No capture streams.
[ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class AudioEnumerator {}
[ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevices {
 void EnumAudioEndpoints(int flow,int mask,out IntPtr devices);
 void GetDefaultAudioEndpoint(int flow,int role,out IDevice device);
 void GetDevice([MarshalAs(UnmanagedType.LPWStr)]string id,out IDevice device);
}
[ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevice {
 void Activate(ref Guid iid,int context,IntPtr props,[MarshalAs(UnmanagedType.IUnknown)]out object service);
 void OpenPropertyStore(int access,out IntPtr store);
 void GetId([MarshalAs(UnmanagedType.LPWStr)]out string id);
 void GetState(out uint state);
}
[ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ILevel {
 void Register(IntPtr cb);void Unregister(IntPtr cb);void Channels(out uint n);
 void SetDb(float db,IntPtr context);void SetScalar(float v,IntPtr context);
 void GetDb(out float db);void GetScalar(out float v);
 void SetChannelDb(uint ch,float v,IntPtr context);void SetChannel(uint ch,float v,IntPtr context);
 void GetChannelDb(uint ch,out float db);void GetChannel(uint ch,out float v);
 void SetMute([MarshalAs(UnmanagedType.Bool)]bool mute,IntPtr context);
 void GetMute([MarshalAs(UnmanagedType.Bool)]out bool mute);
}
[ComImport,Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IStreamAudio {
 void Initialize(int share,uint flags,long duration,long period,IntPtr format,IntPtr session);
 void GetBufferSize(out uint frames);void Latency(out long delay);void Padding(out uint frames);
 void IsFormatSupported(int mode,IntPtr fmt,out IntPtr match);void GetMixFormat(out IntPtr format);
 void Period(out long normal,out long min);void Start();void Stop();void Reset();void Event(IntPtr h);
 void GetService(ref Guid id,[MarshalAs(UnmanagedType.IUnknown)]out object service);
}
[ComImport,Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IRenderAudio {void GetBuffer(uint frames,out IntPtr data);void ReleaseBuffer(uint frames,uint flags);}
class Endpoint : IDisposable {
 IDevice device;ILevel volume;
 public string info=(Lang.T(242));public int level;public bool muted,primary;
 public bool Ready{get{return volume!=null;}}
 public Endpoint(string id,int flow){
  if(id==null)return;
  IDevices list=null;IDevice normal=null;
  try{
   list=(IDevices)new AudioEnumerator();list.GetDevice(id,out device);
   uint state;device.GetState(out state);
   if(state!=1){info=state==2?(Lang.T(243)):state==8?(Lang.T(244)):(Lang.T(245));return;}
   try{list.GetDefaultAudioEndpoint(flow,1,out normal);string key;normal.GetId(out key);primary=string.Equals(key,id,StringComparison.OrdinalIgnoreCase);}catch(COMException){}
   Guid g=typeof(ILevel).GUID;object obj;device.Activate(ref g,23,IntPtr.Zero,out obj);
   volume=(ILevel)obj;Read();
  }catch(COMException e){Dispose();info=(Lang.T(242)+" ")+e.ErrorCode.ToString("X");}
  finally{Free(normal);Free(list);}
 }
 static void Free(object o){if(o!=null)Marshal.ReleaseComObject(o);}
 public void Dispose(){Free(volume);volume=null;Free(device);device=null;}
 public void Read(){
  float value;volume.GetScalar(out value);volume.GetMute(out muted);
  level=(int)Math.Round(100*value);
  info=level+"%"+(muted?("  "+Lang.T(246)):("  "+Lang.T(247)))+(primary?("  "+Lang.T(248)):("  "+Lang.T(249)));
 }
 public string FormatInfo(){ Guid g=typeof(IStreamAudio).GUID;object o;device.Activate(ref g,23,IntPtr.Zero,out o);IntPtr f=IntPtr.Zero;try{((IStreamAudio)o).GetMixFormat(out f);return (Lang.T(250)+" ")+Marshal.ReadInt16(f,2)+(" "+Lang.T(251)+" ")+Marshal.ReadInt32(f,4)+" Hz";}finally{if(f!=IntPtr.Zero)Marshal.FreeCoTaskMem(f);Free(o);} }
 public string Right(){uint n;volume.Channels(out n);float v;if(n<2)return (Lang.T(253));volume.GetChannel(1,out v);return (Lang.T(254)+" ")+Math.Round(100*v)+"%"; }
 public void Set(int value){volume.SetScalar(value/100f,IntPtr.Zero);Read();}
 public void Toggle(){Read();volume.SetMute(!muted,IntPtr.Zero);Read();}
 // Faded 880 Hz test on the right channel routed to the speaker. Never use default-device fallback.
 public void Tone(int choice){
  double amplitude=new double[]{0.09,0.18,0.30}[choice];
  IStreamAudio audio=null;IRenderAudio render=null;IntPtr fmt=IntPtr.Zero;
  try{
   Guid g=typeof(IStreamAudio).GUID;object obj;device.Activate(ref g,23,IntPtr.Zero,out obj);
   audio=(IStreamAudio)obj;audio.GetMixFormat(out fmt);
   int channels=Marshal.ReadInt16(fmt,2),hz=Marshal.ReadInt32(fmt,4),tag=(ushort)Marshal.ReadInt16(fmt);
   if(channels<2||channels>8||hz<8000||hz>192000||Marshal.ReadInt16(fmt,14)!=32||
      !(tag==3||(tag==65534&&Marshal.ReadInt16(fmt,16)>=22&&Marshal.ReadInt32(fmt,24)==3)))throw new InvalidOperationException();
   audio.Initialize(0,0,6500000,0,fmt,IntPtr.Zero);
   g=typeof(IRenderAudio).GUID;audio.GetService(ref g,out obj);render=(IRenderAudio)obj;
   uint count;audio.GetBufferSize(out count);int frames=Math.Min((int)count,hz/2);
   float[] signal=new float[frames*channels];
   for(int n=0;n<frames;n++)signal[n*channels+1]=(float)(amplitude*Math.Sin(2*Math.PI*880*n/hz)*Math.Min(1.0,Math.Min(n,frames-1-n)/(0.045*hz)));
   IntPtr ptr;render.GetBuffer((uint)frames,out ptr);Marshal.Copy(signal,0,ptr,signal.Length);
   render.ReleaseBuffer((uint)frames,0);audio.Start();System.Threading.Thread.Sleep(560);audio.Stop();
  }finally{if(fmt!=IntPtr.Zero)Marshal.FreeCoTaskMem(fmt);Free(render);Free(audio);}
 }
}
static partial class Controllers {
 public static string[] AudioIds(Target target){
  string[] ids=new string[2];
  if(target==null||!target.Stable||!target.detail.Contains("USB"))return ids;
  IntPtr set=SetupDiGetClassDevs(IntPtr.Zero,@"SWD",IntPtr.Zero,6);
  if(set==new IntPtr(-1))return ids;
  try{
   Node node=new Node();node.size=Marshal.SizeOf(typeof(Node));
   for(int i=0;SetupDiEnumDeviceInfo(set,i,ref node);i++){
    string path=Id(node.dev);
    if(!path.StartsWith(@"SWD\MMDEVAPI\")||Property(set,node,36)!=target.key)continue;
    string id=path.Substring(13).ToLowerInvariant();
    int index=id.StartsWith("{0.0.0.")?0:id.StartsWith("{0.0.1.")?1:-1;
    if(index>=0)ids[index]=ids[index]==null?id:"";
   }
  }finally{SetupDiDestroyDeviceInfoList(set);}
  return ids;
 }
}
partial class Prism {
 static int InspectAudio(){
  var lines=new List<string>();bool passed=true;
  foreach(Target d in Controllers.Scan())if(d.sony){
   string[] ids=Controllers.AudioIds(d);
   using(Pad p=Pad.Find(true,d.id)){
    if(p==null){passed=false;lines.Add((Lang.T(256)));continue;}
    p.Listen();for(int i=0;i<40&&p.jack<0;i++)System.Threading.Thread.Sleep(15);
    passed&=p.jack>=0;
    lines.Add((Lang.T(257)+" ")+p.jack);
    for(int j=0;j<2;j++)using(Endpoint e=new Endpoint(ids[j],j)){passed&=e.Ready;lines.Add((j==0?(Lang.T(258)+" "):(Lang.T(259)+" "))+(ids[j]==null?(Lang.T(260)):e.info+(j==0&&e.Ready?" "+e.Right()+" "+e.FormatInfo():"")));}
   }
  }
  File.WriteAllLines(Path.Combine(Application.StartupPath,"audio-check.txt"),lines);return lines.Count==0?3:passed?0:1;
 }
}

partial class Prism {
 TabPage sound=new TabPage("Audio");
 Timer soundClock=new Timer{Interval=350};
 Pad audioPad;string audioId;
 Endpoint[] ends=new Endpoint[2];
 TrackBar[] sliders=new TrackBar[2];
 Label[] summaries=new Label[2];
 Button[] toggles=new Button[2];
 Label jackLabel,notice,deviceTitle;
 Button route,testSound;
 readonly int[] levels={61,73,85,90,95,100};
 ComboBox gainBox=new ComboBox(),toneBox=new ComboBox();
 bool routed;
 int audioTicks;
 Label AudioText(string text,int y,int size,int height){
  Label l=Caption(text,22,y,451,size);l.Height=height;sound.Controls.Add(l);return l;
 }
 Button AudioButton(string title,int x,int y,int width,EventHandler action){
  Button b=ActionButton(title,x,y,width,blue,action);sound.Controls.Add(b);return b;
 }
 void BuildAudio(){
  sound.BackColor=BackColor;tabs.TabPages.Add(sound);
  deviceTitle=AudioText((Lang.T(263)),9,15,33);
  jackLabel=AudioText("",45,10,32);
  for(int i=0;i<2;i++){
   int j=i,y=79+i*86;
   summaries[j]=AudioText("",y,11,31);
   var bar=new TrackBar{Maximum=100,TickFrequency=10,LargeChange=5,AccessibleName=j==0?(Lang.T(264)):(Lang.T(265))};
   bar.SetBounds(17,y+36,323,48);sliders[j]=bar;sound.Controls.Add(bar);
   bar.Scroll+=delegate{ChangeAudio(j,false);};
   toggles[j]=AudioButton((Lang.T(266)),348,y+33,119,delegate{ChangeAudio(j,true);});
  }
  AudioText((Lang.T(267)),257,10,26).Width=220;
  var testTitle=AudioText((Lang.T(268)),257,10,26);testTitle.Left=253;testTitle.Width=215;
  gainBox.SetBounds(23,284,220,30);toneBox.SetBounds(253,284,214,30);
  gainBox.DropDownStyle=toneBox.DropDownStyle=ComboBoxStyle.DropDownList;
  gainBox.Items.AddRange(new string[]{(Lang.T(269)),"73",(Lang.T(270)),(Lang.T(271)),(Lang.T(272)),(Lang.T(273))});
  toneBox.Items.AddRange(new string[]{(Lang.T(274)),(Lang.T(275)),(Lang.T(276))});
  gainBox.SelectedIndex=3;toneBox.SelectedIndex=1;
  sound.Controls.Add(gainBox);sound.Controls.Add(toneBox);
  gainBox.SelectedIndexChanged+=delegate{
   if(!routed||!ValidAudio()||gainBox.SelectedIndex<0)return;
   if(audioPad.jack!=0){ResetRoute();return;}
   if(audioPad.RouteSpeaker(true,levels[gainBox.SelectedIndex]))notice.Text=(Lang.T(277));
   else{ResetRoute();notice.Text=(Lang.T(278));}
  };
  route=AudioButton((Lang.T(279)),23,328,220,delegate{
   if(!ValidAudio())return;
   if(routed){ResetRoute();return;}
   if(audioPad.jack!=0){notice.Text=(Lang.T(280));return;}
   routed=audioPad.RouteSpeaker(true,levels[gainBox.SelectedIndex]);
   notice.Text=routed?(Lang.T(281)):(Lang.T(282));
   UpdateAudio();
  });
  testSound=AudioButton((Lang.T(283)),253,328,214,delegate{
   if(!ValidAudio()||!routed||audioPad.jack!=0||ends[0]==null||!ends[0].Ready)return;
   try{
    ends[0].Read();
    if(ends[0].muted||ends[0].level==0){notice.Text=(Lang.T(284));return;}
    ends[0].Tone(toneBox.SelectedIndex);notice.Text=toneBox.Text+(" "+Lang.T(285)+" ")+levels[gainBox.SelectedIndex]+".";
   }catch{notice.Text=(Lang.T(286));}
  });
  notice=AudioText("",376,10,45);notice.ForeColor=Color.Aquamarine;
  AudioText((Lang.T(287)),427,10,68);
  AudioText((Lang.T(288)),498,10,72);
  soundClock.Tick+=delegate{UpdateAudio();};
  tabs.SelectedIndexChanged+=delegate{if(tabs.SelectedTab==sound){audioTicks=0;UpdateAudio();soundClock.Start();}};
 }
 bool ValidAudio(){return selected!=null&&selected.Stable&&selected.id==audioId&&audioPad!=null&&!audioPad.lost;}
 void ResetRoute(){
  if(!routed)return;
  if(audioPad!=null&&audioPad.RouteSpeaker(false)){routed=false;notice.Text=(Lang.T(289));}
  else notice.Text=(Lang.T(290));
 }
 void CloseSound(){
  ResetRoute();routed=false;
  if(audioPad!=null)audioPad.Dispose();audioPad=null;audioId=null;
  for(int i=0;i<2;i++){if(ends[i]!=null)ends[i].Dispose();ends[i]=null;}
  audioTicks=0;
 }
 void ChangeAudio(int index,bool mute){
  Endpoint e=ends[index];
  if(!ValidAudio()||e==null||!e.Ready)return;
  try{if(mute)e.Toggle();else e.Set(sliders[index].Value);notice.Text=index==0?(Lang.T(291)):(Lang.T(292));}
  catch{notice.Text=(Lang.T(293));}
  UpdateAudio();
 }
 void UpdateAudio(){
  if(audioPad!=null&&!ValidAudio())CloseSound();
  if(routed&&audioPad.jack>0)ResetRoute();
  if(tabs.SelectedTab!=sound){if(!routed){CloseSound();soundClock.Stop();}return;}
  if(audioTicks++%9==0){
   if(audioPad==null&&selected!=null&&selected.Stable&&selected.detail.Contains("USB")){
    audioPad=Pad.Find(true,selected.id);
    if(audioPad!=null){audioId=selected.id;audioPad.Listen();notice.Text=(Lang.T(294));}
   }
   if(ValidAudio()){
    string[] ids=Controllers.AudioIds(selected);
    for(int i=0;i<2;i++){if(ends[i]!=null)ends[i].Dispose();ends[i]=new Endpoint(ids[i],i);}
   }
  }
  bool ready=ValidAudio();
  int jack=ready?audioPad.jack:-1;
  deviceTitle.Text=ready?(Lang.T(295)+"   ")+selected.ToString():(Lang.T(263));
  jackLabel.Text=!ready?(Lang.T(296)):jack<0?(Lang.T(297)):jack>0?(Lang.T(298)):routed?(Lang.T(299)):(Lang.T(300));
  if(!ready)notice.Text=(Lang.T(301));
  for(int i=0;i<2;i++){
   Endpoint e=ends[i];bool ok=ready&&e!=null&&e.Ready;
   if(ok)try{e.Read();if(!sliders[i].Capture)sliders[i].Value=e.level;}catch{ok=false;}
   sliders[i].Enabled=toggles[i].Enabled=ok;
   if(!ok)sliders[i].Value=0;
   toggles[i].Text=ok&&e.muted?(Lang.T(302)):(Lang.T(266));
   summaries[i].Text=(i==0?(Lang.T(303)):(Lang.T(304)))+"    "+(ok?e.info:ready&&e!=null&&!e.Ready?e.info:(Lang.T(242)));
  }
  route.Text=routed?(Lang.T(305)):(Lang.T(279));
  gainBox.Enabled=toneBox.Enabled=ready&&jack==0&&sliders[0].Enabled;
  route.Enabled=ready&&(routed||(jack==0&&sliders[0].Enabled));
  testSound.Enabled=ready&&jack==0&&routed&&sliders[0].Enabled;
 }
}


