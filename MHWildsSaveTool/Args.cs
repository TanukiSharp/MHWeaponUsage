namespace MHWildsSaveTool;

internal static class Args
{
    /// <summary>
    /// Returns the value following the given option name, or null when the option is absent.
    /// </summary>
    public static string? GetOption(string[] args, string name)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        }

        return null;
    }
}
