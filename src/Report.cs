// 작업 결과를 파일로: 무엇을 어디로 · 몇 개 · 얼마나 걸렸는지 · 실패와 까닭 (Windows · 리눅스 함께)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NowKit;

namespace MapNow
{
    public static class Report
    {
        static string State(Job j) => I18n.T(j.State == JobState.Done ? "완료" : j.State == JobState.Canceled ? "취소됨" : j.State == JobState.Failed ? "실패 있음" : "진행 중");
        /// <summary>사람이 읽는 글</summary>
        public static string Text(Job j)
        {
            var b = new StringBuilder(); void L(string k, string v) { if (!string.IsNullOrEmpty(v)) b.Append(I18n.T(k)).Append(": ").Append(Safe.Show(v)).Append("\r\n"); } var s = j.Spec; List<FileItem> bad; List<string> notes; lock (j.Failed) bad = j.Failed.ToList(); lock (j.Notes) notes = j.Notes.ToList();
            b.Append("SwiftHaul ").Append(Kit.Version).Append(" · ").Append(I18n.T("작업 결과")).Append("\r\n\r\n"); L("할 일", s.Title ?? I18n.T(s.Op == OpKind.Move ? "이동" : "복사") + (s.Mirror ? " · " + I18n.T("미러") : "")); L("결과", State(j) + (s.Verify && j.State == JobState.Done && s.Runner == null ? " · " + I18n.T("검증 통과") : "")); foreach (var p in s.Sources.Take(1000)) L("원본", p); if (s.Sources.Count > 1000) L("원본", I18n.F("… {0}개 더", s.Sources.Count - 1000)); L("대상", s.Dest);
            L("시작", j.Started.ToString("yyyy-MM-dd HH:mm:ss")); if (j.Ended > j.Started) L("끝", j.Ended.ToString("yyyy-MM-dd HH:mm:ss")); L("걸린 시간", I18n.F("{0}초", j.Elapsed.TotalSeconds.ToString("0.0"))); L("파일", j.DoneFiles.ToString("N0") + " / " + j.TotalFiles.ToString("N0")); L("옮긴 크기", Kit.Size(j.CopiedBytes) + " (" + j.CopiedBytes.ToString("N0") + ")"); if (j.SkippedFiles > 0) L("건너뜀", j.SkippedFiles.ToString("N0")); if (j.Renamed > 0) L("이름만 바꿈", j.Renamed.ToString("N0")); L("방식", j.Plan); L("알림", j.Message);
            if (bad.Count > 0) { b.Append("\r\n").Append(I18n.F("실패 {0}개", bad.Count)).Append("\r\n"); foreach (var f in bad) b.Append("! ").Append(Safe.Show(f.Src ?? "")).Append("\r\n    ").Append(Safe.Show((f.Error ?? "").Replace('\n', ' '))).Append("\r\n"); } if (notes.Count > 0) { b.Append("\r\n").Append(I18n.T("알림")).Append("\r\n"); foreach (var n in notes) b.Append("· ").Append(Safe.Show(n.Replace('\n', ' '))).Append("\r\n"); } return b.ToString();
        }
        /// <summary>표 프로그램에서 여는 목록 (실패와 알림). 셈으로 읽힐 수 있는 이름은 앞에 ' 를 붙임</summary>
        public static string Csv(Job j)
        {
            string Q(string v) { v = Safe.Show(v ?? ""); if (v.Length > 0 && "=+-@\t".IndexOf(v[0]) >= 0) v = "'" + v; return "\"" + v.Replace("\"", "\"\"") + "\""; } var b = new StringBuilder(); void R(params string[] c) => b.Append(string.Join(",", c.Select(Q))).Append("\r\n"); R(I18n.T("상태"), I18n.T("원본"), I18n.T("대상"), I18n.T("까닭")); R(State(j), string.Join(" | ", j.Spec.Sources.Take(50)), j.Spec.Dest, I18n.F("파일 {0}개", j.DoneFiles)); lock (j.Failed) foreach (var f in j.Failed) R(I18n.T("실패"), f.Src, f.Dst, f.Error); lock (j.Notes) foreach (var n in j.Notes) R(I18n.T("알림"), "", "", n); return b.ToString();
        }
    }
}
