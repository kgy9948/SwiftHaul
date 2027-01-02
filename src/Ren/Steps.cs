// 이름 여러 개 바꾸기의 셈 (화면 · 디스크 없음, 리눅스판과 같은 파일): 단계 하나하나 = 종류 + 값. 앞 단계의 결과에 다음 단계를 차례로 적용
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using NowKit;

namespace MapNow.Ren
{
    /// <summary>바꿀 것 하나</summary>
    public sealed class Item
    {
        public string Path, Dir, Name; public bool IsDir; public long Size; public DateTime Modified, Created; public Facts F; internal uint Attr;
        /// <summary>새 이름 · 못 바꾸는 까닭 · 알아 둘 것 (없으면 null)</summary>
        public string New, Bad, Note;
        public bool Changed => New != null && New != Name; public override string ToString() => Path;
        /// <summary>위 폴더의 이름 (n = 몇 단계 위)</summary>
        public string Up(int n = 1) { string d = Dir; for (int i = 1; i < n && d != null; i++) d = System.IO.Path.GetDirectoryName(d); d = (d ?? "").TrimEnd('\\', '/'); int k = d.LastIndexOfAny(new[] { '\\', '/' }); return (k < 0 ? d : d.Substring(k + 1)).TrimEnd(':'); }
    }

    /// <summary>사진 · 영상 · 음악에서 읽은 것 (Facts.cs 가 채움)</summary>
    public sealed class Facts { public DateTime? Taken; public string Make, Camera, Title, Artist, Album, Track; public int W, H; public double Sec; }

    public sealed class Step
    {
        public string Kind; public Dictionary<string, string> V = new Dictionary<string, string>(); /// <summary>잠깐 끔 · 값이 잘못됨(정규식 …)</summary>
        public bool Off; public string Error;
        public Step() { } public Step(string kind, params string[] kv) { Kind = kind; for (int i = 0; i + 1 < kv.Length; i += 2) V[kv[i]] = kv[i + 1]; }
        public Kind K => Kinds.Of(Kind);
        public string S(string k) => V.TryGetValue(k, out var v) ? v : K?.Fields.FirstOrDefault(f => f.Key == k)?.Def ?? "";
        public int I(string k) => int.TryParse(S(k), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : 0; public bool B(string k) => S(k) == "1";
        public Step Clone() => new Step { Kind = Kind, V = new Dictionary<string, string>(V), Off = Off };
    }

    public enum FT { Text, Num, Check, Pick, Lines }
    /// <summary>단계의 값 하나: 화면은 이것을 보고 만들어짐</summary>
    public sealed class Field { public string Key, Label, Def = ""; public FT Type; public string[] Opts; public int W = 180, Min, Max = 999999; public Func<Step, bool> When; }
    public sealed class Kind
    {
        public string Id, Group, Title, Tip; public Field[] Fields = new Field[0]; /// <summary>단추로 누르면 물을 것이 없어 바로 적용되는 것</summary>
        public bool Plain; internal Func<Step, Run, Func<Item, int, (string b, string e), (string b, string e)>> Make; /// <summary>목록에 보일 한 줄 (값만)</summary>
        public Func<Step, string> Say = s => ""; public Func<Step, bool> Needs = s => false;
    }
    /// <summary>한 번 셈할 때 함께 쓰는 것</summary>
    public sealed class Run { public IList<Item> All; public int[] InDir; public DateTime Now = DateTime.Now; public string Bad; }

    public static class Kinds
    {
        static Field Tx(string k, string l, string d = "", int w = 180) => new Field { Key = k, Label = l, Def = d, Type = FT.Text, W = w }; static Field Nu(string k, string l, int d, int min, int max, int w = 72) => new Field { Key = k, Label = l, Def = d.ToString(), Type = FT.Num, Min = min, Max = max, W = w };
        static Field Ck(string k, string l, bool d = false) => new Field { Key = k, Label = l, Def = d ? "1" : "0", Type = FT.Check }; static Field Pk(string k, string l, int d, params string[] o) => new Field { Key = k, Label = l, Def = d.ToString(), Type = FT.Pick, Opts = o, W = 150 };
        static Field If(Field f, Func<Step, bool> w) { f.When = w; return f; }
        static Field Part(int d = 0) => Pk("part", "적용할 곳", d, "이름", "확장자", "전체");
        static (string, string) On(int part, (string b, string e) x, Func<string, string> f) { if (part == 0) return (f(x.b), x.e); if (part == 1) return (x.b, x.e.Length > 0 ? f(x.e) : ""); var j = Split(f(Join(x.b, x.e)), false); return (j.b, j.e); }
        public static string Join(string b, string e) => e.Length > 0 ? b + "." + e : b;
        public static (string b, string e) Split(string n, bool dir) { int i = dir ? -1 : n.LastIndexOf('.'); return i > 0 && i < n.Length - 1 ? (n.Substring(0, i), n.Substring(i + 1)) : (n, ""); }
        static string Q(string s) => "'" + (s.Length > 24 ? s.Substring(0, 24) + "…" : s) + "'"; static string O(Step s, string k) { var f = s.K.Fields.First(x => x.Key == k); int i = s.I(k); return I18n.T(f.Opts[i >= 0 && i < f.Opts.Length ? i : 0]); }
        /// <summary>이름의 이 자리에 넣음. at: 0 뒤 · 1 앞 · 2 n번째 글자 앞 · 3 이름 대신</summary>
        static string Put(string b, string x, int at, int n, string sep) { if (x.Length == 0) return b; switch (at) { case 1: return b.Length == 0 ? x : x + sep + b; case 2: n = Math.Max(0, Math.Min(b.Length, n - 1)); return b.Substring(0, n) + x + b.Substring(n); case 3: return x; default: return b.Length == 0 ? x : b + sep + x; } }
        static readonly string[] Where = { "이름 뒤", "이름 앞", "글자 자리", "이름 대신" }; static readonly string[] Signs = { " ", "_", ".", "-" };
        public static readonly string[] DateForms = { "yyyy-MM-dd", "yyyyMMdd", "yyMMdd", "yyyy-MM-dd HH-mm-ss", "yyyyMMdd_HHmmss", "yyyy.MM.dd", "yyyy" };
        static string Dt(DateTime d, Step s) { int i = s.I("form"); string f = i >= 0 && i < DateForms.Length ? DateForms[i] : s.S("own"); return Form(d, f); }
        static string Form(DateTime d, string f) { try { if (f.Length == 1) f = "%" + f; return f.Length == 0 ? "" : d.ToString(f, CultureInfo.InvariantCulture); } catch (FormatException) { return ""; } }
        static bool TitleCut(char c) => char.IsWhiteSpace(c) || "_-.([{&+".IndexOf(c) >= 0;
        public static string TitleCase(string s) { var r = new StringBuilder(s.Length); bool up = true; foreach (char c in s) { r.Append(up ? char.ToUpper(c, CultureInfo.InvariantCulture) : c); up = TitleCut(c); } return r.ToString(); }
        static string Up(string s) => s.ToUpperInvariant(); static string Lo(string s) => s.ToLowerInvariant();
        static string Cased(string s, int how) => how == 0 ? Lo(s) : how == 1 ? Up(s) : how == 2 ? TitleCase(Lo(s)) : s.Length > 0 ? Up(s.Substring(0, 1)) + Lo(s.Substring(1)) : s;
        internal static List<(string a, string b)> Pairs(string t) { var l = new List<(string, string)>(); foreach (var x in t.Replace("\r", "").Split('\n')) { int i = x.IndexOf("=>", StringComparison.Ordinal), n = 2; if (i < 0) { i = x.IndexOf('\t'); n = 1; } if (i > 0) { string a = x.Substring(0, i), b = x.Substring(i + n); if (n == 2) { if (a.EndsWith(" ") && a.Length > 1) a = a.Substring(0, a.Length - 1); if (b.StartsWith(" ")) b = b.Substring(1); } l.Add((a, b)); } } return l; }
        static readonly TimeSpan Long = TimeSpan.FromMilliseconds(400);

