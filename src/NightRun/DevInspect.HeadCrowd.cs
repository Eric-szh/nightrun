#if !NR_RELEASE
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{









    internal static partial class DevInspect
    {
        private static readonly LayoutEntry HcRoom = new LayoutEntry
        {
            Site = LayoutCatalog.ScavSite, Name = "头顶最挤 · 近（14 格宽）", Slug = "hc-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "..............",
                "..............",
                "..............",
                "....tkg.......",
                ".....ss.......",
                "..P..Bb.......",
                "..............")
        };

        private static readonly LayoutEntry HcWide = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "头顶最挤 · 远（22 格宽）", Slug = "hc-wide", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "......................",
                "......................",
                "......................",
                "P.......tkgtt.........",
                ".........tt...........",
                "......................",
                "......................")
        };

        private static readonly List<Unit> _hc = new List<Unit>();

        private static bool HcReady(Battle b)
        {
            if (b == null || !Ready(b)) return false;
            Learn.DevReset(true, false);
            BattleView.DevShowAllIntents(false);
            BattleView.DevReset();
            return true;
        }

        private static void HcClear(Unit u)
        {
            u.States = new StateBag(); u.Pain = 0; u.SawYou = false;
        }


        private static void HcFoe(Battle b, Unit u, Pos at, CardKind card, bool plate, int hp, bool bleed, int pain, int supp, bool saw)
        {
            HcClear(u);
            u.Pos = at;
            ForceCard(b, u, card);
            if (plate) b.DevPutOnPlate(u);
            u.Hp = Mathf.Min(hp, u.MaxHp);
            u.Pain = pain; u.SawYou = saw;
            if (bleed) u.States.Put(new BleedState(true, 0));
            if (supp > 0) u.States.Put(new SuppressedState(supp, 0, 0));
        }

        private static string HcLine(Battle b)
        {
            var parts = new List<string>();
            foreach (Unit u in b.Units)
                if (!u.IsAlly && !u.Down) parts.Add(Nm(u) + u.Pos + " 图标 " + BattleView.DevHeadIcon(u) + " 状态 " + BattleView.DevHeadNames(u));
            return "格子 " + BattleView.DevCell + "；" + string.Join("；", parts.ToArray());
        }

        private static void HcStep(string slug, string name, string look, System.Func<Battle, string> setup, System.Func<bool> after = null, System.Func<string> more = null)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (!HcReady(b)) return Fail("房间没了");
                    string bad = setup(b);
                    if (bad != null) return Fail(bad);
                    BattleView.DevRedraw();
                    if (after != null && !after()) return Fail("摆完指不上去");
                    _note = HcLine(b);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string bad = HeadRowsBad(b) ?? HcArmorBad(b) ?? (more != null ? more() : null);
                    return (bad == null ? "对：" : "不对：" + bad + "；") + _note;
                }
            });
        }


        private static string HcArmorBad(Battle b)
        {
            foreach (Unit u in b.Units)
            {
                if (u.Down) continue;
                bool drawn = false;
                foreach (KeyValuePair<string, Rect> kv in BattleView.DevHeadRows(u)) if (kv.Key == "护甲条") drawn = true;
                if (drawn != Battle.ArmorMaxOf(u) > 0) return Nm(u) + u.Pos + " 护甲上限 " + Battle.ArmorMaxOf(u) + "，护甲条" + (drawn ? "画了" : "没画");
                if (u.IsAlly || u.Mood != Mood.Hostile) continue;
                CardDef c = b.CurrentCard(u);
                if (c == null || !c.Attacks || (c.Fx & CardFx.Disarm) != 0) continue;
                int shots, dmg = c.IsGun ? b.EnemyShotShown(u, c, out shots) : b.CardShownDamage(u);
                string icon = BattleView.DevHeadIcon(u);
                if (dmg <= 0 || !icon.Contains(" " + dmg)) return Nm(u) + u.Pos + " 头顶 " + icon + " 没写伤害 " + dmg;
            }
            return null;
        }

        private static string HcFind(Battle b, int n)
        {
            _hc.Clear();
            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) _hc.Add(u);
            return _hc.Count < n ? "人数 " + _hc.Count + "，要 " + n : null;
        }


        private static void HcRow(Battle b, int x, int y)
        {
            HcFoe(b, _hc[0], new Pos(x, y), CardKind.Rush, true, 70, false, 0, 0, true);
            HcFoe(b, _hc[1], new Pos(x + 1, y), CardKind.Slash, true, 45, true, 60, 4, true);
            HcFoe(b, _hc[2], new Pos(x + 2, y), CardKind.RunFire, true, 30, true, 35, 2, true);
        }


        private static string HcStealScene(Battle b)
        {
            if (_hc.Count < 7) return "没摆过人";
            for (int i = 0; i < 7; i++) { HcClear(_hc[i]); _hc[i].Pos = new Pos(13, i); }
            b.Difficulty = RunDifficulty.Master;
            Teleport(b, new Pos(4, 3));
            b.Player.States.Drop<BleedState>(); b.Player.Aimed = false;
            string why;
            if (b.DisarmHand() < 0 && !RunSession.DevHoldMelee("pipe_weapon", 0, out why)) return "左手拿不上铅管：" + why;
            if (b.Player.Items[(int)ItemKind.BasicBandage] <= 0) b.Player.Items[(int)ItemKind.BasicBandage] = 1;
            b.StealFilter = null;
            HcFoe(b, _hc[0], new Pos(5, 3), CardKind.Snatch, false, 70, false, 0, 0, true);
            HcFoe(b, _hc[1], new Pos(6, 3), CardKind.ThiefDisarm, true, 45, false, 0, 0, true);
            HcFoe(b, _hc[2], new Pos(7, 3), CardKind.RunFire, false, 70, false, 0, 0, true);
            HcFoe(b, _hc[3], new Pos(5, 4), CardKind.ScavPilfer, false, 50, false, 0, 0, true);
            HcFoe(b, _hc[4], new Pos(6, 4), CardKind.ScavSwing, true, 50, true, 60, 0, true);
            HcFoe(b, _hc[5], new Pos(7, 4), CardKind.ScavPry, false, 70, false, 0, 0, true);
            _hc[6].Stolen = (int)ItemKind.Food;
            HcFoe(b, _hc[6], new Pos(8, 3), CardKind.Flee, false, 70, false, 0, 0, true);
            return null;
        }


        private static string HcGrabBad()
        {
            bool[] want = { true, true, false, true, false, false, true };
            for (int i = 0; i < want.Length; i++)
                if (BattleView.DevGrabHead(_hc[i]) != want[i])
                    return Nm(_hc[i]) + _hc[i].Pos + "（" + _hc[i].Intent.Card + "）" + (want[i] ? "没高亮" : "不该高亮");
            return null;
        }

        private static void AddHeadCrowdSteps()
        {
            PeekEnter(HcRoom, "头顶最挤");
            HcStep("hc-row", "三个一排、下面两个，都翻脸，四个穿板，流血、疼痛、压制、目击者", "头顶各样东西互相不压，看得出各是谁的", b =>
            {
                string bad = HcFind(b, 7); if (bad != null) return bad;
                _hc[5].Pos = new Pos(12, 6); _hc[6].Pos = new Pos(13, 6);
                HcRow(b, 4, 3);
                HcFoe(b, _hc[3], new Pos(5, 4), CardKind.ScavPry, true, 50, true, 60, 0, true);
                HcFoe(b, _hc[4], new Pos(6, 4), CardKind.ScavGuard, false, 20, false, 35, 1, true);
                _hc[3].Cards.Shielded = true;
                Teleport(b, new Pos(3, 3));
                b.Player.States.Put(new BleedState(true, 0)); b.Player.Aimed = true;
                b.DevPutOnPlate(b.Player);
                return null;
            });
            HcStep("hc-boss", "头目 230 血、穿板、流血、疼痛、压制，左右各一个手下，你在下面", "头目的长血条、图标不压两边的人", b =>
            {
                if (_hc.Count < 7) return "没摆过人";
                for (int i = 0; i < 5; i++) { HcClear(_hc[i]); _hc[i].Pos = new Pos(13, i); }
                _hc[5].MaxHp = 230;
                HcFoe(b, _hc[5], new Pos(6, 3), CardKind.Spray, true, 165, true, 60, 5, true);
                HcFoe(b, _hc[6], new Pos(7, 3), CardKind.ScavPry, true, 50, false, 35, 0, true);
                HcFoe(b, _hc[3], new Pos(5, 3), CardKind.ScavSwing, false, 50, true, 0, 0, true);
                Teleport(b, new Pos(6, 4));
                return null;
            });
            HcStep("hc-top", "三个人贴着地图最上一行，穿板、带状态，你挨着", "没有东西伸出地图，也没有被夹下来压住", b =>
            {
                if (_hc.Count < 7) return "没摆过人";
                for (int i = 3; i < 7; i++) { HcClear(_hc[i]); _hc[i].Pos = new Pos(13, i); }
                HcRow(b, 5, 0);
                Teleport(b, new Pos(4, 0));
                return null;
            });
            HcStep("hc-steal", "伸手、夺械、顺手牵羊和别的意图混在一起，你手里拿着铅管、包里有绷带", "抢东西的四个人一眼认得出来", b => HcStealScene(b), null, HcGrabBad);
            HcStep("hc-steal-tip", "同上，指着伸手那个人的头顶图标", "小卡上也认得出这是抢东西的卡", b => HcStealScene(b), () => BattleView.DevHeadTip(_hc[0]));
            HcStep("hc-calm", "没发现你的四种人挨着，一个喝问，两个穿板", "特性图标、意图图标、喝问的数、护甲互相不压", b =>
            {
                if (_hc.Count < 7) return "没摆过人";
                Trait[] ts = { Trait.Look, Trait.Patrol, Trait.Wander, Trait.Erratic, Trait.Look };
                for (int i = 0; i < 5; i++)
                {
                    Unit u = _hc[i];
                    HcClear(u);
                    u.Pos = new Pos(4 + i, 3); u.Mood = Mood.Unaware; u.Trait = ts[i]; u.Patrol = null; u.Cards = null; u.Facing = Dir.Down;
                    if (i == 3) { u.ErraticKind = ErraticKind.Vertical; u.ErraticCells = null; }
                    if (i == 1) { u.Patrol = new[] { new Pos(5, 3), new Pos(5, 6) }; u.PatrolIndex = 1; u.PatrolOneWay = false; }
                    if (i % 2 == 0) u.Kit = null;
                    u.Hp = u.MaxHp;
                    TrPlan(b, u);
                }
                _hc[4].Mood = Mood.Challenging; _hc[4].ChallengeLeft = 2;
                _hc[5].Pos = new Pos(12, 6); _hc[6].Pos = new Pos(13, 6);
                Teleport(b, new Pos(1, 6));
                return null;
            });
            PeekEnter(HcWide, "头顶最挤，格子小");
            HcStep("hc-wide-row", "22 格宽的房间，五人一排、下面两个", "格子小的时候同样互相不压", b =>
            {
                string bad = HcFind(b, 7); if (bad != null) return bad;
                HcRow(b, 8, 3);
                HcFoe(b, _hc[3], new Pos(11, 3), CardKind.Stab, true, 70, false, 35, 0, true);
                HcFoe(b, _hc[4], new Pos(12, 3), CardKind.Sweep, false, 70, false, 0, 0, true);
                HcFoe(b, _hc[5], new Pos(9, 4), CardKind.Snatch, true, 50, true, 60, 0, true);
                HcFoe(b, _hc[6], new Pos(10, 4), CardKind.Pursue, false, 20, false, 35, 1, true);
                Teleport(b, new Pos(7, 3));
                b.Player.States.Put(new BleedState(true, 0)); b.Player.Aimed = true;
                return null;
            });
        }
    }
}
#endif
