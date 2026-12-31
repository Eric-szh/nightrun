using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using NightRun.Rules;

namespace NightRun
{














    internal static class KeyBinds
    {
        public const string FileName = "keybinds.txt";

        public const string SectionId = "battle_keys";

        public const string OptionPrefix = NightRunMod.Id + ":";

        public const string CycleTarget = "cycle_target";
        public const string Confirm = "confirm";
        public const string Cancel = "cancel";
        public const string EndTurn = "end_turn";
        public const string Move = "move";
        public const string Charge = "charge";
        public const string Aim = "aim";
        public const string Reload = "reload";
        public const string SwitchHand = "switch_hand";
        public const string Undo = "undo";
        public const string Intents = "intents";

        public const string Leave = "leave";
        public const string FastForward = "fast_forward";

        public const string Detail = "detail";

        public const string Bag = "bag";

        public const string Part = "part";


        public const string Ponder = "ponder";

        private sealed class Bind
        {
            public string Id;
            public KeyCode Default;
            public Func<string> Label;
            public KeyCode Key;

            public ActionType? Act;
        }


        private static readonly List<Bind> Table = new List<Bind>
        {
            new Bind { Id = CycleTarget, Default = KeyCode.Tab, Act = ActionType.Shoot, Label = () => Loc.T("nightrun.option.key_cycle_target") },
            new Bind { Id = Confirm, Default = KeyCode.Return, Label = () => Loc.T("nightrun.option.key_confirm") },
            new Bind { Id = Cancel, Default = KeyCode.C, Label = () => Loc.T("nightrun.option.key_cancel") },
            new Bind { Id = Move, Default = KeyCode.M, Act = ActionType.Move, Label = () => Loc.T("nightrun.option.key_move") },
            new Bind { Id = Charge, Default = KeyCode.T, Act = ActionType.Charge, Label = () => Loc.T("nightrun.option.key_charge") },
            new Bind { Id = Aim, Default = KeyCode.A, Act = ActionType.Aim, Label = () => Loc.T("nightrun.option.key_aim") },
            new Bind { Id = Reload, Default = KeyCode.G, Act = ActionType.Reload, Label = () => Loc.T("nightrun.option.key_reload") },
            new Bind { Id = Part, Default = KeyCode.F, Act = ActionType.SetPart, Label = () => Loc.T("nightrun.option.key_part") },
            new Bind { Id = SwitchHand, Default = KeyCode.X, Act = ActionType.Shoot, Label = () => Loc.T("nightrun.option.key_switch_hand") },
            new Bind { Id = Undo, Default = KeyCode.Z, Label = () => Loc.T("nightrun.option.key_undo") },
            new Bind { Id = Intents, Default = KeyCode.V, Label = () => Loc.T("nightrun.option.key_intents") },
            new Bind { Id = EndTurn, Default = KeyCode.Backspace, Act = ActionType.EndTurn, Label = () => Loc.T("nightrun.option.key_end_turn") },
            new Bind { Id = Leave, Default = KeyCode.L, Act = ActionType.Leave, Label = () => Loc.T("nightrun.option.key_leave") },
            new Bind { Id = Detail, Default = KeyCode.LeftShift, Label = () => Loc.T("nightrun.option.key_detail") },
            new Bind { Id = FastForward, Default = KeyCode.Space, Label = () => Loc.T("nightrun.option.key_fast_forward") },
            new Bind { Id = Ponder, Default = KeyCode.W, Label = () => Loc.T("nightrun.option.key_ponder") },
            new Bind { Id = Bag, Default = KeyCode.B, Label = () => Loc.T("nightrun.option.key_bag") },
        };








        internal static bool Dispatch(string id, string source)
        {
            string what;
            return Dispatch(id, source, out what);
        }

