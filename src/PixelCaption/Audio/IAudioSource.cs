namespace PixelCaption.Audio;

/// <summary>Produces 16-bit PCM blocks until cancelled or, for a file, until it ends.</summary>
public interface IAudioSource
{
    IAsyncEnumerable<byte[]> ReadAsync(CancellationToken cancel);
}
