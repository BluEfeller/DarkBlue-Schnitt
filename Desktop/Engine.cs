using System.Diagnostics;
using System.IO;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DarkBlue;
public partial class Clip {
    public string Name {get;set;}="Titel";
    public string File {get;set;}="";
    public string Kind {get;set;}="text";
    public int Track {get;set;}=4;
    public double Start {get;set;}
    public double Dur {get;set;}=4;
    public double SrcIn {get;set;}
    public double SourceDur {get;set;}
    public bool Audio {get;set;}
    public double Volume {get;set;}=1;
    public double Scale {get;set;}=1;
    public double Opacity {get;set;}=1;
    public double X {get;set;}
    public double Y {get;set;}
    public double XEnd {get;set;}
    public double YEnd {get;set;}
    public bool Motion {get;set;}
    public bool Keying {get;set;}
    public double Threshold {get;set;}=.25;
    public double Bright {get;set;}
    public double Contrast {get;set;}=1;
    public double Sat {get;set;}=1;
    public double FadeIn {get;set;}
    public double FadeOut {get;set;}
    public int Font {get;set;}=80;
    public string Color {get;set;}="#FFFFFF";
    [JsonIgnore] public double End=>Start+Dur;
    [JsonIgnore] public float[]? Peaks;
    public Clip Copy(){var c=(Clip)MemberwiseClone();c.Keys=Keys.ToList();return c;}
    public double Fade(double t)=>(InFade>0?Math.Clamp((t-Start)/InFade,0,1):1)*(OutFade>0?Math.Clamp((End-t)/OutFade,0,1):1);
    public override string ToString()=>Name;
}
public partial class Project {
    public int Version {get;set;}=2;
    public int Fps {get;set;}=30;
    public string Size {get;set;}="1920x1080";
    public List<Clip> Clips {get;set;}=[];
    public List<Clip> Assets {get;set;}=[];
    [JsonIgnore] public double Duration=>Clips.Select(c=>c.End).DefaultIfEmpty().Max();
    public Project Copy()=>new(){Tracks=Tracks.Select(t=>t.Copy()).ToList(),Size=Size,OutputSize=OutputSize,OutputMode=OutputMode,Fps=Fps,Assets=Assets.ToList(),Clips=Clips.Select(c=>c.Copy()).ToList()};
    public static string[] Sizes=["1920x1080","1280x720","3840x2160","1080x1920","1080x1080"];
    public static int[] Rates=[24,25,30,48,50,60,90,100,120];
    public static Project Load(string file){
        var p=JsonSerializer.Deserialize<Project>(System.IO.File.ReadAllText(file))!;
        if(p.Tracks.Count<1||p.Tracks.Any(t=>t.Speed<.25||t.Speed>4||t.Volume<0||t.Volume>1||t.Kind is not ("audio" or "video" or "text"))||p.Version!=2||!ValidSize(p.Size)||!ValidSize(p.Output)||p.OutputMode is not ("fit" or "fill" or "dar")||!Rates.Contains(p.Fps))throw new Exception("Unbekanntes Projektformat.");
        foreach(var c in p.Clips.Concat(p.Assets)){
            if(c.Streams.Where((s,i)=>s.Index!=i).Any()||c.IntroSec<0||c.OutroSec<0||c.SoundIndex<0||c.SoundIndex>=Math.Max(1,c.Streams.Length)||c.Aspect<0||c.Aspect>1000||c.Track<0||c.Track>=p.Tracks.Count||c.Speed<.0625||c.Speed>16||c.Keys.Count>64||c.Keys.Any(k=>k.Zoom is <.05 or >4||Math.Abs(k.X)>2||Math.Abs(k.Y)>2)||c.Volume<0||c.Volume>1||c.Opacity<0||c.Opacity>1||c.Threshold<.01||c.Threshold>1||c.Start<0||c.Dur<=0||c.End>1382400||c.Scale<.05||c.Scale>4||Math.Abs(c.X)>2||Math.Abs(c.Y)>2||Math.Abs(c.XEnd)>2||Math.Abs(c.YEnd)>2||c.SrcIn<0||c.Font<1||c.Font>500||c.Kind is not ("text" or "audio" or "video" or "image"))throw new Exception("Ungültiger Clip.");
            if(c.Kind!="text"&&(!Path.IsPathFullyQualified(c.File)||!System.IO.File.Exists(c.File)))throw new Exception("Medium fehlt: "+c.File);
        }
        return p;
    }
}
static class FF {
    public static string Bin(string name){
        var exe=Path.Combine(AppContext.BaseDirectory,"tools",name+".exe");
        return File.Exists(exe)?exe:name;
    }
    public static string N(double n)=>n.ToString("0.########",CultureInfo.InvariantCulture);
    public static Process Run(string name,params string[] args){
        var info=new ProcessStartInfo(Bin(name)){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
        foreach(var s in args)info.ArgumentList.Add(s);
        return Process.Start(info)!;
    }
    public static async Task<Clip> Probe(string file){
        using var p=Run("ffprobe","-v","error","-protocol_whitelist","file","-show_streams","-show_format","-of","json",file);
        var err=p.StandardError.ReadToEndAsync();
        using var doc=JsonDocument.Parse(await p.StandardOutput.ReadToEndAsync());
        await p.WaitForExitAsync();
        if(p.ExitCode!=0)throw new Exception(await err);
        var streams=doc.RootElement.GetProperty("streams").EnumerateArray().ToArray();
        bool v=streams.Any(s=>s.GetProperty("codec_type").GetString()=="video"&&s.GetProperty("disposition").GetProperty("attached_pic").GetInt32()==0);
        bool a=streams.Any(s=>s.GetProperty("codec_type").GetString()=="audio");
        bool img=Path.GetExtension(file).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".webp";
        double len=img?5:double.Parse(doc.RootElement.GetProperty("format").GetProperty("duration").GetString()!,CultureInfo.InvariantCulture);
        if((!a&&!v)||!double.IsFinite(len)||len<=0||len>86400)throw new Exception("Format oder Länge wird nicht unterstützt.");
        var sounds=streams.Where(s=>s.GetProperty("codec_type").GetString()=="audio").Select((s,i)=>SoundStream.From(s,i)).ToArray();
        double aspect=v?Clip.AspectOf(streams.First(s=>s.GetProperty("codec_type").GetString()=="video"&&s.GetProperty("disposition").GetProperty("attached_pic").GetInt32()==0)):0;
        return new(){Streams=sounds,Aspect=aspect,File=file,Name=Path.GetFileName(file),Kind=img?"image":v?"video":"audio",Track=v?2:0,Audio=a,Dur=len,SourceDur=img?0:len};
    }
    [DllImport("DarkNative")]static extern void Peaks(short[] data,int count,[Out]float[] output,int bins);
    public static async Task<float[]> Wave(string file,CancellationToken cancel,int soundIndex=0){
        using var p=Run("ffmpeg","-v","error","-nostdin","-protocol_whitelist","file","-i",file,"-map","0:a:"+soundIndex,"-vn","-ac","1","-ar","2000","-f","s16le","pipe:1");
        using var reg=cancel.Register(()=>Stop(p));
        _=p.StandardError.ReadToEndAsync();
        var result=new List<float>();
        byte[] buffer=new byte[80000];short[] pcm=new short[40000];
        while(true){
            int n=await p.StandardOutput.BaseStream.ReadAtLeastAsync(buffer,buffer.Length,false,cancel);
            if(n<2)break;
            Buffer.BlockCopy(buffer,0,pcm,0,n);
            var peaks=new float[(n+79)/80];Peaks(pcm,n/2,peaks,peaks.Length);result.AddRange(peaks);
        }
        return result.ToArray();
    }
    public static void Stop(Process? p){try{if(p!=null&&!p.HasExited)p.Kill(true);}catch{}}
}
