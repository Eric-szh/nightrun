#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NightRun.Rules;

namespace NightRun
{

















    internal static partial class DevInspect
    {

        static partial void AddUseMenuSteps();
        static partial void AddDrinkRedSteps();
        static partial void AddCaptureRedSteps();

        public const string CueFile = "inspect_cue.txt";
        public const string IndexFile = "inspect_index.txt";

        public const string AckFile = "inspect_ack.txt";


        private const float Settle = 0.5f;
        private const float Hold = 0.9f;


        private const float FastSettle = 0.15f;
        private const float FastBurstMin = 0.5f;
        private const int MaxPreviews = 5;

        private sealed class Step
        {
            public string Slug;
            public string Name;
            public string Look;
            public bool Shot = true;
            public Func<bool> Stage;


            public int Frames;
            public int IntervalMs = 50;
            public Func<bool> Act;
            public Func<string> Check;
            public int LogTail;
            public float Pause;

            public bool NoOverlay;
            public string Tag;


            public bool NoPic;
            public Till Until;
        }

        private static readonly List<Step> _steps = new List<Step>();
        private static StringBuilder _index;
        private static int _at, _seq, _token;
        private static string _run = "";
        private static string _room = "";
        private static bool _running;
        private static readonly HashSet<Pos> _usedPicks = new HashSet<Pos>();
        private static string _why = "";
        private static string _note = "";

        private static string NoteText() { return _note != "" ? "　" + _note : ""; }

        public static bool Running { get { return _running; } }


        public static string CurrentSuite = "";


        public static bool Pending { get; private set; }




        public static void FromShop(string suite)
        {
            if (RunSession.Active) { Start(suite); return; }
            _pendingSuite = suite;
            Pending = true;
            RunSession.DevAfterArrive = () => { Pending = false; Start(suite); };
            if (suite == "leave" || suite.StartsWith("sleepsave")) ProbeLog.Try(suite + "：当作拉下了卷帘", LeaveShutter);
            if (suite == "leave-again") ProbeLog.Try(suite + "：当作加过外出次数、拾荒过一趟", LeaveShutterAgain);
            DevPanel.ForceTravel();
        }

