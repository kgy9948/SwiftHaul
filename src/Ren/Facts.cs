// 사진 · 영상 · 음악에서 이름에 쓸 것만 읽음 (찍은 때 · 카메라 · 크기 · 길이 · 제목 · 가수 …). 읽기만 하고, 망가진 파일이면 읽은 데까지. 리눅스판과 같은 파일
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace MapNow.Ren
{
    public static class FactReader
    {
        static readonly HashSet<string> Photo = new HashSet<string>("jpg jpeg jpe tif tiff dng nef nrw cr2 arw orf rw2 pef srw png webp heic heif hif avif cr3 gif bmp raf".Split(' ')), Box = new HashSet<string>("mp4 m4v mov qt 3gp 3g2 m4a m4b mp4a heic heif hif avif cr3 insv".Split(' ')), Other = new HashSet<string>("mp3 flac ogg oga opus wav avi mkv webm mka".Split(' '));
        static string Ext(string p) { int i = p.LastIndexOf('.'); return i < 0 ? "" : p.Substring(i + 1).ToLowerInvariant(); }
        public static bool Knows(string path) { var e = Ext(path); return Photo.Contains(e) || Box.Contains(e) || Other.Contains(e); }
        /// <summary>읽은 것 (아무것도 없으면 빈 것). 오류를 내지 않음</summary>
        public static Facts Read(Stream s, string name)
        {
            var f = new Facts(); var e = Ext(name); try
            {
                if (Other.Contains(e)) { switch (e) { case "mp3": Mp3(s, f); break; case "flac": Flac(s, 0, f); break; case "wav": Riff(s, f); break; case "avi": Riff(s, f); break; case "mkv": case "webm": case "mka": Mkv(s, f); break; default: Ogg(s, f); break; } }
                else if (Box.Contains(e)) Boxes(s, f); else if (e == "png") Png(s, f); else if (e == "webp") Riff(s, f); else if (e == "gif") { var b = At(s, 0, 10); if (b.Length == 10) { f.W = b[6] | b[7] << 8; f.H = b[8] | b[9] << 8; } } else if (e == "bmp") { var b = At(s, 0, 26); if (b.Length == 26) { f.W = Math.Abs(BitConverter.ToInt32(b, 18)); f.H = Math.Abs(BitConverter.ToInt32(b, 22)); } } else if (e == "raf") { var b = At(s, 84, 8); if (b.Length == 8) { long o = U4(b, 0, false); Jpeg(s, o, f); } } else if (Photo.Contains(e)) { var b = At(s, 0, 4); if (b.Length == 4 && b[0] == 0xFF && b[1] == 0xD8) Jpeg(s, 0, f); else Tiff(s, 0, s.Length, f); }
            }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is IndexOutOfRangeException || ex is OverflowException || ex is UnauthorizedAccessException || ex is NotSupportedException) { }
            return f;
        }

        // ── 읽기 ──
        static byte[] At(Stream s, long at, int n) { if (at < 0 || n <= 0 || at >= s.Length) return new byte[0]; n = (int)Math.Min(n, s.Length - at); s.Position = at; var b = new byte[n]; int k = 0, r; while (k < n && (r = s.Read(b, k, n - k)) > 0) k += r; if (k < n) Array.Resize(ref b, k); return b; }
        static int U2(byte[] b, int i, bool le) => le ? b[i] | b[i + 1] << 8 : b[i] << 8 | b[i + 1]; static long U4(byte[] b, int i, bool le) => le ? (uint)(b[i] | b[i + 1] << 8 | b[i + 2] << 16 | b[i + 3] << 24) : (uint)(b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3]); static long U8(byte[] b, int i) => U4(b, i, false) << 32 | U4(b, i + 4, false);
        static string Txt(byte[] b, int i, int n, Encoding e) { if (n <= 0 || i < 0 || i + n > b.Length) return null; var t = e.GetString(b, i, n).Trim('\0', ' ', '\uFEFF', '\r', '\n', '\t'); int z = t.IndexOf('\0'); if (z >= 0) t = t.Substring(0, z); return t.Length == 0 ? null : t; }
        static DateTime? Date(string t) { if (t == null) return null; t = t.Trim(); foreach (var f in new[] { "yyyy:MM:dd HH:mm:ss", "yyyy-MM-dd HH:mm:ss", "yyyy/MM/dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss" }) if (t.Length >= f.Length && DateTime.TryParseExact(t.Substring(0, f.Length), f, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) && d.Year > 1900) return d; return null; }

        // ── 사진 ──
        static void Jpeg(Stream s, long at, Facts f)
        {
            long p = at + 2; for (int n = 0; n < 200; n++)
            {
                var h = At(s, p, 4); if (h.Length < 4 || h[0] != 0xFF) return; if (h[1] == 0xFF) { p++; continue; } int m = h[1], len = U2(h, 2, false); if (m == 0xDA || m == 0xD9) return;
                if (m == 0xE1 && f.Taken == null) { var x = At(s, p + 4, 6); if (x.Length == 6 && x[0] == 'E' && x[1] == 'x' && x[2] == 'i' && x[3] == 'f') Tiff(s, p + 10, p + 2 + len, f); } else if (m >= 0xC0 && m <= 0xCF && m != 0xC4 && m != 0xC8 && m != 0xCC) { var z = At(s, p + 4, 5); if (z.Length == 5) { f.H = U2(z, 1, false); f.W = U2(z, 3, false); } if (f.Taken != null) return; }
                p += 2 + len;
            }
        }
        static void Tiff(Stream s, long at, long end, Facts f)
        {
            var h = At(s, at, 8); if (h.Length < 8) return; bool le = h[0] == 'I'; if (!le && h[0] != 'M') return; DateTime? made = null, dig = null; int w = 0, ht = 0; var seen = new HashSet<long>(); void Ifd(long off, int depth)
            {
                if (off <= 0 || depth > 3 || !seen.Add(off) || at + off + 2 > end) return; var c = At(s, at + off, 2); if (c.Length < 2) return; int n = Math.Min(U2(c, 0, le), 1000); var b = At(s, at + off + 2, n * 12); for (int k = 0; k + 12 <= b.Length; k += 12)
                {
                    int tag = U2(b, k, le), type = U2(b, k + 2, le); long cnt = U4(b, k + 4, le), v = type == 3 ? U2(b, k + 8, le) : U4(b, k + 8, le); string Str() { int z = (int)Math.Min(cnt, 200); return z <= 4 ? Txt(b, k + 8, z, Encoding.ASCII) : at + v + z > end ? null : Txt(At(s, at + v, z), 0, z, Encoding.UTF8); }
                    switch (tag) { case 0x10F: f.Make = f.Make ?? Str(); break; case 0x110: f.Camera = f.Camera ?? Str(); break; case 0x132: made = made ?? Date(Str()); break; case 0x9003: f.Taken = f.Taken ?? Date(Str()); break; case 0x9004: dig = dig ?? Date(Str()); break; case 0x8769: Ifd(v, depth + 1); break; case 0xA002: case 0x100: if (tag == 0xA002 || w == 0) w = (int)v; break; case 0xA003: case 0x101: if (tag == 0xA003 || ht == 0) ht = (int)v; break; }
                }
            }
            Ifd(U4(h, 4, le), 0); f.Taken = f.Taken ?? dig ?? made; if (f.W == 0) { f.W = w; f.H = ht; }
        }
        static void Png(Stream s, Facts f) { var b = At(s, 16, 8); if (b.Length == 8) { f.W = (int)U4(b, 0, false); f.H = (int)U4(b, 4, false); } long p = 8; for (int n = 0; n < 500; n++) { var h = At(s, p, 8); if (h.Length < 8) return; long len = U4(h, 0, false); string t = Encoding.ASCII.GetString(h, 4, 4); if (t == "eXIf") { Tiff(s, p + 8, p + 8 + len, f); return; } if (t == "IEND") return; p += 12 + len; } }

        // ── MP4 · MOV · M4A · HEIC (상자 속의 상자) ──
        static void Boxes(Stream s, Facts f)
        {
            long exif = 0, exifN = 0; int exifId = -1; DateTime? apple = null; var day = new DateTime(1904, 1, 1, 0, 0, 0, DateTimeKind.Utc); var dims = new List<(int w, int h)>(); string[] keys = null; int budget = 20000; void Walk(long a, long z, string up, int depth)
            {
                while (a + 8 <= z && budget-- > 0)
                {
                    var h = At(s, a, 16); if (h.Length < 8) return; long n = U4(h, 0, false); string t = Encoding.GetEncoding(28591).GetString(h, 4, 4); long b = a + 8; if (n == 1 && h.Length == 16) { n = U8(h, 8); b = a + 16; } else if (n == 0) n = z - a; if (n < b - a || a + n > z) return; long e = a + n;
                    if (depth < 8 && (t == "moov" || t == "trak" || t == "mdia" || t == "udta" || t == "ilst" || t == "iprp" || t == "ipco")) Walk(b, e, t, depth + 1); else if (t == "meta" && depth < 8) { var q = At(s, b + 4, 4); Walk(q.Length == 4 && Encoding.ASCII.GetString(q) == "hdlr" ? b : b + 4, e, "meta", depth + 1); }
                    else if (t == "mvhd") { var d = At(s, b, 32); if (d.Length == 32) { bool v1 = d[0] == 1; long made = v1 ? U8(d, 4) : U4(d, 4, false); double sc = U4(d, v1 ? 20 : 12, false); double du = v1 ? U8(d, 24) : U4(d, 16, false); if (sc > 0 && du > 0 && du < 1e15) f.Sec = du / sc; if (made > 2082844800 && made < 2082844800L + 4102444800) f.Taken = f.Taken ?? day.AddSeconds(made).ToLocalTime(); } }
                    else if (t == "tkhd") { var d = At(s, b, 92); int o = d.Length > 0 && d[0] == 1 ? 88 : 76; if (d.Length >= o + 8 || o == 88 && (d = At(s, b, 96)).Length >= 96) { int w = (int)(U4(d, o, false) >> 16), q = (int)(U4(d, o + 4, false) >> 16); if (w > 0 && q > 0) dims.Add((w, q)); } }
                    else if (t == "ispe") { var d = At(s, b + 4, 8); if (d.Length == 8) dims.Add(((int)U4(d, 0, false), (int)U4(d, 4, false))); } else if (t == "keys") { var d = At(s, b, (int)Math.Min(e - b, 65536)); var l = new List<string>(); for (int p = 8; p + 8 <= d.Length;) { int kn = (int)U4(d, p, false); if (kn < 8 || p + kn > d.Length) break; l.Add(Encoding.UTF8.GetString(d, p + 8, kn - 8)); p += kn; } keys = l.ToArray(); }
                    else if (up == "ilst") Tag(t, h, b, e); else if (t == "iinf") { var d = At(s, b, (int)Math.Min(e - b, 1 << 20)); for (int p = 0; p + 4 <= d.Length; p++) if (d[p] == 'E' && d[p + 1] == 'x' && d[p + 2] == 'i' && d[p + 3] == 'f' && p >= 4) { exifId = U2(d, p - 4, false); break; } }
                    else if (t == "iloc" && exifId >= 0) { var l = Loc(At(s, b, (int)Math.Min(e - b, 1 << 20)), exifId); exif = l.at; exifN = l.n; } else if (t == "CMT1" || t == "CMT2") Tiff(s, b, e, f); else if (t == "uuid" && depth < 3) Walk(b + 16, e, "uuid", depth + 1); a = e;
                }
            }
            void Tag(string t, byte[] h, long b, long e)
            {
                var d = At(s, b, 16); if (d.Length < 16 || Encoding.ASCII.GetString(d, 4, 4) != "data") return; long n = Math.Min(U4(d, 0, false), e - b) - 16; if (n <= 0 || n > 4096) return; var v = At(s, b + 16, (int)n); string S() => Txt(v, 0, v.Length, Encoding.UTF8); int id = (int)U4(h, 4, false); string k = keys != null && id >= 1 && id <= keys.Length ? keys[id - 1] : t;
                switch (k) { case "\u00A9nam": case "com.apple.quicktime.title": f.Title = S(); break; case "\u00A9ART": case "com.apple.quicktime.artist": f.Artist = S(); break; case "\u00A9alb": f.Album = S(); break; case "trkn": if (v.Length >= 4 && U2(v, 2, false) > 0) f.Track = U2(v, 2, false).ToString(); break; case "com.apple.quicktime.creationdate": apple = Date(S()); break; case "com.apple.quicktime.model": f.Camera = S(); break; case "com.apple.quicktime.make": f.Make = S(); break; }
            }
            Walk(0, s.Length, "", 0); if (apple != null) f.Taken = apple; if (dims.Count > 0 && f.W == 0) { var m = dims.OrderByDescending(x => (long)x.w * x.h).First(); f.W = m.w; f.H = m.h; } if (exifN > 8) { var o = At(s, exif, 4); if (o.Length == 4) Tiff(s, exif + 4 + U4(o, 0, false), exif + exifN, f); }
        }
        static (long at, long n) Loc(byte[] d, int id)
        {
            if (d.Length < 8) return (0, 0); int v = d[0], so = d[4] >> 4, sl = d[4] & 15, sb = d[5] >> 4, si = v > 0 ? d[5] & 15 : 0, p = 6; long N(int z) { long x = 0; for (int i = 0; i < z; i++) x = x << 8 | d[p++]; return x; } long cnt = N(v < 2 ? 2 : 4); for (long i = 0; i < cnt && i < 5000; i++) { long q = N(v < 2 ? 2 : 4); if (v > 0) N(2); N(2); long bas = N(sb); int ex = (int)N(2); long at = 0, n = 0; for (int k = 0; k < ex; k++) { N(si); long o = N(so), l = N(sl); if (k == 0) { at = bas + o; n = l; } } if (q == id) return (at, n); } return (0, 0);
        }

        // ── 음악 ──
        static void Set(Facts f, string k, string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return; v = v.Trim(); switch (k.ToUpperInvariant()) { case "TITLE": case "TIT2": case "TT2": case "INAM": f.Title = f.Title ?? v; break; case "ARTIST": case "TPE1": case "TP1": case "IART": f.Artist = f.Artist ?? v; break; case "ALBUM": case "TALB": case "TAL": case "IPRD": f.Album = f.Album ?? v; break; case "TRACKNUMBER": case "TRACK": case "TRCK": case "TRK": case "ITRK": case "PART_NUMBER": { var n = new string(v.TakeWhile(c => c >= '0' && c <= '9').ToArray()).TrimStart('0'); if (n.Length > 0 && n.Length < 6) f.Track = f.Track ?? n; break; } }
        }
        static void Mp3(Stream s, Facts f)
        {
            long a = 0; var h = At(s, 0, 10); if (h.Length == 10 && h[0] == 'I' && h[1] == 'D' && h[2] == '3')
            {
                int Sync(byte[] b, int i) => (b[i] & 127) << 21 | (b[i + 1] & 127) << 14 | (b[i + 2] & 127) << 7 | b[i + 3] & 127; int v = h[3], n = Sync(h, 6); a = 10 + n; var d = At(s, 10, Math.Min(n, 8 << 20)); if ((h[5] & 128) != 0 && v < 4) d = Unsync(d); int p = 0; if ((h[5] & 64) != 0 && d.Length > 4) p = v == 4 ? Sync(d, 0) : (int)U4(d, 0, false) + 4; int hn = v == 2 ? 6 : 10;
                while (p >= 0 && p + hn <= d.Length && d[p] != 0) { string id = Encoding.ASCII.GetString(d, p, v == 2 ? 3 : 4); int z = v == 2 ? d[p + 3] << 16 | d[p + 4] << 8 | d[p + 5] : v == 4 ? Sync(d, p + 4) : (int)U4(d, p + 4, false); if (z <= 0 || p + hn + z > d.Length) break; if (id[0] == 'T' && z > 1 && z < 8192) Set(f, id, Id3(d, p + hn, z)); p += hn + z; }
            }
            var t = At(s, s.Length - 128, 128); bool v1 = t.Length == 128 && t[0] == 'T' && t[1] == 'A' && t[2] == 'G'; if (v1) { var e = Old; Set(f, "TITLE", Txt(t, 3, 30, e)); Set(f, "ARTIST", Txt(t, 33, 30, e)); Set(f, "ALBUM", Txt(t, 63, 30, e)); if (t[125] == 0 && t[126] > 0) Set(f, "TRACK", t[126].ToString()); }
            // 길이: 첫 프레임의 Xing/Info 의 프레임 수, 없으면 비트레이트로
            var b0 = At(s, a, 8192); for (int i = 0; i + 200 < b0.Length; i++) { if (b0[i] != 0xFF || (b0[i + 1] & 0xE0) != 0xE0) continue; int ver = b0[i + 1] >> 3 & 3, lay = b0[i + 1] >> 1 & 3, br = b0[i + 2] >> 4, sr = b0[i + 2] >> 2 & 3; if (ver == 1 || lay != 1 || br == 0 || br == 15 || sr == 3) continue; int rate = new[] { 44100, 48000, 32000 }[sr] >> (ver == 3 ? 0 : ver == 2 ? 1 : 2), kb = ver == 3 ? new[] { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320 }[br] : new[] { 0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160 }[br], per = ver == 3 ? 1152 : 576; bool mono = b0[i + 3] >> 6 == 3; int x = i + 4 + (ver == 3 ? mono ? 17 : 32 : mono ? 9 : 17); string tag = Encoding.ASCII.GetString(b0, x, 4); if ((tag == "Xing" || tag == "Info") && (b0[x + 7] & 1) != 0) f.Sec = (double)U4(b0, x + 8, false) * per / rate; else f.Sec = (s.Length - a - i - (v1 ? 128 : 0)) * 8.0 / (kb * 1000); break; }
        }
        static byte[] Unsync(byte[] d) { var r = new List<byte>(d.Length); for (int i = 0; i < d.Length; i++) { r.Add(d[i]); if (d[i] == 0xFF && i + 1 < d.Length && d[i + 1] == 0) i++; } return r.ToArray(); }
        static string Id3(byte[] d, int i, int n) { int e = d[i]; i++; n--; if (e == 1 && n >= 2) { bool be = d[i] == 0xFE; return Txt(d, i + 2, n - 2, be ? Encoding.BigEndianUnicode : Encoding.Unicode); } if (e == 2) return Txt(d, i, n, Encoding.BigEndianUnicode); return Txt(d, i, n, e == 3 ? Encoding.UTF8 : Old); }
        /// <summary>옛 꼬리표의 글: 정해진 것은 라틴 글자지만 우리나라 파일은 거의 949</summary>
        static Encoding Old { get { try {
#if LINUX
                    Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
#endif
                     return Encoding.GetEncoding(949); } catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException) { return Encoding.GetEncoding(28591); } } }
        static void Comments(byte[] d, int p, Facts f) { if (p + 8 > d.Length) return; p += 4 + (int)U4(d, p, true); if (p < 0 || p + 4 > d.Length) return; long n = U4(d, p, true); p += 4; for (long i = 0; i < n && i < 1000; i++) { if (p + 4 > d.Length) return; int z = (int)U4(d, p, true); p += 4; if (z < 0 || p + z > d.Length) return; if (z < 8192) { var t = Encoding.UTF8.GetString(d, p, z); int q = t.IndexOf('='); if (q > 0) Set(f, t.Substring(0, q), t.Substring(q + 1)); } p += z; } }
        static void Flac(Stream s, long a, Facts f)
        {
            var h = At(s, a, 10); if (h.Length == 10 && h[0] == 'I' && h[1] == 'D' && h[2] == '3') { a += 10 + ((h[6] & 127) << 21 | (h[7] & 127) << 14 | (h[8] & 127) << 7 | h[9] & 127); h = At(s, a, 4); } if (h.Length < 4 || h[0] != 'f' || h[1] != 'L') return; a += 4; for (int i = 0; i < 200; i++)
            {
                h = At(s, a, 4); if (h.Length < 4) return; int t = h[0] & 127, n = h[1] << 16 | h[2] << 8 | h[3]; if (t == 0) { var d = At(s, a + 4, 34); if (d.Length == 34) { int r = d[10] << 12 | d[11] << 4 | d[12] >> 4; long q = (long)(d[13] & 15) << 32 | U4(d, 14, false); if (r > 0) f.Sec = (double)q / r; } } else if (t == 4) Comments(At(s, a + 4, n), 0, f); a += 4 + n; if ((h[0] & 128) != 0) return;
            }
        }
        static void Ogg(Stream s, Facts f)
        {
            var b = At(s, 0, 1 << 18); if (b.Length < 60 || b[0] != 'O' || b[1] != 'g') return; var l = Encoding.GetEncoding(28591).GetString(b); int i = l.IndexOf("\u0003vorbis", StringComparison.Ordinal), k = 7, rate = 48000, o = l.IndexOf("\u0001vorbis", StringComparison.Ordinal); if (o >= 0 && o + 16 < b.Length) rate = (int)U4(b, o + 12, true); if (i < 0) { i = l.IndexOf("OpusTags", StringComparison.Ordinal); k = 8; rate = 48000; }
            if (i >= 0) { int pg = l.LastIndexOf("OggS", i, StringComparison.Ordinal); var d = new List<byte>(); for (int p = pg; p >= 0 && p + 27 < b.Length && d.Count < 1 << 17;) { int ns = b[p + 26], z = 0; if (p + 27 + ns > b.Length) break; for (int q = 0; q < ns; q++) z += b[p + 27 + q]; int st = p + 27 + ns, en = Math.Min(b.Length, st + z); d.AddRange(b.Skip(st).Take(en - st)); p = st + z; if (p + 4 > b.Length || b[p] != 'O' || b[p + 1] != 'g') break; } var a = d.ToArray(); var w = Encoding.GetEncoding(28591).GetString(a); int j = w.IndexOf(k == 7 ? "\u0003vorbis" : "OpusTags", StringComparison.Ordinal); if (j >= 0) Comments(a, j + k, f); }   // 쪽 머리를 걷어 낸 뒤에 읽음
            var e = At(s, Math.Max(0, s.Length - 65536), 65536); int g = Encoding.GetEncoding(28591).GetString(e).LastIndexOf("OggS", StringComparison.Ordinal); if (g >= 0 && g + 14 < e.Length && rate > 0) { long gp = U4(e, g + 6, true) | U4(e, g + 10, true) << 32; if (gp > 0) f.Sec = (double)gp / rate; }
        }
        static void Riff(Stream s, Facts f)
        {
            var h = At(s, 0, 12); if (h.Length < 12 || h[0] != 'R') return; string kind = Encoding.ASCII.GetString(h, 8, 4); double bps = 0; void Walk(long a, long z, int depth) { for (int n = 0; a + 8 <= z && n < 4000; n++) { var c = At(s, a, 12); if (c.Length < 8) return; string t = Encoding.ASCII.GetString(c, 0, 4); long k = U4(c, 4, true), b = a + 8;
                    if (t == "LIST" && depth < 3 && c.Length == 12) { string u = Encoding.ASCII.GetString(c, 8, 4); if (u != "movi" && u != "rec ") Walk(b + 4, Math.Min(z, b + k), depth + 1); } else if (t == "fmt ") { var d = At(s, b, 16); if (d.Length == 16) bps = U4(d, 8, true); } else if (t == "data" && bps > 0) f.Sec = Math.Min(k, s.Length - b) / bps; else if (t == "avih") { var d = At(s, b, 40); if (d.Length == 40) { f.Sec = U4(d, 0, true) / 1e6 * U4(d, 16, true); f.W = (int)U4(d, 32, true); f.H = (int)U4(d, 36, true); } } else if (t == "IDIT") f.Taken = f.Taken ?? Idit(Txt(At(s, b, (int)Math.Min(k, 60)), 0, (int)Math.Min(k, 60), Encoding.ASCII)); else if (t == "INAM" || t == "IART" || t == "IPRD" || t == "ITRK") { int q = (int)Math.Min(k, 2000); Set(f, t, Txt(At(s, b, q), 0, q, Old)); }
                    else if (t == "EXIF") { var x = At(s, b, 6); Tiff(s, x.Length == 6 && x[0] == 'E' ? b + 6 : b, b + k, f); } else if (t == "VP8X") { var d = At(s, b + 4, 6); if (d.Length == 6) { f.W = 1 + (d[0] | d[1] << 8 | d[2] << 16); f.H = 1 + (d[3] | d[4] << 8 | d[5] << 16); } } else if (t == "VP8 " && f.W == 0) { var d = At(s, b + 6, 4); if (d.Length == 4) { f.W = U2(d, 0, true) & 0x3FFF; f.H = U2(d, 2, true) & 0x3FFF; } } else if (t == "VP8L" && f.W == 0) { var d = At(s, b + 1, 4); if (d.Length == 4) { long x = U4(d, 0, true); f.W = (int)(x & 0x3FFF) + 1; f.H = (int)(x >> 14 & 0x3FFF) + 1; } } a = b + k + (k & 1); } }
            if (kind == "WAVE" || kind == "AVI " || kind == "WEBP") Walk(12, s.Length, 0);
        }
        static DateTime? Idit(string t) { if (t == null) return null; foreach (var x in new[] { "ddd MMM dd HH:mm:ss yyyy", "ddd MMM  d HH:mm:ss yyyy" }) if (DateTime.TryParseExact(t, x, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return d; return Date(t); }
        static void Mkv(Stream s, Facts f)
        {
            double scale = 1e6, dur = 0; string tag = null; int budget = 20000; var was = new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc); (long v, int n) V(long a, bool id) { var b = At(s, a, 8); if (b.Length == 0 || b[0] == 0) return (-1, 0); int n = 1; while (n < 8 && (b[0] & 128 >> (n - 1)) == 0) n++; if (b.Length < n) return (-1, 0); long v = id ? b[0] : b[0] & (255 >> n); bool all = v == 255 >> n; for (int i = 1; i < n; i++) { v = v << 8 | b[i]; all &= b[i] == 255; } return (!id && all ? long.MaxValue : v, n); }
            void Walk(long a, long z, int depth)
            {
                while (a < z && budget-- > 0)
                {
                    var i = V(a, true); if (i.n == 0) return; var l = V(a + i.n, false); if (l.n == 0) return; long b = a + i.n + l.n, e = l.v == long.MaxValue ? z : Math.Min(z, b + l.v); int n = (int)Math.Min(e - b, 4096); double Fl() { var d = At(s, b, n); Array.Reverse(d); return d.Length == 4 ? BitConverter.ToSingle(d, 0) : d.Length == 8 ? BitConverter.ToDouble(d, 0) : 0; } long In() { long v = 0; foreach (var c in At(s, b, Math.Min(n, 8))) v = v << 8 | c; return v; } string St() => Txt(At(s, b, n), 0, n, Encoding.UTF8);
                    switch (i.v) { case 0x18538067: case 0x1549A966: case 0x1654AE6B: case 0xAE: case 0xE0: case 0x1254C367: case 0x7373: case 0x67C8: if (depth < 8) Walk(b, e, depth + 1); break; case 0x2AD7B1: scale = In(); break; case 0x4489: dur = Fl(); break; case 0x4461: f.Taken = was.AddTicks(In() / 100).ToLocalTime(); break; case 0x7BA9: f.Title = St(); break; case 0xB0: f.W = (int)In(); break; case 0xBA: f.H = (int)In(); break; case 0x45A3: tag = St(); break; case 0x4487: if (tag != null) Set(f, tag, St()); break; case 0x1F43B675: if (l.v == long.MaxValue) return; break; } a = e;
                }
            }
            Walk(0, s.Length, 0); if (dur > 0) f.Sec = dur * scale / 1e9;
        }
    }
}
