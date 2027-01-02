// 엔진의 안전 장치: 옮기기 마무리(복사본이 디스크에 적힌 뒤에만 원본 지우기) · 남은 공간 지키기 · 드라이브가 빠졌는지 · 중단된 작업 이어 하기
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using NowKit;

namespace MapNow
{
    public static unsafe partial class Engine
    {
        /// <summary>시험용: 남은 공간 · 쓰기 오류 번호(0 = 없음) · 디스크에 적기 실패를 지어냄</summary>
        internal static Func<string, long> FreeHook; internal static Func<string, int> FaultHook; internal static Func<string, bool> FlushHook;
        internal static long FreeOf(string p) => FreeHook?.Invoke(p) ?? Native.FreeSpace(p);

        // ═══════════ 옮기기 마무리 ═══════════
        /// <summary>다른 디스크로 옮길 때: 복사가 끝나도 내용은 아직 메모리에만 있을 수 있음. 묶음마다 디스크에 적은 뒤에 원본을 지움
        /// (그 사이 전원이 나가거나 드라이브가 빠져도 원본이 남아 있음)</summary>
        sealed class Settle
        {
            sealed class One { public FileItem It; public string Dst; public Native.WIN32_FILE_ATTRIBUTE_DATA Was; }
            readonly Ctx _c; readonly bool _journal; List<One> _l = new List<One>(); long _bytes; readonly Stopwatch _age = Stopwatch.StartNew(); public Settle(Ctx c, string dest) { _c = c; _journal = Safe.Journaled(dest); }
            public void Add(FileItem it, string dst, Native.WIN32_FILE_ATTRIBUTE_DATA was)
            {
                List<One> go = null; lock (this) { _l.Add(new One { It = it, Dst = dst, Was = was }); _bytes += it.Size; if (_l.Count >= 512 || _bytes >= 512L << 20 || _age.ElapsedMilliseconds > 5000) go = Take(); } if (go != null) Do(go);
            }
            List<One> Take() { var l = _l; _l = new List<One>(); _bytes = 0; _age.Restart(); return l; }
            public void Done() { List<One> l; lock (this) l = Take(); if (l.Count > 0) Do(l); }
            void Do(List<One> l)
            {
                var job = _c.Job; var bad = Safe.Flush(l.Select(x => x.Dst).ToList(), _journal); if (FlushHook != null) foreach (var x in l) if (FlushHook(x.Dst)) bad[x.Dst] = new IOException("made-up");
                void Left(One x, string why) { lock (job.Failed) job.Failed.Add(new FileItem { Src = x.It.Src, Dst = x.Dst, Error = why }); }
                foreach (var x in l)
                {
                    if (bad.TryGetValue(x.Dst, out var ex)) { Left(x, I18n.T("복사본이 디스크에 다 적혔는지 확인되지 않아, 원본을 지우지 않고 남겨 두었습니다") + " — " + ex.Message); continue; }
                    if (!Native.Stat(x.It.Src, out var now)) { Left(x, I18n.T("찾을 수 없음")); continue; }
                    if (now.Written != x.Was.Written || now.SizeLow != x.Was.SizeLow || now.SizeHigh != x.Was.SizeHigh) { Left(x, I18n.T("복사하는 동안 원본이 바뀌어, 원본을 지우지 않고 남겨 두었습니다")); continue; }
                    if (!Native.Stat(x.Dst, out var d) || (now.Attr & Native.A_REPARSE) == 0 && (d.SizeLow != now.SizeLow || d.SizeHigh != now.SizeHigh)) { Left(x, I18n.T("복사본이 제자리에 없어, 원본을 지우지 않고 남겨 두었습니다")); continue; }
                    DeleteSource(job, x.It);
                }
            }
        }

