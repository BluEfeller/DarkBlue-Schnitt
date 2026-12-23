using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace DarkBlue;

public sealed class Timeline : FrameworkElement
{
    public List<Clip> Clips = new();
    public Clip? Selected;
    public List<Track> Rows = new();
    public Action<int>? PickTrack;
    public int ActiveTrack = -1;
    public double Time, Zoom = 60, ViewLeft, ViewWidth=1500;
    public int Fps = 30;
    public const double LeftPad = 88;
    public Action<double>? Seek;
    public Action<Clip>? Pick;
    public Action? BeforeEdit, Changed, Committed;
    public Action<Clip, int, double>? EditDone;

    private const double Ruler = 27;
    private const double MinRow = 34;
    private static readonly Brush Background = ColorBrush("#111722");
    private static readonly Brush Alternate = ColorBrush("#151D29");
    private static readonly Brush Header = ColorBrush("#1C2737");
    private static readonly Brush ActiveHeader = ColorBrush("#24483F");
    private static readonly Brush Text = ColorBrush("#BAC8DB");
    private static readonly Brush Bright = ColorBrush("#EDF5FF");
    private static readonly Brush Accent = ColorBrush("#52E0BD");
    private static readonly Pen Grid = Line(ColorBrush("#29364A"));
    private static readonly Pen CursorLine = Line(Accent);
    private static readonly (Brush Fill, Pen Border) Video = (ColorBrush("#284268"), Line(ColorBrush("#587AA3")));
    private static readonly (Brush Fill, Pen Border) Audio = (ColorBrush("#245048"), Line(ColorBrush("#429082")));
    private static readonly (Brush Fill, Pen Border) Title = (ColorBrush("#48335D"), Line(ColorBrush("#896AA0")));
    private static readonly Pen Wave = Line(ColorBrush("#68BCAE"));
    private static readonly Typeface Font = new("Segoe UI");
    private enum EditMode { Move, In, Out }
    private Clip? dragged;
    private EditMode mode;
    private Point down;
    private double start, duration, sourceIn;
    private int originalTrack;
    private bool scrubbing, edited;

    private double Row => Math.Max(MinRow, (ActualHeight - Ruler) / Math.Max(1, Rows.Count));
    private double HeaderRight => ViewLeft + LeftPad;
    private bool ValidTrack(int track) => track >= 0 && track < Rows.Count;

    public int TrackAt(double y)
    {
        if (!double.IsFinite(y) || y < Ruler || y >= Ruler + Rows.Count * Row) return -1;
        int track = Rows.Count - 1 - (int)((y - Ruler) / Row);
        return ValidTrack(track) ? track : -1;
    }

    private static double SourceSpeed(Clip clip) => clip.Speed > 0 && double.IsFinite(clip.Speed) ? clip.Speed : 1;
    private double X(double seconds) => LeftPad + seconds * Zoom;
    private double Y(int track) => Ruler + (Rows.Count - 1 - track) * Row;
    private Rect ClipRect(Clip clip) => new(X(clip.Start), Y(clip.Track) + 4, Math.Max(2, clip.Dur * Zoom), Row - 8);

    private static Brush ColorBrush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    private static Pen Line(Brush brush)
    {
        var pen = new Pen(brush, 1);
        pen.Freeze();
        return pen;
    }

