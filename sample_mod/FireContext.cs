using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    /// <summary>
    /// 开火函数的帮手：把传进来的那份字典包成好写的几个方法。只用 .NET 自带的类型，别的作者整份抄进自己的工程就能用。
    /// 目标可以是人的编号，也可以直接写 Aim（玩家点的那个）。别吞掉 NightRunStop 那种异常：框架靠它停住转个没完的循环。
    /// Helper for fire functions: wraps the dictionary you are given. Built-in .NET types only, so copy the whole file into your project.
    /// A target is a unit id, or Aim (what the player picked). Do not swallow exceptions around these calls: the game stops runaway loops with one.
    /// </summary>
    public sealed class FireContext
    {
        /// <summary>一发（或整下开一次）的结果 | What one shot (or one whole blast) did</summary>
        public struct Result
        {
            /// <summary>fired 打出、held 停火、dud 哑了、jammed 卡了、empty 空了、unreachable 打不到、done 这一下打完了 | fired, held back, dud, jammed, empty, unreachable, or done (no shots left in this pull)</summary>
            public string Fired;
            /// <summary>实际打的谁，−1 没有；掉了几点血 | Who it went to, -1 for nobody; HP lost</summary>
            public int At, Damage;
            public bool Hit, Down;
        }

        private readonly Dictionary<string, object> _c;
        public FireContext(Dictionary<string, object> c) { _c = c; }

        /// <summary>长夜照这把枪算的一下打几发 | Shots per action the game works out for this gun</summary>
        public int Shots { get { return (int)_c["shots"]; } }
        /// <summary>是在算预告还是真打。两边要做一样的动作，它只给写日志、记自己的统计用 | Forecast or the real shot. Do the same actions either way; use it only for your own logs or counters</summary>
        public bool Preview { get { return (bool)_c["preview"]; } }
        /// <summary>打法：bullets 一颗颗子弹，pellets 霰弹，shell 榴弹，under 下挂榴弹，barrels 几管。不是 bullets 的只能 FireWhole | Anything but bullets can only use FireWhole</summary>
        public string Shape { get { return (string)Gun["shape"]; } }
        /// <summary>id、hand、mode、loaded、rounds（每发扣几颗 | rounds per shot）、shape</summary>
        public Dictionary<string, object> Gun { get { return (Dictionary<string, object>)_c["gun"]; } }
        /// <summary>id、ours、x、y</summary>
        public Dictionary<string, object> Shooter { get { return (Dictionary<string, object>)_c["shooter"]; } }
        /// <summary>玩家点的目标：人（id）或格子（x、y）；点地的档另有 line | What the player picked: a unit (id) or a cell (x, y); ground modes also have line</summary>
        public Dictionary<string, object> Aim { get { return (Dictionary<string, object>)_c["aim"]; } }
        /// <summary>点地的档那条线的两头 from、to；没有是空 | Both ends of the line in ground modes, else null</summary>
        public Dictionary<string, object> Line { get { object v; return Aim.TryGetValue("line", out v) ? (Dictionary<string, object>)v : null; } }

        /// <summary>
        /// 扣一次扳机，打算打 n 发。返回这一下最多还能打几发。rounds 是每发扣几颗，0 照定义；plan 是每发打算打谁。
        /// Pull the trigger for n shots; returns how many you may fire. rounds = rounds per shot, 0 = as registered; plan = who each shot is meant for.
        /// </summary>
        public int Pull(int n, int rounds = 0, bool jam = true, int[] plan = null)
        {
            var a = new Dictionary<string, object> { { "n", n }, { "jam", jam } };
            if (rounds > 0) a["rounds"] = rounds;
            if (plan != null) a["plan"] = plan;
            return Num(Call("pull", a), "can", 0);
        }

        /// <summary>朝一个人打这一下的下一发，返回编号，结果用 Read 读 | Fire the next shot at someone; read what happened with Read</summary>
        public int Shoot(object target, int hitAdd = 0, int dmgPct = 100)
        {
            return Num(Call("shoot", new Dictionary<string, object> { { "target", target }, { "hit_add", hitAdd }, { "dmg_pct", dmgPct } }), "shot", -1);
        }

        /// <summary>照这把枪整下开一次：几管、霰弹、榴弹、下挂 | One whole blast: barrels, pellets, grenades, underbarrel</summary>
        public int FireWhole(object target) { return Num(Call("fire_whole", new Dictionary<string, object> { { "target", target } }), "shot", -1); }
        /// <summary>压地上一段，只有点地的档能用 | Fire along a line of cells, ground modes only</summary>
        public int FireLine(object from, object to) { return Num(Call("fire_line", new Dictionary<string, object> { { "from", from }, { "to", to } }), "shot", -1); }

        public Result Read(int shot)
        {
            Dictionary<string, object> d = Call("result", new Dictionary<string, object> { { "shot", shot } });
            object f;
            return new Result { Fired = d.TryGetValue("fired", out f) ? (string)f : "", At = Num(d, "at", -1), Damage = Num(d, "damage", 0), Hit = Yes(d, "hit"), Down = Yes(d, "down") };
        }

        /// <summary>掷一次，千分之 chance 是真。要随机只用它 | True chance times in a thousand. Use nothing else for randomness</summary>
        public bool Roll(int chance) { return Yes(Call("roll", new Dictionary<string, object> { { "chance", chance } }), "yes"); }
        /// <summary>枪没卡、子弹够打一发 | The gun works and has enough rounds for one shot</summary>
        public bool CanFireOnce(int rounds = 0) { return Yes(Call("can_fire_once", new Dictionary<string, object> { { "rounds", rounds } }), "yes"); }
        /// <summary>照扇射的排法，n 发各打谁 | Who n shots go to, spread the way Sweep does it</summary>
        public int[] SweepTargets(object target, int n) { return (int[])Call("sweep_targets", new Dictionary<string, object> { { "target", target }, { "n", n } })["targets"]; }
        /// <summary>现在战场上的每个人：id、ours、x、y、down、hp、armor、aiming | Everyone in the room right now</summary>
        public Dictionary<string, object>[] Look() { return (Dictionary<string, object>[])Call("look", new Dictionary<string, object>())["units"]; }
        /// <summary>
        /// 给这次开火打中过的人挂状态：stun 晕（turns 几回合）、bleed 流血，或者你用 register_state 登过的（vars 是要改的变量）。
        /// 没打中过的人挂不上，所以不用先看打没打中：直接写在 Shoot 后面，牌子上就列得出“命中后”。
        /// Only people hit by this action get it, so call it right after Shoot without checking: that way the hit card can list it. what: stun, bleed, or your own state.
        /// </summary>
        public bool Status(object target, string what, int turns = 1, Dictionary<string, object> vars = null)
        {
            var a = new Dictionary<string, object> { { "target", target }, { "what", what }, { "turns", turns } };
            if (vars != null) a["vars"] = vars;
            return Yes(Call("status", a), "ok");
        }
        /// <summary>在一格弄出声音，noise 是档位：1 传 3 格，2、3 传 6 格，4 起整间房 | Make a sound; noise is a level: 1 carries 3 tiles, 2 and 3 carry 6, 4 and up fills the room</summary>
        public void Sound(int x, int y, int noise) { Call("sound", new Dictionary<string, object> { { "x", x }, { "y", y }, { "noise", noise } }); }

        private Dictionary<string, object> Call(string name, Dictionary<string, object> args) { return ((Func<Dictionary<string, object>, Dictionary<string, object>>)_c[name])(args); }
        private static int Num(Dictionary<string, object> d, string key, int none) { object v; return d.TryGetValue(key, out v) && v is int ? (int)v : none; }
        private static bool Yes(Dictionary<string, object> d, string key) { object v; return d.TryGetValue(key, out v) && v is bool && (bool)v; }
    }
}
