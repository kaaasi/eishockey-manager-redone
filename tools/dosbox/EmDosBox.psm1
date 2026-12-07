# Steuerung des Originals (EM.EXE) in DOSBox Staging unter Windows: Fenster, Maus, Tasten, Bilder.
# Enthält keine Originaldaten. Aufruf über pflichtprobe.ps1; Anleitung in README.md.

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
  static void Send(INPUT i) { SendInput(1, new[] { i }, Marshal.SizeOf(typeof(INPUT))); }
  public static void Key(ushort scan, bool ext, bool up) {
    INPUT k = new INPUT { type = 1 }; k.u.ki.scan = scan; k.u.ki.flags = 0x0008u | (ext ? 1u : 0u) | (up ? 2u : 0u); Send(k);
  }
  public static void Button(bool right, bool up) {
    INPUT m = new INPUT { type = 0 }; m.u.mi.flags = right ? (up ? 0x10u : 0x08u) : (up ? 0x04u : 0x02u); Send(m);
  }
  public static void Move(int dx, int dy) {
    INPUT m = new INPUT { type = 0 }; m.u.mi.dx = dx; m.u.mi.dy = dy; m.u.mi.flags = 0x0001; Send(m);
  }
}
"@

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

function Move-EmPointer([int]$X, [int]$Y) {
    if ($null -eq $script:Scale) { throw "Maus nicht geeicht" }
    Reset-EmMouse
    Move-EmRaw ([int][Math]::Round($X * $script:Scale[0])) ([int][Math]::Round($Y * $script:Scale[1]))
    Start-Sleep -Milliseconds 250
    $script:Pos = @($X, $Y)
}

function Invoke-EmClick([int]$X, [int]$Y, [switch]$Right, [int]$HoldMs = 150) {
    Move-EmPointer $X $Y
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
    Hauptmenue      = @(@(2, 2, 0x65A2FC), @(160, 4, 0xF2FBFF), @(100, 60, 0xE5C81E), @(300, 60, 0xE41E18))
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

# Wartet, bis einer der Bildschirme erscheint; gibt dessen Namen zurück oder wirft nach Ablauf.
function Wait-EmScreen([IntPtr]$Window, [string[]]$Names, [int]$TimeoutSec = 30) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while ($sw.Elapsed.TotalSeconds -lt $TimeoutSec) {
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
    foreach ($m in $With) { [EmWin]::Key($m, $false, $false); Start-Sleep -Milliseconds 40 }
    [EmWin]::Key($Scan, $Extended.IsPresent, $false); Start-Sleep -Milliseconds 80
    [EmWin]::Key($Scan, $Extended.IsPresent, $true); Start-Sleep -Milliseconds 40
    foreach ($m in $With) { [EmWin]::Key($m, $false, $true); Start-Sleep -Milliseconds 40 }
}

Export-ModuleMember -Function *-Em*
