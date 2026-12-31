#if !NR_RELEASE
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static GameItem _caneItem;
        private static string _caneShort;
        private static CanePull _caneWant;
        private static int _caneLog, _caneHp;
        private static string _caneSkip;

        private static readonly LayoutEntry CaneRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "拐杖糖", Slug = "cane-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "..............",
                "..............",
                "..............",
                "..............",
                "...P..t.......",
                "..............",
                "..............",
                ".........g....",
                "..............",
                "..............")
        };

        private static GameItem CaneRest()
        {
            List<GameItem> l = ItemPlaces.List(PlaceRules.DevList);
            return l == null ? null : l.FirstOrDefault(i => i != null && i.identifier == CandyCane.BrokenId);
        }


        private static bool CaneThrowOk()
        {
            return CaneThrow.DevThrown == 1 && CaneThrow.DevHooked == 1 && CaneThrow.DevBroke == 1 && CaneThrow.DevRibbons > 0
                && CaneThrow.DevTailOff < 1f && CaneThrow.DevHandOff <= 26f;
        }
        private static string CaneThrowSaid()
        {
            return "；扔出去 " + CaneThrow.DevThrown + "、勾住 " + CaneThrow.DevHooked + "、断开 " + CaneThrow.DevBroke + " 次，绸带画了 " + CaneThrow.DevRibbons + " 帧，离糖尾最远 "
                + CaneThrow.DevTailOff.ToString("F1") + "、离你身子最远 " + CaneThrow.DevHandOff.ToString("F1") + " 个像素";
        }


        private static bool CaneAgain(int x, int y)
        {
            Battle b = Cur();
            if (b == null || b.IsOver) return Fail("房间没了");
            _itA.StunTurns = 0;
            _itA.Pos = new Pos(x, y);
            b.Player.AP = 3;
            BattleView.DevReset();
            BattleView.DevRedraw();
            if (!UseVia(ItemKind.CandyCane)) return false;
            _caneWant = b.Forecast(BattleAction.CandyCane(_itA.Id)).Cane;
            if (_caneWant == null) return Fail("(" + x + "," + y + ") 勾不到");
            BattleView.DevClick(x, y, false);
            CaneThrow.DevZero();
            return BattleView.DevHooking || Fail("没选上他");
        }


        private static void CaneGive(string slug)
        {
            _steps.Add(new Step
            {
                Slug = slug + "-give", Name = "地上放一根拐杖糖，等 1.2 秒补登（" + slug + "）", Shot = false, Pause = 1.2f,
                Stage = () =>
                {
                    foreach (GameItem it in GameBridge.DevGroundItems().Where(i => i.identifier == Popper.ItemId || i.identifier == GiftFx.ItemId).ToList()) it.Destroy();
                    return GameBridge.DevSpawnFound(CandyCane.ItemId) != null || Fail("拐杖糖放不到地面上");
                }
            });
        }





        private static void CaneGone(string slug)
        {
            _steps.Add(new Step
            {
                Slug = slug + "-gone", Name = "勾完，画面上不剩拐杖糖（" + slug + "）", Shot = false, Stage = () => true,
                Check = () => (BattleView.DevCaneLeft == 0 ? "对" : "不对") + "：还留着 " + BattleView.DevCaneLeft + " 根"
            });
        }


        private static void CaneFrom(string slug, string where, Pos at, Pos stop, string look)
        {
            CaneGive(slug);
            _steps.Add(new Step
            {
                Slug = slug, Name = "小偷挪到你" + where + " (" + at.X + "," + at.Y + ")、弄醒，勾过来",
                Look = "拐杖糖从你手里转着扔出去，尾巴拴一条红绸带；弯头勾住他停一下，绸带绷直，人和糖一起滑过来，脚后带几点灰；到位后绸带没了，断掉那截和碎渣落地再消失；" + look,
                Frames = 30, IntervalMs = 40, LogTail = 4,
                Stage = () => CaneAgain(at.X, at.Y),
                Act = () => { BattleView.DevClick(at.X, at.Y, false); return true; },
                Check = () => (_itA.Pos == stop && _caneWant.To == stop && CaneThrowOk() ? "对" : "不对") + "：他在 " + _itA.Pos + "（预告 " + _caneWant.To + "）" + CaneThrowSaid()
            });
            CaneGone(slug);
        }

        private static GameItem _brk;
        private static int _brkHand, _brkFood, _brkRule, _brkLog, _brkAp;
        private static string _brkSaid;


        private static bool BrittleHold()
        {
            Battle b = Cur();
            if (b == null || !Ready(b)) return false;
            BattleView.DevReset();
            _itA.Pos = new Pos(4, 4); _itA.StunTurns = 0; _itA.Hp = _itA.MaxHp = 999; _itA.States.Drop<BleedState>();
            BattleView.DevRedraw();
            _brk = CaneRest();
            if (_brk == null) return Fail("地上没有断掉的拐杖糖");
            _brkHand = GearWindow.ItemIn(0) == null ? 0 : 1;
            if (GearWindow.ItemIn(_brkHand) != null) GameBridge.DevToGround(GearWindow.ItemIn(_brkHand = 0), _brk);
            if (GearWindow.ItemIn(_brkHand) != null) return Fail("左手腾不出来");
            if (!GearWindow.PutInSlot(_brkHand, _brk)) return Fail("放不进手格：" + BattleView.DevHintLine);
            BattleView.DevSelectHand(_brkHand);
            _brkFood = RunSession.DevStartCount(ItemKind.Food); _brkRule = b.Player.Items[(int)ItemKind.Food];
            return true;
        }


        private static bool BrittleGone()
        {
            Battle b = Cur();
            int food = RunSession.DevStartCount(ItemKind.Food), rule = b.Player.Items[(int)ItemKind.Food];
            _brkSaid = "手 " + (b.Player.Hands[_brkHand] == null ? "空" : "没空") + "、手格 " + (GearWindow.ItemIn(_brkHand) == null ? "空" : "没空") + "、物品" + (GAlive(_brk) ? "还在" : "没了")
                + "、登记的吃的 " + _brkFood + " → " + food + "、这间房的 " + _brkRule + " → " + rule;
            return b.Player.Hands[_brkHand] == null && GearWindow.ItemIn(_brkHand) == null && !GAlive(_brk) && food == _brkFood - 1 && rule == _brkRule - 1;
        }


        private static void AddBrittleSteps()
        {
            _steps.Add(new Step
            {
                Slug = "brittle-hold", Name = "把断掉的拐杖糖拖进空着的手格",
                Look = "装备窗口那只手的格子里是断掉的拐杖糖；底栏那只手写着它的名字；行动点还是 3",
                Stage = BrittleHold,
                Check = () =>
                {
                    HeldItem held = Cur().Player.Hands[_brkHand];
                    WeaponSpec w = held == null ? null : held.Weapon;
                    return (w != null && w.Damage == 36 && w.Has(MeleeFx.Brittle) && w.Has(MeleeFx.Nimble) && w.Has(MeleeFx.Bleed) && w.Class == WeaponClass.Blade && w.ModSlots == 0 && Cur().Player.AP == 3
                        && GameBridge.IsRegistered(RunSession.DevCarriedNow, _brk) ? "对" : "不对") + "：手上 " + (w == null ? "空" : w.Id + " 伤害 " + w.Damage + " 特效 " + MeleeFxTable.Names(w.Fx))
                        + "，行动点 " + Cur().Player.AP + "，还算带着的吃的 " + GameBridge.IsRegistered(RunSession.DevCarriedNow, _brk);
                }
            });
            _steps.Add(new Step
            {
                Slug = "brittle-tip", Name = "指着手上那截看提示框",
                Look = "'[夜行]'里有伤害 36、流血、轻巧、'易碎：重击伤害为 2 倍，必定流血，命中后碎裂'；'食用：饱食 +200 千卡'那一段还在；不出框、不叠字",
                Stage = () => GnTipShow(_brk),
                Check = () => !(GameBridge.DevTooltipText(_brk) ?? "").Contains(Loc.T("nightrun.tip.food_head", CandyCane.BrokenKcal)) ? "不对：吃的那一段没了：" + GameBridge.DevTooltipText(_brk)
                    : TipHas(_brk, Loc.T("nightrun.tip.melee_fx_brittle", 2))
            });
            _steps.Add(new Step { Slug = "brittle-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { PromoTipOff(); return true; } });
            _steps.Add(new Step
            {
                Slug = "brittle-light", Name = "轻击他一下（必中）",
                Look = "他掉 29 点左右；断掉的拐杖糖还在手上，没有碎渣",
                Stage = () => BrittleHit(() => BattleView.DevDo(BattleAction.LightMelee(_brkHand, _itA.Id))),
                Check = () => (_itA.Hp < 999 && Cur().Player.Hands[_brkHand] != null && GearWindow.ItemIn(_brkHand) == _brk && CaneCrumbs.DevSpawned == 0 ? "对" : "不对") + "：他 " + _itA.Hp + "/999，手上 "
                    + (Cur().Player.Hands[_brkHand] == null ? "空了" : "还拿着")
            });
            _steps.Add(new Step
            {
                Slug = "brittle-badge", Name = "点一下他，看重击的牌子",
                Look = "他头上牌子：'近战 N%'、'伤害 72　再次点击确认（2 行动点）'、下面一行小字'必定流血，命中后碎裂'；不压人、不叠字、不出框",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _itA.Hp = 999; _itA.States.Drop<BleedState>();
                    BattleView.DevSelectHand(_brkHand);
                    BattleView.DevClick(4, 4, false);
                    BattleView.DevHover(4, 4);
                    return true;
                },
                Check = () =>
                {
                    MeleeOdds o = Cur().PreviewMelee(_itA, _brkHand);
                    string t = BattleView.DevBadgeText ?? "";
                    return (o.Damage == 72 && o.Breaks && t.Contains(Loc.T("nightrun.battle.badge_damage", 72)) && t.Contains(Loc.T("nightrun.battle.badge_brittle")) ? "对" : "不对") + "：预告 " + o.Damage + "，牌子 '" + t + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "brittle-smash", Name = "再点一下，重击（必中）",
                Look = "他掉血、流血；红白碎渣从他身前往两边散开落地；手格空了；记录'断掉的拐杖糖碎裂。'",
                Frames = 20, IntervalMs = 40, LogTail = 6,
                Stage = () => { CaneCrumbs.DevSpawned = 0; _brkLog = BattleView.DevLogCount; _evMark = Cur().Events.Count; return true; },
                Act = () => BrittleHit(() => BattleView.DevClick(4, 4, false)),
                Check = () =>
                {
                    bool gone = BrittleGone(), said = BattleView.DevLogSince(_brkLog, Loc.T("nightrun.log.shattered", Loc.T("nightrun.item.broken_candy_cane_name")));
                    int broke = Cur().Events.Skip(_evMark).Count(e => e.Type == EventType.Shattered);
                    return (gone && said && broke == 1 && _itA.Hp < 999 && BleedState.Now(_itA.States) && CaneCrumbs.DevSpawned == 1 ? "对" : "不对") + "：他 " + _itA.Hp + "/999、流血 " + BleedState.Now(_itA.States) + "；"
                        + _brkSaid + "；记录写了 " + said + "、碎渣散了 " + CaneCrumbs.DevSpawned + " 次";
                }
            });
            _steps.Add(new Step
            {
                Slug = "brittle-eat", Name = "再拿一截，拿在手上双击吃掉",
                Look = "手格空了；行动点和吃别的东西扣得一样；记录写吃了、饱食 +200",
                LogTail = 4,
                Stage = () =>
                {
                    if (!BrittleHold()) return false;
                    Battle b = Cur();
                    Needs was = b.Player.Needs;
                    b.Player.Needs = Needs.Start(b.Cfg);
                    b.Player.Needs.Fed = 500;
                    int fed = b.Player.Needs.Fed, ap = b.Player.AP, price = b.EatCost(Provisions.Fx(_brk, b.Cfg));
                    string why;
                    bool ate = RunSession.DevUseThis(_brk, out why);
                    BattleView.DevSettle();
                    _brkAp = ap - b.Player.AP - price;
                    int got = b.Player.Needs.Fed - fed;
                    bool gone = BrittleGone();
                    _brkSaid = (ate && gone && price > 0 && _brkAp == 0 && got == CandyCane.BrokenKcal ? "对" : "不对") + "：吃了 " + ate + "（" + why + "）、饱食 +" + got + "、扣 " + (ap - b.Player.AP) + " 行动点（吃东西的价 " + price + "）；" + _brkSaid;
                    b.Player.Needs = was;
                    return true;
                },
                Check = () => _brkSaid
            });
        }


        private static string CaneLeftover(string id, ItemKind kind, string leftId, bool loot)
        {

            GameItem keep = CaneRest();
            foreach (GameItem x in GameBridge.DevGroundItems().Where(i => i != keep && (i.identifier == Popper.ItemId || i.identifier == GiftFx.ItemId || i.identifier == CandyCane.BrokenId)).ToList()) x.Destroy();
            string why = "", gone;
            GameItem it = null;
            for (int k = 0; k < 6 && it == null; k++)
            {
                if (loot) it = RunSession.DevFound(id, out why);
                else
                {
                    it = GameBridge.DevSpawnFound(id);
                    if (it != null) RunSession.DevRegisterCarried(new List<GameItem> { it });
                }
                if (it == null && !GameBridge.DevMakeRoom(out gone, true, keep)) break;
            }
            if (it == null) return "不对：" + id + " 放不到地面上 " + why;
            if (loot) StolenHelper.InitStolenItem(it, 100);
            int heat = StolenHelper.IsStolenItem(it) ? StolenHelper.GetFoundChance(it) : 0;
            if (loot && heat <= 0) return "不对：" + id + " 打不上热度";
            HashSet<GameItem> before = new HashSet<GameItem>(ItemPlaces.List(PlaceRules.DevList));
            GameBridge.ConsumeInto(RunSession.DevCarriedNow, kind, it, leftId);
            GameItem rest = ItemPlaces.List(PlaceRules.DevList).FirstOrDefault(i => i != null && i.identifier == leftId && !before.Contains(i));
            if (rest == null) return "不对：没找到换出来的 " + leftId;
            bool isLoot = RunSession.DevIsLoot(rest);
            int got = StolenHelper.IsStolenItem(rest) ? StolenHelper.GetFoundChance(rest) : 0;
            bool apart = !RunSession.DevSameLot(it, rest);
            rest.Destroy();
            return (isLoot == loot && got == heat && apart ? "对" : "不对") + "：" + (loot ? "搜来的 " : "自己带的 ") + id + "（热度 " + heat + "）换出 " + leftId + "，算货 " + isLoot + "、热度 " + got + "、自成一组 " + apart;
        }


        private static string GiftLeftover(bool loot)
        {
            foreach (GameItem x in GameBridge.DevGroundItems().Where(i => i.identifier == Popper.ItemId).ToList()) x.Destroy();
            string why = "", gone;
            GameItem it = null;
            for (int k = 0; k < 20 && it == null; k++)
            {
                if (loot) it = RunSession.DevFound(Festival.GiftId, out why);
                else
                {
                    it = GameBridge.DevSpawnFound(Festival.GiftId);
                    if (it != null) RunSession.DevRegisterCarried(new List<GameItem> { it });
                }
                if (it == null && !GameBridge.DevMakeRoom(out gone, true, CaneRest())) break;
            }
            if (it == null) return "不对：礼物放不到地面上 " + why;
            if (loot) StolenHelper.InitStolenItem(it, 100);
            int heat = StolenHelper.IsStolenItem(it) ? StolenHelper.GetFoundChance(it) : 0;
            if (loot && heat <= 0) return "不对：礼物打不上热度";
            GameBridge.HookGift(it);
            if (it.onActivateSlotItemFunc == null) return "不对：礼物双击不了";
            List<GameItem> fresh;
            while (true)
            {
                HashSet<GameItem> before = FtAll();
                it.onActivateSlotItemFunc(it, it.parentInventory, null);
                BattleView.DevSettle();
                fresh = FtAll().Where(x => !before.Contains(x)).ToList();

                if (fresh.Count != 0 || !GAlive(it) || !GameBridge.DevMakeRoom(out gone, true, it)) break;
            }
            if (fresh.Count != 1) return "不对：拆完该多出一件小道具，多出 " + fresh.Count + " 件";
            GameItem toy = fresh[0];
            bool isLoot = RunSession.DevIsLoot(toy);
            int got = StolenHelper.IsStolenItem(toy) ? StolenHelper.GetFoundChance(toy) : 0;
            bool apart = !RunSession.DevSameLot(it, toy);
            toy.Destroy();
            return (isLoot == loot && got == heat && apart ? "对" : "不对") + "：" + (loot ? "搜来的" : "自己带的") + "礼物（热度 " + heat + "）拆出小道具，算货 " + isLoot + "、热度 " + got + "、自成一组 " + apart;
        }


        private static void AddCaneLeftoverSteps()
        {
            MCheck("cane-loot", "搜来的、带热度的整根拐杖糖用掉：断掉的那截也算货、带热度", () => CaneLeftover(CandyCane.ItemId, ItemKind.CandyCane, CandyCane.BrokenId, true));
            MCheck("cane-own", "自己带的整根用掉：断掉的那截还是自己的", () => CaneLeftover(CandyCane.ItemId, ItemKind.CandyCane, CandyCane.BrokenId, false));
            MCheck("beer-loot", "搜来的、带热度的啤酒喝掉：空瓶也算货、带热度", () => CaneLeftover("red_beer", ItemKind.RedBeer, "empty_beer_bottle", true));
            MCheck("beer-own", "自己带的啤酒喝掉：空瓶还是自己的", () => CaneLeftover("red_beer", ItemKind.RedBeer, "empty_beer_bottle", false));
            MCheck("gift-loot", "搜来的、带热度的礼物拆开：小道具也算货、带热度，另算一份", () => GiftLeftover(true));
            MCheck("gift-own", "自己带的礼物拆开：小道具还是自己的", () => GiftLeftover(false));
        }

        private static int _robFood;
        private static readonly GameItem[] _robHands = new GameItem[2];


        private static void AddBrittleRobbedSteps()
        {
            _steps.Add(new Step { Slug = "brk-rob-wait", Name = "等断掉的那截补登（不截图）", Shot = false, Pause = 1.2f, Stage = () => CaneRest() != null || Fail("没有断掉的拐杖糖") });
            MCheck("brk-robbed", "拿着断掉的拐杖糖被小偷夺走：带着的吃的少一份", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return "不对：" + _why;
                BattleView.DevReset();
                _itA.Pos = new Pos(4, 4); _itA.StunTurns = 0; _itA.Pain = 0; _itA.Hp = _itA.MaxHp = 999; _itA.States.Drop<BleedState>();
                b.Player.Hp = b.Player.MaxHp;
                b.Difficulty = RunDifficulty.Master;
                BattleView.DevRedraw();
                _brk = CaneRest();
                if (_brk == null) return "不对：没有断掉的拐杖糖";
                for (int h = 0; h < 2; h++) if ((_robHands[h] = GearWindow.ItemIn(h)) != null) GameBridge.DevToGround(_robHands[h], _brk);
                if (!GearWindow.PutInSlot(0, _brk)) return "不对：放不进左手：" + BattleView.DevHintLine;
                GameItem bar = WSpawn("li_eat_snackbar");
                if (bar == null) return "不对：能量棒放不到地面上";
                RunSession.DevRegister(bar);
                int food = RunSession.DevStartCount(ItemKind.Food), rule = b.Player.Items[(int)ItemKind.Food];
                _robFood = food;

                var cane = b.Player.Hands[0];
                int[] keep = (int[])b.Player.Items.Clone();
                for (int k = 0; k < keep.Length; k++) b.Player.Items[k] = k == (int)ItemKind.Food ? 2 : 0;
                b.Player.Hands[0] = null;
                int floorOnly = b.StealTarget(b.Player);
                b.Player.Hands[0] = cane;
                for (int k = 0; k < keep.Length; k++) b.Player.Items[k] = keep[k];
                if (floorOnly != -1) return "不对：吃的只剩地面上的，夺走那一截以后还挑中 " + floorOnly;
                GameBridge.DevEmptyPocket(bar);
                if (!GameBridge.DevIntoPocket(bar)) return "不对：能量棒放不进口袋";
                ForceCard(b, _itA, CardKind.ThiefDisarm);

                if (rule < 2 || _itB.Down || _itB.Id < _itA.Id) return "不对：摆不出来，身上吃的 " + rule + " 份、后手小偷倒下 " + _itB.Down + "、编号 " + _itA.Id + "/" + _itB.Id;
                _itB.Pos = b.ReachableCells(b.MoveCellsOf(b.Player)).First(c => b.Grid.Adjacent(c, b.Player.Pos) && !(c == _itA.Pos));
                _itB.StunTurns = 0; _itB.Pain = 0; _itB.Hp = _itB.MaxHp = 999; _itB.Stolen = -1; _itB.States.Drop<BleedState>();
                int[] had = (int[])b.Player.Items.Clone();
                for (int k = 0; k < b.Player.Items.Length; k++) if (k != (int)ItemKind.Food) b.Player.Items[k] = 0;
                b.Player.Items[(int)ItemKind.Food] = 2;
                ForceCard(b, _itB, CardKind.Snatch);
                BattleView.DevRedraw();
                int mark = b.Events.Count;
                BattleView.DevDo(BattleAction.EndTurn());
                BattleView.DevSettle();
                bool taken = RunSession.DevDisarmedItem(_itA.Id) == _brk;
                int now = RunSession.DevStartCount(ItemKind.Food), ruleNow = b.Player.Items[(int)ItemKind.Food];
                for (int k = 0; k < had.Length; k++) if (k != (int)ItemKind.Food) b.Player.Items[k] = had[k];
                b.Player.Items[(int)ItemKind.Food] += rule - 2;
                int stole = b.Events.Skip(mark).Count(x => x.Type == EventType.Stole);
                return (taken && now == food - 2 && ruleNow == 0 && _itB.Stolen == (int)ItemKind.Food && stole == 1 ? "对" : "不对") + "：夺走了 " + taken + "；登记的吃的 " + food + " → " + now + "、这间房的 " + rule + " → " + ruleNow
                    + "；后手小偷手里 " + _itB.Stolen + "、偷走记了 " + stole + " 条";
            });
            MCheck("brk-back", "放倒他、离开房间：缴获里是那一截，关上后吃的数回来", () =>
            {
                if (RunSession.DevDisarmedItem(_itA.Id) != _brk) return "不对：上一步没夺走";
                DrFell(_itA, BodyState.Unconscious);
                string why = StLeaveRoom();
                if (why != null) return "不对：" + why;
                bool inCap = CaptureWindow.IsOpen && CaptureWindow.DevItems().Contains(_brk);
                RunSession.DevCloseCapture();
                bool alive = GAlive(_brk);
                int now = RunSession.DevStartCount(ItemKind.Food);
                string put;
                for (int h = 0; h < 2; h++) if (GAlive(_robHands[h])) GearWindow.DevPut(h, _robHands[h], out put);
                return (inCap && alive && now == _robFood ? "对" : "不对") + "：缴获里有原物 " + inCap + "，关上后还在 " + alive + "；登记的吃的 " + now + "（夺走前 " + _robFood + "）";
            });
        }


        private static bool BrittleHit(System.Action act)
        {
            RulesConfig c = Cur().Cfg;
            int hit = c.MeleeHit, cap = c.DodgeCap;
            c.MeleeHit = 300; c.DodgeCap = 0;
            try { act(); }
            finally { c.MeleeHit = hit; c.DodgeCap = cap; }
            return true;
        }

        private static void AddCandyCaneSteps()
        {
            PeekEnter(CaneRoom, "拐杖糖");
            _steps.Add(new Step
            {
                Slug = "cane-spawn", Name = "地上放一根拐杖糖，等 1.2 秒补登", Shot = false, Pause = 1.2f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _caneItem = GameBridge.DevSpawnFound(CandyCane.ItemId);
                    return _caneItem != null || Fail("拐杖糖放不到地面上");
                }
            });
            _steps.Add(new Step
            {
                Slug = "cane-tip", Name = "指着拐杖糖看提示框",
                Look = "名字、说明、小字；'[夜行]'一段六行：拉到身边、5 格内直线或斜线、2 回合无法行动、替你挡枪、行动点、对谁无效；图占 1×3 格、不糊",
                Stage = () => _caneItem != null ? GnTipShow(_caneItem) : Fail("拐杖糖没了"),
                Check = () => TipHas(_caneItem, Loc.T("nightrun.tip.cane_head"))
            });
            _steps.Add(new Step { Slug = "cane-tip-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { PromoTipOff(); return true; } });
            _steps.Add(new Step
            {
                Slug = "cane-short", Name = "没有行动点时双击拐杖糖",
                Look = "没进选人，左下写'行动点不足：使用拐杖糖需要 1 行动点。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间没了");
                    int ap = b.Player.AP;
                    b.Player.AP = 0;
                    BattleView.DevReset();
                    bool used = UseVia(ItemKind.CandyCane);
                    _caneShort = BattleView.DevHooking ? "进了选人" : BattleView.DevHintLine;
                    b.Player.AP = ap;
                    return used;
                },
                Check = () => (_caneShort == Loc.T("nightrun.why.ap.candycane", CandyCane.Ap(Cur().Cfg)) ? "对" : "不对") + "：提示是 '" + _caneShort + "'"
            });
            _steps.Add(new Step
            {
                Slug = "cane-cannot", Name = "双击拐杖糖，鼠标指着 (9,7) 拿枪的小偷（太远）",
                Look = "拿枪的小偷头上牌子大字'无法拉近'、小字'距离过远：最远 5 格。'，不出框、不压人；(6,4) 小偷站的格子亮着；提示行'拐杖糖：点击要拉近的敌人（1 行动点）。右键取消。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _itA = At(b, 6, 4); _itB = At(b, 9, 7);
                    if (_itA == null || _itB == null) return Fail("(6,4) 或 (9,7) 上没有人，布局变了");
                    if (!UseVia(ItemKind.CandyCane)) return false;
                    BattleView.DevHover(_itB.Pos.X, _itB.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    ActionQuote q = Cur().Quote(BattleAction.CandyCane(_itB.Id));
                    return BattleView.DevHooking && q.Why == "far" ? "对：在选人，他勾不了：" + q.Why : "不对：在选人 " + BattleView.DevHooking + "，勾得到他 " + q.Allowed;
                }
            });
            _steps.Add(new Step
            {
                Slug = "cane-pick", Name = "点一下 (6,4) 的小偷，选上他",
                Look = "一条青色箭头从他到你身边那格，那格画框；牌子大字'眩晕 2 回合'、小字'再次点击确认（1 行动点）'、下面'替你挡枪'；牌子不压停下那格",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !BattleView.DevHooking) return Fail("不在选人");
                    _caneWant = b.Forecast(BattleAction.CandyCane(_itA.Id)).Cane;
                    BattleView.DevClick(_itA.Pos.X, _itA.Pos.Y, false);
                    BattleView.DevHover(_itA.Pos.X, _itA.Pos.Y);
                    return true;
                },
                Check = () => BattleView.DevHooking && _caneWant != null && _caneWant.Cells == 2 && GAlive(_caneItem) && BattleView.DevBadgeCoversMore == 0 ? "对：还没勾，预告停在 " + _caneWant.To
                    : "不对：在选人 " + BattleView.DevHooking + "，预告 " + (_caneWant == null ? "没有" : _caneWant.Cells + " 格") + "，牌子压着 " + BattleView.DevBadgeCoversMore + " 处落点、箭头"
            });
            _steps.Add(new Step
            {
                Slug = "cane-hook", Name = "再点一下，勾过来",
                Look = "拐杖糖从你手里转着扔出去，尾巴拴一条红绸带；弯头勾住他停一下，绸带绷直，人和糖一起滑过来，脚后带几点灰；到位后绸带没了，断掉那截和碎渣落地再消失；你朝他探一下，他直着滑到你身边，头上换成晕；记录'用拐杖糖勾住小偷N，眩晕 2 回合。'，下一句'小偷N移位 2 格。'",
                Frames = 30, IntervalMs = 40, LogTail = 6,
                Stage = () => { CaneThrow.DevZero(); return BattleView.DevHooking || Fail("不在选人"); },
                Act = () => { BattleView.DevClick(_itA.Pos.X, _itA.Pos.Y, false); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    GameItem rest = CaneRest();
                    bool ok = _itA.Pos == _caneWant.To && b.Grid.Adjacent(b.Player.Pos, _itA.Pos) && _itA.StunTurns == b.Cfg.CaneStun && !GAlive(_caneItem) && rest != null && !BattleView.DevHooking && CaneThrowOk();
                    return (ok ? "对" : "不对") + "：他在 " + _itA.Pos + "（预告 " + _caneWant.To + "），晕 " + _itA.StunTurns + "；整根的" + (GAlive(_caneItem) ? "还在" : "没了") + "，断掉的那截" + (rest != null ? "在" : "没有") + CaneThrowSaid();
                }
            });
            CaneGone("cane-hook");
            _steps.Add(new Step
            {
                Slug = "cane-aimed", Name = "拿枪的小偷亮开枪，指着他",
                Look = "他头顶开火图标后面写'由小偷N挡枪'；说明框'向你射击'下面一行同样写",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleView.DevReset();
                    ForceCard(b, _itB, CardKind.SteadyFire);
                    BattleView.DevHover(_itB.Pos.X, _itB.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    ShotTaken t = b.TakenShots(_itB, b.PreviewEnemyShot(_itB));
                    string want = Loc.T("nightrun.battle.taken", BattleView.DevName(_itA.Id)), hover = BattleView.DevHoverInfo;
                    return (t.All && t.Id == _itA.Id && hover.Contains(want) ? "对" : "不对") + "：他挨 " + t.Shots + " 发、你挨 " + t.Rest + " 发；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cane-fire", Name = "结束回合（这一回合必中、他的枪不卡壳），子弹打在勾来的人身上",
                Look = "勾来的小偷掉血、你的血条不动；记录'小偷N 替你挨了一枪。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间已结束");
                    HeldItem gun = _itB.Gun;
                    if (gun == null) return Fail("开枪的小偷手里没有枪");
                    int lo = b.Cfg.HitMin, hi = b.Cfg.HitMax, jam = gun.Weapon.JamPermille, care = gun.Weapon.Care;
                    BattleView.DevReset();
                    _itA.Hp = _itA.MaxHp = 999;
                    _evMark = b.Events.Count; _caneLog = BattleView.DevLogCount; _caneHp = b.Player.Hp;
                    b.Cfg.HitMin = b.Cfg.HitMax = 100;
                    NoJam(gun);
                    try { BattleView.DevDo(BattleAction.EndTurn()); }
                    finally { b.Cfg.HitMin = lo; b.Cfg.HitMax = hi; gun.Weapon.JamPermille = jam; gun.Weapon.Care = care; }
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int took = b.Events.Skip(_evMark).Count(e => e.Type == EventType.Shielded && e.UnitId == b.Player.Id && e.TargetId == _itA.Id);
                    bool said = BattleView.DevLogSince(_caneLog, Loc.T("nightrun.log.taken", BattleView.DevName(_itA.Id)));
                    bool over = _itA.States.Get<HookedState>() == null && _itA.StunTurns == 1;
                    return (took > 0 && said && over && _itA.Hp < 999 && b.Player.Hp == _caneHp ? "对" : "不对") + "：替你挨 " + took + " 发，他 " + _itA.Hp + "/999，你 " + _caneHp + " → " + b.Player.Hp
                        + "；记录写了 " + said + "；到你的回合他还晕 " + _itA.StunTurns + "、不再替你挨 " + over;
                }
            });
            _steps.Add(new Step { Slug = "cane-wait", Name = "等断掉的那截补登（不截图）", Shot = false, Pause = 1.2f, Stage = () => CaneRest() != null || Fail("地上没有断掉的拐杖糖") });
            _steps.Add(new Step
            {
                Slug = "cane-rest", Name = "指着断掉的拐杖糖看提示框",
                Look = "名字'断掉的拐杖糖'、说明、小字；'[夜行] 食用：饱食 +200 千卡'和'甜'那条；图占一格、斜断口看得清",
                Stage = () => CaneRest() != null ? GnTipShow(CaneRest()) : Fail("断掉的拐杖糖没了"),
                Check = () => !Provisions.Fx(CaneRest(), Cur().Cfg).Sweet ? "不对：不带'甜'" : TipHas(CaneRest(), Loc.T("nightrun.tip.food_head", CandyCane.BrokenKcal))
            });
            _steps.Add(new Step { Slug = "cane-rest-off", Name = "收起提示框（不截图）", Shot = false, Stage = () => { PromoTipOff(); return true; } });
            CaneFrom("cane-slant", "右下", new Pos(6, 7), new Pos(4, 5), "糖是横的，只有绸带斜着");
            CaneFrom("cane-up", "正上", new Pos(3, 1), new Pos(3, 3), "糖是竖的，弯头在上");
            CaneFrom("cane-back", "左上", new Pos(0, 1), new Pos(2, 3), "糖横着、整张翻到朝左，弯头在左");
            CaneFrom("cane-near", "右边挨着", new Pos(4, 4), new Pos(4, 4), "他原地不动，照样勾住、断掉");
            AddBrittleSteps();
            CaneGive("cane-skip");
            _steps.Add(new Step
            {
                Slug = "cane-skip", Name = "小偷挪到 (3,8)、弄醒，朝下勾，刚扔出去就跳过动画",
                Look = "他已经站在 (3,5)，画面上没有拐杖糖的残片",
                Stage = () =>
                {
                    if (!CaneAgain(3, 8)) return false;
                    BattleView.DevClick(3, 8, false);
                    BattleView.DevFrame(0.01f);
                    int was = BattleView.DevCaneLeft;
                    bool played = BattleView.DevPlaying;
                    BattleView.DevSettle();
                    _caneSkip = "跳过之前画着 " + was + " 根、在播 " + played;
                    return was == 1 && played || Fail("跳过之前没画出来：" + _caneSkip);
                },
                Check = () => (_itA.Pos == new Pos(3, 5) && BattleView.DevCaneLeft == 0 ? "对" : "不对") + "：" + _caneSkip + "，跳过以后还留着 " + BattleView.DevCaneLeft + " 根；他在 " + _itA.Pos
            });
            AddCaneLeftoverSteps();
            AddBrittleRobbedSteps();
        }
    }
}
#endif
