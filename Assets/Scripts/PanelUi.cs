using System.Collections.Generic;
using TongLau.Core;
using UnityEngine;
using UnityEngine.UI;

/// <summary>面板美術：住客登記簿 / 夜更報告（跟用戶 HTML mockup）。
/// 座標：parent 係可捲動內容容器（1080 闊）；紙張由 y=0 開始，高度由內容決定並 return 出去。</summary>
public static class PanelUi
{
    public static readonly Color Paper1 = new Color(0.914f, 0.863f, 0.737f);
    public static readonly Color Ink = new Color(0.169f, 0.129f, 0.094f);
    public static readonly Color Ink2 = new Color(0.353f, 0.290f, 0.224f);
    public static readonly Color Ink3 = new Color(0.541f, 0.471f, 0.373f);
    public static readonly Color Red = new Color(0.608f, 0.165f, 0.133f);
    public static readonly Color Green = new Color(0.184f, 0.365f, 0.227f);
    public static readonly Color Amber = new Color(0.604f, 0.416f, 0.090f);
    public static readonly Color Teal = new Color(0.243f, 0.420f, 0.471f);
    public static readonly Color Pill = new Color(0.290f, 0.227f, 0.165f);
    public static readonly Color Rule = new Color(0.353f, 0.275f, 0.176f, 0.22f);

    static Font _serif, _sans;
    public static Font Serif
    {
        get
        {
            if (_serif == null)
            {
                _serif = Resources.Load<Font>("Fonts/serif_bold");
                if (_serif == null) _serif = UIKit.Font;
            }
            return _serif;
        }
    }
    public static Font Sans
    {
        get { if (_sans == null) _sans = UIKit.Font; return _sans; }
    }

    static Font _kai;
    public static Font Kai
    {
        get
        {
            if (_kai == null)
            {
                _kai = Resources.Load<Font>("Fonts/kai");
                if (_kai == null) _kai = Serif;
            }
            return _kai;
        }
    }

    /// <summary>虛線（橫）。</summary>
    static void Dashed(Transform c, float x, float y, float w, Color col)
    {
        for (float dx = 0; dx < w; dx += 26f)
            Box(c, x + dx, y, Mathf.Min(14f, w - dx), 3f, col, 0, "Dash");
    }

    /// <summary>支援 **高亮**（紅字＋底線）嘅段落排版，自動換行。回傳總高。</summary>
    static float RichParagraph(Transform c, float x, float y, float maxW, string text, int size, Color ink, Color hi, Font font)
    {
        var chars = new List<char>();
        var his = new List<bool>();
        bool hl = false;
        for (int i = 0; i < text.Length; i++)
        {
            if (i + 1 < text.Length && text[i] == '*' && text[i + 1] == '*') { hl = !hl; i++; continue; }
            chars.Add(text[i]); his.Add(hl);
        }

        float lineH = size * 1.7f;
        int n = chars.Count, pos = 0, line = 0;
        while (pos < n)
        {
            float lx = 0f;
            int start = pos;
            while (pos < n)
            {
                if (chars[pos] == '\n') { pos++; break; }
                float cw = chars[pos] < 128 ? size * 0.56f : size;
                if (lx + cw > maxW) break;
                lx += cw; pos++;
            }

            float lineTop = y + line * lineH;
            int k = start;
            float rx = 0f;
            while (k < pos)
            {
                bool hh = his[k];
                int s0 = k;
                float w0 = 0f;
                while (k < pos && his[k] == hh)
                {
                    w0 += chars[k] < 128 ? size * 0.56f : size;
                    k++;
                }
                var sb = new System.Text.StringBuilder();
                for (int q = s0; q < k; q++) sb.Append(chars[q]);
                L(c, x + rx, lineTop, w0 + 6f, lineH, sb.ToString(), size, hh ? hi : ink, font);
                if (hh) Box(c, x + rx, lineTop + size * 1.30f, w0, 4f, new Color(hi.r, hi.g, hi.b, 0.5f), 0, "Ul");
                rx += w0;
            }
            line++;
        }
        return line * lineH;
    }

