using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{





    internal static partial class BattleView
    {



        internal static bool DevFeelOff;

#if !NR_RELEASE

        internal static string DevBannerSaid = "";
#endif
        internal static int DevArcs, DevShakes, DevFlashWhite, DevFlashSoft, DevFreezes, DevTopples, DevBanners, DevCritHits, DevRedEdges, DevSpottedSounds;

        internal static string DevArcIcon;

        internal static Vector2 DevPanBeforeShake, DevPanAfterShake;

        private static float _freezeLeft;
        private static Vector2 _shakeOff;
        private static readonly HashSet<string> _luredDone = new HashSet<string>();
        private static readonly HashSet<int> _critNext = new HashSet<int>();

        private static readonly HashSet<int> _toppling = new HashSet<int>();
        private static int _beatCritId = -1;
        private static bool _spottedThisPlay;
        private static float _loudUntil;


        internal static float DevLastPlaySec = -1f;

        internal static int DevLastPlayEvents;
        private static float _playT0;


        internal static void DevSetFast(bool on) { _fast = on; }


        private static void FeelPlaybackDone() { DevLastPlaySec = Time.unscaledTime - _playT0; }


        private static void FeelPlaybackStart()
        {
            _playT0 = Time.unscaledTime;
            DevLastPlaySec = -1f;
            _luredDone.Clear();
            _critNext.Clear();
            _spottedThisPlay = false;
        }

        private static bool FeelOn { get { return !DevFeelOff && _b != null && _fxLayer != null; } }




        private static void Freeze(float sec)
        {
            if (!FeelOn) return;
            float s = sec / Mathf.Max(1f, FastNow ? FastFactor : 1f);
            if (s > _freezeLeft) _freezeLeft = s;
            DevFreezes++;
        }


        private static bool FastNow { get { return _fast || (!RealInputBlocked && KeyBinds.Held(KeyBinds.FastForward)); } }


        private static void FreezeTick(float dt)
        {
            if (_freezeLeft > 0f) _freezeLeft = Mathf.Max(0f, _freezeLeft - dt);
        }


        internal static void SetShake(Vector2 off)
        {
            _shakeOff = off;
            if (!float.IsNaN(_appliedPx)) PlaceLayers();
            if (off == Vector2.zero && _pan != null) DevPanAfterShake = _pan.anchoredPosition;
        }

        internal static float FeelSpeed { get { return Speed; } }




        private static bool PlayVanilla(string what, string id, float vol = 1f)
        {
            bool ok = false;
            ProbeLog.Try(what, () =>
            {
                if (!AudioManager.Exists) return;
                AudioManager am = AudioManager.Instance;
                if (am == null || am.audioSource == null || am.audioDirectory == null || !am.audioDirectory.HasAudioClip(id)) return;
                AudioClip clip = am.audioDirectory.GetAudioClip(id);
                if (clip == null) return;
                am.audioSource.PlayOneShot(clip, vol);
                ok = true;
            });
            SoundLog(what, id, ok);
            return ok;
        }


        private static string AllySound(Unit who, string when)
        {
            AllyDef d = who != null ? _b.Guns.Mods.AllyOf(who.Kind) : null;
            string key = d != null ? d.SoundOf(when) : null;
            return key != null ? TurretSfx.IdOf(d.Source, key) : null;
        }


        private static bool PlayMine(string what, string key, float vol = 1f)
        {
            return PlayVanilla(what, ModHelper.GetSoundIdentifier(NightRunMod.Id, key), vol);
        }


        private static bool Quiet { get { return Time.unscaledTime < _loudUntil; } }


        internal static void MarkLoud() { _loudUntil = Time.unscaledTime + 0.35f; }




        private static float FeelBeat(BattleEvent e, int index)
        {
            if (!FeelOn) return 0f;
            float t = 0f;
            Unit doer = _b.Find(e.UnitId);
            switch (e.Type)
            {
                case EventType.Thrown:
                case EventType.EnemyThrown:
                    {

                        var kind = (ItemKind)e.Amount;
                        Pos from = e.From;
                        if (LookOf(kind) != null && LookOf(kind).Pin) PlayVanilla("拉环", "grenade_pin");
                        Pos to = e.To;
                        _luredDone.Add("0|" + to);
                        float swing = FigureThrows(e.UnitId, to, kind);
                        PlayScreen.Later(swing + ArcFly, index, ShowPart.Smoke | ShowPart.Stun);
                        Action fly = () => Arc(from, to, ThrowIcon(kind), () =>
                        {
                            if (_fxLayer != null) FxSayFloor(to, HitWord.Thrown(kind));
                            Landed(kind, to);
                        });
                        if (swing > 0f) After(swing, fly); else fly();
                        t = swing + ArcFly + 0.05f;
                        break;
                    }
                case EventType.Lured:
                    {

                        if (e.TargetId != 1 || !_luredDone.Add("1|" + e.To)) break;
                        Laser(PosOf(_b.Player.Id), e.To);
                        t = 0.25f;
                        break;
                    }
                case EventType.SmokeGone:
                    SmokeFade(e.From, e.Amount + 1);
                    break;
                case EventType.Critical:
                    _critNext.Add(e.TargetId);
                    break;
                case EventType.Damaged:
                    if (e.Amount > 0)
                    {
                        MarkLoud();
                        if (_critNext.Remove(e.UnitId))
                        {

                            _beatCritId = e.UnitId;
                            Freeze(0.05f);
                            PlayMine("暴击", "hit_crit");
                            DevCritHits++;
                        }
                        if (e.UnitId == Battle.HeroId) RedEdge();
                    }
                    break;
                case EventType.UnitDown:
                case EventType.PlayerDown:
                case EventType.Surrendered:

                    Freeze(0.10f);
                    Shake();
                    if (e.Type != EventType.Surrendered) PlayVanilla("倒地", FallSoundOf(doer));
                    break;
                case EventType.AllyPlaced:
                case EventType.AllyTaken:
                    string put = AllySound(doer, e.Type == EventType.AllyPlaced ? AllyFields.Place : AllyFields.Back);
                    if (put != null) PlayVanilla(e.Type == EventType.AllyPlaced ? "放下友方" : "收回友方", put);
                    Unit placed = e.Type == EventType.AllyPlaced ? _b.Find(e.UnitId) : null;
                    if (placed != null && Array.Exists(_b.Guns.Mods.Traits, t => t.Calls && RatTraitBattle.CountOf(_b, placed, t) > 0)) RatFeeding.Squeak();
                    break;
                case EventType.ShotgunBlast:
                    if (ShotgunPointBlank(e)) Shake(0.035f, 0.12f);
                    MarkLoud();
                    break;
                case EventType.AlertSpotted:

                    if (!_spottedThisPlay) { _spottedThisPlay = true; PlayMine("被发现", "fx_spotted"); DevSpottedSounds++; }
                    break;
                case EventType.AlertRose:
                    if (e.Amount > 0 && !Quiet)
                    {
                        int max = Math.Max(1, _b.Cfg.AlertBarMax);
                        float k = (float)e.From.X / max;
                        int step = k <= 0.5f ? 1 : k <= 0.67f ? 2 : k <= 0.84f ? 3 : 4;
                        PlayMine("警觉", "fx_alert_tick_" + step, 0.8f);
                    }
                    break;
                case EventType.DoorOpened:
                    PlayVanilla("开门", "soft_airlock");
                    DoorFade(e.To);
                    break;
                case EventType.AlarmRung:
                    PlayVanilla("警报", "alarm_siren");
                    break;
                case EventType.Moved:
                    if (e.UnitId == Battle.HeroId) Steps(_b.Find(e.UnitId), Math.Max(1, e.Amount));
                    else if (AllySound(doer, AllyFields.Walk) != null) PlayVanilla("友方走路", AllySound(doer, AllyFields.Walk));
                    break;
                case EventType.Reloaded:
                    ReloadSound(doer == null || doer == _b.Player ? PlayerGun() : MateGun(doer, -1));
                    FxSay(PosOf(e.UnitId), Loc.T("nightrun.battle.btn_reload"), Ui.Dim);
                    t = 0.26f;
                    break;
                case EventType.EnemyReloaded:
                    {
                        Unit u = _b.Find(e.UnitId);
                        ReloadSound(u != null && u.Gun != null ? u.Gun.Weapon : null);
                        break;
                    }
                case EventType.ItemUsed:
                    {
                        var kind = (ItemKind)e.Amount;
                        if (kind == ItemKind.BloodBag || kind == ItemKind.SurgeryKit || kind == ItemKind.RestrictedMedical) PlayVanilla("用药", "injector_use");
                        else if (ItemKinds.Medical(kind) || kind == ItemKind.Salve) PlayVanilla("包扎", "use_bandage");
                        break;
                    }
                case EventType.Ate: PlayVanilla("吃", "eat"); break;
                case EventType.Drank: PlayVanilla("喝", "drink"); break;
                case EventType.Dosed: PlayVanilla("吃药", "swallow_pill"); break;
            }
            return t;
        }

        private static bool ShotgunPointBlank(BattleEvent e)
        {
            for (int i = 0; i < _b.Units.Count; i++)
            {
                Unit u = _b.Units[i];
                if (u.Down || u.Id == e.UnitId) continue;
                if (_b.Grid.RangeCells(e.From, PosOf(u.Id)) <= 1) return true;
            }
            return false;
        }

        private const string FallSound = "body_collapse_floor";


        private static string FallSoundOf(Unit who) { return AllySound(who, AllyFields.Fall) ?? FallSound; }


        private static void ReloadSound(WeaponSpec w, float vol = 1f)
        {
            string id = "pistol_reload";
            if (w != null && w.Shotgun) id = "shotgun_pump";
            else if (w != null && (w.Smg || w.ShotsPerAction > 1)) id = "smg_reload";
            PlayVanilla("换弹", id, vol);
        }


        private static void Steps(Unit walker, int cells)
        {
            bool sneaking = !_b.Units.Exists(u => !u.IsAlly && !u.Down && u.Mood == Mood.Hostile);
            float vol = sneaking ? 0.5f : 1f;
            float walk = Pace.Walk(walker, cells), step = FigureStep(walker);
            if (step <= 0f) step = walk / cells;
            for (int i = 0; i * step < walk - 0.01f; i++)
            {
                bool left = (i & 1) == 0;
                After(step * i, () =>
                {
                    if (!PlayVanilla("脚步", left ? "SFX_Step_Left" : "SFX_Step_Right", vol))
                        PlayMine("脚步", left ? "step_soft_l" : "step_soft_r", vol);
                });
            }
        }



        private static readonly Dictionary<string, Sprite> _flyIcons = new Dictionary<string, Sprite>();


        internal static Sprite ThrowIcon(ItemKind kind)
        {
            return FlyIcon(LookOf(kind) != null && LookOf(kind).Icon != null ? LookOf(kind).Icon : "empty_beer_bottle");
        }


        internal static Sprite FlyIcon(string id)
        {
            Sprite s;
            if (_flyIcons.TryGetValue(id, out s)) return s;

            ProbeLog.Try("飞行图 " + id, () =>
            {
                GameItem g = DirectoryMaster.Item(id, false);
                if (g == null) return;
                try { s = Looks.ItemIcon(g); }
                finally { try { g.Destroy(); } catch (Exception e) { ProbeLog.Line("!! 销毁临时 " + id + " 出错：" + e.Message); } }
                ProbeLog.Line("[动效] 飞行图 " + id + "：" + (s != null ? s.name : "拿不到"));
            });
            if (s != null && s.texture != null) s.texture.filterMode = FilterMode.Point;
            _flyIcons[id] = s;
            return s;
        }

        internal const float ArcFly = 0.35f;


        private static float Arc(Pos from, Pos to, Sprite icon, Action land)
        {
            const float fly = ArcFly;
            Vector2 a = Center(from), b = Center(to);
            float size = Mathf.Round(_cell * 0.5f);
            Image img = Ui.Box(_fxLayer, a.x - size / 2f, a.y - size / 2f, size, size, icon != null ? Color.white : new Color(0.55f, 0.55f, 0.58f));
            if (icon != null) { img.sprite = icon; img.preserveAspect = true; }
            img.raycastTarget = false;
            ArcFx f = img.gameObject.AddComponent<ArcFx>();
            f.Begin(a, b, _cell, fly);
            After(fly, () => { if (land != null) ProbeLog.Try("落地", () => land()); });
            DevArcs++;
            DevArcIcon = icon != null ? icon.name : null;
            return fly + 0.05f;
        }


        private static void Landed(ItemKind kind, Pos at)
        {
            if (_fxLayer == null) return;
            ThrowLook l = LookOf(kind);
            if (l != null && l.Land != null) l.Land(at);
        }


        private static void FlashLanded(Pos at, int radius)
        {
            PlayMine("闪光弹落地", "fx_flash_bang");
            MarkLoud();
            bool white = ModSettings.FlashFx;
            Color c = white ? new Color(1f, 1f, 1f, 0.92f) : new Color(1f, 0.93f, 0.62f, 0.45f);
            BurstArea(_b.SquareCells(at, radius), c, 0.10f, 0.12f);
            if (white) DevFlashWhite++; else DevFlashSoft++;
        }


        private static void BlastLanded(Pos at, int radius, bool silent = false)
        {
            if (!silent) PlayMine("榴弹落地", "fx_flash_bang");
            MarkLoud();
            MarkScorch(at);
            BurstArea(_b.ThrownBlastCells(at, radius), new Color(1f, 0.62f, 0.25f, 0.55f), 0.10f, 0.25f);
            Shake(0.06f, 0.18f);
        }


        private static float AirBlastBeat(BattleEvent e)
        {
            bool own = e.Note != null && !string.IsNullOrEmpty(e.Note.Sound);
            if (own) PlayModSound(e.Note.Source, e.Note.Sound);
            if (FeelOn) BlastLanded(e.To, e.Radius, own);
            return 0.35f;
        }


        private static float AirDropBeat(BattleEvent e)
        {
            if (e.Note == null || _airLine == null) return 0f;
            string source = e.Note.Source, sound = e.Note.Sound;
            Action land = () =>
            {
                if (!string.IsNullOrEmpty(sound)) PlayModSound(source, sound);
                else PlayVanilla("空投落地", "tiny_metal_drop");
            };
            if (!FeelOn) { land(); return 0f; }
            return Arc(new Pos(e.To.X, e.To.Y - 2), e.To, FlyIcon(AirItem), land);
        }


        private static void BurstArea(List<Pos> cells, Color c, float hold, float fade)
        {
            foreach (Pos p in cells)
            {
                if (_b.Grid.Get(p) == Terrain.Void) continue;
                Image img = Ui.Box(_fxLayer, _ox + p.X * _cell, _oy + p.Y * _cell, _cell, _cell, c);
                img.raycastTarget = false;
                img.gameObject.AddComponent<FadeFx>().Begin(hold, fade, 1f);
            }
        }

        private static readonly Color SmokePuff = new Color(0.62f, 0.62f, 0.66f, 0.55f);


        private static void SmokeGrow(Pos at, int radius)
        {
            foreach (Pos p in _b.SquareCells(at, radius))
            {
                if (_b.Grid.Get(p) == Terrain.Void) continue;
                int dx = p.X - at.X, dy = p.Y - at.Y;
                float delay = (dx == 0 && dy == 0) ? 0f : (dx == 0 || dy == 0) ? 0.15f : 0.28f;
                Image img = Ui.Box(_fxLayer, _ox + p.X * _cell, _oy + p.Y * _cell, _cell, _cell, new Color(SmokePuff.r, SmokePuff.g, SmokePuff.b, 0f));
                img.raycastTarget = false;
                img.gameObject.AddComponent<FadeFx>().Grow(delay, 0.12f, SmokePuff.a, 0.5f);
            }
        }


        private static void SmokeFade(Pos at, int radius)
        {
            foreach (Pos p in _b.SquareCells(at, radius))
            {
                if (_b.Grid.Get(p) == Terrain.Void) continue;
                Image img = Ui.Box(_fxLayer, _ox + p.X * _cell, _oy + p.Y * _cell, _cell, _cell, SmokePuff);
                img.raycastTarget = false;
                img.gameObject.AddComponent<FadeFx>().Begin(0f, 0.5f, SmokePuff.a);
            }
        }


        private static void Laser(Pos from, Pos to)
        {
            Color red = new Color(1f, 0.18f, 0.16f, 0.9f);
            Vector2 a = Chest(from), b = Center(to);
            Image line = Ui.Line(_fxLayer, a.x, a.y, b.x, b.y, Mathf.Max(2f, Mathf.Round(_cell / 48f) * 2f), red);
            if (line != null) { line.raycastTarget = false; line.gameObject.AddComponent<FadeFx>().Begin(0.10f, 0.15f, red.a); }
            float d = Mathf.Max(4f, Mathf.Round(_cell / 48f) * 4f);
            Image dot = Ui.Box(_fxLayer, b.x - d / 2f, b.y - d / 2f, d, d, red);
            dot.raycastTarget = false;
            dot.gameObject.AddComponent<FadeFx>().Blink(2, 0.12f);
            PlayMine("激光点", "fx_laser_beep", 0.8f);
        }


        private static float BeamBeat(BattleEvent e)
        {
            BeamLooks.Draw draw = BeamLooks.Of(e.Note);
            if (draw == null) return FxBullet(FxBody(e.From), FxBody(e.To)) + 0.05f;
            var hits = new List<Vector2>();

            for (int i = _queueAt; i < _queue.Count && _queue[i].Type != EventType.AllyBeam; i++)
            {
                if (_queue[i].Type != EventType.Damaged) continue;
                Pos p = PosOf(_queue[i].UnitId);
                Vector2 at = Chest(p);

                if ((p != e.From || PosOf(e.UnitId) != e.From) && !hits.Contains(at) && Vector2.Distance(Chest(e.From), at) + Vector2.Distance(at, Chest(e.To)) < Vector2.Distance(Chest(e.From), Chest(e.To)) + 1f) hits.Add(at);
            }
            return draw(_fxLayer, Chest(e.From), Chest(e.To), hits, _cell);
        }




        private static void DoorFade(Pos at)
        {
            if (!_b.Grid.InBounds(at)) return;
            bool side = SideWalled(at.X, at.Y);
            Door door = DoorOn(at);
            string key = side ? (InUpper ? DoorKey("nr_door_side", door) : "nr_door_side") : DoorKey("nr_door", door);
            if (Art.Get(key) == null) return;
            RectTransform holder = Ui.Rect(_fxLayer, "door_fade", 0f, 0f, CanvasW, CanvasH);
            RectTransform was = _objectLayer;
            _objectLayer = holder;
            try { Sprite(holder, key, _ox + at.X * _cell, _oy + at.Y * _cell, false); }
            finally { _objectLayer = was; }
            holder.gameObject.AddComponent<FadeFx>().BeginGroup(0f, 0.15f);
        }


        private static void RedEdge()
        {
            if (_view == null) return;
            float t = Mathf.Round(Mathf.Max(8f, _cell * 0.18f));
            Color c = new Color(0.85f, 0.12f, 0.10f, 0.55f);
            float w = CanvasW + 2f * Win, h = CanvasH + 2f * Win;
            RectTransform g = Ui.Rect(_window, "red_edge", 0f, 0f, w, h);
            Ui.Box(g, 0f, 0f, w, t, c).raycastTarget = false;
            Ui.Box(g, 0f, h - t, w, t, c).raycastTarget = false;
            Ui.Box(g, 0f, t, t, h - 2f * t, c).raycastTarget = false;
            Ui.Box(g, w - t, t, t, h - 2f * t, c).raycastTarget = false;
            g.gameObject.AddComponent<FadeFx>().BeginGroup(0.05f, 0.15f);
            DevRedEdges++;
        }

        private static RectTransform _wideBanner;


        internal static void Banner(bool yours)
        {
            if (!FeelOn || _view == null || FastNow) return;
            float w = Mathf.Min(AreaW, 420f);
            RectTransform g = BannerAt(_fixedLayer, "turn_banner", AreaW, 44f);
            Ui.Box(g, 0f, 0f, w, 44f, new Color(0.06f, 0.05f, 0.06f, 0.88f)).raycastTarget = false;
            Ui.Box(g, 0f, 0f, 4f, 44f, yours ? Ui.Cyan : Ui.Bad).raycastTarget = false;
            BannerText(g, 16f, w - 24f, 44f, 22f, TextAlignmentOptions.Left, yours ? Ui.Ink : new Color(1f, 0.55f, 0.50f), Loc.T(yours ? "nightrun.battle.banner_you" : "nightrun.battle.banner_enemy"));
            g.gameObject.AddComponent<BannerFx>().Begin(AreaW, w, 0.5f);
            PlayVanilla("回合", "click_vintage");
            DevBanners++;
#if !NR_RELEASE
            DevBannerSaid += yours ? "你" : "敌";
#endif
            if (RealInputBlocked) ProbeLog.Line("[动效] 横幅 " + (yours ? "你的回合" : "敌人回合"));
        }


        private static void WideBanner(string text, float hold)
        {
            DropWideBanner();
            if (!FeelOn || _view == null) return;
            const float h = 72f;
            _wideBanner = BannerAt(_fixedLayer, "wide_banner", AreaW, h);
            _wideBanner.gameObject.AddComponent<RectMask2D>();
            RectTransform g = Ui.Rect(_wideBanner, "strip", 0f, 0f, AreaW, h);
            Ui.Box(g, 0f, 0f, AreaW, h, new Color(0.06f, 0.05f, 0.06f, 0.84f)).raycastTarget = false;
            Ui.Box(g, 0f, 0f, AreaW, 2f, Ui.Cyan).raycastTarget = false;
            Ui.Box(g, 0f, h - 2f, AreaW, 2f, Ui.Cyan).raycastTarget = false;
            TextMeshProUGUI tx = BannerText(g, 0f, AreaW, h, 36f, TextAlignmentOptions.Center, Ui.Ink, text);
            if (text.Length <= 2) tx.characterSpacing = 100f;
            g.gameObject.AddComponent<BannerFx>().Begin(AreaW, AreaW, hold);
            PlayVanilla("回合", "click_vintage");
        }

        private static void DropWideBanner()
        {
            if (_wideBanner != null) UnityEngine.Object.Destroy(_wideBanner.gameObject);
            _wideBanner = null;
        }


        private static RectTransform BannerAt(RectTransform parent, string name, float w, float h)
        {
            return Ui.Rect(parent, name, 0f, BoardY + Mathf.Round(AreaH * 0.18f), w, h);
        }

        private static TextMeshProUGUI BannerText(RectTransform g, float x, float w, float h, float size, TextAlignmentOptions align, Color color, string text)
        {
            TextMeshProUGUI tx = Ui.Text(g, x, 4f, w, h - 8f, size, align, color, text);
            tx.enableWordWrapping = false;
            tx.raycastTarget = false;
            return tx;
        }




        internal const float ToppleFor = 0.2f;





        private static float Topple(int id, int index, float slow = ToppleFor)
        {
            if (!FeelOn) return 0f;
            RectTransform obj, over;
            if (!_uObj.TryGetValue(id, out obj) || obj == null || !obj.gameObject.activeSelf) return 0f;
            _uOver.TryGetValue(id, out over);
            Pos at = PosOf(id);
            Unit u = _b.Find(id);
            bool left = u != null && ShownFacing(u) == Dir.Left;
            Vector2 feet = new Vector2(_ox + at.X * _cell + _cell * 0.5f, _oy + at.Y * _cell + _cell * 0.88f);
            foreach (Motion m in obj.GetComponents<Motion>()) UnityEngine.Object.Destroy(m);
            float fall = FigureFalls(id, index, slow / ToppleFor);
            if (fall <= 0f) { fall = slow; obj.gameObject.AddComponent<ToppleFx>().Begin(feet, left ? 90f : -90f, fall); }
            if (over != null) over.gameObject.AddComponent<FadeFx>().BeginGroup(0f, 0.15f);
            After(fall, () =>
            {

                RectTransform o;
                if (_uObj.TryGetValue(id, out o) && o != null) UnFeel(o);
                if (_uOver.TryGetValue(id, out o) && o != null) UnFeel(o);
                _toppling.Remove(id);
                RebuildSoon();
            });
            _toppling.Add(id);
            PlayScreen.Later(fall, index, ShowPart.Down);
            DevTopples++;
            return fall;
        }


        private static void FeelStop()
        {
            _freezeLeft = 0f;
            _toppling.Clear();
            foreach (int id in _uObj.Keys) { FigureActor a = ActorOf(id); if (a != null) a.Rest(); }
            foreach (RectTransform r in _uObj.Values) if (r != null) UnFeel(r);
            foreach (RectTransform r in _uOver.Values) if (r != null) UnFeel(r);
        }


        private static void UnFeel(RectTransform r)
        {
            foreach (ToppleFx t in r.GetComponents<ToppleFx>()) t.Restore();
            foreach (FadeFx f in r.GetComponents<FadeFx>()) UnityEngine.Object.Destroy(f);
            CanvasGroup cg = r.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
        }


        private static void FadeLeaving(int id)
        {
            if (!FeelOn) return;
            After(Mathf.Max(0f, GoneHold - 0.25f), () =>
            {
                RectTransform r;
                if (_uObj.TryGetValue(id, out r) && r != null) r.gameObject.AddComponent<FadeFx>().BeginGroup(0f, 0.25f);
                if (_uOver.TryGetValue(id, out r) && r != null) r.gameObject.AddComponent<FadeFx>().BeginGroup(0f, 0.25f);
            });
        }


        private static void StunStars(RectTransform over, float cx, float cy)
        {
            if (DevFeelOff) return;
            float r = Mathf.Round(_cell * 0.18f), d = Mathf.Max(3f, Mathf.Round(_cell / 48f) * 3f);
            RectTransform g = Ui.Rect(over, "stars", 0f, 0f, CanvasW, CanvasH);
            var dots = new List<RectTransform>();
            for (int i = 0; i < 3; i++)
            {
                Image s = Ui.Box(g, cx - d / 2f, cy - d / 2f, d, d, Exclaim.Yellow);
                s.raycastTarget = false;
                dots.Add(s.rectTransform);
            }
            g.gameObject.AddComponent<StarsFx>().Begin(dots, new Vector2(cx, cy), r, d);
        }
    }


    internal class ArcFx : MonoBehaviour
    {
        private RectTransform _rt;
        private Vector2 _a, _b;
        private float _t, _fly, _high, _size;
        private Graphic _g;

        public void Begin(Vector2 a, Vector2 b, float cell, float fly)
        {
            _rt = (RectTransform)transform;
            _g = GetComponent<Graphic>();
            _a = a; _b = b; _fly = fly; _high = cell * 1f; _size = _rt.sizeDelta.x;
            Apply();
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.FeelSpeed;
            Apply();
            if (_t >= _fly + ShotArt.ArcRest) Destroy(gameObject);
        }

        private void Apply()
        {
            float alpha;
            Vector2 p = ShotArt.Arc(_a, _b, _high, _t, _fly, out alpha);
            if (_g != null) { Color c = _g.color; c.a = alpha; _g.color = c; }
            _rt.anchoredPosition = new Vector2(p.x - _size / 2f, -(p.y - _size / 2f));
        }
    }


    internal class FadeFx : MonoBehaviour
    {
        private enum Mode { Out, Grow, Blink, Group }
        private Mode _mode;
        private float _t, _hold, _fade, _alpha, _stay;
        private int _blinks;
        private Graphic _g;
        private CanvasGroup _cg;

        public void Begin(float hold, float fade, float alpha) { _mode = Mode.Out; _hold = hold; _fade = fade; _alpha = alpha; _g = GetComponent<Graphic>(); Apply(); }

        public void Grow(float delay, float fadeIn, float alpha, float stay) { _mode = Mode.Grow; _hold = delay; _fade = fadeIn; _alpha = alpha; _stay = stay; _g = GetComponent<Graphic>(); Apply(); }
        public void Blink(int times, float each) { _mode = Mode.Blink; _blinks = times; _fade = each; _g = GetComponent<Graphic>(); Apply(); }

        public void BeginGroup(float hold, float fade)
        {
            _mode = Mode.Group; _hold = hold; _fade = fade;
            _cg = GetComponent<CanvasGroup>();
            if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();
            _cg.blocksRaycasts = false;
            Apply();
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.FeelSpeed;
            Apply();
        }

        private void Apply()
        {
            switch (_mode)
            {
                case Mode.Out:
                    {
                        float a = _t < _hold ? _alpha : _alpha * Mathf.Clamp01(1f - (_t - _hold) / Mathf.Max(0.01f, _fade));
                        Set(a);
                        if (_t >= _hold + _fade) Destroy(gameObject);
                        break;
                    }
                case Mode.Grow:
                    {
                        float a = _t < _hold ? 0f : _alpha * Mathf.Clamp01((_t - _hold) / Mathf.Max(0.01f, _fade));
                        Set(a);
                        if (_t >= _hold + _fade + _stay) Destroy(gameObject);
                        break;
                    }
                case Mode.Blink:
                    {
                        int n = Mathf.FloorToInt(_t / _fade);
                        Set(n % 2 == 0 ? 1f : 0f);
                        if (n >= _blinks * 2) Destroy(gameObject);
                        break;
                    }
                case Mode.Group:
                    {
                        if (_cg == null) { Destroy(this); return; }
                        _cg.alpha = _t < _hold ? 1f : Mathf.Clamp01(1f - (_t - _hold) / Mathf.Max(0.01f, _fade));

                        if (_t >= _hold + _fade) { if (name == "unit") Destroy(this); else Destroy(gameObject); }
                        break;
                    }
            }
        }

        private void Set(float a)
        {
            if (_g == null) return;
            Color c = _g.color; c.a = a; _g.color = c;
        }
    }


    internal class ShakeFx : MonoBehaviour
    {
        private float _t, _dur, _amp;

        public void Begin(float amp, float dur) { _t = 0f; _amp = amp; _dur = Mathf.Max(0.01f, dur); }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.FeelSpeed;
            if (_t >= _dur) { BattleView.SetShake(Vector2.zero); Destroy(this); return; }
            float k = 1f - _t / _dur;
            float x = Mathf.Round(Mathf.Sin(_t * 90f) * _amp * k), y = Mathf.Round(Mathf.Cos(_t * 70f) * _amp * 0.5f * k);
            BattleView.SetShake(new Vector2(x, y));
        }

        private void OnDestroy() { BattleView.SetShake(Vector2.zero); }
    }


    internal class ToppleFx : MonoBehaviour
    {
        private RectTransform _rt;
        private float _t, _dur, _angle;
        private Vector2 _pivot0, _pos0;

        public void Begin(Vector2 feetUi, float angle, float dur)
        {
            _rt = (RectTransform)transform;
            _pivot0 = _rt.pivot; _pos0 = _rt.anchoredPosition;
            Vector2 size = _rt.rect.size;
            Vector2 p = new Vector2(feetUi.x / Mathf.Max(1f, size.x), 1f - feetUi.y / Mathf.Max(1f, size.y));

            _rt.pivot = p;
            _rt.anchoredPosition = _pos0 + new Vector2((p.x - _pivot0.x) * size.x, (p.y - _pivot0.y) * size.y);
            _angle = angle; _dur = Mathf.Max(0.01f, dur);
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.FeelSpeed;
            float k = Mathf.Clamp01(_t / _dur);
            k = k * k;
            _rt.localEulerAngles = new Vector3(0f, 0f, _angle * k);
        }


        public void Restore()
        {
            if (_rt == null) _rt = (RectTransform)transform;
            _rt.localEulerAngles = Vector3.zero;
            _rt.pivot = _pivot0;
            _rt.anchoredPosition = _pos0;
            Destroy(this);
        }
    }


    internal class BannerFx : MonoBehaviour
    {
        private RectTransform _rt;
        private float _t, _areaW, _w, _hold;
        internal const float In = 0.15f, Out = 0.15f;

        public void Begin(float areaW, float w, float hold) { _rt = (RectTransform)transform; _areaW = areaW; _w = w; _hold = hold; Apply(); }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            Apply();
            if (_t >= In + _hold + Out) Destroy(gameObject);
        }

        private void Apply()
        {
            float mid = (_areaW - _w) / 2f, x;
            if (_t < In) x = Mathf.Lerp(-_w, mid, _t / In);
            else if (_t < In + _hold) x = mid;
            else x = Mathf.Lerp(mid, _areaW, (_t - In - _hold) / Out);
            Vector2 p = _rt.anchoredPosition;
            _rt.anchoredPosition = new Vector2(Mathf.Round(x), p.y);
        }
    }


    internal class StarsFx : MonoBehaviour
    {
        private List<RectTransform> _dots;
        private Vector2 _c;
        private float _r, _d;

        public void Begin(List<RectTransform> dots, Vector2 center, float r, float d) { _dots = dots; _c = center; _r = r; _d = d; Update(); }

        private void Update()
        {
            if (_dots == null) return;
            float ph = Time.unscaledTime * 4f;
            for (int i = 0; i < _dots.Count; i++)
            {
                if (_dots[i] == null) continue;
                float a = ph + i * Mathf.PI * 2f / _dots.Count;
                float x = _c.x + Mathf.Cos(a) * _r, y = _c.y + Mathf.Sin(a) * _r * 0.4f;
                _dots[i].anchoredPosition = new Vector2(Mathf.Round(x - _d / 2f), -Mathf.Round(y - _d / 2f));
            }
        }
    }
}
