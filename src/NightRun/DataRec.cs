using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using NightRun.Rules;

namespace NightRun
{












    internal static class DataRec
    {








        internal const int Format = 2;
        internal const string Folder = "records";

        internal const int KeepTrips = 200;

        private const string SaveIdKey = "nightrun.datarec.save_id";
        private const string TripsKey = "nightrun.datarec.trips";
        private const string OutingsKey = "nightrun.datarec.outings";


        internal sealed class Trip
        {
            public string SaveId;
            public int No;
            public Dictionary<string, object> Departure;
            public readonly List<object> Rooms = new List<object>();
            public Dictionary<string, object> OpenRoom;

            public readonly List<object> Rubble = new List<object>();

            public readonly List<object> Moves = new List<object>();
            public Dictionary<string, object> Route;
            public Dictionary<string, object> Settlement;
            public string Result;
            public bool Ended;

            public Dictionary<string, object> FrameTimes;

            public readonly List<GameItem> Loot = new List<GameItem>();
        }

        private static Trip _trip;
        internal static Trip Current { get { return _trip; } }




        public static void Boot()
        {
            ModHook.OnGameLoadedInit += () => ProbeLog.Try("数据记录：读档前", () => DropMemory("读档"));
            ModHook.OnNewGameStarted += s => ProbeLog.Try("数据记录：新开档", () => DropMemory("新开档"));
            ModHook.OnGameLoadedLate += () => { ProbeLog.Try("数据记录：读档后", OnLoaded); ProbeLog.Flush(); };
            ModHook.OnGoingSleepEarly += () => ProbeLog.Try("数据记录：睡前记出门", NoteOuting);
            ModHook.OnWakingUpLate += () => { ProbeLog.Try("数据记录：醒来", () => { NoteOuting(); WriteEcon("醒来"); }); ProbeLog.Flush(); };
            ModHook.OnAfterhourLeaveLate += id =>
            {
                if (id != NightRunMod.LocationId) return;

                ModHelper.Delay(NightRunMod.Id, 1f, () => { ProbeLog.Try("数据记录：回店", OnHome); ProbeLog.Flush(); });
            };
        }


        internal static void OnLoaded()
        {
            if (!PlayerStore.HasInstance) return;
            string sid = SaveId();
            RecoverInterrupted(sid);
            NoteOuting();
            WriteEcon("读档后");
        }




        internal static string SaveId()
        {
            string id = ModHelper.GetModData(NightRunMod.Id, SaveIdKey, "");
            if (string.IsNullOrEmpty(id))
            {
                id = Guid.NewGuid().ToString("N");
                ModHelper.SetModData(NightRunMod.Id, SaveIdKey, id);
                ProbeLog.Line("[数据记录] 这个存档第一次用到：生成存档编号 " + id);
            }
            return id;
        }

        internal static string Dir(string sid) { return Folder + "/" + sid + "/"; }
        internal static string StartPath(string sid, int no) { return Dir(sid) + no + ".start.json"; }
        internal static string EndPath(string sid, int no) { return Dir(sid) + no + ".end.json"; }
        internal static string EconPath(string sid) { return Dir(sid) + "econ.json"; }


        internal static SortedDictionary<int, bool[]> TripFiles(string sid)
        {
            var map = new SortedDictionary<int, bool[]>();
            List<string> files = null;
            ProbeLog.Try("数据记录：列文件", () => files = ModHelper.ListModDataFiles(NightRunMod.Id));
            if (files == null) return map;
            string dir = Dir(sid);
            foreach (string raw in files)
            {
                if (raw == null) continue;
                string f = raw.Replace('\\', '/');
                if (!f.StartsWith(dir, StringComparison.Ordinal)) continue;
                string name = f.Substring(dir.Length);
                int dot = name.IndexOf('.');
                int no;
                if (dot <= 0 || !int.TryParse(name.Substring(0, dot), NumberStyles.Integer, CultureInfo.InvariantCulture, out no)) continue;
                string rest = name.Substring(dot);
                bool[] has;
                if (!map.TryGetValue(no, out has)) map[no] = has = new bool[2];
                if (rest == ".start.json") has[0] = true;
                else if (rest == ".end.json") has[1] = true;
            }
            return map;
        }




