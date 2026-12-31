using NightRun.Rules;
using UnityEngine;

namespace NightRun
{





    public class NightRunMod : IMod
    {
        public const string Id = "nightrun";
        public const string LocationId = "nightrun.run";


        internal static CustomUIWindow PanelWindow;





        private static GameObject _panelStub;





        internal static bool ShouldHidePanel(bool dev, bool autoTest) { return !dev || autoTest; }


        internal static bool PanelShown { get { return PanelWindow != null && PanelWindow.IsAlive && PanelWindow.root != null && PanelWindow.root.activeInHierarchy; } }

        internal static bool PanelStubbed { get { return _location != null && _panelStub != null && _location.panelObject == _panelStub; } }



#if NR_RELEASE
        public const bool Dev = false;

        public const string BuildKind = "nightrun-build-release";
#else
        public const bool Dev = true;

        public const string BuildKind = "nightrun-build-dev";
#endif

        private static DelegateAfterhourLocation _location;

        public void Init(ModManifest manifest)
        {
            ProbeLog.Section("Init");
            ProbeLog.Try("manifest", () => ProbeLog.Line("mod " + manifest.ID + " v" + manifest.ModVersion + "，游戏 " + Application.version));


            ProbeLog.Try("原版报错监听", ErrorWatch.Hook);
            UpdateNotice.ModVersion = manifest.ModVersion ?? "";



            Loc.Lookup = Translations.Lookup;
            ModHook.OnModAssetsLoaded += MarkAssetsReady;

            Loc.OneFormsAvailable = () =>
            {
                if (!GameText.Ready) return false;
                string code = null;
                try { code = GameText.Code(); } catch (System.Exception) { }
                return code == null || !code.ToLowerInvariant().StartsWith("zh");
            };
            ProbeLog.Flush();
        }





        private static bool _modsLogged;
        private static void LogModList()
        {
            System.Collections.Generic.List<LoadedMod> mods = ModLoader.Mods;
            if (mods == null) { ProbeLog.Line("[mod 列表] ModLoader.Mods 是空"); return; }
            ProbeLog.Line("[mod 列表] 共 " + mods.Count + " 个");
            foreach (LoadedMod m in mods)
            {
                if (m == null || m.Manifest == null) continue;
                ProbeLog.Line("[mod 列表]   " + m.Manifest.ID + " | " + m.Manifest.Name + " | v" + m.Manifest.ModVersion
                    + " | 工坊 " + (m.WorkshopId != 0 ? m.WorkshopId.ToString() : "无（本地）")
                    + " | 设为启用 " + ModLoader.IsModEnabled(m.Manifest.ID) + " | 已在跑 " + m.IsEnabled
                    + (string.IsNullOrEmpty(m.LoadError) ? "" : " | 加载错误 " + m.LoadError));
            }
        }

        private static void ArmOnShutter() { ProbeLog.Try("义体左臂：早上", MyArm.OnShutterOpened); ProbeLog.Try("老伙计：早上", MindPerks.OnShutterOpened); }
        private static void ArmOnLoad() { ProbeLog.Try("义体左臂：读档", MyArm.OnGameLoaded); ProbeLog.Try("炮塔：没了的扩展", TurretItem.DropLost); }

