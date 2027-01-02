// 자리 남기고 옮기기 · 공간 보기 · 이어 하기가 쓰는 리눅스 쪽 일 (../src/Moves.cs · Space.cs · Unfinished.cs 는 Windows 와 같은 파일)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NowKit;

namespace MapNow
{
    public static partial class Safe
    {
        /// <summary>글을 통째로 바꿔 씀: 옆에 다 쓰고 디스크에 적은 뒤에 이름을 바꿈. 중간에 꺼지거나 디스크가 가득 차도 앞의 것이 그대로</summary>
        public static void Write(string file, string text, Encoding enc = null, bool hard = true)
        {
            string dir = Path.GetDirectoryName(file), tmp = file + "." + Guid.NewGuid().ToString("N")[..6] + ".part"; Directory.CreateDirectory(dir); try { using (var f = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { f.Write((enc ?? new UTF8Encoding(false)).GetBytes(text)); f.Flush(hard); } Nix.Rename(tmp, file); tmp = null; } finally { if (tmp != null) try { File.Delete(tmp); } catch (IOException) { } }
        }
    }
    static class Follower { public static int Go(JobSpec s) => Commands.Follow(s, null); }

    static class Fs
    {
        public struct Ent { public string Name; public bool Dir, Link; public long Size, Time; }
        public const long Tick = 2_000_000_000; public const StringComparison Case = StringComparison.Ordinal;
        public static string Trim(string p) => Nix.NoSlash(p); public static bool Exists(string p) => Nix.Stat(p) != null; public static bool IsDir(string p) => Nix.Stat(p, true) is { IsDir: true }; public static bool IsLink(string p) => Nix.Stat(p) is { IsLink: true };
        public static bool SameFolder(string a, string b) => Nix.Stat(a, true) is { } x && Nix.Stat(b, true) is { } y && x.Ino == y.Ino && x.Dev == y.Dev;
        /// <summary>끼우는 디스크의 자리 (/media/…): 연결되어 있는지. 그 밖은 늘 있음</summary>
        public static bool DriveThere(string p) => Sys.Exists(Sys.MountOf(p));
        public static List<Ent> List(string d) => Sys.Names(d).Select(n => (n, s: Nix.Stat(d == "/" ? "/" + n : d + "/" + n))).Where(x => x.s != null).Select(x => new Ent { Name = x.n, Dir = x.s.Value.IsDir, Link = x.s.Value.IsLink, Size = x.s.Value.IsReg ? x.s.Value.Size : 0, Time = x.s.Value.Mns }).ToList();
        public static void Rename(string a, string b) { if (!Nix.RenameNew(a, b)) throw new IOException(I18n.F("이미 있음: {0}", b)); } public static void Link(string at, string to) => Sys.Symlink(at, to);
        public static void Unlink(string p) { if (!IsLink(p)) throw new IOException(p); Sys.Unlink(p); } public static void Rmdir(string p) => Sys.TryRmdir(p); public static void DeleteTree(string p) => Engine.DeleteTree(p); public static void Flush(string p) => Sys.SyncDisk(p);
        static string Uuid(string p) { try { string src = Disks.Of(p).Source; if (Directory.Exists("/dev/disk/by-uuid")) foreach (var l in new DirectoryInfo("/dev/disk/by-uuid").EnumerateFiles()) if (l.ResolveLinkTarget(true)?.FullName == src) return l.Name; } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } return ""; }
        public static string VolId(string p) => Uuid(p) is { Length: > 0 } u ? u + "|" + Disks.Of(p).At : "";
        public static string FindAgain(string vol, string path) { int i = vol.IndexOf('|'); if (i < 0) return null; string at = vol.Substring(i + 1), id = vol.Substring(0, i); if (!path.StartsWith(at)) return null; foreach (var m in Disks.All()) if (m.Source.StartsWith("/dev/") && Uuid(m.At) == id) { string p = Path.Combine(m.At, path.Substring(at.Length).TrimStart('/')); if (IsDir(p)) return p; } return null; }
        public static bool CanWriteBeside(string p) { string t = Path.GetDirectoryName(p) + "/.swifthaul-" + Guid.NewGuid().ToString("N")[..8]; try { if (!Sys.Mkdir(t, 0x1C0)) return false; Sys.Rmdir(t); return Nix.Stat(p) is { } s && (s.Uid == Sys.Uid || Sys.Root); } catch (IOException) { return false; } }

