using static DarkBlue.FF;
namespace DarkBlue;
public class Track {
    public string Name {get;set;}="";
    public string Kind {get;set;}="video";
    public bool Muted {get;set;}
    public bool Hidden {get;set;}
    public double Volume {get;set;}=1;
    public double Speed {get;set;}=1;
    public Track Copy()=>(Track)MemberwiseClone();
    public static List<Track> Defaults()=>[new(){Name="Ton 1",Kind="audio"},new(){Name="Ton 2",Kind="audio"},new(){Name="Video 1"},new(){Name="Video 2"},new(){Name="Titel",Kind="text"}];
}
public record MotionKey(double Time,double X,double Y,double? Zoom=null);
public partial class Clip {
    public List<MotionKey> Keys {get;set;}=[];
    public double Speed {get;set;}=1;
    public bool Smooth {get;set;}
    public string Effect {get;set;}="Original";
    public static readonly Dictionary<string,string> Filters=new(){
      ["Original"]="",["Schwarzweiß"]="hue=s=0",["Sepia"]="colorchannelmixer=.393:.769:.189:0:.349:.686:.168:0:.272:.534:.131",
      ["Kühl"]="colorbalance=rm=-0.10:bm=0.16",["Warm"]="colorbalance=rm=0.15:bm=-0.10",
      ["Negativ"]="negate",["Weichzeichnen"]="gblur=sigma=6",["Schärfen"]="unsharp=5:5:1.2",
      ["Spiegeln ↔"]="hflip",["Spiegeln ↕"]="vflip",["180° drehen"]="hflip,vflip",["Vignette"]="vignette=PI/5"
    };
    public string Filter()=>Filters.GetValueOrDefault(Effect,"");
    public void Retime(double rate){
        if(!double.IsFinite(rate)||rate<.0625||rate>16)throw new ArgumentOutOfRangeException(nameof(rate));
        var factor=Speed/rate;Dur*=factor;IntroSec*=factor;OutroSec*=factor;FadeIn*=factor;FadeOut*=factor;
        Keys=Keys.Select(k=>k with {Time=k.Time*factor}).ToList(); Speed=rate;
    }
    public void PutKey(double t,double x,double y,double? zoom=null){
        t=Math.Clamp(t,0,Dur);
        Keys.RemoveAll(k=>Math.Abs(k.Time-t)<.00001);
        Keys.Add(new(t,x,y,zoom));Keys.Sort((a,b)=>a.Time.CompareTo(b.Time));Motion=true;
    }
    public (double x,double y) At(double t){
        if(!Motion)return (X,Y);
        if(Keys.Count==0)return Interpolate(new(0,X,Y),new(Dur,XEnd,YEnd),t);
        for(int i=1;i<Keys.Count;i++)if(t<=Keys[i].Time)return Interpolate(Keys[i-1],Keys[i],t);
        return (Keys[^1].X,Keys[^1].Y);
    }
    (double,double) Interpolate(MotionKey a,MotionKey b,double t){
        double f=Math.Clamp((t-a.Time)/Math.Max(.000001,b.Time-a.Time),0,1);
        if(Smooth)f=f*f*(3-2*f);
        return(a.X+(b.X-a.X)*f,a.Y+(b.Y-a.Y)*f);
    }
    public double ScaleAt(double t){
        if(!Motion||Keys.Count==0)return Scale;
        for(int i=1;i<Keys.Count;i++)if(t<=Keys[i].Time){
            var a=Keys[i-1];var b=Keys[i];
            return Interpolate(a with{X=a.Zoom??Scale},b with{X=b.Zoom??Scale},t).Item1;
        }
        return Keys[^1].Zoom??Scale;
    }
    public string Expr(bool horizontal,bool zoom=false){
        string Val(MotionKey key)=>N(zoom?(key.Zoom??Scale):horizontal?key.X:key.Y);
        if(!Motion)return N(horizontal?X:Y);
        List<MotionKey> k=Keys.Count==0?[new(0,X,Y),new(Dur,XEnd,YEnd)]:Keys;
        string term=Val(k[^1]);
        for(int i=k.Count-2;i>=0;i--){
            var from=k[i];var to=k[i+1];
            string u=$"clip((t-({N((zoom?0:Start)+from.Time)}))/{N(Math.Max(.000001,to.Time-from.Time))},0,1)";
            if(Smooth)u=$"({u}*{u}*(3-2*{u}))";
            term=$"if(lt(t,{N((zoom?0:Start)+to.Time)}),({Val(from)})+(({Val(to)})-({Val(from)}))*{u},{term})";
        }
        return term;
    }
}
public partial class Project {
    public List<Track> Tracks {get;set;}=Track.Defaults();
    public void InsertTrack(int i,Track t){
        Tracks.Insert(i,t);foreach(var c in Clips)if(c.Track>=i)c.Track++;
    }
    public void SpeedTrack(int id,double value){
        var tr=Tracks[id];double ratio=tr.Speed/value;
        foreach(var c in Clips.Where(c=>c.Track==id)){c.Start*=ratio;c.Retime(c.Speed/ratio);}
        tr.Speed=value;
    }
    public double Level(Clip c)=>Tracks[c.Track].Muted?0:Math.Clamp(Tracks[c.Track].Volume*c.Volume,0,1);
}
