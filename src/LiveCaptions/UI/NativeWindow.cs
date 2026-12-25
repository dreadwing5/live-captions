using System.Runtime.InteropServices;
using Avalonia;

namespace LiveCaptions.UI;

/// <summary>The Windows features Avalonia does not offer.</summary>
internal static partial class NativeWindow
{
    private const uint ShowInCapture = 0x0, ExcludeFromCapture = 0x11;
    private const int ExtendedStyle = -20;
    private const nint PassClicksThrough = 0x20, Layered = 0x80000;
    private const uint UseAlpha = 0x2;

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowDisplayAffinity(nint window, uint affinity);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static partial nint GetWindowLongPtr(nint window, int index);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static partial nint SetWindowLongPtr(nint window, int index, nint value);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetLayeredWindowAttributes(nint window, uint key, byte alpha, uint flags);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    [LibraryImport("shell32.dll")]
    private static partial nuint SHAppBarMessage(uint message, ref BarData data);

    public const uint HotKeyMessage = 0x312, BarMessage = 0x8000 + 1;
    public const nint BarsMoved = 1;
    private const uint ControlAltNoRepeat = 0x4003, F10 = 0x79;
    private const uint AddBar = 0, RemoveBar = 1, AskBarPosition = 2, SetBarPosition = 3;
    private const uint TopEdge = 1, BottomEdge = 3;

    [StructLayout(LayoutKind.Sequential)]
    private struct BarData
    {
        public int Size;
        public nint Window;
        public uint Message, Edge;
        public int Left, Top, Right, Bottom;
        public nint Extra;
    }

    /// <summary>Makes Ctrl+Alt+F10 send <see cref="HotKeyMessage"/> to the window from anywhere.</summary>
    public static bool AddShortcut(nint window) => RegisterHotKey(window, 1, ControlAltNoRepeat, F10);

    /// <summary>Reserves a strip along the top or bottom of the screen, as the taskbar does.</summary>
    /// <returns>Where the window must go.</returns>
    public static PixelRect ReserveEdge(nint window, PixelRect screen, int height, bool top, bool isNew)
    {
        var data = Bar(window);
        data.Message = BarMessage;
        if (isNew) SHAppBarMessage(AddBar, ref data);
        data.Edge = top ? TopEdge : BottomEdge;
        (data.Left, data.Top, data.Right, data.Bottom) = (screen.X, screen.Y, screen.Right, screen.Bottom);
        Shrink(ref data);
        SHAppBarMessage(AskBarPosition, ref data);
        Shrink(ref data);
        SHAppBarMessage(SetBarPosition, ref data);
        return new PixelRect(data.Left, data.Top, data.Right - data.Left, data.Bottom - data.Top);

        void Shrink(ref BarData bar)
        {
            if (top) bar.Bottom = bar.Top + height;
            else bar.Top = bar.Bottom - height;
        }
    }

    public static void ReleaseEdge(nint window)
    {
        var data = Bar(window);
        SHAppBarMessage(RemoveBar, ref data);
    }

    private static BarData Bar(nint window) => new() { Size = Marshal.SizeOf<BarData>(), Window = window };

    /// <returns>False when Windows refused, so the window is still visible in recordings.</returns>
    public static bool HideFromRecordings(nint window, bool hide) =>
        SetWindowDisplayAffinity(window, hide ? ExcludeFromCapture : ShowInCapture);

    public static void LetClicksThrough(nint window, bool on)
    {
        var style = GetWindowLongPtr(window, ExtendedStyle);
        const nint both = PassClicksThrough | Layered;
        SetWindowLongPtr(window, ExtendedStyle, on ? style | both : style & ~both);
        if (on) SetLayeredWindowAttributes(window, 0, 255, UseAlpha);
    }
}
