using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{





    internal static class MyArm
    {
        public const string Tag = "nightrun.my_arm";
        public const string LvPort = "nightrun.hand_lv_port", LvArmor = "nightrun.hand_lv_armor", LvBlade = "nightrun.hand_lv_blade";
        public const string Common = "common_electronic", Rare = "rare_electronic", Hyper = "hypertech_electronic";

        public static bool Is(GameItem item) { return item != null && item.IsTag(Tag); }


        public static GameItem Find()
        {
            foreach (GameItem it in Everything()) if (Is(it)) return it;
            return null;
        }

        internal static IEnumerable<GameItem> Everything()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e != null)
            {
                List<GameItem> all = e.GetAllItems();
                if (all != null) foreach (GameItem it in all) yield return it;
                List<GameItem> mine = e.GetAllAfterhourOwnedItems();
                if (mine != null) foreach (GameItem it in mine) yield return it;
            }
            foreach (GameItem g in GearWindow.Items())
                foreach (GameItem it in GameBridge.SelfAndKids(g, "义体左臂")) yield return it;
        }




        public static GameItem Make()
        {
            GameItem hand = DirectoryMaster.Item(Abilities.HandId, true);
            if (hand == null) return null;
            Set(hand, "HAND_MATERIAL", "ALUMINUM_ALLOY");
            Set(hand, "HAND_INTERFACE", "UNSPECIFIED");
            Set(hand, "HAND_CONDITION", "DAMAGE");
            Set(hand, "HAND_ADDON_ARMORED", "NONE");
            Set(hand, "HAND_ADDON_BLADED", "NONE");
            ProbeLog.Try("义体左臂：换贴图", () => AppHandHelper.RefreshSpriteForMaterial(hand));
            Wear(hand);
            return hand;
        }



        private static void Set(GameItem item, string tag, string value) { item.ModifyTag(tag, t => t.Enable().SetString(value), true); item.SyncModifiedState(); }
        private static void SetLv(GameItem item, string tag, int value) { item.ModifyTag(tag, t => t.Enable().SetInt(value), true); item.SyncModifiedState(); }


        internal static void Wear(GameItem hand)
        {
            hand.DisableTag(MindPerks.WasArm, true);
            hand.EnableTag(Tag, true);
            hand.EnableTag(GameBridge.HandKnownTag, true);
            Keepsake.Mark(hand);
            hand.SyncModifiedState();
            DragRules.Attach(hand);
        }


        public static void Give()
        {
            GameItem hand = Make();
            if (hand == null) { ProbeLog.Line("!! [义体左臂] 造不出机械手"); return; }
            GraphUtils.EmporiumTryAdd(hand);
            ProbeLog.Line("[义体左臂] 发了开局那只，uniqueId " + hand.uniqueId);
        }


        public static void OnShutterOpened()
        {
            if (!Perks.Has(Perks.Arm)) return;
            GameItem have = Find();
            if (have != null) { DragRules.Attach(have); return; }
            GameItem hand = Make();
            bool ok = hand != null && Mentor.Place(hand);
            ProbeLog.Line("[义体左臂] 装着的那只没了，柜台上补一只：" + (ok ? "放上了" : "没放上，下一个早上再给"));
            ProbeLog.Flush();
        }

        public static void OnGameLoaded()
        {
            GameItem arm = Find();
            if (arm != null) DragRules.Attach(arm);
        }


        public static void PutOn()
        {
            if (!Perks.Has(Perks.Arm)) return;
            GameItem arm = Find();
            if (arm == null) { ProbeLog.Line("[义体左臂] 出门时店里、身上都没找到装着的那只"); return; }
            if (GearWindow.ItemIn(GearWindow.FirstUtilitySlot) == arm) return;
            HomeReturn.Remember(arm);
            bool ok = GearWindow.PutInSlot(GearWindow.FirstUtilitySlot, arm);
            ProbeLog.Line("[义体左臂] 出门装进第一个辅助格：" + (ok ? "装上了" : "!! 格子没收下"));
        }

        private static float _hintAt = -10f;

