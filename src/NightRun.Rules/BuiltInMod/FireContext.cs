using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{






    public sealed class FireContext
    {

        public struct Result
        {

            public string Fired;

            public int At, Damage;
            public bool Hit, Down;
        }

        private readonly Dictionary<string, object> _c;
        public FireContext(Dictionary<string, object> c) { _c = c; }


        public int Shots { get { return (int)_c["shots"]; } }

        public bool Preview { get { return (bool)_c["preview"]; } }

        public string Shape { get { return (string)Gun["shape"]; } }

        public Dictionary<string, object> Gun { get { return (Dictionary<string, object>)_c["gun"]; } }

        public Dictionary<string, object> Shooter { get { return (Dictionary<string, object>)_c["shooter"]; } }

        public Dictionary<string, object> Aim { get { return (Dictionary<string, object>)_c["aim"]; } }

        public Dictionary<string, object> Line { get { object v; return Aim.TryGetValue("line", out v) ? (Dictionary<string, object>)v : null; } }





        public int Pull(int n, int rounds = 0, bool jam = true, int[] plan = null)
        {
            var a = new Dictionary<string, object> { { "n", n }, { "jam", jam } };
            if (rounds > 0) a["rounds"] = rounds;
            if (plan != null) a["plan"] = plan;
            return Num(Call("pull", a), "can", 0);
        }


        public int Shoot(object target, int hitAdd = 0, int dmgPct = 100)
        {
            return Num(Call("shoot", new Dictionary<string, object> { { "target", target }, { "hit_add", hitAdd }, { "dmg_pct", dmgPct } }), "shot", -1);
        }


        public int FireWhole(object target) { return Num(Call("fire_whole", new Dictionary<string, object> { { "target", target } }), "shot", -1); }

        public int FireLine(object from, object to) { return Num(Call("fire_line", new Dictionary<string, object> { { "from", from }, { "to", to } }), "shot", -1); }

        public Result Read(int shot)
        {
            Dictionary<string, object> d = Call("result", new Dictionary<string, object> { { "shot", shot } });
            object f;
            return new Result { Fired = d.TryGetValue("fired", out f) ? (string)f : "", At = Num(d, "at", -1), Damage = Num(d, "damage", 0), Hit = Yes(d, "hit"), Down = Yes(d, "down") };
        }


        public bool Roll(int chance) { return Yes(Call("roll", new Dictionary<string, object> { { "chance", chance } }), "yes"); }

        public bool CanFireOnce(int rounds = 0) { return Yes(Call("can_fire_once", new Dictionary<string, object> { { "rounds", rounds } }), "yes"); }

        public int[] SweepTargets(object target, int n) { return (int[])Call("sweep_targets", new Dictionary<string, object> { { "target", target }, { "n", n } })["targets"]; }

        public Dictionary<string, object>[] Look() { return (Dictionary<string, object>[])Call("look", new Dictionary<string, object>())["units"]; }





        public bool Status(object target, string what, int turns = 1, Dictionary<string, object> vars = null)
        {
            var a = new Dictionary<string, object> { { "target", target }, { "what", what }, { "turns", turns } };
            if (vars != null) a["vars"] = vars;
            return Yes(Call("status", a), "ok");
        }

        public void Sound(int x, int y, int noise) { Call("sound", new Dictionary<string, object> { { "x", x }, { "y", y }, { "noise", noise } }); }

        private Dictionary<string, object> Call(string name, Dictionary<string, object> args) { return ((Func<Dictionary<string, object>, Dictionary<string, object>>)_c[name])(args); }
        private static int Num(Dictionary<string, object> d, string key, int none) { object v; return d.TryGetValue(key, out v) && v is int ? (int)v : none; }
        private static bool Yes(Dictionary<string, object> d, string key) { object v; return d.TryGetValue(key, out v) && v is bool && (bool)v; }
    }
}
