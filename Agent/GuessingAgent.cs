using System.Diagnostics;
using System.IO.Pipes;
using PipeGuessing.Common;

namespace Agent;

internal sealed class GuessingAgent
{
    private readonly AgentOptions _options;

    public GuessingAgent(AgentOptions options)
    {
        _options = options;
    }

    public async Task RunAsync()
    {
        Console.WriteLine($"Agent {_options.Name} is connecting to pipe '{_options.PipeName}'.");

        using var client = new NamedPipeClientStream(
            ".",
            _options.PipeName,
            PipeDirection.InOut,
            PipeOptions.Asynchronous);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(PipeDefaults.DefaultTimeoutSeconds));
        await client.ConnectAsync(timeout.Token);
        Console.WriteLine($"Agent {_options.Name} connected.");

        using var connection = new PipeConnection(client);

        await connection.SendAsync(
            new PipeEnvelope
            {
                Type = PipeMessageType.Ready,
                AgentName = _options.Name,
                ProcessId = Environment.ProcessId,
                MessageText = $"Agent {_options.Name} is ready."
            },
            timeout.Token);
        Console.WriteLine($"Agent {_options.Name} sent the ready message.");

        PipeEnvelope startMessage = await connection.ReceiveAsync(timeout.Token);

        if (startMessage.Type != PipeMessageType.StartGuessing || startMessage.TargetNumber is null)
        {
            throw new InvalidDataException("The master did not send a valid start message.");
        }

        Console.WriteLine($"Agent {_options.Name} received the target number.");

        int targetNumber = startMessage.TargetNumber.Value;
        int rangeMin = startMessage.RangeMin ?? _options.RangeMin;
        int rangeMax = startMessage.RangeMax ?? _options.RangeMax;

        var random = new Random(Guid.NewGuid().GetHashCode());
        var timer = Stopwatch.StartNew();
        int attempts = 0;
        int guess;

        do
        {
            guess = random.Next(rangeMin, rangeMax + 1);
            attempts++;
        }
        while (guess != targetNumber);

        timer.Stop();

        string resultText = $"Agent {_options.Name} guessed the number {targetNumber}.";

        await connection.SendAsync(
            new PipeEnvelope
            {
                Type = PipeMessageType.GuessResult,
                AgentName = _options.Name,
                ProcessId = Environment.ProcessId,
                Guess = guess,
                AttemptCount = attempts,
                ElapsedMilliseconds = timer.Elapsed.TotalMilliseconds,
                MessageText = resultText
            },
            timeout.Token);

        Console.WriteLine(resultText);
    }
}
