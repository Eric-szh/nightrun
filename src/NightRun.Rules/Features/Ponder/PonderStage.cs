using System;
using System.Collections.Generic;
using System.Linq;

namespace NightRun.Rules
{

    public sealed class PonderBeat
    {
        public readonly PonderStep Step;

        public readonly List<PonderAct> Acts = new List<PonderAct>();

        public Battle Now;

        internal Battle Before, After;

        internal int Shots;
        internal List<PonderHit> Hits;

        internal PonderHit Hit { get { return Hits != null && Hits.Count > 0 ? Hits[0] : null; } }

        internal int Count;

        internal PonderTag? Tag;
        internal List<Pos> Tiles;
        internal double? Far;

        internal PonderBeat(PonderStep step) { Step = step; }
    }


    internal sealed class PonderHit
    {
        internal int Victim, HpBefore, HpAfter, Temp;

        internal ShotReport Shot;

        internal int Through { get { return HpBefore - HpAfter + Temp; } }

        internal static List<PonderHit> All(Battle before, List<BattleEvent> events)
        {
            var all = new List<PonderHit>();
            for (int i = 0; i < events.Count; i++)
                if (events[i].Type == EventType.MeleeHit || IsShot(events[i]) && events[i].Report.Hurt) all.Add(Read(before, events, i));
            return all;
        }


        internal static bool IsShot(BattleEvent e)
        {
            return e.Report != null && (e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss || e.Type == EventType.EnemyShotHit || e.Type == EventType.EnemyShotMiss);
        }

        private static PonderHit Read(Battle before, List<BattleEvent> events, int i)
        {
            ShotReport s = events[i].Report;
            if (s != null) return new PonderHit { Shot = s, Victim = s.VictimId, HpBefore = s.HpBefore, HpAfter = s.HpAfter, Temp = s.TempSoak };
            int id = events[i].TargetId, hp = before.Find(id).Hp;
            var h = new PonderHit { Victim = id, HpBefore = hp, HpAfter = hp };
            h.HpAfter = Math.Max(0, hp - Lost(events, i, id, out h.Temp));
            return h;
        }


        internal static int Lost(List<BattleEvent> events, int i, int id, out int temp)
        {
            temp = 0;
            for (; i < events.Count; i++)
            {
                BattleEvent e = events[i];
                if (e.UnitId != id) continue;
                if (e.Type == EventType.TempSoak) temp += e.Amount;
                if (e.Type == EventType.Damaged) return e.Amount;
            }
            return 0;
        }
    }


    public sealed class PonderAct
    {
        public BattleAction Do;

        public bool Enemy;

        public bool Undo;

        public bool Filler;
        public List<BattleEvent> Events;
        public Battle After;
    }


    public sealed class PonderShow
    {
        public readonly PonderDef Def;
        public readonly List<PonderBeat> Beats = new List<PonderBeat>();

        public readonly Dictionary<string, int> Ids = new Dictionary<string, int>(StringComparer.Ordinal) { { PonderDef.You, Battle.HeroId } };
        public Battle Start;
        public string Problem;
        internal RulesConfig Cfg;

        internal PonderShow(PonderDef def) { Def = def; }


        public string Line(int i) { return PonderNumbers.Fill(Loc.T(Beats[i].Step.What), this, new List<string>()); }
    }





    public static class PonderStage
    {
        internal const int MostTimes = 99;

        internal static readonly string[] Moods = { "hostile", "unaware", "challenge", "trade" };
        internal static readonly string[] Faces = { "left", "right", "up", "down" };
        private static readonly Dir[] FaceDirs = { Dir.Left, Dir.Right, Dir.Up, Dir.Down };

        internal static readonly string[] Carried = { "food", "water", "bandage", "wire", "crowbar", "flash", "smoke", "junk", "casing", "laser", "salts" };

        private const int MostSeeds = 500;
        private const ulong FirstSeed = 1553;

        private const int FirstFoe = 101;


