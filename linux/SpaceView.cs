// 공간 화면: 디스크를 무엇이 채우는지 · 큰 파일 · 옮겨 둔 폴더 (Windows 판의 SpaceView.cs 와 같은 기능)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using NowKit;
using NowKit.UI;
using Path = System.IO.Path;

namespace MapNow
{
    sealed class SpaceView : DockPanel
    {
        static readonly Dictionary<string, SpaceScan> _seen = new(); static string _root; static int _tab; static SpaceDir _dir; readonly MainWindow _m; readonly TSegment _seg; readonly TCombo _disk; readonly TButton _again, _up, _move, _back, _mend, _drop, _open, _bin; readonly TextBlock _path = L.Text(" "), _say = L.Text(" ", true); readonly TProgress _bar = new() { IsVisible = false }; readonly TList[] _l = new TList[3]; readonly List<string> _roots = new(); CancellationTokenSource _ct; bool _fill;
        /// <summary>그림용 · 시험용: 디스크 대신 볼 폴더</summary>
        public static string Only; public static int Tab { set => _tab = value; }
        public SpaceView(MainWindow m)
        {
            _m = m; LastChildFill = true; foreach (var d in Only != null ? new List<(string at, string text)> { (Only, Path.GetFileName(Only)) } : Disks.Shown().Where(d => d.Kind != DiskKind.Network).Select(d => { var (f, t) = Disks.Space(d.At); return (at: d.At, text: d.Title + (t > 0 ? " · " + I18n.F("{0} 중 {1} 남음", Kit.Size(t), Kit.Size(f)) : "")); }).ToList()) { _roots.Add(d.at); } _root = _root != null && _roots.Contains(_root) ? _root : _roots.FirstOrDefault();
            _disk = new TCombo(290, (Only != null ? _roots.Select(r => (object)Path.GetFileName(r)) : Disks.Shown().Where(d => d.Kind != DiskKind.Network).Select(d => { var (f, t) = Disks.Space(d.At); return (object)(d.Title + (t > 0 ? " · " + I18n.F("{0} 중 {1} 남음", Kit.Size(t), Kit.Size(f)) : "")); })).ToArray()) { SelectedIndex = Math.Max(0, _roots.IndexOf(_root)) }; _seg = new TSegment("폴더별", "큰 파일", "옮겨 둔 폴더") { SelectedIndex = _tab };
            _again = new TButton("다시 보기", BtnKind.Normal, "refresh", () => { if (_ct != null) _ct.Cancel(); else if (_tab == 2) Show_(); else Start(true); }); _up = new TButton("위 폴더", BtnKind.Ghost, "up", Up); _move = new TButton("자리 남기고 옮기기…", BtnKind.Primary, "send", () => { if (Sel is SpaceDir d) Move_(_m, d.Path, () => { if (Fs.IsLink(d.Path)) SpaceScan.Drop(d); Show_(); }); }); _back = new TButton("도로 가져오기…", BtnKind.Primary, "back", Back_); _mend = new TButton("연결 다시 만들기", BtnKind.Normal, "link", () => { if (Sel is AwayDir a) _m.Safe(async () => { await Task.Run(() => Moves.Mend(a)); Show_(); }); });
            _drop = new TButton("목록에서 빼기", BtnKind.Ghost, null, () => { if (Sel is AwayDir a) _m.Safe(async () => { if (!await Dialogs.Confirm(_m, I18n.F("목록에서만 뺍니다. 폴더와 연결은 그대로 두고, 여기서 도로 가져올 수는 없게 됩니다.\n\n{0}", a.From), "목록에서 빼기")) return; Moves.Forget(a); Show_(); }); }); _open = new TButton("SwiftExplorer 로 열기", BtnKind.Normal, "folder", () => { if (Path_ is { } p) _m.OpenHere(p); }); _bin = new TButton("휴지통으로…", BtnKind.Danger, "trash", Bin_);
            var top = L.Row(_seg, _disk, _again); top.Margin = new Thickness(0, 0, 0, 8); SetDock(top, Dock.Top); Children.Add(top); var at = new DockPanel { Margin = new Thickness(0, 0, 0, 6) }; SetDock(_up, Dock.Left); _up.Margin = new Thickness(0, 0, 8, 0); _path.VerticalAlignment = VerticalAlignment.Center; _path.TextTrimming = TextTrimming.PrefixCharacterEllipsis; _path.TextWrapping = TextWrapping.NoWrap; at.Children.Add(_up); at.Children.Add(_path); SetDock(at, Dock.Top); Children.Add(at); SetDock(_bar, Dock.Top); Children.Add(_bar);
            var low = L.Row(_move, _back, _mend, _open, _bin, _drop); low.Margin = new Thickness(0, 8, 0, 0); SetDock(low, Dock.Bottom); Children.Add(low); _say.Margin = new Thickness(0, 8, 0, 0); SetDock(_say, Dock.Bottom); Children.Add(_say); var mid = new Panel(); for (int i = 0; i < 3; i++) { var l = _l[i] = new TList { EmptyText = "" }; if (i == 0) l.Col("이름", 200).Col("크기", 80, 1).Col("비율", 60, 1).Col("파일 수", 88, 1).Col("마지막으로 바뀜", 110).Col("무엇인가요", 330); else if (i == 1) l.Col("이름", 190).Col("크기", 80, 1).Col("마지막으로 바뀜", 110).Col("있는 곳", 210).Col("무엇인가요", 260); else l.Col("앞의 자리", 210).Col("옮긴 곳", 210).Col("크기", 80, 1).Col("옮긴 날", 100).Col("상태", 250); l.SetRowHeight(30); l.SelectionChanged += Buttons; l.RowActivated += r => { if (r.Tag is SpaceDir d) Enter(d); else if (Path_ is { } p) _m.OpenHere(p); }; l.KeyDown += (s, e) => { if (e.Key == Key.Back) { Up(); e.Handled = true; } else if (e.Key == Key.Delete && _bin.IsVisible && _bin.IsEnabled) { Bin_(); e.Handled = true; } else if (e.Key == Key.F5) { Start(true); e.Handled = true; } }; mid.Children.Add(l); } Children.Add(mid);
            _seg.SelectedIndexChanged += (s, e) => { _tab = Math.Max(0, _seg.SelectedIndex); Show_(); }; _disk.SelectedIndexChanged += (s, e) => { if (_fill || _disk.SelectedIndex < 0) return; _root = _roots[_disk.SelectedIndex]; _dir = null; Start(false); }; Action ch = () => Dispatcher.UIThread.Post(() => { if (_tab == 2) Show_(); }); AttachedToVisualTree += (s, e) => Moves.Changed += ch; DetachedFromVisualTree += (s, e) => { Moves.Changed -= ch; _ct?.Cancel(); }; Show_(); if (_root != null && !_seen.ContainsKey(_root)) Start(false);
        }
        object Sel => _l[_tab].SelectedRows.FirstOrDefault()?.Tag; string Path_ => Sel switch { SpaceDir d => d.Path, AwayDir a => a.From, ValueTuple<string, long, long> f => f.Item1, _ => null }; void Up() { if (_tab == 0 && _dir?.Up != null) { _dir = _dir.Up; Show_(); } } static string Day(long ns) => ns <= 0 ? "" : DateTime.UnixEpoch.AddTicks(ns / 100).ToLocalTime().ToString("yyyy-MM-dd");
        async void Start(bool again)
        {
            _ct?.Cancel(); if (_root == null) return; if (!again && _seen.ContainsKey(_root)) { Show_(); return; } var c = _ct = new CancellationTokenSource(); string root = _root; _seen.Remove(root); _dir = null; _again.Text = "멈추기"; _bar.IsVisible = true; _bar.Value = 0; Show_(); var (free, total) = Disks.Space(root); SpaceScan s = null; string er = null;
            try { s = await Task.Run(() => SpaceScan.Run(root, c.Token, x => Dispatcher.UIThread.Post(() => { if (_ct != c) return; _bar.Value = total > free ? Math.Min(0.99, (double)x.Bytes / (total - free)) : 0; _say.Text = I18n.F("훑는 중 · 파일 {0}개 · {1}", x.Files.ToString("N0"), Kit.Size(x.Bytes)); }))); } catch (OperationCanceledException) { } catch (Exception ex) { er = ex.Message; Kit.Log("공간 훑기: " + ex); } if (_ct != c) return; _ct = null; _bar.IsVisible = false; _again.Text = "다시 보기"; if (s != null) _seen[root] = s; Show_(); if (s == null) _say.Text = er ?? I18n.T("멈췄습니다.");
        }
        void Show_()
        {
            bool away = _tab == 2; _disk.IsVisible = _again.IsVisible = !away; for (int i = 0; i < 3; i++) _l[i].IsVisible = i == _tab; SpaceScan s = null; if (_root != null) _seen.TryGetValue(_root, out s); _dir ??= s?.Root; _up.IsVisible = _tab == 0 && _dir?.Up != null; var rows = new List<TRow>(); string say = ""; string Say(Hint h, string x) => h == Hint.None ? "" : SpaceHint.Word(h) + (x.Length > 0 ? " · " + x : ""); IBrush Tone(Hint h) => h == Hint.Again ? T.Good : h == Hint.Keep ? T.SubText : null;
            if (away) { _path.Text = I18n.T("앞의 자리에 연결을 남기고 다른 드라이브로 옮긴 폴더입니다. 프로그램은 앞의 경로 그대로 씁니다."); long sum = 0; foreach (var a in Moves.All.OrderByDescending(a => a.Time)) { bool ok = Moves.StateOf(a) == AwayState.Ok; sum += a.Size; rows.Add(new TRow(a, a.From, a.To, Kit.Size(a.Size), a.Time.ToLocalTime().ToString("yyyy-MM-dd"), (ok ? "" : "⚠ ") + Moves.StateText(a)).K(a.From, a.To, a.Size, a.Time, ok ? 0 : 1)); } say = rows.Count == 0 ? I18n.T("아직 없습니다. '폴더별' 에서 큰 폴더를 골라 '자리 남기고 옮기기' 를 누르세요.") : I18n.F("{0}개 · 모두 {1}", rows.Count, Kit.Size(sum)); }
            else if (s == null) { _path.Text = _root ?? ""; say = I18n.T(_ct != null ? "훑는 중…" : "'다시 보기' 를 누르면 드라이브를 훑습니다. 읽기만 합니다."); }
            else if (_tab == 0) { var d = _dir; double max = Math.Max(1, d.Size); _path.Text = I18n.Keep(d.Path + "   ·   " + Kit.Size(d.Size)); string P(long n) => (n / max * 100).ToString("0.0") + "%"; foreach (var x in (d.Subs ?? new()).Take(2000)) { var (h, w) = SpaceHint.Of(x.Path, true, x.Size); rows.Add(new TRow(x, Safe.Show(x.Name) + (x.Closed && x.Size == 0 ? "  (" + I18n.T("열 수 없음") + ")" : ""), Kit.Size(x.Size), P(x.Size), x.Files.ToString("N0"), Day(x.Newest), Say(h, w)) { Icon = "folder", Fore = Tone(h) }.K(x.Name, x.Size, x.Size, x.Files, x.Newest, w)); } if (d.OwnFiles > 0) rows.Add(new TRow(null, I18n.T("(이 폴더의 파일)"), Kit.Size(d.Own), P(d.Own), d.OwnFiles.ToString("N0"), "", "") { Icon = "file", Fore = T.SubText }.K("~", d.Own, d.Own, d.OwnFiles, 0L, "")); rows = rows.OrderByDescending(r => (long)r.Keys[1]).ToList(); say = I18n.F("파일 {0}개 · {1} 에 훑음. 두 번 누르면 안으로, Backspace 로 위로.", s.Root.Files.ToString("N0"), s.Time.ToString("HH:mm")) + (s.Denied > 0 ? " " + I18n.F("열 수 없는 폴더 {0}개는 빠졌습니다.", s.Denied.ToString("N0")) : ""); }
            else { _path.Text = I18n.T("이 드라이브에서 가장 큰 파일들"); foreach (var f in s.Big) { var (h, w) = SpaceHint.Of(f.path, false, f.size); string n = Path.GetFileName(f.path), dn = Path.GetDirectoryName(f.path); rows.Add(new TRow((f.path, f.size, f.time), Safe.Show(n), Kit.Size(f.size), Day(f.time), dn, Say(h, w)) { Icon = Icons.Of(n, false, false), Fore = Tone(h) }.K(n, f.size, f.time, dn, w)); } say = I18n.T("휴지통으로 보낸 것은 휴지통을 비워야 자리가 생깁니다."); }
            _l[_tab].SetRows(rows); _say.Text = say; Buttons();
        }
        void Buttons()
        {
            var d = Sel as SpaceDir; var a = Sel as AwayDir; bool f = Sel is ValueTuple<string, long, long>; _move.IsVisible = _tab == 0; _bin.IsVisible = _tab != 2; _back.IsVisible = _mend.IsVisible = _drop.IsVisible = _tab == 2; _open.IsEnabled = Path_ != null; var h = Path_ == null || a != null ? Hint.None : SpaceHint.Of(Path_, d != null, d?.Size ?? 0).kind; string w = d != null ? Moves.Why(d.Path, null) : null; _move.IsEnabled = d != null && h != Hint.Keep && w == null; _bin.IsEnabled = (d != null || f) && h != Hint.Keep && !(d != null && Fs.Keep(d.Path) != null && h != Hint.Again); if (Path_ != null && a == null) { var x = SpaceHint.Of(Path_, d != null, d?.Size ?? 0).say; _say.Text = x.Length > 0 ? SpaceHint.Word(h) + " · " + x : h != Hint.Keep && w != null ? w : _say.Text; }
            var st = a == null ? AwayState.Busy : Moves.StateOf(a); _back.IsEnabled = st == AwayState.Ok; _mend.IsEnabled = a != null && st is AwayState.NoLink or AwayState.NoTarget or AwayState.NoDrive; _drop.IsEnabled = a != null && st != AwayState.Busy;
        }
        async void Enter(SpaceDir d) { if (d.Cutoff) try { await Task.Run(() => SpaceScan.Fill(d, default)); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Kit.Log(ex.Message); } if ((d.Subs?.Count ?? 0) == 0 && d.OwnFiles == 0) return; _dir = d; Show_(); }
        void Bin_() => _m.Safe(async () =>
        {
            var x = Sel; if (Path_ is not { } p) return; long n = x is SpaceDir sd ? sd.Size : x is ValueTuple<string, long, long> f ? f.Item2 : 0; if (Bin.Cannot(p) is { } no) throw new IOException(no); if (!await Dialogs.Confirm(_m, I18n.F("휴지통으로 보낼까요?\n\n{0}\n{1}\n\n휴지통을 비우기 전에는 되살릴 수 있고, 비워야 자리가 생깁니다.", p, Kit.Size(n)), "휴지통으로", "취소", true)) return;
            var j = Ops.Delete(new List<string> { p }, false); _m.Watch(j); j.Finished += _ => Dispatcher.UIThread.Post(Gone); if (!Jobs.Live(j)) Gone(); void Gone() { if (Fs.Exists(p)) return; if (x is SpaceDir d) { if (d.Up?.Subs?.Contains(d) == true) SpaceScan.Drop(d); } else if (_seen.TryGetValue(_root, out var s)) s.Big.RemoveAll(b => b.path == p); Show_(); }
        });
        void Back_() => _m.Safe(async () => { if (Sel is not AwayDir a) return; if (await Dialogs.Confirm(_m, I18n.F("앞의 자리로 도로 가져옵니다.\n\n{0}\n→ {1}\n\n{2}. 이 폴더를 쓰는 프로그램은 먼저 닫아 주세요.", a.To, a.From, Kit.Size(a.Size)), "도로 가져오기")) _m.Watch(Jobs.Add(Moves.BackSpec(a), null, Ask.Sure(_m))); });

