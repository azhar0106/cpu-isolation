using CpuIsolation.Core;

namespace CpuIsolation.Console.Flows;

public static class ReservedCpuFlow
{
    public static void Run()
    {
        var cpuCount = Environment.ProcessorCount;
        var store = new ReservedCpuSetsRegistryStore();
        var helper = new ReservedCpuSetsHelper(cpuCount, store);

        var currentReservedCpus = helper.GetReservedCpuSets();
        System.Console.WriteLine("Current Reserved CPUs: " +
                                 (currentReservedCpus is null ? "None" : string.Join(", ", currentReservedCpus)));

        System.Console.Write("Enter CPU indices to reserve (comma-separated), or x to clear reservation:");
        var input = System.Console.ReadLine();

        if (input is null || string.IsNullOrWhiteSpace(input))
        {
            System.Console.WriteLine("Invalid input.");
            return;
        }

        if (input.Trim().Equals("x", StringComparison.OrdinalIgnoreCase))
        {
            helper.SetReservedCpuSets(null);
            System.Console.WriteLine("Cleared reserved CPUs.");
        }
        else
        {
            var cpuIndices = Helpers.ParseCpuIndices(input);
            if (cpuIndices is not null && cpuIndices.Length > 0)
            {
                helper.SetReservedCpuSets(cpuIndices);
                System.Console.WriteLine("Reserved CPUs: " + string.Join(", ", cpuIndices));
            }
            else
            {
                System.Console.WriteLine("No valid CPU indices provided.");
            }
        }
    }
}