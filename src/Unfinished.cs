// 중단된 작업: 시작할 때 적어 두고 끝나면 지움. 전원이 나가거나 앱이 꺼지거나 드라이브가 빠지면 남아 있어, 다음에 이어서 하거나 쓰다 만 것만 치움
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using NowKit;

namespace MapNow
{
    public sealed class Halted
    {
        public string Tag, File_; public JobSpec Spec; public DateTime Started; public int Pid; public long PidStart;
        public string Title => I18n.T(Spec.Op == OpKind.Move ? "이동" : "복사") + " · " + (Spec.Sources.Count == 1 ? Device.Leaf(Spec.Sources[0]) : I18n.F("{0}개", Spec.Sources.Count)) + " → " + Spec.Dest;
        /// <summary>지금 이어서 할 수 없는 까닭 (할 수 있으면 null)</summary>
        public string Block
        {
            get
            {
                string r = Root(Spec.Dest); if (!Exists(r)) return I18n.F("{0} 드라이브가 연결되어 있지 않습니다", r.TrimEnd('\\', '/')); foreach (var s in Spec.Sources.Select(Root).Distinct()) if (!Exists(s)) return I18n.F("{0} 드라이브가 연결되어 있지 않습니다", s.TrimEnd('\\', '/'));
                return Spec.Sources.Any(Exists) ? null : I18n.T("원본이 남아 있지 않습니다 (이미 다 옮겨졌거나 지워짐)");
            }
        }
#if LINUX
        static bool Exists(string p) => Sys.Exists(p); static string Root(string p) => Sys.MountOf(p);
#else
        static bool Exists(string p) => Native.Exists(p); static string Root(string p) => Path.GetPathRoot(p);
#endif
    }

    public static class Unfinished
    {
        internal static string DirHook; static string Dir => DirHook ?? Path.Combine(Kit.DataDir, "unfinished"); static string FileOf(string tag) => Path.Combine(Dir, tag + ".json");
        public static event Action Changed;
        static long StartOf(Process p) { try { return p.StartTime.ToUniversalTime().Ticks; } catch (Exception ex) when (ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception || ex is NotSupportedException) { return 0; } }

        /// <summary>작업을 시작하며 적어 둠 (복사를 시작하기 전에 디스크까지)</summary>
        internal static void Begin(Job j, IList<string> sources, string dest)
        {
            var s = j.Spec; try
            {
                using (var me = Process.GetCurrentProcess()) Safe.Write(FileOf(j.Tag), MiniJson.Write(MiniJson.O("v", 1, "move", s.Op == OpKind.Move, "src", sources.Cast<object>().ToList(), "dest", dest, "verify", s.Verify, "hash", s.HashKind, "mirror", s.Mirror, "purge", s.MirrorPurge,
                    "conflict", (s.Plan != null ? Conflict.Ask : s.Conflict).ToString(), "acl", s.Acl, "times", s.Times, "attrs", s.Attrs, "streams", s.Streams, "x", s.Exclude.Cast<object>().ToList(), "start", (s.Again ?? DateTime.UtcNow).Ticks.ToString(), "pairs", s.Pairs?.SelectMany(p => new object[] { p.src, p.dst }).ToList(), "pid", (double)me.Id, "pstart", StartOf(me).ToString())));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Kit.Log("이어 하기 기록 실패: " + ex.Message); }
        }
        /// <summary>작업이 끝남: 다 했거나 사용자가 멈췄으면 지움. 드라이브가 빠졌거나 PC 를 끄는 중이면 남김</summary>
        internal static void End(Job j) { if (!j.Logged || j.Lost || j.Later) { if (j.Lost || j.Later) Changed?.Invoke(); return; } Forget(j.Tag); }
        static void Forget(string tag) { try { if (File.Exists(FileOf(tag))) { File.Delete(FileOf(tag)); Changed?.Invoke(); } } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Kit.Log("이어 하기 기록 지우기 실패: " + ex.Message); } }

