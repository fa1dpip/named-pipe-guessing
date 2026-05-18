namespace Agent;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        try
        {
            AgentOptions options = AgentOptions.Parse(args);

            if (options.ShowHelp)
            {
                PrintUsage();
                return 0;
            }

            var agent = new GuessingAgent(options);
            await agent.RunAsync();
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
        Console.WriteLine("Agent usage:");
        Console.WriteLine("  Agent.exe [name] [--name NAME] [--pipe NAME] [--min X] [--max Y]");
    }
}
