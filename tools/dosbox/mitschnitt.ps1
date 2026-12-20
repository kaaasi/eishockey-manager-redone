<#
.SYNOPSIS
  Mitschnitt der Zufallszüge des Originals im DOSBox-Debugger: je Aufruf von srand, rand, random und lrandom eine Zeile.

.DESCRIPTION
  Läuft als eigener Prozess neben ablauf.ps1 -Mitschnitt (startet ihn selbst; Anleitung README.md, „Mitschnitt im Debugger“).
  DOSBox Staging mit Debugger (dosbox_with_debugger.exe) startet EM.EXE wie sonst; Start-EmGame -Debugger bricht mit
  Alt+Pause nach dem Titelbild in den Debugger ein (Treiber meldet „bereit“; ein Start über „debug em.exe“ lüde EM.EXE höher, die
  gesicherten Stände trügen dann andere Speicherreste).
  Der Treiber
    1. findet im Adressraum von DOSBox die Register des emulierten Prozessors (cpu_regs, Segs; feste Lage im Modul dieses
       Builds) und das Programmbild von EM.EXE im Speicher des DOS-Rechners (Kennung der Borland-Laufzeit in DGROUP, geprüft
       am Code von srand/rand),
    2. meldet „bereit“ in der Statusdatei, wartet auf den Halt nach dem Einbruch (Register unverändert) und gibt dann die
       Befehle für Haltepunkte auf den Einsprung von srand (ab dem ersten gesehenen, srand Nr. 2, auch random und lrandom) und F5 in das
       Debugger-Fenster (Tasten per PostMessage, kein Fokus nötig),
    3. erkennt jeden Halt an CS:IP = Haltepunkt, liest Register, Stapel, Zufallszustände und die Bytes um die
       Rücksprungadresse (nur lesen) und setzt mit F5 fort; „weiter“ gilt, sobald IP den Haltepunkt verlassen oder der
       Zustand des Generators sich geändert hat.
  Der Debugger hält die Emulation an: emulierte Zeit (BIOS-Uhr, time(0)) steht während eines Halts still.
  Ausgabe (Tabulator, eine Zeile je Halt): Nr, ms seit Start, Funktion, Rücksprung CS:IP, Stapelwörter ab SS:SP+4
  (Argumente), rand-Zustand DGROUP 0x5984, lrandom-Zustand DGROUP 0xE017 (beide vor dem Zug), 48 Bytes vor und 16 Bytes ab
  dem Rücksprung, BIOS-Uhr (0x46C, Ticks seit Mitternacht), Aufrufer CS:IP über die BP-Kette (bis 8, innen zuerst; deren
  Codebytes als Zeilen „#c CS:IP vor ab“), BP-Werte der Kette (Kennung je Aufruf: der erste gehört zur Funktion
  des Rücksprungs, jeder weitere zur Funktion des vorigen Kettenglieds). Auswertung: mitschnitt-auswerten.py.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [int]$DosPid,
    [Parameter(Mandatory)] [string]$Out,
    [string]$EmExe = 'C:\Github-Repos\eishockey-manager-referenz\original\gamedata\em.exe',
    # Lage von cpu_regs im Modul dosbox_with_debugger.exe (DOSBox Staging 0.83.1, 8888e); Segs folgen bei +0x118/+0x128.
    [int64]$RegsOffset = 0x9B3C70,
    [int]$TimeoutSec = 7200,
    # Haltepunkte auf random und lrandom erst ab dem n-ten gesehenen srand. Start-EmGame bricht erst nach dem Titelbild ein,
    # gesehen wird also srand Nr. 2 (srand(time(0)) beim Klick, Datei 0x439F5) als erster.
    [int]$AbSrand = 1,
    # zusätzlich rand selbst (einziger Aufrufer random; sonst über den Zustand geprüft)
    [switch]$MitRand,
    # Speicher-Haltepunkte (Schreiber): Datei mit einer Zeile je Byte „Name<TAB>Block<TAB>Satzlänge<TAB>Satz<TAB>Versatz“;
    # Block = DGROUP-Adresse (0x5DC3) oder Fernzeiger in DGROUP (far:0x9657). Gelesen ab den Haltepunkten random/lrandom.
    # Vorgabe: ohne Halt – der Treiber liest die Bytes bei laufender Emulation und notiert bei einer Änderung CS:IP und
    # Aufrufkette im Augenblick des Erkennens (Schreiber oder kurz danach).
    [string]$Watch = '',
    # Speicher-Haltepunkte (BPM) statt Lesen: hält genau nach dem schreibenden Befehl, bremst den Debugger aber stark
    # (DOSBox Staging 0.83.1: ein Feld rund zwölffach am Titelbild, sechs Felder fast Stillstand)
    [switch]$WatchMitHalt
)
$ErrorActionPreference = 'Stop'

