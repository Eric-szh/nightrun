#if !NR_RELEASE

using System.Collections.Generic;
using System.Linq;
using System;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{










    internal static partial class DevInspect
    {
        private static GameItem _gun;
        private static int _gunW;

        private static void AddTwoHandSteps()
        {
            int first = _steps.Count;
            AddTwoHandStepsInner();



            for (int k = first; k < _steps.Count; k++)
            {
                Step st = _steps[k];
                if (st.Shot || st.Check == null) continue;
                st.Pause = System.Math.Max(st.Pause, 0.45f);
            }
        }

        private static void AddTwoHandStepsInner()
        {
            ExpEnter("range-half", "双手武器");

            _steps.Add(new Step
            {
                Slug = "twohand-bar", Name = "半掩体后：右手换成“壁垒”霰弹枪（左手原来有东西先放下）；鼠标停在左手格子上，再点左手",
                Look = "底栏左手格子压暗，两行'左手　双手持握''“壁垒”霰弹枪为双手武器'，不压到右边；右手格子亮着（现在用的手），右侧换弹、换子弹两个小按钮照旧；"
                     + "提示行'双手持握：“壁垒”霰弹枪为双手武器，另一只手无法持有物品或近战。取下该武器不消耗行动点。'一行放得下；"
                     + "装备窗口左手格没有东西，里面是这把霰弹枪的灰图（压暗、半透明、整把枪按比例缩进格子），格子顶上标签'双手持握'放得下；左手格没有变宽，装备窗口没压住地面窗口",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!HoldGun(b, ShotgunId, "“壁垒”霰弹枪")) return false;
                    if (!b.Player.Hands[1].Weapon.TwoHanded) return Fail("右手那把霰弹枪不是双手武器（WeaponSpec.TwoHanded 为假）");
                    BattleView.DevRedraw();
                    BattleView.DevHoverHand(0);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string text = BattleView.DevHandText(0), hint = BattleView.DevHintLine, tip = GearWindow.DevTooltip(0);
                    string gl = GearWindow.DevHandSlot(0), gr = GearWindow.DevHandSlot(1);
                    int now = BattleView.DevClickHand(0);
                    bool ok = b.Player.Hands[0] == null && text.Contains("双手持握") && hint.StartsWith("双手持握：") && tip.Contains("双手持握") && now == 1
                        && gl.StartsWith("双手持握；灰图") && gl.Contains("shotgun") && gr == "右手；无灰图";
                    return (ok ? "对：" : "不对：") + "左手格子'" + text + "'；提示行'" + hint + "'；装备窗口左手格提示框'" + tip + "'；点左手后现在用的手 " + now
                        + "；装备窗口左手格'" + gl + "'、右手格'" + gr + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "twohand-refuse", Name = "半掩体后：把一件单手的东西放进装备窗口的左手格（走原版格子收东西的路）",
                Look = "东西没进左手格（弹回原处）；提示行'无法将铅管（或别的单手物品）放入左手：右手的“壁垒”双动式霰弹枪为双手武器。'；行动点没少",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    GameItem item = RunSession.DevOneHandItem();
                    if (item == null) return Fail("带着的东西里没有单手能拿的");
                    BattleView.DevReset();
                    b.Player.AP = b.Cfg.ActionPoints;
                    Toast.DevClear();
                    string why;
                    bool put = GearWindow.DevPut(0, item, out why);
                    _note = item.name + (put ? " 放进去了（不该）" : " 没放进去：" + why);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string hint = Toast.DevRecentText;
                    bool ok = GearWindow.ItemIn(0) == null && b.Player.Hands[0] == null && b.Player.AP == b.Cfg.ActionPoints
                        && Toast.DevSaw("无法将") && Toast.DevSaw("为双手武器");
                    return (ok ? "对：" : "不对：") + _note + "；提示条'" + hint + "'；行动点 " + b.Player.AP;
                }
            });

            _steps.Add(new Step
            {
                Slug = "twohand-bandage", Name = "半掩体后：生命少 3，双击止血绷带（拿着霰弹枪也照常能用）", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    b.Player.Hp = System.Math.Max(10, b.Player.MaxHp - 30);
                    if (b.Player.Items[(int)ItemKind.HemoBandage] <= 0) b.Player.Items[(int)ItemKind.HemoBandage] = 1;
                    b.Player.AP = b.Cfg.ActionPoints;
                    _note = BattleView.UseItem(ItemKind.HemoBandage) ? "用上了" : "没用上";
                    return true;
                },
                Check = () =>
                {
                    string hint = BattleView.DevHintLine;
                    bool ok = _note == "用上了" && !hint.StartsWith("双手持握");
                    return (ok ? "对：" : "不对：") + _note + "；提示行'" + hint + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "twohand-route", Name = "房间之间：丢下房间，右手仍是“壁垒”霰弹枪",
                Look = "状态栏'左手　双手持握'一行（和'左手　空'一样高）；右手两行（名字、'弹匣 …　普通弹　备弹 …　伤害 …'）和右边两个小按钮照旧",
                Stage = () =>
                {
                    if (RunSession.DevState == null) return Fail("还没出门");
                    RunSession.DevAbandonRoom();
                    _roomOk = false;
                    _room = "route";
                    if (!RunSession.DevStage("route", 0)) return Fail("摆不出路线图");
                    RunSession.DevShowRoute();
                    return true;
                },
                Check = () =>
                {
                    string left = RunSession.DevHandStatus(0), right = RunSession.DevHandStatus(1);
                    string gl = GearWindow.DevHandSlot(0);
                    int w, w0; bool over;
                    string win = GearWindow.DevWindowInfo(out w, out w0, out over);
                    _gunW = w;
                    bool ok = left == "双手持握" && right.Contains("霰弹枪") && gl.StartsWith("双手持握；灰图") && !over && w > w0;
                    return (ok ? "对：" : "不对：") + "左手'" + left + "'；右手'" + right + "'；装备窗口左手格'" + gl + "'；装备窗口" + win + (over ? "，压住了" : "");
                }
            });


            _steps.Add(new Step
            {
                Slug = "twohand-gear-left", Name = "房间之间：把霰弹枪从右手挪到左手（走原版格子收东西的路）", Shot = false,
                Stage = () =>
                {
                    GameItem gun = GearWindow.ItemIn(1);
                    if (gun == null) return Fail("右手格里没有霰弹枪");
                    _gun = gun;
                    string why;
                    _note = GearWindow.DevPut(0, gun, out why) ? "挪过去了" : "没挪过去：" + why;
                    return true;
                },
                Check = () =>
                {
                    string gl = GearWindow.DevHandSlot(0), gr = GearWindow.DevHandSlot(1);
                    int w, w0; bool over;
                    string win = GearWindow.DevWindowInfo(out w, out w0, out over);
                    bool ok = GearWindow.ItemIn(0) == _gun && GearWindow.ItemIn(1) == null
                        && gl == "左手；无灰图" && gr.StartsWith("双手持握；灰图") && gr.Contains("shotgun")
                        && !over && w == _gunW;
                    return (ok ? "对：" : "不对：") + _note + "；左手格'" + gl + "'、右手格'" + gr + "'；装备窗口" + win
                        + "（右手拿着时 " + _gunW + "）" + (over ? "，压住了" : "");
                }
            });

            AddGearDrop("twohand-gear-clear", 0, "左手");

            _steps.Add(new Step
            {
                Slug = "twohand-gear-right", Name = "房间之间：把霰弹枪从地面放回右手（走原版格子收东西的路）", Shot = false,
                Stage = () =>
                {
                    if (_gun == null) return Fail("没有那把霰弹枪");
                    string why;
                    _note = GearWindow.DevPut(1, _gun, out why) ? "放回去了" : "没放回去：" + why;
                    return true;
                },
                Check = () =>
                {
                    string gl = GearWindow.DevHandSlot(0), gr = GearWindow.DevHandSlot(1);
                    int w, w0; bool over;
                    string win = GearWindow.DevWindowInfo(out w, out w0, out over);
                    bool ok = GearWindow.ItemIn(1) == _gun && GearWindow.ItemIn(0) == null
                        && gl.StartsWith("双手持握；灰图") && gr == "右手；无灰图" && !over && w == _gunW;
                    return (ok ? "对：" : "不对：") + _note + "；左手格'" + gl + "'、右手格'" + gr + "'；装备窗口" + win
                        + "（第一次右手拿着时 " + _gunW + "）" + (over ? "，压住了" : "");
                }
            });

            AddHandFull452Steps();

            AddGearDrop("twohand-gear-clear2", 1, "右手");

            _steps.Add(new Step
            {
                Slug = "twohand-drop-center", Name = "两只手空着：问手格收不收这把霰弹枪，枪身图中心给在远离格子的地方（看板 418：放不放得下只看鼠标指在哪）", Shot = false,
                Stage = () => _gun != null ? true : Fail("没有那把霰弹枪"),
                Check = () =>
                {
                    var far = new UnityEngine.Vector2(-5000f, -5000f);
                    var parts = new System.Collections.Generic.List<string>();
                    bool ok = GearWindow.ItemIn(0) == null && GearWindow.ItemIn(1) == null;
                    for (int h = 0; h < 2; h++)
                    {
                        SlotMarker m = GearWindow.DevSlot(h).TryInventorySlot(_gun, 1, far, _gun.modifiedShape, _gun.modifiedState);
                        int n = m != null ? m.numTransfer : -1;
                        ok &= n == 1;
                        parts.Add((h == 0 ? "左手" : "右手") + "格收 " + n);
                    }
                    return (ok ? "对：" : "不对：") + string.Join("，", parts.ToArray()) + "（应各为 1）";
                }
            });

            _steps.Add(new Step
            {
                Slug = "twohand-drag-scale", Name = "背包窗口缩着时拿起这把枪、窗口复原后放下：拖动图的缩放一直是 1（看板 418）", Shot = false,
                Stage = () => _gun != null ? true : Fail("没有那把霰弹枪"),
                Check = () =>
                {
                    GameItemElement el = _gun as GameItemElement;
                    PixelWindow bag = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.afterhourWindow : null;
                    if (el == null || el.fakeMiddle == null || bag == null) return "不对：没有拖动图或背包窗口";
                    UnityEngine.Vector3 was = bag.rectTransform.localScale;
                    float up, down;
                    try
                    {
                        bag.rectTransform.localScale = new UnityEngine.Vector3(0.9f, 0.9f, 1f);
                        el.ToggleFakeBackground(true, 1f, 1f);
                        up = el.fakeMiddle.rectTransform.localScale.x;
                        bag.rectTransform.localScale = UnityEngine.Vector3.one;
                        el.ToggleFakeBackground(false, 1f, 1f);
                        down = el.fakeMiddle.rectTransform.localScale.x;
                    }
                    finally { bag.rectTransform.localScale = was; }
                    bool ok = UnityEngine.Mathf.Abs(up - 1f) < 0.001f && UnityEngine.Mathf.Abs(down - 1f) < 0.001f;
                    return (ok ? "对：" : "不对：") + "拿起时拖动图缩放 " + up.ToString("0.###") + "，放下后 " + down.ToString("0.###") + "（应都是 1）";
                }
            });


            ExpEnter("range-half", "沿用上一间房在用的手");
            SkCheck("lasthand", "左手匕首、右手手枪：用左手离开再进房还是左手，用右手同理；左手那件放下后回到默认（拿枪的手）", () =>
            {
                LayoutEntry e = FindLayout("range-half");
                if (e == null || Cur() == null) { _why = "没进房间"; return null; }
                string why;
                if (!RunSession.DevHoldMelee("combat_knife", 0, out why)) { _why = "左手拿不到战斗匕首：" + why; return null; }
                if (!RunSession.DevHoldGun(false, out why)) { _why = "右手拿不到手枪：" + why; return null; }
                var got = new System.Collections.Generic.List<string>();
                foreach (int h in new[] { 0, 1, 0 })
                {
                    BattleView.DevClickHand(h);
                    if (!RunSession.DevJump(e, true)) { _why = "再进房进不去"; return null; }
                    got.Add(BattleView.DevHand.ToString());
                }
                RunSession.DevAbandonRoom();
                GameItem knife = GearWindow.ItemIn(0);
                if (knife == null) { _why = "左手格是空的"; return null; }
                GameBridge.DevToGround(knife);
                if (!RunSession.DevJump(e, true)) { _why = "放下匕首后进不去房间"; return null; }
                got.Add(BattleView.DevHand.ToString());
                string s = string.Join("、", got.ToArray());
                return (s == "0、1、0、1" ? "对：" : "不对：") + "四次进房在用的手 " + s + "（应为 0、1、0、1）";
            });
            _steps.Add(new Step
            {
                Slug = "lasthand-look", Name = "左手拿回匕首、换到左手后进下一间房",
                Look = "右栏上面那块手块（左手，战斗匕首）亮着，下面右手的手枪不亮",
                Stage = () =>
                {
                    LayoutEntry e = FindLayout("range-half");
                    string why;
                    if (e == null || !RunSession.DevHoldMelee("combat_knife", 0, out why)) return Fail("左手拿不回战斗匕首");
                    BattleView.DevClickHand(0);
                    return RunSession.DevJump(e, true) || Fail("再进房进不去");
                },
                Check = () => (BattleView.DevHand == 0 ? "对" : "不对") + "：进房后在用的手 " + BattleView.DevHand + "（应为 0）"
            });
        }


        private static void AddGearDrop(string slug, int hand, string handName)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = "房间之间：把霰弹枪从" + handName + "放到地面", Shot = false,
                Stage = () =>
                {
                    if (_gun == null || GearWindow.ItemIn(hand) != _gun) return Fail(handName + "格里不是那把霰弹枪");
                    GameBridge.DevToGround(_gun);
                    return true;
                },
                Check = () =>
                {
                    string gl = GearWindow.DevHandSlot(0), gr = GearWindow.DevHandSlot(1);
                    int w, w0; bool over;
                    string win = GearWindow.DevWindowInfo(out w, out w0, out over);
                    bool ok = GearWindow.ItemIn(0) == null && GearWindow.ItemIn(1) == null && gl == "左手；无灰图" && gr == "右手；无灰图"
                        && !over && w == w0;
                    return (ok ? "对：" : "不对：") + "左手格'" + gl + "'、右手格'" + gr + "'；装备窗口" + win + (over ? "，压住了" : "");
                }
            });
        }
    }
}

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static void AddHandFull452Steps()
        {
            _steps.Add(new Step
            {
                Slug = "hand452-under", Name = "房间之间：右手那一栏的格子中心（压在枪上）和栏的左下角、右下角（格子外的框里）各问一次鼠标底下是哪只手", Shot = false,
                Stage = () =>
                {
                    if (GearWindow.ItemIn(1) == null) return Fail("右手格是空的");
                    BagDock.Hold("hand452", true);
                    return true;
                },
                Check = () =>
                {
                    GameSlotInventory slot = GearWindow.DevSlot(1);
                    MachineryPanel panel = GearWindow.DevHandPanel(1);
                    Vector2[] points =
                    {
                        Point452(slot.rectTransform, slot.widthPixels, slot.heightPixels, 0.5f, 0.5f),
                        Point452(panel.rectTransform, panel.widthPixels, panel.heightPixels, 0.05f, 0.96f),
                        Point452(panel.rectTransform, panel.widthPixels, panel.heightPixels, 0.95f, 0.96f),
                    };
                    bool ok = true;
                    var parts = new System.Collections.Generic.List<string>();
                    foreach (Vector2 p in points)
                    {
                        int hand = HandFull.HandAt(p, null);
                        ok &= hand == 1;
                        parts.Add(hand.ToString());
                    }
                    int below = HandFull.HandAt(Point452(panel.rectTransform, panel.widthPixels, panel.heightPixels, 0.5f, 3f), null);
                    ok &= below == -1;
                    return (ok ? "对：" : "不对：") + "中心、左下角、右下角认到第 " + string.Join("、", parts.ToArray()) + " 只手（应都是 1），栏下面两个栏高处认到 " + below
                        + "（应是 -1）；格子 " + slot.widthPixels + "x" + slot.heightPixels + "，栏 " + panel.widthPixels + "x" + panel.heightPixels;
                }
            });

            _steps.Add(new Step
            {
                Slug = "hand452-full", Name = "房间之间：一件单手的东西松手落在占着的右手格上、落在空着的左手格上各一次", Shot = false,
                Stage = () =>
                {
                    GameItem item = RunSession.DevOneHandItem();
                    GameItem there = GearWindow.ItemIn(1);
                    if (item == null || there == null || item == there || GearWindow.ItemIn(0) != null) return Fail("要右手占着、左手空着、另有一件单手能拿的");
                    Toast.DevClear();
                    HandFull.Release(1, item, 0);
                    bool empty = HandFull.Judge(2, false, null);
                    HandFull.Release(3, item, 1);
                    bool full = HandFull.Judge(4, false, null);
                    BagDock.Hold("hand452", false);
                    _note = "空手格" + (empty ? "写了（不该）" : "没写") + "，占着的右手" + (full ? "写了" : "没写（该写）");
                    _hand452 = !empty && full;
                    return true;
                },
                Check = () =>
                {
                    string note = Toast.DevRecentText;
                    GameItem there = GearWindow.ItemIn(1);
                    bool ok = _hand452 && there != null && Toast.DevSaw("需先取下右手的" + there.name) && note.StartsWith("无法将");
                    return (ok ? "对：" : "不对：") + _note + "；提示条'" + note + "'";
                }
            });
        }

        private static bool _hand452;


        private static Vector2 Point452(RectTransform rt, int w, int h, float x, float y)
        {
            Canvas canvas = rt.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            return RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(new Vector3(w * x, -h * y, 0f)));
        }
    }
}

