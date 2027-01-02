// 속이는 이름: 글자 방향을 뒤집거나 확장자를 숨긴 파일 이름을 알아보고 눈에 보이게 그림 (Windows · 리눅스 함께)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NowKit;

namespace MapNow
{
    public static partial class Safe
    {
        static readonly HashSet<string> Runs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "exe", "com", "scr", "pif", "bat", "cmd", "ps1", "psm1", "vbs", "vbe", "js", "jse", "wsf", "wsh", "hta", "msi", "msp", "msix", "appx", "appinstaller", "lnk", "url", "reg", "cpl", "jar", "chm", "scf", "inf", "application", "gadget", "msc", "library-ms", "settingcontent-ms", "desktop", "sh", "run", "appimage" };
        static readonly HashSet<string> Docs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "pdf", "doc", "docx", "xls", "xlsx", "ppt", "pptx", "hwp", "hwpx", "txt", "rtf", "csv", "jpg", "jpeg", "png", "gif", "bmp", "webp", "heic", "mp3", "wav", "mp4", "mkv", "avi", "mov", "zip", "7z", "rar", "html", "htm", "eml", "xml", "json" };
        static bool Turns(char c) => c >= 0x202A && c <= 0x202E || c >= 0x2066 && c <= 0x2069 || c == 0x200E || c == 0x200F || c == 0x061C;
        static bool Hides(char c) => c == 0x200B || c == 0x2060 || c == 0xFEFF || c == 0x00AD || c == 0x115F || c == 0x1160 || c == 0x3164 || c == 0xFFA0 || c < 32;
        /// <summary>실행되는 종류의 파일인지 (연결 파일 포함)</summary>
        public static bool IsRun(string name) { int i = name.LastIndexOf('.'); return i >= 0 && Runs.Contains(name.Substring(i + 1).TrimEnd(' ', '.')); }
        /// <summary>이름이 눈을 속이면 그 까닭 (아니면 null): 글자 방향을 뒤집는 글자 · 안 보이는 글자 · 문서처럼 보이는 프로그램 · 긴 빈칸으로 밀어낸 확장자</summary>
        public static string Odd(string name)
        {
            if (string.IsNullOrEmpty(name)) return null; bool turn = false, hide = false, far = false; int sp = 0; foreach (char c in name) { if (Turns(c)) turn = true; else if (Hides(c)) hide = true; if (c == ' ' || c == 0x3000 || c == 0xA0 || c >= 0x2000 && c <= 0x200A) { if (++sp >= 8) far = true; } else sp = 0; }
            if (turn) return I18n.T("글자 방향을 뒤집는 글자가 들어 있어, 보이는 확장자가 진짜가 아닐 수 있습니다"); if (!IsRun(name)) return hide && name.Any(c => c < 32 || c == 0x200B || c == 0x2060) ? I18n.T("눈에 보이지 않는 글자가 들어 있습니다") : null;
            if (hide) return I18n.T("눈에 보이지 않는 글자가 들어 있습니다"); if (far) return I18n.T("긴 빈칸 뒤에 진짜 확장자가 숨어 있습니다"); var s = name.Substring(0, name.LastIndexOf('.')).TrimEnd(); int i = s.LastIndexOf('.'); return i > 0 && Docs.Contains(s.Substring(i + 1).Trim()) ? I18n.F("{0} 파일처럼 보이지만 실행되는 파일입니다", s.Substring(i + 1).ToUpperInvariant()) : null;
        }
        /// <summary>화면에 그릴 이름: 방향을 뒤집는 글자 · 안 보이는 글자를 눈에 보이게. 보통 이름이면 그대로(새로 만들지 않음)</summary>
        public static string Show(string name) { if (name == null) return null; for (int i = 0; i < name.Length; i++) if (name[i] < 32 || name[i] >= 0x61C && (Turns(name[i]) || name[i] == 0x200B || name[i] == 0x2060)) { var sb = new StringBuilder(name.Length + 8); foreach (char c in name) if (c < 32 || Turns(c) || c == 0x200B || c == 0x2060) sb.Append('\u25AF'); else sb.Append(c); return sb.ToString(); } return name; }
    }
}
