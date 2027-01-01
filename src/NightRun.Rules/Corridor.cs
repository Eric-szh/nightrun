using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public sealed class CorridorDef
    {
        public string Slug;
        public string Name;
        public string[] Map;

        public int[][] Sneak;

        public int[][] Fight;

        public int[][] Talk;

        public int[] Pass;
    }


    public sealed class CorridorVisit
    {
        public AmbushKind Kind;
        public CorridorRoom Room;
        public RouteNode Node;
    }


    public sealed class CorridorRoom
    {
        public string SiteId;
        public int Index;
        public CorridorDef Def;
        public AmbushKind Kind;
        public int People;
        public bool FromRight;

        public int Pack;
        public RoomLayout Layout;

        public bool Ambush;

        public int Gate = -1;
    }










    public static class Corridors
    {

        public static CorridorDef[] For(string siteId)
        {
            SiteDef site = Sites.ById(siteId);
            return site != null && site.Ambush.Rooms.Length > 0 ? site.Ambush.Rooms : null;
        }





        public static string SegZone(Route r, int a, int b)
        {
            string from = a >= 0 ? r.Nodes[a].Zone : null;
            if (ZonePacks(r.SiteId, from) != null) return from;
            return b >= 0 ? r.Nodes[b].Zone : from;
        }





        public static CorridorRoom Caught(Route r, string siteId, int a, int b, AmbushScore s, Rng rng, RulesConfig c, out double[] probs, AmbushKind? force = null, int? pack = null)
        {
            string zone = SegZone(r, a, b);
            AmbushKind kind = RouteNet.PickKind(siteId, s, rng, c, out probs, zone);
            if (force.HasValue && Has(siteId, force.Value, zone)) kind = force.Value;
            return Roll(siteId, kind, rng, c, zone, pack);
        }


        private static string[] ZonePacks(string siteId, string zone)
        {
            SiteZone z = Sites.ZoneById(siteId, zone);
            return z != null ? z.Ambush : null;
        }




        private static string Chars(string siteId, AmbushKind kind, string zone, int pack = 0)
        {
            string[] own = ZonePacks(siteId, zone);
            if (own != null && kind != AmbushKind.Pass) return kind == AmbushKind.Question ? "" : own[pack];
            SiteDef site = Sites.ById(siteId);
            return site != null ? site.Ambush.Chars(kind) : "";
        }


        public static int People(string siteId, AmbushKind kind, Rng rng, RulesConfig c)
        {
            int lo, hi;
            switch (kind)
            {
                case AmbushKind.Sneak: lo = c.AmbushSneakMin; hi = c.AmbushSneakMax; break;
                case AmbushKind.Fight:
                    SiteDef site = Sites.ById(siteId);
                    lo = site != null ? site.Ambush.FightMin.Of(c) : c.AmbushFightMin;
                    hi = site != null ? site.Ambush.FightMax.Of(c) : c.AmbushFightMax;
                    break;
                case AmbushKind.Question: lo = c.AmbushTalkMin; hi = c.AmbushTalkMax; break;
                default: return 1;
            }
            lo = Math.Max(1, lo);
            hi = Math.Max(lo, hi);
            return lo + rng.Next(hi - lo + 1);
        }


        public static char PersonChar(string siteId, AmbushKind kind, int i, string zone = null, int pack = 0)
        {
            string chars = Chars(siteId, kind, zone, pack);
            return chars.Length == 0 ? '\0' : chars[i < chars.Length ? i : 0];
        }


        public static bool Has(string siteId, AmbushKind kind, string zone = null)
        {
            SiteDef site = Sites.ById(siteId);
            return site == null || site.Ambush.Rooms.Length == 0 || Chars(siteId, kind, zone).Length > 0;
        }


        public static int Slots(CorridorDef d, AmbushKind kind)
        {
            switch (kind)
            {
                case AmbushKind.Sneak: return d.Sneak != null ? d.Sneak.Length : 0;
                case AmbushKind.Fight: return d.Fight != null ? d.Fight.Length : 0;
                case AmbushKind.Question: return d.Talk != null ? d.Talk.Length : 0;
                default: return d.Pass != null ? 1 : 0;
            }
        }





        public static CorridorRoom Build(string siteId, int index, AmbushKind kind, int people, bool fromRight = false, string zone = null, int pack = 0)
        {
            CorridorDef[] defs = For(siteId);
            if (defs == null || defs.Length == 0) throw new ArgumentException("地点 " + siteId + " 没有过道房");
            CorridorDef d = defs[((index % defs.Length) + defs.Length) % defs.Length];
            var rows = new char[d.Map.Length][];
            for (int y = 0; y < d.Map.Length; y++) rows[y] = d.Map[y].ToCharArray();
            int n = Math.Min(Math.Max(0, people), Slots(d, kind));
            var patrols = new List<int[]>();
            for (int i = 0; i < n; i++)
            {
                char ch = PersonChar(siteId, kind, i, zone, pack);
                if (ch == '\0') throw new ArgumentException("地点 " + siteId + " 的过道房没有" + kind + "这一类");
                int[] at = kind == AmbushKind.Sneak ? d.Sneak[i] : kind == AmbushKind.Fight ? d.Fight[i] : kind == AmbushKind.Question ? d.Talk[i] : d.Pass;
                rows[at[1]][at[0]] = ch;
                if (kind == AmbushKind.Sneak) patrols.Add(new[] { at[0], at[1], at[2], at[3] });
            }
            if (fromRight)
                for (int y = 0; y < rows.Length; y++)
                    for (int x = 0; x < rows[y].Length; x++)
                        rows[y][x] = rows[y][x] == 'P' ? 'E' : rows[y][x] == 'E' ? 'P' : rows[y][x];
            var map = new string[rows.Length];
            for (int y = 0; y < rows.Length; y++) map[y] = new string(rows[y]);

            string[] own = ZonePacks(siteId, zone);
            var layout = new RoomLayout(0, patrols.Count > 0 ? patrols.ToArray() : null, map) { Corridor = true, Locals = own != null && kind != AmbushKind.Pass ? own[pack] : "" };
            return new CorridorRoom
            {
                SiteId = siteId, Index = Array.IndexOf(defs, d), Def = d, Kind = kind, People = n, FromRight = fromRight, Pack = pack, Layout = layout,
                Ambush = kind == AmbushKind.Fight && Sites.Find(siteId).Ambush.FightIsAmbush == true,
            };
        }




        public static CorridorRoom Roll(string siteId, AmbushKind kind, Rng rng, RulesConfig c, string zone = null, int? forcePack = null)
        {
            CorridorDef[] defs = For(siteId);
            if (defs == null || defs.Length == 0) return null;
            int index = rng.Next(defs.Length);
            string[] own = ZonePacks(siteId, zone);
            int pack = 0;
            if (own != null && kind != AmbushKind.Pass)
            {
                pack = forcePack ?? rng.Next(own.Length);
                if (MapFoes.At(own[pack][0]).Def.Pest) kind = AmbushKind.Fight;
            }
            int people = People(siteId, kind, rng, c);
            return Build(siteId, index, kind, people, zone: zone, pack: pack);
        }


        public static long SegKey(int a, int b)
        {
            int lo = Math.Min(a, b), hi = Math.Max(a, b);
            return ((long)lo << 32) | (uint)hi;
        }


        public static int Danger(AmbushKind kind) { return kind == AmbushKind.Fight ? 2 : 1; }
    }
}
