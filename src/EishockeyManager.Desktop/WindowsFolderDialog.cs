using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace EishockeyManager.Desktop;

/// <summary>Zustand eines Dialogfensters in Bildschirmpixeln.</summary>
/// <param name="Bounds">Lage und Größe.</param>
/// <param name="WorkArea">Arbeitsbereich des Bildschirms, auf dem das Spiel steht.</param>
/// <param name="Visible">Das Fenster wird schon angezeigt.</param>
/// <param name="Maximized">Das Fenster ist maximiert: Seine Lage bleibt, die Frist läuft trotzdem.</param>
internal readonly record struct DialogState(UI.Rect Bounds, UI.Rect WorkArea, bool Visible, bool Maximized = false);

/// <summary>
/// Hält einen Dialog mittig über dem Spiel, solange er sich öffnet. Einmal zurechtrücken genügt nicht: Windows setzt Größe und Lage nach der
/// ersten Aktivierung noch einmal, auf die gemerkten Werte oder auf eine andere Größe. Deshalb wird nach jeder Änderung neu gerechnet, bis der
/// Nutzer den Dialog anfasst oder er <see cref="SettleMilliseconds"/> lang sichtbar war; danach bleibt er, wo er ist.
/// [REMAKE] Remake-Erweiterung, kein Bildschirm des Originals.
/// </summary>
/// <param name="game">Bereich, über dessen Mitte der Dialog gehört.</param>
internal sealed class DialogPlacement(UI.Rect game)
{
    /// <summary>So lange nach dem Erscheinen gelten Änderungen noch als Teil des Öffnens (langsame Rechner).</summary>
    public const int SettleMilliseconds = 2000;

    /// <summary>Verschieben kann selbst die Größe ändern (Bildschirm mit anderer Skalierung), dann wird noch einmal gerechnet.</summary>
    private const int MaxMoves = 4;

    private bool _released, _moving;
    private long? _shownAt;

    /// <summary>Der Nutzer verschiebt den Dialog oder ändert seine Größe: ab jetzt nicht mehr eingreifen.</summary>
    public void Release() => _released = true;

    /// <summary>Nach jeder Änderung von Lage, Größe oder Sichtbarkeit aufrufen; der eigene Aufruf von <paramref name="move"/> zählt nicht.</summary>
    /// <param name="read">Liest den Zustand; null, wenn er unbekannt ist.</param>
    /// <param name="move">Setzt die linke obere Ecke.</param>
    /// <param name="now">Laufende Zeit in Millisekunden.</param>
    public void Changed(Func<DialogState?> read, Action<int, int> move, long now)
    {
        if (_moving || _released)
            return;
        _moving = true;
        try
        {
            for (var i = 0; i < MaxMoves && read() is { } state; i++)
            {
                if (state.Visible && now - (_shownAt ??= now) > SettleMilliseconds)
                {
                    _released = true;
                    return;
                }
                if (state.Maximized)
                    return;
                var (x, y) = UI.WindowMode.CenterDialog(game, state.Bounds.W, state.Bounds.H, state.WorkArea);
                if ((x, y) == (state.Bounds.X, state.Bounds.Y))
                    return;
                move(x, y);
            }
        }
        finally
        {
            _moving = false;
        }
    }
}