namespace NightRun
{











    internal static partial class DevInspect
    {
        private static Unit _duT1, _duT2;
        private static Pos _duDest;
        private static int _duFrom;
        private static int _duStamina;
        private static int _duPain;
        private static int _duFed, _duWater;
        private static Unit _duWatcher;
        private static Pos _duWatchStand;


        private static bool DuReady(Battle b)
        {
            if (!Ready(b)) return false;
            b.Player.Stamina = b.Cfg.StaminaMax;
            b.Player.Pain = 0;
            return true;
        }


        private static HandOption DuGun(int k)
        {
            List<HandOption> guns = RunSession.DevGuns().Where(o => o != null && o.Item != null && o.IsGun && !TwoHands.Of(o.Held)).ToList();
            guns = guns.OrderBy(o => o.Held.Weapon.Caliber == 22 ? 0 : 1).ThenBy(o => o.Held.Weapon.Suppressed > 0 ? 1 : 0).ToList();
            return k < guns.Count ? guns[k] : null;
        }


        private static bool DuHold(Battle b, int hand, GameItem item, string label)
        {
            if (item == null) return Fail(label + "：没有这件东西");
            string why = "";
            bool ok = false;
            for (int k = 0; k < 4 && !ok; k++)
            {
                if (b != null) b.Player.AP = b.Cfg.ActionPoints;
                ok = GearWindow.DevPut(hand, item, out why);
                string gone;
                if (!ok && (!why.Contains("拿不出来") || !GameBridge.DevMakeRoom(out gone, true))) break;
            }
            if (b != null) b.Player.AP = b.Cfg.ActionPoints;
            return ok || Fail(label + " 放不进" + (hand == 0 ? "左手" : "右手") + "格：" + why);
        }


        private static void DuGunsReady(Battle b)
        {
            for (int h = 0; h < 2; h++)
            {
                HeldItem x = b.Player.Hands[h];
                if (x == null || x.Weapon == null || !x.Weapon.IsGun) continue;
                x.Loaded = x.Weapon.Magazine;
                x.Jammed = false;
                x.Weapon.JamPermille = 0;
                x.Weapon.Care = 1000;
            }
        }


        private static bool DuTwoGuns(Battle b)
        {
            HandOption g1 = DuGun(0), g2 = DuGun(1);
            if (g1 == null || g2 == null) return Fail("带着的单手枪不到两把");
            if (!DuHold(b, 1, g1.Item, g1.Name) || !DuHold(b, 0, g2.Item, g2.Name)) return false;
            if (!b.VolleyHands()) return Fail("两只手的格子放好了，规则里两只手不都是单手枪：" + RunSession.DevHandLine(0) + "；" + RunSession.DevHandLine(1));
            DuGunsReady(b);
            _note = "左手 " + g2.Name + "，右手 " + g1.Name;
            return true;
        }


