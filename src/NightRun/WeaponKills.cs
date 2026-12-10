using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{









    internal static class WeaponKills
    {
        public const string Tag = "nightrun.kills";

        public static int Of(GameItem item) { return item == null ? 0 : GameBridge.Tag(item, Tag); }


        public static HashSet<int> Before(Battle b, BattleAction a, out int hand)
        {
            hand = -1;
            if (b == null || b.Player == null) return null;
            hand = a.Hand;
            if (a.Type == ActionType.EndTurn) hand = b.Player.WatchHand;
            var up = new HashSet<int>();
            foreach (Unit u in b.Units) if (u != null && !u.IsAlly && !u.Down) up.Add(u.Id);
            return up;
        }


        public static void After(Battle b, HashSet<int> up, int hand)
        {
            if (b == null || up == null || hand < 0 || b.Player == null || b.Player.Hands == null || hand >= b.Player.Hands.Length) return;
            HeldItem h = b.Player.Hands[hand];
            if (h == null || h.Weapon == null) return;
            int n = 0;
            foreach (Unit u in b.Units)
                if (u != null && up.Contains(u.Id) && u.Down && !u.DownedByOther && u.Body != BodyState.Unconscious && u.Body != BodyState.Fled) n++;
            if (n == 0) return;
            GameItem item = ItemOf(h.Weapon);
            if (item == null) { ProbeLog.Line("[击杀] 第 " + hand + " 只手打倒 " + n + " 人，对不回原版物品（" + h.Weapon.Id + "），不记"); return; }
            int now = Of(item) + n;
            item.ModifyTag(Tag, t => t.Enable().SetInt(now));
            ProbeLog.Line("[击杀] " + item.identifier + "（uniqueId " + item.uniqueId + "）打倒 " + n + " 人，累计 " + now);
        }

        private static GameItem ItemOf(WeaponSpec w)
        {
            Carried c = RunSession.DevCarriedNow;
            if (c == null) return null;
            foreach (HandOption o in c.Options) if (o != null && o.Held != null && o.Held.Weapon == w) return o.Item;
            return null;
        }
    }
}