        public static PonderShow Run(PonderDef def, RulesConfig cfg)
        {
            var show = new PonderShow(def);
            string why = new Player(show, cfg).Play();
            if (why == null)
            {
                var bad = new List<string>();
                foreach (PonderBeat b in show.Beats) if (b.Step.Kind == PonderKind.Say) PonderNumbers.Fill(Loc.T(b.Step.What), show, bad);
                if (bad.Count > 0) why = string.Join("；", bad.ToArray());
            }
            if (why != null) ModRegistry.Say(def.What, why + "，这一段不收");
            show.Problem = why;
            return show;
        }

        private sealed class Player
        {
            private readonly PonderShow _show;
            private readonly PonderDef _def;
            private readonly RulesConfig _c;
            private readonly Dictionary<string, Unit> _fresh = new Dictionary<string, Unit>(StringComparer.Ordinal);
            private readonly Dictionary<string, int> _hits = new Dictionary<string, int>(StringComparer.Ordinal);
            private Battle _b;
            private GunBook _guns;
            private ulong _seed = FirstSeed;

            internal Player(PonderShow show, RulesConfig cfg)
            {
                _show = show; _def = show.Def;
                _c = show.Cfg = cfg.Clone();
                _c.MaxRounds = 0;
                _c.LookTurnChance = 0;
                _c.StreakPct = 0;
            }

            internal string Play()
            {
                string why = Open();
                for (int i = 0; why == null && i < _def.Steps.Length; i++)
                {
                    var beat = new PonderBeat(_def.Steps[i]);
                    why = Step(beat);
                    beat.Now = _b;
                    _show.Beats.Add(beat);
                    if (why != null) why = "steps[" + i + "]：" + why;
                }
                return why;
            }



            private string Open()
            {
                GunBook guns = _guns = GunBook.Show(_c, _def.Source, _def.Hero);
                var lo = new Loadout();
                string why = Outfit(_def.Hero, guns, lo);
                if (why != null) return why;
                _b = SmallRoom.Open(_def.Map, lo, guns, FirstSeed);
                if (_def.Hero.Hp != null) _b.Player.Hp = _def.Hero.Hp.Value;
                if (_def.Hero.Scarf != null) _b.Mask(_def.Hero.Scarf.Value);
                foreach (KeyValuePair<string, PonderSide> f in _def.Foes)
                {
                    MapFoe who = MapFoes.Written(f.Value.Look);
                    if (who == null) return "没有 " + f.Value.Look + " 这种敌人";
                    Unit u = Made(who, f.Value, guns);
                    _show.Ids[f.Key] = u.Id = FirstFoe + _fresh.Count;
                    if (f.Value.Gun != null)
                    {
                        HeldItem gun = null;
                        why = Gun(guns, new PonderSide { Gun = f.Value.Gun, Care = f.Value.Care }, ref gun) ?? why;
                        u.Gun = gun;
                    }
                    if (f.Value.Hp != null) u.Hp = u.MaxHp = f.Value.Hp.Value;
                    if (f.Value.Armor != null) ArmorKit.Wear(u, Armor(f.Value, ref why), _c);
                    _fresh[f.Key] = u;
                    if (!Array.Exists(_def.Steps, s => s.Kind == PonderKind.Show && s.What == f.Key)) Enter(f.Key);
                }
                _show.Start = _b;
                return why;
            }


