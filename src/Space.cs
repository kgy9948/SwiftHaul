// 공간 보기: 드라이브를 무엇이 채우는지 훑어 폴더마다 모으고, 지워도 되는 것 · 옮길 수 있는 것 · 그대로 둘 것을 알려 줌 (읽기만 함)
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using NowKit;

namespace MapNow
{
    public sealed class SpaceDir
    {
        public string Name; public SpaceDir Up; public long Size, Files, Own, OwnFiles, Newest; public List<SpaceDir> Subs; public bool Closed, Cutoff;
        public string Path { get { if (Up == null) return Name; var l = new List<string>(); SpaceDir d = this; for (; d.Up != null; d = d.Up) l.Add(d.Name); l.Reverse(); string r = d.Name; foreach (var n in l) r = System.IO.Path.Combine(r, n); return r; } }
    }
    public sealed class SpaceScan
    {
        public SpaceDir Root; public long Files, Bytes, Denied; public int Dirs; public volatile bool Done; public DateTime Time; public List<(string path, long size, long time)> Big = new List<(string, long, long)>();
        /// <summary>이보다 작은 폴더의 속은 기억하지 않음 (들어가면 그때 다시 봄)</summary>
        const long Small = 20L << 20; const int Top = 300;

        /// <summary>훑음. 연결(정션 · 링크)은 따라가지 않고, 디스크에서 실제로 차지하는 만큼 셈 (온라인에만 있는 파일은 0)</summary>
        public static SpaceScan Run(string root, CancellationToken ct, Action<SpaceScan> tick = null)
        {
            var s = new SpaceScan { Root = new SpaceDir { Name = root }, Time = DateTime.Now }; var all = new List<SpaceDir> { s.Root }; var q = new ConcurrentStack<SpaceDir>(); q.Push(s.Root); int left = 1, n = Fs.ScanThreads(root); var big = new SortedSet<(long size, string path, long time)>(); long floor = 0; var wake = new SemaphoreSlim(0); Exception bad = null;
            void One()
            {
                try
                {
                    while (Volatile.Read(ref left) > 0)
                    {
                        ct.ThrowIfCancellationRequested(); if (!q.TryPop(out var d)) { wake.Wait(20, ct); continue; } List<SpaceDir> subs = null; string dp = d.Path; try
                        {
                            foreach (var e in Fs.Scan(dp))
                            {
                                if (e.Link) continue; if (e.Dir) { (subs ?? (subs = new List<SpaceDir>())).Add(new SpaceDir { Name = e.Name, Up = d }); continue; } d.Own += e.Size; d.OwnFiles++; if (e.Time > d.Newest) d.Newest = e.Time;
                                if (e.Size > Volatile.Read(ref floor) && e.Size >= 1 << 20) lock (big) { big.Add((e.Size, Path.Combine(dp, e.Name), e.Time)); if (big.Count > Top) { big.Remove(big.Min); Volatile.Write(ref floor, big.Min.size); } }
                            }
                        }
                        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { d.Closed = true; Interlocked.Increment(ref s.Denied); }
                        Interlocked.Add(ref s.Files, d.OwnFiles); Interlocked.Add(ref s.Bytes, d.Own); if (subs != null) { d.Subs = subs; lock (all) all.AddRange(subs); Interlocked.Add(ref s.Dirs, subs.Count); Interlocked.Add(ref left, subs.Count); q.PushRange(subs.ToArray()); wake.Release(Math.Min(n, subs.Count)); } Interlocked.Decrement(ref left);
                    }
                }
                catch (OperationCanceledException) { }
                catch (Exception ex) { bad = ex; Interlocked.Exchange(ref left, 0); }
            }
            var ts = Enumerable.Range(0, n).Select(i => { var t = new Thread(One, 1 << 20) { IsBackground = true, Name = "space" + i, Priority = ThreadPriority.BelowNormal }; t.Start(); return t; }).ToList(); foreach (var t in ts) while (!t.Join(250)) tick?.Invoke(s); if (bad != null) throw bad; ct.ThrowIfCancellationRequested();
            // 안쪽부터 모음 (부모는 늘 자식보다 먼저 만들어짐)
            for (int i = all.Count - 1; i >= 0; i--) { var d = all[i]; d.Size += d.Own; d.Files += d.OwnFiles; if (d.Up != null) { d.Up.Size += d.Size; d.Up.Files += d.Files; if (d.Newest > d.Up.Newest) d.Up.Newest = d.Newest; if (d.Closed && d.Size == 0) { } } }
            foreach (var d in all) { if (d.Subs == null) continue; if (d.Up != null && d.Size < Small) { d.Subs = null; d.Cutoff = true; } else { d.Subs.Sort((a, b) => b.Size.CompareTo(a.Size)); d.Subs.TrimExcess(); } } s.Dirs++; s.Big = big.Reverse().Select(x => (x.path, x.size, x.time)).ToList(); s.Done = true; tick?.Invoke(s); return s;
        }
        /// <summary>그 폴더 (기억하지 않은 작은 폴더면 지금 훑어서)</summary>
        public static void Fill(SpaceDir d, CancellationToken ct) { if (!d.Cutoff) return; var s = Run(d.Path, ct); d.Subs = s.Root.Subs; foreach (var x in d.Subs ?? new List<SpaceDir>()) x.Up = d; d.Own = s.Root.Own; d.OwnFiles = s.Root.OwnFiles; d.Cutoff = false; }
        /// <summary>지우거나 옮긴 뒤: 그 폴더를 빼고 위의 합도 고침</summary>
        public static void Drop(SpaceDir d) { if (d.Up == null) return; for (var p = d.Up; p != null; p = p.Up) { p.Size -= d.Size; p.Files -= d.Files; } d.Up.Subs?.Remove(d); }
    }

