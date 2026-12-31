# Steuerung des Originals (EM.EXE) in DOSBox Staging unter Windows: Fenster, Maus, Tasten, Bilder.
# Enthält keine Originaldaten. Aufruf über pflichtprobe.ps1, ablauf.ps1 und tage-sichern.ps1; Anleitung in README.md.

Set-StrictMode -Version Latest
Add-Type -AssemblyName System.Drawing

Add-Type @"
using System;
using System.Runtime.InteropServices;
using System.Threading;
public static class EmWin {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
  [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
  [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public uint data, flags, time; public IntPtr extra; }
  [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
  [StructLayout(LayoutKind.Explicit)] struct U { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
  [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public U u; }
  [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] i, int size);
  [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint f);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
  public static uint ProcessOf(IntPtr h) { uint p; GetWindowThreadProcessId(h, out p); return p; }
  delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr l);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);
  // Sichtbares Fenster des Prozesses, dessen Titel nicht 'skip' ist und das kein Konsolenfenster ist (Debugger-Build:
  // Spielfenster neben dem Debugger „PDCurses“ in der Konsole, deren Titel vor dem ersten Einbruch der Pfad von DOSBox ist).
  public static IntPtr WindowOf(int pid, string skip) {
    IntPtr found = IntPtr.Zero;
    EnumWindows((h, l) => {
      uint p; GetWindowThreadProcessId(h, out p);
      if (p != (uint)pid || !IsWindowVisible(h)) return true;
      var sb = new System.Text.StringBuilder(256); GetWindowText(h, sb, 256);
      if (sb.Length == 0 || sb.ToString() == skip) return true;
      var cl = new System.Text.StringBuilder(256); GetClassName(h, cl, 256);
      if (cl.ToString() == "ConsoleWindowClass") return true;
      found = h; return false;
    }, IntPtr.Zero);
    return found;
  }
  static void Send(INPUT i) { SendInput(1, new[] { i }, Marshal.SizeOf(typeof(INPUT))); }
  public static void Key(ushort scan, bool ext, bool up) {
    INPUT k = new INPUT { type = 1 }; k.u.ki.scan = scan; k.u.ki.flags = 0x0008u | (ext ? 1u : 0u) | (up ? 2u : 0u); Send(k);
  }
  public static void VKey(ushort vk, ushort scan, bool up) {
    INPUT k = new INPUT { type = 1 }; k.u.ki.vk = vk; k.u.ki.scan = scan; k.u.ki.flags = up ? 2u : 0u; Send(k);
  }
  public static void Button(bool right, bool up) {
    INPUT m = new INPUT { type = 0 }; m.u.mi.flags = right ? (up ? 0x10u : 0x08u) : (up ? 0x04u : 0x02u); Send(m);
  }
  public static void Move(int dx, int dy) {
    INPUT m = new INPUT { type = 0 }; m.u.mi.dx = dx; m.u.mi.dy = dy; m.u.mi.flags = 0x0001; Send(m);
  }
}
"@

# --- Speicher des Originals lesen (nur lesen) ----------------------------------------------------------------------
# Sucht im Adressraum von DOSBox den Datenbereich DGROUP von EM.EXE an der Kennung der Borland-Laufzeit (DGROUP + 4) und
# liest Werte daraus. Die Kennung steht auch in Kopien der Datei (Dateipuffer); die liefert die Funktion ebenfalls, der
# Aufrufer unterscheidet an den Werten (im Programmbild der Datei ist z. B. DGROUP 0x2C4 = 0).