    static Text L(Transform p, float x, float y, float w, float h, string t, int size, Color c,
                  Font f = null, TextAnchor a = TextAnchor.MiddleLeft, bool bold = false)
    {
        var rt = UIKit.Place(p, x, y, w, h, "T");
        var tx = rt.gameObject.AddComponent<Text>();
        tx.font = f != null ? f : Sans;
        tx.fontSize = size;
        tx.color = c;
        tx.text = t;
        tx.alignment = a;
        tx.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        tx.horizontalOverflow = HorizontalWrapMode.Overflow;
        tx.verticalOverflow = VerticalWrapMode.Overflow;
        tx.raycastTarget = false;
        return tx;
    }

    static Image Box(Transform p, float x, float y, float w, float h, Color c, int radius = 0, string n = "Box")
    {
        var img = UIKit.Rect(p, x, y, w, h, c, n);
        if (radius > 0) { img.sprite = StyleKit.Round(radius); img.type = Image.Type.Sliced; }
        return img;
    }

    /// <summary>粗估文字闊度（中文 ≈ 1em，ASCII ≈ 0.56em）。</summary>
    static float W(string s, int size)
    {
        if (string.IsNullOrEmpty(s)) return 0f;
        float w = 0f;
        for (int i = 0; i < s.Length; i++)
            w += s[i] < 128 ? size * 0.56f : size;
        return w;
    }

    static int Lines(string s, float width, int size)
    {
        if (string.IsNullOrEmpty(s)) return 1;
        // 預鬆一格：CJK 標點唔可以行頭，實際行數會比純字寬估算多
        return Mathf.Max(1, Mathf.CeilToInt(W(s, size) / Mathf.Max(1f, width - size * 1.6f)));
    }

    /// <summary>喺內容後面補一張紙（連內框線）；呼叫前內容已經由 y=0 開始排好。</summary>
    static void PaperBehind(Transform parent, Transform content, float contentH)
    {
        float paperH = contentH + 70f;
        var card = UIKit.Rect(parent, 56, 0, 968, paperH, Paper1, "Paper");
        card.sprite = StyleKit.Round(12); card.type = Image.Type.Sliced;
        card.transform.SetSiblingIndex(content.GetSiblingIndex());

        var inner = UIKit.Rect(card.transform, 10, 10, 948, paperH - 20, new Color(0.204f, 0.137f, 0.071f, 0.22f), "Inner");
        inner.sprite = StyleKit.Round(10); inner.type = Image.Type.Sliced;
        var fill = UIKit.Rect(card.transform, 12, 12, 944, paperH - 24, new Color(0.906f, 0.859f, 0.741f), "InnerFill");
        fill.sprite = StyleKit.Round(10); fill.type = Image.Type.Sliced;
    }

    static float Header(Transform c, float w, string kicker, string title, string sub, string stamp, float y)
    {
        L(c, 44, y + 28, w - 220, 46, kicker, 32, Ink3);
        L(c, 44, y + 70, w - 310, 110, title, 84, Ink, Serif, TextAnchor.MiddleLeft, true);
        if (!string.IsNullOrEmpty(sub)) L(c, 44, y + 184, w - 60, 52, sub, 36, Ink2);

        if (!string.IsNullOrEmpty(stamp))
        {
            // 印章：放大、向左收入啲、位置低啲
            float sw = W(stamp, 50) + 70f;
            var st = UIKit.Rect(c, w - sw - 54, y + 130, sw, 112, new Color(0, 0, 0, 0), "Stamp").rectTransform;
            var frame = UIKit.Rect(st, 0, 0, sw, 112, new Color(Red.r, Red.g, Red.b, 0.12f), "StampFrame");
            frame.sprite = StyleKit.Round(10); frame.type = Image.Type.Sliced;
            L(st, 0, 0, sw, 112, stamp, 50, Red, Serif, TextAnchor.MiddleCenter, true);
            st.localEulerAngles = new Vector3(0f, 0f, 8f);
        }

        Box(c, 40, y + 256, w - 80, 4, new Color(0.275f, 0.176f, 0.098f, 0.55f), 0, "Hr1");
        Box(c, 40, y + 268, w - 80, 2, new Color(0.275f, 0.176f, 0.098f, 0.30f), 0, "Hr2");
        return y + 302f;
    }