        public static readonly Kind[] All =
        {
            new Kind { Id = "front", Group = "붙이기", Title = "앞에 붙이기", Fields = new[] { Tx("text", "붙일 글", "", 260) }, Say = s => Q(s.S("text")), Make = (s, r) => { var t = s.S("text"); return (i, n, x) => (t + x.b, x.e); } },
            new Kind { Id = "back", Group = "붙이기", Title = "뒤에 붙이기", Tip = "확장자 앞에 붙입니다", Fields = new[] { Tx("text", "붙일 글", "", 260) }, Say = s => Q(s.S("text")), Make = (s, r) => { var t = s.S("text"); return (i, n, x) => (x.b + t, x.e); } },
            new Kind { Id = "insert", Group = "붙이기", Title = "중간에 넣기", Fields = new[] { Tx("text", "넣을 글", "", 220), Nu("at", "몇 번째 글자 앞", 1, 1, 255), Ck("end", "뒤에서부터 셈") }, Say = s => Q(s.S("text")) + " · " + s.I("at") + (s.B("end") ? " ←" : ""), Make = (s, r) => { var t = s.S("text"); int at = s.I("at") - 1; bool end = s.B("end"); return (i, n, x) => { int p = Math.Max(0, Math.Min(x.b.Length, end ? x.b.Length - at : at)); return (x.b.Substring(0, p) + t + x.b.Substring(p), x.e); }; } },
            new Kind { Id = "parent", Group = "붙이기", Title = "폴더 이름 붙이기", Fields = new[] { Pk("at", "자리", 1, "이름 뒤", "이름 앞"), Tx("sep", "사이에", "_", 60), Nu("up", "몇 단계 위 폴더", 1, 1, 9) }, Say = s => O(s, "at"), Make = (s, r) => { int at = s.I("at"), up = Math.Max(1, s.I("up")); string sep = s.S("sep"); return (i, n, x) => (Put(x.b, i.Up(up), at, 0, sep), x.e); } },
            new Kind { Id = "date", Group = "붙이기", Title = "날짜 · 시각 붙이기", Tip = "찍은 날짜 · 수정한 날짜 · 오늘", Fields = new[] { Pk("which", "날짜", 0, "찍은 날짜", "수정한 날짜", "만든 날짜", "오늘"), Pk("form", "모양", 0, DateForms.Concat(new[] { "직접 적기" }).ToArray()), If(Tx("own", "직접", "yyyyMMdd", 130), s => s.I("form") == DateForms.Length), Pk("at", "자리", 1, Where), If(Nu("pos", "글자", 1, 1, 255), s => s.I("at") == 2), If(Tx("sep", "사이에", "_", 60), s => s.I("at") < 2), If(Ck("else", "찍은 날짜가 없으면 수정한 날짜"), s => s.I("which") == 0) },
                Say = s => O(s, "which") + " · " + O(s, "at"), Needs = s => s.I("which") == 0, Make = (s, r) => { int w = s.I("which"), at = s.I("at"), pos = s.I("pos"); string sep = s.S("sep"); bool el = s.B("else"); return (i, n, x) => { DateTime? d = w == 0 ? i.F?.Taken ?? (el ? i.Modified : (DateTime?)null) : w == 1 ? i.Modified : w == 2 ? i.Created : r.Now; if (d == null) { i.Note = "찍은 날짜 없음"; return x; } return (Put(x.b, Dt(d.Value, s), at, pos, sep), x.e); }; } },
            new Kind { Id = "fact", Group = "붙이기", Title = "사진 · 영상 · 음악 정보", Tip = "카메라 · 크기 · 길이 · 제목 · 가수 · 트랙", Fields = new[] { Pk("what", "정보", 0, "카메라", "가로x세로", "영상 · 음악 길이", "제목", "가수", "앨범", "트랙 번호", "가수 - 제목", "트랙 제목"), Pk("at", "자리", 0, Where), If(Nu("pos", "글자", 1, 1, 255), s => s.I("at") == 2), If(Tx("sep", "사이에", "_", 60), s => s.I("at") < 2) }, Needs = s => true, Say = s => O(s, "what") + " · " + O(s, "at"),
                Make = (s, r) => { int w = s.I("what"), at = s.I("at"), pos = s.I("pos"); string sep = s.S("sep"); return (i, n, x) => { var t = Fact(i.F, w); if (string.IsNullOrEmpty(t)) { i.Note = "그 정보가 없음"; return x; } return (Put(x.b, Soft(t), at, pos, sep), x.e); }; } },

            new Kind { Id = "replace", Group = "바꾸기 · 지우기", Title = "글자 바꾸기", Fields = new[] { Tx("find", "찾을 글", "", 170), Tx("with", "바꿀 글", "", 170), Ck("case", "대소문자 구분"), Ck("regex", "정규식"), Ck("first", "처음 것만"), Ck("many", "여러 쌍"), Part(), If(new Field { Key = "pairs", Label = "한 줄에 하나씩: 찾을 글 => 바꿀 글", Type = FT.Lines, W = 420 }, s => s.B("many")) },
                Say = s => Q(s.S("find")) + " → " + Q(s.S("with")) + (s.B("many") ? " +" + Pairs(s.S("pairs")).Count : ""), Make = (s, r) =>
                {
                    var l = new List<(string a, string b)>(); if (s.S("find").Length > 0) l.Add((s.S("find"), s.S("with"))); if (s.B("many")) l.AddRange(Pairs(s.S("pairs"))); bool rx = s.B("regex"), one = s.B("first"); int part = s.I("part"); var opt = (s.B("case") ? RegexOptions.None : RegexOptions.IgnoreCase) | RegexOptions.CultureInvariant;
                    var go = l.Select(p => (rx: new Regex(rx ? p.a : Regex.Escape(p.a), opt, Long), w: rx ? p.b : p.b.Replace("$", "$$"))).ToList(); return (i, n, x) => On(part, x, t => { foreach (var (q, w) in go) t = one ? q.Replace(t, w, 1) : q.Replace(t, w); return t; });
                } },
            new Kind { Id = "del", Group = "바꾸기 · 지우기", Title = "글자 지우기", Fields = new[] { Tx("text", "지울 글", "", 260), Ck("case", "대소문자 구분"), Ck("each", "적은 글자를 하나하나"), Part() }, Say = s => Q(s.S("text")), Make = (s, r) => { var t = s.S("text"); int part = s.I("part"); if (t.Length == 0) return (i, n, x) => x; bool cs = s.B("case"); if (s.B("each")) { var set = new HashSet<char>(cs ? t : Up(t) + Lo(t)); return (i, n, x) => On(part, x, q => new string(q.Where(c => !set.Contains(c)).ToArray())); } var rx = new Regex(Regex.Escape(t), (cs ? RegexOptions.None : RegexOptions.IgnoreCase) | RegexOptions.CultureInvariant, Long); return (i, n, x) => On(part, x, q => rx.Replace(q, "")); } },
            new Kind { Id = "bracket", Group = "바꾸기 · 지우기", Title = "괄호 안 지우기", Fields = new[] { Pk("which", "괄호", 0, "모든 괄호", "( )", "[ ]", "{ }", "직접 적기"), If(Tx("open", "여는 글", "「", 60), s => s.I("which") == 4), If(Tx("close", "닫는 글", "」", 60), s => s.I("which") == 4), Ck("keep", "괄호만 지우고 안의 글은 남기기") }, Say = s => O(s, "which"), Make = (s, r) =>
                { var p = s.I("which") == 4 ? new[] { (s.S("open"), s.S("close")) } : s.I("which") == 1 ? new[] { ("(", ")"), ("（", "）") } : s.I("which") == 2 ? new[] { ("[", "]"), ("［", "］") } : s.I("which") == 3 ? new[] { ("{", "}") } : new[] { ("(", ")"), ("[", "]"), ("{", "}"), ("（", "）"), ("［", "］"), ("【", "】"), ("「", "」"), ("『", "』"), ("〈", "〉"), ("《", "》") }; bool keep = s.B("keep"); return (i, n, x) => (Brackets(x.b, p, keep), x.e); } },
            new Kind { Id = "cut", Group = "바꾸기 · 지우기", Title = "자리로 지우기", Fields = new[] { Nu("from", "몇 번째 글자부터", 1, 1, 255), Nu("count", "몇 글자", 1, 1, 255), Ck("end", "뒤에서부터 셈"), Ck("keep", "거기만 남기기") }, Say = s => s.I("from") + "~" + (s.I("from") + s.I("count") - 1) + (s.B("end") ? " ←" : ""), Make = (s, r) =>
                { int f = Math.Max(1, s.I("from")) - 1, c = Math.Max(0, s.I("count")); bool end = s.B("end"), keep = s.B("keep"); return (i, n, x) => { int a = Math.Min(f, x.b.Length), z = Math.Min(f + c, x.b.Length); if (end) { int t = x.b.Length - z; z = x.b.Length - a; a = t; } return (keep ? x.b.Substring(a, z - a) : x.b.Remove(a, z - a), x.e); }; } },
            new Kind { Id = "digits", Group = "바꾸기 · 지우기", Title = "숫자만 남기기", Plain = true, Fields = new[] { Pk("how", "할 일", 0, "숫자만 남기기", "숫자 지우기") }, Say = s => O(s, "how"), Make = (s, r) => { bool keep = s.I("how") == 0; return (i, n, x) => (new string(x.b.Where(c => (c >= '0' && c <= '9') == keep).ToArray()), x.e); } },

            new Kind { Id = "number", Group = "번호", Title = "번호 붙이기", Fields = new[] { Nu("start", "시작", 1, -999999, 999999, 84), Nu("step", "간격", 1, -9999, 9999), Nu("digits", "자릿수", 2, 1, 12, 60), Pk("at", "자리", 0, Where), If(Nu("pos", "글자", 1, 1, 255), s => s.I("at") == 2), If(Tx("sep", "사이에", "_", 60), s => s.I("at") < 2), Ck("perdir", "폴더마다 처음부터") }, Say = s => Num(s.I("start"), s.I("digits")) + ", " + Num(s.I("start") + s.I("step"), s.I("digits")) + "… · " + O(s, "at"),
                Make = (s, r) => { int a = s.I("start"), st = s.I("step"), dg = s.I("digits"), at = s.I("at"), pos = s.I("pos"); string sep = s.S("sep"); bool pd = s.B("perdir"); return (i, n, x) => (Put(x.b, Num(a + (long)(pd ? r.InDir[n] : n) * st, dg), at, pos, sep), x.e); } },
            new Kind { Id = "pad", Group = "번호", Title = "번호 자릿수 맞추기", Tip = "1 → 001", Fields = new[] { Nu("digits", "자릿수", 3, 1, 12, 60), Pk("which", "어느 숫자", 0, "모든 숫자", "처음 숫자", "마지막 숫자") }, Say = s => Num(1, s.I("digits")) + " · " + O(s, "which"), Make = (s, r) => { int dg = s.I("digits"), w = s.I("which"); return (i, n, x) => (Pad(x.b, dg, w), x.e); } },

            new Kind { Id = "case", Group = "다듬기", Title = "대소문자 바꾸기", Fields = new[] { Pk("how", "모양", 0, "모두 소문자", "모두 대문자", "낱말 첫 글자만 대문자", "첫 글자만 대문자"), Part() }, Say = s => O(s, "how"), Make = (s, r) => { int h = s.I("how"), part = s.I("part"); return (i, n, x) => part == 0 ? (Cased(x.b, h), x.e) : part == 1 ? (x.b, Cased(x.e, h)) : (Cased(x.b, h), h == 2 || h == 3 ? Lo(x.e) : Cased(x.e, h)); } },
            new Kind { Id = "trim", Group = "다듬기", Title = "빈칸 정리", Plain = true, Tip = "앞뒤 빈칸을 지우고 이어진 빈칸은 하나로", Fields = new[] { Ck("all", "빈칸을 모두 지우기") }, Say = s => s.B("all") ? I18n.T("모두 지우기") : "", Make = (s, r) => { bool all = s.B("all"); return (i, n, x) => (all ? new string(x.b.Where(c => !char.IsWhiteSpace(c)).ToArray()) : Tidy(x.b), x.e.Trim()); } },
            new Kind { Id = "swap", Group = "다듬기", Title = "빈칸 ↔ 기호", Fields = new[] { Pk("from", "찾을 것", 1, "빈칸", "_", ".", "-"), Pk("to", "바꿀 것", 0, "빈칸", "_", ".", "-") }, Say = s => O(s, "from") + " → " + O(s, "to"), Make = (s, r) => { char a = Signs[Math.Max(0, Math.Min(3, s.I("from")))][0], b = Signs[Math.Max(0, Math.Min(3, s.I("to")))][0]; return (i, n, x) => (x.b.Replace(a, b), x.e); } },
            new Kind { Id = "nfc", Group = "다듬기", Title = "한글 자모 합치기", Plain = true, Tip = "맥에서 온 'ㅅㅏㅈㅣㄴ' 처럼 풀린 이름을 고칩니다", Make = (s, r) => (i, n, x) => (Hangul.Compose(x.b), Hangul.Compose(x.e)) },
            new Kind { Id = "safe", Group = "다듬기", Title = "못 쓰는 글자 바꾸기", Plain = true, Tip = "Windows 이름에 쓸 수 없는 \\ / : * ? \" < > |", Fields = new[] { Pk("how", "바꿀 것", 0, "비슷한 글자 (：？)", "_", "지우기") }, Say = s => O(s, "how"), Make = (s, r) => { int h = s.I("how"); return (i, n, x) => (SafeChars(x.b, h, x.e.Length == 0), SafeChars(x.e, h, true)); } },
            new Kind { Id = "percent", Group = "다듬기", Title = "%XX 풀기", Plain = true, Tip = "인터넷 주소처럼 바뀐 이름: %ED%95%9C → 한", Make = (s, r) => (i, n, x) => { var j = Split(Percent(Join(x.b, x.e)), i.IsDir); return (j.b, j.e); } },

            new Kind { Id = "ext", Group = "확장자", Title = "확장자 바꾸기", Tip = "바꾸기 · 더하기 · 지우기", Fields = new[] { Pk("how", "할 일", 0, "바꾸기", "더하기", "지우기", "소문자로", "대문자로"), If(Tx("text", "확장자", "", 110), s => s.I("how") < 2) }, Say = s => O(s, "how") + (s.I("how") < 2 ? " " + Q(s.S("text")) : ""), Make = (s, r) =>
                { int h = s.I("how"); string t = s.S("text").Trim().TrimStart('.'); return (i, n, x) => { if (i.IsDir) return x; switch (h) { case 0: return t.Length == 0 ? x : (x.b, t); case 1: return t.Length == 0 ? x : (Join(x.b, x.e), t); case 2: return (x.b, ""); case 3: return (x.b, Lo(x.e)); default: return (x.b, Up(x.e)); } }; } },

            new Kind { Id = "pattern", Group = "통째로", Title = "이름 새로 짓기", Tip = "[N] 이름 · [C] 번호 처럼 섞어 적기", Fields = new[] { Tx("name", "이름", "[N]", 320), Tx("ext", "확장자", "[E]", 90), Nu("start", "번호 시작", 1, -999999, 999999, 84), Nu("step", "간격", 1, -9999, 9999), Nu("digits", "자릿수", 2, 1, 12, 60), Ck("perdir", "폴더마다 처음부터") }, Say = s => s.S("name"), Needs = s => Regex.IsMatch(s.S("name") + s.S("ext"), @"\[(Taken|Camera|Make|Title|Artist|Album|Track|Length|W|H)\b"), Make = (s, r) =>
                { string a = s.S("name"), b = s.S("ext"); int st = s.I("start"), sp = s.I("step"), dg = s.I("digits"); bool pd = s.B("perdir"); return (i, n, x) => { long c = st + (long)(pd ? r.InDir[n] : n) * sp; return (Fill(a, i, x, c, dg, r.Now), i.IsDir ? "" : Fill(b, i, x, c, dg, r.Now)); }; } },
            new Kind { Id = "list", Group = "통째로", Title = "글로 고치기", Tip = "새 이름을 글처럼 고치거나 엑셀에서 붙여넣기", Say = s => I18n.F("{0}개", s.V.Count), Make = (s, r) => (i, n, x) => s.V.TryGetValue(i.Path, out var v) ? Split(v, i.IsDir) : x },
        };
        static readonly Dictionary<string, Kind> _by = All.ToDictionary(k => k.Id); public static Kind Of(string id) => id != null && _by.TryGetValue(id, out var k) ? k : null;

