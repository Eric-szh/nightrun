using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal sealed class PonderMove
    {
        internal readonly string Name;

        internal readonly bool Aimed;
        internal readonly Func<Battle, PonderStep, Unit, BattleAction> Make;
        internal PonderMove(string name, bool aimed, Func<Battle, PonderStep, Unit, BattleAction> make) { Name = name; Aimed = aimed; Make = make; }
    }


    internal static class PonderMoves
    {
        internal const string Button = "button:", Undo = "undo";
        internal static readonly string[] Clickable = { "reload", "ammo", "mode", "aim", "charge", "end_turn", Undo };

        private static readonly PonderMove[] All =
        {
            new PonderMove("shoot", true, (b, s, t) => BattleAction.Shoot(GunHand, t.Id)),
            new PonderMove("light", true, (b, s, t) => BattleAction.LightMelee(BladeHand(b), t.Id)),
            new PonderMove("heavy", true, (b, s, t) => BattleAction.Melee(BladeHand(b), t.Id)),
            new PonderMove("charge", true, (b, s, t) =>
            {
                List<BattleAction> to = b.ChargeActions(BladeHand(b), t);
                return s.Cell == null && to.Count > 0 ? to[0] : BattleAction.Charge(BladeHand(b), t.Id, s.Cell ?? b.Player.Pos);
            }),
            new PonderMove("reload", false, (b, s, t) => BattleAction.Reload(GunHand)),
            new PonderMove("ammo", false, (b, s, t) => BattleAction.Reload(GunHand, s.Rounds)),
            new PonderMove("mode", false, (b, s, t) => s.Mode == null ? BattleAction.SwitchMode(GunHand) : BattleAction.SetMode(GunHand, FireModes.NumberOf(s.Mode))),
            new PonderMove("aim", false, (b, s, t) => BattleAction.Aim(GunHand)),
            new PonderMove("move", false, (b, s, t) => BattleAction.Move(s.Cell ?? b.Player.Pos)),
            new PonderMove("end_turn", false, (b, s, t) => BattleAction.EndTurn()),
            new PonderMove("volley", true, (b, s, t) => BattleAction.Volley(GunHand, t.Id, t.Id)),
            new PonderMove("band", false, (b, s, t) => BattleAction.Band(GunHand, s.Cell ?? b.Player.Pos, s.Cell2 ?? s.Cell ?? b.Player.Pos)),
            new PonderMove("bolt", false, (b, s, t) => BattleAction.Bolt(GunHand)),
            new PonderMove(Undo, false, (b, s, t) => default(BattleAction)),
            new PonderMove("search", false, (b, s, t) => BattleAction.Search(Id(b.Containers.Find(x => x.Pos == At(b, s))))),
            new PonderMove("open", false, (b, s, t) => BattleAction.OpenDoor(Id(b.Doors.Find(x => x.Pos == At(b, s))))),
            new PonderMove("wire", false, (b, s, t) => BattleAction.Unlock(Id(b.Doors.Find(x => x.Pos == At(b, s))), false)),
            new PonderMove("crowbar", false, (b, s, t) => BattleAction.Unlock(Id(b.Doors.Find(x => x.Pos == At(b, s))), true)),
            new PonderMove("bandage", false, (b, s, t) => BattleAction.Use(ItemKind.BasicBandage)),
            new PonderMove("rescue", true, (b, s, t) => BattleAction.Rescue(t.Id, ItemKind.BasicBandage)),
            new PonderMove("give", true, (b, s, t) => BattleAction.Give(t.Id, ItemKind.Food)),
        };
        private static readonly PonderMove Press = new PonderMove(Button, false, (b, s, t) => BattleAction.Registered(s.What.Substring(Button.Length), Battle.HeroId, s.Cell ?? (t ?? b.Player).Pos, t != null ? t.Id : 0));

        internal static readonly string[] Names = Array.ConvertAll(All, m => m.Name);

        private static Pos At(Battle b, PonderStep s) { return s.Cell ?? b.Player.Pos; }

        private static int Id(Container c) { return c == null ? -1 : c.Id; }
        private static int Id(Door d) { return d == null ? -1 : d.Id; }

        internal static PonderMove Of(string name)
        {
            return name.StartsWith(Button, StringComparison.Ordinal) && name.Length > Button.Length ? Press : Array.Find(All, m => m.Name == name);
        }


        internal const int GunHand = 0;
        private static int BladeHand(Battle b) { HeldItem h = b.Player.Hands[GunHand]; return h != null && h.Weapon.IsGun ? 1 : 0; }
    }
}
