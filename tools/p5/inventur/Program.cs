// P5-Inventur: Mitglieder der Core-Assembly je Modul und Zugriffe je Modulpaar aus dem IL.
// Aufruf: dotnet run -- <repo> <ausgabeordner>   (Repo vorher mit -c Release gebaut)
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
var repo = Path.GetFullPath(args[0]); var outDir = args[1]; Directory.CreateDirectory(outDir);
var coreSrc = Path.Combine(repo, "src/EishockeyManager.Core");
var testBin = Directory.GetDirectories(Path.Combine(repo, "tests/EishockeyManager.UI.Tests/bin/Release"))[0];
string Bin(string p) => Directory.GetDirectories(Path.Combine(repo, p, "bin/Release"))[0];
var dirs = new[] { testBin, Bin("tests/EishockeyManager.Core.Tests"), Bin("src/EishockeyManager.Desktop"), Bin("src/EishockeyManager.Tools"), Bin("src/EishockeyManager.Viewer") };
AppDomain.CurrentDomain.AssemblyResolve += (_, e) =>
{
    var n = new AssemblyName(e.Name).Name;
    var hit = dirs.Select(d => Path.Combine(d, n + ".dll")).FirstOrDefault(File.Exists);
    return hit is null ? null : Assembly.LoadFrom(hit);
};
var core = Assembly.LoadFrom(Path.Combine(testBin, "EishockeyManager.Core.dll"));

// ---------- Modulkarte (docs/arbeitspakete.md, Spur p5-schnitt) ----------
static string ModuleOf(string f)
{
    bool S(string p) => f.StartsWith(p, StringComparison.Ordinal);
    if (f.EndsWith("Residue") || S("OriginalImport") || S("OriginalExport") || f is "Highscore" or "Manager.HokFields" or "GameState.LoadQuirk"
        or "GameState.HighscoreKey" or "GameState.HistoryEmpty" or "GameState.RecordOpponentFill" or "GameState.VacantGoals" or "GameState.WorldCupRow") return "Originalstand";
    if (S("SaveGame") || S("GameSession")) return "Spielstand";
    if (S("Rng.") || f == "DayCounter") return "Zufall";
    if (S("SeasonFlow") || f is "SeasonDismissal" or "SeasonRecord" or "NewGame" or "GameSetup" || S("GameState.SeasonEnd") || S("GameState.AddManager")) return "Saison";
    if (S("MatchEngine") || f is "MatchGate" or "LiveClock") return "Spiel";
    if (S("Squad.") || S("Player.") || f is "Club.LineEnergy" or "GameState.TacticsLeft" or "GameState.TeamForm") return "Kader";
    if (S("Transfer")) return "Transfer";
    if (S("Finance") || f is "ManagerFinance.LastIncome" or "StadiumStatistics" or "GameState.CompareStockDay") return "Finanzen";
    if (S("CupsNational") || f is "CupsWorld" or "GameState.NationSlots" or "GameState.NationalPowerPlay" or "GameState.WorldCupSquad") return "Nationalmannschaft";
    if (S("Cups") || f is "Playoffs" or "Season" or "MeetingHistory" or "MatchDayTables" or "GameState.DebCupReached" or "GameState.Spielplan" or "GameState.TableBackup") return "Wettbewerbe";
    if (S("Statistics")) return "Statistik";
    if (f is "GameState" or "GameState.DailyRun" or "GameState.HotSeat" or "GameState.Integration" or "GameState.MainMenu" or "GameState.Manager"
        or "GameState.MatchDayFields" or "GameState.Watch" or "Manager.Season" or "ClubIdentity" or "GameOptions") return "Ablauf";
    return "?" + f;
}
string[] modules = ["Ablauf", "Saison", "Spiel", "Kader", "Transfer", "Finanzen", "Wettbewerbe", "Nationalmannschaft", "Statistik", "Originalstand", "Spielstand", "Zufall"];
var files = Directory.GetFiles(coreSrc, "*.cs").Select(Path.GetFileNameWithoutExtension).OrderBy(f => f, StringComparer.Ordinal).ToList();
var fileMods = files.ToDictionary(f => f, ModuleOf);
foreach (var q in fileMods.Where(m => m.Value[0] == '?')) Console.WriteLine("OHNE MODUL " + q.Key);

