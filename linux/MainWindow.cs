// 창: SwiftSearch · SwiftMV · SwiftCommand 세 화면과 설정. 파일을 바꾸는 일은 모두 여기의 Transfer · Delete 를 거쳐 대기열로
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using MapNow.Find;
using NowKit;
using NowKit.UI;
using Path = System.IO.Path;

namespace MapNow
{
    sealed class MainWindow : KitWindow
    {
        public static MainWindow I { get; private set; } SearchView _search; CommandView _cmd; Explorer _ex; readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromMilliseconds(500) }; readonly string[] _args;
        public MainWindow() : base(1180, 760)
        {
            I = this; _args = NowApp.Args; AddFillPage("search", Modes.Search, "search", () => { _search = new SearchView(); return FillPage(Modes.Search, "이름만 치면 바로 찾습니다.", _search); }); AddPage("mv", Modes.MV, "send", Mover); AddFillPage("space", "공간", "disk", () => FillPage("공간", "무엇이 디스크를 채우는지 보고, 자리를 남긴 채 옮깁니다. 보는 것은 읽기만 합니다.", new SpaceView(this))); AddFillPage("command", Modes.Command, "folder", () => { _cmd = new CommandView(this); return FillPage(Modes.Command, "두 창으로 파일을 정리하고 다룹니다.", _cmd); }); AddFillPage("explore", Modes.Explorer, "apps", Explore); ExtraSettings = Set_; AddSettingsPage();
            Jobs.Changed += () => Dispatcher.UIThread.Post(JobsChanged); _tick.Tick += (s, e) => Tick(); Hotkey.Changed += () => { if (Page == "settings") RefreshSoon(); }; AddHandler(KeyDownEvent, (s, e) => { if (e.KeyModifiers == KeyModifiers.Control && e.Key == Key.K && Body.IsEnabled) { e.Handled = true; QuickBar.Toggle(); } }, RoutingStrategies.Tunnel); KeyDown += (s, e) => { if (!e.Handled && Page == "command" && _cmd != null && Body.IsEnabled && !(e.Source is TextBox) && (e.Key is >= Key.F2 and <= Key.F8 or Key.Delete || e.KeyModifiers == KeyModifiers.Control) && _cmd.Key(_cmd.Active, e.Key, e.KeyModifiers)) e.Handled = true; };
            KeyDown += (s, e) => { if (!e.Handled && Page == "explore" && _ex != null && Body.IsEnabled && !(e.Source is TextBox) && _ex.Key(_ex.Now_, e.Key, e.KeyModifiers)) e.Handled = true; }; Activated += (s, e) => ExWindow.Last = null;
            Activated += (s, e) => Used(Page); string first = Start(_args, true) ?? (Modes.Start == "last" ? Kit.Get("mode.last", "command") : Modes.Start); if (!Shot.On) Opened += (s, e) => { if (Page != first) ShowPage(first); };
#if NOWSHOT
            Scenes.Add(this);
#endif
        }
        // ── SwiftExplorer ──
        /// <summary>지금 앞에 있는 창 (묻는 창 · 알림이 뜰 곳)</summary>
        public KitWindow Front => ExWindow.Last is { IsVisible: true } w ? w : this; public new void Toast(string t) { if (Front == this) base.Toast(t); else Front.Toast(t); } public new void Banner(string t, params (string text, Action act, bool primary)[] b) { if (Front == this || t == null) base.Banner(t, b); if (Front != this) Front.Toast(t ?? ""); }
        public void Come() { if (Front == this) NowApp.ShowMain(); else Front.Activate(); }
        protected override bool Bare(string page) { Used(page); return page == "explore" && !T.Notebook; } bool _torn;
        /// <summary>마지막에 쓴 모드 (창이 여럿이면 마지막에 앞에 있던 창의 것)</summary>
        public static void Used(string page) { if (!Shot.On && page is "search" or "mv" or "command" or "explore" && Kit.Get("mode.last", "") != page) Kit.Set("mode.last", page); }
        Control Explore() { ExStore.Load(); if (_ex == null) { TButton M(string key, string icon, string name) => new("", BtnKind.Ghost, icon, () => ShowPage(key), name); Control left = null; if (!T.Notebook) { var r = L.Row(M("search", "search", Modes.Search), M("mv", "send", Modes.MV), M("command", "folder", Modes.Command), M("settings", "settings", "설정")); r.ItemSpacing = 0; r.Margin = new Thickness(6, 0, 8, 0); r.VerticalAlignment = VerticalAlignment.Center; left = r; } _ex = new Explorer(this, ExStore.Main, left); } if (!_torn) { _torn = true; if (!Shot.On) Dispatcher.UIThread.Post(() => { foreach (var w in ExStore.Torn.ToList()) ExWindow.Open(w, false); Activate(); }, DispatcherPriority.Background); } return _ex; }
        protected override void OnRebuild() => _ex = null;
        /// <summary>폴더 열기 (파일이면 그 폴더에서 그 파일을 고른 채로). 이미 그 폴더를 보는 탭이 있으면 그 탭. 이미 떠 있는 탐색기가 있으면 그 창의 새 탭으로, 아니면 여기서</summary>
        void Explore(List<string> dirs, bool first) { ExStore.Load(); var x = first ? null : MapNow.Explorer.Live.FirstOrDefault(e => e.Host.IsVisible); if (x == null) { if (!first) NowApp.ShowMain(); ShowPage("explore"); x = _ex; } else { if (x.Host == this) NowApp.ShowMain(); else x.Host.Activate(); X11Help.Front(x.Host, NowApp.LastStart); } foreach (var p in dirs) { bool f = Nix.Stat(p, true) is { IsDir: false }; string d = f ? Path.GetDirectoryName(p) : Nix.NoSlash(p); int i = x.Win.Tabs.FindIndex(t => !t.Dual && t.Loc == d); if (i >= 0) { x.Select(i); if (f) x.Now_.Go(d, p); } else { var t = ExTab.At(d); if (f) t.Now.Cursor = p; x.Add(t, x.Win.Cur + 1); } } }
        readonly List<string> _ask = new(); bool _asking;
        /// <summary>밖에서 온 폴더 · 파일: 무엇으로 열지 한 번 묻고, '다음에도' 면 기억함</summary>
        async void Outside(List<string> l)
        {
            _ask.AddRange(l.Where(x => !_ask.Contains(x))); if (_asking || _ask.Count == 0) return; _asking = true; int r; var keep = new TCheck("다음에도 이렇게 열기 (설정에서 바꿀 수 있습니다)") { Checked = true }; try { r = await Dialogs.Custom(Front, "이 폴더를 무엇으로 열까요?", _ask.Count > 1 ? I18n.F("{0} 외 {1}개", Tilde(_ask[0]), _ask.Count - 1) : Tilde(_ask[0]), new[] { Modes.Explorer, Modes.Command, "취소" }, b => b.Body.Children.Add(keep), 520); } finally { _asking = false; }
            var g = _ask.ToList(); _ask.Clear(); if (r is not (0 or 1)) return; if (keep.Checked) FolderApp.With = r == 0 ? "explore" : "command"; if (r == 0) Explore(g, false); else foreach (var p in g) { bool f = Nix.Stat(p, true) is { IsDir: false }; OpenFolder(f ? Path.GetDirectoryName(p) : p, f ? p : null); }
        }
        /// <summary>파일 열기. 이름이 눈을 속이면 먼저 물음</summary>
        public void OpenFile(string p) { string n = Path.GetFileName(p); if (MapNow.Safe.Odd(n) is not { } odd) { Kit.Open(p); return; } Safe(async () => { if (await Dialogs.Confirm(Front, I18n.F("이 파일의 이름이 수상합니다.\n\n{0}\n\n{1}. 누가 보냈는지 모르면 열지 마세요.", MapNow.Safe.Show(n), odd), "그래도 열기", "열지 않기", true)) Kit.Open(p); }); }
        /// <summary>SwiftExplorer 로 그 폴더를 (파일이면 그 폴더에서 골라)</summary>
        public void OpenHere(string p) { if (Nix.Stat(p, true) == null) { Toast(I18n.F("찾을 수 없음: {0}", p)); return; } Explore(new List<string> { p }, false); }
        /// <summary>끝나지 못한 작업: 이어서 하거나 쓰다 만 것만 치움</summary>
        static List<Halted> _cut = new();
#if NOWSHOT
        public void DemoCut(Halted h) { _cut = new() { h }; }
#endif
        void CutCard(StackPanel f)
        {
            foreach (var x in _cut.ToList())
            {
                var h = x; var why = h.Block; var c = new TCard("끝나지 못한 작업"); c.Full(L.Text(I18n.Keep(h.Title))); c.Full(L.Text(I18n.F("{0} 에 시작했지만 전원이 나가거나, 앱이 꺼지거나, 드라이브가 빠져 멈췄습니다. 다 옮긴 것은 건너뛰고 나머지만 합니다.", h.Started.ToLocalTime().ToString("yyyy-MM-dd HH:mm")) + (why != null ? "\n" + why : ""), true));
                var go = new TButton("이어서 하기", BtnKind.Primary, "play", () => { _cut.Remove(h); Safe(async () => { var s = await Task.Run(() => Unfinished.Take(h)); Watch(Jobs.Add(s, Ask.Name(Front), Ask.Sure(Front))); RefreshPage(); }); }) { IsEnabled = why == null };
                c.Full(L.Row(go, new TButton("쓰다 만 것만 치우기", BtnKind.Normal, "trash", () => Safe(async () => { if (!await Dialogs.Confirm(this, I18n.T("쓰다 만 임시 파일만 지웁니다. 다 옮긴 파일과 원본은 그대로 둡니다. 이 작업은 더 이어서 할 수 없습니다."), "치우기")) return; _cut.Remove(h); int n = await Task.Run(() => Unfinished.Drop(h)); RefreshPage(); Toast(I18n.F("쓰다 만 파일 {0}개를 치웠습니다.", n)); })), new TButton("나중에", BtnKind.Ghost, null, () => { _cut.Remove(h); RefreshPage(); }))); f.Children.Add(c);
            }
        }
        /// <summary>켤 때: 옮기다 만 폴더를 마무리하고, 끝나지 못한 작업이 있으면 알림</summary>
        async Task Left() { if (Shot.On) return; var (say, cut) = await Task.Run(() => (Moves.Recover(), Unfinished.All())); foreach (var s in say) Toast(s); _cut = cut; if (cut.Count == 0) return; if (Page == "mv") RefreshPage(); else Banner(I18n.F("지난번에 끝나지 못한 작업이 {0}개 있습니다. 이어서 할 수 있습니다.", cut.Count), ("보기", () => { Banner(null); ShowPage("mv"); }, true), ("나중에", () => Banner(null), false)); }
        public void Places() { _cmd?.Sides(); foreach (var x in MapNow.Explorer.Live) x.Places(); }
        /// <summary>떼어 낸 창이 닫힘: 숨어 있던 본 창에 남은 일이 없으면 끝냄</summary>
        public void WindowGone() { if (!IsVisible && ExWindow.All.Count == 0 && !(Hotkey.On && Tray.Available) && !Jobs.Busy) Quit(); }
        public override bool HideOnClose => Hotkey.On && Tray.Available || ExWindow.All.Count > 0;
        /// <summary>창이 떠 있어야 하는 일 없이 단축키만 기다릴 때도 알림 영역에 나와 있게</summary>
        void TrayIcon() { if (Hotkey.On || Jobs.Busy) Tray.Show("SwiftHaul", () => NowApp.ShowMain(), ("찾기 막대", QuickBar.Toggle), (Modes.Search, () => { NowApp.ShowMain(); ShowPage("search"); }), (Modes.MV, () => { NowApp.ShowMain(); ShowPage("mv"); }), (Modes.Command, () => { NowApp.ShowMain(); ShowPage("command"); }), (null, null), ("끝내기", Quit)); else Tray.Hide(); }
                protected override async Task OnReady() { await Task.Run(MapNow.Menu.Refresh); _ = Left(); Hotkey.Apply(); if (Tray.Available) TrayIcon(); if (Hotkey.On || Page == "search") _ = Task.Run(Hub.Start); }
        public override bool FrontFor(string[] args) => !args.Contains("--bar") && !args.Contains("--explore") && !(args.Length > 0 && FolderApp.With == "explore" && !args[0].StartsWith("--"));
        public override void OnSecondInstance(string cwd, string[] args) { if (Start(args.Select(a => a.StartsWith("--") || a.Contains("://") ? a : Path.GetFullPath(a, cwd)).ToArray(), false) is { } p && p != Page) ShowPage(p); }
        /// <summary>인자를 보고 갈 화면 (할 일도 시작). 파일 · 폴더면 파일 화면</summary>
        string Start(string[] a, bool first)
        {
            var f = a.Where(x => !x.StartsWith("--")).Select(x => x.StartsWith("file://") ? Board.Paths(x).FirstOrDefault() : x).Where(x => x != null).ToList(); string v = a.FirstOrDefault(x => x.StartsWith("--")); void Later(Action go) { if (first) Opened += (s, e) => Dispatcher.UIThread.Post(go, DispatcherPriority.Background); else Dispatcher.UIThread.Post(go); } switch (v)
            {
                case "--bar": Later(() => { if (first && Hotkey.On && Tray.Available) Hide(); QuickBar.Toggle(); }); return null; case "--search": if (f.Count > 0) Later(() => Find(string.Join(" ", a.Where(x => !x.StartsWith("--")).Select(x => first ? x : Path.GetFileName(x))))); return "search"; case "--explore": Later(() => Explore(f.Select(x => Path.GetFullPath(x)).ToList(), first)); return "explore"; case "--mv": return "mv"; case "--copy-to": case "--move-to": Later(() => Send(f.Select(Path.GetFullPath).ToList(), v == "--move-to")); return "mv"; case "--command": break;
            }
            if (f.Count > 0 && v == null && f.Select(Path.GetFullPath).Where(x => Nix.Stat(x) != null).Distinct().ToList() is { Count: > 0 } there) { if (FolderApp.With == "explore") { Later(() => Explore(there, first)); return "explore"; } if (FolderApp.With == "") { Later(() => Outside(there)); return null; } }
            if (f.Count > 0) { var l = f.Select(x => Path.GetFullPath(x)).Where(x => Nix.Stat(x) != null).ToList(); if (l.Count == 0) { Later(() => Toast(I18n.F("찾을 수 없음: {0}", f[0]))); return "command"; } if (first) { for (int i = 0; i < Math.Min(2, l.Count); i++) CommandView.Start(i, Directory.Exists(l[i]) ? l[i] : Path.GetDirectoryName(l[i])); } else Later(() => OpenFolder(Directory.Exists(l[0]) ? l[0] : Path.GetDirectoryName(l[0]), Directory.Exists(l[0]) ? null : l[0])); return "command"; } return v == "--command" ? "command" : null;
        }

