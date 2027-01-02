// 파일에 하는 일 (복사 · 이름 · 지우기 · 붙여넣기 …)의 명령. SwiftCommand 와 SwiftExplorer 가 같은 것을 씀
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Input;
using NowKit;
using NowKit.UI;
using Path = System.IO.Path;

namespace MapNow
{
    /// <summary>파일 목록 하나</summary>
    interface IFolder { string Loc { get; } bool InTrash { get; } List<string> Selected(); List<Entry> Entries(); Entry Current { get; } void Go(string loc, string pick = null, bool log = true); void Refresh(); void Edit(); void Open(Entry e); void All(); Visual V { get; } }
    /// <summary>목록들이 놓인 화면</summary>
    interface IFiles { MainWindow W { get; } IFolder Active { get; } IFolder Other(IFolder p); void Sides(); void Again(); }

    sealed class FileOps
    {
        readonly IFiles H; MainWindow W => H.W; public FileOps(IFiles h) { H = h; }
        public static List<(string name, string path)> Folders()
        {
            var l = new List<(string, string)> { ("홈", Kit.Home) }; var names = new Dictionary<string, string> { ["DESKTOP"] = "바탕 화면", ["DOWNLOAD"] = "다운로드", ["DOCUMENTS"] = "문서", ["PICTURES"] = "사진", ["MUSIC"] = "음악", ["VIDEOS"] = "비디오" }; try { string f = Path.Combine(Kit.ConfigHome, "user-dirs.dirs"); if (File.Exists(f)) foreach (var s in File.ReadLines(f)) { int i = s.IndexOf("_DIR="); if (!s.StartsWith("XDG_") || i < 0 || !names.TryGetValue(s.Substring(4, i - 4), out var n)) continue; string p = Nix.NoSlash(s.Substring(i + 5).Trim('"').Replace("$HOME", Kit.Home)); if (p != Kit.Home && Directory.Exists(p)) l.Add((n, p)); } } catch (IOException) { } return l;
        }
        public static List<string> Marks { get => Kit.Get("files.marks").Split('\n').Where(x => x.StartsWith("/")).ToList(); set => Kit.Set("files.marks", string.Join("\n", value)); }

