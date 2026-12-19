# 唐樓管理員（TongLauKeeper）— 現狀快照

> 新 session 開頭：讀 `~/Projects/GAMES.md` → 讀呢個檔 → `skill_view("casual-game-core")`。

## 線上版本
- 未上線（**v0.19.0**：第 1–3 晚都可玩；落雨 overlay、手電筒（5 次）、對講機（3 次）、夜更報告→下一晚）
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
  - 頂欄 h100：第 N 晚（左）／時鐘（中）／3 個紅色安全度圓盾（x700,750,800）／時間條 180×26 @x868（fill `_timeFill`）
  - 場景 y100–1310（`RectMask2D`）：`bg_gate`（1080×1440，`SceneImgCrop=0`）→ 訪客 `visitor_test` (400,240,420×1000) → `gate.png`（同尺寸蓋面）→ `counter.png` 枱面 y1110 h200
  - 枱面以下 y1310–1920：`counter` 壓暗做底
  - 對白框 (40,960,1000×110) 半透明圓角
  - 工具列：4 格 245×245、gap 20、x0 20、y 1340；圖讀 `theme/tool_*`
  - 大掣：開閘 (30,1620,480×250)、唔開 (540,1620,480×250)，直接讀 `btn_open` / `btn_deny`
  - 撳大掣 → toast（貼底）+ 時間條每次 +15px（12 個訪客填滿）
  - **高度自適應（v0.5）**：`MeasureHeight()` 用 `Screen.height/Screen.width × 1080` 計 `_H`（≥1920）；
    `_btnY = _H−50−BtnH`、`_toolY = _btnY−20−ToolH`、`_counterY = _toolY−30−CounterH`，
    `_sceneH = _panelY − SceneY`；背景圖 cover（3:4 圖，唔夠高就 1080 闊上下裁）。
    截圖測高機：`TL_H=2340 Unity … -executeMethod Shot.Run` → `/tmp/tonglau_night_tall.png`
  - 標題畫面內容垂直置中：`dy = (_H − 1920) × 0.5`
  - **枱面物件（v0.6）**：`Prop(res, x, bottomY, w)`（高度跟原圖比例，bottomY 貼枱面，x 相對 `_counterY`）：
    `prop_thermos` x−20 w104、`prop_phone` x232 w250、`prop_clipboard` x786 w380
  - 對白框改為 (210, `_counterY−250`, 830×110)，唔會遮住枱面物件
  - 標題畫面用 `bg_gate` 壓暗做底（v0.4 加）
- `Assets/Scripts/`：從 CatTaro 抄嘅通用件 `UIKit.cs`、`Tween.cs`、`Loc.cs`、`AudioDirector.cs`、`StyleKit.cs`
- `Assets/Editor/ProjectSetup.cs`：`Setup()`（建場景）＋ `BuildWebGL()`
- `Assets/WebGLTemplates/TongLau/`：載入畫面模板（**仲係 CatTaro 嘅 splash.jpg／paw.png，要換**）
- 未建：`Assets/Core/`、存檔（CatTaro 嘅 `FileSaveStore` 依賴 CasualCore，暫時冇抄）

## 已做（第 1 晚）
- `Assets/Core/NightLogic.cs`（namespace `TongLau.Core`）：`ResidentRow`／`VisitorRow`／`NightData`／`NightState`
  （`Safety=3`、`Trust=100`、`Decide(open)`：放異常 −1 安全；拒正常 −15 信任；`Report` 逐句）
- `Assets/Resources/night1.json`：6 訪客（4 正常 + B02 講錯名 + B01 講錯單位）、4 條守則、9 行住客
- App：`StartNight()`／`RefreshNight()`／`OpenPanel(0|1)`／`ShowReport()`／`BackToTitle()`；
  工具列：登記簿／守則可開（面板，撳任意位收）、手電筒／對講機灰掉（第 2／3 晚先有）
