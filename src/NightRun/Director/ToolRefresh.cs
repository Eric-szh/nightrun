using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // NightRun watches the whole inventory twice a second. Only redirect the
    // final repaint AFTER its recorder, player state and tool snapshots agree.
    [HarmonyPatch("NightRun.RunSession", "WatchRoomTools", MethodType.Normal)]
    internal static class ToolRefresh
    {
        static readonly Type View=typeof(Battle).Assembly.GetType(Practice.View);
        static bool Prepare()=> !DirectorHost.UseLegacy && (AccessTools.Field(typeof(Battle).Assembly.GetType("NightRun.RunSession"),"_toolKeys")!=null &&
            AccessTools.Method(typeof(Battle).Assembly.GetType("NightRun.RunSession"),"WatchRoomTools")!=null);

        static bool Local(Battle session,Battle visible) =>
            ReferenceEquals(session,visible) && HiveCommand.InDistrict(session) && !session.IsOver;

        static Action reopen;
        static Func<bool> isOpen;
        static Action<bool> repaint;
        static void Finish(bool light){
            if(light && (isOpen ??= ModReflect.StaticMethod<Func<bool>>(View,"get_IsOpen"))())
                (repaint ??= ModReflect.StaticMethod<Action<bool>>(View,"Refresh"))(false);
            else (reopen ??= ModReflect.StaticMethod<Action>(View,"Reopen"))();
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,ILGenerator generator)
        {
            var code=instructions.ToList();
            var flush=AccessTools.Method(typeof(Battle).Assembly.GetType("NightRun.RunSession"),"RecFlush");
            var reopen=AccessTools.Method(typeof(Battle).Assembly.GetType(Practice.View),"Reopen");
            var refresh=AccessTools.Method(typeof(Battle).Assembly.GetType(Practice.View),"Refresh",new[]{typeof(bool)});
            var open=AccessTools.PropertyGetter(typeof(Battle).Assembly.GetType(Practice.View),"IsOpen");
            var battle=AccessTools.Field(typeof(Battle).Assembly.GetType("NightRun.RunSession"),"_battle");
            var current=AccessTools.Field(typeof(Battle).Assembly.GetType(Practice.View),"_b");
            if(flush==null||reopen==null||open==null||refresh==null||battle==null||current==null)return code;
            int commit=code.FindLastIndex(i=>i.Calls(flush));
            int end=code.FindLastIndex(i=>i.Calls(reopen));
            if(commit<0||end<=commit||end+1>=code.Count||code[end+1].opcode!=OpCodes.Ret)return code;

            // Compare the native values about to be stored, without reading the
            // inventory twice. Keep full rebuilds for weapons, tools and ammo.
            var light=generator.DeclareLocal(typeof(bool));
            var compare=new List<CodeInstruction>{
                new CodeInstruction(OpCodes.Ldsfld,battle),new CodeInstruction(OpCodes.Ldsfld,current),
                CodeInstruction.Call(typeof(ToolRefresh),nameof(Local))
            };
            var stores=code.Skip(commit+1).Take(end-commit-1).Where(i=>i.opcode==OpCodes.Stsfld &&
                i.operand is FieldInfo f && f.Name.StartsWith("_tool",StringComparison.Ordinal)).ToList();
            if(stores.Count!=7 || !stores.Any(i=>((FieldInfo)i.operand).Name=="_toolKeys") ||
                !stores.Any(i=>((FieldInfo)i.operand).Name=="_toolFabrics"))return code;
            foreach(var store in stores){
                var f=(FieldInfo)store.operand;
                if(f.Name=="_toolKeys"||f.Name=="_toolFabrics")continue;
                var load=code[code.IndexOf(store)-1];
                if(!IsLoad(load.opcode) || (f.FieldType!=typeof(bool)&&f.FieldType!=typeof(string)))return code;
                compare.Add(new CodeInstruction(OpCodes.Ldsfld,f));
                compare.Add(new CodeInstruction(load.opcode,load.operand));
                compare.Add(f.FieldType==typeof(bool)?new CodeInstruction(OpCodes.Ceq):
                    CodeInstruction.Call(typeof(string),"op_Equality",new[]{typeof(string),typeof(string)}));
                compare.Add(new CodeInstruction(OpCodes.And));
            }
            compare.Add(new CodeInstruction(OpCodes.Stloc,light));
            code[end]=new CodeInstruction(OpCodes.Ldloc,light).MoveLabelsFrom(code[end]);
            code.Insert(end+1,CodeInstruction.Call(typeof(ToolRefresh),nameof(Finish)));
            code.InsertRange(commit+1,compare);
            return code;
        }
        static bool IsLoad(OpCode op)=>op==OpCodes.Ldloc||op==OpCodes.Ldloc_S||
            op==OpCodes.Ldloc_0||op==OpCodes.Ldloc_1||op==OpCodes.Ldloc_2||op==OpCodes.Ldloc_3;
    }
}
