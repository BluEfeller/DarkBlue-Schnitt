using DarkBlue;
using System.Globalization;
CultureInfo.CurrentCulture=new CultureInfo("de-DE");
PluginTests.Run();Console.WriteLine("Plugin API v1 OK");
if(args is ["--update-test",var archive]){UpdateTests.Run(archive);return;}
var root=Directory.CreateTempSubdirectory();
try{
    string path=root.FullName+"/Blau ä.mp4",dest=root.FullName+"/Film.mp4",png=root.FullName+"/Bild.png";
    using(var p=FF.Run("ffmpeg","-v","error","-f","lavfi","-i","color=blue:s=320x180:d=2","-f","lavfi","-i","sine=d=2","-c:v","libx264","-c:a","aac",path))await p.WaitForExitAsync();
    using(var p=FF.Run("ffmpeg","-v","error","-f","lavfi","-i","color=red:s=320x180","-frames:v","1",png))await p.WaitForExitAsync();
    var c=await FF.Probe(path);
    var pic=await FF.Probe(png);
    if(!c.Audio||c.Kind!="video"||pic.Kind!="image")throw new Exception("Probe");
    var peaks=await FF.Wave(path,default);
    if(peaks.Max()<=.05)throw new Exception("Waveform");
    Console.WriteLine("Probe and waveform OK");
    using var prev=new Preview();
    byte[] Frame(Clip clip,double t)=>prev.Frame([clip],t,640,360,30,default);
    foreach(var t in new[]{0,.03334,.06667,1.1,.03334,.75})
        if(Frame(c,t)[0]<210)throw new Exception("Preview");
    if(Frame(pic,0)[2]<210)throw new Exception("Image");
    Console.WriteLine("Preview, seeking and still OK");
    var clock=System.Diagnostics.Stopwatch.StartNew();
    for(int i=0;i<60;i++)prev.Frame([c],i/30d,960,540,30,default);
    Console.WriteLine($"60 synthetic frames @540p {clock.ElapsedMilliseconds}ms");
    clock.Restart();
    for(int i=0;i<120;i++)prev.Frame([c],(59-i%20)/30d,960,540,30,default);
    Console.WriteLine($"120 cached reads {clock.ElapsedMilliseconds}ms");
    c.Dur=1;var split=c.Copy();split.Start=split.SrcIn=1;
    pic.Track=3;pic.Dur=1;pic.Start=1;pic.FadeIn=.2;pic.Motion=true;pic.XEnd=.25;
    var project=new Project{Size="1280x720",Clips=[c,split,pic]};
    var projectPath=path+".json";File.WriteAllText(projectPath,System.Text.Json.JsonSerializer.Serialize(project));
    var restored=Project.Load(projectPath);
    await Export.Render(restored,dest,"libx264",17,n=>Console.WriteLine(n),default);
    var output=await FF.Probe(dest);
    if(!output.Audio||Math.Abs(output.Dur-2)>.05||Frame(output,.5)[0]<210||Frame(output,1.6)[(180*640+320)*4+2]<210)throw new Exception("Export");
    Console.WriteLine("Project, export colors, audio and duration OK");
    prev.Dispose();
    await Extra.Run(root.FullName,c,pic);
    await Editing.Test(c,root.FullName);
    await Regression.Run(root.FullName,c);
}finally{root.Delete(true);}
if(args.Length==2){
    var demo=await DemoProject.Create(Path.GetFullPath(args[0]));
    var title=demo.Clips.Single(c=>c.Kind=="text");
    title.File=Path.GetFullPath(args[1]);
    if(!await Export.CheckEncoder("libx264",demo.Size,demo.Fps))throw new Exception("CPU probe");
    await Export.Render(demo,Path.GetFullPath("Demo-0.3.mp4"),"libx264",18,_=>{},default);
    Console.WriteLine("Demo export OK");
}
