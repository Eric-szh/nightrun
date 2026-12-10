using System;
using System.Collections.Generic;

namespace NightRun
{
    internal static partial class RunSession
    {









        private static int RescueOwnFromLoot()
        {
            var lootSet = new HashSet<GameItem>();
            foreach (GameItem l in _loot) if (l != null) lootSet.Add(l);
            var own = new List<GameItem>();
            var holder = new Dictionary<GameItem, GameItem>();
            foreach (GameItem l in lootSet)
            {
                foreach (GameItem c in GameBridge.Kids(l, "倒下：战利品里自己的东西"))
                {
                    if (c == null || c == l || lootSet.Contains(c) || holder.ContainsKey(c)) continue;
                    GameItem up = ParentOf(c);
                    if (up == null || !lootSet.Contains(up)) continue;
                    own.Add(c);
                    holder[c] = up;
                }
            }
            if (own.Count == 0) return 0;

            EmporiumEntry e2 = EmporiumEntry.Instance;
            GameItem bag = e2 != null && e2.afterhourPocketSlotInvBackpack != null ? e2.afterhourPocketSlotInvBackpack.childItem : null;
            bool bagOk = bag != null && !lootSet.Contains(bag);
            int moved = 0;
            foreach (GameItem c in own)
            {
                GameItem up = holder[c];
                string what = c.identifier, inWhat = up.identifier;
                if (!GameBridge.OnBody(up))
                {
                    ProbeLog.Line("[倒下] 自己的 " + what + " 装在地上的战利品 " + inWhat + " 里，照地上的东西丢掉，不挪");
                    continue;
                }
                Func<GameItem, bool> stillIn = x => ParentOf(x) == up;
                string name = HomeReturn.NameOf(c);
                string where = null;
                if (bagOk)
                {
                    try { GraphUtils.TryAcceptAll(bag, c, -1); }
                    catch (Exception ex) { ProbeLog.Line("!! [倒下] " + what + " 放进背包出错：" + ex.GetType().Name + ": " + ex.Message); }
                    if (!stillIn(c)) where = bag.identifier;
                }
                if (where == null)
                {
                    HomeReturn.Kind kind = HomeReturn.Kind.Lost;
                    string place = null;
                    try { kind = HomeReturn.SendToStore(c, stillIn, false, out place); }
                    catch (Exception ex) { ProbeLog.Line("!! [倒下] " + what + " 送回店出错：" + ex.GetType().Name + ": " + ex.Message); }
                    if (kind != HomeReturn.Kind.Lost && !stillIn(c)) { HomeReturn.NoteName(name, kind, place); where = place; }
                }
                if (where == null) { ProbeLog.Line("!! [倒下] 自己的 " + what + " 从战利品 " + inWhat + " 里挪不出来，跟着一起丢了"); continue; }
                moved++;
                ProbeLog.Line("[倒下] 自己的 " + what + " 装在战利品 " + inWhat + " 里：挪到 " + where + "，保住");
            }
            return moved;
        }


        private static GameItem ParentOf(GameItem it)
        {
            try { return it != null && it.parentInventory != null ? it.parentInventory.GetParentItem() : null; }
            catch (Exception) { return null; }
        }
    }
}