        // ── 다른 화면에서 부르는 것 ──
        public async void Safe(Func<Task> f) { try { await f(); } catch (Exception ex) { Kit.Log("오류: " + ex); await Dialogs.Error(Front, Ask.Why(ex)); } Back(); }
        /// <summary>물음 창이 닫힌 뒤 키가 다시 목록으로 가게</summary>
        void Back() { if (Page == "command" && _cmd != null && Body.IsEnabled && !_cmd.Typing && !(_cmd.Active.IsKeyboardFocusWithin)) _cmd.Active.Focus_(); }
        public void OpenFolder(string dir, string pick = null) { NowApp.ShowMain(); if (Page != "command") { CommandView.Start(0, dir); ShowPage("command"); if (pick != null) _cmd.Go(dir, pick); } else _cmd.Go(dir, pick); }
        public void Find(string q) { if (Page != "search") ShowPage("search"); _search.Say(q); } public void DisksChanged() => Places();
        /// <summary>복사 · 이동: 이동에서 덮어쓸 수 있는 일은 먼저 보기로</summary>
        public void Transfer(OpKind op, List<string> l, string to, Conflict c = Conflict.Ask, bool verify = false) => Watch(Jobs.Add(new JobSpec { Op = op, Sources = l.ToList(), Dest = to, Conflict = c, Verify = verify || Kit.GetBool("copy.verify", false) }, Ask.Name(Front), Ask.Sure(Front)));
        public void Watch(Job j) { j.Finished += x => Dispatcher.UIThread.Post(() => Done(x)); if (!Jobs.Live(j)) Done(j); }
        void Done(Job j)
        {
            foreach (var x in MapNow.Explorer.Live) x.Fresh();
            string n = j.Spec.Title ?? I18n.T(j.Spec.Op == OpKind.Move ? "이동" : "복사"); if (j.State == JobState.Failed && j.Failed.Count > 0) Banner(n + ": " + Ask.Say(j), ("무엇인지 보기", () => { Banner(null); _ = Ask.Failed(Front, j); }, true), ("닫기", () => Banner(null), false)); else if (j.State == JobState.Failed) Banner(n + ": " + j.Message, ("닫기", () => Banner(null), false)); else if (j.State == JobState.Done && Page != "mv") Toast(n + " · " + (j.Notes.Count > 0 ? I18n.F("알릴 것 {0}개", j.Notes.Count) + " · " : "") + Ask.Say(j)); if (!Front.IsActive && j.Elapsed.TotalSeconds > 15) Notify.Send("SwiftHaul", n + " · " + Ask.Say(j));
        }
        public void Delete(List<string> l, bool forever) => Safe(async () =>
        {
            if (l.Count == 0) return; string what = l.Count == 1 ? Path.GetFileName(l[0]) : I18n.F("{0}개", l.Count); if (!forever)
            {
                var no = await Task.Run(() => l.Select(p => (p, why: Bin.Cannot(p))).Where(x => x.why != null).ToList()); var yes = l.Except(no.Select(x => x.p)).ToList(); if (yes.Count > 0) Watch(Ops.Delete(yes, false)); if (no.Count == 0) return;
                if (await Dialogs.Confirm(Front, I18n.F("{0}개는 휴지통으로 보낼 수 없습니다: {1}\n\n완전히 지울까요? 되돌릴 수 없습니다.", no.Count, no[0].why) + "\n" + string.Join("\n", no.Take(5).Select(x => Tilde(x.p))), "완전히 지우기", "그대로 두기", true)) Watch(Ops.Delete(no.Select(x => x.p).ToList(), true)); return;
            }
            if (await Dialogs.Confirm(Front, I18n.F("{0} 을(를) 완전히 지울까요? 휴지통을 거치지 않으며 되돌릴 수 없습니다.", what), "완전히 지우기", "취소", true)) Watch(Ops.Delete(l, true));
        });
        public void Undo(bool redo = false) => Safe(async () =>
        {
            var n = redo ? UndoLog.Redo : UndoLog.Next; if (n == null) { Toast(redo ? "다시 할 것이 없습니다" : "되돌릴 것이 없습니다"); return; } if (n.Dead) { if (!await Dialogs.Confirm(Front, I18n.F("'{0}' 은(는) 되돌릴 수 없는 일입니다. 건너뛰고 그 앞의 일을 되돌릴 수 있게 할까요?", n.Title), "건너뛰기", "취소")) return; UndoLog.Undo(null); return; }
            if (n.Warn != null) if (!await Dialogs.Confirm(Front, n.Title + "\n\n" + I18n.T(n.Warn), redo ? "다시 하기" : "되돌리기")) return; List<string> bad = null; await Dialogs.Progress(Front, I18n.F(redo ? "다시 하기: {0}" : "되돌리기: {0}", n.Title), async (p, ct) => bad = await Task.Run(() => redo ? UndoLog.Again(s => p(-1, s)) : UndoLog.Undo(s => p(-1, s))), false); if (bad?.Count > 0) await Dialogs.Error(Front, string.Join("\n", bad.Take(12)) + (bad.Count > 12 ? "\n…" : ""), redo ? "다시 하기" : "되돌리기"); else Toast(I18n.F(redo ? "다시 했습니다: {0}" : "되돌렸습니다: {0}", n.Title));
        });

