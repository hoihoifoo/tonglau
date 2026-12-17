#!/bin/bash
# 一鍵部署到 GitHub Pages（top-level 網域，存檔正常）
# 用法：tools/publish_github.sh [版本號]
#
# 重點：Build/ 放喺 Build/<版本>/ 之下，index.html 亦改寫指去新資料夾。
# 原因：GitHub Pages 對同名檔案有 HTTP cache（約 10 分鐘），Unity loader 唔會為
# Build/*.unityweb 加版本 —— 出新版時瀏覽器會用舊 cache 嘅 wasm/data 配新 index.html，
# 結果「載入中斷」。版本化資料夾可以強制 cache bust。
set -euo pipefail
cd "$(dirname "$0")/.."

VER="${1:-$(date +%Y%m%d-%H%M)}"
REPO="hoihoifoo/cattaro"
URL="https://hoihoifoo.github.io/cattaro/"
STAGE="/tmp/cattaro-gh-pages"
GH="$HOME/bin/gh"
SLUG="v$(printf '%s' "$VER" | tr -c 'a-zA-Z0-9.' '-' | sed 's/-*$//')"

if [ ! -x "$GH" ]; then
  echo "搵唔到 gh（$GH）"; exit 1
fi

echo "▶ 打包 Builds/web → ${STAGE}（資源資料夾 ${SLUG}）"
rm -rf "$STAGE"
mkdir -p "$STAGE"
cp -R Builds/web/. "$STAGE"/
touch "$STAGE/.nojekyll"

# 資源搬入版本化資料夾
mkdir -p "$STAGE/Build/$SLUG"
mv "$STAGE"/Build/web.* "$STAGE/Build/$SLUG"/ 2>/dev/null || true

# index.html 改寫路徑（loader / data / framework / wasm）
python3 - "$STAGE/index.html" "$SLUG" <<'PY'
import sys
path, slug = sys.argv[1], sys.argv[2]
s = open(path, encoding='utf-8').read()
s = s.replace('Build/web.', f'Build/{slug}/web.')
open(path, 'w', encoding='utf-8').write(s)
print('  index.html →', f'Build/{slug}/web.*')
PY

cd "$STAGE"
git init -q -b gh-pages
git add -A
git -c user.name="hoihoifoo" -c user.email="hoihoifoo@users.noreply.github.com" commit -qm "Cat Taro Sort $VER"
git remote add origin "https://github.com/$REPO.git" 2>/dev/null || git remote set-url origin "https://github.com/$REPO.git"
git push -q -f origin gh-pages

echo "✓ 已推送 $VER"
echo "  等 GitHub Pages 重建（約 30–60 秒）後開：$URL"
echo "  iPhone 要強制 refresh（長按 reload）才見到新版"
