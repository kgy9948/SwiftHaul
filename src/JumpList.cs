// 작업 표시줄 아이콘을 오른쪽 클릭하면 나오는 목록: 고정한 폴더 · 최근 폴더 · 새 창 · 네 부분. 폴더는 SwiftExplorer 의 새 탭으로 열림
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using NowKit;

namespace MapNow
{
    static class JumpList
    {
        public sealed class Item { public string Title, Args, Tip, Icon = Folder; public int IconAt = -3; } const string Folder = @"%SystemRoot%\System32\imageres.dll";
        /// <summary>끄면 목록을 지움 (켜진 것이 기본)</summary>
        public static bool On { get => Kit.GetBool("jump.on", true); set { Kit.Set("jump.on", value); Soon(); } }
        static string Go(string loc) => Modes.Explorer.Arg + " \"" + loc + (loc.EndsWith("\\") ? "\\" : "") + "\"";   // 끝의 역빗금은 둘로 (따옴표가 먹히지 않게)
        static Item Of(string name, string loc) => new Item { Title = name, Args = Go(loc), Tip = loc };
        /// <summary>보일 것들: 고정 (즐겨찾기 · 탐색기의 고정) · 최근 (고정에 없는 것) · 할 일. 폴더는 이 PC 의 것만</summary>
        public static (List<Item> pins, List<Item> recent, List<Item> tasks) Data()
        {
            bool L(string p) => Vfs.KindOf(p) == Place.Local && p.IndexOf('"') < 0; var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); bool New(string p) => seen.Add(p.TrimEnd('\\'));
            var pins = Favs.All.Select(Favs.Parse).Concat(WinLists.Pins).Where(p => L(p.Item2) && New(p.Item2)).Take(8).Select(p => Of(p.Item1, p.Item2)).ToList(); var rec = (Kit.Get("fm.recent", "") ?? "").Split('\n').Where(p => p.Length > 0 && L(p) && New(p)).Take(8).Select(p => Of(Vfs.Title(p), p)).ToList();
            var tasks = new List<Item> { new Item { Title = I18n.T("새 창"), Args = Modes.Explorer.Arg + " --new", Tip = Modes.Fill("{E} 새 창"), Icon = null, IconAt = 0 } }; tasks.AddRange(Modes.All.Select(m => new Item { Title = m.Name, Args = m.Arg, Tip = I18n.T(m.Line), Icon = Modes.IconFile(m), IconAt = 0 })); return (pins, rec, tasks);
        }