        // ═══ SwiftMV ═══
        static readonly List<string> _src = new(); static string _dest = ""; static int _op, _rule, _verify; static bool _mirror; StackPanel _jobs;
        static readonly (string name, Conflict c)[] Rules = { ("물어보기", Conflict.Ask), ("덮어쓰기", Conflict.Overwrite), ("건너뛰기", Conflict.Skip), ("새것만", Conflict.Newer), ("바뀐 것만", Conflict.Changed), ("둘 다 남기기", Conflict.Rename) };
        public void Send(List<string> l, bool move = false) { if (l.Count == 0) return; _src.Clear(); _src.AddRange(l); _op = move ? 1 : 0; ShowPage("mv"); }
        void Mover(StackPanel f)
        {
            Header(f, Modes.MV, "파일을 빠르고 확실하게 복사하고 옮깁니다."); CutCard(f); var c = new TCard("새 작업"); var srcs = new StackPanel { Spacing = 2 }; if (_src.Count == 0) srcs.Children.Add(L.Text("원본을 고르거나 여기에 끌어다 놓으세요", true)); foreach (var p in _src.Take(6)) { string q = p; srcs.Children.Add(L.Split(new TextBlock { Text = Tilde(p), Foreground = T.Text, FontSize = T.FontSize, TextTrimming = TextTrimming.PrefixCharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }, new TButton("", BtnKind.Ghost, "close", () => { _src.Remove(q); RefreshPage(); }, "빼기"))); } if (_src.Count > 6) srcs.Children.Add(L.Text(I18n.F("외 {0}개", _src.Count - 6), true));
            c.Row("원본", srcs).Full(L.Row(new TButton("파일 더하기…", BtnKind.Normal, "file", () => Safe(async () => { if (await Files.Open(this, "원본 파일", true) is { Length: > 0 } x) Add(x); })), new TButton("폴더 더하기…", BtnKind.Normal, "folder", () => Safe(async () => { if (await Files.Folder(this, "원본 폴더") is { } x) Add(new[] { x }); })), _src.Count > 1 ? new TButton("비우기", BtnKind.Ghost, null, () => { _src.Clear(); RefreshPage(); }) : null));
            var dst = new TInput(420, "대상 폴더", _dest); dst.TextChanged += (s, e) => _dest = dst.Text ?? ""; c.Row("대상 폴더", L.Row(dst, new TButton("고르기…", BtnKind.Normal, "folder", () => Safe(async () => { if (await Files.Folder(this, "대상 폴더", Directory.Exists(Full(_dest)) ? Full(_dest) : null) is { } x) { _dest = x; RefreshPage(); } }))));
            var op = new TSegment("복사", "이동") { SelectedIndex = _op }; op.SelectedIndexChanged += (s, e) => { _op = op.SelectedIndex; RefreshPage(); }; c.Row("할 일", op); var rule = new TCombo(220, Rules.Select(r => (object)r.name).ToArray()) { SelectedIndex = _rule }; rule.SelectedIndexChanged += (s, e) => _rule = Math.Max(0, rule.SelectedIndex); c.Row("같은 이름이 있으면", rule); var vf = new TCheck("다 쓴 뒤 다시 읽어 원본과 비교") { Checked = _verify == 1 }; vf.CheckedChanged += (s, e) => _verify = vf.Checked ? 1 : 0; c.Full(vf);
            if (_op == 0) { var mi = new TCheck("대상을 원본과 똑같이 (미러): 원본에 없는 것은 휴지통으로") { Checked = _mirror }; mi.CheckedChanged += (s, e) => _mirror = mi.Checked; c.Full(mi); } c.Full(L.Row(new TButton("먼저 보기", _op == 1 ? BtnKind.Primary : BtnKind.Normal, "eye", () => Go(true)), new TButton(_op == 1 ? "바로 이동" : "시작", _op == 1 ? BtnKind.Normal : BtnKind.Primary, "play", () => Go(false)), new TButton("짝으로 저장…", BtnKind.Ghost, "star", SavePair)));
            DragDrop.SetAllowDrop(c, true); c.AddHandler(DragDrop.DragOverEvent, (s, e) => { e.DragEffects = DragDropEffects.Copy; e.Handled = true; }); c.AddHandler(DragDrop.DropEvent, (s, e) => { var l = Drag.Files(e); e.Handled = true; Dispatcher.UIThread.Post(() => Add(l)); }); f.Children.Add(c);
            var pairs = Pair.Load(); if (pairs.Count > 0) { var pc = new TCard("자주 쓰는 짝", "원본 폴더 안의 것을 대상 폴더로. 이동은 늘 먼저 보여 줍니다"); foreach (var p in pairs) { var q = p; pc.Full(L.Split(L.Stack(L.Bold(p.Name), L.Text(Tilde(p.Src) + "  →  " + Tilde(p.Dest) + "   ·   " + I18n.T(p.Move ? "이동" : "복사"), true)), new TButton("시작", BtnKind.Normal, "play", () => Safe(async () => { var s = q.Spec(); if (s.Sources.Count == 0) { Toast("원본 폴더가 비어 있습니다"); return; } if (q.Move) await Plan(s); else { Watch(Jobs.Add(s, Ask.Name(this), Ask.Sure(this))); } })), new TButton("", BtnKind.Ghost, "trash", () => { Pair.Save(Pair.Load().Where(x => !(x.Name == q.Name && x.Src == q.Src && x.Dest == q.Dest)).ToList()); RefreshPage(); }, "이 짝을 목록에서 지우기 (파일은 그대로)"))); } f.Children.Add(pc); }
            var jc = new TCard("작업"); jc.Full(_jobs = new StackPanel { Spacing = 10 }); f.Children.Add(jc); Paint();
        }
        static string Full(string p) { p = p.Trim(); if (p == "~" || p.StartsWith("~/")) p = Kit.Home + p.Substring(1); return p; }
        void Add(IEnumerable<string> l) { foreach (var p in l) if (!_src.Contains(p)) _src.Add(p); if (Page != "mv") ShowPage("mv"); else RefreshPage(); }
        JobSpec Spec() { string d = Full(_dest); if (_src.Count == 0) throw new IOException("원본을 고르세요"); if (d.Length == 0 || d[0] != '/') throw new IOException("대상 폴더를 고르세요"); return new JobSpec { Op = _op == 1 ? OpKind.Move : OpKind.Copy, Sources = _src.ToList(), Dest = d, Conflict = _mirror && _op == 0 ? Conflict.Changed : Rules[_rule].c, Mirror = _mirror && _op == 0, Verify = _verify == 1 }; }
        void Go(bool look) => Safe(async () => { var s = Spec(); if (look && !s.Mirror) { if (await Plan(s)) { _src.Clear(); RefreshPage(); } return; } if (!Directory.Exists(s.Dest) && !await Dialogs.Confirm(this, I18n.F("대상 폴더가 없습니다. 만들까요?\n{0}", Tilde(s.Dest)), "만들고 시작")) return; if (s.Mirror && !await Dialogs.Confirm(this, I18n.F("{0} 안의 같은 이름 폴더에서, 원본에 없는 것은 휴지통으로 갑니다. 계속할까요?", Tilde(s.Dest)), "계속")) return; Watch(Jobs.Add(s, Ask.Name(this), Ask.Sure(this))); _src.Clear(); RefreshPage(); });
        void SavePair() => Safe(async () => { if (_src.Count != 1 || !Directory.Exists(_src[0]) || !Directory.Exists(Full(_dest))) { await Dialogs.Info(this, "원본 폴더 하나와 대상 폴더를 고른 뒤에 저장할 수 있습니다."); return; } if (await Dialogs.Input(this, "짝의 이름", Path.GetFileName(_src[0]) + " → " + Path.GetFileName(Full(_dest))) is { Length: > 0 } n) { var l = Pair.Load(); l.Add(new Pair { Name = n, Src = _src[0], Dest = Full(_dest), Move = _op == 1 }); Pair.Save(l); RefreshPage(); } });

