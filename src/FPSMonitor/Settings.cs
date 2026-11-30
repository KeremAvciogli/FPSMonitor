using System.IO;
using System.Text.Json;

namespace FPSMonitor;

public class Settings
{
    public bool Fps { get; set; } = true;
    public bool FrameTime { get; set; } = true;
    public bool CpuLoad { get; set; } = true;
    public bool CpuTemp { get; set; } = true;
    public bool GpuLoad { get; set; } = true;
    public bool GpuTemp { get; set; } = true;
    public bool Vram { get; set; } = true;
    public bool Ram { get; set; } = true;
    public bool AlwaysShow { get; set; }
    public double FontSize { get; set; } = 15;
    public bool Advanced { get; set; }
    public List<string> AdvancedSensors { get; set; } = [];
    /// <summary>Position as a fraction (0..1) of the free space on the monitor: 0,0 = top-left, 1,1 = bottom-right.</summary>
    public double X { get; set; }
    public double Y { get; set; }

    static readonly string DefaultPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FPSMonitor", "settings.json");

    public static Settings Load(string? path = null)
    {
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(path ?? DefaultPath)) ?? new(); }
        catch { return new(); } // missing or broken file: start with defaults
    }

    public void Save(string? path = null)
    {
        path ??= DefaultPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }

    public static (int X, int Y) Place(double fx, double fy, Native.RECT area, int w, int h) =>
        (area.Left + (int)Math.Round(fx * (area.Right - area.Left - w)),
         area.Top + (int)Math.Round(fy * (area.Bottom - area.Top - h)));

    public static (double X, double Y) ToFraction(int x, int y, Native.RECT area, int w, int h) =>
        (Frac(x - area.Left, area.Right - area.Left - w), Frac(y - area.Top, area.Bottom - area.Top - h));

    static double Frac(int offset, int free) => free <= 0 ? 0 : Math.Clamp((double)offset / free, 0, 1);
}
