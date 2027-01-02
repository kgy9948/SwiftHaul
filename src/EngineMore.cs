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
        sealed class Room { public long Free = -1, Out, Reserve; public readonly Stopwatch Age = new Stopwatch(); public volatile bool Ok; public string Dest; public List<(string src, bool rename)> Walk; }
        /// <summary>시스템 드라이브에 늘 남겨 둘 공간 (GB, 0 = 안 봄)</summary>
        public static int KeepGB { get => Math.Max(0, (int)Kit.GetNum("keepfree", 2)); set => Kit.Set("keepfree", value == 2 ? null : (object)value); }
        static long ReserveOf(JobSpec s, string dest)
        {
            if (s.KeepFree >= 0) return s.KeepFree; try { string sys = Path.GetPathRoot(Environment.SystemDirectory); return string.Equals(Native.VolumeRoot(dest), sys, StringComparison.OrdinalIgnoreCase) ? (long)KeepGB << 30 : 0; } catch (ArgumentException) { return 0; }
        }
        /// <summary>파일 하나를 쓰기 전에: 다 쓰면 남겨 둘 공간보다 적어질 것이면, 얼마나 필요한지 다 안 뒤에 한 번 묻고 나서 씀 (묻기 전에 디스크를 채우지 않음)</summary>
        static void Gate(Ctx c, FileItem it)
        {
            var r = c.Room; if (r == null || r.Ok) return; while (true)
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
            foreach (var (p, rn) in c.Room.Walk) { if (rn) continue; string t = Path.Combine(c.Room.Dest, Path.GetFileName(p)); if (Native.IsDir(p)) Dir(p, t); else if (Native.Stat(p, out var a)) One(p, t, ((long)a.SizeHigh << 32) | a.SizeLow, a.Written); }
            return n;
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
