// 1.13.0: 원본은 복사본이 디스크에 적힌 뒤에만 지움 · 남은 공간 · 중단된 작업 이어 하기 · 받은 압축 파일의 표시와 폭탄과 연결 · 속이는 이름
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using NowKit;
namespace MapNow
{
    static partial class Tests
    {
        /// <summary>시험 폴더와 다른 드라이브 (임시 폴더)</summary>
        static string Far_(string n) { string d = Path.Combine(Path.GetTempPath(), "swifthaul-h-" + Guid.NewGuid().ToString("N").Substring(0, 6), n); Directory.CreateDirectory(d); return d; }
        static void Gone_(string d) { try { Engine.DeleteTree(Path.GetDirectoryName(d)); } catch (IOException) { } }
        static Job Haul_(JobSpec s, Action<Job> set = null) { var j = new Job(s) { State = JobState.Running }; set?.Invoke(j); Engine.Run(j); return j; }

        static void T_HaulFlush()
        {
            string far = Far_("to"); if (Native.SameVolume(R, far)) { Console.WriteLine("  (다른 드라이브가 없어 건너뜀)"); return; } try
            {
                string d = Dir_("옮기기 마무리") + @"\폴더"; for (int i = 0; i < 700; i++) F_(d + @"\속" + i % 7 + @"\f" + i + ".txt", "내용 " + i); var big = new byte[9 << 20]; new Random(1).NextBytes(big); File.WriteAllBytes(d + @"\큰.bin", big); File.SetAttributes(d + @"\속0\f0.txt", FileAttributes.ReadOnly);
                // 적히지 않은 것은 원본을 남김
                Engine.FlushHook = p => p.EndsWith("f5.txt") || p.EndsWith("큰.bin"); Job j; try { j = Haul_(new JobSpec { Op = OpKind.Move, Sources = { d }, Dest = far }); } finally { Engine.FlushHook = null; }
                Eq("안 적힌 것은 실패로", j.State + " " + j.Failed.Count + " " + j.Failed.All(f => f.Error.Contains("디스크에 다 적혔는지")), "Failed 2 True"); Eq("원본이 남음", string.Join(",", Directory.GetFiles(d, "*", SearchOption.AllDirectories).Select(Path.GetFileName).OrderBy(x => x)), "f5.txt,큰.bin");
                Eq("나머지는 옮겨짐", Directory.GetFiles(far + @"\폴더", "*", SearchOption.AllDirectories).Length, 701); Eq("읽기 전용 그대로", (File.GetAttributes(far + @"\폴더\속0\f0.txt") & FileAttributes.ReadOnly) != 0, true); Eq("내용", Txt_(far + @"\폴더\속3\f3.txt"), "내용 3");
                // 이어서: 남은 것만 (같은 내용이면 원본을 지움)
                j = Haul_(new JobSpec { Op = OpKind.Move, Sources = { d }, Dest = far, Conflict = Conflict.Changed }); Eq("다시 옮기면 끝남", j.State + " " + Native.Exists(d), "Done False"); Eq("파일 수 그대로", Directory.GetFiles(far + @"\폴더", "*", SearchOption.AllDirectories).Length, 701);
                // 복사본이 사라진 경우 (누가 지움)
                string e = Dir_("사라진 복사본") + @"\a.txt"; F_(e, "하나뿐"); Engine.FlushHook = p => { File.Delete(p); return false; }; try { j = Haul_(new JobSpec { Op = OpKind.Move, Sources = { e }, Dest = far }); } finally { Engine.FlushHook = null; } Eq("복사본이 없으면 원본을 남김", Txt_(e) + " " + j.Failed.Count, "하나뿐 1");
                // 멈춤: 이미 다 쓴 것은 마무리, 원본과 대상 어느 쪽에도 없는 파일은 없음
                string k = Dir_("멈춤") + @"\폴더"; for (int i = 0; i < 400; i++) F_(k + @"\f" + i + ".txt", new string('x', 3000)); int n = 0; Engine.FaultHook = p => { if (Interlocked.Increment(ref n) == 150) _cutJob.Cancel(); return 0; }; try { j = Haul_(new JobSpec { Op = OpKind.Move, Sources = { k }, Dest = far + @"\멈춤" }, x => _cutJob = x); } finally { Engine.FaultHook = null; }
                var left = Directory.Exists(k) ? Directory.GetFiles(k).Select(Path.GetFileName).ToList() : new List<string>(); var got = Directory.GetFiles(far + @"\멈춤\폴더").Where(p => new FileInfo(p).Length == 3000).Select(Path.GetFileName).ToList(); Eq("멈춰도 잃은 것 없음", j.State + " " + left.Union(got).Count(), "Canceled 400"); Eq("끝난 것은 한쪽에만", left.Intersect(got).Count() <= 20, true);
            }
            finally { Gone_(far); }
        }
        static Job _cutJob;

