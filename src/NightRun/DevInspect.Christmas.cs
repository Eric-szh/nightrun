#if !NR_RELEASE
using System.Linq;
using NightRun.Rules;

namespace NightRun
{



    internal static partial class DevInspect
    {
        private static GameItem _giftItem;
        private static Pos _giftSpot;
        private static Unit _giftWho;
        private static GameItem _hatItem;


        private static void AddHatSteps()
        {
            _steps.Add(new Step
            {
                Slug = "hat-board", Name = "目标板上把圣诞帽放进护甲格", Look = "左下装备窗口第一个护甲格里是圣诞帽（占 2×2 格）", Pause = 0.5f,
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    RunSession.DevCloseCapture();
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    _hatItem = GameBridge.SpawnById(SantaHatState.ItemId);
                    if (_hatItem == null) return Fail("圣诞帽没生成");
                    GameItem was = GearWindow.ArmorIn(0);
                    if (was != null) GameBridge.DevToGround(was, _hatItem);
                    string why;
                    return GearWindow.DevPut(GearWindow.FirstArmorSlot, _hatItem, out why) || Fail("帽子放不进护甲格：" + why);
                },
                Check = () => GearWindow.ArmorIn(0) == _hatItem && !GearWindow.ArmorItems().Contains(_hatItem) ? "对：戴着，不算护甲件" : "不对：护甲格里没有或算成了护甲件"
            });
            _steps.Add(new Step
            {
                Slug = "hat-tip", Name = "圣诞帽提示框",
                Look = "名字、说明、小字；'[夜行] 置于护甲格：不提供护甲值'和'每个房间首个发现你的人愣住 1 回合'，字都在框里",
                Pause = 1f,
                Stage = () => _hatItem != null ? GnTipShow(_hatItem) : Fail("圣诞帽没了"),
                Check = () => TipHas(_hatItem, Loc.T("nightrun.tip.santa_hat_effect"))
            });
            _steps.Add(new Step { Slug = "hat-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { PromoTipOff(); return true; } });
            AddGapeShot("hat-gape", "翻脸的", Attitude.Hostile, "愣住的小偷说明框写'愣住：本回合不行动'，头顶画晕的图标，他没有挪过来");
            AddGapeShot("hat-ask", "喝问的", Attitude.Territorial, "喝问中的小偷说明框里倒数那句下面还有一句'愣住：本回合不行动'");
            _steps.Add(new Step
            {
                Slug = "hat-off", Name = "帽子拿出护甲格（不截图，别留给下一组）", Shot = false,
                Stage = () => { BattleView.DevReset(); RunSession.DevAbandonRoom(); if (_hatItem != null) GameBridge.DevToGround(_hatItem); return true; }
            });
        }


        private static void AddGapeShot(string slug, string who, Attitude attitude, string look)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = "戴着帽子被" + who + "小偷发现，指着他", Look = look, Pause = 1.5f,
                Stage = () =>
                {
                    Battle b = EnterSanta(GapeMap, attitude);
                    if (b == null) return false;
                    if (!SantaHatState.Worn(b)) return Fail("进房没认到帽子");
                    if (!BattleView.DevDo(BattleAction.Move(new Pos(2, 3)))) return Fail("走不出去");
                    BattleView.DevSettle();

                    if (attitude == Attitude.Hostile) { BattleView.DevDo(BattleAction.EndTurn()); BattleView.DevSettle(); }
                    Unit t = b.Units.FirstOrDefault(u => SantaHatState.Gaping(b, u));
                    if (t == null) return Fail("没有人愣住");
                    BattleView.DevHover(t.Pos.X, t.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Unit t = Cur() == null ? null : Cur().Units.FirstOrDefault(u => SantaHatState.Gaping(Cur(), u));
                    if (t == null) return "不对：没有人愣着";
                    int lines = BattleView.DevEnemyTip(t).Split(new[] { Loc.T("nightrun.battle.intent_gaping") }, System.StringSplitOptions.None).Length - 1;
                    return (lines == 1 ? "对：" : "不对：") + "说明框里'愣住'那一句 " + lines + " 次";
                }
            });
        }


        private static void Unnoticed(Battle b, Attitude attitude)
        {
            foreach (Unit u in b.Units)
                if (!u.IsAlly) { u.Mood = Mood.Unaware; u.Facing = Dir.Left; u.Patrol = null; u.Intent = new Intent(); u.Attitude = attitude; }
        }


