using System;
using NightRun.Rules;

namespace NightRun
{





















    internal static class ModSettings
    {

        internal sealed class SettingsPage
        {
            internal readonly string Section, TextKey;
            internal SettingsPage(string section, string textKey) { Section = section; TextKey = textKey; }
        }
        private static readonly SettingsPage
            Combat = new SettingsPage("Combat", "nightrun.modcfg.page_combat"),
            Visuals = new SettingsPage("Visuals", "nightrun.modcfg.page_visuals"),
            Sound = new SettingsPage("Sound", "nightrun.modcfg.page_sound"),
            Interface = new SettingsPage("Interface", "nightrun.modcfg.page_interface"),
            Rules = new SettingsPage("Rules", "nightrun.modcfg.page_rules"),
            Loot = new SettingsPage("Loot", "nightrun.modcfg.page_loot");
        internal static readonly SettingsPage NewItems = new SettingsPage("New Items", "nightrun.modcfg.page_new_items");

        internal static readonly SettingsPage[] Pages = { Combat, Visuals, Sound, Interface, Rules, NewItems, Loot };

        private const string KeepBagKey = "keep_bag_open";

        private const string AnyExtractKey = "any_time_extract";

        private const string CarryBayKey = "carry_storage_bay";
        private const string SkipRevealKey = "skip_reveal";

        private const string NoFakesKey = "no_fakes";
        private static ConfigEntry<bool> _noFakes;

        private const string GunPanelKey = "gun_panel_open";
        private static ConfigEntry<bool> _gunPanel;

        private const string ResetGearKey = "reset_gear_window";
        private static ConfigEntry<bool> _resetGear;
        private const string StartBurstKey = "start_burst";

        private const string PinDetailKey = "pin_detail", PinDetailNightKey = "pin_detail_night";
        private const string GroundLossKey = "ground_loss_pct";
        private const string RepGainKey = "rep_gain_max", RepLossKey = "rep_loss_max", CartelFreeKey = "cartel_no_rep_loss";

        internal const int RepCapMin = 0, RepCapMax = 100;
        private const string ShakeKey = "screen_shake", FlashKey = "flash_fx", ShoulderKey = "shoulder_cam", QuickViewKey = "shoulder_cam_quick";

        private const string OwnPrizesKey = "own_prizes", OwnGunsKey = "own_guns";
        private static ConfigEntry<bool> _ownGuns;

        private const string FestivalKey = "festival_content", FestivalAnyKey = "festival_any_date";
        private static ConfigEntry<bool> _festival, _festivalAny;


        private const string CaliberOverrideKey = "caliber_override";
        private static ConfigEntry<string> _caliberOverride;
        private static string _caliberOverrideText;
        private static CaliberOverrides _caliberOverrideParsed = CaliberOverrides.Empty;


        public static CaliberOverrides CaliberOverride
        {
            get
            {
                string text;
                try { text = CaliberOverrideText; }
                catch (Exception) { return CaliberOverrides.Empty; }
                if (text == _caliberOverrideText) return _caliberOverrideParsed;
                _caliberOverrideText = text;
                _caliberOverrideParsed = CaliberOverrides.Parse(text);
                ProbeLog.Line("[设置] 换口径：\"" + text + "\" → 按枪 " + _caliberOverrideParsed.ById.Count + " 条、按口径 " + _caliberOverrideParsed.ByCaliber.Count + " 条"
                    + (_caliberOverrideParsed.Bad.Count > 0 ? "，读不懂跳过：" + string.Join(" | ", _caliberOverrideParsed.Bad.ToArray()) : ""));
                return _caliberOverrideParsed;
            }
        }


        public static string CaliberOverrideText { get { return _caliberOverride == null ? "" : (_caliberOverride.Value ?? ""); } }

        private const string MusicKey = "night_music";
        private const string MusicOverRadioKey = "music_over_radio";


        private const string AutoEndKey = "auto_end_turn", DoubleSpaceKey = "double_space_end";
        private static ConfigEntry<bool> _autoEnd, _doubleSpace;


