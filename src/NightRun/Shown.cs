using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRun
{












    internal static class Shown
    {

        internal struct Arg
        {
            public ShownItem Item;
            public int Value;
            public string Text;
            public string Tag;
            public int On;
            public override string ToString() { return Text ?? Value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        }

        public static Arg A(ShownItem item, int value, string text = null, string tag = null, int on = -1)
        {
            return new Arg { Item = item, Value = value, Text = text, Tag = tag, On = on };
        }


        public static string T(string key, params object[] args)
        {
            return Loc.T(key, Plain(key, args));
        }


        public static string TN(string key, long n, params object[] args)
        {
            return Loc.TN(key, n, Plain(key, args));
        }

        private static object[] Plain(string key, object[] args)
        {
            object[] plain = new object[args.Length];
#if !NR_RELEASE
            ShownItem?[] slots = new ShownItem?[args.Length];
            int puts = 0;
#endif
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] is Arg)
                {
                    Arg g = (Arg)args[i];
                    plain[i] = g.ToString();
#if !NR_RELEASE
                    slots[i] = g.Item;
                    puts++;
                    Add(g);
#endif
                }
                else plain[i] = args[i];
            }
#if !NR_RELEASE
            if (puts > 0 && _on) Cur().Slots.Add(new Slot { Key = key, Items = slots });
#endif
            return plain;
        }


        public static int Put(ShownItem item, int value, string text = null, string tag = null, int on = -1)
        {
#if !NR_RELEASE
            Add(new Arg { Item = item, Value = value, Text = text, Tag = tag, On = on });
#endif
            return value;
        }


        public static int Put(string box, BattleAction a, ShownItem item, int value)
        {
#if !NR_RELEASE
            if (_open == null || _open.Name != box) Open(box, a);
#endif
            return Put(item, value);
        }





        public static string Line(string key, ShownItem item, int value)
        {
            string s = Loc.T(key, Put(item, value));
#if !NR_RELEASE
            Seal(s);
#endif
            return s;
        }


        public static string Fixed(string s)
        {
#if !NR_RELEASE
            if (_on && !string.IsNullOrEmpty(s))
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(System.Text.RegularExpressions.Regex.Replace(s, "<[^>]*>", ""), @"\d+"))
                    Add(new Arg { Item = ShownItem.Rule, Value = int.Parse(m.Value), Tag = "fixed" });
#endif
            return s;
        }


        public static string Name(string name)
        {
#if !NR_RELEASE
            if (!string.IsNullOrEmpty(name) && _on && !Names.Contains(name)) Names.Add(name);
#endif
            return name;
        }


        public static void Open(string box, BattleAction a, int hand = -1)
        {
#if !NR_RELEASE
            if (!_on) return;
            _open = new Box { Name = box, HasAct = true, Act = a, Hand = hand };
            Boxes.Add(_open);
#endif
        }





        public static void OpenKept(string box, BattleAction a, int hand = -1)
        {
#if !NR_RELEASE
            if (!_on) return;
            Open(box, a, hand);
            Kept.Add(_open);
#endif
        }


        public static void Open(string box)
        {
#if !NR_RELEASE
            if (!_on) return;
            _open = new Box { Name = box };
            Boxes.Add(_open);
#endif
        }


        public static void Seal(Transform layer, int from)
        {
#if !NR_RELEASE
            if (!_on || layer == null) return;
            if (_open == null && from >= layer.childCount) return;
            Box b = Cur();
            for (int i = from; i < layer.childCount; i++)
                foreach (TMP_Text t in layer.GetChild(i).GetComponentsInChildren<TMP_Text>(true)) b.Texts.Add(t);
            _open = null;
#endif
        }


        public static void Seal(string text)
        {
#if !NR_RELEASE
            if (!_on) return;
            Cur().Plain.Add(text ?? "");
            _open = null;
#endif
        }


        public static void Reset()
        {
#if !NR_RELEASE
            Boxes.Clear();
            Names.Clear();
            _open = null;
#endif
        }

