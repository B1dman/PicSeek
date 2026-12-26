using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.IO;
using System.Linq;
partial class PicSeek {
    class Test {
        [STAThread]public static void Main(){
            SetProcessDPIAware();Application.EnableVisualStyles();Application.Run(new PicSeek(true));
        }
    }
    void Assert(bool b,string name){
        if(!b)throw new Exception(name);Console.WriteLine("PASS "+name);
    }
    void Snap(Control c,string name){
        using(var b=new Bitmap(4*c.ClientSize.Width,4*c.ClientSize.Height,System.Drawing.Imaging.PixelFormat.Format24bppRgb)){
            using(var g=Graphics.FromImage(b)){
                g.ScaleTransform(4,4);g.Clear(c.BackColor);InvokePaint(c,new PaintEventArgs(g,c.ClientRectangle));
                if(c==this)LabelAt(g,input.Text,53,89,22,ink);
            }
            b.Save(name+".png",System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    async Task CheckRun(){
        engineHome=Path.Combine(Environment.CurrentDirectory,"PicSeek");home=Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory,Guid.NewGuid().ToString())).FullName+"\\";
        string a=Directory.CreateDirectory(home+"截图").FullName,b=Directory.CreateDirectory(a+"\\活动").FullName,
        c=Directory.CreateDirectory(home+"下载").FullName,d=Directory.CreateDirectory(a+"\\隐私").FullName;
        string p=b+"\\IMG_1020.png";
        File.Copy("fixtures/IMG_1020.png",p);
        File.Copy("fixtures/IMG_1021.png",c+"\\IMG_1021.png");
        File.Copy("fixtures/IMG_1022.png",a+"\\IMG_1022.png");
        File.Copy("fixtures/IMG_1020.png",d+"\\hidden.png");
        File.WriteAllText(c+"\\bad.jpg","bad");
        roots.AddRange(new[]{a,b,c});deny.Add(d);
        Console.WriteLine("System hotkey: "+hot);
        await Scan();Assert(items.Count==3&&skipped==1&&reused==0,"recursive, overlap, exclusion and corrupt file");
        roots.Remove(b);input.Text="南门集合";
        Assert(hits.Count==1&&hits[0].file==p&&pic!=null,"match");
        status="已索引 3 张";Snap(this,"preview");input.Text="南门";Snap(this,"half");input.Clear();Snap(this,"list");using(var empty=new RangeWindow(new System.Collections.Generic.List<string>(),new System.Collections.Generic.List<string>()))Snap(empty,"empty");
        using(var f=new RangeWindow(new System.Collections.Generic.List<string>{@"D:\截图",@"D:\下载"},new System.Collections.Generic.List<string>{@"D:\截图\隐私"}))Snap(f,"scope");
        input.Text="取件码";Assert(hits.Count==1,"pickup");
        input.Text="不存在";Assert(hits.Count==0&&pic==null,"empty");
        input.Clear();items.Clear();await Scan();Assert(reused==3,"disk reuse");
        File.SetLastWriteTimeUtc(p,DateTime.UtcNow.AddMinutes(-3));
        File.Delete(a+"\\IMG_1022.png");await Scan();Assert(reused==1&&items.Count==2,"change and delete");
        deny.Add(b);await Scan();Assert(items.Count==1&&Restore().Count==1,"exclude cached");
        ResetIndex();Assert(!File.Exists(Cache)&&items.Count==0,"clear");
        Directory.Delete(home,true);
    }
}


