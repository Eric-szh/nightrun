using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{







    internal static partial class BattleView
    {

        private static bool GrenadeHandNow()
        {
            if (_b == null) return false;
            int g = GunHand();
            WeaponSpec w = g >= 0 ? _b.WeaponInHand(g) : null;
            return w != null && w.FiresGrenade;
        }


        private static string GrenadeBadgeWhy(string why)
        {
            switch (why)
            {
                case "close": return Loc.T("nightrun.battle.badge_grenade_close");
                case "far": return Loc.T("nightrun.battle.badge_grenade_far", _b.Cfg.GrenadeRangeMax);
                case "target": return Loc.T("nightrun.battle.badge_grenade_target");
                case "underempty": return Loc.T("nightrun.battle.badge_grenade_underempty");
                default: return null;
            }
        }


        private static string GrenadeHintWhy(string why)
        {
            switch (why)
            {
                case "close": return Loc.T("nightrun.battle.grenade_close");
                case "far": return Loc.T("nightrun.battle.grenade_far", _b.Cfg.GrenadeRangeMax);
                case "target": return Loc.T("nightrun.battle.grenade_target");
                case "underempty": return Loc.T("nightrun.battle.grenade_underempty");
                default: return null;
            }
        }


        private static void DrawGrenadeAim(Unit p, int gun, Pos aim)
        {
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

                string reason = GrenadeBadgeWhy(why) ?? (v.Jammed ? Loc.T("nightrun.battle.badge_jammed")
                    : !v.Loaded ? Loc.T("nightrun.battle.badge_empty")
                    : Loc.T("nightrun.battle.badge_no_ap_2"));
                Badge(aim, Loc.T("nightrun.battle.badge_cannot_shoot"), reason, Ui.Dim);
                return;
            }

            string[] rows = _b.MyHand(gun).Weapon.UnderNow ? null : new[] { JamLine(_b.MyHand(gun), v.JamPermille) };
            if (v.Fan == null || v.Fan.Count == 0)
            {
                Badge(aim, Loc.T("nightrun.battle.badge_grenade_none"), Loc.T("nightrun.battle.badge_fan_none_2"), Ui.Dim, rows);
                return;
            }
            for (int i = 0; i < v.Fan.Count; i++)
            {
                FanHit f = v.Fan[i];
                string second = f.Pos == aim ? Loc.T("nightrun.battle.badge_grenade_center") : Loc.T("nightrun.battle.badge_grenade_edge");
                _badgeLead = v.Fan.Count > 1;
                _badgeTight = i > 0;
                try { Badge(f.Pos, Loc.T("nightrun.battle.badge_damage", f.Damage), second, Ui.Bad, i == 0 ? rows : null); }
                finally { _badgeLead = false; _badgeTight = false; }
            }
        }





        private static float PlayGrenade(BattleEvent e, int index)
        {
            int pid = e.UnitId;
            Unit shooter = _b.Find(e.UnitId);
            WeaponSpec gun = shooter == _b.Player ? ShotGun() : shooter != null && shooter.Gun != null ? shooter.Gun.Weapon : null;
            float lead = StartPeek(pid, PosOf(pid), e.From);
            Vector2 a = Chest(e.From), aimPt = Chest(e.To);
            Pos to = e.To;
            Action muzzle = () =>
            {
                if (!Suppressed(gun)) MuzzleFlash.Spawn(_fxLayer, a, aimPt, _cell, 1.5f);
                GunSound(gun);
            };
            if (lead > 0f) After(lead, muzzle); else muzzle();
            float fly = 0f;
            Action boom = () =>
            {
                PlayMine("榴弹落地", "fx_flash_bang");
                MarkLoud();
                Burst3(to, new Color(1f, 0.62f, 0.25f, 0.55f), 0.10f, 0.25f);
                Shake(0.06f, 0.18f);
            };
            if (_fxLayer != null)
            {
                if (lead > 0f) { After(lead, () => Arc(e.From, to, null, () => boom())); fly = lead + 0.40f; }
                else fly = Arc(e.From, to, null, () => boom());
            }
            else boom();
            return fly + 0.05f + EndPeekIfLast(pid, index, fly);
        }
    }
}