        /// <summary>이름 짓는 말: 넣기 메뉴와 도움말이 함께 씀</summary>
        public static readonly (string key, string say)[] Words = { ("[N]", "지금 이름"), ("[N1-5]", "이름의 1~5번째 글자"), ("[N-3]", "이름 끝 3글자"), ("[E]", "확장자"), ("[C]", "번호"), ("[C:3]", "번호 세 자리"), ("[P]", "폴더 이름"), ("[Y]-[M]-[D]", "수정한 날짜"), ("[h][m][s]", "수정한 시각"), ("[T]", "오늘 날짜"), ("[Taken]", "찍은 날짜"), ("[Taken:yyyyMMdd_HHmmss]", "찍은 날짜와 시각"), ("[Created]", "만든 날짜"), ("[Camera]", "카메라"), ("[W]x[H]", "가로x세로"), ("[Length]", "영상 · 음악 길이"), ("[Artist] - [Title]", "가수 - 제목"), ("[Album]", "앨범"), ("[Track]", "트랙 번호"), ("[S]", "크기(바이트)") };
        static readonly Regex Word = new Regex(@"\[([A-Za-z]+)(-?\d+)?(?:-(\d+))?(?::([^\]]+))?\]", RegexOptions.CultureInvariant);
        static string Fill(string pat, Item i, (string b, string e) x, long no, int digits, DateTime now) => Word.Replace(pat, m =>
        {
            string k = m.Groups[1].Value, f = m.Groups[4].Value; string src = k == "N" ? x.b : k == "E" ? x.e : k == "P" ? i.Up() : null; if (src != null) { if (!m.Groups[2].Success) return src; int a = int.Parse(m.Groups[2].Value); if (a < 0) return src.Length <= -a ? src : src.Substring(src.Length + a); int z = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : a; a = Math.Max(1, a); return a > src.Length ? "" : src.Substring(a - 1, Math.Max(0, Math.Min(src.Length, z) - a + 1)); }
            string D(DateTime? d) { if (d == null) { i.Note = "찍은 날짜 없음"; return ""; } return Form(d.Value, f.Length > 0 ? f : "yyyy-MM-dd"); } string F(int w) { var v = Fact(i.F, w); if (string.IsNullOrEmpty(v)) i.Note = "그 정보가 없음"; return Soft(v ?? ""); } var t = i.Modified;
            switch (k)
            {
                case "C": return Num(no, int.TryParse(f, out int dg) ? dg : digits); case "Y": return t.ToString("yyyy"); case "M": return t.ToString("MM"); case "D": return t.ToString("dd"); case "h": return t.ToString("HH"); case "m": return t.ToString("mm"); case "s": return t.ToString("ss"); case "T": return D(now); case "S": return i.Size < 0 ? "" : i.Size.ToString();
                case "Taken": return D(i.F?.Taken); case "Created": return D(i.Created); case "Modified": return D(t); case "Camera": return F(0); case "Make": return Soft(i.F?.Make ?? ""); case "W": return (i.F?.W ?? 0) > 0 ? i.F.W.ToString() : ""; case "H": return (i.F?.H ?? 0) > 0 ? i.F.H.ToString() : ""; case "Length": return F(2); case "Title": return F(3); case "Artist": return F(4); case "Album": return F(5); case "Track": return F(6);
            }
            return m.Value;
        });

