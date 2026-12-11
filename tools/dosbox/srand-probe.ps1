<#
.SYNOPSIS
  Probe zur Uhrzeit von srand Nr. 2: startet EM.EXE mit fester DOS-Uhr, lädt einen Spielstand und liest im Hauptmenü die
  Sitzungskennung DGROUP 0x2C4, den rand-Zustand DGROUP 0x5984 und den lrandom-Zustand DGROUP 0xE017 aus dem Speicher von DOSBox.

.DESCRIPTION
  Die Startfunktion des Originals ruft srand(time(0)) nach Titelbild und Vorspann (Datei 0x439F5) und zieht danach die
  Sitzungskennung (docs/analyse/zufall-zugkarte.md auf paket/re-zufall). Aus Kennung und Zuständen bestimmt
  tools/reverse-engineering/zufall/zufall.py die Sekunde, die time(0) gelesen hat. Je Lauf ein neuer DOSBox-Start; -TitelPausen
  verschiebt den Klick aufs Titelbild (ms nach dem Erkennen), um die Abhängigkeit vom Klickzeitpunkt zu messen.
  Gelesen wird nur (ReadProcessMemory). Ergebnis: srand.txt (Tabulator-getrennt) und protokoll.txt im Ausgabeordner.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File tools\dosbox\srand-probe.ps1 -Laeufe 5 -TitelPausen 500,3000 `
    -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\FILE52.HOK
#>
[CmdletBinding()]
param(
    [string]$SaveGame = '',
    [int]$Laeufe = 5,
    # Wartezeiten am Titelbild in ms, durch Komma getrennt (als Text: mit -File käme "3000,6000" sonst als eine Zahl an)
    [string]$TitelPausen = '500',
    [string]$GameData = 'C:\Github-Repos\eishockey-manager-referenz\original\gamedata',
    [string]$OutDir = (Join-Path $env:LOCALAPPDATA ('em-dosbox\srand-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))),
    [string]$DosBox = (Join-Path $env:LOCALAPPDATA 'Programs\DOSBox Staging\dosbox.exe'),
    [string]$DosDate = '09/10/1993',
    [string]$DosTime = '08:00:10',
    # Nichts laden: Werte in der Spielvorbereitung lesen (nach srand Nr. 2, vor dem Laden)
    [switch]$OhneLaden
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'EmDosBox.psm1') -Force
if (-not $OhneLaden -and -not $SaveGame) { throw '-SaveGame fehlt (oder -OhneLaden angeben)' }
foreach ($p in @($SaveGame | Where-Object { $_ }) + @($DosBox, (Join-Path $GameData 'em.exe'))) {
    if (-not (Test-Path $p)) { throw "Nicht gefunden: $p" }
}
Assert-EmStartValues $DosDate $DosTime @($GameData, $OutDir)

$total = [Diagnostics.Stopwatch]::StartNew()
New-Item -ItemType Directory -Force $OutDir | Out-Null
$log = Join-Path $OutDir 'protokoll.txt'
$table = Join-Path $OutDir 'srand.txt'
function Write-Step([string]$Text) {
    $line = '{0,7:N1} s  {1}' -f $total.Elapsed.TotalSeconds, $Text
    Write-Host $line
    Add-Content -Encoding UTF8 $log $line
}
Set-Content -Encoding UTF8 $table ("lauf`tpause_ms`tstartuhr`tstart_titel_s`tstart_klick_s`tstart_lesen_s`tbildschirm`tdg_2C4`tdg_5984`tdg_E017")

$run = 0
foreach ($pause in @($TitelPausen -split '[,;\s]+' | Where-Object { $_ } | ForEach-Object { [int]$_ })) {
    for ($i = 1; $i -le $Laeufe; $i++) {
        $run++
        $clock = $DosTime
        $state = @{}
        $marks = @{}
        try {
            for ($try = 1; $try -le 5; $try++) {
                $sw = [Diagnostics.Stopwatch]::StartNew()
                $logger = { param($t) if ($t -eq 'Titelbild') { $marks.Titel = $sw.Elapsed.TotalSeconds }
                    if ($t -eq 'Klick aufs Titelbild') { $marks.Klick = $sw.Elapsed.TotalSeconds }
                    Write-Step "Lauf ${run}: $t" }
                $game = Start-EmGame -SaveGame $SaveGame -GameData $GameData -DosBox $DosBox -Run (Join-Path $OutDir "lauf$run") `
                    -DosDate $DosDate -DosTime $clock -NoLoad:$OhneLaden -TitleDelayMs $pause -State $state -Log $logger
                if ($game) { break }
                Write-Step 'Handbuchfrage – Neustart 10 s später'
                Stop-Process -Id $state.Proc.Id -Force; Start-Sleep -Seconds 1
                $clock = Get-EmNextDosTime $clock
            }
            if (-not $game) { throw 'Handbuchfrage in fünf Starts' }
            $read = $sw.Elapsed.TotalSeconds
            $screen = Get-EmScreen (Get-EmFrame $game.Window)
            $vals = @(Read-EmDgroup $game.Proc.Id @(0x2C4, 0x5984, 0xE017))
            Write-Step ("Lauf {0}: {1} Fundstellen DGROUP: {2}" -f $run, $vals.Count,
                (($vals | ForEach-Object { "0x2C4={0} 0x5984=0x{1:X8} 0xE017={2}" -f $_.'0x2C4', $_.'0x5984', $_.'0xE017' }) -join ' | '))
            # Programmbild der Datei (Kennung 0, rand-Zustand 1) aussortieren
            $live = @($vals | Where-Object { -not ($_.'0x2C4' -eq 0 -and $_.'0x5984' -eq 1) })
            if ($live.Count -ne 1) { throw "DGROUP nicht eindeutig: $($live.Count) Fundstellen mit Laufzeitwerten" }
            Add-Content -Encoding UTF8 $table (("{0}`t{1}`t{2} {3}`t{4:N1}`t{5:N1}`t{6:N1}`t{7}`t{8}`t0x{9:X8}`t{10}" -f $run, $pause,
                $DosDate, $clock, $marks.Titel, $marks.Klick, $read, $screen, $live[0].'0x2C4', $live[0].'0x5984', $live[0].'0xE017') -replace ',', '.')
        }
        finally {
            if ($state.Proc -and -not $state.Proc.HasExited) { Stop-Process -Id $state.Proc.Id -Force }
        }
        Start-Sleep -Seconds 1
    }
}
Write-Step ('Fertig in {0:N1} s, Tabelle {1}' -f $total.Elapsed.TotalSeconds, $table)
