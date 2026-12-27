using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class PicSeek {
    bool byDescription;
    int queryVersion;
    string literal="", description="", lastQuery="", searchMessage="";
    float[] queryVector;
    Task searchReady=Task.FromResult(0);

    void SwitchMode(bool descriptive){
        if(byDescription==descriptive)return;
        if(byDescription)description=input.Text;else literal=input.Text;
        byDescription=descriptive;
        string value=descriptive?description:literal;
        if(value==input.Text)Filter();else input.Text=value;
        input.Focus();
        input.SelectAll();
        Invalidate();
    }

    readonly Dictionary<Item,Bitmap> thumbnails=new Dictionary<Item,Bitmap>();
    Task thumbnailsReady=Task.FromResult(0);
    void ClearThumbnails(){
        foreach(var bmp in thumbnails.Values)bmp.Dispose();
        thumbnails.Clear();
    }
    async Task LoadThumbnails(int id){
        if(!byDescription || Q=="" || IsDisposed)return;
        var visible=hits.Skip(Start).Take(5).ToArray();
        foreach(var old in thumbnails.Keys.Except(visible).ToArray()){
            thumbnails[old].Dispose();
            thumbnails.Remove(old);
        }
        foreach(var item in visible){
            if(thumbnails.ContainsKey(item))continue;
            try{
                var req=new PreviewRequest{Id=id,Mini=true};
                await Read(item.file,req);
                if(id!=selection || IsDisposed)return;
                using(var buffer=new System.IO.MemoryStream(req.Png))
                using(var image=Image.FromStream(buffer))thumbnails[item]=new Bitmap(image);
                Invalidate();
            }catch{if(id!=selection || IsDisposed)return;}
        }
    }

    void DrawModes(Graphics g){
        var tone=Color.FromArgb(238,242,251);
        Box(g,tone,36,86,151,41,13);
        Box(g,blue,byDescription?112:39,89,72,35,11);
        LabelAt(g,"文字",55,94,16,byDescription?muted:Color.White,55,true);
        LabelAt(g,"描述",128,94,16,byDescription?Color.White:muted,55,true);
    }

    void Filter(){
        int v=++queryVersion;
        searchMessage="";
        string q=Q;
        if(!byDescription||q==""){
            hits=items.Where(i=>q==""||i.data.Lines.Any(l=>Clean(l.Text).Contains(q))).ToList();
            SelectHit(0);
            searchReady=Task.FromResult(0);
        }else{
            searchReady=Rank(input.Text.Trim(),v);
        }
    }
    static float Score(float[] vector,float[] query){
        float sum=0;
        for(int j=0;j<query.Length;j++)sum+=vector[j]*query[j];
        return sum;
    }

    async Task Rank(string phrase,int v){
        try{
            if(phrase!=lastQuery||queryVector==null){
                hits.Clear();
                searchMessage="正在理解描述…";
                SelectHit(0);
                await Task.Delay(230);
                if(v!=queryVersion||IsDisposed)return;
                var request=await Read(phrase,null,"TEXT ");
                if(v!=queryVersion||IsDisposed)return;
                if(request==null||request.Vector==null)throw new InvalidOperationException();
                lastQuery=phrase;
                queryVector=request.Vector;
            }
            var images=items.Where(it=>it.data.Vector!=null).ToArray();
            var query=queryVector;
            var ranked=await Task.Run(()=>images.OrderByDescending(it=>Score(it.data.Vector,query)).Take(30).ToList());
            if(v!=queryVersion||IsDisposed)return;
            hits=ranked;
            searchMessage=hits.Count==0?(scanning?"正在为图片建立描述索引…":"暂无画面索引，请检查模型文件后刷新"):"";
            SelectHit(0);
        }catch{
            if(v!=queryVersion||IsDisposed)return;
            hits.Clear();
            searchMessage="无法搜索描述，请检查模型或换个说法";
            SelectHit(0);
        }
    }
}
