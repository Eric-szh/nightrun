#if !NR_RELEASE
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private const string AcCell = "corp_presence_anchor_cell";
        private const int AcFull = 500;

        private static int AcPower(string key) { GameItem c = Gn(key); return c != null ? GameBridge.ChargeOf(c, RunSession.Config).Energy : -1; }

        private static bool AcInto(string key, string holder)
        {
            GameItem cell = GnSpawn(AcCell, key);
            if (cell == null) return Fail("锚牌电池没生成");
            GraphUtils.TryAcceptAll(Gn(holder), cell, -1);
            return GameBridge.CellIn(Gn(holder)) == cell || Fail(holder + " 没收下锚牌电池");
        }

        private static void AcSettle(string holder)
        {
            foreach (HandOption o in RunSession.DevCarriedNow.Options) if (o.Item == Gn(holder)) { o.Held = Cur().Player.Hands[1]; GameBridge.SettleCell(o, RunSession.Config); }
        }

        private static void AddAnchorCellSteps()
        {
            AcLoad();
            ExpEnter("range-half", "锚牌电池");
            int cap = 0, left = 0, shots = 0;
            string text = "";
            SqStep("ac-gun", "右手傍身开一枪", "右手块第二行写着锚牌电池自己的名字、余弹和满弹 41，字不出框", b =>
            {
                HeldItem h = GnHoldInBattle(b, "vge_escort");
                if (h == null) return false;
                cap = h.Cap;
                left = h.Loaded;
                Unit t = GnAim(b, 1);
                if (t == null) return false;
                BattleView.DevReset();
                BattleView.DevDo(BattleAction.Shoot(1, t.Id));
                BattleView.DevSettle();
                shots = left - b.Player.Hands[1].Loaded;
                BattleView.DevRedraw();
                text = BattleView.DevHandText(1);
                AcSettle("vge_escort");
                return true;
            }, b => MtWant("满弹 " + cap + "，该是 " + AcFull / b.Cfg.CellPerShot, cap == AcFull / b.Cfg.CellPerShot && left == cap)
                + MtWant("没打出去", shots > 0)
                + MtWant("打了 " + shots + " 发，电剩 " + AcPower("in_gun"), AcPower("in_gun") == AcFull - shots * b.Cfg.CellPerShot)
                + MtWant("手块没写它的名字：" + text, text.Contains(Gn("in_gun").name)));
            SqStep("ac-baton", "右手眩晕警棍，打到电着人", "右手块写着“电击”、余下几次和锚牌电池的名字，字不出框", b =>
            {
                string why;
                if (!RunSession.DevHoldMelee("stun_baton", 1, out why)) return Fail("警棍拿不到右手：" + why);
                if (GearWindow.ItemIn(1) != Gn("stun_baton")) return Fail("右手不是插着锚牌电池的那根");
                cap = b.Player.Hands[1].Cap;
                left = b.Player.Hands[1].Loaded;
                Unit t = Others(b)[0];
                t.MaxHp = t.Hp = 9999;
                foreach (Pos p in new[] { new Pos(t.Pos.X - 1, t.Pos.Y), new Pos(t.Pos.X + 1, t.Pos.Y), new Pos(t.Pos.X, t.Pos.Y - 1), new Pos(t.Pos.X, t.Pos.Y + 1) })
                    if (Free(b, p)) { b.Player.Pos = p; break; }
                BattleView.DevReset();
                for (int i = 0; i < 8 && b.Player.Hands[1].Loaded == left; i++)
                {
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleAction hit = BattleAction.Melee(1, t.Id);
                    if (!b.CanApply(hit, out why)) return Fail("打不了：" + why);
                    BattleView.DevDo(hit);
                    BattleView.DevSettle();
                }
                shots = left - b.Player.Hands[1].Loaded;
                BattleView.DevRedraw();
                text = BattleView.DevHandText(1);
                AcSettle("stun_baton");
                return true;
            }, b => MtWant("能电 " + cap + " 下，该是 " + AcFull / b.Cfg.ShockCellPerHitBaton, cap == AcFull / b.Cfg.ShockCellPerHitBaton && left == cap)
                + MtWant("电了 " + shots + " 下", shots == 1)
                + MtWant("电剩 " + AcPower("in_baton"), AcPower("in_baton") == AcFull - shots * b.Cfg.ShockCellPerHitBaton)
                + MtWant("手块没写它的名字：" + text, text.Contains(Gn("in_baton").name)));
            SqStep("ac-turret", "从辅助格放下炮塔", "炮塔站在你旁边，左下角小队栏有它一格", b =>
            {
                BattleView.DevReset();
                b.Player.AP = b.Cfg.ActionPoints;
                Pos at = b.Player.Pos;
                foreach (Pos p in new[] { new Pos(at.X - 1, at.Y), new Pos(at.X + 1, at.Y), new Pos(at.X, at.Y - 1), new Pos(at.X, at.Y + 1) }) if (Free(b, p)) { at = p; break; }
                BattleView.DevSquadStale();
                if (!BattleView.DevActPress(TuPlace)) return Fail("没有放置这个按钮：" + BattleView.DevSquadLine);
                BattleView.DevClick(at.X, at.Y, false);
                BattleView.DevClick(at.X, at.Y, false);
                BattleView.DevSettle();
                _tuUnit = b.Units.Find(u => u.Kind == TuKind && !u.Down);
                return _tuUnit != null || Fail("没放下：" + BattleView.DevSquadLine);
            }, b => MtWant("放下时电剩 " + AcPower("in_turret"), AcPower("in_turret") > 0 && AcPower("in_turret") <= AcFull));
            int before = 0;
            SqStep("ac-turret-turn", "结束回合，炮塔照常耗电", "炮塔还站着", b =>
            {
                before = AcPower("in_turret");
                foreach (Unit u in Others(b)) u.Mood = Mood.Hostile;
                return BattleView.DevDo(BattleAction.EndTurn()) || Fail("结束不了回合");
            }, b =>
            {
                string note = "电 " + before + " → " + AcPower("in_turret") + "；" + GameBridge.DevTooltipText(Gn("turret")).Replace("\n", " ");
                GnLine(note);
                return MtWant("没扣电：" + note, AcPower("in_turret") < before && AcPower("in_turret") > AcFull / 2) + MtWant("停机了", !_tuUnit.Down);
            });
        }


        private static void AcLoad()
        {
            _steps.Add(new Step
            {
                Slug = "ac-load", Name = "傍身、眩晕警棍、炮塔各装一块锚牌电池", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    if (GnSpawn("vge_escort") == null) return Fail("傍身没生成");
                    if (GnSpawn("stun_baton") == null) return Fail("警棍没生成");
                    _tuItem = GnSpawn(TurretParts.TurretId, "turret");
                    if (_tuItem == null) return Fail("炮塔没生成");
                    foreach (string id in new[] { "vge_escort", "stun_baton", "turret" }) { GameItem had = GameBridge.CellIn(Gn(id)); if (had != null) had.Destroy(); }
                    if (!AcInto("in_gun", "vge_escort") || !AcInto("in_baton", "stun_baton") || !AcInto("in_turret", "turret")) return false;
                    GnReread("锚牌电池", "vge_escort", "stun_baton");
                    GameSlotInventory slot = GearWindow.DevSlot(GearWindow.FirstUtilitySlot);
                    if (slot.childItem != null) slot.childItem.Destroy();
                    GraphUtils.TryAcceptAll(slot, _tuItem, -1);
                    if (_tuItem.parentInventory != slot) return Fail("炮塔进不了辅助格");
                    AllyGear.Pull("摆炮塔");
                    return true;
                },
                Check = () =>
                {
                    CellCharge c = GameBridge.ChargeOf(Gn("in_gun"), RunSession.Config);
                    string name = GameBridge.CellName(c.Type);
                    bool ok = c.Energy == AcFull && c.MaxEnergy == AcFull && name == Gn("in_gun").name;
                    return (ok ? "对" : "不对") + "：三样都收下了，电 " + c.Energy + "/" + c.MaxEnergy + "，名字“" + name + "”；" + TuText(_tuItem);
                }
            });
        }
    }
}
#endif
