using System.Text.Json.Serialization;
using static DarkBlue.FF;
namespace DarkBlue;

static class Presets {
    public static bool Fades(string code)=>code is "fade" or "rise" or "float";
    public static (double x,double y,double alpha) Sample(string code,bool exit,double progress){
        double u=Math.Clamp(exit?progress:1-progress,0,1);
        double d=u*u*(3-2*u);
        return (code switch {"left"=>-d,"right"=>d,"float"=>(exit?.24:-.24)*d,_=>0},
                code switch {"up"=>-d,"down"=>d,"rise"=>.24*d,_=>0},Fades(code)?1-u:1);
    }
}
public partial class Clip {
    public string Intro {get;set;}="none";
    public string Outro {get;set;}="none";
    public double IntroSec {get;set;}=.6;
    public double OutroSec {get;set;}=.6;
    [JsonIgnore] public double InFade=>Math.Min(Dur,Math.Max(FadeIn,Presets.Fades(Intro)?IntroSec:0));
    [JsonIgnore] public double OutFade=>Math.Min(Dur,Math.Max(FadeOut,Presets.Fades(Outro)?OutroSec:0));
    public (double x,double y) Offset(double t){
        var a=Presets.Sample(Intro,false,t/Math.Max(.000001,Math.Min(Dur,IntroSec)));
        var b=Presets.Sample(Outro,true,1-(Dur-t)/Math.Max(.000001,Math.Min(Dur,OutroSec)));
        return(a.x+b.x,a.y+b.y);
    }
    public (double x,double y) VisualAt(double t){
        var a=At(t);var b=Offset(t);return(a.x+b.x,a.y+b.y);
    }
    public string VisualExpr(bool horizontal){
        string term=Expr(horizontal);
        void Add(string code,bool exit,double seconds){
            var v=Presets.Sample(code,exit,exit?1:0);
            double distance=horizontal?v.x:v.y;if(distance==0)return;
            double d=Math.Max(.000001,Math.Min(Dur,seconds));
            string u=exit?$"clip((t-{N(End-d)})/{N(d)},0,1)":$"clip(({N(Start+d)}-t)/{N(d)},0,1)";
            term+=$"+({N(distance)})*{u}*{u}*(3-2*{u})";
        }
        Add(Intro,false,IntroSec);Add(Outro,true,OutroSec);return term;
    }
    public int[] Detached {get;set;}=[];
    public bool MixRemaining {get;set;}
    [JsonIgnore] public SoundStream[] Attached=>Streams.Where(s=>!Detached.Contains(s.Index)).ToArray();
}
public partial class Project {
    public IEnumerable<Clip> ExtraAudio(){
        foreach(var c in Clips.Where(c=>c.Kind=="video"&&c.Audio&&c.MixRemaining))
            foreach(var s in c.Attached.Where(s=>s.Index!=c.SoundIndex)){
                var a=c.Copy();a.Kind="audio";a.SoundIndex=s.Index;a.MixRemaining=false;yield return a;
            }
    }
    public string OutputSize {get;set;}="";
    public string OutputMode {get;set;}="fit";
    [JsonIgnore] public string Output=>string.IsNullOrEmpty(OutputSize)?Size:OutputSize;
    public static bool ValidSize(string size){
        var p=size.Split('x');
        return p.Length==2&&int.TryParse(p[0],out int w)&&int.TryParse(p[1],out int h)&&size==$"{w}x{h}"&&
            w is >=64 and <=8192&&h is >=64 and <=8192&&w%2==0&&h%2==0&&w*h<=8192*4320&&Math.Max(w,h)<=8*Math.Min(w,h);
    }
    public static string CanvasSize(int w,int h,int a,int b){
        int factor=2*(int)Math.Ceiling(Math.Max((double)w/a,(double)h/b)/2);
        while(factor>0&&!ValidSize($"{factor*a}x{factor*b}"))factor-=2;
        return $"{factor*a}x{factor*b}";
    }
    public string OutputFilter(){
        if(Size==Output)return "null";
        var s=Output.Replace('x',':');
        if(OutputMode=="dar")return $"scale={s}:flags=lanczos,setdar=ratio={Size.Replace('x','/')}:max=65535";
        bool crop=OutputMode=="fill";
        string resize=crop?"increase":"decrease";
        string finish=crop?$"crop={s}":$"pad={s}:(ow-iw)/2:(oh-ih)/2";
        return $"scale={s}:force_original_aspect_ratio={resize}:force_divisible_by=2:flags=lanczos,{finish},setsar=1";
    }
}