        internal static void Depart(Dictionary<string, object> departure)
        {
            if (_trip != null && !_trip.Ended) WriteInterruptedFromMemory("上一趟没收尾又出发");
            _trip = null;
            string sid = SaveId();
            int last = ModHelper.GetModDataInt(NightRunMod.Id, TripsKey, 0);
            foreach (int n in TripFiles(sid).Keys) if (n > last) last = n;
            int no = last + 1;
            ModHelper.SetModDataInt(NightRunMod.Id, TripsKey, no);
            _trip = new Trip { SaveId = sid, No = no, Departure = departure };
            FrameStats.ResetTrip();
            Dictionary<string, object> doc = Header("start", sid);
            doc["trip"] = no;
            doc["departure"] = departure;
            Write(StartPath(sid, no), doc);
            ProbeLog.Line("[数据记录] 出发：第 " + no + " 趟，写了 " + StartPath(sid, no));
            Trim(sid, KeepTrips);
        }


        internal static void RoomIn(Dictionary<string, object> room)
        {
            if (_trip == null || _trip.Ended) return;
            _trip.OpenRoom = room;
            _trip.Rooms.Add(room);
        }


        internal static void RoomOut(Dictionary<string, object> after)
        {
            if (_trip == null || _trip.Ended || _trip.OpenRoom == null) return;
            foreach (KeyValuePair<string, object> kv in after) _trip.OpenRoom[kv.Key] = kv.Value;
            _trip.OpenRoom = null;
        }


        internal static void Finish(string result, Dictionary<string, object> route, Dictionary<string, object> settlement, IReadOnlyList<GameItem> loot)
        {
            if (_trip == null || _trip.Ended) return;
            _trip.Result = result;
            _trip.Route = route;
            _trip.Settlement = settlement;
            _trip.Ended = true;
            _trip.OpenRoom = null;
            if (loot != null) foreach (GameItem it in loot) if (it != null) _trip.Loot.Add(it);
            WriteEnd(_trip, null);
            ProbeLog.Line("[数据记录] 第 " + _trip.No + " 趟结算：" + result + "，写了 " + EndPath(_trip.SaveId, _trip.No));
        }


        internal static void OnHome()
        {
            Trip t = _trip;
            if (t == null) return;
            _trip = null;
            if (!t.Ended)
            {

                t.Result = "interrupted";
                t.Ended = true;
                WriteEnd(t, null);
                ProbeLog.Line("[数据记录] 第 " + t.No + " 趟没结算就回店：记成 interrupted");
                return;
            }
            var back = new List<object>();
            long total = 0;
            List<GameItem> owned = null;
            ProbeLog.Try("数据记录：店里的物品", () => owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllOwnedItems(false, true) : null);
            if (owned != null)
                foreach (GameItem it in t.Loot)
                {
                    if (it == null || !owned.Contains(it)) continue;
                    int count = Math.Max(1, it.unitCount);
                    long value = GameBridge.Worth(it);
                    total += value;
                    back.Add(Obj("id", it.identifier, "count", count, "uid", it.uniqueId, "value", value));
                }
            var brought = Obj("items", back, "value", total, "found", t.Loot.Count);
            WriteEnd(t, brought);
            ProbeLog.Line("[数据记录] 第 " + t.No + " 趟回店：带回 " + back.Count + " 件（共 " + total + "），重写了 " + EndPath(t.SaveId, t.No));
            if (t.Result == "extracted" || t.Result == "downed") DataAsk.AfterTrip("第 " + t.No + " 趟" + t.Result + "后回店");
        }

        private static void WriteEnd(Trip t, Dictionary<string, object> brought)
        {
            Dictionary<string, object> doc = Header("end", t.SaveId);
            doc["trip"] = t.No;
            doc["result"] = t.Result;
            doc["departure"] = t.Departure;
            doc["route"] = t.Route;
            doc["moves"] = t.Moves;

            doc["rooms"] = t.Rooms;
            doc["settlement"] = t.Settlement;
            doc["brought_back"] = brought;
            if (t.FrameTimes == null) t.FrameTimes = FrameStats.TripRecord();
            doc["frame_times"] = t.FrameTimes;
            Write(EndPath(t.SaveId, t.No), doc);
        }




        internal static void DropMemory(string why)
        {
            Trip t = _trip;
            _trip = null;
            if (t == null) return;
            if (t.Ended) { ProbeLog.Line("[数据记录] " + why + "：第 " + t.No + " 趟结算过、没回店，end.json 已写，带回的物品空着"); return; }
            t.Result = "interrupted";
            t.Ended = true;
            WriteEnd(t, null);
            ProbeLog.Line("[数据记录] " + why + "：第 " + t.No + " 趟没收尾，记成 interrupted");
        }


