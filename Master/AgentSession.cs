using System.Diagnostics;
using System.IO.Pipes;
using PipeGuessing.Common;

namespace Master;

internal sealed class AgentSession
{
    private readonly int _sessionNumber;
    private readonly string _pipeName;
    private readonly int _targetNumber;
    private readonly int _rangeMin;
    private readonly int _rangeMax;
    private readonly int _maxServerInstances;

    public AgentSession(int sessionNumber, string pipeName, int targetNumber, int rangeMin, int rangeMax, int maxServerInstances)
    {
        _sessionNumber = sessionNumber;
        _pipeName = pipeName;
        _targetNumber = targetNumber;
        _rangeMin = rangeMin;
        _rangeMax = rangeMax;
        _maxServerInstances = maxServerInstances;
    }

    public async Task<AgentRunResult> RunAsync(CancellationToken cancellationToken)
    {
        using var server = new NamedPipeServerStream(
            _pipeName,
            PipeDirection.InOut,
            _maxServerInstances,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous);

        await server.WaitForConnectionAsync(cancellationToken);

        using var connection = new PipeConnection(server);
        PipeEnvelope readyMessage = await connection.ReceiveAsync(cancellationToken);

        if (readyMessage.Type != PipeMessageType.Ready || string.IsNullOrWhiteSpace(readyMessage.AgentName))
        {
            throw new InvalidDataException($"Session {_sessionNumber} received an invalid ready message.");
        }

        var timer = Stopwatch.StartNew();

        await connection.SendAsync(
            new PipeEnvelope
            {
                Type = PipeMessageType.StartGuessing,
                TargetNumber = _targetNumber,
                RangeMin = _rangeMin,
                RangeMax = _rangeMax,
                MessageText = $"Guess the number {_targetNumber}."
            },
            cancellationToken);

        PipeEnvelope resultMessage = await connection.ReceiveAsync(cancellationToken);
        timer.Stop();

        if (resultMessage.Type != PipeMessageType.GuessResult)
        {
            throw new InvalidDataException($"Session {_sessionNumber} did not receive a result message.");
        }

        if (resultMessage.Guess != _targetNumber)
        {
            throw new InvalidDataException(
                $"Agent {readyMessage.AgentName} reported {resultMessage.Guess}, but the target number is {_targetNumber}.");
        }

        return new AgentRunResult
        {
            AgentName = readyMessage.AgentName,
            MessageText = resultMessage.MessageText ?? $"Agent {readyMessage.AgentName} guessed the number {_targetNumber}.",
            GuessedNumber = resultMessage.Guess.Value,
            AttemptCount = resultMessage.AttemptCount ?? 0,
            AgentElapsedMilliseconds = resultMessage.ElapsedMilliseconds ?? 0,
            MasterElapsedMilliseconds = timer.Elapsed.TotalMilliseconds,
            ReportedProcessId = resultMessage.ProcessId ?? readyMessage.ProcessId,
            SessionNumber = _sessionNumber
        };
    }
}
