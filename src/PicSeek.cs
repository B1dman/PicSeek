using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Text;
[assembly: System.Reflection.AssemblyFileVersion("1.1.0.0")]
partial class PicSeek:Form {
[DllImport("user32",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string c,string t);[DllImport("user32")]static extern bool PostMessage(IntPtr h,int m,IntPtr w,IntPtr l);[DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int size);class Line {public string Text;public Rectangle r;}
class OcrResult {public List<Line> Lines=new List<Line>();public string Text {get{return String.Join(" ",Lines.Select(l=>l.Text));}}}
string engineHome=AppDomain.CurrentDomain.BaseDirectory;System.Diagnostics.Process worker;
System.Threading.SemaphoreSlim gate=new System.Threading.SemaphoreSlim(1);
protected override void OnFormClosed(FormClosedEventArgs e){version++;if(worker!=null&&!worker.HasExited)try{worker.StandardInput.Close();}catch{}base.OnFormClosed(e);}
async Task<OcrResult> Read(string path, PreviewRequest preview=null){
await gate.WaitAsync();
try{
if(IsDisposed || (preview!=null && preview.Id!=selection))return null;
if(worker==null||worker.HasExited){
var info=new System.Diagnostics.ProcessStartInfo(Path.Combine(engineHome,@"runtime\python.exe"),"-B read.py"){WorkingDirectory=engineHome,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true};
info.EnvironmentVariables["TEMP"]=info.EnvironmentVariables["TMP"]=home;
worker=System.Diagnostics.Process.Start(info);try{worker.PriorityClass=System.Diagnostics.ProcessPriorityClass.BelowNormal;}catch{}}
worker.StandardInput.WriteLine((preview==null?"":"PREVIEW ")+Convert.ToBase64String(Encoding.UTF8.GetBytes(path)));
var data=new OcrResult();
while(true){
string row=await worker.StandardOutput.ReadLineAsync();
if(row=="END")return data;
if(row==null||row=="ERROR")throw new Exception("识别失败，请检查本地引擎");
var a=row.Split(' ');int x;
if(preview!=null){
    if(a.Length==4 && a[0]=="IMAGE"){
        preview.Width=int.Parse(a[1]);preview.Height=int.Parse(a[2]);
        preview.Png=Convert.FromBase64String(a[3]);
    }
    continue;
}
if(a.Length!=5||!int.TryParse(a[0],out x))continue;
data.Lines.Add(new Line{Text=Encoding.UTF8.GetString(Convert.FromBase64String(a[4])),r=new Rectangle(x,int.Parse(a[1]),int.Parse(a[2]),int.Parse(a[3]))});}
}finally{gate.Release();}}[DllImport("user32")]static extern bool RegisterHotKey(IntPtr h,int id,int mod,int key);
[DllImport("user32")]static extern bool SetProcessDPIAware();
[STAThread]static void Main(string[] args){SetProcessDPIAware();Application.EnableVisualStyles();bool first;using(var m=new System.Threading.Mutex(true,"Local\\PicSeek.008",out first)){if(first)Application.Run(new PicSeek(false));else {var h=FindWindow(null,"拾图   ·   关键字找图");if(h!=IntPtr.Zero)PostMessage(h,786,IntPtr.Zero,IntPtr.Zero);}}}
class Item {public string file; public OcrResult data;public long stamp;}
List<Item> items=new List<Item>(),hits=new List<Item>();
TextBox input=new TextBox();
string status="准备识别";
int index;
Bitmap pic;
bool hot;
Color ink=Color.FromArgb(27,37,56),muted=Color.FromArgb(93,108,130),blue=Color.FromArgb(50,91,221);
static string Clean(string s){return String.Concat(s.Where(c=>!char.IsWhiteSpace(c))).ToLowerInvariant();}
string Q {get{return Clean(input.Text);}}
PicSeek(bool test){
Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="拾图   ·   关键字找图";ClientSize=new System.Drawing.Size(900,550);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;DoubleBuffered=true;BackColor=Color.FromArgb(242,245,251);
input.SetBounds(56,91,768,32);input.BorderStyle=BorderStyle.None;input.Font=new Font("Microsoft YaHei UI",16);input.ForeColor=ink;input.TextChanged+=(s,e)=>Filter();Controls.Add(input);
KeyPreview=true;KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){Open();e.SuppressKeyPress=true;}if(e.KeyCode==Keys.Down||e.KeyCode==Keys.Up){SelectHit(index+(e.KeyCode==Keys.Down?1:-1));e.SuppressKeyPress=true;}if(e.KeyCode==Keys.Escape)WindowState=FormWindowState.Minimized;};
Opacity=0;var fade=new Timer{Interval=16};fade.Tick+=(sender,evt)=>{Opacity=Math.Min(1,Opacity+0.14);if(Opacity>=1)fade.Stop();};fade.Start();Shown+=async(s,e)=>{
try{int r=2;DwmSetWindowAttribute(Handle,33,ref r,4);}catch{} hot=RegisterHotKey(Handle,1,3,70);
try{
#if TEST
if(test){await CheckRun();Close();return;}
#endif

ReadScope();if(roots.Count>0)await Scan();else{status="先选择搜索范围";Invalidate();}}catch(Exception ex){status=ex.Message;Invalidate();if(test){Console.WriteLine(ex);Environment.ExitCode=1;Close();}}};
}
protected override void WndProc(ref Message m){if(m.Msg==786){WindowState=FormWindowState.Normal;Activate();input.Focus();input.SelectAll();}base.WndProc(ref m);}
void Open(bool view=false){if(hits.Count>0)try{System.Diagnostics.Process.Start("explorer.exe",(view?"\"":"/select,\"")+hits[index].file+"\"");}catch{status="无法定位文件";Invalidate();}}
void Filter(){string q=Q;hits=items.Where(i=>q==""||i.data.Lines.Any(l=>Clean(l.Text).Contains(q))).ToList();SelectHit(0);}
class PreviewRequest {
    public int Id,Width,Height;
    public byte[] Png;
}
int selection, originalWidth, originalHeight;
Item shown;
Task previewReady=Task.FromResult(0);
string previewHint="";
void SelectHit(int n){
    index=Math.Max(0,Math.Min(n,hits.Count-1));
    var item=hits.Count==0 ? null : hits[index];
    if(item!=null && item==shown && (pic!=null || !previewReady.IsCompleted)){Invalidate();return;}
    shown=item;
    selection++;
    if(pic!=null)pic.Dispose();
    pic=null;
    previewHint="";
    previewReady=LoadPreview(item,selection);
    Invalidate();
}
async Task LoadPreview(Item item,int id){
    if(item==null)return;
    try{
        if(Path.GetExtension(item.file).Equals(".webp",StringComparison.OrdinalIgnoreCase)){
            previewHint="正在载入 WebP 预览…";
            var request=new PreviewRequest{Id=id};
            await Read(item.file,request);
            if(id!=selection || IsDisposed)return;
            if(request.Png==null || request.Width<=0 || request.Height<=0)throw new IOException();
            using(var stream=new MemoryStream(request.Png))
            using(var image=Image.FromStream(stream))pic=new Bitmap(image);
            originalWidth=request.Width;
            originalHeight=request.Height;
        }else{
            using(var b=Image.FromFile(item.file)){
                if((long)b.Width*b.Height>40000000)throw new IOException();
                pic=new Bitmap(b);
            }
            originalWidth=pic.Width;
            originalHeight=pic.Height;
        }
        previewHint="";
    }catch{
        if(id!=selection || IsDisposed)return;
        previewHint="图片无法预览，请刷新或检查原图";
    }
    Invalidate();
}
int Start {get{return Math.Max(0,index-4);}}
protected override async void OnMouseClick(MouseEventArgs e){
int x=e.X,y=e.Y;
if(y<70&&x>=748)await Settings();
else if(y<70&&x>=660){if(scanning){++version;scanning=false;status="已停止，点击刷新继续";Save();Filter();Invalidate();}else if(roots.Count==0)await Settings();else await Scan();}else if(y>78&&y<135){if(x>825)input.Clear();input.Focus();}
else if(y>=196&&y<496&&x<305&&Start+(y-196)/60<hits.Count)SelectHit(Start+(y-196)/60);
else if(x>305&&y>=190&&y<500)Open(true);}
protected override void OnMouseWheel(MouseEventArgs e){SelectHit(index-Math.Sign(e.Delta));}
static void Box(Graphics g,Color c,int x,int y,int w,int h,int r){
using(var p=new System.Drawing.Drawing2D.GraphicsPath())using(var b=new SolidBrush(c)){
int d=r*2;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();g.FillPath(b,p);}}
static void LabelAt(Graphics g,string s,int x,int y,int size,Color c,int w=850,bool bold=false){
using(var f=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
using(var brush=new SolidBrush(c))using(var format=new StringFormat{FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter}){g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;g.DrawString(s,f,brush,new RectangleF(x,y,w,size+13),format);}}
protected override void OnPaint(PaintEventArgs e){
var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
Box(g,blue,26,22,36,36,11);g.DrawEllipse(Pens.White,35,30,14,14);g.DrawLine(Pens.White,48,43,54,49);
LabelAt(g,"拾图",72,23,23,ink,80,true);LabelAt(g,"本地图片搜索",140,30,14,muted);
LabelAt(g,roots.Count+" 个搜索位置",390,29,15,muted,255);LabelAt(g,scanning?"停止":"刷新",680,29,15,blue);
Box(g,blue,748,20,126,40,13);LabelAt(g,"搜索范围",779,28,16,Color.White);
Box(g,Color.FromArgb(194,209,252),25,77,850,59,18);Box(g,Color.White,27,79,846,55,16);
LabelAt(g,"×",837,86,24,muted);
LabelAt(g,"搜索结果   "+hits.Count,26,155,16,ink,250,true);LabelAt(g,status,314,156,14,muted,550);
for(int j=Start;j<Math.Min(Start+5,hits.Count);j++){
var it=hits[j];int y=196+(j-Start)*60;bool sel=j==index;
Box(g,sel?Color.FromArgb(222,231,255):Color.White,26,y,267,54,12);
LabelAt(g,Path.GetFileName(it.file),39,y+4,15,sel?blue:ink,238,true);
LabelAt(g,it.data.Lines.Where(l=>Clean(l.Text).Contains(Q)).Select(l=>l.Text).FirstOrDefault()??"无文字",39,y+28,12,muted,237);}
Box(g,Color.White,310,196,564,294,18);
if(pic!=null){
float z=Math.Min(532f/originalWidth,268f/originalHeight),x=592-originalWidth*z/2,y=343-originalHeight*z/2;
g.DrawImage(pic,x,y,originalWidth*z,originalHeight*z);
if(Q!="")foreach(var l in hits[index].data.Lines){
string s=Clean(l.Text);int a=s.IndexOf(Q,StringComparison.Ordinal);
if(a<0)continue;var r=l.r;float step=r.Width*z/s.Length;
using(var b=new SolidBrush(Color.FromArgb(108,255,193,0)))g.FillRectangle(b,x+r.X*z+a*step-1,y+r.Y*z-2,step*Q.Length+2,r.Height*z+4); }}else LabelAt(g,previewHint!=""?previewHint:roots.Count==0?"点击右上角，选择要搜索的文件夹":"没有匹配图片，试试更短的关键词",449,329,17,muted);
LabelAt(g,hot?"Ctrl + Alt + F   唤起搜索":"在上方输入图片中的文字",26,510,14,muted);LabelAt(g,"↑ ↓  切换图片      点击预览打开原图",315,510,14,muted);LabelAt(g,"回车定位原文件  ↗",735,508,15,blue);
}
}