    // ---------- 住客登記簿 ----------
    public static float BuildRegister(Transform parent, NightData data)
    {
        const float w = 968f;
        var c = UIKit.Place(parent, 56, 0, w, 10f, "RegInner");

        float y = Header(c, w, "忠安樓 · 管理處", "住客登記簿", "對清楚衫著、時間同備註先好開閘", "機密", 0f);

        float unitX = 40f;
        float textX = 178f;
        float rightEdge = 928f;
        float maxW = rightEdge - textX;

        var order = new List<string>();
        var groups = new Dictionary<string, List<ResidentRow>>();
        foreach (var r in data.residents)
        {
            if (!groups.ContainsKey(r.unit)) { groups[r.unit] = new List<ResidentRow>(); order.Add(r.unit); }
            groups[r.unit].Add(r);
        }

        for (int gi = 0; gi < order.Count; gi++)
        {
            var unit = order[gi];
            var list = groups[unit];
            bool empty = list.Count == 1 && (list[0].name == "—" || string.IsNullOrEmpty(list[0].job) || list[0].job == "—");
            float rowTop = y;

            var ubEdge = UIKit.Rect(c, unitX, y, 116, 116, new Color(0.235f, 0.157f, 0.078f, 0.55f), "UnitEdge");
            ubEdge.sprite = StyleKit.Round(14); ubEdge.type = Image.Type.Sliced;
            Box(c, unitX + 2, y + 2, 112, 112, new Color(0.914f, 0.863f, 0.737f, 0.78f), 12, "UnitFill");
            L(c, unitX, y, 116, 116, unit, 60, Ink, Serif, TextAnchor.MiddleCenter, true);

            if (empty)
            {
                var r = list[0];
                string tag = r.traits == "（空置）" ? "空置" : (r.traits == "（已封）" ? "已封" : r.traits);
                float tagW = W(tag, 46) + 34f;
                Box(c, textX, y + 22, tagW, 74, new Color(Red.r, Red.g, Red.b, 0.07f), 8, "TagBg");
                L(c, textX, y + 22, tagW, 74, tag, 46, Red, Serif, TextAnchor.MiddleCenter, true);
                L(c, textX + tagW + 24, y + 22, maxW - tagW - 16, 74, r.note, 34, Red);
                y += 148f;
            }
            else
            {
                float ry = y;
                for (int ri = 0; ri < list.Count; ri++)
                {
                    var r = list[ri];
                    if (ri > 0)
                    {
                        Box(c, textX, ry, maxW, 2, Rule, 0, "DotRule");
                        ry += 30f;
                    }

                    L(c, textX, ry, 380, 70, r.name, 50, Ink, Serif, TextAnchor.MiddleLeft, true);
                    float nameW = W(r.name, 50) + 16f;
                    L(c, textX + nameW, ry, 460, 70, r.job, 44, Ink2);   // 同人名同一個中線（ry+35）

                    string back = "返 " + r.returnTime;
                    float pw = W(back, 32) + 38f;
                    Box(c, rightEdge - pw, ry + 8, pw, 54, Pill, 27, "Pill");
                    L(c, rightEdge - pw, ry + 8, pw, 54, back, 32, new Color(0.953f, 0.914f, 0.812f), null, TextAnchor.MiddleCenter, true);
                    ry += 104f;

                    var chips = r.traits.Split('、');
                    float cx = textX, cy = ry;
                    for (int k = 0; k < chips.Length; k++)
                    {
                        string t = chips[k].Trim();
                        if (t.Length == 0) continue;
                        float cw = W(t, 44) + 44f;
                        if (cx + cw > rightEdge) { cx = textX; cy += 98f; }
                        Box(c, cx, cy, cw, 78, new Color(1f, 1f, 1f, 0.22f), 8, "Chip");
                        var ce = UIKit.Rect(c, cx, cy, cw, 78, new Color(0, 0, 0, 0), "ChipEdge");
                        ce.sprite = StyleKit.Round(8); ce.type = Image.Type.Sliced;
                        ce.color = new Color(0.275f, 0.196f, 0.118f, 0.35f);
                        Box(c, cx + 2, cy + 2, cw - 4, 74, new Color(0.914f, 0.863f, 0.737f, 0.55f), 6, "ChipFill");
                        L(c, cx, cy, cw, 78, t, 44, Ink, null, TextAnchor.MiddleCenter);
                        cx += cw + 18f;
                    }
                    ry = cy + 106f;

                    if (!string.IsNullOrEmpty(r.note))
                    {
                        L(c, textX, ry, maxW, 68, "備註　" + r.note, 44, Ink2);
                        ry += 92f;
                    }
                    ry += 26f;
                }
                y = ry + 14f;
            }

            y = Mathf.Max(y, rowTop + 158f);
            if (gi < order.Count - 1)
            {
                Box(c, 44, y + 4, 880, 2, Rule, 0, "UnitRule");
                y += 42f;
            }
        }

        float total = y + 24f;
        PaperBehind(parent, c, total);
        return total + 70f;
    }

