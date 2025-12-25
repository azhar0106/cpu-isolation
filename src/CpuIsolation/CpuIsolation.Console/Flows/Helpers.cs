namespace CpuIsolation.Console.Flows;

public static class Helpers
{
    public static int[]? ParseCpuIndices(string? input)
    {
        if (input is null || string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var cpuCount = Environment.ProcessorCount;
        return input.Split(',')
            .Select(s => int.Parse(s.Trim()))
            .Where(i => i >= 0 && i < cpuCount)
            .ToArray();
    }
}