        public static bool AutoEndTurn { get { return _autoEnd != null && _autoEnd.Value; } }


        public static bool DoubleSpaceEnd { get { return _doubleSpace != null && _doubleSpace.Value; } }

        private const string IntentCardsKey = "intent_cards";
        private const string IntroStepKey = "intro_step";
        private const string PonderHintKey = "ponder_hint";
        private const string LearnCardsKey = "learn_cards";
        private const string HoverSoundKey = "hover_sound";

        private static ConfigEntry<bool> _keepBag, _anyExtract, _skipReveal, _shake, _flash, _music, _hoverSound, _ponderHint, _learnCards, _intentCards, _introStep, _ownPrizes, _cartelFree, _startBurst;
        private static ConfigEntry<bool> _carryBay, _musicOverRadio;

        private static ConfigEntry<string> _shoulder, _quickView;
        private static readonly string[] ShoulderChoices = Enum.GetNames(typeof(ShoulderMode)), QuickViews = { "Shoulder", "High" };
        private static ConfigEntry<bool> _pinDetail, _pinDetailNight;
        private static ConfigEntry<int> _groundLoss, _repGain, _repLoss;

        private static readonly System.Collections.Generic.Dictionary<string, ConfigEntry<int>> _lootMult = new System.Collections.Generic.Dictionary<string, ConfigEntry<int>>();


        private static readonly System.Collections.Generic.Dictionary<string, ConfigEntry<int>> _countMult = new System.Collections.Generic.Dictionary<string, ConfigEntry<int>>();


        public static int GroundLossPct(int fallback)
        {
            try { return _groundLoss == null ? fallback : Math.Max(0, Math.Min(100, _groundLoss.Value)); }
            catch (Exception) { return fallback; }
        }


        public static int RepGainMax()
        {
            int d = new RulesConfig().RepTripGainMax;
            try { return _repGain == null ? d : ClampRep(_repGain.Value); }
            catch (Exception) { return d; }
        }


        public static int RepLossMax()
        {
            int d = -new RulesConfig().RepTripMax;
            try { return _repLoss == null ? d : ClampRep(_repLoss.Value); }
            catch (Exception) { return d; }
        }


        public static bool CartelNoRepLoss
        {
            get
            {
                try { return _cartelFree != null && _cartelFree.Value; }
                catch (Exception) { return false; }
            }
        }

        private static int ClampRep(int v) { return Math.Max(RepCapMin, Math.Min(RepCapMax, v)); }





        public static int LootValuePct(string siteId)
        {
            ConfigEntry<int> e;
            if (siteId == null || !_lootMult.TryGetValue(siteId, out e) || e == null) return 100;
            try { return ClampLoot(e.Value); }
            catch (Exception) { return 100; }
        }


        public static int LootCountPct(string siteId)
        {
            ConfigEntry<int> e;
            if (siteId == null || !_countMult.TryGetValue(siteId, out e) || e == null) return 100;
            try { return ClampLoot(e.Value); }
            catch (Exception) { return 100; }
        }


        internal const int LootMinPct = 25, LootMaxPct = 300, LootDefaultPct = 100;

        private static int ClampLoot(int pct) { return Math.Max(LootMinPct, Math.Min(LootMaxPct, pct)); }


        private static string LootKey(string siteId) { return "loot_mult_" + ShortId(siteId); }

        private static string CountKey(string siteId) { return "loot_count_" + ShortId(siteId); }
        private static string ShortId(string siteId)
        {
            return siteId.StartsWith(NightRunMod.Id + ".") ? siteId.Substring(NightRunMod.Id.Length + 1) : siteId;
        }


        public static bool AnyTimeExtract
        {
            get
            {
                try { return _anyExtract != null && _anyExtract.Value; }
                catch (Exception) { return false; }
            }
        }


        public static bool NoFakes { get { return _noFakes != null && _noFakes.Value; } }


        public static bool CarryStorageBay
        {
            get
            {
                try { return _carryBay != null && _carryBay.Value; }
                catch (Exception) { return false; }
            }
        }





