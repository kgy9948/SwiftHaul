// 네 모드의 이름과 켤 때 들어갈 화면 (정한 적이 없으면 마지막에 쓴 것)
using NowKit;

namespace MapNow
{
    /// <summary>네 모드의 이름은 여기 한 곳에만</summary>
    static class Modes { public const string Search = "SwiftSearch", MV = "SwiftMV", Command = "SwiftCommand", Explorer = "SwiftExplorer"; public static string Start { get => Kit.Get("mode.start", "last"); set => Kit.Set("mode.start", value); } public static bool LineUp { get => Kit.Get("find.look", "A") == "B"; set => Kit.Set("find.look", value ? "B" : "A"); } }
}
