using System;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
[assembly: AssemblyVersion(Prism.CurrentVersion)]
[assembly: AssemblyFileVersion(Prism.CurrentVersion+".0")]
[assembly: AssemblyProduct("PrismPad")]
partial class Prism {
 internal const string CurrentVersion="1.6.8";
 // First group is the current release. The view owns the NEW markers.
 static readonly string[][] History={
  new[]{CurrentVersion+"    Stream readability","Larger letters and numbers for OBS. Compact labels keep longer key names inside their borders."},
  new[]{"1.6.7    Scroll direction","Scrolling up flashes an arrow above the wheel. Scrolling down flashes one below it."},
  new[]{"1.6.6    Mouse layout","Viper V3 Pro-style outline with upper click panels, a central wheel and two left thumb buttons."},
  new[]{"1.6.5    Movement indicators","Mouse and stick dots stay centered at rest and remain inside their outlines during diagonal movement."},
  new[]{"1.6.4    Second monitor","Change keyboard sources live. Choose a game or opt into All apps. Idle buttons show their labels before you press them."},
  new[]{"1.6.3    Live keyboard test","Focus PrismPad Inputs to test the keyboard through 7 and the mouse. Quick taps stay visible briefly. Choose a game for in-game use."},
  new[]{"1.6.2    Stream outlines","Idle buttons keep a white outline and transparent center. Pressed buttons fill with cyan."},
  new[]{"1.6.1    Auto-switch overlay",
   "One fixed-size OBS source follows gameplay input. The overlay runs independently of the 3D view and skips unchanged frames. Inactive controls disappear. Choose native transparency or OBS green screen."},
  new[]{"1.6.0    Stream overlay",
   "Open PrismPad Inputs for OBS. Show a controller, selected gameplay keys and mouse, or both. Keyboard and mouse require the chosen game window to have focus.",
   "Corrected the XInput A and B indicators."},
  new[]{"1.5.3    PlayStation color presets",
   "Customize includes 19 standard DualSense finishes. Colors and patterns are approximations. Prism models show a glossy exterior."},
  new[]{"1.5.2    Chroma Indigo",
   "The DualSense preview shifts between blue and purple as it turns. Reapply Chroma Indigo in Customize or choose Reset colors for white."},
  new[]{"1.5.1    Individual controls",
   "Bumpers and triggers move independently and have separate color choices. D-pad arrows and face symbols follow each button surface."},
  new[]{"1.5.0    Design studio",
   "Customize nine DualSense colors on the imported 3D model. Save four local designs. Accessories lists USB receivers separately."},
  new[]{"1.4.7    3D controller",
   "Drag the 3D shell to inspect moving sticks, bumpers and triggers from any side. Shapes and colors are illustrative."},
  new[]{"1.4.6    DualSense mute button",
   "Press the selected wired DualSense mute button to toggle its Windows microphone while the Lighting selection tester is running. Yellow follows Windows mute."},
  new[]{"1.4.5    Free rotation",
   "Drag to rotate and tilt. Double-click to reset. Side views show contoured grips and shoulders. The DualSense home button has a new PS emblem."},
  new[]{"1.4.4    Rear shell and shoulders",
   "DualSense now has textured rear grips and recessed shoulders. Rounded triggers pivot with travel and bumpers depress on press."},
  new[]{"1.4.3    Controller models",
   "DualSense and G7 Pro use distinct layouts. Choose an XInput slot manually for Xbox-style input. Shell colors are illustrative."},
  new[]{"1.4.2    USB microphone light",
   "The selected USB DualSense lamp and tester follow Windows microphone mute. Use Audio to mute or unmute. The tester no longer latches a preview."},
  new[]{"1.4.1    Microphone indicator",
   "Yellow stays on while the Windows controller mic is muted. A button-only preview toggles on each press and does not change audio."},
  new[]{"1.4.0    Live controller tester",
   "The DualSense view shows shaped directional buttons and a slim mute key that highlights on press.",
   "Press F11 for fullscreen. Sticks, buttons and triggers respond to USB DualSense input or a selected XInput slot.",
   "Switch to Triggers for a rotating rear view. The light strip shows the requested color or a preview."},
  new[]{"1.3.0    Connected Devices",
   "See each device, its connection and lighting support together in a single card.",
   "USB receivers are labeled separately from controllers."},
  new[]{"1.2.0    Speaker levels",
   "Adjust built-in speaker level separately from Windows volume. Start at 90 and increase gradually up to 100.",
   "Choose a soft, standard or clear test tone. The longer tone plays through the right channel routed to the speaker."},
  new[]{"1.1.0    DualSense USB audio",
   "Adjust output and microphone levels or mute each separately.",
   "Route audio to the built-in speaker and play a quiet test tone. Plugging in a headset releases the speaker route."},
  new[]{"1.0.0    About & release notes",
   "See the current version, device support and release history here.",
   "Opening About no longer starts a USB trigger connection."},
  new[]{"Earlier builds    /    Branding",
   "Added the PrismPad logo and controller icon. Simplified the window title to PrismPad."},
  new[]{"Earlier builds    /    Device profiles",
   "Added separate lighting tabs, Auto follow and optional restore for each saved controller.",
   "Fixed physical USB devices appearing as virtual controllers."},
  new[]{"Earlier builds    /    Controller tools",
   "Added the live controller list, USB trigger meters and a hair trigger simulator.",
   "Added independent L2 and R2 resistance with a reset button."},
  new[]{"First build    /    Light bar",
   "Added custom colors, Rainbow and Breathe. Fixed solid color rounding at reduced brightness."}
 };
 void AboutPage(Bitmap brand){
  TabPage page=new TabPage("About"){BackColor=BackColor,AutoScroll=true};
  tabs.TabPages.Add(page);
  int y=17;
  if(Screen.PrimaryScreen.WorkingArea.Width<920){
   page.Controls.Add(new PictureBox{Image=new Bitmap(brand),SizeMode=PictureBoxSizeMode.Zoom,Bounds=new Rectangle(100,y,260,155)});
   y+=162;
  }
  Color mint=Color.FromArgb(83,238,207),soft=Color.FromArgb(205,212,232);
  Action<string,int,Color,bool,int> line=(text,size,color,bold,gap)=>{
   var label=new Label{AutoSize=true,MaximumSize=new Size(437,0),Location=new Point(22,y),UseMnemonic=false,
    Text=text,ForeColor=color,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular)};
   page.Controls.Add(label);y+=label.GetPreferredSize(new Size(437,0)).Height+gap;
  };
  line("PrismPad     v"+CurrentVersion,18,Color.White,true,6);
  line("Customize your DualSense light bar, adjust USB audio and test controller triggers on Windows.",10,soft,false,16);
  line("Device support",12,Color.White,true,5);
  line("DualSense USB   /   Solid, Rainbow and Breathe lighting. Save four profiles per recognized controller.",10,soft,false,6);
  line("Triggers   /   USB only. Resistance changes feel. The hair trigger test only simulates input and never remaps games.",10,soft,false,6);
  line("Audio   /   USB only. Select the controller output in your app. Headsets share controller volume settings.",10,soft,false,6);
  line("Bluetooth   /   DualSense lighting is untested. Wireless presets may be separate.",10,soft,false,6);
  line("GameSir G7 Pro   /   Try an XInput slot for the display. No LED control. XInput slots do not select a settings target.",10,soft,false,17);
  line("Release history",13,Color.White,true,8);
  for(int i=0;i<History.Length;i++){
   line(History[i][0],11,Color.FromArgb(163,179,255),true,5);
   for(int j=1;j<History[i].Length;j++)
    line((i==0?"NEW - ":"•  ")+History[i][j],10,i==0?mint:soft,i==0,7);
   y+=9;
  }
  page.AutoScrollMinSize=new Size(0,y+10);
 }
}



















