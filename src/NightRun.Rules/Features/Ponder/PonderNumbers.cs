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
                ArmorKit kit = b.Find(h.Victim).Kit ?? new ArmorKit();
                var a = new Armored { Pierce = ArmorDefs.StrikeOf(h.Shot.Volley.Gun, h.Shot.Volley.Rounds, b.Cfg).Pierce };
                DamageCalc guard, eff, after;
                kit.Absorb(DamageCalc.Of(h.Shot.Raw), 0, b.Cfg, out guard, out eff, out after);
                a.Guard = (double)guard.Num / guard.Den; a.Eff = (double)eff.Num / eff.Den;
                kit.Absorb(DamageCalc.Of(h.Shot.Raw), a.Pierce, b.Cfg, out guard, out eff, out after);
                a.GuardUsed = (double)guard.Num / guard.Den; a.EffUsed = (double)eff.Num / eff.Den; a.After = (double)after.Num / after.Den;
                return of(p, h, a);
            });
        }
    }
}
