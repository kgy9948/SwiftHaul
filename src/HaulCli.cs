// 명령 줄: 공간 보기 · 자리 남기고 옮기기 · 중단된 작업 이어 하기 (Windows · 리눅스 함께)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NowKit;

namespace MapNow
{
    static class HaulCli
    {
        public static readonly string[] Help =
        {
            "space <드라이브 · 폴더> [-n 20] [--files]", "무엇이 자리를 차지하는지 큰 것부터 (--files = 큰 파일)",
            "relocate <폴더> <다른 드라이브의 폴더>", "자리 남기고 옮기기: 옮긴 뒤 앞의 자리에 연결을 남김. 프로그램은 앞의 경로 그대로 씀",
            "relocate --list | --back <앞의 폴더> | --mend <앞의 폴더>", "옮겨 둔 폴더 보기 · 도로 가져오기 · 연결 다시 만들기",
            "resume [--list | --clean]", "전원이 나가거나 드라이브가 빠져 멈춘 복사 · 이동을 이어서 (--clean = 쓰다 만 것만 치움)",
        };
        public static int Space(List<string> a)
        {
            bool files = Cli.Flag(a, "--files"); string ns = Cli.Opt(a, "-n"); int n = 20; if (ns != null && (!int.TryParse(ns, out n) || n < 1)) { Cli.Err(I18n.F("알 수 없는 명령: {0}", ns)); return 2; } if (a.Count != 1) { Cli.Err(I18n.T("볼 드라이브나 폴더를 주세요. 예: swifthaul space C:\\")); return 2; }
            string root = Path.GetFullPath(a[0].EndsWith(":") ? a[0] + "\\" : a[0]); if (!Fs.IsDir(root)) { Cli.Err(I18n.F("찾을 수 없음: {0}", root)); return 2; } var s = SpaceScan.Run(root, default(System.Threading.CancellationToken), x => { if (!Cli.Quiet && !Cli.Json) Cli.Progress(I18n.F("훑는 중 · 파일 {0}개 · {1}", x.Files.ToString("N0"), Kit.Size(x.Bytes))); }); Cli.ProgressEnd();
            var rows = files ? s.Big.Take(n).Select(f => (path: f.path, f.size, n: 1L, dir: false)).ToList() : (s.Root.Subs ?? new List<SpaceDir>()).Take(n).Select(d => (path: d.Path, size: d.Size, n: d.Files, dir: true)).ToList();
            if (Cli.Json) { Cli.JsonOut(MiniJson.O("path", root, "size", (double)s.Root.Size, "files", (double)s.Root.Files, "denied", (double)s.Denied, "items", rows.Select(r => { var (h, w) = SpaceHint.Of(r.path, r.dir, r.size); return (object)MiniJson.O("path", r.path, "size", (double)r.size, "files", (double)r.n, "hint", h.ToString().ToLowerInvariant(), "about", w); }).ToList())); return 0; }
            Cli.Table(new[] { I18n.T("크기"), I18n.T("파일"), I18n.T("경로"), I18n.T("무엇인가요") }, rows.Select(r => { var (h, w) = SpaceHint.Of(r.path, r.dir, r.size); return (IList<string>)new[] { Kit.Size(r.size), r.n.ToString("N0"), Safe.Show(r.path), (SpaceHint.Word(h) + (w.Length > 0 ? " · " + w : "")).Trim(' ', '·') }; }).ToList()); Cli.Out(I18n.F("모두 {0} · 파일 {1}개", Kit.Size(s.Root.Size), s.Root.Files.ToString("N0")) + (s.Denied > 0 ? " · " + I18n.F("열 수 없는 폴더 {0}개는 빠졌습니다.", s.Denied) : "")); return 0;
        }
        public static int Relocate(List<string> a)
        {
            bool list = Cli.Flag(a, "--list"), back = Cli.Flag(a, "--back"), mend = Cli.Flag(a, "--mend"); foreach (var s in Moves.Recover()) Cli.Out(s);
            if (list || a.Count == 0) { var l = Moves.All; if (Cli.Json) { Cli.JsonOut(l.Select(x => (object)MiniJson.O("from", x.From, "to", x.To, "size", (double)x.Size, "files", (double)x.Files, "state", Moves.StateOf(x).ToString().ToLowerInvariant())).ToList()); return 0; } if (l.Count == 0) Cli.Out(I18n.T("옮겨 둔 폴더가 없습니다.")); else Cli.Table(new[] { I18n.T("앞의 자리"), I18n.T("옮긴 곳"), I18n.T("크기"), I18n.T("상태") }, l.Select(x => (IList<string>)new[] { x.From, x.To, Kit.Size(x.Size), Moves.StateText(x) }).ToList()); return 0; }
            if (back || mend)
            {
                if (a.Count != 1) { Cli.Err(I18n.T("앞의 폴더를 주세요.")); return 2; } string p = Fs.Trim(Path.GetFullPath(a[0])); var x = Moves.All.FirstOrDefault(m => string.Equals(m.From, p, Fs.Case)); if (x == null) { Cli.Err(I18n.F("옮겨 둔 폴더가 아닙니다: {0}", p)); return 2; } if (mend) { Moves.Mend(x); Cli.Out(Moves.StateText(x)); return 0; } return Follower.Go(Moves.BackSpec(x));
            }
            if (a.Count != 2) { Cli.Err(I18n.T("옮길 폴더와 옮길 곳을 주세요. 예: swifthaul relocate C:\\게임\\이름 D:\\옮긴 폴더")); return 2; } var w = Moves.Why(a[0], a[1]); if (w != null) { Cli.Err(w); return 3; } var n = Fs.Warn(Path.GetFullPath(a[1])); if (n != null) Cli.Err(n); return Follower.Go(Moves.Spec(a[0], a[1]));
        }
        public static int Resume(List<string> a)
        {
            bool list = Cli.Flag(a, "--list"), clean = Cli.Flag(a, "--clean"); var l = Unfinished.All(); if (list || Cli.Json && !clean && l.Count == 0) { if (Cli.Json) Cli.JsonOut(l.Select(x => (object)MiniJson.O("id", x.Tag, "op", x.Spec.Op.ToString().ToLowerInvariant(), "src", x.Spec.Sources.Cast<object>().ToList(), "dest", x.Spec.Dest, "started", x.Started.ToString("o"), "block", x.Block)).ToList()); else if (l.Count == 0) Cli.Out(I18n.T("끝나지 못한 작업이 없습니다.")); else foreach (var x in l) Cli.Out(x.Started.ToLocalTime().ToString("yyyy-MM-dd HH:mm") + "  " + x.Title + (x.Block is string b ? "  — " + b : "")); return 0; }
            if (l.Count == 0) { Cli.Out(I18n.T("끝나지 못한 작업이 없습니다.")); return 0; } if (clean) { int n = l.Sum(Unfinished.Drop); Cli.Out(I18n.F("쓰다 만 파일 {0}개를 치웠습니다.", n)); return 0; } int rc = 0; foreach (var x in l) { if (x.Block is string b) { Cli.Err(x.Title + " — " + b); rc = 3; continue; } if (!Cli.Json) Cli.Out(x.Title); int r = Follower.Go(Unfinished.Take(x)); if (r != 0) rc = r; } return rc;
        }
    }
}
