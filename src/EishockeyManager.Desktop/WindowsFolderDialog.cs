using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace EishockeyManager.Desktop;

/// <summary>
/// Ordnerwahl im Stil des Explorers (Common Item Dialog, <c>IFileOpenDialog</c> mit <c>FOS_PICKFOLDERS</c>), im eigenen
/// Prozess statt über PowerShell: öffnet ohne Startzeit eines zweiten Programms und kann beim Beenden geschlossen werden.
/// Der Dialog braucht einen STA-Thread; er läuft deshalb auf einem eigenen Hintergrundthread, der das Ende des Spiels
/// nicht aufhält. Ein Abbruch über das Token schickt dem Dialog <c>WM_CLOSE</c> (wie „Abbrechen“).
/// Der Dialog hat das Spielfenster nicht als Besitzer: Er würde es sperren, „Beenden“ ginge dann nicht mehr. Damit er trotzdem über dem
/// Spiel statt links oben am Bildschirm steht, rückt ihn ein Hook seines Threads zurecht, sobald er zum ersten Mal aktiv wird.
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
    private const int WhCbt = 5, HcbtActivate = 5;
    private const uint SwpNoSize = 0x1, SwpNoZOrder = 0x4, SwpNoActivate = 0x10;
    private const uint MonitorDefaultToNearest = 2;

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
                if (!cancel.IsCancellationRequested)
                    result = window is { } area ? ShowCentered(title, area) : ShowOnThisThread(title);
            }
            catch (Exception ex)
            {
                error = ex;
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

    /// <summary>Zeigt den Dialog mit einem CBT-Hook, der nur diesen Thread und nur das erste Dialogfenster betrifft.</summary>
    private static string? ShowCentered(string title, UI.Rect area)
    {
        var placed = false;
        CbtProc place = (code, wParam, lParam) =>
        {
            if (code == HcbtActivate && !placed && IsDialog(wParam))
            {
                placed = true;
                Center(wParam, area);
            }
            return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
        };
        var hook = SetWindowsHookEx(WhCbt, place, IntPtr.Zero, GetCurrentThreadId()); // ohne Hook (0) steht der Dialog, wo Windows ihn zeigt
        try
        {
            return ShowOnThisThread(title);
        }
        finally
        {
            if (hook != IntPtr.Zero)
                UnhookWindowsHookEx(hook);
            GC.KeepAlive(place);
        }
    }

    private static bool IsDialog(IntPtr window)
    {
        var name = new char[16];
        var length = GetClassName(window, name, name.Length);
        return new string(name, 0, length) == DialogClass;
    }

    private static void Center(IntPtr dialog, UI.Rect area)
    {
        var target = new NativeRect { Left = area.X, Top = area.Y, Right = area.Right, Bottom = area.Bottom };
        var monitor = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetWindowRect(dialog, out var size) || !GetMonitorInfo(MonitorFromRect(ref target, MonitorDefaultToNearest), ref monitor))
            return;
        var (x, y) = UI.WindowMode.CenterDialog(area, size.Right - size.Left, size.Bottom - size.Top,
            new UI.Rect(monitor.Work.Left, monitor.Work.Top, monitor.Work.Right - monitor.Work.Left, monitor.Work.Bottom - monitor.Work.Top));
        SetWindowPos(dialog, IntPtr.Zero, x, y, 0, 0, SwpNoSize | SwpNoZOrder | SwpNoActivate);
    }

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

    private delegate IntPtr CbtProc(int code, IntPtr wParam, IntPtr lParam);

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

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW")]
    private static extern IntPtr SetWindowsHookEx(int kind, CbtProc callback, IntPtr module, uint threadId);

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
