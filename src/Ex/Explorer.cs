// SwiftExplorer: 보통 탐색기처럼 보이는 창. 목록 · 엔진 · 되돌리기 · 명령은 SwiftCommand 의 것(Fm · Pane · Cmds)을 그대로 쓰고, 여기는 탭 · 나누기 · 창만 맡음
//   ExTab = 탭 하나 = FmState 하나 (보기 한 개, 나누면 두 개) · ExWin = 창 하나의 탭들 · ExStore = 모든 창 (ex.json 에 저장) · Explorer = 화면에 보이는 한 창의 내용
//   ExTab · ExWin · ExStore 의 셈은 그리기 · Windows 에 기대지 않음 (리눅스판이 같은 모양으로 따라올 수 있게)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using NowKit;
using NowKit.UI;

namespace MapNow
{
    /// <summary>탭 하나: 폴더 하나, 나누면 폴더 둘 (저마다 자기 지나온 길)</summary>
    public sealed class ExTab
    {
        public FmState St; public string Name = ""; public int Color; public bool Pin, Picked; public long Used;
        public static ExTab At(string loc) { var s = New(); s.Tabs[0].Add(new FTab { Loc = loc }); s.Tabs[1].Add(new FTab { Loc = loc }); return new ExTab { St = s }; }
        static FmState New() => new FmState { One = true, Dual = false, Places = true };
        public string Loc => St.Tabs[St.Active][0].Loc; public FTab Now => St.Tabs[St.Active][0];
        public string Title => Name.Length > 0 ? Name : St.Dual ? Vfs.Title(St.Tabs[0][0].Loc) + "  |  " + Vfs.Title(St.Tabs[1][0].Loc) : Vfs.Title(Loc);
        public ExTab Clone() { var t = At("pc:"); for (int i = 0; i < 2; i++) { t.St.Tabs[i].Clear(); t.St.Tabs[i].Add(St.Tabs[i][0].Clone()); } t.St.Dual = St.Dual; t.St.Stacked = St.Stacked; t.St.Split = St.Split; t.St.Active = St.Active; t.St.Linked = St.Linked; t.Color = Color; return t; }
        public object Save() => MiniJson.O("name", Name, "color", (double)Color, "pin", Pin, "st", St.Snapshot());
        public static ExTab Read(object o) { var t = At("pc:"); t.St.Read(MiniJson.Get(o, "st")); t.St.One = true; for (int i = 0; i < 2; i++) { t.St.Cur[i] = 0; if (t.St.Tabs[i].Count > 1) t.St.Tabs[i].RemoveRange(1, t.St.Tabs[i].Count - 1); } t.Name = MiniJson.Str(o, "name") ?? ""; t.Color = (int)MiniJson.Num(o, 0, "color"); t.Pin = MiniJson.Bool(o, false, "pin"); return t; }

        /// <summary>이 폴더를 옆(또는 아래)에 나란히. first = 새것이 왼쪽 · 위</summary>
        public void Split(FTab with, bool stacked, bool first)
        {
            var a = Now; var b = with ?? a.Clone(); b.Cache = null; St.Tabs[0].Clear(); St.Tabs[1].Clear(); St.Tabs[0].Add(first ? b : a); St.Tabs[1].Add(first ? a : b); St.Dual = true; St.Stacked = stacked; St.Split = 0.5; St.Active = first ? 0 : 1;
        }
        /// <summary>나눈 것을 다시 하나로 (보던 쪽을 남김). 돌려주는 것 = 닫힌 쪽</summary>
        public FTab Join() { if (!St.Dual) return null; var gone = St.Tabs[1 - St.Active][0]; St.Dual = false; St.Tabs[1 - St.Active].Clear(); St.Tabs[1 - St.Active].Add(Now.Clone()); return gone; }
    }

