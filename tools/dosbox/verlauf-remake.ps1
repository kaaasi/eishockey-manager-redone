<#
.SYNOPSIS
  Verlaufsvergleich Original/Remake: spielt die Tage eines Original-Verlaufs (tage-sichern.ps1) im Remake nach und vergleicht
  jeden Tag mit emtool hok diff.

.DESCRIPTION
  Je Tag k wie im Original ein eigener Programmstart (Szenario verlauf-tag, src/EishockeyManager.Tools/Scenarios/Verlauf.cs):
  Ausgangsstand mit der DOS-Startuhr des Tags aus verlauf.txt laden (srand Nr. 2 = Startuhr + -Srand Sekunden), einmal
  „Tag weiter“, als Remake-Stand sichern, mit emtool hok export als HOK schreiben, emtool hok diff gegen TAGk des Originals.
  Ausgangsstand von Tag k: -Modus einzeln (Vorgabe) nimmt TAG(k−1) des Originals – jeder Tag für sich, Abweichungen häufen
  sich nicht –, -Modus kette den eigenen Export des Vortags.
  Dazu je Tag die Rundreise desselben Ausgangsstands ohne Tag (laden, sichern, exportieren, Diff gegen den Ausgangsstand): Zeilen
  des Tagesvergleichs, die die Rundreise an derselben Stelle mit demselben Remake-Wert zeigt, sind keine Abweichung des Tages.
  Ergebnis im Ausgabeordner: vergleich.txt (je Tag Datum, Zustand der Ströme nach dem Laden und nach dem Tag – im Original mit
  ablauf.ps1 -Ablauf tag-zustand zu messen –, Zahl der abweichenden Felder, davon neu, Felder der Rundreise, erste neue Zeile), je Tag tagNN\ mit diff.txt, neu.txt, rundreise.txt, zuege.txt (Zugprotokoll des Tags), TAGNN.HOK.
  Nur Rechner, kein DOSBox; Windows PowerShell 5.1 und .NET SDK. Bericht: docs/analyse/dosbox-verlauf.md.

.EXAMPLE
  powershell -NoProfile -ExecutionPolicy Bypass -File tools\dosbox\verlauf-remake.ps1 `
    -Verlauf C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\verlauf\file52
#>
[CmdletBinding()]
param(
    # Ordner eines Original-Verlaufs mit verlauf.txt und TAG01.HOK … (tage-sichern.ps1).
    [Parameter(Mandatory)] [string]$Verlauf,
    # Ausgangsstand des Verlaufs; Vorgabe: die Datei aus verlauf.txt („ausgang“) unter -Spielstaende.
    [string]$Ausgang = '',
    [string]$Spielstaende = 'C:\Github-Repos\eishockey-manager-referenz\original\spielstaende',
    [ValidateSet('einzeln', 'kette')] [string]$Modus = 'einzeln',
    # Sekunden von der DOS-Startuhr bis srand Nr. 2 (srand-probe.ps1; 2 bei 0,5 s Klickpause am Titelbild).
    [ValidateRange(0, 59)] [int]$Srand = 2,
    # Fehlersuche: rand nach dem Laden um n Schritte weiterstellen (Szenario, EM_VERLAUF_NACHZIEHEN).
    [ValidateRange(0, 100)] [int]$Nachziehen = 0,
    [int]$Tage = 0,
    [string]$GameData = 'C:\Github-Repos\eishockey-manager-referenz\original\gamedata',
    [string]$OutDir = (Join-Path $env:LOCALAPPDATA ('em-dosbox\remake-' + (Get-Date -Format 'yyyyMMdd-HHmmss')))
)

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$list = if (Test-Path $Verlauf -PathType Container) { Join-Path $Verlauf 'verlauf.txt' } else { $Verlauf }
if (-not (Test-Path $list)) { throw "Nicht gefunden: $list" }
$folder = Split-Path $list -Parent

# verlauf.txt (tage-sichern.ps1): „ausgang <datei> <sha>“, je Tag „tag <nn> <datei> <sha> <MM/TT/JJJJ hh:mm:ss>“.
$days = @()
foreach ($line in Get-Content -Encoding UTF8 $list) {
    $f = $line.TrimStart([char]0xFEFF) -split "`t"
    if ($f[0] -eq 'ausgang' -and -not $Ausgang) { $Ausgang = Join-Path $Spielstaende $f[1] }
    if ($f[0] -eq 'tag') {
        $clock = [DateTime]::ParseExact($f[4], 'MM/dd/yyyy HH:mm:ss', [Globalization.CultureInfo]::InvariantCulture)
        $days += [pscustomobject]@{ Nr = [int]$f[1]; Datei = Join-Path $folder $f[2]; Sha = $f[3]; Uhr = $clock }
    }
}
if ($days.Count -eq 0) { throw "$list enthält keine Tage." }
if ($Tage -gt 0) { $days = $days | Select-Object -First $Tage }
foreach ($p in @($Ausgang) + ($days | ForEach-Object Datei)) { if (-not (Test-Path $p)) { throw "Nicht gefunden: $p" } }
foreach ($d in $days) {
    $sha = (Get-FileHash -Algorithm SHA256 $d.Datei).Hash.ToLowerInvariant()
    if ($sha -ne $d.Sha) { throw "SHA-256 von $($d.Datei) passt nicht zu verlauf.txt." }
}

