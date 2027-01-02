// 1.14.0: 이름 여러 개 바꾸기 · 여러 개로 붙여넣기 (리눅스). 셈 자체는 Windows 쪽 RenTests 가 봄 — 여기서는 리눅스 디스크에서 하는 일
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using MapNow.Ren;
using NowKit;

namespace MapNow
{
    static partial class LinuxTests
    {
        static List<(string, string)> Prs(string d, string p) => p.Split(' ').Select(x => (d + "/" + x.Split('>')[0], d + "/" + x.Split('>')[1])).ToList(); static string Names3(string d) => string.Join(",", Directory.GetFileSystemEntries(d, "*", SearchOption.AllDirectories).Select(x => x.Substring(d.Length + 1)).OrderBy(x => x, StringComparer.Ordinal));
        static int RenStub(string[] a) { if (a[1] == "many") { Unfinished.DirHook = a[2]; Go(new JobSpec { LimitMBps = 60 }.At(Copies.Plan(new List<string> { a[3] + "/a.bin" }, a[3], new CopySpec { Count = 4 }), a[3])); return 0; } Runner.DirHook = a[2]; int at = int.Parse(a[4]); Runner.Step_ = n => { if (n == at) { Process.GetCurrentProcess().Kill(); Thread.Sleep(10000); } }; Runner.Run(Prs(a[3], "a>b b>a c>d d>e e>f")); return 0; }
        static void T_60_Rename()
        {
            string d = D("이름"); foreach (var n in "abcde") W(d + "/" + n, n + ""); W(d + "/폴더/안", "i"); W(d + "/B", "대문자"); Runner.DirHook = D("이름 기록"); string was = Tree(d); var r = Runner.Run(Prs(d, "a>b b>c c>a d>D 폴더>상자 폴더/안>폴더/밖")); Eq("바꿈", r.Count + Tree(d), "6/B=대문자|/D=d|/a=c|/b=a|/c=b|/e=e|/상자|/상자/밖=i"); Eq("되돌림", Runner.Undo(Runner.Past()[0]).Count + Tree(d), 0 + was);
            r = Runner.Run(Prs(d, "a>x e>B")); Eq("차 있으면 모두 그대로", r.Back + " " + r.Count + Tree(d), "True 0" + was); Eq("자모", Namer.One(new[] { new Step("nfc") }, new Item { Name = "\u1112\u1161\u11AB\u1100\u1173\u11AF e\u0301.txt", Dir = d }), "한글 é.txt"); Eq("옛 글자 꼬리표", FactReader.Read(new MemoryStream(new byte[] { (byte)'I', (byte)'D', (byte)'3', 3, 0, 0, 0, 0, 0, 24, (byte)'T', (byte)'I', (byte)'T', (byte)'2', 0, 0, 0, 5, 0, 0, 0, 0xB3, 0xEB, 0xB7, 0xA1, 0, 0, 0, 0, 0, 0, 0, 0, 0 }), "a.mp3").Title, "노래");
            for (int at = 0; at < 6; at++) { string k = D("이름 죽음" + at), log = D("이름 죽음 기록" + at); foreach (var n in "abcde") W(k + "/" + n, n + ""); was = Tree(k); Die("ren", log, k, at.ToString()); Runner.DirHook = log; bool moved = Tree(k) != was; var s = Runner.Recover(); Eq("죽어도 원래대로 " + at, moved + " " + s.Count + Tree(k), "True 1" + was); }
            string m = D("이름 많이"); for (int i = 0; i < 20000; i++) File.WriteAllText(m + "/IMG_" + i + ".jpg", ""); Runner.DirHook = D("이름 많이 기록"); var sw = Stopwatch.StartNew(); var l = Runner.Load(new[] { m }, true); Namer.Apply(new[] { new Step("replace", "find", "IMG_", "with", "여행 "), new Step("pad", "digits", "5") }, l); Eq("2만 개 검사", Namer.Check(l, Runner.There()), 0); long a = sw.ElapsedMilliseconds; sw.Restart(); r = Runner.Run(Runner.Pairs(l)); Eq("2만 개", r.Count + " " + File.Exists(m + "/여행 00007.jpg"), "20000 True"); Console.WriteLine($"  2만 개: 읽기+미리보기 {a} ms · 바꾸기 {sw.ElapsedMilliseconds} ms"); Runner.DirHook = null;
        }
        static void T_61_Many()
        {
            string d = D("여러 개"); var big = new byte[20 << 20]; new Random(3).NextBytes(big); File.WriteAllBytes(d + "/a.bin", big); W(d + "/b.txt", "b"); Sys.HardLink(d + "/b.txt", d + "/b2.txt"); Sys.Chmod(d + "/b.txt", 0x1ED); Sys.Times(d + "/a.bin", 1_600_000_000_000_000_000, 1_600_000_000_000_000_000); W(d + "/폴더/속/x", "x"); Sys.Symlink(d + "/폴더/링크", "속/x"); string was = Tree(d); var src = new List<string> { d + "/a.bin", d + "/b.txt", d + "/폴더" }; UndoLog.Clear(); var j = new Job(new JobSpec().At(Copies.Plan(src, d, new CopySpec { Count = 3 }), d)); UndoLog.Watch(j); Engine.Run(j); Eq("끝남", j.State + " " + j.Failed.Count + " " + (j.DoneBytes == j.TotalBytes) + " " + j.DoneFiles + "/" + j.TotalFiles, "Done 0 True 12/12"); Eq("이름", string.Join(",", Directory.GetFileSystemEntries(d).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal)), "a (1).bin,a (2).bin,a (3).bin,a.bin,b (1).txt,b (2).txt,b (3).txt,b.txt,b2.txt,폴더,폴더 (1),폴더 (2),폴더 (3)");
            for (int i = 1; i < 4; i++) { var s = Nix.Stat(d + $"/a ({i}).bin").Value; Eq("큰 것 " + i, File.ReadAllBytes(d + $"/a ({i}).bin").SequenceEqual(big) + " " + s.Mns, "True 1600000000000000000"); var t = Nix.Stat(d + $"/b ({i}).txt").Value; Eq("이어진 파일이어도 복사본은 따로 " + i, t.Links + " " + (t.Mode & 0x1FF), "1 493"); Eq("링크는 링크로 " + i, Sys.LinkText(d + $"/폴더 ({i})/링크"), "속/x"); } Eq("한 번에 되돌림", string.Join(";", UndoLog.Undo(null)) + Tree(d), was);
            j = Go(new JobSpec { Verify = true }.At(Copies.Plan(new List<string> { d + "/a.bin" }, d, new CopySpec { Count = 2, Each = true, Folder = "[N]-[C]" }), d)); Eq("폴더 하나씩 · 검증", j.State + " " + File.ReadAllBytes(d + "/a-2/a.bin").SequenceEqual(big) + " " + (j.Work == j.WorkTotal), "Done True True"); Engine.DeleteTree(d + "/a-1"); Engine.DeleteTree(d + "/a-2");
            string log = D("여러 기록"); Unfinished.DirHook = log; try { var i = new ProcessStartInfo(Environment.ProcessPath) { UseShellExecute = false }; foreach (var x in new[] { "--stub-ren", "many", log, d }) i.ArgumentList.Add(x); using var p = Process.Start(i); var sw = Stopwatch.StartNew(); while (sw.ElapsedMilliseconds < 15000 && !p.HasExited && Directory.GetFiles(d, "*" + Engine.Tail).Length == 0) Thread.Sleep(2); Thread.Sleep(60); if (!p.HasExited) p.Kill(); p.WaitForExit(); var l = Unfinished.All(); Eq("죽은 작업", l.Count, 1); if (l.Count == 1) { j = Go(Unfinished.Take(l[0])); Eq("이어서", j.State + " " + Directory.GetFiles(d, "a*").Length + " " + Directory.GetFiles(d, "a (*").All(f => File.ReadAllBytes(f).SequenceEqual(big)), "Done 5 True"); } } finally { Unfinished.DirHook = null; }
            if (Environment.GetEnvironmentVariable("SWIFT_REFLINK") is { Length: > 0 } rl) foreach (var m in rl.Split(':')) { string q = m + "/복제"; Directory.CreateDirectory(q); using (var f = File.Create(q + "/큰.bin")) for (int i = 0; i < 15; i++) f.Write(big); Sys.SyncDisk(q); long free = new DriveInfo(m).AvailableFreeSpace; var sw = Stopwatch.StartNew(); j = Go(new JobSpec().At(Copies.Plan(new List<string> { q + "/큰.bin" }, q, new CopySpec { Count = 20 }), q)); long ms = sw.ElapsedMilliseconds; Sys.SyncDisk(q); long used = free - new DriveInfo(m).AvailableFreeSpace; Eq("복제 " + Path.GetFileName(m), j.State + " " + Directory.GetFiles(q).Length + " " + (used < 50 << 20), "Done 21 True"); Console.WriteLine($"  {Path.GetFileName(m)}: 300 MB × 20 = {ms} ms, 늘어난 자리 {used >> 20} MB"); }
        }
    }
}
