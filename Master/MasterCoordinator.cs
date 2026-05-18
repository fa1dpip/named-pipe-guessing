namespace Master;

internal sealed class MasterCoordinator
{
    private readonly MasterOptions _options;

    public MasterCoordinator(MasterOptions options)
    {
        _options = options;
    }

    public async Task RunAsync()
    {
        int targetNumber = Random.Shared.Next(_options.RangeMin, _options.RangeMax + 1);
        IReadOnlyList<string> agentNames = CreateAgentNames(_options.AgentCount);
        var startedProcesses = new Dictionary<string, StartedAgentProcess>(StringComparer.OrdinalIgnoreCase);
        var sessionTasks = new List<Task<AgentRunResult>>();

        Console.WriteLine($"Pipe name: {_options.PipeName}");
        Console.WriteLine($"Target number: {targetNumber}");
        Console.WriteLine($"Range: [{_options.RangeMin}, {_options.RangeMax}]");
        Console.WriteLine($"Agent count: {_options.AgentCount}");

        var starter = new AgentProcessStarter(_options);
        Console.WriteLine($"Agent launcher: {starter.LaunchTarget}");

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        try
        {
            for (int sessionIndex = 0; sessionIndex < _options.AgentCount; sessionIndex++)
            {
                var session = new AgentSession(
                    sessionIndex + 1,
                    _options.PipeName,
                    targetNumber,
                    _options.RangeMin,
                    _options.RangeMax,
                    _options.AgentCount);

                sessionTasks.Add(session.RunAsync(timeout.Token));
            }

            for (int index = 0; index < agentNames.Count; index++)
            {
                StartedAgentProcess startedAgent = starter.StartAgent(agentNames[index], index);
                startedProcesses[startedAgent.AgentName] = startedAgent;

                string affinityNote = startedAgent.AssignedCore is int core
                    ? $", CPU core {core}"
                    : string.Empty;

                Console.WriteLine($"Started agent {startedAgent.AgentName} (PID {startedAgent.Process.Id}{affinityNote}).");
            }

            string? winnerName = null;
            var results = new List<AgentRunResult>();
            var pendingTasks = new List<Task<AgentRunResult>>(sessionTasks);

            while (pendingTasks.Count > 0)
            {
                Task<AgentRunResult> completedTask = await Task.WhenAny(pendingTasks);
                pendingTasks.Remove(completedTask);

                AgentRunResult result = await completedTask;

                if (startedProcesses.TryGetValue(result.AgentName, out StartedAgentProcess? processInfo))
                {
                    result.StartedProcessId = processInfo.Process.Id;
                    result.AssignedCore = processInfo.AssignedCore;
                }

                results.Add(result);
                Console.WriteLine(result.MessageText);

                if (winnerName is null)
                {
                    winnerName = result.AgentName;
                    Console.WriteLine($"Winner: Agent {winnerName}");
                }
            }

            await WaitForAgentsToExitAsync(startedProcesses.Values);
            PrintSummary(results.OrderBy(item => item.MasterElapsedMilliseconds).ToList(), targetNumber);
        }
        finally
        {
            CleanupProcesses(startedProcesses.Values);
        }
    }

    private static IReadOnlyList<string> CreateAgentNames(int count)
    {
        if (count == 2)
        {
            return ["First", "Second"];
        }

        return Enumerable.Range(1, count)
            .Select(index => index.ToString())
            .ToArray();
    }

    private static async Task WaitForAgentsToExitAsync(IEnumerable<StartedAgentProcess> agents)
    {
        foreach (StartedAgentProcess agent in agents)
        {
            try
            {
                await agent.Process.WaitForExitAsync();
            }
            catch (InvalidOperationException)
            {
            }
        }
    }

    private static void CleanupProcesses(IEnumerable<StartedAgentProcess> agents)
    {
        foreach (StartedAgentProcess agent in agents)
        {
            try
            {
                if (!agent.Process.HasExited)
                {
                    agent.Process.Kill(entireProcessTree: true);
                }
            }
            catch (InvalidOperationException)
            {
            }
            finally
            {
                agent.Process.Dispose();
            }
        }
    }

    private static void PrintSummary(IReadOnlyList<AgentRunResult> results, int targetNumber)
    {
        Console.WriteLine();
        Console.WriteLine("Summary");
        Console.WriteLine($"Target number: {targetNumber}");

        foreach (AgentRunResult result in results)
        {
            string coreText = result.AssignedCore is int core ? core.ToString() : "not assigned";
            string pidText = result.StartedProcessId?.ToString() ?? result.ReportedProcessId?.ToString() ?? "n/a";

            Console.WriteLine(
                $"Agent {result.AgentName}: attempts={result.AttemptCount}, " +
                $"masterTime={result.MasterElapsedMilliseconds:F3} ms, " +
                $"agentTime={result.AgentElapsedMilliseconds:F3} ms, " +
                $"core={coreText}, pid={pidText}");
        }
    }
}
