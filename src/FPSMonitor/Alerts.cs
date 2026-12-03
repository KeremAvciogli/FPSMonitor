namespace FPSMonitor;

/// <summary>
/// Warning colours (Settings.WarningColors), fixed thresholds: GPU at 85 °C or more and CPU at 90 °C or more turn red,
/// a 1% low under half the FPS turns yellow. A warning holds until the value is 2 °C (5 points of the FPS share) back,
/// so a value sitting on the edge does not flicker.
/// </summary>
public class Alerts
{
    public const float GpuHot = 85, CpuHot = 90, TempBack = 2;
    public const double LowPercent = 50, LowBack = 5; // percent of the FPS

    public bool Gpu { get; private set; }
    public bool Cpu { get; private set; }
    public bool Low { get; private set; }

    /// <summary>Called once per overlay tick with the shown FPS and 1% low (null when not measured).</summary>
    public void Update(Settings s, HardwareSource.Snapshot hw, double? fps, double? low)
    {
        bool on = s.WarningColors;
        Gpu = on && Hot(Gpu, hw.GpuTemp, GpuHot);
        Cpu = on && Hot(Cpu, hw.CpuTemp, CpuHot);
        // Multiplied out instead of dividing, so 55 of 100 is exactly the 55 % edge.
        Low = on && fps is { } f && low is { } l && l * 100 < f * (Low ? LowPercent + LowBack : LowPercent);
    }

    static bool Hot(bool was, float? temp, float hot) => temp is { } t && (was ? t > hot - TempBack : t >= hot);
}