        /// <summary>중단된 작업들 (지금 도는 것은 빼고)</summary>
        public static List<Halted> All()
        {
            var r = new List<Halted>(); if (!Directory.Exists(Dir)) return r; string[] fs; try { fs = Directory.GetFiles(Dir, "*.json"); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return r; }
            foreach (var f in fs) try
                {
                    var j = MiniJson.Parse(File.ReadAllText(f)); List<string> L(string k) => (MiniJson.Arr(MiniJson.Get(j, k)) ?? new List<object>()).OfType<string>().ToList(); bool B(string k) => MiniJson.Get(j, k) is bool b && b; var src = L("src"); string dest = MiniJson.Str(j, "dest"); if (src.Count == 0 || string.IsNullOrEmpty(dest)) continue;
                    if (!long.TryParse(MiniJson.Str(j, "start"), out long st) || st <= 0 || st > DateTime.MaxValue.Ticks) continue; long.TryParse(MiniJson.Str(j, "pstart"), out long ps); Enum.TryParse(MiniJson.Str(j, "conflict"), out Conflict cf);
                    var c = new Halted { Tag = Path.GetFileNameWithoutExtension(f), File_ = f, Started = new DateTime(st, DateTimeKind.Utc), Pid = MiniJson.Get(j, "pid") is double pd ? (int)pd : 0, PidStart = ps };
                    c.Spec = new JobSpec { Op = B("move") ? OpKind.Move : OpKind.Copy, Sources = src, Dest = dest, Verify = B("verify"), HashKind = MiniJson.Str(j, "hash") ?? "xxhash", Mirror = B("mirror"), MirrorPurge = B("purge"), Conflict = cf, Acl = B("acl"), Times = B("times"), Attrs = B("attrs"), Streams = B("streams"), Exclude = L("x"), Again = c.Started }; var pr = L("pairs"); if (pr.Count > 1) c.Spec.Pairs = Enumerable.Range(0, pr.Count / 2).Select(i => (pr[i * 2], pr[i * 2 + 1])).ToList();
                    if (!Running(c)) r.Add(c);
                }
                catch (Exception ex) when (ex is IOException || ex is FormatException || ex is UnauthorizedAccessException) { Kit.Log("이어 하기 기록을 읽지 못함: " + ex.Message); }
            return r.OrderBy(c => c.Started).ToList();
        }
        /// <summary>그 작업을 하던 프로그램이 아직 켜져 있음. 같은 프로그램 안이면 끝난(드라이브가 빠진) 작업인지 봄</summary>
        static bool Running(Halted c)
        {
            try { using (var p = Process.GetProcessById(c.Pid)) { if (StartOf(p) != c.PidStart) return false; using (var me = Process.GetCurrentProcess()) if (me.Id != c.Pid) return true; } } catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException) { return false; }
            return Live?.Invoke(c.Tag) ?? false;
        }
        /// <summary>이 프로그램에서 지금 도는 작업인지</summary>
#if LINUX
        internal static Func<string, bool> Live = t => { lock (Jobs.All) return Jobs.All.Any(j => j.Tag == t && Jobs.Live(j)); };
#else
        internal static Func<string, bool> Live = t => Jobs.Active.Any(j => j.Tag == t);
#endif

        /// <summary>쓰다 만 임시 파일을 치움 (그 작업이 만든 것만: 이름에 작업 표시가 있음). 치운 개수</summary>
        public static int Sweep(Halted c, CancellationToken ct = default(CancellationToken))
        {
            int n = 0; string tag = "." + c.Tag; bool Mine(string name) => name.EndsWith(".mapnow~", StringComparison.Ordinal) && name.LastIndexOf(tag, StringComparison.Ordinal) is int i && i >= 0 && name.Length - i < tag.Length + 20;
            void Walk(string src, string dst) { ct.ThrowIfCancellationRequested(); List<string> subs; try { (subs, n) = Clean(src, dst, Mine, n); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return; } foreach (var s in subs) Walk(Path.Combine(src, s), Path.Combine(dst, s)); }
            if (Directory.Exists(c.Spec.Dest)) { Clean(null, c.Spec.Dest, Mine, 0, k => n += k); foreach (var s in c.Spec.Sources) { string t = Path.Combine(c.Spec.Dest, Path.GetFileName(s.TrimEnd('\\', '/'))); if (Directory.Exists(t)) Walk(s, t); } }
            if (c.Spec.Pairs != null) { foreach (var d in c.Spec.Pairs.Select(p => Path.GetDirectoryName(p.dst)).Distinct()) if (d != c.Spec.Dest && Directory.Exists(d)) Clean(null, d, Mine, 0, k => n += k); foreach (var (s, t) in c.Spec.Pairs) if (Directory.Exists(t) && Directory.Exists(s)) Walk(s, t); }
            return n;
        }
        static void Clean(string src, string dst, Func<string, bool> mine, int n, Action<int> add) { try { add(Clean(src, dst, mine, n, false).n); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }
        /// <summary>한 폴더를 치우고 하위 폴더 이름을 돌려줌 (연결은 따라가지 않음)</summary>
        static (List<string> subs, int n) Clean(string src, string dst, Func<string, bool> mine, int n, bool down = true)
        {
            var subs = new List<string>();
#if LINUX
            foreach (var d in new DirectoryInfo(dst).EnumerateFileSystemInfos()) { if (d.LinkTarget != null) continue; if (d is DirectoryInfo) { if (down) subs.Add(d.Name); } else if (mine(d.Name)) try { d.Delete(); n++; } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }
#else
            foreach (var d in Native.List(dst).ToList()) { if (Native.IsLink(d)) continue; if ((d.Attr & Native.A_DIR) != 0) { if (down) subs.Add(d.Name); } else if (mine(d.Name)) { string p = Native.L(dst.TrimEnd('\\') + "\\" + d.Name); Native.SetFileAttributesW(p, Native.A_NORMAL); if (Native.DeleteFileW(p)) n++; } }
#endif
            return (subs, n);
        }
        /// <summary>쓰다 만 것만 치우고 기록을 지움 (다 옮긴 것과 원본은 그대로)</summary>
        public static int Drop(Halted c) { int n = Sweep(c); Forget(c.Tag); return n; }
        /// <summary>이어서 할 작업 설명. 쓰다 만 것을 먼저 치우고 앞의 기록은 지움 (새 작업이 다시 적음)</summary>
        public static JobSpec Take(Halted c) { Sweep(c); Forget(c.Tag); var s = c.Spec; s.Sources = s.Sources.Where(p => File.Exists(p) || Directory.Exists(p) || There(p)).ToList(); s.Pairs?.RemoveAll(p => !There(p.src)); return s; }
#if LINUX
        static bool There(string p) => Sys.Exists(p);
#else
        static bool There(string p) => Native.Exists(p);
#endif
    }
}
