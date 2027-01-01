using System.Reflection;
using System.Runtime.InteropServices;
using EishockeyManager.UI;
using Microsoft.Xna.Framework;

namespace EishockeyManager.Desktop;

/// <summary>
/// [REMAKE] Was MonoGame von SDL nicht weitergibt: Maustasten und Mausbewegung als Ereignis (MonoGame fragt nur den Zustand je Bild
/// ab, <c>SDL_GetGlobalMouseState</c>) und die Zwischenablage. Benutzt die von MonoGame schon geladene SDL.
/// </summary>
internal sealed class SdlEvents : IDisposable
{
    private const string Library = "SDL2";
    private const uint InitVideo = 0x20, MouseMotion = 0x400, MouseButtonDown = 0x401, MouseButtonUp = 0x402;
    private const byte ButtonLeft = 1, ButtonRight = 3;

    private readonly InputQueue<Microsoft.Xna.Framework.Input.Keys> _queue;
    private readonly EventWatch _watch; // hält den Rückruf am Leben, solange SDL ihn kennt

    static SdlEvents() => NativeLibrary.SetDllImportResolver(typeof(SdlEvents).Assembly, Resolve);

    private SdlEvents(InputQueue<Microsoft.Xna.Framework.Input.Keys> queue)
    {
        _queue = queue;
        _watch = OnEvent;
    }

    /// <summary>Meldet Maustasten und Mausbewegung an <paramref name="queue"/>; null, wenn SDL nicht erreichbar ist (dann bleibt nur die Abfrage je Bild).</summary>
    public static SdlEvents? TryAttach(InputQueue<Microsoft.Xna.Framework.Input.Keys> queue)
    {
        try
        {
            if ((SDL_WasInit(InitVideo) & InitVideo) == 0)
                return null; // eine andere SDL als die von MonoGame
            // Ein Klick, der das Fenster nach vorn holt, wirkt auch im Spiel, wie bei der Abfrage des Zustands.
            SDL_SetHint("SDL_MOUSE_FOCUS_CLICKTHROUGH", "1");
            var events = new SdlEvents(queue);
            SDL_AddEventWatch(events._watch, IntPtr.Zero);
            return events;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return null;
        }
    }

    /// <summary>Text der Zwischenablage; leer ohne Text oder ohne Zugriff.</summary>
    public static string ClipboardText()
    {
        try
        {
            var text = SDL_GetClipboardText();
            if (text == IntPtr.Zero)
                return "";
            try
            {
                return Marshal.PtrToStringUTF8(text) ?? "";
            }
            finally
            {
                SDL_free(text);
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return "";
        }
    }

    public void Dispose() => SDL_DelEventWatch(_watch, IntPtr.Zero);

    /// <summary>Läuft beim Abholen der Fensterereignisse im Thread des Fensters, vor <c>Game.Update</c>.</summary>
    private int OnEvent(IntPtr userData, ref MouseButtonEvent e)
    {
        if (e.Type == MouseMotion)
        {
            _queue.Move(e.X, e.Y);
            return 1;
        }
        if (e.Type is not (MouseButtonDown or MouseButtonUp) || e.Button is not (ButtonLeft or ButtonRight))
            return 1;
        var button = e.Button == ButtonLeft ? MouseButton.Left : MouseButton.Right;
        if (e.Type == MouseButtonDown)
            _queue.ButtonDown(button, e.X, e.Y);
        else
            _queue.ButtonUp(button, (e.X, e.Y));
        return 1; // Rückgabewert ohne Bedeutung
    }

    private static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? path)
    {
        if (name != Library)
            return IntPtr.Zero;
        var file = OperatingSystem.IsWindows() ? "SDL2.dll" : OperatingSystem.IsMacOS() ? "libSDL2-2.0.0.dylib" : "libSDL2-2.0.so.0";
        return NativeLibrary.TryLoad(file, typeof(Game).Assembly, path, out var handle) ? handle : IntPtr.Zero;
    }

    /// <summary>Anfang von <c>SDL_Event</c>, gelesen als <c>SDL_MouseButtonEvent</c>; gültig nach Prüfung von <see cref="Type"/>.
    /// In <c>SDL_MouseMotionEvent</c> stehen X und Y an derselben Stelle, statt der Taste steht dort der Zustand aller Tasten.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct MouseButtonEvent
    {
        public uint Type;
        public uint Timestamp;
        public uint WindowId;
        public uint Which;
        public byte Button;
        public byte State;
        public byte Clicks;
        public byte Padding;
        public int X;
        public int Y;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int EventWatch(IntPtr userData, ref MouseButtonEvent e);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern uint SDL_WasInit(uint flags);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_SetHint([MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.LPUTF8Str)] string value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_AddEventWatch(EventWatch filter, IntPtr userData);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_DelEventWatch(EventWatch filter, IntPtr userData);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr SDL_GetClipboardText();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_free(IntPtr memory);
}
