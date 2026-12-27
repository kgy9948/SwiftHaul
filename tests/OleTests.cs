// 다른 프로그램 노릇을 하는 작은 창 둘: 끌어 온 파일을 받아 적는 창 · 파일을 끌어 주는 창 (OLE 끌어 놓기 시험. 보이지 않는 데스크톱에서만)
//   CmdrTests --ole-target 적을파일      CmdrTests --ole-source copy|move 파일…
using System;
using System.Collections.Specialized;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace MapNow
{
    static partial class Tests
    {
        [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint t); [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId(); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetUserObjectInformationW(IntPtr h, int i, System.Text.StringBuilder b, int n, out int need);
        static bool Hidden() { var b = new System.Text.StringBuilder(200); return GetUserObjectInformationW(GetThreadDesktop(GetCurrentThreadId()), 2, b, 400, out _) && b.ToString().StartsWith("swifttest"); }
        static int Ole(string[] a)
        {
            if (!Hidden()) { Console.WriteLine("보이지 않는 데스크톱에서만"); return 2; } var f = new Form { Text = a[0], Size = new Size(320, 240), StartPosition = FormStartPosition.Manual, Location = new Point(20, 20), ShowInTaskbar = false }; if (a[0] == "--ole-target")
            {
                f.AllowDrop = true; f.DragOver += (s, e) => e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; f.DragDrop += (s, e) => File.WriteAllText(a[1], string.Join("\n", (string[])e.Data.GetData(DataFormats.FileDrop)) + "\n" + e.AllowedEffect);
            }
            else
            {
                // 끄는 쪽: 언제 놓을지는 놓기 시작한 뒤의 시간으로 정함 (QueryContinueDrag = IDropSource)
                f.MouseDown += (s, e) => { var c = new StringCollection(); c.AddRange(a.Skip(2).ToArray()); var d = new DataObject(); d.SetFileDropList(c); var sw = System.Diagnostics.Stopwatch.StartNew(); QueryContinueDragEventHandler q = (x, y) => { y.Action = sw.ElapsedMilliseconds > 1500 ? DragAction.Drop : DragAction.Continue; }; f.QueryContinueDrag += q; var r = f.DoDragDrop(d, DragDropEffects.Copy | DragDropEffects.Move); f.QueryContinueDrag -= q; f.Text = "done " + r; };
            }
            Application.Run(f); return 0;
        }
    }
}
