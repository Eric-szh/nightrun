#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NightRun.Rules;
using NightRunShared;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{

    internal static partial class BattleView
    {
        private sealed class DevSceneShow : MonoBehaviour
        {
            internal BoardScene Scene; internal Func<float, Shot3D> Shot; internal Vector3? Round; internal float Clock, Left; internal bool Idle;
            internal readonly List<float> Frame = new List<float>(), Own = new List<float>();
            private void LateUpdate()
            {
                Clock += Time.unscaledDeltaTime;
                var w = Stopwatch.StartNew();
                Shot3D now = Shot(Clock);

                if (Round != null) Scene.Shows = (c, prop) => now.Far(new Vector3(c.X + 0.5f, 0f, -c.Y - 0.5f)) < now.Far(Round.Value) - 0.01f ? 1f - now.Solid : 1f;
                if (!Idle) Scene.Paint(now);
                if (Left <= 0f) return;
                Left -= Time.unscaledDeltaTime;
                Frame.Add(Time.unscaledDeltaTime * 1000f); Own.Add((float)w.Elapsed.TotalMilliseconds);
            }
        }

        private static DevSceneShow _devScene;
        private static readonly List<GameObject> _devBare = new List<GameObject>();

        internal static string DevScene3D(ConsoleRequest r, out bool ok)
        {
            ok = _b != null && _window != null;
            if (!ok) return "不在战斗里";
            string op = r.P(0) ?? "";
            if (op == "bare") { DevBare(r.P(1) != "off"); return "头顶、线、牌子 " + (r.P(1) != "off" ? "收起" : "放回"); }
            if (op == "off") { DevSceneOff(); return "关了"; }
            if (op == "on")
            {
                DevSceneOff();
                var w = Stopwatch.StartNew();
                var scene = new BoardScene();
                _devScene = scene.Pane.gameObject.AddComponent<DevSceneShow>();
                _devScene.Scene = scene;
                _devScene.Shot = t => scene.Board;
                scene.Paint(scene.Board);
                return "搭好了 " + w.Elapsed.TotalMilliseconds.ToString("0.0") + " 毫秒";
            }
            if (_devScene == null) { ok = false; return "先 scene3d on"; }
            BoardScene now = _devScene.Scene;
            switch (op)
            {
                case "look":
                {
                    _devScene.Round = DevFoot(r.P(1));
                    Shot3D to = DevShot(now, r.P(1), float.Parse(r.P(2)), float.Parse(r.P(3)));
                    float k = r.P(4) != null ? float.Parse(r.P(4)) : 1f;
                    _devScene.Shot = t => Shot3D.Mix(now.Board, to, k);
                    return "停住";
                }
                case "shoulder":
                {
                    string from = r.P(1), at = r.P(2);
                    if (from == "auto" && !DevPair(int.Parse(at), out from, out at)) { ok = false; return "找不到隔着 4 到 7 格、中间没挡着的两格"; }
                    Vector3 me = DevFoot(from), him = DevFoot(at);
                    Shot3D to = StrikeShots.Shoulder(me, him, now.Scale);
                    _devScene.Round = null; now.Shows = (c, prop) => c.X + 0.5f == me.x && -c.Y - 0.5f == me.z ? 0f : 1f;
                    now.Grows = c => to.Far(new Vector3(c.X + 0.5f, 0f, -c.Y - 0.5f)) < to.Far(me) ? 0f : 1f;
                    float k = r.P(3) != null ? float.Parse(r.P(3)) : 1f;
                    _devScene.Shot = t => Shot3D.Mix(now.Board, to, k);
                    return "停在肩后 " + from + " → " + at;
                }
                case "orbit":
                {
                    string at = r.P(1); float pitch = float.Parse(r.P(2)), secs = float.Parse(r.P(3));
                    _devScene.Clock = 0f;
                    _devScene.Round = DevFoot(at);
                    _devScene.Shot = t => t < 1f ? Shot3D.Mix(now.Board, DevShot(now, at, 0f, pitch), Mathf.SmoothStep(0f, 1f, t))
                        : t < 1f + secs ? DevShot(now, at, 360f * (t - 1f) / secs, pitch)
                        : Shot3D.Mix(DevShot(now, at, 0f, pitch), now.Board, Mathf.SmoothStep(0f, 1f, t - 1f - secs));
                    return "转一圈";
                }
                case "perf":
                    _devScene.Idle = r.P(1) == "idle"; _devScene.GetComponent<RawImage>().enabled = !_devScene.Idle;
                    _devScene.Frame.Clear(); _devScene.Own.Clear(); _devScene.Left = 3f;
                    Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
                    return "量 3 秒";
                case "report": return DevTimes("一帧", _devScene.Frame) + "；" + DevTimes("自己算", _devScene.Own);
            }
            ok = false;
            return "scene3d on | look x,y 转几度 俯几度 [离开棋盘几成] | shoulder 你x,y 他x,y [离开棋盘几成]（auto 第几对：自己挑，把你摆过去）| orbit x,y 俯几度 几秒 | perf [idle] | report | bare [off] | off";
        }

        private static string DevTimes(string what, List<float> all)
        {
            List<float> f = all.OrderBy(v => v).ToList();
            return f.Count == 0 ? what + " 没量到" : what + " " + f.Count + " 次，平均 " + f.Average().ToString("0.00") + "，中位 " + f[f.Count / 2].ToString("0.00") + "，99% " + f[(int)(f.Count * 0.99f)].ToString("0.00") + " 毫秒";
        }

        private static Shot3D DevShot(BoardScene scene, string cell, float yaw, float pitch)
        {
            return new Shot3D { At = DevFoot(cell) + Vector3.up * 0.6f, Yaw = yaw, Pitch = pitch, Ppu = scene.Board.Ppu * 1.8f, Near = 1f / 6f, Solid = 1f };
        }


        private static bool DevPair(int n, out string me, out string him)
        {
            Battle b = PlayScreen.Truth;
            var all = new List<KeyValuePair<Pos, Unit>>();
            foreach (Unit u in b.Units)
                if (u != b.Player && !u.Down)
                    for (int y = 0; y < b.Grid.H; y++) for (int x = 0; x < b.Grid.W; x++)
                    {
                        var p = new Pos(x, y);
                        float far = Vector2.Distance(new Vector2(x, y), new Vector2(u.Pos.X, u.Pos.Y));
                        if (far >= 4f && far <= 7f && b.Grid.Walkable(p) && !b.Units.Any(o => o.Pos == p) && b.Grid.LineOfSight(p, u.Pos)) all.Add(new KeyValuePair<Pos, Unit>(p, u));
                    }
            me = him = null;
            if (all.Count == 0) return false;
            KeyValuePair<Pos, Unit> pick = all[(int)((n * 2654435761L + 7) % all.Count)];
            b.DevPlaceUnit(b.Player, pick.Key);
            DevRedraw();
            me = b.Player.Pos.X + "," + b.Player.Pos.Y; him = pick.Value.Pos.X + "," + pick.Value.Pos.Y;
            return true;
        }

        private static Vector3 DevFoot(string cell) { string[] at = cell.Split(','); return new Vector3(int.Parse(at[0]) + 0.5f, 0f, -int.Parse(at[1]) - 0.5f); }

        private static void DevSceneOff()
        {
            if (_devScene != null) _devScene.Scene.Drop();
            _devScene = null;
        }


        private static void DevBare(bool on)
        {
            foreach (GameObject g in _devBare) if (g != null) g.SetActive(true);
            _devBare.Clear();
            foreach (FigureActor a in _pan.GetComponentsInChildren<FigureActor>(true)) a.enabled = !on;
            if (_sceneTicker != null) _sceneTicker.enabled = !on;
            _shade.enabled = !on;
            if (!on) return;
            foreach (Transform t in new Transform[] { _topLayer, _aimLayer, _tagLayer, _statusLayer, _fxLayer, _boxLayer, _tipLayer, _pan.Find("steam") })
                if (t != null && t.gameObject.activeSelf) { t.gameObject.SetActive(false); _devBare.Add(t.gameObject); }
        }
    }
}
#endif
