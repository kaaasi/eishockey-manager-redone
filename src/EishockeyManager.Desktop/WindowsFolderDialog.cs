using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace EishockeyManager.Desktop;

/// <summary>
/// Ordnerwahl im Stil des Explorers (Common Item Dialog, <c>IFileOpenDialog</c> mit <c>FOS_PICKFOLDERS</c>), im eigenen
/// Prozess statt über PowerShell: öffnet ohne Startzeit eines zweiten Programms und kann beim Beenden geschlossen werden.
/// Der Dialog braucht einen STA-Thread; er läuft deshalb auf einem eigenen Hintergrundthread, der das Ende des Spiels
/// nicht aufhält. Ein Abbruch über das Token schickt dem Dialog <c>WM_CLOSE</c> (wie „Abbrechen“).
/// [REMAKE] Remake-Erweiterung, kein Bildschirm des Originals.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class WindowsFolderDialog
{
    private const uint FosNoChangeDir = 0x8, FosPickFolders = 0x20, FosForceFileSystem = 0x40, FosPathMustExist = 0x800;
    private const uint SigdnFileSysPath = 0x80058000;
    private const int ErrorCancelled = unchecked((int)0x800704C7);
    private const uint WmClose = 0x0010;

    /// <summary>Zeigt den Dialog und wartet auf die Wahl; null bei Abbruch (Nutzer oder Token).</summary>
    public static string? Show(string title, CancellationToken cancel)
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
                    result = ShowOnThisThread(title);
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
