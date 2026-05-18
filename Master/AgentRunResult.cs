namespace Master;

internal sealed class AgentRunResult
{
    public required string AgentName { get; init; }
    public required string MessageText { get; init; }
    public int GuessedNumber { get; init; }
    public int AttemptCount { get; init; }
    public double AgentElapsedMilliseconds { get; init; }
    public double MasterElapsedMilliseconds { get; init; }
    public int? ReportedProcessId { get; init; }
    public int SessionNumber { get; init; }
    public int? AssignedCore { get; set; }
    public int? StartedProcessId { get; set; }
}
