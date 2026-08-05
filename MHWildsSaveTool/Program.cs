using MHWildsSaveTool;
using MHWildsSaveUtils;

if (args.Length == 0)
{
    PrintUsage();
    return 1;
}

try
{
    switch (args[0].ToLowerInvariant())
    {
        case "list": return CommandList();
        case "dump": return CommandDump(args[1..]);
        case "diff": return DiffCommand.Run(args[1..]);
        case "scan": return ScanCommand.Run(args[1..]);
        case "weapons": return WeaponsCommand.Run(args[1..]);
        default:
            Console.Error.WriteLine($"Unknown command '{args[0]}'.");
            PrintUsage();
            return 1;
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    return 1;
}

static void PrintUsage()
{
    Console.WriteLine("""
        MHWildsSaveTool - Monster Hunter Wilds save data dumper and differ.

        Usage:
          MHWildsSaveTool list
              Lists the Monster Hunter Wilds save data files found in the local Steam installation.

          MHWildsSaveTool dump <output.bin> [--input <save.bin>] [--steamid <steamId64>]
              Decrypts a save data file and writes its plain payload to <output.bin>.
              When --input is omitted, the first save data file found on this machine is used.
              When --steamid is omitted, it is derived from the Steam userdata folder.

          MHWildsSaveTool diff <before.bin> <after.bin> [--delta <n>] [--context <bytes>] [--find <value>]
              Compares two dumps and reports isolated int32 increments (default delta: 1).

          MHWildsSaveTool scan <dump.bin> --values <v1,v2,...> [--width 1|2|4] [--context <bytes>]
              Searches the dump for a known sequence of values, trying several value widths and
              strides. Use it to locate a table whose in-game values you already know.
        """);
}

static int CommandList()
{
    Console.WriteLine($"Steam path: {WildsSaveLocator.SteamPath ?? "<not found>"}");

    int count = 0;

    foreach (WildsSaveDataInfo info in WildsSaveLocator.EnumerateSaveDataInfo())
    {
        count++;
        Console.WriteLine($"  account {info.SteamAccountId} (steamId64 {info.SteamId64})");
        Console.WriteLine($"    {info.SaveDataFullFilename}");
    }

    if (count == 0)
        Console.WriteLine("  no save data file found.");

    return 0;
}

static int CommandDump(string[] args)
{
    if (args.Length == 0)
    {
        Console.Error.WriteLine("dump: missing <output.bin> argument.");
        return 1;
    }

    string outputFilename = args[0];
    string? inputFilename = Args.GetOption(args, "--input");
    ulong? steamId = Args.GetOption(args, "--steamid") is string s ? ulong.Parse(s) : null;

    if (inputFilename == null)
    {
        WildsSaveDataInfo? found = WildsSaveLocator.EnumerateSaveDataInfo().Cast<WildsSaveDataInfo?>().FirstOrDefault();

        if (found == null)
        {
            Console.Error.WriteLine("dump: no save data file found on this machine, please provide --input.");
            return 1;
        }

        inputFilename = found.Value.SaveDataFullFilename;
        steamId ??= found.Value.SteamId64;
    }

    // Any file living under a Steam userdata folder tells us which account it belongs to, whichever
    // of the game's save files it is.
    steamId ??= WildsSaveLocator.GetSteamId64FromPath(inputFilename);

    if (steamId == null)
    {
        Console.Error.WriteLine(
            "dump: could not infer the Steam identifier from the input path, please provide --steamid.");
        return 1;
    }

    Console.WriteLine($"Profile   : {WildsGameProfile.Describe()}");
    Console.WriteLine($"Input     : {inputFilename}");
    Console.WriteLine($"SteamId64 : {steamId.Value}");

    bool decompress = args.Contains("--no-decompress") == false;

    byte[] plain = WildsSaveFile.Decrypt(inputFilename, steamId.Value, decompress);

    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputFilename))!);
    File.WriteAllBytes(outputFilename, plain);

    Console.WriteLine($"Output    : {Path.GetFullPath(outputFilename)} ({plain.Length:N0} bytes)");

    return 0;
}
