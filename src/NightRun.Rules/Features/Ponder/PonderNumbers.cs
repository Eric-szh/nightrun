using System;
using System.Collections.Generic;
using System.Globalization;

namespace NightRun.Rules
{

    internal sealed class PonderNumber
    {
        internal readonly string Name, Zh, En;

        internal readonly Func<PonderBeat, double?> Of;
        internal PonderNumber(string name, string zh, string en, Func<PonderBeat, double?> of) { Name = name; Zh = zh; En = en; Of = of; }
    }




    internal static class PonderNumbers
    {
        internal static readonly PonderNumber[] All =
        {
            Shot("damage", "打出去多少，没过护甲；只有枪有", "Damage before armor; guns only", (p, h) => h.Shot.Raw),
            Hit("dealt", "扣掉多少生命", "HP lost", (p, h) => h.HpBefore - h.HpAfter),
            Hit("left", "他还剩多少生命", "HP they have left", (p, h) => h.HpAfter),
            Hit("temp", "临时生命吃掉多少", "Taken by temporary HP", (p, h) => h.Temp),
            Hit("through", "过完护甲剩多少，没扣临时生命", "What gets through armor, before temporary HP", (p, h) => h.Through),
            Cut("guard", "打之前他的防护", "Their protection before the hit", (p, h, c) => c.Guard),
            Cut("eff", "打之前他的效率，百分之几", "Their efficiency before the hit, in percent", (p, h, c) => c.Eff),
            Cut("guard_used", "这一下真减了几点防护（穿甲算过）", "Protection this hit really met, after piercing", (p, h, c) => c.GuardUsed),
            Cut("eff_used", "这一下真减了百分之几（穿甲算过）", "Efficiency this hit really met, after piercing, in percent", (p, h, c) => c.EffUsed),
            Cut("after_guard", "减完防护、没减效率时剩多少", "What is left after protection, before efficiency", (p, h, c) => c.After),
            Cut("pierce", "这一下穿甲百分之几", "Armor piercing of this hit, in percent", (p, h, c) => c.Pierce),
            Hit("wear", "护甲掉了几点耐久", "Durability the armor lost", (p, h) => DurOf(p.Before, h.Victim) - DurOf(p.After, h.Victim)),
            new PonderNumber("shots", "这一下打了几发", "Shots fired", p => p.Shots),
            new PonderNumber("count", "从开头到这里一共打了他几下", "Times they were attacked so far", p => p.Count > 0 ? p.Count : (double?)null),
            new PonderNumber("cost", "花了几点行动点", "AP spent", p => p.Before.Player.AP - p.After.Player.AP),
            new PonderNumber("ammo", "做完以后弹匣剩几发", "Rounds left in the magazine afterwards", p => Gun(p) != null ? Gun(p).Loaded : (double?)null),
            new PonderNumber("mag", "弹匣装得下几发", "Magazine size", p => Gun(p) != null ? Gun(p).Capacity : (double?)null),
            new PonderNumber("hit", "tag 那一步：命中百分之几", "tag step: hit chance in percent", p => p.Tag != null ? p.Tag.Value.Hit : (double?)null),
            new PonderNumber("tagdmg", "tag 那一步：牌子上的伤害", "tag step: damage on the tag", p => p.Tag != null ? p.Tag.Value.Damage : (double?)null),
            new PonderNumber("pain", "这一下他的疼痛涨了多少", "Pain they gained", p => p.Hit != null ? p.After.Find(p.Hit.Victim).Pain - p.Before.Find(p.Hit.Victim).Pain : (double?)null),
            new PonderNumber("cells", "手上这把枪一发占几格后坐力格", "Recoil cells one shot of this gun fills", p => Gun(p) != null && KickCells.Has(Gun(p).Weapon) ? KickCells.PerShot(p.After.Cfg, Gun(p).Weapon) : (double?)null),
            new PonderNumber("bandshots", "band 那一步：这一轮几发", "band step: rounds in this pass", p => p.Step.Cell != null && p.Step.Cell2 != null ? p.Before.PreviewBand(PonderMoves.GunHand, p.Step.Cell.Value, p.Step.Cell2.Value).Total : (double?)null),
            new PonderNumber("pellets", "这把枪一枪几颗铅弹", "Pellets this gun fires per shot", p => Gun(p) != null && Gun(p).Weapon.Pellets > 0 ? Gun(p).Weapon.Pellets : (double?)null),
            new PonderNumber("range", "这把枪的射程", "This gun's range", p => Gun(p) != null ? p.After.RangeMaxFor(p.After.Hero, Gun(p).Weapon) : (double?)null),
            Class("short", "这类枪射程短几格", "How many tiles shorter this class's range is", d => -d.RangeDelta),
            Class("overflow", "这类枪命中超过 100% 时每点加百分之几伤害", "Damage percent per point of hit chance over 100 for this class", d => d.OverflowPct),
            Class("overpen", "这类枪几格以内过穿", "Within how many tiles this class over-penetrates", d => d.OverPenSixths.Length),
            Class("bandcells", "这类枪压一段每层少走几格", "Tiles of Move each layer of this class's suppression takes", d => d.BandCellsPerLayer),
            Class("bandmult", "这类枪压一段打出连发的几倍", "Suppression rounds as a multiple of a burst for this class", d => d.BandShotsMult),
            new PonderNumber("tiles", "tiles 那一步：亮出的格子最远几格", "tiles step: how far the lit tiles reach", p => p.Far),
            new PonderNumber("stamina", "花了几点体力", "Stamina spent", p => p.Before.Player.Stamina - p.After.Player.Stamina),
        };


