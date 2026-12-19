# **暖阳割草牧场 — 团结引擎（Tuanjie）小游戏首发与出海技术架构文档**

关联数值配置总表：[暖阳割草牧场 — 5关卡数值平衡与7日经济模型](https://docs.google.com/spreadsheets/d/1BmMsHJcVbcbA9UTbf8ecKKKPmTyXuHI376WI9eklT-o/edit)

# **1\. 引擎选型与移动端性能基线**

## **1.1 引擎与管线配置**

* **推荐版本**：团结引擎（Tuanjie Engine 1.x LTS）+ URP (Universal Render Pipeline) Mobile Forward Renderer。  
* **平台架构与管线配置**：一阶段利用团结引擎原生内置的 Weixin Mini Game / Douyin Mini Game 导出目标与 WASM 代码分包能力；二阶段出海直接切回 Android / iOS 原生打包。  
* **管线关键参数**：  
  * SRP Batcher：强制开启。  
  * Shadow Distance：35m – 45m（视关卡视距动态调整）。  
  * Cascade Count：1 Cascade（移动端平地场景禁用多级阴影级联）。  
  * Anti-aliasing：FXAA 或 Off（依靠高 DPI 屏抹平锯齿）。

## **1.2 画幅适配与交互规范**

* **默认分辨率**：1080×1920（竖屏单手模式），逻辑坐标参考 9:16。  
* **Safe Area 适配**：UI 根节点挂载 Safe Area Adapter，顶部留出刘海/挖孔区，底部留出手势条避让区。  
* **横屏兼容**：Camera Viewport 锁定 45° 俯视角，当检测到横屏设备（如 Tablet）时，按 Width-Matching 动态调整 Camera Field of View，保持单屏可见视野一致。

## **1.3 性能指标红线（Target Benchmarks）**

| 性能指标项 | 中端机指标 (如 SD 778G / Dimensity 900\) | 低端机指标 (如 SD 665 / Helio P60 / iOS 微信端) |
| :---- | :---- | :---- |
| **Target FPS** | 60 FPS 稳定运行 | ≥ 45 FPS（允许局部 Drop 至 30） |
| **DrawCalls (Batches)** | ≤ 50 | ≤ 50 |
| **草簇数量上限** | 3,000 – 3,500 簇 | 2,000 – 3,500 簇 |
| **运行时内存 (防 OOM)** | ≤ 300 MB（纹理统一 ASTC 6x6/8x8） | ≤ 300 MB（防止 iOS 微信客户端闪退） |
| **代码首包 (WASM)** | ≤ 4 MB（WASM 分包 \+ Managed Stripping High） | ≤ 4 MB |
| **首启资源 / CDN 分包** | 首启资源 ≤ 15–20 MB，第 2–5 关通过 Auto Streaming / Addressables 边玩边下 |  |

## **1.4 推荐第三方插件栈**

* **DOTween Pro**：用于 UI 弹跳、金币飞入、刀盘挤压变形等非物理 Tweening 反馈。  
* **Cinemachine**：搭建斜 45° 俯视跟随相机，集成 Impulse Source 实现割草/击碎硬草时的微震震屏。  
* **UniTask**：替代 Coroutine 实现无 GC 的异步逻辑与状态机控制。  
* **Addressables**：资源异步加载、分包与按需热更新。  
* **TextMeshPro**：全界面矢量字体渲染，支持 SDF 描边与动态发光效果。  
* **Unity AI Navigation (NavMeshSurface)**：运行时烘培与烘培导航网格，支持烘培桥梁与障碍物擦除 (Carving)。

---

# **2\. 工程目录结构与核心架构解耦**

## **2.1 资产与代码目录规范 (`Assets/_Project/`)**

```
Assets/_Project/
├── Art/
│   ├── Materials/       # 场景、角色、草地共享材质
│   ├── Models/          # 刀盘、拖车、建筑、动物 FBX 资源
│   ├── Shaders/         # 自定义 URP Shader (GrassInstanced.shader, GroundUV.shader)
│   └── VFX/             # 草屑粒子、金币飞散、爆香精特效
├── Audio/               # SFX、BGM 音频文件
├── Configs/
│   ├── CSV/             # 关联数值表导出的一级数据表
│   └── ScriptableObjects/ # 数据驱动生成的SO资源文件
├── Prefabs/
│   ├── Entities/        # 玩家、割草机、顾客、搬运工
│   ├── World/           # 机器、加工坊、货架、传送带
│   └── UI/              # 窗口、HUD、广告弹窗、气泡
├── Scenes/
│   ├── Boot.unity       # 全局初始化与资源加载入口
│   └── Stage_01.unity ~ Stage_05.unity # 5大关卡场景
└── Scripts/
    ├── Core/            # 框架层 (Boot, EventBus, Pool, Save, Audio)
    ├── Config/          # 自动化生成的配置结构体与 SO 定义
    ├── Gameplay/
    │   ├── Player/      # 玩家控制器、刀盘碰撞逻辑
    │   ├── Mowing/      # GrassFieldGrid, GrassInstancedRenderer
    │   ├── Ranch/       # 食槽、动物产出、堆叠背篓
    │   ├── Market/      # 收银台、顾客 AI、货架管理
    │   └── Automation/  # 搬运工 AI、无人机、传送带 Spline
    ├── Monetization/    # AdPlacementManager, IAdService 封装
    └── UI/              # UI 框架控制器与 View 绑定
```

## **2.2 核心服务解耦设计**

1. **Boot 初始化架构**：`Boot.unity` 作为唯一入口，负责初始化 `SaveService` \-\> `ConfigManager` \-\> `PoolManager` \-\> `AdService`，完成后通过 Addressables 异步切入目标关卡。  
2. **轻量级 EventBus**：基于泛型 Type-Based 的事件总线，零 GC 传递游戏内事件（如 `OnGrassCutEvent`、`OnCoinCollectedEvent`）。  
3. **PoolManager**：通用对象池，预热所有高频掉落物（草卷、牛奶、金币、颗粒粒子），避免运行期 `Instantiate`/`Destroy`。  
4. **SaveService**：数据持久化单例，内存中维护全量数据，采用异步分帧 JSON 序列化写入本地，带 XOR 轻量加密。  
5. **IAdService**：广告业务接口化，解耦底层具体 SDK（AppLovin/TopOn/Gromore），允许在 Editor 环境下使用 Mock 实现无缝调试。

---

# **3\. 核心技术攻坚：万级 3D 草叶、草地 HP 与 60fps 切割**

## **3.1 核心设计铁律**

* **小游戏 WebGL 兼容性**：微信与抖音小游戏 WebGL 环境不支持 ComputeShader。本架构采用的「C\# 扁平数组 O(1) 切割 \+ Graphics.DrawMeshInstanced」方案天然 100% 兼容 WebGL 2.0，建议单批实例控制在 511–1023 簇以确保低端机兼容。

**严禁为每一株草创建 GameObject 或挂载 Collider。** 全场草地采用「扁平逻辑网格 (GrassFieldGrid) \+ 数学包围盒碰撞 (AABB/Circle) \+ GPU Instancing (Graphics.DrawMeshInstanced)」架构。

## **3.2 逻辑层 GrassFieldGrid 架构**

草场按 `0.4m × 0.4m` 的分辨率划分为网格。存储为连续的一维 `GrassCell[]` 数组，极致利用 CPU 缓存行（L1/L2 Cache）。

```
using System.Runtime.InteropServices;
using UnityEngine;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct GrassCell
{
    public Vector3 WorldPos;    // 3D 物理空间坐标 (12 bytes)
    public float Height;        // 当前高度: 0.0 ~ 1.0 (4 bytes)
    public byte Hp;             // 当前血量: 0 ~ MaxHp (1 byte)
    public byte MaxHp;          // 最大血量 (1 byte)
    public float HitCooldown;   // 受击冷却 (4 bytes)
    public float HitFlash;      // 受击闪白透明度 (4 bytes)
    public float WindPhase;     // 风摆随机相位 (4 bytes)
    public bool IsGoldenBoss;   // 是否黄金巨草 (1 byte)
}
```

### **切割检测算法逻辑 (C\# 骨架)**

```
public class GrassFieldGrid : MonoBehaviour
{
    private GrassCell[] _cells;
    private int _gridWidth;
    private int _gridHeight;
    private float _cellSize = 0.4f;
    private Vector3 _originPos;

    public void TryCutArea(Vector3 cutterPos, float cutterRadius, byte damage, out int cutCount, out int goldenCutCount)
    {
        cutCount = 0;
        goldenCutCount = 0;

        // 1. 计算刀盘在网格中的 AABB 索引范围
        int minX = Mathf.Clamp(Mathf.FloorToInt((cutterPos.x - cutterRadius - _originPos.x) / _cellSize), 0, _gridWidth - 1);
        int maxX = Mathf.Clamp(Mathf.FloorToInt((cutterPos.x + cutterRadius - _originPos.x) / _cellSize), 0, _gridWidth - 1);
        int minZ = Mathf.Clamp(Mathf.FloorToInt((cutterPos.z - cutterRadius - _originPos.z) / _cellSize), 0, _gridHeight - 1);
        int maxZ = Mathf.Clamp(Mathf.FloorToInt((cutterPos.z + cutterRadius - _originPos.z) / _cellSize), 0, _gridHeight - 1);

        float sqrRadius = cutterRadius * cutterRadius;

        // 2. 仅遍历 AABB 覆盖的 9-36 个格子 (O(1) 物理复杂度)
        for (int z = minZ; z <= maxZ; z++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                int index = z * _gridWidth + x;
                ref GrassCell cell = ref _cells[index];

                if (cell.Hp == 0 || cell.HitCooldown > 0f) continue;

                // 圆形距离判定
                float dx = cell.WorldPos.x - cutterPos.x;
                float dz = cell.WorldPos.z - cutterPos.z;
                if ((dx * dx + dz * dz) <= sqrRadius)
                {
                    // 扣减 HP 并更新 Height 缩放
                    if (cell.Hp > damage)
                    {
                        cell.Hp -= damage;
                        cell.HitCooldown = 0.22s; // 阻尼冷却
                        cell.HitFlash = 1.0f;
                    }
                    else
                    {
                        cell.Hp = 0;
                        cell.HitFlash = 0f;
                        if (cell.IsGoldenBoss) goldenCutCount++;
                        else cutCount++;
                    }
                    
                    cell.Height = (float)cell.Hp / cell.MaxHp;
                }
            }
        }
    }
}
```

## **3.3 渲染层 GrassInstancedRenderer**

* 使用 `Graphics.DrawMeshInstanced` API，每 1,023 簇草为一批次打包提交。  
* 动态构建 `Matrix4x4[]` 存储渲染位置，使用 `MaterialPropertyBlock` 批量传入每株草的属性变量：`Vector4(Height, HitFlash, WindPhase, IsGolden)`。  
* 场景中 4,000 簇草仅产生 **4 个 DrawCall**。

```
// URP Custom Grass Shader (Vertex Stage Core)
struct Attributes
{
    float4 positionOS : POSITION;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    float4 customParams : TEXCOORD1; // x: Height, y: HitFlash, z: WindPhase, w: IsGolden
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

UNITY_INSTANCING_BUFFER_START(Props)
    UNITY_DEFINE_INSTANCED_PROP(float4, _GrassCustomParams)
UNITY_INSTANCING_BUFFER_END(Props)

Varyings vert(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    float4 customParams = UNITY_ACCESS_INSTANCED_PROP(Props, _GrassCustomParams);
    float heightScale = customParams.x;
    float hitFlash = customParams.y;
    float windPhase = customParams.z;

    float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);

    // 1. 根据 Height 分阶变矮 (以顶点 Y 轴方向进行缩放)
    worldPos.y *= heightScale;

    // 2. 顶点风吹摆动 (仅作用于草尖 Y > 0.2 的顶点)
    if (input.positionOS.y > 0.2)
    {
        float wave = sin(_Time.y * 3.0 + windPhase) * 0.12 * heightScale;
        worldPos.x += wave;
    }

    output.positionCS = TransformWorldToHClip(worldPos);
    output.uv = input.uv;
    output.customParams = customParams;
    return output;
}

half4 frag(Varyings input) : SV_Target
{
    half4 albedo = tex2D(_MainTex, input.uv);
    // 3. 受击闪白 (HitFlash 混合白色)
    albedo.rgb = lerp(albedo.rgb, half3(1, 1, 1), input.customParams.y * 0.7);
    return albedo;
}
```

## **3.4 分帧再生算法 (Cpu Load Leveling)**

为了避免所有草地在同一帧计算再生导致的 CPU 尖峰，网格分帧更新：

* 将全场 `GrassCell[]` 划分为 4 个 Slice。  
* 每帧仅更新 `Slice[FrameCount % 4]` 的再生计时器。  
* 再生速率公式：\$\\text{RegrowRate} \\times \\text{SprinklerMultiplier} \\times \\text{SunRainMultiplier}\$。

---

# **4\. 动态堆叠、对象池与 5 关特殊地形实现**

## **4.1 零 GC 对象池 (PoolManager)**

全局采用 `GenericObjectPool<T>`，在游戏启动阶段按参数完成预热。

```
public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance { get; private set; }
    private Dictionary<string, Queue<GameObject>> _pools = new Dictionary<string, Queue<GameObject>>();

    public void Prewarm(string prefabId, GameObject prefab, int count)
    {
        if (!_pools.ContainsKey(prefabId)) _pools[prefabId] = new Queue<GameObject>();
        for (int i = 0; i < count; i++)
        {
            GameObject obj = Instantiate(prefab, transform);
            obj.SetActive(false);
            _pools[prefabId].Enqueue(obj);
        }
    }

    public GameObject Spawn(string prefabId, Vector3 position, Quaternion rotation)
    {
        if (_pools.TryGetValue(prefabId, out var queue) && queue.Count > 0)
        {
            GameObject obj = queue.Dequeue();
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            return obj;
        }
        return null; // 可拓展自动扩容逻辑
    }

    public void Despawn(string prefabId, GameObject obj)
    {
        obj.SetActive(false);
        obj.transform.SetParent(transform);
        _pools[prefabId].Enqueue(obj);
    }
}
```

## **4.2 物理/非物理弹性堆叠 (StackCarrier)**

拖车与玩家背篓中的货物（草卷/农产品）**严禁使用 Rigidbody/FixedJoint**。使用按高度递增的延迟插值算法实现物理摇晃感：

```
public class StackCarrier : MonoBehaviour
{
    public Transform stackAnchor;
    private List<Transform> _items = new List<Transform>();
    public float followSpeed = 18.0f;
    public float swayIntensity = 0.05f;

    void LateUpdate()
    {
        Vector3 targetPos = stackAnchor.position;
        Quaternion targetRot = stackAnchor.rotation;

        for (int i = 0; i < _items.Count; i++)
        {
            // 随高度增加，增加位置延迟与旋转偏移
            float heightOffset = i * 0.35f;
            Vector3 idealPos = targetPos + Vector3.up * heightOffset;
            
            // 加入转弯时的惯性摇晃
            float swayX = Mathf.Sin(Time.time * 5f + i) * swayIntensity * i;
            idealPos.x += swayX;

            _items[i].position = Vector3.Lerp(_items[i].position, idealPos, Time.deltaTime * followSpeed);
            _items[i].rotation = Quaternion.Slerp(_items[i].rotation, targetRot, Time.deltaTime * followSpeed);

            targetPos = _items[i].position;
        }
    }
}
```

* **自动装卸动画**：每 0.08s 触发一个物品入池/出池，使用 DOTween `DOPath` 计算三阶贝塞尔曲线抛物线飞入目的地。

## **4.3 5 大关卡地形机制 Unity 实现方案**

| 关卡编号与名称 | 地形核心机制 | Unity 关键技术实现方案 |
| :---- | :---- | :---- |
| **第 1 关：黄金三角平地** | 基础平地、虚线解锁区域 | 单张静态 `NavMeshSurface` 烘培；地面解锁框采用自定义 UV 滚动虚线 Shader，踩点填充度从 0 到 100% 动态变化。 |
| **第 2 关：厚草阻尼 \+ 十字工坊** | 厚草切割阻尼、多槽位复合加工 | 割草机进入厚草区触发 `hitThickGrass`，调用玩家控制器的 `SpeedModifier` 乘 0.72（持续 0.14s）；加工坊继承 `BaseFactory` 包含 InputSlotA/B 两个触发器。 |
| **第 3 关：双层高台 \+ 传送带** | 双层地形、高台传送带、定时列车 | 上下层斜坡统一烘培 NavMesh；传送带采用 Spline 路径，挂载物 `Transform` 沿着 `SplineAnimate` 组件移动；定时列车使用 DOTween 路径动画驱动，附带 `NavMeshObstacle` 动态打断 AI。 |
| **第 4 关：造桥群岛 \+ 无人机** | 水域阻隔造桥、自动化无人机 | 水域配置为不可行走区；未解锁的木桥预设 `NavMeshObstacle` (Carve=true)，踩点完成后将 Carve 关闭开放通行；无人机运行于 \$Y=2.5\\text{m}\$ 独立平面，直接调用 `GrassFieldGrid.TryCutArea`。 |
| **第 5 关：5 扇区 \+ 自动化一键收** | 放射状大地图、一键批量吸钱 | 地图按扇区裁剪，对视野外扇区的草地降低逻辑 Refresh 频率（每 0.5s 更新一次）；一键收钱时遍历 `CoinPile` 列表，使用 `DOVirtual.Float` 批量磁吸飞入玩家账户。 |

---

# **5\. 纯 IAA 手游广告架构（40 个激励视频点位）**

## **5.1 聚合 SDK 架构设计**

业务层采用 `IAdService` 抽象接口。一阶段直接对接微信小游戏（`wx.createRewardedVideoAd`）与抖音小游戏（`tt.createRewardedVideoAd`）原生广告接口；二阶段出海无缝切换 AppLovin MAX，业务层代码无需改动：

```
public interface IAdService
{
    void Initialize(Action onInitialized);
    bool IsRewardedReady(string placementId);
    void ShowRewarded(string placementId, Action onSuccess, Action onFailed);
    void ShowInterstitial(string placementId, Action onClosed);
}
```

## **5.2 配置驱动 (AdPlacementConfigSO)**

## **5.3 平台免费回流与裂变入口**

* **抖音小游戏生态**：接入「侧边栏复访领徽章/金币」提升用户回流率；接入「录屏分享割草爽感视频领神车试驾」实现高吸睛度自传播裂变。  
* **微信小游戏生态**：接入「好友分享领双倍离线收益」促进社交扩散；接入「添加到我的小程序领奖」建立快捷入口回流。

导入数值表《IAA激励广告点位(40个)》，生成 `AdPlacementConfigSO` 数据资产：p  
\[CreateAssetMenu(fileName \= "AdPlacementConfig", menuName \= "Configs/AdPlacement")\]  
public class AdPlacementConfigSO : ScriptableObject  
{  
\[System.Serializable\]  
public struct PlacementData  
{  
public string PlacementId;   // 点位 ID (如 RV\_01)  
public float CooldownSeconds;// 冷却时间 (s)  
public int DailyCap;         // 每日观看上限  
public string TriggerCondition; // 触发门槛说明  
}

```
public List<PlacementData> placements
```

;  
}

````

### 5.3 广告防疲劳与触发控制 (AdPlacementManager)
* **同屏限制**：主界面/场景中同屏最多只允许挂载 **2 个** 带有广告气泡的提示框（按点位优先级排序）。
* **新手保护**：玩家首次进入游戏的前 5 分钟（`Time.time < 300s`）强制禁用任何插屏广告 (Interstitial)。
* **插屏重置**：玩家完整观看任意激励视频 (RV) 后，插屏广告计时器 `interstitialTimer` 自动清零重置。

### 5.4 商业化关键埋点规范

| 事件名称 (Event ID) | 触发时机 | 关键参数 (Params) | 调优与分析用途 |
| :--- | :--- | :--- | :--- |
| `rv_opportunity` | 广告入口图标在 UI/场景中暴露给玩家 | `placement_id`, `stage_id`, `player_coins` | 评估点位的可见度与曝光效率。 |
| `rv_click` | 玩家点击"看广告"按钮 | `placement_id`, `stage_id` | 计算点位的转化点击率（CTR = Click / Opportunity）。 |
| `rv_complete` | 激励视频播放完毕，发放奖励 | `placement_id`, `reward_type`, `reward_amount` | 计算完播率（Completion Rate）及广告收益（eCPM）贡献。 |
| `stage_progress` | 关卡进度解锁或主要建筑升阶 | `stage_id`, `unlocked_zone`, `total_play_time` | 分析玩家进度与广告点位消耗的拟合曲线（瓶颈期定位）。 |

---

## 6. 存档架构与离线收益系统

### 6.1 存档结构设计
采用全局持久存档 (`GlobalSaveData`) 与单关卡快照 (`StageSaveData`) 分离的设计：

```csharp
[System.Serializable]
public class GlobalSaveData
{
    public double coins;                    // 全局代币
    public int badges;                      // 牧场勋章
    public int blessingLv;                  // 丰收祝福等级
    public int atkLv;                       // 刀具攻击力等级
    public int tractorTier;                 // 载具阶级
    public List<int> unlockedStages;        // 已解锁关卡列表 [1, 2, 3]
    public List<string> unlockedSkins;      // 已解锁皮肤
    public int totalRvWatched;              // 累计观看 RV 次数
    public long lastQuitUtcTicks;           // 离线时间戳 (UTC Ticks)
}

[System.Serializable]
public class StageSaveData
{
    public int stageId;
    public List<string> unlockedZones;      // 场景中已解锁的区块 ID
    public List<int> buildingLevels;        // 建筑升级序列
}
````

## **6.2 自动序列化与落盘时机**

* **保存触发点**：玩家升级属性、解锁新区域、完成大订单、观看完毕 RV 及触发 `OnApplicationPause(true)` / `OnApplicationQuit()` 时自动触发。  
* **平台适配与安全性**：适配微信/抖音小游戏持久化存储（微信 `wx.getFileSystemManager()` / 云存档 API，避免清理微信缓存导致丢失数据）；内存中预留多语言文本表结构以备二阶段出海。

## **6.3 离线收益计算模型**

1. **离线时长计算**：\$\\Delta T \= \\min(\\text{CurrentUtcTime} \- \\text{lastQuitUtcTicks}, 4 \\text{ Hours})\$。  
2. **收益速率**：计算所有已解锁老关卡的自动分红速率总和（老农场自动化挂机产出 \$\\text{Rate}\_{\\text{total}}\$）。  
3. **结算逻辑**：  
   \$\$\\text{BaseReward} \= \\Delta T \\times \\text{Rate}\_{\\text{total}}\$\$  
4. **弹窗互动**：进入游戏弹窗显示离线收益，提供两个按钮：  
   * **\[直接领取\]**：获得 \$1\\times \\text{BaseReward}\$。  
   * **\[看广告领 3 倍\]**：触发广告点位 **RV-37**，成功观看后发放 \$3\\times \\text{BaseReward}\$。

---

# **7\. Sprint 1（第 1 周）Unity 开工 7 日推进清单**

```
Day 1: 项目基础工程搭建与小游戏平台环境
├── [Task 1] 创建团结引擎 (Tuanjie 1.x LTS) URP 小游戏工程，导入 UniTask, DOTween, Cinemachine。
├── [Task 2] 配置团结引擎小游戏构建选项（开启 WASM 分包、Managed Stripping High、1080x1920 竖屏 Safe Area）。
└── [Task 3] 搭建主玩家 Controller、单手虚拟摇杆 (UI Joystick) 与 Cinemachine 斜 45° 相机跟随。

Day 2: 割草底层核心 (GrassFieldGrid & WebGL Shader)
├── [Task 1] 编写 GrassCell 数据结构与 GrassFieldGrid 网格生成器。
├── [Task 2] 实现 GrassInstanced.shader (URP batch, 顶点风吹摆动, Y 轴高度缩放, 受击闪白)。
├── [Task 3] 实现 TryCutArea O(1) 零碰撞切割算法，完成 3,000 簇草同屏 60 FPS 小游戏真机压测。
└── [Task 4] 完成草地 HP 分阶变矮与 Block 阻尼回弹反馈。

Day 3: 对象池与弹性堆叠系统
├── [Task 1] 实现 PoolManager 通用对象池，预热草卷、牛奶、金币、颗粒粒子。
├── [Task 2] 实现 StackCarrier 延迟插值与惯性摇晃算法（背篓/拖车货物堆叠）。
└── [Task 3] 完成"割草 -> 生成草卷 -> 拖车堆叠 -> 食槽投喂 -> 绵羊/奶牛产出"游戏性闭环。

Day 4: 导航、集市与顾客 AI
├── [Task 1] 场景烘培 NavMeshSurface，实现简单的顾客与买家 AI 寻路状态机。
├── [Task 2] 搭建集市货架与收银台，实现货物自动搬运与放货逻辑。
└── [Task 3] 实现顾客排队购买、结账出货与金币飞散磁吸动画。

Day 5: 解锁机制、配置导入与小游戏存档
├── [Task 1] 实现地面踩点解锁框（UV 滚动虚线 Shader + 持续站立扣除金币进度）。
├── [Task 2] 编写 Editor 工具：解析 CSV 数据表并自动生成 ScriptableObject 配置文件。
├── [Task 3] 接入刀片攻击力升级、载具换装效果。
└── [Task 4] 完成小游戏文件系统 SaveService（微信/抖音云存档 & 防丢失）序列化与反序列化测试。

Day 6: 高级工厂与大订单逻辑
├── [Task 1] 搭建织布/奶酪加工坊（多输入槽位与产出消耗逻辑）。
├── [Task 2] 实现搬运工 AI 与自动化收银员逻辑。
├── [Task 3] 实现批发货车大订单倒计时与满载发车结算逻辑。
└── [Task 4] 加入黄金巨草 (Golden Boss Grass) 及其触发的割草 Fever State 特效与音效。

Day 7: 平台 API 接入与 Sprint 1 小游戏交付验收
├── [Task 1] 实现 IAdService 对接微信 (wx.createRewardedVideoAd) / 抖音 (tt.createRewardedVideoAd) 原生接口。
├── [Task 2] 跑通抖微平台侧边栏复访、录屏分享、好友裂变与离线 3 倍收益点位。
├── [Task 3] 接入离线收益弹窗与小游戏本地/云端存储。
└── [Task 4] 打包微信/抖音小游戏真机预览版，重点验收代码首包 (≤ 4 MB) 与 iOS 微信运行时内存 (≤ 300 MB)，完成 Sprint 1 验收。
```