        public static void Start(string suite)
        {
            if (_running) return;
            if (!RunSession.Active)
            {
                ProbeLog.Line("[巡检] 还没到夜行地点，开始不了");
                return;
            }
            _steps.Clear();
            CurrentSuite = suite;



            _wSpawned.Clear();
            GameBridge.DevGroundNewSuite();
            RunSession.DevBurstDefault(true);
            KeepAfterLeave = false;
            TargetBoard.DevResetSchedule();
            if (suite == "all" || suite == "ui") AddWindowSteps();
            if (suite == "exp") AddExpSteps();

            if (suite == "exp" || suite == "items") AddItemSteps();

            if (suite == "bandage") AddBandageSteps();

            if (suite == "exp" || suite == "spread") AddSpreadSteps();

            if (suite == "lag") AddLagSteps();
            if (suite == "lag1027") AddLag1027Steps();
            if (suite == "walkcost") AddWalkCostSteps();

            for (int qg = 1; qg <= 4; qg++) if (suite == "quotes" + qg) AddQuotesSteps(qg);

            if (suite == "twohand") AddTwoHandSteps();

            if (suite == "blade") AddBladeSteps();

            if (suite == "ghost") AddGhostSteps();

            if (suite == "knifemod") AddKnifeModSteps();

            if (suite == "slotsale") AddSlotSaleSteps();

            if (suite == "water") AddWaterSteps();

            if (suite == "food") AddFoodSteps();

            if (suite == "food") AddHarmSteps();
            if (suite == "food") AddFoodFxSteps();
            if (suite == "food") AddMixFxSteps();
            if (suite == "food") AddFoodFxUiSteps();
            if (suite == "food") AddUseMenuSteps();
            if (suite == "food") AddDrinkRedSteps();

            if (suite == "substances") AddSubstanceSteps();

            if (suite == "leave" || suite == "leave-again") AddLeaveSteps();

            if (suite == "wide") AddWideSteps();

            if (suite == "win-route") AddRouteWinSteps();

            if (suite == "routenet") AddRouteNetSteps();

            if (suite == "ambush") AddAmbushSteps();

            if (suite == "ambush-memory") AddAmbushMemorySteps();
            if (suite == "win-board") AddBoardWinSteps();
            if (suite == "win-summary") AddSummaryWinSteps();
            if (suite == "feel-ui") AddFeelUiSteps();
            if (suite == "win-texts") AddTextsSteps();

            if (suite == "peek") AddPeekSteps();

            if (suite == "mentor") AddMentorSteps();

            if (suite == "surgery") AddSurgerySteps();

            if (suite == "daze") AddDazeSteps();

            if (suite == "seller") AddSellerSteps();

            if (suite == "promo") AddPromoSteps();

            if (suite == "promo-win") AddPromoWinSteps();

            if (suite == "bagscale") AddBagScaleSteps();

            if (suite == "gearover") AddGearOverSteps();

            if (suite == "gearfold") AddGearFoldSteps();

            if (suite == "zerochew") AddZeroChewSteps();

            if (suite == "shelf") AddShelfSteps();
            if (suite == "shelf-skip") AddShelfSkipSteps();

            if (suite == "preset") AddPresetSteps();

            if (suite == "gearcase") AddGearCaseSteps();
            if (suite == "turretshop") AddTurretShopSteps();

            if (suite == "ratpack") AddRatPackSteps();
            if (suite == "ratpack-reload") AddRatPackReloadSteps();

            if (suite == "ratpack-trip") AddRatPackTripSteps();
            if (suite == "ratpack-trip-reload") AddRatPackTripReloadSteps();
            if (suite == "packbar") AddPackBarSteps();

            if (suite == "luck") AddLuckSteps();

            if (suite == "res") AddResSteps();

            if (suite == "learn") AddLearnSteps();

            if (suite == "balance") { AddBalanceSteps(); AddLoot375Steps(); }

            if (suite == "bal-items") { int from = _steps.Count; AddBalanceSteps(); for (int i = _steps.Count - 1; i >= from; i--) if (_steps[i].Slug != "bal-items") _steps.RemoveAt(i); AddLoot375Steps(); }

            if (suite == "armor") AddArmorSteps();

            if (suite == "engage") AddEngageSteps();

            if (suite == "skills") AddSkillSteps();

            if (suite == "snipe") AddSnipeSteps();

            if (suite == "dual") AddDualSteps();

            if (suite == "passive") AddPassiveSteps();

            if (suite == "builds") AddBuildsSteps();

            if (suite == "boxes") AddBoxSteps();

            if (suite == "gunpanel") AddGunPanelSteps();

            if (suite == "perf") AddPerfSteps();

            if (suite == "guns") AddGunsSteps();

            if (suite == "ammonames") AddAmmoNameSteps();

            if (suite == "firemode") AddFireModeSteps();

            if (suite == "sniper") AddSniperSteps();
            if (suite == "mgband") AddMgBandSteps();

            if (suite == "guns666") AddGuns666Steps();
            if (suite == "gunscrap") AddGunScrapSteps();

            if (suite == "tracer") AddTracerSuite();

            if (suite == "pourfly") AddPourFlySteps();

            if (suite == "foreigngun") AddForeignGunSteps();

            if (suite == "fixedmag") AddFixedMagSteps();

            if (suite == "keybinds") AddKeyBindSteps();

            if (suite == "tonight") AddTonightSteps();
            if (suite == "together" || suite == "together-back") AddTogetherSteps(suite == "together-back");

            if (suite == "homeload") AddHomeLoadSteps();

            if (suite == "player1126") AddPlayer1126Steps();

            if (suite == "give327") AddGive327Steps();

            if (suite == "depmag") AddDepMagSteps();

            if (suite == "refund361") AddRefund361Steps();

            if (suite == "ammo761") AddAmmo761Steps();
            if (suite == "ammo100") AddAmmo100Steps();
            if (suite == "safegun1004") AddSafeGun1004Steps();

            if (suite == "reload838") AddReload838Steps();

            if (suite == "ammo813") AddAmmo813Steps();

            if (suite == "upper883") AddUpper883Steps();

            if (suite == "gate876") AddGate876Steps();

            if (suite == "security930") AddSecurity930Steps();

            if (suite == "chase877") AddChase877Steps();

            if (suite == "upper882") AddUpper882Steps();

            if (suite == "upper957") AddUpper957Steps();

            if (suite == "site-rules") AddSiteRulesSteps();

            if (suite == "site-ext") AddSiteExtSteps();

            if (suite == "foe-ext") AddFoeExtSteps();
            if (suite == "foe-bad") AddFoeBadSteps();
            if (suite == "foe-command") AddFoeCommandSteps();
            if (suite == "downpose") AddDownPoseSteps();

            if (suite == "carddoor") AddCardDoorSteps();

            if (suite == "smoke936") AddSmoke936Steps();
            if (suite == "cheat") AddCheatSteps();

            if (suite == "migrate") AddMigrateSteps();

            if (suite == "gift1126") AddGiftSteps();

            if (suite == "bigroom") { AddZoomSteps(); AddPanSteps(); AddPanZoomFeedbackSteps(); AddZoomDragStep(); }

            if (suite == "devcmd") AddDevCmdSteps();

            if (suite == "steal") AddStealSteps();

            if (suite == "bagdock") AddBagDockSteps();

            if (suite == "care") AddCare326Steps();

            if (suite == "misfire") AddMisfireSteps();

            if (suite == "music") AddMusicSteps();

            if (suite == "challenge") AddChallengeSteps();

            if (suite == "trash") AddTrashSteps();

            if (suite == "toast") AddToastSteps();

            if (suite == "perks") AddPerkSteps();
            if (suite == "perks829") AddPerk829Steps();

            if (suite == "sleepsave") AddSleepSaveSteps(false);
            if (suite == "sleepsave-split") AddSleepSaveSteps(true);

            if (suite == "sleepsave-dead") AddSleepSaveSteps(false, true);

            if (suite == "sleepsave-noleave") AddSleepSaveSteps(false, false, true);

            if (suite == "raidsave") AddRaidSaveSteps();

            if (suite == "lightcount") AddLightCountSteps();

            if (suite == "cellin") AddCellInSteps();

            if (suite == "cellswap") AddCellSwapSteps();

            if (suite == "ammobox") AddAmmoBoxSteps();

            if (suite == "smokers") AddSmokersSteps();

            if (suite == "hand647") AddHand647Steps();

            if (suite == "wh239-setup" || suite == "wh239") AddWarehouseSteps(suite == "wh239-setup");

            if (suite == "knifex-setup" || suite == "knifex") AddKnifeForeignSteps(suite == "knifex-setup");

            if (suite == "knifecorp-setup" || suite == "knifecorp" || suite == "knifecorp-again") AddKnifeCorpSteps(suite);

            if (suite == "woundheal" || suite == "woundheal-reload") AddWoundHealSteps(suite == "woundheal-reload");

            if (suite == "dualwield") AddDualWieldSteps();

            if (suite == "notice") AddNoticeSteps();

            if (suite == "ratdash") AddRatDashSteps();

            if (suite == "devour") AddDevourSteps();

            if (suite == "ratking") AddRatKingSteps();

            if (suite == "denboss") AddDenBossSteps();

            if (suite == "ledger") AddLedgerSteps();

            if (suite == "cards") AddCardsSteps();

            if (suite == "gunband") AddGunBandSteps();

            if (suite == "shield") AddShieldSteps();

            if (suite == "biggun") AddBigGunSteps();

            if (suite == "gunname") AddGunNameSteps();

            if (suite == "shotreport") AddShotReportSteps();

            if (suite == "stealth") { AddStealthSteps(); AddZapBehindSteps(); }

            if (suite == "modthrow") AddModThrowSteps();
            if (suite == "modgun") AddModGunSteps();
            if (suite == "modthrow-save") AddModThrowSaveSteps();
            if (suite == "modthrow-reload") AddModThrowReloadSteps();

            if (suite == "traits") AddTraitsSteps();

            if (suite == "headcrowd") AddHeadCrowdSteps();

            if (suite == "shows") AddShowsSteps();

            if (suite == "enemytip") AddEnemyTipSteps();

            if (suite == "barrels") AddBarrelsSteps();

            if (suite == "playshow") AddPlayShowSteps();


            if (suite == "ally") { AddSupportSteps(); AddSquadSteps(); AddSelfActSteps(); }

            if (suite == "actgroup") AddActGroupSteps();
            if (suite == "barrows") AddBarRowsSteps();

            if (suite == "turret") AddTurretSteps();
            if (suite == "turret-trip") AddTurretTripSteps();

            if (suite == "allygear") AddAllyGearSteps();
            if (suite == "allygear-save" || suite == "allygear-reload") AddAllyGearSaveSteps(suite == "allygear-reload");

            if (suite == "grunts") AddGruntSteps();

            if (suite == "gruntplay") AddGruntPlaySteps();

            if (suite == "chains") AddChainsSteps();

            if (suite == "feel") AddFeelSteps();

            if (suite == "cartel") AddCartelSteps();

            if (suite == "cartelreport") AddCartelReportSteps();

            if (suite == "missingcell") AddMissingCellSteps();

            if (suite == "nogear") AddNoGearSteps();

            if (suite == "restsup") AddRestSupSteps();

            if (suite == "ground") AddGroundSteps();

            if (suite == "ground") AddGround158Steps();

            if (suite == "ground") AddGround222Steps();

            if (suite == "ground") AddGround443Steps();

            if (suite == "bandage159") AddBandage159Steps();

            if (suite == "homeband") AddHomeBandageSteps();

            if (suite == "downkeep") AddDownKeepSteps();

            if (suite == "ally152") AddAlly152Steps();

            if (suite == "autoend369") AddAutoEnd369Steps();

            if (suite == "intentkeep") AddIntentKeepSteps();

            if (suite == "witness") AddWitnessSteps();

            if (suite == "alarmrun") AddAlarmRunSteps();
            if (suite == "alarmhide") AddAlarmHideSteps();

            if (suite == "streak") AddStreakSteps();

            if (suite == "pity") AddPitySteps();

            if (suite == "partclick") AddPartClickSteps();

            if (suite == "repute-calm") AddRepute(false);
            if (suite == "repute-spot") AddRepute(true);
            if (suite == "witness-den") AddWitnessDenSteps();
            if (suite == "rep-cartel") AddRepCartelSteps();
            if (suite == "rep-perfect") AddRepPerfectSteps();

            if (suite == "calm" || suite == "calm-reload") AddCalmSteps(suite == "calm-reload");
            if (suite == "crate" || suite == "crate-reload") AddCrateSteps(suite == "crate-reload");
            if (suite == "crate-night" || suite == "crate-night-down") AddCrateNightSteps(suite == "crate-night-down");

            if (suite.StartsWith("newgame-") && suite != "newgame-sched") AddNewGameSteps(suite);

            if (suite.StartsWith("sched-") || suite == "newgame-sched") AddScheduleSteps(suite);
            if (suite == "menlu") AddMenluSteps();
            if (suite == "rep-mask") AddRepMaskSteps();
            if (suite == "rep-voucher") AddVoucherSteps();

            if (suite == "repair") AddRepairSteps();

            if (suite == "drag450") AddDrag450Steps();

            if (suite == "returnbag") AddReturnBagSteps();

            if (suite.StartsWith("fate")) AddFateSteps(suite);
            if (suite.StartsWith("endsteps")) AddFateSteps(suite);

            if (suite.StartsWith("roomsteps")) AddRoomSteps(suite);

            if (suite == "lootplan") AddLootPlanSteps();

            if (suite == "places") AddPlacesSteps(false);
            if (suite == "placeslight") AddPlacesSteps(true);
            if (suite == "placesmore") AddPlacesMoreSteps();
            if (suite == "book") AddBookSteps();

            if (suite == "book") AddCaptureRedSteps();
            if (suite == "book2") AddBook2Steps();

            if (suite == "boxfit") AddBoxFitSteps();

            if (suite == "gifts") AddFestivalGiftSteps();

            if (suite == "deftable") AddDefTableSteps();

            if (suite == "slotshelf") AddSlotShelfSteps();

            if (suite == "pocketjug") AddPocketJugSteps(false);
            if (suite == "pocketjugfull") AddPocketJugSteps(true);

            if (suite == "lining236") AddLining236Steps();

            if (suite == "hit594") AddHit594Steps();

            if (suite == "remains" || suite == "remains-reload") AddRemainsSteps(suite == "remains-reload");


            if (suite == "brokenart" || suite == "brokenart-reload") AddBrokenArtSteps(suite == "brokenart-reload");

            if (suite == "gearcase-save" || suite == "gearcase-reload") AddGearCaseSaveSteps(suite == "gearcase-reload");
            if (suite == "turret-save" || suite == "turret-reload") AddTurretSaveSteps(suite == "turret-reload");
            if (suite == "orekeep" || suite == "orekeep-reload") AddOreKeepSteps(suite == "orekeep-reload");

            if (suite == "oldtags" || suite == "oldtags-reload" || suite == "oldtags-again") AddOldTagsSteps(suite);

            if (suite == "gunload" || suite == "gunload-reload") AddGunLoadSteps(suite == "gunload-reload");

            if (suite == "gate") { AddScheduleRowSteps(); AddGateSteps(); }

            if (suite == "prize") AddPrizeSteps();

            if (suite == "jamrel") AddJamRelSteps();

            if (suite == "chalgate") AddChalGateSteps();

            if (suite == "difficulty") AddDifficultySteps();

            if (suite == "datafile") AddDataFileSteps();

            if (suite == "datarec") AddDataRecSteps();

            if (suite == "noap") AddNoApSteps();


            if (suite == "all" || suite == "scav" || suite == "rat" || suite == "den")
            foreach (LayoutEntry e in LayoutCatalog.All())
            {

                if (suite == "scav" && e.Site != LayoutCatalog.ScavSite) continue;
                if (suite == "rat" && e.Site != LayoutCatalog.RatSite) continue;
                if (suite == "den" && e.Site != LayoutCatalog.DenSite) continue;
                LayoutEntry room = e;
                _steps.Add(new Step
                {
                    Slug = e.Slug, Name = "进房间：" + e.Name, Shot = false,
                    Stage = () => EnterRoom(room)
                });
            }


            foreach (Step st in _steps)
                if (!st.Shot && st.Check != null && st.Frames <= 0) { st.Shot = true; st.NoPic = true; }
            _run = DateTime.Now.ToString("HHmmss");
            _at = 0;
            _seq = 0;
            _token++;
            _running = true;
            BattleView.IgnoreMouse = true;
            _index = new StringBuilder();
            _index.AppendLine("界面巡检 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "，一组：" + suite);
            _index.AppendLine("每一行：序号  文件名  摆的是什么  →  要看什么");
            _index.AppendLine();
            ProbeLog.Section("界面巡检开始（" + suite + "），批次 " + _run + "，" + _steps.Count + " 间房");
            Cue("begin", suite);
            ProbeLog.Flush();
            int token = _token;
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => Next(token));
        }

