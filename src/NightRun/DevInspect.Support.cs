#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{
    using Row = Dictionary<string, object>;





    internal static partial class DevInspect
    {
        private const string SupMod = "nr_dev_sup";
        private static int _supAmmo, _supHp, _supLog, _supHeld;

        private static readonly LayoutEntry SupRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "呼叫支援", Slug = "ally-support-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "..............",
                "..............",
                "..............",
                "..............",
                "P...t....t....",
                "..............",
                "..............",
                "..............",
                "..............",
                "..............")
        };

        private static void SupRegister()
        {
            var act = (Action<string, string, Row, Action<Row>>)GunApi.Lookup("register_action");
            Func<Row, string, Row, Row> call = (ctx, name, a) => ((Func<Row, Row>)ctx[name])(a);
            act(SupMod, "beam", new Row { { "name", "nightrun.run.preset_pull" }, { "who", "hero" }, { "pick", "cell" }, { "sight", false }, { "ap", 0 } },
                ctx => call(ctx, "strike_line", new Row { { "dir", "right" }, { "range", 12 }, { "damage", 6 }, { "look", "laser" } }));
            act(SupMod, "boom", new Row { { "name", "nightrun.run.preset_pull" }, { "who", "hero" }, { "pick", "cell" }, { "sight", false }, { "ap", 0 } },
                ctx => call(ctx, "strike_blast", new Row { { "cell", ctx["cell"] }, { "damage", 6 }, { "radius", 2 }, { "spare", "hero" } }));
            foreach (string[] d in new[] { new[] { "drop", "nightrun.ammo_45" }, new[] { "wrong", "nightrun.no_such_item" } })
            {
                string id = d[1];
                act(SupMod, d[0], new Row { { "name", "nightrun.battle.btn_attack" }, { "who", "hero" }, { "pick", "cell" }, { "sight", false }, { "ap", 0 } },
                    ctx => call(ctx, "drop_item", new Row { { "item", id }, { "count", 2 }, { "cell", ctx["cell"] } }));
            }
            act(SupMod, "machine", new Row { { "name", "nightrun.battle.btn_attack" }, { "who", "hero" }, { "pick", "cell" }, { "sight", false }, { "ap", 0 } },
                ctx => call(ctx, "drop_item", new Row { { "item", SupMachineId }, { "count", 1 }, { "cell", ctx["cell"] } }));
        }

        private static bool SupPress(string name, int x, int y)
        {
            Battle b = Cur();
            if (b == null || b.IsOver) return Fail("房间没了");
            _supAmmo = RunSession.DevSupAmmo();
            _supHp = b.Units.Where(u => !u.IsAlly).Sum(u => u.Hp);
            _supLog = BattleView.DevLogCount;
            _supHeld = RunSession.DevBarterHeldCount;
            return BattleView.DevDo(BattleAction.Registered(SupMod + ":" + name, b.Hero.Id, new Pos(x, y), 0)) || Fail("按不了 " + name);
        }

        private static void SupStep(string slug, string name, string look, string button, int x, int y, Func<Battle, string> bad)
        {
            _steps.Add(new Step { Slug = slug, Name = name, Look = look, Frames = 8, IntervalMs = 120, Stage = () => Cur() != null, Act = () => SupPress(button, x, y) });
            WaitStep(slug + "-done", "等演完", SlDone);
            _steps.Add(new Step
            {
                Slug = slug + "-after", Name = name + "：演完", Look = look, Stage = () => Cur() != null,
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string s = bad(b);
                    return (s == "" ? "对：" : "不对：" + s.Substring(1) + "；") + "敌人血合计 " + _supHp + " → " + b.Units.Where(u => !u.IsAlly).Sum(u => u.Hp)
                        + "，备弹合计 " + _supAmmo + " → " + RunSession.DevSupAmmo() + "，留着的 " + _supHeld + " → " + RunSession.DevBarterHeldCount;
                }
            });
        }

        private const string SupAmmoId = "nightrun.ammo_45", SupFiller = "fanta_pill";
        private const int SupStack = 12, SupFree = 6;
        private static readonly List<GameItem> _supDropped = new List<GameItem>();

        private static List<GameItem> SupGround(string id)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            var r = new List<GameItem>();
            if (e != null && e.afterhourInventory != null)
                foreach (GameItem it in e.afterhourInventory.childItems) if (it != null && it.identifier == id) r.Add(it);
            return r;
        }


        private static void SupRemove(GameItem it)
        {
            EmporiumEntry.Instance.afterhourInventory.Expel(it);
            it.Destroy();
        }

        private static int SupUnits(string id) { return SupGround(id).Sum(x => Math.Max(1, x.unitCount)); }


        private static void AddSupportStackSteps()
        {
            int ground = 0, held = 0, spare = 0;
            _steps.Add(new Step
            {
                Slug = "ally-support-half", Name = "地面只剩半叠的地方，投一叠 " + SupStack + " 份", Look = "地面上的加留着等缴获的正好 " + SupStack + " 份",
                Stage = () =>
                {
                    if (Cur() == null) return Fail("房间没了");
                    for (int i = 0; i < 300; i++)
                    {
                        GameItem f = ModHelper.SpawnItem(SupFiller);
                        if (f == null) return Fail("生成不了垫地面的东西");

                        SlotMarker slot = EmporiumEntry.Instance.afterhourInventory.TryFindOneValidInventorySlot(f);
                        if (slot == null || slot.numTransfer <= 0) { f.Destroy(); break; }
                        if (!GameBridge.DevToGround(f)) return Fail("垫不进地面");
                    }
                    List<GameItem> fill = SupGround(SupFiller);
                    if (fill.Count < SupFree) return Fail("地面没垫满：" + fill.Count);
                    for (int i = 0; i < SupFree; i++) SupRemove(fill[fill.Count - 1 - i]);
                    GameItem stack = GameBridge.SpawnById(SupAmmoId);
                    if (stack == null) return Fail("生成不了子弹");
                    stack.SetUnitCount(SupStack);
                    ground = SupUnits(SupAmmoId); held = RunSession.DevHeldUnits(SupAmmoId); spare = RunSession.DevSupAmmo();
                    RunSession.DevAirDropItem(stack);
                    return true;
                },
                Check = () =>
                {
                    int on = SupUnits(SupAmmoId) - ground, kept = RunSession.DevHeldUnits(SupAmmoId) - held, rounds = RunSession.DevSupAmmo() - spare;
                    string s = MtWant("总份数不是 " + SupStack, on + kept == SupStack) + MtWant("没造出只放下一部分的局面", on > 0 && on < SupStack)
                        + MtWant("放下的没全记进备弹", rounds == on * 12);
                    return (s == "" ? "对：" : "不对：" + s.Substring(1) + "；") + "放到地面 " + on + " 份，留着 " + kept + " 份，备弹多 " + rounds;
                }
            });
            _steps.Add(new Step
            {
                Slug = "ally-support-half-out", Name = "收掉垫地面的东西", Shot = false,
                Stage = () => { foreach (GameItem f in SupGround(SupFiller)) SupRemove(f); return true; }
            });
        }


        private static void AddSupportTripSteps(string way, string what)
        {
            bool down = way == "down";
            string slug = "ally-support-" + way;
            if (!down)
            {
                _steps.Add(new Step
                {
                    Slug = slug + "-end", Name = "结束上一趟", Shot = false,
                    Stage = () => { RunSession.DevAbandonRoom(); RunSession.DevFinish(); return true; }
                });
                SupBackHome(slug + "-end");
            }
            SupGoNight(slug);
            PeekEnter(SupRoom, what);
            List<GameItem> before = null;
            _steps.Add(new Step
            {
                Slug = slug + "-drop", Name = what + "：按一次空投", Shot = false,
                Stage = () => { before = SupGround(SupAmmoId); return SupPress("drop", 2, 6); }
            });
            WaitStep(slug + "-dropped", "等演完", SlDone);
            _steps.Add(new Step
            {
                Slug = slug + "-finish", Name = what + (down ? "：倒下" : "：撤离"), Shot = false,
                Stage = () =>
                {
                    _supDropped.Clear();
                    _supDropped.AddRange(SupGround(SupAmmoId).Where(x => !before.Contains(x)));
                    if (_supDropped.Count != 2) return Fail("地面上多出的不是两件：" + _supDropped.Count);
                    if (down) RunSession.DevDown();
                    else { RunSession.DevAbandonRoom(); RunSession.DevFinish(); }
                    return true;
                }
            });
            WaitStep(slug + "-summary", "等结算窗口", new Till { What = "结算开着", Ok = () => SummaryView.IsOpen });
            _steps.Add(new Step
            {
                Slug = slug + "-check", Name = what + "：结算时", Look = down ? "投下的两件没了" : "投下的两件还在地面上，拿得进库存",
                Stage = () => SummaryView.IsOpen || Fail("结算没开"),
                Check = () =>
                {
                    int on = _supDropped.Count(x => SupGround(SupAmmoId).Contains(x));
                    if (!down) foreach (GameItem it in _supDropped) ModHelper.MoveItemToInventory(it);
                    string s = MtWant(down ? "倒下了还在地面上" : "撤离时地面上没有了", on == (down ? 0 : 2));
                    return (s == "" ? "对：" : "不对：" + s.Substring(1) + "；") + "地面上还有 " + on + " 件";
                }
            });
            SupBackHome(slug);
            _steps.Add(new Step
            {
                Slug = slug + "-home", Name = what + "：回店以后", Stage = () => !RunSession.Active || Fail("还没回店"),
                Check = () =>
                {
                    var own = EmporiumEntry.Instance.GetAllOwnedItems(false, false);
                    int have = _supDropped.Count(x => own.Contains(x));
                    string s = MtWant(down ? "倒下丢的货回了店里" : "带走的货不在店里", have == (down ? 0 : 2));
                    return (s == "" ? "对：" : "不对：" + s.Substring(1) + "；") + "店里有投下的 " + have + " 件";
                }
            });
        }

        private const string SupMachineId = "hydroponic", SupBoxMachineId = "printer";


        private static void AddSupportMachineSteps()
        {
            const string slug = "ally-support-machine";
            SupGoNight(slug);
            PeekEnter(SupRoom, "背包不收的机器");
            List<GameItem> before = null;
            _steps.Add(new Step
            {
                Slug = slug + "-drop", Name = "空投一台水培系统", Shot = false,
                Stage = () => { _supDropped.Clear(); before = SupGround(SupMachineId); return SupPress("machine", 2, 6); }
            });
            WaitStep(slug + "-dropped", "等演完", SlDone);
            _steps.Add(new Step
            {
                Slug = slug + "-box", Name = "箱子里开出 3D 打印机和磁带", Shot = false,
                Stage = () =>
                {
                    GameItem printer = GameBridge.SpawnById(SupBoxMachineId), tape = GameBridge.SpawnById("cassette1l");
                    if (printer == null || tape == null) return Fail("生成不了打印机或磁带");
                    if (!GameBridge.BackpackRefuses(printer)) return Fail("背包收得下打印机");
                    if (!GameBridge.DevToGround(printer)) return Fail("打印机放不上地面");
                    if (!RunSession.DevBoxFound(printer)) return Fail("打印机没记进送回的名单");
                    if (RunSession.DevBoxFound(tape)) return Fail("磁带记进了送回的名单");
                    _supDropped.Add(printer);
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = slug + "-finish", Name = "两台机器：撤离", Shot = false,
                Stage = () =>
                {
                    List<GameItem> air = SupGround(SupMachineId).Where(x => !before.Contains(x)).ToList();
                    if (air.Count != 1 || !GameBridge.BackpackRefuses(air[0])) return Fail("地面上没多出一台水培系统：" + air.Count);
                    _supDropped.Add(air[0]);
                    RunSession.DevAbandonRoom();
                    RunSession.DevFinish();
                    return true;
                }
            });
            SupBackHome(slug);
            _steps.Add(new Step
            {
                Slug = slug + "-home", Name = "两台机器：回店以后", Stage = () => !RunSession.Active || Fail("还没回店"),
                Check = () =>
                {
                    var own = EmporiumEntry.Instance.GetAllOwnedItems(false, false);
                    List<string> lost = _supDropped.Where(x => !own.Contains(x)).Select(x => x.identifier).ToList();
                    return lost.Count == 0 ? "对：水培系统、3D 打印机都送回店里了" : "不对：没送回店里：" + string.Join("、", lost.ToArray());
                }
            });
        }


        private static void SupGoNight(string slug)
        {
            _steps.Add(new Step { Slug = slug + "-go", Name = "重新出门", Shot = false, Stage = () => { DevPanel.ForceTravel(); return true; } });
            WaitStep(slug + "-night", "等到夜行地点", new Till { What = "到了夜行地点", Ok = () => RunSession.Active });
        }

        private static void SupBackHome(string slug)
        {
            WaitStep(slug + "-over", "等结算窗口", new Till { What = "结算开着或已回店", Ok = () => SummaryView.IsOpen || !RunSession.Active });
            _steps.Add(new Step { Slug = slug + "-back", Name = "返回店铺", Shot = false, Stage = () => { if (SummaryView.DevBack != null) SummaryView.DevBack(); return true; } });
            _steps.Add(new Step
            {
                Slug = slug + "-leave", Name = "确认离开", Shot = false,
                Stage = () => { if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); return true; }
            });
            WaitStep(slug + "-gone", "等回到店里", new Till { What = "回到店里", Ok = () => !RunSession.Active });
        }

        private static int SupFoeHp(Battle b) { return b.Units.Where(u => !u.IsAlly).Sum(u => u.Hp); }

        private static void AddSupportSteps()
        {
            ModRegistry.Remove(SupMod);
            SupRegister();
            KeepAfterLeave = true;
            PeekEnter(SupRoom, "呼叫支援三个动作");
            _steps.Add(new Step
            {
                Slug = "ally-support-names", Name = "没给图的按钮，名字怎么排", Look = "技能栏没图的按钮：四个字分成两行、各两个字，不出框",
                Stage = () => Cur() != null, Check = () => BattleView.DevNameFitBad()
            });
            SupStep("ally-support-beam", "按钮放一次扫射", "从主角往右一条激光，两个敌人掉血", "beam", 9, 4,
                b => MtWant("敌人没掉血", SupFoeHp(b) < _supHp));
            SupStep("ally-support-boom", "按钮放一次轰炸", "敌人那一片橙色爆开、掉血，主角没事", "boom", 7, 4,
                b => MtWant("敌人没掉血", SupFoeHp(b) < _supHp) + MtWant("主角掉血了", b.Hero.Hp == b.Hero.MaxHp));
            SupStep("ally-support-drop", "按钮投一次空投", "弹药图标落进那一格，地面栏多出两份弹药，记录里“空投送达”", "drop", 2, 6,
                b => MtWant("备弹没多", RunSession.DevSupAmmo() > _supAmmo) + MtWant("记录里没有那一句", BattleView.DevLogSince(_supLog, "空投送达")));
            SupStep("ally-support-wrong", "物品 id 写错", "什么都没多，记录里没有空投那一句", "wrong", 2, 6,
                b => MtWant("备弹变了", RunSession.DevSupAmmo() == _supAmmo) + MtWant("写了空投", !BattleView.DevLogSince(_supLog, "空投送达")));
            _steps.Add(new Step { Slug = "ally-support-full-on", Name = "当作地面已满", Shot = false, Stage = () => { RunSession.DevBarterGroundFull = true; return true; } });
            SupStep("ally-support-full", "地面已满时空投", "记录里写地面已满、离开此处后放入缴获", "drop", 2, 6,
                b => MtWant("没留着两件", RunSession.DevBarterHeldCount == _supHeld + 2) + MtWant("记录里没有那一句", BattleView.DevLogSince(_supLog, "缴获")));
            _steps.Add(new Step { Slug = "ally-support-full-off", Name = "撤掉“当作地面已满”", Shot = false, Stage = () => { RunSession.DevBarterGroundFull = false; return true; } });
            AddSupportStackSteps();
            AddSupportTripSteps("leave", "投完马上撤，货带得走");
            AddSupportTripSteps("down", "投完倒下，货丢掉");
            AddSupportMachineSteps();
            SupGoNight("ally-support-done");
            _steps.Add(new Step { Slug = "ally-support-out", Name = "撤掉登记", Shot = false, Stage = () => { RunSession.DevBarterGroundFull = false; ModRegistry.Remove(SupMod); return true; } });
        }
    }

    internal static partial class BattleView
    {

        internal static string DevNameFitBad()
        {
            var bad = new List<string>();
            var seen = new List<string>();
            foreach (float w in new[] { BarIconW })
                foreach (string name in new[] { "呼叫支援", "呼叫支援队伍增援", "Call Reinforcements" })
                    foreach (bool later in new[] { false, true })
                    {
                        UiButton b = IconButton(_skillRoot,0f, _barRowY, w, HandRowH, "", later ? "攻击" : name, () => { }, () => "");
                        if (later) SetBtn(b, name, true, false);
                        TMPro.TextMeshProUGUI lab = b.Label;
                        lab.ForceMeshUpdate();
                        var lines = new List<string>();
                        for (int i = 0; i < lab.textInfo.lineCount; i++)
                        {
                            TMPro.TMP_LineInfo li = lab.textInfo.lineInfo[i];
                            var cs = new System.Text.StringBuilder();
                            for (int c = li.firstCharacterIndex; c <= li.lastCharacterIndex; c++) cs.Append(lab.textInfo.characterInfo[c].character);
                            lines.Add(cs.ToString().Trim());
                        }
                        string what = w + " 宽“" + name + "”" + (later ? "（换字）" : "") + " " + string.Join("/", lines.ToArray()) + " " + lab.fontSize.ToString("0.#") + " 号";
                        seen.Add(what);
                        if (lines.Count > 2 || lines.Any(x => x.Length < 2) || lab.textBounds.size.x > lab.rectTransform.rect.width + 0.5f) bad.Add(what);
                        UnityEngine.Object.Destroy(b.gameObject);
                    }
            _devBarTips.Remove("");

            foreach (KeyValuePair<ActDef, UiButton> kv in _actBtns)
            {
                UiButton b = kv.Value;
                if (b == null || b.Icon != null || !b.gameObject.activeInHierarchy || ActNo(kv.Key) == 0) continue;
                string shown = b.Label.text.Replace("\n", "");
                string what = "同名第 " + ActNo(kv.Key) + " 个写着“" + b.Label.text.Replace("\n", "/") + "”";
                seen.Add(what);
                if (shown != Loc.T(kv.Key.NameKey) || b.transform.Find(ActNoName) == null) bad.Add(what);
            }
            return bad.Count == 0 ? "对：" + string.Join("；", seen.ToArray()) : "不对：" + string.Join("；", bad.ToArray());
        }
    }

    internal static partial class RunSession
    {

        internal static int DevSupAmmo() { return _state == null ? 0 : _state.Ammo.Sum(x => x.Value); }
    }
}
#endif
