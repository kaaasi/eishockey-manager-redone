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
    # DOS-Datum und -Uhrzeit beim Start (MM/TT/JJJJ, hh:mm:ss); leer = Systemzeit des Rechners.
    [string]$DosDate = '',
    [string]$DosTime = '',
    [int]$MaxAttempts = 5
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'EmDosBox.psm1') -Force

$name = [IO.Path]::GetFileName($SaveGame)
if ($name -notmatch '^[A-Za-z0-9_~-]{1,8}\.HOK$') { throw "Spielstand braucht einen DOS-Namen 8.3 mit Endung .HOK: $name" }
foreach ($p in $SaveGame, $DosBox, (Join-Path $GameData 'em.exe')) { if (-not (Test-Path $p)) { throw "Nicht gefunden: $p" } }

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
    $run = Join-Path $OutDir "lauf$attempt"
    New-Item -ItemType Directory -Force "$run\C", "$run\D", "$run\bilder" | Out-Null
    Copy-Item -Recurse "$GameData\*" "$run\C\"
    Copy-Item $SaveGame "$run\D\$($name.ToUpperInvariant())"
    $clock = @()
    if ($DosDate) { $clock += "date $DosDate" }
    if ($DosTime) { $clock += "time $DosTime" }
    @(
        '[sdl]', 'fullscreen = false',
        '[mouse]', 'mouse_capture = onstart', 'mouse_raw_input = true',
        '[capture]', "capture_dir = $run\bilder", 'default_image_capture_formats = raw',
        '[autoexec]'
    ) + $clock + @("mount c `"$run\C`"", "mount d `"$run\D`"", 'c:', 'em.exe', 'exit') |
        Set-Content -Encoding ascii "$run\em.conf"

    Write-Step "Lauf ${attempt}: DOSBox starten"
    $proc = Start-Process $DosBox -ArgumentList "--noprimaryconf --nolocalconf --conf `"$run\em.conf`"" -PassThru
    try {
        $sw = [Diagnostics.Stopwatch]::StartNew()
        while ($proc.MainWindowHandle -eq 0 -and $sw.Elapsed.TotalSeconds -lt 20) { Start-Sleep -Milliseconds 200; $proc.Refresh() }
        $h = $proc.MainWindowHandle
        if ($h -eq 0) { throw 'DOSBox-Fenster erscheint nicht' }

        # [Beleg] Die Handbuchfrage kommt beim Programmstart mit Wahrscheinlichkeit 1/3 (docs/reverse-engineering.md,
        # „Kopierschutz“), je nach Lauf vor oder nach dem Titelbild. Das Skript beantwortet sie nicht, sondern startet neu.
        $s = Wait-EmScreen $h @('Titel', 'Handbuchfrage') 40
        if ($s -eq 'Handbuchfrage') {
            Save-EmWindowImage $h (Join-Path $OutDir "handbuchfrage_lauf$attempt.png")
            Write-Step 'Handbuchfrage – Neustart'
            continue
        }
        Write-Step 'Titelbild'
        Start-Sleep -Milliseconds 500
        if ([EmWin]::GetForegroundWindow() -ne $h) { throw 'DOSBox-Fenster ist nicht vorn (Fokus verloren)' }
        [EmWin]::Button($false, $false); Start-Sleep -Milliseconds 150; [EmWin]::Button($false, $true)

        $s = Wait-EmScreen $h @('Handbuchfrage', 'Spielvorbereitung') 30
        if ($s -eq 'Handbuchfrage') {
            Save-EmWindowImage $h (Join-Path $OutDir "handbuchfrage_lauf$attempt.png")
            Write-Step 'Handbuchfrage – Neustart'
            continue
        }
        Write-Step 'Spielvorbereitung'
        Start-Sleep -Milliseconds 500
        Initialize-EmMouse $h

        # Laden-Dialog: Klick aufs Logo oben (Hinweis Nutzer 07.12.2026; das Notizbuch reagiert in der Spielvorbereitung nicht).
        Invoke-EmClick 160 18
        Wait-EmScreen $h @('Laden') 15 | Out-Null
        Write-Step 'Laden-Dialog'
        Start-Sleep -Seconds 1   # direkt nach dem Öffnen nimmt der Dialog keinen Klick an (Probe 07.12.2026)
        Invoke-EmClick 258 213 -HoldMs 300   # Laufwerk D: (Knopf „D:“, obere Reihe rechts)
        Start-Sleep -Seconds 2
        Reset-EmMouse; Start-Sleep -Milliseconds 300
        $rows = Find-EmSaveRows (Get-EmFrame $h)
        if ($rows.Count -ne 1) { throw "Laufwerk D: zeigt $($rows.Count) Spielstände statt einem" }
        $x = 60 + 80 * $rows[0][0]; $y = 58 + 7 * $rows[0][1]
        Write-Step ("Spielstand in Spalte {0}, Zeile {1}" -f $rows[0][0], $rows[0][1])
        Invoke-EmClick $x $y -HoldMs 300; Start-Sleep -Milliseconds 800   # erster Klick übernimmt den Namen,
        Invoke-EmClick $x $y -HoldMs 300                                   # zweiter lädt (em.exe 0x5E66A, Remake SaveLoadScreen)

        Wait-EmScreen $h @('Hauptmenue') 40 | Out-Null
        Write-Step 'Hauptmenü'
        Move-EmPointer 319 239; Start-Sleep -Seconds 1   # Zeiger aus dem Bild (unten rechts)
        Send-EmKey 0x3F -With 0x1D                         # Strg+F5: Bildschirmfoto von DOSBox
        Start-Sleep -Seconds 2
        $img = Get-ChildItem "$run\bilder" -Filter *.png | Sort-Object LastWriteTime | Select-Object -Last 1
        if (-not $img) { throw 'DOSBox hat kein Bildschirmfoto geschrieben' }
        $target = Join-Path $OutDir ([IO.Path]::GetFileNameWithoutExtension($name).ToLowerInvariant() + '_hauptmenue.png')
        Copy-Item $img.FullName $target
        Save-EmWindowImage $h (Join-Path $OutDir 'fenster_hauptmenue.png')
        $result = $target
        Write-Step "Bildschirmfoto: $target"
    }
    catch {
        $err = Join-Path $OutDir "fehler_lauf$attempt.png"
        try { Save-EmWindowImage $h $err; Write-Step "Fensterbild beim Fehler: $err" } catch { }
        Write-Step "Fehler: $($_.Exception.Message)"
        throw
    }
    finally {
        if (-not $proc.HasExited) { Stop-Process -Id $proc.Id -Force }
    }
}

if (-not $result) { Write-Step "Gescheitert nach $MaxAttempts Läufen"; exit 1 }
Write-Step ('Fertig in {0:N1} s' -f $total.Elapsed.TotalSeconds)
