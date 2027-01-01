// 남의 이름(휴대폰 · 서버 · 압축)이 명령 줄에서 이름 하나로만 남는지: 진짜 cmd.exe 와 프로그램이 받은 인자로 봄 (네트워크 · 설정은 건드리지 않음)
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NowKit;
namespace MapNow
{
    static partial class Tests
    {
        static string Exe_ => System.Reflection.Assembly.GetExecutingAssembly().Location;
        static string[] Got(string file, string args)
        {
            string o = Path.Combine(R, "argv.txt"); File.Delete(o);
            using (var p = Process.Start(new ProcessStartInfo(file, args.Replace("{OUT}", o)) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = R, RedirectStandardOutput = true, RedirectStandardError = true })) { p.OutputDataReceived += (s, e) => { }; p.BeginOutputReadLine(); p.BeginErrorReadLine(); if (!p.WaitForExit(20000)) { p.Kill(); return new[] { "(hang)" }; } }
            return File.Exists(o) ? File.ReadAllText(o).Split('\u0001') : new[] { "(none)" };
        }
        static string C(string line) => CmdText.Line(line).Replace("/k", "/c");
        static void T_CmdText()
        {
            Directory.CreateDirectory(R); string me = "\"" + Exe_ + "\" --argv {OUT} ", trap = Path.Combine(R, "PWNED");
            Got("cmd.exe", C("echo " + "a&echo x>PWNED&")); Eq("the trap works", File.Exists(trap), true); File.Delete(trap);
            var names = new[] { "a.txt", "a b.txt", "a&echo x>PWNED&.txt", "a&echo x>PWNED", "x|echo x>PWNED", "a^b.txt", "100%.txt", "a%20b%20c.txt", "%PATH%.txt", "%CMDCMDLINE%&echo x>PWNED&", "%CMDCMDLINE:~-1%&echo x>PWNED&", "%CMDCMDLINE:~-1%", "(1).txt", "a!b!.txt", "한글 & 이름.txt", "C:\\x y\\", "C:\\x&y\\", "a;b,c=d.txt", "it's.txt", "-x", "a  b", "d\\%PATH%", "d\\\\%x%&y", "%" };
            foreach (var n in names)
            {
                var g = Got("cmd.exe", C(me + CmdText.Arg(n, true) + " end")); Eq("cmd " + n, string.Join("|", g), n + "|end");
                g = Got("cmd.exe", C(me + "x " + CmdText.Arg(n, true))); Eq("cmd last " + n, string.Join("|", g), "x|" + n);
                if (!n.EndsWith("\\")) { g = Got("cmd.exe", C(me + "\"<" + CmdText.Part(n, true, "\"<") + ">\" end")); Eq("cmd part " + n, string.Join("|", g), "<" + n + ">|end"); Got("cmd.exe", C("echo " + CmdText.Part(n, true, "echo ")));
                    foreach (var b in new[] { "\"C:\\d 1\\", "C:\\d\\" }) { bool q = b[0] == '"'; if (!q && n.Contains(" ") && n.IndexOfAny("&%|^".ToCharArray()) < 0) continue; g = Got("cmd.exe", C(me + b + CmdText.Part(n, true, b) + (q ? "\"" : "") + " end")); Eq("cmd path " + b + n, string.Join("|", g), b.Trim('"') + n + "|end"); } }
                g = Got(Exe_, "--argv {OUT} " + CmdText.Arg(n, false) + " end"); Eq("exe " + n, string.Join("|", g), n + "|end");
                Eq("nothing ran " + n, File.Exists(trap), false); File.Delete(trap);
            }
            foreach (var n in new[] { "x\\\\\" --evil \"y", "x\" --evil", "a\\\\", "\\\"", "a\nb c" })
            {
                var g = Got(Exe_, "--argv {OUT} " + CmdText.Arg(n, false) + " end"); Eq("exe hostile", string.Join("|", g), n + "|end");
                if (n != "a\\\\") foreach (bool part in new[] { false, true }) { bool no = false; try { if (part) CmdText.Part(n, true, "\""); else CmdText.Arg(n, true); } catch (IOException) { no = true; } Eq("cmd refuses", no, true); }
            }
            // 명령 프롬프트 안의 명령도 그대로 (type · copy · cd)
            File.WriteAllText(Path.Combine(R, "50% & 20%off.txt"), "inside"); Got("cmd.exe", C("type " + CmdText.Arg("50% & 20%off.txt", true) + " > out1.txt")); Eq("type", File.ReadAllText(Path.Combine(R, "out1.txt")), "inside");
            Got("cmd.exe", C("copy " + CmdText.Arg(Path.Combine(R, "50% & 20%off.txt"), true) + " out2.txt")); Eq("copy", File.Exists(Path.Combine(R, "out2.txt")), true);
            Eq("bat", CmdText.IsCmd(@"C:\x\Run.BAT") && CmdText.IsCmd("cmd") && !CmdText.IsCmd("notepad.exe"), true);
        }
    }
}
