// 탭 줄: 고르기 · 닫기 · 끌어서 옮기기 · 떼기 · 다른 창에 붙이기 · 가장자리에 놓아 나누기. 누른 채로 창 밖까지 끌 수 있음 (X11 · XWayland 는 누르고 있는 동안 자리를 계속 알려 줌)
using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using MapNow.Find;
using NowKit;
using NowKit.UI;

namespace MapNow
{
    sealed class TabStrip : Control
    {
        readonly Explorer _x; int _hot = -1; bool _hotX; ExTab _down; Point _at; bool _drag; (Explorer x, int at)? _to; public int Mark = -1; int _file = -1; readonly DispatcherTimer _wait = new() { Interval = TimeSpan.FromMilliseconds(650) }; List<ExTab> T_ => _x.Win.Tabs; const double Plus = 34;
        public static readonly string[] Colors = { null, "#E5484D", "#F2801E", "#E2B203", "#3BA55D", "#3B82F6", "#8B5CF6", "#E056A0" }, ColorNames = { "색 없음", "빨강", "주황", "노랑", "초록", "파랑", "보라", "분홍" };
        public TabStrip(Explorer x)
        {
            _x = x; Height = Math.Round(T.FontSize + 24); ClipToBounds = true; T.Changed += InvalidateVisual; DetachedFromVisualTree += (s, e) => T.Changed -= InvalidateVisual; DragDrop.SetAllowDrop(this, true); Menus.Context(this, () => _hot >= 0 && _hot < T_.Count ? _x.TabMenu(T_[_hot]) : _x.ListMenu());
            AddHandler(DragDrop.DragOverEvent, (s, e) => { e.Handled = true; int i = Hit(e.GetPosition(this)); if (i >= T_.Count) i = -1; if (i != _file) { _file = i; _wait.Stop(); if (i >= 0 && i != _x.Win.Cur) _wait.Start(); InvalidateVisual(); } var l = Drag.Now ?? Drag.Files(e); string to = i < 0 ? null : T_[i].Loc; e.DragEffects = to == null || to == Pane_.Trash || l.Count == 0 || l.Any(p => to == p || to.StartsWith(p + "/") || System.IO.Path.GetDirectoryName(p) == to) ? DragDropEffects.None : (e.KeyModifiers & KeyModifiers.Shift) != 0 ? DragDropEffects.Move : DragDropEffects.Copy; });
            AddHandler(DragDrop.DragLeaveEvent, (s, e) => { _file = -1; _wait.Stop(); InvalidateVisual(); }); AddHandler(DragDrop.DropEvent, (s, e) => { e.Handled = true; int i = _file; _file = -1; _wait.Stop(); InvalidateVisual(); if (i >= 0 && i < T_.Count && T_[i].Loc != Pane_.Trash) _x.Drop(Drag.Now ?? Drag.Files(e), T_[i].Loc, (e.KeyModifiers & KeyModifiers.Shift) != 0 ? OpKind.Move : OpKind.Copy); }); _wait.Tick += (s, e) => { _wait.Stop(); if (_file >= 0 && _file < T_.Count) _x.Select(_file, false); };
        }
        double[] Widths() { int pin = _x.Win.Pins, n = T_.Count - pin; double pw = 44, room = Math.Max(40, Bounds.Width - 2 * Plus - pin * pw - 4), w = n == 0 ? 0 : Math.Clamp(room / n, 40, 230); return T_.Select(t => t.Pin ? pw : w).ToArray(); }
        Rect At(int i) { var w = Widths(); double x = 2; for (int k = 0; k < i; k++) x += w[k]; return new Rect(x, 0, i < w.Length ? w[i] : 0, Bounds.Height); } double End => At(T_.Count).X;
        /// <summary>탭 번호 · 개수면 '+' · 그보다 하나 크면 목록 단추 · 없으면 -1</summary>
        int Hit(Point p) { if (p.Y < 0 || p.Y > Bounds.Height) return -1; var w = Widths(); double x = 2; for (int i = 0; i < w.Length; i++) { if (p.X >= x && p.X < x + w[i]) return i; x += w[i]; } return p.X >= x && p.X < x + Plus ? T_.Count : p.X >= x + Plus && p.X < x + 2 * Plus ? T_.Count + 1 : -1; }
        bool OnX(Point p, int i) { if (i < 0 || i >= T_.Count || T_[i].Pin) return false; var r = At(i); return r.Width > 70 && p.X > r.Right - 26 && p.X < r.Right - 4; }
        /// <summary>여기에 놓으면 들어갈 자리</summary>
        public int Slot(Point p) { var w = Widths(); double x = 2; for (int i = 0; i < w.Length; i++) { if (p.X < x + w[i] / 2) return i; x += w[i]; } return w.Length; }
        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e); var p = e.GetCurrentPoint(this); int i = Hit(p.Position); if (p.Properties.IsMiddleButtonPressed) { if (i >= 0 && i < T_.Count) _x.Close(new[] { T_[i] }, true); return; } if (!p.Properties.IsLeftButtonPressed) return; if (i == T_.Count) { _x.NewTab(); return; } if (i == T_.Count + 1) { Menus.Show(this, _x.ListMenu()); return; } if (i < 0) { if (e.ClickCount == 2) _x.NewTab(); return; }
            var t = T_[i]; if (OnX(p.Position, i)) { _x.Close(new[] { t }, true); return; } if (e.KeyModifiers == KeyModifiers.Control) { if (!_x.Now.Picked && _x.Picked.Count == 0) _x.Now.Picked = true; t.Picked = !t.Picked; InvalidateVisual(); return; } if (e.KeyModifiers == KeyModifiers.Shift) { int a = Math.Min(i, _x.Win.Cur), b = Math.Max(i, _x.Win.Cur); for (int k = 0; k < T_.Count; k++) T_[k].Picked = k >= a && k <= b; InvalidateVisual(); return; }
            if (e.ClickCount == 2) { _x.NameTab(t); return; } if (!t.Picked) _x.Unpick(); _x.Select(i); _down = t; _at = p.Position; e.Pointer.Capture(this);
        }
        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e); var p = e.GetPosition(this); if (_down == null) { int i = Hit(p); bool x = OnX(p, i); if (i != _hot || x != _hotX) { _hot = i; _hotX = x; ToolTip.SetTip(this, i >= 0 && i < T_.Count ? T_[i].Dual ? T_[i].Side[0].Loc + "\n" + T_[i].Side[1].Loc : T_[i].Loc : i == T_.Count ? I18n.T("새 탭") + " (Ctrl+T)" : i == T_.Count + 1 ? I18n.T("탭 목록 · 묶음") : null); InvalidateVisual(); } return; }
            if (!_drag) { if (Math.Abs(p.X - _at.X) + Math.Abs(p.Y - _at.Y) < 12) return; _drag = true; Cursor = new Cursor(StandardCursorType.DragMove); } Aim(this.PointToScreen(p));
        }
        /// <summary>끄는 동안: 어느 창의 탭 줄 · 어느 목록의 가장자리 위인지 보여 줌</summary>
        void Aim(PixelPoint s) { _to = null; foreach (var x in Explorer.Live) { x.Hint(null); int m = -1; var q = x.Strip.PointToClient(s); if (_to == null && x.Host.IsVisible && x.Strip.Bounds.WithX(0).WithY(0).Inflate(new Thickness(0, 10)).Contains(q)) { m = x.Strip.Slot(q); _to = (x, m); } if (x.Strip.Mark != m) { x.Strip.Mark = m; x.Strip.InvalidateVisual(); } } if (_to != null) return; foreach (var x in Explorer.Live) if (x.Host.IsVisible && x.Edge(s) is { } g) { x.Hint(g); break; } }
        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e); var t = _down; bool drag = _drag; if (t == null) return; var s = this.PointToScreen(e.GetPosition(this)); Stop(e.Pointer); if (!drag) return; if (_to is { } to) { if (to.x == _x) { int i = T_.IndexOf(t); _x.Reorder(t, to.at > i ? to.at - 1 : to.at); } else to.x.Dock_(_x, t, to.at); return; }
            foreach (var x in Explorer.Live) if (x.Host.IsVisible && x.Edge(s) is { } g) { x.Beside(_x, t, g.stacked, g.first); return; } if (Explorer.Live.Any(x => x.Host.IsVisible && x.Inside(s))) return; _x.Tear(_x.Picked.Count > 1 && t.Picked ? _x.Picked : new List<ExTab> { t }, new PixelPoint(s.X - 80, s.Y - 16));
        }
        void Stop(IPointer p) { _down = null; _drag = false; _hot = -1; Cursor = Cursor.Default; p?.Capture(null); foreach (var x in Explorer.Live) { x.Hint(null); x.Strip.Mark = -1; x.Strip.InvalidateVisual(); } } protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) { base.OnPointerCaptureLost(e); if (_down != null) { _to = null; Stop(null); } }
        protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); if (_down == null && _hot >= 0) { _hot = -1; InvalidateVisual(); } } protected override void OnPointerWheelChanged(PointerWheelEventArgs e) { _x.Step(e.Delta.Y > 0 ? -1 : 1); e.Handled = true; }
        static readonly Entry Dir = new() { Name = "x", Dir = true };
        public override void Render(DrawingContext g)
        {
            g.FillRectangle(T.Sidebar, new Rect(Bounds.Size)); double h = Bounds.Height; g.FillRectangle(T.Border, new Rect(0, h - 1, Bounds.Width, 1)); for (int i = 0; i < T_.Count; i++)
            {
                var t = T_[i]; var r = At(i); bool on = i == _x.Win.Cur; var box = new Rect(r.X + 1, 5, Math.Max(4, r.Width - 2), h - 5); if (on) { g.DrawRectangle(T.Window, new Pen(T.Border, 1), new RoundedRect(box.WithHeight(h + 4), 7)); g.FillRectangle(T.Window, new Rect(box.X + 1, h - 1, box.Width - 2, 1)); } else if (i == _hot || i == _file || t.Picked) g.DrawRectangle(t.Picked ? T.Marker : T.Hover, null, new Rect(box.X, box.Y, box.Width, box.Height - 4), 6, 6); else if (i > 0 && i - 1 != _x.Win.Cur && i - 1 != _hot) g.FillRectangle(T.Border, new Rect(r.X, 13, 1, h - 23)); if (t.Color > 0) g.DrawRectangle(new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse(Colors[t.Color])), null, new Rect(box.X + 8, 6, Math.Max(4, box.Width - 16), 3), 1.5, 1.5);
                double x = r.X + (t.Pin ? (r.Width - 17) / 2 : 11), y = (h - 17) / 2 + 2; if (t.Loc == Pane_.Trash) Ink.Icon(g, "trash", x, y, 16, T.SubText); else if (t.Loc == Kit.Home) Ink.Icon(g, "home", x, y, 16, T.SubText); else if (t.Loc == "/") Ink.Icon(g, "disk", x, y, 16, T.SubText); else Glyph.Draw(g, Dir, new Rect(x, y, 17, 17)); if (t.Pin) continue; bool cl = r.Width > 70 && (on || i == _hot); double w = r.Width - 36 - (cl ? 26 : 8); if (w > 12) { var f = Ink.Ft(t.Title, T.FontSize, on ? T.Text : T.SubText); f.MaxTextWidth = w; f.MaxLineCount = 1; f.Trimming = TextTrimming.CharacterEllipsis; g.DrawText(f, new Point(r.X + 34, (h - f.Height) / 2 + 2)); }
                if (cl) { if (i == _hot && _hotX) g.DrawRectangle(T.Pressed, null, new Rect(r.Right - 27, h / 2 - 8, 20, 20), 4, 4); Ink.Icon(g, "close", r.Right - 23, h / 2 - 4, 12, T.SubText); }
            }
            double e = End; for (int k = 0; k < 2; k++) { if (_hot == T_.Count + k) g.DrawRectangle(T.Hover, null, new Rect(e + k * Plus + 3, 7, Plus - 6, h - 13), 5, 5); Ink.Icon(g, k == 0 ? "plus" : "down", e + k * Plus + 10, h / 2 - 6, 14, T.SubText); } if (Mark >= 0) g.FillRectangle(T.Accent, new Rect(Math.Max(1, At(Mark).X - 1), 4, 3, h - 8));
        }
    }
}
