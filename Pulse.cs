using System;
using System.Drawing.Drawing2D;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Collections.Generic;
using Microsoft.Win32;
class Pulse:Form{
 [ComImport,Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface ShellOp {
 void Advise();void Unadvise();void SetOperationFlags(uint flags);void SetProgressMessage();void SetProgressDialog();void SetProperties();void SetOwnerWindow();void ApplyPropertiesToItem();void ApplyPropertiesToItems();void RenameItem();void RenameItems();void MoveItem();void MoveItems();void CopyItem();void CopyItems();
 void DeleteItem(IntPtr item,IntPtr sink);void DeleteItems();void NewItem();void PerformOperations();void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)]out bool aborted);}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]
 static extern void SHCreateItemFromParsingName(string path,IntPtr ctx,ref Guid id,out IntPtr item);
 static bool RecycleOld(string root,FileInfo f){
 long length=f.Length;DateTime time=f.LastWriteTimeUtc;
 if(!Safe(root,f)||length!=f.Length||time!=f.LastWriteTimeUtc)return false;
 using(var stream=f.Open(FileMode.Open,FileAccess.Read,FileShare.None)){}
 var op=(ShellOp)Activator.CreateInstance(System.Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09")));
 IntPtr item=IntPtr.Zero;
 try{
 Guid id=new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
 SHCreateItemFromParsingName(f.FullName,IntPtr.Zero,ref id,out item);
 op.SetOperationFlags(0x00080000|0x00100000|0x0614|0x0040);
 op.DeleteItem(item,IntPtr.Zero);op.PerformOperations();bool aborted;op.GetAnyOperationsAborted(out aborted);
 return !aborted&&!File.Exists(f.FullName);
 }finally{if(item!=IntPtr.Zero)Marshal.Release(item);Marshal.FinalReleaseComObject(op);}}
 static string SizeText(long bytes){return bytes>=1048576?(bytes/1048576d).ToString("N1")+" MB":bytes>=1024?(bytes/1024d).ToString("N1")+" KB":bytes+" bytes";}
 static string TempRoot(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Temp");}
 Timer schedule=new Timer{Interval=60000};
 int cadence=7;bool recycleAuto,scheduledBusy;
 DateTime lastScan=DateTime.UtcNow;
 string scheduleResult="No scheduled scan yet.";
 static bool ScheduleDue(int days,DateTime last,DateTime now,double freeFraction){
 return days!=0&&now>=last.AddDays(days<0?1:days)&&(days>0||freeFraction<.1);}
 void LoadSchedule(){
 try{var parts=((string)Registry.GetValue(key,"Schedule","")).Split('|');
 if(parts.Length==3){int d=int.Parse(parts[0]);if(new[]{0,1,7,30,-1}.Contains(d)){lastScan=new DateTime(long.Parse(parts[2]),DateTimeKind.Utc);cadence=d;recycleAuto=parts[1]=="yes";}}
 else SaveSchedule();
 scheduleResult=(string)Registry.GetValue(key,"ScheduleResult",scheduleResult);}catch{recycleAuto=false;}
 schedule.Tick+=delegate{RunSchedule();};schedule.Start();}
 void SaveSchedule(){Registry.SetValue(key,"Schedule",cadence+"|"+(recycleAuto?"yes":"no")+"|"+lastScan.Ticks);}
 static bool AutoEligible(FileInfo f){return f.Extension.Equals(".tmp",StringComparison.OrdinalIgnoreCase);}
 async void RunSchedule(){
 if(working||scheduledBusy||page==2&&Visible)return;
 try{
 if(!ScheduleDue(cadence,lastScan,DateTime.UtcNow,disk.AvailableFreeSpace/(double)disk.TotalSize))return;
 scheduledBusy=true;lastScan=DateTime.UtcNow;SaveSchedule();
 var root=TempRoot();var files=await System.Threading.Tasks.Task.Run(()=>FindOld(root).Where(AutoEligible).ToList());
 int done=0;
 if(recycleAuto)foreach(var f in files){
 if(IsDisposed||page==2&&Visible||working||!recycleAuto)break;
 try{if(RecycleOld(root,f))done++;}catch{}
 await System.Threading.Tasks.Task.Delay(60);}
 if(IsDisposed)return;
 scheduleResult=DateTime.Now.ToString("g")+"    "+files.Count+" old .tmp files found"+(recycleAuto?"    "+done+" recycled":"    Scan only");
 if(done>0)Quiet(done+" temporary files moved to Recycle Bin");else Log(scheduleResult);Registry.SetValue(key,"ScheduleResult",scheduleResult);
 }catch{Log("Scheduled cleanup could not finish.");}finally{scheduledBusy=false;}}
 void SchedulePage(){
 var p=Card(91,320);
 L(p,"Check temporary files",22,13,600,36,14,Color.White);
 int d=cadence;bool mode=recycleAuto;
 int[] ids={0,1,7,30,-1};string[] options={"Off","Daily","Weekly","30 days","Low storage"};
 Button[] choices=new Button[5];Action refresh=()=>{for(int i=0;i<5;i++){choices[i].BackColor=d==ids[i]?blue:C(0x303335);choices[i].ForeColor=d==ids[i]?bg:Color.White;}};
 for(int i=0;i<5;i++){int j=i;choices[i]=Btn(p,options[i],20+i*134,60,125,()=>{d=ids[j];refresh();});}refresh();
 L(p,"Low storage checks once a day when the system drive has under 10% free.",22,106,665,45,10,muted);
 var sw=new Switch{Text="Recycle old .tmp files automatically",Checked=mode,Bounds=new Rectangle(22,158,666,40),Font=new Font("Segoe UI Semibold",12)};p.Controls.Add(sw);
 L(p,"Leave off to scan only. Pulse never empties the Recycle Bin.",22,204,656,40,11,muted);
 Btn(p,"Save schedule",20,259,168,()=>{if(scheduledBusy){Note("Wait for the current scan to finish.");return;}cadence=d;recycleAuto=sw.Checked&&d!=0;lastScan=DateTime.UtcNow;SaveSchedule();Go(8);Note("Schedule saved.");});
 string nextText=cadence==0?"Off":cadence<0?"Low storage":lastScan.ToLocalTime().AddDays(cadence).ToString("g");
 L(p,"Next check    "+nextText,205,257,480,44,11,blue);
 Row(429,"Last scheduled check",scheduleResult,"Review files",()=>Go(2));
 L(main,"While Pulse is open or in the tray",26,536,700,42,15,Color.White);
 L(main,"Only .tmp files in Local Temp that are at least 7 days old and unchanged for 7 days qualify. Locked files are skipped. Missed checks run the next time Pulse opens.",26,585,703,86,11,muted);}

 bool simple=true;
 Panel simpleNav,advancedNav;
 string lastResult="";
 Label notice;
 Timer hideNote=new Timer{Interval=6000};
 void Note(string msg){
 Log(msg);notice.Text="    "+msg;notice.Show();notice.BringToFront();hideNote.Stop();hideNote.Start();}
 void SwitchMode(){
 if(working)return;
 simple=!simple;Go(0);
 try{Registry.SetValue(key,"Simple",simple?1:0);}catch{Note("Mode changed for this session only.");}}
 void AddNav(){
 advancedNav=sidePanel;
 Btn(advancedNav,"Simple mode",15,503,162,SwitchMode);
 simpleNav=new Panel{Left=0,Top=0,Width=194,Height=730,BackColor=C(0x141616)};
 Controls.Add(simpleNav);
 L(simpleNav,"Pulse",27,16,150,54,21,blue);
 L(simpleNav,"SIMPLE MODE",29,70,154,26,9,muted);
 string[] labels={"Home","Scan files","Gaming","Auto RAM"};
 int[] ids={0,2,7,6},glyphs={0xE80F,0xE721,0xE7FC,0xE713};
 for(int i=0;i<4;i++){int k=i;var btn=(Pill)Btn(simpleNav,labels[i],12,132+i*53,170,()=>Go(ids[k]));btn.glyph=glyphs[i];btn.Tag=ids[i];}
 var plan=(Pill)Btn(simpleNav,"Schedule",12,344,170,()=>Go(8));plan.glyph=0xE787;plan.Tag=8;
 var detail=Btn(simpleNav,"PC details",12,397,170,()=>Go(9));detail.Tag=9;((Pill)detail).glyph=0xE9D9;
 quickPause=Btn(simpleNav,pauseButton.Text,13,535,168,TogglePause);Btn(simpleNav,"Advanced mode",13,588,168,SwitchMode);
 Btn(simpleNav,"Hide to tray",13,641,168,ToTray);
 notice=L(this,"",207,670,737,46,10,Color.White);notice.BackColor=C(0x34433f);notice.Visible=false;notice.Click+=delegate{notice.Hide();};hideNote.Tick+=delegate{notice.Hide();hideNote.Stop();};}
 Panel sidePanel;
  Label insightTitle,insightText;
 Button insightButton;
 int insightPage,heavyCpu;
 string LargestApp(){
 long largest=0;string name="";
 try{using(var self=Process.GetCurrentProcess()){
 foreach(var p in Process.GetProcesses())using(p)try{
 if(p.SessionId!=self.SessionId||p.Id==self.Id||p.Id==0)continue;
 long bytes=p.WorkingSet64;
 if(bytes>largest){name=p.ProcessName;largest=bytes;}
 }catch{}
 }}catch{}
 return largest>=104857600?(name.Length>25?name.Substring(0,22)+"…":name)+" uses "+SizeText(largest)+". ":"";
 }
 void Insights(double memory,double cpuLoad,double space){
 heavyCpu=cpuLoad>=.9?heavyCpu+1:0;
 string title="Memory has room",message="RAM is at "+memory.ToString("0%")+". No cleanup needed.",action="PC details";insightPage=9;
 if(memory>=.9){
 title="High memory use";message=LargestApp()+"Review unused apps before trimming.";action="Review apps";insightPage=1;
 }else if(space>=0&&space<.1){
 title="Low disk space";message=space.ToString("0%")+" free on the system drive. Review old temporary files.";action="Scan files";insightPage=2;
 }else if(heavyCpu>=3){
 title="Sustained CPU load";message="CPU is at "+cpuLoad.ToString("0%")+". Check busy apps in Task Manager if this continues.";action="Task Manager";insightPage=-1;
 }else if(memory>=.8){
 title="Memory use is elevated";message="RAM is at "+memory.ToString("0%")+". If apps feel slow, review memory use.";action="Review apps";insightPage=1;
 }
 insightTitle.Text="Pulse Insights    ·    "+title;
 insightTitle.ForeColor=insightPage==9?blue:C(0xffbf87);
 insightText.Text=message;insightButton.Text=action;
 }
 void SimpleHome(){
 heavyCpu=0;
 L(main,"Overview",24,15,400,64,24,Color.White);
 var live=L(main,"●   Live",627,24,110,42,11,blue);live.TextAlign=ContentAlignment.MiddleRight;
 var hero=Card(94,222);metrics=new[]{hero};
 hero.Paint+=(sender,e)=>{
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
 using(var q=Round(1,1,709,219,17)){
 g.SetClip(q);using(var b=new LinearGradientBrush(new Rectangle(0,0,712,222),C(0x182323),C(0x193e3b),16))g.FillRectangle(b,0,0,712,222);
 for(int j=0;j<41;j++)using(var p=new Pen(Color.FromArgb(36+j*3,109,242,204),1.1f)){
 g.DrawBezier(p,262,241+j*3,455,205-j*5,488,25+j*6,752,-20+j*2);}
 g.ResetClip();}
 Type(g,"Available memory",28,24,17,C(0xb3d6cd),true);
 Type(g,availableText.Split(' ')[0]+" GB",24,52,48,Color.White,true);
 Type(g,usedText+" in use   ·   "+memRate.ToString("0%")+" of RAM",28,124,16,C(0xc7dfda));
 Type(g,paused?"Auto RAM paused":auto?"Auto RAM   ·   "+Rule:"Auto RAM off",28,178,15,blue,true);};
 var insight=Card(326,90);
 insightTitle=L(insight,"Pulse Insights",20,5,526,32,12,blue);
 insightText=L(insight,"Reading memory…",20,34,526,49,10,Color.White);
 insightButton=Btn(insight,"PC details",550,25,144,()=>{if(insightPage<0)Launch("Taskmgr.exe",false);else Go(insightPage);});insightPage=9;
 string[] title={"Scan temporary files","Gaming settings","Automatic RAM cleaning"};
 string[] desc={"Review old files before recycling them.","Manage Game Mode and background activity.","Choose a RAM limit, a timer or both."};
 int[] target={2,7,6},icon={0xE721,0xE7FC,0xE950};
 Color[] accents={blue,C(0xbdb3ff),C(0x9acfff)};
 for(int i=0;i<3;i++){
 int idx=i;var b=(Pill)Btn(main,title[i],25,423+i*99,714,()=>Go(target[idx]));b.Height=94;b.BackColor=panel;b.glyph=icon[i];b.sub=desc[i];b.accent=accents[i];}
 Sample();tick.Start();}
 
 readonly List<string> trend=new List<string>();
 DateTime lastPoint=DateTime.MinValue,lastHeat=DateTime.MinValue;
 void RecordLoad(double cpu,double memory){
 if((DateTime.UtcNow-lastPoint).TotalSeconds<14)return;
 lastPoint=DateTime.UtcNow;
 if(trend.Count>=120)trend.RemoveAt(119);
 trend.Insert(0,DateTime.Now.ToLongTimeString()+"      CPU "+cpu.ToString("0%")+"      RAM "+memory.ToString("0%"));
 }
 void Trends(){
 L(main,"Recent samples while Home, Memory or PC details was active.",26,82,700,50,11,muted);
 int y=140;
 foreach(var s in trend){L(Card(y,44),s,20,0,670,44,11,Color.White);y+=50;}
 if(trend.Count==0)L(main,"Waiting for the first sample.",26,y,690,44,11,muted);
 }
 static string Drives(){
 var lines=new List<string>();
 string scope=@"root\Microsoft\Windows\Storage";
 var wear=new Dictionary<string,int>();
 try{using(var q=new System.Management.ManagementObjectSearcher(scope,"SELECT DeviceId,Wear FROM MSFT_StorageReliabilityCounter"))
 using(var rows=q.Get())foreach(System.Management.ManagementObject r in rows)using(r){
 if(r["Wear"]!=null)wear[Convert.ToString(r["DeviceId"])]=Convert.ToInt32(r["Wear"]);}}catch{}
 try{using(var q=new System.Management.ManagementObjectSearcher(scope,"SELECT DeviceId,FriendlyName,HealthStatus FROM MSFT_PhysicalDisk"))
 using(var rows=q.Get())foreach(System.Management.ManagementObject r in rows)using(r){
 string id=Convert.ToString(r["DeviceId"]);int n;
 string health=Convert.ToString(r["HealthStatus"]);
 lines.Add(r["FriendlyName"]+"  ·  "+(health=="0"?"Healthy":health=="1"?"Warning":health=="2"?"Unhealthy":"Unknown")+"  ·  "+(wear.TryGetValue(id,out n)&&n>=0&&n<=100?n+"% rated wear used":"Wear unavailable"));
 }}catch{}
 return lines.Count>0?string.Join("\r\n",lines):"Drive health unavailable";
 }
 static double CpuHeat(){
 foreach(string source in new[]{"LibreHardwareMonitor","OpenHardwareMonitor"})try{
 using(var q=new System.Management.ManagementObjectSearcher(@"root\"+source,"SELECT Name,Value,Identifier FROM Sensor WHERE SensorType='Temperature'"))
 using(var rows=q.Get()){
 double highest=-1;
 foreach(System.Management.ManagementObject r in rows)using(r){
 if(!Convert.ToString(r["Identifier"]).ToLowerInvariant().Contains("cpu")||r["Value"]==null)continue;
 double v=Convert.ToDouble(r["Value"]);if(v>0&&v<150)highest=Math.Max(highest,v);}
 if(highest>0)return highest;}
 }catch{}
 return -1;
 }
 void Heat(double cpu,string gpu){
 int deg=gpu.IndexOf(" °C");double v=0;
 if(deg>0)double.TryParse(gpu.Substring(0,deg).Split(' ').Last(),out v);
 if((cpu>=90||v>=85)&&(DateTime.UtcNow-lastHeat).TotalMinutes>=10){
 lastHeat=DateTime.UtcNow;Quiet((cpu>=90?"CPU "+cpu.ToString("0"):"GPU "+v.ToString("0"))+" °C  ·  Check cooling if sustained.");}
 }
 static string Drivers(){
 dynamic session=Activator.CreateInstance(System.Type.GetTypeFromProgID("Microsoft.Update.Session"));
 dynamic search=session.CreateUpdateSearcher();
 dynamic result=search.Search("IsInstalled=0 and IsHidden=0 and Type='Driver'");
 if((int)result.ResultCode!=2)return "Windows Update did not finish the check.";
 var lines=new List<string>();
 for(int i=0;i<result.Updates.Count;i++)lines.Add((string)result.Updates.Item(i).Title);
 return lines.Count==0?"No driver updates offered by Windows Update.":string.Join("\r\n",lines);
 }
 static string PingTest(){
 int ok=0;long sum=0;
 using(var p=new System.Net.NetworkInformation.Ping())for(int i=0;i<10;i++){
 try{var r=p.Send("1.1.1.1",1000);if(r.Status==System.Net.NetworkInformation.IPStatus.Success){ok++;sum+=r.RoundtripTime;}}catch{}
 System.Threading.Thread.Sleep(150);}
 return ok==0?"No replies. ICMP may be blocked.":(sum/(double)ok).ToString("0.0")+" ms average   ·   "+(10-ok)*10+"% unanswered   ·   10 pings to 1.1.1.1";
 }
 static string Frames(string path){
 using(var reader=new StreamReader(path)){
 var headers=(reader.ReadLine()??"").Split(',');
 int idx=Array.FindIndex(headers,s=>s.Trim(' ','"').Equals("MsBetweenPresents",StringComparison.OrdinalIgnoreCase)||s.Trim(' ','"').Equals("FrameTime",StringComparison.OrdinalIgnoreCase));
 if(idx<0)return "Select a PresentMon CSV containing MsBetweenPresents or FrameTime.";
 var values=new List<double>();string line;
 while(values.Count<500000&&(line=reader.ReadLine())!=null){
 var fields=line.Split(',');double v;
 if(fields.Length==headers.Length&&double.TryParse(fields[idx].Trim('"'),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out v)&&v>0&&v<60000)values.Add(v);}
 if(values.Count==0)return "No valid frame samples found.";
 values.Sort();double avg=values.Average();
 return values.Count+" frames   ·   "+(1000/avg).ToString("0.0")+" FPS average   ·   "+avg.ToString("0.0")+" ms average   ·   "+values[(int)((values.Count-1)*.95)].ToString("0.0")+" ms p95";
 }}
 void TestRow(int y,string name,string description,string action,Func<string> workItem){
 var p=Card(y,106);L(p,name,18,5,510,31,12,Color.White);
 var output=L(p,description,18,37,520,63,10,muted);
 Button run=null;run=Btn(p,action,553,29,142,async delegate{
 run.Enabled=false;output.Text="Checking…";string result;
 try{result=await System.Threading.Tasks.Task.Run(workItem);}catch{result="Check unavailable. Check connectivity or Windows permissions.";}
 if(p.IsDisposed)return;output.Text=result;run.Enabled=true;
 if(result.Contains("\r\n")||result.Length>115)MessageBox.Show(this,result,name);
 });
 }
 void ToolsPage(){
 Btn(main,"Load history",580,26,158,()=>Go(11));
 TestRow(88,"Drive health","Windows disk status and rated wear where reported.","Check drives",Drives);
 TestRow(202,"Driver updates","Ask Windows Update for available drivers. Nothing installs.","Check online",Drivers);
 TestRow(316,"Latency and packet loss","Send ten pings to Cloudflare (1.1.1.1).","Test network",PingTest);
 Row(430,"Internet speed","Open Fast.com in your browser. The test uses internet data.","Open test",()=>Process.Start("https://fast.com/"));
 var p=Card(524,126);L(p,"Game performance",18,9,510,32,12,Color.White);
 var stats=L(p,"Import a single-game PresentMon CSV for FPS and frame times. For live FPS, press Win + G and open Performance.",18,42,515,75,10,muted);
 Btn(p,"Open CSV",552,38,142,async delegate{
 using(var dialog=new OpenFileDialog{Filter="PresentMon CSV|*.csv"}){
 if(dialog.ShowDialog(this)!=DialogResult.OK)return;var path=dialog.FileName;
 try{string result=await System.Threading.Tasks.Task.Run(()=>Frames(path));if(!stats.IsDisposed)stats.Text=result;}catch{if(!stats.IsDisposed)stats.Text="Unable to read the capture.";}
 }});
 }

 void Details(){
 Btn(main,"Diagnostics",580,26,158,()=>Go(10));
 var box=Card(91,199);
 L(box,"SYSTEM   /   LIVE",22,11,640,30,10,blue);
 var line=L(box,"Reading system…",22,46,678,43,16,Color.White);
 var storage=L(box,"",22,94,665,42,11,muted);
 var gpu=L(box,"Reading graphics…",22,140,670,40,11,muted);
 var info=Card(303,110);
 var score=L(info,"",22,4,660,32,11,blue);var advice=L(info,"",22,35,660,68,10,Color.White);
 Row(427,"Memory by app","See which processes are using the most physical memory.","View apps",()=>Go(1));
 Row(525,"Cleanup history","Compare available RAM before, just after and one minute later.","History",()=>Go(5));
 L(main,"Changes include other activity on the PC. More available RAM may not improve speed.",26,624,714,67,10,muted);
 long prev=0,all=0;
 var timer=new Timer{Interval=5000};bool busy=false;
 box.Disposed+=delegate{timer.Dispose();};
 Action refresh=async delegate{
 if(!Visible||busy||box.IsDisposed)return;
 ulong[] m=new ulong[8];m[0]=64;long a,k,u;
 double usage=-1;string load="…";
 if(GetSystemTimes(out a,out k,out u)){
 if(all>0&&k+u>all)usage=Math.Max(0,Math.Min(1,1-(a-prev)/(double)(k+u-all)));if(usage>=0)load=usage.ToString("0%");
 prev=a;all=k+u;}
 if(GlobalMemoryStatusEx(m)&&m[1]>0){
 double rate=1-m[2]/(double)m[1];
 if(usage>=0)RecordLoad(usage,rate);line.Text="CPU  "+load+"      RAM  "+rate.ToString("0%")+"      "+GB(m[2])+" available";
 double fraction=1;try{fraction=disk.AvailableFreeSpace/(double)disk.TotalSize;}catch{}
 score.Text=usage<0?"Measuring load…":"Headroom   "+(100-(rate>=.9?40:rate>=.8?20:0)-(usage>=.9?30:usage>=.75?15:0)-(fraction<.1?30:fraction<.2?15:0))+"/100    ·    Based on CPU, RAM and free space";
 advice.Text=fraction<.1?"Your system drive has less than 10% free. Review temporary files and large downloads.":usage>=.9?"CPU usage is high. Check Task Manager for busy apps if this continues.":rate>=.9?"Memory use is high. If apps feel slow, save your work and close unused apps. Trimming may only help briefly.":"Memory has room. Windows can reuse cached data. Leave Auto RAM off if your apps run smoothly.";
 }
 try{storage.Text="System drive   "+GB((ulong)disk.AvailableFreeSpace)+" free of "+GB((ulong)disk.TotalSize)+"     ·     "+Environment.ProcessorCount+" logical processors";}catch{storage.Text="Drive information unavailable";}
 busy=true;
 string result=await System.Threading.Tasks.Task.Run(()=>GraphicsInfo());
 double temperature=await System.Threading.Tasks.Task.Run(()=>CpuHeat());
 if(!gpu.IsDisposed){gpu.Text=result+"   ·   CPU "+(temperature>0?temperature.ToString("0")+" °C":"temp unavailable");Heat(temperature,result);}busy=false;
 };
 timer.Tick+=delegate{refresh();};timer.Start();refresh();
 }
 static string GraphicsInfo(){
 try{
 string path=Path.Combine(Environment.SystemDirectory,"nvidia-smi.exe");
 if(File.Exists(path))using(var proc=Process.Start(new ProcessStartInfo(path,"--query-gpu=utilization.gpu,temperature.gpu --format=csv,noheader,nounits -i 0"){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true})){
 if(proc.WaitForExit(2500)&&proc.ExitCode==0){
 var fields=proc.StandardOutput.ReadToEnd().Trim().Split(',');double temp;int usage;
 if(fields.Length==2&&int.TryParse(fields[0],out usage)&&double.TryParse(fields[1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out temp))
 return "NVIDIA GPU 0     "+usage+"% busy     ·     "+temp.ToString("0")+" °C";
 }}
 }catch{}
 try{using(var query=new System.Management.ManagementObjectSearcher("SELECT UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine"))
 using(var engines=query.Get()){
 int max=-1;foreach(System.Management.ManagementObject item in engines)using(item){max=Math.Max(max,Convert.ToInt32(item["UtilizationPercentage"]));}
 if(max>=0)return "Busiest GPU process engine   "+max+"%    ·    Temperature unavailable";
 }}catch{}
 return "GPU readings unavailable on this system";
 }
 void Gaming(){
 Row(94,"Windows Game Mode","Review the Windows setting for prioritizing games.","Open",()=>Process.Start("ms-settings:gaming-gamemode"));
 Row(194,"Background apps","See which apps use the most RAM before you play.","View apps",()=>Go(1));
 Row(294,"Auto RAM",paused?"Paused until you resume or restart Pulse.":auto?"Pause trimming while you play to avoid memory reloads.":"Automatic memory cleaning is off.",paused?"Resume":auto?"Pause":"Set up",TogglePause);
 Row(394,"Power mode","Higher performance can increase fan noise and heat.","Open",()=>Process.Start("ms-settings:powersleep"));
 Btn(main,"Back to home",26,512,160,()=>Go(0));}

 static GraphicsPath Round(int x,int y,int w,int h,int r){
 var q=new GraphicsPath();int d=r*2;q.AddArc(x,y,d,d,180,90);q.AddArc(x+w-d,y,d,d,270,90);q.AddArc(x+w-d,y+h-d,d,d,0,90);q.AddArc(x,y+h-d,d,d,90,90);q.CloseFigure();return q;}
 class Tile:Panel{
 public Tile(){DoubleBuffered=true;}
 protected override void OnPaintBackground(PaintEventArgs e){
 var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
 using(var path=Round(0,0,Width-1,Height-1,14)){
 using(var b=new SolidBrush(BackColor))g.FillPath(b,path);
 if(BackgroundImage!=null){g.SetClip(path);g.DrawImage(BackgroundImage,0,0,Width,Height);g.ResetClip();}
 using(var p=new Pen(C(0x2a2c2e)))g.DrawPath(p,path);}}}
 class Pill:Button{
 public string sub,hint;public Color accent;bool hover;public int glyph=-1;
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;if(Parent.BackgroundImage==null)g.Clear(Parent.BackColor);else g.DrawImage(Parent.BackgroundImage,-Left,-Top,Parent.Width,Parent.Height);
 using(var path=Round(1,1,Width-3,Height-3,9)){
 using(var b=new SolidBrush(hover?ControlPaint.Light(BackColor,.16f):BackColor))g.FillPath(b,path);
 if(Focused&&ShowFocusCues)g.DrawPath(Pens.White,path);}
 if(sub!=null){
 using(var b=new SolidBrush(Color.FromArgb(26,accent)))using(var r=Round(21,21,51,51,15))g.FillPath(b,r);
 using(var f=new Font("Segoe MDL2 Assets",17))TextRenderer.DrawText(g,((char)glyph).ToString(),f,new Rectangle(21,21,51,51),accent,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
 Type(g,Text,94,19,19,Color.White,true);Type(g,sub,94,49,15,C(0xb4bdc1));
 using(var pen=new Pen(accent,2))g.DrawLines(pen,new[]{new Point(670,40),new Point(677,47),new Point(670,54)});return;}
 if(hint!=null){using(var f=new Font("Segoe UI",10.5f))TextRenderer.DrawText(g,hint+"      ›",f,new Rectangle(385,0,286,Height),C(0xbfc7c7),TextFormatFlags.Right|TextFormatFlags.VerticalCenter);}
 var rect=ClientRectangle;
 if(glyph>=0){rect.X=47;rect.Width-=48;using(var f=new Font("Segoe MDL2 Assets",14))TextRenderer.DrawText(g,((char)glyph).ToString(),f,new Rectangle(10,0,32,Height),ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);}
 TextRenderer.DrawText(g,Text.Trim(),Font,rect,ForeColor,TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|(glyph>=0?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter));}}

 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int value,int size);
 static void Type(Graphics g,string text,float x,float y,float sz,Color color,bool bold=false){
 using(var f=new Font(bold?"Segoe UI Semibold":"Segoe UI",sz,GraphicsUnit.Pixel))
 using(var b=new SolidBrush(color))g.DrawString(text,f,b,x,y,StringFormat.GenericTypographic);}
 static void Arc(Graphics g,int cx,int cy,int radius,int width,double ratio,Color color){
 g.SmoothingMode=SmoothingMode.AntiAlias;
 int steps=radius>55?72:40;
 for(int i=0;i<steps;i++){
 double a=(i*288.0/(steps-1)+126)*Math.PI/180;
 using(var p=new Pen(i<Math.Round(steps*ratio)?color:C(0x3a3c41),radius>55?3.4f:2.7f){StartCap=LineCap.Round,EndCap=LineCap.Round})
 g.DrawLine(p,cx+(float)Math.Cos(a)*(radius-width),cy+(float)Math.Sin(a)*(radius-width),cx+(float)Math.Cos(a)*radius,cy+(float)Math.Sin(a)*radius);}}
 double memRate,cpuRate;
 Panel[] metrics;
 string usedText="",availableText="";
 void Overview(){
 L(main,"Overview",24,18,370,55,24,Color.White);
 var scan=Btn(main,"Scan temp files",580,27,158,()=>Go(2));scan.BackColor=blue;scan.ForeColor=bg;
 var hero=Card(92,222);hero.BackColor=C(0x192422);
 var left=Card(330,126,26,348);var right=Card(330,126,390,348);metrics=new[]{hero,left,right};
 hero.Paint+=(s,e)=>{
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
 using(var clip=Round(1,1,709,219,18)){
 g.SetClip(clip);
 using(var brush=new LinearGradientBrush(new Rectangle(0,0,712,222),C(0x191e20),C(0x17382f),14))g.FillRectangle(brush,0,0,712,222);
 for(int y=0;y<29;y++)for(int x=0;x<53;x++){
 double v=x/52.0,t=y/28.0;
 float yy=(float)(55+155*t+45*Math.Sin(v*6.2+t*2.5)+25*Math.Cos(t*4+v*7));
 float xx=292+x*8;
 if(Math.Pow(xx-559,2)+Math.Pow(yy-112,2)<10500)continue;
 using(var b=new SolidBrush(Color.FromArgb((int)(100*Math.Min(1,v*3)*(1-t)),blue)))g.FillEllipse(b,xx,yy,2,2);}
 g.ResetClip();}
 Type(g,"Memory in use",26,24,16,C(0xb9d4ca),true);
 Type(g,usedText,23,57,47,Color.White,true);
 Type(g,availableText,26,122,15,C(0xc1d5ce));
 using(var b=new SolidBrush(blue))g.FillEllipse(b,28,183,8,8);
 Type(g,paused?"Auto RAM paused":auto?"Auto RAM   ·   "+Rule:"Auto RAM disabled",45,175,15,blue,true);
 Arc(g,559,112,87,18,memRate,blue);
 using(var f=new Font("Segoe UI Semibold",32,GraphicsUnit.Pixel))TextRenderer.DrawText(g,memRate.ToString("0%"),f,new Rectangle(491,81,136,58),Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};
 left.Paint+=(s,e)=>{var g=e.Graphics;Type(g,"CPU usage",22,18,15,muted,true);Type(g,total==0?"…":cpuRate.ToString("0%"),21,42,32,Color.White,true);Type(g,Environment.ProcessorCount+" logical processors",23,90,14,muted);Arc(g,276,66,42,10,cpuRate,C(0xb5acff));};
 right.Paint+=(s,e)=>{var g=e.Graphics;Type(g,"Storage used",22,18,15,muted,true);double rate=1-disk.AvailableFreeSpace/(double)disk.TotalSize;Type(g,rate.ToString("0%"),21,42,32,Color.White,true);Type(g,GB((ulong)disk.AvailableFreeSpace)+" free",23,90,14,muted);Arc(g,276,66,42,10,rate,C(0xffbf87));};
 L(main,"Quick actions",24,470,450,46,15,Color.White);
 var list=Card(522,180);
 string[] actions={"Automatic RAM cleaning","Memory by app","Startup apps"};
 string[] info={paused?"Paused":auto?Rule:"Off","View usage","Manage"};
 int[] targets={6,1,3};
 for(int i=0;i<3;i++){
 int j=i;var b=Btn(list,actions[i],9,7+i*56,694,()=>Go(targets[j]));
 b.Height=54;b.BackColor=panel;((Pill)b).glyph=new[]{0xE945,0xE9D9,0xE7E8}[i];((Pill)b).hint=info[i];}
 Sample();tick.Start();}
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx([In,Out]ulong[] m);
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out long i,out long k,out long u);
 static Color C(int n){return Color.FromArgb(n>>16,n>>8&255,n&255);}
 Color bg=C(0x0f1011),panel=C(0x1b1d1f),blue=C(0x86f2c4),muted=C(0xaab1b3);
 Panel main=new Panel{Left=194,Top=0,Width=780,Height=730,AutoScroll=true};
 Panel chart;
 Label ram,free,tip,cpu;
 Timer tick=new Timer{Interval=3000};
 List<float> samples=new List<float>();
 List<string> logs=new List<string>();
 string[] names={"Overview","Memory","Cleanup","Startup","Optimize","History","Auto RAM"};
 List<Button> menu=new List<Button>();
 int page,high;
 long idle,total;
 DriveInfo disk=new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
 Label L(Control p,string s,int x,int y,int w,int h,float size,Color color){
 var l=new Label{Text=s,Bounds=new Rectangle(x,y,w,h),Font=new Font("Segoe UI",size,size>=13?FontStyle.Bold:FontStyle.Regular),ForeColor=color,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,AutoEllipsis=true};p.Controls.Add(l);return l;}
 Button Btn(Control p,string s,int x,int y,int w,Action a){
 var b=new Pill{Text=s,Bounds=new Rectangle(x,y,w,40),BackColor=C(0x2b2e30),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};b.FlatAppearance.BorderSize=0;
 b.Click+=delegate{try{a();}catch(Exception e){Note(e.Message);}};p.Controls.Add(b);return b;}
 Panel Card(int y,int h,int x=26,int w=712){var p=new Tile{Bounds=new Rectangle(x,y,w,h),BackColor=panel};main.Controls.Add(p);return p;}
 void Row(int y,string title,string desc,string action,Action a){
 var p=Card(y,85);L(p,title,20,9,518,31,12,Color.White).Font=new Font("Segoe UI Semibold",12);L(p,desc,20,36,528,46,10,muted);Btn(p,action,563,22,130,a);}
 Pulse(){
 Text="Pulse";ClientSize=new Size(974,730);StartPosition=FormStartPosition.CenterScreen;BackColor=bg;Font=new Font("Segoe UI Semibold",10.5f);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;AutoScaleMode=AutoScaleMode.Dpi;
 var area=Screen.FromPoint(Cursor.Position).WorkingArea;if(area.Height<780||area.Width<990){AutoScroll=true;ClientSize=new Size(Math.Min(974,area.Width-24),Math.Min(730,area.Height-48));AutoScrollMinSize=new Size(974,730);}
 Controls.Add(main);var side=sidePanel=new Panel{Left=0,Top=0,Width=194,Height=730,BackColor=C(0x141516)};Controls.Add(side);
 L(side,"Pulse",65,21,119,46,20,Color.White);
 side.Paint+=(s,e)=>{e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using(var pen=new Pen(blue,3){LineJoin=LineJoin.Round})e.Graphics.DrawLines(pen,new[]{new Point(22,45),new Point(30,45),new Point(35,31),new Point(42,56),new Point(48,43),new Point(56,43)});};
 L(side,"SYSTEM",22,80,145,22,8,muted);L(side,"AUTOMATION",22,433,160,22,8,muted);
 int[] icons={0xE80F,0xE9D9,0xE74D,0xE7E8,0xE90F,0xE81C,0xE713};
 for(int i=0;i<names.Length;i++){int j=i;var b=Btn(side,"    "+names[i],12,111+i*50+(i==6?52:0),170,()=>Go(j));b.TextAlign=ContentAlignment.MiddleLeft;((Pill)b).glyph=icons[i];menu.Add(b);}
 pauseButton=Btn(side,"",16,579,160,TogglePause);Btn(side,"Hide to tray",16,648,160,ToTray);
 Shown+=delegate{int dark=1;DwmSetWindowAttribute(Handle,20,ref dark,4);};Setup(side);AddNav();LoadSchedule();tick.Tick+=delegate{Sample();};Resize+=delegate{if(WindowState==FormWindowState.Minimized){ToTray();tick.Stop();samples.Clear();high=0;total=0;}else if(page<2)tick.Start();};Go(0);}
 static string GB(ulong b){return (b/1073741824d).ToString("0.0")+" GB";}
 void Sample(){
 ulong[] m=new ulong[8];m[0]=64;if(!GlobalMemoryStatusEx(m))return;
 float used=100f*(m[1]-m[2])/m[1];memRate=used/100;if(page==0){usedText=GB(m[1]-m[2]);availableText=GB(m[2])+" available  /  "+GB(m[1])+" total";}else{ram.Text=GB(m[1]-m[2])+"   /   "+GB(m[1])+"     ·     "+used.ToString("0")+"%";
 free.Text=GB(m[2])+" available     ·     "+GB(m[4])+" remaining commit capacity";
 samples.Add(used);if(samples.Count>21)samples.RemoveAt(0);chart.Invalidate();
 high=used>=90?high+1:0;tip.Text=high>=11?"Sustained high RAM use. Save work and close unused apps.":high>0?"High RAM use. Watching for sustained pressure.":"Memory has headroom. Windows can reuse cached data.";
 }long a,k,u;if(GetSystemTimes(out a,out k,out u)){if(total!=0&&k+u>total){cpuRate=Math.Max(0,Math.Min(1,1-(a-idle)/(double)(k+u-total)));RecordLoad(cpuRate,memRate);if(page!=0)cpu.Text=cpuRate.ToString("0%");}idle=a;total=k+u;}if(page==0&&simple){double space=-1;try{space=disk.AvailableFreeSpace/(double)disk.TotalSize;}catch{}Insights(memRate,cpuRate,space);}if(page==0)foreach(var mtr in metrics)mtr.Invalidate();}
 void Dashboard(){
 var c=Card(89,241);L(c,"MEMORY    /    LAST 60 SECONDS",18,9,600,25,9,blue);ram=L(c,"Reading…",18,31,660,48,20,Color.White);free=L(c,"",18,77,660,23,10,muted);
 chart=new Panel{Bounds=new Rectangle(20,112,670,81)};c.Controls.Add(chart);
 chart.Paint+=(s,e)=>{var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 using(var grid=new Pen(C(0x333847)))for(int j=0;j<5;j++)g.DrawLine(grid,0,j*20,670,j*20);
 using(var pen=new Pen(blue,2))for(int j=1;j<samples.Count;j++){float x=668-(samples.Count-j-1)*33.3f;g.DrawLine(pen,x-33.3f,80-samples[j-1]*.8f,x,80-samples[j]*.8f);}};
 tip=L(c,"",18,199,670,32,10,blue);
 var left=Card(342,90,26,349);L(left,"CPU",18,9,300,27,10,muted);cpu=L(left,"Sampling…",18,37,310,40,18,Color.White);
 var right=Card(342,90,388,350);L(right,"SYSTEM DRIVE    "+disk.Name,18,9,300,27,10,muted);L(right,GB((ulong)disk.AvailableFreeSpace)+" free",18,37,310,40,18,Color.White);
 Sample();tick.Start();}
 void Go(int n){
 if(working)return;if(AutoScroll)AutoScrollPosition=Point.Empty;notice.Hide();tick.Stop();page=n;advancedNav.Visible=!simple;simpleNav.Visible=simple;
 foreach(Control b in simpleNav.Controls)if(b.Tag is int){bool active=(int)b.Tag==n;b.BackColor=active?C(0x243b33):simpleNav.BackColor;b.ForeColor=active?blue:muted;}
 main.SuspendLayout();main.AutoScrollPosition=Point.Empty;while(main.Controls.Count>0)main.Controls[0].Dispose();
 for(int i=0;i<7;i++){menu[i].BackColor=i==n?C(0x22372f):C(0x141516);menu[i].ForeColor=i==n?blue:muted;}
 if(n!=0&&n!=6)L(main,n==11?"Load history":n==10?"Diagnostics":n==9?"PC details":n==8?"Cleanup schedule":n==7?"Gaming settings":names[n],25,15,465,60,23,Color.White);
 if(n==0&&simple)SimpleHome();else if(n==0)Overview();else if(n==1)Dashboard();else{samples.Clear();high=0;total=0;}
 if(n==1){
 Btn(main,"Refresh list",580,25,158,()=>Go(1));
 Row(445,"Largest working sets","Snapshot of physical RAM. Shared data can appear in several apps.","Task Manager",()=>Launch("Taskmgr.exe",false));
 var apps=new List<Tuple<long,string>>();foreach(var p in Process.GetProcesses())using(p){try{if(p.Id!=0)apps.Add(Tuple.Create(p.WorkingSet64,p.ProcessName));}catch{}}
 int y=541;foreach(var a in apps.OrderByDescending(t=>t.Item1).Take(12)){var c=Card(y,42);L(c,a.Item2,16,0,500,42,11,Color.White);L(c,(a.Item1/1048576d).ToString("N0")+" MB",570,0,135,42,11,blue);y+=47;}}
 if(n==2){Btn(main,"Schedule",575,26,164,()=>Go(8));Cleanup();}if(n==8)SchedulePage();
 if(n==3){
 Row(90,"Startup impact","Check enabled apps in Windows. Keep security and hardware utilities enabled.","Manage",()=>Process.Start("ms-settings:startupapps"));
 L(main,"Registered startup entries",26,193,700,40,16,Color.White);L(main,"Run keys can include disabled apps. Check the switches in Windows Settings.",26,236,705,36,10,muted);
 int y=280;foreach(var hive in new[]{Registry.CurrentUser,Registry.LocalMachine})using(var key=hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))if(key!=null)foreach(string name in key.GetValueNames()){L(Card(y,43),name,18,0,675,43,11,Color.White);y+=48;}}
 if(n==4){
 Row(90,"Windows drive optimization","Check current status and choose a drive in Windows Optimize Drives.","Open as admin",()=>Launch("dfrgui.exe",true));
 Row(186,"System cleanup","Review Windows file categories. Deletion here can be permanent.","Open as admin",()=>Launch("cleanmgr.exe",true));
 Row(282,"Game Mode","Check Windows gaming preferences before playing.","Settings",()=>Process.Start("ms-settings:gaming-gamemode"));
 Row(378,"Power mode","Higher performance may increase heat, fan noise and battery use.","Settings",()=>Process.Start("ms-settings:powersleep"));
 Row(570,"PC details","Live CPU, memory, storage and supported graphics readings.","View",()=>Go(9));
 Row(474,"Storage Sense","Configure Windows automatic cleanup. Review Downloads retention first.","Settings",()=>Process.Start("ms-settings:storagesense"));}
 if(n==5){L(main,"Session only   /   Cleared on exit",26,85,690,36,11,muted);int y=133;if(logs.Count==0)L(main,"No actions yet.",26,y,690,44,11,Color.White);foreach(string h in logs){L(Card(y,48),h,16,0,680,48,10,Color.White);y+=54;}}
 if(n==11)Trends();if(n==10)ToolsPage();if(n==9)Details();if(n==6)SettingsRam();if(n==7)Gaming();main.ResumeLayout(true);}
 void Log(string s){if(logs.Count>=100)logs.RemoveAt(99);logs.Insert(0,DateTime.Now.ToShortTimeString()+"     "+s);}
 void Launch(string name,bool admin){
 using(var p=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,name)){UseShellExecute=true,Verb=admin?"runas":"open",WorkingDirectory=Environment.SystemDirectory}))Log("Opened "+name);}
 static bool Safe(string root,FileInfo f){
 f.Refresh();if(!f.Exists||f.LastWriteTimeUtc>DateTime.UtcNow.AddDays(-7)||f.CreationTimeUtc>DateTime.UtcNow.AddDays(-7)||(f.Attributes&(FileAttributes.ReparsePoint|FileAttributes.System|FileAttributes.ReadOnly|FileAttributes.Hidden))!=0)return false;
 if(!f.FullName.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))return false;
 for(var d=f.Directory;d!=null;d=d.Parent)if((d.Attributes&FileAttributes.ReparsePoint)!=0)return false;return true;}
 static List<FileInfo> FindOld(string root){
 var found=new List<FileInfo>();var todo=new Stack<DirectoryInfo>();todo.Push(new DirectoryInfo(root));
 while(todo.Count>0){var d=todo.Pop();try{if((d.Attributes&(FileAttributes.ReparsePoint|FileAttributes.System|FileAttributes.Hidden))!=0)continue;
 foreach(var file in d.EnumerateFiles())try{if(Safe(root,file))found.Add(file);}catch{}
 foreach(var sub in d.EnumerateDirectories())todo.Push(sub);}catch{}}
 return found.OrderByDescending(f=>f.Length).ToList();}
 bool working;
 async void Cleanup(){
 Row(89,"Temporary files","Local Temp files at least 7 days old and unchanged for 7 days.","Recycle Bin",()=>Process.Start("explorer.exe","shell:RecycleBinFolder"));
 string root=TempRoot();
 if(lastResult!=""){L(main,lastResult,26,661,695,37,11,blue);lastResult="";}
 var status=L(main,"Scanning…",26,180,708,40,11,blue);
 List<FileInfo> files;
 try{ files=await System.Threading.Tasks.Task.Run(()=>FindOld(root));}catch{if(!status.IsDisposed)status.Text="Scan failed. Check access to Local Temp.";return;}
 if(status.IsDisposed)return;
 string report=files.Count+" candidates    ·    "+SizeText(files.Sum(f=>f.Length));Log(report);status.Text=report;
 if(files.Count==0){status.Text="All clear. No old temporary files found.";Btn(main,"Back to overview",26,240,170,()=>Go(0));return;}
 var box=new CheckedListBox{Bounds=new Rectangle(26,227,712,330),BackColor=panel,ForeColor=Color.White,BorderStyle=BorderStyle.None,CheckOnClick=true,HorizontalScrollbar=true,IntegralHeight=false};
 main.Controls.Add(box);box.BeginUpdate();foreach(var f in files)box.Items.Add("  "+SizeText(f.Length)+"    |    "+f.FullName.Substring(root.Length+1));box.EndUpdate();
 L(main,"Close apps first. Space is reclaimed after you empty the Recycle Bin.",26,561,710,38,10,muted);
 Btn(main,"Select all",26,609,112,()=>{for(int i=0;i<files.Count;i++)box.SetItemChecked(i,true);});
 Btn(main,"Clear",150,609,90,()=>{for(int i=0;i<files.Count;i++)box.SetItemChecked(i,false);});
 bool reviewed=false;Button recycle=null;recycle=Btn(main,"Recycle selected",546,609,192,async ()=>{
 if(working)return;
 var selected=box.CheckedIndices.Cast<int>().Select(i=>files[i]).ToArray();
 if(selected.Length==0)return;
 if(!reviewed){reviewed=true;status.Text="Send "+selected.Length+" files to the Recycle Bin? Change your selection to cancel.";recycle.Text="Confirm recycle";return;}
 status.Text="Recycling selected files…";status.Refresh();working=true;Enabled=false;int count=0;try{
 foreach(var f in selected){try{if(RecycleOld(root,f))count++;}
 catch(OperationCanceledException){break;}catch{}await System.Threading.Tasks.Task.Delay(1);}
 }finally{working=false;Enabled=true;}
 string msg=count+" recycled"+(selected.Length==count?".":"    "+(selected.Length-count)+" skipped (locked, changed or unavailable).");lastResult=msg;Go(2);if(count>0)Quiet(msg);else Log(msg);});
 recycle.Enabled=false;recycle.ForeColor=muted;
 long bytes=0;int picked=0;
 box.ItemCheck+=(s,e)=>{reviewed=false;recycle.Text="Recycle selected";int sign=e.NewValue==CheckState.Checked?1:-1;picked+=sign;bytes+=files[e.Index].Length*sign;
 recycle.Enabled=picked>0;recycle.BackColor=picked>0?blue:C(0x2b2e30);recycle.ForeColor=picked>0?bg:muted;
 status.Text=picked==0?report:picked+" of "+files.Count+" selected    ·    "+SizeText(bytes);};}
 
 [DllImport("psapi.dll")]static extern bool EmptyWorkingSet(IntPtr h);
 [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(int rights,bool inherit,int pid);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr w);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern int GetWindowThreadProcessId(IntPtr w,out int id);
 static bool Trim(int pid){
 var h=OpenProcess(0x1100,false,pid);if(h==IntPtr.Zero)return false;
 try{return EmptyWorkingSet(h);}finally{CloseHandle(h);}}
 static int Clean(){
 int count=0;using(var me=Process.GetCurrentProcess()){
 foreach(var p in Process.GetProcesses())using(p)try{
 if(p.Id==me.Id||p.SessionId!=me.SessionId||p.WorkingSet64<67108864)continue;
 var w=p.MainWindowHandle;if(w==IntPtr.Zero||!IsIconic(w))continue;
 string name=p.ProcessName.ToLowerInvariant();if(name=="explorer"||name=="cod"||name.StartsWith("cod2")||name=="modernwarfare")continue;
 int active,owner;GetWindowThreadProcessId(GetForegroundWindow(),out active);GetWindowThreadProcessId(w,out owner);
 if(active!=p.Id&&owner==p.Id&&IsIconic(w)&&Trim(p.Id))count++;
 }catch{}}
 return count;}
 Timer watch=new Timer{Interval=15000};
 NotifyIcon tray=new NotifyIcon();
 bool auto=false,quit,running;
 int limit=90;
 long next;
 int modeRam,minutes=15;
 string Rule {get{return modeRam==0?limit+"%":modeRam==1?minutes+" min":limit+"% / "+minutes+" min";}}
 static bool Ready(int mode,double pct,int threshold,long now,int interval,ref long due){
 if(now<due)return false;
 if(mode==0&&pct<threshold)return false;
 due=now+TimeSpan.FromMinutes(mode==0?5:interval).Ticks;
 return mode==1||pct>=threshold;
 }
 void ResetClock(){next=modeRam==0?0:DateTime.UtcNow.AddMinutes(minutes).Ticks;}
 Icon normalIcon,dotIcon;
 string pending="";
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr h);
 void Quiet(string msg){
 if(Visible&&ContainsFocus){Note(msg);return;}
 Log(msg);pending=msg;tray.Text="Pulse | "+msg.Substring(0,Math.Min(53,msg.Length));
 if(dotIcon!=null)tray.Icon=dotIcon;
 }
 void ReadNotice(){
 if(pending==""||notice==null)return;
 notice.Text="    "+pending;pending="";tray.Icon=normalIcon;Status();
 notice.Show();notice.BringToFront();hideNote.Stop();hideNote.Start();
 }
 async void Measure(ulong before,int count){
 ulong[] m=new ulong[8];m[0]=64;
 string summary=count+" minimized "+(count==1?"app":"apps")+" trimmed";
 if(GlobalMemoryStatusEx(m))summary+="   ·   Available "+GB(before)+" → "+GB(m[2]);
 Quiet(summary);
 await System.Threading.Tasks.Task.Delay(60000);
 if(!IsDisposed&&GlobalMemoryStatusEx(m))Log("Available RAM after 1 min   ·   "+GB(m[2])+"   (before "+GB(before)+")");
 }

 Label state;
 const string key=@"HKEY_CURRENT_USER\Software\PulseCleaner";
 static bool Due(bool enabled,double pct,int threshold,long now,long allowed){return enabled&&pct>=threshold&&now>=allowed;}
 ToolStripItem pauseItem;
 Button pauseButton,quickPause;
 bool paused;
 void TogglePause(){
 if(!auto){RestorePulse();if(page!=6)Go(6);return;}
 paused=!paused;if(!paused&&modeRam!=0)ResetClock();Status();Log(paused?"Auto RAM paused until resumed or restarted":"Auto RAM resumed");
 if(page==0||page==7){Go(page);if(!Visible)tick.Stop();}}
 void Status(){
 pauseItem.Text=pauseButton.Text=!auto?"Set up Auto RAM":paused?"Resume Auto RAM":"Pause Auto RAM";
 if(quickPause!=null)quickPause.Text=pauseButton.Text;string s=paused?"Auto RAM paused":auto?"On   ·   "+Rule:"Auto RAM off";
 state.Text=s;tray.Text="Pulse  |  "+s;watch.Enabled=auto&&!paused;}
 void RestorePulse(){Show();WindowState=FormWindowState.Normal;Activate();if(page<2)tick.Start();}
 void Setup(Panel side){
 try{simple=(int)Registry.GetValue(key,"Simple",1)!=0;limit=Math.Max(1,Math.Min(100,(int)Registry.GetValue(key,"Threshold",90)));auto=(int)Registry.GetValue(key,"Enabled",0)!=0;}catch{}
 state=L(side,"",20,543,169,33,10,blue);
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);tray.Icon=new Icon(Icon,16,16);
 var menuTray=new ContextMenuStrip();menuTray.Items.Add("Open Pulse",null,delegate{RestorePulse();});
 menuTray.Items.Add("Scan temporary files",null,delegate{RestorePulse();if(page!=2)Go(2);});
 menuTray.Items.Add(new ToolStripSeparator());
 pauseItem=menuTray.Items.Add("Pause Auto RAM",null,delegate{TogglePause();});
 menuTray.Items.Add("RAM settings",null,delegate{RestorePulse();Go(6);});
 menuTray.Items.Add(new ToolStripSeparator());
 menuTray.Items.Add("Exit Pulse",null,delegate{if(!working){quit=true;Close();}});
 tray.ContextMenuStrip=menuTray;tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)RestorePulse();};tray.Visible=true;
 FormClosing+=(s,e)=>{if(working&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;return;}if(!quit&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;ToTray();}};
 FormClosed+=delegate{schedule.Dispose();hideNote.Dispose();watch.Dispose();tick.Dispose();tray.Visible=false;tray.Dispose();menuTray.Dispose();};
 try{
 modeRam=Math.Max(0,Math.Min(2,(int)Registry.GetValue(key,"RamMode",0)));
 minutes=Math.Max(5,Math.Min(1440,(int)Registry.GetValue(key,"Minutes",15)));
 }catch{}
 normalIcon=tray.Icon;
 try{using(var bmp=normalIcon.ToBitmap()){
 using(var g=Graphics.FromImage(bmp)){g.FillEllipse(Brushes.Black,6,6,10,10);g.FillEllipse(Brushes.Aquamarine,7,7,8,8);}
 var h=bmp.GetHicon();try{dotIcon=(Icon)Icon.FromHandle(h).Clone();}finally{DestroyIcon(h);}
 }}catch{}
 Activated+=delegate{ReadNotice();};
 FormClosed+=delegate{if(dotIcon!=null)dotIcon.Dispose();normalIcon.Dispose();};
 ResetClock();watch.Tick+=delegate{CheckRam();};Status();}
 void ToTray(){tick.Stop();samples.Clear();total=0;high=0;Hide();}
 async void CheckRam(){
 if(running||working||paused||!auto)return;
 ulong[] m=new ulong[8];m[0]=64;if(!GlobalMemoryStatusEx(m)||m[1]==0)return;
 double pct=100.0*(m[1]-m[2])/m[1];long now=DateTime.UtcNow.Ticks;
 if(!Ready(modeRam,pct,limit,now,minutes,ref next))return;
 running=true;
 try{int n=await System.Threading.Tasks.Task.Run(()=>Clean());if(!IsDisposed){if(n>0)Measure(m[2],n);else Log("No eligible minimized apps to trim.");}}
 catch{if(!IsDisposed)Log("RAM cleanup unavailable");}finally{running=false;}}
 class Switch:CheckBox{
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent.BackColor);
 TextRenderer.DrawText(g,Text,Font,ClientRectangle,Color.White,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
 using(var q=Round(Width-54,6,51,26,13))using(var b=new SolidBrush(Checked?C(0x33ae81):C(0x46516a)))g.FillPath(b,q);
 g.FillEllipse(Brushes.White,Checked?Width-26:Width-51,9,20,20);
 if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);}}
 void SettingsRam(){
 L(main,"Auto RAM",24,18,370,55,24,Color.White);Btn(main,"Memory details",575,26,164,()=>Go(1));
 var p=Card(86,333);
 var enable=new Switch{Text="Automatic RAM cleaning",Checked=auto,ForeColor=Color.White,Bounds=new Rectangle(20,15,666,38),Font=new Font("Segoe UI",13,FontStyle.Bold)};p.Controls.Add(enable);
 var thresholdCaption=L(p,"Start cleaning when memory use reaches",22,63,500,36,11,muted);
 var num=new NumericUpDown{Minimum=1,Maximum=100,Value=limit,Bounds=new Rectangle(560,108,86,40),Font=new Font("Segoe UI",16),BackColor=bg,ForeColor=blue};num.Visible=false;p.Controls.Add(num);var display=new TextBox{Text=limit.ToString(),Bounds=new Rectangle(540,102,78,44),Font=new Font("Segoe UI Semibold",23),ForeColor=blue,BackColor=panel,BorderStyle=BorderStyle.None,TextAlign=HorizontalAlignment.Right,MaxLength=3};p.Controls.Add(display);L(p,"%",618,97,65,52,21,blue);display.Leave+=delegate{int v;if(int.TryParse(display.Text,out v))num.Value=Math.Max(1,Math.Min(100,v));display.Text=num.Value.ToString();};display.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;enable.Focus();}};
 var saved=L(p,"",198,276,490,42,11,blue);
 var slider=new Panel{Bounds=new Rectangle(21,104,505,40),Cursor=Cursors.Hand};p.Controls.Add(slider);
 slider.Paint+=(s,e)=>{var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float x=10+485*(float)(num.Value-1)/99;
 using(var track=new Pen(C(0x353d51),6))g.DrawLine(track,10,20,495,20);
 using(var fill=new Pen(blue,6))g.DrawLine(fill,10,20,x,20);
 g.FillEllipse(Brushes.White,x-8,12,16,16);};
 MouseEventHandler drag=(s,e)=>{if(e.Button==MouseButtons.Left){if(display.Focused)enable.Focus();num.Value=Math.Max(1,Math.Min(100,1+(int)Math.Round(99*(e.X-10)/485d)));}};
 slider.TabStop=true;slider.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Oemplus||e.KeyCode==Keys.Add)num.Value=Math.Min(100,num.Value+1);if(e.KeyCode==Keys.OemMinus||e.KeyCode==Keys.Subtract)num.Value=Math.Max(1,num.Value-1);};slider.MouseDown+=drag;slider.MouseMove+=drag;
 num.ValueChanged+=delegate{display.Text=num.Value.ToString();slider.Invalidate();saved.Text="Unsaved changes";};enable.CheckedChanged+=delegate{saved.Text="Unsaved changes";};
 var choice=new ComboBox{FlatStyle=FlatStyle.Flat,BackColor=C(0x34433f),ForeColor=Color.White,DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(22,164,218,36),AccessibleName="Cleaning trigger"};
 choice.Items.AddRange(new object[]{"RAM usage only","Timer only","Timer + RAM usage"});choice.SelectedIndex=modeRam;p.Controls.Add(choice);
 var interval=new NumericUpDown{BackColor=C(0x34433f),ForeColor=Color.White,Minimum=5,Maximum=1440,Value=minutes,Increment=5,Bounds=new Rectangle(365,164,102,36),AccessibleName="Interval in minutes"};
 p.Controls.Add(interval);var every=L(p,"Every",298,158,65,38,11,muted);var unit=L(p,"minutes",479,158,180,38,11,muted);
 var hint=L(p,"",22,202,670,64,10,muted);
 Action explain=delegate{
 int i=choice.SelectedIndex;slider.Enabled=display.Enabled=i!=1;thresholdCaption.Text=i==1?"Timer only ignores the RAM threshold.":"Start cleaning when memory use reaches";interval.Enabled=i!=0;every.ForeColor=unit.ForeColor=i==0?muted:Color.White;
 hint.Text=i==0?"Check RAM every 15 seconds. Wait at least 5 minutes between trims.":i==1?"Trim on the timer even when RAM use is low. Frequent trims may slow apps.":"Check RAM at each interval. Skip the trim if usage is below your limit.";
 };
 explain();choice.SelectedIndexChanged+=delegate{explain();saved.Text="Unsaved changes";};
 interval.ValueChanged+=delegate{saved.Text="Unsaved changes";};
 int confirmed=-1;Btn(p,"Save settings",22,276,160,()=>{int value=(int)num.Value;
 if(enable.Checked&&choice.SelectedIndex!=1&&value<75&&confirmed!=value){confirmed=value;saved.Text="Frequent cleaning can slow apps. Save again to confirm.";return;}
 Registry.SetValue(key,"RamMode",choice.SelectedIndex);Registry.SetValue(key,"Minutes",(int)interval.Value);
 Registry.SetValue(key,"Threshold",value);Registry.SetValue(key,"Enabled",enable.Checked?1:0);
 modeRam=choice.SelectedIndex;minutes=(int)interval.Value;limit=value;auto=enable.Checked;paused=false;ResetClock();Status();saved.Text="Saved   ·   "+state.Text;});
 
 var rules=Card(430,111);
 L(rules,"Timer",22,3,200,32,12,blue);L(rules,"Starts on save, launch or resume. Keep Pulse running.",216,3,480,32,11,muted);
 L(rules,"Eligible apps",22,38,200,32,12,Color.White);L(rules,"Trim minimized apps using at least 64 MB.",216,38,480,32,11,muted);
 L(rules,"After cleaning",22,73,200,32,12,Color.White);L(rules,"Apps may reload data. Check History for results.",216,73,480,32,11,muted);
 Row(546,"Background mode","Minimize or close to keep Pulse in the system tray. Click its icon to reopen.","Hide to tray",()=>ToTray());
 Btn(main,"History",575,650,160,()=>Go(5));Btn(main,"Exit Pulse",26,650,140,()=>{quit=true;Close();});}
 [STAThread]static void Main(string[] args){
bool first;
using(var signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\PulseOpenDashboard_1"))
using(var guard=new System.Threading.Mutex(true,@"Local\PulseCleaner_1",out first)){
if(!first){signal.Set();return;}
Application.EnableVisualStyles();using(var app=new Pulse()){
var handle=app.Handle;
var wait=System.Threading.ThreadPool.RegisterWaitForSingleObject(signal,delegate(object o,bool t){try{app.BeginInvoke((Action)app.RestorePulse);}catch(InvalidOperationException){}},null,-1,false);
if(args.Length==1 && args[0]=="--tray")app.Shown+=delegate{app.ToTray();};
Application.Run(app);wait.Unregister(null);}}}}












