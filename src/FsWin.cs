// 자리 남기고 옮기기가 쓰는 Windows 쪽 일
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NowKit;

namespace MapNow
{
    static class Follower { public static int Go(JobSpec s) => Program.Follow(s, null); }

    static class Fs
    {
        public struct Ent { public string Name; public bool Dir, Link; public long Size, Time; }
        public const long Tick = 20_000_000;   // 2초 (시간 단위가 거친 디스크)
        public const StringComparison Case = StringComparison.OrdinalIgnoreCase;
        public static string Trim(string p) => p.Length > 3 ? p.TrimEnd('\\') : p;
        public static bool Exists(string p) => Native.Exists(p); public static bool IsDir(string p) => Native.IsDir(p); public static bool IsLink(string p) => Native.IsLink(p);
        public static bool SameFolder(string a, string b) => Native.SameId(a, b); public static bool DriveThere(string p) => Native.Exists(Path.GetPathRoot(p));
        public static List<Ent> List(string d) => Native.List(d).Select(x => new Ent { Name = x.Name, Dir = (x.Attr & Native.A_DIR) != 0, Link = Native.IsLink(x), Size = ((long)x.SizeHigh << 32) | x.SizeLow, Time = x.Written }).ToList();
        public static void Rename(string a, string b) { if (!Native.MoveFileExW(Native.L(a), Native.L(b), 0)) throw Native.Err(null, a); }
        public static void Link(string at, string to) { var e = Links.Junction(at, to); if (e != null) throw new IOException(e + " (" + at + ")"); }
        /// <summary>연결만 뗌 (연결이 아니면 하지 않음)</summary>
        public static void Unlink(string p) { if (!Native.IsLink(p)) throw new IOException(p); if (!Native.RemoveDirectoryW(Native.L(p))) throw Native.Err(null, p); }
        public static void Rmdir(string p) => Native.RemoveDirectoryW(Native.L(p));
        public static void DeleteTree(string p) => Engine.DeleteTree(p); public static void Flush(string p) => Safe.FlushTree(p); public static string VolId(string p) => Native.Volume(p)?.Id ?? "";
        public static string FindAgain(string vol, string path) { if (string.IsNullOrEmpty(vol)) return null; foreach (var d in DriveInfo.GetDrives()) try { if (d.IsReady && VolId(d.Name) == vol) { string p = d.Name + path.Substring(Path.GetPathRoot(path).Length); if (IsDir(p)) return p; } } catch (IOException) { } return null; }
        public static bool CanWriteBeside(string p) { string t = Path.GetDirectoryName(p) + "\\.swifthaul-" + Guid.NewGuid().ToString("N").Substring(0, 8); if (!Native.CreateDirectoryW(Native.L(t), IntPtr.Zero)) return false; Native.RemoveDirectoryW(Native.L(t)); uint a = Native.GetFileAttributesW(Native.L(p)); using (var h = Native.CreateFileW(Native.L(p), Native.DELETE, 7, IntPtr.Zero, Native.OPEN_EXISTING, Native.FLAG_BACKUP | Native.FLAG_OPEN_REPARSE, IntPtr.Zero)) return !h.IsInvalid; }

