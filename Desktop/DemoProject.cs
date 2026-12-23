using System.IO;
namespace DarkBlue;
static class DemoProject {
    public static async Task<Project> Create(string folder){
            var p=new Project{Size="1280x720"};
            foreach(string name in new[]{"Licht.mp4","Orbit.mp4","Puls.wav","Bass.wav"})
                p.Assets.Add(await FF.Probe(Path.Combine(folder,name)));
            var first=p.Assets[0].Copy();first.Effect="Kühl";
            var second=p.Assets[1].Copy();second.Start=2;second.Track=3;second.Scale=.5;second.Intro="rise";second.Outro="fade";second.IntroSec=second.OutroSec=.7;second.Smooth=true;
            second.X=second.XEnd=-.20;second.Y=second.YEnd=.08;
            var title=new Clip{Name="DarkBluE   /   MOTION",Start=.2,Dur=4.8,Font=76,FadeIn=.55,FadeOut=.7,Smooth=true};
            title.PutKey(0,-.26,-.32);title.PutKey(1.6,0,-.32);title.PutKey(4.8,0,-.32);

            p.Clips=[first,second,title];
            return p;
    }
}
