using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class RunSession
    {
        private static TripState _trip = new TripState();
        private static TripBoxes _boxes = new TripBoxes();
        private static TripMove _move = new TripMove();


        private sealed class TripState
        {

            internal LootPlan LootPlan;

            internal LootLuck Luck;
            internal int RoomsDone;
            internal readonly List<Incident> Incidents = new List<Incident>();
            internal Dictionary<string, int> RepApplied;
            internal readonly Dictionary<string, int> RepRefused = new Dictionary<string, int>();
            internal int StolenCash;
            internal int TheftRep;
            internal bool Insured;
            internal int FeePaid;


            internal int RoomSeq;
            internal bool HurtAny;
            internal bool LostTold;
            internal bool AlertLocked;
            internal RepTrip RepTrip;
            internal bool Perfect;
            internal TripScore Score = new TripScore();
            internal int PerfectHeat;
            internal bool ScoutPick;
            internal bool HeadscarfWorn;

            internal GameItem ScarfItem;


            internal ulong? ScoutSeed;

            internal string ScoutBoxes;

            internal Dictionary<int, List<string>> ScoutPeople;


            internal readonly List<GameItem> Pulled = new List<GameItem>();
            internal string PresetNote = "";

            internal string BoardNeedsNote = "";

            internal readonly Dictionary<GameItem, string> Machines = new Dictionary<GameItem, string>();

            internal readonly Dictionary<RouteNode, Fixture> Fixed = new Dictionary<RouteNode, Fixture>();
        }


        private sealed class TripBoxes
        {

            internal readonly HashSet<string> BoxesOpened = new HashSet<string>();
        }


        private sealed class TripMove
        {
            internal MovePlan Plan;
            internal AmbushRoll MoveRoll;
            internal NetMove MoveRollFor;
            internal AmbushState Amb;
        }
    }
}