        private static void DuHostile(Battle b)
        {
            foreach (Unit u in b.Units.Where(x => !x.IsAlly && !x.Down).ToList())
            {
                u.Mood = Mood.Hostile;
                u.Grenade = -1;
                u.MaxHp = Math.Max(u.MaxHp, 500);
                u.Hp = u.MaxHp;
                u.Pain = 0;
                u.States.Drop<BleedState>();
                if (u.Brain != null) PlanSure(b, u);
            }
        }


        private static List<Unit> DuFoes(Battle b)
        {
            return b.Units.Where(u => !u.IsAlly && !u.Down && !u.Pest).OrderBy(u => b.Grid.RangeCells(b.Player.Pos, u.Pos)).ToList();
        }





        private static bool DuBeside(Battle b, bool second, Func<Unit, Pos, bool> ok)
        {
            foreach (Unit t in DuFoes(b))
            {
                foreach (Pos s in b.Grid.Steps)
                {
                    Pos stand = t.Pos + s;
                    if (stand != b.Player.Pos && !Free(b, stand)) continue;
                    if (!b.Grid.Adjacent(stand, t.Pos) || !ok(t, stand)) continue;
                    Unit t2 = null;
                    if (second)
                    {
                        t2 = DuFoes(b).FirstOrDefault(u => u != t);
                        if (t2 == null) continue;

                        Pos spot = new Pos(-1, -1);
                        if (b.Grid.Adjacent(stand, t2.Pos)) spot = t2.Pos;
                        else
                            foreach (Pos s2 in b.Grid.Steps)
                            {
                                Pos c = stand + s2;
                                if (c == t.Pos || !Free(b, c) || !b.Grid.Adjacent(stand, c)) continue;
                                spot = c;
                                break;
                            }
                        if (spot.X < 0) continue;
                        t2.Pos = spot;
                    }
                    if (b.Player.Pos != stand) Teleport(b, stand);
                    _duT1 = t;
                    _duT2 = t2;
                    DuHostile(b);
                    BattleView.DevRedraw();
                    return true;
                }
            }
            return Fail("找不到能站在某人旁边的空格" + (second ? "（还要再挪一个人过来）" : ""));
        }





        private static bool DuPryLine(Battle b, bool wall, bool vertical = false)
        {
            Unit t = DuFoes(b).FirstOrDefault(u => u.FeelsPain && u.Pain + b.Cfg.PryCrashPain <= b.Cfg.PainMax) ?? DuFoes(b).FirstOrDefault();
            if (t == null) return Fail("房间里没有站着的人");
            Pos bestC = new Pos(-1, -1), bestS = new Pos(-1, -1), bestD = new Pos(-1, -1);
            int best = int.MaxValue;

            Pos[] dirs = vertical ? new[] { new Pos(0, 1), new Pos(0, -1) } : new[] { new Pos(1, 0), new Pos(-1, 0), new Pos(0, 1), new Pos(0, -1) };
            for (int y = 0; y < b.Grid.H; y++)
                for (int x = 0; x < b.Grid.W; x++)
                {
                    Pos c = new Pos(x, y);
                    if (c != t.Pos && !Free(b, c)) continue;
                    foreach (Pos d in dirs)
                    {
                        Pos s = new Pos(c.X - d.X, c.Y - d.Y), dest = new Pos(c.X + d.X, c.Y + d.Y);
                        if (s != b.Player.Pos && !Free(b, s)) continue;
                        bool ok = wall ? b.Grid.InBounds(dest) && b.Grid.Get(dest) == Terrain.FullCover : Free(b, dest) && dest != b.Player.Pos;
                        if (!ok) continue;
                        int score = Math.Abs(c.X - t.Pos.X) + Math.Abs(c.Y - t.Pos.Y);
                        if (score < best) { best = score; bestC = c; bestS = s; bestD = dest; }
                    }
                }
            if (bestC.X < 0) return Fail("找不到" + (wall ? "身后是墙" : "身后空着") + "的站位");
            t.Pos = bestC;
            Teleport(b, bestS);
            Pos dd; Unit bumped;
            bool crash = b.PryCrashes(t, out dd, out bumped);
            if (crash != wall || dd != bestD) return Fail("摆好了，规则算出来的不对：撞上 " + crash + "（预期 " + wall + "），落点 " + dd + "（预期 " + bestD + "）");
            _duT1 = t;
            _duDest = bestD;
            DuHostile(b);
            BattleView.DevRedraw();
            return true;
        }


        private static bool DuVolleySpot(Battle b)
        {
            Pos best = new Pos(-1, -1);
            int bestScore = int.MaxValue;
            Unit b1 = null, b2 = null;
            Pos was = b.Player.Pos;
            for (int y = 0; y < b.Grid.H; y++)
                for (int x = 0; x < b.Grid.W; x++)
                {
                    Pos p = new Pos(x, y);
                    if (p != was && !Free(b, p)) continue;
                    b.Player.Pos = p;
                    string why;
                    var can = DuFoes(b).Where(u => b.Grid.RangeCells(p, u.Pos) >= 2 && b.Grid.RangeCells(p, u.Pos) <= 6
                                                   && b.CanApply(BattleAction.Volley(1, u.Id, u.Id), out why)).Take(2).ToList();
                    if (can.Count < 2 || b.Units.Any(u => !u.IsAlly && !u.Down && b.Grid.Adjacent(p, u.Pos))) continue;
                    int score = Math.Abs(b.Grid.RangeCells(p, can[0].Pos) - 4) + Math.Abs(b.Grid.RangeCells(p, can[1].Pos) - 4);
                    if (score < bestScore) { bestScore = score; best = p; b1 = can[0]; b2 = can[1]; }
                }
            b.Player.Pos = was;
            if (best.X < 0) return Fail("找不到同时看得见两个人的站位");
            Teleport(b, best);
            _duT1 = b1;
            _duT2 = b2;
            return true;
        }






        private static bool DuWatcher(Battle b, bool lightOn)
        {
            int bonus = b.Cfg.LightVisionBonus;
            int plain = b.Conspicuous() - (lightOn ? bonus : 0);
            foreach (Unit u in DuFoes(b))
            {
                Dir keep = u.Facing;
                for (int y = 0; y < b.Grid.H; y++)
                    for (int x = 0; x < b.Grid.W; x++)
                    {
                        Pos p = new Pos(x, y);
                        if (p != b.Player.Pos && !Free(b, p)) continue;
                        u.Facing = DirUtil.Toward(u.Pos, p, keep);
                        if (b.Sees(u, p, false, u.VisionCells + plain) || !b.Sees(u, p, false, u.VisionCells + plain + bonus)) continue;

                        foreach (Unit o in b.Units.Where(z => !z.IsAlly && !z.Down && z != u).ToList())
                        {
                            o.Mood = Mood.Hostile;
                            o.Grenade = -1;
                            if (o.Brain != null) PlanSure(b, o);
                        }
                        u.Mood = Mood.Unaware;
                        if (b.Player.Pos != p) Teleport(b, p);
                        _duWatcher = u;
                        _duWatchStand = p;
                        BattleView.DevRedraw();
                        return true;
                    }
                u.Facing = keep;
            }
            return Fail("找不到'平常看不见、开手电看得见'的人和站位（视野 " + b.Cfg.VisionCells + " 格，手电 +" + bonus + "）");
        }