    /// <summary>창 하나의 탭들. 고정한 탭은 늘 앞쪽</summary>
    public sealed class ExWin
    {
        public readonly List<ExTab> Tabs = new List<ExTab>(); public int Cur; public Rectangle Bounds; public bool Max; static long _tick;
        public ExTab Now => Tabs[Math.Max(0, Math.Min(Tabs.Count - 1, Cur))]; public int Pins => Tabs.Count(t => t.Pin);
        /// <summary>넣을 수 있는 자리: 고정한 것끼리 앞에, 나머지는 그 뒤에</summary>
        public int Fit(int at, bool pin) => pin ? Math.Max(0, Math.Min(Pins, at)) : Math.Max(Pins, Math.Min(Tabs.Count, at));
        public int Insert(ExTab t, int at) { var now = Tabs.Count > 0 ? Now : null; at = Fit(at, t.Pin); Tabs.Insert(at, t); if (now != null) Cur = Tabs.IndexOf(now); return at; }
        public void Select(int i) { if (i < 0 || i >= Tabs.Count) return; Cur = i; Now.Used = ++_tick; }
        /// <summary>빼기. 보던 탭이면 마지막에 보던 탭으로</summary>
        public void Remove(ExTab t) { int i = Tabs.IndexOf(t); if (i < 0) return; var now = Now; Tabs.RemoveAt(i); if (Tabs.Count == 0) { Cur = 0; return; } Cur = now != t ? Tabs.IndexOf(now) : Tabs.IndexOf(Tabs.OrderByDescending(x => x.Used).ThenBy(x => Math.Abs(Tabs.IndexOf(x) - i)).First()); }
        /// <summary>옮기기: 넣은 뒤의 자리를 돌려줌 (고정 · 보통의 경계는 넘지 않음)</summary>
        public int Move(ExTab t, int to) { var now = Now; Tabs.Remove(t); to = Fit(to, t.Pin); Tabs.Insert(to, t); Cur = Tabs.IndexOf(now); return to; }
        public void Pin(ExTab t, bool on) { var now = Now; Tabs.Remove(t); t.Pin = on; Tabs.Insert(on ? Pins : Pins, t); Cur = Tabs.IndexOf(now); }
        public object Save() => MiniJson.O("tabs", Tabs.Select(t => t.Save()).ToList(), "cur", (double)Cur, "x", (double)Bounds.X, "y", (double)Bounds.Y, "w", (double)Bounds.Width, "h", (double)Bounds.Height, "max", Max);
        public static ExWin Read(object o) { var w = new ExWin(); foreach (var t in MiniJson.Arr(MiniJson.Get(o, "tabs")) ?? new List<object>()) w.Tabs.Add(ExTab.Read(t)); w.Cur = Math.Max(0, Math.Min(w.Tabs.Count - 1, (int)MiniJson.Num(o, 0, "cur"))); w.Bounds = new Rectangle((int)MiniJson.Num(o, 0, "x"), (int)MiniJson.Num(o, 0, "y"), (int)MiniJson.Num(o, 0, "w"), (int)MiniJson.Num(o, 0, "h")); w.Max = MiniJson.Bool(o, false, "max"); return w; }
    }