    // ---------- 夜更報告 ----------
    public static float BuildReport(Transform parent, NightState ns, out RectTransform backRt, out RectTransform nextRt)
    {
        const float w = 968f;
        var c = UIKit.Place(parent, 56, 0, w, 10f, "RepInner");
        string stamp = ns.Safety > 0 ? "已交更" : "失守";
        float y = Header(c, w, "第 " + ns.Data.night + " 晚 · 天光 6:00am", "夜更報告", "", stamp, 0f);

        float timeX = 40f, dotX = 246f, txtX = 292f, rightEdge = 928f;
        float maxW = rightEdge - txtX;

        var evs = ns.Events;
        float logTop = y + 24f;

        Box(c, dotX, logTop, 2, evs.Count * 200f, new Color(0.353f, 0.275f, 0.176f, 0.25f), 0, "Timeline");
        int tlIdx = c.childCount - 1;

        for (int i = 0; i < evs.Count; i++)
        {
            var e = evs[i];
            Color col = e.type == "ok" ? Green : e.type == "block" ? Teal : e.type == "wrong-in" ? Red : Amber;
            string badge = e.type == "ok" ? "平安返屋" : e.type == "block" ? "擋得啱" : e.type == "wrong-in" ? "放錯" : "拒錯";
            Color textCol = e.type == "wrong-in" ? new Color(0.361f, 0.102f, 0.078f) : Ink;

            L(c, timeX, y + 8, 200, 64, e.time, 42, Ink2, null, TextAnchor.MiddleLeft, true);

            var dot = Box(c, dotX - 20, y + 22, 40, 40, col, 0, "Dot");
            dot.sprite = UIKit.Circle();

            float bw = W(badge, 36) + 36f;
            Box(c, txtX, y + 6, bw, 68, col, 8, "Badge");
            L(c, txtX, y + 6, bw, 68, badge, 36, new Color(0.97f, 0.97f, 0.95f), null, TextAnchor.MiddleCenter, true);

            float wx = txtX + bw + 20f;
            var whoT = L(c, wx, y + 8, rightEdge - wx, 64, e.who, 44, textCol, null, TextAnchor.MiddleLeft, true);
            whoT.horizontalOverflow = HorizontalWrapMode.Overflow;
            float ry = y + 94f;

            int tln = Lines(e.text, maxW, 42);
            var tt = L(c, txtX, ry, maxW, 62f * tln, e.text, 42, Ink);
            tt.horizontalOverflow = HorizontalWrapMode.Wrap;
            tt.lineSpacing = 1.22f;
            ry += 64f * tln;

            if (!string.IsNullOrEmpty(e.why))
            {
                int ln = Lines(e.why, maxW, 40);
                var whyT = L(c, txtX, ry, maxW, 58f * ln, e.why, 40, Ink2);
                whyT.horizontalOverflow = HorizontalWrapMode.Wrap;
                whyT.lineSpacing = 1.22f;
                ry += 58f * ln;
            }
            y = ry + 58f;
        }

        var tl = c.GetChild(tlIdx);
        tl.GetComponent<RectTransform>().sizeDelta = new Vector2(2f, Mathf.Max(20f, y - logTop - 40f));

        Box(c, 44, y + 8, 880, 4, new Color(0.275f, 0.176f, 0.098f, 0.5f), 0, "SumRule");
        y += 46f;

        L(c, 44, y, 240, 56, "安全度", 34, Ink2);
        for (int i = 0; i < NightState.SafetyMax; i++)
        {
            var d = Box(c, 400 + i * 54, y + 14, 34, 34, i < ns.Safety ? Red : new Color(0, 0, 0, 0), 0, "Heart" + i);
            d.sprite = UIKit.Circle();
            if (i >= ns.Safety)
            {
                var ring = UIKit.Rect(d.transform, 0, 0, 34, 34, new Color(0.353f, 0.157f, 0.118f, 0.55f), "Ring");
                ring.sprite = UIKit.Circle();
                var hole = Box(d.transform, 2, 2, 30, 30, Paper1, 0, "Hole");
                hole.sprite = UIKit.Circle();
            }
        }
        L(c, 690, y, 240, 56, ns.Safety + " / " + NightState.SafetyMax, 34, Ink, null, TextAnchor.MiddleRight, true);
        y += 74f;

        L(c, 44, y, 240, 56, "住客信任", 34, Ink2);
        Box(c, 340, y + 24, 270, 22, new Color(0.235f, 0.157f, 0.078f, 0.18f), 11, "TrustBg");
        Box(c, 340, y + 24, Mathf.Max(11f, 270f * ns.Trust / 100f), 22, new Color(0.765f, 0.604f, 0.271f), 11, "TrustFill");
        int delta = ns.Trust - ns.TrustBefore;
        L(c, 626, y, 190, 56, ns.Trust + " / 100", 34, Ink, null, TextAnchor.MiddleRight, true);
        if (delta != 0)
            L(c, 824, y, 104, 56, (delta > 0 ? "+" : "") + delta, 30, delta > 0 ? Green : Red, null, TextAnchor.MiddleRight, true);
        y += 80f;

        string[] labels = { "訪客", "判斷正確", "判斷錯誤" };
        string[] vals = { evs.Count.ToString(), ns.CorrectCount.ToString(), (evs.Count - ns.CorrectCount).ToString() };
        float bwid = 270f, gap = 22f, bx = 44f;
        for (int i = 0; i < 3; i++)
        {
            Box(c, bx + i * (bwid + gap), y, bwid, 164, new Color(1f, 1f, 1f, 0.18f), 8, "Stat" + i);
            L(c, bx + i * (bwid + gap), y + 18, bwid, 78, vals[i], 58, Ink, Serif, TextAnchor.MiddleCenter, true);
            L(c, bx + i * (bwid + gap), y + 106, bwid, 44, labels[i], 30, Ink3, null, TextAnchor.MiddleCenter);
        }
        y += 200f;

        var back = UIKit.Rect(c, 44, y, 420, 160, new Color(0.953f, 0.914f, 0.800f), "BackBtn");
        back.sprite = StyleKit.Round(16); back.type = Image.Type.Sliced;
        L(back.transform, 0, 0, 420, 160, "返回標題", 56, Ink, Serif, TextAnchor.MiddleCenter, true);
        backRt = back.rectTransform;

        var next = UIKit.Rect(c, 504, y, 420, 160, new Color(0.184f, 0.365f, 0.227f), "NextBtn");
        next.sprite = StyleKit.Round(16); next.type = Image.Type.Sliced;
        L(next.transform, 0, 0, 420, 160, "下一晚", 56, new Color(0.953f, 0.914f, 0.812f), Serif, TextAnchor.MiddleCenter, true);
        nextRt = next.rectTransform;

        float total = y + 160f + 30f;
        PaperBehind(parent, c, total);
        return total + 70f;
    }

