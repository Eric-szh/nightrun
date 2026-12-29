using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{












    internal static partial class KnifeSlots
    {
        private static readonly FactoryWrap _wrap = new FactoryWrap("刀改装槽", Own, Make, PatchLoaded);


        private static readonly Dictionary<string, int> _slots = new Dictionary<string, int>();


        internal static bool Night { get { return RunSession.Active && RunSession.LocationId != null; } }
        private static bool _loggedMade, _loggedFail;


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
            return _wrap.Knows(item.identifier) || _built.ContainsKey(item.contentWindow);
        }


        private static IEnumerable<string> Own()
        {
            foreach (KeyValuePair<string, int> t in Targets(RunSession.Config)) { _slots[t.Key] = t.Value; yield return t.Key; }
        }

        public static void OnDirectoryInit(ModItemDirectory dir) { _wrap.OnDirectoryInit(dir); }
        public static void Uninstall() { _wrap.Uninstall(); }

        public static void OnGameLoadedInit()
        {
            if (!_wrap.HasDir) return;
            _wrap.OnGameLoadedInit();
            InstallForeign("读档前");

            ModHelper.Delay(NightRunMod.Id, 0.01f, () => ProbeLog.Try("刀改装槽：读档后放回", RestoreForeign));
        }


        private static void Make(GameItem item, string id)
        {
            if (!Sampling) AddSlots(item, _slots[id]);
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


        internal static void OnShutterOpened() { PatchLoaded("开店"); }


        private static void PatchLoaded(string when)
        {
            if (EmporiumEntry.Instance == null) return;
            int found = 0, patched = 0, others = 0;
            var seen = new HashSet<GameItem>();
            foreach (GameItem it in ItemPlaces.List(PlaceRules.LoadFix))
            {
                if (it.contentWindow != null || !seen.Add(it)) continue;

                int slots;
                if (Foreign().TryGetValue(it.identifier, out slots)) { if (AddSlots(it, slots)) others++; continue; }
                if (!_wrap.Installed(it.identifier)) continue;
                found++;
                if (AddSlots(it, _slots[it.identifier])) patched++;
            }
            if (others > 0) ProbeLog.Line("[刀改装槽] " + when + "：给别的 mod 的刀补了改装槽 " + others + " 把");
            if (found == 0) { ProbeLog.Line("[刀改装槽] " + when + "：没有缺改装槽的原版刀"); return; }
            ProbeLog.Line("!! [刀改装槽] " + when + "：换上创建函数之前造的刀 " + found + " 把没有改装槽，补上了 " + patched + " 把");
        }
    }
}