        private static Battle EnterSanta(string[] map, Attitude attitude)
        {
            _roomOk = false;
            BattleView.DevReset();
            var e = new LayoutEntry { Site = LayoutCatalog.DenSite, Name = "测试：圣诞小道具", Slug = "dev-santa", Kind = RoomKind.Clear, Danger = 1, Layout = new RoomLayout(0, map) };
            if (!RunSession.DevJump(e, true) || RunSession.Current == null) { Fail("进不去测试房"); return null; }
            Battle b = RunSession.Current;
            _roomOk = true;
            Unnoticed(b, attitude);
            return b;
        }


        private static readonly string[] GiftMap =
        {
            "..........",
            "..........",
            "P#....t...",
            "..........",
            "..........",
            "..........",
        };

        private static readonly string[] GapeMap =
        {
            "..........",
            "..........",
            "P#.t..t...",
            "..........",
            "..........",
            "..........",
        };

        private static void AddEmptyGiftSteps()
        {
            _steps.Add(new Step { Slug = "gift-room", Name = "进空礼物盒的测试房（不截图）", Shot = false, Stage = () => EnterSanta(GiftMap, Attitude.Hostile) != null });
            _steps.Add(new Step
            {
                Slug = "gift-spawn", Name = "测试房：地上放一件空礼物盒，等 1.2 秒补登", Shot = false, Pause = 1.2f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _giftItem = GameBridge.DevSpawnFound(GiftFx.ItemId);
                    return _giftItem != null || Fail("空礼物盒放不到地面上");
                }
            });
            _steps.Add(new Step
            {
                Slug = "gift-tip", Name = "测试房：指着空礼物盒看提示框",
                Look = "图是原版小礼物、占 2×2 格；名字、说明、小字；'[夜行]'一段：引一人前去拆开、行动点和格数、须有人看得见落点、拆开需 2 回合、警觉 +1~3",
                Stage = () => _giftItem != null ? GnTipShow(_giftItem) : Fail("空礼物盒没了"),
                Check = () => TipHas(_giftItem, Loc.T("nightrun.tip.gift_head"))
            });
            _steps.Add(new Step { Slug = "gift-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { PromoTipOff(); return true; } });
            _steps.Add(new Step
            {
                Slug = "gift-pick", Name = "测试房：双击空礼物盒，鼠标指着一个木人看得见的空格",
                Look = "只亮一格；一个木人头上有转头小图标，一条虚线停在落点旁边，圆圈编号；说明框'某某将前去查看'，没有警觉那一行",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!UseVia(ItemKind.EmptyGift)) return false;
                    for (int i = 0; i < b.Grid.Count; i++)
                    {
                        Pos c = b.Grid.At(i);
                        string why;
                        if (!b.CanApply(BattleAction.Throw(ItemKind.EmptyGift, c), out why)) continue;
                        System.Collections.Generic.List<Pos> path, schedule;
                        _giftWho = b.PreviewLureWalk(ItemKind.EmptyGift, c, out path, out schedule);
                        if (_giftWho == null || path.Count < 3) continue;
                        _giftSpot = c;
                        BattleView.DevHover(c.X, c.Y);
                        return true;
                    }
                    return Fail("找不到一个要走两步以上才到的落点");
                },
                Check = () => BattleView.DevLurePreviewId == _giftWho.Id ? "对：预览是 " + _giftWho.Id + " 号" : "不对：预览的人是 " + BattleView.DevLurePreviewId
            });
            _steps.Add(new Step
            {
                Slug = "gift-throw", Name = "测试房：点那一格扔过去",
                Look = "盒子沿弧线飞到那一格；那个木人头顶'查看'；记录'扔出空礼物盒：某某前去查看。'",
                Frames = 30, IntervalMs = 40, LogTail = 6,
                Stage = () => BattleView.Throwing || Fail("不在选落点"),
                Act = () => { BattleView.DevClick(_giftSpot.X, _giftSpot.Y, false); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    if (GAlive(_giftItem)) return "不对：空礼物盒没扣掉";
                    return b.CasingWalks.Any(w => w.UnitId == _giftWho.Id) ? "对：他在过去，盒子没了" : "不对：没人过去";
                }
            });
        }
    }
}
#endif
