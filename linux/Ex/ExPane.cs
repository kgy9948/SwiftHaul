// 폴더 하나가 보이는 칸(ExPane)과 왼쪽의 폴더 나무(NavTree)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using MapNow.Find;
using NowKit;
using NowKit.UI;
using Path = System.IO.Path;

namespace MapNow
{
    /// <summary>길: 조각을 누르면 그 폴더로, 빈 곳을 누르면 직접 적음</summary>
    sealed class Crumbs : Border
    {
        readonly Action<string> _go; readonly StackPanel _row = new() { Orientation = Avalonia.Layout.Orientation.Horizontal }; readonly TInput _in = new(100) { Width = double.NaN, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch, IsVisible = false }; readonly Panel _clip; string _loc = ""; readonly Action _back;
        public Crumbs(Action<string> go, Action back)
        {
            _go = go; _back = back; Background = T.Input; Cursor = new Cursor(StandardCursorType.Ibeam); _clip = new Panel { ClipToBounds = true, Children = { _row } }; _row.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left; Child = new Panel { Children = { _clip, _in } }; PointerPressed += (s, e) => { if (!e.Handled && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && !_in.IsVisible) { e.Handled = true; Edit(); } }; _clip.SizeChanged += (s, e) => Fit();
            _in.KeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; string p = (_in.Text ?? "").Trim(); End(); if (p.Length > 0) _go(Full(p)); _back(); } else if (e.Key == Key.Escape) { e.Handled = true; End(); _back(); } }; _in.LostFocus += (s, e) => End();
        }
        /// <summary>적은 것을 경로로: ~ · file:// · 상대 경로 · 휴지통</summary>
        string Full(string p) { if (p == I18n.T("휴지통") || p == Pane_.Trash) return Pane_.Trash; if (p.StartsWith("file://")) try { return new Uri(p).LocalPath; } catch (UriFormatException) { } if (p == "~" || p.StartsWith("~/")) p = Kit.Home + p.Substring(1); return Path.GetFullPath(p, _loc == Pane_.Trash || _loc.Length == 0 ? "/" : _loc); }
        public void Edit() { _in.Text = _loc == Pane_.Trash ? I18n.T("휴지통") : _loc; _clip.IsVisible = false; _in.IsVisible = true; Dispatcher.UIThread.Post(() => { _in.Focus(); _in.SelectAll(); }, DispatcherPriority.Loaded); } void End() { if (!_in.IsVisible) return; _in.IsVisible = false; _clip.IsVisible = true; }
        public void Set(string loc)
        {
            _loc = loc; End(); _row.Children.Clear(); void Add(string name, string to, string icon, bool last) { if (_row.Children.Count > 0) _row.Children.Add(new TIcon("right", 11, T.SubText) { Margin = new Thickness(1, 0), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center }); var t = new TextBlock { Text = name, FontSize = T.FontSize, Foreground = T.Text, FontWeight = last ? FontWeight.SemiBold : FontWeight.Normal, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center }; Control c = icon == null ? t : L.Row(new TIcon(icon, 16, T.SubText), t); var b = new Border { Background = T.Clear, CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 3), Child = c, Cursor = new Cursor(StandardCursorType.Hand) }; b.PointerEntered += (s, e) => b.Background = T.Hover; b.PointerExited += (s, e) => b.Background = T.Clear; b.PointerPressed += (s, e) => { if (e.GetCurrentPoint(b).Properties.IsLeftButtonPressed) e.Handled = true; }; b.PointerReleased += (s, e) => { if (e.InitialPressMouseButton == MouseButton.Left) { e.Handled = true; _go(to); } }; _row.Children.Add(b); }
            if (loc == Pane_.Trash) { Add(I18n.T("휴지통"), loc, "trash", true); return; } bool home = loc == Kit.Home || loc.StartsWith(Kit.Home + "/"); string at = home ? Kit.Home : "/"; Add(I18n.T(home ? "홈" : "컴퓨터"), at, home ? "home" : "disk", loc == at); var parts = loc.Substring(home ? at.Length : 0).Split('/', StringSplitOptions.RemoveEmptyEntries); for (int i = 0; i < parts.Length; i++) { at = Path.Combine(at, parts[i]); Add(parts[i], at, null, i == parts.Length - 1); } Dispatcher.UIThread.Post(Fit, DispatcherPriority.Loaded);
        }
        /// <summary>좁으면 앞쪽을 가림: 지금 폴더의 이름이 늘 보이게</summary>
        void Fit() { double over = _row.DesiredSize.Width - _clip.Bounds.Width; _row.RenderTransform = over > 0 ? new TranslateTransform(-over, 0) : null; }
    }

    sealed class ExPane : DockPanel, IFolder
    {
        public readonly FileView View = new(); readonly Explorer _x; public FTab Tab { get; private set; } public readonly Crumbs Path_; readonly TextBlock _foot = new() { FontSize = T.Small, Foreground = T.SubText, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center }; readonly Border _head, _line; readonly int _id = Pane.NewId(); readonly DispatcherTimer _soon = new() { Interval = TimeSpan.FromMilliseconds(250) }; int _gen; List<Entry> _all = new(); string _want, _filter = "", _name; long _dev, _free = -1; bool _reading;
        public ExPane(Explorer x)
        {
            _x = x; Path_ = new Crumbs(p => Go(p), () => View.Focus()) { Padding = new Thickness(6, 2) }; Path_.Background = T.Surface; _head = new Border { Child = Path_, BorderBrush = T.Border, BorderThickness = new Thickness(0, 0, 0, 1) }; SetDock(_head, Dock.Top); _line = new Border { Background = T.Surface2, Height = 26, Padding = new Thickness(12, 0), Child = _foot }; SetDock(_line, Dock.Bottom); Children.Add(_head); Children.Add(_line); Children.Add(View);
            View.Changed += Foot; View.Pressed_ += () => _x.Activate(this); View.GotFocus += (s, e) => _x.Activate(this); View.Opened += (e, m) => { if (m == KeyModifiers.Control && e.Dir) _x.Add(e.Path, false); else if (m == KeyModifiers.Shift && e.Dir) _x.NewWindow(e.Path); else { var l = View.Chosen; if (l.Count > 1 && l.Contains(e)) foreach (var y in l.Take(20)) { if (y.Dir) _x.Add(y.Path, false); else Open(y); } else Open(e); } }; View.KeyFirst = (k, m) => _x.Key(this, k, m); View.SortWant += Sort; View.Zoom += d => _x.SetView((GridView)Math.Clamp((int)Tab.View + d, 0, 7)); View.Named += Named; View.NamingEnd += () => { if (_late) { _late = false; Later(); } };
            View.PointerReleased += (s, e) => { if (e.InitialPressMouseButton == MouseButton.XButton1) { e.Handled = true; Back(); } else if (e.InitialPressMouseButton == MouseButton.XButton2) { e.Handled = true; Forward(); } };
            Menus.Context(View, () => { _x.Activate(this); return _x.Menu(this); }); Drag.From(View, o => View.OnItem && !View.Naming, () => InTrash ? null : Explorer.DragOut(View.Chosen)); DragDrop.SetAllowDrop(View, true); View.AddHandler(DragDrop.DragOverEvent, Over); View.AddHandler(DragDrop.DragLeaveEvent, (s, e) => View.Mark(null)); View.AddHandler(DragDrop.DropEvent, Dropped);
            _soon.Tick += (s, e) => { _soon.Stop(); if (View.Naming) { _late = true; return; } Load(false); }; AttachedToVisualTree += (s, e) => { Pane.WatchFor(_id, Later); if (Tab != null) { Pane.WatchAt(_id, Loc); Load(false); } }; DetachedFromVisualTree += (s, e) => { Pane.WatchEnd(_id); _soon.Stop(); };
        }
        bool _late; void Later() { if (!_soon.IsEnabled) _soon.Start(); } public Visual V => View;
        public string Loc => Tab?.Loc ?? ""; public bool InTrash => Loc == Pane_.Trash; public List<Entry> Entries() => View.Chosen; public List<string> Selected() => View.Chosen.Select(e => e.Path).ToList(); public Entry Current => View.Current; public void All() => View.SelectAll(); public void Refresh() => Load(false); public void Edit() => _x.EditPath(this); public string Filter { get => _filter; set { if (_filter == value) return; _filter = value; Fill(false, null); } }
        public void Head_(bool on) => _head.IsVisible = on; public void Mark(bool on) => _line.Background = on ? T.AccentSoft : T.Surface2;

        // ── 탭의 폴더를 보임 ──
        public void Leave() { if (Tab == null) return; Tab.Cache = _reading ? null : _all; Tab.Scroll = View.Offset; Tab.Cursor = View.Current?.Path; }
        public void Use(FTab t) { Tab = t; _filter = ""; if (t.Pos < 0) { ExStore.Apply(t); t.Visit(t.Loc); } Looks(); if (t.Cache is { } c) { _all = c; _reading = false; Fill(true, t.Cursor); View.Offset = t.Scroll; Moved(false); Load(false); } else { _want = t.Cursor; Moved(true); } }
        void Looks() { View.View = Tab.View; View.SortBy = Tab.SortBy; View.Desc = Tab.Desc; View.Trash = InTrash; View.Far = Folder.Far(Loc); }
        void Moved(bool load) { Path_.Set(Loc); if (TopLevel.GetTopLevel(this) != null) Pane.WatchAt(_id, Loc); _x.Moved(this); if (load) { _all = new(); View.Empty = "읽는 중…"; Fill(true, null); Load(true); } }
        /// <summary>폴더로. 있는지는 뒤에서 확인: 대답이 없는 자리여도 창은 그대로 움직임</summary>
        public void Go(string loc, string pick = null, bool log = true)
        {
            if (loc != Pane_.Trash) loc = Nix.NoSlash(loc); if (loc == Loc) { _want = pick; Load(false); return; } if (pick == null && !InTrash && loc != Pane_.Trash && Path.GetDirectoryName(Loc) == loc) pick = Loc; Tab.Cursor = View.Current?.Path; Tab.Loc = loc; ExStore.Apply(Tab); if (log) Tab.Visit(loc); _filter = ""; _want = pick; Looks(); Moved(true); ExStore.Soon();
        }
        public void Back() { if (Tab.CanBack) Jump(-1); } public void Forward() { if (Tab.CanForward) Jump(1); } void Jump(int d) { string from = Loc; Tab.Pos += d; string to = Tab.Hist[Tab.Pos]; Go(to, Path.GetDirectoryName(from) == to ? from : null, false); } public void Up() { if (InTrash) Go(Kit.Home); else if (Path.GetDirectoryName(Loc) is { } u) Go(u, Loc); }
        void Load(bool fresh)
        {
            if (Tab == null) return; int g = ++_gen; string loc = Loc; bool hid = Pane.Hidden; _reading = fresh || _reading; if (fresh) _foot.Text = I18n.T("읽는 중…"); if (fresh && Folder.Far(loc)) DispatcherTimer.RunOnce(() => { if (g == _gen && _reading) { View.Empty = "이 자리가 대답하지 않습니다. 계속 기다리고 있습니다. 다른 폴더로 가도 됩니다."; View.InvalidateVisual(); } }, TimeSpan.FromSeconds(3));
            Folder.Behind(() =>
            {
                var r = Folder.Read(loc, hid); long free = r.gone || loc == Pane_.Trash ? -1 : Disks.Free(loc); string up = null; if (r.gone) { up = loc; while (up != null && Nix.Stat(up, true) is not { IsDir: true }) up = Path.GetDirectoryName(up); }
                Dispatcher.UIThread.Post(() => { if (g != _gen) return; _reading = false; if (r.gone) { _x.W.Toast(I18n.F("그 폴더가 없어 위로 왔습니다: {0}", KitWindow.Tilde(loc))); Go(up ?? "/", null, false); if (Tab.Pos >= 0 && Tab.Pos < Tab.Hist.Count) Tab.Hist[Tab.Pos] = Loc; return; } if (View.Naming && !fresh) { _late = true; return; } _all = r.list; _dev = r.dev; _free = free; View.Empty = r.error ?? (loc == Pane_.Trash ? "휴지통이 비어 있습니다" : "빈 폴더입니다"); string w = _want; _want = null; Fill(fresh, w); if (_name != null && r.list.FirstOrDefault(e => e.Path == _name) is { } n) { _name = null; View.Pick(n.Path); View.Focus(); View.Rename(n); } }); return 0;
            });
        }
        void Fill(bool fresh, string pick) { var l = _all.AsEnumerable(); if (_filter.Length > 0) { string q = Names.Fold(_filter); bool cho = Names.HasCho(q); l = l.Where(e => { string n = Names.Fold(e.Name); return (cho ? Names.FindCho(n, q) : n.IndexOf(q, StringComparison.Ordinal)) >= 0; }); } View.Set(Folder.Sort(l, Tab.SortBy, Tab.Desc, InTrash), fresh, pick); Foot(); }
        public void Sort(string by) { if (Tab.SortBy == by) Tab.Desc = !Tab.Desc; else { Tab.SortBy = by; Tab.Desc = by is "date" or "size"; } Looks(); Fill(false, null); ExStore.Remember(Tab); ExStore.Soon(); }
        public void Look(GridView v) { Tab.View = v; Looks(); ExStore.Remember(Tab); ExStore.Soon(); }
        void Foot()
        {
            var l = View.Chosen; long n = l.Where(e => e.St.IsReg).Sum(e => e.St.Size); int d = _all.Count(e => e.Dir || e.St.IsDir); string s = l.Count > 0 ? I18n.F("{0}개 고름", l.Count) + (n > 0 ? " · " + Kit.Size(n) : "") : I18n.F("폴더 {0}개 · 파일 {1}개", d, _all.Count - d) + (_all.Sum(e => e.St.IsReg ? e.St.Size : 0) is > 0 and var z ? " · " + Kit.Size(z) : ""); if (_filter.Length > 0) s += " · " + I18n.F("거르는 중: {0}개 보임", View.Items.Count); if (_free >= 0) s += "      " + I18n.F("남은 공간 {0}", Kit.Size(_free)); if (!_reading) _foot.Text = s; _x.Chosen(this);
        }

        // ── 열기 · 이름 · 새로 ──
        public void Open(Entry e) { if (e == null) return; if (InTrash) { _x.Do_.Restore(this); return; } if (e.Dir) { Go(e.Path); return; } _x.W.Safe(async () => { if (!await _x.Reach(e.Path)) return; if (e.St.IsLink && await Folder.Behind(() => Nix.Stat(e.Path, true)) == null) { _x.W.Toast(I18n.F("가리키는 것이 없는 링크입니다: {0}", Sys.LinkText(e.Path))); return; } if (!e.St.IsReg && !e.St.IsLink) return; RunLog.Load(); RunLog.Ran(e.Path); RunLog.Changed(); _x.W.OpenFile(e.Path); }); }
        void Named(Entry e, string n) => _x.W.Safe(async () => { string d = Loc; if (!await _x.Reach(d)) return; string at = await Folder.Behind(() => Ops.Rename(e.Path, n)); if (Loc == d) { _want = at; Load(false); } });
        /// <summary>묻지 않고 바로 만들고, 그 자리에서 이름을 적음</summary>
        public void Make(bool dir) => _x.W.Safe(async () => { if (InTrash) return; string d = Loc; if (!await _x.Reach(d)) return; string at = await Folder.Behind(() => { string n = I18n.T(dir ? "새 폴더" : "새 파일.txt"), p = Path.Combine(d, n); if (Nix.Stat(p) != null) n = Path.GetFileName(Engine.Unique(p)); return dir ? Ops.Mkdir(d, n) : Ops.NewFile(d, n); }); if (Loc != d) return; if (_filter.Length > 0) { _filter = ""; _x.Moved(this); } _name = at; Load(false); });

        // ── 끌어 놓기 ──
        List<string> _over; bool? _same; string _overTo;
        /// <summary>놓으면 할 일. 같은 디스크인지는 목록이 이미 아는 것으로 (끄는 동안 디스크를 건드리지 않음)</summary>
        (string to, long dev, List<string> l, Entry on) Target(DragEventArgs e) { var l = Drag.Now ?? _over ?? (_over = Drag.Files(e)); if (InTrash || l.Count == 0) return (null, 0, l, null); var on = View.Over(e.GetPosition(View)); if (on is { Dir: true } && !l.Contains(on.Path)) return (on.Path, on.St.IsLink ? -1 : on.St.Dev, l, on); return (Loc, _dev, l, null); }
        static bool Into(string p, string to) => p == to || to.StartsWith(p + "/", StringComparison.Ordinal);
        OpKind Kind(DragEventArgs e, string to, long dev, List<string> l) { if ((e.KeyModifiers & KeyModifiers.Control) != 0) return OpKind.Copy; if ((e.KeyModifiers & KeyModifiers.Shift) != 0) return OpKind.Move; if (Explorer.Dragged is { } s && ReferenceEquals(Drag.Now, l)) return dev >= 0 && s == dev ? OpKind.Move : OpKind.Copy; if (_overTo != to) { _overTo = to; _same = null; var a = l.ToList(); Folder.Behind(() => { bool y = Nix.Stat(to, true) is { } d && a.All(p => Nix.Stat(p)?.Dev == d.Dev); Dispatcher.UIThread.Post(() => { if (_overTo == to) _same = y; }); return 0; }); } return _same == true ? OpKind.Move : OpKind.Copy; }
        void Over(object s, DragEventArgs e) { e.Handled = true; var (to, dev, l, on) = Target(e); View.Edge(e.GetPosition(View)); if (to == null) { e.DragEffects = DragDropEffects.None; View.Mark(null); return; } var op = Kind(e, to, dev, l); bool ok = !l.Any(p => Into(p, to)) && !(op == OpKind.Move && l.All(p => Path.GetDirectoryName(p) == to)); e.DragEffects = !ok ? DragDropEffects.None : op == OpKind.Copy ? DragDropEffects.Copy : DragDropEffects.Move; View.Mark(ok ? on : null); }
        void Dropped(object s, DragEventArgs e) { e.Handled = true; var (to, dev, l, _) = Target(e); View.Mark(null); _over = null; if (to == null) return; var op = Kind(e, to, dev, l); _overTo = null; _x.Drop(l, to, op); }
    }

    /// <summary>왼쪽: 내 폴더 · 즐겨찾기 · 디스크 · 휴지통. 펼치면 하위 폴더</summary>
    sealed class NavTree : Control
    {
        sealed class Node { public string Text, Icon, Loc, Sub; public int Depth; public bool Head, Kids, Open, Busy; public Action Act; public Mount M; public bool Mark; }
        List<Node> _l = new(); readonly Explorer _x; double _y; int _hot = -1, _drop = -1; int _gen; double RowH => Math.Round(T.FontSize + 14); public NavTree(Explorer x) { _x = x; ClipToBounds = true; Focusable = false; T.Changed += InvalidateVisual; DetachedFromVisualTree += (s, e) => T.Changed -= InvalidateVisual; DragDrop.SetAllowDrop(this, true); AddHandler(DragDrop.DragOverEvent, (s, e) => { e.Handled = true; var n = Over(e.GetPosition(this)); var l = Drag.Now ?? Drag.Files(e); bool ok = n?.Loc != null && n.Loc != Pane_.Trash && l.Count > 0 && !l.Any(p => p == n.Loc || n.Loc.StartsWith(p + "/")); e.DragEffects = !ok ? DragDropEffects.None : (e.KeyModifiers & KeyModifiers.Shift) != 0 ? DragDropEffects.Move : DragDropEffects.Copy; int i = ok ? _l.IndexOf(n) : -1; if (i != _drop) { _drop = i; InvalidateVisual(); } }); AddHandler(DragDrop.DragLeaveEvent, (s, e) => { _drop = -1; InvalidateVisual(); }); AddHandler(DragDrop.DropEvent, (s, e) => { e.Handled = true; int i = _drop; _drop = -1; InvalidateVisual(); if (i < 0 || i >= _l.Count) return; _x.Drop(Drag.Now ?? Drag.Files(e), _l[i].Loc, (e.KeyModifiers & KeyModifiers.Shift) != 0 ? OpKind.Move : OpKind.Copy); }); Menus.Context(this, () => _hot >= 0 && _hot < _l.Count ? Menu_(_l[_hot]) : null); }
        Node Over(Point p) { int i = (int)((p.Y + _y - 4) / RowH); return p.Y >= 0 && i >= 0 && i < _l.Count && !_l[i].Head ? _l[i] : null; }
        /// <summary>내 폴더는 바로, 디스크는 뒤에서 물어 채움</summary>
        public void Fill()
        {
            int g = ++_gen; var open = _l.Where(n => n.Open).Select(n => n.Loc).ToHashSet(); Folder.Behind(() =>
            {
                var l = new List<Node> { new() { Text = I18n.T("내 폴더"), Head = true } }; foreach (var (n, p) in FileOps.Folders()) l.Add(new Node { Text = I18n.T(n), Icon = n == "홈" ? "home" : null, Loc = p, Kids = true }); l.Add(new Node { Text = I18n.T("휴지통"), Icon = "trash", Loc = Pane_.Trash }); var marks = FileOps.Marks; if (marks.Count > 0) { l.Add(new Node { Text = I18n.T("즐겨찾기"), Head = true }); foreach (var m in marks) l.Add(new Node { Text = Path.GetFileName(m), Icon = "star", Loc = m, Kids = true, Mark = true }); }
                l.Add(new Node { Text = I18n.T("디스크"), Head = true }); var ms = Disks.Shown(); foreach (var m in ms) l.Add(new Node { Text = m.Title, Icon = m.Network ? "cloud" : "disk", Loc = m.At, Kids = true, M = m }); foreach (var b in Disks.Unmounted()) { var x = b; l.Add(new Node { Text = b.Label.Length > 0 ? b.Label : Path.GetFileName(b.Dev), Icon = "disk", Sub = I18n.F("연결 안 됨 · {0}", Kit.Size(b.Size)), Act = () => _x.W.Safe(async () => { string at = null; if (await Dialogs.Progress(_x.W.Front, I18n.T("디스크를 연결하는 중"), async (p, ct) => at = await Task.Run(() => Disks.MountIt(x)), false) && at != null) { _x.Now_.Go(at); Fill(); } }) }); }
                Dispatcher.UIThread.Post(() => { if (g != _gen) return; _l = l; InvalidateVisual(); foreach (var n in l.Where(n => n.Loc != null && open.Contains(n.Loc)).ToList()) Expand(n, true, open); }); foreach (var m in ms.Where(m => !m.Network)) { var (f, t) = Disks.Space(m.At); if (t > 0) Dispatcher.UIThread.Post(() => { if (g == _gen && _l.FirstOrDefault(n => n.M?.At == m.At) is { } n) { n.Sub = I18n.F("{0} 남음", Kit.Size(f)); InvalidateVisual(); } }); } return 0;
            });
        }
        void Expand(Node n, bool on, HashSet<string> more = null)
        {
            int i = _l.IndexOf(n); if (i < 0) return; if (!on) { int k = i + 1; while (k < _l.Count && !_l[k].Head && _l[k].Depth > n.Depth) k++; _l.RemoveRange(i + 1, k - i - 1); n.Open = false; InvalidateVisual(); return; } if (n.Open || n.Busy) return; n.Busy = true; bool hid = Pane.Hidden; string loc = n.Loc;
            Folder.Behind(() => { var l = new List<Node>(); try { foreach (var s in Sys.Names(loc)) if ((hid || s[0] != '.') && Nix.Stat(Path.Combine(loc, s), true) is { IsDir: true }) l.Add(new Node { Text = s, Loc = Path.Combine(loc, s), Depth = n.Depth + 1, Kids = true }); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } l = l.OrderBy(x => Folder.Nat(x.Text), StringComparer.Ordinal).Take(2000).ToList(); Dispatcher.UIThread.Post(() => { n.Busy = false; int at = _l.IndexOf(n); if (at < 0 || n.Open) return; n.Open = true; n.Kids = l.Count > 0; _l.InsertRange(at + 1, l); InvalidateVisual(); if (more != null) foreach (var c in l.Where(c => more.Contains(c.Loc)).ToList()) Expand(c, true, more); }); return 0; });
        }
        (string, string, Action)[] Menu_(Node n) { if (n.Head) return null; if (n.Act != null) return new[] { ("연결하기", "disk", n.Act) }; bool can = n.M is { } m && m.At != "/" && m.Source.StartsWith("/dev/") && (m.Kind == DiskKind.Removable || m.At.StartsWith("/media/") || m.At.StartsWith("/run/media/")); var l = new List<(string, string, Action)> { ("열기", "folder", () => _x.Now_.Go(n.Loc)), ("새 탭에서 열기", "plus", () => _x.Add(n.Loc)), ("새 창에서 열기", "external", () => _x.NewWindow(n.Loc)), ("옆에 나란히 열기", "copy", () => _x.Beside(n.Loc)) }; if (n.Loc == Pane_.Trash) l.Add(("휴지통 비우기…", "trash", _x.Do_.EmptyBin)); if (n.Mark) l.Add(("즐겨찾기에서 빼기", "close", () => { FileOps.Marks = FileOps.Marks.Where(p => p != n.Loc).ToList(); _x.W.Places(); })); if (can) l.Add(("안전하게 꺼내기", "upload", () => _x.Eject(n.M))); return l.ToArray(); }
        double Max => Math.Max(0, _l.Count * RowH + 8 - Bounds.Height); protected override Size MeasureOverride(Size a) => new(double.IsInfinity(a.Width) ? 200 : a.Width, double.IsInfinity(a.Height) ? 300 : a.Height);
        protected override void OnPointerWheelChanged(PointerWheelEventArgs e) { _y = Math.Clamp(_y - e.Delta.Y * RowH * 3, 0, Max); InvalidateVisual(); e.Handled = true; }
        protected override void OnPointerMoved(PointerEventArgs e) { base.OnPointerMoved(e); int i = Over(e.GetPosition(this)) is { } n ? _l.IndexOf(n) : -1; if (i != _hot) { _hot = i; Cursor = i >= 0 ? new Cursor(StandardCursorType.Hand) : Cursor.Default; InvalidateVisual(); } } protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); _hot = -1; InvalidateVisual(); }
        protected override void OnPointerPressed(PointerPressedEventArgs e) { base.OnPointerPressed(e); var p = e.GetCurrentPoint(this); if (Over(p.Position) is not { } n) return; if (p.Properties.IsMiddleButtonPressed) { if (n.Loc != null) _x.Add(n.Loc, false); return; } if (!p.Properties.IsLeftButtonPressed) return; if (n.Kids && p.Position.X < 22 + n.Depth * 14 || e.ClickCount == 2 && n.Kids) { Expand(n, !n.Open); return; } if (n.Act != null) n.Act(); else _x.Now_.Go(n.Loc); }
        public override void Render(DrawingContext g)
        {
            g.FillRectangle(T.Window, new Rect(Bounds.Size)); _y = Math.Clamp(_y, 0, Max); double h = RowH; string at = _x.Now_?.Loc; Node on = _l.Where(n => n.Loc != null && at != null && (at == n.Loc || n.Loc != "/" && at.StartsWith(n.Loc + "/"))).OrderByDescending(n => n.Loc.Length).FirstOrDefault() ?? _l.FirstOrDefault(n => n.Loc == "/" && at?.StartsWith("/") == true); for (int i = Math.Max(0, (int)((_y - 4) / h)); i < _l.Count && 4 + i * h - _y < Bounds.Height; i++)
            {
                var n = _l[i]; double y = 4 + i * h - _y, x = 6 + n.Depth * 14; if (n.Head) { var t = Ink.Ft(n.Text, T.Small, T.SubText); g.DrawText(t, new Point(12, y + h - t.Height - 3)); continue; } var r = new Rect(4, y, Bounds.Width - 8, h - 1); if (n == on || i == _hot || i == _drop) g.DrawRectangle(n == on || i == _drop ? T.Marker : T.Hover, i == _drop ? new Pen(T.Accent, 1.5) : null, r, 5, 5); if (n.Kids) Ink.Icon(g, n.Open ? "down" : "right", x + 2, y + h / 2 - 6, 12, T.SubText); if (n.Icon == null) Glyph.Draw(g, Dir_, new Rect(x + 19, y + (h - 18) / 2, 18, 18)); else Ink.Icon(g, n.Icon, x + 20, y + (h - 16) / 2, 16, T.SubText);
                double w = Bounds.Width - x - 50; double sub = 0; if (n.Sub != null) { var s = Ink.Ft(n.Sub, T.Small - 1, T.SubText); if (s.Width < w * 0.6) { sub = s.Width + 8; g.DrawText(s, new Point(Bounds.Width - 12 - s.Width, y + (h - s.Height) / 2)); } } var f = Ink.Ft(n.Text, T.FontSize, T.Text); f.MaxTextWidth = Math.Max(20, w - sub); f.MaxLineCount = 1; f.Trimming = TextTrimming.CharacterEllipsis; g.DrawText(f, new Point(x + 43, y + (h - f.Height) / 2));
            }
        }
        static readonly Entry Dir_ = new() { Name = "x", Dir = true };
    }
}
