using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{









    internal static partial class BattleView
    {
        private static readonly Color SideDoorPanel = new Color(0.36f, 0.26f, 0.42f);
        private static readonly Color SideDoorFrame = new Color(0.16f, 0.13f, 0.20f);
        private static readonly Color SideDoorIdle = new Color(0.55f, 0.40f, 0.18f);


        internal static readonly List<string> DevShutterBeats = new List<string>();
        internal static readonly List<string> DevSideDoors = new List<string>();
        internal static string DevLedgerWarn = "";


        private static void LedgerDevClear()
        {
            DevShutterBeats.Clear();
            DevSideDoors.Clear();
        }





        private static void DrawShutterBeat(Door d, float px, float py)
        {
            if (_b == null || !_b.LedgerRoom || !d.Shutter) return;
            bool[] beat = _b.ShutterBeat(d, 4);
            bool ordered = d == _b.OrderedDoor;
            if (_b.PendingFlipRound != _b.Round && !ordered) beat[0] = ShownOpen(d);
            float a = Mathf.Max(2f, Mathf.Round(_cell / 48f));
            float sz = 4f * a, gap = a, pad = a;
            float total = beat.Length * sz + (beat.Length - 1) * gap;
            float x0 = Mathf.Round(px + (_cell - total) / 2f), y0 = Mathf.Round(py - _cell * 0.45f - sz - 2f * a);
            if (ordered) Ui.Box(_topLayer, x0 - pad - a, y0 - pad - a, total + 2f * pad + 2f * a, sz + 2f * pad + 2f * a, Ui.Bad);
            Ui.Box(_topLayer, x0 - pad, y0 - pad, total + 2f * pad, sz + 2f * pad, BeatPlate);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < beat.Length; i++)
            {
                Ui.Box(_topLayer, x0 + i * (sz + gap), y0, sz, sz, beat[i] ? BeatOn : BeatOff);
                sb.Append(beat[i] ? '1' : '0');
            }
            Ui.Box(_topLayer, x0, y0 + sz + Mathf.Max(1f, a / 2f), sz, Mathf.Max(1f, a / 2f), new Color(1f, 1f, 1f, 0.85f));
            DevShutterBeats.Add(d.Pos.X + "," + d.Pos.Y + ":" + sb);
        }





        private static void DrawSideDoor(Pos c, float px, float py)
        {
            if (_b == null || !_b.LedgerRoom) return;
            for (int i = 0; i < _b.LedgerSpawns.Count; i++)
            {
                LedgerSpawn sp = _b.LedgerSpawns[i];
                if (sp.Cell != c) continue;
                bool warned = _b.SpawnWarned(i);
                float a = Mathf.Max(2f, Mathf.Round(_cell / 48f));
                float t = Mathf.Round(_cell * 0.20f), len = Mathf.Round(_cell * 0.72f);
                float x, y, w, h;
                switch (sp.Side)
                {
                    case Dir.Left: x = px - t; y = py + (_cell - len) / 2f; w = t; h = len; break;
                    case Dir.Right: x = px + _cell; y = py + (_cell - len) / 2f; w = t; h = len; break;
                    case Dir.Up: x = px + (_cell - len) / 2f; y = py - t; w = len; h = t; break;
                    default: x = px + (_cell - len) / 2f; y = py + _cell; w = len; h = t; break;
                }
                x = Mathf.Round(x); y = Mathf.Round(y);
                Ui.Box(_objectLayer, x, y, w, h, SideDoorFrame);
                Ui.Box(_objectLayer, x + a, y + a, w - 2f * a, h - 2f * a, SideDoorPanel * Ambient);
                float l = 3f * a;
                Ui.Box(_objectLayer, Mathf.Round(x + (w - l) / 2f), Mathf.Round(y + (h - l) / 2f), l, l, warned ? Ui.Bad : SideDoorIdle);
                DevSideDoors.Add(c.X + "," + c.Y + " " + sp.Side + " " + (warned ? "亮" : "暗"));
            }
        }


        private static List<Pos> LedgerWarnMarks(System.Text.StringBuilder sig)
        {
            var list = new List<Pos>();
            if (_b == null || !_b.LedgerRoom || _b.IsOver || _playing) return list;
            for (int i = 0; i < _b.LedgerSpawns.Count; i++)
            {
                if (!_b.SpawnWarned(i)) continue;
                list.Add(_b.LedgerSpawns[i].Cell);
                sig.Append("|lw").Append(i);
            }
            return list;
        }


        private static void DrawLedgerWarns(List<Pos> cells)
        {
            DevLedgerWarn = "";
            foreach (Pos c in cells)
            {
                string tag = Loc.T("nightrun.battle.ledger_warn_tag");
                ShotTag(Center(c), tag, Ui.Bad);
                DevLedgerWarn += c + " '" + tag + "' ";
            }
        }


        private static string LedgerDescribe(BattleEvent e)
        {
            switch (e.Type)
            {
                case EventType.LeverPulled: return Loc.T("nightrun.log.lever_pulled", Name(e.UnitId));
                case EventType.DoorOrdered: return Loc.T("nightrun.log.door_ordered", Name(e.UnitId));
                case EventType.ShuttersFlipped:
                    return e.TargetId > 0 ? Loc.T("nightrun.log.shutters_flipped_held", e.TargetId) : Loc.T("nightrun.log.shutters_flipped");
                case EventType.LedgerSpawnWarn: return Loc.T("nightrun.log.ledger_warn");
                case EventType.LedgerSpawned: return Loc.T("nightrun.log.ledger_spawned", Name(e.UnitId));
                case EventType.LedgerOpened: return Loc.T("nightrun.log.ledger_opened");
                case EventType.PillboxKick: return Loc.T("nightrun.log.pillbox_kick", e.Amount);
            }
            return null;
        }


        internal static string DevLedgerState()
        {
            if (_b == null) return "没有战斗";
            var sb = new System.Text.StringBuilder();
            sb.Append("回合 ").Append(_b.Round).Append("；门头 ").Append(DevShutterBeats.Count).Append(" 排 [").Append(string.Join(" ", DevShutterBeats.ToArray()))
              .Append("]；侧门 [").Append(string.Join("；", DevSideDoors.ToArray())).Append("]；预告牌子 '").Append(DevLedgerWarn.Trim()).Append("'；拉闸翻转回合 ").Append(_b.PendingFlipRound)
              .Append("；门全开 ").Append(_b.LedgerOpen);
            return sb.ToString();
        }
    }
}
