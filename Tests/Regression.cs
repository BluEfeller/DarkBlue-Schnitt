using DarkBlue;
static class Regression {
    static void Check(bool value,string label){if(!value)throw new Exception(label);}
    public static async Task Run(string root,Clip source){
        AlignmentTests.Run();
        var c=source.Copy();c.Start=0;c.SrcIn=0;c.Dur=2;c.Track=2;c.Motion=false;
        var p=new Project{Size="1280x720",Clips=[c]};
        var b=p.Divide(c,1)!;
        b.Scale=.5;b.X=-.22;
        using(var v=new Preview()){
            for(int i=0;i<60;i++){
                double t=i/30d;
                var frame=v.Frame([t<1?c:b],t,640,360,30,default,t<1?[b]:[]);
                if(i>=30){
                    int first=Enumerable.Range(0,640).First(x=>frame[(180*640+x)*4]>160);
                    Check(first==19,"50 percent left drift "+first);
                }
            }
            Check(v.Starts==1,"continuous decode count "+v.Starts);
        }
        b.Motion=true;b.XEnd=.25;b.YEnd=-.25;b.FreezeAt(.5);
        Check(b.At(.1)==b.At(.9),"Freeze");
        Console.WriteLine("Alignment, handles, 100/50 cut, fixed bounds, continuous decoder OK");
        var z=source.Copy();z.Motion=false;z.Keys.Clear();z.Start=z.SrcIn=z.X=z.Y=0;z.Dur=1;z.Intro="rise";z.IntroSec=.25;z.Outro="fade";z.OutroSec=.2;
        z.PutKey(0,0,0,1);z.PutKey(1,0,0,.5);
        var custom=new Project{Size=Project.CanvasSize(534,932,16,9),OutputSize="534x932",OutputMode="dar",Clips=[z]};
        File.WriteAllText(root+"/test.json",System.Text.Json.JsonSerializer.Serialize(custom));
        custom=Project.Load(root+"/test.json");
        Check(custom.Clips[0].ScaleAt(.5)==.75&&z.Fade(.9) is >.49 and <.51,"motion");
        foreach(var mode in new[]{"fit","fill","dar"}){
            custom.OutputMode=mode;string dest2=root+"/"+mode+".mp4";
            await Export.Render(custom,dest2,"libx264",19,_=>{},default);
            var info=await FF.Probe(dest2);
            Check(Math.Abs(info.Aspect-(mode=="dar"?16d/9:534d/932))<.001,"ratio "+mode+" "+info.Aspect);
            if(mode=="dar"){
                using var inspect=FF.Run("ffmpeg","-v","error","-ss","0.5","-i",dest2,"-frames:v","1","-pix_fmt","gray","-f","rawvideo","pipe:1");
                byte[] pixels=new byte[534*932];await inspect.StandardOutput.BaseStream.ReadExactlyAsync(pixels);
                int span=pixels.Skip(466*534).Take(534).Count(x=>x>10);
                Check(span is >390 and <410,"animated width "+span);
            }
        }
        Console.WriteLine("534x932 fit, fill, 16:9 DAR, animated width and fades OK");
        var demo=await DemoProject.Create(Path.GetFullPath("../Demo"));
        var video=demo.Clips[0];Check(video.Streams.Length==3&&video.Streams[1].Title=="Bass","metadata");
        var part=demo.Copy();var v3=part.Clips[0];
        part.SeparateSelected(v3,[2]);v3.MixRemaining=true;
        Check(v3.Audio&&v3.Attached.Length==2&&part.ExtraAudio().Single().SoundIndex==1,"kept audio");
        var mix=part.Copy();mix.Clips.RemoveAll(a=>a.Kind=="text"||a.Track==3);
        foreach(var a in mix.Clips)a.Dur=.8;
        var mixfile=root+"/mixed.mp4";
        await Export.Render(mix,mixfile,"libx264",20,_=>{},default);
        Check((await FF.Probe(mixfile)).Streams.Length==1,"mixed stereo");
        File.WriteAllText(root+"/audio.json",System.Text.Json.JsonSerializer.Serialize(mix));
        var loaded=Project.Load(root+"/audio.json");
        Check(loaded.ExtraAudio().Single().SoundIndex==1&&loaded.Clips[0].Attached.Length==2,"persist mix");
        part.SeparateSelected(v3,[0]);Check(v3.Attached.Single().Index==1&&v3.SoundIndex==1,"original id");
        var both=demo.Copy();var two=both.SeparateSelected(both.Clips[0],[0,1,2]);
        Check(two[0].Track!=two[1].Track&&two[1].SoundIndex==1&&!both.Clips[0].Audio,"separate both");
        var one=demo.SeparateSelected(video,[1]).Single();Check(one.SoundIndex==1,"select second");
        video.Audio=false;var temp=root+"/preview.m4a";await SoundCache.Extract(one,temp,default);
        var original=await FF.Wave(video.File,default,1);var preview=await FF.Wave(temp,default);
        var different=await FF.Wave(video.File,default,0);
        Check(original.Zip(preview,(x,y)=>Math.Abs(x-y)).Average()<.002,"preview stream mismatch");
        Check(original.Zip(different,(x,y)=>Math.Abs(x-y)).Average()>.02,"test sources too similar");
        demo.Clips.RemoveAll(c=>c.Kind=="text"||c.Track==3);
        foreach(var item in demo.Clips)item.Dur=1.5;
        var dest=root+"/soundtest.mp4";await Export.Render(demo,dest,"libx264",19,_=>{},default);
        var output=await FF.Wave(dest,default);
        double Difference(float[] a)=>a.Skip(10).Take(49).Zip(output.Skip(10),(x,y)=>Math.Abs(x-y)).Average();
        Console.WriteLine($"audio distances: intended {Difference(original):F3}, other {Difference(different):F3}");
        Check(Difference(original)<Difference(different),"wrong stream exported");
        Console.WriteLine("3-stream MP4 analysis, individual and joint separation, cache, waveform and export OK");
    }
}
