// 'Windows 탐색기 대신 쓰기': 설정 카드 · 켜기 전 설명(무엇이 무엇으로 바뀌는지 그대로 보임) · 명령 줄(swifthaul folders)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using NowKit;
using NowKit.UI;

namespace MapNow
{
    static class FolderCards
    {
        /// <summary>바뀔 값을 사람이 읽을 수 있게 한 줄씩</summary>
        public static string Lines(bool folders, bool wine) { var b = new StringBuilder(); foreach (var g in FolderHandler.Preview(folders, wine).GroupBy(x => x.key)) { b.Append("HKEY_CURRENT_USER\\").Append(g.Key).Append("\r\n"); foreach (var x in g) b.Append("   ").Append(x.name.Length == 0 ? I18n.T("(기본값)") : x.name).Append(": ").Append(x.was == null ? I18n.T("(없음)") : x.was.Length == 0 ? I18n.T("(빈 값)") : x.was).Append("  →  ").Append(x.now == null ? I18n.T("(없음)") : x.now.Length == 0 ? I18n.T("(빈 값)") : x.now).Append("\r\n"); } return b.ToString().TrimEnd(); }
        public const string Say1 = "켜면 내 계정에만 아래 값을 적습니다. 관리자 권한은 쓰지 않습니다.\n\n· 다른 프로그램의 '폴더 열기' 와, 탐색기에서 폴더 · 드라이브를 두 번 누르는 것이 SwiftHaul 로 옵니다. Win+E 도 켜면 Win+E 가 SwiftHaul 을 엽니다.\n\n· 작업 표시줄과 바탕 화면은 그대로 탐색기입니다. 제어판 · 휴지통 · 휴대폰 · 파일 고르는 창도 탐색기가 맡습니다.\n\n· SwiftHaul 이 없어졌거나 켜지지 않거나 제때 대답하지 않으면, 폴더는 탐색기로 열립니다.\n\n· 지금 값을 그대로 적어 두었다가, 끄거나 앱을 지우면 되돌립니다. 그 사이 다른 프로그램이 바꾼 값은 건드리지 않습니다.";
        public const string Say2 = "탐색기가 폴더 창을 열면 같은 폴더를 SwiftHaul 에 열고, 잘 열린 것을 확인한 뒤 그 탐색기 창을 닫습니다. 탐색기 창이 잠깐 보였다가 닫힙니다. 레지스트리의 폴더 설정은 바꾸지 않습니다.\n\n· 그대로 두는 것: 제어판, 휴지통, 휴대폰, 검색 결과, 압축 파일, 로그인이 필요한 네트워크, 읽을 수 없는 폴더, 탭이 여럿인 창, 이미 열려 있던 창, 파일 고르는 창.\n\n· Shift 를 누른 채 열면 탐색기에 그대로 둡니다. 알림 영역 아이콘의 메뉴에서 잠깐 쉬게 할 수도 있습니다.\n\n· 같은 폴더가 자꾸 다시 열리면 넘겨받기를 스스로 멈춥니다.\n\n· SwiftHaul 이 알림 영역에서 기다려야 하므로, 로그인할 때 켜기가 꺼져 있으면 함께 켭니다. 끄면 그것도 되돌립니다.";
        public static bool Explain1(IWin32Window o, bool folders, bool wine)
        {
            string l = Lines(folders, wine); return Dialogs.Custom(o, I18n.T("폴더를 SwiftHaul 로 열기"), I18n.T(Say1), new[] { "켜기", "취소" }, b => { var t = new TextBox { Multiline = true, ReadOnly = true, WordWrap = false, ScrollBars = ScrollBars.Both, BorderStyle = BorderStyle.FixedSingle, BackColor = T.Cur.Input, ForeColor = T.Cur.InputText, Font = T.Cur.Font, Width = T.Dpi(636), Height = T.Fh(190), Text = l, TabStop = false, AccessibleName = I18n.T("바뀌는 값") }; DarkBars.On(t); b.Body.Controls.Add(t); b.Body.Controls.Add(L.Text(I18n.F("SwiftHaul 이 없을 때 되돌리기: Win+R 에서 {0} --back", FolderHandler.Shown), true, 630)); }, 700) == 0;
        }
        public static bool Explain2(IWin32Window o) => Dialogs.Custom(o, I18n.T("탐색기 창 넘겨받기"), I18n.T(Say2), new[] { "켜기", "취소" }, b => { }, 620) == 0;

