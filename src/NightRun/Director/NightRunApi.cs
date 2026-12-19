using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector
{
    // Inspect metadata only. Harmony can run Prepare before IMod.OnEnable.
    // Cache per loaded assembly, independent of the active manifest and save.
    internal static class NightRunApi
    {
        internal static readonly string Combat = Check(CheckCombat);
        internal static readonly string Challenge = Check(CheckChallenge);
        internal static readonly string Capture = Check(CheckCapture);
        internal static readonly string Board = Check(CheckBoard);
        internal static readonly string Machines = Check(CheckMachines);
        internal static readonly string Plates = Check(CheckPlates);
        internal static string Common => Combat ?? Challenge ?? Capture;

        static string Check(Action probe)
        {
            try { probe(); return null; }
            catch (Exception e) { return e is MissingMemberException ? e.Message : e.GetType().Name; }
        }

        static void Field(FieldInfo field, Type type, bool shared = true)
        {
            if (field == null) throw new MissingMemberException("字段缺失");
            if (field.IsStatic != shared || field.FieldType != type)
                throw new MissingMemberException(field.DeclaringType.Name + "." + field.Name);
        }

        static void Method(MethodInfo method, bool shared, Type result, params Type[] args)
        {
            if (method == null) throw new MissingMemberException("方法缺失");
            if (method.IsStatic != shared || method.ReturnType != result || method.ContainsGenericParameters ||
                !method.GetParameters().Select(p => p.ParameterType).SequenceEqual(args))
                throw new MissingMemberException(method.DeclaringType.Name + "." + method.Name);
        }

        static void CheckCombat()
        {
            var view = typeof(Battle).Assembly.GetType("NightRun.BattleView", true);
            Method(AccessTools.DeclaredMethod(view, "Do"), true, typeof(bool), typeof(BattleAction), typeof(string));
            Field(AccessTools.DeclaredField(view, "_b"), typeof(Battle));
            Field(AccessTools.DeclaredField(view, "_playing"), typeof(bool));
            Field(AccessTools.DeclaredField(view, "_introOn"), typeof(bool));
            Field(AccessTools.DeclaredField(view, "_hand"), typeof(int));
            Method(AccessTools.DeclaredMethod(typeof(Battle), "Apply"), false, typeof(bool), typeof(BattleAction));
            Method(AccessTools.DeclaredMethod(typeof(Battle), "ApplyCard"), false, typeof(void), typeof(Unit), typeof(CardKind), typeof(HashSet<int>));
            Field(AccessTools.DeclaredField(typeof(Battle), "_claimed"), typeof(HashSet<int>), false);
            Method(AccessTools.DeclaredMethod(typeof(RecCodec), "EncodeAction"), true, typeof(string), typeof(BattleAction), typeof(Battle));
            Method(AccessTools.DeclaredMethod(typeof(RecCodec), "DecodeAction"), true, typeof(BattleAction), typeof(Dictionary<string,object>), typeof(Battle));
            var run = typeof(Battle).Assembly.GetType("NightRun.RunSession", true);
            Method(AccessTools.DeclaredMethod(run, "get_Active"), true, typeof(bool));
            Method(AccessTools.DeclaredMethod(run, "get_Current"), true, typeof(Battle));
            Field(AccessTools.DeclaredField(run, "_route"), typeof(Route));
            Field(AccessTools.DeclaredField(run, "_node"), typeof(RouteNode));
        }

        static void CheckChallenge()
        {
            var window = typeof(Battle).Assembly.GetType("NightRun.ChallengeWindow", true);
            Method(AccessTools.DeclaredMethod(window, "Button"), true, typeof(void), typeof(float), typeof(float), typeof(float), typeof(float),
                typeof(string), typeof(bool), typeof(bool), typeof(Action));
            Method(AccessTools.DeclaredMethod(window, "Redraw"), true, typeof(void));
            Method(AccessTools.DeclaredMethod(window, "Confirm"), true, typeof(void));
            Method(AccessTools.DeclaredMethod(window, "Close"), true, typeof(void), typeof(bool));
            Field(AccessTools.DeclaredField(window, "_pick"), typeof(ChallengePick));
            Field(AccessTools.DeclaredField(window, "_win"), typeof(RectTransform));
            Field(AccessTools.DeclaredField(window, "_card"), typeof(Battle).Assembly.GetType("NightRun.LocationCard", true));
            Field(AccessTools.DeclaredField(window, "_intro"), typeof(bool));
            Field(AccessTools.DeclaredField(window, "_diffIntro"), typeof(string));
        }

        static void CheckCapture()
        {
            var run = typeof(Battle).Assembly.GetType("NightRun.RunSession", true);
            Field(AccessTools.DeclaredField(run, "_devRoute"), typeof(bool));
            Method(AccessTools.DeclaredMethod(run, "OpenCapture"), true, typeof(bool), typeof(Battle), typeof(RouteNode));
            Method(AccessTools.DeclaredMethod(run, "ShowCapture"), true, typeof(bool), typeof(string), typeof(List<GameItem>), typeof(GameItem), typeof(bool));
            Method(AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType("NightRun.GameBridge", true), "SpawnById"), true, typeof(GameItem), typeof(string), typeof(int), typeof(int));
        }

        static void CheckBoard()
        {
            var card = typeof(Battle).Assembly.GetType("NightRun.LocationCard", true);
            var board = typeof(Battle).Assembly.GetType("NightRun.TargetBoard", true);
            Method(AccessTools.DeclaredMethod(board, "get_Cards"), true, card.MakeArrayType());
            Method(AccessTools.DeclaredMethod(board, "get_Selected"), true, card);
            Method(AccessTools.DeclaredMethod(board, "get_IsOpen"), true, typeof(bool));
            Method(AccessTools.DeclaredMethod(board, "Close"), true, typeof(void));
            Method(AccessTools.DeclaredMethod(board, "TonightOf"), true, typeof(TonightKind), card, typeof(RulesConfig), typeof(string).MakeByRefType());
            Method(AccessTools.DeclaredMethod(board, "DrawGo"), true, typeof(void), typeof(RectTransform), typeof(float), card,
                typeof(int), typeof(Action<,>).MakeGenericType(card, typeof(int)));
            Method(AccessTools.DeclaredMethod(board, "Button"), true, typeof(void), typeof(RectTransform), typeof(float), typeof(float), typeof(float),
                typeof(float), typeof(string), typeof(Action), typeof(string), typeof(bool), typeof(bool));
            Method(AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType("NightRun.RunSession", true), "StartRun"), true, typeof(void), card, typeof(int));
            Field(AccessTools.DeclaredField(card, "Id"), typeof(string), false);
            Field(AccessTools.DeclaredField(card, "Picture"), typeof(string), false);
            Field(AccessTools.DeclaredField(card, "Built"), typeof(bool), false);
            Field(AccessTools.DeclaredField(card, "Sweep"), typeof(bool), false);
            Field(AccessTools.DeclaredField(card, "Rooms"), typeof(int), false);
            Field(AccessTools.DeclaredField(card, "Tier"), typeof(int), false);
            Field(AccessTools.DeclaredField(card, "LootTables"), typeof(string[]), false);
            Field(AccessTools.DeclaredField(card, "WhoText"), typeof(Func<string>), false);
            Field(AccessTools.DeclaredField(card, "DangersText"), typeof(Func<string>), false);
            Field(AccessTools.DeclaredField(card, "LootText"), typeof(Func<string>), false);
            Field(AccessTools.DeclaredField(card, "StoryText") ?? AccessTools.DeclaredField(card, "SuggestText"), typeof(Func<string>), false);
        }

        static void CheckMachines()
        {
            var byRef = typeof(int).MakeByRefType();
            var incoming = new[] { typeof(Unit), typeof(DamageCalc), typeof(ArmorStrike), byRef, byRef, typeof(Unit) };
            Method(AccessTools.DeclaredMethod(typeof(Battle), "Incoming", incoming), false, typeof(int), incoming);
            Method(AccessTools.DeclaredMethod(typeof(Battle), "ThrownBlastCells"), false, typeof(List<Pos>), typeof(Pos), typeof(int));
            Method(AccessTools.DeclaredMethod(typeof(Battle), "GrenadeRing"), true, typeof(int), typeof(Pos), typeof(Pos));
            Method(AccessTools.DeclaredMethod(typeof(ArmorDefs), "GrenadeStrike"), true, typeof(ArmorStrike), typeof(bool), typeof(RulesConfig));
            Method(AccessTools.DeclaredMethod(typeof(ArmorDefs), "New"), true, typeof(ArmorPiece), typeof(string), typeof(RulesConfig));
            Method(AccessTools.DeclaredMethod(typeof(ArmorKit), "Of"), true, typeof(ArmorKit), typeof(ArmorPiece[]));
            Method(AccessTools.DeclaredMethod(typeof(ArmorKit), "FillTemp"), false, typeof(void));
        }

        // Plate drops first appeared in 0.3.5.2. Never bind this type statically.
        static void CheckPlates()
        {
            var drop = typeof(Battle).Assembly.GetType("NightRun.Rules.PlateDrop", true);
            Field(AccessTools.DeclaredField(drop, "UnitId"), typeof(int), false);
            Method(AccessTools.DeclaredMethod(typeof(Battle), "PlateDrops"), false, typeof(List<>).MakeGenericType(drop));
        }
    }
}
