using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using EventType = NightRun.Rules.EventType;

namespace NightRun
{
    internal static partial class BattleView
    {











        private const float BurstGap = 0.08f;

        private const float BurstTailBeat = 0.12f;

        private static readonly Dictionary<int, float> _landAt = new Dictionary<int, float>();

        private static int _landEnd = -1;

        private static float _landClock;


        private static void StartLand(int end)
        {
            _landAt.Clear();
            _landFloats.Clear();
            _sideColumns.Clear();
            _landEnd = end;
            _landClock = 0f;
        }


        private static readonly Dictionary<int, int> _landFloats = new Dictionary<int, int>();

        private const float LandFloatStep = 0.36f;

        private const int LandFloatSlots = 4;






        private static readonly Dictionary<int, int> _sideColumns = new Dictionary<int, int>();

        private const float SideFloatOut = 0.85f, SideFloatStep = 0.33f;
        private const int SideFloatRows = 3;


        private static void MarkSideColumns(List<int> targets, Pos shooter)
        {
            for (int i = 0; i < targets.Count; i++)
                for (int k = i + 1; k < targets.Count; k++)
                {
                    Pos p = PosOf(targets[i]), q = PosOf(targets[k]);
                    if (targets[i] == targets[k] || p.X != q.X || Math.Abs(p.Y - q.Y) > 2) continue;

                    int side = shooter.X > p.X ? 1 : -1;
                    if (Beside(p, q, side) && !Beside(p, q, -side)) side = -side;
                    _sideColumns[p.X] = side;
                }
        }





        private static bool Beside(Pos p, Pos q, int side)
        {
            int x = p.X + side;
            if (x < 0 || x >= _b.Grid.W) return true;
            foreach (Unit u in _b.Units)
            {
                Pos at = PosOf(u.Id);
                if (at.X == x && at.Y >= Math.Min(p.Y, q.Y) - 1 && at.Y <= Math.Max(p.Y, q.Y) + 1 && !FallenNow(u.Id)) return true;
            }
            return false;
        }



        private static readonly Dictionary<int, int> _shieldSide = new Dictionary<int, int>();

        private static void LandFloat(int unitId, string text, Color color, float big = 1f)
        {
            Pos at = PosOf(unitId);
            int side;
            if (_shieldSide.TryGetValue(unitId, out side))
            {

                int k;
                _landFloats.TryGetValue(unitId, out k);
                _landFloats[unitId] = k + 1;
                Vector2 sc = Chest(at) + new Vector2(side * SideFloatOut * _cell, (0.5f + (k % SideFloatRows - 1) * SideFloatStep) * _cell);
                if (RealInputBlocked) ProbeLog.Line("[飘字] 挡枪 " + unitId + " 第 " + (k + 1) + " 行，摆在" + (side < 0 ? "左" : "右") + "边");
                Floater.Spawn(_fxLayer, sc, text, color, _cell, true, big);
                return;
            }
            if (_landEnd < 0 || !_sideColumns.TryGetValue(at.X, out side))
            {
                Floater.Spawn(_fxLayer, LandFloatAt(unitId), text, color, _cell, false, big);
                return;
            }
            int n;
            _landFloats.TryGetValue(unitId, out n);
            _landFloats[unitId] = n + 1;

            Vector2 c = Chest(at) + new Vector2(side * (SideFloatOut + n / SideFloatRows) * _cell, (0.5f + (n % SideFloatRows - 1) * SideFloatStep) * _cell);
            if (RealInputBlocked) ProbeLog.Line("[飘字] 组里 " + unitId + " 第 " + (n + 1) + " 行，摆在" + (side < 0 ? "左" : "右") + "边（" + _landClock.ToString("0.00") + " 秒）");
            Floater.Spawn(_fxLayer, c, text, color, _cell, true, big);
        }