            private void Enter(string name)
            {
                PonderSide f = _def.Foes[name];
                Unit u = _fresh[name].Clone();
                _b.Units.Add(u);
                if (f.Face != null) u.Facing = FaceDirs[Array.IndexOf(Faces, f.Face)];
                if (f.Turn != null) { u.HasNextFacing = true; u.NextFacing = FaceDirs[Array.IndexOf(Faces, f.Turn)]; }
                if (f.Mood != null) u.Intent = new Intent { Kind = IntentKind.None, Dest = u.Pos };
                if (f.Mood == "hostile")
                {
                    u.Mood = Mood.Hostile;
                    IntentPlan.Make(_b, u, PlanWhen.Round, new HashSet<int>(), f.Card == null ? CardKind.None : (CardKind)Enum.Parse(typeof(CardKind), f.Card));
                }
                else if (f.Mood == "unaware") u.Mood = Mood.Unaware;
                else if (f.Mood == "trade") { u.Mood = Mood.Unaware; u.Attitude = Attitude.Parley; }
                else if (f.Mood == "challenge")
                {
                    u.Mood = Mood.Unaware;
                    u.Attitude = Attitude.Territorial;
                    _b.Notice();
                }
            }


            private string Outfit(PonderSide s, GunBook guns, Loadout lo)
            {
                string why = null;
                if (s.Gun != null)
                {
                    why = Gun(guns, s, ref lo.Left);
                    if (why != null) return why;
                    for (int k = 0; k < s.Spare.Length; k++) if (s.Spare[k] > 0) lo.Ammo[AmmoKeys.Key(lo.Left.Weapon.Caliber, (AmmoKind)k)] = s.Spare[k];
                }
                if (s.Melee != null)
                {
                    HeldItem blade = Blade(s.Melee);
                    if (blade == null) return "没有 " + s.Melee + " 这件近战武器";
                    if (lo.Left == null) lo.Left = blade; else lo.Right = blade;
                }
                if (s.Slot == Abilities.FlashlightId) lo.UtilityLight = true;
                else if (s.Slot != null)
                {
                    UtilityDef slot = Array.Find(UtilityDefs.All, d => d.ItemId == s.Slot);
                    if (slot == null) return "辅助格里放 " + s.Slot + " 没有效果";
                    lo.Passives |= SlotSet.Of(slot);
                }
                if (s.Other != null)
                {
                    HeldItem other = s.Other == "flashlight" ? HeldItem.Flashlight() : Blade(s.Other);
                    if (other == null)
                    {
                        why = Gun(guns, new PonderSide { Gun = s.Other }, ref other);
                        if (why != null) return why;
                    }
                    lo.Right = other;
                }
                lo.Worn = Armor(s, ref why);
                for (int i = 0; i < s.Packs.Count; i++)
                {
                    var item = (string)s.Packs[i]["item"];
                    ModBook mods = ModRegistry.Now;
                    AllyItemDef d = mods.AllyItemOf(item);
                    if (d == null) return item + " 没有用 register_ally_item 登记过";
                    object kj;
                    AllyItems.Give(lo.States, mods, i + 1, d, s.Packs[i], s.Packs[i].TryGetValue("energy", out kj) ? ModRegistry.Whole(kj) ?? 0 : 0);
                }
                if (s.Fed != null || s.Water != null)
                {
                    lo.Needs = Needs.Start(_c);
                    lo.Needs.Fed = s.Fed ?? lo.Needs.Fed;
                    lo.Needs.Water = s.Water ?? lo.Needs.Water;
                }
                lo.Pain = s.Pain ?? 0;
                foreach (KeyValuePair<string, int> kv in s.Items)
                {
                    if (kv.Key == "wire") lo.Wire = true;
                    else if (kv.Key == "crowbar") lo.Crowbar = true;
                    else if (kv.Key == "laser") lo.LaserPen = true;
                    else if (kv.Key == "salts") lo.Items[(int)ItemKind.SmellingSalts] = kv.Value;
                    else if (kv.Key == "junk") lo.Items[(int)ItemKind.Junk] = kv.Value;
                    else if (kv.Key == "casing") lo.Items[(int)ItemKind.Casing] = kv.Value;
                    else lo.Items[(int)(kv.Key == "food" ? ItemKind.Food : kv.Key == "water" ? ItemKind.Water
                        : kv.Key == "flash" ? ItemKind.Flashbang : kv.Key == "smoke" ? ItemKind.Smoke : ItemKind.BasicBandage)] = kv.Value;
                }
                return why;
            }

