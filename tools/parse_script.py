#!/usr/bin/env python3
"""將 docs/dialogue.md（唐樓管理員 對白稿）par 成 Assets/Resources/nightN.json。

保留舊 JSON 嘅 tech 欄位（art / shadow / wet / progress / intercom → 新「工具・對講機」文字），
新增：urge / onOpen / onDeny / torch / reportOk / reportBad / story。

用法：python3 tools/parse_script.py
"""
import json, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MD = os.path.join(ROOT, "docs", "dialogue.md")
RES = os.path.join(ROOT, "Assets", "Resources")

ART = {
    "陳太": "chen_tai", "陳美玲": "chen_tai", "李伯": "li_bai", "黃師奶": "huang_shinai",
    "阿 Ken": "aken", "梁太": "liang_tai", "林小姐": "lin_xiaojie", "陳生": "chen_sheng",
    "鄭小姐": "zheng_xiaojie", "馮生": "feng_sheng", "何婆婆": "he_popo",
    "周小妹妹": "zhou_xiaomei", "忠伯": "zhongbo",
}
VOICE_NAME = {  # 對白標題個名 → 立繪/聲線名
    "「2A 陳太」": "陳太", "「鄭小姐」": "鄭小姐", "「6A 馮生」": "馮生", "「1A 李伯」": "李伯",
    "「2B 阿 Ken」": "阿 Ken", "「3A 何婆婆」": "何婆婆", "「4A 周小妹妹」": "周小妹妹",
    "「6B 鄭小姐」": "鄭小姐", "「2B 阿 Ken」一號": "阿 Ken", "「2B 阿 Ken」二號": "阿 Ken",
    "「2B 阿 Ken」二號（3:15am）": "阿 Ken",
}


def split_title(t):
    """'4B 黃師奶' → ('4B','黃師奶'); '自稱「2A 陳太」' → ('2A','陳太'); '6A 馮生' → ('6A','馮生')."""
    t = t.strip()
    t = t.replace("自稱", "").strip()
    m = re.match(r"^「([^」]+)」$", t)
    if m:
        t = m.group(1)
    parts = t.split(None, 1)
    if len(parts) == 2 and re.match(r"^\d+[A-Z]$", parts[0]):
        return parts[0], parts[1].strip()
    m = re.search(r"(\d+[A-Z])", t)
    if m:
        return m.group(1), t.replace(m.group(1), "").strip()
    return "", t


def clean(s):
    s = re.sub(r"（[^（）]*）", "", s)      # 動作描述唔讀
    s = re.sub(r"(\d[A-Z]) ", "\\1\u00a0", s)     # 「4B 黃師奶」唔好斷開
    s = re.sub(r"\([^()]*\)", "", s)
    s = s.strip().strip("「」").strip()
    return s


def has_paren_action(s):
    m = re.findall(r"（([^（）]*)）", s)
    return "；".join(m)