    /// <summary>모든 창: 본 창 하나와 떼어 낸 창들. 바뀌면 조금 뒤 한 번 저장</summary>
    static class ExStore
    {
        public static ExWin Main { get; private set; } = new ExWin(); public static readonly List<ExWin> Torn = new List<ExWin>(); /// <summary>화면에 있는 것들 (마지막에 쓴 것이 앞)</summary>
        public static readonly List<Explorer> Live = new List<Explorer>(); public static readonly List<(ExTab t, ExWin w, int at)> Closed = new List<(ExTab, ExWin, int)>(); static bool _loaded; static System.Windows.Forms.Timer _t; static string F => Path.Combine(Kit.DataDir, "ex.json");
        /// <summary>켤 때 앞에 열어 둔 탭들을 다시 열지</summary>
        public static bool Keep { get => Kit.GetBool("ex.restore", true); set => Kit.Set("ex.restore", value); } /// <summary>새 탭이 여는 곳: 비우면 '내 PC', "same" 이면 보던 폴더</summary>
        public static string Home { get => Kit.Get("ex.home", ""); set => Kit.Set("ex.home", string.IsNullOrEmpty(value) ? null : value); } public static string HomeLoc => Home.Length == 0 || Home == "same" ? "pc:" : Home;
        public static void Load()
        {
            if (_loaded) return; _loaded = true; try { if (File.Exists(F)) { var j = MiniJson.Parse(File.ReadAllText(F)); if (Keep) { Main = ExWin.Read(MiniJson.Get(j, "main")); foreach (var o in MiniJson.Arr(MiniJson.Get(j, "torn")) ?? new List<object>()) { var w = ExWin.Read(o); if (w.Tabs.Count > 0) Torn.Add(w); } } else { Main = ExWin.Read(MiniJson.Get(j, "main")); Main.Tabs.RemoveAll(t => !t.Pin); Main.Cur = 0; } } } catch (Exception ex) { Kit.Log("ex.json 읽기 실패: " + ex.Message); Main = new ExWin(); Torn.Clear(); }
            if (Main.Tabs.Count == 0) Main.Tabs.Add(ExTab.At(HomeLoc));
        }
        public static object Snap() => MiniJson.O("main", Main.Save(), "torn", Torn.Select(w => w.Save()).ToList());
        public static void Soon() { if (FmState.Hold || DevShot.On || !_loaded) return; if (_t == null) { _t = new System.Windows.Forms.Timer { Interval = 800 }; _t.Tick += (s, e) => Flush(); } _t.Stop(); _t.Start(); }
        public static void Flush() { _t?.Stop(); if (!_loaded || FmState.Hold || DevShot.On) return; try { File.WriteAllText(F, MiniJson.Write(Snap()), new System.Text.UTF8Encoding(false)); } catch (Exception ex) { Kit.Log("ex.json 쓰기 실패: " + ex.Message); } }
        public static void Shut(ExTab t, ExWin w, int at) { Closed.Add((t, w, at)); if (Closed.Count > 30) Closed.RemoveAt(0); }

        // ── 탭 묶음: 이름 붙여 저장해 두고 함께 열기 ──
        static string S => Path.Combine(Kit.DataDir, "ex-sets.json");
        public static Dictionary<string, object> Sets { get { try { return File.Exists(S) ? MiniJson.Obj(MiniJson.Parse(File.ReadAllText(S))) ?? new Dictionary<string, object>() : new Dictionary<string, object>(); } catch (Exception) { return new Dictionary<string, object>(); } } }
        public static void SaveSet(string name, IEnumerable<ExTab> l) { var d = Sets; if (l == null) d.Remove(name); else d[name] = l.Select(t => t.Save()).ToList(); File.WriteAllText(S, MiniJson.Write(d), new System.Text.UTF8Encoding(false)); }
        public static List<ExTab> ReadSet(string name) => Sets.TryGetValue(name, out var o) ? (MiniJson.Arr(o) ?? new List<object>()).Select(ExTab.Read).ToList() : new List<ExTab>();
    }