        /// <summary>먼저 보기: 겹치는 이름마다 무엇을 할지 정하고 시작. 시작했으면 true</summary>
        async Task<bool> Plan(JobSpec s)
        {
            MovePlan p = null; if (!await Dialogs.Progress(this, "양쪽을 보는 중", async (pr, ct) => p = await Task.Run(() => MovePlan.Make(s, (a, n) => pr(-1, I18n.F("파일 {0}개 · {1}", n.ToString("N0"), Path.GetFileName(a))), ct), ct))) return false; var names = new[] { "덮어쓰기", "건너뛰기", "둘 다 남기기" }; int Ix(ConflictChoice c) => c == ConflictChoice.Overwrite ? 0 : c == ConflictChoice.Skip ? 1 : 2; ConflictChoice Ch(int i) => i == 0 ? ConflictChoice.Overwrite : i == 1 ? ConflictChoice.Skip : ConflictChoice.Rename; string K(ClashKind k) => k switch { ClashKind.Same => "똑같음 (크기 · 날짜)", ClashKind.Newer => "원본이 새것", ClashKind.Older => "대상이 새것", ClashKind.Different => "크기가 다름", _ => "폴더가 자리에 있음" }; TBlock sum = new(); void Sum() => sum.Text = I18n.F("파일 {0}개 · 폴더 {1}개 · {2}", p.Files.ToString("N0"), p.Folders.ToString("N0"), Kit.Size(p.Bytes)) + " · " + (p.Rename ? I18n.T("같은 디스크라 바로 끝남") : I18n.F("필요 {0} · 남은 공간 {1}", Kit.Size(p.Need), Kit.Size(p.Free))); Sum();
            int r = await Dialogs.Custom(this, s.Op == OpKind.Move ? "이동하기 전에" : "복사하기 전에", "→ " + Tilde(s.Dest), new[] { s.Op == OpKind.Move ? "이동 시작" : "복사 시작", "취소" }, b =>
            {
                b.Body.Children.Add(sum); if (!p.Rename && p.Free >= 0 && p.Need > p.Free) b.Body.Children.Add(L.Note("남은 공간이 모자랍니다", true)); foreach (var x in p.Stops.Take(6)) b.Body.Children.Add(L.Note(x, true)); if (p.Stops.Count > 6) b.Body.Children.Add(L.Text(I18n.F("외 {0}개", p.Stops.Count - 6), true)); foreach (var x in p.Notes.Take(3)) b.Body.Children.Add(L.Note(x)); if (p.Clashes.Count == 0) { b.Body.Children.Add(L.Text("겹치는 이름이 없습니다.")); return; }
                var list = new TList { EmptyText = "" }; list.Col("이름", 190).Col("원본", 185).Col("대상", 185).Col("할 일", 90); list.SetRowHeight(28); void Rows() { list.SetRows(p.Clashes.Take(2000).Select(c => new TRow(c, Path.GetFileName(c.Dst), Kit.Size(c.SrcSize) + " · " + D(c.SrcTime), Kit.Size(c.DstSize) + " · " + D(c.DstTime), I18n.T(names[Ix(c.Do)])))); Sum(); } string D(long ns) => DateTime.UnixEpoch.AddTicks(ns / 100).ToLocalTime().ToString("yy-MM-dd HH:mm");
                foreach (var g in p.Clashes.GroupBy(c => c.Kind).OrderBy(g => g.Key)) { var cb = new TCombo(150, names.Cast<object>().ToArray()) { SelectedIndex = Ix(g.First().Do), IsEnabled = g.Key != ClashKind.Blocked }; var k = g.Key; cb.SelectedIndexChanged += (o, e) => { if (cb.SelectedIndex < 0) return; foreach (var c in p.Clashes.Where(c => c.Kind == k)) c.Do = Ch(cb.SelectedIndex); Rows(); }; b.Body.Children.Add(new TRowPanel(I18n.T(K(k)) + " · " + I18n.F("{0}개", g.Count()), cb)); }
                Rows(); list.RowActivated += x => { var c = (Clash)x.Tag; if (c.Kind == ClashKind.Blocked) return; c.Do = Ch((Ix(c.Do) + 1) % 3); Rows(); }; b.Body.Children.Add(new Border { Height = Math.Min(260, 40 + p.Clashes.Count * 28), Child = list }); b.Body.Children.Add(L.Text("줄을 두 번 누르면 그 파일만 바꿉니다. 본 뒤에 달라진 것은 덮어쓰지 않고 둘 다 남깁니다.", true));
            }, 720);
            if (r != 0) return false; Watch(Jobs.Add(p.Go(), Ask.Name(this), Ask.Sure(this))); return true;
        }
        sealed class TBlock : TextBlock { protected override Type StyleKeyOverride => typeof(TextBlock); public TBlock() { Foreground = T.Text; FontSize = T.FontSize; TextWrapping = TextWrapping.Wrap; } }

