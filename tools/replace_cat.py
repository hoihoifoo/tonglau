"""將新貓 PNG（已透明底）trim 之後放入 theme/cat_taro.png，print 尺寸同比例。"""
from PIL import Image
import numpy as np, os
SRC = "/Users/hoihoi/.hermes/cache/documents/native-inputs/110d7b3f4928496eb0d9891287db798ccd7ae6b3c993270c7e01667b1fadea58/img_bdbfbcc0c540.png"
OUT = os.path.expanduser("~/Projects/TongLau/Assets/Resources/theme/cat_taro.png")
im = Image.open(SRC).convert("RGBA")
print("src", im.size, im.mode)
a = np.array(im)[:, :, 3]
ys, xs = np.where(a > 12)
box = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
print("alpha bbox", box)
im2 = im.crop(box)
im2.save(OUT)
print("out", im2.size, "ratio", round(im2.width / im2.height, 4), "(old 988x1215 = 0.8132)")
