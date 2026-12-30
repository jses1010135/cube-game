# 方塊節奏遊戲　系統實作計劃

| 項目 | 內容 |
|------|------|
| 文件類型 | 系統實作計劃（工作單） |
| 版本 | 1.0 |
| 日期 | 2026-10-06 |
| 依據 | [系統規格書](../spec/方塊節奏遊戲-系統規格書.md)、[需求規格書](../spec/方塊節奏遊戲-需求規格書.md)、[網頁 demo](../page/main/index.html) |
| 狀態記載處 | [progress.md](./progress.md)，由 `progress.py` 依 tasks.json 與測試結果產生 |

本目錄是實作工作單。規格已寫死的數字以系統規格書第 5 章為準。規格沒有寫死、但實作必須二選一的地方，以 [00-決策紀錄.md](./00-決策紀錄.md) 為準。決策只補空白，不改平衡數字。

## 兩條路徑

| 用途 | 路徑 |
|------|------|
| 規格、版面、本計劃 | `/Users/jason_chon/Library/CloudStorage/OneDrive-Personal/code/cube game/docs` |
| Unity 專案（場景、腳本、預製物、測試、建置設定） | `/Users/jason_chon/cube game` |

系統規格書第 9 章的 `cube game/Assets/...` 對應上面的 Unity 專案根，不複製進文件倉。`Library/`、`Logs/`、`UserSettings/` 留在本機，沿用專案內現有 `.gitignore`。

## 現況（2026-12-29）

編輯器是 Unity **6000.7.1f1**（DEC-69），套件為 URP 17.7.0、uGUI 2.7.0、Test Framework 1.9.0。場景 `Assets/Scenes/Main.unity`、腳本與三個預製物都已完成，遊戲可以遊玩。`activeInputHandler` 為 0，使用舊版 Input Manager。六個品質等級的 `vSyncCount` 都是 1，只允許左右橫向。網頁、macOS、Windows 已用這個版本重建。任務完成度看 [progress.md](./progress.md)。

沿用這個專案與編輯器版本，不另開專案，不加 Input System 套件。

## 閱讀順序

1. [00-決策紀錄.md](./00-決策紀錄.md)：規格空白的定案，以及速度、距離的定點算法。
2. [03-模擬與規則.md](./03-模擬與規則.md)：一個模擬步的函式契約與呼叫順序。
3. [04-介面版面對照.md](./04-介面版面對照.md)：版面 canvas 的 960×540 座標換算成 Unity。
4. [01-追蹤矩陣.md](./01-追蹤矩陣.md)：需求、元件、任務、驗收怎麼對上。
5. [02-工作分解.md](./02-工作分解.md)：依相依順序施工。
6. [05-驗收案例.md](./05-驗收案例.md)：每一條自動化與手動案例的期望。

## 編號

| 前綴 | 意義 | 出處 |
|------|------|------|
| FR、NFR | 需求 | 需求規格書 |
| SG | 系統目標 | 系統規格書 §1.2 |
| INV | 不變式 | 系統規格書 §4.1 |
| C | 元件 | 系統規格書 §8 |
| DEC | 實作決策 | 本目錄 00 |
| T-P | 任務 | 本目錄 02 |
| AT-A | Edit Mode 自動化驗收 | 本目錄 05 |
| AT-M | 手動驗收 | 本目錄 05 |
| LAY | 版面幾何約束 | 本目錄 04 |
| X | 規格檔名以外、本計劃允許的型別 | 本目錄 00 |

## 怎麼追蹤

狀態不手寫，由腳本算出：

```text
tasks.json（任務、相依、案例、產出檔、手動結果）
  + test-results/EditMode.xml（Unity Test Runner 匯出）
  + 產出檔是否存在
  → python3 docs/implement/progress.py
  → progress.md（圓餅圖、各階段進度、相依圖、任務表）
```

| 狀態 | 成立條件（由上往下，第一個成立的就是） |
|------|------|
| 阻擋 | 任務的 `blocked` 有值 |
| 失敗 | 任一 AT-A 測試失敗，或任一 AT-M 最後一筆是 `fail` |
| 缺產出 | `outputs` 裡有檔案不存在 |
| 待跑測試 | 沒有結果檔，或結果檔裡找不到任務的某條 AT-A |
| 待手動驗收 | 有 AT-M 還沒有 `pass` 或 `na` |
| 完成 | 以上都不成立 |

