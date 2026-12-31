using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
class Target {
 public string id,key,name,detail;
 public bool sony,receiver,xbox;
 public static bool XboxIdentity(string name,string svc,string chain){
  return System.Text.RegularExpressions.Regex.IsMatch(name??"", @"\b(?:X[ -]?BOX|XINPUT)",System.Text.RegularExpressions.RegexOptions.IgnoreCase)
   ||svc=="XUSB22"||svc=="XUSB21"||svc=="DC1-CONTROLLER"||svc=="XBOXGIP"
   ||chain.Contains("XBOXGIP")||chain.Contains("&IG_");
 }
 public bool Stable{get{Guid g;return sony&&Guid.TryParse(key,out g)&&g!=Guid.Empty;}}
 public override string ToString(){return name+"   "+(Stable?key.Trim('{','}').Substring(0,8):id.Substring(Math.Max(0,id.Length-8)));}
 public static Target Choose(List<Target> old,List<Target> next,Target current,bool pinned){
  Target keep=null,arrival=null,best=null;
  foreach(Target d in next){
   if(current!=null&&d.id==current.id)keep=d;
   if(best==null||Rank(d)>Rank(best))best=d;
   if(old.Count>0&&!old.Exists(x=>x.id==d.id)&&!d.receiver&&(arrival==null||Rank(d)>Rank(arrival)))arrival=d;
  }
  return pinned&&keep!=null?keep:arrival??keep??best;
 }
 static int Rank(Target d){return d.sony?3:d.receiver?1:2;}
}
class Style {
 public Color color=Color.FromArgb(32,170,255);
 public int effect,level=70,period=5,slot;
 public string Encode(){return string.Join(",",color.ToArgb(),effect,level,period,slot);}
 public static Style Read(string path){
  int[] a=Array.ConvertAll(File.ReadAllText(path).Split(','),int.Parse);
  if(a.Length!=5||a[1]<0||a[1]>2||a[2]<0||a[2]>100||a[3]<1||a[3]>20||a[4]<0||a[4]>3)throw new FormatException();
  return new Style{color=Color.FromArgb(a[0]),effect=a[1],level=a[2],period=a[3],slot=a[4]};
 }
}
partial class Prism {
 class Light {
  public Pad handle;public Style style=new Style();public double phase;
  public int count;public Color last;
  public void Close(){if(handle!=null)handle.Dispose();handle=null;}
 }
 Dictionary<string,Light> lights=new Dictionary<string,Light>();
 List<Target> known=new List<Target>();
 Target selected;
 TabControl picker=new TabControl(); Panel editor=new Panel();
 CheckBox restore=new CheckBox(),follow=new CheckBox();
 bool updating,pinned,testing;
 Button saveButton,loadButton;
 string ProfilePrefix(Target d){if(!d.Stable)throw new InvalidOperationException();return Path.Combine(Application.StartupPath,(testing?"Test-Light-":"Light-")+new Guid(d.key).ToString("N")+"-");}
 string FileFor(Target d,string suffix){return ProfilePrefix(d)+suffix+".txt";}
 void SelectionUI(){
  editor.SetBounds(0,0,482,510);
  foreach(Control c in new List<Control>(Controls.Cast<Control>()))if(c!=status){c.Top-=94;editor.Controls.Add(c);}
  picker.SetBounds(5,44,486,518);picker.Multiline=false;Controls.Add(picker);
  follow.Text=(Lang.T(120));follow.Checked=true;follow.SetBounds(355,7,133,30);Controls.Add(follow);
  follow.CheckedChanged+=delegate{pinned=!follow.Checked;};
  picker.SelectedIndexChanged+=delegate{if(!updating&&picker.SelectedTab!=null){follow.Checked=false;SelectLight(picker.SelectedTab.Tag as Target);}};
  restore.Text=(Lang.T(121));restore.SetBounds(30,416,440,36);editor.Controls.Add(restore);
  restore.CheckedChanged+=delegate{
   if(updating||selected==null||!selected.Stable)return;
   try{File.WriteAllText(FileFor(selected,"enabled"),restore.Checked?"1":"0");status.Text=restore.Checked?(Lang.T(123)):(Lang.T(124));}
   catch{status.Text=(Lang.T(125));updating=true;restore.Checked=!restore.Checked;updating=false;}
  };
 }
 void Merge(Target[] rows){
  if(testing&&!ranTests){ranTests=true;RunTests();}
  var next=new List<Target>(rows);next.RemoveAll(d=>d.receiver);
  if(known.Count==next.Count&&known.TrueForAll(d=>next.Exists(n=>n.id==d.id&&n.key==d.key&&n.sony==d.sony&&n.xbox==d.xbox))&&picker.TabCount>0)return;
  Target chosen=Target.Choose(known,next,selected,pinned);
  foreach(Target d in known)if(!next.Exists(x=>x.id==d.id&&x.key==d.key&&x.sony==d.sony)){
   lights[d.id].Close();lights.Remove(d.id);
   if(selected==d){CloseSound();Release();selected=null;follow.Checked=true;}
  }
  foreach(Target d in next)if(!lights.ContainsKey(d.id)){
   Light l=new Light();lights.Add(d.id,l);
   if(d.Stable)try{
    string file=FileFor(d,"saved");
    if(File.Exists(file)){
     l.style=Style.Read(file);
     if(EnabledFor(d)&&!testing)StartLight(d,l);
    }
   }catch{l.Close();}
  }
  known=next;
  updating=true;editor.Parent=null;
  while(picker.TabCount>0)picker.TabPages[0].Dispose();
  foreach(Target d in next){
   TabPage page=new TabPage(d.ToString()){Tag=d,BackColor=BackColor};picker.TabPages.Add(page);
   if(d==chosen)picker.SelectedTab=page;
  }
  if(next.Count==0)picker.TabPages.Add(new TabPage((Lang.T(127))){BackColor=BackColor});
  picker.SelectedTab.Controls.Add(editor);updating=false;
  if(selected==null||chosen==null||selected.id!=chosen.id)SelectLight(chosen);else selected=chosen;
 }
 bool EnabledFor(Target d){
  try{string f=FileFor(d,"enabled");return !File.Exists(f)||File.ReadAllText(f)=="1";}catch{return false;}
 }
 void SelectLight(Target d){
  if(selected!=null&&selected.sony&&lights.ContainsKey(selected.id))lights[selected.id].style=ReadEditor();
  CloseSound();Release();selected=d;if(d!=null)phase=lights[d.id].phase;if(picker.SelectedTab!=null)picker.SelectedTab.Controls.Add(editor);
  bool ok=d!=null&&d.sony;
  updating=true;
  editor.Enabled=ok;
  restore.Enabled=saveButton.Enabled=loadButton.Enabled=slot.Enabled=ok&&d.Stable;
  restore.Checked=restore.Enabled&&EnabledFor(d);
  ShowStyle(ok?lights[d.id].style:new Style());
  strip.Visible=hex.Visible=ok;
  status.Text=d==null?(Lang.T(128)):!ok?(Lang.T(129)):!d.Stable?(Lang.T(130)):lights[d.id].handle!=null?(Lang.T(131)):(Lang.T(132));
  updating=false;
 }
 Style ReadEditor(){return new Style{color=tint,effect=mode.SelectedIndex,level=brightness.Value,period=speed.Value,slot=slot.SelectedIndex};}
 void ShowStyle(Style s){tint=s.color;mode.SelectedIndex=s.effect;brightness.Value=s.level;speed.Value=s.period;slot.SelectedIndex=s.slot;}
 internal static string SlotPath(string prefix,int index,bool save){
  if(index<0||index>3)throw new ArgumentOutOfRangeException("index");
  string n=index.ToString(System.Globalization.CultureInfo.InvariantCulture);
  string canonical=prefix+"slot"+n+".txt";
  if(save||File.Exists(canonical))return canonical;
  // Read legacy localized files without ever constructing a path from a language pack.
  string spanish=prefix+"posición"+n+".txt";
  if(File.Exists(spanish))return spanish;
  string match=null;
  foreach(string file in Directory.EnumerateFiles(Path.GetDirectoryName(prefix),Path.GetFileName(prefix)+"*"+n+".txt")){
   if(!file.EndsWith(n+".txt",StringComparison.OrdinalIgnoreCase))continue;
   if(match!=null)throw new InvalidDataException("Ambiguous legacy preset");
   match=file;
  }
  return match??canonical;
 }
 void Profile(bool save){
  if(selected==null||!selected.Stable)return;
  try{
   string f=SlotPath(ProfilePrefix(selected),slot.SelectedIndex,save);
   if(save){
    string value=ReadEditor().Encode();
    File.WriteAllText(f,value);File.WriteAllText(FileFor(selected,"saved"),value);
    status.Text=restore.Checked?(Lang.T(134)):(Lang.T(135));
   }else{ShowStyle(Style.Read(f));status.Text=(Lang.T(136));}
  }catch{status.Text=save?(Lang.T(137)):(Lang.T(138));}
 }
 void Stop(){if(selected!=null)lights[selected.id].Close();}
 bool StartLight(Target d,Light l){
  l.Close();if(!d.sony||testing)return false;
  l.handle=Pad.Find(false,d.id);l.count=0;
  if(l.handle==null||!l.handle.Send(l.style.color,true)){l.Close();return false;}
  return true;
 }
 void Apply(){
  if(selected==null||!selected.sony)return;
  Light l=lights[selected.id];l.style=ReadEditor();
  status.Text=StartLight(selected,l)?(Lang.T(131)):(Lang.T(139));Frame();
 }
 void Output(){
  foreach(Target d in known){
   Light l=lights[d.id];
   if(d==selected)l.style=ReadEditor();
   if(l.handle==null)continue;
   Style s=l.style;
   l.phase=d==selected?phase:(l.phase+0.04/s.period)%1;
   Color c=s.effect==1?Wheel(l.phase):s.color;
   double scale=s.level;
   if(s.effect==2)scale*=0.55+0.45*Math.Cos(l.phase*2*Math.PI);
   Color value=Color.FromArgb((int)(c.R*scale/100),(int)(c.G*scale/100),(int)(c.B*scale/100));
   if((l.count++%25==0||value!=l.last)&&!l.handle.Send(value,false)){
    l.Close();if(d==selected)status.Text=(Lang.T(140));
   }
   l.last=value;
  }
 }

