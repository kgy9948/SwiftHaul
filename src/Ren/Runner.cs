// 이름을 실제로 바꿈: 서로 맞바꾸기 · 줄줄이 밀기도 되게 차례를 정하고, 하나라도 안 되면 모두 원래대로. 무엇을 했는지 적어 두어 앱을 껐다 켜도 되돌릴 수 있고,
// 바꾸다 꺼지면 다음에 켤 때 원래대로 되돌림. 있는 파일을 덮어쓰는 일은 없음. 리눅스판과 같은 파일
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using NowKit;

namespace MapNow.Ren
{
    /// <summary>디스크에 하는 일 (Windows · 리눅스)</summary>
    static class Dsk
    {
#if LINUX
        public const char Sep = '/';
        public static bool Exists(string p) => Nix.Stat(p) != null; public static bool IsDir(string p) => Nix.Stat(p) is { IsDir: true };
        /// <summary>이름만 바꿈. 그 자리에 무엇이 있으면 오류 (덮어쓰지 않음)</summary>
        public static void Move(string a, string b) { if (Nix.RenameNew(a, b)) return; if (Nix.Stat(a) is { } x && Nix.Stat(b) is { } y && x.Ino == y.Ino && x.Dev == y.Dev && string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) { Nix.Rename(a, b); return; } throw new IOException(I18n.F("이미 있음: {0}", b)); }
        public static IEnumerable<Item> Look(string d) { foreach (var n in Sys.Names(d)) if (One((d == "/" ? "" : d) + "/" + n) is { } i) yield return i; }
        public static Item One(string p) { if (Nix.Stat(p) is not { } s) return null; DateTime T(long ns) => DateTime.UnixEpoch.AddTicks(ns / 100).ToLocalTime(); return new Item { Path = p, Dir = Path.GetDirectoryName(p) ?? "/", Name = Path.GetFileName(p), IsDir = s.IsDir, Size = s.IsDir ? 0 : s.Size, Modified = T(s.Mns), Created = T(s.Mns) }; }
        public static bool Hidden(Item i) => i.Name.StartsWith("."); public static bool Link(string p) => Nix.Stat(p) is { IsLink: true }; public static string Full(string p) => Nix.NoSlash(Path.GetFullPath(p));
        public static HashSet<string> Names_(string d) => new HashSet<string>(Sys.Names(d), Names.Same); public static string Why(Exception e) => I18n.T(Nix.Say(e)); public static bool Busy(string p) => false; public static bool Online(Item i) => false;
        public static Stream Open(string p) => new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1);
#else
        public const char Sep = '\\';
        public static bool Exists(string p) => Native.Exists(p); public static bool IsDir(string p) => Native.IsDir(p);
        /// <summary>이름만 바꿈. 그 자리에 무엇이 있으면 오류 (덮어쓰지 않음)</summary>
        public static void Move(string a, string b) { if (FaultHook?.Invoke(a) is int f && f != 0) throw Native.Err(null, a, f); for (int k = 0; !Native.MoveFileExW(Native.L(a), Native.L(b), 0); k++) { int e = System.Runtime.InteropServices.Marshal.GetLastWin32Error(); if (e == 32 && k < 3) { Thread.Sleep(60 << k); continue; } if (e == 80 || e == 183) throw new IOException(I18n.F("이미 있음: {0}", b)); throw Native.Err(null, a, e); } } internal static Func<string, int> FaultHook;
        static DateTime T(long t) { try { return DateTime.FromFileTime(t); } catch (ArgumentOutOfRangeException) { return default(DateTime); } }
        static Item Of(string d, in Native.WIN32_FIND_DATA x) => new Item { Path = d.TrimEnd('\\') + "\\" + x.Name, Dir = d, Name = x.Name, IsDir = (x.Attr & Native.A_DIR) != 0, Size = ((long)x.SizeHigh << 32) | x.SizeLow, Modified = T(x.Written), Created = T(x.Created), Attr = x.Attr };
        public static IEnumerable<Item> Look(string d) => Native.List(d).Select(x => Of(d, x));
        public static Item One(string p) { if (p.Length <= 3) return null; var h = Native.FindFirstFileExW(Native.L(p), 1, out var x, 0, IntPtr.Zero, 0); if (h == Native.INVALID) return null; Native.FindClose(h); return Of(Path.GetDirectoryName(p), x); }
        public static bool Hidden(Item i) => (i.Attr & (Native.A_HIDDEN | Native.A_SYSTEM)) != 0; public static bool Link(string p) => Native.IsLink(p); public static string Full(string p) { p = Path.GetFullPath(p); return p.Length > 3 ? p.TrimEnd('\\') : p; }
        public static HashSet<string> Names_(string d) => new HashSet<string>(Native.List(d).Select(x => x.Name), Names.Same); public static string Why(Exception e) => Native.Code(e) == 32 || Native.Code(e) == 33 ? I18n.T("다른 프로그램이 쓰고 있습니다") : e.Message;
        /// <summary>다른 프로그램이 쓰고 있어 이름을 바꿀 수 없음</summary>
        public static bool Busy(string p) { using (var h = Native.CreateFileW(Native.L(p), Native.DELETE, 7, IntPtr.Zero, Native.OPEN_EXISTING, Native.FLAG_BACKUP | 0x00200000, IntPtr.Zero)) return h.IsInvalid; } public static bool Online(Item i) => Cloud.Online(i.Attr);
        public static Stream Open(string p) { var h = Native.CreateFileW(Native.L(p), Native.GENERIC_READ, 7, IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero); if (h.IsInvalid) throw Native.Err(null, p); return new FileStream(h, FileAccess.Read, 1); }
#endif
    }

    /// <summary>한 번의 이름 바꾸기 (되돌릴 수 있게 적어 둔 것)</summary>
    public sealed class Done { public string Id, File_, Title; public DateTime Time; public int Count; /// <summary>run 하는 중 · done 됨 · undone 되돌림</summary>
        public string State; public int Pid; public long PidStart; public List<(string from, string to)> Pairs; internal string Tag; }

    public sealed class RenameResult { public int Count; public List<(string path, string why)> Bad = new List<(string, string)>(); public Done Log; /// <summary>모두 원래대로 돌려놓음</summary>
        public bool Back; public bool Ok => Bad.Count == 0; }

    public static class Runner
    {
        // ═══════════ 목록에 담기 ═══════════
        /// <summary>고른 것들을 담음. tree = 폴더면 그 안의 파일을 모두 (폴더 자신은 빼고) · folders = 안의 폴더도 · hidden = 숨긴 것도. 연결은 따라가지 않음</summary>
        public static List<Item> Load(IEnumerable<string> paths, bool tree = false, bool folders = false, bool hidden = false, CancellationToken ct = default(CancellationToken), Action<int> say = null)
        {
            var r = new List<Item>(); var seen = new HashSet<string>(Names.Same); void Put(Item i) { if (i != null && seen.Add(i.Path)) { r.Add(i); if ((r.Count & 511) == 0) { ct.ThrowIfCancellationRequested(); say?.Invoke(r.Count); } } }
            void Walk(string d) { ct.ThrowIfCancellationRequested(); List<Item> l; try { l = Dsk.Look(d).ToList(); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return; } l.Sort((a, b) => Names.Natural(a.Name, b.Name)); foreach (var i in l) { if (!hidden && Dsk.Hidden(i)) continue; if (!i.IsDir) Put(i); } foreach (var i in l) if (i.IsDir && (hidden || !Dsk.Hidden(i)) && !Dsk.Link(i.Path)) { if (folders) Put(i); Walk(i.Path); } }
            var per = new Dictionary<string, Dictionary<string, Item>>(Names.Same); var all = paths.Select(Dsk.Full).ToList(); foreach (var g in all.GroupBy(p => Path.GetDirectoryName(p) ?? "", Names.Same).Where(g => g.Count() > 50)) try { per[g.Key] = Dsk.Look(g.Key).ToDictionary(i => i.Name, Names.Same); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) { }   // 한 폴더에서 많이 골랐으면 폴더를 한 번에 읽음
            foreach (var p in all) { Item i = per.TryGetValue(Path.GetDirectoryName(p) ?? "", out var m) && m.TryGetValue(Path.GetFileName(p), out var q) ? q : Dsk.One(p); if (tree && (i == null ? Dsk.IsDir(p) : i.IsDir && !Dsk.Link(p))) { if (folders) Put(i); Walk(p); } else Put(i); } return r;
        }
        /// <summary>사진 · 영상 · 음악에서 읽을 것을 읽어 둠 (한 번 읽은 것은 다시 읽지 않음, 온라인에만 있는 파일은 내려받지 않게 건너뜀)</summary>
        public static void Learn(IList<Item> items, CancellationToken ct = default(CancellationToken), Action<int, int> say = null)
        {
            var go = items.Where(i => i.F == null && !i.IsDir && FactReader.Knows(i.Name) && !Dsk.Online(i)).ToList(); int n = 0; if (go.Count == 0) return; System.Threading.Tasks.Parallel.ForEach(go, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Math.Min(4, Environment.ProcessorCount / 2)), CancellationToken = ct }, i => { try { using (var s = Dsk.Open(i.Path)) i.F = FactReader.Read(s, i.Name); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { i.F = new Facts(); } int k = Interlocked.Increment(ref n); if ((k & 15) == 0) say?.Invoke(k, go.Count); });
        }
        /// <summary>폴더에 지금 있는 이름들 (한 번 읽어 둠)</summary>
        public static Func<string, HashSet<string>> There() { var c = new Dictionary<string, HashSet<string>>(Names.Same); return d => { lock (c) { if (!c.TryGetValue(d, out var h)) try { c[d] = h = Dsk.Names_(d); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { c[d] = h = null; } return h; } }; }

        // ═══════════ 차례 ═══════════
        static int Depth(string p) { int n = 0; foreach (char c in p) if (c == Dsk.Sep) n++; return n; }
        /// <summary>실제로 할 이름 바꾸기들을 차례대로. 안쪽 것부터(back = 바깥쪽부터), 자리가 비는 것부터. 서로 맞물린 것은 하나만 잠깐 다른 이름을 거침</summary>
        public static List<(string from, string to)> Order(IList<(string from, string to)> l, string tag, bool back = false)
        {
            var r = new List<(string, string)>(l.Count + 8); var x = l.Select((p, i) => (p, i, d: Depth(p.from))).OrderBy(z => back ? z.d : -z.d).ThenBy(z => z.i).Select(z => z.p).ToList(); var at = new Dictionary<string, int>(Names.Same); for (int i = 0; i < x.Count; i++) at[x[i].from] = i; var st = new byte[x.Count]; int tmp = 0; var chain = new List<int>();
            for (int i = 0; i < x.Count; i++)
            {
                if (st[i] != 0) continue; chain.Clear(); int c = i; bool ring = false; while (true) { st[c] = 1; chain.Add(c); if (!at.TryGetValue(x[c].to, out int n) || n == c || st[n] == 2) break; if (st[n] == 1) { ring = n == i; break; } c = n; }
                string mid = null; if (ring) { mid = (Path.GetDirectoryName(x[i].from) ?? "").TrimEnd(Dsk.Sep) + Dsk.Sep + "~sw" + tag + "-" + (++tmp).ToString("x"); r.Add((x[i].from, mid)); } for (int k = chain.Count - 1; k > (ring ? 0 : -1); k--) r.Add((x[chain[k]].from, x[chain[k]].to)); if (ring) r.Add((mid, x[i].to)); foreach (int k in chain) st[k] = 2;
            }
            return r;
        }

        // ═══════════ 하기 ═══════════
        internal static string DirHook; internal static Action<int> Step_; public static string Dir => DirHook ?? Path.Combine(Kit.DataDir, "renames");
        /// <summary>모두 바꾸거나, 하나라도 안 되면 모두 원래대로. 멈추기(ct)도 원래대로</summary>
        public static RenameResult Run(IList<(string from, string to)> pairs, string title = null, CancellationToken ct = default(CancellationToken), Action<int, int> say = null)
        {
            var r = new RenameResult(); pairs = pairs.Where(p => p.from != p.to).ToList(); if (pairs.Count == 0) return r; var two = pairs.GroupBy(p => p.to, Names.Same).FirstOrDefault(g => g.Count() > 1); if (two != null) { foreach (var p in two) r.Bad.Add((p.from, I18n.T("같은 이름이 둘"))); return r; } foreach (var p in pairs) { var b = Names.Bad(Path.GetFileName(p.to)); if (b != null) r.Bad.Add((p.from, I18n.T(b))); } if (r.Bad.Count > 0) return r;
            string tag = Guid.NewGuid().ToString("N").Substring(0, 8); var ops = Order(pairs, tag); var log = Begin(pairs, tag, title ?? Title(pairs)); int n = 0; Exception er = null; string bad = null; using (var mark = new FileStream(Mark(log), FileMode.Create, FileAccess.Write, FileShare.ReadWrite, 1))
            {
                for (; n < ops.Count; n++) try { ct.ThrowIfCancellationRequested(); bad = ops[n].from; Dsk.Move(ops[n].from, ops[n].to); mark.WriteByte(1); mark.Flush(); Step_?.Invoke(n); if ((n & 127) == 0) say?.Invoke(n, ops.Count); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is OperationCanceledException || ex is System.ComponentModel.Win32Exception) { er = ex; break; }
                if (er != null) { Back(ops, n, r); r.Back = r.Bad.Count == 0; if (!(er is OperationCanceledException)) { string src = pairs.FirstOrDefault(p => bad == p.from).from ?? bad; r.Bad.Insert(0, (src, Dsk.Why(er))); foreach (var p in pairs) { if (r.Bad.Count >= 200) break; if (p.from != src && Dsk.Exists(p.from) && Dsk.Busy(p.from)) r.Bad.Add((p.from, I18n.T("다른 프로그램이 쓰고 있습니다"))); } } }
            }
            try { File.Delete(Mark(log)); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } if (er != null) { Forget(log); if (er is OperationCanceledException) { Kit.Log("이름 바꾸기 멈춤: " + n); throw er; } Kit.Log("이름 바꾸기 실패, 되돌림: " + er.Message); return r; }
            r.Count = pairs.Count; log.State = "done"; Head(log); r.Log = log; Trim(); Kit.Log("이름 바꿈 " + r.Count); return r;
        }
        /// <summary>앞에서부터 n 개 한 것을 거꾸로</summary>
        static void Back(List<(string from, string to)> ops, int n, RenameResult r) { for (int i = n - 1; i >= 0; i--) try { Dsk.Move(ops[i].to, ops[i].from); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.ComponentModel.Win32Exception) { r.Bad.Add((ops[i].to, I18n.F("원래대로 돌리지 못했습니다: {0}", Dsk.Why(ex)))); } }
        static string Title(IList<(string from, string to)> p) => p.Count == 1 ? Path.GetFileName(p[0].from) + " → " + Path.GetFileName(p[0].to) : I18n.F("{0} 외 {1}개", Path.GetFileName(p[0].from), p.Count - 1);
        public static List<(string, string)> Pairs(IEnumerable<Item> items) => items.Where(i => i.Changed).Select(i => (i.Path, Path.Combine(i.Dir, i.New))).ToList();

        /// <summary>되돌림 (again = 다시 함). 그 사이 없어진 것 · 자리가 찬 것은 건너뛰고 알림</summary>
        public static List<string> Undo(Done d, bool again = false, Action<int, int> say = null)
        {
            var bad = new List<string>(); if (d.Pairs == null) Fill(d); var l = again ? d.Pairs : d.Pairs.Select(p => (p.to, p.from)).ToList(); var ops = Order(l, d.Tag, !again); var skip = new HashSet<string>(Names.Same); int ok = 0; for (int i = 0; i < ops.Count; i++)
            {
                var (a, b) = ops[i]; if (skip.Contains(a)) continue; bool hop = Path.GetFileName(b).StartsWith("~sw" + d.Tag); try { if (!Dsk.Exists(a)) { bad.Add(I18n.F("찾을 수 없음: {0}", a)); skip.Add(b); continue; } Dsk.Move(a, b); if (!hop) ok++; if ((i & 127) == 0) say?.Invoke(i, ops.Count); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.ComponentModel.Win32Exception) { bad.Add((ex.Message.Contains(b) ? "" : Path.GetFileName(a) + ": ") + Dsk.Why(ex)); if (hop) skip.Add(b); else if (Path.GetFileName(a).StartsWith("~sw" + d.Tag)) { var home = ops.First(o => o.to == a).from; try { Dsk.Move(a, Dsk.Exists(home) ? Free(home) : home); } catch (Exception e2) when (e2 is IOException || e2 is UnauthorizedAccessException || e2 is System.ComponentModel.Win32Exception) { bad.Add(a + ": " + Dsk.Why(e2)); } } }
            }
            if (ok > 0) { d.State = again ? "done" : "undone"; Head(d); } return bad;
        }
        /// <summary>비어 있는 이름: "이름 (2).확장자"</summary>
        public static string Free(string p) { string dir = Path.GetDirectoryName(p); var (b, e) = Kinds.Split(Path.GetFileName(p), false); for (int i = 2; ; i++) { var q = Path.Combine(dir, Kinds.Join(b + " (" + i + ")", e)); if (!Dsk.Exists(q)) return q; } }

        // ═══════════ 적어 두기 ═══════════
        // 첫 줄 = 머리(JSON, 고쳐 쓸 수 있게 길이를 맞춤), 그 다음 줄마다 한 폴더: ["폴더","옛","새",…]
        const int HeadLen = 1024; static string Mark(Done d) => d.File_ + ".at";
        static byte[] HeadBytes(Done d) { string t = d.Title; while (true) { var s = MiniJson.Write(MiniJson.O("v", 1, "state", d.State, "time", d.Time.Ticks.ToString(), "n", d.Count, "tag", d.Tag, "pid", (double)d.Pid, "pstart", d.PidStart.ToString(), "title", t)); var b = Encoding.UTF8.GetBytes(s); if (b.Length < HeadLen) { var r = new byte[HeadLen]; for (int i = 0; i < HeadLen; i++) r[i] = (byte)' '; b.CopyTo(r, 0); r[HeadLen - 1] = (byte)'\n'; return r; } t = t.Substring(0, t.Length / 2) + "…"; } }
        static void Head(Done d) { try { using (var f = new FileStream(d.File_, FileMode.Open, FileAccess.Write, FileShare.Read)) { var b = HeadBytes(d); f.Write(b, 0, b.Length); } Changed?.Invoke(); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Kit.Log("이름 바꾸기 기록: " + ex.Message); } }
        public static event Action Changed; static long StartOf(Process p) { try { return p.StartTime.ToUniversalTime().Ticks; } catch (Exception ex) when (ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception || ex is NotSupportedException) { return 0; } }
        static Done Begin(IList<(string from, string to)> pairs, string tag, string title)
        {
            Directory.CreateDirectory(Dir); var d = new Done { Id = DateTime.Now.ToString("yyyyMMdd-HHmmss-") + tag, Title = title, Time = DateTime.Now, Count = pairs.Count, State = "run", Tag = tag, Pairs = pairs.ToList() }; using (var me = Process.GetCurrentProcess()) { d.Pid = me.Id; d.PidStart = StartOf(me); } d.File_ = Path.Combine(Dir, d.Id + ".json");
            using (var f = new FileStream(d.File_, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 1 << 16)) { var h = HeadBytes(d); f.Write(h, 0, h.Length); string dir = null; List<object> row = null; void Out() { if (row == null) return; var b = Encoding.UTF8.GetBytes(MiniJson.Write(row) + "\n"); f.Write(b, 0, b.Length); } foreach (var (a, b) in pairs) { string q = Path.GetDirectoryName(a) ?? ""; if (q != dir || row == null) { Out(); dir = q; row = new List<object> { q }; } row.Add(Path.GetFileName(a)); row.Add(Path.GetFileName(b)); } Out(); f.Flush(true); } return d;
        }
        static void Forget(Done d) { foreach (var p in new[] { d.File_, Mark(d) }) try { File.Delete(p); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } Changed?.Invoke(); }
        static Done Peek(string file)
        {
            try { using (var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { var b = new byte[HeadLen]; int n = 0, k; while (n < HeadLen && (k = f.Read(b, n, HeadLen - n)) > 0) n += k; if (n < HeadLen) return null; var j = MiniJson.Parse(Encoding.UTF8.GetString(b)); long.TryParse(MiniJson.Str(j, "time"), out long t); long.TryParse(MiniJson.Str(j, "pstart"), out long ps); if (MiniJson.Str(j, "state") == null || MiniJson.Str(j, "tag") == null || t <= 0 || t > DateTime.MaxValue.Ticks) return null; return new Done { Id = Path.GetFileNameWithoutExtension(file), File_ = file, State = MiniJson.Str(j, "state"), Time = new DateTime(t), Count = (int)MiniJson.Num(j, 0, "n"), Tag = MiniJson.Str(j, "tag"), Title = MiniJson.Str(j, "title") ?? "", Pid = (int)MiniJson.Num(j, 0, "pid"), PidStart = ps }; } }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is FormatException) { return null; }
        }
        static void Fill(Done d) { var l = new List<(string, string)>(); foreach (var line in File.ReadLines(d.File_).Skip(1)) { if (line.Length == 0) continue; var a = MiniJson.Arr(MiniJson.Parse(line)); if (a == null || a.Count < 3) continue; string q = (string)a[0]; for (int i = 1; i + 1 < a.Count; i += 2) l.Add((Path.Combine(q, (string)a[i]), Path.Combine(q, (string)a[i + 1]))); } d.Pairs = l; }
        static List<Done> Files() { if (!Directory.Exists(Dir)) return new List<Done>(); try { return Directory.GetFiles(Dir, "*.json").Select(Peek).Where(d => d != null).OrderByDescending(d => d.Time).ToList(); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return new List<Done>(); } }
        /// <summary>지난 이름 바꾸기 (새것부터)</summary>
        public static List<Done> Past() => Files().Where(d => d.State != "run").ToList();
        /// <summary>기록을 모두 지움 (파일 이름은 그대로, 되돌릴 수는 없게 됨)</summary>
        public static void Clear() { foreach (var d in Files().Where(d => d.State != "run")) Forget(d); }
        const int Keep = 60; static void Trim() { long sum = 0; int n = 0; foreach (var d in Files().Where(d => d.State != "run")) { long z; try { z = new FileInfo(d.File_).Length; } catch (IOException) { continue; } sum += z; if (++n > Keep || n > 3 && sum > 64L << 20) Forget(d); } Changed?.Invoke(); }
        /// <summary>바꾸다 꺼진 것을 원래대로 (켤 때 한 번). 알릴 말들</summary>
        public static List<string> Recover()
        {
            var r = new List<string>(); foreach (var d in Files().Where(d => d.State == "run"))
            {
                try { using (var p = Process.GetProcessById(d.Pid)) if (StartOf(p) == d.PidStart) continue; } catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException) { }
                try
                {
                    Fill(d); var ops = Order(d.Pairs, d.Tag); int n = 0; try { n = (int)Math.Min(ops.Count, new FileInfo(Mark(d)).Length); } catch (IOException) { } while (n < ops.Count && !Dsk.Exists(ops[n].from) && Dsk.Exists(ops[n].to)) n++;   // 적기 직전에 꺼진 하나
                    var res = new RenameResult(); Back(ops, n, res); foreach (var b in res.Bad) r.Add(b.path + ": " + b.why); if (n > 0) r.Insert(0, I18n.F("이름을 바꾸다 꺼진 일을 원래대로 되돌렸습니다: {0}", d.Title)); if (res.Bad.Count == 0) Forget(d); else { d.State = "undone"; Head(d); }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is FormatException || ex is InvalidCastException) { Kit.Log("이름 바꾸기 되살리기: " + ex.Message); }
            }
            return r;
        }
    }
}
