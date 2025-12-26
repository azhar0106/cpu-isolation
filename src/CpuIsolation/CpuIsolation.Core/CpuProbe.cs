using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Session;

namespace CpuIsolation.Core;

public record ProcessDetail(int ProcessId, string ProcessName, string ProcessLocation);

public static class CpuProbe
{
    private record struct Data(int Cpu, int ProcessId);

    public static async Task<List<int>> GetProcessesOnCpu(int cpu, TimeSpan duration)
    {
        if (!AdminHelper.IsRunningAsAdministrator())
        {
            throw new InvalidOperationException("CpuProbe requires administrator privileges to run.");
        }

        var cpuContextSwitchData = new List<Data>();
        var threadStartData = new List<Data>();

        using var session = new TraceEventSession("CpuTraceSession");
        var tracerTask = Task.Run(async () =>
        {
            // ReSharper disable once AccessToDisposedClosure
            await StartTracing(session, cpuContextSwitchData, threadStartData);
        });
        var timeoutTask = Task.Delay(duration);

        await Task.WhenAny(tracerTask, timeoutTask);
        session.Stop();
        await tracerTask;

        var processIds = cpuContextSwitchData.Concat(threadStartData)
            .Where(d => d.Cpu == cpu)
            .Select(d => d.ProcessId)
            .Distinct()
            .ToList();

        return processIds;
    }

    private static async Task StartTracing(TraceEventSession session,
        List<Data> cpuContextSwitchData, List<Data> threadStartData)
    {
        session.EnableKernelProvider(KernelTraceEventParser.Keywords.ContextSwitch);

        session.Source.Kernel.ThreadCSwitch += data =>
        {
            int newProcessId = data.NewProcessID;
            int oldProcessId = data.OldProcessID;
            int cpu = data.ProcessorNumber;


            cpuContextSwitchData.Add(new Data(cpu, newProcessId));
            cpuContextSwitchData.Add(new Data(cpu, oldProcessId));
        };

        session.Source.Kernel.ThreadStart += data =>
        {
            int processId = data.ProcessID;
            int cpu = data.ProcessorNumber;

            threadStartData.Add(new Data(cpu, processId));
        };

        session.Source.Process();

        await Task.CompletedTask;
    }

    public static List<ProcessDetail> GetProcessInfo(List<int> processIds)
    {
        var result = new List<ProcessDetail>();
        foreach (var pid in processIds.Order())
        {
            result.Add(GetProcessInfo(pid));
        }

        return result;
    }

    private static ProcessDetail GetProcessInfo(int processId)
    {
        try
        {
            var process = System.Diagnostics.Process.GetProcessById(processId);
            return new(processId, process.ProcessName, process.MainModule?.FileName ?? "Unknown");
        }
        catch
        {
            return new(processId, "Unknown", "Unknown");
        }
    }
}