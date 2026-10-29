# 方塊節奏遊戲

Unity 6000.6.0f1 專案。實作計劃在 `docs/implement`，規格在 `docs/spec`。

## 進度追蹤

- 任務資料只在 `docs/implement/tasks.json`（格式：`tasks.schema.json`）。`02-工作分解.md` 只寫做法，不記狀態。
- 狀態不手寫。改完程式或文件後執行 `python3 docs/implement/progress.py`，它會重新產生 `docs/implement/progress.md`；結束碼 1 表示 tasks.json 有引用錯誤，要先修。
- 新工作先在 tasks.json 開任務（相依、案例、產出檔），再寫 02 的施工說明；相關 DEC 寫上任務編號。
- 施工紀錄加在該任務的 `log` 最後，開頭寫日期。手動驗收結果寫進 `manualResults`，不要替使用者填 `pass`。
- Edit Mode 測試結果放在 `docs/implement/test-results/EditMode.xml`。能用批次模式跑就跑：
  `Unity -batchmode -projectPath "/Users/jason_chon/cube game" -runTests -testPlatform EditMode -testResults docs/implement/test-results/EditMode.xml`
  跑不了就說明原因，不要偽造結果檔。
- 新測試方法名以案例編號開頭（`AT_A93_…`），並在 `05-驗收案例.md` 加同編號的列。