        internal static void DropCheatTrip()
        {
            Trip t = _trip;
            _trip = null;
            if (t == null) return;
            ModHelper.DeleteModDataFile(NightRunMod.Id, StartPath(t.SaveId, t.No));
            ModHelper.DeleteModDataFile(NightRunMod.Id, EndPath(t.SaveId, t.No));
            ProbeLog.Line("[数据记录] 第 " + t.No + " 趟开过试玩开关，记录删掉、不再记");
        }

        private static void WriteInterruptedFromMemory(string why)
        {
            Trip t = _trip;
            _trip = null;
            if (t == null || t.Ended) return;
            t.Result = "interrupted";
            t.Ended = true;
            WriteEnd(t, null);
            ProbeLog.Line("[数据记录] " + why + "：第 " + t.No + " 趟记成 interrupted");
        }


        internal static int RecoverInterrupted(string sid)
        {
            int fixedCount = 0;
            foreach (KeyValuePair<int, bool[]> kv in TripFiles(sid))
            {
                if (!kv.Value[0] || kv.Value[1]) continue;
                if (_trip != null && _trip.SaveId == sid && _trip.No == kv.Key) continue;
                object start = null;
                ProbeLog.Try("数据记录：读 start", () => start = RecJson.Parse(ModHelper.ReadModDataFileText(NightRunMod.Id, StartPath(sid, kv.Key))));
                Dictionary<string, object> doc = Header("end", sid);
                doc["trip"] = kv.Key;
                doc["result"] = "interrupted";
                doc["departure"] = RecJson.Obj(start, "departure");
                doc["route"] = null;
                doc["rooms"] = new List<object>();
                doc["settlement"] = null;
                doc["brought_back"] = null;
                doc["frame_times"] = null;
                doc["note"] = "recovered_on_load";
                doc["start_versions"] = Obj("nightrun_version", RecJson.GetStr(start, "nightrun_version", null), "game_version", RecJson.GetStr(start, "game_version", null));
                Write(EndPath(sid, kv.Key), doc);
                fixedCount++;
                ProbeLog.Line("[数据记录] 读档后补写第 " + kv.Key + " 趟（出发后没结束就退出了）：interrupted");
            }
            return fixedCount;
        }




        internal static int Trim(string sid, int keep)
        {
            SortedDictionary<int, bool[]> map = TripFiles(sid);
            int extra = map.Count - keep, gone = 0;
            if (extra <= 0) return 0;
            foreach (int no in new List<int>(map.Keys))
            {
                if (gone >= extra) break;
                int n = no;
                ProbeLog.Try("数据记录：删旧趟", () =>
                {
                    ModHelper.DeleteModDataFile(NightRunMod.Id, StartPath(sid, n));
                    ModHelper.DeleteModDataFile(NightRunMod.Id, EndPath(sid, n));
                });
                gone++;
            }
            ProbeLog.Line("[数据记录] 只留最近 " + keep + " 趟：删了最旧的 " + gone + " 趟");
            return gone;
        }




        internal static void NoteOuting()
        {
            if (!PlayerStore.HasInstance) return;
            int day = PlayerStore.Instance.lastAfterhourOutingDay;
            if (day <= 0) return;
            SortedSet<int> days = Outings();
            if (!days.Add(day)) return;
            var parts = new List<string>();
            foreach (int d in days) parts.Add(d.ToString(CultureInfo.InvariantCulture));
            ModHelper.SetModData(NightRunMod.Id, OutingsKey, string.Join(",", parts.ToArray()));
        }

        private static SortedSet<int> Outings()
        {
            var set = new SortedSet<int>();
            string s = ModHelper.GetModData(NightRunMod.Id, OutingsKey, "");
            foreach (string p in (s ?? "").Split(','))
            {
                int d;
                if (int.TryParse(p.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out d)) set.Add(d);
            }
            return set;
        }