        public void OnEnable()
        {
            ProbeLog.Section("OnEnable");
            ProbeLog.Try("演出：假鼠标接进原版 Input", DevStage.HookVanillaInput);
            ProbeLog.Hook();
            ProbeLog.Try("原版报错监听（OnEnable）", ErrorWatch.Hook);
            ProbeLog.Try("注册夜间地点", RegisterLocation);
            ProbeLog.Try("接上地点自己的机制", RunSession.BindMoments);
            ProbeLog.Try("注册开局特质", Perks.Register);
            ProbeLog.Try("登记开局方案", StartScenarios.Register);
            ProbeLog.Try("挂给别的 mod 的公开接口", ModApi.Expose);

            ProbeLog.Try("改键：读文件", KeyBinds.Load);
            ProbeLog.Try("攻击预告开关：读文件", BattleView.LoadIntents);

            ProbeLog.Try("背包：读设置", BagDock.Load);
            ProbeLog.Try("背包：快捷键", BagDock.Boot);
            ProbeLog.Try("改键：登记选项", KeyBinds.Register);
            ProbeLog.Try("思索：按住", PonderHold.Boot);

            ProbeLog.Try("模组设置：登记", ModSettings.Register);
            ModHook.OnGameLoadedLate += ModSettingsRefresh;

            ModHook.OnModItemDirectoryInit += RegisterItems;

            ModHook.OnGameLoadedInit += RevolverOnLoadInit;

            ModHook.OnGameLoadedLate += RestoreForeignKnives;
            ModHook.OnShutterOpenedLate += PatchKnivesOnShutter;

            ModHook.OnGameLoadedInit += ForgetStaleOnLoad;
            ModHook.OnNewGameStarted += ForgetStaleOnNewGame;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnScene;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnScene;
            ModHook.OnNewGameStarted += Perks.GiveStart;

            ProbeLog.Try("读档核对：挂钩子", LoadCheck.Hook);
            GoneGoods.Hook();
            ProbeLog.Try("登记弹药掉落表", ModItems.RegisterLoot);
            ModHook.OnGameLoadedLate += () => { ProbeLog.Try("加夜行保险", () => Aftermath.RegisterInsurance(RunSession.Config)); ProbeLog.Try("加上层区开通", () => Aftermath.RegisterUpperStorage(RunSession.Config)); ProbeLog.Try("加平息风声", WildCalm.Register); ProbeLog.Try("加门路出售", WildMenlu.Register); ProbeLog.Flush(); };

            ModHook.OnWakingUpLate += () => { ProbeLog.Try("平息风声", WildCalm.SyncAll); ProbeLog.Try("门路出售", WildMenlu.Sync); };
            ModHook.OnShutterOpenedLate += () => { ProbeLog.Try("平息风声", WildCalm.SyncAll); ProbeLog.Try("门路出售", WildMenlu.Sync); };
            ModHook.OnReturningStoreLate += () => { ProbeLog.Try("平息风声", WildCalm.SyncAll); ProbeLog.Try("门路出售", WildMenlu.Sync); };

            ModHook.OnGameLoadedLate += () => { if (!_modsLogged) { _modsLogged = true; ProbeLog.Try("mod 列表（读档后）", LogModList); } };
            ModHook.OnGameLoadedLate += () => ProbeLog.Try("语言", () => ProbeLog.Line("[语言] 当前语言代码 " + GameText.Code() + "；表里取 nightrun.common.probe → " + Loc.T("nightrun.common.probe")));
            ModHook.OnGameLoadedLate += () => ProbeLog.Try("翻译", Translations.LogSources);
            ModHook.OnNewGameStarted += scenario => { ProbeLog.Try("加夜行保险", () => Aftermath.RegisterInsurance(RunSession.Config)); ProbeLog.Try("加上层区开通", () => Aftermath.RegisterUpperStorage(RunSession.Config)); ProbeLog.Try("加平息风声", WildCalm.Register); ProbeLog.Try("加门路出售", WildMenlu.Register); ProbeLog.Flush(); };

            ModHook.OnCreateTooltipLate += GameBridge.Tooltip;

            ModHook.OnGoingSleepLate += OnNight;

            ModHook.OnGoingSleepEarly += OnSleepWatch;
            ModHook.OnGoingSleepEarly += CounterGifts.OnCounterClearing;


            ModHook.OnShutterClosedLate += RunSession.NoteShutterClosed;
            ModHook.OnLeavingStoreEarly += RunSession.NoteLeavingStore;
            ModHook.OnLeavingStoreEarly += CounterGifts.OnCounterClearing;
            ModHook.OnReturningStoreLate += RunSession.RefundSkippedNight;

            ModHook.OnReturningStoreLate += RunSession.SettleBackpackMarks;
            ModHook.OnReturningStoreLate += OnReturnErrCounts;


            ModHook.OnGenerateCustomerEarly += Mentor.OnGenerateCustomer;
            ModHook.OnGenerateCustomerEarly += ScarfSeller.OnGenerateCustomer;
            ModHook.OnLootRolled += ScarfSeller.OnLootRolled;
            ModHook.OnShutterOpenedLate += Mentor.OnShutterOpened;

            ModHook.OnShutterOpenedLate += UpdateNotice.OnShutterOpened;
            ModHook.OnShutterOpenedLate += ArmOnShutter;
            ModHook.OnGameLoadedLate += ArmOnLoad;

            ModHook.OnGenerateCustomerVeryLate += SellerAmmo.OnGenerateCustomer;

            ModHook.OnGameLoadedLate += GunStatsAfterLoad;

            ModHook.OnGameLoadedLate += LiningOnLoad;

            ModHook.OnGameLoadedLate += BrokenArtOnLoad;

            ModHook.OnGameLoadedLate += ItemTypesAfterLoad;

            ModHook.OnGameLoadedLate += MigrateAmmoOnLoad;
            ModHook.OnShutterOpenedLate += LiningOnShutter;

            ModHook.OnGameLoadedLate += DragSuspectsOnLoad;
            ModHook.OnShutterOpenedLate += DragSuspectsOnShutter;

            ModHook.OnGameLoadedLate += () => ProbeLog.Try("更新公告", UpdateNotice.OnGameLoaded);

            ProbeLog.Try("光谱仪记录", Drugs.StartWatch);

            ProbeLog.Try("分帧认枪", ForeignGunScanTicker.Boot);
            ProbeLog.Try("拖放：每帧看松手", DragWatch.Boot);
            ModHook.OnGameLoadedLate += ForeignGunScanTicker.OnGameLoaded;
            ModHook.OnNewGameStarted += ForeignGunScanTicker.OnNewGame;

            ProbeLog.Try("枪械属性面板", GunPanel.Boot);

            ProbeLog.Try("数据记录", DataRec.Boot);
            if (Dev)
            {

                ProbeLog.Try("无人测试", DevAutoTest.Boot);

                ProbeLog.Try("固定窗口", DevWindowOnly.Boot);

                ProbeLog.Try("命令行语言", DevLocalePatch.BootFromCommandLine);

                ProbeLog.Try("布局导出", DevLayoutExport.Boot);
#if !NR_RELEASE

                ProbeLog.Try("测试控制台", DevConsole.Boot);
#endif
                ModHook.OnGameLoadedLate += () => ProbeLog.Try("无人测试：读档后", DevAutoTest.AfterLoad);

                ModHook.OnGameLoadedLate += () => { if (!DevAutoTest.Active) ProbeLog.Try("安排开发面板", DevPanel.Schedule); };
                ModHook.OnNewGameStarted += scenario => { if (!DevAutoTest.Active) ProbeLog.Try("安排开发面板", DevPanel.Schedule); else ProbeLog.Try("无人测试：新开局后", DevAutoTest.AfterLoad); };

                ModHook.OnAfterhourLeaveLate += id => ModHelper.Delay(Id, 1f, () => ProbeLog.Try("回店核对", RunSession.LogLootAfterReturn));

                ModHook.OnAfterhourLeaveLate += id => ModHelper.Delay(Id, 2f, () => DevScenario.Snapshot("回店后"));
                ModHook.OnGameLoadedLate += () => ModHelper.Delay(Id, 4f, () => DevScenario.Snapshot("读档后"));
            }
            ProbeLog.Flush();
        }