        public static bool DetailPinned
        {
            get
            {
                try { return (_pinDetail != null && _pinDetail.Value) || (RunSession.Active && _pinDetailNight != null && _pinDetailNight.Value); }
                catch (Exception) { return false; }
            }
        }


        public static int GunStartMode()
        {
            try { return _startBurst != null && _startBurst.Value ? (int)FireMode.Burst : RulesConfig.GunStartModeDefault; }
            catch (Exception) { return RulesConfig.GunStartModeDefault; }
        }

        private static void OnStartBurst(bool on)
        {
            RunSession.Config.GunStartMode = GunStartMode();
            ProbeLog.Line("[模组设置] 默认连发 改成 " + (on ? "开" : "关"));
            ProbeLog.Flush();
        }


        public static bool SkipReveal
        {
            get
            {
                try { return _skipReveal != null && _skipReveal.Value; }
                catch (Exception) { return false; }
            }
        }


        public static bool GunPanelOpen
        {
            get
            {
                try { return _gunPanel != null && _gunPanel.Value; }
                catch (Exception) { return false; }
            }
        }


        public static ShoulderMode Shoulder { get { return _shoulder == null ? ShoulderMode.Auto : (ShoulderMode)Array.IndexOf(ShoulderChoices, _shoulder.Value); } }
        public static bool ShoulderCam { get { return Shoulder != ShoulderMode.Off; } }


        public static bool QuickHigh { get { return _quickView != null && _quickView.Value == QuickViews[1]; } }


        internal static System.Collections.Generic.List<string> ChoiceText(ConfigEntry e)
        {
            return new System.Collections.Generic.List<string>(Array.ConvertAll(e.Choices, c => Loc.T("nightrun.modcfg." + e.Key + "_opt_" + c.ToLowerInvariant())));
        }


        public static bool ScreenShake
        {
            get
            {
                try { return _shake == null || _shake.Value; }
                catch (Exception) { return true; }
            }
        }


        public static bool FlashFx
        {
            get
            {
                try { return _flash == null || _flash.Value; }
                catch (Exception) { return true; }
            }
        }


        public static bool NightMusic
        {
            get
            {
                try { return _music == null || _music.Value; }
                catch (Exception) { return true; }
            }
        }


        public static bool MusicOverRadio
        {
            get
            {
                try { return _musicOverRadio != null && _musicOverRadio.Value; }
                catch (Exception) { return false; }
            }
        }


        public static bool IntentCards
        {
            get
            {
                try { return _intentCards == null || _intentCards.Value; }
                catch (Exception) { return true; }
            }
        }


        public static bool IntroStep
        {
            get
            {
                try { return _introStep != null && _introStep.Value; }
                catch (Exception) { return false; }
            }
        }


        public static bool PonderHint { get { return _ponderHint == null || _ponderHint.Value; } }


        public static bool LearnCards { get { return _learnCards != null ? _learnCards.Value : !Learn.OffBefore; } }


        public static bool HoverSound
        {
            get
            {
                try { return _hoverSound == null || _hoverSound.Value; }
                catch (Exception) { return true; }
            }
        }





        public static bool OwnPrizes
        {
            get
            {
                try { return _ownPrizes == null || _ownPrizes.Value; }
                catch (Exception) { return true; }
            }
        }


        public static bool FestivalContent
        {
            get
            {
                try { return _festival == null || _festival.Value; }
                catch (Exception) { return true; }
            }
        }


        public static bool FestivalAnyDate
        {
            get
            {
                try { return _festivalAny != null && _festivalAny.Value; }
                catch (Exception) { return false; }
            }
        }





        public static bool OwnGuns
        {
            get
            {
                try { return _ownGuns == null || _ownGuns.Value; }
                catch (Exception) { return true; }
            }
        }


