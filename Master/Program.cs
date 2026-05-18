namespace Master;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        try
        {
            MasterOptions options = MasterOptions.Parse(args);

            if (options.ShowHelp)
            {
                PrintUsage();
                return 0;
            }

            var coordinator = new MasterCoordinator(options);
            await coordinator.RunAsync();
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Master usage:");
        Console.WriteLine("  Master.exe [--agents N] [--min X] [--max Y] [--assign-cores]");
        Console.WriteLine("             [--agent-path PATH] [--pipe NAME] [--timeout-seconds S]");
    }
}
