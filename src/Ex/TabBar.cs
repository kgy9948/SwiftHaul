// SwiftExplorer 의 탭 줄 (제목 표시줄 안): 고르기 · 여러 개 고르기 · 끌어 옮기기 · 떼어 새 창 · 다른 창에 붙이기 · 가장자리에 놓아 나누기 · 파일을 탭에 놓기
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using NowKit;
using NowKit.UI;

namespace MapNow
{
    sealed class TabBar : Control
    {
        readonly Explorer _x; readonly List<Rectangle> _r = new List<Rectangle>(); Rectangle _plus, _more; int _hot = -1, _off, _anchor = -1, _dropAt = -1; bool _hotX; readonly ToolTip _tt = new ToolTip { InitialDelay = 500 }; readonly System.Windows.Forms.Timer _hold = new System.Windows.Forms.Timer { Interval = 650 };
        public static readonly Color[] Colors = { Color.Empty, Color.FromArgb(226, 76, 76), Color.FromArgb(230, 145, 50), Color.FromArgb(214, 180, 40), Color.FromArgb(70, 170, 90), Color.FromArgb(50, 140, 220), Color.FromArgb(150, 95, 215), Color.FromArgb(215, 90, 160) }; static readonly string[] ColorNames = { "색 없음", "빨강", "주황", "노랑", "초록", "파랑", "보라", "분홍" };
        public TabBar(Explorer x)
        {
            _x = x; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); SetStyle(ControlStyles.Selectable, false); AllowDrop = true; AccessibleRole = AccessibleRole.PageTabList; AccessibleName = I18n.T("탭"); _hold.Tick += (s, e) => { _hold.Stop(); if (_dropAt >= 0) _x.Select(_dropAt, false); }; Disposed += (s, e) => { _hold.Dispose(); _tt.Dispose(); EndDrag(); };
        }
        List<ExTab> L => _x.W.Tabs; int Wide(int i) => L[i].Pin ? T.Dpi(44) : _w; int _w;
        /// <summary>자리 다시 셈: 보는 탭이 늘 보이게</summary>
        void Lay()
        {
            _r.Clear(); int tail = T.Dpi(34 + 30), room = Math.Max(1, Width - tail - T.Dpi(6)), pins = _x.W.Pins, rest = L.Count - pins; _w = rest == 0 ? T.Dpi(120) : Math.Max(T.Dpi(72), Math.Min(T.Dpi(230), (room - pins * T.Dpi(44)) / rest)); int total = pins * T.Dpi(44) + rest * _w; if (total <= room) _off = 0; else { int a = 0; for (int i = 0; i < _x.W.Cur; i++) a += Wide(i); _off = Math.Max(0, Math.Min(total - room, _off)); if (a < _off) _off = a; if (a + Wide(_x.W.Cur) > _off + room) _off = a + Wide(_x.W.Cur) - room; }
            int x = T.Dpi(6) - _off; for (int i = 0; i < L.Count; i++) { _r.Add(new Rectangle(x, T.Dpi(5), Wide(i) - T.Dpi(2), Height - T.Dpi(5))); x += Wide(i); } x = Math.Min(x, room + T.Dpi(6)); _plus = new Rectangle(x + T.Dpi(2), T.Dpi(7), T.Dpi(28), Height - T.Dpi(12)); _more = new Rectangle(_plus.Right + T.Dpi(2), _plus.Y, T.Dpi(26), _plus.Height);
        }
        public void Moved() { if (IsDisposed) return; Lay(); Invalidate(); } protected override void OnResize(EventArgs e) { base.OnResize(e); Lay(); }
        internal Rectangle At(int i) { Lay(); return _r[i]; } internal Rectangle Plus { get { Lay(); return _plus; } } internal Rectangle More { get { Lay(); return _more; } }
        protected override void OnPaint(PaintEventArgs e)
        {
            Lay(); var t = T.Cur; var g = e.Graphics; g.Clear(t.TitleBar); Theme.HQ(g); int room = _plus.X; const TextFormatFlags F = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.PreserveGraphicsClipping; g.SetClip(new Rectangle(0, 0, room, Height)); using (var mdl = new Font("Segoe MDL2 Assets", T.Pt(8.5f))) using (var mds = new Font("Segoe MDL2 Assets", T.Pt(6.5f)))
            {
                for (int i = 0; i < L.Count; i++)
                {
                    var b = L[i]; var r = _r[i]; if (r.Right < 0 || r.X > room) continue; bool on = i == _x.W.Cur; if (on || i == _hot || b.Picked || i == _dropAt) using (var p = Theme.RoundRect(new RectangleF(r.X, r.Y, r.Width, r.Height + T.Dpi(8)), T.Dpi(7))) using (var br = new SolidBrush(i == _dropAt ? Kit.Mix(t.TitleBar, t.Accent, 0.4) : on ? t.Surface : b.Picked ? Kit.Mix(t.TitleBar, t.Accent, t.Dark ? 0.3 : 0.2) : Kit.Mix(t.TitleBar, t.Text, 0.07))) { g.FillPath(br, p); if (b.Picked && on) using (var pen = new Pen(t.Accent)) g.DrawPath(pen, p); }
                    if (b.Color > 0 && b.Color < Colors.Length) using (var br = new SolidBrush(Colors[b.Color])) g.FillRectangle(br, r.X + T.Dpi(8), r.Y + T.Dpi(1), r.Width - T.Dpi(16), T.Dpi(3)); int z = T.Dpi(16), ix = b.Pin ? r.X + (r.Width - z) / 2 : r.X + T.Dpi(10); Image ic = Vfs.KindOf(b.Loc) == Place.Local ? Icons.Get(new VItem { Name = Vfs.Title(b.Loc), Path = b.Loc, Dir = true }, false) : null; var ir = new Rectangle(ix, r.Y + (r.Height - z) / 2, z, z);
                    if (ic != null) g.DrawImage(ic, ir); else TextRenderer.DrawText(g, Glyph(b.Loc), mdl, Rectangle.Inflate(ir, 4, 4), on ? t.Accent : t.SubText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping); if (b.Pin) continue; bool x = on || i == _hot; TextRenderer.DrawText(g, b.Title, t.Font, new Rectangle(ir.Right + T.Dpi(6), r.Y, r.Right - ir.Right - T.Dpi(x ? 30 : 12), r.Height), on ? t.Text : t.SubText, F);
                    if (x) { var c = Cross(i); if (i == _hot && _hotX) using (var p = Theme.RoundRect(c, T.Dpi(4))) using (var br = new SolidBrush(Kit.Mix(on ? t.Surface : t.TitleBar, t.Text, 0.14))) g.FillPath(br, p); TextRenderer.DrawText(g, "\uE711", mds, c, t.SubText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping); }
                    if (!on && i + 1 < L.Count && i + 1 != _x.W.Cur && i != _hot && i + 1 != _hot) using (var pen = new Pen(Kit.Mix(t.TitleBar, t.Text, 0.16))) g.DrawLine(pen, r.Right, r.Y + T.Dpi(9), r.Right, r.Bottom - T.Dpi(8));
                }
                g.ResetClip(); foreach (var (q, gl, k) in new[] { (_plus, "\uE710", -2), (_more, "\uE70D", -3) }) { if (_hot == k) using (var p = Theme.RoundRect(q, T.Dpi(5))) using (var br = new SolidBrush(Kit.Mix(t.TitleBar, t.Text, 0.09))) g.FillPath(br, p); TextRenderer.DrawText(g, gl, k == -2 ? mdl : mds, q, t.SubText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding); }
                if (_ins >= 0) { int px = _ins < _r.Count ? _r[_ins].X : _r.Count > 0 ? _r[_r.Count - 1].Right : 0; using (var br = new SolidBrush(t.Accent)) g.FillRectangle(br, Math.Max(0, px - T.Dpi(1)), T.Dpi(6), T.Dpi(3), Height - T.Dpi(10)); }
            }
        }
        internal static string Glyph(string loc) { if (loc.StartsWith("find:")) return "\uE721"; switch (Vfs.KindOf(loc)) { case Place.Home: return "\uE977"; case Place.Bin: return "\uE74D"; case Place.Recent: return "\uE81C"; case Place.Net: return "\uE968"; case Place.Device: return "\uE8EA"; case Place.Archive: return "\uE7B8"; case Place.Set: return "\uE8FD"; case Place.Registry: return "\uE74C"; default: return "\uE8B7"; } }
        Rectangle Cross(int i) { var r = _r[i]; int z = T.Dpi(18); return new Rectangle(r.Right - z - T.Dpi(6), r.Y + (r.Height - z) / 2, z, z); }
        int Hit(Point p) { if (p.X >= _plus.X) return _plus.Contains(p) ? -2 : _more.Contains(p) ? -3 : -1; int i = _r.FindIndex(r => p.X >= r.X && p.X < r.Right + T.Dpi(2)); return i; }
        /// <summary>빈 자리는 제목 표시줄 그대로 (끌어서 창 옮기기 · 두 번 눌러 키우기)</summary>
        protected override void WndProc(ref Message m) { if (m.Msg == 0x84 && _drag == null) { long l = (long)m.LParam; if (Hit(PointToClient(new Point((short)(l & 0xFFFF), (short)(l >> 16 & 0xFFFF)))) == -1) { m.Result = (IntPtr)(-1); return; } } base.WndProc(ref m); }

