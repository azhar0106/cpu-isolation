using CpuIsolation.Core;

var cpuCount = Environment.ProcessorCount;
var store = new ReservedCpuSetsRegistryStore();
var helper = new ReservedCpuSetsHelper(cpuCount, store);

var currentReservedCpus = helper.GetReservedCpuSets();
Console.WriteLine("Current Reserved CPUs: " +
                  (currentReservedCpus is null ? "None" : string.Join(", ", currentReservedCpus)));

Console.WriteLine("Enter CPU indices to reserve (comma-separated), or x to clear reservation:");
var input = Console.ReadLine();
if (string.IsNullOrWhiteSpace(input))
{
    Console.WriteLine("Exiting.");
    return;
}

if (input.Trim().Equals("x", StringComparison.OrdinalIgnoreCase))
{
    helper.SetReservedCpuSets(null);
    Console.WriteLine("Cleared reserved CPUs.");
}
else
{
    var cpuIndices = input.Split(',')
        .Select(s => int.Parse(s.Trim()))
        .Where(i => i >= 0 && i < cpuCount)
        .ToArray();

    helper.SetReservedCpuSets(cpuIndices);
    Console.WriteLine("Reserved CPUs: " + string.Join(", ", cpuIndices));
}