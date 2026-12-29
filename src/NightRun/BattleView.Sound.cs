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



        private static void PumpEvents()
        {
            Battle _b = PlayScreen.Truth;
            if (_eventsShown >= _b.Events.Count) return;
            for (; _eventsShown < _b.Events.Count; _eventsShown++) Note(_b.Events[_eventsShown], _eventsShown + 1 < _b.Events.Count ? _b.Events[_eventsShown + 1] : (BattleEvent?)null);
            PlayedOut();
        }


        internal static void TellNow() { if (!_playing) PumpEvents(); }


        private static WeaponSpec PlayerGun()
        {
            WeaponSpec w = _b.WeaponInHand(_hand);
            if (w != null && w.IsGun) return w;
            for (int h = 0; h < 2; h++)
            {
                w = _b.WeaponInHand(h);
                if (w != null && w.IsGun) return w;
            }
            return null;
        }



        private static readonly HashSet<string> _soundsLogged = new HashSet<string>();

        private static void SoundLog(string what, string used, bool ok)
        {
            if (_soundsLogged.Add(used + (ok ? "|ok" : "|fail"))) ProbeLog.Line("[声音] " + what + " " + used + (ok ? " 播了" : " 没播成"));
            if (_devSoundsSeen.Add(used + (ok ? "|ok" : "|fail"))) (ok ? DevSoundsOk : DevSoundsFailed).Add(what + " " + used);
        }

        private static readonly HashSet<string> _devSoundsSeen = new HashSet<string>();

        internal static readonly List<string> DevSoundsOk = new List<string>(), DevSoundsFailed = new List<string>();
        private static int _shotVariant;
        private static int _hitVariant;






        private static void HitSound(bool armor, Unit who = null)
        {
            string own = armor ? null : AllySound(who, AllyFields.Hurt);
            string key = own != null ? own : armor ? "hit_armor" : ((_hitVariant++ & 1) == 0 ? "hit_flesh_a" : "hit_flesh_b");
            MarkLoud();
            ProbeLog.Try("命中声", () =>
            {
                bool ok = own != null ? PlayLayered(own) : PlayModLayered(key);
                SoundLog(own != null ? "命中（他自己的声音）" : armor ? "命中（护甲挡住）" : "命中", key, ok);
            });
        }










        private static bool PlayLayered(string id)
        {
            if (!AudioManager.Exists) return false;
            AudioManager am = AudioManager.Instance;
            if (am == null || am.audioSource == null || am.audioDirectory == null || !am.audioDirectory.HasAudioClip(id)) return false;
            AudioClip clip = am.audioDirectory.GetAudioClip(id);
            if (clip == null) return false;
            am.audioSource.PlayOneShot(clip);
            return true;
        }


        private static void PlayModSound(string source, string key)
        {
            if (source == NightRunMod.Id && key == TurretSfx.Mend) MachineSound.Ratchet();
            else PlayLayered(TurretSfx.IdOf(source, key));
        }


        private static bool PlayModLayered(string key)
        {
            return PlayLayered(ModHelper.GetSoundIdentifier(NightRunMod.Id, key)) || ModHelper.PlaySound(NightRunMod.Id, key);
        }





        private static bool BulletLanded(int index, int id)
        {
            int j = index - 1;
            while (j >= 0 && (_queue[j].Type == EventType.AimLost || ArmorNote(_queue[j].Type))) j--;
            if (j < 0) return false;
            BattleEvent p = _queue[j];
            return (p.Type == EventType.ShotHit || p.Type == EventType.EnemyShotHit || p.Type == EventType.StrayHit || p.Type == EventType.Pierced) && p.TargetId == id;
        }


        private static bool MeleeLanded(int index, int id)
        {

            for (int j = index - 1; j >= 0 && j >= index - 8; j--)
            {
                BattleEvent p = _queue[j];
                if (p.Type == EventType.MeleeHit || p.Type == EventType.EnemyHit) return p.TargetId == id;
                if (p.Type == EventType.MeleeMiss || p.Type == EventType.EnemyMiss || p.Type == EventType.ShotHit || p.Type == EventType.ShotMiss
                    || p.Type == EventType.EnemyShotHit || p.Type == EventType.Damaged) return false;
            }
            return false;
        }


        private static WeaponClass PlayerMeleeClass()
        {

            if (_strikeHand >= 0 && _strikeHand < _b.MyHandCount)
            {
                HeldItem sh = _b.MyHand(_strikeHand);
                if (sh != null && sh.Weapon != null && sh.Weapon.IsMelee) return sh.Weapon.Class;
            }
            foreach (int h in new[] { _hand, 1 - _hand })
            {
                HeldItem held = _b.MyHand(h);
                if (held != null && held.Weapon != null && held.Weapon.IsMelee) return held.Weapon.Class;
            }
            return WeaponClass.Unarmed;
        }





        private static void SwingSound(WeaponClass cls)
        {
            bool blade = cls == WeaponClass.Blade || cls == WeaponClass.HeavyBlade;
            string key = (blade ? "swing_blade_" : "swing_blunt_") + ((_swingVariant++ & 1) == 0 ? "a" : "b");
            ProbeLog.Try("挥动声", () =>
            {
                bool ok = PlayModLayered(key);
                SoundLog("挥动", key, ok);
            });
        }
        private static int _swingVariant;

        private static bool Suppressed(WeaponSpec w) { return w != null && w.Suppressed > 0; }






        private static void Fire(int index, bool first, WeaponSpec gun, Vector2 a, Vector2 b, Vector2 hitAt, Pos? missAt, float lead, bool muzzle = true)
        {
            Action go = () =>
            {
                if (muzzle && !Suppressed(gun)) MuzzleFlash.Spawn(_fxLayer, a, b, _cell);
                if (muzzle) GunSound(gun);
                if (first) RingWithShot(index);


                float fly = Tracer.Spawn(_fxLayer, a, b, _cell);
                bool mine = index >= 0 && index < _queue.Count;
#if !NR_RELEASE
                if (mine) ProbeLog.Try("记弹道", () => DevNoteShot(_queue[index]));
#endif

                int oc = mine ? _queue[index].Outcome : 0;
                if (oc == (int)ShotOutcome.Cover || oc == (int)ShotOutcome.BlockedCover) After(fly, () => Sparks.Spawn(_fxLayer, b, a, _cell));
                if (missAt.HasValue)
                {
                    Pos tp = missAt.Value;

                    int tid = mine ? _queue[index].TargetId : -1;
                    string word = mine ? MissWord(_queue[index]) : Loc.T("nightrun.battle.float_miss");
                    bool dodged = mine && _queue[index].Outcome == (int)ShotOutcome.Dodge;
                    After(fly * Mathf.Clamp01(Vector2.Distance(a, hitAt) / Mathf.Max(1f, Vector2.Distance(a, b))),
                        () =>
                        {
                            if (dodged) DodgeGhost(tid, a);
                            if (tid >= 0 && _landEnd >= 0) LandFloat(tid, word, Ui.Dim);
                            else Floater.Spawn(_fxLayer, tp, Chest(tp), word, Ui.Dim, _cell);
                        });
                }
            };
            if (lead > 0f) After(lead, go); else go();
        }

