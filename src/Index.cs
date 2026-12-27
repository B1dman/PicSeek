using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
partial class PicSeek {
    List<string> roots=new List<string>(), deny=new List<string>();
    string home=AppDomain.CurrentDomain.BaseDirectory;
    string Cache {get{return Path.Combine(home,"index.dat");}}
    string Config {get{return Path.Combine(home,"scope.dat");}}
    bool scanning;
    int reused,skipped;
    static bool Under(string path,string dir){
        var key=dir.TrimEnd('\\')+"\\";
        return (path.TrimEnd('\\')+"\\").StartsWith(key,StringComparison.OrdinalIgnoreCase);
    }
    static byte[] LoadPrivate(string path){
        return ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser);
    }
    static void Write(string path,byte[] bytes){
        string tmp=path+".new";
        File.WriteAllBytes(tmp,ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser));
        if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
    }
    void ResetIndex(){
        version++;scanning=false;items.Clear();Filter();status="已清除索引，点击刷新重新识别";Invalidate();
        File.Delete(Cache);File.Delete(Cache+".new");
    }
    void Save(){
        try{
            using(var s=new MemoryStream())using(var w=new BinaryWriter(s)){
                w.Write(-2001); // CLIP int8, 512 normalized float32 values per indexed image
                foreach(var it in items){
                    w.Write(it.file);w.Write(it.stamp);w.Write(it.data.Lines.Count);
                    foreach(var l in it.data.Lines){
                        w.Write(l.Text);w.Write(l.r.X);w.Write(l.r.Y);w.Write(l.r.Width);w.Write(l.r.Height);
                    }
                    w.Write(it.data.Vector!=null);
                    if(it.data.Vector!=null)foreach(float value in it.data.Vector)w.Write(value);
                }
                Write(Cache,s.ToArray());
            }
        }catch{status="无法保存索引，请解压至可写目录";}
    }
    Dictionary<string,Item> Restore(){
        var dict=new Dictionary<string,Item>(StringComparer.OrdinalIgnoreCase);
        if(File.Exists(Cache))try{
            using(var s=new MemoryStream(LoadPrivate(Cache)))using(var r=new BinaryReader(s)){
                bool vectors=s.Length>=4&&r.ReadInt32()==-2001;
                if(!vectors)s.Position=0;
                while(s.Position<s.Length){
                    var it=new Item{file=r.ReadString(),stamp=r.ReadInt64(),data=new OcrResult()};
                    int n=r.ReadInt32();
                    for(int i=0;i<n;i++)it.data.Lines.Add(new Line{Text=r.ReadString(),r=new Rectangle(r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32())});
                    if(vectors&&r.ReadBoolean()){
                        it.data.Vector=new float[512];
                        for(int j=0;j<512;j++)it.data.Vector[j]=r.ReadSingle();
                    }
                    dict[it.file]=it;
                }
            }
        }catch{dict.Clear();}
        return dict;
    }
    static bool Safe(string path){
        try{return (File.GetAttributes(path)&(FileAttributes.System|FileAttributes.ReparsePoint|FileAttributes.Offline))==0;}
        catch{return false;}
    }
    static bool Local(string path){
        if(path.StartsWith(@"\\"))return false;
        var type=new DriveInfo(Path.GetPathRoot(path)).DriveType;
        return type==DriveType.Fixed||type==DriveType.Removable;
    }
    volatile int version;
    async Task Scan(){
        int v=++version;
        scanning=true;status="正在核对搜索范围…";Invalidate();
        var starts=roots.Where(r=>Local(r)).ToArray();var excludes=deny.ToArray();
        int errors=0;
        var old=await Task.Run(()=>Restore());
        var paths=await Task.Run(()=>{
            var files=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
            var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var pending=new Stack<string>(starts);
            while(pending.Count>0&&version==v){
                string d=pending.Pop();
                if(!seen.Add(d)||excludes.Any(a=>Under(d,a)))continue;
                try{
                    if(!Directory.Exists(d)){errors++;continue;}
                    if(new DirectoryInfo(d).Parent!=null&&!Safe(d)){errors++;continue;}
                    foreach(var p in Directory.EnumerateDirectories(d))pending.Push(p);
                    foreach(var p in Directory.EnumerateFiles(d)){
                        if(version!=v)break;
                        var ext=Path.GetExtension(p).ToLowerInvariant();
                        if(ext!=".png"&&ext!=".jpg"&&ext!=".jpeg"&&ext!=".bmp"&&ext!=".webp")continue;
                        try{
                            var f=new FileInfo(p);
                            if(!Safe(p)||f.Length>67108864){errors++;continue;}
                            files[p]=f.LastWriteTimeUtc.Ticks^f.Length;
                        }catch{errors++;}
                    }
                }catch{errors++;}
            }
            return files;
        });
        if(v!=version)return;
        items=new List<Item>();var todo=new List<string>();
        foreach(var p in paths){
            Item it;if(old.TryGetValue(p.Key,out it)&&it.stamp==p.Value)items.Add(it);else todo.Add(p.Key);
        }
        reused=items.Count;skipped=errors;Filter();
        int done=0;
        foreach(string path in todo){
            status="识别中  "+(reused+done)+" / "+paths.Count+"    ·    已复用 "+reused;Invalidate();
            try{
                var result=await Read(path);
                if(v!=version)return;
                items.Add(new Item{file=path,data=result,stamp=paths[path]});
            }catch{if(v!=version)return;skipped++;}
            done++;
            if(done%8==0)Filter();
            if(done%150==0)Save();
            await Task.Delay(65);
            if(v!=version)return;
        }
        Filter();
        var missing=items.Where(it=>it.data.Vector==null).ToArray();
        int features=0,failures=0;
        foreach(var it in missing){
            status="建立画面索引  "+features+" / "+missing.Length+"    ·    可先搜文字";Invalidate();
            try{
                var encoded=await Read(it.file,null,"PHOTO ");
                if(v!=version)return;
                it.data.Vector=encoded.Vector;
                if(encoded.Vector==null)failures++;
            }catch{if(v!=version)return;failures++;}
            features++;
            if(features%12==0&&byDescription)Filter();
            if(features%150==0)Save();
            if(features==3&&failures==3&&!File.Exists(Path.Combine(engineHome,@"model\model_quantized.onnx"))){
                failures=missing.Length;break;
            }
            await Task.Delay(15);
            if(v!=version)return;
        }
        scanning=false;
        status="已索引 "+items.Count+" 张    ·    复用 "+reused+" 张"+(skipped>0?"    ·    跳过 "+skipped+" 项":"");
        if(failures>0)status+="    ·    "+failures+" 张无画面索引";
        Save();Filter();Invalidate();
    }
    void ReadScope(){
        if(!File.Exists(Config))return;
        foreach(var s in Encoding.UTF8.GetString(LoadPrivate(Config)).Split('\n'))
            if(s.Length>1)(s[0]=='+'?roots:deny).Add(s.Substring(1));
    }
    async Task Settings(){
        using(var f=new RangeWindow(roots,deny)){
            if(f.ShowDialog(this)!=DialogResult.OK)return;
            try{
                if(f.clear){ResetIndex();return;}
                var data=String.Join("\n",f.rows);
                Write(Config,Encoding.UTF8.GetBytes(data));
                roots.Clear();deny.Clear();ReadScope();
                version++;scanning=false;
                items.RemoveAll(it=>!roots.Any(d=>Under(it.file,d))||deny.Any(d=>Under(it.file,d)));
                Save();input.Clear();Filter();
                if(roots.Count>0)await Scan();else{ResetIndex();status="从搜索范围添加文件夹";Invalidate();}
            }catch(Exception ex){MessageBox.Show(ex.Message,"请检查程序目录写入权限");}
        }
    }
    class RangeWindow:Form {
        public List<string> rows=new List<string>();
        public bool clear;
        int start;
        public RangeWindow(List<string> roots,List<string> excluded){
            rows.AddRange(roots.Select(d=>"+"+d));rows.AddRange(excluded.Select(d=>"-"+d));
            ClientSize=new Size(650,470);Text="搜索范围";DoubleBuffered=true;
            BackColor=Color.FromArgb(242,245,251);FormBorderStyle=FormBorderStyle.FixedDialog;
            MinimizeBox=MaximizeBox=false;StartPosition=FormStartPosition.CenterParent;
            MouseWheel+=(s,e)=>{start=Math.Max(0,Math.Min(rows.Count-5,start-Math.Sign(e.Delta)));Invalidate();};
        }
        protected override void OnMouseClick(MouseEventArgs e){
            int x=e.X,y=e.Y;
            if(y>=83&&y<135){
                using(var f=new FolderBrowserDialog{ShowNewFolderButton=false,Description=x<201?"添加本地文件夹或磁盘，包含子目录":"排除该目录及所有子目录"}){
                    if(f.ShowDialog(this)!=DialogResult.OK)return;
                    string p=f.SelectedPath;
                    if(!Local(p)){MessageBox.Show("请选择本地磁盘或移动存储");return;}
                    string entry=(x<201?"+":"-")+p;
                    if(!rows.Contains(entry,StringComparer.OrdinalIgnoreCase))rows.Add(entry);
                    start=Math.Max(0,rows.Count-5);
                }
            }else if(y>=149&&y<374&&x>=561){
                int i=start+(y-149)/45;
                if(i<rows.Count)rows.RemoveAt(i);
                start=Math.Max(0,Math.Min(start,rows.Count-5));
            }else if(y>=406&&y<453){
                if(x<165){
                    if(MessageBox.Show("清除已保存的文字和路径索引？原图与已保存的范围会保留，下次启动将重新识别。","清除索引",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
                    clear=true;
                }else if(x<465)return;
                DialogResult=DialogResult.OK;
            }
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var c=Color.FromArgb(50,91,221);var m=Color.FromArgb(82,97,125);
            LabelAt(g,"搜索范围",24,16,24,Color.MidnightBlue,250,true);
            LabelAt(g,"包含子文件夹  ·  排除优先  ·  仅在本机加密保存索引",26,54,14,m);
            Box(g,c,25,86,166,44,14);LabelAt(g,"＋ 添加文件夹",47,95,17,Color.White);
            Box(g,Color.White,206,86,166,44,14);LabelAt(g,"－ 排除文件夹",229,95,17,c);
            if(rows.Count==0)LabelAt(g,"还没有选择文件夹",237,243,18,m);
            for(int i=start;i<Math.Min(start+5,rows.Count);i++){
                int y=149+(i-start)*45;bool add=rows[i][0]=='+';
                Box(g,Color.White,25,y,600,41,12);
                LabelAt(g,add?"包含":"排除",39,y+9,15,add?c:Color.Firebrick);
                LabelAt(g,rows[i].Substring(1),104,y+9,15,m,448);
                LabelAt(g,"移除",570,y+9,14,m);
            }
            if(rows.Count>5)LabelAt(g,"滚轮浏览  ·  共 "+rows.Count+" 条",26,378,13,m);
            LabelAt(g,"清除索引",30,416,16,Color.Firebrick);
            Box(g,c,466,405,159,44,14);LabelAt(g,"保存并扫描",499,414,17,Color.White);
        }
    }
}

