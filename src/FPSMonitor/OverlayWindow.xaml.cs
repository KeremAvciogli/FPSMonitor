using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using static System.FormattableString;

namespace FPSMonitor;

public partial class OverlayWindow : Window
{
    public IntPtr Hwnd { get; }
    /// <summary>Raised after the user drops the overlay in drag mode.</summary>
    public event Action? Dragged;

    static readonly Dictionary<string, Brush> LabelColors = new()
    {
        ["GPU"] = Brush("#8BD448"), ["VRAM"] = Brush("#8BD448"),
        ["CPU"] = Brush("#4FC3F7"), ["RAM"] = Brush("#CE93D8"), ["FPS"] = Brush("#FFD54F"),
    };
    static readonly Brush ExtraColor = Brush("#B0BEC5");

    public OverlayWindow()
    {
        InitializeComponent();
        Hwnd = new WindowInteropHelper(this).EnsureHandle();
        Native.SetClickThrough(Hwnd, true);
        MouseLeftButtonDown += (_, _) => { DragMove(); Dragged?.Invoke(); };
    }

    public bool DragMode
    {
        set
        {
            Native.SetClickThrough(Hwnd, !value);
            Frame.BorderBrush = value ? Brushes.Gold : Brushes.Transparent;
            Cursor = value ? Cursors.SizeAll : null;
        }
    }

    public void Render(List<(string Label, string Value)> lines, double fontSize)
    {
        Text.FontSize = fontSize;
        Fill(Text, lines);
        UpdateLayout(); // resize now so placement uses the new size
    }

    /// <summary>Writes the overlay lines with coloured labels; shared with the settings window preview.</summary>
    public static void Fill(TextBlock text, List<(string Label, string Value)> lines)
    {
        int width = lines.Count == 0 ? 0 : lines.Max(l => l.Label.Length) + 2;
        text.Inlines.Clear();
        foreach (var (label, value) in lines)
        {
            if (text.Inlines.Count > 0) text.Inlines.Add(new LineBreak());
            text.Inlines.Add(new Run(label.PadRight(width)) { Foreground = LabelColors.GetValueOrDefault(label, ExtraColor) });
            text.Inlines.Add(new Run(value));
        }
    }

    /// <summary>Overlay text: fixed groups in Standard order, disabled metrics dropped, missing values as "—".</summary>
    public static List<(string Label, string Value)> Lines(Settings s, HardwareSource.Snapshot hw,
        (double Fps, double Ms)? fps, IEnumerable<(string, string)> extra)
    {
        var lines = new List<(string, string)>();
        void Add(string label, params (bool On, string Text)[] parts)
        {
            var text = string.Join("  ", parts.Where(p => p.On).Select(p => p.Text));
            if (text.Length > 0) lines.Add((label, text));
        }
        static string Pct(float? v) => v is { } x ? Invariant($"{x:0}%") : "—";
        static string Temp(float? v) => v is { } x ? Invariant($"{x:0}°C") : "—";
        static string Mem(float? used, float? total) => used is { } u && total is { } t ? Invariant($"{u:0.0} / {t:0.0} GB") : "—";

        Add("GPU", (s.GpuLoad, Pct(hw.GpuLoad)), (s.GpuTemp, Temp(hw.GpuTemp)));
        Add("VRAM", (s.Vram, Mem(hw.VramUsedGb, hw.VramTotalGb)));
        Add("CPU", (s.CpuLoad, Pct(hw.CpuLoad)), (s.CpuTemp, Temp(hw.CpuTemp)));
        Add("RAM", (s.Ram, Mem(hw.RamUsedGb, hw.RamTotalGb)));
        Add("FPS", (s.Fps, fps is { } f ? Invariant($"{f.Fps:0}") : "—"),
                   (s.FrameTime, (fps is { } g ? Invariant($"{g.Ms:0.0}") : "—") + " ms"));
        lines.AddRange(extra);
        return lines;
    }

    static Brush Brush(string hex)
    {
        var b = (Brush)new BrushConverter().ConvertFromString(hex)!;
        b.Freeze();
        return b;
    }
}