        // ═══════════ 남은 공간 ═══════════
        sealed class Room { public long Free = -1, Out, Reserve; public readonly Stopwatch Age = new Stopwatch(); public volatile bool Ok; public string Dest; public List<(string src, string[] to, bool rename)> Walk; }
        /// <summary>시스템 드라이브에 늘 남겨 둘 공간 (GB, 0 = 안 봄)</summary>
        public static int KeepGB { get => Math.Max(0, (int)Kit.GetNum("keepfree", 2)); set => Kit.Set("keepfree", value == 2 ? null : (object)value); }
        static long ReserveOf(JobSpec s, string dest)
        {
            if (s.KeepFree >= 0) return s.KeepFree; try { string sys = Path.GetPathRoot(Environment.SystemDirectory); return string.Equals(Native.VolumeRoot(dest), sys, StringComparison.OrdinalIgnoreCase) ? (long)KeepGB << 30 : 0; } catch (ArgumentException) { return 0; }
        }
        /// <summary>파일 하나를 쓰기 전에: 다 쓰면 남겨 둘 공간보다 적어질 것이면, 얼마나 필요한지 다 안 뒤에 한 번 묻고 나서 씀 (묻기 전에 디스크를 채우지 않음)</summary>
        static void Gate(Ctx c, FileItem it)
        {
            var r = c.Room; if (r == null || r.Ok || c.Clone) return; while (true)
            {
                c.Job.Wait(); lock (r)
                {
                    if (r.Ok) return; if (!r.Age.IsRunning || r.Age.ElapsedMilliseconds > 700) { r.Free = FreeOf(r.Dest); r.Out = 0; r.Age.Restart(); } if (r.Free < 0) return;
                    if (r.Free - r.Out - it.Size >= r.Reserve) { r.Out += it.Size; return; } if (r.Out > 0) { r.Age.Reset(); continue; }
                    if (c.Job.ScanDone) { Decide(c); return; } if (c.Q.Count > c.Q.BoundedCapacity - 100) return;   // 훑기가 자리를 기다리는 중: 서로 기다리지 않게 이 파일은 보냄
                }
                Thread.Sleep(60);
            }
        }
        /// <summary>다 훑은 뒤 한 번: 넉넉하면 그대로, 모자라면 묻고 거절하면 멈춤</summary>
        static void Decide(Ctx c)
        {
            var r = c.Room; var job = c.Job; lock (r)
            {
                if (r.Ok || job.Canceled) return; long free = FreeOf(r.Dest), need = Math.Max(0, job.TotalBytes - job.DoneBytes - c.NameOnly); if (free < 0 || need <= free - r.Reserve) { r.Ok = true; return; }
                need = Math.Min(need, Needed(c)); if (need <= free - r.Reserve) { r.Ok = true; return; }
                string m = need > free ? I18n.F("대상 디스크 공간이 모자랄 수 있습니다. 남은 복사 {0}, 남은 공간 {1}. 계속할까요?", Kit.Size(need), Kit.Size(free)) : I18n.F("이 작업이 끝나면 {0} 드라이브에 {1} 만 남습니다 (남겨 두기로 한 공간 {2}). 계속할까요?", Native.VolumeRoot(r.Dest).TrimEnd('\\'), Kit.Size(free - need), Kit.Size(r.Reserve));
                if (job.Confirm != null && job.Confirm(job, m)) { r.Ok = true; return; } job.Message = I18n.T("공간이 부족해 멈췄습니다."); job.Cancel();
            }
        }
        /// <summary>정말 더 필요한 공간: 대상에 이미 있어 건너뛸 것 · 덮어써서 돌려받을 것은 뺌</summary>
        static long Needed(Ctx c)
        {
            long n = 0; var s = c.S; var mode = c.AllChoice ?? s.Conflict; void One(string src, string dst, long size, long written)
            {
                if (!Native.Stat(dst, out var d)) { n += size; return; } long ds = ((long)d.SizeHigh << 32) | d.SizeLow; if (mode == Conflict.Skip) return; if (mode == Conflict.Changed && ds == size && Math.Abs(d.Written - written) <= 20_000_000) return; if (mode == Conflict.Newer && written <= d.Written + 20_000_000) return;
                n += mode == Conflict.Ask || mode == Conflict.Rename ? size : Math.Max(0, size - ds);
            }
            void Dir(string a, string b) { c.Job.Wait(); List<Native.WIN32_FIND_DATA> l; try { l = Native.List(a).ToList(); } catch (IOException) { return; } foreach (var d in l) { if (c.Excluded(d.Name)) continue; string x = a.TrimEnd('\\') + "\\" + d.Name, y = b.TrimEnd('\\') + "\\" + d.Name; if ((d.Attr & Native.A_DIR) != 0) { if (!Native.IsLink(d)) Dir(x, y); } else One(x, y, ((long)d.SizeHigh << 32) | d.SizeLow, d.Written); } }
            foreach (var (p, to, rn) in c.Room.Walk) foreach (var t in to) { if (rn || c.Clone) continue; if (Native.IsDir(p)) Dir(p, t); else if (Native.Stat(p, out var a)) One(p, t, ((long)a.SizeHigh << 32) | a.SizeLow, a.Written); }
            return n;
        }