        private static void GunStatsAfterLoad() { ProbeLog.Try("读档枪：按品质重算", GunStatsOnLoad.Recalculate); ProbeLog.Flush(); }
        private static void BrokenArtOnLoad() { ProbeLog.Try("废弃机器：读档后换图", GameBridge.FixBrokenArtOnLoad); ProbeLog.Flush(); }
        private static void ItemTypesAfterLoad() { ProbeLog.Try("读档补物品类型", ItemTypesOnLoad.Fix); ProbeLog.Flush(); }
        private static void MigrateAmmoOnLoad() { ProbeLog.Try("读档换弹药", GameBridge.MigrateOldAmmo); ProbeLog.Flush(); }
        private static void LiningOnLoad() { ProbeLog.Try("衬里：读档后", () => LiningArt.ScanStore("读档后")); ProbeLog.Flush(); }
        private static void LiningOnShutter() { ProbeLog.Try("衬里：开店", () => LiningArt.ScanStore("开店")); ProbeLog.Flush(); }

        private static void DragSuspectsOnLoad() { ModHelper.Delay(Id, 10f, () => { ProbeLog.Try("拖放：查别的模组的补丁", () => DragSuspects.Report("读档后")); ProbeLog.Flush(); }); }
        private static void DragSuspectsOnShutter() { ProbeLog.Try("拖放：查别的模组的补丁", () => DragSuspects.Report("开店")); ProbeLog.Flush(); }

