// 파일이 보이는 칸: 여덟 가지 보기를 한 컨트롤이 직접 그림 (보이는 것만 그려 5만 개에서도 가벼움). 무엇을 할지는 모름 — 고르기 · 이름 적기 · 놓을 자리까지만
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MapNow.Find;
using NowKit;
using NowKit.UI;

namespace MapNow
{
    /// <summary>폴더와 파일 그림. 크기에 맞게 그대로 그림</summary>
    static class Glyph
    {
        static readonly Geometry Back = Geometry.Parse("M2,6.2A1.7,1.7 0 0,1 3.7,4.5H8.6A1.7,1.7 0 0,1 9.9,5.1L11,6.5H20.3A1.7,1.7 0 0,1 22,8.2V18.3A1.7,1.7 0 0,1 20.3,20H3.7A1.7,1.7 0 0,1 2,18.3Z"), Front = Geometry.Parse("M2,9.7A1.4,1.4 0 0,1 3.4,8.3H20.6A1.4,1.4 0 0,1 22,9.7V18.4A1.6,1.6 0 0,1 20.4,20H3.6A1.6,1.6 0 0,1 2,18.4Z"), Sheet = Geometry.Parse("M6,2.5H14.5L19,7V20A1.5,1.5 0 0,1 17.5,21.5H6.5A1.5,1.5 0 0,1 5,20V4A1.5,1.5 0 0,1 6.5,2.5Z"), Fold = Geometry.Parse("M14.5,2.5V5.7A1.3,1.3 0 0,0 15.8,7H19Z");
        static IBrush B(string c) => new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse(c)); static readonly IBrush Dark = B("#E9A820"), Light = B("#FFCB45"), Paper = B("#FFFFFF"), Edge = B("#9AA3AF"), Ear = B("#D5DAE1"), White = B("#FFFFFF");
        static readonly Dictionary<string, IBrush> Kinds = new() { ["image"] = B("#2E9E6B"), ["video"] = B("#8B5CF6"), ["music"] = B("#E0569B"), ["archive"] = B("#C27A1B"), ["text"] = B("#5B6B80"), ["file"] = B("#7B8794"), ["link"] = B("#3B82F6") };
        public static void Draw(DrawingContext g, Entry e, Rect r)
        {
            double z = Math.Min(r.Width, r.Height); using (g.PushTransform(Matrix.CreateScale(z / 24, z / 24) * Matrix.CreateTranslation(r.X + (r.Width - z) / 2, r.Y + (r.Height - z) / 2)))
            {
                if (e.Dir || e.St.IsDir) { g.DrawGeometry(Dark, null, Back); g.DrawGeometry(Light, null, Front); }
                else { string x = VItem.ExtOf(e.Name); var c = Kinds.TryGetValue(Icons.Of(e.Name, false, e.St.IsLink), out var k) ? k : Kinds["file"]; g.DrawGeometry(Paper, new Pen(Edge, 0.9), Sheet); g.DrawGeometry(Ear, null, Fold); if (z >= 40 && x.Length is > 0 and < 6) { g.DrawRectangle(c, null, new Rect(3, 12, 14, 6.2), 1.2, 1.2); var t = Ink.Ft(x.ToUpperInvariant(), 3.9, White, FontWeight.Bold); g.DrawText(t, new Point(10 - t.Width / 2, 15.1 - t.Height / 2)); } else g.DrawRectangle(c, null, new Rect(7.6, 11, 8.8, 7), 1, 1); }
                if (e.St.IsLink) { g.DrawEllipse(Paper, new Pen(Edge, 0.7), new Point(5, 18.5), 4, 4); g.DrawGeometry(null, new Pen(Kinds["link"], 1.3, null, PenLineCap.Round), Link); }
            }
        }
        static readonly Geometry Link = Geometry.Parse("M3.4,20.1L6.4,17.1M4,17H6.5V19.5");
    }

    sealed class FileView : Control
    {
        List<Entry> _l = new(); readonly HashSet<Entry> _sel = new(); int _cur = -1, _from = -1, _hot = -1, _drop = -1, _hotCol = -1; double _off; GridView _v = GridView.Details; Point? _band, _bandAt; HashSet<Entry> _bandWas; bool _bar, _downOn, _wasOnly; int _pressed = -1; string _typed = ""; long _typedAt; readonly DispatcherTimer _slow = new() { Interval = TimeSpan.FromMilliseconds(520) }; TInput _name; Entry _naming; double _listW = 220; int _resize = -1; double _resizeAt, _resizeW;
        public bool Far, Trash; public string Empty = ""; public string SortBy = "name"; public bool Desc; public HashSet<string> Cut = new(); public event Action Changed, Pressed_; public event Action<Entry, KeyModifiers> Opened; public event Action<string> SortWant; public event Action<Entry, string> Named; public event Action<int> Zoom; public Func<Key, KeyModifiers, bool> KeyFirst; public event Action NamingEnd;
        public FileView() { Focusable = true; ClipToBounds = true; FocusAdorner = null; T.Changed += Again; DetachedFromVisualTree += (s, e) => T.Changed -= Again; AttachedToVisualTree += (s, e) => { T.Changed -= Again; T.Changed += Again; }; _slow.Tick += (s, e) => { _slow.Stop(); if (_cur >= 0 && _sel.Count == 1 && _sel.Contains(_l[_cur])) Rename(_l[_cur]); }; }
        void Again() => InvalidateVisual();

        // ── 줄 ──
        public IReadOnlyList<Entry> Items => _l; public List<Entry> Chosen => _sel.Count < 2 ? _sel.ToList() : _l.Where(_sel.Contains).ToList(); public Entry Current => _cur >= 0 && _cur < _l.Count && _sel.Contains(_l[_cur]) ? _l[_cur] : null; public double Offset { get => _off; set { _off = value; Clamp(); InvalidateVisual(); } } public bool OnItem => _downOn; public bool Naming => _naming != null;
        public GridView View { get => _v; set { if (_v == value) return; var at = _cur; EndName(false); _v = value; _off = 0; Measure_(); if (at >= 0) Show(at); InvalidateVisual(); } }
        /// <summary>새 목록. 고른 것 · 자리 · 적던 이름은 경로로 이어 감</summary>
        public void Set(List<Entry> l, bool fresh, string pick = null)
        {
            var was = fresh ? new HashSet<string>() : _sel.Select(e => e.Path).ToHashSet(); string cur = pick ?? (fresh ? null : _cur >= 0 && _cur < _l.Count ? _l[_cur].Path : null); int at = _cur; if (pick != null) was = new() { pick }; _l = l; _sel.Clear(); _cur = -1; _hot = -1; for (int i = 0; i < l.Count; i++) { if (was.Contains(l[i].Path)) _sel.Add(l[i]); if (l[i].Path == cur) _cur = i; } if (_cur < 0 && !fresh && l.Count > 0) _cur = Math.Clamp(at, -1, l.Count - 1); _from = _cur; Measure_(); if (fresh) _off = 0; Clamp();
            if (pick != null && _cur >= 0) Show(_cur); if (_naming != null) { var n = l.FirstOrDefault(e => e.Path == _naming.Path); if (n == null) EndName(false); else { _naming = n; PlaceName(); } } InvalidateVisual(); Changed?.Invoke();
        }
        void Measure_() { if (_v != GridView.List) return; double w = 0; foreach (var e in _l.OrderByDescending(e => e.Name.Length).Take(12)) w = Math.Max(w, Ink.Ft(Safe.Show(e.Name), T.FontSize, null).Width); _listW = Math.Clamp(w + 44, 110, 420); }
        public void SelectAll() { _sel.UnionWith(_l); InvalidateVisual(); Changed?.Invoke(); } public void SelectNone() { _sel.Clear(); InvalidateVisual(); Changed?.Invoke(); } public void Invert() { var n = _l.Where(e => !_sel.Contains(e)).ToList(); _sel.Clear(); _sel.UnionWith(n); InvalidateVisual(); Changed?.Invoke(); }

        // ── 자리 셈 ──
        double Row => Math.Round(T.FontSize + 13); double Head => _v == GridView.Details ? Math.Round(T.FontSize + 15) : 0; static int Px(GridView v) => v switch { GridView.Huge => 256, GridView.Large => 128, GridView.Medium => 72, _ => 0 };
        /// <summary>칸 하나의 크기</summary>
        Size Cell => _v switch { GridView.Huge or GridView.Large or GridView.Medium => new Size(Px(_v) + 30, Px(_v) + 22 + T.FontSize * 2.7), GridView.Small => new Size(230, Row), GridView.List => new Size(_listW, Row), GridView.Tiles => new Size(270, 62), GridView.Content => new Size(Math.Max(60, W_), 58), _ => new Size(Math.Max(60, W_), Row) };
        double W_ => Bounds.Width - 12; bool Side_ => _v == GridView.List; int Per => Side_ ? Math.Max(1, (int)((Bounds.Height - 14) / Cell.Height)) : _v is GridView.Details or GridView.Content ? 1 : Math.Max(1, (int)((W_ - 6) / Cell.Width));
        double Room => Side_ ? Bounds.Width : Bounds.Height - Head; double Full { get { int n = (_l.Count + Per - 1) / Per; return Side_ ? n * Cell.Width + 8 : n * Cell.Height + 8; } } double Max => Math.Max(0, Full - Room); void Clamp() => _off = Math.Clamp(_off, 0, Max);
        Rect At(int i) { var c = Cell; int p = Per; return Side_ ? new Rect(4 + i / p * c.Width - _off, 2 + i % p * c.Height, c.Width, c.Height) : p == 1 ? new Rect(0, Head + i * c.Height - _off, c.Width, c.Height) : new Rect(6 + i % p * c.Width, Head + 4 + i / p * c.Height - _off, c.Width, c.Height); }
        /// <summary>눌리는 곳: 자세히에서는 줄 전체, 아이콘에서는 칸 안쪽</summary>
        int Hit(Point p) { if (p.Y < Head || p.X < 0 || p.X > Bounds.Width) return -1; var c = Cell; int per = Per, i; if (Side_) { int r = (int)((p.Y - 2) / c.Height); if (r < 0 || r >= per) return -1; i = (int)((p.X - 4 + _off) / c.Width) * per + r; } else { double x = per == 1 ? 0 : p.X - 6; int k = (int)(x / c.Width); if (x < 0 || k >= per) return -1; i = (int)((p.Y - Head - (per == 1 ? 0 : 4) + _off) / c.Height) * per + k; } if (i < 0 || i >= _l.Count) return -1; if (Px(_v) > 0 && !At(i).Deflate(new Thickness(8, 4)).Contains(p)) return -1; return i; }
        public Entry Over(Point p) => Hit(p) is >= 0 and var i ? _l[i] : null; public void Mark(Entry e) { int i = e == null ? -1 : _l.IndexOf(e); if (i == _drop) return; _drop = i; InvalidateVisual(); }
        public void Edge(Point p) { double z = 26, was = _off; if (Side_) { if (p.X < z) _off -= 24; else if (p.X > Bounds.Width - z) _off += 24; } else if (p.Y < Head + z) _off -= Row; else if (p.Y > Bounds.Height - z) _off += Row; Clamp(); if (_off != was) InvalidateVisual(); }
        void Show(int i) { if (i < 0 || i >= _l.Count || Bounds.Height < 10) return; var r = At(i); if (Side_) { if (r.X < 0) _off += r.X - 4; else if (r.Right > Bounds.Width) _off += r.Right - Bounds.Width; } else if (r.Y < Head) _off += r.Y - Head; else if (r.Bottom > Bounds.Height) _off += r.Bottom - Bounds.Height; Clamp(); }
        protected override Size ArrangeOverride(Size s) { Clamp(); PlaceName(); return s; } protected override Size MeasureOverride(Size a) { _name?.Measure(a); return new Size(double.IsInfinity(a.Width) ? 300 : a.Width, double.IsInfinity(a.Height) ? 300 : a.Height); }

        // ── 고르기 ──
        void Go(int i, KeyModifiers m) { if (_l.Count == 0) return; i = Math.Clamp(i, 0, _l.Count - 1); bool sh = m.HasFlag(KeyModifiers.Shift), c = m.HasFlag(KeyModifiers.Control); if (sh) { if (_from < 0) _from = Math.Max(0, _cur); if (!c) _sel.Clear(); for (int k = Math.Min(_from, i); k <= Math.Max(_from, i); k++) _sel.Add(_l[k]); } else if (!c) { _sel.Clear(); _sel.Add(_l[i]); _from = i; } _cur = i; Show(i); InvalidateVisual(); Changed?.Invoke(); }
        public void Pick(string path) { int i = _l.FindIndex(e => e.Path == path); if (i >= 0) Go(i, 0); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e); if (e.Handled || _naming != null) return; _slow.Stop(); var m = e.KeyModifiers; if (e.Key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt) return; bool typing = Environment.TickCount64 - _typedAt < 1000 && _typed.Length > 0; if (e.Key == Key.Space && m == 0 && typing) return; if (KeyFirst?.Invoke(e.Key, m) == true) { e.Handled = true; return; }
            int per = Per, d = e.Key switch { Key.Down => Side_ || per == 1 ? 1 : per, Key.Up => Side_ || per == 1 ? -1 : -per, Key.Right => per == 1 ? 0 : Side_ ? per : 1, Key.Left => per == 1 ? 0 : Side_ ? -per : -1, Key.PageDown => PageN, Key.PageUp => -PageN, _ => 0 }; if ((m & KeyModifiers.Alt) != 0) return;
            if (d != 0) { if (_cur < 0) Go(0, m & ~KeyModifiers.Control); else if (_cur + d >= _l.Count && Math.Abs(d) > 1 && e.Key is Key.Down or Key.Right) Go(_cur / per < (_l.Count - 1) / per ? _l.Count - 1 : _cur, m); else if (_cur + d < 0 && e.Key is Key.Up or Key.Left && Math.Abs(d) > 1 && _cur + d < 0) Go(_cur, m); else Go(_cur + d, m); }
            else if (e.Key == Key.Home) Go(0, m); else if (e.Key == Key.End) Go(_l.Count - 1, m); else if (e.Key == Key.Space && m == KeyModifiers.Control && _cur >= 0) { if (!_sel.Remove(_l[_cur])) _sel.Add(_l[_cur]); _from = _cur; InvalidateVisual(); Changed?.Invoke(); } else if (e.Key == Key.A && m == KeyModifiers.Control) SelectAll(); else if (e.Key == Key.Escape && _sel.Count > 0) SelectNone(); else if (e.Key == Key.Enter && m is 0 or KeyModifiers.Control or KeyModifiers.Shift && e.Key == Key.Enter) { if (Current is { } x) Opened?.Invoke(x, m); } else return; e.Handled = true;
        }
        int PageN => Math.Max(1, (int)(Room / (Side_ ? Cell.Width : Cell.Height)) - (Side_ ? 0 : 1)) * Per;
        /// <summary>글자를 치면 그 이름으로 (1초 안에 이어 치면 이어서). 초성도 됨</summary>
        protected override void OnTextInput(TextInputEventArgs e)
        {
            base.OnTextInput(e); if (e.Handled || _naming != null || string.IsNullOrEmpty(e.Text) || e.Text[0] < 32) return; long now = Environment.TickCount64; if (now - _typedAt > 1000) _typed = ""; if (_typed.Length == 0 && e.Text == " ") return; bool same = _typed.Length > 0 && _typed.Trim(_typed[0]).Length == 0 && e.Text == _typed.Substring(0, 1); _typed += e.Text; _typedAt = now; e.Handled = true; string q = Find.Names.Fold(same ? e.Text : _typed); bool cho = Find.Names.HasCho(q); int start = _cur < 0 ? 0 : same || _typed.Length == e.Text.Length ? _cur + 1 : _cur; for (int k = 0; k < _l.Count; k++) { int i = (start + k) % _l.Count; string n = Find.Names.Fold(_l[i].Name); if (cho ? Find.Names.FindCho(n, q) == 0 : n.StartsWith(q, StringComparison.Ordinal)) { Go(i, 0); return; } }
        }

        // ── 마우스 ──
        double[] Cols { get { double w = W_, size = Math.Round(T.FontSize * 6.4), date = DateW, type = w > 620 ? 130 : 0; if (w < 420) date = 0; if (w < 300) size = 0; if (_colW != null) { if (date > 0) date = _colW[0]; if (type > 0) type = _colW[1]; if (size > 0) size = _colW[2]; } if (Trash) { type = w > 520 ? Math.Max(type, w * 0.32) : 0; } return new[] { Math.Max(110, w - size - date - type), date, type, size }; } } static double DateW { get { double f = T.FontSize; if (_dw.f != f) _dw = (f, Math.Ceiling(Ink.Ft("2026-12-28 08:00", f, null).Width) + 20); return _dw.w; } } static (double f, double w) _dw; static double[] _colW = Kit.Get("ex.cols") is { Length: > 0 } s && s.Split(',') is { Length: 3 } a && a.All(x => double.TryParse(x, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v is > 30 and < 900) ? a.Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray() : null;
        string[] ColId => Trash ? new[] { "name", "date", "from", "size" } : new[] { "name", "date", "type", "size" }; string[] ColName => Trash ? new[] { "이름", "지운 날짜", "원래 자리", "크기" } : new[] { "이름", "수정한 날짜", "종류", "크기" };
        (int col, bool edge) HeadHit(Point p) { if (Head == 0 || p.Y >= Head) return (-1, false); var c = Cols; double x = 0; for (int i = 0; i < 4; i++) { if (i > 0 && c[i] > 0 && Math.Abs(p.X - x) < 5) return (i, true); x += c[i]; if (p.X < x) return (i, false); } return (-1, false); }
        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e); Pressed_?.Invoke(); var p = e.GetCurrentPoint(this); var at = p.Position; _downOn = false; _slow.Stop(); if (_naming != null) { if (e.Source is Visual v && (v == _name || _name.IsVisualAncestorOf(v))) return; EndName(true); } Focus(); if (p.Properties.IsXButton1Pressed || p.Properties.IsXButton2Pressed) return;
            bool left = p.Properties.IsLeftButtonPressed; if (left && Max > 0 && (Side_ ? at.Y > Bounds.Height - 12 : at.X > Bounds.Width - 12)) { _bar = true; e.Pointer.Capture(this); Bar(at); return; } var (hc, edge) = HeadHit(at); if (hc >= 0) { if (left && edge) { _resize = hc; _resizeAt = at.X; _resizeW = Cols[hc]; e.Pointer.Capture(this); } else if (left) SortWant?.Invoke(ColId[hc]); return; }
            int i = Hit(at); var m = e.KeyModifiers; if (i < 0) { if (left) { _bandWas = m.HasFlag(KeyModifiers.Control) || m.HasFlag(KeyModifiers.Shift) ? new(_sel) : new(); if (_bandWas.Count == 0) SelectNone(); _band = _bandAt = new Point(at.X + (Side_ ? _off : 0), at.Y + (Side_ ? 0 : _off)); e.Pointer.Capture(this); } else if (p.Properties.IsRightButtonPressed) SelectNone(); return; }
            _downOn = true; bool on = _sel.Contains(_l[i]); _wasOnly = on && _sel.Count == 1 && m == 0 && left; _pressed = -1; if (left && e.ClickCount == 2 && m == 0) { _wasOnly = false; if (!on) Go(i, 0); Opened?.Invoke(_l[i], m); return; } if (p.Properties.IsMiddleButtonPressed) { Go(i, 0); Opened?.Invoke(_l[i], KeyModifiers.Control); return; } if (p.Properties.IsRightButtonPressed) { if (!on) Go(i, 0); else { _cur = i; InvalidateVisual(); } return; }
            if (m == KeyModifiers.Control) { if (on) _pressed = i; else { _sel.Add(_l[i]); _cur = _from = i; InvalidateVisual(); Changed?.Invoke(); } } else if (on && m == 0) { _pressed = i; _cur = i; InvalidateVisual(); } else Go(i, m);
        }
        void Bar(Point p) { double r = Side_ ? p.X / Math.Max(1, Bounds.Width) : (p.Y - Head) / Math.Max(1, Room); _off = Max * Math.Clamp(r, 0, 1); InvalidateVisual(); }
        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e); var p = e.GetPosition(this); if (_bar) { Bar(p); return; } if (_resize > 0) { var c = Cols; _colW ??= new[] { c[1] > 0 ? c[1] : DateW, c[2] > 0 ? c[2] : 130, c[3] > 0 ? c[3] : 90 }; _colW[_resize - 1] = Math.Clamp(_resizeW + _resizeAt - p.X, 50, 700); InvalidateVisual(); return; }
            if (_band is { } b) { Edge(p); var q = new Point(p.X + (Side_ ? _off : 0), p.Y + (Side_ ? 0 : _off)); _bandAt = q; var r = new Rect(new Point(Math.Min(b.X, q.X), Math.Min(b.Y, q.Y)), new Point(Math.Max(b.X, q.X), Math.Max(b.Y, q.Y))); _sel.Clear(); _sel.UnionWith(_bandWas); if (r.Width > 3 || r.Height > 3) for (int k = 0; k < _l.Count; k++) { var c = At(k); if (Px(_v) > 0) c = c.Deflate(new Thickness(12, 6)); if (new Rect(c.X + (Side_ ? _off : 0), c.Y + (Side_ ? 0 : _off), Side_ ? c.Width - 30 : c.Width, c.Height).Intersects(r)) _sel.Add(_l[k]); } InvalidateVisual(); return; }
            var (hc, edge) = HeadHit(p); Cursor = edge ? new Cursor(StandardCursorType.SizeWestEast) : Cursor.Default; int i = hc >= 0 ? -1 : Hit(p); if (i != _hot || hc != _hotCol) { _hot = i; _hotCol = hc; InvalidateVisual(); }
        }
        protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); if (_hot >= 0 || _hotCol >= 0) { _hot = _hotCol = -1; InvalidateVisual(); } }
        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e); if (_bar) { _bar = false; e.Pointer.Capture(null); return; } if (_resize > 0) { _resize = -1; e.Pointer.Capture(null); if (_colW != null) Kit.Set("ex.cols", string.Join(",", _colW.Select(x => x.ToString("0", CultureInfo.InvariantCulture)))); return; } if (_band != null) { _band = null; e.Pointer.Capture(null); _cur = _l.FindIndex(_sel.Contains) is >= 0 and var c0 ? c0 : _cur; _from = _cur; InvalidateVisual(); Changed?.Invoke(); return; }
            if (e.InitialPressMouseButton != MouseButton.Left || Drag.Now != null) return; int i = _pressed; _pressed = -1; if (i < 0 || i >= _l.Count || Hit(e.GetPosition(this)) != i) return; if (e.KeyModifiers == KeyModifiers.Control) { _sel.Remove(_l[i]); InvalidateVisual(); Changed?.Invoke(); } else { if (_sel.Count > 1) Go(i, 0); else if (_wasOnly && NameRect(i).Contains(e.GetPosition(this))) _slow.Start(); }
        }
        protected override void OnPointerWheelChanged(PointerWheelEventArgs e) { if (e.KeyModifiers == KeyModifiers.Control) { Zoom?.Invoke(e.Delta.Y > 0 ? -1 : 1); e.Handled = true; return; } double was = _off; _off -= (e.Delta.Y != 0 ? e.Delta.Y : e.Delta.X) * (Side_ ? Cell.Width / 2 : Math.Min(Room * 0.8, Px(_v) > 0 ? Cell.Height * 0.6 : Row * 3)); Clamp(); if (_off != was) { if (_naming != null) PlaceName(); InvalidateVisual(); } e.Handled = true; }

        // ── 이름 적기 ──
        Rect NameRect(int i) { var r = At(i); int px = Px(_v); if (px > 0) return new Rect(r.X + 6, r.Y + px + 14, r.Width - 12, r.Height - px - 16); double x = _v switch { GridView.Tiles => 58, GridView.Content => 58, _ => 32 }; double w = _v == GridView.Details ? Cols[0] - x - 4 : _v == GridView.Content ? r.Width * 0.5 : r.Width - x - 6; return _v is GridView.Tiles or GridView.Content ? new Rect(r.X + x, r.Y + 8, w, Row - 4) : new Rect(r.X + x, r.Y, Math.Max(40, w), r.Height); }
        public void Rename(Entry e)
        {
            int i = _l.IndexOf(e); if (i < 0 || Trash) return; EndName(false); Show(i); _naming = e; _name = new TInput(100, null, e.Name) { Width = double.NaN, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch, MinHeight = 0, Padding = new Thickness(5, 1), Background = T.Surface }; _name.KeyDown += (s, k) => { if (k.Key == Key.Enter) { k.Handled = true; EndName(true); Focus(); } else if (k.Key == Key.Escape) { k.Handled = true; EndName(false); Focus(); } else if (k.Key == Key.Tab) { k.Handled = true; int at = _l.IndexOf(_naming); EndName(true); int to = at + (k.KeyModifiers == KeyModifiers.Shift ? -1 : 1); if (to >= 0 && to < _l.Count) { Go(to, 0); Rename(_l[to]); } } };
            var box = _name; box.LostFocus += (s, k) => Dispatcher.UIThread.Post(() => { if (_name == box && TopLevel.GetTopLevel(this) is Window { IsActive: true }) EndName(true); }); LogicalChildren.Add(_name); VisualChildren.Add(_name); PlaceName(); Dispatcher.UIThread.Post(() => { if (_name != box) return; box.Focus(); string x = VItem.ExtOf(e.Name); box.SelectionStart = 0; box.SelectionEnd = e.Dir || x.Length == 0 ? e.Name.Length : e.Name.Length - x.Length - 1; }, DispatcherPriority.Loaded);
        }
        void PlaceName() { if (_naming == null || _name == null) return; int i = _l.IndexOf(_naming); if (i < 0) return; var r = NameRect(i); double h = Math.Max(T.FontSize + 12, Math.Min(r.Height, T.FontSize + 14)); _name.Measure(new Size(r.Width, h)); _name.Arrange(new Rect(r.X, Px(_v) > 0 ? r.Y : r.Y + (r.Height - h) / 2, r.Width, h)); }
        void EndName(bool ok) { if (_naming == null) return; var e = _naming; string n = (_name.Text ?? "").Trim(); var b = _name; bool had = b.IsKeyboardFocusWithin; _naming = null; _name = null; VisualChildren.Remove(b); LogicalChildren.Remove(b); if (had) Focus(); InvalidateVisual(); if (ok && n.Length > 0 && n != e.Name) Named?.Invoke(e, n); NamingEnd?.Invoke(); }

        // ── 그리기 ──
        static FormattedText Ft(string s, double size, IBrush b, double w, int lines = 1, TextAlignment al = TextAlignment.Left) { var f = Ink.Ft(s, size, b); f.MaxTextWidth = Math.Max(8, w); f.MaxLineCount = lines; f.Trimming = TextTrimming.CharacterEllipsis; f.TextAlignment = al; return f; }
        string TypeOf(Entry e) => e.Dir || e.St.IsDir ? I18n.T("폴더") : I18n.T(Icons.Type(VItem.ExtOf(e.Name))); string SizeOf(Entry e) => e.Dir || e.St.IsDir ? "" : e.St.IsLink ? I18n.T("링크") : Kit.Size(e.St.Size); string When(Entry e) => (Trash ? e.When : e.St.Time).ToString("yyyy-MM-dd HH:mm");
        void Pic(DrawingContext g, Entry e, Rect r, int px) { var b = px >= 32 ? Thumbs.Get(e, px, Far, Again) : null; if (b == null) { Glyph.Draw(g, e, r); return; } double k = Math.Min(1, Math.Min(r.Width / b.Size.Width, r.Height / b.Size.Height)), w = b.Size.Width * k, h = b.Size.Height * k; g.DrawImage(b, new Rect(r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h)); }
        public override void Render(DrawingContext g)
        {
            g.FillRectangle(T.Surface, new Rect(Bounds.Size)); int n = _l.Count, per = Per; var c = Cell; double step = Side_ ? c.Width : c.Height; int a = Math.Max(0, (int)((_off - 4) / step) * per), b = Math.Min(n, ((int)((_off + Room) / step) + 1) * per); var cols = Cols; int px = Px(_v);
            if (n == 0) { var t = Ft(I18n.T(Empty), T.FontSize, T.SubText, Math.Max(60, Bounds.Width - 40), 3, TextAlignment.Center); g.DrawText(t, new Point(20, Head + 36)); }
            using (g.PushClip(new Rect(0, Head, Bounds.Width, Math.Max(0, Bounds.Height - Head)))) for (int i = a; i < b; i++)
            {
                var e = _l[i]; var r = At(i); bool on = _sel.Contains(e), dim = e.Name[0] == '.' || Cut.Contains(e.Path); var box = px > 0 ? r.Deflate(new Thickness(5, 2)) : per == 1 ? new Rect(r.X + 4, r.Y, r.Width - 4, r.Height) : r.Deflate(new Thickness(1, 0)); if (on || i == _hot || i == _drop) g.DrawRectangle(on || i == _drop ? T.Marker : T.Hover, i == _drop ? new Pen(T.Accent, 1.5) : null, box, 4, 4); if (i == _cur && IsFocused) g.DrawRectangle(null, new Pen(T.Accent, 1), box.Deflate(0.5), 4, 4);
                using (g.PushOpacity(dim ? 0.55 : 1))
                {
                    bool nm = e == _naming; if (px > 0) { Pic(g, e, new Rect(r.X + (r.Width - px) / 2, r.Y + 8, px, px), px); if (!nm) g.DrawText(Ft(Safe.Show(e.Name), T.FontSize, T.Text, r.Width - 16, 2, TextAlignment.Center), new Point(r.X + 8, r.Y + px + 13)); continue; }
                    if (_v is GridView.Tiles or GridView.Content)
                    {
                        Pic(g, e, new Rect(r.X + 10, r.Y + (r.Height - 40) / 2, 40, 40), 48); double tx = r.X + 60, tw = _v == GridView.Content ? r.Width * 0.5 : r.Width - 68; if (!nm) g.DrawText(Ft(Safe.Show(e.Name), T.FontSize, T.Text, tw), new Point(tx, r.Y + 10)); if (_v == GridView.Tiles) g.DrawText(Ft(TypeOf(e) + (SizeOf(e) is { Length: > 0 } z ? " · " + z : ""), T.Small, T.SubText, tw), new Point(tx, r.Y + 32)); else { g.DrawText(Ft(TypeOf(e), T.Small, T.SubText, tw), new Point(tx, r.Y + 31)); double rx = r.X + r.Width * 0.62; g.DrawText(Ft(I18n.T("수정한 날짜") + ": " + When(e), T.Small, T.SubText, r.Width * 0.36), new Point(rx, r.Y + 11)); if (SizeOf(e) is { Length: > 0 } z2) g.DrawText(Ft(I18n.T("크기") + ": " + z2, T.Small, T.SubText, r.Width * 0.36), new Point(rx, r.Y + 31)); g.FillRectangle(T.Border, new Rect(r.X + 10, r.Bottom - 1, r.Width - 14, 1)); }
                        continue;
                    }
                    Glyph.Draw(g, e, new Rect(r.X + 9, r.Y + (r.Height - 18) / 2, 18, 18)); double nw = _v == GridView.Details ? cols[0] - 36 : r.Width - 38; void Put(string s, double x, double w, IBrush q, bool right = false) { if (s.Length == 0 || w < 20) return; var t = Ft(s, T.FontSize, q, w); g.DrawText(t, new Point(right ? x + w - Math.Min(w, t.Width) : x, r.Y + (r.Height - t.Height) / 2)); }
                    if (!nm) Put(e.Name, r.X + 33, nw, T.Text); if (_v != GridView.Details) continue; double at = cols[0]; if (cols[1] > 0) Put(When(e), at + 8, cols[1] - 12, T.SubText); at += cols[1]; if (cols[2] > 0) Put(Trash ? e.From == null ? "" : KitWindow.Tilde(System.IO.Path.GetDirectoryName(e.From)) : TypeOf(e), at + 8, cols[2] - 12, T.SubText); at += cols[2]; if (cols[3] > 0) Put(SizeOf(e), at + 4, cols[3] - 12, T.SubText, true);
                }
            }
            if (Head > 0) { g.FillRectangle(T.Surface2, new Rect(0, 0, Bounds.Width, Head)); double x = 0; for (int i = 0; i < 4; i++) { if (cols[i] <= 0) continue; if (_hotCol == i) g.FillRectangle(T.Hover, new Rect(x, 0, cols[i], Head)); bool on = ColId[i] == SortBy; var t = Ft(I18n.T(ColName[i]), T.Small, on ? T.Accent : T.SubText, cols[i] - 24); double tx = i == 3 ? x + cols[i] - 12 - t.Width : x + (i == 0 ? 10 : 8); g.DrawText(t, new Point(tx, (Head - t.Height) / 2)); if (on) Ink.Icon(g, Desc ? "down" : "up", i == 3 ? tx - 14 : tx + t.Width + 4, Head / 2 - 5, 10, T.Accent); if (i > 0) g.FillRectangle(T.Border, new Rect(x, 6, 1, Head - 12)); x += cols[i]; } g.FillRectangle(T.Border, new Rect(0, Head - 1, Bounds.Width, 1)); }
            if (_band is { } q0 && _bandAt is { } q1) { double ox = Side_ ? _off : 0, oy = Side_ ? 0 : _off; var r = new Rect(new Point(Math.Min(q0.X, q1.X) - ox, Math.Min(q0.Y, q1.Y) - oy), new Point(Math.Max(q0.X, q1.X) - ox, Math.Max(q0.Y, q1.Y) - oy)); using (g.PushOpacity(0.18)) g.FillRectangle(T.Accent, r); g.DrawRectangle(null, new Pen(T.Accent, 1), r); }
            if (Max > 0) { double room = Side_ ? Bounds.Width : Room, h = Math.Max(30, room * room / Full), y = (room - h) * _off / Max; g.DrawRectangle(T.InputBorder, null, Side_ ? new Rect(y, Bounds.Height - 8, h, 5) : new Rect(Bounds.Width - 8, Head + y, 5, h), 2.5, 2.5); }
        }
        protected override void OnGotFocus(FocusChangedEventArgs e) { base.OnGotFocus(e); InvalidateVisual(); } protected override void OnLostFocus(FocusChangedEventArgs e) { base.OnLostFocus(e); InvalidateVisual(); }
    }
}
