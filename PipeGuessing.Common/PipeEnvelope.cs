namespace PipeGuessing.Common;

public sealed class PipeEnvelope
{
    public PipeMessageType Type { get; init; }
    public string? AgentName { get; init; }
    public int? ProcessId { get; init; }
    public int? TargetNumber { get; init; }
    public int? Guess { get; init; }
    public int? AttemptCount { get; init; }
    public int? RangeMin { get; init; }
    public int? RangeMax { get; init; }
    public double? ElapsedMilliseconds { get; init; }
    public string? MessageText { get; init; }
    public DateTimeOffset TimestampUtc { get; init; } = DateTimeOffset.UtcNow;
}
