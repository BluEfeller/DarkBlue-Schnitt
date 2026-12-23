using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace DarkBlue;
public partial class Editor {
    static readonly string ShortcutFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DarkBlueSchnitt","shortcuts.json");
    Dictionary<string,string>? shortcuts;
    static Dictionary<string,string> Defaults()=>new(){["Öffnen"]="Ctrl+O",["Speichern"]="Ctrl+S",["Importieren"]="Ctrl+I",["Rückgängig"]="Ctrl+Z",["Wiederholen"]="Ctrl+Y",["Duplizieren"]="Ctrl+D",["Wiedergabe"]="Space",["Zurück"]="Left",["Vorwärts"]="Right",["Anfang"]="Home",["Teilen"]="S",["Löschen"]="Delete",["Videospur"]="Ctrl+Shift+V",["Tonspur"]="Ctrl+Shift+A",["Titel"]="T",["Einpassen"]="F",["Demo"]="Ctrl+F1",["Tasten"]="F2",["Ton trennen"]="Ctrl+T",["Neu"]="Ctrl+N",["Speichern als"]="Ctrl+Shift+S",
        ["Ausschneiden"]="Ctrl+X",["Kopieren"]="Ctrl+C",["Einfügen"]="Ctrl+V",
        ["Spur entfernen"]="Ctrl+Shift+Delete",["Effekte"]="E"};
    Dictionary<string,string> Shortcuts(){
        if(shortcuts!=null)return shortcuts;
        shortcuts=Defaults();
        try {
            var saved=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(ShortcutFile));
            if(saved!=null){
                var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach(var action in shortcuts.Keys.ToArray()){
                    if(saved.TryGetValue(action,out var value)&&!string.IsNullOrWhiteSpace(value)&&used.Add(value))
                        shortcuts[action]=value;
                }
                foreach(var action in shortcuts.Keys.ToArray()){
                    if(saved.TryGetValue(action,out var value)&&shortcuts[action]==value)continue;
                    if(!used.Add(shortcuts[action]))shortcuts[action]="";
                }
            }
        }catch{}
        return shortcuts;
    }
    static string Gesture(KeyEventArgs e){var key=e.Key==Key.System?e.SystemKey:e.Key;if(key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.None)return "";var m=Keyboard.Modifiers;return (m.HasFlag(ModifierKeys.Control)?"Ctrl+":"")+(m.HasFlag(ModifierKeys.Alt)?"Alt+":"")+(m.HasFlag(ModifierKeys.Shift)?"Shift+":"")+(m.HasFlag(ModifierKeys.Windows)?"Win+":"")+key;}
    string HintKey(string action) => Shortcuts().TryGetValue(action,out var binding) ? DisplayKey(binding) : "";
    static string DisplayKey(string binding) => string.Join("+",binding.Split('+').Select(part=>part.ToUpperInvariant() switch {
        "CTRL"=>"Strg", "SHIFT"=>"Umschalt", "ALT"=>"Alt", "WIN"=>"Win",
        "DELETE"=>"Entf", "INSERT"=>"Einfg", "SPACE"=>"Leertaste", "ESCAPE"=>"Esc",
        "RETURN" or "ENTER"=>"Eingabe", "BACK"=>"Rücktaste", "HOME"=>"Pos1", "END"=>"Ende",
        "PRIOR" or "PAGEUP"=>"Bild↑", "NEXT" or "PAGEDOWN"=>"Bild↓",
        "LEFT"=>"←", "RIGHT"=>"→", "UP"=>"↑", "DOWN"=>"↓",
        _ when part.Length==2&&part[0]=='D'&&char.IsAsciiDigit(part[1])=>part[1..],
        _=>part
    }));
    void Keys(object sender,KeyEventArgs e){
        if(Keyboard.FocusedElement is TextBoxBase or PasswordBox)return;
        var gesture=Gesture(e);
        if(gesture.Length==0)return;
        var action=Shortcuts().FirstOrDefault(x=>string.Equals(x.Value,gesture,StringComparison.OrdinalIgnoreCase)).Key;
        if(action is "Ausschneiden" or "Kopieren" or "Einfügen" or "Spur entfernen" or "Effekte"){
            e.Handled=true;
            if(!e.IsRepeat)ExtraKey(action);
            return;
        }
        Button? b=action switch{"Öffnen"=>OpenBtn,"Speichern"=>SaveBtn,"Importieren"=>ImportBtn,"Rückgängig"=>UndoBtn,"Wiederholen"=>RedoBtn,"Duplizieren"=>CopyBtn,"Wiedergabe"=>PlayBtn,"Zurück"=>BackBtn,"Vorwärts"=>NextBtn,"Anfang"=>HomeBtn,"Teilen"=>CutBtn,"Löschen"=>DeleteBtn,"Videospur"=>VideoAddBtn,"Tonspur"=>AudioAddBtn,"Titel"=>TextBtn,"Einpassen"=>FitBtn,"Demo"=>DemoBtn,"Tasten"=>SettingsBtn,"Ton trennen"=>SoundBtn,"Neu"=>NewBtn,"Speichern als"=>SaveAsBtn,_=>null};
        if(b!=null){e.Handled=true;if(b.IsEnabled)b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
    }
    void ShowSettings(){
        var current=new Dictionary<string,string>(Shortcuts());
        var window=new Window{Title="Tastenkürzel",Owner=this,Width=420,Height=600,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var panel=new StackPanel{Margin=new Thickness(16)};var scroll=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};window.Content=scroll;
        var buttons=new Dictionary<string,Button>();
        KeyEventHandler? capture=null;
        void Refresh(){foreach(var pair in buttons)pair.Value.Content=DisplayKey(current[pair.Key]);}
        foreach(var name in current.Keys.ToArray()){
            var row=new DockPanel{Margin=new Thickness(0,3,0,3)};var button=new Button{Width=140,Content=DisplayKey(current[name])};buttons[name]=button;DockPanel.SetDock(button,Dock.Right);row.Children.Add(button);row.Children.Add(new TextBlock{Text=name,VerticalAlignment=VerticalAlignment.Center});panel.Children.Add(row);
            button.Click+=(_,_)=>{if(capture!=null)window.PreviewKeyDown-=capture;Refresh();button.Content="Taste drücken …";button.Focus();capture=(s,e)=>{e.Handled=true;var value=Gesture(e);if(value=="")return;window.PreviewKeyDown-=capture;if(current.Any(x=>x.Key!=name&&string.Equals(x.Value,value,StringComparison.OrdinalIgnoreCase)))MessageBox.Show(window,"Dieses Kürzel ist bereits vergeben.","Tastenkürzel");else current[name]=value;Refresh();};window.PreviewKeyDown+=capture;};
        }
        var reset=new Button{Content="Standard wiederherstellen",Margin=new Thickness(0,12,0,4)};reset.Click+=(_,_)=>{current=Defaults();Refresh();};panel.Children.Add(reset);
        var save=new Button{Content="Speichern",Margin=new Thickness(0,4,0,4)};save.Click+=(_,_)=>{try{Directory.CreateDirectory(Path.GetDirectoryName(ShortcutFile)!);File.WriteAllText(ShortcutFile,JsonSerializer.Serialize(current));shortcuts=current;window.Close();}catch(Exception ex){MessageBox.Show(window,ex.Message,"Speichern fehlgeschlagen");}};panel.Children.Add(save);
        window.ShowDialog();
    }
}