        private static Vector2 LandFloatAt(int unitId)
        {
            Pos at = PosOf(unitId);
            Vector2 c = Chest(at);
            if (_landEnd < 0) return c;

            c = Floater.BaseAboveIcons(c, _cell, _ox + at.X * _cell, _ox + (at.X + 1) * _cell);
            int n;
            _landFloats.TryGetValue(unitId, out n);
            _landFloats[unitId] = n + 1;
            int slot = n % LandFloatSlots;
            float rise = _cell * 0.45f, lift = _cell * 0.75f;
            float topY = c.y - lift - (LandFloatSlots - 1) * LandFloatStep * _cell;
            bool down = Floater.Clip.width > 0f && topY < Floater.Clip.yMin + rise;
            if (down) c.y = Mathf.Max(c.y, Floater.Clip.yMin + rise + lift);
            if (RealInputBlocked) ProbeLog.Line("[飘字] 组里 " + unitId + " 第 " + (n + 1) + " 行，" + (down ? "往下" : "往上") + " " + slot + " 格位（" + _landClock.ToString("0.00") + " 秒）");
            return c + new Vector2(0f, (down ? 1f : -1f) * slot * LandFloatStep * _cell);
        }





        private static bool FallenNow(int unitId)
        {
            Unit u = _b != null ? _b.Find(unitId) : null;

            return u != null && u.Down && !u.Captive && (!_visStanding.Contains(unitId) || _toppling.Contains(unitId));
        }





        private static float LandTime(int j, Vector2 a, Vector2 b, Vector2 hitAt, bool miss)
        {
            float fly = Tracer.FlyTime(a, b, _cell);
            if (!miss || (j + 1 < _queue.Count && _queue[j + 1].Type == EventType.StrayHit)) return fly;
            return fly * Mathf.Clamp01(Vector2.Distance(a, hitAt) / Mathf.Max(1f, Vector2.Distance(a, b)));
        }





        private static float LandBeat(int at, float t)
        {
            if (_landEnd < 0) return t;
            if (at >= _landEnd) { _landEnd = -1; _landAt.Clear(); return t; }
            for (int k = at + 1; k >= 0; k--)
            {
                float when;
                if (_landAt.TryGetValue(k, out when)) return Mathf.Max(0f, when - _landClock);
            }
            return t;
        }

        private static readonly HashSet<int> _burstEarly = new HashSet<int>();

        private static bool IsBullet(BattleEvent e)
        {
            return e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss || e.Type == EventType.EnemyShotHit || e.Type == EventType.EnemyShotMiss;
        }

        private static bool EnemyBullet(BattleEvent e) { return e.Type == EventType.EnemyShotHit || e.Type == EventType.EnemyShotMiss; }


        private static bool BurstResult(EventType t)
        {
            switch (t)
            {
                case EventType.Damaged: case EventType.StrayHit: case EventType.Pierced: case EventType.ArmorWorn: case EventType.ArmorHit: case EventType.TempSoak: case EventType.LinerSoak: case EventType.BleedStart:
                case EventType.UnitDown: case EventType.DownBleeding: case EventType.KnockedOut: case EventType.AimLost: case EventType.LightInjury:
                case EventType.HeavyInjury: case EventType.Revived: case EventType.PlayerDown: case EventType.Suppressed: case EventType.Guarded: case EventType.LuckSaved:
                case EventType.StanceLost: case EventType.Cleared: case EventType.BossCleared: case EventType.ObjectiveDone: case EventType.Critical:
                case EventType.Shielded:
                    return true;
            }
            return false;
        }


        private static bool BurstAlert(BattleEvent e)
        {
            switch (e.Type)
            {
                case EventType.Shouted: case EventType.Warned: case EventType.TurnedHostile: case EventType.Witnessed: case EventType.HeardNoise:
                case EventType.Challenged: case EventType.Fled: case EventType.Surrendered:

                case EventType.FleeShuffled:
                    return true;
                case EventType.Noise: return e.TargetId != NoiseKind.Gunshot;
            }
            return false;
        }






