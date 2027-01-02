// 이름 바꾸기의 표: 지금 이름 → 새 이름. 직접 그려서 수만 줄도 바로, 바뀐 글자는 색으로. 끌어서 순서 바꾸기 · 줄 고르기 · 새 이름을 그 자리에서 고치기
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MapNow.Ren;
using NowKit;
using NowKit.UI;

namespace MapNow
{
    sealed class RenameList : Control
    {
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string id);
        readonly VScrollBar _sb = new VScrollBar { Dock = DockStyle.Right, Visible = false, TabStop = false }; List<Item> _v = new List<Item>(); readonly HashSet<Item> _sel = new HashSet<Item>(); int _cur = -1, _anchor, _top, _down = -1, _gap = -1; Point _dp; bool _drag, _late; TextBox _ed; Item _edItem; double _w1 = .42, _w2 = .42; int _split;
        public Func<Item, string> State = i => ""; public bool Dirs; public event Action<Item, string> Typed; public event Action Chosen; public event Action<List<int>, int> Dropped; public Func<Point, ContextMenuStrip> Menu;
        public RenameList()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true); TabStop = true; BackColor = T.Cur.Surface; Font = T.Cur.Font; AccessibleRole = AccessibleRole.List; AccessibleName = I18n.T("이름 바꿀 파일"); Controls.Add(_sb); _sb.ValueChanged += (s, e) => { if (_top != _sb.Value) { _top = _sb.Value; End(true); Invalidate(); } }; _sb.HandleCreated += (s, e) => { if (T.Cur.Dark) SetWindowTheme(_sb.Handle, "DarkMode_Explorer", null); }; Action ic = () => { try { if (IsHandleCreated) BeginInvoke(new Action(Invalidate)); } catch (InvalidOperationException) { } }; Icons.Ready += ic; Disposed += (s, e) => Icons.Ready -= ic;
        }
        int RowH => T.Fh(28); int HeadH => T.Fh(28); int Page => Math.Max(1, (Height - HeadH) / RowH); int AreaW => Width - (_sb.Visible ? _sb.Width : 0);
        public void Set(List<Item> l) { bool same = ReferenceEquals(l, _v); var cur = _cur >= 0 && _cur < _v.Count ? _v[_cur] : null; if (_ed != null && !same) End(false); _v = l; if (_sel.Count > 0) { var h = new HashSet<Item>(l); _sel.RemoveWhere(i => !h.Contains(i)); } _cur = cur == null ? -1 : l.IndexOf(cur); Bars(); Invalidate(); }
        void Bars() { int max = Math.Max(0, _v.Count - Page); _top = Math.Max(0, Math.Min(max, _top)); bool need = max > 0; if (_sb.Visible != need) _sb.Visible = need; if (need) { _sb.Maximum = _v.Count - 1; _sb.LargeChange = Page; if (_sb.Value != _top) _sb.Value = _top; } }
        protected override void OnResize(EventArgs e) { base.OnResize(e); End(true); Bars(); }
        public List<int> Selected => _v.Select((x, i) => (x, i)).Where(z => _sel.Contains(z.x)).Select(z => z.i).ToList(); public int SelectedCount => _sel.Count; public Item Current => _cur >= 0 && _cur < _v.Count ? _v[_cur] : null;
        public void Select(List<int> at) { _sel.Clear(); foreach (int i in at) _sel.Add(_v[i]); if (at.Count > 0) { _cur = at[0]; Show_(_cur); } Invalidate(); Chosen?.Invoke(); }
        public void Show_(int i) { if (i < 0) return; if (i < _top) _top = i; else if (i >= _top + Page) _top = i - Page + 1; Bars(); Invalidate(); }
        /// <summary>다음 문제로 (없으면 false)</summary>
        public bool NextBad() { for (int k = 1; k <= _v.Count; k++) { int i = (Math.Max(0, _cur) + k) % _v.Count; if (_v[i].Bad == null) continue; Select(new List<int> { i }); return true; } return false; }

        int NumW => T.Dpi(18) + TextRenderer.MeasureText(Math.Max(99, _v.Count).ToString(), T.Cur.Small).Width; int W1 => (int)((AreaW - NumW) * (Dirs ? _w1 * .8 : _w1)); int W2 => (int)((AreaW - NumW) * (Dirs ? _w2 * .8 : _w2));
        protected override void OnPaint(PaintEventArgs e)
        {
            var t = T.Cur; var g = e.Graphics; g.Clear(t.Surface); int nw = NumW, w1 = W1, w2 = W2, aw = AreaW, x1 = nw, x2 = nw + w1, x3 = x2 + w2, x4 = Dirs ? x3 + (aw - x3) / 2 : aw; using (var b = new SolidBrush(t.Surface2)) g.FillRectangle(b, 0, 0, aw, HeadH); using (var p = new Pen(t.Border)) { g.DrawLine(p, 0, HeadH - 1, aw, HeadH - 1); foreach (int x in Dirs ? new[] { x2, x3, x4 } : new[] { x2, x3 }) g.DrawLine(p, x - 1, T.Dpi(5), x - 1, HeadH - T.Dpi(6)); }
            const TextFormatFlags F = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis; void Hd(string s, int x, int w) => TextRenderer.DrawText(g, I18n.T(s), t.Small, new Rectangle(x + T.Dpi(8), 0, w - T.Dpi(12), HeadH), t.SubText, F); Hd("지금 이름", x1, w1); Hd("새 이름", x2, w2); Hd("상태", x3, x4 - x3); if (Dirs) Hd("폴더", x4, aw - x4);
            if (_v.Count == 0) TextRenderer.DrawText(g, I18n.T("이름을 바꿀 파일이나 폴더를 여기에 끌어다 놓으세요."), t.Font, new Rectangle(T.Dpi(20), HeadH, aw - T.Dpi(40), Math.Min(Height - HeadH, T.Dpi(260))), t.SubText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            for (int k = 0; k <= Page; k++)
            {
                int i = _top + k; if (i >= _v.Count) break; var it = _v[i]; var r = new Rectangle(0, HeadH + k * RowH, aw, RowH); bool sel = _sel.Contains(it); var bg = sel ? Kit.Mix(t.Surface, t.Accent, t.Dark ? .30 : .16) : i % 2 == 1 ? Kit.Mix(t.Surface, t.Surface2, .5) : t.Surface; using (var b = new SolidBrush(bg)) g.FillRectangle(b, r);
                TextRenderer.DrawText(g, (i + 1).ToString(), t.Small, new Rectangle(0, r.Y, nw - T.Dpi(6), r.Height), t.SubText, TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.NoPrefix); int z = T.Dpi(16); var im = Icons.Get(new VItem { Name = it.Name, Path = it.Path, Dir = it.IsDir }, false); if (im != null) g.DrawImage(im, new Rectangle(x1 + T.Dpi(6), r.Y + (r.Height - z) / 2, z, z));
                TextRenderer.DrawText(g, it.Name, t.Font, new Rectangle(x1 + T.Dpi(28), r.Y, w1 - T.Dpi(32), r.Height), t.Text, F); var nr = new Rectangle(x2 + T.Dpi(8), r.Y, w2 - T.Dpi(12), r.Height); if (it.New != null && it.New != it.Name) Name_(g, it, nr, bg, t); else TextRenderer.DrawText(g, it.New ?? it.Name, t.Font, nr, t.SubText, F);
                var st = State(it); if (st.Length > 0) TextRenderer.DrawText(g, st, it.Bad != null ? t.Bold : t.Small, new Rectangle(x3 + T.Dpi(8), r.Y, x4 - x3 - T.Dpi(10), r.Height), it.Bad != null ? t.Danger : it.Note != null ? Kit.Mix(t.Text, t.Warn, .5) : t.SubText, F); if (Dirs) TextRenderer.DrawText(g, it.Dir, t.Small, new Rectangle(x4 + T.Dpi(8), r.Y, aw - x4 - T.Dpi(10), r.Height), t.SubText, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.PathEllipsis);
                if (i == _cur && Focused) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(r, -1, -1), t.Text, bg); if (_drag && _gap == i) using (var p = new Pen(t.Accent, T.Dpi(2))) g.DrawLine(p, 0, r.Y, aw, r.Y); if (_drag && _gap == i + 1 && i == _v.Count - 1) using (var p = new Pen(t.Accent, T.Dpi(2))) g.DrawLine(p, 0, r.Bottom, aw, r.Bottom);
            }
        }
        static void Name_(Graphics g, Item it, Rectangle r, Color bg, Theme t)
        {
            const TextFormatFlags F = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding; int x = r.X; var hi = it.Bad != null ? t.Danger : t.Accent; if (Kit.Luma(bg) < .5 && Kit.Luma(hi) < .45) hi = Kit.Mix(hi, Color.White, .45); foreach (var (a, n, on) in Diff.Of(it.Name, it.New))
            {
                if (x >= r.Right) return; var s = it.New.Substring(a, n); int w = TextRenderer.MeasureText(g, s, on ? t.Bold : t.Font, new Size(int.MaxValue, r.Height), F).Width; bool cut = x + w > r.Right; var q = new Rectangle(x, r.Y, cut ? r.Right - x : w, r.Height); if (on) { using (var b = new SolidBrush(Kit.Mix(bg, hi, .16))) g.FillRectangle(b, q.X, r.Y + T.Dpi(4), q.Width, r.Height - T.Dpi(8)); } TextRenderer.DrawText(g, s, on ? t.Bold : t.Font, q, on ? hi : t.Text, F | (cut ? TextFormatFlags.EndEllipsis : 0)); x += w;
            }
        }

        int RowAt(int y) { int i = y < HeadH ? -1 : _top + (y - HeadH) / RowH; return i >= 0 && i < _v.Count ? i : -1; }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e); Focus(); End(true); if (e.Y < HeadH) { int x2 = NumW + W1, x3 = x2 + W2; _split = Math.Abs(e.X - x2) < T.Dpi(6) ? 1 : Math.Abs(e.X - x3) < T.Dpi(6) ? 2 : 0; return; } int i = RowAt(e.Y); if (i < 0) { if (_sel.Count > 0) { _sel.Clear(); Invalidate(); Chosen?.Invoke(); } return; } bool c = (ModifierKeys & Keys.Control) != 0, s = (ModifierKeys & Keys.Shift) != 0; _late = false;
            if (e.Button == MouseButtons.Right) { if (!_sel.Contains(_v[i])) { _sel.Clear(); _sel.Add(_v[i]); } _cur = i; } else if (s && _anchor >= 0) Range(i, c); else if (c) { if (!_sel.Add(_v[i])) _sel.Remove(_v[i]); _cur = _anchor = i; } else { if (_sel.Contains(_v[i]) && _sel.Count > 1) _late = true; else { _sel.Clear(); _sel.Add(_v[i]); } _cur = _anchor = i; } if (e.Button == MouseButtons.Left) { _down = i; _dp = e.Location; } Invalidate(); Chosen?.Invoke();
        }
        void Range(int i, bool keep) { if (!keep) _sel.Clear(); _anchor = Math.Min(_anchor, _v.Count - 1); for (int k = Math.Min(i, _anchor); k <= Math.Max(i, _anchor); k++) _sel.Add(_v[k]); _cur = i; }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e); if (_split > 0 && e.Button == MouseButtons.Left) { double k = (double)(e.X - NumW) / Math.Max(1, AreaW - NumW) / (Dirs ? .8 : 1); if (_split == 1) { double sum = _w1 + _w2; _w1 = Math.Max(.1, Math.Min(sum - .1, k)); _w2 = sum - _w1; } else _w2 = Math.Max(.1, Math.Min(.9 - _w1, k - _w1)); Invalidate(); return; }
            if (e.Y < HeadH) { int x2 = NumW + W1, x3 = x2 + W2; Cursor = Math.Abs(e.X - x2) < T.Dpi(6) || Math.Abs(e.X - x3) < T.Dpi(6) ? Cursors.VSplit : Cursors.Default; } else Cursor = Cursors.Default; if (_down < 0 || e.Button != MouseButtons.Left) return; if (!_drag && Math.Abs(e.Y - _dp.Y) > SystemInformation.DragSize.Height * 2) { _drag = true; _late = false; } if (!_drag) return;
            if (e.Y < HeadH + T.Dpi(6) && _top > 0) { _top--; Bars(); } else if (e.Y > Height - T.Dpi(10) && _top + Page < _v.Count) { _top++; Bars(); } int g = Math.Max(0, Math.Min(_v.Count, _top + (e.Y - HeadH + RowH / 2) / RowH)); if (g != _gap) { _gap = g; Invalidate(); }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e); _split = 0; bool d = _drag; _drag = false; int g = _gap; _gap = -1; if (d && _down >= 0 && g >= 0) { _down = -1; var at = Selected; Invalidate(); if (at.Count > 0) Dropped?.Invoke(at, g); return; } if (_late && _down >= 0) { _sel.Clear(); _sel.Add(_v[_down]); Invalidate(); Chosen?.Invoke(); } _down = -1; _late = false; if (e.Button == MouseButtons.Right && Menu != null) Menu(e.Location)?.Show(this, e.Location);
        }
        protected override void OnMouseDoubleClick(MouseEventArgs e) { base.OnMouseDoubleClick(e); int i = RowAt(e.Y); if (i >= 0) { _down = -1; _cur = i; Edit(); } }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); End(true); _top -= Math.Sign(e.Delta) * Math.Max(1, SystemInformation.MouseWheelScrollLines); Bars(); Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); if (_cur < 0 && _v.Count > 0) _cur = 0; Invalidate(); } protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override bool IsInputKey(Keys k) { switch (k & Keys.KeyCode) { case Keys.Up: case Keys.Down: case Keys.Home: case Keys.End: case Keys.PageUp: case Keys.PageDown: return true; } return base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e); if (e.Handled || _v.Count == 0 || e.Alt) return; int n = Math.Max(0, _cur); switch (e.KeyCode) { case Keys.Up: n--; break; case Keys.Down: n++; break; case Keys.Home: n = 0; break; case Keys.End: n = _v.Count - 1; break; case Keys.PageUp: n -= Page; break; case Keys.PageDown: n += Page; break; case Keys.F2: case Keys.Enter: Edit(); e.Handled = true; return; case Keys.A when e.Control: foreach (var i in _v) _sel.Add(i); Invalidate(); Chosen?.Invoke(); e.Handled = true; return; case Keys.Space: if (!_sel.Add(_v[n])) _sel.Remove(_v[n]); Invalidate(); Chosen?.Invoke(); e.Handled = true; return; default: return; }
            n = Math.Max(0, Math.Min(_v.Count - 1, n)); if (e.Shift) Range(n, false); else { if (!e.Control) { _sel.Clear(); _sel.Add(_v[n]); } _cur = _anchor = n; } Show_(n); Chosen?.Invoke(); e.Handled = true;
        }

        // ── 그 자리에서 고치기 ──
        public void Edit()
        {
            var v = Current; if (v == null) return; End(true); Show_(_cur); var t = T.Cur; _edItem = v; _ed = new TextBox { Tag = "raw", Text = v.New ?? v.Name, BorderStyle = BorderStyle.FixedSingle, BackColor = t.Input, ForeColor = t.InputText, Font = t.Font }; _ed.SetBounds(NumW + W1 + T.Dpi(3), HeadH + (_cur - _top) * RowH + 1, W2 - T.Dpi(6), RowH - 2);
            _ed.PreviewKeyDown += (s, e) => { if (e.KeyCode == Keys.Tab) e.IsInputKey = true; }; _ed.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = e.Handled = true; End(false); Focus(); } else if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; End(true); Focus(); } else if (e.KeyCode == Keys.Tab || e.KeyCode == Keys.Down && e.Control || e.KeyCode == Keys.Up && e.Control) { e.SuppressKeyPress = true; int d = e.Shift || e.KeyCode == Keys.Up ? -1 : 1; End(true); int n = _cur + d; if (n >= 0 && n < _v.Count) { _cur = _anchor = n; _sel.Clear(); _sel.Add(_v[n]); BeginInvoke(new Action(Edit)); } } }; _ed.LostFocus += (s, e) => End(true); Controls.Add(_ed); _ed.BringToFront(); _ed.Focus(); int b = Kinds.Split(_ed.Text, v.IsDir).b.Length; _ed.Select(0, b);
        }
        public bool Editing => _ed != null; void End(bool ok) { if (_ed == null) return; var ed = _ed; var v = _edItem; _ed = null; string n = ed.Text.Trim(); Controls.Remove(ed); ed.Dispose(); if (ok && n.Length > 0 && n != (v.New ?? v.Name)) Typed?.Invoke(v, n); }
    }
}