// ---------- Syntax: Fundstelle der Typen, Felder, Eigenschaften ----------
var typeFile = new Dictionary<string, string>(); var memberFile = new Dictionary<string, string>(); var lineCount = new Dictionary<string, int>();
foreach (var f in files)
{
    var text = File.ReadAllText(Path.Combine(coreSrc, f + ".cs")); lineCount[f] = text.Count(c => c == '\n');
    var root = CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Preview)).GetCompilationUnitRoot();
    foreach (var t in root.DescendantNodes().OfType<BaseTypeDeclarationSyntax>())
    {
        var full = string.Join("+", t.AncestorsAndSelf().OfType<BaseTypeDeclarationSyntax>().Reverse().Select(x =>
            x.Identifier.Text + (x is TypeDeclarationSyntax { TypeParameterList.Parameters.Count: > 0 and var n } ? "`" + n : "")));
        if (!typeFile.TryGetValue(full, out var old) || f.Length < old.Length) typeFile[full] = f;
        void M(string n) => memberFile[full + "." + n] = f;
        if (t is EnumDeclarationSyntax en) { foreach (var m in en.Members) M(m.Identifier.Text); continue; }
        if (t is TypeDeclarationSyntax { ParameterList: not null }) M(".ctor");
        if (t is TypeDeclarationSyntax { ParameterList: { } pl }) foreach (var p in pl.Parameters) M(p.Identifier.Text);
        foreach (var m in ((TypeDeclarationSyntax)t).Members)
            switch (m)
            {
                case FieldDeclarationSyntax fd: foreach (var v in fd.Declaration.Variables) M(v.Identifier.Text); break;
                case PropertyDeclarationSyntax pd: M(pd.Identifier.Text); break;
                case EventFieldDeclarationSyntax ed: foreach (var v in ed.Declaration.Variables) M(v.Identifier.Text); break;
                case ConstructorDeclarationSyntax cd: M(cd.Modifiers.ToString().Contains("static") ? ".cctor" : ".ctor"); break;
                case MethodDeclarationSyntax md when md.Body is not null || md.ExpressionBody is not null || !memberFile.ContainsKey(full + "." + md.Identifier.Text): M(md.Identifier.Text); break;
            }
    }
}
static Type Outer(Type t) { while (t is not null && IsGenerated(t)) t = t.DeclaringType; return t; }
static bool IsGenerated(MemberInfo m) => m.Name.Contains('<') || m.IsDefined(typeof(CompilerGeneratedAttribute), false);
static string TName(Type t) { var g = t.IsGenericType ? t.GetGenericTypeDefinition() : t; return (g.FullName ?? g.Name)[((g.Namespace?.Length ?? -1) + 1)..]; }

// ---------- PDB: Datei je Methode ----------
Dictionary<int, string> Pdb(Assembly a)
{
    var r = new Dictionary<int, string>(); var path = Path.ChangeExtension(a.Location, ".pdb"); if (!File.Exists(path)) return r;
    using var p = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(path)); var md = p.GetMetadataReader();
    foreach (var h in md.MethodDebugInformation)
    {
        var i = md.GetMethodDebugInformation(h);
        foreach (var sp in i.GetSequencePoints())
            if (!sp.IsHidden) { r[MetadataTokens.GetToken(h.ToDefinitionHandle())] = md.GetString(md.GetDocument(sp.Document).Name); break; }
    }
    return r;
}
var corePdb = Pdb(core); var coreSeq = Seq(core);
Dictionary<int, List<(int Offset, string File)>> Seq(Assembly a)
{   // Feldvorbelegungen eines Konstruktors stehen in mehreren Dateien: Modul je Befehl statt je Methode
    using var p = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(Path.ChangeExtension(a.Location, ".pdb"))); var md = p.GetMetadataReader(); var r = new Dictionary<int, List<(int, string)>>();
    foreach (var h in md.MethodDebugInformation) { var l = md.GetMethodDebugInformation(h).GetSequencePoints().Where(q => !q.IsHidden).Select(q => (q.Offset, Path.GetFileNameWithoutExtension(md.GetString(md.GetDocument(q.Document).Name)))).ToList(); if (l.Count > 0) r[MetadataTokens.GetToken(h.ToDefinitionHandle())] = l; }
    return r;
}
string ModAt(MethodBase m, int off, string fallback) { if (!m.IsConstructor || !coreSeq.TryGetValue(m.MetadataToken, out var l)) return fallback; var f = l.LastOrDefault(x => x.Offset <= off).File ?? l[0].File; return fileMods.GetValueOrDefault(f, fallback); }
static string Backing(string n) { var m = Regex.Match(n, "^<([^>]+)>k__BackingField$"); return m.Success ? m.Groups[1].Value : null; }
static string EnclosingName(string n) { var m = Regex.Match(n, "^<+([^<>|]+)>"); return m.Success ? m.Groups[1].Value : null; }

