# 實作進度

> 本檔由 `python3 docs/implement/progress.py` 產生，不要手改。任務定義在 [tasks.json](./tasks.json)。

測試結果：找不到 `docs/implement/test-results/EditMode.xml`，所有 AT-A 案例視為待跑。

**完成 12／39**

```mermaid
pie showData title 任務狀態
  "待跑測試" : 17
  "待手動驗收" : 10
  "完成" : 12
```

## 各階段

| 階段 | 進度 | 完成 |
|------|------|------|
| P0 專案骨架 | `██████████` | 5／5 |
| P1 契約 | `██████████` | 3／3 |
| P2 純規則與存檔 | `░░░░░░░░░░` | 0／5 |
| P3 敵人、碰撞、BOSS | `░░░░░░░░░░` | 0／4 |
| P4 對局迴圈 | `░░░░░░░░░░` | 0／3 |
| P5 世界表現 | `█████░░░░░` | 3／6 |
| P6 介面 | `█░░░░░░░░░` | 1／10 |
| P7 總驗收 | `░░░░░░░░░░` | 0／3 |

## 相依圖

```mermaid
flowchart LR
  classDef 完成 fill:#2e9b4a,color:#fff
  classDef 待手動驗收 fill:#3b6fd8,color:#fff
  classDef 待跑測試 fill:#d9a400,color:#000
  classDef 缺產出 fill:#e07b00,color:#000
  classDef 失敗 fill:#e23b3b,color:#fff
  classDef 阻擋 fill:#555,color:#fff
  subgraph P0["P0 專案骨架"]
    T_P0_01["T-P0-01<br/>校正 Player Settings"]:::完成
    T_P0_02["T-P0-02<br/>目錄與組件"]:::完成
    T_P0_03["T-P0-03<br/>PlayfieldLayout"]:::完成
    T_P0_04["T-P0-04<br/>Main 場景骨架"]:::完成
    T_P0_05["T-P0-05<br/>隨機縫"]:::完成
  end
  subgraph P1["P1 契約"]
    T_P1_01["T-P1-01<br/>GameTypes"]:::完成
    T_P1_02["T-P1-02<br/>GameBalance 與量子"]:::完成
    T_P1_03["T-P1-03<br/>五個介面"]:::完成
  end
  subgraph P2["P2 純規則與存檔"]
    T_P2_01["T-P2-01<br/>WorldSpeedService"]:::待跑測試
    T_P2_02["T-P2-02<br/>高度與燈號"]:::待跑測試
    T_P2_03["T-P2-03<br/>生命與分數"]:::待跑測試
    T_P2_04["T-P2-04<br/>距離與公里"]:::待跑測試
    T_P2_05["T-P2-05<br/>HighScoreRepository"]:::待跑測試
  end
  subgraph P3["P3 敵人、碰撞、BOSS"]
    T_P3_01["T-P3-01<br/>小怪資料與移動"]:::待跑測試
    T_P3_02["T-P3-02<br/>碰撞結算"]:::待跑測試
    T_P3_03["T-P3-03<br/>生成服務"]:::待跑測試
    T_P3_04["T-P3-04<br/>BOSS 狀態機"]:::待跑測試
  end
  subgraph P4["P4 對局迴圈"]
    T_P4_01["T-P4-01<br/>GameSimulation 與 SimClock"]:::待跑測試
    T_P4_02["T-P4-02<br/>Controller、開局、結束、重來"]:::待跑測試
    T_P4_03["T-P4-03<br/>公里、欠戰、抑制的整合測試"]:::待跑測試
  end
  subgraph P5["P5 世界表現"]
    T_P5_01["T-P5-01<br/>程式貼圖與授權"]:::待手動驗收
    T_P5_02["T-P5-02<br/>主角預製物與 PlayerMotor"]:::完成
    T_P5_03["T-P5-03<br/>小怪預製物"]:::完成
    T_P5_04["T-P5-04<br/>BOSS 預製物"]:::待手動驗收
    T_P5_05["T-P5-05<br/>地面捲動"]:::完成
    T_P5_06["T-P5-06<br/>畫面補間與高刷新率"]:::待跑測試
  end
  subgraph P6["P6 介面"]
    T_P6_01["T-P6-01<br/>LandscapeBootstrap"]:::待手動驗收
    T_P6_02["T-P6-02<br/>HUDView"]:::待手動驗收
    T_P6_03["T-P6-03<br/>KeyboardInputBinder"]:::待手動驗收
    T_P6_04["T-P6-04<br/>VirtualPadView"]:::待手動驗收
    T_P6_05["T-P6-05<br/>ResultView"]:::待手動驗收
    T_P6_07["T-P6-07<br/>PauseView"]:::待跑測試
    T_P6_08["T-P6-08<br/>KeyboardHintView"]:::待手動驗收
    T_P6_09["T-P6-09<br/>StartMenuView"]:::待跑測試
    T_P6_10["T-P6-10<br/>UI 中文字型"]:::待跑測試
    T_P6_06["T-P6-06<br/>場景接線"]:::完成
  end
  subgraph P7["P7 總驗收"]
    T_P7_01["T-P7-01<br/>Edit Mode 全數通過"]:::待跑測試
    T_P7_02["T-P7-02<br/>手動版面與操作"]:::待手動驗收
    T_P7_03["T-P7-03<br/>四平台編譯"]:::待手動驗收
  end
  T_P0_02 --> T_P0_03
  T_P0_02 --> T_P0_04
  T_P0_02 --> T_P0_05
  T_P0_02 --> T_P1_01
  T_P0_02 --> T_P1_02
  T_P1_01 --> T_P1_03
  T_P1_02 --> T_P2_01
  T_P1_01 --> T_P2_02
  T_P1_02 --> T_P2_02
  T_P1_03 --> T_P2_03
  T_P1_02 --> T_P2_04
  T_P1_02 --> T_P2_05
  T_P1_03 --> T_P2_05
  T_P1_01 --> T_P3_01
  T_P1_02 --> T_P3_01
  T_P2_02 --> T_P3_02
  T_P2_03 --> T_P3_02
  T_P3_01 --> T_P3_02
  T_P3_04 --> T_P3_02
  T_P3_01 --> T_P3_03
  T_P0_05 --> T_P3_03
  T_P1_02 --> T_P3_04
  T_P0_05 --> T_P3_04
  T_P2_01 --> T_P4_01
  T_P2_04 --> T_P4_01
  T_P3_02 --> T_P4_01
  T_P3_03 --> T_P4_01
  T_P3_04 --> T_P4_01
  T_P2_02 --> T_P4_01
  T_P2_03 --> T_P4_01
  T_P4_01 --> T_P4_02
  T_P2_05 --> T_P4_02
  T_P4_02 --> T_P4_03
  T_P0_02 --> T_P5_01
  T_P0_03 --> T_P5_02
  T_P0_04 --> T_P5_02
  T_P5_01 --> T_P5_02
  T_P4_02 --> T_P5_02
  T_P3_01 --> T_P5_03
  T_P5_01 --> T_P5_03
  T_P4_02 --> T_P5_03
  T_P3_04 --> T_P5_04
  T_P5_01 --> T_P5_04
  T_P4_02 --> T_P5_04
  T_P4_02 --> T_P5_05
  T_P0_04 --> T_P5_05
  T_P4_02 --> T_P5_06
  T_P5_03 --> T_P5_06
  T_P5_04 --> T_P5_06
  T_P5_05 --> T_P5_06
  T_P0_01 --> T_P6_01
  T_P0_04 --> T_P6_01
  T_P4_02 --> T_P6_02
  T_P0_04 --> T_P6_02
  T_P4_02 --> T_P6_03
  T_P0_04 --> T_P6_04
  T_P4_02 --> T_P6_04
  T_P4_02 --> T_P6_05
  T_P2_05 --> T_P6_05
  T_P6_02 --> T_P6_05
  T_P4_02 --> T_P6_07
  T_P6_02 --> T_P6_07
  T_P6_04 --> T_P6_08
  T_P4_02 --> T_P6_09
  T_P6_07 --> T_P6_09
  T_P6_09 --> T_P6_10
  T_P5_02 --> T_P6_06
  T_P5_05 --> T_P6_06
  T_P6_01 --> T_P6_06
  T_P6_05 --> T_P6_06
  T_P6_07 --> T_P6_06
  T_P6_08 --> T_P6_06
  T_P6_09 --> T_P6_06
  T_P0_03 --> T_P6_06
  T_P5_03 --> T_P6_06
  T_P5_04 --> T_P6_06
  T_P4_03 --> T_P7_01
  T_P6_06 --> T_P7_02
  T_P7_01 --> T_P7_02
  T_P6_06 --> T_P7_03
  T_P0_01 --> T_P7_03
```