 string BindingCheck(out bool valid){
  valid=picker.TabCount==Math.Max(1,known.Count);
  string report="Lighting tabs "+picker.TabCount+"\r\n";
  foreach(Target d in known){
   report+=d.name+" / "+(d.sony?"RGB":"disabled");
   if(d.sony)using(Pad p=Pad.Find(false,d.id)){valid&=p!=null&&d.Stable;report+=" / exact handle "+(p!=null)+" / stable key "+d.Stable;}
   report+="\r\n";
  }
  return report;
 }
 bool ranTests,lightingPassed;
 void RunTests(){
  Target a=new Target{id="test-A",key="10000000-0000-0000-0000-000000000001",name="A",sony=true};
  Target b=new Target{id="test-B",key="20000000-0000-0000-0000-000000000002",name="B",sony=true};
  Target g=new Target{id="test-G",key="test-G",name="G"};
  Target r=new Target{id="test-R",key="test-R",name="receiver",receiver=true};
  Merge(new[]{g,r});bool pass=selected==g&&!editor.Enabled&&picker.TabCount==1;
  Merge(new[]{g,r,a});pass&=selected==a&&editor.Enabled&&picker.TabCount==2;
  tint=Color.Red;brightness.Value=33;mode.SelectedIndex=2;speed.Value=7;restore.Checked=true;Profile(true);
  Merge(new[]{g,r,a,b});pass&=selected==b&&picker.TabCount==3;
  tint=Color.Blue;brightness.Value=75;mode.SelectedIndex=1;Profile(true);
  picker.SelectedIndex=1;pass&=selected==a&&brightness.Value==33&&pinned;
  Merge(new[]{a,b});pass&=selected==a;
  Merge(new[]{b});pass&=selected==b&&brightness.Value==75;
  Merge(new Target[0]);pass&=selected==null&&!editor.Enabled;
  Merge(new[]{a,b});pass&=selected==a&&brightness.Value==33&&mode.SelectedIndex==2&&speed.Value==7&&tint.R==255;
  restore.Checked=false;pass&=!EnabledFor(a);
  picker.SelectedIndex=1;pass&=brightness.Value==75&&mode.SelectedIndex==1&&tint.B==255;
  Merge(new Target[0]);follow.Checked=true;
  lightingPassed=pass;
  File.WriteAllText(Path.Combine(Application.StartupPath,"lighting-test.txt"),"Simulated arrival, removal, receiver filtering, tabs, manual selection, separate profiles and restore opt-out: "+pass);
 }
}

