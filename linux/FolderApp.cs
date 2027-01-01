// 다른 프로그램이 여는 폴더를 SwiftHaul 로: 기본 파일 관리자(~/.config/mimeapps.list 의 inode/directory)를 바꾸고 되돌림. 내 계정에만, 사용자가 켤 때만
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NowKit;

namespace MapNow
{
    static class FolderApp
    {
        public const string Mime = "inode/directory"; static string List => Path.Combine(Kit.ConfigHome, "mimeapps.list"); static string Text() { try { return File.Exists(List) ? File.ReadAllText(List) : null; } catch (IOException) { return null; } }
        public static bool On => DefaultApp.On(Mime);
        /// <summary>밖에서 연 폴더를 여는 모드: "" = 묻기 · explore · command</summary>
        public static string With { get => Kit.Get("open.with", "") is "explore" or "command" ? Kit.Get("open.with") : ""; set => Kit.Set("open.with", string.IsNullOrEmpty(value) ? null : value); }
        static string Now_ { get { var l = (Text() ?? "").Split('\n'); int i = Array.FindIndex(l, x => x.Trim() == "[Default Applications]"); for (i++; i > 0 && i < l.Length && !l[i].StartsWith('['); i++) if (l[i].StartsWith(Mime + "=")) return l[i].Trim(); return null; } }
        /// <summary>켜면 바뀌는 것 (적지 않음)</summary>
        public static string Lines() => List + "\n   " + (Now_ ?? I18n.T("(없음)")) + "\n   →  " + Mime + "=" + Kit.Meta.Cmd + ".desktop";
        public const string Say = "켜면 기본 파일 관리자가 SwiftHaul 이 됩니다. 내 계정의 설정 파일에서 아래 한 줄만 바꾸고, 관리자 권한은 쓰지 않습니다.\n\n지금 값을 그대로 적어 두었다가 끌 때 되돌립니다. 그 사이 다른 프로그램이 바꾼 값은 건드리지 않습니다. 바탕 화면과 지금 쓰는 파일 관리자는 지우거나 바꾸지 않습니다.";
        /// <summary>켜고 끄기. 돌려주는 것 = 알릴 말 (없으면 null)</summary>
        public static string Set(bool on)
        {
            if (on == On) return null; if (on)
            {
                string was = Text(); Kit.Meta.Mime = Mime + ";"; /* AppImage 의 메뉴 항목이 폴더를 받게 */ if (Kit.Package == PackageKind.AppImage) SelfMenu.Add(); DefaultApp.Set(true, new[] { Mime }); Kit.Set("folders.was", was); Kit.Set("folders.made", was == null); Kit.Set("folders.wrote", Text()); string id = Kit.Meta.Cmd + ".desktop";
                if (Kit.Which("xdg-mime") is { } x && Kit.Run(x, new[] { "query", "default", Mime }, out string o, 8000) == 0 && o.Trim() != id) return I18n.F("적었지만 이 데스크톱은 아직 {0} 을(를) 씁니다. 데스크톱의 '기본 앱' 설정에서 SwiftHaul 을 고르세요.", o.Trim().Length == 0 ? "?" : o.Trim()); return null;
            }
            // 그대로면 처음 파일 그대로, 그 사이 바뀌었으면 우리 줄만
            bool same = Kit.Get("folders.wrote", "") is { Length: > 0 } w && Text() == w; if (same && Kit.GetBool("folders.made", false)) { File.Delete(List); Kit.Set("assoc.prev", null); } else if (same && Kit.GetRaw("folders.was") is string s) { var t = List + ".now"; File.WriteAllText(t, s); File.Move(t, List, true); Kit.Set("assoc.prev", null); } else DefaultApp.Set(false, new[] { Mime });
            foreach (var k in new[] { "folders.was", "folders.made", "folders.wrote" }) Kit.Set(k, null); return null;
        }
        public static readonly string[] Help = { "folders [status] | on | off | open ask|explore|command", "기본 파일 관리자로 쓰기: 상태 · 켜기(무엇이 바뀌는지 보이고 물음, -y 면 묻지 않음) · 되돌리기 · 밖에서 연 폴더를 여는 곳" };
        public static int Run(List<string> a)
        {
            string s = a.FirstOrDefault()?.ToLowerInvariant() ?? "status", w = With.Length == 0 ? "ask" : With; if (s == "status") { if (Cli.Json) Cli.JsonOut(MiniJson.O("folders", On, "open", w)); else { Cli.Out(I18n.T("폴더 열기") + ": " + I18n.T(On ? "켜짐" : "꺼짐")); Cli.Out(I18n.T("밖에서 연 폴더 · 파일을") + ": " + (w == "ask" ? I18n.T("물어보기") : w == "explore" ? Modes.Explorer : Modes.Command)); } return 0; }
            if (s == "open" && a.Count > 1 && a[1].ToLowerInvariant() is "ask" or "explore" or "command") { With = a[1].ToLowerInvariant() is "ask" ? "" : a[1].ToLowerInvariant(); return 0; } if (s == "off") { Set(false); Cli.Out("되돌렸습니다. 이제 폴더는 앞의 설정대로 열립니다."); return 0; } if (s != "on") { Cli.Err(I18n.F("알 수 없는 명령: {0}", string.Join(" ", a))); return 2; }
            if (On) { Cli.Out(I18n.T("폴더 열기") + ": " + I18n.T("켜짐")); return 0; } Cli.Out(I18n.T(Say).Replace("\n\n", "\n")); Cli.Out(Lines()); if (!Cli.Yes && (Console.IsInputRedirected || !Cli.Confirm(I18n.T("켤까요?")))) { Cli.Err("바꾸지 않았습니다."); return 1; } var m = Set(true); Cli.Out(m ?? "켰습니다. 되돌리기: swifthaul folders off"); return m == null ? 0 : 1;
        }
    }
}
