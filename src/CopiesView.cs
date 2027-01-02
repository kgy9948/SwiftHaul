// 여러 개로 붙여넣기 · 복사본 여러 개 만들기: 개수 · 이름 모양 · 폴더 하나씩을 고르고, 생길 이름을 미리 봄
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MapNow.Ren;
using NowKit;
using NowKit.UI;

namespace MapNow
{
    sealed class CopiesForm : ToolForm
    {
        readonly List<string> _src; readonly TNumber _n, _start; readonly TCombo _form; readonly TInput _own, _folder, _to; readonly TSegment _each; readonly TList _l; readonly TButton _go; readonly Control _rowOwn, _rowDir; List<(string src, string dst)> _plan; long _size = -1, _files; readonly System.Windows.Forms.Timer _t = new System.Windows.Forms.Timer { Interval = 120 }; readonly CancellationTokenSource _ct = new CancellationTokenSource(); Func<string, HashSet<string>> _there = Runner.There();
        public static void Open(Fm f, List<string> src, string to) { var far = src.FirstOrDefault(p => Vfs.KindOf(p) != Place.Local); if (far != null) throw new IOException(I18n.T("휴대폰 · 서버 · 압축 파일 안의 것은 먼저 이 PC 로 복사한 뒤에 여러 개로 만들 수 있습니다.")); src = src.Where(Native.Exists).ToList(); if (src.Count == 0) throw new IOException(I18n.T("그 파일들이 이제 없습니다.")); new CopiesForm(f, src, to).Show(f.Host); }
        CopiesForm(Fm f, List<string> src, string to) : base(f, "여러 개로 붙여넣기", 720, 560)
        {
            _src = src; var t = T.Cur; var what = L.Text(src.Count == 1 ? Path.GetFileName(src[0].TrimEnd('\\')) : I18n.F("{0} 외 {1}개", Path.GetFileName(src[0].TrimEnd('\\')), src.Count - 1)); what.Tag = "raw"; what.Font = t.Bold; what.UseMnemonic = false; what.Margin = new Padding(0, 0, 0, T.Dpi(6)); Top_.Controls.Add(what);
            _n = new TNumber(1, Copies.Max, 80) { Value = Math.Max(1, Math.Min(Copies.Max, (int)Kit.GetNum("many.n", 3))) }; _each = new TSegment("이 폴더에", "폴더 하나씩에") { SelectedIndex = Kit.GetBool("many.each", false) ? 1 : 0 }; Row(Lb("몇 개"), _n, _each); _form = new TCombo(220, Copies.Forms.Select(x => (object)I18n.T(x.say)).Concat(new object[] { I18n.T("직접 적기") }).ToArray()); string was = Kit.Get("many.form", Copies.Forms[0].pat); int k = Array.FindIndex(Copies.Forms, x => x.pat == was); _form.SelectedIndex = k < 0 ? Copies.Forms.Length : k; _start = new TNumber(0, 999999, 84) { Value = 1 }; Row(Lb("이름"), _form, Lb("번호 시작"), _start);
            _own = new TInput(300); _own.Text = k < 0 ? was : "[N]_[C:2]"; var ins = new TButton("넣기 ▾"); ins.Click += (s, e) => { var m = new ContextMenuStrip { Renderer = new TMenuRenderer() }; foreach (var (w, say) in Kinds.Words.Where(x => "[N][C][C:3][P][T][Y]-[M]-[D]".Contains(x.key))) { var ww = w; m.Items.Add(w + "   " + I18n.T(say), null, (a, b) => { int p = _own.Box.SelectionStart; _own.Text = _own.Text.Insert(p, ww); _own.Box.Focus(); _own.Box.SelectionStart = p + ww.Length; }); } m.Show(ins, 0, ins.Height); }; _rowOwn = L.Row(Lb("직접"), _own, ins); _rowOwn.Margin = new Padding(0, 0, 0, T.Dpi(6)); Top_.Controls.Add(_rowOwn); _folder = new TInput(300); _folder.Text = Kit.Get("many.folder", "[N] ([C])"); _rowDir = L.Row(Lb("폴더 이름"), _folder); _rowDir.Margin = new Padding(0, 0, 0, T.Dpi(6)); Top_.Controls.Add(_rowDir);
            _to = new TInput(420); _to.Text = to; var br = new TButton("폴더 고르기…", BtnKind.Normal, "\uE8B7"); br.Click += (s, e) => { var p = FolderPicker.Pick(this, "넣을 폴더", _to.Text); if (p != null) _to.Text = p; }; Row(Lb("넣을 곳"), _to, br); _l = new TList { Dock = DockStyle.Fill, Sortable = false, MultiSelect = false }; _l.SetRowHeight(26); _l.Col("생길 이름", 430).Col("원본", 230); Mid.Controls.Add(_l); Btn("취소", BtnKind.Normal, Close); _go = Btn("만들기", BtnKind.Primary, Go);
            _t.Tick += (s, e) => { _t.Stop(); Pre(); }; EventHandler ch = (s, e) => { _t.Stop(); _t.Start(); }; _n.ValueChanged += ch; _start.ValueChanged += ch; _own.Box.TextChanged += ch; _folder.Box.TextChanged += ch; _to.Box.TextChanged += ch; _form.SelectedIndexChanged += (s, e) => { Shape(); Pre(); }; _each.SelectedIndexChanged += (s, e) => { Shape(); Pre(); }; Shape(); KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter && !(ActiveControl is TButton) && _go.Enabled) { e.SuppressKeyPress = e.Handled = true; Try(Go); } }; foreach (var b in new[] { _n.Box, _start.Box, _own.Box, _folder.Box, _to.Box }) b.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = e.Handled = true; Pre(); if (_go.Enabled) Try(Go); } };
            Shown += (s, e) => { Pre(); _n.Box.Focus(); _n.Box.SelectAll(); }; Disposed += (s, e) => { _t.Dispose(); _ct.Cancel(); }; Task.Run(() => { try { long z = 0, c = 0; void Walk(string p) { _ct.Token.ThrowIfCancellationRequested(); if (!Native.IsDir(p)) { if (Native.Stat(p, out var a)) { z += ((long)a.SizeHigh << 32) | a.SizeLow; c++; } return; } foreach (var d in Native.List(p)) { string q = p.TrimEnd('\\') + "\\" + d.Name; if ((d.Attr & Native.A_DIR) != 0) { if (!Native.IsLink(d)) Walk(q); } else { z += ((long)d.SizeHigh << 32) | d.SizeLow; c++; } } } foreach (var p in _src) Walk(p); Ui(() => { _size = z; _files = c; Say(); }); } catch (OperationCanceledException) { } catch (IOException) { } });
        }
        void Shape() { bool each = _each.SelectedIndex == 1; _rowDir.Visible = each; _form.Enabled = !each; _rowOwn.Visible = !each && _form.SelectedIndex == Copies.Forms.Length; }
        string Pat => _form.SelectedIndex >= 0 && _form.SelectedIndex < Copies.Forms.Length ? Copies.Forms[_form.SelectedIndex].pat : _own.Text; string To => _to.Text.Trim().Trim('"');
        void Pre()
        {
            _plan = null; try { if (!Path.IsPathRooted(To)) throw new IOException(I18n.T("넣을 폴더를 처음부터 끝까지 적어 주세요 (예: D:\\사진).")); _plan = Copies.Plan(_src, To, new CopySpec { Count = (int)_n.Value, Name = Pat, Start = (int)_start.Value, Each = _each.SelectedIndex == 1, Folder = _folder.Text }, _there); } catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is NotSupportedException) { _go.Enabled = false; _l.SetRows(new TRow[0]); Info.Text = ex.Message; Info.ForeColor = T.Cur.Danger; return; }
            Info.ForeColor = T.Cur.SubText; string root = To.TrimEnd('\\') + "\\"; _l.SetRows(_plan.Take(2000).Select(p => new TRow(null, p.dst.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? p.dst.Substring(root.Length) : p.dst, Path.GetFileName(p.src)) { Fore = T.Cur.Text })); _go.Enabled = true; Say();
        }
        void Say() { if (_plan == null) return; long free = Native.FreeSpace(To); int n = (int)_n.Value; var s = I18n.F("{0}개를 만듭니다", _plan.Count.ToString("N0")); if (_size >= 0) { s += " · " + Kit.Size((double)_size * n); if (free >= 0 && (double)_size * n > free) { Info.ForeColor = T.Cur.Danger; s += " · " + I18n.F("자리가 모자랍니다 ({0} 남음)", Kit.Size(free)); } else if (free >= 0) s += " · " + I18n.F("{0} 남음", Kit.Size(free)); } Info.Text = s; }
        void Go()
        {
            if (_plan == null) return; _there = Runner.There(); Pre(); if (_plan == null) return; Kit.Set("many.n", (int)_n.Value); Kit.Set("many.each", _each.SelectedIndex == 1); Kit.Set("many.form", Pat); Kit.Set("many.folder", _folder.Text); if (!Native.IsDir(To)) { if (!Dialogs.Confirm(this, I18n.F("폴더가 없습니다. 만들까요?\n\n{0}", To), "만들기")) return; Directory.CreateDirectory(To); } Ops.CopyAt(_plan, To); Close();
        }
    }
}