    /// <summary>한 창의 내용: 탭 줄(제목 표시줄에 놓임) + 파일 화면</summary>
    public sealed class Explorer : Panel
    {
        public readonly Form Host; public readonly ExWin W; public readonly Fm F; internal readonly TabBar Strip; public ExTab Now => W.Now;
        public Explorer(Form host, ExWin w)
        {
            Host = host; W = w; if (W.Tabs.Count == 0) W.Tabs.Add(ExTab.At(ExStore.HomeLoc)); foreach (var t in W.Tabs) Own(t); Ready(Now); BackColor = T.Cur.Window; Strip = new TabBar(this); F = new Fm(host, this) { Dock = DockStyle.Fill }; Controls.Add(F); ExStore.Live.Insert(0, this);
            EventHandler act = (s, e) => { ExStore.Live.Remove(this); ExStore.Live.Insert(0, this); }; host.Activated += act; Disposed += (s, e) => { host.Activated -= act; ExStore.Live.Remove(this); foreach (var t in W.Tabs) foreach (var l in t.St.Tabs) l[0].Cache = null; if (!Strip.IsDisposed) Strip.Dispose(); };
        }
        public void OnTitle(Action a) => _title = a; Action _title;
        void Own(ExTab t) { t.St.Saver = () => { Strip?.Invalidate(); ExStore.Soon(); }; }
        /// <summary>창 전체에 걸리는 것(왼쪽 칸 · 선반)은 어느 탭이나 같게</summary>
        void Ready(ExTab t) { t.St.One = true; t.St.Places = Kit.GetBool("ex.places", true); t.St.Dock = F?.St.Dock ?? (Kit.GetBool("ex.preview", false) ? 1 : 0); t.St.DockH = F?.St.DockH ?? 220; }
        internal void Kept() { Kit.Set("ex.places", F.St.Places); Kit.Set("ex.preview", F.St.Dock == 1); }
        void Show_() { Ready(Now); W.Select(W.Cur); F.Use(Now.St); Strip.Moved(); _title?.Invoke(); ExStore.Soon(); }
        internal void Titled() { Strip.Invalidate(); _title?.Invoke(); }

        // ── 탭 ──
        public ExTab Add(string loc, bool go = true) { var t = ExTab.At(loc); var n = Now.Now; t.Now.View = n.View; t.Now.Size = n.Size; if (n.Own) { t.Now.View = n.BView; } FolderViews.Apply(t.Now); return Add(t, W.Tabs.IndexOf(Now) + 1, go); }
        public ExTab Add(ExTab t, int at, bool go = true) { Own(t); at = W.Insert(t, at); if (go) { F.Leave(); W.Select(at); Show_(); F.Act.Grid.Focus(); } else { Strip.Moved(); ExStore.Soon(); } return t; }
        public void NewTab() => Add(ExStore.Home == "same" ? Now.Loc : ExStore.HomeLoc);
        public void Select(int i, bool focus = true) { if (i < 0 || i >= W.Tabs.Count) return; if (i != W.Cur) { F.Leave(); W.Select(i); Show_(); } if (focus) F.Act.Grid.Focus(); }
        public void Step(int d) => Select((W.Cur + d + W.Tabs.Count) % W.Tabs.Count);
        /// <summary>닫기 (고정한 것은 all 이 아니면 남김). 마지막 탭을 닫으면: 떼어 낸 창은 창을 닫고, 본 창은 첫 화면으로</summary>
        public void Close(IEnumerable<ExTab> l, bool pinned = false)
        {
            var go = l.Where(t => pinned || !t.Pin).ToList(); if (go.Count == 0) return; bool now = go.Contains(Now); if (now) F.Leave(); foreach (var t in go) { ExStore.Shut(t, W, W.Tabs.IndexOf(t)); foreach (var x in t.St.Tabs) x[0].Cache = null; W.Remove(t); }
            if (W.Tabs.Count == 0) { if (Host is ExWindow) { BeginInvoke(new Action(Host.Close)); W.Tabs.Add(ExTab.At(ExStore.HomeLoc)); return; } var h = ExTab.At(ExStore.HomeLoc); Own(h); W.Tabs.Add(h); W.Cur = 0; now = true; } if (now) Show_(); else { Strip.Moved(); ExStore.Soon(); }
        }
        public void Reopen() { if (ExStore.Closed.Count == 0) return; var (t, w, at) = ExStore.Closed[ExStore.Closed.Count - 1]; ExStore.Closed.RemoveAt(ExStore.Closed.Count - 1); t.Picked = false; Add(t, w == W ? at : W.Tabs.Count); }
        public List<ExTab> Picked { get { var l = W.Tabs.Where(t => t.Picked).ToList(); return l; } } public void Unpick() { foreach (var t in W.Tabs) t.Picked = false; Strip.Invalidate(); }