def parse():
    txt = open(MD, encoding="utf-8").read()
    lines = txt.splitlines()

    nights = {}
    grp_meta = False
    cur_night = None
    cur = None
    mode = None   # visitor key

    def new_visitor(hour, title):
        name = title
        v = {"hour": hour, "name": name, "unit": "", "line": "", "urge": "", "onOpen": "",
             "onDeny": "", "torch": "", "intercom": "", "reportOk": "", "reportBad": "",
             "anomaly": "", "why": "", "open": True, "story": False, "storyLines": [],
             "choiceA": "", "replyA": "", "choiceB": "", "replyB": ""}
        return v

    i = 0
    while i < len(lines):
        L = lines[i]
        m = re.match(r"^## 第 (\d) 晚", L)
        if m:
            cur_night = int(m.group(1))
            nights[cur_night] = {"visitors": [], "weather": "", "newTools": "", "note": ""}
            cur = None
            i += 1
            continue
        if cur_night is None:
            i += 1
            continue
        if L.startswith("- 天氣："):
            nights[cur_night]["weather"] = L.split("：", 1)[1].strip()
            i += 1
            continue
        if L.startswith("- 新工具："):
            nights[cur_night]["newTools"] = L.split("：", 1)[1].strip()
            i += 1
            continue
        if L.startswith("- 訪客："):
            nights[cur_night]["note"] = L.split("：", 1)[1].strip()
            i += 1
            continue

        # 普通訪客標題
        m = re.match(r"^### (\d+)\. (\d+:\d+(?:am|pm))\s+(.+)$", L)
        if m:
            unit, name = split_title(m.group(3).strip())
            if name.startswith("忠伯"):
                name = "忠伯"
            cur = new_visitor(m.group(2), name)
            cur["unit"] = unit
            grp_meta = False
            if name == "忠伯":
                cur["story"] = True
                cur["open"] = False
            nights[cur_night]["visitors"].append(cur)
            mode = None
            i += 1
            continue

        # 雙胞胎阿 Ken（兩個時間、兩個 block）
        m = re.match(r"^### 6 同 7\.", L)
        if m:
            grp_meta = True
            cur = None          # 下面嗰批 meta 係寫俾兩兄弟，唔好改到上一位
            i += 1
            continue
        m = re.match(r"^第(一|二)個[（(](\d+:\d+am)", L.strip())
        if m:
            cur = new_visitor(m.group(2), "阿 Ken")
            cur["unit"] = "2B"
            if grp_meta:
                cur["open"] = False
                cur["anomaly"] = "D03 兩個一樣嘅住客"
                cur["why"] = "十分鐘之內出現兩個一樣嘅阿 Ken，連耳環位置、講嘢都一樣。守則第 7 條：兩個都唔開，打對講機上樓問清楚。"
            nights[cur_night]["visitors"].append(cur)
            mode = None
            i += 1
            continue

        if cur is None:
            i += 1
            continue

        # 忠伯劇情
        if L.startswith("### 10. 4:58am"):
            cur = new_visitor("4:58am", "忠伯")
            cur["unit"] = ""
            grp_meta = False
            cur["story"] = True
            cur["open"] = False
            nights[cur_night]["visitors"].append(cur)
            i += 1
            continue

        # meta
        if L.startswith("- 真假："):
            val = L.split("：", 1)[1].strip()
            cur["open"] = ("真住客" in val) or ("真（可疑）" in val)
            if "異常" in val:
                cur["open"] = False
            if "異常" in val or "假" in val:
                m2 = re.search(r"（([^（）]*)）", val)
                cur["anomaly"] = m2.group(1) if m2 else "異常"
            else:
                cur["anomaly"] = ""          # 真住客：唔可以留字，否則 Decide 當異常
            i += 1
            continue
        if L.startswith("- 正確選擇："):
            sel = L.split("：", 1)[1].strip()
            cur["open"] = sel.startswith("開閘")
            if "唔好應" in sel:
                cur["open"] = False
            i += 1
            continue
        if L.startswith("- 破綻："):
            cur["why"] = L.split("：", 1)[1].strip()
            i += 1
            continue

        # 對白
        m = re.match(r"^【([^】]+)】(.+)$", L.strip())
        if m:
            tag, body = m.group(1), m.group(2)
            if tag.startswith("撳鐘"):
                cur["line"] = clean(body)
            elif tag.startswith("催"):
                if not cur["urge"]:
                    cur["urge"] = clean(body)
            elif tag.startswith("開閘"):
                cur["onOpen"] = clean(body)
            elif tag.startswith("唔開"):
                cur["onDeny"] = clean(body)
            elif "手電筒" in tag:
                cur["torch"] = clean(body)
            elif "對講機" in tag:
                cur["intercom"] = cur["intercom"] or body.strip()
            elif "報告" in tag and "選啱" in tag:
                cur["reportOk"] = clean(body)
            elif "報告" in tag and "選錯" in tag:
                cur["reportBad"] = clean(body)
            i += 1
            continue

        # 忠伯對白（忠伯：「…」）
        m = re.match(r"^忠伯：「(.+)」$", L.strip())
        if m:
            cur["storyLines"].append(m.group(1))
            i += 1
            continue
        # 選項
        m = re.match(r'^- 選項 A「(.+)」', L.strip())
        if m:
            cur["choiceA"] = m.group(1)
            i += 1
            continue
        m = re.match(r'^- 選項 B「(.+)」', L.strip())
        if m:
            cur["choiceB"] = m.group(1)
            i += 1
            continue
        m = re.match(r"^\s*- 忠伯：「(.+)」", L)
        if m:
            if cur["replyA"] == "":
                cur["replyA"] = m.group(1)
            else:
                cur["replyB"] = m.group(1)
            i += 1
            continue

        i += 1

    return nights


def emit(nights):
    """寫 Assets/Resources/nightN.json（保留舊 tech 欄位：rules/residents/nextRuleNight...）。"""
    base = {}
    for n in (1, 2, 3):
        path = os.path.join(RES, "night%d.json" % n)
        base[n] = json.load(open(path, encoding="utf-8"))
    all_res = None
    for n in (1, 2, 3):
        if all_res is None:
            all_res = base[n]["residents"]
    drop = {1: ["3A", "3B", "4A", "6A", "7A"], 2: ["3A", "4A", "7A"], 3: []}
    for n, d in nights.items():
        b = base[n]
        vs = []
        N = len(d["visitors"])
        for i, v in enumerate(d["visitors"]):
            v["progress"] = round((i + 1) / (N + 1), 3)
            v["art"] = ART.get(v["name"], "")
            v["shadow"] = not (v["name"] == "周小妹妹")
            v["wet"] = bool(b.get("isRaining", False)) and not (v["name"] == "馮生" and not v["open"])
            v["okText"] = v["reportOk"]
            v["wrongText"] = v["reportBad"]
            vs.append(v)
        out = {
            "night": n,
            "isRaining": bool(b.get("isRaining", False)),
            "nextRuleNight": 2 if n == 1 else (3 if n == 2 else 4),
            "ruleNewFrom": 0 if n == 1 else (5 if n == 2 else 7),
            "rules": b["rules"],
            "residents": [r for r in all_res if r["unit"] not in drop[n]],
            "visitors": vs,
            "openingNote": d.get("weather", ""),
        }
        json.dump(out, open(os.path.join(RES, "night%d.json" % n), "w", encoding="utf-8"),
                  ensure_ascii=False, indent=2)
        print("written night%d：%d visitors, %d residents, %d rules" % (
            n, len(vs), len(out["residents"]), len(out["rules"])))


def main():
    nights = parse()
    emit(nights)
    for n, d in nights.items():
        vs = d["visitors"]
        print("=== 第 %d 晚：%s｜%s｜%s" % (n, d["weather"], d["newTools"], d["note"]))
        for v in vs:
            print("  %-8s %-14s open=%-5s art=%-14s line=%s" % (
                v["hour"], v["name"], v["open"], ART.get(v["name"], "-"),
                (v["line"] or "（story）")[:34]))
        print("  總數", len(vs))
    json.dump(nights, open("/tmp/parsed_nights.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("→ /tmp/parsed_nights.json")


if __name__ == "__main__":
    main()
