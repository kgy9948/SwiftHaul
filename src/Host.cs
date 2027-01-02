// 앱의 뼈대: 보이지 않는 창 하나가 알림 영역 아이콘 · 단축키 · 다른 곳에서 온 부탁을 맡고, 큰 창 · 찾기 창 · 막대를 필요할 때 만든다.
//   · 단축키를 쓰지 않으면 예전과 같음: 큰 창을 닫으면 앱이 끝남
//   · 단축키를 쓰면 창을 닫아도 뒤에서 기다림 (알림 영역 아이콘 › 끝내기)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using MapNow.Find;
using NowKit;
using NowKit.UI;

namespace MapNow
{
    public sealed class Hotkey
    {
        [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk); [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
        /// <summary>SwiftExplorer 를 여는 키 (고르기 전에는 없음)</summary>
        public static string ExKey { get => Kit.Get("hot.ex", ""); set => Kit.Set("hot.ex", value); } public static readonly string[] ExIdeas = { "Win+Alt+E", "Ctrl+Alt+E", "Alt+Shift+E", "Ctrl+Shift+Alt+E" }; public static bool Any => Key.Length > 0 || ExKey.Length > 0;
        public const string Default = "Win+Alt+F"; public static readonly string[] Ideas = { "Win+Alt+F", "Ctrl+Alt+Space", "Alt+Shift+Space", "Ctrl+Shift+Space", "Alt+Space" };
        /// <summary>쓸 단축키 (비었으면 안 씀) · 모양: window · bar</summary>
        public static string Key { get => Kit.Get("hot.key", ""); set => Kit.Set("hot.key", value); } public static string Form_ { get => Kit.Get("hot.form", "window"); set => Kit.Set("hot.form", value); } public static bool NoGame { get => Kit.GetBool("hot.nogame", true); set => Kit.Set("hot.nogame", value); }
        /// <summary>"Win+Alt+F" → (보조 키, 글쇠). 보조 키가 없으면 F1~F24 만</summary>
        public static bool Parse(string s, out uint mod, out uint vk)
        {
            mod = vk = 0; foreach (var p in (s ?? "").Split('+').Select(x => x.Trim()).Where(x => x.Length > 0)) { switch (p) { case "Alt": mod |= 1; break; case "Ctrl": mod |= 2; break; case "Shift": mod |= 4; break; case "Win": mod |= 8; break; default: var n = p.Length == 1 && char.IsDigit(p[0]) ? "D" + p : p == "`" ? "Oemtilde" : p == "Enter" ? "Return" : p; if (vk != 0 || !Enum.TryParse(n, true, out Keys k)) return false; vk = (uint)k & 0xFF; break; } }
            return vk != 0 && ((mod & 11) != 0 || vk >= 0x70 && vk <= 0x87);
        }
        public static string Text(Keys k, bool win) { var c = k & Keys.KeyCode; if (c == Keys.None || c == Keys.ControlKey || c == Keys.ShiftKey || c == Keys.Menu || c == Keys.LWin || c == Keys.RWin) return ""; string n = c >= Keys.D0 && c <= Keys.D9 ? ((char)c).ToString() : c == Keys.Oemtilde ? "`" : c == Keys.Return ? "Enter" : c.ToString(); return (win ? "Win+" : "") + ((k & Keys.Control) != 0 ? "Ctrl+" : "") + ((k & Keys.Alt) != 0 ? "Alt+" : "") + ((k & Keys.Shift) != 0 ? "Shift+" : "") + n; }
        /// <summary>Windows 나 흔한 앱이 쓰는 키면 그 이름</summary>
        public static string Taken(string s) { switch (s) { case "Alt+Space": return "Windows 창 메뉴 · 일부 실행 도구"; case "Ctrl+Space": return "입력기 바꾸기"; case "Win+S": case "Win+Q": return "Windows 검색"; case "Win+E": return "파일 탐색기"; case "Win+R": return "실행"; case "Win+Space": return "입력기 바꾸기"; case "Shift+Space": return "한/영 바꾸기"; case "Win+Alt+Space": return "PowerToys 명령 팔레트"; case "Ctrl+Alt+Delete": case "Win+L": return "Windows"; } return null; }

        readonly IntPtr _h; readonly int _id; public string On = ""; public Hotkey(IntPtr h, int id) { _h = h; _id = id; }
        /// <summary>등록. 다른 프로그램이 쓰고 있으면 빼앗지 않고 false</summary>
        public bool Set(string s) { Clear(); if (string.IsNullOrEmpty(s)) return true; if (!Parse(s, out var m, out var v)) return false; if (App.Test.Length > 0) { On = s; return s != "Ctrl+Alt+Shift+F12"; }   /* 시험에서는 진짜 단축키를 등록하지 않음 */ if (!RegisterHotKey(_h, _id, m | 0x4000, v)) return false; On = s; return true; }
        public void Clear() { if (On.Length > 0 && App.Test.Length == 0) UnregisterHotKey(_h, _id); On = ""; }
        /// <summary>지금 쓸 수 있는 키인지 잠깐 등록해 봄</summary>
        public static bool Free(IntPtr h, string s) { if (Host.Cur?.HotOn == s || Host.Cur?.ExHotOn == s) return true; if (!Parse(s, out var m, out var v)) return false; if (App.Test.Length > 0) return true; if (!RegisterHotKey(h, 0x3FFF, m | 0x4000, v)) return false; UnregisterHotKey(h, 0x3FFF); return true; }
    }

