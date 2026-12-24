#pragma warning disable CS0618
#if !NR_RELEASE
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class DevInspect
    {
        private static void AddGround443Steps()
        {
            MCheck("gr443", "卡特尔散货点：第一次进的每间对局房地上多 3 件小垃圾（名单内的），去另一间再回来不重撒；鼠患不撒", () =>
            {
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                TargetBoard.DevTonight.Clear();
                TargetBoard.DevTonight[Sites.CartelId] = TonightKind.None;
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.CartelId), new string[0]);
                if (!RunSession.DevGo(Sites.CartelId)) return "不对：出发不了";
                List<RouteNode> rooms = Tonight.Order(RunSession.DevRoute).Where(n => n.Layout != null && n.Kind != RoomKind.Rest).ToList();
                if (rooms.Count < 2) return "不对：对局房不到两间（" + rooms.Count + "）";
                if (!GrEnter(rooms[0])) return "不对：" + _why;
                int a = GrGround().Count(it => Abilities.JunkIds.Contains(it.identifier));
                int laidA = RunSession.DevJunkLaid.Count;
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                if (!GrEnter(rooms[1])) return "不对：" + _why;
                int b = GrGround().Count(it => Abilities.JunkIds.Contains(it.identifier));
                bool ok = laidA == RunSession.DevCartelJunk && a >= RunSession.DevCartelJunk && b >= RunSession.DevCartelJunk && b <= RunSession.DevCartelJunk + 1;
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                return (ok ? "对" : "不对") + "：第一间地上小垃圾 " + a + " 件（撒了 " + laidA + "），第二间 " + b + " 件（应为 " + RunSession.DevCartelJunk + "）";
            });
        }
    }
}
#endif
