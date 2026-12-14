using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{









    internal static partial class BattleView
    {
        private static bool _fanAim;
        private static Pos? _fanCell;


        private const int BlastPellets = 8;

        private const float BlastEdgeInset = 2f;

        private const float PelletReach = 0.55f;

        private const float PelletMissMax = 0.3f, PelletOver = 1.0f;


        private static bool ShotgunHandNow()
        {
            if (_b == null) return false;
            int g = GunHand();
            WeaponSpec w = g >= 0 ? _b.WeaponInHand(g) : null;
            return w != null && (w.Shotgun || w.FiresGrenade || BandHandNow());
        }


        private static bool FanOn()
        {
            if (!_fanAim) return false;
            if (_b == null || _b.IsOver || _playing || !ShotgunHandNow()) { _fanAim = false; return false; }
            return true;
        }


        internal static bool DevFanAiming { get { return FanOn(); } }


        internal static Pos? DevFanCell { get { return FanOn() ? FanAimCell() : null; } }


        internal static int DevBadgeCount { get; private set; }


        internal static string DevName(int unitId) { return _b == null ? "" : Name(unitId); }


        internal static int DevBadgeLeads { get; private set; }


        private static bool _badgeTight, _badgeLead;


        internal static void DevFanButton() { OnFireButton(); }


        private static Pos? FanAimCell()
        {
            if (_hoverX >= 0 && _b != null)
            {
                Pos h = new Pos(_hoverX, _hoverY), o;
                if (_b.CanAimAt(h, out o)) _fanCell = h;
            }
            return _fanCell;
        }










        private static bool HoverUnaimableFoe()
        {
            if (_b == null || _hoverX < 0) return false;
            Pos h = new Pos(_hoverX, _hoverY), o;
            if (_b.ShotTargetAt(h) == null || _b.CanAimAt(h, out o)) return false;
            int gun = GunHand();
            if (_fanCell.HasValue && gun >= 0 && _b.CanAimAt(_fanCell.Value, out o))
            {
                ShotPreview v = _b.PreviewShotAt(gun, _fanCell.Value);
                if (v.Visible && v.Fan != null && v.Fan.Exists(f => f.Pos == h)) return false;
            }
            return true;
        }


        private static Pos? NearestFoeCell()
        {
            Unit p = _b.Player, best = null;
            int bestD = int.MaxValue;
            foreach (Unit u in _b.Units)
            {
                if (!IsFoe(u) || !InSights(p, u)) continue;
                int d = Math.Abs(u.Pos.X - p.Pos.X) + Math.Abs(u.Pos.Y - p.Pos.Y);
                if (d < bestD) { bestD = d; best = u; }
            }
            return best == null ? (Pos?)null : best.Pos;
        }


        private static void EnterFan(Pos? at)
        {
            ClearPending();
            if (BandBlocksFire()) { _hint = Loc.T("nightrun.battle.band_walked"); Refresh(false); return; }
            _fanAim = true;
            if (_tipLayer != null) Clear(_tipLayer);
            Pos o;
            _fanCell = at.HasValue && _b.CanAimAt(at.Value, out o) ? at : null;
            _hint = BandHandNow() ? BandHint()
                : GrenadeHandNow() ? Loc.T("nightrun.battle.grenade_aim_hint", _b.Cfg.CostAttack, _b.Cfg.GrenadeDamageCenter, _b.Cfg.GrenadeDamageEdge)
                                     : Loc.T("nightrun.battle.fan_aim_hint", _b.ShotCost(_b.WeaponInHand(GunHand())));
            Refresh(false);
        }

        private static void FanCancel()
        {
            ClearPending();
            _hint = Loc.T("nightrun.battle.cancelled");
            Refresh(false);
        }


        private static void FanFire(Pos? cell)
        {
            if (BandHandNow()) { BandClick(cell); return; }
            int gun = GunHand();
            if (!cell.HasValue || gun < 0) { _hint = Loc.T("nightrun.battle.attack_no_sight"); Refresh(false); return; }
            BattleAction a = BattleAction.ShootAt(gun, cell.Value);
            string why;
            if (CanDo(a, out why)) { _fanAim = false; Do(a, ""); return; }
            HeldItem held = _b.MyHand(gun);
            if (why == "underempty") _hint = GrenadeHintWhy(why);
            else if (held.Weapon.UnderNow && GrenadeHintWhy(why) != null) _hint = GrenadeHintWhy(why);
            else if (held.Jammed) _hint = Loc.T("nightrun.battle.attack_jammed");
            else if (held.Loaded <= 0) _hint = Loc.T("nightrun.battle.attack_mag_empty");
            else if (why == "bipod") _hint = Loc.T("nightrun.skill.why_bipod");
            else if (why == "sight") _hint = Loc.T("nightrun.battle.attack_no_sight");
            else if (GrenadeHintWhy(why) != null) _hint = GrenadeHintWhy(why);
            else _hint = OrEndTurn(Loc.T("nightrun.battle.attack_shoot_ap", _b.ShotCost(_b.WeaponInHand(GunHand()))));
            Refresh(false);
        }









        private static void FanClick(int x, int y, bool right)
        {
            if (right) { FanCancel(); return; }
            Pos c = new Pos(x, y), o;
            bool sameAsHover = _hoverX < 0 || (_hoverX == x && _hoverY == y);
            if (sameAsHover && _b.CanAimAt(c, out o)) _fanCell = c;
            Pos? cell = !BandHandNow() && HoverUnaimableFoe() ? null : FanAimCell();
            if (!cell.HasValue) { _hint = Loc.T("nightrun.battle.attack_no_sight"); Refresh(false); return; }
            FanFire(cell);
        }


        private static void DrawFanAim(Unit p)
        {
            int gun = GunHand();
            Pos? cell = FanAimCell();
            if (gun < 0) return;
            if (!cell.HasValue || (!BandHandNow() && HoverUnaimableFoe()))
            {
                if (_hoverX >= 0) Badge(new Pos(_hoverX, _hoverY), Loc.T("nightrun.battle.los_blocked"), Loc.T("nightrun.battle.badge_cannot_shoot"), Ui.Bad);
                return;
            }
            Pos aim = cell.Value;
            if (BandHandNow()) { DrawBandAim(p, gun, aim); return; }
            if (GrenadeHandNow()) { DrawGrenadeAim(p, gun, aim); return; }
            ShotPreview v = _b.PreviewShotAt(gun, aim);
            string why;
            bool canFire = CanDo(BattleAction.ShootAt(gun, aim), out why);
            Vector2 a = Chest(v.From), b = Chest(aim);
            if (v.Peek)
            {
                Vector2 s0 = Center(p.Pos), s1 = Center(v.From);
                float inset = Mathf.Round(_cell * 0.10f);
                Color pc = new Color(1f, 1f, 1f, 0.6f);
                Ui.Line(_aimLayer, s0.x, s0.y, s1.x, s1.y, 2f, pc);
                _aimSegs.Add(new KeyValuePair<Vector2, Vector2>(s0, s1));
                Ui.Frame(_aimLayer, _ox + v.From.X * _cell + inset, _oy + v.From.Y * _cell + inset, _cell - 2f * inset, _cell - 2f * inset, 2f, pc);
            }
            Color line = canFire ? new Color(1f, 1f, 1f, 0.9f) : new Color(0.7f, 0.7f, 0.7f, 0.45f);
            Ui.Line(_aimLayer, a.x, a.y, b.x, b.y, 2f, line);
            _aimSegs.Add(new KeyValuePair<Vector2, Vector2>(a, b));
            Ui.Box(_aimLayer, b.x - 4f, b.y - 4f, 8f, 8f, line);
            if (!canFire)
            {
                string reason = why == "gunshy" ? Loc.T("nightrun.perk.gunshy_why")
                    : v.Jammed ? Loc.T("nightrun.battle.badge_jammed")
                    : !v.Loaded ? Loc.T("nightrun.battle.badge_empty")
                    : v.BipodBlocked ? Loc.T("nightrun.skill.badge_bipod")
                    : why == "stamina" ? Loc.T("nightrun.battle.need_stamina", _b.ShotStamina(gun))
                    : Loc.T("nightrun.battle.badge_no_ap_2");
                Badge(aim, Loc.T("nightrun.battle.badge_cannot_shoot"), reason, Ui.Dim);
                return;
            }
            string[] rows = FanRows(v, gun, aim);
            string kick = DrawKickPreview(gun, aim);
            if (kick != null) { var more = new List<string>(rows); more.Insert(0, kick); rows = more.ToArray(); }
            if (v.Fan == null || v.Fan.Count == 0)
            {
                Badge(aim, Loc.T("nightrun.battle.badge_fan_none"), Loc.T("nightrun.battle.badge_fan_none_2"), Ui.Dim, rows);
                return;
            }
            for (int i = 0; i < v.Fan.Count; i++)
            {
                FanHit f = v.Fan[i];


                string big = f.Pos == aim && v.Sneak ? Loc.T("nightrun.battle.badge_pellet_avg", v.SneakDamage)
                    : Loc.T("nightrun.battle.badge_pellet_dmg", f.AvgDamage, f.MinDamage, f.MaxDamage);
                string second = Loc.T("nightrun.battle.badge_pellet_any", f.AnyHitPct)
                    + (v.Rounds != AmmoKind.Standard && i == 0 ? Loc.T("nightrun.battle.badge_ammo", AmmoKeys.Name(v.Rounds)) : "");


                Unit fu = _b.Find(f.UnitId);
                Unit sh = fu != null ? _b.ShieldFor(fu) : null;
                string[] myRows = i == 0 ? rows : null;

                if (f.PassedThrough && f.PassFrom >= 0)
                {
                    var withPass = new List<string> { Loc.T("nightrun.battle.row_passed", Name(f.PassFrom)) };
                    if (myRows != null) withPass.AddRange(myRows);
                    myRows = withPass.ToArray();
                }
                if (sh != null)
                {
                    ShieldFrame(sh.Id);
                    var withShield = new List<string> { Loc.T("nightrun.battle.row_shielded", Name(sh.Id)) };
                    if (myRows != null) withShield.AddRange(myRows);
                    myRows = withShield.ToArray();
                }
                _badgeLead = v.Fan.Count > 1;
                _badgeTight = i > 0;
                try { Badge(f.Pos, big, second, ChanceColor(f.AnyHitPct), myRows); }
                finally { _badgeLead = false; _badgeTight = false; }
            }
        }





        private static string[] FanRows(ShotPreview v, int gun, Pos aim)
        {
            var rows = new List<string>();
            HeldItem held = _b.MyHand(gun);
            bool crit = v.CritStyle > 0 && !v.CritImmune;
            if (!DetailOn)
            {

                if (crit) rows.Add(CritShortRow(v.CritPermille));
                rows.Add(JamRow(held, v.JamPermille));
                rows.Add(DetailHint());
                return rows.ToArray();
            }
            if (v.AimStacks > 0)
            {
                rows.Add(TableRow(AimDamageRow(v.AimStacks, _b.AimDamageTextOf(_b.WeaponInHand(gun), v.AimStacks))));
                if (v.AimOverflowBonus > 0) CalcRows(rows, Loc.T("nightrun.skill.row_aim_overflow", v.AimOverflowBonus));
            }
            if (v.Sneak) rows.Add(TableRow(Loc.T("nightrun.skill.row_sneak", v.SneakDamage)));
            if (v.Rounds == AmmoKind.Piercing) rows.Add(TableRow(Loc.T("nightrun.battle.row_piercing", _b.Cfg.ArmorPierceAp)));
            else if (v.Rounds == AmmoKind.NonLethal) rows.Add(Loc.T("nightrun.battle.row_nonlethal", _b.Cfg.NonLethalDamagePct));
            if (crit) rows.Add(CritRow(CritLine(v.CritPermille, v.CritStyle, v.CritComposure)));
            rows.Add(Rule);
            if (v.Peek) rows.Add(Loc.T("nightrun.battle.row_peek"));
            rows.Add(JamRow(held, v.JamPermille));
            return rows.ToArray();
        }




        private static bool LaterBarrel(WeaponSpec gun, BattleEvent e, int index)
        {
            if (gun == null || gun.Barrels == 0) return false;
            for (int i = index - 1; i >= 0; i--)
            {
                BattleEvent n = _queue[i];
                if (n.Type == EventType.ShotgunBlast) return n.UnitId == e.UnitId;
                if (n.Type == EventType.DualShot || n.Type == EventType.Moved || n.Type == EventType.RoundStart) return false;
            }
            return false;
        }











        private static float PlayBlast(BattleEvent e, int index)
        {

            int pid = e.UnitId;
            Unit shooter = _b.Find(e.UnitId);
            var fan = new List<int>();
            int groupEnd = BlastFan(index, fan);
            foreach (int j in fan) _volleyEarly.Add(j);
            float lead = StartPeek(pid, PosOf(pid), e.From);
            WeaponSpec gun = shooter == _b.Player ? ShotGun() : shooter != null && shooter.Gun != null ? shooter.Gun.Weapon : null;
            Vector2 a = Chest(e.From), aimPt = Chest(e.To);
            bool later = LaterBarrel(gun, e, index);
            Action muzzle = () =>
            {
                if (later) return;
                if (!Suppressed(gun)) MuzzleFlash.Spawn(_fxLayer, a, aimPt, _cell, 1.5f);
                GunSound(gun);
            };
            if (lead > 0f) After(lead, muzzle); else muzzle();
            for (int i = index + 1; i < _queue.Count; i++)
            {
                BattleEvent n = _queue[i];
                if (n.Type == EventType.Noise && n.TargetId == NoiseKind.Gunshot) { if (Ring(n, i)) _ringEarly.Add(i); break; }
                if (n.Type == EventType.Moved || n.Type == EventType.RoundStart || n.Type == EventType.ShotgunBlast) break;
            }


            var ids = new List<int>(); var hit = new List<bool>(); var chest = new List<Vector2>();
            foreach (int j in fan)
            {
                BattleEvent n = _queue[j];
                ids.Add(n.TargetId); hit.Add(n.Type == EventType.ShotHit || n.Type == EventType.EnemyShotHit); chest.Add(Chest(PosOf(n.TargetId)));
            }

            var pellets = new List<int>();
            for (int j = index + 1; j < _queue.Count && _queue[j].Type == EventType.ShotgunPellet; j++) pellets.Add(j);
            if (pellets.Count > 0) return PlayPellets(index, lead, a, fan, groupEnd, ids, hit, chest, pellets, pid);
            Vector2 axis = aimPt - a;
            if (axis.sqrMagnitude < 1f) axis = new Vector2(1f, 0f);
            Vector2 ax = axis.normalized, nrm = new Vector2(-ax.y, ax.x);
            float halfDeg = Mathf.Max(1f, (float)(gun != null ? GunGrowth.ConeHalfDeg(_b.Cfg, gun) : _b.Cfg.Class(GunKind.Shotgun).ConeMaxDeg) - BlastEdgeInset), reach = (gun != null ? gun.RangeMax : _b.Cfg.ShotgunRangeMax) * _cell;
            var dirs = new List<Vector2>();
            var owner = new List<int>();
            for (int k = 0; k < BlastPellets; k++)
            {
                float ang = halfDeg * ((k + 0.5f) / BlastPellets * 2f - 1f) * Mathf.Deg2Rad;
                Vector2 d = ax * Mathf.Cos(ang) + nrm * Mathf.Sin(ang);
                int best = -1; float bd = float.MaxValue;
                for (int i = 0; i < ids.Count; i++)
                {
                    float dist = PerpCells(a, d, chest[i]);
                    if (dist < bd) { bd = dist; best = i; }
                }
                dirs.Add(d); owner.Add(best >= 0 && bd <= PelletReach ? best : -1);
            }

            for (int i = 0; i < ids.Count; i++)
            {
                if (!hit[i] || owner.Contains(i)) continue;
                int pick = -1; float bd = float.MaxValue;
                for (int k = 0; k < dirs.Count; k++)
                {
                    int o = owner[k];
                    bool spare = o < 0 || !hit[o] || CountOwner(owner, o) > 1;
                    if (!spare) continue;
                    float dist = PerpCells(a, dirs[k], chest[i]);
                    if (dist < bd) { bd = dist; pick = k; }
                }
                if (pick >= 0) owner[pick] = i;
                else { dirs.Add((chest[i] - a).normalized); owner.Add(i); }
            }

            float longest = 0f;
            var count = new int[ids.Count];
            var land = new float[ids.Count];
            for (int i = 0; i < ids.Count; i++) land[i] = hit[i] ? float.MaxValue : lead + Tracer.FlyTime(a, chest[i], _cell, true);
            for (int k = 0; k < dirs.Count; k++)
            {
                Vector2 d = dirs[k], end;
                int o = owner[k];
                if (o >= 0 && hit[o])
                {
                    int c = count[o]++;
                    Vector2 toP = (chest[o] - a).normalized, np = new Vector2(-toP.y, toP.x);
                    float frac = ((c * 3 + ids[o] * 7 + k) % 5) / 4f;
                    end = chest[o] + np * (((c & 1) == 0 ? 1f : -1f) * frac * (_b.Cfg.BulletBodyHalfMilli / 1000f) * _cell);
                }
                else if (o >= 0)
                {
                    Vector2 v = chest[o] - a, toP = v.normalized, np = new Vector2(-toP.y, toP.x);
                    Vector2 onRay = a + d * Vector2.Dot(d, v);
                    float side = Vector2.Dot(onRay - chest[o], np);
                    float sgn = Mathf.Abs(side) > _cell * 0.02f ? Mathf.Sign(side) : ((k & 1) == 0 ? 1f : -1f);
                    float mm = ((k * 5 + ids[o]) % 5) / 4f * PelletMissMax;
                    Vector2 pass = chest[o] + np * (sgn * (_b.Cfg.BulletBodyEdgeMilli / 1000f + mm * (_b.Cfg.BulletMissMaxMilli / 1000f)) * _cell);
                    Vector2 far = pass + (pass - a).normalized * (PelletOver * _cell);
                    if ((far - a).magnitude > reach && (pass - a).magnitude < reach) far = a + (far - a).normalized * reach;
                    end = WallClip(a, e.From, far);
                }
                else end = WallClip(a, e.From, a + d * reach);
                float delay = (k % 3) * 0.012f, fly = Tracer.FlyTime(a, end, _cell, true);
                Vector2 pa = a, pb = end;
                Action go = () => Tracer.Spawn(_fxLayer, pa, pb, _cell, true);
                if (lead + delay > 0f) After(lead + delay, go); else go();
                longest = Mathf.Max(longest, delay + fly);
                if (o >= 0 && hit[o]) land[o] = Mathf.Min(land[o], lead + delay + fly);
            }

            if (fan.Count > 0 && groupEnd > index)
            {
                StartLand(groupEnd);
                _landAt[index] = 0f;
                for (int i = 0; i < fan.Count; i++)
                    _landAt[fan[i]] = land[i] < float.MaxValue ? land[i] : lead + Tracer.FlyTime(a, chest[i], _cell, true);
            }
            return lead + longest + 0.03f + EndPeekIfLast(pid, index, lead + longest + 0.03f);
        }






        private static float PlayPellets(int index, float lead, Vector2 a, List<int> fan, int groupEnd,
            List<int> ids, List<bool> hit, List<Vector2> chest, List<int> pellets, int pid)
        {
            float longest = 0f;
            var land = new float[ids.Count];
            for (int i = 0; i < ids.Count; i++) land[i] = float.MaxValue;
            for (int k = 0; k < pellets.Count; k++)
            {
                BattleEvent p = _queue[pellets[k]];
                Vector2 end = ChestAt(p.EndX / 1000f, p.EndY / 1000f);
                Vector2 from = p.HasStart ? ChestAt(p.StartX / 1000f, p.StartY / 1000f) : a;
                float delay = (k % 3) * 0.012f, fly = Tracer.FlyTime(from, end, _cell, true);
                Vector2 pa = from, pb = end;
                bool spark = p.Outcome == (int)ShotOutcome.Cover;
                Action go = () =>
                {
                    float f = Tracer.Spawn(_fxLayer, pa, pb, _cell, true);
                    if (spark) After(f, () => Sparks.Spawn(_fxLayer, pb, pa, _cell));
                };
                if (lead + delay > 0f) After(lead + delay, go); else go();
                longest = Mathf.Max(longest, delay + fly);
                if (p.TargetId >= 0)
                {
                    int o = ids.IndexOf(p.TargetId);
                    if (o >= 0 && hit[o]) land[o] = Mathf.Min(land[o], lead + delay + fly);
                }
            }
            if (fan.Count > 0 && groupEnd > index)
            {
                StartLand(groupEnd);
                _landAt[index] = 0f;
                for (int i = 0; i < fan.Count; i++)
                    _landAt[fan[i]] = land[i] < float.MaxValue ? land[i] : lead + Tracer.FlyTime(a, chest[i], _cell, true);
            }
            return lead + longest + 0.03f + EndPeekIfLast(pid, index, lead + longest + 0.03f);
        }






        private static int BlastFan(int i, List<int> fan)
        {
            fan.Clear();
            int need = _queue[i].Amount, shooter = _queue[i].UnitId;
            Unit by = _b.Find(shooter);
            bool ours = by != null && by.IsAlly;
            for (int j = i + 1; j < _queue.Count && fan.Count < need; j++)
            {
                BattleEvent n = _queue[j];
                if (n.Type == EventType.Moved || n.Type == EventType.RoundStart || n.Type == EventType.ShotgunBlast) break;
                if (ours && (n.Type == EventType.ShotHit || n.Type == EventType.ShotMiss) && n.UnitId == shooter) fan.Add(j);

                else if (!ours && (n.Type == EventType.EnemyShotHit || n.Type == EventType.EnemyShotMiss) && n.UnitId == shooter) fan.Add(j);
            }
            if (fan.Count == 0) return -1;
            int end = fan[fan.Count - 1];
            while (end + 1 < _queue.Count && BurstResult(_queue[end + 1].Type)) end++;
            return end;
        }

        private static int CountOwner(List<int> owner, int who)
        {
            int n = 0;
            foreach (int o in owner) if (o == who) n++;
            return n;
        }


        private static float PerpCells(Vector2 a, Vector2 d, Vector2 p)
        {
            Vector2 v = p - a;
            if (Vector2.Dot(v, d) <= 0f) return 99f;
            return Mathf.Abs(d.x * v.y - d.y * v.x) / _cell;
        }


        private static Vector2 WallClip(Vector2 a, Pos from, Vector2 end)
        {
            Vector2 d = end - a;
            float len = d.magnitude;
            if (len < 1f) return end;
            Vector2 dir = d / len, last = a;
            float step = _cell * 0.2f;
            for (float s = step; s <= len; s += step)
            {
                Vector2 pt = a + dir * s;
                int cx = Mathf.FloorToInt((pt.x - _ox) / _cell), cy = Mathf.FloorToInt((pt.y - _oy) / _cell);
                Pos c = new Pos(cx, cy);
                if (c == from) { last = pt; continue; }
                if (!_b.Grid.InBounds(c) || IsWall(cx, cy) || ShownClosedAt(c)) return last;
                last = pt;
            }
            return end;
        }
    }
}