/// <summary>
/// Ordnerwahl im Stil des Explorers (Common Item Dialog, <c>IFileOpenDialog</c> mit <c>FOS_PICKFOLDERS</c>), im eigenen
/// Prozess statt über PowerShell: öffnet ohne Startzeit eines zweiten Programms und kann beim Beenden geschlossen werden.
/// Der Dialog braucht einen STA-Thread; er läuft deshalb auf einem eigenen Hintergrundthread, der das Ende des Spiels
/// nicht aufhält. Ein Abbruch über das Token schickt dem Dialog <c>WM_CLOSE</c> (wie „Abbrechen“).
/// Der Dialog hat das Spielfenster nicht als Besitzer: Er würde es sperren, „Beenden“ ginge dann nicht mehr. Damit er trotzdem über dem
/// Spiel statt links oben am Bildschirm steht, rücken ihn Hooks seines Threads zurecht, solange er sich öffnet (<see cref="DialogPlacement"/>).
/// [REMAKE] Remake-Erweiterung, kein Bildschirm des Originals.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class WindowsFolderDialog
{
    private const uint FosNoChangeDir = 0x8, FosPickFolders = 0x20, FosForceFileSystem = 0x40, FosPathMustExist = 0x800;
    private const uint SigdnFileSysPath = 0x80058000;
    private const int ErrorCancelled = unchecked((int)0x800704C7);
    private const uint WmClose = 0x0010;
    private const string DialogClass = "#32770";
    private const int WhCbt = 5, HcbtActivate = 5, WhCallWndProcRet = 12;
    private const uint WmWindowPosChanged = 0x0047, WmEnterSizeMove = 0x0231;
    private const uint SwpNoSize = 0x1, SwpNoZOrder = 0x4, SwpNoActivate = 0x10;
    private const uint MonitorDefaultToNearest = 2;

    private static volatile uint _dialogThread; // 0: keine Wahl offen

    /// <summary>Zeigt den Dialog und wartet auf die Wahl; null bei Abbruch (Nutzer oder Token).</summary>
    /// <param name="title">Titelzeile.</param>
    /// <param name="window">Bereich, über dessen Mitte der Dialog öffnet; null: Windows wählt die Stelle.</param>
    /// <param name="cancel">Schließt den Dialog.</param>
    public static string? Show(string title, UI.Rect? window, CancellationToken cancel)
    {
        string? result = null;
        Exception? error = null;
        var threadId = 0u;
        using var started = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            threadId = GetCurrentThreadId();
            started.Set();
            try
            {
                _dialogThread = threadId;
                if (!cancel.IsCancellationRequested)
                    result = window is { } area ? ShowCentered(title, area) : ShowOnThisThread(title);
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                _dialogThread = 0;
            }
        })
        {
            IsBackground = true,
            Name = "Ordnerwahl",
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        started.Wait(CancellationToken.None);

        using (cancel.Register(() => CloseWindows(threadId, thread)))
            thread.Join();

        if (error is not null)
            throw error is COMException ? error : new InvalidOperationException("Ordnerwahl gescheitert", error);
        return cancel.IsCancellationRequested ? null : result;
    }

    /// <summary>
    /// Zeigt den Dialog mit zwei Hooks, die nur diesen Thread und nur das erste Dialogfenster betreffen: Der erste erkennt es an der
    /// Aktivierung, der zweite sieht danach jede Änderung von Lage, Größe und Sichtbarkeit und den Beginn des Verschiebens durch den Nutzer.
    /// </summary>
    private static string? ShowCentered(string title, UI.Rect area)
    {
        var dialog = IntPtr.Zero;
        var placement = new DialogPlacement(area);
        void Place() => placement.Changed(() => ReadState(dialog, area), (x, y) => MoveTo(dialog, x, y), Environment.TickCount64);

        HookProc activated = (code, wParam, lParam) =>
        {
            if (code == HcbtActivate && dialog == IntPtr.Zero && IsDialog(wParam))
            {
                dialog = wParam;
                Place();
            }
            return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
        };
        HookProc handled = (code, wParam, lParam) =>
        {
            if (code >= 0 && dialog != IntPtr.Zero)
            {
                var message = Marshal.PtrToStructure<HandledMessage>(lParam);
                if (message.Window == dialog && message.Message == WmEnterSizeMove)
                    placement.Release();
                else if (message.Window == dialog && message.Message == WmWindowPosChanged)
                    Place();
            }
            return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
        };
        // ohne Hooks (0) steht der Dialog, wo Windows ihn zeigt
        var activatedHook = SetWindowsHookEx(WhCbt, activated, IntPtr.Zero, GetCurrentThreadId());
        var handledHook = SetWindowsHookEx(WhCallWndProcRet, handled, IntPtr.Zero, GetCurrentThreadId());
        try
        {
            return ShowOnThisThread(title);
        }
        finally
        {
            if (handledHook != IntPtr.Zero)
                UnhookWindowsHookEx(handledHook);
            if (activatedHook != IntPtr.Zero)
                UnhookWindowsHookEx(activatedHook);
            GC.KeepAlive(activated);
            GC.KeepAlive(handled);
        }
    }

    /// <summary>
    /// Aktiviert den offenen Dialog oder die Rückfrage, die er gerade zeigt; ohne sichtbaren Dialog geschieht nichts. Windows erlaubt das, solange
    /// das Spiel selbst im Vordergrund ist, also nach einem Klick in sein Fenster.
    /// </summary>
    public static void BringToFront()
    {
        if (_dialogThread is not (not 0 and var threadId))
            return;
        EnumThreadWindows(threadId, (window, _) =>
        {
            if (!IsWindowVisible(window) || !IsDialog(window))
                return true;
            SetForegroundWindow(GetLastActivePopup(window));
            return false;
        }, IntPtr.Zero);
    }

    private static bool IsDialog(IntPtr window)
    {
        var name = new char[16];
        var length = GetClassName(window, name, name.Length);
        return new string(name, 0, length) == DialogClass;
    }

    private static DialogState? ReadState(IntPtr dialog, UI.Rect area)
    {
        var target = new NativeRect { Left = area.X, Top = area.Y, Right = area.Right, Bottom = area.Bottom };
        var monitor = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetWindowRect(dialog, out var bounds)
            || !GetMonitorInfo(MonitorFromRect(ref target, MonitorDefaultToNearest), ref monitor))
            return null;
        return new DialogState(ToRect(bounds), ToRect(monitor.Work), IsWindowVisible(dialog), IsZoomed(dialog));
    }

    private static UI.Rect ToRect(NativeRect rect) => new(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);

    private static void MoveTo(IntPtr dialog, int x, int y) =>
        SetWindowPos(dialog, IntPtr.Zero, x, y, 0, 0, SwpNoSize | SwpNoZOrder | SwpNoActivate);

    private static string? ShowOnThisThread(string title)
    {
        var dialog = (IFileOpenDialog)new FileOpenDialogCoClass();
        try
        {
            dialog.GetOptions(out var options);
            dialog.SetOptions(options | FosPickFolders | FosForceFileSystem | FosPathMustExist | FosNoChangeDir);
            dialog.SetTitle(title);
            var hr = dialog.Show(IntPtr.Zero);
            if (hr == ErrorCancelled)
                return null;
            Marshal.ThrowExceptionForHR(hr);
            dialog.GetResult(out var item);
            try
            {
                item.GetDisplayName(SigdnFileSysPath, out var name);
                try
                {
                    return Marshal.PtrToStringUni(name);
                }
                finally
                {
                    Marshal.FreeCoTaskMem(name);
                }
            }
            finally
            {
                Marshal.ReleaseComObject(item);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(dialog);
        }
    }

    /// <summary>
    /// Schließt alle Fenster des Dialogthreads, bis er endet. Wiederholt, weil der Abbruch kommen kann, bevor der Dialog
    /// sein Fenster angelegt hat.
    /// </summary>
    private static void CloseWindows(uint threadId, Thread thread)
    {
        for (var attempt = 0; attempt < 100 && thread.IsAlive; attempt++)
        {
            EnumThreadWindows(threadId, (window, _) =>
            {
                PostMessage(window, WmClose, IntPtr.Zero, IntPtr.Zero);
                return true;
            }, IntPtr.Zero);
            if (thread.Join(50))
                return;
        }
    }

    private delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor, Work;
        public uint Flags;
    }

    /// <summary>CWPRETSTRUCT: eine vom Fenster schon verarbeitete Nachricht.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct HandledMessage
    {
        public IntPtr Result, LParam, WParam;
        public uint Message;
        public IntPtr Window;
    }

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW")]
    private static extern IntPtr SetWindowsHookEx(int kind, HookProc callback, IntPtr module, uint threadId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, [Out] char[] name, int length);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsZoomed(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr GetLastActivePopup(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromRect(ref NativeRect rect, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumThreadWindows(uint threadId, EnumWindowsProc callback, IntPtr parameter);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    [ComImport]
    [Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
    private class FileOpenDialogCoClass;

    [ComImport]
    [Guid("D57C7288-D4AD-4768-BE02-9D969532D960")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOpenDialog
    {
        [PreserveSig]
        int Show(IntPtr parent);

        void SetFileTypes(uint count, IntPtr filterSpec);
        void SetFileTypeIndex(uint index);
        void GetFileTypeIndex(out uint index);
        void Advise(IntPtr events, out uint cookie);
        void Unadvise(uint cookie);
        void SetOptions(uint options);
        void GetOptions(out uint options);
        void SetDefaultFolder(IShellItem item);
        void SetFolder(IShellItem item);
        void GetFolder(out IShellItem item);
        void GetCurrentSelection(out IShellItem item);
        void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
        void GetResult(out IShellItem item);
    }

    [ComImport]
    [Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler(IntPtr context, ref Guid handler, ref Guid interfaceId, out IntPtr result);
        void GetParent(out IShellItem parent);
        void GetDisplayName(uint kind, out IntPtr name);
        void GetAttributes(uint mask, out uint attributes);
        void Compare(IShellItem other, uint hint, out int order);
    }
}