string FileOf(MemberInfo m)
{
    if (m is ConstructorInfo && !IsGenerated(m.DeclaringType)) // ohne ausgeschriebenen Konstruktor: Hauptdatei des Typs
        return memberFile.GetValueOrDefault(TName(m.DeclaringType) + "." + m.Name) ?? typeFile.GetValueOrDefault(TName(m.DeclaringType));
    if (m is MethodBase mb && corePdb.TryGetValue(mb.MetadataToken, out var doc) && !doc.Contains("/obj/")) return Path.GetFileNameWithoutExtension(doc);
    var t = m.DeclaringType; var o = Outer(t); if (o is null) return null;
    var tn = TName(o); var name = Backing(m.Name) ?? m.Name;
    if (m is MethodBase && Regex.Match(name, "^(get_|set_|init_|add_|remove_)(.+)$") is { Success: true } x) name = x.Groups[2].Value;
    if (memberFile.TryGetValue(tn + "." + name, out var f)) return f;
    foreach (var e in new[] { EnclosingName(m.Name), EnclosingName(t.Name) })
        if (e is not null && memberFile.TryGetValue(tn + "." + e, out f)) return f;
    return typeFile.GetValueOrDefault(tn);
}
var coreTypes = core.GetTypes().Where(t => t.Namespace?.StartsWith("EishockeyManager") == true || t.DeclaringType is not null && Outer(t)?.Namespace?.StartsWith("EishockeyManager") == true || Outer(t) is null && false).ToArray();
var foreignTypes = core.GetTypes().Except(coreTypes).ToArray();

// ---------- Zustandstypen ----------
var save = core.GetType("EishockeyManager.Core.SaveGame");
var stateTypes = ((IEnumerable<Type>)save.GetMethod("StateTypes", All).Invoke(null, null)).ToHashSet();
var gs = core.GetType("EishockeyManager.Core.GameState"); var player = core.GetType("EishockeyManager.Core.Player"); var club = core.GetType("EishockeyManager.Core.Club"); var manager = core.GetType("EishockeyManager.Core.Manager");

// ---------- Mitglieder ----------
var members = new List<Row>(); var byMember = new Dictionary<MemberInfo, Row>();
int soll = 0;
foreach (var t in coreTypes)
    foreach (var m in t.GetFields(All).Cast<MemberInfo>().Concat(t.GetMethods(All)).Concat(t.GetConstructors(All)))
    {
        soll++;
        var gen = IsGenerated(t);
        var file = FileOf(m); var o = Outer(t);
        string kind, vis; string visRead = null; bool isStatic; string typ = "";
        if (m is FieldInfo fi)
        {
            isStatic = fi.IsStatic; vis = fi.IsPublic ? "public" : fi.IsPrivate ? "private" : "internal"; typ = Short(fi.FieldType);
            if (Backing(fi.Name) is { } pn && t.GetProperty(pn, All) is { } prop)
            {   // Sichtbarkeit des Rückfelds: die des Setters, sonst des Getters
                var acc = prop.SetMethod ?? prop.GetMethod; vis = V(acc); visRead = prop.GetMethod is { } gm ? V(gm) : vis;
            }
            kind = gen ? "erzeugt" : t.IsEnum ? "Enumwert" : fi.IsLiteral ? "Konstante" : isStatic ? (fi.IsInitOnly ? "statisch fest" : "statisch veränderlich")
                : stateTypes.Contains(t) ? "Zustandsfeld" : "Feld";
        }
        else
        {
            var mb = (MethodBase)m; isStatic = mb.IsStatic; vis = V(mb);
            kind = gen || (IsGenerated(m) && !IsAccessor(mb)) ? "erzeugt" : mb.IsConstructor ? "Konstruktor" : IsAccessor(mb) ? "Zugriffsmethode" : "Methode";
        }
        var row = new Row(TName(o ?? t), Backing(m.Name) ?? m.Name, kind, vis, isStatic, typ, file, file is null ? "?" : fileMods.GetValueOrDefault(file, "?"), m, stateTypes.Contains(t), visRead ?? vis);
        members.Add(row); byMember[m] = row;
    }