        public static void Register()
        {
            if (_keepBag != null) return;
            ModConfig cfg = ModConfig.For(NightRunMod.Id);

            _startBurst = cfg.Define(StartBurstKey, false, Combat.Section, () => Loc.T("nightrun.modcfg.start_burst"), () => Loc.T("nightrun.modcfg.start_burst_tip"));
            _autoEnd = cfg.Define(AutoEndKey, false, Combat.Section, () => Loc.T("nightrun.modcfg.auto_end_turn"), () => Loc.T("nightrun.modcfg.auto_end_turn_tip"));
            _doubleSpace = cfg.Define(DoubleSpaceKey, false, Combat.Section, () => Loc.T("nightrun.modcfg.double_space_end"), () => Loc.T("nightrun.modcfg.double_space_end_tip"));
            _intentCards = cfg.Define(IntentCardsKey, true, Combat.Section, () => Loc.T("nightrun.modcfg.intent_cards"), () => Loc.T("nightrun.modcfg.intent_cards_tip"));
            _introStep = cfg.Define(IntroStepKey, false, Combat.Section, () => Loc.T("nightrun.modcfg.intro_step"), () => Loc.T("nightrun.modcfg.intro_step_tip"));


            string shoulderWas = cfg.Define(ShoulderKey, "", Visuals.Section, null).Value;
            _shoulder = cfg.Define(ShoulderKey, ShoulderMode.Auto.ToString(), Visuals.Section, () => Loc.T("nightrun.modcfg.shoulder_cam"), ShoulderChoices, () => Loc.T("nightrun.modcfg.shoulder_cam_tip"));
            _quickView = cfg.Define(QuickViewKey, QuickViews[0], Visuals.Section, () => Loc.T("nightrun.modcfg.shoulder_cam_quick"), QuickViews, () => Loc.T("nightrun.modcfg.shoulder_cam_quick_tip"));
            _shake = cfg.Define(ShakeKey, true, Visuals.Section, () => Loc.T("nightrun.modcfg.screen_shake"), () => Loc.T("nightrun.modcfg.screen_shake_tip"));
            _flash = cfg.Define(FlashKey, true, Visuals.Section, () => Loc.T("nightrun.modcfg.flash_fx"), () => Loc.T("nightrun.modcfg.flash_fx_tip"));

            _music = cfg.Define(MusicKey, true, Sound.Section, () => Loc.T("nightrun.modcfg.night_music"), () => Loc.T("nightrun.modcfg.night_music_tip"));
            _musicOverRadio = cfg.Define(MusicOverRadioKey, false, Sound.Section, () => Loc.T("nightrun.modcfg.music_over_radio"), () => Loc.T("nightrun.modcfg.music_over_radio_tip"));
            _hoverSound = cfg.Define(HoverSoundKey, true, Sound.Section, () => Loc.T("nightrun.modcfg.hover_sound"), () => Loc.T("nightrun.modcfg.hover_sound_tip"));

            _keepBag = cfg.Define(KeepBagKey, false, Interface.Section, () => Loc.T("nightrun.modcfg.keep_bag"), () => Loc.T("nightrun.modcfg.keep_bag_tip"));
            _pinDetail = cfg.Define(PinDetailKey, false, Interface.Section, () => Loc.T("nightrun.modcfg.pin_detail"), () => Loc.T("nightrun.modcfg.pin_detail_tip"));
            _pinDetailNight = cfg.Define(PinDetailNightKey, false, Interface.Section, () => Loc.T("nightrun.modcfg.pin_detail_night"), () => Loc.T("nightrun.modcfg.pin_detail_night_tip"));
            _gunPanel = cfg.Define(GunPanelKey, false, Interface.Section, () => Loc.T("nightrun.modcfg.gun_panel"), () => Loc.T("nightrun.modcfg.gun_panel_tip"));
            _skipReveal = cfg.Define(SkipRevealKey, false, Interface.Section, () => Loc.T("nightrun.modcfg.skip_reveal"), () => Loc.T("nightrun.modcfg.skip_reveal_tip"));
            _ponderHint = cfg.Define(PonderHintKey, true, Interface.Section, () => Loc.T("nightrun.modcfg.ponder_hint"), () => Loc.T("nightrun.modcfg.ponder_hint_tip"));
            _learnCards = cfg.Define(LearnCardsKey, !Learn.OffBefore, Interface.Section, () => Loc.T("nightrun.modcfg.learn_cards"), () => Loc.T("nightrun.modcfg.learn_cards_tip"));
            _resetGear = cfg.Define(ResetGearKey, false, Interface.Section, () => Loc.T("nightrun.modcfg.reset_gear"), () => Loc.T("nightrun.modcfg.reset_gear_tip"));



            _anyExtract = cfg.Define(AnyExtractKey, false, Rules.Section, () => Loc.T("nightrun.modcfg.any_extract"), () => Loc.T("nightrun.modcfg.any_extract_tip"));
            _carryBay = cfg.Define(CarryBayKey, false, Rules.Section, () => Loc.T("nightrun.modcfg.carry_bay"), () => Loc.T("nightrun.modcfg.carry_bay_tip"));
            _noFakes = cfg.Define(NoFakesKey, false, Rules.Section, () => Loc.T("nightrun.modcfg.no_fakes"), () => Loc.T("nightrun.modcfg.no_fakes_tip"));
            _groundLoss = cfg.Define(GroundLossKey, new RulesConfig().GroundLossPct, Rules.Section, () => Loc.T("nightrun.modcfg.ground_loss"), null, null, () => Loc.T("nightrun.modcfg.ground_loss_tip"));
            _repGain = cfg.Define(RepGainKey, new RulesConfig().RepTripGainMax, Rules.Section, () => Loc.T("nightrun.modcfg.rep_gain"), null, null, () => Loc.T("nightrun.modcfg.rep_gain_tip"));
            _repLoss = cfg.Define(RepLossKey, -new RulesConfig().RepTripMax, Rules.Section, () => Loc.T("nightrun.modcfg.rep_loss"), null, null, () => Loc.T("nightrun.modcfg.rep_loss_tip"));
            _cartelFree = cfg.Define(CartelFreeKey, false, Rules.Section, () => Loc.T("nightrun.modcfg.cartel_no_rep_loss"), () => Loc.T("nightrun.modcfg.cartel_no_rep_loss_tip"));
            _caliberOverride = cfg.Define(CaliberOverrideKey, "", Rules.Section, () => Loc.T("nightrun.modcfg.caliber_override"), null, () => Loc.T("nightrun.modcfg.caliber_override_tip"));

            _ownPrizes = cfg.Define(OwnPrizesKey, true, NewItems.Section, () => Loc.T("nightrun.modcfg.own_prizes"), () => Loc.T("nightrun.modcfg.own_prizes_tip"));
            _ownGuns = cfg.Define(OwnGunsKey, true, NewItems.Section, () => Loc.T("nightrun.modcfg.own_guns"), () => Loc.T("nightrun.modcfg.own_guns_tip"));
            _festival = cfg.Define(FestivalKey, true, NewItems.Section, () => Loc.T("nightrun.modcfg.festival"), () => Loc.T("nightrun.modcfg.festival_tip"));
            _festivalAny = cfg.Define(FestivalAnyKey, false, NewItems.Section, () => Loc.T("nightrun.modcfg.festival_any"), () => Loc.T("nightrun.modcfg.festival_any_tip"));


            var loot = new System.Text.StringBuilder();
            foreach (SiteDef s in Sites.Own)
            {
                string id = s.Id;
                ConfigEntry<int> e = cfg.Define(LootKey(id), LootDefaultPct, Loot.Section, () => Loc.T("nightrun.modcfg.loot_mult", Sites.NameOf(id)), null, null, () => Loc.T("nightrun.modcfg.loot_mult_tip"));
                e.OnChanged += pct => OnLootMult(id, pct);
                _lootMult[id] = e;
                loot.Append("，").Append(id).Append(" 掉落倍率 ").Append(e.Value).Append('%');

                ConfigEntry<int> n = cfg.Define(CountKey(id), LootDefaultPct, Loot.Section, () => Loc.T("nightrun.modcfg.loot_count", Sites.NameOf(id)), null, null, () => Loc.T("nightrun.modcfg.loot_count_tip"));
                n.OnChanged += pct => OnCountMult(id, pct);
                _countMult[id] = n;
                loot.Append("，件数倍率 ").Append(n.Value).Append('%');
            }
            if (shoulderWas == "false") _shoulder.Set(ShoulderMode.Off.ToString());
            SyncKeepBag();
            _keepBag.OnChanged += OnKeepBag;
            _resetGear.OnChanged += OnResetGear;
            _ownPrizes.OnChanged += OnOwnPrizes;
            _ownGuns.OnChanged += OnOwnGuns;
            _caliberOverride.OnChanged += text => ModApi.RulesSettingsChanged();
            RunSession.Config.OwnGuns = OwnGuns;
            _skipReveal.OnChanged += OnSkipReveal;
            _startBurst.OnChanged += OnStartBurst;
            RunSession.Config.GunStartMode = GunStartMode();
            _groundLoss.OnChanged += OnGroundLoss;
            _repGain.OnChanged += OnRepGain;
            _repLoss.OnChanged += OnRepLoss;
            _cartelFree.OnChanged += OnCartelFree;
            ProbeLog.Line("[模组设置] 登记了 " + cfg.Entries.Count + " 项：常开背包 " + (_keepBag.Value ? "开" : "关") + "（options.txt 收起背包 " + (BagDock.Setting ? "开" : "关") + "），随时撤离 " + (_anyExtract.Value ? "开" : "关") + "，跳过揭晓 " + (_skipReveal.Value ? "开" : "关")
                + "，画面震动 " + (_shake.Value ? "开" : "关") + "，闪光 " + (_flash.Value ? "开" : "关") + "，越肩镜头 " + _shoulder.Value + "，快速镜头视角 " + _quickView.Value + "，夜行配乐 " + (_music.Value ? "开" : "关") + "，磁带播放时仍放 " + (_musicOverRadio.Value ? "开" : "关") +"，鼠标指向音效 " + (_hoverSound.Value ? "开" : "关") + "，自制头奖 " + (_ownPrizes.Value ? "开" : "关") + "，地面物品丢失几率 " + _groundLoss.Value + "%"
                + "，默认连发 " + (_startBurst.Value ? "开" : "关") + "，常开明细 " + (_pinDetail.Value ? "开" : "关") + "，夜行时常开明细 " + (_pinDetailNight.Value ? "开" : "关")
                + "，一趟最多加 " + _repGain.Value + "，一趟最多扣 " + _repLoss.Value + "，袭击卡特尔不损失声望 " + (_cartelFree.Value ? "开" : "关") + "，节日内容 " + (_festival.Value ? "开" : "关") + "，不看日期 " + (_festivalAny.Value ? "开" : "关") + "，携带储藏区 " + (_carryBay.Value ? "开" : "关") + "，真假一眼可辨 " + (NoFakes ? "开" : "关") + "，默认打开枪械属性 " + (_gunPanel.Value ? "开" : "关") + "，自动结束回合 " + (_autoEnd.Value ? "开" : "关") + "，双击空格结束回合 " + (_doubleSpace.Value ? "开" : "关") + "，换口径 \"" + _caliberOverride.Value + "\"" + loot);
        }


