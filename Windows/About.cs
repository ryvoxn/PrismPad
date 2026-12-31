using System;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
[assembly: AssemblyVersion(Prism.CurrentVersion)]
[assembly: AssemblyFileVersion(Prism.CurrentVersion+".0")]
[assembly: AssemblyProduct("PrismPad")]
partial class Prism {
 internal const string CurrentVersion="1.7.16";
 // First group is the current release. The view owns the NEW markers.
 static readonly string[][] History={
  new[]{CurrentVersion+"    "+Lang.T(545),Lang.T(546)},
  new[]{"1.7.15    Bluetooth",Lang.T(544)},
  new[]{"1.7.14    "+Lang.T(542),Lang.T(543)},
  new[]{"1.7.13    "+Lang.T(525),Lang.T(538)},
  new[]{"1.7.12    "+Lang.T(503),Lang.T(504)},
  new[]{"1.7.11    "+Lang.T(494),Lang.T(495)},
  new[]{"1.7.10    "+Lang.T(489),Lang.T(490)},
  new[]{"1.7.9    "+Lang.T(469),Lang.T(485),Lang.T(486)},
  new[]{"1.7.8    "+Lang.T(466),Lang.T(467),Lang.T(468)},
  new[]{"1.7.7    "+Lang.T(366),Lang.T(465)},
  new[]{"1.7.6    Xbox",Lang.T(464)},
  new[]{"1.7.5    Xbox",Lang.T(462)},
  new[]{"1.7.4    Xbox",Lang.T(460)},
  new[]{"1.7.3    Xbox",Lang.T(459)},
  new[]{"1.7.2    "+Lang.T(457),Lang.T(458)},
  new[]{"1.7.1    "+Lang.T(454),Lang.T(455)},
  new[]{"1.7.0"+("    "+Lang.T(447)),(Lang.T(452)),Lang.T(453)},
  new[]{"1.6.10    "+Lang.T(155),(Lang.T(156))},
  new[]{(Lang.T(157)),(Lang.T(158))},
  new[]{(Lang.T(159)),(Lang.T(160))},
  new[]{(Lang.T(161)),(Lang.T(162))},
  new[]{(Lang.T(163)),(Lang.T(164))},
  new[]{(Lang.T(165)),(Lang.T(166))},
  new[]{(Lang.T(167)),(Lang.T(168))},
  new[]{(Lang.T(169)),(Lang.T(170))},
  new[]{(Lang.T(171)),(Lang.T(172))},
  new[]{(Lang.T(173)),
   (Lang.T(174))},
  new[]{(Lang.T(175)),
   (Lang.T(176)),
   (Lang.T(177))},
  new[]{(Lang.T(178)),
   (Lang.T(179))},
  new[]{(Lang.T(180)),
   (Lang.T(181))},
  new[]{(Lang.T(182)),
   (Lang.T(183))},
  new[]{(Lang.T(184)),
   (Lang.T(185))},
  new[]{(Lang.T(186)),
   (Lang.T(187))},
  new[]{(Lang.T(188)),
   (Lang.T(189))},
  new[]{(Lang.T(190)),
   (Lang.T(191))},
  new[]{(Lang.T(192)),
   (Lang.T(193))},
  new[]{(Lang.T(194)),
   (Lang.T(195))},
  new[]{(Lang.T(196)),
   (Lang.T(197))},
  new[]{(Lang.T(198)),
   (Lang.T(199))},
  new[]{(Lang.T(200)),
   (Lang.T(201)),
   (Lang.T(202)),
   (Lang.T(203))},
  new[]{(Lang.T(204)),
   (Lang.T(205)),
   (Lang.T(206))},
  new[]{(Lang.T(207)),
   (Lang.T(208)),
   (Lang.T(209))},
  new[]{(Lang.T(210)),
   (Lang.T(211)),
   (Lang.T(212))},
  new[]{(Lang.T(213)),
   (Lang.T(214)),
   (Lang.T(215))},
  new[]{(Lang.T(216)),
   (Lang.T(217))},
  new[]{(Lang.T(218)),
   (Lang.T(219)),
   (Lang.T(220))},
  new[]{(Lang.T(221)),
   (Lang.T(222)),
   (Lang.T(223))},
  new[]{(Lang.T(224)),
   (Lang.T(225))}
 };
 void AboutPage(Bitmap brand){
  TabPage page=new TabPage((Lang.T(226))){BackColor=BackColor,AutoScroll=true};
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
  line(Lang.T(540),10,soft,false,16);
  line((Lang.T(229)),12,Color.White,true,5);
  line((Lang.T(230)),10,soft,false,6);
  line(Lang.T(541),10,soft,false,6);
  line((Lang.T(232)),10,soft,false,6);
  line((Lang.T(233)),10,soft,false,6);
  line((Lang.T(234)),10,soft,false,6);
  line(Lang.T(496),10,soft,false,6);
  line(Lang.T(524),10,soft,false,6);
  line(Lang.T(539),10,soft,false,17);
  line((Lang.T(235)),13,Color.White,true,8);
  for(int i=0;i<History.Length;i++){
   line(History[i][0],11,Color.FromArgb(163,179,255),true,5);
   for(int j=1;j<History[i].Length;j++)
    line((i==0?(Lang.T(236)+" "):"•  ")+History[i][j],10,i==0?mint:soft,i==0,7);
   y+=9;
  }
  page.AutoScrollMinSize=new Size(0,y+10);
 }
}



















