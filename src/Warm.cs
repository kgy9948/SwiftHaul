// 단축키를 처음 눌러도 바로 뜨게: 켜진 뒤 조용할 때 창을 미리 만들어 두고(보이지 않게 · 포커스 없이 · 낮은 우선순위), 오래 쉬거나 절전에서 깨어나면 쓸 것만 다시 만져 둠
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MapNow.Find;
using Microsoft.Win32;
using NowKit;
using NowKit.UI;

namespace MapNow
{
    static class Warm
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
        /// <summary>창을 만들어 그리되 화면에는 나오지 않게. 가릴 수 없으면 false (그때는 띄우지 않음)</summary>
        public static bool Cloak(IntPtr h, bool on) { try { int v = on ? 1 : 0; return DwmSetWindowAttribute(h, 13, ref v, 4) == 0; } catch (DllNotFoundException) { return false; } }

        /// <summary>첫 글꼴을 만들 때 Windows 가 설치된 글꼴을 모두 읽음(수백 개면 0.2초): 켜지자마자 뒤에서 시작</summary>
        public static void Fonts() { new Thread(() => { try { using (new Font("Segoe UI", 9f)) { } } catch (Exception) { } }) { IsBackground = true, Name = "fonts" }.Start(); }
        /// <summary>띄우는 동안 포커스를 받지 못하게: WinForms 는 창이 보이면 첫 칸에 포커스를 주는데, 막힌 창에는 Windows 가 주지 않음 (모습은 그대로)</summary>
        [DllImport("user32.dll")] public static extern bool EnableWindow(IntPtr h, bool on);
        static readonly HashSet<Type> _done = new HashSet<Type>();
        /// <summary>처음 부를 때 드는 번역(JIT)을 뒤에서 미리</summary>
        public static void Jit(params Type[] l)
        {
            const BindingFlags B = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly; foreach (var t in l)
            {
                lock (_done) if (!_done.Add(t)) continue; if (t.IsGenericTypeDefinition || t.IsInterface) continue; foreach (var m in t.GetMethods(B).Cast<MethodBase>().Concat(t.GetConstructors(B))) if (!m.IsAbstract && !m.IsGenericMethodDefinition && m.GetMethodBody() != null) try { RuntimeHelpers.PrepareMethod(m.MethodHandle); } catch (Exception) { } Jit(t.GetNestedTypes(B));
            }
        }
        static Type[] Named(params string[] n) { var s = new HashSet<string>(n); return typeof(Warm).Assembly.GetTypes().Where(t => t.DeclaringType == null && s.Contains(t.Name)).ToArray(); }
        /// <summary>큰 찾기 창의 뼈대만 (모두 하면 메모리가 9 MB 늘어남)</summary>
        public static void JitWindow() => Jit(Named("SearchView", "SearchWindow", "ResultGrid", "ThemedForm"));

