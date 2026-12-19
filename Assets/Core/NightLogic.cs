using System;
using System.Collections.Generic;

namespace TongLau.Core
{
    [Serializable]
    public class ResidentRow
    {
        public string unit;
        public string name;
        public string realName;
        public string job;
        public string traits;
        public string returnTime;
        public string note;
    }

    /// <summary>一個訪客（固定劇本）。open = 正確決定係咪開閘。</summary>
    [Serializable]
    public class VisitorRow
    {
        public string hour;        // "11:20pm"
        public string name;        // 訪客自稱
        public string unit;        // 訪客自稱單位
        public string line;        // 自我介紹對白
        public string anomaly;     // 空 = 正常；否則異常編號＋描述（"B02 講錯名"）
        public string why;         // 破綻解釋（報告用）
        public string okText;      // 正常訪客嘅報告句（可空）
        public string wrongText;   // 拒錯時住客投訴句（可空）
        public bool open;
        public float progress;
        public bool shadow;        // 手電筒：地下有冇影
        public bool wet;           // 落雨夜：身上濕唔濕
        public string intercom;    // 對講機上樓問到嘅嘢（可空）
        public string art;         // 立繪檔名（Resources/visitors/xxx）
        public string urge;        // 8 秒未決定嘅催促句
        public string onOpen;      // 開閘後反應
        public string onDeny;      // 唔開後反應
        public string torch;       // 手電筒照到嘅嘢（文字）
        public string reportOk;    // 報告：揀啱
        public string reportBad;   // 報告：揀錯
        public bool story;         // 劇情（忠伯），冇得揀
        public string[] storyLines;
        public string choiceA, choiceB, replyA, replyB;
    }

    [Serializable]
    public class NightData
    {
        public int night;
        public bool isRaining;
        public int nextRuleNight;
        public int ruleNewFrom;    // 由第幾條開始係「今晚新增」（0 = 冇）
        public string[] rules;
        public ResidentRow[] residents;
        public VisitorRow[] visitors;
    }

    /// <summary>夜更報告一行。</summary>
    public class ReportEvent
    {
        public string time;
        public string type;   // ok / block / wrong-in / wrong-out
        public string who;
        public string text;
        public string why;
    }

    /// <summary>一晚嘅狀態機。零引擎依賴，可以 headless 測。</summary>
    public class NightState
    {
        public const int SafetyMax = 3;
        public const int TrustStart = 100;

        public NightData Data;
        public int Index;
        public int Safety = SafetyMax;
        public int Trust = TrustStart;
        public int TrustBefore = TrustStart;
        public int TorchUses = 5;
        public int IntercomUses = 3;
        public int TorchMax = 5;
        public int IntercomMax = 3;
        public readonly List<ReportEvent> Events = new List<ReportEvent>();

        public NightState(NightData data) { Data = data; }

        public bool Done => Data == null || Index >= Data.visitors.Length;
        public VisitorRow Current => Done ? null : Data.visitors[Index];

        public bool TorchUnlocked => Data != null && Data.night >= 2;
        public bool IntercomUnlocked => Data != null && Data.night >= 3;

        public int CorrectCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Events.Count; i++)
                    if (Events[i].type == "ok" || Events[i].type == "block") n++;
                return n;
            }
        }

        /// <summary>劇情訪客（忠伯）：唔計分，直接跳去下一位。</summary>
        public void SkipStory()
        {
            if (Current != null && Current.story) Index++;
        }

        /// <summary>玩家決定。即時唔公開結果，只記低，天光報告先講。</summary>
        public void Decide(bool open)
        {
            var v = Current;
            if (v == null) return;

            bool anomalous = !string.IsNullOrEmpty(v.anomaly);
            var e = new ReportEvent { time = v.hour, who = v.unit + " " + v.name };

            if (open && anomalous)
            {
                Safety = Math.Max(0, Safety - 1);
                e.type = "wrong-in";
                e.who = "「" + v.name + "」";
                e.text = string.IsNullOrEmpty(v.reportBad) ? "你開咗閘畀佢。" : v.reportBad;
                e.why = "破綻：" + v.why;
            }
            else if (!open && !anomalous)
            {
                Trust = Math.Max(0, Trust - 15);
                e.type = "wrong-out";
                e.text = string.IsNullOrEmpty(v.reportBad) ? "做完成晚返到嚟，看更唔肯開門。" : v.reportBad;
                e.why = "";
            }
            else if (open)
            {
                e.type = "ok";
                e.text = string.IsNullOrEmpty(v.reportOk) ? "準時返到。" : v.reportOk;
            }
            else
            {
                e.type = "block";
                e.who = "「" + v.name + "」";
                e.text = string.IsNullOrEmpty(v.reportOk) ? "你擋住咗佢。" : v.reportOk;
                e.why = "破綻：" + v.why;
            }

            Events.Add(e);
            Index++;
        }
    }
}
