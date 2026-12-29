using System.Collections.Generic;
using UnityEngine;

namespace NightRun
{





    internal static class NightSfx
    {
        private static readonly HashSet<string> _logged = new HashSet<string>();

        internal static readonly Dictionary<string, int> DevCount = new Dictionary<string, int>();
        private static float _denyAt = -10f, _pressAt = -10f;
        private static Vector3? _hoverAt;

        internal static bool Vanilla(string what, string id)
        {
            return Play(what, id, id);
        }

        internal static bool Mine(string what, string key)
        {
            return Play(what, key, ModHelper.GetSoundIdentifier(NightRunMod.Id, key));
        }


        internal static void Original(string id, string fallback)
        {
            AudioManager am = AudioManager.Instance;
            if (am == null) return;
            if (!string.IsNullOrEmpty(id) && am.CanPlay(id)) { am.Play(id); return; }
            if (!string.IsNullOrEmpty(fallback) && am.CanPlay(fallback)) am.Play(fallback);
        }

        private static bool Play(string what, string name, string id)
        {
            bool ok = false;
            ProbeLog.Try("声音 " + name, () =>
            {
                AudioManager am = AudioManager.Exists ? AudioManager.Instance : null;
                if (am == null || am.audioSource == null || am.audioDirectory == null || !am.audioDirectory.HasAudioClip(id)) return;
                AudioClip clip = am.audioDirectory.GetAudioClip(id);
                if (clip == null) return;
                am.audioSource.PlayOneShot(clip);
                ok = true;
            });
            int n;
            DevCount.TryGetValue(name, out n);
            DevCount[name] = n + 1;
            if (_logged.Add(name + (ok ? "|ok" : "|fail"))) ProbeLog.Line("[声音] " + what + " " + name + (ok ? " 播了" : " 没播成"));
            return ok;
        }


        internal static void Press(bool usable)
        {
            _pressAt = Time.unscaledTime;
            if (usable) Vanilla("按下", "interface_click");
            else Deny();
        }


        internal static void Deny()
        {
            if (Time.unscaledTime - _denyAt < 0.25f) return;
            _denyAt = Time.unscaledTime;
            Mine("做不成", "fx_deny");
        }


        internal static void Hover(Transform at)
        {
            if (at == null) return;
            Vector3 p = at.position;
            bool same = _hoverAt.HasValue && (_hoverAt.Value - p).sqrMagnitude < 1f;
            _hoverAt = p;
            if (same || Time.unscaledTime - _pressAt < 0.2f || !ModSettings.HoverSound) return;
            Vanilla("移上去", "light_click");
        }

        internal static void HoverEnd() { _hoverAt = null; }
    }
}
