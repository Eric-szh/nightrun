#if !NR_RELEASE
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{






    internal static partial class DevInspect
    {
        private static void AddPerkSteps()
        {
            _room = "perks";
            MCheck("perk-defs", "三条特质登记上了（点数 夜盲 -1、无痛 0、恐枪 -1）", () =>
            {
                StartingPerk a = StartingPerkList.GetModPerk(Perks.NightBlind), b = StartingPerkList.GetModPerk(Perks.NoPain), c = StartingPerkList.GetModPerk(Perks.GunShy);
                bool ok = a != null && b != null && c != null && a.cost == -1 && b.cost == 0 && c.cost == -1;
                string sizes = "";
                foreach (var kv in StartingPerkIconLoader.perkIcons)
                    if ((kv.Key == "default" || kv.Key == "agoraphobia") && kv.Value != null) sizes += "，" + kv.Key + " 图 " + kv.Value.rect.width + "×" + kv.Value.rect.height;
                return (ok ? "对" : "不对") + "：" + (a != null ? a.cost.ToString() : "无") + "、" + (b != null ? b.cost.ToString() : "无") + "、" + (c != null ? c.cost.ToString() : "无") + sizes;
            });
            PerkScreenShot(0);
            PerkHoverShot(Perks.NoPain);
            PerkHoverShot(Perks.OldGun);
            PerkScreenShot(1);
            PerkHoverShot(Perks.NightBlind);
            PerkHoverShot(Perks.GunShy);
            PerkHoverShot(Perks.Itchy);
            PerkHoverShot(Perks.SoftHeart);
            PerkHoverShot(Perks.Cut);
            MCheck("perk-close", "关掉特质界面", () => { NewGamePerksUI.CloseWithoutReturning(); return "对"; }, 0.5f);

            MCheck("perk-give", "给玩家挂上三条特质", () => { GivePerks(Perks.NightBlind, Perks.NoPain, Perks.GunShy); return Perks.Has(Perks.GunShy) ? "对" : "不对"; });
            ExpEnter("den-clear-2", "带着三条特质进房间", 828UL);
            PerkStand();
            PerkAim("perk-gunshy", "选中人：写恐枪症无法开枪", "nightrun.perk.gunshy_why");
            MCheck("perk-flags", "开关带进了战斗", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：不在房间里";
                string why;
                Unit u = PerkFoe(b);
                bool can = b.CanApply(BattleAction.Shoot(1, u.Id), out why);
                bool ok = b.PerkGunShy && b.PerkNoPain && b.PerkNightBlind && !can && why == "gunshy";
                return (ok ? "对" : "不对") + "：恐枪 " + b.PerkGunShy + "、无痛 " + b.PerkNoPain + "、夜盲 " + b.PerkNightBlind + "，开枪 " + (why ?? "能开");
            });
            MCheck("perk-night", "只留夜盲症", () => { TakePerks(); GivePerks(Perks.NightBlind); return Perks.Has(Perks.NightBlind) && !Perks.Has(Perks.GunShy) ? "对" : "不对"; });
            ExpEnter("den-clear-2", "只带夜盲症进房间", 828UL);
            PerkStand();
            PerkAim("perk-nightblind", "指着 4 格以外的人：明细里有夜盲症", "nightrun.perk.hit_nightblind");
            MCheck("perk-take", "摘掉挂上的特质", () => { TakePerks(); return !Perks.Has(Perks.NightBlind) ? "对" : "不对"; });
            AddPerk830Steps();
            AddPerk831Steps();
        }

        private static void GivePerks(params string[] ids)
        {
            foreach (string id in ids)
                if (!Perks.Has(id)) PlayerStore.Instance.startingPerks.Add(StartingPerkList.GetModPerk(id));
        }

        private static void TakePerks()
        {
            var list = PlayerStore.Instance.startingPerks;
            for (int i = list.Count - 1; i >= 0; i--)
                if (list[i] != null && list[i].id.StartsWith("nightrun.perk_")) list.RemoveAt(i);
        }


        private static Unit PerkFoe(Battle b)
        {
            Unit best = null;
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down || !b.CanShoot(b.Player, b.Player.Pos, u.Pos)) continue;
                if (best == null || b.Grid.RangeCells(b.Player.Pos, u.Pos) > b.Grid.RangeCells(b.Player.Pos, best.Pos)) best = u;
            }
            if (best != null) return best;
            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) return u;
            return null;
        }

        private static void PerkScreenShot(int page)
        {
            _steps.Add(new Step
            {
                Slug = "perk-screen-" + (page + 1), Name = "新游戏的特质界面第 " + (page + 1) + " 页",
                Look = "原版特质界面；长夜的夜盲症、痛觉缺失、恐枪症在里面，名字是中文、点数和正负颜色对、图标是原版默认图，不压字",
                Pause = 1.5f,
                Stage = () =>
                {
                    if (page == 0) ModHelper.OpenNewGamePerks();
                    else
                    {
                        NewGamePerksFrame f = Object.FindObjectOfType<NewGamePerksFrame>();
                        if (f == null) return Fail("找不到特质界面");
                        f.nextButton.onClick.Invoke();
                    }
                    return true;
                },
                Check = () => Object.FindObjectOfType<NewGamePerksFrame>() != null ? "对：界面开着" : "不对：特质界面没开"
            });
        }


        private static void PerkHoverShot(string id)
        {
            _steps.Add(new Step
            {
                Slug = "perk-tip-" + id.Substring(id.LastIndexOf('_') + 1), Name = "指着特质：" + id, Look = "提示框里名字、点数、说明是中文、对得上，不出屏幕", Pause = 1f,
                Stage = () =>
                {
                    GameObject slot = GameObject.Find("perk_" + id);
                    for (int i = 0; i < 3 && slot == null; i++)
                    {
                        NewGamePerksFrame f = Object.FindObjectOfType<NewGamePerksFrame>();
                        if (f == null) break;
                        f.nextButton.onClick.Invoke();
                        slot = GameObject.Find("perk_" + id);
                    }
                    if (slot == null) return Fail("翻了几页都没有 " + id);
                    UnityEngine.EventSystems.ExecuteEvents.Execute(slot, new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current), UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler);
                    NewGamePerkTooltip tip = Object.FindObjectOfType<NewGamePerkTooltip>();
                    if (tip == null) return Fail("提示框没弹出来");
                    tip.enabled = false;
                    tip.GetComponent<RectTransform>().position = slot.GetComponent<RectTransform>().position;
                    return true;
                },
                Check = () => GameObject.Find("perk_" + id) != null ? "对：在这一页" : "不对：找不到"
            });
        }


        private static void PerkStand()
        {
            MCheck("perk-stand", "走到 (3,0)，右手拿巢火", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：不在房间里";
                b.Player.Hands[1] = HeldItem.Of(Enemies.Nestfire(RunSession.Config));
                BattleView.DevClick(3, 0, true);
                BattleView.DevClick(3, 0, true);
                BattleView.DevSelectHand(1);
                return b.Player.Pos == new Pos(3, 0) ? "对" : "不对：人在 " + b.Player.Pos;
            }, 3f);
        }

        private static void PerkAim(string slug, string name, string key)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = "指着的人头上的牌子里有那一句", Pause = 1f,
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("不在房间里");
                    Unit u = PerkFoe(b);
                    BattleView.DevClick(u.Pos.X, u.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    string want = Loc.T(key, RunSession.Config.NightBlindPenalty);
                    string all = Plain(BattleView.DevBadgeText) + " | " + Plain(BattleView.DevHoverInfo);
                    return (all.IndexOf(Plain(want).TrimStart('，', ',', ' '), System.StringComparison.OrdinalIgnoreCase) >= 0 ? "对" : "不对") + "：" + all;
                }
            });
        }
    }
}
#endif
