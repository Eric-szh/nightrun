using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector
{
    internal sealed class DirectorHost
    {
        // EnabledMods is available before IMod.Init. ModLoader applies Harmony first.
        internal static bool UseLegacy => ModLoader.IsModEnabled("local.nightrun_rat_director");
        // Match the loader's decision for the whole session, including replays.
        // No mod registry lookup in pathfinding or per-cell drawing.
        internal static bool Native { get; private set; } = !UseLegacy;
        private ModManifest manifest;
        private Director director;

        public void Init(ModManifest value) => manifest = value;

        public void OnEnable()
        {
            if (director != null)
                return;
            Native = !UseLegacy;
            if (!Native) return;
            var host = new GameObject("NightRunRatDirector");
            UnityEngine.Object.DontDestroyOnLoad(host);
            director = host.AddComponent<Director>();
            director.Initialize(new ModLog(manifest),manifest.ModVersion);
            ModHook.OnModItemDirectoryInit += HiveLearningChips.Register;
            ModHook.OnGameLoadedLate += HiveBoard.Reset;
            ModHook.OnGameLoadedLate += HiveChipSettlement.DeliverLegacy;
            ModHook.OnShutterOpenedLate += HiveChipSettlement.DeliverLegacy;
        }

        public void OnDisable()
        {
            ModHook.OnModItemDirectoryInit -= HiveLearningChips.Register;
            ModHook.OnGameLoadedLate -= HiveBoard.Reset;
            ModHook.OnGameLoadedLate -= HiveChipSettlement.DeliverLegacy;
            ModHook.OnShutterOpenedLate -= HiveChipSettlement.DeliverLegacy;
            if (director != null)
            {
                director.Shutdown();
                UnityEngine.Object.Destroy(director.gameObject);
            }
            director = null;
            Native = false;
        }
    }

    public sealed partial class Director : MonoBehaviour
    {
        private ModLog log;
        private Type view;
        private Type session;
        private bool initialized;
        private bool ready;
        private bool show;
        private float nextUpdate;
        private Font font;
        private bool connected;
        private string keyInput = "";
        private string status = "";

        internal void Initialize(ModLog logger, string version)
        {
            log = logger;
            initialized = true;
            ConfigureHive(version);
            if (IsNightRunSeries(version?.Trim()) && !HiveAvailable)
                log.Warning($"《长夜》{version} 暂停改造体据点，接口检查失败：{HiveIssue(version.Trim())}");
            ChallengeBridge.Active = this;
            HiveBoard.Reset();
        }

        private void LateUpdate() => HiveFlash.Tick();

        internal void Shutdown()
        {
            // OnDisable calls us before Unity's deferred OnDestroy. A new host may already own the board.
            if (!initialized) return;
            initialized = false;
            SceneWarmup.Cancel();
            HiveStrip.Reset();
            HiveBoard.Reset();
            openBattle=fieldBattle=null;
            if(ReferenceEquals(ChallengeBridge.Active,this)) FieldMarks.CloseView();
            CancelProbe();
            CancelCardRequest();
            FixtureRoundGate.Defer = null;
            if (ReferenceEquals(ChallengeBridge.Active, this))
            {
                ChallengeBridge.Active = null;
                ConfigureHive(null);
            }
            liveHive = liveCards = liveLedger = false;
            ReleasePanelShield();
            Disconnect();
            keyInput = "";

        }

        private void OnDestroy()
        {
            Shutdown();
            if (font != null)
                Destroy(font);
        }

        private void Update()
        {
            if (!initialized)
                return;
            SceneWarmup.Tick(openBattle);
            SelfDestructView.Pulse();
            var live=HiveStrip.Live;
            if(live!=null&&live.Strip.Open){
                if(!live.Strip.AbortFailed(live))live.Strip.Tick(live);
                return;
            }
            SyncPanelShield();
            if(probe!=null) PollProbe();
            UpdateBattle();
        }

        private Battle openBattle;
        private Action updateOrders;

        // BattleView.Open first calls Close. Only its postfix sees the new battle.
        internal void TrackBattle(Battle current)
        {
            if(ReferenceEquals(openBattle,current)) return;
            var old=openBattle;
            openBattle=current;
            fieldBattle=null;
            if(cardJob!=null) Guard(CancelCardRequest);
            if(HiveCommand.InDistrict(old)){
                BattleMemory.Forget(old);
                MovementSelection.Forget(old);
                TurnRecording.Pending.Remove(old);
                if(DrawFromPatch.Schedule?.Battle==old)DrawFromPatch.Schedule=null;
            }
            if(current!=null && HiveAvailable && (Salvage.For(current)!=null||CoreDefense.For(current)!=null))
                fieldBattle=current;
        }

        private void UpdateBattle()
        {
            if(openBattle==null) return;
            DistrictArt.For(openBattle)?.Refresh(show || cardJob!=null);
            if(!Practice.Is(openBattle) && ready && (cardJob!=null || AnyLive)) TickIfDue();
        }

        private void TickIfDue()
        {
            float now=Time.realtimeSinceStartup;
            if(now<nextUpdate) return;
            nextUpdate=now+0.10f;
            Guard(updateOrders ??= Tick);
        }

        // Accept numeric 0.3.x and 0.3.x.y releases, including multi-digit components.
        // The loaded assembly determines which features are actually usable.
        private static bool IsNightRunSeries(string version)
        {
            if (version == null || !version.StartsWith("0.3.", StringComparison.Ordinal)) return false;
            var parts = version.Split('.');
            if (parts.Length != 3 && parts.Length != 4) return false;
            for (int i = 2; i < parts.Length; i++)
            {
                var part = parts[i];
                if (part.Length == 0 || (part.Length > 1 && part[0] == '0') ||
                    !part.All(c => c >= '0' && c <= '9') || !int.TryParse(part, out _)) return false;
            }
            return true;
        }

        // Only these builds predate PlateDrops while supporting the other Hive APIs.
        private static string HiveIssue(string version) =>
            NightRunApi.Common ?? NightRunApi.Board ?? NightRunApi.Machines ??
            (version == "0.3.5" || version == "0.3.5.0" || version == "0.3.5.1" ? null : NightRunApi.Plates);

        internal static bool SupportsHive(string version) =>
            IsNightRunSeries(version?.Trim()) && HiveIssue(version.Trim()) == null;

        internal static bool HiveAvailable { get; private set; }
        internal static bool Layout353;
        private static string hiveHint;
        internal static void ConfigureHive(string version)
        {
            HiveAvailable = SupportsHive(version);
            Sites.ActiveHive = HiveAvailable ? HiveDistrict.Site : null;
            Layout353 = HiveAvailable && (version.Trim()=="0.3.5.3" || version.Trim()=="0.3.6");
            hiveHint = IsNightRunSeries(version?.Trim()) ? "当前长夜缺少据点接口" : "改造体据点需要长夜 0.3.x";
        }

        internal static string DependencyError(string version, bool running)
        {
            if (!running || string.IsNullOrWhiteSpace(version))
                return "请先启用《长夜》并重启游戏。";
            version = version.Trim();
            if (!IsNightRunSeries(version))
                return $"尚未适配《长夜》{version}。\n自动兼容范围为 0.3.x 和 0.3.x.y 正式版。";
            return NightRunApi.Common == null ? "" :
                $"《长夜》{version} 接口有变化，请更新长夜指挥。\n{NightRunApi.Common}";
        }

        private void Bind()
        {
            var dependent = ModLoader.Mods.Find(mod => mod.Manifest.ID == "nightrun" && mod.IsEnabled);
            string version = dependent?.Manifest.ModVersion;
            status = DependencyError(version, dependent != null && ModHelper.IsModRunning("nightrun"));
            if (status.Length != 0) return;
            view ??= ModReflect.FindType(Practice.View);
            session = ModReflect.FindType("NightRun.RunSession");
            if(view==null || session==null) throw new InvalidOperationException();
            Require(view, "Do", typeof(BattleAction), typeof(string));
            Require(typeof(Battle), "ApplyCard", typeof(Unit), typeof(CardKind), typeof(HashSet<int>));
            FixtureRoundGate.Defer = DeferFixtureAction;
            ready = true;
            status = "长夜已就绪。";
            log.Log($"NightRun {version}.");
        }

        private static void Require(Type type, string name, params Type[] parameters)
        {
            if (ModReflect.Target(type, name, parameters) == null)
                throw new MissingMethodException(type.FullName, name);
        }

        private Battle ViewedBattle() => ModReflect.GetStatic<Battle>(view, "_b");
        private bool RunActive() => ModReflect.GetStatic<bool>(session, "Active");
        private bool ViewBusy()
        {
            // Offline rescue notices can repaint before the AI controls ever call Bind().
            // Resolve only the view and defer the notice until it is available.
            view ??= ModReflect.FindType(Practice.View);
            return view == null || ModReflect.GetStatic<bool>(view, "_playing") ||
                ModReflect.GetStatic<bool>(view, "_introOn");
        }
        private static HashSet<int> Claims(Battle battle) => ModReflect.Get<HashSet<int>>(battle, "_claimed");
        private void Guard(Action action)
        {
            try { action(); }
            catch (Exception error)
            {
                CancelCardRequest();
                liveHive = liveCards = liveLedger = false;
                status = "操作失败（" + error.GetType().Name + "）。流窜AI指挥已关闭。";
                log.Warning("Operation failed: " + error.GetType().Name +
                    (error.InnerException == null ? "" : "/" + error.InnerException.GetType().Name));
                if (!string.IsNullOrEmpty(error.StackTrace))
                    log.Warning(string.Join(Environment.NewLine,
                        error.StackTrace.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Take(8)));
            }
        }

        private void Tick()
        {
            TickCardSelection(openBattle);
        }

        private bool IsLiveBoss(Battle battle)
        {
            if (!battle.Boss || !RunActive())
                return false;
            var route = ModReflect.GetStatic<Route>(session, "_route");
            var node = ModReflect.GetStatic<RouteNode>(session, "_node");
            return MatchesLiveRoom(battle, route?.SiteId, node?.Boss == true, ModReflect.GetStatic<Battle>(session, "Current"));
        }

        internal static bool MatchesLiveRoom(Battle battle, string site, bool bossNode, Battle current)
        {
            return battle != null && battle.Boss && bossNode && ReferenceEquals(current, battle) &&
                (battle.LedgerRoom ? site == Sites.CartelId && !battle.Cleared :
                    site == Sites.RatId && battle.Units.Any(u => u.Def == EnemyDefs.MeatRat));
        }

        private void InvalidateApiKey()
        {
            Disconnect();keyInput="";
            connectionError="密钥无效，请重新输入。";
            Notify("鲸歌连接失败，请在挑战页的「AI 设置」中更新密钥。");
            RefreshChallenge();
        }

        internal static bool ValidKeyText(string value) =>
            !string.IsNullOrEmpty(value) && value.Length<=192 && value.All(c => c >= '!' && c <= '~');
    }
}
