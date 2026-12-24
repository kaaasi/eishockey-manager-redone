using System.Diagnostics;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace EishockeyManager.UmbauModul;

/// <summary>
/// Semantikmodell aller Projekte der Solution, die den Kern benutzen. Quelldateien, Verweise und Schalter kommen aus den
/// Compiler-Argumenten des echten Builds, damit das Modell nichts anderes sieht als der Compiler.
/// </summary>
internal sealed class Workspace
{
    public const string CoreAssembly = "EishockeyManager.Core";

    private sealed record Project(string Name, CSharpCommandLineArguments Arguments);

    private readonly List<Project> _projects;

    /// <summary>Quelltexte nach vollem Pfad; verknüpfte Dateien stehen nur einmal hier, auch wenn mehrere Projekte sie übersetzen.</summary>
    private readonly Dictionary<string, SourceText> _texts;

    public string Root { get; }

    /// <summary>Kompilate in Verweisreihenfolge, der Kern zuerst.</summary>
    public IReadOnlyList<CSharpCompilation> Compilations { get; }

    public CSharpCompilation Core => Compilations.Single(c => c.AssemblyName == CoreAssembly);

    private Workspace(string root, List<Project> projects, Dictionary<string, SourceText> texts)
    {
        Root = root;
        _projects = projects;
        _texts = texts;
        Compilations = Compile(texts);
    }

    public static Workspace Load(string root)
    {
        if (!File.Exists(Path.Combine(root, "EishockeyManager.slnx")))
            throw new AbortException($"{root} ist kein Klon des Projekts (EishockeyManager.slnx fehlt).");
        // Verweise und erzeugte Dateien (obj/) entstehen erst im Build.
        var build = Dotnet(root, "build", "EishockeyManager.slnx", "-c", "Release", "-nologo", "-v", "q");
        if (build.Code != 0)
            throw new AbortException("Der Ausgangsstand baut nicht:\n" + Tail(build.Output));
        var projects = new List<Project>();
        foreach (var file in Directory.GetFiles(root, "*.csproj", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (!relative.StartsWith("src/", StringComparison.Ordinal) && !relative.StartsWith("tests/", StringComparison.Ordinal))
                continue;
            var arguments = CompilerArguments(file);
            if (arguments.CompilationName == CoreAssembly || arguments.MetadataReferences.Any(r => AssemblyOf(r.Reference) == CoreAssembly))
                projects.Add(new(arguments.CompilationName!, arguments));
        }
        if (projects.All(p => p.Name != CoreAssembly))
            throw new AbortException("Kern-Projekt nicht gefunden.");
        var texts = new Dictionary<string, SourceText>(StringComparer.Ordinal);
        foreach (var path in projects.SelectMany(p => p.Arguments.SourceFiles).Select(f => Path.GetFullPath(f.Path)).Distinct(StringComparer.Ordinal))
        {
            using var stream = File.OpenRead(path);
            texts[path] = SourceText.From(stream);
        }
        return new Workspace(root, Sorted(projects), texts);
    }

    /// <summary>Dieselben Projekte mit geänderten Quelltexten (Prüfung vor dem Schreiben).</summary>
    public Workspace With(IReadOnlyDictionary<string, SourceText> changed)
    {
        var texts = new Dictionary<string, SourceText>(_texts, StringComparer.Ordinal);
        foreach (var (path, text) in changed)
            texts[path] = text;
        return new Workspace(Root, _projects, texts);
    }

    public SourceText Text(string path) => _texts[path];

    public bool Contains(string path) => _texts.ContainsKey(path);

    public string Relative(string path) => Path.GetRelativePath(Root, path).Replace('\\', '/');

    /// <summary>Alle Fehler des Semantikmodells, je Stelle einmal.</summary>
    public IReadOnlyList<string> Errors() =>
        [.. Compilations.SelectMany(c => c.GetDiagnostics()).Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => $"{Relative(d.Location.GetLineSpan().Path)}:{d.Location.GetLineSpan().StartLinePosition.Line + 1}: {d.Id} {d.GetMessage()}")
            .Distinct()];

