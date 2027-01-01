// 다른 프로그램이 여는 폴더와 Win+E 를 SwiftHaul 로 (꺼진 것이 기본, 사용자가 켤 때만). 내 계정(HKCU)에만 적고, 앞의 값을 그대로 적어 두었다가 끌 때 되돌림. 탐색기 자체(작업 표시줄 · 바탕 화면)는 건드리지 않음
//   적는 명령은 SwiftHaul 이 아니라 작은 중간 프로그램 SwiftOpen.exe (open\SwiftOpen.cpp): SwiftHaul 이 없거나 대답하지 않으면 그것이 탐색기로 엶
//   Folder 클래스는 일부러 쓰지 않음: 진짜 폴더 · 드라이브는 Directory · Drive 가 먼저라 그것으로 다 되고, Folder 까지 바꾸면 제어판 · 휴지통 같은 것도 걸려 듦
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using NowKit;

namespace MapNow
{
    /// <summary>HKCU 아래 글 값만 읽고 쓰는 창구. 시험에서는 메모리나 따로 둔 파일로 바꿔 끼움</summary>
    public interface IReg
    {
        string Get(string key, string name); void Set(string key, string name, string value, bool expand = false); void Del(string key, string name); bool Has(string key); /// <summary>값도 하위 키도 없을 때만 지움</summary>
        void Prune(string key); /// <summary>값의 종류: "" 없음 · "s" 글 · "x" 환경 변수가 든 글 · "?" 글이 아님</summary>
        string Kind(string key, string name);
    }
    sealed class RealReg : IReg
    {
        readonly RegistryKey _r; public RealReg(RegistryKey root = null) { _r = root ?? Registry.CurrentUser; }
        public string Get(string k, string n) { using (var r = _r.OpenSubKey(k)) return r?.GetValue(n, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string; }
        public void Set(string k, string n, string v, bool x = false) { using (var r = _r.CreateSubKey(k)) r.SetValue(n, v, x ? RegistryValueKind.ExpandString : RegistryValueKind.String); }
        public void Del(string k, string n) { using (var r = _r.OpenSubKey(k, true)) r?.DeleteValue(n, false); } public bool Has(string k) { using (var r = _r.OpenSubKey(k)) return r != null; }
        public void Prune(string k) { using (var r = _r.OpenSubKey(k)) if (r == null || r.ValueCount > 0 || r.SubKeyCount > 0) return; _r.DeleteSubKey(k, false); }
        public string Kind(string k, string n) { using (var r = _r.OpenSubKey(k)) { if (r == null || !r.GetValueNames().Contains(n, StringComparer.OrdinalIgnoreCase)) return ""; var t = r.GetValueKind(n); return t == RegistryValueKind.String ? "s" : t == RegistryValueKind.ExpandString ? "x" : "?"; } }
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegLoadAppKeyW(string f, out IntPtr k, int sam, int opt, int r);
        /// <summary>시험용: 파일 하나를 레지스트리처럼 (관리자 권한 없이, 진짜 레지스트리와 아무 상관 없음)</summary>
        public static RegistryKey File_(string f) { int c = RegLoadAppKeyW(f, out var k, 0xF003F, 0, 0); if (c != 0) throw new System.ComponentModel.Win32Exception(c); return RegistryKey.FromHandle(new Microsoft.Win32.SafeHandles.SafeRegistryHandle(k, true)); }
        [DllImport("shell32.dll")] static extern void SHChangeNotify(int e, int f, IntPtr a, IntPtr b); /// <summary>탐색기에게 등록이 바뀌었다고 알림 (진짜 레지스트리일 때만)</summary>
        public void Tell() { if (ReferenceEquals(_r, Registry.CurrentUser)) try { SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); } catch { } }
    }
    /// <summary>적지 않고 무엇이 바뀔지만 봄: 읽기는 진짜에서, 쓰기는 기억만</summary>
    sealed class DryReg : IReg
    {
        readonly IReg _r; public readonly List<(string key, string name, string was, string now)> Log = new List<(string, string, string, string)>(); readonly Dictionary<string, (string v, string k)> _d = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase); public DryReg(IReg r) { _r = r; } static string I(string k, string n) => k + "\0" + n;
        public string Get(string k, string n) => _d.TryGetValue(I(k, n), out var v) ? v.v : _r.Get(k, n); public string Kind(string k, string n) => _d.TryGetValue(I(k, n), out var v) ? v.k : _r.Kind(k, n); public bool Has(string k) => _r.Has(k) || _d.Keys.Any(x => x.StartsWith(k + "\0", StringComparison.OrdinalIgnoreCase)); public void Prune(string k) { }
        public void Set(string k, string n, string v, bool x = false) { var was = Get(k, n); if (was != v) Log.Add((k, n, was, v)); _d[I(k, n)] = (v, x ? "x" : "s"); } public void Del(string k, string n) { var was = Get(k, n); if (was != null) Log.Add((k, n, was, null)); _d[I(k, n)] = (null, ""); }
    }

    public static class FolderHandler
    {
        const string C = @"Software\Classes\", Mine = @"Software\NAMU.LABS\SwiftHaul\FolderHandler", Verb = "swifthaul", Id = C + @"CLSID\{52205fd8-5dfb-447d-801a-d0b52f2e83e1}", WinE = Id + @"\shell\opennewwindow"; static readonly string[] Classes = { "Directory", "Drive" }, Verbs = { "open", "explore" }; const string None = "\u0001없음", Expand = "\u0002";
        /// <summary>시험용 · 진짜는 처음 쓸 때. 시험 사본에서는 진짜 레지스트리를 절대 열지 않음</summary>
        public static IReg Store; static IReg R => Store ?? (App.Test.Length > 0 ? throw new InvalidOperationException("test") : Store = new RealReg());
        static bool Ours(string s) => s != null && s.IndexOf("SwiftHaul", StringComparison.OrdinalIgnoreCase) >= 0;
        static string Cmd(string opener) => "\"" + opener + "\" \"%1\""; static string CmdE(string opener) => "\"" + opener + "\" --home";

        public static bool FoldersOn { get { try { return Classes.All(c => R.Get(C + c + @"\shell", "") == Verb); } catch (InvalidOperationException) { return false; } } }
        /// <summary>'열기' 를 이름으로 부르는 프로그램까지 (1.12.0 부터. 그 전에 켠 것은 기본 동작만 바꾸었음)</summary>
        public static bool Wide { get { try { return Classes.All(c => Verbs.All(v => Ours(R.Get(C + c + @"\shell\" + v + @"\command", "")))); } catch (InvalidOperationException) { return false; } } }
        public static bool WinEOn { get { try { return Ours(R.Get(WinE + @"\command", "")); } catch (InvalidOperationException) { return false; } } }
        /// <summary>켤 수 없는 까닭 (null = 됨). 포터블은 폴더째 지우면 되돌릴 것이 남지 않으므로 설치한 것만</summary>
        public static string Why => Kit.Portable && Store == null ? I18n.T("설치한 SwiftHaul 에서만 켤 수 있습니다. 포터블은 폴더째 지우면 앞의 설정으로 되돌릴 프로그램이 없어지기 때문입니다.") : null;

        // ── 앞의 값을 적어 두고 되돌리기 (한 번만 적음: 두 번 켜도 처음 값을 잃지 않게). SwiftOpen.cpp 의 --back 이 같은 규칙 ──
        static void Save(string key, string name) { string at = key + "|" + name; if (R.Get(Mine, at) != null) return; var k = R.Kind(key, name); if (k == "?") throw new InvalidDataException(I18n.F("이 자리에 글이 아닌 값이 있어 건드리지 않았습니다: {0}", key)); R.Set(Mine, at, k == "" ? None : (k == "x" ? Expand : "") + R.Get(key, name)); }
        /// <summary>아직 우리가 적은 값일 때만 앞의 값으로. 그 사이 다른 프로그램이 바꿨으면 그대로 둠. gone = 우리가 지워 둔 값이면 다시 적음 · saved = 적어 둔 것이 있을 때만 (되돌리다가 멈춘 뒤 다시 할 때, 이미 되돌린 빈 값을 우리 것으로 잘못 보지 않게)</summary>
        static void Back(string key, string name, Func<string, bool> ours, bool gone = false, bool saved = false) { string at = key + "|" + name, was = R.Get(Mine, at), now = R.Get(key, name); if (was == null && saved) return; if (now != null ? ours(now) : gone && was != null && was != None) { if (was == null || was == None) R.Del(key, name); else if (was.StartsWith(Expand, StringComparison.Ordinal)) R.Set(key, name, was.Substring(1), true); else R.Set(key, name, was); } if (was != null) R.Del(Mine, at); }

        public static void SetFolders(bool on, string opener)
        {
            foreach (var c in Classes)
            {
                string sh = C + c + @"\shell", v = sh + "\\" + Verb; if (on)
                {
                    R.Set(v, "", I18n.F("{0} 로 열기", "SwiftHaul")); R.Set(v, "Icon", "\"" + opener + "\",0"); R.Set(v + @"\command", "", Cmd(opener)); foreach (var x in Verbs) { string k = sh + "\\" + x + @"\command"; Save(k, ""); if (R.Kind(k, "DelegateExecute") != "") { Save(k, "DelegateExecute"); R.Set(k, "", Cmd(opener)); R.Del(k, "DelegateExecute"); } else R.Set(k, "", Cmd(opener)); }
                    Save(sh, ""); R.Set(sh, "", Verb);   // 기본 동작은 맨 마지막에: 도중에 멈춰도 폴더가 열림
                }
                else
                {
                    Back(sh, "", x => x == Verb); foreach (var x in Verbs) { string k = sh + "\\" + x + @"\command"; bool m = Ours(R.Get(k, "")); Back(k, "DelegateExecute", y => false, m, true); Back(k, "", Ours); }
                    foreach (var (k, n) in new[] { (v + @"\command", ""), (v, ""), (v, "Icon") }) R.Del(k, n); foreach (var k in new[] { v + @"\command", v }.Concat(Verbs.SelectMany(x => new[] { sh + "\\" + x + @"\command", sh + "\\" + x })).Concat(new[] { sh, C + c })) R.Prune(k);
                }
            }
            Clean();
        }
        public static void SetWinE(bool on, string opener)
        {
            string k = WinE + @"\command"; if (on) { Save(k, "DelegateExecute"); Save(k, ""); R.Set(k, "", CmdE(opener)); R.Set(k, "DelegateExecute", ""); }
            else { bool mine = Ours(R.Get(k, "")); Back(k, "DelegateExecute", x => mine && x == "", mine, true); Back(k, "", Ours); foreach (var q in new[] { k, WinE, Id + @"\shell", Id, C + "CLSID" }) R.Prune(q); }
            Clean();
        }
        static void Clean() { R.Prune(Mine); R.Prune(@"Software\NAMU.LABS\SwiftHaul"); R.Prune(@"Software\NAMU.LABS"); (R as RealReg)?.Tell(); }

        /// <summary>켜면 무엇이 무엇으로 바뀌는지 (적지 않음)</summary>
        public static List<(string key, string name, string was, string now)> Preview(bool folders, bool wine) { var real = R; var d = new DryReg(real); Store = d; try { if (folders) SetFolders(true, Opener); if (wine) SetWinE(true, Opener); } finally { Store = real; } return d.Log.Where(x => !x.key.StartsWith(Mine)).ToList(); }
        /// <summary>사용자가 켬: 중간 프로그램을 먼저 꺼내 한 번 돌려 보고, 그다음에 적음. 도중에 안 되면 모두 되돌림</summary>
        public static void TurnOn(bool folders, bool wine) { if (Why != null) throw new InvalidOperationException(Why); Install(Kit.ExePath); bool f = FoldersOn, w = WinEOn; try { if (folders) SetFolders(true, Opener); if (wine) SetWinE(true, Opener); } catch { if (folders && !f) SetFolders(false, ""); if (wine && !w) SetWinE(false, ""); throw; } }
        /// <summary>일부만 끔. 남은 것이 없으면 중간 프로그램도 치움</summary>
        public static void TurnOff(bool folders, bool wine) { if (folders) SetFolders(false, ""); if (wine) SetWinE(false, ""); if (!Any) Uninstall(); }
        /// <summary>우리가 적은 값이 하나라도 남아 있는지 (다른 프로그램이 일부를 바꾼 뒤에도)</summary>
        public static bool Any { get { try { return FoldersOn || WinEOn || R.Has(Mine) || Classes.Any(c => R.Has(C + c + @"\shell\" + Verb)); } catch (InvalidOperationException) { return false; } } }
        /// <summary>켤 때마다: 켜 둔 것만 지금 모양으로. 1.11 까지는 SwiftHaul.exe 를 바로 적었으므로 그 명령만 중간 프로그램으로 바꿈 (더 넓게 켜지는 않음)</summary>
        public static void Sync(string exe)
        {
            if (Why != null) return; bool f = FoldersOn, e = WinEOn; if (!f && !e) return; Install(exe); string o = Opener;
            if (f) foreach (var c in Classes) { string sh = C + c + @"\shell\"; foreach (var x in new[] { Verb }.Concat(Verbs)) { var k = sh + x + @"\command"; var n = R.Get(k, ""); if (Ours(n) && n != Cmd(o)) R.Set(k, "", Cmd(o)); } if (R.Get(sh + Verb, "Icon") != "\"" + o + "\",0") R.Set(sh + Verb, "Icon", "\"" + o + "\",0"); }
            if (e && R.Get(WinE + @"\command", "") != CmdE(o)) R.Set(WinE + @"\command", "", CmdE(o));
        }
        /// <summary>모두 되돌림 (단추 · 명령 줄 · 앱을 지울 때)</summary>
        public static void Remove() { try { SetFolders(false, ""); SetWinE(false, ""); Uninstall(); } catch (InvalidOperationException) { } }

        // ── 중간 프로그램을 앱 밖에 꺼내 둠: 앱 폴더를 통째로 지우거나 업데이트하는 동안에도 폴더가 열리게 ──
        public static string Dir => App.Test.Length > 0 ? Path.Combine(Kit.DataDir, "open", "SwiftHaul") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NAMU.LABS", "SwiftHaul"); public static string Opener => Path.Combine(Dir, "SwiftOpen.exe"); /// <summary>사람에게 보여 줄 때 (사용자 이름이 드러나지 않게, Win+R 에 그대로 넣을 수 있게)</summary>
        public static string Shown { get { var l = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); return Opener.StartsWith(l + "\\", StringComparison.OrdinalIgnoreCase) ? "%LOCALAPPDATA%" + Opener.Substring(l.Length) : "\"" + Opener + "\""; } } /// <summary>시험: 설정 파일의 뒷줄 (탐색기 대신 부를 것 · 레지스트리 대신 쓸 파일)</summary>
        public static string[] TestLines = new string[0]; /// <summary>시험 사본: 따로 둔 레지스트리 파일과 가짜 탐색기로 (SWIFT_TEST_HIVE · SWIFT_TEST_EXPLORER)</summary>
        public static void TestSetup() { var h = Environment.GetEnvironmentVariable("SWIFT_TEST_HIVE"); if (App.Test.Length == 0 || string.IsNullOrEmpty(h) || Store != null) return; Store = new RealReg(RealReg.File_(h)); TestLines = new[] { Environment.GetEnvironmentVariable("SWIFT_TEST_EXPLORER") ?? "", h }; }
        public static void Install(string exe)
        {
            byte[] b; using (var s = typeof(FolderHandler).Assembly.GetManifestResourceStream("SwiftOpen.exe")) { if (s == null) throw new FileNotFoundException("SwiftOpen.exe"); b = new byte[s.Length]; int at = 0, n; while (at < b.Length && (n = s.Read(b, at, b.Length - at)) > 0) at += n; }
            Directory.CreateDirectory(Dir); foreach (var x in Directory.GetFiles(Dir, "SwiftOpen.old*")) try { File.Delete(x); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            bool same = File.Exists(Opener) && File.ReadAllBytes(Opener).SequenceEqual(b); if (!same) { var t = Opener + ".new"; File.WriteAllBytes(t, b); Check(t); if (File.Exists(Opener)) { try { File.Delete(Opener); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { File.Move(Opener, Path.Combine(Dir, "SwiftOpen.old" + DateTime.Now.Ticks)); } } File.Move(t, Opener); }
            var txt = string.Join("\n", new[] { exe, App.Test }.Concat(TestLines)) + "\n"; var cf = Path.Combine(Dir, "SwiftOpen.txt"); if (!File.Exists(cf) || File.ReadAllText(cf) != txt) { File.WriteAllText(cf + ".new", txt, new UTF8Encoding(false)); if (File.Exists(cf)) File.Replace(cf + ".new", cf, null); else File.Move(cf + ".new", cf); } if (same) Check(Opener);
        }
        /// <summary>진짜로 도는지 (보안 프로그램이 막았으면 켜지 않음)</summary>
        static void Check(string f) { int c = -1; try { using (var p = Process.Start(new ProcessStartInfo(f, "--check") { UseShellExecute = false, CreateNoWindow = true })) { if (p.WaitForExit(8000)) c = p.ExitCode; else try { p.Kill(); } catch (InvalidOperationException) { } } } catch (System.ComponentModel.Win32Exception ex) { Kit.Log("SwiftOpen: " + ex.Message); } if (c != 77) throw new IOException(I18n.T("폴더를 넘겨줄 작은 프로그램(SwiftOpen.exe)이 이 PC 에서 돌지 않아 켜지 않았습니다. 보안 프로그램이 막았을 수 있습니다.")); }
        static void Uninstall() { foreach (var n in new[] { "SwiftOpen.exe", "SwiftOpen.txt", "SwiftOpen.fail" }) try { File.Delete(Path.Combine(Dir, n)); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } try { if (Directory.Exists(Dir)) { foreach (var x in Directory.GetFiles(Dir, "SwiftOpen.old*")) File.Delete(x); if (!Directory.EnumerateFileSystemEntries(Dir).Any()) Directory.Delete(Dir); } } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }
    }
}
