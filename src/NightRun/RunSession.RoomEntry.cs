using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{







    internal static partial class RunSession
    {

        private sealed class EntryRun
        {
            public EntryFacts F;
            public StepRow<EntryStep> R;
            public RouteNode N;
            public RoomVisit V;
            public AmbushState St;

            public string Word;
            public string TollNote = "", GroundNote = "", CaptureNote, NeedsNote = "", TravelNote = "", RegainNote = "", HealNote = "", HomeNote = "";
            public int RestBefore;

            public Rng Rng;
            public string Site;

            public bool Again;
            public string Title;
            public Action<RoomSetup> Tweak;
            public Func<ulong> SeedOf;
            public RoomSetup Setup;
            public ulong RoomSeed;
        }

        internal static class RoomEntry
        {

            internal static void Go(RouteNode n)
            {
                RoomBegin("进房", n, n.Kind + (n.Done ? "|做完了的" : ""));
                var e = new EntryRun { N = n, Again = n.Done, F = new EntryFacts(false, false, n.Kind == RoomKind.Rest, n.Walkable, n.Visited, false, n.Kind == RoomKind.Stop) };
                e.R = EntryRules.Of(e.F);
                Run(e, "进房");
            }


            internal static void Corridor(AmbushState st)
            {
                RoomBegin("进过道", st.Node, st.A + "到" + st.B + "|闸" + st.Gate + (st.Node != null ? "|再进" : ""));
                if (st.Node != null) st.Node.Zone = Corridors.SegZone(_route, st.A, st.B);
                var e = new EntryRun { St = st, N = st.Node, F = new EntryFacts(true, st.Gate >= 0, false, false, st.Node != null, false) };
                e.R = EntryRules.Of(e.F);
                Run(e, "进过道");
            }

            private static void Run(EntryRun e, string part)
            {
                Action<EntryStep> mark = null;
#if !NR_RELEASE
                mark = s => { string w = e.Word ?? EntryRules.Name(s); e.Word = null; if (w != null) RoomMark(part, w); };
#endif
                StepRun.Go(e.R.Steps, s => Do(s, e), (guard, act) => ProbeLog.Try(guard, act), mark);
            }





            internal static RoomSetup SetupFor(Route route, RouteNode n, NightRun.Rules.Loadout lo, bool again, Action<RoomSetup> corridor, bool preview)
            {
                var setup = new RoomSetup
                {
                    Map = n.Layout.Map, Reinforcements = n.Layout.Reinforcements + n.Extra, Loadout = lo,
                    Patrols = n.Layout.Patrols, Private = n.Layout.Private, Objective = RoomLayout.ObjectiveOf(n.Kind),
                    Memory = n.Memory,
                    WasDone = again,
                    RatsGone = n.Routed,
                    Placement = n.Placement,
                    NoBoxes = BoxLoot.NoBoxesNow(n),
                    CoverLoot = preview || n.Cover == null ? null : n.Cover.Enter(UtilityDefs.CoverSearch(lo.Passives)),
                    CardDept = n.Layout.GateDoor ? (n.Layout.GateCaptain != null ? KeyCards.PassDept : KeyCards.AnyDept) : KeyCards.DeptOfTheme(n.Theme),
                    MercZone = MercZones.OfTheme(n.Theme),
                    GateCarrier = n.Layout.GateCarrier,
                    GateCaptain = n.Layout.GateCaptain,
                    BudgetGuns = n.BudgetGuns,
                    Dummies = n.Layout.Dummies,
                    Corridor = n.IsCorridor
                };
                RoomSetups.Fill(route, n, setup, Cfg, corridor, preview, MomentTry, preview ? null : MomentMark("开对局"), s => ProbeLog.Line(s));
                return setup;
            }


            private static bool Do(EntryStep s, EntryRun e)
            {
                RouteNode n = e.N;
                switch (s)
                {
                    case EntryStep.Rubble:
                    {

                        RouteEdge gate = _route.RubbleGate(n);
                        if (gate == null) return true;
                        _rubbleNode = n;
                        _rubbleEdge = gate;
                        _note = "";
                        ProbeLog.Line("[路线] 去 #" + n.Id + " 要先过塌方，等玩家选");
                        ShowRoute();
#if !NR_RELEASE
                        e.Word = EntryRules.RubbleStop;
#endif
                        return false;
                    }
                    case EntryStep.Ambush:




                        if (!_route.Net || !AmbushBeforeMove(n.Id)) return true;
#if !NR_RELEASE
                        e.Word = EntryRules.AmbushStop;
#endif
                        return false;
                    case EntryStep.Toll:
                        if (!_route.Net) return true;
                        {
                            List<int> opts = RouteNet.Options(_route, Cfg);
                            NetMove mv = RouteNet.Move(_route, n.Id, Cfg);

                            if (mv.Path == null) ProbeLog.Line("[路线] 进 #" + n.Id + "：从 " + NetName(RouteNet.Here(_route)) + " 找不到路（开发直接进的），不扣路费");
                            else e.TollNote = NetToll(mv, n.Id, opts);
                        }
                        return true;
                    case EntryStep.Ground:


                        Step("换地面");
                        e.GroundNote = RoomGround.MoveTo(n);
                        return true;
                    case EntryStep.CloseCapture:

                        Step("关缴获");
                        e.CaptureNote = Cat(e.GroundNote, RoomCapture.Close());
                        AskQueue.Drop("进房间");
                        return true;
                    case EntryStep.Arrive:
                        Step("进路线");
                        _route.Enter(n);
                        e.V = _rooms.Enter(n, null);
                        DataRecRoomIn(n);
                        ProbeLog.Section("进房间 #" + n.Id + " " + KindName(n));
                        return true;
                    case EntryStep.Needs:


                        if (_state.Needs != null)
                        {
                            int fedBefore = _state.Needs.Fed, waterBefore = _state.Needs.Water;
                            int lost = _state.NeedsEnterRoom(Cfg);
                            int travelFed = Math.Max(0, fedBefore - _state.Needs.Fed), travelWater = Math.Max(0, waterBefore - _state.Needs.Water);
                            if (travelFed > 0 || travelWater > 0) e.TravelNote = Loc.T("nightrun.run.enter_travel", travelFed, travelWater);
                            e.TravelNote = Cat(e.TollNote, e.TravelNote);
                            ProbeLog.Line("[饱食] 进房间：饱食 " + _state.Needs.Fed + "，水分 " + _state.Needs.Water + (lost > 0 ? "，掉 " + lost + " 点生命" : "") + "（" + (NeedsStateLine() ?? "正常") + "）");
                            if (lost > 0) e.NeedsNote = _state.Needs.Dehydrated && _state.Needs.Poisoned && !_state.Intake.Immune ? Loc.T("nightrun.run.enter_dehyd_poison", lost)
                                : _state.Needs.Dehydrated ? Loc.T("nightrun.run.enter_dehyd", lost) : Loc.T("nightrun.run.enter_poison", lost);
                        }
                        else if (_state.Intake != null && (_state.Intake.Poisoned || _state.Intake.MildPoison > 0))
                        {
                            e.TravelNote = e.TollNote;

                            int lost = _state.NeedsEnterRoom(Cfg);
                            ProbeLog.Line("[成瘾] 进房间：中毒，掉 " + lost + " 点生命");
                            if (lost > 0) e.NeedsNote = Loc.T("nightrun.run.enter_poison", lost);
                        }
                        return true;
                    case EntryStep.TollOnly:
                        ProbeLog.Line("[饱食] 回到做完了的 #" + n.Id + "：只扣路费，不扣进房那笔（饱食 " + (_state.Needs != null ? _state.Needs.Fed + "，水分 " + _state.Needs.Water : "不启用") + "）");
                        return true;
                    case EntryStep.BlueBlood:
                    {

                        int healed = _state.BlueBloodEnterRoom(Cfg);
                        if (healed > 0)
                        {
                            e.NeedsNote = Cat(e.NeedsNote, Loc.T("nightrun.run.blue_blood_heal", healed));
                            ProbeLog.Line("[蓝血] 进房间：恢复 " + healed + "，生命 " + _state.Hp);
                        }
                        return true;
                    }
                    case EntryStep.Food:
                    {

                        bool protein = _state.Needs != null && _state.Needs.NextHeal > 0;
                        int healed = _state.FoodEnterRoom(Cfg);
                        if (healed > 0)
                        {
                            e.HealNote = Loc.T(protein ? "nightrun.food.enter_protein" : "nightrun.food.enter_steroid", healed);
                            ProbeLog.Line("[词条] 进房间：恢复 " + healed + "，生命 " + _state.Hp);
                        }
                        return true;
                    }
                    case EntryStep.Regain:
                    {

                        int was = _state.Stamina < 0 ? Cfg.StaminaMax : _state.Stamina;
                        int fedSpent, mlSpent;

                        Rules.Needs nb = _state.Needs;
                        string weakWhy = nb == null ? "，不启用饱食水分" : nb.Starving || nb.Dehydrated ? "，极度饥饿或脱水不回" : nb.Hungry(Cfg) || nb.Thirsty(Cfg) ? (Cfg.RoomRegainCostsNeeds ? "，饥饿或口渴只回 " + Cfg.BreatheGainWeak + " 点" : "，饥饿或口渴回一半") : "";
                        int got = _state.StaminaEnterRoom(Cfg, out fedSpent, out mlSpent);
                        if (got > 0)
                            e.RegainNote = fedSpent > 0 || mlSpent > 0 ? Loc.T("nightrun.skill.log_room_regain", got, fedSpent, mlSpent) : Loc.T("nightrun.skill.log_room_regain_plain", got);
                        ProbeLog.Line("[体力] 进房间：" + was + " → " + _state.Stamina + "/" + Cfg.StaminaMax + "（回 " + got + " 点"
                            + weakWhy + (Cfg.StaminaPerRoom > got && got > 0 && weakWhy == "" ? "，到上限" : "")
                            + (fedSpent > 0 || mlSpent > 0 ? "；扣饱食 " + fedSpent + "、水分 " + mlSpent : "") + "）");
                        e.RegainNote = Cat(e.RegainNote, e.HealNote);
                        return true;
                    }
                    case EntryStep.NoRegain:

                        ProbeLog.Line("[路线] 回到做完了的 #" + n.Id + "：体力不回" + (n.Kind == RoomKind.Rest ? "、不再回血" : ""));
                        e.RegainNote = Cat(e.RegainNote, e.HealNote);
                        e.TravelNote = Cat(e.TollNote, e.TravelNote);
                        return true;
                    case EntryStep.Rest:
                        e.RestBefore = _state.Hp < 0 ? Cfg.PlayerMaxHp : _state.Hp;
                        _state.Rest(Cfg);
                        if (_state.Needs != null) ProbeLog.Line("[补给] 休整房补满：饱食 " + _state.Needs.Fed + "，水分 " + _state.Needs.Water);
                        return true;
                    case EntryStep.PassRoom:

                        PassNoBattleRoom();
                        return true;
                    case EntryStep.MarkDone:
                        n.Done = true;
                        if (n.Counts) _trip.RoomsDone++;
                        return true;
                    case EntryStep.NoteRest:
                        _note = Cat(Cat(Cat(Cat(e.CaptureNote, e.NeedsNote), e.TravelNote), e.RegainNote), _state.Hp - e.RestBefore > 0 ? Loc.T("nightrun.run.rested", _state.Hp - e.RestBefore) : Loc.T("nightrun.run.rested_full"));
                        if (_state.Needs != null) _note = Cat(_note, Loc.T("nightrun.run.rest_filled"));
                        ProbeLog.Line("[路线] 休整：血 " + e.RestBefore + " → " + _state.Hp);
                        return true;
                    case EntryStep.NoteAgain:
                        _note = Cat(Cat(e.CaptureNote, e.NeedsNote), e.TravelNote);
                        return true;
                    case EntryStep.MarkSeen:
                        n.Visited = true;
                        return true;
                    case EntryStep.NoteStop:
                        _note = Cat(Cat(Cat(e.CaptureNote, e.NeedsNote), e.TravelNote), e.RegainNote);
                        return true;
                    case EntryStep.Stop:
                    {
                        TripCtx c = MomentCtx(n, null, "进房");
                        _airDropped = 0;
                        TripMoments.Arrive.Run(c);
                        foreach (string key in c.Notes) _note = Cat(Loc.T(key), _note);
                        _note = Cat(_note, ((MapDeals)c.Host).Take());
                        if (c.Redraw) ShowRoute();
                        AfterMoment(c, e.V);
                        return true;
                    }
                    case EntryStep.Leave:
                        _rooms.Left(e.V);
                        return true;
                    case EntryStep.Route:
                        ShowRoute();
                        return true;
                    case EntryStep.Supplies:

                        RoomCapture.Supplies(e.V);
                        return true;
                    case EntryStep.Open:
                        Step("开对局");
                        OpenBattle(e.V, e);
                        return true;

                    case EntryStep.Guards:
                    {
                        AmbushState st = e.St;
                        if (_move.Amb != st || st.Battle != null || _battle != null)
                        {
#if !NR_RELEASE
                            e.Word = EntryRules.NotThisAmbush;
#endif
                            return false;
                        }
                        if (!Active || _route != st.Route)
                        {
                            ResetAmbush("进过道房时这一趟已经换了");
#if !NR_RELEASE
                            e.Word = EntryRules.TripChanged;
#endif
                            return false;
                        }
                        e.Site = _route.SiteId ?? LocationId;
                        return true;
                    }
                    case EntryStep.NewNode:
                    {
                        AmbushState st = e.St;
                        n = new RouteNode { Id = CorridorIdBase - _corridorSeq++, Layer = -1, Kind = RoomKind.Sneak, Danger = Corridors.Danger(st.Kind), Layout = st.Room.Layout };
                        e.N = n;
                        n.Zone = Corridors.SegZone(_route, st.A, st.B);
                        st.Node = n;
                        _route.CorridorVisits[Corridors.SegKey(st.A, st.B)] = new CorridorVisit { Kind = st.Kind, Room = st.Room, Node = n };
                        return true;
                    }
                    case EntryStep.PrizeBox:
                        PlanPrizeBox(n, e.St.Gate);
                        return true;
                    case EntryStep.AgainBoxes:

                        e.Rng = RouteNet.AmbushRng(_route);
                        ProbeLog.Line("[箱子] 过道房 #" + n.Id + " 再进：箱子照旧 " + (n.Boxes != null ? n.Boxes.Count : 0) + " 个，搜过的 " + (n.Memory != null ? n.Memory.SearchedContainers.Count : 0) + " 个");
                        return true;
                    case EntryStep.Boxes:
                    {
                        Rng rng = e.Rng = RouteNet.AmbushRng(_route);
                        Loots.Corridor(n, x =>
                        {
                            string[] t = _location != null ? _location.LootTables : null;
                            return t != null && t.Length > 0 ? t : GameBridge.LootTables;
                        }, rng);
                        if (n.Boxes != null) ProbeLog.Line("[箱子] 过道房 " + n.Boxes.Count + " 个箱子：" + string.Join("；", n.Boxes.ConvertAll(b => string.Join("、", b.ConvertAll(x => x.Id).ToArray())).ToArray()));
                        return true;
                    }
                    case EntryStep.CorrBig:

                        e.GroundNote = RoomGround.TakeBig(n);
                        return true;
                    case EntryStep.CorrCapture:
                        e.CaptureNote = Cat(e.GroundNote, RoomCapture.Close());
                        AskQueue.Drop("进房间");
                        return true;
                    case EntryStep.Visit:
                    {
                        AmbushState st = e.St;
                        e.V = _rooms.Enter(n, new CorridorLeg(st.A, st.B, st.Gate));
                        if (DataRec.Current != null) ProbeLog.Try("数据记录：进过道房", () => DataRec.RoomIn(DataRec.Obj(
                            "node", null, "corridor", st.Rec, "kind", "Corridor", "danger", n.Danger, "revisit", n.Memory != null, "before", DrState(_state))));
                        ProbeLog.Section("进过道房 " + st.Room.Def.Slug + "（" + st.Kind + "，" + st.Room.People + " 人）");
                        return true;
                    }
                    case EntryStep.OpenCorr:
                    {
                        AmbushState st = e.St;
                        Rng rng = e.Rng ?? RouteNet.AmbushRng(_route);
                        e.Title = Loc.T("nightrun.run.kind_corridor");

                        e.Tweak = x =>
                        {
                            x.Alarm = null;
                            x.AlarmExtra = 0;
                            x.SiteAlerted = false;
                            x.Core = false;
                            x.Boss = false;
                            x.Objective = RoomObjective.Sneak;
                            x.Corridor = true;
                            x.Ambush = st.Room.Ambush;
                            if (st.Gate >= 0) x.MercZone = MercZones.Gate;
                        };
                        e.SeedOf = () => rng.NextU64();
                        OpenBattle(e.V, e);
                        return true;
                    }
                    case EntryStep.NoteFight:
                        e.St.Battle = _battle;
                        if (_battle != null && BattleView.IsOpen) BattleView.LogLine(e.St.Text);
                        return true;
                    case EntryStep.Flush:
                        ProbeLog.Flush();
                        return true;
                    default:
                        throw new ArgumentOutOfRangeException("s", s, "进房的这一步游戏侧没人做");
                }
            }


            private static void OpenBattle(RoomVisit v, EntryRun e)
            {
                RoomBegin("开对局", v.Node, e.Again ? "做完了的" : "");
                Action<OpenStep> mark = null;
#if !NR_RELEASE
                mark = s => { string w = EntryRules.Name(s); if (w != null) RoomMark("开对局", w); };
#endif
                StepRun.Go(EntryRules.Open(e.F.Corridor).Steps, s => Do(s, v, e), (guard, act) => ProbeLog.Try(guard, act), mark);
            }


            private static bool Do(OpenStep s, RoomVisit v, EntryRun e)
            {
                RouteNode n = v.Node;
                switch (s)
                {
                    case OpenStep.Tools:

                        _state.Crowbar = HasCarried("crowbar"); _state.Wire = HasWire(); _state.WireCutter = HasCutter();
                        return true;
                    case OpenStep.Fabric:

                        _state.FabricPcts = GameBridge.FabricPcts(); _state.Fabrics = _state.FabricPcts.Length;
                        return true;
                    case OpenStep.Keys:
                        _state.Keys = GameBridge.CountKeyCards();
                        return true;
                    case OpenStep.Laser:
                        _state.LaserPen = GameBridge.HasLaserPen();
                        return true;
                    case OpenStep.Casings:
                        _carried.Book.SetCasings(GameBridge.CountCasings(), null);
                        return true;
                    case OpenStep.Grenades:
                        _state.Grenades25By = GameBridge.CountGrenades25By();
                        return true;
                    case OpenStep.Utility:
                        ReadUtility("进房间前");
                        return true;
                    case OpenStep.Zap:

                        GameBridge.RereadCells(_carried, CellRules.RoomIn);
                        return true;
                    case OpenStep.Guns:
                        ProbeLog.Try("登过枪的模组有没有关掉", GunRegistry.Refresh);
                        GameBridge.RefreshGuns(_carried, Cfg, null, "进房间");
                        return true;
                    case OpenStep.Setup:
                        WornGear.Load(_state);
                        e.Setup = SetupFor(_route, n, _state, e.Again, e.F.Corridor ? e.Tweak : null, false); FoeThinking.Allow(e.Setup);
                        return true;
                    case OpenStep.SendHome:
                        e.HomeNote = SendHome.Lay(n, e.Setup.SendHome);
                        return true;
                    case OpenStep.DevAlerted:
                        if (NightRunMod.Dev && DevSiteAlerted) { DevSiteAlerted = false; e.Setup.SiteAlerted = true; }
                        return true;
                    case OpenStep.Seed:

                        e.RoomSeed = e.SeedOf != null ? e.SeedOf() : !e.Again && n.Memory == null && _trip.ScoutSeed != null ? Scouting.RoomSeed(_trip.ScoutSeed.Value, n.Id) : _rng.NextU64();
                        if (NightRunMod.Dev && _devRoomSeed.HasValue) { e.RoomSeed = _devRoomSeed.Value; _devRoomSeed = null; }
                        return true;
                    case OpenStep.Foreign:
                        GameBridge.ReadyGuns(Cfg);
                        return true;
                    case OpenStep.Build:
                        Step("建对局");
                        _rooms.Fight(v, new Battle(e.Setup, Cfg, e.RoomSeed));
                        if (n.Cover != null) n.Cover.Fill(n, _battle);
                        return true;
                    case OpenStep.Mask:
                        Step("建好对局");
                        WornGear.Started(_battle);
                        return true;
                    case OpenStep.Built:
                        TripMoments.RoomBuilt.Run(MomentCtx(n, _battle, "开对局"));
                        return true;
                    case OpenStep.Prize:
                        SetupPrize(_battle, n, e.RoomSeed);
                        return true;
                    case OpenStep.DataStart:
                        if (n.Routed) ProbeLog.Line("[鼠王] #" + n.Id + " 鼠王倒下时算做完的房间：没有老鼠、没有鼠洞");
                        DataRecRecStart(e.Setup, e.RoomSeed);
                        return true;
                    case OpenStep.DevBuilt:
                        if (NightRunMod.Dev && DevAfterBattleBuilt != null) { Action<Battle> f = DevAfterBattleBuilt; DevAfterBattleBuilt = null; ProbeLog.Try("开发：建好战斗之后", () => f(_battle)); }
                        return true;
                    case OpenStep.LogLines:
                        LogRoomLines(n, e);
                        return true;
                    case OpenStep.CloseMap:
                        CloseWindow(RouteId);
                        return true;
                    case OpenStep.Hooks:
                        BattleView.Ambient = BattleView.SceneAmbient();

                        if (_battle.Dark) BattleView.Ambient = new Color(BattleView.Ambient.r * 0.75f, BattleView.Ambient.g * 0.75f, BattleView.Ambient.b * 0.75f, BattleView.Ambient.a);
                        BattleView.OnBartered = OnBartered;
                        BattleView.OnAirDrop = OnAirDrop;
                        _airDropped = 0;
                        BattleView.BeforePlay = PayPockets;
                        ProbeLog.Try("扣掉作者的函数用掉的物品", PayPockets);
                        BattleView.OnItemGiven = kind => GameBridge.ConsumeGiven(_carried, kind);
                        _battle.StealFilter = k => StealableNow((ItemKind)k);
                        BattleView.OnItemStolen = TakeStolen;
                        BattleView.OnLockOpened = LockOpened;
                        BattleView.OnCardSwiped = OnKeyCardSwiped;
                        BattleView.OnArmorFixed = GameBridge.ConsumeFabric;
                        BattleView.OnBattleEvent = SyncArmorTags;
                        BattleView.OnUnderLoaded = GameBridge.ConsumeGrenade25;
                        return true;
                    case OpenStep.View:
                        Step("开战斗画面");
                        BattleView.Open(_battle, _carried, (_location != null ? _location.Name : Loc.T("nightrun.run.place_default")) + " · " + (e.Title ?? KindName(n)), OnSearched, () => RoomExit.Run(v));
                        return true;
                    case OpenStep.Lines:
                        Step("战斗画面开好");
                        if (!string.IsNullOrEmpty(e.CaptureNote) && BattleView.IsOpen) BattleView.LogLine(e.CaptureNote);
                        if (e.TravelNote.Length > 0 && BattleView.IsOpen) BattleView.LogLine(e.TravelNote);
                        if (e.RegainNote.Length > 0 && BattleView.IsOpen) BattleView.LogLine(e.RegainNote);
                        if (e.HomeNote.Length > 0 && BattleView.IsOpen) BattleView.LogLine(e.HomeNote);
                        return true;
                    case OpenStep.Flush:
                        ProbeLog.Flush();
                        return true;
                    default:
                        throw new ArgumentOutOfRangeException("s", s, "开对局的这一步游戏侧没人做");
                }
            }


            private static void LogRoomLines(RouteNode n, EntryRun e)
            {
                RoomSetup setup = e.Setup;
                ulong roomSeed = e.RoomSeed;
                bool again = e.Again;
                ProbeLog.Line("[夜行] 敌人 " + (_battle.Units.Count - 1) + " 个，箱子 " + _battle.Containers.Count + " 个，任务 " + setup.Objective);

                ProbeLog.Try("记进房一行", () =>
                {
                    string slug = "?";
                    foreach (LayoutEntry le in LayoutCatalog.All()) if (le.Layout == (n.Layout.Origin ?? n.Layout)) { slug = le.Slug; break; }
                    ProbeLog.Line("[房间] #" + n.Id + " " + KindName(n) + " 种子 " + roomSeed + " 布局 " + slug + " 难度 " + _route.Difficulty
                        + " 挑战 " + (_route.Challenge.Count == 0 ? "无" : string.Join(",", _route.Challenge.ToArray())) + " 戒备 " + _alert + (again ? " 再进" : ""));
                    foreach (Unit u in _battle.Units) if (!u.IsAlly) ProbeLog.Line("[开局] " + _battle.EnemyLogLine(u));

                    Unit me = _battle.Hero;
                    ProbeLog.Line("[进房] 撬棍 " + _state.Crowbar + " 线缆 " + _state.Wire + " 剪线钳 " + _state.WireCutter + " 织物 " + _state.Fabrics + " 激光笔 " + _state.LaserPen
                        + " 弹壳 " + _state.Items[(int)ItemKind.Casing] + " 25毫米榴弹 " + string.Join("/", _state.Grenades25By)
                        + " 护甲 " + (_state.Worn != null ? _state.Worn.Length : 0) + " 件 耐久 " + SumDur(_state.Worn) + " 重量档 " + (me != null ? me.ArmorWeight.ToString() : "?"));
                });
                if (setup.Alarm != null)
                    ProbeLog.Line("[警报] 这间房的报警器在 " + setup.Alarm.Cell + "，" + (setup.Alarm.State == AlarmState.Cut ? "已剪断" : setup.Alarm.State == AlarmState.Rung ? "已触发" : "装着")
                        + "；" + (_state.WireCutter ? "带着剪线钳" : "没带剪线钳"));
                if (setup.AlarmExtra > 0)
                    ProbeLog.Line("[警报] 开局多摆 " + setup.AlarmExtra + " 人，摆下了 " + _battle.AlarmExtraPlaced + " 人" + (_battle.AlarmExtraPlaced < setup.AlarmExtra ? "（空地不够，少摆了）" : ""));
                if (setup.SiteAlerted) ProbeLog.Line("[警报] 这一趟警报响过：这里的人一开局就知道你来了");
                if (_route.Tonight != TonightKind.None)
                {
                    int guns = 0, unaware = 0;
                    foreach (Unit u in _battle.Units)
                    {
                        if (u.IsAlly) continue;
                        if (u.Gun != null) guns++;
                        if (!u.Pest && u.Mood == Mood.Unaware) unaware++;
                    }
                    ProbeLog.Line("[今晚] 这间房：" + _route.Tonight.Key + "，多摆 " + setup.TonightExtra + "，拿掉 " + _battle.TonightRemoved + "，加枪 " + _battle.TonightGunsAdded
                        + "，收枪 " + _battle.TonightGunsRemoved + "，停电 " + _battle.Dark + "，提防 " + (setup.Wary || setup.OnGuard) + "，交易 " + _battle.Barter + "，之后回来 " + _battle.ReturnersLeft
                        + "；敌人 " + (_battle.Units.Count - 1) + "，鼠洞里 " + _battle.RatsInHoles + "，拿枪的人 " + guns + "，没发现你的人 " + unaware);
                }
            }


            private static void PassNoBattleRoom()
            {
                if (_state.Needs != null)
                {
                    bool lucky = _state.Needs.LuckRooms > 0;
                    _state.Needs.LeaveRoom();
                    if (lucky && _state.Needs.LuckRooms == 0) _luckEnded = true;
                }
                _state.PassRoomIntake(Cfg);
            }
        }

#if !NR_RELEASE

        internal static object[] DevOpenArgs(object[] args)
        {
            var e = args != null && args.Length > 1 ? args[1] as EntryRun : null;
            if (e == null) return args ?? new object[0];
            return new object[] { args[0], e.Again, e.CaptureNote, e.TravelNote, e.RegainNote, e.Title, e.Tweak, e.SeedOf };
        }
#endif
    }
}
