using System;
using System.Text;

namespace NightRun
{







    internal sealed class ForeignScanGuard
    {

        public const string FileName = "foreign_scan_guard.txt";

        public const string FinishMark = "finish";

        public string Sig = "";
        public string Busy = "";
        public int Fails;

        public string Stuck = "";


        public bool Blocked { get { return Fails >= 1; } }

        private static bool _readWarned, _writeWarned;


        public float WriteSeconds;

        private static void WarnRead(Exception e)
        {
            if (_readWarned) return;
            _readWarned = true;
            ProbeLog.Line("!! [枪池] 读认枪保底记录出错，扫描照常进行：" + e.GetType().Name + ": " + e.Message);
        }

        private static void WarnWrite(Exception e)
        {
            if (_writeWarned) return;
            _writeWarned = true;
            ProbeLog.Line("!! [枪池] 写认枪保底记录出错，扫描照常进行：" + e.GetType().Name + ": " + e.Message);
        }


        public static string SigOf(int idCount) { return (UpdateNotice.ModVersion ?? "") + "|" + idCount; }


        public static ForeignScanGuard Read(string sig)
        {
            var g = new ForeignScanGuard { Sig = sig ?? "" };
            string text = null;
            try { text = ModHelper.ReadModDataFileText(NightRunMod.Id, FileName); }
            catch (Exception e) { WarnRead(e); return g; }
            if (string.IsNullOrEmpty(text)) return g;
            string fileSig = null;
            int fails = 0;
            string busy = "";
            string stuck = "";
            foreach (string raw in text.Replace("\r", "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                int p = line.IndexOf('|');
                if (p <= 0) continue;
                string key = line.Substring(0, p);
                string val = p + 1 < line.Length ? line.Substring(p + 1) : "";
                if (key == "sig") fileSig = val;
                else if (key == "busy") busy = val;
                else if (key == "fails") { int n; if (int.TryParse(val, out n)) fails = n; }
                else if (key == "stuck") stuck = val;
            }
            if (fileSig != sig) return g;
            g.Fails = Math.Max(0, fails);
            g.Busy = busy;
            g.Stuck = stuck;
            return g;
        }





        public string NoteStalled(string sig)
        {
            if (string.IsNullOrEmpty(Busy)) return null;
            Stuck = Busy;
            Fails++;
            Busy = "";
            Write(sig);
            return Stuck;
        }


        public void BeginItem(string id, string sig)
        {
            Busy = id ?? "";
            Write(sig);
        }


        public void Finish(string sig)
        {
            Busy = FinishMark;
            Write(sig);
        }


        public void Complete(string sig)
        {
            Busy = "";
            Fails = 0;
            Stuck = "";
            Write(sig);
        }


        public void ClearBusy(string sig)
        {
            Busy = "";
            Write(sig);
        }


        public static void Clear()
        {
            try { ModHelper.WriteModDataFileText(NightRunMod.Id, FileName, ""); }
            catch (Exception e) { WarnWrite(e); }
        }

        internal void Write(string sig)
        {
            var sb = new StringBuilder();
            sb.Append("sig|").Append(sig ?? "").Append('\n');
            sb.Append("busy|").Append(Busy ?? "").Append('\n');
            sb.Append("fails|").Append(Fails).Append('\n');
            sb.Append("stuck|").Append(Stuck ?? "").Append('\n');
            float t0 = UnityEngine.Time.realtimeSinceStartup;
            try { ModHelper.WriteModDataFileText(NightRunMod.Id, FileName, sb.ToString()); }
            catch (Exception e) { WarnWrite(e); }
            WriteSeconds += UnityEngine.Time.realtimeSinceStartup - t0;
        }
    }
}
