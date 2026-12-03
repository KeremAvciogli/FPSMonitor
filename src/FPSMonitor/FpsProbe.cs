using System.Diagnostics;
using System.IO;
using System.Text;

namespace FPSMonitor;

/// <summary>
/// FPSMonitor.exe --fpsprobe &lt;seconds&gt;: waits up to 2 minutes for a game that stays in front for 3 s, then reads its FPS once a second
/// and writes how often it was "--", the average FPS, the 1% low of the last 30 s and the path of a mid-run screenshot
/// to fpsprobe.txt.
/// </summary>
public static class FpsProbe
{
    public static readonly string ReportPath = Path.Combine(Settings.Dir, "fpsprobe.txt");
    static readonly string ShotPath = Path.Combine(Settings.Dir, "fpsprobe.png");
    static readonly TimeSpan GameWait = TimeSpan.FromMinutes(2), GameSteady = TimeSpan.FromSeconds(3);

    /// <returns>0 when a game was found and its FPS never showed "--", otherwise 1 (process exit code).</returns>
    public static int Run(int seconds)
    {
        Directory.CreateDirectory(Settings.Dir);
        var rows = new List<(int Pid, double T, long At)>(); // every frame row, to explain a "--"
        using var fps = new FpsSource { RowRead = (pid, t, at) => { lock (rows) rows.Add((pid, t, at)); } };
        fps.Start(FpsSource.SelfTestSession, keepAppSession: SelfTest.AppRunning()); // never the app's own session
        var game = WaitForGame(fps);
        var samples = new List<double?>();
        var times = new List<long>();
        string? shot = null;
        if (game is { } g)
            for (int i = 0; i < seconds; i++)
            {
                Thread.Sleep(1000);
                long now = Environment.TickCount64;
                samples.Add(fps.Get(g.Pid, now)?.Fps);
                times.Add(now);
                if (i == seconds / 2) shot = Screenshot(g.Hwnd);
            }
        double? low = game is { } gl ? fps.OnePercentLow(gl.Pid)?.Low : null;
        var text = new StringBuilder(Format(game?.Name, game?.Pid ?? 0, samples, shot, low));
        lock (rows)
            for (int i = 0; i < samples.Count; i++)
                if (samples[i] == null) text.Append(Arrivals(rows, game!.Value.Pid, i + 1, times[i]));
        File.WriteAllText(ReportPath, text.ToString(), Encoding.UTF8);
        return game != null && samples.All(f => f != null) ? 0 : 1;
    }

    /// <summary>
    /// Rows that arrived from 3 s before to 2 s after a "--" sample, grouped into pipe bursts (a new one after 50 ms
    /// without rows): arrival relative to the sample, all rows / the game's rows, and the game's frame clock range.
    /// </summary>
    public static string Arrivals(IReadOnlyList<(int Pid, double T, long At)> rows, int pid, int second, long at)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"{second}. sn \"--\" çevresinde satır gelişleri (örneğe göre ms: satır/oyun satırı, oyunun kare saati ms):");
        var bursts = new List<List<(int Pid, double T, long At)>>();
        foreach (var r in rows.Where(r => r.At >= at - 3000 && r.At <= at + 2000))
        {
            if (bursts.Count == 0 || r.At - bursts[^1][^1].At > 50) bursts.Add([]);
            bursts[^1].Add(r);
        }
        if (bursts.Count == 0) sb.AppendLine("  bu aralıkta satır yok");
        foreach (var b in bursts)
        {
            var game = b.Where(r => r.Pid == pid).ToList();
            var clock = game.Count > 0 ? FormattableString.Invariant($", {game.Min(r => r.T):0.0}–{game.Max(r => r.T):0.0}") : "";
            sb.AppendLine(FormattableString.Invariant($"  {b[0].At - at:+0;-0} ms: {b.Count}/{game.Count}{clock}"));
        }
        return sb.ToString();
    }

    public static string Format(string? process, int pid, IReadOnlyList<double?> samples, string? shot, double? low = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"FPSMonitor {typeof(FpsProbe).Assembly.GetName().Version?.ToString(3)} fpsprobe  {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        if (process == null) return sb.AppendLine("Süreç: 2 dk içinde önde oyun bulunamadı").ToString();
        int dashes = samples.Count(f => f == null);
        var shown = samples.OfType<double>().ToList();
        sb.AppendLine($"Süreç: {process} (pid {pid})");
        var dashSeconds = samples.Select((f, i) => (f, i + 1)).Where(x => x.f == null).Select(x => x.Item2);
        sb.AppendLine(FormattableString.Invariant(
            $"\"--\" oranı: %{(samples.Count == 0 ? 0 : 100.0 * dashes / samples.Count):0} ({dashes}/{samples.Count} sn)")
            + (dashes > 0 ? $", saniyeler: {string.Join(", ", dashSeconds)}" : ""));
        sb.AppendLine(shown.Count == 0 ? "Ortalama FPS: —" : FormattableString.Invariant($"Ortalama FPS: {shown.Average():0.0}"));
        sb.AppendLine(low is { } l ? FormattableString.Invariant($"1% low (son 30 sn): {l:0.0}") : "1% low (son 30 sn): —");
        sb.AppendLine($"Ekran görüntüsü ({samples.Count / 2 + 1}. sn): {shot ?? "alınmadı"}");
        return sb.ToString();
    }

    static (IntPtr Hwnd, int Pid, string Name)? WaitForGame(FpsSource fps)
    {
        var clock = Stopwatch.StartNew();
        int candidate = 0;
        var since = TimeSpan.Zero;
        while (clock.Elapsed < GameWait)
        {
            var (hwnd, pid) = Native.Foreground();
            string name = ProcessName(pid);
            bool game = pid != 0 && GameDetector.IsGame(name, fps.Get(pid));
            // The same game in front for GameSteady without a break, so the measurement does not start mid alt-tab.
            if (!game || pid != candidate) { candidate = game ? pid : 0; since = clock.Elapsed; }
            else if (clock.Elapsed - since >= GameSteady) return (hwnd, pid, name);
            Thread.Sleep(250);
        }
        return null;
    }

    static string ProcessName(int pid)
    {
        try { using var p = Process.GetProcessById(pid); return p.ProcessName; }
        catch { return ""; }
    }

    /// <summary>Saves the monitor the game is on as a PNG; returns its path, or why it failed.</summary>
    static string Screenshot(IntPtr hwnd)
    {
        try
        {
            var b = System.Windows.Forms.Screen.FromHandle(hwnd).Bounds;
            using var bmp = new System.Drawing.Bitmap(b.Width, b.Height);
            using (var g = System.Drawing.Graphics.FromImage(bmp)) g.CopyFromScreen(b.Location, System.Drawing.Point.Empty, b.Size);
            bmp.Save(ShotPath, System.Drawing.Imaging.ImageFormat.Png);
            return ShotPath;
        }
        catch (Exception ex) { return "alınamadı: " + ex.Message; }
    }
}
