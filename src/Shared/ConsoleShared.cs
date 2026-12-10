#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;










namespace NightRunShared
{

    internal sealed class ConsoleRequest
    {
        public string Seq, Cmd = "";
        public long T;
        public readonly List<string> Pos = new List<string>();
        public readonly Dictionary<string, string> Kv = new Dictionary<string, string>();

        public string P(int i) { return i < Pos.Count ? Pos[i] : null; }

        public string Get(string key, string fallback = null)
        {
            string v;
            return Kv.TryGetValue(key, out v) && v != "" ? v : fallback;
        }

        public int Int(string key, int fallback)
        {
            int n;
            string v = Get(key);
            return v != null && int.TryParse(v, out n) ? n : fallback;
        }

        public bool Flag(string key, bool fallback)
        {
            string v = Get(key);
            if (v == null) return fallback;
            v = v.ToLowerInvariant();
            return v == "1" || v == "true" || v == "yes" || v == "是";
        }
    }


    internal delegate string ConsoleRunFn(ConsoleRequest r, out bool ok);























    internal sealed class ConsoleChannel
    {
        public const string RequestFile = "console_request.txt";
        public const string ResponseFile = "console_response.txt";
        private const float Poll = 0.2f;
        private const long MaxAgeMs = 60000;

        private readonly string _modId;
        private readonly ConsoleRunFn _run;
        private readonly Action<ConsoleRequest, bool, long, string> _done;
        private readonly Action<string> _warn;

        private float _nextPoll;
        private string _lastSeq;
        private string _pendingText;
        private int _pendingTries;





        public ConsoleChannel(string modId, ConsoleRunFn run, Action<ConsoleRequest, bool, long, string> done, Action<string> warn)
        {
            _modId = modId;
            _run = run;
            _done = done;
            _warn = warn;
        }


        public void Tick()
        {
            float now = Time.unscaledTime;
            if (now < _nextPoll) return;
            _nextPoll = now + Poll;

            if (_pendingText != null) { TryWrite(); return; }

            string req = null;
            try
            {
                if (!ModHelper.ModDataFileExists(_modId, RequestFile)) return;
                req = ModHelper.ReadModDataFileText(_modId, RequestFile);
            }
            catch (Exception) { return; }
            if (string.IsNullOrEmpty(req)) return;

            ConsoleRequest r = Parse(req);
            if (r == null) return;
            if (r.Seq == _lastSeq) { TryDelete(); return; }

            if (!TryDelete()) return;
            _lastSeq = r.Seq;

            var sw = System.Diagnostics.Stopwatch.StartNew();
            bool ok;
            string body;
            long age = NowMs() - r.T;
            if (r.T > 0 && age > MaxAgeMs)
            {
                ok = false;
                body = "过期：请求是 " + (age / 1000) + " 秒前写的（超过 " + (MaxAgeMs / 1000) + " 秒的不执行）";
            }
            else
            {
                try { body = _run(r, out ok); }
                catch (Exception e)
                {
                    ok = false;
                    string at = "";
                    if (e.StackTrace != null)
                    {
                        string[] fr = e.StackTrace.Split('\n');
                        for (int i = 0; i < fr.Length && i < 3; i++) at += "\n  " + fr[i].Trim();
                    }
                    body = "出错：" + e.GetType().Name + ": " + e.Message + at;
                }
            }
            long ms = sw.ElapsedMilliseconds;
            _done(r, ok, ms, body);

            var sb = new StringBuilder();
            sb.Append("#nrconsole|").Append(r.Seq).Append('\n');
            sb.Append("ok=").Append(ok ? "1" : "0").Append('\n');
            sb.Append("cmd=").Append(r.Cmd).Append('\n');
            sb.Append("ms=").Append(ms).Append('\n');
            sb.Append("---\n");
            if (!string.IsNullOrEmpty(body)) sb.Append(body.TrimEnd('\n')).Append('\n');
            sb.Append("#end|").Append(r.Seq).Append('\n');
            _pendingText = sb.ToString();
            _pendingTries = 0;
            TryWrite();
        }

        private bool TryDelete()
        {
            try { ModHelper.DeleteModDataFile(_modId, RequestFile); }
            catch (Exception) { return false; }
            try { return !ModHelper.ModDataFileExists(_modId, RequestFile); }
            catch (Exception) { return false; }
        }

