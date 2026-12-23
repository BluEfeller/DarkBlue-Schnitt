using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Globalization;
namespace DarkBlue;
public partial class Editor {
    void Inspect(){
        Inspector.Children.Clear();effectsBox=null;EffectBtn.IsEnabled=Chosen is {Kind:"video" or "image"};
        foreach(var b in new[]{CopyBtn,DeleteBtn,CutBtn})b.IsEnabled=Chosen!=null;
        SoundBtn.IsEnabled=Chosen is {Audio:true,Kind:"video"};
        void Put(UIElement el)=>Inspector.Children.Add(el);
        void Header(string title)=>Put(new TextBlock{Text=title,FontWeight=FontWeights.SemiBold,Foreground=Brushes.Turquoise,Margin=new Thickness(2,9,0,6)});
        if(Chosen is not {} c){
            if(active>=0&&active<project.Tracks.Count){ShowTrack(active);return;}
            Put(new TextBlock{Text="Clip auswählen und direkt im Vorschaubild verschieben. An den Clipkanten kürzen oder verlängern.",TextWrapping=TextWrapping.Wrap});return;
        }
        void ToggleField(string title,bool initial,Action<bool> apply){
            var box=new CheckBox{Content=title,IsChecked=initial,ToolTip=title switch{
                "Grün entfernen"=>"Entfernt grünen Hintergrund. Die Toleranz bestimmt, welche Grüntöne durchsichtig werden.",
                "Position und Größe animieren"=>"Speichert den ersten Punkt hier. Gehe im Clip weiter und verschiebe oder skaliere das Bild. Ausschalten fixiert den aktuellen Zustand.",
                _=>"Startet und endet langsam zwischen zwei gespeicherten Punkten."}};
            box.Click+=(_,_)=>{Checkpoint();apply(box.IsChecked==true);Sync();};Put(box);
        }
        void Number(string title,double initial,double min,double max,Action<double> apply,bool range=true){
            max=Math.Max(min,max);
            var row=new DockPanel{Margin=new Thickness(0,2,0,2)};
            var val=new TextBox{Width=72,Padding=new Thickness(4),Text=initial.ToString("0.###")};
            DockPanel.SetDock(val,Dock.Right);row.Children.Add(val);row.Children.Add(new TextBlock{Text=title});Put(row);
            var s=new Slider{Minimum=min,Maximum=max,Value=Math.Clamp(initial,min,max),Margin=new Thickness(0,0,0,3)};
            row.ToolTip=s.ToolTip=title switch{
                "Position"=>"Start des Clips auf der Zeitleiste in Sekunden.",
                "Quellstart"=>"Sekunden am Anfang der Originaldatei überspringen.",
                "Dauer"=>"Länge dieses Clips auf der Zeitleiste in Sekunden.",
                "Toleranz"=>"Höhere Werte entfernen auch weniger reine Grüntöne.",
                "Einblenden" or "Ausblenden"=>"Dauer in Sekunden für Bild und Ton. Bei gleichzeitiger Animation gilt die längere Blende.",
                "X %" or "Y %"=>"Abstand von der Bildmitte in Prozent. Positive Werte gehen nach rechts oder unten.",
                "Größe %"=>"100 % passt den Clip in das Bild ein. Bei aktiver Animation entsteht ein Punkt am Abspielkopf.",
                "Deckkraft %"=>"Bei 0 % sind nur die darunterliegenden Ebenen sichtbar.",
                "Lautstärke %"=>"Die Lautstärken von Spur und Clip werden miteinander multipliziert.",
                _=>title+" mit dem Regler ändern oder einen Wert eingeben und Enter drücken."};
            bool editing=false;
            if(range)Put(s);
            void Change(double n){apply(n);val.Text=n.ToString("0.###");Line.InvalidateVisual();Request();Schedule();}
            s.ValueChanged+=(_,_)=>{if(!editing){Checkpoint();editing=true;}Change(s.Value);if(!s.IsMouseCaptureWithin&&!s.IsMouseOver)editing=false;};
            s.PreviewMouseLeftButtonUp+=(_,_)=>{
                editing=false;
                if(c.Motion&&title is "Größe %" or "X %" or "Y %")Dispatcher.InvokeAsync(()=>{if(Chosen==c)Inspect();});
            };
            s.LostMouseCapture+=(_,_)=>editing=false;
            val.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Keyboard.ClearFocus();e.Handled=true;}};
            string entered=val.Text;
            val.GotKeyboardFocus+=(_,_)=>entered=val.Text;
            val.LostKeyboardFocus+=(_,_)=>{
                if(entered==val.Text||Chosen!=c||!val.IsLoaded)return;
                if(double.TryParse(val.Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out double n)&&double.IsFinite(n)){
                    Checkpoint();Change(Math.Clamp(n,min,max));Sync();
                }else val.Text=entered;
            };
        }
        if(c.Kind=="text"){
            var box=new TextBox{Text=c.Name,AcceptsReturn=true,MinHeight=58,TextWrapping=TextWrapping.Wrap};
            bool started=false;
            box.TextChanged+=(_,_)=>{if(!started){Checkpoint();started=true;}c.Name=box.Text;Line.InvalidateVisual();Request();Schedule();};
            box.LostKeyboardFocus+=(_,_)=>started=false;Put(box);
            Number("Schriftgröße",c.Font,12,360,x=>c.Font=(int)x);
            var colors=new ComboBox{ItemsSource=new[]{"#FFFFFF","#56DFBD","#70A9FF","#FFBA52","#FD7979","#000000"},SelectedItem=c.Color};
            colors.SelectionChanged+=(_,_)=>{Checkpoint();c.Color=(string)colors.SelectedItem;Request();};Put(colors);
        }else Header(c.Name);
        var animations=new Button{Content="Animationen …",ToolTip="Vorlagen für Anfang und Ende. Mit der Maus über eine Karte fahren, um sie zu testen."};
        animations.Click+=(_,_)=>PickAnimation();Put(animations);
        if(c.Kind is "video" or "image"){
            Header("Effekt");
            var effects=effectsBox=new ComboBox{ItemsSource=DarkBlue.Clip.Filters.Keys.ToArray(),SelectedItem=c.Effect};
            effects.SelectionChanged+=(_,_)=>{if(effects.SelectedItem is string filter){Checkpoint();c.Effect=filter;Request();}};
            Put(effects);Header("Effekt-Plugins · JSON");PluginControls(c);
        }
        Header("Cliptempo relativ zur Spur");
        SpeedMenu(c.Speed/project.Tracks[c.Track].Speed,v=>c.Retime(Math.Clamp(v*project.Tracks[c.Track].Speed,.0625,16)),"Ändert die Geschwindigkeit dieses Clips zusätzlich zum Spurtempo. Der Clip wird entsprechend kürzer oder länger.");
        Header("Zeit in Sekunden");
        Number("Position",c.Start,0,1382400-c.Dur,x=>c.Start=x,false);
        Number("Dauer",c.Dur,Math.Min(1d/project.Fps,c.Dur),c.SourceDur>0?(c.SourceDur-c.SrcIn)/c.Speed:1382400-c.Start,x=>c.Dur=x,false);
        if(c.SourceDur>0)Number("Quellstart",c.SrcIn,0,c.SourceDur-c.Dur*c.Speed,x=>c.SrcIn=x,false);
        Number("Einblenden",c.FadeIn,0,c.Dur,x=>c.FadeIn=x,false);
        Number("Ausblenden",c.FadeOut,0,c.Dur,x=>c.FadeOut=x,false);
        if(c.Kind=="video"&&c.Audio){
            var available=c.Attached;
            if(available.Length>1){
                Header("Ton am Video");
                var choice=new ComboBox{ToolTip="Eine eingebettete Spur hören oder alle verbliebenen mischen. Die Wellenform zeigt eine Spur.",
                    ItemsSource=available.Select(s=>s.Label).Append("Alle verbliebenen mischen").ToArray(),
                    SelectedIndex=c.MixRemaining?available.Length:Array.FindIndex(available,s=>s.Index==c.SoundIndex)};
                choice.SelectionChanged+=(_,_)=>{
                    if(choice.SelectedIndex<0)return;
                    Checkpoint();c.MixRemaining=choice.SelectedIndex==available.Length;
                    if(!c.MixRemaining)c.SoundIndex=available[choice.SelectedIndex].Index;
                    c.Peaks=null;Sync();_=Wave(c);
                };Put(choice);
            }else if(available.Length==1)Put(new TextBlock{Text=available[0].Label,TextWrapping=TextWrapping.Wrap});
            var detach=new Button{ToolTip="Nur markierte Tonspuren vom Bild lösen. Alle anderen bleiben am Video.",Content=c.Streams.Length==0?"Tonspuren analysieren …":$"Ton trennen … ({available.Length} verfügbar)"};
            detach.Click+=(_,_)=>Detach();Put(detach);
        }
        if(c.Audio)Number("Lautstärke %",c.Volume*100,0,100,x=>c.Volume=x/100);
        if(c.Kind=="audio")return;
        Header("Transformation");
        TextBlock? motionHint=null;
        double T()=>Math.Clamp(Pos-c.Start,0,c.Dur);
        void Transform(double? x=null,double? y=null,double? zoom=null){
            if(c.Motion){
                var pos=c.At(T());SetPoint(c,x??pos.x,y??pos.y,zoom??c.ScaleAt(T()));
                if(motionHint!=null&&c.Keys.Count>1)motionHint.Text=$"{c.Keys.Count} Punkte · Änderung bei {T():0.00} s";
            }else{c.X=x??c.X;c.Y=y??c.Y;c.Scale=zoom??c.Scale;}
        }
        ToggleField("Position und Größe animieren",c.Motion,v=>{
            if(v){
                if(Pos<c.Start||Pos>=c.End)Line.Time=c.Start;
                SetPoint(c,c.X,c.Y,c.Scale);
            }else c.FreezeAt(T());
        });
        if(c.Motion)Put(motionHint=new TextBlock{Text=c.Keys.Count==1?"Gleiche Zeit überschreibt den Punkt. Im Clip weitergehen und dann Größe oder Position ändern.":$"{c.Keys.Count} Punkte · Änderungen am Abspielkopf werden gespeichert.",Foreground=Brushes.Turquoise,TextWrapping=TextWrapping.Wrap});
        Number("Größe %",100*c.ScaleAt(T()),5,400,x=>Transform(zoom:x/100));
        Number("X %",c.At(T()).x*100,-200,200,x=>Transform(x:x/100));
        Number("Y %",c.At(T()).y*100,-200,200,x=>Transform(y:x/100));
        Number("Deckkraft %",100*c.Opacity,0,100,x=>c.Opacity=x/100);
        AnimationControls(c);
        if(c.Motion)ToggleField("Sanft beschleunigen und bremsen",c.Smooth,v=>c.Smooth=v);
        if(c.Kind!="text"){
            Header("Farbe");
            Number("Helligkeit",c.Bright,-1,1,x=>c.Bright=x);
            Number("Kontrast",c.Contrast,0,3,x=>c.Contrast=x);
            Number("Sättigung",c.Sat,0,3,x=>c.Sat=x);
            ToggleField("Grün entfernen",c.Keying,v=>c.Keying=v);
            if(c.Keying)Number("Toleranz",c.Threshold,.01,1,x=>c.Threshold=x);
        }
        var reset=new Button{Content="Bild zurücksetzen",ToolTip="Löscht Bildbewegung, Vorlagen und Effekte. Stellt Position, Größe, Farbe und Deckkraft zurück."};
        reset.Click+=(_,_)=>{Checkpoint();c.X=c.Y=c.XEnd=c.YEnd=c.Bright=0;c.Sat=c.Contrast=c.Scale=c.Opacity=1;c.Intro=c.Outro="none";c.Motion=c.Keying=false;c.Keys.Clear();c.Effect="Original";Sync();};Put(reset);
    }
}
