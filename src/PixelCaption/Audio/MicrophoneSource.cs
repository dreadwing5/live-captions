namespace PixelCaption.Audio;

/// <summary>Records a microphone by the name people see. An empty or missing name means the default one.</summary>
public sealed class MicrophoneSource(string name) : IAudioSource
{
    public IAsyncEnumerable<byte[]> ReadAsync(CancellationToken cancel) =>
        PipeWire.Microphone(name.Length == 0 ? "" : PipeWire.Microphones().FirstOrDefault(m => m.Name == name)?.Id ?? "", cancel);
}
