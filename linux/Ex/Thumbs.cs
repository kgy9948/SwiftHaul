// 작은 그림: 다른 파일 관리자들이 만들어 둔 것(~/.cache/thumbnails, freedesktop 규격)을 먼저 쓰고, 없으면 그림 파일만 직접 줄여 기억 (디스크에는 쓰지 않음)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using NowKit;

namespace MapNow
{
    static class Thumbs
    {
        static readonly Dictionary<string, (long t, int px, Bitmap b)> _got = new(); static readonly LinkedList<string> _order = new(); static readonly List<(string p, long t, long size, int px, Action done)> _todo = new(); static int _run; static readonly HashSet<string> Pic = new() { "png", "jpg", "jpeg", "gif", "webp", "bmp" };
        static readonly HashSet<string> Any = new() { "png", "jpg", "jpeg", "gif", "webp", "bmp", "svg", "tif", "tiff", "avif", "heic", "jxl", "pdf", "mp4", "mkv", "webm", "mov", "avi", "m4v", "ttf", "otf", "epub" };
        /// <summary>있으면 바로, 없으면 null 을 주고 뒤에서 만들어 done 으로 알림. 멀리 있는 것은 만들지 않음</summary>
        public static Bitmap Get(Entry e, int px, bool far, Action done)
        {
            if (e.Dir || !e.St.IsReg || e.St.Size == 0 || !Any.Contains(VItem.ExtOf(e.Name))) return null; long t = e.St.Time.Ticks; lock (_got) { if (_got.TryGetValue(e.Path, out var g) && g.t == t && g.px >= px) return g.b; if (far) return null; if (_todo.Any(x => x.p == e.Path)) return g.b; _todo.Add((e.Path, t, e.St.Size, px, done)); if (_todo.Count > 400) _todo.RemoveAt(0); if (_run < 2) { _run++; new Thread(Loop) { IsBackground = true, Name = "thumb", Priority = ThreadPriority.BelowNormal }.Start(); } return g.b; }
        }
        static void Loop()
        {
            while (true)
            {
                (string p, long t, long size, int px, Action done) x; lock (_got) { if (_todo.Count == 0) { _run--; return; } x = _todo[^1]; _todo.RemoveAt(_todo.Count - 1); }
                Bitmap b = null; try { b = Shared(x.p, x.t, x.px) ?? (Pic.Contains(VItem.ExtOf(x.p)) && x.size < 60 << 20 ? Make(x.p, x.px) : null); } catch (Exception ex) { Kit.Log("작은 그림: " + Path.GetFileName(x.p) + ": " + ex.Message); }
                lock (_got) { _got[x.p] = (x.t, x.px, b); _order.Remove(x.p); _order.AddLast(x.p); while (_order.Count > 600) { _got.Remove(_order.First.Value); _order.RemoveFirst(); } } if (b != null) Dispatcher.UIThread.Post(x.done, DispatcherPriority.Background);
            }
        }
        static Bitmap Make(string p, int px)
        {
            var z = Props.Size(p); if (z is { } s && (long)s.w * s.h > 120_000_000) return null; using var f = File.OpenRead(p); return z is { } k && k.h > k.w ? Bitmap.DecodeToHeight(f, Math.Min(px, Math.Max(1, k.h))) : Bitmap.DecodeToWidth(f, Math.Min(px, Math.Max(1, z?.w ?? px)));
        }
        static string Uri_(string p) { var b = new StringBuilder("file://"); foreach (byte c in Encoding.UTF8.GetBytes(p)) if (c < 128 && (char.IsLetterOrDigit((char)c) || "/-_.~!$&'()*+,;=:@".IndexOf((char)c) >= 0)) b.Append((char)c); else b.Append('%').Append(c.ToString("X2")); return b.ToString(); }
        /// <summary>규격의 자리와 이름 (주소의 MD5). 안에 적힌 고친 때(Thumb::MTime)가 파일과 다르면 쓰지 않음</summary>
        static Bitmap Shared(string p, long ticks, int px)
        {
            string n = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(Uri_(p)))).ToLowerInvariant() + ".png", d = Path.Combine(Kit.CacheHome, "thumbnails"); foreach (var s in px <= 128 ? new[] { "large", "normal", "x-large" } : new[] { "large", "x-large", "xx-large" })
            {
                string f = Path.Combine(d, s, n); if (!File.Exists(f)) continue; var b = File.ReadAllBytes(f); if (MTime(b) is not { } m || m != new DateTimeOffset(new DateTime(ticks, DateTimeKind.Local)).ToUnixTimeSeconds()) continue; using var ms = new MemoryStream(b); return new Bitmap(ms);
            } return null;
        }
        static long? MTime(byte[] b) { for (int i = 8; i + 12 <= b.Length;) { int len = b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3]; if (len < 0 || i + 12 + len > b.Length) return null; string k = Encoding.ASCII.GetString(b, i + 4, 4); if (k == "tEXt") { string t = Encoding.Latin1.GetString(b, i + 8, len); if (t.StartsWith("Thumb::MTime\0") && double.TryParse(t.Substring(13), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)) return (long)v; } if (k == "IDAT") return null; i += 12 + len; } return null; }
    }
}