        // ── 잔일 ──
        static string Num(long n, int digits) => (n < 0 ? "-" : "") + Math.Abs(n).ToString(CultureInfo.InvariantCulture).PadLeft(Math.Max(1, Math.Min(18, digits)), '0');
        static string Fact(Facts f, int w)
        {
            if (f == null) return null; string t = string.IsNullOrEmpty(f.Track) ? null : f.Track.PadLeft(2, '0'); switch (w) { case 0: return f.Camera; case 1: return f.W > 0 && f.H > 0 ? f.W + "x" + f.H : null; case 2: if (f.Sec <= 0) return null; long s = (long)Math.Round(f.Sec); return s >= 3600 ? s / 3600 + "h" + (s / 60 % 60).ToString("00") + "m" + (s % 60).ToString("00") + "s" : s / 60 + "m" + (s % 60).ToString("00") + "s"; case 3: return f.Title; case 4: return f.Artist; case 5: return f.Album; case 6: return t; case 7: return string.IsNullOrEmpty(f.Title) ? null : string.IsNullOrEmpty(f.Artist) ? f.Title : f.Artist + " - " + f.Title; default: return string.IsNullOrEmpty(f.Title) ? null : t == null ? f.Title : t + " " + f.Title; }
        }
        /// <summary>파일 안에서 읽은 글을 이름에 쓸 수 있게</summary>
        static string Soft(string s) => SafeChars(Tidy(s), 0, false);
        public static string Tidy(string s) { var r = new StringBuilder(s.Length); bool sp = false; foreach (char c in s) { if (char.IsWhiteSpace(c)) { sp = r.Length > 0; continue; } if (sp) { r.Append(' '); sp = false; } r.Append(c); } return r.ToString(); }
        static string Pad(string s, int digits, int which)
        {
            var at = new List<(int a, int n)>(); for (int i = 0; i < s.Length; i++) if (s[i] >= '0' && s[i] <= '9') { int j = i; while (j < s.Length && s[j] >= '0' && s[j] <= '9') j++; at.Add((i, j - i)); i = j; } if (at.Count == 0) return s; if (which == 1) at.RemoveRange(1, at.Count - 1); else if (which == 2) at.RemoveRange(0, at.Count - 1);
            var r = new StringBuilder(s); for (int k = at.Count - 1; k >= 0; k--) { var v = s.Substring(at[k].a, at[k].n).TrimStart('0'); r.Remove(at[k].a, at[k].n).Insert(at[k].a, v.PadLeft(digits, '0')); } return r.ToString();
        }
        static string Brackets(string s, (string o, string c)[] p, bool keep)
        {
            foreach (var (o, c) in p)
            {
                if (o.Length == 0 || c.Length == 0) continue; for (int i = 0; i <= s.Length && (i = s.IndexOf(o, i, StringComparison.Ordinal)) >= 0;)
                {
                    int d = 1, j = i + o.Length; for (; j < s.Length && d > 0;) { if (string.CompareOrdinal(s, j, c, 0, c.Length) == 0) { d--; j += c.Length; } else if (string.CompareOrdinal(s, j, o, 0, o.Length) == 0) { d++; j += o.Length; } else j++; } if (d > 0) { i += o.Length; continue; }   // 닫는 괄호가 없음: 그대로
                    if (keep) { s = s.Substring(0, i) + s.Substring(i + o.Length, j - i - o.Length - c.Length) + s.Substring(j); continue; } bool gap = (i == 0 || char.IsWhiteSpace(s[i - 1])) && (j >= s.Length || char.IsWhiteSpace(s[j])); s = s.Remove(i, j - i); if (gap && i < s.Length) s = s.Remove(i, 1); else if (gap && i > 0) s = s.Remove(--i, 1);
                }
            }
            return s;
        }
        const string No = "\\/:*?\"<>|", Like = "＼／：＊？＂＜＞｜";
        /// <summary>Windows 이름에 쓸 수 없는 글자를 바꿈. how: 0 비슷한 글자 · 1 _ · 2 지움. tail = 이름의 끝이라 점 · 빈칸으로 끝나면 안 됨</summary>
        public static string SafeChars(string s, int how, bool tail)
        {
            var r = new StringBuilder(s.Length); foreach (char c in s) { int k = No.IndexOf(c); if (k < 0 && c >= 32 && c != 127) r.Append(c); else if (how == 0 && k >= 0) r.Append(Like[k]); else if (how < 2 && k >= 0) r.Append('_'); } var t = r.ToString(); if (tail) t = t.TrimEnd('.', ' '); return Names.Reserved(t) ? "_" + t : t;
        }
        static string Percent(string s)
        {
            if (s.IndexOf('%') < 0) return s; var b = new List<byte>(); var r = new StringBuilder(); var enc = new UTF8Encoding(false, true); string raw = ""; void Out() { if (b.Count == 0) return; try { var t = enc.GetString(b.ToArray()); r.Append(t.Any(c => c < 32 || c == '/' || c == '\\') ? raw : t); } catch (ArgumentException) { r.Append(raw); } b.Clear(); raw = ""; }
            for (int i = 0; i < s.Length; i++) { if (s[i] == '%' && i + 2 < s.Length && byte.TryParse(s.Substring(i + 1, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out byte v)) { b.Add(v); raw += s.Substring(i, 3); i += 2; } else { Out(); r.Append(s[i]); } } Out(); return r.ToString();
        }
    }