        /// <summary>배터리로 도는지 · 절약 중인지</summary>
        public static bool Battery => SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;
    }

    /// <summary>막대를 아직 만드는 중일 때 바로 뜨는 빈 막대: 친 글자가 뒤의 프로그램으로 가지 않게 포커스를 먼저 받음 (글자는 줄을 서 있다가 진짜 막대로 감)</summary>
    sealed class Placeholder : Form
    {
        public Placeholder(Rectangle r, string say) { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; BackColor = NowKit.UI.T.Cur.Surface; Bounds = r; _s = say; } readonly string _s;
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ClassStyle |= 0x20000; c.ExStyle |= 0x80; return c; } }
        protected override void OnPaint(PaintEventArgs e) { var t = NowKit.UI.T.Cur; TextRenderer.DrawText(e.Graphics, _s, t.Font, ClientRectangle, t.SubText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); using (var p = new Pen(t.Border)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1); }
    }

    public sealed partial class Host
    {
        System.Windows.Forms.Timer _ready; PowerModeChangedEventHandler _power; SessionSwitchEventHandler _session; DateTime _touched = DateTime.UtcNow; int _touching; bool _warming;
        /// <summary>조금 뒤 조용히 준비 (켜진 뒤 · 단축키를 정한 뒤 · 테마나 모양을 바꾼 뒤)</summary>
        void WarmSoon(int ms = 1500)
        {
            if (Hotkey.Key.Length == 0 || _exit) return; if (_ready == null) { _ready = new System.Windows.Forms.Timer(); _ready.Tick += (s, e) => WarmTick(); _power = (s, e) => { if (e.Mode == PowerModes.Resume) Post(() => Touch(3000)); }; _session = (s, e) => { if (e.Reason == SessionSwitchReason.SessionUnlock) Post(() => Touch(0)); }; if (App.Test.Length == 0) { SystemEvents.PowerModeChanged += _power; SystemEvents.SessionSwitch += _session; } } _ready.Stop(); _ready.Interval = ms; _ready.Start();
        }
        void WarmStop() { _ready?.Dispose(); _ready = null; if (_power != null) { SystemEvents.PowerModeChanged -= _power; SystemEvents.SessionSwitch -= _session; _power = null; } }
        bool BarReady => _bar != null && !_bar.IsDisposed && _bar.B == Looks.B; bool WinReady => _win != null && !_win.IsDisposed;
        static void Low(Action a) { var t = Thread.CurrentThread; var p = t.Priority; try { t.Priority = ThreadPriority.BelowNormal; a(); } catch (Exception ex) { Kit.Log("미리 준비: " + ex.Message); } finally { t.Priority = p; } }

        /// <summary>한 번에 한 가지씩: 창 만들기 → 가린 채 그려 보기 → 첫 찾기(뒤에서). 그 뒤로는 가끔 만져만 둠</summary>
        void WarmTick()
        {
            _ready.Stop(); if (_exit || Hotkey.Key.Length == 0) return; if (_warming) { WarmSoon(1000); return; } bool bar = Hotkey.Form_ == "bar"; if (bar ? BarReady : WinReady) { Touch(0); return; }
            // 전체 화면 게임 중에는 아무것도 하지 않음
            if (_gameOff || FullScreen(GetForegroundWindow())) { WarmSoon(60000); return; }
            _warming = true; void Make_() => Post(() =>
            {
                _warming = false; if (_exit || (bar ? BarReady : WinReady)) return; Low(() => { if (bar) { _bar?.Dispose(); _bar = new QuickBar(this); } else Window_(null); }); Lag.M("premade");
                Post(() => { Low(() => { if (bar) { if (BarReady && !_bar.Visible) _bar.Prepare(); } else if (WinReady && !_win.Visible) _win.Prepare(); }); Lag.M("prepared"); _touched = default(DateTime); Touch(0); });
            });
            if (bar) Make_(); else JitWin(Make_);
        }
        bool _jit; /// <summary>큰 창의 코드를 뒤에서 미리 번역 (한 번만). 막대를 처음 쓸 때, 또는 단축키가 창을 띄울 때</summary>
        internal void JitWin(Action then = null) { if (_jit) { then?.Invoke(); return; } _jit = true; new Thread(() => { try { Warm.JitWindow(); } catch (Exception ex) { Kit.Log("미리 번역: " + ex.Message); } then?.Invoke(); }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "warm" }.Start(); }
        /// <summary>오래 쉬면 Windows 가 디스크로 내보내는 것들(색인 · 그리는 코드 · 글꼴)을 한 번 만져 둠. 켜진 뒤 한 번, 절전 · 잠금에서 돌아왔을 때, 그리고 10분(배터리 30분)에 한 번</summary>
        void Touch(int ms)
        {
            if (_exit || _ready == null) return; if (ms > 0) { WarmSoon(ms); return; } int every = Warm.Battery ? 30 : 10; if (DateTime.UtcNow - _touched > TimeSpan.FromSeconds(20) && !_gameOff && Interlocked.Exchange(ref _touching, 1) == 0)
            {
                _touched = DateTime.UtcNow; if (BarReady && !_bar.Visible) _bar.Ghost(); var th = new Thread(() => { var sw = Stopwatch.StartNew(); bool first = Programs.All == null; try { if (first) Programs.Load(null); var h = Hub.I; for (int i = 0; i < 600 && h != null && !h.Loaded && !_exit; i++) Thread.Sleep(100); if (h != null && h.Loaded && !_exit) { QuickBar.Best(h.X, "a", CancellationToken.None); if (_bar?.Visible != true && _win?.Visible != true && Main?.Visible != true) MapNow.Find.Search.Forget(); } } catch (Exception ex) { Kit.Log("미리 찾기: " + ex.GetType().Name + " " + ex.Message); } finally { _touching = 0; Lag.M("touched"); if (first) Post(() => { if (_bar?.Visible != true && _win?.Visible != true && Main?.Visible != true) Trim(); }); } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "touch" }; th.Start();
            }
            WarmSoon(every * 60000);
        }
    }
}
