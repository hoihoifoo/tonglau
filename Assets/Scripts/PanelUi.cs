using System.Collections.Generic;
using TongLau.Core;
using UnityEngine;
using UnityEngine.UI;

/// <summary>面板美術：住客登記簿 / 夜更報告（跟用戶 HTML mockup：紙張、明體標題、印章、徽章）。
/// 做法：先喺透明容器砌內容（追蹤高度），最後才喺後面補紙張，所以紙張一定夠高、字唔會出界。</summary>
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
        return Mathf.Max(1, Mathf.CeilToInt(W(s, size) / width));
    }

    /// <summary>喺內容容器後面補一張紙（連內框線），高度跟內容；太高就縮細內容。</summary>
    static void PaperBehind(Transform parent, RectTransform content, float H, float y, float contentH)
    {
        float paperH = contentH + 96f;
        float maxH = H - 50f;
        if (paperH > maxH)
        {
            float k = maxH / paperH;
            content.localScale = new Vector3(k, k, 1f);
            paperH = maxH;
        }
        paperH = Mathf.Max(paperH, 400f);

        var card = UIKit.Rect(parent, 56, y, 968, paperH, Paper1, "Paper");
        card.sprite = StyleKit.Round(12); card.type = Image.Type.Sliced;
        card.transform.SetSiblingIndex(content.GetSiblingIndex());

        var inner = UIKit.Rect(card.transform, 10, 10, 948, paperH - 20, new Color(0.204f, 0.137f, 0.071f, 0.22f), "Inner");
        inner.sprite = StyleKit.Round(10); inner.type = Image.Type.Sliced;
        var fill = UIKit.Rect(card.transform, 12, 12, 944, paperH - 24, Paper1, "InnerFill");
        fill.sprite = StyleKit.Round(10); fill.type = Image.Type.Sliced;
        fill.color = new Color(0.906f, 0.859f, 0.741f);
    }

    static float Header(Transform c, float w, string kicker, string title, string sub, string stamp, float y)
    {
        L(c, 44, y + 22, w - 220, 44, kicker, 30, Ink3);
        L(c, 44, y + 62, w - 220, 100, title, 76, Ink, Serif, TextAnchor.MiddleLeft, true);
        if (!string.IsNullOrEmpty(sub)) L(c, 44, y + 168, w - 60, 48, sub, 32, Ink2);

        if (!string.IsNullOrEmpty(stamp))
        {
            float sw = W(stamp, 30) + 44f;
            var st = UIKit.Rect(c, w - sw - 22, y + 26, sw, 64, new Color(0, 0, 0, 0), "Stamp").rectTransform;
            var frame = UIKit.Rect(st, 0, 0, sw, 64, new Color(Red.r, Red.g, Red.b, 0.14f), "StampFrame");
            frame.sprite = StyleKit.Round(8); frame.type = Image.Type.Sliced;
            L(st, 0, 0, sw, 64, stamp, 30, Red, Serif, TextAnchor.MiddleCenter, true);
            st.localEulerAngles = new Vector3(0f, 0f, 8f);
        }

        Box(c, 40, y + 232, w - 80, 4, new Color(0.275f, 0.176f, 0.098f, 0.55f), 0, "Hr1");
        Box(c, 40, y + 244, w - 80, 2, new Color(0.275f, 0.176f, 0.098f, 0.30f), 0, "Hr2");
        return y + 272f;
    }

    // ---------- 住客登記簿 ----------
    public static void BuildRegister(Transform parent, NightData data, float H)
    {
        const float w = 968f;
        var c = UIKit.Place(parent, 56, 70, w, 1600, "RegContent");

        float y = Header(c, w, "忠安樓 · 管理處", "住客登記簿", "對清楚衫著、時間同備註先好開閘", "機密", 0f);

        float unitX = 40f;
        float textX = 172f;              // 單位方格右邊 + 26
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

            // 單位方格
            var ubEdge = UIKit.Rect(c, unitX, y, 108, 108, new Color(0.235f, 0.157f, 0.078f, 0.55f), "UnitEdge");
            ubEdge.sprite = StyleKit.Round(14); ubEdge.type = Image.Type.Sliced;
            Box(c, unitX + 2, y + 2, 104, 104, new Color(0.914f, 0.863f, 0.737f, 0.78f), 12, "UnitFill");
            L(c, unitX, y, 108, 108, unit, 54, Ink, Serif, TextAnchor.MiddleCenter, true);

            if (empty)
            {
                var r = list[0];
                string tag = r.traits == "（空置）" ? "空置" : (r.traits == "（已封）" ? "已封" : r.traits);
                float tagW = W(tag, 44) + 30f;
                Box(c, textX, y + 20, tagW, 70, new Color(Red.r, Red.g, Red.b, 0.07f), 8, "TagBg");
                L(c, textX, y + 20, tagW, 70, tag, 44, Red, Serif, TextAnchor.MiddleCenter, true);
                L(c, textX + tagW + 22, y + 20, maxW - tagW - 16, 70, r.note, 32, Red);
                y += 132f;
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
                        ry += 12f;
                    }

                    // 名 + 職業
                    L(c, textX, ry, 360, 58, r.name, 44, Ink, Serif, TextAnchor.MiddleLeft, true);
                    float nameW = W(r.name, 44) + 14f;
                    L(c, textX + nameW, ry + 12, 420, 46, r.job, 30, Ink2);

                    // 返屋時間 pill
                    string back = "返 " + r.returnTime;
                    float pw = W(back, 28) + 34f;
                    Box(c, rightEdge - pw, ry + 6, pw, 46, Pill, 23, "Pill");
                    L(c, rightEdge - pw, ry + 6, pw, 46, back, 28, new Color(0.953f, 0.914f, 0.812f), null, TextAnchor.MiddleCenter, true);
                    ry += 62f;

                    // 特徵 chips
                    var chips = r.traits.Split('、');
                    float cx = textX, cy = ry;
                    for (int k = 0; k < chips.Length; k++)
                    {
                        string t = chips[k].Trim();
                        if (t.Length == 0) continue;
                        float cw = W(t, 30) + 30f;
                        if (cx + cw > rightEdge) { cx = textX; cy += 56f; }
                        Box(c, cx, cy, cw, 50, new Color(1f, 1f, 1f, 0.22f), 8, "Chip");
                        var ce = UIKit.Rect(c, cx, cy, cw, 50, new Color(0, 0, 0, 0), "ChipEdge");
                        ce.sprite = StyleKit.Round(8); ce.type = Image.Type.Sliced;
                        ce.color = new Color(0.275f, 0.196f, 0.118f, 0.35f);
                        Box(c, cx + 2, cy + 2, cw - 4, 46, new Color(0.914f, 0.863f, 0.737f, 0.55f), 6, "ChipFill");
                        L(c, cx, cy, cw, 50, t, 30, Ink, null, TextAnchor.MiddleCenter);
                        cx += cw + 14f;
                    }
                    ry = cy + 56f;

                    if (!string.IsNullOrEmpty(r.note))
                    {
                        L(c, textX, ry, maxW, 44, "備註　" + r.note, 28, Ink2);
                        ry += 44f;
                    }
                    ry += 6f;
                }
                y = ry + 2f;
            }

            if (gi < order.Count - 1)
            {
                y = Mathf.Max(y, rowTop + 124f);
                Box(c, 44, y + 4, 880, 2, Rule, 0, "UnitRule");
                y += 22f;
            }
        }

        L(c, 0, y + 12, w, 40, "撳畫面任何位置收埋", 26, Ink3, null, TextAnchor.MiddleCenter);
        PaperBehind(parent, c, H, 70f, y + 62f);
    }

    // ---------- 夜更報告 ----------
    public static void BuildReport(Transform parent, NightState ns, float H, out RectTransform backRt, out RectTransform nextRt)
    {
        const float w = 968f;
        var c = UIKit.Place(parent, 56, 60, w, 1700, "RepContent");
        string stamp = ns.Safety > 0 ? "已交更" : "失守";
        float y = Header(c, w, "第 " + ns.Data.night + " 晚 · 天光 6:00am", "夜更報告", "", stamp, 0f);

        float timeX = 40f, dotX = 246f, txtX = 292f, rightEdge = 928f;
        float maxW = rightEdge - txtX;

        var evs = ns.Events;
        float logTop = y + 22f;

        // 時間軸直線（先畫，圓點會蓋住）
        Box(c, dotX, logTop, 2, evs.Count * 130f, new Color(0.353f, 0.275f, 0.176f, 0.25f), 0, "Timeline");
        int tlIdx = c.childCount - 1;

        for (int i = 0; i < evs.Count; i++)
        {
            var e = evs[i];
            Color col = e.type == "ok" ? Green : e.type == "block" ? Teal : e.type == "wrong-in" ? Red : Amber;
            string badge = e.type == "ok" ? "平安返屋" : e.type == "block" ? "擋得啱" : e.type == "wrong-in" ? "放錯" : "拒錯";
            Color textCol = e.type == "wrong-in" ? new Color(0.361f, 0.102f, 0.078f) : Ink;

            L(c, timeX, y + 6, 190, 48, e.time, 30, Ink2, null, TextAnchor.MiddleLeft, true);

            var dot = Box(c, dotX - 15, y + 16, 30, 30, col, 0, "Dot");
            dot.sprite = UIKit.Circle();

            float bw = W(badge, 26) + 26f;
            Box(c, txtX, y + 6, bw, 48, col, 8, "Badge");
            L(c, txtX, y + 6, bw, 48, badge, 26, new Color(0.97f, 0.97f, 0.95f), null, TextAnchor.MiddleCenter, true);

            float wx = txtX + bw + 14f;
            L(c, wx, y + 4, rightEdge - wx, 52, e.who, 34, textCol, null, TextAnchor.MiddleLeft, true);
            float ry = y + 58f;

            int tln = Lines(e.text, maxW, 30);
            var tt = L(c, txtX, ry, maxW, 46f * tln, e.text, 30, Ink);
            tt.horizontalOverflow = HorizontalWrapMode.Wrap;
            tt.lineSpacing = 1.12f;
            ry += 44f * tln;

            if (!string.IsNullOrEmpty(e.why))
            {
                int ln = Lines(e.why, maxW, 28);
                var whyT = L(c, txtX, ry, maxW, 42f * ln, e.why, 28, Ink2);
                whyT.horizontalOverflow = HorizontalWrapMode.Wrap;
                whyT.lineSpacing = 1.12f;
                ry += 42f * ln;
            }
            y = ry + 30f;
        }

        // 時間軸長度跟返實際內容
        var tl = c.GetChild(tlIdx);
        tl.GetComponent<RectTransform>().sizeDelta = new Vector2(2f, Mathf.Max(20f, y - logTop - 36f));

        // 分隔線
        Box(c, 44, y + 6, 880, 4, new Color(0.275f, 0.176f, 0.098f, 0.5f), 0, "SumRule");
        y += 40f;

        // 安全度
        L(c, 44, y, 240, 52, "安全度", 32, Ink2);
        for (int i = 0; i < NightState.SafetyMax; i++)
        {
            var d = Box(c, 420 + i * 48, y + 12, 30, 30, i < ns.Safety ? Red : new Color(0, 0, 0, 0), 0, "Heart" + i);
            d.sprite = UIKit.Circle();
            if (i >= ns.Safety)
            {
                var ring = UIKit.Rect(d.transform, 0, 0, 30, 30, new Color(0.353f, 0.157f, 0.118f, 0.55f), "Ring");
                ring.sprite = UIKit.Circle();
                var hole = Box(d.transform, 2, 2, 26, 26, Paper1, 0, "Hole");
                hole.sprite = UIKit.Circle();
            }
        }
        L(c, 700, y, 250, 52, ns.Safety + " / " + NightState.SafetyMax, 32, Ink, null, TextAnchor.MiddleRight, true);
        y += 68f;

        // 住客信任
        L(c, 44, y, 240, 52, "住客信任", 32, Ink2);
        Box(c, 360, y + 22, 290, 20, new Color(0.235f, 0.157f, 0.078f, 0.18f), 10, "TrustBg");
        Box(c, 360, y + 22, Mathf.Max(10f, 290f * ns.Trust / 100f), 20, new Color(0.765f, 0.604f, 0.271f), 10, "TrustFill");
        int delta = ns.Trust - ns.TrustBefore;
        L(c, 640, y, 180, 52, ns.Trust + " / 100", 32, Ink, null, TextAnchor.MiddleRight, true);
        if (delta != 0)
            L(c, 824, y, 104, 52, (delta > 0 ? "+" : "") + delta, 28, delta > 0 ? Green : Red, null, TextAnchor.MiddleRight, true);
        y += 72f;

        // 三格統計
        string[] labels = { "訪客", "判斷正確", "判斷錯誤" };
        string[] vals = { evs.Count.ToString(), ns.CorrectCount.ToString(), (evs.Count - ns.CorrectCount).ToString() };
        float bwid = 270f, gap = 22f, bx = 44f;
        for (int i = 0; i < 3; i++)
        {
            Box(c, bx + i * (bwid + gap), y, bwid, 152, new Color(1f, 1f, 1f, 0.18f), 8, "Stat" + i);
            L(c, bx + i * (bwid + gap), y + 16, bwid, 72, vals[i], 54, Ink, Serif, TextAnchor.MiddleCenter, true);
            L(c, bx + i * (bwid + gap), y + 98, bwid, 42, labels[i], 28, Ink3, null, TextAnchor.MiddleCenter);
        }
        y += 186f;

        // 兩掣
        var back = UIKit.Rect(c, 44, y, 420, 150, new Color(0.953f, 0.914f, 0.800f), "BackBtn");
        back.sprite = StyleKit.Round(16); back.type = Image.Type.Sliced;
        L(back.transform, 0, 0, 420, 150, "返回標題", 54, Ink, Serif, TextAnchor.MiddleCenter, true);
        backRt = back.rectTransform;

        var next = UIKit.Rect(c, 504, y, 420, 150, new Color(0.184f, 0.365f, 0.227f), "NextBtn");
        next.sprite = StyleKit.Round(16); next.type = Image.Type.Sliced;
        L(next.transform, 0, 0, 420, 150, "下一晚", 54, new Color(0.953f, 0.914f, 0.812f), Serif, TextAnchor.MiddleCenter, true);
        nextRt = next.rectTransform;

        PaperBehind(parent, c, H, 60f, y + 180f);
    }
}