            private HeldItem Blade(string id)
            {
                MeleeItemDef m = MeleeDefs.Of(id);
                return m == null ? null : HeldItem.Of(Weapons.Melee(m.Id, m.Class, _c));
            }

            private static string Gun(GunBook guns, PonderSide s, ref HeldItem held)
            {
                WeaponSpec w = s.Firepower == null ? guns.Spec(s.Gun, s.Parts) ?? Array.Find(guns.Bare.Guns, x => x.Id == s.Gun) : Fired(guns, s);
                if (w == null) return "没有 " + s.Gun + " 这把枪";
                w = w.Clone();
                if (s.Mode != null)
                {
                    w.Mode = FireModes.NumberOf(s.Mode);
                    if (w.ModeNow != w.Mode) return s.Gun + " 没有 " + s.Mode + " 这一档";
                }
                if (s.Care != null) w.Care = s.Care.Value * 10;
                held = HeldItem.Of(w);
                held.Rounds = s.Ammo;
                if (s.Loaded != null) held.Loaded = s.Loaded.Value;
                return null;
            }


            private static WeaponSpec Fired(GunBook guns, PonderSide s)
            {
                VanillaGun g = guns.Table.BaseOf(s.Gun);
                if (g == null) return null;
                var stats = (int[])g.Base.Clone();
                stats[0] = s.Firepower.Value;
                return GunMods.Spec(new VanillaGun { Id = g.Id, Caliber = g.Caliber, Base = stats, Slots = g.Slots, ClassMark = g.ClassMark, FitsAs = g.FitsAs, Allowed = g.Allowed }, s.Parts, guns.Cfg, guns.Table);
            }


            private string Hold(PonderSide s)
            {
                var lo = new Loadout();
                string why = Outfit(s, _guns, lo);
                if (why != null) return why;
                _b = _b.Clone(_seed);
                Unit you = _b.Find(Battle.HeroId);
                if (s.Gun != null || s.Melee != null || s.Other != null)
                {
                    HeldItem[] hands = { lo.Left, lo.Right };
                    for (int h = 0; h < hands.Length; h++)
                    {
                        you.Hands[h] = hands[h];
                        _b.HandGone(you, h, true);
                    }
                    foreach (KeyValuePair<int, int> kv in lo.Ammo) you.Ammo[kv.Key] = kv.Value;
                }
                if (s.Armor != null) ArmorKit.Wear(you, lo.Worn, _c);
                return null;
            }

            private static Unit Made(MapFoe who, PonderSide f, GunBook guns)
            {
                var map = new string[f.At.Y + 2];
                for (int y = 0; y < map.Length; y++) map[y] = new string('.', f.At.X + 1);
                map[f.At.Y] = new string('.', f.At.X) + who.Ch;
                map[f.At.Y + 1] = "P" + new string('.', f.At.X);
                return SmallRoom.Open(map, new Loadout(), guns, FirstSeed, f.Mood == null).Units.Find(u => !u.IsAlly);
            }

            private ArmorPiece[] Armor(PonderSide s, ref string why)
            {
                if (s.Armor == null) return null;
                ArmorPiece[] kit = Array.ConvertAll(s.Armor, id => ArmorDefs.New(id, _c));
                int none = Array.IndexOf(kit, null);
                if (none >= 0) why = "没有 " + s.Armor[none] + " 这件护甲";
                return Array.FindAll(kit, p => p != null);
            }



