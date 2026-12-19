# Cozy-mow-ranch — Sprint 1 (Day 1–Day 2) URP 白盒接入指南

适用环境：**Tuanjie Engine 1.11.1 (`2022.3.62t18`)** + **URP Mobile**（目标平台：抖小 / 微小 WebGL 2.0）

## 1. 解压位置
将本压缩包直接解压到你的本地仓库根目录 `D:\Project\tuanjie\Cozy-mow-ranch\`（与现有的 `Project/` 同级合并）：
- `.gitignore` 会落在仓库根目录
- 所有脚本与 Shader 会落在 `Project/Assets/_Game/`

## 2. 安装并启用 URP（2 分钟）
1. 用团结引擎 `1.11.1` 打开 `D:\Project\tuanjie\Cozy-mow-ranch\Project`。
2. 打开 `Window -> Package Manager`，左上角切换到 **Unity Registry**，搜索并安装 **Universal RP** (`com.unity.render-pipelines.universal`)。
3. 在 `Assets/_Game/Settings` 右键 `Create -> Rendering -> URP Asset (with Universal Renderer)`，命名为 `CozyMow_URP_Mobile`。
4. 推荐移动端/小游戏配置（选中 `CozyMow_URP_Mobile`）：
   - **Depth Texture / Opaque Texture**：关闭（省小游戏显存与带宽）
   - **HDR**：关闭
   - **MSAA**：`2x`（中低端机可切 `Disabled`）
   - **Main Light Shadows**：开启，Shadow Resolution `1024`，Shadow Distance `45`，Cascades `1`
5. 打开 `Edit -> Project Settings -> Graphics`，把 **Scriptable Render Pipeline Settings** 设为 `CozyMow_URP_Mobile`；同时在 `Quality` 面板里也将其指定为默认管线。

## 3. 一键生成第 1 关白盒并运行（10 秒）
1. 等待脚本编译完成（Console 无报错）。
2. 点击顶部菜单：**`CozyMow -> Build Stage 1 Whitebox Scene`**。
3. 工具会自动在当前场景生成：
   - 暖阳定向光与 3/4 俯视跟随相机（`CozyCameraFollow`）
   - 2,400 株零 GameObject / 零 Collider 的 GPU Instancing 草地（`GrassFieldGrid` + `GrassInstancedRenderer` + `GrassInstancedURP.shader`）
   - 红色低模割草车（`MowerController`，支持 **WASD/方向键** 与 **鼠标/触屏虚拟摇杆**）
   - 3 个基础动物围栏（自动卸草 → 产出金币）、红谷仓与升级踏板（升级刀片攻击力 / 割草半径 / 车速）
4. 点击 **Play** 即可开割，验证手感、草地血量分层（绿草 HP=1、紫薰衣草 HP=3）与基础经济循环。

## 4. 下一步建议（Day 3–Day 5）
- 导入低模资源包后，只需替换 `GrassInstancedRenderer.grassMesh` 与白盒占位网格，所有核心逻辑和 Shader 均无需重写。
- 建议移除 `Package Manager` 中未使用的 `Visual Scripting` 和 `Version Control (collab-proxy)` 以减小后续小游戏 WASM 首包体积。
