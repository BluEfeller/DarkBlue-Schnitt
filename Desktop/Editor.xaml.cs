using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Text.Json;
using System.IO;
using Microsoft.Win32;

namespace DarkBlue;
public partial class Editor:Window {
    Project project=new();
    Clip? Chosen=>Line.Selected;
    double Pos=>Line.Time;
    string? path;
    bool syncing,dirty,closing,ready;
    readonly List<Project> undo=[],redo=[];
    readonly CancellationTokenSource life=new();
    readonly SemaphoreSlim waveSlots=new(1);
    readonly Dictionary<string,float[]> waves=new();
    readonly DispatcherTimer saveTimer=new(){Interval=TimeSpan.FromSeconds(2)};
    static readonly string Recovery=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DarkBlueSchnitt","Autosave.dbcut2");
    const string ProjectType="DarkBluE Desktop|*.dbcut2";
    public Editor(){
        InitializeComponent();
        Line.MouseRightButtonUp+=TimelineMenu;Line.Focusable=true;Line.PreviewMouseLeftButtonDown+=(_,_)=>Line.Focus();Tips();EffectBtn.Click+=(_,_)=>ShowEffects();
        Rate.ItemsSource=Project.Rates;
        Line.PickTrack=ChooseTrack;Line.EditDone=EditDone;
        Line.Pick=c=>{Keyboard.ClearFocus();active=Line.ActiveTrack=c.Track;Line.Selected=c;Inspect();Outline();Line.InvalidateVisual();};
        Line.Seek=Seek;Line.BeforeEdit=Checkpoint;Line.Changed=()=>{Request();Line.InvalidateVisual();};Line.Committed=Sync;
        Scroll.SizeChanged+=(_,_)=>ResizeLine();
        Zoom.ValueChanged+=(_,_)=>ResizeLine();
        Scroll.ScrollChanged+=(_,_)=>{Line.ViewLeft=Scroll.HorizontalOffset;Line.ViewWidth=Scroll.ViewportWidth;Line.InvalidateVisual();};
        Scroll.PreviewMouseWheel+=(_,e)=>{
            double px=e.GetPosition(Scroll).X;
            double t=(px+Scroll.HorizontalOffset-Timeline.LeftPad)/Line.Zoom;
            Zoom.Value+=Math.Sign(e.Delta)*.33;
            Scroll.ScrollToHorizontalOffset(t*Line.Zoom+Timeline.LeftPad-px);e.Handled=true;
        };
        Resolution.Click+=(_,_)=>PickFormat();
        Rate.SelectionChanged+=(_,_)=>{if(!syncing&&Rate.SelectedItem is int f){Checkpoint();project.Fps=f;Sync();}};
        PreviewSize.SelectionChanged+=(_,_)=>{StopPlay();Request();};
        Button Bind(Button b,Action act){b.Click+=(_,_)=>act();return b;}
        Bind(OpenBtn,Open);Bind(NewBtn,()=>{if(Confirm())Replace(new(),null);});
        Bind(SaveBtn,()=>Save(false));Bind(SaveAsBtn,()=>Save(true));
        Bind(PlayBtn,Toggle);Bind(HomeBtn,()=>{Seek(0);Scroll.ScrollToHome();});
        Bind(BackBtn,()=>Seek(Pos-1d/project.Fps));Bind(NextBtn,()=>Seek(Pos+1d/project.Fps));
        Bind(UndoBtn,()=>Restore(undo,redo));Bind(RedoBtn,()=>Restore(redo,undo));
        Bind(VideoAddBtn,()=>AddTrack("video"));Bind(AudioAddBtn,()=>AddTrack("audio"));
        Bind(SettingsBtn,()=>{StopPlay();ShowSettings();Tips();});DemoBtn.Click+=async(_,_)=>await Demo();
        Bind(TextBtn,()=>Add(new Clip(),Pos));Bind(CopyBtn,Duplicate);Bind(DeleteBtn,Delete);
        Bind(SoundBtn,Detach);Bind(CutBtn,Split);Bind(FitBtn,Fit);
        ProbeBtn.Click+=async(_,_)=>{
            if(!ready)return;
            StopPlay();ProbeBtn.IsEnabled=false;
            try{
                var results=new List<string>();
                string size=project.Output;int rate=project.Fps;
                foreach(var codec in new[]{"libx264","h264_nvenc","h264_amf","h264_qsv"}){
                    Status("Prüfe "+codec+" …");
                    var ok=await Export.CheckEncoder(codec,size,rate);
                    results.Add(codec+"   ·   "+(ok?"Test bestanden":"nicht verfügbar oder Fehler"));
                }
                MessageBox.Show(this,string.Join(Environment.NewLine,results),"Encoder-Test bei "+size+" / "+rate+" fps");Status("Encoder-Test beendet.");
            }catch(Exception ex){Status(ex.Message);}finally{ProbeBtn.IsEnabled=true;}
        };
        RenderBtn.Click+=async(_,_)=>await RenderMovie();
        ImportBtn.Click+=async(_,_)=>{
            var dlg=new OpenFileDialog{Multiselect=true,Filter="Medien|*.mp4;*.mov;*.mkv;*.webm;*.avi;*.m4v;*.mp3;*.wav;*.m4a;*.ogg;*.flac;*.aac;*.png;*.jpg;*.jpeg;*.bmp;*.webp"};
            if(dlg.ShowDialog()==true)await Import(dlg.FileNames,false);
        };
        Point start=default;Clip? drag=null;
        Media.PreviewMouseLeftButtonDown+=(_,e)=>{
            start=e.GetPosition(Media);drag=(ItemsControl.ContainerFromElement(Media,e.OriginalSource as DependencyObject) as ListBoxItem)?.DataContext as Clip;
            if(e.ClickCount==2&&drag!=null){Add(drag);drag=null;}
        };
        Media.MouseMove+=(_,e)=>{if(drag!=null&&e.LeftButton==MouseButtonState.Pressed&&(e.GetPosition(Media)-start).Length>6){
            var clip=drag;drag=null;DragDrop.DoDragDrop(Media,clip,DragDropEffects.Copy);
        }};
        PreviewDragOver+=(_,e)=>{e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)||e.Data.GetDataPresent(typeof(Clip))?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
        PreviewDrop+=async(_,e)=>{
            e.Handled=true;
            var pt=e.GetPosition(Line);
            if(e.Data.GetData(typeof(Clip)) is Clip c&&pt.X>=0&&pt.Y>=0&&pt.Y<=Line.ActualHeight&&pt.X<=Line.ActualWidth){
                int tr=Line.TrackAt(pt.Y);
                var copy=c.Copy();
                if(tr<0||project.Tracks[tr].Kind!=(c.Kind=="image"?"video":c.Kind)){Status("Bitte eine passende Spur wählen.");return;}
                active=tr;
                Add(copy,Math.Max(0,(pt.X-Timeline.LeftPad)/Line.Zoom));
            }else if(e.Data.GetData(DataFormats.FileDrop) is string[] files)await Import(files,!new Rect(Media.RenderSize).Contains(e.GetPosition(Media)));
        };
        PreviewKeyDown+=Keys;
        saveTimer.Tick+=(_,_)=>{saveTimer.Stop();if(dirty)try{Write(Recovery);}catch(Exception ex){Status(ex.Message);}};
        Loaded+=async(_,_)=>{
            Sync();Status("Medienwerkzeuge werden geprüft …");
            try{ready=await Startup.Setup(Status);}catch(Exception ex){MessageBox.Show(ex.Message);}
            Status(ready?"Bereit    ·    Leertaste  Wiedergabe      S  Teilen      Entf  Löschen      Mausrad  Zoom":"FFmpeg fehlt. Siehe README.md. Nach der Einrichtung neu starten.");
            if(File.Exists(Recovery)&&!dirty&&MessageBox.Show("Letzten automatisch gesicherten Stand öffnen?","Wiederherstellen",MessageBoxButton.YesNo)==MessageBoxResult.Yes)OpenPath(Recovery);
        };
        Closing+=(_,e)=>{
            if(!installing&&(!IsEnabled||!Confirm())){e.Cancel=true;return;}
            closing=true;saveTimer.Stop();StopPlay();life.Cancel();exportCancel?.Cancel();ClosePlayers();ClearSoundFiles();_=Task.Run(()=>{lock(preview)preview.Dispose();});
        };
        SetupPlayback();SetupUpdates();
    }
    void Status(string text)=>Info.Text=text;
    void ResizeLine(){
        Line.Zoom=Math.Pow(2,Zoom.Value);
        Line.Width=Math.Max(Math.Max(300,Scroll.ViewportWidth),Timeline.LeftPad+Math.Max(5,project.Duration)*Line.Zoom+160);
        Line.InvalidateVisual();
    }
    void Fit(){Zoom.Value=Math.Log2(Math.Max(.04,(Scroll.ViewportWidth-120)/Math.Max(1,project.Duration)));Scroll.ScrollToLeftEnd();}
    void Sync(){
        syncing=true;
        if(active>=project.Tracks.Count)active=-1;
        Line.Rows=project.Tracks;Line.ActiveTrack=active;Line.InvalidateMeasure();Line.Clips=project.Clips;Line.Fps=project.Fps;Resolution.Content="Format · "+project.Output;Rate.SelectedItem=project.Fps;
        Media.ItemsSource=project.Assets;Media.Items.Refresh();
        foreach(var c in project.Clips)if(waves.TryGetValue(c.AudioKey,out var data))c.Peaks=data;
        UndoBtn.IsEnabled=undo.Count>0;RedoBtn.IsEnabled=redo.Count>0;
        Hint.Visibility=project.Clips.Count==0?Visibility.Visible:Visibility.Collapsed;
        Length.Text=Stamp(project.Duration);ResizeLine();Inspect();Request();syncing=false;
        if(dirty)Schedule();
    }
    void Schedule(){saveTimer.Stop();saveTimer.Start();Title="DarkBluE Schnitt  ·  "+(Path.GetFileName(path)??"Unbenannt")+" *";}
    void Checkpoint(){
        StopPlay();undo.Add(project.Copy());if(undo.Count>60)undo.RemoveAt(0);redo.Clear();dirty=true;Schedule();UndoBtn.IsEnabled=true;RedoBtn.IsEnabled=false;
    }
    void Restore(List<Project> from,List<Project> to){
        if(from.Count==0)return;
        StopPlay();ClosePlayers();to.Add(project);project=from[^1];active=-1;from.RemoveAt(from.Count-1);Line.Selected=null;dirty=true;Sync();
    }
    void Replace(Project other,string? name){
        StopPlay();ClosePlayers();saveTimer.Stop();project=other;active=-1;path=name;undo.Clear();redo.Clear();Line.Time=0;Line.Selected=null;dirty=false;
        Title="DarkBluE Schnitt  ·  "+(Path.GetFileName(path)??"Unbenannt");Sync();Fit();
        foreach(var a in project.Assets.Concat(project.Clips).Where(c=>c.Audio).DistinctBy(c=>c.AudioKey))_=Wave(a);
        _=RefreshMetadata(other);
    }
    void Write(string file){
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        string tmp=file+"."+Guid.NewGuid()+".tmp";
        File.WriteAllText(tmp,JsonSerializer.Serialize(project));File.Move(tmp,file,true);
    }
    bool Save(bool ask){
        string? target=path;
        if(ask||target==null){var dlg=new SaveFileDialog{Filter=ProjectType,DefaultExt=".dbcut2"};if(dlg.ShowDialog()!=true)return false;target=dlg.FileName;}
        try{Write(target);try{File.Delete(Recovery);}catch{}path=target;dirty=false;Title="DarkBluE Schnitt  ·  "+Path.GetFileName(path);Status("Projekt gespeichert.");return true;}
        catch(Exception ex){MessageBox.Show(ex.Message);return false;}
    }
    bool Confirm(){
        if(exportCancel!=null&&MessageBox.Show("Export abbrechen und fortfahren?","Export",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return false;
        exportCancel?.Cancel();
        return !dirty||MessageBox.Show("Projektänderungen speichern?","Projekt",MessageBoxButton.YesNoCancel) switch{MessageBoxResult.Yes=>Save(false),MessageBoxResult.No=>true,_=>false};
    }
    void Open(){var dlg=new OpenFileDialog{Filter=ProjectType};if(dlg.ShowDialog()==true&&Confirm())OpenPath(dlg.FileName);}
    void OpenPath(string file){try{Replace(Project.Load(file),file==Recovery?null:file);if(file==Recovery)dirty=true;}catch(Exception ex){MessageBox.Show(ex.Message);}}
    async Task Import(string[] paths,bool append){
        if(!ready){Status("Medienwerkzeuge noch nicht bereit.");return;}
        var currentProject=project;
        foreach(var f in paths.Where(File.Exists)){
            try{
                Status("Öffne "+Path.GetFileName(f));
                var clip=await FF.Probe(f);if(project!=currentProject||closing)return;
                Checkpoint();if(!project.Assets.Any(a=>a.File==f))project.Assets.Add(clip);
                if(append)Add(clip,null,false);else Sync();
                if(clip.Audio)_=Wave(clip);Status("Importiert · "+clip.Name);
            }catch(Exception ex){Status("Import fehlgeschlagen · "+ex.Message);}
        }
    }
    async Task Wave(Clip a){
        a=a.Copy();if(waves.ContainsKey(a.AudioKey))return;
        try{
            await waveSlots.WaitAsync(life.Token);
            try{
                var peaks=await Task.Run(()=>FF.Wave(a.File,life.Token,a.SoundIndex));waves[a.AudioKey]=peaks;
                foreach(var c in project.Clips.Where(c=>c.AudioKey==a.AudioKey))c.Peaks=peaks;
                Line.InvalidateVisual();
            }finally{waveSlots.Release();}
        }catch(Exception e){if(!closing)Status("Wellenform · "+e.Message);}
    }
    void Add(Clip original,double? time=null,bool record=true){
        if(record)Checkpoint();var c=original.Copy();
        if(!project.Clips.Contains(original)){
            c.Track=Target(c.Kind);if(c.Track<0)return;c.Retime(project.Tracks[c.Track].Speed);
        }
        active=c.Track;
        c.Start=time.HasValue?Snap(time.Value):project.Clips.Where(v=>v.Track==c.Track).Select(v=>v.End).DefaultIfEmpty().Max();
        project.Clips.Add(c);Line.Selected=c;Line.Time=c.Start;Sync();Follow();
    }
    void Delete(){if(Chosen is not {} c)return;Checkpoint();project.Clips.Remove(c);Line.Selected=null;ClosePlayers();Sync();}
    void Duplicate(){if(Chosen is {} c)Add(c,c.End);}
    void Split(){
        if(Chosen is not {} c)return;
        double left=Snap(Pos)-c.Start;
        if(left<.5/project.Fps||c.Dur-left<.5/project.Fps){Status("Abspielkopf innerhalb des Clips platzieren.");return;}
        Checkpoint();Line.Selected=project.Divide(c,Pos);Sync();
    }
}
