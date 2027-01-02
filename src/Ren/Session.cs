// 이름 바꾸기 창의 속 (화면 없음, 리눅스판과 같은 파일): 담은 것 · 단계 · 순서와 그 되돌리기, 미리보기 셈, 저장해 둔 단계, 바뀐 글자 찾기
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using NowKit;

namespace MapNow.Ren
{
    public sealed class Session
    {
        public List<Item> Items = new List<Item>(); public List<Step> Steps = new List<Step>(); /// <summary>고치는 중인 단계 (-1 = 없음)</summary>
        public int At = -1; /// <summary>name · time · size · ext · hand(직접)</summary>
        public string Sort = "name"; public bool Desc; /// <summary>0 이름만 · 1 다른 폴더로 옮기며 · 2 새 이름으로 복사</summary>
        public int Mode; public string Dest = ""; /// <summary>겹치면 (2) 를 붙임</summary>
        public bool Twins; public int Changes, Bads; public Func<string, HashSet<string>> There = Runner.There();

        // ── 창 안의 되돌리기 ──
        sealed class Snap { public Item[] Items; public List<Step> Steps; public int At; public string Sort; public bool Desc; }
        readonly List<Snap> _u = new List<Snap>(), _r = new List<Snap>(); string _why; DateTime _when; public bool CanUndo => _u.Count > 0; public bool CanRedo => _r.Count > 0;
        Snap Now() => new Snap { Items = Items.ToArray(), Steps = Steps.Select(s => s.Clone()).ToList(), At = At, Sort = Sort, Desc = Desc };
        void Mark(string why = null) { if (why != null && why == _why && (DateTime.UtcNow - _when).TotalSeconds < 1.5) { _when = DateTime.UtcNow; return; } _why = why; _when = DateTime.UtcNow; _u.Add(Now()); if (_u.Count > 60) _u.RemoveAt(0); _r.Clear(); }
        void To(Snap s) { Items = s.Items.ToList(); Steps = s.Steps; At = Math.Min(s.At, Steps.Count - 1); Sort = s.Sort; Desc = s.Desc; _why = null; }
        public bool Undo() { if (_u.Count == 0) return false; _r.Add(Now()); var s = _u[_u.Count - 1]; _u.RemoveAt(_u.Count - 1); To(s); return true; } public bool Redo() { if (_r.Count == 0) return false; _u.Add(Now()); var s = _r[_r.Count - 1]; _r.RemoveAt(_r.Count - 1); To(s); return true; }
        void Fresh() { _u.Clear(); _r.Clear(); _why = null; }

        // ── 단계 ──
        public Step Add(string kind) { Mark(); var s = new Step(kind); if (kind == "number" || kind == "pattern" || kind == "pad") s.V["digits"] = Math.Max(kind == "pad" ? 3 : 2, Items.Count.ToString().Length).ToString(); Steps.Add(s); At = Steps.Count - 1; return s; }
        public void Set(int i, string key, string v) { if (i < 0 || i >= Steps.Count || Steps[i].S(key) == v) return; Mark("set" + i + key); Steps[i].V[key] = v; }
        public void Drop(int i) { if (i < 0 || i >= Steps.Count) return; Mark(); Steps.RemoveAt(i); if (At >= i) At = At == i ? Math.Min(i, Steps.Count - 1) : At - 1; } public void Clear() { if (Steps.Count == 0) return; Mark(); Steps.Clear(); At = -1; }
        public void Toggle(int i) { if (i < 0 || i >= Steps.Count) return; Mark(); Steps[i].Off = !Steps[i].Off; } public void Move(int i, int d) { int j = i + d; if (i < 0 || j < 0 || i >= Steps.Count || j >= Steps.Count) return; Mark(); var s = Steps[i]; Steps.RemoveAt(i); Steps.Insert(j, s); At = j; }
        public void Use(List<Step> l) { Mark(); Steps = l.Select(s => s.Clone()).ToList(); At = Steps.Count - 1; }
        /// <summary>한 줄의 새 이름을 직접 적음</summary>
        public void Type(Item i, string name) { Mark(); var s = Steps.LastOrDefault(); if (s == null || s.Kind != "list") Steps.Add(s = new Step("list")); s.V[i.Path] = name; At = Steps.Count - 1; } public void Write(Step list) { Mark(); Steps.Add(list); At = Steps.Count - 1; }

