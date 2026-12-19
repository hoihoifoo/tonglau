#!/usr/bin/env python3
"""用 macOS `say`（Sinji, zh_HK）生成訪客對白語音 → Assets/Resources/Audio/*.mp3

輸出檔名：訪客 = n{night}_{index}.mp3（index 0-based，跟 night JSON 次序）
          開場（忠伯）= intro_1..3.mp3
每個角色用唔同 pitch（用 ffmpeg asetrate 變聲）＋ speaking rate。

用法：python3 tools/gen_voice.py [--force]
"""
import json, glob, os, subprocess, sys, tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Resources", "Audio")
FFMPEG = os.path.expanduser("~/.hermes/tools/ffmpeg-9.0.1-darwin-arm64/ffmpeg")
SR = 22050
FORCE = "--force" in sys.argv

# 角色 → (pitch, rate)。pitch < 1 = 低沉（男／老），> 1 = 高（女／小朋友）
VOICE = {
    "陳太": (1.04, 180), "陳美玲": (1.04, 180),
    "李伯": (0.80, 150), "陳生": (0.84, 165), "阿 Ken": (0.90, 175),
    "黃師奶": (0.97, 175), "梁太": (1.00, 175), "林小姐": (1.07, 180),
    "鄭小姐": (1.05, 180), "馮生": (0.78, 150), "何婆婆": (0.86, 145),
    "周小妹妹": (1.22, 190), "忠伯": (0.76, 145),
}
DEFAULT = (1.0, 175)

# 已由用戶錄音取代：tools/manual_voice.json（clip 名），另外成個角色跳過
HAND_MADE = {"忠伯"}
MANUAL_FILE = os.path.join(ROOT, "tools", "manual_voice.json")

# 忠伯聲由用戶錄音提供：intro_12.mp3（頭兩句一齊）+ intro_3.mp3（最後一句）
INTRO = []


def synth(out_name, who, text):
    out = os.path.join(OUT, out_name + ".mp3")
    if os.path.exists(out) and not FORCE:
        return False
    pitch, rate = VOICE.get(who, DEFAULT)
    with tempfile.TemporaryDirectory() as td:
        aiff = os.path.join(td, "a.aiff")
        subprocess.run(["say", "-v", "Sinji", "-r", str(rate), "-o", aiff, text], check=True)
        if abs(pitch - 1.0) < 0.005:
            af = "aresample=44100"
        else:
            af = "asetrate=%d*%.3f,aresample=44100,atempo=%.3f" % (SR, pitch, 1.0 / pitch)
        subprocess.run([FFMPEG, "-y", "-loglevel", "error", "-i", aiff,
                        "-af", af, "-b:a", "64k", "-ar", "44100", out], check=True)
    return True


def main():
    os.makedirs(OUT, exist_ok=True)
    manual = set()
    if os.path.exists(MANUAL_FILE):
        manual = set(json.load(open(MANUAL_FILE, encoding="utf-8")))
    made = 0
    for jf in sorted(glob.glob(os.path.join(ROOT, "Assets", "Resources", "night*.json"))):
        d = json.load(open(jf, encoding="utf-8"))
        n = d["night"]
        for i, v in enumerate(d["visitors"]):
            if v["name"] in HAND_MADE:
                continue
            cname = "n%d_%d" % (n, i)
            if cname in manual:
                continue
            if synth(cname, v["name"], v["line"]):
                made += 1
            # 催（8 秒未決定）
            uc = cname + "u"
            if v.get("urge") and uc not in manual and v["name"] not in HAND_MADE:
                if synth(uc, v["name"], v["urge"]):
                    made += 1
            # 反應：開閘 …o、唔開 …d
            for suf, key in (("o", "onOpen"), ("d", "onDeny")):
                cc = cname + suf
                if v.get(key) and cc not in manual and v["name"] not in HAND_MADE:
                    if synth(cc, v["name"], v[key]):
                        made += 1
    for name, who, text in INTRO:
        if synth(name, who, text):
            made += 1
    print("VOICE made=%d out=%s total=%d" % (made, OUT, len(glob.glob(os.path.join(OUT, "*.mp3")))))


if __name__ == "__main__":
    main()
