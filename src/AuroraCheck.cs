// SPDX-License-Identifier: MPL-2.0
// Protocol and flash layout adapted from Nyabsi's MPL-2.0 backup_tracker.py and unpack_flash.py
// https://gist.github.com/Nyabsi/19813eb4c81ca2947fb9064c122ac76c
// https://gist.github.com/Nyabsi/b066a5c35324c83b7a9a9c97a8b26ed6
// https://mozilla.org/MPL/2.0/
using System.Net;using System.Text.RegularExpressions;using Microsoft.Win32.SafeHandles;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text;
using Microsoft.Win32;
partial class AuroraCheck : Form {
 static Color C(string s){return ColorTranslator.FromHtml("#"+s);}
 static readonly Color ink=C("211D42"),paper=C("FFF9E9"),mint=C("67EDC5"),gold=C("FFCC59"),muted=C("595477"),jade=C("11675D"),rose=C("A42C47"),lav=C("E8E4FA");
 static void Fill(Graphics g,Color c,int x,int y,int w,int h){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
 static void Rect(Graphics g,string c,int x,int y,int w,int h){Fill(g,C(c),x,y,w,h);}
 static void Word(Graphics g,string text,int x,int y,int z,Color c){
 string[] abc={"L1010101010101F","I1F04040404041F","G0F10101711110F","H1111111F111111","T1F040404040404","O0E11111111110E","U1111111111110E","S0F10100E01011E","E1F10101E10101F"};
 foreach(char ch in text){string a=abc.First(v=>v[0]==ch);for(int j=0;j<7;j++){int n=Convert.ToInt32(a.Substring(1+j*2,2),16);for(int i=0;i<5;i++)if((n&(16>>i))!=0)Fill(g,c,x+i*z,y+j*z,z,z);}x+=6*z;}}
 static Bitmap Sky(){
 var b=new Bitmap(832,140);using(var g=Graphics.FromImage(b)){
 g.ScaleTransform(2,2);
 string[] sky={"191943","212053","292569","383080","493791","644399","8955A8","AA62A6","D7759A","F8928D","FFB587"};
 for(int i=0;i<sky.Length;i++)Rect(g,sky[i],0,i*5,416,5);
 var rand=new Random(71);
 for(int i=0;i<96;i++){int x=rand.Next(416),y=rand.Next(41);if(x<184&&y>7)continue;Rect(g,i%3==0?"FFF4CD":"9784DE",x,y,1,1);}
 foreach(int[] s in new[]{new[]{185,26},new[]{209,8},new[]{257,18},new[]{399,14},new[]{304,8},new[]{16,6}}){Fill(g,paper,s[0]-1,s[1],3,1);Fill(g,paper,s[0],s[1]-2,1,5);}
 for(int i=0;i<14;i++)Rect(g,i<5?"FFF7CB":"9B8CD9",215+i*2,21-i,3,1);
 for(int j=-9;j<=9;j++){int dx=(int)Math.Round(Math.Sqrt(90-j*j));Rect(g,"FFEFAD",276-dx,18+j,dx*2,1);}
 for(int j=-8;j<=7;j++){int dx=(int)Math.Round(Math.Sqrt(70-j*j));Rect(g,sky[(15+j)/5],280-dx,15+j,dx*2,1);}
 for(int k=0;k<16;k++){int x=rand.Next(413),y=rand.Next(33,51);for(int i=0;i<6;i++){int h=rand.Next(1,5);Rect(g,"C679B5",x+i*5,y-h,8,h);Rect(g,"FFB694",x+i*5,y,9,1);}}
 for(int x=0;x<416;x+=2){int h=(int)(6+3*Math.Sin(x*.12)+3*Math.Sin(x*.044)+rand.Next(2));Rect(g,"66509C",x,56-h,2,h);}
 Rect(g,"453C8F",0,54,416,16);
 for(int i=0;i<180;i++){int x=rand.Next(416);Rect(g,i%3==0?"9488DE":"6762BE",x,rand.Next(54,70),rand.Next(2,12),1);}
 for(int i=0;i<24;i++)Rect(g,i%2==0?"F9AA85":"FFDA96",rand.Next(264,285),rand.Next(54,67),rand.Next(2,12),1);
 for(int i=0;i<112;i++){int h=2+i/10;Fill(g,Color.FromArgb(155-i,255,227,141),345-i,23-h,1,2*h);}
 for(int i=0;i<70;i++){int h=1+i/12;Fill(g,Color.FromArgb(128-i,255,212,135),346+i,23-h,1,2*h);}
 for(int i=0;i<122;i+=2){int h=(int)(22-0.26*Math.Abs(i-55)+2*Math.Sin(i*.21)+rand.Next(2));Rect(g,"2E255D",294+i,70-h,2,h);Rect(g,"1A183C",294+i,75-h,2,h);}
 for(int j=0;j<30;j++){int r=6+j/8;Fill(g,ink,346-r,24+j,r*2+1,1);Rect(g,j/6%2==0?"FFF1B3":"F76667",348-r,24+j,r*2-6,1);Rect(g,j/6%2==0?"BE85A0":"A33669",346+r-4,24+j,3,1);}
 foreach(int y in new[]{33,43})Rect(g,"312650",344,y,2,4);
 Fill(g,ink,338,17,17,11);Rect(g,"FFB435",340,19,13,7);Rect(g,"FFFFD1",343,19,6,7);Fill(g,ink,336,26,21,2);
 for(int i=0;i<6;i++){Fill(g,ink,344-i,12+i,5+2*i,1);if(i>0)Rect(g,"FE696B",345-i,13+i,i+2,1);}
 Fill(g,ink,346,7,1,6);Rect(g,"FFCC59",347,7,5,3);
 for(int j=0;j<8;j++){int x=360+j*7,y=52+Math.Abs(2-j);Fill(g,ink,x,y-9,2,11);for(int a=0;a<7;a++)Fill(g,ink,x-a/2,y-14+a,2+a,2);}
 for(int j=0;j<68;j++)Fill(g,Color.FromArgb(175,30,23,64),0,j,148+(66-j)/2,1);
 g.ResetTransform();Word(g,"LIGHTHOUSE",31,38,5,ink);Word(g,"LIGHTHOUSE",31,33,5,paper);
 }return b;}
 sealed class PixelButton:Button{
 public Color face;bool hover,press;
 public PixelButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;}
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=press=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnMouseDown(MouseEventArgs e){press=true;Invalidate();base.OnMouseDown(e);}
 protected override void OnMouseUp(MouseEventArgs e){press=false;Invalidate();base.OnMouseUp(e);}
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;int d=press&&Enabled?3:0,w=Width-4,h=Height-4;
 Color c=Enabled?(hover?ControlPaint.Light(face,.26f):face):C("E4E1E8"),edge=Enabled?ink:C("A29CAF");
 Fill(g,edge,4,4,w,h);Fill(g,edge,d,d,w,h);Fill(g,c,d+2,d+2,w-4,h-4);
 Fill(g,Color.FromArgb(125,255,255,255),d+2,d+2,w-4,3);
 Fill(g,Color.FromArgb(33,40,25,65),d+2,d+h-5,w-4,3);
 TextRenderer.DrawText(g,Text,Font,new Rectangle(d,d,w,h),Enabled?ink:C("776F8A"),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
 if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(d+5,d+5,w-10,h-10));}}

 static readonly Color dark=Color.FromArgb(23,46,65), teal=Color.FromArgb(0,105,96);
 Label heading,detail,save;
 ProgressBar progress;
 Button start,open,copy;
 TextBox log;
 bool active;
 volatile bool stop;
 T Put<T>(T control,string t,int x,int y,int w,int h) where T:Control{
 control.SetBounds(x,y,w,h);control.Text=t;Controls.Add(control);return control;}
 Label Line(string text,int y,int height,float size,bool bold=false){
 return Put(new Label{TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,Font=new Font("Malgun Gothic",size,bold?FontStyle.Bold:FontStyle.Regular)},text,24,y,636,height);}
 Button Btn(string text,int x,int width){
 var b=Put(new PixelButton{face=x==24?mint:lav,Font=new Font("Malgun Gothic",10,FontStyle.Bold),BackColor=paper},text,x,176,width,42);
 b.FlatAppearance.BorderColor=Color.LightSteelBlue;return b;}
 AuroraCheck(){
 Text=T("LIGHTHOUSE   /   Aurora FPGA 진단 3.2","LIGHTHOUSE   /   Aurora FPGA diagnostics 3.2");Font=new Font("Malgun Gothic",10);BackColor=paper;ForeColor=ink;
 ClientSize=new Size(684,654);AutoScaleMode=AutoScaleMode.None;
 AutoScroll=true;StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
 Line(T("LIGHTHOUSE   /   FPGA 진단","LIGHTHOUSE    /    FPGA diagnostics"),12,28,10,true).ForeColor=teal;
 heading=Line(T("Aurora 설치 여부 확인","Check for Aurora"),42,42,17,true);
 detail=Line(T("SteamVR과 매니저를 종료하고 동글과 다른 VR 기기를 분리하세요.\r\n지원 기기 한 대만 데이터 케이블로 PC에 직접 연결하세요.","Exit SteamVR and the wizard. Unplug dongles and other VR devices.\r\nConnect one supported device directly to your PC with a USB data cable."),87,54,10);
 Line(T("Borealis 1.0.0은 일반 USB로 조회합니다. 순정은 잠시 재연결됩니다. 펌웨어 기록은 없습니다.","Stock devices may reconnect. Borealis 1.0.0 uses normal USB. No firmware is written."),141,27,9).ForeColor=Color.Maroon;
 start=Btn(T("USB 상세 검사","Check USB device"),24,226);
 open=Btn(T("백업 BIN / FW 검사","Check BIN / FW"),260,212);copy=Btn(T("결과 복사","Copy result"),482,178);copy.Enabled=false;
 progress=Put(new ProgressBar(),"",24,235,636,9);
 log=Put(new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=ink,ForeColor=mint,Font=new Font("Malgun Gothic",9.5f)},T("장치 버전 2.26만으로 Aurora 설치 여부를 알 수 없습니다.\r\nBorealis 1.0.0은 영역 길이와 CRC를 비교하고 순정은 본문을 읽습니다.\r\n\r\n파일 검사는 선택한 백업 시점의 내용만 확인합니다.","Revision 2.26 alone cannot identify Aurora.\r\nBorealis 1.0.0 reports region length and CRC. Stock firmware allows a direct read.\r\n\r\nFile checks describe the saved backup only."),24,260,636,240);
 save=Line(T("검사 결과는 실행 폴더의 FPGA-results 폴더에 저장됩니다.","Results are saved in FPGA-results next to the application."),508,58,9);
 foreach(Control c in Controls)c.Top+=79;
 var banner=new Bitmap(684,91);using(var g=Graphics.FromImage(banner))using(var sky=Sky()){
 g.DrawImage(sky,new Rectangle(0,0,684,91),new Rectangle(0,0,832,140),GraphicsUnit.Pixel);}
 Put(new PictureBox{Image=banner},"",0,0,684,91);
 start.Click+=(s,e)=>{if(active){stop=true;start.Enabled=false;return;}
 if(MessageBox.Show(this,T("지원 기기 한 대만 연결했나요?\n\nBorealis 1.0.0은 USB를 재시작하지 않고 조회합니다.\n순정 펌웨어는 임시 디버그 모드로 읽으며 수 분이 걸릴 수 있습니다.\n완료 또는 취소 시 기기가 재시작될 수 있습니다.\n검사가 끝날 때까지 USB 케이블을 분리하지 마세요.","Is only one supported device connected?\n\nBorealis 1.0.0 uses normal USB. Stock firmware uses temporary debug mode and may take a few minutes. The device may restart when finished or canceled.\nKeep USB connected until the check ends."),T("USB 상세 검사","Check USB device"),MessageBoxButtons.YesNo,MessageBoxIcon.Information,MessageBoxDefaultButton.Button2)==DialogResult.Yes)Run(null);};
 open.Click+=(s,e)=>{using(var d=new OpenFileDialog{Title=T("트래커 전체 BIN 또는 FPGA FW 선택","Select a full BIN or FPGA FW"),Filter="BIN / FW|*.bin;*.fw"})if(d.ShowDialog()==DialogResult.OK)Run(d.FileName);};
 copy.Click+=(s,e)=>{try{Clipboard.SetText(log.Text);copy.Text=T("복사 완료","Copied");}catch{MessageBox.Show(T("결과를 선택한 뒤 Ctrl+C를 누르세요.","Select the result and press Ctrl+C."));}};
 FormClosing+=(s,e)=>{if(active){e.Cancel=true;stop=true;start.Enabled=false;heading.Text=T("검사 종료 중 · 연결을 유지하세요.","Stopping · Keep USB connected");}};}
 void Note(string text){Invoke(new Action(()=>log.AppendText(text+Environment.NewLine)));}
 void Tick(int n,string message){Invoke(new Action(()=>{progress.Value=n;heading.Text=message;}));}
 static string Identify(byte[] image,Action<string> note){
 var raw=FpgaPayload(image);string hash=Hash(raw);
 note(T("FPGA 본문  ","FPGA payload  ")+raw.Length+T(" 바이트"," bytes"));note("SHA-256  "+hash);
 if(hash=="224B5C1F05031DFAB0CE757B8A05426337D30ECEDFDDF3AF3088ADA68A559602"){note("TL448K6D · Aurora 1.0.0");return T("Aurora 1.0.0 일치","Aurora 1.0.0 match");}
 if(hash=="02F1FD4A35AF73508F874678864FB1DA2B7F96177222FF53E2B1391348A998FB"){note("VIVE Tracker (2018)");return T("순정 FPGA 일치 · Aurora 미설치","Stock FPGA match · No Aurora");}
 if(hash=="1811C2C9511C743C2C7B30A4586BABBBA56A00535544306E1438ECE8B8144AD9"){note(T("Valve Index 컨트롤러용 Aurora 1.0.0과 일치합니다.","Matches Aurora 1.0.0 for Valve Index."));return T("Aurora 1.0.0 일치","Aurora 1.0.0 match");}
 if(hash=="C1DA24F16186C27E60D9DC5E50C38E7262B1793E4C990DE71687DC60B2178455"){note(T("Valve Index 컨트롤러 순정 FPGA와 일치합니다.","Matches the stock Valve Index FPGA."));return T("순정 FPGA 일치 · Aurora 미설치","Stock FPGA match · No Aurora");}
 if(hash=="99DA308ADDD0054298D23858DA9A79D10339D8B18E9F4BACADF80929CAF486AE"){
 note(T("VIVE Tracker 3.0용 Aurora 1.0.0 배포본과 일치합니다.","Matches Aurora 1.0.0 for VIVE Tracker 3.0."));return T("Aurora 1.0.0 일치","Aurora 1.0.0 match");}
 if(hash=="2E72960D8D907B2A2CAB15AEB35C588027B67EA03F990B50280B60BB0FEF85A1"){
 note(T("Tundra / VIVE Tracker 3.0 순정 FPGA와 일치합니다.","Matches the stock Tundra / VIVE Tracker 3.0 FPGA."));return T("순정 FPGA 일치 · Aurora 미설치","Stock FPGA match · No Aurora");}
 if(raw.Length>8&&Encoding.ASCII.GetString(raw,raw.Length-8,4)=="BRLS"){
 note(T("BRLS 설계 번호 ","BRLS design ID ")+BitConverter.ToUInt16(raw,raw.Length-4)+T(" · 배포 버전은 확정할 수 없습니다."," · Release version unknown."));return T("Aurora 계열 추정 · 버전 미확인","Likely Aurora · Version unknown");}
 note(T("알려진 배포본과 다릅니다. 이 결과만으로 순정이나 Aurora로 판정할 수 없습니다.","No known release matches. Cannot determine if this is stock or Aurora."));return T("미확인 FPGA","Unknown FPGA");}
 static string Analyze(byte[] map,byte[] image,Action<string> note){
 int[] region=FpgaRegion(map);uint crc=Crc(image,0,image.Length);
 if(image.Length!=region[1]||crc!=unchecked((uint)region[2]))throw new IOException(T("FPGA 길이 또는 CRC 불일치","FPGA length or CRC mismatch"));
 note(T("FPGA CRC 검증 통과  ","FPGA CRC verified  ")+crc.ToString("X8"));return Identify(image,note);}
 static string FileTest(byte[] data,bool bin,Action<string> note){
 if(bin){if(data.Length!=524288)throw new IOException(T("전체 BIN은 512 KiB여야 합니다.","A full BIN must be 512 KiB."));
 byte[] map=data.Skip(0x7e000).Take(360).ToArray();var region=FpgaRegion(map);return Analyze(map,data.Skip(region[0]).Take(region[1]).ToArray(),note);}
 if(data.Length<57||BitConverter.ToUInt32(data,data.Length-56)!=0xc0dea1deu)throw new IOException(T("FPGA FW 형식이 아닙니다.","Invalid FPGA FW format."));
 return Identify(data,note);}
 byte[] Twice(SafeFileHandle h,int offset,int len,bool show){
 var all=new byte[len];int last=-1;
 for(int p=0;p<len;p+=48){if(stop)throw new OperationCanceledException();
 int count=Math.Min(48,len-p);var first=Block(h,offset+p,count);
 if(!first.SequenceEqual(Block(h,offset+p,count)))throw new IOException(T("두 번 읽은 데이터가 다릅니다. 케이블과 USB 연결을 확인하세요.","Two reads differed. Check the USB cable and connection."));
 first.CopyTo(all,p);int pct=(p+count)*100/len;
 if(show&&pct!=last){last=pct;Tick(5+pct*90/100,T("FPGA 읽는 중   ","Reading FPGA   ")+pct+"%");}}
 return all;}
 static bool BorealisUsb(byte[] report){return BitConverter.ToUInt32(report,1)==1798393128u;}
 static byte[] ParseInfo(string text){
 byte[] map=new byte[360];bool fpga=false;
 foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text,@"(?i)\[\s*(ice40_image|application)\s*\]\s*:\s*0x([0-9a-f]+)\s*-\s*0x([0-9a-f]+)\s*\(\s*(\d+)\s+of\s+(\d+)\s+bytes used\)\s*CRC:\s*0x([0-9a-f]{8})\s+v1\b")){
 bool isFpga=m.Groups[1].Value.Equals("ice40_image",StringComparison.OrdinalIgnoreCase);
 int p=isFpga?0:40;int offset=Convert.ToInt32(m.Groups[2].Value,16),last=Convert.ToInt32(m.Groups[3].Value,16);
 int used=int.Parse(m.Groups[4].Value),size=int.Parse(m.Groups[5].Value);
 if(offset!=(isFpga?0x44000:0x12000)||size!=(isFpga?0x14000:0x32000)||last!=offset+size-1||used<1||used>size)continue;
 map[p]=1;Encoding.ASCII.GetBytes(isFpga?"ice40_image":"application").CopyTo(map,p+4);
 BitConverter.GetBytes(offset).CopyTo(map,p+20);BitConverter.GetBytes(size).CopyTo(map,p+28);
 BitConverter.GetBytes(used).CopyTo(map,p+32);BitConverter.GetBytes(Convert.ToUInt32(m.Groups[6].Value,16)).CopyTo(map,p+36);
 fpga|=isFpga;}
 return fpga?map:null;}
 static byte[] TextReport(SafeFileHandle h){
 for(int j=0;j<40;j++){
 var r=new byte[65];r[0]=0x21;
 if(HidD_GetFeature(h,r,r.Length)&&r[0]==0x21&&r[2]<=61)return r;
 Thread.Sleep(8);}
 throw new IOException(T("Borealis 진단 응답 없음 · Windows 오류 ","No Borealis diagnostic response · Windows error ")+Marshal.GetLastWin32Error());}
 static byte[] NormalMap(string sn,Action<string> note){
 using(var h=OpenHid(0,sn,6)){
 note(T("Borealis 1.0.0 · 일반 USB 모드에서 영역 정보 조회","Borealis 1.0.0 · reading flash info over normal USB"));
 for(int i=0;i<400;i++){if(TextReport(h)[2]==0)break;if(i==399)throw new IOException(T("진단 버퍼가 계속 사용 중입니다.","Diagnostic buffer still busy."));}
 var q=new byte[65];q[0]=0x21;byte[] cmd=Encoding.ASCII.GetBytes("flash_info\r");q[2]=(byte)cmd.Length;cmd.CopyTo(q,3);
 if(!HidD_SetFeature(h,q,q.Length))throw new IOException(T("영역 정보 요청 실패 · Windows 오류 ","Flash info request failed · Windows error ")+Marshal.GetLastWin32Error());
 var text=new StringBuilder();int empty=0;
 for(int j=0;j<360;j++){
 var r=TextReport(h);if(r[2]==0){if(++empty>=16&&text.Length>0)break;Thread.Sleep(20);if(empty>=80)break;}
 else{empty=0;text.Append(Encoding.ASCII.GetString(r,3,r[2]));}}
 byte[] map=ParseInfo(text.ToString());
 if(map==null)throw new IOException(T("FPGA 영역 정보 없음 · 응답 ","No FPGA info · response length ")+text.Length+T("자 · USB 모드 유지"," characters · USB mode unchanged"));
 note("ice40_image  "+BitConverter.ToUInt32(map,32)+" bytes  CRC "+BitConverter.ToUInt32(map,36).ToString("X8"));return map;
 }}

 static string MatchMap(byte[] map,bool main){
 for(int j=0;j<9;j++){
 int off=j*40;
 if(BitConverter.ToUInt32(map,off)!=1||Encoding.ASCII.GetString(map,off+4,12).TrimEnd('\0')!=(main?"application":"ice40_image"))continue;
 uint len=BitConverter.ToUInt32(map,off+32),crc=BitConverter.ToUInt32(map,off+36);
 if(main){
 if(len==197940&&crc==0x40006924u)return T("순정","Stock");
 if(len==204704&&crc==0xdac45a92u)return "Borealis 1.0.0";
 if(len==194648&&crc==0xe2b0e36eu)return T("순정","Stock");
 if(len==177356&&crc==0x78352118u)return "Borealis 1.0.0";}
 else{
 if((len==77696&&crc==0xdce1785du)||(len==77752&&crc==0x79780c84u)||(len==77808&&crc==0x9f178848u))return "Aurora 1.0.0";
 if((len==78331&&crc==0x94a03dbfu)||(len==79316&&crc==0x227ff578u))return "Aurora 1.0.0";
 if((len==77386&&crc==0x582e14b5u)||(len==78275&&crc==0xcf9d8832u))return T("순정","Stock");
 if((len==78163&&crc==0xa2747047u)||(len==78219&&crc==0x0ea4139cu))return T("순정","Stock");
 if((len==79204&&crc==0x4d6fd466u)||(len==79260&&crc==0x181ac84au))return "Aurora 1.0.0";
 if((len==69613&&crc==0x156ab014u)||(len==69669&&crc==0x4747d4e7u)||(len==77330&&crc==0xd23139ceu)||(len==77274&&crc==0xccae06bfu))return T("순정","Stock");
 if((len==78219&&crc==0x849a6a0cu)||(len==78275&&crc==0x3A4904C1u))return "Aurora 1.0.0";}
 }return T("미확인","Unknown");}

 string Probe(){
 ClosedVR();string id=Single(Devices()),sn=id.Split('\\').Last();byte[] report=ReadVersion(sn);
 uint hw=Hardware(report);Note(Model(hw));uint build=BitConverter.ToUInt32(report,1);var rev=BitConverter.ToUInt16(report,49);
 Note(T("USB 시리얼 일치 · 끝 4자리 ","USB serial matched · Last four digits ")+sn.Substring(Math.Max(0,sn.Length-4)));
 Note("HWID "+BitConverter.ToUInt32(report,41).ToString("X8")+T("   /   메인 빌드 ","   /   Main build ")+build+"   /   FPGA "+Revision(rev));
 Note(T("메인 빌드와 FPGA 설치 여부는 별개입니다.","Main firmware build and FPGA status are independent."));
 if(BorealisUsb(report)){
 var info=NormalMap(sn,Note);var result=MatchMap(info,false);
 Note(T("펌웨어에 기록된 길이와 CRC를 비교했습니다. 원본 전체를 읽지 않습니다.","Compared the reported length and CRC without reading the entire image."));
 return result==T("순정","Stock")?T("순정 FPGA 정보 일치 · Aurora 미설치","Stock FPGA info match · No Aurora"):result==T("미확인","Unknown")?T("미등록 FPGA · 판정 보류","Unknown FPGA · Inconclusive"):result+T(" 정보 일치"," info match");}
 Tick(3,T("FPGA 상세 읽기 준비 중","Preparing detailed FPGA read"));
 if(stop)throw new OperationCanceledException();bool changed=false;
 try{
 ClosedVR();if(Single(Devices())!=id)throw new IOException(T("연결 장치가 바뀌었습니다.","Connected device changed."));
 if(Paths(3).Length==0)using(var main=OpenHid(0,sn,8)){changed=true;Command(main,0x12);}
 using(var mem=OpenHid(3,sn,60)){
 var map=Twice(mem,0x7e000,360,false);var region=FpgaRegion(map);
 Note(T("FPGA 영역 확인 · ","FPGA region · ")+region[1]+T(" 바이트"," bytes"));
 var bytes=Twice(mem,region[0],region[1],true);
 if(stop)throw new OperationCanceledException();
 return Analyze(map,bytes,Note);}}
 finally{
 if(changed){Tick(97,T("USB 연결 복원 중","Restoring USB connection"));
 try{using(var h=OpenHid(0,sn,8))Command(h,0x16);
 Thread.Sleep(1600);using(var h=OpenHid(0,sn,24)){}
 if(Paths(3).Length!=0)throw new IOException();Note(T("일반 USB 연결 확인","Normal USB confirmed"));}
 catch{Note(T("일반 모드 복귀 미확인 · 검사 종료 후 USB를 다시 연결하세요.","Normal mode unconfirmed. Reconnect USB after the check."));}}}}
 async void Run(string path){
 if(active)return;active=true;stop=false;start.Text=T("검사 취소","Cancel check");open.Enabled=copy.Enabled=false;copy.Text=T("결과 복사","Copy result");progress.Value=0;
 heading.Text=T("검사 준비 중","Preparing");heading.ForeColor=dark;save.Text=T("검사 중에는 USB 연결을 유지하세요.","Keep the USB cable connected during the check.");
 detail.Text=path==null?T("연결된 기기의 FPGA를 검사합니다.","Checking the connected device."):T("선택한 파일만 검사합니다. 현재 기기 상태와 다를 수 있습니다.","Checking a backup only. The device may have changed.");
 log.Text=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+"   /   "+(path==null?T("USB 실기기 검사","USB device check"):T("백업 파일 검사","Backup file check"))+"\r\n";
 try{
 string result=await Task.Run(()=>{if(path==null)return Probe();if(new FileInfo(path).Length>524288)throw new IOException(T("파일 크기 오류","Invalid file size"));return FileTest(File.ReadAllBytes(path),path.EndsWith(".bin",StringComparison.OrdinalIgnoreCase),Note);});
 heading.Text=(path==null?"":T("파일  ·  ","File  ·  "))+result;heading.ForeColor=teal;progress.Value=100;}
 catch(OperationCanceledException){heading.Text=T("검사 취소 · 판정하지 않음","Canceled · No result");}
 catch(Exception e){heading.Text=T("판정 불가","Inconclusive");heading.ForeColor=Color.Maroon;Note(e.Message);Note(T("접근 거부 또는 구형 펌웨어의 상세 읽기 미지원은 Aurora 미설치를 뜻하지 않습니다.","Access denied or unavailable detailed reads do not mean Aurora is absent."));}
 Note(T("결과  ","Result  ")+heading.Text);
 save.Text=T("저장 실패 · 결과 복사 버튼으로 보관하세요.","Save failed · Copy the result to keep it.");
 foreach(string root in new[]{AppDomain.CurrentDomain.BaseDirectory,Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)}){
 try{string dir=Directory.CreateDirectory(Path.Combine(root,"FPGA-results")).FullName;
 string file=Path.Combine(dir,"FPGA-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".txt");
 using(var f=new StreamWriter(new FileStream(file,FileMode.CreateNew),new UTF8Encoding(true)))f.Write(log.Text);
 save.Text=T("결과 저장 완료 · ","Result saved · ")+file;break;}catch{}}
 active=false;start.Enabled=open.Enabled=copy.Enabled=true;start.Text=T("USB 상세 검사","Check USB device");}
 [STAThread]static void Main(string[] args){if(args.Contains("--en"))English=true;else if(args.Contains("--ko"))English=false;
 bool first;using(var mutex=new Mutex(true,"Vive3BorealisWizard1",out first)){
 if(!first){MessageBox.Show(T("펌웨어 매니저와 다른 진단 프로그램을 종료하세요.","Close the firmware manager and other diagnostic tools."));return;}
 Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new AuroraCheck());GC.KeepAlive(mutex);}}


 const string Tool="lighthouse_watchman_update.exe";
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_ID_List_SizeW(out int n,string f,int flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_ID_ListW(string f,[Out]char[] buf,int len,int flags);
 static string[] Devices(){
 int n;if(CM_Get_Device_ID_List_SizeW(out n,"USB",257)!=0)throw new Exception(T("USB 목록 조회 실패","Could not enumerate USB devices."));
 char[] c=new char[n];if(CM_Get_Device_ID_ListW("USB",c,n,257)!=0)throw new Exception(T("USB 변경 중입니다. 다시 검사하세요.","USB changed. Check again."));
 return new string(c).ToUpperInvariant().Split('\0').Where(x=>(x.StartsWith(@"USB\VID_28DE&")||x.StartsWith(@"USB\VID_0BB4&"))&&!x.Split('\\')[1].Contains("&MI_")).ToArray();}
 static string Single(string[] ids){
 if(ids.Length!=1||!ids[0].StartsWith(@"USB\VID_28DE&PID_2300\"))throw new Exception(T("USB 확인 필요  ·  Valve / HTC 장치 ","Check USB · Valve / HTC devices detected: ")+ids.Length+T("개 감지"," total"));
 return ids[0];}
 static void ClosedVR(){foreach(string n in new[]{"vrserver","vrmonitor","vrcompositor","lighthouse_watchman_update"})if(Process.GetProcessesByName(n).Length>0)throw new Exception(n+T(" 실행 중입니다. 종료 후 다시 검사하세요."," is running. Close it and check again."));}
 static string Hash(byte[] a){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(a)).Replace("-","");}
 [DllImport("hid.dll",SetLastError=true)]static extern void HidD_GetHidGuid(out Guid g);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_Interface_List_SizeW(out int n,ref Guid g,string id,int flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_Interface_ListW(ref Guid g,string id,[Out]char[] data,int n,int flags);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFileW(string name,uint access,uint share,IntPtr sa,uint create,uint att,IntPtr template);
 [DllImport("hid.dll",SetLastError=true)]static extern bool HidD_SetFeature(SafeFileHandle h,byte[] buf,int n);
 [DllImport("hid.dll",SetLastError=true)]static extern bool HidD_GetFeature(SafeFileHandle h,[In,Out]byte[] buf,int n);
 [DllImport("hid.dll",SetLastError=true)]static extern bool HidD_GetSerialNumberString(SafeFileHandle h,[Out]byte[] buf,int n);
 static string[] Paths(int number){
 Guid g;HidD_GetHidGuid(out g);int n;
 if(CM_Get_Device_Interface_List_SizeW(out n,ref g,null,0)!=0)throw new IOException(T("HID 목록 조회 실패","HID enumeration failed"));
 char[] data=new char[n];if(CM_Get_Device_Interface_ListW(ref g,null,data,n,0)!=0)return new string[0];
 return new string(data).Split('\0').Where(p=>p.ToUpperInvariant().Contains("VID_28DE&PID_2300&MI_0"+number+"#")).ToArray();}
 static SafeFileHandle OpenHid(int num,string id,int tries,bool readOnly=false){bool denied=false;
 for(int i=0;i<tries;i++){
 foreach(string p in Paths(num)){
 var h=CreateFileW(p,readOnly?0x80000000u:0xC0000000u,3,IntPtr.Zero,3,0,IntPtr.Zero);
 if(h.IsInvalid&&Marshal.GetLastWin32Error()==5)denied=true;
 byte[] serial=new byte[256];
 if(!h.IsInvalid&&HidD_GetSerialNumberString(h,serial,serial.Length)&&string.Equals(Encoding.Unicode.GetString(serial).TrimEnd('\0'),id,StringComparison.OrdinalIgnoreCase))return h;
 h.Dispose();}
 Thread.Sleep(250);}
 if(denied)throw new UnauthorizedAccessException(T("USB 접근 거부 (Windows 오류 5). 다른 VR 도구를 닫고 다시 검사하세요.","USB access denied (Windows error 5). Close other VR tools and retry."));
 throw new IOException(T("동일한 시리얼의 USB 인터페이스 ","USB interface for this serial number: ")+num+T("을 열지 못했습니다. 구형 펌웨어는 USB 상세 검사를 지원하지 않을 수 있습니다."," could not be opened. Older firmware may not support detailed reads."));}
 static void Command(SafeFileHandle h,byte cmd){byte[] q=new byte[65];q[0]=cmd;q[1]=1;HidD_SetFeature(h,q,q.Length);}
 static byte[] Block(SafeFileHandle h,int offset,int length){
 var req=new byte[64];req[0]=0x75;req[1]=165;req[2]=16;req[3]=12;req[4]=1;req[7]=(byte)length;
 int address=0x400000+offset;BitConverter.GetBytes(address).CopyTo(req,8);BitConverter.GetBytes(0x7DB6).CopyTo(req,12);
 for(int attempt=0;attempt<6;attempt++){
 if(HidD_SetFeature(h,req,64))for(int i=0;i<60;i++){
 var r=new byte[64];r[0]=0x75;
 if(HidD_GetFeature(h,r,64)&&r[1]==165&&r[2]==16&&(r[7]&128)!=0&&BitConverter.ToInt32(r,8)==address)return r.Skip(16).Take(length).ToArray();
 Thread.Sleep(4);}Thread.Sleep(100);}
 throw new IOException(T("USB 읽기 실패 · 이 펌웨어에서 상세 읽기를 지원하지 않거나 연결이 끊겼습니다.","USB read failed. This firmware may not support detailed reads."));}
 static uint Crc(byte[] data,int pos,int len){
 uint crc=uint.MaxValue;for(int i=pos;i<pos+len;i++){crc^=data[i];for(int j=0;j<8;j++)crc=(crc>>1)^((crc&1)==1?0xedb88320u:0u);}return ~crc;}
 static string Revision(ushort rev){
 return rev==0||rev==65535?T("미상","Unknown"):(rev>>8)+"."+(rev&255)+" (0x"+rev.ToString("X4")+")";}
 static byte[] ReadVersion(string sn){
 int error=0;bool opened=false,matched=false;
 for(int round=0;round<6;round++){
 foreach(string path in Paths(0)){
 using(var h=CreateFileW(path,0x80000000u,3,IntPtr.Zero,3,0,IntPtr.Zero)){
 if(h.IsInvalid){error=Marshal.GetLastWin32Error();continue;}
 opened=true;
 var serial=new byte[256];
 if(!HidD_GetSerialNumberString(h,serial,serial.Length)||!string.Equals(Encoding.Unicode.GetString(serial).TrimEnd('\0'),sn,StringComparison.OrdinalIgnoreCase))continue;
 matched=true;
 var report=new byte[65];report[0]=5;
 if(HidD_GetFeature(h,report,report.Length)&&report[0]==5)return report;
 error=Marshal.GetLastWin32Error();}}
 Thread.Sleep(250);}
 if(opened&&!matched)throw new IOException(T("HID 시리얼과 USB 시리얼이 일치하지 않습니다.","HID and USB serial numbers differ."));
 if(error==5)throw new UnauthorizedAccessException(T("실시간 USB 조회 거부 (5) · Windows에서 직접 실행 후 다시 검사하세요.","USB access denied (5). Run the app directly in Windows and retry."));
 throw new IOException(T("USB 버전 조회 실패 · Windows 오류 ","USB version query failed · Windows error ")+error);}

 static byte[] FpgaPayload(byte[] image){
 int n=image.Length;
 while(n>=57&&BitConverter.ToUInt32(image,n-56)==0xc0dea1deu){
 int p=n-56;var f=image.Skip(p).Take(56).ToArray();uint check=BitConverter.ToUInt32(f,52);Array.Clear(f,52,4);
 if(BitConverter.ToUInt32(f,4)!=3||BitConverter.ToInt32(f,8)!=p||Crc(image,0,p)!=BitConverter.ToUInt32(f,12)||Crc(f,0,56)!=check)throw new IOException(T("FPGA 패키지 헤더 손상","Invalid FPGA package header"));
 n=p;}
 return image.Take(n).ToArray();}
 static int[] FpgaRegion(byte[] map){
 if(map.Length!=360)throw new IOException(T("플래시 표 크기 오류","Invalid flash table size"));
 int[] region=null;
 for(int j=0;j<9;j++){
 int p=j*40;
 if(BitConverter.ToUInt32(map,p)!=1||Encoding.ASCII.GetString(map,p+4,12).TrimEnd('\0')!="ice40_image")continue;
 int offset=BitConverter.ToInt32(map,p+20),size=BitConverter.ToInt32(map,p+28),used=BitConverter.ToInt32(map,p+32);
 if(region!=null||offset!=0x44000||size<=0||size>0x14000||used<=0||used>size)throw new IOException(T("FPGA 영역의 위치나 길이가 올바르지 않습니다.","Invalid FPGA region address or length."));
 region=new[]{offset,used,BitConverter.ToInt32(map,p+36)};}
 if(region==null)throw new IOException(T("FPGA 영역을 찾지 못했습니다.","FPGA region missing."));return region;}

 static bool English=LoadLanguage();
 static bool LoadLanguage(){
 try{return File.ReadAllText(LanguageFile())=="en";}catch{return false;}}
 static string LanguageFile(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Vive3Manager","language.txt");}
 static void SaveLanguage(){
 try{string path=LanguageFile();Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,English?"en":"ko");}catch{}}
 static string T(string ko,string en){return English?en:ko;}
 enum Product {Auto,Vive3,Vive2018,Tundra,Etee,IndexL,IndexR,Wand}
 static Product DetectProduct(uint h){
 if((h>>16)>=0x1108&&(h>>16)<=0x110f)return (h&256)!=0?Product.IndexL:Product.IndexR;
 switch(h>>8){
 case 0x840201:return Product.Vive3;
 case 0x840200:return Product.Vive2018;
 case 0x810200:case 0x830200:return Product.Wand;}
 if(h==0xf0000109u)return Product.Tundra;
 switch(h>>24){case 0xF1:return Product.Tundra;case 0xE0:return Product.Etee;}
 return Product.Auto;}
 static bool IsIndex(uint h){return DetectProduct(h)==Product.IndexL||DetectProduct(h)==Product.IndexR;}
 static string NameFor(Product p){
 switch(p){
 case Product.Vive3:return "VIVE Tracker 3.0";
 case Product.Vive2018:return "VIVE Tracker (2018)";
 case Product.Tundra:return "Tundra Tracker";
 case Product.Etee:return "eteeTracker SteamVR";
 case Product.Wand:return "VIVE Controller (2018)";
 case Product.IndexL:return T("Valve Index 왼쪽","Valve Index Left");
 case Product.IndexR:return T("Valve Index 오른쪽","Valve Index Right");
 default:return T("USB 자동 감지","Auto-detect USB");}}
 static string Model(uint h){return NameFor(DetectProduct(h));}
 static uint Hardware(byte[] report){
 if(report==null||report.Length<53||report[0]!=5)throw new IOException(T("기기 응답이 올바르지 않습니다.","Invalid device response."));
 uint h=BitConverter.ToUInt32(report,41);
 if(DetectProduct(h)==Product.Auto)throw new IOException(T("지원하지 않는 기기 · HWID ","Unsupported device · HWID ")+h.ToString("X8"));
 return h;}
 static string Board(Product p,bool fpga){
 switch(p){
 case Product.IndexL:case Product.IndexR:return fpga?"index":"index_controller";
 case Product.Vive3:return fpga?"vive3":"vive_tracker_ver3";
 case Product.Tundra:case Product.Etee:return fpga?"tundra":"tl448k6d";
 case Product.Wand:if(!fpga)return "vive_controller_pro";break;
 case Product.Vive2018:if(!fpga)return "vive_tracker";break;
 }
 throw new IOException(T("이 모델에 맞는 펌웨어가 없습니다.","No compatible firmware for this model."));}
 static bool HasAurora(Product p){return p==Product.Tundra||p==Product.Etee||p==Product.Vive3||p==Product.IndexL||p==Product.IndexR;}



}