        // ── 작업 목록 ──
        void JobsChanged() { int n = Jobs.Count; Badge("mv", n > 0 ? n.ToString() : null); if (n > 0 && !_tick.IsEnabled) _tick.Start(); if (Page == "mv" && _jobs != null) Paint(); }
        void Tick() { if (!Jobs.Busy) { _tick.Stop(); } if (Page == "mv" && IsVisible) foreach (var c in _jobs.Children) (c.Tag as Action)?.Invoke(); }
        void Paint()
        {
            _jobs.Children.Clear(); List<Job> l; lock (Jobs.All) l = Jobs.All.AsEnumerable().Reverse().ToList(); if (l.Count == 0) { _jobs.Children.Add(L.Text("아직 작업이 없습니다. 파일 화면에서 복사 · 이동한 것도 여기에 보입니다.", true)); return; }
            foreach (var j in l.Take(30))
            {
                var x = j; var bar = new TProgress(); var say = new TextBlock { FontSize = T.Small, Foreground = T.SubText, TextTrimming = TextTrimming.CharacterEllipsis }; var cur = new TextBlock { FontSize = T.Small, Foreground = T.SubText, TextTrimming = TextTrimming.PrefixCharacterEllipsis }; void Up() { bool live = Jobs.Live(x); bar.IsVisible = live; bar.Value = x.WorkTotal > 0 && x.ScanDone ? (double)x.Work / x.WorkTotal : x.Spec.Runner != null && x.TotalFiles > 0 ? (double)x.DoneFiles / x.TotalFiles : -1; say.Text = Ask.Say(x); cur.Text = live ? x.Current is { } p ? Tilde(p) : "" : ""; cur.IsVisible = live && cur.Text.Length > 0; }
                Up(); var bt = new List<Control>(); if (j.State == JobState.Running) bt.Add(new TButton("", BtnKind.Ghost, "pause", () => { x.Pause(); Jobs.Poke(); }, "잠시 멈춤")); else if (j.State == JobState.Paused) bt.Add(new TButton("", BtnKind.Ghost, "play", () => { x.Resume(); Jobs.Poke(); }, "이어서")); if (Jobs.Live(j)) bt.Add(new TButton("", BtnKind.Ghost, "stop", () => Jobs.Cancel(x), "멈추기")); else { if (j.Failed.Count > 0) { bt.Add(new TButton("못 한 것", BtnKind.Normal, "warn", () => _ = Ask.Failed(this, x))); if (j.Spec.Runner == null) bt.Add(new TButton("못 한 것만 다시", BtnKind.Normal, "refresh", () => { if (Jobs.Retry(x) is { } r) Watch(r); })); } if (j.Notes.Count > 0) bt.Add(new TButton("알릴 것", BtnKind.Ghost, "info", () => _ = Dialogs.Custom(this, "알릴 것", null, new[] { "확인" }, b => b.Body.Children.Add(new ScrollViewer { MaxHeight = 320, Content = L.Mono(string.Join("\n", x.Notes.Take(400))) }), 640))); bt.Add(new TButton("", BtnKind.Ghost, "save", () => Safe(async () => { if (await Files.Save(this, "작업 결과", "SwiftHaul " + x.Started.ToString("yyyy-MM-dd HHmm") + ".txt") is { } f) File.WriteAllText(f, f.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? Report.Csv(x) : Report.Text(x)); }), "결과 저장…")); if (j.Spec.Runner == null && j.State == JobState.Done) bt.Add(new TButton("", BtnKind.Ghost, "folder", () => OpenFolder(x.Spec.Dest), "대상 폴더 열기")); }
                var box = new StackPanel { Spacing = 4, Tag = (Action)Up, Children = { L.Split(L.Stack(new TextBlock { Text = j.Spec.Title ?? I18n.T(j.Spec.Op == OpKind.Move ? "이동" : "복사") + " · " + (j.Spec.Sources.Count == 1 ? Path.GetFileName(j.Spec.Sources[0]) : I18n.F("{0}개", j.Spec.Sources.Count)) + "  →  " + Tilde(j.Spec.Dest), Foreground = T.Text, FontSize = T.FontSize, TextTrimming = TextTrimming.CharacterEllipsis }, say, cur), bt.ToArray()), bar } }; _jobs.Children.Add(box);
            }
            if (l.Any(x => !Jobs.Live(x))) _jobs.Children.Add(new TButton("끝난 것 치우기", BtnKind.Ghost, null, Jobs.Clear));
        }
        public override string UpdateBlock => Jobs.Busy ? "복사 · 이동이 모두 끝난 뒤에 설치합니다. 작업이 남아 있으면 시작하지 않습니다." : null;
        protected override bool MustAsk => !Shot.On && Jobs.Busy;
        protected override async Task<bool> AskLeave() { int k = await Dialogs.Choose(this, I18n.F("끝나지 않은 작업이 {0}개 있습니다. 멈추면 다 옮긴 것은 옮긴 대로, 나머지는 원본에 그대로 남습니다.", Jobs.Count), "멈추고 닫기", "계속하기"); if (k != 0) return false; Jobs.CancelAll(); return await Dialogs.Progress(this, "멈추는 중", async (p, ct) => { while (Jobs.Busy) await Task.Delay(50); }, false); }

