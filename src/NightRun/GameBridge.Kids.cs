using System;
using System.Collections.Generic;

namespace NightRun
{

    internal static partial class GameBridge
    {

        private static readonly HashSet<string> _kidsWarned = new HashSet<string>();


        internal static List<GameItem> Kids(GameItem it, string where)
        {
            if (it == null) return new List<GameItem>();
            try { return it.FindAllChildItems() ?? new List<GameItem>(); }
            catch (Exception e)
            {
                if (_kidsWarned.Add(where))
                    ProbeLog.Line("!! [物品] " + where + "：读 " + it.identifier + " 里面装的东西出错，按里面没东西算：" + e);
                return new List<GameItem>();
            }
        }


        internal static List<GameItem> SelfAndKids(GameItem it, string where)
        {
            var all = new List<GameItem>();
            if (it == null) return all;
            all.Add(it);
            all.AddRange(Kids(it, where));
            return all;
        }
    }
}
