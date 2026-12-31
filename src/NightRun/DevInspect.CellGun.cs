#if !NR_RELEASE
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private const string CgGun = "vge_escort";

        private static HeldItem CgHeld(Battle b) { return b.Player.Hands[1]; }

        private static string CgSaw(Battle b) { return "（槽里 " + Cell(Gn(CgGun)) + "，弹匣 " + CgHeld(b).Loaded + "/" + CgHeld(b).Cap + "，行动点 " + b.Player.AP + "，手块 '" + BattleView.DevHandText(1) + "'）"; }

        private static void AddCellGunSteps()
        {
            _steps.Add(new Step
            {
                Slug = "cg-load", Name = "清空，放傍身（插一块能量电池），身上一块 2 型电池", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    GameItem gun = GnSpawn(CgGun);
                    if (gun == null) return Fail("傍身没生成");
                    GameItem had = GameBridge.CellIn(gun);
                    if (had != null) had.Destroy();
                    GraphUtils.TryAcceptAll(gun, GnSpawn("energy_credit", "cg_old"), -1);
                    if (GnSpawn("energy_credit_ext", "cg_new") == null) return Fail("2 型电池没生成");
                    GnReread("改枪窗口换电池", CgGun);
                    return true;
                }
            });
            ExpEnter("range-half", "改枪窗口换电池", GnSeed);

            SqStep("cg-pull", "打开改枪窗口，把电池拆到地面", "右手块写着没装电池", b =>
            {
                if (GnHoldInBattle(b, CgGun) == null) return false;
                b.Player.AP = b.Cfg.ActionPoints;
                Gn(CgGun).contentWindow.Show();
                GameBridge.DevToGround(Gn("cg_old"));
                return true;
            }, b => MtWant("弹数没归零" + CgSaw(b), CgHeld(b).Loaded == 0) + MtWant("拆下花了行动点" + CgSaw(b), b.Player.AP == b.Cfg.ActionPoints));
            SqStep("cg-insert", "把 2 型电池插进去", "右手块写着 2 型电池、弹数是满的", b =>
            {
                b.Player.AP = b.Cfg.ActionPoints;
                GraphUtils.TryAcceptAll(Gn(CgGun), Gn("cg_new"), -1);
                return true;
            }, b => MtWant("没插进去" + CgSaw(b), GameBridge.CellIn(Gn(CgGun)) == Gn("cg_new"))
                + MtWant("弹数没当场变" + CgSaw(b), CgHeld(b).Loaded > 0 && CgHeld(b).Loaded == CgHeld(b).Cap)
                + MtWant("没扣换弹的行动点" + CgSaw(b), b.Player.AP == b.Cfg.ActionPoints - b.HeroReloadCostIn(1)));
            SqStep("cg-short", "拆下来，行动点 0，再插旧的那块", "右手块写着没装电池", b =>
            {
                GameBridge.DevToGround(Gn("cg_new"));
                b.Player.AP = 0;
                GraphUtils.TryAcceptAll(Gn(CgGun), Gn("cg_old"), -1);
                return true;
            }, b => MtWant("行动点不够还插进去了" + CgSaw(b), GameBridge.CellIn(Gn(CgGun)) == null && CgHeld(b).Loaded == 0));
            foreach (Step s in _steps) if (s.Slug.StartsWith("cg-")) s.Pause = 0.6f;
        }
    }
}
#endif
