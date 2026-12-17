using System.Collections.Generic;
using UnityEngine;

public enum Lang { EN = 0, ZH = 1 }

/// <summary>
/// 極簡雙語：英文原文做 key，揀中文時查表換成繁體中文。
/// 中文用圓體（jf open 粉圓，OFL 授權），字型已 subset 到只含用得到嘅字。
/// </summary>
public static class Loc
{
    public static Lang Current = Lang.EN;

    public static bool IsZh => Current == Lang.ZH;

    private static Font _zh;

    /// <summary>中文圓體；未載入到就 fallback 去預設字型。</summary>
    public static Font ZhFont
    {
        get
        {
            if (_zh == null)
            {
                _zh = Resources.Load<Font>("Fonts/cjk_round");
                if (_zh == null) Debug.LogWarning("[LOC] 搵唔到 Fonts/cjk_round");
            }
            return _zh;
        }
    }

    /// <summary>英文原文 → 繁體中文。</summary>
    private static readonly Dictionary<string, string> Zh = new Dictionary<string, string>
    {
        // 頂部 HUD
        { "LEVEL {0}", "第 {0} 關" },
        { "MOVES", "步數" },
        { "UNDO", "復原" },
        { "HINT", "提示" },
        { "TUBE", "加架" },

        // 提示訊息
        { "NO LEVELS FOUND", "搵唔到關卡資料" },
        { "CAN'T POUR THERE", "唔可以倒去嗰度" },
        { "NOT AVAILABLE", "暫時用唔到" },
        { "NOT ENOUGH COINS", "金幣不足" },
        { "DRAG AN ITEM TO ANOTHER SHELF", "將貨品拖去另一個架" },
        { "FINISH {0} COLOUR TO UNLOCK", "完成 {0} 隻色就會解鎖" },
        { "MARKED SHELF ONLY TAKES ITS ITEM", "有標記嘅架只收指定貨品" },
        { "SOME ITEMS STAY HIDDEN UNTIL THEY RISE", "有啲貨品升到最頂先會現身" },
        { "NO HINT AVAILABLE", "呢個局面冇好嘅下一步" },
        { "BOSS LEVEL", "大佬關！" },
        { "RESTARTED", "已重新開始" },
        { "RESTART", "重新開始" },
        { "COZY MODE", "悠閒模式" },
        { "ORDER", "訂單" },
        { "UNLOCK SHELF", "解鎖貨架" },
        { "SPEND {0} COINS TO UNLOCK THIS SHELF?", "用 {0} 金幣解鎖呢個架？" },
        { "UNLOCK  ({0})", "解鎖  ({0})" },
        { "CANCEL", "取消" },
        { "SHELF UNLOCKED", "貨架已解鎖" },
        { "THE CAT IS IN THE WAY!", "貓擋住咗！等一陣" },
        { "TAP THE CAT TO SHOO IT AWAY!", "貓店長跳上貨架！撳佢一下趕走" },
        { "THE CAT RAN AWAY!", "貓跑走咗！" },
        { "THE CAT RAN AWAY! +{0}", "貓跑走咗！ +{0}" },
        { "ORDER COMPLETE", "訂單完成！" },
        { "ORDER DONE {0}/{1} · {2} MOVES", "訂單 {0}/{1} · 用咗 {2} 步" },
        { "ORDER {0}/{1}", "訂單 {0}/{1}" },
        { "COZY ON", "悠閒模式：唔計時" },
        { "COZY OFF", "已恢復計時" },
        { "JUMP TO LEVEL", "跳到第幾關" },
        { "GO", "跳" },
        { "ENTER A LEVEL NUMBER", "請輸入關卡號碼" },

        // 過關
        { "LEVEL COMPLETE", "過關！" },
        { "+{0} COINS", "+{0} 金幣" },
        { "MOVES USED: {0}", "用咗 {0} 步" },
        { "NEXT LEVEL", "下一關" },
        { "COINS", "金幣" },

        // 失敗
        { "TIME'S UP", "時間到" },
        { "OUT OF MOVES", "步數用完" },
        { "The guest is still waiting...", "客人仲喺度等…" },
        { "No moves left.", "冇步數喇。" },
        { "EXTEND +30s  ({0})", "加時 +30 秒（{0}）" },
        { "REVIVE +5  ({0})", "復活 +5 步（{0}）" },
        { "RETRY", "再試一次" },

        // 設定
        { "SETTINGS", "設定" },
        { "LANGUAGE", "語言" },
        { "MUSIC", "音樂" },
        { "SOUND FX", "音效" },
        { "HAPTICS", "震動" },
        { "TEST SOUND", "試音效" },
        { "TEST MUSIC", "試音樂" },
        { "PLAY", "播放" },
        { "ON", "開" },
        { "OFF", "關" },
        { "CLOSE", "關閉" },
        { "SHELF SKIN", "架款" },
        { "RESET PROGRESS", "重設進度" },
        { "TAP AGAIN TO RESET", "再撳一次確認重設" },

        // 測試關卡（上架前會隱藏）
        { "LEVEL +1", "關卡 +1" },
        { "LEVEL +10", "關卡 +10" },
        { "LV {0}", "LV {0}" },

        // 第一關教學
        { "HOW TO PLAY", "玩法" },
        { "PUT 4 OF THE SAME ITEM ON ONE SHELF", "四件同款放埋一個架，先算完成" },
        { "PRESS AND DRAG AN ITEM TO ANOTHER SHELF", "按住貨品，拖去另一個架" },
        { "COMPLETE THE ORDER TO CLEAR THE LEVEL", "完成訂單要求，先可以過關" },
        { "GOT IT", "明白" },

        // 金幣商店
        { "COIN SHOP", "金幣商店" },
        { "STARTER", "入門包" },
        { "+40% BONUS", "+40% 贈送" },
        { "+100% BONUS", "+100% 贈送" },
        { "+300% BONUS", "+300% 贈送" },
        { "BEST VALUE", "最抵買" },
        { "DEMO MODE — TAP TO ADD COINS", "示範模式：撳即時加金幣" },
        { "COMING SOON", "即將推出" },
        { "COMING SOON — THANKS FOR YOUR SUPPORT!", "即將推出，多謝支持！" },

        // 語言選擇
        { "CHOOSE LANGUAGE", "選擇語言" },
        { "ENGLISH", "English" },
        { "TRADITIONAL CHINESE", "繁體中文" },
    };

    public static string T(string en, params object[] args)
    {
        if (Current == Lang.ZH && Zh.TryGetValue(en, out var zh))
            return args != null && args.Length > 0 ? string.Format(zh, args) : zh;
        return args != null && args.Length > 0 ? string.Format(en, args) : en;
    }
}
