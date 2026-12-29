using System;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{






















    internal static class NightMusic
    {
        private enum Seg { None, Map, Sneak, Suspect, Fight, Surge, Clear, Exit, Down }

        private const double Bpm = 84.25;
        private const double Beat = 60.0 / Bpm, Bar = 4 * Beat;
        private const double XFade = 0.1;
        private const double Dwell = 2 * Bar;
        private const float MapLowGain = 0.63f;
        private const int ClearBars = 2;
        private const float Trim = 1f;

        private static string Key(Seg s)
        {
            switch (s)
            {
                case Seg.Map: return "bgm1_map";
                case Seg.Sneak: return "bgm1_sneak";
                case Seg.Suspect: return "bgm1_suspect";
                case Seg.Fight: return "bgm1_fight";
                case Seg.Surge: return "bgm1_surge";
                case Seg.Clear: return "bgm1_clear";
                case Seg.Exit: return "bgm1_exit";
                case Seg.Down: return "bgm1_down";
                default: return null;
            }
        }

        private static string Name(Seg s)
        {
            switch (s)
            {
                case Seg.Map: return "路线图";
                case Seg.Sneak: return "潜行";
                case Seg.Suspect: return "起疑";
                case Seg.Fight: return "开打";
                case Seg.Surge: return "加紧";
                case Seg.Clear: return "打完";
                case Seg.Exit: return "撤离";
                case Seg.Down: return "倒下";
                default: return "无";
            }
        }

        private static bool IsLoop(Seg s) { return s >= Seg.Map && s <= Seg.Surge; }

        private sealed class Voice
        {
            public AudioSource Src;
            public Seg Seg;
            public float Gain = 1f;
            public double InAt = -1;
            public double OutAt = -1;
            public double InDur = XFade, OutDur = XFade;
            public bool Busy;
        }

        private static GameObject _host;
        private static readonly Voice[] _voices = new Voice[4];
        private static bool _run;
        private static bool _playing;
        private static bool _done;
        private static double _t0;
        private static Seg _cur = Seg.None;
        private static double _curFrom;
        private static bool _radio;
        private static AudioSource _hushed;
        private static bool _ambientChanged;
        private static bool _musicOn;
        private static EmporiumEntry _home;

        private static Battle _evBattle;
        private static int _evSeen;
        private static bool _surgeCause;
        private static bool _foughtHere;




        public static void Begin()
        {
            ProbeLog.Try("配乐：开始", () =>
            {
                EnsureHost();
                StopAll();
                _run = true;
                _home = EmporiumEntry.Instance;
                _done = false;
                _cur = Seg.None;
                _evBattle = null;
                _radio = YieldsToRadio(false);
                _musicOn = Enabled && !_radio;
                HushRadio(_musicOn && ModSettings.MusicOverRadio);
                if (_musicOn) StartGrid();
                else
                {
                    _playing = false;
                    ProbeLog.Line(_radio ? "[配乐] 收音机在放，不放夜行配乐" : "[配乐] 模组设置里关着，不放");
                }
            });
        }


        public static void Site(string siteId)
        {
            ProbeLog.Try("配乐：地点环境音", () =>
            {
                string amb = AmbientFor(siteId);
                if (amb == null) { ProbeLog.Line("[环境音] " + siteId + " 没有对应的环境音"); return; }
                if (StoreSoundPlayer.Instance == null) { ProbeLog.Line("[环境音] 找不到原版的环境音播放器，" + siteId + " 不换"); return; }
                if (!KnowAmbient(StoreSoundPlayer.Instance, amb))
                {
                    ProbeLog.Line("!! [环境音] 地点 " + siteId + " 的 ambience 写的是 " + amb + "：没有这个声音，不换（模组带的声音写成 \"模组 id:文件名\"，文件放在那个模组的 Sounds 里）");
                    return;
                }
                StoreSoundPlayer.Instance.PlayAmbient(amb);
                _ambientChanged = true;
                ProbeLog.Line("[环境音] " + siteId + " → " + amb);
            });
        }




        private static bool KnowAmbient(StoreSoundPlayer player, string name)
        {
            if (player.GetAmbient(name) != null) return true;
            int colon = name.IndexOf(':');
            if (colon <= 0) return false;
            AudioClip own = ClipOf(name.Substring(0, colon), name.Substring(colon + 1));
            if (own == null) return false;
            player.RegisterAmbient(name, own);
            return true;
        }


        public static void RoomEnded(Battle b)
        {
            ProbeLog.Try("配乐：房间结束", () =>
            {
                if (b == null || !_playing || _done) return;
                if (b.Outcome == Outcome.PlayerDown) return;
                bool cleared = !b.WasDone && (b.ObjectiveDone || (_foughtHere && !AnyThreat(b)));
                _evBattle = null;
                if (cleared) PlayClear();
                else ProbeLog.Line("[配乐] 离开房间（没做完），回路线图段照常换");
            });
        }


        public static void Finish(bool down)
        {
            ProbeLog.Try("配乐：结算", () =>
            {
                if (!_playing || _done) return;

                double at = NextBar(Now() + 0.03 + Bar);
                FadeOthers(null, at - Bar, Bar);
                PlayStinger(down ? Seg.Down : Seg.Exit, at);
                _done = true;
            });
        }


        public static void End()
        {
            ProbeLog.Try("配乐：回店", () =>
            {
                _run = false;
                _playing = false;
                _done = false;
                StopAll();
                HushRadio(false);
                _cur = Seg.None;
                _evBattle = null;
                if (_ambientChanged && StoreSoundPlayer.Instance != null)
                {
                    StoreSoundPlayer.Instance.PlayStoreAmbient();
                    ProbeLog.Line("[环境音] 回店换回店里的");
                }
                _ambientChanged = false;
                _radio = false;
            });
        }



        internal static void Tick()
        {
            if (!_run) return;

            if (_home == null)
            {
                ProbeLog.Line("[配乐] 店里的场景没了（回主菜单、读档），停");
                End();
                return;
            }
            _radio = YieldsToRadio(_radio);
            bool on = Enabled && !_radio;
            HushRadio(on && ModSettings.MusicOverRadio);
            if (on != _musicOn)
            {
                _musicOn = on;
                if (!on) { StopAll(); _playing = false; _cur = Seg.None; ProbeLog.Line(_radio ? "[配乐] 收音机响了，配乐停" : "[配乐] 模组设置关掉了，停"); }
                else if (!_done) { StartGrid(); ProbeLog.Line("[配乐] 收音机没在放、设置开着，配乐接着放"); }
            }
            if (!_playing) return;
            double now = Now();
            UpdateVoices(now);
            if (_done) return;
            Seg want = Wanted();
            if (want == Seg.None || want == _cur) return;
            if (!IsLoop(_cur) && _cur != Seg.None) return;
            bool tighter = want > _cur;
            if (!tighter && now - _curFrom < Dwell) return;
            if (_curFrom > now && !tighter) return;
            double at = tighter ? NextBeat(now + 0.03) : NextBar(now + 0.03);
            SwitchLoop(want, at, 1f);
        }




        private static Seg Wanted()
        {
            Battle b = RunSession.Current;
            if (b == null) return Seg.Map;
            if (b.IsOver) return _cur;
            if (b != _evBattle) { _evBattle = b; _evSeen = 0; _surgeCause = false; _foughtHere = false; }
            bool playing = BattleView.MusicPlaybackFor(b);
            int upTo = playing ? BattleView.MusicPlayedEvents : b.Events.Count;
            if (upTo > b.Events.Count) upTo = b.Events.Count;
            if (_evSeen > b.Events.Count) _evSeen = b.Events.Count;
            Seg fromEvents = Seg.None;
            for (; _evSeen < upTo; _evSeen++)
            {
                BattleEvent e = b.Events[_evSeen];
                switch (e.Type)
                {
                    case EventType.AlarmRung: case EventType.Reinforced: case EventType.ShutterRaised:
                        _surgeCause = true; break;
                    case EventType.TurnedHostile: case EventType.SneakAttack:
                        if (fromEvents < Seg.Fight) fromEvents = Seg.Fight; break;
                    case EventType.Challenged: case EventType.InvestigateStart:
                        if (fromEvents < Seg.Suspect) fromEvents = Seg.Suspect; break;
                }
            }
            if (playing)
            {

                Seg s = fromEvents;
                if (s == Seg.Fight && (_surgeCause || b.Boss)) s = Seg.Surge;
                return s > _cur ? s : _cur;
            }
            return FromState(b);
        }


        private static Seg FromState(Battle b)
        {
            bool fight = false, suspect = false;
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down) continue;
                if (u.Mood == Mood.Hostile) fight = true;
                else if (u.Mood == Mood.Challenging) suspect = true;
            }
            if (fight)
            {
                _foughtHere = true;
                bool alarm = b.Alarm != null && b.Alarm.State == AlarmState.Rung;
                return alarm || _surgeCause || b.Boss ? Seg.Surge : Seg.Fight;
            }
            if (suspect || b.AnyoneLooking || (b.AlertShown && b.AlertSuspectAtLevel(b.AlertLevel))) return Seg.Suspect;
            return Seg.Sneak;
        }

        private static bool AnyThreat(Battle b)
        {
            foreach (Unit u in b.Units) if (u.IsThreat) return true;
            return false;
        }



        private static bool Enabled { get { return ModSettings.NightMusic; } }

        private static double Now() { return AudioSettings.dspTime; }

        private static double NextBeat(double t)
        {
            double k = Math.Ceiling((t - _t0) / Beat);
            return _t0 + k * Beat;
        }

        private static double NextBar(double t)
        {
            double k = Math.Ceiling((t - _t0) / Bar);
            return _t0 + k * Bar;
        }

        private static long BeatIndex(double t) { return (long)Math.Round((t - _t0) / Beat); }


        private static void StartGrid()
        {
            _t0 = Now() + 0.1;
            _playing = true;
            _cur = Seg.None;
            SwitchLoop(Seg.Map, _t0, 1f);
        }

        private static AudioClip Clip(Seg s) { return ClipByKey(Key(s)); }

        private static AudioClip ClipByKey(string key) { return ClipOf(NightRunMod.Id, key); }

        private static AudioClip ClipOf(string mod, string key)
        {
            if (key == null || !AudioManager.Exists) return null;
            AudioManager am = AudioManager.Instance;
            string id = ModHelper.GetSoundIdentifier(mod, key);
            AudioClip c = am != null && am.audioDirectory != null && am.audioDirectory.HasAudioClip(id) ? am.audioDirectory.GetAudioClip(id) : null;
            SoundLog(mod == NightRunMod.Id ? key : mod + ":" + key, c != null);
            return c;
        }

        private static readonly System.Collections.Generic.HashSet<string> _logged = new System.Collections.Generic.HashSet<string>();

        private static void SoundLog(string key, bool ok)
        {
            if (_logged.Add(key + (ok ? "|ok" : "|fail"))) ProbeLog.Line("[声音] 配乐 " + key + (ok ? " 播了" : " 没播成"));
        }


        private static void SwitchLoop(Seg s, double at, float gain)
        {
            AudioClip c = Clip(s);
            if (c == null) return;
            Voice v = FreeVoice(at);
            double into = (at - _t0) % c.length;
            if (into < 0) into += c.length;
            int pos = (int)(into * c.frequency) % Math.Max(1, c.samples);



            bool hard = s > _cur && (s == Seg.Fight || s == Seg.Surge) && _cur != Seg.None;
            double fade = hard || _cur == Seg.None ? XFade : Bar;
            FadeOthers(v, at, fade);
            Start(v, s, c, true, pos, at, gain, fade);
            if (hard) PlayHit(at, s == Seg.Surge ? 0.6f : 1f);
            ProbeLog.Line("[配乐] 换到" + Name(s) + "，在第 " + BeatIndex(at) + " 拍接（第 " + (BeatIndex(at) / 4 + 1) + " 小节第 " + (BeatIndex(at) % 4 + 1)
                + " 拍；从" + Name(_cur) + (s > _cur ? "往紧了换" : "往松了换") + "）");
            _cur = s;
            _curFrom = at;
        }


        private static void PlayClear()
        {
            double at = NextBar(Now() + 0.03);
            PlayStinger(Seg.Clear, at);
            double back = at + ClearBars * Bar;
            AudioClip c = Clip(Seg.Map);
            if (c == null) return;
            Voice v = FreeVoice(back);
            double into = (back - _t0) % c.length;
            if (into < 0) into += c.length;
            Start(v, Seg.Map, c, true, (int)(into * c.frequency) % Math.Max(1, c.samples), back, MapLowGain, Bar);
            ProbeLog.Line("[配乐] 打完的收尾句后回路线图段（低 4 dB，一小节淡进来），在第 " + BeatIndex(back) + " 拍接");
            _cur = Seg.Map;
            _curFrom = back;
        }

        private static void PlayStinger(Seg s, double at)
        {
            AudioClip c = Clip(s);
            if (c == null) return;
            Voice v = FreeVoice(at);
            FadeOthers(v, at);
            Start(v, s, c, false, 0, at, 1f);
            ProbeLog.Line("[配乐] 换到" + Name(s) + "，在第 " + BeatIndex(at) + " 拍接（小节线）");
            _cur = s;
            _curFrom = at;
        }

        private static void Start(Voice v, Seg s, AudioClip c, bool loop, int pos, double at, float gain, double inDur = XFade)
        {
            v.InDur = Math.Max(0.01, inDur);
            AudioSource src = v.Src;
            src.Stop();
            src.clip = c;
            src.loop = loop;
            src.timeSamples = pos;
            src.volume = 0f;
            CopyMusicRouting(src);
            src.PlayScheduled(at);
            v.Seg = s;
            v.Gain = gain;
            v.InAt = at;
            v.OutAt = -1;
            v.Busy = true;
        }


        private static void FadeOthers(Voice keep, double at, double dur = XFade)
        {
            foreach (Voice o in _voices)
            {
                if (o == null || o == keep || !o.Busy) continue;
                if (o.InAt >= at) { o.Src.Stop(); o.Busy = false; continue; }
                if (o.OutAt < 0 || o.OutAt > at) { o.OutAt = at; o.OutDur = Math.Max(0.01, dur); }
            }
        }


        private static void PlayHit(double at, float gain)
        {
            AudioClip c = ClipByKey("bgm1_hit");
            if (c == null) return;
            Voice v = FreeVoice(at);
            Start(v, Seg.None, c, false, 0, at, gain, 0.005);
        }


        private static Voice FreeVoice(double at)
        {
            foreach (Voice o in _voices) if (o != null && !o.Busy) return o;
            Voice best = null;
            foreach (Voice o in _voices)
                if (best == null || (o.OutAt >= 0 && (best.OutAt < 0 || o.OutAt < best.OutAt))) best = o;
            best.Src.Stop();
            best.Busy = false;
            return best;
        }

        private static void UpdateVoices(double now)
        {
            float vol = MusicVolume();
            foreach (Voice v in _voices)
            {
                if (v == null || !v.Busy) continue;
                double env = 1;
                if (now < v.InAt) env = 0;
                else if (now < v.InAt + v.InDur) env = (now - v.InAt) / v.InDur;
                if (v.OutAt >= 0 && now >= v.OutAt)
                {
                    double k = 1 - (now - v.OutAt) / v.OutDur;
                    if (k <= 0) { v.Src.Stop(); v.Busy = false; continue; }
                    env = Math.Min(env, k);
                }
                if (now > v.InAt + 0.5 && !v.Src.isPlaying) { v.Busy = false; continue; }
                v.Src.volume = (float)(vol * v.Gain * Trim * env);
            }
        }

        private static float MusicVolume()
        {
            if (!AudioManager.Exists) return 1f;
            AudioManager am = AudioManager.Instance;
            return am != null && am.audioSourceMusic != null ? am.audioSourceMusic.volume : 1f;
        }

        private static void CopyMusicRouting(AudioSource src)
        {
            if (!AudioManager.Exists) return;
            AudioManager am = AudioManager.Instance;
            if (am != null && am.audioSourceMusic != null) src.outputAudioMixerGroup = am.audioSourceMusic.outputAudioMixerGroup;
        }

        private static void StopAll()
        {
            foreach (Voice v in _voices)
            {
                if (v == null) continue;
                v.Src.Stop();
                v.Busy = false;
            }
        }

        private const string CassetteState = "CASETTE_PLAYER_STATE_INT";


        private static GameItem Cassette()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            return e != null ? e.cassettePlayer : null;
        }

        private static int CassetteStateOf(GameItem cp)
        {
            if (cp == null) return -1;
            TagState t = cp.GetTagReadonly(CassetteState);
            return t != null ? t.GetInt() : 0;
        }


        internal static bool CassetteSounding()
        {
            if (!AudioManager.Exists) return false;
            AudioManager am = AudioManager.Instance;
            return am != null && am.audioSourceMusic != null && am.audioSourceMusic.isPlaying;
        }


        private static bool YieldsToRadio(bool was)
        {

            bool playing = CassetteSounding() || (was && CassetteStateOf(Cassette()) == 1);
            return playing && !ModSettings.MusicOverRadio;
        }


        private static void HushRadio(bool hush)
        {
            AudioSource want = hush && AudioManager.Exists && AudioManager.Instance != null ? AudioManager.Instance.audioSourceMusic : null;
            if (want == _hushed) return;
            if (_hushed != null) _hushed.mute = false;
            _hushed = want;
            if (want != null) want.mute = true;
            ProbeLog.Line(want != null ? "[配乐] 磁带机静音" : "[配乐] 磁带机恢复声音");
        }

        private static string AmbientFor(string siteId)
        {
            SiteDef site = Sites.ById(siteId);
            return site != null && site.Ambience.Length > 0 ? site.Ambience : null;
        }

        private static void EnsureHost()
        {
            if (_host != null) return;
            _host = new GameObject("nightrun_music");
            UnityEngine.Object.DontDestroyOnLoad(_host);
            for (int i = 0; i < _voices.Length; i++)
            {
                AudioSource s = _host.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.priority = 0;
                _voices[i] = new Voice { Src = s };
            }
            _host.AddComponent<NightMusicTicker>();
        }




        internal static int DevSounding
        {
            get
            {
                int n = 0;
                foreach (Voice v in _voices) if (v != null && v.Src != null && v.Src.isPlaying) n++;
                return n;
            }
        }

        internal static string DevState { get { return (_playing ? "在放" : "没放") + " 段=" + Name(_cur) + (_done ? " 已收尾" : "") + (_radio ? " 让给收音机" : ""); } }
    }


    internal sealed class NightMusicTicker : MonoBehaviour
    {
        private bool _failed;

        private void Update()
        {
            if (_failed) return;
            long perf = PerfMeter.Now();
            try { NightMusic.Tick(); }
            catch (Exception e) { _failed = true; ProbeLog.Line("!! 配乐出错，停用：" + e.Message); }
            PerfMeter.Add("配乐", perf);
        }
    }
}
