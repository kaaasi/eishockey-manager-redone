<#
.SYNOPSIS
  Beobachtet die Strafbank der Managervereine im laufenden Original (EM.EXE in DOSBox Staging), nur lesend und ohne Debugger.

.DESCRIPTION
  Läuft als eigener Prozess neben ablauf.ps1 -Strafbank (startet ihn selbst; README.md, „Strafbank beobachten“). Liest ohne Pause
  die Strafbanksätze DGROUP 0xD095 + 6 · Manager + 3 · Platz (Art, eingesetzt, Kaderplatz + 1) und schreibt bei jeder Änderung
  eine Zeile, dazu +0x09, +0x0A, +0x0D der Kaderplätze (0x5DC3 + 0x618 · Manager + 0x34 · Platz), die sich geändert haben. Die
  Emulation hält nie an. Der Leser tastet ab: Sehr kurze Zwischenzustände können fehlen; den schreibenden Befehl liefert nur
  ablauf.ps1 -Mitschnitt mit Speicher-Haltepunkt.
  Ausgabe (Tabulator): ms, Tageszähler 0x3B7, Manager am Zug 0xA70E, je Manager „Platz 0/Platz 1/Verein +0x32 +0x33“ (hex),
  Änderungen „m<Manager>p<Kaderplatz> pool=<+0x0F> 09=a>b 0A=a>b 0D=a>b“ (Kaderplatz ab 0). Auswertung: strafbank-auswerten.py.
#>
[CmdletBinding()]
param([Parameter(Mandatory)] [int]$DosPid, [Parameter(Mandatory)] [string]$Out,
    [string]$EmExe = 'C:\Github-Repos\eishockey-manager-referenz\original\gamedata\em.exe', [int]$TimeoutSec = 7200)
