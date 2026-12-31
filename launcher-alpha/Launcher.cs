using System;
using System.IO;
using System.Net;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
class Release {
 public string Version; public List<Entry> Files=new List<Entry>();
}
class Entry {public string Path,Hash; }
partial class Launcher:Form {
 static readonly string[] Managed={"Mods/StumbleEXE.dll","UserData/SkinEditor-dev/SkinEditor.dll","Plugins/ShopNavigationFix.dll","Plugins/ExeAjustes.dll","UserData/EXE-Unique/unique.dat","UserData/EXE-Unique/PHANTEXE.png"};
 static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StumbleEXELauncher");
 static string Game=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Game"),Feed="";
 static string Pub="<RSAKeyValue><Modulus>xeTwGLDU1VtWfXEq4FlKL2GFYwUTIF/jvE5/0wsR7dA2xZUG6FWfX69ZgZuS8FkHnuux0+Nk2TcjKv+C9PfB/la3Rj+iYX/Eyvw56TocFG/0JibCLbDQlmUSv0TY0lcFQNF+B/BvquLtAPmKSjLX/Vyso0RyJ66mvZeMrYjzX0vtb9zLsHyWnKZVV5GhDbsX/PkiMgUbV1GNVRC5laab9nPn1ffM+Oj1H5TH6rjy+DKwh61q+l1VJAu9I3xRwRJoFzPqIDN0GWYCFTwFfO+X5h1jiTad/8SrAj2Z+xK8hf7WMkS3Mj3Fvm/gAe2rLxfwaNS2g9ZzNZY+nftUprEQiQ==</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
 static Color Bg=Color.FromArgb(21,23,27), PanelBg=Color.FromArgb(32,35,41), Red=Color.FromArgb(247,66,72), Muted=Color.FromArgb(163,175,191);
 Panel body; Label status,detail; Button play; TextBox logs; bool busy;
 static string Config=Path.Combine(Home,"settings.txt");
 static string VersionFile=Path.Combine(Home,"version.txt");
 static string SafePath(string root,string rel){if(!Managed.Contains(rel))throw new Exception("File is not on the allowed list.");return Path.Combine(root,rel.Replace('/',Path.DirectorySeparatorChar));}
 static string Hash(string p){using(var s=File.OpenRead(p))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(s)).Replace("-","").ToLowerInvariant();}
 static byte[] ReadFeed(string feed,string file){Uri u;if(Uri.TryCreate(feed,UriKind.Absolute,out u)&&u.Scheme=="https"){using(var w=new WebClient()){w.Headers[HttpRequestHeader.CacheControl]="no-cache";return w.DownloadData(new Uri(feed.TrimEnd('/')+"/"+file));}}if(Path.IsPathRooted(feed)&&Directory.Exists(feed))return File.ReadAllBytes(Path.Combine(feed,file));throw new Exception("Configure the HTTPS update address in Options.");}
 static byte[] Bundled(string name){using(var s=typeof(Launcher).Assembly.GetManifestResourceStream(name))using(var m=new MemoryStream()){s.CopyTo(m);return m.ToArray();}} static Release ReadRelease(string feed){
  byte[] raw=ReadFeed(feed,"manifest.txt"), sig=Convert.FromBase64String(Encoding.UTF8.GetString(ReadFeed(feed,"manifest.sig")).Trim());
  using(var rsa=new RSACryptoServiceProvider(new CspParameters(24))){rsa.PersistKeyInCsp=false;rsa.FromXmlString(Pub);if(!rsa.VerifyData(raw,CryptoConfig.MapNameToOID("SHA256"),sig))throw new Exception("Invalid update signature.");}
  var lines=Encoding.UTF8.GetString(raw).Trim().Split('\n').Select(x=>x.Trim()).ToArray();
  if(lines.Length!=Managed.Length+1||!lines[0].StartsWith("version="))throw new Exception("Invalid release manifest.");
  var r=new Release{Version=lines[0].Substring(8)};
  foreach(var line in lines.Skip(1)){var parts=line.Split('|');if(parts.Length!=2||!Managed.Contains(parts[0])||!System.Text.RegularExpressions.Regex.IsMatch(parts[1],"^[a-f0-9]{64}$")||r.Files.Any(x=>x.Path==parts[0]))throw new Exception("Invalid release manifest.");r.Files.Add(new Entry{Path=parts[0],Hash=parts[1]});}return r;
 }
 static List<Entry> Changes(Release r,string root){return r.Files.Where(e=>!File.Exists(SafePath(root,e.Path))||Hash(SafePath(root,e.Path))!=e.Hash).ToList();}
 static void Apply(Release r,string root,string feed,Action<string> report){
  if(!File.Exists(Path.Combine(root,"Stumble.exe")))throw new Exception("Select the folder containing Stumble.exe.");
  if(Process.GetProcessesByName("Stumble").Any())throw new Exception("Close the game before updating.");
  var changes=Changes(r,root);string stage=Path.Combine(root,".launcher-stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);var done=new List<Entry>();
  try{
   foreach(var e in changes){report("Downloading "+Path.GetFileName(e.Path));string p=Path.Combine(stage,e.Hash);File.WriteAllBytes(p,ReadFeed(feed,"files/"+e.Hash+".bin"));if(Hash(p)!=e.Hash)throw new Exception("Incorrect file hash: "+e.Path);}
   if(Process.GetProcessesByName("Stumble").Any())throw new Exception("Close the game before updating.");
   foreach(var e in changes){string dest=SafePath(root,e.Path);Directory.CreateDirectory(Path.GetDirectoryName(dest));string src=Path.Combine(stage,e.Hash),backup=Path.Combine(stage,e.Hash+".bak");if(File.Exists(dest))File.Replace(src,dest,backup);else File.Move(src,dest);done.Add(e);}
  }catch{foreach(var e in done.AsEnumerable().Reverse()){string dest=SafePath(root,e.Path),backup=Path.Combine(stage,e.Hash+".bak");if(File.Exists(backup))File.Copy(backup,dest,true);else File.Delete(dest);}throw;}finally{try{Directory.Delete(stage,true);}catch{}}
 }
 static void LoadConfig(){ Directory.CreateDirectory(Home); if(File.Exists(Config)){var a=File.ReadAllLines(Config);if(a.Length>0)Game=a[0];}Feed="https://raw.githubusercontent.com/vega77bet/stumble-exe-releases/main/feed";}
 static void SaveConfig(){File.WriteAllLines(Config,new[]{Game,Feed});}
 [STAThread] static void Main(string[] args){ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12; 
#if DRIVE_TEST
if(args.Length==4&&args[0]=="--drive-test"){Environment.ExitCode=DriveTest(args[1],args[2],args[3]);return;} 
#endif
if(args.Length==2&&args[0]=="--verify-feed"){try{var r=ReadRelease(args[1]);foreach(var e in r.Files){using(var sha=SHA256.Create()){string h=BitConverter.ToString(sha.ComputeHash(ReadFeed(args[1],"files/"+e.Hash+".bin"))).Replace("-","").ToLowerInvariant();if(h!=e.Hash)throw new Exception("Hash mismatch");}}File.WriteAllText(Path.Combine(args[1],"verification.txt"),"PASS "+r.Version);return;}catch(Exception e){File.WriteAllText(Path.Combine(args[1],"verification.txt"),"FAIL "+e.Message);Environment.ExitCode=1;return;}}Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);LoadConfig();InitLilita();bool first; using(var mutex=new System.Threading.Mutex(true,@"Local\StumbleEXELauncher",out first)){using(var signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\StumbleEXELauncherShow")){if(!first){signal.Set();return;}Application.Run(new Launcher());}}}
 static System.Drawing.Text.PrivateFontCollection LilitaFonts;
 static IntPtr LilitaMemory=IntPtr.Zero;
 static IntPtr LilitaGdiHandle=IntPtr.Zero;
 [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern IntPtr AddFontMemResourceEx(IntPtr p,uint size,IntPtr reserved,ref uint count);
 static void InitLilita(){
  try{using(var stream=typeof(Launcher).Assembly.GetManifestResourceStream("LilitaOne.ttf")){if(stream==null)return;using(var ms=new MemoryStream()){stream.CopyTo(ms);byte[] bytes=ms.ToArray();LilitaMemory=System.Runtime.InteropServices.Marshal.AllocHGlobal(bytes.Length);System.Runtime.InteropServices.Marshal.Copy(bytes,0,LilitaMemory,bytes.Length);uint count=0;LilitaGdiHandle=AddFontMemResourceEx(LilitaMemory,(uint)bytes.Length,IntPtr.Zero,ref count);LilitaFonts=new System.Drawing.Text.PrivateFontCollection();LilitaFonts.AddMemoryFont(LilitaMemory,bytes.Length);}}}catch{LilitaFonts=null;}
 }
 static Font GameFont(float size){try{if(LilitaFonts!=null&&LilitaFonts.Families.Length>0)return new Font(LilitaFonts.Families[0],size,FontStyle.Regular);}catch{}return new Font("Segoe UI",size,FontStyle.Bold);}
 Label L(string s,int x,int y,int w,int h,int sz,bool bold=false,Color? c=null){return new Label{Text=s,Location=new Point(x,y),Size=new Size(w,h),Font=bold?GameFont(sz):new Font("Segoe UI",sz),UseCompatibleTextRendering=bold,ForeColor=c??Color.White,BackColor=Color.Transparent};}
 Button B(string s,int x,int y,int w,int h,Action a,bool accent=false){var b=new Button{Text=s,Location=new Point(x,y),Size=new Size(w,h),FlatStyle=FlatStyle.Flat,BackColor=accent?Red:PanelBg,ForeColor=Color.White,Font=GameFont(accent?15:11),UseCompatibleTextRendering=true,Cursor=Cursors.Hand};b.UseVisualStyleBackColor=false;b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseDownBackColor=Color.FromArgb(55,58,65);b.Click+=(o,e)=>a();return b;}
 void Log(string s){if(InvokeRequired){BeginInvoke(new Action<string>(Log),s);return;}Directory.CreateDirectory(Home);File.AppendAllText(Path.Combine(Home,"launcher.log"),DateTime.Now.ToString("HH:mm:ss")+"  "+s+Environment.NewLine);if(logs!=null&&!logs.IsDisposed)logs.AppendText(s+Environment.NewLine);if(detail!=null&&!detail.IsDisposed)detail.Text=s;}

 static string Api="https://stumble-exe-launcher-api-production.up.railway.app", Session="", DiscordUser="", DiscordInvite="";
 static bool StartupCheck=false, StartupMin=false;
 bool automatic; NotifyIcon tray; System.Windows.Forms.Timer updater;
 static string UiConfig=Path.Combine(Home,"ui-settings.txt");
 static string Sessions=Path.Combine(Home,"sessions.txt");
 Button connectButton; PictureBox discordAvatar; bool linking;
 static Color Border=Color.FromArgb(48,52,60);
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);try{int one=1;DwmSetWindowAttribute(Handle,20,ref one,4);}catch{}}
 class Card:Panel {
  public int Radius=10;
  protected override void OnResize(EventArgs e){base.OnResize(e);if(Width<1||Height<1)return;using(var p=Round(new Rectangle(0,0,Width,Height),Radius)){Region=new Region(p);}}
  public static System.Drawing.Drawing2D.GraphicsPath Round(Rectangle r,int rad){var p=new System.Drawing.Drawing2D.GraphicsPath();int d=rad*2; p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using(var p=Round(new Rectangle(0,0,Width-1,Height-1),Radius))using(var pen=new Pen(Border))e.Graphics.DrawPath(pen,p);}
 }
 Card Box(int x,int y,int w,int h){return new Card{Location=new Point(x,y),Size=new Size(w,h),BackColor=PanelBg};}
 void RoundButton(Button b,int radius=7){b.FlatAppearance.BorderSize=1;b.FlatAppearance.BorderColor=b.BackColor==Red?Red:Border;b.ForeColor=Color.White;using(var p=Card.Round(new Rectangle(0,0,b.Width,b.Height),radius))b.Region=new Region(p);}
 Button Nav(string s,int x,int w){var b=B(s,x,68,w,38,()=>Page(s));b.BackColor=Bg;b.ForeColor=Muted;b.Font=GameFont(11);b.FlatAppearance.MouseOverBackColor=PanelBg;return b;}
 TextBox Field(string value,int x,int y,int w,int h=30){return new TextBox{Text=value,Location=new Point(x,y),Size=new Size(w,h),BackColor=Color.FromArgb(40,43,49),ForeColor=Color.White,BorderStyle=BorderStyle.FixedSingle};}
 static void LoadUi(){if(File.Exists(UiConfig)){var a=File.ReadAllLines(UiConfig);if(a.Length>1)DiscordInvite=a[1];if(a.Length>2)StartupCheck=a[2]=="1";if(a.Length>3)StartupMin=a[3]=="1";}}
 static void SaveUi(){File.WriteAllLines(UiConfig,new[]{Api,DiscordInvite,StartupCheck?"1":"0",StartupMin?"1":"0"});using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true)){if(k!=null){if(StartupCheck)k.SetValue("StumbleEXELauncher","\""+Application.ExecutablePath+"\" --startup");else k.DeleteValue("StumbleEXELauncher",false);}}}
 static string Endpoint(string path){Uri u;if(!Uri.TryCreate(Api,UriKind.Absolute,out u)||!(u.Scheme=="https"||(u.Scheme=="http"&&u.IsLoopback)))throw new Exception("Configure a valid HTTPS address for Discord services.");return Api.TrimEnd('/')+path;}
 static System.Collections.Generic.Dictionary<string,object> Request(string path,object data,string token=""){var json=new System.Web.Script.Serialization.JavaScriptSerializer();using(var w=new WebClient()){w.Encoding=Encoding.UTF8;w.Headers[HttpRequestHeader.ContentType]="application/json";if(token.Length>0)w.Headers[HttpRequestHeader.Authorization]="Bearer "+token;try{return json.Deserialize<System.Collections.Generic.Dictionary<string,object>>(w.UploadString(Endpoint(path),"POST",json.Serialize(data)));}catch(WebException ex){if(ex.Response!=null){using(var response=ex.Response){var http=response as HttpWebResponse;int status=http==null?0:(int)http.StatusCode;using(var r=new StreamReader(response.GetResponseStream()))throw new DiscordApiException(r.ReadToEnd(),status);}}throw new DiscordApiException("Discord service is unavailable.",0);}}}

 static string DiscordSessionFile=Path.Combine(Home,"discord-session.dat");
 static byte[] DiscordEntropy=Encoding.UTF8.GetBytes("StumbleEXE.Launcher.Discord.v1");
 bool restoring;
 void SaveDiscordSession(){
  try{var encrypted=ProtectedData.Protect(Encoding.UTF8.GetBytes(Session),DiscordEntropy,DataProtectionScope.CurrentUser);File.WriteAllBytes(DiscordSessionFile,encrypted);}catch{Log("Unable to save Discord session securely.");}
 }
 void ForgetDiscordSession(){
  Session="";DiscordUser="";try{File.Delete(DiscordSessionFile);}catch{}RefreshDiscord();
 }
 async Task RestoreDiscord(){
  if(!File.Exists(DiscordSessionFile))return;
  restoring=true;connectButton.Text="Checking Discord...";
  try{
   string saved=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(DiscordSessionFile),DiscordEntropy,DataProtectionScope.CurrentUser));
   if(!System.Text.RegularExpressions.Regex.IsMatch(saved,"^[A-Za-z0-9_-]{43}$")){ForgetDiscordSession();return;}
   var r=await Task.Run(()=>Request("/session/check",new{},saved));
   if(IsDisposed)return;
   Session=saved;DiscordUser=Convert.ToString(r["user"]);RefreshDiscord();
   if(r.ContainsKey("avatar"))await LoadAvatar(Convert.ToString(r["avatar"]));
   Log("Discord session restored.");
  }catch(DiscordApiException e){if(e.Status==401||e.Status==403)ForgetDiscordSession();else Log("Discord unavailable. Saved session retained.");}
  catch(CryptographicException){ForgetDiscordSession();}
  catch{Log("Unable to restore Discord session. Saved session retained.");}
  finally{restoring=false;RefreshDiscord();}
 }
 class DiscordApiException:Exception{public int Status;public DiscordApiException(string message,int status):base(message){Status=status;}}

 void RefreshDiscord(){if(connectButton!=null){bool connected=Session.Length>0;connectButton.Text=connected?"Discord: "+DiscordUser:"Connect to Discord";connectButton.Enabled=true;connectButton.ForeColor=Color.White;connectButton.Padding=connected?new Padding(30,0,0,0):new Padding(0);if(discordAvatar!=null){discordAvatar.Visible=connected;if(!connected&&discordAvatar.Image!=null){discordAvatar.Image.Dispose();discordAvatar.Image=null;}}}}
 async Task LoadAvatar(string url){try{Uri u;if(!Uri.TryCreate(url,UriKind.Absolute,out u)||u.Scheme!="https"||u.Host!="cdn.discordapp.com")return;string session=Session;byte[] data=await Task.Run(()=>{using(var w=new WebClient())return w.DownloadData(u);});if(Session!=session||Session.Length==0||IsDisposed)return;using(var stream=new MemoryStream(data))using(var img=Image.FromStream(stream)){var bmp=new Bitmap(img,26,26);var previous=discordAvatar.Image;discordAvatar.Image=bmp;if(previous!=null)previous.Dispose();}discordAvatar.Visible=true;discordAvatar.BringToFront();}catch{}}

 Panel pairOverlay;
 bool pairCancelled;
 void OpenDiscordApp(){
  const string route="/channels/1580694239157952512/1580696769971363951";
  try{Process.Start(new ProcessStartInfo("discord://"+route.TrimStart('/')){UseShellExecute=true});}
  catch{
   string update=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Discord","Update.exe");
   if(!File.Exists(update))throw new Exception("Open the Discord app manually.");
   Process.Start(new ProcessStartInfo(update,"--processStart Discord.exe"){UseShellExecute=false});
  }
 }
 void ClosePair(){pairCancelled=true;if(pairOverlay!=null){Controls.Remove(pairOverlay);pairOverlay.Dispose();pairOverlay=null;}}
 void ShowPair(string code){
  pairOverlay=new Panel{Location=new Point(0,0),Size=ClientSize,BackColor=Bg};Controls.Add(pairOverlay);pairOverlay.BringToFront();
  var card=Box(222,128,520,374);pairOverlay.Controls.Add(card);
  card.Controls.Add(L("CONNECT TO DISCORD",28,24,464,20,10,true,Color.FromArgb(139,152,255)));
  card.Controls.Add(L("Link your account",28,51,464,38,22,true));
  card.Controls.Add(L("Open Discord and run the command below in the Stumble EXE server.",28,98,464,44,10,false,Muted));
  var tokenBox=Box(28,155,464,78);tokenBox.BackColor=Color.FromArgb(25,28,34);card.Controls.Add(tokenBox);
  var codeLabel=L(code,12,7,440,36,23,true);codeLabel.Font=new Font("Consolas",23,FontStyle.Bold);codeLabel.TextAlign=ContentAlignment.MiddleCenter;tokenBox.Controls.Add(codeLabel);
  var command=L("/connectlauncher code:"+code,12,47,440,23,10,false,Muted);command.TextAlign=ContentAlignment.MiddleCenter;tokenBox.Controls.Add(command);
  var copy=B("Copy command",28,249,220,42,()=>{Clipboard.SetText("/connectlauncher code:"+code);});RoundButton(copy);card.Controls.Add(copy);
  var open=B("Open Discord",260,249,232,42,()=>{try{OpenDiscordApp();}catch(Exception){pairStatus.Text="Open the Discord app manually.";}});open.BackColor=Color.FromArgb(88,101,242);RoundButton(open);card.Controls.Add(open);
  pairStatus=L("Waiting for confirmation - code expires in 5 minutes",28,309,464,25,9,false,Muted);card.Controls.Add(pairStatus);
  var cancel=B("Cancel",392,340,100,25,()=>ClosePair());cancel.Font=GameFont(10);RoundButton(cancel);card.Controls.Add(cancel);
 }
 Label pairStatus;

 void ShowConnected(){
  if(pairOverlay!=null)ClosePair();
  pairOverlay=new Panel{Location=new Point(0,0),Size=ClientSize,BackColor=Bg};Controls.Add(pairOverlay);pairOverlay.BringToFront();
  var card=Box(222,157,520,320);pairOverlay.Controls.Add(card);
  var check=new Panel{Location=new Point(222,28),Size=new Size(76,76),BackColor=PanelBg};
  check.Paint+=(o,e)=>{var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using(var brush=new SolidBrush(Color.FromArgb(28,61,48)))g.FillEllipse(brush,1,1,74,74);using(var p=new Pen(Color.FromArgb(59,218,147),5)){p.StartCap=System.Drawing.Drawing2D.LineCap.Round;p.EndCap=System.Drawing.Drawing2D.LineCap.Round;p.LineJoin=System.Drawing.Drawing2D.LineJoin.Round;g.DrawLines(p,new[]{new Point(21,39),new Point(33,51),new Point(55,27)});}};
  card.Controls.Add(check);
  var title=L("Account Connected!",24,121,472,40,22,true);title.TextAlign=ContentAlignment.MiddleCenter;card.Controls.Add(title);
  var msg=L("Your Discord account has been successfully linked.",24,170,472,28,11,false,Muted);msg.TextAlign=ContentAlignment.MiddleCenter;card.Controls.Add(msg);
  var name=L(DiscordUser,24,204,472,28,12,true,Color.FromArgb(59,218,147));name.TextAlign=ContentAlignment.MiddleCenter;card.Controls.Add(name);
  var ok=B("Continue",160,252,200,42,()=>ClosePair(),true);RoundButton(ok);card.Controls.Add(ok);
 }
 async Task Link(){
  if(linking||restoring)return;
  if(Session.Length>0){if(MessageBox.Show("Disconnect this account?","Discord",MessageBoxButtons.YesNo)==DialogResult.Yes){ForgetDiscordSession();}return;}
  if(pairOverlay!=null)ClosePair();linking=true;pairCancelled=false;RefreshDiscord();
  try{
   var d=await Task.Run(()=>Request("/pair/start",new{}));string code=(string)d["code"],secret=(string)d["secret"];
   if(IsDisposed)return;
   ShowPair(code);Clipboard.SetText("/connectlauncher code:"+code);

   for(int i=0;i<100;i++){
    await Task.Delay(3000);if(pairCancelled||IsDisposed)return;
    var r=await Task.Run(()=>Request("/pair/poll",new{code=code,secret=secret}));if(pairCancelled||IsDisposed)return;
    if((string)r["status"]=="connected"){Session=(string)r["token"];DiscordUser=(string)r["user"];SaveDiscordSession();ClosePair();RefreshDiscord();if(r.ContainsKey("avatar"))await LoadAvatar(Convert.ToString(r["avatar"]));Log("Discord connected: "+DiscordUser);ShowConnected();return;}
   }
   throw new Exception("Code expired. Please try again.");
  }catch(Exception e){if(!IsDisposed&&!pairCancelled){if(pairOverlay!=null){pairStatus.Text=e.Message;pairStatus.ForeColor=Red;}else MessageBox.Show(e.Message,"Discord");}}
  finally{linking=false;RefreshDiscord();}
 }

 Panel feedbackOverlay;
 void CloseFeedbackResult(){if(feedbackOverlay!=null){Controls.Remove(feedbackOverlay);feedbackOverlay.Dispose();feedbackOverlay=null;}}
 void ShowFeedbackResult(bool success,string message){
  CloseFeedbackResult();
  feedbackOverlay=new Panel{Location=new Point(0,0),Size=ClientSize,BackColor=Bg};Controls.Add(feedbackOverlay);feedbackOverlay.BringToFront();
  var card=Box(222,157,520,320);feedbackOverlay.Controls.Add(card);
  var icon=new Panel{Location=new Point(222,28),Size=new Size(76,76),BackColor=PanelBg};
  Color tint=success?Color.FromArgb(59,218,147):Color.FromArgb(255,190,79);
  icon.Paint+=(o,e)=>{var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using(var brush=new SolidBrush(success?Color.FromArgb(28,61,48):Color.FromArgb(65,48,30)))g.FillEllipse(brush,1,1,74,74);using(var p=new Pen(tint,5)){p.StartCap=System.Drawing.Drawing2D.LineCap.Round;p.EndCap=System.Drawing.Drawing2D.LineCap.Round;p.LineJoin=System.Drawing.Drawing2D.LineJoin.Round;if(success)g.DrawLines(p,new[]{new Point(21,39),new Point(33,51),new Point(55,27)});else{g.DrawLine(p,38,20,38,43);g.DrawLine(p,38,54,38,55);}}};
  card.Controls.Add(icon);
  var title=L(success?"Feedback Sent!":"Feedback Not Sent",24,121,472,40,22,true);title.TextAlign=ContentAlignment.MiddleCenter;card.Controls.Add(title);
  var msg=L(message,30,170,460,70,11,false,Muted);msg.TextAlign=ContentAlignment.MiddleCenter;card.Controls.Add(msg);
  var ok=B("Continue",160,252,200,42,()=>CloseFeedbackResult(),true);RoundButton(ok);card.Controls.Add(ok);ok.Focus();
 }


 int feedbackRating;
 Button[] feedbackStars;
 Label feedbackRatingLabel;
 void UpdateFeedbackStars(){
  if(feedbackStars==null)return;
  for(int i=0;i<feedbackStars.Length;i++){var b=feedbackStars[i];if(b!=null&&!b.IsDisposed){b.BackColor=i<feedbackRating?Color.FromArgb(65,51,29):Color.FromArgb(40,43,49);b.FlatAppearance.BorderColor=i<feedbackRating?Color.FromArgb(185,132,51):Border;b.Invalidate();}}
  if(feedbackRatingLabel!=null&&!feedbackRatingLabel.IsDisposed)feedbackRatingLabel.Text=feedbackRating==0?"Select a rating":feedbackRating+" / 5";
 }
 void DrawFeedbackStar(Button b,int index,PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  var points=new PointF[10];for(int j=0;j<10;j++){double a=-Math.PI/2+j*Math.PI/5;float r=j%2==0?17f:7.5f;points[j]=new PointF(b.Width/2f+(float)Math.Cos(a)*r,b.Height/2f+(float)Math.Sin(a)*r);}
  bool selected=index<=feedbackRating;
  using(var brush=new SolidBrush(selected?Color.FromArgb(255,194,74):Color.FromArgb(91,96,108)))g.FillPolygon(brush,points);
  using(var pen=new Pen(selected?Color.FromArgb(255,220,134):Color.FromArgb(135,144,158),1.2f))g.DrawPolygon(pen,points);
 }
 void FeedbackPage(){
  feedbackRating=0;var card=Box(0,0,908,404);body.Controls.Add(card);
  card.Controls.Add(L("Feedback",24,16,860,35,18,true));
  card.Controls.Add(L("Rate this update and share your thoughts with our Discord team.",24,55,860,24,10,false,Muted));
  card.Controls.Add(L("Your rating",24,88,200,24,11,true));
  feedbackStars=new Button[5];for(int i=0;i<5;i++){int rating=i+1;var star=B("",24+i*54,116,48,45,()=>{feedbackRating=rating;UpdateFeedbackStars();});star.AccessibleName="Rate "+rating+" out of 5";RoundButton(star,8);star.Paint+=(o,e)=>DrawFeedbackStar(star,rating,e);feedbackStars[i]=star;card.Controls.Add(star);}
  feedbackRatingLabel=L("Select a rating",307,125,550,25,10,true,Muted);card.Controls.Add(feedbackRatingLabel);UpdateFeedbackStars();
  card.Controls.Add(L("Your feedback",24,176,860,24,11,true));
  var box=Field("",24,205,860,126);box.Multiline=true;box.ScrollBars=ScrollBars.Vertical;box.MaxLength=1800;box.Size=new Size(860,126);card.Controls.Add(box);
  Button send=null;send=B("Send feedback",24,347,180,38,async()=>await SendFeedback(box,send),true);RoundButton(send);card.Controls.Add(send);
  card.Controls.Add(L("One submission per Discord account, per update.",223,355,650,25,9,false,Muted));
 }

 async Task SendFeedback(TextBox box,Button send){if(Session.Length==0){WarnDiscord();return;}int rating=feedbackRating;if(rating<1||rating>5){ShowFeedbackResult(false,"Please select a rating from 1 to 5 stars.");return;}string msg=box.Text.Trim();if(msg.Length<1||msg.Length>1800){ShowFeedbackResult(false,"Enter 1 to 1800 characters before sending your feedback.");return;}send.Enabled=false;try{await Task.Run(()=>Request("/feedback",new{message=msg,rating=rating},Session));if(!box.IsDisposed){box.Clear();feedbackRating=0;UpdateFeedbackStars();}ShowFeedbackResult(true,"Your feedback has been sent to our Discord team. Thank you!");}catch(Exception e){ShowFeedbackResult(false,e.Message);}finally{if(!send.IsDisposed)send.Enabled=true;}}

 Panel notice; System.Windows.Forms.Timer noticeTimer;
 void WarnDiscord(){
  if(noticeTimer!=null){noticeTimer.Stop();noticeTimer.Dispose();noticeTimer=null;}
  if(notice!=null){Controls.Remove(notice);notice.Dispose();}
  notice=Box(250,112,464,52);notice.BackColor=Color.FromArgb(48,37,29);
  var icon=L("!",13,8,34,34,19,true,Color.FromArgb(255,190,79));icon.TextAlign=ContentAlignment.MiddleCenter;notice.Controls.Add(icon);
  var text=L("Connect your Discord account first.",58,8,392,34,11,true);text.TextAlign=ContentAlignment.MiddleLeft;notice.Controls.Add(text);Controls.Add(notice);notice.BringToFront();
  noticeTimer=new System.Windows.Forms.Timer{Interval=4500};noticeTimer.Tick+=(o,e)=>{noticeTimer.Stop();noticeTimer.Dispose();noticeTimer=null;if(notice!=null){Controls.Remove(notice);notice.Dispose();notice=null;}};noticeTimer.Start();
 }
 async Task<bool> CanInstall(){
  if(Session.Length==0){WarnDiscord();return false;}
  try{await Task.Run(()=>Request("/session/check",new{},Session));return true;}
  catch(DiscordApiException e){if(e.Status==401||e.Status==403){ForgetDiscordSession();WarnDiscord();}else Log("Discord service unavailable. Try again shortly.");return false;}catch{Log("Discord service unavailable. Try again shortly.");return false;}
 }


 static void VerifySignedBytes(byte[] raw,byte[] sig){using(var rsa=new RSACryptoServiceProvider(new CspParameters(24))){rsa.PersistKeyInCsp=false;rsa.FromXmlString(Pub);if(!rsa.VerifyData(raw,CryptoConfig.MapNameToOID("SHA256"),sig))throw new Exception("Invalid installation signature.");}}
 class BasePackage{public string Url;public string Hash;public long Size;}
 static BasePackage GetBasePackage(string feed){
  Uri uri;if(!Uri.TryCreate(feed,UriKind.Absolute,out uri)||uri.Scheme!="https")throw new Exception("The public installation server is not configured yet.");
  byte[] raw=ReadFeed(feed,"install.txt");var sig=Convert.FromBase64String(Encoding.UTF8.GetString(ReadFeed(feed,"install.sig")).Trim());VerifySignedBytes(raw,sig);
  var lines=Encoding.UTF8.GetString(raw).Trim().Split('\n').Select(x=>x.Trim()).ToArray();long size;
  if((lines.Length!=2&&lines.Length!=3)||!lines[0].StartsWith("sha256=")||!lines[1].StartsWith("bytes=")||!System.Text.RegularExpressions.Regex.IsMatch(lines[0].Substring(7),"^[a-f0-9]{64}$")||!long.TryParse(lines[1].Substring(6),out size)||size<1||size>8L*1024*1024*1024)throw new Exception("Invalid installation manifest.");
  string url=feed.TrimEnd('/')+"/install/game-"+lines[0].Substring(7)+".zip";if(lines.Length==3){if(!System.Text.RegularExpressions.Regex.IsMatch(lines[2],@"\Arelease=game-[A-Za-z0-9][A-Za-z0-9._-]{0,79}\z"))throw new Exception("Invalid installation manifest.");url="https://github.com/vega77bet/stumble-exe-releases/releases/download/"+lines[2].Substring(8)+"/game.zip";}return new BasePackage{Url=url,Hash=lines[0].Substring(7),Size=size};
 }
 static void ExtractBase(string zip,string stage){
  string root=Path.GetFullPath(stage).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
  long expanded=0;int count=0;
  using(var fs=File.OpenRead(zip))using(var archive=new System.IO.Compression.ZipArchive(fs,System.IO.Compression.ZipArchiveMode.Read)){
   foreach(var entry in archive.Entries){
    string name=entry.FullName.Replace('\\','/');if(name.Length==0||name.StartsWith("/")||name.Contains(":")||name.Split('/').Any(v=>v==".."||v=="."))throw new Exception("Unsafe archive path.");
    string dest=Path.GetFullPath(Path.Combine(stage,name.Replace('/',Path.DirectorySeparatorChar)));if(!dest.StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new Exception("Unsafe archive path.");
    if(++count>40000||entry.Length>12L*1024*1024*1024-expanded)throw new Exception("Installation archive exceeds allowed size.");expanded+=entry.Length;
    if(name.EndsWith("/")){Directory.CreateDirectory(dest);continue;}
    Directory.CreateDirectory(Path.GetDirectoryName(dest));
    using(var input=entry.Open())using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write)){byte[] buf=new byte[65536];long written=0;int n;while((n=input.Read(buf,0,buf.Length))>0){written+=n;if(written>entry.Length)throw new Exception("Invalid archive entry.");output.Write(buf,0,n);}if(written!=entry.Length)throw new Exception("Incomplete archive entry.");}
   }
  }
  if(!File.Exists(Path.Combine(stage,"Stumble.exe")))throw new Exception("The package does not contain Stumble.exe.");
 }
 async Task InstallBase(){if(IsDriveFeed(Feed)){await CheckDrive(false,true);return;}
  if(busy)return;if(!await CanInstall())return;
  if(busy)return;busy=true;play.Enabled=false;string stage=null,zip=null;
  try{
   string target=Path.GetFullPath(Game);if(Directory.Exists(target)&&Directory.EnumerateFileSystemEntries(target).Any())throw new Exception("Choose an empty game folder in Settings before installing.");
   var package=await Task.Run(()=>GetBasePackage(Feed));
   string parent=Path.GetDirectoryName(target);if(string.IsNullOrEmpty(parent))throw new Exception("Choose a game folder, not a drive root.");Directory.CreateDirectory(parent);
   string id=Guid.NewGuid().ToString("N");stage=Path.Combine(Path.GetTempPath(),".s-"+id);zip=stage+".zip";Directory.CreateDirectory(stage);
   status.Text="Downloading game...";detail.Text="Preparing download...";
   using(var w=new WebClient()){w.DownloadProgressChanged+=(o,e)=>{if(!IsDisposed){detail.Text=string.Format("{0:0}% - {1:0.0} / {2:0.0} MB",Math.Min(100,100.0*e.BytesReceived/package.Size),e.BytesReceived/1048576.0,package.Size/1048576.0);if(e.BytesReceived>package.Size)w.CancelAsync();}};await w.DownloadFileTaskAsync(new Uri(package.Url),zip);}
   status.Text="Verifying installation...";detail.Text="Checking signature and SHA-256.";
   await Task.Run(()=>{if(new FileInfo(zip).Length!=package.Size||Hash(zip)!=package.Hash)throw new Exception("Installation file integrity check failed.");});
   status.Text="Extracting game...";detail.Text="Installing files. Please keep the launcher open.";
   await Task.Run(()=>ExtractBase(zip,stage));
   if(!await CanInstall())return;
   if(Directory.Exists(target)){if(Directory.EnumerateFileSystemEntries(target).Any())throw new Exception("The installation folder is no longer empty.");Directory.Delete(target);}
   Directory.Move(stage,target);stage=null;Game=target;SaveConfig();UpdateFooter();Log("Game installed successfully.");
  }catch(Exception e){UpdateFooter();Log(e.Message);MessageBox.Show(e.Message,"Installation",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
  finally{if(zip!=null)try{File.Delete(zip);}catch{}if(stage!=null)try{Directory.Delete(stage,true);}catch{}busy=false;play.Enabled=true;}
 }

 void UpdateFooter(){if(status==null)return;bool installed=File.Exists(Path.Combine(Game,"Stumble.exe"));status.Text=installed?"Game installed":"Game not installed";detail.Text=installed?"Update check available.":"Connect Discord to install the game.";play.Text=installed?"PLAY":"INSTALL";}
 void Footer(){status=L("",28,553,560,25,11,true);Controls.Add(status);detail=L("",28,579,560,23,9,false,Muted);Controls.Add(detail);
 var discord=B("Discord",612,548,76,46,async()=>await Link());RoundButton(discord);Controls.Add(discord);
 var options=B("Options",696,548,76,46,()=>Page("Settings"));RoundButton(options);Controls.Add(options);
 play=B("PLAY",780,548,156,46,async()=>{if(!File.Exists(Path.Combine(Game,"Stumble.exe"))){await InstallBase();return;}await Check(true);},true);RoundButton(play);Controls.Add(play);
 Controls.Add(L("Credits · @.vegasete / @malbecc",28,607,650,19,8,false,Muted));UpdateFooter();}
 void RecordSession(){try{File.AppendAllText(Sessions,DateTime.Now.ToString("yyyy-MM-dd")+Environment.NewLine);}catch{}}

 public Launcher(){Text="EXE Launcher";try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}ClientSize=new Size(964,642);MinimumSize=MaximumSize=Size;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;BackColor=Bg;ForeColor=Color.White;Font=new Font("Segoe UI",10);
 LoadUi();var bar=new Panel{Location=new Point(28,21),Size=new Size(4,25),BackColor=Red};Controls.Add(bar);Controls.Add(L("STUMBLE EXE",40,16,170,35,18,true));Controls.Add(L("LAUNCHER",211,27,100,22,9,false,Muted));
 connectButton=B("Connect to Discord",626,20,204,30,async()=>await Link());RoundButton(connectButton);Controls.Add(connectButton);discordAvatar=new PictureBox{Location=new Point(635,22),Size=new Size(26,26),BackColor=PanelBg,SizeMode=PictureBoxSizeMode.Zoom,Visible=false,Cursor=Cursors.Hand};using(var circle=new System.Drawing.Drawing2D.GraphicsPath()){circle.AddEllipse(0,0,26,26);discordAvatar.Region=new Region(circle);}discordAvatar.Click+=async(o,e)=>await Link();Controls.Add(discordAvatar);discordAvatar.BringToFront();var beta=B("ALPHA / 1.0",859,20,77,26,()=>{});beta.Font=GameFont(9);beta.ForeColor=Muted;beta.FlatAppearance.MouseOverBackColor=PanelBg;beta.Cursor=Cursors.Default;RoundButton(beta,5);beta.ForeColor=Muted;Controls.Add(beta);
 Controls.Add(new Panel{Location=new Point(28,61),Size=new Size(908,1),BackColor=Border});
 string[] tabs={"Home","News","Ranking","Settings","Logs","Information","Feedback"};int[] widths={60,90,75,110,60,100,85};int x=28;for(int i=0;i<tabs.Length;i++){Controls.Add(Nav(tabs[i],x,widths[i]));x+=widths[i];}
 Controls.Add(new Panel{Location=new Point(28,109),Size=new Size(908,1),BackColor=Border});body=new Panel{Location=new Point(28,128),Size=new Size(908,404),BackColor=Bg};Controls.Add(body);Footer();Page("Home");
 tray=new NotifyIcon{Icon=Icon??SystemIcons.Application,Text="Stumble EXE Launcher",Visible=true};
 var menu=new ContextMenuStrip();menu.Items.Add("Open launcher",null,(o,e)=>ShowLauncher());menu.Items.Add("Exit",null,(o,e)=>{if(!busy)Close();});tray.ContextMenuStrip=menu;tray.DoubleClick+=(o,e)=>ShowLauncher();
 var signal=System.Threading.EventWaitHandle.OpenExisting(@"Local\StumbleEXELauncherShow");
 var watcher=new System.Windows.Forms.Timer{Interval=500};watcher.Tick+=(o,e)=>{if(signal.WaitOne(0))ShowLauncher();};watcher.Start();
 updater=new System.Windows.Forms.Timer{Interval=900000};updater.Tick+=async(o,e)=>await BackgroundCheck();updater.Start();
 FormClosing+=(o,e)=>{if(busy&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;return;}};
 FormClosed+=(o,e)=>{updater.Dispose();watcher.Dispose();signal.Dispose();tray.Dispose();menu.Dispose();};
 Shown+=async(o,e)=>{bool boot=Environment.GetCommandLineArgs().Contains("--startup");if(boot&&StartupMin){Hide();}await RestoreDiscord();if(boot)await BackgroundCheck();else if(Feed.Length>0&&File.Exists(Path.Combine(Game,"Stumble.exe")))await Check(false);};
 }
 void ShowLauncher(){Show();WindowState=FormWindowState.Normal;Activate();}
 async Task BackgroundCheck(){if(!StartupCheck||busy||automatic||restoring||string.IsNullOrWhiteSpace(Feed)||!File.Exists(Path.Combine(Game,"Stumble.exe"))||Process.GetProcessesByName("Stumble").Any())return;automatic=true;try{if(Session.Length==0)await RestoreDiscord();if(Session.Length>0)await Check(false);}finally{automatic=false;}
 }
 void Page(string n){if(busy)return;foreach(Control c in body.Controls.Cast<Control>().ToArray())c.Dispose();body.Controls.Clear();logs=null;
 if(n=="Home"){var card=Box(0,0,908,404);body.Controls.Add(card);var pic=new PictureBox{Location=new Point(0,0),Size=new Size(908,334),SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(100,0,0)};using(var s=typeof(Launcher).Assembly.GetManifestResourceStream("banner.png")){if(s!=null)using(var img=Image.FromStream(s))pic.Image=new Bitmap(img);}card.Controls.Add(pic);card.Controls.Add(L("Game hub",20,344,860,28,14,true));card.Controls.Add(L("View the latest news and manage your installation.",20,373,860,24,9,false,Muted));}
 else if(n=="Settings"){var card=Box(0,0,908,265);body.Controls.Add(card);card.Controls.Add(L("Settings",24,18,860,32,18,true));card.Controls.Add(L("Windows startup and automatic updates.",24,52,860,22,9,false,Muted));
 var start=new CheckBox{Text="Automatically install signed game updates at Windows startup",Checked=StartupCheck,Location=new Point(24,78),Size=new Size(850,25),ForeColor=Color.White};card.Controls.Add(start);
 var min=new CheckBox{Text="Start minimized",Checked=StartupMin,Location=new Point(24,111),Size=new Size(850,25),ForeColor=Color.White};card.Controls.Add(min);

 card.Controls.Add(L("Game folder",24,150,860,18,9,false,Muted));var path=Field(Game,24,169,720);card.Controls.Add(path);var browse=B("Browse",753,168,131,31,()=>{using(var dialog=new FolderBrowserDialog{Description="Select the game folder",SelectedPath=Directory.Exists(Game)?Game:""}){if(dialog.ShowDialog()==DialogResult.OK)path.Text=dialog.SelectedPath;}});RoundButton(browse);card.Controls.Add(browse);
 var save=B("Save settings",24,215,184,36,()=>{try{Game=path.Text.Trim();StartupCheck=start.Checked;StartupMin=min.Checked;SaveConfig();SaveUi();RefreshDiscord();UpdateFooter();Log("Settings saved.");}catch(Exception e){MessageBox.Show(e.Message);}});RoundButton(save);card.Controls.Add(save);
 var verify=B("Check now",220,215,148,36,async()=>{if(File.Exists(Path.Combine(Game,"Stumble.exe")))await Check(false);else MessageBox.Show("Locate the game first.");});RoundButton(verify);card.Controls.Add(verify);}
 else if(n=="Logs"){var card=Box(0,0,908,404);body.Controls.Add(card);card.Controls.Add(L("Logs",24,18,860,35,18,true));logs=Field("",24,64,860,315);logs.Multiline=true;logs.ReadOnly=true;logs.ScrollBars=ScrollBars.Vertical;logs.Size=new Size(860,315);string p=Path.Combine(Home,"launcher.log");if(File.Exists(p))logs.Text=File.ReadAllText(p);card.Controls.Add(logs);}
 else if(n=="Feedback"){FeedbackPage();}
 else {var card=Box(0,0,908,n=="Ranking"?145:125);body.Controls.Add(card);card.Controls.Add(L(n,24,18,860,34,18,true));string msg=n=="News"?"Published updates appear in the game hub.":n=="Information"?"EXE Launcher - Alpha\nSigned updates verified with SHA-256.": "Your most active days appear here after playing through the launcher.";card.Controls.Add(L(msg,24,59,860,48,9,false,Muted));if(n=="Ranking"&&File.Exists(Sessions)){var counts=File.ReadAllLines(Sessions).Where(v=>v.Length>0).GroupBy(v=>v).OrderByDescending(v=>v.Count()).Take(3);card.Height=180;card.Controls.Add(L(string.Join("    •    ",counts.Select(v=>v.Key+": "+v.Count()+" session(s)")),24,109,860,45,10,true));}}
 }
 void Choose(){using(var d=new FolderBrowserDialog{Description="Select the folder containing Stumble.exe",SelectedPath=Directory.Exists(Game)?Game:""}){if(d.ShowDialog()==DialogResult.OK){if(!File.Exists(Path.Combine(d.SelectedPath,"Stumble.exe"))){MessageBox.Show("Stumble.exe not found.");return;}Game=d.SelectedPath;SaveConfig();}}}
 async Task Check(bool launch){if(IsDriveFeed(Feed)){await CheckDrive(launch,false);return;}if(busy)return;busy=true;if(play!=null){play.Enabled=false;if(launch)play.Text="LOADING...";}if(launch){status.Text="Preparing game...";detail.Text="Checking for updates.";}try{
  if(string.IsNullOrWhiteSpace(Feed)){Log("Update server not configured.");if(launch)await StartGame();return;}
  Log("Checking for updates...");var r=await Task.Run(()=>ReadRelease(Feed));var changes=await Task.Run(()=>Changes(r,Game));
  if(changes.Count>0){status.Text="Update available: "+r.Version;if(!await CanInstall())return;Log(changes.Count+" file(s) to update.");if(automatic||MessageBox.Show("Install version "+r.Version+" now?","Update available",MessageBoxButtons.YesNo)==DialogResult.Yes){await Task.Run(()=>Apply(r,Game,Feed,Log));File.WriteAllText(VersionFile,r.Version);Log("Update installed.");}else return;}
  status.Text="Game up to date - "+r.Version;Log("All managed files are up to date.");if(launch)await StartGame();
 }catch(Exception e){Log(e.Message);if(!automatic)MessageBox.Show(e.Message,"Update",MessageBoxButtons.OK,MessageBoxIcon.Warning);}finally{busy=false;if(play!=null&&!play.IsDisposed){play.Enabled=true;if(launch)play.Text=File.Exists(Path.Combine(Game,"Stumble.exe"))?"PLAY":"INSTALL";}}}

 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,StringBuilder name,int max);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
 bool GameWindowReady(Process p){
  try{p.Refresh();if(p.HasExited)return false;IntPtr h=p.MainWindowHandle;if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h))return false;var cls=new StringBuilder(256);GetClassName(h,cls,cls.Capacity);return cls.ToString().StartsWith("UnityWndClass",StringComparison.OrdinalIgnoreCase);}catch{return false;}
 }
 async Task StartGame(){
  if(Process.GetProcessesByName("Stumble").Any()){Log("The game is already running.");return;}
  Process game=null;bool hidden=false;
  try{
   play.Text="LOADING...";status.Text="Starting game...";detail.Text="Waiting for the game window.";
   if(!RuntimeReady()){detail.Text="Installing Microsoft .NET 6 x64...";await Task.Run((Action)EnsureRuntime);if(IsDisposed||Disposing)return;detail.Text="Waiting for the game window.";}game=Process.Start(new ProcessStartInfo(Path.Combine(Game,"Stumble.exe"),"--melonloader.hideconsole"){WorkingDirectory=Game,UseShellExecute=true});
   if(game==null)throw new Exception("Unable to start the game.");
   Log("Game started.");RecordSession();
   int ready=0;int ticks=0;
   while(!IsDisposed&&!Disposing&&!game.HasExited){
    if(GameWindowReady(game)){if(++ready>=3){Hide();hidden=true;break;}}else ready=0;
    if(++ticks==180)detail.Text="The game is taking longer than usual to open...";
    await Task.Delay(500);
   }
   if(hidden){
    while(!IsDisposed&&!Disposing&&!game.HasExited)await Task.Delay(750);
   }
   if(!IsDisposed&&!Disposing&&!hidden&&game.HasExited){Log("Game closed before its window was ready.");status.Text="Game closed";detail.Text="Press PLAY to try again.";}
  }finally{
   if(game!=null)game.Dispose();
   if(hidden&&!IsDisposed&&!Disposing){Show();WindowState=FormWindowState.Normal;Activate();BringToFront();UpdateFooter();Log("Game closed. Launcher restored.");}
  }
 }

}