    public static class Names
    {
        public static bool Reserved(string n) { int i = n.IndexOf('.'); var b = (i < 0 ? n : n.Substring(0, i)).TrimEnd(' '); if (b.Length < 3 || b.Length > 7) return false; b = b.ToUpperInvariant(); return b == "CON" || b == "PRN" || b == "AUX" || b == "NUL" || b == "CONIN$" || b == "CONOUT$" || b.Length == 4 && (b.StartsWith("COM") || b.StartsWith("LPT")) && (b[3] >= '1' && b[3] <= '9' || "¹²³".IndexOf(b[3]) >= 0); }
#if LINUX
        public static readonly StringComparer Same = StringComparer.Ordinal;
        public static string Bad(string n) => n.Length == 0 || n == "." || n == ".." ? "빈 이름" : n.IndexOf('/') >= 0 || n.IndexOf('\0') >= 0 ? "쓸 수 없는 글자" : Encoding.UTF8.GetByteCount(n) > 255 ? "너무 긴 이름" : null;
#else
        public static readonly StringComparer Same = StringComparer.OrdinalIgnoreCase; static readonly HashSet<char> No = new HashSet<char>(System.IO.Path.GetInvalidFileNameChars());
        /// <summary>이름으로 쓸 수 없는 까닭 (쓸 수 있으면 null)</summary>
        public static string Bad(string n) => n.Length == 0 || n.Trim('.', ' ').Length == 0 ? "빈 이름" : n.Any(No.Contains) ? "쓸 수 없는 글자" : n.EndsWith(".") || n.EndsWith(" ") ? "끝에 점 · 빈칸" : Reserved(n) ? "Windows 예약 이름" : n.Length > 255 ? "너무 긴 이름" : null;
#endif
        /// <summary>사람이 읽는 순서: 2 가 10 보다 앞</summary>
        public static int Natural(string a, string b)
        {
            int i = 0, j = 0; while (i < a.Length && j < b.Length)
            {
                char x = a[i], y = b[j]; if (x >= '0' && x <= '9' && y >= '0' && y <= '9')
                {
                    int p = i, q = j; while (p < a.Length && a[p] == '0') p++; while (q < b.Length && b[q] == '0') q++; int s = p, t = q; while (p < a.Length && a[p] >= '0' && a[p] <= '9') p++; while (q < b.Length && b[q] >= '0' && b[q] <= '9') q++; if (p - s != q - t) return p - s < q - t ? -1 : 1; for (; s < p; s++, t++) if (a[s] != b[t]) return a[s] < b[t] ? -1 : 1; i = p; j = q; continue;
                }
                x = char.ToUpperInvariant(x); y = char.ToUpperInvariant(y); if (x != y) return x < y ? -1 : 1; i++; j++;
            }
            int r = (a.Length - i).CompareTo(b.Length - j); return r != 0 ? r : string.CompareOrdinal(a, b);
        }
    }

