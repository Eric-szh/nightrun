using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {



        private static bool ArmorTakenOff()
        {
            if (_battle == null) return false;
            bool scarfOff = HeadscarfTakenOff();
            Unit p = _battle.Player;
            bool[] worn = p.ArmorDur >= 0 && p.ArmorLayers == _armorItems.Length
                ? DropTaken(ref _armorItems, ref _armorBefore, GearWindow.ArmorItems(), Battle.ArmorPiecesOf(p)) : null;
            bool[] util = p.UtilArmorPieces != null && p.UtilArmorPieces.Length == _utilArmorItems.Length
                ? DropTaken(ref _utilArmorItems, ref _utilArmorBefore, GearWindow.UtilityItems(), p.UtilArmorPieces) : null;
            if (worn == null && util == null) return scarfOff;
            _battle.TakeOffArmor(worn, util);
            ProbeLog.Line("[装备] 战斗中脱下衬垫：护甲格 " + p.ArmorLayers + " 件、护甲值 " + p.ArmorHp + "/" + p.ArmorHpMax
                + "，辅助格 " + _utilArmorItems.Length + " 件，重量档 " + p.ArmorWeight);
            return true;
        }


        private static bool[] DropTaken(ref GameItem[] items, ref int[] before, IEnumerable<GameItem> inSlots, int[] now)
        {
            var slots = new List<GameItem>(inSlots);
            var kept = new bool[items.Length];
            var left = new List<GameItem>();
            var leftBefore = new List<int>();
            for (int i = 0; i < items.Length; i++)
            {
                GameItem item = items[i];
                kept[i] = item != null && slots.Contains(item);
                if (kept[i]) { left.Add(item); leftBefore.Add(before[i]); continue; }
                if (item == null) continue;
                int per = ArmorWear.PerUnitAfter(now[i], 1, Math.Max(1, item.unitCount), before[i], GameBridge.ArmorMax(item, Cfg));
                if (per != before[i] || per != GameBridge.ArmorNow(item, Cfg)) GameBridge.SetArmorNow(item, per);
            }
            if (left.Count == items.Length) return null;
            items = left.ToArray();
            before = leftBefore.ToArray();
            return kept;
        }


        private static bool SameItems(IList<GameItem> a, IList<GameItem> b)
        {
            int an = a == null ? 0 : a.Count, bn = b == null ? 0 : b.Count;
            if (an != bn) return false;
            var left = new List<GameItem>();
            for (int i = 0; i < bn; i++) left.Add(b[i]);
            for (int i = 0; i < an; i++)
            {
                GameItem it = a[i];
                if (it == null || !left.Remove(it)) return false;
            }
            return true;
        }





        private static void WearBack(GameItem[] items, ref int[] before, int[] now)
        {
            if (items == null || before == null || now == null || before.Length != items.Length || now.Length != items.Length) return;
            for (int i = 0; i < items.Length; i++)
            {
                GameItem item = items[i];
                if (item == null) continue;
                int per = ArmorWear.PerUnitAfter(now[i], 1, Math.Max(1, item.unitCount), before[i], GameBridge.ArmorMax(item, Cfg));

                if (per != before[i] || per != GameBridge.ArmorNow(item, Cfg)) GameBridge.SetArmorNow(item, per);
                before[i] = per;
            }
        }





        private static bool ArmorPutOn()
        {
            if (_battle == null || !_battle.CanPutOnGear) return false;
            bool scarfBack = HeadscarfPutBack();
            Unit p = _battle.Player;


            bool changed = !SameItems(GearWindow.ArmorItems(), _armorItems);
            if (!changed)
            {
                var utilArmorNow = new List<GameItem>();
                foreach (GameItem it in GearWindow.UtilityItems()) if (it != null && it.identifier == GearWindow.ArmorId) utilArmorNow.Add(it);
                changed = !SameItems(utilArmorNow, _utilArmorItems);
            }
            if (!changed)
            {
                bool light, crowbar;
                WeaponSpec blade;
                UtilityNow(out _, out _, out light, out blade, out crowbar);
                string nowBlade = blade != null ? blade.Id : null, wasBlade = p.UtilityBlade != null ? p.UtilityBlade.Id : null;
                changed = light != p.UtilityLight || crowbar != p.UtilityCrowbar || nowBlade != wasBlade
                    || !HandFx.Same(GameBridge.HandOfSlots(GearWindow.UtilityItems(), Cfg), p.UtilityHand);
            }
            if (!changed) return scarfBack;


            if (p.ArmorDur >= 0 && p.ArmorLayers == _armorItems.Length)
                WearBack(_armorItems, ref _armorBefore, Battle.ArmorPiecesOf(p));
            if (p.UtilArmorPieces != null && p.UtilArmorPieces.Length == _utilArmorItems.Length)
                WearBack(_utilArmorItems, ref _utilArmorBefore, p.UtilArmorPieces);

            ReadArmor(Math.Min(GearWindow.MaxArmorLayers, GearWindow.ArmorItems().Count));
            ReadUtility("清场后装上");

            return _battle.PutOnGear(_state) || scarfBack;
        }






        internal static void SyncArmorTags()
        {
            if (_battle == null) return;
            Unit p = _battle.Player;
            if (p.ArmorDur >= 0 && p.ArmorLayers == _armorItems.Length)
            {
                int[] pieces = Battle.ArmorPiecesOf(p);
                for (int i = 0; i < _armorItems.Length; i++)
                {
                    GameItem item = _armorItems[i];
                    if (item == null) continue;
                    int per = ArmorWear.PerUnitAfter(pieces[i], 1, Math.Max(1, item.unitCount), _armorBefore[i], GameBridge.ArmorMax(item, Cfg));
                    if (per != GameBridge.ArmorNow(item, Cfg)) GameBridge.SetArmorNow(item, per);
                }
            }
            if (p.UtilArmorPieces != null && p.UtilArmorPieces.Length == _utilArmorItems.Length)
            {
                for (int i = 0; i < _utilArmorItems.Length; i++)
                {
                    GameItem item = _utilArmorItems[i];
                    if (item == null) continue;
                    int per = ArmorWear.PerUnitAfter(p.UtilArmorPieces[i], 1, Math.Max(1, item.unitCount), _utilArmorBefore[i], GameBridge.ArmorMax(item, Cfg));
                    if (per != GameBridge.ArmorNow(item, Cfg)) GameBridge.SetArmorNow(item, per);
                }
            }

            if (_scarfItem != null && _battle.MaskDur >= 0) SetScarfDur(_scarfItem, _battle.MaskDur);
        }
    }
}
