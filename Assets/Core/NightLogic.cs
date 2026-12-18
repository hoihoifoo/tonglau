using System;
using System.Collections.Generic;

namespace TongLau.Core
{
    /// <summary>住客登記簿一行。</summary>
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
        public string hour;        // 例："11:20pm"
        public string name;        // 訪客自稱
        public string unit;        // 訪客自稱單位
        public string line;        // 自我介紹對白
        public string anomaly;     // 空 = 正常；否則係異常編號＋描述（例："B02 講錯名"）
        public string result;      // 夜更報告用嘅結果描述
        public bool open;          // true = 應該開閘
        public float progress;     // 0–1，時間條位置
    }

    [Serializable]
    public class NightData
    {
        public int night;
        public bool isRaining;
        public string[] rules;
        public ResidentRow[] residents;
        public VisitorRow[] visitors;
    }

    /// <summary>一晚嘅狀態機：安全度、信任、每個人嘅決定同報告。零引擎依賴。</summary>
    public class NightState
    {
        public const int SafetyMax = 3;
        public const int TrustStart = 100;

        public NightData Data;
        public int Index;
        public int Safety = SafetyMax;
        public int Trust = TrustStart;
        public readonly List<string> Report = new List<string>();

        public NightState(NightData data) { Data = data; }

        public bool Done => Data == null || Index >= Data.visitors.Length;
        public VisitorRow Current => Done ? null : Data.visitors[Index];

        /// <summary>玩家決定。即時唔公開結果，只記低，天光報告先講。</summary>
        public void Decide(bool open)
        {
            var v = Current;
            if (v == null) return;

            bool anomalous = !string.IsNullOrEmpty(v.anomaly);

            if (open && anomalous)
            {
                Safety = Math.Max(0, Safety - 1);
                Report.Add($"{v.hour}　開咗閘畀「{v.name}」（{v.anomaly}）。{v.result}");
            }
            else if (!open && !anomalous)
            {
                Trust = Math.Max(0, Trust - 15);
                Report.Add($"{v.hour}　{v.unit} {v.name} 投訴：做完成晚返到嚟，看更唔開門。");
            }
            else if (open)
            {
                Report.Add($"{v.hour}　{v.unit} {v.name} 平安返到屋企。");
            }
            else
            {
                Report.Add($"{v.hour}　擋住咗「{v.name}」，好彩（{v.anomaly}）。");
            }

            Index++;
        }
    }
}
