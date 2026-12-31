using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal static partial class BattleView
    {

        private struct Picture { public string Key, Own; public Color? Tint; public bool Flip; }


        private static readonly Dictionary<int, string> _lookKey = new Dictionary<int, string>();

        private static readonly Dictionary<int, string> _drawnKey = new Dictionary<int, string>();


        internal static string DrawnKey(int id) { string k; return _drawnKey.TryGetValue(id, out k) ? k : null; }

        private static Picture PictureOf(Unit u, bool down)
        {
            if (down) return new Picture { Key = IsMate(u) ? MateBody(u) : BodyKey(u) };
            bool hero = u.Id == Battle.HeroId, mate = IsMate(u), rat = IsRat(u);

            string key = hero ? "nr_player" : mate ? "nr_ally" : rat ? (u.Def.Basis == EnemyDefs.MeatRat && Art.Get(MeatRatKey) != null ? MeatRatKey : "nr_rat") : IsScav(u) ? "nr_scav" : "nr_thief";



            if (!u.IsAlly && u.Def.IsThief && Battle.HoldsGun(u) && Art.Get("nr_thief_gun") != null) key = "nr_thief_gun";
            else if (!u.IsAlly && u.Def.Basis == EnemyDefs.KnifeThief && Art.Get("nr_thief_blade") != null) key = "nr_thief_blade";

            else if (!u.IsAlly && IsScav(u) && u.Gun2 != null && u.Gun2.Weapon != null && Art.Get(ScavDualKey) != null) key = ScavDualKey;

            if (!u.IsAlly && u.Def.IsCartel) key = Art.Get("nr_cartel") != null ? "nr_cartel" : "nr_thief";
            _lookKey[u.Id] = key;
            string own = FoePicture(u);
            if (own != null) key = own;
            Color? tint = null;
            if (!u.IsAlly && u.Def.IsThief && own == null && Art.Get(key) == null && Art.Get("nr_scav") != null)
            {
                key = "nr_scav";
                tint = Battle.HoldsGun(u) ? ThiefGunTint : ThiefTint;
            }

            bool flip = ShownFacing(u) == Dir.Left;
            if (tint == null) key = FacingKey(u, key, ref flip);
            _drawnKey[u.Id] = key;
            return new Picture { Key = key, Own = own, Tint = tint, Flip = flip };
        }





        private static string FacingKey(Unit u, string key, ref bool flip)
        {
            if ((u.IsAlly && FoePicture(u) == null) || u.Down || IsRat(u) && FoePicture(u) == null) return key;
            Dir d = ShownFacing(u);
            if (d != Dir.Up && d != Dir.Down) return key;
            string k = key + (d == Dir.Up ? "_up" : "_down");
            if (Art.Get(k) == null) return key;
            flip = false;
            return k;
        }


        private static string MateBody(Unit u)
        {
            string own = AllyPicture(u);
            return own != null && Art.Get(own + "_body") != null ? own + "_body" : null;
        }






        private static string BodyKey(Unit u)
        {
            string key = null, own = FoePicture(u);
            if (own != null && Art.Get(own + "_body") != null) return own + "_body";
            if (u.Def.IsThief)
            {
                string look;
                if (!_lookKey.TryGetValue(u.Id, out look))
                    look = Battle.HoldsGun(u) ? "nr_thief_gun" : u.Def.Basis == EnemyDefs.KnifeThief ? "nr_thief_blade" : "nr_thief";
                key = look == "nr_thief_gun" ? "nr_thief_body_gun" : look == "nr_thief_blade" ? "nr_thief_body_blade" : "nr_thief_body";
            }
            else if (u.Def.IsCartel) key = "nr_cartel_body";
            else if (u.Def.Family == EnemyFamily.Merc) key = MercPlated(u) ? "nr_mercplate_body" : "nr_merc_body";

            if (u.ThrewDown && key != null)
            {
                string bare = (key == "nr_thief_body" ? "nr_thief_body_blade" : key) + "_bare";
                if (Art.Get(bare) != null) return bare;
            }
            return key != null && Art.Get(key) != null ? key : "nr_body";
        }

#if !NR_RELEASE

        internal static string DevBodyKey(Unit u) { return PictureOf(u, true).Key; }
#endif
    }
}
