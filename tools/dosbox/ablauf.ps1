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
    # Spielstand *.HOK (DOS-Name 8.3); mit -OhneLaden nur nötig, wenn der Ablauf sichert (Platzhalter, wird überschrieben)
    [string]$SaveGame = '',
    # Name einer Datei unter tools/dosbox/ablaeufe/ (ohne .txt) oder Pfad einer Ablaufdatei
    [Parameter(Mandatory)] [string]$Ablauf,
    [string]$GameData = 'C:\Github-Repos\eishockey-manager-referenz\original\gamedata',
    [string]$OutDir = (Join-Path $env:LOCALAPPDATA ('em-dosbox\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))),
    [string]$DosBox = (Join-Path $env:LOCALAPPDATA 'Programs\DOSBox Staging\dosbox.exe'),
    # Feste DOS-Uhr: gleicher Zufallsstart des Originals (docs/analyse/dosbox-probe.md); 08:00:10 ohne Handbuchfrage erprobt.
    [string]$DosDate = '09/10/1993',
    [string]$DosTime = '08:00:10',
    [int]$MaxAttempts = 5,
    # Nichts laden: die Schritte beginnen in der Spielvorbereitung (neues Spiel)
    [switch]$OhneLaden,
    # Zufallszüge im DOSBox-Debugger mitschneiden (mitschnitt.ps1): DOSBox mit Debugger, Ergebnis mitschnitt_lauf<n>.tsv
    [switch]$Mitschnitt,
    # mit -Mitschnitt: Felder aus dieser Liste beobachten (mitschnitt.ps1 -Watch, z. B. ablaeufe/schreiber-felder.txt)
    [string]$Schreiber = '',
    # mit -Schreiber: zusätzlich Speicher-Haltepunkte setzen (mitschnitt.ps1 -WatchMitHalt); nur für ein Feld je Lauf brauchbar
    [switch]$SchreiberMitHalt,
    # Strafbank der Managervereine beobachten (strafbank.ps1, nur lesen, ohne Debugger), Ergebnis strafbank_lauf<n>.tsv
    [switch]$Strafbank
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'EmDosBox.psm1') -Force

if ($Mitschnitt -and -not $PSBoundParameters.ContainsKey('DosBox')) {
    $DosBox = Join-Path $env:LOCALAPPDATA 'Programs\DOSBox Staging\dosbox_with_debugger.exe'
}
$file = if (Test-Path $Ablauf) { $Ablauf } else { Join-Path $PSScriptRoot "ablaeufe\$Ablauf.txt" }
if (-not $OhneLaden -and -not $SaveGame) { throw '-SaveGame fehlt (oder -OhneLaden angeben)' }
foreach ($p in @($SaveGame | Where-Object { $_ }) + @($DosBox, (Join-Path $GameData 'em.exe'), $file)) {
    if (-not (Test-Path $p)) { throw "Nicht gefunden: $p" }
}
Assert-EmStartValues $DosDate $DosTime @($GameData, $OutDir)

# Schrittliste lesen und vorab prüfen (Tippfehler sollen nicht erst nach dem Laden auffallen).
$known = @{ klick = 2; rechts = 2; warte = 1; ruhe = 0; foto = 1; seiten = 2; film = 2; pause = 1; taste = 1; sichern = 1; zustand = 1; felder = 2; weiter = 0 }
$steps = @()
$n = 0
foreach ($raw in Get-Content -Encoding UTF8 $file) {
    $n++
    $line = ($raw -replace '#.*$', '').Trim()
    if (-not $line) { continue }
    $t = @($line -split '\s+')
    if (-not $known.ContainsKey($t[0])) { throw "${file}:${n}: unbekannter Schritt '$($t[0])'" }
    if ($t.Count - 1 -lt $known[$t[0]]) { throw "${file}:${n}: '$($t[0])' braucht $($known[$t[0]]) Angaben" }
    if ($t[0] -eq 'felder') {
        # Je Adresse wird ein Doppelwort gelesen, es muss ganz in DGROUP (64 KB) liegen.
        $seen = @{}
        foreach ($adr in @($t | Select-Object -Skip 2)) {
            if ($adr -notmatch '^[0-9A-Fa-f]{1,4}$') { throw "${file}:${n}: 'felder': '$adr' ist keine DGROUP-Adresse (1 bis 4 Hexziffern, ohne 0x)" }
            $value = [Convert]::ToInt32($adr, 16)
            if ($value -gt 0xFFFC) { throw "${file}:${n}: 'felder': Doppelwort ab $adr reicht über DGROUP hinaus (höchstens FFFC)" }
            if ($seen.ContainsKey($value)) { throw "${file}:${n}: 'felder': Adresse $adr doppelt" }
            $seen[$value] = $true
        }
    }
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

# Zustand der Zufallsströme (nur lesen) als Text, $null wenn nicht eindeutig lesbar.
function Get-RandState($Game) {
    try {
        $live = @(Read-EmDgroup $Game.Proc.Id @(0x2C4, 0x5984, 0xE017) |
            Where-Object { -not ($_.'0x2C4' -eq 0 -and $_.'0x5984' -eq 1) })
        if ($live.Count -eq 1) { return "$($live[0].'0x5984')/$($live[0].'0xE017')" }
    } catch { }
    return $null
}

# Ging ein Klick verloren? Nur dann darf noch einmal geklickt werden: Das Bild ist auf den Punkt gleich und das Spiel hat seit
# dem Klick nichts gewürfelt. Steht das Bild, während das Spiel rechnet, oder gleicht die Folgeseite der vorigen fast, kam der
# Klick an; ein zweiter würde eine Seite überspringen. Ist der Zustand nicht lesbar, gilt der Klick als angekommen.
function Test-ClickLost($Game, [int[]]$Shown, [string]$Before) {
    if (Test-EmBusy) { return $false }
    if ((Compare-EmFrame (Get-EmFrame $Game.Window) $Shown) -gt 0) { return $false }
    return $Before -and (Get-RandState $Game) -eq $Before
}

# Eicht die Maus, wenn der Zeiger zu sehen ist. $false: kein Zeiger, das Spiel rechnet noch und wartet nicht auf einen Klick
# (Beginn der Play-offs: leerer Hintergrund, mehrere Sekunden ohne Zeiger). Zweimal eichen: Wechselt das Bild dazwischen, ist die
# gefundene Lage falsch, und die beiden Werte weichen ab.
function Test-PointerReady($Game) {
    try {
        Initialize-EmMouse $Game.Window | Out-Null; $one = Get-EmMouseScale
        Initialize-EmMouse $Game.Window | Out-Null; $two = Get-EmMouseScale
    } catch {
        if ($_.Exception.Message -notmatch 'Zeiger nicht gefunden') { throw }
        return $false
    }
    return [Math]::Abs($one[0] / $two[0] - 1) -lt 0.05 -and [Math]::Abs($one[1] / $two[1] - 1) -lt 0.05
}

# Klickt (Skriptblock, bekommt die Nummer des Versuchs) und wartet auf ein anderes, ruhiges Bild; gibt es zurück.
function Invoke-ClickUntilNew($Game, [int[]]$Shown, [scriptblock]$Click, [int]$WaitSec, [string]$What) {
    for ($attemptNo = 1; ; $attemptNo++) {
        # Spiele zwischen zwei Seiten verstellen die Mausempfindlichkeit des Originals: vor einer Wiederholung neu eichen.
        if ($attemptNo -gt 1 -and -not (Test-PointerReady $Game)) {
            Write-Step "${What}: kein Mauszeiger, das Spiel rechnet, warte weiter"
            return , (Wait-EmStable $Game.Window 120 -Unlike $Shown -MinDiff 0)
        }
        $before = Get-RandState $Game
        & $Click $attemptNo
        Move-EmPointer 319 239
        try { return , (Wait-EmStable $Game.Window $WaitSec -Unlike $Shown -MinDiff 20) }
        catch {
            if (-not (Test-ClickLost $Game $Shown $before)) {
                Write-Step "${What}: Klick angekommen, warte weiter"
                return , (Wait-EmStable $Game.Window 120 -Unlike $Shown -MinDiff 0)
            }
            if ($attemptNo -ge 3) { throw }
            Write-Step "${What}: Klick ohne Wirkung, Versuch $($attemptNo + 1)"
        }
    }
}

# Seitenfolge: je Seite ruhiges Bild abwarten, Foto <name>_NN, dann Klick (Standard rechts in die Bildmitte) und auf ein
# anderes Bild warten; Ende, sobald das Hauptmenü erscheint (wird mit fotografiert) oder nach $Max Seiten.
function Invoke-Pages($Game, [string]$Name, [int]$Max, [string]$Button = 'rechts', [int]$X = 160, [int]$Y = 120) {
    $frame = Wait-EmStable $Game.Window 60
    for ($i = 1; $i -le $Max; $i++) {
        $target = Join-Path $OutDir ('{0}_{1:D2}.png' -f $Name, $i)
        # Im Debugger-Build bleibt das DOSBox-Foto (Strg+F5) gelegentlich aus (Saisonwechsel, Zwischenbild): dann Fensterbild.
        try { Save-EmShot $Game.Window $Game.Captures $target }
        catch { Save-EmWindowImage $Game.Window $target; Write-Step "Seite ${i}: kein DOSBox-Foto, Fensterbild statt dessen" }
        $shown = Get-EmFrame $Game.Window   # frisches Bild: das ruhige kann noch aus einer Blende stammen; Zeiger in der Ecke
        $screen = Get-EmScreen $shown
        Write-Step ("Seite {0}: {1}{2}" -f $i, [IO.Path]::GetFileName($target), $(if ($screen) { " ($screen)" } else { '' }))
        if ($screen -eq 'Hauptmenue') { return }
        $deal = Find-EmNegotiation $shown
        if ($deal -ge 0) {
            # Vertragsverhandlung am Saisonwechsel: immer „Mach ich!“ (Verlängerung anbieten), wie der Nutzer bei FILE84 → FILE85.
            Write-Step "Vertragsverhandlung (Kante y = $deal): Mach ich!"
            $frame = Invoke-ClickUntilNew $Game $shown { param($n) Invoke-EmClick 38 ($deal + 56) -HoldMs (150, 400, 1000)[$n - 1] } 20 'Vertragsverhandlung'
            continue
        }
        if ($screen -eq 'Frage') {
            # Eine Frage wartet auf einen Knopf; der rechte verneint („Kein Gedanke“, „Nein!“): Pokal-Auslosung läuft dann
            # ohne Live-Anzeige und ohne weitere Eingabe weiter.
            # Mit beobachteten Feldern (-Schreiber) läuft die Emulation langsamer und kann einen kurzen Klick verpassen:
            # dann erneut und länger drücken.
            Write-Step 'Frage: rechter Knopf (Verneinung)'
            $frame = Invoke-ClickUntilNew $Game $shown {
                param($n)
                Invoke-EmClick 190 171 -HoldMs (200, 800, 2000)[$n - 1]
            } 30 'Frage'
            continue
        }
        # Zeiger nach dem Klick zurück in die Ecke, dann genügt eine kleine Änderung als „neue Seite“: Die Pokalseite einer
        # Verlängerung („65. Minute“) unterscheidet sich von der vorigen nur in Minute und Ergebnissen (Probe 11.12.2026).
        # Geht der Klick verloren (z. B. WM-Tabelle mit Mitschnitt), noch einmal und länger drücken.
        $frame = Invoke-ClickUntilNew $Game $shown {
            param($n) Invoke-EmClick $X $Y -Right:($Button -eq 'rechts') -HoldMs (150, 300, 800)[$n - 1]
        } 30 "Seite $i"
    }
    Write-Step "Seitenfolge nach $Max Seiten abgebrochen (Hauptmenü nicht erreicht)"
}

# „Tag weiter“ im Hauptmenü (Vereinslogo), bis es wirkt: Im Hot-Seat schließt der erste Klick oft nur eine Meldung des
# Managers (Nachrichtenleiste unten), und nach Zwischenbildschirmen geht der erste Klick manchmal verloren. Gewirkt hat der
# Klick, wenn kein Hauptmenü mehr zu sehen ist oder sich die Infoleiste oben (Datum, Manager, Verein) geändert hat. Erneut
# geklickt wird nur, wenn der Klick nach 30 s nachweislich verloren ging (Test-ClickLost) oder nach der Änderung 5 s lang dasselbe Hauptmenü ruhig steht
# (mit Mitschnitt: und der Treiber keine Halte meldet).
function Invoke-Continue($Game) {
    for ($try = 1; $try -le 4; $try++) {
        Move-EmPointer 319 239; Start-Sleep -Milliseconds 300
        $before = Get-EmFrame $Game.Window
        $rand = Get-RandState $Game
        Invoke-EmClick 294 53 -HoldMs 200
        Move-EmPointer 319 239
        $changed = $true
        try { $now = Wait-EmStable $Game.Window 30 -Unlike $before -MinDiff 20 } catch {
            $changed = -not (Test-ClickLost $Game $before $rand)
            if ($changed) { Wait-EmStable $Game.Window 120 -Unlike $before -MinDiff 0 | Out-Null }
            $now = Get-EmFrame $Game.Window
        }
        if ($changed) {
            Start-Sleep -Seconds 5
            if (Test-EmBusy) { Write-Step 'weiter: Tag läuft (Mitschnitt meldet Halte)'; return }
            $now = Get-EmFrame $Game.Window
        }
        if ((Get-EmScreen $now) -ne 'Hauptmenue') { Write-Step "weiter: gewirkt (Versuch $try)"; return }
        $top = 0
        for ($i = 0; $i -lt 320 * 75; $i++) { if ($now[$i] -ne $before[$i]) { $top++ } }
        if ($top -gt 200) { Write-Step "weiter: nächster Manager (Versuch $try)"; return }
        Write-Step ("weiter: dasselbe Hauptmenü ({0}), noch einmal" -f $(if ($changed) { 'Meldung geschlossen' } else { 'Klick ohne Wirkung' }))
    }
    throw '„Tag weiter“ wirkt nach 4 Klicks nicht'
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
        if (Test-EmBusy) { $quiet.Restart(); $sw.Restart() }
        if (-not $last -or (Compare-EmFrame $cur $last) -gt 3000) {
            $k++; Save-EmWindowImage $Game.Window (Join-Path $OutDir ('{0}_{1:D2}.png' -f $Name, $k)); $last = $cur
            $s = Get-EmScreen $cur
            Write-Step ("Bild {0}_{1:D2}{2}" -f $Name, $k, $(if ($s) { " ($s)" } else { '' }))
        }
        if ($quiet.Elapsed.TotalSeconds -ge $QuietSec) {
            # Live-Spiel und Tagesablauf verstellen die Mausempfindlichkeit des Originals: neu eichen.
            if (Test-PointerReady $Game) { return }
            Write-Step 'Ruhiges Bild ohne Mauszeiger: das Spiel rechnet, warte weiter'
            $quiet.Restart(); $prev = $null
            continue
        }
        $prev = $cur
        Start-Sleep -Milliseconds 300
    }
    Initialize-EmMouse $Game.Window | Out-Null
}

# Sichern aus dem Hauptmenü: „Gemischtes“ → „Sichern“, Laufwerk D:, den geladenen Stand (einzige Zeile) zweimal anklicken,
# Rückfrage „File existiert bereits. Überschreiben ?“ mit „Ach bitte!“ bestätigen. Überschrieben wird nur die Kopie im
# Arbeitsordner D\; das Ergebnis kommt als <name>.HOK in den Ausgabeordner. Danach lässt das Original nicht mehr
# weiterspielen (docs/vorlagen/dosbox-aufnahme.md): „sichern“ ist der letzte Schritt eines Ablaufs.
function Invoke-Save($Game, [string]$Name) {
    $file = Join-Path $Game.Run "D\$($Game.Name.ToUpperInvariant())"
    $written = (Get-Item $file).LastWriteTimeUtc
    Wait-EmScreen $Game.Window @('Hauptmenue') 30 | Out-Null
    Initialize-EmMouse $Game.Window | Out-Null   # nach einem Spiel stimmt die Eichung nicht mehr
    Move-EmPointer 319 239
    Wait-EmStable $Game.Window 30 | Out-Null     # das Hauptmenü nimmt erst nach dem Aufbau Klicks an
    Start-Sleep -Seconds 1
    # Große Kachel „Gemischtes“ (Platz 6), dann kleine Kachel „Sichern“ (Platz 1). Nach einem Spieltag nimmt das Hauptmenü
    # Klicks anfangs nicht zuverlässig an (Probe 08.12.2026: erster Klick auf die Kachel ohne Wirkung, ein Klick auf
    # „Sichern“ schloss die Reihe der kleinen Kacheln wieder): beides wiederholen, bis der Dialog „Speichern“ offen ist.
    for ($try = 1; ; $try++) {
        Invoke-EmClick 198 168 -HoldMs 200
        Move-EmPointer 319 239
        Start-Sleep -Seconds 2
        Invoke-EmClick 80 220 -HoldMs 200
        Move-EmPointer 319 239
        try { Wait-EmScreen $Game.Window @('Laden') 6 | Out-Null; break }   # „Speichern“ hat den Aufbau des Laden-Dialogs
        catch { Write-Step "Sichern: Dialog nach Versuch $try nicht offen" }
        if ($try -ge 5) { throw 'Sichern: Dialog „Speichern“ öffnet sich nicht' }
        Start-Sleep -Seconds 1
    }
    Start-Sleep -Seconds 1
    Invoke-EmClick 258 213 -HoldMs 300          # Laufwerk D:
    Start-Sleep -Seconds 2
    Move-EmPointer 319 239; Start-Sleep -Milliseconds 300
    $rows = Find-EmSaveRows (Get-EmFrame $Game.Window)
    if ($rows.Count -ne 1) { throw "Sichern: Laufwerk D: zeigt $($rows.Count) Spielstände statt einem" }
    $x = 60 + 80 * $rows[0][0]; $y = 58 + 7 * $rows[0][1]
    Invoke-EmClick $x $y -HoldMs 300; Start-Sleep -Milliseconds 800
    Invoke-EmClick $x $y -HoldMs 300
    Wait-EmStable $Game.Window 15 | Out-Null
    Invoke-EmClick 105 172 -HoldMs 300          # „Ach bitte!“
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while ((Get-Item $file).LastWriteTimeUtc -eq $written) {
        if ($sw.Elapsed.TotalSeconds -gt 20) { throw 'Sichern: Spielstand wurde nicht geschrieben' }
        Start-Sleep -Milliseconds 300
    }
    Wait-EmScreen $Game.Window @('Hauptmenue') 30 | Out-Null
    $target = Join-Path $OutDir "$Name.HOK"
    Copy-Item $file $target -Force
    Write-Step "Gesichert: $target"
}

Write-Step "Ablauf $file, Spielstand $SaveGame, DOS-Uhr $DosDate $DosTime"
$done = $false
for ($attempt = 1; $attempt -le $MaxAttempts -and -not $done; $attempt++) {
    $state = @{}
    try {
        $game = Start-EmGame -SaveGame $SaveGame -GameData $GameData -DosBox $DosBox -Run (Join-Path $OutDir "lauf$attempt") `
            -DosDate $DosDate -DosTime $DosTime -NoLoad:$OhneLaden -State $state -Log { param($t) Write-Step "Lauf ${attempt}: $t" } `
            -Debugger:$Mitschnitt -DebuggerReady $(if ($Mitschnitt) { Join-Path $OutDir "mitschnitt_lauf$attempt.tsv.status" } else { '' }) `
            -OnStart $(if ($Mitschnitt -or $Strafbank) { {
                param($proc)
                if ($Strafbank) {
                    $state.Beobachter = Start-Process powershell.exe -PassThru -WindowStyle Hidden -ArgumentList @('-NoProfile',
                        '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $PSScriptRoot 'strafbank.ps1'), '-DosPid', $proc.Id,
                        '-Out', (Join-Path $OutDir "strafbank_lauf$attempt.tsv"), '-EmExe', (Join-Path $GameData 'em.exe'))
                }
                if (-not $Mitschnitt) { return }
                $tsv = Join-Path $OutDir "mitschnitt_lauf$attempt.tsv"
                $targs = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $PSScriptRoot 'mitschnitt.ps1'),
                    '-DosPid', $proc.Id, '-Out', $tsv, '-EmExe', (Join-Path $GameData 'em.exe'))
                if ($Schreiber) { $targs += @('-Watch', (Resolve-Path $Schreiber).Path) }
                if ($SchreiberMitHalt) { $targs += '-WatchMitHalt' }
                $state.Treiber = Start-Process powershell.exe -PassThru -WindowStyle Hidden -ArgumentList $targs
                Set-EmBusyFile "$tsv.status"
                Write-Step "Mitschnitt: $tsv"
            } } else { $null })
        if (-not $game) {
            Save-EmWindowImage $state.Window (Join-Path $OutDir "handbuchfrage_lauf$attempt.png")
            Write-Step 'Handbuchfrage – Neustart'
            if ($DosTime) { $DosTime = Get-EmNextDosTime $DosTime; Write-Step "DOS-Uhr jetzt $DosTime" }
            continue
        }
        Write-Step (Format-EmStartClock $DosDate $DosTime $attempt)
        # Speicher-Haltepunkte erst ab hier (mitschnitt.ps1 setzt sie beim nächsten Halt in random/lrandom).
        if ($SchreiberMitHalt) { Set-Content -Encoding ascii (Join-Path $OutDir "mitschnitt_lauf$attempt.tsv.watch") 'ab Hauptmenü' }
        Set-Content -Encoding ascii (Join-Path $OutDir 'startuhr.txt') ("$DosDate $DosTime").Trim()
        foreach ($s in $steps) {
            $a = $s.Args
            Write-Step ("Schritt {0}: {1} {2}" -f $s.Line, $s.Cmd, ($a -join ' '))
            Assert-EmFocus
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
                'weiter' { Invoke-Continue $game }
                'sichern' { Invoke-Save $game $a[0] }
                'zustand' {
                    # Nur lesen (ReadProcessMemory): Sitzungskennung, rand- und lrandom-Zustand wie srand-probe.ps1.
                    $live = @(Read-EmDgroup $game.Proc.Id @(0x2C4, 0x5984, 0xE017) |
                        Where-Object { -not ($_.'0x2C4' -eq 0 -and $_.'0x5984' -eq 1) })
                    if ($live.Count -ne 1) { throw "DGROUP nicht eindeutig: $($live.Count) Fundstellen mit Laufzeitwerten" }
                    $row = "{0}`t{1}`t0x{2:X8}`t{3}" -f $a[0], $live[0].'0x2C4', $live[0].'0x5984', $live[0].'0xE017'
                    Add-Content -Encoding UTF8 (Join-Path $OutDir 'zustand.txt') $row
                    Write-Step "Zustand: $row"
                }
                'felder' {
                    # Nur lesen: je DGROUP-Adresse das Doppelwort ab dort (Bytes in Speicherreihenfolge), Zeile NAME in felder.txt.
                    $offs = @($a | Select-Object -Skip 1 | ForEach-Object { [Convert]::ToInt32($_, 16) })
                    $live = @(Read-EmDgroup $game.Proc.Id (@(0x2C4, 0x5984) + $offs) |
                        Where-Object { -not ($_.'0x2C4' -eq 0 -and $_.'0x5984' -eq 1) })
                    if ($live.Count -ne 1) { throw "DGROUP nicht eindeutig: $($live.Count) Fundstellen mit Laufzeitwerten" }
                    $cells = foreach ($o in $offs) {
                        $b = [BitConverter]::GetBytes([int]$live[0].('0x{0:X}' -f $o))
                        '{0:X4}={1}' -f $o, (($b | ForEach-Object { $_.ToString('X2') }) -join ' ')
                    }
                    $row = "$($a[0])`t" + ($cells -join "`t")
                    Add-Content -Encoding UTF8 (Join-Path $OutDir 'felder.txt') $row
                    Write-Step "Felder: $row"
                }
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
        if ($state.Beobachter -and -not $state.Beobachter.WaitForExit(15000)) { Stop-Process -Id $state.Beobachter.Id -Force }
        if ($state.Treiber) {
            if (-not $state.Treiber.WaitForExit(30000)) { Stop-Process -Id $state.Treiber.Id -Force; Write-Step 'Mitschnitt-Treiber beendet (Zeit)' }
            else { Write-Step "Mitschnitt-Treiber Rückgabe $($state.Treiber.ExitCode)" }
        }
    }
}

if (-not $done) { Write-Step "Gescheitert nach $MaxAttempts Läufen"; exit 1 }
Write-Step ('Fertig in {0:N1} s' -f $total.Elapsed.TotalSeconds)
