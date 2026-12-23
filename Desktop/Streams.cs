using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Globalization;
namespace DarkBlue;
public record SoundStream(int Index,string Title,string Language,string Codec,int Channels,int Hz){
    public string Label=>$"{Index+1} · {(Title.Length>0?Title:"Ton "+(Index+1))} · {Language} · {Codec} · {Channels} Kanäle · {Hz} Hz";
    public static SoundStream From(JsonElement s,int index){
        static string Read(JsonElement root,string key)=>root.ValueKind==JsonValueKind.Object&&root.TryGetProperty(key,out var value)?value.ToString():"";
        s.TryGetProperty("tags",out var tags);
        string name=Read(tags,"title");if(name=="")name=Read(tags,"handler_name");
        string lang=Read(tags,"language");
        int.TryParse(Read(s,"channels"),out var channels);int.TryParse(Read(s,"sample_rate"),out var rate);
        return new(index,name,lang is "" or "und"?"–":lang,Read(s,"codec_name"),channels,rate);
    }
}
public partial class Clip {
    public SoundStream[] Streams {get;set;}=[];
    public int SoundIndex {get;set;}
    public double Aspect {get;set;}
    [JsonIgnore] public string AudioKey=>File+"|a:"+SoundIndex;
    public void FreezeAt(double t){
        Scale=ScaleAt(t);(X,Y)=At(Math.Clamp(t,0,Dur));XEnd=X;YEnd=Y;Motion=false;Keys.Clear();
    }
    public static double AspectOf(JsonElement s){
        if(!s.TryGetProperty("width",out var width)||!s.TryGetProperty("height",out var height)||height.GetInt32()<=0)return 0;
        double ratio=width.GetDouble()/height.GetDouble();
        if(s.TryGetProperty("display_aspect_ratio",out var dar)){
            var parts=dar.ToString().Split(':');
            if(parts.Length==2&&int.TryParse(parts[0],out int a)&&int.TryParse(parts[1],out int b)&&a>0&&b>0)ratio=(double)a/b;
        }
        if(s.TryGetProperty("side_data_list",out var list))
            foreach(var d in list.EnumerateArray())if(d.TryGetProperty("rotation",out var rotation)&&Math.Abs(rotation.GetDouble())%180==90)return 1/ratio;
        return ratio;
    }
}
public partial class Project {
    public List<Clip> SeparateSelected(Clip video,int[] indices){
        var chosen=indices.Distinct().ToArray();
        if(chosen.Length==0||chosen.Any(i=>i<0||i>=video.Streams.Length||video.Detached.Contains(i))||!video.Audio||!Clips.Contains(video)||video.Kind!="video")throw new InvalidOperationException("Bitte verfügbare Tonspuren auswählen.");
        var result=new List<Clip>();double level=video.Volume;
        foreach(int i in chosen){
            video.Audio=true;video.Volume=level;
            var c=Separate(video);c.SoundIndex=i;c.MixRemaining=false;c.Peaks=null;
            c.Name=$"A{i+1} · {video.Streams[i].Title} · {video.Name}";
            result.Add(c);
        }
        video.Detached=[..video.Detached,..chosen];
        var rest=video.Attached;
        if(rest.Length>0){
            video.Audio=true;video.Volume=level;video.Peaks=null;
            if(chosen.Contains(video.SoundIndex))video.SoundIndex=rest[0].Index;
        }
        if(rest.Length<2)video.MixRemaining=false;
        return result;
    }
}
public static class SoundCache {
    // WPF's player cannot address arbitrary container audio streams.
    public static async Task Extract(Clip clip,string target,CancellationToken cancel){
        var codec=clip.Streams[clip.SoundIndex].Codec;
        var mode=codec=="aac"?new[]{"-c:a","copy"}:new[]{"-ac","2","-c:a","aac","-b:a","224k"};
        using var p=FF.Run("ffmpeg",["-v","error","-nostdin","-protocol_whitelist","file","-i",clip.File,"-map","0:a:"+clip.SoundIndex,"-vn","-sn",..mode,target]);
        using var reg=cancel.Register(()=>FF.Stop(p));
        string error=await p.StandardError.ReadToEndAsync();
        await p.WaitForExitAsync();cancel.ThrowIfCancellationRequested();
        if(p.ExitCode!=0)throw new IOException(error);
    }
}