            private string Step(PonderBeat beat)
            {
                PonderStep s = beat.Step;
                switch (s.Kind)
                {
                    case PonderKind.Hold: return Hold(s.Side);
                    case PonderKind.Reset: _b = _show.Start.Clone(_seed); return null;
                    case PonderKind.Put:
                        if (!_b.Grid.InBounds(s.Cell.Value)) return "cell 出了房间";
                        _b = _b.Clone(_seed);
                        _b.Grid = _b.Grid.Copy();
                        if (s.What == "alarm") { _b.Alarm = new RoomAlarm { Cell = s.Cell.Value, State = AlarmState.Armed }; return null; }
                        _b.Grid.Set(s.Cell.Value,s.What == "box" ? Terrain.HalfCover : s.What == "wall" ? Terrain.FullCover : Terrain.Floor);
                        return null;
                    case PonderKind.Foe:
                        Unit by = _b.Find(_show.Ids[s.By]);
                        if (by == null) return s.By + " 不在场上";
                        if (by.Gun == null) return s.By + " 手上没有枪";
                        return Run(beat, null, b => b.EnemyShoot(b.Find(by.Id)), s.Want ?? "1", false);
                    case PonderKind.Tag:
                        if (s.What.Length == 0) return null;
                        Unit at = _b.Find(_show.Ids[s.What]);
                        if (at == null) return s.What + " 不在场上";
                        beat.Tag = PonderTag.Of(_b, at);
                        beat.Before = beat.After = _b;
                        return null;
                    case PonderKind.Tiles:
                        beat.Tiles = PonderTiles.Of(_b, s.What);
                        if (beat.Tiles.Count > 0)
                        {
                            Pos from = _b.Find(Battle.HeroId).Pos;
                            beat.Far = beat.Tiles.Max(p => _b.Grid.RangeCells(from, p));
                            beat.Before = beat.After = _b;
                        }
                        return null;
                }
                if (s.Kind == PonderKind.Show || s.Kind == PonderKind.Hide)
                {
                    int id = _show.Ids[s.What];
                    _b = _b.Clone(_seed);
                    _b.Units.RemoveAll(u => u.Id == id);
                    if (s.Kind == PonderKind.Show) { Enter(s.What); _hits.Remove(s.What); }
                    return null;
                }
                return s.Kind == PonderKind.Do ? Do(beat) : null;
            }

            private string Do(PonderBeat beat)
            {
                PonderStep s = beat.Step;
                if (s.What == PonderMoves.Undo)
                    return _b.CanUndoMove ? Run(beat, null, b => b.UndoMove(), null, false, true) : "撤销不了";
                PonderMove move = PonderMoves.Of(s.What);
                if (PonderMoves.Consumes(s.What))
                {

                    _b = _b.Clone(_seed);
                    ItemKind kind = s.What == "eat" ? ItemKind.Food : s.What == "drink" ? ItemKind.Water : s.Item.Dose.Item;
                    _b.Player.Items[(int)kind]++;
                }
                string want = s.Want ?? (s.Repeats ? AllHit : null);
                for (int n = 1; ; n++)
                {
                    if (s.To != null && Target(s) == null) return s.To + " 不在场上";
                    string why;
                    if (s.Repeats)
                        for (int guard = 0; guard < 10; guard++)
                        {
                            BattleAction? fill = Filler(move.Make(_b, s, Target(s)));
                            if (fill == null) break;
                            if ((why = Act(beat, fill.Value, null, true)) != null) return why;
                        }
                    if ((why = Act(beat, move.Make(_b, s, Target(s)), want, false)) != null) return why;
                    if (move.Aimed)
                    {
                        int had;
                        _hits.TryGetValue(s.To, out had);
                        beat.Count = _hits[s.To] = had + 1;
                    }
                    if (s.Until == PonderUntil.Times ? n >= s.Times : s.Until == PonderUntil.Down ? Target(s).Down : beat.Hits.Exists(h => h.Through > 0)) return null;
                    if (Target(s) != null && Target(s).Down) return "第 " + n + " 次他就倒了，后面的做不了";
                    if (n >= MostTimes) return "做了 " + n + " 次还没到";
                }
            }

            private Unit Target(PonderStep s) { return s.To != null ? _b.Find(_show.Ids[s.To]) : null; }


            private BattleAction? Filler(BattleAction next)
            {
                string why;
                if (_b.CanApply(next, out why)) return null;
                BattleAction? ready = SmallRoom.Ready(why, next.Hand);
                if (ready != null) _b.CanApply(ready.Value, out why);
                return why == "ap" ? BattleAction.EndTurn() : ready;
            }


