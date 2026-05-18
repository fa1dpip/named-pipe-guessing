using System.ComponentModel;
using System.Diagnostics;

namespace Master;

internal sealed class AgentProcessStarter
{
    private readonly MasterOptions _options;
    private readonly string _launchTarget;
    private readonly bool _useDotnetHost;

    public AgentProcessStarter(MasterOptions options)
    {
        _options = options;
        (_launchTarget, _useDotnetHost) = ResolveLaunchTarget(options.AgentPath);
    }

    public string LaunchTarget => _launchTarget;

    public StartedAgentProcess StartAgent(string agentName, int index)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _useDotnetHost ? "dotnet" : _launchTarget,
            WorkingDirectory = Path.GetDirectoryName(_launchTarget) ?? AppContext.BaseDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        if (_useDotnetHost)
        {
            startInfo.ArgumentList.Add(_launchTarget);
        }

        startInfo.ArgumentList.Add("--name");
        startInfo.ArgumentList.Add(agentName);
        startInfo.ArgumentList.Add("--pipe");
        startInfo.ArgumentList.Add(_options.PipeName);
        startInfo.ArgumentList.Add("--min");
        startInfo.ArgumentList.Add(_options.RangeMin.ToString());
        startInfo.ArgumentList.Add("--max");
        startInfo.ArgumentList.Add(_options.RangeMax.ToString());

        Process? process = Process.Start(startInfo);

        if (process is null)
        {
            throw new InvalidOperationException($"Unable to start agent '{agentName}'.");
        }

        process.OutputDataReceived += (_, eventArgs) =>
        {
            if (!string.IsNullOrWhiteSpace(eventArgs.Data))
            {
                Console.WriteLine($"[{agentName}] {eventArgs.Data}");
            }
        };

        process.ErrorDataReceived += (_, eventArgs) =>
        {
            if (!string.IsNullOrWhiteSpace(eventArgs.Data))
            {
                Console.WriteLine($"[{agentName}][stderr] {eventArgs.Data}");
            }
        };

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        int? assignedCore = TryAssignCore(process, index);

        return new StartedAgentProcess
        {
            AgentName = agentName,
            Process = process,
            LaunchTarget = _launchTarget,
            AssignedCore = assignedCore
        };
    }

    private int? TryAssignCore(Process process, int index)
    {
        if (!_options.AssignCores)
        {
            return null;
        }

        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux())
        {
            return null;
        }

        int usableCoreCount = Math.Min(Environment.ProcessorCount, Math.Max(1, (IntPtr.Size * 8) - 1));
        int coreIndex = index % usableCoreCount;

        try
        {
            process.ProcessorAffinity = (IntPtr)(1L << coreIndex);
            return coreIndex;
        }
        catch (Exception exception) when (
            exception is InvalidOperationException ||
            exception is PlatformNotSupportedException ||
            exception is Win32Exception)
        {
            Console.WriteLine($"Could not assign agent {process.Id} to CPU core {coreIndex}: {exception.Message}");
            return null;
        }
    }

    private static (string launchTarget, bool useDotnetHost) ResolveLaunchTarget(string? configuredPath)
    {
        IEnumerable<string> candidates = configuredPath is not null
            ? [Path.GetFullPath(configuredPath)]
            : GetDefaultCandidates();

        foreach (string candidate in candidates)
        {
            if (!File.Exists(candidate))
            {
                continue;
            }

            bool useDotnetHost = string.Equals(
                Path.GetExtension(candidate),
                ".dll",
                StringComparison.OrdinalIgnoreCase);

            return (candidate, useDotnetHost);
        }

        throw new FileNotFoundException(
            "Agent executable was not found. Build the Agent project first or pass --agent-path.");
    }

    private static IEnumerable<string> GetDefaultCandidates()
    {
        string baseDirectory = AppContext.BaseDirectory;

        yield return Path.Combine(baseDirectory, "Agent.exe");
        yield return Path.Combine(baseDirectory, "Agent.dll");
        yield return Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "..", "Agent", "bin", "Debug", "net8.0", "Agent.exe"));
        yield return Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "..", "Agent", "bin", "Debug", "net8.0", "Agent.dll"));
        yield return Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "..", "Agent", "bin", "Release", "net8.0", "Agent.exe"));
        yield return Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "..", "Agent", "bin", "Release", "net8.0", "Agent.dll"));
    }
}
