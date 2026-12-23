namespace DarkBlue;

public partial class Project {
    public static string Lane(Clip clip)=>clip.Kind=="image"?"video":clip.Kind;
    public bool Fits(int id,Clip c)=>id>=0&&id<Tracks.Count&&Tracks[id].Kind==Lane(c);
    public Clip Paste(Clip copy,int id,double time){
        if(!Fits(id,copy))throw new InvalidOperationException("Bitte eine passende Spur wählen.");
        var c=copy.Copy();c.Start=Math.Max(0,time);c.Track=id;
        Clips.Add(c);return c;
    }
    public Clip Separate(Clip video){
        if(!Clips.Contains(video)||!video.Audio||video.Kind!="video")throw new InvalidOperationException("Kein eingebetteter Ton.");
        var sound=video.Copy();sound.Kind="audio";sound.Motion=false;sound.Keys.Clear();sound.Effect="Original";
        sound.Volume=Level(video);
        int target=Tracks.FindIndex(t=>t.Kind=="audio"&&!t.Muted&&t.Volume==1&&t.Speed==1&&!Clips.Any(c=>Tracks[c.Track]==t&&c.Start<video.End&&c.End>video.Start));
        if(target<0){
            target=Tracks.FindLastIndex(t=>t.Kind=="audio")+1;
            int k=1;while(Tracks.Any(t=>t.Name=="Ton "+k))k++;
            InsertTrack(target,new(){Kind="audio",Name="Ton "+k});
        }
        sound.Track=target;video.Audio=false;video.Volume=0;Clips.Add(sound);return sound;
    }
    public bool Removable(int id)=>id>=0&&id<Tracks.Count&&Tracks.Count(t=>t.Kind==Tracks[id].Kind)>1;
    public void RemoveLane(int id){
        if(!Removable(id))return;
        Clips.RemoveAll(c=>c.Track==id);Tracks.RemoveAt(id);
        foreach(var c in Clips)if(c.Track>id)c.Track--;
    }
    public Clip? Divide(Clip c,double time){
        double left=Math.Round(time*Fps)/Fps-c.Start;
        if(!Clips.Contains(c)||left<.5/Fps||c.Dur-left<.5/Fps)return null;
        var b=c.Copy();b.Start=c.Start+left;b.Dur-=left;
        if(c.SourceDur>0)b.SrcIn+=left*c.Speed;
        b.Keys=b.Keys.Select(k=>k with{Time=k.Time-left}).ToList();
        if(c.Motion&&c.Keys.Count==0){
            var pt=c.At(left);b.X=c.XEnd=pt.x;b.Y=c.YEnd=pt.y;
        }
        b.Intro="none";c.Outro="none";b.FadeIn=0;c.FadeOut=0;c.Dur=left;Clips.Insert(Clips.IndexOf(c)+1,b);
        return b;
    }
}
