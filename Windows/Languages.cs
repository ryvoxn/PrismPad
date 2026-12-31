using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.Net;
using System.Diagnostics;

static class Lang {
 static readonly string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PrismPad","Languages");
 static readonly string pref=Path.Combine(root,"choice.txt");
 static readonly Dictionary<int,string> english=new Dictionary<int,string>(), spanish=new Dictionary<int,string>();
 static Dictionary<int,string> current=english;
 static string code="en";
 static Stream Resource(string n){return Assembly.GetExecutingAssembly().GetManifestResourceStream(n);}
 static bool Valid(string id){return System.Text.RegularExpressions.Regex.IsMatch(id,@"^[a-z]{2,3}(-[a-zA-Z0-9]{2,8})*$");}
 static string Pack(string id){if(!Valid(id))throw new InvalidDataException();return Path.Combine(root,id+".tsv");}
 static Lang(){
  using(var r=new StreamReader(Resource("Phrases.tsv"),Encoding.UTF8)){
   while(!r.EndOfStream){var row=r.ReadLine().Split('\t');if(row.Length!=3)continue;int i=int.Parse(row[0]);english[i]=row[1];spanish[i]=row[2];}
  }
  try{
   string id=File.ReadAllText(pref).Trim();
   if(id=="es")current=spanish;
   else if(id!="en")current=ReadPack(Pack(id),id,false);
   code=id;
  }catch{current=english;code="en";}
 }
 // Imported packs must not be able to disguise global capture consent.
 public static string Consent(int id){return (current==spanish?spanish:english)[id];}
 public static string T(int id){string t;return current.TryGetValue(id,out t)?t:english[id];}
 static Dictionary<int,string> ReadPack(string path,string id,bool strict){
  if(new FileInfo(path).Length>1500000)throw new InvalidDataException();
  var lines=File.ReadAllLines(path,Encoding.UTF8);
  if(lines.Length<2||lines[0]!="PrismPad-1\t"+id)throw new InvalidDataException();
  var result=new Dictionary<int,string>();int changed=0;
  for(int k=1;k<lines.Length;k++){
   if(lines[k].Length==0)continue;
   var row=lines[k].Split('\t');int i;
   if(row.Length!=2||!int.TryParse(row[0],out i)||!english.ContainsKey(i)||string.IsNullOrWhiteSpace(row[1])||row[1].Length>1400||row[1].IndexOf('\0')>=0)throw new InvalidDataException();
   if(row[1]!=english[i])changed++;
   result.Add(i,row[1]);
  }
  if(changed<10||(strict&&result.Count!=english.Count))throw new InvalidDataException();
  return result;
 }
 static string Fold(string s){
  var sb=new StringBuilder();
  foreach(char c in s.Normalize(NormalizationForm.FormD).ToLowerInvariant()){
   if(CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark&&!char.IsWhiteSpace(c)&&c!='-'&&c!='_')sb.Append(c);
  }
  return sb.ToString();
 }
 class Row{
  public string id,name,terms;
  public bool Ready{get{return id=="en"||id=="es"||File.Exists(Pack(id));}}
  public override string ToString(){return (id==code?"✓  ":"")+name+"   ·   "+id+"    —    "+T(Ready?444:445);}
 }
 static List<Row> catalog;
 static List<Row> Catalog(){
  if(catalog!=null)return catalog;
  var rows=new List<Row>();
  using(var r=new StreamReader(new GZipStream(Resource("Languages.gz"),CompressionMode.Decompress),Encoding.UTF8)){
   while(!r.EndOfStream){string line=r.ReadLine();var fields=line.Split('\t');if(fields.Length>=2&&Valid(fields[0]))rows.Add(new Row{id=fields[0],name=fields[1],terms="\t"+Fold(line.Replace("\t","|")).Replace('|','\t')+"\t"});}
  }
  string extra=Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),"LanguageData","additional.tsv");
  try{if(File.Exists(extra)&&new FileInfo(extra).Length<4000000)foreach(string line in File.ReadAllLines(extra,Encoding.UTF8)){
   var fields=line.Split('\t');if(fields.Length>=2&&Valid(fields[0]))rows.Add(new Row{id=fields[0],name=fields[1],terms="\t"+Fold(line.Replace("\t","|")).Replace('|','\t')+"\t"});
  }}catch(IOException){}catch(UnauthorizedAccessException){}
  rows.Sort((x,y)=>String.Compare(x.name,y.name,StringComparison.CurrentCultureIgnoreCase));
  catalog=rows;return rows;
 }
 public static void Install(Panel top,Form owner){
  var b=new Button{Text="🌐  "+T(439),AccessibleName="Language / "+T(439),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(42,49,67),ForeColor=Color.White,Font=new Font("Segoe UI",9),AutoEllipsis=true};
  b.FlatAppearance.BorderSize=0;b.SetBounds(161,65,190,26);
  top.Resize+=delegate{b.Width=Math.Min(190,Math.Max(105,top.Width-335));};
  b.Click+=delegate{Choose(owner);};top.Controls.Add(b);b.BringToFront();
 }
 static void Choose(Form owner){
  using(var f=new Form{Text="PrismPad  /  "+T(439),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ClientSize=new Size(560,534),Font=new Font("Segoe UI",10),BackColor=Color.FromArgb(21,25,39),ForeColor=Color.White}){
   var caption=new Label{Text=T(440),Bounds=new Rectangle(18,12,524,26)};
   var q=new TextBox{Bounds=new Rectangle(18,41,524,30)};
   var list=new ListBox{Bounds=new Rectangle(18,81,524,307),IntegralHeight=false,Font=new Font("Segoe UI",11),BackColor=Color.FromArgb(36,42,59),ForeColor=Color.White,HorizontalScrollbar=true};
   var hint=new Label{Text=T(448),Bounds=new Rectangle(18,396,524,68)};
   Func<int,int,int,Button> btn=(id,x,w)=>new Button{Text=T(id),Bounds=new Rectangle(x,475,w,42),BackColor=Color.FromArgb(48,70,109),FlatStyle=FlatStyle.Flat,AutoEllipsis=true};
   var online=btn(443,18,140);var import=btn(442,168,135);var apply=btn(441,313,229);
   f.Controls.AddRange(new Control[]{caption,q,list,hint,online,import,apply});
   list.SelectedIndexChanged+=delegate{var row=list.SelectedItem as Row;apply.Enabled=row!=null&&row.Ready&&row.id!=code;online.Enabled=import.Enabled=row!=null&&row.id!="en"&&row.id!="es";};
   Action<string> filter=select=>{
    string term=Fold(q.Text);int at=0;list.BeginUpdate();list.Items.Clear();
    var matches=new List<Row>();
    foreach(var row in Catalog())if(term==""||row.terms.Contains(term))matches.Add(row);
    Func<Row,int> rank=x=>term==""?(x.Ready?0:3):Fold(x.id)==term?0:x.terms.Contains("\t"+term+"\t")?1:Fold(x.name).StartsWith(term)?2:3;
    matches.Sort((a,b)=>{int n=rank(a)-rank(b);return n!=0?n:String.Compare(a.name,b.name,StringComparison.CurrentCultureIgnoreCase);});
    foreach(var row in matches){if(row.id==select)at=list.Items.Count;list.Items.Add(row);}
    list.SelectedIndex=list.Items.Count==0?-1:at;list.EndUpdate();
    if(list.Items.Count==0)apply.Enabled=online.Enabled=import.Enabled=false;
   };
   q.TextChanged+=delegate{filter("");};filter(code);
   online.Click+=delegate{
    var row=(Row)list.SelectedItem;
    if(MessageBox.Show(f,T(449),row.name,MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
    try{Page(row);}catch{MessageBox.Show(f,T(451));}
   };
   import.Click+=delegate{
    var row=(Row)list.SelectedItem;
    using(var open=new OpenFileDialog{Filter="PrismPad (*.tsv)|*.tsv",FileName="PrismPad-"+row.id+".tsv"}){
     if(open.ShowDialog(f)!=DialogResult.OK)return;
     try{var data=ReadPack(open.FileName,row.id,true);Directory.CreateDirectory(root);
      var lines=new List<string>{"PrismPad-1\t"+row.id};foreach(var item in data)lines.Add(item.Key+"\t"+item.Value);
      File.WriteAllLines(Pack(row.id),lines.ToArray(),Encoding.UTF8);filter(row.id);apply.Enabled=true;
     }catch{MessageBox.Show(f,T(450));}
    }
   };
   apply.Click+=delegate{
    var row=(Row)list.SelectedItem;
    if(MessageBox.Show(f,T(446),row.name,MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
    try{Directory.CreateDirectory(root);File.WriteAllText(pref,row.id);f.DialogResult=DialogResult.OK;}
    catch{MessageBox.Show(f,T(451));}
   };
   if(f.ShowDialog(owner)==DialogResult.OK)owner.BeginInvoke(new Action(()=>Application.Restart()));
  }
 }
 static void Page(Row row){
  var body=new StringBuilder();
  foreach(var pair in english)body.Append("<p data-i='"+pair.Key+"'>"+WebUtility.HtmlEncode(pair.Value)+"</p>");
  string page;
  using(var r=new StreamReader(Resource("Translate.html")))page=r.ReadToEnd();
  Directory.CreateDirectory(root);string file=Path.Combine(root,"Translate-"+row.id+".html");
  File.WriteAllText(file,page.Replace("@CODE@",row.id).Replace("@NAME@",WebUtility.HtmlEncode(row.name)).Replace("@CONTENT@",body.ToString()),Encoding.UTF8);
  Process.Start(new ProcessStartInfo(file){UseShellExecute=true});
 }
}