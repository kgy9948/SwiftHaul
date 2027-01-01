// 탐색기가 그래도 여는 폴더 창을 넘겨받기 (사용자가 따로 켤 때만): 새 창을 알아채고, 같은 폴더 · 같은 선택을 SwiftHaul 에 연 것을 확인한 다음에야 그 창을 닫음
//   SwiftHaul 이 보여 줄 수 없는 곳(제어판 · 휴지통 · 휴대폰 · 검색 결과 · 압축 파일 · 로그인이 필요한 네트워크)과 파일 고르는 창은 그대로 둠
//   판단은 TakeEngine 에만 (Windows 에 기대지 않음, 가짜 창으로 시험). 진짜 창을 읽는 것은 ShellWins, 알아채고 돌리는 것은 Takeover
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using NowKit;

namespace MapNow
{
    /// <summary>폴더 창 하나의 지금 모습</summary>
    public sealed class FolderWin { public string Place = ""; public List<string> Sel = new List<string>(); public int Tabs = 1; public bool Busy; }
    public interface IFolderWins { List<long> All(); /// <summary>읽을 수 없거나 아직 준비되지 않았으면 null</summary>
        FolderWin Read(long h); bool Alive(long h); void Close(long h); /// <summary>Shift 를 누른 채 열었는지 (탐색기로 그대로 두라는 뜻)</summary>
        bool Shift(); }

    public sealed class TakeEngine
    {
        sealed class P { public long T0, Since; public string Place; }
        readonly IFolderWins _w; readonly Func<string, bool> _can; readonly Func<string, List<string>, bool> _open; readonly Func<long> _ms; readonly Dictionary<long, P> _wait = new Dictionary<long, P>(); readonly HashSet<long> _left = new HashSet<long>(); readonly List<(string place, long at)> _took = new List<(string, long)>(), _leave = new List<(string, long)>(); int _bad; public string Off { get; private set; } public event Action<string> Stopped; public readonly List<string> Log = new List<string>();
        public const int Settle = 250, SettleHome = 600, SelWait = 450, Limit = 6000;
        public TakeEngine(IFolderWins w, Func<string, bool> can, Func<string, List<string>, bool> open, Func<long> ms) { _w = w; _can = can; _open = open; _ms = ms; foreach (var h in w.All()) _left.Add(h); }   // 켤 때 이미 열려 있던 창은 그대로
        public bool Waiting => _wait.Count > 0;
        /// <summary>SwiftHaul 이 일부러 탐색기로 연 곳: 그 창은 건드리지 않음 (20초 안에 나타나는 것 하나)</summary>
        public void Leave(string place) { _leave.RemoveAll(x => _ms() - x.at > 20000); _leave.Add((Norm(place), _ms())); }
        static string Norm(string p) => (p ?? "").Length > 3 ? p.TrimEnd('\\') : p ?? "";
        /// <summary>탐색기의 자리를 SwiftHaul 의 자리로. null = 넘겨받지 않음, "" = 첫 화면</summary>
        public static string Where(string p)
        {
            if (string.IsNullOrEmpty(p)) return null; switch (p.ToUpperInvariant()) { case "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}": return "pc:"; case "::{F874310E-B6B7-47DC-BC84-B9E6B38F5903}": case "::{679F85CB-0220-4080-B29B-5540CC05AAB6}": return ""; }
            if (p.Length >= 3 && p[1] == ':' && p[2] == '\\' && char.IsLetter(p[0])) return p; if (p.StartsWith(@"\\") && p.Length > 2 && p[2] != '?' && p[2] != '.' && p.Substring(2).Trim('\\').Contains("\\")) return p; return null;
        }
        void Keep(long h, string why) { _wait.Remove(h); _left.Add(h); Log.Add(why); if (Log.Count > 200) Log.RemoveAt(0); }
        public void Seen(long h)
        {
            if (Off != null || _wait.ContainsKey(h)) return; _left.RemoveWhere(x => x != h && !_w.Alive(x)); if (_left.Contains(h)) return; if (_w.Shift()) { Keep(h, "shift"); return; } _wait[h] = new P { T0 = _ms() };
        }
        public void Skip(long h) { if (!_left.Contains(h) && !_wait.ContainsKey(h)) _left.Add(h); }
        /// <summary>창이 없어지거나 숨음: 같은 번호가 다시 쓰일 수 있으므로 잊음 (Windows 11 은 미리 만들어 숨겨 둔 창을 꺼내 씀)</summary>
        public void Gone(long h) { _wait.Remove(h); _left.Remove(h); }
        /// <summary>기다리는 창들을 한 번씩 봄</summary>
        public void Tick()
        {
            foreach (var kv in _wait.ToList())
            {
                long h = kv.Key, now = _ms(); var p = kv.Value; if (Off != null) { Keep(h, "off"); continue; } if (!_w.Alive(h)) { Gone(h); continue; } var w = _w.Read(h); if (w == null || w.Busy || string.IsNullOrEmpty(w.Place)) { p.Since = 0; if (now - p.T0 > Limit) Keep(h, "late"); continue; }
                if (w.Tabs > 1) { Keep(h, "tabs"); continue; } var to = Where(w.Place); if (to == null) { Keep(h, "special"); continue; } if (p.Place != w.Place || p.Since == 0) { p.Place = w.Place; p.Since = now; if (now - p.T0 > Limit) Keep(h, "late"); continue; }
                long held = now - p.Since; if (held < (to == "" ? SettleHome : Settle) || to != "" && to != "pc:" && w.Sel.Count == 0 && held < SelWait) continue;
                var n = Norm(w.Place); _leave.RemoveAll(x => now - x.at > 20000); int i = _leave.FindIndex(x => string.Equals(x.place, n, StringComparison.OrdinalIgnoreCase) || to == "" && x.place == ""); if (i >= 0) { _leave.RemoveAt(i); Keep(h, "asked"); continue; }
                // 맴돌기 막기: 같은 폴더가 10초에 세 번째면 그 창은 그대로, 10초에 15개를 넘으면 아예 멈춤
                _took.RemoveAll(x => now - x.at > 10000); if (_took.Count(x => string.Equals(x.place, n, StringComparison.OrdinalIgnoreCase)) >= 2) { _took.Add((n, now)); Keep(h, "again"); continue; } if (_took.Count >= 15) { Stop("many"); continue; }
                if (to != "" && to != "pc:" && !_can(to)) { Keep(h, "unreadable"); continue; }
                _took.Add((n, now)); bool ok = false; try { ok = _open(to, w.Sel); } catch (Exception ex) { Kit.Log("넘겨받기: " + ex.Message); } if (!ok) { Keep(h, "refused"); if (++_bad >= 3) Stop("bad"); continue; } _bad = 0;
                var z = _w.Alive(h) ? _w.Read(h) : null; if (z != null && z.Tabs <= 1 && z.Place == p.Place) { _w.Close(h); Keep(h, "taken"); } else Keep(h, "moved on");   // 여는 사이 사용자가 그 창에서 다른 곳으로 갔으면 닫지 않음
            }
        }
        void Stop(string why) { Off = why; foreach (var h in _wait.Keys.ToList()) Keep(h, "off"); Stopped?.Invoke(why); }
    }

