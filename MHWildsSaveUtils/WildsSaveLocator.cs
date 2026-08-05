using Microsoft.Win32;

namespace MHWildsSaveUtils;

/// <summary>
/// Describes a Monster Hunter Wilds save data file found on the local Steam installation.
/// </summary>
/// <param name="SteamAccountId">The 32 bits Steam account identifier (the Steam userdata folder name).</param>
/// <param name="SaveDataFullFilename">Full path to the encrypted save data file.</param>
public readonly record struct WildsSaveDataInfo(uint SteamAccountId, string SaveDataFullFilename)
{
    /// <summary>
    /// The 64 bits Steam identifier, which is the key the save data file is encrypted with.
    /// </summary>
    public ulong SteamId64 => WildsSaveLocator.SteamId64Base + SteamAccountId;
}

public static class WildsSaveLocator
{
    /// <summary>
    /// Steam application identifier of Monster Hunter Wilds.
    /// </summary>
    public const string GameId = "2246340";

    /// <summary>
    /// Base value to convert a 32 bits Steam account identifier to a 64 bits Steam identifier.
    /// </summary>
    public const ulong SteamId64Base = 76561197960265728UL;

    /// <summary>
    /// The main save data file, containing all the save slots of an account.
    /// </summary>
    public const string SaveDataFilename = "data001Slot.bin";

    public static string? SteamPath { get; } =
        (string?)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null);

    /// <summary>
    /// Enumerates the Monster Hunter Wilds save data files of every Steam account on this machine.
    /// </summary>
    public static IEnumerable<WildsSaveDataInfo> EnumerateSaveDataInfo()
    {
        if (SteamPath == null)
            yield break;

        string userDataPath = Path.Combine(SteamPath, "userdata");

        if (Directory.Exists(userDataPath) == false)
            yield break;

        foreach (string userDirectory in Directory.GetDirectories(userDataPath))
        {
            if (uint.TryParse(Path.GetFileName(userDirectory), out uint steamAccountId) == false)
                continue;

            string saveDataFullFilename = Path.GetFullPath(
                Path.Combine(userDirectory, GameId, "remote", "win64_save", SaveDataFilename));

            if (File.Exists(saveDataFullFilename) == false)
                continue;

            yield return new WildsSaveDataInfo(steamAccountId, saveDataFullFilename);
        }
    }

    /// <summary>
    /// Infers the 64 bits Steam identifier of a save data file from the account folder it lives in,
    /// which is the directory right below the Steam 'userdata' one. Returns null when the given path
    /// is not inside a Steam userdata folder.
    /// </summary>
    public static ulong? GetSteamId64FromPath(string filename)
    {
        var directory = new DirectoryInfo(Path.GetDirectoryName(Path.GetFullPath(filename))!);

        while (directory != null)
        {
            if (directory.Parent != null &&
                string.Equals(directory.Parent.Name, "userdata", StringComparison.OrdinalIgnoreCase) &&
                uint.TryParse(directory.Name, out uint steamAccountId))
            {
                return SteamId64Base + steamAccountId;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