        private static int BurstGroup(int i, bool skipAlerts, List<int> bullets, List<int> hands)
        {
            bullets.Clear(); hands.Clear();
            BattleEvent s = _queue[i];
            if (!IsBullet(s) || s.Amount != 0) return -1;
            bool enemy = EnemyBullet(s);
            int shooter = enemy ? s.UnitId : 0, target = s.TargetId, hand = -1, last = i;
            bool justDual = false, crossedDual = false;
            for (int j = i + 1; j < _queue.Count; j++)
            {
                BattleEvent n = _queue[j];
                if (IsBullet(n))
                {
                    if (EnemyBullet(n) != enemy || (enemy && n.UnitId != shooter)) break;
                    if (n.Amount == 0 && !justDual) break;


                    if (enemy && n.Amount > 0 && n.TargetId != target) break;
                    bullets.Add(j); hands.Add(hand);
                    last = j; justDual = false;
                    continue;
                }
                if (!enemy && n.Type == EventType.DualShot && !crossedDual)
                {

                    if (n.TargetId != target) break;
                    crossedDual = true; justDual = true; hand = n.Amount; target = n.TargetId; continue;
                }
                if (BurstResult(n.Type) || (n.Type == EventType.Noise && n.TargetId == NoiseKind.Gunshot)) continue;
                if (skipAlerts && BurstAlert(n)) continue;
                break;
            }
            if (bullets.Count == 0) return -1;
            int end = last;
            while (end + 1 < _queue.Count && BurstResult(_queue[end + 1].Type)) end++;
            return end;
        }


        private static void ReorderBursts()
        {
            var bullets = new List<int>();
            var hands = new List<int>();
            var carry = new List<BattleEvent>();
            var fan = new List<int>();
            for (int i = 0; i < _queue.Count; i++)
            {
                if (_queue[i].Type == EventType.ShotgunBlast)
                {

                    int bend = BlastFan(i, fan);
                    if (bend < 0) continue;
                    var bkeep = new List<BattleEvent>();
                    var blater = new List<BattleEvent>();
                    for (int j = i; j <= bend; j++) (BurstAlert(_queue[j]) ? blater : bkeep).Add(_queue[j]);
                    if (blater.Count > 0)
                    {
                        _queue.RemoveRange(i, bend - i + 1);
                        _queue.InsertRange(i, bkeep);
                        _queue.InsertRange(i + bkeep.Count, blater);
                    }
                    i += bkeep.Count - 1;
                    continue;
                }
                int end = BurstGroup(i, true, bullets, hands);
                if (end < 0) continue;
                var keep = new List<BattleEvent>();
                var later = new List<BattleEvent>();
                for (int j = i; j <= end; j++) (BurstAlert(_queue[j]) ? later : keep).Add(_queue[j]);

                int nx = end + 1;
                while (nx < _queue.Count && BurstAlert(_queue[nx])) nx++;
                bool splitDual = !EnemyBullet(_queue[i]) && nx < _queue.Count && _queue[nx].Type == EventType.DualShot;
                int removeTo = end;
                if (splitDual)
                {
                    for (int j = end + 1; j < nx; j++) later.Add(_queue[j]);
                    removeTo = nx - 1;
                }

                if (later.Count == 0 && carry.Count == 0) { i = end; continue; }
                _queue.RemoveRange(i, removeTo - i + 1);
                _queue.InsertRange(i, keep);
                int at = i + keep.Count;
                if (!splitDual)
                {
                    _queue.InsertRange(at, carry); at += carry.Count; carry.Clear();
                    _queue.InsertRange(at, later);
                }
                else carry.AddRange(later);
                i += keep.Count - 1;
            }
        }






