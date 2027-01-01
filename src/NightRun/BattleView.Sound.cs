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






        private static void HitSound(bool armor, Unit who = null, float vol = 1f)
        {
            string own = armor ? null : AllySound(who, AllyFields.Hurt);
            string key = own != null ? own : armor ? "hit_armor" : ((_hitVariant++ & 1) == 0 ? "hit_flesh_a" : "hit_flesh_b");
            MarkLoud();
            ProbeLog.Try("命中声", () =>
            {
                bool ok = own != null ? PlayLayered(own, vol) : PlayModLayered(key, vol);
                SoundLog(own != null ? "命中（他自己的声音）" : armor ? "命中（护甲挡住）" : "命中", key, ok);
            });
        }










        private static bool PlayLayered(string id, float vol = 1f)
        {
            if (!AudioManager.Exists) return false;
            AudioManager am = AudioManager.Instance;
            if (am == null || am.audioSource == null || am.audioDirectory == null || !am.audioDirectory.HasAudioClip(id)) return false;
            AudioClip clip = am.audioDirectory.GetAudioClip(id);
            if (clip == null) return false;
            am.audioSource.PlayOneShot(clip, vol);
            return true;
        }


        private static void PlayModSound(string source, string key)
        {
            if (source == NightRunMod.Id && key == TurretSfx.Mend) MachineSound.Ratchet();
            else PlayLayered(TurretSfx.IdOf(source, key));
        }


        private static bool PlayModLayered(string key, float vol = 1f)
        {
            return PlayLayered(ModHelper.GetSoundIdentifier(NightRunMod.Id, key), vol) || ModHelper.PlaySound(NightRunMod.Id, key);
        }





        private static bool BulletLanded(int index, int id)
        {
            int j = index - 1;
            while (j >= 0 && (_queue[j].Type == EventType.AimLost || HitWord.Soaks(_queue[j].Type))) j--;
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


        private static WeaponClass PlayerMeleeClass(int hand)
        {
            return FigureActs.MeleeClass(h => { HeldItem held = _b.MyHand(h); return held != null ? held.Weapon : null; }, _b.MyHandCount, hand, _hand, 1 - _hand);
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






        private static void Fire(int index, bool first, WeaponSpec gun, ShotPath way, bool miss, float lead, bool muzzle = true, int hand = -1)
        {
            BattleEvent aimed = _queue[index];
            int id = aimed.UnitId;
            FxPoint a = FxAt(way.From);
            Action go = () =>
            {
                if (muzzle) MuzzleFire(id, gun, a, FxEnd(way), hand);
                if (muzzle) GunSound(gun);
                if (first) RingWithShot(index);


                bool mine = index >= 0 && index < _queue.Count;
                float fly = FxBullet(way, mine ? _queue[index] : (BattleEvent?)null);
#if !NR_RELEASE
                if (mine) ProbeLog.Try("记弹道", () => DevNoteShot(_queue[index]));
#endif

                if (mine) { BattleEvent shot = _queue[index]; After(fly, () => LandShot(shot, a)); }

                if (miss) After(way.Passes, () => MissFloat(aimed, a, _landEnd >= 0));
            };
            if (lead > 0f) After(lead, go); else go();
        }

#if !NR_RELEASE

        internal static readonly List<string> DevShots = new List<string>();
        internal static string DevShotTag = "";




        private static void DevNoteShot(BattleEvent e)
        {
            if (DevShotTag == "" || (e.Type != EventType.ShotHit && e.Type != EventType.ShotMiss)) return;
            Pos stand = PosOf(e.UnitId), at = PosOf(e.TargetId);
            float bx = (float)Battle.MuzzleAt(stand.X, e.From.X), by = (float)Battle.MuzzleAt(stand.Y, e.From.Y);
            float rule = Mathf.DeltaAngle(Mathf.Atan2(at.Y - by, at.X - bx) * Mathf.Rad2Deg,
                                          Mathf.Atan2(e.EndY / 1000f - by, e.EndX / 1000f - bx) * Mathf.Rad2Deg);
            Vector2 a = FxAt(DevPath.From), end = FxEnd(DevPath), to = Chest(at);
            float drawn = Mathf.DeltaAngle(Mathf.Atan2(to.y - a.y, to.x - a.x) * Mathf.Rad2Deg, Mathf.Atan2(end.y - a.y, end.x - a.x) * Mathf.Rad2Deg);
            var c = System.Globalization.CultureInfo.InvariantCulture;
            DevShots.Add(string.Format(c, "{0} {1} oc={2} roll={3} chance={4} rule={5:0.000} drawn={6:0.000} a={7:0.0},{8:0.0} b={9:0.0},{10:0.0} aim={11:0.0},{12:0.0} cell={13:0.0}",
                DevShotTag, e.Type == EventType.ShotHit ? "hit" : "miss", e.Outcome, e.Roll, e.Chance, rule, drawn, a.x, a.y, end.x, end.y, to.x, to.y, _cell));
            ProbeLog.Line("[弹道] " + DevShots[DevShots.Count - 1]);
        }
#endif


        private static ShotPath PathOf(int j, int hand)
        {
            BattleEvent e = _queue[j];
            return ShotPath.Of(_b, e, j + 1 < _queue.Count ? _queue[j + 1] : default(BattleEvent), PosOf, at => MuzzleAt(e.UnitId, e.From, Chest(at), hand).Spot);
        }


        private static Vector2 ChestAt(float x, float y)
        {
            return new Vector2(_ox + x * _cell + _cell * 0.5f, _oy + y * _cell + _cell * ShotSpot.ChestLine);
        }






        private static float FireVolley(int index, WeaponSpec gun, float lead)
        {
            int target = _queue[index].TargetId;
            float longest = 0f;
            for (int j = index + 1; j < _queue.Count; j++)
            {
                BattleEvent n = _queue[j];
                bool shot = n.Type == EventType.ShotHit || n.Type == EventType.ShotMiss;
                if ((shot && n.Amount == 0) || n.Type == EventType.Moved || n.Type == EventType.RoundStart) break;
                if (!shot || n.TargetId == target) continue;
                ShotPath way = PathOf(j, _dualHand);
                Fire(j, false, gun, way, way.Miss, lead, false);
                longest = Mathf.Max(longest, way.Fly);
                _volleyEarly.Add(j);
            }
            return longest;
        }
    }
}
