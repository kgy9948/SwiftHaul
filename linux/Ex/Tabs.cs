// SwiftExplorer 의 탭 · 창 · 저장 (그리기 없음). 규칙은 Windows 판 src/Ex/Explorer.cs 와 같음: 고정한 탭은 늘 앞, 닫으면 마지막에 보던 탭으로
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using NowKit;

namespace MapNow
{
    public enum GridView { Huge, Large, Medium, Small, List, Details, Tiles, Content }

    /// <summary>폴더 하나를 보는 모습 + 지나온 길</summary>
    public sealed class FTab
    {
        public string Loc = "", SortBy = "name", Cursor; public bool Desc; public GridView View = GridView.Details; public readonly List<string> Hist = new(); public int Pos = -1; /// <summary>잠깐 떠난 탭의 줄들: 돌아오면 바로 보이고 뒤에서 다시 읽음</summary>
        internal List<Entry> Cache; internal double Scroll;
        public void Visit(string loc) { if (Pos >= 0 && Pos < Hist.Count && Hist[Pos] == loc) return; if (Pos + 1 < Hist.Count) Hist.RemoveRange(Pos + 1, Hist.Count - Pos - 1); Hist.Add(loc); if (Hist.Count > 100) Hist.RemoveAt(0); Pos = Hist.Count - 1; }
        public bool CanBack => Pos > 0; public bool CanForward => Pos + 1 < Hist.Count;
        public object Save() => MiniJson.O("loc", Loc, "sort", SortBy, "desc", Desc, "view", View.ToString());
        public static FTab Read(object o) { var t = new FTab { Loc = MiniJson.Str(o, "loc") is { Length: > 0 } l ? l : ExStore.HomeLoc, SortBy = MiniJson.Str(o, "sort") ?? "name", Desc = MiniJson.Bool(o, false, "desc") }; if (Enum.TryParse(MiniJson.Str(o, "view") ?? "", out GridView v)) t.View = v; return t; }
        public FTab Clone() { var t = new FTab { Loc = Loc, SortBy = SortBy, Desc = Desc, View = View, Cursor = Cursor, Pos = Pos }; t.Hist.AddRange(Hist); return t; }
        public static string Name(string loc) => loc == Pane_.Trash ? I18n.T("휴지통") : loc == "/" ? I18n.T("컴퓨터") : loc == Kit.Home ? I18n.T("홈") : Path.GetFileName(loc) is { Length: > 0 } n ? n : loc;
    }
    public static class Pane_ { public const string Trash = "trash:"; }

    /// <summary>탭 하나: 폴더 하나, 나누면 폴더 둘 (저마다 자기 지나온 길)</summary>
    public sealed class ExTab
    {
        public readonly FTab[] Side = new FTab[2]; public bool Dual, Stacked, Pin, Picked; public double Split_ = 0.5; public int Active, Color; public string Name = ""; public long Used;
        public static ExTab At(string loc) => new() { Side = { [0] = new FTab { Loc = loc }, [1] = new FTab { Loc = loc } } };
        public FTab Now => Side[Active]; public string Loc => Now.Loc; public string Title => Name.Length > 0 ? Name : Dual ? FTab.Name(Side[0].Loc) + "  |  " + FTab.Name(Side[1].Loc) : FTab.Name(Loc);
        public ExTab Clone() { var t = At(""); for (int i = 0; i < 2; i++) t.Side[i] = Side[i].Clone(); t.Dual = Dual; t.Stacked = Stacked; t.Split_ = Split_; t.Active = Active; t.Color = Color; return t; }
        public object Save() => MiniJson.O("name", Name, "color", (double)Color, "pin", Pin, "dual", Dual, "stacked", Stacked, "split", Split_, "active", (double)Active, "a", Side[0].Save(), "b", Side[1].Save());
        public static ExTab Read(object o) { var t = At(""); t.Side[0] = FTab.Read(MiniJson.Get(o, "a")); t.Side[1] = FTab.Read(MiniJson.Get(o, "b")); t.Name = MiniJson.Str(o, "name") ?? ""; t.Color = Math.Clamp((int)MiniJson.Num(o, 0, "color"), 0, 7); t.Pin = MiniJson.Bool(o, false, "pin"); t.Dual = MiniJson.Bool(o, false, "dual"); t.Stacked = MiniJson.Bool(o, false, "stacked"); t.Split_ = Math.Clamp(MiniJson.Num(o, 0.5, "split"), 0.1, 0.9); t.Active = MiniJson.Num(o, 0, "active") == 1 && t.Dual ? 1 : 0; return t; }
        /// <summary>이 폴더를 옆(또는 아래)에 나란히. first = 새것이 왼쪽 · 위</summary>
        public void Split(FTab with, bool stacked, bool first) { var a = Now; var b = with ?? a.Clone(); Side[0] = first ? b : a; Side[1] = first ? a : b; Dual = true; Stacked = stacked; Split_ = 0.5; Active = first ? 0 : 1; }
        /// <summary>나눈 것을 다시 하나로 (보던 쪽을 남김). 돌려주는 것 = 닫힌 쪽</summary>
        public FTab Join() { if (!Dual) return null; var gone = Side[1 - Active]; var stay = Now; Dual = false; Side[0] = stay; Side[1] = stay.Clone(); Active = 0; return gone; }
    }

