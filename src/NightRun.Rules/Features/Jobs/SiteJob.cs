using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    internal sealed class SiteJob
    {
        internal string Id, Source;
        internal string[] Who = new string[0];
        internal int Weight = 1, Goal = 1;
        internal Func<Row, bool> When;
        internal AllyText Name, Pay;

        internal string Line;

        internal object Offer, Busy, Ready;

        internal object Wants;

        internal bool OnSpot;

        internal bool Slot = true, Extra;
        internal Action<Row> Reward, Taken, Dropped;
    }





    public static class SiteJobs
    {
        internal const int MostOffers = 50, MostGoal = 100;
        private static volatile SiteJob[] _live = new SiteJob[0];

        internal static void Replace(List<SiteJob> live) { _live = live.ToArray(); }


        public static bool Any { get { return _live.Length > 0; } }
        internal static SiteJob Of(string id) { return Array.Find(_live, j => j.Id == id); }


        public static void Bind(Route r, Action<string> save)
        {
            SiteTrip t = r.States.SiteIfAny;
            if (t != null && t.Jobs != null) t.Jobs.Bind(save);
        }


        private static List<KeyValuePair<SiteJob, OpenJob>> Held(SiteTrip t)
        {
            var l = new List<KeyValuePair<SiteJob, OpenJob>>();
            if (t.Jobs != null) foreach (OpenJob o in t.Jobs.Open) { SiteJob j = Of(o.Id); if (j != null && StandingPeople.Of(o.By) != null) l.Add(new KeyValuePair<SiteJob, OpenJob>(j, o)); }
            return l;
        }


        internal static bool Room(SiteTrip t, SiteJob j, RulesConfig c) { return !j.Slot || Held(t).FindAll(kv => kv.Key.Slot).Count < c.JobSlots; }


        public struct RouteText { public string Key; public int Step, Goal; public bool Ready; }
        public static List<RouteText> Lines(Route r)
        {
            SiteTrip t = r.States.SiteIfAny;
            return t == null ? new List<RouteText>() : Held(t).ConvertAll(kv => new RouteText { Key = kv.Key.Line, Step = kv.Value.Step, Goal = kv.Key.Goal, Ready = kv.Value.Done });
        }


        internal static void Read(TripCtx c) { if (Any && !SiteSteps.InTrial) c.Site.Jobs = JobBook.Load(c.Facts.Jobs, c.Log); }







        internal static void Depart(TripCtx c)
        {
            if (!Any || SiteSteps.InTrial) return;
            SiteTrip t = c.Site;
            var folks = new List<string>();
            foreach (List<PlacedSitePerson> l in t.PeopleAt.Values) foreach (PlacedSitePerson p in l) folks.Add(p.Id);
            var able = new List<SiteJob>();
            JobNight night = t.JobsRest ? t.Jobs.Night(c.Route.SiteId) : null;
            foreach (SiteJob j in _live)
                if (t.Jobs.Find(j.Id) == null && folks.Exists(p => Gives(j, p)) && SiteSteps.Yes(new SiteStep(j.Source, j.Id + ".when", c.Route.SiteId, SiteStep.Depart, null), j.When, c)) able.Add(j);
            if (night != null && night.Day == c.Facts.Day)
            {

                int room = t.JobsMost;
                foreach (KeyValuePair<string, string> kv in night.Offers())
                {
                    SiteJob j = able.Find(x => x.Id == kv.Key);
                    if (j != null && folks.Contains(kv.Value) && (j.Extra || room-- > 0)) t.Offers[kv.Key] = kv.Value;
                }
                Told(c, t);
                return;
            }
            if (night != null && night.Day == c.Facts.Day - 1) folks.RemoveAll(night.Asked);

            Rng rng = night != null ? t.Jobs.NightRng(c.Route.SiteId, c.Facts.Day) : TripMoments.RngFor(c.Route, "mods.jobs", null);
            int want = t.JobOffers ?? Sites.Find(c.Route.SiteId).JobOffers.Value;
            if (t.JobsMost > want) want += rng.Next(t.JobsMost - want + 1);
            foreach (SiteJob j in able.FindAll(x => x.Extra))
            {
                List<string> who = folks.FindAll(p => Gives(j, p));
                if (who.Count == 0) continue;
                t.Offers[j.Id] = who[rng.Next(who.Count)];
            }
            able.RemoveAll(j => j.Extra);
            folks.RemoveAll(p => Held(t).Exists(kv => kv.Value.By == p && !kv.Key.Extra));
            for (int left = want; left > 0 && folks.Count > 0; )
            {
                string p = Weighted.Take(folks, x => 1, rng);
                List<SiteJob> his = able.FindAll(j => Gives(j, p));
                if (his.Count == 0) continue;
                SiteJob got = Weighted.Take(his, j => j.Weight, rng);
                able.Remove(got);
                t.Offers[got.Id] = p;
                left--;
            }
            if (night != null) t.Jobs.Keep(night, c.Facts.Day, t.Offers);
            Told(c, t);
        }

        private static void Told(TripCtx c, SiteTrip t)
        {
            c.Log("[委托] 手上 " + t.Jobs.Open.Count + " 件；今晚开口的 " + (t.Offers.Count == 0 ? "没有" : string.Join("，", t.Offers)));
        }

        private static bool Gives(SiteJob j, string person) { return Array.IndexOf(j.Who, person) >= 0; }


        internal static List<SiteJob> Between(SiteTrip t, SitePerson p)
        {
            List<SiteJob> l = Held(t).FindAll(kv => kv.Value.By == p.Id).ConvertAll(kv => kv.Key);
            if (!Tired(t, p)) foreach (KeyValuePair<string, string> kv in t.Offers) if (kv.Value == p.Id && t.Jobs.Find(kv.Key) == null) l.Add(Of(kv.Key));
            return l;
        }


        internal static bool Tired(SiteTrip t, SitePerson p) { return t.Get(HandedKey(p.Id)) >= p.JobsATrip; }
        private static string HandedKey(string person) { return "@handed:" + person; }



        internal static void Take(SiteTrip t, SiteJob j, string by, Row ctx, Action<string> say) { Tell(j, "taken", j.Taken, t.Jobs.Take(j.Id, by), t, ctx, say); }

        internal static void Drop(SiteTrip t, SiteJob j, Row ctx, Action<string> say)
        {
            OpenJob o = t.Jobs.Find(j.Id);
            t.Jobs.Drop(o);
            Tell(j, "dropped", j.Dropped, o, t, ctx, say);
        }


        internal static void HandIn(SiteTrip t, SiteJob j, Row ctx, Action<string> say)
        {
            OpenJob o = t.Jobs.Find(j.Id);
            PastJob past = t.Jobs.Finish(o);
            t.Offers.Remove(j.Id);
            t.Set(HandedKey(o.By), t.Get(HandedKey(o.By)) + 1);
            var receipt = new JobReceipt(j.Source, j.Name);
            var more = new Row(ctx);
            more["job_end"] = new Func<Row, Row>(a =>
            {
                object v;
                if (a.TryGetValue("word", out v)) past.End = v as string;
                if (a.TryGetValue("lines", out v) && v != null) AddLines(receipt, v, say);
                t.Jobs.Changed();
                return new Row();
            });
            JobReceipt before = JobReceipt.Writing;
            JobReceipt.Writing = receipt;
            try { Tell(j, "reward", j.Reward, o, t, more, say); }
            finally { JobReceipt.Writing = before; }
            Show(j, o.By, receipt, ctx);
        }


        private static void AddLines(JobReceipt to, object lines, Action<string> say)
        {
            var many = lines as System.Collections.IEnumerable;
            if (many == null || lines is string) { say("job_end 的 lines 要一串，不写"); return; }
            foreach (object o in many)
            {
                AllyText line = AllyFields.Line(o);
                if (line != null) to.Lines.Add(line);
                else say("job_end 的 lines 要字表键，或 [字表键, 数…]，这一句不写");
            }
        }




        private static void Show(SiteJob j, string by, JobReceipt receipt, Row ctx)
        {
            object show;
            SitePerson p = StandingPeople.Of(by);
            if (p == null || !ctx.TryGetValue("show_dialog", out show)) return;
            if (j.OnSpot && j.Ready != null)
            {
                Row a = p.Speaking();
                a["lines"] = j.Ready;
                ((Func<Row, Row>)show)(a);
            }
            ((Func<Row, Row>)show)(new Row { { "receipt", receipt } });
        }

        private static void Tell(SiteJob j, string what, Action<Row> act, OpenJob o, SiteTrip t, Row ctx, Action<string> say)
        {
            if (act == null) return;
            var r = new Row(ctx);
            r["job"] = Of(j, o, t);
            try { act(r); }
            catch (NightRunStop) { }
            catch (Exception e) { say(j.Id + " 的 " + what + " 出错：" + e); }
        }



        private static Row Of(SiteJob j, OpenJob o, SiteTrip t)
        {
            var keep = new Row();
            if (o != null) foreach (KeyValuePair<string, int> kv in o.Keep) keep[kv.Key] = kv.Value;
            int times = 0;
            if (t.Jobs != null) foreach (PastJob p in t.Jobs.Past(null)) if (p.Id == j.Id) times += p.Times;
            return new Row { { "id", j.Id }, { "taken", o != null }, { "done", o != null && o.Done }, { "step", o != null ? o.Step : 0 }, { "goal", j.Goal }, { "who", o != null ? o.By : null }, { "keep", keep }, { "times", times } };
        }

        private static SiteJob Named(Row a, string act, Action<string> say)
        {
            object v;
            string id = a.TryGetValue("id", out v) ? v as string : null;
            SiteJob j = Of(id);
            if (j == null) say(act + "：没有登记过 " + (id ?? "null") + " 这件委托，不做");
            return j;
        }


        internal static Row Info(SiteTrip t, Row a, Action<string> say)
        {
            SiteJob j = Named(a, "job_info", say);
            return j == null ? Of(new SiteJob(), null, t) : Of(j, t.Jobs != null ? t.Jobs.Find(j.Id) : null, t);
        }


        internal static Row Step(SiteTrip t, Row a, Row ctx, Action<string> say)
        {
            SiteJob j = Named(a, "job_step", say);
            OpenJob o = j == null || t.Jobs == null ? null : t.Jobs.Find(j.Id);
            int n = AuthorCalls.Num(a, "n", 1);
            if (n < 1) say("job_step 的 n 要 1 以上，不做");
            if (o == null || o.Done || j.Wants != null || n < 1) return new Row { { "ok", false }, { "step", o != null ? o.Step : 0 }, { "done", o != null && o.Done } };
            o.Step = (int)Math.Min(j.Goal, (long)o.Step + n);
            o.Done = o.Step >= j.Goal;
            t.Jobs.Changed();
            if (o.Done && j.OnSpot && ctx != null) HandIn(t, j, ctx, say);
            return new Row { { "ok", true }, { "step", o.Step }, { "done", o.Done } };
        }


        internal static Row Fail(SiteTrip t, Row a, Action<string> say)
        {
            SiteJob j = Named(a, "job_drop", say);
            if (j != null) { t.Offers.Remove(j.Id); if (t.Jobs != null) t.Jobs.Answered(j.Id); }
            OpenJob o = j == null || t.Jobs == null ? null : t.Jobs.Find(j.Id);
            if (o == null) return new Row { { "ok", false } };
            object v;
            t.Jobs.Fail(o, a.TryGetValue("word", out v) ? v as string : null);
            return new Row { { "ok", true } };
        }


        internal static Row Keep(SiteTrip t, Row a, Action<string> say)
        {
            SiteJob j = Named(a, "job_keep", say);
            OpenJob o = j == null || t.Jobs == null ? null : t.Jobs.Find(j.Id);
            string name = SiteTrip.NameIn(a, "job_keep", say);
            object v;
            int? n = a.TryGetValue("value", out v) ? ModRegistry.Whole(v) : null;
            if (n == null || name != null && name.IndexOf(',') >= 0) { say("job_keep 的 value 要整数，name 里不能有逗号，不做"); return new Row { { "ok", false } }; }
            if (o == null || string.IsNullOrEmpty(name)) return new Row { { "ok", false } };
            o.Keep[name] = n.Value;
            t.Jobs.Changed();
            return new Row { { "ok", true } };
        }


        internal static Row History(SiteTrip t, string person)
        {
            var times = new Row();
            int total = 0;
            string last = null, end = null;
            if (t != null && t.Jobs != null)
                foreach (PastJob p in t.Jobs.Past(person))
                {
                    times[p.Id] = p.Times;
                    total += p.Times;
                    if (p.Last) { last = p.Id; end = p.End; }
                }
            return new Row { { "total", total }, { "last", last }, { "last_end", end }, { "times", times } };
        }
    }
}
