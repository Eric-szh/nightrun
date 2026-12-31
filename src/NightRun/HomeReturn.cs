using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{














    internal static partial class HomeReturn
    {

        public const float NotifyDelay = 1.5f;

        public const int MaxNames = 4;

        private sealed class Spot
        {
            public GameInventory Inv;
            public GridShape Shape;
            public int X, Y;
        }

        private sealed class Entry
        {
            public HomeKind Kind;
            public string Place;
            public readonly List<string> Names = new List<string>();
        }

        private static readonly Dictionary<GameItem, Spot> _spots = new Dictionary<GameItem, Spot>();
        private static readonly List<Entry> _pending = new List<Entry>();
        private static bool _scheduled;
        private static int _token;


        internal static readonly List<string> DevLastLines = new List<string>();

        internal static List<string> DevPending()
        {
            var l = new List<string>();
            foreach (Entry e in _pending) l.Add(e.Kind + " " + e.Place + "：" + string.Join("、", e.Names.ToArray()));
            return l;
        }
        internal static int DevSpotCount { get { return _spots.Count; } }

        internal static List<GameInventory> DevSpotInvs() { var l = new List<GameInventory>(); foreach (Spot sp in _spots.Values) if (sp.Inv != null && !l.Contains(sp.Inv)) l.Add(sp.Inv); return l; }
        internal static bool DevHasSpot(GameItem it) { return it != null && _spots.ContainsKey(it); }





        internal static string DevOccupy(string fillId, List<GameItem> sink)
        {
            var sb = new System.Text.StringBuilder();
            foreach (KeyValuePair<GameItem, Spot> kv in new List<KeyValuePair<GameItem, Spot>>(_spots))
            {
                GameItem it = kv.Key; Spot s = kv.Value;
                string name = it != null ? NameOf(it) : "?";
                if (s.Inv == null || s.Shape == null) { sb.Append(name).Append(" → 没记库存或形状\n"); continue; }
                string place = PlaceName(s.Inv);
                GameItem f = ModHelper.SpawnItem(fillId);
                if (f == null) { sb.Append(name).Append(" → ").Append(place).Append(" 填充物生成失败\n"); continue; }
                if (!TryPlaceAt(f, s.Inv, s.Shape, 1, "[fillstore]")) sb.Append("（原格子已有东西或放不下，填充物没放）");
                if (f.parentInventory != null) sink.Add(f);
                else if (f.unitCount > 0) f.Destroy();
                int cells = 0, covered = 0;
                var who = new List<string>();
                for (int gx = s.Shape.minX; gx <= s.Shape.maxX; gx++)
                    for (int gy = s.Shape.minY; gy <= s.Shape.maxY; gy++)
                    {
                        if (s.Shape.Get(gx, gy) == 0) continue;
                        cells++;
                        GameItem occ = null;
                        foreach (GameItem c in s.Inv.childItems)
                            if (c != null && c != it && c.modifiedShape != null && c.modifiedShape.Intersects(gx, gy)) { occ = c; break; }
                        if (occ != null) { covered++; string on = occ.identifier + "@(" + occ.modifiedShape.minX + "," + occ.modifiedShape.minY + ")"; if (!who.Contains(on)) who.Add(on); }
                    }
                sb.Append(name).Append(" → ").Append(place).Append(" (").Append(s.Shape.minX).Append(',').Append(s.Shape.minY).Append(") 占住了 ")
                  .Append(cells > 0 && covered == cells).Append("（").Append(covered).Append('/').Append(cells).Append(" 格），占它的是 ")
                  .Append(who.Count == 0 ? "（没人）" : string.Join("、", who.ToArray())).Append('\n');
            }
            if (sb.Length == 0) sb.Append("没有记着原处的东西（要先把库存里的东西拿出来）\n");
            return sb.ToString();
        }




        public static void Remember(GameItem it)
        {
            if (it == null) return;
            GameInventory inv = it.parentInventory;
            if (inv == null) return;
            _spots[it] = new Spot { Inv = inv, Shape = it.modifiedShape, X = StoreShelf.PosX(it), Y = StoreShelf.PosY(it) };
        }


        public static void Forget(GameItem it)
        {
            if (it != null) _spots.Remove(it);
        }


        public static bool TryGetOrigin(GameItem it, out GameInventory inv, out GridShape shape)
        {
            Spot s;
            inv = null; shape = null;
            if (it == null || !_spots.TryGetValue(it, out s) || s.Inv == null) return false;
            inv = s.Inv; shape = s.Shape;
            return true;
        }







        internal static string WhyNotHome(GameInventory inv, GameItem it)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (inv == null || e == null) return "没有了";
            for (int d = 0; d < 32; d++)
            {
                GameItem owner = inv.GetParentItem();
                if (owner == null)
                    return inv == (GameInventory)e.invElement || inv == (GameInventory)e.backInvinvElement || inv == (GameInventory)e.backInvinvElementCounter
                        || inv == (GameInventory)e.showcaseElement || inv == (GameInventory)e.hiddenElement ? null : "不在店里，也不在身上";
                if (owner == it) return "在它自己里面";
                if (DeadItems.IsDead(owner)) return "的 " + owner.identifier + " 已经没了";
                if (owner.parentInventory == null) return "的 " + owner.identifier + " 不在任何格子里（留在别的房间、被拿走了）";
                if (ItemPlaces.Is(PlaceRules.ReturnSpot, owner)) return CycleFree(owner, it) ? null : "在它自己里面";
                if (ItemPlaces.Is(PlaceRules.OwnerOnGround, owner)) return "的 " + owner.identifier + " 在地面上（扔了）";
                inv = owner.parentInventory;
            }
            return "套得太深";
        }


        private static bool CycleFree(GameItem owner, GameItem it)
        {
            for (int d = 0; owner != null && d < 32; d++)
            {
                if (owner == it) return false;
                owner = owner.parentInventory != null ? owner.parentInventory.GetParentItem() : null;
            }
            return true;
        }


        public static GameInventory SameIdOrigin(GameItem it)
        {
            if (it == null) return null;
            foreach (KeyValuePair<GameItem, Spot> kv in _spots)
                if (kv.Key != it && kv.Key != null && kv.Key.identifier == it.identifier && kv.Value.Inv != null && WhyNotHome(kv.Value.Inv, it) == null) return kv.Value.Inv;
            return null;
        }





        public static bool ReturnGate { get; private set; }
        private static int _gateToken;

        public static void OpenReturnGate()
        {
            ReturnGate = true;
            int t = ++_gateToken;
            ModHelper.Delay(NightRunMod.Id, 2f, () => { if (t == _gateToken) ReturnGate = false; });
        }


        internal static void ShutReturnGate() { ReturnGate = false; ++_gateToken; }


        public static void EndTrip()
        {
            if (_spots.Count > 0) ProbeLog.Line("[回店] 还记着原处、这次没送回的 " + _spots.Count + " 件（丢了、用掉了或原版搬走了），忘掉");
            _spots.Clear();
        }


        public static void Clear()
        {
            _spots.Clear();
            _pending.Clear();
            _scheduled = false;
            _token++;
        }





        public static bool TryOrigin(GameItem it, out string where)
        {
            where = null;
            if (it == null) return false;
            bool refuse = false;
            TryGate("原处", ref refuse);
            if (refuse) { Tried(it, "原处", false); return false; }
            bool done = TryOriginCore(it, out where);
            Tried(it, "原处", done);
            return done;
        }

        private static bool TryOriginCore(GameItem it, out string where)
        {
            where = null;
            Spot s;
            if (!_spots.TryGetValue(it, out s) || s.Inv == null)
            {
                GameInventory same = SameIdOrigin(it);
                if (same == null) return false;
                s = new Spot { Inv = same, X = -1, Y = -1 };
            }
            string why = WhyNotHome(s.Inv, it);
            if (why != null) { ProbeLog.Line("[回店] " + it.identifier + " 原处（" + PlaceName(s.Inv) + "）" + why + "，不放回去，留在现在的地方"); return false; }

            if (s.Shape != null) TryPlaceAt(it, s.Inv, s.Shape, Math.Max(1, it.unitCount), "[回店]");
            bool exact = it.parentInventory == s.Inv && StoreShelf.PosX(it) == s.X && StoreShelf.PosY(it) == s.Y;
            if (it.parentInventory != s.Inv)
            {
                try { GraphUtils.TryAcceptAll(s.Inv, it, -1); }
                catch (Exception e) { ProbeLog.Line("[回店] " + it.identifier + " 放回原库存出错：" + e.GetType().Name + ": " + e.Message); }
            }

            bool merged = it.parentInventory == null && it.unitCount <= 0;
            if (it.parentInventory != s.Inv && !merged) { ProbeLog.Line("[回店] " + it.identifier + " 原处（" + PlaceName(s.Inv) + "）放不下"); return false; }


            if (StoreShelf.IsOpen && !merged) Remember(it);
            else _spots.Remove(it);
            where = PlaceName(s.Inv);
            ProbeLog.Line("[回店] " + it.identifier + (exact ? " 放回了原来的格子" : merged ? " 叠回了原处的同种物品" : " 原格子被占了，放进了原库存的空位") + "：" + where);
            return true;
        }










        internal static bool TryPlaceAt(GameItem it, GameInventory inv, GridShape shape, int n, string tag)
        {
            if (it == null || inv == null || shape == null) return false;
            bool free;
            try
            {


                GridShape target = new GridShapeBuilder(it.modifiedShape).SetTransform(shape);
                free = CellsFree(it, inv, target) && InBounds(inv, target);
                if (!free && CellsFree(it, inv, shape) && InBounds(inv, shape))
                    ProbeLog.Line(tag + " " + it.identifier + " 形状变了（记的 " + shape.globalWidth + "×" + shape.globalHeight + "，现在 " + target.globalWidth + "×" + target.globalHeight + "），原格子放不下");
            }
            catch (Exception e) { ProbeLog.Line(tag + " " + it.identifier + " 查原格子出错：" + e.GetType().Name + ": " + e.Message); return false; }
            if (!free) return false;
            try { new SlotMarker { item = it, inventory = inv, itemGridShape = shape, numTransfer = n }.TryAcceptOnce(n); }
            catch (Exception e) { ProbeLog.Line(tag + " " + it.identifier + " 照原位放回出错：" + e.GetType().Name + ": " + e.Message); return false; }
            return it.parentInventory == inv || it.unitCount <= 0;
        }






        internal static bool InBounds(GameInventory inv, GridShape shape)
        {
            GameGridInventory grid = inv as GameGridInventory;
            if (grid == null) return true;
            GridShape area = grid.inventoryShape;
            if (area == null) return true;
            return shape.FullyIntersects(area, (b, bo) => b != 1 || bo == 0);
        }





        internal static bool CellsFree(GameItem it, GameInventory inv, GridShape shape)
        {
            if (inv.childItems == null) return true;
            bool slot = inv is GameSlotInventory;
            foreach (GameItem c in inv.childItems)
            {
                if (c == null || c == it) continue;
                if (slot) return false;
                if (c.modifiedShape == null) continue;
                if (shape.Intersects(c.modifiedShape, null)) return false;
            }
            return true;
        }







        public static int ReturnCarried()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || _spots.Count == 0) return 0;
            HashSet<GameItem> stashed = RunSession.GroundStashedAll();
            int n = 0, dropped = 0;
            foreach (GameItem it in new List<GameItem>(_spots.Keys))
            {
                if (it == null) continue;
                if (!ItemPlaces.Is(PlaceRules.ReturnSpot, it))
                {
                    if (ItemPlaces.Is(PlaceRules.ShelfOnGround, it) || stashed.Contains(it)) { dropped++; _spots.Remove(it); ProbeLog.Line("[回店] " + it.identifier + " 在地面上（扔了），不放回原处"); }
                    continue;
                }

                if (it.parentInventory == _spots[it].Inv) { _spots.Remove(it); continue; }
                GameItem x = it;
                string where = null;
                bool ok = false;
                string name = NameOf(x);
                ProbeLog.Try("回店：放回原处 " + x.identifier, () => ok = TryOrigin(x, out where));
                if (ok) { NoteName(name, HomeKind.Origin, where); n++; }
            }
            if (n > 0) ProbeLog.Line("[回店] 从库存拿出来的东西放回原处 " + n + " 件");
            if (dropped > 0) ProbeLog.Line("[回店] 从库存拿出来、扔在地上的 " + dropped + " 件不放回，照原版随地面丢掉");
            return n;
        }






        public static string TryStorage(GameItem it, Func<GameItem, bool> stillOut)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || it == null) return null;
            foreach (GameItem bay in new List<GameItem>(e.GetAllOwnedItemsShallow(false)))
            {
                if (bay == null || bay == it || !bay.IsGameItemType("STORAGE")) continue;
                try { GraphUtils.TryAcceptAll(bay, it, -1); }
                catch (Exception ex) { ProbeLog.Line("[回店] " + it.identifier + " 放进 " + bay.identifier + " 出错：" + ex.GetType().Name + ": " + ex.Message); }
                if (!stillOut(it)) return bay.name;
            }
            return null;
        }


        internal delegate bool FirstTry(out string where);





        internal static HomeKind Send(HomeRoute route, GameItem it, Func<GameItem, bool> stillOut, out string where, FirstTry first = null, Action<HomeKind, string> said = null)
        {
            Action<HomeKind> sent = RunSession.Sending(it);
            HomeKind kind = HomeRoutes.Send(route, it, new Hands { StillOut = stillOut, First = first, OnSaid = said }, out where);
            sent(kind);
            return kind;
        }


        private sealed class Hands : IHomeHost<GameItem>
        {
            internal Func<GameItem, bool> StillOut;
            internal FirstTry First;
            internal Action<HomeKind, string> OnSaid;

            public bool InStore { get { return EmporiumEntry.Instance != null; } }

            public bool Try(HomeSpot spot, GameItem it, out string where)
            {
                where = null;
                EmporiumEntry e = EmporiumEntry.Instance;
                switch (spot)
                {
                    case HomeSpot.First: return First != null && First(out where);
                    case HomeSpot.Shop:
                        if (!HomeReturn.Try(it, "店里", StillOut, () => e.TryAddToPlayerInv(it))) return false;
                        where = PlaceName(it.parentInventory);
                        return true;
                    case HomeSpot.Bay:
                    {
                        string bay = null;
                        if (!HomeReturn.Try(it, "储藏区", StillOut, () => bay = TryStorage(it, StillOut)) || bay == null) return false;
                        where = bay;
                        return true;
                    }
                    case HomeSpot.Crate:
                    {

                        string crate = null;
                        if (!HomeReturn.Try(it, "临时储藏区", StillOut, () => crate = OverflowCrate.TryPut(it, StillOut)) || crate == null) return false;
                        where = crate;
                        return true;
                    }
                    default: throw new ArgumentOutOfRangeException("spot", spot, "没写怎么放");
                }
            }

            public string Id(GameItem it) { return it.identifier; }
            public string Name(GameItem it) { return NameOf(it); }
            public void Said(HomeKind kind, string where) { if (OnSaid != null) OnSaid(kind, where); }
            public void Note(string name, HomeKind kind, string where) { NoteName(name, kind, where); }
            public void Nowhere(GameItem it) { ProbeLog.Line("!! [回店] " + it.identifier + " 店里、临时储藏区都放不下"); }
            public void Guard(string name, Action act) { ProbeLog.Try(name, act); }
        }


        private static bool Try(GameItem it, string place, Func<GameItem, bool> stillOut, Action put)
        {
            bool refuse = false;
            TryGate(place, ref refuse);
            if (refuse) { Tried(it, place, false); return false; }
            put();
            bool ok = !stillOut(it);
            Tried(it, place, ok);
            return ok;
        }


        static partial void TryGate(string place, ref bool refuse);

        static partial void Tried(GameItem it, string place, bool ok);







        public static string PlaceName(GameInventory inv)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (inv == null) return Loc.T("nightrun.home.place_store");
            if (e != null)
            {
                if (inv == (GameInventory)e.backInvinvElement) return Loc.T("nightrun.home.place_back_counter");
                if (inv == (GameInventory)e.invElement) return Loc.T("nightrun.home.place_inventory");
                if (inv == (GameInventory)e.showcaseElement) return Loc.T("nightrun.home.place_display_case");
                if (inv == (GameInventory)e.afterhourPocketSlotInvBackpack) return Loc.T("nightrun.tip.where_backpack");
                if (inv == (GameInventory)e.afterhourPocketSlotInvLeft) return Loc.T("nightrun.tip.where_pocket1");
                if (inv == (GameInventory)e.afterhourPocketSlotInvRight) return Loc.T("nightrun.tip.where_pocket2");
            }
            GameItem up = null;
            try { up = inv.GetParentItem(); } catch (Exception) { }
            if (up != null && !string.IsNullOrEmpty(up.name)) return up.name;
            return Loc.T("nightrun.home.place_store");
        }




        public static string NameOf(GameItem it)
        {
            if (it == null) return "";
            string name = it.name;
            if (string.IsNullOrEmpty(name)) name = it.identifier;
            int units = 1;
            try { units = it.unitCount; } catch (Exception) { }
            return units > 1 ? Loc.T("nightrun.home.stack", name, units) : name;
        }


        public static void Note(GameItem it, HomeKind kind, string place)
        {
            if (it == null) return;
            NoteName(NameOf(it), kind, place);
        }

        public static void NoteName(string name, HomeKind kind, string place)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (place == null) place = "";
            Entry en = _pending.Find(x => x.Kind == kind && x.Place == place);
            if (en == null) { en = new Entry { Kind = kind, Place = place }; _pending.Add(en); }
            en.Names.Add(name);
            ProbeLog.Line("[回店] 记一笔：" + name + " → " + kind + " " + place);
            Noted(kind, place, name);
            Schedule();
        }


        public static void NoteText(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            _pending.Add(new Entry { Kind = HomeKind.Text, Place = text });
            ProbeLog.Line("[回店] 记一笔：" + text);
            Noted(HomeKind.Text, text, null);
            Schedule();
        }

        private static void Schedule()
        {
            if (_scheduled) return;
            _scheduled = true;
            int token = ++_token;
            ModHelper.Delay(NightRunMod.Id, NotifyDelay, () => ProbeLog.Try("回店提示条", () => Flush(token)));
        }


        internal static void DevFlushNow() { _scheduled = false; Flush(_token); }


        private static string Sentence(HomeKind kind, string list, string place)
        {
            switch (kind)
            {
                case HomeKind.Origin: return Loc.T("nightrun.home.origin", list, place);
                case HomeKind.Store: return Loc.T("nightrun.home.store", list, place);
                case HomeKind.Crate: return Loc.T("nightrun.home.crate", list, place);
                case HomeKind.Moved: return Loc.T("nightrun.home.moved", list, place);
                case HomeKind.Text: return place;
                default: return Loc.T("nightrun.home.lost", list);
            }
        }


        static partial void Noted(HomeKind kind, string place, string name);

        private static void Flush(int token)
        {
            if (token != _token) return;
            _scheduled = false;
            if (_pending.Count == 0) return;
            DevLastLines.Clear();
            string sep = Loc.T("nightrun.run.list_sep");
            foreach (Entry en in _pending)
            {
                string list = en.Names.Count <= MaxNames ? string.Join(sep, en.Names.ToArray())
                    : Loc.T("nightrun.home.more", string.Join(sep, en.Names.GetRange(0, MaxNames).ToArray()), en.Names.Count);
                string text = Sentence(en.Kind, list, en.Place);
                bool bad = en.Kind == HomeKind.Lost;
                DevLastLines.Add(text);
                try
                {
                    ProbeLog.Line("[回店] 提示条：" + text);
                    Toast.Show(text, bad);
                }
                catch (Exception e) { ProbeLog.Line("!! [回店] 弹提示条出错：" + e.GetType().Name + ": " + e.Message); }
            }
            _pending.Clear();
            ProbeLog.Flush();
        }
    }
}
