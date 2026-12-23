using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
namespace DarkBlue;

// Single consumer. Sequential reads reuse the current FFmpeg process.
sealed class Preview : IDisposable {
    [DllImport("DarkNative")]static extern void Blend([In,Out]byte[] dst,byte[] src,int w,int h,int left,int top,int width,int height,int opacity,int bright,int contrast,int sat,int key,int threshold,int softness);
    sealed class Reader:IDisposable {
        public Process? P;
        public int Next; public string Effect="";
        public void Dispose(){FF.Stop(P);P?.Dispose();P=null;}
    }
    readonly Dictionary<(string,int,double),Reader> readers=new();
    readonly Dictionary<(string,int),byte[]> cache=new();
    readonly Queue<(string,int)> fifo=new();
    int w,h,fps;
    byte[] dst=[];
    public void Dispose(){foreach(var r in readers.Values)r.Dispose();readers.Clear();cache.Clear();fifo.Clear();}
    public int Starts {get;private set;}
    static (string,int,double) Id(Clip c)=>(c.File+"|"+c.Effect,c.Track,Math.Round(c.Start-c.SrcIn/c.Speed,6));
    Reader Open(Clip c,int frame){
        var id=Id(c);
        if(!readers.TryGetValue(id,out var r))readers[id]=r=new();
        if(r.Effect!=c.Effect||r.P==null||r.Next>frame||frame-r.Next>Math.Max(8,c.Speed+1)){
            r.Dispose();r.Next=frame;r.Effect=c.Effect;
            string effect=c.Filter().Length>0?c.Filter()+",":"";
            Starts++;r.P=FF.Run("ffmpeg","-v","error","-nostdin","-filter_threads","2","-threads","3","-ss",FF.N((double)frame/fps),"-protocol_whitelist","file","-i",c.File,"-an","-sn","-vf",
                $"fps={fps},scale={w}:{h}:force_original_aspect_ratio=decrease:flags=bilinear,{effect}format=bgra,pad={w}:{h}:(ow-iw)/2:(oh-ih)/2:color=black@0","-threads","2","-pix_fmt","bgra","-f","rawvideo","pipe:1");
            _=r.P.StandardError.ReadToEndAsync();
        }
        return r;
    }
    byte[] Read(Clip c,int frame,CancellationToken cancel){
        var key=(c.File+"|"+c.Effect,frame);
        if(cache.TryGetValue(key,out var found))return found;
        var r=Open(c,frame);
        using var reg=cancel.Register(()=>FF.Stop(r.P));
        try{
            byte[] data;
            if(cache.Count>=Math.Max(4,96000000/(w*h*4))){
                var oldest=fifo.Dequeue();data=cache[oldest];cache.Remove(oldest);
            }else data=new byte[w*h*4];
            do{
                r.P!.StandardOutput.BaseStream.ReadExactly(data);r.Next++;
            }while(r.Next<=frame);
            cache[key]=data;fifo.Enqueue(key);
            return data;
        }catch{r.Dispose();throw;}
    }
    public byte[] Frame(List<Clip> layers,double time,int width,int height,int rate,CancellationToken cancel,List<Clip>? upcoming=null){
        if(w!=width||h!=height||fps!=rate){Dispose();w=width;h=height;fps=rate;}
        // A split with a continuous source time reuses the same decoder.
        var keep=layers.Select(Id).ToHashSet();
        if(upcoming!=null)foreach(var c in upcoming){
            var id=Id(c);
            if(!keep.Add(id)||readers.ContainsKey(id))continue;
            cancel.ThrowIfCancellationRequested();
            // The pipe back-pressures FFmpeg after it decodes the first frame.
            Open(c,c.Kind=="image"?0:(int)Math.Floor(c.SrcIn*fps+1e-6));
        }
        foreach(var file in readers.Keys.Where(k=>!keep.Contains(k)).ToArray()){readers[file].Dispose();readers.Remove(file);}
        if(dst.Length!=w*h*4)dst=new byte[w*h*4];else Array.Clear(dst);
        foreach(var c in layers){
            cancel.ThrowIfCancellationRequested();
            var index=c.Kind=="image"?0:(int)Math.Floor((c.SrcIn+(time-c.Start)*c.Speed)*fps+1e-6);
            byte[] src;
            try{src=Read(c,index,cancel);}
            catch(EndOfStreamException) when(index>0&&!cancel.IsCancellationRequested){src=Read(c,index-1,cancel);}
            double zoom=c.ScaleAt(time-c.Start);var pos=c.VisualAt(time-c.Start);
            int x=(int)Math.Round((.5-zoom/2+pos.x)*w);
            int y=(int)Math.Round((.5-zoom/2+pos.y)*h);
            int threshold=(int)(195075*c.Threshold*c.Threshold);
            Blend(dst,src,w,h,x,y,(int)(w*zoom),(int)(h*zoom),(int)(255*c.Opacity*c.Fade(time)),(int)(c.Bright*255),(int)(256*c.Contrast),(int)(256*c.Sat),c.Keying?0x00ff00:-1,threshold,(int)(195075*Math.Pow(c.Threshold+.08,2))-threshold);
        }
        return dst;
    }
}