Add-Type @"
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public static class EmMem {
  [StructLayout(LayoutKind.Sequential)] struct MBI { public IntPtr Base, AllocBase; public uint AllocProtect; public IntPtr Size; public uint State, Protect, Type; }
  [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
  [DllImport("kernel32.dll")] static extern IntPtr VirtualQueryEx(IntPtr h, IntPtr addr, out MBI mbi, IntPtr len);
  [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr h, IntPtr addr, byte[] buf, IntPtr n, out IntPtr read);
  // Liefert je Fundstelle der Kennung die Bytes ab DGROUP 0 (Länge len).
  public static List<byte[]> FindDgroup(int pid, byte[] sig, int sigOffset, int len) {
    var hits = new List<byte[]>();
    IntPtr h = OpenProcess(0x0410, false, pid);   // QUERY_INFORMATION | VM_READ
    if (h == IntPtr.Zero) throw new InvalidOperationException("OpenProcess gescheitert");
    try {
      long addr = 0; MBI m;
      while (VirtualQueryEx(h, new IntPtr(addr), out m, new IntPtr(Marshal.SizeOf(typeof(MBI)))) != IntPtr.Zero) {
        long size = m.Size.ToInt64();
        if (m.State == 0x1000 && (m.Protect & 0x04) != 0 && size < (1L << 30)) {   // MEM_COMMIT, PAGE_READWRITE
          var buf = new byte[size]; IntPtr got;
          if (ReadProcessMemory(h, m.Base, buf, new IntPtr(size), out got)) {
            int n = (int)got.ToInt64();
            for (int i = sigOffset; i + sig.Length <= n; i++) {
              if (buf[i] != sig[0]) continue;
              int k = 1; while (k < sig.Length && buf[i + k] == sig[k]) k++;
              if (k < sig.Length) continue;
              int start = i - sigOffset; var dg = new byte[len];
              Array.Copy(buf, start, dg, 0, Math.Min(len, n - start));
              hits.Add(dg);
            }
          }
        }
        addr = m.Base.ToInt64() + size;
      }
    } finally { CloseHandle(h); }
    return hits;
  }
}
"@

# Werte aus DGROUP: je Fundstelle ein Objekt mit den Langwörtern an den Offsets (vorzeichenbehaftet und als Hex).
function Read-EmDgroup([int]$ProcessId, [int[]]$Offsets) {
    $sig = [Text.Encoding]::ASCII.GetBytes('Borland C++ - Copyright 1991 Borland Intl.')
    $len = ($Offsets | Measure-Object -Maximum).Maximum + 4
    foreach ($dg in [EmMem]::FindDgroup($ProcessId, $sig, 4, $len)) {
        $o = [ordered]@{}
        foreach ($off in $Offsets) { $o[('0x{0:X}' -f $off)] = [BitConverter]::ToInt32($dg, $off) }
        [pscustomobject]$o
    }
}

# --- Fenster und Bild ---------------------------------------------------------------------------------------------

Add-Type -ReferencedAssemblies System.Drawing @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
public static class EmSample {
  // Tastet 320 x 240 Spielpixel (jeweils die Mitte) aus dem Fensterbild ab; ox/oy = Bildbereich relativ zum Fenster.
  public static int[] Frame(Bitmap bmp, double ox, double oy, double w, double h) {
    var d = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
    try {
      var all = new int[(d.Stride / 4) * bmp.Height]; Marshal.Copy(d.Scan0, all, 0, all.Length);
      var px = new int[320 * 240];
      for (int y = 0; y < 240; y++) {
        int sy = Math.Min(bmp.Height - 1, (int)(oy + (y + 0.5) * h / 240));
        for (int x = 0; x < 320; x++) {
          int sx = Math.Min(bmp.Width - 1, (int)(ox + (x + 0.5) * w / 320));
          px[y * 320 + x] = all[sy * (d.Stride / 4) + sx];
        }
      }
      return px;
    } finally { bmp.UnlockBits(d); }
  }
  // Unterschied zweier Bilder außerhalb eines Ausschlussrechtecks: oberster, dann linkester Punkt (Spitze des Zeigers).
  public static int[] Diff(int[] a, int[] b, int ex, int ey, int ew, int eh) {
    for (int y = 0; y < 240; y++)
      for (int x = 0; x < 320; x++) {
        if (x >= ex && x < ex + ew && y >= ey && y < ey + eh) continue;
        if (a[y * 320 + x] != b[y * 320 + x]) return new[] { x, y };
      }
    return null;
  }
}
"@

# Bildbereich des Spiels im Client-Bereich: 4:3 eingepasst und zentriert (DOSBox Staging, aspect = auto).
function Get-EmViewport([IntPtr]$Window) {
    $r = New-Object EmWin+RECT
    [EmWin]::GetClientRect($Window, [ref]$r) | Out-Null
    $vw = [Math]::Min($r.R, $r.B * 4 / 3); $vh = $vw * 3 / 4
    $o = New-Object EmWin+POINT; $o.X = [int](($r.R - $vw) / 2); $o.Y = [int](($r.B - $vh) / 2)
    [EmWin]::ClientToScreen($Window, [ref]$o) | Out-Null
    [pscustomobject]@{ X = $o.X; Y = $o.Y; W = $vw; H = $vh }
}

# Fensterbild (ganzes Fenster, unabhängig von Überdeckung) als Bitmap.
function Get-EmWindowBitmap([IntPtr]$Window) {
    $r = New-Object EmWin+RECT
    [EmWin]::GetWindowRect($Window, [ref]$r) | Out-Null
    $bmp = New-Object System.Drawing.Bitmap ($r.R - $r.L), ($r.B - $r.T)
    $g = [System.Drawing.Graphics]::FromImage($bmp); $hdc = $g.GetHdc()
    [EmWin]::PrintWindow($Window, $hdc, 2) | Out-Null
    $g.ReleaseHdc($hdc); $g.Dispose()
    $bmp
}

# Spielbild 320 × 240 aus dem Fensterbild (Mitte jedes Spielpixels abgetastet) als Feld von RGB-Werten.
function Get-EmFrame([IntPtr]$Window) {
    $Window = Resolve-EmWindow $Window
    $vp = Get-EmViewport $Window
    $wr = New-Object EmWin+RECT
    [EmWin]::GetWindowRect($Window, [ref]$wr) | Out-Null
    $bmp = Get-EmWindowBitmap $Window
    try { , [EmSample]::Frame($bmp, $vp.X - $wr.L, $vp.Y - $wr.T, $vp.W, $vp.H) } finally { $bmp.Dispose() }
}

function Save-EmWindowImage([IntPtr]$Window, [string]$Path) {
    $bmp = Get-EmWindowBitmap $Window
    try { $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png) } finally { $bmp.Dispose() }
}