static string V(MethodBase m) => m.IsPublic ? "public" : m.IsPrivate ? "private" : "internal";
static bool IsAccessor(MethodBase m) => m.IsSpecialName && Regex.IsMatch(m.Name, "^(get|set|init|add|remove)_");
static string Short(Type t) => t.IsArray ? Short(t.GetElementType()) + "[" + new string(',', t.GetArrayRank() - 1) + "]" : t.IsGenericType ? t.Name.Split('`')[0] + "<" + string.Join(",", t.GetGenericArguments().Select(Short)) + ">" : t.Name;
{
    using var pe = new System.Reflection.PortableExecutable.PEReader(File.OpenRead(core.Location)); var md = pe.GetMetadataReader();
    var fremd = foreignTypes.Sum(t => t.GetFields(All).Length + t.GetMethods(All).Length + t.GetConstructors(All).Length);
    Console.WriteLine($"Metadaten: Feldzeilen {md.FieldDefinitions.Count} + Methodenzeilen {md.MethodDefinitions.Count} = {md.FieldDefinitions.Count + md.MethodDefinitions.Count}; Inventur {members.Count} + Compilertypen ohne Namensraum {fremd} = {members.Count + fremd}");
}
Console.WriteLine($"Typen {coreTypes.Length} (fremd {foreignTypes.Length}: {string.Join(",", foreignTypes.Select(t => t.Name).Take(5))}), Mitglieder Soll {soll} Ist {members.Count}, ohne Modul {members.Count(m => m.Module == "?")}");
foreach (var r in members.Where(m => m.Module == "?").Take(10)) Console.WriteLine($"  ? {r.Type}.{r.Name}");

// ---------- IL ----------
var ops = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (OpCode)f.GetValue(null)).ToDictionary(o => o.Value);
var mutators = new HashSet<string> { "Add", "AddRange", "Remove", "RemoveAt", "RemoveAll", "RemoveRange", "Clear", "Insert", "InsertRange", "Sort", "Reverse", "set_Item", "TryAdd", "UnionWith", "ExceptWith", "Enqueue", "Dequeue", "Push", "Pop", "EnsureCapacity" };
var accesses = new List<Access>();
MemberInfo Norm(MemberInfo m)
{
    try
    {
        if (m is MethodInfo { IsGenericMethod: true, IsGenericMethodDefinition: false } g) m = g.GetGenericMethodDefinition();
        if (m.DeclaringType is { IsGenericType: true, IsGenericTypeDefinition: false } dt) m = dt.GetGenericTypeDefinition().Module.ResolveMember(m.MetadataToken);
    }
    catch { }
    return m;
}
// Zugriffsmethode einer automatischen Eigenschaft → Rückfeld
var autoField = new Dictionary<MethodBase, FieldInfo>();
foreach (var t in coreTypes)
    foreach (var p in t.GetProperties(All))
        if (t.GetField($"<{p.Name}>k__BackingField", All) is { } bf)
            foreach (var a in p.GetAccessors(true)) if (IsGenerated(a)) autoField[a] = bf;

