using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {

        internal static GameItem ParentOf(GameItem it)
        {
            try { return it != null && it.parentInventory != null ? it.parentInventory.GetParentItem() : null; }
            catch (Exception) { return null; }
        }





        private sealed class EndHost : IEndHost<GameItem>
        {
            private readonly Dictionary<GameItem, string> _origins = new Dictionary<GameItem, string>();
            private List<HandOption> _guns = new List<HandOption>();

            public PlaceQuery<GameItem> Ask(PlaceRule rule) { return ItemPlaces.Ask(rule); }
            public GameItem Parent(GameItem item) { return ParentOf(item); }
            public GameItem Top(GameItem item) { return ItemPlaces.Top(item); }
            public List<GameItem> Kids(GameItem item, string why) { return GameBridge.Kids(item, why); }

            public GameItem Bag()
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                return e != null && e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            }

            public GameItem ChosenBag() { return EmporiumEntry.Instance != null ? EmporiumEntry.Instance.selectedBackpack : null; }
            public bool Pass(GameItem item) { return Sites.IsTripItem(item.identifier); }
            public bool Keepsake(GameItem item) { return NightRun.Keepsake.Is(item); }
            public bool AuthorKeeps(GameItem item) { return ModRegistry.Keeps(item); }
            public bool Box(GameItem item) { return item.IsTag("CONTAINER_TAG") || item.IsTag("BACKPACK_TAG"); }

            public bool LeftInBox(GameItem item) { return LootWindow.Kept(item) || LootWindow.Holds(item); }
            public List<GameItem> BoxLeft() { return LootWindow.LeftItems(); }
            public List<GameItem> LeftBehind() { return AllyGear.Left(); }
            public List<GameItem> Fixed() { return _trip.Fixed.Values.Select(f => f.Item).ToList(); }
            public bool CutOn { get { return Perks.Has(Perks.Cut); } }
            public long Worth(GameItem item) { return GameBridge.Worth(item); }

            public bool Kit(GameItem item) { ItemKind kind; return GameBridge.MedKindOf(item.identifier, out kind) && kind == ItemKind.SurgeryKit; }

            public List<GameItem> Guns()
            {
                _guns = CarriedGuns(PlaceRules.GunCareBack);
                return _guns.ConvertAll(o => o.Item);
            }

            public string Id(GameItem item) { return item.identifier; }
            public string Name(GameItem item) { return HomeReturn.NameOf(item); }

            public void Try(string name, Action act) { ProbeLog.Try(name, act); }


            public void Remember(IReadOnlyList<GameItem> items)
            {
                foreach (GameItem item in items)
                    if (item != null) { string o = null; ProbeLog.Try("倒下：查来历", () => o = GameBridge.OriginOf(item)); _origins[item] = o ?? "来历读不到"; }
            }

            public void Destroy(GameItem item)
            {
                DevFailItem(item);
                item.Destroy();
                _trip.Score.SentGoods.Remove(item);
            }

            public bool Dead(GameItem item) { return DeadItems.IsDead(item); }

            public bool Eject(GameItem item)
            {
                GameInventory inv = item.parentInventory;
                if (inv != null) inv.Expel(item);
                return item.parentInventory == null;
            }

            public HomeKind Send(HomeRoute route, GameItem item, GameItem bag, out string where)
            {
                string id = item.identifier;
                where = null;
                try
                {
                    if (route == HomeRoutes.Keepsake)
                    {
                        GameInventory from = item.parentInventory;

                        return HomeReturn.Send(route, item, x => x.parentInventory == from && x.unitCount > 0, out where);
                    }
                    GameItem up = ParentOf(item);
                    Func<GameItem, bool> stillIn = x => ParentOf(x) == up;
                    HomeReturn.FirstTry inBag = (out string w) =>
                    {
                        w = null;
                        if (bag == null) return false;
                        try { GraphUtils.TryAcceptAll(bag, item, -1); }
                        catch (Exception ex) { ProbeLog.Line("!! [倒下] " + id + " 放进背包出错：" + ex.GetType().Name + ": " + ex.Message); }
                        if (stillIn(item)) return false;
                        w = bag.identifier;
                        return true;
                    };
                    return HomeReturn.Send(route, item, stillIn, out where, inBag);
                }
                catch (Exception ex)
                {
                    ProbeLog.Line((route == HomeRoutes.Keepsake ? "!! [倒下不丢] " : "!! [倒下] ") + id + " 送回店出错：" + ex.GetType().Name + ": " + ex.Message);
                    where = null;
                    return HomeKind.Lost;
                }
            }

            public bool Spill(GameItem item) { return CutSpill(item); }
            public void ForgetStashed(GameItem item) { ForgetStashedLoot(item); LootWindow.Unkeep(item); }
            public int DropStashed(string why) { return RoomGround.DropAll(why); }





            public void WriteCare(IReadOnlyList<int> which)
            {
                _end.CareGuns.Clear();
                foreach (int i in which) _end.CareGuns.Add(_guns[i]);
                if (_devRoute || DevInspect.Running || DevAutoTest.Active)
                    ProbeLog.Line("[保养] 开发用的这一趟不写回保养度（" + (_devRoute ? "开发拼的路线" : "巡检或无人测试") + "）");
                else
                    ProbeLog.Line("[保养] 写回 " + GameBridge.WriteCareBack(_end.CareGuns, Cfg) + " 把枪的保养度");
            }

            public void TakenCleared() { TakenItems.LightTaken = null; }


            public void Say(EndSay what, GameItem item, GameItem other, long n, string id, string word)
            {
                int cut = word != null ? word.LastIndexOf('|') : -1;
                string a = cut < 0 ? word : word.Substring(0, cut), b = cut < 0 ? "" : word.Substring(cut + 1);
                switch (what)
                {
                    case EndSay.PassesTaken: ProbeLog.Line("[安保室] 一趟结束，收走门禁卡 " + n + " 张"); break;
                    case EndSay.AbandonGoods: ProbeLog.Line("[路线] 进过房间后放弃并返回：这一趟搜到的 " + n + " 件不带回"); break;
                    case EndSay.RescueOnGround: ProbeLog.Line("[倒下] 自己的 " + id + " 装在地上的战利品 " + word + " 里，照地上的东西丢掉，不挪"); break;
                    case EndSay.RescueStripped: ProbeLog.Line("[倒下] 自己的 " + id + " 上装着跟着货来的 " + n + " 件，挪之前丢掉"); break;
                    case EndSay.RescueStuck: ProbeLog.Line("!! [倒下] 自己的 " + id + " 从战利品 " + word + " 里挪不出来，跟着一起丢了"); break;
                    case EndSay.Rescued: ProbeLog.Line("[倒下] 自己的 " + id + " 装在战利品 " + a + " 里：挪到 " + b + "，保住"); break;
                    case EndSay.LooseLost: ProbeLog.Line("[倒下] 跟着货来、已经取出来的 " + n + " 件一起丢掉"); break;
                    case EndSay.KeepsakeStuck: ProbeLog.Line("!! [倒下不丢] " + id + " 送不回店里（" + word + "）"); break;
                    case EndSay.KeepsakeSent: ProbeLog.Line("[倒下不丢] " + a + "：" + id + " 送回 " + b); break;
                    case EndSay.TakenHome: DisarmedDid(item, "送回店"); break;
                    case EndSay.TakenGone:
                        ProbeLog.Line("[夺械] 夺走的 " + id + " 没夺回来（" + word + "），销毁");
                        DisarmedDid(item, "销毁");
                        break;
                    case EndSay.NoBag: ProbeLog.Line("[特质] 金蝉脱壳：没有背包"); break;
                    case EndSay.ShedLeft: ProbeLog.Line("[特质] 金蝉脱壳：留下 " + id); break;
                    case EndSay.ShedFailed: ProbeLog.Line("[特质] 金蝉脱壳：销毁 " + id + " 时出错（多半是它的容器已经先没了）: " + word); break;
                    case EndSay.ShedSum: ProbeLog.Line("[特质] 金蝉脱壳：一共留下 " + n + " 件"); break;
                    case EndSay.NoCut: ProbeLog.Line("[特质] 有人抽成：这一趟没有带得回的货"); break;
                    case EndSay.Cut: ProbeLog.Line("[特质] 有人抽成：拿走 " + id + "（" + word + "，值 " + n + "）"); break;
                    case EndSay.AddedLeft: ProbeLog.Line("[整件没了] 里面的 " + id + " 取出来，" + (word == null ? "放到地面" : "地面放不下，送到 " + word)); break;
                    case EndSay.AddedStuck: ProbeLog.Line("!! [整件没了] 里面的 " + id + " 取不出来，跟着一起没了"); break;
                    case EndSay.GearLost:
                    {
                        string from;
                        ProbeLog.Line("[倒下] 丢了 " + id + "（uniqueId " + item.uniqueId + "，" + (_origins.TryGetValue(item, out from) ? from : "来历读不到") + "）");
                        break;
                    }
                    case EndSay.GearFailed: ProbeLog.Line("[倒下] 销毁 " + id + " 时出错（多半是它的容器已经先没了）: " + word); break;
                    case EndSay.DropFailed: ProbeLog.Line("!! [结算] 销毁 " + id + " 时出错：" + word); break;
                    case EndSay.DropStuck: ProbeLog.Line("!! [结算] " + id + " 丢了两次都没丢成，" + (n > 0 ? "从格子里拿出来了，不跟着回店" : "也拿不出来，留在这一趟的账上")); break;
                    case EndSay.LeftLost: ProbeLog.Line("[结算] 留在别的房间，丢了 " + id); break;
                    default: throw new ArgumentOutOfRangeException("what", what, "没写日志的字");
                }
            }
        }
    }
}