        // ═══════════ 자리를 정한 복사 · 한 번 읽어 여러 개로 ═══════════
        internal static bool? CloneHook; static readonly bool System24 = Environment.OSVersion.Version.Build >= 26100;   // 이때부터 CopyFile 이 스스로 복제함
        /// <summary>같은 ReFS(개발자 드라이브) 안이고 Windows 가 복제로 복사해 주는지</summary>
        static bool Clones(List<(string src, string[] to, bool rename)> walk, string dest) { if (CloneHook != null) return CloneHook.Value; if (!System24 || (Native.Volume(dest)?.FS ?? "") != "ReFS") return false; return walk.All(w => Native.SameVolume(w.src, dest)); }

        /// <summary>원본마다 정해 준 자리에. 자리에 무엇이 있으면 그 이름 뒤에 번호를 붙임 (덮어쓰지 않음)</summary>
        static void ExecutePairs(Job job, string dest)
        {
            var s = job.Spec; var ctx = new Ctx { Job = job, S = s, Taken = new System.Collections.Concurrent.ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase) }; var walk = new List<(string src, string[] to, bool rename)>(); var srcs = new List<string>(); var made = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var l = s.Pairs.Select(p => { var a = Path.GetFullPath(p.src); return (src: a.Length > 3 ? a.TrimEnd('\\') : a, dst: Path.GetFullPath(p.dst).TrimEnd('\\')); }).ToList();
            foreach (var g in l.GroupBy(p => p.src, StringComparer.OrdinalIgnoreCase))
            {
                if (!Native.Exists(g.Key)) { job.Failed.Add(new FileItem { Src = g.Key, Error = I18n.T("찾을 수 없음") }); continue; } srcs.Add(g.Key); if (Native.IsDir(g.Key)) { string rs = Native.Real(g.Key).TrimEnd('\\') + "\\"; foreach (var p in g) { var up = Path.GetDirectoryName(p.dst); while (up != null && !Native.Exists(up)) up = Path.GetDirectoryName(up); if (((up == null ? p.dst : Native.Real(up)).TrimEnd('\\') + "\\").StartsWith(rs, StringComparison.OrdinalIgnoreCase)) throw new IOException(I18n.F("폴더를 그 안으로 복사 · 이동할 수 없습니다: {0}", g.Key)); } }
                foreach (var d in g.Select(p => Path.GetDirectoryName(p.dst)).Where(made.Add)) Parents(job, d); var to = g.Select(p => p.dst).ToArray();
                if (s.Op == OpKind.Move) { string t = to[0]; if (Native.SameVolume(g.Key, t) && !(Native.Exists(t) && !string.Equals(g.Key, t, StringComparison.OrdinalIgnoreCase) && (t = ctx.Free(t)) == null)) { job.TotalFiles++; if (Native.MoveFileExW(Native.L(g.Key), Native.L(t), 0)) { job.DoneFiles++; job.Renamed++; job.Trace.Move(g.Key, t); ctx.Taken.TryAdd(t, 0); } else { var ex = Native.Err(null, g.Key); job.Failed.Add(new FileItem { Src = g.Key, Dst = t, Error = ex.Message }); } continue; } to = new[] { t }; }
                walk.Add((g.Key, to, false));
            }
            Work(ctx, walk, srcs, dest);
        }
        /// <summary>없는 위 폴더들을 만들고, 맨 위의 새 폴더를 되돌릴 것으로 적음</summary>
        static void Parents(Job job, string d) { if (d == null || Native.IsDir(d)) return; Parents(job, Path.GetDirectoryName(d)); if (Native.CreateDirectoryW(Native.L(d), IntPtr.Zero)) job.Trace.Dir("", d); else if (!Native.IsDir(d)) throw Native.Err(I18n.T("폴더를 만들 수 없음"), d); }

