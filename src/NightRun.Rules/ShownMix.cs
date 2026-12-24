using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    [Flags]
    public enum ShowPart
    {
        None = 0,

        Down = 1,

        Gone = 2,

        Smoke = 4,

        Stun = 8
    }


    [Flags]
    public enum OutsidePart
    {
        None = 0,

        Hands = 1,

        Armor = 2,

        Chase = 4,

        Bag = 8
    }





    public sealed class ShownMix
    {
        private readonly List<KeyValuePair<int, ShowPart>> _late = new List<KeyValuePair<int, ShowPart>>();
        private OutsidePart _outside;

        public bool Any { get { return _late.Count > 0 || _outside != OutsidePart.None; } }


        public OutsidePart Said { get { return _outside; } }


        public IReadOnlyList<KeyValuePair<int, ShowPart>> Waiting { get { return _late; } }

        public void Clear()
        {
            _late.Clear();
            _outside = OutsidePart.None;
        }


        public void Later(int ev, ShowPart part) { _late.Add(new KeyValuePair<int, ShowPart>(ev, part)); }


        public void Landed(int ev) { _late.RemoveAll(x => x.Key == ev); }

        public void Outside(OutsidePart part) { _outside |= part; }


        public Battle Over(ShownTape tape, Battle frame, Battle truth)
        {
            if (!Any) return frame;
            Battle f = ShownTape.Own(frame);
            for (int i = _late.Count - 1; i >= 0; i--)
            {
                ShowPart part = _late[i].Value;
                int ev = _late[i].Key;
                tape.Changed(ev).Put(f, false, c => IsLate(c, part));
                if (Has(part, ShowPart.Down)) KeepUp(tape, f, truth.Events[ev], ev);
            }
            PutOutside(f, truth);
            return f;
        }





        private static void KeepUp(ShownTape tape, Battle f, BattleEvent down, int ev)
        {
            if (down.Type != EventType.UnitDown) return;
            ShownDiff.Keep(tape.At(ev - 1), f, down.UnitId, "Down", "Body", "Surrendered");
        }


        public Battle Before(Battle start, Battle truth)
        {
            if (_outside == OutsidePart.None) return start;
            Battle f = ShownTape.Own(start);
            PutOutside(f, truth);
            return f;
        }

        private void PutOutside(Battle f, Battle truth)
        {
            if (_outside == OutsidePart.None) return;
            OutsidePart part = _outside;
            int you = truth.Player.Id;
            ShownDiff.Between(f, truth).Put(f, true, c => IsOutside(c, part, you));
        }

        private static bool Has(ShowPart all, ShowPart one) { return (all & one) != 0; }
        private static bool Has(OutsidePart all, OutsidePart one) { return (all & one) != 0; }

        private static bool IsLate(ShownDiff.Change c, ShowPart part)
        {
            string key = c.Path[0];
            if (c.Section == "map") return Has(part, ShowPart.Smoke) && key == "Smoke";
            if (c.UnitId < 0) return false;
            switch (key)
            {
                case "Down": case "Body": return Has(part, ShowPart.Down | ShowPart.Gone);
                case "Escaped": return Has(part, ShowPart.Gone);
                case "StunTurns": case "Intent": return Has(part, ShowPart.Stun);
                default: return false;
            }
        }

        private static bool IsOutside(ShownDiff.Change c, OutsidePart part, int you)
        {
            string key = c.Path[0];
            if (c.Section == "b")
                return Has(part, OutsidePart.Chase) && (key == "ChaseWaiting" || key == "ChaseRounds" || key == "RadioId1" || key == "RadioCount")
                    || Has(part, OutsidePart.Bag) && (key == "HasCrowbar" || key == "HasWire" || key == "HasWireCutter")
                    || Has(part, OutsidePart.Armor) && (key == "MaskDur1" || key == "_masked");
            if (c.UnitId != you) return false;
            if (key == "Hands") return Has(part, OutsidePart.Hands);
            if (key == "Items" || key == "UsesLeft" || key == "Ammo" || key == "Cells" || key == "LaserPen" || key == "Fabrics" || key == "FabricPcts" || key == "Keys" || key == "Grenades25By") return Has(part, OutsidePart.Bag);

            bool worn = key.StartsWith("Kit", StringComparison.Ordinal) || key.StartsWith("Utility", StringComparison.Ordinal) || key == "Armor" || key == "ArmorWeight" || key == "Passives";
            return worn && Has(part, OutsidePart.Armor);
        }
    }
}