        static void T_HaulRoom()
        {
            string far = Far_("to"); try
            {
                string d = Dir_("공간") + @"\폴더"; for (int i = 0; i < 300; i++) F_(d + @"\" + i % 10 + @"\f" + i + ".bin", new string('a', 10000)); long all = 300 * 10000; string ask = null; long room = 1_000_000, at0 = -1;
                long Used() => Directory.Exists(far) ? new DirectoryInfo(far).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) : 0;
                // 모자람 + 거절: 묻기 전에 디스크를 채우지 않음, 원본 그대로
                Engine.FreeHook = p => room - Used(); try
                {
                    var j = Haul_(new JobSpec { Op = OpKind.Move, Sources = { d }, Dest = far, KeepFree = 0, Threads = 4 }, x => x.Confirm = (_, m) => { ask = m; at0 = Used(); return false; }); Eq("모자라면 물음", ask != null && ask.Contains("모자랄"), true); Eq("묻기 전에 채우지 않음", at0 <= room, true); Eq("거절하면 멈춤", j.State + " " + j.Message, "Canceled 공간이 부족해 멈췄습니다.");
                    Eq("원본이나 복사본은 모두 있음", Directory.GetFiles(d, "*", SearchOption.AllDirectories).Length + Directory.GetFiles(far, "*", SearchOption.AllDirectories).Length >= 300, true); Engine.DeleteTree(far); Directory.CreateDirectory(far); Engine.DeleteTree(d); for (int i = 0; i < 300; i++) F_(d + @"\" + i % 10 + @"\f" + i + ".bin", new string('a', 10000));
                    // 넉넉함: 묻지 않음
                    ask = null; room = all + 1_000_000; j = Haul_(new JobSpec { Sources = { d }, Dest = far, KeepFree = 0 }, x => x.Confirm = (_, m) => { ask = m; return false; }); Eq("넉넉하면 묻지 않음", j.State + " " + ask, "Done ");
                    // 다시 복사(바뀐 것만): 이미 있는 것은 셈에서 뺌
                    ask = null; room = all + 500_000; j = Haul_(new JobSpec { Sources = { d }, Dest = far, Conflict = Conflict.Changed, KeepFree = 0 }, x => x.Confirm = (_, m) => { ask = m; return false; }); Eq("바뀐 것만: 헛된 물음 없음", j.State + " " + ask + j.SkippedFiles, "Done 300");
                    // 남겨 둘 공간
                    Engine.DeleteTree(far); Directory.CreateDirectory(far); ask = null; room = all + 1_000_000; j = Haul_(new JobSpec { Sources = { d }, Dest = far, KeepFree = 2_000_000 }, x => x.Confirm = (_, m) => { ask = m; return true; }); Eq("남겨 둘 공간: 물음", ask != null && ask.Contains("남겨 두기로"), true); Eq("그래도 계속", j.State + " " + Used(), "Done " + all);
                }
                finally { Engine.FreeHook = null; }
                // 쓰다가 가득 참: 비우고 계속
                string t2 = far + @"\가득"; bool full = true; int asked = 0; Engine.FaultHook = p => full && p.EndsWith("f9.bin") ? 112 : 0; try { var j = Haul_(new JobSpec { Sources = { d }, Dest = t2, KeepFree = 0 }, x => x.Confirm = (_, m) => { asked++; full = false; return m.Contains("가득"); }); Eq("비우고 계속하면 끝까지", j.State + " " + asked + " " + Directory.GetFiles(t2, "*", SearchOption.AllDirectories).Length, "Done 1 300"); full = true; asked = 0; j = Haul_(new JobSpec { Op = OpKind.Move, Sources = { d }, Dest = far + @"\가득2", KeepFree = 0 }, x => x.Confirm = (_, m) => { asked++; return false; }); Eq("멈추면 원본이 남음", j.State + " " + asked + " " + File.Exists(d + @"\9\f9.bin"), "Canceled 1 True"); } finally { Engine.FaultHook = null; }
            }
            finally { Gone_(far); }
        }

        static void T_HaulCut()
        {
            string far = Far_("to"), log = Dir_("기록"); Unfinished.DirHook = log; try
            {
                // 드라이브가 빠짐: 하나씩 실패시키지 않고 멈춤, 기록이 남아 이어서 함
                string d = Dir_("중단") + @"\폴더"; for (int i = 0; i < 300; i++) F2_(d + @"\" + i % 10 + @"\f" + i + ".txt", "내용 " + i); int n = 0; bool gone = false; Engine.GoneHook = r => gone; Engine.FaultHook = p => { if (Interlocked.Increment(ref n) > 120) { gone = true; return 21 /*NOT_READY*/; } return 0; };
                Job j; try { j = Haul_(new JobSpec { Op = OpKind.Move, Sources = { d }, Dest = far, Threads = 2, Retries = 0 }); } finally { Engine.GoneHook = null; Engine.FaultHook = null; } Eq("빠지면 멈추고 까닭", j.State + " " + j.Lost + " " + (j.Failed.Count < 10) + " " + j.Message.Contains("이어서 하기"), "Failed True True True");
                var l = Unfinished.All(); Eq("기록이 남음", l.Count + " " + l[0].Spec.Op + " " + (l[0].Block ?? "-"), "1 Move -"); string tree = far + @"\폴더"; var rest = Directory.GetFiles(d, "*.txt", SearchOption.AllDirectories).Where(x => !File.Exists(tree + x.Substring(d.Length))).Select(x => x.Substring(d.Length)).ToList(); string half = tree + rest[0], ha = Path.GetDirectoryName(half); Directory.CreateDirectory(ha);
                // 쓰다 만 것: 만든 시간은 원본 것, 수정한 시간은 지금 (CopyFile 이 끊긴 모양) · 임시 파일 · 사용자가 그 사이 만든 다른 파일
                { var b0 = File.ReadAllBytes(d + rest[0]); for (int i = 4; i < b0.Length; i++) b0[i] = 0; File.WriteAllBytes(half, b0); } string mine = tree + rest[1], w0 = Txt_(d + rest[0]), w1 = Txt_(d + rest[1]); Directory.CreateDirectory(Path.GetDirectoryName(mine)); File.WriteAllText(mine, "그 사이 내가 만든 글"); File.WriteAllText(ha + @"\큰.bin." + l[0].Tag + "1.mapnow~", "임시"); File.WriteAllText(ha + @"\남.bin.0123456712.mapnow~", "남의 것");
                var s = Unfinished.Take(l[0]); Eq("우리 임시 파일만 치움", File.Exists(ha + @"\큰.bin." + l[0].Tag + "1.mapnow~") + " " + File.Exists(ha + @"\남.bin.0123456712.mapnow~"), "False True"); s.Conflict = Conflict.Rename; j = Haul_(s);
                Eq("이어서 끝냄", j.State + " " + Native.Exists(d) + " " + Unfinished.All().Count, "Done False 0"); Eq("쓰다 만 것은 다시 씀", Txt_(half), w0); Eq("내가 만든 것은 그대로", Txt_(mine) + "|" + Txt_(Path.Combine(Path.GetDirectoryName(mine), Path.GetFileNameWithoutExtension(mine) + " (2).txt")), "그 사이 내가 만든 글|" + w1); Eq("끝낸 것을 또 만들지 않음", Directory.GetFiles(tree, "* (2).txt", SearchOption.AllDirectories).Length, 1);
                // 진짜로 죽은 프로그램
                string e = Dir_("죽음") + @"\폴더"; for (int i = 0; i < 400; i++) F2_(e + @"\f" + i + ".txt", new string('y', 20000) + i); for (int i = 0; i < 2; i++) { var big = new byte[40 << 20]; new Random(i).NextBytes(big); File.WriteAllBytes(e + @"\큰" + i + ".bin", big); }
                string was = Hash_(e); var p0 = Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "--haul-stub \"" + log + "\" \"" + e + "\" \"" + far + "\"") { UseShellExecute = false }); var sw = Stopwatch.StartNew(); while (sw.ElapsedMilliseconds < 20000 && !p0.HasExited && (!Directory.Exists(far + @"\폴더2") && Directory.GetFiles(far + @"\폴더", "f1*.txt").Length < 30)) Thread.Sleep(5); Thread.Sleep(40); if (!p0.HasExited) p0.Kill(); p0.WaitForExit();
                l = Unfinished.All(); Eq("죽은 작업을 알아봄", l.Count, 1); if (l.Count == 1) { var t = l[0]; j = Haul_(Unfinished.Take(t)); Eq("죽은 뒤 이어서", j.State + " " + Native.Exists(e), "Done False"); var at = Directory.GetFiles(far + @"\폴더", "f*.txt").Concat(Directory.GetFiles(far + @"\폴더", "큰*.bin")).ToList(); Eq("모두 온전함", at.Count + " " + (HashOf_(at) == was), "402 True"); Eq("찌꺼기 없음", Directory.GetFiles(far + @"\폴더", "*.mapnow~").Length, 0); }
                // 멈춘 것은 기록하지 않음
                string g = Dir_("취소") + @"\x.txt"; F_(g, "1"); Engine.FaultHook = p => { _cutJob.Cancel(); return 0; }; try { Haul_(new JobSpec { Sources = { g }, Dest = far }, x => _cutJob = x); } finally { Engine.FaultHook = null; } Eq("스스로 멈춘 것은 남기지 않음", Unfinished.All().Count, 0); File.WriteAllText(log + @"\x.json", "{깨짐"); Eq("깨진 기록은 건너뜀", Unfinished.All().Count, 0);
            }
            finally { Unfinished.DirHook = null; Gone_(far); }
        }
        static string HashOf_(IEnumerable<string> l) { using (var h = System.Security.Cryptography.SHA256.Create()) return string.Join("", l.OrderBy(Path.GetFileName, StringComparer.Ordinal).Select(f => { using (var s = File.OpenRead(f)) return Path.GetFileName(f) + BitConverter.ToString(h.ComputeHash(s)).Substring(0, 20); })).GetHashCode().ToString(); } static string Hash_(string d) => HashOf_(Directory.GetFiles(d));
        /// <summary>중간에 죽일 프로그램</summary>
        internal static int HaulStub(string[] a) { Unfinished.DirHook = a[1]; Haul_(new JobSpec { Op = OpKind.Move, Sources = { a[2] }, Dest = a[3], Threads = 2 }); return 0; }

