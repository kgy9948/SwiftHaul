// 잃지 않게: 작은 목록 파일을 통째로 바꿔 쓰기 · 다른 디스크로 옮길 때 복사본이 정말 디스크에 적힌 뒤에만 원본 지우기 · 받은 표시(인터넷) 이어 주기 · 속이는 이름 알아보기
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using NowKit;

namespace MapNow
{
    public static partial class Safe
    {
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool FlushFileBuffers(SafeFileHandle h);
        [StructLayout(LayoutKind.Sequential)] struct IOSB { public IntPtr Status, Info; }
        [DllImport("ntdll.dll")] static extern int NtFlushBuffersFileEx(SafeFileHandle h, uint flags, IntPtr p, uint n, out IOSB io);

        /// <summary>글을 통째로 바꿔 씀: 옆에 다 쓰고 디스크에 적은 뒤에 이름을 바꿈. 중간에 꺼지거나 디스크가 가득 차도 앞의 것이 그대로. hard = false: 자주 쓰는 화면 상태처럼 디스크를 기다리지 않아도 되는 것</summary>
        public static void Write(string file, string text, Encoding enc = null, bool hard = true)
        {
            string dir = Path.GetDirectoryName(file), tmp = file + "." + Guid.NewGuid().ToString("N").Substring(0, 6) + ".part"; Directory.CreateDirectory(dir);
            try
            {
                using (var f = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { var e = enc ?? new UTF8Encoding(false); var b = e.GetPreamble(); f.Write(b, 0, b.Length); b = e.GetBytes(text); f.Write(b, 0, b.Length); f.Flush(hard); }
                if (!Native.MoveFileExW(Native.L(tmp), Native.L(file), Native.MOVEFILE_REPLACE_EXISTING)) throw Native.Err(null, file); tmp = null;
            }
            finally { if (tmp != null) Native.DeleteFileW(Native.L(tmp)); }
        }

        /// <summary>쓸 수 있게 엶 (읽기 전용이면 잠깐 풀고 attr 에 앞의 값). 내용은 건드리지 않음</summary>
        static SafeFileHandle Open(string p, out uint attr)
        {
            attr = 0; for (int i = 0; ; i++)
            {
                var h = Native.CreateFileW(Native.L(p), Native.GENERIC_WRITE, Native.SHARE_READ | Native.SHARE_WRITE | Native.SHARE_DELETE, IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero); if (!h.IsInvalid) return h; int e = Marshal.GetLastWin32Error(); h.Dispose();
                if (i == 0 && e == 5) { uint a = Native.GetFileAttributesW(Native.L(p)); if (a != Native.INVALID_ATTR && (a & Native.A_READONLY) != 0 && Native.SetFileAttributesW(Native.L(p), Native.A_NORMAL)) { attr = a; continue; } }
                throw Native.Err(null, p, e);
            }
        }
        static bool NoFlush(int e) => e == 1 /*INVALID_FUNCTION*/ || e == 50 /*NOT_SUPPORTED*/ || e == 87;
        static void Sync(SafeFileHandle h, string p) { if (FlushFileBuffers(h)) return; int e = Marshal.GetLastWin32Error(); if (!NoFlush(e)) throw Native.Err(I18n.T("디스크에 적히지 않음"), p, e); }
        /// <summary>파일 하나를 디스크까지</summary>
        public static void Flush(string p) { using (var h = Open(p, out uint a)) { try { Sync(h, p); } finally { if (a != 0) Native.SetFileAttributesW(Native.L(p), a); } } }

        /// <summary>여러 파일을 디스크까지. 되지 않은 것만 까닭과 함께 돌려줌.
        /// NTFS · ReFS 는 내용을 모두 밀어낸 뒤 마지막에 한 번만 디스크를 기다림 (파일 표의 기록은 하나로 이어져 있어 함께 적힘). 그 밖(FAT · 네트워크)은 하나씩</summary>
        public static Dictionary<string, Exception> Flush(IList<string> files, bool journal)
        {
            var bad = new Dictionary<string, Exception>(StringComparer.OrdinalIgnoreCase); void Bad(string p, Exception ex) { lock (bad) bad[p] = ex; }
            if (!journal) { foreach (var p in files) try { if (!Native.IsLink(p)) Flush(p); } catch (Exception ex) when (ex is IOException || ex is Win32Exception) { Bad(p, ex); } return bad; }
            for (int k = 0; k < files.Count; k += 512)
            {
                var part = files.Skip(k).Take(512).ToList(); var done = new List<string>(); string last = null;
                System.Threading.Tasks.Parallel.ForEach(part, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 8 }, p =>
                {
                    try { if (Native.IsLink(p)) return; using (var h = Open(p, out uint a)) try { if (NtFlushBuffersFileEx(h, 1 /*내용만*/, IntPtr.Zero, 0, out _) < 0) Sync(h, p); } finally { if (a != 0) Native.SetFileAttributesW(Native.L(p), a); } lock (done) { done.Add(p); last = p; } }
                    catch (Exception ex) when (ex is IOException || ex is Win32Exception) { Bad(p, ex); }
                });
                if (last != null) try { Flush(last); } catch (Exception ex) when (ex is IOException || ex is Win32Exception) { foreach (var p in done) Bad(p, ex); }
            }
            return bad;
        }
        public static bool Journaled(string path) { var f = Native.Volume(path)?.FS ?? ""; return f == "NTFS" || f == "ReFS"; }
        /// <summary>폴더(또는 파일)를 통째로 디스크까지. 못 한 것이 있으면 오류</summary>
        public static void FlushTree(string root)
        {
            var l = new List<string>(); void Walk(string d) { foreach (var x in Native.List(d).ToList()) { string p = d.TrimEnd('\\') + "\\" + x.Name; if ((x.Attr & Native.A_DIR) != 0) { if (!Native.IsLink(x)) Walk(p); } else l.Add(p); } }
            if (Native.IsDir(root)) Walk(root); else l.Add(root); var bad = Flush(l, Journaled(root)); if (bad.Count > 0) throw bad.First().Value;
        }

