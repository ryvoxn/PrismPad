using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
partial class Prism {
 Panel streamPage=new Panel();
 volatile InputWindow overlay;
 class GameChoice {
  public bool background;public IntPtr window;public int pid;public string label;
  public override string ToString(){return label;}
 }
 void BuildStream(){
  var p=streamPage;
  Action<string,int,int,int> note=(s,y,h,size)=>p.Controls.Add(new Label{Text=s,Bounds=new Rectangle(22,y,460,h),ForeColor=Color.White,Font=new Font("Segoe UI",size)});
  note((Lang.T(402)),15,44,19);
  note((Lang.T(403)),64,64,10);
  var mode=new ComboBox();List(mode,22,135,450,(Lang.T(404)),(Lang.T(405)),(Lang.T(406)));p.Controls.Add(mode);
  note((Lang.T(407)),187,30,11);
  var games=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(22,222,306,32)};
  p.Controls.Add(games);
  string pref=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PrismPad","overlay-all-apps.txt");
  bool allowed=false;
  try{allowed=System.IO.File.ReadAllText(pref)=="explicit-opt-in-v1";}catch(System.IO.IOException){}catch(UnauthorizedAccessException){}
  Action refreshGames=()=>{
   var before=games.SelectedItem as GameChoice;
   games.Items.Clear();games.Items.Add(new GameChoice{label=(Lang.T(410))});games.Items.Add(new GameChoice{background=true,label=(Lang.Consent(411))});
   int own=Process.GetCurrentProcess().Id;foreach(Process proc in Process.GetProcesses())using(proc){
    try{IntPtr h=proc.MainWindowHandle;if(h!=IntPtr.Zero&&proc.Id!=own)games.Items.Add(new GameChoice{window=h,pid=proc.Id,label=proc.ProcessName+"  ("+proc.Id+")"});}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
   }
   int next=allowed&&(before==null||before.background)?1:0;
   if(before!=null&&before.window!=IntPtr.Zero)for(int k=2;k<games.Items.Count;k++){var row=(GameChoice)games.Items[k];if(row.pid==before.pid&&row.window==before.window)next=k;}
   games.SelectedIndex=next;
  };
  p.Controls.Add(ActionButton((Lang.T(57)),340,216,132,blue,delegate{refreshGames();}));
  p.VisibleChanged+=delegate{if(p.Visible&&games.Items.Count==0)refreshGames();};
  var green=new CheckBox{Text=(Lang.T(412)),Bounds=new Rectangle(22,264,448,32),ForeColor=Color.White};p.Controls.Add(green);
  note((Lang.Consent(413)),309,105,10);
  var status=new Label{Bounds=new Rectangle(22,485,453,74),ForeColor=Color.LightSteelBlue,Text=(Lang.T(414))};p.Controls.Add(status);

