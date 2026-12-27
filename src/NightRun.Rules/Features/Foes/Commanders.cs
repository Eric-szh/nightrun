using System;
using System.Collections;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRun.Rules
{

    internal sealed class Commander
    {
        internal readonly string Source, Name;
        internal string What { get { return Source + " 的 " + Name; } }

        internal string[] Foes;

        internal string[] Sites;
        internal bool BossOnly;
        internal readonly Func<Row, object> Act;

        private Commander(string source, string name, Func<Row, object> act) { Source = source; Name = name; Act = act; }

        internal static Commander Make(string source, string name, Row options, Func<Row, object> act)
        {
            string what = source + " 的 " + name;
            if (act == null) { ModRegistry.Say(what, "没给函数，不收"); return null; }
            var c = new Commander(source, name, act);
            foreach (KeyValuePair<string, object> kv in options ?? new Row())
                switch (kv.Key)
                {
                    case "foes":
                        c.Foes = ReadFoes(what, kv.Value);
                        break;
                    case "sites": c.Sites = Names(kv.Value).ToArray(); break;
                    case "boss_only":
                        if (kv.Value is bool) c.BossOnly = (bool)kv.Value; else ModRegistry.Say(what, "boss_only 要 true 或 false，不看它");
                        break;
                    default: ModRegistry.Say(what, "没有 " + kv.Key + " 这一项，不看它"); break;
                }
            if (c.Foes == null || c.Foes.Length == 0) { ModRegistry.Say(what, "foes 必填：管哪几种敌人，不收"); return null; }
            if (c.Sites != null && c.Sites.Length == 0) { ModRegistry.Say(what, "sites 写了却是空的，不收"); return null; }
            return c;
        }


        internal static string[] ReadFoes(string what, object v)
        {
            var foes = new List<string>();
            foreach (string f in Names(v))
            {
                string called = MapFoes.CalledOf(f);
                if (called == null) ModRegistry.Say(what, "没有 " + f + " 这种敌人，丢掉（别的模组的敌人写整个 id，比如 yourmod.zombie）");
                else if (!foes.Contains(called)) foes.Add(called);
            }
            return foes.ToArray();
        }

        internal static List<string> Names(object v)
        {
            var l = new List<string>();
            var one = v as string;
            if (one != null) l.Add(one);
            else if (v is IEnumerable) foreach (object x in (IEnumerable)v) if (x is string && !l.Contains((string)x)) l.Add((string)x);
            return l;
        }


        internal bool Here(Battle b, string site) { return (Sites == null || Array.IndexOf(Sites, site) >= 0) && (!BossOnly || b.Boss); }
    }


    public sealed class CommandState : RoomState
    {
        internal string Site { get; private set; }

        internal bool MayWait { get; private set; }

        internal bool Waiting { get; private set; }

        public CommandState() { }
        internal CommandState(string site, bool mayWait) { Site = site; MayWait = mayWait; }

        internal static CommandState Open(StateBag bag, string site, bool mayWait)
        {
            CommandState was = bag.Get<CommandState>();
            var s = new CommandState(site, mayWait || was != null && was.MayWait);
            bag.Put(s);
            return s;
        }

        internal void Hold() { Waiting = true; }
        internal void Go() { Waiting = false; }

        public override string Id { get { return "command"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return string.IsNullOrEmpty(Site) && !MayWait && !Waiting; } }
        public override BattleState Copy() { return new CommandState(Site, MayWait) { Waiting = Waiting }; }
        public override void Visit(RecVisitor v)
        {
            Site = v.S("Site", Site);
            MayWait = v.B("MayWait", MayWait);
            Waiting = v.B("Waiting", Waiting);
        }
    }





    internal static class Commanders
    {

        internal static void Start(Battle b, string site)
        {
            if (b.Guns.Mods.Commanders.Length == 0 && !b.Guns.Mods.HasMinds) return;
            if (CommandState.Open(b.States, site ?? "", false).MayWait) Unknown(b);
        }


        private static void Unknown(Battle b)
        {
            foreach (Commander c in b.Guns.Mods.Commanders)
            {
                foreach (string f in c.Foes) if (f.IndexOf('.') >= 0 && ModFoes.Of(f) == null) Say(b, c.What + "：没有 " + f + " 这种敌人，管不到");
                foreach (string s in c.Sites ?? new string[0]) if (Sites.ById(s) == null) Say(b, c.What + "：没有 " + s + " 这个地点，管不到");
            }
        }


        internal const string StepId = "command";


        private static Commander For(Battle b, Unit u)
        {
            string called = MapFoes.CalledOf(u);
            if (called == null) return null;
            CommandState at = b.States.Get<CommandState>();
            string site = at != null ? at.Site : null, maker = u.Def.Theirs != null ? u.Def.Theirs.Source : null;
            Commander best = null;
            int bestRank = -1;
            foreach (Commander c in b.Guns.Mods.Commanders)
            {
                if (Array.IndexOf(c.Foes, called) < 0 || !c.Here(b, site)) continue;
                int rank = c.Source == maker ? 2 : c.Sites != null ? 1 : 0;
                Commander lost = rank > bestRank ? best : c;
                if (rank > bestRank) { best = c; bestRank = rank; }
                if (lost != null) Say(b, called + "在这里归 " + best.What + " 指挥，" + lost.What + " 的不算");
            }
            return best;
        }


        internal static bool Ask(Battle b)
        {
            Commander[] all = b.Guns.Mods.Commanders;
            if (all.Length == 0) return false;
            if (b.IsCopy) return false;
            var mine = new Dictionary<Commander, HashSet<int>>();
            var who = new HashSet<int>();
            foreach (Unit u in b.Units)
            {
                Commander c = u.IsAlly || u.Down ? null : For(b, u);
                if (c == null || b.Guns.IsOff(c)) continue;
                if (!mine.ContainsKey(c)) mine[c] = new HashSet<int>();
                mine[c].Add(u.Id);
                who.Add(u.Id);
            }
            if (who.Count == 0) return false;
            FoeReply.TellLate();
            FoeChoices can = FoeChoices.Read(b, who);
            CommandState at = b.States.Get<CommandState>();
            var late = new List<FoeReply>();
            foreach (Commander c in all)
            {
                HashSet<int> ids;
                if (!mine.TryGetValue(c, out ids)) continue;
                ids.IntersectWith(can.Of.Keys);
                if (ids.Count == 0) continue;
                object back;
                var asked = new FoeReply(c, ids);
                Row facts = FoeFacts.Of(b, c, ids, can);
                facts["later"] = new Func<int, Action<object>>(asked.Later);
                AuthorCalls.Enter();
                try { back = FoeReply.Copy(c.Act(facts), 0); }
                catch (Exception e) { asked.Close(); b.Guns.Failed(c, c.What, e); continue; }
                finally { asked.Shut(); AuthorCalls.Leave(); }
                if (back == null && asked.Wants && !asked.Answered && at != null && at.MayWait) { late.Add(asked); continue; }
                if (asked.Wants) { object told; if (asked.Take(out told) && back == null) back = told; }
                foreach (FoeOrder o in Read(b, c, ids, back)) OrderState.Give(b, b.Find(o.Who), o);
            }
            if (late.Count == 0) return false;
            b.Running.Waits = late;
            at.Hold();
            return true;
        }







        internal static List<FoeOrder> Read(Battle b, Commander c, HashSet<int> ids, object back)
        {
            var l = new List<FoeOrder>();
            if (back == null) return l;
            var one = back as Row;
            var many = one != null ? new object[] { one } : back as IEnumerable;
            if (many == null || back is string) { Say(b, c.What + "：交回来的要是指令的数组，" + back.GetType().Name + " 不认"); return l; }
            foreach (object x in many)
            {
                var d = x as Row;
                if (d == null) { Say(b, c.What + "：有一条指令不是 Dictionary<string, object>，丢掉"); continue; }
                FoeOrder o = ReadOne(b, c, ids, d);
                if (o == null) continue;
                if (l.Exists(y => y.Who == o.Who)) { Say(b, c.What + "：同一个人给了两条，只认头一条"); continue; }
                l.Add(o);
            }
            return l;
        }

        private static FoeOrder ReadOne(Battle b, Commander c, HashSet<int> ids, Row d)
        {
            var o = new FoeOrder { Who = -1 };
            foreach (KeyValuePair<string, object> kv in d)
                switch (kv.Key)
                {
                    case "who": o.Who = ModRegistry.Whole(kv.Value) ?? -1; break;
                    case "card":
                        var card = kv.Value as string;
                        if (kv.Value == null || card == "") break;
                        if (card == FoeOrder.Dash) o.Kind = FoeOrder.What.Dash;
                        else if (card == FoeOrder.Devour) o.Kind = FoeOrder.What.Devour;
                        else o.Card = card == null ? CardKind.None : FoeCards.KindOf(card);
                        if (o.Plain) { Say(b, c.What + "：没有 " + (card ?? kv.Value.GetType().Name) + " 这张牌，这一条丢掉"); return null; }
                        break;
                    case "cells":
                        if (!Cells(b, kv.Value, out o.Cells)) { Say(b, c.What + "：cells 要一组带 x、y 的格，写错的格丢掉"); }
                        break;
                    case "hold":
                        if (kv.Value is bool) o.Hold = (bool)kv.Value; else Say(b, c.What + "：hold 要 true 或 false，不看它");
                        break;
                    case "target":
                        if (!ModRegistry.TrialOpen(c.Source)) { Say(b, c.What + "：指令里的 target 还在试用，这一版没开放，不看它"); break; }
                        Unit at = b.Find(ModRegistry.Whole(kv.Value) ?? -1);
                        if (at != null && at.IsAlly && !at.Down) o.Target = at.Id; else Say(b, c.What + "：target 要写站着的我方的编号，不看它");
                        break;
                    default: Say(b, c.What + "：指令里没有 " + kv.Key + " 这一项，不看它"); break;
                }
            if (ids.Contains(o.Who)) return o;
            Say(b, c.What + "：who 要写 foes 里给的编号，这一条丢掉");
            return null;
        }


        private static bool Cells(Battle b, object v, out int[] cells)
        {
            var l = new List<int>();
            bool ok = true;
            var one = v as Row;
            var many = one != null ? new object[] { one } : v as IEnumerable;
            if (many != null && !(v is string))
                foreach (object x in many)
                {
                    var d = x as Row;
                    object a, e, t = null;
                    int? px = d != null && d.TryGetValue("x", out a) ? ModRegistry.Whole(a) : null, py = d != null && d.TryGetValue("y", out e) ? ModRegistry.Whole(e) : null;
                    if (px == null || py == null || !b.Grid.InBounds(new Pos(px.Value, py.Value))) { ok = false; continue; }
                    d.TryGetValue("target", out t);
                    l.Add(px.Value); l.Add(py.Value); l.Add(ModRegistry.Whole(t) ?? -1);
                }
            else ok = v == null;
            cells = l.ToArray();
            return ok;
        }




        internal static void Tell(Battle b, Unit u, string card, string why)
        {
            if (b.IsCopy) return;
            Commander c = For(b, u);
            if (c == null) return;
            string called = MapFoes.CalledOf(u);
            Say(b, c.What + "：" + called + (card == "" ? " 的指令" : " 选的 " + card) + " " + why + "，照长夜的打", "（" + u.Id + " 号，第 " + b.Round + " 回合）");
        }


        internal static void Say(Battle b, string line, string tail = "")
        {
            HashSet<string> said = b.Running.CommandSaid ?? (b.Running.CommandSaid = new HashSet<string>(StringComparer.Ordinal));
            if (said.Add(line)) GunRegistry.Say("[指挥] " + line + tail);
        }
    }





    internal static class FoeFacts
    {
        internal static Row Of(Battle b, Commander c, HashSet<int> ids, FoeChoices can)
        {
            var foes = new List<Row>();
            foreach (Unit u in b.Units)
            {
                if (!ids.Contains(u.Id)) continue;
                var foe = new Row { { "id", u.Id }, { "foe", MapFoes.CalledOf(u) }, { "x", u.Pos.X }, { "y", u.Pos.Y }, { "cards", can.Of[u.Id].ToArray() } };
                if (ModRegistry.TrialOpen(c.Source)) foe["target"] = b.TargetFor(u).Id;
                foes.Add(foe);
            }
            Row r = Room(b, c.Source);
            r["foes"] = foes.ToArray();
            return r;
        }


        internal static Row Room(Battle b, string source)
        {
            CommandState at = b.States.Get<CommandState>();
            return new Row
            {
                { "round", b.Round }, { "site", at != null ? at.Site : "" }, { "boss", b.Boss }, { "difficulty", ModStats.Snake(b.Difficulty.ToString()) },
                { "units", b.Units.ConvertAll(u => Person(b, source, u)).ToArray() }, { "map", Map(b) },
                { "smoke", Smoke(b) }, { "pools", PoolsState.All(b).FindAll(p => p.Kind.Form == GroundForm.Patch).ConvertAll(p => AuthorCalls.Cell(p.Pos)).ToArray() }, { "foe_traps", b.FoeTraps.ConvertAll(t => AuthorCalls.Cell(t.Pos)).ToArray() },
                { "ground", b.ListGround(source)["things"] },
            };
        }

        internal static Row Person(Battle b, string source, Unit u)
        {
            Row d = ModFacts.Person(b.Guns.Mods, source, u);
            d["foe"] = MapFoes.CalledOf(u) ?? "";
            d["hostile"] = !u.IsAlly && u.Mood == Mood.Hostile;
            d["facing"] = ModStats.Snake(u.Facing.ToString());
            var held = new List<string>();
            foreach (HeldItem h in u.IsAlly ? u.Hands ?? new HeldItem[0] : new[] { u.Gun, u.Gun2 }) if (h != null && h.Weapon != null) held.Add(h.Weapon.Id ?? "");
            if (!u.IsAlly && u.Gun == null && u.MeleeId != null) held.Add(u.MeleeId);
            d["holds"] = held.ToArray();
            var sees = new List<int>();
            if (!u.Down) foreach (Unit o in b.Units) if (o != u && !o.Down && b.CanSee(u.Pos, o.Pos)) sees.Add(o.Id);
            d["sees"] = sees.ToArray();
            return d;
        }


        private static string[] Map(Battle b)
        {
            var rows = new string[b.Grid.H];
            var line = new char[b.Grid.W];
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < line.Length; x++)
                {
                    var p = new Pos(x, y);
                    Terrain t = b.Grid.Get(p);
                    line[x] = b.ClosedDoorAt(p) ? 'D' : b.AlarmBlocks(p) ? 'A' : t == Terrain.Floor ? '.' : t == Terrain.HalfCover ? 'h' : t == Terrain.FullCover ? '#' : ' ';
                }
                rows[y] = new string(line);
            }
            return rows;
        }

        private static Row[] Smoke(Battle b)
        {
            var l = new List<Row>();
            foreach (SmokeCloud s in b.Smoke) foreach (Pos p in b.SmokeCells(s.Center, s.Radius)) l.Add(AuthorCalls.Cell(p));
            return l.ToArray();
        }
    }
}