        static bool In(string p, string top) => top.Length > 1 && (p == top || p.StartsWith(top + "/", StringComparison.Ordinal));
        static readonly string[] Sys_ = { "/bin", "/boot", "/dev", "/etc", "/lib", "/lib32", "/lib64", "/proc", "/root", "/run", "/sbin", "/sys", "/usr", "/var", "/nix", "/efi" };
        public static string Keep(string p)
        {
            if (p == "/" || Nix.Stat(p) is { } a && Nix.Stat(Path.GetDirectoryName(p), true) is { } up && a.Dev != up.Dev) return I18n.T("디스크가 연결된 자리 자체는 옮길 수 없습니다."); string home = Kit.Home; if (Sys_.Any(s => In(p, s)) || p == "/home" || p == "/media" || p == "/mnt" || p == "/opt") return I18n.T("시스템이 쓰는 폴더라 옮기면 안 됩니다."); if (In(home, p)) return I18n.T("여러 프로그램이 함께 쓰는 폴더라 통째로는 옮기지 않습니다. 안에 있는 폴더를 하나씩 옮기세요.");
            foreach (var n in new[] { ".config", ".local", ".local/share", ".local/state", ".cache", ".ssh", ".gnupg", ".local/share/keyrings", ".local/share/Trash", ".var" }) if (p == home + "/" + n) return I18n.T("여러 프로그램이 함께 쓰는 폴더라 통째로는 옮기지 않습니다. 안에 있는 폴더를 하나씩 옮기세요."); return In(Kit.DataDir, p) || In(AppContext.BaseDirectory.TrimEnd('/'), p) ? I18n.T("SwiftHaul 이 쓰는 폴더가 들어 있어 옮길 수 없습니다.") : null;
        }
        public static string BadTarget(string from, string to)
        {
            if (!DriveThere(to)) return I18n.F("{0} 드라이브가 연결되어 있지 않습니다", Sys.MountOf(to)); string t = to; while (Nix.Stat(t, true) == null) t = Path.GetDirectoryName(t); var m = Disks.Of(t); if (Nix.Stat(from) is { } a && Nix.Stat(t, true) is { } b && a.Dev == b.Dev) return I18n.T("같은 드라이브입니다. 다른 드라이브의 폴더를 고르세요."); if (m.Network || m.Pseudo) return I18n.T("네트워크 폴더로는 옮길 수 없습니다. 늘 연결되어 있는 디스크를 고르세요."); return m.NoCase ? I18n.T("대상 디스크의 형식이 권한과 링크를 그대로 담을 수 없습니다 (FAT · exFAT · NTFS).") : m.ReadOnly ? I18n.T("대상 디스크에 쓸 수 없습니다.") : null;
        }
        public static string Warn(string to) { var m = Disks.Of(to); return m.Kind == DiskKind.Removable || m.At.StartsWith("/media/") || m.At.StartsWith("/run/media/") ? I18n.T("켤 때마다 저절로 연결되는 디스크가 아니면, 연결하기 전에는 이 폴더를 쓰는 프로그램이 파일을 찾지 못합니다.") : null; }

        // ── 공간 보기 ──
        public static int ScanThreads(string root) => Disks.Of(root).Kind == DiskKind.Ssd ? Math.Clamp(Environment.ProcessorCount / 2, 2, 6) : 2;
        /// <summary>크기 = 디스크에서 차지하는 만큼 (블록). 이름이 여럿인 파일은 나눠 셈. 다른 디스크가 연결된 자리로는 들어가지 않음</summary>
        public static IEnumerable<Ent> Scan(string d)
        {
            long dev = Nix.Stat(d, true)?.Dev ?? 0; foreach (var n in Sys.Names(d)) { if (Nix.Stat(d == "/" ? "/" + n : d + "/" + n) is not { } s) continue; yield return new Ent { Name = n, Dir = s.IsDir, Link = s.IsLink || s.Dev != dev, Size = s.IsReg ? s.Blocks * 512 / Math.Max(1, s.Links) : 0, Time = s.Mns }; }
        }
        static List<(string path, Hint h, string say)> _hints;
        static List<(string path, Hint h, string say)> Hints()
        {
            if (_hints != null) return _hints; var l = new List<(string, Hint, string)>(); string h = Kit.Home; void A(string p, Hint k, string s) => l.Add((p, k, s)); const string again = "받아 둔 것이라 지워도 필요할 때 다시 받습니다"; foreach (var n in new[] { ".npm", ".cargo/registry", ".gradle/caches", ".m2/repository", ".nuget/packages", ".cache/pip", ".cache/yarn", ".cache/uv" }) A(h + "/" + n, Hint.Again, again);
            A(h + "/.cache", Hint.Again, "프로그램이 만든 임시 파일. 지워도 다시 생깁니다"); A(h + "/.local/share/Trash", Hint.Look, "휴지통. 비우면 그만큼 자리가 생깁니다"); A("/var/cache", Hint.Look, "꾸러미 관리자가 받아 둔 것. 그 명령으로 치우세요 (apt clean · dnf clean all · pacman -Sc)"); A("/var/log", Hint.Look, "시스템 기록. journalctl --vacuum-size 로 줄이세요"); A("/var/lib/docker", Hint.Look, "도커. docker system prune 으로 치우세요"); A("/var/lib/flatpak", Hint.Look, "플랫팩 앱. 안 쓰는 것은 flatpak uninstall --unused 로"); A("/tmp", Hint.Look, "임시 파일. 다시 켜면 대개 비워집니다"); foreach (var s in Sys_) A(s, Hint.Keep, "시스템 파일"); return _hints = l;
        }
        public static (Hint, string) Known(string p, bool dir) { foreach (var (q, h, s) in Hints()) if (p == q || h == MapNow.Hint.Keep && In(p, q)) return (h, s); return (MapNow.Hint.None, ""); }
    }
}