    public static class Hangul
    {
        // 리눅스판은 나라별 자료를 뺀 실행기라 Normalize 가 한글 밖의 글자를 합치지 않음: 흔한 라틴 글자 · 일본어 탁점은 손으로
        static readonly Dictionary<char, string> Marks = new Dictionary<char, string> { ['\u0300'] = "AÀEÈIÌOÒUÙaàeèiìoòuù", ['\u0301'] = "AÁEÉIÍOÓUÚYÝCĆNŃSŚZŹaáeéiíoóuúyýcćnńsśzź", ['\u0302'] = "AÂEÊIÎOÔUÛaâeêiîoôuû", ['\u0303'] = "AÃNÑOÕaãnñoõ", ['\u0308'] = "AÄEËIÏOÖUÜaäeëiïoöuüyÿ", ['\u030A'] = "AÅaåUŮuů", ['\u030C'] = "CČSŠZŽEĚRŘNŇDĎTŤcčsšzžeěrřnňdďtť", ['\u0327'] = "CÇcçSŞsşTŢtţ", ['\u0306'] = "AĂaăGĞgğ", ['\u0328'] = "AĄaąEĘeę", ['\u030B'] = "OŐoőUŰuű" };
        static char Mark(char p, char c)
        {
            if (c == '\u3099') { if (p == 'う') return 'ゔ'; if (p == 'ウ') return 'ヴ'; return "かきくけこさしすせそたちつてとはひふへほカキクケコサシスセソタチツテトハヒフヘホ".IndexOf(p) >= 0 ? (char)(p + 1) : '\0'; } if (c == '\u309A') return "はひふへほハヒフヘホ".IndexOf(p) >= 0 ? (char)(p + 2) : '\0'; if (!Marks.TryGetValue(c, out var t)) return '\0'; for (int i = 0; i < t.Length; i += 2) if (t[i] == p) return t[i + 1]; return '\0';
        }
        /// <summary>풀어 쓴 한글(맥 이름)을 합침. 그 밖의 나라 글자도 될 때는 함께</summary>
        public static string Compose(string s)
        {
            if (!s.Any(c => c >= 0x300)) return s; var r = new StringBuilder(s.Length); foreach (char c in s)
            {
                if (r.Length > 0) { int p = r[r.Length - 1]; if (p >= 0x1100 && p <= 0x1112 && c >= 0x1161 && c <= 0x1175) { r[r.Length - 1] = (char)(0xAC00 + ((p - 0x1100) * 21 + (c - 0x1161)) * 28); continue; } if (p >= 0xAC00 && p <= 0xD7A3 && (p - 0xAC00) % 28 == 0 && c >= 0x11A8 && c <= 0x11C2) { r[r.Length - 1] = (char)(p + c - 0x11A7); continue; } if (c >= 0x300 && c < 0x330 || c == 0x3099 || c == 0x309A) { char m = Mark((char)p, c); if (m != 0) { r[r.Length - 1] = m; continue; } } } r.Append(c);
            }
            var t = r.ToString(); try { return t.Normalize(NormalizationForm.FormC); } catch (Exception ex) when (ex is ArgumentException || ex is PlatformNotSupportedException) { return t; }
        }
    }

