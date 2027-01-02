// 자리 남기고 옮기기: 폴더를 다른 드라이브로 옮기고 앞의 자리에는 연결(정션 · 리눅스는 링크)을 남김. 프로그램은 앞의 경로 그대로 쓰고, 언제든 도로 가져올 수 있음
//   차례: 복사(다시 읽어 확인) → 디스크까지 적기 → 양쪽 견주기 → 원본의 이름을 잠깐 바꿈 → 다시 견주기 → 연결 만들기 → 원본 지우기
//   어느 때 꺼져도 온전한 것이 하나는 있고, 적어 둔 기록으로 다음에 마무리하거나 되돌림
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NowKit;

namespace MapNow
{
    /// <summary>옮겨 둔 폴더 하나</summary>
    public sealed class AwayDir
    {
        public string Id = Guid.NewGuid().ToString("N").Substring(0, 8), From, To, Vol = "", Step = "copy"; public long Size, Files; public DateTime Time = DateTime.UtcNow;
        /// <summary>원본을 잠깐 두는 이름 · 도로 가져올 때 쓰는 이름 (앞의 자리 바로 옆)</summary>
        internal string Old => From + ".swifthaul-" + Id; internal string Tmp => From + ".swifthaul-" + Id + "b";
        public bool Done => Step == "done";
    }
    public enum AwayState { Ok, NoDrive, NoTarget, NoLink, Other, Busy }

    public static class Moves
    {
        static List<AwayDir> _all; static readonly object _l = new object(); internal static string FileHook; static string F => FileHook ?? Path.Combine(Kit.DataDir, "moved.json"); public static event Action Changed;
        /// <summary>시험용: 이 단계에서 죽은 것처럼</summary>
        internal static Action<string> Step_; static void At(string s) => Step_?.Invoke(s);

        public static List<AwayDir> All { get { lock (_l) { Load(); return _all.ToList(); } } }
#if NOWSHOT
        public static void Demo(AwayDir a) { Save(a, "done"); }
#endif
        internal static void Reset() { lock (_l) _all = null; } static DateTime _at;
        static void Load()
        {
            var at = File.Exists(F) ? File.GetLastWriteTimeUtc(F) : DateTime.MinValue; if (_all != null && at == _at) return; _at = at; _all = new List<AwayDir>(); try   // 명령 줄에서 바꾼 것도 보이게
            {
                if (File.Exists(F)) foreach (var o in MiniJson.Arr(MiniJson.Parse(File.ReadAllText(F))) ?? new List<object>())
                    {
                        string from = MiniJson.Str(o, "from"), to = MiniJson.Str(o, "to"), id = MiniJson.Str(o, "id") ?? ""; if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || id.Length != 8 || !id.All(Uri.IsHexDigit) || !Path.IsPathRooted(from) || !Path.IsPathRooted(to)) continue; long.TryParse(MiniJson.Str(o, "time"), out long t);
                        _all.Add(new AwayDir { Id = id, From = from, To = to, Vol = MiniJson.Str(o, "vol") ?? "", Step = MiniJson.Str(o, "step") ?? "done", Size = Num(o, "size"), Files = Num(o, "files"), Time = new DateTime(Math.Max(0, Math.Min(t, DateTime.MaxValue.Ticks)), DateTimeKind.Utc) });
                    }
            }
            catch (Exception ex) when (ex is IOException || ex is FormatException || ex is UnauthorizedAccessException) { Kit.Log("옮겨 둔 폴더 목록을 읽지 못함: " + ex.Message); }
        }
        static long Num(object o, string k) => MiniJson.Get(o, k) is double d && d >= 0 && d < 1e18 ? (long)d : 0;
        static void Save(AwayDir a, string step) { lock (_l) using (Lock(F + ".lock", 3000)) { Load(); int i = _all.FindIndex(x => x.Id == a.Id); if (step != null) a.Step = step; if (i >= 0) _all.RemoveAt(i); if (step != null) _all.Insert(i < 0 ? _all.Count : i, a); Safe.Write(F, MiniJson.Write(_all.Select(x => (object)MiniJson.O("id", x.Id, "from", x.From, "to", x.To, "vol", x.Vol, "step", x.Step, "size", (double)x.Size, "files", (double)x.Files, "time", x.Time.Ticks.ToString())).ToList())); _at = File.GetLastWriteTimeUtc(F); } Changed?.Invoke(); }
        /// <summary>프로그램 사이의 자물쇠 (창과 명령 줄이 같은 것을 함께 건드리지 않게). 프로그램이 죽으면 저절로 풀림</summary>
        static FileStream Lock(string f, int ms) { Directory.CreateDirectory(Path.GetDirectoryName(f)); for (int t = 0; ; t += 50) try { return new FileStream(f, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose); } catch (Exception ex) when (t < ms && (ex is IOException || ex is UnauthorizedAccessException)) { Thread.Sleep(50); } }
        /// <summary>목록에서만 뺌 (폴더와 연결은 그대로)</summary>
        public static void Forget(AwayDir a) => Save(a, null);
        static readonly HashSet<string> _busy = new HashSet<string>();
        static IDisposable Hold(AwayDir a) { lock (_busy) if (!_busy.Add(a.Id)) throw new IOException(I18n.T("이 폴더는 지금 옮기는 중입니다.")); try { return new Free_ { Id = a.Id, L = Lock(F + "." + a.Id + ".lock", 0) }; } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { lock (_busy) _busy.Remove(a.Id); throw new IOException(I18n.T("이 폴더는 지금 옮기는 중입니다."), ex); } }
        sealed class Free_ : IDisposable { public string Id; public FileStream L; public void Dispose() { L.Dispose(); lock (_busy) _busy.Remove(Id); Changed?.Invoke(); } }
        static bool Busy(AwayDir a) { lock (_busy) return _busy.Contains(a.Id); }