- 驗證：`NightCheck.Run` → `NIGHTCHECK=OK`（correct (3,100) / allOpen (1,100) / allDeny (3,40)）
  截圖 `/tmp/tonglau_n1.png`、`_panel_book.png`、`_panel_rules.png`、`_report.png`

## 面板執靚（v0.13，跟 `~/Projects/TongLau/docs` 冇，mockup 在用戶 zip `唐樓管理員_UI執靚`：panels.css / panels.js）
- `Assets/Scripts/PanelUi.cs`：`BuildRegister()`、`BuildReport()`（紙張 `#e9dcbc`、明體標題 `Fonts/serif_bold.otf`、
  紅色印章旋轉 8°、單位方格、特徵 chips、時間 pill、時間軸、安全度圓點、信任條、三格統計、兩掣）
- 字型：`tools/gen_font_subset.py` 現在同時出 `cjk_round.ttf`＋`serif_bold.otf`（Noto Serif TC Bold，OFL）
- Core：`NightState.Events`（`ReportEvent{time,type,who,text,why}`，type = ok/block/wrong-in/wrong-out）；
  `VisitorRow` 加 `why`、`okText`、`wrongText`（舊 `result` 已移除）
- 守則面板暫時仍然係簡單版（mockup 冇包守則）

## 下一步（MVP：第 1–3 晚）
1. ~~Core 資料模型~~ ✅ 2. ~~第 1 晚劇本＋夜更報告~~ ✅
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
- **加咗新嘅中文 UI 字串之後一定要重跑**：`python3 tools/gen_font_subset.py`
  （由全部 `.cs` + `docs/*.md` 抽字；用 jf open 粉圓 v2.0 重新 subset → `Assets/Resources/Fonts/cjk_round.ttf`。
  唔跑嘅話新字會變空白／豆腐。現時 821 字 / 295KB）
- 改完大嘢：更新呢個檔 → `git add -A && git commit && git tag tonglau-v<ver>`


## 介面現況（v0.17）
- 開始畫面：`BuildTitle()` — 招聘街招（誠聘/唐樓管理員/表格/撕紙邊/膠紙/急聘印），背景 `theme/title_bg.png`，綠掣「應徵上班」
- 面板：`Assets/Scripts/PanelUi.cs`（登記簿／夜更報告／看更守則；先砌內容 → `PaperBehind()` 補紙；`BuildX()` 回傳內容總高）
- 捲動：`TongLauApp` 自製拖捲（`_vp`／`_scrollContent`／`SetScroll`），✕ 用兩條斜線畫（唔靠字型）
- 字型：`tools/gen_font_subset.py` 出三個檔 — `cjk_round.ttf`（圓體）、`serif_bold.otf`（明體標題）、`kai.ttf`（楷體守則）
- mockup 來源：用戶 zip `唐樓管理員_UI執靚`（panels.css/js、title.html/css、title_bg.png）


## 第 2–3 晚（v0.18）
- `Assets/Resources/night2.json`：8 訪客、3 異常（C03 落雨乾爽、C01 冇影、另 4 正常）、6 條守則、`isRaining=true`、`ruleNewFrom=5`
- `Assets/Resources/night3.json`：9 訪客、4 異常（B04 冇口頭禪、D03 兩個梁太、D01 3:33am、C04 瞳孔直線）、8 條守則、`ruleNewFrom=7`
- `NightState`：`TorchUses=5`／`IntercomUses=3`、`TorchUnlocked`(night≥2)、`IntercomUnlocked`(night≥3)
- `VisitorRow` 加 `shadow`／`wet`／`intercom`（全部 JSON 要寫齊，否則 bool 預設 false）
- App：`StartNight(n)`、報告「下一晚」→ 下一晚檔（冇檔就 toast）、工具灰掉條件＝未解鎖或冇次數
- 手電筒／對講機面板用 `PanelUi.BuildSimple(...)`（紙張＋✕＋可捲）
- 落雨：`_rainRoot`（場景內、鐵閘之上）110 條斜雨線＋tint，`isRaining` 控制
- `NightCheck` 加驗 night2/3 全對 → (3,100)，並出 `_n2` / `_torch` / `_intercom` 截圖


