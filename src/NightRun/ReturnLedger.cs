using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{








    internal static partial class ReturnLedger
    {
        private const float Wait = 4f;

        private const float SettleAfter = 0.05f;

        private class Rec
        {
            public GameItem It;
            public string Id, Name, From;
            public GameInventory At;
        }

        private static EmporiumEntry _settledIn;
        private static Dictionary<string, Dictionary<GameInventory, int>> _units;
        private static readonly HashSet<GameItem> _held = new HashSet<GameItem>();
        private static readonly HashSet<string> _heldIds = new HashSet<string>();


        internal static void PlayerHolds(GameItem it)
        {
            if (it == null || _recs.Count == 0 || !_held.Add(it)) return;
            _heldIds.Add(it.identifier);
        }

        private static readonly List<Rec> _recs = new List<Rec>();
        private static int _token;


        internal static readonly List<string> DevLastLines = new List<string>();


        public static void Begin()
        {
            Reset();
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) { ProbeLog.Line("[去向账] 找不到店（EmporiumEntry），这次不记"); return; }
            var seen = new HashSet<GameItem>();

            ProbeLog.Try("去向账：装备格", () => { foreach (GameItem it in GearWindow.SlotItems()) Add(it, "装备格", seen); });
            ProbeLog.Try("去向账：背包槽、口袋", () =>
            {
                Add(SlotItem(e.afterhourPocketSlotInvBackpack), "背包槽", seen);
                Add(SlotItem(e.afterhourPocketSlotInvLeft), "口袋1", seen);
                Add(SlotItem(e.afterhourPocketSlotInvRight), "口袋2", seen);
            });
            ProbeLog.Try("去向账：别的 mod 的口袋", () => { foreach (GameSlotInventory s in ItemPlaces.ExtraSlots()) Add(SlotItem(s), "别的 mod 的口袋", seen); });
            ProbeLog.Try("去向账：地面", () =>
            {
                if (e.afterhourInventory != null && e.afterhourInventory.childItems != null)
                    foreach (GameItem it in new List<GameItem>(e.afterhourInventory.childItems)) Add(it, "地面", seen);
            });
            ProbeLog.Line("[去向账] 出门时记下 " + _recs.Count + " 件（连背包、枪里装的），" + Wait + " 秒后写每件去了哪");
            int token = ++_token;
            ModHelper.Delay(NightRunMod.Id, SettleAfter, () => ProbeLog.Try("去向账：记放好的位置", () => { if (token == _token) Settle(); }));
#if !NR_RELEASE
            if (DevQuick) { DevWatch(token); return; }
#endif
            ModHelper.Delay(NightRunMod.Id, Wait, () => ProbeLog.Try("去向账", () => { if (token == _token) Finish(); }));
        }






        public static int RescueFallen(string mark = "") { return RescueFallen((it, top) => mark); }


        public static int RescueFallen(Func<GameItem, GameItem, string> markOf)
        {
            int n = 0;
            HashSet<GameItem> stashed = RunSession.GroundStashedAll();
            foreach (Rec r in new List<Rec>(_recs))
            {
                GameItem it = r.It;
                if (it == null || FromGround(r) || DeadItems.IsDead(it) || it.unitCount <= 0) continue;
                GameItem top = it;
                for (int d = 0; d < 32 && top.parentInventory != null; d++)
                {
                    GameItem up = top.parentInventory.GetParentItem();
                    if (up == null) break;
                    top = up;
                }
                if (top.parentInventory != null && !ItemPlaces.Is(PlaceRules.OwnerOnGround, top) && !stashed.Contains(top)) continue;
                GameInventory was = it.parentInventory;
                string where;
                HomeKind kind = HomeReturn.Send(HomeRoutes.Fallen, it, x => x.parentInventory == was && x.unitCount > 0, out where);
                ProbeLog.Line("!! [回店] " + r.Id + " 离开时在" + r.From + "，搬完却在" + (top.parentInventory == null ? "格子外面" : "地上") + (top != it ? "（" + top.identifier + " 里）" : "") + "，捡回店里：" + kind + " " + where + markOf(it, top));
                if (kind != HomeKind.Lost) n++;
            }
            return n;
        }

        private static bool FromGround(Rec r) { return r.From == "地面" || r.From.StartsWith("地面里", StringComparison.Ordinal); }

        private static void Reset()
        {
            _recs.Clear();
            _held.Clear();
            _heldIds.Clear();
            _units = null;
            _settledIn = null;
        }

        private static void Settle()
        {
            _settledIn = EmporiumEntry.Instance;
            if (_settledIn == null) return;
            _held.Clear();
            _heldIds.Clear();
            GameInventory crateInv = OverflowCrate.Inner();
            foreach (Rec r in _recs)
            {
                r.At = null;
                if (Gone(r.It) || (crateInv != null && Within(r.It, crateInv))) continue;
                GameInventory root;
                Chain(r.It, out root);
                if (!IsOutside(root)) r.At = r.It.parentInventory;
            }
            _units = StoreUnits();
        }


        private static Dictionary<string, Dictionary<GameInventory, int>> StoreUnits()
        {
            var all = new Dictionary<string, Dictionary<GameInventory, int>>();
            foreach (Rec r in _recs) if (r.Id != null) all[r.Id] = new Dictionary<GameInventory, int>();
            var seen = new HashSet<GameItem>();
            foreach (GameItem top in new List<GameItem>(_settledIn.GetAllOwnedItemsShallow(false)))
            {
                if (top == null) continue;
                foreach (GameItem it in GameBridge.SelfAndKids(top, "去向账"))
                {
                    Dictionary<GameInventory, int> at;
                    if (it == null || it.parentInventory == null || !seen.Add(it) || !all.TryGetValue(it.identifier, out at)) continue;
                    int n;
                    at.TryGetValue(it.parentInventory, out n);
                    at[it.parentInventory] = n + it.unitCount;
                }
            }
            return all;
        }


        private static GameInventory MovedTo(Rec r, Dictionary<string, Dictionary<GameInventory, int>> now)
        {
            if (r.At == null || _held.Contains(r.It)) return null;
            GameInventory to = null;
            if (!Gone(r.It)) to = r.It.parentInventory;
            else if (now != null && !_heldIds.Contains(r.Id))
            {
                Dictionary<GameInventory, int> before = _units[r.Id];
                foreach (KeyValuePair<GameInventory, int> kv in now[r.Id])
                {
                    int had;
                    before.TryGetValue(kv.Key, out had);
                    if (kv.Value > had) { to = kv.Key; break; }
                }
            }
            if (to == null || to == r.At || HomeReturn.PlaceName(to) == HomeReturn.PlaceName(r.At)) return null;
            return to;
        }


        internal static void DevTrack(GameItem it, string from) { Add(it, from, new HashSet<GameItem>()); }

        internal static void Forget() { Reset(); ++_token; }
        internal static void DevClear() { Forget(); }
        internal static void DevSettleNow() { Settle(); }
        internal static void DevFinishNow() { ++_token; Finish(); }

        private static GameItem SlotItem(GameSlotInventory s) { return s != null ? s.childItem : null; }

        private static void Add(GameItem top, string where, HashSet<GameItem> seen)
        {
            if (top == null) return;
            foreach (GameItem it in GameBridge.SelfAndKids(top, "去向账"))
            {
                if (it == null || !seen.Add(it)) continue;
                _recs.Add(new Rec
                {
                    It = it,
                    Id = it.identifier,
                    Name = HomeReturn.NameOf(it),
                    From = it == top ? where : where + "里的" + top.identifier,
                });
            }
        }

        private static void Finish()
        {
            DevLastLines.Clear();
            int store = 0, crate = 0, ground = 0, gone = 0, outside = 0, moved = 0;

            bool settled = _units != null && _settledIn != null && _settledIn == EmporiumEntry.Instance;
            Dictionary<string, Dictionary<GameInventory, int>> unitsNow = null;
            if (settled) ProbeLog.Try("去向账：数店里现在的份数", () => unitsNow = StoreUnits());
            GameInventory crateInv = OverflowCrate.Inner();
            var counts = new Dictionary<string, int>();
            var order = new List<string>();
            foreach (Rec r in _recs)
            {
                string now;
                try
                {
                    GameInventory to = settled ? MovedTo(r, unitsNow) : null;
                    if (to != null)
                    {
                        moved++;
                        string place = HomeReturn.PlaceName(to);
                        now = "回店放好后被挪走（不是长夜挪的）：" + HomeReturn.PlaceName(r.At) + " → " + place;
                        HomeReturn.NoteName(r.Name, HomeKind.Moved, place);
                    }
                    else if (Gone(r.It))
                    {
                        if (FromGround(r)) { ground++; now = "没了（扔在地上的，照原版回店丢掉）"; }
                        else { gone++; now = "没了（叠进同种的、用掉了、被销毁，或装在没回来的包里；销毁的看上面的 [原版销毁] 行）"; }
                    }
                    else
                    {
                        GameInventory root;
                        now = Chain(r.It, out root);
                        if (IsOutside(root)) { outside++; now = "还在外出的格子里：" + now; }
                        else if (crateInv != null && Within(r.It, crateInv)) { crate++; now = "临时储藏区：" + now; }
                        else store++;
                    }
                }
                catch (Exception ex) { now = "读不出（" + ex.GetType().Name + "）"; }
                string line = r.Id + "（" + r.Name + "）：" + r.From + " → " + now;
                DevLastLines.Add(line);
                int n;
                if (counts.TryGetValue(line, out n)) counts[line] = n + 1;
                else { counts[line] = 1; order.Add(line); }
            }

            foreach (string line in order)
                ProbeLog.Line("[去向账] " + line + (counts[line] > 1 ? "（×" + counts[line] + " 件）" : ""));
            ProbeLog.Line("[去向账] 共 " + _recs.Count + " 件：店里 " + store + "，临时储藏区 " + crate + "，地上照原版丢 " + ground
                + "，不在地上却没了 " + gone + "，还在外出格子里 " + outside + "，回店后被挪走 " + moved);
            Reset();
            ProbeLog.Flush();
        }

        private static bool Gone(GameItem it, int depth = 0)
        {
            if (it == null) return true;
            GameItemElement el = it as GameItemElement;
            if (el != null && el.IsDestroyed()) return true;
            if (it.parentInventory == null || it.unitCount <= 0) return true;

            GameItem up = null;
            try { up = it.parentInventory.GetParentItem(); } catch (Exception) { }
            return up != null && up != it && depth < 12 && Gone(up, depth + 1);
        }


        private static string Chain(GameItem it, out GameInventory root)
        {
            var names = new List<string>();
            GameInventory inv = it.parentInventory;
            root = inv;
            for (int depth = 0; inv != null && depth < 6; depth++)
            {
                root = inv;
                if (names.Count < 3) names.Insert(0, HomeReturn.PlaceName(inv));
                GameItem up = null;
                try { up = inv.GetParentItem(); } catch (Exception) { }
                inv = up != null ? up.parentInventory : null;
            }
            return string.Join(" / ", names.ToArray());
        }

        private static bool Within(GameItem it, GameInventory target)
        {
            GameInventory inv = it.parentInventory;
            for (int depth = 0; inv != null && depth < 6; depth++)
            {
                if (inv == target) return true;
                GameItem up = null;
                try { up = inv.GetParentItem(); } catch (Exception) { }
                inv = up != null ? up.parentInventory : null;
            }
            return false;
        }

        private static bool IsOutside(GameInventory root)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (root == null || e == null) return false;
            if (root == e.afterhourInventory || root == (GameInventory)e.afterhourPocketSlotInvBackpack
                || root == (GameInventory)e.afterhourPocketSlotInvLeft || root == (GameInventory)e.afterhourPocketSlotInvRight) return true;
            return ItemPlaces.ExtraSlot(root);
        }
    }
}