        // ── 창들 ──
        public void RenameMany(List<string> l) => Safe(async () =>
        {
            var names = l.Select(Path.GetFileName).ToList(); List<string> now = names.ToList(); string bad = null; int r = await Dialogs.Custom(Front, "여러 이름 바꾸기", I18n.F("{0}개. 확장자는 그대로 둡니다.", l.Count), new[] { "바꾸기", "취소" }, b =>
            {
                var find = new TInput(200, "찾을 글자"); var with = new TInput(200, "바꿀 글자"); var rx = new TCheck("정규식"); var cas = new TCombo(160, "그대로", "소문자로", "대문자로") { SelectedIndex = 0 }; var pat = new TInput(260, "예: {name}-{n}"); var st = new TNumber(0, 1_000_000, 1, 100); var dg = new TNumber(1, 8, 2, 90); var list = new TList { Sortable = false }; list.Col("지금 이름", 300).Col("새 이름", 300); list.SetRowHeight(26); void Up() { try { now = Ops.NewNames(names, find.Text ?? "", with.Text ?? "", rx.Checked, Math.Max(0, cas.SelectedIndex), pat.Text ?? "", (int)st.Value, (int)dg.Value); bad = null; } catch (ArgumentException ex) { bad = ex.Message; } catch (System.Text.RegularExpressions.RegexMatchTimeoutException) { bad = "정규식이 너무 오래 걸립니다"; } var dup = now.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(); list.SetRows(names.Zip(now).Take(1000).Select(x => new TRow(x, x.First, x.Second) { Fore = dup.Contains(x.Second) || Ops.Bad(x.Second) != null ? T.Danger : x.First == x.Second ? T.SubText : T.Text })); }
                find.TextChanged += (s, e) => Up(); with.TextChanged += (s, e) => Up(); pat.TextChanged += (s, e) => Up(); rx.CheckedChanged += (s, e) => Up(); cas.SelectedIndexChanged += (s, e) => Up(); st.ValueChanged += (s, e) => Up(); dg.ValueChanged += (s, e) => Up(); b.Body.Children.Add(new TRowPanel("바꾸기", L.Row(find, L.Text("→"), with, rx))); b.Body.Children.Add(new TRowPanel("대소문자", cas)); b.Body.Children.Add(new TRowPanel("틀 ({name} 이름 · {n} 차례)", L.Row(pat, st, dg))); b.Body.Children.Add(new Border { Height = 240, Child = list }); Up(); b.CanClose = k => k != 0 || bad == null;
            }, 720); if (r != 0) return; var err = new List<string>(); await Task.Run(() => Ops.RenameMany(l.Zip(now).ToList(), err)); if (err.Count > 0) await Dialogs.Error(Front, string.Join("\n", err.Take(12)), "바꾸지 못한 것"); else Toast(I18n.F("{0}개의 이름을 바꿨습니다", l.Count));
        });

        /// <summary>그림 · 글을 작게 보여 줌. 다른 것은 정보만</summary>
        public void Preview(string p) => Safe(async () =>
        {
            var s = Nix.Stat(p, true); if (s is not { IsReg: true } st) { Info(new() { p }); return; } string ext = VItem.ExtOf(Path.GetFileName(p)); Control c = null; if (ext is "png" or "jpg" or "jpeg" or "gif" or "webp" or "bmp" or "ico" && st.Size < 200 << 20) c = await Task.Run(() => { try { using var f = File.OpenRead(p); return Avalonia.Media.Imaging.Bitmap.DecodeToWidth(f, 1200); } catch (Exception ex) { Kit.Log("미리 보기: " + ex.Message); return null; } }) is { } bm ? new Image { Source = bm, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, MaxHeight = 460 } : null;
            c ??= await Task.Run(() => { try { using var f = File.OpenRead(p); var b = new byte[Math.Min(256 << 10, st.Size)]; int n = f.ReadAtLeast(b, b.Length, false); if (TextTool.Binary(b, n)) return null; int cut = n; if (n < st.Size) while (cut > 0 && (b[cut - 1] & 0xC0) == 0x80) cut--; if (n < st.Size && cut > 0 && b[cut - 1] >= 0xC0) cut--; return TextTool.Decode(b.AsSpan(0, cut).ToArray()).Text; } catch (IOException) { return null; } }) is { } text ? new ScrollViewer { MaxHeight = 460, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, Content = L.Mono(text) } : null; if (c == null) { Info(new() { p }); return; }
            int k = await Dialogs.Custom(Front, Path.GetFileName(p), Kit.Size(st.Size) + " · " + st.Time.ToString("yyyy-MM-dd HH:mm") + (Props.Size(p) is { } z && c is Image ? " · " + z.w + " × " + z.h : ""), new[] { "닫기", "열기" }, b => b.Body.Children.Add(c), 860); if (k == 1) Kit.Open(p);
        });

