using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class SitePeopleDef
    {
        public readonly SitePeople Id;

        internal readonly Action<Battle, RoomSetup> Locals;

        internal readonly Func<Battle, int, Pos, bool, int, Unit> Grunt;

        internal SitePeopleDef(SitePeople id, Action<Battle, RoomSetup> locals, Func<Battle, int, Pos, bool, int, Unit> grunt) { Id = id; Locals = locals; Grunt = grunt; }
    }


    public static class SitePeopleDefs
    {
        private static readonly char[] GruntGuns = { Merc.PistolChar, Merc.SmgChar, Merc.RifleChar };

        public static readonly SitePeopleDef[] All =
        {

            new SitePeopleDef(SitePeople.Rats, (b, s) => { }, null),
            new SitePeopleDef(SitePeople.Scavengers, (b, s) => { }, (b, id, at, gun, i) => Enemies.Scavenger(id, at, b.Cfg, false)),
            new SitePeopleDef(SitePeople.Thieves, (b, s) => b.LocalsThieves(),
                (b, id, at, gun, i) => gun ? b.DenGunThief(id, at, Enemies.Nestfire(b.Cfg, b.Guns)) : i % 2 == 0 ? Enemies.Thief(id, at, b.Cfg) : Enemies.KnifeThief(id, at, b.Cfg)),
            new SitePeopleDef(SitePeople.Cartel, (b, s) => b.LocalsCartel(),
                (b, id, at, gun, i) => Cartel.Soldier(id, at, b.Cfg, gun, b.Rng, b.GunSeedFor(id), b.Firepower, guns: b.Guns)),
            new SitePeopleDef(SitePeople.Mercs, (b, s) => b.LocalsMercs(s.Map),
                (b, id, at, gun, i) => Merc.Soldier(id, at, b.Cfg, gun ? GruntGuns[(int)(b.GunSeedFor(id) % (ulong)GruntGuns.Length)] : Merc.MeleeChar, b.Rng, b.GunSeedFor(id), 0, b.Guns)),
        };


        public static SitePeopleDef Of(SitePeople p)
        {
            foreach (SitePeopleDef d in All) if (d.Id == p) return d;
            throw new ArgumentException("地点里的人（" + p + "）没在 SitePeopleDefs 登记");
        }
    }
}