New-Item -ItemType Directory -Force $OutDir | Out-Null
$summary = Join-Path $OutDir 'vergleich.txt'
Write-Host 'Baue emtool …'
& dotnet build (Join-Path $repo 'src\EishockeyManager.Tools') -c Release -v q --nologo | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Build von emtool gescheitert.' }
$emtool = Join-Path $repo 'src\EishockeyManager.Tools\bin\Release\net10.0\emtool.exe'

function Invoke-Emtool([string[]]$Arguments, [string]$Output = '') {
    $text = & $emtool @Arguments 2>&1 | ForEach-Object { "$_" }
    $code = $LASTEXITCODE
    if ($Output) { Set-Content -Encoding UTF8 $Output $text }
    return [pscustomobject]@{ Code = $code; Text = $text }
}

# Szenario verlauf-tag: lädt $Source, spielt einen Tag (ohne -NoDay), sichert tag.ems und zuege.txt nach $Dir\verlauf-tag.
function Invoke-Day([string]$Source, [DateTime]$Clock, [string]$Dir, [switch]$NoDay) {
    $env:EM_VERLAUF_HOK = $Source
    $env:EM_VERLAUF_UHR = $Clock.ToString('yyyy-MM-ddTHH:mm:ss', [Globalization.CultureInfo]::InvariantCulture)
    $env:EM_VERLAUF_SRAND = "$Srand"
    $env:EM_VERLAUF_NACHZIEHEN = "$Nachziehen"
    $env:EM_VERLAUF_OHNE_TAG = if ($NoDay) { '1' } else { '0' }
    $r = Invoke-Emtool @('screens', $GameData, $Dir, 'verlauf-tag')
    if ($r.Code -ne 0) { throw "Szenario verlauf-tag gescheitert ($Source): $($r.Text -join ' ')" }
    return ($r.Text | Select-Object -Last 1).Trim()
}

function Export-Hok([string]$Ems, [string]$Hok) {
    $r = Invoke-Emtool @('hok', 'export', $Ems, $Hok, '--gamedata', $GameData, '--force')
    if ($r.Code -ne 0) { throw "hok export gescheitert ($Ems): $($r.Text -join ' ')" }
}

# Stelle einer Diff-Zeile (Block, Satz, Bereich, Feld) und Wert des Remakes (rechts des Pfeils). Eine Zeile des Tags ist nur dann
# keine Abweichung des Tags, wenn die Rundreise an derselben Stelle denselben Remake-Wert zeigt; ändert der Tag den Wert dort, ist
# sie neu (sonst wäre „neu“ nur eine Untergrenze).
function Get-Place([string]$Line) { $i = $Line.IndexOf(': '); if ($i -lt 0) { $Line } else { $Line.Substring(0, $i) } }
function Get-Key([string]$Line) {
    $i = $Line.LastIndexOf(' → ')
    $value = if ($i -lt 0) { '' } else { $Line.Substring($i + 3).Trim() }
    return (Get-Place $Line) + "`t" + $value
}