        public static void Stop(string why)
        {
            if (!_running) return;
            _running = false;
            _token++;
            BattleView.IgnoreMouse = false;
            RunSession.DevBurstDefault(false);
            DevEndSwitchesOff();

            WriteIndex();
            Cue("end", why);
            ProbeLog.Line("[巡检] 结束：" + why + "，截了 " + _seq + " 张");
            ProbeLog.Flush();
            DevAutoTest.Finished(why);
        }


        private static void DevEndSwitchesOff()
        {
            HomeReturn.DevRefuse.Clear();
            HomeReturn.DevThrowAt = null;
            FtQuick(false);
            RunSession.DevEndTraceOff();
            EsDroppedItem = null;
            MtUnregister();
            SqUnregister();
            ModRegistry.Remove(EsKeepSource);
            DevTaker.Off();
            ScRealOff();
            if (_esRemainsKey >= 0) { RmSetKey(_esRemainsKey); _esRemainsKey = -1; RunSession.DevRemains = false; }
        }


        public static void Abort(string why)
        {
            if (!_running) return;
            _running = false;
            _token++;
            BattleView.IgnoreMouse = false;
            RunSession.DevBurstDefault(false);
            DevEndSwitchesOff();
            if (_index != null) _index.AppendLine("（停在这里：" + why + "）");
            WriteIndex();
            Cue("end", "abort");
            ProbeLog.Line("[巡检] 中途停下：" + why + "，截了 " + _seq + " 张");
            ProbeLog.Flush();
        }

        private static void Next(int token)
        {
            if (token != _token || !_running) return;
            SceneIfPrevFailed();
            if (_at >= _steps.Count)
            {
                Stop("done");
                return;
            }
            Step s = _steps[_at];


            float limit = _room == "tonight" || _room == "challenge" ? 240f : DevAutoTest.StepLimit;
            DevAutoTest.Step(DevAutoTest.PreSteps + _at + 1, DevAutoTest.PreSteps + _steps.Count, s.Name, limit, tag: s.Tag);
            DevAutoTest.Doing("摆画面");
            AutoTestOverlay.Visible(!s.NoOverlay);
            bool ok = false;
            _why = "";
            _note = "";
            GameBridge.DevGroundNewStep();
            ProbeLog.Try("巡检：" + s.Name, () => ok = s.Stage());
            string noRoom = GameBridge.DevTakeGroundFail();
            if (noRoom != null) { ok = false; _why = noRoom; }
            if (!ok)
            {

                ProbeLog.Line("[巡检] 跳过：" + s.Name + (_why != "" ? "。原因：" + _why : ""));
                if (s.Shot) _index.AppendLine("（跳过）" + _room + "_" + s.Slug + "  " + s.Name + (_why != "" ? "。原因：" + _why : ""));
                if (!_why.Contains("（预期内）")) WriteScene(s.Name, s.Shot);
                _at++;
                _stepMark = _index.Length;
                ModHelper.Delay(NightRunMod.Id, 0.05f, () => Next(token));
                return;
            }
            WaitMark();
            if (s.Until != null && (s.Shot || s.Frames > 0)) ProbeLog.Line("!! [巡检] 核对：不对：" + s.Slug + " 要截图又写了 Until，只有不截图的步骤认");
            if (!s.Shot)
            {
                _at++;
                Settled(token, s.Pause, () => WaitTill(token, s, () => Next(token)));
                return;
            }
            if (s.Frames > 0)
            {
                Settled(token, 0f, () => Burst(token, s));
                return;
            }
            if (s.NoPic || DevAutoTest.Fast)
            {


                Settled(token, s.Pause, () =>
                {
                    if (token != _token || !_running) return;
                    ProbeLog.Try("巡检：动作播完", BattleView.DevSettle);
                    _index.AppendLine("（不截图）  " + _room + "_" + s.Slug + "  " + s.Name + "  →  只靠下面的自动核对（原来要看：" + s.Look + "）");
                    ProbeLog.Line("[巡检] 不截图 " + s.Name);
                    Note(s);
                    DevAutoTest.Doing("核对（不截图）" + NoteText());
                    _at++;
                    Next(token);
                });
                return;
            }

            ModHelper.Delay(NightRunMod.Id, Settle + Math.Max(0f, s.Pause), () =>
            {
                if (token != _token || !_running) return;
                ProbeLog.Try("巡检：动作播完", BattleView.DevSettle);
                _seq++;
                string file = _seq.ToString("000") + "_" + _room + "_" + s.Slug;
                _index.AppendLine(_seq.ToString("000") + "  " + file + ".png  " + s.Name + "  →  " + s.Look);
                ProbeLog.Line("[巡检] #" + _seq + " " + s.Name);
                Note(s);
                DevAutoTest.Doing("截图" + NoteText());
                Cue("shot", file);
                ModHelper.Delay(NightRunMod.Id, Hold, () =>
                {
                    _at++;
                    Next(token);
                });
            });
        }


