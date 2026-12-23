using System.Windows.Input;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
namespace DarkBlue;
public partial class Editor {
    int active=-1;
    int Target(string kind){
        if(kind=="image")kind="video";
        return active>=0&&active<project.Tracks.Count&&project.Tracks[active].Kind==kind?active:project.Tracks.FindIndex(t=>t.Kind==kind);
    }
    void ChooseTrack(int i){
        Keyboard.ClearFocus();active=Line.ActiveTrack=i;Line.Selected=null;Outline();Inspect();Line.InvalidateVisual();
    }
    void AddTrack(string kind){
        Checkpoint();
        int i=project.Tracks.FindLastIndex(t=>t.Kind==kind)+1;
        string baseName=kind=="video"?"Video ":"Ton ";
        int n=1;while(project.Tracks.Any(t=>t.Name==baseName+n))n++;
        project.InsertTrack(i,new(){Kind=kind,Name=baseName+n});
        active=i;Line.Selected=null;Sync();
        Scroll.ScrollToVerticalOffset(Math.Max(0,(project.Tracks.Count-1-i)*34-20));
    }
    void EditDone(Clip c,int old,double trim){
        if(c.Track!=old)c.Retime(Math.Clamp(c.Speed/project.Tracks[old].Speed*project.Tracks[c.Track].Speed,.0625,16));
        if(trim!=0)c.Keys=c.Keys.Select(k=>k with{Time=k.Time-trim}).ToList();
        active=Line.ActiveTrack=c.Track;
    }
    void SpeedMenu(double rate,Action<double> change,string? help=null){
        var box=new ComboBox{Margin=new Thickness(0,4,0,9)};
        if(help!=null)SetTip(box,help);
        double[] rates=[.25,.5,.75,1,1.25,1.5,2,3,4];
        foreach(double r in rates.Append(rate).Distinct().Order())box.Items.Add(new ComboBoxItem{Content=$"{r:0.##} ×",Tag=r,IsSelected=r==rate});
        box.SelectionChanged+=(_,_)=>{if(box.SelectedItem is ComboBoxItem item){Checkpoint();change((double)item.Tag);Sync();}};
        Inspector.Children.Add(box);
    }
    void ShowTrack(int i){
        var tr=project.Tracks[i];var ui=Inspector.Children;
        void Label(string s)=>ui.Add(new TextBlock{Text=s,Margin=new Thickness(2,7,0,5),TextWrapping=TextWrapping.Wrap});
        void Check(string title,bool initial,string help,Action<bool> apply){
            var cb=new CheckBox{Content=title,IsChecked=initial};
            SetTip(cb,help);
            cb.Click+=(_,_)=>{Checkpoint();apply(cb.IsChecked==true);Sync();};ui.Add(cb);
        }
        Label("Spurname");
        var name=new TextBox{Text=tr.Name,MaxLength=60};
        SetTip(name,"Ändert den Namen im Spurkopf. Die Änderung wird beim Verlassen des Felds übernommen.");
        name.LostKeyboardFocus+=(_,_)=>{if(name.Text.Trim()!=""&&name.Text!=tr.Name){Checkpoint();tr.Name=name.Text.Trim();Line.InvalidateVisual();}};
        ui.Add(name);
        if(tr.Kind!="audio")Check("Bild ausblenden",tr.Hidden,"Blendet das Bild der Spur in der Vorschau und im Export aus.",v=>tr.Hidden=v);
        if(tr.Kind!="text"){
            Check("Stummschalten",tr.Muted,"Schaltet den gesamten Ton dieser Spur in der Vorschau und im Export stumm.",v=>tr.Muted=v);
            var volume=new TextBlock{Text=$"Spurlautstärke   {tr.Volume:P0}"};ui.Add(volume);
            var gain=new Slider{Minimum=0,Maximum=1,Value=tr.Volume,Margin=new Thickness(0,9,0,10)};
            SetTip(gain,"Regelt die Lautstärke aller Clips auf dieser Spur zusätzlich zu ihrer jeweiligen Clip-Lautstärke.");
            bool editing=false;
            gain.ValueChanged+=(_,_)=>{if(!editing){Checkpoint();editing=true;}tr.Volume=gain.Value;volume.Text=$"Spurlautstärke   {tr.Volume:P0}";Schedule();};
            gain.LostMouseCapture+=(_,_)=>editing=false;
            ui.Add(gain);
        }
        Label("Spurtempo ab Projektbeginn");
        SpeedMenu(tr.Speed,v=>project.SpeedTrack(i,v),"Ändert das Tempo aller Clips und die Länge der Lücken auf dieser Spur, gerechnet ab Projektbeginn.");
        Label("Tempo skaliert alle Clips und Lücken dieser Spur. Andere Spuren bleiben unverändert.");
        if(project.Tracks.Count(t=>t.Kind==tr.Kind)>1){
            var remove=new Button{Content="Spur entfernen",Margin=new Thickness(0,12,0,0)};
            SetTip(remove,"Entfernt die Spur und ihre Clips nach einer Rückfrage.","Spur entfernen");
            remove.Click+=(_,_)=>RemoveTrack(i);ui.Add(remove);
        }
    }
    void SetPoint(Clip c,double x,double y,double? zoom=null){
        double t=Math.Clamp(Snap(Pos)-c.Start,0,c.Dur);
        if(c.Keys.Count>=64&&!c.Keys.Any(k=>Math.Abs(k.Time-t)<.00001)){Status("Maximal 64 Positionspunkte pro Clip.");return;}
        c.PutKey(t,x,y,zoom??c.ScaleAt(t));Line.InvalidateVisual();
        Status(c.Keys.Count==1?"Erster Punkt gespeichert. Abspielkopf weiterbewegen und Größe oder Position ändern.":$"Punkt bei {t:0.00} s · {c.Keys.Count} Punkte im Clip");
    }
    void AnimationControls(Clip c){
        void Btn(string caption,Action action){
            var button=new Button{Content=caption,ToolTip=caption.StartsWith("◆")?"Speichert Position und Größe am Abspielkopf. An einer anderen Zeit ändern, um Bewegung zu erzeugen.":"Löscht den in der Liste gewählten Keyframe."};button.Click+=(_,_)=>action();Inspector.Children.Add(button);
        }
        Btn("◆ Position und Größe speichern",()=>{
            if(Pos<c.Start-.001||Pos>c.End+.001){Status("Abspielkopf auf den Clip setzen.");return;}
            Checkpoint();var pt=c.At(Pos-c.Start);SetPoint(c,pt.x,pt.y);Sync();
        });
        if(c.Keys.Count==0)return;
        var list=new ComboBox{ToolTip="Zu einem gespeicherten Zeitpunkt springen. Zeiten ab Clipanfang.",ItemsSource=c.Keys.Select(k=>$"{k.Time:0.00} s    X {k.X:P0}   Y {k.Y:P0}  ·  {k.Zoom??c.Scale:P0}").ToArray(),SelectedIndex=c.Keys.FindIndex(k=>Math.Abs(k.Time+c.Start-Pos)<.5/project.Fps)};
        list.SelectionChanged+=(_,_)=>{if(list.SelectedIndex>=0){Seek(c.Start+c.Keys[list.SelectedIndex].Time);Follow();}};
        Inspector.Children.Add(list);
        Btn("Ausgewählten Punkt entfernen",()=>{if(list.SelectedIndex<0)return;Checkpoint();c.Keys.RemoveAt(list.SelectedIndex);if(c.Keys.Count==0)c.Motion=false;Sync();});
    }
    async Task Demo(){
        if(!ready){Status("Bitte zuerst FFmpeg einrichten.");return;}
        if(!Confirm())return;
        try{
            var p=await DemoProject.Create(Path.Combine(AppContext.BaseDirectory,"Demo"));
            var second=p.Clips[1];
            Replace(p,null);Line.Selected=second;active=3;Line.Time=3;dirty=true;Sync();Status("Demo · Rechtsklick auf Licht.mp4 → Ton trennen. Videoclip anklicken und "+HintKey("Effekte")+" für Effekte drücken.");
        }catch(Exception e){MessageBox.Show(e.Message,"Demo konnte nicht geladen werden");}
    }
}
