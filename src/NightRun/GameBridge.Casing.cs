using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class GameBridge
    {
        private static readonly System.Random _casingDice = new System.Random();


        internal static int CasingRounds(GameItem item)
        {
            if (item == null) return 0;
            int left, max;
            return RoundsLeft(item, out left, out max) ? left : RoundsPerItem;
        }


        internal static void SetCasingRounds(GameItem item, int n)
        {
            if (item == null) return;
            int left, max;
            if (!RoundsLeft(item, out left, out max)) UseCountHelper.InitUseCountItem(item, RoundsPerItem, false, true, false, 0, 0);
            UseCountHelper.SetCurrentUseCount(item, Math.Max(1, Math.Min(RoundsPerItem, n)));
        }


        internal static void RollCasingRounds(GameItem item, int lo, int hi)
        {
            SetCasingRounds(item, lo >= hi ? lo : _casingDice.Next(lo, hi + 1));
        }


        private static List<GameItem> CarriedCasings()
        {
            var list = new List<GameItem>();
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (owned != null)
                foreach (GameItem it in owned)
                    if (it != null && it.identifier == Abilities.CasingId && CasingCarried(it)) list.Add(it);
            return list;
        }





        internal static void HookCasings()
        {
            Func<bool> active = _itemActive;
            if (active == null) return;
            foreach (GameItem item in CarriedCasings())
            {
                HookMark m;
                if (_hooked.TryGetValue(item, out m) && m.Gen == _hookGen) continue;
                _hooked.GetValue(item, _ => new HookMark()).Gen = _hookGen;
                Func<GameItem, GameInventory, SlotMarker, bool> may = item.mayActivateSlotItemFunc;
                Func<GameItem, GameInventory, SlotMarker, bool> can = item.canActivateSlotItemFunc;
                Action<GameItem, GameInventory, SlotMarker> on = item.onActivateSlotItemFunc;
                item.mayActivateSlotItemFunc = (it, inv, slot) => active() && CasingCarried(it) || (may != null && may(it, inv, slot));
                item.canActivateSlotItemFunc = (it, inv, slot) => active() && CasingCarried(it) || (can != null && can(it, inv, slot));
                item.onActivateSlotItemFunc = (it, inv, slot) =>
                {
                    if (active() && CasingCarried(it))
                    {
                        ProbeLog.Try("双击弹壳", () => RunSession.UseCasing());
                        ProbeLog.Flush();
                        return;
                    }
                    if (on != null) on(it, inv, slot);
                };
                ProbeLog.Line("[弹壳] " + item.uniqueId + " 接上双击扔");
            }
        }

        private static bool CasingCarried(GameItem it)
        {
            return it != null && (OnBody(it) || InExtraPocket(it)) && !BehindLock(it);
        }

#if !NR_RELEASE
        internal static GameItem DevFirstCasing()
        {
            List<GameItem> list = CarriedCasings();
            return list.Count > 0 ? list[0] : null;
        }
#endif


        public static int CountCasings()
        {
            int n = 0;
            foreach (GameItem it in CarriedCasings()) n += CasingRounds(it);
            return n;
        }


        public static int ConsumeCasings(int n)
        {
            List<GameItem> list = CarriedCasings();
            list.Sort((a, b) => CasingRounds(a).CompareTo(CasingRounds(b)));
            int asked = n;
            foreach (GameItem it in list)
            {
                if (n <= 0) break;
                int have = CasingRounds(it);
                if (have <= n) { n -= have; it.Destroy(); }
                else { SetCasingRounds(it, have - n); n = 0; }
            }
            ProbeLog.Line("[弹壳] 扔出 " + asked + " 枚，扣到 " + (asked - n) + " 枚，身上还有 " + CountCasings() + " 枚");
            return asked - n;
        }




        public static int GainCasings(int n)
        {
            int asked = n;
            foreach (GameItem it in CarriedCasings())
            {
                if (n <= 0) break;
                int have = CasingRounds(it), add = Math.Min(RoundsPerItem - have, n);
                if (add <= 0) continue;
                SetCasingRounds(it, have + add);
                n -= add;
            }
            int outside = 0;
            while (n > 0)
            {
                GameItem it = SpawnById(Abilities.CasingId);
                if (it == null) { ProbeLog.Line("!! [弹壳] 生成不了弹壳，少给 " + n + " 枚"); break; }
                int put = Math.Min(RoundsPerItem, n);
                SetCasingRounds(it, put);
                n -= put;
                if (PutInBag(it)) continue;
                outside += put;
                if (!PlaceOnGround(it)) ProbeLog.Line("[弹壳] 背包、口袋、地面都放不下，" + put + " 枚没了");
            }
            ProbeLog.Line("[弹壳] 打出 " + asked + " 枚" + (outside > 0 ? "，" + outside + " 枚放不进背包、口袋" : "") + "，身上共 " + CountCasings() + " 枚");
            return outside;
        }


        private static bool PutInBag(GameItem it)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return false;
            GameItem pack = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            if (pack != null && GraphUtils.TryAcceptAll(pack, it, -1) <= 0 && it.parentInventory != null) return true;
            foreach (var pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
            {
                if (pocket == null || pocket.childItem != null) continue;
                pocket.TryAcceptAll(it);
                if (pocket.childItem == it) return true;
            }
            return false;
        }
    }
}