    protected override Size MeasureOverride(Size availableSize) => new(LeftPad + 200, Ruler + Rows.Count * MinRow);

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0 || Zoom <= 0) return;
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight)));
        dc.DrawRectangle(Background, null, new Rect(0, 0, ActualWidth, ActualHeight));
        for (int track = Rows.Count - 1; track >= 0; track--)
        {
            double top = Y(track);
            if (track % 2 == 0) dc.DrawRectangle(Alternate, null, new Rect(0, top, ActualWidth, Row));
            dc.DrawLine(Grid, new Point(0, top), new Point(ActualWidth, top));
        }
        double ideal = 85 / Zoom;
        double scale = Math.Pow(10, Math.Floor(Math.Log10(ideal)));
        double major = new[] { 1, 2, 5, 10 }.First(value => value * scale >= ideal) * scale;
        if (major < 1) major = Math.Ceiling(major * Fps) / Fps;
        for (int i = Math.Max(0,(int)((ViewLeft-LeftPad-120)*5/(Zoom*major))); X(i * major / 5) <= Math.Min(ActualWidth,ViewLeft+ViewWidth+120); i++)
        {
            double seconds = i * major / 5;
            double x = X(seconds);
            bool full = i % 5 == 0;
            dc.DrawLine(Grid, new Point(x, full ? 8 : Ruler - 5), new Point(x, full ? ActualHeight : Ruler));
            if (full)
            {
                double whole = Math.Floor(seconds + 1e-8);
                var time = TimeSpan.FromSeconds(whole);
                string label = $"{(int)time.TotalMinutes:00}:{time.Seconds:00}";
                if (major < 1) label += $":{Math.Round((seconds - whole) * Fps):00}";
                Label(dc, label, new Point(x + 5, 6), 10, Text);
            }
        }

        foreach (Clip clip in Clips)
            if (clip != Selected) DrawClip(dc, clip);
        if (Selected is { } selected && Clips.Contains(selected)) DrawClip(dc, selected);

        double cursor = X(Time);
        dc.DrawLine(CursorLine, new Point(cursor, 0), new Point(cursor, ActualHeight));
        var flag = new StreamGeometry();
        using (var shape = flag.Open())
        {
            shape.BeginFigure(new Point(cursor - 5, 0), true, true);
            shape.PolyLineTo([new(cursor + 5, 0), new(cursor + 5, 5), new(cursor, 10), new(cursor - 5, 5)], true, false);
        }
        dc.DrawGeometry(Accent, null, flag);
        DrawHeaders(dc);
        dc.Pop();
    }

    private void DrawHeaders(DrawingContext dc)
    {
        dc.PushClip(new RectangleGeometry(new Rect(ViewLeft, 0, LeftPad, ActualHeight)));
        dc.DrawRectangle(Header, null, new Rect(ViewLeft, 0, LeftPad, ActualHeight));
        Label(dc, "ZEIT", new Point(ViewLeft + 11, 6), 11, Text);
        for (int track = Rows.Count - 1; track >= 0; track--)
        {
            Track row = Rows[track];
            double y = Y(track);
            if (track == ActiveTrack)
            {
                dc.DrawRectangle(ActiveHeader, null, new Rect(ViewLeft, y, LeftPad, Row));
                dc.DrawRectangle(Accent, null, new Rect(ViewLeft, y, 2, Row));
            }
            dc.DrawLine(Grid, new Point(ViewLeft, y), new Point(HeaderRight, y));
            Label(dc, row.Name, new Point(ViewLeft + 8, y + 3), 11, Text, LeftPad - 15);
            string status = row.Muted ? $"Stumm · {row.Speed:0.##}×" : $"{row.Speed:0.##}×";
            Label(dc, status, new Point(ViewLeft + 8, y + 17), 9, Text, LeftPad - 15);
        }
        dc.Pop();
        dc.DrawLine(Grid, new Point(HeaderRight, 0), new Point(HeaderRight, ActualHeight));
    }

    private void Label(DrawingContext dc, string label, Point point, double size, Brush brush, double? maxWidth = null)
    {
        var formatted = new FormattedText(label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            Font, size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        if (maxWidth is { } width)
        {
            formatted.MaxTextWidth = width;
            formatted.MaxLineCount = 1;
            formatted.Trimming = TextTrimming.CharacterEllipsis;
        }
        dc.DrawText(formatted, point);
    }

    private void DrawClip(DrawingContext dc, Clip clip)
    {
        if (!ValidTrack(clip.Track)) return;
        Rect rect = ClipRect(clip);
        if(rect.Right<ViewLeft || rect.Left>ViewLeft+ViewWidth)return;
        var palette = clip.Kind switch { "audio" => Audio, "text" => Title, _ => Video };
        dc.DrawRoundedRectangle(palette.Fill, clip == Selected ? CursorLine : palette.Border, rect, 4, 4);
        dc.PushClip(new RectangleGeometry(rect));
        if (clip.Audio && clip.Volume>0 && clip.Peaks is { Length: > 0 } peaks && clip.SourceDur > 0)
        {
            double middle = rect.Bottom - 8;
            double speed = SourceSpeed(clip);
            for (double x = Math.Max(rect.Left + 2,ViewLeft); x < Math.Min(rect.Right - 1, ViewLeft+ViewWidth); x += 2)
            {
                double sourceTime = clip.SrcIn + (x - rect.Left) / Zoom * speed;
                int index = Math.Clamp((int)(sourceTime / clip.SourceDur * peaks.Length), 0, peaks.Length - 1);
                double height = peaks[index] * Math.Min(7, rect.Height / 4);
                dc.DrawLine(Wave, new Point(x, middle - height), new Point(x, middle + height));
            }
        }
        Label(dc, clip.Name, new Point(rect.Left + 8, rect.Top + 3), 11, Bright);
        foreach (var key in clip.Keys)
        {
            if (!double.IsFinite(key.Time) || key.Time < 0 || key.Time > clip.Dur) continue;
            double x = Math.Clamp(X(clip.Start + key.Time), rect.Left + Math.Min(4, rect.Width / 2),
                rect.Right - Math.Min(4, rect.Width / 2));
            if (x < HeaderRight || x > ViewLeft + ViewWidth) continue;
            double y = rect.Bottom - 5;
            var diamond = new StreamGeometry();
            using (var shape = diamond.Open())
            {
                shape.BeginFigure(new Point(x, y - 4), true, true);
                shape.PolyLineTo([new(x + 4, y), new(x, y + 4), new(x - 4, y)], true, false);
            }
            dc.DrawGeometry(Accent, null, diamond);
        }
        dc.Pop();
    }

    internal Clip? Hit(Point point)
    {
        int track = TrackAt(point.Y);
        if (point.X < HeaderRight || track < 0) return null;
        if (Selected is { } selected && selected.Track == track && Clips.Contains(selected) &&
            ClipRect(selected).Contains(point)) return selected;
        return Clips.LastOrDefault(clip => clip.Track == track && ClipRect(clip).Contains(point));
    }

    private EditMode Edge(Clip clip, Point point)
    {
        Rect rect = ClipRect(clip);
        double margin = Math.Min(7, rect.Width / 3);
        if (point.X - rect.Left <= margin) return EditMode.In;
        if (rect.Right - point.X <= margin) return EditMode.Out;
        return EditMode.Move;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Point point = e.GetPosition(this);
        if (point.X < HeaderRight)
        {
            int track = TrackAt(point.Y);
            if (track < 0) return;
            ActiveTrack = track;
            PickTrack?.Invoke(track);
            InvalidateVisual();
            e.Handled = true;
            return;
        }
        down = point;
        dragged = Hit(point);
        edited = false;
        if (dragged is { } clip)
        {
            (start, duration, sourceIn, originalTrack) = (clip.Start, clip.Dur, clip.SrcIn, clip.Track);
            mode = Edge(clip, point);
            Pick?.Invoke(clip);
        }
        else
        {
            scrubbing = true;
            Seek?.Invoke(Math.Max(0, (point.X - LeftPad) / Zoom));
        }
        CaptureMouse();
        e.Handled = true;
    }

    private bool CanMove(string kind, int track) =>
        ValidTrack(track) && Rows[track].Kind == (kind == "image" ? "video" : kind);

    private double? Snap(double position, double otherEdge, Clip active)
    {
        if(Keyboard.Modifiers.HasFlag(ModifierKeys.Alt))return null;
        double closest = 8 / Zoom;
        double? offset = null;
        void Consider(double target)
        {
            double fromStart = target - position;
            double fromEnd = target - otherEdge;
            double candidate = Math.Abs(fromStart) <= Math.Abs(fromEnd) ? fromStart : fromEnd;
            if (Math.Abs(candidate) >= closest) return;
            closest = Math.Abs(candidate);
            offset = candidate;
        }
        Consider(Time);
        foreach (Clip clip in Clips)
        {
            if (clip == active) continue;
            Consider(clip.Start);
            Consider(clip.End);
        }
        return offset;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        Point point = e.GetPosition(this);
        if (scrubbing)
        {
            Seek?.Invoke(Math.Max(0, (point.X - LeftPad) / Zoom));
            return;
        }
        if (dragged is not { } clip)
        {
            Cursor = Hit(point) is { } hit && Edge(hit, point) != EditMode.Move ? Cursors.SizeWE : Cursors.Arrow;
            return;
        }
        if (!edited && Math.Abs(point.X - down.X) < 3 && Math.Abs(point.Y - down.Y) < 3) return;
        double delta = (point.X - down.X) / Zoom;
        double nextStart = start, nextDuration = duration, nextSource = sourceIn;
        int nextTrack = originalTrack;
        double minimum = Math.Min(duration, 1.0 / Fps);
        if (mode == EditMode.Move)
        {
            double? snapped = Snap(start + delta, start + duration + delta, clip);
            nextStart = Math.Max(0, start + (snapped.HasValue ? delta + snapped.Value : Math.Round(delta * Fps) / Fps));
            int track = TrackAt(point.Y);
            if (CanMove(clip.Kind, track)) nextTrack = track;
        }
        else
        {
            double speed = SourceSpeed(clip);
            double edge = (mode == EditMode.In ? start : start + duration) + delta;
            double? snapped = Snap(edge, edge, clip);
            double adjustment = snapped.HasValue ? delta + snapped.Value : Math.Round(delta * Fps) / Fps;
            if (mode == EditMode.In)
            {
                adjustment = Math.Clamp(adjustment, clip.SourceDur > 0 ? -Math.Min(start, sourceIn / speed) : -start,
                    duration - minimum);
                nextStart += adjustment;
                nextDuration -= adjustment;
                if (clip.SourceDur > 0) nextSource += adjustment * speed;
            }
            else
            {
                double limit = clip.SourceDur > 0 ? (clip.SourceDur - sourceIn) / speed : double.PositiveInfinity;
                nextDuration = Math.Max(minimum, Math.Min(limit, duration + adjustment));
            }
        }

        if (nextStart == clip.Start && nextDuration == clip.Dur && nextSource == clip.SrcIn && nextTrack == clip.Track) return;
        if (!edited)
        {
            BeforeEdit?.Invoke();
            edited = true;
        }
        (clip.Start, clip.Dur, clip.SrcIn, clip.Track) = (nextStart, nextDuration, nextSource, nextTrack);
        InvalidateVisual();
        Changed?.Invoke();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (!IsMouseCaptured) return;
        FinishGesture();
        ReleaseMouseCapture();
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e) => FinishGesture();

    private void FinishGesture()
    {
        Clip? completed = dragged;
        dragged = null;
        scrubbing = false;
        if (!edited || completed is null) return;
        edited = false;
        EditDone?.Invoke(completed, originalTrack, mode == EditMode.In ? completed.Start - start : 0);
        Committed?.Invoke();
    }
}
