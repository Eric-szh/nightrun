using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal static partial class BattleView
    {




        internal static FigureLook HeroFigure(HeldItem[] hands, Func<int, GameItem> itemOf, Func<HeldItem, string> lookOf, bool bloody = false, bool cracked = false)
        {
            LookChoice c = Looks.Current;
            if (c.Mode == Looks.ModeUpload || !Looks.KitReady) return null;
            if (_figureBook == null) _figureBook = new FigureBook();
            bool woman;
            LookDef outfit, hair;
            string wears = HeroWears(c, out woman, out outfit, out hair), colors = (bloody ? "血" : "") + (cracked ? "裂" : "");

            int main, two;
            HandsHolding(hands, out main, out two);
            string cls = main >= 0 ? Looks.ClassOf(hands[main]) : null, cls2 = two >= 0 ? Looks.ClassOf(hands[two]) : null;
            FigureItem a = main >= 0 ? HeroItem(hands[main], cls, itemOf(main), lookOf(hands[main])) : null;
            FigureItem b = two >= 0 ? HeroItem(hands[two], cls2, itemOf(two), lookOf(hands[two])) : null;

            string dressed = wears + colors;
            string key = dressed + "|" + a?.Key + "|" + b?.Key + "|" + main + "|" + cls;
            FigureLook l;
            if (_figureLooks.TryGetValue(key, out l)) return l;
            FigureParts parts;
            if (!_figureParts.TryGetValue(dressed, out parts))
            {
                BodyDef man = _figureBook.Body(FigureBook.Man), body = _figureBook.Dressed(man, outfit, hair, woman);
                Dictionary<uint, Color32> map = Looks.Colors(c);
                try { parts = new FigureParts(body, _figureBook.Skeleton(body), name => Recolored(SheetOf(name), map), bloody, cracked); }
                catch (FormatException e) { FigureBook.Told(body.Id, e.Message + "，主角画成原来的整张图"); }
                _figureParts[dressed] = parts;
            }
            if (parts != null)
                try { l = new FigureLook(_figureBook, parts, a, b, main == 0, cls == "smg"); }
                catch (FormatException e) { FigureBook.Told(dressed, e.Message + "，不画会动的"); }
            return _figureLooks[key] = l;
        }


        private static string HeroWears(LookChoice c, out bool woman, out LookDef outfit, out LookDef hair)
        {
            woman = c.Body == "f";
            outfit = Looks.PickDef(_figureBook.Looks, false, woman, c.Outfit);
            hair = Looks.PickDef(_figureBook.Looks, true, woman, c.Hair);
            return "hero|" + outfit?.Id + "|" + hair?.Id + "|" + woman + "|" + c.Skin + "," + c.HairColor + "," + c.Shirt + "," + c.Pants;
        }


        private static NearFigure.Shot NearOf(int id, int hand)
        {
            NearFigure.Shot s = HeroNear(id, hand) ?? BodyNear(id, hand);
            if (s != null) return s;
            const float big = 2.5f;
            LookToken made = id == Battle.HeroId ? TokenOf(_b, _b.Hero, RunSession.HandItem, false) : null;
            if (made != null && made.Overlays.Count > 0) return NearFigure.Armed(made, hand, big);
            FigureLook look = FigureOf(_b.Find(id));
            if (look != null)
            {
                FigureShot c = null;
                FigureCel cel = look.Cel(look.Stand, 0, new FigureView(-67.5), hand, null, default(FigurePosture), true);
                c = cel.Shot;
                double[] tip = look.Second(hand) && c.Muzzle2 != null ? c.Muzzle2 : c.Muzzle;
                var size = new Vector2(c.Pix.W, c.Pix.H);
                return new NearFigure.Shot { Tex = cel.Sprite.texture, Size = size, Big = big * look.Scale, Pivot = size / 2f, Muzzle = tip != null ? new Vector2((float)tip[0] - c.X, (float)tip[1] - c.Y) : new Vector2(size.x * 0.75f, 0f) };
            }
            Image most = null;
            foreach (Image i in _uObj[id].GetComponentsInChildren<Image>())
                if (i.sprite != null && (most == null || i.rectTransform.rect.height > most.rectTransform.rect.height)) most = i;
            Sprite pic = most.sprite;
            Rect part = pic.textureRect;
            float one = 48f * most.rectTransform.rect.height / _cell / pic.rect.height;
            return new NearFigure.Shot
            {
                Tex = pic.texture, Uv = new Rect(part.x / pic.texture.width, part.y / pic.texture.height, part.width / pic.texture.width, part.height / pic.texture.height),
                Size = part.size, Big = big * one, Pivot = part.size / 2f, Muzzle = new Vector2(part.width * 0.85f, part.height * 0.35f),
            };
        }


        private static NearFigure.Shot HeroNear(int id, int hand)
        {
            LookChoice c = Looks.Current;
            if (id != Battle.HeroId || c.Mode == Looks.ModeUpload || !Looks.KitReady || _figureBook == null) return null;
            bool woman;
            LookDef outfit, hair;
            string wears = HeroWears(c, out woman, out outfit, out hair);
            BodyDef body = _figureBook.Dressed(_figureBook.Body(FigureBook.Man), outfit, hair, woman);
            Dictionary<uint, Color32> map = Looks.NearColors(c);
            WeaponSpec other = _b.WeaponInHand(1 - hand);
            return NearFigure.Make(wears, body, name => { Sprite s = Art.Get(name); return s != null ? Recolored(Framed(s), map) : null; },
                _b.WeaponInHand(hand), RunSession.HandItem(hand), other != null && other.IsGun ? other : null, RunSession.HandItem(1 - hand));
        }


        private static NearFigure.Shot BodyNear(int id, int hand)
        {
            FigureMemo m;
            WeaponSpec gun = _b.WeaponInHand(hand), other = _b.WeaponInHand(1 - hand);
            if (id == Battle.HeroId || gun == null || !gun.IsGun || !_figureMemo.TryGetValue(id, out m) || m.Look == null) return null;
            BodyDef body = m.Look.Parts.Body;
            string near;
            if (!body.Pictures.TryGetValue(BodyDef.Near, out near) || SheetOf(near) == null || Array.Exists(BodyDef.NearArms, a => !body.Pictures.ContainsKey(a))) return null;
            return NearFigure.Make("他|" + body.Id, body, SheetOf, gun, null, other != null && other.IsGun ? other : null, null);
        }


        internal static void HeroStand(RectTransform layer, FigureLook look, float px, float py, float cell)
        {
            float one = cell / FigureLook.CellPixels;
            var view = new FigureView(0);
            FigureActor.Place(look.Cel(look.Stand, 0, view, -1, null), view.Flip, new Vector2(px + cell / 2f, py + cell - FigureLook.Sole * one), one * look.Scale,
                Ui.Box(layer, 0f, 0f, 1f, 1f, Color.white), null);
        }





        private static void HandsHolding(HeldItem[] hands, out int main, out int two)
        {
            main = two = -1;
            if (hands == null) return;
            int holder = TwoHands.Holder(hands);
            if (holder >= 0) { main = holder; return; }
            PickHands(h => h >= hands.Length || Looks.ClassOf(hands[h]) == null ? -1 : Rank(hands[h]), out main, out two);
        }


        private static void PickHands(Func<int, int> rank, out int main, out int two)
        {
            main = two = -1;
            int right = rank(1), left = rank(0);
            if (right >= 0) main = 1;
            if (left < 0) return;
            if (main < 0) main = 0;
            else if (left > right) { two = 1; main = 0; }
            else two = 0;
        }

        private static int Rank(HeldItem h) { return h.Weapon == null ? 0 : h.Weapon.IsGun ? 2 : 1; }


        private static FigureItem HeroItem(HeldItem h, string cls, GameItem item, string changed)
        {
            string id = h.Weapon?.Id;
            if (item == null) return ItemFor(id, cls);
            HeldMods.Set mods = HeldMods.Of(item);
            string key = "手|" + item.identifier + "|" + changed + "|" + cls + "|" + mods.Key;
            FigureItem f;
            if (_figureItems.TryGetValue(key, out f)) return f;
            Sprite s = (changed != null ? Art.Get(changed) : null) ?? Looks.ItemIcon(item);
            Pix src = s != null ? HeldDownscale.SpritePixels(s) : null;
            if (src != null)
            {
                f = HeldPicture.ForFigure(src, cls, id != null && _b != null ? _b.Guns.Table.HoldOf(id) : null, mods);
            }
            if (f == null) { ProbeLog.Line("[外观] " + item.identifier + " 的图拿不到，手上照同一类的画"); return _figureItems[key] = ItemFor(id, cls); }
            f.Key = key;
            return _figureItems[key] = f;
        }

        private static Pix Recolored(Pix p, Dictionary<uint, Color32> map)
        {
            if (p == null) return null;
            var o = new Pix(p.W, p.H);
            for (int i = 0; i < p.P.Length; i++)
            {
                Color32 c = p.P[i], to;
                o.P[i] = c.a > 0 && map.TryGetValue(Looks.Rgb(c), out to) ? new Color32(to.r, to.g, to.b, c.a) : c;
            }
            return o;
        }
    }
}