        // ── 마우스 ──
        ExTab _press, _drag; Point _at; List<ExTab> _group; int _ins = -1; Ghost _ghost, _veil; (Explorer x, int at, (Rectangle r, bool stacked, bool first)? edge)? _to;
        protected override void OnMouseDown(MouseEventArgs e)
        {
            int i = Hit(e.Location); if (e.Button == MouseButtons.Left && i == -2) { _x.NewTab(); return; } if (e.Button == MouseButtons.Left && i == -3) { ListMenu(new Point(_more.X, Height)); return; } if (i < 0) return; var t = L[i]; if (e.Button == MouseButtons.Middle) { _x.Close(new[] { t }, true); return; } if (e.Button == MouseButtons.Right) return; if (e.Button != MouseButtons.Left) return;
            if (!t.Pin && (i == _x.W.Cur || i == _hot) && Cross(i).Contains(e.Location)) { _x.Close(t.Picked && _x.Picked.Count > 1 ? _x.Picked : new List<ExTab> { t }, _x.Picked.Count <= 1); return; }
            if ((ModifierKeys & Keys.Control) != 0) { Pick(i, false); return; } if ((ModifierKeys & Keys.Shift) != 0) { Pick(i, true); return; } if (!t.Picked) _x.Unpick(); _anchor = i; _press = t; _at = e.Location; Capture = true; _x.Select(i);
        }
        internal void Pick(int i, bool range) { if (range) { int a = _anchor < 0 ? _x.W.Cur : _anchor; foreach (var t in L) t.Picked = false; for (int k = Math.Min(a, i); k <= Math.Max(a, i) && k < L.Count; k++) L[k].Picked = true; } else { if (_x.Picked.Count == 0) L[_x.W.Cur].Picked = true; if (L[i] != _x.Now || _x.Picked.Count > 1) L[i].Picked = !L[i].Picked; _anchor = i; } Invalidate(); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_press != null && _drag == null && (Math.Abs(e.X - _at.X) > T.Dpi(8) || Math.Abs(e.Y - _at.Y) > T.Dpi(8))) { _drag = _press; _group = _drag.Picked && _x.Picked.Count > 1 ? _x.Picked : new List<ExTab> { _drag }; } if (_drag != null) { Follow(PointToScreen(e.Location)); return; }
            int h = Hit(e.Location); bool c = h >= 0 && !L[h].Pin && Cross(h).Contains(e.Location); if (h != _hot || c != _hotX) { if (h != _hot) _tt.SetToolTip(this, h >= 0 ? L[h].Title + "\n" + L[h].Loc : h == -2 ? I18n.T("새 탭") + " (Ctrl+T)" : h == -3 ? I18n.T("탭 목록 · 묶음") : ""); _hot = h; _hotX = c; Invalidate(); }
        }
        protected override void OnMouseLeave(EventArgs e) { if (_drag != null) return; _hot = -1; _hotX = false; Invalidate(); }
        /// <summary>끄는 동안: 이 창 · 다른 창의 탭 줄 위면 넣을 자리, 목록의 가장자리면 나눌 자리, 그 밖이면 새 창</summary>
        void Follow(Point p)
        {
            _to = null; foreach (var o in new[] { this._x }.Concat(ExStore.Live.Where(l => l != _x))) { var s = o.Strip; if (s.IsDisposed || !s.Visible) continue; var sr = s.RectangleToScreen(s.ClientRectangle); sr.Inflate(0, o == _x ? T.Dpi(16) : T.Dpi(4)); if (sr.Contains(p)) { _to = (o, s.Slot(s.PointToClient(p).X), null); break; } if (o.Host.Bounds.Contains(p) && _group.Count == 1 && !_drag.St.Dual) { var ed = o.Edge(p); if (ed != null && !(o == _x && L.Count == 1 && _x.Now.St.Dual)) _to = (o, -1, ed); break; } if (o.Host.Bounds.Contains(p)) break; }
            foreach (var o in ExStore.Live) { int n = _to?.x == o && _to?.edge == null ? _to.Value.at : -1; if (o.Strip._ins != n) { o.Strip._ins = n; o.Strip.Invalidate(); } } bool own = _to?.x == _x && _to?.edge == null; if (_ghost == null && !own) _ghost = new Ghost(false, _group.Count > 1 ? I18n.F("탭 {0}개", _group.Count) : _drag.Title); if (_ghost != null) { _ghost.Text_ = (_group.Count > 1 ? I18n.F("탭 {0}개", _group.Count) : _drag.Title) + "  →  " + I18n.T(_to == null ? "새 창" : _to.Value.edge != null ? "나란히 보기" : "여기에 넣기"); _ghost.At(new Rectangle(p.X + T.Dpi(14), p.Y + T.Dpi(12), T.Dpi(280), T.Fh(32)), !own); }
            if (_to?.edge != null) { if (_veil == null) _veil = new Ghost(true, ""); _veil.At(_to.Value.edge.Value.r, true); } else _veil?.At(Rectangle.Empty, false);
        }
        int Slot(int x) { for (int i = 0; i < _r.Count; i++) if (x < _r[i].X + _r[i].Width / 2) return i; return _r.Count; }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            var d = _drag; var g = _group; var p = PointToScreen(e.Location); if (d != null) Follow(p); var to = _to; EndDrag(); _press = null; Capture = false; if (e.Button == MouseButtons.Right) { int i = Hit(e.Location); if (i >= 0) TabMenu(i, e.Location); return; } if (d == null || e.Button != MouseButtons.Left) return;
            if (to == null) { _x.Tear(g, new Point(p.X - T.Dpi(120), p.Y - T.Dpi(16))); return; } if (to.Value.edge is ValueTuple<Rectangle, bool, bool> ed) { to.Value.x.Beside(_x, d, ed.Item2, ed.Item3); return; } int at = to.Value.at; if (to.Value.x == _x) { int from = L.IndexOf(g[0]); if (g.Count == 1) _x.Dock_(_x, d, at > from ? at - 1 : at); else { foreach (var t in g) L.Remove(t); int k = Math.Max(0, Math.Min(L.Count, at)); foreach (var t in g) L.Insert(_x.W.Fit(k++, t.Pin), t); _x.W.Cur = L.IndexOf(d); Moved(); ExStore.Soon(); } return; } foreach (var t in g) to.Value.x.Dock_(_x, t, at++);
        }
        void EndDrag() { _drag = null; _group = null; _to = null; _ghost?.Dispose(); _veil?.Dispose(); _ghost = _veil = null; foreach (var o in ExStore.Live) if (o.Strip != null && o.Strip._ins >= 0) { o.Strip._ins = -1; o.Strip.Invalidate(); } }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (_drag != null && !Capture) { EndDrag(); _press = null; } }
        protected override void OnMouseWheel(MouseEventArgs e) { _x.Select(Math.Max(0, Math.Min(L.Count - 1, _x.W.Cur - Math.Sign(e.Delta))), false); }

        // ── 파일을 탭 위로 ──
        protected override void OnDragOver(DragEventArgs e) { e.Effect = DragDropEffects.None; var p = PointToClient(new Point(e.X, e.Y)); int i = Hit(p); if (i != _dropAt) { _dropAt = i >= 0 ? i : -1; _hold.Stop(); if (i >= 0) _hold.Start(); Invalidate(); } if (i >= 0 && Vfs.Writable(L[i].Loc)) { var f = FileGrid.PathsOf(e.Data); if (f.Length > 0) { var ef = (e.KeyState & 4) != 0 ? DragDropEffects.Move : (e.KeyState & 8) != 0 ? DragDropEffects.Copy : FileGrid.Auto(e.Data, L[i].Loc); e.Effect = (e.AllowedEffect & ef) != 0 ? ef : DragDropEffects.Copy; } } }
        protected override void OnDragLeave(EventArgs e) { _dropAt = -1; _hold.Stop(); Invalidate(); }
        protected override void OnDragDrop(DragEventArgs e) { int i = _dropAt; _dropAt = -1; _hold.Stop(); Invalidate(); if (i < 0 || i >= L.Count) return; var f = FileGrid.PathsOf(e.Data); var ef = e.Effect; var loc = L[i].Loc; if (f.Length > 0 && ef != DragDropEffects.None) BeginInvoke(new Action(() => _x.F.Drop(_x.F.Act, f, loc, ef))); }

        // ── 메뉴 ──
        void TabMenu(int i, Point p)
        {
            var t = L[i]; if (!t.Picked) _x.Unpick(); var g = t.Picked && _x.Picked.Count > 1 ? _x.Picked : new List<ExTab> { t }; bool many = g.Count > 1; var m = _x.F.NewMenu(); ToolStripMenuItem A(string s, Action a, string key = null, bool on = true) { var it = new ToolStripMenuItem(s, null, (x, y) => _x.F.Safe(a)) { ShortcutKeyDisplayString = key, Enabled = on }; m.Items.Add(it); return it; } void Sep() => m.Items.Add(new ToolStripSeparator());
            if (many) { A(I18n.F("탭 {0}개 닫기", g.Count), () => _x.Close(g, true), "Ctrl+W"); A(I18n.T("새 창으로"), () => _x.Tear(g, new Point(_x.Host.Left + T.Dpi(36), _x.Host.Top + T.Dpi(36))), null, g.Count < L.Count); A(I18n.T("묶음으로 저장…"), () => _x.SaveSet(g)); }
            else
            {
                A(I18n.T("새 탭"), _x.NewTab, "Ctrl+T"); A(I18n.T("탭 복제"), () => _x.Add(t.Clone(), i + 1), Explorer.KeyOf("tab.dup")); A(I18n.T(t.Pin ? "고정 풀기" : "고정"), () => { _x.W.Pin(t, !t.Pin); Moved(); ExStore.Soon(); }); A(I18n.T("이름 붙이기…"), () => { var n = Dialogs.Input(_x.Host, I18n.T("탭 이름 (비우면 폴더 이름)"), t.Name); if (n != null) { t.Name = n.Trim(); _x.Titled(); ExStore.Soon(); } }); var cs = A(I18n.T("색"), () => { }); cs.DropDown.Renderer = new TMenuRenderer(); for (int k = 0; k < Colors.Length; k++) { int kk = k; cs.DropDownItems.Add(new ToolStripMenuItem(I18n.T(ColorNames[k]), Dot(Colors[k]), (x, y) => { t.Color = kk; Invalidate(); ExStore.Soon(); }) { Checked = t.Color == k }); }
                Sep(); A(I18n.T("새 창으로"), () => _x.Tear(new[] { t }, new Point(_x.Host.Left + T.Dpi(36), _x.Host.Top + T.Dpi(36))), null, L.Count > 1); if (t == _x.Now && t.St.Dual) A(I18n.T("나누기 풀기"), _x.Join, Explorer.KeyOf("ex.split")); else { A(I18n.T(t == _x.Now ? "오른쪽으로 나누기" : "보는 탭 오른쪽에 나란히"), () => { if (t == _x.Now) _x.Split(false); else _x.Beside(_x, t, false, false); }, t == _x.Now ? Explorer.KeyOf("ex.split") : null, t == _x.Now || !t.St.Dual); A(I18n.T(t == _x.Now ? "아래로 나누기" : "보는 탭 아래에 나란히"), () => { if (t == _x.Now) _x.Split(true); else _x.Beside(_x, t, true, false); }, null, t == _x.Now || !t.St.Dual); }
                string tl = t.Loc.StartsWith("find:") ? ExFind.Base(t.Loc) : t.Loc; bool loc = Vfs.KindOf(tl) == Place.Local;
                Sep(); A(I18n.T("전체 경로 복사"), () => { Clipboard.SetDataObject(tl, true, 5, 60); OpLog.Add(I18n.T("클립보드에 복사했습니다")); }); if (loc) { A(I18n.T("탐색기로 열기"), () => Kit.Open(tl)); m.Items.Add(_x.F.TermMenu(tl)); }
                Sep(); A(I18n.T("탭 닫기"), () => _x.Close(new[] { t }, true), "Ctrl+W"); A(I18n.T("다른 탭 모두 닫기"), () => _x.Close(L.Where(x => x != t).ToList()), null, L.Count > 1); A(I18n.T("오른쪽 탭 모두 닫기"), () => _x.Close(L.Skip(i + 1).ToList()), null, i < L.Count - 1); A(I18n.T("닫은 탭 다시 열기"), _x.Reopen, "Ctrl+Shift+T", ExStore.Closed.Count > 0);
            }
            m.Show(this, p);
        }
        static Bitmap Dot(Color c) { var b = new Bitmap(16, 16); if (c.A > 0) using (var g = Graphics.FromImage(b)) { Theme.HQ(g); using (var br = new SolidBrush(c)) g.FillEllipse(br, 3, 3, 10, 10); } return b; }
        void ListMenu(Point p)
        {
            var m = _x.F.NewMenu(); for (int i = 0; i < L.Count; i++) { int k = i; m.Items.Add(new ToolStripMenuItem((L[i].Title.Length > 60 ? L[i].Title.Substring(0, 60) + "…" : L[i].Title).Replace("&", "&&"), null, (s, e) => _x.Select(k)) { Checked = i == _x.W.Cur, ShortcutKeyDisplayString = i < 8 ? "Ctrl+" + (i + 1) : "" }); } m.Items.Add(new ToolStripSeparator()); Sets(m.Items); m.Items.Add(new ToolStripMenuItem(I18n.T("켤 때 열어 둔 탭 다시 열기"), null, (s, e) => ExStore.Keep = !ExStore.Keep) { Checked = ExStore.Keep }); m.Show(this, p);
        }
        public void SetMenu(Point p) { var m = _x.F.NewMenu(); Sets(m.Items); m.Show(this, p); }
        void Sets(ToolStripItemCollection c)
        {
            c.Add(new ToolStripMenuItem(I18n.T("이 창의 탭들을 묶음으로 저장…"), null, (s, e) => _x.F.Safe(() => _x.SaveSet(L)))); foreach (var n in ExStore.Sets.Keys.OrderBy(x => x)) { var k = n; var it = new ToolStripMenuItem(I18n.F("묶음 열기: {0}", n)) { }; it.DropDown.Renderer = new TMenuRenderer(); it.DropDownItems.Add(I18n.T("여기에 열기"), null, (s, e) => _x.OpenSet(k)); it.DropDownItems.Add(I18n.T("새 창에 열기"), null, (s, e) => { var w = new ExWin(); w.Tabs.AddRange(ExStore.ReadSet(k)); if (w.Tabs.Count == 0) return; ExStore.Torn.Add(w); new ExWindow(w).Show(); }); it.DropDownItems.Add(I18n.T("묶음 지우기"), null, (s, e) => ExStore.SaveSet(k, null)); c.Add(it); }
        }
    }

    /// <summary>끄는 동안 따라다니는 이름표 · 나눌 자리를 비추는 막. 클릭과 포커스를 받지 않음</summary>
    sealed class Ghost : Form
    {
        string _s; readonly bool _veil; public string Text_ { set { if (_s == value) return; _s = value; Invalidate(); } }
        public Ghost(bool veil, string s) { _veil = veil; _s = s; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; BackColor = veil ? T.Cur.Accent : T.Cur.Surface; Opacity = veil ? 0.28 : 0.94; DoubleBuffered = true; }
        protected override bool ShowWithoutActivation => true; protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80 | 0x20 | 0x8 | 0x08000000; return c; } }
        public void At(Rectangle r, bool on) { if (on) { Bounds = r; if (!Visible) Show(); } else if (Visible) Hide(); }
        protected override void OnPaint(PaintEventArgs e) { var t = T.Cur; if (_veil) { using (var p = new Pen(t.Accent, T.Dpi(6))) e.Graphics.DrawRectangle(p, ClientRectangle); return; } TextRenderer.DrawText(e.Graphics, _s, t.Font, Rectangle.Inflate(ClientRectangle, -T.Dpi(10), 0), t.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine); using (var p = new Pen(t.Accent)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1); }
    }
}
