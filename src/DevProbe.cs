// 시험 사본에서만: 창 안의 부품 수 · 남아 있는 처리기 수를 파일로 적음 (화면을 오가는 동안 무엇이 쌓이는지 보는 시험용)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using NowKit;

namespace MapNow
{
    /// <summary>시험 사본에서만: 단축키에서 창이 보일 때까지의 토막 시간</summary>
    static class Lag { static readonly System.Text.StringBuilder _b = new System.Text.StringBuilder(); static readonly bool _on = App.Test.Length > 0; public static void M(string what) { if (_on) lock (_b) _b.Append(what).Append('=').Append((System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString("0.00")).Append(' '); } public static string Take() { lock (_b) { var s = _b.ToString(); _b.Clear(); return s; } } }
    static class DevProbe
    {
        public const int Msg = 0x8000 + 0x51;
        static IEnumerable<Control> All(Control c) { foreach (Control k in c.Controls) { yield return k; foreach (var x in All(k)) yield return x; } }
        static int Subs(Type t, string name) { var f = t.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public); return (f?.GetValue(null) as Delegate)?.GetInvocationList().Length ?? (f == null ? -1 : 0); }
        /// <summary>시험: 그 창의 SwiftExplorer 에 명령 하나 (cmd.txt 에 적힌 것) · 끝내기</summary>
        public static void Explorer(int what, IntPtr win, Host host)
        {
            if (what == 6) { host.Exit(); return; } var f = Path.Combine(Path.GetDirectoryName(Kit.ExePath), "cmd.txt"); if (!File.Exists(f)) return; var c = File.ReadAllText(f).Trim(); var x = ExStore.Live.FirstOrDefault(l => l.Host.Handle == win) ?? ExStore.Live.FirstOrDefault(); try { if (x == null && !c.StartsWith("page:") && !c.StartsWith("scroll:")) return; if (c.StartsWith("go:")) x.F.Act.GoText(c.Substring(3)); else if (c.StartsWith("sel:")) x.F.Act.Grid.GoTo(c.Substring(4)); else if (c.StartsWith("page:")) MainForm.Cur?.ShowPage(c.Substring(5)); else if (c.StartsWith("scroll:")) { foreach (var p in All(MainForm.Cur).OfType<Panel>().Where(p => p.AutoScroll && p.Visible)) p.AutoScrollPosition = new System.Drawing.Point(0, int.Parse(c.Substring(7))); } else if (c.StartsWith("hold:")) Hold(c.Substring(5)); else if (c.StartsWith("key:")) Press(c.Substring(4)); else if (c.StartsWith("mark:")) { var w = c.Substring(5).Split('|'); x.F.Act.Grid.SetMarks(x.F.Act.Grid.Items.Where(v => w.Contains(v.Name))); x.F.CursorChanged(); } else if (c.StartsWith("text:")) ClipX.SetText(c.Substring(5).Replace("\\n", "\n")); else if (c.StartsWith("pick:")) foreach (var i in c.Substring(5).Split(',').Select(int.Parse)) x.W.Tabs[i].Picked = true; else x.F.Run(c); } finally { File.Delete(f); }
        }
        // 보이지 않는 데스크톱에는 진짜 입력을 넣을 수 없음 (SendInput 은 사용자가 보는 화면으로 감). 그래서 이 스레드의 글쇠 상태만 눌린 것으로 두고 글쇠 신호를 보냄: 그 뒤는 진짜와 같은 길
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetKeyboardState(byte[] b); [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetFocus(); [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PostMessageW(IntPtr h, int m, IntPtr w, IntPtr l); [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint MapVirtualKeyW(uint c, uint t);
        static byte Vk(string s) => (byte)(s == "Ctrl" ? Keys.ControlKey : s == "Shift" ? Keys.ShiftKey : s == "Alt" ? Keys.Menu : (Keys)Enum.Parse(typeof(Keys), s));
        static void Hold(string s) { var b = new byte[256]; foreach (var k in s.Split('+').Where(x => x.Length > 0)) { b[Vk(k)] = 0x80; if (k == "Ctrl") b[0xA2] = 0x80; if (k == "Shift") b[0xA0] = 0x80; if (k == "Alt") b[0xA4] = 0x80; } SetKeyboardState(b); }
        static void Press(string s)
        {
            var h = GetFocus(); var p = s.Split('+'); Hold(string.Join("+", p.Take(p.Length - 1))); byte v = Vk(p[p.Length - 1]); bool alt = p.Contains("Alt") && !p.Contains("Ctrl"); long l = 1 | (long)MapVirtualKeyW(v, 0) << 16 | (alt ? 1L << 29 : 0); File.WriteAllText(Path.Combine(Path.GetDirectoryName(Kit.ExePath), "key.txt"), Control.FromChildHandle(h)?.GetType().Name ?? "-"); PostMessageW(h, alt ? 0x104 : 0x100, (IntPtr)v, (IntPtr)l); PostMessageW(h, alt ? 0x105 : 0x101, (IntPtr)v, (IntPtr)(l | 0xC0000000L)); var t = new Timer { Interval = 60 }; t.Tick += (a, e) => { t.Dispose(); Hold(""); }; t.Start();
        }
        public static void Write(string file)
        {
            var d = new SortedDictionary<string, object>(); var m = MainForm.Cur; if (m != null)
            {
                var all = All(m).ToList(); d["page"] = m.Page; d["mode"] = Modes.Now.Id; d["pages"] = m.PageCount; d["controls"] = all.Count; foreach (var n in new[] { typeof(Rail), typeof(Fm), typeof(Pane), typeof(FolderTree), typeof(PreviewBox), typeof(Find.SearchView), typeof(Find.ResultGrid), typeof(ModeBar), typeof(NowKit.UI.TNav) }) { d["n." + n.Name] = all.Count(c => n.IsInstanceOfType(c)); d["v." + n.Name] = all.Count(c => n.IsInstanceOfType(c) && c.Visible); }
            }
            d["x.live"] = ExStore.Live.Count; d["forms"] = Application.OpenForms.Count; foreach (var (t, n) in new[] { (typeof(Ops), "Touched"), (typeof(OpLog), "Changed"), (typeof(UndoLog), "Changed"), (typeof(Icons), "Ready"), (typeof(Jobs), "Changed"), (typeof(Updater), "StateChanged") }) d["e." + t.Name + "." + n] = Subs(t, n); var h = Find.Hub.I; if (h != null) foreach (var n in new[] { "Changed", "StateChanged" }) d["e.Hub." + n] = (h.GetType().GetField(n, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(h) as Delegate)?.GetInvocationList().Length ?? 0;
            d["lag"] = Lag.Take(); d["gc"] = GC.CollectionCount(0) + "/" + GC.CollectionCount(1) + "/" + GC.CollectionCount(2); d["loaded"] = Find.Hub.I?.Loaded == true ? 1 : 0; d["clocks"] = Find.Clock.Running; d["frames"] = Find.Clock.Frames; lock (Find.Clock.Log) { d["ticks"] = string.Join(" ", Find.Clock.Log.Select(x => (x.at * 1000).ToString("0.0") + ":" + (x.took * 1000).ToString("0.0"))); Find.Clock.Log.Clear(); }
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); d["heap"] = GC.GetTotalMemory(true); File.WriteAllText(file + ".tmp", MiniJson.Write(d.ToDictionary(x => x.Key, x => x.Value))); File.Delete(file); File.Move(file + ".tmp", file);
        }
    }
}
