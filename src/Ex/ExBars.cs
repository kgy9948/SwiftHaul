// SwiftExplorer 의 줄들: 뒤로 · 앞으로 · 위로 · 새로 고침 + 주소 + 찾기, 명령 줄, 오른쪽 미리보기, 진행 중인 작업. 폴더 안에서 찾기(SwiftSearch 의 색인)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using MapNow.Find;
using NowKit;
using NowKit.UI;

namespace MapNow
{
    /// <summary>"find:폴더|말" = 그 폴더 아래에서 이름으로 찾은 목록. 색인에 있는 폴더면 색인으로 바로, 아니면 폴더를 훑어서</summary>
    static class ExFind
    {
        public const int Max = 20000; public static string Of(string dir, string text) => "find:" + dir + "|" + text; static int Bar(string loc) => loc.IndexOf('|', dirEnd(loc));
        static int dirEnd(string loc) { if (!loc.StartsWith("find:arc:") && !loc.StartsWith("find:net:")) return 5; int i = loc.IndexOf('|', 5); return i < 0 ? loc.Length : i + 1; }
        public static string Base(string loc) { int i = Bar(loc); return i < 0 ? loc.Substring(5) : loc.Substring(5, i - 5); } public static string Text(string loc) { int i = Bar(loc); return i < 0 ? "" : loc.Substring(i + 1); }
        public static List<VItem> List(string loc, CancellationToken ct)
        {
            string dir = Base(loc), q = Text(loc).Trim(); var r = new List<VItem>(); if (q.Length == 0) return r; var x = Hub.I?.X; bool all = dir == "pc:"; if (x != null && Hub.I.Loaded && (all || Vfs.KindOf(dir) == Place.Local && Known(x, dir)))
            {
                try
                {
                    string flt = all ? null : "under:\"" + dir.TrimEnd('\\') + (dir.TrimEnd('\\').EndsWith(":") ? "\\" : "") + "\"";
                    var res = Search.Run(x, Query.Parse(q, new QOpt(), flt), "name", false, true, ct, RunLog.I); x.Lock.EnterReadLock(); try { if (res.Epoch == x.Epoch) foreach (int e in res.Ids) { if (r.Count >= Max) break; if (x.IsDead(e)) continue; bool d = x.IsDir(e); r.Add(new VItem { Name = x.Name(e), Path = x.FullPath(e), Dir = d, Attr = x.Attr(e), Size = d ? -1 : x.Size(e), Time = Index.Time(x.Written(e)), Created = Index.Time(x.Created(e)), Extra = x.Folder(e) }); } } finally { x.Lock.ExitReadLock(); } return r;
                }
                catch (QueryError ex) { throw new IOException(I18n.T(ex.Message)); }
            }
            if (all || Vfs.KindOf(dir) != Place.Local) throw new IOException(I18n.T(all ? "색인을 여는 중입니다. 잠시 뒤 다시 찾아 주세요." : "여기서는 찾을 수 없습니다. 목록 거르기를 써 주세요.")); var s = new FindSpec { Name = q, Max = Max }; s.Roots.Add(dir); Finder.Run(s, v => { v.Extra = Vfs.Parent(v.Path); lock (r) r.Add(v); }, null, ct); return r;
        }
        static bool Known(Index x, string dir) { x.Lock.EnterReadLock(); try { return x.Resolve(new[] { dir.TrimEnd('\\') }).Count > 0; } finally { x.Lock.ExitReadLock(); } }
    }

