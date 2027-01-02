// 여러 개로 붙여넣기: 몇 개를, 어떤 이름으로, 한 폴더에 아니면 폴더 하나씩 — 자리와 이름을 미리 정함 (복사는 엔진이). 리눅스판과 같은 파일
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NowKit;

namespace MapNow.Ren
{
    public sealed class CopySpec { public int Count = 1; /// <summary>이름 무늬 ([N] 이름 · [C] 번호 …)</summary>
        public string Name = Copies.Forms[0].pat; public int Start = 1; /// <summary>복사본마다 폴더 하나씩 (Folder = 폴더 이름 무늬)</summary>
        public bool Each; public string Folder = "[N] ([C])"; }

    public static class Copies
    {
        public const int Max = 999; public static (string pat, string say)[] Forms => new[] { ("[N] ([C])", "이름 (1)"), ("[N]_[C:3]", "이름_001"), ("[N] - " + I18n.T("복사본") + " [C]", "이름 - 복사본 1"), ("[C:3] [N]", "001 이름"), ("[N]_[T:yyyyMMdd]_[C]", "이름_날짜_1") };
        static string Name(string pat, Item i, long no) => Namer.One(new[] { new Step("pattern", "name", pat, "start", no.ToString(), "digits", "1") }, i);
        static Item At(string p) => Dsk.One(p) ?? new Item { Path = p, Dir = Path.GetDirectoryName(p) ?? "", Name = Path.GetFileName(p), IsDir = Dsk.IsDir(p) };
        static string In(string d, string n) => d.TrimEnd(Dsk.Sep) + Dsk.Sep + n;

        /// <summary>복사본들의 자리. 이미 있는 이름이면 다음 번호로 넘어감 (번호가 없는 무늬면 뒤에 (2)). 이름이 될 수 없으면 오류</summary>
        public static List<(string src, string dst)> Plan(IList<string> src, string dest, CopySpec s, Func<string, HashSet<string>> there = null)
        {
            there = there ?? Runner.There(); var items = src.Select(Dsk.Full).Distinct(Names.Same).Select(At).ToList(); var on = there(dest) ?? new HashSet<string>(Names.Same); var used = new HashSet<string>(Names.Same); var r = new List<(string, string)>(); int n = Math.Max(1, Math.Min(Max, s.Count)); bool Free(string x) => !on.Contains(x) && !used.Contains(x);
            string Take(string pat, Item i, ref long no) { bool num = pat.Contains("[C]") || pat.Contains("[C:"); for (; ; no++) { var x = Name(pat, i, no); var bad = Names.Bad(x); if (bad != null) throw new IOException(I18n.T(bad) + ": " + x); if (Free(x)) { no++; return x; } if (!num) { var (b, e) = Kinds.Split(x, i.IsDir); for (int k = 2; ; k++) if (Free(x = Kinds.Join(b + " (" + k + ")", e))) return x; } } }
            if (s.Each) { var twin = items.GroupBy(i => i.Name, Names.Same).FirstOrDefault(g => g.Count() > 1); if (twin != null) throw new IOException(I18n.F("이름이 같은 것이 둘 이상이라 한 폴더에 담을 수 없습니다: {0}", twin.Key)); long no = s.Start; var lead = items.Count == 1 ? new Item { Name = Kinds.Split(items[0].Name, items[0].IsDir).b, Dir = items[0].Dir, IsDir = true, Modified = items[0].Modified } : new Item { Name = items[0].Up(), Dir = items[0].Dir, IsDir = true, Modified = DateTime.Now }; for (int k = 0; k < n; k++) { var f = Take(s.Folder, lead, ref no); used.Add(f); foreach (var i in items) r.Add((i.Path, In(In(dest, f), i.Name))); } return r; }
            var at = items.ToDictionary(i => i, i => (long)s.Start); for (int k = 0; k < n; k++) foreach (var i in items) { long no = at[i]; var x = Take(s.Name, i, ref no); at[i] = no; used.Add(x); r.Add((i.Path, In(dest, x))); } return r;
        }
        /// <summary>그냥 붙여넣기: 자리가 비었으면 그 이름, 있으면 '이름 (2)' (1.13 까지와 같은 이름). 무엇도 묻지 않음</summary>
        public static List<(string src, string dst)> Again(IList<string> src, string dest, int count = 1)
        {
            var on = Runner.There()(dest) ?? new HashSet<string>(Names.Same); var used = new HashSet<string>(Names.Same); var next = new Dictionary<string, int>(Names.Same); var r = new List<(string, string)>(); var items = src.Select(Dsk.Full).Distinct(Names.Same).Select(At).ToList(); for (int k = 0; k < count; k++) foreach (var i in items) { string x = i.Name; if (on.Contains(x) || used.Contains(x)) { var (b, e) = Kinds.Split(x, i.IsDir); next.TryGetValue(x, out int q); for (q = Math.Max(2, q); ; q++) { var y = Kinds.Join(b + " (" + q + ")", e); if (!on.Contains(y) && !used.Contains(y)) { next[x] = q + 1; x = y; break; } } } used.Add(x); r.Add((i.Path, In(dest, x))); } return r;
        }
    }

    /// <summary>클립보드 선반: 최근에 복사한 묶음들 (켜 있는 동안만, 디스크에 적지 않음)</summary>
    public static class Shelf
    {
        public sealed class Set { public List<string> Paths; public DateTime Time = DateTime.Now; public string Title => Paths.Count == 1 ? Leaf(Paths[0]) : I18n.F("{0} 외 {1}개", Leaf(Paths[0]), Paths.Count - 1); public string From { get { var p = Paths[0].TrimEnd('\\', '/'); int i = p.LastIndexOfAny(new[] { '\\', '/' }); return i > 0 ? p.Substring(0, i) : p; } } static string Leaf(string p) { p = p.TrimEnd('\\', '/'); return p.Substring(p.LastIndexOfAny(new[] { '\\', '/', '|' }) + 1); } }
        const int Keep = 8; static readonly List<Set> _l = new List<Set>(); public static List<Set> All { get { lock (_l) return _l.ToList(); } }
        public static void Put(IEnumerable<string> paths) { var l = paths.ToList(); if (l.Count == 0) return; lock (_l) { _l.RemoveAll(s => s.Paths.Count == l.Count && !s.Paths.Except(l).Any()); _l.Insert(0, new Set { Paths = l }); if (_l.Count > Keep) _l.RemoveAt(Keep); } }
        public static void Clear() { lock (_l) _l.Clear(); }
    }
}
