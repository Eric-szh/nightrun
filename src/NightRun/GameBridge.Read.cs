using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {






        private static readonly HashSet<int> _startSet = new HashSet<int>();





        internal static string OriginOf(GameItem it)
        {
            if (it == null) return "来历未知";
            if (_startSet.Count == 0) return "来历没记（出门时没读过装备）";
            if (_startSet.Contains(it.uniqueId)) return "出门带的";
            try
            {
                GameInventory inv = it.parentInventory;
                for (int depth = 0; inv != null && depth < 12; depth++)
                {
                    GameItem up = inv.GetParentItem();
                    if (up == null) break;
                    if (!_startSet.Contains(up.uniqueId)) return "装在捡来的容器里（" + up.identifier + "）";
                    inv = up.parentInventory;
                }
            }
            catch (Exception) { }
            return "这趟捡的";
        }

        public static Carried Read(RulesConfig cfg)
        {
            var c = new Carried { Cfg = cfg };
            List<GameItem> items = CarriedOwned();
            ProbeLog.Line("[装备] 带出门的物品 " + (items != null ? items.Count : -1) + " 件");
            if (items == null) return c;
            ProbeLog.Try("记出门时带着的东西（看板 552）", () =>
            {

                _startSet.Clear();
                foreach (GameItem s in items) if (s != null) _startSet.Add(s.uniqueId);
                foreach (GameItem s in GearWindow.Items()) if (s != null) _startSet.Add(s.uniqueId);
                ProbeLog.Line("[装备] 出门时带着的东西记了 " + _startSet.Count + " 件（含装在里面的和装备格里的）");
            });

            int bestGun = -1, bestMelee = -1;
            foreach (GameItem item in items)
            {
                if (item == null) continue;

                if (BehindLock(item)) { ProbeLog.Line("[装备] " + item.identifier + " 在锁着的箱子里，不算带着"); continue; }
                string id = item.identifier;
                int count = Math.Max(1, item.unitCount);

                ItemKind kind;
                int ammoKey, units;
                WeaponClass cls;
                LogMixed(item, "出发时带着");
                if (CountOf(item, out kind, out ammoKey, out units))
                {

                    if (ammoKey >= 0)
                    {
                        int have;
                        c.Loadout.Ammo.TryGetValue(ammoKey, out have);
                        c.Loadout.Ammo[ammoKey] = have + units;
                        Stack(c.AmmoStacks, ammoKey).Add(item);
                    }
                    else
                    {
                        c.Loadout.Items[(int)kind] += units;
                        Stack(c.ItemStacks, kind).Add(item);
                    }
                }
                else if (IsGunItem(item))
                {


                    WeaponSpec w = GunSpec(item, cfg, items);
                    if (w.CaliberUnadapted) ProbeLog.Line("[装备] " + id + "：口径 " + w.Caliber + " 未适配，按 10 毫米计");
                    else if (!Calibers.IsBuiltin(w.Caliber)) ProbeLog.Line("[装备] " + id + "：口径 " + w.Caliber + " 用挂的数（伤害 " + w.Damage + "、枪声 " + w.Noise + "、最远 " + w.RangeMax + "、每格掉命中 " + w.FalloffPerCell + "）");
                    c.Options.Add(new HandOption
                    {
                        Item = item, Name = item.name, Held = HeldItem.Of(w), CareAtStart = w.Care,
                        Detail = GunDetail(w)
                    });
                    int i = c.Options.Count - 1;
                    if (bestGun < 0 || item.unitValue > c.Options[bestGun].Item.unitValue) bestGun = i;
                    ProbeLog.Line("[装备] 能拿的 #" + i + " " + id + "：口径 " + w.Caliber + " 命中 " + w.HitPct + " 一次 "
                        + w.ShotsPerAction + " 发 弹匣 " + w.Magazine + " 卡壳千分之 " + w.JamPermille + (w.TacticalLight ? " 装了战术灯" : "") + (w.RedDot ? " 装了红点" : "")
                        + "；保养度千分之 " + w.Care + "（uniqueId " + item.uniqueId + "，可修复性 " + w.Repairability + "，含保养卡壳千分之 " + Weapons.JamChance(w, cfg) + "）");
                }
                else if (TryMeleeClass(item, out cls))
                {
                    WeaponSpec w = OreUse.MeleeSpec(item, cfg);
                    c.Options.Add(new HandOption
                    {
                        Item = item, Name = item.name, Held = HeldItem.Of(w),
                        Detail = MeleeDetail(w)
                    });
                    int i = c.Options.Count - 1;
                    if (bestMelee < 0 || w.Damage > c.Options[bestMelee].Held.Weapon.Damage
                        || (w.Damage == c.Options[bestMelee].Held.Weapon.Damage && item.unitValue > c.Options[bestMelee].Item.unitValue))
                        bestMelee = i;
                    ProbeLog.Line("[装备] 能拿的 #" + i + " " + id + "：" + ClassName(cls) + " 伤害 " + w.Damage
                        + (MeleeDefs.Of(id) == null ? "（别的 mod 的近战武器，特效 " + MeleeFxTable.Names(w.Fx) + "）" : ""));
                }
                else if (id == "flashlight")
                {
                    c.Options.Add(new HandOption { Item = item, Name = item.name, Held = HeldItem.Flashlight(), Detail = Loc.T("nightrun.tip.hand_light") });
                    ProbeLog.Line("[装备] 能拿的 #" + (c.Options.Count - 1) + " flashlight");
                }
                else if (id == Abilities.RiotShieldId)
                {
                    c.Options.Add(new HandOption { Item = item, Name = item.name, Held = HeldItem.Shield(), Detail = Loc.T("nightrun.tip.hand_shield") });
                    ProbeLog.Line("[装备] 能拿的 #" + (c.Options.Count - 1) + " " + id);
                }
            }


            foreach (HandOption o in c.Options)
                if (o.Held != null && o.Held.Weapon != null && o.Held.Weapon.IsGun)
                {
                    o.Held.Rounds = AmmoKeys.Initial(c.Loadout.Ammo, o.Held.Weapon.Caliber);
                    ProbeLog.Line("[装备] " + o.Name + " 弹匣里装的是" + AmmoKeys.Name(o.Held.Rounds));
                }
            var ammoLine = new System.Text.StringBuilder();
            foreach (KeyValuePair<int, int> kv in c.Loadout.Ammo) ammoLine.Append(" " + AmmoLabel(kv.Key) + " " + kv.Value + " 发");
            ProbeLog.Line("[装备] 备弹" + (ammoLine.Length > 0 ? ammoLine.ToString() : " 没有"));



            c.Left = -1;
            c.Right = -1;
            ProbeLog.Line("[装备] 最好的枪 #" + bestGun + "，最好的近战 #" + bestMelee + "（只是记录，不自动拿）");
            c.ApplyHands(c.Loadout);
            ProbeLog.Line("[装备] 默认：左手 " + c.LeftName + "，右手 " + c.RightName + "；一共 " + c.Options.Count + " 件能拿在手上");

            Array.Copy(c.Loadout.Items, c.ItemsAtStart, ItemKinds.Count);
            foreach (KeyValuePair<int, int> kv in c.Loadout.Ammo) c.AmmoAtStart[kv.Key] = kv.Value;

            foreach (HandOption o in c.Options) FillCell(o, cfg);
            RefreshCells(c, c.Loadout, "出发时");
            ProbeLog.Line("[装备] 基础绷带 " + c.Loadout.Items[0] + " 止血绷带 " + c.Loadout.Items[1] + " 药膏绷带 "
                + c.Loadout.Items[2] + " 嗅盐 " + c.Loadout.Items[3] + " 吃的 " + c.Loadout.Items[4] + " 喝的 " + c.Loadout.Items[5]);
            var more = new System.Text.StringBuilder();
            for (int k = (int)ItemKind.BloodBag; k < ItemKinds.Count; k++) more.Append(" " + ItemKinds.Name((ItemKind)k) + " " + c.Loadout.Items[k]);
            ProbeLog.Line("[装备]" + more);
            return c;
        }







        public sealed class PresetEntry
        {
            public string Id;
            public int Count;
            public int Slot = -1;
        }


        private static int GearIndexOf(GameItem item)
        {
            for (int i = 0; i < GearWindow.DevSlotCount; i++) if (GearWindow.ItemIn(i) == item) return i;
            return -1;
        }





        public static List<PresetEntry> CarriedEntries()
        {
            var list = new List<PresetEntry>();
            if (EmporiumEntry.Instance == null) return list;
            var all = new List<GameItem>(EmporiumEntry.Instance.GetAllAfterhourOwnedItems());
            foreach (GameItem g in GearWindow.Items()) if (!all.Contains(g)) all.Add(g);

            List<GameItem> stored = GearWindow.StoredItems();
            foreach (GameItem s in stored) if (!all.Contains(s)) all.Add(s);
            var inner = new HashSet<GameItem>();
            foreach (GameItem item in all)
            {
                if (item == null || item.IsTag("BACKPACK_TAG")) continue;
                foreach (GameItem child in item.FindAllChildItems()) inner.Add(child);
            }
            foreach (GameItem s in stored) inner.Remove(s);
            foreach (GameItem item in all)
            {
                if (item == null || item.IsTag("BACKPACK_TAG") || inner.Contains(item) || !OnBody(item)) continue;
                int slot = GearIndexOf(item);
                int n = Math.Max(1, item.unitCount);
                PresetEntry same = null;
                if (slot < 0) foreach (PresetEntry e in list) if (e.Slot < 0 && e.Id == item.identifier) { same = e; break; }
                if (same != null) same.Count += n;
                else list.Add(new PresetEntry { Id = item.identifier, Count = n, Slot = slot });
            }
            return list;
        }


        public static string EncodeEntries(List<PresetEntry> entries)
        {
            var sb = new System.Text.StringBuilder();
            foreach (PresetEntry e in entries)
            {
                if (e.Count <= 0 || e.Id.IndexOf(';') >= 0 || e.Id.IndexOf('=') >= 0 || e.Id.IndexOf('@') >= 0) continue;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(e.Id).Append('=').Append(e.Count);
                if (e.Slot >= 0) sb.Append('@').Append(e.Slot);
            }
            return sb.ToString();
        }

        public static List<PresetEntry> DecodeEntries(string text)
        {
            var list = new List<PresetEntry>();
            if (string.IsNullOrEmpty(text)) return list;
            foreach (string part in text.Split(';'))
            {
                int eq = part.LastIndexOf('=');
                if (eq <= 0) continue;
                string tail = part.Substring(eq + 1);
                int slot = -1;
                int at = tail.IndexOf('@');
                if (at >= 0)
                {
                    if (!int.TryParse(tail.Substring(at + 1), out slot)) slot = -1;
                    tail = tail.Substring(0, at);
                }
                int n;
                if (!int.TryParse(tail, out n) || n <= 0) continue;
                list.Add(new PresetEntry { Id = part.Substring(0, eq), Count = n, Slot = slot });
            }
            return list;
        }


        public static List<PresetEntry> StillNeeded(List<PresetEntry> want)
        {
            var have = new Dictionary<string, int>();
            foreach (PresetEntry e in CarriedEntries())
            {
                int h;
                have.TryGetValue(e.Id, out h);
                have[e.Id] = h + e.Count;
            }
            var need = new List<PresetEntry>();
            foreach (PresetEntry e in want)
            {
                int h;
                have.TryGetValue(e.Id, out h);
                int use = Math.Min(h, e.Count);
                if (use > 0) have[e.Id] = h - use;
                if (e.Count - use > 0) need.Add(new PresetEntry { Id = e.Id, Count = e.Count - use, Slot = e.Slot });
            }
            return need;
        }






        public static int PullLoadout(List<PresetEntry> want, List<string> notFound, List<string> noRoom)
        {
            EmporiumEntry store = EmporiumEntry.Instance;
            if (store == null) return 0;
            List<PresetEntry> need = StillNeeded(want);
            need.Sort((a, b) => (b.Slot >= 0 ? 1 : 0).CompareTo(a.Slot >= 0 ? 1 : 0));
            var used = new HashSet<GameItem>();
            int got = 0;
            bool full = false;
            foreach (PresetEntry e in need)
            {
                string name = VanillaItemName(e.Id) ?? e.Id;
                if (full) { noRoom.Add(name); continue; }
                int left = e.Count;
                int placed = 0;
                foreach (GameItem item in StoreShelf.InMain(store))
                {
                    if (left <= 0 || full) break;
                    if (item == null || item.identifier != e.Id || item.IsTag("BACKPACK_TAG") || used.Contains(item) || OnBody(item)) continue;
                    if (!UnderStore(store, item) || GearCase.Inside(item)) continue;
                    if (!string.IsNullOrEmpty(item.name)) name = item.name;
                    int units = Math.Max(1, item.unitCount);
                    string where;
                    if (!PlaceOnBody(item, e.Slot, out where))
                    {
                        ProbeLog.Line("[预设] " + e.Id + " 放不下：" + where);
                        full = true;
                        break;
                    }
                    used.Add(item);
                    left -= units;
                    placed++;
                    ProbeLog.Line("[预设] 从库存拿来 " + e.Id + " ×" + units + " → " + where);
                }
                if (placed > 0) got++;
                if (full) { noRoom.Add(name); continue; }
                if (left > 0) { notFound.Add(name); ProbeLog.Line("[预设] 库存里没有够的：" + e.Id + " 还差 " + left); }
            }
            return got;
        }


        private static bool UnderStore(EmporiumEntry store, GameItem it)
        {
            GameInventory inv = it.parentInventory;
            for (int d = 0; inv != null && d < 12; d++)
            {
                if (inv == (GameInventory)store.invElement) return true;
                GameItem owner = inv.GetParentItem();
                if (owner == null) return false;
                inv = owner.parentInventory;
            }
            return false;
        }


        internal static bool PlaceOnBody(GameItem item, int slot, out string where)
        {
            where = "";
            EmporiumEntry e = EmporiumEntry.Instance;
            StoreShelf.TakeOut(item);
            if (slot >= 0 && GearWindow.PutInSlot(slot, item)) { where = "装备格 " + slot; return true; }
            GameItem pack = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            if (pack != null && GraphUtils.TryAcceptAll(pack, item, -1) <= 0) { where = "背包"; return true; }
            foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                if (pocket != null && pocket.childItem == null) { pocket.TryAcceptAll(item); if (pocket.childItem == item) { where = "口袋"; return true; } }
            StoreShelf.PutBack(item);
            where = "背包口袋都满了";
            return false;
        }







        public static void ReturnStrays(List<GameItem> pulled)
        {
            EmporiumEntry store = EmporiumEntry.Instance;
            if (store == null || pulled == null) return;

            Func<GameItem, bool> onGround = it => store.afterhourInventory.childItems.Contains(it) || RunSession.GroundStashed(it);

            foreach (GameItem item in new List<GameItem>(pulled))
            {
                if (item == null || !onGround(item)) continue;
                string id = item.identifier, name = HomeReturn.NameOf(item), where;

                HomeReturn.Kind kind;
                if (HomeReturn.TryOrigin(item, out where)) kind = HomeReturn.Kind.Origin;
                else kind = HomeReturn.SendToStore(item, onGround, true, out where);
                HomeReturn.NoteName(name, kind, where);
                ProbeLog.Line("[预设] 地面上没带走的 " + id + (kind == HomeReturn.Kind.Lost ? " 送不回店里（店里放不下）" : " 已送走（" + kind + "）：" + where));
                if (kind != HomeReturn.Kind.Lost) pulled.Remove(item);
            }
        }

        private static bool _tipFailed;
    }
}
