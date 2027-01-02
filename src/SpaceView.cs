// 공간 화면 (SwiftMV): 드라이브를 무엇이 채우는지 · 큰 파일 · 옮겨 둔 폴더. 지우는 것은 늘 휴지통으로, 옮기는 것은 자리 남기고 옮기기로
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NowKit;
using NowKit.UI;

namespace MapNow
{
    sealed class SpacePage : Panel
    {
        static readonly Dictionary<string, SpaceScan> _seen = new Dictionary<string, SpaceScan>(StringComparer.OrdinalIgnoreCase); static string _root; static int _tab; static SpaceDir _dir;
        readonly MainForm _m; readonly TCombo _drive; readonly TSegment _seg; readonly TList[] _lists = new TList[3]; TList _list => _lists[_tab]; readonly Label _path, _say; readonly TButton _up, _again, _open, _move, _bin, _back, _mend, _drop; readonly TProgress _bar; readonly List<string> _roots = new List<string>(); CancellationTokenSource _ct; bool _fill;
        public SpacePage(MainForm m)
        {
            _m = m; var t = T.Cur; BackColor = t.Window; Padding = new Padding(T.Dpi(18), T.Dpi(12), T.Dpi(18), T.Dpi(12)); _drive = new TCombo(270); _seg = new TSegment(I18n.T("폴더별"), I18n.T("큰 파일"), I18n.T("옮겨 둔 폴더")) { SelectedIndex = _tab };
            _again = new TButton("다시 보기", BtnKind.Normal, "\uE72C"); _up = new TButton("위 폴더", BtnKind.Ghost, "\uE74A"); _path = new Label { Tag = "raw", AutoSize = false, AutoEllipsis = true, ForeColor = t.Text, BackColor = t.Window, TextAlign = ContentAlignment.MiddleLeft, Height = T.Fh(30), UseMnemonic = false }; _say = new Label { Tag = "raw", Dock = DockStyle.Bottom, AutoSize = false, ForeColor = t.SubText, BackColor = t.Window, Height = T.Fh(42), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            _bar = new TProgress(600) { Dock = DockStyle.Top, Visible = false }; _open = new TButton("SwiftExplorer 로 열기", BtnKind.Normal, "\uE8B7"); _move = new TButton("자리 남기고 옮기기…", BtnKind.Primary, "\uE8DE"); _bin = new TButton("휴지통으로…", BtnKind.Danger, "\uE74D"); _back = new TButton("도로 가져오기…", BtnKind.Primary, "\uE7A7"); _mend = new TButton("연결 다시 만들기", BtnKind.Normal, "\uE71B"); _drop = new TButton("목록에서 빼기", BtnKind.Ghost, "");
            FlowLayoutPanel Bar(DockStyle d) => new FlowLayoutPanel { Dock = d, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, BackColor = t.Window, Padding = new Padding(0, T.Dpi(2), 0, T.Dpi(6)) };
            var top = Bar(DockStyle.Top); foreach (var c in new Control[] { _seg, _drive, _again }) { c.Margin = new Padding(0, 0, T.Dpi(8), T.Dpi(4)); top.Controls.Add(c); } var at = new Panel { Dock = DockStyle.Top, Height = T.Fh(38), BackColor = t.Window }; at.Controls.Add(_up); at.Controls.Add(_path); _up.Location = new Point(0, T.Dpi(2)); at.Resize += (s, e) => { int x = _up.Visible ? _up.Width + T.Dpi(8) : 0; _path.SetBounds(x, T.Dpi(4), Math.Max(10, at.Width - x), T.Fh(30)); }; _up.VisibleChanged += (s, e) => { int x = _up.Visible ? _up.Width + T.Dpi(8) : 0; _path.SetBounds(x, T.Dpi(4), Math.Max(10, at.Width - x), T.Fh(30)); };
            var low = Bar(DockStyle.Bottom); low.Padding = new Padding(0, T.Dpi(8), 0, 0); foreach (var b in new[] { _move, _back, _mend, _open, _bin, _drop }) { b.Margin = new Padding(0, 0, T.Dpi(6), T.Dpi(4)); low.Controls.Add(b); }
            for (int i = 0; i < 3; i++) { var l = _lists[i] = new TList { Dock = DockStyle.Fill, MultiSelect = false, Visible = i == _tab }; l.SetRowHeight(30); Columns_(l, i); Controls.Add(l); } Controls.Add(_bar); Controls.Add(at); Controls.Add(top); Controls.Add(_say); Controls.Add(low);
            _seg.SelectedIndexChanged += (s, e) => { _tab = _seg.SelectedIndex; for (int i = 0; i < 3; i++) _lists[i].Visible = i == _tab; Show_(); }; _drive.SelectedIndexChanged += (s, e) => { if (_fill || _drive.SelectedIndex < 0) return; _root = _roots[_drive.SelectedIndex]; _dir = null; Start(false); }; _again.Click += (s, e) => { if (_ct != null) { _ct.Cancel(); return; } if (_tab == 2) Show_(); else Start(true); }; _up.Click += (s, e) => Up();
            foreach (var l in _lists) { l.SelectedIndexChanged += (s, e) => Buttons(); l.RowActivated += r => { if (r.Tag is SpaceDir d) Enter_(d); else if (r.Tag is AwayDir a) Open_(a.From); else if (r.Tag is ValueTuple<string, long, long> f) Open_(f.Item1); }; l.KeyDown += (s, e) => { if (e.KeyCode == Keys.Back) { Up(); e.Handled = true; } else if (e.KeyCode == Keys.Delete && _bin.Visible && _bin.Enabled) { Bin_(); e.Handled = true; } else if (e.KeyCode == Keys.F5) { Start(true); e.Handled = true; } }; }
            _open.Click += (s, e) => { var p = Path_; if (p != null) Open_(p); }; _move.Click += (s, e) => { var p = Path_; if (p != null) Move_(_m, p, Show_); }; _bin.Click += (s, e) => Bin_(); _back.Click += (s, e) => { if (Sel is AwayDir a) Back_(a); }; _mend.Click += (s, e) => { if (Sel is AwayDir a) Try(() => { Moves.Mend(a); Show_(); }); }; _drop.Click += (s, e) => { if (Sel is AwayDir a && Dialogs.Confirm(_m, I18n.F("목록에서만 뺍니다. 폴더와 연결은 그대로 두고, 여기서 도로 가져올 수는 없게 됩니다.\n\n{0}", a.From), "목록에서 빼기")) { Moves.Forget(a); Show_(); } };
            Action ch = () => { try { if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(() => { if (_tab == 2) Show_(); })); } catch (InvalidOperationException) { } }; Moves.Changed += ch; Disposed += (s, e) => { Moves.Changed -= ch; _ct?.Cancel(); };
            foreach (var d in Drives()) { _roots.Add(d.root); _drive.Items.Add(d.text); } if (_root == null || !_roots.Contains(_root, StringComparer.OrdinalIgnoreCase)) { _root = _roots.FirstOrDefault(r => string.Equals(r, Path.GetPathRoot(Environment.SystemDirectory), StringComparison.OrdinalIgnoreCase)) ?? _roots.FirstOrDefault(); _dir = null; } _fill = true; _drive.SelectedIndex = _roots.FindIndex(r => string.Equals(r, _root, StringComparison.OrdinalIgnoreCase)); _fill = false; HandleCreated += (s, e) => BeginInvoke(new Action(() => { Show_(); if (_root != null && !_seen.ContainsKey(_root) && !DevShot.On) Start(false); }));
        }
        static List<(string root, string text)> Drives()
        {
            var r = new List<(string, string)>(); if (DevShot.On) { foreach (var x in Demo.Drives) r.Add(x); return r; } foreach (var f in App.FakeDrives) r.Add((f, f)); if (App.Test.Length > 0) return r;
            foreach (var d in DriveInfo.GetDrives()) try { if ((d.DriveType == DriveType.Fixed || d.DriveType == DriveType.Removable) && d.IsReady) r.Add((d.Name, d.Name.TrimEnd('\\') + " " + d.VolumeLabel + " · " + I18n.F("{0} 중 {1} 남음", Kit.Size(d.TotalSize), Kit.Size(d.AvailableFreeSpace)))); } catch (IOException) { } catch (UnauthorizedAccessException) { } return r;
        }
        object Sel => _list.SelectedRows.FirstOrDefault()?.Tag; string Path_ => Sel is SpaceDir d ? d.Path : Sel is ValueTuple<string, long, long> f ? f.Item1 : Sel is AwayDir a ? a.From : null;
        void Try(Action a) { try { a(); } catch (Exception ex) { Kit.Log("공간: " + ex.Message); Dialogs.Error(_m, ex.Message); } }
        void Open_(string p) { string d = Native.IsDir(p) ? p : Path.GetDirectoryName(p); if (!Native.Exists(d)) { Dialogs.Error(_m, I18n.F("찾을 수 없음: {0}", d)); return; } Host.Cur?.Explore(d, d == p ? null : new List<string> { Path.GetFileName(p) }); }
        void Up() { if (_dir?.Up != null) { var was = _dir; _dir = _dir.Up; Show_(was); } }
        static void Columns_(TList l, int i) { l.BarColumn = i == 0 ? 2 : -1; if (i == 0) l.Col("이름", 250).Col("크기", 90, 1).Col("비율", 130).Col("파일 수", 80, 1).Col("마지막으로 바뀜", 110).Col("무엇인가요", 300); else if (i == 1) l.Col("이름", 230).Col("크기", 90, 1).Col("마지막으로 바뀜", 110).Col("있는 곳", 260).Col("무엇인가요", 260); else l.Col("앞의 자리", 280).Col("옮긴 곳", 280).Col("크기", 90, 1).Col("옮긴 날", 100).Col("상태", 220); }
        static string Day(long ft) => ft <= 0 ? "" : Vfs.Ft(ft).ToString("yyyy-MM-dd");