        /// <summary>큰 파일 하나를 한 번만 읽어 모든 복사본에 씀. 조건이 안 맞거나 도중에 문제가 생기면 모두 치우고 false (하나씩 복사하는 길이 까닭을 알리고 다시 함)</summary>
        static bool Fan(Ctx c, FileItem it, List<FileItem> more)
        {
            var job = c.Job; if (c.Clone || UseCopyFile || c.S.Again != null || (it.Attr & (Native.A_ENCRYPTED | Native.A_REPARSE | Native.A_SPARSE)) != 0 || c.Fat32 && it.Size > 0xFFFFFFFFL || more.Count > 63) return false; var all = new List<FileItem> { it }; all.AddRange(more); if (all.Any(x => Native.Exists(x.Dst))) return false;
            c.Big.Wait(job.Cts.Token); int n = all.Count, chunk = Math.Min(c.T.Chunk, 16 << 20), nb = 3; var tmp = all.Select(x => Temp(c, x.Dst)).ToArray(); var hd = new SafeFileHandle[n]; var buf = new IntPtr[nb]; long cnt = 0, total = 0; bool ok = false; bool raw = c.T.NoBuf; IHasher hash = c.S.Verify ? Hashes.New(c.S.HashKind) : null; int placed = 0;
            try
            {
                foreach (var x in all) Gate(c, x); if (FaultHook != null) foreach (var x in all) if (FaultHook(x.Dst) is int fk && fk != 0) throw Native.Err(I18n.T("쓰기 실패"), x.Dst, fk); for (int i = 0; i < nb; i++) buf[i] = Native.Alloc(chunk);
                using (var hs = OpenRead(it.Src, (raw ? Native.FLAG_NO_BUFFERING : 0) | Native.FLAG_SEQUENTIAL))
                {
                    for (int i = 0; i < n; i++) { hd[i] = OpenWrite(tmp[i], raw ? Native.FLAG_NO_BUFFERING : 0); Native.SetAlloc(hd[i], it.Size); }
                    var free = new System.Collections.Concurrent.BlockingCollection<int>(nb); for (int i = 0; i < nb; i++) free.Add(i); var full = new System.Collections.Concurrent.BlockingCollection<(int b, int len)>(nb); Exception er = null; using (var stop = CancellationTokenSource.CreateLinkedTokenSource(job.Cts.Token))
                    {
                        var w = new Thread(() => { try { foreach (var (b, len) in full.GetConsumingEnumerable(stop.Token)) { int wl = raw ? (len + 4095) & ~4095 : len; foreach (var h in hd) { job.Wait(); if (!Native.WriteFile(h, (byte*)buf[b], wl, out int got, IntPtr.Zero) || got != wl) throw Native.Err(I18n.T("쓰기 실패"), it.Dst); Interlocked.Add(ref cnt, len); Interlocked.Add(ref job.DoneBytes, len); Interlocked.Add(ref job.CopiedBytes, len); Interlocked.Add(ref job.Work, len); Throttle(job, len); } free.Add(b); } } catch (OperationCanceledException) { } catch (Exception ex) { er = ex; try { stop.Cancel(); } catch (ObjectDisposedException) { } } }, 256 * 1024) { IsBackground = true, Name = "fan" }; w.Start();
                        try { while (true) { job.Wait(); int b = free.Take(stop.Token); if (!Native.ReadFile(hs, (byte*)buf[b], chunk, out int r, IntPtr.Zero)) throw Native.Err(I18n.T("읽기 실패"), it.Src); if (r == 0) break; total += r; hash?.Update((byte*)buf[b], r); full.Add((b, r), stop.Token); if (r < chunk) break; } full.CompleteAdding(); w.Join(); }
                        catch (OperationCanceledException) when (er != null) { } finally { full.CompleteAdding(); if (w.IsAlive) { stop.Cancel(); w.Join(); } } if (er != null) throw er; job.Wait();
                    }
                    if (total != it.Size) return false;   // 복사하는 동안 크기가 바뀜: 하나씩 다시
                    for (int i = 0; i < n; i++) { if (!Native.SetEof(hd[i], total)) throw Native.Err(I18n.T("파일 크기 맞추기 실패"), all[i].Dst); Finish(c, it, hs, hd[i], tmp[i]); hd[i].Dispose(); hd[i] = null; }
                }
                if (hash != null) { ulong want = hash.Final(); for (int i = 0; i < n; i++) VerifyFile(c, it, tmp[i], want, buf[0], chunk, true); }
                for (; placed < n; placed++) { string d = all[placed].Dst; try { try { Place(tmp[placed], d, false); } catch (ExistsException) { d = c.Free(d); Place(tmp[placed], d, false); } } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { all[placed].Error = ex.Message; lock (job.Failed) job.Failed.Add(all[placed]); continue; } tmp[placed] = null; CopyAcl(c, it.Src, d); Interlocked.Increment(ref job.DoneFiles); job.Trace.File(it.Src, d, false); } ok = true; return true;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is OutOfMemoryException) { Kit.Log("한 번에 여러 개로 쓰지 못해 하나씩 복사: " + ex.Message); return false; }
            finally
            {
                foreach (var h in hd) h?.Dispose(); foreach (var b in buf) Native.Free(b); for (int i = 0; i < n; i++) if (tmp[i] != null) Native.DeleteFileW(Native.L(tmp[i])); if (!ok) { Interlocked.Add(ref job.DoneBytes, -cnt); Interlocked.Add(ref job.CopiedBytes, -cnt); long done = Interlocked.Read(ref cnt); Interlocked.Add(ref job.Work, -done); } c.Big.Release();
            }
        }