        internal static bool Dispatch(string id, string source, out string what)
        {
            bool ok;
            if (id == Bag) ok = BagDock.Toggle(out what);
            else if (id == FastForward || id == Detail || id == Ponder) { what = "快进、明细、思索是按住的键，不是按一下的动作"; ok = false; }
            else if (ById.ContainsKey(id)) ok = BattleView.KeyAction(id, out what);
            else { what = "没有这个动作"; ok = false; }
            if (source != "按键" || id == Bag) ProbeLog.Line("[按键] " + source + "：" + id + " → " + (ok ? "" : "没做：") + what);
            return ok;
        }

        private static readonly Dictionary<string, Bind> ById = new Dictionary<string, Bind>();

        static KeyBinds()
        {
            foreach (Bind b in Table) { b.Key = b.Default; ById[b.Id] = b; }
        }


        public static KeyCode Get(string id)
        {
            Bind b;
            return ById.TryGetValue(id, out b) ? b.Key : KeyCode.None;
        }


        public static ActionType? ActOf(string id) { return ById[id].Act; }

        public static KeyCode Default(string id)
        {
            Bind b;
            return ById.TryGetValue(id, out b) ? b.Default : KeyCode.None;
        }

        public static bool Down(string id) { KeyCode k = Get(id); return k != KeyCode.None && Input.GetKeyDown(k); }
        public static bool Held(string id) { KeyCode k = Get(id); return k != KeyCode.None && Input.GetKey(k); }


        public static string Name(string id) { return KeyBindHelper.KeyName(Get(id)); }


        public static string Label(string id)
        {
            Bind b;
            return ById.TryGetValue(id, out b) && b.Label != null ? b.Label() : id;
        }


        public static bool AnyBoundTo(KeyCode key)
        {
            foreach (Bind b in Table) if (b.Key == key) return true;
            return false;
        }





        public static bool ShadowsVanilla(KeyCode key)
        {
            foreach (Bind b in Table) if (b.Key == key && b.Id != Detail) return true;
            return false;
        }

        public static IEnumerable<string> Ids { get { foreach (Bind b in Table) yield return b.Id; } }




        public static void Load()
        {
            foreach (Bind b in Table) b.Key = b.Default;
            string text = null;
            try
            {
                if (!ModHelper.ModDataFileExists(NightRunMod.Id, FileName)) { ProbeLog.Line("[改键] 没有 " + FileName + "，全部用默认键"); return; }
                text = ModHelper.ReadModDataFileText(NightRunMod.Id, FileName);
            }
            catch (Exception e)
            {
                ProbeLog.Line("[改键] 读 " + FileName + " 失败，全部用默认键: " + e.GetType().Name + ": " + e.Message);
                return;
            }
            Apply(text, true);
        }


        internal static int Apply(string text, bool log)
        {
            int ok = 0;
            if (string.IsNullOrEmpty(text)) return 0;
            string[] lines = text.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                int eq = line.IndexOf('=');
                string id = eq > 0 ? line.Substring(0, eq).Trim() : "";
                string val = eq > 0 ? line.Substring(eq + 1).Trim() : "";
                int sp = val.IndexOfAny(new[] { ' ', '\t', '#' });
                if (sp >= 0) val = val.Substring(0, sp);
                Bind b;
                int code;
                if (eq <= 0 || !ById.TryGetValue(id, out b))
                {
                    if (log) ProbeLog.Line("[改键] " + FileName + " 第 " + (i + 1) + " 行认不出项，跳过: " + line);
                    continue;
                }
                if (!int.TryParse(val, out code) || !Usable((KeyCode)code))
                {
                    if (log) ProbeLog.Line("[改键] " + FileName + " 第 " + (i + 1) + " 行的键认不出，" + id + " 用默认键 " + KeyBindHelper.KeyName(b.Default) + ": " + line);
                    b.Key = b.Default;
                    continue;
                }
                b.Key = (KeyCode)code;
                ok++;
            }
            if (log) ProbeLog.Line("[改键] 读了 " + FileName + "：" + ok + " 项；现在 " + Summary());
            return ok;
        }