        private static void Settled(int token, float extra, Action then)
        {
            if (DevAutoTest.Fast)
            {
                WaitPlayed(token, FastSettle, Settle, () =>
                {
                    if (extra > 0f) ModHelper.Delay(NightRunMod.Id, extra, then);
                    else then();
                });
                return;
            }
            ModHelper.Delay(NightRunMod.Id, Settle + extra, then);
        }


        private static void WaitPlayed(int token, float min, float max, Action then)
        {
            ModHelper.Delay(NightRunMod.Id, min, () =>
            {
                if (token != _token || !_running) return;
                if (BattleView.DevPlaying && !BattleView.DevThinking && min < max) { WaitPlayed(token, 0.05f, max - min + 0.05f, then); return; }
                then();
            });
        }


        private static void FastBurst(int token, Step s)
        {
            _index.AppendLine("（不截图，原是连拍）  " + _room + "_" + s.Slug + "  " + s.Name + "  →  只靠下面的自动核对（原来要看：" + s.Look + "）");
            ProbeLog.Line("[巡检] 不连拍 " + s.Name);
            bool ok = false;
            _why = "";
            DevAutoTest.Doing("做动作");
            ProbeLog.Try("巡检：连拍的动作 " + s.Name, () => ok = s.Act == null || s.Act());
            ProbeLog.Line("[巡检] 不连拍的动作" + (ok ? "已做" : "做不了") + (_why != "" ? "：" + _why : ""));
            if (!ok) _index.AppendLine("    （动作做不了" + (_why != "" ? "：" + _why : "") + "）");
            float most = s.Frames * s.IntervalMs / 1000f + 0.5f;
            DevAutoTest.Doing("等动画（快跑）" + NoteText());

            float least = Math.Max(s.Pause, Math.Min(FastBurstMin, most));
            WaitPlayed(token, least, Math.Max(most, least + 2f), () =>
            {
                DevAutoTest.Doing("核对");
                ProbeLog.Try("巡检：动作播完", BattleView.DevSettle);
                Note(s);
                _at++;
                Next(token);
            });
        }





        private static void Burst(int token, Step s)
        {
            if (token != _token || !_running) return;
            ProbeLog.Try("巡检：动作播完", BattleView.DevSettle);
            if (DevAutoTest.Fast) { FastBurst(token, s); return; }
            _seq++;
            int seq = _seq;
            string file = seq.ToString("000") + "_" + _room + "_" + s.Slug;
            _index.AppendLine(seq.ToString("000") + "  " + file + "_fNN_*ms.png（连拍 " + s.Frames + " 张，每 " + s.IntervalMs + " 毫秒）  " + s.Name + "  →  " + s.Look);
            ProbeLog.Line("[巡检] #" + seq + " 连拍 " + s.Name);
            DevAutoTest.Doing("等脚本回话，准备连拍");
            Cue("burst", file, s.Frames + "|" + s.IntervalMs);
            ProbeLog.Flush();
            WaitAck(token, _run + "|" + seq, 0, () =>
            {
                bool ok = false;
                _why = "";
                DevAutoTest.Doing("做动作");
                ProbeLog.Try("巡检：连拍的动作 " + s.Name, () => ok = s.Act == null || s.Act());
                ProbeLog.Line("[巡检] 连拍 #" + seq + " 动作" + (ok ? "已做" : "做不了") + (_why != "" ? "：" + _why : "")
                    + "，游戏时钟 " + UnityEngine.Time.realtimeSinceStartup.ToString("0.000"));
                if (!ok) _index.AppendLine("    （动作做不了" + (_why != "" ? "：" + _why : "") + "）");
                float wait = s.Frames * s.IntervalMs / 1000f + 0.5f;
                DevAutoTest.Doing("连拍中，等动画 " + wait.ToString("0.0") + " 秒" + NoteText());
                ModHelper.Delay(NightRunMod.Id, wait, () =>
                {
                    if (token != _token || !_running) return;
                    DevAutoTest.Doing("核对");
                    ProbeLog.Try("巡检：动作播完", BattleView.DevSettle);
                    Note(s);
                    ProbeLog.Flush();
                    _at++;
                    Next(token);
                });
            });
        }


        private static void WaitAck(int token, string want, int tries, Action then)
        {
            if (token != _token || !_running) return;
            string got = null;
            try
            {
                if (ModHelper.ModDataFileExists(NightRunMod.Id, AckFile)) got = ModHelper.ReadModDataFileText(NightRunMod.Id, AckFile);
            }
            catch (Exception) { }
            if (got != null && got.Trim() == want)
            {
                ProbeLog.Line("[巡检] 脚本回话 " + want + "，等了 " + tries + " 下");
                then();
                return;
            }
            if (tries >= 160)
            {
                ProbeLog.Line("[巡检] 5 秒没等到脚本回话（" + want + "），照做");
                then();
                return;
            }
            ModHelper.Delay(NightRunMod.Id, 0.03f, () => WaitAck(token, want, tries + 1, then));
        }


        private static void Note(Step s)
        {
            if (s.Check != null)
            {
                string r = null;
                ProbeLog.Try("巡检：核对 " + s.Name, () => r = s.Check());
                string noRoom = GameBridge.DevTakeGroundFail();
                if (noRoom != null) r = "不对：" + noRoom + "；" + r;
                if (!string.IsNullOrEmpty(r))
                {
                    _index.AppendLine("    自动核对：" + r);
                    ProbeLog.Line("[巡检] 核对：" + r);
                }
            }
            if (s.LogTail > 0)
                foreach (string line in BattleView.DevLogTail(s.LogTail)) _index.AppendLine("    记录：" + line);
        }

        private static void Cue(string status, string name, string extra = null)
        {
            try
            {
                ModHelper.WriteModDataFileText(NightRunMod.Id, CueFile, _run + "|" + _seq + "|" + status + "|" + name + (extra != null ? "|" + extra : ""));
            }
            catch (Exception e)
            {
                ProbeLog.Line("!! [巡检] 写记号失败: " + e.GetType().Name + ": " + e.Message);
            }
        }

        private static void WriteIndex()
        {
            if (_index == null) return;
            ProbeLog.WriteSideFile(IndexFile, _index.ToString());
        }



        private static void AddWindowSteps()
        {
            _steps.Add(new Step
            {
                Slug = "board", Name = "目标板",
                Look = "中间的地点大图是新导出的 888×504（补色色板）：营火、人、杯子认得出，颜色有橙有青，不发花、不掉行；三个地点切换看得到各自的图",
                Stage = () => { _room = "win"; return RunSession.DevStage("board", 0); }
            });
            _steps.Add(new Step
            {
                Slug = "route", Name = "路线图",
                Look = "战斗画面配色：左边状态栏地点图（原大小）、生命、两只手、投保，右边路线栏完整；窗口外右边那一栏（和战斗右栏同一个位置）三根条在原版面板下面、小块、记录",
                Stage = () => RunSession.DevStage("route", 0)
            });
            _steps.Add(new Step
            {
                Slug = "rubble", Name = "塌方面板（换掉路线那一栏）",
                Look = "路线那一栏换成'塌方'：说明、几率、一排按钮（战斗画面的按钮样子）；底板没有变高、没压住装备窗口",
                Stage = () => RunSession.DevStage("rubble", 0)
            });

            _steps.Add(new Step
            {
                Slug = "summary", Name = "结算窗口，撤离",
                Look = "深紫灰标题栏（外圈青框）'撤离'、深蓝紫底；左边'结果'一块（地点图、完成房间、剩余生命、赃物一行一条），右边'伤势''声望''枪械保养'各一块、'返回店铺'在右边最下面；"
                     + "底边贴着地面窗口顶边、没有一道背景，右边和地面窗口右边对齐；数是摆出来的（2 间房、3 件、伤势 +2、下层区 -4）",
                Stage = () => RunSession.DevStage("summary", 0)
            });
            _steps.Add(new Step
            {
                Slug = "summary-down", Name = "结算窗口，倒下",
                Look = "标题栏'倒下'；'结果'里搜到的物品'3 件，已全部丢失'、保险'未投保'、携带的物品'2 件，已丢失'（红）",
                Stage = () => RunSession.DevStage("summary_down", 0)
            });
            _steps.Add(new Step
            {
                Slug = "summary-den", Name = "结算窗口，贼窝撤离（摆出来的赏金）",
                Look = "左边是贼窝的地点图；'声望'一块里多一行'治安部赏金 … +N信用点'（2 名合计，过开局特质）和一行小字'协助抓捕小偷 2 名，每名 K信用点。'；窗口没有变得比上一张高很多、没出屏幕。数是摆出来的，不入账",
                Stage = () => RunSession.DevStage("summary", 1)
            });
        }



