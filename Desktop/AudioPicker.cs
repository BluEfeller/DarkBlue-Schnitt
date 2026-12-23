using System.IO;
using System.Windows;
using System.Windows.Controls;
namespace DarkBlue;
public partial class Editor {
    readonly Dictionary<string,string> soundFiles=new();
    readonly Dictionary<string,Task<string>> preparing=new();
    readonly string soundFolder=Path.Combine(Path.GetTempPath(),"DarkBluE-"+Guid.NewGuid());
    async Task<string> PreviewAudio(Clip c){
        c=c.Copy();Directory.CreateDirectory(soundFolder);
        var target=Path.Combine(soundFolder,Guid.NewGuid()+".m4a");
        await SoundCache.Extract(c,target,life.Token);
        soundFiles[c.AudioKey]=target;return target;
    }
    async Task PrepareSounds(Project p,FrameBuffer session){
        foreach(var c in playingAudio.Where(c=>c.End>origin&&c.Audio&&p.Level(c)>0&&c.Streams.Length>1).DistinctBy(c=>c.AudioKey)){
            if(stream!=session||closing)return;
            if(soundFiles.ContainsKey(c.AudioKey))continue;
            Status($"Vorschauton {c.SoundIndex+1} wird vorbereitet …");
            if(!preparing.TryGetValue(c.AudioKey,out var task))preparing[c.AudioKey]=task=PreviewAudio(c);
            try{await task;}finally{preparing.Remove(c.AudioKey);}
        }
    }
    void ClearSoundFiles(){try{if(Directory.Exists(soundFolder))Directory.Delete(soundFolder,true);}catch(IOException){}catch(UnauthorizedAccessException){}}
    int[] SelectStreams(Clip clip){
        var dialog=new Window{Owner=this,Title="Ton trennen",Width=565,Height=335,MinWidth=405,MinHeight=270,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var pane=new DockPanel{Margin=new Thickness(16)};dialog.Content=pane;
        var header=new TextBlock{Text=$"{clip.Name}   ·   {clip.Attached.Length} Tonspur(en)\nJede Auswahl bekommt eine eigene Spur. Die übrigen Tonspuren bleiben am Videoclip.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)};
        DockPanel.SetDock(header,Dock.Top);pane.Children.Add(header);
        var bar=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        DockPanel.SetDock(bar,Dock.Bottom);pane.Children.Add(bar);
        var list=new StackPanel();pane.Children.Add(new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        var available=clip.Attached;var checks=available.Select(s=>new CheckBox{Content=s.Label,ToolTip=s.Label,IsChecked=available.Length==1,Margin=new Thickness(6,7,0,7)}).ToList();
        foreach(var item in checks)list.Children.Add(item);
        Button Create(string title){var b=new Button{Content=title,Padding=new Thickness(12,5,12,5),Margin=new Thickness(4)};bar.Children.Add(b);return b;}
        Create("Alle").Click+=(_,_)=>checks.ForEach(c=>c.IsChecked=true);
        Create("Abbrechen").IsCancel=true;
        Create("Trennen").Click+=(_,_)=>{if(checks.Any(c=>c.IsChecked==true))dialog.DialogResult=true;else MessageBox.Show(dialog,"Bitte mindestens eine Spur auswählen.");};
        return dialog.ShowDialog()==true?Enumerable.Range(0,checks.Count).Where(i=>checks[i].IsChecked==true).Select(i=>available[i].Index).ToArray():[];
    }
    async Task RefreshMetadata(Project owner){
        if(!ready)return;
        foreach(var group in owner.Assets.Concat(owner.Clips).Where(c=>c.Kind!="text"&&((c.Aspect==0&&c.Kind!="audio")||(c.Audio&&c.Streams.Length==0))).GroupBy(c=>c.File).ToArray()){
            try{
                var info=await FF.Probe(group.Key);
                if(owner!=project||closing)return;
                foreach(var c in group){c.Aspect=info.Aspect;c.Streams=info.Streams;}
                Outline();Media.Items.Refresh();
            }catch(Exception e){Status("Metadaten · "+e.Message);}
        }
    }
    async void Detach(){
        if(Chosen is not {Kind:"video",Audio:true} c)return;
        StopPlay();
        try{
            if(c.Streams.Length==0){
                var data=await FF.Probe(c.File);if(c!=Chosen||closing)return;
                c.Streams=data.Streams;c.Aspect=data.Aspect;
            }
            if(c.Streams.Length==0){Status("Keine Tonspur vorhanden.");return;}
            var ids=SelectStreams(c);if(ids.Length==0)return;
            Checkpoint();
            var sounds=project.SeparateSelected(c,ids);
            if(c.Audio)_=Wave(c);foreach(var a in sounds)_=Wave(a);
            Line.Selected=sounds[0];active=sounds[0].Track;Sync();
            Scroll.ScrollToVerticalOffset(Math.Max(0,(project.Tracks.Count-1-active)*34-20));
            Status($"{sounds.Count} Tonspur(en) getrennt · Rückgängig mit "+HintKey("Rückgängig"));
        }catch(Exception e){MessageBox.Show(e.Message,"Ton trennen");}
    }
}
