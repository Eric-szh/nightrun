using System;
using System.Collections.Generic;
using NightRunBuiltIn;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace YourMod
{
    /// <summary>
    /// 《附属模组指南》"射击模式"一页"常见做法"里的开火函数。没有登记，只供抄。
    /// The fire functions from "Common recipes" on the guide's Fire Modes page. Not registered; here to copy from.
    /// </summary>
    internal static class FireModeExamples
    {
        // [two_shots]
        private static void TwoShots(Row raw)
        {
            var x = new FireContext(raw);
            int can = x.Pull(x.Shots);                       // 扣扳机，返回能打几发 | Pull the trigger; returns how many you may fire
            for (int i = 0; i < can; i++) x.Shoot(x.Aim);    // 都打玩家点的那个人 | All at the person the player picked
        }
        // [/two_shots]

        internal static void Register()
        {
            // [two_shots_mode]
            var mode = ModHelper.Lookup<Action<string, string, Row, Action<Row>>>("nightrun", "register_fire_mode");
            if (mode == null) return;                            // 没装长夜，或者版本低于 0.3.7 | The Long Night is missing or older than 0.3.7
            mode("yourmod", "yourmod.two_shots", new Row
            {
                { "name_key", "yourmod.two_shots" },             // 名字，字表里的键 | Name: a localization key
                { "tip_key", "yourmod.two_shots_tip" },          // 指着按钮时的说明，字表里的键 | Button tooltip: a localization key
                { "icon", "tap" },                               // 按钮图标：Textures/Items/tap.png | Button icon: Textures/Items/tap.png
                { "ap", 2 },                                     // 花 2 点行动点 | Costs 2 AP
                { "fixed_shots", 2 },                            // 打 2 发 | Fires 2 shots
            }, TwoShots);
            // [/two_shots_mode]

            // [two_shots_gun]
            var gun = ModHelper.Lookup<Action<string, Row>>("nightrun", "register_gun");
            gun("yourmod.rifle", new Row
            {
                { "source", "yourmod" },
                { "modes", new[] { "Single", "yourmod.two_shots" } },    // 单发、你的这一档；连发总有，不用写 | Single and your mode; Burst is always there
            });
            // [/two_shots_gun]
        }

        // [stop_when_down]
        private static void StopWhenDown(Row raw)
        {
            var x = new FireContext(raw);
            int can = x.Pull(x.Shots);
            for (int i = 0; i < can; i++)
                if (x.Read(x.Shoot(x.Aim)).Down) return;     // 倒了就停，没打的子弹自动退回弹匣 | Stop when down; unfired rounds go back to the magazine
        }
        // [/stop_when_down]

        // [careful_shot]
        private static void CarefulShot(Row raw)
        {
            var x = new FireContext(raw);
            if (x.Pull(1) > 0) x.Shoot(x.Aim, 15, 150);      // 命中加 15 个百分点，伤害乘 150% | +15 points to hit, 150% damage
        }
        // [/careful_shot]

        // [stun_shot]
        private static void StunShot(Row raw)
        {
            var x = new FireContext(raw);
            if (x.Pull(1) == 0) return;
            x.Shoot(x.Aim);
            x.Status(x.Aim, "stun", 1);                      // 没打中就挂不上，不用先判断 | Does nothing on a miss, so no check is needed
        }
        // [/stun_shot]

        // [maybe_more]
        private static void MaybeMore(Row raw)
        {
            var x = new FireContext(raw);
            if (x.Pull(1) == 0) return;
            x.Shoot(x.Aim);
            if (x.Roll(300) && x.Pull(1) > 0) x.Shoot(x.Aim);   // 千分之 300，就是 30% | 300 in a thousand, which is 30%
        }
        // [/maybe_more]

        // [two_people]
        private static void TwoPeople(Row raw)
        {
            var x = new FireContext(raw);
            int[] who = x.SweepTargets(x.Aim, x.Shots);      // 照“扫射”的办法，排好每一发打谁 | Who each shot goes to, spread the way Sweep does it
            int can = x.Pull(x.Shots, plan: who);
            for (int i = 0; i < can; i++) x.Shoot(who[i]);
        }
        // [/two_people]

        // [ground_line]
        private static void GroundLine(Row raw)
        {
            var x = new FireContext(raw);
            if (x.Line != null) x.FireLine(x.Line["from"], x.Line["to"]);
        }
        // [/ground_line]

        // [any_gun]
        private static void AnyGun(Row raw)
        {
            var x = new FireContext(raw);
            if (x.Shape != "bullets") { x.FireWhole(x.Aim); return; }    // 霰弹枪整下开一次 | Shotguns fire as a whole
            int can = x.Pull(x.Shots);
            for (int i = 0; i < can; i++) x.Shoot(x.Aim);
        }
        // [/any_gun]

        /// <summary>规则检查用：名字对函数 | For tests: name to function</summary>
        internal static readonly Dictionary<string, Action<Row>> All = new Dictionary<string, Action<Row>>
        {
            { "two_shots", TwoShots }, { "stop_when_down", StopWhenDown }, { "careful_shot", CarefulShot }, { "stun_shot", StunShot },
            { "maybe_more", MaybeMore }, { "two_people", TwoPeople }, { "ground_line", GroundLine }, { "any_gun", AnyGun },
        };
    }
}
