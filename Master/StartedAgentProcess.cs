using System.Diagnostics;

namespace Master;

internal sealed class StartedAgentProcess
{
    public required string AgentName { get; init; }
    public required Process Process { get; init; }
    public required string LaunchTarget { get; init; }
    public int? AssignedCore { get; init; }
}
