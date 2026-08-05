using System.Buffers.Binary;
using MandarinJuiceCore.Helpers;
using MandarinJuiceCore.Models.DSSS.Mandarin;

namespace MHWildsSaveUtils;

/// <summary>
/// Decrypts (and decompresses) Monster Hunter Wilds save data files.
/// </summary>
/// <remarks>
/// The actual "Mandarin" cipher used by the RE Engine is provided by the MandarinJuice library
/// (https://github.com/mi5hmash/MandarinJuice, MIT), referenced as a git submodule.
/// </remarks>
public static class WildsSaveFile
{
    /// <summary>
    /// Reads a Mandarin-encrypted save file and returns its plain, decompressed payload.
    /// </summary>
    /// <param name="filename">Full path to the encrypted save data file.</param>
    /// <param name="steamId64">The 64 bits Steam identifier the file was signed with.</param>
    public static byte[] Decrypt(string filename, ulong steamId64, bool decompress = true)
        => Decrypt(File.ReadAllBytes(filename), steamId64, decompress);

    /// <summary>
    /// Decrypts an in-memory Mandarin-encrypted save data buffer and returns its plain, decompressed payload.
    /// </summary>
    /// <param name="encryptedContent">The raw content of the encrypted save data file.</param>
    /// <param name="steamId64">The 64 bits Steam identifier the file was signed with.</param>
    public static byte[] Decrypt(ReadOnlySpan<byte> encryptedContent, ulong steamId64, bool decompress = true)
    {
        // MandarinFile validates the encryption type found in the header against the flavor given
        // here, so the flavor has to be read from the file itself. Monster Hunter Wilds save data
        // files are 'Compressible', but this keeps working if that ever changes.
        var deencryptor = new MandarinDeencryptor { MandarinSeed = WildsGameProfile.Instance.MandarinSeed };
        var mandarinFile = new MandarinFile(deencryptor, ReadFileFlavor(encryptedContent));

        mandarinFile.SetFileData(encryptedContent, encryptedFilesOnly: true);

        if (mandarinFile.IsEncrypted == false)
            throw new InvalidDataException("The given content is not a Mandarin-encrypted save data file.");

        ulong userId = WildsGameProfile.ParseUserId(steamId64);

        if (decompress)
        {
            // Takes care of both the decryption and, when the header says so, the deflate decompression.
            mandarinFile.DecryptFile(userId);

            return mandarinFile.Data;
        }

        // Same thing, stopping right before the decompression, so that the RE Engine compression
        // block header stays visible. Useful to check that nothing is left behind.
        byte[] decrypted = new byte[(uint)mandarinFile.Footer.DecryptedDataLength];
        deencryptor.DecryptData(decrypted, mandarinFile.Data, userId);

        return decrypted;
    }

    /// <summary>
    /// Reads the encryption type stored in the DSSS header, at offset 8.
    /// </summary>
    private static MandarinFileFlavorEnum ReadFileFlavor(ReadOnlySpan<byte> encryptedContent)
    {
        if (encryptedContent.Length < 16)
            throw new InvalidDataException("The given content is too short to be a save data file.");

        return (MandarinFileFlavorEnum)BinaryPrimitives.ReadUInt32LittleEndian(encryptedContent[8..12]);
    }
}
