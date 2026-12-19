# 《卡片魔王·只剩個頭！》Mod 說明

> [English Version](./README_EN.md)

---

## AI 輔助製作 Mod（推薦）

如果你在使用 AI：例如 [Claude Code](https://claude.ai/code)、Codex、GLM、DeepSeek 等等，可以利用內建的 **cardventure-mod-creator** skill 來輔助製作 Mod。

它能幫你：
- 根據你的想法快速產生 Mod 目錄結構和設定檔
- 撰寫程式碼 Mod 的 C# 進入點類別、鉤子、技能類別
- 設定自訂武器（`WeaponModAPI`、攻擊範圍、專屬能力）
- 解釋 API 用法和排查 Mod 載入問題

**使用方式**：直接在 Claude Code 中用自然語言描述你想做的 Mod，例如：

```
幫我做一個替換露露立繪的 Mod
幫我新增一個讓玩家每次攻擊後回1點血的能力
幫我建立一個會爆炸的新武器，武器ID是1321
```

skill 會自動辨識你的意圖，並提供對應的檔案結構、程式碼範本和設定範例。

---

## 目錄

- [1. Mod 會從哪裡載入？](#1-mod-會從哪裡載入)
- [2. Mod 資料夾基礎結構](#2-mod-資料夾基礎結構)
- [3. 圖片替換 Mod](#3-圖片替換-mod)
- [4. 能力 Mod](#4-能力-mod)
- [5. 程式碼 Mod](#5-程式碼-mod)
- [6. 自訂武器 Mod](#6-自訂武器-mod)
- [7. 常見問題](#7-常見問題)
- [8. 免責聲明](#8-免責聲明)

本遊戲目前支援 4 類 Mod：

1. **圖片替換 Mod**
2. **能力 Mod**
3. **程式碼 Mod**
4. **自訂武器 Mod**

- 如果你只是想替換角色立繪、表情、場景貼圖等內容，使用圖片替換 Mod 即可。
- 如果你想替換現有能力，或者自己新增能力，可以使用能力 Mod。
- 如果你想修改資料、註冊事件、呼叫遊戲中的方法，則需要使用程式碼 Mod。

---


## 1. Mod 會從哪裡載入？

遊戲會掃描並載入以下位置的 Mod：

- **Steam 工作坊**：你訂閱的 Workshop 物品目錄
- **本機 Mod**：`LocalMods` 資料夾（一般在 AppData\LocalLow\YuWave\DemonLordJustABlock\LocalMods）

你可以在遊戲內的【模組】介面中對每個 Mod 進行**啟用 / 停用**。

---

## 2. Mod 資料夾基礎結構

- [你可以在這裡看到一個簡單的 MOD 範例](./example/TestModExample)
  
一個完整的 Mod 資料夾通常如下：

```txt
MyMod/
  mod.json
  preview.png
  UnitSprites/        （選用：圖片替換 Mod）
  CodeMods/           （選用：程式碼 Mod）
  AbilityConfigs/     （選用：能力 Mod）
```

### 2.1 必要檔案

#### mod.json

Mod 的基本資訊檔，用來填寫名稱、作者、描述等內容。

```json
{
  "title": "我的 Mod",
  "description": "Mod 描述",
  "author": "作者名",
  "version": "1.0.0"
}
```

**欄位說明：**

| 欄位 | 必要 | 說明 |
|------|------|------|
| `title` | 建議 | Mod 標題，缺少時會使用 `name` 欄位或目錄名稱 |
| `name` | 替代 | `title` 的替代欄位，優先順序低於 `title` |
| `description` | 選用 | Mod 描述 |
| `author` | 建議 | 作者名 |
| `authorName` | 替代 | `author` 的替代欄位，優先順序低於 `author` |
| `version` | 選用 | 版本號 |

> **重要提醒**：不要在 mod.json 中放 `dll` 或 `entryClass` 欄位！遊戲不會從 mod.json 讀取程式碼 Mod 設定，程式碼 Mod 的設定在 `CodeMods/codemod.json` 中。

#### Mod 圖示

Mod 圖示檔放在 Mod 根目錄，遊戲依以下優先順序載入：

1. `icon.png`（最高優先，建議使用）
2. `preview.png`
3. `thumbnail.png`
4. `cover.png`

建議使用正方形圖片，解析度 `256×256`，PNG 格式。

一個 Mod 可以只包含圖片替換，也可以只包含程式碼，或者兩者都有。

---

## 3. 圖片替換 Mod

圖片替換 Mod 的原理很簡單：  
把對應命名的 PNG 檔放入指定資料夾，遊戲掃描後就會覆蓋原本的圖片。

理論上，只要遊戲中存在對應的資源鍵，大多數看得到的貼圖都可以被替換。

### 3.1 資料夾結構

- [單位 ID 與 SpriteKey 對照表：UnitConfig_SpriteKeys.csv](./GuideDocument/UnitConfig_SpriteKeys.csv)

建議結構如下：

```txt
MyMod/
  mod.json
  preview.png
  UnitSprites/           （`UnitSprites` 資料夾名稱是固定的，用於讀取）
    <UnitType>/          （單位 ID，通常是純數字）
      <SpriteKey>.png    （圖片的 key 名，需與表格中的 key 名完全一致）
```
> 注意：
> - 圖片建議格式：`PNG`
> - 建議尺寸：通常可從 `128×128` 開始，再依實際資源調整

### 3.2 特殊圖片

部分圖片不屬於某個單位 ID，例如某些獨立 UI 圖或特殊事件圖。  
這類圖片可以直接放在 `UnitSprites/` 根目錄下，檔名使用對應的資源名稱即可。

例如，將所有的露露替換（包括色慾挑戰）：

```txt
LuLuMod/
  UnitSprites/
    luluHappySprite.png
    luluAtkSprite.png
    luluAtk1Sprite.png
    1102/
      default.png
      happy.png
      move.png
```

---
## 4. 能力 Mod

你現在可以透過 Mod：覆蓋遊戲中現有的能力、新增一個全新的能力

實作方式很簡單：
只需要在 Mod 裡提供一個 AbilityConfigs 資料夾，裡面放一個 ModSkillConfigs.csv，再放幾個能力圖示即可。

### 4.1 資料夾結構

建議結構如下：

```txt
MyAbilityMod/
  mod.json
  preview.png
  AbilityConfigs/             （`AbilityConfigs` 資料夾名稱是固定的，用於讀取）
    ModSkillConfigs.csv   （`ModSkillConfigs.csv` 檔案名稱是固定的，用於讀取）
    unit19001.png            （能力的圖示，圖示檔建議命名為 unit技能ID.png）
    unit19002.png
```

- 例如，如果你新增的能力 ID 是 19001，並且在 AbilityConfigs 資料夾裡放了這張圖：unit19001.png，遊戲就會自動把它當作這個能力的圖示讀取。


### 4.2 運作方式

遊戲會先讀取原版能力表，然後再讀取你 Mod 裡的 AbilityConfigs/ModSkillConfigs.csv。

規則如下：
-  如果 Mod 中的能力 ID 已經存在：會覆蓋原版能力
-  如果 Mod 中的能力 ID 不存在：會新增一個能力
-  為了避免衝突，建議大家新增能力時盡量使用較大的新 ID，例如大於 10000

### 4.3 CSV 格式

能力 Mod 使用的欄位，和遊戲原版 SkillConfig 完全一致。

你可以直接參考：
- [範例 ModSkillConfigs 檔案：ModSkillConfigs.csv](./GuideDocument/AbilityConfigs/ModSkillConfigs.csv)

我也附上目前本機的 **SkillConfigs.csv** 供你參考：
- [本機的 SkillConfigs 檔案：SkillConfigs.csv](./GuideDocument/SkillConfigs.csv)

你只需要依照原表的格式填寫即可。

> **注意**：CSV 第一列的欄位名稱（表頭）是遊戲讀取用的，必須與原版**完全一致（簡體中文）**，請直接複製範例檔的表頭，不要轉成繁體。

### 4.4 能力欄位說明

這裡不會把所有欄位講得特別複雜，你可以直接對照本機完整的 SkillConfigs.csv 範例檔來看。括號內為 CSV 中實際的欄位名稱。

- **能力ID**（`能力ID`）：能力的唯一編號。（重複現有 ID = 覆蓋原能力，使用新 ID = 新增能力）
- **類型**（`类型`）：能力類型，也就是這個能力具體會做什麼，例如：產生炸彈（spawnBomb）、召喚閃電（spawnLightning）、改變參數變數（passive）、other 等
- **觸發器**（`触发器`）：觸發時機，也就是這個能力在什麼情況下計算冷卻、觸發效果，例如移動時（move）、關卡開始時（levelStart）、按道具鍵時（activeSkill）等
- **冷卻**（`冷却`）：冷卻次數，達到對應次數後，能力才會執行，預設是 0。
- **參數**：
- - `参数名1` / `参数1`
- - `参数名2` / `参数2`
- - `参数名3` / `参数3`
- - 這幾組欄位是能力的具體參數。
- - 不同類型會讀取不同參數，所以你通常需要參考原版 SkillConfigs.csv 中同類能力的寫法。
- **持續時間**（`持续时间`）：有些能力會用到持續時間（例如魔神真言能力），有些則不會，不需要的話可以留空
- **名字**（`名字`）：能力名稱
- **描述**（`描述`）：能力描述
- **所屬流派**（`所属流派`）：所屬能力池 / 流派池，例如炸彈流是 1200，不同流派、武器、彩色能力等通常都和它有關
- **稀有度**（`稀有度`）：稀有度等級，預設是 1
- **可選次數**（`可选次数`）：這個能力最多能被選擇幾次，預設是無限
- **武器通用能力**（`武器通用能力`）：這裡特指最初幻想武器能否隨機到這個鍛造能力，預設是 FALSE
- **是否基礎能力**（`是否基础能力`）：是否為某個流派的基礎能力，如果不是，就需要玩家先選到這個流派的基礎能力才會投放它，預設是 TRUE
- **是否進圖鑑**（`是否进图鉴`）：是否會加入圖鑑，預設是 TRUE
- **是否正常投放**（`是否正常投放`）：是否正常投放，預設是 TRUE


### 4.5 建議做法

如果你是第一次嘗試能力 Mod，建議這樣開始：

- 先複製一個範例 AbilityConfigs 資料夾
- 先試著覆蓋一個原版能力
- 確認生效後，再嘗試新增一個能力
- 最後再幫它加上自己的圖示



---
## 5. 程式碼 Mod

程式碼 Mod 允許你用 C# 撰寫自己的邏輯，並在特定時機執行操作。  
例如：修改初始數值、呼叫現有方法、擴充部分遊戲行為……

> **進階範例：自訂武器 Mod**  
> 如果你想建立自帶技能、專屬能力、獨立精靈圖的完整自訂武器，可以參考 [WeaponModExample](./example/WeaponModExample)。  
> 這個範例展示了如何使用 `WeaponModAPI` 註冊武器、實作武器鉤子、設定攻擊範圍、建立武器專屬能力等進階用法。

### 5.1 資料夾結構

程式碼 Mod 支援兩種放置方式：

**方式 1：直接放在 CodeMods 根目錄**（適合單一程式碼 Mod）

```txt
MyMod/
  mod.json
  icon.png
  CodeMods/            （`CodeMods` 資料夾名稱是固定的，用於讀取）
    codemod.json       （用於設定 dll 檔）
    MyCodeMod.dll    
```

**方式 2：使用子目錄**（建議，支援一個 Mod 包含多個程式碼 Mod）

```txt
MyMod/
  mod.json
  icon.png
  CodeMods/
    MyCodeMod/         （程式碼 Mod 套件目錄）
      codemod.json
      MyCodeMod.dll
    AnotherCodeMod/    （另一個程式碼 Mod）
      codemod.json
      AnotherCodeMod.dll
```

### 5.2 `codemod.json` 設定

範例：

```json
{
  "dll": "MyCodeMod.dll",
  "entryClass": "MyCodeMod.Main",
  "displayName": "My Cool Mod"
}
```

**欄位說明：**

| 欄位 | 必要 | 說明 |
|------|------|------|
| `dll` | 是 | DLL 檔名（相對於 codemod.json 所在目錄） |
| `entryClass` | 是 | 進入點類別完整名稱（命名空間.類別名稱） |
| `displayName` | 否 | 顯示名稱，用於日誌和 GameObject 命名。未設定時使用類別名稱 |

> **備註**：也支援使用 `code_mod.json` 作為檔名，但建議統一使用 `codemod.json`。

### 5.3 製作流程

先用 Visual Studio 建立一個 C# 類別庫專案，
然後為程式碼 Mod 專案加入以下參考：

- `Assembly-CSharp.dll`
- `UnityEngine.CoreModule.dll`

通常你可以在遊戲目錄中找到：

```txt
DemonLordJustABlock_Data/Managed/
```

編譯成功後，你會得到類似這樣的檔案：

```txt
MyCodeMod.dll
```

將它與 `codemod.json` 一起放入 `CodeMods` 資料夾中即可進行測試。

建議先用本機 Mod 測試，確認功能正常後，再整理成 Workshop 版本。


### 5.4 介面介紹

- [你可以在這裡查看一個簡單的程式碼範例：在玩家初始化王城時，將可攜帶貼紙數量設為 3](./GuideDocument/TestCodeMod.cs)

- [你可以在這裡查看部分常用的屬性及其含義](./GuideDocument/BattleObject_Mod_Variables.csv)

- 如果你需要更多文件或 API 介紹，歡迎私訊魚尾，我會盡快補充


---

## 6. 自訂武器 Mod

自訂武器 Mod 是程式碼 Mod 的進階應用，允許你建立擁有獨立技能系統、專屬能力和自訂精靈圖的完整武器。

### 6.1 特色

- **完整的武器系統**：註冊新武器 ID、顯示名稱、技能類型
- **生命週期鉤子**：裝備/卸下、精靈圖切換、傷害修正、受傷/閃避/彈反等事件
- **攻擊範圍設定**：直線、扇形、圓形等多種攻擊形狀，支援穿透、反向射擊等特性
- **武器專屬能力**：使用 `wp:` 前綴建立只對該武器生效的能力
- **動態參數系統**：武器參數在切換武器後保留，新局開始時重設

### 6.2 完整範例

[WeaponModExample](./example/WeaponModExample) 提供了一個完整的蓄能砲武器範例，包含：

- 武器註冊與技能系統
- 生命週期鉤子實作（精靈圖切換、傷害加成）
- 攻擊範圍設定（直線穿透射擊）
- 武器專屬能力（射程+1、最大蓄能層數+1）
- 完整的目錄結構和編譯說明

詳見 [WeaponModExample/README_WeaponMod.md](./example/WeaponModExample/README_WeaponMod.md)

### 6.3 核心 API

**註冊武器：**

```csharp
WeaponModAPI.RegisterWeapon(
    id:           1320,                          // 武器 ID (≥ 1320 避免衝突)
    displayName:  "蓄能炮",                      // 顯示名稱
    skillType:    "Weapon_ChargeCannon",         // 技能類型名稱
    skillFactory: () => new Skill_Weapon_ChargeCannon(),
    defaultParams: new Dictionary<string, float>
    {
        { "fireRange",  4f },                    // 預設射程
        { "chargeMax",  3f },                    // 預設最大蓄能層數
    },
    hooks:        new ChargeCannonHooks(),       // 生命週期鉤子
    spriteKeys:   new[] { "charging11320", "firing1320" },
    unlockHint:   "来自蓄能炮 Mod",
    isUnLocked:   true
);
```

**生命週期鉤子介面 (`IWeaponHooks`)：**

```csharp
public interface IWeaponHooks
{
    void OnEquip(int playerIndex);                              // 裝備時
    void OnUnequip(int playerIndex);                            // 卸下時
    string OnSetSprite(string state, int weaponId);             // 精靈圖切換
    int OnAttackOnUnit(UnitObject target, int damage, int distance, int weaponId);  // 攻擊傷害修正
    bool OnTrySkipButton(int weaponId);                         // E 鍵跳過行為
    void OnTakeDamage(UnitObject atkUnit, int weaponId);        // 受傷時
    void OnDodgeOrParry(bool isParry, int weaponId);            // 閃避/彈反時
}
```

**攻擊範圍設定：**

```csharp
profile.primaryAtkRange = new AtkRangeConfig
{
    shape         = AtkRangeShape.Line,          // 形狀：直線
    rangeKey      = "fireRange",                 // 從 weaponParams 讀取射程
    rangeDefault  = 4,                           // 預設射程 4 格
    startOffset   = 1,                           // 從玩家前方 1 格開始
    piercing      = true,                        // 穿透攻擊
};
```

**武器專屬能力（CSV 設定，表頭保持原版簡體）：**

```csv
能力ID,类型,触发器,冷却,参数名1,参数1,参数名2,参数2,参数名3,参数3,持续时间,名字,描述,所属流派,稀有度,可选次数,武器通用能力,是否基础能力,是否进图鉴,是否正常投放
19200,passive,isOnce,0,wp:fireRange,1,,,,,,增程炮管,蓄能炮射程+1,1320,2,,,,,
19201,passive,isOnce,0,wp:chargeMax,1,,,,,,超级电池,蓄能炮最大蓄能层数+1,1320,1,,,,,
```

> **`wp:` 前綴規則**：  
> - 修改的是 `weaponParams`（武器動態參數）
> - 切換武器後仍保留
> - 新局開始時清空
> - 所屬流派填武器 ID（如 `1320`）可限制只對該武器生效

### 6.4 精靈圖資源

自訂武器的精靈圖放在 `UnitSprites/1000/` 目錄（**玩家 ID 固定為 1000**）：

```txt
WeaponModExample/
  UnitSprites/
    weapon1320.png              ← 武器圖示
    1000/                       ← 玩家形態精靈圖（ID 固定為 1000）
      default1320.png           ← 預設形態
      charging11320.png         ← 蓄力形態
      firing1320.png            ← 發射形態
```

**命名規範**：精靈圖 key 中嵌入武器 ID（如 `charging11320`），避免不同武器的精靈圖衝突。

### 6.5 建議做法

1. **武器 ID 使用 ≥ 1320**：避免與原版武器（1300-1318）衝突
2. **參考完整範例**：[WeaponModExample](./example/WeaponModExample) 包含所有必要的程式碼和設定
3. **先在本機測試**：將 Mod 放到 `LocalMods/` 測試，確認無誤後再發布到工作坊
4. **查看日誌**：遊戲日誌位於 `AppData\LocalLow\YuWave\DemonLordJustABlock\Player.log`，可用於除錯

---

## 7. 常見問題

### TypeLoadException：DefaultInterpolatedStringHandler

**錯誤訊息：**

```
[CodeModRuntime] 加载失败
System.TypeLoadException: Could not resolve type with token 01000011 from typeref
(expected class 'System.Runtime.CompilerServices.DefaultInterpolatedStringHandler'
in assembly 'System.Runtime, Version=8.0.0.0, ...)
```

**原因：**  
程式碼 Mod 專案的目標框架設為 `net8.0`（或其他 .NET 6+），而 Unity 執行在 **Mono** 上，Mono 的相容層相當於 .NET Standard 2.1。  
C# 10 對 `net6.0+` 目標會自動把 `$"..."` 字串插值最佳化為使用 `DefaultInterpolatedStringHandler`，而這個型別不存在於 Unity 的 Mono 執行環境，因此 DLL 在載入時直接報錯。

**解決方法：**  
將 `.csproj` 的目標框架改為 `netstandard2.1`，語言版本降為 `9`，並移除 `<ImplicitUsings>`：

```xml
<!-- 修改前（錯誤） -->
<PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <LangVersion>10</LangVersion>
    <ImplicitUsings>enable</ImplicitUsings>
</PropertyGroup>

<!-- 修改後（正確） -->
<PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>9</LangVersion>
</PropertyGroup>
```

重新編譯後，DLL 就會與 Unity Mono 完全相容。

---

## 8. 免責聲明

本遊戲允許玩家透過 Mod 擴充內容，但不保證所有 Mod 之間完全相容喔~  

程式碼 Mod 本質上會執行第三方程式碼，請只安裝你信任來源的 Mod~