Add-Type @"
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

public static class EmTrace {
  [StructLayout(LayoutKind.Sequential)] struct MBI { public IntPtr Base, AllocBase; public uint AllocProtect; public IntPtr Size; public uint State, Protect, Type; }
  [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
  [DllImport("kernel32.dll")] static extern IntPtr VirtualQueryEx(IntPtr h, IntPtr addr, out MBI mbi, IntPtr len);
  [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr h, IntPtr addr, byte[] buf, IntPtr n, out IntPtr read);
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr l);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  // Ziel der Debugger-Befehle: das Konsolenfenster des Prozesses (Klasse ConsoleWindowClass, Titel erst der Pfad von DOSBox,
  // im Debugger „PDCurses“). MainWindowHandle ist je nach Startreihenfolge das Spielfenster (SDL_app); nur ohne Treffer
  // dient es als Rückfall.
  static IntPtr DebuggerWindow(Process p) {
    IntPtr found = IntPtr.Zero;
    EnumWindows((h, l) => {
      uint q; GetWindowThreadProcessId(h, out q);
      if (q != (uint)p.Id || !IsWindowVisible(h)) return true;
      var sb = new StringBuilder(256); GetWindowText(h, sb, 256);
      var cl = new StringBuilder(256); GetClassName(h, cl, 256);
      if (sb.ToString() != "PDCurses" && cl.ToString() != "ConsoleWindowClass") return true;
      found = h; return false;
    }, IntPtr.Zero);
    return found != IntPtr.Zero ? found : p.MainWindowHandle;
  }

  static IntPtr proc; static long regs; static long ram; static IntPtr win;
  public static StreamWriter Log;

  static byte[] Read(long addr, int n) {
    var b = new byte[n]; IntPtr got;
    if (!ReadProcessMemory(proc, new IntPtr(addr), b, new IntPtr(n), out got) || got.ToInt64() != n) throw new IOException("ReadProcessMemory");
    return b;
  }
  // Register: EAX..EDI +0x00..+0x1C, EIP +0x20, Segmentwerte (ES, CS, SS, DS, FS, GS) +0x118, Segmentbasen +0x128.
  public struct Cpu { public uint Ip, Sp, Bp; public ushort Cs, Ss; public uint CsPhys; }
  static Cpu Regs() {
    var b = Read(regs, 0x140);
    Cpu c; c.Ip = BitConverter.ToUInt32(b, 0x20); c.Sp = BitConverter.ToUInt32(b, 0x10); c.Bp = BitConverter.ToUInt32(b, 0x14);
    c.Cs = BitConverter.ToUInt16(b, 0x11A); c.Ss = BitConverter.ToUInt16(b, 0x11C); c.CsPhys = BitConverter.ToUInt32(b, 0x12C);
    return c;
  }
  static uint U32(long lin) { return BitConverter.ToUInt32(Read(ram + lin, 4), 0); }

  static void Char(int c) { PostMessage(win, 0x102, (IntPtr)c, (IntPtr)1); Thread.Sleep(5); }
  static void Vk(int v, int scan) {
    PostMessage(win, 0x100, (IntPtr)v, (IntPtr)(1 | (scan << 16)));
    PostMessage(win, 0x101, (IntPtr)v, (IntPtr)(unchecked((int)0xC0000001) | (scan << 16)));
  }
  static void Command(string s) { foreach (char ch in s) Char(ch); Vk(13, 0x1C); Thread.Sleep(50); }
  static void Run() { Vk(0x74, 0x3F); }   // F5