        // ── 떼기 · 붙이기 · 나누기 ──
        /// <summary>이 창에서 빼기만 함 (다른 창으로 옮길 때). 마지막 탭이면 창은 닫히거나 첫 화면으로</summary>
        internal void Take(ExTab t) { bool now = t == Now; if (now) F.Leave(); foreach (var x in t.St.Tabs) x[0].Cache = null; W.Remove(t); t.Picked = false; if (W.Tabs.Count == 0) { if (Host is ExWindow) { W.Tabs.Add(ExTab.At("pc:")); ExStore.Torn.Remove(W); BeginInvoke(new Action(Host.Close)); return; } var h = ExTab.At(ExStore.HomeLoc); Own(h); W.Tabs.Add(h); W.Cur = 0; now = true; } if (now) Show_(); else Strip.Moved(); ExStore.Soon(); }
        /// <summary>탭을 새 창으로</summary>
        public ExWindow Tear(IList<ExTab> l, Point at)
        {
            if (l.Count == 0 || l.Count == W.Tabs.Count && Host is ExWindow) { if (l.Count > 0) Host.Location = at; return null; } var w = new ExWin(); var sz = Host.WindowState == FormWindowState.Normal ? Host.Size : Host.RestoreBounds.Size; foreach (var t in l) { Take(t); w.Tabs.Add(t); } w.Bounds = new Rectangle(at, sz); ExStore.Torn.Add(w); var f = new ExWindow(w); f.Show(); f.Activate(); ExStore.Soon(); return f;
        }
        /// <summary>다른 창(또는 이 창)의 탭을 이 자리에</summary>
        public void Dock_(Explorer from, ExTab t, int at) { if (from == this) { W.Move(t, at); Strip.Moved(); ExStore.Soon(); return; } from.Take(t); Add(t, at); Host.Activate(); }
        /// <summary>탭을 지금 보는 탭의 가장자리에 놓음 = 나란히 나눔</summary>
        public void Beside(Explorer from, ExTab t, bool stacked, bool first)
        {
            var with = t.Now.Clone(); var on = Now; if (on == t) { var o = W.Tabs.Where(x => x != t).OrderByDescending(x => x.Used).FirstOrDefault(); if (o == null) { Split(stacked, first, null); return; } on = o; } from.Take(t); if (Now != on) Select(W.Tabs.IndexOf(on)); Split(stacked, first, with); Host.Activate();
        }
        public void Split(bool stacked, bool first = false, FTab with = null) { F.Leave(); if (Now.St.Dual) { if (with == null) { Now.St.Stacked = stacked; Show_(); return; } Now.Join(); } Now.Split(with, stacked, first); Show_(); F.Act.Grid.Focus(); }
        public void Join() { if (!Now.St.Dual) return; F.Leave(); Now.Join(); Show_(); F.Act.Grid.Focus(); }
        /// <summary>목록 위의 이 자리가 어느 가장자리인지 (화면 좌표). 가운데면 null</summary>
        internal (Rectangle r, bool stacked, bool first)? Edge(Point p)
        {
            var a = F.ViewArea; var r = F.RectangleToScreen(a); if (!r.Contains(p)) return null; double x = (double)(p.X - r.X) / r.Width, y = (double)(p.Y - r.Y) / r.Height; if (x < 0.22) return (new Rectangle(r.X, r.Y, r.Width / 2, r.Height), false, true); if (x > 0.78) return (new Rectangle(r.X + r.Width / 2, r.Y, r.Width - r.Width / 2, r.Height), false, false); if (y < 0.22) return (new Rectangle(r.X, r.Y, r.Width, r.Height / 2), true, true); if (y > 0.78) return (new Rectangle(r.X, r.Y + r.Height / 2, r.Width, r.Height - r.Height / 2), true, false); return null;
        }