        async void Start(bool again)
        {
            _ct?.Cancel(); if (_root == null) return; if (!again && _seen.ContainsKey(_root)) { Show_(); return; } var c = _ct = new CancellationTokenSource(); string root = _root; SpaceScan s = null; Exception er = null; _seen.Remove(root); _dir = null; _again.Text = I18n.T("멈추기"); _bar.Visible = true; _bar.Value = 0; Show_(); long used = 0; try { var d = new DriveInfo(root); used = d.TotalSize - d.TotalFreeSpace; } catch (Exception ex) when (ex is ArgumentException || ex is IOException) { }
            await Task.Run(() => { try { s = SpaceScan.Run(root, c.Token, x => { try { BeginInvoke(new Action(() => { if (_ct != c) return; _bar.Value = used > 0 ? Math.Min(0.99, (double)x.Bytes / used) : 0; _say.Text = I18n.F("훑는 중 · 파일 {0}개 · {1}", x.Files.ToString("N0"), Kit.Size(x.Bytes)); })); } catch (InvalidOperationException) { } }); } catch (OperationCanceledException) { } catch (Exception ex) { er = ex; } }); if (IsDisposed || _ct != c) return; _ct = null; _bar.Visible = false; _again.Text = I18n.T("다시 보기"); if (er != null) Kit.Log("공간 훑기: " + er); if (s != null) _seen[root] = s; Show_(); if (s == null) _say.Text = er != null ? er.Message : I18n.T("멈췄습니다.");
        }
        public void Show_() => Show_(null);
        void Show_(SpaceDir pick)
        {
            bool away = _tab == 2; _drive.Visible = !away; _again.Visible = !away; SpaceScan s = null; if (_root != null) _seen.TryGetValue(_root, out s); if (DevShot.On && s == null && _root != null) s = _seen[_root] = Demo.Scan(_root); if (_dir == null && s != null) _dir = s.Root; _up.Visible = _tab == 0 && _dir?.Up != null; var rows = new List<TRow>(); string say = ""; var t = T.Cur;
            Color? Tone(Hint h) => h == Hint.Again ? t.Good : h == Hint.Keep ? t.SubText : (Color?)null; string Say(Hint h, string x) => h == Hint.None ? "" : SpaceHint.Word(h) + (x.Length > 0 ? " · " + x : "");
            if (away)
            {
                _path.Text = I18n.T("앞의 자리에 연결을 남기고 다른 드라이브로 옮긴 폴더입니다. 프로그램은 앞의 경로 그대로 씁니다."); long sum = 0; foreach (var a in DevShot.On ? Demo.Away : Moves.All.OrderByDescending(a => a.Time).ToList()) { var st = DevShot.On ? a.Vol : Moves.StateText(a); bool ok = DevShot.On ? a.Id == "0" : Moves.StateOf(a) == AwayState.Ok; sum += a.Size; rows.Add(new TRow(a, a.From, a.To, Kit.Size(a.Size), a.Time.ToLocalTime().ToString("yyyy-MM-dd"), ok ? st : "⚠ " + st).K(a.From, a.To, a.Size, a.Time, st)); }
                say = rows.Count == 0 ? I18n.T("아직 없습니다. '폴더별' 에서 큰 폴더를 골라 '자리 남기고 옮기기' 를 누르세요.") : I18n.F("{0}개 · 모두 {1}", rows.Count, Kit.Size(sum));
            }
            else if (s == null) { _path.Text = _root ?? ""; say = _ct != null ? I18n.T("훑는 중…") : I18n.T("'다시 보기' 를 누르면 드라이브를 훑습니다. 읽기만 합니다."); }
            else if (_tab == 0)
            {
                var d = _dir; _path.Text = d.Path + "   ·   " + Kit.Size(d.Size); double max = Math.Max(1, d.Size); foreach (var x in (d.Subs ?? new List<SpaceDir>()).Take(2000)) { var (h, w) = SpaceHint.Of(x.Path, true, x.Size); rows.Add(new TRow(x, Safe.Show(x.Name) + (x.Closed && x.Size == 0 ? "  (" + I18n.T("열 수 없음") + ")" : ""), Kit.Size(x.Size), (x.Size / max * 100).ToString("0.0") + "%", x.Files.ToString("N0"), Day(x.Newest), Say(h, w)) { Bar = x.Size / max, Fore = Tone(h) }.K(x.Name, x.Size, x.Size, x.Files, x.Newest, w)); }
                if (d.OwnFiles > 0) rows.Add(new TRow(null, I18n.T("(이 폴더의 파일)"), Kit.Size(d.Own), (d.Own / max * 100).ToString("0.0") + "%", d.OwnFiles.ToString("N0"), "", "") { Bar = d.Own / max, Fore = t.SubText }.K("~", d.Own, d.Own, d.OwnFiles, 0L, "")); rows = rows.OrderByDescending(r => (long)r.Keys[1]).ToList();
                say = I18n.F("파일 {0}개 · {1} 에 훑음. 두 번 누르면 안으로, Backspace 로 위로.", s.Root.Files.ToString("N0"), s.Time.ToString("HH:mm")) + (s.Denied > 0 ? " " + I18n.F("열 수 없는 폴더 {0}개는 빠졌습니다.", s.Denied.ToString("N0")) : "");
            }
            else { _path.Text = I18n.T("이 드라이브에서 가장 큰 파일들"); foreach (var f in s.Big) { var (h, w) = SpaceHint.Of(f.path, false, f.size); string n = Path.GetFileName(f.path), dn = Path.GetDirectoryName(f.path); rows.Add(new TRow((f.path, f.size, f.time), Safe.Show(n), Kit.Size(f.size), Day(f.time), dn, Say(h, w)) { Fore = Tone(h) }.K(n, f.size, f.time, dn, w)); } say = I18n.T("휴지통으로 보낸 것은 휴지통을 비워야 자리가 생깁니다."); }
            _list.SetRows(rows); int k = pick == null ? -1 : rows.FindIndex(r => r.Tag == pick); _list.SelectedIndices.Clear(); if (k >= 0) { _list.SelectedIndices.Add(k); _list.EnsureVisible(k); } _say.Text = say; Buttons();
        }
        void Buttons()
        {
            var x = Sel; var d = x as SpaceDir; var a = x as AwayDir; bool f = x is ValueTuple<string, long, long>; _move.Visible = _tab == 0; _bin.Visible = _tab != 2; _open.Visible = true; _back.Visible = _mend.Visible = _drop.Visible = _tab == 2; _open.Enabled = x != null; var h = d != null ? SpaceHint.Of(d.Path, true, d.Size).kind : f ? SpaceHint.Of(Path_, false, 0).kind : Hint.None; _move.Enabled = d != null && h != Hint.Keep && (DevShot.On || Moves.Why(d.Path, null) == null); _bin.Enabled = (d != null || f) && h != Hint.Keep && !(d != null && !DevShot.On && Fs.Keep(d.Path) != null && h != Hint.Again);
            var st = a == null ? AwayState.Busy : DevShot.On ? AwayState.Ok : Moves.StateOf(a); _back.Enabled = st == AwayState.Ok; _mend.Enabled = a != null && (st == AwayState.NoLink || st == AwayState.NoTarget || st == AwayState.NoDrive); _drop.Enabled = a != null && st != AwayState.Busy;
            if (Path_ != null && a == null) { var hw = SpaceHint.Of(Path_, d != null, d?.Size ?? 0); if (hw.say.Length > 0) _say.Text = SpaceHint.Word(hw.kind) + " · " + hw.say; }
            if (d != null && _tab == 0 && !_move.Enabled && h != Hint.Keep && !DevShot.On) { var w = Moves.Why(d.Path, null); if (w != null) _say.Text = w; }
        }
        async void Enter_(SpaceDir d) { if (d.Cutoff) { try { await Task.Run(() => SpaceScan.Fill(d, default(CancellationToken))); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Kit.Log(ex.Message); } if (IsDisposed) return; } if ((d.Subs?.Count ?? 0) == 0 && d.OwnFiles == 0) return; _dir = d; Show_(); }
        void Bin_()
        {
            var p = Path_; if (p == null) return; long n = Sel is SpaceDir sd ? sd.Size : Sel is ValueTuple<string, long, long> f ? f.Item2 : 0; if (!Dialogs.Confirm(_m, I18n.F("휴지통으로 보낼까요?\n\n{0}\n{1}\n\n휴지통을 비우기 전에는 되살릴 수 있고, 비워야 자리가 생깁니다.", p, Kit.Size(n)), "휴지통으로", "취소", true)) return; var node = Sel as SpaceDir; var file = Sel;
            Try(() => { var j = Ops.Delete(ClipX.Items(new[] { p }), Path.GetDirectoryName(p), false); void After() { if (Native.Exists(p)) { Dialogs.Error(_m, j.Failed.FirstOrDefault()?.Error ?? I18n.T("지우지 못했습니다.")); return; } if (node != null) SpaceScan.Drop(node); else if (_root != null && _seen.TryGetValue(_root, out var s)) s.Big.RemoveAll(x => x.path == p); Show_(); } Wait(j, After); });
        }
        void Wait(Job j, Action a) { void Go() { try { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); } catch (InvalidOperationException) { } } if (j.State == JobState.Queued || j.State == JobState.Running || j.State == JobState.Paused) j.Finished += _ => Go(); else Go(); }
        void Back_(AwayDir a) { if (!Dialogs.Confirm(_m, I18n.F("앞의 자리로 도로 가져옵니다.\n\n{0}\n→ {1}\n\n{2}. 이 폴더를 쓰는 프로그램은 먼저 닫아 주세요.", a.To, a.From, Kit.Size(a.Size)), "도로 가져오기")) return; Try(() => MainForm.Start(Moves.BackSpec(a))); }