  Action<GameChoice> describe=c=>status.Text=c.background?(Lang.Consent(415)):c.window==IntPtr.Zero?(Lang.T(416)):(Lang.T(417));
  games.SelectedIndexChanged+=delegate{
   var target=games.SelectedItem as GameChoice;
   if(target==null)return;
   if(target.background&&!allowed){
    using(var dlg=new Form{Text=(Lang.Consent(418)),ClientSize=new Size(510,175),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,Font=new Font("Segoe UI",10)}){
     dlg.Controls.Add(new Label{Bounds=new Rectangle(16,12,480,110),Text=(Lang.Consent(419))});
     var cancel=new Button{Text=(Lang.Consent(420)),Bounds=new Rectangle(379,130,112,34),DialogResult=DialogResult.Cancel};
     dlg.Controls.Add(cancel);dlg.CancelButton=cancel;dlg.AcceptButton=cancel;
     dlg.Controls.Add(new Button{Text=(Lang.Consent(421)),Bounds=new Rectangle(16,130,185,34),DialogResult=DialogResult.Yes});
     dlg.Controls.Add(new Button{Text=(Lang.Consent(422)),Bounds=new Rectangle(209,130,162,34),DialogResult=DialogResult.No});
     var result=dlg.ShowDialog(this);
     if(result!=DialogResult.Yes&&result!=DialogResult.No){games.SelectedIndex=0;return;}
     if(result==DialogResult.Yes)try{
      System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(pref));
      System.IO.File.WriteAllText(pref,"explicit-opt-in-v1");
     }catch(Exception){MessageBox.Show(this,(Lang.Consent(423)));}
     allowed=true;
    }
   }else if(!target.background&&allowed){
    allowed=false;
    try{System.IO.File.Delete(pref);}catch(Exception){MessageBox.Show(this,(Lang.Consent(424)));}
   }   var win=overlay;if(win!=null&&target!=null){win.game=target;describe(target);}
  };
  
  mode.SelectedIndexChanged+=delegate{
   var current=overlay;
   if(current==null||mode.SelectedIndex<0)return;
   current.requestedMode=mode.SelectedIndex;
   if(mode.SelectedIndex==2)status.Text=Lang.T(428);
   else describe((GameChoice)games.SelectedItem);
  };
  Button open=null;
  open=ActionButton((Lang.T(425)),22,422,216,blue,delegate{
   open.Enabled=false;
   if(overlay!=null){CloseInputs();status.Text=(Lang.T(426));return;}
   var choice=games.SelectedItem as GameChoice;
   if(choice==null){open.Enabled=true;return;}
   int layout=mode.SelectedIndex;bool chroma=green.Checked;
   var icon=Icon;
   var thread=new System.Threading.Thread(new System.Threading.ThreadStart(delegate{
    using(var window=new InputWindow(this,choice,layout,chroma)){
     window.Icon=icon;
     window.Shown+=delegate{overlay=window;BeginInvoke(new Action(delegate{if(overlay==window&&games.SelectedItem!=null){window.game=(GameChoice)games.SelectedItem;window.requestedMode=mode.SelectedIndex;}}));};
     Application.Run(window);
     overlay=null;
     if(!IsDisposed&&IsHandleCreated)try{BeginInvoke(new Action(delegate{if(overlay==null){open.Enabled=true;status.Text=(Lang.T(427));}}));}catch(InvalidOperationException){}
    }
   }));
   thread.IsBackground=true;thread.SetApartmentState(System.Threading.ApartmentState.STA);thread.Start();
   if(layout==2)status.Text=(Lang.T(428));else describe(choice);
  });p.Controls.Add(open);
  p.Controls.Add(ActionButton((Lang.T(429)),250,422,222,Color.FromArgb(50,56,76),delegate{CloseInputs();}));
  FormClosing+=delegate{CloseInputs();};
 }
 internal sealed class PauseSwitch {
  bool held;
  public bool Paused {get;private set;}
  public bool Update(bool down){
   if(down&&!held)Paused=!Paused;
   held=down;
   return Paused;
  }
 }
 sealed class AutoLayout {
  public bool Controller;
  int buttons,hat=8;
  int[] baseline={0,128,128,128,128,0,0};
  public bool Update(byte[] d,bool key,bool mouse){
   bool press=false,motion=false;
   if(d==null){Controller=false;buttons=0;hat=8;for(int i=1;i<=6;i++)baseline[i]=i<5?128:0;}
   else{
    int bits=(d[8]&240)|(d[9]<<8)|((d[10]&7)<<16),direction=d[8]&15;
    press=(bits&~buttons)!=0||(direction<8&&direction!=hat);
    buttons=bits;hat=direction;
    for(int i=1;i<=6;i++){
     int center=i<5?128:0,amount=d[i]-center;
     if(Math.Abs(amount)<(i<5?23:14)){baseline[i]=center;continue;}
     if(Math.Abs(d[i]-baseline[i])>=12){
      if(Math.Abs(amount)>Math.Abs(baseline[i]-center)||amount*(baseline[i]-center)<0)motion=true;
      baseline[i]=d[i];
     }
    }
   }
   if(key)Controller=false;else if(press)Controller=true;else if(mouse)Controller=false;else if(motion)Controller=true;
   return Controller;
  }
 }
 volatile int streamSlot;
 void CloseInputs(){
  var current=overlay;
  if(current!=null&&current.IsHandleCreated&&!current.IsDisposed)try{current.BeginInvoke(new Action(current.Close));}catch(InvalidOperationException){}
 }
 sealed partial class InputWindow:Form {
  [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
  [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
  [StructLayout(LayoutKind.Sequential)]struct RawDevice{public ushort page,usage;public uint flags;public IntPtr target;}
  [DllImport("user32.dll")]static extern bool RegisterRawInputDevices(RawDevice[] devices,uint count,uint size);
  [DllImport("user32.dll")]static extern uint GetRawInputData(IntPtr handle,uint command,[Out] byte[] buffer,ref uint size,uint header);
  readonly Prism app;public volatile GameChoice game;int mode;public volatile int requestedMode;readonly bool keyed;
  readonly Timer pulse=new Timer{Interval=10};
  readonly int[] codes={27,112,113,114,115,116,117,118,192,49,50,51,52,53,54,55,9,81,87,69,82,84,89,85,20,65,83,68,70,71,72,74,16,90,88,67,86,66,78,77,17,91,18,32,1,2,4,5,6};
  readonly string[] labels={"Esc","F1","F2","F3","F4","F5","F6","F7","`","1","2","3","4","5","6","7","Tab","Q","W","E","R","T","Y","U","Caps","A","S","D","F","G","H","J","Shift","Z","X","C","V","B","N","M","Ctrl","Win","Alt","Space"};  int[] litUntil=new int[49];bool[] held=new bool[49];byte[] buf=new byte[80];bool focus,paused,registered,xbox;
  readonly PauseSwitch pause=new PauseSwitch();
  GameChoice source;
  AutoLayout auto=new AutoLayout();int dx,dy;bool scroll,showPad;long previous=-1;bool lastFocus,lastPause,lastPad;
  float mx,my;int wheel;byte[] pad;
  // Give the overlay its own WinForms class for OBS window matching.
  protected override CreateParams CreateParams {
   get {var cp=base.CreateParams;cp.ClassStyle|=3;return cp;}
  }
  public InputWindow(Prism parent,GameChoice target,int layout,bool green){
   app=parent;game=target;requestedMode=mode=layout;keyed=green;Text="PrismPad Inputs";
   DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.Lime;if(!green)TransparencyKey=Color.Lime;
   ClientSize=new Size(456,215);foreach(var display in Screen.AllScreens)if(!display.Primary){StartPosition=FormStartPosition.Manual;Location=new Point(display.WorkingArea.Left+40,display.WorkingArea.Top+40);break;}MinimumSize=new Size(330,140);
   Shown+=delegate{pulse.Tick+=TickInputs;pulse.Start();};
   FormClosed+=delegate{pulse.Dispose();if(registered)MouseDevice(false);};
  }
  bool MouseDevice(bool on){
   return RegisterRawInputDevices(new[]{new RawDevice{page=1,usage=2,flags=on?256u:1u,target=on?Handle:IntPtr.Zero}},1,(uint)Marshal.SizeOf(typeof(RawDevice)));
  }
  bool InGame(GameChoice game){int pid;if(game.background)return GetForegroundWindow()!=IntPtr.Zero;if(game.window==IntPtr.Zero)return GetForegroundWindow()==Handle;return GetForegroundWindow()==game.window&&GetWindowThreadProcessId(game.window,out pid)!=0&&pid==game.pid;}
  static bool Down(int key){return GetAsyncKeyState(key)<0;}
  protected override void WndProc(ref Message m){
   if(m.Msg==255&&registered&&!paused&&focus&&source==game&&requestedMode==mode&&InGame(source)){
    uint size=(uint)buf.Length,h=(uint)(8+2*IntPtr.Size);
    uint n=GetRawInputData(m.LParam,0x10000003,buf,ref size,h);int i=(int)h;
    if(n==h+24&&BitConverter.ToInt32(buf,0)==0){
     if((buf[i]&1)==0){int x=BitConverter.ToInt32(buf,i+12),y=BitConverter.ToInt32(buf,i+16);mx+=x;my+=y;dx+=x;dy+=y;}
     if((BitConverter.ToUInt16(buf,i+4)&1024)!=0){scroll=true;wheel=BitConverter.ToInt16(buf,i+6)>0?9:-9;}
    }
   }
   base.WndProc(ref m);
  }
  void TickInputs(object sender,EventArgs e){
   // Only the emergency toggle is polled outside the selected keyboard source.
   Sample(Down((int)Keys.F10));
  }
  void Sample(bool f10){
   int wanted=requestedMode;
   bool stop=pause.Update(f10);
   var target=game;
   bool capture=!stop&&wanted!=2&&InGame(target)&&target==game;
   if(mode!=wanted||source!=target||paused!=stop||focus!=capture){
    mode=wanted;source=target;paused=stop;focus=capture;
    Array.Clear(held,0,held.Length);Array.Clear(litUntil,0,litUntil.Length);
    Array.Clear(buf,0,buf.Length);mx=my=dx=dy=wheel=0;scroll=false;
    auto=new AutoLayout();previous=-1;pad=null;Invalidate();
    if(focus&&!registered)registered=MouseDevice(true);
    else if(!focus&&registered&&MouseDevice(false))registered=false;
   }
   bool key=false;
   if(focus&&source==game&&InGame(source)){
    int tick=Environment.TickCount;
    for(int i=0;i<codes.Length;i++){
     bool now=Down(codes[i]);
     if(now)litUntil[i]=unchecked(tick+75);
     held[i]=now||(held[i]&&unchecked(litUntil[i]-tick)>0);
     key|=held[i];
    }
    var m=BoundDot(mx*.71f,my*.71f,36);mx=m.X;my=m.Y;
    if(mx*mx+my*my<2.25f)mx=my=0;
    wheel-=Math.Sign(wheel);
   }
   else{Array.Clear(held,0,held.Length);mx=my=0;wheel=0;}
   int slot=app.streamSlot;xbox=slot>0;var reader=app.readerPad;
   pad=paused||mode==1?null:xbox?app.ReadSlot((uint)(slot-1)):reader==null||reader.lost?null:reader.buttons;
   if(mode==0&&!paused)showPad=auto.Update(pad,key||focus&&scroll,focus&&(Math.Abs(dx)+Math.Abs(dy)>=3));
   else if(mode!=0)showPad=mode==2;
   dx=dy=0;scroll=false;
   long state=(showPad?1:0)+(focus?2:0)+(paused?4:0)+(xbox?8:0)+(registered?16:0);
   if(showPad){if(pad!=null)for(int i=1;i<11;i++)if(i!=7)state=unchecked(state*257+pad[i]+1);}
   else{foreach(bool down in held)state=state*2+(down?1:0);state=((state*100+(int)mx)*100+(int)my)*3+Math.Sign(wheel);}
   if(state!=previous||lastFocus!=focus||lastPause!=paused||lastPad!=showPad){lastFocus=focus;lastPause=paused;lastPad=showPad;previous=state;Invalidate();}
  }
  readonly Font caption=new Font("Segoe UI",18,FontStyle.Bold,GraphicsUnit.Pixel),compact=new Font("Segoe UI",13,FontStyle.Bold,GraphicsUnit.Pixel),small=new Font("Segoe UI",11,FontStyle.Bold,GraphicsUnit.Pixel);
  Font LabelSize(string t,int w){return t.Length==1||w>=60?caption:t.Length==3&&w<35?small:compact;}
  readonly StringFormat format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
  protected override void Dispose(bool disposing){if(disposing){caption.Dispose();compact.Dispose();small.Dispose();format.Dispose();}base.Dispose(disposing);}
  Color ink=Color.FromArgb(38,46,68),cyan=Color.FromArgb(67,217,252),purple=Color.FromArgb(157,135,255);
  Graphics g;
  void Tile(int x,int y,int w,int h,string text,bool active,bool round=false){
   
   var box=new Rectangle(x,y,w,h);
   if(!active){using(var edge=new Pen(Color.White,2)){if(round)g.DrawEllipse(edge,box);else g.DrawRectangle(edge,box);}g.DrawString(text,LabelSize(text,w),Brushes.White,box,format);return;}
   using(var brush=new SolidBrush(cyan)){
    if(round)g.FillEllipse(brush,box);else g.FillRectangle(brush,box);
   }

   g.DrawString(text,LabelSize(text,w),active?Brushes.Black:Brushes.White,box,format);
  }
  static PointF BoundDot(float x,float y,float limit){
   double length=Math.Sqrt((double)x*x+(double)y*y);
   float k=length>limit?(float)(limit/length):1f;
   return new PointF(x*k,y*k);
  }
  void Keyboard(){

   int i=0;
   for(int row=0;row<6;row++){
    int x=6,y=9+row*33;
    for(int col=0;col<(row==5?4:8);col++,i++){
     int w=row==5?(col==3?151:40):col==0?30+row*5:30;
     Tile(x,y,w,27,labels[i],held[i]);x+=w+5;
    }
   }
   var old=g.Save();
   g.TranslateTransform(386,8);
   using(var edge=new Pen(Color.White,2){LineJoin=LineJoin.Round})
   using(var lit=new SolidBrush(cyan)){
    for(int side=0;side<2;side++){
     var half=g.Save();
     if(side==1)g.ScaleTransform(-1,1);
     using(var click=new GraphicsPath()){
      click.AddBezier(-3,3,-23,0,-48,2,-50,16);
      click.AddBezier(-50,16,-52,41,-46,66,-46,88);
      click.AddBezier(-46,88,-30,89,-15,82,-4,76);
      click.AddLine(-4,76,-3,66);
      click.AddBezier(-3,66,-16,65,-15,23,-3,22);
      click.CloseFigure();
      if(held[44+side])g.FillPath(lit,click);
      g.DrawPath(edge,click);
     }
     g.DrawBezier(edge,-46,88,-46,117,-61,159,-43,181);
     g.DrawBezier(edge,-43,181,-34,193,-16,197,0,197);
     g.Restore(half);
     g.DrawString(side==0?"L":"R",caption,held[44+side]?Brushes.Black:Brushes.White,new PointF(side==0?-30:30,45),format);
    }
    for(int j=0;j<3;j++){
     int x=j==0?-8:-65,y=j==0?26:j==1?56:84,h=j==0?36:24;
     bool down=j==0?held[46]||wheel!=0:held[49-j];
     using(var pill=new GraphicsPath()){
      pill.AddArc(x,y,16,16,180,180);pill.AddArc(x,y+h-16,16,16,0,180);pill.CloseFigure();
      if(down)g.FillPath(lit,pill);g.DrawPath(edge,pill);
     }
     string label=j==0?"M":j==1?"5":"4";
     g.DrawString(label,j==0?small:compact,down?Brushes.Black:Brushes.White,new PointF(x+8,y+h/2),format);
    }
    if(wheel!=0){
     int d=wheel>0?-1:1,y=wheel>0?17:71;
     g.FillPolygon(lit,new Point[]{new Point(0,y+6*d),new Point(-6,y-d),new Point(-2,y-d),new Point(-2,y-6*d),new Point(2,y-6*d),new Point(2,y-d),new Point(6,y-d)});
    }
    var dot=BoundDot(mx,my,32);
    g.DrawEllipse(edge,-40,94,80,88);
    using(var pen=new Pen(cyan,3))g.DrawLine(pen,0,138,dot.X,138+dot.Y);
    g.FillEllipse(lit,dot.X-6,132+dot.Y,12,12);
   }
   g.Restore(old);
  }  void Controller(){
   byte[] d=pad??new byte[]{0,128,128,128,128,0,0,0,8,0,0};

   for(int j=0;j<2;j++){
    int x=10+j*218,v=d[5+j];
    Tile(x,48,60,33,(j==0?"L":"R")+(xbox?"B":"1"),(d[9]&(1<<j))!=0);
    Tile(x+65,48,137,33,(j==0?"L":"R")+(xbox?"T":"2")+"   "+(v*100/255)+"%",v>=14);
    if(v>=14)using(var br=new SolidBrush(purple))g.FillRectangle(br,x+65,77,v*137/255,4);
    int sx=172+96*j;

    int ax=d[1+j*2]-128,ay=d[2+j*2]-128;
    var stick=Math.Abs(ax)<23&&Math.Abs(ay)<23?PointF.Empty:BoundDot(ax*.22f,ay*.22f,27);
    Tile(sx-39,106,78,78,"",(d[9]&(64<<j))!=0,true);
    using(var br=new SolidBrush(purple))g.FillEllipse(br,sx-10+stick.X,135+stick.Y,20,20);
   }
   int hat=d[8]&15;
   for(int i=0;i<4;i++){
    int x=(int)Math.Round(Math.Sin(i*Math.PI/2)*40),y=129-(int)Math.Round(Math.Cos(i*Math.PI/2)*39);
    Tile(50+x,y,35,35,new[]{"▲","▶","▼","◀"}[i],hat<8&&(hat-i*2+9)%8<=2);
    Tile(355+x,y,35,35,(xbox?new[]{"Y","B","A","X"}:new[]{"△","○","×","□"})[i],(d[8]&(128>>i))!=0,true);
   }
  }
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   int width=456;float k=Math.Min(ClientSize.Width/(float)width,ClientSize.Height/215f);
   g.TranslateTransform((ClientSize.Width-width*k)/2,(ClientSize.Height-215*k)/2);g.ScaleTransform(k,k);
   if(paused)return;
   if(showPad){g.ScaleTransform(1.04f,1);Controller();}else Keyboard();
  }
 }
}