    /// <summary>結局卡（失守／天光）。</summary>
    public static float BuildEnding(Transform parent, string kicker, string title, string stamp,
        string[] lines, string leftLabel, string rightLabel, Color rightCol,
        out RectTransform leftRt, out RectTransform rightRt)
    {
        const float w = 968f;
        var c = UIKit.Place(parent, 56, 0, w, 10f, "EndInner");
        float y = Header(c, w, kicker, title, "", stamp, 0f);
        y += 20f;
        for (int i = 0; i < lines.Length; i++)
        {
            float th = RichParagraph(c, 70, y, w - 150, lines[i], 42, Ink, Red, Kai);
            y += Mathf.Max(th, 60f) + 26f;
        }
        y += 20f;

        var l = UIKit.Rect(c, 44, y, 420, 160, new Color(0.953f, 0.914f, 0.800f), "EndL");
        l.sprite = StyleKit.Round(16); l.type = Image.Type.Sliced;
        L(l.transform, 0, 0, 420, 160, leftLabel, 52, Ink, Serif, TextAnchor.MiddleCenter, true);
        leftRt = l.rectTransform;

        var r = UIKit.Rect(c, 504, y, 420, 160, rightCol, "EndR");
        r.sprite = StyleKit.Round(16); r.type = Image.Type.Sliced;
        L(r.transform, 0, 0, 420, 160, rightLabel, 52, new Color(0.953f, 0.914f, 0.812f), Serif, TextAnchor.MiddleCenter, true);
        rightRt = r.rectTransform;

        float total = y + 160f + 30f;
        PaperBehind(parent, c, total);
        return total + 70f;
    }