        // ── 담기 · 순서 ──
        public int Put(IEnumerable<Item> l, bool first = false) { var has = new HashSet<string>(Items.Select(i => i.Path), Names.Same); var go = l.Where(i => has.Add(i.Path)).ToList(); if (go.Count == 0) return 0; if (!first) Mark(); Items.AddRange(go); if (Sort != "hand") Arrange_(); return go.Count; }
        public void Take(ICollection<Item> l) { if (l.Count == 0) return; Mark(); var h = new HashSet<Item>(l); Items.RemoveAll(h.Contains); } public void Empty() { Items.Clear(); Steps.Clear(); At = -1; Fresh(); }
        public void Arrange(string sort, bool desc) { if (sort == Sort && desc == Desc) return; Mark("sort"); Sort = sort; Desc = desc; if (sort != "hand") Arrange_(); }
        void Arrange_()
        {
            string X(Item i) => i.IsDir ? "" : Kinds.Split(i.Name, false).e; int C(Item a, Item b) { int r = Sort == "time" ? a.Modified.CompareTo(b.Modified) : Sort == "size" ? a.Size.CompareTo(b.Size) : Sort == "ext" ? string.Compare(X(a), X(b), StringComparison.OrdinalIgnoreCase) : Names.Same.Equals(a.Dir, b.Dir) ? 0 : Names.Natural(a.Dir ?? "", b.Dir ?? ""); if (r == 0) r = Names.Natural(a.Name, b.Name); return Desc ? -r : r; }
            var x = Items.ToArray(); var k = new int[x.Length]; for (int i = 0; i < k.Length; i++) k[i] = i; Array.Sort(k, (i, j) => { int r = C(x[i], x[j]); return r != 0 ? r : i.CompareTo(j); }); Items = k.Select(i => x[i]).ToList();
        }
        /// <summary>고른 줄들을 한 칸 위 · 아래로. 새 자리들을 돌려줌</summary>
        public List<int> Shift(List<int> at, int d) { at = at.OrderBy(i => i).ToList(); if (at.Count == 0 || d < 0 && at[0] == 0 || d > 0 && at[at.Count - 1] == Items.Count - 1) return at; Mark("shift"); Sort = "hand"; foreach (int i in d < 0 ? at : Enumerable.Reverse(at).ToList()) { var t = Items[i]; Items[i] = Items[i + d]; Items[i + d] = t; } return at.Select(i => i + d).ToList(); }
        /// <summary>고른 줄들을 to 앞으로 끌어다 놓음</summary>
        public List<int> MoveTo(List<int> at, int to) { at = at.OrderBy(i => i).ToList(); if (at.Count == 0) return at; Mark(); Sort = "hand"; var l = at.Select(i => Items[i]).ToList(); int p = to - at.Count(i => i < to); var h = new HashSet<Item>(l); Items.RemoveAll(h.Contains); p = Math.Max(0, Math.Min(Items.Count, p)); Items.InsertRange(p, l); return Enumerable.Range(p, l.Count).ToList(); }

        // ── 셈 ──
        public string To_ => Mode == 0 ? null : Dest.Length > 0 ? Dest : null;
        /// <summary>미리보기를 새로 셈 (뒤에서). steps · items 는 부를 때의 것</summary>
        public static (int changes, int bads) Calc(List<Item> items, List<Step> steps, int mode, string dest, bool twins, Func<string, HashSet<string>> there, CancellationToken ct, Action<int, int> say = null)
        {
            if (Namer.Needs(steps)) Runner.Learn(items, ct, say); Namer.Apply(steps, items, ct); bool copy = mode == 2; string to = mode == 0 || string.IsNullOrEmpty(dest) ? null : dest; int bad = Namer.Check(items, there, to, copy, twins, ct); int n = mode == 0 || mode == 1 && to == null ? items.Count(i => i.Changed) : items.Count; return (n, bad);
        }
        /// <summary>옮기기 · 복사로 할 때의 (원본, 새 자리)</summary>
        public List<(string src, string dst)> Jobs() => Items.Where(i => i.New != null && (Dest.Length > 0 || Mode == 2 || i.Changed)).Select(i => (i.Path, Path.Combine(Dest.Length > 0 ? Dest : i.Dir, i.New))).Where(p => p.Item1 != p.Item2).ToList();
        /// <summary>이름을 바꾼 뒤: 줄들을 새 이름으로 고치고 단계를 비움</summary>
        public void Renamed(IList<(string from, string to)> l) { var m = new Dictionary<string, string>(Names.Same); foreach (var (a, b) in l) m[a] = b; var dirs = Items.Where(i => i.IsDir && m.ContainsKey(i.Path)).Select(i => (i.Path, m[i.Path])).OrderByDescending(x => x.Item1.Length).ToList(); string In(string p) { foreach (var (a, b) in dirs) if (p.Length > a.Length && p[a.Length] == Dsk.Sep && Names.Same.Equals(p.Substring(0, a.Length), a)) return In2(b) + p.Substring(a.Length); return p; } string In2(string p) { foreach (var (a, b) in dirs) if (p.Length > a.Length && p[a.Length] == Dsk.Sep && Names.Same.Equals(p.Substring(0, a.Length), a)) return b + p.Substring(a.Length); return p; } foreach (var i in Items) { var p = m.TryGetValue(i.Path, out var q) ? q : i.Path; if (dirs.Count > 0) p = In(p); if (p == i.Path) continue; i.Path = p; i.Dir = Path.GetDirectoryName(p); i.Name = Path.GetFileName(p); i.New = i.Name; } Steps.Clear(); At = -1; Changes = 0; Fresh(); There = Runner.There(); }
    }