    public static class Namer
    {
        /// <summary>파일 안을 읽어야 하는 단계가 있는지</summary>
        public static bool Needs(IEnumerable<Step> steps) => steps.Any(s => !s.Off && s.K != null && s.K.Needs(s));
        /// <summary>모든 단계를 차례로 적용해 New 를 채움. 잘못된 값(정규식 …)이 있는 단계는 건너뛰고 Error 에 까닭</summary>
        public static void Apply(IList<Step> steps, IList<Item> items, CancellationToken ct = default(CancellationToken))
        {
            var r = new Run { All = items, InDir = new int[items.Count] }; var n = new Dictionary<string, int>(Names.Same); for (int i = 0; i < items.Count; i++) { n.TryGetValue(items[i].Dir ?? "", out int k); r.InDir[i] = k; n[items[i].Dir ?? ""] = k + 1; items[i].Note = null; }
            var go = new List<(Step s, Func<Item, int, (string b, string e), (string b, string e)> f)>(); foreach (var s in steps) { s.Error = null; if (s.Off || s.K == null) continue; try { go.Add((s, s.K.Make(s, r))); } catch (ArgumentException ex) { s.Error = ex.Message; } }
            for (int i = 0; i < items.Count; i++)
            {
                if ((i & 255) == 0) ct.ThrowIfCancellationRequested(); var it = items[i]; var x = Kinds.Split(it.Name, it.IsDir); foreach (var (s, f) in go) if (s.Error == null) try { x = f(it, i, x); } catch (RegexMatchTimeoutException) { s.Error = I18n.T("정규식이 너무 오래 걸려 멈췄습니다"); } it.New = Kinds.Join(x.b, x.e);
            }
        }
        /// <summary>한 이름에만 (시험 · 명령 줄)</summary>
        public static string One(IList<Step> steps, Item it, int index = 0) { var l = new Item[index + 1]; for (int i = 0; i < index; i++) l[i] = new Item { Name = "x", Dir = it.Dir }; l[index] = it; Apply(steps, l); return it.New; }

        /// <summary>겹침 · 쓸 수 없는 이름을 찾아 Bad 에. there = 그 폴더에 지금 있는 이름들 (못 읽으면 null) · to = 모두 이 폴더로 보냄 · copy = 원본은 그대로 남음 · number = 겹치면 (2) 를 붙임. 고칠 수 없는 개수</summary>
        public static int Check(IList<Item> items, Func<string, HashSet<string>> there, string to = null, bool copy = false, bool number = false, CancellationToken ct = default(CancellationToken))
        {
            bool move = to != null || copy; var go = items.Where(i => i.New != null && (move || i.Changed)).ToList(); foreach (var i in items) i.Bad = null;
            var free = new Dictionary<string, HashSet<string>>(Names.Same); if (!copy) foreach (var i in go) { if (!free.TryGetValue(i.Dir, out var h)) free[i.Dir] = h = new HashSet<string>(Names.Same); h.Add(i.Name); }   // 비켜 줄 이름들
            var used = new Dictionary<string, Dictionary<string, Item>>(Names.Same); int bad = 0, n = 0; var next = new Dictionary<string, int>(Names.Same); foreach (var i in go)
            {
                if ((++n & 255) == 0) ct.ThrowIfCancellationRequested(); i.Bad = Names.Bad(i.New); if (i.Bad != null) { bad++; continue; } string d = to ?? i.Dir; if (!used.TryGetValue(d, out var u)) used[d] = u = new Dictionary<string, Item>(Names.Same); var on = there(d); free.TryGetValue(d, out var fr);
                bool Taken(string x) => on != null && on.Contains(x) && !(fr != null && fr.Contains(x)) && !(!copy && Names.Same.Equals(x, i.Name) && Names.Same.Equals(d, i.Dir)); bool twice = u.ContainsKey(i.New), had = !twice && Taken(i.New);
                if ((twice || had) && number) { var (b, e) = Kinds.Split(i.New, i.IsDir); string key = d + "|" + i.New; next.TryGetValue(key, out int k); if (k < 2) k = 2; string x; for (; ; k++) { x = Kinds.Join(b + " (" + k + ")", e); if (!u.ContainsKey(x) && !Taken(x)) break; } next[key] = k + 1; i.New = x; i.Bad = Names.Bad(x); if (i.Bad != null) { bad++; continue; } twice = had = false; }
                if (twice) { i.Bad = "같은 이름이 둘"; bad++; var o = u[i.New]; if (o.Bad == null) { o.Bad = i.Bad; bad++; } continue; } u[i.New] = i; if (had) { i.Bad = "이미 있는 이름"; bad++; }
            }
            return bad;
        }