    public sealed partial class Host : Form
    {
        public static Host Cur; public MainForm Main; SearchWindow _win; QuickBar _bar; NotifyIcon _tray; Hotkey _hot, _hotx; Dictionary<string, object> _first; readonly bool _back; WinEvent _ev; IntPtr _evh; bool _gameOff, _told, _exit; IntPtr _prev; public static readonly DateTime Started = DateTime.Now;
        public string HotOn => _hot?.On ?? ""; public bool HotFailed { get; private set; } public bool HotPaused => _gameOff;
        delegate void WinEvent(IntPtr h, uint e, IntPtr w, int o, int c, uint t, uint ms); [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr m, WinEvent p, uint pid, uint tid, uint f); [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h); [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

        public Host(Dictionary<string, object> first, bool back) { Cur = this; _first = first; _back = back; ShowInTaskbar = false; FormBorderStyle = FormBorderStyle.None; Text = "SwiftHaul host"; }
        protected override void SetVisibleCore(bool v) { if (!IsHandleCreated) { CreateHandle(); Begin(); } base.SetVisibleCore(false); }
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80; return c; } }

        void Begin()
        {
            Looks.Changed += () => Post(NewLook); _hot = new Hotkey(Handle, 0x51F1); _hotx = new Hotkey(Handle, 0x51F2); Post(JumpList.Soon); Ops.Queue = s => MainForm.StartQuiet(s); Kit.ShowRequested += () => Post(() => Open(null)); Kit.RebuildRequested += () => Post(Rebuild); { var sc = App.Test.Length > 0 ? Environment.GetEnvironmentVariable("SWIFT_SCALE") : null; if (sc != null) T.UiScale = float.Parse(sc, System.Globalization.CultureInfo.InvariantCulture); } T.DpiScale = T.FormScale(this);   /* 첫 창도 화면 배율대로 (제목 표시줄 높이가 창보다 먼저 정해짐) */ Shell.Listen(r => Post(() => Ask(r))); { var ft = new Timer { Interval = 900 }; ft.Tick += (s, e) => { ft.Dispose(); FindCli.Listen(); }; ft.Start(); } Updater.StateChanged += () => Post(TrayText); Ops.Touched += l => { var h = Hub.I; if (h != null) h.Touched(l.ToList()); };
            Application.ApplicationExit += (s, e) => Shut(); if (App.Test.Length == 0) System.Threading.Tasks.Task.Run(() => { try { AutoStart.Repair(); } catch (Exception ex) { Kit.Log("자동 실행 고치기: " + ex.Message); } }); ApplyHotkey(false); Takeover.Told += why => Post(() => { Waits(); try { _tray?.ShowBalloonTip(8000, "SwiftHaul", I18n.T("탐색기 창 넘겨받기를 멈췄습니다. 폴더는 탐색기에서 그대로 열립니다. 설정에서 다시 켤 수 있습니다."), ToolTipIcon.Warning); } catch { } }); Takeover.Apply(); if (_back) { Tray(true); if (Hotkey.Key.Length > 0) Hub.Start(); if (_first != null) Ask(_first); return; }
            if (!DevShot.On) System.Threading.Tasks.Task.Run(() => { foreach (var s in Moves.Recover()) OpLog.Add(s); foreach (var s in Ren.Runner.Recover()) OpLog.Add(s); });   // 옮기다 만 폴더를 마무리하거나 되돌림
            if (_first != null) { var r = _first; _first = null; Ask(r); return; } var m = Modes.AtStart(); if (m == null && SetupWizard.Done) { m = ModePicker.Ask(null); if (m == null) { if (!Stay) { BeginInvoke(new Action(Close)); return; } return; } } Open(m ?? Modes.Command);
        }
        void Post(Action a) { if (IsDisposed || !IsHandleCreated) return; try { BeginInvoke(a); } catch { } }

