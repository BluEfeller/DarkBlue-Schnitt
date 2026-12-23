using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Globalization;
namespace DarkBlue;
public partial class Editor {
    double? guideX,guideY;
    double Unit(){
        var scale=Screen.TransformToAncestor(this).TransformBounds(new Rect(0,0,1,1)).Width;
        return scale>.001?1/scale:1;
    }
    bool VisibleLayer(Clip c)=>c.Kind!="audio"&&c.Start<=Pos&&Pos<c.End&&!project.Tracks[c.Track].Hidden;
    Box BoundsOf(Clip c){
        double w=Screen.Width,h=Screen.Height;
        double bw=w,bh=h;
        if(c.Kind=="text"){
            var txt=new FormattedText(c.Name,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),c.Font*h/1080d,Brushes.White,1){MaxTextWidth=.98*w};
            bw=Math.Max(4,txt.Width);bh=Math.Max(4,txt.Height);
        }else if(c.Aspect>0){
            bw=Math.Min(w,h*c.Aspect);bh=Math.Min(h,w/c.Aspect);
        }
        var (x,y)=c.VisualAt(Pos-c.Start);bw*=c.ScaleAt(Pos-c.Start);bh*=c.ScaleAt(Pos-c.Start);
        return new((.5+x)*w-bw/2,(.5+y)*h-bh/2,bw,bh);
    }
    static Point[] Corners(Box b)=>[new(b.X,b.Y),new(b.X+b.W,b.Y),new(b.X+b.W,b.Y+b.H),new(b.X,b.Y+b.H)];
    void Outline(){
        Handles.Children.Clear();
        if(stream!=null||Chosen is not {} c||!VisibleLayer(c)||!IsLoaded)return;
        var b=BoundsOf(c);double u=Unit();
        void BoxAt(double x,double y,double w,double h,Brush stroke,Brush fill){
            var r=new Rectangle{Width=w,Height=h,Stroke=stroke,StrokeThickness=1.5*u,Fill=fill};
            Canvas.SetLeft(r,x);Canvas.SetTop(r,y);Handles.Children.Add(r);
        }
        BoxAt(b.X,b.Y,b.W,b.H,Brushes.Turquoise,Brushes.Transparent);
        foreach(var p in Corners(b))BoxAt(p.X-5*u,p.Y-5*u,10*u,10*u,Brushes.Black,Brushes.White);
        if(guideX is double x)BoxAt(Math.Clamp(x-u,0,Screen.Width-u),0,1.5*u,Screen.Height,Brushes.Gold,Brushes.Gold);
        if(guideY is double y)BoxAt(0,Math.Clamp(y-u,0,Screen.Height-u),Screen.Width,1.5*u,Brushes.Gold,Brushes.Gold);
    }
    void SetupHandles(){
        Point down=default;Box original=default;int corner=-1;double scale=1;
        Clip? drag=null;bool moved=false;
        int HitCorner(Point pt,Box b)=>Array.FindIndex(Corners(b),p=>Math.Abs(pt.X-p.X)<=9*Unit()&&Math.Abs(pt.Y-p.Y)<=9*Unit());
        bool Inside(Point pt,Box b)=>new Rect(b.X,b.Y,b.W,b.H).Contains(pt);
        Screen.MouseLeftButtonDown+=(_,e)=>{
            if(stream!=null)return;
            Keyboard.ClearFocus();down=e.GetPosition(Screen);
            var c=Chosen;
            if(c==null||!VisibleLayer(c)||HitCorner(down,BoundsOf(c))<0){
                c=project.Clips.Where(VisibleLayer).OrderByDescending(l=>l.Track).FirstOrDefault(l=>Inside(down,BoundsOf(l)));
            }
            if(c==null)return;
            if(c!=Chosen)Line.Pick?.Invoke(c);
            original=BoundsOf(c);scale=c.ScaleAt(Pos-c.Start);corner=HitCorner(down,original);drag=c;moved=false;
            Screen.CaptureMouse();e.Handled=true;
        };
        Screen.MouseMove+=(_,e)=>{
            var pt=e.GetPosition(Screen);
            if(!Screen.IsMouseCaptured||drag==null){
                int hit=stream==null&&Chosen is {} a&&VisibleLayer(a)?HitCorner(pt,BoundsOf(a)):-1;
                Screen.Cursor=hit<0?Cursors.Arrow:hit%2==0?Cursors.SizeNWSE:Cursors.SizeNESW;return;
            }
            var delta=pt-down;
            if(!moved){if(delta.Length<2*Unit())return;Checkpoint();moved=true;}
            var targets=project.Clips.Where(c=>c!=drag&&VisibleLayer(c)&&c.Opacity>0&&c.Fade(Pos)>0).Select(BoundsOf).ToList();
            double w=Screen.Width,h=Screen.Height;
            targets.Insert(0,new(0,0,w,h));
            double threshold=Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)?-1:6*Unit();
            Box result;double zoom=scale;
            if(corner<0)(result,guideX,guideY)=Alignment.Snap(original with{X=original.X+delta.X,Y=original.Y+delta.Y},targets,threshold);
            else{
                var at=Corners(original)[corner]+delta;
                (result,guideX,guideY)=Alignment.Resize(original,corner,at.X,at.Y,targets,threshold,.05/scale,4/scale);
                zoom=Math.Clamp(scale*result.W/original.W,.05,4);
            }
            var offset=drag.Offset(Pos-drag.Start);
            var x=Math.Clamp((result.X+result.W/2)/w-.5-offset.x,-2,2);
            var y=Math.Clamp((result.Y+result.H/2)/h-.5-offset.y,-2,2);
            if(drag.Motion){
                if(drag.Keys.Count==0){drag.PutKey(0,drag.X,drag.Y);drag.PutKey(drag.Dur,drag.XEnd,drag.YEnd);}
                SetPoint(drag,x,y,zoom);
            }else{drag.Scale=zoom;drag.X=drag.XEnd=x;drag.Y=drag.YEnd=y;}
            Status($"Größe {zoom*100:0.0} %   ·   X {x*100:0.0} %   Y {y*100:0.0} %   ·   Alt deaktiviert Einrasten");
            Request();
        };
        Screen.MouseLeftButtonUp+=(_,_)=>{if(Screen.IsMouseCaptured)Screen.ReleaseMouseCapture();};
        Screen.LostMouseCapture+=(_,_)=>{
            drag=null;guideX=guideY=null;if(moved){Inspect();Schedule();}moved=false;Outline();
        };
    }
}
