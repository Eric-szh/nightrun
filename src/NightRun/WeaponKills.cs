using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{








    internal static class WeaponKills
    {
        public const string Tag = "nightrun.kills";

        public static int Of(GameItem item) { return item == null ? 0 : GameBridge.Tag(item, Tag); }


        public static Dictionary<Unit, WeaponSpec> Before(Battle b)
        {
            if (b == null) return null;
            var downed = new Dictionary<Unit, WeaponSpec>();
            b.DownedWith = (u, w) => downed[u] = w;
            return downed;
        }


        public static void After(Battle b, Dictionary<Unit, WeaponSpec> downed)
        {
            if (b == null || downed == null) return;
            b.DownedWith = null;
            var count = new Dictionary<WeaponSpec, int>();
            foreach (KeyValuePair<Unit, WeaponSpec> kv in downed)
                if (kv.Key.Down && kv.Key.Body != BodyState.Fled) NoteTrip(kv.Value);
            foreach (KeyValuePair<Unit, WeaponSpec> kv in downed)
            {
                if (!kv.Key.Down || kv.Key.Body == BodyState.Unconscious || kv.Key.Body == BodyState.Fled) continue;
                int n; count.TryGetValue(kv.Value, out n); count[kv.Value] = n + 1;
            }
            foreach (KeyValuePair<WeaponSpec, int> kv in count) Note(kv.Key, kv.Value);
        }

        private static void Note(WeaponSpec w, int n)
        {
            GameItem item = ItemOf(w);
            if (item == null) { ProbeLog.Line("[击杀] 打倒 " + n + " 人，对不回原版物品（" + w.Id + "），不记"); return; }
            int now = Of(item) + n;
            item.ModifyTag(Tag, t => t.Enable().SetInt(now));
            ProbeLog.Line("[击杀] " + item.identifier + "（uniqueId " + item.uniqueId + "）打倒 " + n + " 人，累计 " + now);
        }


        private static void NoteTrip(WeaponSpec w)
        {
            HandOption o = OptionOf(w);
            if (o != null) RunSession.NoteDowned(o.Item.uniqueId, o.Name);
        }

        private static GameItem ItemOf(WeaponSpec w) { HandOption o = OptionOf(w); return o != null ? o.Item : null; }

        private static HandOption OptionOf(WeaponSpec w)
        {
            Carried c = RunSession.DevCarriedNow;
            if (c == null) return null;
            foreach (HandOption o in c.Options) if (o != null && o.Held != null && o.Held.Weapon == w) return o;
            return null;
        }
    }
}