#if !NR_RELEASE

        internal sealed class Slot
        {
            public string Key;
            public ShownItem?[] Items;
        }


        internal static readonly List<Box> Kept = new List<Box>();

        internal sealed class Box
        {
            public string Name;
            public bool HasAct;
            public BattleAction Act;
            public int Hand = -1;
            public readonly List<Arg> Puts = new List<Arg>();
            public readonly List<Slot> Slots = new List<Slot>();
            public readonly List<TMP_Text> Texts = new List<TMP_Text>();
            public readonly List<string> Plain = new List<string>();
        }


        internal static bool _on;

        internal static readonly List<Box> Boxes = new List<Box>();

        internal static readonly List<string> Names = new List<string>();
        private static Box _open;


        private static Box Cur()
        {
            if (_open == null)
            {
                _open = new Box { Name = "（没开框）" };
                Boxes.Add(_open);
            }
            return _open;
        }

        private static void Add(Arg g)
        {
            if (!_on) return;
            Cur().Puts.Add(g);
        }





        internal static readonly Dictionary<string, ShownItem?[]> Slots = new Dictionary<string, ShownItem?[]>
        {
            { "nightrun.battle.badge_damage_shots", new ShownItem?[] { ShownItem.Damage, ShownItem.Shots } },
            { "nightrun.part.row_hit", new ShownItem?[] { null, ShownItem.HitRow, ShownItem.Damage } },
            { "nightrun.battle.jam_rate_care", new ShownItem?[] { ShownItem.Jam, ShownItem.Durability, null } },
            { "nightrun.battle.mp_taken_hit", new ShownItem?[] { null, ShownItem.Hit, ShownItem.Damage } },
            { "nightrun.battle.mp_alert_full", new ShownItem?[] { ShownItem.Alert, null, ShownItem.Count, ShownItem.Count } },
            { "nightrun.battle.mp_alert_suspect", new ShownItem?[] { ShownItem.Alert, null, ShownItem.Count, ShownItem.Count } },
            { "nightrun.battle.row_crit", new ShownItem?[] { ShownItem.Crit, ShownItem.HitRow, ShownItem.HitRow, null } },
            { "nightrun.battle.badge_charge_cell", new ShownItem?[] { ShownItem.Ap, ShownItem.Stamina } },
            { "nightrun.battle.badge_charge_confirm", new ShownItem?[] { ShownItem.Ap, ShownItem.Stamina } },
            { "nightrun.battle.badge_charge_pick", new ShownItem?[] { ShownItem.Ap, ShownItem.Stamina } },
            { "nightrun.skill.watch_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Rule, ShownItem.Stamina } },
            { "nightrun.skill.watch_tip_8x", new ShownItem?[] { ShownItem.Ap, ShownItem.Rule, ShownItem.Stamina, ShownItem.Stamina } },
            { "nightrun.skill.retaliate_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Stamina } },
            { "nightrun.skill.retaliate_slot_tip", new ShownItem?[] { ShownItem.Ap, null, ShownItem.Stamina } },
            { "nightrun.skill.dazzle_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Rule, ShownItem.Rule, ShownItem.Rule, ShownItem.Stamina } },
            { "nightrun.skill.pry_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Stamina, ShownItem.Rule, ShownItem.Rule } },
            { "nightrun.skill.volley_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Stamina, ShownItem.Rule, ShownItem.Rule } },
            { "nightrun.skill.volley_tip_plain", new ShownItem?[] { ShownItem.Ap, ShownItem.Stamina, ShownItem.Rule } },
            { "nightrun.skill.twin_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Stamina } },
            { "nightrun.skill.cqb_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Stamina, ShownItem.Rule, ShownItem.Rule, ShownItem.Rule } },
            { "nightrun.skill.breathe_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Rule, ShownItem.Rule, ShownItem.Rule } },
            { "nightrun.skill.breathe_tip_plain", new ShownItem?[] { ShownItem.Ap, ShownItem.Rule } },
            { "nightrun.skill.sprint_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Stamina, ShownItem.Rule } },
            { "nightrun.skill.hand_shot_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Rule, ShownItem.Rule } },
            { "nightrun.skill.laser_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Stamina, ShownItem.Rule, ShownItem.Rule } },
            { "nightrun.skill.light_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Stamina, ShownItem.Rule, ShownItem.Rule } },
            { "nightrun.skill.knock_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Stamina, ShownItem.Rule } },
            { "nightrun.skill.power_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Stamina, ShownItem.Rule, ShownItem.Rule } },
            { "nightrun.skill.guard_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Rule, ShownItem.Rule } },
            { "nightrun.skill.guard_slot_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Rule, ShownItem.Rule } },
            { "nightrun.skill.set_trap_tip", new ShownItem?[] { ShownItem.Ap, ShownItem.Rule } },
            { "nightrun.skill.why_stamina", new ShownItem?[] { null, ShownItem.Stamina, ShownItem.Rule } },
            { "nightrun.battle.reload_ap", new ShownItem?[] { ShownItem.Ap, ShownItem.Rule } },
        };
#endif
    }
}