    /// <summary>簡單紙條（手電筒／對講機結果）。</summary>
    public static float BuildSimple(Transform parent, string kicker, string title, string stamp, string[] lines)
    {
        const float w = 968f;
        var c = UIKit.Place(parent, 56, 0, w, 10f, "SimpleInner");
        float y = Header(c, w, kicker, title, "", stamp, 0f);
        for (int i = 0; i < lines.Length; i++)
        {
            float th = RichParagraph(c, 60, y, w - 130, lines[i], 40, Ink, Red, Sans);
            y += Mathf.Max(th, 60f) + 24f;
        }
        float total = y + 20f;
        PaperBehind(parent, c, total);
        return total + 70f;
    }

    /// <summary>看更守則（跟 mockup：圈號、楷體手寫感、紅字重點＋底線、虛線分隔、簽名、下一晚預告）。</summary>
    public static float BuildRules(Transform parent, NightData data)
    {
        const float w = 968f;
        var c = UIKit.Place(parent, 56, 0, w, 10f, "RulesInner");
        float y = Header(c, w, "忠安樓 · 第 " + data.night + " 晚", "看更守則", "一定要跟，唔好問點解。", "必讀", 0f);

        var rules = data.rules;
        float textX = 156f, rightEdge = 926f;
        var inkBlue = new Color(0.133f, 0.196f, 0.290f);

        for (int i = 0; i < rules.Length; i++)
        {
            // 紅色圈號（轉 6°）
            var num = UIKit.Rect(c, 54, y + 8, 78, 78, new Color(0, 0, 0, 0), "No" + i).rectTransform;
            var ring = UIKit.Rect(num, 0, 0, 78, 78, Red, "Ring"); ring.sprite = UIKit.Circle();
            var hole = UIKit.Rect(num, 5, 5, 68, 68, Paper1, "Hole"); hole.sprite = UIKit.Circle();
            L(num, 0, 0, 78, 78, (i + 1).ToString(), 42, Red, Serif, TextAnchor.MiddleCenter, true);
            num.localEulerAngles = new Vector3(0f, 0f, 6f);

            bool isNew = data.night > 1 && data.ruleNewFrom > 0 && (i + 1) >= data.ruleNewFrom;
            float avail = rightEdge - textX - (isNew ? 176f : 0f);
            float th = RichParagraph(c, textX, y + 2, avail, rules[i], 40, inkBlue, Red, Kai);
            if (isNew)
            {
                Box(c, rightEdge - 150, y + 10, 150, 46, Red, 8, "NewTag");
                L(c, rightEdge - 150, y + 10, 150, 46, "今晚新增", 26, new Color(0.97f, 0.95f, 0.9f), null, TextAnchor.MiddleCenter, true);
            }
            y += Mathf.Max(th, 104f) + 22f;

            if (i < rules.Length - 1)
            {
                Dashed(c, 54, y + 8, 872, Rule);
                y += 34f;
            }
        }

        // 下一晚預告
        if (data.nextRuleNight > data.night)
        {
            y += 4f;
            var num = UIKit.Rect(c, 54, y + 8, 78, 78, new Color(0, 0, 0, 0), "NoNext").rectTransform;
            var ring = UIKit.Rect(num, 0, 0, 78, 78, Ink3, "Ring"); ring.sprite = UIKit.Circle();
            var hole = UIKit.Rect(num, 5, 5, 68, 68, Paper1, "Hole"); hole.sprite = UIKit.Circle();
            L(num, 0, 0, 78, 78, "?", 42, Ink3, Serif, TextAnchor.MiddleCenter, true);
            L(c, textX, y + 2, rightEdge - textX, 104, "第 " + data.nextRuleNight + " 晚會有新守則", 38, Ink3);
            y += 118f;
        }

        // 簽名
        y += 30f;
        L(c, 400, y, 524, 62, "—— 忠伯", 44, inkBlue, Kai, TextAnchor.MiddleRight, true);
        y += 56f;
        L(c, 300, y, 624, 44, "壓喺抽屜底嘅手寫紙條", 28, Ink3, null, TextAnchor.MiddleRight);
        y += 60f;

        float total = y + 20f;
        PaperBehind(parent, c, total);
        return total + 70f;
    }
}
