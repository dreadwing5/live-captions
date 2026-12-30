using System.Runtime.InteropServices;
using PixelCaption.Audio;

namespace PixelCaption.Tests;

public class SoundTests
{
    private const int BlockSamples = AudioFormat.SampleRate / 10;

    [Fact]
    public void Computer_sound_is_added_without_gaps()
    {
        var mixer = new SoundMixer();
        var heard = new List<short>();
        for (var block = 0; block < 20; block++)
        {
            mixer.Add(Bytes(Enumerable.Range(block * BlockSamples, BlockSamples).Select(i => (short)i)));
            var mixed = Bytes(Enumerable.Repeat((short)5, BlockSamples));
            mixer.MixInto(mixed);
            heard.AddRange(MemoryMarshal.Cast<byte, short>(mixed));
        }
        var added = heard.SkipWhile(s => s == 5).ToArray();
        Assert.Equal(Enumerable.Range(6, added.Length).Select(i => (short)i), added);
        Assert.Equal(BlockSamples, heard.Count - added.Length - 1);
    }

    [Fact]
    public void Nothing_playing_leaves_the_microphone_alone()
    {
        byte[] block = [1, 2, 3, 4];
        new SoundMixer().MixInto(block);
        Assert.Equal<byte>([1, 2, 3, 4], block);
    }

    [Fact]
    public void Sound_that_piled_up_is_dropped()
    {
        var mixer = new SoundMixer();
        mixer.Add(Bytes(Enumerable.Repeat((short)9, 2 * AudioFormat.SampleRate)));
        var block = new byte[BlockSamples * 2];
        mixer.MixInto(block);
        Assert.All(block, b => Assert.Equal(0, b));
    }

    [Fact]
    public void Loud_sounds_together_do_not_wrap_around()
    {
        var mixer = new SoundMixer();
        mixer.Add(Bytes(Enumerable.Repeat((short)29000, AudioFormat.SampleRate / 2)));
        var block = Bytes(Enumerable.Repeat((short)30000, BlockSamples));
        mixer.MixInto(block);
        Assert.All(MemoryMarshal.Cast<byte, short>(block.AsSpan()).ToArray(), s => Assert.Equal(short.MaxValue, s));
    }

    [Fact]
    public void Only_microphones_are_listed()
    {
        const string list = """
            	id 34, type PipeWire:Interface:Node/3
             		node.description = "Desk Mic "Pro""
             		node.name = "usb_mic"
             		media.class = "Audio/Source"
            	id 36, type PipeWire:Interface:Node/3
             		node.description = "Speakers"
             		node.name = "speakers"
             		media.class = "Audio/Sink"
            	id 58, type PipeWire:Interface:Node/3
             		node.name = "camera"
             		media.class = "Video/Source"
            	id 60, type PipeWire:Interface:Node/3
             		node.name = "plain_mic"
             		media.class = "Audio/Source/Virtual"
            """;
        Assert.Equal([new("usb_mic", "Desk Mic \"Pro\""), new SoundDevice("plain_mic", "plain_mic")], PipeWire.ReadMicrophones(list));
    }

    private static byte[] Bytes(IEnumerable<short> samples) => MemoryMarshal.AsBytes(samples.ToArray().AsSpan()).ToArray();
}