        private static float FireBurst(int index, WeaponSpec gun, float lead)
        {
            var bullets = new List<int>();
            var hands = new List<int>();
            int end = BurstGroup(index, false, bullets, hands);
            if (end < 0) return -1f;
            StartLand(end);
            if (!EnemyBullet(_queue[index]))
            {
                var targets = new List<int> { _queue[index].TargetId };
                foreach (int j in bullets) targets.Add(_queue[j].TargetId);
                MarkSideColumns(targets, PosOf(_b.Player.Id));
            }
            float longest = 0f;
            for (int k = 0; k < bullets.Count; k++)
            {
                int j = bullets[k];
                BattleEvent n = _queue[j];
                bool enemy = EnemyBullet(n), miss = n.Type == EventType.ShotMiss || n.Type == EventType.EnemyShotMiss;
                Pos aimAt = PosOf(n.TargetId);
                Vector2 a = ShotStart(PosOf(n.UnitId), n.From);
                WeaponSpec g = gun;
                if (!enemy && hands[k] >= 0) { a = DualMuzzleFor(a, hands[k]); WeaponSpec hw = _b.WeaponInHand(hands[k]); if (hw != null && hw.IsGun) g = hw; }
                else if (!enemy) a = DualMuzzle(a);
                Vector2 hitAt = enemy && !miss ? Chest(n.To) : Chest(aimAt);
                Vector2 b = miss ? MissEnd(j, n, a, aimAt) : HitEnd(n, a, hitAt);
                float delay = (k + 1) * BurstGap;
                Fire(j, false, g, a, b, hitAt, null, lead + delay, true);
                longest = Mathf.Max(longest, delay + Tracer.FlyTime(a, b, _cell));
                _landAt[j] = lead + delay + LandTime(j, a, b, hitAt, miss);
                _burstEarly.Add(j);
            }

            DevBurstMax = Math.Max(DevBurstMax, bullets.Count + 1);
            ProbeLog.Line("[连发] 一串连着开火 " + (bullets.Count + 1) + " 发，目标编号 " + _queue[index].TargetId
                + string.Concat(bullets.ConvertAll(j => "," + _queue[j].TargetId).ToArray()));
            return longest;
        }





        private static Vector2 ShotStart(Pos stand, Pos from)
        {
            if (from == stand) return Chest(from);
            return ChestAt(stand.X + (from.X - stand.X) * PeekReach, stand.Y + (from.Y - stand.Y) * PeekReach);
        }

        private static float StartPeek(int id, Pos stand, Pos from)
        {
            if (from == stand) return 0f;
            _peekId = id;
            _peekVec = new Vector2(from.X - stand.X, -(from.Y - stand.Y)) * (_cell * PeekReach);
            _peekClock = 0f;
            _peekBackAt = -1f;
            return PeekOut;
        }





        private static float EndPeekIfLast(int id, int index, float after)
        {
            if (_peekId != id || _peekBackAt >= 0f) return 0f;
            for (int j = index + 1; j < _queue.Count; j++)
            {
                BattleEvent n = _queue[j];
                bool shot = n.Type == EventType.ShotHit || n.Type == EventType.ShotMiss || n.Type == EventType.EnemyShotHit || n.Type == EventType.EnemyShotMiss;
                if (shot && n.Amount > 0) return 0f;
                if (shot || n.Type == EventType.Moved || n.Type == EventType.RoundStart) break;
            }
            _peekBackAt = _peekClock + after;
            return index == _queue.Count - 1 ? PeekBack : 0f;
        }


        internal static Vector2 PeekOffset(int id)
        {
            if (_peekId < 0 || id != _peekId) return Vector2.zero;
            float k = Mathf.Clamp01(_peekClock / PeekOut);
            if (_peekBackAt >= 0f) k = Mathf.Min(k, 1f - Mathf.Clamp01((_peekClock - _peekBackAt) / PeekBack));
            k = k * k * (3f - 2f * k);
            return _peekVec * k;
        }







        private static void GunSound(WeaponSpec w)
        {

            string cal = w != null && w.Caliber == 22 ? "22" : "10", ab = (_shotVariant++ & 1) == 0 ? "a" : "b";
            bool quiet = w != null && w.Suppressed > 0;
            string key = "shot_" + cal + (quiet ? "s_" : "_") + ab;
            MarkLoud();
            ProbeLog.Try("枪声", () =>
            {

                bool ok = PlayModLayered(key);
                if (!ok && quiet) ok = PlayModLayered("shot_" + cal + "_" + ab);
                string used = key;
                if (!ok)
                {
                    AudioManager am = AudioManager.Instance;
                    used = "pistol_fire（自己的 " + key + " 没播成）";
                    ok = am != null && am.CanPlay("pistol_fire") && (PlayLayered("pistol_fire") || am.Play("pistol_fire"));
                }
                SoundLog("枪声", used, ok);
            });
        }


        private static void JamSound()
        {
            ProbeLog.Try("卡壳声", () =>
            {
                bool ok = PlayModLayered("dry_click");
                SoundLog("卡壳", "dry_click", ok);
            });
        }