void Scan(MethodBase method, Action<MemberInfo, string, int> hit)
{
    var body = method.GetMethodBody(); var il = body?.GetILAsByteArray(); if (il is null) return;
    var ta = method.DeclaringType?.IsGenericType == true ? method.DeclaringType.GetGenericArguments() : null; var ma = method.IsGenericMethod ? method.GetGenericArguments() : null;
    var mod = method.Module; var stack = new List<FieldInfo>(); var locals = new Dictionary<int, FieldInfo>(); var at = new Dictionary<int, List<FieldInfo>>();
    FieldInfo Pop() { if (stack.Count == 0) return null; var v = stack[^1]; stack.RemoveAt(stack.Count - 1); return v; }
    foreach (var c in body.ExceptionHandlingClauses) at[c.HandlerOffset] = c.Flags is ExceptionHandlingClauseOptions.Clause ? [null] : [];
    int pos = 0; bool dead = false;
    while (pos < il.Length)
    {
        int start = pos;
        if (at.TryGetValue(start, out var st) && (dead || st.Count > stack.Count)) stack = [.. st];
        dead = false;
        short v = il[pos++]; if (v == 0xFE) v = (short)(0xFE00 | il[pos++]); var op = ops[v];
        int arg = 0; int size = op.OperandType switch { OperandType.InlineNone => 0, OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1, OperandType.InlineVar => 2, OperandType.InlineI8 or OperandType.InlineR => 8, OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, pos), _ => 4 };
        if (size == 1) arg = op.OperandType == OperandType.ShortInlineVar ? il[pos] : (sbyte)il[pos]; else if (size == 2) arg = BitConverter.ToUInt16(il, pos); else if (size >= 4) arg = BitConverter.ToInt32(il, pos);
        int operand = pos; pos += size;
        if (op.OperandType == OperandType.InlineField)
        {
            var f = mod.ResolveField(arg, ta, ma);
            var core1 = f.DeclaringType.Assembly == core;
            if (op == OpCodes.Ldfld || op == OpCodes.Ldflda) { var from = Pop(); var isStruct = f.DeclaringType.IsValueType; if (core1) hit(Norm(f), "L", start); stack.Add(IsContainer(f.FieldType) || op == OpCodes.Ldflda ? (FieldInfo)(core1 ? f : null) : f.FieldType.IsValueType && isStruct ? from : null); }
            else if (op == OpCodes.Ldsfld || op == OpCodes.Ldsflda) { if (core1) hit(Norm(f), "L", start); stack.Add(core1 ? f : null); }
            else if (op == OpCodes.Stfld) { Pop(); var target = Pop(); if (core1) hit(Norm(f), "S", start); if (f.DeclaringType.IsValueType && target is not null) hit(Norm(target), "S", start); }
            else if (op == OpCodes.Stsfld) { Pop(); if (core1) hit(Norm(f), "S", start); }
            else stack.Add(null);
            continue;
        }
        if (op.OperandType == OperandType.InlineMethod)
        {
            var callee = mod.ResolveMethod(arg, ta, ma); var n = callee.GetParameters().Length; bool inst = !callee.IsStatic && op != OpCodes.Newobj;
            if (op == OpCodes.Ldftn || op == OpCodes.Ldvirtftn) { if (op == OpCodes.Ldvirtftn) Pop(); if (callee.DeclaringType.Assembly == core) hit(Norm(callee), "A", start); stack.Add(null); continue; }
            FieldInfo firstArg = null; for (int i = 0; i < n; i++) firstArg = Pop(); FieldInfo self = inst ? Pop() : null; FieldInfo result = null;
            if (callee.DeclaringType.Assembly == core)
            {
                var c = Norm(callee);
                if (c is MethodBase cb && autoField.TryGetValue(cb, out var bf)) { hit(bf, cb.Name.StartsWith("get_") ? "L" : "S", start); if (cb.Name.StartsWith("get_") && IsContainer(bf.FieldType)) result = bf; }
                else hit(c, "A", start);
            }
            else if (self is not null && mutators.Contains(callee.Name)) hit(Norm(self), "S", start);
            else if (callee.DeclaringType.FullName == "System.Array" && callee.Name is "Clear" or "Fill" or "Resize" or "Reverse" or "Sort" && firstArg is not null) hit(Norm(firstArg), "S", start);
            else if (self is not null && callee.DeclaringType.IsArray && callee.Name == "Set") hit(Norm(self), "S", start);
            else if (self is not null && callee.DeclaringType.IsArray && callee.Name == "Address" || self is not null && callee.Name == "get_Item" && callee is MethodInfo { } gi && IsContainer(gi.ReturnType)) result = self;
            else if (callee.DeclaringType.FullName == "System.Runtime.InteropServices.CollectionsMarshal") result = firstArg;
            if (op == OpCodes.Newobj || callee is MethodInfo { } mi && mi.ReturnType != typeof(void)) stack.Add(result);
            continue;
        }
        var nm = op.Name;
        if (nm == "dup") { var x = Pop(); stack.Add(x); stack.Add(x); continue; }
        if (nm.StartsWith("ldloc")) { stack.Add(nm.Contains(".s") || op.Size == 2 ? null : null); var ix = Loc(nm, arg); stack[^1] = locals.GetValueOrDefault(ix); continue; }
        if (nm.StartsWith("stloc")) { locals[Loc(nm, arg)] = Pop(); continue; }
        if (nm is "castclass" or "isinst" or "readonly.") { if (nm != "readonly.") { var x = Pop(); stack.Add(x); } continue; }
        if (nm.StartsWith("stelem")) { Pop(); Pop(); var a = Pop(); if (a is not null) hit(Norm(a), "S", start); continue; }
        if (nm == "ldelema" || nm.StartsWith("ldelem")) { Pop(); var a = Pop(); stack.Add(nm == "ldelema" || nm == "ldelem.ref" ? KeepElem(a, nm) : null); continue; }
        if (nm.StartsWith("stind") || nm is "stobj") { Pop(); var a = Pop(); if (a is not null) hit(Norm(a), "S", start); continue; }
        if (nm == "initobj") { var a = Pop(); if (a is not null) hit(Norm(a), "S", start); continue; }
        int pops = op.StackBehaviourPop switch { StackBehaviour.Pop0 => 0, StackBehaviour.Pop1 or StackBehaviour.Popi or StackBehaviour.Popref => 1, StackBehaviour.Pop1_pop1 or StackBehaviour.Popi_pop1 or StackBehaviour.Popi_popi or StackBehaviour.Popi_popi8 or StackBehaviour.Popi_popr4 or StackBehaviour.Popi_popr8 or StackBehaviour.Popref_pop1 or StackBehaviour.Popref_popi => 2, StackBehaviour.Varpop => op == OpCodes.Ret ? stack.Count : 0, _ => 3 };
        for (int i = 0; i < pops; i++) Pop();
        int push = op.StackBehaviourPush switch { StackBehaviour.Push0 or StackBehaviour.Varpush => 0, StackBehaviour.Push1_push1 => 2, _ => 1 };
        for (int i = 0; i < push; i++) stack.Add(null);
        if (op.OperandType is OperandType.InlineBrTarget or OperandType.ShortInlineBrTarget) Branch(pos + arg);
        if (op.OperandType == OperandType.InlineSwitch) for (int i = 0; i < arg; i++) Branch(pos + BitConverter.ToInt32(il, operand + 4 + 4 * i));
        if (op.FlowControl is FlowControl.Branch or FlowControl.Return or FlowControl.Throw) { stack = []; dead = true; }
        void Branch(int target) { if (target > start && (!at.TryGetValue(target, out var o) || o.All(x => x is null))) at[target] = [.. stack]; }
    }
    static int Loc(string n, int a) => char.IsDigit(n[^1]) ? n[^1] - '0' : a;
    static FieldInfo KeepElem(FieldInfo a, string n) => a is not null && a.FieldType.IsArray && a.FieldType.GetElementType() is { } e && (n == "ldelema" || e.IsArray) ? a : null;
}
static bool IsContainer(Type t) => t.IsArray || t.IsGenericType && t.Namespace?.StartsWith("System.Collections") == true;

