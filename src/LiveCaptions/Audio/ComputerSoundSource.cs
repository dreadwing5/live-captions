using System.Runtime.CompilerServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace LiveCaptions.Audio;

/// <summary>Adds what the computer is playing to another source, following the default speakers when they change.</summary>
public sealed class ComputerSoundSource(IAudioSource underneath) : IAudioSource
{
    private const int BlocksBetweenDeviceChecks = 20;

    public async IAsyncEnumerable<byte[]> ReadAsync([EnumeratorCancellation] CancellationToken cancel)
    {
        Speakers? speakers = null;
        try
        {
            var blocks = 0;
            await foreach (var block in underneath.ReadAsync(cancel))
            {
                if (blocks++ % BlocksBetweenDeviceChecks == 0 && speakers?.IsCurrent != true)
                {
                    speakers?.Dispose();
                    speakers = Speakers.Open();
                }
                speakers?.Mixer.MixInto(block);
                yield return block;
            }
        }
        finally
        {
            speakers?.Dispose();
        }
    }

    private sealed class Speakers : IDisposable
    {
        private readonly string id;
        private readonly WasapiRecorder capture;
        private volatile bool stopped;

        private Speakers(MMDevice device)
        {
            id = device.ID;
            capture = new WasapiRecorderBuilder().WithDevice(device).WithLoopbackCapture().Build();
            Mixer = new SoundMixer(capture.WaveFormat);
            capture.DataAvailable += (sound, flags, _, _) =>
            {
                if (!flags.HasFlag(AudioClientBufferFlags.Silent)) Mixer.Add(sound);
            };
            capture.RecordingStopped += (_, _) => stopped = true;
            capture.StartRecording();
        }

        public SoundMixer Mixer { get; }

        public bool IsCurrent => !stopped && DefaultDevice()?.ID == id;

        /// <returns>Null when the computer has no speakers or they cannot be opened right now.</returns>
        public static Speakers? Open()
        {
            try
            {
                return DefaultDevice() is { } device ? new Speakers(device) : null;
            }
            catch (System.Runtime.InteropServices.COMException)
            {
                return null;
            }
        }

        private static MMDevice? DefaultDevice()
        {
            using var devices = new MMDeviceEnumerator();
            return devices.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)
                ? devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)
                : null;
        }

        public void Dispose() => capture.Dispose();
    }
}