    /// <summary>맨 윗줄: 앞뒤 단추 · 주소 · 찾기</summary>
    sealed class ExNav : Panel
    {
        readonly Fm _f; readonly Chips _b; public readonly CrumbBar Path_; public readonly TInput Find; readonly System.Windows.Forms.Timer _t = new System.Windows.Forms.Timer { Interval = 260 }; bool _own;
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr SendMessageW(IntPtr h, int m, IntPtr w, string l);
        public ExNav(Fm f)
        {
            _f = f; var t = T.Cur; BackColor = t.Surface; Dock = DockStyle.Top; Height = T.Fh(44); _b = new Chips { Back = t.Surface, IconSize = 11 }; _b.Pressed += (id, p) => { _f.Run(id); _f.Act.Grid.Focus(); }; _b.MouseUp += (s, e) => { if (e.Button == MouseButtons.Right && e.X < T.Dpi(80)) Past(e.Location); }; Path_ = new CrumbBar(() => _f.Act, true) { Dock = DockStyle.None }; Find = new TInput(220); Find.Box.AccessibleName = I18n.T("이 폴더에서 찾기"); Controls.Add(_b); Controls.Add(Path_); Controls.Add(Find);
            Find.Box.TextChanged += (s, e) => { if (_own) return; _t.Stop(); _t.Start(); }; _t.Tick += (s, e) => { _t.Stop(); Look(); }; Find.Box.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; if (Find.Text.Length > 0) { Find.Text = ""; _t.Stop(); Look(); } _f.Act.Grid.Focus(); } else if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _t.Stop(); Look(); } else if (e.KeyCode == Keys.Down) { e.SuppressKeyPress = true; if (_t.Enabled) { _t.Stop(); Look(); } _f.Act.Grid.Focus(); } }; Disposed += (s, e) => _t.Dispose(); Find.Box.GotFocus += (s, e) => Hub.Start();   /* 색인은 처음 찾으려 할 때 엶 */
        }
        protected override void OnResize(EventArgs e) { base.OnResize(e); if (Find == null) return; int h = T.Fh(32), y = (Height - h) / 2, bw = T.Dpi(158), fw = Math.Min(T.Dpi(260), Math.Max(T.Dpi(110), Width / 4)); _b.SetBounds(0, y, bw, h); Path_.SetBounds(bw + T.Dpi(2), y, Math.Max(T.Dpi(60), Width - bw - fw - T.Dpi(20)), h); Find.SetBounds(Width - fw - T.Dpi(8), y, fw, h); }
        void Look() { var loc = _f.Act.Loc; string dir = loc.StartsWith("find:") ? ExFind.Base(loc) : loc, q = Find.Text.Trim(); if (q.Length == 0) { if (loc.StartsWith("find:")) { bool foc = Find.Box.Focused; _f.Act.Go(dir); if (foc) Find.Box.Focus(); } return; } var to = ExFind.Of(dir, q); if (to != loc) _f.Act.Go(to); }
        /// <summary>폴더가 바뀜: 단추 · 주소 · 찾기 칸을 맞춤</summary>
        public void Now_()
        {
            var tb = _f.Act.Tab; string C(string id) { var k = Explorer.KeyOf(id); return I18n.T(Cmds.Find(id).Title) + (k.Length > 0 ? "  (" + k + ")" : ""); } _b.Set(new[] { new Chips.Chip { Id = "nav.back", Icon = "\uE72B", Dim = tb.Pos <= 0, Tip = C("nav.back") }, new Chips.Chip { Id = "nav.forward", Icon = "\uE72A", Dim = tb.Pos >= tb.Hist.Count - 1, Tip = C("nav.forward") }, new Chips.Chip { Id = "nav.up", Icon = "\uE74A", Dim = Vfs.Parent(tb.Loc) == null, Tip = C("nav.up") }, new Chips.Chip { Id = "nav.refresh", Icon = "\uE72C", Tip = C("nav.refresh") } }); Path_.Invalidate();
            var q = tb.Loc.StartsWith("find:") ? ExFind.Text(tb.Loc) : ""; if (Find.Text.Trim() != q && !(Find.Box.Focused && _t.Enabled)) { _own = true; Find.Text = q; _own = false; } var dir = tb.Loc.StartsWith("find:") ? ExFind.Base(tb.Loc) : tb.Loc; if (Find.Box.IsHandleCreated) SendMessageW(Find.Box.Handle, 0x1501, (IntPtr)1, I18n.F("{0} 에서 찾기", Vfs.Title(dir)));
        }
        void Past(Point p) { var tb = _f.Act.Tab; if (tb.Hist.Count < 2) return; var m = _f.NewMenu(); for (int i = tb.Hist.Count - 1; i >= Math.Max(0, tb.Hist.Count - 20); i--) { int k = i; m.Items.Add(new ToolStripMenuItem(Vfs.Title(tb.Hist[i]).Replace("&", "&&"), null, (s, e) => { while (tb.Pos > k) _f.Act.Back(); while (tb.Pos < k) _f.Act.Forward(); }) { Checked = i == tb.Pos }); } m.Show(_b, p); }
    }

    public sealed partial class Fm
    {
        ExNav _nav; Panel _side; Label _busy; Chips _cmp; int _cmpGen; List<DiffItem> _cmpNow;
        /// <summary>나눈 두 화면 비교: 켜 두면 폴더를 옮기거나 파일이 바뀔 때마다 다시 견줌 (이름 · 크기 · 날짜)</summary>
        public void CmpSoon()
        {
            bool on = St.Cmp && St.Dual; if (_cmp.Visible != on) _cmp.Visible = on; int gen = ++_cmpGen; if (!on) { _cmpNow = null; if (Marks[0] != null) { Marks[0] = Marks[1] = null; foreach (var p in Panes) p.Paint_(); } return; }
            string a = Panes[0].Loc, b = Panes[1].Loc; bool can = Vfs.KindOf(a) == Place.Local && Vfs.KindOf(b) == Place.Local; if (!can) { CmpBar(null, I18n.T("이 PC 의 폴더끼리만 비교할 수 있습니다.")); return; } if (string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) { CmpBar(null, I18n.T("두 쪽이 같은 폴더입니다. 한쪽에서 다른 폴더를 여세요.")); return; }
            System.Threading.Tasks.Task.Run(() => { List<DiffItem> d = null; string er = null; try { d = FolderDiff.Compare(a, b, false, false, "", s => { }, CancellationToken.None); } catch (Exception ex) { er = ex.Message; } try { BeginInvoke(new Action(() => { if (gen == _cmpGen && !IsDisposed) CmpBar(d, er); })); } catch (InvalidOperationException) { } });
        }
        void CmpBar(List<DiffItem> d, string say)
        {
            _cmpNow = d; for (int s = 0; s < 2; s++) { Marks[s] = d == null ? null : FileDlg.Dye(d, s); Panes[s].Grid.Tint = TintFor(Panes[s]); Panes[s].Paint_(); } int N(params DiffKind[] k) => d.Count(x => k.Contains(x.Kind)); int diff = d == null ? 0 : d.Count(x => x.Kind != DiffKind.Same); if (d != null) say = diff == 0 ? I18n.F("파일 {0}개가 모두 같음", d.Count) : I18n.F("같음 {0} · 한쪽에만 {1} · 날짜가 다름 {2} · 내용이 다름 {3}", d.Count - diff, N(DiffKind.LeftOnly, DiffKind.RightOnly), N(DiffKind.LeftNewer, DiffKind.RightNewer), N(DiffKind.Different));
            Chips.Chip C(string id, string ic, string tx) => new Chips.Chip { Id = id, Icon = ic, Text = tx, Tip = I18n.T(Cmds.Find(id).Title) }; var l = new List<Chips.Chip> { new Chips.Chip { Id = "", Text = say, Tip = I18n.T("파랑 = 한쪽에만 · 초록 = 더 새것 · 노랑 = 더 옛것 · 빨강 = 내용이 다름. 이 폴더의 파일만 봅니다 (하위 폴더는 '맞추기' 로)") }, new Chips.Chip { Sep = true } }; if (diff > 0) l.Add(C("cmp.pick", "\uE8B3", "다른 것 고르기")); if (d != null) l.Add(C("cmp.sync", "\uE895", "맞추기")); l.Add(C("cmp.live", "\uE711", "비교 끄기")); _cmp.Set(l);
        }
        /// <summary>탐색기처럼: '새 폴더' 를 바로 만들고 그 자리에서 이름을 고침</summary>
        void NewFolder() { var n = I18n.T("새 폴더"); if (Native.Exists(Path.Combine(Act.Loc, n))) n = Path.GetFileName(Engine.Unique(Path.Combine(Act.Loc, n))); Ops.Mkdir(Act.Loc, n); _fresh = Path.Combine(Act.Loc, n); Act.Go(Act.Loc, n, false); if (St.Dual && Oth.Loc == Act.Loc) Ops.Touch(Act.Loc); } string _fresh;
        internal void Fresh_(Pane p) { if (_fresh == null || p != Act) return; var c = p.Grid.Current; var f = _fresh; if (!string.Equals(Path.GetDirectoryName(f), p.Loc.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) && Vfs.Parent(f) != p.Loc) { _fresh = null; return; } if (c == null || !string.Equals(c.Path, f, StringComparison.OrdinalIgnoreCase)) return; _fresh = null; p.Grid.Focus(); p.Grid.BeginRename(); }
        /// <summary>양쪽에서 다른 것을 고름 (더 옛것은 빼고 — 바로 복사할 수 있게)</summary>
        void CmpPick() { if (_cmpNow == null) return; for (int s = 0; s < 2; s++) { var set = new HashSet<string>(_cmpNow.Where(x => x.Kind != DiffKind.Same && (s == 0 ? x.L != null && x.Kind != DiffKind.RightNewer : x.R != null && x.Kind != DiffKind.LeftNewer)).Select(x => (s == 0 ? x.L : x.R).Path)); Panes[s].Grid.SetMarks(Panes[s].Grid.Items.Where(v => set.Contains(v.Path))); } }
        void ExLay(Panel mid, Control row)
        {
            var t = T.Cur; row.Visible = false; _dock.Controls.Remove(_prev); _side = new Panel { Dock = DockStyle.Right, Width = T.Dpi((int)Kit.GetNum("ex.prevw", 300)), BackColor = t.Border, Padding = new Padding(T.Dpi(5), 0, 0, 0), Cursor = Cursors.VSplit, Visible = false }; _prev.Visible = true; _prev.Tall(); _prev.Cursor = Cursors.Default; _side.Controls.Add(_prev); bool dn = false; _side.MouseDown += (s, e) => dn = true; _side.MouseMove += (s, e) => { if (dn) _side.Width = Math.Max(T.Dpi(180), Math.Min(Width - T.Dpi(360), Width - PointToClient(_side.PointToScreen(e.Location)).X)); }; _side.MouseUp += (s, e) => { dn = false; Kit.Set("ex.prevw", _side.Width * 96.0 / T.Dpi(96)); };
            _busy = new Label { Dock = DockStyle.Bottom, Height = T.Fh(26), Visible = false, BackColor = Kit.Mix(t.Surface2, t.Accent, 0.16), ForeColor = t.Text, Font = t.Small, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(T.Dpi(10), 0, T.Dpi(10), 0), AutoEllipsis = true, UseMnemonic = false, Cursor = Cursors.Hand }; _busy.Click += (s, e) => ToggleDock(3); _cmp = new Chips { Dock = DockStyle.Bottom, Height = T.Fh(30), Visible = false, Back = Kit.Mix(t.Surface2, t.Accent, 0.10), IconSize = 10 }; _cmp.Pressed += (id, p) => { if (id.Length > 0) Run(id); }; _nav = new ExNav(this); _bar.Back = t.Surface; Controls.Add(mid); Controls.Add(_side); Controls.Add(_cmp); Controls.Add(_busy); Controls.Add(_dock); Controls.Add(_bar); Controls.Add(_nav);
        }
        /// <summary>목록이 놓이는 자리 (이 화면의 좌표)</summary>
        public Rectangle ViewArea => _mid.Bounds;
        /// <summary>다른 탭으로: 상태만 바꿔 끼우고 목록을 다시 보임</summary>
        public void Use(FmState st) { _st = st; Marks[0] = Marks[1] = null; Side_(); Lay(); ExDock(st.Dock, true); foreach (var p in Panes) if (St.Dual || p.IsActive) p.Show_(false); foreach (var p in Panes) p.Paint_(); Chrome_(); CmpSoon(); }
        public void Leave() { foreach (var p in Panes) if (St.Dual || p.IsActive) p.Leave(); }
        void ExDock(int d, bool init) { if (!init && d == St.Dock) d = 0; St.Dock = d; _side.Visible = d == 1; _log.Visible = d == 2; _jobs.Visible = d == 3; _dock.Visible = d > 1; _dsplit.Visible = d > 1; if (d > 1) _dock.Height = T.Dpi(St.DockH); if (d == 1) _prev.Show_(Act.Grid.Current); if (d == 2) LogRows(); if (d == 3) JobRows(); if (!init) { Chrome_(); Ex.Kept(); } }
        void BusyLine() { var l = Jobs.Active.ToList(); bool on = l.Count > 0; if (on) { var j = l[0]; double f = j.WorkTotal > 0 ? (double)j.Work / j.WorkTotal : 0, sp = Program.Speed(j); _busy.Text = "⏳ " + MainForm.StateText(j) + " · " + j.Name + " · " + (f * 100).ToString("0") + "%" + (sp > 0 ? " · " + Kit.Size(sp) + "/s" : "") + (l.Count > 1 ? " · " + I18n.F("뒤에 {0}개", l.Count - 1) : "") + "    " + I18n.T("눌러서 자세히"); } if (_busy.Visible != on) _busy.Visible = on; }
        /// <summary>명령 줄: 탐색기와 같은 단추가 앞에, 고른 것에 맞는 것이 뒤에</summary>
        void ExChrome()
        {
            var sep = new Chips.Chip { Sep = true }; Chips.Chip C(string id, string ic, string tx, bool on = true, bool lit = false) { var c = Cmds.Find(id); var k = Explorer.KeyOf(id); return new Chips.Chip { Id = id, Icon = ic, Text = tx, Dim = !on, On = lit, Tip = I18n.T(c?.Title ?? "") + (k.Length > 0 ? "  (" + k + ")" : "") }; } var tg = Act.Grid.Targets(); var pl = Vfs.KindOf(Act.Loc); bool wr = Vfs.Writable(Act.Loc), any = tg.Count > 0 && pl != Place.Home;
            var l = new List<Chips.Chip> { C("file.newmenu", "\uE710", "새로 만들기", wr), sep, C("clip.cut", "\uE8C6", null, any), C("clip.copy", "\uE8C8", null, any), C("clip.paste", "\uE77F", null, wr), C("file.rename", "\uE8AC", null, any), C("file.delete", "\uE74D", null, any), C("edit.undo", "\uE7A7", null, UndoLog.Next != null), sep, C("sort.menu", "\uE8CB", "정렬"), C("view.menu", "\uE8FD", "보기"), C("ex.split", "\uE89A", null, true, St.Dual), C("view.preview", "\uE8FF", null, true, St.Dock == 1), C("app.menu", "\uE712", null) };
            if (Act.Denied && !Kit.IsAdmin) { l.Insert(0, sep); l.Insert(0, new Chips.Chip { Id = "app.admin", Icon = "\uE7EF", Text = "관리자로 다시 켜기", Strong = true, Tip = I18n.T(Cmds.Find("app.admin")?.Title ?? "") }); }
            if (any) { l.Add(sep); bool all(Func<VItem, bool> f) => tg.All(v => !v.Dir && f(v)); if (tg.Count == 1 && CanRunAdmin(tg[0])) l.Add(C("file.runadmin", "\uE7EF", "관리자로 실행")); if (St.Dual) { l.Add(C("ex.tocopy", St.Stacked == (St.Active == 0) && St.Stacked ? "\uE74B" : St.Stacked ? "\uE74A" : St.Active == 0 ? "\uE72A" : "\uE72B", "복사")); l.Add(C("ex.tomove", "\uE8DE", "이동")); } if (pl == Place.Bin) l.Add(C("bin.restore", "\uE7A7", "되살리기")); else if (all(v => ZipNow.Archive.OpenExts.Contains("." + v.Ext))) l.Add(C("arc.unpack", "\uE8B7", "압축 풀기")); else if (pl == Place.Local) l.Add(C("arc.pack", "\uE7B8", "압축하기")); if (all(Pic.Is)) l.Add(C("pic.right", "\uE7AD", "돌리기")); if (tg.Count > 1 && pl == Place.Local) l.Add(C("name.multi", "\uE8AC", "이름 여러 개 바꾸기")); }
            if (St.Dual) { if (!any) l.Add(sep); l.Add(C("cmp.live", "\uE8F1", "비교", true, St.Cmp)); }
            if (pl == Place.Bin) l.Add(C("bin.empty", "\uE74D", "비우기")); if (pl == Place.Set) l.Add(C("set.remove", "\uE738", "목록에서 빼기"));
            if (Kit.IsAdmin) { l.Add(sep); l.Add(new Chips.Chip { Id = "", Icon = "\uE7EF", Text = "관리자", On = true, Tip = "관리자 권한으로 실행 중" }); }
            _bar.Set(l); _nav.Now_();
        }
        /// <summary>SwiftExplorer 에서 다르게 하는 명령</summary>
        bool ExRun(string id)
        {
            switch (id) { case "nav.goto": _nav.Path_.Edit(); return true; case "ex.search": _nav.Find.Box.Focus(); _nav.Find.Box.SelectAll(); return true; case "view.menu": Drop_("view.menu", "ex.v1", "ex.v2", "ex.v3", "ex.v4", "view.brief", "view.details", "ex.v7", "ex.v8", "-", "view.preview", "pane.places", "-", "view.hidden", "view.system", "view.checks", "view.touch", "view.cols", "view.dirsize", "view.filter", "-", "ex.split", "ex.splitdown", "ex.link", "cmp.live"); return true; case "cmp.live": case "cmp.marks": St.Cmp = !St.Cmp; CmpSoon(); Chrome_(); return true; case "cmp.clear": St.Cmp = false; CmpSoon(); Chrome_(); return true; case "cmp.pick": CmpPick(); return true; case "file.mkdir": if (Vfs.KindOf(Act.Loc) != Place.Local) return false; NewFolder(); return true; } return false;
        }
        /// <summary>본 창의 작업 · 새 작업 · 설정 화면으로 (떼어 낸 창에서도)</summary>
        public void ToJobs(string page) => MainW?.ShowPage(page); public MainForm MainW => Host as MainForm ?? MapNow.Host.Cur?.Open(null);
    }
}