測試方法名以案例編號開頭（`AT_A50_…`、`AT_A74_to_A77_…`），腳本用名稱對到 05 的案例。

每次改動後：

1. 在 Unity Test Runner 跑 Edit Mode 全部，匯出結果到 `docs/implement/test-results/EditMode.xml`；或用批次模式：`Unity -batchmode -projectPath "/Users/jason_chon/cube game" -runTests -testPlatform EditMode -testResults docs/implement/test-results/EditMode.xml`。
2. 手動驗收的結果寫進 tasks.json 該任務的 `manualResults`（`pass`、`fail`、`na`）。
3. 跑 `python3 docs/implement/progress.py`。tasks.json 有引用錯誤（相依或案例不存在）時會列出並以結束碼 1 結束。
4. 新的工作先在 tasks.json 開任務，再寫 [02-工作分解.md](./02-工作分解.md) 的施工說明。

tasks.json 的格式由 [tasks.schema.json](./tasks.schema.json) 定義，VS Code 會依檔頭的 `$schema` 即時檢查。

## 目錄

| 檔案 | 內容 |
|------|------|
| [00-決策紀錄.md](./00-決策紀錄.md) | 規格未寫死的定案、定點時間、組件邊界 |
| [01-追蹤矩陣.md](./01-追蹤矩陣.md) | FR／NFR／INV／版面畫面 → 任務 → 驗收 |
| [02-工作分解.md](./02-工作分解.md) | 每個任務的做法與完成條件 |
| [tasks.json](./tasks.json) | 任務、相依、案例、產出檔、手動結果（[tasks.schema.json](./tasks.schema.json)） |
| [progress.md](./progress.md) | 自動產生的進度（`progress.py`） |
| [03-模擬與規則.md](./03-模擬與規則.md) | 型別、函式、模擬步、碰撞、BOSS |
| [04-介面版面對照.md](./04-介面版面對照.md) | canvas 五個畫面的座標、錨點、字級 |
| [05-驗收案例.md](./05-驗收案例.md) | AT-A、AT-M 的步驟與期望 |
| [06-設定資料.schema.json](./06-設定資料.schema.json) | `GameBalance`、`PlayfieldLayout` 的 JSON Schema（DEC-62，只當文件） |

## 在編輯器裡接手

程式已寫進 `/Users/jason_chon/cube game/Assets`。接下來在 Unity 6000.7.1f1 裡做三件事：

1. 用 Unity Hub 打開專案。第一次載入、`Assets/Scenes/Main.unity` 還不存在時，`ProjectBuilder` 會自動產生貼圖、`PlayfieldLayout.asset`、三個預製物、`Main.unity`，並套用 Player Settings（DEC-41）。沒有自動執行時，用選單 `Cube Rhythm/Build Project`；只缺場景時用 `Cube Rhythm/Rebuild Main Scene Only`。
2. Window → General → Test Runner → Edit Mode → Run All。結果存到 `docs/implement/test-results/EditMode.xml`，再跑 `python3 docs/implement/progress.py`；編輯器版本寫進 tasks.json 裡 T-P7-01 的 `log`。
3. 打開 `Main.unity` 按 Play，依 [05-驗收案例.md](./05-驗收案例.md) 第 10 節做 AT-M01 到 AT-M12，填進 T-P7-02；切換四個 Build Target 填 T-P7-03。

批次模式備註：`Unity -batchmode -executeMethod CubeRhythm.EditorTools.ProjectBuilder.BuildAll` 與 `-runTests -testPlatform EditMode` 都可用，但本機目前主機名稱（`hostname` 回報 `Mac`）與 Personal 授權綁定的主機名稱不同，批次啟動會以代碼 198 退出。互動式編輯器經 Hub 登入後不受影響。

## 變更紀錄

