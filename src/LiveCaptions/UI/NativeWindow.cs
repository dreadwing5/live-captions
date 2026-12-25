using System.Runtime.InteropServices;

namespace LiveCaptions.UI;

/// <summary>The two Windows features Avalonia does not offer.</summary>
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