        private static void AddDualSteps()
        {

            SkCheck("dual-put", "撬棍放进辅助格 1（GearWindow.DevPut 4），开饱食水分；出门时体力是满的（Loadout.Stamina = -1）", () =>
            {
                RunSession.DevAbandonRoom();
                Rules.Loadout st0 = RunSession.DevState;
                int stAtStart = st0 != null ? st0.Stamina : -99;
                RunSession.DevStartNeeds();
                string via = "带着的", why;
                List<GameItem> all = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
                GameItem bar = all != null ? all.FirstOrDefault(x => x != null && x.identifier == Abilities.CrowbarId) : null;
                if (bar == null) bar = SkSpawn(Abilities.CrowbarId, out via);
                if (bar == null) { _why = "撬棍生成失败"; return null; }
                if (!GearWindow.DevPut(GearWindow.FirstUtilitySlot, bar, out why)) { _why = "撬棍放不进辅助格 1：" + why; return null; }
                Rules.Loadout st = RunSession.DevState;
                bool ok = st != null && st.UtilityCrowbar && GearWindow.ItemIn(GearWindow.FirstUtilitySlot) == bar && stAtStart == -1;
                return (ok ? "对" : "不对") + "：撬棍从" + via + "放进辅助格；房间之间的状态 撬棍 " + (st != null && st.UtilityCrowbar) + "（预期 True）；出门时体力 " + stAtStart + "（预期 -1 = 满）";
            });
            SkCheck("dual-tips", "撬棍、手电筒、能量饮料的'[夜行]'词条（每行不超过 22 个字）", () =>
            {
                var bad = new List<string>();
                var want = new Dictionary<string, string[]>
                {
                    { Abilities.CrowbarId, new[] { "可撬开上锁的门", "推撞 " + RunSession.Config.PryCost + " 行动点、体力 " + RunSession.Config.PryStamina, "置于辅助格", "疼痛 +" + RunSession.Config.PryCrashPain } },
                    { Abilities.FlashlightId, new[] { "照明时他人察觉距离 +" + RunSession.Config.LightVisionBonus, "即为照明", "置于辅助格时可晃眼（" + RunSession.Config.DazzleCost + " 行动点，体力 " + RunSession.Config.DazzleStamina + "）" } },
                    { RunSession.EnergyDrinkId, new[] { "饮用：体力 +" + RunSession.Config.StaminaEnergyDrink } },
                };
                foreach (KeyValuePair<string, string[]> kv in want)
                {
                    GameItem it = GameBridge.DevSpawnLoose(kv.Key);
                    if (it == null) { bad.Add(kv.Key + " 生成失败"); continue; }
                    string t = GameBridge.DevTooltipText(it);
                    string prob = TipProblem(t);
                    if (prob != null) bad.Add(kv.Key + prob);
                    foreach (string w in kv.Value) if (!t.Contains(w)) bad.Add(kv.Key + " 缺 '" + w + "'");
                    _index.AppendLine("    " + kv.Key + "：" + Flat(t));
                    GraphUtils.DestroyIfUnplaced(it, "nightrun.dev");
                }
                return bad.Count == 0 ? "对：三种都有该有的行、每行不超过 22 个字" : "不对：" + string.Join("；", bad.ToArray());
            });
            _steps.Add(new Step
            {
                Slug = "dual-crowbar-tip", Name = "辅助格里那根撬棍的原版提示框",
                Look = "提示框'[夜行]'那一段：钝器那一行、'可撬开上锁的门：必定成功，有噪音'，下面'推撞 1 行动点、体力 2：推开相邻一人'，灰字'持于手中或置于辅助格时可用''推不动则撞上：疼痛 +2，有闷响'；字不出框",
                Stage = () =>
                {
                    GameItem bar = GearWindow.ItemIn(GearWindow.FirstUtilitySlot);
                    return bar != null ? SkTip(bar) : Fail("辅助格 1 是空的");
                },
                Check = () => SkTipCheck(GearWindow.ItemIn(GearWindow.FirstUtilitySlot), "推撞 ", "置于辅助格时可用", "有闷响")
            });
            _steps.Add(new Step { Slug = "dual-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { F21TipOff(); return true; } });


            ExpEnter("den-clear-1", "双持、推撞、调息");
            _steps.Add(new Step
            {
                Slug = "dual-menu", Name = "两只手各一把 .22、辅助格里有撬棍：鼠标停在底栏锈橙框里的'齐射'按钮上（整屏）",
                Look = "底栏右边锈橙框里：推撞按钮暗着（身边没人），齐射按钮亮着；常驻的调息按钮暗着（体力已满）；没有弹出菜单；底栏左边是齐射的讲解（每发命中 -15，两行以内、不出底栏）；"
                     + "右栏第四根条'体力'满格、右边'10/10'；两只手在右栏，都带换弹、换子弹小按钮",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (!DuTwoGuns(b)) return false;
                    if (!DuVolleySpot(b)) return false;
                    DuHostile(b);
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    int row = BattleView.DevSkillMenuRows.Split('｜').ToList().FindIndex(r => r.StartsWith("齐射"));
                    if (row < 0) return Fail("底栏没有齐射按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevHoverSkillRow(row);
                    _note = BattleView.DevBarLayout;
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    RulesConfig c = b.Cfg;
                    string rows = BattleView.DevSkillMenuRows, hint = BattleView.DevSkillHint ?? "", bar = BattleView.DevStaminaBar;
                    string pryTip = BattleView.DevSkillTip("推撞") ?? "", breTip = BattleView.DevSkillTip("调息") ?? "";
                    bool ok = rows.Contains("推撞（" + c.PryCost + " 行动点，体力 " + c.PryStamina + "） 暗") && rows.Contains("齐射（" + b.CostOf(ActionType.Volley).Ap + " 行动点，体力 " + c.VolleyStamina + "） 亮")
                              && !BattleView.DevBreatheUsable && !rows.Contains("调息") && !rows.Contains("连击") && !rows.Contains("抵近")
                              && hint.StartsWith("齐射（") && (c.VolleyHitPenalty > 0 ? hint.Contains("-" + c.VolleyHitPenalty) : !hint.Contains("命中 -")) && bar == c.StaminaMax + "/" + c.StaminaMax
                              && b.PryTool() == Abilities.SlotHand && breTip.Contains("体力已满") && pryTip.Contains("相邻没有");
                    return (ok ? "对" : "不对") + "：锈橙框按钮 '" + rows + "'；调息按钮亮 " + BattleView.DevBreatheUsable + "；讲解 '" + hint + "'；体力条 '" + bar + "'；撬棍在 " + b.PryTool() + "（预期 " + Abilities.SlotHand + " 辅助格）；推撞讲解 '" + pryTip + "'；调息讲解 '" + breTip + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "dual-volley-pick", Name = "齐射选人：先点右手要打的人，再点左手要打的另一个人（还没确认）",
                Look = "两个人各一块命中牌子，大字'右手 N%''左手 M%'，下面灰字那一行末尾有'齐射 -15'；两条白色瞄准线从你身上左右两侧出；两人站的格子一个蓝（先点的）一个蓝（选上的）；底栏上面一行'再次点击或按 Enter 键确认。右键取消。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    DuGunsReady(b);
                    if (!DuVolleySpot(b)) return false;
                    DuHostile(b);
                    BattleView.DevReset();
                    if (BattleView.DevSelectHand(1) != 1) return Fail("换不到右手");
                    if (!BattleView.DevPickSkill("volley")) return Fail("底栏没有齐射按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false);
                    BattleView.DevClick(_duT2.Pos.X, _duT2.Pos.Y, false);
                    _note = "右手打 " + Nm(_duT1) + "，左手打 " + Nm(_duT2);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _duT1 == null || _duT2 == null) return "不对：房间没了";
                    string badge = BattleView.DevBadgeText ?? "", hint = BattleView.DevSkillHint ?? "", cells = BattleView.DevTrapCells;
                    int volleys = badge.Split(new[] { "齐射 -" + b.Cfg.VolleyHitPenalty }, StringSplitOptions.None).Length - 1;

                    bool pen = b.Cfg.VolleyHitPenalty > 0 ? volleys == 2 : !badge.Contains("齐射 -");
                    bool ok = BattleView.DevDualFirst == _duT1.Id && cells.Contains("(" + _duT2.Pos.X + "," + _duT2.Pos.Y + ")*") && pen && badge.Contains("｜") && hint.StartsWith("再次点击");
                    return (ok ? "对" : "不对") + "：第一个 " + BattleView.DevDualFirst + "（预期 " + _duT1.Id + "）；能点的格子 '" + cells + "'；牌子里'齐射 -" + b.Cfg.VolleyHitPenalty + "' " + volleys + " 处（预期 2）；牌子 '" + badge + "'；提示行 '" + hint + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "dual-volley-fire", Name = "再点第二个人：齐射，两把枪挨着开（连拍）",
                Look = "先右手那把（子弹从你身上偏右出）打第一个人，紧跟着左手那把（偏左出）打第二个人，消音的那把没有火光；记录两行'齐射：右手射击小偷N。''齐射：左手射击小偷M。'各跟着结果；右栏体力条少 3",
                Frames = 40, IntervalMs = 60, LogTail = 10,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _duT1 == null || _duT2 == null) return Fail("没选好人");
                    _duFrom = b.Events.Count;
                    _duStamina = b.Player.Stamina;
                    return true;
                },
                Act = () => { BattleView.DevClick(_duT2.Pos.X, _duT2.Pos.Y, false); return true; },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    List<BattleEvent> ev = b.Events.Skip(_duFrom).ToList();
                    var shots = ev.Where(e => e.Type == EventType.DualShot).ToList();
                    bool two = shots.Count == 2 && shots[0].Amount == 1 && shots[0].TargetId == _duT1.Id && shots[1].Amount == 0 && shots[1].TargetId == _duT2.Id;
                    bool one = false;
                    bool ok = (two || one) && b.Player.Stamina == _duStamina - b.Cfg.VolleyStamina && BattleView.DevLogHas("齐射：右手射击") && BattleView.DevLogHas("齐射：左手射击")
                              && BattleView.DevStaminaBar == b.Player.Stamina + "/" + b.Cfg.StaminaMax;
                    return (ok ? "对" : "不对") + "：齐射事件 " + shots.Count + " 件（" + string.Join("、", shots.Select(e => (e.Amount == 0 ? "左手→" : "右手→") + e.TargetId).ToArray()) + "）；体力 " + _duStamina + " → " + b.Player.Stamina
                         + "（体力条 '" + BattleView.DevStaminaBar + "'）；行动点 " + b.Player.AP;
                }
            });
            _steps.Add(new Step { Slug = "dual-pause1", Name = "连拍之后多等几秒（不截图）", Shot = false, Pause = 2.5f, Stage = () => true });
            _steps.Add(new Step
            {
                Slug = "dual-volley-used", Name = "同一回合再看齐射按钮：压暗，鼠标停在上面（整屏）",
                Look = "锈橙框里'齐射'按钮暗着；底栏左边提示行写'本回合已齐射。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return Fail("房间没了");
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    int row = BattleView.DevSkillMenuRows.Split('｜').ToList().FindIndex(r => r.StartsWith("齐射"));
                    if (row < 0) return Fail("底栏没有齐射按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevHoverSkillRow(row);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string rows = BattleView.DevSkillMenuRows, hint = BattleView.DevSkillHint ?? "";
                    bool ok = rows.Contains("齐射（" + b.CostOf(ActionType.Volley).Ap + " 行动点，体力 " + b.Cfg.VolleyStamina + "） 暗") && hint.Contains("本回合已齐射。");
                    return (ok ? "对" : "不对") + "：锈橙框按钮 '" + rows + "'；提示行 '" + hint + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "dual-twin-pick", Name = "两只手换成战斗匕首、菜刀，两个人贴着你；连击选人：先点一个、再点另一个（还没确认）",
                Look = "两个人各一块牌子'右手 N%''左手 N%'，灰字是近战命中怎么算的；底栏上面一行'再次点击或按 Enter 键确认。右键取消。'；左下装备窗口两只手是匕首和菜刀",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    string why;
                    if (!RunSession.DevHoldMelee("combat_knife", 0, out why)) return Fail("左手拿不到战斗匕首：" + why);

                    if (!RunSession.DevHoldMelee("kitchen_knife", 1, out why)) return Fail("右手拿不到菜刀：" + why);
                    if (!b.TwinHands()) return Fail("规则里两只手不都是近战武器：" + RunSession.DevHandLine(0) + "；" + RunSession.DevHandLine(1));
                    if (!DuBeside(b, true, (t, s) => true)) return false;
                    DuReady(b);
                    BattleView.DevReset();
                    if (BattleView.DevSelectHand(1) != 1) return Fail("换不到右手");
                    _note = "菜单：" + BattleView.DevSkillMenuRows;
                    if (!BattleView.DevPickSkill("twin")) return Fail("底栏没有连击按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false);
                    BattleView.DevClick(_duT2.Pos.X, _duT2.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _duT1 == null || _duT2 == null) return "不对：房间没了";
                    string badge = BattleView.DevBadgeText ?? "", hint = BattleView.DevSkillHint ?? "";
                    bool ok = BattleView.DevDualFirst == _duT1.Id && badge.Contains("｜") && badge.Contains("右手 ") && badge.Contains("左手 ") && hint.StartsWith("再次点击")
                              && _note.Contains("连击（" + b.CostOf(ActionType.TwinStrike).Ap + " 行动点，体力 " + b.Cfg.TwinStrikeStamina + "） 亮") && !_note.Contains("齐射");
                    return (ok ? "对" : "不对") + "：" + _note + "；牌子 '" + badge + "'；提示行 '" + hint + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "dual-twin-hit", Name = "再点第二个人：连击，两下挨着打",
                Look = "记录'连击：右手攻击小偷N。'接结果、'连击：左手攻击小偷M。'接结果；体力条少 3",
                LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _duT1 == null || _duT2 == null) return Fail("没选好人");
                    _duFrom = b.Events.Count;
                    _duStamina = b.Player.Stamina;
                    BattleView.DevClick(_duT2.Pos.X, _duT2.Pos.Y, false);
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    var hits = b.Events.Skip(_duFrom).Where(e => e.Type == EventType.DualStrike).ToList();
                    bool ok = (hits.Count == 2 || (hits.Count == 1 && _duT2.Down)) && b.Player.Stamina == _duStamina - b.Cfg.TwinStrikeStamina && BattleView.DevLogHas("连击：右手攻击");
                    return (ok ? "对" : "不对") + "：连击事件 " + hits.Count + " 件；体力 " + _duStamina + " → " + b.Player.Stamina + "；记录尾：" + string.Join(" / ", BattleView.DevLogTail(6).ToArray());
                }
            });
            _steps.Add(new Step
            {
                Slug = "dual-cqb-pick", Name = "右手 .22、左手战斗匕首，贴着一个人；抵近选上他（还没确认）",
                Look = "他身上一块牌子：大字'刀 N%　枪 M%'，小字'3 行动点，体力 3'，灰字'刀命中时射击 +20；未命中时射击 K%''刀：近战 75……''枪：枪 …，抵近 +20'；底栏上面一行'再次点击或按 Enter 键确认。右键取消。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    HandOption g = DuGun(0);
                    if (g == null) return Fail("没有单手枪");
                    if (!DuHold(b, 1, g.Item, g.Name)) return false;
                    string why;
                    if (!RunSession.DevHoldMelee("combat_knife", 0, out why)) return Fail("左手拿不到战斗匕首：" + why);
                    int gh, kh;
                    if (!b.CqbHands(out gh, out kh)) return Fail("规则里不是一枪一刀：" + RunSession.DevHandLine(0) + "；" + RunSession.DevHandLine(1));
                    DuGunsReady(b);
                    if (!DuBeside(b, false, (t, s) => !t.Down)) return false;
                    _duT1.Hp = _duT1.MaxHp;
                    DuReady(b);
                    BattleView.DevReset();
                    _note = "菜单：" + BattleView.DevSkillMenuRows;
                    if (!BattleView.DevPickSkill("cqb")) return Fail("底栏没有抵近按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _duT1 == null) return "不对：房间没了";
                    string badge = BattleView.DevBadgeText ?? "", hint = BattleView.DevSkillHint ?? "";
                    bool ok = badge.StartsWith("刀 ") && badge.Contains("枪 ") && badge.Contains("抵近 +" + b.Cfg.CqbShotBonus) && badge.Contains("刀命中时射击 +" + b.Cfg.CqbShotBonus) && hint.StartsWith("再次点击")
                              && _note.Contains("抵近（" + b.CostOf(ActionType.Cqb).Ap + " 行动点，体力 " + b.Cfg.CqbStamina + "） 亮");
                    return (ok ? "对" : "不对") + "：" + _note + "；牌子 '" + badge + "'；提示行 '" + hint + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "dual-cqb-hit", Name = "再点他一下：抵近，先刀后枪",
                Look = "记录'抵近：以刀攻击小偷N。'接刀的结果，再'抵近：贴身射击小偷N，命中 +20。'（刀没中写'抵近：贴身射击小偷N。'）接枪的结果；刀把他放倒了就没有枪那一行",
                LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _duT1 == null) return Fail("没选好人");
                    _duFrom = b.Events.Count;
                    BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false);
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    var steps = b.Events.Skip(_duFrom).Where(e => e.Type == EventType.CqbStep).ToList();
                    bool blade = steps.Any(e => e.Amount == 0), gun = steps.Any(e => e.Amount == 1);
                    bool knifeHit = b.Events.Skip(_duFrom).Any(e => e.Type == EventType.MeleeHit && e.TargetId == _duT1.Id);
                    bool gunRight = !gun || steps.First(e => e.Amount == 1).From.Y == (knifeHit ? 1 : 0);
                    bool ok = blade && (gun || _duT1.Down) && gunRight && BattleView.DevLogHas("抵近：以刀攻击");
                    return (ok ? "对" : "不对") + "：刀那一步 " + blade + "，枪那一步 " + gun + "（刀中 " + knifeHit + "，枪那一步记的刀中 " + (gun ? steps.First(e => e.Amount == 1).From.Y.ToString() : "-") + "）；他倒下 " + _duT1.Down
                         + "；记录尾：" + string.Join(" / ", BattleView.DevLogTail(6).ToArray());
                }
            });
            _steps.Add(new Step
            {
                Slug = "dual-pry-pick", Name = "贴着一个人、他身后一格空着；推撞选上他（落点预告）",
                Look = "他身后那一格一个青框、他和那一格之间一条青线；他身上牌子大字'推开'（绿），小字'1 行动点，体力 2'，灰字'推开一格，不造成伤害，无声响'；底栏上面一行'将小偷N推开一格。再次点击……'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (!DuPryLine(b, false)) return false;
                    _duT1.PriedRound = 0;
                    DuReady(b);
                    BattleView.DevReset();
                    if (!BattleView.DevPickSkill("pry")) return Fail("底栏没有推撞按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false);
                    _note = Nm(_duT1) + " 在 " + _duT1.Pos + "，推到 " + _duDest;
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _duT1 == null) return "不对：房间没了";
                    string badge = BattleView.DevBadgeText ?? "", hint = BattleView.DevSkillHint ?? "";
                    bool ok = badge.StartsWith("推开") && badge.Contains(b.Cfg.PryCost + " 行动点，体力 " + b.Cfg.PryStamina) && hint.Contains("推开一格") && b.PryTool() == Abilities.SlotHand;
                    return (ok ? "对" : "不对") + "：牌子 '" + badge + "'；提示行 '" + hint + "'；撬棍在 " + b.PryTool() + "（预期 " + Abilities.SlotHand + " 辅助格）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "dual-pry-push", Name = "再点他一下：推撞，他被推开一格",
                Look = "他站在原来身后那一格，不再挨着你；没有'疼痛'飘字、没有声波圈；记录'推撞小偷N，推开一格。'；体力条少 2",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _duT1 == null) return Fail("没选好人");
                    _duFrom = b.Events.Count;
                    _duStamina = b.Player.Stamina;
                    _duPain = _duT1.Pain;
                    BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false);
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    bool pried = b.Events.Skip(_duFrom).Any(e => e.Type == EventType.Pried && e.Amount == 0 && e.TargetId == _duT1.Id);
                    bool noise = b.Events.Skip(_duFrom).Any(e => e.Type == EventType.Noise);
                    bool ok = pried && _duT1.Pos == _duDest && _duT1.Pain == _duPain && !noise && b.Player.Stamina == _duStamina - b.Cfg.PryStamina && BattleView.DevLogHas("推开一格。");
                    return (ok ? "对" : "不对") + "：推开事件 " + pried + "；他在 " + _duT1.Pos + "（预期 " + _duDest + "）；痛 " + _duPain + " → " + _duT1.Pain + "；有声音 " + noise + "；体力 " + _duStamina + " → " + b.Player.Stamina;
                }
            });
            _steps.Add(new Step
            {
                Slug = "dual-pry-crash-pick", Name = "贴着一个人、他身后是墙；推撞选上他（预告撞上）",
                Look = "他身后那一格（墙）一个红框；他身上牌子大字'撞上'（红），小字'1 行动点，体力 2'，灰字'撞上墙，疼痛 +2''闷响：3 格内可闻'；底栏上面一行'小偷N推不动，将撞上墙，疼痛 +2。再次点击……'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (!DuPryLine(b, true)) return false;
                    _duT1.PriedRound = 0;
                    _duT1.Pain = 0;

                    _duT1.Mood = Mood.Unaware;
                    DuReady(b);
                    BattleView.DevReset();
                    if (!BattleView.DevPickSkill("pry")) return Fail("底栏没有推撞按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false);
                    _note = Nm(_duT1) + " 在 " + _duT1.Pos + "，身后是墙";
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _duT1 == null) return "不对：房间没了";
                    string badge = BattleView.DevBadgeText ?? "", hint = BattleView.DevSkillHint ?? "";
                    bool ok = badge.StartsWith("撞上") && badge.Contains("撞上墙，疼痛 +" + b.Cfg.PryCrashPain) && badge.Contains("闷响") && hint.Contains("推不动");
                    return (ok ? "对" : "不对") + "：牌子 '" + badge + "'；提示行 '" + hint + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "dual-pry-crash", Name = "再点他一下：推撞撞墙（连拍）",
                Look = "你朝他探一下身子，他原地抖一下，飘'撞上'、再飘红字'疼痛 +2'；一圈灰白的声波圈（3 格）；记录'推撞小偷N，推不动，撞上了。''小偷N撞上障碍，疼痛 +2。'",
                Frames = 30, IntervalMs = 60, LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _duT1 == null) return Fail("没选好人");
                    _duFrom = b.Events.Count;
                    _duPain = _duT1.Pain;
                    return true;
                },
                Act = () => { BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false); return true; },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    List<BattleEvent> ev = b.Events.Skip(_duFrom).ToList();
                    bool crash = ev.Any(e => e.Type == EventType.Pried && e.Amount == 1 && e.TargetId == _duT1.Id);
                    var hurts = ev.Where(e => e.Type == EventType.Crashed && e.UnitId == _duT1.Id).ToList();
                    bool thud = ev.Any(e => e.Type == EventType.Noise && e.TargetId == NoiseKind.Thud);
                    bool ok = crash && hurts.Count == 1 && hurts[0].Amount == b.Cfg.PryCrashPain && _duT1.Pain == _duPain + b.Cfg.PryCrashPain && thud && BattleView.DevLogHas("撞上障碍，疼痛 +" + b.Cfg.PryCrashPain);
                    return (ok ? "对" : "不对") + "：撞上事件 " + crash + "；痛 " + _duPain + " → " + _duT1.Pain + "（涨 " + (hurts.Count > 0 ? hurts[0].Amount.ToString() : "?") + "）；闷响 " + thud
                         + "（" + (b.Player.Pos.ToString()) + "，声音事件 " + ev.Count(e => e.Type == EventType.Noise) + " 件）";
                }
            });
            _steps.Add(new Step { Slug = "dual-pause2", Name = "连拍之后多等几秒（不截图）", Shot = false, Pause = 2.5f, Stage = () => true });
            _steps.Add(new Step
            {
                Slug = "dual-breathe", Name = "体力设成 4，点常驻的'调息'按钮",
                Look = "你身上飘绿字'体力 +3'；右栏体力条 7/10；饱食、水分两根条各少一点（-30）；记录'调息：体力 +3，饱食 -30，水分 -30。'",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (b.Player.Needs == null) return Fail("这间房没开饱食水分（dual-put 那一步的 DevStartNeeds 没起作用）");
                    b.Player.Stamina = 4;
                    _duStamina = 4;
                    _duFed = b.Player.Needs.Fed;
                    _duWater = b.Player.Needs.Water;
                    _duFrom = b.Events.Count;
                    BattleView.DevReset();
                    _note = "讲解：" + BattleView.DevSkillTip("调息");
                    if (!BattleView.DevPickSkill("breathe")) return Fail("底栏没有调息按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || b.Player.Needs == null) return "不对：房间没了";
                    RulesConfig c = b.Cfg;
                    bool breathed = b.Events.Skip(_duFrom).Any(x => x.Type == EventType.Breathed);
                    bool ok = breathed && b.Player.Stamina == _duStamina + c.BreatheGain && b.Player.Needs.Fed == _duFed - c.BreatheFed && b.Player.Needs.Water == _duWater - c.BreatheWater
                              && BattleView.DevStaminaBar == b.Player.Stamina + "/" + c.StaminaMax && BattleView.DevLogHas("调息：体力 +" + c.BreatheGain + "，饱食 -" + c.BreatheFed + "，水分 -" + c.BreatheWater)
                              && _note.Contains("体力 +" + c.BreatheGain + "，饱食 -" + c.BreatheFed + "，水分 -" + c.BreatheWater);
                    return (ok ? "对" : "不对") + "：体力 " + _duStamina + " → " + b.Player.Stamina + "（体力条 '" + BattleView.DevStaminaBar + "'）；饱食 " + _duFed + " → " + b.Player.Needs.Fed + "；水分 " + _duWater + " → " + b.Player.Needs.Water + "；" + _note;
                }
            });
            SkCheck("dual-energy-room", "房间里双击能量饮料：体力 +4（不截图）", () =>
            {
                Battle b = Cur();
                if (b == null || !DuReady(b)) return null;
                b.Player.Stamina = 2;

                GameItem can = WSpawn(RunSession.EnergyDrinkId);
                if (can == null) { _why = "能量饮料放不到地面上"; return null; }
                RunSession.DevRegister(can);
                int from = b.Events.Count;
                string why;
                if (!RunSession.DevUseThis(can, out why)) { _why = "双击不了：" + why; return null; }
                BattleView.DevSettle();
                var en = b.Events.Skip(from).Where(x => x.Type == EventType.Energized).ToList();
                bool ok = en.Count == 1 && en[0].Amount == b.Cfg.StaminaEnergyDrink && b.Player.Stamina == 2 + b.Cfg.StaminaEnergyDrink && BattleView.DevLogHas("体力 +" + b.Cfg.StaminaEnergyDrink + "。");
                return (ok ? "对" : "不对") + "：体力 2 → " + b.Player.Stamina + "（能量饮料事件 " + (en.Count > 0 ? en[0].Amount.ToString() : "无") + "）；记录尾：" + string.Join(" / ", BattleView.DevLogTail(3).ToArray());
            });


            SkCheck("dual-energy-route", "路线图上双击能量饮料：房间之间的体力 3 → 7（不截图）", () =>
            {
                RunSession.DevAbandonRoom();
                Rules.Loadout st = RunSession.DevState;
                if (st == null) { _why = "不在夜行里"; return null; }
                st.Stamina = 3;
                GameItem can = WSpawn(RunSession.EnergyDrinkId);
                if (can == null) { _why = "能量饮料放不到地面上"; return null; }
                RunSession.DevRegister(can);
                string why;
                if (!RunSession.DevUseThis(can, out why)) { _why = "双击不了：" + why; return null; }
                int want = Math.Min(RunSession.Config.StaminaMax, 3 + RunSession.Config.StaminaEnergyDrink);
                bool ok = st.Stamina == want && (RunSession.DevNote ?? "").Contains("体力 +" + (want - 3)) && RouteView.DevStamina == want + "/" + RunSession.Config.StaminaMax;
                return (ok ? "对" : "不对") + "：体力 3 → " + st.Stamina + "（预期 " + want + "）；路线栏 '" + RunSession.DevNote + "'；右栏体力条 '" + RouteView.DevStamina + "'";
            });
            ExpEnter("den-clear-1", "进房间回体力；手电不在辅助格");
            SkCheck("dual-enter-stamina", "进房间回体力：7 + 3 = 10（不截图）", () =>
            {
                Battle b = Cur();
                if (b == null) return null;
                int want = Math.Min(b.Cfg.StaminaMax, 3 + b.Cfg.StaminaEnergyDrink + b.Cfg.StaminaPerRoom);
                bool ok = b.Player.Stamina == want && BattleView.DevStaminaBar == want + "/" + b.Cfg.StaminaMax;
                return (ok ? "对" : "不对") + "：进房间后体力 " + b.Player.Stamina + "（预期 " + want + "）；体力条 '" + BattleView.DevStaminaBar + "'";
            });
            _steps.Add(new Step
            {
                Slug = "dual-light-off", Name = "辅助格里没有手电：一个没发现你的人面朝你，你在他视野外一两格（平常看不见、开手电才看得见的距离）",
                Look = "他脚下一片黄色视野朝你伸过来，到你前面就停了，你那一格不在里面；右栏小块里没有'照明'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (b.LightOn) return Fail("这间房里手电本来就开着（手上拿着手电？）：" + RunSession.DevHandLine(0) + "；" + RunSession.DevHandLine(1));
                    if (!DuWatcher(b, false)) return false;
                    BattleView.DevReset();
                    _note = Nm(_duWatcher) + " 在 " + _duWatcher.Pos + " 朝 " + _duWatcher.Facing + "，你在 " + _duWatchStand;
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _duWatcher == null) return "不对：房间没了";
                    bool sees = b.Sees(_duWatcher, b.Player.Pos, false);
                    bool ok = !b.LightOn && !sees && !BattleView.DevChipNames.Contains("照明") && _duWatcher.Mood == Mood.Unaware;
                    return (ok ? "对" : "不对") + "：手电开着 " + b.LightOn + "；他看得见你 " + sees + "（预期 False）；显眼 +" + b.Conspicuous() + "；小块 '" + BattleView.DevChipNames + "'";
                }
            });
            SkCheck("dual-light-off-mood", "做一个动作（调息）让规则查一遍谁看见你：他照旧没发现你（不截图）", () =>
            {
                Battle b = Cur();
                if (b == null || _duWatcher == null) return null;
                b.Player.Stamina = 5;
                BattleView.DevDo(BattleAction.Breathe());
                BattleView.DevSettle();
                bool ok = _duWatcher.Mood == Mood.Unaware;
                return (ok ? "对" : "不对") + "：" + Nm(_duWatcher) + " 态度 " + _duWatcher.Mood + "（预期 Unaware）";
            });
            SkCheck("dual-light-put", "手电筒放进辅助格 2（不截图）", () =>
            {
                RunSession.DevAbandonRoom();
                string via = "带着的", why;
                List<GameItem> all = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
                GameItem light = all != null ? all.FirstOrDefault(x => x != null && x.identifier == Abilities.FlashlightId && x != GearWindow.ItemIn(0) && x != GearWindow.ItemIn(1)) : null;
                if (light == null) light = SkSpawn(Abilities.FlashlightId, out via);
                if (light == null) { _why = "手电筒生成失败"; return null; }
                if (!GearWindow.DevPut(GearWindow.FirstUtilitySlot + 1, light, out why)) { _why = "手电筒放不进辅助格 2：" + why; return null; }
                Rules.Loadout st = RunSession.DevState;
                bool ok = st != null && st.UtilityLight && st.UtilityCrowbar;
                return (ok ? "对" : "不对") + "：手电筒从" + via + "放进辅助格 2；状态 手电 " + (st != null && st.UtilityLight) + "、撬棍 " + (st != null && st.UtilityCrowbar) + "（预期都是 True）";
            });
            ExpEnter("den-clear-1", "手电在辅助格");
            _steps.Add(new Step
            {
                Slug = "dual-light-on", Name = "辅助格里有手电：同一个人、同一格；指着右栏'照明'小块",
                Look = "他的黄色视野比上一张长两格，盖住你那一格；右栏小块里有橙色'照明'，下面说明框'照明：他人察觉距离 +2。''来源：辅助格中的手电筒。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    if (!b.Player.UtilityLight) return Fail("这间房里辅助格没有手电（Loadout.UtilityLight 没带进来）");
                    if (!DuWatcher(b, true)) return false;
                    BattleView.DevReset();
                    int i = BattleView.DevChipNames.Split('　').ToList().IndexOf("照明");
                    if (i >= 0) BattleView.DevChipHover(i);
                    _note = Nm(_duWatcher) + " 在 " + _duWatcher.Pos + " 朝 " + _duWatcher.Facing + "，你在 " + _duWatchStand;
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || _duWatcher == null) return "不对：房间没了";
                    bool sees = b.Sees(_duWatcher, b.Player.Pos, false);
                    string tags = BattleView.DevTags;
                    bool ok = b.LightOn && sees && BattleView.DevChipNames.Contains("照明") && tags.Contains("照明：他人察觉距离 +" + b.Cfg.LightVisionBonus) && tags.Contains("来源：辅助格中的手电筒");
                    return (ok ? "对" : "不对") + "：手电开着 " + b.LightOn + "；他看得见你 " + sees + "（预期 True）；显眼 +" + b.Conspicuous() + "；小块 '" + BattleView.DevChipNames + "'；说明 '" + tags + "'";
                }
            });
            SkCheck("dual-light-on-mood", "做一个动作（调息）让规则查一遍谁看见你：他发现了你（不截图）", () =>
            {
                Battle b = Cur();
                if (b == null || _duWatcher == null) return null;
                BattleView.DevChipLeave();
                b.Player.Stamina = 5;
                BattleView.DevDo(BattleAction.Breathe());
                BattleView.DevSettle();
                bool ok = _duWatcher.Mood != Mood.Unaware;
                return (ok ? "对" : "不对") + "：" + Nm(_duWatcher) + " 态度 " + _duWatcher.Mood + "（预期不是 Unaware）；记录尾：" + string.Join(" / ", BattleView.DevLogTail(4).ToArray());
            });
        }
    }
}

