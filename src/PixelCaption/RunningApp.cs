using System.Net.Sockets;

namespace PixelCaption;

/// <summary>Lets a second start of the app speak to the one that is already running.</summary>
internal static class RunningApp
{
    public const byte Show = 1, ShowOrHide = 2;

    private static readonly string Address =
        Path.Combine(Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") ?? Path.GetTempPath(), "pixel-caption.sock");

    /// <returns>False when the app is not running.</returns>
    public static bool Tell(byte wish)
    {
        using var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            socket.Connect(new UnixDomainSocketEndPoint(Address));
            socket.Send([wish]);
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    /// <summary>Hears wishes until the app ends.</summary>
    public static async Task ListenAsync(Action<byte> onWish)
    {
        // NOTE: A crash leaves the file behind, and nothing can listen there until it is gone.
        File.Delete(Address);
        using var door = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        door.Bind(new UnixDomainSocketEndPoint(Address));
        door.Listen();
        var wish = new byte[1];
        while (true)
        {
            using var visitor = await door.AcceptAsync();
            if (await visitor.ReceiveAsync(wish) == wish.Length) onWish(wish[0]);
        }
    }
}
