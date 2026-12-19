using System;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;

class Rad {
 static string LinkPath(){
  var dir=Environment.GetFolderPath(Environment.SpecialFolder.Startup);
  if(String.IsNullOrEmpty(dir))throw new Exception("Autostartordner nicht gefunden.");
  return System.IO.Path.Combine(dir,"Medienrad Sync.lnk");
 }
 static bool Shortcut(string path,bool toggle){
  bool exists=System.IO.File.Exists(path);
  if(!exists&&!toggle)return false;
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
  dynamic link=null;
  try{
   link=shell.CreateShortcut(path);
   if(exists){
    bool ours=String.Equals((string)link.TargetPath,Application.ExecutablePath,StringComparison.OrdinalIgnoreCase)&&(string)link.Arguments=="--login";
    if(!toggle)return ours;
    if(!ours)throw new Exception("Andere Verknüpfung vorhanden. Bitte in shell:startup prüfen.");
    System.IO.File.Delete(path);return false;
   }
   link.TargetPath=Application.ExecutablePath;
   link.Arguments="--login";
   link.WorkingDirectory=Application.StartupPath;
   link.Description="Medienrad Sync";
   link.Save();
   return System.IO.File.Exists(path);
  }finally{if(link!=null)Marshal.ReleaseComObject((object)link);Marshal.ReleaseComObject((object)shell);}
 }
 static bool SwitchOld(){
  string[] hashes={"CF78C5C6401FA896C59456065A0811B4A40377A4B4B34C260ABC0D3BA276CACA","19A9250E897AB6557F2EBDC48F171E84F306A3C7F6AE068F3CBE8C16C8612128","712B00A38BA6CAFAFA05753A202542C9CC23DA4CC1159A6D7D2FFE69042FE038","1B6D7FEA8C4DB85C10070B2ABC91479D33DAA155C566E8F9207A40D90EF71466","22B21681CCE022B109E8982C3EFA78FA0A87F8B33B68FB2B5EC8AC3BC8B65671","FFA5E9DCF2815377315F36E46D91E127350521B950DA6B07C7943D93DC7A0462"};
  foreach(var name in new[]{"Medienrad","MedienradPlus","PlayerRad","Medienrad10","MedienradAero","MedienradSync"})
   foreach(var p in Process.GetProcessesByName(name))using(p){
    try{
     if(p.SessionId!=Process.GetCurrentProcess().SessionId)continue;
     using(var sha=System.Security.Cryptography.SHA256.Create())
     using(var stream=System.IO.File.OpenRead(p.MainModule.FileName))
      if(!hashes.Contains(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")))continue;
     if(MessageBox.Show(name+".exe läuft noch. Alte Version beenden und Medienrad Sync starten?","Medienrad Sync",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return false;
     p.Kill();p.WaitForExit(3000);
    }catch(Exception e){MessageBox.Show(e.Message);return false;}
   }
  return true;
 }
 const int amount=10;
 static bool overlay=true;
 static string prefs=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MedienradPlus.ini");
 
 static void Save(){try{System.IO.File.WriteAllLines(prefs,new[]{amount.ToString(),overlay.ToString()});}catch{status="Speichern fehlgeschlagen";}}
 static int before,level;
 static string app;
 static float Next(float value,int delta){return Math.Max(0,Math.Min(1,value+delta*amount/100f));}
 class Reading{
  public int value,start; public string title;
  public Reading(int v,int s,string t){value=v;start=s;title=t;}
 }
 static volatile Reading current;
 static Reading flash;
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr h);
 static Icon Number(int n){
  using(var b=new Bitmap(32,32))
  using(var g=Graphics.FromImage(b))
  using(var f=new Font("Arial",n==100?18:26,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var sf=new StringFormat(StringFormat.GenericTypographic){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
   g.Clear(Color.Black);
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   g.DrawString(n<0?"♪":n.ToString(),f,Brushes.White,new RectangleF(0,0,32,31),sf);
   
   IntPtr h=b.GetHicon();
   try{using(var i=Icon.FromHandle(h))return (Icon)i.Clone();}finally{DestroyIcon(h);}
  }
 }
 class Hud:Form{
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x080800A0;return p;}}
  Reading item;
  Stopwatch age=new Stopwatch();
  public Hud(){
   FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;
   BackColor=Color.FromArgb(12,14,18);Opacity=0.80;StartPosition=FormStartPosition.Manual;
   ClientSize=new Size(268,50);
  }
  public void Tick(){
   var r=Interlocked.Exchange(ref flash,null);
   if(!overlay){Hide();return;}
   if(r!=null){
    if(r.value<0){Hide();return;} Opacity=0.80;
    item=r;age.Restart();
    if(!Visible){var area=Screen.PrimaryScreen.WorkingArea;Location=new Point(area.Left+(area.Width-Width)/2,area.Top+40);Show();}
    Invalidate();
   }else if(Visible){long ms=age.ElapsedMilliseconds;if(ms>=1350)Hide();else if(ms>1100)Opacity=0.8*(1350-ms)/250.0;}
  }
  protected override void OnPaint(PaintEventArgs e){
   if(item!=null)DrawLevel(e.Graphics,item.value);
  }
  public static void DrawLevel(Graphics g,int value){
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   float x=20+228*value/100f;
   using(var track=new Pen(Color.FromArgb(147,154,163),4))
   using(var fill=new Pen(Color.FromArgb(58,176,255),4))
   using(var thumb=new SolidBrush(Color.FromArgb(105,200,255))){
    track.StartCap=track.EndCap=fill.StartCap=fill.EndCap=System.Drawing.Drawing2D.LineCap.Round;
    g.DrawLine(track,20,25,248,25);
    if(value>0)g.DrawLine(fill,20,25,x,25);
    g.FillRectangle(thumb,x-3,17,6,16);
    g.FillEllipse(thumb,x-3,14,6,6);
    g.FillEllipse(thumb,x-3,30,6,6);
   }
  }
 }
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Devices {void Skip(); void Default(int flow,int role,out Device dev);}
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Device {void Activate(ref Guid id,int ctx,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object obj);}
 [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Sessions {void A();void B();void List(out Items items);}
 [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Items {void Count(out int n);void Get(int i,[MarshalAs(UnmanagedType.IUnknown)]out object item);}
 [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Info {void State(out int state);void A();void B();void C();void D();void E();void F();void G();void H();void I();void J();void Pid(out int pid);}
 [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Volume {void Set(float value,IntPtr context);void Get(out float value);}
 static string[] known={"spotify","msedge","chrome","firefox","brave","vivaldi","opera","vlc","musicbee","foobar2000","tidal","deezer","applemusic","zunemusic","soundcloud"};
 static void Release(object obj){if(obj!=null)Marshal.ReleaseComObject(obj);}
 static int shared=-1;
 static string file=prefs+".volume";
 static int LoadLevel(string path){
  try{int v=int.Parse(System.IO.File.ReadAllText(path));if(v>=0&&v<=100)return v;}catch{}
  return -1;
 }
 static void Store(string path,int v){
  System.IO.File.WriteAllText(path+".tmp",v.ToString());
  if(System.IO.File.Exists(path))System.IO.File.Replace(path+".tmp",path,null);
  else System.IO.File.Move(path+".tmp",path);
 }
 static int Target(int saved,int baseline,int d){
  if(saved<0&&baseline<0)return -1;
  return Math.Max(0,Math.Min(100,(saved<0?baseline:saved)+amount*d));
 }
 static string Adjust(int delta,bool test){
  int baseline=-1;bool failed=false;bool saveError=false;
  Devices devices=null;Device device=null;object sessions=null;Items items=null;
  var list=new System.Collections.Generic.List<Tuple<string,object>>();
  try{
   devices=(Devices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
   devices.Default(0,1,out device);
   Guid g=typeof(Sessions).GUID;
   device.Activate(ref g,23,IntPtr.Zero,out sessions);
   ((Sessions)sessions).List(out items);
   int n;items.Count(out n);
   for(int i=0;i<n;i++){
    object o=null;
    try{
     items.Get(i,out o);int state,pid;var info=(Info)o;
     info.State(out state);info.Pid(out pid);
     if(pid<=0||state==2)continue;
     string name;
     using(var p=Process.GetProcessById(pid))name=p.ProcessName.ToLowerInvariant();
     if(known.Contains(name)){
      float v;((Volume)o).Get(out v);
      int percent=(int)Math.Round(v*100);
      if(state==1)baseline=baseline<0?percent:Math.Min(baseline,percent);
      if(test)Console.WriteLine(name+" "+state+" "+percent);
      list.Add(Tuple.Create(name,o));o=null;
     }
    }catch(ArgumentException){}catch(COMException){}finally{Release(o);}
   }
   before=shared<0?baseline:shared;
   level=Target(shared,baseline,delta);
   app="Medien";
   if(level<0)return "Zum Einrichten Medien abspielen";
   if(shared<0&&delta==0)return "Erster Dreh übernimmt "+baseline+" % als Basis";
   if(!test && shared!=level){
    shared=level;
    try{Store(file,shared);}catch{saveError=true;}
   }
   foreach(var pair in list){
    try{
     var vol=(Volume)pair.Item2;float v;vol.Get(out v);
     if(!test && Math.Abs(v-level/100f)>0.0001f)vol.Set(level/100f,IntPtr.Zero);
    }catch(COMException){failed=true;}
   }
   return "Medien "+level+" %"+(saveError?" (Speichern fehlgeschlagen)":failed?" (erneuter Versuch)":"");
  }finally{foreach(var p in list)Release(p.Item2);Release(items);Release(sessions);Release(device);Release(devices);}
 }
 delegate IntPtr Proc(int code,IntPtr w,IntPtr l);
 [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetWindowsHookEx(int type,Proc cb,IntPtr mod,int tid);
 [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr h,int code,IntPtr w,IntPtr l);
 [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr h);
 [DllImport("kernel32.dll")]static extern IntPtr GetModuleHandle(string name);
 static Proc callback=Key;
 static int steps;
 static volatile string status="Bereit";
 static volatile bool paused;
 static IntPtr Key(int code,IntPtr w,IntPtr l){
  if(code>=0&&!paused){
   int vk=Marshal.ReadInt32(l);
   if(vk==174||vk==175){
    if(w.ToInt32()==256||w.ToInt32()==260)Interlocked.Add(ref steps,vk==175?1:-1);
    return new IntPtr(1);
   }
  }
  return CallNextHookEx(IntPtr.Zero,code,w,l);
 }
 static void Worker(){
  shared=LoadLevel(file);
  var poll=Stopwatch.StartNew(); bool initial=true;while(true){
   Thread.Sleep(20);
   int d=Interlocked.Exchange(ref steps,0);
   if(paused||(!initial&&d==0&&poll.ElapsedMilliseconds<150))continue;
   initial=false;poll.Restart();level=-1;
   try{status=Adjust(d,false);}catch(Exception ex){level=-1;status="Fehler "+ex.GetBaseException().Message;}
   var r=new Reading(level,before,level<0?status:app);
   current=r;if(d!=0)Interlocked.Exchange(ref flash,r);
  }
 }
 [STAThread] static void Main(string[] args){
  if(args.Contains("--test")){
   string tmp=System.IO.Path.GetFullPath("work/"+Guid.NewGuid()+".lnk");
   if(!Shortcut(tmp,true)||!Shortcut(tmp,false)||Shortcut(tmp,true)||System.IO.File.Exists(tmp))throw new Exception("Shortcut");Console.WriteLine("OK Shortcut");
   if(Next(0,10)!=1||Next(1,-21)!=0||Next(0,1)!=0.10f)throw new Exception();foreach(int n in new[]{-1,0,10,55,99,100})using(var ic=Number(n))using(var b=ic.ToBitmap())b.Save("work/icon"+n+".png");using(var bmp=new Bitmap(268,50))using(var g=Graphics.FromImage(bmp)){g.Clear(Color.FromArgb(12,14,18));Hud.DrawLevel(g,60);bmp.Save("work/hud.png");}var ptr=Marshal.AllocHGlobal(4);
   foreach(int vk in new[]{175,174}){
    Marshal.WriteInt32(ptr,vk);
    for(int i=0;i<(vk==175?1000:777);i++){
     Key(0,(IntPtr)256,ptr);Key(0,(IntPtr)257,ptr);
    }
   }
   Marshal.FreeHGlobal(ptr);
   if(Interlocked.Exchange(ref steps,0)!=223)throw new Exception("Test");
   Console.WriteLine("OK 1000 - 777 = 223");
   var thread=new Thread(delegate(){
    string path="work/test.level";Store(path,30);int yt=Target(LoadLevel(path),100,0);Store(path,Target(yt,100,2));if(yt!=30||Target(LoadLevel(path),30,0)!=50||Target(0,100,0)!=0||Target(100,30,1)!=100||known.Contains("discord"))throw new Exception("Sync");Console.WriteLine("OK 30 -> 30 -> 50 -> 50");
    try{Console.WriteLine(Adjust(0,true));}catch(Exception e){Console.WriteLine(e);}
   });thread.Start();thread.Join();return;
  }
  bool first;
  using(var open=new EventWaitHandle(false,EventResetMode.AutoReset,"MedienradOrdner_ShowMenu",out first))
  using(var mutex=new Mutex(false,"Medienrad_Huntsman_15")){
   if(!first){if(!args.Contains("--login"))open.Set();return;}
   if(!SwitchOld())return;
   try{if(!mutex.WaitOne(500)){MessageBox.Show("Eine andere Medienrad-Version ist aktiv.");return;}}catch(AbandonedMutexException){}
   try{overlay=bool.Parse(System.IO.File.ReadAllLines(prefs)[1]);}catch{}
   Application.EnableVisualStyles();
   var menu=new ContextMenuStrip();
   var label=menu.Items.Add("Bereit");label.Enabled=false;
   menu.Items.Add("10 Prozentpunkte pro Schritt").Enabled=false;
   var auto=new ToolStripMenuItem("Mit Windows starten");
   menu.Opening+=delegate{try{auto.Checked=Shortcut(LinkPath(),false);}catch{auto.Checked=false;}};
   auto.Click+=delegate{
    try{auto.Checked=Shortcut(LinkPath(),true);}catch(Exception e){MessageBox.Show(e.Message);}
   };
   menu.Items.Add(auto);
   var osd=new ToolStripMenuItem("Einblendung beim Drehen"){Checked=overlay,CheckOnClick=true};
   osd.Click+=delegate{overlay=osd.Checked;Save();};menu.Items.Add(osd);
   var toggle=menu.Items.Add("Pausieren");
   toggle.Click+=delegate{paused=!paused;toggle.Text=paused?"Fortsetzen":"Pausieren";};
   menu.Items.Add("Beenden",null,delegate{Application.Exit();});
   using(var hud=new Hud())
   using(var initialIcon=Number(-1))
   using(var tray=new NotifyIcon{Icon=initialIcon,Text="Medienrad Sync",ContextMenuStrip=menu,Visible=true}){
    var timer=new System.Windows.Forms.Timer{Interval=32};
    Icon icon=null;int last=-2;
    bool showMenu=!args.Contains("--login");
    tray.MouseClick+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)open.Set();};
    timer.Tick+=delegate{if(showMenu||open.WaitOne(0)){showMenu=false;menu.Show(Cursor.Position);}hud.Tick();var r=current;int val=paused||r==null?-1:r.value;
    if(val!=last){var next=Number(val);tray.Icon=next;if(icon!=null)icon.Dispose();icon=next;last=val;}
    if(label.Text!=status)label.Text=status;string s="Medienrad Sync: "+(paused?"Pausiert":status);s=s.Substring(0,Math.Min(63,s.Length));if(tray.Text!=s)tray.Text=s;};
    timer.Start();
    var hook=SetWindowsHookEx(13,callback,GetModuleHandle(null),0);
    if(hook==IntPtr.Zero){MessageBox.Show("Tastatur-Hook konnte nicht eingerichtet werden.");return;}
    new Thread(Worker){IsBackground=true}.Start();
    try{Application.Run();}finally{UnhookWindowsHookEx(hook);tray.Visible=false;if(icon!=null)icon.Dispose();}
   }
  }
 }
}







