using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class FigureBook
    {
        public const string Man = "nightrun:man";
        private readonly Dictionary<string, BodyDef> _written = new Dictionary<string, BodyDef>(StringComparer.Ordinal), _whole = new Dictionary<string, BodyDef>(StringComparer.Ordinal);
        private readonly Dictionary<string, SkeletonDef> _skeletons = new Dictionary<string, SkeletonDef>(StringComparer.Ordinal);
        private readonly Dictionary<string, MotionDef> _motions = new Dictionary<string, MotionDef>(StringComparer.Ordinal);

        public readonly List<LookDef> Looks;

        public FigureBook()
        {
            foreach (BodyDef b in ModRegistry.Listed(RegKinds.Bodies)) _written[b.Id] = b;
            foreach (SkeletonDef s in ModRegistry.Listed(RegKinds.Skeletons)) _skeletons[s.Id] = s;
            foreach (MotionDef m in ModRegistry.Listed(RegKinds.Motions)) _motions[m.Id] = m;
            Looks = ModRegistry.Listed(RegKinds.Looks);
        }


        public BodyDef Body(string id)
        {
            BodyDef b;
            if (_whole.TryGetValue(id, out b)) return b;
            var chain = new List<BodyDef>();
            for (string at = id; ;)
            {
                BodyDef one;
                if (!_written.TryGetValue(at, out one) || chain.Contains(one))
                {
                    Told(at, one == null ? "没有登记过这个人" : "like 绕成了一个圈");
                    if (chain.Count == 0) return _whole[id] = null;
                    one = _written[Man];
                }
                chain.Add(one);
                if (one.Id == Man || one.Like == one.Id && one.Skeleton != null) break;
                at = one.Like;
            }
            b = new BodyDef { Id = id, What = chain[0].What, Like = chain[0].Like };
            for (int i = chain.Count - 1; i >= 0; i--)
            {
                b.Pictures.Remove(BodyDef.Near);
                foreach (string arm in BodyDef.NearArms) b.Pictures.Remove(arm);
                b.Lay(chain[i]);
            }
            return _whole[id] = b;
        }

        public SkeletonDef Skeleton(BodyDef b)
        {
            SkeletonDef s;
            if (_skeletons.TryGetValue(b.Skeleton, out s)) return s;
            Told(b.Skeleton, "没有登记过这副骨架，照 " + Man);
            return _skeletons[Man];
        }


        public MotionDef Motion(BodyDef b, string slot)
        {
            SkeletonDef s = Skeleton(b);
            for (; slot != null; slot = MotionSlots.Next(slot))
                foreach (Dictionary<string, string> from in new[] { b.Motions, s.Motions })
                {
                    string id;
                    MotionDef m = from.TryGetValue(slot, out id) ? Named(b, id) : null;
                    if (m != null && m.Adds && slot.StartsWith("idle_", StringComparison.Ordinal)) { Told(id, "写了 add，是加在站着的姿势上的，" + slot + " 不能用它"); continue; }
                    if (m != null) return m;
                }
            return null;
        }





        public MotionDef Lighter(BodyDef b, string slot)
        {
            SkeletonDef s = Skeleton(b);
            for (string heavy = slot; heavy != null; heavy = MotionSlots.Next(heavy))
                foreach (Dictionary<string, string> from in new[] { b.Motions, s.Motions })
                {
                    string id;
                    if (!from.TryGetValue(heavy, out id) || Named(b, id) == null) continue;
                    for (string light = slot; light != null; light = MotionSlots.Next(light))
                    {
                        MotionDef m = from.TryGetValue(MotionSlots.Light(light), out id) ? Named(b, id) : null;
                        if (m != null) return m;
                    }
                    return null;
                }
            return null;
        }


        public MotionDef Named(BodyDef b, string id)
        {
            MotionDef m;
            if (!_motions.TryGetValue(id, out m)) { Told(id, "没有登记过这个动作"); return null; }
            string bones = Skeleton(b).Id;
            if (m.Skeleton == bones) return m;
            Told(id, "是给骨架 " + m.Skeleton + " 的，" + b.Id + " 用的是 " + bones + "，不放");
            return null;
        }


        public BodyDef Dressed(BodyDef body, LookDef outfit, LookDef hair, bool woman)
        {
            var b = new BodyDef { Id = body.Id + "|" + outfit?.Id + "|" + hair?.Id + "|" + woman, What = body.What, Like = body.Id };
            b.Lay(body);
            int sex = woman ? 1 : 0;

            if (outfit != null) { b.Pictures.Remove(BodyDef.Near); b.LayPictures(outfit.Pictures[sex]); for (int f = 0; f < Facings.Count; f++) b.LayParts(f, outfit.Parts[f]); }
            if (hair == null) return b;
            if (!hair.Pictures[sex].ContainsKey(BodyDef.Near)) b.Pictures.Remove(BodyDef.Near);
            foreach (KeyValuePair<string, string> p in hair.Pictures[sex]) b.Pictures[HairPicture + p.Key] = p.Value;
            SkeletonDef s = Skeleton(body);
            for (int f = 0; f < Facings.Count; f++)
            {
                b.LayParts(f, hair.Parts[f]);
                if (s.Frames[f] == null) continue;
                foreach (FixedDef x in s.Frames[f].Fixed.Values)
                {
                    FigurePart head;
                    if (!x.Head || !b.Parts[f].TryGetValue(x.Part, out head) || !hair.Pictures[sex].ContainsKey(head.Src)) continue;
                    b.Parts[f][x.Part] = FigurePart.Over(new FigurePart { Src = HairPicture + head.Src }, head);
                }
            }
            return b;
        }
        public const string HairPicture = "hair.";

        public static void Told(string id, string why) { if (ModRegistry.First("人物动画|" + id + "|" + why)) ModRegistry.Say(id, why); }




        internal static string ReadBody(object v, Action<AllyValue> put)
        {
            return FieldRead.Value("body", v, x => { string id = null; FigureRead.Name(x, "人", s => id = s); return id; }, false, "要一个登记过的人，写成 \"模组 id:名字\"" + FieldRead.OrAsk, put);
        }




        internal static AllyValue BodyOf(Battle b, Unit u)
        {
            AllyDef d = AllyRules.Of(b, u);
            if (d != null) return d.Body;
            AuthorFoe t = u.Def.Theirs;
            if (t != null && (t.Body != null || t.Picture != null)) return t.Body;
            return u.LedgerBoss ? LedgerBody : u.Def.Body;
        }
        private static readonly AllyValue LedgerBody = EnemyDefs.Look("ledger");


        internal static string Ask(Battle b, Unit u, AllyValue body, bool gun, string weapon, bool plate)
        {
            return (string)body.Now("人物动画", b, () =>
            {
                AllyDef d = AllyRules.Of(b, u);
                var facts = d != null ? AllyRules.Facts(d, b, u) : new Dictionary<string, object>();
                facts["gun"] = gun; facts["weapon"] = weapon; facts["plate"] = plate;
                return facts;
            });
        }
    }
}
