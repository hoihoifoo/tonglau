using System.Collections.Generic;
using System.Text;
using TongLau.Core;
using UnityEngine;
using UnityEngine.UI;

/// <summary>面板美術：住客登記簿 / 夜更報告（跟用戶 HTML mockup：紙張、明體標題、印章、徽章）。</summary>
public static class PanelUi
{
    // 顏色跟 mockup CSS
    public static readonly Color Paper1 = new Color(0.914f, 0.863f, 0.737f);
    public static readonly Color Paper2 = new Color(0.863f, 0.800f, 0.643f);
    public static readonly Color Ink = new Color(0.169f, 0.129f, 0.094f);
    public static readonly Color Ink2 = new Color(0.353f, 0.290f, 0.224f);
    public static readonly Color Ink3 = new Color(0.541f, 0.471f, 0.373f);
    public static readonly Color Red = new Color(0.608f, 0.165f, 0.133f);
    public static readonly Color Green = new Color(0.184f, 0.365f, 0.227f);
    public static readonly Color Amber = new Color(0.604f, 0.416f, 0.090f);
    public static readonly Color Teal = new Color(0.243f, 0.420f, 0.471f);
    public static readonly Color Pill = new Color(0.290f, 0.227f, 0.165f);
    public static readonly Color Rule = new Color(0.353f, 0.275f, 0.176f, 0.22f);
    public static readonly Color Wash = new Color(1f, 1f, 1f, 0.20f);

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

    // ---------- 小工具 ----------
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

    static string Pad(string s) { return s; }

    // ---------- 紙張底 ----------
    public static RectTransform Sheet(Transform parent, float H, float y, float h)
    {
        var card = UIKit.Rect(parent, 56, y, 968, h, Paper1, "Paper");
        card.sprite = StyleKit.Round(10); card.type = Image.Type.Sliced;
        // 內框線
        var inner = UIKit.Rect(parent, 66, y + 10, 948, h - 20, new Color(0.353f, 0.235f, 0.118f, 0.22f), "Inner");
        inner.sprite = StyleKit.Round(8); inner.type = Image.Type.Sliced;
        var fill = UIKit.Rect(parent, 68, y + 12, 944, h - 24, Paper1, "InnerFill");
        fill.sprite = StyleKit.Round(8); fill.type = Image.Type.Sliced;
        fill.color = new Color(0.906f, 0.859f, 0.741f);
        return card.rectTransform;
    }

    static void Header(Transform paper, string kicker, string title, string sub, string stamp, float y, float w)
    {
        L(paper, 44, y + 26, w - 200, 40, kicker, 26, Ink3);
        L(paper, 44, y + 66, w - 200, 90, title, 62, Ink, Serif, TextAnchor.MiddleLeft, true);
        if (!string.IsNullOrEmpty(sub)) L(paper, 44, y + 156, w - 60, 40, sub, 26, Ink2);

        // 紅色印章（轉 -8°）
        if (!string.IsNullOrEmpty(stamp))
        {
            float sw = W(stamp, 26) + 40f;
            var st = UIKit.Rect(paper, w - sw - 26, y + 30, sw, 56, new Color(0, 0, 0, 0), "Stamp").rectTransform;
            var frame = UIKit.Rect(st, 0, 0, sw, 56, new Color(Red.r, Red.g, Red.b, 0.14f), "StampFrame");
            frame.sprite = StyleKit.Round(8); frame.type = Image.Type.Sliced;
            L(st, 0, 0, sw, 56, stamp, 26, Red, Serif, TextAnchor.MiddleCenter, true);
            st.localEulerAngles = new Vector3(0f, 0f, 8f);
        }

        // 兩條頭線
        Box(paper, 40, y + 206, w - 80, 4, new Color(0.275f, 0.176f, 0.098f, 0.55f), 0, "Hr1");
        Box(paper, 40, y + 218, w - 80, 2, new Color(0.275f, 0.176f, 0.098f, 0.30f), 0, "Hr2");
    }

