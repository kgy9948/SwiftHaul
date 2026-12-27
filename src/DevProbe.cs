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
            if (what == 6) { host.Exit(); return; } var f = Path.Combine(Path.GetDirectoryName(Kit.ExePath), "cmd.txt"); if (!File.Exists(f)) return; var c = File.ReadAllText(f).Trim(); var x = ExStore.Live.FirstOrDefault(l => l.Host.Handle == win) ?? ExStore.Live.FirstOrDefault(); try { if (x == null) return; if (c.StartsWith("go:")) x.F.Act.GoText(c.Substring(3)); else if (c.StartsWith("sel:")) x.F.Act.Grid.GoTo(c.Substring(4)); else if (c.StartsWith("pick:")) foreach (var i in c.Substring(5).Split(',').Select(int.Parse)) x.W.Tabs[i].Picked = true; else x.F.Run(c); } finally { File.Delete(f); }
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