## 場景背景（v0.18.5）
- 每晩背景由 `StartNight(n)` 揀：1 = `theme/bg_gate.png`（乾）、2 = `theme/bg_rain.png`（落雨）、3 = `theme/bg_fog.png`（霧）；之後嘅晚預設乾版
- 落雨夜唔再加 overlay 雨線（背景圖本身有雨），`isRaining` 只用嚟計手電筒「身上乾爽」同守則 6
- `night2.json` 用落雨圖、`night3.json` 用霧圖；三張都係 960×1280
- 角色名正確寫法：**忠伯**（唔係忠白）


## 1–3 晚完整化（v0.19.0）
- 結局卡：`PanelUi.BuildEnding(...)`＋`TongLauApp.ShowEnding(1=失守,2=天光完)`；報告撳「下一晚」時安全度 0 → 失守卡（再守一晚=重打該晚）、冇下一晚檔 → 天光完（再玩一次）
- `_endingMode` 控制報告兩粒掣（0=夜更報告、1=失守、2=完）
- 登記簿補齊 16 單位／18 住客（3A 何婆婆+何先生、3B 林小姐、4A 周氏三兄妹、5A 吳先生、6A 馮生、7A 曾生、7B 已封）
- 守則 1 改成「只可以畀住客登記簿上嘅住客入嚟…」（原本寫「今晚訪客通知」但冇呢個紙）
- 第 1 晚加兩個訪客測守則 3/4：1:15am 4A 周小妹妹、2:10am 3A 何婆婆（依家 8 個訪客、4 個異常）
- `NightCheck` 期望更新：visitors 8 / events 8 / allOpen safety 0；再加失守／天光截圖


## GitHub（v0.19.2）
- 新 repo（同 cattaro 分開）：`hoihoifoo/tonglau`，main = 原始碼（Library/Builds 已 gitignore）
- 網頁版：`http://192.168.0.123:8091/`（本機）；GitHub Pages：`https://hoihoifoo.github.io/tonglau/`（gh-pages branch，Build/vX.Y.Z/ 版本化資料夾）
- 發佈：`tools/publish_github.sh 0.19.2`（注意唔好加 v，script 自己會加；加咗會變 vv0.19.0）
- build 指令要加 `TL_VERSION=0.19.2`；`ProjectSetup.BuildWebGL()` 會設定 productName「唐樓管理員」＋ bundleVersion（標題同版本字跟住變）


## 字型子集陷阱（v0.19.3 修）
- `tools/gen_font_subset.py` 原本對成個 .cs 檔做 `re.findall(r'"([^"]*[一-鿿][^"]*)"')`，引號／註解會打亂配對，漏字（「離」就係咁唔見，變成「已職」）
- 已改成**逐行**掃描；改完 835 字（之前 929 有雜字），並有驗證 script：JSON 全部字串＋C# 逐行字串內嘅 CJK 字都要喺 `/tmp/tl_chars.txt` 內
- 見到 UI 有字消失，第一時間查 `Assets/Resources/Fonts/*.ttf|otf` 有冇該字（fontTools cmap）


## 訪客立繪（v0.20.0）
- 素材：用戶 zip `唐樓管理員_訪客立繪`（12 張 906×1735 RGBA，透明底）→ `Assets/Resources/visitors/`
  檔名：chen_tai, li_bai, huang_shinai, aken, liang_tai, lin_xiaojie, chen_sheng, zheng_xiaojie, feng_sheng, he_popo, zhou_xiaomei, zhongbo
- `VisitorRow.art`（Core）＋三晚 JSON 每個訪客都有；名字對應：陳美玲→chen_tai
- `TongLauApp._visImg`（鐵閘後面 Image，preserveAspect，`vh=1015*vk`、`vw=vh*906/1735`、top 222*vk、置中），顏色乘 0.74/0.78/0.84 融入夜景；Done 時 enabled=false
- 開場：`BuildIntro()`（`_introOverlay`）— 忠伯立繪＋3 句楷體對白＋「撳一下 · 開始第 1 晚」；撳「應徵上班」→ 出 intro，一撳 → `ShowNight()`
- 打包後 size 34057266（比之前大 3.4MB）