# --- Maus -----------------------------------------------------------------------------------------------------------
# Das Original liest die Maus relativ (Mickeys); absolute Sprünge des Host-Zeigers kommen verschoben an. Deshalb: DOSBox
# fängt die Maus (mouse_capture = onstart), der Zeiger wird erst in die Ecke oben links geschoben (dort klemmt das Spiel)
# und dann mit geeichtem Maßstab relativ an das Ziel bewegt.

$script:Scale = $null   # Host-Zähler je Spielpixel (x, y)
$script:Pos = $null     # vermutete Spielposition des Zeigers
$script:Game = $null
$script:Window = [IntPtr]::Zero   # DOSBox-Fenster des laufenden Starts (Start-EmGame); Ziel jeder Eingabe

# SendInput geht an das Fenster im Vordergrund: vor jedem Klick und jeder Taste prüfen, dass es DOSBox ist. Sonst landen
# Eingaben in einem anderen Programm; der Lauf bricht mit Meldung ab.
# Kennung des Spielfensters: Hat SDL es neu angelegt (Debugger-Build, Wechsel der Bildschirmart), das neue übernehmen.
function Resolve-EmWindow([IntPtr]$Window) {
    if ([EmWin]::IsWindow($Window) -or -not $script:Game -or $Window -ne $script:Game.Window) { return $Window }
    $now = [EmWin]::WindowOf($script:Game.Proc.Id, 'PDCurses')
    if ($now -eq [IntPtr]::Zero) { return $Window }
    $script:Game.Window = $now; $script:Window = $now
    return $now
}

function Assert-EmFocus {
    # Ohne Fenster (außerhalb von Start-EmGame) gibt es kein sicheres Ziel: abbrechen statt blind einzugeben.
    if ($script:Window -eq [IntPtr]::Zero) { throw 'Kein DOSBox-Fenster (Eingabe außerhalb von Start-EmGame)' }
    $fg = [EmWin]::GetForegroundWindow()
    if ($fg -ne $script:Window -and $fg -ne [IntPtr]::Zero -and
        [EmWin]::ProcessOf($fg) -eq [EmWin]::ProcessOf($script:Window)) {
        # Debugger-Build: SDL legt das Spielfenster beim Wechsel der Bildschirmart neu an (neue Kennung), und das
        # Debugger-Fenster desselben Prozesses kann sich nach vorn holen. Das sichtbare Spielfenster übernehmen.
        $now = [EmWin]::WindowOf([EmWin]::ProcessOf($script:Window), 'PDCurses')
        if ($now -ne [IntPtr]::Zero -and $now -ne $script:Window) {
            $script:Window = $now
            if ($script:Game) { $script:Game.Window = $now }
        }
        # Windows gibt den Vordergrund nur nach einer Eingabe ab: Alt tippen (geht an das Fenster desselben Prozesses vorn).
        for ($i = 0; $i -lt 5 -and $fg -ne $script:Window; $i++) {
            [EmWin]::VKey(0x12, 0x38, $false); [EmWin]::VKey(0x12, 0x38, $true)
            [EmWin]::SetForegroundWindow($script:Window) | Out-Null; Start-Sleep -Milliseconds 150
            $fg = [EmWin]::GetForegroundWindow()
        }
    }
    if ($fg -ne $script:Window) {
        $t = ''
        if ($fg -ne [IntPtr]::Zero) {
            $fp = Get-Process -Id ([EmWin]::ProcessOf($fg)) -ErrorAction SilentlyContinue
            $t = " (vorn: Prozess $([EmWin]::ProcessOf($fg)) $($fp.ProcessName), Titel '$($fp.MainWindowTitle)')"
        }
        throw "DOSBox-Fenster ist nicht vorn (Fokus verloren)$t"
    }
}

function Move-EmRaw([int]$Dx, [int]$Dy) {
    # in kleinen Schritten, damit DOSBox nichts verschluckt
    $steps = [Math]::Max(1, [Math]::Ceiling([Math]::Max([Math]::Abs($Dx), [Math]::Abs($Dy)) / 50))
    $sx = 0; $sy = 0
    for ($i = 1; $i -le $steps; $i++) {
        $nx = [int][Math]::Round($Dx * $i / $steps); $ny = [int][Math]::Round($Dy * $i / $steps)
        [EmWin]::Move($nx - $sx, $ny - $sy); $sx = $nx; $sy = $ny
        Start-Sleep -Milliseconds 15
    }
}

function Reset-EmMouse {
    Move-EmRaw -1200 -1200
    Start-Sleep -Milliseconds 300
    $script:Pos = @(0, 0)
}

# Lage des Zeigers: Unterschied zweier Bilder außerhalb eines Ausschlussrechtecks; die Spitze ist der kleinste Punkt.
function Find-EmPointer([int[]]$Before, [int[]]$After, [int]$ExX, [int]$ExY, [int]$ExW, [int]$ExH) {
    $p = [EmSample]::Diff($Before, $After, $ExX, $ExY, $ExW, $ExH)
    if ($null -eq $p) { return $null }
    @($p[0], $p[1])
}

