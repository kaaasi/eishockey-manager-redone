using System.Runtime.CompilerServices;
using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.UI.Screens.SaveLoad;

/// <summary>
/// Ort der Spielstände und Zustand des automatischen Speicherns, je <see cref="ScreenHost"/>.
/// </summary>
/// <remarks>
/// Je Host statt statisch, damit Tests mit eigenem Ordner parallel laufen. Der Standardordner ist <b>nicht</b> gesetzt
/// (Tests und Werkzeuge schreiben nichts); das Fenster setzt <see cref="DefaultDirectory"/> beim Start.
/// </remarks>
public sealed class SaveContext
{
    private static readonly ConditionalWeakTable<ScreenHost, SaveContext> Contexts = new();

    /// <summary>Spielstandordner, solange <see cref="Directory"/> nichts anderes sagt; <c>null</c> = nicht speichern.</summary>
    public static string? DefaultDirectory { get; set; }

    /// <summary>Üblicher Ort im Benutzerprofil, neben der Datei der Einstellungen.</summary>
    public static string UserDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "EishockeyManagerRedone", "Spielstaende");

    public static SaveContext For(ScreenHost host) => Contexts.GetValue(host, _ => new SaveContext());

    private string? _directory;

    /// <summary>Ordner der Spielstände dieses Hosts oder <c>null</c>, wenn keiner eingerichtet ist.</summary>
    public string? Directory
    {
        get => _directory ?? DefaultDirectory;
        set
        {
            _directory = value;
            _dialogDirectory = null;
            DriveDirectories.Clear();
        }
    }

    private string? _dialogDirectory;

    /// <summary>
    /// Verzeichnis, das der Laden/Sichern-Dialog zeigt: der Spielstandordner, bis der Dialog ihn über die Verzeichnisse der Liste verlässt;
    /// <c>null</c> setzt darauf zurück. Automatisches Speichern und Bestenliste bleiben bei <see cref="Directory"/>.
    /// [ORIGINAL] Beim Verlassen, auch nach Abbruch, merkt sich der Dialog Laufwerk und Verzeichnis (DGROUP 0x556E/0x5570, Datei
    /// 0x5E806–0x5E817), stellt das Verzeichnis des Programms wieder her (0x5E81F–0x5E835) und öffnet beim nächsten Mal dort
    /// (0x5DC6C–0x5DC87). Der Wert steht nicht im Spielstand und gilt bis zum Programmende.
    /// </summary>
    public string? DialogDirectory
    {
        get => _dialogDirectory ?? Directory;
        internal set => _dialogDirectory = value;
    }

    /// <summary>
    /// Zuletzt gezeigtes Verzeichnis je Laufwerk. [ORIGINAL] Der Knopf wechselt nur das Laufwerk (Datei 0x5E78C,
    /// INT 21h/0Eh); DOS merkt sich je Laufwerk das aktuelle Verzeichnis bis zum Programmende.
    /// </summary>
    internal Dictionary<char, string> DriveDirectories { get; } = [];

    /// <summary>
    /// [REMAKE] Wurzel zu einem Laufwerksbuchstaben oder <c>null</c>, wenn die Plattform keine Laufwerke kennt. Austauschbar für Tests.
    /// </summary>
    public Func<char, string?> DriveRoot { get; set; } = letter => OperatingSystem.IsWindows() ? letter + ":\\" : null;

    /// <summary>
    /// [REMAKE] Import eines Original-Spielstands (Datei, Datenbank, Saat). Austauschbar für den Verlaufsvergleich (Szenario <c>verlauf-tag</c>),
    /// der den Torhüterwert des Originals rechnet; das Spiel lässt die Vorgabe stehen.
    /// </summary>
    public Func<byte[], ClubDatabase, int, OriginalImportResult> Importer { get; set; } =
        (data, database, seed) => OriginalImport.TryImport(data, database, seed);

    /// <summary>
    /// Dateiname (mit Endung, in der Schreibweise der Platte), mit dem der Dialog zuletzt geladen oder gesichert hat; leer nach einem Abbruch. Der nächste
    /// Dialog, gleich ob Laden oder Sichern, belegt „FILENAME“ damit vor. [ORIGINAL] DGROUP 0xA780, gelesen Datei 0x5DDC6–0x5DDD1,
    /// geschrieben beim Verlassen 0x5E7F3–0x5E801 (nach Abbruch leer, 0x5E7A4–0x5E7AD).
    /// </summary>
    public string LastFileName { get; internal set; } = "";

    /// <summary>
    /// Überschreibt die Einstellung „Automatisch speichern“ für diesen Host (Tests); <c>null</c> = Einstellung
    /// <see cref="GameSettings.AutoSave"/> gilt.
    /// </summary>
    public bool? AutoSaveOverride { get; set; }

    public bool AutoSaveEnabled => AutoSaveOverride ?? GameSettings.Current.AutoSave;

    // ---- Zustand des automatischen Speicherns (siehe AutoSave) ------------------------------------

    /// <summary>
    /// Zähler der Hauptmenü-Aufrufe. [ORIGINAL] em.exe, DGROUP 0x5148, Anfangswert 1 in der Datei; er gehört nicht
    /// zum Spielstand und läuft beim Laden weiter.
    /// </summary>
    internal int AutoSaveCounter { get; set; } = AutoSave.InitialCounter;

    /// <summary>
    /// Letzter gezählter Zug (Spiel nach <see cref="ScreenHost.GameKey"/>, Saison, Tag, Manager), damit die Rückkehr aus einer Kachel
    /// nicht zählt, auch nicht nach einem Rücksprung der Session.
    /// </summary>
    internal ((GameSession? Session, int Replacements) Game, int Season, int Day, int Manager)? LastTurn { get; set; }

    /// <summary>Meldung des letzten gescheiterten automatischen Speicherns (für Tests); <c>null</c> = kein Fehler.</summary>
    public string? LastAutoSaveError { get; internal set; }

    /// <summary>Anzahl der bisher geschriebenen automatischen Spielstände (für Tests).</summary>
    public int AutoSaveWrites { get; internal set; }
}