        // ── Windows 에 넣기 ──
        [ComImport, Guid("6332DEBF-87B5-4670-90C0-5E57B408A49E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IList_ { [PreserveSig] int SetAppID([MarshalAs(UnmanagedType.LPWStr)] string id); [PreserveSig] int BeginList(out uint slots, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IArray gone); [PreserveSig] int AppendCategory([MarshalAs(UnmanagedType.LPWStr)] string name, IArray l); [PreserveSig] int AppendKnownCategory(int c); [PreserveSig] int AddUserTasks(IArray l); [PreserveSig] int CommitList(); [PreserveSig] int GetRemoved(ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IArray l); [PreserveSig] int DeleteList([MarshalAs(UnmanagedType.LPWStr)] string id); [PreserveSig] int AbortList(); }
        [ComImport, Guid("92CA9DCD-5622-4BBA-A805-5E9F541BD8C9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IArray { [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
        [ComImport, Guid("5632B1A4-E38A-400A-928A-D4CD63230295"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IColl { [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int AddObject([MarshalAs(UnmanagedType.IUnknown)] object o); }
        static object New(string clsid) => Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(clsid)));
        /// <summary>목록 하나를 넣음. commit = false 면 만들어 보기만 하고 버림 (시험용 — 아무것도 남지 않음). 돌려주는 값 = 넣은 묶음 수</summary>
        internal static int Put(string appId, bool commit)
        {
            var d = Data(); var l = (IList_)New("77F10CF0-3DB5-4966-B520-B7C54FD35ED6"); int n = 0; try
            {
                if (appId != null) Marshal.ThrowExceptionForHR(l.SetAppID(appId)); var ia = typeof(IArray).GUID; Marshal.ThrowExceptionForHR(l.BeginList(out _, ref ia, out var gone)); var no = Gone(gone);
                void Cat(string name, List<Item> items) { items = items.Where(x => !no.Contains(x.Args)).ToList(); if (items.Count == 0) return; if (l.AppendCategory(I18n.T(name), Arr(items)) >= 0) n++; /* '최근 항목 보이기' 를 꺼 둔 PC 에서는 거절됨: 할 일만 */ }
                Cat("고정한 폴더", d.pins); Cat("최근 폴더", d.recent); if (l.AddUserTasks(Arr(d.tasks)) >= 0) n++; if (commit) Marshal.ThrowExceptionForHR(l.CommitList()); else l.AbortList();
            }
            finally { Marshal.ReleaseComObject(l); } return n;
        }
        static IArray Arr(List<Item> l) { var c = (IColl)New("2D3468C1-36A7-43B6-AC24-D3F02FD9607A"); foreach (var x in l) c.AddObject(Link(x)); return (IArray)c; }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface ILink
        {
            void GetPath(IntPtr f, int cch, IntPtr pfd, int flags); void GetIDList(out IntPtr p); void SetIDList(IntPtr p); void GetDescription(IntPtr s, int cch); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s); void GetWorkingDirectory(IntPtr s, int cch); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s, int cch); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s); void GetHotkey(out short h); void SetHotkey(short h); void GetShowCmd(out int c); void SetShowCmd(int c); void GetIconLocation(IntPtr s, int cch, out int i); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i); void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, int r); void Resolve(IntPtr h, int f); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
        }
        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IStore { [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i, out PKEY k); [PreserveSig] int GetValue(ref PKEY k, out PV v); [PreserveSig] int SetValue(ref PKEY k, ref PV v); [PreserveSig] int Commit(); }
        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct PKEY { public Guid F; public int Id; } [StructLayout(LayoutKind.Sequential)] struct PV { public short vt, a, b, c; public IntPtr p, q; }
        /// <summary>보이는 이름은 바로 가기의 '제목' 속성</summary>
        static object Link(Item x)
        {
            var o = New("00021401-0000-0000-C000-000000000046"); var l = (ILink)o; l.SetPath(Kit.ExePath); l.SetArguments(x.Args); l.SetDescription(x.Tip.Length > 250 ? x.Tip.Substring(0, 250) : x.Tip); l.SetIconLocation(x.Icon ?? Kit.ExePath, x.IconAt);
            var s = (IStore)o; var k = new PKEY { F = new Guid("F29F85E0-4FF9-1068-AB91-08002B27B3D9"), Id = 2 }; var v = new PV { vt = 31, p = Marshal.StringToCoTaskMemUni(x.Title) }; try { Marshal.ThrowExceptionForHR(s.SetValue(ref k, ref v)); Marshal.ThrowExceptionForHR(s.Commit()); } finally { Marshal.FreeCoTaskMem(v.p); } return o;
        }
        /// <summary>사용자가 목록에서 뺀 것 (다시 넣으면 Windows 가 묶음째 거절함)</summary>
        static HashSet<string> Gone(IArray a) { var r = new HashSet<string>(StringComparer.OrdinalIgnoreCase); if (a == null) return r; a.GetCount(out uint n); var g = new Guid("00000000-0000-0000-C000-000000000046"); for (uint i = 0; i < n; i++) if (a.GetAt(i, ref g, out var o) >= 0) { if (o is ILink l) { var s = new System.Text.StringBuilder(2048); l.GetArguments(s, s.Capacity); r.Add(s.ToString()); } } return r; }

        static System.Windows.Forms.Timer _t; static string _last;
        /// <summary>즐겨찾기 · 최근 폴더가 바뀜: 조금 뒤에 한 번</summary>
        public static void Soon() { if (App.Test.Length > 0 || DevShot.On || !System.Windows.Forms.Application.MessageLoop) return; if (_t == null) { _t = new System.Windows.Forms.Timer { Interval = 4000 }; _t.Tick += (s, e) => { _t.Stop(); Now_(); }; } _t.Stop(); _t.Start(); }
        static IEnumerable<string> Ids() { yield return null; if (Modes.Shortcuts) foreach (var m in Modes.All) yield return m.Aumid; }
        static void Now_()
        {
            if (App.Test.Length > 0) return; if (!On) { if (_last != "") { _last = ""; System.Threading.Tasks.Task.Run(() => Remove()); } return; } var (p, r, t) = Data(); var sig = string.Join("\n", p.Concat(r).Concat(t).Select(x => x.Title + "|" + x.Args)) + Modes.Shortcuts; if (sig == _last) return; _last = sig;
            System.Threading.Tasks.Task.Run(() => { try { Vfs.Sta(() => { foreach (var id in Ids()) Put(id, true); return 0; }); } catch (Exception ex) { Kit.Log("작업 표시줄 목록: " + ex.Message); } });
        }
        /// <summary>끌 때 · 앱을 지울 때</summary>
        public static void Remove() { if (App.Test.Length > 0) return; try { Vfs.Sta(() => { var l = (IList_)New("77F10CF0-3DB5-4966-B520-B7C54FD35ED6"); l.DeleteList(null); foreach (var m in Modes.All) l.DeleteList(m.Aumid); Marshal.ReleaseComObject(l); return 0; }); } catch (Exception ex) { Kit.Log("작업 표시줄 목록: " + ex.Message); } }
    }
}
