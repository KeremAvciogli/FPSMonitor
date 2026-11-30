using LibreHardwareMonitor.Hardware;

namespace FPSMonitor;

/// <summary>Reads sensors through LibreHardwareMonitor (NVIDIA, AMD, Intel). CPU temperature needs the PawnIO driver.</summary>
public sealed class HardwareSource : IDisposable
{
    public record Reading(string Hw, HardwareType Type, SensorType Kind, string Name, float? Value);

    public record Snapshot(float? CpuLoad, float? CpuTemp, float? GpuLoad, float? GpuTemp,
        float? VramUsedGb, float? VramTotalGb, float? RamUsedGb, float? RamTotalGb);

    readonly Computer pc = new() { IsCpuEnabled = true, IsGpuEnabled = true, IsMemoryEnabled = true };

    public HardwareSource() => pc.Open();

    public void Update()
    {
        foreach (var h in pc.Hardware)
        {
            h.Update();
            foreach (var sub in h.SubHardware) sub.Update();
        }
    }

    public IEnumerable<ISensor> Sensors =>
        pc.Hardware.SelectMany(h => h.Sensors.Concat(h.SubHardware.SelectMany(s => s.Sensors)));

    public Snapshot Read() => Pick(Sensors.Select(s =>
        new Reading(s.Hardware.Identifier.ToString(), s.Hardware.HardwareType, s.SensorType, s.Name, s.Value)));

    static readonly string[] CpuTempNames = ["CPU Package", "Core (Tctl/Tdie)", "Tctl/Tdie", "Core Average"];

    public static Snapshot Pick(IEnumerable<Reading> all)
    {
        var list = all.ToList();
        float? Find(Func<Reading, bool> where, params string[] names) =>
            names.Select(n => list.FirstOrDefault(r => where(r) && r.Name == n)?.Value).FirstOrDefault(v => v != null);

        bool Cpu(Reading r) => r.Type == HardwareType.Cpu;
        var cpuTemp = Find(r => Cpu(r) && r.Kind == SensorType.Temperature, CpuTempNames);

        bool IsGpu(HardwareType t) => t is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel;
        float? GpuLoadOf(string hw) => Find(r => r.Hw == hw && r.Kind == SensorType.Load, "GPU Core", "D3D 3D");
        // Busiest GPU wins; a discrete card beats the iGPU (the game runs on the dGPU).
        var gpu = list.Where(r => IsGpu(r.Type)).GroupBy(r => r.Hw)
            .OrderByDescending(g => g.First().Type != HardwareType.GpuIntel)
            .ThenByDescending(g => GpuLoadOf(g.Key) ?? -1)
            .Select(g => g.Key).FirstOrDefault();
        bool G(Reading r) => r.Hw == gpu;
        float? Gb(float? mb) => mb / 1024;

        // "/ram" is physical memory; "/vram" is LHM's virtual memory.
        bool Ram(Reading r) => r.Type == HardwareType.Memory && r.Hw == "/ram" && r.Kind == SensorType.Data;
        var ramUsed = Find(Ram, "Memory Used");

        return new Snapshot(
            Find(r => Cpu(r) && r.Kind == SensorType.Load, "CPU Total"),
            cpuTemp,
            gpu == null ? null : GpuLoadOf(gpu),
            Find(r => G(r) && r.Kind == SensorType.Temperature, "GPU Core"),
            Gb(Find(r => G(r) && r.Kind == SensorType.SmallData, "GPU Memory Used", "D3D Dedicated Memory Used", "D3D Shared Memory Used")),
            Gb(Find(r => G(r) && r.Kind == SensorType.SmallData, "GPU Memory Total", "D3D Shared Memory Total")),
            ramUsed,
            ramUsed + Find(Ram, "Memory Available"));
    }

    public void Dispose() => pc.Close();
}