#if !NR_RELEASE

        internal static void DevResetHint() { _hintAt = -10f; }
#endif


        public static void OccupiedHint()
        {
            if (Time.unscaledTime - _hintAt < 2f) return;
            _hintAt = Time.unscaledTime;
            Toast.Bad(Loc.T("nightrun.arm.occupied"));
        }




        public static bool Swap(GameItem next, GameItem old)
        {
            if (RunSession.Active || next == null || !GameBridge.IsHand(next) || Is(next) || !Is(old)) return false;
            TakeOff(old);
            Wear(next);
            Toast.Show(Loc.T("nightrun.arm.replaced"), false);
            ProbeLog.Line("[义体左臂] 更换：" + old.uniqueId + " → " + next.uniqueId);
            ProbeLog.Flush();
            return true;
        }


        internal static void TakeOff(GameItem hand)
        {
            hand.DisableTag(Tag, true);
            Keepsake.Unmark(hand);
            hand.SyncModifiedState();
        }



        internal sealed class Step
        {
            public string Id, Label, Material;
            public int Count, Have;
            public Action<GameItem> Apply;
        }

        private static string Str(GameItem item, string tag) { return item.IsTag(tag) ? item.GetTagReadonly(tag).GetString() : ""; }
        public static int Level(GameItem item, string tag) { return item != null && item.IsTag(tag) ? item.GetTagReadonly(tag).GetInt() : 0; }


        public static List<Step> Steps(GameItem arm)
        {
            List<Step> steps = Open(arm);
            foreach (Step s in steps) s.Have = Level(arm, ProgressTag(s.Id));
            return steps;
        }

        private static List<Step> Open(GameItem arm)
        {
            var list = new List<Step>();
            RulesConfig c = RunSession.Config;
            string cond = Str(arm, "HAND_CONDITION");
            if (cond == "DAMAGE" || cond == "WEAR")
            {
                string to = cond == "DAMAGE" ? "WEAR" : "NONE";
                list.Add(New("repair", Loc.T("nightrun.arm.repair"), Common, c.ArmRepairCost, a => Set(a, "HAND_CONDITION", to)));
                return list;
            }
            string port = Str(arm, "HAND_INTERFACE");
            bool armored = Str(arm, "HAND_ADDON_ARMORED") == "ARMORED", bladed = Str(arm, "HAND_ADDON_BLADED") == "BLADED";
            if (port == "NEURAL") AddLevel(list, arm, LvPort, "port", "nightrun.arm.lv_port", c);
            else if (port == "EMG_PLUS") list.Add(New("port", Loc.T("nightrun.arm.port_neural"), Common, c.ArmNeuralCost, a => Set(a, "HAND_INTERFACE", "NEURAL")));
            else if (port == "EMG") list.Add(New("port", Loc.T("nightrun.arm.port_emgplus"), Common, c.ArmPortCost, a => Set(a, "HAND_INTERFACE", "EMG_PLUS")));
            else list.Add(New("port", Loc.T("nightrun.arm.port_emg"), Common, c.ArmPortCost, a => Set(a, "HAND_INTERFACE", "EMG")));
            if (!armored) list.Add(New("armor", Loc.T("nightrun.arm.add_armor"), Common, c.ArmAddonCost, a => Set(a, "HAND_ADDON_ARMORED", "ARMORED")));
            else AddLevel(list, arm, LvArmor, "armor", "nightrun.arm.lv_armor", c);
            if (!bladed) list.Add(New("blade", Loc.T("nightrun.arm.add_blade"), Common, c.ArmAddonCost, a => Set(a, "HAND_ADDON_BLADED", "BLADED")));
            else AddLevel(list, arm, LvBlade, "blade", "nightrun.arm.lv_blade", c);
            return list;
        }

        private static Step New(string id, string label, string material, int count, Action<GameItem> apply)
        {
            return new Step { Id = id, Label = label, Material = material, Count = count, Apply = apply };
        }

        private static void AddLevel(List<Step> list, GameItem arm, string tag, string id, string key, RulesConfig c)
        {
            int next = Level(arm, tag) + 1;
            if (next > c.ArmLevelCost.Length) return;
            string material = next == 1 ? Common : next == 2 ? Rare : Hyper;
            list.Add(New(id, Loc.T(key, next), material, c.ArmLevelCost[next - 1], a => SetLv(a, tag, next)));
        }


        public static string ProgressTag(string stepId) { return "nightrun.hand_pg_" + stepId; }

        public static string MaterialName(string material) { return LocHelper.GetLocalizedItem("item_" + material + "_name", Array.Empty<object>()); }


        private static List<GameItem> Stacks(string material, GameItem first)
        {
            var list = new List<GameItem>();
            if (first != null && first.identifier == material && first.parentInventory != null && GeneralHelper.IsItemEffectivelyOwned(first)) list.Add(first);
            foreach (GameItem it in Everything())
                if (it != null && it.identifier == material && it.parentInventory != null && !list.Contains(it) && GeneralHelper.IsItemOwned(it)) list.Add(it);
            return list;
        }

        public static int Owned(string material)
        {
            int n = 0;
            foreach (GameItem it in Stacks(material, null)) n += Math.Max(1, it.unitCount);
            return n;
        }


        public static bool Feed(GameItem arm, GameItem dragged, string stepId)
        {
            if (RunSession.Active || !Is(arm)) return false;
            Step s = Steps(arm).Find(x => x.Id == stepId);
            if (s == null) return false;
            int need = Math.Max(0, s.Count - s.Have), left = need;
            foreach (GameItem it in Stacks(s.Material, dragged))
            {
                if (left <= 0) break;
                int units = Math.Max(1, it.unitCount);
                if (units > left) { it.SetUnitCount(units - left); left = 0; }
                else { it.Destroy(); left -= units; }
            }
            int n = need - left, have = s.Have + n;
            if (n == 0 && need > 0) return false;
            bool full = have >= s.Count;
            SetLv(arm, ProgressTag(s.Id), full ? 0 : have);
            if (full)
            {
                s.Apply(arm);
                Toast.Show(Loc.T("nightrun.arm.upgraded", s.Label), false);
            }
            ProbeLog.Line("[义体左臂] " + s.Id + "：放入 " + s.Material + " ×" + n + "，进度 " + have + "/" + s.Count + (full ? "，升了：" + s.Label : ""));
            ProbeLog.Flush();
            return true;
        }

        private const string WindowId = "nightrun_arm";
        private static CustomUIWindow _window;


        public static void OpenMenu(GameItem dragged, GameItem arm, string material)
        {
            if (CustomUIManager.Instance == null) return;
            Vector2? at = null;
            if (_window != null && CustomUIManager.Instance.IsOpen(WindowId) && _window.Rect != null) at = _window.Rect.anchoredPosition;
            CloseMenu();
            List<Step> steps = Steps(arm);
            if (steps.Count == 0) return;
            int owned = Owned(material);
            CustomUIBuilder b = CustomUIManager.Window(WindowId, Loc.T("nightrun.arm.title"), "overlay");
            b.UseMachineryStyle(true);
            b.SetSize(400f, 100f + steps.Count * 92f);
            b.AddLabel(Loc.T("nightrun.arm.menu_have", MaterialName(material), owned), "nra_have");
            foreach (Step s in steps)
            {
                string id = s.Id;
                b.AddLabel(Loc.T("nightrun.arm.menu_step", s.Label, s.Have, s.Count), "nra_name_" + id);
                b.BeginRow(8f, TextAnchor.MiddleLeft);
                b.AddProgressBar(Mathf.Clamp01((float)s.Have / s.Count), "nra_bar_" + id);
                if (b.Last != null) b.Last.SetFixedWidth(260f);
                if (owned > 0 && material == s.Material)
                    b.AddButton(Loc.T("nightrun.arm.put"), () =>
                    {
                        ProbeLog.Try("义体左臂升级", () => { if (Feed(arm, dragged, id)) OpenMenu(dragged, arm, material); });
                        ProbeLog.Flush();
                    }, "nra_" + id);
                b.End();
                if (material != s.Material) b.AddLabel(Loc.T("nightrun.arm.need", MaterialName(s.Material)), "nra_need_" + id);
            }
            b.SetCloseOnEscape(true);
            b.SetDraggable(true);
            if (at.HasValue) b.SetPosition(at.Value);
            else b.Center();
            _window = b.Show();
            if (_window != null)
                foreach (Step s in steps)
                {
                    CustomUIElement bar = _window.Get("nra_bar_" + s.Id);
                    if (bar != null) bar.SetProgress(Mathf.Clamp01((float)s.Have / s.Count));
                }
            ProbeLog.Line("[义体左臂] 升级小窗：" + string.Join("、", steps.ConvertAll(s => s.Label + " " + s.Have + "/" + s.Count).ToArray()));
        }

        public static void CloseMenu()
        {
            if (CustomUIManager.Instance != null && CustomUIManager.Instance.IsOpen(WindowId)) CustomUIManager.Instance.CloseWindow(WindowId);
        }


        public static string ProgressLine(GameItem item)
        {
            if (!Is(item) && !AnyProgress(item)) return null;
            var parts = new List<string>();
            foreach (Step s in Steps(item))
                if (s.Have > 0) parts.Add("<nobr>" + Loc.T("nightrun.arm.slot_" + s.Id) + " " + s.Have + "/" + s.Count + "</nobr>");
            return parts.Count == 0 ? null : Loc.T("nightrun.arm.progress", string.Join(Loc.T("nightrun.arm.join"), parts.ToArray()));
        }

        private static bool AnyProgress(GameItem item)
        {
            return Level(item, ProgressTag("repair")) > 0 || Level(item, ProgressTag("port")) > 0 || Level(item, ProgressTag("armor")) > 0 || Level(item, ProgressTag("blade")) > 0;
        }


        public static string LevelLine(GameItem item)
        {
            var parts = new List<string>();
            if (Level(item, LvPort) > 0) parts.Add("<nobr>" + Loc.T("nightrun.arm.lv_port", Level(item, LvPort)) + "</nobr>");
            if (Level(item, LvArmor) > 0) parts.Add("<nobr>" + Loc.T("nightrun.arm.lv_armor", Level(item, LvArmor)) + "</nobr>");
            if (Level(item, LvBlade) > 0) parts.Add("<nobr>" + Loc.T("nightrun.arm.lv_blade", Level(item, LvBlade)) + "</nobr>");
            return parts.Count == 0 ? null : string.Join(Loc.T("nightrun.arm.join"), parts.ToArray());
        }




        internal sealed class SwapRule : DragRule
        {
            public override string Tag { get { return "换义体"; } }
            public override bool IsDragged(GameItem d) { return GameBridge.IsHand(d) && !Is(d); }
            public override bool IsTarget(GameItem t) { return Is(t); }
            public override bool Can(GameItem d, GameItem t) { return !RunSession.Active; }
            public override bool Do(GameItem d, GameItem t) { return Swap(d, t); }
            public override string Why(GameItem d, GameItem t) { return RunSession.Active ? "夜行途中" : "原因不明"; }
            public override string Refusal(GameItem d, GameItem t) { return RunSession.Active ? Loc.T("nightrun.arm.shop_only") : null; }
        }


        internal sealed class UpgradeRule : DragRule
        {
            public override string Tag { get { return "升义体"; } }
            public override bool IsDragged(GameItem d) { return d.identifier == Common || d.identifier == Rare || d.identifier == Hyper; }
            public override bool IsTarget(GameItem t) { return Is(t); }
            public override bool Can(GameItem d, GameItem t) { return !RunSession.Active && Steps(t).Exists(s => s.Material == d.identifier); }
            public override bool Do(GameItem d, GameItem t) { OpenMenu(d, t, d.identifier); return true; }
            public override string Why(GameItem d, GameItem t) { return RunSession.Active ? "夜行途中" : "这种元件现在没有能升的"; }
            public override string Refusal(GameItem d, GameItem t)
            {
                return RunSession.Active ? Loc.T("nightrun.arm.shop_only") : Loc.T("nightrun.arm.no_step", DragRules.Name(d));
            }
        }
    }
}
