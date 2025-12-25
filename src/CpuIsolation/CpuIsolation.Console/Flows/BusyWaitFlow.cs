namespace CpuIsolation.Console.Flows;

public static class BusyWaitFlow
{
    public static void Run()
    {
        // Busy Wait Loop
        // Input number of seconds to busy wait
        // Giving no input skips busy wait
        do
        {
            System.Console.WriteLine("Enter seconds to busy wait (or nothing to stop):");
            var busyWaitInput = System.Console.ReadLine();
            if (busyWaitInput is null || string.IsNullOrWhiteSpace(busyWaitInput))
            {
                break;
            }

            if (!int.TryParse(busyWaitInput, out int busyWaitSeconds) || busyWaitSeconds <= 0)
            {
                System.Console.WriteLine("Invalid input. Please enter a positive integer.");
                continue;
            }

            System.Console.WriteLine($"Busy waiting for {busyWaitSeconds} seconds...");
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < busyWaitSeconds * 1000)
            {
                // Busy wait
            }

            sw.Stop();
        } while (true);
    }
}