        // ── 인터넷에서 받은 표시 ──
        /// <summary>압축 파일에 붙은 '인터넷에서 받음' 표시 (없으면 null)</summary>
        public static string Mark(string file)
        {
            try
            {
                using (var h = Native.CreateFileW(Native.L(file) + ":Zone.Identifier", Native.GENERIC_READ, 7, IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero))
                {
                    if (h.IsInvalid) return null; var b = new byte[4096]; int n; using (var f = new FileStream(h, FileAccess.Read, 1)) n = f.Read(b, 0, b.Length); var x = Encoding.ASCII.GetString(b, 0, n); int i = x.IndexOf("ZoneId=", StringComparison.OrdinalIgnoreCase);
                    return i >= 0 && i + 7 < x.Length && (x[i + 7] == '3' || x[i + 7] == '4') ? "[ZoneTransfer]\r\nZoneId=" + x[i + 7] + "\r\n" : null;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) { return null; }
        }
        /// <summary>풀어낸 파일에도 같은 표시 (Windows 가 프로그램 · 문서를 열 때 확인하게). 표시를 담을 수 없는 디스크면 그냥 둠</summary>
        public static void SetMark(string file, string mark) { if (mark == null) return; using (var h = Native.CreateFileW(Native.L(file) + ":Zone.Identifier", Native.GENERIC_WRITE, 7, IntPtr.Zero, Native.CREATE_ALWAYS, 0, IntPtr.Zero)) { if (h.IsInvalid) return; try { using (var f = new FileStream(h, FileAccess.Write, 1)) { var b = Encoding.ASCII.GetBytes(mark); f.Write(b, 0, b.Length); } } catch (IOException) { } } }
    }
}