        public static AwayState StateOf(AwayDir a)
        {
            if (Busy(a) || !a.Done) return AwayState.Busy; if (!Fs.DriveThere(a.To)) return AwayState.NoDrive; if (!Fs.IsDir(a.To)) return AwayState.NoTarget; if (!Fs.Exists(a.From)) return AwayState.NoLink; return Fs.IsLink(a.From) && Fs.SameFolder(a.From, a.To) ? AwayState.Ok : AwayState.Other;
        }
        public static string StateText(AwayDir a) { switch (StateOf(a)) { case AwayState.Ok: return I18n.T("잘 이어져 있음"); case AwayState.NoDrive: return I18n.T("드라이브가 연결되어 있지 않음"); case AwayState.NoTarget: return I18n.T("옮긴 폴더를 찾을 수 없음"); case AwayState.NoLink: return I18n.T("앞의 자리에 연결이 없음"); case AwayState.Other: return I18n.T("앞의 자리에 다른 폴더가 있음"); default: return I18n.T(Busy(a) ? "옮기는 중" : "끝내지 못함"); } }

        // ═══════════ 옮겨도 되는지 ═══════════
        static string Full(string p) => Fs.Trim(Path.GetFullPath(p));
        /// <summary>옮길 수 없는 까닭 (null = 됨). 빨리 알 수 있는 것만</summary>
        public static string Why(string from, string toDir)
        {
            from = Full(from); if (!Fs.Exists(from)) return I18n.F("찾을 수 없음: {0}", from); if (Fs.IsLink(from)) return I18n.T("이미 다른 곳을 가리키는 연결입니다."); if (!Fs.IsDir(from)) return I18n.T("폴더만 옮길 수 있습니다."); var k = Fs.Keep(from); if (k != null) return k;
            if (toDir == null) return null; toDir = Full(toDir); var d = Fs.BadTarget(from, toDir); if (d != null) return d; string to = Path.Combine(toDir, Path.GetFileName(from)); if (Fs.Exists(to)) return I18n.F("이미 있음: {0}", to);
            return Fs.CanWriteBeside(from) ? null : I18n.T("이 폴더가 있는 곳을 바꿀 권한이 없습니다 (관리자만 바꿀 수 있는 폴더).");
        }
        /// <summary>폴더 안을 모두 봄: 크기 · 파일 수. 안에 다른 곳을 가리키는 연결이 있으면 오류</summary>
        static (long size, long files) Look(string dir, CancellationToken ct)
        {
            long s = 0, n = 0; var st = new Stack<string>(); st.Push(dir); while (st.Count > 0) { ct.ThrowIfCancellationRequested(); var d = st.Pop(); foreach (var x in Fs.List(d)) { if (x.Link && x.Dir) throw new IOException(I18n.F("안에 다른 곳을 가리키는 연결이 있어 옮기지 않았습니다: {0}", Path.Combine(d, x.Name))); if (x.Dir) st.Push(Path.Combine(d, x.Name)); else { s += x.Size; n++; } } } return (s, n);
        }
        /// <summary>두 폴더가 똑같은지 (이름 · 크기 · 고친 시간). 다르면 첫째로 다른 것, 같으면 null. 내용은 복사할 때 다시 읽어 확인했음</summary>
        internal static string Differ(string a, string b, CancellationToken ct)
        {
            var st = new Stack<string>(); st.Push(""); while (st.Count > 0)
            {
                ct.ThrowIfCancellationRequested(); var r = st.Pop(); string x = r.Length == 0 ? a : Path.Combine(a, r), y = r.Length == 0 ? b : Path.Combine(b, r); var l = Fs.List(x); var m = Fs.List(y).ToDictionary(e => e.Name, StringComparer.Ordinal); if (l.Count != m.Count) return r.Length == 0 ? "." : r;
                foreach (var e in l) { string p = r.Length == 0 ? e.Name : Path.Combine(r, e.Name); if (!m.TryGetValue(e.Name, out var o) || o.Dir != e.Dir || o.Link != e.Link || !e.Dir && !e.Link && (o.Size != e.Size || Math.Abs(o.Time - e.Time) > Fs.Tick)) return p; if (e.Dir && !e.Link) st.Push(p); }
            }
            return null;
        }
        /// <summary>바깥 작업의 진행률로 엔진을 부름</summary>
        static void Copy(Job outer, string src, string dest)
        {
            var j = new Job(new JobSpec { Sources = { src }, Dest = dest, Conflict = Conflict.Skip, Verify = true, Acl = true, KeepFree = outer.Spec.KeepFree }) { Ask = (x, c) => (ConflictChoice.Skip, true), Confirm = outer.Confirm, State = JobState.Running }; using (outer.Cts.Token.Register(j.Cancel))
            {
                var run = Task.Run(() => Engine.Execute(j)); long last = 0; void Show() { outer.TotalBytes = j.TotalBytes; outer.TotalFiles = j.TotalFiles; outer.DoneFiles = j.DoneFiles; outer.DoneBytes = j.DoneBytes; outer.Work = j.Work; Interlocked.Add(ref outer.CopiedBytes, j.CopiedBytes - last); last = j.CopiedBytes; outer.Current = j.Current; outer.ScanDone = j.ScanDone; outer.Plan = j.Plan; }
                try { while (!run.Wait(150)) { Show(); if (outer.Paused) j.Pause(); else if (j.Paused) j.Resume(); } } catch (AggregateException ex) { if (j.Message != null) { outer.Message = j.Message; if (ex.GetBaseException() is OperationCanceledException) throw new IOException(j.Message); } throw ex.GetBaseException(); } Show();
                if (j.Failed.Count > 0) throw new IOException((j.Failed[0].Src ?? "") + " — " + j.Failed[0].Error); if (j.Canceled) throw new OperationCanceledException(); if (j.SkippedFiles > 0) throw new IOException(I18n.T("옮길 수 없는 파일이 섞여 있어 멈췄습니다."));
            }
        }

