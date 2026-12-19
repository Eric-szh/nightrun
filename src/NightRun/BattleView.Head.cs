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


        internal static float HdPx(RectTransform layer)
        {
            Canvas c = layer.GetComponentInParent<Canvas>();
            Canvas root = c != null ? c.rootCanvas : null;
            float s = root != null && root.transform.lossyScale.x > 0f ? root.scaleFactor * layer.lossyScale.x / root.transform.lossyScale.x : 1f;
            return s > 0f ? s : 1f;
        }


        private static void HdLine(RectTransform layer, float x, float y, float h)
        {
            float w = Mathf.Max(HdK, 1.02f / HdPx(layer));
            NRD.RoomParts.Panel(layer, x - w / 2f, y, w, h, HdTick, false, _b);
        }




        private static readonly Dictionary<int, HeadRow.Stack> _headStack = new Dictionary<int, HeadRow.Stack>();

        private static HeadRow.Stack StackOf(Unit u, float px, float py, bool bars, bool acts, bool status)
        {
            float bodyTop = py + _cell * 0.88f - _cell * BodyFrac(u);
            // The district camera scrolls when loot raises the bag. A cached
            // row must move with the map, even while its actor is off screen.
            float top = NightRunRatDirector.HiveCommand.InDistrict(_b) ? BoardY : VTop;
            return HeadRow.Of(px, _cell, bodyTop, bars && Battle.ArmorMaxOf(u) > 0, !bars ? 0f : u.IsAlly ? HeadRow.MeBarH : HeadRow.BarH, acts, status, top + 1f);
        }




        internal struct ArmorUi { public Image Shield, Fill; public TextMeshProUGUI Fix, Pct; public float Full; }

        internal static ArmorUi DrawArmorBar(RectTransform over, Unit u, HeadRow.Box b)
        {
            var a = new ArmorUi();
            if (b.H <= 0f) return a;
            float k = HdK, barX = b.X + 34f * k, barW = (HeadRow.Wide - 34f - 34f) * k, barY = b.Y + 4f * k, barH = 10f * k;
            NRD.RoomParts.Panel(over, b.X, b.Y, b.W, b.H, HdPlate, false, _b);
            a.Shield = NRD.RoomParts.Panel(over, b.X + 2f * k, b.Y + 3f * k, 12f * k, 12f * k, HdSteel, false, _b);
            a.Shield.sprite = HdIcon("nr_icon_shield");
            a.Fix = HdText(over, b.X + 14.5f * k, b.Y, 20f * k, b.H, 14f * k, TextAlignmentOptions.Left, HdSteel, "");
            NRD.RoomParts.Panel(over, barX, barY, barW, barH, HdArmorLost, false, _b);
            a.Full = barW;
            a.Fill = NRD.RoomParts.Panel(over, barX, barY, barW, barH, HdArmor, false, _b);
            for (int i = 1; i < 5; i++) HdLine(over, barX + barW * i / 5f, barY, barH);
            a.Pct = HdText(over, b.X, b.Y, b.W - 2.5f * k, b.H, 14f * k, TextAlignmentOptions.Right, HdArmor, "");
            ArmorBarSet(a, u);
            return a;
        }

        internal static void ArmorBarSet(ArmorUi a, Unit u)
        {
            if (a.Fill == null) return;
            int dur;
            if (!(_playing && _visAr.TryGetValue(u.Id, out dur))) dur = Battle.ArmorDurOf(u);
            SetW(a.Fill, a.Full * Mathf.Clamp01((float)dur / Mathf.Max(1, Battle.ArmorMaxOf(u))));
            int fix, pct;
            _b.ArmorShown(u, dur, out fix, out pct);
            a.Fix.text = fix > 0 ? fix.ToString() : "";
            a.Pct.text = pct + "%";
            a.Shield.color = fix > 0 ? HdSteel : HdNoShield;

            float k = HdK;
            RectTransform rt = a.Shield.rectTransform;
            rt.anchoredPosition = new Vector2(a.Fill.rectTransform.anchoredPosition.x - (fix > 0 ? 32f : 23f) * k, rt.anchoredPosition.y);
        }


        internal struct HpUi { public Image Fill, Temp; public TextMeshProUGUI Num; public float X, Full; }

        internal static HpUi DrawHpBar(RectTransform over, Unit u, HeadRow.Box b)
        {
            float k = HdK, y = b.Y + 4f * k, h = (u.IsAlly ? 9f : 10f) * k;
            var a = new HpUi { X = b.X + 34f * k, Full = (HeadRow.Wide - 34f - 3f) * k };
            NRD.RoomParts.Panel(over, b.X, b.Y, b.W, b.H, HdPlate, false, _b);
            a.Num = HdText(over, b.X, b.Y, 34f * k, b.H, 16f * k, TextAlignmentOptions.Center, HdWhite, "");
            NRD.RoomParts.Panel(over, a.X, y, a.Full, h, HdHpLost, false, _b);
            a.Fill = NRD.RoomParts.Panel(over, a.X, y, a.Full, h, HdHp, false, _b);
            a.Temp = NRD.RoomParts.Panel(over, a.X, y, a.Full, h, HdTemp, false, _b);

            float pip = a.Full * HpPerPip / Mathf.Max(1, u.MaxHp + ShownTemp(u));
            if (pip >= 5f * k && pip * HdPx(over) >= 5f)
                for (int i = 1; i * HpPerPip < u.MaxHp; i++) HdLine(over, a.X + i * pip, y, h);
            HpBarSet(a, u);
            return a;
        }

        internal static void HpBarSet(HpUi a, Unit u)
        {
            if (a.Fill == null) return;
            int hp = Mathf.Max(0, ShownHp(u)), temp = Mathf.Max(0, ShownTemp(u));
            float one = a.Full / Mathf.Max(1, u.MaxHp + temp), w = Mathf.Min(a.Full, hp * one);
            SetW(a.Fill, w);
            SetW(a.Temp, Mathf.Min(a.Full - w, temp * one));
            RectTransform rt = a.Temp.rectTransform;
            rt.anchoredPosition = new Vector2(a.X + w, rt.anchoredPosition.y);
            a.Num.text = hp.ToString();
        }

        private static void SetW(Image img, float w)
        {
            RectTransform rt = img.rectTransform;
            rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
            img.enabled = w > 0.01f;
        }




        internal struct HeadAct
        {
            public string Icon, Text;
            public Color IconColor, TextColor;
            public bool Trait;
        }


        private static readonly HashSet<string> HitIcons = new HashSet<string>
        {
            "nr_icon_fire", "nr_icon_charge", "nr_icon_sweep", "nr_icon_stab", "nr_icon_devour", "nr_icon_junk", "nr_icon_grenade"
        };


        private static bool Strikes(IntentKind k)
        {
            return k == IntentKind.Pursue || k == IntentKind.LockOn || k == IntentKind.Sweep || k == IntentKind.Charge || k == IntentKind.Zone
                || k == IntentKind.Reposition || k == IntentKind.Fire || k == IntentKind.WindUp || k == IntentKind.Unleash;
        }





        private static List<HeadAct> HeadActs(Unit u, string icon, string icon2, string num, Color color, string trait)
        {
            if (!NRD.DirectorHost.Native) return HeadActsBase(u, icon, icon2, num, color, trait);
            string responseHeadState = default;
            NRD.ResponseHead.Before(_b, u, ref icon, ref color, out responseHeadState);
            List<HeadAct> outcome = HeadActsBase(u, icon, icon2, num, color, trait);
            NRD.ResponseHead.After(outcome, responseHeadState);
            return outcome;
        }

        private static List<HeadAct> HeadActsBase(Unit u, string icon, string icon2, string num, Color color, string trait)
        {
            var acts = new List<HeadAct>();
            if (trait != null) acts.Add(new HeadAct { Icon = trait, Text = "", IconColor = HdGray, Trait = true });
            if (CaptainShows(u)) { CaptainActs(u, acts); return acts; }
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

            string hit = icon != null && HitIcons.Contains(icon) ? icon : icon2 != null && HitIcons.Contains(icon2) ? icon2 : null, dmg = "";
            if (Strikes(k) && (c == null || c.Attacks))
            {
                if (Armed(u) && (c != null ? c.IsGun : k == IntentKind.Fire || k == IntentKind.Reposition))
                {
                    dmg = GunDamageText(u, c);
                    if (hit == null) hit = "nr_icon_fire";
                }
                else if (_b.CardShownDamage(u) > 0)
                {
                    dmg = _b.CardShownDamage(u).ToString();
                    if (hit == null) hit = "nr_icon_hit";
                }
            }
            if (hit != null) acts.Add(new HeadAct { Icon = hit, Text = dmg, IconColor = HdHot, TextColor = HdWhite });
            if (_b.EnemyWillKick(u)) acts.Add(new HeadAct { Icon = "nr_icon_kick", Text = "", IconColor = HdYellow, TextColor = HdYellow });

            string fx = c != null ? EffectIcon(c) : null;
            foreach (string i in new[] { icon, icon2, fx })
            {
                if (i == null || HitIcons.Contains(i) || (walks && (i == "nr_icon_move" || i == "nr_icon_pursue"))) continue;
                if (acts.Exists(a => a.Icon == i)) continue;
                bool bang = num == "!" && i == icon2 || num == "!" && icon2 == null && i == icon;
                acts.Add(new HeadAct { Icon = i, Text = bang ? "!" : "", IconColor = i == "nr_icon_bleed" ? HdHot : main, TextColor = main });
            }
            return acts;
        }


        private static string GunDamageText(Unit u, CardDef c)
        {
            int shots, dmg = _b.EnemyShotShown(u, c, out shots);
            return shots > 1 ? dmg + "×" + shots : dmg.ToString();
        }

        private const float ActIcon = 18f, ActFont = 17f, ActSep = 6f, ActPad = 4f;


        private static void DrawActs(RectTransform over, Unit u, HeadRow.Box b, List<HeadAct> acts)
        {
            int slotIndex = 0;
            if (acts.Count == 0 || b.H <= 0f) return;
            float k = HdK;
            var widths = new float[acts.Count];
            float w = ActPad * 2f + ActSep * (acts.Count - 1);
            for (int i = 0; i < acts.Count; i++)
            {
                widths[i] = (acts[i].Icon != null ? ActIcon : 0f) + (string.IsNullOrEmpty(acts[i].Text) ? 0f : NumWidth(acts[i].Text, ActFont) + (acts[i].Icon != null ? 2f : 0f));
                w += widths[i];
            }
            float s = k * Mathf.Min(1f, HeadRow.Wide / w), x = b.X + (b.W - w * s) / 2f;
            bool grab = _b.TakesYourThings(u);
            var row = new Rect(x, b.Y, w * s, b.H);
            NRD.PreparedDrawing.ActionPart(over, x, b.Y, w * s, b.H, grab ? HdGrab : HdPlate, false, _b, ref slotIndex);
            if (grab)
            {
                float edge = Mathf.Max(2f * k, 1.02f / HdPx(over));
                Ui.Frame(over, x - edge, b.Y - edge, w * s + 2f * edge, b.H + 2f * edge, edge, HdGrabEdge);
                _devGrab.Add(u.Id);
            }
            Rect? trait = null;
            x += ActPad * s;
            for (int i = 0; i < acts.Count; i++)
            {
                HeadAct a = acts[i];
                float at = x;
                if (a.Icon != null)
                {
                    Image img = NRD.PreparedDrawing.ActionPart(over, x, b.Y + (b.H - ActIcon * s) / 2f, ActIcon * s, ActIcon * s, grab ? HdGrabInk : a.IconColor, false, _b, ref slotIndex);
                    img.sprite = HdIcon(a.Icon);
                    at += (ActIcon + 2f) * s;
                }
                if (!string.IsNullOrEmpty(a.Text))
                    HdText(over, at, b.Y, widths[i] * s, b.H, ActFont * s, TextAlignmentOptions.Left, grab ? HdGrabInk : a.TextColor, a.Text);
                if (a.Trait)
                {
                    trait = new Rect(x, b.Y + (b.H - ActIcon * s) / 2f, ActIcon * s, ActIcon * s);
                    _devTrait[u.Id] = new KeyValuePair<string, Rect>(a.Icon, trait.Value);
                }
                x += (widths[i] + ActSep) * s;
            }

            float from = trait.HasValue && acts.Count > 1 ? trait.Value.xMax + ActSep * s / 2f : row.xMin;
            if (!trait.HasValue || acts.Count > 1)
                _headIcons.Add(new HeadIcon { X = from, Y = row.y, W = row.xMax - from, H = row.height, Cell = u.Pos, Tip = HeadTip(u) });
            if (trait.HasValue)
                _headIcons.Add(new HeadIcon { X = row.xMin, Y = row.y, W = (acts.Count > 1 ? from : row.xMax) - row.xMin, H = row.height, Cell = u.Pos, Tip = TraitLine(u) });
            _devActs[u.Id] = row;
        }

        private static readonly Dictionary<int, Rect> _devActs = new Dictionary<int, Rect>();
        private static readonly HashSet<int> _devGrab = new HashSet<int>();

        internal static bool DevGrabHead(Unit u) { return u != null && _devGrab.Contains(u.Id); }

        private static string ActsText(List<HeadAct> acts)
        {
            var s = new List<string>();
            foreach (HeadAct a in acts) s.Add((a.Icon != null ? a.Icon.Replace("nr_icon_", "") : "") + (string.IsNullOrEmpty(a.Text) ? "" : (a.Icon != null ? " " : "") + a.Text));
            return string.Join("、", s.ToArray());
        }






        private static List<StatusEntry> HeadMarks(Unit u, out bool frozen)
        {
            List<StatusEntry> was;
            frozen = _playing && _statusBefore.TryGetValue(u.Id, out was) && StatusPending(u.Id);
            if (frozen) return new List<StatusEntry>(_statusBefore[u.Id]);
            var marks = new List<StatusEntry>();
            if (u.Body == BodyState.Dead || u.Body == BodyState.Fled)
            {

                if (_b.IsGateCardCarrier(u)) foreach (StatusEntry e in StatusList.Other(_b, u)) if (e.Key == "gate_card") marks.Add(e);
                return marks;
            }
            if (u.IsAlly)
            {

                foreach (StatusEntry e in StatusList.Player(_b))
                    if (e.Icon == "nr_icon_aim" || e.Key == "bleed" || e.Key == "watch" || e.Key == "retaliate" || e.Key == "guard" || e.Key == "stun" || e.Key == "engaged" || e.Key == "card_suppress") marks.Add(e);
            }
            else foreach (StatusEntry e in StatusList.Other(_b, u)) if (e.Icon != null) marks.Add(e);
            return marks;
        }

        private static void DrawStatus(Unit p)
        {
            Clear(_statusLayer);
            Clear(_tipLayer);
            _statusRects.Clear();
            _devHead.Clear();
            _devHeadNames.Clear();
            if (_b.IsOver) return;
            if (!_playing) { _statusBefore.Clear(); _statusDownBefore.Clear(); }
            foreach (Unit u in _b.Units)
            {
                bool frozen;
                List<StatusEntry> marks = HeadMarks(u, out frozen);
                if (!_playing) _statusBefore[u.Id] = new List<StatusEntry>(marks);
                if (marks.Count == 0) continue;
                Pos upos = PosOf(u.Id);


                string tail;
                if (frozen) _statusDownBefore.TryGetValue(u.Id, out tail);
                else tail = u.Body == BodyState.Bleeding ? u.BleedOutLeft.ToString() : null;
                if (!_playing && tail != null) _statusDownBefore[u.Id] = tail;
                Color tailCol = HdHot;
                foreach (StatusEntry e in marks) if (e.Num > 0) { tail = "×" + e.Num; tailCol = HdYellow; }
                if (tail == null) foreach (StatusEntry e in marks) if (e.Key == "calibrated") { tail = e.Name; tailCol = HdYellow; }

                float k = HdK, size = 18f * k;
                HeadRow.Stack st;
                HeadRow.Box row;
                if (_headStack.TryGetValue(u.Id, out st) && st.Status.H > 0f) row = st.Status;
                else row = StackOf(u, _ox + upos.X * _cell, _oy + upos.Y * _cell, false, false, true).Status;
                float tailW = tail == null ? 0f : (NumWidth(tail, 14f) + 2f) * k;
                HeadRow.Icons fit = HeadRow.Fit(row, marks.Count, 22f * k, tailW);
                Ui.Box(_statusLayer, fit.X0 - 2f * k, row.Y, fit.W + 4f * k, row.H, HdPlate);
                _statusRects.Add(new Rect(fit.X0 - 2f * k, row.Y, fit.W + 4f * k, row.H));
                var drawn = new List<string>();
                int n = fit.Shown + (fit.More ? 1 : 0);
                for (int i = 0; i < n; i++)
                {
                    float x = fit.X0 + i * fit.Step;
                    Image img = Ui.Box(_statusLayer, x, row.Y, fit.Step, row.H, new Color(0f, 0f, 0f, 0f), true);
                    StatusIcon icon = img.gameObject.AddComponent<StatusIcon>();
                    if (i == fit.Shown)
                    {
                        var rest = new List<string>();
                        for (int j = i; j < marks.Count; j++) rest.Add(marks[j].Tip);
                        icon.Tip = string.Join("\n", rest.ToArray());
                        drawn.Add("+" + rest.Count);
                        HdText(_statusLayer, x - 2f * k, row.Y, fit.Step + 4f * k, row.H, 12f * k, TextAlignmentOptions.Center, HdArmor, "+" + rest.Count);
                    }
                    else
                    {
                        icon.Tip = marks[i].Tip;
                        drawn.Add(marks[i].Name);
                        float d = Mathf.Min(size, fit.Step - k);
                        Ui.Box(_statusLayer, x + (fit.Step - d) / 2f, row.Y + (row.H - d) / 2f, d, d, HeadColor(marks[i])).sprite = HdIcon(marks[i].Icon);
                    }
                    icon.X = upos.X; icon.Y = upos.Y;
                    icon.TipX = x + fit.Step / 2f; icon.TipY = row.Y;
                    _devHead.Add(new KeyValuePair<int, StatusIcon>(u.Id, icon));
                }
                if (tail != null) HdText(_statusLayer, fit.X0 + n * fit.Step + k, row.Y, tailW, row.H, 14f * k, TextAlignmentOptions.Left, tailCol, tail);
                _devHeadNames[u.Id] = string.Join("、", drawn.ToArray());
            }
        }


        private static Color HeadColor(StatusEntry e)
        {
            switch (e.Icon)
            {
                case "nr_icon_bleed": case "nr_icon_alarm": case "nr_icon_radio": return HdHot;
                case "nr_icon_chase": return Color.white;
                case "nr_icon_pain": return e.Tone == 2 ? HdHot : new Color(0.96f, 0.60f, 0.33f);
                case "nr_icon_aim": case "nr_icon_stun": case "nr_icon_watch": case "nr_icon_retaliate": case "nr_icon_dazzle":
                case "nr_icon_captain": case "nr_icon_guard": case "nr_icon_engaged": case "nr_icon_witness": case "nr_icon_gatecard": case "nr_icon_suppress": case "nr_icon_suppress2": case "nr_icon_suppress3": return HdYellow;
            }
            return HdArmor;
        }




        internal static List<KeyValuePair<string, Rect>> DevHeadRows(Unit u)
        {
            var l = new List<KeyValuePair<string, Rect>>();
            HeadRow.Stack s;
            if (u == null || !_headStack.TryGetValue(u.Id, out s)) return l;
            if (s.Armor.H > 0f) l.Add(new KeyValuePair<string, Rect>("护甲条", R(s.Armor)));
            if (s.Bar.H > 0f) l.Add(new KeyValuePair<string, Rect>("血条", R(s.Bar)));
            Rect acts;
            if (_devActs.TryGetValue(u.Id, out acts)) l.Add(new KeyValuePair<string, Rect>("意图", acts));
            if (s.Status.H > 0f) l.Add(new KeyValuePair<string, Rect>("状态", R(s.Status)));
            return l;
        }


        internal static float DevMapTop { get { return VTop; } }

        private static Rect R(HeadRow.Box b) { return new Rect(b.X, b.Y, b.W, b.H); }


        internal static Rect? DevBarRect(Unit u)
        {
            HeadRow.Stack s;
            return u != null && _headStack.TryGetValue(u.Id, out s) && s.Bar.H > 0f ? R(s.Bar) : (Rect?)null;
        }


        internal static string DevActMove(int cells) { return "move " + cells; }
    }
}