$ErrorActionPreference = 'Stop'
Add-Type @"
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
public static class EmBox {
  [StructLayout(LayoutKind.Sequential)] struct MBI { public IntPtr Base, AllocBase; public uint AllocProtect; public IntPtr Size; public uint State, Protect, Type; }
  [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
  [DllImport("kernel32.dll")] static extern IntPtr VirtualQueryEx(IntPtr h, IntPtr addr, out MBI mbi, IntPtr len);
  [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr h, IntPtr addr, byte[] buf, IntPtr n, out IntPtr read);
  static IntPtr proc; static long dg, ram;
  static bool Read(long addr, byte[] b) { IntPtr got; return ReadProcessMemory(proc, new IntPtr(addr), b, new IntPtr(b.Length), out got) && got.ToInt64() == b.Length; }
  // DGROUP von EM.EXE: Kennung der Borland-Laufzeit bei DGROUP + 4, geprüft am Code von srand (Datei 0x24CE); Ladesegment über
  // PSP und Speicherkontrollblock (wie mitschnitt.ps1).
  static void Find(byte[] exe) {
    int hdr = BitConverter.ToUInt16(exe, 8) * 16;
    var sig = Encoding.ASCII.GetBytes("Borland C++ - Copyright 1991 Borland Intl.");
    long addr = 0; MBI m;
    while (dg == 0 && VirtualQueryEx(proc, new IntPtr(addr), out m, new IntPtr(Marshal.SizeOf(typeof(MBI)))) != IntPtr.Zero) {
      long size = m.Size.ToInt64();
      if (m.State == 0x1000 && (m.Protect & 0x04) != 0 && size < (1L << 30)) {
        var buf = new byte[size];
        if (Read(m.Base.ToInt64(), buf)) for (int i = 0; i + sig.Length <= size && dg == 0; i++) {
          if (buf[i] != sig[0]) continue;
          int k = 1; while (k < sig.Length && buf[i + k] == sig[k]) k++;
          if (k < sig.Length) continue;
          long d = m.Base.ToInt64() + i - 4; var img = new byte[48];
          if (!Read(d - 0x14FD * 16L + 0x24CE - hdr, img)) continue;
          bool same = true; for (int j = 0; j < 48; j++) if (img[j] != exe[0x24CE + j]) { same = false; break; }
          if (!same) continue;
          for (uint L = 0x40; L < 0x9000; L++) {
            long cand = d - (L + 0x14FD) * 16L; var psp = new byte[2]; var mcb = new byte[3];
            if (cand < m.Base.ToInt64()) break;
            if (!Read(cand + (L - 0x10) * 16L, psp) || psp[0] != 0xCD || psp[1] != 0x20) continue;
            if (!Read(cand + (L - 0x11) * 16L, mcb) || (mcb[0] != 0x4D && mcb[0] != 0x5A) || BitConverter.ToUInt16(mcb, 1) != L - 0x10) continue;
            dg = d; ram = cand; break;
          }
        }
      }
      addr = m.Base.ToInt64() + size;
    }
  }
  public static int Watch(int pid, byte[] exe, string path, int timeoutSec) {
    var p = Process.GetProcessById(pid); proc = OpenProcess(0x0410, false, pid);
    var log = new StreamWriter(path, false, new UTF8Encoding(false)); log.AutoFlush = true;
    var sw = Stopwatch.StartNew();
    while (dg == 0) {
      if (p.HasExited || sw.Elapsed.TotalSeconds > 90) { log.WriteLine("# EM.EXE nicht gefunden"); return 2; }
      Find(exe); if (dg == 0) Thread.Sleep(200);
    }
    log.WriteLine("ms\ttag\tzug\tm0\tm1\tm2\tm3\tkader");
    var box = new byte[24]; var last = new byte[24]; var squad = new byte[4 * 0x618]; var old = new byte[4 * 0x618];
    var day = new byte[4]; var turn = new byte[1]; var far = new byte[4]; var clubs = new byte[72 * 0x3D];
    long reads = 0, gapMax = 0, prev = sw.ElapsedTicks, nextSquad = 0; bool first = true;
    while (sw.Elapsed.TotalSeconds < timeoutSec) {
      if (!Read(dg + 0xD095, box)) break;
      reads++; long now = sw.ElapsedTicks; if (now - prev > gapMax) gapMax = now - prev; prev = now;
      bool boxChanged = first; for (int i = 0; i < 24 && !boxChanged; i++) boxChanged = box[i] != last[i];
      if (!boxChanged && sw.ElapsedMilliseconds < nextSquad) continue;
      nextSquad = sw.ElapsedMilliseconds + 1;
      if (!Read(dg + 0x5DC3, squad)) break;
      var sb = new StringBuilder();
      for (int m = 0; m < 4; m++) for (int s = 0; s < 30; s++) {
        int a = m * 0x618 + s * 0x34; if (s * 0x34 + 0x34 > 0x618) break;
        if (squad[a + 9] == old[a + 9] && squad[a + 10] == old[a + 10] && squad[a + 13] == old[a + 13]) continue;
        if (sb.Length > 0) sb.Append("; ");
        sb.AppendFormat("m{0}p{1} pool={2} 09={3:X2}>{4:X2} 0A={5}>{6} 0D={7}>{8}", m, s, squad[a + 15], old[a + 9], squad[a + 9], old[a + 10], squad[a + 10], old[a + 13], squad[a + 13]);
      }
      if (!boxChanged && sb.Length == 0) continue;
      if (!Read(dg + 0x3B7, day) || !Read(dg + 0xA70E, turn) || !Read(dg + 0x9657, far)) break;
      Read(ram + BitConverter.ToUInt16(far, 2) * 16L + BitConverter.ToUInt16(far, 0), clubs);
      var row = new StringBuilder(); row.AppendFormat("{0}\t{1}\t{2}", sw.ElapsedMilliseconds, BitConverter.ToInt32(day, 0), turn[0]);
      for (int m = 0; m < 4; m++) {
        string c = "--"; for (int k = 0; k < 72; k++) if (clubs[k * 0x3D + 0x16] == m + 1) { c = String.Format("{0:X2} {1:X2}", clubs[k * 0x3D + 0x32], clubs[k * 0x3D + 0x33]); break; }
        row.AppendFormat("\t{0}/{1}/{2}", BitConverter.ToString(box, 6 * m, 3).Replace("-", " "), BitConverter.ToString(box, 6 * m + 3, 3).Replace("-", " "), c);
      }
      log.WriteLine(row + "\t" + sb); Array.Copy(box, last, 24); Array.Copy(squad, old, old.Length); first = false;
    }
    log.WriteLine(String.Format("# Ende: {0} Abtastungen in {1:F1} s, längste Lücke {2:F1} ms", reads, sw.Elapsed.TotalSeconds, gapMax * 1000.0 / Stopwatch.Frequency));
    log.Close(); return 0;
  }
}
"@
exit [EmBox]::Watch($DosPid, [IO.File]::ReadAllBytes($EmExe), $Out, $TimeoutSec)
