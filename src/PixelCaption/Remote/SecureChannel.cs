using System.Buffers.Binary;
using System.Security.Cryptography;

namespace PixelCaption.Remote;

/// <summary>
/// An encrypted connection between two computers that know the same pairing code. Each connection makes new
/// ECDH keys (P-256) and mixes the code into the AES-256-GCM keys, so without the code nothing can be read,
/// changed or impersonated.
/// </summary>
public sealed class SecureChannel : IDisposable
{
    private const int KeyBytes = 32;
    private const int TagBytes = 16;
    private const int LengthBytes = 4;
    private const int MaxMessageBytes = 1 << 16;
    private const int MaxPublicKeyBytes = 512;
    // NOTE: The name from before the app was called Pixel Caption. Changing it would shut out computers with that version.
    private static readonly byte[] Greeting = "live-captions-1"u8.ToArray();

    private readonly Stream stream;
    private readonly AesGcm sendKey, receiveKey;
    private readonly SemaphoreSlim sending = new(1, 1);
    private ulong sent, received;

    private SecureChannel(Stream stream, byte[] sendKey, byte[] receiveKey) =>
        (this.stream, this.sendKey, this.receiveKey) = (stream, new AesGcm(sendKey, TagBytes), new AesGcm(receiveKey, TagBytes));

    /// <summary>Both sides call this first. Throws <see cref="WrongCodeException"/> when the codes differ.</summary>
    public static async Task<SecureChannel> OpenAsync(Stream stream, byte[] pairingKey, bool isServer, CancellationToken cancel)
    {
        using var mine = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var myPublic = mine.PublicKey.ExportSubjectPublicKeyInfo();
        await WriteBlockAsync(stream, myPublic, cancel);
        var theirPublic = await ReadBlockAsync(stream, MaxPublicKeyBytes, cancel);
        byte[] secret;
        try
        {
            using var theirs = ECDiffieHellman.Create();
            theirs.ImportSubjectPublicKeyInfo(theirPublic, out _);
            secret = mine.DeriveRawSecretAgreement(theirs.PublicKey);
        }
        catch (CryptographicException e)
        {
            throw new InvalidDataException("Not a Pixel Caption connection.", e);
        }

        byte[] serverPublic = isServer ? myPublic : theirPublic, clientPublic = isServer ? theirPublic : myPublic;
        byte[] Derive(ReadOnlySpan<byte> direction) => HKDF.DeriveKey(
            HashAlgorithmName.SHA256, secret, KeyBytes, pairingKey, [.. direction, .. serverPublic, .. clientPublic]);
        byte[] toClient = Derive("server to client"u8), toServer = Derive("client to server"u8);
        var channel = isServer ? new SecureChannel(stream, toClient, toServer) : new SecureChannel(stream, toServer, toClient);
        try
        {
            // NOTE: The client goes first, so the server gives a stranger nothing to test guesses against.
            if (!isServer) await channel.SendAsync(Greeting, cancel);
            if (!(await channel.ReceiveAsync(cancel)).AsSpan().SequenceEqual(Greeting)) throw new WrongCodeException();
            if (isServer) await channel.SendAsync(Greeting, cancel);
            return channel;
        }
        catch (Exception e)
        {
            channel.Dispose();
            if (e is CryptographicException or IOException) throw new WrongCodeException();
            throw;
        }
    }

    public async Task SendAsync(ReadOnlyMemory<byte> message, CancellationToken cancel)
    {
        await sending.WaitAsync(cancel);
        try
        {
            var block = new byte[message.Length + TagBytes];
            sendKey.Encrypt(Nonce(sent++), message.Span, block.AsSpan(0, message.Length), block.AsSpan(message.Length));
            await WriteBlockAsync(stream, block, cancel);
        }
        finally
        {
            sending.Release();
        }
    }

    public async Task<byte[]> ReceiveAsync(CancellationToken cancel)
    {
        var block = await ReadBlockAsync(stream, MaxMessageBytes, cancel);
        if (block.Length < TagBytes) throw new InvalidDataException("Unexpected message size.");
        var message = new byte[block.Length - TagBytes];
        receiveKey.Decrypt(Nonce(received++), block.AsSpan(0, message.Length), block.AsSpan(message.Length), message);
        return message;
    }

    // NOTE: A nonce must never repeat with the same key. Keys are new for each connection and each direction,
    // so counting messages is enough, and it also catches messages replayed or put in another order.
    private static byte[] Nonce(ulong count)
    {
        var nonce = new byte[12];
        BinaryPrimitives.WriteUInt64LittleEndian(nonce, count);
        return nonce;
    }

    private static async Task WriteBlockAsync(Stream stream, byte[] block, CancellationToken cancel)
    {
        var bytes = new byte[LengthBytes + block.Length];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, block.Length);
        block.CopyTo(bytes, LengthBytes);
        await stream.WriteAsync(bytes, cancel);
    }

    private static async Task<byte[]> ReadBlockAsync(Stream stream, int maxBytes, CancellationToken cancel)
    {
        var header = new byte[LengthBytes];
        await stream.ReadExactlyAsync(header, cancel);
        var length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length < 0 || length > maxBytes) throw new InvalidDataException("Not a Pixel Caption connection.");
        var block = new byte[length];
        await stream.ReadExactlyAsync(block, cancel);
        return block;
    }

    public void Dispose()
    {
        sendKey.Dispose();
        receiveKey.Dispose();
    }
}
