#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {

        private static string _psMid;
        private const string PsNoTurn = "插的那一手没轮到";

        private static partial class PlayShowScenes
        {

            private static void Live(string what, Func<Battle, string> read, Func<string> act)
            {
                Battle b = Cur();
                string was = read(b), trouble = act();
                string now = read(b);
                Battle seen = PlayScreen.DevPicked;
                string shown = seen == null ? "没在播" : read(seen);
                ProbeLog.Line(PsLog + "外|" + what + "|真局 " + was + " → " + now + "|画面 " + shown + "|报了 " + PlayScreen.DevOutside
                    + "|差 " + (seen == null ? "" : string.Join("；", ShownDiff.Between(seen, b).List.Where(c => c.UnitId == b.Player.Id).Select(c => c.ToString()).ToArray())));
                if (trouble != null) _psMid = what + "：没做成，" + trouble;
                else if (now == was) _psMid = what + "：真局没变，局面没摆成（" + now + "）";
                else if (shown != now) _psMid = what + "：没当场变，真局 " + now + "，画面还是 " + shown;
            }

            private static string Gun(Battle b, int hand)
            {
                HeldItem h = b.Player.Hands[hand];
                if (h == null || h.Weapon == null) return "空";
                WeaponSpec w = h.Weapon;
                return w.Id + " " + h.Loaded + "/" + h.Cap + " 弹匣 " + w.Magazine + " 命中 " + w.HitPct + " 配件 " + w.Parts;
            }

            private static void AddOutside(List<PsScene> all)
            {
                PsScene cell = Add(all, "19", "两个人依次过来打，播到一半把手上警棍的电池拔出来", Hall, EventType.Moved);
                cell.Set = b =>
                {
                    string why = "", gone;
                    bool held = RunSession.DevHoldMelee("stun_baton", 1, out why);
                    for (int k = 0; k < 20 && !held && why.StartsWith("地面放不下") && GameBridge.DevMakeRoom(out gone, true); k++) held = RunSession.DevHoldMelee("stun_baton", 1, out why);
                    if (!held) return Fail("警棍拿不到右手：" + why);
                    GameItem baton = GearWindow.ItemIn(1);
                    if (GameBridge.CellIn(baton) == null)
                    {
                        GameItem it = WSpawn("energy_credit");
                        if (it == null) return Fail("电池放不到地面上");
                        b.Player.AP = 9;
                        GraphUtils.TryAcceptAll(baton, it, -1);
                        BattleView.DevRedraw();
                        BattleView.DevSettle();
                    }
                    if (GameBridge.CellIn(baton) == null || b.Player.Hands[1].Loaded <= 0) return Fail("警棍里没有电");
                    return Sturdy(b);
                };
                cell.Mid = () => Live("拔电池", b => Gun(b, 1), () =>
                {
                    if (!GameBridge.DevToGround(GameBridge.CellIn(GearWindow.ItemIn(1)))) return "电池放不到地面上";
                    BattleView.CellTick(1f);
                    return null;
                });

                PsScene fit = Add(all, "19b", "两个人依次过来打，播到一半给手上的枪装配件", Hall, EventType.Moved);
                fit.Set = b => HoldGun(b, SmgId, "“和平使者”冲锋枪") && Sturdy(b);
                fit.Mid = () => Live("装配件", b => Gun(b, GunHand(Cur())), () =>
                {
                    string why;
                    GameItem gun = GearWindow.ItemIn(GunHand(Cur()));
                    foreach (string id in new[] { "grip_express", "scope_variable", "silencer_makeshift", "laser_toy" })
                        if (GameBridge.DevFitMod(gun, id, out why)) { RunSession.WatchParts(); return null; }
                    return "四种配件都装不上";
                });

                PsScene tool = Add(all, "19c", "两个人依次过来打，播到一半身上的剪线钳有了或没了", Hall, EventType.Moved);
                tool.Set = b => { RunSession.DevCutterOverride = null; RunSession.DevLooseNow(); return Sturdy(b); };
                tool.Mid = () => Live("剪线钳", b => b.HasWireCutter.ToString(), () =>
                {
                    RunSession.DevCutterOverride = !Cur().HasWireCutter;
                    RunSession.DevLooseNow();
                    RunSession.DevCutterOverride = null;
                    return null;
                });

                PsScene bag = Add(all, "19d", "两个人依次过来打，播到一半往身上添备弹", Hall, EventType.Moved);
                bag.Set = b => HoldGun(b, SmgId, "“和平使者”冲锋枪") && Sturdy(b);
                bag.Mid = () => Live("添备弹", b => b.MyAmmoCopy().Values.Sum().ToString(), () =>
                {
                    GameItem box = WSpawn("small_pistol_ammo");
                    if (box == null) return "弹药放不到地面上";
                    RunSession.DevBookIn(box);
                    return null;
                });

                PsScene intent = Add(all, "19e", "两个人依次过来打，播到一半点“攻击预告”", Hall, EventType.Moved);
                intent.Set = Sturdy;
                intent.Mid = () =>
                {

                    for (int i = 0; i < 2; i++)
                    {
                        BattleView.DevToggleIntents();
                        if (_psMid == null && BattleView.DevIntentLit != BattleView.DevAllIntents) _psMid = "点攻击预告：开着 " + BattleView.DevAllIntents + "，按钮亮着 " + BattleView.DevIntentLit;
                    }
                };

                foreach (PsScene s in new[] { cell, fit, tool, bag, intent }) { s.MidAt = 2; s.Acts.Add(End); }

                PsScene aim = Add(all, "19f", "先选中目标再开火，手块上“将要占的后坐力”当场撤掉", Hall, EventType.ShotHit);
                aim.Set = b =>
                {
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    Angry(b);
                    Foe(b, 0).Hp = Foe(b, 0).MaxHp = 300;
                    return true;
                };
                aim.MidAt = 1;
                aim.Mid = () => { if (BattleView.DevRecoilMarked) _psMid = "开火以后，手块上还画着将要占的后坐力"; };
                aim.Acts.Add(b =>
                {
                    Unit t = Foe(b, 0);
                    BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                    if (!BattleView.DevRecoilMarked) _psMid = "选中目标，手块上没画将要占的后坐力：局面没摆成";
                    return BattleAction.Shoot(GunHand(b), t.Id);
                });
            }

            private static bool Sturdy(Battle b)
            {
                Angry(b);
                b.Player.MaxHp = b.Player.Hp = 200;
                return true;
            }
        }
    }

    internal static partial class RunSession
    {
        internal static void DevBookIn(GameItem item) { BookIn(new List<GameItem> { item }, BookRules.BoxTaken); }
    }

    internal static partial class BattleView
    {

        internal static void DevToggleIntents() { string was = _hint; ToggleIntents(); _hint = was; _hintText.text = was ?? ""; }
        internal static bool DevIntentLit { get { return _btnIntent != null && _btnIntent.Primary; } }
        internal static bool DevRecoilMarked { get { return _kickAdd[0] + _kickAdd[1] > 0 || _recoilAim[0] || _recoilAim[1]; } }
    }
}
#endif
