using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {






        public static string WhereIs(GameItem item)
        {
            switch (WhereSlot(item))
            {
                case 0: return Loc.T("nightrun.tip.where_left");
                case 1: return Loc.T("nightrun.tip.where_right");
                case 2: return Loc.T("nightrun.tip.where_armor");
                case 3: return Loc.T("nightrun.tip.where_backpack");
                case 4: return Loc.T("nightrun.tip.where_pocket1");
                case 5: return Loc.T("nightrun.tip.where_pocket2");
                case 6: return Loc.T("nightrun.tip.where_ground");
                case 7: return Loc.T("nightrun.gear.utility");
            }
            return null;
        }





        public static List<GameItem> CarriedOwned()
        {
            List<GameItem> items = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (items == null) return null;
            var all = new List<GameItem>(items);
            foreach (GameItem s in GearWindow.StoredItems()) if (!all.Contains(s)) all.Add(s);
            return all;
        }






        public static bool OnBody(GameItem item)
        {
            int s = WhereSlot(item);
            return s >= 0 && s != 6;
        }







        public static int CountCarriedWeapons(out List<string> names)
        {
            names = new List<string>();
            var all = new List<GameItem>();
            List<GameItem> items = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (items != null) all.AddRange(items);
            foreach (GameItem g in GearWindow.Items()) if (g != null && !all.Contains(g)) all.Add(g);
            int n = 0;
            foreach (GameItem item in all)
            {
                if (item == null || !OnBody(item)) continue;
                if (!IsGunItem(item) && !IsMeleeItem(item)) continue;
                if (BehindLock(item)) continue;
                if (item.identifier == Abilities.CrowbarId && WhereSlot(item) == 7) continue;
                n++;
                names.Add(item.name);
            }
            return n;
        }


        public static bool StillHere(GameItem item) { return WhereSlot(item) >= 0; }





        public static bool ComesHome(GameItem item)
        {
            if (item == null) return false;
            GameItemElement el = item as GameItemElement;
            if (el != null && el.IsDestroyed()) return false;
            GameItem top = item;
            for (int i = 0; i < 32 && top.parentInventory != null; i++)
            {
                GameItem up = top.parentInventory.GetParentItem();
                if (up == null) break;
                top = up;
            }
            if (top.parentInventory == null) return false;
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e != null && e.afterhourInventory != null && (object)top.parentInventory == (object)e.afterhourInventory) return false;
            return true;
        }





        private static int WhereSlot(GameItem item)
        {
            if (item == null) return -1;
            for (int i = 0; i < GearWindow.FirstUtilitySlot + Abilities.UtilitySlots; i++)
                if (GearWindow.ItemIn(i) == item) return i < GearWindow.FirstArmorSlot ? i : i < GearWindow.FirstUtilitySlot ? 2 : 7;
            if (GearWindow.StoredItems().Contains(item)) return 2;
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return -1;
            if (InSlot(e.afterhourPocketSlotInvBackpack, item)) return 3;
            if (InSlot(e.afterhourPocketSlotInvLeft, item)) return 4;
            if (InSlot(e.afterhourPocketSlotInvRight, item)) return 5;
            if (e.afterhourInventory != null && e.afterhourInventory.childItems != null)
                foreach (GameItem top in e.afterhourInventory.childItems)
                    if (top == item || Inside(top, item)) return 6;
            return -1;
        }





        public static List<GameSlotInventory> ExtraPockets()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || e.afterhourWindow == null) return new List<GameSlotInventory>();
            return GraphUtils.FindAllChildrenType<GameSlotInventory>(e.afterhourWindow,
                s => s != e.afterhourPocketSlotInvLeft && s != e.afterhourPocketSlotInvRight && s != e.afterhourPocketSlotInvBackpack && s.GetParentItem() == null,
                s => false);
        }


        public static bool InExtraPocket(GameItem item)
        {
            if (item == null) return false;
            foreach (GameSlotInventory s in ExtraPockets()) if (InSlot(s, item)) return true;
            return false;
        }

        private static bool InSlot(GameSlotInventory slot, GameItem item)
        {
            GameItem top = slot != null ? slot.childItem : null;
            return top != null && (top == item || Inside(top, item));
        }

        private static bool Inside(GameItem outer, GameItem item)
        {
            if (outer == null) return false;
            foreach (GameItem child in outer.FindAllChildItems()) if (child == item) return true;
            return false;
        }


        private static string ClassName(WeaponClass cls)
        {
            switch (cls)
            {
                case WeaponClass.Blunt: return "钝器";
                case WeaponClass.Blade: return "利器";
                case WeaponClass.HeavyBlade: return "重利器";
                case WeaponClass.Shock: return "电击";
                default: return "";
            }
        }





        private static string MeleeDetail(WeaponSpec w)
        {
            switch (w.Class)
            {
                case WeaponClass.Blade: case WeaponClass.HeavyBlade: return Loc.T("nightrun.tip.hand_blade", w.Damage);
                case WeaponClass.Shock: return Loc.T("nightrun.tip.hand_shock", w.Damage);
                default: return Loc.T("nightrun.tip.hand_blunt", w.Damage);
            }
        }





        internal static string HandDetail(HandOption o, HeldItem held = null)
        {
            WeaponSpec w = (held ?? o.Held)?.Weapon;
            return w != null && w.Zap == ZapKind.Baton && w.ModeNow == FireMode.Harm ? Loc.T("nightrun.tip.hand_blunt", w.Damage) : o.Detail;
        }


        private static string MeleeDetail(WeaponClass cls, int damage) { return MeleeDetail(new WeaponSpec { Class = cls, Damage = damage }); }


        private static string MeleeTipHead(WeaponClass cls, int damage)
        {
            switch (cls)
            {
                case WeaponClass.Blade: case WeaponClass.HeavyBlade: return Loc.T("nightrun.tip.melee_blade", damage);
                case WeaponClass.Shock: return Loc.T("nightrun.tip.melee_shock", damage);
                default: return Loc.T("nightrun.tip.melee_blunt", damage);
            }
        }


        private static string GunDetail(WeaponSpec w)
        {
            return Loc.T("nightrun.tip.hand_gun", GunDamageText(w, RunSession.Config), Battle.ShownHit(RunSession.Config, w), w.Magazine);
        }
    }
}