        private static bool EnterRoom(LayoutEntry e)
        {
            BattleView.DevReset();
            if (!RunSession.DevJump(e, true)) return false;
            _room = e.Slug;
            Battle b = RunSession.Current;
            if (b == null) return false;
            _usedPicks.Clear();

            _entryOf = b;
            _entry = b.Player.Pos;
            _index.AppendLine("—— " + e.Name + " ——");

            _steps.InsertRange(_at + 1, Tour(b, e));
            return true;
        }

        private static List<Step> Tour(Battle b, LayoutEntry e)
        {
            var list = new List<Step>();
            bool rats = e.Site == LayoutCatalog.RatSite;

            list.Add(new Step
            {
                Slug = "overview", Name = "全景，什么都没选",
                Look = "整张图放得下、看得清；墙、掩体、门、箱子、入口、出口画得出来；顶栏的字没有挤在一起；"
                     + "墙往上抬压在地面上的那一截是半透明的，压在门上的是实心的；拾荒客只画黄底视野，没有橙色箭头和橙点；"
                     + "没发现你的拾荒客头顶是这回合要干什么（靴子=要走、箭头=要转向、眼睛=张望），脚下有黄色小箭头标朝向；"
                     + "移动范围里圈是实线、外圈是淡虚线",
                Stage = () => { BattleView.DevReset(); return true; }
            });



            int ratCount = 0;
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down) continue;
                if (u.Pest && ++ratCount > 3) continue;
                Unit who = u;
                list.Add(new Step
                {
                    Slug = "hover-u" + u.Id, Name = "指着 " + Who(u) + u.Id,
                    Look = u.Pest
                        ? "这只老鼠的攻击预告（红格、箭头）和说明框；说明框没盖住它本身和它的箭头"
                        : "说明框的内容；只画他一个人的视野（黄底）和接下来的视野（橙线），巡逻的有橙色箭头；说明框没盖住他本人、头顶图标和箭头",
                    Stage = () => { BattleView.DevReset(); BattleView.DevHover(who.Pos.X, who.Pos.Y); return true; }
                });
            }


            foreach (Container c in b.Containers)
            {
                Container box = c;
                list.Add(new Step
                {
                    Slug = "hover-c" + c.Id, Name = "指着箱子 " + c.Id + (c.Marked ? "（目标）" : ""),

                    Look = b.Private ? "箱子的说明里有一句'私人物品：取走即为盗窃'（白字）；有人正看着你时再多一句红字" : "箱子的说明；公共区域不该写盗窃",
                    Stage = () => { BattleView.DevReset(); BattleView.DevHover(box.Pos.X, box.Pos.Y); return true; }
                });
            }


            foreach (Door d in b.Doors)
            {
                Door door = d;
                list.Add(new Step
                {
                    Slug = "hover-d" + d.Id, Name = "指着门 " + d.Id + (d.Locked ? "（锁着）" : ""),
                    Look = d.Locked ? "锁着的门的方块和说明（要线缆或撬棍）" : "门的说明",
                    Stage = () => { BattleView.DevReset(); BattleView.DevHover(door.Pos.X, door.Pos.Y); return true; }
                });
                if (!d.Locked) continue;
                list.Add(new Step
                {
                    Slug = "lock-menu-d" + d.Id, Name = "点锁着的门，带着线缆和撬棍",
                    Look = "撬锁的小菜单：线缆、撬棍、取消三项；菜单有没有被说明框或别的东西压住",
                    Stage = () =>
                    {
                        BattleView.DevReset();
                        b.HasWire = true; b.HasCrowbar = true;
                        BattleView.DevClick(door.Pos.X, door.Pos.Y, false);
                        return true;
                    }
                });
                list.Add(new Step
                {
                    Slug = "lock-notool-d" + d.Id, Name = "点锁着的门，什么工具都没带",
                    Look = "地图下面那行提示：已上锁，需要线缆或撬棍；不该弹菜单",
                    Stage = () =>
                    {
                        BattleView.DevReset();
                        b.HasWire = false; b.HasCrowbar = false;
                        BattleView.DevClick(door.Pos.X, door.Pos.Y, false);
                        return true;
                    }
                });
            }


