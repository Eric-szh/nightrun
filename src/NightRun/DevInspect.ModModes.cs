#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class DevInspect
    {
        private const string TapMode = SampleGunPrefix + "tap", BrokenMode = SampleGunPrefix + "broken";
        private const string UnlikeForecast = "真打调的动作和预告时不一样";

        private static string OfSample(string key) { return GameText.OfMod(SampleMod, key); }


        private static Unit SampleModeReady(Battle b, string id, out HeldItem h)
        {
            h = null;
            GnTipOff();
            if (b == null || !Ready(b) || (h = GnHoldInBattle(b, "triple_rifle")) == null) return null;
            h.Loaded = h.Weapon.Magazine;
            b.Player.Hp = b.Player.MaxHp;
            foreach (Unit u in Others(b)) { u.MaxHp = u.Hp = 999; u.StunTurns = 2; u.Mood = Mood.Hostile; }
            BattleView.DevReset();
            for (int i = 0; i < 6 && FireModes.IdOf(h.Weapon.ModeNow) != id; i++) BattleView.DevSwitchMode(1);
            if (FireModes.IdOf(h.Weapon.ModeNow) != id) { Fail("按钮换不到 " + id + "，停在 " + FireModes.IdOf(h.Weapon.ModeNow)); return null; }
            return GnAim(b, 1);
        }

        private static int SampleShots(Battle b, int from) { return b.Events.Skip(from).Count(e => (e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss) && e.UnitId == b.Player.Id); }

        private static void SampleModeSteps()
        {
            string res = "";
            Unit t = null;
            _steps.Add(new Step
            {
                Slug = "mmode-card", Name = "换到测试小 mod 登的“点射两发”，指着敌人",
                Look = "右手旁边的模式按钮画着两发子弹的图标，不糊、不出按钮；牌子上写 3 点行动点，有“再次射击几率 100%”和“后续射击视……而定”各一行，和别的行一个样子，不出框",
                Stage = () =>
                {
                    Battle b = Cur();
                    HeldItem h;
                    if (!PutCharm(1)) return Fail("put_state 没放上");
                    t = SampleModeReady(b, TapMode, out h);
                    if (t == null) return false;
                    BattleView.DevRedraw();
                    BattleView.DevSelectHand(1);
                    BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                    BattleView.DevHover(t.Pos.X, t.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    HeldItem h = b.Player.Hands[1];
                    string badge = Flat(BattleView.DevBadgeText);
                    ShotPreview v = b.PreviewShot(1, t);
                    var bad = new List<string>();
                    if (b.ShotCost(h.Weapon) != 3) bad.Add("报 " + b.ShotCost(h.Weapon) + " 点");
                    if (v.Shots != 2) bad.Add("预告 " + v.Shots + " 发");
                    if (!badge.Contains(Loc.T("nightrun.battle.row_again", 100))) bad.Add("牌子没写再次射击");
                    if (!badge.Contains(Loc.T(v.Unsure ? "nightrun.battle.row_unsure" : v.Depends ? "nightrun.battle.row_depends" : "nightrun.battle.row_chancy"))) bad.Add("牌子没写后面几发视什么而定");
                    if (!v.Depends && !v.Chancy) bad.Add("预告说后面几发是定的");
                    string word = BattleView.DevHandMode(1);
                    if (word.Trim() != "") bad.Add("有图标还写着字“" + word + "”");
                    return (bad.Count == 0 ? "对" : "不对") + "：牌子 " + badge + (bad.Count == 0 ? "" : "；" + string.Join("；", bad.ToArray()));
                },
            });
            _steps.Add(new Step
            {
                Slug = "mmode-tap", Name = "带着测试护身符用“点射两发”开一次：花 3 点，再次射击一下",
                Look = "战斗记录里开枪的几行后面有“再次射击”那一句，再跟第二下的几行，没有红字报错", LogTail = 10,
                Stage = () =>
                {
                    Battle b = Cur();
                    HeldItem h;
                    t = SampleModeReady(b, TapMode, out h);
                    if (t == null) return false;
                    int ap = b.Player.AP, ev = b.Events.Count, loaded = h.Loaded;
                    BattleView.DevDo(BattleAction.Shoot(1, t.Id));
                    BattleView.DevSettle();
                    int shots = SampleShots(b, ev), again = b.Events.Skip(ev).Count(e => e.Type == EventType.FiredAgain);
                    var bad = new List<string>();
                    if (ap - b.Player.AP != 3) bad.Add("花了 " + (ap - b.Player.AP) + " 点");
                    if (again != 1) bad.Add("再次射击 " + again + " 次");
                    if (shots < 4 || shots > 6) bad.Add("两下一共 " + shots + " 发，应该 4 到 6");
                    if (loaded - h.Loaded != shots) bad.Add("少 " + (loaded - h.Loaded) + " 发子弹，打了 " + shots);
                    if (!BattleView.DevLogHas(Loc.T("nightrun.skill.log_again", "", "").Split('。', '.')[0].Trim())) bad.Add("记录里没有再次射击那一句");
                    if (GunRegistry.Messages.Exists(m => m.Contains(UnlikeForecast))) bad.Add("日志说真打和预告不一样");
                    res = bad.Count == 0 ? "对：两下 " + shots + " 发，花 3 点" : "不对：" + string.Join("；", bad.ToArray());
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () => res,
            });
            MCheck("mmode-sneak", "偷袭 +50% 那条加成：同一个人同一把枪，伤害正好一倍半", () =>
            {
                Battle b = Cur();
                HeldItem h;
                t = SampleModeReady(b, "Burst", out h);
                if (t == null) return "不对：没摆好";
                Func<bool, DamageCalc> pct = sneak =>
                {
                    var q = new StatAsk(b, Ways.Gun, b.Player, t) { W = h.Weapon, Stand = b.Player.Pos, At = t.Pos, Hit = HitFacts.Plain };
                    q.Hit.Sneak = sneak;
                    return StatLines.Mul(Stat.Damage, q, DamageCalc.Of(1000));
                };
                DamageCalc on = pct(true), off = pct(false);
                return (on.Num * off.Den * 2 == off.Num * on.Den * 3 ? "对" : "不对") + "：偷袭 " + on.Num + "/" + on.Den + "，平时 " + off.Num + "/" + off.Den;
            });
            _steps.Add(new Step
            {
                Slug = "mmode-broken", Name = "换到故意抛错的那一档开一次：打出的一发照算，没打的退回弹匣，这一档停用",
                Look = "右手的模式按钮写“连发”；没有卡住，牌子照常", LogTail = 5,
                Stage = () =>
                {
                    Battle b = Cur();
                    HeldItem h;
                    t = SampleModeReady(b, BrokenMode, out h);
                    if (t == null) return false;
                    int ev = b.Events.Count, loaded = h.Loaded;
                    BattleView.DevDo(BattleAction.Shoot(1, t.Id));
                    BattleView.DevSettle();
                    ((Func<string, string, bool>)GunApi.Lookup("drop_state"))(SampleMod, "charm");
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevRedraw();
                    BattleView.DevHover(t.Pos.X, t.Pos.Y);
                    var bad = new List<string>();
                    int shots = SampleShots(b, ev);
                    if (shots != 1) bad.Add("打了 " + shots + " 发");
                    if (loaded - h.Loaded != 1) bad.Add("弹匣少了 " + (loaded - h.Loaded));
                    if (b.ModeOf(h.Weapon).Mode != FireMode.Burst) bad.Add("没退回连发");
                    if (!GunRegistry.Messages.Exists(m => m.Contains(BrokenMode) && m.Contains("样板故意抛的错"))) bad.Add("日志里没写");
                    string why;
                    if (!b.CanApply(BattleAction.Shoot(1, t.Id), out why)) bad.Add("停用以后开不了枪：" + why);
                    res = bad.Count == 0 ? "对：打一发、退一发，退回连发，日志里有" : "不对：" + string.Join("；", bad.ToArray());
                    return true;
                },
                Check = () => res,
            });
        }
    }
}
#endif
