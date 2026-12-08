<#
.SYNOPSIS
  Spielt im Original (EM.EXE in DOSBox Staging) nach dem Laden eines *.HOK-Spielstands eine Schrittliste ab: Klicks, Warten,
  Bildschirmfotos, Seitenfolgen.

.DESCRIPTION
  Start und Laden wie pflichtprobe.ps1 (Start-EmGame), danach die Schritte der Ablaufdatei. Je Lauf ein neuer DOSBox-Start.
  Maus und Tastatur werden per SendInput eingespielt: das DOSBox-Fenster muss vorn bleiben, Maus und Tastatur während des
  Laufs nicht anfassen. Schritte und Beispiele: tools/dosbox/README.md, Abläufe unter tools/dosbox/ablaeufe/.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File tools\dosbox\ablauf.ps1 -Ablauf statistik-kacheln `
    -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\FILE85.HOK
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string]$SaveGame,
    # Name einer Datei unter tools/dosbox/ablaeufe/ (ohne .txt) oder Pfad einer Ablaufdatei
    [Parameter(Mandatory)] [string]$Ablauf,
    [string]$GameData = 'C:\Github-Repos\eishockey-manager-referenz\original\gamedata',
    [string]$OutDir = (Join-Path $env:LOCALAPPDATA ('em-dosbox\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))),
    [string]$DosBox = (Join-Path $env:LOCALAPPDATA 'Programs\DOSBox Staging\dosbox.exe'),
    # Feste DOS-Uhr: gleicher Zufallsstart des Originals (docs/analyse/dosbox-probe.md); 08:00:10 ohne Handbuchfrage erprobt.
    [string]$DosDate = '09/10/1993',
    [string]$DosTime = '08:00:10',
    [int]$MaxAttempts = 5
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'EmDosBox.psm1') -Force

$file = if (Test-Path $Ablauf) { $Ablauf } else { Join-Path $PSScriptRoot "ablaeufe\$Ablauf.txt" }
foreach ($p in $SaveGame, $DosBox, (Join-Path $GameData 'em.exe'), $file) { if (-not (Test-Path $p)) { throw "Nicht gefunden: $p" } }

# Schrittliste lesen und vorab prüfen (Tippfehler sollen nicht erst nach dem Laden auffallen).
$known = @{ klick = 2; rechts = 2; warte = 1; ruhe = 0; foto = 1; seiten = 2; film = 2; pause = 1; taste = 1 }
$steps = @()
$n = 0
foreach ($raw in Get-Content -Encoding UTF8 $file) {
    $n++
    $line = ($raw -replace '#.*$', '').Trim()
    if (-not $line) { continue }
    $t = @($line -split '\s+')
    if (-not $known.ContainsKey($t[0])) { throw "${file}:${n}: unbekannter Schritt '$($t[0])'" }
    if ($t.Count - 1 -lt $known[$t[0]]) { throw "${file}:${n}: '$($t[0])' braucht $($known[$t[0]]) Angaben" }
    $steps += , @{ Line = $n; Cmd = $t[0]; Args = @($t | Select-Object -Skip 1) }
}

$total = [Diagnostics.Stopwatch]::StartNew()
New-Item -ItemType Directory -Force $OutDir | Out-Null
$log = Join-Path $OutDir 'protokoll.txt'
function Write-Step([string]$Text) {
    $line = '{0,6:N1} s  {1}' -f $total.Elapsed.TotalSeconds, $Text
    Write-Host $line
    Add-Content -Encoding UTF8 $log $line
}

# Seitenfolge: je Seite ruhiges Bild abwarten, Foto <name>_NN, dann Klick (Standard rechts in die Bildmitte) und auf ein
# anderes Bild warten; Ende, sobald das Hauptmenü erscheint (wird mit fotografiert) oder nach $Max Seiten.
function Invoke-Pages($Game, [string]$Name, [int]$Max, [string]$Button = 'rechts', [int]$X = 160, [int]$Y = 120) {
    $frame = Wait-EmStable $Game.Window 60
    for ($i = 1; $i -le $Max; $i++) {
        $target = Join-Path $OutDir ('{0}_{1:D2}.png' -f $Name, $i)
        Save-EmShot $Game.Window $Game.Captures $target
        $screen = Get-EmScreen (Get-EmFrame $Game.Window)   # frisches Bild: das ruhige kann noch aus einer Blende stammen
        Write-Step ("Seite {0}: {1}{2}" -f $i, [IO.Path]::GetFileName($target), $(if ($screen) { " ($screen)" } else { '' }))
        if ($screen -eq 'Hauptmenue') { return }
        Invoke-EmClick $X $Y -Right:($Button -eq 'rechts')
        $frame = Wait-EmStable $Game.Window 120 -Unlike $frame
    }
    Write-Step "Seitenfolge nach $Max Seiten abgebrochen (Hauptmenü nicht erreicht)"
}

# Zwischenbildschirme ohne Eingabe (Tagesablauf, Spiele): Fensterbild <name>_NN.png bei jeder deutlichen Änderung, bis das
# Bild $QuietSec Sekunden ruhig ist oder $MaxSec vergangen sind. Fensterbilder statt DOSBox-Fotos, damit während des Ablaufs
# keine Taste ans Spiel geht.
function Invoke-Film($Game, [string]$Name, [int]$MaxSec, [int]$QuietSec = 4) {
    Move-EmPointer 319 239
    $sw = [Diagnostics.Stopwatch]::StartNew(); $quiet = [Diagnostics.Stopwatch]::StartNew()
    $last = $null; $prev = $null; $k = 0
    while ($sw.Elapsed.TotalSeconds -lt $MaxSec) {
        $cur = Get-EmFrame $Game.Window
        if ($prev -and (Compare-EmFrame $cur $prev) -gt 0) { $quiet.Restart() }
        if (-not $last -or (Compare-EmFrame $cur $last) -gt 3000) {
            $k++; Save-EmWindowImage $Game.Window (Join-Path $OutDir ('{0}_{1:D2}.png' -f $Name, $k)); $last = $cur
            $s = Get-EmScreen $cur
            Write-Step ("Bild {0}_{1:D2}{2}" -f $Name, $k, $(if ($s) { " ($s)" } else { '' }))
        }
        if ($quiet.Elapsed.TotalSeconds -ge $QuietSec) { break }
        $prev = $cur
        Start-Sleep -Milliseconds 300
    }
}

Write-Step "Ablauf $file, Spielstand $SaveGame, DOS-Uhr $DosDate $DosTime"
$done = $false
for ($attempt = 1; $attempt -le $MaxAttempts -and -not $done; $attempt++) {
    $state = @{}
    try {
        $game = Start-EmGame -SaveGame $SaveGame -GameData $GameData -DosBox $DosBox -Run (Join-Path $OutDir "lauf$attempt") `
            -DosDate $DosDate -DosTime $DosTime -State $state -Log { param($t) Write-Step "Lauf ${attempt}: $t" }
        if (-not $game) {
            Save-EmWindowImage $state.Window (Join-Path $OutDir "handbuchfrage_lauf$attempt.png")
            Write-Step 'Handbuchfrage – Neustart'
            if ($DosTime -match '^(\d+):(\d+):(\d+)$') {
                # gleiche Uhr ergäbe dieselbe Frage: 10 s später versuchen
                $DosTime = ([datetime]::ParseExact($DosTime, 'HH:mm:ss', $null)).AddSeconds(10).ToString('HH:mm:ss')
                Write-Step "DOS-Uhr jetzt $DosTime"
            }
            continue
        }
        foreach ($s in $steps) {
            $a = $s.Args
            Write-Step ("Schritt {0}: {1} {2}" -f $s.Line, $s.Cmd, ($a -join ' '))
            if ([EmWin]::GetForegroundWindow() -ne $game.Window) { throw 'DOSBox-Fenster ist nicht vorn (Fokus verloren)' }
            switch ($s.Cmd) {
                'klick'  { Invoke-EmClick ([int]$a[0]) ([int]$a[1]) -HoldMs 200 }
                'rechts' { Invoke-EmClick ([int]$a[0]) ([int]$a[1]) -Right -HoldMs 200 }
                'warte'  { $sec = if ($a.Count -gt 1) { [int]$a[1] } else { 30 }; Wait-EmScreen $game.Window @($a[0]) $sec | Out-Null }
                'ruhe'   { $sec = if ($a.Count -gt 0) { [int]$a[0] } else { 30 }; Wait-EmStable $game.Window $sec | Out-Null }
                'pause'  { Start-Sleep -Milliseconds ([int]$a[0]) }
                'taste'  { Send-EmKey ([Convert]::ToUInt16($a[0], 16)) }
                'foto'   {
                    $target = Join-Path $OutDir "$($a[0]).png"
                    Save-EmShot $game.Window $game.Captures $target
                    Write-Step "Bildschirmfoto: $target"
                }
                'film'   { Invoke-Film $game $a[0] ([int]$a[1]) }
                'seiten' {
                    $btn = if ($a.Count -gt 2) { $a[2] } else { 'rechts' }
                    $x = if ($a.Count -gt 4) { [int]$a[3] } else { 160 }
                    $y = if ($a.Count -gt 4) { [int]$a[4] } else { 120 }
                    Invoke-Pages $game $a[0] ([int]$a[1]) $btn $x $y
                }
            }
        }
        $done = $true
    }
    catch {
        $err = Join-Path $OutDir "fehler_lauf$attempt.png"
        try { Save-EmWindowImage $state.Window $err; Write-Step "Fensterbild beim Fehler: $err" } catch { }
        Write-Step "Fehler: $($_.Exception.Message)"
        throw
    }
    finally {
        if ($state.Proc -and -not $state.Proc.HasExited) { Stop-Process -Id $state.Proc.Id -Force }
    }
}

if (-not $done) { Write-Step "Gescheitert nach $MaxAttempts Läufen"; exit 1 }
Write-Step ('Fertig in {0:N1} s' -f $total.Elapsed.TotalSeconds)
