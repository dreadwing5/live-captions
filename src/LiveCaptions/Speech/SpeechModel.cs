namespace LiveCaptions.Speech;

public enum Quality { Fast, Balanced, Best }

/// <summary>A Whisper model file and where to get it.</summary>
public sealed record SpeechModel(string FileName, int Megabytes, string Sha256)
{
    // NOTE: Pinned to one revision so a download always matches its checksum.
    private const string Source = "https://huggingface.co/ggerganov/whisper.cpp/resolve/5359861c739e955e79d9a303bcbc70fb988958b1/";

    public Uri Url => new(Source + FileName);

    public static SpeechModel For(Quality quality) => quality switch
    {
        Quality.Fast => new("ggml-base.en-q5_1.bin", 60, "4baf70dd0d7c4247ba2b81fafd9c01005ac77c2f9ef064e00dcf195d0e2fdd2f"),
        Quality.Balanced => new("ggml-small.en-q5_1.bin", 190, "bfdff4894dcb76bbf647d56263ea2a96645423f1669176f4844a1bf8e478ad30"),
        _ => new("ggml-large-v3-turbo-q5_0.bin", 574, "394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2"),
    };
}