        // ── 공간 보기 ──
        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)] static extern uint GetCompressedFileSizeW(string p, out uint hi);
        public static int ScanThreads(string root) { var k = Native.Volume(root)?.Kind; return k == Native.Kind.Ssd ? Math.Max(2, Math.Min(6, Environment.ProcessorCount / 2)) : 2; }
        /// <summary>크기 = 디스크에서 실제로 차지하는 만큼 (압축 · 빈자리 파일은 물어보고, 온라인에만 있는 것은 0)</summary>
        public static IEnumerable<Ent> Scan(string d)
        {
            foreach (var x in Native.List(d))
            {
                bool dir = (x.Attr & Native.A_DIR) != 0; long n = ((long)x.SizeHigh << 32) | x.SizeLow; if (!dir) { if (Cloud.Online(x.Attr)) n = 0; else if ((x.Attr & (Native.A_COMPRESSED | Native.A_SPARSE)) != 0) { uint lo = GetCompressedFileSizeW(Native.L(Path.Combine(d, x.Name)), out uint hi); if (lo != 0xFFFFFFFF || System.Runtime.InteropServices.Marshal.GetLastWin32Error() == 0) n = ((long)hi << 32) | lo; } else if (n > 700) n = (n + 4095) & ~4095L; }
                yield return new Ent { Name = x.Name, Dir = dir, Link = Native.IsLink(x), Size = n, Time = x.Written };
            }
        }
        static List<(string path, Hint h, string say)> _hints;
        static List<(string path, Hint h, string say)> Hints()
        {
            if (_hints != null) return _hints; var l = new List<(string, Hint, string)>(); string win = Sf(Environment.SpecialFolder.Windows), sys = Path.GetPathRoot(win), home = Sf(Environment.SpecialFolder.UserProfile), local = Sf(Environment.SpecialFolder.LocalApplicationData), all = Sf(Environment.SpecialFolder.CommonApplicationData);
            void A(string p, Hint h, string s) { if (!string.IsNullOrEmpty(p)) l.Add((p.TrimEnd('\\'), h, s)); }
            A(win + @"\WinSxS", Hint.Keep, "Windows 의 부품. 여기서 지우면 Windows 가 망가집니다 (같은 파일을 두 번 세어 커 보임)"); A(win + @"\Installer", Hint.Keep, "프로그램을 고치거나 지울 때 쓰는 파일. 지우면 업데이트와 제거가 안 됩니다"); A(win + @"\Temp", Hint.Look, "Windows 의 임시 파일. Windows 설정 › 시스템 › 저장소에서 지우세요"); A(win + @"\SoftwareDistribution", Hint.Look, "Windows 업데이트가 받은 것. Windows 설정 › 시스템 › 저장소에서 지우세요"); A(win, Hint.Keep, "Windows");
            A(sys + "Windows.old", Hint.Look, "앞 버전의 Windows. 되돌릴 일이 없으면 Windows 설정 › 시스템 › 저장소에서 지우세요"); A(sys + "hiberfil.sys", Hint.Keep, "최대 절전 모드와 빠른 시작이 쓰는 파일"); A(sys + "pagefile.sys", Hint.Keep, "메모리가 모자랄 때 쓰는 파일"); A(sys + "swapfile.sys", Hint.Keep, "메모리가 모자랄 때 쓰는 파일");
            foreach (var d in DriveInfo.GetDrives()) { A(d.Name + "$Recycle.Bin", Hint.Look, "휴지통. 비우면 그만큼 자리가 생깁니다"); A(d.Name + "System Volume Information", Hint.Keep, "복원 지점과 색인. Windows 가 관리합니다"); A(d.Name + "Recovery", Hint.Keep, "Windows 복구에 쓰는 파일"); A(d.Name + @"Program Files\WindowsApps", Hint.Keep, "스토어 앱. Windows 설정 › 앱에서 옮기거나 지우세요"); }
            foreach (var n in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }) A(Sf(n), Hint.Look, "설치한 프로그램. 안 쓰는 것은 Windows 설정 › 앱에서 제거하세요"); A(all + @"\Microsoft", Hint.Keep, "Windows 와 보안 프로그램의 자료"); A(all + @"\Package Cache", Hint.Keep, "프로그램을 고치거나 지울 때 쓰는 파일. 지우면 업데이트와 제거가 안 됩니다");
            A(Path.GetTempPath(), Hint.Again, "프로그램이 쓰고 남긴 임시 파일. 쓰는 중인 것은 지워지지 않습니다"); const string again = "받아 둔 것이라 지워도 필요할 때 다시 받습니다";
            foreach (var p in new[] { home + @"\.nuget\packages", home + @"\.gradle\caches", home + @"\.cargo\registry", home + @"\.m2\repository", home + @"\.cache", local + @"\npm-cache", local + @"\pip\Cache", local + @"\Yarn\Cache", local + @"\pnpm\store", local + @"\uv\cache", local + @"\NuGet" }) A(p, Hint.Again, again);
            foreach (var p in new[] { local + @"\D3DSCache", local + @"\NVIDIA\DXCache", local + @"\NVIDIA\GLCache", local + @"\AMD\DxCache" }) A(p, Hint.Again, "게임 화면을 빨리 그리려고 만든 것. 지우면 처음 한 번 조금 느립니다"); A(local + @"\CrashDumps", Hint.Again, "프로그램이 멈췄을 때 남긴 기록. 보낼 일이 없으면 지워도 됩니다"); A(local + @"\Packages", Hint.Keep, "스토어 앱의 자료. 앱마다 그 앱에서 지우세요");
            A(home + @"\Downloads", Hint.Look, "받은 파일. 필요 없는 것을 골라 지우거나 옮기세요"); return _hints = l;
        }
        /// <summary>정해진 자리면 무엇인지</summary>
        public static (Hint, string) Known(string p, bool dir) { foreach (var (q, h, s) in Hints()) if (string.Equals(p, q, StringComparison.OrdinalIgnoreCase) || h == Hint.Keep && In(p, q)) return (h, s); return (Hint.None, ""); }

        static string Sf(Environment.SpecialFolder f) { try { return Environment.GetFolderPath(f); } catch (ArgumentException) { return ""; } }
        static bool In(string p, string top) => top.Length > 2 && (p + "\\").StartsWith(top.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
        /// <summary>그대로 두어야 하는 폴더면 까닭</summary>
        public static string Keep(string p)
        {
            if (p.Length <= 3 || p.StartsWith(@"\\")) return I18n.T("드라이브 자체나 네트워크 폴더는 옮길 수 없습니다."); string win = Sf(Environment.SpecialFolder.Windows), home = Sf(Environment.SpecialFolder.UserProfile), root = Path.GetPathRoot(p), fs = Native.Volume(p)?.FS ?? ""; if (fs != "NTFS" && fs != "ReFS") return I18n.T("이 드라이브의 형식(FAT · exFAT)에는 연결을 만들 수 없습니다.");
            string sys = I18n.T("Windows 가 쓰는 폴더라 옮기면 안 됩니다."), local = Sf(Environment.SpecialFolder.LocalApplicationData), all = Sf(Environment.SpecialFolder.CommonApplicationData); if (In(p, win) || In(win, p) || In(p, all + @"\Microsoft") || In(p, all + @"\Package Cache") || In(p, local + @"\Microsoft\Windows") || In(p, local + @"\Microsoft\WindowsApps") || In(p, local + @"\Packages") || In(p, Sf(Environment.SpecialFolder.ApplicationData) + @"\Microsoft")) return sys;
            foreach (var n in new[] { "$Recycle.Bin", "System Volume Information", "Recovery", "Boot", "EFI", "$WinREAgent", "Config.Msi", "PerfLogs", @"Program Files\WindowsApps", "Documents and Settings" }) if (In(p, root + n)) return sys;
            foreach (var f in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.CommonProgramFiles, Environment.SpecialFolder.CommonProgramFilesX86, Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.UserProfile }) if (In(Sf(f), p)) return I18n.T("여러 프로그램이 함께 쓰는 폴더라 통째로는 옮기지 않습니다. 안에 있는 폴더를 하나씩 옮기세요.");
            foreach (var f in new[] { Sf(Environment.SpecialFolder.Desktop), Sf(Environment.SpecialFolder.MyDocuments), Sf(Environment.SpecialFolder.MyPictures), Sf(Environment.SpecialFolder.MyMusic), Sf(Environment.SpecialFolder.MyVideos), home + @"\Downloads", home + @"\OneDrive", Sf(Environment.SpecialFolder.StartMenu), Sf(Environment.SpecialFolder.Startup), Sf(Environment.SpecialFolder.SendTo), Sf(Environment.SpecialFolder.Templates), Sf(Environment.SpecialFolder.Favorites), Sf(Environment.SpecialFolder.CommonDesktopDirectory), Sf(Environment.SpecialFolder.CommonDocuments) }) if (f.Length > 0 && In(f, p)) return I18n.T("바탕 화면 · 문서 · 다운로드 같은 폴더 자체는 Windows 의 방법으로 옮기세요: 폴더 오른쪽 클릭 › 속성 › 위치. 안에 있는 폴더는 여기서 옮길 수 있습니다.");
            if (Cloud.In(p)) return I18n.T("OneDrive 가 맞추는 폴더는 옮기지 않습니다. 연결을 따라가지 않아 온라인에서 지워질 수 있습니다."); if (In(Kit.ExeDir, p) || In(Kit.DataDir, p)) return I18n.T("SwiftHaul 이 쓰는 폴더가 들어 있어 옮길 수 없습니다."); return null;
        }
        public static string BadTarget(string from, string to)
        {
            if (to.StartsWith(@"\\")) return I18n.T("네트워크 폴더로는 옮길 수 없습니다. 연결이 이 PC 의 드라이브만 가리킬 수 있습니다."); string root = Path.GetPathRoot(to); if (!Native.Exists(root)) return I18n.F("{0} 드라이브가 연결되어 있지 않습니다", root.TrimEnd('\\')); if (Native.SameVolume(from, to)) return I18n.T("같은 드라이브입니다. 다른 드라이브의 폴더를 고르세요.");
            var v = Native.Volume(to); if (v.Kind == Native.Kind.Network) return I18n.T("네트워크 폴더로는 옮길 수 없습니다. 연결이 이 PC 의 드라이브만 가리킬 수 있습니다."); if (v.FS != "NTFS" && v.FS != "ReFS") return I18n.T("대상 드라이브가 NTFS 가 아니라서 권한과 시간을 그대로 담을 수 없습니다."); return Cloud.In(to) ? I18n.T("OneDrive 안으로는 옮길 수 없습니다.") : null;
        }
        /// <summary>빠질 수 있는 드라이브면 미리 알릴 말</summary>
        public static string Warn(string to) => Native.Volume(to)?.Kind == Native.Kind.Removable ? I18n.T("뺄 수 있는 드라이브입니다. 빼 두면 이 폴더를 쓰는 프로그램이 파일을 찾지 못합니다.") : null;
    }
}