namespace NightRun
{







    internal static partial class DevInspect
    {
        private const string DwGunId = "glock_receiver";
        private static Unit _dwT;
        private static int _dwFrom;
        private static Pos _dwStart;
        private static string _dwPain = "";
        private static string _dwFloat = "";

        private static void AddDualWieldSteps()
        {
            ExpEnter("den-clear-1", "一手枪一手撬棍");

            DwCheck("dw-hold", "左手放哨兵3型、右手放撬棍（走原版格子收东西的路）", () =>
            {
                Battle b = Cur();
                if (b == null || !DwHands(b)) return false;
                return true;
            }, () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：房间没了";
                HeldItem l = b.Player.Hands[0], r = b.Player.Hands[1];
                bool ok = l != null && l.Weapon != null && l.Weapon.IsGun && l.Weapon.Id == DwGunId && !l.Weapon.TwoHanded
                       && r != null && r.Weapon != null && r.Weapon.Id == Abilities.CrowbarId && r.Weapon.IsMelee;
                return (ok ? "对" : "不对") + "：" + RunSession.DevHandLine(0) + "；" + RunSession.DevHandLine(1);
            });


            DwButton("dw-fire-gun-far", "亮着左手（枪），小偷在 4–5 格外：点两下底栏'攻击'按钮", 0, false, true);
            DwButton("dw-fire-gun-near", "亮着左手（枪），小偷挨着你：点两下底栏'攻击'按钮", 0, true, true);
            DwButton("dw-fire-bar-near", "亮着右手（撬棍），小偷挨着你：点两下底栏'攻击'按钮", 1, true, true);
            DwButton("dw-fire-bar-far", "亮着右手（撬棍），小偷在 4–5 格外：点两下底栏'攻击'按钮", 1, false, true);
            DwButton("dw-click-gun-far", "亮着左手（枪），小偷在 4–5 格外：左键点他两下", 0, false, false);
            DwButton("dw-click-gun-near", "亮着左手（枪），小偷挨着你：左键点他两下", 0, true, false);


