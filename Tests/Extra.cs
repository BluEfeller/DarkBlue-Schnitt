using DarkBlue;
static class Extra {
    public static async Task Run(string root,Clip source,Clip picture){
        var clip=source.Copy();clip.Dur=2;clip.Volume=.8;
        var overlay=picture.Copy();overlay.Track=3;overlay.Start=0;overlay.Dur=2;overlay.Scale=.3;overlay.FadeIn=0;
        overlay.Smooth=true;overlay.PutKey(0,-.3,0);overlay.PutKey(1,0,0);overlay.PutKey(2,.3,0);
        Project p=new(){Clips=[clip,overlay],Size="1280x720"};
        p.InsertTrack(2,new Track{Kind="audio",Name="Ton 3"});
        p.InsertTrack(5,new Track{Kind="video",Name="Video 3"});
        if(clip.Track!=3||overlay.Track!=4||p.Tracks.Count!=7)throw new Exception("Track shifts");
        p.SpeedTrack(3,2);p.SpeedTrack(4,2);
        if(clip.Dur!=1||overlay.Keys[1].Time!=.5||overlay.At(.5).x!=0)throw new Exception("Tempo/keys");
        p.Tracks[3].Volume=.5;if(Math.Abs(p.Level(clip)-.4)>.001)throw new Exception("Gain");
        var copy=p.Copy();copy.Clips[1].Keys.Clear();copy.Tracks[3].Muted=true;
        if(copy.Level(copy.Clips[0])!=0||p.Level(clip)==0||overlay.Keys.Count!=3)throw new Exception("Undo");
        var dst=root+"/tempo.mp4";
        await Export.Render(p,dst,"libx264",17,_=>{},default);
        var result=await FF.Probe(dst);
        using var v=new Preview();
        if(Math.Abs(result.Dur-1)>.05||!result.Audio)throw new Exception("Speed output");
        foreach(var t in new[]{.1,.5,.9}){
            var data=v.Frame([result],t,640,360,30,default);
            int center=(180*640+320)*4;
            if((data[center+2]>180)!=(t==.5))throw new Exception("Motion "+t);
        }
        Console.WriteLine("Track insert, gain, mute, copy, tempo, smooth keyframes OK");
        foreach(string name in Clip.Filters.Keys){
            clip.Effect=name;
            var data=v.Frame([clip],.1,640,360,30,default);
            if(data[3]==0)throw new Exception(name);
        }
        Console.WriteLine("All preview filters OK");
        clip.Effect="Schwarzweiß";p.Tracks[3].Muted=true;overlay.Track=5;p.Tracks[5].Hidden=true;
        p.SpeedTrack(3,.5);
        var out2=root+"/slow.mp4";await Export.Render(p,out2,"libx264",19,_=>{},default);
        var slow=await FF.Probe(out2);
        if(slow.Audio||Math.Abs(slow.Dur-4)>.05)throw new Exception("Mute/speed");
        var pixel=v.Frame([slow],.5,640,360,30,default);
        if(Math.Abs(pixel[0]-pixel[2])>8)throw new Exception("Grayscale");
        Console.WriteLine("Slow motion, hidden overlay, grayscale and silent export OK");
    }
}
