using DarkBlue;
static class Editing {
    public static async Task Test(Clip original,string root){
        var c=original.Copy();c.Start=0;c.Dur=2;c.Track=2;c.Volume=.7;
        var p=new Project{Clips=[c],Size="1280x720"};
        foreach(int tr in new[]{0,1})p.Clips.Add(new Clip{Kind="audio",Track=tr,Start=.1,Dur=.5,File=c.File,Audio=true,Volume=0});
        var sound=p.Separate(c);
        if(c.Audio||!sound.Audio||sound.Track!=2||c.Track!=3||sound.Volume!=.7||sound.Dur!=c.Dur||sound.Start!=c.Start)throw new Exception("Separate");
        if(p.Divide(sound,.5) is not {} second||second.SrcIn!=.5||second.Dur!=1.5)throw new Exception("Audio split");
        p.Clips.Remove(second);
        var pasted=p.Paste(second,1,.5);
        if(pasted==second||pasted.Track!=1||pasted.SrcIn!=.5||pasted.Start!=.5)throw new Exception("Paste");
        p.RemoveLane(0);
        if(c.Track!=2||pasted.Track!=0||p.Fits(0,c))throw new Exception("Remove track");
        var dst=Path.Combine(root,"detach.mp4");
        await Export.Render(p,dst,"libx264",20,_=>{},default);
        if(!(await FF.Probe(dst)).Audio)throw new Exception("Missing sound");
        Console.WriteLine("Detached audio, automatic track, split, cut, paste, remove track, audio export OK");
        using var v=new Preview();
        using var buffer=new FrameBuffer(v,p,0,640,360);
        await buffer.Ready.WaitAsync(TimeSpan.FromSeconds(10));
        if(buffer.Count<4||buffer.Count>8)throw new Exception("Preroll");
        for(int i=0;i<60;i++){
            FrameBuffer.Picture? pic=null;
            for(int j=0;j<1000&&pic==null;j++){pic=buffer.Take(i/30d);if(pic==null)await Task.Delay(1);}
            if(pic==null||pic.Data[0]<200||Math.Abs(pic.Time-i/30d)>.0001)throw new Exception("Playback: "+i);
            buffer.Release(pic);
        }
        await buffer.Worker;
        var next=new FrameBuffer(v,p,0,640,360);await next.Ready;next.Dispose();await next.Worker.WaitAsync(TimeSpan.FromSeconds(5));
        Console.WriteLine("Playback preroll, 60 frames in order, restart and cancellation OK");
    }
}
