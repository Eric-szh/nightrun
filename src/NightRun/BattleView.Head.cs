using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{










    internal static partial class BattleView
    {
        private static readonly Color HdPlate = new Color(0.078f, 0.067f, 0.106f, 0.88f);
        private static readonly Color HdTick = new Color(0.078f, 0.067f, 0.106f, 0.75f);
        private static readonly Color HdHp = new Color(0.82f, 0.28f, 0.26f), HdHpLost = new Color(0.29f, 0.12f, 0.16f);
        private static readonly Color HdArmor = new Color(0.49f, 0.82f, 0.85f), HdArmorLost = new Color(0.165f, 0.26f, 0.29f);
        private static readonly Color HdSteel = new Color(0.81f, 0.84f, 0.89f), HdNoShield = new Color(0.43f, 0.455f, 0.51f);
        private static readonly Color HdTemp = new Color(0.93f, 0.92f, 0.89f);
        private static readonly Color HdWhite = new Color(0.96f, 0.95f, 0.92f), HdGray = new Color(0.80f, 0.80f, 0.83f);
        private static readonly Color HdHot = new Color(1f, 0.45f, 0.39f), HdYellow = new Color(0.95f, 0.80f, 0.31f);


        private static readonly Color HdGrab = new Color(0.91f, 0.33f, 0.85f), HdGrabInk = new Color(0.094f, 0.063f, 0.133f), HdGrabEdge = new Color(1f, 0.84f, 0.98f);
        private const string HdGrabNameHex = "#FF82EC";


        internal const int HpPerPip = 10;


        private static float HdK { get { return _cell / HeadRow.Design; } }


        private static Sprite HdIcon(string icon)
        {
            if (icon == null) return null;
            Sprite s = Art.Get(icon.Replace("nr_icon_", "nr_hd_"));
            if (s == null) return Art.Get(icon);
            if (s.texture != null && s.texture.filterMode != FilterMode.Bilinear) s.texture.filterMode = FilterMode.Bilinear;
            return s;
        }


        private static TextMeshProUGUI HdText(RectTransform layer, float x, float y, float w, float h, float size, TextAlignmentOptions align, Color color, string text)
        {
            TextMeshProUGUI t = Ui.Text(layer, x, y, w, h, size, align, color, text);
            t.enableWordWrapping = false;
            t.fontStyle = FontStyles.Bold;
            return t;
        }


        private static float HdPx(RectTransform layer)
        {
            Canvas c = layer.GetComponentInParent<Canvas>();
            Canvas root = c != null ? c.rootCanvas : null;
            float s = root != null && root.transform.lossyScale.x > 0f ? root.scaleFactor * layer.lossyScale.x / root.transform.lossyScale.x : 1f;
            return s > 0f ? s : 1f;
        }


        private static void HdLine(RectTransform layer, float x, float y, float h)
        {
            float w = Mathf.Max(HdK, 1.02f / HdPx(layer));
            Ui.Box(layer, x - w / 2f, y, w, h, HdTick);
        }




        private static readonly Dictionary<int, HeadRow.Stack> _headStack = new Dictionary<int, HeadRow.Stack>();


        private static HeadRow.Stack StackOf(Unit u, float px, float py, bool bars, bool acts, bool status, bool wrap = false)
        {
            float bodyTop = py + _cell * 0.88f - _cell * BodyFrac(u);
            float extra = wrap ? HeadRow.ActsH * HdK : 0f;

            float top = HeadLimit();
            HeadRow.Stack st = HeadRow.Of(px, _cell, bodyTop, bars && Battle.ArmorMaxOf(u) > 0, !bars ? 0f : u.Id == Battle.HeroId ? HeadRow.MeBarH : HeadRow.BarH, acts, status, top + extra);
            if (extra > 0f) { st.Acts.Y -= extra; st.Acts.H += extra; st.Bar.Y -= extra; st.Armor.Y -= extra; st.Top -= extra; }
            return st;
        }




        private struct ArmorUi { public Image Shield, Fill; public TextMeshProUGUI Fix, Pct; public float Full; }

        private static ArmorUi DrawArmorBar(RectTransform over, Unit u, HeadRow.Box b)
        {
            ArmorUi a = ArmorBarLay(over, b);
            ArmorBarSet(a, u);
            return a;
        }


        internal static void ArmorParts(HeadRow.Box b, float k, out Rect guard, out Rect dur, out Rect eff)
        {
            guard = new Rect(b.X, b.Y, 34f * k, b.H);
            dur = new Rect(b.X + 34f * k, b.Y + 4f * k, (HeadRow.Wide - 34f - 34f) * k, 10f * k);
            eff = new Rect(b.X + b.W - 34f * k, b.Y, 34f * k, b.H);
        }


        private static ArmorUi ArmorBarLay(RectTransform over, HeadRow.Box b)
        {
            var a = new ArmorUi();
            if (b.H <= 0f) return a;
            float k = HdK;
            Rect guard, bar, eff;
            ArmorParts(b, k, out guard, out bar, out eff);
            float barX = bar.x, barW = bar.width, barY = bar.y, barH = bar.height;
            Ui.Box(over, b.X, b.Y, b.W, b.H, HdPlate);
            a.Shield = Ui.Box(over, b.X + 2f * k, b.Y + 3f * k, 12f * k, 12f * k, HdSteel);
            a.Shield.sprite = HdIcon("nr_icon_shield");
            a.Fix = HdText(over, b.X + 14.5f * k, b.Y, 20f * k, b.H, 14f * k, TextAlignmentOptions.Left, HdSteel, "");
            Ui.Box(over, barX, barY, barW, barH, HdArmorLost);
            a.Full = barW;
            a.Fill = Ui.Box(over, barX, barY, barW, barH, HdArmor);
            for (int i = 1; i < 5; i++) HdLine(over, barX + barW * i / 5f, barY, barH);
            a.Pct = HdText(over, b.X, b.Y, b.W - 2.5f * k, b.H, 14f * k, TextAlignmentOptions.Right, HdArmor, "");
            return a;
        }

        private static void ArmorBarSet(ArmorUi a, Unit u)
        {
            if (a.Fill == null) return;
            int dur = Battle.ArmorDurOf(u);
            int fix, pct;
            _b.ArmorShown(u, dur, out fix, out pct);
            ArmorBarPut(a, dur, Battle.ArmorMaxOf(u), fix, pct);
        }

        private static void ArmorBarPut(ArmorUi a, float dur, int max, int fix, int pct)
        {
            SetW(a.Fill, a.Full * Mathf.Clamp01(dur / Mathf.Max(1, max)));
            a.Fix.text = fix > 0 ? fix.ToString() : "";
            a.Pct.text = pct + "%";
            a.Shield.color = fix > 0 ? HdSteel : HdNoShield;

            float k = HdK;
            RectTransform rt = a.Shield.rectTransform;
            rt.anchoredPosition = new Vector2(a.Fill.rectTransform.anchoredPosition.x - (fix > 0 ? 32f : 23f) * k, rt.anchoredPosition.y);
        }


        private struct HpUi { public Image Fill, Temp; public TextMeshProUGUI Num; public float X, Full; public HpFx Fx; }

        private static HpUi DrawHpBar(RectTransform over, Unit u, HeadRow.Box b)
        {
            u = _b.Find(u.Id) ?? u;
            float y, h;
            HpUi a = HpBarLay(over, b, u.Id == Battle.HeroId, out y, out h);
            a.Fx = a.Fill.gameObject.AddComponent<HpFx>();
            a.Fx.Id = u.Id; a.Fx.X = a.X; a.Fx.Full = a.Full; a.Fx.Num = a.Num; a.Fx.Over = over; a.Fx.Box = b;
            a.Fx.Ghost = Ui.Box(over, a.X, y, a.Full, h, HdWhite);
            a.Fx.Most = Ui.Box(over, a.X, y, a.Full, h, HdMostA);
            a.Fx.Lost = Ui.Box(over, a.X, y, a.Full, h, HdWhite);
            HpBarPips(over, a, y, h, u.MaxHp, ShownTemp(u));
            HpBarSet(a, u);
            return a;
        }


        private static HpUi HpBarLay(RectTransform over, HeadRow.Box b, bool hero, out float y, out float h)
        {
            float k = HdK;
            y = b.Y + 4f * k; h = (hero ? 9f : 10f) * k;
            var a = new HpUi { X = b.X + 34f * k, Full = (HeadRow.Wide - 34f - 3f) * k };
            Ui.Box(over, b.X, b.Y, b.W, b.H, HdPlate);
            a.Num = HdText(over, b.X, b.Y, 34f * k, b.H, 16f * k, TextAlignmentOptions.Center, HdWhite, "");
            Ui.Box(over, a.X, y, a.Full, h, HdHpLost);
            a.Fill = Ui.Box(over, a.X, y, a.Full, h, HdHp);
            a.Temp = Ui.Box(over, a.X, y, a.Full, h, HdTemp);
            return a;
        }


        private static void HpBarPips(RectTransform over, HpUi a, float y, float h, int max, int temp)
        {
            float pip = a.Full * HpPerPip / Mathf.Max(1, max + temp);
            if (pip >= 5f * HdK && pip * HdPx(over) >= 5f)
                for (int i = 1; i * HpPerPip < max; i++) HdLine(over, a.X + i * pip, y, h);
        }

        private static void HpBarSet(HpUi a, Unit u)
        {
            if (a.Fill == null) return;
            int hp = Mathf.Max(0, ShownHp(u));
            float one = HpBarPut(a, hp, Mathf.Max(0, ShownTemp(u)), u.MaxHp);
            HpNote(u.Id, hp);
            a.Fx.Set(hp, one);
        }


        private static float HpBarPut(HpUi a, int hp, int temp, int max)
        {
            float one = a.Full / Mathf.Max(1, max + temp), w = Mathf.Min(a.Full, hp * one);
            SetW(a.Fill, w);
            SetW(a.Temp, Mathf.Min(a.Full - w, temp * one));
            RectTransform rt = a.Temp.rectTransform;
            rt.anchoredPosition = new Vector2(a.X + w, rt.anchoredPosition.y);
            return one;
        }

        private static void SetW(Image img, float w)
        {
            RectTransform rt = img.rectTransform;
            rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
            img.enabled = w > 0.01f;
        }




        private struct HeadAct
        {
            public string Icon, Text;
            public Color IconColor, TextColor;
            public bool Trait;

            public bool Struck;

            public bool NewRow;
        }


        private static readonly HashSet<string> HitIcons = new HashSet<string>
        {
            "nr_icon_fire", "nr_icon_charge", "nr_icon_sweep", "nr_icon_stab", "nr_icon_devour", "nr_icon_junk", "nr_icon_grenade"
        };





        private static List<HeadAct> HeadActs(Unit u, string icon, string icon2, string num, Color color, string trait)
        {
            var acts = new List<HeadAct>();
            if (trait != null) acts.Add(new HeadAct { Icon = trait, Text = "", IconColor = HdGray, Trait = true });
            if (CaptainOwnActs(u, acts)) return acts;
            Color main = color == Ui.Bad ? HdHot : color == Ui.Warn ? HdYellow : color;
            if (!u.Pest && u.Mood != Mood.Hostile)
            {
                if (icon != null) acts.Add(new HeadAct { Icon = icon, Text = num, IconColor = main, TextColor = main });
                return acts;
            }
            CardDef c = _b.CurrentCard(u);
            IntentKind k = u.Intent.Kind;
            string next = Loc.T("nightrun.card.head_next");
            if (num == next) acts.Add(new HeadAct { Text = next, TextColor = HdHot });
            bool walks = CardWalks(u, c);
            if (walks) acts.Add(new HeadAct { Icon = "nr_icon_move", Text = _b.CardMove(u).ToString(), IconColor = main, TextColor = HdWhite });

            string hit = icon != null && HitIcons.Contains(icon) ? icon : icon2 != null && HitIcons.Contains(icon2) ? icon2 : null, dmg = "", rest = "";
            if (Battle.IntentAttacksSoon(k) && (c == null || c.Attacks))
            {
                if (_b.IntentFires(u))
                {
                    dmg = GunDamageText(u, c, out rest);
                    if (hit == null) hit = "nr_icon_fire";
                }
                else if (_b.CardShownDamage(u) > 0)
                {
                    dmg = _b.CardShownDamage(u).ToString();
                    if (hit == null) hit = "nr_icon_hit";
                }
            }
            bool broken = _b.AttackBroken(u);
            if (hit != null) acts.Add(new HeadAct { Icon = hit, Text = dmg, IconColor = HdHot, TextColor = HdWhite, Struck = broken });
            if (rest != "") acts.Add(new HeadAct { Text = rest, TextColor = HdWhite, NewRow = true, Struck = broken });
            if (_b.EnemyWillKick(u)) acts.Add(new HeadAct { Icon = "nr_icon_kick", Text = "", IconColor = HdYellow, TextColor = HdYellow });

            string fx = c != null ? EffectIcon(c) : null;
            foreach (string i in new[] { icon, icon2, fx })
            {
                if (i == null || HitIcons.Contains(i) || (walks && (i == "nr_icon_move" || i == "nr_icon_pursue"))) continue;
                if (acts.Exists(a => a.Icon == i)) continue;
                bool bang = num == "!" && i == icon2 || num == "!" && icon2 == null && i == icon;
                acts.Add(new HeadAct { Icon = i, Text = bang ? "!" : "", IconColor = i == "nr_icon_bleed" ? HdHot : main, TextColor = main });
            }
            if (CaptainShows(u)) CaptainActs(u, acts);
            return acts;
        }





        private static string GunDamageText(Unit u, CardDef c, out string rest)
        {
            int shots, dmg = _b.EnemyShotShown(u, c, out shots);
            rest = "";
            ShotTaken taken = _b.TakenShots(u, _b.PreviewEnemyShot(u));
            if (!taken.Id.HasValue) return Times(dmg, shots);
            if (taken.All) return Loc.T("nightrun.battle.head_taken");
            rest = Times(taken.RestRaw > 0 ? taken.RestRaw : dmg, taken.Rest);
            return taken.Shared ? Loc.T("nightrun.battle.head_taken_part") : Loc.T("nightrun.battle.head_taken_first", taken.Shots);
        }

        private static string Times(int dmg, int shots) { return shots > 1 ? dmg + "×" + shots : dmg.ToString(); }

        private const float ActIcon = 18f, ActFont = 17f, ActSep = 6f, ActPad = 4f;


        private static void DrawActs(RectTransform over, Unit u, HeadRow.Box b, HeadLook look)
        {
            List<HeadAct> acts = look.Acts;
            if (acts.Count == 0 || b.H <= 0f) return;
            float k = HdK;
            var widths = new float[acts.Count];
            var lineOf = new int[acts.Count];
            var lines = new List<float> { ActPad * 2f };
            for (int i = 0; i < acts.Count; i++)
            {
                widths[i] = (acts[i].Icon != null ? ActIcon : 0f) + (string.IsNullOrEmpty(acts[i].Text) ? 0f : NumWidth(acts[i].Text, ActFont) + (acts[i].Icon != null ? 2f : 0f));
                bool wrap = acts[i].NewRow && i > 0;
                if (wrap) lines.Add(ActPad * 2f);
                lineOf[i] = lines.Count - 1;
                lines[lineOf[i]] += widths[i] + (i > 0 && !wrap ? ActSep : 0f);
            }
            var scale = new float[lines.Count];
            float w = 0f;
            for (int l = 0; l < scale.Length; l++)
            {
                scale[l] = k * Mathf.Min(1f, HeadRow.Wide / lines[l]);
                w = Mathf.Max(w, lines[l] * scale[l]);
            }
            float s = scale[0], x = b.X + (b.W - w) / 2f, lineH = b.H / lines.Count;
            bool grab = look.Grab;
            var row = new Rect(x, b.Y, w, b.H);
            Ui.Box(over, x, b.Y, w, b.H, grab ? HdGrab : HdPlate);
            if (grab)
            {
                float edge = Mathf.Max(2f * k, 1.02f / HdPx(over));
                Ui.Frame(over, x - edge, b.Y - edge, w + 2f * edge, b.H + 2f * edge, edge, HdGrabEdge);
                _devGrab.Add(u.Id);
            }
            Rect? trait = null;
            float y = b.Y;
            for (int i = 0; i < acts.Count; i++)
            {
                HeadAct a = acts[i];
                if (i == 0 || lineOf[i] != lineOf[i - 1])
                {
                    s = scale[lineOf[i]];
                    y = b.Y + lineOf[i] * lineH;
                    x = b.X + (b.W - lines[lineOf[i]] * s) / 2f + ActPad * s;
                }
                float at = x;
                if (a.Icon != null)
                {
                    Image img = Ui.Box(over, x, y + (lineH - ActIcon * s) / 2f, ActIcon * s, ActIcon * s, grab ? HdGrabInk : a.IconColor);
                    img.sprite = HdIcon(a.Icon);
                    at += (ActIcon + 2f) * s;
                }
                if (!string.IsNullOrEmpty(a.Text))
                    HdText(over, at, y, widths[i] * s, lineH, ActFont * s, TextAlignmentOptions.Left, grab ? HdGrabInk : a.Struck ? HdGray : a.TextColor, a.Struck ? "<s>" + a.Text + "</s>" : a.Text);
                if (a.Trait)
                {
                    trait = new Rect(x, y + (lineH - ActIcon * s) / 2f, ActIcon * s, ActIcon * s);
                    _devTrait[u.Id] = new KeyValuePair<string, Rect>(a.Icon, trait.Value);
                }
                x += (widths[i] + ActSep) * s;
            }

            float from = trait.HasValue && acts.Count > 1 ? trait.Value.xMax + ActSep * scale[0] / 2f : row.xMin;
            if (!trait.HasValue || acts.Count > 1)
                _headIcons.Add(new HeadIcon { Id = u.Id, X = from, Y = row.y, W = row.xMax - from, H = row.height, Cell = u.Pos, Tip = look.Tip });
            if (trait.HasValue)
                _headIcons.Add(new HeadIcon { Id = u.Id, X = row.xMin, Y = row.y, W = (acts.Count > 1 ? from : row.xMax) - row.xMin, H = row.height, Cell = u.Pos, Tip = look.TraitTip });
            _devActs[u.Id] = row;
        }

        private static readonly Dictionary<int, Rect> _devActs = new Dictionary<int, Rect>();
        private static readonly HashSet<int> _devGrab = new HashSet<int>();

        internal static bool DevGrabHead(Unit u) { return u != null && _devGrab.Contains(u.Id); }

        private static string ActsText(List<HeadAct> acts)
        {
            var s = new List<string>();
            foreach (HeadAct a in acts) s.Add((a.Icon != null ? a.Icon.Replace("nr_icon_", "") : "") + (string.IsNullOrEmpty(a.Text) ? "" : (a.Icon != null ? " " : "") + a.Text + (a.Struck ? "（划掉）" : "")));
            return string.Join("、", s.ToArray());
        }






        private static List<StatusEntry> HeadMarks(Unit u) { return MarksOf(_b, _b.Find(u.Id) ?? u); }

        private static List<StatusEntry> MarksOf(Battle b, Unit u)
        {
            var marks = new List<StatusEntry>();
            if (u.Body == BodyState.Dead || u.Body == BodyState.Fled)
            {

                if (b.IsGateCardCarrier(u)) foreach (StatusEntry e in StatusList.Other(b, u)) if (e.Key == "gate_card") marks.Add(e);
                return marks;
            }
            if (u.IsAlly)
            {
                if (u.Down && IsMate(u)) return marks;

                foreach (StatusEntry e in StatusList.Ours(b, u))
                    if (e.Icon == "nr_icon_aim" || e.Key == "bleed" || e.Key == "watch" || e.Key == "retaliate" || e.Key == "guard" || e.Key == "stun" || e.Key == "engaged" || e.Key == "card_suppress") marks.Add(e);
            }
            else foreach (StatusEntry e in StatusList.Other(b, u)) if (e.Icon != null) marks.Add(e);
            return marks;
        }

        private static void DrawStatus(Unit p)
        {
            p = _b.Player;
            Clear(_statusLayer);
            Clear(_tipLayer);
            _statusRects.Clear();
            _devHead.Clear();
            _devHeadNames.Clear();
            if (_b.IsOver && !_playing) return;
            foreach (Unit u in _b.Units)
            {
                List<StatusEntry> marks = HeadMarks(u);
                if (marks.Count == 0) continue;
                Pos upos = PosOf(u.Id);

                Color tailCol;
                string tail = MarkTail(u, marks, out tailCol);

                float k = HdK, size = 18f * k;
                HeadRow.Stack st;
                HeadRow.Box row;
                if (_headStack.TryGetValue(u.Id, out st) && st.Status.H > 0f) row = st.Status;
                else { st = StackOf(u, _ox + upos.X * _cell, _oy + upos.Y * _cell, false, false, true); row = st.Status; }
                RectTransform own = Ui.Rect(_statusLayer, "status_unit", 0f, 0f, CanvasW, CanvasH);
                HeadFollow.Begin(own, u.Id);
                HeadFrame frame = FrameOf(u, _ox + upos.X * _cell, _oy + upos.Y * _cell, st);
                own = HeadNode(own, frame);
                float tailW = tail == null ? 0f : (NumWidth(tail, 14f) + 2f) * k;
                HeadRow.Icons fit = HeadRow.Fit(row, marks.Count, 22f * k, tailW);
                Ui.Box(own, fit.X0 - 2f * k, row.Y, fit.W + 4f * k, row.H, HdPlate);
                _statusRects.Add(new KeyValuePair<HeadFrame, Rect>(frame, new Rect(fit.X0 - 2f * k, row.Y, fit.W + 4f * k, row.H)));
                var drawn = new List<string>();
                int n = fit.Shown + (fit.More ? 1 : 0);
                for (int i = 0; i < n; i++)
                {
                    float x = fit.X0 + i * fit.Step;
                    Image img = Ui.Box(own, x, row.Y, fit.Step, row.H, new Color(0f, 0f, 0f, 0f), true);
                    StatusIcon icon = img.gameObject.AddComponent<StatusIcon>();
                    if (i == fit.Shown)
                    {
                        var rest = new List<string>();
                        for (int j = i; j < marks.Count; j++) rest.Add(marks[j].Tip);
                        icon.Tip = string.Join("\n", rest.ToArray());
                        drawn.Add("+" + rest.Count);
                        HdText(own, x - 2f * k, row.Y, fit.Step + 4f * k, row.H, 12f * k, TextAlignmentOptions.Center, HdArmor, "+" + rest.Count);
                    }
                    else
                    {
                        icon.Tip = marks[i].Tip;
                        drawn.Add(marks[i].Name);
                        float d = Mathf.Min(size, fit.Step - k);
                        Ui.Box(own, x + (fit.Step - d) / 2f, row.Y + (row.H - d) / 2f, d, d, HeadColor(marks[i])).sprite = HdIcon(marks[i].Icon);
                    }
                    icon.X = upos.X; icon.Y = upos.Y;
                    icon.TipX = x + fit.Step / 2f; icon.TipY = row.Y;
                    _devHead.Add(new KeyValuePair<int, StatusIcon>(u.Id, icon));
                }
                if (tail != null) HdText(own, fit.X0 + n * fit.Step + k, row.Y, tailW, row.H, 14f * k, TextAlignmentOptions.Left, tailCol, tail);
                _devHeadNames[u.Id] = string.Join("、", drawn.ToArray());
            }
        }


        private static string MarkTail(Unit u, List<StatusEntry> marks, out Color color)
        {
            string tail = u.Body == BodyState.Bleeding ? u.BleedOutLeft.ToString() : null;
            color = HdHot;
            foreach (StatusEntry e in marks) if (e.Num > 0) { tail = "×" + e.Num; color = HdYellow; }
            if (tail == null) foreach (StatusEntry e in marks) if (e.Key == "calibrated") { tail = e.Name; color = HdYellow; }
            return tail;
        }


        private static Color HeadColor(StatusEntry e)
        {
            switch (e.Icon)
            {
                case "nr_icon_bleed": case "nr_icon_alarm": case "nr_icon_radio": return HdHot;
                case "nr_icon_chase": return Color.white;
                case "nr_icon_pain": return e.Tone == 2 ? HdHot : new Color(0.96f, 0.60f, 0.33f);
                case "nr_icon_aim": case "nr_icon_stun": case "nr_icon_watch": case "nr_icon_retaliate": case "nr_icon_dazzle":
                case "nr_icon_captain": case "nr_icon_guard": case "nr_icon_engaged": case "nr_icon_witness": case "nr_icon_gatecard": case "nr_icon_suppress": case "nr_icon_suppress2": case "nr_icon_suppress3": case "nr_icon_pinned": case "nr_icon_fear": case "nr_icon_linked": return HdYellow;
            }
            return HdArmor;
        }




        internal static List<KeyValuePair<string, Rect>> DevHeadRows(Unit u)
        {
            var l = new List<KeyValuePair<string, Rect>>();
            HeadRow.Stack s;
            if (u == null || !_headStack.TryGetValue(u.Id, out s)) return l;
            if (s.Armor.H > 0f) l.Add(new KeyValuePair<string, Rect>("护甲条", HeadPut(u.Id, R(s.Armor))));
            if (s.Bar.H > 0f) l.Add(new KeyValuePair<string, Rect>("血条", HeadPut(u.Id, R(s.Bar))));
            Rect acts;
            if (_devActs.TryGetValue(u.Id, out acts)) l.Add(new KeyValuePair<string, Rect>("意图", acts));
            if (s.Status.H > 0f) l.Add(new KeyValuePair<string, Rect>("状态", R(s.Status)));
            return l;
        }


        internal static float DevMapTop { get { return MapShown().yMin; } }

        private static Rect R(HeadRow.Box b) { return new Rect(b.X, b.Y, b.W, b.H); }


        internal static Rect? DevBarRect(Unit u)
        {
            HeadRow.Stack s;
            return u != null && _headStack.TryGetValue(u.Id, out s) && s.Bar.H > 0f ? R(s.Bar) : (Rect?)null;
        }


        internal static string DevActMove(int cells) { return "move " + cells; }
    }
}