            DwCheck("dw-067-shoot", "亮着左手（枪），小偷在 4–5 格外、血满不疼：开枪直到打中他一枪", () =>
            {
                Battle b = Cur();
                if (b == null || !DwFar(b, 0)) return false;
                _dwT = _skChargeT;
                bool hit = false;
                for (int k = 0; k < 12 && !hit && !_dwT.Down; k++)
                {
                    DuGunsReady(b);
                    b.Player.AP = b.Cfg.ActionPoints;
                    _dwFrom = b.Events.Count;
                    BattleView.DevDo(BattleAction.Shoot(0, _dwT.Id));
                    BattleView.DevSettle();
                    hit = b.Events.Skip(_dwFrom).Any(e => e.Type == EventType.ShotHit && e.TargetId == _dwT.Id);
                }
                if (!hit) return Fail("开了 12 枪没打中 " + Nm(_dwT));
                _dwPain = "打中后 " + Nm(_dwT) + " 血 " + _dwT.Hp + "/" + _dwT.MaxHp + "、痛 " + _dwT.Pain + "、倒下 " + _dwT.Down;
                return true;
            }, () =>
            {
                Battle b = RunSession.Current;
                if (b == null || _dwT == null) return "不对：房间没了";
                bool ok = !_dwT.Down && b.Units.Contains(_dwT) && b.UnitAt(_dwT.Pos) == _dwT;
                return (ok ? "对" : "不对") + "：" + _dwPain + "；他还在图上 " + (b.UnitAt(_dwT.Pos) == _dwT);
            });