            private string Act(PonderBeat beat, BattleAction a, string want, bool filler)
            {
                string why;
                if (!_b.CanApply(a, out why)) return (beat.Step.What ?? "") + " 做不了：" + why;
                return Run(beat, a, b => b.Apply(a), want, filler);
            }

            private string Run(PonderBeat beat, BattleAction? a, Action<Battle> apply, string want, bool filler, bool undo = false)
            {
                Battle first = null, got = null;
                for (ulong k = 0; k < MostSeeds && got == null; k++)
                {
                    Battle b = _b.Clone(_seed + k);
                    b.RecordEvents = true;
                    if (undo) b.KeepUndo(_b);
                    apply(b);
                    _stray = beat.Step.Need != null && beat.Step.Need.StartsWith("stray:", StringComparison.Ordinal) ? beat.Step.Need.Substring("stray:".Length) : null;
                    _jam = beat.Step.Need == "jam";
                    if (Fits(b.Events, want) && Also(b, beat.Step.Need)) got = b;
                    first = first ?? b;
                }
                if (got == null) ModRegistry.Say(_def.What, "试了 " + MostSeeds + " 次都没有 " + (want ?? "不卡壳、不暴击") + " 这样的一下，用头一次的");
                got = got ?? first;

                foreach (Unit u in got.Units) if (!u.Escaped && !_show.Ids.ContainsValue(u.Id)) _show.Ids["unit:" + u.Id] = u.Id;
                _seed += MostSeeds;
                beat.Acts.Add(new PonderAct { Do = a ?? default(BattleAction), Enemy = a == null && !undo, Undo = undo, Filler = filler, Events = got.Events, After = got });
                if (!filler)
                {
                    beat.Before = _b; beat.After = got;
                    beat.Shots = got.Events.FindAll(PonderHit.IsShot).Count;
                    beat.Hits = PonderHit.All(beat.Before, got.Events);
                }
                _b = got;
                return null;
            }


            private const string AllHit = "+";


            private bool Also(Battle b, string need)
            {
                if (need == null) return true;
                if (need == "jam") return b.Events.Exists(e => e.Type == EventType.Jammed || e.Type == EventType.EnemyJammed);
                if (need == "bleed") return b.Events.Exists(e => e.Type == EventType.BleedStart || e.Type == EventType.DownBleeding);
                string[] part = need.Split(':');
                if (part[0] == "stray") { int id; return _show.Ids.TryGetValue(part[1], out id) && b.Events.Exists(e => e.Type == EventType.StrayHit && e.TargetId == id); }
                string[] at = part[1].Split(',');
                var cell = new Pos(int.Parse(at[0]), int.Parse(at[1]));
                return b.Events.Exists(e => (e.Type == EventType.ShotMiss || e.Type == EventType.EnemyShotMiss) && e.To == cell);
            }


            private bool Fits(List<BattleEvent> events, string want)
            {
                int n = 0;
                foreach (BattleEvent e in events)
                    switch (e.Type)
                    {
                        case EventType.Jammed: if (!_jam) return false; break;
                        case EventType.Misfire: case EventType.Critical: return false;
                        case EventType.StrayHit: if (_stray == null || e.TargetId != _show.Ids[_stray]) return false; break;
                        case EventType.ShotHit: case EventType.MeleeHit: case EventType.EnemyShotHit: if (want != null && At(want, n++) != '1') return false; break;
                        case EventType.ShotMiss: case EventType.MeleeMiss: case EventType.EnemyShotMiss: if (want != null && At(want, n++) != '0') return false; break;
                    }
                return want == null || want == AllHit || n == want.Length || _jam;
            }

            private string _stray;
            private bool _jam;

            private static char At(string want, int n) { return want == AllHit ? '1' : n < want.Length ? want[n] : ' '; }
        }
    }
}