        private static void OnSleepWatch() { ProbeLog.Try("睡觉：守护和记录", SleepWatch.OnGoingSleep); ProbeLog.Try("睡觉：补写原版报错次数", () => ErrorWatch.FlushCounts("睡觉")); ProbeLog.Flush(); }
        private static void OnReturnErrCounts() { ProbeLog.Try("回店：补写原版报错次数", () => ErrorWatch.FlushCounts("回店")); }

        private static void OnNight() { ProbeLog.Try("依赖值过夜", Drugs.OnNight); ProbeLog.Flush(); }

        private static void RestoreForeignKnives() { ProbeLog.Try("刀改装槽：读档后放回", KnifeSlots.RestoreForeign); ProbeLog.Flush(); }
        private static void PatchKnivesOnShutter() { ProbeLog.Try("刀改装槽：开店补槽", KnifeSlots.OnShutterOpened); ProbeLog.Flush(); }

        private static void RevolverOnLoadInit()
        {
            ProbeLog.Try("左轮导轨：读档前", RevolverRail.OnGameLoadedInit);
            ProbeLog.Try("电击武器电池槽：读档前", ShockSlots.OnGameLoadedInit);
            ProbeLog.Try("刀的改装槽：读档前", KnifeSlots.OnGameLoadedInit);
            ProbeLog.Try("箱子：读档前忘掉留着的物品", LootWindow.ForgetKept);
        }

        private static void ForgetStaleOnLoad() { ProbeLog.Try("读档前：丢下没收尾的夜行", () => RunSession.HomeSteps.Drop("读档")); }

        private static void OnScene(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            bool menu = scene.name == "EmporiumMenu";
            ProbeLog.OnScene(menu);
            if (menu) ProbeLog.Try("回主菜单：丢下没收尾的夜行", () => RunSession.HomeSteps.Drop("回主菜单"));
        }
        private static void ForgetStaleOnNewGame(string scenario) { ProbeLog.Try("新开档：丢下没收尾的夜行", () => RunSession.HomeSteps.Drop("新开档")); }