        // ═══════════ 옮기기 ═══════════
        public static string Title(string from, string toDir) => I18n.T("자리 남기고 옮기기") + " · " + Path.GetFileName(Full(from)) + " → " + toDir;
        /// <summary>작업으로: 대기열에 넣을 설명</summary>
        public static JobSpec Spec(string from, string toDir) { from = Full(from); toDir = Full(toDir); var w = Why(from, toDir); if (w != null) throw new IOException(w); return new JobSpec { Title = Title(from, toDir), Op = OpKind.Copy, Sources = { from }, Dest = toDir, Verify = true, Runner = j => Go(j, from, toDir) }; }
        public static JobSpec BackSpec(AwayDir a) => new JobSpec { Title = I18n.T("도로 가져오기") + " · " + Path.GetFileName(a.From), Op = OpKind.Copy, Sources = { a.To }, Dest = Path.GetDirectoryName(a.From), Verify = true, Runner = j => Return(j, a) };

        internal static AwayDir Go(Job job, string from, string toDir)
        {
            from = Full(from); toDir = Full(toDir); var w = Why(from, toDir); if (w != null) throw new IOException(w); var ct = job.Cts.Token; var a = new AwayDir { From = from, To = Path.Combine(toDir, Path.GetFileName(from)), Vol = Fs.VolId(toDir) }; using (Hold(a))
            {
                job.Current = I18n.T("폴더를 살펴보는 중"); (a.Size, a.Files) = Look(from, ct); long free = Engine.FreeOf(toDir); if (free >= 0 && a.Size > free) throw new IOException(I18n.F("대상 드라이브에 자리가 모자랍니다. 필요한 공간 {0}, 남은 공간 {1}.", Kit.Size(a.Size), Kit.Size(free)));
                Directory.CreateDirectory(toDir); Save(a, "copy"); try
                {
                    Copy(job, from, toDir); At("copied"); job.Current = I18n.T("디스크에 마저 쓰는 중"); Fs.Flush(a.To); job.Current = I18n.T("양쪽을 견주는 중"); var d = Differ(from, a.To, ct); if (d != null) throw new IOException(I18n.F("옮기는 동안 폴더가 바뀌었습니다: {0}\n원본은 그대로입니다. 이 폴더를 쓰는 프로그램을 닫고 다시 해 주세요.", d)); ct.ThrowIfCancellationRequested();
                }
                catch (Exception) { Undo(a); throw; }
                // 여기서부터는 빨리 끝남: 멈추지 않음
                try { Swap(a); } catch (Exception) { if (Fs.IsDir(a.From) && !Fs.IsLink(a.From)) Undo(a); throw; }
                At("linked"); Clean(a, job); job.DoneFiles = job.TotalFiles; OpLogAdd(a); return a;
            }
        }
        static void Swap(AwayDir a)
        {
            Save(a, "swap"); At("swap"); try { Fs.Rename(a.From, a.Old); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { throw new IOException(I18n.F("이 폴더의 파일을 쓰고 있는 프로그램이 있어 옮기지 않았습니다. 원본은 그대로입니다. ({0})", ex.Message), ex); } At("renamed"); try
            {
                var d = Differ(a.Old, a.To, default(CancellationToken)); if (d != null) throw new IOException(I18n.F("옮기는 동안 폴더가 바뀌었습니다: {0}\n원본은 그대로입니다. 이 폴더를 쓰는 프로그램을 닫고 다시 해 주세요.", d)); Fs.Link(a.From, a.To); if (!Fs.IsLink(a.From) || !Fs.SameFolder(a.From, a.To)) throw new IOException(I18n.T("연결을 만들지 못했습니다. 원본은 그대로입니다."));
            }
            catch (Exception) { Restore(a); throw; }
            Save(a, "clean");
        }
        /// <summary>이름을 바꿔 둔 원본을 제자리로</summary>
        static void Restore(AwayDir a) { if (!Fs.IsDir(a.Old)) return; if (Fs.IsLink(a.From)) Fs.Unlink(a.From); if (!Fs.Exists(a.From)) Fs.Rename(a.Old, a.From); }
        /// <summary>복사만 해 둔 것을 치움: 원본이 제자리에 진짜 폴더로 있을 때만</summary>
        static void Undo(AwayDir a) { if (!Fs.IsDir(a.From) || Fs.IsLink(a.From)) return; try { if (Fs.DriveThere(a.To) && Fs.IsDir(a.To) && !Fs.IsLink(a.To)) { if (Ours(a.From, a.To)) Fs.DeleteTree(a.To); else Kit.Log("다른 파일이 섞여 있어 그대로 둠: " + a.To); } } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Kit.Log("쓰다 만 복사본을 치우지 못함: " + a.To + " — " + ex.Message); return; } if (Fs.DriveThere(a.To)) Save(a, null); }
        /// <summary>우리가 쓰다 만 복사본인지: 원본에 없는 것이 하나도 없고, 원본과 다른 파일은 마지막에 쓰던 몇 개뿐 (그 사이 사람이 넣은 것을 지우지 않게)</summary>
        static bool Ours(string from, string to)
        {
            int odd = 0; var st = new Stack<string>(); st.Push(""); while (st.Count > 0) { var r = st.Pop(); string x = r.Length == 0 ? from : Path.Combine(from, r), y = r.Length == 0 ? to : Path.Combine(to, r); var m = Fs.List(x).ToDictionary(e => e.Name, StringComparer.Ordinal); foreach (var e in Fs.List(y)) { if (!e.Dir && e.Name.EndsWith(".mapnow~", StringComparison.Ordinal)) continue; if (!m.TryGetValue(e.Name, out var o) || o.Dir != e.Dir || o.Link != e.Link) return false; if (e.Dir) { if (!e.Link) st.Push(Path.Combine(r, e.Name)); } else if (!e.Link && (e.Size != o.Size || Math.Abs(e.Time - o.Time) > Fs.Tick) && ++odd > 40) return false; } } return true;
        }
        /// <summary>연결이 된 뒤: 이름을 바꿔 둔 원본을 지움. 다 못 지우면 다음에 다시</summary>
        static void Clean(AwayDir a, Job job)
        {
            if (!Fs.IsLink(a.From) || !Fs.SameFolder(a.From, a.To)) return; if (job != null) job.Current = I18n.T("앞의 자리를 비우는 중"); try { if (Fs.IsDir(a.Old)) Fs.DeleteTree(a.Old); Save(a, "done"); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Kit.Log("앞의 자리를 다 비우지 못함: " + ex.Message); if (job != null) lock (job.Notes) job.Notes.Add(I18n.F("옮기기는 끝났지만 앞의 자리에 지우지 못한 것이 있습니다. 다음에 켤 때 다시 지웁니다: {0}", a.Old)); }
        }