        // ── 큰 창 ──
        /// <summary>창을 앞으로 (없으면 만듦). m = 그 모드로</summary>
        public MainForm Open(Mode m)
        {
            if (Main == null || Main.IsDisposed) { Modes.Now = m ?? Modes.AtStart() ?? Modes.Last; Modes.Last = Modes.Now; Make(null); Main.Activate(); return Main; }
            if (Main.WindowState == FormWindowState.Minimized) Main.WindowState = FormWindowState.Normal; if (m != null) Main.SetMode(m); Main.Activate(); Main.BringToFront(); return Main;
        }
        void Make(MainForm old) { if (old == null) MainForm.Fresh = true; Kit.Swap(old, () => new MainForm(null), nf => { Main = (MainForm)nf; nf.Activated += (s, e) => Modes.Last = Modes.Now; nf.FormClosed += (s, e) => { if (Main == nf) { Main = null; Closed_(); } }; }); }
        void Closed_() { if (!Stay || _exit) { Close(); return; } Tray(true); Hub.I?.Seen(_win?.Visible == true || _bar?.Visible == true); if (!_told && !Kit.GetBool("tray.told", false)) { _told = true; Kit.Set("tray.told", true); try { _tray.ShowBalloonTip(7000, "SwiftHaul", Hotkey.Key.Length == 0 && Takeover.Pref ? I18n.T("뒤에서 기다리며 탐색기가 여는 폴더 창을 넘겨받습니다. 완전히 끝내려면 이 아이콘을 오른쪽 클릭하세요.") : I18n.F("뒤에서 기다립니다. {0} 을(를) 누르면 바로 찾을 수 있습니다. 완전히 끝내려면 이 아이콘을 오른쪽 클릭하세요.", Hotkey.Key), ToolTipIcon.Info); } catch { } } Trim(); }
        /// <summary>창을 닫아도 남아 있어야 하는지</summary>
        public bool Stay => !_exit && (ExWindow.All.Count > 0 || RenameWindow.Live.Count > 0 || Takeover.Pref || Hotkey.Any && HotOn.Length + ExHotOn.Length + (_gameOff ? 1 : 0) > 0 || _back);
        /// <summary>떼어 낸 창이 닫힘: 남은 창도 단축키도 없으면 끝냄</summary>
        public void WindowGone() { if (_exit || _rb) return; if (Main == null && ExWindow.All.Count == 0 && RenameWindow.Live.Count == 0 && !Stay) Close(); }
        bool _torn; /// <summary>지난번에 떼어 둔 창들을 다시 (SwiftExplorer 를 처음 열 때 한 번)</summary>
        public void TornBack() { if (_torn) return; _torn = true; foreach (var w in ExStore.Torn.ToList()) if (!ExWindow.All.Any(x => x.X.W == w)) new ExWindow(w).Show(); if (ExWindow.All.Count > 0) Main?.Activate(); }
        /// <summary>폴더를 SwiftExplorer 의 새 탭으로 (열린 창이 없으면 본 창에). sel = 고를 것들 · reuse = 이미 그 폴더를 보는 탭이 있으면 그 탭으로. 물음 창이 떠 있어 쓸 수 없는 창이면 새 창에</summary>
        public bool Explore(string loc, IList<string> sel = null, bool reuse = false) { ExStore.Load(); var x = ExStore.Live.FirstOrDefault(l => l.Host.Visible && l.Host.Enabled); bool fresh = x == null; if (fresh && Main != null && !Main.IsDisposed && !Main.Enabled) { NewWindow(string.IsNullOrEmpty(loc) ? ExStore.HomeLoc : loc); return true; }
            if (reuse && !string.IsNullOrEmpty(loc)) foreach (var q in ExStore.Live.Where(l => l.Host.Visible && l.Host.Enabled).ToList()) { int i = q.W.Tabs.FindIndex(t => !t.St.Dual && string.Equals(t.Loc, loc, StringComparison.OrdinalIgnoreCase)); if (i < 0) continue; q.Select(i); if (sel?.Count > 0) { q.F.Act.Tab.Pick = sel.ToList(); q.F.Act.Go(loc, sel[0], false); } Shown_(q); return true; }
            if (fresh) { var m = Open(Modes.Explorer); if (m.Page != "explore") m.SetMode(Modes.Explorer, "explore"); x = m.Exp; } if (x == null) return false; if (!string.IsNullOrEmpty(loc)) { var p = loc; string cur = sel?.FirstOrDefault(); if (Vfs.KindOf(p) == Place.Local && File.Exists(p)) { cur = Path.GetFileName(p); p = Path.GetDirectoryName(p); } x.Add(p); if (cur != null) { x.Now.Now.Cursor = cur; if (sel?.Count > 1) x.Now.Now.Pick = sel.ToList(); } } Shown_(x); return true; }
        static void Shown_(Explorer x) { if (x.Host.WindowState == FormWindowState.Minimized) ShowWindow(x.Host.Handle, 9); x.Host.Activate(); x.Host.BringToFront(); Opening.Front(x.Host); }