        public void OnDisable()
        {
            ProbeLog.Section("OnDisable");
            ProbeLog.Try("开局方案：撤下", StartScenarios.Unregister);
            ModHook.OnCreateTooltipLate -= GameBridge.Tooltip;
            ModHook.OnModItemDirectoryInit -= RegisterItems;
            ModHook.OnGameLoadedInit -= RevolverOnLoadInit;
            ModHook.OnGameLoadedLate -= RestoreForeignKnives;
            ModHook.OnShutterOpenedLate -= PatchKnivesOnShutter;
            ModHook.OnGameLoadedInit -= ForgetStaleOnLoad;
            ModHook.OnNewGameStarted -= ForgetStaleOnNewGame;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnScene;
            ModHook.OnNewGameStarted -= Perks.GiveStart;
            ModHook.OnShutterOpenedLate -= ArmOnShutter;
            ModHook.OnGameLoadedLate -= ArmOnLoad;
            ProbeLog.Try("左轮导轨：放回原函数", RevolverRail.Uninstall);
            ProbeLog.Try("电击武器电池槽：放回原函数", ShockSlots.Uninstall);
            ProbeLog.Try("刀的改装槽：放回原函数", KnifeSlots.Uninstall);
            ProbeLog.Try("改键：撤下选项", KeyBinds.Unregister);
            ModHook.OnGoingSleepLate -= OnNight;
            ModHook.OnGoingSleepEarly -= OnSleepWatch;
            ModHook.OnGoingSleepEarly -= CounterGifts.OnCounterClearing;
            ProbeLog.Try("睡觉：撤下日志监听", SleepWatch.Unhook);
            ModHook.OnShutterClosedLate -= RunSession.NoteShutterClosed;
            ModHook.OnLeavingStoreEarly -= RunSession.NoteLeavingStore;
            ModHook.OnLeavingStoreEarly -= CounterGifts.OnCounterClearing;
            ModHook.OnReturningStoreLate -= RunSession.RefundSkippedNight;
            ModHook.OnReturningStoreLate -= RunSession.SettleBackpackMarks;
            ModHook.OnReturningStoreLate -= OnReturnErrCounts;
            ProbeLog.Try("原版报错：撤下监听", ErrorWatch.Unhook);
            ModHook.OnGenerateCustomerEarly -= Mentor.OnGenerateCustomer;
            ModHook.OnGenerateCustomerEarly -= ScarfSeller.OnGenerateCustomer;
            ModHook.OnLootRolled -= ScarfSeller.OnLootRolled;
            ModHook.OnShutterOpenedLate -= Mentor.OnShutterOpened;
            ModHook.OnShutterOpenedLate -= UpdateNotice.OnShutterOpened;
            ModHook.OnGenerateCustomerVeryLate -= SellerAmmo.OnGenerateCustomer;
            ModHook.OnGameLoadedLate -= GunStatsAfterLoad;
            ModHook.OnGameLoadedLate -= LiningOnLoad;
            ModHook.OnGameLoadedLate -= ForeignGunScanTicker.OnGameLoaded;
            ModHook.OnNewGameStarted -= ForeignGunScanTicker.OnNewGame;
            ModHook.OnGameLoadedLate -= BrokenArtOnLoad;
            ModHook.OnGameLoadedLate -= ItemTypesAfterLoad;
            ModHook.OnGameLoadedLate -= MigrateAmmoOnLoad;
            ModHook.OnShutterOpenedLate -= LiningOnShutter;
            ModHook.OnGameLoadedLate -= DragSuspectsOnLoad;
            ModHook.OnShutterOpenedLate -= DragSuspectsOnShutter;
            ProbeLog.Try("拖放：撤掉每帧看松手", DragWatch.Remove);
            ModHook.OnGameLoadedLate -= ModSettingsRefresh;
            ProbeLog.Unhook();
        }

        private static void ModSettingsRefresh() { ProbeLog.Try("模组设置：读档后核对节名", ModSettings.Refresh); }


        private static void MarkAssetsReady(LoadedMod m)
        {
            if (!GameText.MarkReady()) return;
            ProbeLog.Line("[语言] 资源载完，开始取字");
        }

        private static void RegisterItems(ModItemDirectory dir)
        {
            GameText.MarkReady();
            ProbeLog.Try("登过枪的模组有没有关掉", GunRegistry.Refresh);
            ProbeLog.Try("注册弹药", () => ModItems.Register(dir));
            ProbeLog.Try("拆枪给零件", ModItems.RegisterScrap);
            ProbeLog.Try("枪械订单", ModItems.RegisterGunOrders);

            ProbeLog.Try("左轮导轨", () => RevolverRail.OnDirectoryInit(dir));

            ProbeLog.Try("电击武器电池槽", () => ShockSlots.OnDirectoryInit(dir));

            ProbeLog.Try("刀的改装槽", () => KnifeSlots.OnDirectoryInit(dir));

            ProbeLog.Try("更新公告册子", () => UpdateNotice.RegisterItem(dir));
        }


        internal static void PlaceCounters(Vector2? his, Vector2? mine)
        {
            CounterSpots(his, mine);
            EmporiumEntry.Instance.Validate(true);
        }


        internal static void CounterSpots(Vector2? his, Vector2? mine)
        {
            _location.frontCounterPosition = (w, h) => Counters(his, w, h);
            _location.backCounterPosition = (w, h) => Counters(mine, w, h);
        }

        private static Vector2? Counters(Vector2? at, int w, int h)
        {
            if (at == null) return null;
            float k = h / 1080f;
            return new Vector2(w / 2f + (at.Value.x - 960f) * k, -at.Value.y * k);
        }