    /// <summary>이름 붙여 저장해 둔 단계들 (설정에)</summary>
    public static class Recipes
    {
        static Dictionary<string, object> Load()
        {
            try { if (Kit.Get("ren.sets", "") is string s && s.Length > 0 && MiniJson.Parse(s) is Dictionary<string, object> d) return d; } catch (FormatException) { }
            var r = new Dictionary<string, object>(); foreach (var x in (Kit.Get("fm.rename", "") ?? "").Split('\n')) { var a = x.Split('\t'); if (a.Length < 13 || a[0].Length == 0) continue; int N(int i) => int.TryParse(a[i], out int v) ? v : 0; r[a[0]] = Namer.Write(Namer.Old(a[1], a[2], a[3], a[4], a[5] == "True", a[6] == "True", a[7] == "True", N(8), N(9), N(10), N(11), N(12))); } return r;   // 1.13 까지 저장한 규칙도 이어 씀
        }
        static void Save(Dictionary<string, object> d) => Kit.Set("ren.sets", MiniJson.Write(d)); public static List<string> All => Load().Keys.OrderBy(k => k, Comparer<string>.Create(Names.Natural)).ToList();
        public static List<Step> Get(string name) => Load().TryGetValue(name, out var v) && v is string s ? Namer.Read(s) : null; public static void Put(string name, IEnumerable<Step> steps) { var d = Load(); d[name] = Namer.Write(steps); Save(d); } public static void Remove(string name) { var d = Load(); if (d.Remove(name)) Save(d); }
        public static List<Step> Last { get => Namer.Read(Kit.Get("ren.last", "[]") ?? "[]"); set { var s = Namer.Write(value); if (s.Length < 20000 && s != "[]") Kit.Set("ren.last", s); } }
    }

    public static class Diff
    {
        /// <summary>새 이름에서 달라진 글자 (앞 · 뒤의 같은 부분을 뺀 뒤, 짧으면 가운데도 글자마다 견줌)</summary>
        public static List<(int at, int n, bool on)> Of(string a, string b)
        {
            int p = 0; while (p < a.Length && p < b.Length && a[p] == b[p]) p++; int s = 0; while (s < a.Length - p && s < b.Length - p && a[a.Length - 1 - s] == b[b.Length - 1 - s]) s++; var on = new bool[b.Length]; int n = a.Length - p - s, m = b.Length - p - s; for (int i = 0; i < m; i++) on[p + i] = true;
            if (n > 0 && m > 0 && n * m <= 40000) { var t = new ushort[n + 1, m + 1]; for (int i = n - 1; i >= 0; i--) for (int j = m - 1; j >= 0; j--) t[i, j] = a[p + i] == b[p + j] ? (ushort)(t[i + 1, j + 1] + 1) : Math.Max(t[i + 1, j], t[i, j + 1]); for (int i = 0, j = 0; i < n && j < m;) if (a[p + i] == b[p + j]) { on[p + j] = false; i++; j++; } else if (t[i + 1, j] >= t[i, j + 1]) i++; else j++; }
            for (int i = p + 1; i < p + m - 1; i++) if (!on[i] && on[i - 1] && on[i + 1]) on[i] = true;   // 우연히 같은 한 글자는 얼룩덜룩하지 않게 바뀐 것으로
            var r = new List<(int, int, bool)>(); for (int i = 0; i < b.Length;) { int j = i; while (j < b.Length && on[j] == on[i]) j++; r.Add((i, j - i, on[i])); i = j; } return r;
        }
    }
}