        internal static string Fill(string text, PonderShow show, List<string> bad)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < text.Length;)
            {
                int from = text.IndexOf('{', i), to = from < 0 ? -1 : text.IndexOf('}', from);
                if (to < 0) { sb.Append(text, i, text.Length - i); break; }
                sb.Append(text, i, from - i);
                string key = text.Substring(from + 1, to - from - 1), got = Read(key, show);
                if (got == null) bad.Add("字里的 {" + key + "} 取不到数");
                sb.Append(got ?? text.Substring(from, to - from + 1));
                i = to + 1;
            }
            return sb.ToString();
        }

        private static string Read(string key, PonderShow show)
        {
            int dot = key.IndexOf('.');
            if (dot < 0) { object v = ConfigKeys.Get(show.Cfg, key); return v is int ? Text((int)v) : null; }
            PonderBeat beat = show.Beats.Find(x => x.Step.As == key.Substring(0, dot) && x.Before != null);
            PonderNumber n = Array.Find(All, x => x.Name == key.Substring(dot + 1));
            double? got = beat != null && n != null ? n.Of(beat) : null;
            return got != null ? Text(got.Value) : null;
        }

        private static string Text(double n) { return n.ToString("0.#", CultureInfo.InvariantCulture); }

        private static HeldItem Gun(PonderBeat p) { HeldItem h = p.After.Hero.Hands[PonderMoves.GunHand]; return h != null && h.Weapon != null && h.Weapon.IsGun ? h : null; }
        private static int DurOf(Battle b, int id) { Unit u = b.Find(id); return u.Kit != null ? u.Kit.Dur : 0; }


        private static PonderNumber Class(string name, string zh, string en, Func<GunClassDef, int> of)
        {
            return new PonderNumber(name, zh, en, p => Gun(p) != null ? of(p.After.Cfg.Class(Gun(p).Weapon.Kind)) : (double?)null);
        }

        private static PonderNumber Hit(string name, string zh, string en, Func<PonderBeat, PonderHit, double> of)
        {
            return new PonderNumber(name, zh, en, p => p.Hit != null ? of(p, p.Hit) : (double?)null);
        }
        private static PonderNumber Shot(string name, string zh, string en, Func<PonderBeat, PonderHit, double> of)
        {
            return new PonderNumber(name, zh, en, p => p.Hit != null && p.Hit.Shot != null ? of(p, p.Hit) : (double?)null);
        }


        private struct Armored { internal double Guard, Eff, GuardUsed, EffUsed, After; internal int Pierce; }

        private static PonderNumber Cut(string name, string zh, string en, Func<PonderBeat, PonderHit, Armored, double> of)
        {
            return Shot(name, zh + "；只有枪有", en + "; guns only", (p, h) =>
            {
                Battle b = p.Before;
                ArmorKit kit = b.Find(h.Victim).Kit;
                var a = new Armored { Pierce = ArmorDefs.StrikeOf(h.Shot.Volley.Gun, h.Shot.Volley.Rounds, b.Cfg).Pierce };
                ArmorKit.Show(kit, h.Shot.Raw, 0, b.Cfg, out a.Guard, out a.Eff, out a.After);
                ArmorKit.Show(kit, h.Shot.Raw, a.Pierce, b.Cfg, out a.GuardUsed, out a.EffUsed, out a.After);
                return of(p, h, a);
            });
        }
    }
}
