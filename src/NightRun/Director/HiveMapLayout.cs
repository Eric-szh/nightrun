using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector {
    // The native vertical list owns both the line to the first lower stop and
    // the space reserved to the left of the floating card. Use that list for
    // the hive without changing the session's LocationCard or selection index.
    [HarmonyPatch(HiveBoard.Target,"DrawMap")]
    internal static class HiveMapLayout {
        const float MidTop=.32f, LowTop=.62f;
        internal static bool Installed;
        static bool Prepare()=> !DirectorHost.UseLegacy && (AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(HiveBoard.Target),"DrawMap")!=null);

        static int Column(object card,int deck)=>HiveBoard.Middle(card)?0:deck;
        static bool LoadLocal(CodeInstruction op)=>op.opcode==OpCodes.Ldloc || op.opcode==OpCodes.Ldloc_S ||
            op.opcode==OpCodes.Ldloc_0 || op.opcode==OpCodes.Ldloc_1 || op.opcode==OpCodes.Ldloc_2 || op.opcode==OpCodes.Ldloc_3;

        // The native tag starts 82 units above the ring. Centre the pair with
        // some clearance under the deck heading, and use the same pixel grid.
        static void Place(Vector2[] at,int index,Vector2 point,object[] cards,float top,float height){
            if(HiveBoard.Middle(cards[index]))
                point.y=2f*Mathf.Round((top+height*((MidTop+LowTop)*.5f)+38f)*.5f);
            at[index]=point;
        }

        static bool WrongBand(object card,bool original,float fraction)=>
            HiveBoard.Middle(card) ? fraction<MidTop || fraction>=LowTop : original;

        static string ColumnName(string original,object[] cards)=>
            Array.Exists(cards,HiveBoard.Middle)?"；上、中层区合计 ":original;

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions){
            var code=instructions.ToList();
            Installed=false;
            var deck=AccessTools.Field(typeof(Battle).Assembly.GetType("NightRun.LocationCard"),"Deck");
            var cards=AccessTools.PropertyGetter(typeof(Battle).Assembly.GetType(HiveBoard.Target),"Cards");
            var decks=AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(HiveBoard.Target),"Decks");
            if(deck==null || cards==null || decks==null)return code;
            var reads=code.FindAll(i=>i.LoadsField(deck));
            int bands=code.FindIndex(i=>i.Calls(decks));
            int store=code.FindIndex(i=>i.opcode==OpCodes.Stelem && Equals(i.operand,typeof(Vector2)));
            // Reject unknown IL as a whole. In particular, never take a card out
            // of the lower row unless its placement and route can both be patched.
            if(reads.Count!=5 || bands<5 || !LoadLocal(code[bands-3]) || !LoadLocal(code[bands-1]) ||
               store<=code.IndexOf(reads[0]) || store>=code.IndexOf(reads[1]) ||
               !code[store-1].Is(OpCodes.Newobj,AccessTools.Constructor(typeof(Vector2),new[]{typeof(float),typeof(float)})))
                return code;
            int check=code.IndexOf(reads[4]);
            if(check+11>=code.Count || !LoadLocal(code[check+2]) || !code[check+3].Is(OpCodes.Ldc_R4,LowTop) ||
               !code[check+7].Is(OpCodes.Ldc_R4,MidTop) ||
               (code[check+11].opcode!=OpCodes.Brfalse_S && code[check+11].opcode!=OpCodes.Brfalse))return code;

            // The first four deck reads control grouping, both ends of a bend,
            // and the side connector. The last is the native bounds diagnostic.
            var result=new List<CodeInstruction>(code.Count+16);
            for(int i=0;i<code.Count;i++){
                var op=code[i];
                if(op.LoadsField(deck)){
                    result.Add(new CodeInstruction(OpCodes.Dup).MoveLabelsFrom(op));
                    result.Add(op);
                    if(i!=check)result.Add(CodeInstruction.Call(typeof(HiveMapLayout),nameof(Column)));
                }else if(i==store){
                    result.Add(new CodeInstruction(OpCodes.Call,cards).MoveLabelsFrom(op));
                    result.Add(code[bands-3].Clone()); // Decks(win, mx, my, mw, mh)
                    result.Add(code[bands-1].Clone());
                    result.Add(CodeInstruction.Call(typeof(HiveMapLayout),nameof(Place)));
                }else if(i==check+11){
                    result.Add(code[check+2].Clone().MoveLabelsFrom(op));
                    result.Add(CodeInstruction.Call(typeof(HiveMapLayout),nameof(WrongBand)));
                    result.Add(op);
                }else{
                    result.Add(op);
                    if(op.Is(OpCodes.Ldstr,"；上层区 ")){
                        result.Add(new CodeInstruction(OpCodes.Call,cards));
                        result.Add(CodeInstruction.Call(typeof(HiveMapLayout),nameof(ColumnName)));
                    }
                }
            }
            Installed=true;
            return result;
        }
    }

    // Limit the display tier to the skulls, their text fallback and the
    // station's accessibility/debug label. Do not temporarily mutate Tier.
    [HarmonyPatch]
    internal static class HiveStationRating {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static IEnumerable<MethodBase> TargetMethods(){
            var tag=AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(HiveBoard.Target),"StationTag");
            var mark=AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(HiveBoard.Target),"MarkSite");
            if(tag!=null)yield return tag;
            if(mark!=null)yield return mark;
        }
        internal static int Rating(object card,int tier)=>HiveBoard.Middle(card)?HiveSite.BoardSkulls:tier;
        static string RatingText(object card,int tier)=>Rating(card,tier).ToString();

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions){
            var tier=AccessTools.Field(typeof(Battle).Assembly.GetType("NightRun.LocationCard"),"Tier");
            var toString=AccessTools.Method(typeof(int),"ToString",Type.EmptyTypes);
            var code=instructions.ToList();
            for(int i=0;i<code.Count;i++){
                var op=code[i];
                bool text=op.opcode==OpCodes.Ldflda && Equals(op.operand,tier) && i+1<code.Count && code[i+1].Calls(toString);
                if(!text && !op.LoadsField(tier)){yield return op;continue;}
                yield return new CodeInstruction(OpCodes.Dup).MoveLabelsFrom(op);
                yield return new CodeInstruction(OpCodes.Ldfld,tier);
                yield return text?CodeInstruction.Call(typeof(HiveStationRating),nameof(RatingText)):
                    CodeInstruction.Call(typeof(HiveStationRating),nameof(Rating));
                if(text)i++;
            }
        }
    }
}
