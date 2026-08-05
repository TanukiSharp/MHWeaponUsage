using System.Reflection;
using MandarinJuiceCore.GameProfile;
using MandarinJuiceCore.GamingPlatformsFactory;
using MandarinJuiceCore.Infrastructure;
using Mi5hmasH.GameProfile;

namespace MHWildsSaveUtils;

/// <summary>
/// Gives access to the official MandarinJuice game profile of Monster Hunter Wilds, which holds
/// the Mandarin seed and the platform settings needed to decrypt the save data files.
/// </summary>
public static class WildsGameProfile
{
    private const string ResourceName = "MHWildsSaveUtils.GameProfiles.Monster Hunter Wilds v1.bin";

    private static readonly Lazy<MandarinGameProfile> profile = new(Load, isThreadSafe: true);

    public static MandarinGameProfile Instance => profile.Value;

    private static MandarinGameProfile Load()
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded game profile '{ResourceName}' is missing.");

        using var reader = new StreamReader(stream);
        string content = reader.ReadToEnd();

        var manager = new GameProfileManager<MandarinGameProfile>();
        manager.SetEncryptor(Keychain.GpMagic);
        manager.Load(content, "Monster Hunter Wilds");

        return manager.GameProfile;
    }

    /// <summary>
    /// Turns a plain Steam identifier into the value the Mandarin cipher actually keys on, which
    /// depends on the obfuscation variant declared by the game profile.
    /// </summary>
    public static ulong ParseUserId(ulong steamId64)
    {
        MandarinGameProfile gameProfile = Instance;

        IGamingPlatform platform = GamingPlatformRegistry.GetGamingPlatform(gameProfile.Platform);
        platform.AppId = gameProfile.AppId ?? WildsSaveLocator.GameId;
        platform.ParseVariant = gameProfile.ParseVariant;

        return platform.ParseUserId(steamId64);
    }

    /// <summary>
    /// Describes the loaded game profile, for diagnostic purposes.
    /// </summary>
    public static string Describe()
    {
        MandarinGameProfile gameProfile = Instance;

        return $"{gameProfile.GameTitle} (appId {gameProfile.AppId}, platform {gameProfile.Platform}, " +
            $"seed 0x{gameProfile.MandarinSeed:X16}, parse variant {gameProfile.ParseVariant}, " +
            $"flavor {gameProfile.MandarinFileFlavor})";
    }
}
