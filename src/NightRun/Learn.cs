using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{












    internal static class Learn
    {
        private const string File = "learn.txt";


        public static readonly string[] Ids = { "ops", "vision", "challenge", "cover", "alarm", "downed", "endturn" };

        private sealed class State
        {
            public bool Off, ClassSeen;
            public readonly List<string> Seen = new List<string>();
        }

        private static State _disk, _mem;


        private static bool Volatile { get { return DevAutoTest.Active || DevInspect.Running; } }

        private static State S
        {
            get
            {
                if (Volatile)
                {
                    if (_mem == null) { _mem = new State(); _mem.Off = true; _mem.ClassSeen = true; }
                    return _mem;
                }
                if (_disk == null) _disk = Load();
                return _disk;
            }
        }

        private static State Load()
        {
            var s = new State();
            try
            {
                if (!ModHelper.ModDataFileExists(NightRunMod.Id, File)) return s;
                string text = ModHelper.ReadModDataFileText(NightRunMod.Id, File) ?? "";
                foreach (string raw in text.Split('\n'))
                {
                    string line = raw.Trim();
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq), v = line.Substring(eq + 1);
                    if (k == "off") s.Off = v == "1";
                    else if (k == "class") s.ClassSeen = v == "1";
                    else if (k == "seen")
                        foreach (string id in v.Split(','))
                            if (id != "" && !s.Seen.Contains(id)) s.Seen.Add(id);
                }
                ProbeLog.Line("[情境说明] 读 " + File + "：关掉=" + s.Off + "，见过 " + string.Join(",", s.Seen.ToArray()));
            }
            catch (Exception e) { ProbeLog.Line("!! [情境说明] 读 " + File + " 失败：" + e.GetType().Name + ": " + e.Message); }
            return s;
        }

        private static void Save()
        {
            if (Volatile) return;
            try
            {
                State s = S;
                string text = "off=" + (s.Off ? "1" : "0") + "\nclass=" + (s.ClassSeen ? "1" : "0") + "\nseen=" + string.Join(",", s.Seen.ToArray()) + "\n";
                ModHelper.WriteModDataFileText(NightRunMod.Id, File, text);
            }
            catch (Exception e) { ProbeLog.Line("!! [情境说明] 写 " + File + " 失败：" + e.GetType().Name + ": " + e.Message); }
        }



        public static bool ClassTipSeen { get { return S.ClassSeen; } }

        public static void MarkClassTipSeen()
        {
            if (S.ClassSeen) return;
            S.ClassSeen = true;
            Save();
            ProbeLog.Line("[情境说明] 看过枪械类别说明，问号以后不再闪");
        }


        public static void DevResetClassTip() { if (Volatile) S.ClassSeen = false; }




        public static bool On { get { return Volatile ? !S.Off : ModSettings.LearnCards; } }


        internal static bool OffBefore { get { return S.Off; } }

        public static bool Seen(string id) { return S.Seen.Contains(id); }


        public static string Showing { get; private set; }


        public static string Pick(Battle b)
        {
            if (b == null || !On || Showing != null) return null;
            foreach (string id in Ids)
                if (!Seen(id) && Triggered(b, id)) return id;
            return null;
        }


        public static void Show(string id)
        {
            Showing = id;
            if (!S.Seen.Contains(id)) S.Seen.Add(id);
            Save();
            ProbeLog.Line("[情境说明] 出卡片：" + id);
        }

        public static void Close()
        {
            if (Showing == null) return;
            ProbeLog.Line("[情境说明] 关掉卡片：" + Showing);
            Showing = null;
        }






        private static bool Triggered(Battle b, string id)
        {
            switch (id)
            {
                case "ops": return true;
                case "alarm": return b.AlarmArmed;
                case "endturn": return b.Player != null && !b.Player.Down && b.Player.AP <= 0;
            }
            foreach (Unit u in b.Units)
            {
                if (u == null || u.IsAlly) continue;
                switch (id)
                {
                    case "vision": if (!u.Down && u.Mood == Mood.Unaware) return true; break;
                    case "challenge": if (!u.Down && (u.Mood == Mood.Challenging || u.Mood == Mood.Waiting)) return true; break;
                    case "cover": if (!u.Down && u.Gun != null && u.Gun.Weapon != null) return true; break;
                    case "downed": if (u.Down && u.Body == BodyState.Bleeding && !u.Pest) return true; break;
                }
            }
            return false;
        }

        public static string Title(string id)
        {
            switch (id)
            {
                case "ops": return Loc.T("nightrun.learn.ops_title");
                case "endturn": return Loc.T("nightrun.learn.endturn_title");
                case "vision": return Loc.T("nightrun.learn.vision_title");
                case "challenge": return Loc.T("nightrun.learn.challenge_title");
                case "cover": return Loc.T("nightrun.learn.cover_title");
                case "alarm": return Loc.T("nightrun.learn.alarm_title");
                case "downed": return Loc.T("nightrun.learn.downed_title");
            }
            return id;
        }


        public static string Body(string id, RulesConfig cfg)
        {
            switch (id)
            {
                case "ops": return BattleView.BasicsText(cfg);
                case "endturn": return Loc.T("nightrun.learn.endturn_body", KeyBinds.Name(KeyBinds.EndTurn));

                case "vision": return Loc.T("nightrun.learn.vision_body", cfg.VisionCells)
                    + (cfg.Stealth ? "\n" + Loc.T("nightrun.learn.vision_alert", cfg.AlertSuspectAt, cfg.AlertBarMax) + "\n" + Loc.T("nightrun.learn.vision_traits") : "");
                case "challenge": return Loc.T("nightrun.learn.challenge_body", Battle.OtherAp(cfg));
                case "cover": return Loc.T("nightrun.learn.cover_body");
                case "alarm": return Loc.T("nightrun.learn.alarm_body", Battle.AlarmCutApWith(cfg));
                case "downed": return Loc.T("nightrun.learn.downed_body", cfg.BleedOutTurns, Battle.OtherAp(cfg));
            }
            return "";
        }


        public static List<PonderDef> PondersOf(string id)
        {
            string[] names = id == "ops" ? new[] { "clicks", "moving" }
                : id == "vision" ? new[] { "sight" }
                : id == "challenge" ? new[] { "challenge" }
                : id == "cover" ? new[] { "cover" }
                : id == "downed" ? new[] { "search" }
                : id == "endturn" ? new[] { "moving" }
                : new string[0];
            var l = new List<PonderDef>();
            foreach (string n in names) l.AddRange(Ponders.All.FindAll(d => d.Source == NightRunMod.Id && d.Name == n));
            return l;
        }




        internal static void DevReset(bool on)
        {
            _mem = new State();
            _mem.Off = !on;
            Showing = null;
        }

        internal static string DevNote()
        {
            State s = S;
            return "开启=" + !s.Off + "，开着的卡=" + (Showing ?? "无") + "，见过=" + string.Join(",", s.Seen.ToArray());
        }
    }
}
