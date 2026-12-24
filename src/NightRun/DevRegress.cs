#if !NR_RELEASE
using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{















    internal static class DevRegress
    {
        public const ulong Seed = 20261124UL;
        public const string Slug = "regress";

        public static readonly string[] Map =
        {
            "..............",
            "...CP.........",
            "..............",
            "#######.######",
            "..............",
            ".......g......",
            "..............",
        };





        internal static bool VideoGun;
        public static readonly string[] MapVideo =
        {
            "..............",
            "...g..P..C....",
            "..h.......h...",
            "#######.######",
            "..............",
            "..............",
            "..............",
        };









        internal static bool VideoSneak;
        public static readonly string[] MapSneak =
        {
            "..............",
            "..............",
            "...P........C.",
            "..............",
            "........t.....",
            "..h...........",
            "......#.......",
        };













        internal static int VideoFight;
        public static readonly ulong[] FightSeeds = { 20261125088UL, 20261125002UL };

        private static readonly int[] FightGunLoaded = { 2, 4 };
        public static readonly string[] MapFight =
        {
            "..............",
            "..............",
            "....h...g.....",
            "..............",
            "...P..........",
            ".......t......",
            "..............",
        };












        internal static int VideoFlash;
        public static readonly ulong[] FlashSeeds = { 20261125101UL, 20261125102UL };
        public static readonly string[] MapFlash =
        {
            "..............",
            "..h...........",
            "........t.....",
            "...P....k.....",
            "..............",
            "......h.......",
            "..............",
        };


        public static readonly string[] BoxIds = { "shampoo", "med_keycard" };







        internal static bool GoodBox;
        public static readonly string[] GoodBoxIds = { "skincare_cream", "system_capped_neural_core", "pheromone_perfume" };
        public static readonly int[] GoodBoxTiers = { (int)LootTier.Jackpot, (int)LootTier.Hot, (int)LootTier.Hot };


        internal static bool Active;

        public static LayoutEntry Entry()
        {
            return new LayoutEntry { Site = LayoutCatalog.DenSite, Name = "回归房", Slug = Slug, Kind = RoomKind.Clear, Danger = 1, Layout = new RoomLayout(0, VideoFlash > 0 ? MapFlash : VideoFight > 0 ? MapFight : VideoSneak ? MapSneak : VideoGun ? MapVideo : Map) };
        }


        public static void Start()
        {
            if (!RunSession.Active) { ProbeLog.Line("[回归] 还没到夜行地点，进不了回归房"); return; }
            LayoutEntry e = Entry();
            Pos cell;
            Pos? alarm = null;
            int flash = VideoFlash > 0 ? Math.Min(VideoFlash, FlashSeeds.Length) : 0;
            int fight = flash == 0 && VideoFight > 0 ? Math.Min(VideoFight, FightSeeds.Length) : 0;
            ulong seed = flash > 0 ? FlashSeeds[flash - 1] : fight > 0 ? FightSeeds[fight - 1] : Seed;
            if (fight == 0 && flash == 0 && !VideoSneak && Alarms.PickCell(e.Layout, RunSession.Config, new Rng(Seed), out cell)) alarm = cell;
            var box = new List<BoxItem>();
            string[] ids = GoodBox ? GoodBoxIds : BoxIds;
            for (int i = 0; i < ids.Length; i++) box.Add(new BoxItem { Id = ids[i], Units = 0, Tier = GoodBox ? GoodBoxTiers[i] : 0 });
            var boxes = fight > 0 || flash > 0 ? new List<List<BoxItem>>() : new List<List<BoxItem>> { box };
            Active = true;
            string kit = RunSession.DevRegressPrep();
            RunSession.DevAfterBattleBuilt = b =>
            {
                if (flash > 0) { FlashCheck(b, flash); return; }
                if (fight > 0) { FightCheck(b, fight); return; }
                foreach (Unit u in b.Units) if (!u.IsAlly) u.Hp = 10;
                ProbeLog.Line("[回归] 房里的人血都调到 10（一枪打中就倒）");
                if (VideoSneak)
                {

                    foreach (Unit u in b.Units)
                    {
                        if (u.IsAlly) continue;
                        bool turn = u.HasNextFacing && u.NextFacing != u.Facing;
                        u.Facing = Dir.Right;
                        u.NextFacing = turn ? Dir.Down : Dir.Right;
                        ProbeLog.Line("[录像] 潜行：小偷 " + u.Pos + " 开局朝右，本回合" + (turn ? "转向下" : "不转向") + "，心情 " + u.Mood);
                    }
                }
            };
            if (flash > 0)
            {
                RunSession.DevSiteAlerted = true;
                ProbeLog.Line("[录像] 闪光弹双刀：种子 " + seed + "（F6 第 " + flash + " 档），房里的人一开局就知道你来了；" + kit);
            }
            else if (fight > 0)
            {
                RunSession.DevSiteAlerted = true;
                ProbeLog.Line("[录像] 聪明的战斗：种子 " + seed + "（F7 第 " + fight + " 档），房里的人一开局就知道你来了；" + kit);
            }
            ProbeLog.Line("[回归] 进回归房：种子 " + seed + "，报警器 " + (alarm.HasValue ? alarm.Value.ToString() : "没挑出来") + "，箱子 " + string.Join("、", ids) + (GoodBox ? "（录像用：值钱货）" : "") + "；" + kit);

            if (!RunSession.DevJump(e, true, seed, alarm, boxes)) { Active = false; RunSession.DevAfterBattleBuilt = null; RunSession.DevSiteAlerted = false; }
            ProbeLog.Flush();
        }





        private static void FightCheck(Battle b, int fight)
        {
            Unit p = b.Player;
            HeldItem r = p.Hands[1];
            Unit gun = null, pipe = null;
            foreach (Unit u in b.Units) { if (u.IsAlly) continue; if (u.Gun != null) gun = u; else pipe = u; }
            var bad = new List<string>();
            WeaponSpec w = r != null ? r.Weapon : null;
            if (w == null || w.Id != "revolver") bad.Add("右手不是左轮");
            else
            {
                if (w.HitPct != 75 || w.ShotsPerAction != 2 || w.Magazine != 7 || r.Loaded != 7) bad.Add("左轮 命中 " + w.HitPct + " 一次 " + w.ShotsPerAction + " 发 弹匣 " + r.Loaded + "/" + w.Magazine + "（预演：75、2、7/7）");
                if (b.JamChance(w) != 40) bad.Add("左轮卡壳率千分之 " + b.JamChance(w) + "（预演：40）");
            }
            if (p.Hands[0] != null) bad.Add("左手不空");
            if (!p.UtilityCrowbar) bad.Add("辅助格没有撬棍");
            if (p.Stamina != 3) bad.Add("体力 " + p.Stamina + "（预演：3）");
            if (p.Luck != 0) bad.Add("运气 " + p.Luck + "（预演：0）");
            if (p.Armor != 0 || p.Kit != null) bad.Add("身上有护甲");
            if (p.Pos != new Pos(3, 4)) bad.Add("你在 " + p.Pos);
            if (gun == null || gun.Pos != new Pos(8, 2) || gun.Intent.Kind != IntentKind.Reposition || gun.Gun.Loaded != FightGunLoaded[fight - 1])
                bad.Add("拿枪的 " + (gun == null ? "没有" : gun.Pos + " 意图 " + gun.Intent.Kind + " 弹匣 " + gun.Gun.Loaded) + "（预演：(8,2) Reposition 弹匣 " + FightGunLoaded[fight - 1] + "）");
            if (pipe == null || pipe.Pos != new Pos(7, 5) || pipe.Intent.Kind != IntentKind.Pursue || pipe.Intent.Dest != new Pos(4, 5))
                bad.Add("拿铅管的 " + (pipe == null ? "没有" : pipe.Pos + " 意图 " + pipe.Intent.Kind + "→" + pipe.Intent.Dest) + "（预演：(7,5) Pursue→(4,5)）");
            if (gun != null)
            {

                int mine = b.PreviewShot(1, gun).Chance, his = b.PreviewEnemyShot(gun).Chance;
                if (mine != 75 || his != 59) bad.Add("你打拿枪的 " + mine + "%、他打你 " + his + "%（预演：75%、59%）");
            }
            ProbeLog.Line("[录像] 聪明的战斗：开局" + (bad.Count == 0 ? "和规则层预演对得上" : "对不上：" + string.Join("；", bad.ToArray()))
                + "（你 " + p.Pos + " 生命 " + p.Hp + " 体力 " + p.Stamina + "，拿枪的弹匣 " + (gun != null ? gun.Gun.Loaded : -1) + "）");
        }




        private static void FlashCheck(Battle b, int flash)
        {
            Unit p = b.Player;
            Unit stick = null, knife = null;
            foreach (Unit u in b.Units) { if (u.IsAlly) continue; if (u.Kind == "thief_knife") knife = u; else if (u.Kind == "thief") stick = u; }
            var bad = new List<string>();
            WeaponSpec l = p.Hands[0] != null ? p.Hands[0].Weapon : null, r = p.Hands[1] != null ? p.Hands[1].Weapon : null;
            if (l == null || l.Class != WeaponClass.Blade) bad.Add("左手不是利器（" + (l == null ? "空" : l.Id + " " + l.Class) + "；预演：战斗匕首 Blade）");
            if (r == null || r.Class != WeaponClass.HeavyBlade) bad.Add("右手不是重利器（" + (r == null ? "空" : r.Id + " " + r.Class) + "；预演：战斗砍刀 HeavyBlade）");
            if (p.Items[(int)ItemKind.Flashbang] != 1) bad.Add("闪光弹 " + p.Items[(int)ItemKind.Flashbang] + " 颗（预演：1）");
            if (p.Stamina != 3) bad.Add("体力 " + p.Stamina + "（预演：3）");
            if (p.Luck != 0) bad.Add("运气 " + p.Luck + "（预演：0）");
            if (p.Armor != 0 || p.Kit != null) bad.Add("身上有护甲");
            if (p.Pos != new Pos(3, 3)) bad.Add("你在 " + p.Pos);
            if (stick == null || stick.Pos != new Pos(8, 2) || stick.Intent.Kind != IntentKind.Pursue || stick.Intent.Dest != new Pos(5, 2))
                bad.Add("拿铅管的 " + (stick == null ? "没有" : stick.Pos + " 意图 " + stick.Intent.Kind + "→" + stick.Intent.Dest) + "（预演：(8,2) Pursue→(5,2)）");
            if (knife == null || knife.Pos != new Pos(8, 3) || knife.Intent.Kind != IntentKind.Pursue || knife.Intent.Dest != new Pos(5, 3))
                bad.Add("拿刀的 " + (knife == null ? "没有" : knife.Pos + " 意图 " + knife.Intent.Kind + "→" + knife.Intent.Dest) + "（预演：(8,3) Pursue→(5,3)）");
            if (knife != null && stick != null)
            {
                int n = b.FlashedBy(new Pos(8, 3)).Count;
                if (n != 2) bad.Add("闪光弹落点 (8,3) 盖住 " + n + " 个人（预演：2）");
                int c0 = b.TwinStrikeChance(knife, 0), c1 = b.TwinStrikeChance(knife, 1);
                if (c0 != 85 || c1 != 85) bad.Add("连击命中 " + c0 + "%、" + c1 + "%（预演：85%、85%）");
                if (knife.Hp != 70 || stick.Hp != 70) bad.Add("血 " + stick.Hp + "、" + knife.Hp + "（预演：70、70）");
            }
            ProbeLog.Line("[录像] 闪光弹双刀：开局" + (bad.Count == 0 ? "和规则层预演对得上" : "对不上：" + string.Join("；", bad.ToArray()))
                + "（你 " + p.Pos + " 生命 " + p.Hp + " 体力 " + p.Stamina + "，左 " + (l != null ? l.Id : "空") + " 右 " + (r != null ? r.Id : "空") + "）");
        }


        internal static void BeforeCapture(Battle b)
        {
            if (!Active || b == null) return;
            Active = false;
            int n = 0;
            foreach (Unit u in b.Units)
                if (!u.IsAlly && u.Down && u.Gun != null && u.Gun.Weapon != null && !u.LeavesGun) { u.LeavesGun = true; n++; }
            ProbeLog.Line("[回归] 缴获：倒下的拿枪的人枪一律留下（改了 " + n + " 个）");
        }
    }

    internal static partial class RunSession
    {

        internal static Action<Battle> DevAfterBattleBuilt;


        internal static bool DevSiteAlerted;




        internal static string DevRegressPrep()
        {
            if (!Active || _state == null) return "还没出门";
            var parts = new List<string>();
            parts.Add(DevLoadoutClearGround());
            parts.Add(DevLoadoutClearBody());
            if (DevRegress.VideoFlash > 0)
            {


                if (_state.Items != null) _state.Items[(int)ItemKind.Flashbang] = 0;
                parts.Add(DevLoadoutPut("combat_knife", 1, 0, true));
                parts.Add(DevLoadoutPut("combat_machete", 1, 1, true));
                parts.Add(DevLoadoutPut("flashbang_grenade", 1, DevToGround, false));
            }
            else if (DevRegress.VideoFight > 0)
            {

                parts.Add(DevLoadoutPut("revolver", 1, 1, true));
                parts.Add(DevLoadoutPut(Abilities.CrowbarId, 1, 2, true));
            }
            else if (DevRegress.VideoSneak)
            {

            }
            else if (DevRegress.VideoGun)
            {
                parts.Add(DevLoadoutPut("revolver", 1, DevToGround, false));
                parts.Add(DevLoadoutPut("li_eat_snackbar", 1, DevToGround, false));
            }
            else
            {
                parts.Add(DevLoadoutPut("shotgun", 1, 1, true));
                parts.Add(DevLoadoutPut(SellerStock.Ammo12, 2, DevToGround, false));
                parts.Add(DevLoadoutPut("li_eat_snackbar", 1, DevToGround, false));
            }
            _state.Hp = -1;
            _state.Pain = 0;
            _state.States.Drop<BleedState>();
            _state.LightInjury = false;
            _state.HeavyInjury = false;
            _state.Stamina = 0;

            if (_state.Needs != null) { _state.Needs.Fed = Cfg.FedStart; _state.Needs.Water = Cfg.WaterStart; _state.Needs.Sick = false; _state.Needs.Poisoned = false; }
            parts.Add("血满、不流血、不疼、体力 0" + (_state.Needs != null ? "、饱食 " + _state.Needs.Fed + " 水分 " + _state.Needs.Water : "、这里不启用饱食水分"));
            return string.Join("；", parts.ToArray());
        }
    }
}
#endif