            var near = new List<KeyValuePair<string, Pos>>();
            foreach (Container c in b.Containers) near.Add(new KeyValuePair<string, Pos>("箱子" + c.Id, c.Pos));
            foreach (Door d in b.Doors) near.Add(new KeyValuePair<string, Pos>("门" + d.Id, d.Pos));
            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) near.Add(new KeyValuePair<string, Pos>(Who(u) + u.Id, u.Pos));
            int previews = 0;
            foreach (KeyValuePair<string, Pos> kv in near)
            {
                if (previews >= MaxPreviews) break;
                previews++;
                string what = kv.Key;
                Pos at = kv.Value;
                list.Add(new Step
                {
                    Slug = "preview-" + previews, Name = "在" + what + "旁边选落点",
                    Look = "落点预览的说明框有没有盖住" + what + "、别人的头顶图标和箭头；落点那一格看得清",
                    Stage = () => PreviewNear(b, at)
                });

                Unit u = b.UnitAt(at);
                if (u != null && !u.IsAlly)
                {
                    Unit who = u;
                    list.Add(new Step
                    {
                        Slug = "preview-" + previews + "-hover", Name = "落点选着，再指着" + what,
                        Look = "显示的是不是" + what + "的说明（不是上一个的）；两个框有没有叠在一起",
                        Stage = () => { BattleView.DevHover(who.Pos.X, who.Pos.Y); return true; }
                    });
                }
            }



            Unit watcher = null;
            foreach (Unit u in b.Units)
                if (!u.IsAlly && !u.Down && !u.Pest && u.Mood == Mood.Unaware) { watcher = u; break; }
            if (watcher != null)
            {
                Unit w = watcher;
                list.Add(new Step
                {
                    Slug = "vision-near", Name = "挨着" + Who(w) + w.Id + "选落点",
                    Look = "这一片只有黄底视野和青蓝、金黄两圈移动范围线；没有橙色箭头和橙点",
                    Stage = () => PreviewNear(b, w.Pos)
                });
                list.Add(new Step
                {
                    Slug = "vision-hover", Name = "指着" + Who(w) + w.Id,
                    Look = "他的黄底涂得比别人深，别人的黄底照常在；他下回合走到哪有橙色箭头（站岗的没有），他那时看得到的格子有橙点；别人的箭头和橙点不画",
                    Stage = () => { BattleView.DevReset(); BattleView.DevHover(w.Pos.X, w.Pos.Y); return true; }
                });
                list.Add(new Step
                {
                    Slug = "vision-all", Name = "按了预告",
                    Look = "所有还没发现你的人的橙色箭头和橙点都画出来",
                    Stage = () => { BattleView.DevReset(); BattleView.DevShowAllIntents(true); return true; }
                });
            }


            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down) continue;
                Unit who = u;
                list.Add(new Step
                {
                    Slug = "click-u" + u.Id, Name = u.Pest ? "选中老鼠 " + u.Id + " 为目标" : "点 " + Who(u) + u.Id,
                    Look = u.Pest ? "命中牌子和说明框有没有互相压；近战时有没有盖住自己的头" : "给予、攻击、取消的小菜单；菜单有没有压在说明框上，或被它压住",
                    Stage = () => { BattleView.DevReset(); BattleView.DevClick(who.Pos.X, who.Pos.Y, false); return true; }
                });
                break;
            }

            if (rats)
            {

                for (int r = 1; r <= 2; r++)
                {
                    int round = r;
                    list.Add(new Step
                    {
                        Slug = "endturn" + r, Name = "结束回合（第 " + r + " 次）", Shot = false,
                        Stage = () => EndTurn(b)
                    });
                    list.Add(new Step
                    {
                        Slug = "intents" + r, Name = "结束 " + round + " 回合后，显示全部预告",
                        Look = "每只老鼠的预告都画出来；冲锋的箭头、追击的折线分得清；说明框（若有）没挡住冲锋线",
                        Stage = () => { BattleView.DevReset(); BattleView.DevShowAllIntents(true); return true; }
                    });
                    list.Add(new Step
                    {
                        Slug = "hover-first" + r, Name = "结束 " + round + " 回合后，指着离你最近的老鼠",
                        Look = "它的预告和说明框；斜角挨着时的近战预告",
                        Stage = () => HoverNearestPest(b)
                    });
                }
            }


            foreach (Door d in b.Doors)
            {
                if (!d.Locked) continue;
                Door door = d;
                list.Add(new Step
                {
                    Slug = "wire-fail", Name = "站到锁着的门旁边，用线缆撬，直到失败一次",
                    Look = "记录里写的撬锁失败；门还是锁着的样子；行动点扣了",
                    Stage = () => WireUntil(b, door, false)
                });
                list.Add(new Step
                {
                    Slug = "wire-open", Name = "接着用线缆，直到撬开",
                    Look = "记录里写的撬开；门变成开着的样子",
                    Stage = () => WireUntil(b, door, true)
                });
                list.Add(new Step
                {
                    Slug = "crowbar", Name = "把门重新锁上，用撬棍撬",
                    Look = "记录里写的撬开和声音；有人听见的话他的状态变了",
                    Stage = () => Crowbar(b, door)
                });
                break;
            }


            if (b.Private)
            {


                list.Add(new Step
                {
                    Slug = "body", Name = "让一个拾荒客倒地流血",
                    Look = "人看得清；头顶血滴旁边写着还剩几回合；身上没有字和红条",
                    Stage = () =>
                    {
                        foreach (Unit u in b.Units)
                        {
                            if (u.IsAlly || u.Pest || u.Down) continue;
                            u.Down = true; u.Body = BodyState.Bleeding; u.BleedOutLeft = 3;
                            BattleView.DevReset();
                            return true;
                        }
                        _why = "没有能倒地的人";
                        return false;
                    }
                });
                list.Add(new Step
                {
                    Slug = "steal-unseen", Name = "站到没人看得见的箱子旁边翻它",
                    Look = "记录里没有翻脸；没人的状态变成敌对",
                    Stage = () => Steal(b, false)
                });
                list.Add(new Step
                {
                    Slug = "steal-seen", Name = "站到有人看得见的箱子旁边翻它",
                    Look = "看见的人翻脸，记录里写了当场被看见（若日志里写了'把某人挪到'，那个人是巡检挪过去的）",
                    Stage = () => Steal(b, true)
                });
            }

            if (e.Site == LayoutCatalog.DenSite) AddGunSteps(list, b);
            return list;
        }



        private static string Who(Unit u)
        {
            return u.Pest ? "老鼠" : u.Def.IsThief ? "小偷" : "拾荒客";
        }








        private static void AddGunSteps(List<Step> list, Battle b)
        {
            Unit g = null;
            foreach (Unit u in b.Units)
                if (!u.IsAlly && !u.Down && u.Gun != null && u.Gun.Weapon != null) { g = u; break; }
            if (g == null) return;
            Unit gun = g;
            string who = Who(g) + g.Id;
            list.Add(new Step
            {
                Slug = "gun-unaware", Name = "指着拿枪的" + who + "（还没发现你）",
                Look = "人是借拾荒客的图、偏红（拿刀棍的偏紫）；说明框第一行写'小偷N'，下面有'持有：“巢火”紧凑型手枪'或'“铁铸10”手枪'、'弹匣 x/y　备弹 1　卡壳率 z%'；没有英文",
                Stage = () => { BattleView.DevReset(); BattleView.DevHover(gun.Pos.X, gun.Pos.Y); return true; }
            });
            list.Add(new Step
            {
                Slug = "gun-fire", Name = "让" + who + "翻脸，站在空地上被他看见，指着他",
                Look = "他头顶是准心图标；从他到你一条红色实线，线中间小牌子写命中率；你脚下一圈红框；说明框写'射击：……'，下面红字'向你射击：命中 N%，伤害 M'，再下面灰字'按你当前的位置：枪 …'及每一项",
                Stage = () => GunStage(b, gun, "open", false)
            });
            list.Add(new Step
            {
                Slug = "gun-cover", Name = "站到半掩体后面（掩体在你和" + who + "之间），指着他",
                Look = "命中率比上一张低；说明框那一行多'你的掩体 -25'",
                Stage = () => GunStage(b, gun, "cover", false)
            });
            list.Add(new Step
            {
                Slug = "gun-wall", Name = who + "亮了射击之后，你躲到墙后，指着他",
                Look = "线是淡的虚线，只画到挡住的那一格，那里写'视线受阻'；说明框写绿字'向你射击：视线受阻，无法射击'，下面灰字'按你当前的位置'",
                Stage = () => GunStage(b, gun, "wall", false)
            });
            list.Add(new Step
            {
                Slug = "gun-reposition", Name = "回合开始时他看不见你（寻找射界），指着他",
                Look = "他头顶是靴子加准心两个图标；从他一条虚线到落脚格、那一格描框；从落脚格到你一条线写命中率（或画到挡住处写视线受阻）；落脚格没有涂红",
                Stage = () => GunStage(b, gun, "wall", true)
            });
            list.Add(new Step
            {
                Slug = "gun-preview", Name = "他亮着射击，在他看得见的一格选落点",
                Look = "落点预览多两行：'将受到射击：小偷N  x%'（红），'掩体：挡住…'（绿）或'掩体：无法遮挡射击'（灰）；说明框没盖住他和落点",
                Stage = () => GunPreview(b, gun)
            });
            list.Add(new Step
            {
                Slug = "gun-reload", Name = "弹匣打空，他亮换弹，指着他",
                Look = "头顶是换弹图标；说明框写'弹匣 0/…'和'换弹：本回合只换弹，不移动、不攻击'；没有瞄准线",
                Stage = () => GunStage(b, gun, "reload", false)
            });
            list.Add(new Step
            {
                Slug = "gun-jam", Name = "他的枪卡壳，他亮排除卡壳，指着他",
                Look = "头顶是换弹图标右边一个'!'；说明框写'已卡壳'和'排除卡壳：……'；没有瞄准线",
                Stage = () => GunStage(b, gun, "jam", false)
            });
            list.Add(new Step
            {
                Slug = "gun-all", Name = "他亮着射击，按了预告（什么都不指）",
                Look = "不指着他也画出瞄准线和命中率；别的翻了脸的人的预告也在",
                Stage = () =>
                {
                    if (!GunStage(b, gun, "open", false)) return false;
                    BattleView.DevHover(-1, -1);
                    BattleView.DevShowAllIntents(true);
                    return true;
                }
            });
            list.Add(new Step
            {
                Slug = "gun-shot", Name = "他亮着射击，结束回合，看他开枪",
                Look = "战斗记录里有'小偷N射击击中你。'或'射击未击中。'（打中的话还有受到几点伤害）；或者'的武器卡壳。'；没有英文",
                Stage = () =>
                {
                    if (!GunStage(b, gun, "open", false)) return false;
                    b.Player.Hp = b.Player.MaxHp;
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    return !b.IsOver;
                }
            });
        }





        internal static void PlanSure(Battle b, Unit g)
        {
            int hold = b.Cfg.EnemyLowHitHoldPct;
            b.Cfg.EnemyLowHitHoldPct = 0;
            try { g.Brain.Plan(b, g, new HashSet<int>()); }
            finally { b.Cfg.EnemyLowHitHoldPct = hold; }
        }





        private static bool GunStage(Battle b, Unit g, string where, bool replan)
        {
            BattleView.DevReset();
            if (b.IsOver || g.Down) { _why = "房间已结束或他已倒下"; return false; }
            g.Mood = Mood.Hostile;
            g.Gun.Jammed = where == "jam";
            g.Gun.Loaded = where == "reload" ? 0 : Math.Max(1, g.Gun.Loaded);
            if (g.SpareMags <= 0) g.SpareMags = 1;
            b.Player.AP = b.Cfg.ActionPoints;
            Pos open;
            if (!GunCell(b, g, "open", out open)) { _why = "找不到他看得见、离他 3 到 6 格的空格"; return false; }
            Teleport(b, open);
            if (where == "open" || where == "reload" || where == "jam" || !replan) PlanSure(b, g);
            if (where == "cover" || where == "wall")
            {
                Pos to;

                if (where == "cover" && !GunCell(b, g, where, out to) && RelocateGunForCover(b, g)) { PlanSure(b, g); }
                if (!GunCell(b, g, where, out to)) { _why = "找不到" + (where == "cover" ? "有半掩体挡着他的" : "他看不见的") + "空格（连挪他一格也找不到）"; return false; }
                Teleport(b, to);
                if (replan) PlanSure(b, g);
            }
            ProbeLog.Line("[巡检] 有枪的" + g.Id + "：意图 " + g.Intent.Kind + "，你在 " + b.Player.Pos + "，弹匣 " + g.Gun.Loaded + (g.Gun.Jammed ? " 卡壳" : ""));
            BattleView.DevRedraw();
            BattleView.DevHover(g.Pos.X, g.Pos.Y);
            return true;
        }


        private static bool RelocateGunForCover(Battle b, Unit g)
        {
            Pos was = g.Pos;
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos q = b.Grid.At(i);
                if (q == was || !Free(b, q)) continue;
                g.Pos = q;
                Pos c, o;
                if (GunCell(b, g, "cover", out c) && GunCell(b, g, "open", out o))
                {
                    ProbeLog.Line("[巡检] 有枪的" + g.Id + " 从 " + was + " 挪到 " + q + "：原来那里没有半掩体可躲");
                    return true;
                }
            }
            g.Pos = was;
            return false;
        }


        private static bool GunPreview(Battle b, Unit g)
        {
            if (!GunStage(b, g, "open", false)) return false;
            BattleView.DevReset();
            Pos pick = default(Pos);
            bool found = false;
            foreach (string kind in new[] { "cover", "open" })
                foreach (Pos p in b.ReachableCells(b.MoveCellsOf(b.Player)))
                {
                    if (found) break;
                    if (!Free(b, p) || p == b.Player.Pos || !b.CanSee(p, g.Pos) || b.Grid.Distance(p, g.Pos) <= 1) continue;
                    if (kind == "cover" && !b.CoverAgainst(g.Pos, p)) continue;
                    pick = p; found = true;
                }
            if (!found) { _why = "走一次能到的格子里没有他看得见的"; return false; }
            BattleView.DevClick(pick.X, pick.Y, true);
            return true;
        }


        private static bool GunCell(Battle b, Unit g, string kind, out Pos found)
        {
            Pos best = default(Pos);
            int bestD = int.MaxValue;
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos p = b.Grid.At(i);
                if (!Free(b, p) && p != b.Player.Pos) continue;
                int d = b.Grid.Distance(p, g.Pos);
                bool sees = b.CanSee(g.Pos, p);
                bool covered = b.CoverAgainst(g.Pos, p);
                bool ok = kind == "open" ? sees && !covered && d >= 3 && d <= 6
                        : kind == "cover" ? sees && covered
                        : !sees && d <= 6;
                if (!ok) continue;

                int score = kind == "open" ? Math.Abs(d - 4) : d;
                if (score < bestD) { bestD = score; best = p; }
            }
            found = best;
            return bestD != int.MaxValue;
        }


        private static bool Free(Battle b, Pos p)
        {
            if (!b.Grid.Walkable(p) || b.UnitAt(p) != null || b.BodyAt(p) != null) return false;
            foreach (Door d in b.Doors) if (d.Pos == p) return false;
            foreach (Hole h in b.Holes) if (h.Pos == p) return false;
            return true;
        }


        private static void Teleport(Battle b, Pos p)
        {
            b.Player.Pos = p;
            BattleView.DevRedraw();
        }


        private static bool PreviewNear(Battle b, Pos target)
        {
            BattleView.DevReset();
            b.Player.AP = b.Cfg.ActionPoints;
            Pos pick;
            if (!ReachableNeighbor(b, target, out pick))
            {


                Pos was = b.Player.Pos, first = default(Pos);
                bool any = false, ok = false;
                for (int dist = 2; dist <= 4 && !ok; dist++)
                    for (int i = 0; i < b.Grid.Count && !ok; i++)
                    {
                        Pos stand = b.Grid.At(i);
                        if (b.Grid.Distance(stand, target) != dist || !Free(b, stand)) continue;
                        if (!any) { any = true; first = stand; }
                        Teleport(b, stand);
                        ok = ReachableNeighbor(b, target, out pick);
                    }
                if (!any) { _why = "现在走不到，离 " + target + " 两到四格内也找不到能站的空格"; return false; }
                if (!ok)
                {
                    Teleport(b, first);
                    _why = "离 " + target + " 两到四格的空格挨个挪过去，它旁边都没有走得到的空格（" + _why + "）";
                    ProbeLog.Line("[诊断] " + ReachDump(b, target));
                    return false;
                }
                if (b.Player.Pos != was) ProbeLog.Line("[巡检] 选落点：挪到 " + b.Player.Pos + "，" + target + " 旁边走得到");
            }
            BattleView.DevClick(pick.X, pick.Y, true);
            return true;
        }





        private static string ReachDump(Battle b, Pos target)
        {
            var sb = new StringBuilder();
            int max = b.MoveCellsOf(b.Player);
            int[] dist = b.Grid.Flood(b.Player.Pos, b.IsOccupied, max, null);
            sb.Append("你 ").Append(b.Player.Pos).Append(" 移动 ").Append(max).Append(" 格 行动点 ").Append(b.Player.AP)
              .Append(" 护甲 ").Append(b.Player.Armor).Append("/").Append(b.Player.ArmorWeight).Append(" 冲刺 ").Append(b.Player.SprintMoves)
              .Append(" 压制 ").Append(SuppressedState.LayersOn(b.Player)).Append(" 层").Append(" 移动花费 ").Append(b.MoveCost());
            for (int y = b.Player.Pos.Y - 3; y <= b.Player.Pos.Y + 3; y++)
            {
                sb.Append(" | ");
                for (int x = b.Player.Pos.X - 3; x <= b.Player.Pos.X + 3; x++)
                {
                    Pos p = new Pos(x, y);
                    char c;
                    if (!b.Grid.InBounds(p)) c = ' ';
                    else if (p == b.Player.Pos) c = '@';
                    else if (p == target) c = 'T';
                    else if (!b.Grid.Walkable(p)) c = '#';
                    else if (b.UnitAt(p) != null) c = 'U';
                    else if (b.ClosedDoorAt(p)) c = 'D';
                    else if (b.BodyAt(p) != null) c = 'B';
                    else { int d = dist[b.Grid.Index(p)]; c = d > 0 && d < 10 ? (char)('0' + d) : '.'; }
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static bool ReachableNeighbor(Battle b, Pos target, out Pos pick)
        {
            var tried = new StringBuilder();


            for (int pass = 0; pass < 2; pass++)
                foreach (Pos step in b.Grid.Steps)
                {
                    Pos p = target + step;
                    if (!Free(b, p) || p == b.Player.Pos || (pass == 0 && _usedPicks.Contains(p)) || (pass == 1 && !_usedPicks.Contains(p))) continue;
                    string why;
                    if (b.CanApply(BattleAction.Move(p), out why)) { pick = p; _usedPicks.Add(p); return true; }
                    tried.Append(p).Append(':').Append(why).Append(' ');
                }
            _why = tried.Length > 0 ? "试过 " + tried.ToString().Trim() : "旁边没有空格";
            pick = default(Pos);
            return false;
        }


        private static bool FindCell(Battle b, Pos target, int min, int max, out Pos found)
        {
            for (int dist = min; dist <= max; dist++)
                for (int i = 0; i < b.Grid.Count; i++)
                {
                    Pos p = b.Grid.At(i);
                    if (b.Grid.Distance(p, target) == dist && Free(b, p)) { found = p; return true; }
                }
            found = default(Pos);
            return false;
        }




        private static bool StandByDoor(Battle b, Door d)
        {
            Pos entry = Entrance(b);
            Pos best = default(Pos);
            int bestScore = int.MaxValue;
            foreach (Pos step in b.Grid.Steps)
            {
                Pos p = d.Pos + step;
                if (p != b.Player.Pos && !Free(b, p)) continue;
                if (!b.Grid.Adjacent(p, d.Pos)) continue;
                int score = b.Grid.Distance(p, entry) * 2 + (step.X != 0 && step.Y != 0 ? 1 : 0);
                if (score < bestScore) { bestScore = score; best = p; }
            }
            if (bestScore == int.MaxValue) return false;
            if (best != b.Player.Pos) Teleport(b, best);
            return true;
        }

        private static Pos _entry;
        private static Battle _entryOf;


        private static Pos Entrance(Battle b)
        {
            if (_entryOf != b) { _entryOf = b; _entry = b.Player.Pos; }
            return _entry;
        }

        private static bool WireUntil(Battle b, Door d, bool wantOpen)
        {
            BattleView.DevReset();
            Entrance(b);
            if (!StandByDoor(b, d)) return false;
            if (!d.Locked && !wantOpen) { d.Locked = true; d.Open = false; }
            for (int i = 0; i < 30; i++)
            {
                if (!d.Locked) return wantOpen;
                b.Player.AP = b.Cfg.ActionPoints;
                b.HasWire = true;
                b.HasCrowbar = false;
                BattleView.DevDo(BattleAction.Unlock(d.Id, false));
                BattleView.DevSettle();
                if (wantOpen && !d.Locked) return true;
                if (!wantOpen && d.Locked) return true;
                if (!wantOpen) { d.Locked = true; d.Open = false; BattleView.DevRedraw(); }
            }
            return false;
        }

        private static bool Crowbar(Battle b, Door d)
        {
            BattleView.DevReset();
            Entrance(b);
            if (!StandByDoor(b, d)) return false;
            d.Locked = true;
            d.Open = false;
            b.Player.AP = b.Cfg.ActionPoints;
            b.HasCrowbar = true;
            BattleView.DevDo(BattleAction.Unlock(d.Id, true));
            BattleView.DevSettle();
            return !d.Locked;
        }





        private static bool Steal(Battle b, bool seen)
        {
            BattleView.DevReset();
            for (int pass = 0; pass < 2; pass++)
                foreach (Container c in b.Containers)
                {
                    if (pass == 0 && c.Searched) continue;
                    if (pass == 1 && !c.Searched) continue;
                    foreach (Pos step in b.Grid.Steps)
                    {
                        Pos p = c.Pos + step;
                        if (!Free(b, p) || !b.Grid.Adjacent(p, c.Pos)) continue;
                        if (Watched(b, p) != seen) continue;
                        DoSteal(b, c, p);
                        return true;
                    }
                }
            if (!seen)
            {
                _why = "每个箱子旁边能站的格子都有人看得见";
                return false;
            }


            for (int pass = 0; pass < 2; pass++)
            foreach (Container c in b.Containers)
                foreach (Pos step in b.Grid.Steps)
                {
                    Pos p = c.Pos + step;
                    if (!Free(b, p) || !b.Grid.Adjacent(p, c.Pos)) continue;
                    foreach (Unit u in b.Units)
                    {
                        if (u.IsAlly || u.Down || u.Pest) continue;
                        if (pass == 0 && u.Mood != Mood.Unaware && u.Mood != Mood.Pacified) continue;
                        Pos oldPos = u.Pos;
                        Dir oldFacing = u.Facing;
                        for (int i = 0; i < b.Grid.Count; i++)
                        {
                            Pos q = b.Grid.At(i);
                            int dist = b.Grid.Distance(q, p);
                            if (dist < 2 || dist > 3 || q == oldPos || !Free(b, q)) continue;
                            u.Pos = q;
                            u.Facing = DirUtil.Toward(q, p, oldFacing);
                            if (!b.VisionOf(u).Contains(p)) continue;
                            if (pass == 1) { ProbeLog.Line("[巡检] 没有还没发现你的人：把" + Who(u) + u.Id + "（" + u.Mood + "）当作还没发现你"); u.Mood = Mood.Unaware; }
                            ProbeLog.Line("[巡检] 没有天然被人看着的位置：把" + Who(u) + u.Id + " 从 " + oldPos + " 挪到 " + q + "，看着 " + p);
                            DoSteal(b, c, p);
                            return true;
                        }
                        u.Pos = oldPos;
                        u.Facing = oldFacing;
                    }
                }
            _why = "没有一个还没发现你的人能挪到看得见箱子旁边的地方";
            ProbeLog.Line("[诊断] 偷窃摆位：房间里的人 " + string.Join("、", b.Units.Where(x => !x.IsAlly).Select(x => Who(x) + x.Id + "@" + x.Pos + " " + x.Mood + (x.Down ? " 倒" : "") + (x.Pest ? " 鼠" : "")).ToArray())
                + "；箱子 " + string.Join("、", b.Containers.Select(c => c.Pos + (c.Searched ? "翻过" : "")).ToArray()));
            return false;
        }

        private static void DoSteal(Battle b, Container c, Pos p)
        {
            c.Searched = false;
            c.Emptied = false;
            Teleport(b, p);
            b.Player.AP = b.Cfg.ActionPoints;
            BattleView.DevDo(BattleAction.Search(c.Id));
            BattleView.DevSettle();
            LootWindow.Close();
        }


        private static bool Watched(Battle b, Pos p)
        {
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down || u.Pest) continue;
                if (u.Mood != Mood.Unaware && u.Mood != Mood.Pacified) continue;
                if (b.VisionOf(u).Contains(p)) return true;
            }
            return false;
        }

        private static bool EndTurn(Battle b)
        {
            if (b.IsOver) return false;
            BattleView.DevReset();

            b.Player.Hp = b.Player.MaxHp;
            b.Player.Armor = 5;
            b.Player.States.Drop<BleedState>();
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
            return !b.IsOver;
        }

        private static bool HoverNearestPest(Battle b)
        {
            Unit best = null;
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down || !u.Pest) continue;
                if (best == null || b.Grid.Distance(u.Pos, b.Player.Pos) < b.Grid.Distance(best.Pos, b.Player.Pos)) best = u;
            }
            if (best == null) return false;
            BattleView.DevReset();
            BattleView.DevHover(best.Pos.X, best.Pos.Y);
            return true;
        }
    }
}
#endif
