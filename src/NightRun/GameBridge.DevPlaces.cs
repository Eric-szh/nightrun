#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class GameBridge
    {

        internal static string DevFcCount(GameItem it)
        {
            ItemKind kind;
            int key, units;
            if (!CountOf(it, out kind, out key, out units)) return null;
            return key >= 0 ? "算弹" + key + "/" + units : "算" + kind + "/" + units;
        }

        internal static bool DevFcCasing(GameItem it) { return IsLureCasing(it); }

        internal static int DevPlWhere(GameItem it) { return DevSpots.WhereSlot(it); }
        internal static bool DevPlInGun(GameItem it) { return DevSpots.InGun(it); }
        internal static bool DevPlCasing(GameItem it) { return ItemPlaces.Is(PlaceRules.CasingUse, it); }
        internal static List<GameItem> DevPlCasings() { return CarriedCasings(); }


        internal static Carried DevPlBook(IEnumerable<GameItem> items)
        {
            var c = new Carried { Cfg = RunSession.Config };
            foreach (GameItem it in items)
            {
                ItemKind kind;
                int key, units;
                if (!CountOf(it, out kind, out key, out units)) continue;
                c.Book.DevPut(it, kind, key);
            }
            return c;
        }


        internal static List<GameItem> DevPlNextAmmo(Carried c)
        {
            var l = new List<GameItem>();
            foreach (int key in c.Book.AmmoKeyList.OrderBy(x => x))
            {
                GameItem next = c.Book.NextRounds(key);
                if (next != null) l.Add(next);
            }
            return l;
        }


        internal static bool DevPlTopUp(GameItem it)
        {
            int key;
            if (it == null || !AmmoKeyOf(it, out key)) return false;
            int have = AmmoRounds(it);
            if (have < 2) return false;
            SetAmmoRounds(it, have - 1);
            bool took = TopUpRounds(DevPlBook(new[] { it }), key, 1, "[位置快照-问]", null) == 0;
            SetAmmoRounds(it, have);
            return took;
        }


        internal static bool DevPlFound(GameItem it)
        {
            var c = new Carried { Cfg = RunSession.Config };
            return c.Book.Enter(new List<GameItem> { it }, BookRules.BoxTaken) > 0;
        }


        internal static List<GameItem> DevPlCells()
        {
            var c = new Carried { Cfg = RunSession.Config };
            c.Options.Add(new HandOption { Held = new HeldItem { Weapon = new WeaponSpec { Cell = true } } });
            c.Book.Cells(CellRules.Dev);
            return new List<GameItem>(c.Book.Spare);
        }
    }
}
#endif
