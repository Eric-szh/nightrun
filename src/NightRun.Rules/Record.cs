using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NightRun.Rules
{













    public sealed class RoomRecorder
    {
        public const int Format = 1;

        private readonly StringBuilder _steps = new StringBuilder();
        private int _count;
        private List<KeyValuePair<string, string>> _last;

        private int _ev;
        private string _note;
        private bool _ended;
        private string _head;


        public bool Broken { get; private set; }
        public string Error { get; private set; }

        public int Steps { get { return _count; } }


        private bool _outside;
        private RoomRecorder() { }





        public static RoomRecorder Start(Battle b, RoomSetup setup, ulong seed, IDictionary<string, string> cfg = null)
        {
            var r = new RoomRecorder { _outside = SiteApi.PrintOf(setup.SiteId) != null };
            try
            {
                var w = new RecWriter();
                w.Open();
                w.L("format", Format);
                w.U("seed", seed);
                if (cfg != null && cfg.Count > 0)
                {
                    var keys = new List<string>(cfg.Keys);
                    keys.Sort(StringComparer.Ordinal);
                    var c = new StringBuilder("{");
                    for (int i = 0; i < keys.Count; i++)
                    {
                        if (i > 0) c.Append(',');
                        RecJson.Quote(c, keys[i]); c.Append(':');
                        if (cfg[keys[i]] == null) c.Append("null"); else RecJson.Quote(c, cfg[keys[i]]);
                    }
                    w.Raw("cfg", c.Append('}').ToString());
                }
                if (b.Guns.Bare.Missing.Length > 0)
                {
                    var miss = new StringBuilder("[");
                    for (int i = 0; i < b.Guns.Bare.Missing.Length; i++) { if (i > 0) miss.Append(','); RecJson.Quote(miss, b.Guns.Bare.Missing[i]); }
                    w.Raw("notInPool", miss.Append(']').ToString());
                }
                w.Raw("setup", RecCodec.EncodeSetup(setup));
                r._last = b.RecordSections();
                r._ev = b.Events.Count;
                w.S("fp0", RecJson.Hex(Battle.HashSections(r._last)));
                w.S("rng0", RecJson.Hex(b.RngSig()));
                r._head = w.ToString();
            }
            catch (Exception e) { r.Fail("开局", e); }
            return r;
        }

        private void Fail(string where, Exception e)
        {
            if (Broken) return;
            Broken = true;
            Error = where + "：" + e.GetType().Name + " " + e.Message;
        }


        public void Note(string label) { _note = label; }


        public bool Apply(Battle b, BattleAction a)
        {
            if (Broken || _ended) return b.Apply(a);
            string act = null;
            int ev0 = 0;
            try
            {
                Sync(b);
                act = RecCodec.EncodeAction(a, b);
                ev0 = b.Events.Count;
            }
            catch (Exception e) { Fail("动作之前", e); }
            bool ok = b.Apply(a);
            if (!Broken)
            {
                try { Append("a", act, ok, b, ev0); }
                catch (Exception e) { Fail("动作之后", e); }
            }
            return ok;
        }


        public bool Select(Battle b, int id)
        {
            if (Broken || _ended || b.Player.Id == id) return AllyRules.Select(b, id);
            int ev0 = 0;
            try { Sync(b); ev0 = b.Events.Count; }
            catch (Exception e) { Fail("换人之前", e); }
            bool ok = AllyRules.Select(b, id);
            if (ok && !Broken)
            {
                try { Append("c", "{\"id\":" + id.ToString(CultureInfo.InvariantCulture) + "}", ok, b, ev0); }
                catch (Exception e) { Fail("换人之后", e); }
            }
            return ok;
        }


        public bool UndoMove(Battle b)
        {
            if (Broken || _ended) return b.UndoMove();
            int ev0 = 0;
            try { Sync(b); ev0 = b.Events.Count; }
            catch (Exception e) { Fail("撤销之前", e); }
            bool ok = b.UndoMove();
            if (!Broken)
            {
                try { Append("u", null, ok, b, ev0); }
                catch (Exception e) { Fail("撤销之后", e); }
            }
            return ok;
        }

        private void Append(string type, string act, bool ok, Battle b, int ev0)
        {
            List<KeyValuePair<string, string>> now = b.RecordSections();
            int n1 = b.Events.Count;
            if (ev0 > n1) ev0 = n1;
            var w = new RecWriter(_steps);
            if (_count > 0) _steps.Append(',');
            w.Open();
            w.S("t", type);
            if (act != null) w.Raw("a", act);
            w.B("ok", ok);
            w.L("ne", n1 - ev0);
            w.S("ev", RecJson.Hex(EventDigest(b.Events, ev0, n1)));
            w.S("rng", RecJson.Hex(b.RngSig()));
            w.S("fp", RecJson.Hex(Battle.HashSections(now)));
            w.Close();
            _count++;
            _last = now;
            _ev = n1;
        }




        public void Sync(Battle b)
        {
            if (Broken || _ended) return;
            try
            {
                List<KeyValuePair<string, string>> now = b.RecordSections();
                var before = new Dictionary<string, string>(_last.Count);
                foreach (KeyValuePair<string, string> kv in _last) before[kv.Key] = kv.Value;
                StringBuilder set = null;
                foreach (KeyValuePair<string, string> kv in now)
                {
                    string old;
                    if (before.TryGetValue(kv.Key, out old) && old == kv.Value) continue;
                    if (set == null) set = new StringBuilder("{"); else set.Append(',');
                    RecJson.Quote(set, kv.Key);
                    set.Append(':').Append(kv.Value);
                }
                int n = b.Events.Count;
                bool newEv = n > _ev;
                if (set == null && !newEv) { _ev = n; return; }
                var w = new RecWriter(_steps);
                if (_count > 0) _steps.Append(',');
                w.Open();
                w.S("t", "x");
                w.S("why", _note);
                w.Raw("set", set == null ? "{}" : set.Append('}').ToString());


                if (newEv)
                {
                    var evs = new StringBuilder("[");
                    for (int i = _ev; i < n; i++)
                    {
                        BattleEvent e = b.Events[i];
                        if (i > _ev) evs.Append(',');
                        evs.Append('[').Append((int)e.Type).Append(',').Append(e.UnitId).Append(',').Append(e.TargetId).Append(',').Append(e.Amount).Append(',')
                           .Append(e.From.X).Append(',').Append(e.From.Y).Append(',').Append(e.To.X).Append(',').Append(e.To.Y).Append(',')
                           .Append(e.Roll).Append(',').Append(e.Chance).Append(']');
                    }
                    w.Raw("evs", evs.Append(']').ToString());
                }
                w.S("rng", RecJson.Hex(b.RngSig()));
                w.S("fp", RecJson.Hex(Battle.HashSections(now)));
                w.Close();
                _count++;
                _last = now;
                _ev = n;
                _note = null;
            }
            catch (Exception e) { Fail("外部改动", e); }
        }





        public string Finish(Battle b, IDictionary<string, string> meta = null)
        {
            if (_ended) return null;
            Sync(b);
            _ended = true;
            var sb = new StringBuilder();
            try
            {
                if (_head == null) { sb.Append("{\"format\":").Append(Format); }
                else sb.Append(_head);
                if (b.Guns.Modded || _outside) sb.Append(",\"modded\":true");
                sb.Append(",\"steps\":[").Append(_steps).Append(']');
                if (!Broken)
                {
                    var w = new RecWriter();
                    w.Open();
                    w.S("outcome", b.Outcome.ToString());
                    w.L("round", b.Round);
                    w.S("rng", RecJson.Hex(b.RngSig()));
                    w.S("fp", b.Player != null ? RecJson.Hex(b.StateFingerprint()) : null);
                    w.Close();
                    sb.Append(",\"end\":").Append(w.ToString());
                }
                if (meta != null && meta.Count > 0)
                {
                    sb.Append(",\"meta\":{");
                    bool first = true;
                    foreach (KeyValuePair<string, string> kv in meta)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        RecJson.Quote(sb, kv.Key); sb.Append(':');
                        if (kv.Value == null) sb.Append("null"); else RecJson.Quote(sb, kv.Value);
                    }
                    sb.Append('}');
                }
                if (Broken) { sb.Append(",\"broken\":"); RecJson.Quote(sb, Error); }
                sb.Append('}');
            }
            catch (Exception e)
            {
                Fail("收尾", e);
                sb.Length = 0;
                sb.Append("{\"format\":").Append(Format).Append(",\"broken\":");
                RecJson.Quote(sb, Error);
                sb.Append('}');
            }
            return sb.ToString();
        }


        public static ulong EventDigest(List<BattleEvent> events, int from, int to)
        {
            ulong h = 1469598103934665603UL;
            var sb = new StringBuilder();
            for (int i = from; i < to; i++)
            {
                BattleEvent e = events[i];
                sb.Length = 0;
                sb.Append((int)e.Type).Append(',').Append(e.UnitId).Append(',').Append(e.TargetId).Append(',').Append(e.Amount).Append(',')
                  .Append(e.From.X).Append(',').Append(e.From.Y).Append(',').Append(e.To.X).Append(',').Append(e.To.Y).Append(',')
                  .Append(e.Roll).Append(',').Append(e.Chance).Append(';');
                h = RecJson.Hash(sb.ToString(), h);
            }
            return h;
        }
    }


    public sealed class ReplayResult
    {

        public int Steps;

        public int Matched;

        public int FailStep = -1;

        public string FailWhat, Expected, Actual;

        public string Error;

        public string Broken;

        public bool Modded;
        public bool Ok { get { return Error == null && FailStep < 0 && Broken == null && !Modded; } }
    }





    public static class RoomReplay
    {

        public static ReplayResult Run(string roomJson, Func<IDictionary<string, string>, RulesConfig> makeCfg = null)
        {
            Dictionary<string, object> room;
            try { room = RecJson.Obj(RecJson.Parse(roomJson)); }
            catch (Exception e) { return new ReplayResult { Error = "读不了：" + e.Message }; }
            return Run(room, makeCfg);
        }


        public static Battle Open(object setupObj, RulesConfig cfg, ulong seed, GunBook guns = null, Action<RoomSetup> change = null)
        {
            var setup = new RoomSetup();
            RecCodec.Setup(new RecReader(RecJson.Obj(setupObj)), setup);
            if (change != null) change(setup);
            return new Battle(setup, cfg, seed, guns);
        }


        public static ReplayResult Run(Dictionary<string, object> room, Func<IDictionary<string, string>, RulesConfig> makeCfg = null, Action<int, Battle> afterStep = null)
        {
            var res = new ReplayResult();
            List<object> steps;
            Battle b;
            try
            {
                long format = RecJson.Long(RecJson.Get(room, "format"));
                if (format != RoomRecorder.Format) { res.Error = "记录格式是 " + format + "，这里只认 " + RoomRecorder.Format; return res; }
                res.Broken = RecJson.Text(RecJson.Get(room, "broken"));
                if (RecJson.Get(room, "modded") is bool && (bool)RecJson.Get(room, "modded")) { res.Modded = true; return res; }
                steps = RecJson.Get(room, "steps") as List<object> ?? new List<object>();
                res.Steps = steps.Count;
                object setupObj = RecJson.Get(room, "setup");
                if (setupObj == null) { res.Error = "记录里没有开局快照"; return res; }
                var cfgDict = new Dictionary<string, string>();
                var co = RecJson.Get(room, "cfg") as Dictionary<string, object>;
                if (co != null) foreach (KeyValuePair<string, object> kv in co) cfgDict[kv.Key] = kv.Value == null ? null : kv.Value is string ? (string)kv.Value : Convert.ToString(kv.Value, CultureInfo.InvariantCulture);
                RulesConfig cfg = makeCfg != null ? makeCfg(cfgDict) : null;
                if (cfg == null) cfg = new RulesConfig { MaxRounds = 0 };
                ulong seed = ulong.Parse(RecJson.Text(RecJson.Get(room, "seed")) ?? "0", CultureInfo.InvariantCulture);
                List<string> missing = null;
                var mo = RecJson.Get(room, "notInPool") as List<object>;
                if (mo != null) { missing = new List<string>(); foreach (object x in mo) missing.Add(RecJson.Text(x)); }
                b = Open(setupObj, cfg, seed, GunBook.Basic(cfg, missing));
            }
            catch (Exception e) { res.Error = "建不起对局：" + e.GetType().Name + " " + e.Message; return res; }

            string fp0 = RecJson.Text(RecJson.Get(room, "fp0")), rng0 = RecJson.Text(RecJson.Get(room, "rng0"));
            if (rng0 != null && rng0 != RecJson.Hex(b.RngSig())) return Mismatch(res, 0, "开局随机数", rng0, RecJson.Hex(b.RngSig()));
            if (fp0 != null && fp0 != RecJson.Hex(b.StateFingerprint())) return Mismatch(res, 0, "开局状态指纹", fp0, RecJson.Hex(b.StateFingerprint()));
            if (afterStep != null) afterStep(0, b);

            for (int i = 0; i < steps.Count; i++)
            {
                int no = i + 1;
                try
                {
                    var st = RecJson.Obj(steps[i]);
                    string t = RecJson.Text(RecJson.Get(st, "t"));
                    string what;
                    if (t == "x")
                    {
                        string why = RecJson.Text(RecJson.Get(st, "why"));
                        what = "外部改动" + (string.IsNullOrEmpty(why) ? "" : "（" + why + "）");
                        b.RestoreSections(RecJson.Obj(RecJson.Get(st, "set")));
                        object evsObj = RecJson.Get(st, "evs");
                        if (evsObj != null)
                            foreach (object eo in RecJson.Arr(evsObj))
                            {
                                List<object> f = RecJson.Arr(eo);
                                if (f.Count < 10) throw new FormatException("外部改动的事件少了字段");
                                b.Events.Add(new BattleEvent
                                {
                                    Type = (EventType)RecJson.Long(f[0]), UnitId = (int)RecJson.Long(f[1]), TargetId = (int)RecJson.Long(f[2]), Amount = (int)RecJson.Long(f[3]),
                                    From = new Pos((int)RecJson.Long(f[4]), (int)RecJson.Long(f[5])), To = new Pos((int)RecJson.Long(f[6]), (int)RecJson.Long(f[7])),
                                    Roll = (int)RecJson.Long(f[8]), Chance = (int)RecJson.Long(f[9])
                                });
                            }
                    }
                    else if (t == "a" || t == "u" || t == "c")
                    {
                        int ev0 = b.Events.Count;
                        bool ok;
                        if (t == "a")
                        {
                            BattleAction a = RecCodec.DecodeAction(RecJson.Obj(RecJson.Get(st, "a")), b);
                            what = "动作 " + a.Type;
                            ok = b.Apply(a);
                        }
                        else if (t == "c") { what = "换人"; ok = AllyRules.Select(b, (int)RecJson.Long(RecJson.Get(RecJson.Obj(RecJson.Get(st, "a")), "id"))); }
                        else { what = "撤销移动"; ok = b.UndoMove(); }
                        bool wantOk = RecJson.Get(st, "ok") is bool && (bool)RecJson.Get(st, "ok");
                        if (ok != wantOk) return Mismatch(res, no, what + "：成没成", wantOk ? "成" : "不成", ok ? "成" : "不成");
                        int n1 = b.Events.Count;
                        if (ev0 > n1) ev0 = n1;
                        long wantNe = RecJson.Long(RecJson.Get(st, "ne"));
                        string wantEv = RecJson.Text(RecJson.Get(st, "ev")), gotEv = RecJson.Hex(RoomRecorder.EventDigest(b.Events, ev0, n1));
                        if (wantNe != n1 - ev0 || (wantEv != null && wantEv != gotEv))
                            return Mismatch(res, no, what + "：事件", wantNe + " 件 " + wantEv, (n1 - ev0) + " 件 " + gotEv);
                    }
                    else return Mismatch(res, no, "不认识的步骤种类", "a / u / c / x", t ?? "空");
                    string wantRng = RecJson.Text(RecJson.Get(st, "rng")), gotRng = RecJson.Hex(b.RngSig());
                    if (wantRng != null && wantRng != gotRng) return Mismatch(res, no, what + "：随机数", wantRng, gotRng);
                    string wantFp = RecJson.Text(RecJson.Get(st, "fp")), gotFp = RecJson.Hex(b.StateFingerprint());
                    if (wantFp != null && wantFp != gotFp) return Mismatch(res, no, what + "：状态指纹", wantFp, gotFp);
                    res.Matched++;
                    if (afterStep != null) afterStep(no, b);
                }
                catch (Exception e) { return Mismatch(res, no, "重放时出错", "不出错", e.GetType().Name + " " + e.Message); }
            }
            return res;
        }

        private static ReplayResult Mismatch(ReplayResult r, int step, string what, string want, string got)
        {
            r.FailStep = step; r.FailWhat = what; r.Expected = want; r.Actual = got;
            return r;
        }
    }
}
