using System.IO;
using static DarkBlue.FF;
namespace DarkBlue;

static class Export {
    static List<string> Codec(string encoder,int quality){
            List<string> args=["-c:v",encoder];
            if(encoder=="libx264")args.AddRange(["-preset","medium","-crf",quality.ToString()]);
            else if(encoder=="h264_amf")args.AddRange(["-quality","quality","-rc","cqp","-qp_i",quality.ToString(),"-qp_p",quality.ToString()]);
            else if(encoder=="h264_qsv")args.AddRange(["-preset","medium","-global_quality",quality.ToString()]);
            else args.AddRange(["-preset","p5","-rc","vbr","-b:v","0","-cq",quality.ToString()]);
            args.AddRange(["-pix_fmt",encoder=="libx264"?"yuv420p":"nv12"]);
            return args;
    }
    public static async Task<bool> CheckEncoder(string name,string size,int fps){
        List<string> args=["-v","error","-nostdin","-f","lavfi","-i",$"color=black:s={size}:r={fps}","-frames:v","5"];
        args.AddRange(Codec(name,18));args.AddRange(["-f","null","-"]);
        using var probe=Run("ffmpeg",args.ToArray());
        var err=probe.StandardError.ReadToEndAsync();
        using var timeout=new CancellationTokenSource(10000);
        using var reg=timeout.Token.Register(()=>Stop(probe));
        await probe.WaitForExitAsync();await err;
        return probe.ExitCode==0;
    }
    public static async Task Render(Project project,string destination,string encoder,int quality,Action<double> progress,CancellationToken cancel){
        var temp=Path.Combine(Path.GetDirectoryName(destination)!,".render-"+Guid.NewGuid()+".mp4");
        var graph=Path.GetTempFileName();
        try{
            int w=int.Parse(project.Size.Split('x')[0]),h=int.Parse(project.Size.Split('x')[1]),fps=project.Fps;
            string length=N(project.Duration);
            List<string> args=["-v","error","-nostdin","-filter_complex_threads","3"];
            List<string> filters=[$"color=c=black:s={w}x{h}:r={fps}:d={length},format=yuv420p[v0]"];
            List<string> audio=[];
            int layer=0,i=0;
            foreach(var c in project.Clips.Concat(project.ExtraAudio()).OrderBy(c=>c.Track)){
                var track=project.Tracks[c.Track];
                var start=N(c.Start);var d=N(c.Dur);
                double fi=c.InFade,fo=c.OutFade;
                if(c.Kind is "text" or "image")args.AddRange(["-loop","1","-framerate",fps.ToString()]);
                else args.AddRange(["-ss",N(c.SrcIn)]);
                args.AddRange(["-threads","2","-t",c.Kind is "text" or "image"?d:N(c.Dur*c.Speed),"-protocol_whitelist","file","-i",c.File]);
                if(c.Kind!="audio"&&!track.Hidden){
                    int sw=Math.Max(2,2*(int)Math.Round(w*c.Scale/2)),sh=Math.Max(2,2*(int)Math.Round(h*c.Scale/2));
                    List<string> fx=[$"setpts=(PTS-STARTPTS)/{N(c.Kind is "text" or "image"?1:c.Speed)}",$"fps={fps}",$"scale={sw}:{sh}:force_original_aspect_ratio=decrease:force_divisible_by=2:flags=lanczos","setsar=1"];
                    bool animated=c.Motion&&c.Keys.Any(k=>k.Zoom.HasValue);
                    if(animated)fx.RemoveAt(2);
                    if(c.Filter().Length>0)fx.Add(c.Filter());
                    if(c.Bright!=0||c.Sat!=1||c.Contrast!=1)fx.Add($"eq=brightness={N(c.Bright)}:saturation={N(c.Sat)}:contrast={N(c.Contrast)}");
                    if(c.Keying)fx.Add($"format=rgba,colorkey=0x00ff00:{N(c.Threshold)}:0.08");
                    fx.Add($"format=rgba,colorchannelmixer=aa={N(c.Opacity)},format=yuva420p");
                    if(fi>0)fx.Add($"fade=in:st=0:d={N(fi)}:alpha=1");
                    if(fo>0)fx.Add($"fade=out:st={N(c.Dur-fo)}:d={N(fo)}:alpha=1");
                    if(animated){
                        string z=c.Expr(true,true);
                        fx.Add($"scale=w='max(2,2*round({w}*({z})/2))':h='max(2,2*round({h}*({z})/2))':eval=frame:force_original_aspect_ratio=decrease:force_divisible_by=2:flags=lanczos");
                        fx.Add("setsar=1");
                    }
                    filters.Add($"[{i}:v]"+string.Join(",",fx)+$",setpts=PTS+{start}/TB[c{i}]");
                    string Pos(string dim,double a,double b)=>$"({dim}-{dim.ToLowerInvariant()})/2+{dim}*({c.VisualExpr(dim=="W")})";
                    filters.Add($"[v{layer}][c{i}]overlay=x='{Pos("W",c.X,c.XEnd)}':y='{Pos("H",c.Y,c.YEnd)}':enable='gte(t,{start})*lt(t,{N(c.End)})':eof_action=pass:repeatlast=0[v{layer+1}]");
                    layer++;
                }
                if(c.Audio&&project.Level(c)>0){
                    string af=$"[{i}:a:{c.SoundIndex}]asetpts=PTS-STARTPTS,aresample=48000,aformat=channel_layouts=stereo,volume={N(project.Level(c))}";
                    double tempo=c.Speed;
                    while(tempo<.5){af+=",atempo=0.5";tempo*=2;}
                    while(tempo>2){af+=",atempo=2";tempo/=2;}
                    if(tempo!=1)af+=",atempo="+N(tempo);
                    af+=",atrim=duration="+d;
                    if(fi>0)af+=$",afade=in:st=0:d={N(fi)}";
                    if(fo>0)af+=$",afade=out:st={N(c.Dur-fo)}:d={N(fo)}";
                    filters.Add(af+$",adelay={(long)Math.Round(c.Start*48000)}S:all=1[a{i}]");
                    audio.Add($"[a{i}]");
                }
                i++;
            }
            if(audio.Count>0)filters.Add(string.Concat(audio)+$"amix=inputs={audio.Count}:normalize=0,alimiter=limit=0.97:latency=1,apad[out]");
            filters.Add($"[v{layer}]"+project.OutputFilter()+"[final]");
            await File.WriteAllTextAsync(graph,string.Join(";\n",filters),cancel);
            args.AddRange(["-/filter_complex",graph,"-map","[final]"]);
            if(audio.Count>0)args.AddRange(["-map","[out]","-c:a","aac","-b:a","256k"]);
            args.AddRange(["-t",length]);
            args.AddRange(Codec(encoder,quality));
            args.AddRange(["-movflags","+faststart","-progress","pipe:1",temp]);
            cancel.ThrowIfCancellationRequested();
            using var process=Run("ffmpeg",args.ToArray());
            using var reg=cancel.Register(()=>Stop(process));
            var errors=process.StandardError.ReadToEndAsync();
            while(await process.StandardOutput.ReadLineAsync() is string line)
                if(line.StartsWith("out_time_us=")&&long.TryParse(line[12..],out long us))progress(Math.Clamp(us/10000d/project.Duration,0,99));
            await process.WaitForExitAsync();cancel.ThrowIfCancellationRequested();
            if(process.ExitCode!=0)throw new Exception((await errors).Trim());
            File.Move(temp,destination,true);progress(100);
        }finally{File.Delete(graph);File.Delete(temp);}
    }
}