        private static void PositionLog(BattleEvent e)
        {
            if (e.Type == EventType.Moved && e.UnitId == _b.Player.Id)
            {
                ProbeLog.Line("[战斗] 你移动到 (" + e.To.X + "," + e.To.Y + ")");
                return;
            }
            if (e.Type != EventType.RoundStart) return;
            var sb = new System.Text.StringBuilder("[战斗] 位置：你 (" + _b.Player.Pos.X + "," + _b.Player.Pos.Y + ")");
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly || u.Down) continue;
                sb.Append("，").Append(KindName(u)).Append(u.Id).Append(" (").Append(u.Pos.X).Append(',').Append(u.Pos.Y).Append(") ")
                  .Append(u.Mood).Append(' ').Append(u.Intent.Kind);
                if (u.Intent.Card != CardKind.None) sb.Append('[').Append(u.Intent.Card).Append(']');
                if (u.Intent.Kind == IntentKind.Reposition || u.Intent.Kind == IntentKind.Pursue || u.Intent.Kind == IntentKind.Dash || u.Intent.Kind == IntentKind.Devour
                    || u.Intent.Kind == IntentKind.LockOn || u.Intent.Kind == IntentKind.Snatch || u.Intent.Kind == IntentKind.Flee)
                    sb.Append("→(").Append(u.Intent.Dest.X).Append(',').Append(u.Intent.Dest.Y).Append(')');
                if (u.Intent.Kind == IntentKind.Devour) sb.Append(" 吃").Append(u.Intent.TargetId);
                if (u.Grown > 0) sb.Append(" 吞").Append(u.Grown).Append("层");
            }
            ProbeLog.Line(sb.ToString());
        }


        internal static int SearchLost;


        internal static void LogLine(string line)
        {
            if (_b == null || string.IsNullOrEmpty(line)) return;
            if (_holdLog != null) { _holdLog.Add(line); return; }
            _log.Add(line);
            ProbeLog.Line("[战斗] " + line);
            while (_log.Count > LogKeep) _log.RemoveAt(0);
            Refresh(false);
        }


        private static EventType _noteLastType;
        private static int _noteLastUnit = -1;

        private static readonly HashSet<int> _noteDown = new HashSet<int>();


        private static void Note(BattleEvent e)
        {

            if (OnBattleEvent != null) ProbeLog.Try("战斗中同步护甲物品标签", OnBattleEvent);
            SearchLost = 0;
            EventType prevType = _noteLastType;
            if (e.Type == EventType.Gnawed) { DevGnawNoted++; DevGnawLastId = e.UnitId; }

            if (e.Type == EventType.Searched && _onSearched != null) { _holdLog = new List<string>(); try { _onSearched(e.TargetId); } catch { _holdLog = null; throw; } }



            if (e.Type == EventType.Gave && OnItemGiven != null) ProbeLog.Try("当场扣掉给出的物品", () => OnItemGiven((ItemKind)e.Amount));

            if (e.Type == EventType.Stole && OnItemStolen != null) ProbeLog.Try("当场扣下被偷走的物品", () => OnItemStolen(e.UnitId, (ItemKind)e.Amount));

            if (e.Type == EventType.CardSwiped && OnCardSwiped != null) { int sc = e.Amount; ProbeLog.Try("当场扣掉刷卡用的钥匙卡", () => OnCardSwiped(sc)); }
            if (e.Type == EventType.ArmorFixed && OnArmorFixed != null) ProbeLog.Try("当场扣掉修衬垫用的织物", OnArmorFixed);

            if (e.Type == EventType.UnderLoaded && OnUnderLoaded != null) { AmmoKind uk = (AmmoKind)e.Amount; ProbeLog.Try("当场扣掉补下挂用的榴弹", () => OnUnderLoaded(uk)); }
            if (e.Type == EventType.Bartered) { _barterGot = null; BarterHeld = false; if (OnBartered != null) ProbeLog.Try("换吃喝", () => _barterGot = OnBartered(e.TargetId)); }

            if (e.Type == EventType.Escaped || e.Type == EventType.CarrierLeft) WarnWitnessGone(e.UnitId);
            PositionLog(e);
            AlertBeat(e);
            string line = Describe(e);
            string link = ShotReports.LinkFor(e);

            if (e.Type == EventType.Damaged && e.Amount <= 0 && BlockedForUs(e) == 0 && ArmorNote(_noteLastType) && _noteLastUnit == e.UnitId) line = null;


            if (e.Type == EventType.UnitDown) _noteDown.Add(e.UnitId);
            else if (e.Type == EventType.ShotMiss && _noteDown.Contains(e.TargetId)) line = null;
            _noteLastType = e.Type;
            _noteLastUnit = e.UnitId;

            if (e.Type == EventType.Searched && SearchLost > 0) line = Loc.TN("nightrun.log.searched_lost", SearchLost, SearchLost);

            if (e.Type == EventType.AlertRose && e.Amount > 0 && _log.Count > 0
                && (e.TargetId == AlertSource.Missing && prevType == EventType.MissingFound
                    || (e.TargetId == AlertSource.Junk || e.TargetId == AlertSource.Laser || e.TargetId == AlertSource.Casing) && prevType == EventType.Lured))
            {
                int max = _b.Cfg.AlertBarMax, now = e.From.X;
                string merged = _log[_log.Count - 1];
                if (e.TargetId == AlertSource.Junk)
                    merged = _noteLastLuredUnit > 0 ? Loc.T("nightrun.log.junk_lured_alert", JunkThrownName(), Name(_noteLastLuredUnit), e.Amount, now, max)
                                                    : Loc.T("nightrun.log.junk_thrown_alert", JunkThrownName(), e.Amount, now, max);
                if (e.TargetId == AlertSource.Laser)
                    merged = _noteLastLuredUnit > 0 ? Loc.T("nightrun.log.laser_lured_alert", Name(_noteLastLuredUnit), e.Amount, now, max)
                                                    : Loc.T("nightrun.log.laser_none_alert", e.Amount, now, max);
                if (e.TargetId == AlertSource.Casing)
                    merged = _noteLastLuredUnit > 0 ? Loc.T("nightrun.log.casing_lured_alert", Name(_noteLastLuredUnit), e.Amount, now, max)
                                                    : Loc.T("nightrun.log.casing_none_alert", e.Amount, now, max);
                if (_b.AlertEnteredSuspect(now - e.Amount, now)) merged = Loc.T("nightrun.run.join2", merged, Loc.T("nightrun.log.alert_to_suspect"));
                _log[_log.Count - 1] = merged;
                ProbeLog.Line("[战斗] （并进上一行）" + merged);
                _noteLastType = e.Type;
                _noteLastUnit = e.UnitId;
                return;
            }
            if (e.Type == EventType.Lured) _noteLastLuredUnit = e.UnitId;
            if (e.Type == EventType.LuckSaved && line != null)
            {
                RunSession.LuckSavedToast(line);


                if ((prevType == EventType.EnemyHit || prevType == EventType.EnemyShotHit) && _log.Count > 0)
                {
                    string hit = _log[_log.Count - 1].TrimEnd('。', '.', '！', '!');
                    string luck = line.Length > 1 && char.IsUpper(line[0]) && char.IsLower(line[1]) ? char.ToLowerInvariant(line[0]) + line.Substring(1) : line;
                    _log[_log.Count - 1] = Loc.T("nightrun.log.luck_saved_after_hit", hit, luck);
                    ProbeLog.Line("[战斗] （并进上一行）" + _log[_log.Count - 1]);
                    return;
                }
            }
            if (line != null)
            {
                ProbeLog.Line("[战斗] " + line);
                _log.Add(line + link);
            }
            if (_holdLog != null && e.Type == EventType.Searched)
            {
                List<string> held = _holdLog;
                _holdLog = null;
                foreach (string h in held) { _log.Add(h); ProbeLog.Line("[战斗] " + h); }
            }
            while (_log.Count > LogKeep) _log.RemoveAt(0);
        }


        private static List<string> _holdLog;


        public static Func<int, string> OnBartered;

        public static Action<ItemKind> OnItemGiven;


        public static Action<int, ItemKind> OnItemStolen;

        public static Action OnArmorFixed;

        public static Action<int> OnCardSwiped;

        public static Action OnBattleEvent;

        public static Action<AmmoKind> OnUnderLoaded;
        private static string _barterGot;

        public static bool BarterHeld;
    }
}
