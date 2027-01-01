using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




















    internal static partial class GameBridge
    {

        internal sealed class ForeignScanInfo
        {
            public int Ids, Made, Failed, Guns, Ammo;
            public float Seconds;
            public float LastSeconds;
            public int Frames;
            public int UniqueIdBefore = -1, UniqueIdAfter = -1;
            public readonly List<string> Rows = new List<string>();
            public readonly List<string> Errors = new List<string>();
            public string Slowest = "";
        }

        internal static ForeignScanInfo LastForeignScan;
        private static int _foreignIdCount = -1;
        private static string _foreignKey = "";


        private static bool ScanCurrent(int n, RulesConfig cfg) { return n == _foreignIdCount && _foreignKey == GunRegistry.For(cfg).ScanKey; }
        private static void ScanDone(int n, RulesConfig cfg) { _foreignIdCount = n; _foreignKey = GunRegistry.For(cfg).ScanKey; }
        private static readonly Dictionary<int, string> _foreignAmmo = new Dictionary<int, string>();
        private static readonly Dictionary<string, string> _foreignGunName = new Dictionary<string, string>();


        private sealed class ForeignScan
        {
            public ForeignScanInfo Info;
            public List<string> Ids;
            public readonly HashSet<string> Seen = new HashSet<string>();
            public float SavedAt;
            public string Key = "";
            public int Next;


            public readonly List<string> GunIds = new List<string>();
            public int NextGun;
            public readonly List<WeaponSpec> Guns = new List<WeaponSpec>();
            public readonly Dictionary<int, string> Ammo = new Dictionary<int, string>();
            public readonly Dictionary<string, string> GunName = new Dictionary<string, string>();
            public readonly List<ForeignGunCache.AmmoName> AmmoNames = new List<ForeignGunCache.AmmoName>();

            public int NextScore;
            public float Spent;
            public float NotBefore;
            public readonly Dictionary<string, float> ItemSeconds = new Dictionary<string, float>();

            public ForeignScanGuard Guard;
            public string Sig;
            public bool VanillaOnly;
            public bool TimedOut;
            public readonly List<ForeignGunCache.Gun> Saved = new List<ForeignGunCache.Gun>();
            public readonly Dictionary<string, int> Knives = new Dictionary<string, int>();
            public readonly List<string> NotKnives = new List<string>();
            public bool Done { get { return Next >= Ids.Count && NextGun >= GunIds.Count && NextScore >= Guns.Count; } }
        }

        private static ForeignScan _scan;
        private static bool _scanning;
        private static bool _storeSwept;


        private const float SaveEvery = 2f;

        private const float ScanBudget = 0.004f;

        private const float RoomScanBudget = 1f;

        private const float SlowItemSeconds = 0.03f;

        private const float BackoffFactor = 3f;
        private static float? _devItemSlow;
        private static bool _skipCache;

        internal static void DevSetItemSlow(float? seconds) { _devItemSlow = seconds; }

        internal static bool DevScanResting { get { return _scan != null && _scan.NotBefore > Time.realtimeSinceStartup; } }


        internal static bool OwnItem(string id) { return ModItems.Registered.Contains(id) || id == UpdateNotice.BookId; }





        internal static void ReadyGuns(RulesConfig cfg)
        {
            ProbeLog.Try("登过枪的模组有没有关掉", GunRegistry.Refresh);
            try { EnsureForeignGuns(cfg); }
            finally { ProbeLog.Try("查登了底子的枪在不在", () => GunPool.SetMissing(MissingGuns(ReadItemIds(), cfg))); }
        }

        private static List<string> MissingGuns(List<string> ids, RulesConfig cfg)
        {
            var missing = new List<string>();
            if (ids == null || ids.Count == 0) return missing;
            var have = new HashSet<string>(ids);
            GunTable t = GunRegistry.For(cfg);
            foreach (string id in t.Order)
            {
                if (t.BaseOf(id) == null || t.EnemyPoolOf(id) == "none" || have.Contains(id)) continue;
                missing.Add(id);
                GunRegistry.Say("[登记枪] " + id + " 登了底子，物品目录里没有这件，敌人不拿它");
            }
            return missing;
        }






        internal static string GunName(string id, GunTable t)
        {
            if (t == null) t = GunRegistry.For(RunSession.Config);
            string key = t.NameKeyOf(id);
            if (key != null)
            {
                string s = Loc.T(key);
                if (s != key) return s;
                s = GameText.OfMod(t.KeySourceOf(id), key);
                if (s != key) return s;
                GunRegistry.Say("[登记枪] " + id + " 的 name_key：字表里没有 " + key + "，写物品自己的名字");
            }
            return ForeignGunName(id) ?? (t.Known(id) ? SampleName(id) : null) ?? Loc.T("nightrun.battle.weapon_pistol");
        }

        private static readonly Dictionary<string, string> _sampleNames = new Dictionary<string, string>();
        private static string SampleName(string id)
        {
            string name;
            if (_sampleNames.TryGetValue(id, out name)) return name;
            GameItem g = null;
            KnifeSlots.Sampling = true;
            try { g = DirectoryMaster.Create<GameItem>(id); if (g != null && !string.IsNullOrEmpty(g.name)) name = g.name; }
            catch (Exception e) { ProbeLog.Line("[枪池] 读 " + id + " 的名字出错：" + e.GetType().Name + ": " + e.Message); }
            finally { KnifeSlots.Sampling = false; }
            if (g != null) try { g.Destroy(); } catch (Exception) { }
            return _sampleNames[id] = name;
        }





        internal static void EnsureForeignGuns(RulesConfig cfg, bool force = false)
        {
            if (!force && !cfg.EnemyForeignGuns) return;
            List<string> ids = ReadItemIds();
            int n = ids != null ? ids.Count : 0;
            if (!force && ScanCurrent(n, cfg)) return;
            if (force || _scan == null || _scan.Info.Ids != n || _scan.Key != GunRegistry.For(cfg).ScanKey) { DropScan(); _scan = BeginScan(ids, cfg, force); }
            if (!force && _scan.TimedOut) return;
            try
            {
                float t0 = Time.realtimeSinceStartup;
                StepScan(_scan, force ? float.MaxValue : _devRoomBudget ?? RoomScanBudget, cfg, false);
                if (!_scan.Done) { PauseScan(_scan, Time.realtimeSinceStartup - t0); return; }
                _scan.Info.LastSeconds = Time.realtimeSinceStartup - t0;
                FinishScan(_scan, cfg);
                _scan = null;
                ScanDone(n, cfg);
            }
            catch (Exception)
            {

                AbandonScan();
                throw;
            }
        }




        private static void PauseScan(ForeignScan s, float seconds)
        {
            s.TimedOut = true;
            SaveScan(s);
            Publish(s);
            if (s.Guard != null) s.Guard.ClearBusy(s.Sig);
            ForeignGunScanTicker.StartNow();
            ProbeLog.Line("[枪池] 进房认枪到 " + seconds.ToString("0.00") + " 秒上限，认到 " + s.Next + "/" + s.Ids.Count + "、读枪 " + s.NextGun + "/" + s.GunIds.Count + "，剩下的回店里分帧认");
            ProbeLog.Flush();
        }

        private static float? _devRoomBudget;

        internal static void DevSetRoomScanBudget(float? seconds) { _devRoomBudget = seconds; }


        internal static bool BackgroundStep(RulesConfig cfg)
        {
            if (!cfg.EnemyForeignGuns) return false;
            if (_scan != null && _scan.Key != GunRegistry.For(cfg).ScanKey) DropScan();
            if (_scan == null)
            {
                List<string> ids = ReadItemIds();
                int n = ids != null ? ids.Count : 0;
                if (n == 0 || ScanCurrent(n, cfg)) return false;
                _scan = BeginScan(ids, cfg, _skipCache);
                _skipCache = false;
            }
            if (_scan.NotBefore > Time.realtimeSinceStartup) return true;
            StepScan(_scan, ScanBudget, cfg, true);
            _scan.Info.Frames++;
            if (!_scan.Done) return true;
            int count = _scan.Info.Ids;
            float t0 = Time.realtimeSinceStartup;
            FinishScan(_scan, cfg);
            _scan.Info.LastSeconds = 0f;
            _scan = null;
            ScanDone(count, cfg);
            ProbeLog.Line("[枪池] 店里认完最后一帧（交枪池、写日志）用时 " + (Time.realtimeSinceStartup - t0).ToString("0.000") + " 秒");
            return false;
        }


        internal static string DevScanState { get { return _scan == null ? "没有认到一半的" : "认到 " + _scan.Next + "/" + _scan.Ids.Count + "，读枪 " + _scan.NextGun + "/" + _scan.GunIds.Count; } }


        internal static void DevRestartBackgroundScan()
        {
            DropScan();
            _foreignIdCount = -1;
            _skipCache = true;
            LastForeignScan = null;
            ForeignGunScanTicker.StartNow();
        }


        internal static void DevForgetScan()
        {
            DropScan();
            _foreignIdCount = -1;
            LastForeignScan = null;
            _foreignAmmo.Clear();
            _foreignGunName.Clear();
            SetModAmmo(null, false);
            GunPool.SetBareGuns(new List<WeaponSpec>());
        }


        internal static void DevPrepareShopScan(bool skipCache)
        {
            DevForgetScan();
            _skipCache = skipCache;
        }


        internal static string DevForeignExtras()
        {
            var l = new List<string>();
            foreach (KeyValuePair<int, string> kv in _foreignAmmo) l.Add("弹 " + kv.Key + "=" + kv.Value);
            foreach (KeyValuePair<string, string> kv in _foreignGunName) l.Add("名 " + kv.Key + "=" + kv.Value);
            l.Sort(StringComparer.Ordinal);
            return string.Join("；", l.ToArray());
        }


        internal static bool DevBackgroundDone { get { return _scan == null && _foreignIdCount >= 0 && LastForeignScan != null; } }


        internal static List<string> DevScanIds() { return SortedScanIds(ReadItemIds(), RunSession.Config); }


        private static string ScanSig(int idCount, RulesConfig cfg) { return ForeignScanGuard.SigOf(idCount) + "|" + RecJson.Hex(RecJson.Hash(GunRegistry.For(cfg).KnownKey)); }


        internal static string DevForeignGuardSig()
        {
            List<string> ids = ReadItemIds();
            return ScanSig(ids != null ? ids.Count : 0, RunSession.Config);
        }


        internal static List<string> DevCatalogIds() { return ReadItemIds() ?? new List<string>(); }


        internal static ForeignScanGuard DevReadForeignGuard() { return ForeignScanGuard.Read(DevForeignGuardSig()); }

        private static bool _devGuardPlanted;


        internal static void DevWriteForeignGuard(string sig, string stuck, string busy, string skip = null)
        {
            var g = new ForeignScanGuard { Stuck = stuck ?? "", Busy = busy ?? "" };
            if (skip != null) g.Skip.Add(skip);
            g.Write(sig ?? "");
            _devGuardPlanted = true;
        }


        internal static void DevClearForeignGuard() { _devGuardPlanted = false; ForeignScanGuard.Clear(); }

        private static readonly string[] ScanDirectories = { "ModItemDirectory", "GunsItemDirectory" };

        private static List<string> ReadItemIds()
        {


            try
            {
                var all = new List<string>();
                foreach (string dir in ScanDirectories) all.AddRange(DirectoryMaster.GetIdentifierList<GameItem>(dir));
                return all;
            }
            catch (Exception e) { ProbeLog.Line("!! [枪池] 读物品目录出错：" + e.GetType().Name + ": " + e.Message); return null; }
        }


        private static ForeignScan BeginScan(List<string> ids, RulesConfig cfg, bool fresh)
        {
            var s = new ForeignScan { Info = new ForeignScanInfo { Ids = ids != null ? ids.Count : 0 }, Ids = new List<string>(), Key = GunRegistry.For(cfg).ScanKey };
            try { if (PlayerStore.Instance != null) s.Info.UniqueIdBefore = PlayerStore.Instance.currentUniqueId; } catch (Exception) { }
            if (ids == null) return s;
            s.Sig = ScanSig(s.Info.Ids, cfg);
            s.Guard = ForeignScanGuard.Read(s.Sig);
            string stalled = s.Guard.NoteStalled(s.Sig);
            string expected = _devGuardPlanted ? "（看板 434，无人测试预期）" : "";
            if (stalled != null)
                ProbeLog.Line("!! [枪池] 上次认枪没认完，停在 " + stalled + expected);
            _storeSwept = false;
            if (s.Guard.Blocked)
            {

                s.VanillaOnly = true;
                ProbeLog.Line("!! [枪池] 认枪收尾停住过两次，这套模组下敌人只用原版枪" + expected);
                return s;
            }
            List<string> all = SortedScanIds(ids, cfg);
            if (all.RemoveAll(s.Guard.Skip.Contains) > 0)
                ProbeLog.Line("!! [枪池] 这几件认的时候停住过两次，这套模组下跳过：" + string.Join("、", s.Guard.Skip.ToArray()) + expected);
            ForeignGunCache c = fresh ? null : ForeignGunCache.Read();
            if (c != null) LoadSaved(s, c, all, cfg);
            foreach (string id in all) if (!s.Seen.Contains(id)) s.Ids.Add(id);
            s.SavedAt = Time.realtimeSinceStartup;
            return s;
        }


        private static List<string> SortedScanIds(List<string> ids, RulesConfig cfg)
        {
            var list = new List<string>();
            if (ids == null) return list;
            GunTable known = GunRegistry.For(cfg);
            var sorted = new List<string>(ids);
            sorted.Sort(StringComparer.Ordinal);
            var seen = new HashSet<string>();
            foreach (string id in sorted)
            {
                if (string.IsNullOrEmpty(id) || !seen.Add(id) || known.Known(id) || OwnItem(id)) continue;
                list.Add(id);
            }
            return list;
        }


        private static void StepScan(ForeignScan s, float budget, RulesConfig cfg, bool throttle)
        {
            float t0 = Time.realtimeSinceStartup;
            _scanning = true;
            try
            {
                while (!s.Done)
                {
                    string itemId = s.Next < s.Ids.Count ? s.Ids[s.Next] : s.NextGun < s.GunIds.Count ? s.GunIds[s.NextGun] : s.Guns[s.NextScore].Id;
                    float i0 = Time.realtimeSinceStartup;
                    if (s.Next < s.Ids.Count) ScanOne(s, cfg);
                    else if (s.NextGun < s.GunIds.Count) ReadOneGun(s, cfg);
                    else ScoreOne(s, cfg);
                    if (_devItemSlow.HasValue) while (Time.realtimeSinceStartup - i0 < _devItemSlow.Value) { }
                    float now = Time.realtimeSinceStartup, d = now - i0;
                    float prev;
                    s.ItemSeconds.TryGetValue(itemId, out prev);
                    s.ItemSeconds[itemId] = prev + d;
                    if (throttle && d > SlowItemSeconds) { s.NotBefore = now + d * BackoffFactor; break; }
                    if (now - t0 >= budget) break;
                }
            }
            finally { _scanning = false; }
            s.Spent += Time.realtimeSinceStartup - t0;
            if (Time.realtimeSinceStartup - s.SavedAt >= SaveEvery) SaveScan(s);
        }


        private static void ScanOne(ForeignScan s, RulesConfig cfg)
        {
            ForeignScanInfo info = s.Info;
            string id = s.Ids[s.Next++];
            s.Guard.BeginItem(id, s.Sig);
            GameItem g = null;
            KnifeSlots.Sampling = true;
            try { g = DirectoryMaster.Create<GameItem>(id); }
            catch (Exception e) { info.Failed++; if (info.Errors.Count < 20) info.Errors.Add(id + "：" + e.GetType().Name + ": " + e.Message); }
            finally { KnifeSlots.Sampling = false; }
            if (g == null) return;
            info.Made++;
            bool keep = true;
            try
            {
                int slots = KnifeSlots.ForeignSlotsOf(g, cfg);
                if (slots > 0) s.Knives[id] = slots; else s.NotKnives.Add(id);
            }
            catch (Exception e) { keep = false; if (info.Errors.Count < 20) info.Errors.Add(id + " 认刀：" + e.GetType().Name + ": " + e.Message); }
            try
            {
                int key;
                if (IsGunItem(g)) { s.GunIds.Add(id); keep = false; }
                else if (AmmoKeyOf(g, out key))
                {
                    keep = false;
                    int cal = AmmoKeys.Caliber(key);
                    bool standard = AmmoKeys.Kind(key) == AmmoKind.Standard;
                    string name = g.name;
                    if (!string.IsNullOrEmpty(name)) s.AmmoNames.Add(new ForeignGunCache.AmmoName { Caliber = cal, Standard = standard, Id = id, Name = name });
                    if (standard)
                    {
                        info.Ammo++;
                        if (!s.Ammo.ContainsKey(cal)) s.Ammo[cal] = id;
                        LearnCalibers(new List<GameItem> { g }, cfg);
                    }
                }
            }
            catch (Exception e) { keep = false; if (info.Errors.Count < 20) info.Errors.Add(id + " 读标签：" + e.GetType().Name + ": " + e.Message); }
            finally { DestroySample(g, info); }
            if (keep) s.Seen.Add(id);
        }


        private static void ReadOneGun(ForeignScan s, RulesConfig cfg)
        {
            ForeignScanInfo info = s.Info;
            string id = s.GunIds[s.NextGun++];
            s.Guard.BeginItem(id, s.Sig);
            GameItem g = null;
            KnifeSlots.Sampling = true;
            try { g = DirectoryMaster.Create<GameItem>(id); }
            catch (Exception e) { if (info.Errors.Count < 20) info.Errors.Add(id + " 重造：" + e.GetType().Name + ": " + e.Message); }
            finally { KnifeSlots.Sampling = false; }
            if (g == null) return;
            try
            {
                WeaponSpec w = GunSpec(g, cfg);
                if (w != null && w.IsGun)
                {
                    s.Guns.Add(w);
                    string name = null;
                    try { name = g.name; } catch (Exception) { }
                    if (!string.IsNullOrEmpty(name)) s.GunName[id] = name;
                    s.Saved.Add(new ForeignGunCache.Gun
                    {
                        Id = id, Name = name, Caliber = w.Caliber, Stats = NightStats(g, cfg), Size = Tag(g, "GUN_SIZE_TAG"), Attachments = ExternalMods(g),
                        Suppressed = Tag(g, "GUN_SUPPRESSED_TAG"), Traits = TraitsOf(g, cfg, null), Flags = ForeignGunCache.Gun.FlagsOf(w), Parts = w.Parts, Special = w.Special, Repairability = w.Repairability,
                    });
                }
                if (w == null || !w.IsGun || Calibers.IsBuiltin(w.Caliber)) s.Seen.Add(id);
            }
            catch (Exception e) { if (info.Errors.Count < 20) info.Errors.Add(id + " 读枪：" + e.GetType().Name + ": " + e.Message); }
            finally { DestroySample(g, info); }
        }


        private static void ScoreOne(ForeignScan s, RulesConfig cfg)
        {
            ForeignScanInfo info = s.Info;
            WeaponSpec w = s.Guns[s.NextScore++];
            s.Guard.BeginItem(w.Id, s.Sig);
            try { GunPool.Score(w, cfg); }
            catch (Exception e) { if (info.Errors.Count < 20) info.Errors.Add(w.Id + " 算分：" + e.GetType().Name + ": " + e.Message); }
        }

        private static string SlowestOf(ForeignScan s)
        {
            var l = new List<KeyValuePair<string, float>>(s.ItemSeconds);
            l.Sort((a, b) => b.Value.CompareTo(a.Value));
            var parts = new List<string>();
            for (int i = 0; i < l.Count && i < 5; i++) parts.Add(l[i].Key + " " + (l[i].Value * 1000f).ToString("0") + " 毫秒");
            return string.Join("；", parts.ToArray());
        }

        private static void DestroySample(GameItem g, ForeignScanInfo info)
        {
            try { g.Destroy(); }
            catch (Exception e) { if (info.Errors.Count < 20) info.Errors.Add(g.identifier + " 销毁：" + e.GetType().Name + ": " + e.Message); }
        }


        private static void DropScan()
        {
            ForeignScan s = _scan;
            _scan = null;
            if (s == null || s.Guard == null) return;
            try { SaveScan(s); }
            finally { s.Guard.ClearBusy(s.Sig); }
        }


        internal static void AbandonScan() { ProbeLog.Try("丢下认到一半的枪", DropScan); }


        private static void FinishScan(ForeignScan s, RulesConfig cfg)
        {
            ForeignScanInfo info = s.Info;
            if (s.VanillaOnly)
            {


                _foreignAmmo.Clear();
                _foreignGunName.Clear();
                SetModAmmo(null, false);
                GunPool.SetBareGuns(new List<WeaponSpec>());
                info.Guns = 0;
                try { if (PlayerStore.Instance != null) info.UniqueIdAfter = PlayerStore.Instance.currentUniqueId; } catch (Exception) { }
                info.Seconds = s.Spent;
                LastForeignScan = info;
                ProbeLog.Line("[枪池] 认别人 mod 的枪：认枪收尾停住过两次，这一遍不造样品（物品目录 " + info.Ids + " 个 id），敌人只用原版枪");
                ProbeLog.Flush();
                return;
            }
            info.Slowest = SlowestOf(s);
            if (s.Guard != null) s.Guard.Finish(s.Sig);
            List<WeaponSpec> guns = s.Guns;
            Publish(s);
            info.Guns = GunPool.BareGuns.Count;
            if (s.Guard != null)
            {
                GunTable t = GunRegistry.For(cfg);
                foreach (string id in t.Order)
                    if (t.RowKey(id) != "" && !t.Known(id) && !guns.Exists(g => g.Id == id)) GunRegistry.Say("[登记枪] " + id + " 登记了，物品目录里没认出这把枪（没有这件物品，或者它没有原版的枪那几个标签）");
            }
            GunPool pool = GunPool.For(cfg);
            foreach (WeaponSpec w in GunPool.BareGuns)
            {
                double sc = GunPool.Score(w, cfg);
                string nm;
                _foreignGunName.TryGetValue(w.Id, out nm);
                info.Rows.Add(w.Id + "|" + (nm ?? "") + "|口径 " + w.Caliber + "|分 " + sc.ToString("0.0") + "|档 " + pool.TierOf(sc));
            }
            if (s.Guard != null) s.Guard.Complete(s.Sig);
            SaveScan(s);
            try { if (PlayerStore.Instance != null) info.UniqueIdAfter = PlayerStore.Instance.currentUniqueId; } catch (Exception) { }
            info.Seconds = s.Spent;
            LastForeignScan = info;
            ProbeLog.Line("[枪池] 认别人 mod 的枪：物品目录 " + info.Ids + " 个 id，造了 " + info.Made + " 件样品（出错 " + info.Failed + "），认出别人的枪 " + info.Guns
                + " 把、普通弹 " + info.Ammo + " 种，用时 " + info.Seconds.ToString("0.00") + " 秒（" + (info.Frames > 0 ? "店里分 " + info.Frames + " 帧认，进房当场 " + info.LastSeconds.ToString("0.00") + " 秒" : "一口气认完") + "）；其中写保底记录 " + (s.Guard != null ? s.Guard.WriteSeconds : 0f).ToString("0.00") + " 秒；唯一编号 " + info.UniqueIdBefore + " → " + info.UniqueIdAfter);
            if (info.Slowest.Length > 0) ProbeLog.Line("[枪池] 最慢的 5 件：" + info.Slowest);
            foreach (string r in info.Rows) ProbeLog.Line("[枪池]   " + r);
            foreach (string e in info.Errors) ProbeLog.Line("!! [枪池]   " + e);
            ProbeLog.Flush();
        }




        private static void Publish(ForeignScan s)
        {
            var guns = new List<WeaponSpec>(s.Guns);
            guns.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            s.AmmoNames.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            _foreignAmmo.Clear();
            foreach (KeyValuePair<int, string> kv in s.Ammo) _foreignAmmo[kv.Key] = kv.Value;
            _foreignGunName.Clear();
            foreach (KeyValuePair<string, string> kv in s.GunName) _foreignGunName[kv.Key] = kv.Value;
            SetModAmmo(s.AmmoNames, s.Done);
            GunPool.SetBareGuns(guns);
        }


        private static string ModsSig()
        {
            var l = new List<string>();
            foreach (LoadedMod m in ModLoader.Mods)
            {
                if (!m.IsEnabled || m.Manifest.ID == NightRunMod.Id) continue;
                ModFingerprint f = m.Fingerprint;
                l.Add(m.Manifest.ID + "=" + (f == null ? "" + m.Manifest.ModVersion : f.Combined + "/" + f.FolderHash));
            }
            l.Sort(StringComparer.Ordinal);
            return RecJson.Hex(RecJson.Hash(string.Join("|", l.ToArray())));
        }


        private static void LoadSaved(ForeignScan s, ForeignGunCache c, List<string> scanIds, RulesConfig cfg)
        {
            var have = new HashSet<string>(scanIds);
            foreach (string id in c.Seen) if (have.Contains(id)) s.Seen.Add(id);
            bool modsChanged = c.Mods != ModsSig();
            foreach (ForeignGunCache.Gun g in c.Guns)
            {
                if (modsChanged) { s.Seen.Remove(g.Id); continue; }
                if (!have.Contains(g.Id)) continue;
                g.Name = CurrentName(g.Id, g.Name);
                if (!string.IsNullOrEmpty(g.Name)) s.GunName[g.Id] = g.Name;
                s.Saved.Add(g);
                s.Guns.Add(g.Build(cfg));
            }
        }


        private static string CurrentName(string id, string saved)
        {
            try { return GameText.OrDefault("Item", "item_" + id + "_name", saved); }
            catch (Exception e) { ProbeLog.Line("!! [枪池] 取 " + id + " 的名字出错：" + e.Message); return saved; }
        }


        private static void SaveScan(ForeignScan s)
        {
            if (s.Guard == null || s.VanillaOnly) return;
            s.SavedAt = Time.realtimeSinceStartup;
            if (s.Knives.Count > 0 || s.NotKnives.Count > 0)
            {
                ProbeLog.Try("刀改装槽：别的 mod 的刀", () => KnifeSlots.SetForeign(s.Knives, s.NotKnives));
                s.Knives.Clear();
                s.NotKnives.Clear();
            }
            var c = new ForeignGunCache { Mods = ModsSig() };
            c.Seen.AddRange(s.Seen);
            c.Seen.Sort(StringComparer.Ordinal);
            foreach (ForeignGunCache.Gun g in s.Saved) if (s.Seen.Contains(g.Id)) c.Guns.Add(g);
            c.Guns.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            if (c.SaveIfChanged()) ProbeLog.Line("[枪池] 认枪结果存到本地（看过 " + c.Seen.Count + " 件，别人的枪 " + c.Guns.Count + " 把）");
        }


        internal static string ForeignAmmoOf(int caliber)
        {
            string id;
            return _foreignAmmo.TryGetValue(caliber, out id) ? id : null;
        }


        internal static string DevAmmoIdOf(int caliber) { return AmmoIdOf(caliber); }


        internal static string ForeignGunName(string id)
        {
            string n;
            return id != null && _foreignGunName.TryGetValue(id, out n) ? n : null;
        }
    }





    internal class ForeignGunScanTicker : MonoBehaviour
    {
        private static GameObject _go;
        private static float _startAt = float.MaxValue;
        private static bool _warned;


        internal static void Boot()
        {
            if (_go != null) return;
            _go = new GameObject("nightrun_foreign_gun_scan");
            DontDestroyOnLoad(_go);
            _go.AddComponent<ForeignGunScanTicker>();
        }


        internal static void OnGameLoaded() { _startAt = Time.realtimeSinceStartup + 10f; }

        internal static void OnNewGame(string scenario) { OnGameLoaded(); }

        private static int _ticks;


        internal static bool DevIgnoreRun;


        internal static string DevState
        {
            get
            {
                float now = Time.realtimeSinceStartup;
                return "物件" + (_go != null ? "在" : "没了") + (_go != null && _go.GetComponent<ForeignGunScanTicker>() != null && _go.activeInHierarchy ? "、启用着" : "、没启用")
                    + "，Update 调过 " + _ticks + " 次，" + (_startAt == float.MaxValue ? "停着" : (now < _startAt ? "还要等 " + (_startAt - now).ToString("0.0") + " 秒" : "到点了"))
                    + "，有店存档 " + PlayerStore.HasInstance + "，店 " + (EmporiumEntry.Instance != null) + "，夜行里 " + RunSession.Active + (_warned ? "，出过错" : "");
            }
        }


        internal static void StartNow() { _startAt = Time.realtimeSinceStartup; }

        private void Update()
        {
            _ticks++;
            if (Time.realtimeSinceStartup < _startAt) return;
            if (!PlayerStore.HasInstance || EmporiumEntry.Instance == null || (RunSession.Active && !DevIgnoreRun)) return;

            long perf = PerfMeter.Now();
            try { if (!GameBridge.BackgroundStep(RunSession.Config)) _startAt = float.MaxValue; }
            catch (Exception e)
            {
                GameBridge.AbandonScan();
                _startAt = float.MaxValue;
                if (_warned) return;
                _warned = true;
                ProbeLog.Line("!! [枪池] 店里分帧认枪出错，之后进第一间房时再认: "+ e.GetType().Name + ": " + e.Message);
                ProbeLog.Flush();
            }
            PerfMeter.Add("店里分帧认枪", perf);
        }


        private void OnApplicationQuit() { GameBridge.AbandonScan(); }
    }
}
