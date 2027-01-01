using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{

    internal class PonderCue
    {
        internal float At, End;
        internal bool On(float t) { return t >= At && t < End; }
    }


    internal sealed class PonderLine : PonderCue
    {
        internal string Text, Where;
        internal Pos? Cell;

        internal Rect? Box;
        internal List<KeyValuePair<string, int>> Rows;
    }


    internal sealed class PonderBand : PonderCue { internal Pos From, Till; }


    internal sealed class PonderPress : PonderCue { internal float Down; internal string Where, Key; internal bool Right; }


    internal struct PonderSnap { internal float At; internal Battle In; internal PonderAim Aim; }


    internal sealed class PonderPack : PonderCue { internal string What; }


    internal sealed class PonderBody
    {
        internal float At;
        internal bool On;
        internal Battle In;
        internal Unit Who;

        internal Pos Spot;
        internal float Walk;
        internal int Hp, Max, Temp, Dur, DurMax;
        internal double Guard, Eff;
        internal bool Down;
        internal PonderBody Copy(float at) { var b = (PonderBody)MemberwiseClone(); b.At = at; return b; }
    }


    internal sealed class PonderHand { internal float At; internal Battle In; internal int Loaded, Kick = -1; }





    internal sealed partial class PonderFilm
    {
        private const float FadeIn = 0.25f, FadeOut = 0.2f, Creep = 1.5f, Land = 0.9f;
        internal const float FocusTime = 1.1f, Slide = 0.7f;

        internal readonly PonderShow Show;
        internal float Length;

        internal readonly List<float> Ticks = new List<float>();
        internal readonly List<PonderLine> Lines = new List<PonderLine>(), Glows = new List<PonderLine>(), Counts = new List<PonderLine>();
        internal readonly List<PonderPress> Presses = new List<PonderPress>();
        internal readonly List<PonderCue> Turns = new List<PonderCue>(), Bobs = new List<PonderCue>(), Menus = new List<PonderCue>();
        internal readonly Dictionary<int, List<PonderBody>> Bodies = new Dictionary<int, List<PonderBody>>();
        internal readonly List<PonderHand> Hands = new List<PonderHand>();
        internal readonly List<PonderSnap> Snaps = new List<PonderSnap>();
        internal readonly List<PonderPack> Packs = new List<PonderPack>();
        private PonderAim _aim = PonderAim.None;

        internal readonly List<KeyValuePair<float, PonderTag?>> Tags = new List<KeyValuePair<float, PonderTag?>>();
        internal readonly List<KeyValuePair<float, List<Pos>>> Tiles = new List<KeyValuePair<float, List<Pos>>>();
        internal readonly List<PonderBand> Bands = new List<PonderBand>();
        private int _tagged = -1;
        internal readonly List<KeyValuePair<float, Action>> Sounds = new List<KeyValuePair<float, Action>>();

        internal float? Focus;

        internal readonly bool AmmoCard;

        private float _t;
        private Battle _now;
        private PonderBullet _hung;
        private PonderAct _hungAct;
        private int _hungFor;
        private Action _pick;

        internal PonderFilm(PonderShow show)
        {
            Show = show;
            PonderStep[] steps = show.Def.Steps;
            AmmoCard = Array.Exists(steps, s => s.At == PonderDef.You + ".ammo");
            bool hand = Array.Exists(steps, s => s.Click && Array.IndexOf(OnHand, s.What) >= 0 || InHand(s.At) || (s.Kind == PonderKind.Focus || s.Kind == PonderKind.Glow) && InHand(s.What));
            if (hand && !Array.Exists(steps, s => s.Kind == PonderKind.Focus && InHand(s.What))) Focus = -FocusTime;
            Snap(show.Start);
            for (int i = 0; i < show.Beats.Count; i++) Beat(show.Beats[i], i);
            if (_hung != null) Drop();
            bool acting = Lines.Count > 0 && Lines[Lines.Count - 1].End < _t;
            _t += 0.6f;
            Length = _t = Mathf.Max(_t, _fallen);
            if (acting) Lines[Lines.Count - 1].End = Length;
            foreach (PonderLine g in Glows) if (g.End == float.MaxValue) g.End = _t;
        }


        internal Battle Opening { get { return Snaps.FindLast(s => s.At <= 0f).In; } }


        private static readonly string[] OnHand = { "reload", "ammo", "mode" };

        private static bool InHand(string where)
        {
            return where != null && (where == "ap" || where == "stamina" || where == "vitals" || where == "fed" || where == "water" || where == "pain" || where == "chips" || where.StartsWith("hand") || where.StartsWith("button:") && !OnBar(where) || where.StartsWith("menu:"));
        }


        private static bool OnBar(string where) { return Array.IndexOf(Bar, where) >= 0 || Array.IndexOf(Controls, where) >= 0; }
        internal static readonly string[] Bar = { "button:fire", "button:charge", "button:aim" };

        internal static readonly string[] Controls = { "button:move", "button:undo", "button:intents", "button:end" };


        internal int Person(string where, out string part)
        {
            int dot = where.IndexOf('.'), id;
            part = dot < 0 ? "" : where.Substring(dot + 1);
            return Show.Ids.TryGetValue(dot < 0 ? where : where.Substring(0, dot), out id) ? id : -1;
        }

        internal static T Last<T>(List<T> l, Predicate<T> ok) where T : class { return l.FindLast(ok); }



        private void Beat(PonderBeat beat, int i)
        {
            PonderStep s = beat.Step;
            if (s.Off) { Snap(beat.Now); return; }
            switch (s.Kind)
            {
                case PonderKind.Say: Say(s, i); break;
                case PonderKind.Show: Snap(beat.Now); _t += 0.5f; break;
                case PonderKind.Hide: Snap(beat.Now); _t += 0.35f; break;
                case PonderKind.Focus:
                    if (!InHand(s.What) || Focus != null) break;
                    _t += 0.8f;
                    Focus = _t;
                    _t += FocusTime;
                    break;
                case PonderKind.Glow: Glows.Add(new PonderLine { At = _t, End = float.MaxValue, Where = s.What }); break;
                case PonderKind.Wait: _t += s.Ms / 1000f; break;
                case PonderKind.Do: case PonderKind.Foe: Do(beat); break;
                case PonderKind.Reset: Wipes.Add(_t); goto case PonderKind.Hold;
                case PonderKind.Hold: Snap(beat.Now); _t += 0.5f; break;
                case PonderKind.Put: Snap(beat.Now); if (_t > 0f) _t += 0.3f; break;
                case PonderKind.Tag:
                    _tagged = beat.Tag == null ? -1 : beat.Tag.Value.Who;
                    Tags.Add(new KeyValuePair<float, PonderTag?>(_t, beat.Tag));
                    _t += 0.35f;
                    break;
                case PonderKind.Hover:
                    _aim.Hover = s.Cell ?? (s.What.Length > 0 ? _now.Find(Show.Ids[s.What]).Pos : (Pos?)null);
                    Aimed(0.35f);
                    break;
                case PonderKind.Select:
                    _aim.Picked = _aim.Target = -1;
                    _aim.PickedMove = s.Cell;
                    if (!string.IsNullOrEmpty(s.What))
                    {
                        Unit u = _now.Find(Show.Ids[s.What]);
                        if (u.Mood == Mood.Hostile) _aim.Picked = u.Id; else _aim.Target = u.Id;
                    }
                    Aimed(0.35f);
                    break;
                case PonderKind.Intents: _aim.Intents = s.On; Aimed(0.35f); break;
                case PonderKind.Menu:
                    _aim.MenuAt = s.Cell;
                    _aim.Menu = s.Cell == null && !string.IsNullOrEmpty(s.What) ? Show.Ids[s.What] : -1;
                    Aimed(0.35f);
                    break;
                case PonderKind.Pack:
                    foreach (PonderPack open in Packs) if (open.End > _t) open.End = _t;
                    if (s.What.Length > 0) Packs.Add(new PonderPack { At = _t, End = float.MaxValue, What = s.What });
                    _t += 0.35f;
                    break;
                case PonderKind.Point:
                    Press(s.Cell != null ? "cell:" + s.Cell.Value.X + "," + s.Cell.Value.Y : s.What, s.Right);
                    break;
                case PonderKind.Tiles:
                    Tiles.Add(new KeyValuePair<float, List<Pos>>(_t, beat.Tiles));
                    _t += 0.35f;
                    break;
            }
        }

        private void Aimed(float wait)
        {
            Snaps.Add(new PonderSnap { At = _t, In = _now, Aim = _aim });
            _t += wait;
        }

        private void Say(PonderStep s, int i)
        {
            string text = Show.Line(i);
            float hold = s.Ms > 0 ? s.Ms / 1000f : HoldFor(text);
            var line = new PonderLine { At = _t, End = _t + FadeIn + hold + FadeOut, Text = text, Where = s.At, Cell = s.Cell, Rows = Compared(s.What) };
            Lines.Add(line);
            Ticks.Add(_t);
            if (_hung != null)
            {
                bool last = --_hungFor == 0;
                PonderBeat beat = Show.Beats.Find(b => b.Acts.Contains(_hungAct));
                _hung.Values.Add(new KeyValuePair<float, double>(_t + FadeIn, Number(last ? "through" : "after_guard", beat)));
            }
            else if (_pick != null) _hungFor--;
            _t = line.End;
            foreach (PonderLine g in Glows) if (g.End == float.MaxValue) g.End = _t;
            if (_hungFor > 0) return;
            if (_hung != null) Drop();
            if (_pick != null) { Action pick = _pick; _pick = null; pick(); }
        }


        private static float HoldFor(string text)
        {
            float n = 0f;
            foreach (char c in text) n += c >= 0x2E80 ? 1f : 0.42f;
            return Mathf.Max(2f, 1.2f + 0.11f * n);
        }

        private static double Number(string name, PonderBeat beat) { return Array.Find(PonderNumbers.All, n => n.Name == name).Of(beat).Value; }

        private static readonly Regex CountOf = new Regex(@"\{(\w+)\.count\}");


        private List<KeyValuePair<string, int>> Compared(string key)
        {
            MatchCollection found = CountOf.Matches(Loc.T(key));
            if (found.Count < 2) return null;
            var rows = new List<KeyValuePair<string, int>>();
            foreach (Match m in found)
            {
                PonderBeat b = Show.Beats.Find(x => x.Step.As == m.Groups[1].Value);
                HeldItem used = b.Before.Find(Battle.HeroId).Hands[b.Acts.FindLast(a => !a.Filler).Do.Hand];
                if (used == null) return null;
                rows.Add(new KeyValuePair<string, int>(used.Weapon.IsGun ? AmmoKeys.Name(used.Rounds) : GameBridge.VanillaItemName(used.Weapon.Id), b.Count));
            }
            return rows;
        }



        private void Do(PonderBeat beat)
        {
            int real = beat.Acts.FindAll(a => !a.Filler).Count, n = beat.Count - real;
            float pace = Mathf.Clamp(4f / real, 0.14f, 0.5f);
            PonderStep s = beat.Step;
            int counted = Counts.Count;
            foreach (PonderAct act in beat.Acts)
            {
                if (act.Filler) { Snap(act.After); continue; }
                n++;
                if (act.Enemy) { Attack(act, s, 0f); continue; }
                if (act.Undo)
                {
                    if (s.Click) Press("button:undo");
                    Snap(act.After);
                    _t += 0.6f;
                    continue;
                }

                _aim.Picked = -1; _aim.PickedMove = null; _aim.Menu = -1; _aim.MenuAt = null;
                switch (act.Do.Type)
                {
                    case ActionType.Reload: Reload(s, act); break;
                    case ActionType.FireMode:
                        if (s.Click) Press("button:mode");
                        Snap(act.After);
                        _t += 0.4f;
                        break;
                    case ActionType.EndTurn:
                        if (s.Click) Press("button:end");
                        Turns.Add(new PonderCue { At = _t, End = _t + 1.2f });
                        _t += 0.9f;
                        Attack(act, s, 0f);
                        break;
                    default:
                        if (s.Click) Press("button:" + s.What);
                        if (act.Do.Type == ActionType.Band) Bands.Add(new PonderBand { At = _t, End = _t + 2.5f, From = s.Cell.Value, Till = s.Cell2.Value });
                        if (s.Repeats && real > 1) Counts.Add(new PonderLine { At = _t, End = _t + pace, Text = Loc.T("nightrun.ponder.shot_n", n) });
                        Attack(act, s, real > 1 ? pace : 0f);
                        break;
                }
            }
            if (Counts.Count > counted) { Counts[Counts.Count - 1].End = _t + 0.8f; _t += 0.6f; }
        }


        private static readonly Dictionary<string, string> BarKeys = new Dictionary<string, string>
        { { "button:aim", KeyBinds.Aim }, { "button:charge", KeyBinds.Charge }, { "button:undo", KeyBinds.Undo }, { "button:end", KeyBinds.EndTurn },
          { "button:move", KeyBinds.Move }, { "button:intents", KeyBinds.Intents }, { "button:reload", KeyBinds.Reload } };

        private void Press(string where, bool right = false)
        {
            string key = null, bound;
            if (BarKeys.TryGetValue(where, out bound)) key = KeyBinds.Name(bound);
            var p = new PonderPress { At = _t, Down = _t + Slide + 0.75f, Where = where, Key = key, Right = right };
            p.End = p.Down + 0.18f;
            Presses.Add(p);
            _t = p.End;
        }

        private void Reload(PonderStep s, PonderAct act)
        {
            bool ammo = s.What == "ammo";
            Action load = () =>
            {
                WeaponSpec gun = act.After.Find(Battle.HeroId).Hands[act.Do.Hand].Weapon;
                Sound(() => BattleView.PonderReload(gun));
                Move(Battle.HeroId, FigureAct.Reload, null, act.Do.Hand);
                Bobs.Add(new PonderCue { At = _t, End = _t + 0.5f });
                Snap(act.After);
                _t += 0.6f;
            };
            if (!s.Click) { load(); return; }
            Press("button:" + s.What);
            if (!ammo) { load(); return; }
            var menu = new PonderCue { At = _t, End = float.MaxValue };
            Menus.Add(menu);
            _t += 0.3f;
            Action pick = () => { Press("menu:" + ModStats.RoundNames[(int)s.Rounds]); menu.End = _t; load(); };
            if (s.Slow == 0) { pick(); return; }
            _hungFor = s.Slow;
            _pick = pick;
        }

        private static int DurOf(Unit u) { return Battle.ArmorDurOf(u); }

        private void Sound(Action play) { Sounds.Add(new KeyValuePair<float, Action>(_t, play)); }




        private void Loaded(int fired, ShotReport shot)
        {
            Hands.Add(new PonderHand { At = _t, In = _now, Loaded = _now.Find(Battle.HeroId).Hands[PonderMoves.GunHand].Loaded - fired, Kick = shot != null ? shot.Calc.RecoilNow : -1 });
        }


        private void Snap(Battle b, bool retag = true)
        {
            _now = b;
            HeldItem gun = b.Find(Battle.HeroId).Hands[PonderMoves.GunHand];
            Hands.Add(new PonderHand { At = _t, In = b, Loaded = gun != null ? gun.Loaded : 0 });
            Snaps.Add(new PonderSnap { At = _t, In = b, Aim = _aim });
            foreach (int id in Show.Ids.Values)
            {
                Unit u = b.Units.Find(x => x.Id == id);
                List<PonderBody> track;
                if (!Bodies.TryGetValue(id, out track)) Bodies[id] = track = new List<PonderBody>();
                if (u == null)
                {
                    if (track.Count > 0 && track[track.Count - 1].On) { PonderBody gone = track[track.Count - 1].Copy(_t); gone.On = false; track.Add(gone); }
                    continue;
                }
                var body = new PonderBody { At = _t, On = true, In = b, Who = u, Spot = u.Pos, Hp = Math.Max(0, u.Hp), Max = u.MaxHp, Temp = Battle.TempOf(u), Dur = DurOf(u), DurMax = Battle.ArmorMaxOf(u), Down = u.Down };
                double after;
                ArmorKit.Show(u.Kit, 0, 0, b.Cfg, out body.Guard, out body.Eff, out after);
                track.Add(body);
            }
            if (_tagged < 0) return;
            Unit t = b.Find(_tagged);
            if (t == null) { Tags.Add(new KeyValuePair<float, PonderTag?>(_t, null)); _tagged = -1; }
            else if (retag) Tags.Add(new KeyValuePair<float, PonderTag?>(_t, PonderTag.Of(b, t)));
        }
    }
}