IEnumerable<MethodBase> Methods(Type t) => t.GetMethods(All).Cast<MethodBase>().Concat(t.GetConstructors(All));
var coreBroken = 0;
foreach (var t in coreTypes)
    foreach (var m in Methods(t))
    {
        if (autoField.ContainsKey(m)) continue;
        var from = byMember[m];
        try { Scan(m, (target, kind, off) => { if (byMember.TryGetValue(target, out var r)) accesses.Add(new(ModAt(m, off, from.Module), from, r, kind, "Core")); }); }
        catch (Exception e) { coreBroken++; Console.WriteLine($"IL {from.Type}.{from.Name}: {e.GetType().Name} {e.Message}"); }
    }
var ext = new List<(string Asm, string File, Row To, string Kind)>();
foreach (var (dll, dir) in new[] { ("EishockeyManager.UI", testBin), ("EishockeyManager", dirs[2]), ("emtool", dirs[3]), ("EishockeyManager.Core.Tests", dirs[1]), ("EishockeyManager.UI.Tests", testBin) })
{
    var a = Assembly.LoadFrom(Path.Combine(dir, dll + ".dll")); var pdb = Pdb(a); int bad = 0;
    foreach (var t in a.GetTypes()) foreach (var m in Methods(t))
        {
            var file = pdb.GetValueOrDefault(m.MetadataToken) ?? Methods(t).Select(x => pdb.GetValueOrDefault(x.MetadataToken)).FirstOrDefault(x => x is not null) ?? t.FullName;
            try { Scan(m, (target, kind, _) => { if (byMember.TryGetValue(target, out var r)) ext.Add((dll, Path.GetFileName(file), r, kind)); }); } catch (Exception e) { if (bad++ < 3) Console.WriteLine($"IL {dll} {t.Name}.{m.Name}: {e.Message}"); }
        }
    if (bad > 0) Console.WriteLine($"{dll}: {bad} Methoden nicht gelesen");
}

