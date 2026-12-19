"""去白底 + 出透明 PNG + 砌 preview（貓放喺枱上茶壺同電話之間）。"""
from PIL import Image, ImageFilter
import numpy as np, os, sys

ROOT = os.path.expanduser("~/Projects/TongLau")
SRC = os.path.join(ROOT, "art", "cat_taro_design.jpg")
OUT = os.path.join(ROOT, "Assets", "Resources", "theme", "cat_taro.png")

im = Image.open(SRC).convert("RGB")
a = np.array(im).astype(np.float32)

# 由邊界 flood fill：white-ish 區域 == 背景
h, w, _ = a.shape
whiteish = (a > 232).all(axis=2)
bg = np.zeros((h, w), bool)
from collections import deque
dq = deque()
for x in range(w):
    for y in (0, h - 1):
        if whiteish[y, x] and not bg[y, x]:
            bg[y, x] = True; dq.append((y, x))
for y in range(h):
    for x in (0, w - 1):
        if whiteish[y, x] and not bg[y, x]:
            bg[y, x] = True; dq.append((y, x))
while dq:
    y, x = dq.popleft()
    for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        ny, nx = y + dy, x + dx
        if 0 <= ny < h and 0 <= nx < w and whiteish[ny, nx] and not bg[ny, nx]:
            bg[ny, nx] = True; dq.append((ny, nx))

alpha = np.where(bg, 0, 255).astype(np.uint8)
al = Image.fromarray(alpha).filter(ImageFilter.GaussianBlur(1.2))
rgba = np.dstack([a.astype(np.uint8), np.array(al)])
img = Image.fromarray(rgba, "RGBA")

# trim to content
bbox = Image.fromarray(np.where(bg, 0, 255).astype(np.uint8)).getbbox()
img = img.crop(bbox)
img.save(OUT)
print("cat png", img.size, "bbox", bbox)

# preview：貓放喺 counter 茶壺(右邊)同電話(左邊)之間
counter = Image.open(os.path.join(ROOT, "Assets", "Resources", "theme", "counter.png")).convert("RGBA")
cw, ch = counter.size
cat_h = int(ch * 0.42)
cat = img.resize((int(img.width * cat_h / img.height), cat_h), Image.LANCZOS)
cx = int(cw * 0.285)                 # 茶壺右邊、電話左邊
bottom = int(ch * 0.705)             # 枱面線
px = cx - cat.width // 2
py = bottom - cat.height
prev = counter.copy()
prev.alpha_composite(cat, (px, py))
prev.convert("RGB").save("/tmp/cat_counter_preview.png")
print("preview", prev.size, "cat rect", px, py, cat.size)
