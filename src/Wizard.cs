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
class Wizard:Form {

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


 
 Product requested=Product.Auto;
 Product Actual{get{return DetectProduct(hw);}}
 bool Matches{get{return Actual!=Product.Auto&&(requested==Product.Auto||requested==Actual);}}
 bool CanRestore{get{return Identified;}}
 int DefaultChoice{get{return HasAurora(Actual)?0:2;}}
 PixelButton lang;
 string TitleText{get{return T("LIGHTHOUSE   /   펌웨어 마법사 3.2","LIGHTHOUSE   /   Firmware Wizard 3.2");}}
 void SwitchLanguage(){
 if(working||networkBusy)return;
 English=!English;SaveLanguage();Text=TitleText;lang.Text=English?"한국어":"English";
 if(page==4){
 Track();body.Controls[0].Text=ok?ResultTitle(true):T("작업이 중단됐습니다","Operation stopped");
 stage.Text=ok&&IsBackup&&!OnlyFpga&&remembered?T("전체 백업 저장 및 복구용 등록 완료","Full backup saved and registered for recovery."):ok&&IsBackup&&!OnlyFpga&&!remembered?T("백업 저장 완료 · 복구 등록 안 됨. 아래 기록을 확인하세요.","Backup saved but not registered for recovery. See the log."):ok?(IsBackup?T("파일 저장과 검증이 끝났습니다.","Files saved and verified."):T("기록이 완료되었습니다. SteamVR에서 무선 추적을 확인하세요.","Write complete. Verify wireless tracking in SteamVR.")):T("작업 중단 · 아래 기록을 확인하세요.","Stopped · See the log below.");
 prev.Text=T("처음으로","Start over");next.Text=T("닫기","Close");body.Controls[body.Controls.Count-1].Text=T("기록 복사","Copy log");
 Hint(ok?T("다른 기기는 처음으로 돌아가 연결하세요.","Start over to connect another device."):T("기록을 복사해 두고 원인을 확인하세요.","Copy the log and check the cause before retrying."),!ok);return;}
 if(page==0)message="";
 ShowPage(page);
 if(page==0&&!Identified&&!checking)Detect(true,false);
 }
 void PickPage(){
 Head(T("어떤 기기를 업데이트할까요?","Choose a device"));
 L(T("트래커","TRACKERS"),25,59,340,26,14,true,jade);
 L(T("컨트롤러","CONTROLLERS"),393,59,340,26,14,true,jade);
 var order=new[]{Product.Vive3,Product.Vive2018,Product.Tundra,Product.Etee,Product.IndexL,Product.IndexR,Product.Wand,Product.Auto};
 for(int i=0;i<order.Length;i++){
 var p=order[i];bool auto=p==Product.Auto,main=!auto&&!HasAurora(p);
 var b=MakeButton(body,NameFor(p),25+i/4*368,91+i%4*58,357,51,()=>SelectProduct(p),auto?mint:main?C("FFE2A3"):lav,16);
 b.badge=auto?"USB":main?"B":"A+B";
 tips.SetToolTip(b,auto?T("연결한 기기로 자동 선택","Use the detected model"):main?T("Borealis만 지원","Borealis only"):"Aurora + Borealis");
 }
 L(T("A+B  두 펌웨어 지원      B  Borealis만 지원      ·      VIVE 1세대는 지원하지 않습니다.","A+B  Aurora + Borealis       B  Borealis only       ·       First-generation VIVE is unsupported."),25,322,727,28,14,true,muted);
 prev.Text=T("연결 도움말","USB help");next.Visible=false;
 Hint(T("모델을 누르거나 USB 자동 감지를 선택하세요.","Pick a model or select Auto-detect USB."));}
 void SelectProduct(Product p){
 if(Locked)return;requested=p;ResetFlow();Detect(true,false);
 }
 void StartOver(){
 if(Locked)return;requested=Product.Auto;ResetFlow();ShowPage(-1);}
 void RequireMatch(){
 if(!Identified||!Matches)throw new IOException(T("선택한 기기와 USB 기기가 다릅니다.","USB device does not match your selection."));}
 void GuardInstall(){
 if(IsRestore!=(choice==3))throw new IOException(T("작업을 다시 선택하세요.","Select the action again."));if(choice==3){if(!CanRestore)throw new IOException(T("이 기종의 순정 복구 파일은 검증되지 않았습니다.","No verified stock recovery files for this model."));return;}
 if(choice<0||choice>2||(!HasAurora(Actual)&&choice!=2))throw new IOException(T("이 기종은 Borealis만 지원합니다.","This model supports Borealis only."));}


 static Bitmap Cable(){
 var b=new Bitmap(160,132);
 using(var g=Graphics.FromImage(b)){
 Rect(g,"C3B6F0",31,119,98,6);
 Fill(g,ink,68,82,24,37);Fill(g,muted,74,82,12,37);
 Fill(g,ink,52,9,56,44);Fill(g,paper,58,15,44,35);
 Fill(g,ink,64,24,11,11);Fill(g,ink,85,24,11,11);
 Fill(g,ink,42,44,76,49);Fill(g,ink,48,93,64,6);
 Fill(g,muted,48,50,64,37);Fill(g,mint,68,64,24,8);
 foreach(var p in new[]{new Point(23,49),new Point(130,22),new Point(139,80)}){
 Fill(g,jade,p.X,p.Y-6,4,16);Fill(g,jade,p.X-6,p.Y,16,4);}
 }return b;}
 readonly Bitmap cable=Cable();
 string ResultTitle(bool complete){
 if(English)return new[]{"Firmware installation","Device backup","Stock recovery"}[job]+(complete?" complete":" in progress");
 return jobs[job]+(complete?" 완료":" 진행 중");}



 uint hw;
 bool IndexMode {get{return IsIndex(hw);}}
 bool Identified {get{return current!=null&&hw!=0&&seen==device&&Matches;}}
 void ConfirmDevice(string target){
 RequireMatch();if(hw==0||target!=device||Single(Devices())!=target)throw new IOException(T("연결된 기기가 바뀌었습니다. 다시 찾기를 누르세요.","Connected device changed. Scan again."));
 uint actual=Hardware(ReadVersion(target.Split('\\').Last()));
 if(actual!=hw||!Matches)throw new IOException(T("기종 또는 좌우가 변경되었습니다. 작업을 중단합니다.","Device model or side changed. Operation stopped."));}

 // Reference pairs from the Borealis restoration guide. Hash decoded app and FPGA independently.
 bool NewModel{get{return Actual==Product.Tundra||Actual==Product.Vive2018||Actual==Product.Wand||Actual==Product.Etee;}}
 bool PersonalOnly{get{return Actual==Product.Wand||Actual==Product.Etee;}}
 bool CanFetchStock{get{return Actual==Product.Tundra||Actual==Product.Vive2018;}}
 bool stockClaim,personal,remembered;
 byte[][] reference;
 string backupBin;
 const string TundraApp="9848781AC93F7EB18E627B833816E1EAA6552F216CB835288D85F1BE1C694926";
 const string EarlierTundraApp="19A9AB7EC6C8A1C8F049D38A2FBB832E738D32C6257A470B408E4D81361E02BA";
 const string Tracker18App="82D992EEAF08DF8C3E6D215CCA1DB0AE16145324A6BA5C8483BF46EC3EBFF2F9";
 static bool KnownStock(Product product,byte[][] fw){
 string app=Hash(CheckPackage(fw[1],2)),fpga=Hash(CheckPackage(fw[0],3));
 const string shared="27AD09EEFAC5709E5676EF3C1E60C09FE62CD1DDE86A691DF27B9DA5BEBA8BFE";
 switch(product){
 case Product.IndexL:case Product.IndexR:return app=="B109FF5A51A77D432D3B21E13310B033A22BE952D14DDC2732FC01E3BF2CBDE3"&&fpga=="01EE3E2CD774A79E0610F6C962CEEFB315B1FF507E0D44C160CBAEB375A4A93F";
 case Product.Vive3:return app=="01785D2807113D2660B1A1E0872278CC48F87EE8E34C5A5A69AC88AE156EDD51"&&fpga==shared;
 case Product.Tundra:return (app==TundraApp||app==EarlierTundraApp)&&fpga==shared;
 case Product.Vive2018:return app==Tracker18App&&fpga=="D76FFCAA5771F0B4663F498715D38686594B6E677BD039C053791D9EB3683CC6";
 default:return false;}}
 static void RejectCustom(byte[][] fw){
 var fp=FpgaPayload(fw[0]);var app=CheckPackage(fw[1],2);CheckPackage(fw[0],3);
 uint crc=Crc(app,0,app.Length);
 bool custom=fp.Length>=8&&Encoding.ASCII.GetString(fp,fp.Length-8,4)=="BRLS";
 custom|=crc==0xd6c6b919u||crc==0x2df6f316u||crc==0xc62d300au||crc==0xdac45a92u||crc==0x78352118u;
 lock(known)custom|=known.ContainsKey(Key(true,(uint)app.Length,crc))||known.ContainsKey(Key(false,(uint)fp.Length,Crc(fp,0,fp.Length)));
 if(custom)throw new IOException(T("커스텀 펌웨어는 순정 복구에 사용할 수 없습니다.","Custom firmware cannot be used for stock recovery."));}
 static uint AppBuild(byte[][] fw){
 var app=CheckPackage(fw[1],2);
 var pkg=Package(Pack(app),2,app);
 return BitConverter.ToUInt32(pkg,pkg.Length-40);}
 static void CheckLayout(byte[] data){
 Verify(data);
 for(int i=0;i<9;i++){
 int p=0x7e000+i*40;if(BitConverter.ToInt32(data,p)!=1)continue;
 var name=Encoding.ASCII.GetString(data,p+4,12).TrimEnd('\0');
 if(name!="application"&&name!="ice40_image")continue;
 int off=BitConverter.ToInt32(data,p+20),size=BitConverter.ToInt32(data,p+28);
 if(name=="application"?(off!=0x12000||size!=0x32000):(off!=0x44000||size!=0x14000))
 throw new IOException(T("복구 대상의 플래시 구조가 지원 범위를 벗어납니다.","Unsupported recovery flash layout."));}}
 string DeviceKey{get{return Hash(Encoding.UTF8.GetBytes(hw.ToString("X8")+"|"+device));}}
 string Library{get{return Path.Combine(Path.GetDirectoryName(LanguageFile()),"Stock32",DeviceKey.Substring(0,24));}}
 static byte[] Entropy(string key){return Encoding.UTF8.GetBytes("Lighthouse stock v1|"+key);}
 // Only full reads from this wizard can create a device-bound receipt. Do not import arbitrary images into it.
 void RegisterRead(string path,byte[] data,byte[][] fw,uint build){
 RequireMatch();CheckLayout(data);RejectCustom(fw);
 bool pinned=KnownStock(Actual,fw);
 if(!pinned){
 if(!NewModel||!stockClaim)throw new IOException(T("공개 순정본과 일치하지 않고 순정 상태 확인도 없어 일반 백업으로만 저장했습니다.","Saved as a regular backup. No stock match or user confirmation."));
 if(build<=1||build==uint.MaxValue||build==1798393128u||AppBuild(fw)!=build)
 throw new IOException(T("백업 메인 빌드와 USB 응답의 일치를 확인하지 못했습니다.","Could not match the application build to the USB report."));
 }
 string hash=Hash(data),key=DeviceKey;
 string text=string.Join("\n",new[]{"LH32",key,hash,build.ToString(),Path.GetFullPath(path)});
 byte[] record=ProtectedData.Protect(Encoding.UTF8.GetBytes(text),Entropy(key),DataProtectionScope.CurrentUser);
 Directory.CreateDirectory(Library);
 string receipt=Path.Combine(Library,hash.Substring(0,24)+"-"+Guid.NewGuid().ToString("N").Substring(0,12)+".dat");
 SaveNew(receipt,record);
 ReadReceipt(receipt,hash);
 }
 string[] ReadReceipt(string file,string digest){
 var bytes=ProtectedData.Unprotect(LoadSmall(file),Entropy(DeviceKey),DataProtectionScope.CurrentUser);
 var fields=Encoding.UTF8.GetString(bytes).Split('\n');
 if(fields.Length!=5||fields[0]!="LH32"||fields[1]!=DeviceKey||!fields[2].StartsWith(digest,StringComparison.Ordinal))throw new InvalidDataException();
 return fields;}
 string LastBackup(){
 if(!Directory.Exists(Library))return null;
 foreach(string path in Directory.GetFiles(Library,"*.dat").OrderByDescending(File.GetLastWriteTimeUtc)){
 try{var hash=Path.GetFileName(path).Split('-')[0];var item=ReadReceipt(path,hash);
 if(File.Exists(item[4])&&Hash(LoadSmall(item[4]))==item[2])return item[4];}catch{}}
 return null;}
 bool IsOwnRead(byte[] data,byte[][] fw){
 if(!NewModel||data==null||!Directory.Exists(Library))return false;
 var hash=Hash(data);uint build=AppBuild(fw);
 if(build<=1||build==uint.MaxValue||build==1798393128u)return false;
 foreach(var file in Directory.GetFiles(Library,hash.Substring(0,24)+"-*.dat")){
 try{if(ReadReceipt(file,hash)[3]==build.ToString())return true;}catch{}}
 return false;}
 void ForgetSelection(){backupBin=null;reference=null;restorePaths=digests=null;personal=false;}
 byte[][] StockImages(bool selecting){
 RequireMatch();byte[] raw=null;byte[][] fw;
 if(backupBin!=null){raw=LoadSmall(backupBin);CheckLayout(raw);fw=ConvertBin(raw);}
 else fw=reference??Pair(restorePaths);
 RejectCustom(fw);
 bool own=!KnownStock(Actual,fw);
 if(own&&!IsOwnRead(raw,fw))throw new IOException(T("기종별 순정 파일과 일치하지 않습니다. 이 기기에서 3.2로 등록한 전체 BIN을 같은 Windows 계정에서 선택하세요.","No matching stock pair. Use a full BIN registered with 3.2 on this device and Windows account."));
 var hashes=fw.Select(Hash).Concat(new[]{raw==null?"":Hash(raw),DeviceKey,own?"own":"reference"}).ToArray();
 if(selecting){digests=hashes;personal=own;}
 else if(digests==null||!digests.SequenceEqual(hashes))throw new IOException(T("파일 또는 기기가 바뀌었습니다. 다시 선택하세요.","Device or file changed. Select the backup again."));
 return fw;}
 void ChooseFiles(string[] paths){
 ForgetSelection();
 try{
 if(paths.Length==1&&Path.GetExtension(paths[0]).Equals(".bin",StringComparison.OrdinalIgnoreCase))backupBin=paths[0];
 else if(!PersonalOnly&&paths.Length==2&&paths.All(x=>x.EndsWith(".fw",StringComparison.OrdinalIgnoreCase)))restorePaths=paths;
 else throw new IOException(T("전체 BIN 또는 지원되는 순정 FW 한 쌍을 선택하세요.","Select a full BIN or a supported pair of stock FW files."));
 StockImages(true);
 }catch{ForgetSelection();throw;}}
 void ChooseLast(){
 if(Locked)return;
 var path=LastBackup();
 if(path==null){Alert(T("이 Windows 계정에 등록된 같은 기기의 백업이 없습니다. 파일을 옮겼다면 BIN을 직접 선택하세요.","No registered backup for this device on this Windows account. If moved, select the BIN manually."));return;}
 try{ChooseFiles(new[]{path});}finally{ShowPage(2);}}
 static byte[] FetchStock(string path,string hash){
 var data=Fetch("https://raw.githubusercontent.com/"+path,524288);
 if(Hash(data)!=hash)throw new IOException(T("공개 원본의 SHA-256이 다릅니다. 복구를 중지합니다.","Stock download SHA-256 mismatch. Restore blocked."));
 return data;}
 static byte[][] PublicPair(Product p){
 if(p==Product.Vive2018){
 var data=FetchStock("ZuwaiiVR/LighthouseTrackerDumps/HEAD/2PYV200/atsamg55j19_1541806442.bin","D7B5936D7F1FD70303BFA123460C4A0A2A079C126774B40A251AC48C8D0360CD");
 CheckLayout(data);return ConvertBin(data);}
 if(p!=Product.Tundra)throw new InvalidOperationException();
 const string path="tundra-labs/HWID_check/HEAD/";
 return new[]{FetchStock(path+"ice40cm_hdk_20181219v2_26.fw","9F8286A83831F2A1DE6DE642DC25171FAC2C6829754FE695ED0D357E38D0CED1"),
 FetchStock(path+"tundra-tracker_application_1637337510.fw","06B287CB9101D0EDA1F2772E52FDF5387F4971C69E8696C96B2C9904922F7A18")};}
 async void GetStock(){
 if(Locked||!CanFetchStock)return;
 var p=Actual;var initial=device;
 networkBusy=true;lang.Enabled=body.Enabled=prev.Enabled=next.Enabled=false;ForgetSelection();
 Hint(T("공개 복구 파일을 내려받아 검증하고 있습니다.","Downloading and verifying stock firmware…"));
 try{var pair=await Task.Run(()=>PublicPair(p));
 if(Single(Devices())!=initial||Actual!=p)throw new IOException(T("기기가 변경되었습니다.","Device changed."));
 reference=pair;StockImages(true);}
 catch(Exception e){ForgetSelection();Alert(e.Message);}
 finally{networkBusy=false;body.Enabled=true;ShowPage(2);}}
 void RestorePage(){
 L(PersonalOnly?T("순정 상태에서 이 기기로 등록한 전체 BIN이 필요합니다. 같은 PC와 Windows 계정을 사용하세요.","Use this device's full stock BIN registered on this PC and Windows account."):
 T("기기에서 만든 전체 BIN 또는 이 모델의 순정 FW 파일 두 개를 선택하세요.","Use a full BIN or select both stock FW files for this model with Ctrl."),25,57,725,51,15);
 Btn(T("최근 백업 불러오기","Load last backup"),25,117,230,ChooseLast,mint);
 Btn(PersonalOnly?T("전체 BIN 선택","Select full BIN"):T("BIN / FW 선택","Select BIN / FW"),267,117,224,()=>SelectRestore(false));
 if(CanFetchStock)Btn(T("공개 순정본 받기","Get stock files"),504,117,245,GetStock);
 else if(!PersonalOnly)Btn(T("순정 보관소","Stock archive"),504,117,245,StockLink);
 Line(176);
 string path=backupBin??(reference!=null?(Actual==Product.Tundra?"Tundra Labs / HWID_check · 1637337510":"LighthouseTrackerDumps / 2PYV200 · 1541806442"):restorePaths!=null?string.Join("\r\n",restorePaths):T("선택한 파일이 없습니다.","No files selected."));
 tips.SetToolTip(L(path,25,181,724,77,14,true),path);
 string status=digests==null?T("파일을 선택하면 무결성과 복구 대상을 검사합니다.","Choose files to check integrity and device compatibility."):personal?T("같은 기기의 사용자 확인 백업입니다. 제조사 원본과 일치하는지는 확인할 수 없습니다.","Device-bound backup confirmed by you. Factory origin cannot be independently verified."):T("기종별 순정본과 일치합니다. FPGA와 메인만 복구합니다.","Stock pair matches this model. Only FPGA and main firmware will be written.");
 L(status,25,268,724,66,15,true,personal?rose:jade);next.Enabled=digests!=null;}