    // ---------- 住客登記簿 ----------
    public static void BuildRegister(Transform parent, NightData data, float H)
    {
        float paperY = 70f, paperH = 1780f;
        Sheet(parent, H, paperY, paperH);
        var paper = parent;
        float w = 968f;

        Header(paper, "忠安樓 · 管理處", "住客登記簿", "對清楚衫著、時間同備註先好開閘", "機密", paperY, w);

        float y = paperY + 236f;
        float x = 100f;           // 內容左邊（unit 方格左邊）
        float textX = 226f;       // 文字欄左邊
        float maxW = 1000f - textX;

        // 同一單位合併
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

            // 單位方格
            var ub = Box(paper, x, y, 100, 100, new Color(1f, 1f, 1f, 0.16f), 12, "Unit " + unit);
            var ubEdge = UIKit.Rect(paper, x, y, 100, 100, new Color(0, 0, 0, 0), "UnitEdge");
            ubEdge.sprite = StyleKit.Round(12); ubEdge.type = Image.Type.Sliced;
            ubEdge.color = new Color(0.235f, 0.157f, 0.078f, 0.55f);
            // 用內圈遮返做框
            var ubFill = Box(paper, x + 2, y + 2, 96, 96, new Color(0.914f, 0.863f, 0.737f), 10, "UnitFill");
            L(paper, x, y, 100, 100, unit, 46, Ink, Serif, TextAnchor.MiddleCenter, true);

            if (empty)
            {
                var r = list[0];
                string tag = r.traits == "（空置）" ? "空置" : (r.traits == "（已封）" ? "已封" : r.traits);
                float tagW = W(tag, 40) + 28f;
                Box(paper, textX, y + 14, tagW, 64, new Color(Red.r, Red.g, Red.b, 0.08f), 8, "TagBg");
                L(paper, textX, y + 14, tagW, 64, tag, 40, Red, Serif, TextAnchor.MiddleCenter, true);
                L(paper, textX + tagW + 24, y + 14, maxW - tagW - 20, 64, r.note, 28, Red);
                y += 112f;
            }
            else
            {
                float ry = y;
                for (int ri = 0; ri < list.Count; ri++)
                {
                    var r = list[ri];
                    if (ri > 0) { Box(paper, textX, ry, maxW - 24, 2, Rule, 0, "DotRule"); ry += 12f; }

                    // 名 + 職業
                    L(paper, textX, ry, 300, 50, r.name, 38, Ink, Serif, TextAnchor.MiddleLeft, true);
                    float nameW = W(r.name, 38) + 16f;
                    L(paper, textX + nameW, ry + 6, 420, 48, r.job, 26, Ink2);

                    // 返屋時間 pill（右對齊）
                    string back = "返 " + r.returnTime;
                    float pw = W(back, 24) + 32f;
                    Box(paper, 1000f - pw, ry + 6, pw, 40, Pill, 20, "Pill");
                    L(paper, 1000f - pw, ry + 6, pw, 40, back, 24, new Color(0.953f, 0.914f, 0.812f), null, TextAnchor.MiddleCenter, true);
                    ry += 52f;

                    // 特徵 chips
                    var chips = r.traits.Split('、');
                    float cx = textX, cy = ry;
                    for (int c = 0; c < chips.Length; c++)
                    {
                        string t = chips[c].Trim();
                        if (t.Length == 0) continue;
                        float cw = W(t, 26) + 28f;
                        if (cx + cw > 1000f - 24f) { cx = textX; cy += 48f; }
                        Box(paper, cx, cy, cw, 46, new Color(1f, 1f, 1f, 0.22f), 8, "Chip");
                        var ce = UIKit.Rect(paper, cx, cy, cw, 46, new Color(0, 0, 0, 0), "ChipEdge");
                        ce.sprite = StyleKit.Round(8); ce.type = Image.Type.Sliced;
                        ce.color = new Color(0.275f, 0.196f, 0.118f, 0.35f);
                        var cf = Box(paper, cx + 2, cy + 2, cw - 4, 42, new Color(0.914f, 0.863f, 0.737f, 0.55f), 6, "ChipFill");
                        L(paper, cx, cy, cw, 46, t, 26, Ink, null, TextAnchor.MiddleCenter);
                        cx += cw + 14f;
                    }
                    ry = cy + 50f;

                    if (!string.IsNullOrEmpty(r.note))
                    {
                        L(paper, textX, ry, maxW - 20, 40, "備註　" + r.note, 25, Ink2);
                        ry += 42f;
                    }
                    ry += 6f;
                }
                y = ry + 2f;
            }

            // 分隔虛線（用淡線代替）
            if (gi < order.Count - 1) { Box(paper, 96, y + 6, 888, 2, Rule, 0, "UnitRule"); y += 20f; }
        }

