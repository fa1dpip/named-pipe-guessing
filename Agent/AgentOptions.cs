using PipeGuessing.Common;

namespace Agent;

internal sealed class AgentOptions
{
    public string Name { get; set; } = "Anonymous";
    public string PipeName { get; set; } = "guess-pipe";
    public int RangeMin { get; set; } = PipeDefaults.DefaultRangeMin;
    public int RangeMax { get; set; } = PipeDefaults.DefaultRangeMax;
    public bool ShowHelp { get; set; }

    public static AgentOptions Parse(string[] args)
    {
        var options = new AgentOptions();
        bool positionalNameConsumed = false;

        for (int index = 0; index < args.Length; index++)
        {
            string argument = args[index];

            if (!argument.StartsWith('-') && !positionalNameConsumed)
            {
                options.Name = argument;
                positionalNameConsumed = true;
                continue;
            }

            switch (argument)
            {
                case "--help":
                case "-h":
                    options.ShowHelp = true;
                    break;
                case "--name":
                    options.Name = RequireValue(args, ref index, argument);
                    break;
                case "--pipe":
                    options.PipeName = RequireValue(args, ref index, argument);
                    break;
                case "--min":
                    options.RangeMin = ParseInt(args, ref index, argument);
                    break;
                case "--max":
                    options.RangeMax = ParseInt(args, ref index, argument);
                    break;
                default:
                    throw new ArgumentException($"Unknown argument '{argument}'.");
            }
        }

        if (string.IsNullOrWhiteSpace(options.Name))
        {
            throw new ArgumentException("Agent name must not be empty.");
        }

        if (options.RangeMin >= options.RangeMax)
        {
            throw new ArgumentException("The minimum range value must be smaller than the maximum value.");
        }

        return options;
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
