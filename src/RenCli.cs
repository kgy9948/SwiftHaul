// 명령 줄: 이름 여러 개 바꾸기(rename) · 복사본 여러 개(copies). Windows · 리눅스 함께
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MapNow.Ren;
using NowKit;

namespace MapNow
{
    static class RenCli
    {
        public static readonly string[] Help =
        {
            "rename <파일 · 폴더>... [단계]... [--dry]", "이름 여러 개 바꾸기 — 단계를 적은 차례대로 적용. --dry = 미리보기만. 하나라도 안 되면 모두 그대로",
            "  --front <글>  --back <글>  --replace <찾을 글> <바꿀 글>  --regex <식> <바꿀 글>  --del <글>  --name <무늬>", "앞 · 뒤에 붙이기 · 바꾸기 · 지우기 · 새로 짓기 ([N] 이름 [C:3] 번호 [Taken] 찍은 날짜 [Camera] [Title] …)",
            "  --number <시작>  --pad <자릿수>  --brackets  --trim  --lower  --upper  --ext <확장자>  --date  --nfc  --percent", "번호 · 자릿수 · 괄호 안 지우기 · 빈칸 정리 · 소문자 · 대문자 · 확장자 · 찍은 날짜 앞에 · 한글 자모 합치기 · %XX 풀기",
            "  --recipe <저장한 이름>  --list <글 파일>  --csv <파일>", "앱에서 저장해 둔 단계 · 한 줄에 하나씩 적은 새 이름 · 표(지금 이름, 새 이름)",
            "  --tree  --sort name|time|size|ext  --to <폴더>  --copy  --suffix", "폴더 안의 파일 모두 · 순서 · 다른 폴더로 옮기며 · 복사본으로 · 겹치면 (2)",
            "rename --history | --undo", "지난 이름 바꾸기 보기 · 마지막 것 되돌리기",
            "copies <파일 · 폴더>... -n <개수> [--to <폴더>] [--name <무늬>] [--each]", "복사본 여러 개 만들기 (무늬 기본 \"[N] ([C])\", --each = 폴더 하나씩에)",
        };
        /// <summary>--a 값 을 적은 차례대로 단계로 바꿈</summary>
        static List<Step> Steps(List<string> a, List<string> rest)
        {
            var r = new List<Step>(); for (int i = 0; i < a.Count; i++)
            {
                string Next() { if (i + 1 >= a.Count) throw new ArgumentException(I18n.F("값이 없습니다: {0}", a[i])); return a[++i]; } Step S(string k, params string[] kv) { var s = new Step(k, kv); r.Add(s); return s; } switch (a[i].ToLowerInvariant())
                {
                    case "--front": S("front", "text", Next()); break; case "--back": S("back", "text", Next()); break; case "--replace": { var f = Next(); S("replace", "find", f, "with", Next()); break; } case "--regex": { var f = Next(); S("replace", "find", f, "with", Next(), "regex", "1"); break; } case "--del": S("del", "text", Next()); break; case "--name": S("pattern", "name", Next()); break; case "--number": { var v = Next(); if (!int.TryParse(v, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _)) throw new ArgumentException(I18n.F("수가 아닙니다: {0}", v)); S("number", "start", v, "digits", Math.Max(1, v.TrimStart('-').Length).ToString()); break; } case "--pad": { var v = Next(); if (!int.TryParse(v, out int n) || n < 1 || n > 12) throw new ArgumentException(I18n.F("수가 아닙니다: {0}", v)); S("pad", "digits", v); break; }
                    case "--brackets": S("bracket"); break; case "--trim": S("trim"); break; case "--lower": S("case", "how", "0", "part", "2"); break; case "--upper": S("case", "how", "1", "part", "2"); break; case "--ext": S("ext", "text", Next()); break; case "--date": S("date"); break; case "--nfc": S("nfc"); break; case "--percent": S("percent"); break; case "--safe": S("safe"); break; case "--recipe": { var n = Next(); var l = Recipes.Get(n); if (l == null) throw new ArgumentException(I18n.F("저장해 둔 단계가 없습니다: {0}", n)); r.AddRange(l); break; } case "--list": case "--csv": { var k = a[i].ToLowerInvariant(); var f = Next(); r.Add(new Step("list") { Error = k + "|" + f }); break; } default: rest.Add(a[i]); break;
                }
            }
            return r;
        }
        public static int Rename(List<string> a)
        {
            foreach (var s in Runner.Recover()) Cli.Err(s); bool hist = Cli.Flag(a, "--history"), undo = Cli.Flag(a, "--undo"); if (hist || undo)
            {
                var l = Runner.Past(); if (hist) { if (Cli.Json) Cli.JsonOut(l.Select(d => (object)MiniJson.O("id", d.Id, "time", d.Time.ToString("o"), "count", d.Count, "title", d.Title, "state", d.State)).ToList()); else if (l.Count == 0) Cli.Out(I18n.T("아직 바꾼 것이 없습니다")); else Cli.Table(new[] { I18n.T("시각"), I18n.T("개수"), I18n.T("상태"), I18n.T("이름") }, l.Select(d => (IList<string>)new[] { d.Time.ToString("yyyy-MM-dd HH:mm"), d.Count.ToString(), I18n.T(d.State == "undone" ? "되돌림" : "바꿈"), d.Title }).ToList()); return 0; }
                var x = l.FirstOrDefault(d => d.State == "done"); if (x == null) { Cli.Err(I18n.T("되돌릴 것이 없습니다.")); return 1; } var bad = Runner.Undo(x); foreach (var b in bad) Cli.Err("! " + b); if (Cli.Json) Cli.JsonOut(MiniJson.O("undone", x.Count - bad.Count, "failed", bad.Cast<object>().ToList())); else Cli.Out(I18n.F("{0}개를 원래 이름으로 되돌렸습니다.", x.Count - bad.Count)); return bad.Count > 0 ? 3 : 0;
            }
            bool dry = Cli.Flag(a, "--dry"), tree = Cli.Flag(a, "--tree"), copy = Cli.Flag(a, "--copy"), two = Cli.Flag(a, "--suffix"); string to = Cli.Opt(a, "--to"), sort = Cli.Opt(a, "--sort"); var rest = new List<string>(); List<Step> steps; try { steps = Steps(a, rest); } catch (ArgumentException ex) { Cli.Err(ex.Message); return 2; } var un = rest.FirstOrDefault(x => x.StartsWith("--") && !File.Exists(x) && !Directory.Exists(x)); if (un != null) { Cli.Err(I18n.F("모르는 옵션: {0}", un)); return 2; } if (rest.Count == 0 || steps.Count == 0) { Cli.Err(I18n.T("파일과 바꿀 방법을 주세요. 예: swifthaul rename *.jpg --replace IMG_ 여행_ --dry")); return 2; } if (sort != null && !new[] { "name", "time", "size", "ext" }.Contains(sort)) { Cli.Err(I18n.F("모르는 옵션: {0}", "--sort " + sort)); return 2; }
            var files = new List<string>(); foreach (var p in rest) { int k = p.LastIndexOfAny(new[] { '\\', '/' }); string n = p.Substring(k + 1); if (n.IndexOfAny(new[] { '*', '?' }) >= 0) { string d = k < 0 ? "." : p.Substring(0, k + 1); if (Directory.Exists(d)) files.AddRange(Directory.GetFiles(d, n)); } else files.Add(p); } var se = new Session(); se.Put(Runner.Load(files, tree), true); if (se.Items.Count == 0) { Cli.Err(I18n.F("찾을 수 없음: {0}", string.Join(", ", rest.Take(3)))); return 2; } if (sort != null) se.Arrange(sort, false); foreach (var s in steps) { if (s.Kind == "list" && s.Error != null) { var q = s.Error.Split(new[] { '|' }, 2); try { var t = File.ReadAllText(q[1]); se.Steps.Add(q[0] == "--csv" ? Namer.FromCsv(t, se.Items) : Namer.FromText(t, se.Items)); } catch (FormatException ex) { Cli.Err(ex.Message); return 2; } } else se.Steps.Add(s); }
            se.Mode = copy ? 2 : to != null ? 1 : 0; se.Dest = to != null ? Path.GetFullPath(to) : ""; var (n2, bad2) = Session.Calc(se.Items, se.Steps, se.Mode, se.Dest, two, se.There, default(System.Threading.CancellationToken)); var er = se.Steps.FirstOrDefault(s => s.Error != null); if (er != null) { Cli.Err(I18n.T("이 단계를 쓸 수 없습니다") + ": " + er.Error); return 2; }
            if (dry || bad2 > 0) { if (Cli.Json) Cli.JsonOut(MiniJson.O("changes", n2, "problems", bad2, "items", se.Items.Select(i => (object)MiniJson.O("path", i.Path, "new", i.New, "problem", i.Bad == null ? null : I18n.T(i.Bad), "note", i.Note == null ? null : I18n.T(i.Note))).ToList())); else { foreach (var i in se.Items.Where(i => i.Changed || i.Bad != null)) Cli.Out((i.Bad != null ? "! " : "  ") + i.Name + "  →  " + i.New + (i.Bad != null ? "   [" + I18n.T(i.Bad) + "]" : "")); Cli.Out(I18n.F("{0}개 중 {1}개가 바뀝니다", se.Items.Count, n2) + (bad2 > 0 ? " · " + I18n.F("문제 {0}개", bad2) : "")); } return bad2 > 0 ? 3 : 0; }
            if (se.Mode > 0) { var l = se.Jobs(); if (l.Count == 0) return 0; string root = se.Dest.Length > 0 ? se.Dest : Path.GetDirectoryName(l[0].dst); return Follower.Go(new JobSpec { Op = copy ? OpKind.Copy : OpKind.Move }.At(l, root)); }
            var r = Runner.Run(Runner.Pairs(se.Items)); foreach (var b in r.Bad.Take(30)) Cli.Err("! " + b.path + ": " + b.why); if (Cli.Json) Cli.JsonOut(MiniJson.O("renamed", r.Count, "failed", r.Bad.Select(b => (object)MiniJson.O("path", b.path, "error", b.why)).ToList(), "id", r.Log?.Id)); else if (r.Ok) Cli.Out(I18n.F("{0}개의 이름을 바꿨습니다.", r.Count) + (r.Count > 0 ? "  " + I18n.T("되돌리기: swifthaul rename --undo") : "")); else Cli.Err(I18n.T("바꿀 수 없는 것이 있어 모두 원래 이름으로 두었습니다.")); return r.Ok ? 0 : 3;
        }
        public static int Many(List<string> a)
        {
            bool each = Cli.Flag(a, "--each"), dry = Cli.Flag(a, "--dry"); string n = Cli.Opt(a, "-n"), to = Cli.Opt(a, "--to"), name = Cli.Opt(a, "--name"); if (n == null || !int.TryParse(n, out int k) || k < 1 || k > Copies.Max || a.Count == 0) { Cli.Err(I18n.T("파일과 개수를 주세요. 예: swifthaul copies 표지.psd -n 5")); return 2; } var no = a.FirstOrDefault(p => !File.Exists(p) && !Directory.Exists(p)); if (no != null) { Cli.Err(I18n.F("찾을 수 없음: {0}", no)); return 2; } var src = a.Select(Path.GetFullPath).ToList(); string d = Path.GetFullPath(to ?? Path.GetDirectoryName(src[0])); if (!Directory.Exists(d)) Directory.CreateDirectory(d);
            var s = new CopySpec { Count = k, Each = each }; if (name != null) { s.Name = name; s.Folder = name; } var l = Copies.Plan(src, d, s); if (dry) { if (Cli.Json) Cli.JsonOut(l.Select(p => (object)MiniJson.O("from", p.src, "to", p.dst)).ToList()); else foreach (var p in l) Cli.Out(p.dst); return 0; } return Follower.Go(new JobSpec().At(l, d));
        }
    }
}