        // ═══════════ 도로 가져오기 ═══════════
        internal static void Return(Job job, AwayDir a)
        {
            var ct = job.Cts.Token; using (Hold(a))
            {
                if (!Fs.DriveThere(a.To)) throw new IOException(I18n.T("옮긴 폴더가 있는 드라이브가 연결되어 있지 않습니다.")); if (!Fs.IsDir(a.To)) throw new IOException(I18n.F("찾을 수 없음: {0}", a.To)); if (Fs.Exists(a.From) && !(Fs.IsLink(a.From) && Fs.SameFolder(a.From, a.To))) throw new IOException(I18n.F("앞의 자리에 다른 것이 있어 가져오지 않았습니다: {0}", a.From));
                job.Current = I18n.T("폴더를 살펴보는 중"); var (size, files) = Look(a.To, ct); string up = Path.GetDirectoryName(a.From); Directory.CreateDirectory(up); long free = Engine.FreeOf(up); if (free >= 0 && size > free) throw new IOException(I18n.F("대상 드라이브에 자리가 모자랍니다. 필요한 공간 {0}, 남은 공간 {1}.", Kit.Size(size), Kit.Size(free)));
                Save(a, "back"); string got = Path.Combine(a.Tmp, Path.GetFileName(a.To)); try { if (Fs.Exists(a.Tmp)) Fs.DeleteTree(a.Tmp); Directory.CreateDirectory(a.Tmp); Copy(job, a.To, a.Tmp); At("copied"); Fs.Flush(got); var d = Differ(a.To, got, ct); if (d != null) throw new IOException(I18n.F("옮기는 동안 폴더가 바뀌었습니다: {0}\n옮긴 폴더는 그대로입니다. 이 폴더를 쓰는 프로그램을 닫고 다시 해 주세요.", d)); ct.ThrowIfCancellationRequested(); }
                catch (Exception) { try { if (Fs.IsDir(a.Tmp)) Fs.DeleteTree(a.Tmp); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Kit.Log(ex.Message); } Save(a, "done"); throw; }
                Home(a, job);
            }
        }
        /// <summary>다 가져온 것을 제자리에: 연결을 떼고 이름을 바꾼 뒤, 옮겨 두었던 것을 지움</summary>
        static void Home(AwayDir a, Job job)
        {
            string got = Path.Combine(a.Tmp, Path.GetFileName(a.To)); if (Fs.IsLink(a.From)) Fs.Unlink(a.From); At("unlinked"); try { Fs.Rename(got, a.From); } catch (Exception) { Fs.Link(a.From, a.To); throw; } Fs.Rmdir(a.Tmp); Save(a, "gone"); At("home"); if (job != null) job.Current = I18n.T("옮겨 두었던 자리를 비우는 중"); Gone(a);
        }
        static void Gone(AwayDir a) { if (!Fs.IsDir(a.From) || Fs.IsLink(a.From)) return; if (Fs.IsDir(a.To)) Fs.DeleteTree(a.To); Save(a, null); }