  static Dictionary<string, string> ctxSeen = new Dictionary<string, string>();
  // Aufrufer über die BP-Kette (Borland: [BP] alter BP, [BP+2] IP, [BP+4] CS des Rücksprungs, ferne Aufrufe); die Codebytes
  // je Rücksprung einmal als „#c“-Zeile (wieder, wenn sich der Code an der Stelle geändert hat: Overlays).
  static string[] Chain(Cpu c) {
    var frames = new StringBuilder();
    uint bp = c.Bp & 0xFFFF;
    var bps = new StringBuilder(bp.ToString("X4"));
    for (int k = 0; k < 8 && bp != 0; k++) {
      var fr = Read(ram + c.Ss * 16L + bp, 6);
      uint nbp = BitConverter.ToUInt16(fr, 0); ushort fip = BitConverter.ToUInt16(fr, 2), fcs = BitConverter.ToUInt16(fr, 4);
      if (fcs == 0 || fip < 48) break;
      var fctx = Read(ram + fcs * 16L + fip - 48, 64);
      string key = String.Format("{0:X4}:{1:X4}", fcs, fip), hex = BitConverter.ToString(fctx).Replace("-", "");
      string seen;
      if (!ctxSeen.TryGetValue(key, out seen) || seen != hex) {
        ctxSeen[key] = hex; Log.WriteLine("#c\t" + key + "\t" + hex.Substring(0, 96) + "\t" + hex.Substring(96));
      }
      if (k > 0) frames.Append(' ');
      frames.Append(key);
      if (nbp <= bp) break;
      bp = nbp; bps.Append(' ').Append(bp.ToString("X4"));
    }
    return new[] { frames.ToString(), bps.ToString() };
  }

  static void Say(string s) { Log.WriteLine("# " + DateTime.Now.ToString("HH:mm:ss.fff") + " " + s); Log.Flush(); }

  static void Status(string path, int nr) { try { File.WriteAllText(path, nr == -1 ? "bereit" : nr == -2 ? "laeuft" : nr.ToString()); } catch (IOException) { } }

