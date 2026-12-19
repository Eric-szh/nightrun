using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{












    internal static partial class KnifeSlots
    {
        private sealed class Entry
        {
            public string Id;
            public int Slots;
            public Func<GameItem> Orig;
            public Func<GameItem> Wrapped;
        }

        private static readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>();
        private static ModItemDirectory _dir;


        internal static bool Night { get { return RunSession.Active && RunSession.LocationId != null; } }
        private static bool _loggedMade, _loggedFail;
        private static int _retries;


        internal static Dictionary<string, int> Targets(RulesConfig c)
        {
            var d = new Dictionary<string, int>();
            foreach (MeleeItemDef m in MeleeDefs.Vanilla)
            {
                if (m.Id == MeleeDefs.StunBatonId) continue;
                int n = MeleeDefs.ModSlotsOf(m.Id, m.Class, m.Fx, m.Price, MeleeCondition.Excellent, c);
                if (n > 0) d[m.Id] = n;
            }
            return d;
        }


        internal static bool IsKnife(GameItem item)
        {
            if (item == null || item.contentWindow == null) return false;
            return _entries.ContainsKey(item.identifier) || _built.ContainsKey(item.contentWindow);
        }



        private static bool HasDir { get { return !ReferenceEquals(_dir, null); } }


        public static void OnDirectoryInit(ModItemDirectory dir)
        {
            _dir = dir;
            _retries = 0;
            if (InstallAll("物品目录初始化")) return;
            Retry();
        }

        private static bool InstallAll(string when)
        {
            bool all = true;
            foreach (KeyValuePair<string, int> t in Targets(RunSession.Config)) all &= Install(t.Key, t.Value, when);
            InstallForeign(when);
            return all;
        }

        private static bool Installed(string id)
        {
            Entry e;
            return _entries.TryGetValue(id, out e) && e.Wrapped != null && DirectoryMaster.GetFactory<GameItem>(id) == e.Wrapped;
        }

        private static void Retry()
        {
            if (_retries >= 2) { ProbeLog.Line("!! [刀改装槽] 两次重试都没把创建函数全换上，没换上的刀照原版没有改装槽"); ProbeLog.Flush(); return; }
            float delay = _retries == 0 ? 0.01f : 1f;
            _retries++;
            ModHelper.Delay(NightRunMod.Id, delay, () => ProbeLog.Try("刀改装槽：重试", () =>
            {
                bool before = true;
                foreach (string id in Targets(RunSession.Config).Keys) before &= Installed(id);
                if (before) { ProbeLog.Flush(); return; }
                bool ok = InstallAll("重试 " + _retries);
                ProbeLog.Try("刀改装槽：补槽", () => PatchLoaded("重试 " + _retries + " 换上后"));
                if (!ok) Retry();
                ProbeLog.Flush();
            }));
        }

        private static bool Install(string id, int slots, string when)
        {
            if (!HasDir) return false;
            Func<GameItem> cur = DirectoryMaster.GetFactory<GameItem>(id);
            if (cur == null) { ProbeLog.Line("[刀改装槽] " + when + "：目录里还没有 " + id + " 的创建函数"); return false; }
            Entry e;
            if (_entries.TryGetValue(id, out e) && e.Wrapped != null && cur == e.Wrapped) return true;
            e = new Entry { Id = id, Slots = slots, Orig = cur };
            Entry captured = e;
            e.Wrapped = () => Make(captured);
            _entries[id] = e;
            for (int i = 0; i < 8 && DirectoryMaster.Remove<GameItem>(id); i++) { }
            bool ok = _dir.Add(id, e.Wrapped);
            Func<GameItem> now = DirectoryMaster.GetFactory<GameItem>(id);
            if (!ok || now != e.Wrapped)
            {
                ProbeLog.Line("!! [刀改装槽] " + when + "：登记 " + id + " 换过的创建函数失败（Add 返回 " + ok + "），放回原函数");
                if (now == null) _dir.Add(id, e.Orig);
                e.Wrapped = null;
                return false;
            }
            ProbeLog.Line("[刀改装槽] " + when + "：换了 " + id + " 的创建函数（原函数 + " + slots + " 个改装槽）");
            return true;
        }


        public static void Uninstall()
        {
            if (!HasDir) return;
            foreach (Entry e in _entries.Values)
            {
                if (e.Orig == null || e.Wrapped == null) continue;
                if (DirectoryMaster.GetFactory<GameItem>(e.Id) != e.Wrapped) continue;
                for (int i = 0; i < 8 && DirectoryMaster.Remove<GameItem>(e.Id); i++) { }
                _dir.Add(e.Id, e.Orig);
                e.Wrapped = null;
                ProbeLog.Line("[刀改装槽] 放回了原版 " + e.Id + " 的创建函数");
            }
        }

        public static void OnGameLoadedInit()
        {
            if (!HasDir) return;
            foreach (KeyValuePair<string, int> t in Targets(RunSession.Config)) if (!Installed(t.Key)) Install(t.Key, t.Value, "读档前");
            InstallForeign("读档前");
        }

        private static GameItem Make(Entry e)
        {
            GameItem item = e.Orig != null ? e.Orig() : null;
            if (item == null) return null;
            if (Sampling) return item;
            AddSlots(item, e.Slots);
            return item;
        }


        private sealed class Built
        {
            public MachineryPanel[] Panels;
            public GameSlotInventory[] Slots;

            public int[] Labels;
        }

        private static readonly Dictionary<PixelWindow, Built> _built = new Dictionary<PixelWindow, Built>();


        internal static bool AddSlots(GameItem item, int n, MachineryPanel lead = null)
        {
            if (item.contentWindow != null) return false;
            PixelWindow win = null;
            try
            {
                var b = new Built { Panels = new MachineryPanel[n], Slots = new GameSlotInventory[n], Labels = new int[n] };
                for (int i = 0; i < n; i++)
                {
                    var slot = new GameSlotInventory();
                    var grid = new GridPixelElement(1, 1, false);
                    grid.Attach(new MachineryIntake(slot, true, true), 0, 0, 0, 0);
                    b.Slots[i] = slot;
                    b.Labels[i] = i + 1;
                    b.Panels[i] = new MachineryPanel(Loc.T("nightrun.tip.melee_mod_slot", i + 1), grid, "nightrun.knife_mod" + i);
                }
                var panels = new List<MachineryPanel>(b.Panels);
                if (lead != null) panels.Insert(0, lead);
                win = MachineHelper.CreateMachineryWindow(true, panels.ToArray());
                var row = win.childElement as MachineryPanelRow;
                if (row != null) row.SetColumns(Math.Min(panels.Count, 5));

                item.SetContentWindow(win);
                for (int i = 0; i < n; i++)
                {
                    int idx = i;
                    GameSlotInventory slot = b.Slots[i];
                    slot.mayInventoryAddItemFunc = (it, inv) => MayAdd(it, inv, idx);
                    slot.mayInventoryRemoveItemFunc = (it, inv) => !Night;
                    slot.maxSlotAddItemFunc = (it, inv, at) => 1;
                    slot.onSlotAddItemEndFunc += (it, inv, at) => Changed(inv, "modding1");
                    slot.onSlotRemoveItemEndFunc += (it, inv, at) => Changed(inv, "modding2");
                }
                _built[win] = b;
                Refresh(item);
                if (!_loggedMade) { _loggedMade = true; ProbeLog.Line("[刀改装槽] 造了第一把带改装槽的 " + item.identifier + "（" + n + " 个）"); }
                return true;
            }
            catch (Exception e)
            {
                string undo = "";
                try
                {
                    if (win != null && item.contentWindow == win) item.SetContentWindow(null);
                    if (win != null) { _built.Remove(win); win.Destroy(); }
                }
                catch (Exception e2) { undo = "；拆窗口也出错：" + e2.GetType().Name + ": " + e2.Message; }
                if (!_loggedFail) { _loggedFail = true; ProbeLog.Line("!! [刀改装槽] 给 " + item.identifier + " 建改装槽出错，这一把照原版：" + e.GetType().Name + ": " + e.Message + undo); }
                return false;
            }
        }


        private static WeaponSpec Bare(GameItem knife)
        {
            MeleeInput m = GameBridge.MeleeInputOf(knife);
            m.Mods = MeleeMod.None;
            return Weapons.Melee(m, RunSession.Config);
        }


        internal static MeleeMod ModsOf(GameItem knife, GameItem except = null)
        {
            MeleeMod mods = MeleeMod.None;
            if (knife == null || knife.contentWindow == null) return mods;
            foreach (GameItem child in knife.FindAllChildItems())
            {
                if (child == null || child == except) continue;
                GameInventory inv = child.parentInventory;
                if (inv == null || inv.GetParentItem() != knife) continue;
                MeleeModDef d = MeleeMods.ByItem(child.identifier);
                if (d != null) mods |= d.Mod;
            }
            return mods;
        }


        internal static bool InKnife(GameItem item)
        {
            GameInventory inv = item != null ? item.parentInventory : null;
            GameItem parent = inv != null ? inv.GetParentItem() : null;
            return parent != null && IsKnife(parent);
        }

        private static ModRefuse _lastRefuse;

        private static bool MayAdd(GameItem it, GameInventory inv, int idx)
        {
            if (it == null || inv == null || Night) return false;
            if (!GeneralHelper.IsItemOwned(it)) return false;
            MeleeModDef d = MeleeMods.ByItem(it.identifier);
            if (d == null) return false;
            GameItem knife = inv.GetParentItem();
            if (knife == null) return false;

            if (ShockSlots.IsShockId(it.identifier) && GameBridge.CellIn(it) != null) { Toast.Bad(Loc.T("nightrun.tip.melee_mod_cell_first")); return false; }
            if (it.identifier == OreUse.OreId && OreUse.HoneFirst(knife)) return false;
            WeaponSpec bare = Bare(knife);
            if (idx >= bare.ModSlots) return false;
            ModRefuse r = MeleeMods.Fits(d, bare, ModsOf(knife, it));
            if (r != ModRefuse.Ok && r != _lastRefuse) ProbeLog.Line("[刀改装槽] " + knife.identifier + " 不收 " + it.identifier + "：" + r);
            _lastRefuse = r;
            return r == ModRefuse.Ok;
        }

        private static void Changed(GameInventory inv, string fx)
        {
            ProbeLog.Try("刀改装槽：装卸", () =>
            {
                GunModHelper.PlayEffect(fx);
                GameItem knife = inv != null ? inv.GetParentItem() : null;
                if (knife == null) return;
                Refresh(knife);
                ProbeLog.Line("[刀改装槽] " + knife.identifier + " 现在装着：" + MeleeMods.Names(ModsOf(knife)));
            });
        }





        private static void Refresh(GameItem knife)
        {
            Built b;
            if (knife == null || knife.contentWindow == null || !_built.TryGetValue(knife.contentWindow, out b)) return;
            WeaponSpec bare = Bare(knife);
            int free = bare.ModSlots - MeleeMods.SlotsUsed(ModsOf(knife));
            int no = 0;
            for (int i = 0; i < b.Panels.Length; i++)
            {
                GameItem child = b.Slots[i].childItem;
                bool hide = child == null && free-- <= 0;
                b.Panels[i].SetHidden(hide);
                if (!hide) no++;

                MeleeModDef d = child != null ? MeleeMods.ByItem(child.identifier) : null;
                int take = d != null && d.Slots > 1 ? d.Slots : 0;
                int label = take > 0 ? -take : no;
                if (hide || b.Labels[i] == label) continue;
                b.Labels[i] = label;
                b.Panels[i].SetLabel(take > 0 ? Loc.T("nightrun.tip.melee_mod_slot_takes", take) : Loc.T("nightrun.tip.melee_mod_slot", no));
            }
        }





        internal static void Tick()
        {
            if (_built.Count == 0 || WindowsHandler.current == null) return;
            List<PixelWindow> open = WindowsHandler.current.visibleWindows;
            if (open == null) return;
            for (int i = open.Count - 1; i >= 0; i--)
            {
                PixelWindow w = open[i];
                if (w == null || !_built.ContainsKey(w)) continue;
                GameItem knife = w.parentItems != null && w.parentItems.Count > 0 ? w.parentItems[0] : null;
                if (Night && (knife == null || !ShockSlots.IsShockId(knife.identifier)))
                {
                    w.Hide();
                    Toast.Bad(Loc.T("nightrun.tip.melee_mod_night"));
                    ProbeLog.Line("[刀改装槽] 夜里打开了 " + (knife != null ? knife.identifier : "?") + " 的改装窗口，收起");
                    continue;
                }
                if (knife != null && w != _lastShown) { _lastShown = w; Refresh(knife); }
            }

            if (_lastShown != null && !open.Contains(_lastShown)) _lastShown = null;
        }

        private static PixelWindow _lastShown;


        internal static int DevSlotCount(GameItem knife, out int shown)
        {
            shown = -1;
            Built b;
            if (knife == null || knife.contentWindow == null || !_built.TryGetValue(knife.contentWindow, out b)) return -1;
            Refresh(knife);
            shown = 0;
            foreach (MachineryPanel p in b.Panels) if (!p.isHidden) shown++;
            return b.Panels.Length;
        }


        internal static bool DevShown(GameItem knife, int i)
        {
            Built b;
            return knife != null && knife.contentWindow != null && _built.TryGetValue(knife.contentWindow, out b) && i >= 0 && i < b.Panels.Length && !b.Panels[i].isHidden;
        }


        internal static GameSlotInventory DevSlot(GameItem knife, int i)
        {
            Built b;
            if (knife == null || knife.contentWindow == null || !_built.TryGetValue(knife.contentWindow, out b) || i < 0 || i >= b.Slots.Length) return null;
            return b.Slots[i];
        }


        private static void PatchLoaded(string when)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return;
            int found = 0, patched = 0;
            var seen = new HashSet<GameItem>();
            foreach (var list in new[] { e.GetAllItems(), e.GetAllAfterhourOwnedItems() })
            {
                if (list == null) continue;
                foreach (GameItem it in list)
                {
                    Entry en;
                    if (it == null || !_entries.TryGetValue(it.identifier, out en) || !seen.Add(it)) continue;
                    if (it.contentWindow != null || !Installed(it.identifier)) continue;
                    found++;
                    if (AddSlots(it, en.Slots)) patched++;
                }
            }
            if (found == 0) { ProbeLog.Line("[刀改装槽] " + when + "：没有缺改装槽的刀"); return; }
            ProbeLog.Line("!! [刀改装槽] " + when + "：换上创建函数之前造的刀 " + found + " 把没有改装槽，补上了 " + patched + " 把");
        }
    }
}
