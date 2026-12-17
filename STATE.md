# 唐樓管理員（TongLauKeeper）— 現狀快照

> 新 session 開頭：讀 `~/Projects/GAMES.md` → 讀呢個檔 → `skill_view("casual-game-core")`。

## 線上版本
- 未上線（骨架階段 **v0.3.0**：UI 版面跟參考圖 + 用戶提供按鈕／工具美術）
- 目標：GitHub Pages + itch.io，只出 **WebGL**

## 遊戲是什麼
- 類型：單畫面推理恐怖（辨認異常 + 規則推理），7 晚，每晚 5–8 分鐘
- 一句：你係油麻地舊唐樓「忠安樓」嘅夜更看更，有人撳門鐘，你要決定：佢真係住喺度？
- 背景：1970s 忠安樓、7 層、每層 A/B、前看更「忠伯」失蹤，留低登記簿同手寫《看更守則》
- 貓太郎：大廈貓，提示系統（豎毛＝80% 異常；撒嬌＝可能係真住客；第 4 晚先解鎖）
- 完整規格書：`docs/唐樓管理員_遊戲規格書.md`（由用戶提供，v0.2；**唯一權威**）

## 技術取向（已定）
- 沿用 casual-core 底板 + Unity 6（6000.3.30f1），只用一個 Scene + 程式砌 UI
- 邏輯放 `Assets/Core`（零引擎依賴，可 headless 測）；Solver／資料格式跟 CatTaro 做法
- 數據：`Assets/Resources/` JSON（住客、異常、夜晚劇本、守則）＋ Remote Config 可改
- 每晚**固定劇本**（唔好全隨機），之後加「無盡模式」才隨機

## 現有檔案（phase 0 骨架）
- `Assets/Scripts/TongLauApp.cs`：Canvas（1080×1920 Expand）、標題畫面、**夜更畫面已跟用戶 UI 參考圖排版**：
  - 頂欄 h84：第 N 晚（左）／時鐘（中）／3 個紅色安全度圓盾（x700,750,800）／時間條 180×26 @x868（fill `_timeFill`）
  - 場景區 y84–1100（bg 讀 `Resources/theme/bg_gate`，冇就用深色底）；訪客立繪位 (430,180,430,800) 讀 `theme/visitor_test`
  - 對白框 y960 h120（圓角、半透明、42 號粗體）
  - 工具列：4 格 222×222、gap 22、x0 63、y 1120；圖讀 `theme/tool_{book,rules,torch,intercom}`，冇就顯示文字
  - 大掣：開閘 (40,1400,492×250) 深綠、唔開 (548,1400,492×250) 深紅，字 96 粗體；圓角用 `StyleKit.Round(40)`
  - 撳大掣 → toast + 時間條每次 +15px（12 個訪客填滿）
- `Assets/Scripts/`：從 CatTaro 抄嘅通用件 `UIKit.cs`、`Tween.cs`、`Loc.cs`、`AudioDirector.cs`、`StyleKit.cs`
- `Assets/Editor/ProjectSetup.cs`：`Setup()`（建場景）＋ `BuildWebGL()`
- `Assets/WebGLTemplates/TongLau/`：載入畫面模板（**仲係 CatTaro 嘅 splash.jpg／paw.png，要換**）
- 未建：`Assets/Core/`、存檔（CatTaro 嘅 `FileSaveStore` 依賴 CasualCore，暫時冇抄）

## 下一步（MVP：第 1–3 晚）
1. `Assets/Core` 資料模型：Resident / Anomaly / NightScript / RuleSet / NightState（安全度 3、信任 100）
2. 第 1 晚劇本 6 個訪客、2 個異常；開閘／唔開 → 夜晚結算（報紙）
3. 登記簿、守則兩個面板；第 2 晚手電筒；第 3 晚對講機
4. 美術：背景（閘口／看更枱／樓梯 × 晴／雨／燈閃）、18 住客立繪（AI 生成，見 skill `references/local-image-gen.md`）
5. 音效：門鐘、鐵閘、對講機雜音、雨聲、貓叫

## 已明確嘅界線
- 美術唔用真人照片生成寫實人像（AI 生圖只用虛構角色）
- 全繁體中文（廣東話對白）先，之後加英文

## 重開指引
```bash
cd ~/Projects/TongLau
U=/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app/Contents/MacOS/Unity
$U -batchmode -quit -projectPath . -executeMethod ProjectSetup.Setup
$U -batchmode -quit -projectPath . -executeMethod ProjectSetup.BuildWebGL -buildTarget WebGL -logFile /tmp/tl_webgl.log
grep -E "WEBGL_RESULT|error CS" /tmp/tl_webgl.log
```
- 改完大嘢：更新呢個檔 → `git add -A && git commit && git tag tonglau-v<ver>`
