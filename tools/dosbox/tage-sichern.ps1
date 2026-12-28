<#
.SYNOPSIS
  Verlauf im Original: lädt einen *.HOK-Spielstand mit fester DOS-Uhr, spielt N Tage und sichert nach jedem Tag.

.DESCRIPTION
  Nach dem Sichern lässt das Original nicht weiterspielen (docs/vorlagen/dosbox-aufnahme.md). Jeder Tag ist deshalb ein eigener
  DOSBox-Start über ablauf.ps1 (Ablauf tag-sichern): Stand von gestern mit derselben DOS-Uhr laden, „Tag weiter“, Seiten bis
  zum Hauptmenü, sichern. Ergebnis im Ausgabeordner: TAG01.HOK … TAGnn.HOK, verlauf.txt (SHA-256 und Startuhr je Tag) und je
  Tag ein Ordner tagNN mit Protokoll und Bildern.
  Mit -Vergleich (verlauf.txt oder Ordner eines früheren Laufs) prüft das Skript am Ende, ob alle Stände bytegleich sind
  (Wiederholbarkeit); Rückgabe 1 bei Abweichung.
  Maus und Tastatur werden per SendInput eingespielt: das DOSBox-Fenster muss vorn bleiben, Maus und Tastatur während des
  Laufs nicht anfassen. Anleitung: tools/dosbox/README.md, Bericht docs/analyse/dosbox-verlauf.md.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File tools\dosbox\tage-sichern.ps1 -Tage 7 `
    -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\FILE52.HOK
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string]$SaveGame,
    [Parameter(Mandatory)] [ValidateRange(1, 99)] [int]$Tage,
    [string]$GameData = 'C:\Github-Repos\eishockey-manager-referenz\original\gamedata',
    [string]$OutDir = (Join-Path $env:LOCALAPPDATA ('em-dosbox\verlauf-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))),
    [string]$DosBox = (Join-Path $env:LOCALAPPDATA 'Programs\DOSBox Staging\dosbox.exe'),
    # Feste DOS-Uhr für jeden Tag (gleicher Zufallsstart des Originals); bei einer Handbuchfrage nimmt ablauf.ps1 10 s später,
    # die verwendete Uhr steht je Tag in verlauf.txt.
    [string]$DosDate = '09/10/1993',
    [string]$DosTime = '08:00:10',
    [int]$MaxAttempts = 5,
    # Ablauf eines Tages (Name unter ablaeufe/ oder Pfad); muss mit „sichern tag“ enden.
    [string]$Ablauf = 'tag-sichern',
    # verlauf.txt (oder Ordner) eines früheren Laufs: Stände am Ende vergleichen.
    [string]$Vergleich = '',
    # Strafbank jedes Tages beobachten (ablauf.ps1 -Strafbank)
    [switch]$Strafbank
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'EmDosBox.psm1') -Force

$name = [IO.Path]::GetFileName($SaveGame)
if ($name -notmatch '^[A-Za-z0-9_~-]{1,8}\.HOK$') { throw "Spielstand braucht einen DOS-Namen 8.3 mit Endung .HOK: $name" }
foreach ($p in $SaveGame, $DosBox, (Join-Path $GameData 'em.exe')) { if (-not (Test-Path $p)) { throw "Nicht gefunden: $p" } }
Assert-EmStartValues $DosDate $DosTime @($GameData, $OutDir)
if ($Vergleich -and (Test-Path $Vergleich -PathType Container)) { $Vergleich = Join-Path $Vergleich 'verlauf.txt' }
if ($Vergleich -and -not (Test-Path $Vergleich)) { throw "Nicht gefunden: $Vergleich" }

$total = [Diagnostics.Stopwatch]::StartNew()
New-Item -ItemType Directory -Force $OutDir | Out-Null
$log = Join-Path $OutDir 'protokoll.txt'
$list = Join-Path $OutDir 'verlauf.txt'
function Write-Step([string]$Text) {
    $line = '{0,7:N1} s  {1}' -f $total.Elapsed.TotalSeconds, $Text
    Write-Host $line
    Add-Content -Encoding UTF8 $log $line
}
function Get-Sha([string]$Path) { (Get-FileHash -Algorithm SHA256 $Path).Hash.ToLowerInvariant() }

# verlauf.txt: Tabulator-getrennt; „ausgang“ und „uhr“ beschreiben den Lauf, je Tag eine Zeile „tag“.
Set-Content -Encoding UTF8 $list @(
    "# tage-sichern.ps1, Ablauf $Ablauf, $(Get-Date -Format 'dd.MM.yyyy HH:mm')",
    ("ausgang`t{0}`t{1}" -f $name.ToUpperInvariant(), (Get-Sha $SaveGame)),
    ("uhr`t{0} {1}" -f $DosDate, $DosTime)
)
Write-Step "Verlauf $Tage Tage ab $SaveGame, DOS-Uhr $DosDate $DosTime, Ausgabe $OutDir"

