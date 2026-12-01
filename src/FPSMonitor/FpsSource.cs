using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace FPSMonitor;

/// <summary>Runs PresentMon (ETW, no injection) and keeps the last second of frame times per process.</summary>
public sealed class FpsSource : IDisposable
{
    const long WindowMs = 500; // short window: FPS reacts within half a second
    readonly Dictionary<int, Queue<(long T, double Ms)>> frames = [];
    int pidCol = -1, msCol = -1;
    Process? proc;
    JobObject? job; // created on the first start, open for this source's life (the app's life)

    /// <summary>Starts PresentMon if it never started or died (e.g. its ETW session was stopped by another tool).</summary>
    public void EnsureRunning()
    {
        if (proc is { HasExited: false }) return;
        proc?.Dispose();
        proc = null;
        Start();
    }

    /// <summary>For diagnostics: PresentMon printed its CSV header / how many frame rows were parsed.</summary>
    public bool HeaderSeen => msCol >= 0;
    public int FrameRows => frameRows;
    int frameRows;

    /// <param name="session">ETW session name; the self-test uses its own so it never stops a running app's session.</param>
    public void Start(string session = "FPSMonitor")
    {
        var exe = Path.Combine(AppContext.BaseDirectory, "Assets", "PresentMon.exe");
        var p = new Process
        {
            StartInfo = new ProcessStartInfo(exe,
                $"--output_stdout --stop_existing_session --session_name {session} --no_console_stats --no_track_input --no_track_gpu")
            { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true },
        };
        p.OutputDataReceived += (_, e) => { if (e.Data != null) OnLine(e.Data, Environment.TickCount64); };
        pidCol = msCol = -1; // a new process prints its header again
        p.Start();           // throws if the exe is missing or blocked; proc stays null so EnsureRunning retries
        proc = p;
        try { (job ??= new JobObject()).Assign(p); }
        catch (Exception ex) { Log.Error(ex, "PresentMon Job Object"); } // PresentMon still works, it just may outlive a crash
        p.BeginOutputReadLine();
    }

    /// <summary>For diagnostics: the running PresentMon is in the job, so it ends when FPSMonitor ends.</summary>
    public bool InJob => job != null && proc != null && job.Contains(proc);

    public void OnLine(string line, long now)
    {
        var cols = line.Split(',');
        if (msCol < 0)
        {
            pidCol = Array.FindIndex(cols, c => c.Equals("ProcessID", StringComparison.OrdinalIgnoreCase));
            msCol = Array.FindIndex(cols, c => c.Equals("MsBetweenPresents", StringComparison.OrdinalIgnoreCase));
            if (pidCol < 0) msCol = -1; // need both columns
            return;
        }
        if (cols.Length <= Math.Max(pidCol, msCol)
            || !int.TryParse(cols[pidCol], out int pid)
            || !double.TryParse(cols[msCol], NumberStyles.Float, CultureInfo.InvariantCulture, out double ms)
            || ms <= 0) return;

        lock (frames)
        {
            if (!frames.TryGetValue(pid, out var q)) frames[pid] = q = new();
            q.Enqueue((now, ms));
            Trim(q, now);
            frameRows++;
        }
    }

    /// <summary>Average FPS and frame time over the last half second, or null if the process presented nothing.</summary>
    public (double Fps, double Ms)? Get(int pid, long now)
    {
        lock (frames)
        {
            // Drop processes that stopped drawing so the map does not grow over days of uptime.
            foreach (var (key, queue) in frames.ToList())
            {
                Trim(queue, now);
                if (queue.Count == 0) frames.Remove(key);
            }
            if (!frames.TryGetValue(pid, out var q)) return null;
            double avg = q.Average(f => f.Ms);
            return (1000 / avg, avg);
        }
    }

    public int TrackedProcesses { get { lock (frames) return frames.Count; } }

    public (double Fps, double Ms)? Get(int pid) => Get(pid, Environment.TickCount64);

    static void Trim(Queue<(long T, double Ms)> q, long now)
    {
        while (q.Count > 0 && now - q.Peek().T > WindowMs) q.Dequeue();
    }

    // PresentMon is in a KILL_ON_JOB_CLOSE job, so Windows ends it even if FPSMonitor crashes or is killed.
    // If the assignment failed (logged), a crash still leaves it running until the next start's --stop_existing_session.
    public void Dispose()
    {
        try { if (proc is { HasExited: false }) proc.Kill(); } catch { }
        proc?.Dispose();
        job?.Dispose();
    }
}
