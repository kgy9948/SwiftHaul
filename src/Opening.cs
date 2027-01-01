// 밖에서 온 폴더 · 파일을 어느 모드로 열지: 처음 한 번 묻고, '다음에도' 면 기억함 (설정에서 바꿈)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using NowKit;
using NowKit.UI;

namespace MapNow
{
    /// <summary>SwiftOpen.exe 와의 약속: 먼저 이름을 차지한 쪽만 폴더를 엶. 제때 차지하지 못하면 SwiftOpen 이 탐색기로 염</summary>
    static class Ack
    {
        static readonly List<Mutex> _held = new List<Mutex>(); static bool Ok(string n) => n != null && n.StartsWith("SwiftOpen.") && n.Length < 80 && n.IndexOf('\\') < 0;
        public static bool Claim(string n) { if (!Ok(n)) return true; var m = new Mutex(false, @"Local\" + n + ".claim", out bool made); if (!made) { m.Dispose(); return false; } lock (_held) { _held.Add(m); if (_held.Count > 64) { _held[0].Dispose(); _held.RemoveAt(0); } } return true; }
        public static void Done(string n) { if (!Ok(n)) return; try { using (var e = EventWaitHandle.OpenExisting(@"Local\" + n + ".done")) e.Set(); } catch (WaitHandleCannotBeOpenedException) { } catch (UnauthorizedAccessException) { } }
    }

    static class Opening
    {
        /// <summary>"" = 묻기 · explore · command</summary>
        public static string With { get { var s = Kit.Get("open.with", ""); return s == "explore" || s == "command" ? s : ""; } set => Kit.Set("open.with", string.IsNullOrEmpty(value) ? null : value); }
        public static Mode Of(string s) => s == "command" ? Modes.Command : s == "explore" ? Modes.Explorer : null;
        /// <summary>탐색기에게 그대로 맡김 (SwiftHaul 의 '탐색기로 열기' 등). 폴더 열기 등록을 거치지 않고, 넘겨받기도 그 창은 건드리지 않음</summary>
        public static void ToExplorer(string path, bool select = false)
        {
            Takeover.Leave(select ? Vfs.Parent(path) : path); if (App.Test.Length > 0) { Kit.Log("시험: 탐색기를 켜지 않음 " + path); return; } var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"); if (select) { Kit.Reveal(path); return; }
            try { using (System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe, string.IsNullOrEmpty(path) ? "" : path.EndsWith("\\") && path.IndexOf(' ') < 0 ? path : "\"" + path.TrimEnd('\\') + "\"") { UseShellExecute = false })) { } } catch (System.ComponentModel.Win32Exception ex) { Kit.Log("탐색기: " + ex.Message); }
        }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p); [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool on); [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId(); [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
        /// <summary>뒤에 있던 앱의 창을 앞으로 (사용자가 방금 연 폴더이므로). 보통 방법이 안 되면 앞 창의 입력에 잠깐 붙어서</summary>
        public static void Front(Form f)
        {
            if (f == null || f.IsDisposed || !f.IsHandleCreated) return; f.Activate(); var w = GetForegroundWindow(); if (w == f.Handle || w == IntPtr.Zero || SetForegroundWindow(f.Handle) && GetForegroundWindow() == f.Handle) return; uint a = GetWindowThreadProcessId(w, out _), me = GetCurrentThreadId();
            if (a != 0 && a != me && AttachThreadInput(me, a, true)) try { BringWindowToTop(f.Handle); SetForegroundWindow(f.Handle); } finally { AttachThreadInput(me, a, false); }
        }
    }

    /// <summary>"무엇으로 열까요": 그림 두 장 + 다음에도</summary>
    sealed class OpenPicker : ThemedForm
    {
        public Mode Got; public bool Keep = true, Explorer; readonly Label _what; readonly FlowLayoutPanel _row;
        public OpenPicker(string what)
        {
            T.DpiScale = T.FormScale(this); var t = T.Cur; Text = Kit.Meta.Name; ShowMinMax = false; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen; ShowInTaskbar = true; KeyPreview = true; FormBorderStyle = FormBorderStyle.FixedSingle; try { Icon = Icon.ExtractAssociatedIcon(Kit.ExePath); } catch { }
            var f = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, BackColor = t.Window, Location = new Point(T.Dpi(26), Padding.Top + T.Dpi(10)) }; f.Controls.Add(new Label { AutoSize = true, Font = t.Header, ForeColor = t.Text, Text = I18n.T("이 폴더를 무엇으로 열까요?"), Margin = new Padding(0, 0, 0, T.Dpi(4)) });
            _row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = t.Window, Margin = Padding.Empty }; Got = Opening.Of(Kit.Get("fm.openwith", "")) ?? Modes.Explorer; foreach (var m in new[] { Modes.Explorer, Modes.Command }) { var c = new ModeCard(m) { On = m == Got, Size = new Size(T.Dpi(262), T.Fh(214)) }; c.Click += (s, e) => { Got = m; Done(); }; c.GotFocus += (s, e) => { Got = m; foreach (ModeCard x in _row.Controls) x.On = x == c; }; _row.Controls.Add(c); }
            _what = new Label { AutoSize = false, AutoEllipsis = true, Size = new Size(_row.PreferredSize.Width - T.Dpi(10), T.Fh(20)), UseMnemonic = false, ForeColor = t.SubText, Text = what, Margin = new Padding(0, 0, 0, T.Dpi(14)) }; f.Controls.Add(_what); f.Controls.Add(_row);
            var k = new TCheck("다음에도 이렇게 열기 (설정에서 바꿀 수 있습니다)") { Checked = Keep, Margin = new Padding(0, T.Dpi(4), 0, T.Dpi(8)) }; k.CheckedChanged += (s, e) => Keep = k.Checked; f.Controls.Add(k); var w = new TButton("이번만 Windows 탐색기로", BtnKind.Ghost); w.Click += (s, e) => { Explorer = true; Done(); }; f.Controls.Add(L.Row(w));
            Controls.Add(f); f.PerformLayout(); ClientSize = new Size(f.PreferredSize.Width + T.Dpi(46), f.PreferredSize.Height + Padding.Top + T.Dpi(28)); MinimumSize = MaximumSize = Size; Shown += (s, e) => { Opening.Front(this); _row.Controls.OfType<ModeCard>().First(c => c.On).Focus(); };
        }
        public void More(string what) { _what.Text = what; Opening.Front(this); } void Done() { DialogResult = DialogResult.OK; Close(); }
        protected override bool ProcessCmdKey(ref Message m, Keys k) { if (k == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); return true; } if (k == Keys.Enter && ActiveControl is ModeCard) { Done(); return true; } if (k == Keys.D1 || k == Keys.D2) { Got = k == Keys.D1 ? Modes.Explorer : Modes.Command; Done(); return true; } return base.ProcessCmdKey(ref m, k); }
    }
}
