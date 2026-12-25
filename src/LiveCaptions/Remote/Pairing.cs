using System.Security.Cryptography;
using System.Text;

namespace LiveCaptions.Remote;

/// <summary>Proves that both computers know the same pairing code, without sending it.</summary>
public static class Pairing
{
    public const int NonceBytes = 32;
    public const int ProofBytes = 32;
    private const int KeyRounds = 100_000;
    private const int CodeLength = 12;
    private const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string NewCode()
    {
        var code = RandomNumberGenerator.GetString(Letters, CodeLength);
        return $"{code[..4]}-{code[4..8]}-{code[8..]}";
    }

    public static byte[] Key(string code) => Rfc2898DeriveBytes.Pbkdf2(
        Encoding.UTF8.GetBytes(Clean(code)), "live-captions-pairing"u8, KeyRounds, HashAlgorithmName.SHA256, ProofBytes);

    /// <summary>
    /// The certificate is part of the proof, so someone in the middle with another certificate cannot pass it on.
    /// </summary>
    public static byte[] Proof(byte[] key, string role, byte[] certificateHash, byte[] serverNonce, byte[] clientNonce) =>
        HMACSHA256.HashData(key, (byte[])[.. Encoding.UTF8.GetBytes(role), .. certificateHash, .. serverNonce, .. clientNonce]);

    public static bool Same(byte[] a, byte[] b) => CryptographicOperations.FixedTimeEquals(a, b);

    private static string Clean(string code) =>
        new([.. code.ToUpperInvariant().Where(char.IsLetterOrDigit)]);
}