        L(paper, 0, paperY + paperH - 44, w, 36, "撳畫面任何位置收埋", 23, Ink3, null, TextAnchor.MiddleCenter);
    }

    // ---------- 夜更報告 ----------
    static int Lines(string s, float width, int size)
    {
        if (string.IsNullOrEmpty(s)) return 1;
        return Mathf.Max(1, Mathf.CeilToInt(W(s, size) / width));
    }

    public static void BuildReport(Transform parent, NightState ns, float H, out RectTransform backRt, out RectTransform nextRt)
    {
        // 先估事件區高度，紙張長度跟內容（唔想底部留一大嚿空白）
        float evEst = 0f;
        for (int i = 0; i < ns.Events.Count; i++)
        {
            var e = ns.Events[i];
            evEst += 88f;
            if (!string.IsNullOrEmpty(e.why)) evEst += 42f * Lines(e.why, 560f, 24) + 10f;
        }
        float paperY = 60f, paperH = Mathf.Clamp(246f + evEst + 340f + 230f, 1200f, 1800f);
        paperH = Mathf.Min(paperH, H - 90f);
        Sheet(parent, H, paperY, paperH);
        var paper = parent;
        float w = 968f;
        string stamp = ns.Safety > 0 ? "已交更" : "失守";
        Header(paper, "第 " + ns.Data.night + " 晚 · 天光 6:00am", "夜更報告", "", stamp, paperY, w);

        float y = paperY + 246f;
        float timeX = 96f, dotX = 290f, txtX = 340f;
        float maxW = 1010f - txtX;

        var evs = ns.Events;
        float logTop = y + 20f;
        float logEnd = y + evEst - 70f;
        Box(paper, dotX, logTop, 2, Mathf.Max(10f, logEnd - logTop), new Color(0.353f, 0.275f, 0.176f, 0.25f), 0, "Timeline");

        for (int i = 0; i < evs.Count; i++)
        {
            var e = evs[i];
            Color c = e.type == "ok" ? Green : e.type == "block" ? Teal : e.type == "wrong-in" ? Red : Amber;
            string badge = e.type == "ok" ? "平安返屋" : e.type == "block" ? "擋得啱" : e.type == "wrong-in" ? "放錯" : "拒錯";

            L(paper, timeX, y + 6, 190, 44, e.time, 26, Ink2, null, TextAnchor.MiddleLeft, true);

            // 圓點
            var dot = Box(paper, dotX - 14, y + 12, 28, 28, c, 0, "Dot");
            dot.sprite = UIKit.Circle();

            // badge
            float bw = W(badge, 22) + 24f;
            Box(paper, txtX, y + 6, bw, 40, c, 8, "Badge");
            L(paper, txtX, y + 6, bw, 40, badge, 22, new Color(0.97f, 0.97f, 0.95f), null, TextAnchor.MiddleCenter, true);

            // who + text
            float wx = txtX + bw + 12f;
            L(paper, wx, y + 2, 380, 48, e.who, 28, e.type == "wrong-in" ? new Color(0.361f, 0.102f, 0.078f) : Ink, null, TextAnchor.MiddleLeft, true);
            float ww = W(e.who, 28) + 10f;
            L(paper, wx + ww, y + 2, maxW - ww - 6, 48, e.text, 28, e.type == "wrong-in" ? new Color(0.361f, 0.102f, 0.078f) : Ink);

            float ry = y + 54f;
            if (!string.IsNullOrEmpty(e.why))
            {
                int ln = Lines(e.why, maxW - 16f, 24);
                var whyT = L(paper, txtX + bw + 12f, ry, maxW - 16f, 40f * ln, e.why, 24, Ink2);
                whyT.horizontalOverflow = HorizontalWrapMode.Wrap;
                whyT.lineSpacing = 1.15f;
                ry += 42f * ln;
            }
            y = ry + 26f;
        }

        // 分隔
        Box(paper, 96, y + 4, 888, 4, new Color(0.275f, 0.176f, 0.098f, 0.5f), 0, "SumRule");
        y += 34f;

        // 安全度
        L(paper, 96, y, 240, 48, "安全度", 28, Ink2);
        for (int i = 0; i < NightState.SafetyMax; i++)
        {
            var d = Box(paper, 470 + i * 44, y + 10, 28, 28, i < ns.Safety ? Red : new Color(0, 0, 0, 0), 0, "Heart" + i);
            d.sprite = UIKit.Circle();
            if (i >= ns.Safety)
            {
                var ring = UIKit.Rect(d.transform, 0, 0, 28, 28, new Color(0.353f, 0.157f, 0.118f, 0.55f), "Ring");
                ring.sprite = UIKit.Circle();
                var hole = Box(d.transform, 2, 2, 24, 24, Paper1, 0, "Hole");
                hole.sprite = UIKit.Circle();
            }
        }
        L(paper, 780, y, 220, 48, ns.Safety + " / " + NightState.SafetyMax, 28, Ink, null, TextAnchor.MiddleRight, true);
        y += 62f;

        // 住客信任
        L(paper, 96, y, 240, 48, "住客信任", 28, Ink2);
        Box(paper, 380, y + 18, 320, 18, new Color(0.235f, 0.157f, 0.078f, 0.18f), 9, "TrustBg");
        Box(paper, 380, y + 18, Mathf.Max(8f, 320f * ns.Trust / 100f), 18, new Color(0.765f, 0.604f, 0.271f), 9, "TrustFill");
        int delta = ns.Trust - ns.TrustBefore;
        string dtxt = ns.Trust + " / 100" + (delta != 0 ? "　" + (delta > 0 ? "+" : "") + delta : "");
        L(paper, 720, y, 300, 48, dtxt, 28, Ink, null, TextAnchor.MiddleRight, true);
        if (delta != 0)
        {
            // 紅/綠 delta 細字（畫喺最右）
            Color dc = delta > 0 ? Green : Red;
            L(paper, 900, y + 8, 100, 36, (delta > 0 ? "+" : "") + delta, 24, dc, null, TextAnchor.MiddleRight, true);
        }
        y += 62f;

        // 三個統計格
        string[] labels = { "訪客", "判斷正確", "判斷錯誤" };
        string[] vals = { evs.Count.ToString(), ns.CorrectCount.ToString(), (evs.Count - ns.CorrectCount).ToString() };
        float bwid = 282f, gap = 20f, bx = 96f;
        for (int i = 0; i < 3; i++)
        {
            Box(paper, bx + i * (bwid + gap), y, bwid, 140, new Color(1f, 1f, 1f, 0.18f), 8, "Stat" + i);
            L(paper, bx + i * (bwid + gap), y + 18, bwid, 60, vals[i], 44, Ink, Serif, TextAnchor.MiddleCenter, true);
            L(paper, bx + i * (bwid + gap), y + 86, bwid, 36, labels[i], 24, Ink3, null, TextAnchor.MiddleCenter);
        }

        // 按鈕（紙底）
        float by = paperY + paperH - 190f;
        var back = UIKit.Rect(parent, 96, by, 430, 150, new Color(0.953f, 0.914f, 0.800f), "BackBtn");
        back.sprite = StyleKit.Round(16); back.type = Image.Type.Sliced;
        L(back.transform, 0, 0, 430, 150, "返回標題", 48, Ink, Serif, TextAnchor.MiddleCenter, true);
        backRt = back.rectTransform;

        var next = UIKit.Rect(parent, 552, by, 430, 150, new Color(0.184f, 0.365f, 0.227f), "NextBtn");
        next.sprite = StyleKit.Round(16); next.type = Image.Type.Sliced;
        L(next.transform, 0, 0, 430, 150, "下一晚", 48, new Color(0.953f, 0.914f, 0.812f), Serif, TextAnchor.MiddleCenter, true);
        nextRt = next.rectTransform;
    }
}
