using PipeGuessing.Common;

namespace Master;

internal sealed class MasterOptions
{
    public int AgentCount { get; set; } = PipeDefaults.DefaultAgentCount;
    public int RangeMin { get; set; } = PipeDefaults.DefaultRangeMin;
    public int RangeMax { get; set; } = PipeDefaults.DefaultRangeMax;
    public bool AssignCores { get; set; }
    public string PipeName { get; set; } = $"guess-pipe-{Guid.NewGuid():N}";
    public string? AgentPath { get; set; }
    public int TimeoutSeconds { get; set; } = PipeDefaults.DefaultTimeoutSeconds;
    public bool ShowHelp { get; set; }

    public static MasterOptions Parse(string[] args)
    {
        var options = new MasterOptions();

        for (int index = 0; index < args.Length; index++)
        {
            string argument = args[index];

            switch (argument)
            {
                case "--help":
                case "-h":
                    options.ShowHelp = true;
                    break;
                case "--agents":
                case "-n":
                    options.AgentCount = ParsePositiveInt(args, ref index, argument);
                    break;
                case "--min":
                    options.RangeMin = ParseInt(args, ref index, argument);
                    break;
                case "--max":
                    options.RangeMax = ParseInt(args, ref index, argument);
                    break;
                case "--assign-cores":
                    options.AssignCores = true;
                    break;
                case "--pipe":
                    options.PipeName = RequireValue(args, ref index, argument);
                    break;
                case "--agent-path":
                    options.AgentPath = RequireValue(args, ref index, argument);
                    break;
                case "--timeout-seconds":
                    options.TimeoutSeconds = ParsePositiveInt(args, ref index, argument);
                    break;
                default:
                    throw new ArgumentException($"Unknown argument '{argument}'.");
            }
        }

        if (options.RangeMin >= options.RangeMax)
        {
            throw new ArgumentException("The minimum range value must be smaller than the maximum value.");
        }

        if (options.RangeMax == int.MaxValue)
        {
            throw new ArgumentException("The maximum range value must be smaller than Int32.MaxValue.");
        }

        return options;
    }

    private static int ParsePositiveInt(string[] args, ref int index, string argumentName)
    {
        int value = ParseInt(args, ref index, argumentName);

        if (value <= 0)
        {
            throw new ArgumentException($"Argument '{argumentName}' must be a positive integer.");
        }

        return value;
    }

    private static int ParseInt(string[] args, ref int index, string argumentName)
    {
        string rawValue = RequireValue(args, ref index, argumentName);

        if (!int.TryParse(rawValue, out int parsedValue))
        {
            throw new ArgumentException($"Argument '{argumentName}' expects an integer value.");
        }

        return parsedValue;
    }

    private static string RequireValue(string[] args, ref int index, string argumentName)
    {
        if (index + 1 >= args.Length)
        {
            throw new ArgumentException($"Argument '{argumentName}' expects a value.");
        }

        index++;
        return args[index];
    }
}
