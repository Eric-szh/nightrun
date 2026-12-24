#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class DevInspect
    {
        private static void SampleBarrelSteps()
        {

            MCheck("mbarrel-one", "四管霰弹枪单管开一下、再次射击一下：两次火光、两声枪", () => SampleBarrels("OneBarrel", 2, 1, 2));
            MCheck("mbarrel-all", "四管霰弹枪全管一起打：一次火光、一声枪，打空了不再次射击", () => SampleBarrels("AllBarrels", 1, 0, 4));

            MCheck("mbarrel-twice", "四管霰弹枪用连开两回的那一档、再次射击一下，附近的人全开打了：四次火光、四声枪", () => SampleBarrels(SampleGunPrefix + "twice", 4, 1, 4));
            MCheck("mbarrel-calm", "同上，别人都还没发现你", () => SampleBarrels(SampleGunPrefix + "twice", 4, 1, 4, calm: true));
            MCheck("mbarrel-quiet", "同上，附近全开打了，枪声是 0", () => SampleBarrels(SampleGunPrefix + "twice", 4, 1, 4, quiet: true));
            PeekEnter(CardsShotgunRoom, "拿双管的精锐多一手");
            MCheck("mbarrel-foe", "拿双管霰弹枪的精锐这回合多一手，接连开两枪、中间不走动：两次火光、两声枪", FoeBarrels);
        }


        private static Unit SampleBarrelReady(Battle b, string id, out HeldItem h)
        {
            h = null;
            GnTipOff();
            if (b == null || !Ready(b) || (h = GnHoldInBattle(b, "quad_shotgun")) == null) return null;
            h.Loaded = h.Weapon.Magazine;
            b.Player.Hp = b.Player.MaxHp;
            b.Player.Stamina = b.Cfg.StaminaMax;
            foreach (Unit u in Others(b)) { u.MaxHp = u.Hp = 999; u.StunTurns = 2; u.Mood = Mood.Hostile; }
            BattleView.DevReset();
            for (int i = 0; i < 6 && FireModes.IdOf(h.Weapon.ModeNow) != id; i++) BattleView.DevSwitchMode(1);
            if (FireModes.IdOf(h.Weapon.ModeNow) != id) { Fail("按钮换不到 " + id + "，停在 " + FireModes.IdOf(h.Weapon.ModeNow)); return null; }
            return GnAim(b, 1);
        }


        private static string SampleBarrels(string mode, int pulls, int again, int rounds, bool calm = false, bool quiet = false)
        {
            Battle b = Cur();
            HeldItem h;
            if (!PutCharm(1)) return "不对：put_state 没放上";
            Unit t = SampleBarrelReady(b, mode, out h);
            if (t == null) return "不对：没摆好，" + _why;
            var bad = new List<string>();
            if (h.Loaded != 4) bad.Add("装着 " + h.Loaded + " 发，应该 4");
            if (calm) foreach (Unit u in Others(b)) if (u != t) u.Mood = Mood.Unaware;
            if (quiet) h.Weapon.Noise = 0;
            int ev = b.Events.Count, loaded = h.Loaded, shells = SampleCasings();
            BattleView.DevMuzzleMark();
            BattleView.DevDo(BattleAction.Shoot(1, t.Id));
            List<BattleView.DevMuzzle> lit = BattleView.DevMuzzleRun();
            BattleView.DevRedraw();

            List<BattleEvent> mine = b.Events.Skip(ev).ToList(), blasts = mine.FindAll(e => e.Type == EventType.ShotgunBlast && e.UnitId == b.Player.Id);
            int did = mine.Count(e => e.Type == EventType.FiredAgain), heard = mine.Count(e => e.Type == EventType.Noise && e.TargetId == NoiseKind.Gunshot);
            if (heard > 0 != calm) bad.Add("场面没摆对：枪声那件事记了 " + heard + " 件");
            if (did != again) bad.Add("再次射击 " + did + " 次，应该 " + again);
            if (blasts.Count != rounds) bad.Add("打出 " + blasts.Count + " 把弹丸，应该 " + rounds);
            if (loaded - h.Loaded != rounds) bad.Add("弹匣少了 " + (loaded - h.Loaded) + "，应该 " + rounds);
            string hand = BattleView.DevHandText(1);
            if (!hand.Contains(h.Loaded + "/" + h.Weapon.Magazine)) bad.Add("右手格子没写 " + h.Loaded + "/" + h.Weapon.Magazine + "：" + hand);
            if (SampleCasings() - shells != rounds) bad.Add("弹壳多了 " + (SampleCasings() - shells) + " 枚，应该 " + rounds);
            if (lit.Count != pulls) bad.Add("火光 " + lit.Count + " 次，应该 " + pulls);
            if (BattleView.DevMuzzleSounds != pulls) bad.Add("枪声 " + BattleView.DevMuzzleSounds + " 声，应该 " + pulls);
            if (BattleView.DevShotSounds().Count != Math.Min(2, pulls)) bad.Add("播成的枪声文件：" + string.Join("、", BattleView.DevShotSounds().ToArray()) + "；没播成：" + string.Join("、", BattleView.DevSoundsFailed.ToArray()));
            var said = new List<string>();
            for (int i = 0; i < lit.Count; i++)
            {
                said.Add(lit[i].At.ToString("0.00") + " 秒");
                if (lit[i].Sounds != i + 1) bad.Add("第 " + (i + 1) + " 次火光时响过 " + lit[i].Sounds + " 声");
                if (i > 0 && lit[i].At - lit[i - 1].At < 0.1f) bad.Add("第 " + (i + 1) + " 次火光和前一次叠在一起");
                if (lit.Count != pulls || blasts.Count != rounds) continue;

                BattleEvent e = blasts[i * rounds / pulls];
                UnityEngine.Vector2 a = BattleView.DevChest(e.From), way = BattleView.DevChest(e.To) - a;
                float off = (lit[i].From - a).magnitude / BattleView.DevCell;
                if (off > 0.5f) bad.Add("第 " + (i + 1) + " 次火光离枪口 " + off.ToString("0.00") + " 格");
                if (UnityEngine.Vector2.Dot(lit[i].Dir, way.normalized) < 0.5f) bad.Add("第 " + (i + 1) + " 次火光没朝着目标");
            }
            return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "：火光 " + string.Join("、", said.ToArray()) + "，枪声 " + BattleView.DevMuzzleSounds + "，枪声的事件 " + heard + " 件，弹匣 " + loaded + " 到 " + h.Loaded + "，弹壳加 " + (SampleCasings() - shells);
        }


        private static string FoeBarrels()
        {

            string said = "";
            for (int i = 1; i <= 12; i++)
            {
                if (i > 1) _sgU.Pos = new Pos(12, 2);
                bool set;
                said = FoeBarrelsOnce(out set);
                if (set) return said + "，第 " + i + " 次摆成";
            }
            return "不对：摆了 12 次都没摆成，最后一次" + said;
        }


        private static string FoeBarrelsOnce(out bool set)
        {
            set = false;
            Battle b = Cur();
            if (b == null || !Ready(b) || !SgSetup(b)) return "不对：没摆好";
            _sgU.Gun = new HeldItem { Weapon = Weapons.Gun("double_barrel_shotgun", 12, 85, 75, 30, 100, 45, b.Cfg), Loaded = 2 };
            if (_sgU.Gun.Weapon.Barrels != 2) return "不对：不是双管";
            _sgU.Gun.Weapon.JamPermille = 0;
            _sgU.Tier = 2;
            _sgU.States.Put(new EliteHandsState(1));
            b.Player.Hp = b.Player.MaxHp = 999;
            ForceCard(b, _sgU, CardKind.ShotgunBlast);
            BattleView.DevReset();
            int ev = b.Events.Count;
            BattleView.DevMuzzleMark();
            BattleView.DevDo(BattleAction.EndTurn());
            List<BattleView.DevMuzzle> lit = BattleView.DevMuzzleRun();
            List<BattleEvent> mine = b.Events.Skip(ev).ToList(), blasts = mine.FindAll(e => e.Type == EventType.ShotgunBlast);
            var bad = new List<string>();
            int one = mine.FindIndex(e => e.Type == EventType.ShotgunBlast), two = mine.FindLastIndex(e => e.Type == EventType.ShotgunBlast);
            if (blasts.Count != 2 || blasts.Exists(e => e.UnitId != _sgU.Id)) return "开了 " + blasts.Count + " 枪";
            if (mine.FindIndex(one, two - one, e => e.Type == EventType.Moved || e.Type == EventType.RoundStart) >= 0) return "两枪之间有人走动";
            set = true;
            if (lit.Count != 2) bad.Add("火光 " + lit.Count + " 次，应该 2");
            if (BattleView.DevMuzzleSounds != 2) bad.Add("枪声 " + BattleView.DevMuzzleSounds + " 声，应该 2");
            for (int i = 0; i < lit.Count && i < blasts.Count && lit.Count == 2; i++)
                if ((lit[i].From - BattleView.DevChest(blasts[i].From)).magnitude > 0.5f * BattleView.DevCell) bad.Add("第 " + (i + 1) + " 次火光不在他枪口");
            return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "：开 " + blasts.Count + " 枪，火光 " + string.Join("、", lit.Select(x => x.At.ToString("0.00") + " 秒").ToArray()) + "，枪声 " + BattleView.DevMuzzleSounds;
        }


        private static int SampleCasings() { return GameBridge.CountCasings() + GameBridge.DevLooseCasings(Abilities.UsedCasingFor(12)); }
    }
}
#endif
