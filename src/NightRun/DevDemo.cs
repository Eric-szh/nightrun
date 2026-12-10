#if !NR_RELEASE
using System.Collections.Generic;
using NightRunShared;
using UnityEngine;

namespace NightRun
{










    internal static class DevDemo
    {
        private static bool _on, _listen;
        private static readonly List<string> _keys = new List<string>();


        public static void Tick()
        {
            if (!_on) return;
            AutoTestOverlay.Tick();
            if (!_listen) return;
            if (Input.GetKeyDown(KeyCode.Home)) Add("pass");
            if (Input.GetKeyDown(KeyCode.End)) Add("issue");
            if (Input.GetKeyDown(KeyCode.PageDown)) Add("next");
            if (Input.GetKeyDown(KeyCode.PageUp)) { _shown = !_shown; AutoTestOverlay.Visible(_shown); }
        }

        private static bool _shown = true;

        private static void Add(string k)
        {
            _keys.Add(k);
            ProbeLog.Line("[体验汇报] 按了 " + k);
        }


        private static Vector2 Corner(string at)
        {
            switch ((at ?? "").Trim().ToLowerInvariant())
            {
                case "tr": return new Vector2(1f, 1f);
                case "bl": return new Vector2(0f, 0f);
                case "br": return new Vector2(1f, 0f);
                default: return new Vector2(0f, 1f);
            }
        }

        public static string Cmd(ConsoleRequest r, out bool ok)
        {
            ok = true;
            switch ((r.P(0) ?? "").Trim().ToLowerInvariant())
            {
                case "show":
                    {
                        string text = (r.Get("text") ?? string.Join(" ", r.Pos.GetRange(1, r.Pos.Count - 1).ToArray())).Replace("\\n", "\n");
                        AutoTestOverlay.Size(r.Int("w", 420), r.Int("h", 300), Corner(r.Get("at")));
                        AutoTestOverlay.Set(text);
                        AutoTestOverlay.Visible(true);
                        _on = _shown = true;
                        return "show ok，" + text.Length + " 字";
                    }
                case "keys":
                    _keys.Clear();
                    _listen = true;
                    _on = true;
                    return "listen=1";
                case "poll":
                    {
                        string s = "keys=" + string.Join(",", _keys.ToArray()) + "\nlisten=" + (_listen ? 1 : 0);
                        _keys.Clear();
                        return s;
                    }
                case "scout":
                    {

                        LocationCard c = TargetBoard.Selected;
                        if (c == null) { ok = false; return "要在目标板上先 board site <地点> 选一个"; }
                        ulong seed = RunSession.DevSetScoutSeed(c);
                        return "踩点记上：" + c.Name + "（种子 " + seed + "）";
                    }
                case "hide":
                    _listen = false;
                    _keys.Clear();
                    AutoTestOverlay.Set("");
                    AutoTestOverlay.Visible(false);
                    AutoTestOverlay.Size(225f, 300f, new Vector2(0f, 1f));
                    _on = false;
                    return "hidden";
                default:
                    ok = false;
                    return "demo 后面只认 show text=… [w= h=] | keys | poll | hide | scout";
            }
        }
    }
}
#endif