## 對白語音（v0.21.0）
- `tools/gen_voice.py`：macOS `say -v Sinji -r <rate>` → aiff → ffmpeg `asetrate=22050*pitch,aresample=44100,atempo=1/pitch` → 64k mono mp3 去 `Assets/Resources/Audio/`
- 命名：`n{night}_{index}.mp3`（跟 night JSON 訪客次序）＋ `intro_1..3.mp3`；共 28 條（~790KB）
- 角色 pitch/rate 表 `VOICE`（李伯 .80/150、馮生 .78/150、忠伯 .76/145、何婆婆 .86/145、周小妹妹 1.22/190 …）
- Unity：`TongLauApp._voice`（AudioSource，Start 時 add）；`PlayVoice("n{n}_{index}")` 喺 `RefreshNight()`；報告／返回標題／Done 時 `StopVoice()`；開場 3 句一下一下播（`_introTaps`）
- 未做：靜音掣、音量設定；WebGL 首次要用戶互動先出聲


## 阿 Ken 用你錄音（v0.21.1）
- 用戶提供 `audio_f82ce12fdf07.mp3`（3.4s，「我係 2B 阿 Ken，今晚早咗一點」）→ 轉 mono 44.1k 64k → 覆蓋 `n1_0.mp3`、`n2_3.mp3`、`n3_1.mp3`
- 三晚 阿 Ken 對白統一改做「我係 2B 阿 Ken，今晚早咗一點。」（同聲帶一致；亦解釋點解佢 3–4am 返但提早返）
- `tools/gen_voice.py` 加 `HAND_MADE` 集（阿 Ken），唔會覆蓋手動錄音
- 有 ASR 環境：`~/AI/whisper-venv`（faster-whisper small，CPU）；要先用 ffmpeg 轉 16k wav 再傳 numpy array（av 版本唔相容）


## 忠伯錄音（v0.21.2）
- 用戶錄音：`audio_8baa6edf1194.mp3`（5.6s，「你係新嚟嘅看更？我係忠伯，以前守呢度」）→ `intro_12.mp3`；`audio_42998c09564e.mp3`（2.6s，「記住，唔好開錯門」）→ `intro_3.mp3`；刪咗 intro_1/intro_2
- 開場改成兩步：第一步 l1+l2 一齊出（配 intro_12），撳一下 → 出第三句紅字（配 intro_3），再撳 → 第 1 晚
- `gen_voice.py`：`HAND_MADE = {"阿 Ken", "忠伯"}`，`INTRO = []`（忠伯唔再由 say 生成）


## GitHub 連唔到（2026-12-19，環境）
- 症狀：`git push` / `curl https://github.com` 出 `SSL_ERROR_SYSCALL`、code 000；`api.github.com`、`*.github.io` 正常；DNS 解到 `140.82.112.4`（被封）
- 解法（唔改系統設定）：`~/.hermes/cache/scratch/ghproxy.py` = 本地 CONNECT proxy（127.0.0.1:8899），將 `github.com` 轉去可用 IP `140.82.121.3`
  - 起 proxy：`cd ~/.hermes/cache/scratch && nohup python3 ghproxy.py >/tmp/ghproxy.log 2>&1 &`
  - 用：`https_proxy=http://127.0.0.1:8899 git push origin main`、`https_proxy=http://127.0.0.1:8899 tools/publish_github.sh 0.21.2`
  - 試 IP：`curl -s -o /dev/null -w "%{http_code}" --resolve github.com:443:<ip> "https://github.com/<u>/<r>.git/info/refs?service=git-receive-pack"`（401 = 可用，000/503 = 唔得）