        /// <summary>옮길 곳을 묻고 작업으로 (공간 화면 · 파일 화면 공통)</summary>
        public static void Move_(Form owner, string from, Action done = null)
        {
            try
            {
                var w = Moves.Why(from, null); if (w != null) { Dialogs.Info(owner, w, I18n.T("자리 남기고 옮기기")); return; } TInput box = null; Label note = null; string why = null; int r = Dialogs.Custom(owner, "자리 남기고 옮기기", I18n.F("{0}\n\n폴더를 다른 드라이브로 옮기고 이 자리에는 연결을 남깁니다. 프로그램은 앞의 경로 그대로 쓰고, '공간 › 옮겨 둔 폴더' 에서 언제든 도로 가져올 수 있습니다. 이 폴더를 쓰는 프로그램은 먼저 닫아 주세요. 게임은 그 게임의 실행기에 옮기기가 있으면 그쪽이 더 좋습니다.", from), new[] { "옮기기", "취소" }, b =>
                {
                    box = new TInput(430); box.Text = Kit.Get("moves.dest", ""); var br = new TButton("찾아보기…", BtnKind.Normal, ""); br.Click += (s, e) => { var p = FolderPicker.Pick(b, "옮길 곳 고르기", box.Text); if (p != null) box.Text = p; }; b.Body.Controls.Add(L.Text(I18n.T("옮길 곳 (이 폴더 안에 같은 이름으로)"), true)); b.Body.Controls.Add(L.Row(box, br)); note = L.Text(" ", true, 560); note.Tag = "raw"; note.MinimumSize = new Size(T.Dpi(200), T.Fh(44)); b.Body.Controls.Add(note);
                    void Look() { string d = box.Text.Trim().Trim('"'); why = d.Length < 3 || !Path.IsPathRooted(d) ? I18n.T("다른 드라이브의 폴더를 고르세요.") : null; try { if (why == null) why = Moves.Why(from, d); if (why == null) { long fr = Engine.FreeOf(d); note.Text = (Fs.Warn(d) ?? "") + (fr >= 0 ? (Fs.Warn(d) != null ? " " : "") + I18n.F("남은 공간 {0}", Kit.Size(fr)) : ""); note.ForeColor = T.Cur.SubText; return; } } catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is NotSupportedException) { why = ex.Message; } note.Text = why; note.ForeColor = d.Length == 0 ? T.Cur.SubText : T.Cur.Danger; } box.Box.TextChanged += (s, e) => Look(); Look(); b.Shown += (s, e) => box.Box.Focus();
                }, 640); if (r != 0) return; if (why != null) { Dialogs.Error(owner, why); return; } string to = Path.GetFullPath(box.Text.Trim().Trim('"')); Kit.Set("moves.dest", to); var j = MainForm.Start(Moves.Spec(from, to));
                if (done != null) j.Finished += _ => { try { owner.BeginInvoke(done); } catch (InvalidOperationException) { } };
            }
            catch (Exception ex) { Kit.Log("자리 남기고 옮기기: " + ex.Message); Dialogs.Error(owner, ex.Message); }
        }

        /// <summary>그림용으로 지어낸 것</summary>
        static class Demo
        {
            const long G = 1L << 30; public static readonly (string, string)[] Drives = { (@"C:\", "C: Windows · " + I18n.F("{0} 중 {1} 남음", "500 GB", "90 GB")), (@"D:\", "D: · " + I18n.F("{0} 중 {1} 남음", "2.0 TB", "1.1 TB")) };
            public static SpaceScan Scan(string root)
            {
                var r = new SpaceDir { Name = root, Subs = new List<SpaceDir>() }; long now = DateTime.Now.ToFileTime(); void A(string n, double g, long f, int days) { var x = new SpaceDir { Name = n, Up = r, Size = (long)(g * G), Files = f, Newest = now - TimeSpan.FromDays(days).Ticks }; r.Subs.Add(x); r.Size += x.Size; r.Files += f; }
                A("게임", 164.2, 48210, 2); A("Users", 96.4, 311204, 0); A("Windows", 41.8, 182330, 0); A("작업", 38.6, 20411, 1); A("가상 컴퓨터", 30.1, 14, 40); A("Program Files", 22.7, 91022, 3); A("$Recycle.Bin", 6.3, 812, 0); A("ProgramData", 4.9, 15220, 0); r.Own = 9 * G; r.OwnFiles = 3; r.Size += r.Own; var s = new SpaceScan { Root = r, Done = true, Time = new DateTime(2027, 1, 2, 14, 20, 0), Denied = 12 }; foreach (var (p, g, d) in new[] { (@"C:\가상 컴퓨터\시험용.vhdx", 30.0, 40), (@"C:\작업\영상\여행 편집본.mp4", 12.4, 30), (@"C:\pagefile.sys", 8.0, 0), (@"C:\Users\나\Downloads\설치용.iso", 5.8, 210), (@"C:\Users\나\AppData\Local\CrashDumps\앱.dmp", 1.2, 9) }) s.Big.Add((p, (long)(g * G), now - TimeSpan.FromDays(d).Ticks)); return s;
            }
            public static List<AwayDir> Away => new List<AwayDir> { new AwayDir { Id = "0", From = @"C:\게임\별의 항해", To = @"D:\옮긴 폴더\별의 항해", Size = 72 * G, Time = new DateTime(2027, 1, 1), Vol = I18n.T("잘 이어져 있음") }, new AwayDir { Id = "1", From = @"C:\작업\원본 사진", To = @"E:\보관\원본 사진", Size = 31 * G, Time = new DateTime(2026, 12, 20), Vol = I18n.T("드라이브가 연결되어 있지 않음") } };
        }
    }
}
