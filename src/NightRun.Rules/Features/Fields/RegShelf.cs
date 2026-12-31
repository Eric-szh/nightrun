using System;
using System.Collections;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal abstract class RegKind
    {

        internal bool Changes = true, InBook = true;
    }

    internal sealed class RegKind<T> : RegKind
    {

        internal RegKind<T> Twin;

        internal volatile Tuple<int, T[]> Kept;

        internal Predicate<T> Last;
    }




    internal static class RegKinds
    {

        internal static readonly RegKind<StatLine> Lines = new RegKind<StatLine>(), FnLines = new RegKind<StatLine> { Twin = Lines };
        static RegKinds() { Lines.Twin = FnLines; }
        internal static readonly RegKind<ModStep> Steps = new RegKind<ModStep>();

        internal static readonly RegKind<ModStateDef> Marks = new RegKind<ModStateDef> { Changes = false };
        internal static readonly RegKind<Commander> Commanders = new RegKind<Commander>();
        internal static readonly RegKind<TargetRule> Targets = new RegKind<TargetRule>(), Holds = new RegKind<TargetRule>();
        internal static readonly RegKind<AllyDef> Allies = new RegKind<AllyDef>();
        internal static readonly RegKind<AllyItemDef> AllyItems = new RegKind<AllyItemDef>();
        internal static readonly RegKind<TurretPartDef> TurretParts = new RegKind<TurretPartDef>();
        internal static readonly RegKind<BoardPiece> BoardPieces = new RegKind<BoardPiece> { Changes = false };
        internal static readonly RegKind<UpgradeTreeDef> Trees = new RegKind<UpgradeTreeDef> { Changes = false };
        internal static readonly RegKind<UpgradeDef> Upgrades = new RegKind<UpgradeDef> { Changes = false };
        internal static readonly RegKind<ActDef> Acts = new RegKind<ActDef>();
        internal static readonly RegKind<GroundKind> Grounds = new RegKind<GroundKind>();

        internal static readonly RegKind<MarkKind> SceneMarks = new RegKind<MarkKind> { Changes = false };

        internal static readonly RegKind<SolidDef> Solids = new RegKind<SolidDef> { Changes = false, InBook = false };
        internal static readonly RegKind<LockedBoxKind> Boxes = new RegKind<LockedBoxKind>();
        internal static readonly RegKind<TraitDef> Traits = new RegKind<TraitDef>();

        internal static readonly RegKind<Func<object, bool>> Keepers = new RegKind<Func<object, bool>> { Changes = false, InBook = false };

        internal static readonly RegKind<Func<object[]>> CarriedGrids = new RegKind<Func<object[]>> { Changes = false, InBook = false };

        internal static readonly RegKind<PonderDef> Ponders = new RegKind<PonderDef> { Changes = false, InBook = false };

        internal static readonly RegKind<BodyDef> Bodies = new RegKind<BodyDef> { Changes = false, InBook = false };
        internal static readonly RegKind<MotionDef> Motions = new RegKind<MotionDef> { Changes = false, InBook = false };
        internal static readonly RegKind<SkeletonDef> Skeletons = new RegKind<SkeletonDef> { Changes = false, InBook = false };
        internal static readonly RegKind<LookDef> Looks = new RegKind<LookDef> { Changes = false, InBook = false };

        internal static readonly RegKind<ChallengeButton> ChallengeButtons = new RegKind<ChallengeButton> { Changes = false, InBook = false };

        internal static readonly RegKind<TonightDef> Tonights = new RegKind<TonightDef> { Changes = false, InBook = false };

        internal static readonly RegKind<ChallengeDef> Challenges = new RegKind<ChallengeDef> { Changes = false, InBook = false, Last = d => d.IsDifficulty };

        internal static readonly RegKind<EliteAffixDef> Affixes = new RegKind<EliteAffixDef> { InBook = false };

        internal static readonly RegKind<UtilityDef> SlotItems = new RegKind<UtilityDef> { InBook = false };
    }


    internal sealed class RegShelf
    {
        private readonly Dictionary<RegKind, ICollection> _all = new Dictionary<RegKind, ICollection>();

        internal List<KeyValuePair<string, T>> Of<T>(RegKind<T> kind)
        {
            ICollection l;
            if (!_all.TryGetValue(kind, out l)) _all[kind] = l = new List<KeyValuePair<string, T>>();
            return (List<KeyValuePair<string, T>>)l;
        }


        internal void Put<T>(RegKind<T> kind, string key, T v)
        {
            if (kind.Twin != null) Of(kind.Twin).RemoveAll(x => x.Key == key);
            List<KeyValuePair<string, T>> l = Of(kind);
            var row = new KeyValuePair<string, T>(key, v);
            int i = l.FindIndex(x => x.Key == key);
            if (i >= 0) l[i] = row; else l.Add(row);
        }

        internal bool Has(Predicate<RegKind> kinds)
        {
            foreach (KeyValuePair<RegKind, ICollection> kv in _all) if (kv.Value.Count > 0 && kinds(kv.Key)) return true;
            return false;
        }


        internal static List<T> All<T>(List<RegShelf> mods, params RegKind<T>[] kinds)
        {
            var all = new List<T>();
            foreach (RegShelf m in mods) foreach (RegKind<T> k in kinds) foreach (KeyValuePair<string, T> x in m.Of(k)) all.Add(x.Value);
            return all;
        }
    }
}