        public static void SyncKeepBag()
        {
            if (_keepBag == null) return;
            bool want = !BagDock.Setting;
            if (_keepBag.Value == want) return;
            _keepBag.OnChanged -= OnKeepBag;
            try { _keepBag.Set(want); }
            finally { _keepBag.OnChanged += OnKeepBag; }
        }

        private static void OnKeepBag(bool keep)
        {
            ProbeLog.Try("模组设置：常开背包", () =>
            {
                ProbeLog.Line("[模组设置] 常开背包 改成 " + (keep ? "开" : "关"));
                BagDock.SetSetting(!keep);
            });
        }

        private static void OnResetGear(bool on)
        {
            if (!on) return;
            ProbeLog.Try("模组设置：重置装备窗口位置", () =>
            {
                GearDrag.Reset();
                _resetGear.OnChanged -= OnResetGear;
                try { _resetGear.Set(false); }
                finally { _resetGear.OnChanged += OnResetGear; }
            });
        }


        internal static bool DevResetGear() { if (_resetGear == null) return false; _resetGear.Set(true); return true; }

        private static void OnSkipReveal(bool on)
        {
            ProbeLog.Line("[模组设置] 跳过揭晓 改成 " + (on ? "开" : "关"));
            ProbeLog.Flush();
        }

