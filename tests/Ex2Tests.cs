// 1.11.1 SwiftExplorer: 목록 보기의 열 · 이름 색 · 천천히 두 번 눌러 이름 바꾸기 · 왼쪽 칸의 휴대폰 · 서버 · 모음 · 태그 · 작업 표시줄 목록 · 여는 단축키 · 폴더 여는 곳 · 두 화면 비교
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using NowKit;
namespace MapNow
{
    static partial class Tests
    {
        const BindingFlags Pv = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static object Do_(object o, string m, params object[] a) => o.GetType().GetMethod(m, Pv).Invoke(o, a); static T Val_<T>(object o, string f) { for (var t = o.GetType(); t != null; t = t.BaseType) { var x = t.GetField(f, Pv); if (x != null) return (T)x.GetValue(o); var p = t.GetProperty(f, Pv); if (p != null) return (T)p.GetValue(o); } throw new Exception(f); }
        static FileGrid Grid_(GridView v, int n, Size s) { var g = new FileGrid { Ex = true, Size = s, View = v }; var _ = g.Handle; g.SetItems(Enumerable.Range(0, n).Select(i => new VItem { Name = "f" + i.ToString("000") + ".txt", Path = @"C:\t\f" + i.ToString("000") + ".txt", Size = i, Time = new DateTime(2026, 1, 1) }).ToList(), null, false); return g; }
        static void T_Ex2List()
        {
            using (var g = Grid_(GridView.Brief, 100, new Size(700, 400))) using (var b = new Bitmap(700, 400))
            {
                Rectangle C(int i) => (Rectangle)Do_(g, "Cell", i); int rows = Val_<int>(g, "PageRows"); Eq("위에서 아래로", C(1).X == C(0).X && C(1).Y > C(0).Y, true); Eq("다 차면 옆 열로", C(rows).X > C(0).X && C(rows).Y == C(0).Y, true); Eq("열은 창 안에 겹치지 않게", C(rows).X, C(0).Right); var p = C(rows + 2); Eq("누른 자리", Do_(g, "HitItem", new Point(p.X + 20, p.Y + 5)), rows + 2); g.DrawToBitmap(b, new Rectangle(0, 0, 700, 400));
                void K(Keys k) => Do_(g, "OnKeyDown", new KeyEventArgs(k)); g.GoTo("f000.txt"); K(Keys.Right); Eq("오른쪽 = 옆 열", g.Current.Name, "f" + rows.ToString("000") + ".txt"); K(Keys.Down); Eq("아래 = 다음", g.Current.Name, "f" + (rows + 1).ToString("000") + ".txt"); K(Keys.Left); K(Keys.Up); Eq("왼쪽 · 위", g.Current.Name, "f000.txt"); K(Keys.Left); Eq("맨 왼쪽에서는 그대로", g.Current.Name, "f000.txt"); K(Keys.End); Eq("끝", g.Current.Name, "f099.txt"); Eq("끝이 보임", C(99).Right <= 700 + C(0).Width && C(99).X >= 0, true); K(Keys.Right); Eq("맨 오른쪽에서는 그대로", g.Current.Name, "f099.txt"); K(Keys.Home); K(Keys.Shift | Keys.Down); K(Keys.Shift | Keys.Right); Eq("Shift 로 이어 고르기", g.Targets().Count, rows + 2);
                Eq("가로 막대", Val_<HScrollBar>(g, "_hb").Visible || !g.Visible, true); g.View = GridView.Small; g.Apply(true); Eq("작은 아이콘은 옆으로", C(1).Y == C(0).Y && C(1).X > C(0).X, true); g.View = GridView.Brief; g.SetItems(new List<VItem>(), null, false); g.DrawToBitmap(b, new Rectangle(0, 0, 700, 400)); K(Keys.Down); Eq("빈 폴더", g.Targets().Count, 0);
            }
            using (var g = Grid_(GridView.Details, 3, new Size(700, 300)))
            {
                var zip = new VItem { Name = "a.zip", Path = @"C:\t\a.zip" }; Kit.Set("ex.colors", null); g.ReColor(); Eq("이름은 보통 글씨 색", Do_(g, "Dye", zip) == null, true); FileGrid.Colored = true; g.ReColor(); Eq("고르면 종류마다 색", Equals(Do_(g, "Dye", zip), Rules.ColorOf(zip)), true); FileGrid.Colored = false; g.Ex = false; Eq("SwiftCommand 는 그대로", Equals(Do_(g, "Dye", zip), Rules.ColorOf(zip)), true); Kit.Set("ex.colors", null);
            }
        }
        static void T_Ex2Typing()
        {
            using (var g = Grid_(GridView.Details, 5, new Size(700, 300)))
            {
                List<VItem> L(params string[] n) => n.Select(x => new VItem { Name = x, Path = @"C:\t\" + x, Time = new DateTime(2026, 1, 1) }).ToList(); g.SetItems(L("b.txt", "c.txt"), null, false); g.GoTo("c.txt"); g.BeginRename(); var ed = Val_<TextBox>(g, "_ed"); ed.Text = "치던 이름"; int y = ed.Top; g.SetItems(L("a.txt", "b.txt", "c.txt"), null, true); Eq("다른 파일이 생겨도 치던 이름 그대로", Val_<TextBox>(g, "_ed")?.Text, "치던 이름"); Eq("자기 줄을 따라감", ed.Top > y, true); Eq("고칠 것도 그것", Val_<VItem>(g, "_edItem").Name, "c.txt"); g.SetItems(L("a.txt", "b.txt"), null, true); Eq("그 파일이 사라지면 닫힘", Val_<TextBox>(g, "_ed") == null, true); g.GoTo("b.txt"); g.BeginRename(); g.SetItems(L("x.txt"), null, false); Eq("다른 폴더로 가면 닫힘", Val_<TextBox>(g, "_ed") == null, true);
            }
        }
        static void T_Ex2Places()
        {
            Kit.Set("tags.known", null); Tags.Seen(new[] { "여름", " 가족 ", "" }); Tags.Seen(new[] { "가족" }); Eq("태그 기억", string.Join(",", Tags.Known), "가족,여름"); Eq("태그의 자리", Tags.Loc("여름"), "find:pc:|tag:\"여름\""); Sets.Add("모둠", new string[0]); var was = Vfs.DeviceCache; Vfs.DeviceCache = new List<(string, string)> { ("전화 · 내장", "mtp:전화") }; string d = Dir_("왼쪽"); FmState.Hold = true; using (var f = new Form()) try
            {
                var w = new ExWin(); w.Tabs.Add(ExTab.At(d)); var x = new Explorer(f, w) { Dock = DockStyle.Fill }; f.Controls.Add(x); var _ = f.Handle; ClientNow.Sites.All.Add(new ClientNow.Site { Name = "연습 서버", Path = "/집" }); var tr = x.F.Tree; tr.Reload(); var l = ((System.Collections.IEnumerable)Val_<object>(tr, "_roots")).Cast<object>().Select(n => Val_<string>(n, "Kind") + "=" + Val_<string>(n, "Loc")).ToList(); foreach (var s in new[] { "phone=mtp:전화", "server=net:연습 서버|/집", "set=set:모둠", "tag=" + Tags.Loc("여름") }) Eq("왼쪽 칸에 " + s, l.Contains(s), true); Tags.Forget("여름"); Eq("태그 빼기", string.Join(",", Tags.Known), "가족");
            }
            finally { FmState.Hold = false; Vfs.DeviceCache = was; ClientNow.Sites.All.RemoveAll(s => s.Name == "연습 서버"); Sets.Drop("모둠"); Kit.Set("tags.known", null); }
        }
        static void T_Ex2Jump()
        {
            var fav = Kit.Get("fm.favs", ""); var rec = Kit.Get("fm.recent", ""); try
            {
                Kit.Set("fm.favs", "일\tC:\\일\nnet:s|/a\nD:\\"); Kit.Set("fm.recent", "C:\\일\nC:\\최근\nadb:S:/x"); var (p, r, t) = JumpList.Data(); Eq("고정: 이 PC 의 폴더만", string.Join(";", p.Select(x => x.Title + "|" + x.Args)), "일|--explore \"C:\\일\";" + Vfs.Title("D:\\") + "|--explore \"D:\\\\\""); Eq("최근: 고정에 있는 것은 빼고", string.Join(";", r.Select(x => x.Title)), "최근"); Eq("할 일", string.Join(";", t.Select(x => x.Args)), "--explore --new;--search;--mv;--command;--explore");
                Eq("Windows 가 받아들이는 모양 (만들어 보기만 하고 버림)", Vfs.Sta(() => JumpList.Put("NAMU.LABS.SwiftHaul.test", false)) >= 1, true); Eq("명령 줄: 드라이브", Program.Text(new[] { "D:\"" }) + "|" + Program.Text(new[] { "--new", @"C:\가 나" }), @"D:\|C:\가 나");
            }
            finally { Kit.Set("fm.favs", fav); Kit.Set("fm.recent", rec); }
        }
        static void T_Ex2Target()
        {
            const string C = @"Software\Classes\", exe = @"C:\앱\SwiftHaul.exe"; string Cm(MemReg r) => r.Get(C + @"Directory\shell\swifthaul\command", "") + " / " + r.Get(C + @"CLSID\{52205fd8-5dfb-447d-801a-d0b52f2e83e1}\shell\opennewwindow\command", ""); try
            {
                var r = new MemReg(); FolderHandler.Store = r; r.Set(C + @"Directory\shell", "", "other"); string was = r.ToString(); Eq("기본은 SwiftExplorer, 꺼짐", FolderHandler.Target.Id + FolderHandler.FoldersOn, "exploreFalse"); FolderHandler.SetFolders(true, exe); FolderHandler.SetWinE(true, exe); Eq("SwiftExplorer 로", Cm(r), $"\"{exe}\" --explore \"%1\" / \"{exe}\" --explore"); FolderHandler.SetTarget(Modes.Command, exe); Eq("SwiftCommand 로 바꿈", Cm(r) + FolderHandler.Target.Id, $"\"{exe}\" open \"%1\" / \"{exe}\" --commandcommand"); Kit.Set("fm.openwith", null); Eq("앞 버전에서 켠 것은 그대로 SwiftCommand", FolderHandler.Target.Id, "command"); FolderHandler.Sync(@"D:\새\SwiftHaul.exe"); Eq("옮겨도 여는 곳은 그대로", Cm(r).Contains("open \"%1\"") && Cm(r).Contains("D:\\새"), true); FolderHandler.SetTarget(Modes.Explorer, exe); FolderHandler.SetTarget(Modes.Command, exe); FolderHandler.Remove(); Eq("몇 번을 바꿔도 끄면 처음과 같음", r.ToString(), was);
                FolderHandler.SetTarget(Modes.Explorer, exe); Eq("꺼진 채로 고르기만 하면 아무것도 적지 않음", r.ToString(), was);
            }
            finally { FolderHandler.Store = null; Kit.Set("fm.openwith", null); }
        }
        static void T_Ex2Compare()
        {
            string d = Dir_("비교"), a = d + @"\가", b = d + @"\나"; F_(a + @"\같음.txt", "1"); F_(b + @"\같음.txt", "1"); F_(a + @"\하나.txt", "1"); F_(a + @"\새것.txt", "22"); F_(b + @"\새것.txt", "1"); var t0 = new DateTime(2026, 1, 1); foreach (var p in new[] { a + @"\같음.txt", b + @"\같음.txt", b + @"\새것.txt" }) File.SetLastWriteTime(p, t0); FmState.Hold = true; using (var f = new Form { Size = new Size(1100, 700), StartPosition = FormStartPosition.Manual, Location = new Point(-9000, -9000) }) try
            {
                var w = new ExWin(); w.Tabs.Add(ExTab.At(a)); w.Tabs[0].Split(new FTab { Loc = b }, false, false); var x = new Explorer(f, w) { Dock = DockStyle.Fill }; f.Controls.Add(x); var h = f.Handle; foreach (Control c in new Control[] { x, x.F, x.F.Panes[0], x.F.Panes[1], x.F.Panes[0].Grid, x.F.Panes[1].Grid }) { var _ = c.Handle; } var G = x.F.Panes.Select(p => p.Grid).ToArray(); x.F.Panes[0].Show_(false); x.F.Panes[1].Show_(false); Pump_(() => G[0].AllItems.Count == 3 && G[1].AllItems.Count == 2); int M(int s) => x.F.Marks[s]?.Count ?? -1;
                Eq("꺼진 것이 기본", M(0), -1); x.F.Run("cmp.live"); Pump_(() => M(0) >= 0); Eq("다른 것에 색", M(0) + "/" + M(1), "2/1"); x.F.Run("cmp.pick"); Eq("다른 것 고르기: 더 옛것은 빼고", G[0].Marked.Count + "/" + G[1].Marked.Count, "2/0"); F_(b + @"\하나.txt", "1"); File.SetLastWriteTime(b + @"\하나.txt", File.GetLastWriteTime(a + @"\하나.txt")); x.F.Panes[1].Reload(); Pump_(() => M(0) == 1); Eq("파일이 바뀌면 다시 견줌", M(0) + "/" + M(1), "1/1"); x.F.Run("cmp.live"); Pump_(() => M(0) < 0); Eq("끄면 색이 사라짐", M(0) + "/" + M(1), "-1/-1");
                x.F.Run("cmp.live"); Pump_(() => M(0) >= 0); x.Join(); Pump_(() => M(0) < 0); Eq("하나로 합치면 끝", M(0), -1); x.Add(b); Eq("다른 탭에는 걸리지 않음", x.Now.St.Cmp + "" + M(0), "False-1");
            }
            finally { FmState.Hold = false; ExStore.Closed.Clear(); }
        }
        static void T_Ex2AdminAndFixes()
        {
            // 1. --relaunch <pid> 인자 분리
            var rest = Program.StripRelaunch(new[] { "--relaunch", "4242", "--explore", @"C:\폴더" }, out int rpid);
            Eq("재시작 PID 분리", rpid + "|" + string.Join(",", rest), @"4242|--explore,C:\폴더");
            var rest0 = Program.StripRelaunch(new[] { "--explore" }, out int rpid0);
            Eq("재시작 인자 없음", rpid0 + "|" + string.Join(",", rest0), "0|--explore");

            // 2. 관리자 실행 판별 및 호스트 프로그램 해석 (가상 폴더에서도 파일 부모 폴더를 작업 폴더로)
            string d = Dir_("관리자실행");
            foreach (var n in new[] { "app.exe", "run.ps1", "pkg.msi", "patch.msp", "cfg.reg", "job.vbs", "note.txt" }) F_(d + @"\" + n, "x");
            Directory.CreateDirectory(d + @"\하위");
            Links.Create(0, d + @"\ps바로가기.lnk", d + @"\run.ps1");
            Links.Create(0, d + @"\글바로가기.lnk", d + @"\note.txt");
            Links.Create(0, d + @"\폴더바로가기.lnk", d + @"\하위");
            Eq("관리자 실행 가능 파일 판별",
                string.Join(",", new[] { "app.exe", "run.ps1", "pkg.msi", "cfg.reg", "job.vbs", "ps바로가기.lnk", "note.txt", "글바로가기.lnk", "폴더바로가기.lnk" }.Select(n => Fm.CanRunAdmin(It(d + @"\" + n)))),
                "True,True,True,True,True,True,False,False,False");
            var rExe = Fm.ResolveRunAdmin(d + @"\app.exe");
            Eq("exe 관리자 해석", rExe.file + "|" + rExe.dir, d + @"\app.exe|" + d);
            var rPs1 = Fm.ResolveRunAdmin(d + @"\run.ps1");
            Eq("ps1 관리자 해석", Path.GetFileName(rPs1.file).ToLowerInvariant() + "|" + rPs1.args.Contains("-ExecutionPolicy Bypass -File") + "|" + rPs1.dir, "powershell.exe|True|" + d);
            var rMsi = Fm.ResolveRunAdmin(d + @"\pkg.msi");
            Eq("msi 관리자 해석", Path.GetFileName(rMsi.file).ToLowerInvariant() + "|" + rMsi.args.StartsWith("/i ") + "|" + rMsi.dir, "msiexec.exe|True|" + d);
            var rMsp = Fm.ResolveRunAdmin(d + @"\patch.msp");
            Eq("msp 관리자 해석", Path.GetFileName(rMsp.file).ToLowerInvariant() + "|" + rMsp.args.StartsWith("/p ") + "|" + rMsp.dir, "msiexec.exe|True|" + d);
            var rReg = Fm.ResolveRunAdmin(d + @"\cfg.reg");
            Eq("reg 관리자 해석", Path.GetFileName(rReg.file).ToLowerInvariant() + "|" + rReg.dir, "regedit.exe|" + d);
            var rVbs = Fm.ResolveRunAdmin(d + @"\job.vbs");
            Eq("vbs 관리자 해석", Path.GetFileName(rVbs.file).ToLowerInvariant() + "|" + rVbs.dir, "wscript.exe|" + d);
            var rLnk = Fm.ResolveRunAdmin(d + @"\ps바로가기.lnk");
            Eq("ps1 바로 가기 관리자 해석", Path.GetFileName(rLnk.file).ToLowerInvariant() + "|" + rLnk.dir, "powershell.exe|" + d);

            // 3. 터미널(일반 · 관리자) 및 주소 표시줄 빠른 셸 해석
            var tCmd = Fm.ResolveTerm("cmd", @"C:\가 나\", true);
            Eq("관리자 CMD 폴더 고정", Path.GetFileName(tCmd.file).ToLowerInvariant() + "|" + tCmd.args + "|" + tCmd.admin, @"cmd.exe|/d /k cd /d ""C:\가 나""|True");
            var tRoot = Fm.ResolveTerm("cmd", @"C:\", true);
            Eq("관리자 CMD 루트 드라이브", tRoot.args, @"/d /k cd /d C:\");
            var tPs = Fm.ResolveTerm("ps", @"C:\O'Brien\", true);
            Eq("관리자 PS 작은따옴표 이스케이프", tPs.args.Contains(@"'C:\O''Brien'"), true);
            var tWt = Fm.ResolveTerm("wt", @"C:\가 나\", false);
            Eq("Windows 터미널 인자", tWt.args, @"-d ""C:\가 나""");
            Eq("주소 표시줄 빠른 셸", Pane.TryQuickShell("powershell -NoProfile", "find:" + d + "|q", out var qk, out var qd, out var qa) + "|" + qk + "|" + qd + "|" + qa, "True|ps|" + d + "|-NoProfile");
            Directory.CreateDirectory(d + @"\cmd");
            Eq("같은 이름의 하위 폴더가 있으면 폴더 이동 우선", Pane.TryQuickShell("cmd", d, out _, out _, out _) + "/" + Pane.TryQuickShell("cmd.exe", d, out var qk2, out _, out _) + "/" + qk2, "False/True/cmd");

            // 4. ExFind 의 net: 파이프 파싱 및 '|' OR 검색 범위 격리
            Eq("ExFind net 파이프", ExFind.Base("find:net:srv|/var/log|err | warn") + "#" + ExFind.Text("find:net:srv|/var/log|err | warn"), "net:srv|/var/log#err | warn");
            Eq("ExFind arc 파이프", ExFind.Base(@"find:arc:C:\a.zip|sub|*.txt") + "#" + ExFind.Text(@"find:arc:C:\a.zip|sub|*.txt"), @"arc:C:\a.zip|sub#*.txt");
            F_(d + @"\안\hit.txt", "1"); F_(d + @"\밖\hit.txt", "2");
            var ix = new MapNow.Find.Index(); var vol = ix.AddVol(d);
            ix.SyncDir(vol, vol.Root, MapNow.Find.Scan.Dir(d, false));
            foreach (var sub in new[] { "안", "밖" })
            {
                var ids = ix.Resolve(new[] { d + @"\" + sub });
                ix.SyncDir(vol, ids[d + @"\" + sub], MapNow.Find.Scan.Dir(d + @"\" + sub, false));
            }
            ix.BuildOrder();
            var qr = MapNow.Find.Search.Run(ix, MapNow.Find.Query.Parse("| hit", new MapNow.Find.QOpt(), "under:\"" + d + "\\안\""), "name", false, true, CancellationToken.None, null);
            Eq("ExFind OR 쿼리 폴더 범위 고정", string.Join(",", qr.Ids.Select(e => ix.FullPath(e))), d + @"\안\hit.txt");

            // 5. SwiftExplorer 단축키 · 명령 노출 · 상단 문맥 단추
            Eq("SwiftExplorer 관리자 실행 단축키", Explorer.KeyOf("file.runadmin") + "|" + Explorer.KeyOf("view.cmd"), "Ctrl+Shift+Enter|");
            FmState.Hold = true;
            using (var f = new Form { Size = new Size(1100, 700), StartPosition = FormStartPosition.Manual, Location = new Point(-9000, -9000) })
            try
            {
                var w = new ExWin(); w.Tabs.Add(ExTab.At(d)); var x = new Explorer(f, w) { Dock = DockStyle.Fill }; f.Controls.Add(x);
                var _ = f.Handle; foreach (Control c in new Control[] { x, x.F, x.F.Act, x.F.Act.Grid }) { var __ = c.Handle; }
                x.F.Act.Show_(false); Pump_(() => x.F.Act.Grid.AllItems.Count >= 7);
                Eq("모드별 명령 필터",
                    x.F.VisibleCmd(Cmds.Find("file.runadmin")) + "/" + x.F.VisibleCmd(Cmds.Find("ex.split")) + "/" + x.F.VisibleCmd(Cmds.Find("view.cmd")) + "/" + x.F.VisibleCmd(Cmds.Find("pane.one")) + "/" + x.F.VisibleCmd(Cmds.Find("ex.runadmin")),
                    "True/True/False/False/False");
                var bar = Val_<Chips>(x.F, "_bar");
                x.F.Act.Grid.GoTo("app.exe"); x.F.Chrome_();
                Eq("실행 파일 고르면 상단에 관리자로 실행 단추", bar.Items.Any(c => c.Id == "file.runadmin"), true);
                x.F.Act.Grid.GoTo("note.txt"); x.F.Chrome_();
                Eq("일반 글 파일에는 관리자로 실행 단추 숨김", bar.Items.Any(c => c.Id == "file.runadmin"), false);
                Eq("HereDir 일반/검색 위치", Fm.HereDir(x.F), d);
            }
            finally { FmState.Hold = false; ExStore.Closed.Clear(); }

            // 6. 신규 문자열 영어 번역 확인
            try
            {
                I18n.Init("en");
                foreach (var k in new[] { "같은 이름의 폴더가 있어 파일을 놓을 수 없음", "관리자", "관리자 권한으로 실행 중", "붙여넣고 이동", "여기서 명령 프롬프트 열기 (관리자)", "여기서 Windows 터미널 열기", "여기서 Windows 터미널 열기 (관리자)", "터미널에서 열기", "PowerShell (관리자)", "명령 프롬프트", "명령 프롬프트 (관리자)", "Windows 터미널", "Windows 터미널 (관리자)", "{E} 에서 보기" })
                    Eq("영어 번역: " + k, I18n.T(k) != k, true);
            }
            finally { I18n.Init("ko"); }
        }
    }
}