 const string A="aurora-1.0.0.zip", B="borealis-20261229-4b2b8f5.zip";
 const string AH="b1e7720748cbdce9e5f665eeeca511a8c1116e978a1bf7a6a0b9d3864eeb2aaf",BH="560785a333f28bd2f619fcbba9244f6c572fcad5f06d281b53a2fc6f9a52f70b";
 const string Tool="lighthouse_watchman_update.exe";
 string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads");
 string steam=Path.Combine(SteamPath(),@"steamapps\common\SteamVR");
 static string SteamPath(){try{string p=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;if(!string.IsNullOrWhiteSpace(p))return p;}catch{}return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam");}
 string exe,device;
 ToolTip tips=new ToolTip{AutoPopDelay=15000};
 System.Windows.Forms.Timer monitor=new System.Windows.Forms.Timer{Interval=1600};
 class Release {
 public string tag_name{get;set;} public bool prerelease{get;set;} public bool draft{get;set;} public Asset[] assets{get;set;}
 }
 class Asset {public string name{get;set;}public string digest{get;set;}public string browser_download_url{get;set;}public long size{get;set;}}
 class Item {public string version,hash,url,name;public long size;public bool first;}
 static string Repo(bool a){return a?"Aurora":"Borealis";}
 static string Base(bool a){return "https://github.com/Nyabsi/"+Repo(a)+"/releases/";}
 static Version Ver(string s){Version v;return Version.TryParse((s??"").TrimStart('v','V'),out v)?new Version(v.Major,v.Minor,Math.Max(0,v.Build),Math.Max(0,v.Revision)):null;}
 static List<Item> Parse(bool a,string json){
 var result=new List<Item>();
 var rows=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Release[]>(json);
 foreach(var r in rows){
 if(r.draft||r.prerelease||Ver(r.tag_name)==null||r.assets==null)continue;
 foreach(var f in r.assets){
 if(!Regex.IsMatch(f.name??"",@"^[a-zA-Z0-9_.+-]+\.zip$",RegexOptions.IgnoreCase)||f.size<=0||f.size>16000000)continue;
 if(f.browser_download_url!=Base(a)+"download/"+r.tag_name+"/"+f.name||!Regex.IsMatch(f.digest??"","^sha256:[a-fA-F0-9]{64}$"))continue;
 result.Add(new Item{first=a,name=f.name,version=r.tag_name.TrimStart('v','V'),hash=f.digest.Substring(7).ToUpperInvariant(),size=f.size,url=f.browser_download_url});}}
 var newest=rows.Where(r=>!r.draft&&!r.prerelease&&Ver(r.tag_name)!=null).OrderByDescending(r=>Ver(r.tag_name)).FirstOrDefault();
 if(newest!=null&&!result.Any(x=>Ver(x.version)==Ver(newest.tag_name)))throw new IOException(newest.tag_name+T(" 정식 ZIP 또는 공개 SHA-256 확인 필요"," requires an official ZIP with a published SHA-256 hash."));
 return result.OrderByDescending(x=>Ver(x.version)).ToList();}
 static byte[] Fetch(string url,int limit){
 for(int i=0;i<5;i++){
 Uri u=new Uri(url);
 if(u.Scheme!="https"||!u.IsDefaultPort||!new[]{"api.github.com","github.com","release-assets.githubusercontent.com","objects.githubusercontent.com","raw.githubusercontent.com"}.Contains(u.Host))throw new IOException(T("허용되지 않은 주소","Address not allowed"));
 var req=(HttpWebRequest)WebRequest.Create(u);req.AllowAutoRedirect=false;req.UserAgent="Vive3Manager/2.0";req.Timeout=req.ReadWriteTimeout=15000;req.KeepAlive=false;
 using(var res=(HttpWebResponse)req.GetResponse()){
 if((int)res.StatusCode>=300&&(int)res.StatusCode<400){url=new Uri(u,res.Headers["Location"]).AbsoluteUri;continue;}
 if(res.StatusCode!=HttpStatusCode.OK||res.ContentLength>limit)throw new IOException(T("다운로드 응답 오류","Download response error"));
 using(var src=res.GetResponseStream())using(var m=new MemoryStream()){
 var buf=new byte[65536];int n;while((n=src.Read(buf,0,buf.Length))>0){if(m.Length+n>limit)throw new IOException(T("크기 제한 초과","Size limit exceeded"));m.Write(buf,0,n);}return m.ToArray();}}}
 throw new IOException(T("다운로드 경로 오류","Invalid download path"));}
 static string Cache(bool a){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Vive3Manager",Repo(a)+".dat");}
 static List<Item> Catalog(bool a,bool online){
 string file=Cache(a);var entropy=Encoding.ASCII.GetBytes(Repo(a));
 byte[] bytes=online?Fetch("https://api.github.com/repos/Nyabsi/"+Repo(a)+"/releases?per_page=30",2000000):ProtectedData.Unprotect(File.ReadAllBytes(file),entropy,DataProtectionScope.CurrentUser);
 var list=Parse(a,Encoding.UTF8.GetString(bytes));
 if(list.Count==0)throw new IOException(T("검증 가능한 정식 ZIP 없음","No verifiable release ZIP"));
 if(online)try{Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllBytes(file,ProtectedData.Protect(bytes,entropy,DataProtectionScope.CurrentUser));}catch{}
 return list;}
 static Item Builtin(bool a){return new Item{first=a,version="1.0.0",name=a?A:B,hash=(a?AH:BH).ToUpperInvariant()};}
 static byte[] InstallerImage(byte[] fw){
 var result=new byte[fw.Length+56];fw.CopyTo(result,0);
 int p=fw.Length;
 BitConverter.GetBytes(0xc0dea1deu).CopyTo(result,p);
 BitConverter.GetBytes(3).CopyTo(result,p+4);
 BitConverter.GetBytes(p).CopyTo(result,p+8);
 BitConverter.GetBytes(Crc(fw,0,p)).CopyTo(result,p+12);
 BitConverter.GetBytes(Crc(result,p,56)).CopyTo(result,p+52);return result;}
 static void RememberImage(byte[] bytes,string label){
 var key=Key(false,(uint)bytes.Length,Crc(bytes,0,bytes.Length));string prior;
 known[key]=known.TryGetValue(key,out prior)&&prior!=label?T("미확인","Unknown"):label;}

 static byte[] Extract(Item item,byte[] bytes,Product product){
 if((item.size!=0&&item.size!=bytes.Length)||Hash(bytes)!=item.hash)throw new IOException(T("GitHub SHA-256 불일치","GitHub SHA-256 mismatch"));
 using(var zip=new ZipArchive(new MemoryStream(bytes))){
 string board=Board(product,item.first);
 string pattern=item.first?@"^aurora-"+board+@"\.fw$":@"^borealis-[a-zA-Z0-9_.-]+-"+board+@"\.fw$";
 var entries=zip.Entries.Where(e=>Regex.IsMatch(e.Name,pattern,RegexOptions.CultureInvariant|RegexOptions.IgnoreCase)).ToArray();
 if(entries.Length!=1||entries[0].Length<57||entries[0].Length>524344)throw new IOException(T("선택된 기종의 FW를 하나로 식별할 수 없습니다.","Expected exactly one matching firmware file for this device."));
 using(var src=entries[0].Open()){
 byte[] a=new byte[(int)entries[0].Length];int n=0;
 while(n<a.Length){int got=src.Read(a,n,a.Length-n);if(got==0)throw new IOException(T("FW 읽기 오류","Could not read firmware"));n+=got;}
 if(src.ReadByte()!=-1)throw new IOException(T("FW 길이 오류","Incorrect firmware length"));
 int p=n-56;var footer=a.Skip(p).ToArray();uint c=BitConverter.ToUInt32(footer,52);Array.Clear(footer,52,4);
 if(BitConverter.ToUInt32(footer,0)!=0xc0dea1deu||BitConverter.ToInt32(footer,4)!=(item.first?3:2)||BitConverter.ToInt32(footer,8)!=p||BitConverter.ToUInt32(footer,12)!=Crc(a,0,p)||c!=Crc(footer,0,56))throw new IOException(T("FW 대상 또는 CRC 오류","Incorrect firmware target or CRC"));
 var raw=item.first?a.Take(p).ToArray():Unpack(a.Take(p).ToArray());
 lock(known){verified.Add(product+item.hash);string key=Key(!item.first,(uint)raw.Length,Crc(raw,0,raw.Length));string old;string title=Repo(item.first)+" "+item.version;
 if(known.TryGetValue(key,out old)&&old!=title)known[key]=T("미확인","Unknown");else known[key]=title;if(item.first){RememberImage(a,title);RememberImage(InstallerImage(a),title);}}
 return a;}}}
 static Dictionary<string,string> known=new Dictionary<string,string>();
 static string Key(bool main,uint len,uint crc){return main+"-"+len+"-"+crc;}
 List<Item>[] catalogs={new List<Item>(),new List<Item>()};
 Item[] selected=new Item[2];
 string[] errors={"",""};
 static string SaveZip(Item item,string folder,Product product){
 var bytes=Fetch(item.url,16000000);Extract(item,bytes,product);
 Directory.CreateDirectory(folder);string dest=Path.Combine(folder,item.name);
 if(File.Exists(dest)){if(new FileInfo(dest).Length==bytes.Length&&Hash(File.ReadAllBytes(dest))==item.hash)return dest;
 dest=Path.Combine(folder,Path.GetFileNameWithoutExtension(item.name)+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+".zip");}
 using(var f=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None))f.Write(bytes,0,bytes.Length);
 return dest;}
 Item Latest(int i){return catalogs[i].FirstOrDefault();}
 async Task RefreshOne(int i){
 try{var list=await Task.Run(()=>Catalog(i==0,true));if(IsDisposed)return;catalogs[i]=list;errors[i]="";online[i]=true;}
 catch(Exception e){online[i]=false;errors[i]=e.Message;}}
 byte[] Zip(bool first){
 int i=first?0:1;string path=first?za:zb;
 if(!File.Exists(path)||new FileInfo(path).Length>16000000)throw new IOException(Repo(first)+T(" ZIP을 선택하세요."," ZIP required."));
 byte[] data=File.ReadAllBytes(path);string hash=Hash(data);
 var item=catalogs[i].Concat(new[]{Builtin(first)}).FirstOrDefault(x=>x.hash==hash);
 if(item==null)throw new IOException(Repo(first)+T(" 정식 ZIP과 일치하지 않습니다. 신버전 확인 후 다시 선택하세요."," ZIP does not match a release. Check for updates and try again."));
 var fw=Extract(item,data,Actual);
 if(InvokeRequired){if(selected[i]==null||selected[i].hash!=hash)throw new IOException(T("선택 후 ZIP이 변경됐습니다.","ZIP changed after selection."));}
 else selected[i]=item;
 return fw;}
 string Versions(){return (choice==2?"":"\nAurora "+selected[0].version)+(choice==1?"":"\nBorealis "+selected[1].version);}
 static string MainName(uint build){
 return (build==1592875850||build==1693638519||build==1632556731||build==1637337510||build==1541806442)?T("순정 빌드 일치","Stock build match"):build==1798393128?T("Borealis 1.0.0 빌드 일치","Borealis 1.0.0 build match"):T("미확인 빌드","Unknown build");}
 static string MatchMap(byte[] map,bool main){
 for(int j=0;j<9;j++){
 int off=j*40;
 if(BitConverter.ToUInt32(map,off)!=1||Encoding.ASCII.GetString(map,off+4,12).TrimEnd('\0')!=(main?"application":"ice40_image"))continue;
 uint len=BitConverter.ToUInt32(map,off+32),crc=BitConverter.ToUInt32(map,off+36);string title;lock(known)if(known.TryGetValue(Key(main,len,crc),out title))return title;
 if(main){
 if((len==190052&&crc==0x815357bbu)||(len==198068&&crc==0x26c64afdu)||(len==197780&&crc==0x8d4c7b20u))return T("순정","Stock");
 if(len==197940&&crc==0x40006924u)return T("순정","Stock");
 if((len==189472&&crc==0xd6c6b919u)||(len==177356&&crc==0x2df6f316u)||(len==184308&&crc==0xc62d300au))return "Borealis 1.0.0";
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
 static string[] Identify(byte[] r,byte[] map){
 if(r.Length<53||r[0]!=5)throw new IOException(T("USB 버전 응답 오류","Invalid USB version response"));
 uint build=BitConverter.ToUInt32(r,1);ushort rev=BitConverter.ToUInt16(r,49);
 string m=map==null||BorealisUsb(r)?MainName(build):MatchMap(map,true)+T(" (영역 정보)"," (flash info)");
 string f=map==null?T("Aurora 확인은 상세 검사","Run the FPGA check to identify Aurora"):MatchMap(map,false)+T(" (영역 정보)"," (flash info)");
 return new[]{T("메인    ","Main    ")+m+T("   ·   빌드 ","   ·   Build ")+(build==0||build==uint.MaxValue?T("미상","Unknown"):build.ToString()),
 "FPGA    "+f+T("   ·   장치 버전 ","   ·   Device revision ")+Revision(rev)};}
 class Snapshot {
 public byte[] report,map;
 public bool failed,cached;public string detailError,restoreWarning;public DateTime when;
 public string Current(int i){
 if(map!=null&&(!BorealisUsb(report)||i==0)){string label=MatchMap(map,i==1);
 if(label==T("순정","Stock"))return label;
 string prefix=Repo(i==0)+" ";
 return label.StartsWith(prefix,StringComparison.Ordinal)?label.Substring(prefix.Length):T("미확인","Unknown");}
 if(i==0){ushort rev=BitConverter.ToUInt16(report,49);return rev==0||rev==65535?T("미확인","Unknown"):T("장치 ","Revision ")+(rev>>8)+"."+(rev&255);}
 uint b=BitConverter.ToUInt32(report,1);
 return b==1798393128?"1.0.0":(b==1592875850||b==1693638519||b==1632556731||b==1637337510||b==1541806442)?T("순정","Stock"):T("미확인","Unknown");}
 }
 Snapshot current;
 bool[] online=new bool[2];
 static string CompareDevice(string installed,string latest){
 if(installed==T("순정","Stock"))return T("미설치 · 선택 사항","Optional install");
 var left=Ver(installed);var right=Ver(latest);
 if(left==null)return T("확인 필요","Check needed");
 if(right==null)return T("비교 보류","No comparison");
 return left<right?T("업데이트 필요","Update available"):left==right?T("최신 버전","Up to date"):T("기기 버전이 높음","Newer on device");}
 static HashSet<string> verified=new HashSet<string>();
 async void Resolve(Snapshot snap){
 if(snap==null||snap.map==null||refreshing||snap!=current)return;
 for(int i=0;i<2;i++){
 if((i==0&&!HasAurora(DetectProduct(Hardware(snap.report))))||!online[i]||snap.Current(i)!=T("미확인","Unknown"))continue;
 long budget=16000000;
 foreach(var a in catalogs[i].ToArray()){
 if(IsDisposed||current!=snap||busy||refreshing||snap.Current(i)!=T("미확인","Unknown"))break;
 if(a.hash==Builtin(i==0).hash||a.size>budget)continue;
 lock(known)if(verified.Contains(DetectProduct(Hardware(snap.report))+a.hash))continue;
 budget-=a.size;
 if(page==1&&(i!=0||HasAurora(Actual)))badges[i].Text=T("배포본 대조 중","Checking releases");
 try{await Task.Run(()=>Extract(a,Fetch(a.url,16000000),DetectProduct(Hardware(snap.report))));}
 catch{break;}
 }
 if(IsDisposed||current!=snap)return;
 DeviceRows();
 }}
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

 readonly Dictionary<string,Snapshot> recent=new Dictionary<string,Snapshot>(StringComparer.OrdinalIgnoreCase);
 void KeepResult(string id,Snapshot snap,bool full){
 if(full){
 if(snap.map!=null){snap.when=DateTime.Now;recent[id]=snap;}
 else recent.Remove(id);
 try{
 var dir=Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"FPGA-results")).FullName;
 File.WriteAllLines(Path.Combine(dir,"Manager-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".txt"),new[]{
 DateTime.Now.ToString("s")+" · Wizard 3.2 · "+id.Substring(id.Length-4),
 "Build "+BitConverter.ToUInt32(snap.report,1)+" HWID "+Hardware(snap.report).ToString("X8"),
 BorealisUsb(snap.report)?T("일반 USB · flash_info","Normal USB · flash_info"):T("USB 상세 모드","USB debug mode"),
 snap.map==null?T("영역 조회 실패","Flash info failed"):MatchMap(snap.map,false)+" · "+BitConverter.ToUInt32(snap.map,32)+" bytes CRC "+BitConverter.ToUInt32(snap.map,36).ToString("X8"),
 snap.detailError??"",snap.restoreWarning??""},new UTF8Encoding(true));
 }catch{}
 return;}
 Snapshot prior;
 if(recent.TryGetValue(id,out prior)&&prior.report.Skip(1).Take(4).SequenceEqual(snap.report.Skip(1).Take(4))&&Hardware(prior.report)==Hardware(snap.report)&&BitConverter.ToUInt16(prior.report,49)==BitConverter.ToUInt16(snap.report,49)){
 snap.map=prior.map;snap.when=prior.when;snap.cached=true;}
 else recent.Remove(id);}

 static Snapshot Inspect(string target,bool full){
 string sn=target.Split('\\').Last();byte[] r=ReadVersion(sn);Hardware(r); var simple=new Snapshot{report=r};if(!full&&!BorealisUsb(r))return simple;
 if(BorealisUsb(r)){
 try{ClosedVR();if(Single(Devices())!=target)throw new IOException(T("연결 변경","Connection changed"));simple.map=NormalMap(sn,message=>{});}
 catch(Exception e){simple.failed=true;simple.detailError=e.Message;}
 return simple;}
 bool changed=false;
 try{
 ClosedVR();if(Single(Devices())!=target)throw new IOException();
 if(Paths(3).Length==0){using(var h=OpenHid(0,sn,5)){changed=true;Command(h,0x12);}}
 using(var mem=OpenHid(3,sn,48)){
 var map=new byte[360];
 for(int p=0;p<map.Length;p+=48){
 int size=Math.Min(48,map.Length-p);var data=Block(mem,0x7e000+p,size);
 if(!data.SequenceEqual(Block(mem,0x7e000+p,size)))throw new IOException();
 data.CopyTo(map,p);}
 simple.map=map;return simple;}}
 catch(Exception ex){simple.failed=true;simple.detailError=ex.Message;return simple;}
 finally{if(changed)try{ReturnToNormal(target,sn);}catch(Exception e){simple.restoreWarning=e.Message;}}}
 // A USB re-enumeration must never authorize a second automatic debug cycle.
 static bool StableNormal(ref int stable,bool same,bool primary,bool debug){
 stable=same&&primary&&!debug?stable+1:0;return stable>=8;}
 static void ReturnToNormal(string target,string sn){
 using(var h=OpenHid(0,sn,8))Command(h,0x16);
 Thread.Sleep(700);
 int stable=0;
 for(int i=0;i<64;i++){
 Thread.Sleep(250);
 try{
 var ids=Devices();
 if(StableNormal(ref stable,ids.Length==1&&ids[0]==target,Paths(0).Length>0,Paths(3).Length!=0)){
 using(var h=OpenHid(0,sn,1,true))return;}
 }catch{stable=0;}}
 throw new IOException(T("일반 USB 연결 복귀를 확인하지 못했습니다. 자동 재검사를 중단했습니다. 케이블을 다시 연결한 뒤 기본 조회를 확인하세요.","Normal USB mode could not be confirmed. Automatic retries stopped. Reconnect the cable and scan again."));}
 byte[][] Images(){GuardInstall();if(choice==3)return Recovery();return new[]{choice==2?null:Zip(true),choice==1?null:Zip(false)};}
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_ID_List_SizeW(out int n,string f,int flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_ID_ListW(string f,[Out]char[] buf,int len,int flags);
 static string[] Devices(){
 int n;if(CM_Get_Device_ID_List_SizeW(out n,"USB",257)!=0)throw new Exception(T("USB 목록 조회 실패","Could not enumerate USB devices."));
 char[] c=new char[n];if(CM_Get_Device_ID_ListW("USB",c,n,257)!=0)throw new Exception(T("USB 변경 중입니다. 다시 찾기를 누르세요.","USB devices changed. Scan again."));
 return new string(c).ToUpperInvariant().Split('\0').Where(x=>(x.StartsWith(@"USB\VID_28DE&")||x.StartsWith(@"USB\VID_0BB4&"))&&!x.Split('\\')[1].Contains("&MI_")).ToArray();}
 static string Single(string[] ids){
 if(ids.Length!=1||!ids[0].StartsWith(@"USB\VID_28DE&PID_2300\"))throw new Exception(T("USB 확인 필요  ·  Valve / HTC 장치 ","Check USB · Valve / HTC devices detected: ")+ids.Length+T("개 감지"," total"));
 return ids[0];}
 static void ClosedVR(){foreach(string n in new[]{"vrserver","vrmonitor","vrcompositor","lighthouse_watchman_update"})if(Process.GetProcessesByName(n).Length>0)throw new Exception(n+T(" 실행 중입니다. 종료 후 다시 찾기를 누르세요."," is running. Close it and scan again."));}
 void CheckTool(){exe=Path.GetFullPath(Path.Combine(steam,@"tools\lighthouse\bin\win32",Tool));if(!File.Exists(exe))throw new Exception(T("SteamVR 업데이트 도구를 찾지 못했습니다.","SteamVR updater not found."));ClosedVR();}
 void Note(string t){Invoke(new Action(()=>log.AppendText(t+"\r\n")));}
 static void Validate(int code,string msg,bool flash){
 if(code!=0|| (flash&&msg.IndexOf("Successfully updated firmware",StringComparison.OrdinalIgnoreCase)<0))throw new Exception(T("성공 확인 실패 (종료 코드 ","Could not verify success (exit code ")+code+T("). 다음 단계는 실행하지 않았습니다.","). The next step was skipped."));}
 void Run(string args,bool flash){
 ClosedVR();
 using(var p=new Process()){p.StartInfo=new ProcessStartInfo(exe,args){WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true};
 p.Start();p.StandardInput.Close();var a=p.StandardOutput.ReadToEndAsync();var b=p.StandardError.ReadToEndAsync();p.WaitForExit();string output=a.Result+"\r\n"+b.Result;Note(output);Validate(p.ExitCode,output,flash);}
 }
 void WaitDevice(bool boot){
 for(int j=0;j<30;j++){Thread.Sleep(1000);var ids=Devices();if(ids.Length>1)throw new Exception(T("다른 USB 장치 감지","Another USB device detected"));
 if(ids.Length==1&&(boot?ids[0]==device.Replace("PID_2300","PID_2301"):ids[0]==device))return;}
 throw new Exception(T("USB 모드 전환을 확인하지 못했습니다. 장치와 로그를 확인하세요.","USB mode change could not be confirmed. Check the device and log."));}
 void Step(int i,string t){Invoke(new Action(()=>{stage.Text=i+" / "+bar.Maximum+"    "+t;bar.Value=i-1;log.AppendText(stage.Text+"\r\n");}));}
 void Flash(){
 ConfirmDevice(device);var img=Images();CheckTool();string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Vive3-"+Guid.NewGuid().ToString("N"))).FullName;
 int count=0;for(int i=0;i<2;i++){if(img[i]==null)continue;
 string name=choice==3?(i==0?T("복구 FPGA","Restore FPGA"):T("복구 메인","Restore main")):i==0?"Aurora FPGA":T("Borealis 메인","Borealis main");string path=Path.Combine(dir,i+".fw");File.WriteAllBytes(path,img[i]);
 using(var hold=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
 if(!File.ReadAllBytes(path).SequenceEqual(img[i])||Single(Devices())!=device)throw new Exception(T("파일 또는 기기가 변경되었습니다.","File or device changed."));
 ConfirmDevice(device);Step(++count,name+T(" 부트로더 진입"," · entering bootloader"));Run("-bw3",false);Thread.Sleep(2000);WaitDevice(true);
 Step(++count,name+T(" 기록 및 재연결 확인"," · writing and checking reconnection"));var bootIds=Devices();if(bootIds.Length!=1||bootIds[0]!=device.Replace("PID_2300","PID_2301"))throw new IOException(T("부트로더 기기가 변경되었습니다.","Bootloader device changed."));
 Run("-mw3 --via-bootloader --force-update --target="+(i==0?"ice40":"application")+" \""+path+"\"",true);
 Thread.Sleep(2500);WaitDevice(false);}
 File.Delete(path);}
 Directory.Delete(dir);}
 string[] restorePaths;
 string[] digests;
 static string Hash(byte[] a){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(a)).Replace("-","");}
 static uint Adler(byte[] a){uint x=1,y=0;foreach(byte v in a){x=(x+v)%65521;y=(y+x)%65521;}return y<<16|x;}
 static byte[] Pack(byte[] a){
 using(var m=new MemoryStream()){
 m.WriteByte(120);m.WriteByte(218);
 using(var z=new DeflateStream(m,CompressionLevel.Optimal,true))z.Write(a,0,a.Length);
 uint sum=Adler(a);for(int i=24;i>=0;i-=8)m.WriteByte((byte)(sum>>i));return m.ToArray();}}
 static byte[] Unpack(byte[] a){
 if(a.Length<8||a[0]!=120||(a[1]&32)!=0||(256*a[0]+a[1])%31!=0)throw new IOException(T("zlib 헤더 오류","Invalid zlib header"));
 using(var z=new DeflateStream(new MemoryStream(a,2,a.Length-6),CompressionMode.Decompress))
 using(var m=new MemoryStream()){
 byte[] buf=new byte[8192];int n;while((n=z.Read(buf,0,buf.Length))>0){m.Write(buf,0,n);if(m.Length>524288)throw new IOException(T("압축 해제 크기 초과","Decompressed size limit exceeded"));}
 byte[] raw=m.ToArray();if(raw.Length==0||Adler(raw)!=BitConverter.ToUInt32(a.Reverse().Take(4).ToArray(),0))throw new IOException(T("압축 데이터 검증 실패","Compressed data verification failed"));return raw;}}
 static byte[] Package(byte[] payload,int target,byte[] app){
 byte[] f=new byte[56];BitConverter.GetBytes(0xc0dea1deu).CopyTo(f,0);BitConverter.GetBytes(target).CopyTo(f,4);BitConverter.GetBytes(payload.Length).CopyTo(f,8);BitConverter.GetBytes(Crc(payload,0,payload.Length)).CopyTo(f,12);
 Encoding.ASCII.GetBytes("Unknown").CopyTo(f,20);
 if(target==2){
 var m=System.Text.RegularExpressions.Regex.Match(Encoding.GetEncoding(28591).GetString(app),@"(?s)(?=[!-~]{1,11}\x00+\d{4}-).{12}\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\x00.{4}Application\x00");
 if(m.Success){Array.Copy(app,m.Index+32,f,16,4);Array.Copy(app,m.Index+12,f,20,20);Array.Copy(app,m.Index,f,40,12);}
 else{f[16]=1;Encoding.ASCII.GetBytes("repacked").CopyTo(f,40);}}
 else Encoding.ASCII.GetBytes("Unknown").CopyTo(f,40);
 BitConverter.GetBytes(Crc(f,0,56)).CopyTo(f,52);return payload.Concat(f).ToArray();}
 static byte[] CheckPackage(byte[] a,int type){
 int p=a.Length-56;if(p<=0||p>524288)throw new IOException(T("FW 크기 오류","Invalid firmware size"));
 var f=a.Skip(p).ToArray();uint own=BitConverter.ToUInt32(f,52);Array.Clear(f,52,4);
 if(BitConverter.ToUInt32(f,0)!=0xc0dea1deu||BitConverter.ToInt32(f,4)!=type||BitConverter.ToInt32(f,8)!=p||BitConverter.ToUInt32(f,12)!=Crc(a,0,p)||Crc(f,0,56)!=own)throw new IOException(T("FW 대상, 길이 또는 CRC 오류","Invalid firmware target, length or CRC"));
 return type==3?DecodeFpga(a.Take(p).ToArray()):Unpack(a.Take(p).ToArray());}
 static byte[][] ConvertBin(byte[] a){
 Verify(a);var raw=new byte[2][];int[] offsets=new int[2];byte[] pad=null;
 for(int i=0;i<9;i++){int p=0x7e000+40*i;if(BitConverter.ToInt32(a,p)!=1)continue;
 string name=Encoding.ASCII.GetString(a,p+4,12).TrimEnd('\0');int j=name=="application"?1:name=="ice40_image"?0:-1;
 if(j<0&&name!="scratchpad")continue;
 int off=BitConverter.ToInt32(a,p+20),len=BitConverter.ToInt32(a,p+(j<0?28:32));
 if(off<0||len<0||off>0x7e000-len)throw new IOException(T("플래시 영역 범위 오류","Invalid flash region bounds"));
 if(j<0){pad=a.Skip(off).Take(len).ToArray();continue;}
 if(raw[j]!=null)throw new IOException(T("중복된 플래시 영역","Duplicate flash region"));
 offsets[j]=off;raw[j]=a.Skip(off).Take(len).ToArray();}
 if(offsets[0]<offsets[1]+raw[1].Length&&offsets[1]<offsets[0]+raw[0].Length)throw new IOException(T("플래시 영역 겹침","Overlapping flash regions"));
 var result=new[]{FpgaPackage(raw[0]),Package(Pack(raw[1]),2,raw[1])};
 if(pad!=null)for(int p=1;p+56<=pad.Length;p++){
 if(BitConverter.ToUInt32(pad,p)!=0xc0dea1deu||BitConverter.ToInt32(pad,p+8)!=p)continue;
 int t=BitConverter.ToInt32(pad,p+4);if(t!=2&&t!=3)continue;
 var candidate=pad.Take(p+56).ToArray();
 try{var bytes=CheckPackage(candidate,t);if(t==2&&bytes.SequenceEqual(raw[1]))result[1]=candidate;if(t==3&&pad.Take(p).SequenceEqual(raw[0]))result[0]=candidate;}catch(IOException){}catch(InvalidDataException){}break;}
 if(!CheckPackage(result[0],3).SequenceEqual(DecodeFpga(raw[0]))||!CheckPackage(result[1],2).SequenceEqual(raw[1]))throw new IOException(T("변환 전후 내용 불일치","Converted data does not match the input"));return result;}
 static byte[] LoadSmall(string path){
 if(new FileInfo(path).Length>524344)throw new IOException(T("파일 크기 초과","File too large"));return File.ReadAllBytes(path);}
 static byte[][] Pair(string[] paths){
 if(paths==null||paths.Length!=2)throw new IOException(T("복구할 FPGA와 메인 FW를 선택하세요.","Select the FPGA and main files to restore."));
 var pair=new byte[2][];
 foreach(string path in paths){var a=LoadSmall(path);if(a.Length<57)throw new IOException(T("FW 크기 오류","Invalid firmware size"));
 int t=BitConverter.ToInt32(a,a.Length-52);
 if((t!=2&&t!=3)||pair[3-t]!=null)throw new IOException(T("FPGA 한 개와 메인 한 개가 필요합니다.","Select one FPGA and one main firmware file."));
 if(Hash(a.Take(a.Length-56).ToArray())=="99DA308ADDD0054298D23858DA9A79D10339D8B18E9F4BACADF80929CAF486AE")throw new IOException(T("Aurora 1.0.0은 순정 복구에 사용할 수 없습니다.","Aurora 1.0.0 cannot be used for stock recovery."));
 string h=Hash(CheckPackage(a,t));
 var plain=CheckPackage(a,t);lock(known)if(known.ContainsKey(Key(t==2,t==2?(uint)plain.Length:(uint)(a.Length-56),t==2?Crc(plain,0,plain.Length):Crc(a,0,a.Length-56))))throw new IOException(T("커스텀 펌웨어는 순정 복구에 사용할 수 없습니다.","Custom firmware cannot be used for stock recovery."));if(h=="08A9D7FC7D0F80A117D52118981B07357A9AE70C922FF5AE901262364DD14026"||h=="5BF22120E52E48A3A5B836039E3E05871B18DB1A7A9DC87F414C95B079FD283C")throw new IOException(T("Aurora 또는 Borealis 1.0.0이 포함되어 있어 순정 복구를 차단했습니다.","Restore blocked. Files include Aurora or Borealis 1.0.0."));
 pair[3-t]=a;}return pair;}
 byte[][] Recovery(){return StockImages(false);}
 volatile bool stop;
 void HelpUsb(){
 using(var f=new Form{Text=T("PC 연결 안내  |  트래커와 컨트롤러","USB help  |  Trackers and controllers"),ClientSize=new Size(615,500),Font=Font,BackColor=paper,ForeColor=ink,StartPosition=FormStartPosition.CenterParent}){
 var t=new TextBox{Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=paper,ForeColor=ink,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill};
 var b=new Button{Text=T("USB 상태 새로 고침","Refresh USB status"),Dock=DockStyle.Bottom,Height=42};
 f.Padding=new Padding(18);f.Controls.Add(t);f.Controls.Add(b);
 b.Click+=(s,e)=>{
 string status;
 try{var list=Devices();status=list.Length==0?T("Valve / HTC USB 장치가 없습니다.","No Valve / HTC USB devices detected."):string.Join("\r\n",list.Select(x=>x.Split('\\')[1]+"    "+(x.Contains("PID_2300")?T("일반 모드 후보","Possible normal mode"):x.Contains("PID_2301")?T("부트로더 후보","Possible bootloader"):T("기타 장치","Other device"))));}catch(Exception ex){status=ex.Message;}
 t.Text=(T("현재 Windows USB 상태  ·  모델은 기기 라벨로 확인하세요.\n","Windows USB status · Check the model on the device label.\n")+status+T(@"

01   유선 인식 및 백업 준비
SteamVR을 종료하고 헤드셋, 동글, 다른 VR 장치의 USB를 빼세요.
한 대만 PC 본체에 직접 연결하세요. 트래커 3.0은 USB-C, 컨트롤러는
모델에 맞는 데이터 케이블을 사용하세요. 충전만 되는 선은 안 됩니다.
전원이 꺼져 있으면 전원 또는 시스템 버튼을 눌러 보세요.
Windows 연결음이 난 뒤 아래 버튼을 누르고, 메인 창에서 다시 찾기를 누르세요.

02   인식되지 않을 때
허브를 빼고 다른 USB 포트와 데이터 케이블을 사용하세요.
장치 관리자에서 연결 전후 HID 및 USB 목록이 바뀌는지 확인하세요.
충전 표시만으로 데이터 연결을 확인할 수 없습니다.

03   평소 무선 사용
작업 완료 후 헤드셋 또는 동글을 연결하고 SteamVR을 실행하세요.
메뉴 → 장치 → 컨트롤러 페어링에서 모델별 안내를 따르세요.
무선 페어링은 USB 백업이나 설치에 필요하지 않습니다.

Index 컨트롤러는 USB-C로 한쪽씩 연결하세요. 좌우와 기종은 자동으로 확인합니다.
목록에는 Valve / HTC USB 장치만 표시되며 모델을 보증하지 않습니다.","\n\n01   Connect one device\nClose SteamVR and other VR tools. Unplug all dongles, headsets and other VR devices. Connect one tracker or one controller to a USB port on your PC using a data cable. A charging-only cable will not work.\nIf needed, press the power or system button. Wait for Windows to detect the device, refresh the list below, then select Scan again in the wizard.\n\n02   Troubleshooting\nTry a different port and cable without a hub. Watch the USB and HID lists in Device Manager as you plug in the device. A charging light alone does not confirm a data connection.\n\n03   Wireless use\nAfter the operation, reconnect your headset or dongle, launch SteamVR and follow Devices > Pair Controller. Wireless pairing is not required for USB backup or installation.\n\nConnect one Index controller at a time. USB IDs alone do not identify a model.")).Replace("\r\n","\n").Replace("\n","\r\n");};
 b.PerformClick();f.Shown+=(s,e)=>b.PerformClick();f.ShowDialog(this);}
 }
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
 if(denied)throw new UnauthorizedAccessException(T("USB 접근 거부 (Windows 오류 5). 다른 VR 도구를 닫고 다시 찾기를 누르세요.","USB access denied (Windows error 5). Close other VR tools and scan again."));
 throw new IOException(T("동일한 시리얼의 USB 인터페이스 ","USB interface for this serial number: ")+num+T("을 열지 못했습니다. 구형 펌웨어는 USB 백업을 지원하지 않을 수 있습니다."," could not be opened. Older firmware may not support USB backup."));}
 static void Command(SafeFileHandle h,byte cmd){byte[] q=new byte[65];q[0]=cmd;q[1]=1;HidD_SetFeature(h,q,q.Length);}
 static byte[] Block(SafeFileHandle h,int offset,int length){
 var req=new byte[64];req[0]=0x75;req[1]=165;req[2]=16;req[3]=12;req[4]=1;req[7]=(byte)length;
 int address=0x400000+offset;BitConverter.GetBytes(address).CopyTo(req,8);BitConverter.GetBytes(0x7DB6).CopyTo(req,12);
 for(int attempt=0;attempt<6;attempt++){
 if(HidD_SetFeature(h,req,64))for(int i=0;i<60;i++){
 var r=new byte[64];r[0]=0x75;
 if(HidD_GetFeature(h,r,64)&&r[1]==165&&r[2]==16&&(r[7]&128)!=0&&BitConverter.ToInt32(r,8)==address)return r.Skip(16).Take(length).ToArray();
 Thread.Sleep(4);}Thread.Sleep(100);}
 throw new IOException(T("USB 읽기 실패 · 이 펌웨어에서 백업을 지원하지 않거나 연결이 끊겼습니다.","USB read failed. This firmware may not support backup."));}
 static uint Crc(byte[] data,int pos,int len){
 uint crc=uint.MaxValue;for(int i=pos;i<pos+len;i++){crc^=data[i];for(int j=0;j<8;j++)crc=(crc>>1)^((crc&1)==1?0xedb88320u:0u);}return ~crc;}
 static void Verify(byte[] data){
 if(data.Length!=524288)throw new IOException(T("백업 크기 오류","Invalid backup size"));
 foreach(string name in new[]{"application","ice40_image"}){
 bool valid=false;
 for(int i=0;i<9;i++){int p=0x7e000+40*i;
 if(BitConverter.ToInt32(data,p)!=1||Encoding.ASCII.GetString(data,p+4,12).TrimEnd('\0')!=name)continue;
 int off=BitConverter.ToInt32(data,p+20),size=BitConverter.ToInt32(data,p+28),used=BitConverter.ToInt32(data,p+32);
 valid=off>=0&&used>0&&used<=size&&off<=data.Length-size&&Crc(data,off,used)==BitConverter.ToUInt32(data,p+36);break;}
 if(!valid)throw new IOException(name+T(" 영역 CRC 또는 구조 오류. 복구용으로 사용하지 마세요."," region CRC or layout error. Do not use for recovery."));}}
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
 if(error==5)throw new UnauthorizedAccessException(T("실시간 USB 조회 거부 (5) · Windows에서 직접 실행 후 다시 찾기를 누르세요.","USB access denied (5). Run the app directly in Windows and scan again."));
 throw new IOException(T("USB 버전 조회 실패 · Windows 오류 ","USB version query failed · Windows error ")+error);}

 static byte[] FpgaPayload(byte[] image){
 int n=image.Length;
 while(n>=57&&BitConverter.ToUInt32(image,n-56)==0xc0dea1deu){
 int p=n-56;var f=image.Skip(p).Take(56).ToArray();uint check=BitConverter.ToUInt32(f,52);Array.Clear(f,52,4);
 if(BitConverter.ToUInt32(f,4)!=3||BitConverter.ToInt32(f,8)!=p||Crc(image,0,p)!=BitConverter.ToUInt32(f,12)||Crc(f,0,56)!=check)throw new IOException(T("FPGA 패키지 헤더 손상","Invalid FPGA package header"));
 n=p;}
 return image.Take(n).ToArray();}
 static byte[] DecodeFpga(byte[] payload){
 var data=FpgaPayload(payload);int n=data.Length;
 if(n>8&&Encoding.ASCII.GetString(data,n-8,4)=="BRLS")n-=8;
 return Unpack(data.Take(n).ToArray());}
 static byte[] FpgaPackage(byte[] data){
 var body=FpgaPayload(data);
 var fw=body.Length==data.Length?Package(body,3,null):data.Take(body.Length+56).ToArray();
 if(!CheckPackage(fw,3).SequenceEqual(DecodeFpga(data)))throw new IOException(T("FPGA 검증 실패","FPGA verification failed"));return fw;}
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
 static byte[] CheckedFpga(byte[] map,byte[] image){
 var region=FpgaRegion(map);
 if(image.Length!=region[1]||Crc(image,0,image.Length)!=unchecked((uint)region[2]))throw new IOException(T("FPGA CRC 불일치","FPGA CRC mismatch"));
 return FpgaPackage(image);}
 static void SaveNew(string file,byte[] data){
 using(var f=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(data,0,data.Length);f.Flush(true);}
 if(!File.ReadAllBytes(file).SequenceEqual(data))throw new IOException(T("저장 파일 대조 실패","Saved file verification failed"));}
 byte[] ReadTwice(SafeFileHandle h,int offset,int count,bool progress){
 byte[] result=new byte[count];int last=-1;
 for(int p=0;p<count;p+=48){
 if(stop)throw new OperationCanceledException(T("백업을 취소했습니다.","Backup canceled."));
 int len=Math.Min(48,count-p);
 byte[] one=Block(h,offset+p,len);
 if(!one.SequenceEqual(Block(h,offset+p,len)))throw new IOException(T("반복 읽기 결과 불일치","Repeated reads did not match."));
 one.CopyTo(result,p);
 int percent=100*(p+len)/count;
 if(progress&&percent!=last){last=percent;Invoke(new Action(()=>{bar.Value=percent;stage.Text=T("USB 백업 중   ","USB backup   ")+percent+T("%   ·   케이블을 유지하세요.","%   ·   Keep the cable connected.");}));}}
 return result;}
 void Dump(string file,string target,bool fpgaOnly){
 ClosedVR();ConfirmDevice(target);remembered=false;
 uint captured=BitConverter.ToUInt32(current.report,1);
 string sn=target.Split('\\').Last();byte[] data,map=null;bool switched=false;
 try{
 if(Paths(3).Length==0)using(var main=OpenHid(0,sn,8)){switched=true;Command(main,0x12);}
 using(var mem=OpenHid(3,sn,72)){
 if(fpgaOnly){
 map=ReadTwice(mem,0x7e000,360,false);int[] r=FpgaRegion(map);
 data=ReadTwice(mem,r[0],r[1],true);}
 else data=ReadTwice(mem,0,524288,true);}}
 finally{if(switched)try{ReturnToNormal(target,sn);}catch(Exception e){Note(e.Message);}}
 if(stop)throw new OperationCanceledException(T("백업을 취소했습니다.","Backup canceled."));
 if(fpgaOnly){SaveNew(file,CheckedFpga(map,data));Note(T("FPGA 백업 및 CRC 검증 완료\r\n","FPGA backup saved and CRC verified\r\n")+file);return;}
 Verify(data);SaveNew(file,data);Note(T("전체 BIN 저장 및 CRC 검증 완료\r\n","Full BIN saved and CRC verified\r\n")+file);
 string dir=Path.Combine(Path.GetDirectoryName(file),Path.GetFileNameWithoutExtension(file)+"-FW-"+Guid.NewGuid().ToString("N").Substring(0,6));
 try{var fw=ConvertBin(data);Directory.CreateDirectory(dir);SaveNew(Path.Combine(dir,"fpga.fw"),fw[0]);SaveNew(Path.Combine(dir,"application.fw"),fw[1]);Note(T("FPGA와 메인 FW 저장 완료\r\n","FPGA and main files saved\r\n")+dir);
 try{
 ConfirmDevice(target);
 var fresh=ReadVersion(sn);
 if(Hardware(fresh)!=hw||BitConverter.ToUInt32(fresh,1)!=captured)throw new IOException(T("백업 후 기기나 빌드가 변경되었습니다.","Device or build changed after backup."));
 RegisterRead(file,data,fw,captured);remembered=true;
 Note(KnownStock(Actual,fw)?T("공개 순정본 일치 · 최근 백업에 등록했습니다.","Stock pair verified and saved in recent backups."):T("사용자 확인 백업 등록 완료 · 같은 PC와 Windows 계정에서만 복구하세요.","Personal backup registered. Use this PC and Windows account for recovery."));
 }catch(Exception e){Note(T("복구 등록 안 됨 · ","Recovery registration failed · ")+e.Message);}
 }
 catch(Exception ex){throw new IOException(T("전체 BIN 저장 완료 · 별도 FW 생성 실패 · ","Full BIN saved · separate firmware files could not be created · ")+ex.Message);}}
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
 static Bitmap DeviceArt(){
 string[] rows={
 "          ######          ",
 "         #hhhhhx#         ",
 "        #hhxxxxxx#        ",
 "        #xxxooxxx#        ",
 "        #xxxooxxx#        ",
 "        #xxxxxxdd#        ",
 "      ###dxdddddd###      ",
 "    ##hhh########hhh##    ",
 "   #hhxxddxxxxxxddxxhh#   ",
 "  #hxoodxxhhhhhxxxdooxd#  ",
 " #hxxoodxhxxmmxxhxd ooxd# ",
 " #hxxxdxhxxxxxxxxhxdxxdd# ",
 " #hxdddxhxx####xxhxddddd# ",
 " #hxdxxdxhx####xhxdxxxdd# ",
 "  ##xxoddxhhhhhhxddoxx##  ",
 "   #hxooxdxxxxxxdxooxd#   ",
 "   #hxxxdd######ddxxxd#   ",
 "    #ddd##      ##ddd#    ",
 "     ###          ###     "};
 var b=new Bitmap(160,132);using(var g=Graphics.FromImage(b)){
 Rect(g,"C3B6F0",22,113,116,6);Rect(g,"D7CBF9",32,119,96,3);
 for(int j=0;j<rows.Length;j++)for(int i=0;i<rows[j].Length;i++){char c=rows[j][i];if(c!=' ')Rect(g,c=='#'?"211D42":c=='h'?"9C97CB":c=='x'?"59578B":c=='d'?"3B3468":c=='m'?"53FFC7":"221F44",15+5*i,14+5*j,5,5);}
 foreach(Point p in new[]{new Point(27,31),new Point(137,15),new Point(148,96)}){Rect(g,"9474D3",p.X,p.Y-5,3,13);Rect(g,"9474D3",p.X-5,p.Y,13,3);Rect(g,"FFF8DF",p.X,p.Y,3,3);}
 }return b;}
 sealed class PixelButton:Button{
 public string badge;public Color face;bool hover,press;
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
 if(badge!=null){Fill(g,ink,d+12,d+9,56,h-18);TextRenderer.DrawText(g,badge,Font,new Rectangle(d+12,d+9,56,h-18),mint,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);}
 TextRenderer.DrawText(g,Text,Font,badge==null?new Rectangle(d,d,w,h):new Rectangle(d+73,d,w-77,h),Enabled?ink:C("776F8A"),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
 if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(d+5,d+5,w-10,h-10));}}
 sealed class Box:Panel{
 public Color rim=ink;
 public Box(){DoubleBuffered=true;}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);using(var p=new Pen(rim,2))e.Graphics.DrawRectangle(p,1,1,Width-2,Height-2);}}
 sealed class Meter:Control{
 public int Maximum=100;int pos;
 public int Value{get{return pos;}set{pos=value;Invalidate();}}
 protected override void OnPaint(PaintEventArgs e){
 Fill(e.Graphics,ink,0,0,Width,Height);
 for(int i=0;i<40;i++)Fill(e.Graphics,i*Maximum<pos*40?mint:C("645B89"),3+i*18,3,15,Height-6);}}
 string za,zb,seen="",destination="",message="",checkedInput="";
 int page=0,choice,job;
 bool busy,checking,refreshing,ok,networkBusy,working;
 Box body;
 Panel rail;
 Label connection,subline,stage,footer;
 PixelButton next,prev;
 Meter bar;
 TextBox log;
 CheckBox agree;
 readonly Bitmap banner=Sky(),art=DeviceArt();
 readonly HashSet<string> attempted=new HashSet<string>();
 string[] jobs{get{return new[]{T("펌웨어 설치","Install firmware"),T("기기 백업","Back up device"),T("순정 복구","Restore stock")};}}
 string[] modes{get{return new[]{"Aurora + Borealis",T("Aurora만","Aurora only"),T("Borealis만","Borealis only"),T("순정 복구","Restore stock")};}}
 readonly Dictionary<string,Font> fontSet=new Dictionary<string,Font>();
 Font F(int px,bool bold=false,bool mono=false){
 string k=px+"-"+bold+"-"+mono;if(!fontSet.ContainsKey(k))fontSet[k]=new Font(mono?"Consolas":"Malgun Gothic",px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);return fontSet[k];}
 T Put<T>(Control host,T c,int x,int y,int w,int h)where T:Control{c.SetBounds(x,y,w,h);host.Controls.Add(c);return c;}
 Label Txt(Control host,string s,int x,int y,int w,int h,int size=15,bool bold=false,Color? color=null,bool center=false,bool mono=false){
 return Put(host,new Label{BackColor=Color.Transparent,Text=s,UseMnemonic=false,AutoEllipsis=true,ForeColor=color??ink,Font=F(size,bold,mono),TextAlign=center?ContentAlignment.MiddleCenter:ContentAlignment.MiddleLeft},x,y,w,h);}
 Label L(string s,int x,int y,int w,int h,int size=15,bool bold=false,Color? color=null){return Txt(body,s,x,y,w,h,size,bold,color);}
 PixelButton MakeButton(Control parent,string s,int x,int y,int w,int h,Action a,Color? color=null,int size=15){
 var b=Put(parent,new PixelButton{Text=s,Font=F(size,true),face=color??lav,BackColor=parent.BackColor},x,y,w,h);
 b.Click+=(o,e)=>{try{a();}catch(Exception ex){Alert(ex.Message);}};return b;}
 PixelButton Btn(string s,int x,int y,int w,Action a,Color? color=null){return MakeButton(body,s,x,y,w,43,a,color);}
 void Alert(string s){MessageBox.Show(this,s,T("LIGHTHOUSE  /  안내","LIGHTHOUSE  /  Information"),MessageBoxButtons.OK,MessageBoxIcon.Information);}
 bool Ask(string s){return MessageBox.Show(this,s,T("LIGHTHOUSE  /  확인","LIGHTHOUSE  /  Confirm"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
 void Clear(Control p){while(p.Controls.Count>0)p.Controls[0].Dispose();}
 void Line(int y){Put(body,new Panel{BackColor=C("DED7D8")},24,y,724,2);}
 void Head(string s){L(s,24,14,730,38,24,true);}
 void Hint(string s,bool warn=false){footer.Text=s;footer.ForeColor=warn?C("FFC697"):C("E4DDFF");tips.SetToolTip(footer,s);}
 string Serial{get{return (device??"").Split('\\').Last();}}
 string Friendly{get{return Model(hw)+"   /   "+Serial;}}
 bool IsBackup{get{return job==1;}}
 bool IsRestore{get{return job==2;}}
 bool OnlyFpga;
 bool Locked{get{return busy||checking||networkBusy;}}
 protected override void OnPaintBackground(PaintEventArgs e){
 base.OnPaintBackground(e);
 // Keep the shadow behind the page without creating a window that intercepts clicks.
 if(body==null||body.IsDisposed)return;
 var shadow=body.Bounds;
 shadow.Offset(7,7);
 using(var brush=new SolidBrush(C("100F28")))e.Graphics.FillRectangle(brush,shadow);
 }
 Wizard(){
 AutoScaleMode=AutoScaleMode.None;Font=F(15);Text=TitleText;DoubleBuffered=true;Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 ClientSize=new Size(832,672);BackColor=ink;ForeColor=ink;StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;AutoScroll=true;
 var sky=Put(this,new PictureBox{Image=banner},0,0,832,140);
 Txt(sky,"TRACKERS  /  CONTROLLERS",32,78,333,29,16,true,mint,false,true);
 Txt(sky,"FIRMWARE  WIZARD    /    V.3.2",32,106,320,20,13,true,paper,false,true);
 lang=MakeButton(sky,English?"한국어":"English",716,10,105,39,SwitchLanguage,paper,15);
 rail=Put(this,new Panel{BackColor=ink},24,153,784,48);
 body=Put(this,new Box{BackColor=paper,rim=C("C9BAE2")},26,210,774,363);
 prev=MakeButton(this,T("이전","Back"),26,604,132,48,Back,lav);
 footer=Txt(this,"",174,584,432,78,14,false,paper,true);
 next=MakeButton(this,T("다음  ▶","Next  ▶"),624,601,182,53,Next,gold,17);
 ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
 for(int i=0;i<2;i++)try{catalogs[i]=Catalog(i==0,false);}catch{}
 za=Path.Combine(folder,A);zb=Path.Combine(folder,B);
 for(int i=0;i<2;i++){var a=Latest(i);if(a==null)continue;string path=Path.Combine(folder,a.name);if(File.Exists(path)){if(i==0)za=path;else zb=path;}}
 monitor.Tick+=(s,e)=>Detect(false,false);
 FormClosing+=(s,e)=>{if(working||checking||networkBusy)e.Cancel=true;};
 FormClosed+=(s,e)=>{monitor.Dispose();tips.Dispose();};
 Shown+=(s,e)=>{ShowPage(-1);monitor.Start();RefreshVersions();};
 }
 void Track(){
 rail.SuspendLayout();Clear(rail);
 int active=Math.Max(0,page);string[] names={page<0?T("기기 선택","Device"):T("기기 연결","Connect"),T("작업 선택","Action"),IsBackup?T("저장 위치","Save to"):T("파일 준비","Files"),T("최종 확인","Review"),working?T("진행 중","Progress"):T("결과","Result")};
 for(int i=0;i<5;i++){
 int x=i*158;var bg=i==active?mint:i<active?C("45496D"):C("37335B");
 var tile=Put(rail,new Panel{BackColor=bg},x,0,150,43);
 Txt(tile,i<active?"OK":"0"+(i+1),7,0,38,43,16,true,i==active?ink:mint,true,true);
 Txt(tile,names[i],42,0,101,43,15,true,i==active?ink:paper,true);
 }rail.ResumeLayout();}
 void ShowPage(int p){
 if(IsDisposed)return;page=p;SuspendLayout();body.SuspendLayout();Clear(body);Track();
 prev.Visible=true;prev.Text=p==0?T("연결 도움말","USB help"):p==4?T("처음으로","Start over"):T("◀   이전","◀   Back");prev.Enabled=!Locked;
 next.Text=p==3?(IsBackup?T("백업 시작","Start backup"):IsRestore?T("복구 시작","Restore"):T("설치 시작","Install")):p==4?T("닫기","Close"):T("다음  ▶","Next  ▶");next.Enabled=false;next.Visible=true;
 Hint(p==0?T("USB를 연결하면 기기 정보를 자동으로 읽습니다.","Device details load automatically over USB."):Friendly);
 lang.Enabled=!working&&!networkBusy;if(p<0)PickPage();else if(p==0)ConnectPage();else if(p==1)ChoosePage();else if(p==2)FilesPage();else if(p==3)ReviewPage();else ResultPage();
 body.ResumeLayout();ResumeLayout();}
 void ConnectPage(){
 prev.Text=T("◀  기기 선택","◀  Devices"); L(NameFor(requested)+T("  /  USB 연결","  /  Connect USB"),24,14,550,42,22,true);Btn(T("연결 도움말","USB help"),585,13,164,HelpUsb);
 var pic=Put(body,new Box{BackColor=lav,rim=C("A898D3")},25,68,199,172);
 Put(pic,new PictureBox{Image=requested==Product.Vive3?art:cable,BackColor=lav},19,8,160,132);
 Txt(pic,"USB  /  DATA",4,133,191,29,15,true,ink,true,true);
 string[] lines={T("SteamVR과 다른 VR 도구를 종료하세요.","Close SteamVR and all other VR tools."),T("헤드셋, 동글과 나머지 VR 기기의 USB를 빼세요.","Unplug headsets, dongles and other VR devices."),T("데이터 케이블로 한 대만 PC에 직접 연결하세요.","Connect one device with a USB data cable.")};
 for(int i=0;i<3;i++){var n=Txt(body,(i+1).ToString(),252,75+i*43,27,27,15,true,paper,true,true);n.BackColor=ink;
 L(lines[i],290,69+i*43,465,39,15,true);}
 Btn(T("다시 찾기","Scan again"),252,199,139,()=>Detect(true,false));
 Btn(T("BIN 파일 변환","Convert BIN"),404,199,164,()=>SelectRestore(true));
 Btn(T("FPGA 진단 도구","FPGA check"),581,199,168,LaunchDiagnostic);
 var box=Put(body,new Box{BackColor=C("E0F6E9"),rim=jade},25,261,724,78);
 var led=Txt(box,"USB",14,19,68,40,17,true,mint,true,true);led.BackColor=ink;
 connection=Txt(box,T("기기 연결 대기","Waiting for USB"),99,8,611,32,17,true,jade);
 subline=Txt(box,T("PC 본체의 USB 포트에 직접 연결하세요.","Use a USB port directly on your PC."),99,40,610,30,14,false,ink);
 UpdateConnection();}
 void UpdateConnection(){
 if(page!=0||connection==null)return;
 if(!checking&&current!=null&&!Matches){
 connection.Text=T("선택한 기기와 다릅니다. 연결됨  ·  ","Device mismatch. Connected  ·  ")+Model(hw);
 connection.ForeColor=rose;
 subline.Text=T("선택한 기기를 연결하거나 ‘기기 선택’으로 돌아가세요.","Connect the selected device or go back to Devices.");
 tips.SetToolTip(subline,subline.Text);next.Enabled=false;return;}
 connection.ForeColor=jade;
 connection.Text=checking?T("기기 정보를 읽고 있습니다…","Reading device information…"):Identified?Model(hw):T("기기 연결 대기","Waiting for USB");
 subline.Text=checking?T("USB 연결을 유지하세요.","Keep the USB cable connected."):Identified?Serial+"   ·   HWID "+hw.ToString("X8")+T("   ·   다음 단계에서 버전을 확인하세요.","   ·   Check versions in the next step."):message.Length>0?message:T("PC 본체의 USB 포트에 직접 연결하세요.","Use a USB port directly on your PC.");
 tips.SetToolTip(subline,subline.Text);next.Enabled=Identified&&!Locked;
 }
 void LaunchDiagnostic(){
 if(Locked)return;string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"AuroraCheck.exe");
 if(!File.Exists(path)){Alert(T("전체 ZIP을 풀고 AuroraCheck.exe를 같은 폴더에 두세요.","Extract the entire ZIP. Keep AuroraCheck.exe beside the wizard."));return;}
 if(!Ask(T("마법사를 종료하고 별도 FPGA 진단 도구를 열까요?","Close the wizard and open the FPGA diagnostic tool?")))return;
 if(guard!=null){guard.ReleaseMutex();guard.Dispose();guard=null;}try{Process.Start(path,English?"--en":"--ko");}finally{Close();}}
 Label[] ver=new Label[2],latest=new Label[2],badges=new Label[2];
 PixelButton refreshBtn,inspectBtn;
 void ChoosePage(){
 Head(T("펌웨어를 확인하고 작업을 고르세요","Check firmware and choose an action"));
 L(Friendly,26,52,720,25,14,false,muted);
 var hdr=Put(body,new Panel{BackColor=ink},25,88,724,30);
 string[] headings={T("펌웨어","Firmware"),T("기기에 설치됨","Installed"),T("최신 정식 버전","Latest release"),T("상태","Status")};int[] cols={15,203,378,535};
 for(int i=0;i<4;i++)Txt(hdr,headings[i],cols[i],0,175,30,14,true,paper);
 for(int i=0;i<2;i++){int y=119+i*37;
 L(i==0?"Aurora  ·  FPGA":T("Borealis  ·  메인","Borealis  ·  Main"),40,y,182,35,15,true);
 ver[i]=L("",228,y,173,35);latest[i]=L("",403,y,150,35);
 badges[i]=L("",560,y,184,35,14,true,jade);Line(y+35);}
 inspectBtn=Btn(T("FPGA 1회 검사","Check FPGA"),25,207,172,()=>Detect(true,true));refreshBtn=Btn(T("신버전 확인","Check updates"),209,207,150,RefreshVersions);
 L(T("빌드 ","Build ")+BitConverter.ToUInt32(current.report,1)+"   /   FPGA "+Revision(BitConverter.ToUInt16(current.report,49)),370,206,384,40,14,false,muted);
 for(int j=0;j<3;j++){int i=j;var b=MakeButton(body,(job==j?"◆  ":"")+jobs[j],25+245*j,271,233,60,()=>{if(Locked)return;if(job!=i){ForgetSelection();stockClaim=false;}job=i;choice=i==2?3:DefaultChoice;OnlyFpga=false;destination="";ShowPage(1);},job==j?mint:lav,16);
 if(i==2)b.Enabled=CanRestore;
 if(i==1&&BorealisUsb(current.report)){b.Enabled=false;b.Text=T("백업 미지원","Backup unavailable");tips.SetToolTip(b,T("Borealis 1.0.0은 USB 원본 백업을 지원하지 않습니다.","USB backup is unavailable on Borealis 1.0.0."));}}
 DeviceRows();next.Enabled=!Locked;}
 void DeviceRows(){
 if(page!=1||current==null||IsDisposed)return;
 for(int i=0;i<2;i++){
 if(i==0&&!HasAurora(Actual)){ver[i].Text="—";latest[i].Text="—";badges[i].Text=T("지원 안 함","Unsupported");badges[i].ForeColor=muted;continue;}
 string a=current.Current(i),v=online[i]&&Latest(i)!=null?Latest(i).version:null;
 ver[i].Text=a;latest[i].Text=refreshing?T("조회 중…","Checking…"):v??T("조회 실패","Check failed");tips.SetToolTip(latest[i],errors[i]);
 string status=CompareDevice(a,v);
 if(i==0&&current.map==null)status=current.failed?T("상세 조회 실패","Read failed"):T("상세 검사 필요","Check FPGA");
 if(i==0&&current.cached)status=T("이전 검사 결과","Cached result");
 badges[i].Text=status;badges[i].ForeColor=status==T("업데이트 필요","Update available")||status.Contains(T("실패","failed"))?rose:jade;}
 inspectBtn.Enabled=!Locked;refreshBtn.Enabled=!refreshing&&!Locked;
 Hint(checking?T("검사 중입니다. USB 연결을 유지하세요.","Checking device. Keep USB connected."):current.restoreWarning??current.detailError??(BorealisUsb(current.report)?T("Borealis 1.0.0은 USB 원본 백업을 지원하지 않습니다.","USB backup is unavailable on Borealis 1.0.0."):T("원래 펌웨어가 필요하면 설치 전에 백업을 선택하세요.","Back up the original firmware before installation.")),current.failed||current.restoreWarning!=null);}
 async void RefreshVersions(){
 if(busy||refreshing||networkBusy||checking)return;refreshing=true;DeviceRows();
 await Task.WhenAll(RefreshOne(0),RefreshOne(1));if(IsDisposed)return;
 refreshing=false;DeviceRows();if(page==2&&!Locked&&!IsBackup&&!IsRestore)ShowPage(2);Resolve(current);}
 DateTime cooldown=DateTime.MinValue;
 async void Detect(bool force,bool full){
 if(Locked||page<0||page==4||!Visible||!Enabled||(!force&&DateTime.UtcNow<cooldown))return;
 if(full&&!BorealisUsb(current.report)&&!Ask(T("상세 검사는 임시 USB 모드로 전환합니다. 검사 중 기기가 재연결될 수 있습니다. 한 번 검사할까요?","The FPGA check temporarily switches USB modes. The device may reconnect. Run one check?")))return;
 string id=null;
 try{
 var ids=Devices();if(ids.Length!=1||!ids[0].StartsWith(@"USB\VID_28DE&PID_2300\")){
 string why=ids.Length==0?T("연결된 기기가 없습니다. USB 데이터 케이블을 확인하세요.","No device detected. Check your USB data cable."):T("Valve / HTC 장치 ","Valve / HTC devices: ")+ids.Length+T("대 감지 · 다른 기기와 동글을 분리하세요."," · Unplug other devices and dongles.");
 if(page!=0||current!=null)ResetFlow();message=why;UpdateConnection();return;}
 id=Single(ids);if(device!=id&&device!=null){ResetFlow();full=false;}
 if(!force&&seen==id)return;
 ClosedVR();checking=true;next.Enabled=false;prev.Enabled=false;UpdateConnection();DeviceRows();
 var snap=await Task.Run(()=>Inspect(id,full));
 if(IsDisposed)return;
 if(Single(Devices())!=id)throw new IOException(T("연결이 변경되었습니다. 기기를 확인하세요.","Connection changed. Check the device."));
 KeepResult(id,snap,full||BorealisUsb(snap.report));hw=Hardware(snap.report);if(page==0&&current==null)choice=DefaultChoice;current=snap;device=seen=id;message="";if(!refreshing)Resolve(current);
 }catch(Exception e){if(IsDisposed)return;ResetFlow();message=e.Message;seen=null;cooldown=DateTime.UtcNow.AddSeconds(4);}
 finally{if(!IsDisposed){checking=false;prev.Enabled=true;if(page==0)UpdateConnection();else if(page==1){if(!Identified){ShowPage(0);}else{DeviceRows();next.Enabled=true;}}}}}
 void ResetFlow(){
 device=seen=null;hw=0;current=null;job=choice=0;OnlyFpga=false;destination="";message="";stockClaim=false;ForgetSelection();ShowPage(0);}



 void PickZip(int i){
 if(Locked)return;using(var d=new OpenFileDialog{Title=Repo(i==0)+T(" ZIP 선택"," ZIP"),Filter=T("배포 ZIP|*.zip","Release ZIP|*.zip"),InitialDirectory=folder}){
 if(d.ShowDialog(this)!=DialogResult.OK)return;
 if(i==0)za=d.FileName;else zb=d.FileName;ShowPage(2);}}
 async void Download(int i){
 if(Locked||refreshing)return;
 var item=Latest(i);
 if(item==null||!online[i]||catalogs[i].Count(x=>x.version==item.version)>1){Process.Start(Base(i==0)+"latest");return;}
 if(!Ask(Repo(i==0)+" "+item.version+"\n"+item.name+T("\n\n다운로드 폴더에 저장하고 선택할까요?","\n\nSave to Downloads and select this ZIP?")))return;
 networkBusy=true;lang.Enabled=false;body.Enabled=prev.Enabled=next.Enabled=false;Hint(T("다운로드 및 무결성 검사 중…","Downloading and verifying…"));
 try{string path=await Task.Run(()=>SaveZip(item,folder,Actual));if(i==0)za=path;else zb=path;}
 catch(Exception ex){Alert(ex.Message);}
 finally{networkBusy=false;body.Enabled=true;ShowPage(2);}}
 void SelectRestore(bool offline){
 if(Locked)return;bool binOnly=offline||PersonalOnly;
 using(var d=new OpenFileDialog{Title=binOnly?T("전체 백업 BIN 선택","Select a full backup BIN"):T("전체 BIN 1개 또는 순정 FW 두 개 선택","Select a full BIN or both stock FW files"),Multiselect=!binOnly,Filter=binOnly?T("전체 백업|*.bin","Full backup|*.bin"):T("백업과 복구 파일|*.bin;*.fw","Backup or firmware|*.bin;*.fw")}){
 if(d.ShowDialog(this)!=DialogResult.OK)return;
 try{
 if(!offline){ChooseFiles(d.FileNames);return;}
 var both=ConvertBin(LoadSmall(d.FileName));
 string dir=Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(d.FileName),"Lighthouse-FW-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6))).FullName;
 SaveNew(Path.Combine(dir,"fpga.fw"),both[0]);SaveNew(Path.Combine(dir,"application.fw"),both[1]);
 Alert(T("변환 완료 · 기기에는 기록하지 않았습니다.\n\n","Conversion complete. No data was written to the device.\n\n")+dir+"\nfpga.fw   +   application.fw");
 }finally{if(!offline)ShowPage(2);}}}
 void StockLink(){
 if(NewModel){Process.Start("https://github.com/Nyabsi/Borealis/wiki/Restoring-your-device");return;}
 Process.Start("https://github.com/Nyabsi/lighthouse_flash_dumps/tree/master/"+(IndexMode?((hw&256)!=0?"Valve%20Index%20Controller%20Left":"Valve%20Index%20Controller%20Right"):"HTC%20Vive%20Tracker%20MV%203.0")+"/firmware");}
 void Destination(){
 using(var d=new SaveFileDialog{Title=T("새 백업 이름 선택","Choose a new backup file"),Filter=OnlyFpga?T("FPGA 파일|*.fw","FPGA file|*.fw"):T("전체 백업|*.bin","Full backup|*.bin"),FileName=(IndexMode?((hw&256)!=0?"Index-Left-":"Index-Right-"):Board(Actual,false)+"-")+Serial+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+(OnlyFpga?"-fpga.fw":".bin")}){
 if(d.ShowDialog(this)!=DialogResult.OK)return;
 if(File.Exists(d.FileName)){Alert(T("기존 백업을 덮어쓸 수 없습니다. 새 파일명을 입력하세요.","Choose a new file name. Existing backups cannot be overwritten."));return;}
 destination=d.FileName;ShowPage(2);}}
 void FilesPage(){
 Head(IsBackup?T("백업 범위와 저장 위치를 선택하세요","Choose what to back up and where to save it"):IsRestore?T("순정 복구 파일을 선택하세요","Select stock firmware files"):T("설치할 펌웨어를 선택하세요","Choose firmware to install"));
 if(IsBackup){
 for(int j=0;j<2;j++){bool one=j==1;
 MakeButton(body,(OnlyFpga==one?"◆   ":"")+(one?T("FPGA만 백업","FPGA only"):T("전체 백업","Full backup")),25+j*366,71,356,54,()=>{if(OnlyFpga!=one){destination="";stockClaim=false;}OnlyFpga=one;ShowPage(2);},OnlyFpga==one?mint:lav);}
 L(OnlyFpga?T("FPGA를 읽고 검증한 뒤 .fw 파일 한 개로 저장합니다.","Read and verify the FPGA, then save it as a single .fw file."):T("전체 BIN과 두 개의 .fw 파일을 저장합니다. 약 15분이 걸릴 수 있습니다.","Save a full BIN and two .fw files. This can take about 15 minutes."),25,138,725,38);
 Line(189);Btn(T("저장 위치 선택","Save location"),25,211,170,Destination);
 L(destination.Length==0?T("새 파일 이름을 지정하세요.","Choose a new file name."):destination,211,199,535,68,14,true,jade);
 if(NewModel&&!OnlyFpga){
 var claim=Put(body,new CheckBox{Font=F(14,true),Checked=stockClaim,Text=T("현재 순정 상태임을 확인했습니다. 이 기기의 복구용으로 등록합니다.","I confirm the device is running stock firmware. Register this backup for recovery.")},25,259,725,39);
 claim.CheckedChanged+=(s,e)=>stockClaim=claim.Checked;
 L(T("같은 PC와 Windows 계정에서 복구합니다. 개인 보정값이 포함된 BIN은 공유하지 마세요.","Restore on this PC and Windows account. Keep the BIN private."),25,301,725,39,14,true,rose);
 }else L(T("백업은 현재 설치 상태를 담습니다. 기기별 보정 정보가 포함된 BIN은 공유하지 마세요.","A backup contains the current firmware. Keep the BIN private. It includes device calibration data."),25,283,722,53,14,true,rose);
 next.Enabled=destination.Length>0&&!File.Exists(destination)&&!BorealisUsb(current.report);return;}
 if(IsRestore){RestorePage();return;}
 for(int j=0;j<3;j++){int k=j;var mode=MakeButton(body,(choice==k?"◆  ":"")+modes[k],25+245*k,66,233,46,()=>{if(!HasAurora(Actual)&&k!=2)return;choice=k;ShowPage(2);},choice==k?mint:lav);mode.Enabled=HasAurora(Actual)||k==2;}
 bool valid=true;
 for(int j=0;j<2;j++){int i=j;bool use=i==0?choice!=2:choice!=1;int y=128+86*i;
 L(Repo(i==0),25,y,113,28,16,true);string path=i==0?za:zb;string t=!HasAurora(Actual)&&i==0?T("이 모델은 미지원","Unsupported"):T("설치 대상에서 제외","Skipped");Color color=muted;
 if(use){try{Zip(i==0);t=selected[i].version+T(" 검증 완료"," verified");color=jade;}catch(Exception e){selected[i]=null;t=File.Exists(path)?T("검증 실패","Invalid ZIP"):T("선택 필요","Choose a ZIP");valid=false;color=rose;tips.SetToolTip(L("!",130,y,20,27,16,true,rose),e.Message);}}
 L(t,159,y,260,28,15,true,color);
 var name=L(use?Path.GetFileName(path):T("기존 펌웨어를 유지합니다.","Keep current firmware."),25,y+27,394,27,14,false,muted);tips.SetToolTip(name,path);
 Btn(T("ZIP 선택","Select ZIP"),429,y+6,132,()=>PickZip(i)).Enabled=use;
 var a=Latest(i);
 Btn(refreshing?T("조회 중","Checking…"):online[i]&&a!=null?(English?"Get "+a.version:a.version+" 받기"):T("GitHub 열기","Open GitHub"),574,y+6,175,()=>Download(i),paper).Enabled=use&&!refreshing;
 Line(y+66);}
 L(!HasAurora(Actual)?T("이 모델은 Borealis만 설치합니다. 기존 FPGA는 유지합니다.","Borealis only for this model. The FPGA will stay unchanged."):T("압축을 풀지 마세요. ZIP의 SHA-256과 기종별 FW를 다시 확인합니다.","Keep the ZIP compressed. The wizard checks its SHA-256 and the model-specific firmware."),25,298,720,39,14,true,muted);
 next.Enabled=valid&&!refreshing;
 if(!valid)Hint(T("설치할 항목의 정식 ZIP을 먼저 선택하세요.","Select a release ZIP for each selected item."),true);}
 string Fingerprint(){return IsBackup?destination:IsRestore?string.Join("|",digests):((choice==2?"":selected[0].hash)+"|"+(choice==1?"":selected[1].hash));}
 void ReviewPage(){
 checkedInput=Fingerprint();
 Head(T("실행 전 마지막으로 확인하세요","Review before starting"));
 L(T("대상 기기","Device"),25,69,132,32,15,true,muted);L(Friendly,161,69,585,32,16,true);
 L(T("작업","Action"),25,109,130,32,15,true,muted);
 string summary=IsBackup?(OnlyFpga?T("FPGA 백업","FPGA backup"):T("전체 백업","Full backup")):IsRestore?(personal?T("사용자 확인 백업 · FPGA + 메인","Personal backup · FPGA + main"):T("순정 복구 · FPGA + 메인","Stock restore · FPGA + main")):Versions().Trim().Replace("\n","   +   ");
 L(summary,161,109,585,32,16,true,jade);Line(151);
 if(IsBackup){
 L(destination,25,157,723,64,14,true);if(NewModel&&!OnlyFpga)Hint(stockClaim?T("복구용 등록을 요청했습니다. 완료 후 등록 결과를 확인하세요.","Check the recovery registration result after backup."):T("순정 상태 확인을 선택하지 않았습니다. 공개 순정본과 일치할 때만 등록됩니다.","Without confirmation, only a known stock match can be registered."),!stockClaim);L(T("임시 USB 모드를 사용합니다. 백업이 끝나기 전에 케이블을 분리하지 마세요.","USB mode will change temporarily. Keep the cable connected during backup."),25,225,720,48,15,true,rose);}
 else{
 string note=T("SteamVR 업데이트 도구 확인 완료","SteamVR updater found");bool valid=true;try{CheckTool();}catch(Exception e){note=e.Message;valid=false;}
 L(note,25,161,512,47,14,true,valid?jade:rose);
 Btn(T("SteamVR 폴더","SteamVR folder"),552,164,197,()=>{using(var f=new FolderBrowserDialog{Description=T("SteamVR 폴더를 선택하세요.","Select the SteamVR installation folder.")})if(f.ShowDialog(this)==DialogResult.OK){steam=f.SelectedPath;ShowPage(3);}});
 if(!PersonalOnly)Btn(NewModel?T("복구 안내","Restore guide"):T("순정 보관소","Stock files"),25,223,149,StockLink);
 L(T("펌웨어 기록 중 전원이나 USB 연결이 끊기면 기기가 작동하지 않을 수 있습니다.","Losing power or disconnecting USB during a write can leave your device unusable."),188,211,561,64,14,true,rose);
 if(!valid)Hint(T("SteamVR 실행 상태와 설치 폴더를 확인하세요.","Close SteamVR and check its installation folder."),true);
 }
 agree=Put(body,new CheckBox{Font=F(15,true),Text=IsBackup?T("기기와 백업 위치를 확인했습니다.","I checked the device and backup location."):IsRestore&&personal?T("공개 원본과 대조되지 않은 제 백업으로 FPGA와 메인을 덮어쓰는 데 동의합니다.","I accept overwriting both regions from my backup without an independent stock match."):IsRestore?T("기기와 순정 파일을 확인했고 두 영역을 덮어쓰는 데 동의합니다.","I checked the device and stock files and agree to overwrite both regions."):T("기종과 설치 항목을 확인했고 순정 백업 또는 복구용 파일을 보관했습니다.","I checked the model and firmware and have a stock backup or recovery files.")},25,284,722,52);
 agree.CheckedChanged+=(s,e)=>{next.Enabled=agree.Checked&&Identified&&!Locked;};
 if(!IsBackup)try{CheckTool();}catch{agree.Enabled=false;}
 if(current.restoreWarning!=null){agree.Enabled=false;Hint(T("USB 복귀가 확인되지 않았습니다. 다시 연결하세요.","USB reconnection unconfirmed. Reconnect the device."),true);}
 }
 void ResultPage(){
 L(working?ResultTitle(false):ok?ResultTitle(true):T("작업이 중단됐습니다","Operation stopped"),24,14,540,38,24,true);
 stage=L(T("준비 중","Preparing"),25,62,726,34,16,true,jade);
 bar=Put(body,new Meter{Maximum=IsBackup?100:choice==0||choice==3?4:2},25,105,721,15);
 log=Put(body,new TextBox{Multiline=true,ReadOnly=true,BackColor=ink,ForeColor=mint,BorderStyle=BorderStyle.FixedSingle,Font=F(14),ScrollBars=ScrollBars.Vertical},25,141,723,195);
 prev.Visible=false;next.Visible=IsBackup;next.Text=T("백업 취소","Cancel backup");next.Enabled=IsBackup;
 Hint(T("작업이 끝날 때까지 케이블과 전원을 유지하세요.","Keep USB and power connected until the operation finishes."),true);}
 void Back(){if(Locked)return;if(page<0)HelpUsb();else if(page==0||page==4)StartOver();else ShowPage(page-1);}
 void Next(){
 if(working&&IsBackup){stop=true;next.Enabled=false;stage.Text=T("백업 종료 중…","Stopping backup…");return;}
 if(Locked||page<0)return;if(page==4){Close();return;}
 if(!Identified||Single(Devices())!=device){ResetFlow();Alert(T("기기 연결을 다시 확인하세요.","Check the device connection."));return;}
 if(page<3){if(page==2&&IsRestore&&digests==null)return;if(page==2&&!IsBackup){string before=Fingerprint();Images();if(before!=Fingerprint()){ShowPage(2);Alert(T("파일이 변경됐습니다. 새 버전을 확인하세요.","File changed. Review the new version."));return;}}ShowPage(page+1);return;}
 if(!agree.Checked)return;Execute();}
 async void Execute(){
 try{
 RequireMatch();ClosedVR();if(!IsBackup){CheckTool();Images();if(checkedInput!=Fingerprint()){ShowPage(2);throw new IOException(T("확인 후 파일이 바뀌어 중단했습니다. 파일을 다시 확인하세요.","File changed after review. Check the files again."));}}else if(File.Exists(destination)||BorealisUsb(current.report))throw new IOException(T("백업 위치 또는 기기 상태를 확인하세요.","Check the backup location and device status."));
 }catch(Exception e){Alert(e.Message);return;}
 string id=device;stop=ok=false;busy=working=true;recent.Remove(id);attempted.Add(id);ShowPage(4);
 Note(Friendly+"   /   "+jobs[job]);
 try{if(IsBackup)await Task.Run(()=>Dump(destination,id,OnlyFpga));else await Task.Run((Action)Flash);
 ok=true;stage.Text=IsBackup&&!OnlyFpga&&remembered?T("전체 백업 저장 및 복구용 등록 완료","Full backup saved and registered for recovery."):IsBackup&&!OnlyFpga&&!remembered?T("백업 저장 완료 · 복구 등록 안 됨. 아래 기록을 확인하세요.","Backup saved but not registered for recovery. See the log."):IsBackup?T("파일 저장과 검증이 끝났습니다.","Files saved and verified."):T("기록이 완료되었습니다. SteamVR에서 무선 추적을 확인하세요.","Write complete. Verify wireless tracking in SteamVR.");bar.Value=bar.Maximum;}
 catch(Exception e){stage.Text=T("작업 중단 · 아래 기록을 확인하세요.","Stopped · See the log below.");stage.ForeColor=rose;Note(e.Message);if(!IsBackup)Note(T("기록 도중이었다면 강제로 다시 시도하지 마세요.","If this occurred during a write, do not force a retry."));}
 finally{
 working=busy=false;lang.Enabled=true;Track();body.Controls[0].Text=ok?ResultTitle(true):T("작업이 중단됐습니다","Operation stopped");
 prev.Visible=prev.Enabled=next.Visible=next.Enabled=true;prev.Text=T("처음으로","Start over");next.Text=T("닫기","Close");Hint(ok?T("다른 기기는 처음으로 돌아가 연결하세요.","Start over to connect another device."):T("기록을 복사해 두고 원인을 확인하세요.","Copy the log and check the cause before retrying."),!ok);
 Btn(T("기록 복사","Copy log"),581,13,167,()=>Clipboard.SetText(log.Text));}}
 static Mutex guard;
 [STAThread]static void Main(){
 bool first;guard=new Mutex(true,"Vive3BorealisWizard1",out first);if(!first){MessageBox.Show(T("기존 펌웨어 매니저나 진단 도구를 닫아 주세요.","Close other firmware managers and diagnostic tools."));return;}
 Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Wizard());GC.KeepAlive(guard);}
}





