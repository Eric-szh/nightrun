#if !NR_RELEASE
using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class HomeReturn
    {

        internal static readonly HashSet<string> DevRefuse = new HashSet<string>(StringComparer.Ordinal);

        internal static string DevThrowAt;


        internal static int DevPendingCount { get { return _pending.Count; } }

        static partial void TryGate(string place, ref bool refuse)
        {
            if (DevThrowAt != null && DevThrowAt == RunSession.DevEndWhere + "|" + place)
            {
                string at = DevThrowAt;
                DevThrowAt = null;
                RunSession.EtLine("试|" + at + "|抛错");

                throw new InvalidOperationException("开发：试 " + at + " 时抛错（看板 1085）");
            }
            refuse = DevRefuse.Contains(place);
        }

        static partial void Noted(HomeKind kind, string place, string name)
        {
            if (!RunSession.DevEndTraceOn) return;
            RunSession.EtLine("笔|" + RunSession.DevEndWhere + "|" + kind + "|" + place + "|" + Sentence(kind, name, place));
        }

        static partial void Tried(GameItem it, string place, bool ok)
        {
            if (!RunSession.DevEndTraceOn) return;
            RunSession.EtLine("试|" + RunSession.DevEndWhere + "|" + DevInspect.EtName(it) + "|" + place + "|"
                + (ok ? "成" : DevRefuse.Contains(place) ? "当放不下" : "不成"));
        }
    }
}
#endif