        // ── 밖에서 온 폴더 (SwiftOpen · 탐색기 창 넘겨받기) ──
        /// <summary>이 모드로 엶. to = 폴더, 비었으면 첫 화면 · sel = 고를 것들</summary>
        public bool OpenIn(Mode m, string to, IList<string> sel)
        {
            if (m != Modes.Command) return Explore(to, sel, true); if (Main != null && !Main.IsDisposed && !Main.Enabled) return false; var f = Open(Modes.Command); f.SetMode(Modes.Command, "files"); if (!string.IsNullOrEmpty(to)) { var a = Fm.Cur.Act; if (sel?.Count > 1) a.Tab.Pick = sel.ToList(); a.Go(to, sel?.FirstOrDefault()); } Opening.Front(f); return true;
        }
        readonly List<string> _ask = new List<string>(); OpenPicker _pick;
        void Folder(string p, string ack)
        {
            if (App.Test.Length > 0 && Environment.GetEnvironmentVariable("SWIFT_TEST_DEAF") != null || !Ack.Claim(ack)) return; if (p.Length > 3) p = p.TrimEnd('\\'); var m = Opening.Of(Opening.With); if (m != null) { Out(m, p); Ack.Done(ack); return; }
            string Say() => _ask.Count > 1 ? I18n.F("{0} 외 {1}개", _ask[0], _ask.Count - 1) : _ask[0].Length == 0 ? I18n.T("첫 화면") : _ask[0]; _ask.Add(p); if (_pick != null) { _pick.More(Say()); Ack.Done(ack); return; }
            bool go, ex, keep; using (_pick = new OpenPicker(Say())) { _pick.Shown += (s, e) => Ack.Done(ack); go = _pick.ShowDialog() == DialogResult.OK; ex = _pick.Explorer; keep = _pick.Keep; m = _pick.Got; } _pick = null; var l = _ask.Distinct(StringComparer.OrdinalIgnoreCase).ToList(); _ask.Clear();
            if (go && !ex) { if (keep) Opening.With = m.Id; foreach (var x in l) Out(m, x); return; } if (go) foreach (var x in l) Opening.ToExplorer(x, x.Length > 0 && File.Exists(x)); if (Main == null && !Stay) Post(Close);
        }
        void Out(Mode m, string p) { string dir = p; List<string> sel = null; if (!string.IsNullOrEmpty(p) && Vfs.KindOf(p) == Place.Local && File.Exists(p)) { dir = Path.GetDirectoryName(p); sel = new List<string> { Path.GetFileName(p) }; } if (!OpenIn(m, dir, sel)) Opening.ToExplorer(p, sel != null); }
        /// <summary>뒤에서 기다리는 까닭이 바뀜: 알림 영역 아이콘과 그 메뉴를 맞춤</summary>
        public void Waits() { if (InvokeRequired) { Post(Waits); return; } if (Takeover.Pref) Tray(true); else if (!Hotkey.Any && !_back && _tray != null) _tray.Visible = false; if (_tray != null) { _tray.ContextMenuStrip?.Dispose(); _tray.ContextMenuStrip = null; TrayMenu(); TrayText(); } }
        /// <summary>새 SwiftExplorer 창 하나 (이 폴더로)</summary>
        public void NewWindow(string loc) { ExStore.Load(); var on = ExStore.Live.FirstOrDefault(l => l.Host.Visible); var w = new ExWin(); w.Tabs.Add(ExTab.At(loc)); if (on != null) { var h = on.Host; var b = h.WindowState == FormWindowState.Normal ? h.Bounds : h.RestoreBounds; b.Offset(T.Dpi(36), T.Dpi(36)); w.Bounds = b; } ExStore.Torn.Add(w); var f = new ExWindow(w); f.Show(); f.Activate(); ExStore.Soon(); }
        bool _rb; void Rebuild() { if (_rb) return; _rb = true; Post(() => { _rb = false; I18n.Init(Kit.Get("lang", "auto")); Kit.ApplyTheme(); foreach (var x in ExWindow.All.ToList()) { var ow = x.X.W; x.X.F.Leave(); x.Swap = true; x.Close(); x.Dispose(); new ExWindow(ow).Show(); } JumpList.Soon(); bool w = _win?.Visible == true; var wb = _win?.Bounds; _bar?.Dispose(); _bar = null; WarmSoon(); if (_win != null) { var o = _win; _win = null; if (w) { Window_(o); } o.Real = true; o.Close(); o.Dispose(); } if (Main != null && !Main.IsDisposed) { if (Main.Visible && Main.WindowState != FormWindowState.Minimized) Make(Main); else { EventHandler h = null; var f = Main; h = (s, e) => { if (f.IsDisposed || !f.Visible || f.WindowState == FormWindowState.Minimized) return; f.VisibleChanged -= h; f.Resize -= h; NoFlicker.HideForGood(f); Post(() => { if (Main == f) Make(f); }); }; f.VisibleChanged += h; f.Resize += h; } } if (_tray != null) { _tray.ContextMenuStrip?.Dispose(); _tray.ContextMenuStrip = null; TrayMenu(); } }); }