        private static void OnOwnGuns(bool on)
        {
            RunSession.Config.OwnGuns = on;
            ProbeLog.Line("[模组设置] 我们的枪 改成 " + (on ? "开" : "关"));
            ProbeLog.Try("枪械订单", () => ModItems.RegisterGunOrders(on));
            ModApi.RulesSettingsChanged();
            ProbeLog.Flush();
        }

        private static void OnOwnPrizes(bool on)
        {
            ProbeLog.Line("[模组设置] 自制头奖 改成 " + (on ? "开" : "关"));
            ProbeLog.Flush();
        }

        private static void OnGroundLoss(int pct)
        {
            int ok = Math.Max(0, Math.Min(100, pct));
            if (ok != pct && _groundLoss != null)
            {
                ProbeLog.Line("[模组设置] 地面物品丢失几率 填了 " + pct + "%，超出 0–100，改成 " + ok + "%");
                _groundLoss.Set(ok);
                return;
            }
            ProbeLog.Line("[模组设置] 地面物品丢失几率 改成 " + pct + "%");
            ProbeLog.Flush();
        }

        private static void OnCartelFree(bool on)
        {
            ProbeLog.Line("[模组设置] 袭击卡特尔不损失声望 改成 " + (on ? "开" : "关") + "（下一趟起算）");
            ProbeLog.Flush();
        }

