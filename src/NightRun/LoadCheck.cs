using System;
using System.Collections.Generic;

namespace NightRun
{







    internal static class LoadCheck
    {
        private static int _scene, _initScene = -1, _lateScene = -1, _newScene = -1;

#if !NR_RELEASE

        internal static int DevLoads;
#endif

        public static void Hook()
        {

            ModHook.OnModItemDirectoryInit += dir => ProbeLog.Try("读档核对：进店", OnScene);

            ModHook.OnGameLoadedInit += () => { _initScene = _scene; ProbeLog.Try("读档记录：开始", () => ProbeLog.Line("[读档] 开始读档（场景第 " + _scene + " 次进店）")); };
            ModHook.OnGameLoadedLate += () => { _lateScene = _scene; ProbeLog.Try("读档记录：读完", LogLoaded); ProbeLog.Try("读档核对：读完", AfterLoad); };
#if !NR_RELEASE
            ModHook.OnGameLoadedLate += () => DevLoads++;
#endif
            ModHook.OnNewGameStarted += scenario => { _newScene = _scene; ProbeLog.Try("新开档记录", () => ProbeLog.Line("[读档] 新开档 " + scenario)); };
        }

        private static void OnScene()
        {
            int me = ++_scene;
            ModHelper.Delay(NightRunMod.Id, 8f, () => ProbeLog.Try("读档核对：等读档", () => Watch(me)));
        }

        private static void Watch(int me)
        {
            if (me != _scene || EmporiumEntry.Instance == null) return;
            if (_lateScene == me || _newScene == me) return;
            string why = _initScene == me
                ? "读档开了头没读完（原版 LoadGame 读存档文件时出错，OnGameLoadedLate 没来）"
                : "进店后没读档也没新开局（原版 LoadGame 找不到存档文件，会把这个存档位从列表删掉）";
            Report(why);
        }

        private static void LogLoaded()
        {
            StoreStation st = StoreStation.Instance;
            PlayerStore ps = PlayerStore.Instance;
            string slot = "?";
            try { if (NewGameData.Instance != null) slot = NewGameData.Instance.saveSlot + (string.IsNullOrEmpty(NewGameData.Instance.saveFile) ? "" : "（" + NewGameData.Instance.saveFile + "）"); }
            catch (Exception) { }
            ProbeLog.Line("[读档] 读完：存档位 " + slot + "，第 " + (st != null ? st.dayCounter : -1) + " 天，信用点 " + (ps != null ? ps.playerCash : -1) + "，店里物品 " + Owned() + " 件");
        }

        private static void AfterLoad()
        {
            StoreStation st = StoreStation.Instance;
            int day = st != null ? st.dayCounter : -1;
            int items = Owned();
            if (day <= 0 || items == 0) Report("读完了，但第 " + day + " 天、店里物品 " + items + " 件");
        }

        private static int Owned()
        {
            try { return EmporiumEntry.Instance != null ? new List<GameItem>(EmporiumEntry.Instance.GetAllOwnedItems(false, false)).Count : -1; }
            catch (Exception) { return -1; }
        }

        private static void Report(string why)
        {
            StoreStation st = StoreStation.Instance;
            PlayerStore ps = PlayerStore.Instance;
            string slot = "?";
            try { if (NewGameData.Instance != null) slot = NewGameData.Instance.saveSlot + (string.IsNullOrEmpty(NewGameData.Instance.saveFile) ? "" : "（" + NewGameData.Instance.saveFile + "）"); }
            catch (Exception) { }
            string line = "[读档核对] 存档不对：" + why + "。存档位 " + slot + "，第 " + (st != null ? st.dayCounter : -1) + " 天，信用点 "
                + (ps != null ? ps.playerCash : -1) + "，店里物品 " + Owned() + " 件。原版报错看 Player.log 里 [LoadGame]、[SaveFiles] 开头和 Exception 的行";
            ProbeLog.Line("!! " + line);
            ProbeLog.Flush();
            UnityEngine.Debug.LogWarning("[NightRun] " + line);
        }
    }
}