# Eichung: Ecke, Bild, Schritt (+Dx, +Dy) Host-Zähler, Bild, Lage des Zeigers → Zähler je Pixel.
function Initialize-EmMouse([IntPtr]$Window, [int]$Dx = 200, [int]$Dy = 150) {
    Reset-EmMouse
    $a = Get-EmFrame $Window
    Move-EmRaw $Dx $Dy
    Start-Sleep -Milliseconds 400
    $b = Get-EmFrame $Window
    $p = Find-EmPointer $a $b 0 0 24 24
    if ($null -eq $p -or $p[0] -le 0 -or $p[1] -le 0) { throw "Eichung der Maus gescheitert (Zeiger nicht gefunden)" }
    $script:Scale = @(($Dx / $p[0]), ($Dy / $p[1]))
    $script:Pos = $p
    Write-Host ("Maus geeicht: {0:N3} x {1:N3} Zähler je Pixel, Zeiger bei ({2}|{3})" -f $script:Scale[0], $script:Scale[1], $p[0], $p[1])
}

# Zähler je Pixel der letzten Eichung (x, y).
function Get-EmMouseScale { @($script:Scale) }

function Move-EmPointer([int]$X, [int]$Y) {
    if ($null -eq $script:Scale) { throw "Maus nicht geeicht" }
    Reset-EmMouse
    Move-EmRaw ([int][Math]::Round($X * $script:Scale[0])) ([int][Math]::Round($Y * $script:Scale[1]))
    Start-Sleep -Milliseconds 250
    $script:Pos = @($X, $Y)
}

function Invoke-EmClick([int]$X, [int]$Y, [switch]$Right, [int]$HoldMs = 150) {
    Assert-EmFocus
    Move-EmPointer $X $Y
    Assert-EmFocus
    [EmWin]::Button($Right.IsPresent, $false); Start-Sleep -Milliseconds $HoldMs
    [EmWin]::Button($Right.IsPresent, $true); Start-Sleep -Milliseconds 200
}

# --- Bildschirme erkennen -------------------------------------------------------------------------------------------
# Je Bildschirm einige Punkte (x, y, RGB) des Originalbilds, gemessen an DOSBox Staging 0.83.1 (Probe 07.12.2026). Nur Farbwerte,
# keine Bildausschnitte. Toleranz je Kanal, weil das Fensterbild skaliert ist.

$script:Screens = [ordered]@{
    Titel           = @(@(2, 2, 0x060B3E), @(160, 4, 0x0648B1), @(40, 25, 0xE1E9F0))
    Handbuchfrage   = @(@(2, 2, 0x000000), @(3, 100, 0x4E0708), @(160, 40, 0x81A6CE))
    Spielvorbereitung = @(@(2, 2, 0x6185A7), @(160, 4, 0x9DC4F1), @(200, 60, 0xB3EDF6), @(10, 60, 0x81A6CE))
    Laden           = @(@(2, 2, 0x2E4F6B), @(160, 4, 0xE5EDFF), @(160, 180, 0x5F3305), @(100, 60, 0x416382))
    # Rand links, Lücke zwischen den Kacheln, Linie über den kleinen Kacheln: unabhängig davon, welche große Kachel gewählt
    # (gelb umrandet) ist (Probe 10.12.2026).
    Hauptmenue      = @(@(2, 2, 0x65A2FC), @(160, 4, 0xF2FBFF), @(3, 100, 0x2E4F6B), @(158, 140, 0x658DB1), @(160, 198, 0xE5EDFF))
    # Frage mit zwei Fragezeichen-Feldern und zwei Knöpfen, rechts die Verneinung: „DEB-Pokal-Auslosung live verfolgen?“
    # (Aber klar / Kein Gedanke; Probe 11.12.2026, FILE52 am 7. Tag), „und tschüß…“ (Leider ja / Kein Gedanke), Angebot im
    # Transfermarkt (Na gut / Nein!). Gegenprobe an den Rohbildern des Referenz-Repos: nur solche Fragen.
    Frage           = @(@(92, 124, 0x618231), @(228, 124, 0x618231), @(130, 108, 0xF3C271))
}

function Test-EmColor([int]$Argb, [int]$Rgb, [int]$Tol = 16) {
    foreach ($s in 16, 8, 0) {
        if ([Math]::Abs((($Argb -shr $s) -band 255) - (($Rgb -shr $s) -band 255)) -gt $Tol) { return $false }
    }
    $true
}

# Name des erkannten Bildschirms oder $null.
function Get-EmScreen([int[]]$Frame) {
    foreach ($k in $script:Screens.Keys) {
        $ok = $true
        foreach ($p in $script:Screens[$k]) { if (-not (Test-EmColor $Frame[$p[1] * 320 + $p[0]] $p[2])) { $ok = $false; break } }
        if ($ok) { return $k }
    }
    $null
}

# Fenster „Vertragsverhandlung“ (Saisonwechsel, Kaderliste dahinter): Rahmen ab x = 3, Höhe je nach Spielerzeile. Erkannt an
# der oberen Kante (Fensterbild 0x81A6CE, im DOSBox-Foto 0x92B2C2, über die ganze Breite) und am Titel (Fensterbild 0xA09581,
# Foto 0xB2A282) 5–13 Zeilen darunter; erwartet ein Bild von Get-EmFrame. Rückgabe: y der Kante
# oder -1. „Mach ich!“ liegt bei (38 | y + 56), „Abbruch“ bei (117 | y + 56) (vermessen am Original, Bild 320 × 240).
function Find-EmNegotiation([int[]]$Frame) {
    for ($y = 0; $y -lt 180; $y++) {
        $edge = $true
        for ($x = 6; $x -le 158; $x += 8) { if (-not (Test-EmColor $Frame[$y * 320 + $x] 0x81A6CE)) { $edge = $false; break } }
        if (-not $edge) { continue }
        $title = 0
        for ($t = $y + 5; $t -le $y + 13; $t++) {
            for ($x = 20; $x -le 160; $x++) { if (Test-EmColor $Frame[$t * 320 + $x] 0xA09581) { $title++ } }
        }
        if ($title -ge 40) { return $y }
    }
    -1
}

