using LibreHardwareMonitor.Hardware;

namespace FPSMonitor;

/// <summary>Reads sensors through LibreHardwareMonitor (NVIDIA, AMD, Intel). CPU temperature needs the PawnIO driver.</summary>
public sealed class HardwareSource : IDisposable
{
    public record Reading(string Hw, HardwareType Type, SensorType Kind, string Name, float? Value);

    /// <param name="GpuId">The GPU shown on the overlay, so the next update can skip the others.</param>
    /// <param name="GpuPower">Watts of that GPU; null when it has no power sensor.</param>
    /// <param name="GpuPowerName">The sensor GpuPower came from, for the self-test.</param>
    public record Snapshot(float? CpuLoad, float? CpuTemp, float? GpuLoad, float? GpuTemp,
        float? VramUsedGb, float? VramTotalGb, float? RamUsedGb, float? RamTotalGb, string? GpuId = null, float? GpuPower = null,
        string? GpuPowerName = null);

    readonly Computer pc = new() { IsCpuEnabled = true, IsGpuEnabled = true, IsMemoryEnabled = true };
    long lastIdle, lastKernel, lastUser;
    float? cpuLoad;
    int polls;

    public HardwareSource() => pc.Open();

    /// <summary>
    /// Updating a GPU costs 20-70 ms, the CPU a few ms. So normally only the CPU, memory, the shown GPU and the
    /// hardware behind any Advanced sensor are updated; every 10th call (or with no GPU known) updates everything,
    /// so a different GPU becoming the busiest is still noticed.
    /// </summary>
    public void Update(string? gpuId, IReadOnlyCollection<string> extraSensorIds)
    {
        bool all = gpuId == null || polls++ % 10 == 0;
        foreach (var h in pc.Hardware)
        {
            string id = h.Identifier.ToString();
            bool needed = all || h.HardwareType is HardwareType.Cpu or HardwareType.Memory || id == gpuId
                          || extraSensorIds.Any(x => x.StartsWith(id + "/", StringComparison.Ordinal));
            if (!needed) continue;
            h.Update();
            foreach (var sub in h.SubHardware) sub.Update();
        }
        cpuLoad = SampleCpu();
    }

    public IEnumerable<ISensor> Sensors =>
        pc.Hardware.SelectMany(h => h.Sensors.Concat(h.SubHardware.SelectMany(s => s.Sensors)));

    /// <summary>CPU load and RAM come straight from Windows (any CPU vendor); LHM's values are only a fallback.</summary>
    public Snapshot Read()
    {
        var s = Pick(Sensors.Select(x =>
            new Reading(x.Hardware.Identifier.ToString(), x.Hardware.HardwareType, x.SensorType, x.Name, x.Value)));
        var (used, total) = Native.Memory();
        return s with { CpuLoad = cpuLoad ?? s.CpuLoad, RamUsedGb = used ?? s.RamUsedGb, RamTotalGb = total ?? s.RamTotalGb };
    }

    float? SampleCpu()
    {
        if (!Native.GetSystemTimes(out long idle, out long kernel, out long user)) return null;
        float? load = lastKernel == 0 ? null : CpuPercent(idle - lastIdle, kernel - lastKernel, user - lastUser);
        (lastIdle, lastKernel, lastUser) = (idle, kernel, user);
        return load;
    }

    /// <summary>Busy share of CPU time between two GetSystemTimes samples (kernel time includes idle time).</summary>
    public static float? CpuPercent(long idle, long kernel, long user)
    {
        long total = kernel + user;
        return total <= 0 ? null : (float)Math.Clamp(100.0 * (total - idle) / total, 0, 100);
    }

    // Intel, AMD Ryzen (Tctl/Tdie variants), then averages as a last resort.
    static readonly string[] CpuTempNames =
        ["CPU Package", "Core (Tctl/Tdie)", "Tctl/Tdie", "Core (Tdie)", "Tdie", "Core (Tctl)", "Tctl", "CPU (Tctl/Tdie)", "Core Average", "Core Max"];

    // Power sensor names in LibreHardwareMonitor 0.9.6, the whole card first, then the GPU chip alone.
    // NVIDIA: "GPU Package" is NVML's board power (its "GPU Power" / "GPU Board Power" are loads in %).
    // AMD: "GPU Package" total, "GPU Core" chip. Intel Arc: "GPU Total" card, "GPU Package" chip; Intel iGPU: "GPU Power".
    static readonly Dictionary<HardwareType, string[]> GpuPowerNames = new()
    {
        [HardwareType.GpuNvidia] = ["GPU Package"],
        [HardwareType.GpuAmd] = ["GPU Package", "GPU Core"],
        [HardwareType.GpuIntel] = ["GPU Total", "GPU Package", "GPU Power"],
    };

    public static Snapshot Pick(IEnumerable<Reading> all)
    {
        var list = all.ToList();
        Reading? FindReading(Func<Reading, bool> where, params string[] names) =>
            names.Select(n => list.FirstOrDefault(r => where(r) && r.Name == n)).FirstOrDefault(r => r?.Value != null);
        float? Find(Func<Reading, bool> where, params string[] names) => FindReading(where, names)?.Value;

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
        var gpuPower = gpu == null ? null
            : FindReading(r => G(r) && r.Kind == SensorType.Power, GpuPowerNames[list.First(G).Type]);

        // "/ram" is physical memory; "/vram" is LHM's virtual memory.
        bool Ram(Reading r) => r.Type == HardwareType.Memory && r.Hw == "/ram" && r.Kind == SensorType.Data;
        var ramUsed = Find(Ram, "Memory Used");

        return new Snapshot(
            Find(r => Cpu(r) && r.Kind == SensorType.Load, "CPU Total"),
            cpuTemp,
            gpu == null ? null : GpuLoadOf(gpu),
            Find(r => G(r) && r.Kind == SensorType.Temperature, "GPU Core", "GPU Package", "GPU Hot Spot"),
            Gb(Find(r => G(r) && r.Kind == SensorType.SmallData, "GPU Memory Used", "D3D Dedicated Memory Used", "D3D Shared Memory Used")),
            Gb(Find(r => G(r) && r.Kind == SensorType.SmallData, "GPU Memory Total", "D3D Dedicated Memory Total", "D3D Shared Memory Total")),
            ramUsed,
            ramUsed + Find(Ram, "Memory Available"),
            gpu,
            gpuPower?.Value,
            gpuPower?.Name);
    }

    public void Dispose() => pc.Close();
}
