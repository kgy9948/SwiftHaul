// 1.11.0 SwiftExplorer: 탭의 셈 · 저장과 되살리기 · 고르기 · 보기 사이로 끌어 놓기 (창은 만들되 띄우지 않음) · 파일을 잃을 수 있던 일들을 새 화면에서 다시
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using MapNow.Find;
using NowKit;
namespace MapNow
{
    static partial class Tests
    {
        static string Tb_(ExWin w) => string.Join(" ", w.Tabs.Select((t, i) => (i == w.Cur ? "*" : "") + (t.Pin ? "!" : "") + t.Name));
        static ExWin Win_(params string[] n) { var w = new ExWin(); foreach (var x in n) { var t = ExTab.At("pc:"); t.Name = x; w.Tabs.Add(t); } return w; }
        static void T_ExTabs()
        {
            var w = Win_("a", "b", "c", "d"); w.Select(1); w.Select(3); w.Remove(w.Tabs[3]); Eq("닫으면 마지막에 보던 탭으로", Tb_(w), "a *b c"); w.Move(w.Tabs[0], 2); Eq("옮겨도 보던 탭 그대로", Tb_(w), "*b c a"); w.Pin(w.Tabs[2], true); Eq("고정은 맨 앞", Tb_(w), "!a *b c"); Eq("고정 앞으로는 못 감", w.Move(w.Tabs[2], 0) + Tb_(w), "1!a c *b"); Eq("고정은 고정끼리", w.Move(w.Tabs[0], 2) + Tb_(w), "0!a c *b"); var n = ExTab.At("pc:"); n.Name = "n"; Eq("넣기", w.Insert(n, 0) + Tb_(w), "1!a n c *b"); w.Pin(w.Tabs[0], false); Eq("고정 풀기", Tb_(w), "a n c *b"); foreach (var t in w.Tabs.ToList()) w.Remove(t); Eq("모두", w.Tabs.Count + "" + w.Cur, "00");
            var s = ExTab.At(@"C:\가"); s.Now.SortBy = "size"; s.Split(null, false, false); Eq("나누기", s.St.Dual + "" + s.St.Active + s.St.Tabs[0][0].Loc + s.St.Tabs[1][0].SortBy + ReferenceEquals(s.St.Tabs[0][0], s.St.Tabs[1][0]), @"True1C:\가sizeFalse"); s.Now.Loc = @"C:\나"; Eq("제목", s.Title, "가  |  나"); s.St.Active = 0; Eq("풀면 보던 쪽이 남음", s.Join().Loc + s.Loc + s.St.Dual + s.St.Tabs[s.St.Active][0].Loc, @"C:\나C:\가FalseC:\가"); var x = new FTab { Loc = @"D:\다" }; s.Split(x, true, true); Eq("위에 놓기", s.St.Stacked + s.St.Tabs[0][0].Loc + s.St.Active, @"TrueD:\다0");
            s.Color = 3; s.Pin = true; s.Name = "이름 | 셋"; s.St.Linked = true; var q = new ExWin { Bounds = new Rectangle(10, 20, 800, 600), Max = true }; q.Tabs.Add(ExTab.At("pc:")); q.Tabs.Add(s); q.Cur = 1; var r = ExWin.Read(MiniJson.Parse(MiniJson.Write(q.Save()))); Eq("저장하고 읽기", r.Cur + "," + r.Bounds + r.Max + r.Tabs[1].Name + r.Tabs[1].Color + r.Tabs[1].Pin + r.Tabs[1].St.Dual + r.Tabs[1].St.Linked + r.Tabs[1].St.Tabs[0][0].Loc, "1," + new Rectangle(10, 20, 800, 600) + @"True이름 | 셋3TrueTrueTrueD:\다"); Eq("망가진 파일도", ExWin.Read(MiniJson.Parse("{\"tabs\":[{},{\"st\":{\"a\":[]}}],\"cur\":9}")).Tabs.Count, 2);
            Eq("찾기 자리", ExFind.Base(@"find:C:\가 나|x | y") + "/" + ExFind.Text(@"find:C:\가 나|x | y") + "/" + Vfs.Parent(@"find:C:\가|x") + "/" + Vfs.KindOf("find:pc:|a"), @"C:\가 나/x | y/C:\가/Recent"); Eq("길", Vfs.Crumbs(@"find:C:\가|말").Count, 4); Eq("쓸 수 없는 곳", Vfs.Writable(@"find:C:\가|말"), false);
        }
        static void Pump_(Func<bool> f, int ms = 8000) { var sw = System.Diagnostics.Stopwatch.StartNew(); while (!f() && sw.ElapsedMilliseconds < ms) { Application.DoEvents(); Thread.Sleep(5); } }
        static void Drop_(FileGrid g, string[] files, DragDropEffects ef, int row = -1, int keys = 0)
        {
            var d = new DataObject(); var c = new System.Collections.Specialized.StringCollection(); c.AddRange(files); d.SetFileDropList(c); var B = BindingFlags.Instance | BindingFlags.NonPublic; var p = row < 0 ? new Point(g.Width / 2, g.Height - 4) : new Point(60, ((Rectangle)typeof(FileGrid).GetMethod("Cell", B).Invoke(g, new object[] { row })).Y + 4); p = g.PointToScreen(p); var e = new DragEventArgs(d, keys, p.X, p.Y, DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link, DragDropEffects.None); typeof(FileGrid).GetMethod("OnDragOver", B).Invoke(g, new object[] { e }); Eq("놓을 때의 표시", e.Effect, ef); typeof(FileGrid).GetMethod("OnDragDrop", B).Invoke(g, new object[] { e });
        }
        static void T_ExDrop()
        {
            Kit.Set("fm.dropask", false); Kit.Set("conflict", null); string d = Dir_("탐색기 놓기"), a = d + @"\가", b = d + @"\나"; F_(a + @"\하나.txt", "1"); F_(a + @"\둘.txt", "2"); F_(b + @"\안\x.txt", "x"); FmState.Hold = true; Ops.Queue = s => Jobs.Add(s); using (var f = new Form { Size = new Size(1100, 700), StartPosition = FormStartPosition.Manual, Location = new Point(-9000, -9000) }) try
            {
                var w = new ExWin(); w.Tabs.Add(ExTab.At(a)); w.Tabs[0].Split(new FTab { Loc = b }, false, false); w.Tabs[0].St.Active = 0; var x = new Explorer(f, w) { Dock = DockStyle.Fill }; f.Controls.Add(x); var h = f.Handle; foreach (Control c in new Control[] { x, x.F, x.F.Panes[0], x.F.Panes[1], x.F.Panes[0].Grid, x.F.Panes[1].Grid }) { var _ = c.Handle; } var L = x.F.Panes[0].Grid; var R_ = x.F.Panes[1].Grid; x.F.Panes[0].Show_(false); x.F.Panes[1].Show_(false); Pump_(() => L.AllItems.Count == 2 && R_.AllItems.Count == 1); Eq("두 보기", L.AllItems.Count + "/" + R_.AllItems.Count, "2/1");
                // 아무것도 고르지 않았으면 할 일도 없음 (탐색기와 같게)
                Eq("고르지 않음", L.Targets().Count + "" + (L.Current == null), "0True"); Eq("지우기도 못 함", Cmds.Find("file.delete").When(x.F), false); L.GoTo("하나.txt"); Eq("고름", L.Targets().Count, 1);
                Jobs.All.Clear(); Drop_(R_, new[] { a + @"\하나.txt" }, DragDropEffects.Move); Pump_(() => File.Exists(b + @"\하나.txt") && !File.Exists(a + @"\하나.txt") && !Jobs.Active.Any()); Eq("다른 보기로 끌면 (같은 드라이브) 이동", Txt_(b + @"\하나.txt") + File.Exists(a + @"\하나.txt"), "1False"); Drop_(R_, new[] { a + @"\둘.txt" }, DragDropEffects.Copy, -1, 8); Pump_(() => File.Exists(b + @"\둘.txt") && !Jobs.Active.Any()); Eq("Ctrl 이면 복사", Txt_(b + @"\둘.txt") + Txt_(a + @"\둘.txt"), "22");
                Pump_(() => R_.AllItems.Count == 3); int row = R_.Items.ToList().FindIndex(v => v.Name == "안"); Drop_(R_, new[] { a + @"\둘.txt" }, DragDropEffects.Move, row); Pump_(() => File.Exists(b + @"\안\둘.txt") && !Jobs.Active.Any()); Eq("폴더 위에 놓으면 그 안으로", Txt_(b + @"\안\둘.txt") + File.Exists(a + @"\둘.txt"), "2False");
                // 같은 이름: 내용이 다른 것을 말없이 덮어쓰지 않음 (규칙 = 건너뛰기) · 제자리에 놓기 · 자기 안에 놓기
                Kit.Set("conflict", "skip"); F_(a + @"\하나.txt", "새것"); Jobs.All.Clear(); Drop_(R_, new[] { a + @"\하나.txt" }, DragDropEffects.Move); Pump_(() => Jobs.All.Count > 0 && !Jobs.Active.Any()); Eq("같은 이름이면 둘 다 그대로", Txt_(a + @"\하나.txt") + Txt_(b + @"\하나.txt"), "새것1"); int jobs = Jobs.All.Count; Drop_(R_, new[] { b + @"\하나.txt" }, DragDropEffects.Move); Application.DoEvents(); Eq("제자리에 놓으면 아무 일 없음", Jobs.All.Count - jobs + Txt_(b + @"\하나.txt"), "01");
                // 정션 너머 (1.8.1 · 1.10.1 의 일): 연결을 지워도, 미러를 해도 너머의 파일은 그대로
                string far = d + @"\먼 곳"; F_(far + @"\유일.txt", "하나뿐"); Junction(a + @"\연결", far); x.F.Panes[0].Reload(); Pump_(() => L.AllItems.Any(v => v.Name == "연결")); L.GoTo("연결"); Wait(Ops.Delete(L.Targets(), a, true)); Eq("연결을 완전히 지워도", Native.Exists(a + @"\연결") + Txt_(far + @"\유일.txt"), "False하나뿐"); Junction(a + @"\제자리", b); x.F.Panes[0].Reload(); Pump_(() => L.AllItems.Any(v => v.Name == "제자리")); Jobs.All.Clear(); Drop_(L, new[] { b + @"\하나.txt" }, DragDropEffects.Move, L.Items.ToList().FindIndex(v => v.Name == "제자리")); Pump_(() => Jobs.All.Count > 0 && !Jobs.Active.Any()); Eq("정말로 했음", Jobs.All.Count, 1); Eq("정션을 지나도 잃지 않음", Txt_(a + @"\하나.txt") + Txt_(b + @"\하나.txt"), "새것1"); Engine.DeleteTree(a + @"\제자리");
                // 탭 위에 놓기
                x.Add(b, false); x.Strip.Size = new Size(800, 38); { F_(a + @"\탭으로.txt", "t"); var dt = new DataObject(); var sc = new System.Collections.Specialized.StringCollection { a + @"\탭으로.txt" }; dt.SetFileDropList(sc); var tr = x.Strip.At(1); var pt = x.Strip.PointToScreen(new Point(tr.X + 20, tr.Y + 10)); var de = new DragEventArgs(dt, 0, pt.X, pt.Y, DragDropEffects.All, DragDropEffects.None); foreach (var m in new[] { "OnDragOver", "OnDragDrop" }) typeof(TabBar).GetMethod(m, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(x.Strip, new object[] { de }); Pump_(() => File.Exists(b + @"\탭으로.txt") && !Jobs.Active.Any()); Eq("탭 위에 놓으면 그 폴더로", de.Effect + Txt_(b + @"\탭으로.txt") + File.Exists(a + @"\탭으로.txt"), "MovetFalse"); x.Close(new[] { x.W.Tabs[1] }); ExStore.Closed.Clear(); }
                // 탭 옮기기 · 나누기 · 찾기
                x.Join(); Eq("하나로", x.Now.St.Dual, false); x.Add(b); Eq("새 탭", x.W.Tabs.Count + x.Now.Loc, "2" + b); x.Beside(x, x.W.Tabs[0], false, false); Eq("다른 탭을 옆에", x.W.Tabs.Count + "" + x.Now.St.Dual + x.Now.St.Tabs[1][0].Loc, "1True" + a); x.Close(new[] { x.Now }); Eq("마지막 탭을 닫으면 첫 화면", x.W.Tabs.Count + x.Now.Loc, "1pc:"); x.Reopen(); Eq("다시 열면 나눈 그대로", x.W.Tabs.Count + "" + x.Now.St.Dual, "2True");
                x.F.Act.Go(ExFind.Of(d, "둘")); Pump_(() => x.F.Act.Grid.AllItems.Count > 0 && x.F.Act.Grid.AllItems.All(v => !string.IsNullOrEmpty(v.Extra))); Eq("폴더 안에서 찾기", string.Join(",", x.F.Act.Grid.AllItems.Select(v => v.Name + "@" + Vfs.Title(v.Extra)).OrderBy(z => z)), "둘.txt@나,둘.txt@안");
            }
            finally { Hub.I?.Stop(); FmState.Hold = false; Kit.Set("conflict", "overwrite"); Kit.Set("fm.dropask", null); }
        }
        static void T_ExOrder()
        {
            var r = new Random(4); var l = Enumerable.Range(0, 6000).Select(i => new VItem { Name = "f" + r.Next(9000) + ".t" + i % 7, Path = @"C:\t\" + i, Dir = i % 9 == 0, Size = r.Next(100), Time = new DateTime(2026, 1, 1).AddMinutes(r.Next(9999)) }).ToList(); foreach (var (by, desc, g) in new[] { ("name", false, ""), ("size", true, ""), ("time", false, "type"), ("ext", true, "name") }) { var grid = new FileGrid { SortBy = by, Desc = desc, GroupId = g }; grid.SetItems(l.ToList(), null, false); var one = string.Join(",", grid.Items.Select(v => v.Path)); var pre = FileGrid.Order(l.ToList(), by, desc, Grouping.Of(g), true); var g2 = new FileGrid { SortBy = by, Desc = desc, GroupId = g }; g2.SetItems(pre, null, false, true); Eq("뒤에서 정렬한 것도 같음 " + by + g, string.Join(",", g2.Items.Select(v => v.Path)) == one, true); g2.SortOn("size"); g2.SortOn("name"); grid.SortOn("size"); grid.SortOn("name"); Eq("그 뒤에 다시 정렬 " + by, string.Join(",", g2.Items.Select(v => v.Path)) == string.Join(",", grid.Items.Select(v => v.Path)), true); }
        }
    }
}
