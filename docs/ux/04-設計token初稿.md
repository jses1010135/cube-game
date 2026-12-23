# 04　設計 Token 初稿

來源：現有色值取自 `Assets/Scripts/Application/PlayfieldLayout.cs`，尺寸與字級取自 [04-介面版面對照.md](../implement/04-介面版面對照.md)。「v2」欄是 [03-wireframe.md](03-wireframe.md) 改版提案的新值，尚未進程式。

對比度依 WCAG 2.x 相對亮度公式計算；色盲模擬用 Machado 2009 綠色弱矩陣（嚴重度 1.0）。

## 1. 顏色

| Token | v1 值 | 用途 | 對比（相對 `color.bg.canvas`） | v2 |
|-------|-------|------|-------------------------------|----|
| `color.bg.canvas` | `#18181C` | 相機底色、面板遮罩（α 0.94） | — | 不變 |
| `color.bg.hud` | `#1E1E1E` | 頂欄 | — | 不變 |
| `color.bg.ground` | `#30343A` | 地面 | — | `#26292E`（讓紅綠 ≥ 3:1） |
| `color.bg.groundStripe` | `#424850` | 地面條紋 | — | 不變 |
| `color.text.primary` | `#F5F5F5` | 數值、標題 | 16.24 | 不變 |
| `color.text.muted` | `#AAAAAA` | 次要標籤 | 7.62 | 不變 |
| `color.action.primary` | `#466EDC` | 按鈕底 | 白字 4.64 | 不變 |
| `color.action.onPrimary` | `#FFFFFF` | 按鈕字 | — | 不變 |
| `color.signal.red` | `#E23B3B` | 紅燈、紅敵 | 4.15；地面上 **2.93** ✗ | 色盲模式 `#E69F00` |
| `color.signal.green` | `#2E9B4A` | 綠燈、綠敵 | 4.98；地面上 3.52 | 色盲模式 `#0072B2` |
| `color.entity.player` | `#E6E6E6` | 主角無燈填色 | — | 不變 |
| `color.entity.stroke` | `#111111` | 主角描邊 | — | 不變 |
| `color.entity.neutral` | `#D0D0D0` | BOSS 中性填色 | — | 不變 |
| `color.pad.fill` | `#28282E` α 0.86 | 虛擬鍵底 | — | 不變 |
| `color.feedback.miss` | — | 失敗浮字 | — | 新增 `#FFD166` |

紅 vs 綠：一般視覺 1.20:1（靠色相分辨），綠色弱模擬 **1.24:1**（幾乎無法分辨）→ v2 必加符號 `icon.signal.red = ✕`、`icon.signal.green = ○`。

## 2. 字級（參考解析度 960×540 的 Canvas 單位）

| Token | 值 | 用途 |
|-------|----|------|
| `font.family` | Noto Sans TC | 全介面（DEC-63） |
| `font.size.caption` | 13 | 「分數」標籤 |
| `font.size.label` | 14 | 次要標題、桌面引導 |
| `font.size.body` | 16 | 按鈕、公尺、虛擬鍵 |
| `font.size.value` | 18 | HUD 分數值 |
| `font.size.title` | 24 | 標題、結果數值 |
| `font.size.countdown` | 72 | 3-2-1 倒數 |

## 3. 尺寸與間距

| Token | v1 | v2 | 用途 |
|-------|----|----|------|
| `size.hud.height` | 56 | 56 | 頂欄 |
| `size.button.pause` | 72×32 | **44×44** | 暫停鈕（觸控最小 44） |
| `size.button.menu` | 220×48 | 220×48 | 面板按鈕 |
| `size.pad.height` | 92×180 | 92×180 | 換高鍵 |
| `size.pad.color` | 92×84 | 92×84 | 紅綠鍵 |
| `size.life` | 18×18 | 18×18 | 生命格 |
| `space.edge` | 20 | 20 | 鍵與螢幕邊、碰撞區的最小距離 |
| `space.padGap` | 12 | 12 | 紅綠鍵間距 |
| `space.hudGroup` | 24 | 24 | 分數群組間距 |
| `radius.button` | 4 | 4 | 圓角 |

## 4. 動態

| Token | 值 | 用途 | 規格 |
|-------|----|------|------|
| `motion.lamp` | 250 ms（15 模擬幀） | 燈號持續 | FR-02 |
| `motion.bossTell` | 400 ms | BOSS 預兆 | FR-06 |
| `motion.resumeStep` | 1000 ms × 3 | 繼續倒數 | FR-10 |
| `motion.missToast` | 1000 ms | v2 失敗浮字 | 新增 |

## 5. JSON（可直接給 Style Dictionary 之類工具）

```json
{
  "color": {
    "bg": { "canvas": "#18181C", "hud": "#1E1E1E", "ground": "#30343A", "groundStripe": "#424850" },
    "text": { "primary": "#F5F5F5", "muted": "#AAAAAA" },
    "action": { "primary": "#466EDC", "onPrimary": "#FFFFFF" },
    "signal": {
      "red": "#E23B3B", "green": "#2E9B4A",
      "cvd": { "red": "#E69F00", "green": "#0072B2" }
    },
    "entity": { "player": "#E6E6E6", "stroke": "#111111", "neutral": "#D0D0D0" },
    "feedback": { "miss": "#FFD166" }
  },
  "icon": { "signal": { "red": "✕", "green": "○" } },
  "font": {
    "family": "Noto Sans TC",
    "size": { "caption": 13, "label": 14, "body": 16, "value": 18, "title": 24, "countdown": 72 }
  },
  "size": {
    "hud": { "height": 56 },
    "button": { "pause": [44, 44], "menu": [220, 48] },
    "pad": { "height": [92, 180], "color": [92, 84] },
    "life": [18, 18]
  },
  "space": { "edge": 20, "padGap": 12, "hudGroup": 24 },
  "radius": { "button": 4 },
  "motion": { "lamp": 250, "bossTell": 400, "resumeStep": 1000, "missToast": 1000 }
}
```