    /// <summary>창 하나의 탭들</summary>
    public sealed class ExWin
    {
        public readonly List<ExTab> Tabs = new(); public int Cur, X, Y; public double Width, Height; public bool Max; static long _tick;
        public ExTab Now => Tabs[Math.Clamp(Cur, 0, Tabs.Count - 1)]; public int Pins => Tabs.Count(t => t.Pin);
        public int Fit(int at, bool pin) => pin ? Math.Clamp(at, 0, Pins) : Math.Clamp(at, Pins, Tabs.Count);
        public int Insert(ExTab t, int at) { var now = Tabs.Count > 0 ? Now : null; at = Fit(at, t.Pin); Tabs.Insert(at, t); if (now != null) Cur = Tabs.IndexOf(now); return at; }
        public void Select(int i) { if (i < 0 || i >= Tabs.Count) return; Cur = i; Now.Used = ++_tick; }
        /// <summary>빼기. 보던 탭이면 마지막에 보던 탭으로</summary>
        public void Remove(ExTab t) { int i = Tabs.IndexOf(t); if (i < 0) return; var now = Now; Tabs.RemoveAt(i); if (Tabs.Count == 0) { Cur = 0; return; } Cur = now != t ? Tabs.IndexOf(now) : Tabs.IndexOf(Tabs.OrderByDescending(x => x.Used).ThenBy(x => Math.Abs(Tabs.IndexOf(x) - i)).First()); }
        public int Move(ExTab t, int to) { var now = Now; Tabs.Remove(t); to = Fit(to, t.Pin); Tabs.Insert(to, t); Cur = Tabs.IndexOf(now); return to; }
        public void Pin(ExTab t, bool on) { var now = Now; Tabs.Remove(t); t.Pin = on; Tabs.Insert(on ? Tabs.Count(x => x.Pin) : Pins, t); Cur = Tabs.IndexOf(now); }
        public object Save() => MiniJson.O("tabs", Tabs.Select(t => t.Save()).ToList(), "cur", (double)Cur, "x", (double)X, "y", (double)Y, "w", Width, "h", Height, "max", Max);
        public static ExWin Read(object o) { var w = new ExWin(); foreach (var t in MiniJson.Arr(MiniJson.Get(o, "tabs")) ?? new List<object>()) w.Tabs.Add(ExTab.Read(t)); w.Cur = Math.Max(0, Math.Min(w.Tabs.Count - 1, (int)MiniJson.Num(o, 0, "cur"))); w.X = (int)MiniJson.Num(o, 0, "x"); w.Y = (int)MiniJson.Num(o, 0, "y"); w.Width = MiniJson.Num(o, 0, "w"); w.Height = MiniJson.Num(o, 0, "h"); w.Max = MiniJson.Bool(o, false, "max"); return w; }
    }