        public void Info(List<string> l) => Safe(async () =>
        {
            if (l.Count == 0) return; var cts = new CancellationTokenSource(); var first = Nix.Stat(l[0]); bool one = l.Count == 1; uint set = 0, clear = 0; TCheck deep = null; TextBlock size = L.Text("재는 중…"); var ck = new TCheck[9];
            _ = Task.Run(() => { try { var (b, f, d, u) = Ops.Measure(l, cts.Token, (b0, f0) => Dispatcher.UIThread.Post(() => size.Text = Kit.Size(b0) + " …")); Dispatcher.UIThread.Post(() => size.Text = Kit.Size(b) + " (" + b.ToString("N0") + ") · " + I18n.F("파일 {0}개 · 폴더 {1}개", f.ToString("N0"), d.ToString("N0")) + (u > 0 ? " · " + I18n.F("못 읽은 폴더 {0}개", u) : "")); } catch (OperationCanceledException) { } });
            int r = await Dialogs.Custom(Front, one ? Path.GetFileName(l[0]) is { Length: > 0 } n ? n : "/" : I18n.F("{0}개", l.Count), one ? Tilde(Path.GetDirectoryName(l[0]) ?? "/") : null, new[] { "확인", "취소" }, b =>
            {
                b.Body.Children.Add(new TRowPanel("크기", size)); if (one && first is { } s)
                {
                    b.Body.Children.Add(new TRowPanel("종류", L.Text(s.IsDir ? "폴더" : s.IsLink ? I18n.F("링크 → {0}", Sys.LinkText(l[0])) : s.IsReg ? I18n.T(Icons.Type(VItem.ExtOf(Path.GetFileName(l[0])))) + (s.Links > 1 ? " · " + I18n.F("이름이 {0}개인 파일 (하드 링크)", s.Links) : "") : "장치 · 소켓"))); b.Body.Children.Add(new TRowPanel("수정한 날짜", L.Text(s.Time.ToString("yyyy-MM-dd HH:mm:ss")))); b.Body.Children.Add(new TRowPanel("주인 · 그룹", L.Text(Ops.User(s.Uid) + " · " + Ops.Group(s.Gid)))); var m = Disks.Of(l[0]); b.Body.Children.Add(new TRowPanel("디스크", L.Text(m.At + " · " + m.Fs + " · " + Engine.Tuning.K(m.Kind)))); if (s.IsReg) { TBlock h = new(); b.Body.Children.Add(new TRowPanel("SHA-256", L.Row(new TButton("계산", BtnKind.Normal, null, () => Task.Run(() => { try { string v = Ops.HashFile(l[0], "sha256", cts.Token, x => Dispatcher.UIThread.Post(() => h.Text = (x * 100).ToString("0") + "%")); Dispatcher.UIThread.Post(() => h.Text = v); } catch (OperationCanceledException) { } catch (Exception ex) { Dispatcher.UIThread.Post(() => h.Text = Ask.Why(ex)); } })), h))); }
                }
                bool mine = l.All(p => Nix.Stat(p) is { } x && (x.Uid == Sys.Uid || Sys.Root) && !x.IsLink); b.Body.Children.Add(L.Bold("권한")); var g = new Grid { ColumnDefinitions = new ColumnDefinitions("90,110,110,110"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto") }; string[] who = { "주인", "그룹", "다른 사람" }, what = { "읽기", "쓰기", first is { IsDir: true } ? "들어가기" : "실행" }; for (int i = 0; i < 3; i++) { var t = L.Text(who[i]); Grid.SetRow(t, i); g.Children.Add(t); for (int k = 0; k < 3; k++) { uint bit = 1u << (8 - i * 3 - k); var c = ck[i * 3 + k] = new TCheck(what[k]) { Checked = l.All(p => (Nix.Stat(p)?.Mode & bit) != 0), IsEnabled = mine }; c.CheckedChanged += (s, e) => { if (c.Checked) { set |= bit; clear &= ~bit; } else { clear |= bit; set &= ~bit; } }; Grid.SetRow(c, i); Grid.SetColumn(c, k + 1); g.Children.Add(c); } } b.Body.Children.Add(g); if (!mine) b.Body.Children.Add(L.Text("내 파일이 아니라서 권한을 바꿀 수 없습니다.", true)); else if (l.Any(Directory.Exists)) b.Body.Children.Add(deep = new TCheck("폴더 안의 모든 것에도 (파일에 실행 권한을 새로 켜지는 않음)"));
            }, 600); cts.Cancel(); if (r != 0 || (set | clear) == 0) return; bool dp = deep?.Checked == true; List<string> bad = null; await Dialogs.Progress(Front, "권한을 바꾸는 중", async (p, ct) => bad = await Task.Run(() => Ops.Chmod(l, set, clear, dp)), false); if (bad?.Count > 0) await Dialogs.Error(Front, string.Join("\n", bad.Take(10)));
        });

        // ═══ 설정 · 처음 설정 ═══
        void Set_(StackPanel f)
        {
            var c = new TCard("시작 화면"); string[] ids = { "search", "mv", "command", "explore", "last" }; var st = new TCombo(260, Modes.Search, Modes.MV, Modes.Command, Modes.Explorer, "마지막에 쓴 것") { SelectedIndex = Math.Max(0, Array.IndexOf(ids, Modes.Start)) }; st.SelectedIndexChanged += (s, e) => { if (st.SelectedIndex >= 0) Modes.Start = ids[st.SelectedIndex]; }; c.Row("켜면 보일 화면", st); f.Children.Add(c); f.Children.Add(BarCard()); f.Children.Add(FindCard());
            var m = new TCard("파일"); var v = new TCheck("복사한 뒤 늘 다시 읽어 확인 (느려짐)") { Checked = Kit.GetBool("copy.verify", false) }; v.CheckedChanged += (s, e) => Kit.Set("copy.verify", v.Checked); m.Full(v); int[] kg = { 0, 1, 2, 5, 10, 20, 50 }; var room = new TCombo(160, kg.Select(n => (object)(n == 0 ? I18n.T("보지 않음") : n + " GB")).ToArray()) { SelectedIndex = Math.Max(0, Array.IndexOf(kg, Engine.KeepGB)) }; room.SelectedIndexChanged += (s, e) => { if (room.SelectedIndex >= 0) Engine.KeepGB = kg[room.SelectedIndex]; }; m.Row("시스템 디스크에 남겨 둘 공간", room); m.Full(L.Text("복사 · 이동이 끝났을 때 이보다 적게 남을 것이면 디스크를 채우기 전에 먼저 묻습니다.", true)); var h = new TCheck("숨긴 파일 보기") { Checked = Pane.Hidden }; h.CheckedChanged += (s, e) => Pane.Hidden = h.Checked; m.Full(h); if (FileMenu.Found.Count > 0) { var fm = new TCheck(I18n.F("파일 관리자의 오른쪽 클릭 메뉴에 넣기 ({0})", string.Join(" · ", FileMenu.Found))) { Checked = MapNow.Menu.On }; fm.CheckedChanged += (s, e) => { try { MapNow.Menu.On = fm.Checked; } catch (Exception ex) { _ = Dialogs.Error(this, Ask.Why(ex)); } }; m.Full(fm); } f.Children.Add(m); f.Children.Add(FoldersCard());
            var t = new TCard(Modes.Explorer, "탭 · 나누기 · 새 창. 기능은 SwiftCommand 와 같습니다"); var kp = new TCheck("켤 때 열어 둔 탭 다시 열기") { Checked = ExStore.Keep }; kp.CheckedChanged += (s, e) => ExStore.Keep = kp.Checked; t.Full(kp); var hm = new TCombo(260, "홈", "보던 폴더") { SelectedIndex = ExStore.Home == "same" ? 1 : 0 }; hm.SelectedIndexChanged += (s, e) => { if (hm.SelectedIndex >= 0) ExStore.Home = hm.SelectedIndex == 1 ? "same" : ""; }; t.Row("새 탭이 여는 곳", hm); f.Children.Add(t);
        }
        TCard FoldersCard()
        {
            var c = new TCard("다른 프로그램이 여는 폴더", "꺼진 것이 기본입니다. 내 계정에만 적용됩니다"); string[] ids = { "", "explore", "command" }; var to = new TSegment("물어보기", Modes.Explorer, Modes.Command) { SelectedIndex = Math.Max(0, Array.IndexOf(ids, FolderApp.With)) }; to.SelectedIndexChanged += (s, e) => { if (to.SelectedIndex >= 0) FolderApp.With = ids[to.SelectedIndex]; }; c.Row("밖에서 연 폴더", to); if (Kit.Which("xdg-mime") == null) { c.Full(L.Text("이 컴퓨터에는 xdg-mime 이 없어 기본 파일 관리자를 바꿀 수 없습니다.", true)); return c; }
            var on = new TCheck("다른 프로그램이 폴더를 열 때 SwiftHaul 로") { Checked = FolderApp.On }; bool own = false; on.CheckedChanged += (s, e) => { if (own) return; bool want = on.Checked; Safe(async () => { if (want && !await ExplainFolders()) { own = true; on.Checked = false; own = false; return; } if (FolderApp.Set(want) is { } m) await Dialogs.Info(this, m); RefreshPage(); }); }; c.Full(on); c.Full(L.Text(FolderApp.On ? "끄면 앞에 쓰던 파일 관리자로 돌아갑니다. 명령줄로 되돌리기: swifthaul folders off" : "켜기 전에 무엇이 바뀌는지 그대로 보여 드립니다.", true)); return c;
        }
        public async Task<bool> ExplainFolders() => await Dialogs.Custom(this, "폴더를 SwiftHaul 로 열기", FolderApp.Say, new[] { "켜기", "취소" }, b => b.Body.Children.Add(L.Mono(FolderApp.Lines())), 620) == 0;
        TCard BarCard(bool wizard = false)
        {
            var c = new TCard(wizard ? null : "찾기 막대", wizard ? null : "어디서나 단축키 하나로 뜨는 찾기"); var on = new TCheck("단축키로 찾기 막대 열기") { Checked = Hotkey.On }; var key = new TInput(180, "Ctrl+Alt+F", Hotkey.Key); void Save() { string k = (key.Text ?? "").Trim(); if (!Hotkey.Parse(k, out _, out _)) { Toast("Ctrl · Alt · Shift · Super 가운데 하나와 글쇠 하나를 '+' 로 이어 쓰세요"); return; } Hotkey.Key = k; Hotkey.Apply(); if (Tray.Available) TrayIcon(); }
            on.CheckedChanged += (s, e) => { Hotkey.On = on.Checked; Save(); }; c.Full(on); c.Row("단축키", L.Row(key, new TButton("쓰기", BtnKind.Normal, "check", Save))); if (Hotkey.On && Hotkey.State.Length > 0) c.Full(L.Note(Hotkey.State, !Hotkey.Works)); if (Hotkey.On && !Hotkey.Works && Hotkey.State.Length > 0) c.Full(L.Mono(Hotkey.Command)); if (Hotkey.On && !Tray.Available && !wizard) c.Full(L.Text("이 데스크톱에는 알림 영역이 없어서, 창을 닫으면 단축키도 꺼집니다. 최소화해 두면 계속 쓸 수 있습니다.", true));
            var look = new TSegment("A · 목록", "B · 글자 맞춤") { SelectedIndex = Modes.LineUp ? 1 : 0 }; look.SelectedIndexChanged += (s, e) => Modes.LineUp = look.SelectedIndex == 1; c.Row("모양", look); c.Full(L.Row(new TButton("막대 열어 보기", BtnKind.Normal, "search", QuickBar.Toggle))); return c;
        }
        TCard FindCard()
        {
            var c = new TCard("찾을 곳", "이름만 모아 둡니다. 파일 내용은 저장하지 않고, 아무 데도 보내지 않습니다"); var w = new TSegment("이 컴퓨터 전체", "내 폴더와 연결한 디스크") { SelectedIndex = Hub.Where == "home" ? 1 : 0 }; w.SelectedIndexChanged += (s, e) => { Hub.Where = w.SelectedIndex == 1 ? "home" : "all"; Hub.Restart(); }; c.Row("범위", w); var n = new TCheck("네트워크 폴더도 (느릴 수 있음)") { Checked = Hub.Network }; n.CheckedChanged += (s, e) => { Hub.Network = n.Checked; Hub.Restart(); }; c.Full(n); foreach (var x in Hub.Without) { string y = x; c.Full(L.Split(L.Text(Tilde(x), true), new TButton("", BtnKind.Ghost, "close", () => { Hub.Without = Hub.Without.Where(z => z != y).ToList(); Hub.Restart(); RefreshPage(); }, "다시 찾기에 넣기"))); }
            var k = new TCheck("찾은 말과 연 횟수를 기억 (이 컴퓨터에만)") { Checked = RunLog.Keep }; k.CheckedChanged += (s, e) => RunLog.Keep = k.Checked; c.Full(k); c.Full(L.Row(new TButton("뺄 폴더 더하기…", BtnKind.Normal, "minus", () => Safe(async () => { if (await Files.Folder(this, "찾기에서 뺄 폴더") is { } d) { Hub.Without = Hub.Without.Append(d).ToList(); Hub.Restart(); RefreshPage(); } })), new TButton("처음부터 다시 읽기", BtnKind.Normal, "refresh", () => { Hub.Restart(); Toast("다시 읽는 중입니다"); }))); if (Hub.On) { var h = Hub.Start(); c.Full(L.Text(h.State == HubState.Reading ? "처음 읽는 중입니다" : I18n.F("{0}개 · 폴더 {1}개는 바로바로, 나머지는 찾기를 열 때 바뀐 곳만 다시 봅니다", h.X.Alive.ToString("N0"), h.Watched.ToString("N0")), true)); } return c;
        }
        public override IEnumerable<WizardStep> WizardSteps() => new[] { Wizard.Look(), new WizardStep("찾기 막대", "어디서나 단축키 하나로 파일과 프로그램을 찾습니다. 나중에 설정에서 바꿀 수 있습니다.", p => p.Children.Add(BarCard(true))), Wizard.System_() };
        protected override void OnClosed(EventArgs e) { base.OnClosed(e); ExStore.Flush(); if (!Shot.On) { Hub.Close(); RunLog.Save(); } }
    }
}