  public static int Trace(int pid, long regsOffset, byte[] exe, string outPath, int timeoutSec, int abSrand, bool mitRand, string[] watch, bool watchHalt) {
    string status = outPath + ".status";
    var p = Process.GetProcessById(pid);
    proc = OpenProcess(0x0410, false, pid);
    Log = new StreamWriter(outPath, false, new UTF8Encoding(false)); Log.AutoFlush = true;
    var sw = Stopwatch.StartNew();
    // Programmbild von EM.EXE im Speicher des DOS-Rechners suchen: Kennung der Borland-Laufzeit bei DGROUP + 4 (Datei 0x16DD0),
    // geprüft am Code von srand/rand (Datei 0x24CE, ohne Verschiebungen); Ladesegment über PSP und Speicherkontrollblock
    // (unten), daraus der Anfang des DOS-Speichers im Adressraum von DOSBox. Wiederholt, bis EM.EXE geladen ist (je nach Start vor oder nach dem Einbruch in den
    // Debugger).
    int hdr = BitConverter.ToUInt16(exe, 8) * 16;
    var sig = Encoding.ASCII.GetBytes("Borland C++ - Copyright 1991 Borland Intl.");
    uint load = 0;
    while (ram == 0) {
      if (p.HasExited) { Say("DOSBox beendet, bevor EM.EXE geladen war"); return 2; }
      if (sw.Elapsed.TotalSeconds > 90) { Say("Programmbild von EM.EXE nicht gefunden"); return 2; }
      p.Refresh(); win = DebuggerWindow(p);
      if (regs == 0 && win != IntPtr.Zero) regs = p.MainModule.BaseAddress.ToInt64() + regsOffset;
      long addr = 0; MBI m;
      while (ram == 0 && VirtualQueryEx(proc, new IntPtr(addr), out m, new IntPtr(Marshal.SizeOf(typeof(MBI)))) != IntPtr.Zero) {
        long size = m.Size.ToInt64();
        if (m.State == 0x1000 && (m.Protect & 0x04) != 0 && size < (1L << 30)) {
          var buf = new byte[size]; IntPtr got;
          if (ReadProcessMemory(proc, m.Base, buf, new IntPtr(size), out got)) {
            int n = (int)got.ToInt64();
            for (int i = 0; i + sig.Length <= n && ram == 0; i++) {
              if (buf[i] != sig[0]) continue;
              int k = 1; while (k < sig.Length && buf[i + k] == sig[k]) k++;
              if (k < sig.Length) continue;
              long dg = m.Base.ToInt64() + i - 4;
              try {
                var img = Read(dg - 0x14FD * 16L + 0x24CE - hdr, 48); bool same = true;
                for (int j = 0; j < 48; j++) if (img[j] != exe[0x24CE + j]) { same = false; break; }
                if (!same) continue;
                // Ladesegment L: PSP bei L − 0x10 beginnt mit int 20h (CD 20), der Speicherkontrollblock davor ('M'/'Z')
                // gehört dem PSP. Anfang des DOS-Speichers = DGROUP − (L + 0x14FD) · 16; Probe: 640 KB bei 0x413.
                long lo = dg - 0x14FD * 16L - 0xA000 * 16L;
                for (uint L = 0x40; L < 0x9000 && ram == 0; L++) {
                  long cand = dg - (L + 0x14FD) * 16L;
                  if (cand < m.Base.ToInt64() || cand < lo) break;
                  var psp = Read(cand + (L - 0x10) * 16L, 2);
                  if (psp[0] != 0xCD || psp[1] != 0x20) continue;
                  var mcb = Read(cand + (L - 0x11) * 16L, 3);
                  if ((mcb[0] != 0x4D && mcb[0] != 0x5A) || BitConverter.ToUInt16(mcb, 1) != L - 0x10) continue;
                  if (BitConverter.ToUInt16(Read(cand + 0x413, 2), 0) != 640) continue;
                  ram = cand; load = L;
                }
              } catch (IOException) { }
            }
          }
        }
        addr = m.Base.ToInt64() + size;
      }
      if (ram == 0 || regs == 0) { ram = 0; Thread.Sleep(200); }
    }
    uint dgroup = load + 0x14FD;
    if (ram == 0) { Say("Speicher des DOS-Rechners nicht gefunden"); return 2; }
    // Haltepunkte: Datei-Adressen der Bibliotheksfunktionen (docs/analyse/zufall-zugkarte.md), geprüft an den Bytes.
    var names = new[] { "srand", "rand", "random", "lrandom" };
    var files = new[] { 0x24CE, 0x24DF, 0xC037, 0xBFD5 };
    var bpOff = new uint[4];
    for (int f = 0; f < 4; f++) {
      bpOff[f] = (uint)(files[f] - hdr);
      var mem = Read(ram + load * 16L + bpOff[f], 16);
      for (int j = 0; j < 16; j++) if (mem[j] != exe[files[f] + j]) { Say("Code von " + names[f] + " weicht vom Programmbild ab"); return 2; }
    }
    Say(String.Format("Ladesegment {0:X4}, DGROUP {1:X4}, Speicher ab Host 0x{2:X}, Register ab Host 0x{3:X}", load, dgroup, ram, regs));
    // Nur gesetzte Haltepunkte zählen: ohne Haltepunkt steht IP beim Lesen gelegentlich zufällig auf einer der Adressen.
    // „bereit“: Start-EmGame bricht jetzt mit Alt+Pause in den Debugger ein. Befehle nimmt der Debugger erst im Halt an
    // (vorher gesendete gehen verloren): Halt = Register 500 ms unverändert.
    Status(status, -1);
    var halt = Stopwatch.StartNew(); var still = Stopwatch.StartNew(); byte[] last = Read(regs, 0x140);
    while (still.ElapsedMilliseconds < 500) {
      if (p.HasExited || halt.Elapsed.TotalSeconds > 60) { Say("kein Halt nach dem Einbruch"); return 2; }
      Thread.Sleep(20); var now = Read(regs, 0x140); bool same = true;
      for (int j = 0; j < now.Length; j++) if (now[j] != last[j]) { same = false; break; }
      if (!same) { last = now; still.Restart(); }
    }
    Say(String.Format("Halt im Debugger nach {0} ms, BIOS-Uhr {1}", halt.ElapsedMilliseconds, U32(0x46C)));
    var set = new bool[4];
    win = DebuggerWindow(p);
    Say(String.Format("Debugger-Fenster 0x{0:X}", win.ToInt64()));
    Command(String.Format("BP {0:X4}:{1:X4}", load, bpOff[0])); set[0] = true;
    int srands = 0; bool armed = false;
    // Speicher-Haltepunkte: Adresse je Zeile; ein Fernzeiger wird beim Setzen gelesen (Speicher liegt dann schon).
    int nw = watch.Length;
    var wName = new string[nw]; var wLin = new long[nw]; var wVal = new byte[nw];
    Action arm = () => {
      for (int f = 1; f < 4; f++) if (f != 1 || mitRand) { Command(String.Format("BP {0:X4}:{1:X4}", load, bpOff[f])); set[f] = true; }
      for (int w = 0; w < nw; w++) {
        var t = watch[w].Split('\t');
        long stride = Convert.ToInt64(t[2], 16), rec = Convert.ToInt64(t[3]), off = Convert.ToInt64(t[4], 16);
        long seg, o;
        if (t[1].StartsWith("far:")) {
          var fp = Read(ram + dgroup * 16L + Convert.ToInt64(t[1].Substring(4), 16), 4);
          seg = BitConverter.ToUInt16(fp, 2); o = BitConverter.ToUInt16(fp, 0);
        } else { seg = dgroup; o = Convert.ToInt64(t[1], 16); }
        long lin = seg * 16 + o + rec * stride + off;
        wName[w] = t[0]; wLin[w] = lin; wVal[w] = Read(ram + lin, 1)[0];
        Say(String.Format("Feld {0}: {1:X4}:{2:X4} (linear {3:X5}), Wert {4:X2}", wName[w], lin >> 4, lin & 0xF, lin, wVal[w]));
      }
      armed = true; Say("Haltepunkte random, lrandom" + (mitRand ? ", rand" : "") + " gesetzt");
    };
    if (abSrand <= 0) arm();
    // Speicher-Haltepunkte bremsen die Emulation; vor dem Laden ändert das die Zahl der Züge in der zeitabhängigen
    // Startanimation. Gesetzt werden sie daher erst im ersten Halt in random/lrandom, nachdem der Ablauf die Marke
    // <Ausgabe>.watch angelegt hat (Hauptmenü nach dem Laden); bis dahin wird ohne Halt gelesen.
    string watchMark = outPath + ".watch"; bool bpmSet = false;
    try { File.Delete(watchMark); } catch (IOException) { }   // Marke eines früheren Versuchs
    Action setBpm = () => {
      for (int w = 0; w < nw; w++) {
        Command(String.Format("BPM {0:X4}:{1:X4}", wLin[w] >> 4, wLin[w] & 0xF));
        Say(String.Format("Speicher-Haltepunkt {0}: {1:X4}:{2:X4}, Wert {3:X2}", wName[w], wLin[w] >> 4, wLin[w] & 0xF, wVal[w]));
      }
      bpmSet = true;
    };
    Log.WriteLine("nr\tms\tfunktion\truecksprung\targumente\trand_vorher\tlrandom_vorher\tcode_vor\tcode_ab\tbios_ticks\trahmen\tbp_kette");
    Run();
    Status(status, -2);   // „laeuft“: Start-EmGame setzt den Ablauf fort
    long linRand = dgroup * 16L + 0x5984, linL = dgroup * 16L + 0xE017;
    int nr = 0, resent = 0, stray = 0;
    Cpu idle = Regs(); var idleSw = Stopwatch.StartNew();
    while (!p.HasExited && sw.Elapsed.TotalSeconds < timeoutSec) {
      Cpu c;
      try { c = Regs(); } catch (IOException) { break; }
      int hit = -1;
      long phys = c.CsPhys + (c.Ip & 0xFFFF);
      for (int f = 0; f < 4; f++) if (set[f] && phys == load * 16L + bpOff[f]) hit = f;
      if (hit < 0 && armed && nw > 0) {
        // Speicher-Haltepunkt: ein beobachtetes Byte hat sich geändert; der Debugger hält nach dem schreibenden Befehl.
        var changed = new List<int>();
        for (int w = 0; w < nw; w++) if (Read(ram + wLin[w], 1)[0] != wVal[w]) changed.Add(w);
        if (changed.Count > 0) {
          // Ohne Speicher-Haltepunkt: CS:IP und Aufrufkette im Augenblick des Erkennens (der Schreiber oder kurz danach).
          Cpu c2 = c; bool halted = false;
          if (watchHalt && bpmSet) { Thread.Sleep(40); c2 = Regs(); halted = c2.CsPhys == c.CsPhys && c2.Ip == c.Ip; }
          var what = new StringBuilder();
          for (int w = 0; w < nw; w++) {
            byte v = Read(ram + wLin[w], 1)[0];
            if (v == wVal[w]) continue;
            if (what.Length > 0) what.Append(' ');
            what.AppendFormat("{0}={1:X2}>{2:X2}", wName[w], wVal[w], v); wVal[w] = v;
          }
          nr++; Status(status, nr);
          long cip = c2.CsPhys + (c2.Ip & 0xFFFF);
          var wctx = Read(ram + cip - 48, 64);
          var wch = Chain(c2);
          Log.WriteLine(String.Format("{0}\t{1}\t{2}\t{3:X4}:{4:X4}\t{5}\t{6:X8}\t{7}\t{8}\t{9}\t{10}\t{11}\t{12}", nr, sw.ElapsedMilliseconds,
            halted ? "schreibt" : "schreibt_ohne_halt", (cip >> 4) & 0xFFFF, cip & 0xF, what, U32(linRand), U32(linL),
            BitConverter.ToString(wctx, 0, 48).Replace("-", ""), BitConverter.ToString(wctx, 48, 16).Replace("-", ""), U32(0x46C), wch[0], wch[1]));
          if (halted) {
            Run();
            var ww = Stopwatch.StartNew();
            while (!p.HasExited) {
              Cpu d; try { d = Regs(); } catch (IOException) { break; }
              if (d.CsPhys != c2.CsPhys || d.Ip != c2.Ip) break;
              if (ww.ElapsedMilliseconds > 2000) { Run(); resent++; ww.Restart(); }
              Thread.SpinWait(100);
            }
          }
          continue;
        }
      }
      if (hit < 0 && bpmSet) {
        // Halt ohne erkennbare Änderung eines Feldes (Speicher-Haltepunkt des Debuggers ohne Wertwechsel): notieren, weiter.
        if (c.CsPhys != idle.CsPhys || c.Ip != idle.Ip || c.Sp != idle.Sp) { idle = c; idleSw.Restart(); }
        else if (idleSw.ElapsedMilliseconds > 500) {
          long sip = c.CsPhys + (c.Ip & 0xFFFF);
          var sb = new StringBuilder();
          for (int w = 0; w < nw; w++) sb.AppendFormat("{0}{1}={2:X2}", w > 0 ? " " : "", wName[w], Read(ram + wLin[w], 1)[0]);
          Say(String.Format("Halt ohne Änderung bei {0:X4}:{1:X4} ({2}), Kette {3}", (sip >> 4) & 0xFFFF, sip & 0xF, sb, Chain(c)[0]));
          stray++; Run(); idleSw.Restart();
          if (stray > 200) { Say("zu viele Halte ohne Änderung, Speicher-Haltepunkt unbrauchbar"); break; }
        }
      }
      if (hit < 0) { Thread.SpinWait(200); continue; }
      uint rs = U32(linRand), ls = U32(linL);
      long ss = ram + c.Ss * 16L + (c.Sp & 0xFFFF);
      var st = Read(ss, 22);
      // Selten stammen SS:SP nicht aus dem Augenblick des Halts (push bp und weitere push schon ausgeführt): Rücksprung und
      // Argumente stehen dann 1–3 Wörter weiter. Echt ist der Rücksprung, vor dem ein call far (9A) mit Ziel-Offset = IP des
      // Haltepunkts steht; sonst bleibt Wort 0 (der Auswerter bestimmt die Stelle dann aus dem Nachfolger).
      int sh = -1;
      for (int s = 0; s <= 3 && sh < 0 && hit >= 2; s++) {
        ushort ip0 = BitConverter.ToUInt16(st, 2 * s), cs0 = BitConverter.ToUInt16(st, 2 * s + 2);
        var call = Read(ram + cs0 * 16L + ip0 - 5, 5);
        if (call[0] == 0x9A && BitConverter.ToUInt16(call, 1) == (c.Ip & 0xFFFF)) sh = s;
      }
      if (sh != 0 && hit >= 2) Say(String.Format("Halt {0}: {1}", nr + 1, sh < 0 ? "Rücksprung nicht auf dem Stapel" : "Stapel um " + sh + " Wort/Wörter verschoben, korrigiert"));
      if (sh < 0) sh = 0;
      ushort rip = BitConverter.ToUInt16(st, 2 * sh), rcs = BitConverter.ToUInt16(st, 2 * sh + 2);
      var ctx = Read(ram + rcs * 16L + rip - 48, 64);
      var args = new StringBuilder();
      for (int j = 4; j < 16; j += 2) { if (j > 4) args.Append(' '); args.Append(BitConverter.ToUInt16(st, 2 * sh + j).ToString("X4")); }
      nr++;
      if (hit == 0) { srands++; if (!armed && srands >= abSrand) arm(); }
      Status(status, nr);
      if (watchHalt && armed && !bpmSet && nw > 0 && hit >= 2 && File.Exists(watchMark)) setBpm();
      var ch = Chain(c);
      Log.WriteLine(String.Format("{0}\t{1}\t{2}\t{3:X4}:{4:X4}\t{5}\t{6:X8}\t{7}\t{8}\t{9}\t{10}\t{11}\t{12}", nr, sw.ElapsedMilliseconds, names[hit], rcs, rip,
        args, rs, ls, BitConverter.ToString(ctx, 0, 48).Replace("-", ""), BitConverter.ToString(ctx, 48, 16).Replace("-", ""), U32(0x46C), ch[0], ch[1]));
      Run();
      // Weiter, sobald IP den Haltepunkt verlassen hat oder sich der Zustand des Generators geändert hat.
      var wait = Stopwatch.StartNew();
      while (!p.HasExited) {
        Cpu d;
        try { d = Regs(); } catch (IOException) { break; }
        if (d.CsPhys != c.CsPhys || d.Ip != c.Ip) break;
        if (hit == 3 ? U32(linL) != ls : U32(linRand) != rs) break;
        if (wait.ElapsedMilliseconds > 2000) { Run(); resent++; wait.Restart(); }
        Thread.SpinWait(100);
      }
      // Mit Speicher-Haltepunkt hält der Debugger nach dem Fortsetzen einen Befehl weiter (push bp) noch einmal an.
      if (bpmSet) {
        long next = c.CsPhys + (c.Ip & 0xFFFF) + 1;
        var step = Stopwatch.StartNew(); var same = Stopwatch.StartNew(); long lastIp = -1;
        while (!p.HasExited && step.ElapsedMilliseconds < 300) {
          Cpu d; try { d = Regs(); } catch (IOException) { break; }
          long ip = d.CsPhys + (d.Ip & 0xFFFF);
          if (ip != next) break;
          if (ip != lastIp) { lastIp = ip; same.Restart(); }
          else if (same.ElapsedMilliseconds > 15) { Run(); break; }
          Thread.SpinWait(100);
        }
      }
    }
    Say(String.Format("Ende: {0} Halte, F5 wiederholt {1}, {2:F1} s", nr, resent, sw.Elapsed.TotalSeconds));
    Log.Close();
    return 0;
  }
}
"@

$exe = [IO.File]::ReadAllBytes($EmExe)
$watchLines = @()
if ($Watch) { $watchLines = @(Get-Content -Encoding UTF8 $Watch | Where-Object { $_ -and -not $_.StartsWith('#') }) }
exit [EmTrace]::Trace($DosPid, $RegsOffset, $exe, $Out, $TimeoutSec, $AbSrand, [bool]$MitRand, [string[]]$watchLines, [bool]$WatchMitHalt)