        private static void RegisterLocation()
        {
            _location = ModHelper.AddAfterhourLocation(
                Id,
                LocationId,
                () => Loc.T("nightrun.entry.location"),
                () => { ProbeLog.Try("地点面板藏不藏", SetPanelMode); ProbeLog.Try("到达", RunSession.Arrive); ProbeLog.Try("衬里：到达", () => LiningArt.ScanCarried("到达夜行地点")); },
                () => ProbeLog.Try("离开", RunSession.HomeSteps.Run),
                BuildPanel,


                imageKey: Id + ":nr_card_entry",
                backgroundKey: Id + ":nr_scene",

                isDiscovered: () =>
                {
                    bool shown = Mentor.StationShown();
                    if (shown) ProbeLog.Try("交通图：今晚不开放", TransitNotice.Sync);
                    return shown;
                });
            ProbeLog.Try("登记交通图的今晚不开放", () => TransitNotice.Register(_location.Id));
            _location.leaveWarning = null;
            SetPanelMode();
            ProbeLog.Line("已注册夜间地点 " + LocationId);
        }







        private static void SetPanelMode()
        {
            if (_location == null) return;
            bool hide = ShouldHidePanel(Dev, DevAutoTest.Active);
            if (!hide)
            {
                _location.panelObject = null;
                return;
            }
            if (_panelStub == null)
            {
                _panelStub = new GameObject("nightrun_no_location_panel");
                Object.DontDestroyOnLoad(_panelStub);
                _panelStub.SetActive(false);
                ProbeLog.Line("[地点面板] 建了顶替用的空物件，原版小窗不会出现" + (Dev ? "（无人测试，照发布版）" : ""));
            }
            _location.panelObject = _panelStub;
            PanelWindow = null;
        }

        private static void BuildPanel(CustomUIBuilder builder)
        {
            ProbeLog.Try("地点面板", () =>
            {
                var els = new System.Collections.Generic.List<CustomUIElement>();

                builder.AddLabel("夜行", "nr_panel_note");
                els.Add(builder.Last);

                builder.AddButton("重新打开战斗窗口", () => ProbeLog.Try("重开战斗窗口", RunSession.ReopenWindow), "nr_panel_reopen");
                els.Add(builder.Last);


                if (Dev) { builder.AddButton("开发工具（开发）", () => ProbeLog.Try("开发工具", DevJump.Open), "nr_panel_jump"); els.Add(builder.Last); }
                CustomUIWindow w = builder.GetWindow();
                PanelWindow = w;
                if (ShouldHidePanel(Dev, DevAutoTest.Active))
                {

                    ProbeLog.Line("!! [地点面板] 该藏的小窗还是建了（顶替用的空物件没接上），马上藏掉");
                    ModHelper.Delay(Id, 0.05f, () => ProbeLog.Try("藏地点面板", () => { if (w != null && w.IsAlive) w.Hide(); }));
                    return;
                }

                ModHelper.Delay(Id, 0.3f, () => { ProbeLog.Try("地点面板撑高", () => FitPanel(w, els)); ProbeLog.Flush(); });
            });
        }





        private static void FitPanel(CustomUIWindow w, System.Collections.Generic.List<CustomUIElement> els)
        {
            if (w == null || !w.IsAlive) return;
            CustomUIElement back = w.Get("afterhour_return_action");
            if (back != null) els.Add(back);
            ProbeLog.Line("[地点面板] 窗口 " + (w.Rect != null ? w.Rect.rect.size.ToString() : "?") + "，返回按钮" + (back != null ? "找到了" : "没找到"));
            foreach (CustomUIElement e in els)
            {
                if (e == null || !e.IsAlive || e.text == null || e.Rect == null) continue;
                float need = Mathf.Ceil(e.text.preferredHeight) + 8f, have = e.Rect.rect.height;
                ProbeLog.Line("[地点面板]   " + e.id + "：字高 " + e.text.preferredHeight + "，字号 " + e.text.fontSize + "，格子 " + e.Rect.rect.size);
                if (need > have) e.SetPreferredSize(0f, need);
            }
            if (w.Rect != null) CustomUIBuilder.RebuildLayout(w.Rect);
            ProbeLog.Line("[地点面板] 撑高后窗口 " + (w.Rect != null ? w.Rect.rect.size.ToString() : "?"));
        }
    }
}
