using System.Security.Cryptography;
using System.Text;

namespace PixelCaption.Remote;

/// <summary>The code that lets one computer use another.</summary>
public static class Pairing
{
    private const int KeyRounds = 100_000;
    private const int KeyBytes = 32;
    private const int CodeLength = 12;
    private const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string NewCode()
    {
        var code = RandomNumberGenerator.GetString(Letters, CodeLength);
        return $"{code[..4]}-{code[4..8]}-{code[8..]}";
    }

    public static byte[] Key(string code) => Rfc2898DeriveBytes.Pbkdf2(
        Encoding.UTF8.GetBytes(Clean(code)), "live-captions-pairing"u8, KeyRounds, HashAlgorithmName.SHA256, KeyBytes);

    private static string Clean(string code) =>
        new([.. code.ToUpperInvariant().Where(char.IsLetterOrDigit)]);
}
