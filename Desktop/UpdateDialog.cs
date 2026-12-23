using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DarkBlue;

public partial class Editor {
    void ShowUpdates(){
        if(updating||closing)return;
        StopPlay();
        var dialog=new Window{Owner=this,Title="Updates und Änderungsverlauf",Width=660,Height=Math.Min(670,SystemParameters.WorkArea.Height),
            MinWidth=480,MinHeight=400,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Background=new SolidColorBrush(Color.FromRgb(15,21,31)),Foreground=Brushes.White,ShowInTaskbar=false};
        var dock=new DockPanel{Margin=new Thickness(22)};dialog.Content=dock;
        var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);dock.Children.Add(top);
        TextBlock Label(string s,double size=14)=>new(){Text=s,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,0,6)};
        top.Children.Add(Label("DarkBluE Schnitt   ·   v"+ReleaseFeed.Installed,21));
        var license=new Button{Content="© 2026 DarkBluE Schnitt contributors · GPLv3 · Ohne Gewähr · Lizenz lesen",
            HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(5,3,5,3),Foreground=Brushes.Black};
        license.Click+=(_,_)=>{
            using var stream=new StreamReader(typeof(Editor).Assembly.GetManifestResourceStream("DarkBlue.GPL")!);
            new Window{Owner=dialog,Title="GPL-3.0-only · Weitergabe und Änderung",Width=660,Height=Math.Min(620,SystemParameters.WorkArea.Height),
                WindowStartupLocation=WindowStartupLocation.CenterOwner,
                Content=new TextBox{IsReadOnly=true,Text=stream.ReadToEnd(),TextWrapping=TextWrapping.Wrap,Padding=new Thickness(16),
                    VerticalScrollBarVisibility=ScrollBarVisibility.Auto}}.ShowDialog();
        };
        top.Children.Add(license);
        var automatic=new CheckBox{Content="Beim Start und alle sechs Stunden nach Updates suchen",Foreground=Brushes.AliceBlue,
            IsChecked=updateTimer.IsEnabled,Margin=new Thickness(0,7,0,4)};
        top.Children.Add(automatic);
        var hint=Label("Du entscheidest bei jeder Version, ob du sie herunterladen und installieren möchtest.",13);
        hint.Foreground=Brushes.LightSteelBlue;top.Children.Add(hint);
        var state=Label("");state.Foreground=Brushes.Turquoise;top.Children.Add(state);
        var buttons=new DockPanel{Margin=new Thickness(0,16,0,0),LastChildFill=false};
        DockPanel.SetDock(buttons,Dock.Bottom);dock.Children.Add(buttons);
        Button Add(string caption,Dock side){
            var b=new Button{Content=caption,Padding=new Thickness(11,7,11,7),Margin=new Thickness(2),Foreground=Brushes.Black};
            DockPanel.SetDock(b,side);buttons.Children.Add(b);return b;
        }
        var check=Add("Jetzt suchen",Dock.Left);
        var install=Add("Jetzt aktualisieren",Dock.Right);install.Background=Brushes.Turquoise;
        var later=Add("Schließen",Dock.Right);later.IsCancel=true;
        var content=new StackPanel();
        var scroll=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(14),
            Background=new SolidColorBrush(Color.FromRgb(26,37,53))};
        dock.Children.Add(scroll);
        using var reader=new StreamReader(typeof(Editor).Assembly.GetManifestResourceStream("DarkBlue.History")!);
        string history=reader.ReadToEnd();
        void Refresh(){
            state.Text=checking?"Suche läuft …":checkStatus;
            check.IsEnabled=!checking;install.IsEnabled=!checking;
            install.Visibility=available==null?Visibility.Collapsed:Visibility.Visible;
            later.Content=available==null?"Schließen":"Später";
            content.Children.Clear();
            if(available is {} pkg){
                var title=Label($"Neu   ·   v{pkg.Version}   ·   {pkg.Size/1048576d:0.0} MB",18);
                title.Foreground=Brushes.Turquoise;content.Children.Add(title);
                content.Children.Add(Label(string.IsNullOrWhiteSpace(pkg.Notes)?"Für diese Version gibt es keine Beschreibung.":pkg.Notes));
                content.Children.Add(Label("Nach der Prüfung des Downloads fragt der Editor bei offenen Änderungen nach dem Speichern und startet neu.",13));
                content.Children.Add(new Separator{Margin=new Thickness(0,12,0,12)});
            }
            foreach(string part in history.ReplaceLineEndings("\n").Split("\n\n",StringSplitOptions.RemoveEmptyEntries)){
                bool version=part.StartsWith("Version ");
                var row=Label(part.Trim(),version?17:14);
                if(version)row.Foreground=Brushes.Turquoise;
                content.Children.Add(row);
            }
            scroll.ScrollToTop();
        }
        automatic.Click+=(_,_)=>{
            try{
                if(automatic.IsChecked==true){File.Delete(ManualFile);updateTimer.Start();_=CheckUpdates(false);}
                else{Directory.CreateDirectory(Path.GetDirectoryName(ManualFile)!);File.WriteAllText(ManualFile,"manual");updateTimer.Stop();}
            }catch(Exception e){automatic.IsChecked=updateTimer.IsEnabled;MessageBox.Show(dialog,e.Message,"Einstellung konnte nicht gespeichert werden");}
        };
        check.Click+=async(_,_)=>await CheckUpdates(true);
        install.Click+=(_,_)=>dialog.DialogResult=true;
        UpdateChanged+=Refresh;
        bool? result;
        try{Refresh();result=dialog.ShowDialog();}finally{UpdateChanged-=Refresh;}
        if(result==true)_=UpdateNow();
    }
}
