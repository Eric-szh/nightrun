using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal sealed class CarryHost : ICarryHost<GameItem>
    {
        private readonly Carried _c;
        public CarryHost(Carried c) { _c = c; }

        public bool Count(GameItem item, out ItemKind kind, out int key, out int units) { return GameBridge.CountOf(item, out kind, out key, out units); }
        public int Rounds(GameItem item) { return GameBridge.AmmoRounds(item); }
        public int RoundsOf(GameItem item, int units) { return GameBridge.AmmoRounds(item, units); }
        public List<GameItem> Tree(GameItem item, string word) { return GameBridge.SelfAndKids(item, word); }
        public bool IsCell(GameItem item) { return GameBridge.IsCellItem(item) && !AllyGear.PowersOne(item); }
        public CellCharge Charge(GameItem cell) { return GameBridge.ChargeOf(cell, _c.Cfg); }
        public PlaceQuery<GameItem> Ask(PlaceRule rule) { return ItemPlaces.Ask(rule); }
        public bool Hook(GameItem item, ItemKind kind) { return GameBridge.HookUse(item, kind); }

        public int Units(GameItem item) { return Math.Max(1, item.unitCount); }
        public string Id(GameItem item) { return item.identifier; }
        public bool TakeRounds(GameItem item, int rounds, int key) { return GameBridge.TakeRoundsOff(item, rounds, key); }

        public void TakeUnits(GameItem item, int units)
        {
            int have = Units(item);
            if (have > units) item.SetUnitCount(have - units);
            else item.Destroy();
        }

        public void BeforePull(GameItem item) { ProbeLog.Try("关上被偷那件的内容窗口", () => item.CloseContentWindow(true)); }

        public GameItem PullOne(GameItem item)
        {
            if (Units(item) > 1)
            {
                GameItem part = item.GetSplitItem(1);
                if (part == null) ProbeLog.Line("!! [偷窃] " + item.identifier + " 拆不出一份");
                return part;
            }
            if (item.parentInventory != null && (!item.parentInventory.Expel(item) || item.parentInventory != null))
            {
                ProbeLog.Line("!! [偷窃] " + item.identifier + " 从格子里拿不出来");
                return null;
            }
            return item;
        }

        public bool AnyCellGun() { return _c.Options.Exists(o => o.Held != null && o.Held.Weapon != null && o.Held.Weapon.EatsCells) || AllyGear.EatsCells(); }

        public HeldItem OnHand(int hand)
        {
            int at = hand == 0 ? _c.Left : _c.Right;
            return at >= 0 && at < _c.Options.Count ? _c.Options[at].Held : null;
        }

        public void Say(BookSay what, GameItem item, int n, int key, string word)
        {
            switch (what)
            {
                case BookSay.Looking: GameBridge.LogMixed(item, "搜到"); break;
                case BookSay.LockedIn: GameBridge.LogSkip(item, "在锁着的箱子里（LockedShut 判据），拿不出来"); break;
                case BookSay.Unknown: GameBridge.LogSkip(item, "夜行不认的东西（不是医疗品、闪光弹、烟雾弹、吃的、喝的、弹药，或弹药一发不剩）"); break;
                case BookSay.Already: GameBridge.LogSkip(item, "已经登记过（辅助格进出时可能再登一次）"); break;
                case BookSay.NotHere: GameBridge.LogSkip(item, "不在地面、背包、口袋里（放下时可能并进了地上别的一叠）"); break;
                case BookSay.RoundsIn:
                    ProbeLog.Line(Found(item, Math.Max(1, item.unitCount)) + "：记进备弹 " + GameBridge.AmmoLabel(key) + " " + n + " 发；" + GameBridge.ItemTraits(item));
                    break;
                case BookSay.ItemIn:
                    ProbeLog.Line(Found(item, n) + "：记进 " + ItemKinds.Name((ItemKind)key) + "；" + GameBridge.ItemTraits(item));
                    break;
                case BookSay.FoundSum:
                    ProbeLog.Line("[装备] 搜到的 " + n + " 件接上了双击使用" + (key > 0 ? "（另有嗅盐 " + key + " 件，倒下时自动使用）" : ""));
                    break;
                case BookSay.RoundsOut:
                    ProbeLog.Line("[装备] " + word + " " + item.identifier + "（" + n + " 发）：从备弹 " + GameBridge.AmmoLabel(key) + " 里去掉");
                    break;
                case BookSay.ItemOut:
                    ProbeLog.Line("[装备] " + word + " " + item.identifier + " ×" + n + "：从 " + ItemKinds.Name((ItemKind)key) + " 里去掉");
                    break;
                case BookSay.RoundsSlotted:
                    ProbeLog.Line("[装备] " + item.identifier + "（" + n + " 发）放进辅助格：不算备弹（" + GameBridge.AmmoLabel(key) + "）");
                    break;
                case BookSay.RoundsMerged:
                    ProbeLog.Line("[装备] " + item.identifier + " ×" + word + " 并进了地上、身上的一叠：记进备弹 " + GameBridge.AmmoLabel(key) + " " + n + " 发");
                    break;
                case BookSay.ItemsMerged:
                    ProbeLog.Line("[装备] " + item.identifier + " ×" + n + " 并进了地上、身上的一叠：记进 " + ItemKinds.Name((ItemKind)key));
                    break;
                case BookSay.CellsRebuilt:
                    var line = new System.Text.StringBuilder("[能量枪] " + word + "备用能量电池 " + n + " 块");
                    foreach (GameItem cell in _c.Book.Spare) line.Append(" " + cell.identifier + " " + Charge(cell));
                    ProbeLog.Line(line.ToString());
                    break;
                case BookSay.Used: ProbeLog.Line("[消耗] 双击用掉 1 件 " + (ItemKind)key); break;
                case BookSay.Given:
                    ProbeLog.Line("[消耗] 给出 1 件 " + (ItemKind)key + "，当场扣掉 " + item.identifier + "（uniqueId " + item.uniqueId + "，原有 " + n + " 份）");
                    break;
                case BookSay.GivenElsewhere: ProbeLog.Line("[消耗] 给出 1 件 " + (ItemKind)key + "，登记的都不在地面、背包、口袋里，没有扣到物品（一趟结束时照旧按数量扣）"); break;
                case BookSay.Stolen: ProbeLog.Line("[消耗] 被偷走 1 件 " + (ItemKind)key + "：" + item.identifier + "（uniqueId " + item.uniqueId + "）"); break;
                case BookSay.StolenElsewhere: ProbeLog.Line("!! [偷窃] 偷走 1 件 " + (ItemKind)key + "，登记的都不在地面、背包、口袋里"); break;
                case BookSay.BottleOut:
                    ProbeLog.Line("[饮水] " + item.identifier + " 喝空了：不再算作带着的" + ((ItemKind)key == ItemKind.Water ? "水" : "混合液") + "，瓶子留着");
                    break;
                case BookSay.Recounted:
                    ProbeLog.Line("[装备] " + item.identifier + " 这一叠有 " + item.unitCount + " 份、记着的只有 " + key + " 份（并过叠），补上 " + n + " 份");
                    break;
                case BookSay.RoundsTaken:
                    ProbeLog.Line("[消耗] " + word + " " + n + " 发" + GameBridge.AmmoLabel(key) + "，扣在 uniqueId " + item.uniqueId + "，剩 " + Rounds(item) + " 发");
                    break;
                case BookSay.RoundsGone:
                    ProbeLog.Line("[消耗] " + word + " " + n + " 发" + GameBridge.AmmoLabel(key) + "，扣在 uniqueId " + item.uniqueId + "，整件用完，已销毁");
                    break;
                case BookSay.RoundsEmpty:
                    ProbeLog.Line("[消耗] " + GameBridge.AmmoLabel(key) + " 登记的 " + item.identifier + "（uniqueId " + item.uniqueId + "）一发不剩，不再算备弹");
                    break;
                case BookSay.RoundsElsewhere:
                    ProbeLog.Line("[消耗] 备弹 " + GameBridge.AmmoLabel(key) + " 登记的 " + item.identifier + "（uniqueId " + item.uniqueId + "）不在地面、背包、口袋里，跳过");
                    break;
                case BookSay.RoundsMissing: ProbeLog.Line("[消耗] " + GameBridge.AmmoLabel(key) + " 还差 " + n + " 发没扣到：登记的弹药都不在地面、背包、口袋里"); break;
                case BookSay.RoundsShort:
                    ProbeLog.Line("[消耗] 换弹用掉 " + n + " 发" + GameBridge.AmmoLabel(key) + "，只扣到 " + word + " 发（登记的弹药不够或不在地面、背包、口袋里）");
                    break;
                case BookSay.ItemsSettled: ProbeLog.Line("[消耗] " + (ItemKind)key + " 用掉 " + n + "，扣掉了 " + word); break;
                case BookSay.RoundsSettled: ProbeLog.Line("[消耗] " + GameBridge.AmmoLabel(key) + " 用掉 " + n + " 发，扣掉了 " + word + " 发"); break;
            }
        }

        private static string Found(GameItem item, int n) { return "[装备] 搜到 " + item.identifier + "（" + item.name + "，uniqueId " + item.uniqueId + "）×" + n; }
    }
}