        // ── 명령 · 단축키: 탐색기와 같은 것이 먼저, 나머지는 SwiftCommand 의 것 ──
        static readonly Dictionary<Keys, string> Map = new Dictionary<Keys, string>
        {
            [Keys.Control | Keys.T] = "tab.new", [Keys.Control | Keys.W] = "tab.close", [Keys.Control | Keys.F4] = "tab.close", [Keys.Control | Keys.Shift | Keys.T] = "tab.reopen", [Keys.Control | Keys.Tab] = "tab.next", [Keys.Control | Keys.Shift | Keys.Tab] = "tab.prev", [Keys.Control | Keys.PageDown] = "tab.next", [Keys.Control | Keys.PageUp] = "tab.prev", [Keys.Control | Keys.N] = "ex.newwin", [Keys.Control | Keys.Shift | Keys.K] = "tab.dup",
            [Keys.Control | Keys.Shift | Keys.N] = "file.mkdir", [Keys.Control | Keys.L] = "nav.goto", [Keys.Alt | Keys.D] = "nav.goto", [Keys.F4] = "nav.goto", [Keys.Control | Keys.F] = "ex.search", [Keys.Control | Keys.E] = "ex.search", [Keys.F3] = "ex.search", [Keys.F5] = "nav.refresh", [Keys.Control | Keys.R] = "nav.refresh", [Keys.Alt | Keys.P] = "view.preview", [Keys.Alt | Keys.Up] = "nav.up", [Keys.Back] = "nav.back", [Keys.BrowserBack] = "nav.back", [Keys.BrowserForward] = "nav.forward", [Keys.Control | Keys.D] = "file.delete", [Keys.F11] = "ex.full",
            [Keys.Control | Keys.Shift | Keys.D1] = "ex.v1", [Keys.Control | Keys.Shift | Keys.D2] = "ex.v2", [Keys.Control | Keys.Shift | Keys.D3] = "ex.v3", [Keys.Control | Keys.Shift | Keys.D4] = "ex.v4", [Keys.Control | Keys.Shift | Keys.D5] = "view.brief", [Keys.Control | Keys.Shift | Keys.D6] = "view.details", [Keys.Control | Keys.Shift | Keys.D7] = "ex.v7", [Keys.Control | Keys.Shift | Keys.D8] = "ex.v8",
            [Keys.Control | Keys.Oem5] = "ex.split", [Keys.Control | Keys.Shift | Keys.Oem5] = "ex.splitdown", [Keys.F6] = "ex.other", [Keys.Control | Keys.F5] = "ex.tocopy", [Keys.Control | Keys.F6] = "ex.tomove", [Keys.F8] = "", [Keys.F7] = "", [Keys.F9] = "", [Keys.Control | Keys.U] = "", [Keys.Control | Keys.Up] = "nav.newtab", [Keys.Control | Keys.Enter] = "nav.newtab", [Keys.Control | Keys.Shift | Keys.Enter] = "ex.runadmin",
        };
        static readonly Dictionary<string, string> Texts = Map.Where(x => x.Value.Length > 0).GroupBy(x => x.Value).ToDictionary(g => g.Key, g => Cmds.Pretty(Cmds.Text(g.First().Key)).Replace("Oem5", "\\")); static readonly HashSet<string> Freed = new HashSet<string>(Map.Keys.Select(k => Cmds.ByKey(k)).Where(x => x != null));
        /// <summary>메뉴에 보일 단축키: 여기서 다른 일을 하는 키는 보이지 않음</summary>
        public static string KeyOf(string id) { if (id == "file.runadmin") id = "ex.runadmin"; return Texts.TryGetValue(id, out var k) ? k : Freed.Contains(id) ? "" : Cmds.KeyText(id); }
        public bool Key(Keys k)
        {
            Control c = Host.ActiveControl; while (c is ContainerControl cc && cc.ActiveControl != null) c = cc.ActiveControl; bool text = c is TextBoxBase; if ((k & Keys.Modifiers) == Keys.Control && (k & Keys.KeyCode) >= Keys.D1 && (k & Keys.KeyCode) <= Keys.D9) { int n = (k & Keys.KeyCode) - Keys.D1; Select(n == 8 ? W.Tabs.Count - 1 : n); return true; }
            if (Map.TryGetValue(k, out var id)) { if (text && (k == Keys.Back || k == (Keys.Control | Keys.D) || c.Parent is FileGrid && (k & Keys.KeyCode) < Keys.F1)) return false; if (id.Length > 0) F.Run(id); return true; } return F.Key(k);
        }
        /// <summary>탭 · 창에 관한 명령은 여기서. 맡지 않는 것이면 false</summary>
        public bool Do(string id)
        {
            switch (id)
            {
                case "tab.new": NewTab(); return true; case "tab.dup": Add(Now.Clone(), W.Cur + 1); return true; case "tab.close": Close(Picked.Count > 1 ? Picked : new List<ExTab> { Now }, Picked.Count <= 1); return true; case "tab.reopen": Reopen(); return true; case "tab.closeothers": Close(W.Tabs.Where(t => t != Now).ToList()); return true; case "tab.next": Step(1); return true; case "tab.prev": Step(-1); return true;
                case "tab.lock": W.Pin(Now, !Now.Pin); Strip.Moved(); ExStore.Soon(); return true; case "tab.save": SaveSet(Picked.Count > 1 ? Picked : W.Tabs); return true; case "tab.load": Strip.SetMenu(new Point(0, Strip.Height)); return true; case "tab.other": Tear(new[] { Now }, Offset()); return true;
                case "pane.dual": if (Now.St.Dual) Join(); else Split(false); return true; case "pane.stack": Split(!Now.St.Stacked); return true; case "pane.one": return true; case "pane.swap": if (Now.St.Dual) { F.Leave(); var s = Now.St; var a = s.Tabs[0][0]; s.Tabs[0][0] = s.Tabs[1][0]; s.Tabs[1][0] = a; Show_(); } return true;
                case "ex.split": if (Now.St.Dual && !Now.St.Stacked) Join(); else Split(false); return true; case "ex.splitdown": if (Now.St.Dual && Now.St.Stacked) Join(); else Split(true); return true;
                case "ex.newwin": MapNow.Host.Cur?.NewWindow(Now.Loc); return true;
                case "ex.full": Host.WindowState = Host.WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; return true;
                case "ex.runadmin":
                {
                    var v = F.Act.Grid.Current;
                    if (v != null && !v.Up && !v.Dir) { if (Vfs.KindOf(v.Path) == Place.Local) Fm.StartAdmin(v.Path); else F.Fetched(v, p => Fm.StartAdmin(p)); return true; }
                    var td = v != null && !v.Up && v.Dir && Vfs.KindOf(v.Path) == Place.Local ? v.Path : Fm.HereDir(F);
                    if (td != null) Fm.OpenTerm("ps", td, true);
                    return true;
                }
            }
            return false;
        }
        Point Offset() { var b = Host.WindowState == FormWindowState.Normal ? Host.Bounds : Host.RestoreBounds; return new Point(b.X + T.Dpi(36), b.Y + T.Dpi(36)); }
        public void SaveSet(IEnumerable<ExTab> l) { var n = Dialogs.Input(Host, I18n.F("탭 {0}개를 이름 붙여 저장합니다. 나중에 함께 열 수 있습니다.", l.Count()), DateTime.Now.ToString("yyyy-MM-dd"), "탭 묶음 저장"); if (string.IsNullOrWhiteSpace(n)) return; ExStore.SaveSet(n.Trim(), l); }
        public void OpenSet(string name) { var l = ExStore.ReadSet(name); if (l.Count == 0) return; F.Leave(); int at = W.Tabs.Count; foreach (var t in l) { t.Pin = false; Own(t); W.Insert(t, W.Tabs.Count); } W.Select(Math.Min(at, W.Tabs.Count - 1)); Show_(); }
    }