# Wartet, bis einer der Bildschirme erscheint; gibt dessen Namen zurück oder wirft nach Ablauf.
# Mitschnitt im Debugger (mitschnitt.ps1): Jeder Halt friert die Emulation ein, ein Tag läuft dann viele Minuten. Solange
# der Treiber Halte meldet (Zähler in der Statusdatei ändert sich), gilt das Spiel als beschäftigt: Wartezeiten laufen nicht
# ab und ein Bild gilt nicht als ruhig.
$script:BusyFile = $null; $script:BusyCount = ''; $script:BusyAt = [Diagnostics.Stopwatch]::StartNew()
function Set-EmBusyFile([string]$Path) { $script:BusyFile = $Path; $script:BusyCount = ''; $script:BusyAt.Restart() }
function Test-EmBusy([double]$QuietSec = 2.0) {
    if (-not $script:BusyFile) { return $false }
    $c = try { [IO.File]::ReadAllText($script:BusyFile) } catch { $script:BusyCount }
    if ($c -ne $script:BusyCount) { $script:BusyCount = $c; $script:BusyAt.Restart() }
    return $script:BusyAt.Elapsed.TotalSeconds -lt $QuietSec
}

function Wait-EmScreen([IntPtr]$Window, [string[]]$Names, [int]$TimeoutSec = 30) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while ($sw.Elapsed.TotalSeconds -lt $TimeoutSec) {
        if (Test-EmBusy) { $sw.Restart() }
        $s = Get-EmScreen (Get-EmFrame $Window)
        if ($s -and $Names -contains $s) { return $s }
        Start-Sleep -Milliseconds 400
    }
    throw ("Zeitüberschreitung: nach {0} s keiner von [{1}] erkannt (zuletzt: {2})" -f $TimeoutSec, ($Names -join ', '), $s)
}

# Zeilen der Dateiliste im Laden-Dialog mit gelber Schrift (Spielstände). Zeilenhöhe 7, Marker der Zeile r bei y = 55 + 7r
# (Remake SaveLoadScreen, Datei 0x5E2C7 ff.); die Schrift steht bei y = 56 + 7r bis 61 + 7r (an DOSBox gemessen, Probe
# 07.12.2026); drei Spalten zu 80 Pixeln ab x = 46.
function Find-EmSaveRows([int[]]$Frame) {
    $rows = @()
    for ($col = 0; $col -lt 3; $col++) {
        for ($row = 0; $row -lt 16; $row++) {
            $y0 = 56 + 7 * $row; $hit = $false
            for ($y = $y0; $y -lt $y0 + 6 -and -not $hit; $y++) {
                for ($x = 46 + 80 * $col; $x -lt 120 + 80 * $col; $x++) {
                    $c = $Frame[$y * 320 + $x]
                    if (((($c -shr 16) -band 255) -gt 180) -and ((($c -shr 8) -band 255) -gt 150) -and (($c -band 255) -lt 90)) { $hit = $true; break }
                }
            }
            if ($hit) { $rows += , @($col, $row) }
        }
    }
    , $rows
}

# --- Tasten ---------------------------------------------------------------------------------------------------------

function Send-EmKey([uint16]$Scan, [switch]$Extended, [uint16[]]$With = @()) {
    Assert-EmFocus
    foreach ($m in $With) { [EmWin]::Key($m, $false, $false); Start-Sleep -Milliseconds 40 }
    [EmWin]::Key($Scan, $Extended.IsPresent, $false); Start-Sleep -Milliseconds 80
    [EmWin]::Key($Scan, $Extended.IsPresent, $true); Start-Sleep -Milliseconds 40
    foreach ($m in $With) { [EmWin]::Key($m, $false, $true); Start-Sleep -Milliseconds 40 }
}

# --- Bildvergleich und Bildschirmfoto ------------------------------------------------------------------------------

# Zahl der unterschiedlichen Spielpixel zweier Bilder.
function Compare-EmFrame([int[]]$A, [int[]]$B) {
    $n = 0
    for ($i = 0; $i -lt $A.Length; $i++) { if ($A[$i] -ne $B[$i]) { $n++ } }
    $n
}