        // ── 부탁 (탐색기 메뉴 · 바로 가기 · 명령 줄) ──
        void Ask(Dictionary<string, object> r)
        {
            string op = MiniJson.Str(r, "op") ?? "ask"; if (op == "nop") return; if (op == "takeover") { Takeover.Apply(); return; } if (op == "folder") { Folder(MiniJson.Str(r, "dest") ?? "", MiniJson.Str(r, "ack")); return; } if (op == "mode") { var m = Modes.Of(MiniJson.Str(r, "mode")); var q = MiniJson.Str(r, "text"); if (m == Modes.Explorer && MiniJson.Bool(r, false, "new")) { NewWindow(string.IsNullOrEmpty(q) ? ExStore.HomeLoc : q); return; } if (m == Modes.Explorer && !string.IsNullOrEmpty(q)) { Explore(q); return; } var f = Open(m ?? Modes.Now);  if (m == Modes.Search && !string.IsNullOrEmpty(q)) f.Search?.SetText(q); return; }
            if (op == "explore") { Explore(MiniJson.Str(r, "dest")); return; } if (op == "bar") { HotPressed("bar"); return; } if (op == "exit") { Exit(); return; } if (op == "rename") { RenameWindow.Open((MiniJson.Arr(MiniJson.Get(r, "src")) ?? new List<object>()).OfType<string>().ToList(), null, MiniJson.Bool(r, false, "tree")); return; } var main = Open(op == "open" ? Modes.Command : Modes.MV); main.Do(r);
        }