- 試過想加 SSH key 但 `gh` token 冇 `admin:public_key` scope，冇加到


## WebGL 音訊第一次冇聲（v0.21.3 修）
- 症狀：忠伯第一段（intro_12）有時唔響，之後又正常
- 原因：Unity WebGL 音訊 clip 嘅解碼係 async；`Resources.Load<AudioClip>` 返嚟時 `loadState == Loading`，即刻 `Play()` 會靜靜咁冇聲
- 修法：`Start()` 用 `Resources.LoadAll<AudioClip>("Audio")` 逐個 `LoadAudioData()` 預載；`PlayVoice()` 如果 clip 未 Loaded 就 `StartCoroutine(PlayWhenReady(clip, token))` 等佢解碼完，用 `_voiceToken` 防止舊請求遲到蓋新聲；`StopVoice()` 會 `_voiceToken++`


## 忠伯三句獨立錄音（v0.21.4）
- 用戶再錄三段：`audio_67039a4629cd`（「你係新嚟嘅看更？」）→ intro_1、`audio_4f79543ba9b4`（「我係忠伯，以前守呢度」）→ intro_2、`audio_c9954c1dbe5c`（「記住，唔好開錯門」）→ intro_3；刪咗 intro_12
- 開場回復三步：撳一下出一句、播一句；`_introLines` = [l1,l2,l3]


## 第一句冇聲（v0.21.5，再修）
- 之前只預載＋等解碼，但 iOS/Chrome 嘅 AudioContext 要喺手勢入面 resume（異步），第一次 Play 會被吞
- 三招：① `Audio/unlock.mp3`（0.15s 靜音）喺標題撳掣時同步播，解鎖 WebAudio；② 忠伯第一句延遲 0.3s 播（`PlayAfter`），避開 resume 未完成；③ `PlayWhenReady` 播完 0.35s 檢查 `_voice.isPlaying`，冇聲就重播，最多 3 次（token 防串聲）
- 註：headless Chrome/browser-harness 撳唔到 Unity canvas（click / CDP mouse 都唔觸發），所以呢部分只能靠 iPhone 實測

- ✅ 2026-12-19 用戶 iPhone 實測：v0.21.5 三句忠伯都聽到（unlock clip + 0.3s 延遲 + isPlaying 重試係有效組合）


## 靜音掣＋真人錄音流程（v0.22.0）
- 靜音掣：夜更畫面右上（TopH 下面）圓形「聲」→ 撳變「靜」＋紅斜線；用 `AudioListener.volume`（0/1），存 `PlayerPrefs "tl_muted"`；`ApplyMute()` 同步 UI；只喺夜更畫面（標題／開場未有）
- 真人錄音：`python3 tools/add_voice.py <file> <clip> [--line "..."] [--night N]` → 轉 64k mono mp3、寫入 `tools/manual_voice.json`；`gen_voice.py --force` 會跳過 manual 名（同 HAND_MADE 角色）
- clip 名：`n{晚}_{次序}`（次序 0-based，跟 night{n}.json visitors）、`intro_1..3`
- 角色 → clip：李伯 n1_1,n2_1,n3_0｜黃師奶 n1_2,n2_2,n3_2｜梁太 n1_3,n2_5,n3_3,n3_5｜周小妹妹 n1_4｜陳美玲 n1_5｜何婆婆 n1_6｜鄭小姐 n1_7,n3_7｜陳太 n2_0,n3_4｜陳生 n2_4,n2_7｜林小姐 n2_6,n3_8｜馮生 n3_6｜阿 Ken n1_0,n2_3,n3_1（已錄）｜忠伯 intro_1..3（已錄）


## 貓太郎坐枱（v0.22.1）
- `art/cat_taro_design.jpg`（1221×1280 白底）→ `tools/make_cat.py` 由邊界 flood fill 去白底、trim → `Assets/Resources/theme/cat_taro.png`(988×1215, 透明)
- App：counter 加子物件 `CounterCat`，座標用 counter.png 1280 闊做基準：x=238, y=213, w=253, h=312（× DesignW/1280）；color (0.95,0.93,0.88)
- 位置：暖水壺同電話之間，坐喺枱面線（y≈0.705 高）
- ⚠️ `theme/btn_open.png` 圖片上嘅字係「開聞」（應為「開閘」）— 等用戶決定改唔改


