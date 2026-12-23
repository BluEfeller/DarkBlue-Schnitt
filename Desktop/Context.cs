using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
namespace DarkBlue;
public partial class Editor {
    Clip? copied;
    ComboBox? effectsBox;
    void ClipboardClip(bool cut){
        if(Chosen is not {} c)return;
        copied=c.Copy();
        if(cut)Delete();
        Status((cut?"Ausgeschnitten":"Kopiert")+" · "+c.Name+" · Ziel mit Rechtsklick wählen oder "+HintKey("Einfügen")+" am Abspielkopf");
    }
    void PasteClip(int row,double time){
        if(copied is not {} clip){Status("Die interne Zwischenablage ist leer.");return;}
        if(!project.Fits(row,clip)){Status("Bitte eine passende Spur wählen.");return;}
        Checkpoint();Line.Time=Snap(time);active=row;Line.Selected=project.Paste(clip,row,Pos);
        Sync();Follow();Status("Eingefügt · "+clip.Name);
    }
    void RemoveTrack(int row){
        if(!project.Removable(row)){Status("Die letzte Spur dieser Art bleibt erhalten.");return;}
        int n=project.Clips.Count(c=>c.Track==row);
        if(MessageBox.Show(this,$"Spur „{project.Tracks[row].Name}“ samt {n} Clip(s) aus dem Projekt entfernen?","Spur entfernen",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        Checkpoint();project.RemoveLane(row);active=-1;Line.Selected=null;Sync();
    }
    void ShowEffects(){
        if(Chosen is not {Kind:"video" or "image"} c){Status("Zuerst einen Videoclip oder ein Bild anklicken.");return;}
        StopPlay();if(Pos<c.Start||Pos>=c.End)Seek(c.Start);
        if(effectsBox is {} box){
            box.BringIntoView();box.Focus();box.IsDropDownOpen=true;
        }
    }
    void ExtraKey(string key){
        switch(key){
            case "Kopieren":ClipboardClip(false);break;
            case "Ausschneiden":ClipboardClip(true);break;
            case "Einfügen":PasteClip(copied!=null&&active<0?Target(Project.Lane(copied)):active,Pos);break;
            case "Spur entfernen":RemoveTrack(active);break;
            case "Effekte":ShowEffects();break;
        }
    }
    void TimelineMenu(object sender,MouseButtonEventArgs e){
        var pt=e.GetPosition(Line);int row=Line.TrackAt(pt.Y);if(row<0)return;
        e.Handled=true;StopPlay();Keyboard.ClearFocus();
        var c=Line.Hit(pt);bool header=pt.X<Line.ViewLeft+Timeline.LeftPad;
        double time=header?Pos:Snap((pt.X-Timeline.LeftPad)/Line.Zoom);
        if(c==null)ChooseTrack(row);else Line.Pick?.Invoke(c);
        var menu=new ContextMenu{PlacementTarget=Line,Placement=PlacementMode.MousePoint,MinWidth=248};
        MenuItem Command(string title,string action,Action run,bool enabled=true){
            var item=new MenuItem{Header=title,InputGestureText=HintKey(action),IsEnabled=enabled};
            item.Click+=(_,_)=>run();menu.Items.Add(item);return item;
        }
        if(c!=null){
            Command("Hier teilen  ·  "+Stamp(time),"Teilen",()=>{Line.Time=time;Split();},time-c.Start>=.5/project.Fps&&c.End-time>=.5/project.Fps);
            Command("Animationen …","Animationen",PickAnimation);
            if(c.Kind=="video")Command(c.Audio?$"Ton trennen … ({(c.Streams.Length==0?"?":c.Attached.Length.ToString())})":"Kein eingebetteter Ton","Ton trennen",Detach,c.Audio);
            if(c.Kind is "video" or "image"){
                var fx=Command("Effekte","Effekte",()=>{});
                foreach(var name in DarkBlue.Clip.Filters.Keys){
                    var option=new MenuItem{Header=name,IsChecked=c.Effect==name};
                    option.Click+=(_,ev)=>{ev.Handled=true;Checkpoint();c.Effect=name;Line.Time=Math.Clamp(time,c.Start,Math.Max(c.Start,c.End-1d/project.Fps));Sync();Status("Effekt · "+name);};
                    fx.Items.Add(option);
                }
            }
            menu.Items.Add(new Separator());
            Command("Ausschneiden","Ausschneiden",()=>ClipboardClip(true));
            Command("Kopieren","Kopieren",()=>ClipboardClip(false));
            Command("Duplizieren","Duplizieren",Duplicate);
        }
        Command(header?"Am Abspielkopf einfügen":"Hier einfügen  ·  "+Stamp(time),"Einfügen",()=>PasteClip(row,time),copied!=null&&project.Fits(row,copied));
        if(c!=null)Command("Clip löschen","Löschen",Delete);
        menu.Items.Add(new Separator());
        Command("Videospur hinzufügen","Videospur",()=>AddTrack("video"));
        Command("Tonspur hinzufügen","Tonspur",()=>AddTrack("audio"));
        Command("Spur entfernen …","Spur entfernen",()=>RemoveTrack(row),project.Removable(row));
        menu.IsOpen=true;
    }
}
