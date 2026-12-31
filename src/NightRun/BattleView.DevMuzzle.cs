#if !NR_RELEASE
using System.Collections.Generic;
using UnityEngine;

namespace NightRun
{

    internal static partial class BattleView
    {
        internal struct DevMuzzle { public float At; public Vector2 From, Dir; public int Sounds; }


        internal static List<DevMuzzle> DevMuzzleRun()
        {
            var got = new List<DevMuzzle>();
            float clock = 0f;
            DevMuzzleLook(got, clock);
            for (int k = 0; k < 2000 && _playing; k++)
            {
                DevFrame(0.02f);
                clock += 0.02f;
                DevMuzzleLook(got, clock);
            }
            DevSettle();
            DevMuzzleSounds = _shotVariant - _devShotsWere;
            return got;
        }


        internal static int DevMuzzleSounds;
        private static int _devShotsWere;
        private static readonly HashSet<int> _devMuzzles = new HashSet<int>();

        internal static void DevMuzzleMark()
        {
            _devMuzzles.Clear();
            if (_fxLayer != null) foreach (ShotFx f in _fxLayer.GetComponentsInChildren<ShotFx>(true)) if (f.name == MuzzleName) _devMuzzles.Add(f.GetInstanceID());
            _devShotsWere = _shotVariant;
            _devSoundsSeen.RemoveWhere(s => s.Contains("shot_"));
            DevSoundsOk.RemoveAll(s => s.Contains("shot_"));
            DevSoundsFailed.RemoveAll(s => s.Contains("shot_"));
        }


        internal static List<string> DevShotSounds()
        {
            return DevSoundsFailed.Exists(s => s.Contains("shot_")) ? new List<string>() : DevSoundsOk.FindAll(s => s.Contains("shot_"));
        }


        internal static Vector2 DevChest(Rules.Pos p) { return Chest(p); }


        internal static Vector2 DevMuzzleOf(int id, Rules.Pos from, Rules.Pos to)
        {
            Rules.Pos now = PosOf(id);
            return Chest(from) + MuzzleAt(id, now, Chest(now) + Chest(to) - Chest(from), -1).Board - Chest(now);
        }

        private static void DevMuzzleLook(List<DevMuzzle> got, float clock)
        {
            if (_fxLayer == null) return;
            foreach (ShotFx f in _fxLayer.GetComponentsInChildren<ShotFx>(true))
            {
                if (f.name != MuzzleName || !_devMuzzles.Add(f.GetInstanceID())) continue;

                Vector2 tip = DevMid(f.transform.GetChild(0)), mid = DevMid(f.transform.GetChild(12));
                got.Add(new DevMuzzle { At = clock, From = mid, Dir = (tip - mid).normalized, Sounds = _shotVariant - _devShotsWere });
            }
        }

        private static Vector2 DevMid(Transform t)
        {
            var r = (RectTransform)t;
            return new Vector2(r.anchoredPosition.x + r.sizeDelta.x / 2f, -r.anchoredPosition.y + r.sizeDelta.y / 2f);
        }
    }
}
#endif