| 版本 | 日期 | 說明 |
|------|------|------|
| 1.0 | 2026-10-06 | 依系統規格書與介面版面建立工作單。程式尚未開始。 |
| 1.1 | 2026-10-06 | 規則層、介面層、Editor 建置器、73 個 Edit Mode 案例寫入 Unity 專案。修訂 DEC-07（穿過後反轉）、DEC-24（uGUI Text），新增 DEC-41～43 與 X-10～X-12。狀態見 02。 |
| 1.2 | 2026-10-06 | 配合系統規格書 1.1：燈號 7 → 10 個模擬步（DEC-44）。`BossView` 獨立成檔（X-06b）。 |
| 2.13 | 2026-12-29 | 配合需求規格書 2.8／系統規格書 3.6：文件與遊戲同步，舊寫法改成目前的遊戲行為；規則與程式不變。 |
| 2.15 | 2026-12-30 | 配合需求規格書 2.11／系統規格書 3.9：揮砍與擊殺音效、音效開關（DEC-73、T-P6-15）。 |
| 2.14 | 2026-12-30 | 配合需求規格書 2.10／系統規格書 3.8：手機紅綠虛擬鍵上移，頂部對齊換高鍵底部（DEC-72、T-P6-14）。 |
| 2.13 | 2026-12-30 | 配合需求規格書 2.9／系統規格書 3.7：首次遊玩教學（DEC-71、T-P6-13）。 |
| 2.12 | 2026-12-24 | 編輯器升級到 Unity 6000.7.1f1（DEC-69）。 |
| 2.11 | 2026-12-23 | 配合需求規格書 2.7／系統規格書 3.5：小怪走出左緣就移除（DEC-67、T-P3-05）；首頁與頂欄顯示最高分（DEC-68、T-P6-12）。 |
| 2.10 | 2026-12-23 | 配合需求規格書 2.6／系統規格書 3.4：離開對局也存最高分（DEC-66、T-P4-04）。 |
| 2.9 | 2026-12-23 | 配合需求規格書 2.5／系統規格書 3.3：手機的設定改為調整虛擬鍵位置（DEC-65、T-P6-11）。 |
| 2.8 | 2026-12-23 | 配合系統規格書 3.2：畫面補間到螢幕刷新率，手機目標幀率跟螢幕；規則仍是 60 Hz，計分不變（DEC-64、T-P5-06）。 |
| 2.7 | 2026-10-07 | 配合需求規格書 2.3／系統規格書 2.7：紅綠虛擬鍵與桌面提示改到右下角左右排列，提示文字隨設定（DEC-60、LAY-06）。碰撞區下緣上移到 canvas y 416。 |
| 2.6 | 2026-10-07 | 修正按 Play 後畫面凍結：開場停在 `Menu` 卻沒有建出開始介面（DEC-59）。新增 T-P6-09、AT-M15。 |
| 2.5 | 2026-10-07 | 顏色鍵改為 ←／→ 或 A／D，設定可切換（DEC-58）。 |
| 2.4 | 2026-10-07 | 開始介面與暫停的回到開始介面（DEC-57）。 |
| 2.3 | 2026-10-07 | 主角出燈與敵人紅／綠填滿整個外形（DEC-56）。 |
| 2.2 | 2026-10-07 | INV-08 閃躲不反轉（DEC-55）；INV-02 取消人數上限；INV-03 BOSS 期間幾何距離不增加。 |
| 2.1 | 2026-10-07 | 配合系統規格書 2.0／需求規格書 1.8：繼續遊戲後倒數 3 秒才恢復（DEC-54）。 |
| 2.0 | 2026-10-07 | 配合系統規格書 1.9／需求規格書 1.7：桌面 Esc 暫停，再按繼續（DEC-53）。 |
| 1.9 | 2026-10-07 | 配合系統規格書 1.8／需求規格書 1.6：未消滅的小怪在鏡頭左右緣持續折返（DEC-52）。 |
| 1.8 | 2026-10-07 | 配合系統規格書 1.7／需求規格書 1.5：右緣再反轉（DEC-51）、BOSS 回程重抽跑道。 |
| 1.7 | 2026-10-07 | 配合系統規格書 1.6／需求規格書 1.4：桌面紅綠鍵改 ↑／↓、暫停介面（T-P6-07、DEC-49）、桌面輸入引導（T-P6-08、DEC-50）、HUD 分數與距離整組置中。 |
| 1.6 | 2026-10-07 | 配合系統規格書 1.5／需求規格書 1.3：BOSS 後小怪抑制 0.5 → 0.25 公里（DEC-48）。 |
| 1.5 | 2026-10-06 | 配合系統規格書 1.4／需求規格書 1.2：失敗接觸的小怪自己也 −1 命、立刻消滅不計分（DEC-47）。 |
| 1.4 | 2026-10-06 | 配合系統規格書 1.3：燈號 10 → 15 個模擬步（DEC-46）。 |
| 1.3 | 2026-10-06 | 配合系統規格書 1.2／需求規格書 1.1：小怪最多反轉一次並於出相機右緣回收（DEC-07 v1.2、DEC-08 v1.2、INV-08）；虛擬鍵按下即觸發（DEC-45）。 |