#if !NR_RELEASE

        internal static readonly List<string> DevShots = new List<string>();
        internal static string DevShotTag = "";




        private static void DevNoteShot(BattleEvent e)
        {
            RectTransform rt = Tracer.DevLastTrail;
            if (DevShotTag == "" || rt == null || (e.Type != EventType.ShotHit && e.Type != EventType.ShotMiss)) return;
            Pos stand = PosOf(e.UnitId), at = PosOf(e.TargetId);
            float bx = (stand.X + e.From.X) * 0.5f, by = (stand.Y + e.From.Y) * 0.5f;
            float rule = Mathf.DeltaAngle(Mathf.Atan2(at.Y - by, at.X - bx) * Mathf.Rad2Deg,
                                          Mathf.Atan2(e.EndY / 1000f - by, e.EndX / 1000f - bx) * Mathf.Rad2Deg);
            Vector2 a = new Vector2(rt.anchoredPosition.x, -rt.anchoredPosition.y), to = Chest(at);
            float deg = -rt.localEulerAngles.z, len = rt.sizeDelta.x;
            float drawn = Mathf.DeltaAngle(Mathf.Atan2(to.y - a.y, to.x - a.x) * Mathf.Rad2Deg, deg);
            Vector2 end = a + new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * len;
            var c = System.Globalization.CultureInfo.InvariantCulture;
            DevShots.Add(string.Format(c, "{0} {1} oc={2} roll={3} chance={4} rule={5:0.000} drawn={6:0.000} a={7:0.0},{8:0.0} b={9:0.0},{10:0.0} aim={11:0.0},{12:0.0} cell={13:0.0}",
                DevShotTag, e.Type == EventType.ShotHit ? "hit" : "miss", e.Outcome, e.Roll, e.Chance, rule, drawn, a.x, a.y, end.x, end.y, to.x, to.y, _cell));
            ProbeLog.Line("[弹道] " + DevShots[DevShots.Count - 1]);
        }