        public void NewFile() => W.Safe(async () => { var p = H.Active; if (p.InTrash) return; if (await Dialogs.Input(W, "새 파일 이름", I18n.T("새 파일.txt")) is { Length: > 0 } n) { string d = p.Loc; string at = await Task.Run(() => Ops.NewFile(d, n.Trim())); if (p.Loc == d) p.Go(d, at); } });
        public void MakeLink(bool? hard = null) => W.Safe(async () => { var p = H.Active; var l = p.Selected(); if (l.Count == 0 || p.InTrash) { W.Toast("먼저 파일이나 폴더를 고르세요."); return; } string to = H.Other(p) is { InTrash: false } o ? o.Loc : p.Loc; int k = await Dialogs.Choose(W, I18n.F("{0} 에 링크를 만듭니다. 심볼릭 링크는 자리를 가리키고, 하드 링크는 같은 파일의 또 다른 이름입니다.", KitWindow.Tilde(to)), "심볼릭 링크", "하드 링크", "취소"); if (k is not (0 or 1)) return; string last = null; foreach (var x in l) { if (k == 1 && Nix.Stat(x) is not { IsReg: true }) throw new IOException("하드 링크는 파일에만 만들 수 있습니다"); last = Ops.LinkTo(x, Path.Combine(to, Path.GetFileName(x)), k == 1); } (H.Other(p) ?? p).Refresh(); });
        public void Term() { if (H.Active.InTrash) return; foreach (var t in new[] { "x-terminal-emulator", "gnome-terminal", "kgx", "ptyxis", "konsole", "xfce4-terminal", "mate-terminal", "lxterminal", "foot", "alacritty", "kitty", "xterm" }) if (Kit.Which(t) is { } x) { try { var i = Kit.Psi(x); i.WorkingDirectory = H.Active.Loc; using var _ = System.Diagnostics.Process.Start(i); return; } catch (Exception ex) { Kit.Log("터미널: " + ex.Message); } } W.Toast("터미널 프로그램을 찾지 못했습니다"); }
        public void Restore(IFolder p) => W.Safe(async () => { var l = p.Entries(); if (l.Count == 0) return; var bad = new List<string>(); foreach (var e in l) { if (e.From == null) { bad.Add(I18n.F("원래 자리를 모릅니다: {0}", e.Name)); continue; } try { if (!Bin.Restore(e.Path, e.From)) bad.Add(I18n.F("그 자리에 이미 있어 그대로 둠: {0}", e.From)); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { bad.Add(e.Name + ": " + Ask.Why(ex)); } } p.Refresh(); if (bad.Count > 0) await Dialogs.Error(W, string.Join("\n", bad.Take(12))); else W.Toast(I18n.F("{0}개를 제자리로 되살렸습니다", l.Count)); });
        public void EmptyBin() => W.Safe(async () => { var l = await Task.Run(() => Bin.List(Disks.Shown().Select(m => m.At))); if (l.Count == 0) { W.Toast("휴지통이 비어 있습니다"); return; } if (await Dialogs.Confirm(W, I18n.F("휴지통의 {0}개를 완전히 지울까요? 되돌릴 수 없습니다.", l.Count), "완전히 지우기", "취소", true)) W.Watch(Ops.Purge(l.Select(e => e.At).ToList())); });
        public (string, string, Action)[] Menu(IFolder p)
        {
            var l = p.Selected(); void K(Key k, KeyModifiers m = 0) => Key(p, k, m); if (p.InTrash) return new (string, string, Action)[] { ("제자리로 되살리기", "back", l.Count > 0 ? () => Restore(p) : null), ("완전히 지우기…", "trash", l.Count > 0 ? () => K(Avalonia.Input.Key.Delete) : null), (null, null, null), ("휴지통 비우기…", "trash", EmptyBin) };
            if (l.Count == 0) return new (string, string, Action)[] { ("새 폴더", "folder", () => K(Avalonia.Input.Key.F7)), ("새 파일", "file", NewFile), ("붙여넣기", "copy", () => K(Avalonia.Input.Key.V, KeyModifiers.Control)), ("여러 개로 붙여넣기… (Ctrl+Shift+V)", "copy", () => K(Avalonia.Input.Key.V, KeyModifiers.Control | KeyModifiers.Shift)), ("앞에 복사한 것 붙여넣기…", "history", () => Shelf_(p)), (null, null, null), ("이 폴더를 즐겨찾기에", "star", () => { Marks = Marks.Append(p.Loc).Distinct().ToList(); H.Sides(); }), ("터미널 열기", "terminal", Term), ("정보", "info", () => W.Info(new() { p.Loc })) };
            var one = p.Current; return new (string, string, Action)[] { ("열기", "external", () => p.Open(one)), ("미리 보기 (F3)", "eye", () => K(Avalonia.Input.Key.F3)), (null, null, null), ("반대쪽으로 복사 (F5)", "copy", () => K(Avalonia.Input.Key.F5)), ("반대쪽으로 이동 (F6)", "send", () => K(Avalonia.Input.Key.F6)), ("다른 곳으로 복사 · 이동…", "send", () => W.Send(l)), (null, null, null), ("잘라내기", "extract", () => K(Avalonia.Input.Key.X, KeyModifiers.Control)), ("복사", "copy", () => K(Avalonia.Input.Key.C, KeyModifiers.Control)), ("경로 복사", "text", () => _ = Board.Text(p.V, string.Join("\n", l))), (null, null, null), ("한 번 더 만들기 (Shift+F5)", "copy", () => K(Avalonia.Input.Key.F5, KeyModifiers.Shift)), ("복사본 여러 개 만들기…", "copy", () => W.Safe(() => ManyCopies.Open(W, l, p.Loc))), (null, null, null), (l.Count > 1 ? "이름 여러 개 바꾸기… (F2)" : "이름 바꾸기 (F2)", "edit", () => K(Avalonia.Input.Key.F2)), ("링크 만들기…", "link", () => MakeLink()), ("자리 남기고 옮기기…", "link", one?.Dir == true && l.Count == 1 && Moves.Why(one.Path, null) == null ? () => SpaceView.Move_(W, one.Path) : null), ("휴지통으로", "trash", () => K(Avalonia.Input.Key.Delete)), (null, null, null), ("즐겨찾기에", "star", one?.Dir == true ? () => { Marks = Marks.Append(one.Path).Distinct().ToList(); H.Sides(); } : null), ("정보 · 권한 (Alt+Enter)", "info", () => K(Avalonia.Input.Key.Enter, KeyModifiers.Alt)) };
        }
        /// <summary>앞에 복사한 묶음들 중 하나를 여기에</summary>
        void Shelf_(IFolder p) { if (p.InTrash) return; var l = Ren.Shelf.All; if (l.Count == 0) { W.Toast("아직 복사한 것이 없습니다 (SwiftHaul 을 켠 뒤로)"); return; } if (p.V is Avalonia.Controls.Control at) Menus.Show(at, l.Select(s => (I18n.Keep(s.Title + "   ·   " + KitWindow.Tilde(s.From)), "copy", (Action)(() => { var f = s.Paths.Where(x => Nix.Stat(x) != null).ToList(); if (f.Count == 0) { W.Toast("그 파일들이 이제 없습니다."); return; } ManyCopies.Paste(W, f, p.Loc, false); }))).ToArray()); }
        public bool Key(IFolder p, Key k, KeyModifiers m)
        {
            var l = p.Selected(); bool c = m == KeyModifiers.Control, n = m == 0, sh = m == KeyModifiers.Shift; void Need(Action a) { if (l.Count == 0) W.Toast("먼저 파일이나 폴더를 고르세요."); else a(); } if (p.InTrash && !(k is Avalonia.Input.Key.Delete or Avalonia.Input.Key.F8 or Avalonia.Input.Key.L or Avalonia.Input.Key.Z)) return false; switch (k)
            {
                case Avalonia.Input.Key.F2 when n: Need(() => { if (l.Count > 1) W.RenameMany(l); else W.Safe(async () => { string old = Path.GetFileName(l[0]); if (await Dialogs.Input(W, "새 이름", old, "이름 바꾸기") is { Length: > 0 } s && s != old) { string d = p.Loc; string at = await Task.Run(() => Ops.Rename(l[0], s)); if (p.Loc == d) p.Go(d, at); } }); }); return true; case Avalonia.Input.Key.M when c: W.RenameMany(l); return true; case Avalonia.Input.Key.F5 when sh: Need(() => ManyCopies.Dup(W, l)); return true; case Avalonia.Input.Key.V when m == (KeyModifiers.Control | KeyModifiers.Shift): W.Safe(async () => { var (f, _) = await Board.Get(p.V); if (f.Count == 0) { W.Toast("먼저 파일이나 폴더를 복사(Ctrl+C)하세요."); return; } string d = p.Loc; await ManyCopies.Open(W, f, d); }); return true; case Avalonia.Input.Key.V when m == (KeyModifiers.Control | KeyModifiers.Alt): Shelf_(p); return true;
                case Avalonia.Input.Key.F3 when n: case Avalonia.Input.Key.Space when n: if (p.Current is { Up: false } e3) W.Preview(e3.Path); return true; case Avalonia.Input.Key.F4 when n: if (p.Current is { Up: false } e4) Kit.Open(e4.Path); return true;
                case Avalonia.Input.Key.F5 when n: case Avalonia.Input.Key.F6 when n: Need(() => { var o = H.Other(p); if (o == null || o.InTrash) { W.Send(l); return; } W.Safe(async () => { bool mv = k == Avalonia.Input.Key.F6; if (o.Loc == p.Loc) { if (mv) { W.Toast("두 창이 같은 폴더입니다"); return; } } if (await Dialogs.Confirm(W, I18n.F(mv ? "{0} 을(를)\n{1} 로 이동할까요?" : "{0} 을(를)\n{1} 로 복사할까요?", l.Count == 1 ? Path.GetFileName(l[0]) : I18n.F("{0}개", l.Count), KitWindow.Tilde(o.Loc)), mv ? "이동" : "복사")) W.Transfer(mv ? OpKind.Move : OpKind.Copy, l, o.Loc); }); }); return true;
                case Avalonia.Input.Key.F7 when n: W.Safe(async () => { if (await Dialogs.Input(W, "새 폴더 이름", I18n.T("새 폴더")) is { Length: > 0 } s) { string d = p.Loc; string at = await Task.Run(() => Ops.Mkdir(d, s.Trim())); if (p.Loc == d) p.Go(d, at); } }); return true; case Avalonia.Input.Key.Delete when n || sh: case Avalonia.Input.Key.F8 when n || sh: Need(() => { if (p.InTrash) W.Safe(async () => { if (await Dialogs.Confirm(W, I18n.F("{0}개를 완전히 지울까요? 되돌릴 수 없습니다.", l.Count), "완전히 지우기", "취소", true)) W.Watch(Ops.Purge(l)); }); else W.Delete(l, sh); }); return true;
                case Avalonia.Input.Key.C when c: Need(() => { ManyCopies.Fresh(); Ren.Shelf.Put(l); _ = Board.Put(p.V, l, false); W.Toast(I18n.F("{0}개 복사함 — 붙여넣을 곳에서 Ctrl+V", l.Count)); }); return true; case Avalonia.Input.Key.X when c: Need(() => { _ = Board.Put(p.V, l, true); W.Toast(I18n.F("{0}개 잘라냄 — 붙여넣을 곳에서 Ctrl+V", l.Count)); }); return true; case Avalonia.Input.Key.V when c: W.Safe(async () => { var (f, cut) = await Board.Get(p.V); if (f.Count == 0) { W.Toast("붙여넣을 파일이 없습니다"); return; } if (cut) { W.Transfer(OpKind.Move, f, p.Loc); await Board.Clear(p.V); } else { Ren.Shelf.Put(f); ManyCopies.Paste(W, f, p.Loc, ManyCopies.Again(f, p.Loc)); } }); return true;
                case Avalonia.Input.Key.Z when c: W.Undo(); return true; case Avalonia.Input.Key.Y when c: case Avalonia.Input.Key.Z when m == (KeyModifiers.Control | KeyModifiers.Shift): W.Undo(true); return true; case Avalonia.Input.Key.H when c: Pane.Hidden = !Pane.Hidden; H.Again(); return true; case Avalonia.Input.Key.L when c: p.Edit(); return true; case Avalonia.Input.Key.R when c: p.Refresh(); return true; case Avalonia.Input.Key.F when c: W.Find("under:\"" + p.Loc + "\" "); return true; case Avalonia.Input.Key.Enter when m == KeyModifiers.Alt: W.Info(l.Count > 0 ? l : new() { p.Loc }); return true;
            }
            return false;
        }
    }
}
