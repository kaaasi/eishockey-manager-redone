using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// [REMAKE] Mausereignisse zwischen zwei Bildern auf dem Weg von <see cref="InputQueue{TKey}"/> zu <see cref="ButtonField"/>: Ob ein Knopf
/// wirkt, hängt nur von der Folge der Ereignisse ab, nicht davon, wie sie sich auf Bilder verteilen.
/// </summary>
/// <remarks>
/// Folgen stehen als Text, Bilder durch „|“ getrennt: <c>L+</c>, <c>L-</c>, <c>R+</c>, <c>R-</c> und <c>M</c> (Bewegung), dahinter die Stelle:
/// <c>i</c> und <c>j</c> auf dem Knopf, <c>a</c>, <c>b</c> und <c>c</c> daneben. <c>drop</c> ruft <see cref="InputQueue{TKey}.DropCompleted"/> auf,
/// <c>blur</c> nimmt dem Fenster für dieses Bild den Fokus.
/// </remarks>
public sealed class MausereignisseKnopfTests
{
    private static readonly Rect Button = Widgets.ButtonRect(20, 30);

    private static (int X, int Y) Place(char name) => name switch
    {
        'i' => (25, 35),
        'j' => (30, 36),
        'a' => (200, 200),
        'b' => (25, 50), // knapp unter dem Knopf
        'c' => (18, 28), // knapp links über ihm
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static string Name((int X, int Y) at) => "ijabc".First(c => Place(c) == at).ToString();

    private sealed class ProbeScreen(ScreenHost host) : Screen(host)
    {
        public string Left { get; private set; } = "";
        public string Right { get; private set; } = "";
        public int Cancelled { get; private set; }

        public override void Update(InputState input, GameActions actions)
        {
            if (input.LeftClick)
                Left += Name((input.MouseX, input.MouseY));
            if (input.RightClick)
                Right += Name((input.MouseX, input.MouseY));
            if (input.LeftButtonLeft)
                Cancelled++;
        }

        public override void Draw(Surface surface, GameView view) => surface.Buttons.Add(Button);
    }

    /// <summary>Bildschleife des Fensters ohne Fenster: dieselbe Übertragung in <see cref="InputState"/>, Abfrage je Bild wie gemeldet.</summary>
    private sealed class Loop
    {
        private readonly ScreenDriver _driver = new(new ScreenHost(null!));
        private readonly bool[] _down = new bool[2];
        private (int X, int Y) _mouse = Place('a');

        public Loop()
        {
            Screen = new ProbeScreen(_driver.Host);
            _driver.Host.Show(Screen);
            _driver.Frame();
        }

        public InputQueue<char> Queue { get; } = new();
        public ProbeScreen Screen { get; private set; }

        public void Run(string script)
        {
            foreach (var frame in script.Split('|'))
            {
                var active = true;
                foreach (var e in frame.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (e == "drop")
                        Queue.DropCompleted();
                    else if (e == "blur")
                        active = false;
                    else
                        Report(e);
                }
                Next(active);
            }
            for (var i = 0; i < 20; i++) // mehr, als eine Folge Ereignisse hat: Die Warteschlange ist danach leer
                Next();
        }

        private void Report(string e)
        {
            _mouse = Place(e[^1]);
            if (e[0] == 'M')
            {
                Queue.Move(_mouse.X, _mouse.Y);
                return;
            }
            var button = e[0] == 'L' ? MouseButton.Left : MouseButton.Right;
            _down[(int)button] = e[1] == '+';
            if (e[1] == '+')
                Queue.ButtonDown(button, _mouse.X, _mouse.Y);
            else
                Queue.ButtonUp(button, _mouse);
        }

        public void Next(bool active = true, bool draw = true)
        {
            var frame = Queue.Next(active, _down[0], _down[1]);
            if (!active)
                _driver.Host.CancelButton();
            var input = new InputState();
            frame.CopyMouseTo(input, _mouse, at => at);
            _driver.Host.Update(input);
            if (draw)
                _driver.Host.Draw(_driver.Surface);
        }

        /// <summary>Anderer Bildschirm, noch nicht gezeichnet.</summary>
        public void Switch() => _driver.Host.Show(Screen = new ProbeScreen(_driver.Host));

        /// <summary>Meldet die Ereignisse und lässt ein Bild ohne Zeichnen laufen.</summary>
        public void RunUndrawn(string frame)
        {
            foreach (var e in frame.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                Report(e);
            Next(draw: false);
        }
    }

    // ---- Herausziehen ------------------------------------------------------------------------------

    /// <summary>Heraus und wieder hinein bricht ab, gleich wie sich Drücken, Bewegungen und Loslassen auf Bilder verteilen.</summary>
    [Theory]
    [InlineData("L+i | Ma Mi L-i")]
    [InlineData("L+i | Ma Mi | L-i")]
    [InlineData("L+i | Ma | Mi L-i")]
    [InlineData("L+i | Ma | Mi | L-i")]
    [InlineData("L+i Ma Mi L-i")]
    [InlineData("L+i Ma Mi | L-i")]
    [InlineData("L+i Ma | Mi L-i")]
    [InlineData("L+i Ma | Mi | L-i")]
    [InlineData("L+i | Mb Mi L-i")]
    [InlineData("L+i | Mc Mi L-i")]
    [InlineData("L+i | Mj Ma Mb Mj Mi L-i")]
    [InlineData("L+i | Ma R+a R-a Mi L-i")] // die Bewegungen stehen nicht hintereinander
    [InlineData("L+i | R+a Mi L-i")] // die Stelle des rechten Drückens meldet das Verlassen
    [InlineData("R+i | L+i | R-a Mi L-i")] // ebenso die des rechten Loslassens
    public void HerausUndZurueck_BrichtAb(string script)
    {
        var loop = new Loop();
        loop.Run(script);
        Assert.Equal(("", 1), (loop.Screen.Left, loop.Screen.Cancelled));
        loop.Run("L+i L-j"); // ein neues Drücken gilt wieder
        Assert.Equal(("j", 1), (loop.Screen.Left, loop.Screen.Cancelled));
    }

    /// <summary>Bewegungen vor dem Drücken und nach dem Loslassen gehören nicht dazu, Bewegungen auf dem Knopf brechen nicht ab.</summary>
    [Theory]
    [InlineData("L+i | L-i Ma", "i")]
    [InlineData("L+i L-i Ma", "i")]
    [InlineData("L+i | Mj Mi Mj L-j", "j")]
    [InlineData("Ma Mb Mi L+i Mj L-j Ma", "j")]
    [InlineData("L+i | L-i Ma Mi L+i L-i", "ii")]
    [InlineData("L+i Ma L-a Mi L+i L-i", "i")]
    [InlineData("L+a Mi L-i", "a")] // daneben gedrückt: wirkt beim Drücken
    public void NurBewegungenBeimHaltenZaehlen(string script, string clicks)
    {
        var loop = new Loop();
        loop.Run(script);
        Assert.Equal(clicks, loop.Screen.Left);
    }

    /// <summary>Gedrückt, bevor der neue Bildschirm gezeichnet ist: Auch das Verlassen in dieser Zeit zählt.</summary>
    [Theory]
    [InlineData("L+i", "Mj", "i")]
    [InlineData("L+i", "Ma Mi", "")]
    [InlineData("L+i Ma Mi", "", "")]
    [InlineData("L+i", "Ma", "")]
    public void VerlassenVorDemErstenBild_BrichtAb(string first, string second, string clicks)
    {
        var loop = new Loop();
        loop.Switch();
        loop.RunUndrawn(first);
        loop.RunUndrawn(second);
        loop.Next(draw: false);
        loop.Run("");
        loop.Run("Mi L-i");
        Assert.Equal(clicks, loop.Screen.Left);
    }

    /// <summary>Viele Bewegungen je Bild: Jedes Bild zeigt die letzte Stelle, und das Loslassen wirkt ohne Verzug.</summary>
    [Fact]
    public void VieleBewegungenJeBild_KeineVerzoegerung()
    {
        var queue = new InputQueue<char>();
        queue.ButtonDown(MouseButton.Left, 0, 0);
        queue.Next(true, true, false);
        for (var f = 0; f < 200; f++)
        {
            for (var m = 0; m < 500; m++)
                queue.Move(m % 300, f);
            queue.Move(f, 200 - f);
            Assert.Equal((f, 200 - f), queue.Next(true, true, false).Position((9, 9)));
        }
        queue.Move(1, 1);
        queue.ButtonUp(MouseButton.Left, (2, 2));
        var last = queue.Next(true, false, false);
        Assert.Equal((false, (2, 2)), (last.LeftDown, last.Position((9, 9))));
    }

    // ---- Beide Tasten ------------------------------------------------------------------------------

    /// <summary>Die Stelle des linken Klicks kommt nur vom Loslassen links, die des rechten nur vom Drücken rechts.</summary>
    [Theory]
    [InlineData("R+i | L+i | L-i Ma R-a", "i", "i")]
    [InlineData("R+i | L+i | Ma L-a Mi R-i", "", "i")]
    [InlineData("R+i | L+i | L-j R-i", "j", "i")]
    [InlineData("R+i | L+i | R-i L-j", "j", "i")]
    [InlineData("R+i L+i L-i Ma R-a", "i", "i")]
    [InlineData("R+i L+i Ma L-a Mi R-i", "", "i")]
    [InlineData("L+i | L-i Ma R+a", "i", "a")] // rechts gedrückt nach dem Loslassen links
    [InlineData("L+i | L-i Ma R+a R-a", "i", "a")]
    [InlineData("L+i | Ma L-a Mi R+i", "", "i")]
    [InlineData("L+i L-i R+j", "i", "j")]
    [InlineData("L+i | R+j L-i", "i", "")] // beim Halten geht das rechte Drücken verloren, seine Stelle zählt links nicht
    [InlineData("L+i | R+j L-a", "", "")]
    [InlineData("L+i R+j R-j L-i", "i", "")]
    [InlineData("L+i | R+j | L-i Ma R-a", "i", "")]
    [InlineData("L+a | R+b L-i", "a", "b")]
    [InlineData("L+a R+b R-b L-a", "a", "b")]
    public void BeideTasten_JedeAnIhrerStelle(string script, string left, string right)
    {
        var loop = new Loop();
        loop.Run(script);
        Assert.Equal((left, right), (loop.Screen.Left, loop.Screen.Right));
    }

    // ---- Fokus, Verfall, Ersatzweg -----------------------------------------------------------------

    /// <summary>Ohne Fokus gilt der Knopf als losgelassen; danach wirkt erst ein neues Drücken.</summary>
    [Theory]
    [InlineData("L+i | blur L-i", "")]
    [InlineData("L+i | blur | L-i", "")]
    [InlineData("L+i | blur Ma Mi | L-i", "")]
    [InlineData("blur L+i | Ma Mi L-i", "")]
    [InlineData("L+i | blur L-i Ma R+a | R-i", "")]
    [InlineData("L+i | blur L-i | L+j L-j", "j")]
    public void OhneFokus_WirktNicht(string script, string clicks)
    {
        var loop = new Loop();
        loop.Run(script);
        Assert.Equal((clicks, ""), (loop.Screen.Left, loop.Screen.Right));
    }

    /// <summary>Verfall beendeter Eingaben: Das Verlassen eines gehaltenen Knopfs bleibt, das eines verfallenen Klicks trifft den nächsten nicht.</summary>
    [Theory]
    [InlineData("L+i | Ma Mi L-i drop", "", "")]
    [InlineData("L+i | Ma R+a R-a Mi drop | L-i", "", "")]
    [InlineData("L+i | L-i Ma R+a R-a drop", "i", "")]
    [InlineData("R+i | L+i | L-i Ma R-a drop", "i", "i")]
    [InlineData("L+i Ma Mi L-i drop", "", "")]
    [InlineData("L+i Ma Mi L-i L+i drop | L-j", "j", "")]
    [InlineData("L+i Ma Mi drop | L-i", "", "")]
    public void VerfallBeendeterEingaben(string script, string left, string right)
    {
        var loop = new Loop();
        loop.Run(script);
        Assert.Equal((left, right), (loop.Screen.Left, loop.Screen.Right));
    }

    /// <summary>Ersatzweg ohne Ereignisse (<see cref="InputQueue{TKey}.Poll"/>): je Bild eine Stelle und der Zustand beider Tasten.</summary>
    [Theory]
    [InlineData("i:L i:", "i", "")]
    [InlineData("i:L a:L i:L i:", "", "")]
    [InlineData("i:L a:L i:", "", "")]
    [InlineData("i:L a:", "", "")]
    [InlineData("i:R i:LR i:R a:", "i", "i")]
    [InlineData("i:R i:LR a:R i:", "", "i")]
    [InlineData("i:R i:LR i:", "i", "i")]
    [InlineData("i:L j:R a:", "j", "j")] // links los und rechts gedrückt im selben Bild
    [InlineData("i:L j:LR i:R a:", "i", "")]
    [InlineData("i:LR j:", "j", "")] // rechts zugleich gedrückt: geht beim Halten verloren
    public void Ersatzweg_OhneEreignisse(string script, string left, string right)
    {
        var loop = new Loop();
        foreach (var step in script.Split(' '))
        {
            var (x, y) = Place(step[0]);
            loop.Queue.Poll(x, y, step.Contains('L'), step.Contains('R'));
            loop.Next();
        }
        for (var i = 0; i < 4; i++)
        {
            loop.Queue.Poll(200, 200, false, false);
            loop.Next();
        }
        Assert.Equal((left, right), (loop.Screen.Left, loop.Screen.Right));
    }

    /// <summary>
    /// Zufällige Folgen gegen ein Modell, das die Ereignisse einzeln auswertet: Die Klicks sind gleich, wo immer die Bilder beginnen.
    /// </summary>
    [Fact]
    public void ZufaelligeFolgen_WieEinzelnAusgewertet()
    {
        for (var seed = 0; seed < 3000; seed++)
        {
            var random = new Random(seed);
            var (left, right, onButton, expected, script) = (false, false, false, "", "");
            for (var n = random.Next(2, 14); n > 0; n--)
            {
                var place = "iiijjabc"[random.Next(8)];
                var kind = random.Next(5);
                var inside = place is 'i' or 'j';
                if (kind is 0 or 1)
                {
                    left = !left;
                    script += left ? "L+" : "L-";
                    if (left ? !inside : onButton && inside)
                        expected += place;
                    onButton = left && inside;
                }
                else
                {
                    if (kind == 2)
                        right = !right;
                    script += kind != 2 ? "M" : right ? "R+" : "R-";
                    onButton &= inside;
                }
                script += place + (random.Next(3) == 0 ? " | " : " ");
            }
            var loop = new Loop();
            loop.Run(script);
            Assert.True(expected == loop.Screen.Left, $"Startwert {seed}: {script}: Soll „{expected}“, Ist „{loop.Screen.Left}“");
        }
    }

    // ---- Löschdialog -------------------------------------------------------------------------------

    /// <summary>
    /// Rückfrage vor dem Löschen: Wer aus „Mach schon!“ herauszieht, behält Datei und Frage, auch wenn die Maus vor dem Loslassen zurückkommt. Die
    /// Stellen laufen durch die Umrechnung eines dreifach vergrößerten Fensters mit Rand.
    /// </summary>
    [GameDataTheory]
    [InlineData(false, false, true)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    [InlineData(false, false, false)] // ohne Herausziehen wird gelöscht
    [InlineData(true, false, false)]
    public void Loeschfrage_HerausUndZurueck_BehaeltDieDatei(bool withPress, bool separateRelease, bool leave)
    {
        const int scale = 3, border = 40;
        var folder = Directory.CreateTempSubdirectory("em-maus-");
        try
        {
            var d = ScreenDriver.Create(TestGameData.Load());
            var context = SaveContext.For(d.Host);
            (context.Directory, context.AutoSaveOverride) = (folder.FullName, false);
            d.StartNewGame();
            var file = Path.Combine(folder.FullName, "WEG.ems");
            SaveFiles.WriteAtomic(file, SaveGame.Save(d.Game));
            d.OpenTile("Laden");
            d.Type("weg");
            d.Click(SaveLoadScreen.DeleteButton.X + 5, SaveLoadScreen.DeleteButton.Y + 5);
            var screen = Assert.IsType<SaveLoadScreen>(d.Host.Current);
            Assert.True(screen.IsConfirming);

            var queue = new InputQueue<char>();
            var (x, y) = (border + (OriginalDialog.LeftButton.X + 5) * scale, (OriginalDialog.LeftButton.Y + 5) * scale);
            queue.ButtonDown(MouseButton.Left, x, y);
            if (!withPress)
                Next(true);
            if (leave)
                queue.Move(border + 200 * scale, 235 * scale);
            queue.Move(x, y);
            if (separateRelease)
                Next(true);
            Assert.True(File.Exists(file));
            queue.ButtonUp(MouseButton.Left, (x, y));
            for (var i = 0; i < 3; i++)
                Next(false);
            Assert.Equal((leave, leave), (File.Exists(file), screen.IsConfirming));

            void Next(bool down)
            {
                var frame = queue.Next(true, down, false);
                d.Frame(i => frame.CopyMouseTo(i, (0, 0), at => ((at.X - border) / scale, at.Y / scale)));
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