        private static bool Usable(KeyCode k)
        {
            int c = (int)k;
            if (c <= 0 || c > 509) return false;
            try { if (KeyBindHelper.IsReserved(k)) return false; } catch (Exception) { }
            return true;
        }


        private static void Save()
        {
            var sb = new StringBuilder();
            sb.Append("# 深空当铺：长夜 / Probably Stolen: The Long Night - battle key bindings. id=KeyCode\n");
            foreach (Bind b in Table)
                sb.Append(b.Id).Append('=').Append((int)b.Key).Append("  # ").Append(KeyBindHelper.KeyName(b.Key)).Append('\n');
            ModHelper.WriteModDataFileText(NightRunMod.Id, FileName, sb.ToString());
        }


        internal static void Set(string id, KeyCode key)
        {
            Bind b;
            if (!ById.TryGetValue(id, out b)) return;
            if (!Usable(key)) { ProbeLog.Line("[改键] " + id + " 不能设成 " + (int)key + "，不改"); return; }
            if (b.Key == key) return;
            b.Key = key;
            ProbeLog.Try("改键：写文件", Save);
            ProbeLog.Line("[改键] " + id + " 改成 " + KeyBindHelper.KeyName(key) + "；现在 " + Summary());
            ProbeLog.Flush();
        }


        internal static void DevResetAll()
        {
            foreach (Bind b in Table) b.Key = b.Default;
            ProbeLog.Try("改键：写文件", Save);
        }

        internal static string Summary()
        {
            var sb = new StringBuilder();
            foreach (Bind b in Table)
            {
                if (sb.Length > 0) sb.Append("，");
                sb.Append(b.Id).Append(' ').Append(KeyBindHelper.KeyName(b.Key));
            }
            return sb.ToString();
        }







        public static void Register()
        {
            ProbeLog.Try("改键：先登记原版几节", GameOptionRegistry.EnsureVanilla);
            ModHelper.AddGameOptionSection(NightRunMod.Id, SectionId, () => Loc.T("nightrun.option.section"));



            ProbeLog.Try("改键：节标题右边的提示", () =>
            {
                GameOptionRegistry.Section sec = GameOptionRegistry.FindSection(OptionPrefix + SectionId);
                if (sec == null) { ProbeLog.Line("[改键] 找不到我们这一节，提示照旧只在原版按键绑定一节"); return; }
                sec.note = () => OursCapturing() ? GameOptionUIManager.KeyBindStatus : "";
                sec.noteVisible = _ => OursCapturing() && !string.IsNullOrEmpty(GameOptionUIManager.KeyBindStatus);
            });

            foreach (Bind b in Table)
            {
                Bind bb = b;
                ModHelper.AddGameOptionKeyBind(NightRunMod.Id, SectionId, bb.Id, bb.Label, () => bb.Key, k => Set(bb.Id, k));
            }
            ProbeLog.Line("[改键] 选项窗口登记了 " + Table.Count + " 项，节 " + NightRunMod.Id + ":" + SectionId);
        }


        private static bool OursCapturing()
        {
            string id = KeyBindHelper.IsCapturing ? KeyBindHelper.CapturingOptionId : null;
            return id != null && id.StartsWith(OptionPrefix, StringComparison.Ordinal);
        }

        public static void Unregister()
        {
            int n = ModHelper.RemoveGameOptions(NightRunMod.Id);
            ProbeLog.Line("[改键] 从选项窗口撤下 " + n + " 项");
        }




        public static bool IsOurs(string optionId) { return optionId != null && optionId.StartsWith(OptionPrefix, StringComparison.Ordinal); }





        public static string OwnerInGroup(IDictionary<string, KeyCode> pending, KeyCode key, string exceptOptionId)
        {
            if (pending == null) return null;
            bool ours = IsOurs(exceptOptionId);
            foreach (KeyValuePair<string, KeyCode> kv in pending)
                if (kv.Key != exceptOptionId && kv.Value == key && IsOurs(kv.Key) == ours) return kv.Key;
            return null;
        }
    }
}
