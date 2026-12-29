using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class OpenJob
    {
        internal string Id, By;
        internal int Step;
        internal bool Done;

        internal readonly SortedDictionary<string, int> Keep = new SortedDictionary<string, int>(StringComparer.Ordinal);

        internal OpenJob Copy()
        {
            var j = new OpenJob { Id = Id, By = By, Step = Step, Done = Done };
            foreach (KeyValuePair<string, int> kv in Keep) j.Keep[kv.Key] = kv.Value;
            return j;
        }

        internal static void Visit(RecVisitor v, OpenJob j)
        {
            j.Id = v.S("Id", j.Id);
            j.By = v.S("By", j.By);
            j.Step = v.I("Step", j.Step);
            j.Done = v.B("Done", j.Done);
            string keep = v.S("Keep", j.Keep.Count > 0 ? SiteTrip.Join(j.Keep) : null);
            if (v.Reading && keep != null) SiteTrip.Split(keep, j.Keep);
        }
    }


    public sealed class PastJob
    {
        internal string By, Id, End;
        internal int Times;
        internal bool Last;

        internal PastJob Copy() { return (PastJob)MemberwiseClone(); }

        internal static void Visit(RecVisitor v, PastJob p)
        {
            p.By = v.S("By", p.By);
            p.Id = v.S("Id", p.Id);
            p.End = v.S("End", p.End);
            p.Times = v.I("Times", p.Times);
            p.Last = v.B("Last", p.Last);
        }
    }


    internal sealed class JobNight
    {
        internal string Site, Asked_, Open;
        internal int Day;

        internal JobNight Copy() { return (JobNight)MemberwiseClone(); }

        internal bool Asked(string person) { return Array.IndexOf((Asked_ ?? "").Split(','), person) >= 0; }


        internal List<KeyValuePair<string, string>> Offers()
        {
            var l = new List<KeyValuePair<string, string>>();
            foreach (string one in (Open ?? "").Split(','))
            {
                string[] two = one.Split('>');
                if (two.Length == 2) l.Add(new KeyValuePair<string, string>(two[0], two[1]));
            }
            return l;
        }

        internal void Set(IEnumerable<KeyValuePair<string, string>> offers)
        {
            var l = new List<string>();
            foreach (KeyValuePair<string, string> kv in offers) l.Add(kv.Key + ">" + kv.Value);
            Open = string.Join(",", l.ToArray());
        }

        internal static void Visit(RecVisitor v, JobNight n)
        {
            n.Site = v.S("Site", n.Site);
            n.Day = v.I("Day", n.Day);
            n.Asked_ = v.S("Asked", n.Asked_);
            n.Open = v.S("Open", n.Open);
        }
    }






    public sealed class JobBook
    {
        private OpenJob[] _open = new OpenJob[0];
        private PastJob[] _past = new PastJob[0];
        private JobNight[] _nights = new JobNight[0];
        internal Action<string> Save;
        private bool _unsaved;
        private bool _broken;

        public IReadOnlyList<OpenJob> Open { get { return _open; } }

        internal static JobBook Load(string text, Action<string> log)
        {
            var b = new JobBook();
            if (string.IsNullOrEmpty(text)) return b;
            try { b.Visit(RecReader.Of(text)); }
            catch (Exception e)
            {
                log("[委托] 单子读不出来，这一趟不写回去：" + e.Message);
                return new JobBook { _broken = true };
            }
            return b;
        }

        private void Visit(RecVisitor v)
        {
            _open = v.AO<OpenJob>("Open", _open, OpenJob.Visit) ?? new OpenJob[0];
            _past = v.AO<PastJob>("Past", _past, PastJob.Visit) ?? new PastJob[0];
            _nights = v.AO<JobNight>("Nights", _nights, JobNight.Visit) ?? new JobNight[0];
        }

        internal string Text()
        {
            var w = new RecWriter();
            w.Open();
            Visit(w);
            w.Close();
            return w.ToString();
        }


        internal JobBook Copy() { return new JobBook { _open = Array.ConvertAll(_open, j => j.Copy()), _past = Array.ConvertAll(_past, p => p.Copy()), _nights = Array.ConvertAll(_nights, n => n.Copy()) }; }

        internal void Changed()
        {
            if (Save == null) _unsaved = true;
            else if (!_broken) Save(Text());
        }

        internal void Bind(Action<string> save)
        {
            Save = save;
            if (_unsaved) { _unsaved = false; Changed(); }
        }

        internal JobNight Night(string site)
        {
            JobNight n = Array.Find(_nights, x => x.Site == site);
            if (n != null) return n;
            n = new JobNight { Site = site, Day = int.MinValue / 2 };
            Array.Resize(ref _nights, _nights.Length + 1);
            return _nights[_nights.Length - 1] = n;
        }


        internal Rng NightRng(string site, int day)
        {
            int times = 0;
            foreach (PastJob p in _past) times += p.Times;
            return new Rng(Placements.Mix(TripMoments.Fnv(site + "/" + times), (ulong)day));
        }

        internal void Keep(JobNight night, int day, IDictionary<string, string> offers)
        {
            night.Day = day;
            var asked = new List<string>(offers.Values);
            night.Asked_ = string.Join(",", asked.ToArray());
            night.Set(offers);
            Changed();
        }


        internal void Answered(string job)
        {
            bool gone = false;
            foreach (JobNight n in _nights)
            {
                List<KeyValuePair<string, string>> left = n.Offers().FindAll(kv => kv.Key != job);
                if (left.Count == n.Offers().Count) continue;
                n.Set(left);
                gone = true;
            }
            if (gone) Changed();
        }

        public OpenJob Find(string id) { return Array.Find(_open, j => j.Id == id); }

        internal OpenJob Take(string id, string by)
        {
            var j = new OpenJob { Id = id, By = by };
            Array.Resize(ref _open, _open.Length + 1);
            _open[_open.Length - 1] = j;
            Answered(id);
            Changed();
            return j;
        }

        internal void Drop(OpenJob j)
        {
            _open = Array.FindAll(_open, x => x != j);
            Changed();
        }


        internal PastJob Finish(OpenJob j) { return Close(j, 1, null); }


        internal void Fail(OpenJob j, string end) { Close(j, 0, end); }

        private PastJob Close(OpenJob j, int times, string end)
        {
            PastJob p = Array.Find(_past, x => x.By == j.By && x.Id == j.Id);
            if (p == null)
            {
                p = new PastJob { By = j.By, Id = j.Id };
                Array.Resize(ref _past, _past.Length + 1);
                _past[_past.Length - 1] = p;
            }
            foreach (PastJob x in _past) if (x.By == j.By) x.Last = x == p;
            p.Times += times;
            p.End = end;
            Drop(j);
            return p;
        }


        public PastJob[] Past(string by) { return Array.FindAll(_past, p => by == null || p.By == by); }
    }
}
