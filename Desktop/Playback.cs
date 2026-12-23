using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Globalization;
using Microsoft.Win32;

namespace DarkBlue;
public partial class Editor {
    readonly Preview preview=new();
    readonly Dictionary<Clip,MediaPlayer> players=[];
    readonly Stopwatch watch=new();
    FrameBuffer? stream;
    long shown=-1;
    readonly DispatcherTimer debounce=new(){Interval=TimeSpan.FromMilliseconds(32)};
    double origin;
    bool drawing,queued;
    WriteableBitmap? bitmap;
    CancellationTokenSource? exportCancel;
    double Snap(double t)=>Math.Round(Math.Max(0,t)*project.Fps)/project.Fps;
    string Stamp(double time){
        long n=(long)Math.Round(time*project.Fps);int f=project.Fps;
        return $"{n/f/3600:00}:{n/f/60%60:00}:{n/f%60:00}:{n%f:00}";
    }
    void SetupPlayback(){
        debounce.Tick+=(_,_)=>{debounce.Stop();Request();};
        SetupHandles();
    }
    void Follow(){
        double x=Timeline.LeftPad+Pos*Line.Zoom;
        if(x-Scroll.HorizontalOffset>Scroll.ViewportWidth-15||x<Scroll.HorizontalOffset)
            Scroll.ScrollToHorizontalOffset(Math.Max(0,x-110));
    }
    (int w,int h) Dimensions(){
        int[] size=project.Size.Split('x').Select(int.Parse).ToArray();
        int h=new[]{360,540,720}[Math.Max(0,PreviewSize.SelectedIndex)];
        int w=(int)Math.Round((double)h*size[0]/size[1]/2)*2;
        if(size[1]>size[0]){w=h;h=(int)Math.Round((double)w*size[1]/size[0]/2)*2;}
        double ratio=Math.Min(1,1440d/Math.Max(w,h));
        return(2*(int)Math.Round(w*ratio/2),2*(int)Math.Round(h*ratio/2));
    }
    List<Clip> playingAudio=[];
    async void Toggle(){
        if(stream!=null){StopPlay();if(Chosen?.Motion==true)Inspect();Request();return;}
        if(project.Duration<=0||!ready)return;
        if(Pos>=project.Duration)Line.Time=0;
        debounce.Stop();queued=false;origin=Pos;shown=-1;
        var (w,h)=Dimensions();
        Handles.Children.Clear();PlayBtn.Content="Ⅱ";Status("Vorschau wird vorbereitet …");
        var next=stream=new FrameBuffer(preview,project.Copy(),origin,w,h);
        try{
            playingAudio=project.Clips.Where(c=>c.Audio).Concat(project.ExtraAudio()).ToList();
            await Task.WhenAll(next.Ready,PrepareSounds(project,next));
            if(stream!=next||closing)return;
            Present(origin);watch.Restart();Audio();Status("Wiedergabe · "+HintKey("Wiedergabe")+" zum Pausieren");
            CompositionTarget.Rendering+=Tick;
        }catch(Exception ex){if(stream==next){StopPlay();Status("Vorschau · "+ex.Message);}}
    }
    void Tick(object? sender,EventArgs args){
        if(stream==null)return;
        if(stream.Error!=null){var message=stream.Error.Message;StopPlay();Status("Vorschau · "+message);return;}
        double now=origin+watch.Elapsed.TotalSeconds;
        if(now>=project.Duration){StopPlay();Line.Time=project.Duration;Clock.Text=Stamp(Pos);Line.InvalidateVisual();return;}
        long frame=(long)((now-origin)*project.Fps);
        if(frame==shown)return;
        shown=frame;Line.Time=now;Present(now);Audio();Follow();
    }
    void Present(double now){
        if(stream is not {} frames)return;
        var p=frames.Take(now);
        if(p!=null){
            try{
                var titles=project.Clips.Where(c=>c.Kind=="text"&&c.Start<=p.Time&&p.Time<c.End&&!project.Tracks[c.Track].Hidden);
                Blit(p.Data,p.Time,frames.Width,frames.Height,titles);
            }finally{frames.Release(p);}
        }
        Clock.Text=Stamp(now);Line.InvalidateVisual();
    }
    void StopPlay(){
        CompositionTarget.Rendering-=Tick;
        stream?.Dispose();stream=null;
        watch.Reset();PlayBtn.Content="▶";ClosePlayers();
    }
    void ClosePlayers(){foreach(var p in players.Values)p.Close();players.Clear();}
    void Audio(){
        if(!watch.IsRunning)return;
        foreach(var old in players.Keys.Where(c=>Pos<c.Start||Pos>=c.End).ToArray()){
            var player=players[old];players.Remove(old);
            var next=playingAudio.FirstOrDefault(c=>c.Audio&&c.Track==old.Track&&c.AudioKey==old.AudioKey&&
                c.Start<=Pos&&Pos<c.End&&Math.Abs(c.Start-old.End)<.00001&&Math.Abs(c.SrcIn-old.SrcIn-old.Dur*old.Speed)<.00001&&
                c.Speed==old.Speed&&project.Level(c)>0&&!players.ContainsKey(c));
            if(next!=null&&player.NaturalDuration.HasTimeSpan)players[next]=player;
            else player.Close();
        }
        foreach(var c in playingAudio.Where(c=>c.Audio&&project.Level(c)>0&&c.Start<=Pos&&Pos<c.End)){
            if(!players.TryGetValue(c,out var p)){
                p=new MediaPlayer();players[c]=p;
                p.MediaOpened+=(_,_)=>{if(players.GetValueOrDefault(c)!=p)return;p.SpeedRatio=c.Speed;p.Position=TimeSpan.FromSeconds(Math.Max(0,(Pos-c.Start)*c.Speed+c.SrcIn));p.Play();};
                p.MediaFailed+=(_,_)=>Status("Windows kann diese Tonspur nicht vorhören. Export verwendet FFmpeg.");
                p.Open(new Uri(soundFiles.GetValueOrDefault(c.AudioKey,c.File)));p.IsMuted=false;
            }
            p.Volume=Math.Clamp(project.Level(c)*c.Fade(Pos),0,1);
        }
    }
    void Seek(double t){
        StopPlay();Line.Time=Math.Min(1382400,Snap(t));if(Chosen?.Motion==true)Inspect();Clock.Text=Stamp(Pos);Line.InvalidateVisual();
        if(!debounce.IsEnabled)debounce.Start();
    }
    void Request(){
        if(closing||stream!=null)return;
        Clock.Text=Stamp(Pos);Line.InvalidateVisual();
        Outline();
        if(drawing){queued=true;return;}
        Paint();
    }
    async void Paint(){
        drawing=true;queued=false;
        try{
            double t=Pos;
            var (w,h)=Dimensions();
            int fps=project.Fps;
            var layers=project.Clips.Where(c=>c.Start<=t&&t<c.End&&c.Kind!="audio"&&!project.Tracks[c.Track].Hidden).OrderBy(c=>c.Track).Select(c=>c.Copy()).ToList();
            var video=layers.Where(c=>c.Kind!="text").ToList();
            var pixels=await Task.Run(()=>{lock(preview){
                life.Token.ThrowIfCancellationRequested();
                return preview.Frame(video,t,w,h,fps,life.Token).ToArray();
            }});
            if(closing||stream!=null||queued)return;
            Blit(pixels,t,w,h,layers.Where(c=>c.Kind=="text"));
        }catch(Exception e){if(!closing)Status("Vorschau · "+e.Message);}
        finally{
            drawing=false;
            if(!closing&&queued)_=Dispatcher.InvokeAsync(()=>{if(!drawing&&queued)Request();},DispatcherPriority.Background);
        }
    }
    void Blit(byte[] pixels,double t,int w,int h,IEnumerable<Clip> titles){
            if(bitmap==null||bitmap.PixelWidth!=w||bitmap.PixelHeight!=h){
                Screen.Width=Picture.Width=Titles.Width=w;Screen.Height=Picture.Height=Titles.Height=h;
                Picture.Source=bitmap=new WriteableBitmap(w,h,96,96,PixelFormats.Bgr32,null);
            }
            bitmap.WritePixels(new Int32Rect(0,0,w,h),pixels,w*4,0);
            Outline();
            Titles.Children.Clear();
            foreach(var c in titles){
                double zoom=c.ScaleAt(t-c.Start);var pos=c.VisualAt(t-c.Start);
                var visual=TitleVisual(c,w,h);
                var tile=new Image{Source=visual,Width=w*zoom,Height=h*zoom,Opacity=c.Opacity*c.Fade(t)};
                Canvas.SetLeft(tile,w*(.5-zoom/2+pos.x));
                Canvas.SetTop(tile,h*(.5-zoom/2+pos.y));Titles.Children.Add(tile);
            }
    }
    readonly Dictionary<(string,int,string,int,int),BitmapSource> textCache=[];
    BitmapSource TitleVisual(Clip c,int w,int h){
        var key=(c.Name,c.Font,c.Color,w,h);
        if(textCache.TryGetValue(key,out var old))return old;
        var target=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();
        using(var g=visual.RenderOpen()){
            var color=(Color)ColorConverter.ConvertFromString(c.Color);
            var text=new FormattedText(c.Name,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),c.Font*h/1080d,Brushes.Black,1){MaxTextWidth=.98*w,TextAlignment=TextAlignment.Center};
            g.DrawText(text,new Point(.01*w,(h-text.Height)/2+h*.003));
            text.SetForegroundBrush(new SolidColorBrush(color));g.DrawText(text,new Point(.01*w,(h-text.Height)/2));
        }
        target.Render(visual);target.Freeze();
        if(textCache.Count>3)textCache.Clear();
        return textCache[key]=target;
    }
    async Task RenderMovie(){
        if(exportCancel!=null){exportCancel.Cancel();return;}
        if(!ready||project.Clips.Count==0){Status("Medienwerkzeuge und mindestens ein Clip werden benötigt.");return;}
        StopPlay();
        var dlg=new SaveFileDialog{Filter="MPEG-4|*.mp4",FileName="Film.mp4"};
        if(dlg.ShowDialog()!=true)return;
        if(project.Clips.Concat(project.Assets).Any(c=>string.Equals(c.File,dlg.FileName,StringComparison.OrdinalIgnoreCase))){Status("Bitte eine neue Zieldatei wählen.");return;}
        var p=project.Copy();string encoder=new[]{"libx264","h264_nvenc","h264_amf","h264_qsv"}[Encoder.SelectedIndex];
        int quality=new[]{15,18,23}[Quality.SelectedIndex];
        using var cancel=new CancellationTokenSource();exportCancel=cancel;
        RenderBtn.Content="Abbrechen";Progress.Value=0;Status("Export läuft …");
        var tmp=Directory.CreateTempSubdirectory("darkblue-");
        try{
            var dims=p.Size.Split('x').Select(int.Parse).ToArray();
            foreach(var c in p.Clips.Where(c=>c.Kind=="text")){
                c.File=Path.Combine(tmp.FullName,Guid.NewGuid()+".png");
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(TitleVisual(c,dims[0],dims[1])));
                using var f=File.Create(c.File);png.Save(f);
            }
            await Export.Render(p,dlg.FileName,encoder,quality,n=>{Progress.Value=n;Status($"Export · {n:0} %");},cancel.Token);
            Status("Fertig · "+dlg.FileName);
        }catch(OperationCanceledException){Status("Export abgebrochen.");}
        catch(Exception ex){if(!closing)MessageBox.Show(ex.Message+(encoder=="libx264"?"":"\nHardware-Encoder oder Treiber prüfen oder CPU wählen."),"Export fehlgeschlagen");}
        finally{exportCancel=null;RenderBtn.Content="Exportieren  ↗";try{tmp.Delete(true);}catch{}}
    }
}
