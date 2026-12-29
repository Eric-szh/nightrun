using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public enum ShownItem
    {

        Ap,

        Stamina,

        Hit,

        HitRow,

        Crit,

        Jam,

        Damage,

        Alert,

        AlertLo,

        AlertHi,

        ApLeft,

        Cells,

        Count,

        Distance,

        Shots,

        Durability,

        Why,

        Rule,
    }

#if !NR_RELEASE

    [Flags]
    public enum QuoteRow
    {
        None = 0,

        Hit = 1,

        Jam = 2,

        Damage = 4,

        Who = 8,

        Walk = 16,

        Odds = 32,

        Gun = Hit | Jam | Damage | Who,
        Blade = Hit | Damage | Who,
        Sure = Damage | Who,
    }








    public static class QuoteRows
    {
        public static readonly Dictionary<ActionType, QuoteRow> Table = new Dictionary<ActionType, QuoteRow>
        {
            { ActionType.Move, QuoteRow.Walk },
            { ActionType.Charge, QuoteRow.Blade | QuoteRow.Walk },
            { ActionType.Shoot, QuoteRow.Gun },
            { ActionType.ShootAt, QuoteRow.Gun },
            { ActionType.Band, QuoteRow.Gun },
            { ActionType.Melee, QuoteRow.Blade },
            { ActionType.LightMelee, QuoteRow.Blade },
            { ActionType.KnockMelee, QuoteRow.Blade },
            { ActionType.PowerShock, QuoteRow.Blade },
            { ActionType.Zap, QuoteRow.Blade },
            { ActionType.Aim, QuoteRow.None },
            { ActionType.Reload, QuoteRow.None },
            { ActionType.CellIn, QuoteRow.None },
            { ActionType.ClearJam, QuoteRow.None },
            { ActionType.Bolt, QuoteRow.None },
            { ActionType.FixArmor, QuoteRow.None },
            { ActionType.UseItem, QuoteRow.None },
            { ActionType.Pour, QuoteRow.Sure },
            { ActionType.Search, QuoteRow.None },
            { ActionType.OpenDoor, QuoteRow.None },
            { ActionType.Unlock, QuoteRow.Odds },
            { ActionType.SwipeCard, QuoteRow.None },
            { ActionType.TipShelf, QuoteRow.Sure },
            { ActionType.Popper, QuoteRow.Sure },
            { ActionType.CandyCane, QuoteRow.Sure },
            { ActionType.OpenGift, QuoteRow.None },
            { ActionType.TakeApart, QuoteRow.None },
            { ActionType.PryBox, QuoteRow.Odds },
            { ActionType.BashShutter, QuoteRow.None },
            { ActionType.ShootShutter, QuoteRow.None },
            { ActionType.TakeGateCard, QuoteRow.None },
            { ActionType.Give, QuoteRow.None },
            { ActionType.Rescue, QuoteRow.None },
            { ActionType.Leave, QuoteRow.None },
            { ActionType.Shed, QuoteRow.None },
            { ActionType.FoesDecide, QuoteRow.None },
            { ActionType.EndTurn, QuoteRow.None },
            { ActionType.Equip, QuoteRow.None },
            { ActionType.Throw, QuoteRow.Blade | QuoteRow.Odds },
            { ActionType.CutAlarm, QuoteRow.None },
            { ActionType.Eat, QuoteRow.None },
            { ActionType.Drink, QuoteRow.Odds },
            { ActionType.Ingest, QuoteRow.None },
            { ActionType.Watch, QuoteRow.None },
            { ActionType.Snipe, QuoteRow.None },
            { ActionType.Laser, QuoteRow.None },
            { ActionType.Retaliate, QuoteRow.None },
            { ActionType.SetTrap, QuoteRow.None },
            { ActionType.TakeTrap, QuoteRow.None },
            { ActionType.Dazzle, QuoteRow.None },
            { ActionType.Volley, QuoteRow.Gun },
            { ActionType.TwinStrike, QuoteRow.Blade },
            { ActionType.Cqb, QuoteRow.Gun },
            { ActionType.Pry, QuoteRow.Sure },
            { ActionType.HandShot, QuoteRow.Blade },
            { ActionType.Breathe, QuoteRow.None },
            { ActionType.Guard, QuoteRow.None },
            { ActionType.Sprint, QuoteRow.None },
            { ActionType.FireMode, QuoteRow.None },
            { ActionType.SetPart, QuoteRow.None },
            { ActionType.PressSwitch, QuoteRow.None },
            { ActionType.Registered, QuoteRow.None },
        };


        private static readonly ShownItem[] Cost = { ShownItem.Ap, ShownItem.Stamina, ShownItem.Why, ShownItem.Cells, ShownItem.Count };
        private static readonly ShownItem[] ApOnly = { ShownItem.Ap };
        private static readonly ShownItem[] WhyOnly = { ShownItem.Why, ShownItem.Ap, ShownItem.Stamina, ShownItem.Cells, ShownItem.Count };


        public static readonly Dictionary<ActionType, ShownItem[]> Shows = new Dictionary<ActionType, ShownItem[]>
        {
            { ActionType.Move, new[] { ShownItem.ApLeft, ShownItem.Cells, ShownItem.Hit } },
            { ActionType.Charge, new[] { ShownItem.Hit, ShownItem.Damage, ShownItem.Ap, ShownItem.Stamina } },
            { ActionType.Shoot, new[] { ShownItem.Hit, ShownItem.Damage, ShownItem.Jam, ShownItem.Durability } },
            { ActionType.Melee, new[] { ShownItem.Hit, ShownItem.Damage, ShownItem.Ap } },
            { ActionType.Zap, new[] { ShownItem.Hit, ShownItem.Ap } },
            { ActionType.Reload, ApOnly },
            { ActionType.CellIn, ApOnly },
            { ActionType.Breathe, ApOnly },
            { ActionType.Eat, ApOnly },
            { ActionType.Drink, ApOnly },
            { ActionType.Ingest, ApOnly },
            { ActionType.Equip, ApOnly },
            { ActionType.UseItem, ApOnly },
        };


        public static readonly Dictionary<ActionType, ShownItem[]> Also = new Dictionary<ActionType, ShownItem[]>
        {
            { ActionType.Move, new[] { ShownItem.Ap, ShownItem.Alert, ShownItem.AlertLo, ShownItem.AlertHi, ShownItem.Count, ShownItem.HitRow, ShownItem.Damage, ShownItem.Why, ShownItem.Stamina, ShownItem.Cells } },
            { ActionType.Charge, new[] { ShownItem.HitRow, ShownItem.Crit, ShownItem.Alert, ShownItem.AlertLo, ShownItem.AlertHi, ShownItem.Count, ShownItem.Why, ShownItem.Cells, ShownItem.Damage } },
            { ActionType.Shoot, new[] { ShownItem.Shots, ShownItem.HitRow, ShownItem.Crit, ShownItem.Count, ShownItem.Why, ShownItem.Ap, ShownItem.Stamina, ShownItem.Cells } },
            { ActionType.Melee, new[] { ShownItem.Crit, ShownItem.HitRow, ShownItem.Why, ShownItem.Stamina, ShownItem.Count, ShownItem.Cells } },
            { ActionType.Zap, new[] { ShownItem.Distance, ShownItem.Why, ShownItem.Cells, ShownItem.Count } },
            { ActionType.Reload, WhyOnly },
            { ActionType.CellIn, WhyOnly },
            { ActionType.ClearJam, new[] { ShownItem.Ap, ShownItem.Why } },
            { ActionType.Watch, Cost },
            { ActionType.Retaliate, Cost },
            { ActionType.Guard, Cost },
            { ActionType.Dazzle, Cost },
            { ActionType.Pry, Cost },
            { ActionType.Laser, Cost },
            { ActionType.Volley, Cost },
            { ActionType.TwinStrike, Cost },
            { ActionType.Cqb, Cost },
            { ActionType.Sprint, Cost },
            { ActionType.HandShot, Cost },
            { ActionType.LightMelee, Cost },
            { ActionType.KnockMelee, Cost },
            { ActionType.PowerShock, Cost },
            { ActionType.FixArmor, Cost },
            { ActionType.Breathe, Cost },
            { ActionType.SetTrap, Cost },
            { ActionType.TakeTrap, Cost },
            { ActionType.Eat, WhyOnly },
            { ActionType.Drink, WhyOnly },
            { ActionType.Ingest, WhyOnly },
            { ActionType.Equip, WhyOnly },
            { ActionType.UseItem, WhyOnly },
        };
    }
#endif
}
