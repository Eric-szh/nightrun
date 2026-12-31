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

        private static readonly Color TintLand = new Color(0.85f, 0.88f, 1.00f, 0.40f);


        private static bool GrenadeHandNow()
        {
            if (_b == null) return false;
            int g = GunHand();
            WeaponSpec w = g >= 0 ? _b.WeaponInHand(g) : null;
            return w != null && w.FiresGrenade;
        }


        private static void DrawGrenadeAim(Unit p, int gun, Pos aim)
        {
            ShotPreview v = _b.PreviewShotAt(gun, aim);
            string why;
            bool canFire = CanDo(BattleAction.ShootAt(gun, aim), out why);
            DrawPeek(p, v);
            DrawAimLine(v, aim, canFire);
            if (!canFire)
            {

                string reason = WhyText.Say(WhySay.GrenadeBadge, why, _b.Cfg.GrenadeRangeMax) ?? RefusedShort(BattleAction.ShootAt(gun, aim));
                Badge(aim, Loc.T("nightrun.battle.badge_cannot_shoot"), reason, Ui.Dim);
                return;
            }

            var rowList = new List<string> { Loc.T("nightrun.battle.badge_grenade_land", GrenadeShort(v.GrenadeKind), v.LandPct) };
            if (!_b.MyHand(gun).Weapon.UnderNow) rowList.Add(JamLine(_b.MyHand(gun), v.JamPermille));
            string[] rows = rowList.ToArray();
            if (v.Fan == null || v.Fan.Count == 0)
            {
                Badge(aim, Loc.T("nightrun.battle.badge_grenade_none"), Loc.T("nightrun.battle.badge_fan_none_2"), Ui.Dim, rows);
                return;
            }
            HpAim(BattleAction.ShootAt(gun, aim), v.Fan.ConvertAll(f => f.UnitId).ToArray());
            for (int i = 0; i < v.Fan.Count; i++)
            {
                FanHit f = v.Fan[i];
                _badgeLead = v.Fan.Count > 1;
                _badgeTight = i > 0;
                try
                {
                    if (f.Shielded) { Badge(f.Pos, Loc.T("nightrun.battle.badge_grenade_shielded"), Loc.T("nightrun.battle.badge_grenade_edge"), Ui.Dim, i == 0 ? rows : null); continue; }
                    string second = f.Pos == aim ? Loc.T("nightrun.battle.badge_grenade_center") : Loc.T("nightrun.battle.badge_grenade_edge");
                    string main = f.Dodge > 0 ? Loc.T("nightrun.battle.badge_grenade_damage", f.Damage, f.DodgeDamage, f.Dodge) : Loc.T("nightrun.battle.badge_damage", f.Damage);
                    Badge(f.Pos, main, second, Ui.Bad, i == 0 ? rows : null);
                }
                finally { _badgeLead = false; _badgeTight = false; }
            }
        }


        private static string GrenadeFlyId(AmmoKind k)
        {
            return GameBridge.Fallback101(AmmoDefs.Grenade(k).Id);
        }


        internal static string DevGrenadeFlyIcons(out bool all)
        {
            all = true;
            var rows = new List<string>();
            foreach (AmmoKind k in new[] { AmmoKind.Standard, AmmoKind.Piercing, AmmoKind.NonLethal, AmmoKind.Airburst })
            {
                Sprite s = FlyIcon(GrenadeFlyId(k));
                if (s == null) all = false;
                rows.Add(k + "=" + (s != null ? s.name : "拿不到"));
            }
            return string.Join("、", rows.ToArray());
        }





        private static float PlayGrenade(BattleEvent e, int index)
        {
            int pid = e.UnitId;
            WeaponSpec gun = ShooterGun(e.UnitId);
            float lead = StartPeek(pid, PosOf(pid), e.From);
            FxPoint aimPt = FxBody(e.To), a = MuzzleAt(pid, e.From, aimPt, -1);
            Pos to = e.To;
            Action muzzle = () =>
            {
                MuzzleFire(pid, gun, a, aimPt, -1, ShotArt.BigFlash);
                GunSound(gun);
            };
            if (lead > 0f) After(lead, muzzle); else muzzle();
            float fly = 0f;
            Action boom = () =>
            {
                PlayMine("榴弹落地", "fx_flash_bang");
                MarkLoud();
                MarkScorch(to);

                foreach (Pos p in _b.GrenadeCells((AmmoKind)e.Roll, to))
                {
                    Image img = Ui.Box(_fxLayer, _ox + p.X * _cell, _oy + p.Y * _cell, _cell, _cell, new Color(1f, 0.62f, 0.25f, 0.55f));
                    img.raycastTarget = false;
                    img.gameObject.AddComponent<FadeFx>().Begin(0.10f, 0.25f, 1f);
                }
                Shake(0.06f, 0.18f);
            };
            if (_fxLayer != null)
            {
                Sprite icon = FlyIcon(GrenadeFlyId((AmmoKind)e.Roll));
                if (lead > 0f) { After(lead, () => Arc(e.From, to, icon, () => boom())); fly = lead + 0.40f; }
                else fly = Arc(e.From, to, icon, () => boom());
            }
            else boom();
            return fly + 0.05f + EndPeekIfLast(pid, index, fly);
        }
    }
}
