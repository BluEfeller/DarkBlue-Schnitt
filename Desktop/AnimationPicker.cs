using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace DarkBlue;

public partial class Editor
{
    void PickAnimation()
    {
        if (Chosen is not { } clip) { Status("Zuerst einen Clip auswählen."); return; }
        StopPlay();

        static Brush Ink(byte r, byte g, byte b) => new SolidColorBrush(Color.FromRgb(r, g, b));
        var background = Ink(15, 21, 31);
        var panel = Ink(27, 38, 55);
        var frame = Ink(16, 24, 37);
        var border = Ink(59, 76, 100);
        var primary = Ink(237, 245, 255);
        var muted = Ink(171, 190, 213);
        var accent = Ink(82, 224, 189);
        var presets = new (string Code, string Label)[]
        {
            ("none", "Keine"), ("fade", "Ein-/Ausblenden"), ("left", "Links"),
            ("right", "Rechts"), ("up", "Oben"), ("down", "Unten"),
            ("rise", "Gleiten vertikal"), ("float", "Gleiten horizontal")
        };
        bool audio = clip.Kind == "audio";
        double max = Math.Max(0.01, clip.Dur);
        double min = Math.Min(0.1, max);
        double Duration(double value) => Math.Clamp(double.IsFinite(value) && value > 0 ? value : 0.6, min, max);
        var settings = new[] { (code: clip.Intro, seconds: Duration(clip.IntroSec)),
            (code: clip.Outro, seconds: Duration(clip.OutroSec)) };
        int side = 0;
        var dialog = new Window
        {
            Owner = this, Title = "Clip-Animation", Width = 566, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize,
            Background = background, Foreground = primary, ShowInTaskbar = false
        };
        var body = new StackPanel { Margin = new Thickness(22) };
        dialog.Content = body;
        TextBlock Text(string text, double size, Brush color) => new()
        {
            Text = text, FontSize = size, Foreground = color, TextTrimming = TextTrimming.CharacterEllipsis
        };
        var title = Text("Clip-Animation", 20, primary);
        title.FontWeight = FontWeights.SemiBold;
        body.Children.Add(title);
        var name = Text(clip.Name, 12, muted);
        name.Margin = new Thickness(0, 3, 0, 14);
        body.Children.Add(name);

        var sides = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        var intro = new RadioButton { Content = "Eingang", Foreground = primary, IsChecked = true, Margin = new Thickness(0, 0, 22, 0) };
        var outro = new RadioButton { Content = "Ausgang", Foreground = primary };
        sides.Children.Add(intro);
        sides.Children.Add(outro);
        body.Children.Add(sides);

        var cards = new UniformGrid { Columns = 4, Margin = new Thickness(-4, 0, -4, 0) };
        body.Children.Add(cards);
        var buttons = new Dictionary<string, Button>();
        var timer = new Stopwatch();
        TranslateTransform? hoveredMotion = null;
        FrameworkElement? hoveredSample = null;
        string? hoverCode = null;
        string? hoveredCard = null;
        void ResetPreview()
        {
            if (hoveredMotion is not null) hoveredMotion.X = hoveredMotion.Y = 0;
            if (hoveredSample is not null) hoveredSample.Opacity = 1;
            hoveredMotion = null;
            hoveredSample = null;
            hoverCode = null;
            hoveredCard = null;
            timer.Reset();
        }

        var timeLabel = Text("", 12, muted);
        var duration = new Slider { Minimum = min, Maximum = max, SmallChange = 0.05, LargeChange = 0.25 };
        foreach (var preset in presets.Take(audio ? 2 : presets.Length))
        {
            var motion = new TranslateTransform();
            var sample = new Border
            {
                Width = 65, Height = 25, Background = Ink(42, 94, 105),
                BorderBrush = accent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3),
                RenderTransform = motion,
                Child = new TextBlock { Text = audio ? "TON" : "CLIP", Foreground = primary, FontSize = 10,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            var thumbnail = new Grid { Height = 49, Background = frame, ClipToBounds = true };
            thumbnail.Children.Add(sample);
            var label = Text(preset.Label, 11, primary);
            label.Margin = new Thickness(0, 6, 0, 0);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            var content = new StackPanel();
            content.Children.Add(thumbnail);
            content.Children.Add(label);
            var card = new Button
            {
                Content = content, Background = panel, BorderThickness = new Thickness(1),
                HorizontalContentAlignment = HorizontalAlignment.Stretch, Focusable = true,
                Padding = new Thickness(6), Margin = new Thickness(4)
            };
            card.ToolTip=preset.Code switch{
                "none"=>"Entfernt die Vorlage auf dieser Seite. Manuelle Blenden bleiben erhalten.",
                "fade"=>"Blendet das Bild und den zugehörigen Ton ein oder aus.",
                "rise" or "float"=>"Kombiniert Bewegung mit einer Blende für Bild und zugehörigen Ton.",
                _=>"Schiebt das Bild von dieser Seite herein oder dorthin hinaus."};
            card.SetValue(System.Windows.Automation.AutomationProperties.NameProperty, preset.Label);
            card.MouseEnter += (_, _) =>
            {
                ResetPreview();
                hoveredSample = sample;
                hoveredMotion = motion;
                hoveredCard = preset.Code;
                hoverCode = preset.Code;
                timer.Start();
            };
            card.MouseLeave += (_, _) => { if (hoveredCard == preset.Code) ResetPreview(); };
            card.Click += (_, _) => { settings[side].code = preset.Code; Refresh(); };
            buttons.Add(preset.Code, card);
            cards.Children.Add(card);
        }

        timeLabel.Margin = new Thickness(0, 12, 0, 3);
        body.Children.Add(timeLabel);
        SetTip(duration,"Dauer der gewählten Animation in Sekunden. Pfeiltasten ändern die Dauer um 0,05 Sekunden.");body.Children.Add(duration);

        void Refresh()
        {
            foreach (var (code, button) in buttons) button.BorderBrush = code == settings[side].code ? accent : border;
            duration.IsEnabled = settings[side].code != "none" && max > min;
            timeLabel.Text = $"Dauer  {settings[side].seconds:0.00} s";
        }
        void PickSide(int next)
        {
            side = next;
            duration.Value = settings[side].seconds;
            if (hoverCode is not null) timer.Restart();
            Refresh();
        }
        intro.Checked += (_, _) => PickSide(0);
        outro.Checked += (_, _) => PickSide(1);
        duration.ValueChanged += (_, _) => { settings[side].seconds = duration.Value; Refresh(); };
        PickSide(0);

        var footer = new StackPanel { Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        body.Children.Add(footer);
        Button FooterButton(string label, Brush fill, Brush ink)
        {
            var button = new Button { Content = label, Background = fill, Foreground = ink,
                BorderBrush = border, Padding = new Thickness(15, 6, 15, 6), Margin = new Thickness(8, 0, 0, 0) };
            footer.Children.Add(button);
            return button;
        }
        FooterButton("Abbrechen", panel, primary).IsCancel = true;
        var apply = FooterButton("Anwenden", accent, background);
        apply.IsDefault = true;
        apply.Click += (_, _) => dialog.DialogResult = true;

        void Render(object? sender, EventArgs args)
        {
            if (hoveredMotion is null || hoveredSample is null || hoverCode is null) return;
            double seconds = settings[side].seconds;
            double progress = Math.Min(1, timer.Elapsed.TotalSeconds % (seconds + 0.45) / seconds);
            var (x, y, alpha) = Presets.Sample(hoverCode, side == 1, progress);
            hoveredMotion.X = x * 100;
            hoveredMotion.Y = y * 49;
            hoveredSample.Opacity = Math.Clamp(alpha, 0, 1);
        }

        bool? result;
        CompositionTarget.Rendering += Render;
        try { result = dialog.ShowDialog(); }
        finally { CompositionTarget.Rendering -= Render; }
        if (result != true) return;
        Checkpoint();
        (clip.Intro,clip.IntroSec)=settings[0];
        (clip.Outro,clip.OutroSec)=settings[1];
        Sync();
        Status("Animationen für Anfang und Ende übernommen.");
    }
}
