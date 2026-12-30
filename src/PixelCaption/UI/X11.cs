using System.Runtime.InteropServices;
using Avalonia;

namespace PixelCaption.UI;

/// <summary>The window features Avalonia does not offer. On Wayland they work through Xwayland, which is what Avalonia uses there.</summary>
internal static partial class X11
{
    private const string Library = "libX11.so.6", FixesLibrary = "libXfixes.so.3";
    private const int Replace = 0, InputShape = 2, LongBits = 32;
    private const nint AtomType = 4, CardinalType = 6;

    private static readonly nint Display = Connect();

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint XOpenDisplay(string? name);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint XInternAtom(nint display, string name, [MarshalAs(UnmanagedType.Bool)] bool onlyIfExists);

    [LibraryImport(Library)]
    private static partial int XChangeProperty(nint display, nint window, nint property, nint type, int format, int mode, nint[] data, int count);

    [LibraryImport(Library)]
    private static partial int XDeleteProperty(nint display, nint window, nint property);

    [LibraryImport(Library)]
    private static partial int XFlush(nint display);

    [LibraryImport(FixesLibrary)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool XFixesQueryExtension(nint display, out int events, out int errors);

    [LibraryImport(FixesLibrary)]
    private static partial nint XFixesCreateRegion(nint display, nint rectangles, int count);

    [LibraryImport(FixesLibrary)]
    private static partial void XFixesDestroyRegion(nint display, nint region);

    [LibraryImport(FixesLibrary)]
    private static partial void XFixesSetWindowShapeRegion(nint display, nint window, int shape, int x, int y, nint region);

    [LibraryImport(Library)]
    private static partial nint XDefaultRootWindow(nint display);

    [LibraryImport(Library)]
    private static partial int XSendEvent(nint display, nint window, int propagate, nint mask, nint[] message);

    private static nint Connect()
    {
        var display = XOpenDisplay(null);
        if (display == 0 || !XFixesQueryExtension(display, out _, out _)) throw new PlatformNotSupportedException("X11 is not available.");
        return display;
    }

    /// <summary>Keeps other windows out of the strip this window fills, along the top or bottom of the desktop.</summary>
    /// <param name="desktopHeight">Of all screens together, because the bottom edge is counted from there.</param>
    public static void ReserveEdge(nint window, PixelRect strip, int desktopHeight, bool top)
    {
        // NOTE: The order is left, right, top, bottom, and then where each of the four begins and ends.
        var edge = new nint[12];
        edge[top ? 2 : 3] = top ? strip.Bottom : desktopHeight - strip.Y;
        (edge[top ? 8 : 10], edge[top ? 9 : 11]) = (strip.X, strip.Right - 1);
        // NOTE: An ordinary window has to stay out of reserved strips, its own included. A dock does not.
        SetType(window, "_NET_WM_WINDOW_TYPE_DOCK");
        XChangeProperty(Display, window, Atom("_NET_WM_STRUT_PARTIAL"), CardinalType, LongBits, Replace, edge, edge.Length);
        XFlush(Display);
    }

    public static void ReleaseEdge(nint window)
    {
        XDeleteProperty(Display, window, Atom("_NET_WM_STRUT_PARTIAL"));
        MakeUtility(window);
    }

    /// <summary>Keeps the window out of the taskbar, where GNOME would announce every showing of it with an "is ready" notification.</summary>
    public static void MakeUtility(nint window)
    {
        SetType(window, "_NET_WM_WINDOW_TYPE_UTILITY");
        XFlush(Display);
    }

    private static void SetType(nint window, string type) =>
        XChangeProperty(Display, window, Atom("_NET_WM_WINDOW_TYPE"), AtomType, LongBits, Replace, [Atom(type)], 1);

    public static void LetClicksThrough(nint window, bool on)
    {
        var nothing = on ? XFixesCreateRegion(Display, 0, 0) : 0;
        XFixesSetWindowShapeRegion(Display, window, InputShape, 0, 0, nothing);
        if (on) XFixesDestroyRegion(Display, nothing);
        XFlush(Display);
    }

    /// <summary>Gives a window the focus after a click in the tray. The desktop refuses Avalonia's own request there, as it saw no click in the app.</summary>
    public static void Focus(nint window)
    {
        const nint clientMessage = 33, fromApp = 1, toWindowManager = 0x180000;
        var message = new nint[24];
        // NOTE: These are the fields of XClientMessageEvent on a 64-bit PC. The time after "fromApp" stays 0, which means now.
        (message[0], message[4], message[5], message[6], message[7]) = (clientMessage, window, Atom("_NET_ACTIVE_WINDOW"), LongBits, fromApp);
        XSendEvent(Display, XDefaultRootWindow(Display), 0, toWindowManager, message);
        XFlush(Display);
    }

    private static nint Atom(string name) => XInternAtom(Display, name, false);
}