        // ── 단축키 ──
        public string ExHotOn => _hotx?.On ?? ""; public bool ExHotFailed { get; private set; }
        /// <summary>SwiftExplorer 단축키: 마지막에 쓴 창을 앞으로, 이미 앞이면 내림, 없으면 엶</summary>
        void ExPressed()
        {
            var f = ExStore.Live.FirstOrDefault(x => x.Host.Visible && (x.Host != Main || Modes.Now == Modes.Explorer && Main.Page == "explore"))?.Host; if (f == null) { Explore(null); return; } if (GetForegroundWindow() == f.Handle) { f.WindowState = FormWindowState.Minimized; return; } if (f.WindowState == FormWindowState.Minimized) ShowWindow(f.Handle, 9 /*SW_RESTORE: 최대로 켜 둔 창은 최대로*/); f.Activate(); f.BringToFront();
        }
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
        /// <summary>설정한 단축키를 등록. 다른 프로그램이 쓰면 등록하지 않고 알림 (tell)</summary>
        public bool ApplyHotkey(bool tell)
        {
            ExHotFailed = !_hotx.Set(Hotkey.ExKey); if (ExHotFailed) Kit.Log("단축키를 쓸 수 없음 (다른 프로그램이 사용 중): " + Hotkey.ExKey);
            HotFailed = false; _gameOff = false; bool ok = _hot.Set(Hotkey.Key); if (!ok) { HotFailed = true; Kit.Log("단축키를 쓸 수 없음 (다른 프로그램이 사용 중): " + Hotkey.Key); }
            if (Hotkey.Key.Length > 0 && ok || Hotkey.ExKey.Length > 0 && !ExHotFailed) { if (_evh == IntPtr.Zero) { _ev = (h, e, w, o, c, t, ms) => { if (o == 0) Game(); }; _evh = SetWinEventHook(3, 3, IntPtr.Zero, _ev, 0, 0, 2); } WarmSoon(); Tray(true); if (Hotkey.Key.Length > 0 && (tell || Main != null)) Hub.Start(); } else if (_evh != IntPtr.Zero) { UnhookWinEvent(_evh); _evh = IntPtr.Zero; }
            if (!ok && !tell) Tray(true); if (!Hotkey.Any && _tray != null && !_back && !Takeover.Pref) { _tray.Visible = false; } TrayText(); if (!ok && !tell && _tray != null) try { _tray.ShowBalloonTip(8000, "SwiftHaul", I18n.F("{0} 은(는) 다른 프로그램이 쓰고 있어 찾기 단축키로 쓸 수 없습니다. 설정에서 다른 키를 고르세요.", Hotkey.Key), ToolTipIcon.Warning); } catch { } return ok;
        }
        /// <summary>전체 화면 게임이 앞에 있으면 단축키를 내려놓음 (게임이 그 키를 받도록)</summary>
        void Game() { if (!Hotkey.Any) return; bool g = Hotkey.NoGame && FullScreen(GetForegroundWindow()); if (g && !_gameOff && _hot.On.Length + _hotx.On.Length > 0) { _hot.Clear(); _hotx.Clear(); _gameOff = true; } else if (!g && _gameOff) { _gameOff = false; HotFailed = !_hot.Set(Hotkey.Key); ExHotFailed = !_hotx.Set(Hotkey.ExKey); } }
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; } [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr h, StringBuilder b, int n); [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr h, int i); [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int s);
        static readonly string[] NotGames = { "chrome", "msedge", "firefox", "whale", "brave", "opera", "vivaldi", "iexplore", "arc", "potplayermini64", "potplayermini", "vlc", "mpv", "mpc-hc64", "powerpnt", "explorer", "applicationframehost", "searchhost", "lockapp" };
        internal static bool FullScreen(IntPtr h)
        {
            if (h == IntPtr.Zero) return false; if (SHQueryUserNotificationState(out int st) == 0 && st == 3) return true; if (!GetWindowRect(h, out var r)) return false; var s = Screen.FromHandle(h).Bounds; if (r.L > s.Left || r.T > s.Top || r.R < s.Right || r.B < s.Bottom) return false; if ((GetWindowLongW(h, -16) & 0x00C00000) == 0x00C00000) return false; var b = new StringBuilder(64); GetClassNameW(h, b, 64); var c = b.ToString(); if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd") return false;
            GetWindowThreadProcessId(h, out uint pid); if (pid == Process.GetCurrentProcess().Id) return false; try { using (var p = Process.GetProcessById((int)pid)) return Array.IndexOf(NotGames, p.ProcessName.ToLowerInvariant()) < 0; } catch { return true; }
        }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x312 && (int)m.WParam == 0x51F1) { HotPressed(Hotkey.Form_); return; } if (m.Msg == 0x312 && (int)m.WParam == 0x51F2) { ExPressed(); return; } if (m.Msg == DevProbe.Msg && App.Test.Length > 0) { var pf = Environment.GetEnvironmentVariable("SWIFT_TEST_PROBE"); if (pf != null) DevProbe.Write(pf); return; } if (m.Msg == DevProbe.Msg + 1 && App.Test.Length > 0) { int w = (int)m.WParam; if (w < 2) Kit.Set("theme", w == 0 ? "dark" : "light"); else Kit.Set("lang", w == 2 ? "ko" : "en"); Kit.RequestRebuild(); return; } if (m.Msg == DevProbe.Msg + 2 && App.Test.Length > 0) { _touched = default(DateTime); Touch(0); return; } if (m.Msg >= DevProbe.Msg + 5 && m.Msg <= DevProbe.Msg + 6 && App.Test.Length > 0) { DevProbe.Explorer(m.Msg - DevProbe.Msg, m.LParam, this); return; } if (m.Msg == DevProbe.Msg + 3 && App.Test.Length > 0) { Lag.M("press"); OpenSearchWindow(); return; } if (m.Msg == 0x219) Hub.I?.Wake(); base.WndProc(ref m); }
        /// <summary>단축키: 이미 앞에 있으면 숨기고, 아니면 마우스가 있는 화면에 바로</summary>
        public void HotPressed(string form)
        {
            Lag.M("press"); var fg = GetForegroundWindow(); Hub.Start(); Lag.M("hub"); if (form == "bar") { if (_bar != null && _bar.Visible) { _bar.Dismiss(true); return; } _prev = fg; if (_bar == null || _bar.IsDisposed || _bar.B != Looks.B) { var wait = Hold(); try { _bar?.Dispose(); _bar = new QuickBar(this); Lag.M("made"); _bar.Popup(); } finally { wait.Close(); wait.Dispose(); } WarmSoon(15000); return; } _bar.Popup(); if (Main == null && _win == null) Post(() => JitWin()); return; }
            if (Main != null && Main.Visible && Modes.Now == Modes.Search && Main.Page == "search" && (_win == null || !_win.Visible)) { if (fg == Main.Handle) { Main.WindowState = FormWindowState.Minimized; return; } _prev = fg; Open(Modes.Search); Main.Search?.FocusBox(); return; }
            if (_win != null && _win.Visible && fg == _win.Handle) { _win.Dismiss(); return; } _prev = fg; Window_(null); _win.Popup();
        }
        /// <summary>막대가 아직 준비되지 않았을 때 그 자리에 바로</summary>
        static Placeholder Hold() { var s = Screen.FromPoint(Cursor.Position).WorkingArea; int w = Math.Min(T.Dpi(Looks.B ? 860 : 700), s.Width - T.Dpi(40)); var p = new Placeholder(new Rectangle(s.X + (s.Width - w) / 2, s.Y + s.Height / 5, w, T.Fh(56) + 2), I18n.T("여는 중…")); p.Show(); p.Activate(); p.Update(); Lag.M("held"); return p; }
        void Window_(SearchWindow old) { if (_win == null || _win.IsDisposed) { _win = new SearchWindow(this); if (old != null) { _win.Take(old); _win.Show(); } } }
        /// <summary>숨길 때: 전에 쓰던 창으로 돌려줌</summary>
        public void GiveBack() { if (_prev != IntPtr.Zero && IsWindow(_prev)) SetForegroundWindow(_prev); _prev = IntPtr.Zero; Hub.I?.Seen(Main?.Visible == true && Main.Page == "search" || _win?.Visible == true); Trim(); }
        /// <summary>모양을 바꿈: 보이는 막대는 친 글 그대로 새 모양으로, 찾기 창은 다시 만듦</summary>
        void NewLook() { WarmSoon(); if (_bar != null) { var o = _bar; bool v = o.Visible; string q = o.Said; _bar = null; if (v) { _bar = new QuickBar(this); _bar.Popup(); _bar.Said = q; _bar.ToEnd(); } o.Dispose(); } if (_win != null) { var o = _win; bool w = o.Visible; _win = null; if (w) Window_(o); o.Real = true; o.Close(); o.Dispose(); } if (Main != null && !Main.IsDisposed && Main.Page == "search") Main.RefreshPage(); }
        public void OpenSearchWindow() { Hub.Start(); Window_(null); _win.Popup(); }

        /// <summary>숨은 뒤 잠시 지나면 화면용 메모리를 돌려줌 (색인은 그대로)</summary>
        Timer _trim; void Trim() { _trim?.Dispose(); _trim = new Timer { Interval = 4000 }; _trim.Tick += (s, e) => { _trim.Dispose(); _trim = null; if (Main?.Visible == true || _win?.Visible == true || _bar?.Visible == true) return; _win?.View.Sleep(); MapNow.Find.Search.Forget(); System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce; GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }; _trim.Start(); }

        // ── 알림 영역 ──
        void Tray(bool on)
        {
            if (_tray == null) { if (!on || App.Test.Length > 0 && Environment.GetEnvironmentVariable("SWIFT_TRAY") == null) return; Icon ic = null; try { ic = Icon.ExtractAssociatedIcon(Kit.ExePath); } catch { } _tray = new NotifyIcon { Icon = ic, Text = "SwiftHaul", Visible = true }; NoFlicker.KeepTrayIcon(_tray); _tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) Open(null); }; TrayMenu(); }
            _tray.Visible = on;
        }
        void TrayMenu()
        {
            var m = new ContextMenuStrip { Renderer = new TMenuRenderer() }; foreach (var x in Modes.All) { var mm = x; m.Items.Add(x.Name, null, (s, e) => Open(mm)); } m.Items.Add(new ToolStripSeparator()); m.Items.Add(I18n.T("찾기 막대"), null, (s, e) => HotPressed("bar")); m.Items.Add(I18n.T("이름 여러 개 바꾸기…"), null, (s, e) => RenameWindow.Open(null)); m.Items.Add(I18n.T("설정"), null, (s, e) => Open(null).ShowPage("settings")); if (Takeover.Pref) m.Items.Add(new ToolStripMenuItem(I18n.T("탐색기 창 넘겨받기 쉬기"), null, (s, e) => { Takeover.Paused = !Takeover.Paused; ((ToolStripMenuItem)s).Checked = Takeover.Paused; }) { Checked = Takeover.Paused }); m.Items.Add(new ToolStripSeparator()); m.Items.Add(I18n.T("끝내기"), null, (s, e) => Exit()); _tray.ContextMenuStrip = m;
        }
        void TrayText() { if (_tray == null) return; var s = "SwiftHaul" + (HotFailed ? "\n" + I18n.F("{0} 을(를) 쓸 수 없음", Hotkey.Key) : HotOn.Length > 0 ? "\n" + I18n.F("{0} = 찾기", HotOn) : "") + (ExHotOn.Length > 0 ? "\n" + ExHotOn + " = " + Modes.Explorer.Name : ""); _tray.Text = s.Length > 63 ? s.Substring(0, 63) : s; }

        /// <summary>완전히 끝내기</summary>
        public void Exit()
        {
            _exit = true; if (Main != null && !Main.IsDisposed) { Main.Close(); if (Main != null && !Main.IsDisposed) { _exit = false; return; } return; }
            if (Updater.Pending != null && Updater.AutoInstall) Updater.ApplyPending(false); Close();
        }
        bool _shut; void Shut() { if (_shut) return; _shut = true; try { ExStore.Flush(); WarmStop(); _hot?.Clear(); _hotx?.Clear(); if (_evh != IntPtr.Zero) UnhookWinEvent(_evh); _tray?.Dispose(); _tray = null; Hub.I?.Stop(); RunLog.Save(); } catch (Exception ex) { Kit.Log("끝내기: " + ex.Message); } }
        protected override void OnFormClosed(FormClosedEventArgs e) { Shut(); base.OnFormClosed(e); }
    }
}
