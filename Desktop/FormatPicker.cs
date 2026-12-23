using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DarkBlue;
public partial class Editor {
    void PickFormat(){
        StopPlay();
        var dark=new SolidColorBrush(Color.FromRgb(15,21,31));
        var panel=new SolidColorBrush(Color.FromRgb(31,43,60));
        var window=new Window{Owner=this,Title="Format und Bildrate",Background=dark,Foreground=Brushes.White,
            Width=850,Height=Math.Min(670,SystemParameters.WorkArea.Height),MinWidth=720,MinHeight=470,
            WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var dock=new DockPanel{Margin=new Thickness(18)};window.Content=dock;
        TextBlock Text(string text,double size=13)=>new(){Text=text,FontSize=size,Foreground=Brushes.AliceBlue,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(2,5,2,5)};
        var right=new StackPanel{Width=320,Margin=new Thickness(18,0,0,0)};
        var scroll=new ScrollViewer{Content=right,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        DockPanel.SetDock(scroll,Dock.Right);dock.Children.Add(scroll);
        var gallery=new StackPanel();dock.Children.Add(new ScrollViewer{Content=gallery,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        right.Children.Add(Text("Eigene Ausgabe",20));
        var fields=new StackPanel{Orientation=Orientation.Horizontal};right.Children.Add(fields);
        var dims=project.Output.Split('x');
        TextBox Pixel(string value,string label){
            var box=new TextBox{Text=value,Width=112,Padding=new Thickness(6),ToolTip=label+" in Pixeln. Für H.264 eine gerade Zahl wählen."};
            fields.Children.Add(box);return box;
        }
        var width=Pixel(dims[0],"Breite");fields.Children.Add(Text("   ×   "));var height=Pixel(dims[1],"Höhe");fields.Children.Add(Text("  px"));
        ComboBox Pick(string caption,object[] options,int index,string tip){
            right.Children.Add(Text(caption));
            var box=new ComboBox{ItemsSource=options,SelectedIndex=index,Padding=new Thickness(5),ToolTip=tip};
            right.Children.Add(box);return box;
        }
        string[] ratios=["Wie Pixelmaße","16:9","9:16","1:1","4:3","3:4","4:5","5:4","21:9","2:1","3:2","2:3","16:10"];
        int[] Pair(string s,char sep)=>s.Split(sep).Select(int.Parse).ToArray();
        double Aspect(string s,char sep='x'){var d=Pair(s,sep);return (double)d[0]/d[1];}
        int current=project.Size==project.Output?0:Array.FindIndex(ratios,r=>r.Contains(':')&&Math.Abs(Aspect(r,':')-Aspect(project.Size))<.000001);
        var ratio=Pick("Bildformat der Arbeitsfläche",ratios,Math.Max(0,current),"Legt die Proportionen im Schnittfenster fest. Die Pixelmaße oben gelten für die Datei.");
        string[] modes=["fit","fill","dar"];
        var mode=Pick("Bei abweichenden Pixelmaßen",["Einpassen · Balken","Füllen · mittig beschneiden","Anamorph · Anzeigeformat speichern"],Array.IndexOf(modes,project.OutputMode),"Anamorph speichert die Proportionen als Metadaten. Manche Player ignorieren diese Angabe.");
        var fps=Pick("Bilder pro Sekunde",Project.Rates.Cast<object>().ToArray(),Array.IndexOf(Project.Rates,project.Fps),"Für Sport die Bildrate der Aufnahme wählen. Höhere Werte erzeugen keine neuen Bewegungsdetails.");
        var stage=new Grid{Height=158,Background=panel,Margin=new Thickness(0,12,0,4)};
        right.Children.Add(stage);
        var note=Text("");right.Children.Add(note);
        var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        right.Children.Add(footer);
        footer.Children.Add(new Button{Content="Abbrechen",IsCancel=true,Padding=new Thickness(10,6,10,6)});
        var apply=new Button{Content="Übernehmen",IsDefault=true,Margin=new Thickness(8,0,0,0),Padding=new Thickness(12,6,12,6),Background=Brushes.Turquoise};footer.Children.Add(apply);
        FrameworkElement Mini(double aspect,double canvas,double maxW,double maxH,bool crop){
            double w=Math.Min(maxW,maxH*aspect),h=w/aspect;
            var outer=new Grid{Width=w,Height=h,Background=Brushes.Black,ClipToBounds=true};
            double innerWidth=crop?Math.Max(w,h*canvas):Math.Min(w,h*canvas);
            var border=new Border{Width=innerWidth,Height=innerWidth/canvas,Background=new LinearGradientBrush(Colors.Teal,Colors.MidnightBlue,36),
                BorderBrush=Brushes.Turquoise,BorderThickness=new Thickness(1)};
            if(Picture.Source!=null)border.Child=new Image{Source=Picture.Source,Stretch=Stretch.Uniform};
            else border.Child=new Viewbox{Child=new TextBlock{Text="  ◉  ",Foreground=Brushes.AliceBlue}};
            var surface=new Canvas{Width=w,Height=h};Canvas.SetLeft(border,(w-innerWidth)/2);Canvas.SetTop(border,(h-innerWidth/canvas)/2);
            surface.Children.Add(border);outer.Children.Add(surface);return outer;
        }
        string work="",output="";
        void Update(){
            stage.Children.Clear();apply.IsEnabled=false;
            if(!int.TryParse(width.Text,out int w)||!int.TryParse(height.Text,out int h)||!Project.ValidSize($"{w}x{h}")){
                note.Text="Gerade Werte von 64 bis 8192 px, maximal 8192 × 4320 Pixel insgesamt und bis zu 8:1 je Ausrichtung.";return;
            }
            output=$"{w}x{h}";work=output;
            if(ratio.SelectedIndex>0){
                var r=Pair(ratios[ratio.SelectedIndex],':');
                if(w*r[1]!=h*r[0])work=Project.CanvasSize(w,h,r[0],r[1]);
            }
            mode.IsEnabled=work!=output;
            bool dar=mode.IsEnabled&&mode.SelectedIndex==2;
            stage.Children.Add(Mini(dar?Aspect(work):Aspect(output),Aspect(work),298,148,mode.SelectedIndex==1));
            note.Text=$"{w} × {h} px  ·  {fps.SelectedItem} fps\n"+(!mode.IsEnabled?"Quadratische Pixel.":dar?"Anzeige "+ratio.SelectedItem+" bei kompatiblen Playern.":mode.SelectedIndex==1?"Bildränder werden abgeschnitten.":"Schwarze Balken erhalten das ganze Bild.");
            apply.IsEnabled=true;
        }
        width.TextChanged+=(_,_)=>Update();height.TextChanged+=(_,_)=>Update();
        foreach(var box in new[]{ratio,mode,fps})box.SelectionChanged+=(_,_)=>Update();
        void Group(string heading,params (string label,int w,int h,int rate)[] presets){
            gallery.Children.Add(Text(heading,17));var wrap=new WrapPanel();gallery.Children.Add(wrap);
            foreach(var p in presets){
                var content=new StackPanel();
                var holder=new Grid{Height=50};double a=(double)p.w/p.h;
                holder.Children.Add(Mini(a,a,106,48,false));content.Children.Add(holder);
                var caption=Text(p.label+"\n"+p.w+" × "+p.h+(p.rate==0?"":" · "+p.rate+"p"),11);
                caption.TextAlignment=TextAlignment.Center;content.Children.Add(caption);
                var button=new Button{Content=content,Background=panel,BorderBrush=Brushes.SlateGray,Width=132,Margin=new Thickness(3),Padding=new Thickness(2,6,2,1),
                    ToolTip=p.rate==0?"Bildgröße übernehmen und Bildrate behalten.":"Bildgröße und "+p.rate+" Bilder pro Sekunde übernehmen."};
                button.Click+=(_,_)=>{ratio.SelectedIndex=0;width.Text=p.w.ToString();height.Text=p.h.ToString();if(p.rate>0)fps.SelectedItem=p.rate;Update();};
                wrap.Children.Add(button);
            }
        }
        Group("Standard und Kino",("SD",640,480,0),("PAL",720,576,0),("HD",1280,720,0),("Full HD",1920,1080,0),("QHD",2560,1440,0),("UHD 4K",3840,2160,0),("UHD 8K",7680,4320,0),("DCI 2K",2048,1080,0),("DCI 4K",4096,2160,0),("Ultrawide",2560,1080,0),("UWQHD",3440,1440,0),("16:10",1920,1200,0));
        Group("Hochformat und Social Media",("Shorts HD",720,1280,0),("Shorts Full HD",1080,1920,0),("Hochkant QHD",1440,2560,0),("Hochkant 4K",2160,3840,0),("Quadrat",1080,1080,0),("Feed 4:5",1080,1350,0));
        Group("Sport und Action",("HD",1280,720,50),("HD",1280,720,60),("Full HD",1920,1080,50),("Full HD",1920,1080,60),("Full HD",1920,1080,100),("Full HD",1920,1080,120),("QHD",2560,1440,60),("QHD",2560,1440,120),("4K",3840,2160,50),("4K",3840,2160,60),("4K",3840,2160,100),("4K",3840,2160,120));
        Update();apply.Click+=(_,_)=>window.DialogResult=true;
        if(window.ShowDialog()!=true)return;
        Checkpoint();project.Size=work;project.OutputSize=work==output?"":output;project.OutputMode=modes[mode.SelectedIndex];project.Fps=(int)fps.SelectedItem;Sync();
        Status("Arbeitsfläche "+work+" · Ausgabe "+output+" · "+project.Fps+" fps");
    }
}