## 任務

| 任務 | 名稱 | 狀態 | 原因 |
|------|------|------|------|
| T-P0-01 | 校正 Player Settings | 完成 |  |
| T-P0-02 | 目錄與組件 | 完成 |  |
| T-P0-03 | PlayfieldLayout | 完成 |  |
| T-P0-04 | Main 場景骨架 | 完成 |  |
| T-P0-05 | 隨機縫 | 完成 |  |
| T-P1-01 | GameTypes | 完成 |  |
| T-P1-02 | GameBalance 與量子 | 完成 |  |
| T-P1-03 | 五個介面 | 完成 |  |
| T-P2-01 | WorldSpeedService | 待跑測試 | 沒有測試結果檔 |
| T-P2-02 | 高度與燈號 | 待跑測試 | 沒有測試結果檔 |
| T-P2-03 | 生命與分數 | 待跑測試 | 沒有測試結果檔 |
| T-P2-04 | 距離與公里 | 待跑測試 | 沒有測試結果檔 |
| T-P2-05 | HighScoreRepository | 待跑測試 | 沒有測試結果檔 |
| T-P3-01 | 小怪資料與移動 | 待跑測試 | 沒有測試結果檔 |
| T-P3-02 | 碰撞結算 | 待跑測試 | 沒有測試結果檔 |
| T-P3-03 | 生成服務 | 待跑測試 | 沒有測試結果檔 |
| T-P3-04 | BOSS 狀態機 | 待跑測試 | 沒有測試結果檔 |
| T-P4-01 | GameSimulation 與 SimClock | 待跑測試 | 沒有測試結果檔 |
| T-P4-02 | Controller、開局、結束、重來 | 待跑測試 | 沒有測試結果檔 |
| T-P4-03 | 公里、欠戰、抑制的整合測試 | 待跑測試 | 沒有測試結果檔 |
| T-P5-01 | 程式貼圖與授權 | 待手動驗收 | AT-M12 |
| T-P5-02 | 主角預製物與 PlayerMotor | 完成 |  |
| T-P5-03 | 小怪預製物 | 完成 |  |
| T-P5-04 | BOSS 預製物 | 待手動驗收 | AT-M02 |
| T-P5-05 | 地面捲動 | 完成 |  |
| T-P5-06 | 畫面補間與高刷新率 | 待跑測試 | 沒有測試結果檔 |
| T-P6-01 | LandscapeBootstrap | 待手動驗收 | AT-M11 |
| T-P6-02 | HUDView | 待手動驗收 | AT-M03、AT-M13 |
| T-P6-03 | KeyboardInputBinder | 待手動驗收 | AT-M01、AT-M06 |
| T-P6-04 | VirtualPadView | 待手動驗收 | AT-M08、AT-M09 |
| T-P6-05 | ResultView | 待手動驗收 | AT-M04 |
| T-P6-07 | PauseView | 待跑測試 | 沒有測試結果檔 |
| T-P6-08 | KeyboardHintView | 待手動驗收 | AT-M14 |
| T-P6-09 | StartMenuView | 待跑測試 | 沒有測試結果檔 |
| T-P6-10 | UI 中文字型 | 待跑測試 | 沒有測試結果檔 |
| T-P6-06 | 場景接線 | 完成 |  |
| T-P7-01 | Edit Mode 全數通過 | 待跑測試 | 沒有測試結果檔 |
| T-P7-02 | 手動版面與操作 | 待手動驗收 | AT-M01、AT-M02、AT-M03、AT-M04、AT-M05、AT-M06、AT-M07、AT-M08、AT-M09、AT-M10、AT-M11、AT-M12、AT-M17 |
| T-P7-03 | 四平台編譯 | 待手動驗收 | AT-M10 |
