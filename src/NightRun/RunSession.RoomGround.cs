using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




























    internal static partial class RunSession
    {

        internal static int DevGroundLossPct = -1;

        internal static HashSet<GameItem> DevGroundLoseOnly;

        internal static readonly List<string> DevGroundLastLost = new List<string>();
        internal static int DevGroundStashed(int room) { return RoomGround.Rooms.Count(room); }
        internal static int DevGroundRoom { get { return RoomGround.Owner; } }

        internal static void DevMarkMachine(GameItem it, string id) { if (it != null) _trip.Machines[it] = id; }

        internal static void DevGroundHome()
        {
            ProbeLog.Try("送回没带走的预设物品", () => HomeSteps.Only(HomeStep.Strays));
            ProbeLog.Try("送回奇物机器", () => HomeSteps.Only(HomeStep.Machines));
            ProbeLog.Try("各房间地面上的", () => RoomGround.DropAll("开发：当作回店"));
            RoomGround.Forget();
        }


        internal static int DevBigLossPct = -1;

        internal static bool DevBigForceRoll;

        internal static int DevNodeId { get { return _rooms.BigRoomOf(RoomCapture.From); } }
        internal static int DevBigLeftCount(int room) { return RoomGround.BigLeft.Count(room); }
        internal static int DevBigHereCount { get { return RoomGround.BigHere.Count; } }
        internal static readonly List<string> DevBigLastLost = new List<string>();


        internal static bool GroundStashed(GameItem item) { return RoomGround.Stashed(item); }

        internal static List<GameItem> GroundStashedTops() { return RoomGround.StashedTops(); }

        internal static HashSet<GameItem> GroundStashedAll() { return RoomGround.StashedAll(); }

        private static void ForgetStashedLoot(GameItem it) { RoomGround.ForgetLoot(it); }





        internal static class RoomGround
        {
            internal static readonly RoomStash<GameItem> Rooms = new RoomStash<GameItem>();

            internal static readonly Dictionary<GameItem, GridShape> Spots = new Dictionary<GameItem, GridShape>();

            internal static int Owner = -1;

            internal static Route Route;

            internal static readonly RoomStash<GameItem> BigLeft = new RoomStash<GameItem>();
            internal static readonly Dictionary<GameItem, GunDrop> BigDrops = new Dictionary<GameItem, GunDrop>();

            internal static readonly List<GameItem> BigHere = new List<GameItem>();

            internal static int BigEntering = -1;

            internal static bool Stashed(GameItem item)
            {
                return item != null && item.parentInventory == null && Rooms.Contains(item);
            }

            internal static List<GameItem> StashedTops()
            {
                var tops = new List<GameItem>();
                foreach (GameItem t in Rooms.All()) if (Stashed(t)) tops.Add(t);
                return tops;
            }

            internal static HashSet<GameItem> StashedAll()
            {
                var set = new HashSet<GameItem>();
                foreach (GameItem t in StashedTops())
                {
                    set.Add(t);
                    foreach (GameItem c in GameBridge.Kids(t, "房间地面存着的")) if (c != null) set.Add(c);
                }
                return set;
            }





            private static bool Off { get { return NightRunMod.Dev && DevInspect.Running && DevInspect.CurrentSuite != "ground" && DevInspect.CurrentSuite != "returnbag"; } }


            internal static void Forget()
            {
                Rooms.Clear();
                Spots.Clear();
                Owner = -1;
                Route = null;
                DevGroundLastLost.Clear();
                ForgetBig();
            }


            internal static void UnstashAll()
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                var back = new List<GameItem>();
                foreach (GameItem it in Rooms.All())
                {
                    if (!Stashed(it) || e == null || e.afterhourInventory == null) continue;
                    GameItem x = it;
                    ProbeLog.Try("放回地面", () => GraphUtils.TryAcceptAll(e.afterhourInventory, x, -1));
                    if (x.parentInventory == null && x.unitCount > 0) { ProbeLog.Line("[地面] " + x.identifier + " 放不回地面，销毁"); ForgetAndDestroy(x); continue; }
                    back.Add(x);
                    back.AddRange(GameBridge.Kids(x, "放回地面"));
                }
                if (back.Count > 0) ProbeLog.Try("放回地面：登记回带着的", () => BookIn(back, BookRules.GroundBack));
                Forget();
            }




            internal static string MoveTo(RouteNode n)
            {
                if (n == null) return "";

                string big = "";
                ProbeLog.Try("房间里留着的比地面大的缴获", () => big = TakeBig(n));
                string ground = MoveGroundOnly(n);
                if (!Off) ProbeLog.Try("卡特尔地上的小垃圾", () => LayCartelJunk(n));
                return ground == "" ? big : big == "" ? ground : Cat(ground, big);
            }

            private static string MoveGroundOnly(RouteNode n)
            {
                if (Off) return "";

                if (Route != null && Route != _route)
                {
                    ProbeLog.Line("[地面] 路线换了：各房间存着的放回地面，从头算");
                    UnstashAll();
                }
                Route = _route;
                if (Owner < 0) { Owner = n.Id; ProbeLog.Line("[地面] 第一间房 #" + n.Id + "：出发时地上的东西归这一间"); return ""; }
                if (Owner == n.Id) { ProbeLog.Line("[地面] 再进 #" + n.Id + "：没去过别的房间，地面不换、不掷"); return ""; }
                int from = Owner;
                ProbeLog.Try("预设：拿到身上的不再记着", () => PrunePulled("离开 #" + from));
                Stash(from);
                Owner = n.Id;
                return Restore(n.Id);
            }


            private static void Stash(int room)
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                if (e == null || e.afterhourInventory == null || e.afterhourInventory.childItems == null) return;
                GameInventory ground = e.afterhourInventory;
                var tops = new List<GameItem>(ground.childItems);
                if (tops.Count == 0) { ProbeLog.Line("[地面] 离开 #" + room + "：地上没东西"); return; }
                var kept = new List<GameItem>();
                bool cells = false;
                foreach (GameItem top in tops)
                {
                    if (top == null) continue;
                    var all = GameBridge.SelfAndKids(top, "地面存进房间");
                    foreach (GameItem x in all)
                    {
                        if (x == null) continue;
                        if (GameBridge.IsCellItem(x)) cells = true;
                        GameItem y = x;
                        ProbeLog.Try("地面存进房间：从带着的里去掉", () => BookOut(y, BookRules.GroundStash, "留在 #" + room + " 的地面上"));
                    }
                    GridShape shape = top.modifiedShape;
                    GameItem t = top;
                    ProbeLog.Try("关上地面物品的内容窗口", () => t.CloseContentWindow(true));
                    bool expelled = false;
                    ProbeLog.Try("从地面拿出来", () => expelled = ground.Expel(t));
                    if (!expelled || t.parentInventory != null)
                    {
                        ProbeLog.Line("!! [地面] " + t.identifier + " 拿不出地面，留在地上");
                        ProbeLog.Try("拿不出地面的登记回去", () => BookIn(all, BookRules.GroundBack));
                        continue;
                    }
                    Spots[t] = shape;
                    kept.Add(t);
                }
                Rooms.Put(room, kept);
                if (cells && _carried != null && _state != null) ProbeLog.Try("地面存进房间：备用电池", () => _carried.Book.Cells(CellRules.GroundStashed));
                ProbeLog.Line("[地面] 离开 #" + room + "：地上 " + kept.Count + " 件存进这一间（现在一共存着 " + Rooms.All().Count + " 件）");
            }


            private static string Restore(int room)
            {
                DevGroundLastLost.Clear();
                List<GameItem> items = Rooms.Take(room);
                if (items.Count == 0) { ProbeLog.Line("[地面] 进 #" + room + "：这一间地上没存东西"); return ""; }
                EmporiumEntry e = EmporiumEntry.Instance;
                if (e == null || e.afterhourInventory == null) return "";
                GameInventory ground = e.afterhourInventory;


                var back = new List<GameItem>();
                foreach (GameItem it in items)
                {
                    if (it == null) continue;
                    GridShape shape;
                    Spots.TryGetValue(it, out shape);
                    Spots.Remove(it);
                    int n = Math.Max(1, it.unitCount);
                    if (shape != null) HomeReturn.TryPlaceAt(it, ground, shape, n, "[地面]");
                    if (it.parentInventory != ground)
                    {
                        GameItem x = it;
                        ProbeLog.Try("放回地面", () => GraphUtils.TryAcceptAll(ground, x, -1));
                    }
                    if (it.parentInventory == ground) { back.Add(it); continue; }
                    if (it.parentInventory == null && it.unitCount <= 0) continue;
                    ProbeLog.Line("!! [地面] " + it.identifier + " 放不回地面，照原版销毁");
                    ForgetAndDestroy(it);
                }


                var pieces = new List<GameItem>();
                var depth = new Dictionary<GameItem, int>();
                foreach (GameItem top in back)
                {
                    pieces.Add(top);
                    depth[top] = 0;
                    foreach (GameItem c in GameBridge.Kids(top, "回房间掷丢失"))
                    {
                        if (c == null || !InContainerGrid(c)) continue;
                        if (!OnlyGridsUp(c, top)) continue;
                        pieces.Add(c);
                        depth[c] = DepthUnder(c, top);
                    }
                }
                var exempt = new List<bool>();
                foreach (GameItem p in pieces) exempt.Add(_trip.Machines.ContainsKey(p));

                int pct = DevGroundLossPct >= 0 ? DevGroundLossPct : ModSettings.GroundLossPct(Cfg.GroundLossPct);
                DevGroundLossPct = -1;
                bool[] lost = RoomStash<GameItem>.Roll(exempt, pct, _rng);
                if (DevGroundLoseOnly != null)
                {
                    for (int i = 0; i < pieces.Count; i++) lost[i] = !exempt[i] && DevGroundLoseOnly.Contains(pieces[i]);
                    DevGroundLoseOnly = null;
                }


                var order = new List<int>();
                for (int i = 0; i < pieces.Count; i++) if (lost[i]) order.Add(i);
                order.Sort((a, c) => depth[pieces[c]].CompareTo(depth[pieces[a]]));
                var names = new List<string>();
                var gone = new HashSet<GameItem>();
                foreach (int i in order)
                {
                    GameItem p = pieces[i];
                    if (gone.Contains(p)) continue;
                    names.Add(HomeReturn.NameOf(p));

                    foreach (GameItem c in new List<GameItem>(GameBridge.Kids(p, "丢了的箱包里面")))
                    {
                        if (c == null || gone.Contains(c) || !InContainerGrid(c) || !OnlyGridsUp(c, p)) continue;
                        if (_trip.Machines.ContainsKey(c))
                        {
                            GameItem m = c;
                            ProbeLog.Try("丢了的箱包里的机器挪到地面", () => GraphUtils.TryAcceptAll(ground, m, -1));
                            if (m.parentInventory == ground) continue;
                        }
                        names.Add(HomeReturn.NameOf(c));
                        MarkGone(c, gone);
                    }
                    MarkGone(p, gone);
                    ForgetAndDestroy(p);
                }


                var alive = new List<GameItem>();
                foreach (GameItem top in back)
                {
                    if (gone.Contains(top)) continue;
                    alive.Add(top);
                    foreach (GameItem c in GameBridge.Kids(top, "回房间登记回带着的")) if (c != null && !gone.Contains(c)) alive.Add(c);
                }
                foreach (GameItem it in ground.childItems != null ? new List<GameItem>(ground.childItems) : new List<GameItem>())
                    if (it != null && !alive.Contains(it) && !gone.Contains(it)) alive.Add(it);
                ProbeLog.Try("地面放回：登记回带着的", () => BookIn(alive, BookRules.GroundBack));
                if (_carried != null && _state != null) ProbeLog.Try("地面放回：备用电池", () => _carried.Book.Cells(CellRules.GroundBack));

                DevGroundLastLost.AddRange(names);
                ProbeLog.Line("[地面] 回到 #" + room + "：放回 " + back.Count + " 件，掷了 " + (pieces.Count - CountTrue(exempt)) + " 件（" + pct + "%"
                    + (CountTrue(exempt) > 0 ? "，机器 " + CountTrue(exempt) + " 件不掷" : "") + "），丢了 " + names.Count + " 件" + (names.Count > 0 ? "：" + string.Join("、", names.ToArray()) : ""));
                if (names.Count == 0) return "";
                return Loc.T("nightrun.log.ground_lost", string.Join(Loc.T("nightrun.run.list_sep"), names.ToArray()));
            }

            private static int CountTrue(List<bool> l) { int n = 0; foreach (bool b in l) if (b) n++; return n; }

            private static void MarkGone(GameItem p, HashSet<GameItem> gone)
            {
                gone.Add(p);
                foreach (GameItem c in GameBridge.Kids(p, "记已丢")) if (c != null) gone.Add(c);
            }


            private static bool InContainerGrid(GameItem c)
            {
                GameInventory inv = c.parentInventory;
                return inv is GameGridInventory && inv.GetParentItem() != null;
            }


            private static bool OnlyGridsUp(GameItem c, GameItem top)
            {
                GameItem x = c;
                for (int guard = 0; x != null && x != top && guard < 32; guard++)
                {
                    if (!InContainerGrid(x)) return false;
                    x = x.parentInventory.GetParentItem();
                }
                return x == top;
            }

            private static int DepthUnder(GameItem c, GameItem top)
            {
                int d = 0;
                GameItem x = c;
                for (int guard = 0; x != null && x != top && guard < 32; guard++)
                {
                    d++;
                    x = x.parentInventory != null ? x.parentInventory.GetParentItem() : null;
                }
                return d;
            }


            private static void ForgetAndDestroy(GameItem it)
            {
                if (it == null) return;
                var all = GameBridge.SelfAndKids(it, "销毁丢了的");
                foreach (GameItem x in all) if (x != null) { TrashForgetDestroyed(x); _trip.Machines.Remove(x); }
                string id = it.identifier;
                ProbeLog.Try("销毁丢了的 " + id, () => { it.CloseContentWindow(true); it.Destroy(); });
            }





            internal static int DropAll(string why)
            {
                int n = 0;
                foreach (GameItem it in Rooms.All())
                {
                    if (!Stashed(it)) continue;
                    string id = it.identifier;
                    ProbeLog.Try("销毁房间地面上的 " + id, () => it.Destroy());
                    n++;
                }
                if (n > 0 || Rooms.All().Count > 0) ProbeLog.Line("[地面] " + why + "：各房间地上存着的 " + n + " 件照原版丢掉");
                Rooms.Clear();
                Spots.Clear();
                ProbeLog.Try("房间里留着的比地面大的缴获", () => DropBig());
                return n;
            }


            internal static void ForgetLoot(GameItem it)
            {
                if (it != null) Rooms.Remove(it);
            }




            internal static bool KeepBig(GameItem it, bool isGun, GunDrop d, RoomVisit from)
            {
                GameInventory inv = it.parentInventory;
                if (inv != null) ProbeLog.Try("比地面大的缴获拿出缴获窗口", () => inv.Expel(it));
                if (it.parentInventory != null) { ProbeLog.Line("!! [缴获] " + it.identifier + " 拿不出缴获窗口，销毁"); return false; }
                int room = _rooms.BigRoomOf(from);
                if (isGun) BigDrops[it] = d;
                RoomBig("留", room, 1, false);
                if (from != null && room == BigEntering)
                {
                    BigHere.Add(it);
                    ProbeLog.Line("[缴获] " + it.identifier + "（" + it.name + "）比地面大，留在这一间 #" + room + "，离开时放进缴获窗口");
                }
                else
                {
                    BigLeft.Put(room, new[] { it });
                    ProbeLog.Line("[缴获] " + it.identifier + "（" + it.name + "）比地面大，留在 #" + room + "（那间现在留着 " + BigLeft.Count(room) + " 件）");
                }
                return true;
            }





            internal static string TakeBig(RouteNode n)
            {
                DevBigLastLost.Clear();
                bool roll = _rooms.RollBig(n) || DevBigForceRoll;
                DevBigForceRoll = false;
                BigEntering = n.Id;
                List<GameItem> items = BigLeft.Take(n.Id);
                RoomBig("取", n.Id, items.Count, roll);
                if (items.Count == 0) return "";
                int pct = DevBigLossPct >= 0 ? DevBigLossPct : ModSettings.GroundLossPct(Cfg.GroundLossPct);
                DevBigLossPct = -1;
                var exempt = new List<bool>();
                foreach (GameItem it in items) exempt.Add(!roll);
                bool[] lost = RoomStash<GameItem>.Roll(exempt, pct, _rng);
                var names = new List<string>();
                for (int i = 0; i < items.Count; i++)
                {
                    GameItem it = items[i];
                    if (it == null) continue;
                    if (lost[i])
                    {
                        names.Add(HomeReturn.NameOf(it));
                        BigDrops.Remove(it);
                        ProbeLog.Try("销毁丢了的比地面大的缴获", () => it.Destroy());
                        continue;
                    }
                    BigHere.Add(it);
                }
                DevBigLastLost.AddRange(names);
                ProbeLog.Line("[缴获] 进 #" + n.Id + "：留着的比地面大的 " + items.Count + " 件" + (roll ? "，掷了（" + pct + "%）" : "，没离开过，不掷")
                    + "，丢了 " + names.Count + " 件" + (names.Count > 0 ? "：" + string.Join("、", names.ToArray()) : "") + "；离开时放进缴获窗口 " + BigHere.Count + " 件");
                if (names.Count == 0) return "";
                return Loc.T("nightrun.log.ground_lost", string.Join(Loc.T("nightrun.run.list_sep"), names.ToArray()));
            }


            internal static void BigInto(List<GameItem> items, Dictionary<GameItem, GunDrop> guns)
            {
                BigEntering = -1;
                foreach (GameItem it in BigHere)
                {
                    if (it == null) continue;
                    items.Add(it);
                    GunDrop d;
                    if (BigDrops.TryGetValue(it, out d)) { guns[it] = d; BigDrops.Remove(it); }
                    ProbeLog.Line("[缴获] 留在这一间的 " + it.identifier + "（" + it.name + "）放进缴获窗口");
                }
                BigHere.Clear();
            }


            private static int DropBig()
            {
                int n = 0;
                var all = new List<GameItem>(BigLeft.All());
                all.AddRange(BigHere);
                foreach (GameItem it in all)
                {
                    if (it == null || it.parentInventory != null) continue;
                    GameItem x = it;
                    ProbeLog.Try("销毁房间里留着的比地面大的缴获", () => x.Destroy());
                    n++;
                }
                if (n > 0) ProbeLog.Line("[缴获] 房间里留着的比地面大的 " + n + " 件照地面上的东西丢掉");
                ForgetBig();
                return n;
            }


            private static void ForgetBig()
            {
                BigLeft.Clear();
                BigDrops.Clear();
                BigHere.Clear();
                BigEntering = -1;
                DevBigLastLost.Clear();
            }
        }
    }
}
