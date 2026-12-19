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
        public Transform woolShell;
        public Vector3 woolBaseScale;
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
        public Transform pileVisual;
    }

    public class ShelfRuntime
    {
        public int id;
        public Vector3 pos;
        public int unlockCost;
        public bool unlocked;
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
        public string speechText;
        public float speechTimer;
        public Transform visual;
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
        public float waitTimer;
        public bool angry;
        public bool checkedEnv;
        public bool isTourist;
        public int queueSlotIdx = -1; // 分配后锁定的排队槽位序号，防止排队中来回换位
        public bool queueWaitRetried; // 队列已满时仅重试一次，避免无限等待
        public Transform visual;
        public Transform carryVisual; // 买到商品后捧在顾客双手前方的真实模型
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
        public float stealCd;
        public Transform visual;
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
        public System.Action<int> onLanded; // (已落袋序号 0..) => 目标数据 +1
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
        // Legacy serialized field: retained for save compatibility, but every plot is always unlocked.
        public readonly bool[] PlotsUnlocked = { true, true, true, true };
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

        public int GetEnvironmentScore()
        {
            int maxS = SSOT.shop_and_events.shop_environment?.max_score ?? 100;
            int pen = SSOT.shop_and_events.shop_environment?.penalty_per_trash ?? 12;
            return Mathf.Max(0, maxS - ShopTrash.Count * pen);
        }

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
            if (pen == null) return;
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
            SyncPenFenceCollidersToVisuals(rig);

            // 任务三保底：新等级南门自动拥有 InteractiveSwingDoor（正常已由 Start 的 EnsureSwingDoors 全量挂载）
            Transform activeGate = FindActiveSouthGate(rig, pen.level + 1);
            if (activeGate != null && activeGate.GetComponent<InteractiveSwingDoor>() == null)
                activeGate.gameObject.AddComponent<InteractiveSwingDoor>().Configure(2.2f, 90f);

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
            Gold = SSOT.time_and_progression.starting_gold; Diamonds = 0;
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
            RanchGameplayRules.UnlockAllGrassPlots(PlotsUnlocked);

            foreach (var pen in Pens)
            {
                pen.unlocked = pen.cfg.unlock_cost == 0;
                pen.level = 0; pen.troughLv = 0; pen.troughGrass = pen.unlocked ? 16f : 0f; pen.qtyLv = 1;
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
                Passersby.Add(new PasserbyRuntime { type = "walk", riders = 1, speed = 1.35f, pos = wp, dir = dir, visual = wVis });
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
            RefreshActivePads();
            SyncPadVisuals();
            OnUiDirty?.Invoke();
        }

        // ---- Save / Load Serialization ----
        public RanchSaveData BuildSaveData()
        {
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

            Gold = Mathf.Max(0, d.gold); Diamonds = Mathf.Max(0, d.diamonds);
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
            // Migrate legacy saves in-place: plot locks no longer participate in gameplay.
            RanchGameplayRules.UnlockAllGrassPlots(PlotsUnlocked);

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

            TeleportPlayer(new Vector3(Mathf.Clamp(d.playerX, -14f, 14f), 0.04f, Mathf.Clamp(d.playerZ, -21f, 25f)));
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
            for (int t = 0; t < d.shopTrashCount; t++) SpawnShopTrash(RanchCoords.PxToWorld(UnityEngine.Random.Range(140f, 650f), UnityEngine.Random.Range(1420f, 1640f), 0.05f));

            LastSavedAt = d.savedAtText ?? "";
            SeedInitialStreetCars();
            bindings?.grassSystem?.InitializeFromSSOT(SSOT, PlotsUnlocked, GrassLv);
            SyncSceneFacilityVisibility();
            RefreshActivePads();
            SyncPadVisuals();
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
                new ChapterQuestDef { id="c1_mow", ch=1, step="1/4", chName="牧场开张", text="走进草场1割满 8 份鲜草", gold=50,
                    progressFn = m => new Vector2Int(Mathf.Min(8, Mathf.Max(m.PlayerGrass, m.LifetimeMowed)), 8),
                    targetFn = m => RanchCoords.PxToWorld(660f, 942f, 0f) },
                new ChapterQuestDef { id="c1_egg", ch=1, step="2/4", chName="牧场开张", text="喂蛋鸡并拾取 2 颗鸡蛋", gold=60,
                    progressFn = m => {
                        int onShelf = 0;
                        foreach (var s in m.Shelves) foreach (var it in s.items) if (it == ProductType.Egg) onShelf++;
                        return new Vector2Int(Mathf.Min(2, m.PlayerBag[(int)ProductType.Egg] + m.LifetimeSold[(int)ProductType.Egg] + onShelf), 2);
                    },
                    targetFn = m => { var ch = m.GetPen("chicken"); return ch.groundEggs.Count > 0 ? ch.groundEggs[0].pos : ch.troughPos; } },
                new ChapterQuestDef { id="c1_sell", ch=1, step="3/4", chName="牧场开张", text="上架鸡蛋并在收银台赚取首笔营收", gold=90,
                    progressFn = m => new Vector2Int(m.BestDailyRevenue > 0 || m.DailyRevenue > 0 ? 1 : 0, 1),
                    targetFn = m => m.PlayerBag[(int)ProductType.Egg] > 0 ? m.Shelves[0].pos : RanchCoords.PxToWorld(735f, 1495f, 0f) },
                new ChapterQuestDef { id="c1_chick3", ch=1, step="4/4", chName="牧场开张", text="蛋鸡养到 3 只并开启 2 号货架", gold=140, promoteStar=2,
                    progressFn = m => { var ch = m.GetPen("chicken"); return new Vector2Int((ch.animals.Count >= 3 ? 1 : 0) + (m.Shelves[1].unlocked ? 1 : 0), 2); },
                    targetFn = m => { var ch = m.GetPen("chicken"); return ch.animals.Count < 3 ? ch.managePadPos : m.Shelves[1].pos; } },

                // Ch.2 ★2 暖阳鸡蛋铺
                new ChapterQuestDef { id="c2_bakery", ch=2, step="1/4", chName="烘焙起步", text="蛋鸡场右侧踩圈建造烘焙坊", gold=120,
                    progressFn = m => new Vector2Int(m.GetMachine("bakery").unlocked ? 1 : 0, 1),
                    targetFn = m => m.GetMachine("bakery").pos },
                new ChapterQuestDef { id="c2_cake", ch=2, step="2/4", chName="烘焙起步", text="制作并售出 4 个蛋糕", gold=180,
                    progressFn = m => new Vector2Int(Mathf.Min(4, m.LifetimeSold[(int)ProductType.Cake]), 4),
                    targetFn = m => m.GetMachine("bakery").pos },
                new ChapterQuestDef { id="c2_harvest_all", ch=2, step="3/4", chName="烘焙起步", text="在四象限草场累计收割 40 份鲜草", gold=160,
                    progressFn = m => new Vector2Int(Mathf.Min(40, m.LifetimeMowed), 40),
                    targetFn = m => RanchCoords.PxToWorld(RanchCoords.CentralAxisPx, 1578f, 0f) },
                new ChapterQuestDef { id="c2_mower2", ch=2, step="4/4", chName="烘焙起步", text="在车库将收割机进化至 T2", gold=240, gem=1, promoteStar=3,
                    progressFn = m => new Vector2Int(Mathf.Min(2, m.GetMowerTier()), 2),
                    targetFn = m => RanchCoords.PxToWorld(960f, 945f, 0f) },

                // Ch.3 ★3 繁忙直营店
                new ChapterQuestDef { id="c3_cashier", ch=3, step="1/4", chName="雇员减负", text="雇佣 1 名收银员自动收银", gold=200,
                    progressFn = m => new Vector2Int(Mathf.Min(1, m.GetHelperGroup("cashier").count), 1),
                    targetFn = m => RanchCoords.PxToWorld(690f, 1760f, 0f) },
                new ChapterQuestDef { id="c3_mower", ch=3, step="2/4", chName="雇员减负", text="雇佣 1 名割草工自动割草喂槽", gold=220,
                    progressFn = m => new Vector2Int(Mathf.Min(1, m.GetHelperGroup("mower").count), 1),
                    targetFn = m => RanchCoords.PxToWorld(135f, 645f, 0f) },
                new ChapterQuestDef { id="c3_cap", ch=3, step="3/4", chName="雇员减负", text="商店排队容量扩容至 10 人", gold=260,
                    progressFn = m => new Vector2Int(m.ShopCapLv >= 2 ? 1 : 0, 1),
                    targetFn = m => RanchCoords.PxToWorld(815f, 1425f, 0f) },
                new ChapterQuestDef { id="c3_rev3k", ch=3, step="4/4", chName="雇员减负", text="最高日营业额突破 3,000 G", gold=350, gem=3, promoteStar=4,
                    progressFn = m => new Vector2Int(Mathf.Min(3000, m.BestDailyRevenue), 3000),
                    targetFn = m => RanchCoords.PxToWorld(460f, 1910f, 0f) },

                // Ch.4 ★4 绵羊织布庄
                new ChapterQuestDef { id="c4_sheep", ch=4, step="1/4", chName="绵羊织布", text="解锁绵羊场拓展中阶产线", gold=300,
                    progressFn = m => new Vector2Int(m.GetPen("sheep").unlocked ? 1 : 0, 1),
                    targetFn = m => m.GetPen("sheep").centerPos },
                new ChapterQuestDef { id="c4_loom", ch=4, step="2/4", chName="绵羊织布", text="地面踩圈建造织布机", gold=350,
                    progressFn = m => new Vector2Int(m.GetMachine("loom").unlocked ? 1 : 0, 1),
                    targetFn = m => m.GetMachine("loom").pos },
                new ChapterQuestDef { id="c4_grass3", ch=4, step="3/4", chName="绵羊织布", text="草质升级亭升至 Lv.3 紫花苜蓿", gold=400, gem=2,
                    progressFn = m => new Vector2Int(Mathf.Min(3, m.GrassLv), 3),
                    targetFn = m => RanchCoords.PxToWorld(135f, 520f, 0f) },
                new ChapterQuestDef { id="c4_truck", ch=4, step="4/4", chName="绵羊织布", text="完成 1 笔批发采购车定向收购单", gold=500, gem=5, promoteStar=5,
                    progressFn = m => new Vector2Int(Mathf.Min(1, m.LifetimeTruckOrders), 1),
                    targetFn = m => RanchCoords.PxToWorld(955f, 1555f, 0f) },

                // Ch.5 ★5 黄金奶酪庄园
                new ChapterQuestDef { id="c5_cow", ch=5, step="1/3", chName="奶牛冲刺", text="解锁奶牛场并建造奶酪坊", gold=600, gem=4,
                    progressFn = m => new Vector2Int((m.GetPen("cow").unlocked ? 1 : 0) + (m.GetMachine("cheese_maker").unlocked ? 1 : 0), 2),
                    targetFn = m => m.GetPen("cow").unlocked ? m.GetMachine("cheese_maker").pos : m.GetPen("cow").centerPos },
                new ChapterQuestDef { id="c5_staff", ch=5, step="2/3", chName="奶牛冲刺", text="雇佣牧场兽医与保洁保安各 1 人", gold=600, gem=5,
                    progressFn = m => new Vector2Int((m.GetHelperGroup("vet").count >= 1 ? 1 : 0) + (m.GetHelperGroup("security").count >= 1 ? 1 : 0), 2),
                    targetFn = m => m.GetHelperGroup("vet").count < 1 ? RanchCoords.PxToWorld(135f, 365f, 0f) : RanchCoords.PxToWorld(150f, 1760f, 0f) },
                new ChapterQuestDef { id="c5_shop15", ch=5, step="3/3", chName="奶牛冲刺", text="商店排队容量扩容至 15 人 (Lv.4)", gold=800, gem=6,
                    progressFn = m => new Vector2Int(Mathf.Min(4, m.ShopCapLv), 4),
                    targetFn = m => RanchCoords.PxToWorld(815f, 1425f, 0f) },

                // Ch.6 终章
                new ChapterQuestDef { id="c6_stage2", ch=6, step="终章", chName="决战风车花田", text="完成度 ≥75% 且 最高日营 ≥18,000G", gold=2000, gem=15,
                    progressFn = m => new Vector2Int(m.Stage2Unlocked ? 1 : 0, 1),
                    targetFn = m => RanchCoords.PxToWorld(1045f, 175f, 0f) }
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

        public int DepositBagToWarehouse()
        {
            int moved = 0;
            for (int i = 0; i < ProductMeta.Count; i++)
            {
                while (PlayerBag[i] > 0 && GetWarehouseTotal() < WarehouseCap)
                {
                    PlayerBag[i]--; WarehouseItems[i]++; moved++;
                }
            }
            if (moved > 0) OnUiDirty?.Invoke();
            return moved;
        }

        public int WithdrawFromWarehouse(ProductType pt)
        {
            int idx = (int)pt;
            int take = Mathf.Min(GetMaxCargoBag() - GetTotalBagCount(), WarehouseItems[idx]);
            if (take <= 0) return 0;
            WarehouseItems[idx] -= take;
            PlayerBag[idx] += take;
            OnUiDirty?.Invoke();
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
            if (slotKey == "tour_bus")
            {
                float h = GetDayProgressHour();
                if (h < 8f || h > 18f) { ShowToast("🚌 旅游团大巴仅限白天 08:00–18:00 召唤！"); _padCds["ad_tour_bus"] = 3f; return; }
            }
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
                    if (_busVisual == null) _busVisual = SpawnSimpleVisual("TouristBus", bindings?.prefabPickup, _busPos, 4.4f, 90f, new Color(1f, 0.62f, 0.12f));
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
            Transform woolTf = (pen.key == "sheep" && vis != null) ? vis.Find("SheepWoolShell") : null;
            pen.animals.Add(new AnimalRuntime
            {
                pos = p, targetPos = p, yawDeg = UnityEngine.Random.Range(0f, 360f),
                sickTimer = UnityEngine.Random.Range(SSOT.pens.sick_interval_sec[0], SSOT.pens.sick_interval_sec[1]),
                roamTimer = UnityEngine.Random.Range(1f, 3f), visual = vis,
                woolShell = woolTf, woolBaseScale = woolTf != null ? woolTf.localScale : Vector3.one
            });
        }

        private void SpawnGroundEgg(PenRuntime pen, Vector3 pos)
        {
            Transform vis = SpawnPrimitiveToken("GroundEgg", PrimitiveType.Sphere, pos + Vector3.up * 0.10f, new Vector3(0.17f, 0.21f, 0.17f), new Color(1f, 0.96f, 0.84f));
            pen.groundEggs.Add(new WorldToken { pos = pos, prod = ProductType.Egg, visual = vis });
        }

        private void SpawnPoop(PenRuntime pen, Vector3 pos)
        {
            // Compact, muted warm-tan poop so it never overpowers white hens & fluffy sheep
            Transform vis = SpawnPrimitiveToken("AnimalPoop", PrimitiveType.Sphere, pos + Vector3.up * 0.07f, new Vector3(0.20f, 0.13f, 0.20f), new Color(0.58f, 0.45f, 0.32f));
            pen.poops.Add(new WorldToken { pos = pos, visual = vis });
        }

        private void UpdatePensAndAnimals(float dt, bool night)
        {
            var poopCfg = SSOT.pens.poop_system;
            float cleanR = RanchCoords.PxToMeters(poopCfg.player_clean_radius_px);
            float healDur = Mathf.Max(0.5f, SSOT.pens.heal_duration_sec);

            for (int pi = 0; pi < Pens.Count; pi++)
            {
                var pen = Pens[pi];
                if (!pen.unlocked) continue;
                int tCap = pen.cfg.trough_caps[pen.troughLv];

                // Player feeds trough：逐个抛物线飞入（0.06~0.09s/件，落袋才 +1）
                if (PlayerGrass > 0 && FlatDist(PlayerPos, pen.troughPos) < 1.55f && pen.troughGrass < tCap)
                {
                    int give = Mathf.Min(PlayerGrass, Mathf.FloorToInt(tCap - pen.troughGrass));
                    if (give > 0)
                    {
                        PlayerGrass -= give; // 预扣，逐件落袋
                        var targetPen = pen;
                        int penVisIdx = PenVisualIndex(pen);
                        QueueDelivery(GetLiveBasketLaunchPos(ProductType.HayBale), pen.troughPos + Vector3.up * 0.55f, ProductType.HayBale, give,
                            idx => { targetPen.troughGrass += 1; BounceTroughHay(penVisIdx); }, 0.107f, () => GetLiveBasketLaunchPos(ProductType.HayBale));
                        AddPopup(pen.troughPos + Vector3.up * 1.4f, $"+{give}🌿 食槽", new Color(0.72f, 0.96f, 0.52f));
                    }
                }

                // Player picks ground eggs
                if (pen.key == "chicken")
                {
                    for (int i = pen.groundEggs.Count - 1; i >= 0; i--)
                    {
                        if (FlatDist(PlayerPos, pen.groundEggs[i].pos) <= 1.1f && GetTotalBagCount() < GetMaxCargoBag())
                        {
                            var eg = pen.groundEggs[i]; pen.groundEggs.RemoveAt(i);
                            if (eg.visual != null) Destroy(eg.visual.gameObject);
                            PlayerBag[(int)ProductType.Egg]++;
                            AddPopup(eg.pos + Vector3.up * 1.0f, "+1🥚", new Color(1f, 0.96f, 0.72f));
                        }
                    }
                }

                // Player cleans poops on approach
                for (int i = pen.poops.Count - 1; i >= 0; i--)
                {
                    if (FlatDist(PlayerPos, pen.poops[i].pos) <= cleanR)
                    {
                        var po = pen.poops[i]; pen.poops.RemoveAt(i);
                        if (po.visual != null) Destroy(po.visual.gameObject);
                        AddPopup(po.pos + Vector3.up * 0.9f, "🧹 清理粪便", new Color(0.65f, 0.96f, 0.72f));
                    }
                }

                int excessPoop = Mathf.Max(0, pen.poops.Count - (poopCfg.sick_poop_threshold - 1));
                float sickRateMult = 1f + excessPoop * poopCfg.sick_speed_bonus_per_excess_poop;
                float effSickChance = Mathf.Min(poopCfg.max_sick_chance, SSOT.pens.sick_chance + excessPoop * poopCfg.sick_chance_bonus_per_excess_poop);
                int eggCap = pen.cfg.floor_egg_caps != null && pen.cfg.floor_egg_caps.Length > pen.level ? pen.cfg.floor_egg_caps[pen.level] : 99;
                int mealCost = pen.cfg.grass_per_eat; // Fixed meal cost (NOT multiplied by qtyLv!)

                for (int ai = 0; ai < pen.animals.Count; ai++)
                {
                    var a = pen.animals[ai];
                    a.beingHealed = false;

                    // Plan D: Pharmacy removed — direct proximity healing (2.4s progress ring, no pills required; Vet auto-heals!)
                    if (a.state == "sick" && FlatDist(PlayerPos, a.pos) <= 1.45f)
                    {
                        a.beingHealed = true;
                        a.healProgress += dt / healDur;
                        if (a.healProgress >= 1f)
                        {
                            a.state = "hungry"; a.healProgress = 0f; a.beingHealed = false;
                            AddPopup(a.pos + Vector3.up * 1.3f, "💚 治愈完成！", new Color(0.55f, 0.96f, 0.65f));
                        }
                    }

                    // Shear / milk harvest
                    if (a.state == "ready" && FlatDist(PlayerPos, a.pos) <= 1.25f && GetTotalBagCount() < GetMaxCargoBag())
                    {
                        int cnt = Mathf.Min(pen.qtyLv, GetMaxCargoBag() - GetTotalBagCount());
                        PlayerBag[(int)pen.rawProduct] += cnt;
                        a.state = "hungry";
                        AddPopup(a.pos + Vector3.up * 1.3f, $"+{cnt}{ProductMeta.Icons[(int)pen.rawProduct]}", new Color(1f, 0.96f, 0.72f));
                    }

                    if (!night)
                    {
                        bool canSick = (QuestIdx >= 3 || FreeExploreUnlocked) && a.state != "sick" && (pen.key != "chicken" || excessPoop > 0);
                        if (canSick)
                        {
                            a.sickTimer -= dt * sickRateMult;
                            if (a.sickTimer <= 0f)
                            {
                                if (UnityEngine.Random.value < effSickChance)
                                {
                                    a.state = "sick"; a.healProgress = 0f;
                                    PushSideAlert("sick_" + pen.key, "warn", "🤒", $"{pen.name}动物生病了",
                                        excessPoop > 0 ? "粪便堆积致病！靠近直接读条治疗或雇兽医" : "靠近生病动物直接读条治疗，或雇兽医自动巡检！", a.pos, 8f);
                                }
                                a.sickTimer = UnityEngine.Random.Range(SSOT.pens.sick_interval_sec[0], SSOT.pens.sick_interval_sec[1]);
                            }
                        }

                        if (a.state == "hungry")
                        {
                            bool eggFull = pen.key == "chicken" && pen.groundEggs.Count >= eggCap;
                            if (!eggFull && pen.troughGrass >= mealCost)
                            {
                                // The primary trough is fixed on the EAST edge at every expansion level.
                                Vector3 eatPos = pen.troughPos + new Vector3(-0.70f, 0f, 0f);
                                ClampAnimalInsidePen(ref eatPos, pen);
                                if (MoveEntity(ref a.pos, ref a.yawDeg, eatPos, 2.0f, dt, penAnimal: true) < 0.55f)
                                {
                                    pen.troughGrass -= mealCost; a.state = "producing"; a.cd = pen.cfg.prod_cd_sec;
                                }
                            }
                            else RoamAnimal(a, pen, 0.65f, dt);
                        }
                        else if (a.state == "producing")
                        {
                            RoamAnimal(a, pen, 0.85f, dt);
                            a.cd -= dt;
                            if (a.cd <= 0f)
                            {
                                if ((QuestIdx >= 3 || FreeExploreUnlocked) && pen.poops.Count < poopCfg.max_poops_per_pen && UnityEngine.Random.value < poopCfg.poop_chance_on_prod)
                                {
                                    SpawnPoop(pen, a.pos + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), 0f, UnityEngine.Random.Range(-0.5f, 0.5f)));
                                    if (pen.poops.Count == poopCfg.sick_poop_threshold)
                                    {
                                        PushSideAlert("poop_" + pen.key, "info", "💩", $"{pen.name}粪便堆积", $"已达 {pen.poops.Count} 处，生病几率大幅上升！", pen.centerPos, 7f);
                                    }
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
                        else if (a.state == "ready") RoamAnimal(a, pen, 0.45f, dt);
                    }

                    // Hard safety clamp: animals can NEVER escape their pen fence!
                    ClampAnimalInsidePen(ref a.pos, pen);
                    ClampAnimalInsidePen(ref a.targetPos, pen);

                    if (a.visual != null)
                    {
                        // G02/G04 lively procedural idle/walk animation (pecking/hopping for chickens, gentle stride for cow/sheep)
                        float phase = Time.time * (pen.key == "chicken" ? 7.5f : 4.2f) + ai * 1.7f + pi * 0.9f;
                        bool moving = FlatDist(a.pos, a.targetPos) > 0.35f;
                        float hopY = moving ? Mathf.Abs(Mathf.Sin(phase)) * (pen.key == "chicken" ? 0.11f : 0.05f) : 0f;
                        float pitchTilt = moving
                            ? Mathf.Sin(phase) * (pen.key == "chicken" ? 9f : 3.5f)
                            : (pen.key == "chicken" ? Mathf.Max(0f, Mathf.Sin(phase * 0.55f)) * 18f : Mathf.Sin(phase * 0.5f) * 2.5f);
                        float rollTilt = moving ? Mathf.Cos(phase) * (pen.key == "chicken" ? 6f : 3f) : 0f;
                        a.visual.position = new Vector3(a.pos.x, a.pos.y + hopY, a.pos.z);
                        a.visual.rotation = Quaternion.Euler(pitchTilt, a.yawDeg, rollTilt);
                        // Dynamic sheep wool ball scaling: shrinks to 0 immediately when sheared, puffs back up as wool grows!
                        if (a.woolShell != null)
                        {
                            float prodRatio = 1f - Mathf.Clamp01(a.cd / Mathf.Max(0.5f, pen.cfg.prod_cd_sec));
                            float targetWoolRatio = a.state == "ready" ? 1f
                                : (a.state == "producing" ? Mathf.Clamp01(0.25f + 0.75f * prodRatio) : 0f);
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

        // ---- Plan D: 3 East Processing Machines + Dedicated E11 Output Pallets (HayBaler D04 Removed!) ----
        private void UpdateBalerAndMachines(float dt)
        {
            float feedDur = SSOT.time_and_progression.confirm_rings.machine_or_baler_feed_sec;
            BalerOutBuf = 0; BalerHopper = 0;

            // 3 Processing Machines (2->1: Cheese Press, Weaving Loom, Bakery Oven)
            for (int i = 0; i < Machines.Count; i++)
            {
                var m = Machines[i];
                if (!m.unlocked) continue;
                int hCap = m.cfg.hopper_caps[m.level - 1];
                float d = FlatDist(PlayerPos, m.pos);
                float dPile = FlatDist(PlayerPos, m.outPilePos);
                m.overclocked = d < 1.45f;
                if (d < 1.35f && PlayerBag[(int)m.inProd] > 0 && m.inBuf < hCap)
                {
                    // 保持 0.35s 防误触读条作为启动门槛，启动后改为逐个抛物线投料（严禁一次全交）
                    m.dropHold += dt / feedDur;
                    if (m.dropHold >= 1f)
                    {
                        m.dropHold = 0f;
                        int give = Mathf.Min(PlayerBag[(int)m.inProd], hCap - m.inBuf);
                        PlayerBag[(int)m.inProd] -= give; // 预扣，逐件落袋
                        var targetMachine = m;
                        QueueDelivery(GetLiveBasketLaunchPos(m.inProd), m.pos + Vector3.up * 0.9f, m.inProd, give,
                            idx => { targetMachine.inBuf += 1; }, 0.107f, () => GetLiveBasketLaunchPos(m.inProd));
                        AddPopup(m.pos + Vector3.up * 1.6f, $"投料 +{give}{ProductMeta.Icons[(int)m.inProd]}", new Color(1f, 0.88f, 0.5f));
                    }
                }
                else m.dropHold = 0f;

                if ((dPile < 1.35f || d < 1.30f) && m.outBuf > 0 && GetTotalBagCount() < GetMaxCargoBag())
                {
                    int take = Mathf.Min(m.outBuf, GetMaxCargoBag() - GetTotalBagCount());
                    m.outBuf -= take; PlayerBag[(int)m.outProd] += take;
                    AddPopup(m.outPilePos + Vector3.up * 1.2f, $"捡起 +{take}{ProductMeta.Icons[(int)m.outProd]}", new Color(1f, 0.92f, 0.55f));
                }

                bool isWorking = m.inBuf >= m.cfg.input_qty && m.outBuf < m.cfg.output_cap;
                if (isWorking)
                {
                    float spdMult = (1f + (m.level - 1) * SSOT.processing_and_pricing.machine_speed_bonus_per_lv)
                        * (m.overclocked ? SSOT.processing_and_pricing.player_overclock_mult : 1f);
                    m.timer += dt * spdMult;
                    if (m.timer >= m.cfg.base_process_sec)
                    {
                        m.timer = 0f; m.inBuf -= m.cfg.input_qty; m.outBuf++;
                        var doneMachine = m;
                        SpawnFlyingDrop(m.pos + Vector3.up * 0.9f, m.outPilePos, m.outProd,
                            onArrive: () => BounceMachinePallet(doneMachine));
                    }
                }
                else if (m.inBuf < m.cfg.input_qty) m.timer = 0f;
                if (bindings != null && bindings.workshopMachineAnimators != null && i < bindings.workshopMachineAnimators.Length && bindings.workshopMachineAnimators[i] != null)
                {
                    bindings.workshopMachineAnimators[i].SetWorking(isWorking);
                }
            }
        }

        private void SpawnFlyingDrop(Vector3 start, Vector3 end, ProductType prod, System.Action onArrive = null, bool exactEnd = false)
        {
            Transform vis = SpawnPrimitiveToken("FlyingDrop", PrimitiveType.Cube, start, Vector3.one * 0.34f, ProductMeta.Colors[(int)prod]);
            ConfigureProductTokenVisual(vis, prod); // 匹配真实品类形状与色板（鸡蛋/鲜草/鲜奶/蛋糕/毛衣/奶酪/羊毛），不再是白色方块！
            FlyingDrops.Add(new FlyingDropRuntime
            {
                startPos = start,
                endPos = exactEnd ? end : (end + new Vector3(UnityEngine.Random.Range(-0.22f, 0.22f), 0.18f, UnityEngine.Random.Range(-0.22f, 0.22f))),
                t = 0f, dur = 0.63f, visual = vis, onArrive = onArrive // slowed 30% (0.44 / 0.70 ≈ 0.63s)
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
                if (PlayerInMower && _mowerGrassTokens != null && _mowerGrassStackRoot != null && _mowerGrassStackRoot.gameObject.activeSelf)
                {
                    for (int i = _mowerGrassTokens.Length - 1; i >= 0; i--)
                        if (_mowerGrassTokens[i] != null && _mowerGrassTokens[i].gameObject.activeSelf)
                            return _mowerGrassTokens[i].position;
                    return _mowerGrassStackRoot.position;
                }
                if (!PlayerInMower && _handGrassTokens != null && _handGrassStackRoot != null && _handGrassStackRoot.gameObject.activeSelf)
                {
                    for (int i = _handGrassTokens.Length - 1; i >= 0; i--)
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
                return _backCrateStackRoot.position + Vector3.up * 0.15f;
            }
            if (bindings != null && bindings.playerBackDrawerRoot != null && bindings.playerBackDrawerRoot.gameObject.activeInHierarchy)
                return bindings.playerBackDrawerRoot.position + Vector3.up * 0.25f;
            return PlayerCarryTopPos();
        }

        private Vector3 GetLiveBayGrassLaunchPos(Vector3 fallback)
        {
            if (_bayGrassTokens != null && _bayGrassStackRoot != null && _bayGrassStackRoot.gameObject.activeSelf)
            {
                for (int i = _bayGrassTokens.Length - 1; i >= 0; i--)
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

        /// <summary>提交入口：预扣源数据，逐件抛物线从实时起点飞入各自目标空位，落袋时才 +1（速度已整体放慢 30%）。</summary>
        public void QueueDelivery(Vector3 from, Vector3 to, ProductType prod, int count, System.Action<int> onLanded, float interval = 0.107f, System.Func<Vector3> fromGetter = null, System.Func<int, Vector3> toGetter = null)
        {
            if (count <= 0) return;
            _deliveryStreams.Add(new DeliveryStreamRuntime
            {
                from = from, to = to, prod = prod, remaining = count,
                interval = Mathf.Clamp(interval * 1.43f, 0.10f, 0.30f), timer = 0.03f,
                fromGetter = fromGetter, toGetter = toGetter,
                onLanded = onLanded
            });
        }

        private void TickDeliveryStreams(float dt)
        {
            for (int i = _deliveryStreams.Count - 1; i >= 0; i--)
            {
                var s = _deliveryStreams[i];
                s.timer -= dt;
                if (s.timer <= 0f && s.remaining > 0)
                {
                    s.remaining--;
                    var stream = s;
                    int sendIdx = stream.sent++;
                    Vector3 liveStart = stream.fromGetter != null ? stream.fromGetter() : stream.from;
                    Vector3 liveEnd = stream.toGetter != null ? stream.toGetter(sendIdx) : stream.to;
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
                    Vector3 p = Vector3.Lerp(fd.startPos, fd.endPos, fd.t);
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
                int goldPay = Mathf.RoundToInt(totalVal * (isComplete ? TruckOrder.goldMult : 1f));
                Gold += goldPay;
                RecordSale(null, 0, goldPay);
                Diamonds += gems; DailyDiamonds += gems;
                if (isComplete) LifetimeTruckOrders++;
                TruckDoubleNext = false; TruckTodayCount++;
                SaveAutoNow();
                Vector3 dropPos = RanchCoords.PxToWorld(955f, 1555f, 1.8f);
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
                if (FlatDist(PlayerPos, s.pos) < 1.45f)
                {
                    int shelfIdx = i;
                    var targetShelf = s;
                    int pending = (shelfIdx < _shelfPendingIncoming.Length) ? _shelfPendingIncoming[shelfIdx] : 0;
                    int room = shelfCap - (s.items.Count + pending);
                    if (room > 0)
                    {
                        for (int k = 0; k < stockOrder.Length && room > 0; k++)
                        {
                            ProductType pt = stockOrder[k];
                            int pIdx = (int)pt;
                            int send = Mathf.Min(PlayerBag[pIdx], room);
                            if (send <= 0) continue;
                            PlayerBag[pIdx] -= send;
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
                                }, 0.107f, () => GetLiveBasketLaunchPos(pt),
                                sendIdx => GetShelfSlotWorldPos(shelfIdx, slotStart + sendIdx, fallbackShelfTop));
                        }
                    }
                }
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
                if (FlatDist(PlayerPos, dropPos) < 1.55f)
                {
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
                                }, 0.107f, () => GetLiveBasketLaunchPos(l.prod));
                            AddPopup(dropPos + Vector3.up * 1.4f, $"📦 装车 +{take}{ProductMeta.Icons[prodIdx]}", new Color(0.6f, 0.94f, 1f));
                        }
                    }
                }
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

            // 1. Unlimited fresh grass deposit at P07 Grass Loading Bay（逐个抛物线装车，落袋才入库存）
            if (PlayerGrass > 0 && FlatDist(PlayerPos, loadPadPos) < 1.65f)
            {
                int dep = PlayerGrass;
                PlayerGrass = 0; // 预扣，逐件落袋
                QueueDelivery(GetLiveBasketLaunchPos(ProductType.HayBale), loadPos + Vector3.up * 0.55f, ProductType.HayBale, dep,
                    idx => { FeederGrassStock += 1; }, 0.107f, () => GetLiveBasketLaunchPos(ProductType.HayBale));
                AddPopup(loadPos + Vector3.up * 1.5f, $"🚚 装草 +{dep}🌿", new Color(0.55f, 0.96f, 0.45f));
            }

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
                            FeederGrassStock -= take;
                            _feederLoadingPending = take;
                            _feederFeedStep = 0;
                            _feederFeedUnloading = false;
                            _feederFeedPending = 0;
                            Vector3 bayFallback = GetGrassBayAnchorPos(loadPadPos) + Vector3.up * 0.45f;
                            QueueDelivery(bayFallback, FeederPos + Vector3.up * 0.95f, ProductType.HayBale, take,
                                idx =>
                                {
                                    FeederCarriedGrass += 1;
                                    _feederLoadingPending = Mathf.Max(0, _feederLoadingPending - 1);
                                }, 0.14f, () => GetLiveBayGrassLaunchPos(bayFallback));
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
                                _feederFeedUnloading = true;
                                _feederFeedPending = give;
                                FeederCarriedGrass = Mathf.Max(0, FeederCarriedGrass - give);
                                var targetPen = pen;
                                int penVisIdx = PenVisualIndex(pen);
                                QueueDelivery(GetLiveTruckGrassLaunchPos(), pen.troughPos + Vector3.up * 0.6f, ProductType.HayBale, give,
                                    idx =>
                                    {
                                        targetPen.troughGrass += 1;
                                        BounceTroughHay(penVisIdx);
                                        _feederFeedPending = Mathf.Max(0, _feederFeedPending - 1);
                                    }, 0.107f, GetLiveTruckGrassLaunchPos);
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

            // ② 割到的鲜草堆：开车时堆在割草机后方往上叠；下车时捧在玩家双手前方！
            EnsurePlayerAndMowerGrassStacks();
            int grassShown = RanchGameplayRules.GetVisibleStackCount(PlayerGrass, 12);
            if (_mowerGrassStackRoot != null)
            {
                SetVisualActive(_mowerGrassStackRoot, PlayerInMower && grassShown > 0);
                if (PlayerInMower && _mowerGrassTokens != null)
                {
                    for (int i = 0; i < _mowerGrassTokens.Length; i++)
                        SetVisualActive(_mowerGrassTokens[i], i < grassShown);
                }
            }
            if (_handGrassStackRoot != null)
            {
                SetVisualActive(_handGrassStackRoot, !PlayerInMower && grassShown > 0);
                if (!PlayerInMower && _handGrassTokens != null)
                {
                    for (int i = 0; i < _handGrassTokens.Length; i++)
                    {
                        var t = _handGrassTokens[i];
                        SetVisualActive(t, i < grassShown);
                        if (i >= grassShown || t == null) continue;
                        float ph = Time.time * 6.0f + i * 1.15f;
                        float layerFactor = 1f + (i / 2) * 0.25f;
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

        private Vector3 _swayLastPos;
        private float _swaySpeed;
        private Transform _mowerGrassStackRoot;
        private Transform[] _mowerGrassTokens;
        private Transform _handGrassStackRoot;
        private Transform[] _handGrassTokens;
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
        private Transform[] _bayGrassTokens;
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
                _bayGrassTokens = new Transform[16];
                Material mat = GetOrCreateTokenMat(new Color(0.42f, 0.78f, 0.26f));
                CachePrimitiveMeshes();
                for (int i = 0; i < 16; i++)
                {
                    var go = new GameObject($"BayGrass_{i}");
                    go.transform.SetParent(_bayGrassStackRoot, false);
                    int layer = i / 4, slot = i % 4;
                    go.transform.localPosition = new Vector3((slot % 2 == 0 ? -0.24f : 0.24f), 0.12f + layer * 0.21f, (slot / 2 == 0 ? -0.22f : 0.22f));
                    go.transform.localRotation = Quaternion.Euler(0f, (i * 23) % 16 - 8f, 0f);
                    go.transform.localScale = new Vector3(0.40f, 0.20f, 0.34f);
                    go.AddComponent<MeshFilter>().sharedMesh = _primCubeMesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (mat != null) mr.sharedMaterial = mat;
                    go.SetActive(false);
                    _bayGrassTokens[i] = go.transform;
                }
            }

            int shown = Mathf.Clamp(FeederGrassStock > 0 ? RanchGameplayRules.GetVisibleStackCount(FeederGrassStock, 16) : 0, 0, 16);
            SetVisualActive(_bayGrassStackRoot, shown > 0);
            if (_bayGrassTokens != null)
            {
                for (int i = 0; i < _bayGrassTokens.Length; i++)
                    SetVisualActive(_bayGrassTokens[i], i < shown);
            }
        }

        private void EnsureBackCrateStackVisual()
        {
            if (_backCrateStackRoot != null || bindings == null || bindings.playerBackDrawerRoot == null) return;
            var rootGo = new GameObject("BackCrateDividedStack");
            rootGo.transform.SetParent(bindings.playerBackDrawerRoot, false);
            rootGo.transform.localPosition = Vector3.zero;
            _backCrateStackRoot = rootGo.transform;

            CachePrimitiveMeshes();
            _backCrateTokens = new Transform[16];
            for (int i = 0; i < 16; i++)
            {
                var go = new GameObject($"CrateItem_{i}");
                go.transform.SetParent(_backCrateStackRoot, false);
                int layer = i / 4, slot = i % 4;
                go.transform.localPosition = new Vector3((slot % 2 == 0 ? -0.15f : 0.15f), 0.11f + layer * 0.26f, (slot / 2 == 0 ? -0.13f : 0.13f));
                go.AddComponent<MeshFilter>().sharedMesh = _primCubeMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.SetActive(false);
                _backCrateTokens[i] = go.transform;
            }

            // 3 层水平木质隔板（每 4 件一层之间隔开）
            Material woodMat = GetOrCreateTokenMat(new Color(0.62f, 0.42f, 0.22f));
            _backCrateDividers = new Transform[3];
            for (int d = 0; d < 3; d++)
            {
                var div = new GameObject($"CrateDivider_{d}");
                div.transform.SetParent(_backCrateStackRoot, false);
                div.transform.localPosition = new Vector3(0f, 0.24f + d * 0.26f, 0f);
                div.transform.localScale = new Vector3(0.66f, 0.035f, 0.56f);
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

        private void ConfigureProductTokenVisual(Transform tok, ProductType prod)
        {
            CachePrimitiveMeshes();
            var mf = tok.GetComponent<MeshFilter>();
            var mr = tok.GetComponent<MeshRenderer>();
            if (mf == null || mr == null) return;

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
            Color grassGreen = new Color(0.42f, 0.78f, 0.26f);
            Material mat = GetOrCreateTokenMat(grassGreen);
            CachePrimitiveMeshes();

            if (_mowerGrassStackRoot == null && bindings.playerMowerVisual != null)
            {
                var rootGo = new GameObject("MowerBackGrassStack");
                rootGo.transform.SetParent(bindings.playerMowerVisual, false);
                rootGo.transform.localPosition = new Vector3(0f, 0.44f, -0.78f); // 割草机后方往上堆
                _mowerGrassStackRoot = rootGo.transform;
                _mowerGrassTokens = new Transform[12];
                for (int i = 0; i < 12; i++)
                {
                    var go = new GameObject($"MowerGrass_{i}");
                    go.transform.SetParent(_mowerGrassStackRoot, false);
                    int layer = i / 4, slot = i % 4;
                    go.transform.localPosition = new Vector3((slot % 2 == 0 ? -0.22f : 0.22f), 0.10f + layer * 0.18f, (slot / 2 == 0 ? -0.18f : 0.18f));
                    go.transform.localRotation = Quaternion.Euler(0f, (i * 29) % 18 - 9f, 0f);
                    go.transform.localScale = new Vector3(0.36f, 0.17f, 0.30f);
                    go.AddComponent<MeshFilter>().sharedMesh = _primCubeMesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (mat != null) mr.sharedMaterial = mat;
                    go.SetActive(false);
                    _mowerGrassTokens[i] = go.transform;
                }
            }

            if (_handGrassStackRoot == null && bindings.playerFootVisual != null)
            {
                var rootGo = new GameObject("PlayerHandsGrassStack");
                rootGo.transform.SetParent(bindings.playerFootVisual, false);
                rootGo.transform.localPosition = new Vector3(0f, 0.56f, 0.46f); // 玩家双手前方捧着
                _handGrassStackRoot = rootGo.transform;
                _handGrassTokens = new Transform[12];
                for (int i = 0; i < 12; i++)
                {
                    var go = new GameObject($"HandGrass_{i}");
                    go.transform.SetParent(_handGrassStackRoot, false);
                    int layer = i / 2, col = i % 2;
                    go.transform.localPosition = new Vector3((col == 0 ? -0.16f : 0.16f), 0.08f + layer * 0.14f, 0f);
                    go.transform.localScale = new Vector3(0.28f, 0.13f, 0.24f);
                    go.AddComponent<MeshFilter>().sharedMesh = _primCubeMesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (mat != null) mr.sharedMaterial = mat;
                    go.SetActive(false);
                    _handGrassTokens[i] = go.transform;
                }
            }
        }

        // ---- 8 Visible 3D Helper Roles ----
        private void SpawnHelperUnit(HelperGroupRuntime grp)
        {
            bool onShift = IsStaffShiftHour();
            Vector3 p = RanchCoords.PxToWorld(460f, 1920f, 0.04f);
            if (onShift)
            {
                if (grp.roleId == "vet") p = RanchCoords.PxToWorld(155f, 365f, 0.04f);
                else if (grp.roleId == "workshop") p = RanchCoords.PxToWorld(1045f, 385f, 0.04f);
                else if (grp.roleId == "cashier") p = RanchCoords.PxToWorld(735f, 1485f, 0.04f);
                else if (grp.roleId == "security") p = RanchCoords.PxToWorld(420f, 1620f, 0.04f);
                else if (grp.roleId.StartsWith("pen_")) p = GetPen(grp.roleId.Substring(4)).centerPos;
                else p = RanchCoords.PxToWorld(462f, 940f, 0.04f);
            }
            GameObject helperPrefab = bindings?.prefabFarmer;
            if (grp.roleId == "vet" && bindings?.prefabHelperVet != null) helperPrefab = bindings.prefabHelperVet;
            else if (grp.roleId == "security" && bindings?.prefabHelperSecurity != null) helperPrefab = bindings.prefabHelperSecurity;
            Transform vis = SpawnSimpleVisual($"Helper_{grp.roleId}", helperPrefab, p, 1.42f, 0f, Color.white);
            if (vis != null) vis.gameObject.SetActive(onShift);
            grp.units.Add(new HelperUnitRuntime { pos = p, phase = onShift ? "idle" : "offDuty", offMap = !onShift, visual = vis });
        }

        private void UpdateHelpersAI(float dt)
        {
            bool onShift = IsStaffShiftHour();
            bool hasShopCust = GetActiveInShopCustomers() > 0;
            int shelfCap = GetShelfCapacity();
            Vector3 exitPos = RanchCoords.PxToWorld(460f, 1940f, 0.04f);

            for (int gi = 0; gi < HelperGroups.Count; gi++)
            {
                var grp = HelperGroups[gi];
                float spd = RanchCoords.PxToMeters(SSOT.helpers.base_speed_px_s * (1f + (grp.speedLv - 1) * SSOT.helpers.speed_bonus_per_lv));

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
                            float yaw = 0f;
                            if (MoveEntity(ref u.pos, ref yaw, exitPos, spd * 1.1f, dt, avoidObstacles: false) < 0.6f)
                            {
                                u.offMap = true; u.carryingGrass = false; u.carryingProd = false; u.carryAmt = 0;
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

                    float hYaw = u.visual != null ? u.visual.eulerAngles.y : 0f;
                    if (grp.roleId == "mower") TickMowerHelper(grp, u, spd, dt, ref hYaw);
                    else if (grp.roleId == "vet") TickVetHelper(grp, u, spd, dt, ref hYaw);
                    else if (grp.roleId == "security") TickSecurityHelper(u, spd, dt, ref hYaw);
                    else if (grp.roleId == "cashier")
                    {
                        Vector3 cPos = RanchCoords.PxToWorld(735f + (ui == 0 ? 18f : -18f), 1446f, 0.04f);
                        MoveEntity(ref u.pos, ref hYaw, cPos, spd, dt);
                    }
                    else if (grp.roleId == "workshop") TickWorkshopHelper(u, spd, shelfCap, dt, ref hYaw);
                    else if (grp.roleId.StartsWith("pen_")) TickPenHelper(grp.roleId.Substring(4), u, spd, shelfCap, dt, ref hYaw);

                    if (u.visual != null)
                    {
                        u.visual.position = u.pos;
                        u.visual.rotation = Quaternion.Euler(0f, hYaw, 0f);
                    }
                }
            }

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

        private void TickMowerHelper(HelperGroupRuntime grp, HelperUnitRuntime u, float spd, float dt, ref float yaw)
        {
            int maxCarry = SSOT.helpers.mower_carry_base + grp.speedLv * SSOT.helpers.mower_carry_per_lv;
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
                    else MoveEntity(ref u.pos, ref yaw, RanchCoords.PxToWorld(462f, 955f, 0.04f), spd * 0.6f, dt);
                    return;
                }
                Vector3 tPos = bindings.grassSystem.Tufts[u.targetTuftIdx].WorldPos;
                u.phase = "cutting";
                if (MoveEntity(ref u.pos, ref yaw, tPos, spd, dt) < 0.55f)
                {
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
                if (MoveEntity(ref u.pos, ref yaw, pen.troughPos, spd, dt) < 1.25f)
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
                if (MoveEntity(ref u.pos, ref yaw, loadPos, spd, dt) < 1.55f)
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
                if (MoveEntity(ref u.pos, ref yaw, sick.pos, spd * 1.1f, dt) < 0.85f)
                {
                    sick.beingHealed = true;
                    float vetDur = SSOT.pens.vet_heal_duration_sec / (1f + (grp.speedLv - 1) * SSOT.helpers.speed_bonus_per_lv);
                    sick.healProgress += dt / Mathf.Max(0.4f, vetDur);
                    if (sick.healProgress >= 1f)
                    {
                        sick.state = "hungry"; sick.healProgress = 0f; sick.beingHealed = false;
                        AddPopup(sick.pos + Vector3.up * 1.3f, "🩺 治愈完成！", new Color(0.55f, 0.96f, 0.65f));
                    }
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
                if (MoveEntity(ref u.pos, ref yaw, poopPen.poops[poopIdx].pos, spd * 1.05f, dt) < 0.65f)
                {
                    var po = poopPen.poops[poopIdx]; poopPen.poops.RemoveAt(poopIdx);
                    if (po.visual != null) Destroy(po.visual.gameObject);
                    AddPopup(po.pos + Vector3.up * 1f, "🩺🧹 清粪防疫", new Color(0.65f, 0.96f, 0.72f));
                }
            }
            else MoveEntity(ref u.pos, ref yaw, RanchCoords.PxToWorld(155f, 270f, 0.04f), spd * 0.65f, dt);
        }

        private void TickSecurityHelper(HelperUnitRuntime u, float spd, float dt, ref float yaw)
        {
            if (u.attackCd > 0f) u.attackCd = Mathf.Max(0f, u.attackCd - dt);
            RaccoonRuntime targetRac = null;
            for (int i = 0; i < Raccoons.Count; i++) if (Raccoons[i].state != "defeated") { targetRac = Raccoons[i]; break; }
            if (targetRac != null)
            {
                if (MoveEntity(ref u.pos, ref yaw, targetRac.pos, spd * 1.25f, dt) < 0.95f && u.attackCd <= 0f)
                {
                    u.attackCd = 0.55f;
                    DamageRaccoon(targetRac, u.pos);
                }
            }
            else if (ShopTrash.Count > 0)
            {
                int best = 0; float bestD = float.MaxValue;
                for (int i = 0; i < ShopTrash.Count; i++) { float d = FlatDist(u.pos, ShopTrash[i].pos); if (d < bestD) { bestD = d; best = i; } }
                if (MoveEntity(ref u.pos, ref yaw, ShopTrash[best].pos, spd * 1.1f, dt) < 0.65f)
                {
                    var tr = ShopTrash[best]; ShopTrash.RemoveAt(best);
                    if (tr.visual != null) Destroy(tr.visual.gameObject);
                    AddPopup(tr.pos + Vector3.up * 1f, "🧹 已扫净！", new Color(0.65f, 0.96f, 0.72f));
                }
            }
            else
            {
                Vector3 patrol = RanchCoords.PxToWorld(380f + Mathf.Sin(Time.time * 0.8f) * 200f, 1625f, 0.04f);
                MoveEntity(ref u.pos, ref yaw, patrol, spd * 0.65f, dt);
            }
        }

        private void TickWorkshopHelper(HelperUnitRuntime u, float spd, int shelfCap, float dt, ref float yaw)
        {
            if (u.carryingProd)
            {
                if (u.carryRole == "feedMachine")
                {
                    var m = GetMachine(u.targetMachineKey);
                    if (m != null && MoveEntity(ref u.pos, ref yaw, m.pos, spd, dt) < 1.45f)
                    {
                        int hCap = m.cfg.hopper_caps[m.level - 1];
                        int add = Mathf.Min(u.carryAmt, hCap - m.inBuf);
                        m.inBuf += add;
                        if (u.carryAmt > add) WarehouseItems[(int)u.carryProd] += (u.carryAmt - add);
                        u.carryingProd = false; u.carryAmt = 0; u.carryRole = null;
                    }
                    return;
                }
                ShelfRuntime sh = FindOpenShelf(shelfCap);
                Vector3 dst = sh != null ? sh.pos : RanchCoords.PxToWorld(965f, 700f, 0.04f);
                if (MoveEntity(ref u.pos, ref yaw, dst, spd, dt) < 1.35f)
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
                    if (MoveEntity(ref u.pos, ref yaw, readyM.outPilePos, spd, dt) < 0.7f && readyM.outBuf > 0)
                    {
                        readyM.outBuf--; u.carryingProd = true; u.carryProd = readyM.outProd; u.carryAmt = 1; u.carryRole = "toShelf";
                    }
                }
                else if (BalerOutBuf > 0)
                {
                    if (MoveEntity(ref u.pos, ref yaw, BalerPilePos, spd, dt) < 0.7f && BalerOutBuf > 0)
                    {
                        BalerOutBuf--; u.carryingProd = true; u.carryProd = ProductType.HayBale; u.carryAmt = 1; u.carryRole = "toShelf";
                    }
                }
                else if (hungryM != null)
                {
                    Vector3 whPos = RanchCoords.PxToWorld(1125f, 700f, 0.04f);
                    if (MoveEntity(ref u.pos, ref yaw, whPos, spd, dt) < 1.15f)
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
                else MoveEntity(ref u.pos, ref yaw, RanchCoords.PxToWorld(1045f, 345f, 0.04f), spd * 0.6f, dt);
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
                Vector3 dst = machNeeds ? mach.pos : (sh != null ? sh.pos : RanchCoords.PxToWorld(965f, 700f, 0.04f));
                if (MoveEntity(ref u.pos, ref yaw, dst, spd, dt) < 1.45f)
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
                    if (MoveEntity(ref u.pos, ref yaw, pen.groundEggs[0].pos, spd, dt) < 0.6f)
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
                        if (MoveEntity(ref u.pos, ref yaw, rd.pos, spd, dt) < 0.7f)
                        {
                            rd.state = "hungry"; u.carryingProd = true; u.carryProd = pen.rawProduct; u.carryAmt = pen.qtyLv;
                        }
                    }
                    else MoveEntity(ref u.pos, ref yaw, pen.centerPos + new Vector3(-2.5f, 0f, 0f), spd * 0.6f, dt);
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
            AddPopup(PlayerPos + Vector3.up * 1.6f, "📣 新鲜牧场特产来看看！", new Color(1f, 0.9f, 0.4f));
            float shoutR = RanchCoords.PxToMeters(SSOT.shop_and_events.street_shout.radius_px);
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
            float spd = t == "car" ? (traffic?.car_speed ?? 3.2f) : (t == "trike" ? 2.4f : (t == "bike" ? 2.0f : 1.35f));
            bool fromLeft = forcedDirection.HasValue ? forcedDirection.Value >= 0 : UnityEngine.Random.value < 0.5f;
            // Opposing vehicles use two sub-lanes instead of passing through each other.
            if (t == "car") laneZ += fromLeft ? 0.32f : -0.32f;
            float leftEdge  = (bindings?.spCustLeft  != null) ? bindings.spCustLeft.position.x  : -16.5f;
            float rightEdge = (bindings?.spCustRight != null) ? bindings.spCustRight.position.x : 9.0f;
            float spawnX = initialX ?? (t == "walk" ? (fromLeft ? leftEdge : rightEdge) : (fromLeft ? -17.5f : 17.5f));
            Vector3 p = new Vector3(spawnX, 0.04f, laneZ);
            GameObject[] walkPrefabs = { bindings?.prefabShopperWoman, bindings?.prefabShopperBoy, bindings?.prefabShopperGirl };
            GameObject prefab = t == "car" ? bindings?.prefabJeep : (t == "trike" ? bindings?.prefabPickup : (t == "bike" ? bindings?.prefabBike : walkPrefabs[UnityEngine.Random.Range(0, walkPrefabs.Length)]));
            float sz = t == "car" ? (traffic?.car_target_size ?? 2.9f) : (t == "trike" ? 2.8f : (t == "bike" ? 1.35f : 1.32f));
            Transform vis = SpawnSimpleVisual($"Traffic_{t}", prefab, p, sz, fromLeft ? 90f : -90f, Color.white);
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
                Raccoons.Add(new RaccoonRuntime { pos = spawnPos, hp = rt.hp, maxHp = rt.hp, targetLoot = UnityEngine.Random.Range(rt.steal_target_count[0], rt.steal_target_count[1] + 1), visual = rVis });
                ShowToast("🦝 噗嗤！戴眼罩的淘气浣熊溜进店里偷吃啦！靠近赶跑它！");
                PushSideAlert("raccoon_in", "danger", "🦝", "淘气浣熊进店偷货！", "正溜向商店货架，点击定位并快去赶跑它！", new Vector3(-3.6f, 0f, -24.2f), 9.5f);
                return;
            }

            if (GetActiveInShopCustomers() >= GetMaxShopCustomers()) return;
            ProductType want = PickWeightedCustomerProduct();
            int qty = Mathf.Clamp(1 + UnityEngine.Random.Range(0, 3) + (RanchStar - 1), 1, SSOT.shop_and_events.customer_qty_cap);
            GameObject[] cPrefabs = { bindings?.prefabShopperWoman, bindings?.prefabShopperBoy, bindings?.prefabShopperGirl };
            Transform vis = SpawnSimpleVisual("Customer", cPrefabs[UnityEngine.Random.Range(0, cPrefabs.Length)], spawnPos, 1.38f, 0f, Color.white);
            Vector3 browseTarget = (bindings != null && bindings.shopInteriorZone != null)
                ? new Vector3(
                    UnityEngine.Random.Range(bindings.shopInteriorZone.bounds.min.x + 2.2f, bindings.shopInteriorZone.bounds.max.x - 5.2f),
                    0.04f,
                    bindings.shopInteriorZone.bounds.center.z - 0.4f) // Clean middle aisle between shelf rows!
                : new Vector3(UnityEngine.Random.Range(-11.5f, 1.0f), 0.04f, -24.6f);
            Customers.Add(new CustomerRuntime
            {
                pos = spawnPos,
                targetPos = browseTarget,
                browseTimer = UnityEngine.Random.Range(SSOT.shop_and_events.customer_browse_sec[0], SSOT.shop_and_events.customer_browse_sec[1]),
                wantProd = want, wantQty = qty, waitTimer = SSOT.shop_and_events.customer_impatient_wait_sec,
                isTourist = isTourist, visual = vis
            });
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
            // 严格单排 L 型通道（完全走在红绳内侧：Rope_East=4.42, Rope_South=-25.35，绝不穿绳、绝不双排左右乱跳）
            int idx = Mathf.Max(0, qIdx);
            if (idx <= 2)
                return new Vector3(QueueLaneX, 0.04f, QueueHeadZ - idx * QueueStepZ);
            return new Vector3(QueueLaneX - (idx - 2) * QueueStepX, 0.04f, QueueCornerZ);
        }

        private float GetQueueFacingYaw(int qIdx)
        {
            // 0..2 号槽朝北面对收银台；3+ 号槽朝东沿 L 走廊往前看
            return qIdx <= 2 ? 0f : 90f;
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

            float tailX = Mathf.Min(0.45f, GetCheckoutSlotWorldPos(Mathf.Max(3, GetMaxCheckoutQueueLen() - 1)).x - 0.55f);
            Vector3 wp = slotPos;
            // 若还在队列走廊外侧（货架区），先走到红绳北侧入口 (tailX, QueueCornerZ)，再沿通道拐入
            if (c.pos.x < QueueLaneX - 0.25f && Mathf.Abs(c.pos.z - QueueCornerZ) > 0.30f && targetSlot <= 2)
            {
                wp = new Vector3(Mathf.Max(c.pos.x, tailX), 0.04f, QueueCornerZ);
            }
            else if (c.pos.x < QueueLaneX - 0.25f && targetSlot <= 2)
            {
                // 已经进到 L 走廊横段，必须先直行到拐角 (QueueLaneX, QueueCornerZ) 再拐北
                wp = new Vector3(QueueLaneX, 0.04f, QueueCornerZ);
            }
            else if (c.pos.x < QueueLaneX - 0.25f && Mathf.Abs(c.pos.z - QueueCornerZ) > 0.28f)
            {
                // 目标在横段 (3+)，先对准横段 Z 再平移
                wp = new Vector3(c.pos.x, 0.04f, QueueCornerZ);
            }

            float dGoal = FlatDist(c.pos, slotPos);
            if (dGoal > 0.08f)
            {
                MoveEntity(ref c.pos, ref yaw, wp, spd, dt, avoidObstacles: false);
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

            if (!night)
            {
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
            // 手动收银站位对齐真实收银台 CashierCounter (4.40, -21.20)，而非西北侧升级圆环！
            Vector3 cashierPos = GetCashierCounterPos();
            bool atCashier = FlatDist(PlayerPos, cashierPos) < 2.25f;
            var cGrp = GetHelperGroup("cashier");
            int activeCashiers = 0;
            if (cGrp != null) foreach (var u in cGrp.units) if (!u.offMap && u.phase != "goingHome") activeCashiers++;
            float rate = Mathf.Min(3.5f, (atCashier ? 1f : 0f) + activeCashiers * (1f + ((cGrp != null ? cGrp.speedLv : 1) - 1) * SSOT.helpers.speed_bonus_per_lv));
            CheckoutRate = rate;

            if (front != null && rate > 0f)
            {
                CashierTimer += dt * rate;
                if (CashierTimer >= SSOT.shop_and_events.cashier_checkout_sec)
                {
                    CashierTimer = 0f;
                    int pay = front.gotQty * GetProductSellPrice(front.wantProd);
                    DropCashToStack(pay, front.pos + Vector3.up * 0.90f); // 顾客付的钱直接抛物线飞进钱堆，玩家拾取后再入 UI 金币！
                    RecordSale(front.wantProd, front.gotQty, pay);
                    AddPopup(cashierPos + Vector3.up * 1.8f, $"💵 +{pay}G", new Color(1f, 0.90f, 0.35f));
                    MaybeDropShopTrash(front.pos);
                    front.state = "leaving";
                    front.queueSlotIdx = -1;
                    front.targetPos = (bindings != null && bindings.shopSouthDoorExit != null) ? bindings.shopSouthDoorExit.position : new Vector3(-3.6f, 0.04f, -28.6f);
                    NormalizeQueueSlots();
                }
            }
            else if (front == null) CashierTimer = 0f;

            int envScore = GetEnvironmentScore();
            int envThr = SSOT.shop_and_events.shop_environment.dirty_walkout_threshold;
            Vector3 shopExit = (bindings != null && bindings.shopSouthDoorExit != null) ? bindings.shopSouthDoorExit.position : new Vector3(-3.6f, 0.04f, -28.6f);
            float doorX = shopExit.x;
            float doorOutZ = shopExit.z;
            float southAisleZ = shopExit.z + 1.55f; // Clean open indoor aisle just inside South front door (-27.05)
            float midAisleZ = (bindings != null && bindings.shopInteriorZone != null)
                ? bindings.shopInteriorZone.bounds.center.z - 0.4f
                : shopExit.z + 4.0f; // Clean middle aisle between shelf rows (-24.6)

            // Aisle-guided, zero-deadlock customer navigation (routes cleanly through South doorway & open shelf aisles!)
            float MoveShopCustomer(CustomerRuntime cust, ref float custYaw, Vector3 goal, float spd)
            {
                bool custOutside = cust.pos.z < southAisleZ - 0.35f;
                bool goalOutside = goal.z < southAisleZ - 0.35f;
                Vector3 wp = goal;

                if (custOutside && !goalOutside)
                {
                    // Step 1: walk along sidewalk to doorway X; Step 2: walk straight North through doorway
                    wp = Mathf.Abs(cust.pos.x - doorX) > 0.65f
                        ? new Vector3(doorX, 0.04f, doorOutZ)
                        : new Vector3(doorX, 0.04f, southAisleZ);
                }
                else if (!custOutside && goalOutside)
                {
                    // Step 1: drop to South aisle; Step 2: walk to doorway X; Step 3: walk straight South out
                    if (Mathf.Abs(cust.pos.x - doorX) > 0.65f)
                        wp = Mathf.Abs(cust.pos.z - southAisleZ) > 0.45f
                            ? new Vector3(cust.pos.x, 0.04f, southAisleZ)
                            : new Vector3(doorX, 0.04f, southAisleZ);
                    else
                        wp = goal;
                }
                else if (!custOutside && !goalOutside && Mathf.Abs(goal.x - cust.pos.x) > 1.35f)
                {
                    // Moving across shelves inside shop: cruise along nearest clear horizontal aisle (South or Middle aisle)
                    float aisleZ = Mathf.Abs(goal.z - southAisleZ) <= Mathf.Abs(goal.z - midAisleZ) ? southAisleZ : midAisleZ;
                    if (Mathf.Abs(cust.pos.z - aisleZ) > 0.40f)
                        wp = new Vector3(cust.pos.x, 0.04f, aisleZ);
                    else
                        wp = new Vector3(goal.x, 0.04f, aisleZ);
                }

                MoveEntity(ref cust.pos, ref custYaw, wp, spd, dt, avoidObstacles: false);
                return FlatDist(cust.pos, goal);
            }

            for (int i = Customers.Count - 1; i >= 0; i--)
            {
                var c = Customers[i];
                float yaw = c.visual != null ? c.visual.eulerAngles.y : 0f;
                if (c.state == "browsing")
                {
                    MoveShopCustomer(c, ref yaw, c.targetPos, 2.2f);
                    bool insideShop = c.pos.z >= southAisleZ - 0.2f;
                    if (!c.checkedEnv && insideShop)
                    {
                        c.checkedEnv = true;
                        if (envScore < envThr && UnityEngine.Random.value < (envThr - envScore) / (float)envThr)
                        {
                            c.angry = true; c.state = "leaving"; c.targetPos = shopExit;
                            AddPopup(c.pos + Vector3.up * 1.5f, "🤢 太脏了走了！", new Color(1f, 0.55f, 0.50f));
                            PushSideAlert("cust_dirty", "warn", "🤢", "顾客嫌太脏抱怨走了", $"商店环境仅 {envScore}%，快清扫地面垃圾或雇保洁保安！", c.pos, 7.5f);
                            continue;
                        }
                    }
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
                    if (sh != null && MoveShopCustomer(c, ref yaw, sh.pos + new Vector3(0f, 0f, -1.05f), 2.3f) < 0.55f)
                    {
                        while (c.gotQty < c.wantQty)
                        {
                            int idx = sh.items.IndexOf(c.wantProd);
                            if (idx >= 0) { sh.items.RemoveAt(idx); c.gotQty++; } else break;
                        }
                        if (c.gotQty >= c.wantQty) { MaybeDropShopTrash(sh.pos + new Vector3(0f, 0f, -1.05f)); AssignQueueSlotAndGoToCashier(c); }
                        else
                        {
                            c.state = "waiting"; c.waitTimer -= dt;
                            if (c.waitTimer <= 0f)
                            {
                                if (c.gotQty > 0) AssignQueueSlotAndGoToCashier(c);
                                else
                                {
                                    c.angry = true; c.state = "leaving"; c.targetPos = shopExit;
                                    AddPopup(c.pos + Vector3.up * 1.5f, "💢 缺货走了", new Color(1f, 0.50f, 0.50f));
                                    PushSideAlert("cust_nostock", "warn", "💢", "顾客缺货抱怨走了", $"想买 {ProductMeta.Icons[(int)c.wantProd]}{ProductMeta.Names[(int)c.wantProd]} 没买到，快补货上架！", c.pos, 7f);
                                }
                            }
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
                    if (MoveCustomerAlongQueue(c, ref yaw, c.queueSlotIdx, 2.3f, dt) < 0.16f)
                        c.state = "checkout";
                }
                else if (c.state == "checkout")
                {
                    if (c.queueSlotIdx < 0)
                    {
                        AssignQueueSlotAndGoToCashier(c);
                        if (c.state != "toCashier" && c.state != "checkout") continue;
                    }
                    MoveCustomerAlongQueue(c, ref yaw, c.queueSlotIdx, 2.0f, dt);
                }
                else if (c.state == "leaving")
                {
                    c.queueSlotIdx = -1;
                    if (MoveShopCustomer(c, ref yaw, shopExit, 2.7f) < 0.6f)
                    {
                        if (c.visual != null) Destroy(c.visual.gameObject);
                        Customers.RemoveAt(i);
                        continue;
                    }
                }

                if (c.visual != null) { c.visual.position = c.pos; c.visual.rotation = Quaternion.Euler(0f, yaw, 0f); }
                SyncCustomerCarryVisual(c);
            }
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
                    // 队列已达上限：先等一轮看前面是否空出，仍满则体面离开，绝不溢出穿绳叠人！
                    if (!c.queueWaitRetried)
                    {
                        c.queueWaitRetried = true;
                        c.state = "waiting";
                        c.waitTimer = 3.5f;
                    }
                    else
                    {
                        c.angry = true;
                        c.state = "leaving";
                        c.targetPos = (bindings != null && bindings.shopSouthDoorExit != null) ? bindings.shopSouthDoorExit.position : new Vector3(-3.6f, 0.04f, -28.6f);
                        AddPopup(c.pos + Vector3.up * 1.5f, "💢 排队太长走了", new Color(1f, 0.56f, 0.48f));
                    }
                    return;
                }
                c.queueWaitRetried = false;
                c.queueSlotIdx = qCount;
            }
            c.state = "toCashier";
        }

        private void MaybeDropShopTrash(Vector3 pos)
        {
            if (QuestIdx < 3 && !FreeExploreUnlocked) return;
            var env = SSOT.shop_and_events.shop_environment;
            if (ShopTrash.Count >= env.max_trash_on_floor) return;
            if (UnityEngine.Random.value < env.litter_chance_on_buy)
            {
                Vector3 tp = pos + new Vector3(UnityEngine.Random.Range(-0.7f, 0.7f), 0f, UnityEngine.Random.Range(-0.5f, 0.5f));
                SpawnShopTrash(tp);
                AddPopup(tp + Vector3.up * 0.9f, "丢垃圾 🥤", new Color(1f, 0.78f, 0.48f));
            }
        }

        private void SpawnShopTrash(Vector3 pos)
        {
            Transform vis = SpawnPrimitiveToken("ShopTrash", PrimitiveType.Cylinder, pos + Vector3.up * 0.12f, new Vector3(0.28f, 0.14f, 0.28f), new Color(0.95f, 0.52f, 0.36f));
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
                    // 每次同步都把文字居中锁死在对应圆环中心（修复全部 15 个历史偏移标签，包括 300G 被收银台压住）
                    _floorPadLabels[i].position = new Vector3(fp.position.x, 0.085f, fp.position.z);
                    if (_floorPadLabels[i].gameObject.activeSelf != show) _floorPadLabels[i].gameObject.SetActive(show);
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

        private void SyncCustomerCarryVisual(CustomerRuntime c)
        {
            if (c == null || c.visual == null) return;
            bool shouldShow = c.gotQty > 0 && !c.angry;
            if (!shouldShow)
            {
                if (c.carryVisual != null && c.carryVisual.gameObject.activeSelf)
                    c.carryVisual.gameObject.SetActive(false);
                return;
            }
            if (c.carryVisual == null)
            {
                CachePrimitiveMeshes();
                var go = new GameObject("CustCarryItem");
                go.transform.SetParent(c.visual, false);
                go.transform.localPosition = new Vector3(0f, 0.50f, 0.42f); // 捧在顾客双手前方
                go.AddComponent<MeshFilter>().sharedMesh = _primCubeMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                c.carryVisual = go.transform;
            }
            if (!c.carryVisual.gameObject.activeSelf) c.carryVisual.gameObject.SetActive(true);
            ConfigureProductTokenVisual(c.carryVisual, c.wantProd);
            // 补偿顾客根节点缩放，保证手里物品尺寸可爱协调
            float parentS = Mathf.Max(0.5f, c.visual.localScale.x);
            c.carryVisual.localScale = c.carryVisual.localScale * (0.92f / parentS);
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
                Vector3 slotPos = pileBase + new Vector3(((slotIdx % 3) - 1) * 0.38f, (slotIdx / 6) * 0.14f, (((slotIdx / 3) % 2) - 0.5f) * 0.30f);
                Transform vis = SpawnPrimitiveToken("CashBill", PrimitiveType.Cube, slotPos + Vector3.up * 0.10f, new Vector3(0.42f, 0.14f, 0.28f), new Color(0.26f, 0.72f, 0.30f));
                CashStacks.Add(new WorldToken { pos = slotPos, amount = amount, visual = vis });
                BounceVisual(vis);
            };

            if (throwFrom.HasValue)
            {
                Transform flyBill = SpawnPrimitiveToken("FlyingCashBill", PrimitiveType.Cube, throwFrom.Value, new Vector3(0.36f, 0.08f, 0.22f), new Color(0.26f, 0.78f, 0.32f));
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
            if (push.sqrMagnitude > 0.001f) th.pos += push.normalized * 0.75f;
            if (th.stolen.Count > 0)
            {
                var dropped = th.stolen[th.stolen.Count - 1]; th.stolen.RemoveAt(th.stolen.Count - 1);
                SpawnDroppedLoot(th.pos, dropped);
                AddPopup(th.pos + Vector3.up * 1.4f, $"🦝 吓掉 {ProductMeta.Icons[(int)dropped]}！", new Color(1f, 0.9f, 0.4f));
            }
            if (th.hp <= 0 && th.state != "defeated")
            {
                while (th.stolen.Count > 0)
                {
                    var dropped = th.stolen[th.stolen.Count - 1]; th.stolen.RemoveAt(th.stolen.Count - 1);
                    SpawnDroppedLoot(th.pos + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), 0f, UnityEngine.Random.Range(-0.5f, 0.5f)), dropped);
                }
                th.state = "defeated";
                AddPopup(th.pos + Vector3.up * 1.6f, "🦝 吱吱溜走啦！", new Color(0.55f, 0.96f, 0.65f));
            }
        }

        private void SpawnDroppedLoot(Vector3 pos, ProductType prod)
        {
            Transform vis = SpawnPrimitiveToken("DroppedLoot", PrimitiveType.Cube, pos + Vector3.up * 0.18f, Vector3.one * 0.34f, ProductMeta.Colors[(int)prod]);
            ConfigureProductTokenVisual(vis, prod);
            DroppedLoot.Add(new WorldToken { pos = pos, prod = prod, visual = vis });
        }

        private void UpdateRaccoonsAndShopMaintenance(float dt)
        {
            if (_attackCd > 0f) _attackCd = Mathf.Max(0f, _attackCd - dt);
            Vector3 exitPos = RanchCoords.PxToWorld(460f, 1940f, 0.04f);

            for (int i = Raccoons.Count - 1; i >= 0; i--)
            {
                var th = Raccoons[i];
                if (th.stealCd > 0f) th.stealCd = Mathf.Max(0f, th.stealCd - dt);
                if (th.state != "defeated" && FlatDist(PlayerPos, th.pos) <= 1.3f && _attackCd <= 0f)
                {
                    _attackCd = 0.45f;
                    DamageRaccoon(th, PlayerPos);
                }
                float yaw = 0f;
                if (th.state == "defeated")
                {
                    if (MoveEntity(ref th.pos, ref yaw, exitPos, 4.4f, dt) < 0.6f) { if (th.visual != null) Destroy(th.visual.gameObject); Raccoons.RemoveAt(i); continue; }
                }
                else if (th.state == "escaping")
                {
                    if (MoveEntity(ref th.pos, ref yaw, exitPos, 3.3f, dt) < 0.6f)
                    {
                        PushSideAlert("raccoon_esc", "danger", "🦝", "浣熊叼货逃跑了！", $"抱走了 {th.stolen.Count} 件商品！建议雇保洁保安守店！", exitPos, 7.5f);
                        if (th.visual != null) Destroy(th.visual.gameObject); Raccoons.RemoveAt(i); continue;
                    }
                }
                else
                {
                    ShelfRuntime targetSh = null;
                    foreach (var s in Shelves) if (s.unlocked && s.items.Count > 0 && s.id == th.targetShelfId) { targetSh = s; break; }
                    if (targetSh == null) foreach (var s in Shelves) if (s.unlocked && s.items.Count > 0 && s.id != th.lastShelfId) { targetSh = s; th.targetShelfId = s.id; break; }
                    if (targetSh == null) foreach (var s in Shelves) if (s.unlocked && s.items.Count > 0) { targetSh = s; th.targetShelfId = s.id; break; }
                    if (targetSh == null || th.stolen.Count >= th.targetLoot) th.state = "escaping";
                    else if (MoveEntity(ref th.pos, ref yaw, targetSh.pos + new Vector3(0f, 0f, -0.6f), 2.8f, dt) < 0.65f && th.stealCd <= 0f)
                    {
                        var item = targetSh.items[targetSh.items.Count - 1]; targetSh.items.RemoveAt(targetSh.items.Count - 1);
                        th.stolen.Add(item); th.lastShelfId = targetSh.id; th.targetShelfId = -1; th.stealCd = 0.85f;
                        AddPopup(targetSh.pos + Vector3.up * 1.4f, $"🦝 叼走 {ProductMeta.Icons[(int)item]}", new Color(1f, 0.55f, 0.5f));
                    }
                }
                if (th.visual != null) th.visual.position = th.pos + Vector3.up * 0.45f;
            }

            // Pick up dropped loot
            for (int i = DroppedLoot.Count - 1; i >= 0; i--)
            {
                if (FlatDist(PlayerPos, DroppedLoot[i].pos) <= 1.2f && GetTotalBagCount() < GetMaxCargoBag())
                {
                    var dl = DroppedLoot[i]; DroppedLoot.RemoveAt(i);
                    if (dl.visual != null) Destroy(dl.visual.gameObject);
                    PlayerBag[(int)dl.prod]++;
                    AddPopup(dl.pos + Vector3.up * 1f, $"捡回 {ProductMeta.Icons[(int)dl.prod]}", new Color(0.66f, 1f, 0.62f));
                }
            }

            // Player sweeps shop trash
            float sweepR = RanchCoords.PxToMeters(SSOT.shop_and_events.shop_environment.player_sweep_radius_px);
            for (int i = ShopTrash.Count - 1; i >= 0; i--)
            {
                if (FlatDist(PlayerPos, ShopTrash[i].pos) <= sweepR)
                {
                    var tr = ShopTrash[i]; ShopTrash.RemoveAt(i);
                    if (tr.visual != null) Destroy(tr.visual.gameObject);
                    AddPopup(tr.pos + Vector3.up * 1f, "🧹 清理垃圾！", new Color(0.66f, 1f, 0.62f));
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
                        OnUiDirty?.Invoke(); // 拾取后立即刷新顶部 UI 金币栏
                        AddPopup(PlayerPos + Vector3.up * 1.4f, $"+{cs.amount}G", new Color(1f, 0.90f, 0.35f));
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

            // 4. Red Barn Merged Pad (P10): Warehouse + Ranch HR Center
            if (ch >= 2 || GetWarehouseTotal() > 0 || FreeExploreUnlocked)
            {
                _activePadsCache.Add(new ActivePadInfo
                {
                    id = "barn_wh_hr", worldPos = GetAnchorPos(bindings?.interactionPads, 9, new Vector3(8.20f, 0.05f, 2.60f)),
                    radiusMeters = 0.85f, icon = "🏚️", label = "谷仓/人力", sub = $"{GetWarehouseTotal()}/{WarehouseCap}", cost = 0,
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
                        icon = pen.animalIcon, label = $"{pen.name}管理", sub = "动物/牧工", cost = 0,
                        color = new Color(0.42f, 0.30f, 0.25f), onActivate = () => OpenModal(RanchModalType.Pen, pk)
                    });
                    if (pen.troughLv < pen.cfg.trough_caps.Length - 1)
                    {
                        int tc = pen.cfg.trough_upgrade_costs[pen.troughLv + 1];
                        var capPen = pen;
                        _activePadsCache.Add(new ActivePadInfo
                        {
                            id = "trough_" + pk, worldPos = pen.troughPadPos, radiusMeters = 0.85f, compact = true,
                            icon = "🪵", label = $"食槽Lv{pen.troughLv + 2}", sub = $"{tc}G", cost = tc,
                            color = new Color(0.55f, 0.38f, 0.22f),
                            onActivate = () => { capPen.troughLv++; SaveAutoNow(); AddPopup(capPen.troughPos + Vector3.up * 1.4f, $"🪵 食槽Lv.{capPen.troughLv + 1}！", new Color(1f, 0.92f, 0.5f)); }
                        });
                    }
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

            // 8. Single Open-Left Cashier / Staff Manage Pad
            // 注意：场景中 cashierPadAnchor 当前指向 P14_CashierPad (1.90, -20.15)，与收银升级圆环重合会导致后者永久被遮挡！
            // 因此收银员管理踩点自动偏移到收银台正北侧 (4.40, -19.85)，与 P14_CashierPad (升级圆环) 完全错开。
            Vector3 p14Pos = GetAnchorPos(bindings?.interactionPads, 13, new Vector3(1.90f, 0.05f, -20.15f));
            if (ch >= 3 || GetHelperGroup("cashier").count > 0 || FreeExploreUnlocked)
            {
                Vector3 cashierPadPos = (bindings != null && bindings.cashierPadAnchor != null && FlatDist(bindings.cashierPadAnchor.position, p14Pos) > 1.0f)
                    ? bindings.cashierPadAnchor.position
                    : new Vector3(4.40f, 0.05f, -19.85f);
                var cGrpObj = GetHelperGroup("cashier");
                if (cGrpObj != null)
                {
                    _activePadsCache.Add(new ActivePadInfo
                    {
                        id = "hm_cashier", worldPos = cashierPadPos, radiusMeters = 0.85f,
                        icon = "👷", label = cGrpObj.cfg.name, sub = $"{cGrpObj.count}/{cGrpObj.cfg.max_count}人", cost = 0,
                        color = new Color(0.18f, 0.44f, 0.72f), onActivate = () => OpenModal(RanchModalType.Helper, null, "cashier")
                    });
                }
            }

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
            // Plan D: 0.38s anti-misclick dwell delay on modal pads; build_or_upgrade_sec on paid pads
            float holdSec = hit.cost > 0 ? SSOT.time_and_progression.confirm_rings.build_or_upgrade_sec : 0.38f;
            ActivePadHoldProgress += dt / holdSec;
            if (ActivePadHoldProgress >= 1f)
            {
                ActivePadHoldId = null; ActivePadHoldProgress = 0f; ActivePadCantAfford = false;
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
        }

        private void SyncPadVisuals()
        {
            // All remaining interaction pads are static scene geometry. Legacy dynamic plot-lock
            // pedestals are only hidden here; no plot unlock pad can be emitted by RefreshActivePads.
            foreach (var kv in _padVisualMap) if (kv.Value != null) kv.Value.gameObject.SetActive(false);
        }

        // ---- 3D Helper Utilities (Zero-GC Character-vs-Scene Collision + Pen Gate Routing) ----
        private float MoveEntity(ref Vector3 pos, ref float yawDeg, Vector3 target, float speed, float dt, bool avoidObstacles = true, bool penAnimal = false)
        {
            Vector3 toFinal = target - pos;
            toFinal.y = 0f;
            float finalDist = toFinal.magnitude;
            if (finalDist <= 0.05f) return finalDist;

            // 围栏动物绝不套用 NPC 的穿门路点逻辑：旧 LV1 尺寸矩形会把动物采样点误判为「跨栏」，
            // 强行路由到早已不存在的西侧幻影门口（原 LV1 西围栏 X 线），导致鸡/羊/牛在该线来回空转。
            // 动物永远留在围栏内（ClampAnimalInsidePen 硬钳制），直线走向目标即可。
            Vector3 steerTarget = avoidObstacles && !penAnimal ? ComputePenGateWaypoint(pos, target) : target;
            Vector3 d = steerTarget - pos;
            d.y = 0f;
            float steerDist = d.magnitude;
            if (steerDist <= 0.02f) return finalDist;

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
                if (moved.sqrMagnitude > 0.0001f)
                    yawDeg = Mathf.Atan2(moved.x, moved.z) * Mathf.Rad2Deg;
                else
                    yawDeg = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            }
            else
            {
                pos.x = next.x;
                pos.z = next.z;
                yawDeg = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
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

        private Transform SpawnSimpleVisual(string name, GameObject prefab, Vector3 pos, float targetSize, float yawDeg, Color fallbackColor)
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
            if (hasBounds)
            {
                float maxD = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxD > 0.001f) inst.transform.localScale = Vector3.one * (targetSize / maxD);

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
                    float yLift = inst.transform.position.y - b2.min.y;
                    // Keep the entity root at its logical ground position. Later simulation ticks write that
                    // position every frame, so the lift belongs on model children rather than on the root.
                    Vector3 localLift = inst.transform.InverseTransformVector(Vector3.up * yLift);
                    for (int i = 0; i < inst.transform.childCount; i++)
                        inst.transform.GetChild(i).localPosition += localLift;
                    inst.transform.position = pos;
                }
            }
            else
            {
                inst.transform.position = pos;
            }

            // Ensure all runtime animals, helpers, shoppers, raccoons, eggs, poops, and trash have CastShadows=Off!
            bool isCharOrAnimal = name.StartsWith("Helper") || name.StartsWith("Cust") || name.StartsWith("Animal") || name.StartsWith("Raccoon");
            bool isSmallDrop = name.StartsWith("Egg") || name.StartsWith("Poop") || name.StartsWith("Trash") || name.StartsWith("Loot");
            if (isCharOrAnimal || isSmallDrop)
            {
                for (int i = 0; i < rends.Length; i++)
                {
                    if (rends[i] == null || rends[i].gameObject.name.Contains("BlobShadow")) continue;
                    rends[i].gameObject.layer = isCharOrAnimal ? 9 : 0; // OutlinedFine for characters/animals, Default for eggs/poops
                    rends[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            // Reconfigure existing prefab shadows as well as fallbacks: normalized model scaling must not
            // turn a compact footprint into an oversized dark disc, and every moving entity gets one.
            ConfigureRuntimeBlobShadow(inst.transform, name, targetSize);
            return inst.transform;
        }

        private void ConfigureRuntimeBlobShadow(Transform root, string entityName, float targetSize, float groundOffset = 0f)
        {
            if (root == null || bindings?.matBlobShadow == null) return;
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
            shadow.localPosition = new Vector3(0f, (groundOffset + 0.02f) * invY, 0f);
            shadow.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.localScale = new Vector3(width * invX, depth * invZ, 1f);
            var renderer = shadow.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = bindings.matBlobShadow;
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
            // ⑦ 全部交互点：玩家进入圈内立刻显示高对比度绿色 CD 进度弧（金币不足时亮珊瑚红提醒）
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