    /// <summary>진짜 탐색기 창 (Shell.Application). 모두 넘겨받기 스레드에서만 부름</summary>
    sealed class ShellWins : IFolderWins
    {
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h); [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h); [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr h, int m, IntPtr w, IntPtr l); [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
        dynamic _sh; static void Free(object o) { if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o); }
        IEnumerable<object> Each() { if (_sh == null) _sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); object ws = _sh.Windows(); int n; try { n = ((dynamic)ws).Count; } catch (COMException) { _sh = null; yield break; } for (int i = 0; i < n; i++) { object w = null; try { w = ((dynamic)ws).Item(i); } catch (COMException) { } if (w != null) { yield return w; Free(w); } } Free(ws); }
        static long H(object w) { try { return Convert.ToInt64((object)((dynamic)w).HWND); } catch (Exception ex) when (Soft(ex)) { return 0; } }
        static bool Soft(Exception ex) => ex is COMException || ex is InvalidCastException || ex is Microsoft.CSharp.RuntimeBinder.RuntimeBinderException || ex is UnauthorizedAccessException || ex is System.Reflection.TargetInvocationException;
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowExW(IntPtr p, IntPtr after, string c, string t); public List<long> All() { var l = new List<long>(); for (var h = IntPtr.Zero; (h = FindWindowExW(IntPtr.Zero, h, "CabinetWClass", null)) != IntPtr.Zero && l.Count < 500;) if (IsWindowVisible(h)) l.Add((long)h); return l; }   // Windows 11 은 다음에 쓸 탐색기 창 하나를 숨긴 채 미리 만들어 둠: 그것은 아직 연 창이 아님
        public FolderWin Read(long h)
        {
            FolderWin r = null; try
            {
                foreach (var o in Each())
                {
                    if (H(o) != h) continue; if (r != null) { r.Tabs++; continue; } r = new FolderWin(); dynamic w = o; try { r.Busy = (bool)w.Busy; dynamic d = w.Document; r.Place = (string)d.Folder.Self.Path ?? ""; dynamic s = d.SelectedItems(); int n = Math.Min(200, (int)s.Count); for (int i = 0; i < n; i++) r.Sel.Add(Path.GetFileName((string)s.Item(i).Path)); } catch (Exception ex) when (Soft(ex)) { r.Busy = true; }
                }
            }
            catch (Exception ex) when (Soft(ex)) { _sh = null; return null; }
            return r;
        }
        public bool Alive(long h) => IsWindow((IntPtr)h); public void Close(long h) => PostMessageW((IntPtr)h, 0x10, IntPtr.Zero, IntPtr.Zero); public bool Shift() => (GetAsyncKeyState(0x10) & 0x8000) != 0;
    }
    /// <summary>시험: 창은 진짜(다른 시험 프로그램의 것), 자리와 선택은 파일에서 (번호 · 탭 수 · 자리 · 고른 것)</summary>
    sealed class FakeWins : IFolderWins
    {
        readonly string _f; readonly ShellWins _r = new ShellWins(); public FakeWins(string f) { _f = f; } IEnumerable<string[]> L() { for (int i = 0; ; i++) try { return File.Exists(_f) ? File.ReadAllLines(_f).Select(x => x.Split('|')).Where(x => x.Length > 3).ToArray() : new string[0][]; } catch (IOException) when (i < 20) { Thread.Sleep(10); } }
        public List<long> All() => _r.All(); public FolderWin Read(long h) { var x = L().FirstOrDefault(y => y[0] == h.ToString()); return x == null ? null : new FolderWin { Tabs = int.Parse(x[1]), Place = x[2], Sel = x[3].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList() }; } public bool Alive(long h) => _r.Alive(h); public void Close(long h) => _r.Close(h); public bool Shift() => false;
    }

    public static class Takeover
    {
        public static bool Pref { get => Kit.GetBool("takeover", false); set => Kit.Set("takeover", value ? (object)true : null); } /// <summary>잠깐 쉬기 (알림 영역 메뉴, 다시 켤 때까지)</summary>
        public static bool Paused { get; set; } public static string Off { get; private set; } public static bool Running => _ctx != null; public static event Action<string> Told;
        static string Fake => App.Test.Length > 0 ? Environment.GetEnvironmentVariable("SWIFT_TEST_SHELL") : null;

        /// <summary>켜고 끄기. 뒤에서 기다려야 하므로 로그인할 때 켜기가 꺼져 있었으면 함께 켜고, 끌 때 우리가 켠 것만 끔</summary>
        public static void Set(bool on)
        {
            if (on == Pref) { Apply(); return; } if (on) { if (AutoStart.Read().Mode == "off") { int c = AutoStart.Set("normal", 0, false, false, false, out var err); if (c != 0) throw new InvalidOperationException(err); Kit.Set("takeover.auto", true); } Pref = true; } else { Pref = false; if (Kit.GetBool("takeover.auto", false)) { Kit.Set("takeover.auto", null); var s = AutoStart.Read(); if (s.Mode == "normal" && !s.Window) AutoStart.Set("off", 0, false, false, false, out _); } } Apply(); if (Host.Cur == null) Shell.SendToRunning(MiniJson.O("op", "takeover"));   // 명령 줄에서 바꿈: 켜져 있는 SwiftHaul 에게도
        }
        /// <summary>설정대로 시작 · 멈춤 (Host 가 켜질 때와 설정이 바뀔 때)</summary>
        public static void Apply() { if (Host.Cur == null) return; if (Pref && (App.Test.Length == 0 || Fake != null)) { Off = null; Start(); } else { Off = null; Stop(); } Host.Cur.Waits(); }
        public static void Leave(string place) { lock (_say) _say.Add(place ?? ""); }

        static readonly List<string> _say = new List<string>(); static ApplicationContext _ctx; static Thread _th;
        delegate void WinEvent(IntPtr h, uint e, IntPtr w, int o, int c, uint t, uint ms); [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr m, WinEvent p, uint pid, uint tid, uint f); [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr h, StringBuilder b, int n); [DllImport("user32.dll")] static extern IntPtr GetShellWindow(); [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        static bool Cabinet(IntPtr h) { var b = new StringBuilder(32); GetClassNameW(h, b, 32); return b.ToString() == "CabinetWClass"; }
        static void Start()
        {
            if (_ctx != null) return; var ctx = _ctx = new ApplicationContext(); _th = new Thread(() => { try { Loop(ctx); } catch (Exception ex) { Kit.Log("넘겨받기 멈춤: " + ex); if (_ctx == ctx) _ctx = null; } }) { IsBackground = true, Name = "takeover" }; _th.SetApartmentState(ApartmentState.STA); _th.Start();
        }
        static void Stop() { var c = _ctx; _ctx = null; if (c != null) try { c.ExitThread(); } catch (InvalidOperationException) { } }
        static void Loop(ApplicationContext ctx)
        {
            IFolderWins w = Fake != null ? new FakeWins(Fake) : (IFolderWins)new ShellWins(); var sw = Stopwatch.StartNew(); var en = new TakeEngine(w, Can, OpenHere, () => sw.ElapsedMilliseconds); en.Stopped += why => { Off = why; Kit.Log("넘겨받기를 멈춤: " + why); Told?.Invoke(why); };
            bool busy = false; var t = new System.Windows.Forms.Timer { Interval = 60 }; void Look() { lock (_say) { foreach (var p in _say) en.Leave(p); _say.Clear(); } }
            t.Tick += (s, e) => { if (busy) return; busy = true; try { Look(); en.Tick(); if (!en.Waiting) t.Stop(); if (Fake != null) File.WriteAllLines(Fake + ".log", en.Log); } catch (Exception ex) { Kit.Log("넘겨받기: " + ex.Message); t.Stop(); } finally { busy = false; } };   // COM 을 기다리는 동안 다시 들어오지 않게
            WinEvent ev = (k, e, h, o, c, a, b) => { if (o != 0 || h == IntPtr.Zero) return; if (e == 0x8001 || e == 0x8003) { en.Gone((long)h); return; } if (ctx != _ctx || !Cabinet(h)) return; if (Paused) { en.Skip((long)h); return; } Look(); en.Seen((long)h); if (en.Waiting) t.Start(); };
            uint pid = 0; IntPtr sh = IntPtr.Zero; void Hook() { GetWindowThreadProcessId(GetShellWindow(), out uint now); if (now == pid && sh != IntPtr.Zero || now == 0 && Fake == null) return; if (sh != IntPtr.Zero) UnhookWinEvent(sh); pid = now; sh = SetWinEventHook(0x8001, 0x8003, IntPtr.Zero, ev, pid, 0, 2); }   // 탐색기의 창만 (탐색기가 다시 켜지면 새 번호로)
            var fg = SetWinEventHook(3, 3, IntPtr.Zero, ev, 0, 0, 2); Hook(); var ht = new System.Windows.Forms.Timer { Interval = 5000 }; ht.Tick += (s, e) => Hook(); ht.Start(); try { if (ctx == _ctx) Application.Run(ctx); } finally { t.Dispose(); ht.Dispose(); UnhookWinEvent(fg); if (sh != IntPtr.Zero) UnhookWinEvent(sh); GC.KeepAlive(ev); }
        }
        /// <summary>SwiftHaul 이 읽을 수 있는 폴더인지: 2초 안에 목록이 나와야 함 (로그인 · 권한 · 압축 파일이면 false)</summary>
        static bool Can(string p) { var t = System.Threading.Tasks.Task.Run(() => { try { if (!Directory.Exists(p)) return false; using (var e = Directory.EnumerateFileSystemEntries(p).GetEnumerator()) e.MoveNext(); return true; } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException) { return false; } }); return t.Wait(2000) && t.Result; }
        /// <summary>화면 스레드에서 열고 되었는지 들음. 5초 안에 시작하지 못하면 없던 일로 (늦게 열려 두 번 뜨지 않게)</summary>
        static bool OpenHere(string to, List<string> sel) { var h = Host.Cur; if (h == null || h.IsDisposed || !h.IsHandleCreated) return false; int st = 0; bool ok = false; var done = new ManualResetEvent(false); h.BeginInvoke(new Action(() => { if (Interlocked.CompareExchange(ref st, 1, 0) != 0) return; try { ok = h.OpenIn(Opening.Of(Opening.With) ?? Modes.Explorer, to, sel); } catch (Exception ex) { Kit.Log("넘겨받기: " + ex); } finally { done.Set(); } })); if (done.WaitOne(5000)) return ok; if (Interlocked.CompareExchange(ref st, 2, 0) == 0) return false; return done.WaitOne(10000) && ok; }
    }
}