        private static void OnRepGain(int v) { OnRepCap(_repGain, "一趟最多加", v); }
        private static void OnRepLoss(int v) { OnRepCap(_repLoss, "一趟最多扣", v); }


        private static void OnRepCap(ConfigEntry<int> e, string name, int v)
        {
            int ok = ClampRep(v);
            if (ok != v && e != null)
            {
                ProbeLog.Line("[模组设置] " + name + " 填了 " + v + "，超出 " + RepCapMin + "–" + RepCapMax + "，改成 " + ok);
                e.Set(ok);
                return;
            }
            ProbeLog.Line("[模组设置] " + name + " 改成 " + v + "（下一趟起算）");
            ProbeLog.Flush();
        }

        private static void OnLootMult(string siteId, int pct)
        {
            int ok = ClampLoot(pct);
            ConfigEntry<int> e;
            if (ok != pct && _lootMult.TryGetValue(siteId, out e) && e != null)
            {
                ProbeLog.Line("[模组设置] " + Sites.NameOf(siteId) + " 掉落倍率 填了 " + pct + "%，超出 " + LootMinPct + "–" + LootMaxPct + "，改成 " + ok + "%");
                e.Set(ok);
                return;
            }
            ProbeLog.Line("[模组设置] " + Sites.NameOf(siteId) + " 掉落倍率 改成 " + pct + "%");
            ProbeLog.Flush();
        }

        private static void OnCountMult(string siteId, int pct)
        {
            int ok = ClampLoot(pct);
            ConfigEntry<int> e;
            if (ok != pct && _countMult.TryGetValue(siteId, out e) && e != null)
            {
                ProbeLog.Line("[模组设置] " + Sites.NameOf(siteId) + " 每箱件数倍率 填了 " + pct + "%，超出 " + LootMinPct + "–" + LootMaxPct + "，改成 " + ok + "%");
                e.Set(ok);
                return;
            }
            ProbeLog.Line("[模组设置] " + Sites.NameOf(siteId) + " 每箱件数倍率 改成 " + pct + "%");
            ProbeLog.Flush();
        }