            DwCheck("dw-067-charge", "行动点补满、亮着左手（枪）：点'冲锋'按钮、点他两下，冲过去用撬棍打他", () =>
            {
                Battle b = Cur();
                if (b == null || _dwT == null || _dwT.Down) return Fail("上一步没有打中的人");
                Pos from = b.Player.Pos;

                for (int k = 0; k < 8; k++)
                {
                    if (b.Player.Pos != from) Teleport(b, from);
                    b.Player.AP = b.Cfg.ActionPoints;
                    b.Player.Stamina = b.Cfg.StaminaMax;
                    b.Player.ChargeUsed = false;
                    _dwT.Pain = 30;
                    BattleView.DevReset();
                    BattleView.DevSelectHand(0);
                    _dwFrom = b.Events.Count;
                    _dwStart = b.Player.Pos;
                    if (!BattleView.DevPickSkill("charge")) return Fail("底栏没有冲锋按钮");
                    BattleView.DevClick(_dwT.Pos.X, _dwT.Pos.Y, false);
                    BattleView.DevClick(_dwT.Pos.X, _dwT.Pos.Y, false);
                    BattleView.DevSettle();

                    if ((b.Events.Skip(_dwFrom).Any(e => e.Type == EventType.MeleeHit && e.TargetId == _dwT.Id) && _dwT.Pain < 100) || _dwT.Down) break;
                }
                _dwPain = "冲锋后 " + Nm(_dwT) + " 血 " + _dwT.Hp + "/" + _dwT.MaxHp + "、痛 " + _dwT.Pain + "（剧痛从 " + b.Cfg.PainSevereFrom + "）、倒下 " + _dwT.Down + "、身体 " + _dwT.Body;
                return true;
            }, () =>
            {
                Battle b = RunSession.Current;
                if (b == null || _dwT == null) return "不对：房间没了";
                var ev = b.Events.Skip(_dwFrom).ToList();
                bool moved = ev.Any(e => e.Type == EventType.Moved && e.UnitId == b.Player.Id);
                bool struck = ev.Any(e => (e.Type == EventType.MeleeHit || e.Type == EventType.MeleeMiss) && e.TargetId == _dwT.Id);

                bool drawn = _dwT.Down ? b.BodyAt(_dwT.Pos) == _dwT : b.UnitAt(_dwT.Pos) == _dwT;
                bool ok = moved && struck && drawn && b.Units.Contains(_dwT);
                return (ok ? "对" : "不对") + "：走了 " + moved + "（从 " + _dwStart + " 到 " + b.Player.Pos + "），打了他 " + struck + "；" + _dwPain + "；图上还画着他 " + drawn
                     + "；记录尾：" + string.Join(" / ", BattleView.DevLogTail(4).ToArray());
            });

            DwCheck("dw-067-endturn", "结束回合，看他在敌人回合里怎么了", () =>
            {
                Battle b = Cur();
                if (b == null || _dwT == null) return Fail("上一步没有冲锋的人");
                _dwFrom = b.Events.Count;
                b.Player.Hp = b.Player.MaxHp;
                int floats = BattleView.DevGoneFloats;
                _dwFloat = "";
                BattleView.DevDo(BattleAction.EndTurn());

                bool seen = false;
                for (int k = 0; k < 2000 && BattleView.DevPlaying; k++)
                {
                    BattleView.Step(0.02f);
                    if (!seen && BattleView.DevGoneFloats > floats)
                    {
                        seen = true;
                        _dwFloat = "飘字时他还画着 " + BattleView.DevStillDrawn(_dwT.Id);
                    }
                }
                BattleView.DevSettle();
                _dwFloat = (seen ? "飘了 " + (BattleView.DevGoneFloats - floats) + " 次，" : "没飘字，") + _dwFloat;
                return true;
            }, () =>
            {
                Battle b = RunSession.Current;
                if (b == null || _dwT == null) return "不对：房间没了";
                var ev = b.Events.Skip(_dwFrom).Where(e => e.UnitId == _dwT.Id).Select(e => e.Type.ToString()).ToList();
                bool gave = b.Events.Skip(_dwFrom).Any(e => (e.Type == EventType.Surrendered || e.Type == EventType.Fled) && e.UnitId == _dwT.Id);
                bool drawn = b.UnitAt(_dwT.Pos) == _dwT || b.BodyAt(_dwT.Pos) == _dwT;

                bool logged = BattleView.DevLogHas("投降") || BattleView.DevLogHas("逃走");

                bool floated = _dwFloat.StartsWith("飘了 1 次") && _dwFloat.EndsWith("还画着 True");
                string dpose = BattleView.DrawnPose(_dwT.Id);
                bool bare = !_dwT.Panicked || (dpose != null && dpose.EndsWith("|nightrun.bare"));
                bool ok = gave && logged && floated && drawn && bare;
                return (ok ? "对" : "不对") + "：他 " + _dwT.Body + "（痛 " + _dwT.Pain + "）；" + _dwFloat + "；播完图上还画着 " + drawn + "（预期是）；在跑 " + _dwT.Panicked + "，画的姿势 " + (dpose ?? "无") + "（在跑的预期空手）；投降或逃跑 " + gave + "，记录里有 " + logged
                     + "；他这回合的事：" + string.Join("、", ev.ToArray()) + "；记录尾：" + string.Join(" / ", BattleView.DevLogTail(5).ToArray());
            });




            ExpEnter("den-clear-1", "敌人还没发现你");
            DwUnaware("dw-unaware-far", "亮着左手（枪），小偷在 4–5 格外、还没发现你：看攻击按钮，左键、右键点他，菜单里选'攻击'", false);
            DwUnaware("dw-unaware-near", "亮着左手（枪），小偷挨着你、还没发现你：看攻击按钮，左键、右键点他，菜单里选'攻击'", true);

