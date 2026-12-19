# 团结引擎小游戏技术规范与检查清单

> 权威技术文档：[暖阳割草牧场 — 团结引擎（Tuanjie）小游戏首发与出海技术架构文档 (Google Doc)](https://docs.google.com/document/d/19fvUfV-0fmqQYtfDVa1BniyhUp_7SCxgmXcrgEDJpqM/edit?usp=drivesdk&ouid=101709926883441160615)

## 1. 工程环境锁定
- **引擎版本**：Tuanjie Engine `1.11.1`（`2022.3.62t18`）
- **渲染管线**：URP Mobile（`com.unity.render-pipelines.universal`）
- **输入系统**：Legacy Input Manager（`UnityEngine.Input`），**禁止**引入 `UnityEngine.InputSystem`
- **白盒期 Build Target**：保持 **Windows Standalone**（规避未修复微信小游戏模块时的 `node.exe` 缺失报错）

## 2. WebGL 2.0 / 小游戏性能红线
- [ ] **WASM 代码包体**：`<= 4 MB`（开发后期移除未使用的 `com.unity.visualscripting` 与 `com.unity.collab-proxy`）
- [ ] **首包资源体积**：`<= 15–20 MB`（纹理 ASTC 6×6 或 8×8）
- [ ] **运行时内存**：`<= 300 MB`（规避 iOS 微信小游戏 OOM 闪退）
- [ ] **草地渲染**：`2,000–3,500` 株纯数据网格 + `Graphics.DrawMeshInstanced`（单批 `<= 1023`，`0 B GC Alloc`）；严禁单株 GameObject/Collider，严禁 ComputeShader
- [ ] **URP Mobile 设置**：关闭 Depth Texture / Opaque Texture / HDR；主光 1 Cascade、1024 分辨率、阴影距离 45
- [ ] **UI / UGUI 多分辨率适配（铁律）**：`CanvasScaler` (`1080×1920`, `Scale With Screen Size`) + `SafeArea`（含微信/抖音胶囊安全区）+ 弹窗锚点拉伸防窄屏左右裁切 + 文本防溢出 + 3D 世界投影标签严格位于模态弹窗层之下（必测 `9:16`、`20:9`、`3:4`）
- [ ] **Meshy 模型与动作坐标系（铁律）**：静态 FBX 必须外包 `(0,0,0)` Root 且子网格旋转用 `Euler(0, yaw, 0) * fbx.localRotation` 乘算（禁直接覆写）、动物/载具对齐 `+Z`、Pivot 归底 `y = 0` 防陷地；Humanoid 动画统一复用母体 `Avatar`；头/手骨骼挂件必须世界空间摆正缩放后再 `SetParent(bone, true)` 抵消骨骼局部倾角

## 3. 代码目录与规范（`Project/Assets/_Game/Scripts/`）
统一使用命名空间 `CozyMowRanch`：
- `Core/`：配置 SO（`GameConfigSO`、`StageConfigSO`）、全局入口与通用工具
- `Grass/`：`GrassFieldGrid`、`GrassInstancedRenderer`
- `Mower/`：`MowerController`、`CozyCameraFollow`
- `Loop/`：主循环与状态机
- `Economy/`：`EconomyManager`、货币、升级倍率与老牧场分红
- `Ranch/`：`AnimalPenController`、`ProcessorBuilding`、`MarketStall`、`WholesaleVehicle`
- `UI/`：竖屏 `9:16` 安全区胶囊 HUD
- `Save/`：`JsonUtility` 本地存档与小游戏云存档适配器
- `Ads/`：`IAdService`（Editor Mock / 抖小 / 微小 / AppLovin MAX）
- `MiniGames/`：草坪修剪挑战、地鼠追逐、温泉 Buff、割草无人机
- `Editor/`：编辑器工具（严格包裹 `#if UNITY_EDITOR`）

## 4. 接管初期必查项（来自 `agent.md` §5）
- [ ] 核查 `Project/Packages/manifest.json` 已安装 `com.unity.render-pipelines.universal`
- [ ] 核查 `GraphicsSettings.asset` 与 `QualitySettings.asset` 绑定同一 URP Asset（`Project/Assets/_Game/Settings/CozyMow_URP_Mobile`）
- [ ] 修正 `WhiteboxSceneBuilder.cs` 中 `GrassClippingFX` 粒子材质为 `Universal Render Pipeline/Particles/Unlit`，并自动修复 `shader == null` 的 `.mat`
- [ ] 保持根目录 `.gitignore` 生效，避免提交 `Logs/`、`UserSettings/`、`*.sln`、`*.csproj`
