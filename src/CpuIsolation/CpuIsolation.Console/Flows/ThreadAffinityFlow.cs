using CpuIsolation.Core;

namespace CpuIsolation.Console.Flows;

public static class ThreadAffinityFlow
{
    public static void Run()
    {
        var cpuCount = Environment.ProcessorCount;

        // Current Thread Affinity
        var threadHelper = new ThreadAffinityHelper(cpuCount);
        var currentThreadCpus = threadHelper.GetAffinityOfCurrentThread();
        System.Console.WriteLine("Current Thread CPUs: " +
                                 (currentThreadCpus is null ? "None" : string.Join(", ", currentThreadCpus)));

        // Set Thread Affinity
        System.Console.WriteLine("Enter CPU indices to set for current thread (comma-separated):");
        var threadInput = System.Console.ReadLine();
        var threadCpuIndices = Helpers.ParseCpuIndices(threadInput);
        if (threadCpuIndices is not null && threadCpuIndices.Length > 0)
        {
            threadHelper.SetAffinityOfCurrentThread(threadCpuIndices);

            var updatedThreadCpus = threadHelper.GetAffinityOfCurrentThread();
            System.Console.WriteLine("Current thread CPUs: " +
                                     (updatedThreadCpus is null ? "None" : string.Join(", ", updatedThreadCpus)));
        }
        else
        {
            System.Console.WriteLine("No valid CPU indices provided for thread.");
        }
    }
}