        public static TCard Card(Form f, Action again)
        {
            var c = new TCard("Windows 탐색기 대신 쓰기", "꺼진 것이 기본입니다. 내 계정에만 적용됩니다"); var why = FolderHandler.Why; bool own = false; void Safe(Action a) { try { a(); } catch (Exception ex) { Kit.Log("폴더 열기: " + ex); Dialogs.Error(f, ex.Message); } f.BeginInvoke(again); }
            string[] ids = { "", "explore", "command" }; var to = new TSegment(I18n.T("물어보기"), Modes.Explorer.Name, Modes.Command.Name) { SelectedIndex = Math.Max(0, Array.IndexOf(ids, Opening.With)) }; to.SelectedIndexChanged += (s, e) => { if (!DevShot.On) Opening.With = ids[to.SelectedIndex]; }; KitForm.Row(c, "밖에서 연 폴더", to);
            TCheck Sw(string text, bool on, bool can, Func<bool, bool> set) { var k = new TCheck(I18n.T(text)) { Checked = on, Enabled = can }; k.CheckedChanged += (s, e) => { if (own || DevShot.On) return; bool want = k.Checked; f.BeginInvoke(new Action(() => Safe(() => { if (!set(want)) { own = true; k.Checked = !want; own = false; } }))); }; return k; }
            var fh = Sw("다른 프로그램이 폴더를 열 때 SwiftHaul 로", FolderHandler.FoldersOn, why == null, on => { if (!on) { FolderHandler.TurnOff(true, false); return true; } if (!Explain1(f, true, false)) return false; FolderHandler.TurnOn(true, false); return true; }); var we = Sw("Win+E 를 누르면 SwiftHaul 로", FolderHandler.WinEOn, why == null, on => { if (!on) { FolderHandler.TurnOff(false, true); return true; } if (!Explain1(f, false, true)) return false; FolderHandler.TurnOn(false, true); return true; });
            var tk = Sw("탐색기가 그래도 여는 폴더 창 넘겨받기", Takeover.Pref, true, on => { if (on && !Explain2(f)) return false; Takeover.Set(on); return true; }); KitForm.Full(c, L.Stack(fh, we, tk)); if (Takeover.Off != null && Takeover.Pref) KitForm.Full(c, KitForm.Sub(I18n.T("넘겨받기가 스스로 멈춰 있습니다. 다시 쓰려면 껐다가 켜세요.")));
            if (FolderHandler.FoldersOn && !FolderHandler.Wide && why == null) { var w = new TButton("더 많은 프로그램에서 켜기…"); w.Click += (s, e) => Safe(() => { if (Explain1(f, true, false)) FolderHandler.TurnOn(true, false); }); KitForm.Full(c, L.Row(w, L.Text(I18n.T("앞 버전에서 켠 설정이라, '열기' 를 이름으로 부르는 프로그램(브라우저 · 메신저 등)은 아직 탐색기로 갑니다."), true, 520))); }
            KitForm.Full(c, KitForm.Sub(why ?? I18n.T("켜기 전에 무엇이 바뀌는지 그대로 보여 드립니다. 작업 표시줄과 바탕 화면은 탐색기 그대로이고, SwiftHaul 이 켜지지 않으면 폴더는 탐색기로 열립니다."))); if (why == null && (FolderHandler.Any || Takeover.Pref)) { var bk = new TButton("모두 앞의 설정으로 되돌리기"); bk.Click += (s, e) => Safe(() => { Takeover.Set(false); FolderHandler.Remove(); }); KitForm.Full(c, L.Row(bk)); KitForm.Full(c, KitForm.Sub(I18n.F("SwiftHaul 이 없을 때 되돌리기: Win+R 에서 {0} --back", FolderHandler.Shown))); } return c;
        }
    }

    static class FolderCli
    {
        public static readonly string[] Help = { "folders [status] | on [--folders] [--win-e] [--takeover] | off | open ask|explore|command", "탐색기 대신 쓰기: 상태 · 켜기(무엇이 바뀌는지 보이고 물음, -y 면 묻지 않음) · 모두 되돌리기 · 밖에서 연 폴더를 여는 곳" };
        public static int Run(List<string> a)
        {
            string sub = a.Count > 0 ? a[0].ToLowerInvariant() : "status"; if (sub == "status")
            {
                string w = Opening.With.Length == 0 ? "ask" : Opening.With; if (Cli.Json) { Cli.JsonOut(MiniJson.O("folders", FolderHandler.FoldersOn, "wide", FolderHandler.Wide, "winE", FolderHandler.WinEOn, "takeover", Takeover.Pref, "open", w)); return 0; }
                void Say(string n, string v) => Cli.Out(I18n.T(n) + ": " + I18n.T(v)); Say("폴더 열기", FolderHandler.FoldersOn ? "켜짐" : "꺼짐"); Say("Win+E", FolderHandler.WinEOn ? "켜짐" : "꺼짐"); Say("탐색기 창 넘겨받기", Takeover.Pref ? "켜짐" : "꺼짐"); Say("밖에서 연 폴더 · 파일을", w == "ask" ? "물어보기" : Opening.Of(w).Name); return 0;
            }
            if (sub == "off") { Takeover.Set(false); FolderHandler.Remove(); Cli.Out(I18n.T("되돌렸습니다. 이제 폴더는 앞의 설정대로 열립니다.")); return 0; }
            if (sub == "open" && a.Count > 1 && new[] { "ask", "explore", "command" }.Contains(a[1].ToLowerInvariant())) { Opening.With = a[1].ToLowerInvariant() == "ask" ? "" : a[1].ToLowerInvariant(); return 0; }
            if (sub != "on") { Cli.Err(I18n.F("알 수 없는 명령: {0}", string.Join(" ", a))); return 2; }
            bool f = Cli.Flag(a, "--folders"), e = Cli.Flag(a, "--win-e"), t = Cli.Flag(a, "--takeover"); if (!f && !e && !t) f = e = true; if ((f || e) && FolderHandler.Why != null) { Cli.Err(FolderHandler.Why); return 1; }
            if (f || e) { Cli.Out(I18n.T(FolderCards.Say1).Replace("\n\n", "\n")); Cli.Out(""); Cli.Out(FolderCards.Lines(f, e)); Cli.Out(""); } if (t) { Cli.Out(I18n.T(FolderCards.Say2).Replace("\n\n", "\n")); Cli.Out(""); } if (!Cli.Yes && (Console.IsInputRedirected || !Cli.Confirm(I18n.T("켤까요?")))) { Cli.Err(I18n.T("바꾸지 않았습니다.")); return 1; }
            if (f || e) FolderHandler.TurnOn(f, e); if (t) Takeover.Set(true); Cli.Out(I18n.T("켰습니다. 되돌리기: swifthaul folders off")); return 0;
        }
    }
}