            DwAimMelee();
        }





        private static void DwAimMelee()
        {
            bool before = false, after = true;
            string line = "", why = "";
            System.Func<bool> stage = () =>
            {
                Battle b = Cur();
                if (b == null || !DwHands(b) || !DuReady(b)) return false;
                BattleView.DevReset();
                BattleView.DevSelectHand(1);
                b.Player.Hands[0].Loaded = 0;
                b.Player.Aimed = false;
                b.Player.AimStacks = 0;
                b.Player.AP = b.Cfg.ActionPoints;
                b.Player.Stamina = b.StaminaCap;
                BattleView.DevRedraw();
                return true;
            };
            _steps.Add(new Step
            {
                Slug = "dw-aim-melee-pic", Name = "左手枪弹匣空、亮着右手撬棍：看底栏瞄准按钮",
                Look = "底栏第 4 个按钮（取景框）和移动、调息一样是亮的",
                Stage = stage
            });
            DwCheck("dw-aim-melee", "左手枪弹匣空、亮着右手撬棍：停在底栏瞄准按钮上，再点它", () =>
            {
                if (!stage()) return false;
                before = BattleView.DevBarUsable("nr_icon_aim");
                line = BattleView.DevHoverBar("nr_icon_aim");
                BattleView.DevPressBar("nr_icon_aim");
                BattleView.DevSettle();
                after = BattleView.DevBarUsable("nr_icon_aim");
                why = BattleView.DevBarWhy("nr_icon_aim") ?? "";
                return true;
            }, () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：房间没了";
                bool ok = before && line.Contains("下一次近战") && b.Player.Aimed && b.Player.AimedHand == 1 && !after && why != "";
                return (ok ? "对" : "不对") + "：点之前瞄准按钮" + (before ? "亮" : "暗") + "（预期亮），提示行'" + line + "'；点了以后已瞄准 " + b.Player.Aimed
                     + "（手 " + b.Player.AimedHand + "），按钮" + (after ? "亮" : "暗") + "（预期暗），原因'" + why + "'";
            });
        }


        private static void DwCheck(string slug, string name, System.Func<bool> stage, System.Func<string> check)
        {
            _steps.Add(new Step { Slug = slug, Name = name, Shot = false, LogTail = 4, Stage = stage, Check = check });
        }


        private static bool DwHands(Battle b)
        {
            if (!DuReady(b)) return false;
            HeldItem l = b.Player.Hands[0], r = b.Player.Hands[1];
            if (l != null && l.Weapon != null && l.Weapon.Id == DwGunId && r != null && r.Weapon != null && r.Weapon.Id == Abilities.CrowbarId)
            {
                DuGunsReady(b);
                return true;
            }
            if (!HoldGun(b, DwGunId, "哨兵3型")) return false;
            GameItem gun = GearWindow.ItemIn(1);
            if (gun == null) return Fail("右手格里没有哨兵3型");
            if (!DuHold(b, 0, gun, "哨兵3型")) return false;
            string why;
            if (!RunSession.DevHoldMelee(Abilities.CrowbarId, 1, out why)) return Fail("右手拿不到撬棍：" + why);
            l = b.Player.Hands[0]; r = b.Player.Hands[1];
            if (l == null || l.Weapon == null || l.Weapon.Id != DwGunId) return Fail("左手不是哨兵3型：" + RunSession.DevHandLine(0));
            if (r == null || r.Weapon == null || r.Weapon.Id != Abilities.CrowbarId) return Fail("右手不是撬棍：" + RunSession.DevHandLine(1));
            DuGunsReady(b);
            b.Player.AP = b.Cfg.ActionPoints;
            return true;
        }


        private static bool DwFar(Battle b, int hand)
        {
            if (!DwHands(b)) return false;
            BattleView.DevReset();
            BattleView.DevSelectHand(hand);
            DuHostile(b);
            if (!SkChargeSetup(b)) return false;
            DuHostile(b);
            DuReady(b);
            BattleView.DevReset();
            BattleView.DevSelectHand(hand);
            return true;
        }


        private static bool DwNear(Battle b, int hand)
        {
            if (!DwHands(b)) return false;
            if (!DuBeside(b, false, (t, s) => !t.Down)) return false;
            _skChargeT = _duT1;
            DuReady(b);
            BattleView.DevReset();
            BattleView.DevSelectHand(hand);
            return true;
        }






        private static void DwUnaware(string slug, string name, bool near)
        {
            bool usable = true;
            string why = "", left = "", right = "";
            int pend = -1;
            DwCheck(slug, name, () =>
            {
                Battle b = Cur();
                if (b == null) return false;
                if (!(near ? DwNear(b, 0) : DwFar(b, 0))) return false;
                _dwT = _skChargeT;
                foreach (Unit u in b.Units.Where(x => !x.IsAlly && !x.Down && !x.Pest)) { u.Mood = Mood.Unaware; if (u.Brain != null) PlanSure(b, u); }
                BattleView.DevReset();
                BattleView.DevSelectHand(0);
                usable = BattleView.DevBarUsable("nr_icon_fire");
                why = BattleView.DevBarWhy("nr_icon_fire") ?? "";
                BattleView.DevClick(_dwT.Pos.X, _dwT.Pos.Y, true);
                right = BattleView.DevMenuOpen ? "菜单[" + BattleView.DevMenuLabels() + "]" : "没菜单，选中 " + BattleView.DevPendTargetId;
                BattleView.DevReset();
                BattleView.DevClick(_dwT.Pos.X, _dwT.Pos.Y, false);
                left = BattleView.DevMenuOpen ? "菜单[" + BattleView.DevMenuLabels() + "]" : "没菜单，选中 " + BattleView.DevPendTargetId;

                BattleView.DevReset();
                BattleView.DevSelectHand(0);
                _dwFrom = b.Events.Count;
                _dwStart = b.Player.Pos;
                BattleView.DevPressBar("nr_icon_fire");
                pend = BattleView.DevPendTargetId;
                Unit pk = b.Find(pend);
                if (pk != null) _dwT = pk;
                BattleView.DevPressBar("nr_icon_fire");
                BattleView.DevSettle();
                return true;
            }, () =>
            {
                Battle b = RunSession.Current;
                if (b == null || _dwT == null) return "不对：房间没了";
                List<BattleEvent> ev = b.Events.Skip(_dwFrom).ToList();
                bool shot = ev.Any(e => (e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss) && e.TargetId == _dwT.Id);
                bool melee = ev.Any(e => (e.Type == EventType.MeleeHit || e.Type == EventType.MeleeMiss) && e.TargetId == _dwT.Id);
                Unit picked = b.Find(pend);
                bool ok = usable && why == "" && left.Contains("攻击") && right.Contains("攻击") && picked != null && shot && !melee;
                return (ok ? "对" : "不对") + "：攻击按钮" + (usable ? "亮" : "暗") + "（预期亮；悬停原因'" + why + "'）；右键点他 " + right + "；左键点他 " + left
                     + "；按钮第一下选中 " + Nm(picked) + "；按两下后开枪 " + shot + "、近战 " + melee + "（你 " + _dwStart + "，他 " + _dwT.Pos + "）；记录尾：" + string.Join(" / ", BattleView.DevLogTail(3).ToArray());
            });
        }





        private static void DwButton(string slug, string name, int hand, bool near, bool button)
        {
            bool usable = false;
            int pend = -1;
            string firstHint = "";
            bool nearNow = near;
            DwCheck(slug, name, () =>
            {
                Battle b = Cur();
                if (b == null) return false;
                if (!(near ? DwNear(b, hand) : DwFar(b, hand))) return false;
                _dwT = _skChargeT;
                _dwFrom = b.Events.Count;
                _dwStart = b.Player.Pos;
                BattleView.DevRedraw();
                usable = BattleView.DevBarUsable("nr_icon_fire");
                if (button) BattleView.DevPressBar("nr_icon_fire");
                else BattleView.DevClick(_dwT.Pos.X, _dwT.Pos.Y, false);
                pend = BattleView.DevPendTargetId;
                firstHint = BattleView.DevHintLine;

                Unit picked = pend >= 0 ? b.Find(pend) : null;
                if (button && picked != null) { _dwT = picked; nearNow = b.Grid.Adjacent(b.Player.Pos, picked.Pos); }
                else nearNow = b.Grid.Adjacent(b.Player.Pos, _dwT.Pos);
                if (button) BattleView.DevPressBar("nr_icon_fire");
                else BattleView.DevClick(_dwT.Pos.X, _dwT.Pos.Y, false);
                BattleView.DevSettle();
                return true;
            }, () =>
            {
                Battle b = RunSession.Current;
                if (b == null || _dwT == null) return "不对：房间没了";
                List<BattleEvent> ev = b.Events.Skip(_dwFrom).ToList();
                bool shot = ev.Any(e => (e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss) && e.TargetId == _dwT.Id);
                bool melee = ev.Any(e => (e.Type == EventType.MeleeHit || e.Type == EventType.MeleeMiss) && e.TargetId == _dwT.Id);
                bool moved = ev.Any(e => e.Type == EventType.Moved && e.UnitId == b.Player.Id);
                string want = hand == 0 ? "开枪" : nearNow ? "近战" : "冲锋";
                bool did = hand == 0 ? shot && !melee : nearNow ? melee && !shot && !moved : melee && moved && !shot;
                bool ok = did && (!button || usable) && pend == _dwT.Id;

                int ki = ev.FindIndex(e => e.Type == EventType.Knocked && e.TargetId == _dwT.Id && e.Amount == 0);
                if (ki >= 0 && _dwT.Pos == ev[ki].To && Free(b, ev[ki].From)) { _dwT.Pos = ev[ki].From; BattleView.DevRedraw(); }
                return (ok ? "对" : "不对") + "：预期" + want + "；攻击按钮" + (usable ? "亮" : "暗") + "，第一下后选中 " + (pend == _dwT.Id ? Nm(_dwT) : pend.ToString())
                     + "，提示行'" + firstHint + "'；开枪 " + shot + "、近战 " + melee + "、走了 " + moved + "（" + _dwStart + " → " + b.Player.Pos + "，他在 " + _dwT.Pos + "）"
                     + "；记录尾：" + string.Join(" / ", BattleView.DevLogTail(3).ToArray());
            });
        }
    }
}
#endif
