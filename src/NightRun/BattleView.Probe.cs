using System;
using System.Collections.Generic;
using System.Text;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class BattleView
    {
        private static Battle _enemyLogFor;
        private static readonly Dictionary<int, string> _enemyLogLast = new Dictionary<int, string>();





        private static void LogEnemies()
        {
            if (!NRD.DirectorHost.Native)
            {
                LogEnemiesBase();
                return;
            }
            NRD.EnemyLogBatch.Scope enemyLogBatchState = default;
            try
            {
                NRD.EnemyLogBatch.Before(_b, out enemyLogBatchState);
                LogEnemiesBase();
            }
            finally
            {
                NRD.EnemyLogBatch.Restore(enemyLogBatchState);
            }
        }

        private static void LogEnemiesBase()
        {
            if (_b == null) return;
            if (_enemyLogFor != _b) { _enemyLogFor = _b; _enemyLogLast.Clear(); }
            var lines = new List<string>();
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly) continue;
                string s = u.Down ? "倒下" : _b.EnemyLogLine(u);
                string last;
                if (_enemyLogLast.TryGetValue(u.Id, out last) && last == s) continue;
                _enemyLogLast[u.Id] = s;
                if (u.Down && last != null && last.EndsWith("倒下")) continue;
                lines.Add(u.Down ? u.Kind + "#" + u.Id + " (" + u.Pos.X + "," + u.Pos.Y + ") 倒下" : s);
            }
            if (lines.Count == 0) return;
            ProbeLog.Line("[敌情] 第 " + _b.Round + " 回合，警觉条 " + _b.AlertLevel + "，你在 (" + _b.Player.Pos.X + "," + _b.Player.Pos.Y + ")，有变化的 " + lines.Count + " 个");
            foreach (string l in lines) ProbeLog.Line("[敌情] " + l);
        }


        private static void LogCellClick(int x, int y, bool right)
        {
            var sb = new StringBuilder();
            sb.Append("[点] 格 (").Append(x).Append(',').Append(y).Append(") ").Append(right ? "右键" : "左键");
            Pos p = new Pos(x, y);
            Unit u = _b.UnitAt(p);
            sb.Append(" → ").Append(u == null ? "空格" : Name(u.Id) + (u.Down ? "（倒下）" : "") + "，" + (u.IsAlly ? "我方" : u.Mood.ToString()));
            int same = 0;
            foreach (Unit o in _b.Units) if (o.Pos.X == x && o.Pos.Y == y) same++;
            if (same > 1) sb.Append("（同格 ").Append(same).Append(" 人）");
            sb.Append("；选着 ").Append(_pendTargetId >= 0 ? Name(_pendTargetId) : "无");
            if (_targetId >= 0) sb.Append("，对着 ").Append(Name(_targetId));
            string mode = _menu != null ? "小菜单开着，这一下只关菜单" : _throwKind != null ? "选投掷落点" : _laserPick ? "选激光点" : _trapMode != 0 ? "选格/选人模式 " + _trapMode
                : FanOn() ? "霰弹枪摆方向" : _endArmed ? "等确认结束回合" : "";
            if (mode.Length > 0) sb.Append("；模式：").Append(mode);
            ProbeLog.Line(sb.ToString());
        }

        private static readonly Dictionary<string, string> _logLast = new Dictionary<string, string>();


        private static void LogOnChange(string key, string text)
        {
            string last;
            if (_logLast.TryGetValue(key, out last) && last == text) return;
            _logLast[key] = text;
            ProbeLog.Line(text);
        }


        private static void LogPendingCleared(string by)
        {
            ProbeLog.Try("记目标被清", () =>
            {
                if (_b == null) return;
                ProbeLog.Line("[点] 选着的目标 " + (_b.Find(_pendTargetId) != null ? Name(_pendTargetId) : "#" + _pendTargetId) + " 被清掉，由 " + by);
            });
        }


        private static void LogJudgeFail(BattleAction a)
        {
            string why;
            CanDo(a, out why);
            string tgt = a.TargetId > 0 && _b.Find(a.TargetId) != null ? "，目标 " + Name(a.TargetId) : "";
            ProbeLog.Line("[判定] " + a.Type + " 不成立：手 " + a.Hand + tgt + "，格 (" + a.Cell.X + "," + a.Cell.Y + ")，原因 " + (string.IsNullOrEmpty(why) ? "(规则没给)" : why)
                + "，行动点 " + _b.MyAp);
        }


        private static void LogChargeWho(string buttonWhy)
        {
            var sb = new StringBuilder("[判定] 冲锋按钮：" + (buttonWhy == null ? "能冲" : "点不了（" + buttonWhy + "）") + "；两手都在枪上 " + _b.BothHandsOnGun + "，行动点 " + _b.MyAp + "；逐个：");
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly) continue;
                sb.Append(" | ").Append(Name(u.Id)).Append(" (").Append(u.Pos.X).Append(',').Append(u.Pos.Y).Append(") ");
                if (u.Down) { sb.Append("排除：倒下"); continue; }
                if (!IsChargeFoe(u)) { sb.Append("排除：不是冲锋对象（").Append(u.Mood).Append("，态度 ").Append(u.Attitude).Append("）"); continue; }
                bool ok;
                BattleAction a = ChargeActionFor(u, out ok);
                if (ok) { sb.Append("可冲"); continue; }
                string why;
                CanDo(a, out why);
                sb.Append("排除：够不着或做不了（").Append(string.IsNullOrEmpty(why) ? "规则没给原因" : why).Append('）');
            }
            ProbeLog.Line(sb.ToString());
        }
    }
}
