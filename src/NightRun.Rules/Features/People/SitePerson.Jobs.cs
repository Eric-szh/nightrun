using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    public enum JobBubble { None, Busy, Offer, Ready }

    public static class JobBubbles
    {

        public static JobBubble Over(Battle b, Unit u)
        {
            SitePerson p = StandingPeople.Of(u.Kind);
            if (p == null || u.Down || !p.Is(u)) return JobBubble.None;
            SiteTrip t = b.Running.Trip != null ? b.Running.Trip.Sheet : null;
            return t == null || t.Jobs == null ? JobBubble.None : p.Bubble(b, t);
        }
    }


    internal sealed partial class SitePerson
    {

        internal int JobsATrip = 1;

        private static AllyText Own(string key, params object[] args) { return new AllyText("nightrun:nightrun.job." + key, args); }

        private static bool IsReady(SiteJob j, OpenJob o) { return o != null && (o.Done || j.Wants != null); }


        internal JobBubble Bubble(Battle b, SiteTrip t)
        {
            JobBubble most = JobBubble.None;
            foreach (SiteJob j in SiteJobs.Between(t, this))
            {
                OpenJob o = t.Jobs.Find(j.Id);
                JobBubble mine = o == null ? JobBubble.Offer : IsReady(j, o) && !SiteJobs.Tired(t, this) && Enough(b, j) ? JobBubble.Ready : JobBubble.Busy;
                if (mine > most) most = mine;
            }
            return most;
        }


        private List<DialogChoice> JobButtons(SiteTrip t)
        {
            return SiteJobs.Between(t, this).ConvertAll(j =>
            {
                OpenJob o = t.Jobs.Find(j.Id);
                AllyText at = o == null ? Own("offer") : j.Wants != null ? Own("wants") : o.Done ? Own("ready") : Own("busy", o.Step, j.Goal);
                return new DialogChoice(j.Name) { Pays = at, Act = y => ShowJob(j, y) };
            });
        }





        private static bool Enough(Battle b, SiteJob j)
        {
            var row = j.Wants as Row;
            object v;
            var many = row != null && row.TryGetValue("wants", out v) ? v as System.Collections.IEnumerable : null;
            if (many == null) return true;
            List<PocketThing> mine = null;
            foreach (object one in many)
            {
                Row want;
                string id;
                int need;
                if (!CounterDef.ReadWant(one, out want, out id, out need)) continue;
                if (mine == null) mine = b.Guns.Pockets.Things(b);
                int have = 0;
                foreach (PocketThing x in mine) have += x.UnitsFor != null ? x.UnitsFor(id) : x.Id == id ? x.Count : 0;
                if (have < need) return false;
            }
            return true;
        }

        private void ShowJob(SiteJob j, Row x)
        {
            UnitCalls calls = ((CallRow)x).Calls;
            SiteTrip t = calls.TripSheet;
            OpenJob o = t.Jobs.Find(j.Id);
            var l = new List<DialogChoice>();
            if (o == null)
            {
                bool room = SiteJobs.Room(t, j, calls.Cfg);
                l.Add(new DialogChoice(Own("accept")) { Pays = j.Pay, Can = room, Why = room ? null : Own("full", calls.Cfg.JobSlots), Act = y => SiteJobs.Take(Sheet(y), j, Id, y, Tell) });
            }
            else
            {
                if (IsReady(j, o))
                {
                    bool tired = SiteJobs.Tired(t, this);
                    CounterDef counter = tired || j.Wants == null ? null : WantsCounter(j, x);
                    if (j.Wants == null || tired || counter != null)
                        l.Add(new DialogChoice(Own("hand_in")) { Pays = j.Pay, Can = !tired, Why = tired ? Own("tired") : null,
                            Act = y => { if (counter != null) ((CallRow)y).Calls.Open(counter); else SiteJobs.HandIn(Sheet(y), j, y, Tell); } });
                }
                l.Add(new DialogChoice(Own("drop")) { Act = y => SiteJobs.Drop(Sheet(y), j, y, Tell) });
            }
            DialogDef d = Page(o == null ? j.Offer : o.Done ? j.Ready : j.Busy, null, x);
            d.Choices.InsertRange(0, l);
            calls.Open(d);
        }


        private CounterDef WantsCounter(SiteJob j, Row x)
        {
            Row row = AskRow(j.Id + " 的 wants", j.Wants, x);
            return row == null ? null : ReadWants(j, row, why => Tell(j.Id + " 的 wants：" + why + "，交不了"));
        }

        internal CounterDef ReadWants(SiteJob j, Row row, Action<string> say)
        {
            var a = new Row(row);
            if (!a.ContainsKey("lines")) a["lines"] = j.Busy;

            foreach (KeyValuePair<string, object> kv in Speaking()) if (!a.ContainsKey(kv.Key)) a[kv.Key] = kv.Value;
            return ReadCounter(a, false, y => SiteJobs.HandIn(Sheet(y), j, y, Tell), say, j.Source);
        }


        internal Row Speaking() { return new Row { { "who", SiteFields.Homed(Source, NameKey) }, { "look", SiteFields.Homed(Source, Look) } }; }


        private static SiteTrip Sheet(Row y) { return ((CallRow)y).Calls.TripEdit; }
        private void Tell(string why) { ModRegistry.Say(Id, why); }
    }
}