#endif








        private static Vector2 MissEnd(int index, BattleEvent e, Vector2 a, Pos aimAt)
        {
            Vector2 target = Chest(aimAt);
            bool stray = index + 1 < _queue.Count && _queue[index + 1].Type == EventType.StrayHit;

            if (e.Outcome != 0) return ChestAt(e.EndX / 1000f, e.EndY / 1000f);
            if (!stray && e.To == aimAt)
            {
                Vector2 dir = (target - a).normalized;
                return target + dir * (_cell * 0.9f) + new Vector2(-dir.y, dir.x) * (_cell * 0.35f);
            }
            Vector2 end = Chest(stray ? PosOf(_queue[index + 1].TargetId) : e.To);
            Vector2 d = end - a;
            float len = d.magnitude;
            if (len < 1f) return end;
            float along = Vector2.Dot(target - a, d / len);
            if (along <= 0f || along >= len) return end;
            Vector2 nrm = new Vector2(-d.y, d.x) / len;
            float side = Vector2.Dot(target - a, nrm);
            float want = _cell * (stray && e.Chance > 0 ? _b.Cfg.BulletBodyEdgeMilli / 1000f : 0.30f);
            if (Mathf.Abs(side) >= want) return end;

            float shift = Mathf.Min((want - Mathf.Abs(side)) * len / along, _cell * (stray ? 0.20f : 0.40f));
            return end + nrm * (side > 0f ? -shift : shift);
        }


        private static string MissWord(BattleEvent e)
        {
            return e.Outcome == (int)ShotOutcome.Dodge ? Loc.T("nightrun.battle.float_dodge") : Loc.T("nightrun.battle.float_miss");
        }


        private static Vector2 ChestAt(float x, float y)
        {
            return new Vector2(_ox + x * _cell + _cell * 0.5f, _oy + y * _cell + _cell * 0.45f);
        }




        private static Vector2 HitEnd(BattleEvent e, Vector2 a, Vector2 chest)
        {
            if (e.Outcome == 0) return chest;
            return ChestAt(e.EndX / 1000f, e.EndY / 1000f);
        }






        private static float FireVolley(int index, WeaponSpec gun, Vector2 a, float lead)
        {
            int target = _queue[index].TargetId;
            float longest = 0f;
            for (int j = index + 1; j < _queue.Count; j++)
            {
                BattleEvent n = _queue[j];
                bool shot = n.Type == EventType.ShotHit || n.Type == EventType.ShotMiss;
                if ((shot && n.Amount == 0) || n.Type == EventType.Moved || n.Type == EventType.RoundStart) break;
                if (!shot || n.TargetId == target) continue;
                Pos at = PosOf(n.TargetId);
                Vector2 hitAt = Chest(at);
                Vector2 b = n.Type == EventType.ShotMiss ? MissEnd(j, n, a, at) : hitAt;
                Fire(j, false, gun, a, b, hitAt, n.Type == EventType.ShotMiss ? at : (Pos?)null, lead, false);
                longest = Mathf.Max(longest, Tracer.FlyTime(a, b, _cell));
                _volleyEarly.Add(j);
            }
            return longest;
        }
    }
}
