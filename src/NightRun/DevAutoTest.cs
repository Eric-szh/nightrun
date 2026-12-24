#if !NR_RELEASE
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{

    internal class AutoTestTicker : MonoBehaviour
    {
        private void Update()
        {
            bool keep = false;
            ProbeLog.Try("无人测试：每帧", () => keep = DevAutoTest.Tick());
            if (!keep) Destroy(gameObject);
        }
    }































    internal static class DevAutoTest
    {
        public const string RequestFile = "autotest_request.txt";
        public const string StatusFile = "autotest_status.txt";
        public const string NextFile = "autotest_next.txt";
        private const long MaxAgeSeconds = 300;



        public const float StepLimit = 60f, MenuLimit = 120f, LoadLimit = 180f, TravelLimit = 120f, TotalLimit = 1800f;

        public const int PreSteps = 3;

        public static bool Active { get; private set; }
        private static string _suite = "exp";

        public static string Suite { get { return _suite; } }

        private static bool _english;

        private static bool _sound;

        private static bool _fast;

        public static bool Fast { get { return Active && _fast; } }
        private static bool _loadAsked, _started, _halted, _finished;
        private static float _bootAt = -1f, _menuAt = -1f;


        private static int _stepN, _stepM;
        private static string _stepTag;
        private static string _stepName = "", _stepWhat = "", _stepHint = "";
        private static float _stepAt = -1f, _stepLimit = StepLimit;
        private const float LongFrame = 2f;
        private static float _frameAt = -1f;


        private static int _winW, _winH, _winTries;
        private static float _winCheckAt = -10f, _winApplyAt = -10f;


        private static int _switch, _suiteNo = 1;
        private static bool _returnAsked;
        private static float _returnAt;
        private static bool _returnStale;
        private static float _nextPollAt = -10f, _inShopAt = -1f;


        public static void Boot()
        {
            if (!NightRunMod.Dev) return;
            string req = null;
            try
            {
                if (!ModHelper.ModDataFileExists(NightRunMod.Id, RequestFile)) return;
                req = ModHelper.ReadModDataFileText(NightRunMod.Id, RequestFile);
                ModHelper.DeleteModDataFile(NightRunMod.Id, RequestFile);
            }
            catch (System.Exception e)
            {
                ProbeLog.Line("!! [无人测试] 读请求文件失败: " + e.GetType().Name + ": " + e.Message);
                return;
            }
            if (string.IsNullOrEmpty(req)) return;
            string[] parts = req.Trim().Split('|');
            long written;
            long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (parts.Length < 1 || !long.TryParse(parts[0], out written) || now - written > MaxAgeSeconds || written - now > 60)
            {
                ProbeLog.Line("[无人测试] 请求文件过期或看不懂，不进入无人测试：" + req.Trim());
                return;
            }
            if (parts.Length > 1 && parts[1].Trim() != "") _suite = parts[1].Trim();





            bool clean;
            _suite = StripTags(_suite, out _english, out _sound, out clean);
            if (clean) AutoTestOverlay.ForceHidden = true;
            if (_english)
            {

                ProbeLog.Try("无人测试：语言补丁", DevLocalePatch.On);
            }
            int w, h;
            if (parts.Length > 3 && int.TryParse(parts[2], out w) && int.TryParse(parts[3], out h) && w >= 320 && h >= 180) { _winW = w; _winH = h; }
            _fast = parts.Length > 4 && parts[4].Trim() == "fast";
            Active = true;
            Application.runInBackground = true;
            ProbeLog.Section("无人测试：收到请求，一组 " + _suite + "，" + (now - written) + " 秒前写的"
                + (_winW > 0 ? "，窗口 " + _winW + "×" + _winH : "，窗口不管") + (_sound ? "，不静音（@sound）" : "")
                + (_fast ? "，快跑（不截图）" : "，原速（截图）"));
            Status("boot", "收到请求");
            ProbeLog.Flush();



            var go = new GameObject("nightrun_autotest");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<AutoTestTicker>();
            Step(1, 0, "等主菜单", MenuLimit, "主菜单没出来（MainMenuUIController 或 NewGameData 一直是空）");


            _frameAt = Time.realtimeSinceStartup;
            ProbeLog.Line("[无人测试] 每帧钩子挂上了，开始等主菜单");
        }


        private static string StripTags(string s, out bool en, out bool sound, out bool clean)
        {
            en = sound = clean = false;
            bool tagged = true;
            while (tagged)
            {
                tagged = false;
                if (s.EndsWith("@clean")) { clean = true; s = s.Substring(0, s.Length - 6); tagged = true; }
                else if (s.EndsWith("@sound")) { sound = true; s = s.Substring(0, s.Length - 6); tagged = true; }
                else if (s.EndsWith("@en")) { en = true; s = s.Substring(0, s.Length - 3); tagged = true; }
            }
            return s;
        }







        public static void Step(int n, int m, string name, float limit = StepLimit, string hint = "", string tag = null)
        {
            if (!Active || _halted) return;
            _stepN = n;
            _stepTag = tag;
            if (m > 0) _stepM = m;
            _stepName = name ?? "";
            _stepWhat = "";
            _stepHint = hint ?? "";
            _stepAt = Time.realtimeSinceStartup;
            _stepLimit = limit;
            ProbeLog.Line("[无人测试] 第 " + n + "/" + MText + " 步：" + _stepName);
            Status("step", n + "/" + MText + "|" + _stepName);
            AutoTestOverlay.Set(ProgressText());
        }


        public static void Doing(string what)
        {
            if (!Active || _halted) return;
            _stepWhat = what ?? "";
            AutoTestOverlay.Set(ProgressText());
        }

        private static string MText { get { return _stepM > 0 ? _stepM.ToString() : "?"; } }

        private static string ProgressText()
        {
            return "自动测试：" + (_stepTag ?? ("第 " + _stepN + "/" + MText + " 步")) + "　" + _stepName + (_stepWhat != "" ? "（" + _stepWhat + "）" : "");
        }


        private static void Halt(string msg)
        {
            if (_halted || _finished) return;
            _halted = true;
            ProbeLog.Line("!! [无人测试] " + msg);
            Status("error", msg);
            ProbeLog.Try("无人测试：停巡检", () => DevInspect.Abort("卡住：" + msg));
            AutoTestOverlay.Set("自动测试：已停止　" + msg);
            ProbeLog.Flush();
        }


        internal static void Stuck(string msg) { if (Active) Halt(msg); }





        private static void LongFrameOff(float t)
        {
            float was = _frameAt;
            _frameAt = t;
            if (was < 0f || _stepAt < 0f || t - was < LongFrame) return;
            _stepAt = Mathf.Min(t, _stepAt + (t - Mathf.Max(was, _stepAt)));
        }


        private static void Watchdog(float t)
        {
            if (_halted || _finished) return;
            if (_bootAt >= 0f && t - _bootAt > TotalLimit)
            {
                Halt("整轮超过 " + (int)(TotalLimit / 60f) + " 分钟，停在第 " + _stepN + " 步：" + _stepName);
                return;
            }
            if (_stepAt < 0f || t - _stepAt <= _stepLimit) return;
            string why = _stepHint;

            if (ProbeLog.LastErrorAt >= _stepAt && ProbeLog.LastError != "")
                why = (why != "" ? why + "；" : "") + "这一步里最后一个报错：" + ProbeLog.LastError;
            if (why == "") why = "原因不明";
            Halt("卡在第 " + _stepN + " 步：" + _stepName + (_stepWhat != "" ? "（当时在做：" + _stepWhat + "）" : "")
                + "，超过 " + (int)_stepLimit + " 秒。原因：" + why);
        }







        private static void KeepWindow(float t)
        {
            if (_winW <= 0 || t - _winCheckAt < 1f) return;
            _winCheckAt = t;
            if (Screen.fullScreenMode == FullScreenMode.Windowed && Screen.width == _winW && Screen.height == _winH) return;
            if (t - _winApplyAt < 3f || _winTries >= 30) return;
            _winApplyAt = t;
            _winTries++;
            ProbeLog.Line("[无人测试] 窗口现在是 " + Screen.width + "×" + Screen.height + " " + Screen.fullScreenMode
                + "，改成 " + _winW + "×" + _winH + " 窗口（第 " + _winTries + " 次）");
            Screen.SetResolution(_winW, _winH, FullScreenMode.Windowed);
        }




        internal static bool Tick()
        {
            if (!Active) return false;
            StatusWrite();


            if (!_sound) AudioListener.volume = 0f;
            float t = Time.realtimeSinceStartup;
            if (_bootAt < 0f) _bootAt = t;
            ProbeLog.Try("无人测试：窗口", () => KeepWindow(t));
            AutoTestOverlay.Tick();
            LongFrameOff(t);
            Watchdog(t);
            if (_halted) return true;

            if (_finished) { ProbeLog.Try("无人测试：等下一组", () => PollNext(t)); return true; }
            if (_switch > 0)
            {
                ProbeLog.Try("无人测试：换组", () => Switching(t));
                if (_switch > 0) return true;
            }
            if (_loadAsked) return true;
            bool ready = false;
            ProbeLog.Try("无人测试：看主菜单", () => ready = MainMenuUIController.Instance != null && NewGameData.Instance != null);
            if (!ready) return true;
            if (_menuAt < 0f)
            {
                _menuAt = t;
                Status("menu", "主菜单已出现");
                ProbeLog.Line("[无人测试] 主菜单出现（启动后 " + (t - _bootAt).ToString("0.0") + " 秒），" + (_english ? "先切成英文，6 秒后读档" : "两秒后读档"));
                Doing(_english ? "主菜单已出现，切成英文，6 秒后读档" : "主菜单已出现，两秒后读档");
                if (_english) ProbeLog.Try("无人测试：主菜单切英文", EnglishAtMenu);
                return true;
            }
            if (t - _menuAt < (_english ? 6f : 2f)) return true;
            _loadAsked = true;
            Step(2, 0, "读档", LoadLimit, "读档没有完成（没等到读档后的钩子 OnGameLoadedLate）");
            ProbeLog.Try("无人测试：读档", LoadLatest);
            ProbeLog.Flush();
            return true;
        }



        private static void PollNext(float t)
        {
            if (t - _nextPollAt < 0.5f) return;
            _nextPollAt = t;
            if (!ModHelper.ModDataFileExists(NightRunMod.Id, NextFile)) return;
            string req;
            try
            {
                req = ModHelper.ReadModDataFileText(NightRunMod.Id, NextFile);
                ModHelper.DeleteModDataFile(NightRunMod.Id, NextFile);
            }
            catch (System.Exception) { return; }
            string[] p = (req ?? "").Trim().Split('|');
            long written;
            long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (p.Length < 2 || !long.TryParse(p[0], out written) || now - written > MaxAgeSeconds || p[1].Trim() == "")
            {
                ProbeLog.Line("[无人测试] 下一组的请求过期或看不懂，不理：" + (req ?? "").Trim());
                ProbeLog.Flush();
                return;
            }
            bool en, sound, clean;
            string next = StripTags(p[1].Trim(), out en, out sound, out clean);
            string token = p.Length > 2 ? p[2].Trim() : "";

            if (en != _english || sound != _sound || clean != AutoTestOverlay.ForceHidden)
            {
                ProbeLog.Line("!! [无人测试] 下一组 " + p[1].Trim() + " 的后缀和这一局开机时不一样（@en、@sound、@clean 要重开游戏），不跑");
                Status("error", "下一组 " + p[1].Trim() + " 的后缀和这一局不一样，要重开游戏");
                ProbeLog.Flush();
                return;
            }
            _suite = next;
            _fast = p.Length > 3 && p[3].Trim() == "fast";
            _suiteNo++;
            _finished = false;
            _loadAsked = false;
            _started = false;
            _menuAt = -1f;
            _bootAt = t;
            _winTries = 0;
            _stepM = 0;
            _switch = 1;
            _returnAsked = false;
            _returnStale = false;
            _inShopAt = -1f;
            ProbeLog.Section("无人测试：换组 记号=" + token + "，第 " + _suiteNo + " 组 " + _suite + "（同一局接着跑：回店、回主菜单、重读档）"
                + (_fast ? "，快跑（不截图）" : "，原速（截图）"));
            Status("next", _suite);
            Step(1, 0, "回主菜单（换下一组 " + _suite + "）", MenuLimit,
                "没回到店里（ReturnFromAfterhour 没走完）或主菜单没出来（EscapeUIManager.OnMainMenu 没走完）");
            ProbeLog.Flush();
        }


        private static void Switching(float t)
        {
            if (_switch == 1 && MainMenuUIController.Instance != null && NewGameData.Instance != null) _switch = 2;
            if (_switch == 1)
            {
                MapUIManager map = MapUIManager.Instance;
                bool outside = !_returnStale && (RunSession.Active || (map != null && map.Current != null));
                if (outside)
                {


                    if (_returnAsked && t - _returnAt > 15f)
                    {
                        _returnAsked = false;
                        _returnStale = map == null || (map.Current == null && !map.IsInTransit);
                        ProbeLog.Line("[无人测试] 换组：15 秒没回到店里。夜行中 " + RunSession.Active + "，地图 " + (map != null && map.Current != null)
                            + (_returnStale ? "，当已经在店里往下走" : "，再叫一次"));
                        ProbeLog.Flush();
                        if (_returnStale) return;
                    }
                    if (_returnAsked || (map != null && map.IsInTransit)) return;
                    _returnAsked = true;
                    _returnAt = t;
                    if (DevInspect.Running) DevInspect.Abort("换组");
                    Doing("回店");
                    ProbeLog.Line("[无人测试] 换组：还在夜行地点，走原版回店（ModHelper.ReturnFromAfterhour(false)，地面上的东西照原版丢掉）");
                    RunSession.DevHomeDirect();
                    return;
                }
                if ((map != null && map.IsInTransit) || EmporiumEntry.Instance == null) return;
                if (_inShopAt < 0f)
                {
                    _inShopAt = t;
                    Doing("已在店里，2 秒后回主菜单");
                    return;
                }
                if (t - _inShopAt < 2f) return;
                EscapeUIManager esc = Object.FindObjectOfType<EscapeUIManager>();
                if (esc == null) { Doing("找不到原版暂停菜单（EscapeUIManager），再找"); return; }
                ProbeLog.Line("[无人测试] 换组：调原版暂停菜单的'主菜单'（EscapeUIManager.OnMainMenu，不存档）");
                esc.OnMainMenu();
                Doing("已点主菜单，等主菜单出来");
                _switch = 2;
                ProbeLog.Flush();
                return;
            }
            if (_switch == 2 && MainMenuUIController.Instance != null && NewGameData.Instance != null)
            {
                ProbeLog.Line("[无人测试] 换组：主菜单出来了");
                _switch = 0;
            }
        }

        public static void Status(string state, string note)
        {
            if (!Active) return;

            _statusWait = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "|" + state + "|" + (note ?? "");
            _statusMissed = false;
            StatusWrite();
        }

        private static string _statusWait;
        private static bool _statusMissed;





        private static void StatusWrite()
        {
            if (_statusWait == null) return;
            try { ModHelper.WriteModDataFileText(NightRunMod.Id, StatusFile, _statusWait); }
            catch (System.Exception)
            {
                if (_statusMissed) return;
                _statusMissed = true;
                ProbeLog.Line("[无人测试] 状态没写进去（文件正被别的程序占着），下一帧再写");
                return;
            }
            _statusWait = null;
            if (!_statusMissed) return;
            ProbeLog.Line("[无人测试] 刚才没写进去的状态补写上了");
            ProbeLog.Flush();
        }

        private static bool IsNewGameSuite()
        {
            return _suite.StartsWith("newgame-") && _suite != "newgame-reload";
        }


        private static void StartNewGame()
        {
            NewGameData d = NewGameData.Instance;
            d.saveSlot = -1;
            d.saveFile = null;
            d.skipIntro = true;
            d.endlessMode = false;
            d.hardMode = false;
            d.difficultyId = "normal";
            d.startingPerks = new System.Collections.Generic.List<StartingPerk>();
            bool vanilla = _suite == "newgame-vanilla";
            if (vanilla) StartScenarios.Unregister();
            d.startType = vanilla ? NewGameData.StartType.APPRENTICE : NewGameData.StartType.MODDED;
            d.startScenarioId = vanilla ? null : _suite == "newgame-officer" ? StartScenarios.OfficerId : StartScenarios.RunnerId;
            NewGameSpecializationUI.Open();
            Status("loading", "开局界面");
            Doing("开局界面截图");
            ModHelper.Delay(NightRunMod.Id, 3f, () =>
            {
                DevInspect.DevShotNow(_suite + (_english ? "_en" : ""));
                ModHelper.Delay(NightRunMod.Id, 3f, () => ProbeLog.Try("无人测试：开新局", () =>
                {
                    NewGameSpecializationUI.Hide();
                    Status("loading", "开新局 " + _suite);
                    MainMenuUIController.Instance.StartNewGameClick();
                }));
            });
        }

        private static void LoadLatest()
        {
            if (IsNewGameSuite()) { StartNewGame(); return; }
            System.Collections.Generic.List<int> slots = SaveUIManager.GetOrderedSlotIds();
            if (slots == null || slots.Count == 0) { Halt("没有存档"); return; }
            int slot = slots[0];
            SavePreviewData p = SaveUIManager.GetPreview(slot);
            ProbeLog.Line("[无人测试] 读存档位 " + slot + (p != null ? "（第 " + p.dayCount + " 天，" + p.credit + " 信用点）" : "") + "，一共 " + slots.Count + " 个存档位");

            NewGameData.Instance.saveSlot = slot;
            NewGameData.Instance.saveFile = null;
            Status("loading", "存档位 " + slot);
            Doing("存档位 " + slot);
            MainMenuUIController.Instance.StartNewGameClick();
        }









        private static void EnglishAtMenu()
        {
            DevLocalePatch.On();
            ModHelper.StartCoroutine(NightRunMod.Id, SwitchToEnglish());
            ProbeLog.Line("[语言] 主菜单：装上语言补丁，开始切英文（读档前再看一次）");
        }


        private static System.Collections.IEnumerator SwitchToEnglish()
        {
            while (!GameText.Ready) yield return null;
            yield return GameText.SetLocale("en");
        }





        private static void EnglishPatchOff()
        {
            ProbeLog.Line("[语言] 读档后：语言补丁留着；现在 " + GameText.Code() + "；表里取 nightrun.common.probe → " + Loc.T("nightrun.common.probe"));
            ModHelper.Delay(NightRunMod.Id, 8f, () => ProbeLog.Line("[语言] 读档 8 秒后：" + GameText.Code() + " → " + Loc.T("nightrun.common.probe")));
        }


        public static void AfterLoad()
        {
            if (!Active || _started || _halted) return;
            _started = true;
            Status("loaded", "已读档");
            Step(3, 0, "出门（强行前往夜行地点）", TravelLimit, "出门后没到夜行地点，或到了之后巡检没开始（RunSession.DevAfterArrive 没被调）");
            float wait = _fast ? 3f : 6f;
            Doing("读完档，等 " + (int)wait + " 秒");
            ProbeLog.Line("[无人测试] 读完档，" + (int)wait + " 秒后强行出门、开始巡检 " + _suite + (_english ? "（先切成英文）" : ""));
            System.Action go = () =>
            {
                Doing("强行前往");
                ProbeLog.Try("无人测试：开始巡检", () => DevInspect.FromShop(_suite));
                Status("running", _suite);
                ProbeLog.Flush();
            };
            if (_english) ProbeLog.Try("无人测试：卸语言补丁", EnglishPatchOff);
            ModHelper.Delay(NightRunMod.Id, wait, go);
        }


        public static void Finished(string why)
        {
            if (!Active || _halted) return;
            _finished = true;
            Status("done", why);
            AutoTestOverlay.Set("自动测试：跑完（" + why + "），等脚本关游戏");
            ProbeLog.Line("[无人测试] 巡检结束（" + why + "），等外面的脚本关游戏");
            ProbeLog.Flush();
        }
    }






    internal static class AutoTestOverlay
    {
        private static GameObject _go;
        private static TextMeshProUGUI _text;
        private static RectTransform _box;
        private static Vector2 _size = new Vector2(225f, 300f);
        private static string _want = "";

        private static Vector2 _corner = new Vector2(0f, 1f);



        public static void Size(float w, float h, Vector2 corner)
        {
            _size = new Vector2(w, h);
            _corner = corner;
            if (_box != null) Place(_box);
        }

        private static void Place(RectTransform brt)
        {
            brt.anchorMin = brt.anchorMax = brt.pivot = _corner;
            brt.anchoredPosition = new Vector2(_corner.x > 0.5f ? -6f : 6f, _corner.y > 0.5f ? -6f : 6f);
            brt.sizeDelta = _size;
        }
        private static bool _hasFont;
        private static float _fontTry = -10f;

        public static void Set(string text)
        {
            _want = text ?? "";
            if (_text != null) _text.text = _want;
        }

        private static bool _visible = true;

        public static bool ForceHidden;


        public static void Visible(bool on)
        {
            if (ForceHidden) on = false;
            _visible = on;
            if (_go != null && _go.activeSelf != on) _go.SetActive(on);
        }


        public static void Tick()
        {
            if (_go == null) { ProbeLog.Try("无人测试：建进度那行字", Build); if (_go != null && (!_visible || ForceHidden)) _go.SetActive(false); }
            if (_text == null || _hasFont) return;
            float t = Time.realtimeSinceStartup;
            if (t - _fontTry < 1f) return;
            _fontTry = t;
            TMP_FontAsset f = Ui.Font;
            if (f == null)
                foreach (TMP_Text x in Object.FindObjectsOfType<TMP_Text>())
                    if (x != null && x != _text && x.font != null && x.font.HasCharacter('步', true)) { f = x.font; break; }
            if (f == null) return;
            _text.font = f;
            _text.text = _want;
            _hasFont = true;
            ProbeLog.Line("[无人测试] 进度那行字用字体 " + f.name);
        }

        private static void Build()
        {
            _go = new GameObject("nightrun_autotest_overlay", typeof(RectTransform));
            Object.DontDestroyOnLoad(_go);
            Canvas c = _go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 32000;
            CanvasScaler s = _go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920f, 1080f);
            s.matchWidthOrHeight = 1f;



            var box = new GameObject("box", typeof(RectTransform));
            var brt = (RectTransform)box.transform;
            brt.SetParent(_go.transform, false);
            Place(brt);
            _box = brt;
            Image bg = box.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.72f);
            bg.raycastTarget = false;

            var tgo = new GameObject("text", typeof(RectTransform));
            var trt = (RectTransform)tgo.transform;
            trt.SetParent(brt, false);
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(8f, 6f);
            trt.offsetMax = new Vector2(-8f, -6f);
            _text = tgo.AddComponent<TextMeshProUGUI>();
            if (Ui.Font != null) { _text.font = Ui.Font; _hasFont = true; }
            _text.fontSize = 18f;
            _text.color = new Color(1f, 0.92f, 0.55f);
            _text.alignment = TextAlignmentOptions.TopLeft;
            _text.enableWordWrapping = true;
            _text.overflowMode = TextOverflowModes.Overflow;
            _text.raycastTarget = false;
            _text.text = _want;
        }
    }





    internal static class DevLocalePatch
    {
        private const string HarmonyId = "nightrun.dev.locale";
        private static HarmonyLib.Harmony _h;
        private static string _code = "en";






        public static void BootFromCommandLine()
        {
            if (!NightRunMod.Dev) return;
            string code = null;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a.StartsWith("-language=", System.StringComparison.OrdinalIgnoreCase)) code = a.Substring(10);
                else if (string.Equals(a, "-language", System.StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) code = args[i + 1];
            }
            if (string.IsNullOrEmpty(code))
            {
                ProbeLog.Line("[语言] 命令行：没有 -language 参数，不装语言补丁");
                return;
            }
            code = code.Trim();
            bool ok = code.Length > 0 && code.Length <= 8;
            foreach (char ch in code) if (!(char.IsLetter(ch) || ch == '-' || ch == '_')) ok = false;
            if (!ok)
            {
                ProbeLog.Line("[语言] 命令行：-language 的值看不懂（" + code + "），不装语言补丁");
                return;
            }
            On(code);
            ProbeLog.Line("[语言] 命令行：-language=" + code + "，已装语言补丁（整局保持，不写设置）；补丁装好：" + (_h != null));
        }

        public static void On() { On("en"); }

        public static void On(string code)
        {
            if (_h != null) return;
            _code = code;
            _h = new HarmonyLib.Harmony(HarmonyId);
            _h.Patch(GameText.StartupLocaleResolver(),
                prefix: new HarmonyLib.HarmonyMethod(typeof(DevLocalePatch), nameof(Prefix)));
        }

        public static void Off()
        {
            if (_h == null) return;
            _h.UnpatchAll(HarmonyId);
            _h = null;
        }

        private static bool Prefix(ref string __result)
        {
            __result = _code;
            return false;
        }
    }
}
#endif