# Wartet, bis sich das Bild nicht mehr ändert (zwei Abtastungen im Abstand $StepMs gleich); gibt das Bild zurück.
# Mit $Unlike wartet sie zuerst, bis sich das Bild von $Unlike unterscheidet (mehr als $MinDiff Pixel).
function Wait-EmStable([IntPtr]$Window, [int]$TimeoutSec = 30, [int[]]$Unlike = $null, [int]$MinDiff = 200, [int]$StepMs = 700) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $prev = Get-EmFrame $Window
    while ($sw.Elapsed.TotalSeconds -lt $TimeoutSec) {
        Start-Sleep -Milliseconds $StepMs
        $cur = Get-EmFrame $Window
        $changed = ($null -eq $Unlike) -or ((Compare-EmFrame $cur $Unlike) -gt $MinDiff)
        if (Test-EmBusy) { $sw.Restart(); $prev = $cur; continue }
        if ($changed -and (Compare-EmFrame $cur $prev) -eq 0) { return , $cur }
        $prev = $cur
    }
    throw ("Zeitüberschreitung: Bild nach {0} s nicht ruhig{1}" -f $TimeoutSec, $(if ($Unlike) { ' bzw. unverändert' } else { '' }))
}

# DOSBox-Bildschirmfoto (Strg+F5, roh 320 × 240) nach $Target kopieren; Zeiger vorher unten rechts aus dem Bild.
function Save-EmShot([IntPtr]$Window, [string]$CaptureDir, [string]$Target, [switch]$KeepPointer) {
    if (-not $KeepPointer) { Move-EmPointer 319 239; Start-Sleep -Milliseconds 700 }
    $before = @(Get-ChildItem $CaptureDir -Filter *.png -ErrorAction SilentlyContinue).Count
    Send-EmKey 0x3F -With 0x1D
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while (@(Get-ChildItem $CaptureDir -Filter *.png -ErrorAction SilentlyContinue).Count -le $before) {
        if ($sw.Elapsed.TotalSeconds -gt 10) { throw 'DOSBox hat kein Bildschirmfoto geschrieben' }
        Start-Sleep -Milliseconds 200
    }
    Start-Sleep -Milliseconds 300
    $img = Get-ChildItem $CaptureDir -Filter *.png | Sort-Object LastWriteTime | Select-Object -Last 1
    Copy-Item $img.FullName $Target
}

# --- Start und Laden ------------------------------------------------------------------------------------------------

# Prüft DOS-Datum (MM/TT/JJJJ), DOS-Uhrzeit (hh:mm:ss) und Pfade, bevor sie in die Autoexec geschrieben werden: nur gültige
# Werte im festen Muster, in Pfaden keine Anführungszeichen und keine Zeilenumbrüche (sonst entstünden zusätzliche Befehle).
# Leere Uhr/leeres Datum bedeuten „Uhr des Rechners“.
function Assert-EmStartValues([string]$DosDate = '', [string]$DosTime = '', [string[]]$Paths = @()) {
    $inv = [Globalization.CultureInfo]::InvariantCulture
    $none = [Globalization.DateTimeStyles]::None
    $d = [datetime]::MinValue
    # \z statt $: $ ließe ein abschließendes \n durch. DOS kennt nur die Jahre 1980–2099 (Befehl date, OriginalClock im Remake).
    if ($DosDate -and -not ($DosDate -match '^\d{2}/\d{2}/\d{4}\z' -and [datetime]::TryParseExact($DosDate, 'MM/dd/yyyy', $inv, $none, [ref]$d) -and
            $d.Year -ge 1980 -and $d.Year -le 2099)) {
        throw "DOS-Datum ungültig (erwartet MM/TT/JJJJ, Jahr 1980–2099): '$DosDate'"
    }
    if ($DosTime -and -not ($DosTime -match '^\d{2}:\d{2}:\d{2}\z' -and [datetime]::TryParseExact($DosTime, 'HH:mm:ss', $inv, $none, [ref]$d))) {
        throw "DOS-Uhrzeit ungültig (erwartet hh:mm:ss): '$DosTime'"
    }
    foreach ($p in $Paths) {
        if ($p -match '["\r\n]') { throw "Pfad mit Anführungszeichen oder Zeilenumbruch: '$p'" }
    }
}

# Nächste DOS-Uhrzeit nach einer Handbuchfrage: 10 s später. Gleiche Uhr ergäbe dieselbe Frage (Zufallsstart aus der
# DOS-Uhr, docs/analyse/dosbox-probe.md); ohne feste Uhr bleibt sie leer.
function Get-EmNextDosTime([string]$DosTime) {
    if (-not $DosTime) { return '' }
    $t = [datetime]::ParseExact($DosTime, 'HH:mm:ss', [Globalization.CultureInfo]::InvariantCulture)
    # Das Datum bleibt beim Neustart gleich: über Mitternacht passten Uhr und Datum nicht mehr zusammen.
    if ($t.AddSeconds(10).Date -ne $t.Date) { throw "DOS-Uhr $DosTime + 10 s geht über Mitternacht; früher starten oder Datum anpassen." }
    $t.AddSeconds(10).ToString('HH:mm:ss')
}

# Protokollzeile mit der DOS-Uhr des erfolgreichen Starts (nach eventuellen Sprüngen über Handbuchfragen).
function Format-EmStartClock([string]$DosDate, [string]$DosTime, [int]$Attempt) {
    $d = if ($DosDate) { $DosDate } else { 'Datum des Rechners' }
    $t = if ($DosTime) { $DosTime } else { 'Uhr des Rechners' }
    "Startuhr: $d $t (Lauf $Attempt)"
}

