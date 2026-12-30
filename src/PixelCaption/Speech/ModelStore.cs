using System.Security.Cryptography;

namespace PixelCaption.Speech;

/// <summary>Keeps downloaded speech models on this computer.</summary>
public sealed class ModelStore(string folder)
{
    private const int BufferBytes = 1 << 20;

    /// <summary>Returns the model's path, downloading and checking it first if needed.</summary>
    public async Task<string> GetAsync(SpeechModel model, Action<int> onPercent, CancellationToken cancel)
    {
        var path = Path.Combine(folder, model.FileName);
        if (File.Exists(path)) return path;

        Directory.CreateDirectory(folder);
        var part = path + ".part";
        using (var http = new HttpClient())
        using (var response = await http.GetAsync(model.Url, HttpCompletionOption.ResponseHeadersRead, cancel))
        {
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength ?? model.Megabytes * 1_000_000L;
            await using var from = await response.Content.ReadAsStreamAsync(cancel);
            await using var to = File.Create(part);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[BufferBytes];
            var (done, shown) = (0L, -1);
            for (int read; (read = await from.ReadAsync(buffer, cancel)) > 0;)
            {
                await to.WriteAsync(buffer.AsMemory(0, read), cancel);
                hash.AppendData(buffer, 0, read);
                done += read;
                var percent = (int)(done * 100 / total);
                if (percent != shown) onPercent(shown = percent);
            }
            if (!Convert.ToHexString(hash.GetHashAndReset()).Equals(model.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The speech model did not download correctly.");
        }
        File.Move(part, path, true);
        return path;
    }
}