        internal static void WriteEcon(string why)
        {
            if (!PlayerStore.HasInstance) return;
            PlayerStore ps = PlayerStore.Instance;
            string sid = SaveId();
            SortedSet<int> outings = Outings();
            var days = new List<object>();
            RunStats rs = ps.runStats;
            if (rs != null && rs.netWorthByDay != null)
                for (int i = 0; i < rs.netWorthByDay.Count; i++)
                {
                    int day = rs.seriesStartDay + i;
                    days.Add(Obj("day", day, "net_worth", rs.netWorthByDay[i],
                        "cash", rs.creditsByDay != null && i < rs.creditsByDay.Count ? (object)rs.creditsByDay[i] : null,
                        "went_out", outings.Contains(day)));
                }
            var network = new List<object>();
            if (ps.networkUpgrade != null)
                foreach (KeyValuePair<string, NetworkUpgrade> kv in ps.networkUpgrade)
                {
                    bool on = false;
                    try { on = kv.Value != null && kv.Value.IsUnlocked(); } catch (Exception) { }
                    if (on && !kv.Key.StartsWith(WildCalm.Prefix, StringComparison.Ordinal)) network.Add(kv.Key);
                }
            network.Sort((a, b) => string.CompareOrdinal((string)a, (string)b));
            Dictionary<string, object> doc = Header("econ", sid);
            doc["today"] = Obj("day", StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0, "cash", ps.playerCash);
            doc["start_type"] = ps.startType.ToString();
            doc["start_scenario"] = ps.startScenarioId;
            doc["starting_day"] = ps.startingDay;
            doc["perks"] = Perks();
            doc["startScenarioId"] = ModHelper.GetStartingScenarioId();
            doc["network_bought"] = network;
            doc["outing_days"] = new List<int>(outings);
            doc["days"] = days;
            Write(EconPath(sid), doc);
            ProbeLog.Line("[数据记录] econ.json（" + why + "）：" + days.Count + " 天，人脉已买 " + network.Count + " 条");
        }


        internal static List<object> Perks()
        {
            var l = new List<object>();
            if (!PlayerStore.HasInstance || PlayerStore.Instance.startingPerks == null) return l;
            foreach (StartingPerk p in PlayerStore.Instance.startingPerks) if (p != null) l.Add(p.id);
            return l;
        }



        internal static string Difficulty()
        {
            string d = null;
            try { d = ModHelper.GetDifficultyId(); } catch (Exception) { }
            return d;
        }

        internal static Dictionary<string, object> Header(string kind, string sid)
        {
            var d = new Dictionary<string, object>();
            d["format"] = Format;
            d["kind"] = kind;
            d["nightrun_version"] = UpdateNotice.ModVersion;
            d["game_version"] = Application.version;
            d["difficulty"] = Difficulty();
            d["save_id"] = sid;
            d["settings_changed"] = ChangedSettings();
            d["other_mods"] = OtherMods();
            return d;
        }


        internal static Dictionary<string, object> ChangedSettings()
        {
            var d = new Dictionary<string, object>();
            ProbeLog.Try("数据记录：读设置", () =>
            {
                ModConfig cfg = ModConfig.Find(NightRunMod.Id);
                if (cfg == null || cfg.Entries == null) return;
                foreach (ConfigEntry e in cfg.Entries)
                {
                    if (e == null) continue;
                    object v = e.BoxedValue, def = e.BoxedDefault;
                    if (Equals(v, def)) continue;
                    d[e.Key] = v is bool || v is int || v is float || v is string ? v : ConfigEntry.Format(v);
                }
            });
            return d;
        }


        internal static List<object> OtherMods()
        {
            var l = new List<object>();
            ProbeLog.Try("数据记录：读 mod 名单", () =>
            {
                List<LoadedMod> mods = ModLoader.Mods;
                if (mods == null) return;
                foreach (LoadedMod m in mods)
                {
                    if (m == null || m.Manifest == null || !m.IsEnabled || m.Manifest.ID == NightRunMod.Id) continue;
                    l.Add(Obj("id", m.Manifest.ID, "name", m.Manifest.Name, "version", m.Manifest.ModVersion));
                }
            });
            return l;
        }

#if !NR_RELEASE

        internal static void DevForgetMemory() { _trip = null; }
#endif




        internal static Dictionary<string, object> Obj(params object[] kv)
        {
            var d = new Dictionary<string, object>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1];
            return d;
        }

        private static void Write(string path, Dictionary<string, object> doc)
        {
            string text = RecJson.Pretty(doc) + "\n";
            ProbeLog.Try("数据记录：写 " + path, () => ModHelper.WriteModDataFileText(NightRunMod.Id, path, text));
        }
    }
}
