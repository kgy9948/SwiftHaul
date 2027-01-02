// 1.13.0: 중단된 작업 이어 하기 · 남은 공간 · 빠진 디스크 · 자리 남기고 옮기기(어느 단계에서 죽어도) · 공간 보기
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using NowKit;

namespace MapNow
{
    static partial class LinuxTests
    {
        static void Fill(string d) { for (int i = 0; i < 120; i++) W(d + "/속 " + i % 6 + "/f" + i + ".txt", "내용 " + i); Directory.CreateDirectory(d + "/빈 폴더"); var b = new byte[9 << 20]; new Random(4).NextBytes(b); File.WriteAllBytes(d + "/큰.bin", b); Sys.Symlink(d + "/링크", "속 1/f1.txt"); Sys.Chmod(d + "/속 1/f1.txt", 0x1ED); }
        static string Sig(string d) { var l = new List<string>(); void G(string p, string r) { foreach (var n in Sys.Names(p)) { var s = Nix.Stat(p + "/" + n).Value; if (s.IsDir) { l.Add(r + n + "/"); G(p + "/" + n, r + n + "/"); } else if (s.IsLink) l.Add(r + n + " -> " + Sys.LinkText(p + "/" + n)); else l.Add(r + n + " " + s.Mns + " " + (s.Mode & 0xFFF) + " " + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p + "/" + n)))[..12]); } } G(d, ""); l.Sort(StringComparer.Ordinal); return l.Count + ":" + Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(string.Join("|", l))))[..12]; }
        static void Die(params string[] a) { var i = new ProcessStartInfo(Environment.ProcessPath) { UseShellExecute = false }; i.ArgumentList.Add("--stub"); foreach (var x in a) i.ArgumentList.Add(x); using var p = Process.Start(i); if (!p.WaitForExit(60000)) p.Kill(); }
        static int Stub(string[] a)
        {
            Kit.Meta = new AppMeta { Name = "SwiftHaul", Repo = "x/x" }; I18n.Init("ko"); if (a[1] == "cut") { Unfinished.DirHook = a[2]; int n = 0; Engine.GoneHook = m => false; new Thread(() => { while (n < 1) { Thread.Sleep(1); if (Directory.Exists(a[4] + "/폴더") && Directory.GetFiles(a[4] + "/폴더").Length > 60) { Process.GetCurrentProcess().Kill(); } } }) { IsBackground = true }.Start(); Go(new JobSpec { Op = OpKind.Move, Sources = { a[3] }, Dest = a[4], Threads = 2 }); return 0; }
            Moves.FileHook = a[2]; Moves.Step_ = s => { if (s == a[3]) { Process.GetCurrentProcess().Kill(); Thread.Sleep(10000); } }; Engine.Run(new Job(a[1] == "go" ? Moves.Spec(a[4], a[5]) : Moves.BackSpec(Moves.All.Single(x => x.From == a[4])))); return 0;
        }
        static void T_50_Cut()
        {
            string log = D("기록"), far = Far("이어"); Unfinished.DirHook = log; try
            {
                string d = D("중단") + "/폴더"; for (int i = 0; i < 600; i++) W(d + "/f" + i + ".txt", new string('y', 30000) + i); string was = Sig(d); Die("cut", log, d, far); var l = Unfinished.All(); Eq("죽은 작업을 알아봄", l.Count, 1); if (l.Count == 0) return; Eq("막히지 않음", l[0].Block, null); var j = Go(Unfinished.Take(l[0])); Eq("이어서 끝냄", j.State + " " + Directory.Exists(d) + " " + Unfinished.All().Count, "Done False 0"); Eq("모두 온전함", Sig(far + "/폴더"), was);
                // 디스크가 빠짐
                string e = D("빠짐") + "/폴더"; for (int i = 0; i < 200; i++) W(e + "/f" + i, "x" + i); string bad = far + "/막힘"; Directory.CreateDirectory(bad); if (!Root) { Directory.CreateDirectory(bad + "/폴더"); Sys.Chmod(bad + "/폴더", 0x140); Engine.GoneHook = m => m != "/"; try { j = Go(new JobSpec { Op = OpKind.Move, Sources = { e }, Dest = bad, Retries = 0 }); } finally { Engine.GoneHook = null; Sys.Chmod(bad + "/폴더", 0x1ED); } if (Other != null) { Eq("빠지면 멈춤", j.State + " " + j.Lost + " " + (j.Failed.Count < 20), "Failed True True"); Eq("기록이 남음", Unfinished.All().Count, 1); j = Go(Unfinished.Take(Unfinished.All()[0])); Eq("다시 꽂고 이어서", j.State + " " + Directory.Exists(e) + " " + Directory.GetFiles(bad + "/폴더").Length, "Done False 200"); } }
            }
            finally { Unfinished.DirHook = null; }
        }
        static void T_51_Room()
        {
            string far = Far("공간"), d = D("공간 원본") + "/폴더"; for (int i = 0; i < 300; i++) W(d + "/" + i % 10 + "/f" + i, new string('a', 10000)); long all = 3_000_000, room = 1_000_000, at0 = -1; string ask = null; long Used() => new DirectoryInfo(far).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => Nix.Stat(f.FullName)?.Size ?? 0); Job G(JobSpec s, bool yes) { ask = null; var j = new Job(s) { Confirm = (_, m) => { ask = m; at0 = Used(); return yes; } }; Engine.Run(j); return j; }
            Engine.FreeHook = p => room - Used(); try
            {
                var j = G(new JobSpec { Op = OpKind.Move, Sources = { d }, Dest = far, KeepFree = 0 }, false); Eq("묻기 전에 채우지 않음", ask != null && at0 <= room, true); Eq("거절하면 멈춤", j.State + " " + Directory.GetFiles(d, "*", SearchOption.AllDirectories).Length, "Canceled " + (300 - Directory.GetFiles(far, "*", SearchOption.AllDirectories).Length)); Engine.DeleteTree(far); Directory.CreateDirectory(far); for (int i = 0; i < 300; i++) W(d + "/" + i % 10 + "/f" + i, new string('a', 10000));
                room = all + 500_000; j = G(new JobSpec { Sources = { d }, Dest = far, KeepFree = 0 }, false); Eq("넉넉하면 묻지 않음", j.State + ask, "Done"); j = G(new JobSpec { Sources = { d }, Dest = far, KeepFree = 0, Conflict = Conflict.Changed }, false); Eq("바뀐 것만: 헛된 물음 없음", j.State + ask, "Done"); Engine.DeleteTree(far); Directory.CreateDirectory(far); j = G(new JobSpec { Sources = { d }, Dest = far, KeepFree = 2_000_000 }, true); Eq("남겨 둘 공간", j.State + " " + ask?.Contains("남겨 두기로"), "Done True");
            }
            finally { Engine.FreeHook = null; }
        }
        static void T_52_Away()
        {
            if (Other == null) { Console.WriteLine("  (다른 디스크가 없어 건너뜀)"); return; } string far = Far("옮긴 폴더"), log = D("옮긴 목록") + "/moved.json"; Moves.FileHook = log; Moves.Reset(); try
            {
                string from = D("앱") + "/게임 자료"; Fill(from); string was = Sig(from); var j = Go(Moves.Spec(from, far)); Eq("옮김", j.State + " " + j.Message, "Done "); Eq("링크", Fs.IsLink(from) + " " + Sys.LinkText(from), "True " + far + "/게임 자료"); Eq("앞의 경로로 읽힘", Sig(from) + Directory.GetFileSystemEntries(Path.GetDirectoryName(from)).Length, was + 1); var a = Moves.All.Single(); Eq("상태", Moves.StateOf(a), AwayState.Ok); W(from + "/새로.txt", "x"); was = Sig(from); j = Go(Moves.BackSpec(a)); Eq("도로 가져옴", j.State + " " + Fs.IsLink(from) + " " + Fs.Exists(far + "/게임 자료") + " " + Moves.All.Count, "Done False False 0"); Eq("그대로", Sig(from) + Directory.GetFileSystemEntries(Path.GetDirectoryName(from)).Length, was + 1);
                Moves.Step_ = s => { if (s == "renamed") W(Directory.GetDirectories(Path.GetDirectoryName(from)).Single() + "/늦게", "늦게"); }; j = Go(Moves.Spec(from, far)); Moves.Step_ = null; Eq("바뀌면 그대로", j.State + " " + T(from + "/늦게") + " " + Fs.IsLink(from) + " " + Fs.Exists(far + "/게임 자료"), "Failed 늦게 False False");
                foreach (var step in new[] { "copied", "swap", "renamed", "linked" }) { string f = D("죽음 " + step) + "/폴더" + step; Fill(f); was = Sig(f); Die("go", log, step, f, far); Moves.Reset(); Eq("기록 " + step, Moves.All.Count, 1); Moves.Recover(); var l = Moves.All; Eq("온전함 " + step, Sig(f), was); Eq("마무리 " + step, (l.Count == 0 ? !Fs.IsLink(f) && !Fs.Exists(far + "/폴더" + step) : l[0].Done && Fs.IsLink(f)) && Directory.GetFileSystemEntries(Path.GetDirectoryName(f)).Length == 1, true); foreach (var x in l) Moves.Forget(x); }
                foreach (var step in new[] { "copied", "unlinked", "home" }) { string f = D("도로 " + step) + "/도로" + step; Fill(f); was = Sig(f); Go(Moves.Spec(f, far)); Die("back", log, step, f, far); Moves.Reset(); Moves.Recover(); var l = Moves.All; Eq("도로: 온전함 " + step, Sig(f), was); Eq("도로: 마무리 " + step, (l.Count == 0 ? !Fs.IsLink(f) && !Fs.Exists(far + "/도로" + step) : l[0].Done && Fs.IsLink(f)) && Directory.GetFileSystemEntries(Path.GetDirectoryName(f)).Length == 1, true); foreach (var x in l) Moves.Forget(x); }
                Eq("그대로 둘 곳", new[] { "/", "/usr", "/etc", "/home", Kit.Home, Kit.Home + "/.config" }.Where(Directory.Exists).All(p => Moves.Why(p, null) != null), true); Eq("같은 디스크", Moves.Why(from, R) != null, true);
            }
            finally { Moves.Step_ = null; Moves.FileHook = null; Moves.Reset(); }
        }
        static void T_53_Space()
        {
            string d = D("공간 보기"); W(d + "/가/a", new string('x', 9000)); W(d + "/나/b", "1"); var b = new byte[3 << 20]; new Random(1).NextBytes(b); File.WriteAllBytes(d + "/나/큰.iso", b); Sys.Symlink(d + "/연결", "/usr"); var s = SpaceScan.Run(d, default); Eq("큰 순서", string.Join(",", s.Root.Subs.Select(x => x.Name)), "나,가"); Eq("개수", s.Root.Files, 3L); Eq("크기", s.Root.Size >= (3 << 20) + 9000 && s.Root.Size < (3 << 20) + 40000, true); Eq("큰 파일", s.Big.Single().path, d + "/나/큰.iso"); Eq("시스템", SpaceHint.Of("/usr/lib", true, 1).kind, Hint.Keep); Eq("수상한 이름", Safe.Odd("견적.pdf.desktop") != null && Safe.Odd("a\u202Etxt.sh") != null && Safe.Odd("보통.txt") == null, true);
        }
    }
}