        /// <summary>옮길 곳을 묻고 작업으로 (공간 화면 · 파일 화면 공통)</summary>
        public static void Move_(MainWindow m, string from, Action done = null) => m.Safe(async () =>
        {
            if (Moves.Why(from, null) is { } w) { await Dialogs.Info(m.Front, w); return; } var box = new TInput(430, "옮길 곳 고르기", Kit.Get("moves.dest", "")); var note = L.Text(" ", true); string why = null; int r = await Dialogs.Custom(m.Front, "자리 남기고 옮기기", I18n.F(About, from), new[] { "옮기기", "취소" }, b =>
            {
                b.Body.Children.Add(L.Text("옮길 곳 (이 폴더 안에 같은 이름으로)", true)); b.Body.Children.Add(L.Row(box, new TButton("고르기…", BtnKind.Normal, "folder", async () => { if (await Files.Folder(m.Front, "옮길 곳 고르기") is { } p) box.Text = p; }))); b.Body.Children.Add(note);
                void Look() { string d = (box.Text ?? "").Trim(); why = d.Length < 2 || d[0] != '/' ? I18n.T("다른 드라이브의 폴더를 고르세요.") : null; try { why ??= Moves.Why(from, d); if (why == null) { long f = Engine.FreeOf(d); note.Text = (Fs.Warn(d) is { } x ? x + " " : "") + (f >= 0 ? I18n.F("남은 공간 {0}", Kit.Size(f)) : ""); return; } } catch (Exception ex) when (ex is ArgumentException or IOException) { why = ex.Message; } note.Text = why; } box.TextChanged += (s, e) => Look(); Look();
            }, 640); if (r != 0) return; if (why != null) { await Dialogs.Error(m.Front, why); return; } string to = Path.GetFullPath(box.Text.Trim()); Kit.Set("moves.dest", to); var j = Jobs.Add(Moves.Spec(from, to), null, Ask.Sure(m.Front)); m.Watch(j); if (done != null) { j.Finished += _ => Dispatcher.UIThread.Post(done); if (!Jobs.Live(j)) done(); }
        });
        public const string About = "{0}\n\n폴더를 다른 드라이브로 옮기고 이 자리에는 연결을 남깁니다. 프로그램은 앞의 경로 그대로 쓰고, '공간 › 옮겨 둔 폴더' 에서 언제든 도로 가져올 수 있습니다. 이 폴더를 쓰는 프로그램은 먼저 닫아 주세요. 게임은 그 게임의 실행기에 옮기기가 있으면 그쪽이 더 좋습니다.";
    }
}