// ---------- Ausgabe ----------
var sb = new StringBuilder();
void P(string s = "") { sb.AppendLine(s); }
P("## Mitglieder je Modul"); P("Modul|Dateien|Zeilen|" + string.Join("|", Kinds()) + "|Summe");
static string[] Kinds() => ["Zustandsfeld", "Feld", "statisch fest", "statisch veränderlich", "Konstante", "Enumwert", "Methode", "Zugriffsmethode", "Konstruktor", "erzeugt"];
foreach (var m in modules) { var x = members.Where(r => r.Module == m).ToList(); P($"{m}|{fileMods.Count(f => f.Value == m)}|{fileMods.Where(f => f.Value == m).Sum(f => lineCount[f.Key])}|" + string.Join("|", Kinds().Select(k => x.Count(r => r.Kind == k))) + $"|{x.Count}"); }
P($"Summe|{files.Count}|{lineCount.Values.Sum()}|" + string.Join("|", Kinds().Select(k => members.Count(r => r.Kind == k))) + $"|{members.Count}");
foreach (var tn in new[] { "GameState", "Club", "Manager", "Player" })
{
    P(); P($"## {tn}: Zustandsfelder / Methoden (privat) je Modul");
    foreach (var m in modules) { var x = members.Where(r => r.Module == m && r.Type == tn).ToList(); P($"{m}|{x.Count(r => r.Kind == "Zustandsfeld")}|{x.Count(r => r.Kind == "Methode")}|{x.Count(r => r.Kind == "Methode" && r.Vis == "private")}"); }
    P($"Summe|{members.Count(r => r.Type == tn && r.Kind == "Zustandsfeld")}|{members.Count(r => r.Type == tn && r.Kind == "Methode")}");
}
void Matrix(string title, Func<Access, bool> f, bool distinct)
{
    P(); P($"## {title}"); P("von\\nach|" + string.Join("|", modules.Select(m => m[..Math.Min(6, m.Length)])));
    foreach (var a in modules) P(a + "|" + string.Join("|", modules.Select(b => { var x = accesses.Where(z => z.From == a && z.To.Module == b && f(z)); return a == b ? "–" : (distinct ? x.Select(z => z.To).Distinct().Count() : x.Count()).ToString(); })));
}
static string AccVis(Row r, string kind) => kind == "S" ? r.Vis : r.VisRead;
bool Real(Access z) => z.To.Kind is not ("erzeugt" or "Konstante" or "Enumwert");
Matrix("Aufrufe (Stellen)", z => z.Kind == "A" && Real(z), false);
Matrix("Lesen von Zustand (Stellen)", z => z.Kind == "L" && z.To.Kind == "Zustandsfeld", false);
Matrix("Schreiben von Zustand (Stellen)", z => z.Kind == "S" && z.To.Kind == "Zustandsfeld", false);
Matrix("Private Mitglieder anderer Module (verschiedene)", z => AccVis(z.To, z.Kind) == "private" && Real(z), true);
P(); P("## Kopplung je Modul: Schreibstellen auf eigenen Zustand von innen/außen; Zustand GameState");
foreach (var m in modules)
{
    var w = accesses.Where(z => z.Kind == "S" && z.To.Kind == "Zustandsfeld" && z.To.Module == m && z.Who.Kind != "Konstruktor").ToList();
    var foreign = accesses.Where(z => z.From == m && z.To.Module != m && z.Kind == "S" && z.To.Kind == "Zustandsfeld").ToList();
    P($"{m}|innen {w.Count(z => z.From == m)}|außen {w.Count(z => z.From != m)} ({w.Where(z => z.From != m).Select(z => z.To).Distinct().Count()} Felder)|außen ohne Import/Export {w.Count(z => z.From != m && z.From != "Originalstand")}|schreibt fremd {foreign.Count}");
}
P(); P("## Zyklen");
foreach (var (n, f) in new (string, Func<Access, bool>)[] { ("alle", z => Real(z)), ("Aufrufe", z => z.Kind == "A" && Real(z)), ("Schreiben", z => z.Kind == "S" && z.To.Kind == "Zustandsfeld"), ("Schreiben ohne Originalstand", z => z.Kind == "S" && z.To.Kind == "Zustandsfeld" && z.From != "Originalstand" && z.To.Module != "Originalstand") })
{
    var e = accesses.Where(z => z.From != z.To.Module && f(z)).GroupBy(z => (z.From, z.To.Module)).ToDictionary(g => g.Key, g => g.Count());
    P($"{n}: Kanten {e.Count} von 132; gegenseitige Paare {e.Keys.Count(k => string.CompareOrdinal(k.From, k.Module) < 0 && e.ContainsKey((k.Module, k.From)))}; Komponenten: {string.Join(" / ", Scc(modules, (a, b) => e.ContainsKey((a, b))).Select(c => string.Join("+", c)))}");
}
P(); P("## Aufrufer außerhalb des Kerns: Stellen (Dateien) je Modul");
var asms = ext.Select(x => x.Asm).Distinct().ToList(); P("Modul|" + string.Join("|", asms));
foreach (var m in modules) P(m + "|" + string.Join("|", asms.Select(a => { var x = ext.Where(z => z.Asm == a && z.To.Module == m && Real2(z.To)).ToList(); return $"{x.Count} ({x.Select(z => z.File).Distinct().Count()})"; })));
P("GameState-Mitglieder|" + string.Join("|", asms.Select(a => { var x = ext.Where(z => z.Asm == a && z.To.Type == "GameState" && Real2(z.To)).ToList(); return $"{x.Count} ({x.Select(z => z.File).Distinct().Count()})"; })));
P("GameState je Modul"); foreach (var m in modules) P(m + "|" + string.Join("|", asms.Select(a => { var x = ext.Where(z => z.Asm == a && z.To.Type == "GameState" && z.To.Module == m && Real2(z.To)).ToList(); return $"{x.Count} ({x.Select(z => z.File).Distinct().Count()})"; })));
P("nicht öffentlich|" + string.Join("|", asms.Select(a => ext.Count(z => z.Asm == a && AccVis(z.To, z.Kind) != "public" && Real2(z.To)).ToString())));
static bool Real2(Row r) => r.Kind is not ("erzeugt" or "Konstante" or "Enumwert");
P(); P("## Private Mitglieder mit fremdem Zugriff je Typ");
{ var x = accesses.Where(z => z.From != z.To.Module && AccVis(z.To, z.Kind) == "private" && Real(z)).ToList(); P($"Stellen {x.Count}, Mitglieder {x.Select(z => z.To).Distinct().Count()}"); foreach (var g in x.GroupBy(z => z.To.Type).OrderByDescending(g => g.Select(z => z.To).Distinct().Count())) P($"{g.Key}|{g.Select(z => z.To).Distinct().Count()}|Stellen {g.Count()}"); }
P(); P("## statisch veränderlich / fest mit Containern"); foreach (var r in members.Where(r => r.Kind == "statisch veränderlich")) P($"{r.Module}|{r.Type}.{r.Name}|{r.Typ}|{r.File}");
File.WriteAllText(Path.Combine(outDir, "bericht.txt"), sb.ToString());

