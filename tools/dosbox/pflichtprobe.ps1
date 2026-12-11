<#
.SYNOPSIS
  Pflichtprobe im Original: lädt einen *.HOK-Spielstand in EM.EXE (DOSBox Staging) und macht ein Bildschirmfoto des Hauptmenüs.

.DESCRIPTION
  Je Lauf ein neuer DOSBox-Start mit eigener Konfiguration: C: = Kopie des Spielordners, D: = Ordner nur mit dem Spielstand.
  Ablauf: Titel anklicken → (Handbuchfrage: Neustart) → Spielvorbereitung → Klick aufs Logo öffnet „Laden“ → Laufwerk D: →
  Spielstand zweimal anklicken → Hauptmenü → Bildschirmfoto (DOSBox, 320 × 240 roh) → DOSBox beenden.
  Maus und Tastatur werden per SendInput eingespielt: das DOSBox-Fenster muss vorn bleiben, Maus und Tastatur während des
  Laufs nicht anfassen. Anleitung: tools/dosbox/README.md.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File tools\dosbox\pflichtprobe.ps1 -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\EXPORT44.HOK
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string]$SaveGame,
    [string]$GameData = 'C:\Github-Repos\eishockey-manager-referenz\original\gamedata',
    [string]$OutDir = (Join-Path $env:LOCALAPPDATA ('em-dosbox\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))),
    [string]$DosBox = (Join-Path $env:LOCALAPPDATA 'Programs\DOSBox Staging\dosbox.exe'),
    # DOS-Datum und -Uhrzeit beim Start (MM/TT/JJJJ, hh:mm:ss); leer = Systemzeit des Rechners. Feste Uhr = gleicher
    # Zufallsstart des Originals in jedem Lauf (docs/analyse/dosbox-probe.md); 08:00:10 ohne Handbuchfrage erprobt.
    [string]$DosDate = '09/10/1993',
    [string]$DosTime = '08:00:10',
    [int]$MaxAttempts = 5
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'EmDosBox.psm1') -Force

$name = [IO.Path]::GetFileName($SaveGame)
if ($name -notmatch '^[A-Za-z0-9_~-]{1,8}\.HOK$') { throw "Spielstand braucht einen DOS-Namen 8.3 mit Endung .HOK: $name" }
foreach ($p in $SaveGame, $DosBox, (Join-Path $GameData 'em.exe')) { if (-not (Test-Path $p)) { throw "Nicht gefunden: $p" } }
Assert-EmStartValues $DosDate $DosTime @($GameData, $OutDir)

$total = [Diagnostics.Stopwatch]::StartNew()
New-Item -ItemType Directory -Force $OutDir | Out-Null
$log = Join-Path $OutDir 'protokoll.txt'
function Write-Step([string]$Text) {
    $line = '{0,6:N1} s  {1}' -f $total.Elapsed.TotalSeconds, $Text
    Write-Host $line
    Add-Content -Encoding UTF8 $log $line
}

Write-Step "Spielstand $SaveGame, Spielordner $GameData, DOSBox $DosBox"
$result = $null
for ($attempt = 1; $attempt -le $MaxAttempts -and -not $result; $attempt++) {
    $state = @{}
    try {
        $game = Start-EmGame -SaveGame $SaveGame -GameData $GameData -DosBox $DosBox -Run (Join-Path $OutDir "lauf$attempt") `
            -DosDate $DosDate -DosTime $DosTime -State $state -Log { param($t) Write-Step "Lauf ${attempt}: $t" }
        if (-not $game) {
            Save-EmWindowImage $state.Window (Join-Path $OutDir "handbuchfrage_lauf$attempt.png")
            Write-Step 'Handbuchfrage – Neustart'
            if ($DosTime) { $DosTime = Get-EmNextDosTime $DosTime; Write-Step "DOS-Uhr jetzt $DosTime" }
            continue
        }
        Write-Step (Format-EmStartClock $DosDate $DosTime $attempt)
        Set-Content -Encoding ascii (Join-Path $OutDir 'startuhr.txt') ("$DosDate $DosTime").Trim()
        $target = Join-Path $OutDir ([IO.Path]::GetFileNameWithoutExtension($name).ToLowerInvariant() + '_hauptmenue.png')
        Save-EmShot $game.Window $game.Captures $target
        Save-EmWindowImage $game.Window (Join-Path $OutDir 'fenster_hauptmenue.png')
        $result = $target
        Write-Step "Bildschirmfoto: $target"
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

if (-not $result) { Write-Step "Gescheitert nach $MaxAttempts Läufen"; exit 1 }
Write-Step ('Fertig in {0:N1} s' -f $total.Elapsed.TotalSeconds)
