// 파일 이름을 명령 줄에 넣기. 이름은 휴대폰 · 서버 · 압축 파일에서 온 남의 글일 수 있으므로, 무엇이 들어 있어도 이름 하나로만 남게 함
using System;
using System.IO;
using System.Linq;
using NowKit;

namespace MapNow
{
    static class CmdText
    {
        static readonly char[] Special = { '&', '|', '<', '>', '^', '%', '(', ')', '!', ',', ';', '=', '`', '\'' };
        static Exception No(string s) => new IOException(I18n.F("이름에 따옴표나 줄바꿈이 들어 있어 명령에 넣을 수 없습니다: {0}", new string(s.Select(c => c < ' ' ? ' ' : c).ToArray())));
        /// <summary>인자 하나. cmd = 명령 프롬프트(cmd.exe · 배치 파일)가 읽을 글: 그쪽은 따옴표를 다르게 세므로 따옴표가 든 이름은 받지 않음 (Windows 파일 이름에는 있을 수 없음)</summary>
        public static string Arg(string s, bool cmd)
        {
            s = s ?? ""; string end = new string('\\', s.Length - s.TrimEnd('\\').Length);
            if (!cmd) { var q = Kit.Quote(s); return q == s && s.IndexOfAny(Special) >= 0 ? "\"" + s + end + "\"" : q; }
            if (s.Any(c => c == '"' || c < ' ')) throw No(s); if (s.Length > 0 && s.IndexOf(' ') < 0 && s.IndexOfAny(Special) < 0) return s;
            return "\"" + Percent(s) + end + "\"";
        }
        /// <summary>이름의 한 조각 ({name} · {dir} …): 따옴표는 사용자가 명령에 적은 대로 두고, 그 안에서 빠져나갈 수 있는 것만 막음. before = 명령에서 그 앞에 적힌 글 (따옴표 안인지, \ 로 끝나는지)</summary>
        public static string Part(string s, bool cmd, string before)
        {
            s = s ?? ""; if (s.Any(c => c == '"' || c < ' ') || s.EndsWith("\\")) throw No(s); if (!cmd) return s;
            bool quoted = before.Count(c => c == '"') % 2 == 1; if (s.IndexOfAny(new[] { '&', '|', '<', '>', '^', '%' }) < 0) return s;
            string more = new string('\\', before.Length - before.TrimEnd('\\').Length);   // 바로 뒤에 따옴표가 오면 앞의 \ 도 두 배
            return quoted ? (s[0] == '%' ? more : "") + Percent(s) : more + "\"" + Percent(s) + "\"";
        }
        // 따옴표 안의 % 는 cmd 가 변수로 바꿈 → 따옴표를 잠깐 닫고 ^% 로
        static string Percent(string s) => System.Text.RegularExpressions.Regex.Replace(s, @"(\\*)%", m => m.Groups[1].Value + m.Groups[1].Value + "\"^%\"");
        public static bool IsCmd(string exe) { var n = Path.GetFileName(exe ?? "").ToLowerInvariant(); return n == "cmd" || n == "cmd.exe" || n.EndsWith(".bat") || n.EndsWith(".cmd"); }
        /// <summary>한 줄을 명령 프롬프트에 그대로 (/s: 바깥 따옴표만 벗김. 없으면 줄이 따옴표로 시작할 때 안쪽 것을 벗겨 뒤의 따옴표가 모두 어긋남)</summary>
        public static string Line(string line) => "/d /s /k \"" + line + "\"";
    }
}
