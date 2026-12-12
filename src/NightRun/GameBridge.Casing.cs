using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{












    internal static partial class GameBridge
    {
        private static readonly System.Random _casingDice = new System.Random();


        internal const int CasingCap = 50;


        internal static int CasingRounds(GameItem item)
        {
            if (item == null) return 0;
            int left, max;
            return RoundsLeft(item, out left, out max) ? left : CasingCap;
        }


        internal static void SetCasingRounds(GameItem item, int n)
        {
            if (item == null) return;
            int left, max;
            if (!RoundsLeft(item, out left, out max)) UseCountHelper.InitUseCountItem(item, CasingCap, false, true, false, 0, 0);
            UseCountHelper.SetCurrentUseCount(item, Math.Max(1, Math.Min(CasingCap, n)));
        }


        internal static void RollCasingRounds(GameItem item, int lo, int hi)
        {
            SetCasingRounds(item, lo >= hi ? lo : _casingDice.Next(lo, hi + 1));
        }



        private static bool _reloadMissing;


        internal static bool IsLureCasing(GameItem it)
        {
            if (it == null || _reloadMissing) return false;
            try { return CasingKind(it); }
            catch (Exception e)
            {
                _reloadMissing = true;
                ProbeLog.Line("[弹壳] 认不了原版复装零件（游戏不是 1.0.1？），这一局没有弹壳：" + e.GetType().Name + ": " + e.Message);
                return false;
            }
        }


        private static bool CasingKind(GameItem it)
        {
            return AmmoPressHelper.IsComponent(it, "used_casing") || AmmoPressHelper.IsComponent(it, "casing");
        }


        internal static int Handfuls(GameItem it)
        {
            if (it == null) return 0;
            if (it.IsTag("RELOAD_COMPONENT_SINGLE_TAG")) return Math.Max(1, it.unitCount);
            int left, max;
            return RoundsLeft(it, out left, out max) ? Math.Max(0, left) : Math.Max(1, it.unitCount);
        }


        private static void TakeHandful(GameItem it)
        {
            if (it.IsTag("RELOAD_COMPONENT_SINGLE_TAG") || !it.IsTag("USE_COUNT_ITEM_TAG"))
            {
                int units = Math.Max(1, it.unitCount);
                if (units > 1) it.SetUnitCount(units - 1); else it.Destroy();
                return;
            }
            int left = Handfuls(it);
            if (left <= 1) { it.Destroy(); return; }
            SetReloadUses(it, left - 1);
        }


        private static List<GameItem> CarriedCasings()
        {
            var list = new List<GameItem>();
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (owned != null)
                foreach (GameItem it in owned)
                    if (it != null && CasingCarried(it) && IsLureCasing(it)) list.Add(it);
            return list;
        }


        private static GameItem _throwCasing;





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
                        _throwCasing = it;
                        ProbeLog.Try("双击弹壳", () => RunSession.UseCasing());
                        ProbeLog.Flush();
                        return;
                    }
                    if (on != null) on(it, inv, slot);
                };
                ProbeLog.Line("[弹壳] " + item.identifier + "（uniqueId " + item.uniqueId + "）接上双击扔");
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
            foreach (GameItem it in CarriedCasings()) n += Handfuls(it);
            return n * Abilities.CasingsPerHandful;
        }


        public static int ConsumeCasings(int n)
        {
            int want = (n + Abilities.CasingsPerHandful - 1) / Abilities.CasingsPerHandful, took = 0;
            List<GameItem> list = CarriedCasings();
            list.Sort((a, b) => Handfuls(a).CompareTo(Handfuls(b)));
            if (_throwCasing != null && list.Remove(_throwCasing)) list.Insert(0, _throwCasing);
            _throwCasing = null;
            foreach (GameItem it in list)
            {
                while (took < want && it != null && Handfuls(it) > 0 && it.unitCount > 0)
                {
                    string id = it.identifier;
                    bool last = Handfuls(it) <= 1;
                    TakeHandful(it);
                    took++;
                    ProbeLog.Line("[弹壳] 扔出 1 把，扣在 " + id + (last ? "（用完）" : ""));
                    if (last) break;
                }
                if (took >= want) break;
            }
            ProbeLog.Line("[弹壳] 扔出 " + took + " 把，身上还有 " + CountCasings() / Abilities.CasingsPerHandful + " 把");
            return took * Abilities.CasingsPerHandful;
        }


        private static readonly Dictionary<string, int> _looseCasings = new Dictionary<string, int>();


        internal static void BeginCasingTrip() { _looseCasings.Clear(); }

#if !NR_RELEASE
        internal static int DevLooseCasings(string id) { int n; return _looseCasings.TryGetValue(id, out n) ? n : 0; }
#endif





        public static int GainCasings(Dictionary<int, int> byCaliber)
        {
            if (byCaliber == null || byCaliber.Count == 0) return 0;
            int outside = 0;
            foreach (KeyValuePair<int, int> kv in byCaliber)
            {
                if (kv.Value <= 0) continue;
                string id = Abilities.UsedCasingFor(CasingCaliber(kv.Key));
                int had;
                _looseCasings.TryGetValue(id, out had);
                int total = had + kv.Value, handfuls = total / Abilities.CasingsPerHandful;
                _looseCasings[id] = total % Abilities.CasingsPerHandful;
                for (int i = 0; i < handfuls; i++) if (!AddHandful(id)) outside++;
                ProbeLog.Line("[弹壳] 口径 " + kv.Key + " 打出 " + kv.Value + " 枚 → " + id + "：成 " + handfuls + " 把，零头 " + _looseCasings[id] + " 枚");
            }
            return outside;
        }


        private static int CasingCaliber(int cal)
        {
            int asCal;
            if (!Calibers.IsBuiltin(cal) && _declaredAs.TryGetValue(cal, out asCal)) return asCal;
            return cal;
        }


        private static bool AddHandful(string id)
        {
            foreach (GameItem it in CarriedCasings())
            {
                int left, max;
                if (it.identifier != id || !RoundsLeft(it, out left, out max) || left >= max) continue;
                SetReloadUses(it, left + 1);
                return true;
            }
            GameItem fresh = SpawnById(id);
            if (fresh == null) { ProbeLog.Line("!! [弹壳] 生成不了 " + id + "，少给 1 把"); return true; }
            SetReloadUses(fresh, 1);
            if (PutInBag(fresh)) return true;
            if (!PlaceOnGround(fresh)) ProbeLog.Line("[弹壳] 背包、口袋、地面都放不下，1 把 " + id + " 没了");
            return false;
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





        internal static GameItem GunmanCasing(int gunCaliber, RulesConfig cfg)
        {
            string id = Abilities.UsedCasingFor(CasingCaliber(gunCaliber));
            if (id != Abilities.UsedCasing22 && id != Abilities.UsedCasing10) return null;
            GameItem it = SpawnById(id);
            if (it == null) return null;
            int lo = cfg.CasingGunmanMin, hi = cfg.CasingGunmanMax;
            ProbeLog.Try("旧弹壳：写把数", () => SetReloadUses(it, lo >= hi ? lo : _casingDice.Next(lo, hi + 1)));
            return it;
        }
    }
}
