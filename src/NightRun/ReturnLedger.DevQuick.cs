#if !NR_RELEASE
using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace NightRun
{






    internal static partial class ReturnLedger
    {
        private const float DevPoll = 0.1f, DevGap = 0.3f;
        private const int DevStill = 8, DevFullLooks = 40, DevMost = 80;
        private const int DevSlowMost = 12;
        private const float DevLong = 15f;
        internal static bool DevQuick, DevFull;

        private static void DevWatch(int token)
        {
            float from = Time.realtimeSinceStartup;
            ModHelper.Delay(NightRunMod.Id, SettleAfter + DevPoll, () => DevLook(token, 1, null, 0, 0, Time.realtimeSinceStartup, from));
        }

        private static void DevLook(int token, int nth, string was, int still, int slow, float at, float from)
        {
            if (token != _token) return;
            string now = DevWhere();
            float t = Time.realtimeSinceStartup;
            bool late = t - at >= DevGap;
            if (late) slow++;
            still = now == was && !late ? still + 1 : 0;
            bool crawl = slow >= DevSlowMost || t - from >= DevLong;
            if (nth < DevMost && !crawl && (still < DevStill || (DevFull && nth < DevFullLooks)))
            {
                ModHelper.Delay(NightRunMod.Id, DevPoll, () => DevLook(token, nth + 1, now, still, slow, t, from));
                return;
            }

            if (still < DevStill || (DevFull && nth < DevFullLooks))
                ProbeLog.Line("!! [去向账] " + (crawl ? "机器太慢，没等稳" : "没等到，东西还在动") + "：看了 " + nth + " 次，" + slow + " 次隔了 " + DevGap.ToString("0.0") + " 秒以上，这一趟的去向不能算");

            HomeReturn.ShutReturnGate();
            ProbeLog.Try("去向账", Finish);
            HomeReturn.DevFlushNow();
        }


        private static string DevWhere()
        {
            var sb = new System.Text.StringBuilder();
            foreach (Rec r in _recs)
            {
                sb.Append(Gone(r.It) ? "没" : r.It.unitCount.ToString());
                GameInventory inv = r.It != null ? r.It.parentInventory : null;
                for (int depth = 0; inv != null && depth < 6; depth++)
                {
                    sb.Append('>').Append(RuntimeHelpers.GetHashCode(inv));
                    GameItem up = null;
                    try { up = inv.GetParentItem(); } catch (Exception) { }
                    inv = up != null ? up.parentInventory : null;
                }
                sb.Append(';');
            }
            GameInventory crate = OverflowCrate.Inner();
            return sb.Append("储藏区").Append(crate != null && crate.childItems != null ? crate.childItems.Count : -1).ToString();
        }
    }
}
#endif
