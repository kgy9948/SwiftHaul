// SwiftExplorer 의 탭 · 창 · 저장의 셈 (Windows 의 T_ExTabs 와 같은 물음) 과 폴더 읽기
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NowKit;

namespace MapNow
{
    static partial class LinuxTests
    {
        static string Tb_(ExWin w) => string.Join(" ", w.Tabs.Select((t, i) => (i == w.Cur ? "*" : "") + (t.Pin ? "!" : "") + t.Name)); static ExWin Win_(params string[] n) { var w = new ExWin(); foreach (var x in n) { var t = ExTab.At("/"); t.Name = x; w.Tabs.Add(t); } return w; }
        /// <summary>기본 파일 관리자로 쓰기: 한 줄만 바꾸고, 끄면 처음과 바이트까지 같게. 그 사이 남이 바꾼 것은 그대로</summary>
        static void T_Folders()
        {
            string f = Kit.ConfigHome + "/mimeapps.list"; string Now() => File.Exists(f) ? File.ReadAllText(f) : "없음"; foreach (var was in new[] { null, "", "[Default Applications]\ninode/directory=org.gnome.Nautilus.desktop;thunar.desktop\ntext/plain=a.desktop\n\n[Added Associations]\nx=y.desktop", "# 메모\r\n[Added Associations]\r\ninode/directory=code.desktop;\r\n", "[Default Applications]\ntext/plain=a.desktop\n" })
            {
                if (was == null) File.Delete(f); else File.WriteAllText(f, was); string n = was ?? "없음"; Eq("처음엔 꺼짐", FolderApp.On, false); string p = FolderApp.Lines(); Eq("보여 주기만", Now(), n); FolderApp.Set(true); Eq("켜짐", FolderApp.On + "" + Now().Contains("inode/directory=swifthaul.desktop"), "TrueTrue"); if (was != null && was.Contains("text/plain")) Eq("다른 줄은 그대로", Now().Contains("text/plain=a.desktop"), true); FolderApp.Set(true); FolderApp.Set(false); Eq("끄면 처음과 같음", Now(), n); Eq("기록도 남지 않음", Kit.GetRaw("folders.wrote") == null && Kit.GetRaw("assoc.prev") == null, true);
                FolderApp.Set(true); File.AppendAllText(f, "\n[Added Associations]\nz=q.desktop\n"); FolderApp.Set(false); Eq("그 사이 다른 줄이 생김: 그 줄은 두고 우리 것만", Now().Contains("z=q.desktop") + "" + Now().Contains("swifthaul"), "TrueFalse"); if (was != null && was.Contains("Nautilus")) Eq("앞의 관리자로", Now().Contains("inode/directory=org.gnome.Nautilus.desktop;thunar.desktop"), true);
                if (was == null) File.Delete(f); else File.WriteAllText(f, was); FolderApp.Set(true); File.WriteAllText(f, Now().Replace("swifthaul.desktop", "남.desktop")); FolderApp.Set(false); Eq("남이 바꾼 것은 그대로", Now().Contains("inode/directory=남.desktop"), true); foreach (var k in new[] { "folders.was", "folders.made", "folders.wrote", "assoc.prev" }) Kit.Set(k, null);
            }
            File.Delete(f); Eq("여는 곳: 처음에는 묻기", FolderApp.With, ""); FolderApp.With = "command"; Eq("정한 뒤", FolderApp.With, "command"); Kit.Set("open.with", "x"); Eq("모르는 값은 묻기", FolderApp.With, ""); FolderApp.With = "";
        }
        static void T_ExTabs()
        {
            var w = Win_("a", "b", "c", "d"); w.Select(1); w.Select(3); w.Remove(w.Tabs[3]); Eq("닫으면 마지막에 보던 탭으로", Tb_(w), "a *b c"); w.Move(w.Tabs[0], 2); Eq("옮겨도 보던 탭 그대로", Tb_(w), "*b c a"); w.Pin(w.Tabs[2], true); Eq("고정은 맨 앞", Tb_(w), "!a *b c"); Eq("고정 앞으로는 못 감", w.Move(w.Tabs[2], 0) + Tb_(w), "1!a c *b"); Eq("고정은 고정끼리", w.Move(w.Tabs[0], 2) + Tb_(w), "0!a c *b"); var n = ExTab.At("/"); n.Name = "n"; Eq("넣기", w.Insert(n, 0) + Tb_(w), "1!a n c *b"); w.Pin(w.Tabs[0], false); Eq("고정 풀기", Tb_(w), "a n c *b"); foreach (var t in w.Tabs.ToList()) w.Remove(t); Eq("모두", w.Tabs.Count + "" + w.Cur, "00");
            var s = ExTab.At("/가"); s.Now.SortBy = "size"; s.Split(null, false, false); Eq("나누기", s.Dual + "" + s.Active + s.Side[0].Loc + s.Side[1].SortBy + ReferenceEquals(s.Side[0], s.Side[1]), "True1/가sizeFalse"); s.Now.Loc = "/나"; Eq("제목", s.Title, "가  |  나"); s.Active = 0; Eq("풀면 보던 쪽이 남음", s.Join().Loc + s.Loc + s.Dual + ReferenceEquals(s.Side[0], s.Side[1]), "/나/가FalseFalse"); s.Split(new FTab { Loc = "/다" }, true, true); Eq("위에 놓기", s.Stacked + s.Side[0].Loc + s.Active, "True/다0"); s.Active = 1; Eq("오른쪽을 보다 풀기", s.Join().Loc + s.Loc + s.Active, "/다/가0"); s.Split(new FTab { Loc = "/다" }, true, true);
            s.Color = 3; s.Pin = true; s.Name = "이름 | 셋"; var q = new ExWin { X = 10, Y = 20, Width = 800, Height = 600, Max = true }; q.Tabs.Add(ExTab.At("/")); q.Tabs.Add(s); q.Cur = 1; var r = ExWin.Read(MiniJson.Parse(MiniJson.Write(q.Save()))); Eq("저장하고 읽기", r.Cur + "," + r.X + r.Y + r.Width + r.Height + r.Max + r.Tabs[1].Name + r.Tabs[1].Color + r.Tabs[1].Pin + r.Tabs[1].Dual + r.Tabs[1].Side[0].Loc, "1,1020800600True이름 | 셋3TrueTrue/다"); Eq("망가진 파일도", ExWin.Read(MiniJson.Parse("{\"tabs\":[{},{\"a\":{\"loc\":5}}],\"cur\":9}")).Tabs.Count, 2);
            var h = new FTab { Loc = "/a" }; h.Visit("/a"); h.Visit("/b"); h.Visit("/c"); h.Pos = 0; Eq("길", h.CanBack + "" + h.CanForward, "FalseTrue"); h.Visit("/d"); Eq("돌아와 다른 곳으로", string.Join(",", h.Hist) + h.CanForward, "/a,/dFalse");
        }
        static void T_ExFolder()
        {
            string d = D("탐색기"); W(d + "/b10", "x"); W(d + "/b9", "xxx"); W(d + "/.h", ""); Directory.CreateDirectory(d + "/폴더"); File.CreateSymbolicLink(d + "/a링크", d + "/폴더"); File.CreateSymbolicLink(d + "/죽은", d + "/없음"); W(d + "/x" + Engine.Tail, ""); var (l, err, gone, dev) = Folder.Read(d, false); string N(IEnumerable<Entry> x) => string.Join(" ", x.Select(e => e.Name)); Eq("폴더 먼저 · 숫자 차례", N(Folder.Sort(l, "name", false)), "a링크 폴더 b9 b10 죽은"); Eq("거꾸로여도 폴더 먼저", N(Folder.Sort(l, "name", true)), "폴더 a링크 죽은 b10 b9"); Eq("크기", N(Folder.Sort(l, "size", true)).Split(' ')[2] is "b9" or "죽은", true); Eq("숨긴 것까지", Folder.Read(d, true).list.Count, 6); Eq("없는 폴더", Folder.Read(d + "/없는 곳", false).gone, true); if (!Root) { Directory.CreateDirectory(d + "/닫힘"); File.SetUnixFileMode(d + "/닫힘", 0); var c = Folder.Read(d + "/닫힘", false); Eq("못 읽는 폴더", c.gone + "" + (c.error?.Length > 0), "FalseTrue"); File.SetUnixFileMode(d + "/닫힘", (UnixFileMode)0x1ED); }
            Eq("가까운 자리는 묻지 않음", Folder.Alive(d, 1).Result, true); string t = Disks.Table; try { File.WriteAllText(R + "/표", "1 0 8:2 / / rw - ext4 /dev/sda2 rw\n2 1 0:50 / /멈춤 rw - nfs4 srv:/x rw\n"); Disks.Table = R + "/표"; System.Threading.Thread.Sleep(2100); int asked = 0; Folder.Probe = p => { System.Threading.Interlocked.Increment(ref asked); System.Threading.Thread.Sleep(1200); return true; }; Eq("멀리", Folder.Far("/멈춤/a") + "" + Folder.Far("/집"), "TrueFalse"); var sw = System.Diagnostics.Stopwatch.StartNew(); Eq("대답 없음", Folder.Alive("/멈춤/a", 200).Result, false); Eq("두 번째도 새로 묻지 않음", Folder.Alive("/멈춤/b", 200).Result + "" + asked, "False1"); Eq("기다리지 않음", sw.ElapsedMilliseconds < 1000, true); System.Threading.Thread.Sleep(1200); Folder.Probe = p => true; Eq("살아나면", Folder.Alive("/멈춤", 500).Result, true); } finally { Disks.Table = t; Folder.Probe = p => Nix.Stat(p, true) != null; }
        }
        static void T_ExStore()
        {
            ExStore.Load(); var m = ExStore.Main; Eq("처음엔 홈", m.Tabs.Count + m.Now.Loc, "1" + Kit.Home); var t = new FTab { Loc = "/사진 a", View = GridView.Large, SortBy = "date", Desc = true }; ExStore.Remember(t); var u = new FTab { Loc = "/사진 a" }; ExStore.Apply(u); Eq("폴더마다 보기", u.View + u.SortBy + u.Desc, "LargedateTrue"); u.Loc = "/딴"; ExStore.Apply(u); Eq("다른 폴더는 보통", u.View + u.SortBy, "Detailsname"); ExStore.SaveSet("여행", new[] { ExTab.At("/a"), ExTab.At("/b") }); Eq("묶음", ExStore.ReadSet("여행").Count, 2); ExStore.SaveSet("여행", null); Eq("묶음 지우기", ExStore.Sets.Count, 0); m.Insert(ExTab.At("/c"), 1); ExStore.Soon(); System.Threading.Thread.Sleep(1200); Eq("저장됨", ExWin.Read(MiniJson.Get(MiniJson.Parse(File.ReadAllText(Path.Combine(Kit.DataDir, "ex.json"))), "main")).Tabs.Count, 2);
        }
    }
}