    public enum Hint { None, Keep, Again, Move, Look }
    /// <summary>그 자리에 있는 것이 무엇이고 어떻게 해도 되는지</summary>
    public static class SpaceHint
    {
        public static (Hint kind, string say) Of(string path, bool dir, long size)
        {
            var (k, s) = Fs.Known(path, dir); if (k != Hint.None) return (k, I18n.T(s)); string n = Path.GetFileName(path); if (dir)
            {
                if (n == "node_modules") return (Hint.Again, I18n.T("npm 이 받은 것. 지워도 npm install 로 다시 생깁니다")); if (n == "__pycache__" || n == ".pytest_cache") return (Hint.Again, I18n.T("파이썬이 만든 임시 파일. 지워도 다시 생깁니다"));
                if (size >= 200L << 20 && (DevShot.On ? n[0] >= 0xAC00 : Moves.Why(path, null) == null)) return (Hint.Move, I18n.T("자리를 남기고 다른 드라이브로"));
                return (Hint.None, "");
            }
            string x = n.Contains(".") ? n.Substring(n.LastIndexOf('.') + 1).ToLowerInvariant() : ""; if (x == "iso" || x == "img" || x == "dmg") return (Hint.Look, I18n.T("디스크 이미지. 설치가 끝났으면 필요 없을 수 있습니다")); if (x == "vhdx" || x == "vhd" || x == "vmdk" || x == "vdi" || x == "qcow2") return (Hint.Look, I18n.T("가상 컴퓨터의 디스크. 그 프로그램에서 옮기거나 지우세요")); if (x == "msi" || x == "exe" && size >= 50 << 20 && (path.IndexOf("ownload", StringComparison.OrdinalIgnoreCase) >= 0)) return (Hint.Look, I18n.T("설치 파일. 이미 설치했으면 필요 없을 수 있습니다")); if (x == "dmp" || x == "mdmp") return (Hint.Again, I18n.T("프로그램이 멈췄을 때 남긴 기록. 보낼 일이 없으면 지워도 됩니다")); return (Hint.None, "");
        }
        public static string Word(Hint h) => h == Hint.Keep ? I18n.T("그대로 두세요") : h == Hint.Again ? I18n.T("지워도 됨") : h == Hint.Move ? I18n.T("옮길 수 있음") : h == Hint.Look ? I18n.T("보고 정하세요") : "";
    }
}
