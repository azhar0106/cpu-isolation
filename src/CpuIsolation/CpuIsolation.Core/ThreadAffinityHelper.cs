using System.Runtime.InteropServices;

namespace CpuIsolation.Core;

public class ThreadAffinityHelper
{
    public int CpuCount { get; }

    public ThreadAffinityHelper(int cpuCount)
    {
        CpuCount = cpuCount;
    }

    public int[]? GetAffinityOfCurrentThread()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("This method is only supported on Windows.");
        }

        var threadInfo = new InteropMethods.THREAD_BASIC_INFORMATION();
        uint returnLength;

        int status = InteropMethods.NtQueryInformationThread(
            InteropMethods.GetCurrentThread(),
            InteropMethods.THREADINFOCLASS.ThreadBasicInformation,
            ref threadInfo,
            (uint)Marshal.SizeOf<InteropMethods.THREAD_BASIC_INFORMATION>(),
            out returnLength);

        if (status != 0)
        {
            throw new InvalidOperationException($"Failed to query thread information. NTSTATUS: {status}");
        }

        ulong affinity = threadInfo.AffinityMask.ToUInt64();
        var assignedCpus = new List<int>();
        for (int i = 0; i < CpuCount; i++)
        {
            if ((affinity & (1UL << i)) != 0)
            {
                assignedCpus.Add(i);
            }
        }

        return assignedCpus.Count == 0 ? null : assignedCpus.ToArray();
    }

    public void SetAffinityOfCurrentThread(int[] cpus)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("This method is only supported on Windows.");
        }

        ulong affinity = 0;
        foreach (var cpu in cpus)
        {
            affinity |= 1UL << cpu;
        }

        var previousAffinity = InteropMethods.SetThreadAffinityMask(
            InteropMethods.GetCurrentThread(),
            new UIntPtr(affinity));

        if (previousAffinity == UIntPtr.Zero)
        {
            uint errorCode = InteropMethods.GetLastError();
            throw new InvalidOperationException($"Failed to set thread affinity. Error code: {errorCode}");
        }
    }

    public void ClearAffinityOfCurrentThread()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("This method is only supported on Windows.");
        }

        ulong fullAffinity = (1UL << CpuCount) - 1;

        var previousAffinity = InteropMethods.SetThreadAffinityMask(
            InteropMethods.GetCurrentThread(),
            new UIntPtr(fullAffinity));

        if (previousAffinity == UIntPtr.Zero)
        {
            uint errorCode = InteropMethods.GetLastError();
            throw new InvalidOperationException($"Failed to clear thread affinity. Error code: {errorCode}");
        }
    }
}