        static void Zip_(string f, params (string n, string t)[] l) { Directory.CreateDirectory(Path.GetDirectoryName(f)); using (var z = new ZipArchive(File.Create(f), ZipArchiveMode.Create, false, Encoding.UTF8)) foreach (var (n, t) in l) using (var w = new StreamWriter(z.CreateEntry(n).Open(), new UTF8Encoding(false))) w.Write(t); }
        static ZipNow.OpResult Un_(string f, string to, params string[] only) => ZipNow.Archive.Extract(ZipNow.Archive.Open(f, null), to, only.Length == 0 ? null : only, ZipNow.Conflict.Overwrite, null, default(CancellationToken));
        static void T_HaulArc()
        {
            string d = Dir_("나쁜 압축"); Zip_(d + @"\a.zip", ("글.txt", "안녕"), ("con.txt", "장치"), ("속/NUL", "x"), ("../../밖.txt", "밖"), ("a:b.txt", "흐름")); var r = Un_(d + @"\a.zip", d + @"\푼 것"); Eq("장치 이름 · 밖 · 숨은 흐름", string.Join(",", Directory.GetFiles(d + @"\푼 것", "*", SearchOption.AllDirectories).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal)), "_NUL,_con.txt,a_b.txt,글.txt,밖.txt"); Eq("밖에는 없음", File.Exists(d + @"\밖.txt") || File.Exists(Path.Combine(R, "밖.txt")), false); Eq("표시 없음", Safe.Mark(d + @"\푼 것\글.txt"), null);
        }
        static void T_HaulMark()
        {
            string d = Dir_("받은 압축"); Zip_(d + @"\a.zip", ("setup.exe", "MZ"), ("속/글.txt", "안녕")); Safe.SetMark(d + @"\a.zip", "[ZoneTransfer]\r\nZoneId=3\r\nHostUrl=https://x/y\r\n"); Eq("표시 읽기 (주소는 빼고)", Safe.Mark(d + @"\a.zip"), "[ZoneTransfer]\r\nZoneId=3\r\n"); Un_(d + @"\a.zip", d + @"\zip"); Eq("zip 에서", Safe.Mark(d + @"\zip\setup.exe") != null && Safe.Mark(d + @"\zip\속\글.txt") != null, true); Un_(d + @"\a.zip", d + @"\zip"); Eq("덮어쓴 것도", Safe.Mark(d + @"\zip\setup.exe") != null, true);
            if (ZipNow.Tar.Available) { Kit.Run(ZipNow.Tar.Exe, "-cf \"" + d + @"\b.tar"" -C """ + d + @"\zip"" setup.exe", out _, 20000); Safe.SetMark(d + @"\b.tar", "[ZoneTransfer]\r\nZoneId=3\r\n"); Un_(d + @"\b.tar", d + @"\tar"); Eq("tar 에서", Safe.Mark(d + @"\tar\setup.exe") != null, true); }
            Safe.SetMark(d + @"\zip\setup.exe", "[ZoneTransfer]\r\nZoneId=1\r\n"); Eq("내부 네트워크는 표시 아님", Safe.Mark(d + @"\zip\setup.exe"), null);
        }
        static void T_HaulBomb()
        {
            string d = Dir_("폭탄"), z = d + @"\b.zip"; Zip_(z, ("큰.txt", new string('0', 3_000_000)), ("작은.txt", "작음")); var b = File.ReadAllBytes(z);   // 적힌 크기만 줄임: 풀면 더 나옴
            for (int i = 0; i + 46 < b.Length; i++) if (b[i] == 'P' && b[i + 1] == 'K' && b[i + 2] == 1 && b[i + 3] == 2 && BitConverter.ToUInt32(b, i + 24) == 3_000_000) BitConverter.GetBytes(1000u).CopyTo(b, i + 24); File.WriteAllBytes(z, b); var r = Un_(z, d + @"\푼 것"); Eq("적힌 것보다 많이 나오면 멈춤", r.Errors.Count > 0 && (!File.Exists(d + @"\푼 것\큰.txt") || new FileInfo(d + @"\푼 것\큰.txt").Length <= 1 << 20) && Txt_(d + @"\푼 것\작은.txt") == "작음", true);
            Zip_(z, ("큰.txt", new string('0', 3_000_000))); Engine.FreeHook = p => 1_000_000; try { string er = null; try { Un_(z, d + @"\안 됨"); } catch (IOException ex) { er = ex.Message; } Eq("자리가 모자라면 시작하지 않음", er != null && er.Contains("아무것도 풀지") && !File.Exists(d + @"\안 됨\큰.txt"), true); } finally { Engine.FreeHook = null; }
        }
        static void T_HaulTarLink()
        {
            if (!ZipNow.Tar.Available) return; string d = Dir_("연결 든 tar"), fam = d + @"\내 문서"; F_(fam + @"\가족.txt", "하나뿐"); F_(d + @"\src\ok.txt", "괜찮음"); Junction(d + @"\src\사진", fam);
            // 연결이 든 압축 파일: 가리키는 폴더의 파일은 그대로, 나온 것에도 없음 (풀기 도중의 임시 폴더에 연결이 생긴 것으로 흉내)
            var m = typeof(ZipNow.Archive).GetMethod("Merge", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic); var r = (ZipNow.OpResult)m.Invoke(null, new object[] { d + @"\src", d + @"\to", null, ZipNow.Conflict.Overwrite }); Eq("연결 너머 파일을 가져오지 않음", Txt_(fam + @"\가족.txt") + " " + Directory.Exists(d + @"\to\사진") + " " + Txt_(d + @"\to\ok.txt") + " " + r.Errors.Count, "하나뿐 False 괜찮음 1");
            // 옵션처럼 생긴 이름 · 따옴표가 든 이름은 명령 줄로 넘기지 않음
            Eq("이름이 옵션이 되지 않음", ZipNow.Tar.AnsiSafe(new[] { "--use-compress-program=calc" }) || ZipNow.Tar.AnsiSafe(new[] { "a\" -P \"b" }) || ZipNow.Tar.AnsiSafe(new[] { "@x" }), false); Eq("보통 이름은 됨", ZipNow.Tar.AnsiSafe(new[] { "a b.txt", "x/y.txt" }), true);
            F_(d + @"\in\-P.txt", "하나"); F_(d + @"\in\둘.txt", "둘"); Kit.Run(ZipNow.Tar.Exe, "-cf \"" + d + @"\o.tar"" -C """ + d + @"\in"" .", out _, 20000); var a = ZipNow.Archive.Open(d + @"\o.tar", null); var nm = a.Entries.First(e => e.Name.EndsWith("-P.txt")).Name; ZipNow.Archive.Extract(a, d + @"\out", new[] { nm }, ZipNow.Conflict.Overwrite, null, default(CancellationToken)); Eq("줄표로 시작하는 이름도 풀림", Directory.GetFiles(d + @"\out", "*", SearchOption.AllDirectories).Select(Path.GetFileName).SingleOrDefault(), "-P.txt");
        }
        static void T_HaulOdd()
        {
            bool O(string n) => Safe.Odd(n) != null; Eq("방향 뒤집기", O("사진\u202Egpj.exe") && O("x\u2066y.txt"), true); Eq("문서인 척", O("견적서.pdf.exe") && O("a.JPG .scr") && O("보고서.hwp.lnk"), true); Eq("긴 빈칸", O("사진.jpg" + new string(' ', 40) + ".exe"), true); Eq("안 보이는 글자", O("a\u200Bb.txt"), true);
            Eq("보통 이름은 아님", O("setup.exe") || O("v1.2.exe") || O("my.archive.zip") || O("한글 이름 (1).txt") || O("README") || O(".gitignore") || O("a.pdf") || O("가족\u00ADx.txt") || O("👨‍👩‍👧.jpg"), false); Eq("보이게 그림", Safe.Show("a\u202Eb"), "a\u25AFb"); var s = "보통.txt"; Eq("보통 이름은 그대로", ReferenceEquals(Safe.Show(s), s), true);
        }
        static void T_HaulWrite()
        {
            string f = Dir_("통째로") + @"\목록.json"; Safe.Write(f, "{\"a\":1}"); File.SetAttributes(f, FileAttributes.Normal); using (new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read)) try { Safe.Write(f, "새 것"); Eq("잠긴 파일", "오류 없음", "오류"); } catch (IOException) { } Eq("못 쓰면 앞의 것이 그대로", Txt_(f) + " " + Directory.GetFiles(Path.GetDirectoryName(f)).Length, "{\"a\":1} 1"); Safe.Write(f, "새 것"); Eq("바꿔 씀", Txt_(f), "새 것");
        }
        /// <summary>서버가 알려 준 이름이 폴더 밖을 가리켜도 안에만</summary>
        static void T_HaulNames() { string d = Dir_("서버 이름"); Eq("밖으로 나가지 않음", ZipNow.Zip.SafeJoin(d, @"..\..\나쁨.exe"), d + @"\나쁨.exe"); Eq("절대 경로", ZipNow.Zip.SafeJoin(d, @"C:\Windows\x.exe"), d + @"\C_\Windows\x.exe"); Eq("없는 이름", ZipNow.Zip.SafeJoin(d, ".."), null); }
        static void T_HaulAcl()
        {
            string d = Dir_("권한") + @"\폴더"; F_(d + @"\a.txt", "1"); var who = new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.BuiltinGuestsSid, null); var fs = File.GetAccessControl(d + @"\a.txt"); fs.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(who, System.Security.AccessControl.FileSystemRights.Read, System.Security.AccessControl.AccessControlType.Allow)); File.SetAccessControl(d + @"\a.txt", fs); var ds = Directory.GetAccessControl(d); ds.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(who, System.Security.AccessControl.FileSystemRights.ListDirectory, System.Security.AccessControl.AccessControlType.Allow)); Directory.SetAccessControl(d, ds);
            bool Has(System.Security.AccessControl.FileSystemSecurity s) => s.GetAccessRules(true, false, typeof(System.Security.Principal.SecurityIdentifier)).Cast<System.Security.AccessControl.FileSystemAccessRule>().Any(r => r.IdentityReference.Equals(who)); foreach (bool acl in new[] { true, false }) { string to = Dir_("권한 to" + acl); Haul_(new JobSpec { Sources = { d }, Dest = to, Acl = acl }); Eq("권한까지 복사 " + acl, Has(File.GetAccessControl(to + @"\폴더\a.txt")) + " " + Has(Directory.GetAccessControl(to + @"\폴더")), acl + " " + acl); }
        }

        // ═══════════ 자리 남기고 옮기기 ═══════════
        static void Fill_(string d) { for (int i = 0; i < 120; i++) F2_(d + @"\속 " + i % 6 + @"\f" + i + ".txt", "내용 " + i); Directory.CreateDirectory(d + @"\빈 폴더"); var b = new byte[9 << 20]; new Random(4).NextBytes(b); File.WriteAllBytes(d + @"\큰.bin", b); File.SetAttributes(d + @"\속 1\f1.txt", FileAttributes.ReadOnly | FileAttributes.Hidden); }
        static string Sig_(string d) { var l = new List<string>(); void W(string p, string r) { foreach (var x in Native.List(p)) { string q = p + "\\" + x.Name; if ((x.Attr & 0x10) != 0) { l.Add(r + x.Name + "/"); W(q, r + x.Name + "/"); } else using (var h = System.Security.Cryptography.SHA256.Create()) using (var f = File.OpenRead(q)) l.Add(r + x.Name + " " + x.Written + " " + (x.Attr & 3) + " " + BitConverter.ToString(h.ComputeHash(f)).Substring(0, 12)); } } W(d, ""); l.Sort(StringComparer.Ordinal); return l.Count + ":" + string.Join("|", l).GetHashCode(); }
        static Exception Err_(Action a) { try { a(); return null; } catch (Exception ex) { return ex; } }
        static void T_MoveAway()
        {
            string far = Far_("먼 곳"); if (Native.SameVolume(R, far)) return; Moves.FileHook = Dir_("옮긴 목록") + @"\moved.json"; Moves.Reset(); try
            {
                string from = Dir_("앱") + @"\100%TEMP% 게임 & 자료"; Fill_(from); string was = Sig_(from); var j = new Job(Moves.Spec(from, far)) { State = JobState.Running }; Engine.Run(j); Eq("옮김", j.State + " " + j.Message, "Done "); Eq("연결이 남음", Native.IsLink(from) + " " + Links.Target(from), "True " + far + @"\100%TEMP% 게임 & 자료"); Eq("앞의 경로로 그대로 읽힘", Sig_(from), was); Eq("새 자리에 진짜", Sig_(far + @"\100%TEMP% 게임 & 자료"), was); Eq("찌꺼기 없음", Directory.GetFileSystemEntries(Path.GetDirectoryName(from)).Length, 1);
                F_(from + @"\새로.txt", "앞의 경로로 씀"); var a = Moves.All.Single(); Eq("상태", Moves.StateOf(a) + " " + a.Files, "Ok 121"); Moves.Reset(); a = Moves.All.Single(); Eq("목록이 남음", a.From + a.Step, from + "done");
                Eq("두 번은 안 됨", Moves.Why(from, far) != null, true); was = Sig_(from);
                // 도로 가져오기
                j = new Job(Moves.BackSpec(a)) { State = JobState.Running }; Engine.Run(j); Eq("도로 가져옴", j.State + " " + j.Message + Native.IsLink(from) + " " + Sig_(from), "Done False " + was); Eq("먼 곳은 비움", Native.Exists(a.To) + " " + Moves.All.Count + " " + Directory.GetFileSystemEntries(Path.GetDirectoryName(from)).Length, "False 0 1");
                // 쓰는 중인 파일이 있으면: 원본 그대로, 복사본은 치움
                using (new FileStream(from + @"\새로.txt", FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { j = new Job(Moves.Spec(from, far)) { State = JobState.Running }; Engine.Run(j); } Eq("쓰는 중이면 옮기지 않음", j.State + " " + j.Message.Contains("쓰고 있는 프로그램") + " " + Native.IsLink(from) + " " + (Sig_(from) == was) + " " + Native.Exists(far + @"\" + Path.GetFileName(from)) + " " + Moves.All.Count, "Failed True False True False 0");
                // 옮기는 사이에 바뀜
                Moves.Step_ = s => { if (s == "copied") File.AppendAllText(from + @"\새로.txt", " 더"); }; j = new Job(Moves.Spec(from, far)) { State = JobState.Running }; Engine.Run(j); Moves.Step_ = null; Eq("바뀌면 옮기지 않음", j.State + " " + j.Message.Contains("바뀌었습니다") + " " + Txt_(from + @"\새로.txt") + " " + Native.Exists(far + @"\" + Path.GetFileName(from)), "Failed True 앞의 경로로 씀 더 False");
                Moves.Step_ = s => { if (s == "renamed") File.WriteAllText(Directory.GetDirectories(Path.GetDirectoryName(from)).Single() + @"\늦게.txt", "늦게"); }; j = new Job(Moves.Spec(from, far)) { State = JobState.Running }; Engine.Run(j); Moves.Step_ = null; Eq("이름을 바꾼 뒤에 바뀌어도", j.State + " " + Txt_(from + @"\늦게.txt") + " " + Native.IsLink(from), "Failed 늦게 False");
                // 자리가 모자람 · 안에 연결이 있음 · 안 되는 폴더
                Engine.FreeHook = p => 1000; try { j = new Job(Moves.Spec(from, far)) { State = JobState.Running }; Engine.Run(j); Eq("자리가 모자라면 시작하지 않음", j.State + " " + j.Message.Contains("모자랍니다") + " " + Native.Exists(far + @"\" + Path.GetFileName(from)), "Failed True False"); } finally { Engine.FreeHook = null; }
                string fam = Dir_("가족") ; F_(fam + @"\x.txt", "하나뿐"); Junction(from + @"\연결", fam); j = new Job(Moves.Spec(from, far)) { State = JobState.Running }; Engine.Run(j); Eq("안에 연결이 있으면 안 함", j.State + " " + j.Message.Contains("연결이 있어") + " " + Txt_(fam + @"\x.txt"), "Failed True 하나뿐");
                string W(Environment.SpecialFolder f) => Environment.GetFolderPath(f); foreach (var p in new[] { @"C:\", @"C:\Windows", @"C:\Windows\System32", @"C:\Users", W(Environment.SpecialFolder.UserProfile), W(Environment.SpecialFolder.MyDocuments), W(Environment.SpecialFolder.ProgramFiles), W(Environment.SpecialFolder.LocalApplicationData), W(Environment.SpecialFolder.CommonApplicationData), W(Environment.SpecialFolder.LocalApplicationData) + @"\Packages" }) if (Native.IsDir(p)) Eq("그대로 둘 폴더 " + p.Length, Moves.Why(p, null) != null, true); Eq("없는 폴더", Moves.Why(R + @"\없음", far) != null, true); Eq("같은 드라이브", Moves.Why(fam, R) != null, true); Eq("네트워크로", Moves.Why(fam, @"\\localhost\x") != null, true);
                // 복사본 자리에 사람이 넣은 것이 있으면 치우지 않음
                string g = Dir_("섞임") + @"\g"; Fill_(g); Moves.Step_ = s => { if (s == "copied") { File.WriteAllText(far + @"\g\내 것.txt", "사람이 넣음"); } }; j = new Job(Moves.Spec(g, far)) { State = JobState.Running }; Engine.Run(j); Moves.Step_ = null; Eq("남의 것이 섞이면 지우지 않음", j.State + " " + Txt_(far + @"\g\내 것.txt") + " " + Native.IsLink(g), "Failed 사람이 넣음 False");
            }
            finally { Moves.Step_ = null; Moves.FileHook = null; Moves.Reset(); Gone_(far); }
        }
        /// <summary>어느 단계에서 죽어도: 다음에 켰을 때 앞의 경로에 온전한 것이 있음</summary>
        static void T_MoveDie()
        {
            string far = Far_("먼 곳"), log = Dir_("죽음 목록") + @"\moved.json"; if (Native.SameVolume(R, far)) return; Moves.FileHook = log; try
            {
                foreach (var step in new[] { "copied", "swap", "renamed", "linked" }) { string from = Dir_("죽음 " + step) + @"\폴더" + step; Fill_(from); string was = Sig_(from); Die_(log, "go", step, from, far); Moves.Reset(); Eq("기록 " + step, Moves.All.Count, 1); Moves.Recover(); Eq("온전함 " + step, Sig_(from), was); var left = Moves.All; Eq("마무리 " + step, left.Count == 0 && !Native.IsLink(from) && !Native.Exists(far + @"\폴더" + step) || left.Count == 1 && left[0].Done && Native.IsLink(from) && Sig_(left[0].To) == was, true); Eq("찌꺼기 " + step, Directory.GetFileSystemEntries(Path.GetDirectoryName(from)).Length, 1); foreach (var a in left) Moves.Forget(a); }
                foreach (var step in new[] { "copied", "unlinked", "home" }) { string from = Dir_("도로 " + step) + @"\도로" + step; Fill_(from); string was = Sig_(from); var j = new Job(Moves.Spec(from, far)) { State = JobState.Running }; Engine.Run(j); Eq("준비 " + step, j.State, "Done"); Die_(log, "back", step, from, far); Moves.Reset(); Moves.Recover(); Eq("도로: 온전함 " + step, Sig_(from), was); var left = Moves.All; Eq("도로: 마무리 " + step, left.Count == 0 && !Native.IsLink(from) && !Native.Exists(far + @"\도로" + step) || left.Count == 1 && left[0].Done && Native.IsLink(from), true); Eq("도로: 찌꺼기 " + step, Directory.GetFileSystemEntries(Path.GetDirectoryName(from)).Length, 1); foreach (var a in left) Moves.Forget(a); }
                // 드라이브가 없을 때 · 연결이 지워졌을 때
                string f = Dir_("연결 잃음") + @"\폴더"; Fill_(f); string sg = Sig_(f); Engine.Run(new Job(Moves.Spec(f, far)) { State = JobState.Running }); var w = Moves.All.Single(); Fs.Unlink(f); Eq("연결 없음", Moves.StateOf(w), "NoLink"); Moves.Mend(w); Eq("다시 이음", Moves.StateOf(w) + " " + Sig_(f), "Ok " + sg); Fs.Unlink(f); Directory.CreateDirectory(f); Eq("다른 폴더", Moves.StateOf(w) + " " + (Err_(() => Moves.Mend(w)) != null), "Other True"); w.To = @"Q:\없는 곳\폴더"; Eq("드라이브 없음", Moves.StateOf(w), "NoDrive"); File.WriteAllText(log, "[{\"from\":\"a\"},5,{\"id\":\"zz\"}]"); Moves.Reset(); Eq("깨진 목록", Moves.All.Count, 0);
            }
            finally { Moves.FileHook = null; Moves.Reset(); Gone_(far); }
        }
        static void Die_(string log, string what, string step, string from, string far) { var p = Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "--move-stub \"" + string.Join("\" \"", log, what, step, from, far) + "\"") { UseShellExecute = false }); if (!p.WaitForExit(60000)) p.Kill(); }
        internal static int MoveStub(string[] a) { Kit.Meta = new AppMeta { Name = "MapNowTests", Repo = "x/x", DescKo = "", DescEn = "" }; I18n.Init("ko"); Moves.FileHook = a[1]; Moves.Step_ = s => { if (s == a[3]) { Process.GetCurrentProcess().Kill(); Thread.Sleep(10000); } }; Engine.Run(new Job(a[2] == "go" ? Moves.Spec(a[4], a[5]) : Moves.BackSpec(Moves.All.Single(x => x.From == a[4]))) { State = JobState.Running }); return 0; }
        static void T_HaulSpace()
        {
            string d = Dir_("공간 보기"), far = Dir_("공간 먼 곳"); F_(d + @"\가\나\x.bin", new string('x', 9000)); F_(d + @"\가\y.bin", new string('y', 100)); F_(d + @"\다\z.bin", new string('z', 5000)); F_(d + @"\w.txt", "w"); F_(far + @"\큰 것.bin", new string('q', 99999)); Junction(d + @"\연결", far); var big = new byte[3 << 20]; File.WriteAllBytes(d + @"\다\큰.iso", big); var s = SpaceScan.Run(d, default(CancellationToken));
            Eq("합계", s.Root.Size + " " + s.Root.Files + " " + s.Dirs, (12288 + 100 + 8192 + 1 + (3 << 20)) + " 5 4"); Eq("큰 순서, 연결은 세지 않음", string.Join(",", s.Root.Subs.Select(x => x.Name)), "다,가"); Eq("속은 나중에", s.Root.Subs[1].Cutoff + " " + s.Root.Subs[1].Files, "True 2"); SpaceScan.Fill(s.Root.Subs[1], default(CancellationToken)); Eq("들어가면 그때 봄", s.Root.Subs[1].Subs.Single().Path, d + @"\가\나"); Eq("큰 파일", s.Big.Single().path, d + @"\다\큰.iso"); long was = s.Root.Size, n = s.Root.Subs[0].Size; SpaceScan.Drop(s.Root.Subs[0]); Eq("지운 뒤 셈", s.Root.Size + " " + s.Root.Subs.Count, (was - n) + " 1");
            var c = new CancellationTokenSource(); c.Cancel(); Eq("멈춤", Err_(() => SpaceScan.Run(d, c.Token)) is OperationCanceledException, true); Hint H(string p, bool dir = true) => SpaceHint.Of(p, dir, 1).kind; string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows); Eq("그대로 둘 것", H(win) + " " + H(win + @"\System32\drivers") + " " + H(win + @"\WinSxS") + " " + H(@"C:\pagefile.sys", false), "Keep Keep Keep Keep"); Eq("지워도 되는 것", H(Path.GetTempPath().TrimEnd('\\')) + " " + H(d + @"\node_modules") + " " + H(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\CrashDumps"), "Again Again Again"); Eq("디스크 이미지", H(d + @"\x.iso", false) + " " + H(d + @"\x.txt", false), "Look None");
        }
        static void T_HaulReport() { var j = new Job(new JobSpec { Op = OpKind.Move, Sources = { @"D:\=1+1.txt" }, Dest = @"E:\x" }); j.Failed.Add(new FileItem { Src = "=cmd\"|'/c calc'!A1", Error = "까닭" }); j.Notes.Add("a\u202Eb"); Eq("글", Report.Text(j).Contains("실패 1개") && Report.Text(j).Contains("a\u25AFb"), true); Eq("표의 셈으로 읽히지 않음", Report.Csv(j).Contains("\"'=cmd\"\"|") && !Report.Csv(j).Contains(",\"="), true); }
        static void T_HaulSay() { I18n.Init("en"); try { Eq("경로 속 이름은 옮기지 않음", I18n.T("이동 · x → Q:\\보관\\휴지통"), I18n.T("이동") + @" · x → Q:\보관\휴지통"); Eq("보통 말은 옮김", System.Text.RegularExpressions.Regex.IsMatch(I18n.T("휴지통 · 설정"), "[가-힣]"), false); } finally { I18n.Init("ko"); } }
    }
}