        // ═══════════ 중단된 것 마무리 ═══════════
        /// <summary>앞에서 끝내지 못한 것을 마무리하거나 되돌림 (켤 때, 뒤에서). 한 일을 글로</summary>
        public static List<string> Recover()
        {
            var say = new List<string>(); foreach (var a in All.Where(x => !x.Done && !Busy(x))) try
                {
                    using (Hold(a)) switch (a.Step)
                        {
                            case "copy": if (!Fs.DriveThere(a.To)) break; Undo(a); say.Add(I18n.F("옮기다 만 복사본을 치웠습니다. 원본은 그대로입니다: {0}", a.From)); break;
                            case "swap":
                                if (Fs.IsLink(a.From) && Fs.DriveThere(a.To) && Fs.SameFolder(a.From, a.To) && Fs.IsDir(a.Old) && Differ(a.Old, a.To, default(CancellationToken)) == null) { Save(a, "clean"); Clean(a, null); say.Add(I18n.F("옮기던 일을 마무리했습니다: {0}", a.From)); }
                                else { Restore(a); if (Fs.IsDir(a.From) && !Fs.IsLink(a.From)) { Undo(a); say.Add(I18n.F("옮기다 만 폴더를 제자리로 되돌렸습니다: {0}", a.From)); } } break;
                            case "clean": Clean(a, null); break;
                            case "back":
                            {
                                string got = Path.Combine(a.Tmp, Path.GetFileName(a.To)); bool real = Fs.IsDir(a.From) && !Fs.IsLink(a.From); if (real && !Fs.Exists(got)) { if (Fs.IsDir(a.Tmp)) Fs.Rmdir(a.Tmp); Save(a, "gone"); goto case "gone"; }   // 이름까지 바꾼 뒤
                                if (real || !Fs.DriveThere(a.To)) break; if (!Fs.Exists(a.From) && Fs.IsDir(got) && Fs.IsDir(a.To) && Differ(a.To, got, default(CancellationToken)) == null) { Home(a, null); say.Add(I18n.F("가져오던 일을 마무리했습니다: {0}", a.From)); break; }   // 연결은 떼었고 다 가져왔음
                                if (!Fs.IsDir(a.To)) break; if (Fs.IsDir(a.Tmp)) Fs.DeleteTree(a.Tmp); if (!Fs.Exists(a.From)) Fs.Link(a.From, a.To); Save(a, "done"); break;   // 가져오다 말았음: 연결은 그대로
                            }
                            case "gone": if (!Fs.DriveThere(a.To)) break; if (Fs.IsDir(a.To) && Differ(a.From, a.To, default(CancellationToken)) != null) { Save(a, null); say.Add(I18n.F("가져온 뒤 옮겨 두었던 폴더가 남아 있습니다. 확인한 뒤 지워 주세요: {0}", a.To)); } else Gone(a); break;
                            default: Save(a, "done"); break;
                        }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Kit.Log("옮기던 폴더 마무리 실패: " + a.From + " — " + ex.Message); }
            return say;
        }
        /// <summary>연결 다시 만들기: 앞의 자리가 비었거나 끊어진 연결일 때. 드라이브 글자가 바뀌었으면 같은 드라이브를 찾음</summary>
        public static void Mend(AwayDir a)
        {
            using (Hold(a)) { if (!Fs.IsDir(a.To)) { string n = Fs.FindAgain(a.Vol, a.To); if (n == null) throw new IOException(I18n.F("찾을 수 없음: {0}", a.To)); a.To = n; } if (Fs.IsLink(a.From)) Fs.Unlink(a.From); if (Fs.Exists(a.From)) throw new IOException(I18n.F("앞의 자리에 다른 것이 있어 연결하지 않았습니다: {0}", a.From)); Directory.CreateDirectory(Path.GetDirectoryName(a.From)); Fs.Link(a.From, a.To); a.Vol = Fs.VolId(a.To); Save(a, "done"); }
        }
        static void OpLogAdd(AwayDir a) { Kit.Log("자리 남기고 옮김 · " + Kit.Size(a.Size)); }
    }
}
