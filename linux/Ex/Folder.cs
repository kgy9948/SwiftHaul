// 폴더 읽기: SwiftCommand 와 SwiftExplorer 가 함께 씀. 대답이 없는 네트워크 자리가 창을 멈추지 않게, 멀리 있는 것은 언제나 따로 만든 스레드에서
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NowKit;

namespace MapNow
{
    public sealed class Entry { public string Name, Path; public St St; public bool Dir, Up; public string From; public DateTime When; }

    public static class Folder
    {
        /// <summary>목록. 못 읽으면 error, 폴더가 아예 없으면 gone. dev = 이 폴더가 있는 디스크</summary>
        public static (List<Entry> list, string error, bool gone, long dev) Read(string loc, bool hidden)
        {
            var l = new List<Entry>(); try
            {
                if (loc == Pane_.Trash) return (Bin.List(Disks.Shown().Where(m => !m.Network).Select(m => m.At)).Select(e => new Entry { Name = Path.GetFileName(e.From ?? e.At), Path = e.At, From = e.From, When = e.When, St = Nix.Stat(e.At) ?? default }).ToList(), null, false, 0);
                if (Nix.Stat(loc, true) is not { IsDir: true } at) return (l, null, true, 0); foreach (var n in Sys.Names(loc)) { if (!hidden && n[0] == '.' || n.EndsWith(Engine.Tail)) continue; string p = Path.Combine(loc, n); if (Nix.Stat(p) is { } s) l.Add(new Entry { Name = n, Path = p, St = s, Dir = s.IsDir || s.IsLink && Nix.Stat(p, true) is { IsDir: true } }); } return (l, null, false, at.Dev);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return (l, I18n.T(Nix.Say(ex)), false, 0); }
        }
        /// <summary>숫자를 숫자로 비교하게 폭을 맞춘 열쇠</summary>
        public static string Nat(string n) => System.Text.RegularExpressions.Regex.Replace(n.ToUpperInvariant(), "[0-9]+", m => m.Value.TrimStart('0').Length.ToString("D3") + m.Value.TrimStart('0'));
        public static List<Entry> Sort(IEnumerable<Entry> l, string by, bool desc, bool trash = false)
        {
            var k = l.Select(e => (e, n: Nat(e.Name), t: trash ? e.When : e.St.Time)).ToList(); int C(string a, string b) => string.CompareOrdinal(a, b); k.Sort((x, y) => { bool a = x.e.Dir || x.e.St.IsDir, b = y.e.Dir || y.e.St.IsDir; if (a != b) return a ? -1 : 1; int r = by switch { "size" => a ? 0 : x.e.St.Size.CompareTo(y.e.St.Size), "date" => x.t.CompareTo(y.t), "type" => C(VItem.ExtOf(x.e.Name), VItem.ExtOf(y.e.Name)), "from" => C(x.e.From ?? "", y.e.From ?? ""), _ => 0 }; if (r == 0) { r = C(x.n, y.n); if (r == 0) r = C(x.e.Name, y.e.Name); if (by != "name") return r; } return desc ? -r : r; }); return k.Select(x => x.e).ToList();
        }

        // ── 멀리 있는 것 ──
        static List<Mount> _m; static long _at; static List<Mount> Mounts { get { long n = Environment.TickCount64; var m = _m; if (m == null || n - _at > 2000) { _m = m = Disks.All(); _at = n; } return m; } }
        /// <summary>이 경로의 자리. 연결 표만 읽고 디스크는 건드리지 않음</summary>
        public static Mount Near(string path) { Mount b = null; foreach (var m in Mounts) if ((path == m.At || m.At == "/" || path.StartsWith(m.At + "/", StringComparison.Ordinal)) && (b == null || m.At.Length >= b.At.Length)) b = m; return b; }
        public static bool Far(string path) => path != null && path != Pane_.Trash && Near(path) is { } m && (m.Network || m.Fs.StartsWith("fuse"));
        /// <summary>멈출 수 있는 일을 저만의 스레드에서 (공용 스레드를 다 잡아먹지 않게)</summary>
        public static Task<X> Behind<X>(Func<X> f) => Task.Factory.StartNew(f, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        static readonly Dictionary<string, Task> _asked = new();
        /// <summary>이 자리가 지금 대답하는지. 같은 자리에 물은 것이 아직 돌아오지 않았으면 또 묻지 않음</summary>
        public static async Task<bool> Alive(string path, int ms = 1500)
        {
            if (!Far(path)) return true; string at = Near(path).At; Task t; lock (_asked) { if (!_asked.TryGetValue(at, out t) || t.IsCompleted) _asked[at] = t = Behind(() => Probe(at)); } return await Task.WhenAny(t, Task.Delay(ms)) == t;
        }
        /// <summary>시험용으로 바꿔 끼울 수 있음</summary>
        public static Func<string, bool> Probe = p => Nix.Stat(p, true) != null;
    }
}
