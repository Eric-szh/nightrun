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
            bool scarfOff = WornGear.TakenOff();
            Unit p = _battle.Hero;
            if (p.Kit == null || p.Kit.Pieces.Length != _armorItems.Length) return scarfOff;
            var slots = GearWindow.ArmorPieceItems();
            var kept = new bool[_armorItems.Length];
            var left = new List<GameItem>();
            var leftBefore = new List<int>();
            bool any = false;
            for (int i = 0; i < _armorItems.Length; i++)
            {
                GameItem item = _armorItems[i];
                kept[i] = item != null && slots.Contains(item);
                if (kept[i]) { left.Add(item); leftBefore.Add(_armorBefore[i]); continue; }
                any = true;
                if (item == null) continue;
                int dur = Math.Max(0, Math.Min(GameBridge.ArmorMax(item, Cfg), p.Kit.Pieces[i].Dur));
                if (dur != GameBridge.ArmorNow(item, Cfg)) GameBridge.SetArmorNow(item, dur);
            }
            if (!any) return scarfOff;
            _armorItems = left.ToArray();
            _armorBefore = leftBefore.ToArray();
            _battle.TakeOffArmor(kept);
            ProbeLog.Line("[装备] 战斗中脱下护甲：还穿着 " + _armorItems.Length + " 件，耐久 " + Battle.ArmorDurOf(p) + "/" + Battle.ArmorMaxOf(p) + "，重量档 " + p.ArmorWeight);
            return true;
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





        private static void WearBack()
        {
            Unit p = _battle != null ? _battle.Hero : null;
            if (p == null || p.Kit == null || p.Kit.Pieces.Length != _armorItems.Length || _armorBefore.Length != _armorItems.Length) return;
            for (int i = 0; i < _armorItems.Length; i++)
            {
                GameItem item = _armorItems[i];
                if (item == null) continue;
                int dur = Math.Max(0, Math.Min(GameBridge.ArmorMax(item, Cfg), p.Kit.Pieces[i].Dur));

                if (dur != _armorBefore[i] || dur != GameBridge.ArmorNow(item, Cfg)) GameBridge.SetArmorNow(item, dur);
                _armorBefore[i] = dur;
            }
        }





        private static bool ArmorPutOn()
        {
            if (_battle == null || !_battle.CanPutOnGear && !ScarfAnytime) return false;
            bool scarfBack = WornGear.PutBack();
            if (!_battle.CanPutOnGear) return scarfBack;
            Unit p = _battle.Hero;


            bool changed = !SameItems(GearWindow.ArmorPieceItems(), _armorItems);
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


            WearBack();

            ReadArmor();
            ReadUtility("清场后装上");

            bool on = _battle.PutOnGear(_state);
            PlayScreen.Outside(OutsidePart.Armor);
            return on || scarfBack;
        }





        internal static void SyncArmorTags()
        {
            if (_battle == null) return;
            Unit p = _battle.Hero;
            if (p.Kit != null && p.Kit.Pieces.Length == _armorItems.Length)
            {
                for (int i = 0; i < _armorItems.Length; i++)
                {
                    GameItem item = _armorItems[i];
                    if (item == null) continue;
                    int dur = Math.Max(0, Math.Min(GameBridge.ArmorMax(item, Cfg), p.Kit.Pieces[i].Dur));
                    if (dur != GameBridge.ArmorNow(item, Cfg)) GameBridge.SetArmorNow(item, dur);
                }
            }

            if (_trip.ScarfItem != null && _battle.MaskDur >= 0) SetScarfDur(_trip.ScarfItem, _battle.MaskDur);
        }
    }
}