    /// <summary>떼어 낸 탭 · 새 창</summary>
    public sealed class ExWindow : ThemedForm
    {
        public readonly Explorer X; public static readonly List<ExWindow> All = new List<ExWindow>(); public bool Swap; readonly TitleIcon _ic;
        public ExWindow(ExWin w)
        {
            T.DpiScale = T.FormScale(this); Text = Modes.Explorer.Name; try { Icon = Modes.IconOf(Modes.Explorer) ?? Icon.ExtractAssociatedIcon(Kit.ExePath); } catch { } KeyPreview = true; AllowDrop = true; MinimumSize = new Size(T.Dpi(420), T.Dpi(320)); StartPosition = FormStartPosition.Manual; var b = w.Bounds; if (b.Width < 200 || !Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(Rectangle.Inflate(b, -40, -20)))) { var wa = Screen.FromPoint(Cursor.Position).WorkingArea; b = new Rectangle(wa.X + 60, wa.Y + 60, Math.Min(T.Dpi(1100), wa.Width - 120), Math.Min(T.Dpi(720), wa.Height - 120)); } Bounds = b; if (w.Max) WindowState = FormWindowState.Maximized;
            X = new Explorer(this, w) { Dock = DockStyle.Fill }; Controls.Add(X); _ic = null; Controls.Add(X.Strip); X.Strip.BringToFront(); X.OnTitle(() => { Text = X.Now.Title + " — " + Modes.Explorer.Name + MainForm.AdminTag; }); Text = X.Now.Title + " — " + Modes.Explorer.Name + MainForm.AdminTag; Place(); All.Add(this); HandleCreated += (s, e) => Modes.Identify(this, Modes.Explorer);
        }
        sealed class TitleIcon { }
        void Place() { if (X?.Strip == null) return; int x = T.Dpi(36); X.Strip.SetBounds(x, 0, Math.Max(T.Dpi(80), ClientSize.Width - T.Dpi(142) - x), TitleH - 1); }
        void Keep() { if (X == null) return; X.W.Max = WindowState == FormWindowState.Maximized; var b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds; if (b.Width > 200) X.W.Bounds = b; }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Place(); Keep(); } protected override void OnMove(EventArgs e) { base.OnMove(e); Keep(); }
        protected override void OnFormClosed(FormClosedEventArgs e) { All.Remove(this); if (!Swap && e.CloseReason == CloseReason.UserClosing) { foreach (var t in X.W.Tabs) if (ExStore.Torn.Contains(X.W)) ExStore.Shut(t, X.W, 0); ExStore.Torn.Remove(X.W); } ExStore.Flush(); base.OnFormClosed(e); MapNow.Host.Cur?.WindowGone(); }
        protected override bool ProcessCmdKey(ref Message m, Keys k) { if ((k & Keys.Modifiers) == Keys.Alt && (k & Keys.KeyCode) >= Keys.D1 && (k & Keys.KeyCode) <= Keys.D4) { MapNow.Host.Cur?.Open(Modes.All[(k & Keys.KeyCode) - Keys.D1]); return true; } if (X.Key(k)) return true; return base.ProcessCmdKey(ref m, k); }
        protected override bool HandlesDpi => true; protected override void OnMonitorDpi(int dpi, bool atOpen) { float ms = dpi / (float)T.SystemDpi; if (Math.Abs(ms - T.MonScale) < 0.01f) return; T.MonScale = ms; Kit.RequestRebuild(); }
    }
}
