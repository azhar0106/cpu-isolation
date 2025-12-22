using System.Security.Principal;

using CpuIsolation.Core;

if (!OperatingSystem.IsWindows())
{
    Console.WriteLine("This application is only supported on Windows.");
    return;
}

if (!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
{
    Console.WriteLine("This application must be run as an administrator.");
    return;
}

var cpuCount = Environment.ProcessorCount;
var store = new ReservedCpuSetsRegistryStore();
var helper = new ReservedCpuSetsHelper(cpuCount, store);

int[]? ParseCpuIndices(string? input)
{
    if (input is null || string.IsNullOrWhiteSpace(input))
    {
        return null;
    }

    return input.Split(',')
        .Select(s => int.Parse(s.Trim()))
        .Where(i => i >= 0 && i < cpuCount)
        .ToArray();
}

var currentReservedCpus = helper.GetReservedCpuSets();
Console.WriteLine("Current Reserved CPUs: " +
                  (currentReservedCpus is null ? "None" : string.Join(", ", currentReservedCpus)));

Console.WriteLine("Enter CPU indices to reserve (comma-separated), or x to clear reservation:");
var input = Console.ReadLine();

if (input is not null && !string.IsNullOrWhiteSpace(input))
{
    if (input.Trim().Equals("x", StringComparison.OrdinalIgnoreCase))
    {
        helper.SetReservedCpuSets(null);
        Console.WriteLine("Cleared reserved CPUs.");
    }
    else
    {
        var cpuIndices = ParseCpuIndices(input);
        if (cpuIndices is not null && cpuIndices.Length > 0)
        {
            helper.SetReservedCpuSets(cpuIndices);
            Console.WriteLine("Reserved CPUs: " + string.Join(", ", cpuIndices));
        }
        else
        {
            Console.WriteLine("No valid CPU indices provided.");
        }
    }
}

// Current Thread Affinity
var threadHelper = new ThreadAffinityHelper(cpuCount);
var currentThreadCpus = threadHelper.GetAffinityOfCurrentThread();
Console.WriteLine("Current Thread CPUs: " +
                  (currentThreadCpus is null ? "None" : string.Join(", ", currentThreadCpus)));

// Set Thread Affinity
Console.WriteLine("Enter CPU indices to set for current thread (comma-separated):");
var threadInput = Console.ReadLine();
var threadCpuIndices = ParseCpuIndices(threadInput);
if (threadCpuIndices is not null && threadCpuIndices.Length > 0)
{
    threadHelper.SetAffinityOfCurrentThread(threadCpuIndices);

    var updatedThreadCpus = threadHelper.GetAffinityOfCurrentThread();
    Console.WriteLine("Current thread CPUs: " +
                      (updatedThreadCpus is null ? "None" : string.Join(", ", updatedThreadCpus)));
}
else
{
    Console.WriteLine("No valid CPU indices provided for thread.");
}

// Busy Wait Loop
// input number of seconds to busy wait
// no input skips busy wait
do
{
    Console.WriteLine("Enter seconds to busy wait (or nothing to stop):");
    var busyWaitInput = Console.ReadLine();
    if (busyWaitInput is null || string.IsNullOrWhiteSpace(busyWaitInput))
    {
        break;
    }

    if (!int.TryParse(busyWaitInput, out int busyWaitSeconds) || busyWaitSeconds <= 0)
    {
        Console.WriteLine("Invalid input. Please enter a positive integer.");
        continue;
    }

    Console.WriteLine($"Busy waiting for {busyWaitSeconds} seconds...");
    var sw = System.Diagnostics.Stopwatch.StartNew();
    while (sw.ElapsedMilliseconds < busyWaitSeconds * 1000)
    {
        // Busy wait
    }

    sw.Stop();
} while (true);