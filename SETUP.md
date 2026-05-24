# Blobbie Splash — Unity 設定指南

這份指南會帶你把 `Assets/Scripts/` 裡的 C# 腳本接進一個全新的 Unity 3D 專案，跑出第一關 *Candy Field* 的 MVP。

---

## 1. 建立 Unity 專案

1. 安裝 **Unity Hub** 與 **Unity Editor 2022.3 LTS** 或 **6000.x LTS**（任一 LTS 版本皆可）。
2. 在 Unity Hub → **New Project** → 選 **3D (Built-in Render Pipeline)** 或 **3D (URP)**。
3. 專案位置就指到這個資料夾 `/Users/jjhu/ClaudeCode/blobbie_splash`。Unity 看到既有的 `Assets/Scripts/` 會自動匯入並生成 `.meta` 檔。
4. 開啟專案後，Unity 可能跳出 **TMP Essentials** 安裝視窗（因為 `UIManager.cs` 用了 TextMeshPro），點 **Import TMP Essentials**。

---

## 2. 場景骨架 (Hierarchy)

新建一個場景（File → New Scene → Basic），命名為 `CandyField`，再依下列結構建立物件：

```
CandyField (Scene)
├── Directional Light
├── Main Camera                    ← 加 CameraFollow
├── Ground (Plane, 放大到 20x20)
├── Blobbie (Sphere)               ← 加 Rigidbody, BlobbieController, BlobbieGrowth, BlobbieEater
│   └── GroundCheck (Empty)        ← 放在 Blobbie 腳底
├── Edibles
│   ├── Candy_1 .. Candy_N (Sphere, 縮小到 0.3) ← 加 EdibleObject
│   └── Crate_1 .. (Cube, 縮放 1) ← 加 EdibleObject (requiredSize 較高)
├── Traps
│   └── Spike_1 .. (Cube/自製模型)  ← 加 Trap
├── FinishZone (Cylinder, 設為觸發器) ← 加 FinishZone
├── GameManager (Empty)            ← 加 GameManager
└── Canvas (UI)                    ← 加 UIManager
    ├── SizeLabel (TMP Text)
    ├── GoalLabel (TMP Text)
    ├── TimeLabel (TMP Text)
    ├── ProgressBar (Slider)
    ├── WinPanel (Panel, 預設關閉)
    └── LosePanel (Panel, 預設關閉)
        └── RestartButton (Button)
```

---

## 3. Blobbie 設定細節

1. 建 **Sphere** → 命名 `Blobbie`。
2. 加元件：
   - `Rigidbody`：勾 **Use Gravity**，**Freeze Rotation X/Z**（程式內也鎖了，這層保險）。
   - `SphereCollider`：**不要勾 Is Trigger**（這個是用來踩地面、跟世界碰撞）。
   - 再加一顆 `SphereCollider` 並把它設為 **Is Trigger**，半徑稍微比實體大一點 → 用來吃東西。
   - `BlobbieController`、`BlobbieGrowth`、`BlobbieEater`。
3. 在 Blobbie 底下建一個空物件 `GroundCheck`，位置 `(0, -0.5, 0)`。把它拖進 `BlobbieController.groundCheck`。
4. **Tag/Layer**：把場景中所有可以踩的物體放到 `Ground` Layer，並在 `BlobbieController.groundMask` 勾起。

> 為什麼要兩個 Collider？實體 Collider 處理碰撞與重力，Trigger Collider 處理「吃東西」與「踩陷阱」的偵測，邏輯比較乾淨。

---

## 4. EdibleObject / Trap / FinishZone

- 每個可吃物件都要有 `Collider`（腳本會自動設成 Trigger）。
- 在 Inspector 設定：
  - `requiredSize`：玩家最少要多大才能吃
  - `growthValue`：吃完長多少
- 陷阱也是一個 Collider 觸發器，設 `damage`，`continuous` 勾起就會持續扣（火焰、黏液區）。
- FinishZone 設定 `requiredSize`，玩家進入時若太小不會勝利。

### MVP 第一關建議數值

| 物件        | requiredSize | growthValue |
| ----------- | ------------ | ----------- |
| 小糖果      | 1.0          | 0.2         |
| 小水滴      | 1.0          | 0.15        |
| 小石頭      | 1.5          | 0.3         |
| 木箱        | 2.5          | 0.7         |
| 大水果      | 4.0          | 1.5         |

陷阱 (`Spike`): `damage = 1.0`, `continuous = false`
FinishZone: `requiredSize = 5.0`

GameManager: `goalSize = 5`, `timeLimit = 0`（第一關先不限時）

---

## 5. Camera 設定

`Main Camera` 加 `CameraFollow`：
- `Target` → 拖入 `Blobbie` 的 Transform
- `Growth` → 拖入 `Blobbie` 的 `BlobbieGrowth`
- `Base Offset`：(0, 5, -8) 可以先用，自己調

---

## 6. UI 接線

`Canvas` (UI) 加 `UIManager`，把 HUD 上的 TMP Text、Slider、WinPanel、LosePanel 一個一個拖進對應欄位。RestartButton 不用手動連事件，`UIManager.Start()` 會自動接 `GameManager.Restart()`。

`Canvas` 設定建議：
- Render Mode: **Screen Space - Overlay**
- Canvas Scaler: **Scale With Screen Size**

---

## 7. 跑跑看

按 ▶️ Play：
- WASD / 方向鍵 移動
- Space 跳躍
- 走近小糖果 → 吃掉、變大
- 踩陷阱 → 縮小（縮到 ≤ minSize 直接 Game Over）
- 體積 ≥ 5 並進入 FinishZone → 顯示 Win Panel

---

## 8. 接下來可以擴充什麼

- 用 **Animator** 加吞噬時的擠壓動畫
- 加 **Particle System** 給 `EdibleObject.eatVfxPrefab` 與 `Trap.hitVfxPrefab`
- 把 Blobbie 換成自製的可愛模型（眼睛 + 半透明材質）
- 多做幾個關卡，把 `goalSize`、地形、陷阱配置調出難度曲線
- 之後再考慮 Boss、皮膚、收集金幣等第 20 章列的擴充項目

---

## 9. 腳本對應表

| 檔案 | 角色 |
| --- | --- |
| `BlobbieController.cs` | 移動、跳躍、相機相對方向、依大小微調速度與跳躍 |
| `BlobbieGrowth.cs` | 紀錄大小、播放縮放動畫、廣播 `OnSizeChanged` / `OnDied` |
| `BlobbieEater.cs` | 觸發器偵測：吃 / 踩陷阱 / 進終點，順便對可吃物發光提示 |
| `EdibleObject.cs` | 可吃物件設定，被吃時播 VFX/SFX 並消失 |
| `Trap.cs` | 陷阱，支援單次或持續傷害 |
| `FinishZone.cs` | 終點，需達到 `requiredSize` 才觸發勝利 |
| `GameManager.cs` | 遊戲狀態機（Playing / Won / Lost）、時間限制、Restart |
| `UIManager.cs` | HUD 顯示、勝利/失敗面板 |
| `CameraFollow.cs` | 第三人稱跟隨，依大小自動拉遠 |

有任何 Inspector 連不上、Tag/Layer 沒設好，再回來告訴我，我幫你補上設定步驟或寫額外輔助腳本。