    /// <summary>Kommentarverweise (<c>cref</c>), die kein Symbol finden; der Compiler meldet sie nur mit erzeugter Dokumentationsdatei.</summary>
    public IReadOnlySet<string> DeadReferences()
    {
        var dead = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var compilation in Compilations)
            foreach (var tree in compilation.SyntaxTrees.Where(t => Contains(t.FilePath)))
            {
                var model = compilation.GetSemanticModel(tree);
                foreach (var cref in tree.GetRoot().DescendantNodes(descendIntoTrivia: true).OfType<XmlCrefAttributeSyntax>().Select(a => a.Cref))
                    if (model.GetSymbolInfo(cref) is { Symbol: null, CandidateSymbols.IsEmpty: true })
                        dead.Add($"{Relative(tree.FilePath)}: {cref}");
            }
        return dead;
    }

    private List<CSharpCompilation> Compile(Dictionary<string, SourceText> texts)
    {
        var done = new Dictionary<string, CSharpCompilation>(StringComparer.Ordinal);
        foreach (var project in _projects)
        {
            var arguments = project.Arguments;
            // Kommentarverweise (cref) gehören zum Umbau, auch wenn der Build sie nicht auswertet.
            var parse = arguments.ParseOptions.WithDocumentationMode(DocumentationMode.Parse);
            var trees = arguments.SourceFiles.Select(f => Path.GetFullPath(f.Path)).Distinct(StringComparer.Ordinal)
                .Select(path => CSharpSyntaxTree.ParseText(texts[path], parse, path));
            var references = arguments.MetadataReferences.Select(r => done.TryGetValue(AssemblyOf(r.Reference), out var own)
                ? own.ToMetadataReference()
                : (MetadataReference)MetadataReference.CreateFromFile(r.Reference, r.Properties));
            var compilation = CSharpCompilation.Create(project.Name, trees, references, arguments.CompilationOptions
                .WithMetadataImportOptions(MetadataImportOptions.All)
                .WithConcurrentBuild(true));
            var generators = arguments.AnalyzerReferences
                .Select(a => new AnalyzerFileReference(a.FilePath, Loader.Instance))
                .SelectMany(a => a.GetGenerators(LanguageNames.CSharp)).ToArray();
            CSharpGeneratorDriver.Create(generators, parseOptions: parse).RunGeneratorsAndUpdateCompilation(compilation, out var complete, out _);
            done[project.Name] = (CSharpCompilation)complete;
        }
        return [.. done.Values];
    }

    private static List<Project> Sorted(List<Project> projects)
    {
        var result = new List<Project>();
        while (result.Count < projects.Count)
        {
            var next = projects.First(p => !result.Contains(p) && p.Arguments.MetadataReferences.Select(r => AssemblyOf(r.Reference))
                .All(name => projects.All(q => q.Name != name) || result.Any(q => q.Name == name)));
            result.Add(next);
        }
        return result;
    }

    private static string AssemblyOf(string path) => Path.GetFileNameWithoutExtension(path);

    private static CSharpCommandLineArguments CompilerArguments(string project)
    {
        var directory = Path.GetDirectoryName(project)!;
        var (code, output) = Dotnet(directory, "msbuild", project, "-nologo", "-t:Compile", "-p:Configuration=Release", "-p:DesignTimeBuild=true",
            "-p:BuildProjectReferences=false", "-p:SkipCompilerExecution=true", "-p:ProvideCommandLineArgs=true",
            "-p:NonExistentFile=__immer_uebersetzen__", "-getItem:CscCommandLineArgs");
        if (code != 0)
            throw new AbortException($"Compiler-Argumente von {project}:\n{Tail(output)}");
        using var json = JsonDocument.Parse(output);
        var lines = json.RootElement.GetProperty("Items").GetProperty("CscCommandLineArgs").EnumerateArray()
            .Select(i => i.GetProperty("Identity").GetString()!).ToArray();
        if (lines.Length == 0)
            throw new AbortException($"Keine Compiler-Argumente für {project}.");
        var arguments = CSharpCommandLineParser.Default.Parse(lines, directory, sdkDirectory: null);
        return arguments.Errors.Any(e => e.Severity == DiagnosticSeverity.Error)
            ? throw new AbortException($"Compiler-Argumente von {project}: {arguments.Errors[0]}")
            : arguments;
    }

    private static (int Code, string Output) Dotnet(string directory, params string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet", arguments) { WorkingDirectory = directory, RedirectStandardOutput = true };
        // Kein Rest dieses Laufs (MSBuild-Knoten, Compiler-Server) soll weiterleben.
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output);
    }

    private static string Tail(string text) => string.Join('\n', text.TrimEnd().Split('\n').TakeLast(15));

    private sealed class Loader : IAnalyzerAssemblyLoader
    {
        public static readonly Loader Instance = new();

        public void AddDependencyLocation(string fullPath)
        {
        }

        public System.Reflection.Assembly LoadFromPath(string fullPath) => System.Reflection.Assembly.LoadFrom(fullPath);
    }
}