## 對白稿 v0.1 上線（v0.23.0）
- 來源：用戶 md `docs/dialogue.md`（唐樓管理員 對白稿 第 1-3 晚）
- `tools/parse_script.py`：parse md → `Assets/Resources/night1-3.json`（訪客、時間、line/urge/onOpen/onDeny/torch/intercom/reportOk/reportBad、忠伯 story＋storyLines＋choiceA/B/replyA/B）
  - 名/單位自動拆（`4B 黃師奶`、`自稱「2A 陳太」`）；雙胞胎阿 Ken（3:05/3:15）由 group meta 補 anomaly；真住客 anomaly 一定要清空（否則 Decide 當異常）
  - 報告句中的「4B 黃師奶」用 NBSP 免斷行（字型要加 U+00A0）
  - 每晩登記簿分晚加人：n1 冇 3A/3B/4A/6A/7A；n2 加 3B/6A；n3 全齊
- Core：VisitorRow 加 urge/onOpen/onDeny/torch/reportOk/reportBad/story/storyLines/choice*；Decide 用 reportOk/reportBad；另有 `SkipStory()`
- App：決定後播反應句 1.4s（`DecideWithReaction`）；8 秒冇決定出【催】；忠伯劇情逐句撳（`_storyIdx`，暫時自動行完、未做 A/B 選擇）
- 對白框放大到 238 高、字 34；訪客標籤移到右邊（避開貓）
- 語音：重新生成 23 條（阿 Ken 舊錄音唔再對應新稿，已轉返 say；`manual_voice.json` 剩 intro_1..3）
- 未做：每晩開場紙條、忠伯 A/B 選項、報告「選錯」句要等真實判錯先見到


## 貓太郎姿勢（v0.24.1）
- 13 張 pose：`art/cat_taro/`（原圖）→ `Assets/Resources/theme/catposes/c01..c13.png`（縮到 max 700px，CompressedHQ 匯入，包 38→47MB）
- `TongLauApp.CatPose(n, hold)`：`_catImg`（CounterCat 子物件）、`_catHold` 防待機姿勢蓋過
- 觸發：夜晚開場 05 揮手 1.7s；每個訪客 `CatIdleCycle {1,2,12,1,2,1,12,2,1,2}` 按 index 循環；忠伯劇情 02 側面；等 8 秒出 12 思考；決定後 錯→11 沮喪／啱→04 拍掌 1.5s；夜更報告 全對→09、有錯→11；結局 失守→11、天光→09
- 未做：對白泡泡（doc 對白係貓太郎商店內容，唔啱唐樓）、`idle`/`shop` 等其他觸發


## 真人錄音（tools/manual_voice.json）
- 最新：n1_1 = 第 1 晚 陳太（異常 B02，講錯名）
- 全部手錄：intro_1, intro_2, intro_3, n1_1


## 催句聲（v0.26）
- 8 秒未決定出催時播 `n{晚}_{次序}u.mp3`；`gen_voice.py` 會生成全部催句（全部有聲）
- 手錄：intro_1, intro_2, intro_3, n1_0, n1_0u


## 錄音交收約定（用戶）
- 用戶每次 send **4 條聲，次序固定：撳鐘 → 催 → 開閘 → 唔開**
- 對應 clip：`n{晚}_{次序}`、`…u`、`…o`、`…d`（入 `Assets/Resources/Audio/`，記入 `tools/manual_voice.json`）
- 用戶會講明邊位角色／邊晚；冇講就用 whisper 轉錄對稿確認，唔好亂入
- 入完：build WebGL、tag `tonglau-vX.Y.Z`、`tools/publish_github.sh`
