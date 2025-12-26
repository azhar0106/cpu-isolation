using CpuIsolation.Core;

namespace CpuIsolation.Console.Flows;

public static class ProbeCpuFlow
{
    public static async Task Run()
    {
        System.Console.Write("Enter CPU to Probe: ");
        var cpuInput = System.Console.ReadLine();
        if (cpuInput is null || !int.TryParse(cpuInput.Trim(), out var cpu))
        {
            System.Console.WriteLine("Invalid input.");
            return;
        }

        System.Console.Write("Enter probe duration (in ms): ");
        var durationInput = System.Console.ReadLine();
        if (durationInput is null ||
            !int.TryParse(durationInput.Trim(), out var durationMs) ||
            durationMs <= 0)
        {
            System.Console.WriteLine("Invalid input.");
            return;
        }

        var processes = await CpuProbe.GetProcessesOnCpu(cpu, TimeSpan.FromMilliseconds(durationMs));
        var processDetails = CpuProbe.GetProcessInfo(processes);
        System.Console.WriteLine($"Processes on CPU {cpu:D2} during {durationMs} ms:");
        foreach (var process in processDetails)
        {
            System.Console.WriteLine($"{process.ProcessId,10} = {process.ProcessName}: {process.ProcessLocation}");
        }
    }
}