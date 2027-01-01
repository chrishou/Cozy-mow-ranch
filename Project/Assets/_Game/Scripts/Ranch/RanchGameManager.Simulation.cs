using System;
using System.Collections.Generic;
using UnityEngine;
using CozyRanch;

namespace CozyMowRanch
{
    public class PenRuntime
    {
        public string key;
        public string name;
        public string animalIcon;
        public ProductType rawProduct;
        public string machineKey;
        public PenItemConfig cfg;
        public PenPipeLayout layout;
        public Vector3 centerPos;
        public Vector3 troughPos;
        public Vector3 managePadPos;
        public Vector3 troughPadPos;
        public bool unlocked;
        public int level;
        public int troughLv;
        public float troughGrass;
        public float dropHold;
        public float fertilizerBoostLeft; // V9.1 清理粪便触发的加速肥料 Buff（产速×1.6）
        public int qtyLv = 1;
        public readonly List<AnimalRuntime> animals = new List<AnimalRuntime>(8);
        public readonly List<WorldToken> groundEggs = new List<WorldToken>(16);
        public readonly List<WorldToken> poops = new List<WorldToken>(12);
        /// <summary>围栏内禁入障碍投影矩形（世界 XZ 平面，Rect.x=世界x，Rect.y=世界z），升级时实时重建：东侧食槽 + 鸡舍/棚屋。</summary>
        public readonly List<Rect> obstacleRects = new List<Rect>(4);
    }

    public class AnimalRuntime
    {
        public Vector3 pos;
        public Vector3 targetPos;
        public float yawDeg;
        public string state = "hungry"; // hungry, producing, ready, sick
        public float cd;
        public float sickTimer = 220f;
        public float roamTimer = 2f;
        public float healProgress;
        public bool beingHealed;
        // 任务二 防卡死检测：想动却动不了时中断目标并短暂 Idle 后重选空旷点
        public float stuckCheckTimer;
        public Vector3 lastStuckPos;
        public float idleUntil;
        public Transform visual;
        public Vector3 baseScale = Vector3.one;
        public Transform shadowVisual;
        public Vector3 shadowBaseLocalScale = Vector3.one;
        public Transform woolShell;
        public Vector3 woolBaseScale;
        public Animator anim;
        public bool animParamsCached;
        public bool hasAnimIsMoving;
        public bool hasAnimIsEating;
    }

    public class MachineRuntime
    {
        public string key;
        public string penKey;
        public string name;
        public ProductType inProd;
        public ProductType outProd;
        public MachineConfig cfg;
        public Vector3 pos;
        public Vector3 upgPadPos;
        public Vector3 outPilePos;
        public bool unlocked;
        public int level = 1;
        public int inBuf;
        public int outBuf;
        public float timer;
        public bool overclocked;
        public float dropHold;
        public float outHold;
        public Transform pileVisual;
    }

    public class ShelfRuntime
    {
        public int id;
        public Vector3 pos;
        public int unlockCost;
        public bool unlocked;
        public float dropHold;
        public readonly List<ProductType> items = new List<ProductType>(16);
    }

    public class HelperGroupRuntime
    {
        public string roleId;
        public HelperRoleConfig cfg;
        public int count;
        public int speedLv = 1;
        public readonly List<HelperUnitRuntime> units = new List<HelperUnitRuntime>(3);
    }

    public class HelperUnitRuntime
    {
        public Vector3 pos;
        public string phase = "idle";
        public bool offMap;
        public bool carryingGrass;
        public bool carryingProd;
        public ProductType carryProd;
        public int carryAmt;
        public string carryRole;
        public string targetMachineKey;
        public string targetPenKey;
        public int targetTuftIdx = -1;
        public float attackCd;
        public bool isActivelyWorking; // 仅在真正站在目标前作业时为 true，走回草场/搬运途中绝不播作业动作
        public string speechText;
        public float speechTimer;
        public Transform visual;
        public Transform carryVisual; // 员工双手前方真实可见的青草堆或商品模型
        public int carryVisualCount = -1;
        public bool carryVisualIsGrass;
        public ProductType carryVisualProd;
        public CozyMeshyPlayerMotion motion;
        // 零 GC A* 寻路缓存
        public readonly List<Vector3> navPath = new List<Vector3>(16);
        public int navIdx;
        public Vector3 navGoal;
        public int navGridVersion = -1;
        public float navRepathTimer;
    }

    public class CustomerRuntime
    {
        public Vector3 pos;
        public Vector3 targetPos;
        public string state = "browsing"; // browsing, seeking, waiting, toCashier, checkout, leaving
        public float browseTimer;
        public ProductType wantProd;
        public int wantQty;
        public int gotQty;
        public int inFlightQty; // 正从货架抛物线飞入顾客手里的商品数量
        public float pickItemCd; // 逐件跳入间隔
        public float waitTimer;
        public bool angry;
        public bool checkedEnv;
        public bool droppedTrash; // 每名顾客进店仅允许判定 1 次丢垃圾（严格对齐 SSOT litter_chance_on_buy）
        public bool isTourist;
        public int queueSlotIdx = -1; // 分配后锁定的排队槽位序号，防止排队中来回换位
        public bool queueWaitRetried; // 队列已满时仅重试一次，避免无限等待
        public int browseShelfId = -1; // 货架前分散站位锁定的货架 ID
        public int browseSlotIdx = -1; // 货架前横排槽位（0..4 前排，5..8 后排错位）
        public int leaveStage; // 0=走出商店南门，1=沿街边人行道走离屏幕
        public Vector3 streetExitPos;
        public Transform visual;
        public Transform carryVisual; // 买到商品后垂直堆叠在顾客双手前方的真实模型根
        public int carryVisualCount = -1;
        public ProductType carryVisualProd;
        public CozyMeshyPlayerMotion motion;
        // 零 GC A* 寻路缓存
        public readonly List<Vector3> navPath = new List<Vector3>(16);
        public int navIdx;
        public Vector3 navGoal;
        public int navGridVersion = -1;
        public float navRepathTimer;
    }

    public class RaccoonRuntime
    {
        public Vector3 pos;
        public int hp;
        public int maxHp;
        public string state = "sneaking"; // sneaking, escaping, defeated
        public readonly List<ProductType> stolen = new List<ProductType>(4);
        public int targetLoot;
        public int targetShelfId = -1;
        public int lastShelfId = -1;
        public int exitStage; // 0=跑出商店南门，1=沿街边跑出屏幕
        public Vector3 streetExitPos;
        public float stealCd;
        public Transform visual;
        public Animator anim;
        public bool animParamsCached;
        public bool hasAnimSpeed;
        public bool hasAnimIsStealing;
        public bool hasAnimIsFleeing;
        // 零 GC A* 寻路缓存
        public readonly List<Vector3> navPath = new List<Vector3>(16);
        public int navIdx;
        public Vector3 navGoal;
        public int navGridVersion = -1;
        public float navRepathTimer;
    }

    public class PasserbyRuntime
    {
        public string type; // walk, bike, trike, car
        public int riders;
        public float speed;
        public Vector3 pos;
        public int dir; // +1 or -1
        public bool lured;
        public float stopTimer;
        public Transform visual;
    }

    public class WorldToken
    {
        public Vector3 pos;
        public int amount;
        public ProductType prod;
        public Transform visual;
    }

    public class FlyingDropRuntime
    {
        public Vector3 startPos;
        public Vector3 endPos;
        public System.Func<Vector3> liveEndGetter; // 动态追踪移动中的目标点（车斗草箱/背后木箱）
        public float t;
        public float dur;
        public Transform visual;
        public System.Action onArrive; // 落袋回调：数据在抵达时才 +1（严禁起飞即全交）
    }

    /// <summary>逐个抛物线提交流：每隔 interval 秒从起点投 1 件走 Arc 飞入目标，落袋时回调改数据并播递升音高。</summary>
    public class DeliveryStreamRuntime
    {
        public Vector3 from;
        public Vector3 to;
        public ProductType prod;
        public int remaining;
        public float interval;
        public float timer;
        public int landed;
        public int sent;
        public System.Func<Vector3> fromGetter; // 动态实时读取篮子/草堆顶部世界坐标，而非固定起点
        public System.Func<int, Vector3> toGetter; // 动态指定每件物品各自的目标空位（如货架下一个空格）
        public System.Action onLaunch; // 每件真正起飞时才扣除源库存（严禁起飞前瞬间清空草堆/背包！）
        public System.Action<int> onLanded; // (已落袋序号 0..) => 目标数据 +1
        // 区域离开取消机制：玩家离开 zoneCenter 超过 zoneRadius 时，立即停止发射并退回未发射数量
        public string zoneTag;
        public Vector3 zoneCenter;
        public float zoneRadius;
        public System.Action<int> onCancelRefund;
    }

    public class WholesaleOrderLine
    {
        public ProductType prod;
        public int req;
        public int got;
    }

    public class WholesaleOrderRuntime
    {
        public readonly List<WholesaleOrderLine> lines = new List<WholesaleOrderLine>(2);
        public float goldMult = 1.15f;
        public float gemMult = 1.5f;
    }

    public partial class RanchGameManager
    {
        // V9.1：严格渐进解锁 4 块草场（0 / 110 / 325 / 800G）+ 每块草场一次性开荒惊喜
        public readonly bool[] PlotsUnlocked = { true, false, false, false };
        public readonly bool[] PlotFirstMowClaimed = { false, false, false, false };
        public readonly List<PenRuntime> Pens = new List<PenRuntime>(3);
        public readonly List<MachineRuntime> Machines = new List<MachineRuntime>(3);
        public readonly List<ShelfRuntime> Shelves = new List<ShelfRuntime>(6);
        public readonly List<HelperGroupRuntime> HelperGroups = new List<HelperGroupRuntime>(8);

        // Warehouse & Baler
        public int WarehouseLevel { get; private set; } = 1;
        public int WarehouseCap { get; private set; } = 120;
        public readonly int[] WarehouseItems = new int[ProductMeta.Count];

        public int BalerLevel { get; private set; } = 1;
        public int BalerHopper { get; private set; }
        public int BalerOutBuf { get; private set; }
        public float BalerTimer { get; private set; }
        public float BalerDropHold { get; private set; }
        public bool BalerOverclocked { get; private set; }
        public Vector3 BalerPos { get; private set; }
        public Vector3 BalerPilePos { get; private set; }
        private Transform _balerPileVisual;

        // Wholesale Truck
        public string TruckState { get; private set; } = "away"; // away, ready
        public float TruckStayLeft { get; private set; }
        public float TruckCdLeft { get; private set; } = 8f;
        public bool TruckDoubleNext { get; private set; }
        public int TruckTodayCount { get; private set; }
        public WholesaleOrderRuntime TruckOrder { get; private set; }

        // Dynamic World Entities
        public readonly List<CustomerRuntime> Customers = new List<CustomerRuntime>(24);
        public readonly List<RaccoonRuntime> Raccoons = new List<RaccoonRuntime>(3);
        private static readonly int RacSpeedHash = Animator.StringToHash("Speed");
        private static readonly int RacIsStealingHash = Animator.StringToHash("IsStealing");
        private static readonly int RacIsFleeingHash = Animator.StringToHash("IsFleeing");
        private static readonly int AniIsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int AniIsEatingHash = Animator.StringToHash("IsEating");
        public readonly List<PasserbyRuntime> Passersby = new List<PasserbyRuntime>(14);
        public readonly List<WorldToken> CashStacks = new List<WorldToken>(14);
        public readonly List<WorldToken> DroppedLoot = new List<WorldToken>(12);
        public readonly List<WorldToken> ShopTrash = new List<WorldToken>(12);
        public readonly List<FlyingDropRuntime> FlyingDrops = new List<FlyingDropRuntime>(16);
        private readonly List<DeliveryStreamRuntime> _deliveryStreams = new List<DeliveryStreamRuntime>(8);

        private float _passiveCustTimer = 8.5f;
        private float _passerSpawnTimer = 1.6f;
        private float _carSpawnTimer;

        // Tourist Bus
        private bool _busActive;
        private Vector3 _busPos;
        private string _busPhase;
        private float _busTimer;
        private int _busDropped;
        private Transform _busVisual;

        // Pad Visual Pool
        private readonly Dictionary<string, Transform> _padVisualMap = new Dictionary<string, Transform>();

        public int GetWarehouseTotal()
        {
            int s = 0;
            for (int i = 0; i < WarehouseItems.Length; i++) s += WarehouseItems[i];
            return s;
        }

        // V9.1：地面垃圾不再降低商店评分，统一保持 100% 舒适度
        public int GetEnvironmentScore() => SSOT.shop_and_events.shop_environment?.max_score ?? 100;

        public int GetActiveInShopCustomers()
        {
            int c = 0;
            for (int i = 0; i < Customers.Count; i++) if (Customers[i].state != "leaving") c++;
            return c;
        }

        public PenRuntime GetPen(string key)
        {
            for (int i = 0; i < Pens.Count; i++) if (Pens[i].key == key) return Pens[i];
            return null;
        }

        public MachineRuntime GetMachine(string key)
        {
            for (int i = 0; i < Machines.Count; i++) if (Machines[i].key == key) return Machines[i];
            return null;
        }

        public HelperGroupRuntime GetHelperGroup(string roleId)
        {
            for (int i = 0; i < HelperGroups.Count; i++) if (HelperGroups[i].roleId == roleId) return HelperGroups[i];
            return null;
        }

        private void InitSimulationStructures()
        {
            var mp = SSOT.map_layout_portrait_9_16;
            BalerPos = RanchCoords.PxToWorld(mp.right_logistics_column.hay_baler.cx, mp.right_logistics_column.hay_baler.cy, 0f);
            BalerPilePos = RanchCoords.PxToWorld(mp.right_logistics_column.hay_baler.cx - 60f, mp.right_logistics_column.hay_baler.cy + 14f, 0.04f);

            Pens.Clear();
            AddPenDef("cow", "🐄", ProductType.Milk, "cheese_maker", SSOT.pens.items.cow, mp.pen_pipelines.cow);
            AddPenDef("sheep", "🐑", ProductType.Wool, "loom", SSOT.pens.items.sheep, mp.pen_pipelines.sheep);
            AddPenDef("chicken", "🐔", ProductType.Egg, "bakery", SSOT.pens.items.chicken, mp.pen_pipelines.chicken);

            Machines.Clear();
            AddMachineDef("cheese_maker", "cow", ProductType.Milk, ProductType.Cheese, SSOT.processing_and_pricing.machines.cheese_maker, mp.pen_pipelines.cow);
            AddMachineDef("loom", "sheep", ProductType.Wool, ProductType.Sweater, SSOT.processing_and_pricing.machines.loom, mp.pen_pipelines.sheep);
            AddMachineDef("bakery", "chicken", ProductType.Egg, ProductType.Cake, SSOT.processing_and_pricing.machines.bakery, mp.pen_pipelines.chicken);

            Shelves.Clear();
            int shelfCount = (bindings != null && bindings.shelfAnchors != null && bindings.shelfAnchors.Length > 0)
                ? bindings.shelfAnchors.Length
                : (bindings != null && bindings.shelfVisuals != null ? bindings.shelfVisuals.Length : 6);
            for (int i = 0; i < shelfCount; i++)
            {
                Vector3 pos = (bindings != null && bindings.shelfAnchors != null && i < bindings.shelfAnchors.Length && bindings.shelfAnchors[i] != null)
                    ? bindings.shelfAnchors[i].position
                    : ((bindings != null && bindings.shelfVisuals != null && i < bindings.shelfVisuals.Length && bindings.shelfVisuals[i] != null)
                        ? bindings.shelfVisuals[i].position
                        : Vector3.zero);
                int cost = i < SSOT.shop_and_events.shelves_unlock_costs.Length ? SSOT.shop_and_events.shelves_unlock_costs[i] : 200;
                Shelves.Add(new ShelfRuntime { id = i, pos = pos, unlockCost = cost, unlocked = cost == 0 });
            }

            HelperGroups.Clear();
            if (SSOT.helpers.roles != null)
            {
                for (int i = 0; i < SSOT.helpers.roles.Length; i++)
                {
                    var r = SSOT.helpers.roles[i];
                    HelperGroups.Add(new HelperGroupRuntime { roleId = r.id, cfg = r });
                }
            }
        }

        private Vector3 GetAnchorPos(Transform[] arr, int idx, Vector3 fallback)
        {
            return (arr != null && idx >= 0 && idx < arr.Length && arr[idx] != null) ? arr[idx].position : fallback;
        }

        private Vector3 GetFallbackPenCenter(int idx)
        {
            string[] names = { "SP_Cow", "SP_Sheep", "SP_Chicken" };
            var go = GameObject.Find(names[Mathf.Clamp(idx, 0, 2)]);
            if (go != null) return go.transform.position;
            float[] zs = { 19.2f, 12.2f, 5.1f };
            return new Vector3(-7.6f, 0.04f, zs[Mathf.Clamp(idx, 0, 2)]);
        }

        private AnimalPenExpansionRig[] _cachedPenRigs;

        private AnimalPenExpansionRig GetPenExpansionRig(string key)
        {
            if (_cachedPenRigs == null)
                _cachedPenRigs = UnityEngine.Object.FindObjectsOfType<AnimalPenExpansionRig>(true);
            AnimalPenType targetType = key == "cow" ? AnimalPenType.Cow : (key == "sheep" ? AnimalPenType.Sheep : AnimalPenType.Chicken);
            for (int i = 0; i < _cachedPenRigs.Length; i++)
            {
                if (_cachedPenRigs[i] != null && _cachedPenRigs[i].penType == targetType)
                    return _cachedPenRigs[i];
            }
            return null;
        }

        private void GetPenSafeBounds(PenRuntime pen, out float minX, out float maxX, out float minZ, out float maxZ)
        {
            var rig = GetPenExpansionRig(pen.key);
            if (rig != null)
            {
                rig.GetSafeWorldBounds(PenSafeMargin, out minX, out maxX, out minZ, out maxZ);
                return;
            }
            int idx = pen.key == "cow" ? 0 : (pen.key == "sheep" ? 1 : 2);
            if (bindings != null && bindings.penSafeBounds != null && idx < bindings.penSafeBounds.Length && bindings.penSafeBounds[idx] != null)
            {
                Bounds b = bindings.penSafeBounds[idx].bounds;
                minX = b.min.x + PenSafeMargin; maxX = b.max.x - PenSafeMargin;
                minZ = b.min.z + PenSafeMargin; maxZ = b.max.z - PenSafeMargin;
                return;
            }
            minX = -7.85f; maxX = -1.05f;
            minZ = pen.centerPos.z - 1.90f; maxZ = pen.centerPos.z + 1.90f;
        }

        private void ClampAnimalInsidePen(ref Vector3 pos, PenRuntime pen)
        {
            GetPenSafeBounds(pen, out float minX, out float maxX, out float minZ, out float maxZ);
            pos.x = Mathf.Clamp(pos.x, minX, maxX);
            pos.z = Mathf.Clamp(pos.z, minZ, maxZ);
            pos.y = 0f; // 强制贴地（视觉层自行叠加跳跃 hopY）
        }

        /// <summary>围栏安全边界统一内缩 0.8m（任务二：0.75~0.9m 边距，四角留出碰撞余量，杜绝贴栅栏抖动）。</summary>
        const float PenSafeMargin = 0.80f;

        /// <summary>在当前围栏等级组里找南侧大门节点（优先精确匹配等级，退化为任意激活南门）。</summary>
        private static Transform FindActiveSouthGate(AnimalPenExpansionRig rig, int level)
        {
            if (rig == null) return null;
            string want = "SouthGate_LV" + level;
            Transform fallback = null;
            var trs = rig.transform.GetComponentsInChildren<Transform>(false); // 只查激活节点
            for (int i = 0; i < trs.Length; i++)
            {
                if (!trs[i].name.StartsWith("SouthGate_LV")) continue;
                if (trs[i].name == want) return trs[i];
                if (fallback == null) fallback = trs[i];
            }
            return fallback;
        }

        /// <summary>任务一.2：南侧升级互动圈与可见 PF_InteractRing 同步对齐当前等级南门中心（X 同步门正中，Z 保持在南门外侧 0.65m）。</summary>
        private void SyncPenManagePadToGate(PenRuntime pen)
        {
            var rig = GetPenExpansionRig(pen.key);
            Transform gate = FindActiveSouthGate(rig, pen.level + 1);
            if (gate == null) return;
            Vector3 gp = gate.position;
            pen.managePadPos = new Vector3(gp.x, 0.05f, gp.z - 0.65f);

            // 同步移动逻辑锚点与场景可见的 FloorPad_1/2/3（PF_InteractRing），确保 LV.2/LV.3 扩建后圆环不留在原地！
            int idx = pen.key == "cow" ? 0 : (pen.key == "sheep" ? 1 : 2);
            if (bindings != null && bindings.interactionPads != null && idx < bindings.interactionPads.Length && bindings.interactionPads[idx] != null)
                bindings.interactionPads[idx].position = new Vector3(pen.managePadPos.x, 0.08f, pen.managePadPos.z);

            var visRoot = GameObject.Find("06b_Beveled_Floor_Pads_PlanD");
            if (visRoot != null)
            {
                var fp = visRoot.transform.Find($"FloorPad_{idx + 1}");
                if (fp != null) fp.position = new Vector3(pen.managePadPos.x, 0.03f, pen.managePadPos.z);
            }
            if (_floorPadLabels != null && idx < _floorPadLabels.Length && _floorPadLabels[idx] != null)
                _floorPadLabels[idx].position = new Vector3(pen.managePadPos.x, 0.085f, pen.managePadPos.z);
        }

        /// <summary>任务一.1：围栏唯一食槽铁律——禁用 Props 组里随等级激活的第二个食槽（Trough_*_2，位于围栏中间/南门后方），只保留东侧锚定食槽。</summary>
        private static void DisableDuplicatePenTroughs(AnimalPenExpansionRig rig)
        {
            if (rig == null) return;
            var trs = rig.transform.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < trs.Length; i++)
            {
                string n = trs[i].name;
                if (n.StartsWith("Trough_") && n.EndsWith("_2"))
                    trs[i].gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 任务二.1(a)：把围栏每段栅栏的 FenceLineCollider 从【当前视觉渲染包围盒】重建（世界轴对齐）。
        /// 场景里旧工具生成的碰撞体残留着搬迁前的世界位置/朝向（如鸡场 LV2 北栏碰撞体横在围栏正中间、
        /// 羊场南栏碰撞体伸进鸡场北带），动物被这些幻影墙挡住。视觉网格是唯一事实源，初始化与每次升级后重刷。
        /// </summary>
        private static void SyncPenFenceCollidersToVisuals(AnimalPenExpansionRig rig)
        {
            if (rig == null) return;
            var trs = rig.transform.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < trs.Length; i++)
            {
                Transform node = trs[i];
                string n = node.name;
                if (n == "FenceLineCollider") continue;
                if (n.StartsWith("Fences_")) continue; // 等级组根节点（合集）不是围栏段
                bool isFenceSeg = (n.Length >= 10 && n.StartsWith("Fence") && n.IndexOf("_LV", StringComparison.Ordinal) > 0);
                if (!isFenceSeg) continue; // SouthGate_/Post_/Rail_/Brace_ 等不处理（南门保持无碰撞可通行）

                var rends = node.GetComponentsInChildren<Renderer>(false);
                Transform colTf = null;
                for (int c = 0; c < node.childCount; c++)
                    if (node.GetChild(c).name == "FenceLineCollider") { colTf = node.GetChild(c); break; }

                if (rends.Length == 0)
                {
                    if (colTf != null) colTf.gameObject.SetActive(false); // 视觉缺席（组未激活）→ 碰撞体也不留
                    continue;
                }
                Bounds b = rends[0].bounds;
                for (int r = 1; r < rends.Length; r++) b.Encapsulate(rends[r].bounds);

                if (colTf == null)
                {
                    var colGo = new GameObject("FenceLineCollider");
                    colTf = colGo.transform;
                    colTf.SetParent(node, false);
                    colTf.gameObject.AddComponent<BoxCollider>();
                }
                colTf.SetParent(node, true);          // 跟随围栏段（扩建动画移动时碰撞体同步走）
                colTf.rotation = Quaternion.identity; // 世界轴对齐，杜绝旧残留朝向
                colTf.position = new Vector3(b.center.x, 0.8f, b.center.z);
                var box = colTf.GetComponent<BoxCollider>();
                box.center = Vector3.zero;
                box.size = new Vector3(Mathf.Max(0.32f, b.size.x), 1.6f, Mathf.Max(0.32f, b.size.z));
            }
        }

        /// <summary>任务二.1：每次扩建实时重建禁入障碍区（东侧食槽投影 + 鸡舍/棚屋等关键字节点的投影矩形，各扩 0.2m 余量）。</summary>
        private void RebuildPenObstacles(PenRuntime pen)
        {
            pen.obstacleRects.Clear();
            // 东侧食槽（Trough 实体约 1.5m × 2.3m，含余量）
            pen.obstacleRects.Add(new Rect(pen.troughPos.x - 0.75f, pen.troughPos.z - 1.15f, 1.5f, 2.3f));
            var rig = GetPenExpansionRig(pen.key);
            if (rig == null) return;
            var trs = rig.transform.GetComponentsInChildren<Transform>(false);
            for (int i = 0; i < trs.Length; i++)
            {
                string n = trs[i].name;
                bool isShelter = n.IndexOf("Coop", StringComparison.Ordinal) >= 0
                    || n.IndexOf("House", StringComparison.Ordinal) >= 0
                    || n.IndexOf("Hut", StringComparison.Ordinal) >= 0
                    || n.IndexOf("Shed", StringComparison.Ordinal) >= 0
                    || n.IndexOf("Nest", StringComparison.Ordinal) >= 0
                    || n.IndexOf("Awning", StringComparison.Ordinal) >= 0
                    || n.IndexOf("Processor", StringComparison.Ordinal) >= 0
                    || n.IndexOf("Henhouse", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isShelter) continue;
                if (trs[i].GetComponent<InteractiveSwingDoor>() != null) continue; // 门轴不算障碍
                var rend = trs[i].GetComponent<Renderer>();
                Bounds b;
                if (rend != null) b = rend.bounds;
                else
                {
                    var childRends = trs[i].GetComponentsInChildren<Renderer>(false);
                    if (childRends.Length == 0) continue;
                    b = childRends[0].bounds;
                    for (int r = 1; r < childRends.Length; r++) b.Encapsulate(childRends[r].bounds);
                }
                pen.obstacleRects.Add(new Rect(b.min.x - 0.2f, b.min.z - 0.2f, b.size.x + 0.4f, b.size.z + 0.4f));
            }
        }

        private void ApplyPenExpansionState(PenRuntime pen, bool animate)
        {
            if (pen == null || _v10Started) return;
            pen.level = Mathf.Clamp(pen.level, 0, 2);
            pen.troughLv = RanchGameplayRules.GetExpansionTroughLevel(pen.level, pen.troughLv, pen.cfg.trough_caps?.Length ?? 0);
            int troughCapacity = pen.cfg.trough_caps != null && pen.cfg.trough_caps.Length > pen.troughLv
                ? pen.cfg.trough_caps[pen.troughLv] : 0;
            pen.troughGrass = Mathf.Clamp(pen.troughGrass, 0f, troughCapacity);

            // 任务一.1 铁律复核：食槽世界坐标 100% 锚定围栏东侧内缘，任何等级都不得漂移。
            // 扩建动画只移动 FenceW_/SouthGate_ 节点，这里再从场景锚点回读一次，确保运行期坐标与场景一致。
            int ti = pen.key == "cow" ? 0 : (pen.key == "sheep" ? 1 : 2);
            if (bindings != null && bindings.penTroughs != null && ti < bindings.penTroughs.Length && bindings.penTroughs[ti] != null)
            {
                pen.troughPos = bindings.penTroughs[ti].position;
                pen.troughPadPos = GetAnchorPos(bindings.interactionPads, ti + 3, pen.troughPos + new Vector3(1.45f, 0f, 0f)); // P04..P06 东侧主路喂草圆环
            }

            var rig = GetPenExpansionRig(pen.key);
            rig?.ApplyLevel(pen.level + 1, animate);

            // 任务一.1 + 任务二.1：南门升级圈对齐、禁入障碍重建、第二食槽禁用、碰撞体按视觉重刷
            // （每次初始化/升级后执行，可行走边界本身由 GetPenSafeBounds 按 rig 当前等级实时计算，非写死）
            SyncPenManagePadToGate(pen);
            RebuildPenObstacles(pen);
            DisableDuplicatePenTroughs(rig);
            MarkNavGridDirty();
            SyncPenFenceCollidersToVisuals(rig);
            if (pen.key == "chicken") DisableChickenPenBoxColliders(rig);

            // 任务三保底：新等级南门自动拥有 InteractiveSwingDoor（紧凑感应半径 1.45m，进门即关）
            Transform activeGate = FindActiveSouthGate(rig, pen.level + 1);
            if (activeGate != null && activeGate.GetComponent<InteractiveSwingDoor>() == null)
                activeGate.gameObject.AddComponent<InteractiveSwingDoor>().Configure(1.45f, 90f);

            for (int i = 0; i < pen.animals.Count; i++)
            {
                AnimalRuntime animal = pen.animals[i];
                ClampAnimalInsidePen(ref animal.pos, pen);
                ClampAnimalInsidePen(ref animal.targetPos, pen);
            }
        }

        private void SpawnAnimalsToCapacity(PenRuntime pen)
        {
            if (pen == null || !pen.unlocked) return;
            int capacity = RanchGameplayRules.GetPenAnimalCapacity(pen.cfg.animal_caps, pen.level);
            int guard = 0;
            while (pen.animals.Count < capacity && guard++ < 16) SpawnAnimal(pen);
        }

        private void AddPenDef(string key, string icon, ProductType raw, string machKey, PenItemConfig cfg, PenPipeLayout layout)
        {
            int idx = key == "cow" ? 0 : (key == "sheep" ? 1 : 2);
            Vector3 center = GetAnchorPos(bindings?.penCenters, idx, GetFallbackPenCenter(idx));
            Vector3 trough = GetAnchorPos(bindings?.penTroughs, idx, center + new Vector3(6.5f, 0f, 0f));
            Vector3 mPad   = GetAnchorPos(bindings?.interactionPads, idx, center + new Vector3(0f, 0f, -3.0f));
            Vector3 tPad   = GetAnchorPos(bindings?.interactionPads, idx + 3, trough + new Vector3(2.6f, 0f, 0f));
            Pens.Add(new PenRuntime
            {
                key = key, name = cfg.name, animalIcon = icon, rawProduct = raw, machineKey = machKey, cfg = cfg, layout = layout,
                centerPos = center,
                troughPos = trough,
                managePadPos = mPad,
                troughPadPos = tPad,
                unlocked = cfg.unlock_cost == 0
            });
        }

        private void AddMachineDef(string key, string penKey, ProductType inP, ProductType outP, MachineConfig cfg, PenPipeLayout layout)
        {
            int mIdx = key == "bakery" ? 0 : (key == "loom" ? 1 : 2); // 0=Bakery(P11/O01), 1=Loom(P12/O02), 2=Cheese(P13/O03)
            Vector3 mPos = GetAnchorPos(bindings?.workshopPositions, mIdx, Vector3.zero);
            Vector3 pPos = GetAnchorPos(bindings?.interactionPads, 10 + mIdx, mPos + new Vector3(-4.0f, 0f, 0f));
            Vector3 oPos = GetAnchorPos(bindings?.outputPallets, mIdx, pPos + new Vector3(0f, 0f, 1.4f));
            Machines.Add(new MachineRuntime
            {
                key = key, penKey = penKey, name = cfg.name, inProd = inP, outProd = outP, cfg = cfg,
                pos = mPos,
                upgPadPos = pPos,
                outPilePos = oPos
            });
        }

        private void ClearAllDynamicVisuals()
        {
            for (int i = 0; i < Pens.Count; i++)
            {
                foreach (var a in Pens[i].animals) if (a.visual != null) Destroy(a.visual.gameObject);
                foreach (var e in Pens[i].groundEggs) if (e.visual != null) Destroy(e.visual.gameObject);
                foreach (var p in Pens[i].poops) if (p.visual != null) Destroy(p.visual.gameObject);
                Pens[i].animals.Clear(); Pens[i].groundEggs.Clear(); Pens[i].poops.Clear();
            }
            for (int i = 0; i < HelperGroups.Count; i++)
            {
                foreach (var u in HelperGroups[i].units) if (u.visual != null) Destroy(u.visual.gameObject);
                HelperGroups[i].units.Clear();
            }
            foreach (var c in Customers) if (c.visual != null) Destroy(c.visual.gameObject);
            foreach (var r in Raccoons) if (r.visual != null) Destroy(r.visual.gameObject);
            foreach (var p in Passersby) if (p.visual != null) Destroy(p.visual.gameObject);
            foreach (var c in CashStacks) if (c.visual != null) Destroy(c.visual.gameObject);
            foreach (var d in DroppedLoot) if (d.visual != null) Destroy(d.visual.gameObject);
            foreach (var t in ShopTrash) if (t.visual != null) Destroy(t.visual.gameObject);
            foreach (var f in FlyingDrops) if (f.visual != null) Destroy(f.visual.gameObject);
            Customers.Clear(); Raccoons.Clear(); Passersby.Clear();
            CashStacks.Clear(); DroppedLoot.Clear(); ShopTrash.Clear(); FlyingDrops.Clear();
            if (_busVisual != null) Destroy(_busVisual.gameObject);
            _busActive = false;
        }

        public void ResetToInitialState()
        {
            ClearAllDynamicVisuals();
            RanchSaveSystem.ClearAuto();
            DayCount = 1;
            DayTime = ((SSOT.time_and_progression.day_start_hour - 6f) / 14f) * SSOT.time_and_progression.day_sec;
            SettledToday = false; _wasNight = false; _wasStaffShift = true;
            Stage2Unlocked = false; QuestIdx = 0; RanchStar = 1; FreeExploreUnlocked = false;
            // 全局天赋与蓝钻永久跨关继承：单关重置绝不清空 GlobalSaveData.TalentLevels，且实时生效「启动资金」(+250G/级)
            int startupBonus = Mathf.RoundToInt(TalentManager.Instance.GetFlatBonus(TalentType.StartupCapital));
            Gold = SSOT.time_and_progression.starting_gold + startupBonus;
            Diamonds = TalentManager.Instance.GetSavedGlobalDiamonds();
            TalentManager.Instance.ForceRefreshRedDot(Diamonds);
            GrassLv = 1; ShopCapLv = 1; BestDailyRevenue = 0; DailyRevenue = 0; DailyDiamonds = 0;
            LifetimeMowed = 0; LifetimeTruckOrders = 0;
            Array.Clear(DailySold, 0, DailySold.Length);
            Array.Clear(LifetimeSold, 0, LifetimeSold.Length);
            RecentNetPerMin.Clear();
            HasLastSettlement = false;
            TalentSpeed = TalentWage = TalentShelf = TalentGrass = 0;
            MowerAtkLv = MowerRadLv = GrassBinLv = CargoBagLv = 1;
            WarehouseLevel = 1; WarehouseCap = SSOT.shop_and_events.warehouse.base_cap;
            Array.Clear(WarehouseItems, 0, WarehouseItems.Length);
            BalerLevel = 1; BalerHopper = 0; BalerOutBuf = 0; BalerTimer = 0f;
            FeederGrassStock = 0; FeederSpeedLv = 1; FeederCarriedGrass = 0;
            FeederState = "idle"; FeederPos = Vector3.zero; FeederYawDeg = 90f;
            _feederDispatchTimer = 0f; _feederFeedStep = 0;
            _shoutCd = 0f; StreetShoutActiveLeft = 0f;
            Array.Clear(_feederAlloc, 0, _feederAlloc.Length);
            RanchGameplayRules.InitializeProgressiveGrassPlots(PlotsUnlocked);
            Array.Clear(PlotFirstMowClaimed, 0, PlotFirstMowClaimed.Length);
            _mowLuckyCounter = 0;
            _mowOverflowCarry = 0;
            _mowSnipCombo = 0;
            _mowStreakCount = 0;
            _mowStreakDecayTimer = 0f;
            _mowFlowLevel = 0f;
            _mowActiveCutTimer = 0f;
            _mowSfxCooldown = 0f;
            _hasLastSweepBladePos = false;
            _mowerCutBounce = 0f;
            _mowerRollDeg = 0f;
            _mowerPitchDeg = 0f;
            _wasGrassBinFull = false;
            Array.Clear(_mowerGrassPopTimers, 0, _mowerGrassPopTimers.Length);

            foreach (var pen in Pens)
            {
                pen.unlocked = pen.cfg.unlock_cost == 0;
                pen.level = 0; pen.troughLv = 0; pen.troughGrass = pen.unlocked ? 16f : 0f; pen.qtyLv = 1; pen.fertilizerBoostLeft = 0f;
                ApplyPenExpansionState(pen, false);
                SpawnAnimalsToCapacity(pen);
            }
            foreach (var m in Machines) { m.unlocked = false; m.level = 1; m.inBuf = 0; m.outBuf = 0; m.timer = 0f; }
            foreach (var s in Shelves) { s.unlocked = s.unlockCost == 0; s.items.Clear(); }
            foreach (var g in HelperGroups) { g.count = 0; g.speedLv = 1; }

            Vector3 spPos = (bindings != null && bindings.spPlayer != null) ? bindings.spPlayer.position : Vector3.zero;
            TeleportPlayer(spPos);
            PlayerYawDeg = 180f; PlayerInMower = false; _mowerParkMode = MowerParkMode.Parked;
            // Pre-seed 4 lively street pedestrians along Editor-placed StreetLaneWalk between SP_Cust_L and SP_Cust_R!
            float walkZ = (bindings != null && bindings.streetLaneWalk != null) ? bindings.streetLaneWalk.position.z : -28.6f;
            float leftX = (bindings != null && bindings.spCustLeft != null) ? bindings.spCustLeft.position.x : -14.0f;
            float rightX = (bindings != null && bindings.spCustRight != null) ? bindings.spCustRight.position.x : 9.0f;
            for (int w = 0; w < 4; w++)
            {
                float wx = Mathf.Lerp(leftX + 1.5f, rightX - 1.0f, w / 3f);
                int dir = (w % 2 == 0) ? 1 : -1;
                Vector3 wp = new Vector3(wx, 0.04f, walkZ);
                GameObject[] pPrefabs = { bindings?.prefabShopperWoman, bindings?.prefabShopperBoy, bindings?.prefabShopperGirl };
                Transform wVis = SpawnSimpleVisual("Traffic_walk", pPrefabs[w % pPrefabs.Length], wp, 1.32f, dir > 0 ? 90f : -90f, Color.white);
                ApplyShopperColorVariant(wVis, w);
                Passersby.Add(new PasserbyRuntime { type = "walk", riders = 1, speed = 0.675f, pos = wp, dir = dir, visual = wVis });
            }
            SeedInitialStreetCars();
            PlayerGrass = 0; PlayerPills = 0; _yieldCarry = 0f;
            Array.Clear(PlayerBag, 0, PlayerBag.Length);

            TruckState = "away"; TruckStayLeft = 0f; TruckCdLeft = 8f; TruckDoubleNext = false; TruckTodayCount = 0;
            TruckOrder = GenerateWholesaleOrder();
            BuffSpeedLeft = BuffDroneLeft = BuffFrenzyLeft = 0f;
            SideAlerts.Clear(); FloatingPopups.Clear();

            bindings?.grassSystem?.InitializeFromSSOT(SSOT, PlotsUnlocked, GrassLv);
            SyncSceneFacilityVisibility();
            if (_v10Started) InitializeV10Runtime(null);
            else { RefreshActivePads(); SyncPadVisuals(); }
            OnUiDirty?.Invoke();
        }

        // ---- Save / Load Serialization ----
        public RanchSaveData BuildSaveData()
        {
            if (_v10Started) _v10?.SettlePendingTransfers();
            var d = new RanchSaveData
            {
                dayCount = DayCount, dayTime = DayTime, settledToday = SettledToday,
                stage2Unlocked = Stage2Unlocked, questIdx = QuestIdx, ranchStar = RanchStar, freeExploreUnlocked = FreeExploreUnlocked,
                gold = Gold, diamonds = Diamonds, grassLv = GrassLv, shopCapLv = ShopCapLv,
                bestDailyRevenue = BestDailyRevenue, dailyRevenue = DailyRevenue, dailyDiamonds = DailyDiamonds,
                lifetimeMowed = LifetimeMowed, lifetimeTruckOrders = LifetimeTruckOrders,
                recentNetPerMin = RecentNetPerMin.ToArray(),
                hasLastSettlement = HasLastSettlement, lastSettleDay = LastSettleDay, lastSettleRev = LastSettleRev,
                lastSettleWages = LastSettleWages, lastSettleNet = LastSettleNet, lastSettleDiamonds = LastSettleDiamonds,
                lastSettleDoubleClaimed = LastSettleDoubleClaimed,
                talentSpeed = TalentSpeed, talentWage = TalentWage, talentShelf = TalentShelf, talentGrass = TalentGrass,
                atkLv = MowerAtkLv, radLv = MowerRadLv, grassBinLv = GrassBinLv, cargoLv = CargoBagLv,
                whLevel = WarehouseLevel, whCap = WarehouseCap, balerLevel = BalerLevel, balerHopper = BalerHopper, balerOutBuf = BalerOutBuf,
                playerX = PlayerPos.x, playerZ = PlayerPos.z, playerGrass = PlayerGrass, playerPills = PlayerPills,
                feederGrassStock = FeederGrassStock, feederSpeedLv = FeederSpeedLv, feederCarriedGrass = FeederCarriedGrass,
                feederState = FeederState, feederX = FeederPos.x, feederZ = FeederPos.z, feederYawDeg = FeederYawDeg,
                feederDispatchTimer = _feederDispatchTimer, feederFeedStep = _feederFeedStep,
                truckTodayCount = TruckTodayCount, shopTrashCount = ShopTrash.Count
            };
            Array.Copy(DailySold, d.dailySold, ProductMeta.Count);
            Array.Copy(LifetimeSold, d.lifetimeSold, ProductMeta.Count);
            Array.Copy(WarehouseItems, d.whItems, ProductMeta.Count);
            Array.Copy(PlayerBag, d.playerBag, ProductMeta.Count);
            Array.Copy(PlotsUnlocked, d.plotsUnlocked, 4);
            Array.Copy(PlotFirstMowClaimed, d.plotFirstMowClaimed, 4);
            Array.Copy(_feederAlloc, d.feederAlloc, 3);

            d.pens = new PenSaveData[Pens.Count];
            for (int i = 0; i < Pens.Count; i++)
            {
                var p = Pens[i];
                d.pens[i] = new PenSaveData
                {
                    key = p.key, unlocked = p.unlocked, level = p.level, troughLv = p.troughLv,
                    troughGrass = p.troughGrass, qtyLv = p.qtyLv, animalCount = p.animals.Count,
                    groundEggCount = p.groundEggs.Count, poopCount = p.poops.Count
                };
            }
            d.machines = new MachineSaveData[Machines.Count];
            for (int i = 0; i < Machines.Count; i++)
            {
                var m = Machines[i];
                d.machines[i] = new MachineSaveData { key = m.key, unlocked = m.unlocked, level = m.level, inBuf = m.inBuf, outBuf = m.outBuf };
            }
            d.shelves = new ShelfSaveData[Shelves.Count];
            for (int i = 0; i < Shelves.Count; i++)
            {
                var s = Shelves[i];
                var arr = new int[s.items.Count];
                for (int k = 0; k < s.items.Count; k++) arr[k] = (int)s.items[k];
                d.shelves[i] = new ShelfSaveData { id = s.id, unlocked = s.unlocked, items = arr };
            }
            d.helpers = new HelperSaveData[HelperGroups.Count];
            for (int i = 0; i < HelperGroups.Count; i++)
            {
                var h = HelperGroups[i];
                d.helpers[i] = new HelperSaveData { roleId = h.roleId, count = h.count, speedLv = h.speedLv };
            }
            int cashSum = 0;
            for (int i = 0; i < CashStacks.Count; i++) cashSum += CashStacks[i].amount;
            d.pendingCashAmount = cashSum;
            d.v10 = _v10Started && _v10 != null ? _v10.BuildSave() : null;
            return d;
        }

        public void ApplySaveData(RanchSaveData d)
        {
            if (d == null) return;
            ClearAllDynamicVisuals();
            _shoutCd = 0f; StreetShoutActiveLeft = 0f;
            DayCount = Mathf.Max(1, d.dayCount);
            DayTime = Mathf.Clamp(d.dayTime, 0f, SSOT.time_and_progression.day_total_sec - 1f);
            SettledToday = d.settledToday;
            _wasNight = IsNightTime();
            _wasStaffShift = IsStaffShiftHour();
            Stage2Unlocked = d.stage2Unlocked;
            QuestIdx = Mathf.Clamp(d.questIdx, 0, ChapterQuests.Count);
            RanchStar = Mathf.Clamp(d.ranchStar, 1, 5);
            FreeExploreUnlocked = d.freeExploreUnlocked;

            Gold = Mathf.Max(0, d.gold);
            Diamonds = Mathf.Max(Mathf.Max(0, d.diamonds), TalentManager.Instance.GetSavedGlobalDiamonds());
            if (Stage2Unlocked) TalentManager.Instance.SetHighestUnlockedStage(2, Diamonds);
            TalentManager.Instance.ForceRefreshRedDot(Diamonds);
            GrassLv = Mathf.Clamp(d.grassLv, 1, 5);
            ShopCapLv = Mathf.Clamp(d.shopCapLv, 1, SSOT.shop_and_events.shop_capacity_levels.max_lv);
            DailyRevenue = Mathf.Max(0, d.dailyRevenue);
            DailyDiamonds = Mathf.Max(0, d.dailyDiamonds);
            BestDailyRevenue = Mathf.Max(d.bestDailyRevenue, DailyRevenue, d.lastSettleRev);
            LifetimeMowed = d.lifetimeMowed; LifetimeTruckOrders = d.lifetimeTruckOrders;

            RanchGameplayRules.CopySavedArray(d.dailySold, DailySold, ProductMeta.Count);
            RanchGameplayRules.CopySavedArray(d.lifetimeSold, LifetimeSold, ProductMeta.Count);
            RecentNetPerMin.Clear();
            if (d.recentNetPerMin != null) RecentNetPerMin.AddRange(d.recentNetPerMin);

            HasLastSettlement = d.hasLastSettlement; LastSettleDay = d.lastSettleDay; LastSettleRev = d.lastSettleRev;
            LastSettleWages = d.lastSettleWages; LastSettleNet = d.lastSettleNet;
            LastSettleDiamonds = d.lastSettleDiamonds; LastSettleDoubleClaimed = d.lastSettleDoubleClaimed;

            TalentSpeed = d.talentSpeed; TalentWage = d.talentWage; TalentShelf = d.talentShelf; TalentGrass = d.talentGrass;
            MowerAtkLv = Mathf.Clamp(d.atkLv, 1, 5); MowerRadLv = Mathf.Clamp(d.radLv, 1, 5);
            GrassBinLv = Mathf.Clamp(d.grassBinLv, 1, 10); CargoBagLv = Mathf.Clamp(d.cargoLv, 1, 10);
            WarehouseLevel = Mathf.Max(1, d.whLevel); WarehouseCap = Mathf.Max(120, d.whCap);
            RanchGameplayRules.CopySavedArray(d.whItems, WarehouseItems, ProductMeta.Count);
            BalerLevel = Mathf.Clamp(d.balerLevel, 1, 3); BalerHopper = d.balerHopper; BalerOutBuf = d.balerOutBuf;
            // V9.1：严格恢复渐进草场解锁（旧版全解锁存档自动回归 0/110/325/800G 渐进解锁）
            RanchGameplayRules.RestoreProgressiveGrassPlots(PlotsUnlocked, d.plotsUnlocked, d.version);
            RanchGameplayRules.CopySavedArray(d.plotFirstMowClaimed, PlotFirstMowClaimed, 4);

            if (d.pens != null)
            {
                foreach (var dp in d.pens)
                {
                    var pen = GetPen(dp.key);
                    if (pen == null) continue;
                    pen.unlocked = dp.unlocked; pen.level = Mathf.Clamp(dp.level, 0, 2);
                    pen.troughLv = Mathf.Clamp(dp.troughLv, 0, pen.cfg.trough_caps.Length - 1);
                    pen.troughGrass = dp.troughGrass; pen.qtyLv = Mathf.Clamp(dp.qtyLv, 1, 4);
                    // Restore saved expansion immediately; only a player-purchased upgrade animates.
                    ApplyPenExpansionState(pen, false);
                    int savedAnimalCount = pen.unlocked
                        ? Mathf.Clamp(dp.animalCount, 0, RanchGameplayRules.GetPenAnimalCapacity(pen.cfg.animal_caps, pen.level)) : 0;
                    for (int a = 0; a < savedAnimalCount; a++) SpawnAnimal(pen);
                    for (int e = 0; e < dp.groundEggCount; e++) SpawnGroundEgg(pen, pen.centerPos + new Vector3(UnityEngine.Random.Range(-2f, 2f), 0f, UnityEngine.Random.Range(-1f, 1f)));
                    for (int po = 0; po < dp.poopCount; po++) SpawnPoop(pen, pen.centerPos + new Vector3(UnityEngine.Random.Range(-2f, 2f), 0f, UnityEngine.Random.Range(-1f, 1f)));
                }
            }
            if (d.machines != null)
            {
                foreach (var dm in d.machines)
                {
                    var m = GetMachine(dm.key);
                    if (m == null) continue;
                    m.unlocked = dm.unlocked; m.level = Mathf.Clamp(dm.level, 1, 3); m.inBuf = dm.inBuf; m.outBuf = dm.outBuf;
                }
            }
            if (d.shelves != null)
            {
                foreach (var ds in d.shelves)
                {
                    if (ds.id < 0 || ds.id >= Shelves.Count) continue;
                    Shelves[ds.id].unlocked = ds.unlocked;
                    Shelves[ds.id].items.Clear();
                    if (ds.items != null) for (int k = 0; k < ds.items.Length; k++) Shelves[ds.id].items.Add((ProductType)ds.items[k]);
                }
            }
            if (d.helpers != null)
            {
                foreach (var dh in d.helpers)
                {
                    var grp = GetHelperGroup(dh.roleId);
                    if (grp == null) continue;
                    grp.count = Mathf.Clamp(dh.count, 0, grp.cfg.max_count);
                    grp.speedLv = Mathf.Clamp(dh.speedLv, 1, SSOT.helpers.speed_max_lv);
                    for (int i = 0; i < grp.count; i++) SpawnHelperUnit(grp);
                }
            }

            if (bindings != null && bindings.playableAreaBounds != null)
            {
                Bounds pb = bindings.playableAreaBounds.bounds;
                TeleportPlayer(new Vector3(Mathf.Clamp(d.playerX, pb.min.x + 0.6f, pb.max.x - 0.6f), 0.04f, Mathf.Clamp(d.playerZ, pb.min.z + 0.6f, pb.max.z - 0.6f)));
            }
            else
            {
                TeleportPlayer(new Vector3(Mathf.Clamp(d.playerX, -27.2f, 27.2f), 0.04f, Mathf.Clamp(d.playerZ, -27.2f, 27.2f)));
            }
            PlayerGrass = Mathf.Clamp(d.playerGrass, 0, GetMaxGrassBin());
            PlayerPills = Mathf.Clamp(d.playerPills, 0, SSOT.shop_and_events.pharmacy.max_pills_held);
            RanchGameplayRules.CopySavedArray(d.playerBag, PlayerBag, ProductMeta.Count);

            FeederGrassStock = Mathf.Max(0, d.feederGrassStock);
            FeederSpeedLv = Mathf.Clamp(d.feederSpeedLv, 1, 5);
            FeederCarriedGrass = Mathf.Max(0, d.feederCarriedGrass);
            FeederState = RanchGameplayRules.NormalizeFeederState(d.feederState);
            FeederPos = Mathf.Abs(d.feederX) < 0.001f && Mathf.Abs(d.feederZ) < 0.001f
                ? Vector3.zero
                : new Vector3(Mathf.Clamp(d.feederX, -18f, 18f), 0.04f, Mathf.Clamp(d.feederZ, -32f, 32f));
            FeederYawDeg = d.feederYawDeg;
            _feederDispatchTimer = Mathf.Max(0f, d.feederDispatchTimer);
            _feederFeedStep = Mathf.Clamp(d.feederFeedStep, 0, 3);
            RanchGameplayRules.CopySavedArray(d.feederAlloc, _feederAlloc, 3);

            TruckTodayCount = d.truckTodayCount;
            TruckState = "away"; TruckCdLeft = 10f; TruckOrder = GenerateWholesaleOrder();
            if (d.pendingCashAmount > 0) DropCashToStack(d.pendingCashAmount);
            int maxTrashLoad = SSOT.shop_and_events.shop_environment.max_trash_on_floor;
            int restoreTrash = Mathf.Clamp(d.shopTrashCount, 0, maxTrashLoad);
            for (int t = 0; t < restoreTrash; t++)
            {
                Vector3 rp = ClampToShopFloor(new Vector3(UnityEngine.Random.Range(-13.0f, 5.5f), 0.05f, UnityEngine.Random.Range(-26.0f, -21.0f)));
                SpawnShopTrash(rp);
            }

            LastSavedAt = d.savedAtText ?? "";
            SeedInitialStreetCars();
            bindings?.grassSystem?.InitializeFromSSOT(SSOT, PlotsUnlocked, GrassLv);
            SyncSceneFacilityVisibility();
            if (_v10Started) InitializeV10Runtime(d.v10);
            else { RefreshActivePads(); SyncPadVisuals(); }
            OnUiDirty?.Invoke();
        }

        public void SaveAutoNow()
        {
            var data = BuildSaveData();
            RanchSaveSystem.SaveAuto(data);
            LastSavedAt = data.savedAtText;
        }

        // ---- 6 Chapters (20 Progressive Tasks) ----
        private void BuildChapterQuests()
        {
            ChapterQuests = new List<ChapterQuestDef>
            {
                // Ch.1 ★1 萌芽小院
                new ChapterQuestDef { id="c1_mow", ch=1, step="1/4", chName="牧场开张", text="割满 8 份鲜草", gold=50,
                    progressFn = m => new Vector2Int(Mathf.Min(8, Mathf.Max(m.PlayerGrass, m.LifetimeMowed)), 8),
                    targetFn = m => m.bindings?.grassSystem != null ? m.bindings.grassSystem.GetPlotCenterWorld(0) : RanchCoords.PxToWorld(930f, 1554f, 0f) },
                new ChapterQuestDef { id="c1_egg", ch=1, step="2/4", chName="牧场开张", text="喂鸡并拾 2 颗鸡蛋", gold=60,
                    progressFn = m => {
                        int onShelf = 0;
                        foreach (var s in m.Shelves) foreach (var it in s.items) if (it == ProductType.Egg) onShelf++;
                        return new Vector2Int(Mathf.Min(2, m.PlayerBag[(int)ProductType.Egg] + m.LifetimeSold[(int)ProductType.Egg] + onShelf), 2);
                    },
                    targetFn = m => { var ch = m.GetPen("chicken"); return ch.groundEggs.Count > 0 ? ch.groundEggs[0].pos : ch.troughPos; } },
                new ChapterQuestDef { id="c1_sell", ch=1, step="3/4", chName="牧场开张", text="上架鸡蛋完成首笔收银", gold=90,
                    progressFn = m => new Vector2Int(m.BestDailyRevenue > 0 || m.DailyRevenue > 0 ? 1 : 0, 1),
                    targetFn = m => m.PlayerBag[(int)ProductType.Egg] > 0 ? m.Shelves[0].pos : m.GetCashierCounterPos() },
                new ChapterQuestDef { id="c1_chick3", ch=1, step="4/4", chName="牧场开张", text="养 3 只蛋鸡并开 2 号货架", gold=140, promoteStar=2,
                    progressFn = m => { var ch = m.GetPen("chicken"); return new Vector2Int((ch.animals.Count >= 3 ? 1 : 0) + (m.Shelves[1].unlocked ? 1 : 0), 2); },
                    targetFn = m => { var ch = m.GetPen("chicken"); return ch.animals.Count < 3 ? ch.managePadPos : m.Shelves[1].pos; } },

                // Ch.2 ★2 暖阳鸡蛋铺
                new ChapterQuestDef { id="c2_bakery", ch=2, step="1/4", chName="烘焙起步", text="建造烘焙坊", gold=120,
                    progressFn = m => new Vector2Int(m.GetMachine("bakery").unlocked ? 1 : 0, 1),
                    targetFn = m => m.GetMachine("bakery").pos },
                new ChapterQuestDef { id="c2_cake", ch=2, step="2/4", chName="烘焙起步", text="售出 4 个蛋糕", gold=180,
                    progressFn = m => new Vector2Int(Mathf.Min(4, m.LifetimeSold[(int)ProductType.Cake]), 4),
                    targetFn = m => m.GetMachine("bakery").pos },
                new ChapterQuestDef { id="c2_harvest_all", ch=2, step="3/4", chName="烘焙起步", text="解锁草场2并累计割草 35 份", gold=180,
                    progressFn = m => new Vector2Int((m.PlotsUnlocked[1] ? 1 : 0) + (m.LifetimeMowed >= 35 ? 1 : 0), 2),
                    targetFn = m => (!m.PlotsUnlocked[1] && m.bindings?.grassSystem != null)
                        ? m.bindings.grassSystem.GetPlotUnlockPadWorld(1)
                        : (m.bindings?.grassSystem != null ? m.bindings.grassSystem.GetPlotCenterWorld(1) : RanchCoords.PxToWorld(930f, 1854f, 0f)) },
                new ChapterQuestDef { id="c2_mower2", ch=2, step="4/4", chName="烘焙起步", text="割草机进化至 T2", gold=240, gem=1, promoteStar=3,
                    progressFn = m => new Vector2Int(Mathf.Min(2, m.GetMowerTier()), 2),
                    targetFn = m => m.GetAnchorPos(m.bindings?.interactionPads, 8, RanchCoords.PxToWorld(960f, 945f, 0f)) },

                // Ch.3 ★3 繁忙直营店
                new ChapterQuestDef { id="c3_cashier", ch=3, step="1/4", chName="雇员减负", text="雇佣 1 名收银员", gold=200,
                    targetBottomStaffBtn = true,
                    progressFn = m => new Vector2Int(Mathf.Min(1, m.GetHelperGroup("cashier").count), 1),
                    targetFn = m => m.PlayerPos },
                new ChapterQuestDef { id="c3_mower", ch=3, step="2/4", chName="雇员减负", text="雇佣 1 名割草工", gold=220,
                    targetBottomStaffBtn = true,
                    progressFn = m => new Vector2Int(Mathf.Min(1, m.GetHelperGroup("mower").count), 1),
                    targetFn = m => m.PlayerPos },
                new ChapterQuestDef { id="c3_cap", ch=3, step="3/4", chName="雇员减负", text="商店扩容至 10 人", gold=260,
                    progressFn = m => new Vector2Int(m.ShopCapLv >= 2 ? 1 : 0, 1),
                    targetFn = m => m.GetAnchorPos(m.bindings?.interactionPads, 13, RanchCoords.PxToWorld(815f, 1425f, 0f)) },
                new ChapterQuestDef { id="c3_rev3k", ch=3, step="4/4", chName="雇员减负", text="单日营收突破 2,200 G", gold=380, gem=3, promoteStar=4,
                    progressFn = m => new Vector2Int(Mathf.Min(2200, m.BestDailyRevenue), 2200),
                    targetFn = m => m.GetCashierCounterPos() },

                // Ch.4 ★4 绵羊织布庄
                new ChapterQuestDef { id="c4_sheep", ch=4, step="1/4", chName="绵羊织布", text="解锁绵羊场", gold=320,
                    progressFn = m => new Vector2Int(m.GetPen("sheep").unlocked ? 1 : 0, 1),
                    targetFn = m => m.GetPen("sheep").managePadPos },
                new ChapterQuestDef { id="c4_loom", ch=4, step="2/4", chName="绵羊织布", text="建造织布机", gold=380,
                    progressFn = m => new Vector2Int(m.GetMachine("loom").unlocked ? 1 : 0, 1),
                    targetFn = m => m.GetMachine("loom").upgPadPos },
                new ChapterQuestDef { id="c4_grass3", ch=4, step="3/4", chName="绵羊织布", text="草质升至 Lv.3 紫花苜蓿", gold=420, gem=2,
                    progressFn = m => new Vector2Int(Mathf.Min(3, m.GrassLv), 3),
                    targetFn = m => m.GetAnchorPos(m.bindings?.interactionPads, 7, new Vector3(-1.80f, 0.05f, -10.60f)) },
                new ChapterQuestDef { id="c4_truck", ch=4, step="4/4", chName="绵羊织布", text="完成 1 笔批发卡车特单", gold=550, gem=5, promoteStar=5,
                    progressFn = m => new Vector2Int(Mathf.Min(1, m.LifetimeTruckOrders), 1),
                    targetFn = m => m.GetAnchorPos(m.bindings?.interactionPads, 14, RanchCoords.PxToWorld(955f, 1555f, 0f)) },

                // Ch.5 ★5 黄金奶酪庄园
                new ChapterQuestDef { id="c5_cow", ch=5, step="1/3", chName="奶牛冲刺", text="解锁奶牛场并建奶酪坊", gold=650, gem=4,
                    progressFn = m => new Vector2Int((m.GetPen("cow").unlocked ? 1 : 0) + (m.GetMachine("cheese_maker").unlocked ? 1 : 0), 2),
                    targetFn = m => m.GetPen("cow").unlocked ? m.GetMachine("cheese_maker").upgPadPos : m.GetPen("cow").managePadPos },
                new ChapterQuestDef { id="c5_staff", ch=5, step="2/3", chName="奶牛冲刺", text="雇佣兽医与保安各 1 人", gold=650, gem=5,
                    targetBottomStaffBtn = true,
                    progressFn = m => new Vector2Int((m.GetHelperGroup("vet").count >= 1 ? 1 : 0) + (m.GetHelperGroup("security").count >= 1 ? 1 : 0), 2),
                    targetFn = m => m.PlayerPos },
                new ChapterQuestDef { id="c5_shop15", ch=5, step="3/3", chName="奶牛冲刺", text="商店扩容至 15 人 (Lv.4)", gold=850, gem=6,
                    progressFn = m => new Vector2Int(Mathf.Min(4, m.ShopCapLv), 4),
                    targetFn = m => m.GetAnchorPos(m.bindings?.interactionPads, 13, RanchCoords.PxToWorld(815f, 1425f, 0f)) },

                // Ch.6 终章
                new ChapterQuestDef { id="c6_stage2", ch=6, step="终章", chName="决战风车花田", text="完成度 ≥65% 且 每分净利 ≥900G", gold=2000, gem=15,
                    progressFn = m => new Vector2Int(m.Stage2Unlocked ? 1 : 0, 1),
                    targetFn = m => m.bindings?.portalStage2 != null ? m.bindings.portalStage2.position : RanchCoords.PxToWorld(1045f, 175f, 0f) }
            };
        }

        // ---- Upgrade & Modal Actions ----
        public bool TryUpgradeMowerStat(string statKey)
        {
            int oldTier = GetMowerTier();
            var mb = SSOT.mower_bench;
            int cost = 0;
            if (statKey == "atk" && MowerAtkLv < mb.atk.max_lv)
            {
                cost = Mathf.RoundToInt(mb.atk.cost_base * Mathf.Pow(mb.atk.cost_mult, MowerAtkLv - 1));
                if (Gold < cost) return false; Gold -= cost; MowerAtkLv++;
            }
            else if (statKey == "rad" && MowerRadLv < mb.radius.max_lv)
            {
                cost = Mathf.RoundToInt(mb.radius.cost_base * Mathf.Pow(mb.radius.cost_mult, MowerRadLv - 1));
                if (Gold < cost) return false; Gold -= cost; MowerRadLv++;
            }
            else if (statKey == "bin" && GrassBinLv < mb.grass_bin.max_lv)
            {
                cost = mb.grass_bin.upgrade_costs[GrassBinLv - 1];
                if (Gold < cost) return false; Gold -= cost; GrassBinLv++;
            }
            else if (statKey == "bag" && CargoBagLv < mb.product_bag.max_lv)
            {
                cost = mb.product_bag.upgrade_costs[CargoBagLv - 1];
                if (Gold < cost) return false; Gold -= cost; CargoBagLv++;
            }
            else return false;

            if (GetMowerTier() > oldTier) ShowToast($"🚜 收割机进化为 T{GetMowerTier()}「{GetMowerTierCfg().name}」！速度与切割全面提升！");
            SaveAutoNow(); OnUiDirty?.Invoke();
            return true;
        }

        public bool TryBuyAnimal(string penKey)
        {
            var pen = GetPen(penKey); if (pen == null || !pen.unlocked) return false;
            int cap = RanchGameplayRules.GetPenAnimalCapacity(pen.cfg.animal_caps, pen.level);
            if (pen.animals.Count >= cap) return false;
            int cost = Mathf.RoundToInt(pen.cfg.buy_base_cost * Mathf.Pow(pen.cfg.buy_cost_mult, Mathf.Max(0, pen.animals.Count - 1)));
            if (Gold < cost) return false;
            Gold -= cost;
            SpawnAnimal(pen);
            AddPopup(pen.centerPos + Vector3.up * 1.5f, $"+1 {pen.animalIcon}！", new Color(1f, 0.94f, 0.5f));
            SaveAutoNow(); OnUiDirty?.Invoke();
            return true;
        }

        public bool TryExpandPen(string penKey)
        {
            var pen = GetPen(penKey);
            if (pen == null || !pen.unlocked || pen.level >= 2 || pen.cfg.expand_costs == null || pen.level + 1 >= pen.cfg.expand_costs.Length) return false;
            int cost = pen.cfg.expand_costs[pen.level + 1];
            if (Gold < cost) return false;

            // Single transaction: charge, expand visuals/bounds, raise feed capacity and fill new animal slots.
            Gold -= cost;
            pen.level++;
            ApplyPenExpansionState(pen, true);
            SpawnAnimalsToCapacity(pen);
            AddPopup(pen.centerPos + Vector3.up * 1.6f, $"📐 围栏扩建 Lv.{pen.level + 1}！", new Color(1f, 0.94f, 0.5f));
            SaveAutoNow(); OnUiDirty?.Invoke();
            return true;
        }

        public bool TryUpgradePenQty(string penKey)
        {
            var pen = GetPen(penKey); if (pen == null || pen.qtyLv >= 4) return false;
            int cost = pen.cfg.qty_upgrade_costs[pen.qtyLv];
            if (Gold < cost) return false;
            Gold -= cost; pen.qtyLv++;
            AddPopup(pen.centerPos + Vector3.up * 1.6f, $"📦 产量升至 ×{pen.qtyLv}！", new Color(1f, 0.94f, 0.5f));
            SaveAutoNow(); OnUiDirty?.Invoke();
            return true;
        }

        public bool TryHireHelper(string roleId)
        {
            var grp = GetHelperGroup(roleId); if (grp == null || grp.count >= grp.cfg.max_count) return false;
            int cost = Mathf.RoundToInt(grp.cfg.first_hire_cost * Mathf.Pow(SSOT.helpers.hire_cost_mult, grp.count));
            if (Gold < cost) return false;
            Gold -= cost; grp.count++;
            SpawnHelperUnit(grp);
            ShowToast($"👷 已雇佣 {grp.cfg.name} ({grp.count}/{grp.cfg.max_count})！");
            SaveAutoNow(); OnUiDirty?.Invoke();
            return true;
        }

        public bool TryUpgradeHelperSpeed(string roleId)
        {
            var grp = GetHelperGroup(roleId); if (grp == null || grp.count == 0 || grp.speedLv >= SSOT.helpers.speed_max_lv) return false;
            int cost = Mathf.RoundToInt(grp.cfg.speed_base_cost * Mathf.Pow(SSOT.helpers.speed_cost_mult, grp.speedLv - 1));
            if (Gold < cost) return false;
            Gold -= cost; grp.speedLv++;
            SaveAutoNow(); OnUiDirty?.Invoke();
            return true;
        }

        public bool TryUpgradeShopCapacity()
        {
            var sc = SSOT.shop_and_events.shop_capacity_levels;
            if (ShopCapLv >= sc.max_lv) return false;
            int cost = sc.upgrade_costs[ShopCapLv];
            if (Gold < cost) return false;
            Gold -= cost; ShopCapLv++;
            ShowToast($"🏪 商店排队容量升至 Lv.{ShopCapLv}，最多可容纳 {GetMaxShopCustomers()} 位顾客！");
            SaveAutoNow(); RefreshActivePads(); SyncPadVisuals(); OnUiDirty?.Invoke();
            return true;
        }

        public bool TryUpgradeTalent(string key)
        {
            var trees = SSOT.wholesale_and_diamonds.cross_stage_talents.trees;
            TalentTreeConfig tr = key == "speed" ? trees.speed : (key == "wage" ? trees.wage : (key == "shelf" ? trees.shelf : trees.grass));
            int lv = key == "speed" ? TalentSpeed : (key == "wage" ? TalentWage : (key == "shelf" ? TalentShelf : TalentGrass));
            if (lv >= tr.max_lv) return false;
            int cost = tr.costs[lv];
            if (Diamonds < cost) return false;
            Diamonds -= cost;
            if (key == "speed") TalentSpeed++;
            else if (key == "wage") TalentWage++;
            else if (key == "shelf") TalentShelf++;
            else TalentGrass++;
            SaveAutoNow(); OnUiDirty?.Invoke();
            return true;
        }

        /// <summary>零 GC：检查当前是否有任一员工可雇佣或可提速升级（用于底部 Btn_Staff 小红点）。</summary>
        public bool CanUpgradeAnyStaff()
        {
            if (IsV10Running) return false;
            if (SSOT == null || SSOT.helpers == null) return false;
            float hireMult = SSOT.helpers.hire_cost_mult;
            float spdMult = SSOT.helpers.speed_cost_mult;
            int spdMax = SSOT.helpers.speed_max_lv;
            for (int i = 0; i < HelperGroups.Count; i++)
            {
                var grp = HelperGroups[i];
                if (grp == null || grp.cfg == null) continue;
                if (grp.count < grp.cfg.max_count)
                {
                    int hCost = Mathf.RoundToInt(grp.cfg.first_hire_cost * Mathf.Pow(hireMult, grp.count));
                    if (Gold >= hCost) return true;
                }
                if (grp.count > 0 && grp.speedLv < spdMax)
                {
                    int sCost = Mathf.RoundToInt(grp.cfg.speed_base_cost * Mathf.Pow(spdMult, grp.speedLv - 1));
                    if (Gold >= sCost) return true;
                }
            }
            return false;
        }

        /// <summary>零 GC：检查当前是否存在「已解锁、未达本关上限且蓝钻足够」的全局天赋（委托 TalentManager 统一双锁口径）。</summary>
        public bool CanUpgradeAnyTalent() => TalentManager.Instance.HasAnyUpgradeableTalent(Diamonds);

        public bool TryUpgradePenTrough(string penKey)
        {
            var pen = GetPen(penKey);
            if (pen == null || !pen.unlocked || pen.troughLv >= pen.cfg.trough_caps.Length - 1) return false;
            int cost = pen.cfg.trough_upgrade_costs[pen.troughLv + 1];
            if (Gold < cost) return false;
            Gold -= cost;
            pen.troughLv++;
            SaveAutoNow(); OnUiDirty?.Invoke();
            AddPopup(pen.troughPos + Vector3.up * 1.4f, $"🪵 食槽Lv.{pen.troughLv + 1}", new Color(1f, 0.92f, 0.5f));
            return true;
        }

        public int DepositBagToWarehouse()
        {
            // 可见存入：从玩家背后箱子逐件抛物线飞进红谷仓，起飞时扣背包、落地时入仓库！
            Vector3 whTarget = GetBarnWarehousePos() + Vector3.up * 0.95f;
            int totalQueued = 0;
            for (int i = 0; i < ProductMeta.Count; i++)
            {
                ProductType pt = (ProductType)i;
                int avail = PlayerBag[i];
                int space = WarehouseCap - GetWarehouseTotal() - totalQueued;
                int send = Mathf.Min(avail, Mathf.Max(0, space));
                if (send <= 0) continue;
                totalQueued += send;
                int pIdx = i;
                QueueDelivery(GetLiveBasketLaunchPos(pt), whTarget, pt, send,
                    idx => { WarehouseItems[pIdx]++; OnUiDirty?.Invoke(); },
                    0.107f, () => GetLiveBasketLaunchPos(pt),
                    onLaunch: () => { if (PlayerBag[pIdx] > 0) PlayerBag[pIdx]--; });
            }
            return totalQueued;
        }

        public int WithdrawFromWarehouse(ProductType pt)
        {
            // 可见取出：从红谷仓逐件跳到玩家背后箱子上，起飞时扣仓库、落地时入背包！
            int idx = (int)pt;
            int take = Mathf.Min(GetMaxCargoBag() - GetTotalBagCount(), WarehouseItems[idx]);
            if (take <= 0) return 0;
            Vector3 whStart = GetBarnWarehousePos() + Vector3.up * 0.95f;
            QueueDelivery(whStart, GetLiveBasketLaunchPos(pt), pt, take,
                _ => { PlayerBag[idx]++; OnUiDirty?.Invoke(); },
                0.107f, null, _ => GetLiveBasketLaunchPos(pt),
                onLaunch: () => { if (WarehouseItems[idx] > 0) WarehouseItems[idx]--; });
            return take;
        }

        public bool TryUpgradeWarehouseCap()
        {
            var wh = SSOT.shop_and_events.warehouse;
            int cost = Mathf.RoundToInt(wh.upgrade_cost_base * Mathf.Pow(wh.upgrade_cost_mult, WarehouseLevel - 1));
            if (Gold < cost) return false;
            Gold -= cost; WarehouseLevel++; WarehouseCap += wh.cap_step;
            SaveAutoNow(); OnUiDirty?.Invoke();
            return true;
        }

        public void OpenAdConfirm(string slotKey, bool isField, string title, string desc)
        {
            // V9.1：旅游大巴全天候可召唤，助力后期爆发节奏
            if (slotKey == "wholesale_2x" && TruckTodayCount >= SSOT.wholesale_and_diamonds.max_trucks_per_game_day)
            {
                ShowToast("🚚 今日采购车班次已满，明早再来！"); _padCds["ad_wholesale_2x"] = 3f; return;
            }
            var q = Ads.CheckQuota(slotKey, isField);
            if (!q.Available) { ShowToast("⏳ " + q.Reason); _padCds["ad_" + slotKey] = 3f; return; }
            PendingAdSlot = slotKey; PendingAdIsField = isField; PendingAdTitle = title; PendingAdDesc = desc;
            OpenModal(RanchModalType.Ad);
        }

        public void ConfirmPendingAd()
        {
            if (ActiveModal != RanchModalType.Ad) return;
            string slot = PendingAdSlot; bool isField = PendingAdIsField;
            Ads.ShowRewardedAd(slot, isField, ok =>
            {
                CloseModal();
                if (!ok) { ShowToast("⏳ 广告不可用"); return; }
                if (slot == "tour_bus")
                {
                    _busActive = true; _busPhase = "arrive"; _busTimer = 0f; _busDropped = 0;
                    float busZ = (bindings != null && bindings.streetLaneCar != null) ? bindings.streetLaneCar.position.z : -30.7f;
                    _busPos = new Vector3(-18.5f, 0.04f, busZ);
                    GameObject busPrefab = (bindings != null && bindings.prefabTourBus != null) ? bindings.prefabTourBus : bindings?.prefabPickup;
                    if (_busVisual == null) _busVisual = SpawnSimpleVisual("TouristBus", busPrefab, _busPos, 4.4f, 90f, new Color(1f, 0.62f, 0.12f));
                    _busVisual.gameObject.SetActive(true);
                    ShowToast("🚌 旅游观光大巴进站（14位游客）！");
                }
                else if (slot == "wholesale_2x")
                {
                    TruckState = "ready"; TruckStayLeft = SSOT.wholesale_and_diamonds.stay_sec; TruckCdLeft = 0f; TruckDoubleNext = true;
                    if (TruckOrder == null) TruckOrder = GenerateWholesaleOrder();
                    ShowToast("💎 批发收购车立刻停靠，本车钻石 ×2！");
                }
                else if (slot == "speed") { BuffSpeedLeft = 180f; ShowToast("⚡ 极速疾跑已激活 (180秒)！"); }
                else if (slot == "drone") { BuffDroneLeft = 180f; ShowToast("🛸 自动割草无人机起飞 (180秒)！"); }
                else if (slot == "frenzy") { BuffFrenzyLeft = 60f; ShowToast("🔥 狂暴刀片已激活 (60秒)！"); }
            });
        }

        // ---- Pens, Animals, Poops & Timed Healing ----
        private void SpawnAnimal(PenRuntime pen)
        {
            // Spawn directly in the current level's East-anchored roaming bounds.
            // 任务二.1：出生点同样避开食槽/鸡舍障碍区（与巡逻采样同一套判定）。
            Vector3 p = SampleOpenRoamTarget(pen);
            p.y = 0.04f;
            ClampAnimalInsidePen(ref p, pen);
            GameObject prefab = pen.key == "cow" ? bindings?.prefabCow : (pen.key == "sheep" ? bindings?.prefabSheep : bindings?.prefabChicken);
            // 1.6x hero animal sizing so plump hens, fluffy sheep & cows dominate the pen silhouette
            float sz = pen.key == "cow" ? 2.40f : (pen.key == "sheep" ? 1.78f : 0.96f);
            Transform vis = SpawnSimpleVisual($"Animal_{pen.key}", prefab, p, sz, UnityEngine.Random.Range(0f, 360f), Color.white);
            Transform shTf = vis != null ? vis.Find("BlobShadow") : null;
            if (vis != null && shTf == null)
            {
                ConfigureRuntimeBlobShadow(vis, $"Animal_{pen.key}", sz);
                shTf = vis.Find("BlobShadow");
            }
            Transform woolTf = (pen.key == "sheep" && vis != null) ? vis.Find("SheepWoolShell") : null;
            pen.animals.Add(new AnimalRuntime
            {
                pos = p, targetPos = p, yawDeg = UnityEngine.Random.Range(0f, 360f),
                sickTimer = UnityEngine.Random.Range(SSOT.pens.sick_interval_sec[0], SSOT.pens.sick_interval_sec[1]),
                roamTimer = UnityEngine.Random.Range(1f, 3f), visual = vis,
                baseScale = vis != null ? vis.localScale : Vector3.one,
                shadowVisual = shTf,
                shadowBaseLocalScale = shTf != null ? shTf.localScale : Vector3.one,
                woolShell = woolTf, woolBaseScale = woolTf != null ? woolTf.localScale : Vector3.one
            });
        }

        private void SpawnGroundEgg(PenRuntime pen, Vector3 pos)
        {
            Transform vis = (bindings != null && bindings.prefabEgg != null)
                ? SpawnSimpleVisual("GroundEgg", bindings.prefabEgg, new Vector3(pos.x, 0.04f, pos.z), 0.28f, UnityEngine.Random.Range(0f, 360f), new Color(1f, 0.96f, 0.84f))
                : SpawnPrimitiveToken("GroundEgg", PrimitiveType.Sphere, pos + Vector3.up * 0.10f, new Vector3(0.17f, 0.21f, 0.17f), new Color(1f, 0.96f, 0.84f));
            pen.groundEggs.Add(new WorldToken { pos = pos, prod = ProductType.Egg, visual = vis });
            RanchVfxController.Instance.PlayProduceSparkle(pos, 5);
        }

        private void SpawnPoop(PenRuntime pen, Vector3 pos)
        {
            // Compact, muted warm-tan Meshy swirl poop (fallback sphere only if prefab unbound)
            Transform vis = bindings?.prefabPoop != null
                ? SpawnSimpleVisual("AnimalPoop", bindings.prefabPoop, new Vector3(pos.x, 0.04f, pos.z), 0.42f, UnityEngine.Random.Range(0f, 360f), new Color(0.58f, 0.45f, 0.32f))
                : SpawnPrimitiveToken("AnimalPoop", PrimitiveType.Sphere, pos + Vector3.up * 0.07f, new Vector3(0.20f, 0.13f, 0.20f), new Color(0.58f, 0.45f, 0.32f));
            pen.poops.Add(new WorldToken { pos = pos, visual = vis });
        }

        private void UpdatePensAndAnimals(float dt, bool night)
        {
            var poopCfg = SSOT.pens.poop_system;
            float cleanR = RanchCoords.PxToMeters(poopCfg.player_clean_radius_px);

            for (int pi = 0; pi < Pens.Count; pi++)
            {
                var pen = Pens[pi];
                if (!pen.unlocked) continue;
                int tCap = pen.cfg.trough_caps[pen.troughLv];

                if (pen.fertilizerBoostLeft > 0f)
                    pen.fertilizerBoostLeft = Mathf.Max(0f, pen.fertilizerBoostLeft - dt);

                // 交互点规则：完全停止状态停留 1.5s 才开始交互，移动或离开立即结束/重置
                Vector3 troughZoneCenter = pen.troughPos;
                bool inTroughZone = IsPlayerInItemZone($"trough_{pi}", troughZoneCenter, 1.65f);
                if (PlayerGrass > 0 && inTroughZone && IsPlayerStopped && pen.troughGrass < tCap && !HasActiveStreamForZone($"trough_{pi}"))
                {
                    pen.dropHold += dt / InteractionConfirmHoldSec;
                    if (pen.dropHold >= 1f)
                    {
                        pen.dropHold = 0f;
                        int give = Mathf.Min(PlayerGrass, Mathf.FloorToInt(tCap - pen.troughGrass));
                        if (give > 0)
                        {
                            var targetPen = pen;
                            int penVisIdx = PenVisualIndex(pen);
                            int packets = Mathf.Min(give, 18);
                            int baseBatch = give / packets;
                            int rem = give % packets;
                            int launchedIdx = 0;
                            QueueDelivery(GetLiveBasketLaunchPos(ProductType.HayBale), pen.troughPos + Vector3.up * 0.55f, ProductType.HayBale, packets,
                                idx =>
                                {
                                    int qty = baseBatch + (idx < rem ? 1 : 0);
                                    targetPen.troughGrass = Mathf.Min(tCap, targetPen.troughGrass + qty);
                                    BounceTroughHay(penVisIdx);
                                }, 0.068f, () => GetLiveBasketLaunchPos(ProductType.HayBale),
                                zoneTag: $"trough_{pi}", zoneCenter: troughZoneCenter, zoneRadius: 1.65f,
                                onLaunch: () =>
                                {
                                    int qty = baseBatch + (launchedIdx < rem ? 1 : 0);
                                    launchedIdx++;
                                    PlayerGrass = Mathf.Max(0, PlayerGrass - qty);
                                });
                        }
                    }
                }
                else pen.dropHold = 0f;

                // Player picks ground eggs（经过即吸）
                if (pen.key == "chicken")
                {
                    for (int i = pen.groundEggs.Count - 1; i >= 0; i--)
                    {
                        if (FlatDist(PlayerPos, pen.groundEggs[i].pos) <= 1.35f && GetTotalBagCount() < GetMaxCargoBag())
                        {
                            var eg = pen.groundEggs[i]; pen.groundEggs.RemoveAt(i);
                            if (eg.visual != null) Destroy(eg.visual.gameObject);
                            Vector3 dst = GetLiveBasketLaunchPos(ProductType.Egg);
                            SpawnFlyingDrop(eg.pos + Vector3.up * 0.15f, dst, ProductType.Egg, () => { PlayerBag[(int)ProductType.Egg]++; OnUiDirty?.Invoke(); }, exactEnd: true, liveEndGetter: () => GetLiveBasketLaunchPos(ProductType.Egg));
                        }
                    }
                }

                // V9.1 粪便福利化：清理粪便获得额外绿钞 + 加速肥料（围栏动物产速 ×1.6 持续 12s）
                for (int i = pen.poops.Count - 1; i >= 0; i--)
                {
                    if (FlatDist(PlayerPos, pen.poops[i].pos) <= Mathf.Max(cleanR, 1.25f))
                    {
                        var po = pen.poops[i]; pen.poops.RemoveAt(i);
                        if (po.visual != null) Destroy(po.visual.gameObject);
                        int bonus = Mathf.RoundToInt(8 * Mathf.Max(1, RanchStar) * TalentManager.Instance.GetMultiplier(TalentType.NightDewBlessing));
                        Gold += bonus;
                        RecordSale(null, 0, bonus);
                        pen.fertilizerBoostLeft = Mathf.Max(pen.fertilizerBoostLeft, 12f);
                        OnCashPickedUp?.Invoke(po.pos + Vector3.up * 0.25f, bonus);
                        RanchVfxController.Instance.PlayCashPop(po.pos, 5);
                        AddPopup(po.pos + Vector3.up * 0.9f, $"🌱 加速肥 +{bonus}G", new Color(0.56f, 0.98f, 0.56f));
                        OnUiDirty?.Invoke();
                    }
                }

                int eggCap = pen.cfg.floor_egg_caps != null && pen.cfg.floor_egg_caps.Length > pen.level ? pen.cfg.floor_egg_caps[pen.level] : 99;
                int mealCost = pen.cfg.grass_per_eat; // Fixed meal cost (NOT multiplied by qtyLv!)
                float fertMult = (pen.fertilizerBoostLeft > 0f ? 1.6f : 1.0f) * TalentManager.Instance.GetMultiplier(TalentType.BountifulPasture);
                float animalSoftPushR = pen.key == "cow" ? 1.10f : (pen.key == "sheep" ? 0.90f : 0.72f);
                float animalSepDist = pen.key == "cow" ? 1.55f : (pen.key == "sheep" ? 1.18f : 0.78f);
                float troughSpreadZ = pen.key == "cow" ? 0.95f : (pen.key == "sheep" ? 0.78f : 0.56f);

                // Check whether player is currently inside this pen (with small gate tolerance)
                GetPenSafeBounds(pen, out float pMinX, out float pMaxX, out float pMinZ, out float pMaxZ);
                bool playerInThisPen = PlayerPos.x >= pMinX - 0.55f && PlayerPos.x <= pMaxX + 0.55f
                                    && PlayerPos.z >= pMinZ - 0.55f && PlayerPos.z <= pMaxZ + 0.55f;

                for (int ai = 0; ai < pen.animals.Count; ai++)
                {
                    var a = pen.animals[ai];
                    a.beingHealed = false;
                    if (a.state == "sick") { a.state = "hungry"; a.healProgress = 0f; }

                    // 软碰撞：仅当动物贴到玩家脚底时轻柔让路，杜绝卡鸡
                    float pdx = a.pos.x - PlayerPos.x;
                    float pdz = a.pos.z - PlayerPos.z;
                    float pDistSq = pdx * pdx + pdz * pdz;
                    float pDist = Mathf.Sqrt(pDistSq);
                    if (pDistSq < animalSoftPushR * animalSoftPushR)
                    {
                        float nx = pDist > 0.001f ? pdx / pDist : Mathf.Cos(ai * 2.1f);
                        float nz = pDist > 0.001f ? pdz / pDist : Mathf.Sin(ai * 2.1f);
                        float pushStep = Mathf.Max(0.02f, (animalSoftPushR - pDist) * 5.5f * dt);
                        a.pos.x += nx * pushStep;
                        a.pos.z += nz * pushStep;
                        ClampAnimalInsidePen(ref a.pos, pen);
                    }

                    // Shear / milk harvest（经过即吸）
                    if (a.state == "ready" && FlatDist(PlayerPos, a.pos) <= 1.40f && GetTotalBagCount() < GetMaxCargoBag())
                    {
                        int cnt = Mathf.Min(pen.qtyLv, GetMaxCargoBag() - GetTotalBagCount());
                        PlayerBag[(int)pen.rawProduct] += cnt;
                        a.state = "hungry";
                        AddPopup(a.pos + Vector3.up * 1.3f, $"+{cnt}{ProductMeta.Icons[(int)pen.rawProduct]}", new Color(1f, 0.96f, 0.72f));
                        OnUiDirty?.Invoke();
                    }

                    // V9.1 夜晚不停工：动物 24 小时照常进食与产出
                    if (a.state == "hungry")
                    {
                        bool eggFull = pen.key == "chicken" && pen.groundEggs.Count >= eggCap;
                        if (!eggFull && pen.troughGrass >= mealCost)
                        {
                            // 优先铁律：一旦食槽里有草料，无条件优先去吃食槽（即使玩家在圈内），并错开槽前站位防叠罗汉！
                            float zSpread = ((ai % 3) - 1) * troughSpreadZ;
                            Vector3 eatPos = pen.troughPos + new Vector3(-0.80f, 0f, zSpread);
                            ClampAnimalInsidePen(ref eatPos, pen);
                            a.targetPos = eatPos;
                            if (MoveEntity(ref a.pos, ref a.yawDeg, eatPos, 2.3f, dt, penAnimal: true) < 0.65f)
                            {
                                pen.troughGrass -= mealCost; a.state = "producing"; a.cd = pen.cfg.prod_cd_sec;
                            }
                        }
                        else if (playerInThisPen)
                        {
                            // 食槽空着且玩家进圈 -> 饥饿动物错开角度围在玩家周围跟随（防重叠）
                            float ringAng = ai * 2.39996f;
                            float ringR = animalSepDist * 0.95f;
                            Vector3 followTarget = new Vector3(PlayerPos.x + Mathf.Cos(ringAng) * ringR, 0f, PlayerPos.z + Mathf.Sin(ringAng) * ringR);
                            ClampAnimalInsidePen(ref followTarget, pen);
                            float distToSlot = FlatDist(a.pos, followTarget);
                            float followSpd = pen.key == "chicken" ? 2.8f : (pen.key == "sheep" ? 2.4f : 2.1f);
                            if (distToSlot > 0.35f)
                            {
                                a.targetPos = followTarget;
                                MoveEntity(ref a.pos, ref a.yawDeg, followTarget, followSpd, dt, penAnimal: true);
                            }
                            else
                            {
                                a.targetPos = a.pos;
                                float lookYaw = Mathf.Atan2(PlayerPos.x - a.pos.x, PlayerPos.z - a.pos.z) * Mathf.Rad2Deg;
                                a.yawDeg = Mathf.MoveTowardsAngle(a.yawDeg, lookYaw, 320f * dt);
                            }
                        }
                        else RoamAnimal(a, pen, 0.65f, dt);
                    }
                    else if (a.state == "producing")
                    {
                        // 不饿时玩家走近 -> 快速朝反方向逃离（仍严格锁在围栏内！）
                        float fleeR = 2.8f;
                        if (pDist < fleeR)
                        {
                            float fx = pDist > 0.001f ? pdx / pDist : Mathf.Cos(ai * 2.1f);
                            float fz = pDist > 0.001f ? pdz / pDist : Mathf.Sin(ai * 2.1f);
                            Vector3 fleeTarget = new Vector3(a.pos.x + fx * 3.2f, 0f, a.pos.z + fz * 3.2f);
                            ClampAnimalInsidePen(ref fleeTarget, pen);
                            // If cornered against a wall, slide tangentially away from player along the pen interior
                            if (FlatDist(a.pos, fleeTarget) < 0.35f)
                            {
                                float tx = -fz;
                                float tz = fx;
                                Vector3 candA = new Vector3(a.pos.x + tx * 2.6f, 0f, a.pos.z + tz * 2.6f);
                                Vector3 candB = new Vector3(a.pos.x - tx * 2.6f, 0f, a.pos.z - tz * 2.6f);
                                ClampAnimalInsidePen(ref candA, pen);
                                ClampAnimalInsidePen(ref candB, pen);
                                fleeTarget = FlatDist(candA, PlayerPos) >= FlatDist(candB, PlayerPos) ? candA : candB;
                            }
                            float fleeSpd = pen.key == "chicken" ? 3.8f : (pen.key == "sheep" ? 3.2f : 2.8f);
                            a.targetPos = fleeTarget;
                            MoveEntity(ref a.pos, ref a.yawDeg, fleeTarget, fleeSpd, dt, penAnimal: true);
                        }
                        else RoamAnimal(a, pen, 0.85f, dt);

                        a.cd -= dt * fertMult;
                        if (a.cd <= 0f)
                        {
                            if ((QuestIdx >= 2 || FreeExploreUnlocked) && pen.poops.Count < poopCfg.max_poops_per_pen && UnityEngine.Random.value < poopCfg.poop_chance_on_prod)
                            {
                                SpawnPoop(pen, a.pos + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), 0f, UnityEngine.Random.Range(-0.5f, 0.5f)));
                            }
                            if (pen.key == "chicken")
                            {
                                for (int k = 0; k < pen.qtyLv && pen.groundEggs.Count < eggCap; k++)
                                    SpawnGroundEgg(pen, a.pos + new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), 0f, UnityEngine.Random.Range(-0.6f, 0.6f)));
                                a.state = "hungry";
                            }
                            else a.state = "ready";
                        }
                    }
                    else if (a.state == "ready")
                    {
                        // 已吃饱可收获：走近时也会较快闪避（速度略低于玩家，仍可顺畅剪毛/挤奶）
                        float fleeR = 2.4f;
                        if (pDist < fleeR)
                        {
                            float fx = pDist > 0.001f ? pdx / pDist : Mathf.Cos(ai * 2.1f);
                            float fz = pDist > 0.001f ? pdz / pDist : Mathf.Sin(ai * 2.1f);
                            Vector3 fleeTarget = new Vector3(a.pos.x + fx * 2.6f, 0f, a.pos.z + fz * 2.6f);
                            ClampAnimalInsidePen(ref fleeTarget, pen);
                            float fleeSpd = pen.key == "chicken" ? 2.4f : (pen.key == "sheep" ? 2.2f : 2.0f);
                            a.targetPos = fleeTarget;
                            MoveEntity(ref a.pos, ref a.yawDeg, fleeTarget, fleeSpd, dt, penAnimal: true);
                        }
                        else RoamAnimal(a, pen, 0.45f, dt);
                    }

                    // Hard safety clamp: animals can NEVER escape their pen fence!
                    ClampAnimalInsidePen(ref a.pos, pen);
                    ClampAnimalInsidePen(ref a.targetPos, pen);
                }

                // 动物之间柔和分离（零 GC），杜绝跟随/觅食/漫游/逃跑时叠成一团
                float sepSq = animalSepDist * animalSepDist;
                for (int i = 0; i < pen.animals.Count; i++)
                {
                    var aiObj = pen.animals[i];
                    for (int j = i + 1; j < pen.animals.Count; j++)
                    {
                        var ajObj = pen.animals[j];
                        float dx = ajObj.pos.x - aiObj.pos.x;
                        float dz = ajObj.pos.z - aiObj.pos.z;
                        float dSq = dx * dx + dz * dz;
                        if (dSq < sepSq)
                        {
                            float d = Mathf.Sqrt(dSq);
                            float nx, nz;
                            if (d > 0.001f) { nx = dx / d; nz = dz / d; }
                            else
                            {
                                float ang = (i * 1.9f + j * 2.7f);
                                nx = Mathf.Cos(ang); nz = Mathf.Sin(ang);
                            }
                            float push = Mathf.Min(0.18f, (animalSepDist - d) * 0.5f * Mathf.Clamp01(dt * 8.0f));
                            aiObj.pos.x -= nx * push; aiObj.pos.z -= nz * push;
                            ajObj.pos.x += nx * push; ajObj.pos.z += nz * push;
                            ClampAnimalInsidePen(ref aiObj.pos, pen);
                            ClampAnimalInsidePen(ref ajObj.pos, pen);
                        }
                    }
                }

                // Now sync animal visuals & flat ground shadows after final separated positions
                for (int ai = 0; ai < pen.animals.Count; ai++)
                {
                    var a = pen.animals[ai];

                    if (a.visual != null)
                    {
                        // Species-distinct lively procedural animation (walk hop, pecking, eating dip, ready bob, sick sway, breathing)
                        bool isChicken = pen.key == "chicken";
                        bool isSheep = pen.key == "sheep";
                        float spd = isChicken ? 8.8f : (isSheep ? 5.6f : 3.6f);
                        float phase = Time.time * spd + ai * 1.73f + pi * 0.97f;
                        bool moving = FlatDist(a.pos, a.targetPos) > 0.28f;
                        bool nearTrough = !moving && FlatDist(a.pos, pen.troughPos) < 1.45f && a.state != "sick";

                        // Check if this animal uses a real Meshy rigged Animator (Cow / Sheep)
                        if (a.anim == null) a.anim = a.visual.GetComponentInChildren<Animator>(true);
                        bool hasRigAnim = a.anim != null && a.anim.runtimeAnimatorController != null;
                        if (hasRigAnim)
                        {
                            if (!a.animParamsCached)
                            {
                                a.animParamsCached = true;
                                var aps = a.anim.parameters;
                                for (int pIdx = 0; pIdx < aps.Length; pIdx++)
                                {
                                    int h = aps[pIdx].nameHash;
                                    if (h == AniIsMovingHash) a.hasAnimIsMoving = true;
                                    else if (h == AniIsEatingHash) a.hasAnimIsEating = true;
                                }
                            }
                            if (a.hasAnimIsMoving) a.anim.SetBool(AniIsMovingHash, moving);
                            if (a.hasAnimIsEating) a.anim.SetBool(AniIsEatingHash, nearTrough);
                        }

                        float hopY = 0f;
                        float pitchTilt = 0f;
                        float rollTilt = 0f;
                        float squashY = 1f;

                        if (hasRigAnim)
                        {
                            // Rigged Cow/Sheep: let Meshy skeleton animate Idle/Walk/Eat cleanly!
                            // Only layer subtle game-state feedback (sick droop / ready Q-pulse).
                            if (a.state == "sick")
                            {
                                rollTilt = Mathf.Sin(phase * 0.55f) * 6f;
                                pitchTilt = 5f + Mathf.Sin(phase * 0.4f) * 2.5f;
                                squashY = 0.94f + Mathf.Sin(phase * 0.6f) * 0.02f;
                            }
                            else if (a.state == "ready")
                            {
                                float pulse = Mathf.Sin(phase * 0.85f);
                                squashY = 1f + pulse * 0.045f;
                            }
                        }
                        else if (a.state == "sick")
                        {
                            // Droopy slow sway + slight crouch
                            rollTilt = Mathf.Sin(phase * 0.45f) * 10f;
                            pitchTilt = 8f + Mathf.Sin(phase * 0.35f) * 4f;
                            squashY = 0.91f + Mathf.Sin(phase * 0.6f) * 0.03f;
                        }
                        else if (moving)
                        {
                            // Lively bounce walk cycle
                            float bounce = Mathf.Abs(Mathf.Sin(phase));
                            hopY = bounce * (isChicken ? 0.16f : (isSheep ? 0.11f : 0.07f));
                            pitchTilt = Mathf.Sin(phase) * (isChicken ? 12f : (isSheep ? 6f : 4.5f));
                            rollTilt = Mathf.Cos(phase) * (isChicken ? 9f : (isSheep ? 8f : 4.5f));
                            squashY = 0.95f + bounce * 0.10f;
                        }
                        else if (nearTrough)
                        {
                            // Rhythmic eating dip toward trough
                            float peck = Mathf.Max(0f, Mathf.Sin(phase * 1.35f));
                            pitchTilt = peck * (isChicken ? 28f : 16f);
                            hopY = peck * (isChicken ? 0.04f : 0.015f);
                            squashY = 1f - peck * 0.07f;
                        }
                        else
                        {
                            // Idle breathing + chicken pecking + cow head nod + ready happy pulse
                            float breath = Mathf.Sin(phase * 0.65f);
                            if (isChicken)
                            {
                                float peckWave = Mathf.Max(0f, Mathf.Sin(phase * 0.72f) - 0.35f) / 0.65f;
                                pitchTilt = peckWave * 26f;
                                rollTilt = Mathf.Sin(phase * 0.42f) * 5f;
                                hopY = Mathf.Max(0f, Mathf.Sin(phase * 0.9f) - 0.7f) * 0.18f;
                            }
                            else if (isSheep)
                            {
                                pitchTilt = breath * 4.5f;
                                rollTilt = Mathf.Sin(phase * 0.45f) * 4f;
                            }
                            else
                            {
                                pitchTilt = breath * 7.5f;
                                rollTilt = Mathf.Sin(phase * 0.35f) * 3f;
                            }
                            squashY = 1f + breath * (a.state == "ready" ? 0.065f : 0.038f);
                            if (a.state == "ready")
                                hopY += Mathf.Abs(Mathf.Sin(phase * 0.9f)) * 0.06f;
                        }

                        float invXZ = 1f / Mathf.Sqrt(Mathf.Clamp(squashY, 0.85f, 1.15f));
                        a.visual.position = new Vector3(a.pos.x, a.pos.y + hopY, a.pos.z);
                        a.visual.rotation = Quaternion.Euler(pitchTilt, a.yawDeg, rollTilt);
                        Vector3 bs = a.baseScale.sqrMagnitude > 0.0001f ? a.baseScale : Vector3.one;
                        a.visual.localScale = new Vector3(bs.x * invXZ, bs.y * squashY, bs.z * invXZ);

                        // Keep animal's BlobShadow strictly pinned FLAT on the ground during hops/pecks!
                        if (a.shadowVisual == null)
                        {
                            a.shadowVisual = a.visual.Find("BlobShadow");
                            if (a.shadowVisual != null) a.shadowBaseLocalScale = a.shadowVisual.localScale;
                        }
                        if (a.shadowVisual != null)
                        {
                            float shrink = Mathf.Clamp(1f - hopY * 0.85f, 0.72f, 1f);
                            a.shadowVisual.position = new Vector3(a.pos.x, 0.056f, a.pos.z);
                            a.shadowVisual.rotation = Quaternion.Euler(90f, a.yawDeg, 0f);
                            a.shadowVisual.localScale = a.shadowBaseLocalScale * shrink;
                        }

                        // Dynamic sheep wool ball scaling: shrinks to 50% immediately when sheared, puffs back up to 100% as wool grows!
                        if (a.woolShell != null)
                        {
                            float prodRatio = 1f - Mathf.Clamp01(a.cd / Mathf.Max(0.5f, pen.cfg.prod_cd_sec));
                            float targetWoolRatio = a.state == "ready" ? 1f
                                : (a.state == "producing" ? Mathf.Clamp01(0.50f + 0.50f * prodRatio) : 0.50f);
                            Vector3 tgtScale = a.woolBaseScale * targetWoolRatio;
                            a.woolShell.localScale = Vector3.Lerp(a.woolShell.localScale, tgtScale, Mathf.Clamp01(dt * 10f));
                        }
                    }
                }
            }
        }

        /// <summary>任务二.2：只在可行走边界内且不落进障碍区的点采样（最多 8 次），失败回退围栏空旷中心。</summary>
        private Vector3 SampleOpenRoamTarget(PenRuntime pen)
        {
            GetPenSafeBounds(pen, out float minX, out float maxX, out float minZ, out float maxZ);
            for (int tries = 0; tries < 8; tries++)
            {
                Vector3 p = new Vector3(UnityEngine.Random.Range(minX, maxX), 0f, UnityEngine.Random.Range(minZ, maxZ));
                if (!IsInPenObstacle(pen, p)) return p;
            }
            return new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f);
        }

        private static bool IsInPenObstacle(PenRuntime pen, Vector3 p)
        {
            var rects = pen.obstacleRects;
            for (int i = 0; i < rects.Count; i++)
                if (rects[i].Contains(new Vector2(p.x, p.z))) return true;
            return false;
        }

        private void RoamAnimal(AnimalRuntime a, PenRuntime pen, float speed, float dt)
        {
            a.roamTimer -= dt;
            bool wantsMove = FlatDist(a.pos, a.targetPos) >= 0.35f;

            // 任务二.2 卡顿检测：处于移动状态但连续 0.4s 水平位移 < 0.05m -> 中断当前目标，
            // 短暂 Idle 0.8~1.5s 后由重采样选出一个朝向围栏空旷处的新目标，杜绝边缘来回高频抖动。
            if (wantsMove && Time.time >= a.idleUntil)
            {
                a.stuckCheckTimer += dt;
                if (a.stuckCheckTimer >= 0.4f)
                {
                    if (FlatDist(a.pos, a.lastStuckPos) < 0.05f)
                    {
                        a.idleUntil = Time.time + UnityEngine.Random.Range(0.8f, 1.5f);
                        a.targetPos = SampleOpenRoamTarget(pen);
                        a.roamTimer = UnityEngine.Random.Range(2.2f, 5.2f);
                    }
                    a.stuckCheckTimer = 0f;
                    a.lastStuckPos = a.pos;
                }
            }
            else if (!wantsMove)
            {
                a.stuckCheckTimer = 0f;
                a.lastStuckPos = a.pos;
            }

            if (a.roamTimer <= 0f || FlatDist(a.pos, a.targetPos) < 0.35f)
            {
                a.targetPos = SampleOpenRoamTarget(pen);
                a.roamTimer = UnityEngine.Random.Range(2.2f, 5.2f);
            }

            if (Time.time < a.idleUntil)
            {
                // 卡顿恢复冷却：原地停留，仅保持边界钳制与贴地
                ClampAnimalInsidePen(ref a.pos, pen);
                return;
            }

            MoveEntity(ref a.pos, ref a.yawDeg, a.targetPos, speed, dt, penAnimal: true);
            // 越狱根因修复：障碍绕行/切线滑动可能把动物推出围栏——所有调用方统一在移动后硬钳制（含弹窗期间的 TickIdleAnimalsVisualOnly）
            ClampAnimalInsidePen(ref a.pos, pen);
            ClampAnimalInsidePen(ref a.targetPos, pen);
        }

        private void TickIdleAnimalsVisualOnly(float dt)
        {
            for (int i = 0; i < Pens.Count; i++)
            {
                if (!Pens[i].unlocked) continue;
                for (int a = 0; a < Pens[i].animals.Count; a++)
                {
                    RoamAnimal(Pens[i].animals[a], Pens[i], 0.45f, dt);
                    if (Pens[i].animals[a].visual != null)
                    {
                        Pens[i].animals[a].visual.position = Pens[i].animals[a].pos;
                        Pens[i].animals[a].visual.rotation = Quaternion.Euler(0f, Pens[i].animals[a].yawDeg, 0f);
                    }
                }
            }
        }

        // ---- Plan D: 3 East Processing Machines + Dedicated E11 Output Pallets (V9.1: Zero-Hold Streaming!) ----
        private void UpdateBalerAndMachines(float dt)
        {
            BalerOutBuf = 0; BalerHopper = 0;

            // 3 Processing Machines (2->1: Cheese Press, Weaving Loom, Bakery Oven)
            for (int i = 0; i < Machines.Count; i++)
            {
                var m = Machines[i];
                if (!m.unlocked) continue;
                int hCap = m.cfg.hopper_caps[m.level - 1];
                float d = FlatDist(PlayerPos, m.pos);
                m.overclocked = d < 1.55f;
                // 交互点规则：完全停止状态停留 1.5s 才开始投料，移动或离开立即结束/重置
                Vector3 machineZoneCenter = m.pos + new Vector3(0f, 0f, -0.65f);
                bool inMachineZone = IsPlayerInItemZone($"machine_{i}", machineZoneCenter, 1.75f);
                if (inMachineZone && IsPlayerStopped && PlayerBag[(int)m.inProd] > 0 && m.inBuf < hCap && !HasActiveStreamForZone($"machine_{i}"))
                {
                    m.dropHold += dt / InteractionConfirmHoldSec;
                    if (m.dropHold >= 1f)
                    {
                        m.dropHold = 0f;
                        int give = Mathf.Min(PlayerBag[(int)m.inProd], hCap - m.inBuf);
                        var targetMachine = m;
                        ProductType inP = m.inProd;
                        QueueDelivery(GetLiveBasketLaunchPos(inP), m.pos + Vector3.up * 0.9f, inP, give,
                            idx => { targetMachine.inBuf += 1; }, 0.075f, () => GetLiveBasketLaunchPos(inP),
                            zoneTag: $"machine_{i}", zoneCenter: machineZoneCenter, zoneRadius: 1.75f,
                            onLaunch: () => { if (PlayerBag[(int)inP] > 0) PlayerBag[(int)inP]--; });
                    }
                }
                else m.dropHold = 0f;

                // 成品托盘取货同样需要完全停止停留 1.5s，离开立即停止取货并保留未拾取物品
                bool inOutZone = IsPlayerInItemZone($"output_{i}", m.outPilePos, 1.45f);
                if (inOutZone && IsPlayerStopped && m.outBuf > 0 && GetTotalBagCount() < GetMaxCargoBag() && !HasActiveStreamForZone($"output_{i}"))
                {
                    m.outHold += dt / InteractionConfirmHoldSec;
                    if (m.outHold >= 1f)
                    {
                        m.outHold = 0f;
                        int take = Mathf.Min(m.outBuf, GetMaxCargoBag() - GetTotalBagCount());
                        m.outBuf -= take;
                        var outMachine = m;
                        ProductType outP = m.outProd;
                        QueueDelivery(m.outPilePos + Vector3.up * 0.35f, GetLiveBasketLaunchPos(outP), outP, take,
                            idx => { PlayerBag[(int)outP]++; OnUiDirty?.Invoke(); }, 0.075f, null,
                            _ => GetLiveBasketLaunchPos(outP),
                            zoneTag: $"output_{i}", zoneCenter: m.outPilePos, zoneRadius: 1.45f,
                            onCancelRefund: rem => { outMachine.outBuf += rem; });
                    }
                }
                else m.outHold = 0f;

                bool isWorking = m.inBuf >= m.cfg.input_qty && m.outBuf < m.cfg.output_cap;
                if (isWorking)
                {
                    float spdMult = (1f + (m.level - 1) * SSOT.processing_and_pricing.machine_speed_bonus_per_lv)
                        * (m.overclocked ? SSOT.processing_and_pricing.player_overclock_mult : 1f)
                        * TalentManager.Instance.GetMultiplier(TalentType.BountifulPasture);
                    m.timer += dt * spdMult;
                    if (m.timer >= m.cfg.base_process_sec)
                    {
                        m.timer = 0f; m.inBuf -= m.cfg.input_qty; m.outBuf++;
                        var doneMachine = m;
                        SpawnFlyingDrop(m.pos + Vector3.up * 0.9f, m.outPilePos, m.outProd,
                            onArrive: () => { BounceMachinePallet(doneMachine); RanchVfxController.Instance.PlayProduceSparkle(doneMachine.outPilePos, 7); });
                    }
                }
                else if (m.inBuf < m.cfg.input_qty) m.timer = 0f;
                if (bindings != null && bindings.workshopMachineAnimators != null && i < bindings.workshopMachineAnimators.Length && bindings.workshopMachineAnimators[i] != null)
                {
                    bindings.workshopMachineAnimators[i].SetWorking(isWorking);
                }
            }
        }

        private GameObject GetProductPrefab(ProductType prod)
        {
            if (bindings == null) return null;
            switch (prod)
            {
                case ProductType.Egg: return bindings.prefabEgg;
                case ProductType.Wool: return bindings.prefabWool;
                case ProductType.Milk: return bindings.prefabMilk;
                case ProductType.Cheese: return bindings.prefabCheese;
                case ProductType.Cake: return bindings.prefabCake;
                case ProductType.Sweater: return bindings.prefabSweater;
                case ProductType.HayBale: return bindings.prefabHayBale;
                default: return null;
            }
        }

        private Transform SpawnProductVisual(string name, ProductType prod, Vector3 startPos, float targetSize = 0.34f)
        {
            GameObject pf = GetProductPrefab(prod);
            if (pf != null)
            {
                Transform v = SpawnSimpleVisual(name, pf, startPos, targetSize, 0f, ProductMeta.Colors[(int)prod]);
                var sh = v != null ? v.Find("BlobShadow") : null;
                if (sh != null) sh.gameObject.SetActive(false);
                return v;
            }
            Transform vis = SpawnPrimitiveToken(name, PrimitiveType.Cube, startPos, Vector3.one * targetSize, ProductMeta.Colors[(int)prod]);
            ConfigureProductTokenVisual(vis, prod); // 匹配真实品类形状与色板（鸡蛋/鲜草/鲜奶/蛋糕/毛衣/奶酪/羊毛）
            return vis;
        }

        private void SpawnFlyingDrop(Vector3 start, Vector3 end, ProductType prod, System.Action onArrive = null, bool exactEnd = false, System.Func<Vector3> liveEndGetter = null)
        {
            Transform vis = SpawnProductVisual("FlyingDrop", prod, start, 0.32f);
            FlyingDrops.Add(new FlyingDropRuntime
            {
                startPos = start,
                endPos = exactEnd ? end : (end + new Vector3(UnityEngine.Random.Range(-0.22f, 0.22f), 0.18f, UnityEngine.Random.Range(-0.22f, 0.22f))),
                liveEndGetter = liveEndGetter,
                t = 0f, dur = 0.34f, visual = vis, onArrive = onArrive // V9.1 轻快流式抛物线
            });
        }

        /// <summary>玩家背后堆顶作为抛物线起点（层数越高起点越高，模拟从最顶层逐个弹出）。</summary>
        private Vector3 PlayerCarryTopPos()
        {
            int total = GetTotalBagCount() + PlayerGrass;
            float layer = Mathf.Max(0, total - 1) / 4f; // 4 件一层
            float y = 0.62f + layer * 0.34f;
            return PlayerPos + Vector3.up * Mathf.Min(y, 2.3f);
        }

        /// <summary>实时获取玩家当前对应篮子/草堆最顶层物体的世界坐标（绝不使用静态固定点）。</summary>
        private Vector3 GetLiveBasketLaunchPos(ProductType prod)
        {
            if (prod == ProductType.HayBale)
            {
                if (PlayerInMower && _mowerGrassStackRoot != null && _mowerGrassStackRoot.gameObject.activeSelf)
                {
                    for (int i = _mowerGrassTokens.Count - 1; i >= 0; i--)
                        if (_mowerGrassTokens[i] != null && _mowerGrassTokens[i].gameObject.activeSelf)
                            return _mowerGrassTokens[i].position;
                    return _mowerGrassStackRoot.position;
                }
                if (!PlayerInMower && _handGrassStackRoot != null && _handGrassStackRoot.gameObject.activeSelf)
                {
                    for (int i = _handGrassTokens.Count - 1; i >= 0; i--)
                        if (_handGrassTokens[i] != null && _handGrassTokens[i].gameObject.activeSelf)
                            return _handGrassTokens[i].position;
                    return _handGrassStackRoot.position;
                }
            }
            else if (_backCrateTokens != null && _backCrateStackRoot != null && _backCrateStackRoot.gameObject.activeInHierarchy)
            {
                for (int i = _backCrateTokens.Length - 1; i >= 0; i--)
                    if (_backCrateTokens[i] != null && _backCrateTokens[i].gameObject.activeSelf)
                        return _backCrateTokens[i].position;
                return _backCrateStackRoot.TransformPoint(new Vector3(0f, 0.14f, 0f));
            }
            if (bindings != null && bindings.playerBackDrawerRoot != null && bindings.playerBackDrawerRoot.gameObject.activeInHierarchy)
                return bindings.playerBackDrawerRoot.position + Vector3.up * 0.25f;
            return PlayerCarryTopPos();
        }

        private Vector3 GetLiveBayGrassLaunchPos(Vector3 fallback)
        {
            if (_bayGrassStackRoot != null && _bayGrassStackRoot.gameObject.activeSelf)
            {
                for (int i = _bayGrassTokens.Count - 1; i >= 0; i--)
                    if (_bayGrassTokens[i] != null && _bayGrassTokens[i].gameObject.activeSelf)
                        return _bayGrassTokens[i].position;
                return _bayGrassStackRoot.position + Vector3.up * 0.25f;
            }
            return fallback;
        }

        private Vector3 GetLiveTruckGrassLaunchPos()
        {
            if (_truckGrassTokens != null)
            {
                for (int i = _truckGrassTokens.Length - 1; i >= 0; i--)
                    if (_truckGrassTokens[i] != null && _truckGrassTokens[i].gameObject.activeSelf)
                        return _truckGrassTokens[i].position;
            }
            return FeederPos + Vector3.up * 0.95f;
        }

        public const float InteractionConfirmHoldSec = 1.5f;

        private bool HasActiveStreamForZone(string zoneTag)
        {
            if (string.IsNullOrEmpty(zoneTag)) return false;
            for (int i = 0; i < _deliveryStreams.Count; i++)
                if (_deliveryStreams[i].zoneTag == zoneTag && _deliveryStreams[i].remaining > 0)
                    return true;
            return false;
        }

        /// <summary>提交入口：逐件抛物线从实时起点飞入目标空位；支持 onLaunch 按件扣除源库存（绝不瞬间清空草堆/背包）。</summary>
        public void QueueDelivery(Vector3 from, Vector3 to, ProductType prod, int count, System.Action<int> onLanded,
            float interval = 0.107f, System.Func<Vector3> fromGetter = null, System.Func<int, Vector3> toGetter = null,
            string zoneTag = null, Vector3 zoneCenter = default, float zoneRadius = 0f, System.Action<int> onCancelRefund = null,
            System.Action onLaunch = null)
        {
            if (count <= 0) return;
            _deliveryStreams.Add(new DeliveryStreamRuntime
            {
                from = from, to = to, prod = prod, remaining = count,
                interval = Mathf.Clamp(interval, 0.065f, 0.14f), timer = 0f,
                fromGetter = fromGetter, toGetter = toGetter,
                onLanded = onLanded, onLaunch = onLaunch,
                zoneTag = zoneTag, zoneCenter = zoneCenter, zoneRadius = zoneRadius, onCancelRefund = onCancelRefund
            });
        }

        private void TickDeliveryStreams(float dt)
        {
            for (int i = _deliveryStreams.Count - 1; i >= 0; i--)
            {
                var s = _deliveryStreams[i];
                // 玩家离开关联交互区域 -> 立即中止剩余投放并退回未飞出物品！
                if (s.zoneRadius > 0f && s.remaining > 0 && IsPlayerOutsideItemZone(s.zoneTag, s.zoneCenter, s.zoneRadius))
                {
                    int refund = s.remaining;
                    s.remaining = 0;
                    s.onCancelRefund?.Invoke(refund);
                    _deliveryStreams.RemoveAt(i);
                    continue;
                }
                s.timer -= dt;
                if (s.timer <= 0f && s.remaining > 0)
                {
                    s.remaining--;
                    var stream = s;
                    int sendIdx = stream.sent++;
                    Vector3 liveStart = stream.fromGetter != null ? stream.fromGetter() : stream.from;
                    Vector3 liveEnd = stream.toGetter != null ? stream.toGetter(sendIdx) : stream.to;
                    stream.onLaunch?.Invoke(); // 真正起飞瞬间才扣源数量（草堆/背包绝不瞬间消失！）
                    SpawnFlyingDrop(liveStart, liveEnd, stream.prod, onArrive: () =>
                    {
                        int idx = stream.landed++;
                        stream.onLanded?.Invoke(idx);
                        PlayDeliverPop(idx); // 递升音高
                    }, exactEnd: stream.toGetter != null);
                    s.timer = s.interval * UnityEngine.Random.Range(0.92f, 1.12f);
                }
                if (s.remaining <= 0) _deliveryStreams.RemoveAt(i);
            }
        }

        private void TickFlyingDrops(float dt)
        {
            for (int i = FlyingDrops.Count - 1; i >= 0; i--)
            {
                var fd = FlyingDrops[i];
                fd.t += dt / fd.dur;
                if (fd.t >= 1f)
                {
                    fd.onArrive?.Invoke();
                    if (fd.visual != null) Destroy(fd.visual.gameObject);
                    FlyingDrops.RemoveAt(i);
                }
                else if (fd.visual != null)
                {
                    Vector3 targetPos = fd.liveEndGetter != null ? fd.liveEndGetter() : fd.endPos;
                    Vector3 p = Vector3.Lerp(fd.startPos, targetPos, fd.t);
                    p.y += Mathf.Sin(fd.t * Mathf.PI) * 1.45f;
                    fd.visual.position = p;
                    fd.visual.Rotate(180f * dt, 320f * dt, 0f);
                }
            }
        }

        private void EnsureStackVisualCache()
        {
            if (_stackVisualCacheInitialized) return;
            _stackVisualCacheInitialized = true;
            if (bindings == null) return;

            int shelfCount = bindings.shelfVisuals != null ? bindings.shelfVisuals.Length : 0;
            _shelfItemSlots = new Transform[shelfCount][];
            for (int i = 0; i < shelfCount; i++)
            {
                Transform root = bindings.shelfVisuals[i];
                _shelfItemSlots[i] = new Transform[9];
                if (root == null) continue;
                int slot = 0;
                for (int tier = 0; tier < 3; tier++)
                {
                    for (int column = 0; column < 3; column++)
                        _shelfItemSlots[i][slot++] = root.Find($"Item_{tier}_{column}");
                }
            }

            int palletCount = bindings.outputPalletVisuals != null ? bindings.outputPalletVisuals.Length : 0;
            _outputPalletSlots = new Transform[palletCount][];
            for (int i = 0; i < palletCount; i++)
            {
                Transform root = bindings.outputPalletVisuals[i];
                _outputPalletSlots[i] = new Transform[3];
                if (root == null) continue;
                for (int slot = 0; slot < 3; slot++)
                    _outputPalletSlots[i][slot] = root.Find($"PalletSample_{slot}");
            }

            if (bindings.playerBackDrawerRoot != null)
                _backDrawerItemsRoot = bindings.playerBackDrawerRoot.Find("DrawerItems");
        }

        private static void SetVisualActive(Transform visual, bool active)
        {
            if (visual != null && visual.gameObject.activeSelf != active)
                visual.gameObject.SetActive(active);
        }

        /// <summary>
        /// Synchronizes every pre-built inventory stack from its authoritative runtime data.
        /// No objects are found, created or destroyed during this per-frame refresh.
        /// </summary>
        public void SyncStackVisuals()
        {
            if (bindings == null) return;
            EnsureStackVisualCache();

            if (bindings.troughHayVisuals != null)
            {
                for (int i = 0; i < Pens.Count && i < bindings.troughHayVisuals.Length; i++)
                {
                    var pen = Pens[i];
                    var hay = bindings.troughHayVisuals[i];
                    if (hay == null) continue;
                    float capacity = pen.cfg.trough_caps[pen.troughLv];
                    float fillRatio = pen.unlocked ? RanchGameplayRules.CalculateFillRatio(pen.troughGrass, capacity) : 0f;
                    SetVisualActive(hay, fillRatio > 0.01f);
                    hay.localScale = new Vector3(0.50f, Mathf.Lerp(0.05f, 0.34f, fillRatio), 1.44f);
                    hay.localPosition = new Vector3(0f, Mathf.Lerp(0.46f, 0.66f, fillRatio), 0f);
                }
            }

            for (int i = 0; i < Machines.Count; i++)
            {
                var machine = Machines[i];
                Transform[] slots = _outputPalletSlots != null && i < _outputPalletSlots.Length ? _outputPalletSlots[i] : null;
                SyncOutputPileVisual(ref machine.pileVisual, $"Pile_{machine.key}", machine.outPilePos,
                    machine.unlocked ? machine.outBuf : 0, machine.outProd, slots);
            }

            // ① 动态货架商品池：隐藏旧固定烘焙模型，按 Shelves[i].items[slot] 真实品类与数量显示
            if (_shelfItemSlots != null)
            {
                EnsureDynamicShelfTokens();
                for (int i = 0; i < Shelves.Count && i < _shelfItemSlots.Length; i++)
                {
                    Transform[] slots = _shelfItemSlots[i];
                    if (slots == null) continue;
                    var shelf = Shelves[i];
                    int itemCount = shelf.unlocked ? Mathf.Min(shelf.items.Count, slots.Length) : 0;
                    for (int slot = 0; slot < slots.Length; slot++)
                    {
                        SetVisualActive(slots[slot], false); // 彻底隐藏固定静态假商品
                        if (_dynamicShelfTokens != null && i < _dynamicShelfTokens.Length && _dynamicShelfTokens[i] != null && slot < _dynamicShelfTokens[i].Length)
                        {
                            Transform tok = _dynamicShelfTokens[i][slot];
                            if (tok == null) continue;
                            bool show = slot < itemCount && slots[slot] != null;
                            SetVisualActive(tok, show);
                            if (show)
                            {
                                tok.position = slots[slot].position;
                                ConfigureProductTokenVisual(tok, shelf.items[slot]);
                            }
                        }
                    }
                }
            }

            // ③ 数据驱动车斗草堆：废弃 half/full 固定假草堆，改为 1:1 池化 token 逐件叠高（0 即空）
            if (bindings.feederTruckGrassTiers != null && bindings.feederTruckGrassTiers.Length >= 2)
            {
                SetVisualActive(bindings.feederTruckGrassTiers[0], false);
                SetVisualActive(bindings.feederTruckGrassTiers[1], false);
            }
            EnsureTruckGrassTokens();
            if (_truckGrassTokens != null)
            {
                int shown = Mathf.Clamp(FeederCarriedGrass, 0, TruckGrassTokenMax);
                for (int i = 0; i < _truckGrassTokens.Length; i++)
                    SetVisualActive(_truckGrassTokens[i], i < shown);
            }
            SyncGrassBayStackVisual();
            SyncPlayerBackDrawerVisual();
            EnsureCashPileStaticHidden(); // 隐藏收银台旁的静态假钞票，只显示真实可拾取的 CashStacks
            TickPopAnims(Time.deltaTime);
            SyncGroundRings();
        }

        private void SyncOutputPileVisual(ref Transform vis, string name, Vector3 pos, int count, ProductType prod, Transform[] prebuiltSlots)
        {
            if (prebuiltSlots != null && prebuiltSlots.Length > 0)
            {
                int shown = RanchGameplayRules.GetVisibleStackCount(count, prebuiltSlots.Length);
                for (int i = 0; i < prebuiltSlots.Length; i++) SetVisualActive(prebuiltSlots[i], i < shown);
                if (vis != null) vis.gameObject.SetActive(false); // Disable a legacy runtime pile after a hot reload.
                return;
            }

            // Compatibility fallback for scenes without named pallet slots; allocated at most once per machine.
            if (count <= 0)
            {
                if (vis != null) vis.gameObject.SetActive(false);
                return;
            }
            if (vis == null) vis = SpawnPrimitiveToken(name, PrimitiveType.Cube, pos + Vector3.up * 0.22f, new Vector3(0.55f, 0.36f, 0.55f), ProductMeta.Colors[(int)prod]);
            vis.gameObject.SetActive(true);
            float scaleY = 0.28f + Mathf.Min(count, 10) * 0.06f;
            vis.localScale = new Vector3(0.58f, scaleY, 0.58f);
            vis.position = pos + Vector3.up * (scaleY * 0.5f);
        }

        // ---- Shelves & Targeted Wholesale Bulk Order Truck ----
        public WholesaleOrderRuntime GenerateWholesaleOrder()
        {
            var pool = new List<(ProductType p, bool isProc)>();
            foreach (var m in Machines) if (m.unlocked) pool.Add((m.outProd, true));
            foreach (var p in Pens) if (p.unlocked) pool.Add((p.rawProduct, false));
            if (BalerOutBuf > 0 || PlayerBag[(int)ProductType.HayBale] > 0) pool.Add((ProductType.HayBale, false));
            if (pool.Count == 0) pool.Add((ProductType.Egg, false));

            int bagCap = GetMaxCargoBag();
            int wantLines = pool.Count >= 3 ? 2 : 1;
            var ord = new WholesaleOrderRuntime
            {
                goldMult = SSOT.wholesale_and_diamonds.targeted_orders?.gold_premium_mult ?? 1.15f,
                gemMult = SSOT.wholesale_and_diamonds.targeted_orders?.full_order_gem_mult ?? 1.5f
            };
            for (int i = 0; i < wantLines && pool.Count > 0; i++)
            {
                int idx = i == 0 ? UnityEngine.Random.Range(0, Mathf.Min(pool.Count, 3)) : UnityEngine.Random.Range(0, pool.Count);
                var chosen = pool[idx]; pool.RemoveAt(idx);
                int req = chosen.isProc
                    ? Mathf.Clamp(Mathf.RoundToInt(bagCap * 0.22f) + UnityEngine.Random.Range(0, 3), 3, 10)
                    : Mathf.Clamp(Mathf.RoundToInt(bagCap * 0.35f) + UnityEngine.Random.Range(0, 4), 6, 16);
                ord.lines.Add(new WholesaleOrderLine { prod = chosen.p, req = req, got = 0 });
            }
            return ord;
        }

        private void SettleWholesaleTruck(bool isComplete)
        {
            int totalVal = 0, totalQty = 0;
            if (TruckOrder != null)
            {
                foreach (var l in TruckOrder.lines)
                {
                    if (l.got > 0) { totalQty += l.got; totalVal += l.got * GetProductSellPrice(l.prod); }
                }
            }
            if (totalQty > 0)
            {
                var df = SSOT.wholesale_and_diamonds.diamond_formula;
                int baseGems = Mathf.Clamp(Mathf.RoundToInt(df.coeff * Mathf.Pow(totalVal, df.exponent)), df.min_per_truck, df.max_per_truck);
                float mult = (isComplete ? TruckOrder.gemMult : 1f) * GetRanchStarCfg().truck_gem_mult * (TruckDoubleNext ? 2f : 1f);
                int gems = Mathf.Max(1, Mathf.RoundToInt(baseGems * mult));
                // Stage 3 预埋接口「贵宾络绎」：批发爆钻概率 (+12%/级)
                float vipRate = TalentManager.Instance.GetBonusRate(TalentType.VipSurge);
                if (vipRate > 0f && UnityEngine.Random.value < vipRate) gems += 1;
                int goldPay = Mathf.RoundToInt(totalVal * (isComplete ? TruckOrder.goldMult : 1f));
                Gold += goldPay;
                RecordSale(null, 0, goldPay);
                Diamonds += gems; DailyDiamonds += gems;
                if (isComplete) LifetimeTruckOrders++;
                TruckDoubleNext = false; TruckTodayCount++;
                SaveAutoNow();
                Vector3 dropPos = RanchCoords.PxToWorld(955f, 1555f, 1.8f);
                RanchVfxController.Instance.PlayDiamondBurst(dropPos, 14);
                AddPopup(dropPos, isComplete ? $"🚚 整单 +{goldPay}G +{gems}💎！" : $"🚚 部分 +{goldPay}G +{gems}💎", new Color(0.55f, 0.94f, 1f));
                ShowToast(isComplete ? $"🚚💎 定向批量收购完单！+{goldPay}G (1.15×) & +{gems}💎 (1.5×)！" : $"🚚 采购车离站，已按装货结算 +{goldPay}G & +{gems}💎！");
            }
            TruckState = "away";
            TruckCdLeft = SSOT.wholesale_and_diamonds.cooldown_sec;
            TruckOrder = GenerateWholesaleOrder();
        }

        private void UpdateShelvesAndWholesaleTruck(float dt)
        {
            int shelfCap = GetShelfCapacity();
            // Plan D: Strictly 6 active products (Egg/Wool/Milk/Cake/Sweater/Cheese; HayBale removed!)
            ProductType[] stockOrder = { ProductType.Cheese, ProductType.Sweater, ProductType.Cake, ProductType.Milk, ProductType.Wool, ProductType.Egg };
            for (int i = 0; i < Shelves.Count; i++)
            {
                var s = Shelves[i];
                if (bindings != null && bindings.shelfLockOverlays != null && i < bindings.shelfLockOverlays.Length && bindings.shelfLockOverlays[i] != null)
                    bindings.shelfLockOverlays[i].gameObject.SetActive(!s.unlocked);
                if (!s.unlocked || s.items.Count >= shelfCap) continue;
                // 交互点规则：完全停止状态停留 1.5s 才开始上架，移动或离开立即结束/重置
                if (IsPlayerInItemZone($"shelf_{i}", s.pos, 1.55f) && IsPlayerStopped && !HasActiveStreamForZone($"shelf_{i}"))
                {
                    int pendingChk = (i < _shelfPendingIncoming.Length) ? _shelfPendingIncoming[i] : 0;
                    int roomChk = shelfCap - (s.items.Count + pendingChk);
                    bool hasAnyStock = false;
                    if (roomChk > 0)
                        for (int k = 0; k < stockOrder.Length; k++)
                            if (PlayerBag[(int)stockOrder[k]] > 0) { hasAnyStock = true; break; }
                    if (hasAnyStock)
                    {
                        s.dropHold += dt / InteractionConfirmHoldSec;
                        if (s.dropHold >= 1f)
                        {
                            s.dropHold = 0f;
                            int shelfIdx = i;
                            var targetShelf = s;
                            int pending = (shelfIdx < _shelfPendingIncoming.Length) ? _shelfPendingIncoming[shelfIdx] : 0;
                            int room = shelfCap - (s.items.Count + pending);
                            for (int k = 0; k < stockOrder.Length && room > 0; k++)
                            {
                                ProductType pt = stockOrder[k];
                                int pIdx = (int)pt;
                                int send = Mathf.Min(PlayerBag[pIdx], room);
                                if (send <= 0) continue;
                                room -= send;
                                EnsureStackVisualCache();
                                int slotStart = targetShelf.items.Count + ((shelfIdx < _shelfPendingIncoming.Length) ? _shelfPendingIncoming[shelfIdx] : 0);
                                if (shelfIdx < _shelfPendingIncoming.Length) _shelfPendingIncoming[shelfIdx] += send;
                                Vector3 fallbackShelfTop = targetShelf.pos + Vector3.up * 0.75f;
                                QueueDelivery(GetLiveBasketLaunchPos(pt), fallbackShelfTop, pt, send,
                                    idx =>
                                    {
                                        targetShelf.items.Add(pt);
                                        if (shelfIdx < _shelfPendingIncoming.Length)
                                            _shelfPendingIncoming[shelfIdx] = Mathf.Max(0, _shelfPendingIncoming[shelfIdx] - 1);
                                    }, 0.075f, () => GetLiveBasketLaunchPos(pt),
                                    sendIdx => GetShelfSlotWorldPos(shelfIdx, slotStart + sendIdx, fallbackShelfTop),
                                    zoneTag: $"shelf_{shelfIdx}", zoneCenter: targetShelf.pos, zoneRadius: 1.55f,
                                    onCancelRefund: rem =>
                                    {
                                        if (shelfIdx < _shelfPendingIncoming.Length)
                                            _shelfPendingIncoming[shelfIdx] = Mathf.Max(0, _shelfPendingIncoming[shelfIdx] - rem);
                                    },
                                    onLaunch: () => { if (PlayerBag[pIdx] > 0) PlayerBag[pIdx]--; });
                            }
                        }
                    }
                    else s.dropHold = 0f;
                }
                else s.dropHold = 0f;
            }

            // Wholesale truck (Plan D: unlocks at 35% completion, single front pad at P15)
            bool unlocked = IsTruckUnlocked();
            if (bindings?.wholesaleTruckVisual != null) bindings.wholesaleTruckVisual.gameObject.SetActive(unlocked && TruckState == "ready");
            if (!unlocked) return;
            if (TruckOrder == null) TruckOrder = GenerateWholesaleOrder();

            if (TruckTodayCount >= SSOT.wholesale_and_diamonds.max_trucks_per_game_day)
            {
                TruckState = "away";
                return;
            }
            var lp = SSOT.map_layout_portrait_9_16.wholesale_truck_bay.load_pad;
            Vector3 dropPos = GetAnchorPos(bindings?.interactionPads, 14, RanchCoords.PxToWorld(lp.cx, lp.cy, 0f));
            if (TruckState == "away")
            {
                TruckCdLeft -= dt;
                if (TruckCdLeft <= 0f)
                {
                    TruckState = "ready";
                    TruckStayLeft = SSOT.wholesale_and_diamonds.stay_sec;
                    PushSideAlert("truck_ready", "info", "🚚", "批发车", $"本班定向收购 ({TruckTodayCount + 1}/5班)，停靠 {Mathf.RoundToInt(TruckStayLeft)} 秒！", dropPos, 9f);
                }
            }
            else
            {
                TruckStayLeft -= dt;
                if (TruckStayLeft <= 0f) { SettleWholesaleTruck(false); return; }
                // 交互点规则：完全停止状态停留 1.5s 才开始装车，移动或离开立即结束/重置
                if (IsPlayerInItemZone("truck_order", dropPos, 1.65f) && IsPlayerStopped && !HasActiveStreamForZone("truck_order"))
                {
                    bool hasMatch = false;
                    foreach (var l in TruckOrder.lines)
                        if (l.req - l.got > 0 && PlayerBag[(int)l.prod] > 0) { hasMatch = true; break; }
                    if (hasMatch)
                    {
                        _truckDropHold += dt / InteractionConfirmHoldSec;
                        if (_truckDropHold >= 1f)
                        {
                            _truckDropHold = 0f;
                            foreach (var l in TruckOrder.lines)
                            {
                                int need = l.req - l.got;
                                int pIdx = (int)l.prod;
                                if (need > 0 && PlayerBag[pIdx] > 0)
                                {
                                    int take = Mathf.Min(need, PlayerBag[pIdx]);
                                    PlayerBag[pIdx] -= take;
                                    var lineRef = l;
                                    int prodIdx = pIdx;
                                    QueueDelivery(GetLiveBasketLaunchPos(l.prod), dropPos + Vector3.up * 1.0f, l.prod, take,
                                        idx =>
                                        {
                                            lineRef.got += 1;
                                            bool allDone = true;
                                            foreach (var ol in TruckOrder.lines) if (ol.got < ol.req) { allDone = false; break; }
                                            if (allDone && TruckState == "ready") SettleWholesaleTruck(true);
                                        }, 0.075f, () => GetLiveBasketLaunchPos(l.prod),
                                        zoneTag: "truck_order", zoneCenter: dropPos, zoneRadius: 1.65f,
                                        onCancelRefund: rem => { PlayerBag[prodIdx] += rem; });
                                    AddPopup(dropPos + Vector3.up * 1.4f, $"📦 装车 +{take}{ProductMeta.Icons[prodIdx]}", new Color(0.6f, 0.94f, 1f));
                                }
                            }
                        }
                    }
                    else _truckDropHold = 0f;
                }
                else _truckDropHold = 0f;
            }
        }

        // ---- Plan D: F06 Automatic Feeder Pickup Truck (L-Shaped Uniform Feeding) + NE Windmill Ring + E12 Back Drawer ----
        private void UpdateFeederTruckAndPlanDVisuals(float dt)
        {
            // Driven by Editor-placed TruckLRouteWaypoints & P07 anchor (zero hardcoded coords!)
            Vector3 parkPos    = GetAnchorPos(bindings?.truckLRouteWaypoints, 0, Vector3.zero);
            Vector3 loadPos    = GetAnchorPos(bindings?.truckLRouteWaypoints, 1, parkPos);
            Vector3 cornerPos  = GetAnchorPos(bindings?.truckLRouteWaypoints, 2, loadPos);
            Vector3 loadPadPos = GetAnchorPos(bindings?.interactionPads, 6, loadPos);
            if (FeederPos == Vector3.zero) { FeederPos = parkPos; FeederYawDeg = 90f; }

            // 1. P07 装草交互点：完全停止状态停留 1.5s 才开始卸草，移动或离开立即结束/重置
            if (PlayerGrass > 0 && IsPlayerInItemZone("feeder_bay", loadPadPos, 1.75f) && IsPlayerStopped && !HasActiveStreamForZone("feeder_bay"))
            {
                _feederBayDropHold += dt / InteractionConfirmHoldSec;
                if (_feederBayDropHold >= 1f)
                {
                    _feederBayDropHold = 0f;
                    int dep = PlayerGrass;
                    Vector3 bayFallback = GetGrassBayAnchorPos(loadPadPos);
                    int packets = Mathf.Min(dep, 20);
                    int baseBatch = dep / packets;
                    int rem = dep % packets;
                    int launchedIdx = 0;
                    QueueDelivery(GetLiveBasketLaunchPos(ProductType.HayBale), bayFallback + Vector3.up * 0.45f, ProductType.HayBale, packets,
                        idx =>
                        {
                            int qty = baseBatch + (idx < rem ? 1 : 0);
                            FeederGrassStock += qty;
                        }, 0.068f, () => GetLiveBasketLaunchPos(ProductType.HayBale),
                        sendIdx => GetBayGrassSlotWorldPos(FeederGrassStock + sendIdx, bayFallback),
                        zoneTag: "feeder_bay", zoneCenter: loadPadPos, zoneRadius: 1.75f,
                        onLaunch: () =>
                        {
                            int qty = baseBatch + (launchedIdx < rem ? 1 : 0);
                            launchedIdx++;
                            PlayerGrass = Mathf.Max(0, PlayerGrass - qty);
                        });
                }
            }
            else _feederBayDropHold = 0f;

            // 2. Feeder Pickup L-Shaped State Machine (Park -> Load Grass -> East to Corner -> 90deg North -> Uniform Feed -> Return)
            float spd = 3.2f + (FeederSpeedLv - 1) * 0.85f;
            float dispatchCd = Mathf.Max(2.5f, 7.0f - (FeederSpeedLv - 1) * 1.0f);

            if (FeederState == "idle")
            {
                FeederYawDeg = Mathf.MoveTowardsAngle(FeederYawDeg, 90f, 180f * dt);
                _feederLoadingStarted = false;
                _feederLoadingPending = 0;
                _feederFeedUnloading = false;
                _feederFeedPending = 0;
                _feederReturnPhase = 0;
                if (bindings != null && bindings.feederTruckVisual != null && !bindings.feederTruckVisual.gameObject.activeSelf)
                    bindings.feederTruckVisual.gameObject.SetActive(true);
                _feederDispatchTimer -= dt;
                if (_feederDispatchTimer <= 0f && FeederGrassStock > 0)
                {
                    int totalDeficit = ComputeUniformFeederAllocation(FeederGrassStock);
                    if (totalDeficit > 0)
                    {
                        FeederState = "loading";
                    }
                    else _feederDispatchTimer = 1.5f;
                }
            }
            else if (FeederState == "loading")
            {
                if (MoveEntity(ref FeederPos, ref FeederYawDeg, loadPos, spd, dt, avoidObstacles: false) < 0.25f)
                {
                    if (!_feederLoadingStarted)
                    {
                        _feederLoadingStarted = true;
                        int take = ComputeUniformFeederAllocation(FeederGrassStock);
                        take = Mathf.Min(take, FeederGrassStock);
                        if (take > 0)
                        {
                            // 分批抛物线装车：每捆视觉草包按批结算（大库存也不拖慢发车节奏，绝不瞬间清空草堆！）
                            int packets = Mathf.Min(take, 16);
                            int baseBatch = take / packets;
                            int rem = take % packets;
                            int launchedIdx = 0;
                            _feederLoadingPending = packets;
                            _feederFeedStep = 0;
                            _feederFeedUnloading = false;
                            _feederFeedPending = 0;
                            Vector3 bayFallback = GetGrassBayAnchorPos(loadPadPos) + Vector3.up * 0.45f;
                            QueueDelivery(bayFallback, FeederPos + Vector3.up * 0.95f, ProductType.HayBale, packets,
                                idx =>
                                {
                                    int qty = baseBatch + (idx < rem ? 1 : 0);
                                    FeederCarriedGrass += qty;
                                    _feederLoadingPending = Mathf.Max(0, _feederLoadingPending - 1);
                                }, 0.095f, () => GetLiveBayGrassLaunchPos(bayFallback),
                                onLaunch: () =>
                                {
                                    int qty = baseBatch + (launchedIdx < rem ? 1 : 0);
                                    launchedIdx++;
                                    FeederGrassStock = Mathf.Max(0, FeederGrassStock - qty);
                                });
                        }
                        else
                        {
                            _feederLoadingStarted = false;
                            _feederReturnPhase = 0;
                            FeederState = "returning";
                        }
                    }
                    else if (_feederLoadingPending <= 0)
                    {
                        _feederLoadingStarted = false;
                        FeederState = FeederCarriedGrass > 0 ? "to_lane" : "returning";
                    }
                }
            }
            else if (FeederState == "to_lane")
            {
                if (MoveEntity(ref FeederPos, ref FeederYawDeg, cornerPos, spd, dt, avoidObstacles: false) < 0.25f)
                {
                    FeederState = "feeding";
                }
            }
            else if (FeederState == "feeding")
            {
                // Order from South to North along feeding lane: chicken (idx 2) -> sheep (idx 1) -> cow (idx 0)
                int[] penOrder = { 2, 1, 0 };
                if (!_feederFeedUnloading)
                {
                    while (_feederFeedStep < 3 && (_feederAlloc[penOrder[_feederFeedStep]] <= 0 || !Pens[penOrder[_feederFeedStep]].unlocked))
                        _feederFeedStep++;
                }

                if (_feederFeedStep >= 3 && !_feederFeedUnloading)
                {
                    FeederCarriedGrass = 0;
                    _feederReturnPhase = 0;
                    FeederState = "returning";
                }
                else
                {
                    int pIdx = penOrder[_feederFeedStep];
                    var pen = Pens[pIdx];
                    Vector3 stopPos = new Vector3(cornerPos.x, 0.04f, pen.troughPos.z);
                    if (!_feederFeedUnloading)
                    {
                        if (MoveEntity(ref FeederPos, ref FeederYawDeg, stopPos, spd, dt, avoidObstacles: false) < 0.25f)
                        {
                            int tCap = pen.cfg.trough_caps[pen.troughLv];
                            int give = Mathf.Min(_feederAlloc[pIdx], Mathf.Max(0, Mathf.FloorToInt(tCap - pen.troughGrass)));
                            if (give > 0)
                            {
                                int packets = Mathf.Min(give, 16);
                                int baseBatch = give / packets;
                                int rem = give % packets;
                                _feederFeedUnloading = true;
                                _feederFeedPending = packets;
                                FeederCarriedGrass = Mathf.Max(0, FeederCarriedGrass - give);
                                var targetPen = pen;
                                int penVisIdx = PenVisualIndex(pen);
                                QueueDelivery(GetLiveTruckGrassLaunchPos(), pen.troughPos + Vector3.up * 0.6f, ProductType.HayBale, packets,
                                    idx =>
                                    {
                                        int qty = baseBatch + (idx < rem ? 1 : 0);
                                        targetPen.troughGrass = Mathf.Min(tCap, targetPen.troughGrass + qty);
                                        BounceTroughHay(penVisIdx);
                                        _feederFeedPending = Mathf.Max(0, _feederFeedPending - 1);
                                    }, 0.085f, GetLiveTruckGrassLaunchPos);
                                AddPopup(pen.troughPos + Vector3.up * 1.4f, $"🚚 +{give}🌿", new Color(0.60f, 0.98f, 0.50f));
                            }
                            else
                            {
                                _feederAlloc[pIdx] = 0;
                                _feederFeedStep++;
                            }
                        }
                    }
                    else if (_feederFeedPending <= 0)
                    {
                        // 必须等本食槽全部草束落地后才继续往前开！
                        _feederFeedUnloading = false;
                        _feederAlloc[pIdx] = 0;
                        _feederFeedStep++;
                    }
                }
            }
            else if (FeederState == "returning")
            {
                // 绝对不回头：沿南北主路继续直线向北驶出农场 -> 离屏等待 10 秒 -> 从屏幕左边平稳开进起点停下（无跳变）
                Vector3 northExitPos = new Vector3(cornerPos.x, 0.04f, 35.5f);
                Vector3 leftSpawnPos = new Vector3(-23.5f, 0.04f, parkPos.z);
                if (_feederReturnPhase == 0)
                {
                    if (MoveEntity(ref FeederPos, ref FeederYawDeg, northExitPos, spd * 1.15f, dt, avoidObstacles: false) < 0.45f)
                    {
                        _feederReturnPhase = 1;
                        _feederRespawnWait = 30f; // 改为 30 秒 CD 后再从左边开回起点
                        if (bindings != null && bindings.feederTruckVisual != null)
                            bindings.feederTruckVisual.gameObject.SetActive(false);
                    }
                }
                else if (_feederReturnPhase == 1)
                {
                    _feederRespawnWait -= dt;
                    if (_feederRespawnWait <= 0f)
                    {
                        _feederReturnPhase = 2;
                        FeederPos = leftSpawnPos;
                        FeederYawDeg = 90f;
                        if (bindings != null && bindings.feederTruckVisual != null)
                            bindings.feederTruckVisual.gameObject.SetActive(true);
                    }
                }
                else // phase 2: smoothly decelerate from left edge into parkPos with ZERO snap
                {
                    float distToPark = FlatDist(FeederPos, parkPos);
                    float curSpd = spd * Mathf.Clamp(distToPark / 2.2f, 0.25f, 1.10f);
                    if (distToPark > 0.08f)
                    {
                        MoveEntity(ref FeederPos, ref FeederYawDeg, parkPos, curSpd, dt, avoidObstacles: false);
                    }
                    else
                    {
                        _feederReturnPhase = 0;
                        FeederState = "idle";
                        _feederDispatchTimer = dispatchCd;
                    }
                }
            }

            if (bindings != null)
            {
                if (bindings.feederTruckVisual != null)
                {
                    bindings.feederTruckVisual.position = FeederPos;
                    bindings.feederTruckVisual.rotation = Quaternion.Euler(0f, FeederYawDeg, 0f);
                }
                // NE Windmill Stage 2 glowing rotating ring (lights up at 5-Star Ranch / Stage2Unlocked!)
                if (bindings.windmillStage2Ring != null)
                {
                    bool lit = RanchStar >= 5 || Stage2Unlocked;
                    bindings.windmillStage2Ring.gameObject.SetActive(lit);
                    if (lit) bindings.windmillStage2Ring.Rotate(0f, 55f * dt, 0f, Space.Self);
                }
            }
        }

        private int ComputeUniformFeederAllocation(int availableGrass)
        {
            _feederAlloc[0] = _feederAlloc[1] = _feederAlloc[2] = 0;
            if (availableGrass <= 0) return 0;
            int[] deficits = new int[3];
            int totalDef = 0;
            for (int i = 0; i < Pens.Count && i < 3; i++)
            {
                if (!Pens[i].unlocked) continue;
                int tCap = Pens[i].cfg.trough_caps[Pens[i].troughLv];
                deficits[i] = Mathf.Max(0, Mathf.FloorToInt(tCap - Pens[i].troughGrass));
                totalDef += deficits[i];
            }
            if (totalDef <= 0) return 0;

            // Uniform water-filling distribution: each unlocked non-full trough gets equal share; overflow rolls over!
            int remaining = Mathf.Min(availableGrass, totalDef);
            while (remaining > 0)
            {
                int activeCnt = 0;
                for (int i = 0; i < 3; i++) if (deficits[i] > _feederAlloc[i]) activeCnt++;
                if (activeCnt == 0) break;
                int share = Mathf.Max(1, remaining / activeCnt);
                int givenThisRound = 0;
                for (int i = 0; i < 3 && remaining > 0; i++)
                {
                    int room = deficits[i] - _feederAlloc[i];
                    if (room <= 0) continue;
                    int add = Mathf.Min(room, Mathf.Min(share, remaining));
                    _feederAlloc[i] += add;
                    remaining -= add;
                    givenThisRound += add;
                }
                if (givenThisRound == 0) break;
            }
            return _feederAlloc[0] + _feederAlloc[1] + _feederAlloc[2];
        }

        private void SyncPlayerBackDrawerVisual()
        {
            if (bindings == null) return;

            // ① 计算玩家/割草机移动微晃（Sway/Wobble）
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            float speed = FlatDist(PlayerPos, _swayLastPos) / dt;
            _swayLastPos = PlayerPos;
            _swaySpeed = Mathf.Lerp(_swaySpeed, speed, Mathf.Clamp01(dt * 6f));
            float amp = Mathf.Clamp01(_swaySpeed / 3.5f) * 5f;

            // ② V9.1 纯视觉双背包区分：鲜草按满箱比例（0..100% -> 0..24 捆）均匀堆叠在车斗草箱或腰侧编织草篮，控面数且与 80..950 容量匹配
            EnsurePlayerAndMowerGrassStacks();
            int maxBinVisual = Mathf.Max(1, GetMaxGrassBin());
            int grassShown = PlayerGrass <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt((PlayerGrass / (float)maxBinVisual) * 24f), 1, 24);
            if (_mowerGrassStackRoot != null)
            {
                SetVisualActive(_mowerGrassStackRoot, PlayerInMower && grassShown > 0);
                if (PlayerInMower && grassShown > 0)
                {
                    Vector3 baseBundleScale = new Vector3(0.36f, 0.17f, 0.30f);
                    EnsureGrassStackCapacity(_mowerGrassStackRoot, _mowerGrassTokens, grassShown, "MowerGrass", 4, 0.22f, 0.18f, 0.10f, 0.18f, baseBundleScale);
                    for (int i = 0; i < _mowerGrassTokens.Count; i++)
                    {
                        var tok = _mowerGrassTokens[i];
                        bool active = i < grassShown;
                        SetVisualActive(tok, active);
                        if (!active || tok == null) continue;

                        // P0/P1 落箱 Q 弹果冻缩放 + 行驶微晃
                        if (i < _mowerGrassPopTimers.Length && _mowerGrassPopTimers[i] > 0f)
                        {
                            _mowerGrassPopTimers[i] = Mathf.Max(0f, _mowerGrassPopTimers[i] - dt);
                            float u = 1f - (_mowerGrassPopTimers[i] / 0.18f);
                            float pop = Mathf.Sin(u * Mathf.PI) * 0.36f;
                            tok.localScale = new Vector3(
                                baseBundleScale.x * (1f + pop),
                                baseBundleScale.y * (1f - pop * 0.35f),
                                baseBundleScale.z * (1f + pop));
                        }
                        else if (tok.localScale != baseBundleScale)
                        {
                            tok.localScale = baseBundleScale;
                        }

                        float ph = Time.time * 6.5f + i * 0.95f;
                        float layerFactor = 1f + Mathf.Min(5, i / 4) * 0.14f;
                        tok.localRotation = Quaternion.Euler(
                            Mathf.Sin(ph) * amp * 0.55f * layerFactor,
                            (i * 23) % 16 - 8f,
                            Mathf.Cos(ph * 0.85f) * amp * 0.45f * layerFactor);
                    }
                }
            }
            if (_handGrassStackRoot != null)
            {
                SetVisualActive(_handGrassStackRoot, !PlayerInMower && grassShown > 0);
                if (!PlayerInMower && grassShown > 0)
                {
                    EnsureGrassStackCapacity(_handGrassStackRoot, _handGrassTokens, grassShown, "WaistGrass", 4, 0.105f, 0.065f, 0.08f, 0.09f, new Vector3(0.19f, 0.085f, 0.12f));
                    for (int i = 0; i < _handGrassTokens.Count; i++)
                    {
                        var t = _handGrassTokens[i];
                        SetVisualActive(t, i < grassShown);
                        if (i >= grassShown || t == null) continue;
                        float ph = Time.time * 6.0f + i * 1.15f;
                        float layerFactor = 1f + Mathf.Min(5, i / 4) * 0.18f;
                        t.localRotation = Quaternion.Euler(Mathf.Sin(ph) * amp * layerFactor, (i * 17) % 14 - 7f, Mathf.Cos(ph * 0.85f) * amp * 0.7f * layerFactor);
                    }
                }
            }

            // ③ 背后箱子：所有产物按 4 个一组（2×2）摆放，每层之间用木质隔板隔开，逐步往上叠！
            if (bindings.playerBackDrawerRoot == null) return;
            SetVisualActive(bindings.playerBackDrawerRoot, !PlayerInMower);

            // 隐藏旧版通用占位方块
            if (_backDrawerItemsRoot != null)
            {
                for (int i = 0; i < _backDrawerItemsRoot.childCount; i++)
                    SetVisualActive(_backDrawerItemsRoot.GetChild(i), false);
            }

            EnsureBackCrateStackVisual();
            _backBagScratch.Clear();
            for (int p = 0; p < PlayerBag.Length; p++)
            {
                int cnt = PlayerBag[p];
                for (int k = 0; k < cnt && _backBagScratch.Count < 16; k++)
                    _backBagScratch.Add((ProductType)p);
            }

            int shown = _backBagScratch.Count;
            if (_backCrateTokens != null)
            {
                for (int i = 0; i < _backCrateTokens.Length; i++)
                {
                    var tok = _backCrateTokens[i];
                    bool active = !PlayerInMower && i < shown;
                    SetVisualActive(tok, active);
                    if (!active || tok == null) continue;
                    ConfigureProductTokenVisual(tok, _backBagScratch[i]);
                    tok.localScale *= 0.84f; // 略微收紧框内商品尺寸，配合扩大后的 2×2 间距确保鸡蛋/羊毛/蛋糕零穿模
                    int layer = i / 4;
                    float ph = Time.time * 6.5f + i * 1.31f;
                    float layerFactor = 1f + layer * 0.30f;
                    tok.localRotation = Quaternion.Euler(
                        Mathf.Sin(ph) * amp * layerFactor,
                        0f,
                        Mathf.Cos(ph * 0.83f) * amp * 0.75f * layerFactor);
                }
            }

            // 木质隔板：每层 4 件上方放一块水平隔板隔开下一层
            if (_backCrateDividers != null)
            {
                int numDividers = shown > 4 ? Mathf.Min(3, (shown - 1) / 4) : 0;
                for (int d = 0; d < _backCrateDividers.Length; d++)
                    SetVisualActive(_backCrateDividers[d], !PlayerInMower && d < numDividers);
            }
        }

        private float _truckDropHold;
        private float _feederBayDropHold;
        private Vector3 _swayLastPos;
        private float _swaySpeed;
        private Transform _mowerGrassStackRoot;
        private readonly List<Transform> _mowerGrassTokens = new List<Transform>(32);
        private Transform _handGrassStackRoot;
        private readonly List<Transform> _handGrassTokens = new List<Transform>(32);
        private Transform[][] _dynamicShelfTokens;
        private readonly int[] _shelfPendingIncoming = new int[6];
        private bool _feederLoadingStarted;
        private int _feederLoadingPending;
        private bool _feederFeedUnloading;
        private int _feederFeedPending;
        private int _feederReturnPhase;
        private float _feederRespawnWait;
        private bool _bayPosResolved;
        private Vector3 _bayGrassAnchorPos;
        private Transform _bayGrassStackRoot;
        private readonly List<Transform> _bayGrassTokens = new List<Transform>(64);
        private Material _grassTokenMatCache;
        private Transform _backCrateStackRoot;
        private Transform[] _backCrateTokens;
        private Transform[] _backCrateDividers;
        private readonly List<ProductType> _backBagScratch = new List<ProductType>(16);

        private Vector3 GetGrassBayAnchorPos(Vector3 fallback)
        {
            if (!_bayPosResolved)
            {
                _bayPosResolved = true;
                var bayGo = GameObject.Find("PF_GrassLoadingBay");
                _bayGrassAnchorPos = bayGo != null ? bayGo.transform.position + new Vector3(-0.35f, 0f, 0.10f) : fallback + new Vector3(-0.55f, 0f, 0f);
            }
            return _bayGrassAnchorPos;
        }

        private void EnsureGrassStackCapacity(Transform root, List<Transform> pool, int needed, string prefix,
            int perLayer, float stepX, float stepZ, float baseY, float stepY, Vector3 scale)
        {
            if (root == null || pool.Count >= needed) return;
            CachePrimitiveMeshes();
            if (_grassTokenMatCache == null) _grassTokenMatCache = GetOrCreateTokenMat(new Color(0.42f, 0.78f, 0.26f));
            while (pool.Count < needed)
            {
                int i = pool.Count;
                var go = new GameObject($"{prefix}_{i}");
                go.transform.SetParent(root, false);
                int layer = i / perLayer, slot = i % perLayer;
                float lx = (slot % 2 == 0 ? -stepX : stepX);
                float lz = perLayer >= 4 ? (slot / 2 == 0 ? -stepZ : stepZ) : 0f;
                go.transform.localPosition = new Vector3(lx, baseY + layer * stepY, lz);
                go.transform.localRotation = Quaternion.Euler(0f, (i * 23) % 16 - 8f, 0f);
                go.transform.localScale = scale;
                go.AddComponent<MeshFilter>().sharedMesh = _primCubeMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (_grassTokenMatCache != null) mr.sharedMaterial = _grassTokenMatCache;
                go.SetActive(false);
                pool.Add(go.transform);
            }
        }

        private Vector3 GetBayGrassSlotWorldPos(int idx, Vector3 fallback)
        {
            int safeIdx = Mathf.Max(0, idx);
            int layer = safeIdx / 4, slot = safeIdx % 4;
            Vector3 local = new Vector3(slot % 2 == 0 ? -0.24f : 0.24f, 0.12f + layer * 0.21f, slot / 2 == 0 ? -0.22f : 0.22f);
            return _bayGrassStackRoot != null ? _bayGrassStackRoot.TransformPoint(local) : (fallback + local);
        }

        private void SyncGrassBayStackVisual()
        {
            Vector3 loadPos = GetAnchorPos(bindings?.truckLRouteWaypoints, 1, new Vector3(-7.6f, 0.03f, -1.0f));
            Vector3 loadPadPos = GetAnchorPos(bindings?.interactionPads, 6, loadPos);
            Vector3 anchor = GetGrassBayAnchorPos(loadPadPos);

            if (_bayGrassStackRoot == null)
            {
                Transform parent = bindings?.dynamicEntitiesRoot != null ? bindings.dynamicEntitiesRoot : transform;
                var rootGo = new GameObject("GrassBayDynamicStack");
                rootGo.transform.SetParent(parent, false);
                rootGo.transform.position = anchor;
                _bayGrassStackRoot = rootGo.transform;
            }

            // 无堆叠上限：有多少份牧草就真实向上叠多少捆！
            int shown = Mathf.Max(0, FeederGrassStock);
            SetVisualActive(_bayGrassStackRoot, shown > 0);
            if (shown > 0)
                EnsureGrassStackCapacity(_bayGrassStackRoot, _bayGrassTokens, shown, "BayGrass", 4, 0.24f, 0.22f, 0.12f, 0.21f, new Vector3(0.40f, 0.20f, 0.34f));
            for (int i = 0; i < _bayGrassTokens.Count; i++)
                SetVisualActive(_bayGrassTokens[i], i < shown);
        }

        private void EnsureBackCrateStackVisual()
        {
            if (_backCrateStackRoot != null || bindings == null || bindings.playerBackDrawerRoot == null) return;
            // 背后木箱紧贴人物中背部 (y=0.56, z=-0.36)，既不穿背也不向后浮空过远
            Transform crateRoot = bindings.playerBackDrawerRoot;
            crateRoot.localPosition = new Vector3(0f, 0.56f, -0.36f);
            Transform wallBase = crateRoot.Find("DrawerBase");
            if (wallBase != null) { wallBase.localPosition = Vector3.zero; wallBase.localScale = new Vector3(0.76f, 0.06f, 0.52f); }
            Transform wallL = crateRoot.Find("DrawerWallL");
            if (wallL != null) { wallL.localPosition = new Vector3(-0.36f, 0.11f, 0f); wallL.localScale = new Vector3(0.04f, 0.22f, 0.52f); }
            Transform wallR = crateRoot.Find("DrawerWallR");
            if (wallR != null) { wallR.localPosition = new Vector3(0.36f, 0.11f, 0f); wallR.localScale = new Vector3(0.04f, 0.22f, 0.52f); }
            Transform wallB = crateRoot.Find("DrawerWallB");
            if (wallB != null) { wallB.localPosition = new Vector3(0f, 0.11f, -0.24f); wallB.localScale = new Vector3(0.76f, 0.22f, 0.04f); }

            var rootGo = new GameObject("BackCrateDividedStack");
            rootGo.transform.SetParent(crateRoot, false);
            rootGo.transform.localPosition = Vector3.zero;
            _backCrateStackRoot = rootGo.transform;

            CachePrimitiveMeshes();
            _backCrateTokens = new Transform[16];
            for (int i = 0; i < 16; i++)
            {
                var go = new GameObject($"CrateItem_{i}");
                go.transform.SetParent(_backCrateStackRoot, false);
                int layer = i / 4, slot = i % 4;
                // 2×2 扩大间距：X=±0.19 (间距 0.38m)，Z=±0.15 (间距 0.30m)，层高 0.29m
                go.transform.localPosition = new Vector3((slot % 2 == 0 ? -0.19f : 0.19f), 0.14f + layer * 0.29f, (slot / 2 == 0 ? -0.15f : 0.15f));
                go.AddComponent<MeshFilter>().sharedMesh = _primCubeMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.SetActive(false);
                _backCrateTokens[i] = go.transform;
            }

            // 3 层水平木质隔板（每 4 件一层之间隔开，严格贴合木箱内壁 0.70×0.46）
            Material woodMat = GetOrCreateTokenMat(new Color(0.62f, 0.42f, 0.22f));
            _backCrateDividers = new Transform[3];
            for (int d = 0; d < 3; d++)
            {
                var div = new GameObject($"CrateDivider_{d}");
                div.transform.SetParent(_backCrateStackRoot, false);
                div.transform.localPosition = new Vector3(0f, 0.285f + d * 0.29f, 0f);
                div.transform.localScale = new Vector3(0.70f, 0.03f, 0.46f);
                div.AddComponent<MeshFilter>().sharedMesh = _primCubeMesh;
                var mr = div.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (woodMat != null) mr.sharedMaterial = woodMat;
                div.SetActive(false);
                _backCrateDividers[d] = div.transform;
            }
        }
        private static Mesh _primCubeMesh;
        private static Mesh _primSphereMesh;
        private static Mesh _primCylinderMesh;

        private void EnsureDynamicShelfTokens()
        {
            if (_dynamicShelfTokens != null || _shelfItemSlots == null) return;
            Transform parent = bindings?.dynamicEntitiesRoot != null ? bindings.dynamicEntitiesRoot : transform;
            CachePrimitiveMeshes();
            _dynamicShelfTokens = new Transform[_shelfItemSlots.Length][];
            for (int i = 0; i < _shelfItemSlots.Length; i++)
            {
                if (_shelfItemSlots[i] == null) continue;
                int len = _shelfItemSlots[i].Length;
                _dynamicShelfTokens[i] = new Transform[len];
                for (int s = 0; s < len; s++)
                {
                    var go = new GameObject($"DynShelfItem_{i}_{s}");
                    go.transform.SetParent(parent, false);
                    var mf = go.AddComponent<MeshFilter>();
                    mf.sharedMesh = _primCubeMesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                    go.SetActive(false);
                    _dynamicShelfTokens[i][s] = go.transform;
                }
            }
        }

        private void CachePrimitiveMeshes()
        {
            if (_primCubeMesh != null && _primSphereMesh != null && _primCylinderMesh != null) return;
            var tmpC = GameObject.CreatePrimitive(PrimitiveType.Cube); _primCubeMesh = tmpC.GetComponent<MeshFilter>().sharedMesh; Destroy(tmpC);
            var tmpS = GameObject.CreatePrimitive(PrimitiveType.Sphere); _primSphereMesh = tmpS.GetComponent<MeshFilter>().sharedMesh; Destroy(tmpS);
            var tmpY = GameObject.CreatePrimitive(PrimitiveType.Cylinder); _primCylinderMesh = tmpY.GetComponent<MeshFilter>().sharedMesh; Destroy(tmpY);
        }

        private struct CachedProductVisual
        {
            public bool attempted;
            public Mesh mesh;
            public Material[] mats;
            public Vector3 scale;
            public Quaternion rot;
        }
        private readonly CachedProductVisual[] _prodVisualCache = new CachedProductVisual[7];

        private static float GetProductTokenTargetSize(ProductType prod)
        {
            switch (prod)
            {
                case ProductType.Egg: return 0.28f;
                case ProductType.Milk: return 0.32f;
                case ProductType.Wool: return 0.34f;
                case ProductType.Cake: return 0.34f;
                case ProductType.Cheese: return 0.34f;
                case ProductType.Sweater: return 0.34f;
                default: return 0.34f;
            }
        }

        private void ConfigureProductTokenVisual(Transform tok, ProductType prod)
        {
            var mf = tok.GetComponent<MeshFilter>();
            var mr = tok.GetComponent<MeshRenderer>();
            if (mf == null || mr == null) return;

            int pIdx = Mathf.Clamp((int)prod, 0, _prodVisualCache.Length - 1);
            if (!_prodVisualCache[pIdx].attempted)
            {
                _prodVisualCache[pIdx].attempted = true;
                GameObject pf = GetProductPrefab(prod);
                if (pf != null)
                {
                    var pfMf = pf.GetComponentInChildren<MeshFilter>(true);
                    var pfMr = pf.GetComponentInChildren<MeshRenderer>(true);
                    if (pfMf != null && pfMf.sharedMesh != null && pfMr != null)
                    {
                        Quaternion relRot = Quaternion.Inverse(pf.transform.rotation) * pfMf.transform.rotation;
                        Vector3 mb = pfMf.sharedMesh.bounds.size;
                        Vector3 ls = pfMf.transform.lossyScale;
                        Vector3 scaled = new Vector3(
                            Mathf.Abs(mb.x * ls.x),
                            Mathf.Abs(mb.y * ls.y),
                            Mathf.Abs(mb.z * ls.z));
                        Vector3 rX = relRot * new Vector3(scaled.x, 0f, 0f);
                        Vector3 rY = relRot * new Vector3(0f, scaled.y, 0f);
                        Vector3 rZ = relRot * new Vector3(0f, 0f, scaled.z);
                        Vector3 effSize = new Vector3(
                            Mathf.Abs(rX.x) + Mathf.Abs(rY.x) + Mathf.Abs(rZ.x),
                            Mathf.Abs(rX.y) + Mathf.Abs(rY.y) + Mathf.Abs(rZ.y),
                            Mathf.Abs(rX.z) + Mathf.Abs(rY.z) + Mathf.Abs(rZ.z));
                        float maxD = Mathf.Max(effSize.x, Mathf.Max(effSize.y, effSize.z));
                        float target = GetProductTokenTargetSize(prod);
                        float factor = maxD > 0.001f ? target / maxD : 1f;
                        _prodVisualCache[pIdx].mesh = pfMf.sharedMesh;
                        _prodVisualCache[pIdx].mats = pfMr.sharedMaterials;
                        _prodVisualCache[pIdx].rot = relRot;
                        _prodVisualCache[pIdx].scale = new Vector3(
                            Mathf.Abs(ls.x) * factor,
                            Mathf.Abs(ls.y) * factor,
                            Mathf.Abs(ls.z) * factor);
                    }
                }
            }

            if (_prodVisualCache[pIdx].mesh != null)
            {
                mf.sharedMesh = _prodVisualCache[pIdx].mesh;
                if (_prodVisualCache[pIdx].mats != null && _prodVisualCache[pIdx].mats.Length > 0)
                    mr.sharedMaterials = _prodVisualCache[pIdx].mats;
                tok.localScale = _prodVisualCache[pIdx].scale;
                tok.localRotation = _prodVisualCache[pIdx].rot;
                return;
            }

            CachePrimitiveMeshes();
            Color c;
            switch (prod)
            {
                case ProductType.Egg:
                    mf.sharedMesh = _primSphereMesh;
                    tok.localScale = new Vector3(0.22f, 0.30f, 0.22f);
                    c = new Color(1.00f, 0.94f, 0.74f); // 暖奶油鸡蛋
                    break;
                case ProductType.Wool:
                    mf.sharedMesh = _primSphereMesh;
                    tok.localScale = new Vector3(0.34f, 0.28f, 0.34f);
                    c = new Color(0.95f, 0.92f, 0.85f); // 蓬松奶白羊毛
                    break;
                case ProductType.Milk:
                    mf.sharedMesh = _primCylinderMesh;
                    tok.localScale = new Vector3(0.20f, 0.22f, 0.20f);
                    c = new Color(0.80f, 0.91f, 1.00f); // 清透奶瓶蓝白
                    break;
                case ProductType.Cake:
                    mf.sharedMesh = _primCylinderMesh;
                    tok.localScale = new Vector3(0.34f, 0.14f, 0.34f);
                    c = new Color(1.00f, 0.58f, 0.68f); // 草莓奶油蛋糕
                    break;
                case ProductType.Sweater:
                    mf.sharedMesh = _primCubeMesh;
                    tok.localScale = new Vector3(0.36f, 0.16f, 0.28f);
                    c = new Color(0.33f, 0.60f, 0.88f); // 折叠蓝毛衣
                    break;
                case ProductType.Cheese:
                    mf.sharedMesh = _primCylinderMesh;
                    tok.localScale = new Vector3(0.32f, 0.12f, 0.32f);
                    c = new Color(0.97f, 0.75f, 0.14f); // 金黄奶酪轮
                    break;
                default: // HayBale / Grass
                    mf.sharedMesh = _primCubeMesh;
                    tok.localScale = new Vector3(0.36f, 0.22f, 0.26f);
                    c = new Color(0.37f, 0.77f, 0.23f); // 鲜绿牧草捆
                    break;
            }
            Material mat = GetOrCreateTokenMat(c);
            if (mat != null) mr.sharedMaterial = mat;
        }

        private Material GetOrCreateTokenMat(Color color)
        {
            int key = ((int)(color.r * 255f) << 16) | ((int)(color.g * 255f) << 8) | (int)(color.b * 255f);
            if (!_tokenMatPool.TryGetValue(key, out Material mat) || mat == null)
            {
                Shader s = Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("Universal Render Pipeline/Lit");
                if (s != null)
                {
                    mat = new Material(s) { enableInstancing = true };
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                    _tokenMatPool[key] = mat;
                }
            }
            return mat;
        }

        private void EnsurePlayerAndMowerGrassStacks()
        {
            if (bindings == null) return;
            CachePrimitiveMeshes();
            if (_mowerGrassStackRoot == null && bindings.playerMowerVisual != null)
            {
                var rootGo = new GameObject("MowerBackGrassStack");
                rootGo.transform.SetParent(bindings.playerMowerVisual, false);
                rootGo.transform.localPosition = new Vector3(0f, 0.44f, -0.78f); // 割草机车斗草箱
                _mowerGrassStackRoot = rootGo.transform;
            }
            if (_handGrassStackRoot == null && bindings.playerFootVisual != null)
            {
                var rootGo = new GameObject("PlayerWaistGrassBasket");
                rootGo.transform.SetParent(bindings.playerFootVisual, false);
                // V9.1 双背包区分：按 Anim_Human_Carry_Idle 实测双手骨骼中点 (0.012, 0.600, 0.195) 精确贴合掌心，2×2 紧凑堆叠
                rootGo.transform.localPosition = new Vector3(0.01f, 0.56f, 0.26f);
                if (bindings.prefabGrassBasket != null)
                {
                    var basket = Instantiate(bindings.prefabGrassBasket, rootGo.transform);
                    basket.name = "BasketBase";
                    basket.transform.localPosition = new Vector3(0f, -0.02f, 0f);
                    basket.transform.localRotation = Quaternion.identity;
                    basket.transform.localScale = Vector3.one * 0.88f;
                    foreach (var c in basket.GetComponentsInChildren<Collider>(true)) Destroy(c);
                    foreach (var r in basket.GetComponentsInChildren<Renderer>(true))
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                else
                {
                    var basketRim = new GameObject("BasketBase");
                    basketRim.transform.SetParent(rootGo.transform, false);
                    basketRim.transform.localPosition = new Vector3(0f, 0.025f, 0f);
                    basketRim.transform.localScale = new Vector3(0.42f, 0.05f, 0.26f);
                    basketRim.AddComponent<MeshFilter>().sharedMesh = _primCubeMesh;
                    var bmr = basketRim.AddComponent<MeshRenderer>();
                    bmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    bmr.sharedMaterial = GetOrCreateTokenMat(new Color(0.56f, 0.72f, 0.30f));
                }
                _handGrassStackRoot = rootGo.transform;
            }
        }

        private readonly float[] _mowerGrassPopTimers = new float[24];

        private void TriggerMowerGrassSlotPop(int slotIndex)
        {
            if (slotIndex >= 0 && slotIndex < _mowerGrassPopTimers.Length)
                _mowerGrassPopTimers[slotIndex] = 0.18f;
        }

        private void TriggerAllMowerGrassStackPop()
        {
            int maxBinVisual = Mathf.Max(1, GetMaxGrassBin());
            int count = PlayerGrass <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt((PlayerGrass / (float)maxBinVisual) * _mowerGrassPopTimers.Length), 1, _mowerGrassPopTimers.Length);
            for (int i = 0; i < count; i++)
                _mowerGrassPopTimers[i] = 0.18f;
        }

        private void SpawnGrassBundleToMowerBack(Vector3 startPos, int addedCount = 1)
        {
            // 按满箱比例映射到车斗 24 捆（6 层）的当前顶部槽位，并实时追踪车斗世界坐标，避免车开动后草落空地
            int maxBinVisual = Mathf.Max(1, GetMaxGrassBin());
            int topVisualIdx = Mathf.Clamp(Mathf.CeilToInt((PlayerGrass / (float)maxBinVisual) * 24f) - 1, 0, 23);
            int spawnCount = Mathf.Clamp(addedCount, 1, 3);
            for (int k = 0; k < spawnCount; k++)
            {
                int clampedIdx = Mathf.Clamp(topVisualIdx - k, 0, 23);
                int layer = clampedIdx / 4, slot = clampedIdx % 4;
                Vector3 localTop = new Vector3(slot % 2 == 0 ? -0.22f : 0.22f, 0.10f + layer * 0.18f, slot / 2 == 0 ? -0.18f : 0.18f);
                Vector3 jitterStart = startPos + new Vector3(UnityEngine.Random.Range(-0.26f, 0.26f), k * 0.08f, UnityEngine.Random.Range(-0.26f, 0.26f));
                Vector3 dst = _mowerGrassStackRoot != null
                    ? _mowerGrassStackRoot.TransformPoint(localTop)
                    : (bindings?.playerMowerVisual != null ? bindings.playerMowerVisual.TransformPoint(new Vector3(0f, 0.54f + layer * 0.18f, -0.78f)) : PlayerPos + Vector3.up * 0.6f);
                int capturedIdx = clampedIdx;
                SpawnFlyingDrop(jitterStart, dst, ProductType.HayBale, () => TriggerMowerGrassSlotPop(capturedIdx), exactEnd: true, liveEndGetter: () =>
                {
                    if (PlayerInMower && _mowerGrassStackRoot != null)
                        return _mowerGrassStackRoot.TransformPoint(localTop);
                    if (!PlayerInMower && _handGrassStackRoot != null)
                        return _handGrassStackRoot.TransformPoint(new Vector3(0f, 0.12f, 0f));
                    return dst;
                });
            }
        }

        // ---- 8 Visible 3D Helper Roles (全部绑定真实场景锚点，彻底告别旧 PxToWorld 坐标与卡原点/卡围栏！) ----
        private Vector3 GetHelperExitPos()
        {
            return bindings != null && bindings.shopSouthDoorExit != null
                ? bindings.shopSouthDoorExit.position + new Vector3(0f, 0f, -1.1f)
                : new Vector3(-3.60f, 0.04f, -29.70f);
        }

        private Vector3 GetBarnWarehousePos()
        {
            return GetAnchorPos(bindings?.interactionPads, 9, new Vector3(8.20f, 0.04f, 2.60f));
        }

        private Vector3 GetHelperIdlePos(string roleId, int unitIdx)
        {
            if (roleId == "vet") return new Vector3(3.55f, 0.04f, 12.50f); // 畜栏东侧主土路，畅通直达三座圈
            if (roleId == "workshop") return GetAnchorPos(bindings?.interactionPads, 11, new Vector3(7.80f, 0.04f, 16.20f)); // 东北石板广场中心
            if (roleId == "cashier")
            {
                Vector3 cc = GetCashierCounterPos();
                return new Vector3(cc.x + (unitIdx == 0 ? 0.35f : -0.35f), 0.04f, cc.z + 1.05f); // 收银台正北侧操作位
            }
            if (roleId == "security")
            {
                Vector3 ex = bindings != null && bindings.shopSouthDoorExit != null ? bindings.shopSouthDoorExit.position : new Vector3(-3.60f, 0.04f, -28.55f);
                return new Vector3(ex.x, 0.04f, ShopSouthAisleZ); // 商店南净空主通道
            }
            if (roleId.StartsWith("pen_"))
            {
                var p = GetPen(roleId.Substring(4));
                if (p != null) return new Vector3(p.centerPos.x, 0.04f, p.centerPos.z);
            }
            return GetAnchorPos(bindings?.interactionPads, 7, new Vector3(-1.80f, 0.04f, -10.60f)); // 割草区十字中心 P08
        }

        private void SpawnHelperUnit(HelperGroupRuntime grp)
        {
            bool onShift = IsStaffShiftHour();
            Vector3 p = onShift ? GetHelperIdlePos(grp.roleId, grp.units.Count) : GetHelperExitPos();
            GameObject helperPrefab = bindings?.prefabFarmer;
            if (grp.roleId == "vet" && bindings?.prefabHelperVet != null) helperPrefab = bindings.prefabHelperVet;
            else if (grp.roleId == "security" && bindings?.prefabHelperSecurity != null) helperPrefab = bindings.prefabHelperSecurity;
            else if (grp.roleId == "cashier" && bindings?.prefabHelperCashier != null) helperPrefab = bindings.prefabHelperCashier;
            else if (grp.roleId == "pen_chicken" && bindings?.prefabHelperChicken != null) helperPrefab = bindings.prefabHelperChicken;
            else if (grp.roleId == "pen_sheep" && bindings?.prefabHelperSheep != null) helperPrefab = bindings.prefabHelperSheep;
            else if (grp.roleId == "pen_cow" && bindings?.prefabHelperCow != null) helperPrefab = bindings.prefabHelperCow;
            else if ((grp.roleId == "workshop" || grp.roleId == "mechanic") && bindings?.prefabHelperMechanic != null) helperPrefab = bindings.prefabHelperMechanic;
            Transform vis = SpawnSimpleVisual($"Helper_{grp.roleId}", helperPrefab, p, 1.42f, 0f, Color.white);
            if (vis != null) vis.gameObject.SetActive(onShift);
            var hm = vis != null ? vis.GetComponent<CozyMeshyPlayerMotion>() : null;
            grp.units.Add(new HelperUnitRuntime { pos = p, phase = onShift ? "idle" : "offDuty", offMap = !onShift, visual = vis, motion = hm });
        }

        private void UpdateHelpersAI(float dt)
        {
            bool onShift = IsStaffShiftHour();
            bool hasShopCust = GetActiveInShopCustomers() > 0;
            int shelfCap = GetShelfCapacity();
            Vector3 exitPos = GetHelperExitPos();

            // 全局天赋「疾风脚步」(+6%/级，全员移速) × Stage 2 预埋「金牌团队」(+10%/级，全体雇员效率)
            float talentSpdMult = TalentManager.Instance.GetMultiplier(TalentType.SwiftStep)
                * TalentManager.Instance.GetMultiplier(TalentType.GoldenTeam);
            for (int gi = 0; gi < HelperGroups.Count; gi++)
            {
                var grp = HelperGroups[gi];
                float spd = RanchCoords.PxToMeters(SSOT.helpers.base_speed_px_s * (1f + (grp.speedLv - 1) * SSOT.helpers.speed_bonus_per_lv) * talentSpdMult);

                for (int ui = 0; ui < grp.units.Count; ui++)
                {
                    var u = grp.units[ui];
                    if (u.speechTimer > 0f) u.speechTimer = Mathf.Max(0f, u.speechTimer - dt);
                    bool shouldWork = onShift || (grp.roleId == "cashier" && hasShopCust && !u.offMap);

                    if (!shouldWork)
                    {
                        if (!u.offMap)
                        {
                            u.phase = "goingHome";
                            u.isActivelyWorking = false;
                            float yaw = u.visual != null ? u.visual.eulerAngles.y : 0f;
                            if (MoveHelperAlongPath(u, ref yaw, exitPos, spd * 1.1f, dt) < 0.6f)
                            {
                                u.offMap = true; u.carryingGrass = false; u.carryingProd = false; u.carryAmt = 0;
                                SyncHelperCarryVisual(u);
                                if (u.visual != null) u.visual.gameObject.SetActive(false);
                            }
                            else if (u.visual != null) { u.visual.position = u.pos; u.visual.rotation = Quaternion.Euler(0f, yaw, 0f); }
                        }
                        continue;
                    }
                    else if (u.offMap)
                    {
                        u.offMap = false; u.pos = exitPos; u.phase = "idle";
                        if (u.visual != null) u.visual.gameObject.SetActive(true);
                    }

                    // 防止任何旧存档或异常初始化让员工停留在世界原点 (0,0)
                    if (u.pos.sqrMagnitude < 0.01f)
                        u.pos = GetHelperIdlePos(grp.roleId, ui);

                    u.isActivelyWorking = false;
                    float hYaw = u.visual != null ? u.visual.eulerAngles.y : 0f;
                    if (grp.roleId == "mower") TickMowerHelper(grp, u, spd, dt, ref hYaw);
                    else if (grp.roleId == "vet") TickVetHelper(grp, u, spd, dt, ref hYaw);
                    else if (grp.roleId == "security") TickSecurityHelper(u, spd, dt, ref hYaw);
                    else if (grp.roleId == "cashier")
                    {
                        Vector3 cPos = GetHelperIdlePos("cashier", ui);
                        if (MoveHelperAlongPath(u, ref hYaw, cPos, spd, dt) < 0.65f && hasShopCust)
                            u.isActivelyWorking = true;
                    }
                    else if (grp.roleId == "workshop") TickWorkshopHelper(u, spd, shelfCap, dt, ref hYaw);
                    else if (grp.roleId.StartsWith("pen_")) TickPenHelper(grp.roleId.Substring(4), u, spd, shelfCap, dt, ref hYaw);

                    if (u.visual != null)
                    {
                        u.visual.position = u.pos;
                        u.visual.rotation = Quaternion.Euler(0f, hYaw, 0f);
                    }
                    if (u.motion != null)
                    {
                        u.motion.SetCarry(u.carryingGrass || u.carryingProd);
                        u.motion.SetWorking(u.isActivelyWorking);
                    }
                    SyncHelperCarryVisual(u);
                }
            }
            ApplyHelperSoftSeparation(dt);

            // Decay interrupted animal healing if neither player nor vet treated them this frame
            for (int pi = 0; pi < Pens.Count; pi++)
            {
                if (!Pens[pi].unlocked) continue;
                for (int ai = 0; ai < Pens[pi].animals.Count; ai++)
                {
                    var a = Pens[pi].animals[ai];
                    if (a.state == "sick" && !a.beingHealed && a.healProgress > 0f)
                        a.healProgress = Mathf.Max(0f, a.healProgress - dt * 0.35f);
                }
            }
        }

        private void GetPenOuterBounds(PenRuntime pen, out float minX, out float maxX, out float minZ, out float maxZ)
        {
            var rig = GetPenExpansionRig(pen.key);
            if (rig != null)
            {
                rig.GetSafeWorldBounds(-0.05f, out minX, out maxX, out minZ, out maxZ);
                return;
            }
            int idx = pen.key == "cow" ? 0 : (pen.key == "sheep" ? 1 : 2);
            if (bindings != null && bindings.penSafeBounds != null && idx < bindings.penSafeBounds.Length && bindings.penSafeBounds[idx] != null)
            {
                Bounds b = bindings.penSafeBounds[idx].bounds;
                minX = b.min.x; maxX = b.max.x;
                minZ = b.min.z; maxZ = b.max.z;
                return;
            }
            AnimalPenExpansionRig.GetLevelDimensions(pen.level + 1, out float w, out float h);
            float eastX = pen.troughPos.x + 0.5f;
            minX = eastX - w; maxX = eastX;
            minZ = pen.centerPos.z - h * 0.5f; maxZ = pen.centerPos.z + h * 0.5f;
        }

        private void ApplyHelperSoftSeparation(float dt)
        {
            const float minDist = 0.58f;
            const float minDistSq = minDist * minDist;
            float maxPush = 1.6f * dt;
            for (int ga = 0; ga < HelperGroups.Count; ga++)
            {
                var uaList = HelperGroups[ga].units;
                for (int ua = 0; ua < uaList.Count; ua++)
                {
                    var a = uaList[ua];
                    if (a.offMap || a.phase == "goingHome") continue;
                    for (int gb = ga; gb < HelperGroups.Count; gb++)
                    {
                        var ubList = HelperGroups[gb].units;
                        int startUb = gb == ga ? ua + 1 : 0;
                        for (int ub = startUb; ub < ubList.Count; ub++)
                        {
                            var b = ubList[ub];
                            if (b.offMap || b.phase == "goingHome") continue;
                            float dx = a.pos.x - b.pos.x;
                            float dz = a.pos.z - b.pos.z;
                            float dSq = dx * dx + dz * dz;
                            if (dSq >= minDistSq) continue;
                            float d = Mathf.Sqrt(dSq);
                            if (d < 0.001f) { dx = 1f; dz = 0f; d = 1f; }
                            float push = Mathf.Min((minDist - d) * 0.5f, maxPush);
                            float nx = dx / d, nz = dz / d;
                            a.pos.x += nx * push; a.pos.z += nz * push;
                            b.pos.x -= nx * push; b.pos.z -= nz * push;
                            ResolveNpcStaticObstacles(ref a.pos, 0.26f);
                            ResolveNpcStaticObstacles(ref b.pos, 0.26f);
                            if (a.visual != null) a.visual.position = a.pos;
                            if (b.visual != null) b.visual.position = b.pos;
                        }
                    }
                }
            }
        }

        // ---- Unified Zero-GC NPC Static Obstacle Cache (Street Benches/Planters, Shop Shelves/Walls/Cashier, Meadow Fences) ----
        private readonly List<Rect> _npcStaticObstacles = new List<Rect>(32);
        private readonly Rect[] _npcShelfObstacles = new Rect[6];
        private readonly bool[] _npcShelfObstacleValid = new bool[6];
        private bool _npcObstaclesCached;

        private const float ShopNorthAisleZ = -20.25f;   // North corridor behind Row 1 shelves (connects North back door & Cashier)
        private const float ShopMiddleAisleZ = -23.50f;  // Clear aisle between Row 1 (-22.0) and Row 2 (-25.0) shelves
        private const float ShopSouthAisleZ = -26.55f;   // Clear aisle south of Row 2 (-25.0) shelves
        private const float SidewalkClearZ = -29.45f;    // Clear open sidewalk south of all ShopPlanter/ShopBench (-27.95)
        private const float MeadowGateX = -1.80f;        // Aligned center of MeadowNorthDoubleGate / MeadowSouthGate / Door_ShopNorthBack
        private const float MeadowNorthGateZ = -3.90f;
        private const float MeadowSouthGateZ = -17.30f;
        private const float ShopNorthBackDoorZ = -19.20f;

        private void EnsureNpcObstacleCache()
        {
            if (_npcObstaclesCached) return;
            _npcObstaclesCached = true;
            _npcStaticObstacles.Clear();

            // 1. Street sidewalk decor (benches & planters)
            string[] decorNames = { "ShopBench_0", "ShopBench_1", "ShopPlanter_0", "ShopPlanter_1", "ShopPlanter_2" };
            for (int i = 0; i < decorNames.Length; i++)
                TryAddNpcObstacleByName(decorNames[i], 0.04f, false);

            // 2. Meadow perimeter fence lines (open gaps kept free at North Double Gate & South Gate)
            string[] meadowFences = { "MeadowFenceW", "MeadowFenceE", "MeadowFenceE (1)", "MeadowFenceN_W", "MeadowFenceN_E", "MeadowFenceS_W", "MeadowFenceS_E" };
            for (int i = 0; i < meadowFences.Length; i++)
                TryAddNpcObstacleByName(meadowFences[i], 0.05f, true);

            // 3. Shop interior walls, cashier counter & perimeter crates
            string[] shopSolids =
            {
                "CashierCounter",
                "ShopNorthWallL", "ShopNorthWallR", "ShopWestWall", "ShopEastWall", "ShopSouthLipL", "ShopSouthLipR",
                "NorthWallCrate_0", "NorthWallCrate_1", "NorthWallCrate_2", "NorthWallCrate_3",
                "WestWallCrate_0", "WestWallCrate_1"
            };
            for (int i = 0; i < shopSolids.Length; i++)
                TryAddNpcObstacleByName(shopSolids[i], 0.02f, false);

            // 4. Shop shelves (tracked separately so locked/hidden shelves don't block)
            for (int i = 0; i < 6; i++)
            {
                _npcShelfObstacleValid[i] = false;
                var go = GameObject.Find($"ShopShelf_{i + 1}");
                if (go == null) continue;
                var col = go.GetComponent<BoxCollider>();
                Bounds b;
                if (col != null)
                {
                    Vector3 wc = go.transform.TransformPoint(col.center);
                    Vector3 ws = Vector3.Scale(col.size, new Vector3(Mathf.Abs(go.transform.lossyScale.x), Mathf.Abs(go.transform.lossyScale.y), Mathf.Abs(go.transform.lossyScale.z)));
                    b = new Bounds(wc, ws);
                }
                else if (TryComputeWorldRendererBounds(go, out b)) { }
                else
                {
                    b = new Bounds(go.transform.position, new Vector3(2.2f, 1.5f, 1.05f));
                }
                _npcShelfObstacles[i] = Rect.MinMaxRect(b.min.x - 0.02f, b.min.z - 0.02f, b.max.x + 0.02f, b.max.z + 0.02f);
                _npcShelfObstacleValid[i] = true;
            }
        }

        private void TryAddNpcObstacleByName(string objName, float pad, bool minFenceThickness)
        {
            var go = GameObject.Find(objName);
            if (go == null) return;
            Bounds b;
            var col = go.GetComponent<BoxCollider>();
            if (col != null && !col.isTrigger)
            {
                Vector3 wc = go.transform.TransformPoint(col.center);
                Vector3 ws = Vector3.Scale(col.size, new Vector3(Mathf.Abs(go.transform.lossyScale.x), Mathf.Abs(go.transform.lossyScale.y), Mathf.Abs(go.transform.lossyScale.z)));
                b = new Bounds(wc, ws);
            }
            else if (!TryComputeWorldRendererBounds(go, out b)) return;

            float minX = b.min.x, maxX = b.max.x, minZ = b.min.z, maxZ = b.max.z;
            if (minFenceThickness)
            {
                if (maxX - minX < 0.34f) { float cx = (minX + maxX) * 0.5f; minX = cx - 0.17f; maxX = cx + 0.17f; }
                if (maxZ - minZ < 0.34f) { float cz = (minZ + maxZ) * 0.5f; minZ = cz - 0.17f; maxZ = cz + 0.17f; }
            }
            _npcStaticObstacles.Add(Rect.MinMaxRect(minX - pad, minZ - pad, maxX + pad, maxZ + pad));
        }

        private static bool TryComputeWorldRendererBounds(GameObject go, out Bounds b)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true);
            b = default;
            bool has = false;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null || rends[i].gameObject.name.Contains("BlobShadow")) continue;
                if (!has) { b = rends[i].bounds; has = true; }
                else b.Encapsulate(rends[i].bounds);
            }
            return has;
        }

        private void ResolveNpcStaticObstacles(ref Vector3 pos, float radius)
        {
            EnsureNpcObstacleCache();
            for (int iter = 0; iter < 2; iter++)
            {
                bool pushed = false;
                for (int i = 0; i < _npcStaticObstacles.Count; i++)
                    if (PushCircleOutOfRect(ref pos, _npcStaticObstacles[i], radius)) pushed = true;

                for (int i = 0; i < _npcShelfObstacles.Length && i < Shelves.Count; i++)
                {
                    if (!_npcShelfObstacleValid[i] || !Shelves[i].unlocked) continue;
                    if (PushCircleOutOfRect(ref pos, _npcShelfObstacles[i], radius)) pushed = true;
                }
                if (!pushed) break;
            }
        }

        private static bool PushCircleOutOfRect(ref Vector3 pos, Rect r, float radius)
        {
            float cx = Mathf.Clamp(pos.x, r.xMin, r.xMax);
            float cz = Mathf.Clamp(pos.z, r.yMin, r.yMax);
            float dx = pos.x - cx;
            float dz = pos.z - cz;
            float sq = dx * dx + dz * dz;
            if (sq >= radius * radius) return false;

            if (sq > 0.00001f)
            {
                float d = Mathf.Sqrt(sq);
                float push = (radius - d) + 0.004f;
                pos.x += (dx / d) * push;
                pos.z += (dz / d) * push;
            }
            else
            {
                float dL = Mathf.Abs(pos.x - r.xMin);
                float dR = Mathf.Abs(r.xMax - pos.x);
                float dS = Mathf.Abs(pos.z - r.yMin);
                float dN = Mathf.Abs(r.yMax - pos.z);
                float m = Mathf.Min(Mathf.Min(dL, dR), Mathf.Min(dS, dN));
                float off = radius + 0.01f;
                if (m == dS) pos.z = r.yMin - off;
                else if (m == dN) pos.z = r.yMax + off;
                else if (m == dL) pos.x = r.xMin - off;
                else pos.x = r.xMax + off;
            }
            return true;
        }

        /// <summary>挑选商店内离起点与终点最近的竖向空道（避开 3 列货架）。</summary>
        private static float PickShopVerticalAisleX(float fromX, float toX)
        {
            float best = -3.90f;
            float bestCost = Mathf.Abs(fromX - best) + Mathf.Abs(toX - best);
            float c1 = -8.90f;
            float cost1 = Mathf.Abs(fromX - c1) + Mathf.Abs(toX - c1);
            if (cost1 < bestCost) { bestCost = cost1; best = c1; }
            float c2 = 1.05f;
            float cost2 = Mathf.Abs(fromX - c2) + Mathf.Abs(toX - c2);
            if (cost2 < bestCost) { best = c2; }
            return best;
        }

        /// <summary>返回商店内部 3 条净空横道（北廊 -20.25 / 中道 -23.50 / 南道 -26.55）中最近的一条。</summary>
        private static float PickNearestShopHorizontalAisleZ(float z)
        {
            float best = ShopMiddleAisleZ;
            float bd = Mathf.Abs(z - best);
            if (Mathf.Abs(z - ShopNorthAisleZ) < bd) { bd = Mathf.Abs(z - ShopNorthAisleZ); best = ShopNorthAisleZ; }
            if (Mathf.Abs(z - ShopSouthAisleZ) < bd) { best = ShopSouthAisleZ; }
            return best;
        }

        /// <summary>商店内零穿模折线航点：严禁斜穿 6 组货架或收银台。</summary>
        private static Vector3 ComputeShopInteriorWaypoint(Vector3 pos, Vector3 goal)
        {
            // 特例：目的地在收银台正北侧操作位（X > 2.6, Z > -21.2），先沿 X=1.05 上北廊再横入柜台后方
            bool goalBehindCashier = goal.x > 2.60f && goal.z > -21.20f;
            bool posBehindCashier = pos.x > 2.60f && pos.z > -21.20f;
            if (goalBehindCashier && !posBehindCashier)
            {
                if (pos.z < -21.00f)
                {
                    if (Mathf.Abs(pos.x - 1.05f) > 0.45f)
                    {
                        float az = PickNearestShopHorizontalAisleZ(pos.z);
                        return Mathf.Abs(pos.z - az) > 0.35f ? new Vector3(pos.x, 0.04f, az) : new Vector3(1.05f, 0.04f, az);
                    }
                    return new Vector3(1.05f, 0.04f, ShopNorthAisleZ);
                }
                return new Vector3(goal.x, 0.04f, ShopNorthAisleZ);
            }
            if (posBehindCashier && !goalBehindCashier)
            {
                if (pos.x > 1.35f) return new Vector3(1.05f, 0.04f, ShopNorthAisleZ);
                return new Vector3(1.05f, 0.04f, PickNearestShopHorizontalAisleZ(goal.z));
            }

            // 是否跨过了货架带（Row 1: Z∈[-22.55,-21.45]，Row 2: Z∈[-25.55,-24.45]）
            bool posNearRow1 = pos.z > -22.85f && pos.z < -21.15f;
            bool posNearRow2 = pos.z > -25.85f && pos.z < -24.15f;
            bool sameAisleBand = Mathf.Abs(pos.z - goal.z) < 1.15f && !posNearRow1 && !posNearRow2;
            if (sameAisleBand)
            {
                // 同在一条空道内且没有跨越收银台区域，直行即可
                return goal;
            }

            float posAisleZ = PickNearestShopHorizontalAisleZ(pos.z);
            float goalAisleZ = PickNearestShopHorizontalAisleZ(goal.z);

            // 若目标和当前在不同横道，先对齐最近横道 -> 走到竖向空道 -> 纵移至目标横道 -> 横移至目标
            if (Mathf.Abs(posAisleZ - goalAisleZ) > 1.2f)
            {
                float vx = PickShopVerticalAisleX(pos.x, goal.x);
                if (Mathf.Abs(pos.z - posAisleZ) > 0.38f && Mathf.Abs(pos.x - vx) > 0.55f)
                    return new Vector3(pos.x, 0.04f, posAisleZ);
                if (Mathf.Abs(pos.x - vx) > 0.45f)
                    return new Vector3(vx, 0.04f, posAisleZ);
                if (Mathf.Abs(pos.z - goalAisleZ) > 0.38f)
                    return new Vector3(vx, 0.04f, goalAisleZ);
            }
            else if (Mathf.Abs(pos.x - goal.x) > 1.25f && Mathf.Abs(pos.z - goalAisleZ) > 0.38f)
            {
                return new Vector3(pos.x, 0.04f, goalAisleZ);
            }
            return goal;
        }

        // ---- 统一零 GC 2D 网格 A* 寻路器（全员共用，直接由场景实时 Collider 自动烘焙） ----
        private readonly NpcGridPathfinder _npcNavGrid = new NpcGridPathfinder();
        private void MarkNavGridDirty() => _npcNavGrid.MarkDirty();

        /// <summary>
        /// 统一零 GC 寻路跟随：按需从 _npcNavGrid 规划无穿模平滑路径并顺滑沿航点行进。
        /// 适用于全体雇员、商店顾客与浣熊，彻底杜绝任何穿围栏/穿货架/穿花台/卡门柱。
        /// </summary>
        private float FollowNavPath(ref Vector3 pos, ref float yaw, Vector3 target, float spd, float dt,
            List<Vector3> path, ref int pathIdx, ref Vector3 cachedGoal, ref int cachedVer, ref float repathTimer)
        {
            _npcNavGrid.EnsureBaked(bindings != null ? bindings.playerRoot : null);

            float dDirect = FlatDist(pos, target);
            if (dDirect <= 0.08f) return dDirect;

            repathTimer -= dt;
            bool needRepath = path.Count == 0
                || pathIdx >= path.Count
                || cachedVer != _npcNavGrid.Version
                || FlatDist(cachedGoal, target) > 0.55f
                || repathTimer <= 0f;

            if (needRepath)
            {
                _npcNavGrid.FindPath(pos, target, path);
                pathIdx = 0;
                cachedGoal = target;
                cachedVer = _npcNavGrid.Version;
                repathTimer = 0.65f;
                // 跳过已经在脚边的首航点，避免原地微转
                while (pathIdx < path.Count - 1 && FlatDist(pos, path[pathIdx]) < 0.22f)
                    pathIdx++;
            }

            Vector3 wp = (pathIdx < path.Count) ? path[pathIdx] : target;
            MoveEntity(ref pos, ref yaw, wp, spd, dt, avoidObstacles: false);

            float reach = (pathIdx < path.Count - 1) ? 0.24f : 0.10f;
            if (pathIdx < path.Count && FlatDist(pos, wp) <= reach)
                pathIdx++;

            return FlatDist(pos, target);
        }

        /// <summary>员工统一 A* 寻路接口（彻底替代旧手写 if/else 分区规则）。</summary>
        private float MoveHelperAlongPath(HelperUnitRuntime u, ref float yaw, Vector3 target, float spd, float dt)
        {
            return FollowNavPath(ref u.pos, ref yaw, target, spd, dt,
                u.navPath, ref u.navIdx, ref u.navGoal, ref u.navGridVersion, ref u.navRepathTimer);
        }

        private void TickMowerHelper(HelperGroupRuntime grp, HelperUnitRuntime u, float spd, float dt, ref float yaw)
        {
            int maxCarry = Mathf.RoundToInt((SSOT.helpers.mower_carry_base + grp.speedLv * SSOT.helpers.mower_carry_per_lv)
                * TalentManager.Instance.GetMultiplier(TalentType.GoldenTeam));
            if (u.phase == "idle" || u.phase == "cutting")
            {
                if (u.carryAmt >= maxCarry)
                {
                    var pen = FindHungryTroughPen();
                    u.targetPenKey = pen != null ? pen.key : null;
                    u.phase = pen != null ? "toTrough" : "toFeeder";
                    return;
                }
                if (u.targetTuftIdx < 0 && bindings?.grassSystem != null)
                    u.targetTuftIdx = bindings.grassSystem.FindNearestMatureTuft(u.pos);
                if (u.targetTuftIdx < 0)
                {
                    if (u.carryAmt > 0) { var pen = FindHungryTroughPen(); u.targetPenKey = pen?.key; u.phase = pen != null ? "toTrough" : "toFeeder"; }
                    else MoveHelperAlongPath(u, ref yaw, GetHelperIdlePos("mower", 0), spd * 0.6f, dt);
                    return;
                }
                Vector3 tPos = bindings.grassSystem.Tufts[u.targetTuftIdx].WorldPos;
                u.phase = "cutting";
                if (MoveHelperAlongPath(u, ref yaw, tPos, spd, dt) < 0.65f)
                {
                    // 仅在真正走到草丛旁挥镰收割时才播放作业动作；回草场赶路途中保持正常行走
                    u.isActivelyWorking = true;
                    u.attackCd -= dt;
                    if (u.attackCd <= 0f)
                    {
                        u.attackCd = SSOT.grass_system.hit_interval_sec * 1.35f;
                        float hAtk = SSOT.mower_bench.atk.paired_hp_values[Mathf.Clamp(grp.speedLv - 1, 0, 4)];
                        if (bindings.grassSystem.DamageTuftByHelper(u.targetTuftIdx, hAtk))
                        {
                            u.carryingGrass = true;
                            u.carryAmt += SSOT.grass_system.helper_fixed_yield_per_tuft;
                            u.targetTuftIdx = -1;
                        }
                    }
                }
            }
            else if (u.phase == "toTrough")
            {
                var pen = GetPen(u.targetPenKey);
                if (pen == null) { u.phase = "toFeeder"; return; }
                // 直接走向东侧主路喂草圆环 (troughPadPos)，无需钻进畜栏内部再原路退出
                Vector3 feedSpot = pen.troughPadPos.sqrMagnitude > 0.01f ? pen.troughPadPos : pen.troughPos;
                if (MoveHelperAlongPath(u, ref yaw, feedSpot, spd, dt) < 0.85f)
                {
                    int give = Mathf.Min(u.carryAmt, Mathf.FloorToInt(pen.cfg.trough_caps[pen.troughLv] - pen.troughGrass));
                    if (give > 0) { pen.troughGrass += give; u.carryAmt -= give; AddPopup(pen.troughPos + Vector3.up * 1.4f, $"🚜 +{give}🌿", new Color(0.72f, 0.96f, 0.52f)); }
                    u.phase = u.carryAmt > 0 ? "toFeeder" : "idle";
                    if (u.carryAmt <= 0) u.carryingGrass = false;
                }
            }
            else if (u.phase == "toFeeder")
            {
                Vector3 parkPos = GetAnchorPos(bindings?.truckLRouteWaypoints, 0, u.pos);
                Vector3 loadPos = GetAnchorPos(bindings?.truckLRouteWaypoints, 1, parkPos);
                if (MoveHelperAlongPath(u, ref yaw, loadPos, spd, dt) < 1.65f)
                {
                    int stock = FeederGrassStock;
                    int carried = u.carryAmt;
                    int transferred = RanchGameplayRules.TransferMowerGrassToFeeder(ref stock, ref carried);
                    FeederGrassStock = stock;
                    u.carryAmt = carried;
                    u.carryingGrass = false;
                    u.phase = "idle";
                    if (transferred > 0)
                        AddPopup(loadPos + Vector3.up * 1.4f, $"🚜→🚚 +{transferred}🌿", new Color(0.60f, 0.96f, 0.48f));
                }
            }
        }

        private PenRuntime FindHungryTroughPen()
        {
            for (int i = 0; i < Pens.Count; i++)
                if (Pens[i].unlocked && Pens[i].troughGrass < Pens[i].cfg.trough_caps[Pens[i].troughLv]) return Pens[i];
            return null;
        }

        private void TickVetHelper(HelperGroupRuntime grp, HelperUnitRuntime u, float spd, float dt, ref float yaw)
        {
            AnimalRuntime sick = null;
            for (int i = 0; i < Pens.Count && sick == null; i++)
                if (Pens[i].unlocked) foreach (var a in Pens[i].animals) if (a.state == "sick") { sick = a; break; }

            if (sick != null)
            {
                float dSick = FlatDist(u.pos, sick.pos);
                if (dSick < 0.90f)
                {
                    Vector3 face = sick.pos - u.pos;
                    if (face.sqrMagnitude > 0.0004f)
                        yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, 360f * dt);
                    sick.beingHealed = true;
                    float vetDur = SSOT.pens.vet_heal_duration_sec / (1f + (grp.speedLv - 1) * SSOT.helpers.speed_bonus_per_lv);
                    sick.healProgress += dt / Mathf.Max(0.4f, vetDur);
                    if (sick.healProgress >= 1f)
                    {
                        sick.state = "hungry"; sick.healProgress = 0f; sick.beingHealed = false;
                        u.motion?.TriggerTreatHeal();
                        AddPopup(sick.pos + Vector3.up * 1.3f, "🩺 治愈完成！", new Color(0.55f, 0.96f, 0.65f));
                    }
                }
                else
                {
                    MoveHelperAlongPath(u, ref yaw, sick.pos, spd * 1.1f, dt);
                }
                return;
            }

            // Priority 2: Clean animal poops!
            PenRuntime poopPen = null; int poopIdx = -1; float bestD = float.MaxValue;
            for (int pi = 0; pi < Pens.Count; pi++)
            {
                if (!Pens[pi].unlocked) continue;
                for (int i = 0; i < Pens[pi].poops.Count; i++)
                {
                    float d = FlatDist(u.pos, Pens[pi].poops[i].pos);
                    if (d < bestD) { bestD = d; poopPen = Pens[pi]; poopIdx = i; }
                }
            }
            if (poopPen != null && poopIdx >= 0)
            {
                if (MoveHelperAlongPath(u, ref yaw, poopPen.poops[poopIdx].pos, spd * 1.05f, dt) < 0.70f)
                {
                    var po = poopPen.poops[poopIdx]; poopPen.poops.RemoveAt(poopIdx);
                    if (po.visual != null) Destroy(po.visual.gameObject);
                    int bonus = 6 * Mathf.Max(1, RanchStar);
                    Gold += bonus;
                    RecordSale(null, 0, bonus);
                    poopPen.fertilizerBoostLeft = Mathf.Max(poopPen.fertilizerBoostLeft, 10f);
                    AddPopup(po.pos + Vector3.up * 1f, $"🩺🌱 制肥+{bonus}G", new Color(0.65f, 0.96f, 0.72f));
                    OnUiDirty?.Invoke();
                }
            }
            else
            {
                Vector3 vetIdle = GetHelperIdlePos("vet", 0);
                if (FlatDist(u.pos, vetIdle) > 0.25f)
                    MoveHelperAlongPath(u, ref yaw, vetIdle, spd * 0.65f, dt);
                else
                    yaw = Mathf.MoveTowardsAngle(yaw, -90f, 180f * dt); // 站定朝西面朝牧场观察
            }
        }

        private void TickSecurityHelper(HelperUnitRuntime u, float spd, float dt, ref float yaw)
        {
            if (u.attackCd > 0f) u.attackCd = Mathf.Max(0f, u.attackCd - dt);
            RaccoonRuntime targetRac = null;
            for (int i = 0; i < Raccoons.Count; i++) if (Raccoons[i].state != "defeated") { targetRac = Raccoons[i]; break; }
            if (targetRac != null)
            {
                if (MoveHelperAlongPath(u, ref yaw, targetRac.pos, spd * 1.25f, dt) < 0.95f && u.attackCd <= 0f)
                {
                    u.attackCd = 0.55f;
                    u.motion?.TriggerShoutMegaphone();
                    DamageRaccoon(targetRac, u.pos);
                }
            }
            else if (ShopTrash.Count > 0)
            {
                int best = 0; float bestD = float.MaxValue;
                for (int i = 0; i < ShopTrash.Count; i++) { float d = FlatDist(u.pos, ShopTrash[i].pos); if (d < bestD) { bestD = d; best = i; } }
                if (MoveHelperAlongPath(u, ref yaw, ShopTrash[best].pos, spd * 1.1f, dt) < 0.65f)
                {
                    var tr = ShopTrash[best]; ShopTrash.RemoveAt(best);
                    if (tr.visual != null) Destroy(tr.visual.gameObject);
                    int bonus = 5 * Mathf.Max(1, RanchStar);
                    Gold += bonus;
                    RecordSale(null, 0, bonus);
                    AddPopup(tr.pos + Vector3.up * 1f, $"🧹 +{bonus}G", new Color(0.65f, 0.96f, 0.72f));
                    OnUiDirty?.Invoke();
                }
            }
            else
            {
                Vector3 secBase = GetHelperIdlePos("security", 0);
                Vector3 patrol = secBase + new Vector3(Mathf.Sin(Time.time * 0.8f) * 4.2f, 0f, 0f);
                MoveHelperAlongPath(u, ref yaw, patrol, spd * 0.65f, dt);
            }
        }

        private void TickWorkshopHelper(HelperUnitRuntime u, float spd, int shelfCap, float dt, ref float yaw)
        {
            if (u.carryingProd)
            {
                if (u.carryRole == "feedMachine")
                {
                    var m = GetMachine(u.targetMachineKey);
                    if (m != null && MoveHelperAlongPath(u, ref yaw, m.pos, spd, dt) < 1.55f)
                    {
                        u.isActivelyWorking = true;
                        int hCap = m.cfg.hopper_caps[m.level - 1];
                        int add = Mathf.Min(u.carryAmt, hCap - m.inBuf);
                        m.inBuf += add;
                        if (u.carryAmt > add) WarehouseItems[(int)u.carryProd] += (u.carryAmt - add);
                        u.carryingProd = false; u.carryAmt = 0; u.carryRole = null;
                    }
                    return;
                }
                ShelfRuntime sh = FindOpenShelf(shelfCap);
                Vector3 dst = sh != null ? sh.pos + new Vector3(0f, 0f, -1.05f) : GetBarnWarehousePos();
                if (MoveHelperAlongPath(u, ref yaw, dst, spd, dt) < 0.85f)
                {
                    if (sh != null && sh.items.Count < shelfCap) sh.items.Add(u.carryProd);
                    else if (GetWarehouseTotal() < WarehouseCap) WarehouseItems[(int)u.carryProd]++;
                    u.carryingProd = false; u.carryAmt = 0;
                }
            }
            else
            {
                MachineRuntime readyM = null, hungryM = null;
                foreach (var m in Machines)
                {
                    if (!m.unlocked) continue;
                    if (readyM == null && m.outBuf > 0) readyM = m;
                    if (hungryM == null && m.inBuf < m.cfg.hopper_caps[m.level - 1] - 2 && WarehouseItems[(int)m.inProd] >= 2) hungryM = m;
                }
                if (readyM != null)
                {
                    if (MoveHelperAlongPath(u, ref yaw, readyM.outPilePos, spd, dt) < 0.75f && readyM.outBuf > 0)
                    {
                        readyM.outBuf--; u.carryingProd = true; u.carryProd = readyM.outProd; u.carryAmt = 1; u.carryRole = "toShelf";
                    }
                }
                else if (BalerOutBuf > 0)
                {
                    if (MoveHelperAlongPath(u, ref yaw, BalerPilePos, spd, dt) < 0.75f && BalerOutBuf > 0)
                    {
                        BalerOutBuf--; u.carryingProd = true; u.carryProd = ProductType.HayBale; u.carryAmt = 1; u.carryRole = "toShelf";
                    }
                }
                else if (hungryM != null)
                {
                    Vector3 whPos = GetBarnWarehousePos();
                    if (MoveHelperAlongPath(u, ref yaw, whPos, spd, dt) < 1.25f)
                    {
                        int hCap = hungryM.cfg.hopper_caps[hungryM.level - 1];
                        int take = Mathf.Min(SSOT.helpers.workshop_feed_carry_per_trip, WarehouseItems[(int)hungryM.inProd], hCap - hungryM.inBuf);
                        if (take > 0)
                        {
                            WarehouseItems[(int)hungryM.inProd] -= take;
                            u.carryingProd = true; u.carryProd = hungryM.inProd; u.carryAmt = take; u.carryRole = "feedMachine"; u.targetMachineKey = hungryM.key;
                        }
                    }
                }
                else MoveHelperAlongPath(u, ref yaw, GetHelperIdlePos("workshop", 0), spd * 0.6f, dt);
            }
        }

        private void TickPenHelper(string penKey, HelperUnitRuntime u, float spd, int shelfCap, float dt, ref float yaw)
        {
            var pen = GetPen(penKey); if (pen == null) return;
            if (u.carryingProd)
            {
                var mach = GetMachine(pen.machineKey);
                bool machNeeds = mach != null && mach.unlocked && mach.inBuf < mach.cfg.hopper_caps[mach.level - 1];
                ShelfRuntime sh = FindOpenShelf(shelfCap);
                Vector3 dst = machNeeds ? mach.pos : (sh != null ? sh.pos + new Vector3(0f, 0f, -1.05f) : GetBarnWarehousePos());
                if (MoveHelperAlongPath(u, ref yaw, dst, spd, dt) < (machNeeds ? 1.55f : 0.85f))
                {
                    int rem = u.carryAmt;
                    if (machNeeds)
                    {
                        int put = Mathf.Min(rem, mach.cfg.hopper_caps[mach.level - 1] - mach.inBuf);
                        mach.inBuf += put; rem -= put;
                    }
                    if (rem > 0 && sh != null && sh.items.Count < shelfCap)
                    {
                        int put = Mathf.Min(rem, shelfCap - sh.items.Count);
                        for (int k = 0; k < put; k++) sh.items.Add(u.carryProd);
                        rem -= put;
                    }
                    if (rem > 0 && GetWarehouseTotal() < WarehouseCap)
                        WarehouseItems[(int)u.carryProd] += Mathf.Min(rem, WarehouseCap - GetWarehouseTotal());
                    u.carryingProd = false; u.carryAmt = 0;
                }
            }
            else
            {
                if (pen.key == "chicken" && pen.groundEggs.Count > 0)
                {
                    if (MoveHelperAlongPath(u, ref yaw, pen.groundEggs[0].pos, spd, dt) < 0.65f)
                    {
                        var eg = pen.groundEggs[0]; pen.groundEggs.RemoveAt(0);
                        if (eg.visual != null) Destroy(eg.visual.gameObject);
                        u.carryingProd = true; u.carryProd = ProductType.Egg; u.carryAmt = 1;
                    }
                }
                else
                {
                    AnimalRuntime rd = null;
                    foreach (var a in pen.animals) if (a.state == "ready") { rd = a; break; }
                    if (rd != null)
                    {
                        if (MoveHelperAlongPath(u, ref yaw, rd.pos, spd, dt) < 0.75f)
                        {
                            rd.state = "hungry"; u.carryingProd = true; u.carryProd = pen.rawProduct; u.carryAmt = pen.qtyLv;
                        }
                    }
                    else MoveHelperAlongPath(u, ref yaw, pen.centerPos, spd * 0.6f, dt);
                }
            }
        }

        private ShelfRuntime FindOpenShelf(int shelfCap)
        {
            for (int i = 0; i < Shelves.Count; i++) if (Shelves[i].unlocked && Shelves[i].items.Count < shelfCap) return Shelves[i];
            return null;
        }

        // ---- Direct Retail Shop, Checkout CD, Queue (8->22), Traffic & Raccoons ----
        private void PerformStreetAutoShout()
        {
            StreetShoutActiveLeft = StreetShoutActiveDuration;
            // 若主角手里拿着草则保持抱草姿势不切叫卖动作；仅空手时播放上下半身分离叫卖动作（下半身继续自由移动）
            if (!PlayerInMower && PlayerGrass == 0) _playerMotion?.TriggerShoutMegaphone();
            RanchVfxController.Instance.PlayShoutWave(PlayerPos, 2);
            AddPopup(PlayerPos + Vector3.up * 1.6f, "📣 来看看！", new Color(1f, 0.9f, 0.4f));
            float shoutR = StreetShoutRadius; // 初始 0.95m (1/5)，随 ShoutLv 升级扩展！
            int invited = 0;
            for (int i = 0; i < Passersby.Count; i++)
            {
                var p = Passersby[i];
                if (p.lured || p.riders <= 0) continue;
                if (FlatDist(PlayerPos, p.pos) <= shoutR && UnityEngine.Random.value < 0.68f)
                {
                    p.lured = true; p.stopTimer = p.type == "walk" ? 0.1f : 1.2f;
                    invited += p.riders;
                    for (int r = 0; r < p.riders; r++) SpawnCustomerEntering(p.pos + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), 0f, 0.5f), false);
                }
            }
            if (invited > 0)
            {
                if (GetActiveInShopCustomers() >= GetMaxShopCustomers()) ShowToast($"🏪 店内已满 {GetMaxShopCustomers()}/{GetMaxShopCustomers()} 人！快结账或扩容！");
                else ShowToast($"📣 街头吆喝招来 {invited} 位顾客进店！");
            }
        }

        private int CountPassersby(string type, bool matchType)
        {
            int count = 0;
            for (int i = 0; i < Passersby.Count; i++)
            {
                bool isMatch = Passersby[i].type == type;
                if (isMatch == matchType) count++;
            }
            return count;
        }

        private float NextCarSpawnInterval()
        {
            var interval = SSOT.shop_and_events.street_traffic?.car_spawn_interval_sec;
            float min = interval != null && interval.Length >= 2 ? interval[0] : 4.0f;
            float max = interval != null && interval.Length >= 2 ? interval[1] : 5.5f;
            return UnityEngine.Random.Range(min, Mathf.Max(min, max));
        }

        private void SeedInitialStreetCars()
        {
            var traffic = SSOT.shop_and_events.street_traffic;
            int maxCars = Mathf.Max(1, traffic?.max_active_cars ?? 2);
            float[] initialX = traffic?.initial_car_positions_x;
            for (int i = CountPassersby("car", true); i < maxCars; i++)
            {
                float x = initialX != null && i < initialX.Length ? initialX[i] : (i % 2 == 0 ? -6.0f : 7.0f);
                int direction = i % 2 == 0 ? 1 : -1;
                SpawnPasserby("car", x, direction);
            }
            _carSpawnTimer = NextCarSpawnInterval();
        }

        private void SpawnPasserby(string forcedType = null, float? initialX = null, int? forcedDirection = null)
        {
            int star = FreeExploreUnlocked ? 5 : RanchStar;
            // Ambient cars have their own spawner. Star-gated pedestrian types never suppress street traffic.
            string[] types = star >= 3 ? new[] { "walk", "bike", "trike" }
                : (star >= 2 ? new[] { "walk", "bike" } : new[] { "walk" });
            string t = string.IsNullOrEmpty(forcedType) ? types[UnityEngine.Random.Range(0, types.Length)] : forcedType;
            var traffic = SSOT.shop_and_events.street_traffic;
            int riders = RanchGameplayRules.GetPasserbyRiderCount(t, star,
                traffic?.car_passenger_unlock_star ?? 4, traffic?.car_riders ?? 4);
            float laneZ = t == "car"   ? (bindings?.streetLaneCar   != null ? bindings.streetLaneCar.position.z   : -30.7f)
                        : t == "trike" ? (bindings?.streetLaneTrike != null ? bindings.streetLaneTrike.position.z : -29.8f)
                        : t == "bike"  ? (bindings?.streetLaneBike  != null ? bindings.streetLaneBike.position.z  : -29.1f)
                                       : (bindings?.streetLaneWalk  != null ? bindings.streetLaneWalk.position.z  : -28.6f);
            float spd = t == "car" ? (traffic?.car_speed ?? 3.2f) : (t == "trike" ? 2.4f : (t == "bike" ? 2.0f : 0.675f));
            bool fromLeft = forcedDirection.HasValue ? forcedDirection.Value >= 0 : UnityEngine.Random.value < 0.5f;
            // Opposing vehicles use two sub-lanes instead of passing through each other.
            if (t == "car") laneZ += fromLeft ? 0.32f : -0.32f;
            float leftEdge  = (bindings?.spCustLeft  != null) ? bindings.spCustLeft.position.x  : -16.5f;
            float rightEdge = (bindings?.spCustRight != null) ? bindings.spCustRight.position.x : 9.0f;
            float spawnX = initialX ?? (t == "walk" ? (fromLeft ? leftEdge : rightEdge) : (fromLeft ? -17.5f : 17.5f));
            Vector3 p = new Vector3(spawnX, 0.04f, laneZ);
            GameObject[] walkPrefabs = { bindings?.prefabShopperWoman, bindings?.prefabShopperBoy, bindings?.prefabShopperGirl };
            GameObject carPrefab = (bindings != null && bindings.prefabCarSedan != null) ? bindings.prefabCarSedan : bindings?.prefabJeep;
            GameObject prefab = t == "car" ? carPrefab : (t == "trike" ? bindings?.prefabPickup : (t == "bike" ? bindings?.prefabBike : walkPrefabs[UnityEngine.Random.Range(0, walkPrefabs.Length)]));
            float sz = t == "car" ? (traffic?.car_target_size ?? 2.9f) : (t == "trike" ? 1.75f : (t == "bike" ? 1.35f : 1.32f));
            float yawDeg = fromLeft ? 90f : -90f;
            Transform vis = SpawnSimpleVisual($"Traffic_{t}", prefab, p, sz, yawDeg, Color.white);
            if (t == "walk") ApplyShopperColorVariant(vis, _shopperVariantCounter++);
            else if ((t == "bike" || t == "trike") && vis != null)
            {
                // 街道自行车与三轮车均配备顾客骑行者（坐姿播放 Anim_Human_Drive_Sit，避免空车滑行）
                GameObject riderPrefab = walkPrefabs[UnityEngine.Random.Range(0, walkPrefabs.Length)];
                if (riderPrefab != null)
                {
                    int dirSign = fromLeft ? 1 : -1;
                    bool isTrike = t == "trike";
                    Vector3 riderWorldPos = isTrike
                        ? new Vector3(p.x - dirSign * 0.24f, p.y + 0.48f, p.z)
                        : new Vector3(p.x - dirSign * 0.08f, p.y + 0.36f, p.z);
                    Transform rider = SpawnSimpleVisual(isTrike ? "TrikeRider" : "BikeRider", riderPrefab, riderWorldPos, isTrike ? 1.08f : 1.18f, yawDeg, Color.white);
                    if (rider != null)
                    {
                        ApplyShopperColorVariant(rider, _shopperVariantCounter++);
                        Transform rShadow = rider.Find("BlobShadow");
                        if (rShadow != null) rShadow.gameObject.SetActive(false);
                        var riderMotion = rider.GetComponent<CozyMeshyPlayerMotion>();
                        if (riderMotion != null) riderMotion.SetDriving(true);
                        rider.SetParent(vis, true);
                    }
                }
            }
            Passersby.Add(new PasserbyRuntime { type = t, riders = riders, speed = spd, pos = p, dir = fromLeft ? 1 : -1, visual = vis });
        }

        private void SpawnCustomerEntering(Vector3 spawnPos, bool isTourist)
        {
            var rt = SSOT.shop_and_events.raccoon_thief;
            int unlockedShelves = 0; bool anyGoods = false;
            foreach (var s in Shelves) { if (s.unlocked) { unlockedShelves++; if (s.items.Count > 0) anyGoods = true; } }
            if (!isTourist && anyGoods && DayCount >= rt.unlock_min_day && unlockedShelves >= rt.unlock_min_shelves
                && Raccoons.Count < rt.max_active && UnityEngine.Random.value < rt.spawn_chance)
            {
                Transform rVis = SpawnSimpleVisual("RaccoonThief", bindings?.prefabRaccoon, spawnPos, 1.85f, 0f, Color.white);
                Raccoons.Add(new RaccoonRuntime { pos = spawnPos, hp = rt.hp, maxHp = rt.hp, state = "roaming", stealCd = 20f, targetLoot = 0, visual = rVis });
                ShowToast("🦝 宝藏浣熊出没！靠近驱赶爆钞票和蓝钻！");
                PushSideAlert("raccoon_in", "info", "🦝", "宝藏浣熊来啦！", "不偷货！靠近驱赶爆出钞票与蓝钻宝箱！", new Vector3(-3.6f, 0f, -24.2f), 9.5f);
                return;
            }

            if (GetActiveInShopCustomers() >= GetMaxShopCustomers()) return;
            ProductType want = PickWeightedCustomerProduct();
            int qty = Mathf.Clamp(1 + UnityEngine.Random.Range(0, 3) + (RanchStar - 1), 1, SSOT.shop_and_events.customer_qty_cap);
            GameObject[] cPrefabs = { bindings?.prefabShopperWoman, bindings?.prefabShopperBoy, bindings?.prefabShopperGirl };
            Transform vis = SpawnSimpleVisual("Customer", cPrefabs[UnityEngine.Random.Range(0, cPrefabs.Length)], spawnPos, 1.38f, 0f, Color.white);
            ApplyShopperColorVariant(vis, _shopperVariantCounter++);
            Vector3 browseTarget = (bindings != null && bindings.shopInteriorZone != null)
                ? new Vector3(
                    UnityEngine.Random.Range(bindings.shopInteriorZone.bounds.min.x + 2.2f, bindings.shopInteriorZone.bounds.max.x - 5.2f),
                    0.04f,
                    ShopMiddleAisleZ) // exact clear middle aisle between shelf rows (-23.50)
                : new Vector3(UnityEngine.Random.Range(-11.5f, 1.0f), 0.04f, ShopMiddleAisleZ);
            var cust = new CustomerRuntime
            {
                pos = spawnPos,
                targetPos = browseTarget,
                browseTimer = UnityEngine.Random.Range(SSOT.shop_and_events.customer_browse_sec[0], SSOT.shop_and_events.customer_browse_sec[1]),
                wantProd = want, wantQty = qty, waitTimer = SSOT.shop_and_events.customer_impatient_wait_sec,
                isTourist = isTourist, visual = vis,
                motion = vis != null ? vis.GetComponent<CozyMeshyPlayerMotion>() : null
            };
            // 优先分配一个已解锁货架前的分散横排槽位，让顾客一排排逛货架而不是挤成一团
            ShelfRuntime initShelf = PickRoundRobinUnlockedShelf();
            if (initShelf != null)
                cust.targetPos = EnsureShelfBrowseSpot(cust, initShelf);
            Customers.Add(cust);
        }

        private ProductType PickWeightedCustomerProduct()
        {
            var unlocked = new List<ProductType>();
            foreach (var p in Pens) if (p.unlocked) unlocked.Add(p.rawProduct);
            foreach (var m in Machines) if (m.unlocked) unlocked.Add(m.outProd);
            if (BalerOutBuf > 0 || PlayerBag[(int)ProductType.HayBale] > 0) unlocked.Add(ProductType.HayBale);
            if (unlocked.Count == 0) return ProductType.Egg;

            var stocked = new List<ProductType>();
            foreach (var s in Shelves) if (s.unlocked) foreach (var it in s.items) stocked.Add(it);
            if (stocked.Count > 0 && UnityEngine.Random.value < SSOT.shop_and_events.customer_demand_weighting.in_stock_weight)
                return stocked[UnityEngine.Random.Range(0, stocked.Count)];
            return unlocked[UnityEngine.Random.Range(0, unlocked.Count)];
        }

        private const float QueueLaneX = 3.55f;
        private const float QueueHeadZ = -22.55f;
        private const float QueueCornerZ = -24.45f;
        private const float QueueStepZ = 0.95f;
        private const float QueueStepX = 1.00f;

        // 货架前分散浏览横排站位（前排 5 人并排看货，后排 4 人错位补位；零 GC 复用数组）
        private static readonly Vector3[] ShelfBrowseOffsets =
        {
            new Vector3(-0.96f, 0f, -1.08f),
            new Vector3(-0.48f, 0f, -1.08f),
            new Vector3( 0.00f, 0f, -1.08f),
            new Vector3( 0.48f, 0f, -1.08f),
            new Vector3( 0.96f, 0f, -1.08f),
            new Vector3(-0.72f, 0f, -1.68f),
            new Vector3(-0.24f, 0f, -1.68f),
            new Vector3( 0.24f, 0f, -1.68f),
            new Vector3( 0.72f, 0f, -1.68f),
        };
        private int _browseShelfCursor;
        private readonly int[] _shelfSlotCounts = new int[9];

        private ShelfRuntime PickRoundRobinUnlockedShelf()
        {
            int unlockedCount = 0;
            for (int i = 0; i < Shelves.Count; i++) if (Shelves[i].unlocked) unlockedCount++;
            if (unlockedCount == 0) return null;
            int pick = _browseShelfCursor % unlockedCount;
            _browseShelfCursor++;
            for (int i = 0; i < Shelves.Count; i++)
            {
                if (!Shelves[i].unlocked) continue;
                if (pick-- == 0) return Shelves[i];
            }
            return null;
        }

        private Vector3 EnsureShelfBrowseSpot(CustomerRuntime c, ShelfRuntime sh)
        {
            if (sh == null) return c.targetPos;
            if (c.browseShelfId != sh.id || c.browseSlotIdx < 0 || c.browseSlotIdx >= ShelfBrowseOffsets.Length)
            {
                for (int k = 0; k < _shelfSlotCounts.Length; k++) _shelfSlotCounts[k] = 0;
                for (int i = 0; i < Customers.Count; i++)
                {
                    var o = Customers[i];
                    if (o == c) continue;
                    if (o.state != "browsing" && o.state != "seeking" && o.state != "waiting") continue;
                    if (o.browseShelfId == sh.id && o.browseSlotIdx >= 0 && o.browseSlotIdx < _shelfSlotCounts.Length)
                        _shelfSlotCounts[o.browseSlotIdx]++;
                }
                int bestSlot = 0;
                int bestCount = _shelfSlotCounts[0];
                for (int k = 1; k < _shelfSlotCounts.Length; k++)
                {
                    if (_shelfSlotCounts[k] < bestCount)
                    {
                        bestCount = _shelfSlotCounts[k];
                        bestSlot = k;
                    }
                }
                c.browseShelfId = sh.id;
                c.browseSlotIdx = bestSlot;
            }
            Vector3 off = ShelfBrowseOffsets[c.browseSlotIdx];
            return new Vector3(sh.pos.x + off.x, 0.04f, sh.pos.z + off.z);
        }

        private void ApplyShopCustomerSoftSeparation(float dt, float minShopZ)
        {
            const float minDist = 0.68f;
            const float minDistSq = minDist * minDist;
            float maxPush = 2.0f * dt;
            for (int i = 0; i < Customers.Count; i++)
            {
                var a = Customers[i];
                if (a.pos.z < minShopZ) continue;
                if (a.state != "browsing" && a.state != "seeking" && a.state != "waiting") continue;
                for (int j = i + 1; j < Customers.Count; j++)
                {
                    var b = Customers[j];
                    if (b.pos.z < minShopZ) continue;
                    if (b.state != "browsing" && b.state != "seeking" && b.state != "waiting") continue;
                    float dx = a.pos.x - b.pos.x;
                    float dz = a.pos.z - b.pos.z;
                    float dSq = dx * dx + dz * dz;
                    if (dSq >= minDistSq) continue;
                    float d = Mathf.Sqrt(dSq);
                    if (d < 0.001f) { dx = 1f; dz = 0f; d = 1f; }
                    float push = Mathf.Min((minDist - d) * 0.5f, maxPush);
                    float nx = dx / d, nz = dz / d;
                    a.pos.x += nx * push; a.pos.z += nz * push;
                    b.pos.x -= nx * push; b.pos.z -= nz * push;
                    if (a.pos.z < minShopZ) a.pos.z = minShopZ;
                    if (b.pos.z < minShopZ) b.pos.z = minShopZ;
                    ResolveNpcStaticObstacles(ref a.pos, 0.26f);
                    ResolveNpcStaticObstacles(ref b.pos, 0.26f);
                    if (a.visual != null) a.visual.position = a.pos;
                    if (b.visual != null) b.visual.position = b.pos;
                }
            }
        }

        /// <summary>单排排队上限（默认 Lv.1 = 4 人，随收银队列等级稳步扩展至最多 8 人）。</summary>
        private int GetMaxCheckoutQueueLen()
        {
            if (ShopCapLv <= 1) return 4;
            if (ShopCapLv == 2) return 5;
            if (ShopCapLv == 3) return 6;
            return 8;
        }

        private int GetActiveQueueCount()
        {
            int cnt = 0;
            for (int i = 0; i < Customers.Count; i++)
                if (Customers[i].state == "toCashier" || Customers[i].state == "checkout")
                    cnt++;
            return cnt;
        }

        private readonly List<CustomerRuntime> _queueScratch = new List<CustomerRuntime>(16);

        /// <summary>数学级去重：把所有排队顾客严格按 FIFO 顺序压实为唯一序号 0, 1, 2, ...，杜绝任何两人同槽重叠。</summary>
        private void NormalizeQueueSlots()
        {
            _queueScratch.Clear();
            for (int i = 0; i < Customers.Count; i++)
            {
                var c = Customers[i];
                if (c.state == "toCashier" || c.state == "checkout")
                    _queueScratch.Add(c);
            }
            if (_queueScratch.Count == 0) return;
            Vector3 slot0 = GetCheckoutSlotWorldPos(0);
            _queueScratch.Sort((a, b) =>
            {
                int ai = a.queueSlotIdx >= 0 ? a.queueSlotIdx : 9999;
                int bi = b.queueSlotIdx >= 0 ? b.queueSlotIdx : 9999;
                if (ai != bi) return ai.CompareTo(bi);
                return FlatDist(a.pos, slot0).CompareTo(FlatDist(b.pos, slot0));
            });
            for (int i = 0; i < _queueScratch.Count; i++)
                _queueScratch[i].queueSlotIdx = i;
        }

        private Vector3 GetCheckoutSlotWorldPos(int qIdx)
        {
            // 严格单排 L 型通道（完全走在红绳内侧且绝不穿货架 6: X∈[-2.50,-0.30] Z∈[-25.53,-24.48]）
            int idx = Mathf.Max(0, qIdx);
            if (idx <= 2)
                return new Vector3(QueueLaneX, 0.04f, QueueHeadZ - idx * QueueStepZ);
            if (idx <= 5)
                return new Vector3(QueueLaneX - (idx - 2) * QueueStepX, 0.04f, QueueCornerZ);
            // 6+ 号槽向上折入净空中道 Z=-23.50，杜绝队尾穿进 6 号货架
            return new Vector3(0.55f - (idx - 6) * QueueStepX, 0.04f, ShopMiddleAisleZ);
        }

        private float GetQueueFacingYaw(int qIdx)
        {
            // 0..2 号槽朝北面对收银台；3..5 号槽朝东沿 L 走廊往前看；6+ 号槽朝南接续队伍
            if (qIdx <= 2) return 0f;
            if (qIdx <= 5) return 90f;
            return 180f;
        }

        private CustomerRuntime FindCustomerAtQueueSlot(int slot)
        {
            for (int i = 0; i < Customers.Count; i++)
            {
                var c = Customers[i];
                if ((c.state == "toCashier" || c.state == "checkout") && c.queueSlotIdx == slot)
                    return c;
            }
            return null;
        }

        /// <summary>沿 L 型红绳通道单排顺滑移动：保持与前一名顾客 >=0.78m 跟车距离，绝不穿绳或互相穿过重叠。</summary>
        private float MoveCustomerAlongQueue(CustomerRuntime c, ref float yaw, int targetSlot, float spd, float dt)
        {
            Vector3 slotPos = GetCheckoutSlotWorldPos(targetSlot);
            // 防穿插/防重叠跟距检查：如果前面有人且距离过近，先站定等待前人迈开
            if (targetSlot > 0)
            {
                var ahead = FindCustomerAtQueueSlot(targetSlot - 1);
                if (ahead != null)
                {
                    float distAhead = FlatDist(c.pos, ahead.pos);
                    float aheadDistToGoal = FlatDist(ahead.pos, GetCheckoutSlotWorldPos(targetSlot - 1));
                    // 仅当两人同处前进路径上且离得过近时刹车等待
                    if (distAhead < 0.78f && aheadDistToGoal > 0.12f)
                    {
                        yaw = Mathf.LerpAngle(yaw, GetQueueFacingYaw(targetSlot), Mathf.Clamp01(dt * 10f));
                        return FlatDist(c.pos, slotPos);
                    }
                    if (distAhead < 0.68f)
                    {
                        yaw = Mathf.LerpAngle(yaw, GetQueueFacingYaw(targetSlot), Mathf.Clamp01(dt * 10f));
                        return FlatDist(c.pos, slotPos);
                    }
                }
            }

            Vector3 wp = slotPos;
            // 若还在队列走廊外侧（货架区），直接用全场景 A* 寻路绕开货架走到队列入口 (0.85, -24.45)
            bool inQueueCorridor = c.pos.x >= 0.35f && c.pos.z >= -24.95f && c.pos.z <= -22.20f;
            float dGoal = FlatDist(c.pos, slotPos);
            if (dGoal > 0.08f)
            {
                if (!inQueueCorridor && targetSlot <= 5)
                {
                    FollowNavPath(ref c.pos, ref yaw, new Vector3(0.85f, 0.04f, QueueCornerZ), spd, dt,
                        c.navPath, ref c.navIdx, ref c.navGoal, ref c.navGridVersion, ref c.navRepathTimer);
                }
                else if (targetSlot >= 6 && c.pos.z < ShopMiddleAisleZ - 0.35f)
                {
                    FollowNavPath(ref c.pos, ref yaw, slotPos, spd, dt,
                        c.navPath, ref c.navIdx, ref c.navGoal, ref c.navGridVersion, ref c.navRepathTimer);
                }
                else
                {
                    if (c.pos.x < QueueLaneX - 0.25f && targetSlot <= 2)
                        wp = new Vector3(QueueLaneX, 0.04f, QueueCornerZ);
                    MoveEntity(ref c.pos, ref yaw, wp, spd, dt, avoidObstacles: false);
                }
            }
            else
            {
                c.pos = new Vector3(slotPos.x, c.pos.y, slotPos.z);
                yaw = Mathf.LerpAngle(yaw, GetQueueFacingYaw(targetSlot), Mathf.Clamp01(dt * 10f));
            }
            return FlatDist(c.pos, slotPos);
        }

        private void UpdateTrafficAndCustomers(float dt, bool night)
        {
            var traffic = SSOT.shop_and_events.street_traffic;
            _carSpawnTimer -= dt;
            if (_carSpawnTimer <= 0f && CountPassersby("car", true) < Mathf.Max(1, traffic?.max_active_cars ?? 2))
            {
                SpawnPasserby("car");
                _carSpawnTimer = NextCarSpawnInterval();
            }

            // V9.1 夜晚不停工：街面行人 & 商店顾客全天候正常流动营业
            var passerInterval = traffic?.passerby_spawn_interval_sec;
            float passerMin = passerInterval != null && passerInterval.Length >= 2 ? passerInterval[0] : 1.7f;
            float passerMax = passerInterval != null && passerInterval.Length >= 2 ? passerInterval[1] : 3.0f;
            _passerSpawnTimer -= dt;
            if (_passerSpawnTimer <= 0f && CountPassersby("car", false) < Mathf.Max(1, traffic?.max_active_passersby ?? 12))
            {
                SpawnPasserby();
                _passerSpawnTimer = UnityEngine.Random.Range(passerMin, Mathf.Max(passerMin, passerMax));
            }
            _passiveCustTimer -= dt;
            if (_passiveCustTimer <= 0f)
            {
                float mult = GetRanchStarCfg().cust_cd_mult;
                _passiveCustTimer = UnityEngine.Random.Range(SSOT.shop_and_events.passive_customer_interval_sec[0], SSOT.shop_and_events.passive_customer_interval_sec[1]) * mult;
                Vector3 custSpawn = UnityEngine.Random.value < 0.5f
                    ? (bindings?.spCustLeft  != null ? bindings.spCustLeft.position  : Vector3.zero)
                    : (bindings?.spCustRight != null ? bindings.spCustRight.position : Vector3.zero);
                SpawnCustomerEntering(custSpawn, false);
            }

            for (int i = Passersby.Count - 1; i >= 0; i--)
            {
                var p = Passersby[i];
                if (p.type == "car")
                    p.riders = RanchGameplayRules.GetPasserbyRiderCount(p.type, FreeExploreUnlocked ? 5 : RanchStar,
                        traffic?.car_passenger_unlock_star ?? 4, traffic?.car_riders ?? 4);
                if (p.stopTimer > 0f && !night) p.stopTimer -= dt;
                else p.pos.x = RanchGameplayRules.AdvanceTrafficPosition(p.pos.x, p.dir, p.speed, dt, night ? 2.2f : 1f);
                if (p.visual != null)
                {
                    SetVisualActive(p.visual, true);
                    p.visual.position = p.pos;
                }
                if (RanchGameplayRules.ShouldDespawnTraffic(p.pos.x, 19f)) { if (p.visual != null) Destroy(p.visual.gameObject); Passersby.RemoveAt(i); }
            }

            // Tourist Bus Ad
            if (_busActive)
            {
                if (_busPhase == "arrive") { _busPos.x += 6.2f * dt; if (_busPos.x >= -4.2f) { _busPhase = "unload"; _busTimer = 0f; } }
                else if (_busPhase == "unload")
                {
                    _busTimer += dt;
                    if (_busTimer >= 0.25f && _busDropped < SSOT.monetization_and_offline.main_rewarded_ads.tour_bus.spawn_customers)
                    {
                        if (GetActiveInShopCustomers() < GetMaxShopCustomers())
                        {
                            _busTimer = 0f; _busDropped++;
                            SpawnCustomerEntering(_busPos + new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, 1.2f), true);
                        }
                    }
                    if (_busDropped >= SSOT.monetization_and_offline.main_rewarded_ads.tour_bus.spawn_customers) _busPhase = "leave";
                }
                else
                {
                    _busPos.x += 6.8f * dt;
                    if (_busPos.x > 20f) { _busActive = false; if (_busVisual != null) _busVisual.gameObject.SetActive(false); }
                }
                if (_busVisual != null) _busVisual.position = _busPos;
            }

            EnsureRopeRow2Hidden();
            NormalizeQueueSlots();

            // Checkout Queue & Visible Checkout CD — strictly FIFO single-file L-corridor
            Vector3 slot0Pos = GetCheckoutSlotWorldPos(0);
            CustomerRuntime front = null;
            for (int i = 0; i < Customers.Count; i++)
            {
                var cu = Customers[i];
                if (cu.state == "checkout" && cu.queueSlotIdx == 0 && FlatDist(cu.pos, slot0Pos) < 0.35f)
                {
                    front = cu;
                    break;
                }
            }
            // V9.1 经过收银台极速流式收银（玩家站位 2.2× 速 + 收银员协同）
            Vector3 cashierPos = GetCashierCounterPos();
            bool atCashier = FlatDist(PlayerPos, cashierPos) < 2.65f;
            var cGrp = GetHelperGroup("cashier");
            int activeCashiers = 0;
            if (cGrp != null) foreach (var u in cGrp.units) if (!u.offMap && u.phase != "goingHome") activeCashiers++;
            float rate = Mathf.Min(5.0f, (atCashier ? 2.2f : 0f) + activeCashiers * (1.25f + ((cGrp != null ? cGrp.speedLv : 1) - 1) * SSOT.helpers.speed_bonus_per_lv));
            CheckoutRate = rate;

            if (front != null && rate > 0f)
            {
                CashierTimer += dt * rate;
                if (CashierTimer >= SSOT.shop_and_events.cashier_checkout_sec)
                {
                    CashierTimer = 0f;
                    float touristMult = front.isTourist ? 1.25f : 1.0f; // 旅游团大巴游客自带 1.25× 慷慨小费
                    // Stage 3 预埋接口「贵宾络绎」：顾客小费触发率 (+12%/级)
                    float vipRate = TalentManager.Instance.GetBonusRate(TalentType.VipSurge);
                    bool vipTip = vipRate > 0f && UnityEngine.Random.value < vipRate;
                    if (vipTip) touristMult *= 1.25f;
                    int pay = Mathf.RoundToInt(front.gotQty * GetProductSellPrice(front.wantProd) * touristMult);
                    DropCashToStack(pay, front.pos + Vector3.up * 0.90f); // 顾客付的钱直接抛物线飞进钱堆，玩家拾取后再入 UI 绿钞！
                    RecordSale(front.wantProd, front.gotQty, pay);
                    AddPopup(cashierPos + Vector3.up * 1.8f, front.isTourist ? $"🚌💵 +{pay}G" : $"💵 +{pay}G", new Color(1f, 0.90f, 0.35f));
                    front.motion?.TriggerHappyCheer();
                    MaybeDropShopTrash(front.pos, front);
                    front.state = "leaving";
                    front.queueSlotIdx = -1;
                    front.targetPos = (bindings != null && bindings.shopSouthDoorExit != null) ? bindings.shopSouthDoorExit.position : new Vector3(-3.6f, 0.04f, -28.6f);
                    NormalizeQueueSlots();
                }
            }
            else if (front == null) CashierTimer = 0f;

            Vector3 shopExit = (bindings != null && bindings.shopSouthDoorExit != null) ? bindings.shopSouthDoorExit.position : new Vector3(-3.6f, 0.04f, -28.55f);
            float southAisleZ = ShopSouthAisleZ;

            // 全场景 2D 网格 A* 顾客寻路（自动绕开街道花台/长椅、走南门、沿店内货架净空过道行进）
            float MoveShopCustomer(CustomerRuntime cust, ref float custYaw, Vector3 goal, float spd)
            {
                return FollowNavPath(ref cust.pos, ref custYaw, goal, spd, dt,
                    cust.navPath, ref cust.navIdx, ref cust.navGoal, ref cust.navGridVersion, ref cust.navRepathTimer);
            }

            for (int i = Customers.Count - 1; i >= 0; i--)
            {
                var c = Customers[i];
                float yaw = c.visual != null ? c.visual.eulerAngles.y : 0f;
                if (c.state == "browsing")
                {
                    float dBrowse = MoveShopCustomer(c, ref yaw, c.targetPos, 1.1f);
                    if (dBrowse < 0.35f)
                        yaw = Mathf.MoveTowardsAngle(yaw, 0f, 320f * dt); // 站在货架前朝北看货
                    bool insideShop = c.pos.z >= southAisleZ - 0.2f;
                    // V9.1 去惩罚化：移除因垃圾导致顾客厌恶离店的惩罚
                    if (!c.checkedEnv && insideShop) c.checkedEnv = true;
                    // Only count down browseTimer AFTER customer actually enters the shop!
                    if (insideShop)
                    {
                        c.browseTimer -= dt;
                        if (c.browseTimer <= 0f) c.state = "seeking";
                    }
                }
                else if (c.state == "seeking" || c.state == "waiting")
                {
                    ShelfRuntime sh = null;
                    foreach (var s in Shelves) if (s.unlocked && s.items.Contains(c.wantProd)) { sh = s; break; }
                    if (sh == null) foreach (var s in Shelves) if (s.unlocked) { sh = s; break; }
                    if (sh != null)
                    {
                        Vector3 browseSpot = EnsureShelfBrowseSpot(c, sh);
                        float dSpot = MoveShopCustomer(c, ref yaw, browseSpot, 1.15f);
                        if (dSpot < 0.55f)
                        {
                            yaw = Mathf.MoveTowardsAngle(yaw, 0f, 320f * dt); // 站在货架前横排挑货
                            if (c.pickItemCd > 0f) c.pickItemCd -= dt;
                            if (c.gotQty + c.inFlightQty < c.wantQty && c.pickItemCd <= 0f)
                            {
                                int idx = sh.items.IndexOf(c.wantProd);
                                if (idx >= 0)
                                {
                                    sh.items.RemoveAt(idx);
                                    int targetSlot = c.gotQty + c.inFlightQty;
                                    c.inFlightQty++;
                                    c.pickItemCd = 0.09f;
                                    Vector3 fromPos = sh.pos + new Vector3(UnityEngine.Random.Range(-0.55f, 0.55f), 0.72f, UnityEngine.Random.Range(-0.18f, 0.18f));
                                    Vector3 toPos = GetCustomerCarrySlotWorldPos(c, targetSlot);
                                    var custRef = c;
                                    SpawnFlyingDrop(fromPos, toPos, c.wantProd,
                                        onArrive: () =>
                                        {
                                            if (custRef == null) return;
                                            custRef.inFlightQty = Mathf.Max(0, custRef.inFlightQty - 1);
                                            custRef.gotQty++;
                                            if (custRef.visual != null) SyncCustomerCarryVisual(custRef);
                                        },
                                        exactEnd: true,
                                        liveEndGetter: () => GetCustomerCarrySlotWorldPos(custRef, targetSlot));
                                }
                            }

                            bool hasMoreOnShelf = sh.items.Contains(c.wantProd);
                            if (c.gotQty >= c.wantQty)
                            {
                                AssignQueueSlotAndGoToCashier(c);
                            }
                            else if (!hasMoreOnShelf && c.inFlightQty == 0)
                            {
                                // 没货时先在货架前等待约 5s；超时后优先换去有货的货架重试一次，仍无货则礼貌离店（避免一堆人卡在柜台/货架不动）
                                if (c.state != "waiting")
                                {
                                    c.state = "waiting";
                                    c.waitTimer = Mathf.Min(c.waitTimer > 0f ? c.waitTimer : 5.0f, 5.0f);
                                }
                                c.waitTimer -= dt;
                                if (c.waitTimer <= 0f)
                                {
                                    if (c.gotQty > 0) AssignQueueSlotAndGoToCashier(c);
                                    else
                                    {
                                        bool switched = false;
                                        if (!c.queueWaitRetried)
                                        {
                                            for (int si = 0; si < Shelves.Count && !switched; si++)
                                            {
                                                if (Shelves[si].unlocked && Shelves[si].items.Count > 0)
                                                {
                                                    c.wantProd = Shelves[si].items[0];
                                                    c.browseShelfId = -1;
                                                    c.browseSlotIdx = -1;
                                                    c.queueWaitRetried = true;
                                                    c.state = "seeking";
                                                    c.waitTimer = 4.5f;
                                                    switched = true;
                                                }
                                            }
                                        }
                                        if (!switched)
                                        {
                                            c.state = "leaving";
                                            c.leaveStage = 0;
                                            c.browseShelfId = -1;
                                            c.browseSlotIdx = -1;
                                        }
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        // 无可用货架时短暂等待后礼貌离店，防止卡死
                        if (c.state != "waiting") { c.state = "waiting"; c.waitTimer = 3.0f; }
                        c.waitTimer -= dt;
                        if (c.waitTimer <= 0f)
                        {
                            c.state = "leaving";
                            c.leaveStage = 0;
                            c.browseShelfId = -1;
                            c.browseSlotIdx = -1;
                        }
                    }
                }
                else if (c.state == "toCashier")
                {
                    if (c.queueSlotIdx < 0)
                    {
                        AssignQueueSlotAndGoToCashier(c);
                        if (c.state != "toCashier") continue;
                    }
                    if (MoveCustomerAlongQueue(c, ref yaw, c.queueSlotIdx, 1.15f, dt) < 0.16f)
                        c.state = "checkout";
                }
                else if (c.state == "checkout")
                {
                    if (c.queueSlotIdx < 0)
                    {
                        AssignQueueSlotAndGoToCashier(c);
                        if (c.state != "toCashier" && c.state != "checkout") continue;
                    }
                    MoveCustomerAlongQueue(c, ref yaw, c.queueSlotIdx, 1.0f, dt);
                }
                else if (c.state == "leaving")
                {
                    c.queueSlotIdx = -1;
                    // 两段式离店：0 = 走出南门踏上人行道，1 = 沿着街边人行道一直走离画面（不再出门瞬间消失！）
                    if (c.leaveStage == 0)
                    {
                        Vector3 sidewalkDoor = new Vector3(shopExit.x, 0.04f, SidewalkClearZ);
                        if (MoveShopCustomer(c, ref yaw, sidewalkDoor, 1.25f) < 0.45f)
                        {
                            c.leaveStage = 1;
                            bool goLeft = UnityEngine.Random.value < 0.5f;
                            c.streetExitPos = new Vector3(goLeft ? -19.5f : 19.5f, 0.04f, SidewalkClearZ);
                        }
                    }
                    else
                    {
                        MoveEntity(ref c.pos, ref yaw, c.streetExitPos, 1.1f, dt, avoidObstacles: false);
                        ResolveNpcStaticObstacles(ref c.pos, 0.26f);
                        if (FlatDist(c.pos, c.streetExitPos) < 0.6f || Mathf.Abs(c.pos.x) > 19.0f)
                        {
                            if (c.visual != null) Destroy(c.visual.gameObject);
                            Customers.RemoveAt(i);
                            continue;
                        }
                    }
                }

                if (c.visual != null) { c.visual.position = c.pos; c.visual.rotation = Quaternion.Euler(0f, yaw, 0f); }
                c.motion?.SetCarry((c.gotQty > 0 || c.inFlightQty > 0) && !c.angry);
                SyncCustomerCarryVisual(c);
            }
            ApplyShopCustomerSoftSeparation(dt, southAisleZ - 0.1f);
        }

        private void AssignQueueSlotAndGoToCashier(CustomerRuntime c)
        {
            NormalizeQueueSlots();
            if (c.queueSlotIdx < 0)
            {
                int qCap = GetMaxCheckoutQueueLen();
                int qCount = GetActiveQueueCount();
                if (qCount >= qCap)
                {
                    // V9.1 去惩罚化：队列满时耐心等待空位，绝不生气离店！
                    c.state = "waiting";
                    c.waitTimer = 2.0f;
                    return;
                }
                c.queueWaitRetried = false;
                c.queueSlotIdx = qCount;
            }
            c.browseShelfId = -1;
            c.browseSlotIdx = -1;
            c.state = "toCashier";
        }

        private Vector3 ClampToShopFloor(Vector3 pos)
        {
            if (bindings != null && bindings.shopInteriorZone != null)
            {
                Bounds b = bindings.shopInteriorZone.bounds;
                return new Vector3(
                    Mathf.Clamp(pos.x, b.min.x + 1.4f, b.max.x - 1.4f),
                    0.04f,
                    Mathf.Clamp(pos.z, b.min.z + 1.1f, b.max.z - 1.1f));
            }
            return new Vector3(
                Mathf.Clamp(pos.x, -13.5f, 6.3f),
                0.04f,
                Mathf.Clamp(pos.z, -26.3f, -20.5f));
        }

        private void MaybeDropShopTrash(Vector3 pos, CustomerRuntime cust = null)
        {
            if (QuestIdx < 3 && !FreeExploreUnlocked) return;
            if (cust != null && cust.droppedTrash) return;
            if (cust != null) cust.droppedTrash = true;
            var env = SSOT.shop_and_events.shop_environment;
            if (ShopTrash.Count >= env.max_trash_on_floor) return;
            if (UnityEngine.Random.value < env.litter_chance_on_buy)
            {
                Vector3 tp = ClampToShopFloor(pos + new Vector3(UnityEngine.Random.Range(-0.7f, 0.7f), 0f, UnityEngine.Random.Range(-0.5f, 0.5f)));
                SpawnShopTrash(tp);
            }
        }

        private void SpawnShopTrash(Vector3 pos)
        {
            pos = ClampToShopFloor(pos);
            Transform vis = (bindings != null && bindings.prefabTrash != null)
                ? SpawnSimpleVisual("ShopTrash", bindings.prefabTrash, new Vector3(pos.x, 0.04f, pos.z), 0.44f, UnityEngine.Random.Range(0f, 360f), new Color(0.95f, 0.52f, 0.36f))
                : SpawnPrimitiveToken("ShopTrash", PrimitiveType.Cylinder, pos + Vector3.up * 0.12f, new Vector3(0.28f, 0.14f, 0.28f), new Color(0.95f, 0.52f, 0.36f));
            ShopTrash.Add(new WorldToken { pos = pos, visual = vis });
        }

        private Transform _cashPileAnchor;
        private bool _cashPileAnchorResolved;
        private Transform _cashierCounterAnchor;
        private bool _cashierCounterResolved;
        private GameObject _ropeRow2Obj;
        private bool _ropeRow2Resolved;
        private Transform[] _floorPadVisuals;
        private Transform[] _floorPadLabels;
        private float[] _floorPadScales;
        private bool _floorPadsResolved;
        private Material _ringFallbackMat;

        private Vector3 GetCashPileBasePos()
        {
            if (!_cashPileAnchorResolved)
            {
                _cashPileAnchorResolved = true;
                var go = GameObject.Find("CashierBonusCashPile");
                if (go != null) _cashPileAnchor = go.transform;
            }
            return _cashPileAnchor != null ? _cashPileAnchor.position : new Vector3(2.52f, 0.04f, -21.40f);
        }

        private Vector3 GetCashierCounterPos()
        {
            if (!_cashierCounterResolved)
            {
                _cashierCounterResolved = true;
                var go = GameObject.Find("CashierCounter");
                if (go != null) _cashierCounterAnchor = go.transform;
            }
            return _cashierCounterAnchor != null ? _cashierCounterAnchor.position : new Vector3(4.40f, 0.04f, -21.20f);
        }

        private void EnsureRopeRow2Hidden()
        {
            if (!_ropeRow2Resolved)
            {
                _ropeRow2Resolved = true;
                var go = GameObject.Find("CashierRedRopeQueue_Row2");
                if (go != null) _ropeRow2Obj = go;
            }
            // 默认单排 L 型排队，隐藏重叠的第二排红绳避免穿模
            if (_ropeRow2Obj != null && _ropeRow2Obj.activeSelf)
                _ropeRow2Obj.SetActive(false);
        }

        private void EnsureFloorPadVisualsCached()
        {
            if (_floorPadsResolved) return;
            _floorPadsResolved = true;
            _floorPadVisuals = new Transform[15];
            _floorPadLabels = new Transform[15];
            _floorPadScales = new float[15];
            var visRoot = GameObject.Find("06b_Beveled_Floor_Pads_PlanD");
            for (int i = 0; i < 15; i++)
            {
                _floorPadScales[i] = 1f;
                var fp = visRoot != null ? visRoot.transform.Find($"FloorPad_{i + 1}") : null;
                _floorPadVisuals[i] = fp;
                if (fp != null)
                {
                    _floorPadScales[i] = Mathf.Max(0.5f, fp.localScale.x);
                    if (_ringFallbackMat == null)
                    {
                        var mr = fp.GetComponentInChildren<MeshRenderer>(true);
                        if (mr != null && mr.sharedMaterial != null) _ringFallbackMat = mr.sharedMaterial;
                    }
                    // 若场景逻辑锚点与可见圆环偏移明显（如 P09 拖拉机车库 0.85m 偏差），自动以可见圆环为准对齐！
                    if (i == 8 && bindings != null && bindings.interactionPads != null && bindings.interactionPads.Length > i && bindings.interactionPads[i] != null)
                    {
                        if (FlatDist(bindings.interactionPads[i].position, fp.position) > 0.15f)
                            bindings.interactionPads[i].position = new Vector3(fp.position.x, bindings.interactionPads[i].position.y, fp.position.z);
                    }
                }
                var lblGo = GameObject.Find($"PadLabel_FloorPad_{i + 1}");
                if (lblGo != null)
                {
                    _floorPadLabels[i] = lblGo.transform;
                    if (fp != null)
                        _floorPadLabels[i].position = new Vector3(fp.position.x, 0.085f, fp.position.z);
                    lblGo.SetActive(false); // 去掉交互圈上的数字，保留干净白环 + 绿色进度条
                }
            }
        }

        private int FindNearestFloorPadIndex(Vector3 worldPos)
        {
            EnsureFloorPadVisualsCached();
            int best = -1;
            float bestD = 1.05f;
            if (_floorPadVisuals == null) return -1;
            for (int i = 0; i < _floorPadVisuals.Length; i++)
            {
                var fp = _floorPadVisuals[i];
                if (fp == null || !fp.gameObject.activeSelf) continue;
                float d = FlatDist(fp.position, worldPos);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        private void SyncFloorPadVisualsToActive(int ch)
        {
            EnsureFloorPadVisualsCached();
            if (_floorPadVisuals == null) return;
            for (int i = 0; i < _floorPadVisuals.Length; i++)
            {
                var fp = _floorPadVisuals[i];
                if (fp == null) continue;
                bool show = false;
                if (i == 14)
                {
                    // P15 批发车位：货车停靠（ready）或达到 4 章/自由模式时显示
                    show = TruckState == "ready" || ch >= 4 || FreeExploreUnlocked;
                }
                else
                {
                    Vector3 fpp = fp.position;
                    for (int a = 0; a < _activePadsCache.Count; a++)
                    {
                        if (FlatDist(_activePadsCache[a].worldPos, fpp) <= 0.9f)
                        {
                            show = true;
                            break;
                        }
                    }
                }
                if (fp.gameObject.activeSelf != show) fp.gameObject.SetActive(show);
                if (_floorPadLabels != null && i < _floorPadLabels.Length && _floorPadLabels[i] != null)
                {
                    // 隐藏交互圈上的数字，避免遮挡白色边框与绿色进度条
                    if (_floorPadLabels[i].gameObject.activeSelf) _floorPadLabels[i].gameObject.SetActive(false);
                }
            }
        }

        private Vector3 GetShelfSlotWorldPos(int shelfIdx, int slotIdx, Vector3 fallback)
        {
            if (_shelfItemSlots != null && shelfIdx >= 0 && shelfIdx < _shelfItemSlots.Length)
            {
                var slots = _shelfItemSlots[shelfIdx];
                if (slots != null && slots.Length > 0)
                {
                    int clamped = Mathf.Clamp(slotIdx, 0, slots.Length - 1);
                    if (slots[clamped] != null) return slots[clamped].position;
                }
            }
            return fallback;
        }

        /// <summary>员工抱草/搬货时的真实手持 3D 模型（草料显示层叠鲜绿草捆，商品显示真实成品模型，空手立即隐藏）。</summary>
        private void SyncHelperCarryVisual(HelperUnitRuntime u)
        {
            if (u == null || u.visual == null) return;
            bool hasGrass = u.carryingGrass && u.carryAmt > 0;
            bool hasProd = !hasGrass && u.carryingProd && u.carryAmt > 0;
            if (!hasGrass && !hasProd)
            {
                if (u.carryVisual != null && u.carryVisual.gameObject.activeSelf)
                    u.carryVisual.gameObject.SetActive(false);
                u.carryVisualCount = 0;
                return;
            }

            if (u.carryVisual == null)
            {
                var root = new GameObject("HelperCarryRoot");
                root.transform.SetParent(u.visual, false);
                root.transform.localPosition = new Vector3(0f, 0.56f, 0.34f); // 精准落在员工双手抱物前方
                u.carryVisual = root.transform;
            }
            if (!u.carryVisual.gameObject.activeSelf) u.carryVisual.gameObject.SetActive(true);
            float parentS = Mathf.Max(0.5f, u.visual.localScale.x);
            u.carryVisual.localScale = Vector3.one * (1f / parentS);

            int wantCount = hasGrass ? Mathf.Clamp(Mathf.CeilToInt(u.carryAmt / 2f), 2, 12) : 1;
            if (u.carryVisualIsGrass == hasGrass && u.carryVisualCount == wantCount && (hasGrass || u.carryVisualProd == u.carryProd))
                return;

            u.carryVisualIsGrass = hasGrass;
            u.carryVisualCount = wantCount;
            u.carryVisualProd = u.carryProd;

            // 清空旧子模型（仅在数量/品类变化时触发，零每帧开销）
            for (int i = u.carryVisual.childCount - 1; i >= 0; i--)
                Destroy(u.carryVisual.GetChild(i).gameObject);

            CachePrimitiveMeshes();
            if (hasGrass)
            {
                // 2x2 整齐码放的鲜绿草捆堆（与玩家手抱草捆同色系，清晰醒目）
                Color grassCol = new Color(0.42f, 0.80f, 0.28f);
                Material grassMat = GetOrCreateTokenMat(grassCol);
                for (int k = 0; k < wantCount; k++)
                {
                    int layer = k / 4;
                    int slot = k % 4;
                    var brick = new GameObject("GrassBale_" + k);
                    brick.transform.SetParent(u.carryVisual, false);
                    float ox = (slot % 2 == 0) ? -0.11f : 0.11f;
                    float oz = (slot / 2 == 0) ? -0.07f : 0.07f;
                    brick.transform.localPosition = new Vector3(ox, layer * 0.11f, oz);
                    brick.transform.localScale = new Vector3(0.20f, 0.10f, 0.13f);
                    brick.AddComponent<MeshFilter>().sharedMesh = _primCubeMesh;
                    var mr = brick.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = grassMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
            }
            else
            {
                var item = new GameObject("CarryProdItem");
                item.transform.SetParent(u.carryVisual, false);
                item.transform.localPosition = Vector3.zero;
                item.AddComponent<MeshFilter>().sharedMesh = _primCubeMesh;
                var mr = item.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                ConfigureProductTokenVisual(item.transform, u.carryProd);
                item.transform.localScale = item.transform.localScale * 0.92f;
            }
        }

        private static float GetCustomerCarryStepY(ProductType prod)
        {
            switch (prod)
            {
                case ProductType.Egg: return 0.21f;
                case ProductType.Milk: return 0.25f;
                case ProductType.Wool: return 0.22f;
                case ProductType.Cake: return 0.17f;
                case ProductType.Sweater: return 0.16f;
                case ProductType.Cheese: return 0.16f;
                default: return 0.21f;
            }
        }

        private Vector3 GetCustomerCarrySlotWorldPos(CustomerRuntime c, int idx)
        {
            if (c == null) return Vector3.zero;
            float stepY = GetCustomerCarryStepY(c.wantProd);
            if (c.visual != null)
            {
                if (c.carryVisual != null)
                    return c.carryVisual.TransformPoint(new Vector3(0f, idx * stepY, 0f));
                float parentS = Mathf.Max(0.5f, c.visual.localScale.x);
                Vector3 localSlot = new Vector3(0f, 0.56f + (idx * stepY) / parentS, 0.36f);
                return c.visual.TransformPoint(localSlot);
            }
            return c.pos + Vector3.up * (0.56f + idx * stepY);
        }

        private void SyncCustomerCarryVisual(CustomerRuntime c)
        {
            if (c == null || c.visual == null) return;
            bool shouldShow = c.gotQty > 0 && !c.angry;
            if (!shouldShow)
            {
                if (c.carryVisual != null && c.carryVisual.gameObject.activeSelf)
                    c.carryVisual.gameObject.SetActive(false);
                c.carryVisualCount = 0;
                return;
            }
            if (c.carryVisual == null)
            {
                var root = new GameObject("CustCarryRoot");
                root.transform.SetParent(c.visual, false);
                root.transform.localPosition = new Vector3(0f, 0.56f, 0.36f); // 捧在顾客双手前方
                c.carryVisual = root.transform;
            }
            if (!c.carryVisual.gameObject.activeSelf) c.carryVisual.gameObject.SetActive(true);
            float parentS = Mathf.Max(0.5f, c.visual.localScale.x);
            c.carryVisual.localScale = Vector3.one * (1f / parentS);

            if (c.carryVisualCount == c.gotQty && c.carryVisualProd == c.wantProd && c.carryVisual.childCount == c.gotQty)
                return;

            c.carryVisualCount = c.gotQty;
            c.carryVisualProd = c.wantProd;

            for (int i = c.carryVisual.childCount - 1; i >= 0; i--)
                Destroy(c.carryVisual.GetChild(i).gameObject);

            float stepY = GetCustomerCarryStepY(c.wantProd);
            GameObject pf = GetProductPrefab(c.wantProd);
            CachePrimitiveMeshes();
            for (int i = 0; i < c.gotQty; i++)
            {
                Transform item;
                if (pf != null)
                {
                    item = SpawnSimpleVisual($"CustCarryItem_{i}", pf, Vector3.zero, 0.30f, 0f, ProductMeta.Colors[(int)c.wantProd]);
                    item.SetParent(c.carryVisual, false);
                    var sh = item.Find("BlobShadow");
                    if (sh != null) sh.gameObject.SetActive(false);
                    item.localPosition = new Vector3(0f, i * stepY, 0f);
                    item.localRotation = Quaternion.Euler(0f, (i % 2 == 0 ? 4f : -4f), 0f) * pf.transform.localRotation;
                }
                else
                {
                    var go = new GameObject($"CustCarryItem_{i}");
                    go.transform.SetParent(c.carryVisual, false);
                    go.AddComponent<MeshFilter>().sharedMesh = _primCubeMesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    item = go.transform;
                    ConfigureProductTokenVisual(item, c.wantProd);
                    item.localScale = item.localScale * 0.92f;
                    item.localPosition = new Vector3(0f, i * stepY, 0f);
                    item.localRotation = Quaternion.Euler(0f, (i % 2 == 0 ? 4f : -4f), 0f) * item.localRotation;
                }
            }
        }

        private void EnsureCashPileStaticHidden()
        {
            if (!_cashPileAnchorResolved) GetCashPileBasePos();
            if (_cashPileAnchor == null) return;
            for (int i = 0; i < _cashPileAnchor.childCount; i++)
            {
                var ch = _cashPileAnchor.GetChild(i);
                if (ch.gameObject.activeSelf) ch.gameObject.SetActive(false);
            }
        }

        private void DropCashToStack(int amount, Vector3? throwFrom = null)
        {
            EnsureCashPileStaticHidden();
            Vector3 pileBase = GetCashPileBasePos();
            int idx = Mathf.Min(CashStacks.Count, 11);
            Vector3 p = pileBase + new Vector3(((idx % 3) - 1) * 0.38f, (idx / 6) * 0.14f, (((idx / 3) % 2) - 0.5f) * 0.30f);

            System.Action commitBill = () =>
            {
                if (CashStacks.Count >= 12)
                {
                    CashStacks[CashStacks.Count - 1].amount += amount;
                    return;
                }
                int slotIdx = CashStacks.Count;
                Vector3 slotPos = pileBase + new Vector3(((slotIdx % 3) - 1) * 0.42f, (slotIdx / 6) * 0.16f, (((slotIdx / 3) % 2) - 0.5f) * 0.30f);
                Transform vis = (bindings != null && bindings.prefabCashBundle != null)
                    ? SpawnSimpleVisual("CashBill", bindings.prefabCashBundle, slotPos, 0.44f, UnityEngine.Random.Range(-10f, 10f), new Color(0.26f, 0.72f, 0.30f))
                    : SpawnPrimitiveToken("CashBill", PrimitiveType.Cube, slotPos + Vector3.up * 0.10f, new Vector3(0.42f, 0.14f, 0.28f), new Color(0.26f, 0.72f, 0.30f));
                CashStacks.Add(new WorldToken { pos = slotPos, amount = amount, visual = vis });
                BounceVisual(vis);
            };

            if (throwFrom.HasValue)
            {
                Transform flyBill = (bindings != null && bindings.prefabCashBundle != null)
                    ? SpawnSimpleVisual("FlyingCashBill", bindings.prefabCashBundle, throwFrom.Value, 0.38f, 0f, new Color(0.26f, 0.78f, 0.32f))
                    : SpawnPrimitiveToken("FlyingCashBill", PrimitiveType.Cube, throwFrom.Value, new Vector3(0.36f, 0.08f, 0.22f), new Color(0.26f, 0.78f, 0.32f));
                FlyingDrops.Add(new FlyingDropRuntime
                {
                    startPos = throwFrom.Value,
                    endPos = p + Vector3.up * 0.14f,
                    t = 0f, dur = 0.52f, visual = flyBill, onArrive = commitBill
                });
            }
            else
            {
                commitBill();
            }
        }

        private void DamageRaccoon(RaccoonRuntime th, Vector3 attackerPos)
        {
            th.hp--;
            Vector3 push = (th.pos - attackerPos); push.y = 0f;
            if (push.sqrMagnitude > 0.001f)
            {
                th.pos += push.normalized * 0.85f;
                ResolveNpcStaticObstacles(ref th.pos, 0.28f);
            }
            // V9.1 移动宝箱浣熊：每次驱赶都会爆出绿钞，彻底赶跑爆出大额绿钞 + 蓝钻！
            float dewBonusMult = TalentManager.Instance.GetMultiplier(TalentType.NightDewBlessing);
            int hitGold = Mathf.RoundToInt(18 * Mathf.Max(1, RanchStar) * dewBonusMult);
            Gold += hitGold;
            RecordSale(null, 0, hitGold);
            OnCashPickedUp?.Invoke(th.pos + Vector3.up * 0.4f, hitGold);
            RanchVfxController.Instance.PlayCashPop(th.pos, 6);
            AddPopup(th.pos + Vector3.up * 1.4f, $"🦝💵 +{hitGold}G!", new Color(1f, 0.90f, 0.35f));

            if (th.hp <= 0 && th.state != "defeated")
            {
                th.state = "defeated";
                int bonusGold = Mathf.RoundToInt(55 * Mathf.Max(1, RanchStar) * dewBonusMult);
                int bonusGems = RanchStar >= 4 ? 2 : 1;
                Gold += bonusGold;
                RecordSale(null, 0, bonusGold);
                Diamonds += bonusGems;
                DailyDiamonds += bonusGems;
                OnCashPickedUp?.Invoke(th.pos + Vector3.up * 0.5f, bonusGold);
                RanchVfxController.Instance.PlayDiamondBurst(th.pos, 10);
                AddPopup(th.pos + Vector3.up * 1.7f, $"🦝🎁 +{bonusGold}G +{bonusGems}💎!", new Color(0.55f, 0.94f, 1f));
                ShowToast($"🦝✨ 赶跑宝藏浣熊！爆出 +{bonusGold}G +{bonusGems}💎！");
                SaveAutoNow();
            }
            OnUiDirty?.Invoke();
        }

        private void SpawnDroppedLoot(Vector3 pos, ProductType prod)
        {
            Transform vis = SpawnProductVisual("DroppedLoot", prod, pos + Vector3.up * 0.18f, 0.34f);
            DroppedLoot.Add(new WorldToken { pos = pos, prod = prod, visual = vis });
        }

        private void UpdateRaccoonsAndShopMaintenance(float dt)
        {
            if (_attackCd > 0f) _attackCd = Mathf.Max(0f, _attackCd - dt);
            Vector3 shopDoor = bindings != null && bindings.shopSouthDoorExit != null
                ? new Vector3(bindings.shopSouthDoorExit.position.x, 0.04f, SidewalkClearZ)
                : new Vector3(-3.60f, 0.04f, SidewalkClearZ);

            for (int i = Raccoons.Count - 1; i >= 0; i--)
            {
                var th = Raccoons[i];
                if (th.stealCd > 0f) th.stealCd = Mathf.Max(0f, th.stealCd - dt);
                if (th.state != "defeated" && FlatDist(PlayerPos, th.pos) <= 1.55f && _attackCd <= 0f)
                {
                    _attackCd = 0.35f;
                    DamageRaccoon(th, PlayerPos);
                }
                float yaw = th.visual != null ? th.visual.eulerAngles.y : 0f;
                if (th.state == "defeated" || th.state == "escaping")
                {
                    float escSpd = th.state == "defeated" ? 4.4f : 3.3f;
                    if (th.exitStage == 0)
                    {
                        if (FollowNavPath(ref th.pos, ref yaw, shopDoor, escSpd, dt,
                            th.navPath, ref th.navIdx, ref th.navGoal, ref th.navGridVersion, ref th.navRepathTimer) < 0.55f)
                        {
                            th.exitStage = 1;
                            th.streetExitPos = new Vector3(th.pos.x < shopDoor.x ? -20.0f : 20.0f, 0.04f, SidewalkClearZ);
                        }
                    }
                    else
                    {
                        MoveEntity(ref th.pos, ref yaw, th.streetExitPos, escSpd, dt, avoidObstacles: false);
                        ResolveNpcStaticObstacles(ref th.pos, 0.28f);
                        if (FlatDist(th.pos, th.streetExitPos) < 0.6f || Mathf.Abs(th.pos.x) > 19.5f)
                        {
                            // V9.1 浣熊不偷货不扣钱，自然溜走零惩罚
                            if (th.visual != null) Destroy(th.visual.gameObject);
                            Raccoons.RemoveAt(i);
                            continue;
                        }
                    }
                }
                else
                {
                    // V9.1 移动宝箱浣熊在店内货架间俏皮溜达（绝不偷拿货架商品），供玩家主动追赶爆奖
                    th.stealCd -= dt;
                    if (th.stealCd <= 0f)
                    {
                        th.state = "escaping";
                        th.exitStage = 0;
                    }
                    else
                    {
                        ShelfRuntime targetSh = null;
                        for (int si = 0; si < Shelves.Count; si++) if (Shelves[si].unlocked && Shelves[si].id == th.targetShelfId) { targetSh = Shelves[si]; break; }
                        if (targetSh == null)
                        {
                            for (int si = 0; si < Shelves.Count; si++) if (Shelves[si].unlocked && Shelves[si].id != th.lastShelfId) { targetSh = Shelves[si]; th.targetShelfId = Shelves[si].id; break; }
                        }
                        if (targetSh == null && Shelves.Count > 0) { targetSh = Shelves[0]; th.targetShelfId = 0; }
                        if (targetSh != null)
                        {
                            Vector3 goal = targetSh.pos + new Vector3(0f, 0f, -1.05f);
                            if (FollowNavPath(ref th.pos, ref yaw, goal, 2.2f, dt,
                                th.navPath, ref th.navIdx, ref th.navGoal, ref th.navGridVersion, ref th.navRepathTimer) < 0.65f)
                            {
                                th.lastShelfId = targetSh.id;
                                th.targetShelfId = -1;
                            }
                        }
                    }
                }
                if (th.visual != null)
                {
                    th.visual.position = th.pos;
                    th.visual.rotation = Quaternion.Euler(0f, yaw, 0f);
                    if (th.anim == null) th.anim = th.visual.GetComponentInChildren<Animator>(true);
                    if (th.anim != null && th.anim.runtimeAnimatorController != null)
                    {
                        if (!th.animParamsCached)
                        {
                            th.animParamsCached = true;
                            var rps = th.anim.parameters;
                            for (int pIdx = 0; pIdx < rps.Length; pIdx++)
                            {
                                int h = rps[pIdx].nameHash;
                                if (h == RacSpeedHash) th.hasAnimSpeed = true;
                                else if (h == RacIsStealingHash) th.hasAnimIsStealing = true;
                                else if (h == RacIsFleeingHash) th.hasAnimIsFleeing = true;
                            }
                        }
                        bool fleeing = th.state == "escaping" || th.state == "defeated";
                        if (th.hasAnimSpeed) th.anim.SetFloat(RacSpeedHash, fleeing ? 4.0f : 2.2f);
                        if (th.hasAnimIsStealing) th.anim.SetBool(RacIsStealingHash, th.stolen.Count > 0 && !fleeing);
                        if (th.hasAnimIsFleeing) th.anim.SetBool(RacIsFleeingHash, fleeing);
                    }
                }
            }

            // Pick up dropped loot（跳到玩家身上，不写 +1 标记）
            for (int i = DroppedLoot.Count - 1; i >= 0; i--)
            {
                if (FlatDist(PlayerPos, DroppedLoot[i].pos) <= 1.25f && GetTotalBagCount() < GetMaxCargoBag())
                {
                    var dl = DroppedLoot[i]; DroppedLoot.RemoveAt(i);
                    if (dl.visual != null) Destroy(dl.visual.gameObject);
                    ProductType lp = dl.prod;
                    SpawnFlyingDrop(dl.pos + Vector3.up * 0.15f, GetLiveBasketLaunchPos(lp), lp, () => { PlayerBag[(int)lp]++; OnUiDirty?.Invoke(); }, exactEnd: true, liveEndGetter: () => GetLiveBasketLaunchPos(lp));
                }
            }

            // V9.1 清扫地面垃圾福利化：掉落小额绿钞奖励
            float sweepR = Mathf.Max(1.25f, RanchCoords.PxToMeters(SSOT.shop_and_events.shop_environment.player_sweep_radius_px));
            for (int i = ShopTrash.Count - 1; i >= 0; i--)
            {
                if (FlatDist(PlayerPos, ShopTrash[i].pos) <= sweepR)
                {
                    var tr = ShopTrash[i]; ShopTrash.RemoveAt(i);
                    if (tr.visual != null) Destroy(tr.visual.gameObject);
                    int bonus = 6 * Mathf.Max(1, RanchStar);
                    Gold += bonus;
                    RecordSale(null, 0, bonus);
                    OnCashPickedUp?.Invoke(tr.pos + Vector3.up * 0.25f, bonus);
                    RanchVfxController.Instance.PlayCashPop(tr.pos, 4);
                    AddPopup(tr.pos + Vector3.up * 1f, $"🧹✨ +{bonus}G", new Color(0.66f, 1f, 0.62f));
                    OnUiDirty?.Invoke();
                }
            }

            // 65px Cash Magnet Radius!
            float magR = RanchCoords.PxToMeters(SSOT.time_and_progression.cash_magnet_radius_px);
            for (int i = CashStacks.Count - 1; i >= 0; i--)
            {
                var cs = CashStacks[i];
                float d = FlatDist(PlayerPos, cs.pos);
                if (d <= magR)
                {
                    if (d > 0.5f)
                    {
                        Vector3 dir = (PlayerPos - cs.pos); dir.y = 0f;
                        cs.pos += dir.normalized * (10.5f * dt);
                        if (cs.visual != null) cs.visual.position = cs.pos + Vector3.up * 0.15f;
                    }
                    else
                    {
                        Gold += cs.amount;
                        OnCashPickedUp?.Invoke(cs.pos, cs.amount); // 绿色钱币图标飞向顶部绿钞栏！
                        RanchVfxController.Instance.PlayCashPop(cs.pos, 6);
                        OnUiDirty?.Invoke();
                        if (cs.visual != null) Destroy(cs.visual.gameObject);
                        CashStacks.RemoveAt(i);
                    }
                }
            }
        }

        // ---- Plan D Consolidated Ground Pads (1.1m x 1.1m, 0.38s anti-misclick delay) ----
        public void RefreshActivePads()
        {
            _activePadsCache.Clear();
            EnsureFloorPadVisualsCached();
            int ch = GetActiveChapter();
            var mp = SSOT.map_layout_portrait_9_16;

            // 1. Meadow Center (P08) — read strictly from scene anchor
            Vector3 meadowCenter = GetAnchorPos(bindings?.interactionPads, 7, new Vector3(-1.80f, 0.05f, -10.60f));
            if (GrassLv < SSOT.grass_system.tiers.Length)
            {
                var nq = SSOT.grass_system.tiers[GrassLv];
                _activePadsCache.Add(new ActivePadInfo
                {
                    id = "meadow_center_qual", worldPos = meadowCenter,
                    radiusMeters = 0.85f, icon = "🌿", label = $"草质Lv.{nq.lv}", sub = $"{nq.upgrade_cost}G", cost = nq.upgrade_cost,
                    color = new Color(0.35f, 0.68f, 0.24f),
                    onActivate = () => { GrassLv++; bindings?.grassSystem?.SyncState(PlotsUnlocked, GrassLv); SaveAutoNow(); ShowToast($"🌿 升至 {nq.name}！售价 ×{nq.price_mult}"); }
                });
            }

            // 1b. V9.1 严格渐进草场解锁踩点圈（草场 2/3/4：110G / 325G / 800G）
            if (SSOT.grass_system != null && SSOT.grass_system.plots != null)
            {
                for (int p = 1; p < PlotsUnlocked.Length && p < SSOT.grass_system.plots.Length; p++)
                {
                    if (PlotsUnlocked[p]) continue;
                    var plotCfg = SSOT.grass_system.plots[p];
                    Vector3 padPos = bindings?.grassSystem != null
                        ? bindings.grassSystem.GetPlotUnlockPadWorld(p)
                        : RanchCoords.PxToWorld(plotCfg.x + plotCfg.w * 0.5f, plotCfg.y + plotCfg.h * 0.5f, 0.05f);
                    int capturedP = p;
                    Vector3 capturedPos = padPos;
                    _activePadsCache.Add(new ActivePadInfo
                    {
                        id = "plot_" + p,
                        worldPos = padPos,
                        radiusMeters = 0.95f,
                        icon = "🌿",
                        label = $"解锁草场{p + 1}",
                        sub = $"{plotCfg.unlock_cost}G",
                        cost = plotCfg.unlock_cost,
                        color = new Color(0.32f, 0.74f, 0.28f),
                        onActivate = () =>
                        {
                            PlotsUnlocked[capturedP] = true;
                            bindings?.grassSystem?.SyncState(PlotsUnlocked, GrassLv);
                            RanchVfxController.Instance.PlayUpgradeBurst(capturedPos);
                            SaveAutoNow();
                            ShowToast($"🌿 草场 {capturedP + 1} 已解锁！首割可触发隐藏开荒惊喜！");
                        }
                    });
                }
            }

            // 2. Feeder Pickup Truck Loading & Speed/Frequency Upgrade Pad (P07)
            int feederCost = 140 * FeederSpeedLv;
            if (FeederSpeedLv < 5)
            {
                Vector3 feederPad = GetAnchorPos(bindings?.interactionPads, 6, new Vector3(-6.80f, 0.05f, -2.35f));
                _activePadsCache.Add(new ActivePadInfo
                {
                    id = "feeder_truck_upg", worldPos = feederPad,
                    radiusMeters = 0.85f, icon = "🚚", label = $"皮卡Lv.{FeederSpeedLv + 1}", sub = $"{feederCost}G", cost = feederCost,
                    color = new Color(0.86f, 0.34f, 0.24f),
                    onActivate = () => { FeederSpeedLv++; SaveAutoNow(); ShowToast($"🚚 拉草皮卡升至 Lv.{FeederSpeedLv}！移速与发车提速！"); }
                });
            }

            // 3. Tractor Garage Front Upgrade Pad (P09)
            _activePadsCache.Add(new ActivePadInfo
            {
                id = "bench", worldPos = GetAnchorPos(bindings?.interactionPads, 8, new Vector3(11.20f, 0.05f, -9.80f)),
                radiusMeters = 0.85f, icon = "🚜", label = "拖拉机车库", sub = $"T{GetMowerTier()} 改装", cost = 0,
                color = new Color(0.85f, 0.48f, 0.10f), onActivate = () => OpenModal(RanchModalType.Bench)
            });

            // 4. Red Barn Warehouse Pad (P10) — 员工招募已迁至底部 Btn_Staff 独立面板，地面圆环仅保留谷仓存取管理
            if (ch >= 2 || GetWarehouseTotal() > 0 || FreeExploreUnlocked)
            {
                _activePadsCache.Add(new ActivePadInfo
                {
                    id = "barn_wh_hr", worldPos = GetAnchorPos(bindings?.interactionPads, 9, new Vector3(8.20f, 0.05f, 2.60f)),
                    radiusMeters = 0.85f, icon = "🏚️", label = "牧场谷仓", sub = $"{GetWarehouseTotal()}/{WarehouseCap}", cost = 0,
                    color = new Color(0.68f, 0.38f, 0.16f),
                    onActivate = () => { DepositBagToWarehouse(); OpenModal(RanchModalType.Warehouse); }
                });
            }

            // 5. Three Pens: South Gate Manage Pads (x3) + East Trough Upgrade Pads (x3)
            var sheepPen = GetPen("sheep");
            for (int i = 0; i < Pens.Count; i++)
            {
                var pen = Pens[i];
                if (!pen.unlocked)
                {
                    if (pen.key == "sheep" && ch < 4 && !FreeExploreUnlocked) continue;
                    if (pen.key == "cow" && (ch < 5 || !sheepPen.unlocked) && !FreeExploreUnlocked) continue;
                    var capturedPen = pen;
                    _activePadsCache.Add(new ActivePadInfo
                    {
                        id = "unlock_" + pen.key, worldPos = pen.managePadPos, radiusMeters = 0.85f,
                        icon = pen.animalIcon, label = $"解锁{pen.name}", sub = $"{pen.cfg.unlock_cost}G", cost = pen.cfg.unlock_cost,
                        color = new Color(0.84f, 0.54f, 0.18f),
                        onActivate = () => { capturedPen.unlocked = true; capturedPen.troughGrass = 16f; ApplyPenExpansionState(capturedPen, false); SpawnAnimalsToCapacity(capturedPen); SyncSceneFacilityVisibility(); SaveAutoNow(); ShowToast($"{capturedPen.animalIcon} {capturedPen.name} 已开放！"); }
                    });
                }
                else
                {
                    string pk = pen.key;
                    _activePadsCache.Add(new ActivePadInfo
                    {
                        id = "pm_" + pk, worldPos = pen.managePadPos, radiusMeters = 0.85f,
                        icon = pen.animalIcon, label = $"{pen.name}管理", sub = "动物/食槽/牧工", cost = 0,
                        color = new Color(0.42f, 0.30f, 0.25f), onActivate = () => OpenModal(RanchModalType.Pen, pk)
                    });
                    // 食槽升级已合并进圈管理弹窗，不再在地面单独放 P04-P06 升级圈
                }
            }

            // 6. East Three Workshop Pads (Build / Upgrade / Feed — x3)
            for (int i = 0; i < Machines.Count; i++)
            {
                var m = Machines[i];
                var parentPen = GetPen(m.penKey);
                if (parentPen == null || !parentPen.unlocked) continue;
                int mReqCh = m.key == "bakery" ? 2 : (m.key == "loom" ? 4 : 5);
                if (!m.unlocked && ch < mReqCh && !FreeExploreUnlocked) continue;
                var capM = m;
                if (!m.unlocked)
                {
                    int cost = m.cfg.build_and_upgrade_costs[0];
                    _activePadsCache.Add(new ActivePadInfo
                    {
                        id = "unlock_m_" + m.key, worldPos = m.upgPadPos, radiusMeters = 0.85f,
                        icon = ProductMeta.Icons[(int)m.outProd], label = $"建{m.name}", sub = $"{cost}G", cost = cost,
                        color = new Color(0.78f, 0.48f, 0.16f),
                        onActivate = () => { capM.unlocked = true; SyncSceneFacilityVisibility(); SaveAutoNow(); ShowToast($"✨ {capM.name} 已建成！"); }
                    });
                }
                else if (m.level < 3)
                {
                    int cost = m.cfg.build_and_upgrade_costs[m.level];
                    _activePadsCache.Add(new ActivePadInfo
                    {
                        id = "upg_m_" + m.key, worldPos = m.upgPadPos, radiusMeters = 0.85f,
                        icon = "⬆️", label = $"{m.name}Lv.{m.level + 1}", sub = $"{cost}G", cost = cost,
                        color = new Color(0.49f, 0.34f, 0.76f),
                        onActivate = () => { capM.level++; SaveAutoNow(); ShowToast($"⬆️ {capM.name} 升至 Lv.{capM.level}！"); }
                    });
                }
            }

            // 7. In-Place Locked Shelf Unlock Frames (ZERO extra aisle pads!)
            for (int i = 0; i < Shelves.Count; i++)
            {
                var s = Shelves[i];
                int sReqCh = i == 1 ? 1 : (i == 2 ? 3 : (i == 3 ? 4 : 5));
                if (!s.unlocked && (ch >= sReqCh || FreeExploreUnlocked))
                {
                    var capS = s;
                    _activePadsCache.Add(new ActivePadInfo
                    {
                        id = "shelf_" + s.id, worldPos = s.pos, radiusMeters = 0.85f,
                        icon = "🪵", label = $"货架#{s.id + 1}", sub = $"{s.unlockCost}G", cost = s.unlockCost,
                        color = new Color(0.84f, 0.54f, 0.18f),
                        onActivate = () => { capS.unlocked = true; SyncSceneFacilityVisibility(); SaveAutoNow(); ShowToast($"🪵 货架 #{capS.id + 1} 已启用！"); }
                    });
                }
            }

            // 8. 收银员管理已迁至底部 Btn_Staff 入口，不再在地面生成额外员工圆环，仅保留 P14_CashierPad (收银台升级圆环)
            Vector3 p14Pos = GetAnchorPos(bindings?.interactionPads, 13, new Vector3(1.90f, 0.05f, -20.15f));

            // ⑥ 收银台升级交互点：严格绑定到 P14_CashierPad（FloorPad_14，钞票堆西北侧圆环）
            if (ch >= 3 || FreeExploreUnlocked)
            {
                var scLv = SSOT.shop_and_events.shop_capacity_levels;
                if (ShopCapLv < scLv.max_lv)
                {
                    _activePadsCache.Add(new ActivePadInfo
                    {
                        id = "cashier_upg_ring", worldPos = p14Pos, radiusMeters = 0.85f,
                        icon = "💵", label = "收银台升级", sub = $"队列Lv.{ShopCapLv + 1}", cost = scLv.upgrade_costs[Mathf.Min(ShopCapLv, scLv.upgrade_costs.Length - 1)],
                        color = Color.white, onActivate = () => { ShopCapLv++; SaveAutoNow(); ShowToast($"💵 收银队列升至 Lv.{ShopCapLv}！双排红绳通道开启！"); RefreshActivePads(); }
                    });
                }
            }

            SyncFloorPadVisualsToActive(ch);
        }

        private void AddHelperPad(string roleId, PointPx pt)
        {
            var grp = GetHelperGroup(roleId); if (grp == null) return;
            _activePadsCache.Add(new ActivePadInfo
            {
                id = "hm_" + roleId, worldPos = RanchCoords.PxToWorld(pt.cx, pt.cy, 0.05f), radiusMeters = 0.72f,
                icon = "👷", label = grp.cfg.name, sub = $"{grp.count}/{grp.cfg.max_count}人", cost = 0,
                color = new Color(0.18f, 0.44f, 0.72f), onActivate = () => OpenModal(RanchModalType.Helper, null, roleId)
            });
        }

        private bool ActivePadCantAfford;

        private void UpdatePadHoldInteraction(float dt)
        {
            if (AnyModalOpen()) { ActivePadHoldId = null; ActivePadHoldProgress = 0f; ActivePadCantAfford = false; return; }
            ActivePadInfo hit = null;
            Vector3 hitVisPos = Vector3.zero;
            for (int i = 0; i < _activePadsCache.Count; i++)
            {
                var p = _activePadsCache[i];
                if (_padCds.ContainsKey(p.id)) continue;
                int fpIdx = FindNearestFloorPadIndex(p.worldPos);
                Vector3 center = (fpIdx >= 0 && _floorPadVisuals[fpIdx] != null) ? _floorPadVisuals[fpIdx].position : p.worldPos;
                float ringRadius = fpIdx >= 0 ? (0.775f * _floorPadScales[fpIdx] + 0.16f) : (p.radiusMeters + 0.12f);
                if (FlatDist(PlayerPos, center) <= Mathf.Max(p.radiusMeters, ringRadius))
                {
                    hit = p;
                    hitVisPos = center;
                    break;
                }
            }
            if (hit == null) { ActivePadHoldId = null; ActivePadHoldProgress = 0f; ActivePadCantAfford = false; return; }
            ActivePadHoldId = hit.id;
            ActivePadHoldPos = hitVisPos;
            if (hit.cost > 0 && Gold < hit.cost)
            {
                ActivePadCantAfford = true;
                ActivePadHoldProgress = 0f;
                return;
            }
            ActivePadCantAfford = false;
            // 所有交互点统一要求：完全停止状态停留 1.5s 才触发，移动或离开立刻清零
            if (!IsPlayerStopped)
            {
                ActivePadHoldProgress = 0f;
                return;
            }
            ActivePadHoldProgress += dt / InteractionConfirmHoldSec;
            if (ActivePadHoldProgress >= 1f)
            {
                ActivePadHoldId = null; ActivePadHoldProgress = 0f; ActivePadCantAfford = false;
                if (hit.cost > 0) RanchVfxController.Instance.PlayUpgradeBurst(hitVisPos);
                if (hit.cost > 0) Gold -= hit.cost;
                hit.onActivate?.Invoke();
                if (!AnyModalOpen()) _padCds[hit.id] = 1.2f;
                RefreshActivePads();
                SyncPadVisuals();
            }
        }

        public void SyncSceneFacilityVisibility()
        {
            if (bindings == null) return;
            if (bindings.plotLockOverlays != null)
            {
                for (int i = 0; i < bindings.plotLockOverlays.Length; i++)
                    if (bindings.plotLockOverlays[i] != null) bindings.plotLockOverlays[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < Pens.Count; i++) ApplyPenExpansionState(Pens[i], false);
            if (bindings.processorVisuals != null)
            {
                for (int i = 0; i < Machines.Count && i < bindings.processorVisuals.Length; i++)
                {
                    var vis = bindings.processorVisuals[i];
                    if (vis == null) continue;
                    bool wasActive = vis.gameObject.activeSelf;
                    bool nowActive = Machines[i].unlocked;
                    vis.gameObject.SetActive(nowActive);
                    if (!wasActive && nowActive && FlatDist(PlayerPos, Machines[i].pos) < 1.55f)
                    {
                        TeleportPlayer(Machines[i].pos + new Vector3(0f, 0f, -1.55f));
                    }
                }
            }
            if (bindings.shelfVisuals != null)
            {
                for (int i = 0; i < Shelves.Count && i < bindings.shelfVisuals.Length; i++)
                {
                    var vis = bindings.shelfVisuals[i];
                    if (vis == null) continue;
                    bool wasActive = vis.gameObject.activeSelf;
                    bool nowActive = Shelves[i].unlocked;
                    vis.gameObject.SetActive(nowActive);
                    if (!wasActive && nowActive && FlatDist(PlayerPos, Shelves[i].pos) < 1.35f)
                    {
                        TeleportPlayer(Shelves[i].pos + new Vector3(0f, 0f, -1.25f));
                    }
                }
            }
            SyncStackVisuals();
            MarkNavGridDirty();
        }

        private void SyncPadVisuals()
        {
            // Hide all pooled dynamic unlock pad visuals first, then show clean shared-material rings for locked grass plots (plot_1..3)
            foreach (var kv in _padVisualMap) if (kv.Value != null) kv.Value.gameObject.SetActive(false);

            EnsureFloorPadVisualsCached();
            for (int i = 0; i < _activePadsCache.Count; i++)
            {
                var p = _activePadsCache[i];
                if (!p.id.StartsWith("plot_")) continue;
                if (!_padVisualMap.TryGetValue(p.id, out Transform ring) || ring == null)
                {
                    ring = EnsureGroundRing("FX_PlotUnlock_" + p.id, new Color(0.98f, 0.94f, 0.72f, 0.92f), 1.65f, out Material rMat);
                    if (rMat != null) SetRingFill(rMat, 1f);
                    if (ring != null) _padVisualMap[p.id] = ring;
                }
                if (ring != null)
                {
                    ring.position = new Vector3(p.worldPos.x, 0.06f, p.worldPos.z);
                    ring.gameObject.SetActive(true);
                }
            }
        }

        // ---- 3D Helper Utilities (Zero-GC Character-vs-Scene Collision + Pen Gate Routing) ----
        private float MoveEntity(ref Vector3 pos, ref float yawDeg, Vector3 target, float speed, float dt, bool avoidObstacles = true, bool penAnimal = false)
        {
            Vector3 toFinal = target - pos;
            toFinal.y = 0f;
            float finalDist = toFinal.magnitude;
            if (finalDist <= 0.08f) return finalDist;

            // 围栏动物绝不套用 NPC 的穿门路点逻辑：旧 LV1 尺寸矩形会把动物采样点误判为「跨栏」，
            // 强行路由到早已不存在的西侧幻影门口（原 LV1 西围栏 X 线），导致鸡/羊/牛在该线来回空转。
            // 动物永远留在围栏内（ClampAnimalInsidePen 硬钳制），直线走向目标即可。
            Vector3 steerTarget = avoidObstacles && !penAnimal ? ComputePenGateWaypoint(pos, target) : target;
            Vector3 d = steerTarget - pos;
            d.y = 0f;
            float steerDist = d.magnitude;
            if (steerDist <= 0.06f) return finalDist;

            Vector3 dir = d / steerDist;
            float step = Mathf.Min(steerDist, speed * dt);
            Vector3 next = pos + dir * step;

            if (avoidObstacles)
            {
                const float npcRadius = 0.34f;
                Vector3 resolved = ResolveCharacterObstacles(next, npcRadius, ignoreNearTarget: false, target, 0f, penAnimal);
                Vector3 moved = resolved - pos;
                moved.y = 0f;

                // If directly blocked by a shelf/wall/building broadside, slide tangentially around toward target
                float forwardProg = Vector3.Dot(moved, dir);
                if (step > 0.005f && forwardProg < step * 0.32f)
                {
                    Vector3 push = resolved - next;
                    push.y = 0f;
                    if (push.sqrMagnitude > 0.00001f)
                    {
                        Vector3 normal = push.normalized;
                        Vector3 tLeft = new Vector3(-normal.z, 0f, normal.x);
                        Vector3 tRight = -tLeft;
                        Vector3 tangent = Vector3.Dot(tLeft, dir) >= Vector3.Dot(tRight, dir) ? tLeft : tRight;
                        Vector3 slideNext = pos + tangent * (step * 0.85f);
                        resolved = ResolveCharacterObstacles(slideNext, npcRadius, ignoreNearTarget: false, target, 0f, penAnimal);
                        moved = resolved - pos;
                        moved.y = 0f;
                    }
                }

                pos.x = resolved.x;
                pos.z = resolved.z;
                Vector3 faceDir = moved.sqrMagnitude > 0.0001f ? moved : dir;
                float targetYaw = Mathf.Atan2(faceDir.x, faceDir.z) * Mathf.Rad2Deg;
                yawDeg = Mathf.MoveTowardsAngle(yawDeg, targetYaw, 540f * dt);
            }
            else
            {
                pos.x = next.x;
                pos.z = next.z;
                float targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                yawDeg = Mathf.MoveTowardsAngle(yawDeg, targetYaw, 540f * dt);
            }

            float rx = target.x - pos.x;
            float rz = target.z - pos.z;
            return Mathf.Sqrt(rx * rx + rz * rz);
        }

        /// <summary>
        /// Routes NPCs cleanly through the open west pen doorway (gap at leftX = penCenter.x - 4.75, z = penCenter.z)
        /// whenever moving between the inside and outside of an animal pen so they never clip through wooden fences.
        /// </summary>
        private Vector3 ComputePenGateWaypoint(Vector3 pos, Vector3 target)
        {
            for (int i = 0; i < Pens.Count; i++)
            {
                Vector3 c = Pens[i].centerPos;
                float minX = c.x - 4.75f, maxX = c.x + 4.75f;
                float minZ = c.z - 2.62f, maxZ = c.z + 2.62f;

                bool posInside = pos.x > minX && pos.x < maxX && pos.z > minZ && pos.z < maxZ;
                bool tgtInside = target.x > minX && target.x < maxX && target.z > minZ && target.z < maxZ;
                if (posInside == tgtInside) continue;

                // Doorway center on west fence; approach outside or inside point depending on side
                float gateX = minX;
                if (posInside)
                {
                    // Exiting pen: aim at inner doorway if far from gate X, otherwise aim just outside gate
                    return (pos.x > gateX + 0.55f || Mathf.Abs(pos.z - c.z) > 0.65f)
                        ? new Vector3(gateX + 0.35f, pos.y, c.z)
                        : new Vector3(gateX - 1.1f, pos.y, c.z);
                }
                else
                {
                    // Entering pen: if east of west fence, first route around to west corridor (gateX - 1.0)
                    if (pos.x > gateX - 0.35f)
                    {
                        float bypassZ = pos.z >= c.z ? (maxZ + 0.85f) : (minZ - 0.85f);
                        return new Vector3(gateX - 1.15f, pos.y, bypassZ);
                    }
                    return (Mathf.Abs(pos.z - c.z) > 0.65f)
                        ? new Vector3(gateX - 0.85f, pos.y, c.z)
                        : new Vector3(gateX + 0.9f, pos.y, c.z);
                }
            }
            return target;
        }

        // Batch 2: 5 pastel customer color variants (shared material + MaterialPropertyBlock, 0 extra materials / 0 GC)
        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");
        private static readonly Color[] ShopperPalette5 =
        {
            new Color(1.00f, 0.88f, 0.84f, 1f), // 1. Peach Coral
            new Color(1.00f, 0.96f, 0.78f, 1f), // 2. Butter Cream
            new Color(0.84f, 0.91f, 1.00f, 1f), // 3. Sky Periwinkle
            new Color(0.82f, 0.97f, 0.86f, 1f), // 4. Mint Sage
            new Color(0.94f, 0.85f, 1.00f, 1f), // 5. Soft Lavender
        };
        private static MaterialPropertyBlock _shopperTintBlock;
        private int _shopperVariantCounter;

        private static void ApplyShopperColorVariant(Transform vis, int variantIdx)
        {
            if (vis == null) return;
            if (_shopperTintBlock == null) _shopperTintBlock = new MaterialPropertyBlock();
            Color col = ShopperPalette5[Mathf.Abs(variantIdx) % ShopperPalette5.Length];
            var rends = vis.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r == null || r.gameObject.name.Contains("BlobShadow")) continue;
                r.GetPropertyBlock(_shopperTintBlock);
                _shopperTintBlock.SetColor(BaseColorPropId, col);
                r.SetPropertyBlock(_shopperTintBlock);
            }
        }

        private Transform SpawnSimpleVisual(string name, GameObject prefab, Vector3 pos, float targetSize, float yawDeg, Color fallbackColor, bool scaleByHeight = false)
        {
            Transform parent = bindings?.dynamicEntitiesRoot != null ? bindings.dynamicEntitiesRoot : transform;
            if (prefab == null)
            {
                Transform fallback = SpawnPrimitiveToken(name, PrimitiveType.Capsule, pos + Vector3.up * 0.5f, Vector3.one * (targetSize * 0.5f), fallbackColor);
                ConfigureRuntimeBlobShadow(fallback, name, targetSize, -0.5f);
                return fallback;
            }

            var inst = Instantiate(prefab, parent);
            inst.name = name;
            inst.SetActive(true);
            inst.isStatic = false;
            inst.transform.position = Vector3.zero;
            // Preserve prefab's upright root rotation (critical for Z-up / Meshy FBX models!)
            inst.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f) * prefab.transform.localRotation;
            inst.transform.localScale = Vector3.one;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var rb in inst.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb); // 纯逻辑驱动位移动画，禁用一切物理弹飞

            var humAnim = inst.GetComponentInChildren<Animator>(true);
            bool hasRigController = humAnim != null && humAnim.runtimeAnimatorController != null;
            bool isHumanoidGrounded = hasRigController && humAnim.isHuman;
            if (hasRigController) humAnim.Update(0f);

            var rends = inst.GetComponentsInChildren<Renderer>(true);
            bool hasBounds = false;
            Bounds b = default;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null || rends[i].gameObject.name.Contains("BlobShadow")) continue;
                rends[i].gameObject.isStatic = false;
                if (!hasBounds) { b = rends[i].bounds; hasBounds = true; }
                else b.Encapsulate(rends[i].bounds);
            }
            float shadowRefSize = targetSize;
            if (hasBounds)
            {
                float maxD = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                float denom = (scaleByHeight && b.size.y > 0.001f) ? b.size.y : maxD;
                if (denom > 0.001f)
                {
                    float scaleFactor = targetSize / denom;
                    inst.transform.localScale = Vector3.one * scaleFactor;
                    shadowRefSize = maxD * scaleFactor;
                }

                if (isHumanoidGrounded)
                {
                    // Humanoid clips already ground feet strictly at Model.localPosition.y = 0 (keepOriginalPositionY=1);
                    // skipping bind-pose yLift prevents re-floating spawned helpers/customers/riders!
                    inst.transform.position = pos;
                }
                else
                {
                    // Recompute bounds after scaling and snap bottom flush onto pos.y (fixes center-pivot Meshy models sinking underground!)
                    bool hasB2 = false;
                    Bounds b2 = default;
                    for (int i = 0; i < rends.Length; i++)
                    {
                        if (rends[i] == null || rends[i].gameObject.name.Contains("BlobShadow")) continue;
                        if (!hasB2) { b2 = rends[i].bounds; hasB2 = true; }
                        else b2.Encapsulate(rends[i].bounds);
                    }
                    if (hasB2)
                    {
                        shadowRefSize = Mathf.Max(b2.size.x, Mathf.Max(b2.size.y, b2.size.z));
                        float yLift = inst.transform.position.y - b2.min.y;
                        // Keep the entity root at its logical ground position. Later simulation ticks write that
                        // position every frame, so the lift belongs on model children rather than on the root.
                        Vector3 localLift = inst.transform.InverseTransformVector(Vector3.up * yLift);
                        for (int i = 0; i < inst.transform.childCount; i++)
                            inst.transform.GetChild(i).localPosition += localLift;
                        inst.transform.position = pos;
                    }
                }
            }
            else
            {
                inst.transform.position = pos;
            }

            // Ensure all runtime animals, helpers, shoppers, raccoons, eggs, poops, and trash have CastShadows=Off!
            bool isCharOrAnimal = name.StartsWith("Helper") || name.StartsWith("Cust") || name.StartsWith("Animal") || name.StartsWith("Raccoon")
                || name.StartsWith("V10_Worker") || name.StartsWith("V10_Customer") || name.StartsWith("V10_Animal");
            bool isSmallDrop = name.StartsWith("Egg") || name.StartsWith("Poop") || name.StartsWith("Trash") || name.StartsWith("Loot")
                || name.StartsWith("V10_GroundEgg") || name.StartsWith("V10_AnimalPoop");
            // Unified warm-brown cartoon outline across ALL opaque characters, animals, props, items & vehicles
            CozyOutlineUnifier.ApplyToHierarchy(inst.transform, name);
            if (isCharOrAnimal || isSmallDrop)
            {
                for (int i = 0; i < rends.Length; i++)
                {
                    if (rends[i] == null || rends[i].gameObject.name.Contains("BlobShadow")) continue;
                    rends[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            // Reconfigure existing prefab shadows as well as fallbacks: normalized model scaling must not
            // turn a compact footprint into an oversized dark disc, and every moving entity gets one.
            ConfigureRuntimeBlobShadow(inst.transform, name, shadowRefSize);
            return inst.transform;
        }

        private static Material _fallbackBlobShadowMat;
        private static Texture2D _fallbackBlobShadowTex;

        private Material GetGuaranteedBlobShadowMaterial()
        {
            if (bindings != null && bindings.matBlobShadow != null && bindings.matBlobShadow.shader != null)
            {
                Texture tex = bindings.matBlobShadow.HasProperty("_BaseMap")
                    ? bindings.matBlobShadow.GetTexture("_BaseMap")
                    : (bindings.matBlobShadow.HasProperty("_MainTex") ? bindings.matBlobShadow.GetTexture("_MainTex") : null);
                if (tex != null && tex.name.IndexOf("Shadow", StringComparison.OrdinalIgnoreCase) >= 0)
                    return bindings.matBlobShadow;
            }
            if (_fallbackBlobShadowMat != null) return _fallbackBlobShadowMat;

            // Soft feathered radial oval shadow texture (zero hole, crisp dark slate-blue tint, 1 DrawCall instanced!)
            const int res = 32;
            _fallbackBlobShadowTex = new Texture2D(res, res, TextureFormat.RGBA32, false)
            {
                name = "T_FallbackBlobShadow_32",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[res * res];
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float u = (x + 0.5f) / res * 2f - 1f;
                    float v = (y + 0.5f) / res * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.22f, 0.96f, d));
                    a = Mathf.Pow(a, 1.35f) * 0.65f;
                    px[y * res + x] = new Color32(26, 20, 18, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            _fallbackBlobShadowTex.SetPixels32(px);
            _fallbackBlobShadowTex.Apply(false, true);

            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (sh == null) return null;
            _fallbackBlobShadowMat = new Material(sh)
            {
                name = "Mat_FallbackBlobShadow_Runtime",
                enableInstancing = true,
                renderQueue = 3005
            };
            if (_fallbackBlobShadowMat.HasProperty("_Surface")) _fallbackBlobShadowMat.SetFloat("_Surface", 1f);
            if (_fallbackBlobShadowMat.HasProperty("_Blend")) _fallbackBlobShadowMat.SetFloat("_Blend", 0f);
            if (_fallbackBlobShadowMat.HasProperty("_SrcBlend")) _fallbackBlobShadowMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (_fallbackBlobShadowMat.HasProperty("_DstBlend")) _fallbackBlobShadowMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (_fallbackBlobShadowMat.HasProperty("_ZWrite")) _fallbackBlobShadowMat.SetFloat("_ZWrite", 0f);
            if (_fallbackBlobShadowMat.HasProperty("_BaseMap")) _fallbackBlobShadowMat.SetTexture("_BaseMap", _fallbackBlobShadowTex);
            if (_fallbackBlobShadowMat.HasProperty("_MainTex")) _fallbackBlobShadowMat.SetTexture("_MainTex", _fallbackBlobShadowTex);
            if (_fallbackBlobShadowMat.HasProperty("_BaseColor")) _fallbackBlobShadowMat.SetColor("_BaseColor", Color.white);
            _fallbackBlobShadowMat.SetOverrideTag("RenderType", "Transparent");
            _fallbackBlobShadowMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            return _fallbackBlobShadowMat;
        }

        private void ConfigureRuntimeBlobShadow(Transform root, string entityName, float targetSize, float groundOffset = 0f)
        {
            if (root == null) return;
            Material shMat = GetGuaranteedBlobShadowMaterial();
            if (shMat == null) return;
            Transform shadow = root.Find("BlobShadow");
            if (shadow == null)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "BlobShadow";
                quad.transform.SetParent(root, false);
                shadow = quad.transform;
                var col = quad.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }

            Vector3 rootScale = root.localScale;
            float invX = Mathf.Abs(rootScale.x) > 0.001f ? 1f / rootScale.x : 1f;
            float invY = Mathf.Abs(rootScale.y) > 0.001f ? 1f / rootScale.y : 1f;
            float invZ = Mathf.Abs(rootScale.z) > 0.001f ? 1f / rootScale.z : 1f;
            RanchGameplayRules.GetBlobShadowDimensions(entityName, targetSize, out float width, out float depth);
            shadow.gameObject.isStatic = false;
            shadow.gameObject.layer = 0;
            // Lift cleanly above PlanD_MacroTerrainPlane (Y=0.02f) so shadows NEVER z-fight or vanish!
            shadow.localPosition = new Vector3(0f, (groundOffset + 0.056f) * invY, 0f);
            shadow.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.localScale = new Vector3(width * invX, depth * invZ, 1f);
            var renderer = shadow.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = shMat;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        private readonly Dictionary<int, Material> _tokenMatPool = new Dictionary<int, Material>(16);

        // ---- ⑥⑦ 地面圆环进度特效：PF_InteractRing 材质运行时实例，_FillAmount 0→1 顺滑转圈 ----
        private Transform _padHoldRing;   private Material _padHoldRingMat;
        private Transform _cashierCdRing; private Material _cashierCdRingMat;
        private Transform _cashPileRing;  private Material _cashPileRingMat;

        private Transform EnsureGroundRing(string name, Color color, float scale, out Material mat)
        {
            mat = null;
            var root = bindings != null && bindings.dynamicEntitiesRoot != null ? bindings.dynamicEntitiesRoot : transform;
            var existing = root.Find(name);
            if (existing != null)
            {
                mat = existing.GetComponent<MeshRenderer>() != null ? existing.GetComponent<MeshRenderer>().sharedMaterial : null;
                return existing;
            }
            // 修复：场景中 bindings.matConfirmRing 为 null，改为三级自动回退（matConfirmRing -> FloorPad 的 Mat_S1_InteractRing -> Shader.Find）
            EnsureFloorPadVisualsCached();
            Material baseMat = (bindings != null && bindings.matConfirmRing != null) ? bindings.matConfirmRing : _ringFallbackMat;
            if (baseMat != null)
            {
                mat = new Material(baseMat);
            }
            else
            {
                Shader sh = Shader.Find("CozyMow/URP/InteractRing");
                if (sh == null) return null;
                mat = new Material(sh);
            }
            mat.renderQueue = 3015; // 始终盖在可见 FloorPad (Transparent+10 = 3010) 之上，无 Z-fighting
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_BgColor")) mat.SetColor("_BgColor", new Color(1f, 0.98f, 0.88f, 0.0f)); // 进度环只画彩色进度弧，不二次遮白底环
            if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", new Color(0.29f, 0.19f, 0.11f, 0.0f));
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            var t = go.transform;
            t.SetParent(root, false);
            t.rotation = Quaternion.Euler(90f, 0f, 0f);
            t.localScale = Vector3.one * scale;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            go.SetActive(false);
            return t;
        }

        private static void SetRingFill(Material mat, float fill)
        {
            if (mat != null && mat.HasProperty("_FillAmount")) mat.SetFloat("_FillAmount", Mathf.Clamp01(fill));
        }

        /// <summary>每帧同步三个地面环：交互点绿色 CD 读条环（所见即所得贴合可见圆环） / 收银首位顾客 CD 环 / 钞票堆白色提示环。</summary>
        private void SyncGroundRings()
        {
            // ⑦ 全部交互点：玩家进入圈内立刻显示高对比度绿色 CD 进度弧（绿钞不足时亮珊瑚红提醒）
            bool padOn = !string.IsNullOrEmpty(ActivePadHoldId);
            var padRing = EnsureGroundRing("FX_PadHoldRing", new Color(0.16f, 0.88f, 0.32f, 1.0f), 1.58f, out _padHoldRingMat);
            if (padRing != null)
            {
                padRing.gameObject.SetActive(padOn);
                if (padOn)
                {
                    int fpIdx = FindNearestFloorPadIndex(ActivePadHoldPos);
                    float visScale = fpIdx >= 0 ? _floorPadScales[fpIdx] : 1f;
                    padRing.position = new Vector3(ActivePadHoldPos.x, 0.075f, ActivePadHoldPos.z);
                    padRing.localScale = Vector3.one * (1.58f * visScale);
                    if (_padHoldRingMat != null)
                    {
                        if (_padHoldRingMat.HasProperty("_BaseColor"))
                            _padHoldRingMat.SetColor("_BaseColor", ActivePadCantAfford
                                ? new Color(0.95f, 0.36f, 0.24f, 0.96f)
                                : new Color(0.16f, 0.88f, 0.32f, 1.0f));
                        SetRingFill(_padHoldRingMat, ActivePadCantAfford ? 1f : ActivePadHoldProgress);
                    }
                }
            }

            // ⑥ 收银 CD 环：直接显示在队列首位（已到 0 号位）顾客脚下，360° 绿环
            Vector3 slot0Pos = GetCheckoutSlotWorldPos(0);
            CustomerRuntime front = null;
            for (int i = 0; i < Customers.Count; i++)
                if (Customers[i].state == "checkout" && Customers[i].queueSlotIdx == 0 && FlatDist(Customers[i].pos, slot0Pos) < 0.35f) { front = Customers[i]; break; }
            bool cashOn = front != null && CheckoutRate > 0f;
            var cdRing = EnsureGroundRing("FX_CashierCdRing", new Color(0.22f, 0.92f, 0.42f, 1.0f), 1.15f, out _cashierCdRingMat);
            if (cdRing != null)
            {
                cdRing.gameObject.SetActive(cashOn);
                if (cashOn)
                {
                    cdRing.position = new Vector3(front.pos.x, 0.08f, front.pos.z);
                    float cdSec = Mathf.Max(0.1f, SSOT.shop_and_events.cashier_checkout_sec);
                    SetRingFill(_cashierCdRingMat, CashierTimer / cdSec);
                }
            }

            // P15 批发车位圆环实时同步批发车状态
            if (_floorPadVisuals != null && _floorPadVisuals.Length > 14 && _floorPadVisuals[14] != null)
            {
                bool p15On = TruckState == "ready" || GetActiveChapter() >= 4 || FreeExploreUnlocked;
                if (_floorPadVisuals[14].gameObject.activeSelf != p15On) _floorPadVisuals[14].gameObject.SetActive(p15On);
            }

            // ⑥ 钞票堆（收银台西侧）正上方小号白色提示环：有收银升级可买时缓慢呼吸
            bool cashUpgAvail = false;
            if (SSOT != null && SSOT.shop_and_events != null && SSOT.shop_and_events.shop_capacity_levels != null)
                cashUpgAvail = ShopCapLv < SSOT.shop_and_events.shop_capacity_levels.max_lv;
            var pileRing = EnsureGroundRing("FX_CashPileRing", new Color(1f, 1f, 1f, 0.9f), 0.95f, out _cashPileRingMat);
            if (pileRing != null)
            {
                pileRing.gameObject.SetActive(cashUpgAvail);
                if (cashUpgAvail)
                {
                    Vector3 cashPilePos = GetAnchorPos(bindings?.interactionPads, 13, new Vector3(1.90f, 0.05f, -20.15f));
                    pileRing.position = new Vector3(cashPilePos.x, 0.06f, cashPilePos.z);
                    SetRingFill(_cashPileRingMat, 0.5f + 0.5f * Mathf.Sin(Time.time * 2.2f)); // 待机呼吸
                }
            }

            // 全部与物品关联的交互地面区域（方形 + 底部实时进度条）+ 生产机碰撞体 + 鸡舍小箱子免碰撞 + 漂浮像素云与影子
            EnsureWorkshopMachineColliders();
            EnsureChickenPenBoxesWalkableOnce();
            SyncItemDropZones();
            if (_v10 == null) UpdatePixelClouds(Time.deltaTime);
        }

        private bool _chickenBoxesCleanedOnce;

        private void DisableChickenPenBoxColliders(AnimalPenExpansionRig rig)
        {
            if (rig == null) return;
            var cols = rig.transform.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                if (c == null) continue;
                string nm = c.gameObject.name;
                // 仅保留外围围栏、门与东侧主食槽，取消鸡舍内所有小箱子/干草捆/鸡屋等装饰碰撞体避免挡路
                bool keep = nm == "FenceLineCollider"
                    || nm == "Trough_Chicken"
                    || nm.StartsWith("SouthGate")
                    || nm.StartsWith("Gate_")
                    || nm.StartsWith("Door_")
                    || nm.Contains("Fence");
                if (!keep && c.enabled) c.enabled = false;
            }
        }

        private void EnsureChickenPenBoxesWalkableOnce()
        {
            if (_chickenBoxesCleanedOnce) return;
            _chickenBoxesCleanedOnce = true;
            var chickenRig = GetPenExpansionRig("chicken");
            if (chickenRig != null) DisableChickenPenBoxColliders(chickenRig);
            var chickenPenGo = GameObject.Find("Pipeline_Chicken");
            if (chickenPenGo != null)
            {
                var cols = chickenPenGo.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++)
                {
                    var c = cols[i];
                    if (c == null) continue;
                    string nm = c.gameObject.name;
                    bool keep = nm == "FenceLineCollider" || nm == "Trough_Chicken" || nm.StartsWith("SouthGate") || nm.StartsWith("Gate_") || nm.StartsWith("Door_");
                    if (!keep && c.enabled) c.enabled = false;
                }
            }
        }

        private void EnsureWorkshopMachineColliders()
        {
            if (bindings?.processorVisuals == null) return;
            for (int i = 0; i < bindings.processorVisuals.Length; i++)
            {
                var vis = bindings.processorVisuals[i];
                if (vis == null || !vis.gameObject.activeInHierarchy) continue;
                // 逐台检查并按真实世界包围盒挂独立 ColliderBox 子物体，避免因未激活或父节点缩放导致 0 尺寸失灵！
                var existing = vis.GetComponentsInChildren<Collider>(false);
                bool hasSolid = false;
                for (int e = 0; e < existing.Length; e++)
                {
                    if (existing[e] != null && !existing[e].isTrigger && existing[e].enabled && existing[e].bounds.size.x > 0.25f)
                    { hasSolid = true; break; }
                }
                if (hasSolid) continue;

                var oldBox = vis.Find("MachineSolidCollider");
                if (oldBox != null) Destroy(oldBox.gameObject);

                var rends = vis.GetComponentsInChildren<Renderer>(false);
                bool hasB = false;
                Bounds b = default;
                for (int r = 0; r < rends.Length; r++)
                {
                    if (rends[r] == null || rends[r].gameObject.name.Contains("BlobShadow") || rends[r] is ParticleSystemRenderer) continue;
                    if (!hasB) { b = rends[r].bounds; hasB = true; }
                    else b.Encapsulate(rends[r].bounds);
                }

                var colGo = new GameObject("MachineSolidCollider");
                colGo.transform.SetParent(vis, false);
                Vector3 ls = vis.lossyScale;
                colGo.transform.localScale = new Vector3(
                    Mathf.Abs(ls.x) > 0.001f ? 1f / ls.x : 1f,
                    Mathf.Abs(ls.y) > 0.001f ? 1f / ls.y : 1f,
                    Mathf.Abs(ls.z) > 0.001f ? 1f / ls.z : 1f);
                colGo.transform.rotation = Quaternion.identity;
                var bc = colGo.AddComponent<BoxCollider>();
                if (hasB && b.size.x > 0.3f && b.size.z > 0.3f)
                {
                    colGo.transform.position = new Vector3(b.center.x, Mathf.Max(0.95f, b.center.y), b.center.z);
                    bc.size = new Vector3(Mathf.Max(1.4f, b.size.x * 0.90f), Mathf.Max(1.9f, b.size.y), Mathf.Max(1.4f, b.size.z * 0.90f));
                }
                else
                {
                    colGo.transform.position = new Vector3(vis.position.x, 0.95f, vis.position.z);
                    bc.size = new Vector3(2.2f, 1.9f, 2.2f);
                }
                bc.isTrigger = false;
            }
        }

        private Material _padMatIdle;
        private Material _padMatActive;
        private MeshRenderer[] _floorPadRenderers;

        private void SyncFloorPadAlphaToPlayer()
        {
            EnsureFloorPadVisualsCached();
            if (_floorPadVisuals == null) return;
            if (_floorPadRenderers == null) _floorPadRenderers = new MeshRenderer[_floorPadVisuals.Length];
            if (_padMatIdle == null && _ringFallbackMat != null)
            {
                _padMatIdle = new Material(_ringFallbackMat);
                if (_padMatIdle.HasProperty("_BgColor")) _padMatIdle.SetColor("_BgColor", new Color(1f, 1f, 1f, 0.50f));
                if (_padMatIdle.HasProperty("_OutlineColor")) _padMatIdle.SetColor("_OutlineColor", new Color(0.29f, 0.19f, 0.11f, 0.42f));
                if (_padMatIdle.HasProperty("_BaseColor")) _padMatIdle.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.50f));
                _padMatActive = new Material(_ringFallbackMat);
                if (_padMatActive.HasProperty("_BgColor")) _padMatActive.SetColor("_BgColor", new Color(1f, 1f, 1f, 1.0f));
                if (_padMatActive.HasProperty("_OutlineColor")) _padMatActive.SetColor("_OutlineColor", new Color(0.29f, 0.19f, 0.11f, 0.90f));
                if (_padMatActive.HasProperty("_BaseColor")) _padMatActive.SetColor("_BaseColor", new Color(1f, 1f, 1f, 1.0f));
            }
            if (_padMatIdle == null || _padMatActive == null) return;

            for (int i = 0; i < _floorPadVisuals.Length; i++)
            {
                var fp = _floorPadVisuals[i];
                if (fp == null || !fp.gameObject.activeSelf) continue;
                if (_floorPadRenderers[i] == null) _floorPadRenderers[i] = fp.GetComponentInChildren<MeshRenderer>(true);
                var mr = _floorPadRenderers[i];
                if (mr == null) continue;
                float hitR = 0.775f * _floorPadScales[i] + 0.16f;
                bool inside = FlatDist(PlayerPos, fp.position) <= Mathf.Max(0.85f, hitR);
                Material targetMat = inside ? _padMatActive : _padMatIdle;
                if (mr.sharedMaterial != targetMat) mr.sharedMaterial = targetMat;
            }
        }

        private const int MaxItemZoneRings = 20;
        private Transform[] _itemZoneRings;
        private MeshRenderer[] _itemZoneRenderers;
        private Material _itemZoneSharedMat;
        private MaterialPropertyBlock _itemZoneMpb;
        private static readonly int ZoneBaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ZoneFillTintId = Shader.PropertyToID("_FillTint");
        private static readonly int ZoneProgressId = Shader.PropertyToID("_Progress");
        private static readonly int ZoneShowProgressId = Shader.PropertyToID("_ShowProgress");
        private static readonly int ZoneAlphaId = Shader.PropertyToID("_Alpha");

        private void EnsureItemZonePool()
        {
            if (_itemZoneRings != null) return;
            Shader sh = Shader.Find("CozyMow/URP/SquareZone") ?? Shader.Find("CozyMow/URP/InteractRing");
            if (sh == null) return;
            _itemZoneSharedMat = new Material(sh) { enableInstancing = true, renderQueue = 3008 };
            _itemZoneMpb = new MaterialPropertyBlock();

            Transform root = bindings != null && bindings.dynamicEntitiesRoot != null ? bindings.dynamicEntitiesRoot : transform;
            _itemZoneRings = new Transform[MaxItemZoneRings];
            _itemZoneRenderers = new MeshRenderer[MaxItemZoneRings];
            for (int i = 0; i < MaxItemZoneRings; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = $"FX_ItemZone_{i}";
                var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
                var t = go.transform;
                t.SetParent(root, false);
                t.rotation = Quaternion.Euler(90f, 0f, 0f);
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = _itemZoneSharedMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);
                _itemZoneRings[i] = t;
                _itemZoneRenderers[i] = mr;
            }
        }

        private float GetStreamProgressForZone(string zoneTag, out bool active)
        {
            active = false;
            if (string.IsNullOrEmpty(zoneTag)) return 0f;
            int total = 0, landed = 0;
            for (int i = 0; i < _deliveryStreams.Count; i++)
            {
                var s = _deliveryStreams[i];
                if (s.zoneTag == zoneTag)
                {
                    active = true;
                    landed += s.landed;
                    total += s.landed + s.remaining;
                }
            }
            return total > 0 ? Mathf.Clamp01(landed / (float)total) : 0f;
        }

        private void DrawItemZoneSquare(ref int used, Vector3 worldPos, float triggerRadius, Color idleColor, Color activeColor, float progress01, bool showProg)
        {
            if (used >= MaxItemZoneRings || _itemZoneRings == null) return;
            bool inside = FlatDist(PlayerPos, worldPos) < triggerRadius;
            var t = _itemZoneRings[used];
            var mr = _itemZoneRenderers[used++];
            if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            t.position = new Vector3(worldPos.x, 0.052f, worldPos.z);
            t.localScale = Vector3.one * (triggerRadius * 2.08f);
            Color border = inside ? activeColor : idleColor;
            _itemZoneMpb.SetColor(ZoneBaseColorId, border);
            _itemZoneMpb.SetColor(ZoneFillTintId, new Color(border.r, border.g, border.b, inside ? 0.16f : 0.08f));
            _itemZoneMpb.SetFloat(ZoneShowProgressId, showProg ? 1f : 0f);
            _itemZoneMpb.SetFloat(ZoneProgressId, Mathf.Clamp01(progress01));
            // 统一规范：平时半透明 (0.5)，玩家踩上去立刻变为完全不透明 (1.0)！
            _itemZoneMpb.SetFloat(ZoneAlphaId, inside ? 1.0f : 0.5f);
            mr.SetPropertyBlock(_itemZoneMpb);
        }

        // ---- Editor-editable item drop zones (WYSIWYG position, X/Z size, Y rotation) ----
        private Dictionary<string, EditableItemZone> _editableZones;
        private bool _editableZonesScanned;

        private void EnsureEditableZonesCached()
        {
            if (_editableZonesScanned) return;
            _editableZonesScanned = true;
            _editableZones = new Dictionary<string, EditableItemZone>(24);
            var found = FindObjectsOfType<EditableItemZone>(true);
            for (int i = 0; i < found.Length; i++)
            {
                var z = found[i];
                if (z != null && !string.IsNullOrEmpty(z.zoneTag))
                    _editableZones[z.zoneTag] = z;
            }
        }

        private bool TryGetEditableZone(string zoneTag, out EditableItemZone zone)
        {
            zone = null;
            if (string.IsNullOrEmpty(zoneTag)) return false;
            EnsureEditableZonesCached();
            return _editableZones != null && _editableZones.TryGetValue(zoneTag, out zone) && zone != null;
        }

        private bool IsPlayerInItemZone(string zoneTag, Vector3 fallbackPos, float fallbackRadius)
        {
            if (TryGetEditableZone(zoneTag, out var ez) && ez.gameObject.activeInHierarchy)
                return ez.ContainsWorldPoint(PlayerPos, 0f);
            return FlatDist(PlayerPos, fallbackPos) < fallbackRadius;
        }

        private bool IsPlayerOutsideItemZone(string zoneTag, Vector3 fallbackPos, float fallbackRadius)
        {
            if (TryGetEditableZone(zoneTag, out var ez) && ez.gameObject.activeInHierarchy)
                return !ez.ContainsWorldPoint(PlayerPos, 0f);
            return FlatDist(PlayerPos, fallbackPos) > fallbackRadius;
        }

        private void DrawOrSyncItemZone(ref int used, string zoneTag, bool visible, Vector3 fallbackPos, float fallbackRadius,
            Color idleColor, Color activeColor, float progress01, bool showProg)
        {
            if (TryGetEditableZone(zoneTag, out var ez))
            {
                if (ez.gameObject.activeSelf != visible) ez.gameObject.SetActive(visible);
                if (!visible) return;
                bool inside = ez.ContainsWorldPoint(PlayerPos, 0f);
                ez.idleColor = idleColor;
                ez.activeColor = activeColor;
                ez.ApplyVisualState(inside, progress01, showProg);
                return;
            }
            if (!visible) return;
            DrawItemZoneSquare(ref used, fallbackPos, fallbackRadius, idleColor, activeColor, progress01, showProg);
        }

        private void SyncItemDropZones()
        {
            SyncFloorPadAlphaToPlayer();
            if (IsV10Running)
            {
                if (_itemZoneRings != null)
                    for (int i = 0; i < _itemZoneRings.Length; i++)
                        if (_itemZoneRings[i] != null && _itemZoneRings[i].gameObject.activeSelf)
                            _itemZoneRings[i].gameObject.SetActive(false);
                return;
            }
            EnsureEditableZonesCached();
            EnsureItemZonePool();
            int used = 0;

            // 1. 商店货架上架区（编辑器可见/可调大小方向 + 绕边框一圈进度条）
            for (int i = 0; i < Shelves.Count; i++)
            {
                var sh = Shelves[i];
                string tag = $"shelf_{i}";
                float p = GetStreamProgressForZone(tag, out bool streamOn);
                float showVal = streamOn ? p : sh.dropHold;
                bool showRingProg = streamOn || sh.dropHold > 0.01f;
                DrawOrSyncItemZone(ref used, tag, sh.unlocked, sh.pos, 1.45f,
                    new Color(1.0f, 1.0f, 1.0f, 0.92f),
                    Color.white,
                    showVal, showRingProg);
            }

            // 2. 东侧生产器具投料区 + 成品托盘拾取区
            for (int i = 0; i < Machines.Count; i++)
            {
                var m = Machines[i];
                Vector3 mZone = m.pos + new Vector3(0f, 0f, -0.65f);
                string mTag = $"machine_{i}";
                float mp = GetStreamProgressForZone(mTag, out bool mStreamOn);
                float holdProg = mStreamOn ? mp : m.dropHold;
                bool showM = mStreamOn || m.dropHold > 0.01f;
                DrawOrSyncItemZone(ref used, mTag, m.unlocked, mZone, 1.65f,
                    new Color(1.0f, 1.0f, 1.0f, 0.92f),
                    Color.white,
                    holdProg, showM);

                bool hasOut = m.outBuf > 0;
                float op = GetStreamProgressForZone($"output_{i}", out bool oStreamOn);
                float outProg = oStreamOn ? op : (m.outHold > 0.01f ? m.outHold : (hasOut ? Mathf.Clamp01(m.outBuf / (float)Mathf.Max(1, m.cfg.output_cap)) : 0f));
                DrawOrSyncItemZone(ref used, $"output_{i}", m.unlocked, m.outPilePos, 1.35f,
                    new Color(1.0f, 1.0f, 1.0f, 0.92f),
                    Color.white,
                    outProg, oStreamOn || m.outHold > 0.01f || hasOut);
            }

            // 3. 动物圈食槽喂草区
            for (int i = 0; i < Pens.Count; i++)
            {
                var pn = Pens[i];
                string tTag = $"trough_{i}";
                float tp = GetStreamProgressForZone(tTag, out bool tStreamOn);
                float showT = tStreamOn ? tp : pn.dropHold;
                DrawOrSyncItemZone(ref used, tTag, pn.unlocked, pn.troughPos, 1.55f,
                    new Color(1.0f, 1.0f, 1.0f, 0.92f),
                    Color.white,
                    showT, tStreamOn || pn.dropHold > 0.01f);
            }

            // 4. 皮卡装草区 P07
            Vector3 loadPadPos = GetAnchorPos(bindings?.interactionPads, 6, new Vector3(-6.80f, 0.04f, -2.35f));
            float bp = GetStreamProgressForZone("feeder_bay", out bool bStreamOn);
            float showB = bStreamOn ? bp : _feederBayDropHold;
            DrawOrSyncItemZone(ref used, "feeder_bay", true, loadPadPos, 1.65f,
                new Color(1.0f, 1.0f, 1.0f, 0.92f),
                Color.white,
                showB, bStreamOn || _feederBayDropHold > 0.01f);

            // 5. 批发车装车区 P15
            bool truckZoneOn = IsTruckUnlocked() && TruckState == "ready";
            Vector3 dropPos = GetAnchorPos(bindings?.interactionPads, 14, new Vector3(13.30f, 0.04f, -29.80f));
            float kp = GetStreamProgressForZone("truck_order", out bool kStreamOn);
            float showK = kStreamOn ? kp : _truckDropHold;
            DrawOrSyncItemZone(ref used, "truck_order", truckZoneOn, dropPos, 1.55f,
                new Color(1.0f, 1.0f, 1.0f, 0.92f),
                Color.white,
                showK, kStreamOn || _truckDropHold > 0.01f);

            // 6. 红谷仓仓库存取区 P10
            Vector3 whPadPos = GetBarnWarehousePos();
            DrawOrSyncItemZone(ref used, "warehouse", true, whPadPos, 1.55f,
                new Color(1.0f, 1.0f, 1.0f, 0.92f),
                Color.white,
                Mathf.Clamp01(GetWarehouseTotal() / (float)Mathf.Max(1, WarehouseCap)), GetWarehouseTotal() > 0);

            if (_itemZoneRings != null)
            {
                for (int i = used; i < _itemZoneRings.Length; i++)
                    if (_itemZoneRings[i].gameObject.activeSelf) _itemZoneRings[i].gameObject.SetActive(false);
            }
        }

        // ---- 3 种完整无缝单层半透明 Low-Poly 云 + Stencil 去重 1:1 压扁地面云影 ----
        private const int PixelCloudCount = 6;
        private Transform[] _pixelClouds;
        private MeshFilter[] _pixelCloudFilters;
        private Transform[] _cloudFakeShadows;
        private MeshFilter[] _cloudShadowFilters;
        private float[] _cloudSpeeds;
        private Material _pixelCloudMat;
        private Material _cloudShadowMat;
        private static Mesh[] _cloudVariantMeshes;
        private static Mesh[] _cloudShadowVariantMeshes;

        private static void GetCloudRecipe(int variant, out Vector3[] pPos, out Vector3[] pScale)
        {
            if (variant == 0)
            {
                // A: 蓬松双峰云
                pPos   = new[] { new Vector3( 0.0f, 0.00f, 0.0f), new Vector3(-1.35f, 0.14f, 0.12f), new Vector3(1.25f, -0.04f, -0.08f), new Vector3(0.42f, 0.44f, 0.04f) };
                pScale = new[] { new Vector3(1.60f, 1.02f, 1.32f), new Vector3(1.12f, 0.88f, 1.02f), new Vector3(1.18f, 0.84f, 1.05f), new Vector3(1.02f, 0.88f, 0.92f) };
            }
            else if (variant == 1)
            {
                // B: 长条流线游云
                pPos   = new[] { new Vector3(-1.65f, -0.06f, 0.04f), new Vector3(-0.42f, 0.16f, -0.06f), new Vector3(0.82f, 0.08f, 0.08f), new Vector3(1.92f, -0.10f, -0.04f) };
                pScale = new[] { new Vector3(1.12f, 0.66f, 0.88f), new Vector3(1.42f, 0.86f, 1.08f), new Vector3(1.28f, 0.78f, 0.98f), new Vector3(0.92f, 0.58f, 0.80f) };
            }
            else
            {
                // C: 饱满团状积云
                pPos   = new[] { new Vector3(0.0f, 0.0f, 0.0f), new Vector3(-1.02f, -0.04f, 0.42f), new Vector3(1.04f, -0.02f, 0.30f), new Vector3(-0.40f, 0.48f, -0.32f), new Vector3(0.52f, 0.38f, -0.22f) };
                pScale = new[] { new Vector3(1.46f, 1.02f, 1.32f), new Vector3(1.06f, 0.84f, 1.02f), new Vector3(1.08f, 0.80f, 0.98f), new Vector3(1.02f, 0.92f, 0.92f), new Vector3(0.92f, 0.80f, 0.88f) };
            }
        }

        private static List<Vector3> BuildSubdividedIcosphereVerts()
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var baseV = new List<Vector3>
            {
                new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
                new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
                new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
                new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
                new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
                new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized,
            };
            int[] idx =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            // Subdivide 1x (80 smooth-yet-stylized low-poly triangles per lobe)
            var outTris = new List<Vector3>(idx.Length * 4);
            for (int i = 0; i < idx.Length; i += 3)
            {
                Vector3 a = baseV[idx[i]];
                Vector3 b = baseV[idx[i + 1]];
                Vector3 c = baseV[idx[i + 2]];
                Vector3 ab = (a + b).normalized;
                Vector3 bc = (b + c).normalized;
                Vector3 ca = (c + a).normalized;
                outTris.Add(a);  outTris.Add(ab); outTris.Add(ca);
                outTris.Add(b);  outTris.Add(bc); outTris.Add(ab);
                outTris.Add(c);  outTris.Add(ca); outTris.Add(bc);
                outTris.Add(ab); outTris.Add(bc); outTris.Add(ca);
            }
            for (int i = 0; i < outTris.Count; i++)
            {
                Vector3 v = outTris[i];
                if (v.y < -0.18f) v.y = -0.18f + (v.y + 0.18f) * 0.42f; // Soft flat underside
                outTris[i] = v;
            }
            return outTris;
        }

        private static void EnsureCloudVariantMeshes()
        {
            if (_cloudVariantMeshes != null && _cloudShadowVariantMeshes != null) return;
            _cloudVariantMeshes = new Mesh[3];
            _cloudShadowVariantMeshes = new Mesh[3];
            List<Vector3> unitTris = BuildSubdividedIcosphereVerts();

            for (int v = 0; v < 3; v++)
            {
                GetCloudRecipe(v, out Vector3[] pPos, out Vector3[] pScale);
                var skyVerts = new List<Vector3>(unitTris.Count * pPos.Length);
                var skyNorms = new List<Vector3>(unitTris.Count * pPos.Length);
                var skyTris = new List<int>(unitTris.Count * pPos.Length);

                var shVerts = new List<Vector3>(unitTris.Count * pPos.Length / 2);
                var shNorms = new List<Vector3>(unitTris.Count * pPos.Length / 2);
                var shTris = new List<int>(unitTris.Count * pPos.Length / 2);

                for (int k = 0; k < pPos.Length; k++)
                {
                    Vector3 pos = pPos[k];
                    Vector3 scl = pScale[k];
                    for (int i = 0; i < unitTris.Count; i += 3)
                    {
                        Vector3 v0 = Vector3.Scale(unitTris[i], scl) + pos;
                        Vector3 v1 = Vector3.Scale(unitTris[i + 1], scl) + pos;
                        Vector3 v2 = Vector3.Scale(unitTris[i + 2], scl) + pos;
                        Vector3 n = Vector3.Cross(v1 - v0, v2 - v0).normalized;

                        // Smooth blended normal keeps the unified single-piece cloud cohesive (no harsh triangle creases!)
                        Vector3 n0 = Vector3.Scale(unitTris[i], new Vector3(1f / scl.x, 1f / scl.y, 1f / scl.z)).normalized;
                        Vector3 n1 = Vector3.Scale(unitTris[i + 1], new Vector3(1f / scl.x, 1f / scl.y, 1f / scl.z)).normalized;
                        Vector3 n2 = Vector3.Scale(unitTris[i + 2], new Vector3(1f / scl.x, 1f / scl.y, 1f / scl.z)).normalized;
                        int baseIdx = skyVerts.Count;
                        skyVerts.Add(v0); skyVerts.Add(v1); skyVerts.Add(v2);
                        skyNorms.Add(n0); skyNorms.Add(n1); skyNorms.Add(n2);
                        skyTris.Add(baseIdx); skyTris.Add(baseIdx + 1); skyTris.Add(baseIdx + 2);

                        // Flat ground silhouette shadow: ONLY upward-facing triangles at y=0 (Stencil Ref 7 removes overlap!)
                        if (n.y > 0.05f)
                        {
                            int sIdx = shVerts.Count;
                            shVerts.Add(new Vector3(v0.x, 0f, v0.z));
                            shVerts.Add(new Vector3(v1.x, 0f, v1.z));
                            shVerts.Add(new Vector3(v2.x, 0f, v2.z));
                            shNorms.Add(Vector3.up); shNorms.Add(Vector3.up); shNorms.Add(Vector3.up);
                            shTris.Add(sIdx); shTris.Add(sIdx + 1); shTris.Add(sIdx + 2);
                        }
                    }
                }

                var skyMesh = new Mesh { name = $"UnifiedCloudMesh_{v}" };
                skyMesh.SetVertices(skyVerts);
                skyMesh.SetNormals(skyNorms);
                skyMesh.SetTriangles(skyTris, 0);
                skyMesh.RecalculateBounds();
                _cloudVariantMeshes[v] = skyMesh;

                var shMesh = new Mesh { name = $"UnifiedCloudShadowMesh_{v}" };
                shMesh.SetVertices(shVerts);
                shMesh.SetNormals(shNorms);
                shMesh.SetTriangles(shTris, 0);
                shMesh.RecalculateBounds();
                _cloudShadowVariantMeshes[v] = shMesh;
            }
        }

        private void EnsurePixelClouds()
        {
            if (_pixelClouds != null) return;
            EnsureCloudVariantMeshes();

            // Single-layer seamless translucent cloud shader (Depth Prepass + Surface on 1 combined mesh!)
            Shader sh = Shader.Find("CozyMow/URP/CloudSingleLayer") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) return;
            _pixelCloudMat = new Material(sh) { enableInstancing = true, renderQueue = 3100 };
            if (_pixelCloudMat.HasProperty("_BaseColor"))
                _pixelCloudMat.SetColor("_BaseColor", new Color(1.0f, 0.99f, 0.96f, 0.56f));

            // Stencil-deduplicated flat silhouette shadow (NEVER double-darkens inside or between clouds!)
            Shader us = Shader.Find("CozyMow/URP/CloudShadowSingleLayer") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (us != null)
            {
                _cloudShadowMat = new Material(us) { enableInstancing = true, renderQueue = 3004 };
                if (_cloudShadowMat.HasProperty("_BaseColor"))
                    _cloudShadowMat.SetColor("_BaseColor", new Color(0.16f, 0.22f, 0.38f, 0.18f));
            }

            Transform parent = bindings != null && bindings.dynamicEntitiesRoot != null ? bindings.dynamicEntitiesRoot : transform;
            var root = new GameObject("LowPolyClouds_Sky").transform;
            root.SetParent(parent, false);
            var shadowRoot = new GameObject("LowPolyCloudShadows_Ground").transform;
            shadowRoot.SetParent(parent, false);

            _pixelClouds = new Transform[PixelCloudCount];
            _pixelCloudFilters = new MeshFilter[PixelCloudCount];
            _cloudFakeShadows = new Transform[PixelCloudCount];
            _cloudShadowFilters = new MeshFilter[PixelCloudCount];
            _cloudSpeeds = new float[PixelCloudCount];

            Vector3[] startPos =
            {
                new Vector3(-14f, 8.4f,  21f),
                new Vector3(  3f, 7.8f,  14f),
                new Vector3( 15f, 8.8f,   5f),
                new Vector3( -7f, 8.1f,  -3f),
                new Vector3( 10f, 8.3f, -15f),
                new Vector3(-16f, 7.9f, -24f),
            };
            float[] speeds = { 1.15f, 0.92f, 1.28f, 1.04f, 1.18f, 0.88f };

            for (int i = 0; i < PixelCloudCount; i++)
            {
                int variant = UnityEngine.Random.Range(0, 3);
                float scaleMul = UnityEngine.Random.Range(0.62f, 0.82f);

                var cg = new GameObject($"LowPolyCloud_{i}");
                cg.transform.SetParent(root, false);
                cg.transform.position = startPos[i];
                cg.transform.localScale = Vector3.one * scaleMul;
                var cf = cg.AddComponent<MeshFilter>();
                cf.sharedMesh = _cloudVariantMeshes[variant];
                var cmr = cg.AddComponent<MeshRenderer>();
                cmr.sharedMaterial = _pixelCloudMat;
                cmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                cmr.receiveShadows = false;

                var sg = new GameObject($"LowPolyCloudShadow_{i}");
                sg.transform.SetParent(shadowRoot, false);
                sg.transform.localScale = Vector3.one * scaleMul;
                var sf = sg.AddComponent<MeshFilter>();
                sf.sharedMesh = _cloudShadowVariantMeshes[variant];
                var smr = sg.AddComponent<MeshRenderer>();
                smr.sharedMaterial = _cloudShadowMat;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                smr.receiveShadows = false;

                _cloudSpeeds[i] = speeds[i];
                _pixelClouds[i] = cg.transform;
                _pixelCloudFilters[i] = cf;
                _cloudFakeShadows[i] = sg.transform;
                _cloudShadowFilters[i] = sf;
            }
        }

        private void UpdatePixelClouds(float dt)
        {
            EnsurePixelClouds();
            if (_pixelClouds == null) return;
            const float shadowOffsetX = 2.1f;
            const float shadowOffsetZ = -2.7f;
            bool night = IsNightTime();
            for (int i = 0; i < PixelCloudCount; i++)
            {
                var c = _pixelClouds[i];
                if (c == null) continue;
                Vector3 p = c.position;
                p.x += _cloudSpeeds[i] * dt;
                if (p.x > 26f)
                {
                    p.x = -26f;
                    int nextVar = UnityEngine.Random.Range(0, 3);
                    float nextScale = UnityEngine.Random.Range(0.60f, 0.84f);
                    c.localScale = Vector3.one * nextScale;
                    if (_pixelCloudFilters[i] != null) _pixelCloudFilters[i].sharedMesh = _cloudVariantMeshes[nextVar];
                    if (_cloudFakeShadows[i] != null) _cloudFakeShadows[i].localScale = Vector3.one * nextScale;
                    if (_cloudShadowFilters[i] != null) _cloudShadowFilters[i].sharedMesh = _cloudShadowVariantMeshes[nextVar];
                }
                c.position = p;
                if (_cloudFakeShadows != null && i < _cloudFakeShadows.Length && _cloudFakeShadows[i] != null)
                    _cloudFakeShadows[i].position = new Vector3(p.x + shadowOffsetX, 0.058f, p.z + shadowOffsetZ);
            }
            if (_pixelCloudMat != null && _pixelCloudMat.HasProperty("_BaseColor"))
                _pixelCloudMat.SetColor("_BaseColor", night ? new Color(0.58f, 0.68f, 0.88f, 0.36f) : new Color(1.0f, 0.99f, 0.96f, 0.56f));
            if (_cloudShadowMat != null && _cloudShadowMat.HasProperty("_BaseColor"))
                _cloudShadowMat.SetColor("_BaseColor", night ? new Color(0.10f, 0.14f, 0.28f, 0.10f) : new Color(0.16f, 0.22f, 0.38f, 0.18f));
        }

        // ---- ③ 数据驱动车斗草堆（池化 token，1:1 绑定 FeederCarriedGrass）+ 落袋弹跳动画 ----
        private struct PopAnim { public Transform t; public float k; public Vector3 baseScale; }
        private readonly List<PopAnim> _popAnims = new List<PopAnim>(8);
        private Transform[] _truckGrassTokens;
        private const int TruckGrassTokenMax = 24;

        /// <summary>容器落袋弹跳：目标物被扔进时轻微回弹（复用列表去重置）。</summary>
        private void BounceVisual(Transform t)
        {
            if (t == null) return;
            for (int i = 0; i < _popAnims.Count; i++)
            {
                if (_popAnims[i].t == t) { _popAnims[i] = new PopAnim { t = t, k = 0f, baseScale = _popAnims[i].baseScale }; return; }
            }
            _popAnims.Add(new PopAnim { t = t, k = 0f, baseScale = t.localScale });
        }

        /// <summary>食槽草料视觉索引（bindings.troughHayVisuals 顺序：0=牛 1=羊 2=鸡）。</summary>
        private static int PenVisualIndex(PenRuntime pen) => pen.key == "cow" ? 0 : (pen.key == "sheep" ? 1 : 2);

        private void BounceTroughHay(int visIdx)
        {
            if (bindings != null && bindings.troughHayVisuals != null && visIdx < bindings.troughHayVisuals.Length)
                BounceVisual(bindings.troughHayVisuals[visIdx]);
        }

        private void BounceMachinePallet(MachineRuntime m)
        {
            int mi = Machines.IndexOf(m);
            if (mi < 0) return;
            Transform[] slots = _outputPalletSlots != null && mi < _outputPalletSlots.Length ? _outputPalletSlots[mi] : null;
            if (slots != null && slots.Length > 0)
            {
                int shown = RanchGameplayRules.GetVisibleStackCount(m.outBuf, slots.Length);
                if (shown > 0 && slots[shown - 1] != null) { BounceVisual(slots[shown - 1]); return; }
            }
            BounceVisual(m.pileVisual);
        }

        private void TickPopAnims(float dt)
        {
            for (int i = _popAnims.Count - 1; i >= 0; i--)
            {
                var p = _popAnims[i];
                if (p.t == null) { _popAnims.RemoveAt(i); continue; }
                p.k += dt / 0.28f;
                if (p.k >= 1f)
                {
                    p.t.localScale = p.baseScale;
                    _popAnims.RemoveAt(i);
                }
                else
                {
                    float s = 1f + 0.28f * Mathf.Sin(p.k * Mathf.PI);
                    p.t.localScale = p.baseScale * s;
                    _popAnims[i] = p;
                }
            }
        }

        /// <summary>车斗草堆 token 池：4 件一层（2×2）向上叠，锚定场景里 half/full 草堆的局部位（不动场景，仅隐藏旧假草堆）。</summary>
        private void EnsureTruckGrassTokens()
        {
            if (_truckGrassTokens != null) return;
            var truck = bindings != null ? bindings.feederTruckVisual : null;
            _truckGrassTokens = new Transform[TruckGrassTokenMax];
            if (truck == null) return;
            Vector3 anchor = new Vector3(0f, 0.80f, 0f);
            if (bindings.feederTruckGrassTiers != null && bindings.feederTruckGrassTiers.Length > 1 && bindings.feederTruckGrassTiers[1] != null)
                anchor = bindings.feederTruckGrassTiers[1].localPosition;
            Color grassGreen = new Color(0.42f, 0.78f, 0.26f);
            for (int i = 0; i < TruckGrassTokenMax; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = $"TruckGrass_{i}";
                var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
                var t = go.transform;
                t.SetParent(truck, false);
                int layer = i / 4, slot = i % 4;
                t.localPosition = anchor + new Vector3((slot % 2 == 0 ? -0.21f : 0.21f), 0.11f + layer * 0.21f, (slot / 2 == 0 ? -0.24f : 0.24f));
                t.localRotation = Quaternion.Euler(0f, (i * 37) % 25 - 12f, 0f);
                t.localScale = new Vector3(0.34f, 0.20f, 0.38f);
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    int key = ((int)(grassGreen.r * 255f) << 16) | ((int)(grassGreen.g * 255f) << 8) | (int)(grassGreen.b * 255f);
                    if (!_tokenMatPool.TryGetValue(key, out Material mat) || mat == null)
                    {
                        Shader s = Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("Universal Render Pipeline/Lit");
                        if (s != null)
                        {
                            mat = new Material(s) { enableInstancing = true };
                            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", grassGreen);
                            _tokenMatPool[key] = mat;
                        }
                    }
                    if (mat != null) mr.sharedMaterial = mat;
                }
                go.SetActive(false);
                _truckGrassTokens[i] = t;
            }
        }

        private Transform SpawnPrimitiveToken(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Color color)
        {
            Transform parent = bindings?.dynamicEntitiesRoot != null ? bindings.dynamicEntitiesRoot : transform;
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                CozyOutlineUnifier.ApplyToSingle(mr);
                int key = ((int)(color.r * 255f) << 16) | ((int)(color.g * 255f) << 8) | (int)(color.b * 255f);
                if (!_tokenMatPool.TryGetValue(key, out Material mat) || mat == null)
                {
                    Shader s = Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("Universal Render Pipeline/Lit");
                    if (s != null)
                    {
                        mat = new Material(s) { enableInstancing = true };
                        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                        _tokenMatPool[key] = mat;
                    }
                }
                if (mat != null) mr.sharedMaterial = mat;
            }
            return go.transform;
        }
    }
}
