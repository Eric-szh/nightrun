using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class PonderDef
    {

        public const string You = "you", Foe = "foe";
        public const int MostWide = 7, MostHigh = 3;

        public readonly string Source, Name;

        public string Title;

        public string[] Groups;

        public string Icon;

        public string[] On = new string[0];

        public int Order = int.MaxValue;

        public string[] Map = { ".......", ".P.....", "......." };
        public PonderSide Hero = new PonderSide();
        public Dictionary<string, PonderSide> Foes = new Dictionary<string, PonderSide>(StringComparer.Ordinal) { { Foe, new PonderSide { At = new Pos(4, 1) } } };
        public PonderStep[] Steps;

        internal PonderDef(string source, string name) { Source = source; Name = name; }
        public string Id { get { return Source + ":" + Name; } }
        internal string What { get { return Source + " 的思索 " + Name; } }

        internal bool Knows(string who) { return who == You || Foes.ContainsKey(who); }
    }


    public sealed class PonderSide
    {
        public string Gun, Melee, Mode, Look = "thief";

        public string Other;

        public string Slot;

        public string[] Parts;

        public int? Firepower;
        public string[] Armor;
        public AmmoKind Ammo;

        public string Mood;

        public string Face;

        public string Turn;

        public string Card;

        public Dictionary<string, int> Items = new Dictionary<string, int>(StringComparer.Ordinal);
        public int? Loaded, Hp;

        public int? Fed, Water, Pain, Scarf;

        public int? Care;

        internal readonly List<PocketThing> Pockets = new List<PocketThing>();

        internal readonly List<Dictionary<string, object>> Packs = new List<Dictionary<string, object>>();
        public int Cash;

        public int[] Spare = new int[AmmoKeys.Count];
        public Pos At;
    }

    public enum PonderKind { Say, Do, Show, Hide, Focus, Glow, Wait, Hold, Put, Foe, Tag, Tiles, Hover, Select, Intents, Menu, Pack, Point, Reset }


    public sealed class PonderItem
    {
        public int Kcal, Ml, Grade;
        public Harm Harm;
        public FoodFx Fx;
        public Dose Dose;
    }


    public sealed class PonderStep
    {
        public PonderKind Kind;
        public PonderItem Item;

        public string What;

        public string At;

        public int Ms;

        public bool Click;

        public string To;
        public Pos? Cell;

        public int Times = 1;
        public PonderUntil Until;

        public bool Repeats;

        public string Want;

        public AmmoKind Rounds;
        public string Mode;

        public string As;

        public bool Off;

        public PonderSide Side;

        public string By;

        public bool Right, On;

        public Pos? Cell2;

        public string Need;

        public int Slow;
    }

    public enum PonderUntil { Times, Hurt, Down }
}