        // ── 저장해 둔 묶음 ──
        public static string Write(IEnumerable<Step> steps) => MiniJson.Write(steps.Where(s => s.Kind != "list").Select(s => { var d = MiniJson.O("k", s.Kind); foreach (var kv in s.V) d["v." + kv.Key] = kv.Value; if (s.Off) d["off"] = true; return (object)d; }).ToList());
        public static List<Step> Read(string json)
        {
            var r = new List<Step>(); object j; try { j = MiniJson.Parse(json); } catch (FormatException) { return r; } foreach (var o in (MiniJson.Arr(j) ?? new List<object>()).Select(MiniJson.Obj).Where(o => o != null).Take(200)) { var k = MiniJson.Str(o, "k"); if (Kinds.Of(k) == null || k == "list") continue; var s = new Step(k) { Off = MiniJson.Bool(o, false, "off") }; foreach (var kv in o) if (kv.Key.StartsWith("v.") && kv.Value is string v) s.V[kv.Key.Substring(2)] = v; r.Add(s); } return r;
        }
        /// <summary>1.13 까지의 규칙 한 줄을 단계들로</summary>
        public static List<Step> Old(string name, string ext, string find, string with, bool rx, bool cs, bool all, int where, int cas, int start, int step, int digits)
        {
            var r = new List<Step>(); if (name != "[N]" || ext != "[E]") r.Add(new Step("pattern", "name", name, "ext", ext, "start", start.ToString(), "step", step.ToString(), "digits", digits.ToString())); if (find.Length > 0) r.Add(new Step("replace", "find", find, "with", with, "regex", rx ? "1" : "0", "case", cs ? "1" : "0", "first", all ? "0" : "1", "part", (where == 0 ? 2 : where == 1 ? 0 : 1).ToString()));
            void C(int how, int part) => r.Add(new Step("case", "how", how.ToString(), "part", part.ToString())); switch (cas) { case 1: C(0, 2); break; case 2: C(1, 2); break; case 3: C(0, 0); break; case 4: C(1, 0); break; case 5: C(0, 1); break; case 6: C(1, 1); break; case 7: C(2, 0); break; case 8: C(3, 0); break; } return r;
        }

        // ── 글 · 표 ──
        /// <summary>글로 고친 이름들을 단계로. 줄 수가 같으면 차례대로, '옛 이름 (탭) 새 이름' 이면 이름을 찾아서. 맞지 않으면 오류</summary>
        public static Step FromText(string text, IList<Item> items)
        {
            var l = text.Replace("\r\n", "\n").Replace('\r', '\n').TrimEnd('\n').Split('\n').ToList(); var s = new Step("list"); string Un(string x) => x.Length > 1 && x[0] == '"' && x[x.Length - 1] == '"' ? x.Substring(1, x.Length - 2).Replace("\"\"", "\"") : x;
            if (l.Count(x => x.IndexOf('\t') > 0) > l.Count / 2) { var by = items.GroupBy(i => i.Name, Names.Same).ToDictionary(g => g.Key, g => g.ToList(), Names.Same); int hit = 0; foreach (var x in l) { int k = x.IndexOf('\t'); if (k <= 0) continue; var v = Un(x.Substring(k + 1).Split('\t')[0].Trim()); if (v.Length > 0 && by.TryGetValue(Un(x.Substring(0, k).Trim()), out var q)) { foreach (var i in q) s.V[i.Path] = v; hit++; } } if (hit == 0) throw new FormatException(I18n.T("목록의 이름과 맞는 줄이 없습니다.")); return s; }
            if (l.Count != items.Count) throw new FormatException(I18n.F("줄이 {0}개인데 파일은 {1}개입니다. 한 줄에 이름 하나씩, 차례를 맞춰 주세요.", l.Count, items.Count)); for (int i = 0; i < l.Count; i++) { var v = Un(l[i].Trim()); if (v.Length > 0) s.V[items[i].Path] = v; } return s;
        }
        static string Cell(string s) => s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 || s.Length > 0 && "=+-@".IndexOf(s[0]) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        public static string Csv(IList<Item> items) { var b = new StringBuilder(); b.Append(Cell(I18n.T("폴더"))).Append(',').Append(Cell(I18n.T("지금 이름"))).Append(',').Append(Cell(I18n.T("새 이름"))).Append("\r\n"); foreach (var i in items) b.Append(Cell(i.Dir)).Append(',').Append(Cell(i.Name)).Append(',').Append(Cell(i.New ?? i.Name)).Append("\r\n"); return b.ToString(); }
        public static List<List<string>> Table(string t)
        {
            var r = new List<List<string>>(); var row = new List<string>(); var c = new StringBuilder(); bool q = false; if (t.StartsWith("\uFEFF")) t = t.Substring(1); string head = t.Split('\n')[0]; char sep = head.Count(x => x == '\t') > head.Count(x => x == ',') ? '\t' : head.Count(x => x == ';') > head.Count(x => x == ',') ? ';' : ',';
            for (int i = 0; i < t.Length; i++) { char x = t[i]; if (q) { if (x == '"') { if (i + 1 < t.Length && t[i + 1] == '"') { c.Append('"'); i++; } else q = false; } else c.Append(x); } else if (x == '"' && c.Length == 0) q = true; else if (x == sep) { row.Add(c.ToString()); c.Clear(); } else if (x == '\n' || x == '\r') { if (x == '\r' && i + 1 < t.Length && t[i + 1] == '\n') i++; row.Add(c.ToString()); c.Clear(); if (row.Any(z => z.Length > 0)) r.Add(row); row = new List<string>(); } else c.Append(x); } row.Add(c.ToString()); if (row.Any(z => z.Length > 0)) r.Add(row); return r;
        }
        /// <summary>표(CSV)에서: 칸이 셋이면 폴더 · 지금 이름 · 새 이름, 둘이면 지금 이름 · 새 이름, 하나면 차례대로</summary>
        public static Step FromCsv(string text, IList<Item> items)
        {
            var t = Table(text); if (t.Count == 0) throw new FormatException(I18n.T("빈 목록입니다.")); int w = t.Max(x => x.Count); if (w == 1) { var l = t.Select(x => x[0]).ToList(); if (l.Count == items.Count + 1) l.RemoveAt(0); return FromText(string.Join("\n", l), items); }
            var s = new Step("list"); var full = new Dictionary<string, Item>(Names.Same); foreach (var i in items) full[i.Path] = i; var by = items.GroupBy(i => i.Name, Names.Same).ToDictionary(g => g.Key, g => g.ToList(), Names.Same); int hit = 0; foreach (var x in t) { string d = w > 2 ? x[0] : null, a = x.ElementAtOrDefault(w > 2 ? 1 : 0), b = (x.ElementAtOrDefault(w > 2 ? 2 : 1) ?? "").Trim(); if (string.IsNullOrEmpty(a) || b.Length == 0) continue; if (!string.IsNullOrEmpty(d)) { if (full.TryGetValue(System.IO.Path.Combine(d, a), out var i)) { s.V[i.Path] = b; hit++; } } else if (by.TryGetValue(a, out var q)) { foreach (var i in q) s.V[i.Path] = b; hit++; } } if (hit == 0) throw new FormatException(I18n.T("목록의 이름과 맞는 줄이 없습니다.")); return s;
        }
    }
}
