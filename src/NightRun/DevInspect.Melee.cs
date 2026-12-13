using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static GameItem _kmDagger, _kmKnife, _kmMachete, _kmBaton, _kmIngot1, _kmIngot2, _kmNuts, _kmPipe, _kmPipe2;

        private static void AddKnifeModSteps()
        {
            SkCheck("km-board", "摆到目标板（还在店里），店里放匕首、厨刀、砍刀、警棍和几样改装材料", () =>
            {
                if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                string w;
                _kmDagger = GameBridge.DevStoreGive("combat_knife", out w);
                _kmKnife = GameBridge.DevStoreGive("kitchen_knife", out w);
                _kmMachete = GameBridge.DevStoreGive("combat_machete", out w);
                _kmBaton = GameBridge.DevStoreGive("stun_baton", out w);
                _kmIngot1 = GameBridge.DevStoreGive("metal_ingot", out w);
                _kmIngot2 = GameBridge.DevStoreGive("metal_ingot", out w);
                _kmNuts = GameBridge.DevStoreGive("nuts_metal", out w);
                _kmPipe = GameBridge.DevStoreGive("pipe_weapon", out w);
                _kmPipe2 = GameBridge.DevStoreGive("pipe_weapon", out w);
                bool all = _kmDagger != null && _kmKnife != null && _kmMachete != null && _kmBaton != null && _kmIngot1 != null && _kmIngot2 != null && _kmNuts != null && _kmPipe != null && _kmPipe2 != null;
                return (all && !KnifeSlots.Night ? "对" : "不对") + "：九件都放进了店里 " + all + "；算夜里 " + KnifeSlots.Night + "（预期 False）" + (all ? "" : "；" + w);
            });

            SkCheck("km-slots", "改装槽几个：匕首 2、厨刀 1、砍刀 4（建了品相极佳那一档的数，多的藏起来），警棍是电池槽不是改装窗口", () =>
            {
                int sd, sk, sm, sb;
                int bd = KnifeSlots.DevSlotCount(_kmDagger, out sd), bk = KnifeSlots.DevSlotCount(_kmKnife, out sk), bm = KnifeSlots.DevSlotCount(_kmMachete, out sm), bb = KnifeSlots.DevSlotCount(_kmBaton, out sb);
                bool ok = sd == 2 && sk == 1 && sm == 4 && bd == 3 && bk == 3 && bm == 5 && bb == -1 && _kmBaton.contentWindow != null;
                return (ok ? "对" : "不对") + "：匕首 露 " + sd + "/建 " + bd + "，厨刀 " + sk + "/" + bk + "，砍刀 " + sm + "/" + bm + "，警棍 " + bb + "（有窗口 " + (_kmBaton.contentWindow != null) + "）";
            });

            SkCheck("km-tip", "十一种改装材料各自的提示框（缩起来时）都有\"装在改装槽里\"一段和装上去的数，每行不超过 22 个字", () =>
            {
                string head = Loc.T("nightrun.tip.knifemod_head"), bad = "", shot = "";
                foreach (MeleeModDef m in MeleeMods.All)
                {
                    string w;
                    GameItem it = GameBridge.DevStoreGive(m.ItemId, out w);
                    if (it == null) { bad += " " + m.ItemId + " 放不进店里：" + w; continue; }
                    string text = GameBridge.DevTooltipText(it, true);
                    int at = text.IndexOf(head, StringComparison.Ordinal);
                    if (at < 0) { bad += " " + m.ItemId + " 没有这一段"; continue; }
                    string part = text.Substring(at), p = TipProblem(part);
                    if (p != null) bad += " " + m.ItemId + p;
                    shot += " | " + m.ItemId + "：" + part.Replace("\r", "").Replace("\n", " / ");
                }
                return (bad.Length == 0 ? "对" : "不对") + "：" + bad + shot;
            });

            SkCheck("km-fit","匕首：第 1 槽放金属锭收下，第 2 槽再放一块金属锭不收、放金属螺丝收下；厨刀不收铅管；砍刀收铅管、露着的槽 4 → 3", () =>
            {
                bool a = Put(_kmDagger, 0, _kmIngot1);

                GameItem rest = Outside(_kmDagger, _kmIngot1) ?? Outside(_kmDagger, _kmIngot2);
                _kmIngot2 = rest;
                bool b2 = Put(_kmDagger, 1, rest), c = Put(_kmDagger, 1, _kmNuts);
                bool d = Put(_kmKnife, 0, _kmPipe), e = Put(_kmMachete, 0, _kmPipe2);
                int shown;
                KnifeSlots.DevSlotCount(_kmMachete, out shown);
                MeleeMod mods = KnifeSlots.ModsOf(_kmDagger);
                WeaponSpec got = GameBridge.MeleeWeapon(_kmDagger, RunSession.Config);
                WeaponSpec want = Weapons.Melee(new MeleeInput { Id = "combat_knife", Mods = MeleeMod.Ingot | MeleeMod.Serrate }, RunSession.Config);
                bool same = got != null && got.Damage == want.Damage && got.Dodge == want.Dodge && got.BleedPct == want.BleedPct && got.Mods == want.Mods;

                string takes = Loc.T("nightrun.tip.melee_mod_takes", MeleeMods.Of(MeleeMod.LongHaft).Slots);
                bool told = GameBridge.DevTooltipText(_kmMachete, false).Contains(takes);
                bool ok = a && !b2 && c && !d && e && shown == 3 && mods == (MeleeMod.Ingot | MeleeMod.Serrate) && same && told;
                return (ok ? "对" : "不对") + "：砍刀提示框写了占槽 " + told + "；金属锭 " + a + "、第二块金属锭 " + b2 + "（预期 False）、金属螺丝 " + c + "；厨刀收铅管 " + d + "（预期 False）；砍刀收铅管 " + e + "、露着 " + shown + " 个"
                    + "；匕首装着 " + MeleeMods.Names(mods) + "；读出来伤害 " + (got != null ? got.Damage : -1) + "（表 " + want.Damage + "）闪避 " + (got != null ? got.Dodge : -1) + "（" + want.Dodge + "）流血 " + (got != null ? got.BleedPct : -1) + "（" + want.BleedPct + "）";
            });

            _steps.Add(new Step
            {
                Slug = "km-haft-window", Name = "砍刀的改装窗口：装着铅管那一格的名牌写占几个槽", Pause = 1f, NoOverlay = true,
                Look = "窗口里三格：装铅管那一格的名牌写\"占 2 个槽位\"，另两格空着、名牌是\"改装槽位2\"\"改装槽位3\"；字不出框、不叠",
                Stage = () => { _kmMachete.contentWindow.Show(); KnifeSlots.Tick(); return true; },
                Check = () => "对"
            });
            _steps.Add(new Step
            {
                Slug = "km-haft-tip", Name = "装着加长柄的砍刀的提示框", Pause = 1f,
                Look = "\"改装（铅管）：…\"那一行末尾写\"[两槽]\"；字不出框",
                Stage = () => { _kmMachete.contentWindow.Hide(); bool ok; string s = DevTip(_kmMachete, out ok); return ok || Fail(s); },
                Check = () => { DevTip(_kmMachete, out bool ok); return ok ? "对" : "不对：提示框摆不出来"; }
            });

            SkCheck("km-night","出门到了地点（夜里）：打开匕首的改装窗口被收起；槽里的金属锭拿不出来，厨刀放不进东西", () =>
            {
                if (!RunSession.DevStage("route", 0)) return "不对：摆不出路线图";
                if (!KnifeSlots.Night) return "不对：到了地点还不算夜里";
                _kmDagger.contentWindow.Show();
                KnifeSlots.Tick();
                bool hidden = !_kmDagger.contentWindow.IsVisible();
                GameSlotInventory s0 = KnifeSlots.DevSlot(_kmDagger, 0);
                bool keep = s0 != null && s0.mayInventoryRemoveItemFunc != null && s0.childItem != null && !s0.mayInventoryRemoveItemFunc(s0.childItem, s0);
                GameSlotInventory k0 = KnifeSlots.DevSlot(_kmKnife, 0);
                bool refuse = k0 != null && !k0.mayInventoryAddItemFunc(_kmIngot2, k0);
                bool ok = hidden && keep && refuse;
                return (ok ? "对" : "不对") + "：窗口收起 " + hidden + "；金属锭拿不出来 " + keep + "；厨刀不收东西 " + refuse;
            });
        }


        private static bool Put(GameItem knife, int i, GameItem it)
        {
            GameSlotInventory s = KnifeSlots.DevSlot(knife, i);
            if (s == null || it == null || s.childItem != null) return false;
            string id = it.identifier;
            s.TryAcceptAll(it);
            return s.childItem != null && s.childItem.identifier == id;
        }


        private static GameItem Outside(GameItem knife, GameItem it)
        {
            if (it == null || it.parentInventory == null) return null;
            return it.parentInventory.GetParentItem() == knife ? null : it;
        }
    }
}
