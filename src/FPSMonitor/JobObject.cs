using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace FPSMonitor;

/// <summary>
/// Windows Job Object with KILL_ON_JOB_CLOSE: when its last handle closes (also when FPSMonitor crashes
/// or is killed), Windows ends every process in it.
/// </summary>
public sealed class JobObject : IDisposable
{
    const int JobObjectExtendedLimitInformation = 9;
    const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x2000;

    [StructLayout(LayoutKind.Sequential)]
    struct BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSetSize, MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass, SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct EXTENDED_LIMIT_INFORMATION
    {
        public BASIC_LIMIT_INFORMATION Basic;
        public ulong ReadOps, WriteOps, OtherOps, ReadBytes, WriteBytes, OtherBytes; // IO_COUNTERS
        public nuint ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern SafeFileHandle CreateJobObject(IntPtr attributes, string? name);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool SetInformationJobObject(SafeFileHandle job, int infoClass, ref EXTENDED_LIMIT_INFORMATION info, int size);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool AssignProcessToJobObject(SafeFileHandle job, SafeProcessHandle process);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool IsProcessInJob(SafeProcessHandle process, SafeFileHandle job, out bool result);

    readonly SafeFileHandle handle;

    /// <exception cref="Win32Exception">The job could not be created or configured.</exception>
    public JobObject()
    {
        handle = CreateJobObject(IntPtr.Zero, null);
        if (handle.IsInvalid) throw new Win32Exception();
        var info = new EXTENDED_LIMIT_INFORMATION { Basic = { LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE } };
        if (!SetInformationJobObject(handle, JobObjectExtendedLimitInformation, ref info, Marshal.SizeOf<EXTENDED_LIMIT_INFORMATION>()))
        {
            var ex = new Win32Exception();
            handle.Dispose();
            throw ex;
        }
    }

    /// <exception cref="Win32Exception">Windows refused the assignment.</exception>
    public void Assign(Process process)
    {
        if (!AssignProcessToJobObject(handle, process.SafeHandle)) throw new Win32Exception();
    }

    public bool Contains(Process process) => IsProcessInJob(process.SafeHandle, handle, out bool inJob) && inJob;

    /// <summary>Closes the job, which ends every process still in it.</summary>
    public void Dispose() => handle.Dispose();
}