    /// <summary>모든 창의 탭: 본 창 하나와 떼어 낸 창들. 바뀌면 조금 뒤 한 번 저장</summary>
    public static class ExStore
    {
        public static ExWin Main { get; private set; } = new(); public static readonly List<ExWin> Torn = new(); public static readonly List<(ExTab t, ExWin w, int at)> Closed = new(); static bool _loaded; static Timer _t; static readonly object _k = new(); static string F(string n) => Path.Combine(Kit.DataDir, n); public static bool Hold;
        public static bool Keep { get => Kit.GetBool("ex.restore", true); set => Kit.Set("ex.restore", value); } /// <summary>새 탭이 여는 곳: 비우면 홈, "same" 이면 보던 폴더</summary>
        public static string Home { get => Kit.Get("ex.home", ""); set => Kit.Set("ex.home", string.IsNullOrEmpty(value) ? null : value); } public static string HomeLoc => Home.Length == 0 || Home == "same" ? Kit.Home : Home;
        static void Write(string n, object o) { string t = F(n) + ".part"; File.WriteAllText(t, MiniJson.Write(o)); File.Move(t, F(n), true); }
        public static void Load()
        {
            if (_loaded) return; _loaded = true; try { if (File.Exists(F("ex.json"))) { var j = MiniJson.Parse(File.ReadAllText(F("ex.json"))); Main = ExWin.Read(MiniJson.Get(j, "main")); if (Keep) { foreach (var o in MiniJson.Arr(MiniJson.Get(j, "torn")) ?? new List<object>()) { var w = ExWin.Read(o); if (w.Tabs.Count > 0) Torn.Add(w); } } else { Main.Tabs.RemoveAll(t => !t.Pin); Main.Cur = 0; } } } catch (Exception ex) { Kit.Log("ex.json 읽기 실패: " + ex.Message); Main = new ExWin(); Torn.Clear(); }
            if (Main.Tabs.Count == 0) Main.Tabs.Add(ExTab.At(HomeLoc));
        }
        public static object Snap() => MiniJson.O("main", Main.Save(), "torn", Torn.Select(w => w.Save()).ToList());
        /// <summary>UI 스레드에서만: 담는 것은 지금, 쓰는 것은 0.8초 뒤 뒤에서</summary>
        public static void Soon() { if (Hold || !_loaded) return; var o = Snap(); lock (_k) { _next = o; _t ??= new Timer(_ => Flush()); _t.Change(800, Timeout.Infinite); } } static object _next;
        public static void Flush() { object o; lock (_k) { o = _next; _next = null; if (o == null) return; try { Write("ex.json", o); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Kit.Log("ex.json 쓰기 실패: " + ex.Message); } } }
        public static void Shut(ExTab t, ExWin w, int at) { Closed.Add((t, w, at)); if (Closed.Count > 30) Closed.RemoveAt(0); }

        public static Dictionary<string, object> Sets { get { try { return File.Exists(F("ex-sets.json")) ? MiniJson.Obj(MiniJson.Parse(File.ReadAllText(F("ex-sets.json")))) ?? new() : new(); } catch (Exception) { return new(); } } }
        public static void SaveSet(string name, IEnumerable<ExTab> l) { var d = Sets; if (l == null) d.Remove(name); else d[name] = l.Select(t => t.Save()).ToList(); Write("ex-sets.json", d); }
        public static List<ExTab> ReadSet(string name) => Sets.TryGetValue(name, out var o) ? (MiniJson.Arr(o) ?? new List<object>()).Select(ExTab.Read).ToList() : new();

        // ── 폴더마다 기억하는 보기 (500개까지, 오래된 것부터 버림) ──
        static List<(string p, string v)> _views; static List<(string p, string v)> Views { get { if (_views != null) return _views; _views = new(); try { if (File.Exists(F("ex-views.txt"))) foreach (var s in File.ReadLines(F("ex-views.txt"))) { int i = s.IndexOf('\t'); if (i > 0) _views.Add((s.Substring(i + 1), s.Substring(0, i))); } } catch (IOException) { } return _views; } }
        public static void Remember(FTab t) { Views.RemoveAll(x => x.p == t.Loc); if (t.Loc.IndexOf('\n') >= 0) return; Views.Add((t.Loc, t.View + "," + t.SortBy + "," + (t.Desc ? "1" : "0"))); if (Views.Count > 500) Views.RemoveAt(0); if (!Hold) try { File.WriteAllLines(F("ex-views.txt"), Views.Select(x => x.v + "\t" + x.p)); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } }
        public static void Apply(FTab t) { var a = Views.FirstOrDefault(x => x.p == t.Loc).v?.Split(','); if (a?.Length != 3) { t.SortBy = t.Loc == Pane_.Trash ? "date" : "name"; t.Desc = t.Loc == Pane_.Trash; t.View = GridView.Details; return; } if (Enum.TryParse(a[0], out GridView v)) t.View = v; t.SortBy = a[1]; t.Desc = a[2] == "1"; }
    }
}
