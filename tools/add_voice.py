#!/usr/bin/env python3
"""將真人錄音加入遊戲：轉 mp3、記入 tools/manual_voice.json（gen_voice.py 唔會覆蓋）。

用法：
  python3 tools/add_voice.py <錄音檔> <clip> [--line "對白文字"] [--night N --visitor "陳太"]

clip 命名：
  訪客 = n{晚}_{次序}（次序由 0 開始，跟 Assets/Resources/night{n}.json 嘅 visitors）
  忠伯開場 = intro_1 / intro_2 / intro_3

例子：
  python3 tools/add_voice.py ~/Desktop/chen.mp3 n2_0 --line "我係 2A 陳太，唔該晒，開門啦。" --night 2 --visitor "陳太"
"""
import argparse, json, os, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
AUDIO = os.path.join(ROOT, "Assets", "Resources", "Audio")
MANUAL = os.path.join(ROOT, "tools", "manual_voice.json")
FFMPEG = os.path.expanduser("~/.hermes/tools/ffmpeg-9.0.1-darwin-arm64/ffmpeg")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("file")
    ap.add_argument("clip")
    ap.add_argument("--line", help="更新對白文字（要同錄音一致）")
    ap.add_argument("--night", type=int)
    ap.add_argument("--visitor", help="訪客名（例如 陳太）；要用 --night")
    a = ap.parse_args()

    os.makedirs(AUDIO, exist_ok=True)
    out = os.path.join(AUDIO, a.clip + ".mp3")
    subprocess.run([FFMPEG, "-y", "-loglevel", "error", "-i", a.file,
                    "-ac", "1", "-ar", "44100", "-b:a", "64k", out], check=True)
    print("✓ 聲音 →", out)

    manual = []
    if os.path.exists(MANUAL):
        manual = json.load(open(MANUAL, encoding="utf-8"))
    if a.clip not in manual:
        manual.append(a.clip)
    json.dump(sorted(manual), open(MANUAL, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("✓ 記入 manual_voice.json（gen_voice.py 唔會再覆蓋）")

    if a.line and a.night:
        nf = os.path.join(ROOT, "Assets", "Resources", "night%d.json" % a.night)
        d = json.load(open(nf, encoding="utf-8"))
        idx = None
        if a.clip.startswith("n%d_" % a.night):
            try:
                idx = int(a.clip.split("_")[1])
            except Exception:
                idx = None
        if idx is None or not (0 <= idx < len(d["visitors"])):
            print("⚠ 對唔到 night%d 嘅訪客次序，冇改對白" % a.night)
        else:
            old = d["visitors"][idx]["line"]
            d["visitors"][idx]["line"] = a.line
            json.dump(d, open(nf, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
            print("✓ 對白更新 night%d #%d：%s → %s" % (a.night, idx, old, a.line))


if __name__ == "__main__":
    main()