        private void TryWrite()
        {
            try
            {
                ModHelper.WriteModDataFileText(_modId, ResponseFile, _pendingText);
                _pendingText = null;
            }
            catch (Exception e)
            {
                if (++_pendingTries >= 20)
                {
                    _warn("应答写了 20 次都没写成：" + e.GetType().Name + ": " + e.Message);
                    _pendingText = null;
                }
            }
        }

        private static long NowMs() { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); }

        private static bool IsKeyName(string s)
        {
            foreach (char c in s) if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '_') return false;
            return true;
        }


        internal static ConsoleRequest Parse(string text)
        {
            string[] lines = text.Replace("\r", "").Split('\n');
            if (lines.Length < 2 || !lines[0].StartsWith("#nrconsole|")) return null;
            var r = new ConsoleRequest { Seq = lines[0].Substring("#nrconsole|".Length).Trim() };
            if (r.Seq == "") return null;
            bool end = false;
            for (int i = 1; i < lines.Length; i++)
            {
                string s = lines[i];
                if (s == "#end|" + r.Seq) { end = true; break; }
                int eq = s.IndexOf('=');
                if (eq <= 0) continue;
                string k = s.Substring(0, eq).Trim(), v = s.Substring(eq + 1);
                if (k == "cmd") r.Cmd = v.Trim().ToLowerInvariant();
                else if (k == "t") long.TryParse(v.Trim(), out r.T);
                else if (k == "pos")
                {

                    int peq = v.IndexOf('=');
                    string pk = peq > 0 ? v.Substring(0, peq).Trim().ToLowerInvariant() : "";
                    if (pk != "" && IsKeyName(pk) && !r.Kv.ContainsKey(pk)) r.Kv[pk] = v.Substring(peq + 1);
                    else r.Pos.Add(v);
                }
                else r.Kv[k.ToLowerInvariant()] = v;
            }
            return end ? r : null;
        }
    }





    internal static class GameCmds
    {




        internal static string GameScene(Func<bool> night)
        {
            if (MainMenuUIController.Instance != null) return "menu";
            MapUIManager map = MapUIManager.Instance;
            if (map != null && map.IsInTransit) return "transit";
            if (night != null && night()) return "night";
            if (map != null && map.Current != null) return "afterhour:" + map.Current.Id;
            if (EmporiumEntry.Instance != null) return "shop";
            return "loading";
        }






        internal static void AppendStoreState(StringBuilder sb, bool explain)
        {
            try { sb.Append("day=").Append(StoreStation.GetDayCounter()).Append('\n'); } catch (Exception) { }
            if (PlayerStore.HasInstance)
            {
                PlayerStore ps = PlayerStore.Instance;
                sb.Append("cash=").Append(ps.GetCash()).Append('\n');
                sb.Append("client=").Append(ps.IsClientPresent() ? "1" : "0").Append(" queue=").Append(ps.GetClientInQueueCount()).Append('\n');

                try
                {
                    var stuck = new List<string>();
                    if (ps.storeClientManager != null && ps.storeClientManager.clientStack != null)
                        foreach (StoreClient c in ps.storeClientManager.clientStack)
                            if (c != null && !c.dismissable) stuck.Add(c.identifier ?? "?");
                    StoreClient cur = ps.currentClientInstance != null ? ps.currentClientInstance.GetClientBlueprint() : null;
                    if (cur != null && !cur.dismissable) stuck.Add(cur.identifier ?? "?");
                    bool canEnd = ps.CanEndDay();

                    sb.Append("canend=").Append(canEnd ? "1" : "0").Append(" shutter_lock=").Append(ps.lockShutterButtonFlag)
                      .Append(" arrested=").Append(ps.isClientBeingArrested ? "1" : "0").Append(" shootout=").Append(ps.isHandlingShootout ? "1" : "0")
                      .Append(" storeState=").Append(ps.storeState).Append(" stuck=").Append(stuck.Count);
                    if (stuck.Count > 0) sb.Append(" stuck_ids=").Append(string.Join(",", stuck.ToArray()));
                    sb.Append('\n');
                    if (explain)
                    {

                        var why = new List<string>();
                        string state = ps.storeState.ToString();
                        if (state == "MORNING") why.Add("还没开店（这时 shutter 是开店）");
                        else if (state != "OPEN") why.Add("店已经打烊（这时 shutter 没反应）");
                        else if (!canEnd) why.Add("有不能遣散的顾客" + (stuck.Count > 0 ? "（" + string.Join(",", stuck.ToArray()) + "）" : ""));
                        if (ps.lockShutterButtonFlag > 0) why.Add("卷帘门按钮锁着（shutter_lock=" + ps.lockShutterButtonFlag + "）");
                        if (ps.isClientBeingArrested) why.Add("顾客正在被捕");
                        if (ps.isHandlingShootout) why.Add("正在枪战");
                        sb.Append("why=").Append(why.Count == 0 ? "没有拦着的，shutter 就是打烊" : string.Join("；", why.ToArray())).Append('\n');
                    }
                }
                catch (Exception e)
                {
                    if (explain) sb.Append("canend=? 读不出：").Append(e.GetType().Name).Append(": ").Append(e.Message).Append('\n');
                }
            }
            DialogUIManager d = DialogUIManager.Instance;
            if (d != null)
                sb.Append("dialog=").Append(d.currentDialog != null ? "1" : "0").Append(" choice=").Append(d.currentDialog != null && d.IsChoice() ? "1" : "0")
                  .Append(" waiting=").Append(d.isWaitingForManualAdvance ? "1" : "0").Append('\n');
        }






        internal static string Shutter(out bool ok)
        {
            ok = false;
            StoreShutterButton b = StoreShutterButton.Instance;
            PlayerStore ps = PlayerStore.Instance;
            if (b == null || ps == null) return "不在店里（StoreShutterButton 或 PlayerStore 是空的）";
            string before = "storeState=" + ps.storeState + " shutter_lock=" + ps.lockShutterButtonFlag;
            try { b.OnClick(); }
            catch (Exception e)
            {
                return "点了，抛了异常\nbefore " + before + "\nafter storeState=" + ps.storeState + " shutter_lock=" + ps.lockShutterButtonFlag
                    + "\nexception=" + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace;
            }
            ok = true;
            return "点了，没抛异常\nbefore " + before + "\nafter storeState=" + ps.storeState + " shutter_lock=" + ps.lockShutterButtonFlag;
        }


        internal static string Skip(ConsoleRequest r, Func<string> dismiss, out bool ok)
        {
            ok = false;
            string what = (r.P(0) ?? r.Get("what") ?? "").ToLowerInvariant();
            switch (what)
            {
                case "customers":
                case "customer":
                case "顾客":
                    if (!PlayerStore.HasInstance) return "没有 PlayerStore（不在店里）";
                    ok = true;
                    return dismiss();
                case "dialog":
                case "dialogue":
                case "对话":
                {
                    DialogUIManager d = DialogUIManager.Instance;
                    if (d == null) return "没有对话界面（DialogUIManager.Instance 是空）";
                    if (d.currentDialog == null) { ok = true; return "现在没有对话"; }
                    string ch = r.Get("choice");
                    int pick;
                    if (d.IsChoice())
                    {
                        if (ch == null || !int.TryParse(ch, out pick))
                            return "这句有选项，要用 choice=序号 选（从 0 数），控制台不替你选（选项会改剧情）";

                        d.SelectChoice(pick);
                        ok = true;
                        return "选了第 " + pick + " 个选项";
                    }

                    d.OnAdvancePressed();
                    ok = true;
                    return "往下推了一下；现在 dialog=" + (d.currentDialog != null ? "1" : "0") + " choice=" + (d.currentDialog != null && d.IsChoice() ? "1" : "0");
                }
                default:
                    return "skip 只认 customers / dialog";
            }
        }







        internal static string DismissCustomers(Action<string> trace)
        {
            PlayerStore ps = PlayerStore.Instance;
            if (ps == null) return "没有 PlayerStore";
            bool present = ps.IsClientPresent();
            int queued = ps.GetClientInQueueCount();
            if (present) ps.DismissCurrentClient(false);
            if (ps.storeClientManager != null) ps.storeClientManager.DismissClientStack();
            string s = "遣散顾客：当前有人 " + present + "，队列原有 " + queued + " 人；现在 当前有人 " + ps.IsClientPresent() + "，队列 " + ps.GetClientInQueueCount() + "，能打烊 " + ps.CanEndDay();
            if (trace != null) trace(s);
            return s;
        }





        internal static string GotoLoad(ConsoleRequest r, string scene, string notMenuHint, Action<string> trace, out bool ok)
        {
            ok = false;
            string arg = r.P(1);
            if (scene != "menu") return "只在主菜单能读档（现在 scene=" + scene + "；" + notMenuHint + "）";
            if (NewGameData.Instance == null) return "主菜单还没准备好（NewGameData 是空），等一下再来";
            List<int> slots = SaveUIManager.GetOrderedSlotIds();
            if (slots == null || slots.Count == 0) return "没有存档";
            int slot = r.Int("slot", arg != null && int.TryParse(arg, out int a) ? a : slots[0]);
            if (!slots.Contains(slot)) return "没有存档位 " + slot + "（有：" + string.Join(",", slots.ConvertAll(x => x.ToString()).ToArray()) + "）";
            SavePreviewData p = SaveUIManager.GetPreview(slot);
            NewGameData.Instance.saveSlot = slot;
            NewGameData.Instance.saveFile = null;
            MainMenuUIController.Instance.StartNewGameClick();
            if (trace != null) trace("读存档位 " + slot);
            ok = true;
            return "已发起读档：存档位 " + slot + (p != null ? "（第 " + p.dayCount + " 天，" + p.credit + " 信用点）" : "") + "。读完 state 的 scene 变成 shop";
        }





        internal static string GotoReload(string scene, Action<string> trace, out bool ok)
        {
            ok = false;
            if (scene == "menu") return "在主菜单，请用 goto load";
            if (NewGameData.Instance == null) return "NewGameData 是空";
            if (NewGameData.Instance.saveSlot < 0) return "这一局没有存档位（saveSlot=" + NewGameData.Instance.saveSlot + "）";
            NewGameData.Instance.saveFile = null;
            int idx = UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
            if (trace != null) trace("游戏里读档：重载场景 " + idx + "，存档位 " + NewGameData.Instance.saveSlot);
            UnityEngine.SceneManagement.SceneManager.LoadScene(idx);
            ok = true;
            return "已发起游戏里读档：场景 " + idx + "，存档位 " + NewGameData.Instance.saveSlot + "。读完 state 的 scene 变成 shop";
        }





        internal static string GotoMenu(string scene, Action before, string how, out bool ok)
        {
            ok = false;
            if (scene == "menu") { ok = true; return "已经在主菜单"; }
            EscapeUIManager esc = StoreUIManager.Instance != null ? StoreUIManager.Instance.escapeUIManager : null;
            if (esc == null) return "没找到暂停菜单（StoreUIManager.escapeUIManager 是空）";
            if (before != null) before();
            esc.OnMainMenu();
            ok = true;
            return "已发起回主菜单" + how + "。约 1 秒后 state 的 scene 变成 menu";
        }


        internal static string GotoShop(string scene, out bool ok)
        {
            ok = false;
            if (MapUIManager.Instance == null || MapUIManager.Instance.Current == null) return "不在外出地点（现在 scene=" + scene + "）";
            ModHelper.ReturnFromAfterhour(false);
            ok = true;
            return "已发起回店（ModHelper.ReturnFromAfterhour(false)，地面上的东西照原版丢掉，口袋和背包槽送回店里）";
        }









        internal static string SaveGame(Func<string> note, Action<string> trace, out bool ok)
        {
            ok = false;
            PlayerStore ps = PlayerStore.Instance;
            int slot = ps.saveSlotId;
            DateTime before = DateTime.MinValue;
            int dayBefore = -1;
            try { SavePreviewData p0 = SaveUIManager.GetPreview(slot); if (p0 != null) { before = p0.lastSaveDateTime; dayBefore = p0.dayCount; } } catch (Exception) { }
            try { ps.SaveGame(); }
            catch (Exception ex)
            {
                if (trace != null) trace("出错 " + ex.GetType().Name + ": " + ex.Message);
                return "SaveGame 出错：" + ex.GetType().Name + ": " + ex.Message;
            }
            DateTime after = DateTime.MinValue;
            int dayAfter = -1;
            try { SavePreviewData p1 = SaveUIManager.GetPreview(slot); if (p1 != null) { after = p1.lastSaveDateTime; dayAfter = p1.dayCount; } } catch (Exception) { }
            ok = after > before;
            string s = "PlayerStore.SaveGame() → 存档槽 " + slot + "；存档预览时间 " + before.ToString("HH:mm:ss") + " → " + after.ToString("HH:mm:ss")
                + "，第 " + dayBefore + " → " + dayAfter + " 天" + (ok ? "；成了" : "；没看到预览时间往前走，多半没存上（Player.log 找 [SaveGame]）")
                + note();
            if (trace != null) trace(s);
            return s;
        }
    }
}
#endif