$ablaufScript = Join-Path $PSScriptRoot 'ablauf.ps1'
$current = $SaveGame
for ($day = 1; $day -le $Tage; $day++) {
    $dir = Join-Path $OutDir ('tag{0:D2}' -f $day)
    Write-Step ("Tag {0}: {1} laden" -f $day, [IO.Path]::GetFileName($current))
    # Windows PowerShell 5.1 lässt leere Argumente an externe Programme weg („-DosDate -DosTime …“ scheitert dann): leer als "".
    $date = if ($DosDate) { $DosDate } else { '""' }
    $time = if ($DosTime) { $DosTime } else { '""' }
    $extra = @(if ($Strafbank) { '-Strafbank' })
    & powershell -NoProfile -ExecutionPolicy Bypass -File $ablaufScript -Ablauf $Ablauf -SaveGame $current -OutDir $dir `
        -GameData $GameData -DosBox $DosBox -DosDate $date -DosTime $time -MaxAttempts $MaxAttempts @extra
    $saved = Join-Path $dir 'tag.HOK'
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $saved)) {
        Write-Step ("Tag {0} gescheitert (Rückgabe {1}); Protokoll: {2}" -f $day, $LASTEXITCODE, (Join-Path $dir 'protokoll.txt'))
        exit 1
    }
    $clock = (Get-Content (Join-Path $dir 'startuhr.txt') -TotalCount 1).Trim()
    $target = Join-Path $OutDir ('TAG{0:D2}.HOK' -f $day)
    Copy-Item $saved $target -Force
    $sha = Get-Sha $target
    Add-Content -Encoding UTF8 $list ("tag`t{0:D2}`t{1}`t{2}`t{3}" -f $day, [IO.Path]::GetFileName($target), $sha, $clock)
    Write-Step ("Tag {0}: {1} gesichert, SHA-256 {2}, Startuhr {3}" -f $day, [IO.Path]::GetFileName($target), $sha, $clock)
    $current = $target
}

if ($Vergleich) {
    $read = { param($f) @(Get-Content -Encoding UTF8 $f | Where-Object { $_ -match "^(ausgang|tag)`t" } | ForEach-Object {
                $t = $_ -split "`t"; if ($t[0] -eq 'ausgang') { "ausgang`t$($t[2])" } else { "$($t[2])`t$($t[3])" } }) }
    $mine = & $read $list; $theirs = & $read $Vergleich
    $diff = 0
    for ($i = 0; $i -lt [Math]::Max($mine.Count, $theirs.Count); $i++) {
        $a = if ($i -lt $mine.Count) { $mine[$i] } else { '(fehlt)' }
        $b = if ($i -lt $theirs.Count) { $theirs[$i] } else { '(fehlt)' }
        if ($a -ne $b) { $diff++; Write-Step "Abweichung: $a <> $b" }
    }
    if ($diff) { Write-Step "Vergleich mit ${Vergleich}: $diff Abweichungen"; exit 1 }
    Write-Step "Vergleich mit ${Vergleich}: alle $($mine.Count) Stände bytegleich"
}
Write-Step ('Fertig in {0:N1} s' -f $total.Elapsed.TotalSeconds)