# Abweichende Felder einer Ausgabe von hok diff (ohne Summenzeile).
function Get-Fields([string[]]$Text) { @($Text | Where-Object { $_ -match ' → ' }) }

$head = @(
    "# verlauf-remake.ps1, $(Get-Date -Format 'dd.MM.yyyy HH:mm'), Modus $Modus, srand +$Srand s, nachgezogen $Nachziehen",
    "# Verlauf $list, Ausgang $Ausgang, Remake $(& git -C $repo rev-parse --short HEAD)",
    "# Tag`tDatum`tZustand nach dem Laden`tnach dem Tag`tAbweichungen`tneu`tRundreise`terste neue Zeile")
Set-Content -Encoding UTF8 $summary $head
$source = $Ausgang
$firstNew = $null
foreach ($d in $days) {
    $nn = '{0:D2}' -f $d.Nr
    $dir = Join-Path $OutDir "tag$nn"
    New-Item -ItemType Directory -Force $dir | Out-Null

    # Rundreise des Ausgangsstands (ohne Tag)
    Invoke-Day $source $d.Uhr (Join-Path $dir 'basis') -NoDay | Out-Null
    $basisHok = Join-Path $dir 'basis.HOK'
    Export-Hok (Join-Path $dir 'basis\verlauf-tag\tag.ems') $basisHok
    $round = Invoke-Emtool @('hok', 'diff', $source, $basisHok) (Join-Path $dir 'rundreise.txt')
    $known = @{}
    $roundFields = Get-Fields $round.Text
    foreach ($l in $roundFields) { $known[(Get-Key $l)] = $true }

    # Tag
    $info = Invoke-Day $source $d.Uhr $dir
    Copy-Item (Join-Path $dir 'verlauf-tag\zuege.txt') (Join-Path $dir 'zuege.txt') -Force
    $hok = Join-Path $dir "TAG$nn.HOK"
    Export-Hok (Join-Path $dir 'verlauf-tag\tag.ems') $hok
    $diff = Invoke-Emtool @('hok', 'diff', $d.Datei, $hok) (Join-Path $dir 'diff.txt')
    if ($diff.Code -gt 1) { throw "hok diff gescheitert (Tag $nn): $($diff.Text -join ' ')" }
    $fields = Get-Fields $diff.Text
    $new = @($fields | Where-Object { -not $known.ContainsKey((Get-Key $_)) })
    Set-Content -Encoding UTF8 (Join-Path $dir 'neu.txt') $new
    $date = if ($info -match '→ ([^;]+);') { $Matches[1].Trim() -replace '\s+', ' ' } else { '?' }
    $state = if ($info -match 'Laden (rand 0x[0-9A-F]+, lrandom -?\d+)') { $Matches[1] } else { '?' }
    $after = if ((Get-Content -Encoding UTF8 (Join-Path $dir 'zuege.txt') -TotalCount 2)[1] -match 'nach dem Tag: (rand 0x[0-9A-F]+, lrandom -?\d+)') {
        $Matches[1] } else { '?' }
    $first = if ($new.Count) { $new[0] } else { '' }
    if ($new.Count -and -not $firstNew) { $firstNew = "Tag $nn`: $first" }
    $row = "$nn`t$date`t$state`t$after`t$($fields.Count)`t$($new.Count)`t$($roundFields.Count)`t$first"
    Add-Content -Encoding UTF8 $summary $row
    Write-Host ("Tag {0}: {1}, {2} Abweichungen, {3} neu (Rundreise {4}); nach dem Tag {5}" -f $nn, $date, $fields.Count,
        $new.Count, $roundFields.Count, $after)

    $source = if ($Modus -eq 'kette') { $hok } else { $d.Datei }
}
Add-Content -Encoding UTF8 $summary "# erste neue Abweichung: $(if ($firstNew) { $firstNew } else { 'keine' })"
Write-Host "Ergebnis: $summary"