var inv = accesses.Where(z => z.From != z.To.Module).ToLookup(z => z.To); var own = accesses.Where(z => z.From == z.To.Module).ToLookup(z => z.To); var extL = ext.ToLookup(z => z.To);
var csv = new StringBuilder("Modul;Datei;Typ;Mitglied;Art;Sichtbarkeit;Zustandstyp;Feldtyp;innen;fremd_liest;fremd_schreibt;fremd_ruft;fremde_Module;UI;Tools;Tests\n");
foreach (var r in members.OrderBy(r => Array.IndexOf(modules, r.Module)).ThenBy(r => r.File, StringComparer.Ordinal).ThenBy(r => r.Type, StringComparer.Ordinal).ThenBy(r => r.Name, StringComparer.Ordinal).ThenBy(r => r.M.MetadataToken))
    csv.Append($"{r.Module};{r.File};{r.Type};{r.Name};{r.Kind};{(r.VisRead == r.Vis ? r.Vis : r.VisRead + "/" + r.Vis)}{(r.Static ? " static" : "")};{(r.State ? "ja" : "nein")};{r.Typ};{own[r].Count()};{inv[r].Count(z => z.Kind == "L")};{inv[r].Count(z => z.Kind == "S")};{inv[r].Count(z => z.Kind == "A")};{string.Join("+", inv[r].Select(z => z.From).Distinct().OrderBy(m => Array.IndexOf(modules, m)))};{extL[r].Count(z => z.Asm is "EishockeyManager.UI" or "EishockeyManager")};{extL[r].Count(z => z.Asm == "emtool")};{extL[r].Count(z => z.Asm.EndsWith("Tests"))}\n");
File.WriteAllText(Path.Combine(outDir, "mitglieder.csv"), csv.ToString());
File.WriteAllLines(Path.Combine(outDir, "zugriffe.csv"), accesses.Select(z => $"{z.From};{z.Who.File};{z.Who.Type}.{z.Who.Name};{z.Kind};{z.To.Module};{z.To.Type}.{z.To.Name};{z.To.Kind};{AccVis(z.To, z.Kind)}"));
File.WriteAllLines(Path.Combine(outDir, "extern.csv"), ext.Select(z => $"{z.Asm};{z.File};{z.Kind};{z.To.Module};{z.To.Type}.{z.To.Name};{z.To.Kind};{AccVis(z.To, z.Kind)}"));
Console.WriteLine($"Zugriffe {accesses.Count}, extern {ext.Count}, nicht gelesen {coreBroken}");

static List<List<string>> Scc(string[] v, Func<string, string, bool> e)
{
    var reach = v.ToDictionary(a => a, a => { var s = new HashSet<string> { a }; var q = new Queue<string>([a]); while (q.Count > 0) { var x = q.Dequeue(); foreach (var b in v) if (e(x, b) && s.Add(b)) q.Enqueue(b); } return s; });
    var done = new HashSet<string>(); var r = new List<List<string>>();
    foreach (var a in v) if (done.Add(a)) { var c = v.Where(b => b == a || reach[a].Contains(b) && reach[b].Contains(a)).ToList(); foreach (var x in c) done.Add(x); r.Add(c); }
    return r;
}
record Row(string Type, string Name, string Kind, string Vis, bool Static, string Typ, string File, string Module, MemberInfo M, bool State, string VisRead);
record Access(string From, Row Who, Row To, string Kind, string Asm);