        internal static string DevNote()
        {
            var loot = new System.Text.StringBuilder();
            foreach (var kv in _lootMult) loot.Append(' ').Append(LootKey(kv.Key)).Append('=').Append(LootValuePct(kv.Key));
            foreach (var kv in _countMult) loot.Append(' ').Append(CountKey(kv.Key)).Append('=').Append(LootCountPct(kv.Key));
            return "pin_detail=" + (_pinDetail != null && _pinDetail.Value ? "1" : "0") + " pin_detail_night=" + (_pinDetailNight != null && _pinDetailNight.Value ? "1" : "0") + " keep_bag=" + (_keepBag != null && _keepBag.Value ? "1" : "0") + " skip_reveal=" + (SkipReveal ? "1" : "0") + " gun_panel=" + (GunPanelOpen ? "1" : "0") + " ground_loss=" + GroundLossPct(-1) + " rep_gain=" + RepGainMax() + " rep_loss=" + RepLossMax() + " cartel_free=" + (CartelNoRepLoss ? "1" : "0") + loot;
        }


        internal static int DevSetLootMult(string siteId, int pct)
        {
            ConfigEntry<int> e;
            if (siteId == null || !_lootMult.TryGetValue(siteId, out e) || e == null) return -1;
            int was = e.Value;
            e.Set(pct);
            return was;
        }


        internal static int DevSetCountMult(string siteId, int pct)
        {
            ConfigEntry<int> e;
            if (siteId == null || !_countMult.TryGetValue(siteId, out e) || e == null) return -1;
            int was = e.Value;
            e.Set(pct);
            return was;
        }


        internal static int DevSetGroundLoss(int pct)
        {
            if (_groundLoss == null) return -1;
            int was = _groundLoss.Value;
            _groundLoss.Set(pct);
            return was;
        }


        internal static int[] DevSetRepCaps(int gain, int loss)
        {
            if (_repGain == null || _repLoss == null) return null;
            var was = new[] { _repGain.Value, _repLoss.Value };
            _repGain.Set(gain);
            _repLoss.Set(loss);
            return was;
        }



        internal static string DevSetCaliberOverride(string text)
        {
            if (_caliberOverride == null) return null;
            string old = _caliberOverride.Value ?? "";
            _caliberOverride.Set(text ?? "");
            return old;
        }


        internal static bool[] DevSetPinDetail(bool always, bool night)
        {
            if (_pinDetail == null || _pinDetailNight == null) return null;
            var was = new[] { _pinDetail.Value, _pinDetailNight.Value };
            _pinDetail.Set(always);
            _pinDetailNight.Set(night);
            return was;
        }


        internal static bool DevSetGunPanel(bool on)
        {
            if (_gunPanel == null) return false;
            _gunPanel.Set(on);
            return true;
        }
        internal static bool DevSetShoulder(ShoulderMode mode)
        {
            if (_shoulder == null) return false;
            _shoulder.Set(mode.ToString());
            return true;
        }

        internal static bool DevSetQuickHigh(bool high)
        {
            if (_quickView == null) return false;
            _quickView.Set(QuickViews[high ? 1 : 0]);
            return true;
        }

        internal static bool DevSetSkip(bool on)
        {
            if (_skipReveal == null) return false;
            _skipReveal.Set(on);
            return true;
        }


        internal static bool DevSetStartBurst(bool on)
        {
            if (_startBurst == null) return false;
            _startBurst.Set(on);
            return true;
        }


        internal static bool? DevSetOwnPrizes(bool on)
        {
            if (_ownPrizes == null) return null;
            bool was = _ownPrizes.Value;
            _ownPrizes.Set(on);
            return was;
        }


        internal static bool? DevSetOwnGuns(bool on)
        {
            if (_ownGuns == null) return null;
            bool was = _ownGuns.Value;
            _ownGuns.Set(on);
            RunSession.Config.OwnGuns = on;
            return was;
        }


        internal static bool DevSetAnyTime(bool on)
        {
            if (_anyExtract == null) return false;
            bool was = _anyExtract.Value;
            _anyExtract.Set(on);
            return was;
        }



        internal static bool? DevSetMusicOverRadio(bool on)
        {
            if (_musicOverRadio == null) return null;
            bool was = _musicOverRadio.Value;
            _musicOverRadio.Set(on);
            return was;
        }

        internal static bool DevSetFeel(bool shake, bool flash)
        {
            if (_shake == null || _flash == null) return false;
            _shake.Set(shake);
            _flash.Set(flash);
            return true;
        }
    }
}
