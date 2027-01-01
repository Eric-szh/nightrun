using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;






    internal abstract partial class UnitCalls
    {
        private const int MostDamage = 9999, MostShots = 60, MostReach = 60, MostRounds = 99;


        protected virtual bool MayWalk { get { return false; } }


        protected virtual bool Before(ActionType kind) { return true; }

        private void FillStrikes(Row ctx)
        {
            ctx["strike"] = Does(Strike);
            ctx["strike_line"] = Does(StrikeLine);
            ctx["strike_blast"] = Does(StrikeBlast);
            ctx["drop_item"] = Does(DropItem);
            ctx["shift"] = Does(Shift);
            Fill(ctx, "retarget", Retarget);
            ctx["play"] = Act(Play);
            ctx["next_to"] = Act(NextTo);
            ctx["line"] = Act(a => LineCells(B, Doer, ChosenStep, Say, a));
            ctx["blast"] = Act(a => BlastCells(B, a));
        }





        private Row Play(Row a)
        {
            object v;
            string key = a.TryGetValue("sound", out v) ? v as string : null, motion = a.TryGetValue("motion", out v) ? v as string : null;
            if (string.IsNullOrEmpty(key) && string.IsNullOrEmpty(motion)) Say("play 要写 sound（声音的名字）或 motion（动作的名字），没放");
            Unit by = !a.ContainsKey("by") ? Doer : motion != null ? Person(a["by"]) : Striker(a);
            if (by != null && (by.Down || by.Escaped)) motion = null;
            return Ok(Voice(by, key, motion));
        }


        private void Shout(Row a, Unit by)
        {
            object v;
            if (!a.TryGetValue("say", out v) || v == null || Shut("strike 的 say")) return;
            AllyText t = AllyFields.Line(v);
            if (t == null) Say("say 要字表键，或 [字表键, 数…]，没飘"); else if (!B.Rehearsing) B.EmitSaid(by, new HurtNote(Source, t, null));
        }

        private bool Voice(Unit who, string key, string motion = null)
        {
            if (who == null || string.IsNullOrEmpty(key) && string.IsNullOrEmpty(motion)) return false;
            if (!B.Rehearsing) B.EmitSaid(who, new HurtNote(Source, null, key, motion: motion));
            return true;
        }


        private void Tag(HurtNote note, string item = null)
        {
            if (!B.RecordEvents) return;
            BattleEvent e = B.Events[B.Events.Count - 1];
            e.Note = note;
            e.Item = item;
            B.Events[B.Events.Count - 1] = e;
        }

        private static Row No(string why) { return Deals.No(why); }


        protected virtual Unit Dying { get { return null; } }


        private Unit Striker(Row a)
        {
            object v;
            Unit u = a.TryGetValue("by", out v) ? Person(v) : Doer;
            return u != null && u.IsAlly && (!u.Down && !u.Escaped || u == Dying) ? u : null;
        }

        private static bool Yes(Row a, string key) { object v; return a.TryGetValue(key, out v) && v is bool && (bool)v; }









        private Row Strike(Row a)
        {
            Unit by = Striker(a), t = Target(a);
            if (B.IsOver) return No("over");
            if (by == null) return No("by");
            IActionHost host = B;
            List<Unit> up = host.StandCaptives();
            try
            {
                if (t == null || t.IsAlly || t.Down || t.Escaped) return No("target");
                return Yes(a, "melee") ? Swing(a, by, t) : Shoot(a, by, t);
            }
            finally { host.SeatCaptives(up); }
        }

        private Row Shoot(Row a, Unit by, Unit t)
        {
            HeldItem g = Gun(a);
            if (g == null) return No("gun");
            if (!B.CanShoot(by, g.Weapon, by.Pos, t.Pos)) return No("sight");
            if (!Before(ActionType.Shoot)) return No("guard");
            if (t.Down) return No("target");
            Shout(a, by);
            return Land(AttackSpecs.AllyShot(B, by, t, g, g.Loaded), t);
        }

        private Row Swing(Row a, Unit by, Unit t)
        {
            bool blade = Yes(a, "blade");
            WeaponSpec w = Weapons.Melee("", blade ? WeaponClass.Blade : WeaponClass.Blunt, B.Cfg);
            w.Damage = Clamp(Num(a, "damage", 0), 0, MostDamage);
            w.BleedPct = Clamp(Num(a, "bleed", 0), 0, 100);
            w.Reach = Clamp(Num(a, "reach", 1), 1, 2);
            if (!B.MeleeReaches(by, w, t.Pos)) return No("reach");
            if (!Before(ActionType.Melee)) return No("guard");
            Shout(a, by);
            return Land(AttackSpecs.AllySwing(B, by, t, w, Clamp(Num(a, "hit", B.Cfg.MeleeHit), 0, 1000)), t);
        }


        private HeldItem Gun(Row a)
        {
            object v;
            var ammo = AmmoKind.Standard;
            if (a.TryGetValue("ammo", out v) && v != null)
            {
                ammo = (AmmoKind)Array.IndexOf(ModStats.RoundNames, v as string);
                if (ammo < AmmoKind.Standard || ammo == AmmoKind.Airburst) { Say("strike 的 ammo 只收 standard、piercing、non_lethal，没打"); return null; }
            }
            var cls = a.TryGetValue("gun_class", out v) ? v as string : null;

            WeaponSpec w = Weapons.Gun("", Clamp(Num(a, "caliber", 10), 1, 9999), 65, 50, 46, 100, 60, B.Cfg, 0, 0, 0, new GunTraits { ClassMark = cls ?? "smg" }, B.Guns.Table);
            if (w.Shotgun || w.Grenade) { Say("strike 打的是一发发子弹，不收霰弹枪、榴弹的口径和类别，没打"); return null; }
            int shots = Clamp(Num(a, "shots", 1), 1, MostShots);
            w.Damage = Clamp(Num(a, "damage", w.Damage), 0, MostDamage);
            w.HitPct = Clamp(Num(a, "hit", w.HitPct), 0, 1000);
            w.RangeMax = Clamp(Num(a, "range", w.RangeMax), 1, MostReach);
            w.Noise = Clamp(Num(a, "noise", w.Noise), 0, 1000);
            w.RecoilWater = w.RecoilWater * Clamp(Num(a, "recoil", 100), 0, 1000) / 100;
            w.BleedPct = Clamp(Num(a, "bleed", 0), 0, 100);
            w.SuppressSet = Yes(a, "suppress") ? 1 : 2;
            w.ThroughCover = Yes(a, "through");
            w.JamPermille = 0;
            w.ShotsPerAction = w.Magazine = shots;
            HeldItem g = HeldItem.Of(w);
            g.Loaded = shots;
            g.Rounds = ammo;
            return g;
        }

        private Row Land(AttackSpec s, Unit t)
        {
            int before = t.Hp;
            bool hit = B.ResolveAttack(s).MainLanded, down = t.Down;
            int lost = Math.Max(0, before - Math.Max(0, t.Hp));
            if (B.Rehearsing) Guess(t, out hit, out lost, out down);
            return new Row(4) { { "ok", true }, { "hit", hit }, { "lost", lost }, { "down", down } };
        }


        private void Guess(Unit t, out bool hit, out int lost, out bool down)
        {
            List<RehearsedAttack> all = B.Rehearsal.Attacks;
            double miss = 1;
            lost = 0;
            foreach (HitForecast f in all[all.Count - 1].Hits)
            {
                if (f.OnId != t.Id) continue;
                miss *= 1 - f.Odds;
                if (f.Odds >= 0.5) lost += f.InRow;
            }
            hit = miss <= 0.5;
            down = hit && B.Rehearsal.Ghosts.Of(t).Hp <= 0 && B.CanGoDown(t);
            if (miss > 0 && miss < 1) B.NoteChance();
        }










        private Row StrikeLine(Row a)
        {
            Unit by = Striker(a);
            if (B.IsOver) return No("over");
            if (by == null) return No("by");
            Pos d;
            if (!Way8(a, ChosenStep, out d)) { Say("strike_line 的 dir 要写 " + string.Join("、", LineWay.Names) + "，没打"); return No("dir"); }
            Pos? start;
            if (!LineStart(B, a, out start)) { Say("strike_line 的 start 要写房间里的一格 { x, y }，没打"); return No("cell"); }
            if (!Before(ActionType.Shoot)) return No("guard");
            IActionHost host = B;
            List<Unit> up = host.StandCaptives();
            try
            {
                Pos? stopper;
                List<Pos> line = Line(B, by.Pos, d, a, start, out stopper);
                Pos from = start ?? by.Pos;
                object v;
                string spare = a.TryGetValue("spare", out v) ? v as string : null;
                if (v != null && spare != "hero" && spare != "ours") Say("strike_line 的 spare 只收 hero、ours，当没写");
                var on = new List<Unit>();
                foreach (Pos c in line)
                    foreach (Unit t in B.Units)
                        if (t.Pos == c && (t != by || start != null) && !t.Down && !t.Escaped && !(t.IsAlly && (spare == "ours" || spare == "hero" && B.IsYou(t)))) on.Add(t);
                int dmg = Clamp(Num(a, "damage", 0), 0, MostDamage), wear = Clamp(Num(a, "wear", 0), 0, MostDamage), pct = 100 + Clamp(Num(a, "more", 0), 0, 1000) * Math.Max(0, on.Count - 1);
                Shout(a, by);
                Pos end = line.Count > 0 ? line[line.Count - 1] : from;
                if (start == null) by.Facing = DirUtil.Toward(by.Pos, by.Pos + d, by.Facing);
                if (a.TryGetValue("sound", out v) && v != null && !Voice(by, v as string)) Say("strike_line 的 sound 要写声音的名字，没放");
                B.Emit(EventType.AllyBeam, by.Id, -1, on.Count, from, end);
                if (a.TryGetValue("look", out v) && v is string) Tag(new HurtNote(Source, null, null, (string)v));
                B._burstDepth++;
                try
                {
                    foreach (Unit t in on)
                    {
                        if (B.IsOver) break;
                        if (t.Down) continue;
                        if (!t.IsAlly && t.Mood != Mood.Unaware) B.HitAware = true;
                        B.ResolveAttack(AttackSpecs.AllyBeam(B, by, t, from, dmg, pct, wear));
                    }
                }
                finally { B._burstDepth--; }
                B.AnnounceClear();

                B.CoverBlow(by, () =>
                {
                    int pct = B.CoverPct(AmmoKind.Standard);
                    var worn = new HashSet<Pos>();
                    if (Yes(a, "over")) foreach (Pos c in line) if (worn.Add(PoolsState.Span(B, c)[0])) B.CoverPinned(c, dmg, pct, from);
                    if (stopper != null) B.CoverPinned(stopper.Value, dmg, pct, from);
                });
                return new Row(3) { { "ok", true }, { "hit", on.Count }, { "cells", line.ConvertAll(Cell).ToArray() } };
            }
            finally { host.SeatCaptives(up); }
        }






        internal static List<Pos> Line(Battle b, Pos from, Pos d, Row a, Pos? start) { Pos? stopper; return Line(b, from, d, a, start, out stopper); }


        private static List<Pos> Line(Battle b, Pos from, Pos d, Row a, Pos? start, out Pos? stopper)
        {
            stopper = null;
            int n = Clamp(Num(a, "range", 8), 1, MostReach);
            var head = new List<Pos>();
            if (start != null)
            {
                from = start.Value;
                head.Add(from);
                n--;
            }
            if (Yes(a, "over"))
            {
                for (int i = 1; i <= n; i++)
                {
                    var c = new Pos(from.X + d.X * i, from.Y + d.Y * i);
                    if (!b.Grid.InBounds(c)) break;
                    head.Add(c);
                }
                return head;
            }
            bool through = Yes(a, "through");
            bool wall;
            List<Pos> l = b.Grid.BulletPath(from, new Pos(from.X + d.X * n, from.Y + d.Y * n), 0, c => b.ClosedDoorAt(c) || !through && b.Grid.Get(c) == Terrain.HalfCover, out wall);
            if (wall) { stopper = l[l.Count - 1]; l.RemoveAt(l.Count - 1); }
            head.AddRange(l);
            return head;
        }






        internal static Row LineCells(Battle b, Unit u, Pos? step, Action<string> say, Row a)
        {
            Pos d;
            object v;
            bool all = a.TryGetValue("dir", out v) && v as string == "all", ok = Way8(a, step, out d) || all;
            if (!ok) say("line 的 dir 要写 all 或 " + string.Join("、", LineWay.Names));
            Pos from = u != null ? u.Pos : default(Pos);
            if (a.TryGetValue("from", out v))
            {
                Pos c;
                if (RoomCell(b, v, out c)) from = c;
                else { ok = false; say("line 的 from 要写房间里的一格 { x, y }"); }
            }
            Pos? start;
            if (!LineStart(b, a, out start)) { ok = false; say("line 的 start 要写房间里的一格 { x, y }"); }
            if (u == null && start == null && v == null) { ok = false; say("这个时机没有人，line 要写 from 或 start"); }
            var l = new List<Pos>();
            if (ok) foreach (Pos way in all ? LineWay.Vec : new[] { d }) l.AddRange(Line(b, from, way, a, start));
            return new Row(2) { { "ok", ok }, { "cells", l.ConvertAll(Cell).ToArray() } };
        }


        internal static bool RoomCell(Battle b, object v, out Pos c)
        {
            c = default(Pos);
            Row at = ModRegistry.Table(v);
            object x, y;
            int? cx = at != null && at.TryGetValue("x", out x) ? ModRegistry.Whole(x) : null, cy = at != null && at.TryGetValue("y", out y) ? ModRegistry.Whole(y) : null;
            if (cx == null || cy == null) return false;
            c = new Pos(cx.Value, cy.Value);
            return b.Grid.InBounds(c);
        }


        internal static bool LineStart(Battle b, Row a, out Pos? start)
        {
            start = null;
            object v;
            Pos c;
            if (!a.TryGetValue("start", out v) || v == null) return true;
            if (!RoomCell(b, v, out c)) return false;
            start = c;
            return true;
        }


        internal static bool Way8(Row a, Pos? chosen, out Pos d)
        {
            object v;
            bool said = a.TryGetValue("dir", out v);
            int i = said ? Array.IndexOf(LineWay.Names, v as string) : -1;
            d = i >= 0 ? LineWay.Vec[i] : chosen ?? default(Pos);
            return i >= 0 || !said && chosen != null;
        }


        private bool Way(Row a, out Pos d)
        {
            return Way8(a, Chosen != null ? DirUtil.ToVec(Chosen.Value) : (Pos?)null, out d) && (d.X == 0 || d.Y == 0);
        }


        protected virtual Dir? Chosen { get { return null; } }

        protected virtual Pos? ChosenStep { get { return null; } }



        internal const int RoomNoise = 4;
        private const int MostRadius = 2;






        private Row StrikeBlast(Row a)
        {
            Unit by = Striker(a);
            if (B.IsOver) return No("over");
            if (by == null) return No("by");
            Pos c;
            if (!At(a, out c) || !Blastable(B, c)) return No("cell");
            if (!Before(ActionType.Shoot)) return No("guard");
            int damage = Clamp(Num(a, "damage", 0), 0, MostDamage), radius = BlastRadius(a), noise = Clamp(Num(a, "noise", RoomNoise), 0, RoomNoise);
            object v;
            string spare = a.TryGetValue("spare", out v) ? v as string : null;
            if (v != null && spare != "hero" && spare != "ours") Say("strike_blast 的 spare 只收 hero、ours，当没写");
            string sound = a.TryGetValue("sound", out v) ? v as string : null;
            if (v != null && string.IsNullOrEmpty(sound)) Say("strike_blast 的 sound 要写声音的名字，放长夜的爆炸声");
            List<Pos> cells = B.ThrownBlastCells(c, radius);
            Pos from = by.Pos;
            if (c != from) by.Facing = DirUtil.Toward(from, c, by.Facing);
            int hit = B.Blast(by, from, c, damage, radius, noise, spare, string.IsNullOrEmpty(sound) ? null : new HurtNote(Source, null, sound));
            return new Row(3) { { "ok", true }, { "hit", hit }, { "cells", cells.ConvertAll(Cell).ToArray() } };
        }


        internal static bool Blastable(Battle b, Pos c) { return b.GrenadeAimable(c); }





        internal static Row BlastCells(Battle b, Row a)
        {
            object v;
            Pos c;
            bool ok = RoomCell(b, a.TryGetValue("cell", out v) ? v : a, out c) && Blastable(b, c);
            List<Pos> l = ok ? b.ThrownBlastCells(c, BlastRadius(a)) : new List<Pos>();
            return new Row(2) { { "ok", ok }, { "cells", l.ConvertAll(Cell).ToArray() } };
        }

        internal static int BlastRadius(Row a) { return Clamp(Num(a, "radius", 1), 0, MostRadius); }








        private Row DropItem(Row a)
        {
            if (B.IsOver) return No("over");
            object v;
            string item = a.TryGetValue("item", out v) ? v as string : null;
            if (string.IsNullOrEmpty(item)) { Say("drop_item 的 item 要写物品 id，没投"); return No("item"); }
            Unit who = Doer;
            Pos c = who != null ? who.Pos : B.Hero.Pos;
            if ((a.ContainsKey("cell") || a.ContainsKey("x") || a.ContainsKey("y")) && !At(a, out c)) return No("cell");
            int count = Clamp(Num(a, "count", 1), 1, Deals.MostGive);
            Drop(new GiveAsk(Source, item, count, null, true), c, a.TryGetValue("sound", out v) ? v as string : null);
            return Ok(true);
        }




        private Row NextTo(Row a)
        {
            Unit by = Striker(a), t = Target(a);
            Pos from;
            if (!At(a, out from))
            {
                if (by == null) return No("by");
                from = by.Pos;
            }
            return t == null ? No("target") : Ok(B.Grid.Adjacent(from, t.Pos));
        }








        private Row Shift(Row a)
        {
            object v;
            string how = a.TryGetValue("how", out v) ? v as string : null;
            if (how != "push" && how != "pull" && how != "walk" && how != "blink") { Say("shift 的 how 只收 push、pull、walk、blink，没挪"); return No("how"); }
            Unit by = Striker(a), t = Target(a);
            if (B.IsOver) return No("over");
            if (by == null) return No("by");
            IActionHost host = B;
            List<Unit> up = how == "push" || how == "pull" ? host.StandCaptives() : new List<Unit>();
            try { return t == null || t.Down || t.Escaped ? No("target") : Shift(a, how, by, t); }
            finally { host.SeatCaptives(up); }
        }

        private Row Shift(Row a, string how, Unit by, Unit t)
        {
            if (how == "walk" && !MayWalk) { Say("只有按钮的函数能叫人走过去，没挪"); return No("how"); }
            if (B.Running.Stepping.Contains(t.Id)) { Say("走到一半的人挪不了，没挪"); return No("walking"); }
            return how == "walk" ? Walk(a, t) : how == "blink" ? Blink(a, by, t) : Shove(a, by, t, how == "pull");
        }

        private Row Shove(Row a, Unit by, Unit t, bool pull)
        {
            var d = new Pos(t.Pos.X - by.Pos.X, t.Pos.Y - by.Pos.Y);
            if (t == by) return No("target");
            Pos w;
            if (!pull && a.ContainsKey("dir") && !Way(a, out w)) { Say("shift 的 dir 要写 up、down、left 或 right，没挪"); return No("dir"); }
            if (!pull && a.ContainsKey("dir") && Way(a, out w)) d = w;
            ShiftAnswer s = B.AskShift(t, d, Clamp(Num(a, "cells", 1), 1, MostReach), pull, Yes(a, "heavy"));
            if (s.Offline) return No("line");
            Moved(by, t, s.To, s.Cells);
            string stop = s.Stop == ShiftStop.None || pull && s.Bumped == by ? "" : ModStats.Snake(s.Stop.ToString());
            return Shifted(t, s.Cells > 0 || !t.IsAlly, s.Cells, stop, stop != "" && s.Bumped != null ? s.Bumped.Id : -1);
        }

        private Row Blink(Row a, Unit by, Unit t)
        {
            Pos to;
            if (!At(a, out to) || !AllyRules.CanPlace(B, to)) return No("cell");
            int cells = B.Grid.Distance(t.Pos, to);
            Moved(by, t, to, cells);
            return Shifted(t, true, cells, "", -1);
        }


        private void Moved(Unit by, Unit t, Pos to, int cells)
        {
            if (cells > 0)
            {
                Note("shift", t, cells);
                B.Displace(t, to, EventType.Shifted, t.Id, by.Id, cells);
                B.ReleaseGrips();
            }
            if (!t.IsAlly) B.Provoke(t, by);
        }


        private Row Walk(Row a, Unit t)
        {
            Pos to;
            int most = Clamp(Num(a, "cells", MostReach), 1, MostReach), steps;
            if (t != Doer) { Say("shift 的 walk 只能叫按按钮的人自己走，没挪"); return No("target"); }
            if (B.IsHeld(t)) return No("held");
            List<Pos> path = At(a, out to) ? B.PathFrom(t, to, most, out steps) : null;
            if (path == null) return No("cell");
            if (!Before(ActionType.Move)) return No("guard");
            path = B.PathFrom(t, to, most, out steps);
            Pos from = t.Pos;
            if (path == null || !((IActionHost)B).WalkTo(t, to, most, Num(a, "skip", -1))) return No("cell");
            int cells = t.Pos == from ? 0 : path.IndexOf(t.Pos) + 1;
            Note("shift", t, cells);
            return Shifted(t, true, cells, t.Pos == to ? "" : "cut", -1);
        }

        private static Row Shifted(Unit t, bool ok, int cells, string stop, int bumped)
        {
            var r = new Row(6) { { "ok", ok }, { "cells", cells }, { "stop", stop }, { "bumped", bumped }, { "cell", Cell(t.Pos) } };
            if (!ok) r["why"] = "blocked";
            return r;
        }








        private Row Retarget(Row a)
        {
            object v;
            Unit u = Target(a), at = a.TryGetValue("at", out v) ? Person(v) : Doer;
            if (B.IsOver || u == null || u == Doer) return Ok(false);
            string why = a.TryGetValue("why", out v) ? v as string : null;
            bool already;
            if (!FoeTargets.Call(B, u, at, Clamp(Num(a, "rounds", 1), 1, MostRounds), Source, why, out already))
            {
                Row no = Ok(false);
                if (already) no["already"] = true;
                return no;
            }
            Note("retarget", u, at.Id);
            return Ok(true);
        }
    }
}
