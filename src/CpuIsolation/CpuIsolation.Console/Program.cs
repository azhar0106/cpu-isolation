using CpuIsolation.Console.Flows;

if (!OperatingSystem.IsWindows())
{
    Console.WriteLine("This application is only supported on Windows.");
    return;
}

Console.WriteLine("CPU Isolation Console Application");
while (true)
{
    Console.WriteLine("1. Manage Reserved CPU Sets");
    Console.WriteLine("2. Manage Thread Affinity");
    Console.WriteLine("3. Busy Wait Loop");
    Console.WriteLine("4. Probe CPU");
    Console.WriteLine("x. Exit");
    Console.Write("Select an option: ");

    try
    {
        var userInput = Console.ReadLine();
        if (userInput is null || string.IsNullOrWhiteSpace(userInput))
        {
            Console.WriteLine("Please select a valid option.");
            continue;
        }

        userInput = userInput.Trim();

        if (userInput.Equals("1", StringComparison.OrdinalIgnoreCase))
        {
            ReservedCpuFlow.Run();
        }
        else if (userInput.Equals("2", StringComparison.OrdinalIgnoreCase))
        {
            ThreadAffinityFlow.Run();
        }
        else if (userInput.Equals("3", StringComparison.OrdinalIgnoreCase))
        {
            BusyWaitFlow.Run();
        }
        else if (userInput.Equals("4", StringComparison.OrdinalIgnoreCase))
        {
            await ProbeCpuFlow.Run();
        }
        else if (userInput.Equals("x", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Exiting...");
            break;
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"An error occurred: {ex.Message}");
    }
}