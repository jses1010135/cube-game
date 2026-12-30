# 實作進度

> 本檔由 `python3 docs/implement/progress.py` 產生，不要手改。任務定義在 [tasks.json](./tasks.json)。

測試結果：`docs/implement/test-results/EditMode.xml`，111 個測試，失敗 0 個。

**完成 45／47**

```mermaid
pie showData title 任務狀態
  "待手動驗收" : 2
  "完成" : 45
```

## 各階段

| 階段 | 進度 | 完成 |
|------|------|------|
| P0 專案骨架 | `██████████` | 5／5 |
| P1 契約 | `██████████` | 3／3 |
| P2 純規則與存檔 | `██████████` | 5／5 |
| P3 敵人、碰撞、BOSS | `██████████` | 5／5 |
| P4 對局迴圈 | `██████████` | 4／4 |
| P5 世界表現 | `██████████` | 8／8 |
| P6 介面 | `█████████░` | 12／14 |
| P7 總驗收 | `██████████` | 3／3 |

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
    T_P2_01["T-P2-01<br/>WorldSpeedService"]:::完成
    T_P2_02["T-P2-02<br/>高度與燈號"]:::完成
    T_P2_03["T-P2-03<br/>生命與分數"]:::完成
    T_P2_04["T-P2-04<br/>距離與公里"]:::完成
    T_P2_05["T-P2-05<br/>HighScoreRepository"]:::完成
  end
  subgraph P3["P3 敵人、碰撞、BOSS"]
    T_P3_01["T-P3-01<br/>小怪資料與移動"]:::完成
    T_P3_02["T-P3-02<br/>碰撞結算"]:::完成
    T_P3_03["T-P3-03<br/>生成服務"]:::完成
    T_P3_04["T-P3-04<br/>BOSS 狀態機"]:::完成
    T_P3_05["T-P3-05<br/>小怪走出左緣就移除"]:::完成
  end
  subgraph P4["P4 對局迴圈"]
    T_P4_01["T-P4-01<br/>GameSimulation 與 SimClock"]:::完成
    T_P4_02["T-P4-02<br/>Controller、開局、結束、重來"]:::完成
    T_P4_03["T-P4-03<br/>公里、欠戰、抑制的整合測試"]:::完成
    T_P4_04["T-P4-04<br/>離開對局也存最高分"]:::完成
  end
  subgraph P5["P5 世界表現"]
    T_P5_01["T-P5-01<br/>程式貼圖與授權"]:::完成
    T_P5_02["T-P5-02<br/>主角預製物與 PlayerMotor"]:::完成
    T_P5_03["T-P5-03<br/>小怪預製物"]:::完成
    T_P5_04["T-P5-04<br/>BOSS 預製物"]:::完成
    T_P5_05["T-P5-05<br/>地面捲動"]:::完成
    T_P5_06["T-P5-06<br/>畫面補間與高刷新率"]:::完成
    T_P5_07["T-P5-07<br/>武士主題第一步：浪人與提燈妖"]:::完成
    T_P5_08["T-P5-08<br/>武士主題第二步：其餘小怪與 BOSS"]:::完成
  end
  subgraph P6["P6 介面"]
    T_P6_01["T-P6-01<br/>LandscapeBootstrap"]:::完成
    T_P6_02["T-P6-02<br/>HUDView"]:::完成
    T_P6_03["T-P6-03<br/>KeyboardInputBinder"]:::完成
    T_P6_04["T-P6-04<br/>VirtualPadView"]:::完成
    T_P6_05["T-P6-05<br/>ResultView"]:::完成
    T_P6_07["T-P6-07<br/>PauseView"]:::完成
    T_P6_08["T-P6-08<br/>KeyboardHintView"]:::完成
    T_P6_09["T-P6-09<br/>StartMenuView"]:::完成
    T_P6_10["T-P6-10<br/>UI 中文字型"]:::完成
    T_P6_11["T-P6-11<br/>手機調整按鍵位置"]:::完成
    T_P6_12["T-P6-12<br/>首頁與頂欄顯示最高分"]:::完成
    T_P6_13["T-P6-13<br/>首次遊玩教學"]:::待手動驗收
    T_P6_14["T-P6-14<br/>紅綠虛擬鍵對齊換高鍵底部"]:::待手動驗收
    T_P6_06["T-P6-06<br/>場景接線"]:::完成
  end
  subgraph P7["P7 總驗收"]
    T_P7_01["T-P7-01<br/>Edit Mode 全數通過"]:::完成
    T_P7_02["T-P7-02<br/>手動版面與操作"]:::完成
    T_P7_03["T-P7-03<br/>四平台編譯"]:::完成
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
  T_P3_01 --> T_P3_05
  T_P3_03 --> T_P3_05
  T_P4_01 --> T_P3_05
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
  T_P2_05 --> T_P4_04
  T_P4_02 --> T_P4_04
  T_P6_09 --> T_P4_04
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
  T_P5_02 --> T_P5_07
  T_P5_03 --> T_P5_07
  T_P5_04 --> T_P5_08
  T_P5_07 --> T_P5_08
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
  T_P6_04 --> T_P6_11
  T_P6_09 --> T_P6_11
  T_P4_04 --> T_P6_12
  T_P6_02 --> T_P6_12
  T_P6_09 --> T_P6_12
  T_P4_04 --> T_P6_13
  T_P6_04 --> T_P6_13
  T_P6_08 --> T_P6_13
  T_P6_11 --> T_P6_13
  T_P6_04 --> T_P6_14
  T_P6_11 --> T_P6_14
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
| T-P2-01 | WorldSpeedService | 完成 |  |
| T-P2-02 | 高度與燈號 | 完成 |  |
| T-P2-03 | 生命與分數 | 完成 |  |
| T-P2-04 | 距離與公里 | 完成 |  |
| T-P2-05 | HighScoreRepository | 完成 |  |
| T-P3-01 | 小怪資料與移動 | 完成 |  |
| T-P3-02 | 碰撞結算 | 完成 |  |
| T-P3-03 | 生成服務 | 完成 |  |
| T-P3-04 | BOSS 狀態機 | 完成 |  |
| T-P3-05 | 小怪走出左緣就移除 | 完成 |  |
| T-P4-01 | GameSimulation 與 SimClock | 完成 |  |
| T-P4-02 | Controller、開局、結束、重來 | 完成 |  |
| T-P4-03 | 公里、欠戰、抑制的整合測試 | 完成 |  |
| T-P4-04 | 離開對局也存最高分 | 完成 |  |
| T-P5-01 | 程式貼圖與授權 | 完成 |  |
| T-P5-02 | 主角預製物與 PlayerMotor | 完成 |  |
| T-P5-03 | 小怪預製物 | 完成 |  |
| T-P5-04 | BOSS 預製物 | 完成 |  |
| T-P5-05 | 地面捲動 | 完成 |  |
| T-P5-06 | 畫面補間與高刷新率 | 完成 |  |
| T-P5-07 | 武士主題第一步：浪人與提燈妖 | 完成 |  |
| T-P5-08 | 武士主題第二步：其餘小怪與 BOSS | 完成 |  |
| T-P6-01 | LandscapeBootstrap | 完成 |  |
| T-P6-02 | HUDView | 完成 |  |
| T-P6-03 | KeyboardInputBinder | 完成 |  |
| T-P6-04 | VirtualPadView | 完成 |  |
| T-P6-05 | ResultView | 完成 |  |
| T-P6-07 | PauseView | 完成 |  |
| T-P6-08 | KeyboardHintView | 完成 |  |
| T-P6-09 | StartMenuView | 完成 |  |
| T-P6-10 | UI 中文字型 | 完成 |  |
| T-P6-11 | 手機調整按鍵位置 | 完成 |  |
| T-P6-12 | 首頁與頂欄顯示最高分 | 完成 |  |
| T-P6-13 | 首次遊玩教學 | 待手動驗收 | AT-M24 |
| T-P6-14 | 紅綠虛擬鍵對齊換高鍵底部 | 待手動驗收 | AT-M25 |
| T-P6-06 | 場景接線 | 完成 |  |
| T-P7-01 | Edit Mode 全數通過 | 完成 |  |
| T-P7-02 | 手動版面與操作 | 完成 |  |
| T-P7-03 | 四平台編譯 | 完成 |  |
