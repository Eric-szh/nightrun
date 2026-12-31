using System.Collections.Generic;

namespace NightRun.Rules
{




    public static class ShotDrill
    {
        private static readonly string[] Map = { ".......", ".......", "P..t...", ".......", "......." };
        private static readonly HashSet<string> Done = new HashSet<string>();


        public static void Once(Battle b, int hand, bool volley)
        {
            WeaponSpec gun = b.MyHand(hand).Weapon;
            string way = volley ? "volley" : b.ModeOf(gun).Mode + "|" + gun.Shotgun;
            if (Done.Contains(way)) return;
            Unit him;
            RoomRecorder rec;
            Battle room = Open(b, out him, out rec);
            bool shot = rec.Apply(room, volley ? BattleAction.Volley(hand, him.Id, him.Id)
                : gun.Shotgun || gun.FiresGrenade ? BattleAction.ShootAt(hand, him.Pos) : BattleAction.Shoot(hand, him.Id));
            new ShownOrder(room, 0);
            if (shot) Done.Add(way);
        }


        public static void Cut(Battle b, int hand)
        {
            if (!Done.Add("cut")) return;
            Unit him;
            RoomRecorder rec;
            Battle room = Open(b, out him, out rec);
            rec.Apply(room, BattleAction.Charge(hand, him.Id, new Pos(him.Pos.X - 1, him.Pos.Y)));
            int hit;
            new ShownOrder(room, 0).ChargeAt(out hit);
            for (int i = 0; i < 8 && !him.Down; i++) { him.Hp = 1; rec.Apply(room, BattleAction.Melee(hand, him.Id)); }
            new ShownOrder(room, 0);
        }

        private static Battle Open(Battle b, out Unit him, out RoomRecorder rec)
        {
            var lo = new Loadout { Left = Full(b.MyHand(0)), Right = Full(b.MyHand(1)) };
            Battle room = SmallRoom.Open(Map, lo, GunBook.Trial(b.Cfg), 1);
            him = room.Units.Find(u => !u.IsAlly);
            room.Player.AP = 30;
            rec = RoomRecorder.Start(room, new RoomSetup { Map = Map, Loadout = lo }, 1);
            return room;
        }

        private static HeldItem Full(HeldItem held)
        {
            if (held == null) return null;
            HeldItem h = held.Clone();
            h.Weapon = held.Weapon.Clone();
            return h;
        }
    }
}