# Startet DOSBox mit EM.EXE und lädt den Spielstand bis zum Hauptmenü. Ergebnis: Objekt mit Proc, Window, Run, Captures
# oder $null bei Handbuchfrage (Aufrufer startet neu). Bei Fehlern wirft die Funktion; Prozess und Fenster stehen dann in
# $State.Proc und $State.Window, damit der Aufrufer ein Fensterbild sichern und DOSBox beenden kann.
function Start-EmGame {
    param(
        [string]$SaveGame = '', [Parameter(Mandatory)] [string]$GameData,
        [Parameter(Mandatory)] [string]$DosBox, [Parameter(Mandatory)] [string]$Run,
        [string]$DosDate = '', [string]$DosTime = '', [hashtable]$State = @{}, [scriptblock]$Log = { param($t) Write-Host $t },
        # Ohne Laden: zurück in der Spielvorbereitung (Maus geeicht), z. B. für Abläufe eines neuen Spiels. Ein trotzdem
        # genannter Spielstand liegt nur als Platzhalter auf D:, damit „sichern“ ihn überschreiben kann.
        [switch]$NoLoad,
        # Wartezeit zwischen erkanntem Titelbild und Klick (ms); verschiebt srand Nr. 2 (docs/analyse/dosbox-verlauf.md).
        [int]$TitleDelayMs = 500,
        # DOSBox mit Debugger (Spielfenster neben dem Debugger-Fenster): $OnStart bekommt den DOSBox-Prozess, sobald er läuft;
        # Alt+Pause bricht nach dem Titelbild in den Debugger ein; weiter, sobald die Datei $DebuggerReady „laeuft“ meldet
        # (mitschnitt.ps1).
        [switch]$Debugger, [scriptblock]$OnStart = $null, [string]$DebuggerReady = ''
    )
    $name = if ($SaveGame) { [IO.Path]::GetFileName($SaveGame) } else { '' }
    if (($name -or -not $NoLoad) -and $name -notmatch '^[A-Za-z0-9_~-]{1,8}\.HOK$') { throw "Spielstand braucht einen DOS-Namen 8.3 mit Endung .HOK: $name" }
    Assert-EmStartValues $DosDate $DosTime @($GameData, $Run)
    $script:Window = [IntPtr]::Zero
    New-Item -ItemType Directory -Force "$Run\C", "$Run\D", "$Run\bilder" | Out-Null
    Copy-Item -Recurse "$GameData\*" "$Run\C\"
    if ($name) { Copy-Item $SaveGame "$Run\D\$($name.ToUpperInvariant())" }
    $clock = @()
    if ($DosDate) { $clock += "date $DosDate" }
    if ($DosTime) { $clock += "time $DosTime" }
    @(
        '[sdl]', 'fullscreen = false',
        '[mouse]', 'mouse_capture = onstart', 'mouse_raw_input = true',
        '[capture]', "capture_dir = $Run\bilder", 'default_image_capture_formats = raw',
        '[autoexec]'
    ) + $clock + @("mount c `"$Run\C`"", "mount d `"$Run\D`"", 'c:', 'em.exe', 'exit') |
        Set-Content -Encoding ascii "$Run\em.conf"

    & $Log 'DOSBox starten'
    # Ohne Debugger kein Log-Konsolenfenster (--noconsole): Mit Windows Terminal als Standardterminal läge es vorn („Fokus
    # verloren“), mit dem Konsolenhost wäre es MainWindowHandle statt des Spielfensters. Der Debugger-Build braucht die
    # Konsole: dort läuft der Debugger („PDCurses“).
    $dosArgs = "--noprimaryconf --nolocalconf --conf `"$Run\em.conf`""
    if (-not $Debugger) { $dosArgs = "--noconsole $dosArgs" }
    $proc = Start-Process $DosBox -ArgumentList $dosArgs -PassThru
    $State.Proc = $proc
    if ($OnStart) { & $OnStart $proc }
    # Spielfenster: sichtbares Fenster des Prozesses außer dem Debugger, erst mit Client-Fläche > 0 und 0,5 s unverändert. SDL
    # legt das Fenster beim Start neu an; ein zu früh genommenes hat Größe 0 (Fensterbild scheitert) oder verschwindet.
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $h = [IntPtr]::Zero; $seen = [IntPtr]::Zero; $since = [Diagnostics.Stopwatch]::StartNew()
    while ($h -eq 0 -and $sw.Elapsed.TotalSeconds -lt 20) {
        Start-Sleep -Milliseconds 200
        if ($proc.HasExited) { throw "DOSBox beendet sich beim Start (Rückgabe $($proc.ExitCode))" }
        $w = [EmWin]::WindowOf($proc.Id, 'PDCurses')
        $r = New-Object EmWin+RECT
        if ($w -eq 0 -or -not [EmWin]::GetClientRect($w, [ref]$r) -or $r.R -le 0 -or $r.B -le 0) { $w = [IntPtr]::Zero }
        if ($w -ne $seen) { $seen = $w; $since.Restart() }
        elseif ($w -ne 0 -and $since.ElapsedMilliseconds -ge 500) { $h = $w }
    }
    if ($Debugger -and $h -ne 0) {
        [EmWin]::SetForegroundWindow($h) | Out-Null; Start-Sleep -Milliseconds 300
    }
    if ($h -eq 0) { throw 'DOSBox-Fenster erscheint nicht' }
    $State.Window = $h
    $script:Window = $h

    # [Beleg] Die Handbuchfrage kommt beim Programmstart mit Wahrscheinlichkeit 1/3 (docs/reverse-engineering.md,
    # „Kopierschutz“), je nach Lauf vor oder nach dem Titelbild. Sie wird nicht beantwortet: Rückgabe $null, Neustart.
    $s = Wait-EmScreen $h @('Titel', 'Handbuchfrage') 40
    if ($s -eq 'Handbuchfrage') { return $null }
    & $Log 'Titelbild'
    $delay = $TitleDelayMs
    if ($Debugger -and $DebuggerReady) {
        # Einbruch erst nach erkanntem Titelbild: im Halt steht die emulierte Zeit, der Abstand Titelbild → Klick (und damit
        # srand Nr. 2) bleibt wie ohne Debugger. Früher eingebrochen, stünde das Titelbild beim Weiterlaufen schon und würde
        # später erkannt (srand Nr. 2 eine Sekunde später).
        Assert-EmFocus
        # Alt+Pause; SDL erkennt Pause am Scancode 0x45, Alt am Scancode 0x38. Der Treiber erkennt den Halt (auch wenn er
        # EM.EXE erst danach findet), setzt die Haltepunkte und läuft mit F5 weiter („laeuft“).
        [EmWin]::VKey(0x12, 0x38, $false); [EmWin]::VKey(0x13, 0x45, $false); Start-Sleep -Milliseconds 80
        [EmWin]::VKey(0x13, 0x45, $true); [EmWin]::VKey(0x12, 0x38, $true)
        & $Log 'Debugger: Einbruch mit Alt+Pause'
        $w = [Diagnostics.Stopwatch]::StartNew()
        while ((Get-Content -Raw -ErrorAction SilentlyContinue $DebuggerReady) -ne 'laeuft') {
            if ($w.Elapsed.TotalSeconds -gt 60) { throw 'Mitschnitt-Treiber setzt nach dem Einbruch nicht fort' }
            Start-Sleep -Milliseconds 10
        }
        $resume = [Diagnostics.Stopwatch]::StartNew()
        # Das Loslassen von Alt erreicht im Halt den DOS-Rechner nicht (BIOS 0x417 Bit 3 bliebe gesetzt): einmal Alt tippen.
        [EmWin]::SetForegroundWindow($h) | Out-Null; Start-Sleep -Milliseconds 100; Assert-EmFocus
        [EmWin]::VKey(0x12, 0x38, $false); Start-Sleep -Milliseconds 60; [EmWin]::VKey(0x12, 0x38, $true)
        & $Log 'Debugger: Haltepunkte gesetzt, Emulation läuft'
        # Laufzeit vor dem Halt (≈ 0,1 s) und seit dem Weiterlaufen von der Pause abziehen.
        $delay = [Math]::Max(0, $TitleDelayMs - 100 - [int]$resume.ElapsedMilliseconds)
    }
    Start-Sleep -Milliseconds $delay
    Assert-EmFocus
    & $Log 'Klick aufs Titelbild'
    [EmWin]::Button($false, $false); Start-Sleep -Milliseconds 150; [EmWin]::Button($false, $true)

    $s = Wait-EmScreen $h @('Handbuchfrage', 'Spielvorbereitung') 30
    if ($s -eq 'Handbuchfrage') { return $null }
    & $Log 'Spielvorbereitung'
    Start-Sleep -Milliseconds 500
    Initialize-EmMouse $h
    if ($NoLoad) { return [pscustomobject]@{ Proc = $proc; Window = $h; Run = $Run; Captures = "$Run\bilder"; Name = $name } }

    # Laden-Dialog: Klick aufs Logo oben (das Notizbuch reagiert in der Spielvorbereitung nicht).
    Invoke-EmClick 160 18
    Wait-EmScreen $h @('Laden') 15 | Out-Null
    & $Log 'Laden-Dialog'
    Start-Sleep -Seconds 1   # direkt nach dem Öffnen nimmt der Dialog keinen Klick an
    Invoke-EmClick 258 213 -HoldMs 300   # Laufwerk D: (Knopf „D:“, obere Reihe rechts)
    Start-Sleep -Seconds 2
    Reset-EmMouse; Start-Sleep -Milliseconds 300
    $rows = Find-EmSaveRows (Get-EmFrame $h)
    if ($rows.Count -ne 1) { throw "Laufwerk D: zeigt $($rows.Count) Spielstände statt einem" }
    $x = 60 + 80 * $rows[0][0]; $y = 58 + 7 * $rows[0][1]
    & $Log ("Spielstand in Spalte {0}, Zeile {1}" -f $rows[0][0], $rows[0][1])
    Invoke-EmClick $x $y -HoldMs 300; Start-Sleep -Milliseconds 800   # erster Klick übernimmt den Namen,
    Invoke-EmClick $x $y -HoldMs 300                                   # zweiter lädt (em.exe 0x5E66A)

    Wait-EmScreen $h @('Hauptmenue') 40 | Out-Null
    & $Log 'Hauptmenü'
    $script:Game = [pscustomobject]@{ Proc = $proc; Window = $h; Run = $Run; Captures = "$Run\bilder"; Name = $name }
    $script:Game
}

Export-ModuleMember -Function *-Em*
