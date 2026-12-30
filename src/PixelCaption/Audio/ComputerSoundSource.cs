using System.Runtime.CompilerServices;

namespace PixelCaption.Audio;

/// <summary>Adds what the computer is playing to another source.</summary>
public sealed class ComputerSoundSource(IAudioSource underneath) : IAudioSource
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    public async IAsyncEnumerable<byte[]> ReadAsync([EnumeratorCancellation] CancellationToken cancel)
    {
        var mixer = new SoundMixer();
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var listening = ListenAsync(mixer, stop.Token);
        try
        {
            await foreach (var block in underneath.ReadAsync(cancel))
            {
                mixer.MixInto(block);
                yield return block;
            }
        }
        finally
        {
            await stop.CancelAsync();
            await listening.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private static async Task ListenAsync(SoundMixer mixer, CancellationToken cancel)
    {
        while (true)
        {
            try
            {
                await foreach (var sound in PipeWire.Speakers(cancel)) mixer.Add(sound);
            }
            catch (IOException)
            {
                await Task.Delay(RetryDelay, cancel);
            }
        }
    }
}