        // ═══════════ 가득 참 · 드라이브가 빠짐 ═══════════
        static bool IsFull(int code) => code == 112 /*DISK_FULL*/ || code == 39 /*HANDLE_DISK_FULL*/;
        /// <summary>쓰다가 디스크가 가득 참: 비운 뒤 이어서 할지 한 번만 물음. 물을 곳이 없으면 그 파일만 실패</summary>
        static bool AskFull(Ctx c, string dst)
        {
            if (c.Job.Confirm == null) return false; int seen = c.FullAsked; lock (c.FullLock)
            {
                if (c.FullAsked != seen) return true; c.Job.Wait(); c.FullAsked++; if (c.Job.Confirm(c.Job, I18n.F("{0} 드라이브가 가득 찼습니다. 지금까지 옮긴 것과 원본은 그대로 있습니다. 자리를 비운 뒤 '계속' 을 누르면 이 파일부터 이어서 합니다.", Native.VolumeRoot(c.Room?.Dest ?? dst).TrimEnd('\\')))) return true;
                c.Job.Message = I18n.T("공간이 부족해 멈췄습니다."); c.Job.Cancel(); return false;
            }
        }
        internal static Func<string, bool> GoneHook; static bool Gone(string root) => !string.IsNullOrEmpty(root) && (GoneHook?.Invoke(root) ?? !Native.Exists(root));
        /// <summary>실패한 뒤: 드라이브 자체가 없어졌으면 나머지를 하나씩 실패시키지 않고 멈춤. 다시 꽂으면 이어서 할 수 있게 기록은 남김</summary>
        static void Alive(Ctx c)
        {
            if (c.Job.Lost || c.Roots == null) return; lock (c.Roots) { if (c.Job.Lost || c.Looked.IsRunning && c.Looked.ElapsedMilliseconds < 500) return; c.Looked.Restart(); foreach (var r in c.Roots) if (Gone(r)) { c.Job.Lost = true; c.Job.Message = I18n.F("{0} 드라이브가 빠졌거나 연결이 끊겨 멈췄습니다. 옮기지 못한 원본은 그대로 있습니다. 다시 연결한 뒤 '이어서 하기' 를 누르세요.", r.TrimEnd('\\')); c.Job.Cancel(); return; } }
        }
        /// <summary>중단됐던 작업을 이어서 할 때, 대상에 이미 있는 파일: 내용까지 같으면 끝난 것, 쓰다 만 것(원본의 앞부분이거나 아직 0 인 자리뿐)이면 다시 씀, 그 밖은 원래 규칙대로</summary>
        enum Had { Done, Torn, Other }
        static Had Before(Ctx c, FileItem it, string dst, Native.WIN32_FILE_ATTRIBUTE_DATA d)
        {
            if (Native.SameId(it.Src, dst)) return Had.Other; if (d.SizeLow == (uint)it.Size && d.SizeHigh == (uint)(it.Size >> 32) && SameBytes(c, it, dst)) return Had.Done;
            return Partial(c, it, dst, ((long)d.SizeHigh << 32) | d.SizeLow) ? Had.Torn : Had.Other;
        }
        /// <summary>쓰다 만 복사본인지: 원본보다 크지 않고, 원본과 다른 바이트는 모두 아직 쓰지 않은 0. 사람이 만든 파일이면 아님</summary>
        static bool Partial(Ctx c, FileItem it, string dst, long size)
        {
            if (size == 0) return true; if (size > it.Size || Cloud.Online(it.Attr) || Cloud.Online(dst) || Native.IsLink(dst)) return false; try
            {
                SafeFileHandle Open(string p) { var h = Native.CreateFileW(Native.L(p), Native.GENERIC_READ, Native.SHARE_READ, IntPtr.Zero, Native.OPEN_EXISTING, Native.FLAG_SEQUENTIAL, IntPtr.Zero); if (h.IsInvalid) throw Native.Err(null, p); return h; }
                using (var x = new FileStream(Open(it.Src), FileAccess.Read, 1)) using (var y = new FileStream(Open(dst), FileAccess.Read, 1)) { int n = 1 << 18; var a = new byte[n]; var b = new byte[n]; int Fill(FileStream f, byte[] t) { int k = 0, r; while (k < n && (r = f.Read(t, k, n - k)) > 0) k += r; return k; } while (true) { c.Job.Wait(); int i = Fill(x, a), j = Fill(y, b); if (j > i) return false; for (int k = 0; k < j; k++) if (b[k] != 0 && b[k] != a[k]) return false; if (j < n) return true; } }
            }
            catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
        }
    }
}
