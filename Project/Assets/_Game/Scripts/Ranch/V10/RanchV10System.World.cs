using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    public sealed partial class RanchV10System
    {
        private static readonly int AniIsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int AniIsEatingHash = Animator.StringToHash("IsEating");

        private readonly List<ActivePadInfo> _v10Pads = new List<ActivePadInfo>(24);
        private readonly Dictionary<string, ActivePadInfo> _v10PadPool = new Dictionary<string, ActivePadInfo>(24);
        private readonly int[] _eligibleShelfBuf = new int[RanchV10Rules.ShelfCount];
        private readonly int[] _stockedShelfBuf = new int[RanchV10Rules.ShelfCount];

        // 干草打包机（开局南岸：优先读取场景可编辑锚点 V105_StarterHayBaler，兜底 (-19.5, -44.0)）
        private Vector3 _hayBalerWorldPos = new Vector3(-11f, 0.04f, -43f);
        private Vector3 HayBalerWorldPos => _hayBalerWorldPos;
        private Transform _hayBalerVisual;
        private Vector3 _hayBalerBaseScale = Vector3.one;
        private readonly Transform[] _hayBalerOutSlots = new Transform[6];
        private int _hayBalerInput;
        private int _hayBalerInbound;
        private int _hayBalerOutput;
        private float _hayBalerTimer;
        private float _hayBalerInputCd;
        private float _hayBalerCollectCd;
        private float _hayBalerAssistFxCd;
        private bool _hayBalerAssisting;

        public bool HasHayBaler => _hayBalerVisual != null;
        public Vector3 HayBalerPosition => HayBalerWorldPos;
        public int HayBalerInput => _hayBalerInput;
        public int HayBalerOutput => _hayBalerOutput;
        public float HayBalerTimer => _hayBalerTimer;
        public const float HayBalerProcessSec = 3.0f;
        public bool HayBalerIsWorking => _hayBalerInput >= 2;
        public bool HayBalerPlayerAssisting => _hayBalerAssisting;

        private Transform Own(Transform visual)
        {
            if (visual != null) _ownedVisuals.Add(visual);
            return visual;
        }

        private void ClearWorldVisuals()
        {
            if (_farmMotion != null) _farmMotion.UnbindFarm();
            _farmMotion = null;
            _coopTrim = _cafeTrim = null;
            for (int i = 0; i < _ownedVisuals.Count; i++) if (_ownedVisuals[i] != null) UnityEngine.Object.Destroy(_ownedVisuals[i].gameObject);
            _ownedVisuals.Clear();
            _flights.Clear(); _customers.Clear(); _appleTrees.Clear(); _riverItems.Clear();
            for (int i = 0; i < Pens.Count; i++)
            {
                Pens[i].animals.Clear();
                Pens[i].groundEggs.Clear();
                Pens[i].poops.Clear();
                Pens[i].feedFillVisual = null;
                Pens[i].troughBounceTimer = 0f;
            }
            Workers.Clear();
            ClearFarmTiles();
            ClearTomatoLoop();
            _gopher = null;
            _hayBalerVisual = null;
            Array.Clear(_hayBalerOutSlots, 0, _hayBalerOutSlots.Length);
            _hayBalerInput = 0; _hayBalerInbound = 0; _hayBalerOutput = 0; _hayBalerTimer = 0f;
            Array.Clear(_cashVisuals, 0, _cashVisuals.Length);
            _cashVisibleCount = -1;
            _cashBounceTimer = 0f;
        }

        private void ReleaseOwnedVisual(Transform visual)
        {
            if (visual == null) return;
            _ownedVisuals.Remove(visual);
            UnityEngine.Object.Destroy(visual.gameObject);
        }

        private void InitializeGrass()
        {
            for (int g = 0; g < 3; g++)
            {
                for (int s = 0; s < 3; s++)
                {
                    int source = RanchV10Nodes.PlotIndex(g, s);
                    _cropBoundsBuffer[source] = _nodes.SubPlotBounds[source];
                    // 农田全面交由逐格开荒→播种→成长系统接管，避免旧版自动满草覆盖荒地杂草石头
                    _cropUnlockBuffer[source] = false;
                }
            }
            if (_gm.Bindings?.grassSystem != null)
            {
                _gm.Bindings.grassSystem.InitializeV10(_gm.SSOT, _cropBoundsBuffer, _cropUnlockBuffer);
            }
        }

        private void SyncGrassUnlocks()
        {
            for (int i = 0; i < _cropUnlockBuffer.Length; i++) _cropUnlockBuffer[i] = false;
            _gm.Bindings?.grassSystem?.RefreshV10Bounds(_nodes.SubPlotBounds, _cropUnlockBuffer);
        }

        private void ApplyAllVisibility()
        {
            // 存档中的完成态是唯一事实源，兼容仅保存建造队列的旧 V10 快照。
            for (int i = 0; i < Constructions.Count; i++)
            {
                var c = Constructions[i];
                if (!c.completed) continue;
                string id = c.definition.id;
                if (id.StartsWith("canteen_")) CanteenLevel = Mathf.Max(CanteenLevel, int.Parse(id.Substring(8)));
                else if (id == "barn") BarnBuilt = true;
                else if (id.StartsWith("shelf_"))
                {
                    int shelfId = int.Parse(id.Substring(6)) - 1;
                    if (shelfId >= 0 && shelfId < Shelves.Count) Shelves[shelfId].unlocked = true;
                }
            }
            for (int i = 0; i < Machines.Count; i++)
            {
                var m = Machines[i];
                if (!string.IsNullOrEmpty(m.constructionId) && GetConstruction(m.constructionId)?.completed == true) m.built = true;
            }

            for (int i = 0; i < _nodes.SubPlots.Length; i++)
            {
                int group = i / RanchV10Rules.PlotsPerGroup;
                bool plotVisible = UnlockedPlots[i] && IsPlotGroupBaseUnlocked(group);
                if (_nodes.SubPlots[i] != null) _nodes.SubPlots[i].gameObject.SetActive(plotVisible);
            }
            for (int i = 0; i < Obstacles.Count; i++)
            {
                var obstacle = Obstacles[i];
                bool managedByPlotZone = (obstacle.key == "Obstacles_Bridge_Left" && _plotZoneMap.ContainsKey("plot_bridge_left"))
                    || (obstacle.key == "Obstacles_Bridge_Right" && _plotZoneMap.ContainsKey("plot_bridge_right"));
                bool bridgeBuilt = obstacle.key == "Obstacles_Bridge_Left" && GetConstruction("bridge_left")?.completed == true
                    || obstacle.key == "Obstacles_Bridge_Right" && GetConstruction("bridge_right")?.completed == true;
                if (bridgeBuilt || managedByPlotZone) { obstacle.cleared = true; obstacle.hp = 0f; }
                bool baseGroupOpen = obstacle.groupIndex < 0 || IsPlotGroupBaseUnlocked(obstacle.groupIndex);
                if (obstacle.visual != null) obstacle.visual.gameObject.SetActive(!obstacle.cleared && baseGroupOpen);
            }
            bool hasPlotZones = _nodes.PlotZones.Count > 0;
            for (int i = 0; i < _nodes.CanteenLevels.Length; i++)
                if (_nodes.CanteenLevels[i] != null) _nodes.CanteenLevels[i].gameObject.SetActive(CanteenLevel == i + 1);
            if (_nodes.ConstructionSiteCanteen != null) _nodes.ConstructionSiteCanteen.gameObject.SetActive(!hasPlotZones && CanteenLevel == 0);
            if (_nodes.ConstructionSiteBakery != null) _nodes.ConstructionSiteBakery.gameObject.SetActive(!hasPlotZones && !IsMachineBuilt("bakery"));
            if (_nodes.ConstructionSiteLoom != null) _nodes.ConstructionSiteLoom.gameObject.SetActive(!hasPlotZones && !IsMachineBuilt("loom"));
            if (_nodes.ConstructionSiteCheese != null) _nodes.ConstructionSiteCheese.gameObject.SetActive(!hasPlotZones && !IsMachineBuilt("cheese"));

            var bindings = _gm.Bindings;
            if (bindings != null)
            {
                if (bindings.shelfVisuals != null)
                    for (int i = 0; i < bindings.shelfVisuals.Length; i++)
                        if (bindings.shelfVisuals[i] != null) bindings.shelfVisuals[i].gameObject.SetActive(i < Shelves.Count && Shelves[i].unlocked);
                if (bindings.shelfLockOverlays != null)
                    for (int i = 0; i < bindings.shelfLockOverlays.Length; i++) if (bindings.shelfLockOverlays[i] != null) bindings.shelfLockOverlays[i].gameObject.SetActive(false);
                if (bindings.outputPalletVisuals != null)
                    for (int i = 0; i < bindings.outputPalletVisuals.Length; i++) if (bindings.outputPalletVisuals[i] != null) bindings.outputPalletVisuals[i].gameObject.SetActive(false);
                if (bindings.processorVisuals != null)
                {
                    SetActive(bindings.processorVisuals, 0, IsMachineBuilt("cheese"));
                    SetActive(bindings.processorVisuals, 1, IsMachineBuilt("loom"));
                    SetActive(bindings.processorVisuals, 2, IsMachineBuilt("bakery"));
                }
            }
            if (_nodes.Pads.TryGetValue("Pad_Barn", out Transform barnPad) && barnPad != null)
                barnPad.gameObject.SetActive(IsStep4B || BarnBuilt);
            for (int extra = Shelves.Count + 1; extra <= 6; extra++)
            {
                if (_nodes.Pads.TryGetValue("Pad_Shelf_" + extra, out Transform extraPad) && extraPad != null)
                    extraPad.gameObject.SetActive(false);
            }

            RefreshAllPenBoundsAndObstacles();
            SyncV10PenGroundRects();
            for (int i = 0; i < Pens.Count; i++) EnsureAnimalCount(Pens[i]);
            for (int i = 0; i < _nodes.PlotZones.Count; i++)
                _nodes.PlotZones[i].ApplyStageVisuals(immediate: true);
            ApplyGatedSceneBuildingsVisibility();
        }

        private readonly Dictionary<string, GameObject> _gatedSceneObjects = new Dictionary<string, GameObject>(48, StringComparer.Ordinal);
        private bool _gatedSceneIndexed;

        private void IndexGatedSceneObjectsOnce()
        {
            if (_gatedSceneIndexed) return;
            _gatedSceneIndexed = true;
            _gatedSceneObjects.Clear();
            string[] tracked =
            {
                "ChickenCoop_1", "Pad_Feeder_Chicken", "Slot_Pallet_Egg",
                "Pad_Feeder_Sheep", "Slot_Pallet_Wool",
                "Pad_Feeder_Cow", "Slot_Pallet_Milk", "Slot_Pallet_Apple",
                "NE_Stage2_Windmill", "SoftAO_Windmill",
                "WishingWell", "Pad_Well", "SoftAO_StaffCanteen_Root",
                "Waterwheel", "Pad_Waterwheel", "Splash_Waterwheel",
                "Workshop_Bakery", "Workshop_Loom", "Workshop_Cheese",
                "SoftAO_OpenAir_Sawmill",
                "SoftAO_OpenAir_Blacksmith", "HearthFire_OpenAir_Blacksmith", "Smoke_OpenAir_Blacksmith",
                "SoftAO_BrickKiln", "HearthFire_BrickKiln", "Smoke_BrickKiln",
                "SoftAO_IronSmelter", "HearthFire_IronSmelter", "Smoke_IronSmelter",
                "SoftAO_RedBarn", "SoftAO_RopeWorkshop", "SoftAO_JamOilMill",
                "SoftAO_BoatSupplyWarehouse", "SoftAO_TrainCoalLoader", "SoftAO_TrainStation_Building"
            };
            var wanted = new HashSet<string>(tracked, StringComparer.Ordinal);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!scene.IsValid()) return;
            var roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null) continue;
                var trs = roots[r].GetComponentsInChildren<Transform>(true);
                for (int t = 0; t < trs.Length; t++)
                {
                    var go = trs[t].gameObject;
                    if (wanted.Contains(go.name) && !_gatedSceneObjects.ContainsKey(go.name))
                        _gatedSceneObjects[go.name] = go;
                }
            }
        }

        private void SetGatedSceneObjectActive(string name, bool active)
        {
            if (_gatedSceneObjects.TryGetValue(name, out var go) && go != null && go.activeSelf != active)
                go.SetActive(active);
        }

        /// <summary>严格收口所有建筑、围栏、水车、许愿井、风车、旧工坊及光效/烟雾：未完成对应开荒建造前绝不提前露头！</summary>
        private void ApplyGatedSceneBuildingsVisibility()
        {
            if (_plotZoneMap.Count == 0) return;
            IndexGatedSceneObjectsOnce();

            bool chickenOpen = IsPenUnlocked("Chicken");
            bool sheepOpen = IsPenUnlocked("Sheep");
            bool cowOpen = IsPenUnlocked("Cow");
            bool sawmillOpen = IsPlotZoneCompleted("plot_sawmill");
            bool canteenOpen = CanteenLevel > 0 || IsPlotZoneCompleted("plot_canteen_lv1");
            bool blacksmithOpen = IsPlotZoneCompleted("plot_blacksmith_food");
            bool kilnOpen = IsPlotZoneCompleted("plot_kiln_smelter");
            bool fishingOpen = IsPlotZoneCompleted("plot_fishing_cart");
            bool barnOpen = BarnBuilt || IsPlotZoneCompleted("plot_red_barn");
            bool ropeOpen = IsPlotZoneCompleted("plot_reed_rope");
            bool jamOilOpen = IsPlotZoneCompleted("plot_jam_oil_mill");
            bool boatOpen = IsPlotZoneCompleted("plot_boat_pier");
            bool trainOpen = IsPlotZoneCompleted("plot_train_station");

            // 1) 动物围栏附属建筑、托盘与独立食槽
            SetGatedSceneObjectActive("ChickenCoop_1", chickenOpen);
            if (_gatedSceneObjects.TryGetValue("ChickenCoop_1",out var coop) && coop != null)
                DressBuilding(ref _coopTrim,CoopArt,coop.transform,chickenOpen);
            DressBuilding(ref _cafeTrim,CafeArt,_nodes.CanteenLevels[0],canteenOpen && CanteenLevel<=1);
            SetGatedSceneObjectActive("Pad_Feeder_Chicken", chickenOpen);
            SetGatedSceneObjectActive("Slot_Pallet_Egg", chickenOpen);

            SetGatedSceneObjectActive("Pad_Feeder_Sheep", sheepOpen);
            SetGatedSceneObjectActive("Slot_Pallet_Wool", sheepOpen);

            SetGatedSceneObjectActive("Pad_Feeder_Cow", cowOpen);
            SetGatedSceneObjectActive("Slot_Pallet_Milk", cowOpen);
            SetGatedSceneObjectActive("Slot_Pallet_Apple", cowOpen);
            SetGatedSceneObjectActive("NE_Stage2_Windmill", cowOpen);
            SetGatedSceneObjectActive("SoftAO_Windmill", cowOpen);

            // 2) 许愿井 / 水车 / 旧版工坊
            SetGatedSceneObjectActive("WishingWell", canteenOpen);
            SetGatedSceneObjectActive("Pad_Well", canteenOpen);
            SetGatedSceneObjectActive("SoftAO_StaffCanteen_Root", canteenOpen);

            SetGatedSceneObjectActive("Waterwheel", fishingOpen);
            SetGatedSceneObjectActive("Pad_Waterwheel", fishingOpen);
            SetGatedSceneObjectActive("Splash_Waterwheel", fishingOpen);

            SetGatedSceneObjectActive("Workshop_Bakery", blacksmithOpen);
            SetGatedSceneObjectActive("Workshop_Loom", sheepOpen);
            SetGatedSceneObjectActive("Workshop_Cheese", cowOpen);

            // 3) 各未建工坊对应的地影 SoftAO、炉火与烟雾 VFX
            SetGatedSceneObjectActive("SoftAO_OpenAir_Sawmill", sawmillOpen);
            SetGatedSceneObjectActive("SoftAO_OpenAir_Blacksmith", blacksmithOpen);
            SetGatedSceneObjectActive("HearthFire_OpenAir_Blacksmith", blacksmithOpen);
            SetGatedSceneObjectActive("Smoke_OpenAir_Blacksmith", blacksmithOpen);
            SetGatedSceneObjectActive("SoftAO_BrickKiln", kilnOpen);
            SetGatedSceneObjectActive("HearthFire_BrickKiln", kilnOpen);
            SetGatedSceneObjectActive("Smoke_BrickKiln", kilnOpen);
            SetGatedSceneObjectActive("SoftAO_IronSmelter", kilnOpen);
            SetGatedSceneObjectActive("HearthFire_IronSmelter", kilnOpen);
            SetGatedSceneObjectActive("Smoke_IronSmelter", kilnOpen);
            SetGatedSceneObjectActive("SoftAO_RedBarn", barnOpen);
            SetGatedSceneObjectActive("SoftAO_RopeWorkshop", ropeOpen);
            SetGatedSceneObjectActive("SoftAO_JamOilMill", jamOilOpen);
            SetGatedSceneObjectActive("SoftAO_BoatSupplyWarehouse", boatOpen);
            SetGatedSceneObjectActive("SoftAO_TrainCoalLoader", trainOpen);
            SetGatedSceneObjectActive("SoftAO_TrainStation_Building", trainOpen);
        }

        private static void SetActive(Transform[] array, int index, bool active)
        {
            if (array != null && index >= 0 && index < array.Length && array[index] != null) array[index].gameObject.SetActive(active);
        }

        private void CreatePalletSlots(V10PalletRuntime pallet)
        {
            if (pallet.anchor == null || pallet.resource == (int)RanchV10Resource.Barn) return;
            const int slotCount = 12;
            pallet.visualSlots = new Transform[slotCount];
            string resTag = pallet.resource >= 0 && pallet.resource < RanchV10Rules.ResourceNames.Length
                ? ((RanchV10Resource)pallet.resource).ToString() : pallet.resource.ToString();
            for (int i = 0; i < slotCount; i++)
            {
                int layer = i / 4;
                int slot = i % 4;
                Vector3 local = new Vector3((slot % 2 == 0 ? -0.20f : 0.20f), 0.15f + layer * 0.22f, (slot < 2 ? -0.20f : 0.20f));
                Transform visual = Own(SpawnResourceVisual("V10_Pallet_" + resTag, pallet.resource, pallet.anchor.TransformPoint(local), 0.28f));
                if (visual != null)
                {
                    visual.SetParent(pallet.anchor, true);
                    visual.gameObject.SetActive(false);
                }
                pallet.visualSlots[i] = visual;
            }
        }

        private void SyncAllPalletVisuals()
        {
            for (int i = 0; i < Pallets.Count; i++) SyncPalletVisual(Pallets[i]);
        }

        private void SyncPalletVisual(V10PalletRuntime pallet)
        {
            if (pallet.visualSlots == null) return;
            int visible = pallet.count <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(pallet.count / (float)pallet.Capacity * pallet.visualSlots.Length), 1, pallet.visualSlots.Length);
            if (visible == pallet.visibleCount) return;
            bool grew = visible > pallet.visibleCount && pallet.visibleCount >= 0;
            pallet.visibleCount = visible;
            for (int i = 0; i < pallet.visualSlots.Length; i++)
                if (pallet.visualSlots[i] != null) pallet.visualSlots[i].gameObject.SetActive(i < visible);
            if (grew) pallet.bounceTimer = 1.0f;
        }

        private void CreateShelfSlots(V10ShelfRuntime shelf)
        {
            if (shelf.pad == null) return;
            var resources = new List<int>(8);
            for (int r = 0; r < RanchV10Rules.ResourceCount; r++) if (ShelfAccepts(shelf.id, r)) resources.Add(r);
            shelf.visualResources = resources.ToArray();
            const int perRes = 3;
            shelf.visualSlots = new Transform[resources.Count * perRes];
            for (int r = 0; r < resources.Count; r++)
            {
                int tier = r % 3;
                float tierY = 0.34f + tier * 0.34f;
                float tierZ = -0.20f + tier * 0.22f;
                for (int i = 0; i < perRes; i++)
                {
                    int index = r * perRes + i;
                    Vector3 local = new Vector3((i - 1) * 0.38f, tierY, tierZ);
                    Transform visual = Own(SpawnResourceVisual("V10_Shelf_" + (shelf.id + 1), resources[r], shelf.pad.TransformPoint(local), 0.24f));
                    if (visual != null)
                    {
                        visual.SetParent(shelf.pad, true);
                        visual.gameObject.SetActive(false);
                    }
                    shelf.visualSlots[index] = visual;
                }
            }
        }

        private void SyncAllShelfVisuals()
        {
            for (int i = 0; i < Shelves.Count; i++) SyncShelfVisual(Shelves[i]);
        }

        private static void ClampShelf(V10ShelfRuntime shelf)
        {
            int excess = shelf.Total - shelf.Capacity;
            if (excess <= 0) return;
            for (int r = shelf.items.Length - 1; r >= 0 && excess > 0; r--)
            {
                int remove = Mathf.Min(excess, shelf.items[r]);
                shelf.items[r] -= remove;
                excess -= remove;
            }
        }

        private void SyncShelfVisual(V10ShelfRuntime shelf)
        {
            if (shelf.visualSlots == null || shelf.visualResources == null) return;
            int signature = shelf.Total + (shelf.unlocked ? 1000 : 0);
            if (signature == shelf.visibleCount) return;
            shelf.visibleCount = signature;
            const int perRes = 3;
            for (int r = 0; r < shelf.visualResources.Length; r++)
            {
                int count = shelf.items[shelf.visualResources[r]];
                int visible = shelf.unlocked && count > 0 ? Mathf.Clamp(Mathf.CeilToInt(count / 8f * perRes), 1, perRes) : 0;
                for (int i = 0; i < perRes; i++)
                {
                    Transform visual = shelf.visualSlots[r * perRes + i];
                    if (visual != null) visual.gameObject.SetActive(i < visible);
                }
            }
        }

        private Transform SpawnResourceVisual(string name, int resource, Vector3 position, float size)
        {
            GameObject prefab = null;
            var b = _gm.Bindings;
            if (b != null)
            {
                switch ((RanchV10Resource)resource)
                {
                    case RanchV10Resource.Egg: prefab = b.prefabEgg; break;
                    case RanchV10Resource.Cake: prefab = b.prefabCake; break;
                    case RanchV10Resource.Wool: prefab = b.prefabWool; break;
                    case RanchV10Resource.Sweater: prefab = b.prefabSweater; break;
                    case RanchV10Resource.Milk: prefab = b.prefabMilk; break;
                    case RanchV10Resource.Cheese: prefab = b.prefabCheese; break;
                    case RanchV10Resource.Wheat:
                    case RanchV10Resource.Clover:
                    case RanchV10Resource.Alfalfa: prefab = b.prefabHayBale; break;
                }
            }
            if (prefab != null) return _gm.V10SpawnSimple(name, prefab, position, size, 0f, RanchV10Rules.ResourceColors[resource]);
            if (resource == (int)RanchV10Resource.Tomato)
            {
                if (_farmMeshes[FruitMesh] == null) _farmMeshes[FruitMesh] = StarterArt.Fruit();
                Transform fruit = new GameObject(name).transform;
                fruit.position = position;
                fruit.localScale = Vector3.one * size;
                AttachStarterArt(fruit,_farmMeshes[FruitMesh]);
                return fruit;
            }

            // 为尚无专属网格的 V10.3 新增物资提供可一眼分辨的微缩形态（而非统一色块正方体）
            PrimitiveType primitive = PrimitiveType.Cube;
            Vector3 scale = Vector3.one * size;
            switch ((RanchV10Resource)resource)
            {
                case RanchV10Resource.Egg:
                    primitive = PrimitiveType.Sphere; scale = new Vector3(size * 0.78f, size * 1.02f, size * 0.78f); break;
                case RanchV10Resource.Apple:
                case RanchV10Resource.Citrus:
                case RanchV10Resource.Berry:
                case RanchV10Resource.Cotton:
                case RanchV10Resource.Stone:
                case RanchV10Resource.Coal:
                case RanchV10Resource.CopperIron:
                    primitive = PrimitiveType.Sphere; scale = new Vector3(size * 0.96f, size * 0.84f, size * 0.96f); break;
                case RanchV10Resource.Log:
                case RanchV10Resource.Hardwood:
                case RanchV10Resource.Bamboo:
                    primitive = PrimitiveType.Cylinder; scale = new Vector3(size * 0.50f, size * 0.78f, size * 0.50f); break;
                case RanchV10Resource.ClayPot:
                case RanchV10Resource.Honey:
                case RanchV10Resource.BerryJam:
                case RanchV10Resource.SunflowerOil:
                    primitive = PrimitiveType.Cylinder; scale = new Vector3(size * 0.68f, size * 0.58f, size * 0.68f); break;
                case RanchV10Resource.Plank:
                    primitive = PrimitiveType.Cube; scale = new Vector3(size * 1.75f, size * 0.24f, size * 0.64f); break;
                case RanchV10Resource.RedBrick:
                case RanchV10Resource.IronIngot:
                    primitive = PrimitiveType.Cube; scale = new Vector3(size * 1.25f, size * 0.42f, size * 0.72f); break;
                case RanchV10Resource.Fish:
                case RanchV10Resource.GrilledFish:
                    primitive = PrimitiveType.Capsule; scale = new Vector3(size * 0.48f, size * 0.65f, size * 0.34f); break;
                case RanchV10Resource.Rope:
                case RanchV10Resource.Beeswax:
                    primitive = PrimitiveType.Cylinder; scale = new Vector3(size * 0.78f, size * 0.22f, size * 0.78f); break;
                case RanchV10Resource.Reed:
                case RanchV10Resource.Sunflower:
                case RanchV10Resource.FineCloth:
                    primitive = PrimitiveType.Cube; scale = new Vector3(size * 0.92f, size * 0.38f, size * 0.92f); break;
                case RanchV10Resource.WildGrass:
                    primitive = PrimitiveType.Sphere; scale = new Vector3(size * 0.92f, size * 0.72f, size * 0.92f); break;
                case RanchV10Resource.HayBale:
                    primitive = PrimitiveType.Cube; scale = new Vector3(size * 1.32f, size * 0.82f, size * 0.92f); break;
                case RanchV10Resource.TomatoJuice:
                    primitive = PrimitiveType.Cylinder; scale = new Vector3(size * 0.56f, size * 0.86f, size * 0.56f); break;
            }
            Transform vis = _gm.V10SpawnPrimitive(name, primitive, position, scale, RanchV10Rules.ResourceColors[resource]);
            if (vis != null && (resource == (int)RanchV10Resource.Log || resource == (int)RanchV10Resource.Hardwood || resource == (int)RanchV10Resource.Bamboo || resource == (int)RanchV10Resource.Fish || resource == (int)RanchV10Resource.GrilledFish))
                vis.rotation = Quaternion.Euler(0f, 0f, 90f);
            return vis;
        }

        private void SpawnResourceFlight(Vector3 start, Vector3 end, int resource, Action onArrive, bool trackPlayer = false)
        {
            Transform visual = Own(SpawnResourceVisual("V10_FlyingResource", resource, start, 0.26f));
            _flights.Add(new V10FlightRuntime
            {
                visual = visual, start = start, end = end, duration = 0.38f,
                liveEnd = trackPlayer ? () => _gm.PlayerPos + Vector3.up * 1.05f : null,
                onArrive = onArrive
            });
        }

        private void SpawnCashFlight(Vector3 start, Vector3 end, Action onArrive, bool trackPlayer = false)
        {
            Transform visual = _gm.Bindings?.prefabCashBundle != null
                ? _gm.V10SpawnSimple("V10_FlyingCash", _gm.Bindings.prefabCashBundle, start, 0.34f, 0f, new Color(0.24f, 0.76f, 0.31f))
                : _gm.V10SpawnPrimitive("V10_FlyingCash", PrimitiveType.Cube, start, new Vector3(0.36f, 0.09f, 0.24f), new Color(0.24f, 0.76f, 0.31f));
            Own(visual);
            _flights.Add(new V10FlightRuntime { visual = visual, start = start, end = end, duration = 0.48f, liveEnd = trackPlayer ? () => _gm.PlayerPos + Vector3.up : null, onArrive = onArrive });
        }

        private void TickFlights(float dt)
        {
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                var flight = _flights[i];
                flight.t += dt / flight.duration;
                if (flight.t >= 1f)
                {
                    flight.Settle();
                    ReleaseOwnedVisual(flight.visual);
                    _flights.RemoveAt(i);
                    continue;
                }
                if (flight.visual != null)
                {
                    Vector3 end = flight.liveEnd != null ? flight.liveEnd() : flight.end;
                    Vector3 position = Vector3.Lerp(flight.start, end, flight.t);
                    position.y += Mathf.Sin(flight.t * Mathf.PI) * 1.25f;
                    flight.visual.position = position;
                    flight.visual.Rotate(120f * dt, 260f * dt, 0f);
                }
            }

            // 托盘堆叠 & 收钱区绿钞堆弹性回弹（零 GC）
            for (int i = 0; i < Pallets.Count; i++)
            {
                var p = Pallets[i];
                if (p.bounceTimer <= 0f || p.anchor == null) continue;
                p.bounceTimer = Mathf.Max(0f, p.bounceTimer - dt * 4.2f);
                float amp = Mathf.Sin(p.bounceTimer * Mathf.PI) * 0.14f;
                p.anchor.localScale = new Vector3(1f + amp, 1f - amp * 0.5f, 1f + amp);
                if (p.bounceTimer <= 0f) p.anchor.localScale = Vector3.one;
            }
            if (_cashBounceTimer > 0f && _nodes.CashZone != null)
            {
                _cashBounceTimer = Mathf.Max(0f, _cashBounceTimer - dt * 4.5f);
                float amp = Mathf.Sin(_cashBounceTimer * Mathf.PI) * 0.15f;
                _nodes.CashZone.localScale = new Vector3(1f + amp, 1f, 1f + amp);
                if (_cashBounceTimer <= 0f) _nodes.CashZone.localScale = Vector3.one;
            }
        }

        private void RefreshAllPenBoundsAndObstacles()
        {
            for (int i = 0; i < Pens.Count; i++) RefreshPenBoundsAndObstacles(Pens[i]);
        }

        private void SyncV10PenGroundRects()
        {
            // 仅鸡栏已建成后使用温暖泥地（严格贴合已解锁 SubPlot_Chicken_1..3 围栏内框），未建前严禁提前露泥地。
            bool hasChicken = false;
            float minX = 0f, maxX = 0f, minZ = 0f, maxZ = 0f;
            if (IsPenUnlocked("Chicken"))
            {
                for (int s = 0; s < 3; s++)
                {
                    int idx = RanchV10Nodes.PlotIndex(4, s);
                    if (!UnlockedPlots[idx]) continue;
                    Bounds b = _nodes.SubPlotBounds[idx];
                    if (!hasChicken)
                    {
                        minX = b.min.x; maxX = b.max.x; minZ = b.min.z; maxZ = b.max.z;
                        hasChicken = true;
                    }
                    else
                    {
                        if (b.min.x < minX) minX = b.min.x;
                        if (b.max.x > maxX) maxX = b.max.x;
                        if (b.min.z < minZ) minZ = b.min.z;
                        if (b.max.z > maxZ) maxZ = b.max.z;
                    }
                }
            }
            if (hasChicken)
            {
                const float inset = 0.28f;
                float cx = (minX + maxX) * 0.5f;
                float cz = (minZ + maxZ) * 0.5f;
                float hw = Mathf.Max(1.0f, (maxX - minX) * 0.5f - inset);
                float hh = Mathf.Max(1.0f, (maxZ - minZ) * 0.5f - inset);
                _gm.V10SetPenGroundRect(CozyRanch.AnimalPenType.Chicken, new Vector4(cx, cz, hw, hh));
            }
            else
            {
                _gm.V10SetPenGroundRect(CozyRanch.AnimalPenType.Chicken, Vector4.zero);
            }
            _gm.V10SetPenGroundRect(CozyRanch.AnimalPenType.Sheep, Vector4.zero);
            _gm.V10SetPenGroundRect(CozyRanch.AnimalPenType.Cow, Vector4.zero);
        }

        private void RefreshPenBoundsAndObstacles(V10PenRuntime pen)
        {
            if (pen == null) return;
            pen.walkRects.Clear();
            pen.obstacleRects.Clear();

            float margin = pen.key == "Cow" ? 0.88f : (pen.key == "Sheep" ? 0.72f : 0.58f);
            // 鸡栏扩建 SubPlot_Chicken_2 后自动隐藏中间隔断围栏 Fence_E_0/1，合并为一个连贯大鸡院。
            if (pen.key == "Chicken")
            {
                Transform basePlot = _nodes.SubPlots[RanchV10Nodes.PlotIndex(pen.group, 0)];
                if (basePlot != null)
                {
                    bool sub2Unlocked = UnlockedPlots[RanchV10Nodes.PlotIndex(pen.group, 1)];
                    Transform fe0 = basePlot.Find("Fence_E_0");
                    Transform fe1 = basePlot.Find("Fence_E_1");
                    if (fe0 != null) fe0.gameObject.SetActive(!sub2Unlocked);
                    if (fe1 != null) fe1.gameObject.SetActive(!sub2Unlocked);
                }
            }

            // 1) 为每个已解锁子地块构建可行走矩形，外缘内收 margin，与相邻已解锁子地块共享边无缝相接。
            Bounds[] raw = new Bounds[3];
            bool[] active = new bool[3];
            for (int s = 0; s < 3; s++)
            {
                int idx = RanchV10Nodes.PlotIndex(pen.group, s);
                active[s] = UnlockedPlots[idx];
                if (active[s]) raw[s] = _nodes.SubPlotBounds[idx];
            }

            for (int s = 0; s < 3; s++)
            {
                if (!active[s]) continue;
                Bounds b = raw[s];
                bool shareW = false, shareE = false, shareS = false, shareN = false;
                for (int o = 0; o < 3; o++)
                {
                    if (o == s || !active[o]) continue;
                    Bounds ob = raw[o];
                    bool overlapZ = Mathf.Min(b.max.z, ob.max.z) - Mathf.Max(b.min.z, ob.min.z) > 1.0f;
                    bool overlapX = Mathf.Min(b.max.x, ob.max.x) - Mathf.Max(b.min.x, ob.min.x) > 1.0f;
                    if (overlapZ && ob.max.x >= b.min.x - 0.75f && ob.min.x < b.min.x) shareW = true;
                    if (overlapZ && ob.min.x <= b.max.x + 0.75f && ob.max.x > b.max.x) shareE = true;
                    if (overlapX && ob.max.z >= b.min.z - 0.75f && ob.min.z < b.min.z) shareS = true;
                    if (overlapX && ob.min.z <= b.max.z + 0.75f && ob.max.z > b.max.z) shareN = true;
                }
                float minX = shareW ? b.min.x - 0.08f : b.min.x + margin;
                float maxX = shareE ? b.max.x + 0.08f : b.max.x - margin;
                float minZ = shareS ? b.min.z - 0.08f : b.min.z + margin;
                float maxZ = shareN ? b.max.z + 0.08f : b.max.z - margin;
                if (maxX <= minX + 0.25f) { float c = (b.min.x + b.max.x) * 0.5f; minX = c - 0.2f; maxX = c + 0.2f; }
                if (maxZ <= minZ + 0.25f) { float c = (b.min.z + b.max.z) * 0.5f; minZ = c - 0.2f; maxZ = c + 0.2f; }
                pen.walkRects.Add(Rect.MinMaxRect(minX, minZ, maxX, maxZ));
            }
            if (pen.walkRects.Count == 0)
            {
                Bounds fb = _nodes.SubPlotBounds[RanchV10Nodes.PlotIndex(pen.group, 0)];
                pen.walkRects.Add(Rect.MinMaxRect(fb.min.x + margin, fb.min.z + margin, fb.max.x - margin, fb.max.z - margin));
            }

            // 2) 解析围栏内装饰水槽 WaterTrough（仅作装饰物+障碍区）与鸡舍 ChickenCoop 障碍区；
            //    真正的喂食食槽由 BuildDedicatedFeedTrough 在围栏内靠投喂区一侧独立搭建！
            int baseIdx = RanchV10Nodes.PlotIndex(pen.group, 0);
            Bounds baseBounds = _nodes.SubPlotBounds[baseIdx];
            Transform plot0 = _nodes.SubPlots[baseIdx];
            Vector3 waterPos = Vector3.zero;
            bool hasWater = false;
            if (plot0 != null)
            {
                var trs = plot0.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < trs.Length; i++)
                {
                    Transform t = trs[i];
                    if (t == null || t == plot0) continue;
                    if (t.name.IndexOf("WaterTrough", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        // 水槽仅作为装饰物保留，不再占用喂食食槽位置！
                        Bounds tb = RanchV10Nodes.MeasureBounds(t);
                        waterPos = tb.center;
                        hasWater = true;
                        pen.obstacleRects.Add(Rect.MinMaxRect(tb.min.x - 0.20f, tb.min.z - 0.20f, tb.max.x + 0.20f, tb.max.z + 0.20f));
                    }
                    else if (t.name.IndexOf("ChickenCoop", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Bounds cb = RanchV10Nodes.MeasureBounds(t);
                        pen.obstacleRects.Add(Rect.MinMaxRect(cb.min.x - 0.25f, cb.min.z - 0.25f, cb.max.x + 0.25f, cb.max.z + 0.25f));
                    }
                }
            }
            if (pen.key == "Chicken" && pen.obstacleRects.Count < 2)
            {
                var coopGo = GameObject.Find("ChickenCoop_1");
                if (coopGo != null && coopGo.activeInHierarchy)
                {
                    Bounds cb = RanchV10Nodes.MeasureBounds(coopGo.transform);
                    if (cb.center.x >= baseBounds.min.x - 1f && cb.center.x <= baseBounds.max.x + 1f &&
                        cb.center.z >= baseBounds.min.z - 1f && cb.center.z <= baseBounds.max.z + 1f)
                    {
                        pen.obstacleRects.Add(Rect.MinMaxRect(cb.min.x - 0.25f, cb.min.z - 0.25f, cb.max.x + 0.25f, cb.max.z + 0.25f));
                    }
                }
            }

            // 隐藏旧版 V9 遗留在原坐标的孤立食槽占位，改用当前围栏内真正的木质食槽
            string legacyTroughName = pen.key == "Chicken" ? "P06_ChickenTrough" : (pen.key == "Sheep" ? "P05_SheepTrough" : "P04_CowTrough");
            var legacyGo = GameObject.Find(legacyTroughName);
            if (legacyGo != null) legacyGo.SetActive(false);

            // 真正食槽位置：优先读取场景中用户可微调的 V105_FeedTrough_* 锚点，否则落在围栏靠南/投喂口一侧
            Transform sceneTrough = pen.key == "Chicken" ? _nodes.V105FeedTroughChicken
                : (pen.key == "Sheep" ? _nodes.V105FeedTroughSheep : _nodes.V105FeedTroughCow);
            if (sceneTrough != null)
            {
                Vector3 sp = sceneTrough.position;
                pen.troughPos = new Vector3(sp.x, 0.04f, sp.z);
            }
            else
            {
                float troughX = baseBounds.center.x - (pen.key == "Chicken" ? 1.15f : 0.60f);
                float troughZ = baseBounds.min.z + 1.35f;
                if (hasWater && Vector2.Distance(new Vector2(troughX, troughZ), new Vector2(waterPos.x, waterPos.z)) < 2.0f)
                    troughX = baseBounds.max.x - 1.55f;
                pen.troughPos = new Vector3(troughX, 0.04f, troughZ);
            }
            EnsureDedicatedFeedTroughVisual(pen);
            float tw = pen.key == "Cow" ? 1.10f : (pen.key == "Sheep" ? 0.96f : 0.82f);
            float td = pen.key == "Cow" ? 0.62f : 0.52f;
            pen.obstacleRects.Add(Rect.MinMaxRect(pen.troughPos.x - tw, pen.troughPos.z - td, pen.troughPos.x + tw, pen.troughPos.z + td));

            // 进食站位锚点：位于食槽朝向围栏空旷中心一侧。
            Vector3 toCenter = new Vector3(baseBounds.center.x - pen.troughPos.x, 0f, baseBounds.center.z - pen.troughPos.z);
            if (toCenter.sqrMagnitude < 0.01f) toCenter = Vector3.back;
            else toCenter.Normalize();
            float standDist = pen.key == "Cow" ? 1.45f : (pen.key == "Sheep" ? 1.25f : 1.05f);
            Vector3 eatAnchor = pen.troughPos + toCenter * standDist;
            eatAnchor.y = 0.04f;
            ClampV10AnimalInsidePen(ref eatAnchor, pen);
            pen.eatAnchorPos = eatAnchor;

            for (int a = 0; a < pen.animals.Count; a++)
            {
                ClampV10AnimalInsidePen(ref pen.animals[a].position, pen);
                ClampV10AnimalInsidePen(ref pen.animals[a].target, pen);
            }
        }

        private readonly Dictionary<string, Transform> _penTroughVisuals = new Dictionary<string, Transform>(4, StringComparer.Ordinal);

        /// <summary>在每个动物围栏内搭建真正的暖木食槽（独立于装饰性蓝色水槽），带木脚、槽框、金属箍带，内盛升降草料堆。</summary>
        private void EnsureDedicatedFeedTroughVisual(V10PenRuntime pen)
        {
            if (pen == null) return;
            bool penOpen = IsPenUnlocked(pen.key);
            if (_penTroughVisuals.TryGetValue(pen.key, out Transform cached) && cached != null)
            {
                cached.position = pen.troughPos;
                if (cached.gameObject.activeSelf != penOpen) cached.gameObject.SetActive(penOpen);
                return;
            }
            string goName = "V10_RealFeedTrough_" + pen.key;
            var existing = GameObject.Find(goName);
            if (existing != null)
            {
                existing.transform.position = pen.troughPos;
                existing.SetActive(penOpen);
                _penTroughVisuals[pen.key] = existing.transform;
                return;
            }

            var root = new GameObject(goName).transform;
            root.position = pen.troughPos;
            Own(root);
            _penTroughVisuals[pen.key] = root;

            float len = pen.key == "Cow" ? 1.75f : (pen.key == "Sheep" ? 1.50f : 1.28f);
            float wid = pen.key == "Cow" ? 0.84f : (pen.key == "Sheep" ? 0.74f : 0.64f);
            float h = pen.key == "Cow" ? 0.44f : (pen.key == "Sheep" ? 0.38f : 0.32f);

            Color woodMain = new Color(0.68f, 0.43f, 0.20f);
            Color woodDark = new Color(0.46f, 0.27f, 0.12f);
            Color woodBed = new Color(0.34f, 0.20f, 0.09f);
            Color ironBand = new Color(0.30f, 0.33f, 0.38f);

            // 槽底板
            Transform bottom = _gm.V10SpawnPrimitive("Trough_Bottom", PrimitiveType.Cube, pen.troughPos + new Vector3(0f, h * 0.45f, 0f), new Vector3(len - 0.10f, 0.08f, wid - 0.10f), woodBed);
            if (bottom != null) bottom.SetParent(root, true);

            // 前后长木板
            Transform front = _gm.V10SpawnPrimitive("Trough_Front", PrimitiveType.Cube, pen.troughPos + new Vector3(0f, h * 0.72f, -wid * 0.44f), new Vector3(len, h * 0.58f, 0.09f), woodMain);
            if (front != null) front.SetParent(root, true);
            Transform back = _gm.V10SpawnPrimitive("Trough_Back", PrimitiveType.Cube, pen.troughPos + new Vector3(0f, h * 0.72f, wid * 0.44f), new Vector3(len, h * 0.58f, 0.09f), woodMain);
            if (back != null) back.SetParent(root, true);

            // 左右端板
            Transform left = _gm.V10SpawnPrimitive("Trough_Left", PrimitiveType.Cube, pen.troughPos + new Vector3(-len * 0.46f, h * 0.72f, 0f), new Vector3(0.10f, h * 0.58f, wid), woodDark);
            if (left != null) left.SetParent(root, true);
            Transform right = _gm.V10SpawnPrimitive("Trough_Right", PrimitiveType.Cube, pen.troughPos + new Vector3(len * 0.46f, h * 0.72f, 0f), new Vector3(0.10f, h * 0.58f, wid), woodDark);
            if (right != null) right.SetParent(root, true);

            // 四根结实木支架脚 + 两道铁箍
            float lx = len * 0.36f;
            float lz = wid * 0.38f;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0) ? -lx : lx;
                float sz = (i < 2) ? -lz : lz;
                Transform leg = _gm.V10SpawnPrimitive("Trough_Leg_" + i, PrimitiveType.Cube, pen.troughPos + new Vector3(sx, h * 0.28f, sz), new Vector3(0.11f, h * 0.56f, 0.11f), woodDark);
                if (leg != null) leg.SetParent(root, true);
            }
            Transform bandL = _gm.V10SpawnPrimitive("Trough_BandL", PrimitiveType.Cube, pen.troughPos + new Vector3(-len * 0.32f, h * 0.72f, 0f), new Vector3(0.06f, h * 0.62f, wid + 0.03f), ironBand);
            if (bandL != null) bandL.SetParent(root, true);
            Transform bandR = _gm.V10SpawnPrimitive("Trough_BandR", PrimitiveType.Cube, pen.troughPos + new Vector3(len * 0.32f, h * 0.72f, 0f), new Vector3(0.06f, h * 0.62f, wid + 0.03f), ironBand);
            if (bandR != null) bandR.SetParent(root, true);
            root.gameObject.SetActive(penOpen);
        }

        private static bool IsInV10PenObstacle(V10PenRuntime pen, Vector3 p)
        {
            var rects = pen.obstacleRects;
            for (int i = 0; i < rects.Count; i++)
                if (rects[i].Contains(new Vector2(p.x, p.z))) return true;
            return false;
        }

        public bool IsPointInsideAnyPen(Vector3 worldPos)
        {
            for (int i = 0; i < Pens.Count; i++)
                if (IsPenUnlocked(Pens[i].key) && IsPointInV10WalkRects(Pens[i], worldPos, 0.85f)) return true;
            return false;
        }

        private static bool IsPointInV10WalkRects(V10PenRuntime pen, Vector3 p, float pad = 0f)
        {
            var rects = pen.walkRects;
            for (int i = 0; i < rects.Count; i++)
            {
                Rect r = rects[i];
                if (p.x >= r.xMin - pad && p.x <= r.xMax + pad && p.z >= r.yMin - pad && p.z <= r.yMax + pad)
                    return true;
            }
            return false;
        }

        private static void ClampV10AnimalInsidePen(ref Vector3 p, V10PenRuntime pen)
        {
            p.y = 0.04f;
            var rects = pen.walkRects;
            if (rects.Count == 0) return;

            bool inside = false;
            float bestDistSq = float.MaxValue;
            float bestX = p.x, bestZ = p.z;
            for (int i = 0; i < rects.Count; i++)
            {
                Rect r = rects[i];
                if (p.x >= r.xMin && p.x <= r.xMax && p.z >= r.yMin && p.z <= r.yMax)
                {
                    inside = true;
                    break;
                }
                float cx = Mathf.Clamp(p.x, r.xMin, r.xMax);
                float cz = Mathf.Clamp(p.z, r.yMin, r.yMax);
                float dx = p.x - cx, dz = p.z - cz;
                float dSq = dx * dx + dz * dz;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestX = cx;
                    bestZ = cz;
                }
            }
            if (!inside) { p.x = bestX; p.z = bestZ; }

            // 若落入鸡舍/食槽禁入矩形，沿最短边平滑推出并再次锁回围栏内。
            var obs = pen.obstacleRects;
            for (int i = 0; i < obs.Count; i++)
            {
                Rect o = obs[i];
                if (!o.Contains(new Vector2(p.x, p.z))) continue;
                float dL = Mathf.Abs(p.x - o.xMin);
                float dR = Mathf.Abs(o.xMax - p.x);
                float dB = Mathf.Abs(p.z - o.yMin);
                float dT = Mathf.Abs(o.yMax - p.z);
                float m = Mathf.Min(Mathf.Min(dL, dR), Mathf.Min(dB, dT));
                if (m == dL) p.x = o.xMin - 0.04f;
                else if (m == dR) p.x = o.xMax + 0.04f;
                else if (m == dB) p.z = o.yMin - 0.04f;
                else p.z = o.yMax + 0.04f;

                if (!IsPointInV10WalkRects(pen, p))
                {
                    Rect r0 = rects[0];
                    p.x = Mathf.Clamp(p.x, r0.xMin, r0.xMax);
                    p.z = Mathf.Clamp(p.z, r0.yMin, r0.yMax);
                }
            }
        }

        private static Vector3 SampleOpenV10RoamTarget(V10PenRuntime pen)
        {
            if (pen.walkRects.Count == 0) return pen.troughPos;
            for (int tries = 0; tries < 10; tries++)
            {
                Rect r = pen.walkRects[UnityEngine.Random.Range(0, pen.walkRects.Count)];
                Vector3 candidate = new Vector3(UnityEngine.Random.Range(r.xMin, r.xMax), 0.04f, UnityEngine.Random.Range(r.yMin, r.yMax));
                if (!IsInV10PenObstacle(pen, candidate)) return candidate;
            }
            Rect fb = pen.walkRects[0];
            Vector3 center = new Vector3(fb.center.x, 0.04f, fb.center.y);
            ClampV10AnimalInsidePen(ref center, pen);
            return center;
        }

        private void EnsureAnimalCount(V10PenRuntime pen)
        {
            if (!IsPenUnlocked(pen.key))
            {
                for (int a = 0; a < pen.animals.Count; a++)
                    if (pen.animals[a].visual != null) pen.animals[a].visual.gameObject.SetActive(false);
                return;
            }
            for (int a = 0; a < pen.animals.Count; a++)
                if (pen.animals[a].visual != null) pen.animals[a].visual.gameObject.SetActive(true);
            if (pen.walkRects.Count == 0) RefreshPenBoundsAndObstacles(pen);
            // 与 V9 economy_v9.json 一致：鸡 3/5/7、羊 2/4/6、牛 2/4/6。
            int wanted = pen.key == "Chicken" ? 3 : 2;
            for (int s = 1; s < 3; s++) if (UnlockedPlots[RanchV10Nodes.PlotIndex(pen.group, s)]) wanted += 2;
            // 按主角身高 1.80m 为唯一全局比例锚点（GDD V10.0）：鸡 0.72m、羊 1.15m、奶牛 1.65m。
            float targetHeight = pen.key == "Cow" ? 1.65f : (pen.key == "Sheep" ? 1.15f : 0.72f);
            GameObject prefab = pen.key == "Chicken" ? _gm.Bindings?.prefabChicken : (pen.key == "Sheep" ? _gm.Bindings?.prefabSheep : _gm.Bindings?.prefabCow);

            while (pen.animals.Count < wanted)
            {
                Vector3 position = SampleOpenV10RoamTarget(pen);
                float yaw = UnityEngine.Random.Range(0f, 360f);
                Transform visual = Own(_gm.V10SpawnByHeight("V10_Animal_" + pen.key, prefab, position, targetHeight, yaw, Color.white));
                Transform shadowTf = visual != null ? visual.Find("BlobShadow") : null;
                Transform woolTf = (pen.key == "Sheep" && visual != null) ? visual.Find("SheepWoolShell") : null;
                Animator anim = visual != null ? visual.GetComponentInChildren<Animator>(true) : null;
                var runtime = new V10AnimalRuntime
                {
                    visual = visual,
                    position = position,
                    target = SampleOpenV10RoamTarget(pen),
                    yawDeg = yaw,
                    plotIndex = RanchV10Nodes.PlotIndex(pen.group, 0),
                    wanderTimer = UnityEngine.Random.Range(1.2f, 3.4f),
                    state = "hungry",
                    lastStuckPos = position,
                    baseScale = visual != null ? visual.localScale : Vector3.one,
                    shadowVisual = shadowTf,
                    shadowBaseLocalScale = shadowTf != null ? shadowTf.localScale : Vector3.one,
                    woolShell = woolTf,
                    woolBaseScale = woolTf != null ? woolTf.localScale : Vector3.one,
                    anim = anim
                };
                if (pen.key=="Chicken" && visual!=null && (anim==null || anim.runtimeAnimatorController==null)) DressHen(runtime,pen.animals.Count);
                if (woolTf != null) woolTf.localScale = runtime.woolBaseScale * 0.50f;
                pen.animals.Add(runtime);
            }
        }

        private void SpawnV10GroundEgg(V10PenRuntime pen, Vector3 pos)
        {
            ClampV10AnimalInsidePen(ref pos, pen);
            bool isGolden = UnityEngine.Random.value < 0.15f;
            Color eggCol = isGolden ? new Color(1.0f, 0.84f, 0.18f) : new Color(1f, 0.96f, 0.84f);
            float eggSize = isGolden ? 0.36f : 0.30f;
            Transform vis = (!isGolden && _gm.Bindings != null && _gm.Bindings.prefabEgg != null)
                ? Own(_gm.V10SpawnSimple("V10_GroundEgg", _gm.Bindings.prefabEgg, new Vector3(pos.x, 0.04f, pos.z), eggSize, UnityEngine.Random.Range(0f, 360f), eggCol))
                : Own(_gm.V10SpawnPrimitive(isGolden ? "V10_GoldenEgg" : "V10_GroundEgg", PrimitiveType.Sphere, pos + Vector3.up * 0.13f, new Vector3(0.22f, 0.27f, 0.22f) * (isGolden ? 1.15f : 0.85f), eggCol));
            Vector3 bScale = vis != null ? vis.localScale : Vector3.one;
            if (vis != null) vis.localScale = bScale * 0.12f;
            pen.groundEggs.Add(new V10GroundToken { pos = pos, visual = vis, age = 0f, baseScale = bScale, golden = isGolden });
            _gm.V10PlayProduceSparkle(pos + Vector3.up * 0.2f, isGolden ? 8 : 5);
        }

        private void SpawnV10Poop(V10PenRuntime pen, Vector3 pos)
        {
            ClampV10AnimalInsidePen(ref pos, pen);
            Transform vis = (_gm.Bindings != null && _gm.Bindings.prefabPoop != null)
                ? Own(_gm.V10SpawnSimple("V10_AnimalPoop", _gm.Bindings.prefabPoop, new Vector3(pos.x, 0.04f, pos.z), 0.44f, UnityEngine.Random.Range(0f, 360f), new Color(0.58f, 0.45f, 0.32f)))
                : Own(_gm.V10SpawnPrimitive("V10_AnimalPoop", PrimitiveType.Sphere, pos + Vector3.up * 0.08f, new Vector3(0.22f, 0.14f, 0.22f), new Color(0.58f, 0.45f, 0.32f)));
            pen.poops.Add(new V10GroundToken { pos = pos, visual = vis, age = 0f });
        }

        private static float MoveV10Animal(ref Vector3 pos, ref float yawDeg, Vector3 target, float speed, float dt)
        {
            float dx = target.x - pos.x;
            float dz = target.z - pos.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist > 0.04f)
            {
                float step = Mathf.Min(dist, speed * dt);
                pos.x += (dx / dist) * step;
                pos.z += (dz / dist) * step;
                pos.y = 0.04f;
                float targetYaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                yawDeg = Mathf.MoveTowardsAngle(yawDeg, targetYaw, 380f * dt);
                return dist - step;
            }
            pos.y = 0.04f;
            return dist;
        }

        private static void RoamV10Animal(V10AnimalRuntime a, V10PenRuntime pen, float speed, float dt)
        {
            a.wanderTimer -= dt;
            bool wantsMove = FlatDistance(a.position, a.target) >= 0.32f;

            // V9 卡顿恢复检测：连续 0.4s 水平位移 < 0.05m -> 短暂 Idle 0.8~1.5s 后重采样空旷目标，杜绝边缘高频抖动。
            if (wantsMove && Time.time >= a.idleUntil)
            {
                a.stuckCheckTimer += dt;
                if (a.stuckCheckTimer >= 0.4f)
                {
                    if (FlatDistance(a.position, a.lastStuckPos) < 0.05f)
                    {
                        a.idleUntil = Time.time + UnityEngine.Random.Range(0.8f, 1.5f);
                        a.target = SampleOpenV10RoamTarget(pen);
                        a.wanderTimer = UnityEngine.Random.Range(2.2f, 5.0f);
                    }
                    a.stuckCheckTimer = 0f;
                    a.lastStuckPos = a.position;
                }
            }
            else if (!wantsMove)
            {
                a.stuckCheckTimer = 0f;
                a.lastStuckPos = a.position;
            }

            if (a.wanderTimer <= 0f || FlatDistance(a.position, a.target) < 0.32f)
            {
                a.target = SampleOpenV10RoamTarget(pen);
                a.wanderTimer = UnityEngine.Random.Range(2.2f, 5.2f);
            }

            if (Time.time < a.idleUntil)
            {
                ClampV10AnimalInsidePen(ref a.position, pen);
                return;
            }

            MoveV10Animal(ref a.position, ref a.yawDeg, a.target, speed, dt);
            ClampV10AnimalInsidePen(ref a.position, pen);
            ClampV10AnimalInsidePen(ref a.target, pen);
        }

        private void TickPens(float dt)
        {
            float waterwheelMult = _waterwheelLeft > 0f ? 2f : 1f;
            Vector3 playerPos = _gm.PlayerPos;

            for (int pi = 0; pi < Pens.Count; pi++)
            {
                var pen = Pens[pi];
                var pallet = Pallets[pen.outputResource];
                bool isChicken = pen.key == "Chicken";
                bool isSheep = pen.key == "Sheep";
                bool isCow = pen.key == "Cow";

                if (pen.fertilizerBoostLeft > 0f)
                    pen.fertilizerBoostLeft = Mathf.Max(0f, pen.fertilizerBoostLeft - dt);

                // 1) 鸡栏地面鸡蛋：玩家走近即吸，长时间未捡或过多时自动飞向鸡蛋托盘，保证 V10 托盘循环与 V9 拾蛋手感兼得。
                if (isChicken)
                {
                    for (int e = pen.groundEggs.Count - 1; e >= 0; e--)
                    {
                        var egg = pen.groundEggs[e];
                        egg.age += dt;
                        // 鸡蛋落地前 0.38s 做 Q 弹跳出动画
                        if (egg.visual != null && egg.age < 0.38f)
                        {
                            float u = Mathf.Clamp01(egg.age / 0.38f);
                            const float c1 = 1.70158f;
                            const float c3 = c1 + 1f;
                            float s = Mathf.Clamp(1f + c3 * Mathf.Pow(u - 1f, 3f) + c1 * Mathf.Pow(u - 1f, 2f), 0.1f, 1.24f);
                            egg.visual.localScale = egg.baseScale * s;
                            egg.visual.position = new Vector3(egg.pos.x, 0.04f + Mathf.Sin(u * Mathf.PI) * 0.26f, egg.pos.z);
                        }
                        else if (egg.visual != null && egg.age < 0.50f)
                        {
                            egg.visual.localScale = egg.baseScale;
                            egg.visual.position = new Vector3(egg.pos.x, 0.04f, egg.pos.z);
                        }
                        bool playerCanTake = BagCount + _bagInbound < BagCapacity || (BarnBuilt && BarnTotal < RanchV10Rules.BarnCapacity);
                        if (playerCanTake && FlatDistance(playerPos, egg.pos) <= 1.45f)
                        {
                            pen.groundEggs.RemoveAt(e);
                            ReleaseOwnedVisual(egg.visual);
                            int eggRes = (int)RanchV10Resource.Egg;
                            int eggYield = egg.golden ? 2 : 1;
                            _bagInbound += eggYield;
                            SpawnResourceFlight(egg.pos + Vector3.up * 0.2f, playerPos + Vector3.up, eggRes, () =>
                            {
                                _bagInbound = Mathf.Max(0, _bagInbound - eggYield);
                                AddToBagOrOverflow(eggRes, eggYield);
                                _gm.NotifyUiDirty();
                            }, true);
                            if (egg.golden)
                            {
                                _gm.Gold += 12;
                                _gm.V10PlayProduceSparkle(egg.pos + Vector3.up * 0.4f, 8);
                                _gm.AddPopup(egg.pos + Vector3.up * 1.1f, "✨ 金蛋惊喜！+2🥚 +12G", new Color(1f, 0.86f, 0.20f));
                            }
                            _gm.V10PlayPop(_collectionCombo++);
                            _collectionComboTimer = 0.55f;
                            continue;
                        }
                        if ((egg.age >= 7.0f || pen.groundEggs.Count > 5) && pallet.count < pallet.Capacity)
                        {
                            pen.groundEggs.RemoveAt(e);
                            ReleaseOwnedVisual(egg.visual);
                            var targetPallet = pallet;
                            SpawnResourceFlight(egg.pos + Vector3.up * 0.25f, pallet.Position + Vector3.up * 0.35f, (int)RanchV10Resource.Egg, () =>
                            {
                                AddPallet(targetPallet.resource, 1);
                            });
                        }
                    }
                }

                // 2) V9.1 粪便福利化：走近清理获得额外绿钞 + 12 秒 ×1.6 围栏加速肥。
                for (int pIdx = pen.poops.Count - 1; pIdx >= 0; pIdx--)
                {
                    var poop = pen.poops[pIdx];
                    if (FlatDistance(playerPos, poop.pos) > 1.35f) continue;
                    pen.poops.RemoveAt(pIdx);
                    ReleaseOwnedVisual(poop.visual);
                    int bonus = Mathf.RoundToInt(8 * Mathf.Max(1, _gm.RanchStar));
                    _gm.Gold += bonus;
                    pen.fertilizerBoostLeft = Mathf.Max(pen.fertilizerBoostLeft, 12f);
                    _gm.V10CashPicked(poop.pos + Vector3.up * 0.25f, bonus);
                    _gm.AddPopup(poop.pos + Vector3.up * 0.9f, $"🌱 加速肥 +{bonus}G", new Color(0.56f, 0.98f, 0.56f));
                    _gm.NotifyUiDirty();
                }

                float fertMult = pen.fertilizerBoostLeft > 0f ? 1.6f : 1f;
                float prodRate = waterwheelMult * fertMult;
                float animalSoftPushR = isCow ? 1.10f : (isSheep ? 0.90f : 0.72f);
                float animalSepDist = isCow ? 1.75f : (isSheep ? 1.25f : 0.82f);
                float troughSpread = isCow ? 0.95f : (isSheep ? 0.78f : 0.58f);
                int eggCap = 6 + Mathf.Max(0, pen.animals.Count - 3);
                bool playerInPen = IsPointInV10WalkRects(pen, playerPos, 0.65f);
                float maxProdProgress = 0f;

                // 计算食槽切线方向，方便多只动物在槽前错开站位防叠罗汉。
                Vector3 troughDir = pen.eatAnchorPos - pen.troughPos;
                troughDir.y = 0f;
                if (troughDir.sqrMagnitude < 0.01f) troughDir = Vector3.back;
                else troughDir.Normalize();
                Vector3 troughTangent = new Vector3(-troughDir.z, 0f, troughDir.x);

                for (int ai = 0; ai < pen.animals.Count; ai++)
                {
                    var a = pen.animals[ai];

                    // 软碰撞：仅当动物贴到玩家脚底时轻柔让路，杜绝卡人卡鸡。
                    float pdx = a.position.x - playerPos.x;
                    float pdz = a.position.z - playerPos.z;
                    float pDistSq = pdx * pdx + pdz * pdz;
                    float pDist = Mathf.Sqrt(pDistSq);
                    if (pDistSq < animalSoftPushR * animalSoftPushR)
                    {
                        float nx = pDist > 0.001f ? pdx / pDist : Mathf.Cos(ai * 2.1f);
                        float nz = pDist > 0.001f ? pdz / pDist : Mathf.Sin(ai * 2.1f);
                        float pushStep = Mathf.Max(0.02f, (animalSoftPushR - pDist) * 5.5f * dt);
                        a.position.x += nx * pushStep;
                        a.position.z += nz * pushStep;
                        ClampV10AnimalInsidePen(ref a.position, pen);
                    }

                    // 剪毛 / 挤奶（走近即收，羊毛瞬间缩回 50% 重长，30% 触发亲手照料双倍暴击 + 开心蹦跳）。
                    if (a.state == "ready")
                    {
                        float harvestR = isCow ? 1.85f : 1.65f;
                        bool playerCanTake = BagCount + _bagInbound < BagCapacity || (BarnBuilt && BarnTotal < RanchV10Rules.BarnCapacity);
                        if (playerCanTake && FlatDistance(playerPos, a.position) <= harvestR)
                        {
                            int outRes = pen.outputResource;
                            bool careCrit = UnityEngine.Random.value < 0.30f;
                            int yieldQty = careCrit ? 2 : 1;
                            _bagInbound += yieldQty;
                            SpawnResourceFlight(a.position + Vector3.up * 0.7f, playerPos + Vector3.up, outRes, () =>
                            {
                                _bagInbound = Mathf.Max(0, _bagInbound - yieldQty);
                                AddToBagOrOverflow(outRes, yieldQty);
                                _gm.NotifyUiDirty();
                            }, true);
                            a.joyHopTimer = 1.0f;
                            if (careCrit)
                            {
                                _gm.V10PlayProduceSparkle(a.position + Vector3.up * 0.9f, 7);
                                _gm.AddPopup(a.position + Vector3.up * 1.45f, $"💖 亲手照料 +{yieldQty}{RanchV10Rules.ResourceIcons[outRes]}", new Color(1f, 0.62f, 0.78f));
                            }
                            else
                            {
                                _gm.AddPopup(a.position + Vector3.up * 1.35f, $"+1{RanchV10Rules.ResourceIcons[outRes]}", new Color(1f, 0.96f, 0.72f));
                            }
                            _gm.V10PlayPop(_collectionCombo++);
                            _collectionComboTimer = 0.55f;
                            a.state = "hungry";
                            a.readyAutoTimer = 0f;
                        }
                    }

                    if (a.state == "hungry")
                    {
                        bool eggFull = isChicken && pen.groundEggs.Count >= eggCap && pallet.count >= pallet.Capacity;
                        if (!eggFull && pen.feed > 0)
                        {
                            // 优先铁律：槽内有饲料时无条件优先去吃槽，并按槽切线错开站位。
                            float offset = ((ai % 3) - 1) * troughSpread;
                            Vector3 eatSlot = pen.eatAnchorPos + troughTangent * offset;
                            ClampV10AnimalInsidePen(ref eatSlot, pen);
                            a.target = eatSlot;
                            float eatWalkSpd = isChicken ? 2.4f : (isSheep ? 2.15f : 1.95f);
                            if (MoveV10Animal(ref a.position, ref a.yawDeg, eatSlot, eatWalkSpd, dt) < 0.62f && pen.feed > 0)
                            {
                                pen.feed--;
                                a.state = "eating";
                                a.eatTimer = 1.45f;
                                a.target = a.position;
                            }
                        }
                        else if (playerInPen)
                        {
                            // 槽空且玩家进圈 -> 饥饿动物按黄金角错开围随玩家讨食。
                            float ringAng = ai * 2.39996f;
                            float ringR = animalSepDist * 0.95f;
                            Vector3 followTarget = new Vector3(playerPos.x + Mathf.Cos(ringAng) * ringR, 0.04f, playerPos.z + Mathf.Sin(ringAng) * ringR);
                            ClampV10AnimalInsidePen(ref followTarget, pen);
                            float distToSlot = FlatDistance(a.position, followTarget);
                            float followSpd = isChicken ? 2.7f : (isSheep ? 2.3f : 2.0f);
                            if (distToSlot > 0.35f)
                            {
                                a.target = followTarget;
                                MoveV10Animal(ref a.position, ref a.yawDeg, followTarget, followSpd, dt);
                            }
                            else
                            {
                                a.target = a.position;
                                float lookYaw = Mathf.Atan2(playerPos.x - a.position.x, playerPos.z - a.position.z) * Mathf.Rad2Deg;
                                a.yawDeg = Mathf.MoveTowardsAngle(a.yawDeg, lookYaw, 320f * dt);
                            }
                        }
                        else
                        {
                            RoamV10Animal(a, pen, isChicken ? 0.85f : (isSheep ? 0.68f : 0.55f), dt);
                        }
                    }
                    else if (a.state == "eating")
                    {
                        // 站在食槽前低头进食 1.45s（触发奶牛 Cow_Eat / 小鸡啄食动作）。
                        a.target = a.position;
                        float lookTrough = Mathf.Atan2(pen.troughPos.x - a.position.x, pen.troughPos.z - a.position.z) * Mathf.Rad2Deg;
                        a.yawDeg = Mathf.MoveTowardsAngle(a.yawDeg, lookTrough, 340f * dt);
                        a.eatTimer -= dt;
                        if (a.eatTimer <= 0f)
                        {
                            a.state = "producing";
                            a.prodTimer = pen.processSeconds;
                            a.target = SampleOpenV10RoamTarget(pen);
                            a.wanderTimer = UnityEngine.Random.Range(2.0f, 4.5f);
                        }
                    }
                    else if (a.state == "producing")
                    {
                        // 吃饱产蛋/产毛/产奶中：玩家靠近时俏皮闪避逃离（遇墙切线滑动，绝不越狱）。
                        const float fleeR = 2.75f;
                        if (pDist < fleeR)
                        {
                            float fx = pDist > 0.001f ? pdx / pDist : Mathf.Cos(ai * 2.1f);
                            float fz = pDist > 0.001f ? pdz / pDist : Mathf.Sin(ai * 2.1f);
                            Vector3 fleeTarget = new Vector3(a.position.x + fx * 3.0f, 0.04f, a.position.z + fz * 3.0f);
                            ClampV10AnimalInsidePen(ref fleeTarget, pen);
                            if (FlatDistance(a.position, fleeTarget) < 0.35f)
                            {
                                float tx = -fz, tz = fx;
                                Vector3 candA = new Vector3(a.position.x + tx * 2.4f, 0.04f, a.position.z + tz * 2.4f);
                                Vector3 candB = new Vector3(a.position.x - tx * 2.4f, 0.04f, a.position.z - tz * 2.4f);
                                ClampV10AnimalInsidePen(ref candA, pen);
                                ClampV10AnimalInsidePen(ref candB, pen);
                                fleeTarget = FlatDistance(candA, playerPos) >= FlatDistance(candB, playerPos) ? candA : candB;
                            }
                            float fleeSpd = isChicken ? 3.6f : (isSheep ? 3.1f : 2.6f);
                            a.target = fleeTarget;
                            MoveV10Animal(ref a.position, ref a.yawDeg, fleeTarget, fleeSpd, dt);
                        }
                        else
                        {
                            RoamV10Animal(a, pen, isChicken ? 0.95f : (isSheep ? 0.78f : 0.65f), dt);
                        }

                        a.prodTimer -= dt * prodRate;
                        float prog = pen.processSeconds - Mathf.Max(0f, a.prodTimer);
                        if (prog > maxProdProgress) maxProdProgress = prog;

                        if (a.prodTimer <= 0f)
                        {
                            if (pen.poops.Count < 5 && UnityEngine.Random.value < 0.35f)
                            {
                                SpawnV10Poop(pen, a.position + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), 0f, UnityEngine.Random.Range(-0.5f, 0.5f)));
                            }
                            if (isChicken)
                            {
                                if (pen.groundEggs.Count < eggCap)
                                    SpawnV10GroundEgg(pen, a.position + new Vector3(UnityEngine.Random.Range(-0.55f, 0.55f), 0f, UnityEngine.Random.Range(-0.55f, 0.55f)));
                                else if (pallet.count < pallet.Capacity)
                                {
                                    var targetPallet = pallet;
                                    SpawnResourceFlight(a.position + Vector3.up * 0.4f, pallet.Position + Vector3.up * 0.35f, pen.outputResource, () => AddPallet(targetPallet.resource, 1));
                                }
                                a.state = "hungry";
                            }
                            else
                            {
                                a.state = "ready";
                                a.readyAutoTimer = 7.0f;
                                _gm.V10PlayProduceSparkle(a.position + Vector3.up * 0.65f, 5);
                            }
                        }
                    }
                    else if (a.state == "ready")
                    {
                        // 已成熟待剪毛/挤奶：轻微闪避（慢于主角方便追上），7 秒后若托盘有空则自动送入托盘防止 V10 产线停摆。
                        const float fleeR = 2.35f;
                        if (pDist < fleeR)
                        {
                            float fx = pDist > 0.001f ? pdx / pDist : Mathf.Cos(ai * 2.1f);
                            float fz = pDist > 0.001f ? pdz / pDist : Mathf.Sin(ai * 2.1f);
                            Vector3 fleeTarget = new Vector3(a.position.x + fx * 2.4f, 0.04f, a.position.z + fz * 2.4f);
                            ClampV10AnimalInsidePen(ref fleeTarget, pen);
                            float fleeSpd = isSheep ? 2.15f : 1.90f;
                            a.target = fleeTarget;
                            MoveV10Animal(ref a.position, ref a.yawDeg, fleeTarget, fleeSpd, dt);
                        }
                        else
                        {
                            RoamV10Animal(a, pen, 0.48f, dt);
                        }

                        a.readyAutoTimer -= dt;
                        if (a.readyAutoTimer <= 0f && pallet.count < pallet.Capacity)
                        {
                            var targetPallet = pallet;
                            SpawnResourceFlight(a.position + Vector3.up * 0.7f, pallet.Position + Vector3.up * 0.35f, pen.outputResource, () => AddPallet(targetPallet.resource, 1));
                            a.state = "hungry";
                        }
                    }

                    ClampV10AnimalInsidePen(ref a.position, pen);
                    ClampV10AnimalInsidePen(ref a.target, pen);
                }

                pen.timer = maxProdProgress;

                // 3) 动物间柔和分离（零 GC），防止进食/讨食/漫游/逃跑时叠成一团。
                float sepSq = animalSepDist * animalSepDist;
                for (int i = 0; i < pen.animals.Count; i++)
                {
                    var aiObj = pen.animals[i];
                    for (int j = i + 1; j < pen.animals.Count; j++)
                    {
                        var ajObj = pen.animals[j];
                        float dx = ajObj.position.x - aiObj.position.x;
                        float dz = ajObj.position.z - aiObj.position.z;
                        float dSq = dx * dx + dz * dz;
                        if (dSq < sepSq)
                        {
                            float d = Mathf.Sqrt(dSq);
                            float nx, nz;
                            if (d > 0.001f) { nx = dx / d; nz = dz / d; }
                            else
                            {
                                float ang = i * 1.9f + j * 2.7f;
                                nx = Mathf.Cos(ang); nz = Mathf.Sin(ang);
                            }
                            float push = Mathf.Min(0.18f, (animalSepDist - d) * 0.5f * Mathf.Clamp01(dt * 8.0f));
                            aiObj.position.x -= nx * push; aiObj.position.z -= nz * push;
                            ajObj.position.x += nx * push; ajObj.position.z += nz * push;
                            ClampV10AnimalInsidePen(ref aiObj.position, pen);
                            ClampV10AnimalInsidePen(ref ajObj.position, pen);
                        }
                    }
                }

                // 4) 同步动物动画、羊毛球动态缩放、食槽麦粒升降与贴地平整阴影。
                SyncTroughFeedVisual(pen, dt);
                SyncV10AnimalVisuals(pen, pi, dt);
            }
        }

        /// <summary>食槽内动态草料/麦粒堆：随 feed/FeedCapacity 升降，每次投喂落料时触发 Q 弹回弹（零场景改动）。</summary>
        private void SyncTroughFeedVisual(V10PenRuntime pen, float dt)
        {
            if (pen.troughPos.sqrMagnitude < 0.01f) return;
            if (pen.feedFillVisual == null)
            {
                Color grainCol = pen.key == "Chicken"
                    ? new Color(0.95f, 0.78f, 0.24f)
                    : (pen.key == "Sheep" ? new Color(0.45f, 0.80f, 0.28f) : new Color(0.56f, 0.36f, 0.76f));
                Vector3 moundSize = pen.key == "Cow"
                    ? new Vector3(1.18f, 0.42f, 0.62f)
                    : (pen.key == "Sheep" ? new Vector3(1.02f, 0.36f, 0.56f) : new Vector3(0.76f, 0.30f, 0.48f));
                Transform mound = Own(_gm.V10SpawnPrimitive("V10_TroughFeed_" + pen.key, PrimitiveType.Sphere,
                    pen.troughPos + Vector3.up * 0.38f, moundSize, grainCol));
                if (mound == null) return;
                pen.feedFillVisual = mound;
                pen.feedFillBaseScale = moundSize;
            }
            float ratio = Mathf.Clamp01(pen.feed / (float)Mathf.Max(1, pen.FeedCapacity));
            bool show = ratio > 0.01f;
            if (pen.feedFillVisual.gameObject.activeSelf != show)
                pen.feedFillVisual.gameObject.SetActive(show);
            if (!show) return;

            float bounce = 0f;
            if (pen.troughBounceTimer > 0f)
            {
                pen.troughBounceTimer = Mathf.Max(0f, pen.troughBounceTimer - dt * 5.0f);
                bounce = Mathf.Sin(pen.troughBounceTimer * Mathf.PI) * 0.24f;
            }
            float sy = Mathf.Lerp(0.28f, 1.0f, ratio) * (1f + bounce);
            float sxz = Mathf.Lerp(0.72f, 1.06f, ratio) * (1f - bounce * 0.35f);
            Vector3 targetScale = new Vector3(pen.feedFillBaseScale.x * sxz, pen.feedFillBaseScale.y * sy, pen.feedFillBaseScale.z * sxz);
            pen.feedFillVisual.localScale = Vector3.Lerp(pen.feedFillVisual.localScale, targetScale, Mathf.Clamp01(dt * 12f));
            pen.feedFillVisual.position = new Vector3(pen.troughPos.x, 0.30f + ratio * 0.14f, pen.troughPos.z);
        }

        private static void SyncV10AnimalVisuals(V10PenRuntime pen, int pi, float dt)
        {
            bool isChicken = pen.key == "Chicken";
            bool isSheep = pen.key == "Sheep";
            float spd = isChicken ? 8.8f : (isSheep ? 5.6f : 3.6f);

            for (int ai = 0; ai < pen.animals.Count; ai++)
            {
                var a = pen.animals[ai];
                if (a.visual == null) continue;

                float phase = Time.time * spd + ai * 1.73f + pi * 0.97f;
                bool isEating = a.state == "eating";
                bool moving = !isEating && Time.time >= a.idleUntil && FlatDistance(a.position, a.target) > 0.25f;
                bool nearTrough = isEating || (!moving && FlatDistance(a.position, pen.troughPos) < 1.50f);

                if (a.anim == null && a.henHead == null) a.anim = a.visual.GetComponentInChildren<Animator>(true);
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

                if (a.joyHopTimer > 0f)
                {
                    a.joyHopTimer = Mathf.Max(0f, a.joyHopTimer - dt * 2.8f);
                    hopY += Mathf.Sin(a.joyHopTimer * Mathf.PI) * (isChicken ? 0.30f : 0.20f);
                    squashY *= 1f + Mathf.Sin(a.joyHopTimer * Mathf.PI) * 0.12f;
                }

                bool layingSoon = isChicken && a.state == "producing" && a.prodTimer > 0f && a.prodTimer < 0.85f;
                if (layingSoon)
                {
                    // 鸡只下蛋前“蹲窝蓄力抖动”演出
                    float wiggle = Mathf.Sin(Time.time * 34f + ai * 2.1f);
                    squashY = 0.78f + wiggle * 0.05f;
                    rollTilt = wiggle * 10f;
                    pitchTilt = 8f;
                }
                else if (hasRigAnim)
                {
                    // 骨骼动画（奶牛 AC_Cow / 绵羊 AC_Sheep）：由骨骼驱动 Idle/Walk/Eat，叠加成熟 Q 弹呼吸反馈。
                    if (a.state == "ready")
                    {
                        float pulse = Mathf.Sin(phase * 0.85f);
                        squashY = 1f + pulse * 0.045f;
                    }
                }
                else if (moving)
                {
                    // 无骨骼小鸡（PF_Meshy_Chicken）：完整 V9 跳跃行走 + 俯仰左右摇摆 + 体积守恒挤压拉伸。
                    float bounce = Mathf.Abs(Mathf.Sin(phase));
                    hopY = bounce * (isChicken ? 0.16f : (isSheep ? 0.11f : 0.07f));
                    pitchTilt = Mathf.Sin(phase) * (isChicken ? 12f : (isSheep ? 6f : 4.5f));
                    rollTilt = Mathf.Cos(phase) * (isChicken ? 9f : (isSheep ? 8f : 4.5f));
                    squashY = 0.95f + bounce * 0.10f;
                }
                else if (nearTrough)
                {
                    // 食槽前有节奏低头啄食。
                    float peck = Mathf.Max(0f, Mathf.Sin(phase * 1.35f));
                    pitchTilt = peck * (isChicken ? 28f : 16f);
                    hopY = peck * (isChicken ? 0.04f : 0.015f);
                    squashY = 1f - peck * 0.07f;
                }
                else
                {
                    // 原地待机呼吸 + 小鸡啄地与轻跳 + 成熟轻快弹跳。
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

                if (a.henHead != null)
                {
                    float peck = Mathf.Clamp01(pitchTilt/27);
                    float glance = Mathf.Sin(phase*0.39f)*Mathf.Sin(phase*0.82f);
                    a.henHead.localRotation = Quaternion.Euler(pitchTilt*0.88f,
                        glance*(moving ? 11 : 32)*(1-peck),-rollTilt);
                    a.henHead.localPosition = new Vector3(0,0.455f-peck*0.13f+Mathf.Sin(phase*2)*0.014f,
                        0.148f+0.075f*peck);
                    pitchTilt *= 0.49f;
                    hopY *= 0.57f;
                }
                float invXZ = 1f / Mathf.Sqrt(Mathf.Clamp(squashY, 0.85f, 1.15f));
                a.visual.position = new Vector3(a.position.x, a.position.y + hopY, a.position.z);
                a.visual.rotation = Quaternion.Euler(pitchTilt, a.yawDeg, rollTilt);
                Vector3 bs = a.baseScale.sqrMagnitude > 0.0001f ? a.baseScale : Vector3.one;
                a.visual.localScale = new Vector3(bs.x * invXZ, bs.y * squashY, bs.z * invXZ);

                // 贴地平整阴影：跳跃/啄地时阴影严格贴地并微微缩放，杜绝随身体倾倒。
                if (a.shadowVisual == null)
                {
                    a.shadowVisual = a.visual.Find("BlobShadow");
                    if (a.shadowVisual != null) a.shadowBaseLocalScale = a.shadowVisual.localScale;
                }
                if (a.shadowVisual != null)
                {
                    float shrink = Mathf.Clamp(1f - hopY * 0.85f, 0.72f, 1f);
                    a.shadowVisual.position = new Vector3(a.position.x, 0.056f, a.position.z);
                    a.shadowVisual.rotation = Quaternion.Euler(90f, a.yawDeg, 0f);
                    a.shadowVisual.localScale = a.shadowBaseLocalScale * shrink;
                }

                // 绵羊动态毛球：刚剪完缩至 50%，产毛期平滑长回 50% -> 100%，成熟时蓬松满毛！
                if (a.woolShell != null)
                {
                    float prodRatio = 1f - Mathf.Clamp01(a.prodTimer / Mathf.Max(0.5f, pen.processSeconds));
                    float targetWoolRatio = a.state == "ready" ? 1f
                        : (a.state == "producing" ? Mathf.Clamp01(0.50f + 0.50f * prodRatio) : 0.50f);
                    Vector3 tgtScale = a.woolBaseScale * targetWoolRatio;
                    a.woolShell.localScale = Vector3.Lerp(a.woolShell.localScale, tgtScale, Mathf.Clamp01(dt * 10f));
                }
            }
        }

        private void UpdateFeederInteractions(float dt)
        {
            for (int i = 0; i < Pens.Count; i++)
            {
                var pen = Pens[i];
                if (!IsPenUnlocked(pen.key)) continue;
                bool nearPad = pen.pad != null && FlatDistance(_gm.PlayerPos, pen.pad.position) <= 1.95f;
                bool nearTrough = pen.troughPos.sqrMagnitude > 0.01f && FlatDistance(_gm.PlayerPos, pen.troughPos) <= 2.45f;
                if (!nearPad && !nearTrough) continue;
                bool useStored = pen.key == "Chicken" && _storedWheat > 0;
                if ((!useStored && Bag[pen.inputResource] <= 0) || pen.feed + pen.feedInFlight >= pen.FeedCapacity) continue;
                pen.feedInFlight++;
                if (useStored) _storedWheat--;
                else Bag[pen.inputResource]--;
                Vector3 start = _gm.PlayerPos + Vector3.up;
                Vector3 end = pen.troughPos.sqrMagnitude > 0.01f ? pen.troughPos + Vector3.up * 0.45f : pen.pad.position + Vector3.up * 0.65f;
                var target = pen;
                SpawnResourceFlight(start, end, pen.inputResource, () =>
                {
                    if (target.key == "Chicken") _chickenFed = true;
                    bool wasEmpty = target.feed <= 0;
                    target.feedInFlight = Mathf.Max(0, target.feedInFlight - 1);
                    target.feed = Mathf.Min(target.FeedCapacity, target.feed + 1);
                    target.troughBounceTimer = 1.0f;
                    if (wasEmpty)
                    {
                        for (int aIdx = 0; aIdx < target.animals.Count; aIdx++)
                            if (target.animals[aIdx].state == "hungry")
                                target.animals[aIdx].joyHopTimer = 1.0f;
                    }
                });
                _gm.V10PlayPop(pen.feed + pen.feedInFlight);
                if (_farmMotion == null || !_farmMotion.PlayFarmAction(FarmAction.Feed))
                    _gm.V10TriggerPlayerFeedToss();
            }
        }

        private void TickMachines(float dt)
        {
            float speed = _waterwheelLeft > 0f ? 2f : 1f;
            for (int i = 0; i < Machines.Count; i++)
            {
                var machine = Machines[i];
                var v103Ws = FindV103Workshop(machine.key);
                if (v103Ws != null)
                {
                    // V10.3 统一由 _v103Workshops 负责吞吐与加工，旧 Machine 仅同步状态供锯片/动画读取，杜绝双工坊抢料
                    machine.built = v103Ws.built;
                    machine.IsWorking = v103Ws.IsWorking;
                    machine.timer = v103Ws.timer;
                    continue;
                }
                machine.IsWorking = false;
                if (!machine.built) { machine.timer = 0f; continue; }
                var pallet = Pallets[machine.outputResource];
                bool hasInput = machine.inputs[machine.inputA] >= machine.amountA && (machine.inputB < 0 || machine.inputs[machine.inputB] >= machine.amountB);
                // 加工类产品不设上限，只要有原料就持续按 CD 加工
                if (hasInput)
                {
                    machine.IsWorking = true;
                    machine.timer += dt * speed;
                    if (machine.timer >= machine.processSeconds)
                    {
                        machine.timer -= machine.processSeconds;
                        machine.inputs[machine.inputA] -= machine.amountA;
                        if (machine.inputB >= 0) machine.inputs[machine.inputB] -= machine.amountB;
                        var target = pallet;
                        SpawnResourceFlight(machine.Position + Vector3.up, pallet.Position + Vector3.up * 0.4f, machine.outputResource, () => AddPallet(target.resource, machine.outputAmount));
                    }
                }
                else machine.timer = 0f;
            }
        }

        private void InitializeHayBaler()
        {
            _hayBalerWorldPos = _nodes.V105HayBalerAnchor != null
                ? new Vector3(_nodes.V105HayBalerAnchor.position.x, 0.04f, _nodes.V105HayBalerAnchor.position.z)
                : new Vector3(-11f, 0.04f, -43f);
            _hayBalerInput = 0;
            _hayBalerInbound = 0;
            _hayBalerOutput = 0;
            _hayBalerTimer = 0f;
            _hayBalerAssisting = false;

            // 在南岸起步区 (-11, -43) 搭建低面干草打包机（主体 + 吐草口 + 6 个成品干草捆堆叠位）
            var root = new GameObject("V10_StarterHayBaler").transform;
            root.position = HayBalerWorldPos;
            Own(root);
            _hayBalerVisual = root;
            _hayBalerBaseScale = Vector3.one;

            if (_balerMesh == null) _balerMesh = StarterArt.Workshop(false);
            AttachStarterArt(root, _balerMesh);

            Vector3 trayOrigin = HayBalerWorldPos + new Vector3(2.15f, 0.04f, 0f);
            for (int i = 0; i < _hayBalerOutSlots.Length; i++)
            {
                Vector3 local = new Vector3((i % 2) * 0.48f - 0.24f, 0.16f + (i / 2) * 0.26f, ((i % 3) - 1) * 0.22f);
                Transform bale = _gm.V10SpawnPrimitive("Baler_OutBale_" + i, PrimitiveType.Cube, trayOrigin + local, new Vector3(0.42f, 0.24f, 0.30f), new Color(0.94f, 0.78f, 0.26f));
                if (bale != null)
                {
                    bale.SetParent(root, true);
                    bale.gameObject.SetActive(false);
                }
                _hayBalerOutSlots[i] = bale;
            }
        }

        private void SyncHayBalerOutputVisuals()
        {
            int visible = _hayBalerOutput <= 0 ? 0 : Mathf.Clamp(_hayBalerOutput, 1, _hayBalerOutSlots.Length);
            for (int i = 0; i < _hayBalerOutSlots.Length; i++)
                if (_hayBalerOutSlots[i] != null) _hayBalerOutSlots[i].gameObject.SetActive(i < visible);
        }

        private void TickHayBaler(float dt)
        {
            if (_hayBalerVisual == null) return;
            Vector3 playerPos = _gm.PlayerPos;
            float distBody = FlatDistance(playerPos, HayBalerWorldPos);
            Vector3 padPos = HayBalerWorldPos + new Vector3(0f, 0f, 1.55f);
            float distPad = FlatDistance(playerPos, padPos);
            Vector3 trayPos = HayBalerWorldPos + new Vector3(2.15f, 0.04f, 0f);
            float distTray = FlatDistance(playerPos, trayPos);
            bool nearBaler = distBody <= 3.1f || distPad <= 2.4f;

            // 1. 仅接受荒地开荒获得的「野草」(WildGrass)，小麦专用于喂鸡！无上限限制
            int feedRes = Bag[(int)RanchV10Resource.WildGrass] > 0 ? (int)RanchV10Resource.WildGrass : -1;
            if (nearBaler && feedRes >= 0)
            {
                _hayBalerInputCd -= dt;
                if (_hayBalerInputCd <= 0f)
                {
                    _hayBalerInputCd = 0.08f;
                    Bag[feedRes]--;
                    _hayBalerInbound++;
                    int capturedRes = feedRes;
                    SpawnResourceFlight(playerPos + Vector3.up, HayBalerWorldPos + Vector3.up * 1.15f, capturedRes, () =>
                    {
                        _hayBalerInbound = Mathf.Max(0, _hayBalerInbound - 1);
                        _hayBalerInput++;
                    });
                    _gm.V10PlayPop(2);
                }
            }
            else _hayBalerInputCd = 0f;

            // 2. 自动打包：2 🌿/🌾 → 1 干草捆（3s CD，无产出上限；站近搭把手 ×2.5！）
            if (HayBalerIsWorking)
            {
                _hayBalerAssisting = nearBaler;
                float speed = (_waterwheelLeft > 0f ? 2f : 1f) * (_hayBalerAssisting ? 2.5f : 1f);
                if (_hayBalerAssisting)
                {
                    _hayBalerAssistFxCd -= dt;
                    if (_hayBalerAssistFxCd <= 0f)
                    {
                        _hayBalerAssistFxCd = 0.65f;
                        _gm.V10PlayProduceSparkle(HayBalerWorldPos + Vector3.up * 1.15f, 4);
                    }
                }
                float pulse = 1f + Mathf.Sin(Time.time * 12f) * 0.055f;
                _hayBalerVisual.localScale = new Vector3(_hayBalerBaseScale.x * pulse, _hayBalerBaseScale.y / Mathf.Sqrt(pulse), _hayBalerBaseScale.z * pulse);

                _hayBalerTimer += dt * speed;
                if (_hayBalerTimer >= HayBalerProcessSec)
                {
                    _hayBalerTimer = 0f;
                    _hayBalerInput = Mathf.Max(0, _hayBalerInput - 2);
                    SpawnResourceFlight(HayBalerWorldPos + new Vector3(1.1f, 0.7f, 0f), trayPos + Vector3.up * 0.35f, (int)RanchV10Resource.HayBale, () =>
                    {
                        _hayBalerOutput++;
                        SyncHayBalerOutputVisuals();
                    });
                    _gm.AddPopup(trayPos + Vector3.up * 1.1f, "+1🟨 干草捆", new Color(1f, 0.88f, 0.28f));
                }
            }
            else
            {
                _hayBalerAssisting = false;
                _hayBalerTimer = 0f;
                _hayBalerVisual.localScale = Vector3.Lerp(_hayBalerVisual.localScale, _hayBalerBaseScale, Mathf.Clamp01(dt * 10f));
            }

            // 3. 走近出草托盘自动把干草捆收入背包，拿去 1 号摊卖钱！
            if (_hayBalerOutput > 0 && (distTray <= 2.6f || nearBaler))
            {
                int free = BagCapacity - BagCount - _bagInbound;
                if (free > 0)
                {
                    _hayBalerCollectCd -= dt;
                    if (_hayBalerCollectCd <= 0f)
                    {
                        _hayBalerCollectCd = 0.07f;
                        _hayBalerOutput--;
                        SyncHayBalerOutputVisuals();
                        _bagInbound++;
                        SpawnResourceFlight(trayPos + Vector3.up * 0.35f, playerPos + Vector3.up, (int)RanchV10Resource.HayBale, () =>
                        {
                            _bagInbound = Mathf.Max(0, _bagInbound - 1);
                            AddToBagOrOverflow((int)RanchV10Resource.HayBale, 1);
                            _gm.NotifyUiDirty();
                        }, true);
                        _gm.V10PlayPop(_collectionCombo++);
                        _collectionComboTimer = 0.55f;
                    }
                }
            }
            else _hayBalerCollectCd = 0f;
        }

        private void UpdateMachineInputInteractions(float dt)
        {
            for (int i = 0; i < Machines.Count; i++)
            {
                var m = Machines[i];
                if (IsWorkshopManagedByV103(m.key)) continue;
                if (!m.built || m.pad == null || FlatDistance(_gm.PlayerPos, m.Position) > 2.2f) continue;
                m.inputTimer -= dt;
                if (m.inputTimer > 0f) continue;
                m.inputTimer = 0.08f;
                int resource = -1;
                // 加工类工坊原料不设上限
                if (Bag[m.inputA] > 0) resource = m.inputA;
                else if (m.inputB >= 0 && Bag[m.inputB] > 0) resource = m.inputB;
                if (resource < 0) continue;
                Bag[resource]--;
                m.inbound[resource]++;
                var target = m;
                SpawnResourceFlight(_gm.PlayerPos + Vector3.up, m.Position + Vector3.up * 0.8f, resource, () =>
                {
                    target.inbound[resource] = Mathf.Max(0, target.inbound[resource] - 1);
                    target.inputs[resource]++;
                });
            }
        }

        private void TickMachineVisuals(float dt)
        {
            if (_nodes.WaterwheelPivot != null)
                _nodes.WaterwheelPivot.Rotate(0f, 0f, (_waterwheelLeft > 0f ? 150f : 32f) * dt, Space.Self);
            if (_nodes.SawBladePivot != null)
            {
                var sawmill = GetMachine("sawmill");
                if (sawmill != null && sawmill.IsWorking) _nodes.SawBladePivot.Rotate(0f, 0f, 420f * dt, Space.Self);
            }
        }

        private void UpdateObstacleInteractions(float dt)
        {
            for (int i = 0; i < Obstacles.Count; i++)
            {
                var obstacle = Obstacles[i];
                if (obstacle.cleared || obstacle.visual == null) continue;
                obstacle.warningTimer = Mathf.Max(0f, obstacle.warningTimer - dt);
                if (FlatDistance(_gm.PlayerPos, obstacle.Position) > 1.8f)
                {
                    obstacle.attackTimer = 0f;
                    continue;
                }
                int level = GetToolLevel(obstacle.tool);
                if (level < obstacle.requiredLevel)
                {
                    if (obstacle.warningTimer <= 0f)
                    {
                        obstacle.warningTimer = 3f;
                        _gm.AddPopup(_gm.PlayerPos + Vector3.up * 1.8f, $"需升级 {GetToolName(obstacle.tool)} Lv.{obstacle.requiredLevel}（前往铁匠铺）", new Color(1f, 0.75f, 0.28f));
                    }
                    continue;
                }
                obstacle.attackTimer -= dt;
                if (obstacle.attackTimer > 0f) continue;
                obstacle.attackTimer = Mathf.Max(0.22f, 0.72f - level * 0.10f);
                obstacle.hp = Mathf.Max(0f, obstacle.hp - (1f + (level - 1) * 0.5f));
                int drop = obstacle.tool == RanchV10Tool.Axe ? (int)RanchV10Resource.Log : (int)RanchV10Resource.Stone;
                Vector3 hitPos = obstacle.Position + Vector3.up * 0.7f;
                SpawnResourceFlight(hitPos, _gm.PlayerPos + Vector3.up, drop, () => AddToBagOrOverflow(drop, 1), true);
                _gm.V10PlayObstacleHit(hitPos, obstacle.tool == RanchV10Tool.Axe);
                _gm.AddPopup(hitPos, $"{GetToolName(obstacle.tool)} {obstacle.hp:0}/{obstacle.maxHp:0}", Color.white);
                if (obstacle.hp > 0f) continue;

                obstacle.cleared = true;
                obstacle.visual.gameObject.SetActive(false);
                if (obstacle.groupIndex >= 0 && obstacle.subplotIndex >= 0)
                {
                    int plot = RanchV10Nodes.PlotIndex(obstacle.groupIndex, obstacle.subplotIndex);
                    UnlockedPlots[plot] = true;
                    if (_nodes.SubPlots[plot] != null) _nodes.SubPlots[plot].gameObject.SetActive(true);
                    if (obstacle.groupIndex >= 4)
                    {
                        var pen = Pens.Find(p => p.group == obstacle.groupIndex);
                        if (pen != null)
                        {
                            RefreshPenBoundsAndObstacles(pen);
                            EnsureAnimalCount(pen);
                        }
                    }
                }
                SyncGrassUnlocks();
                ApplyAllVisibility();
                _gm.V10PlayUpgrade(obstacle.Position + Vector3.up);
                _gm.ShowToast($"🌱 {obstacle.group}新地块已开放！获得清障材料");
                _gm.SaveAutoNow();
                RefreshActivePads();
            }
        }

        private void SpawnWorker(int assignment, float stamina, float buff)
        {
            Vector3 position = _nodes.Canteen != null ? _nodes.Canteen.position : _gm.PlayerPos;
            position += new Vector3((Workers.Count % 3 - 1) * 0.55f, 0.04f, 0f);
            position.y = 0.04f;
            // 按主角 1.80m 身高锚点归一化：员工统一身高 1.72m。
            Transform visual = Own(_gm.V10SpawnByHeight("V10_Worker", _gm.Bindings?.prefabFarmer, position, 1.72f, 0f, Color.white));
            DressVillager(visual,(Look)((int)Look.Wheat + Workers.Count % StaffCount));
            var worker = new V10WorkerRuntime
            {
                assignment = Mathf.Clamp(assignment, 0, 2), stamina = Mathf.Clamp(stamina, 0f, 100f), buffLeft = Mathf.Max(0f, buff),
                position = position, target = position, visual = visual,
                motion = visual != null ? visual.GetComponentInChildren<CozyMeshyPlayerMotion>(true) : null
            };
            if (worker.motion == null && visual != null && visual.GetComponentInChildren<Animator>(true) != null)
                worker.motion = visual.gameObject.AddComponent<CozyMeshyPlayerMotion>();
            worker.motion?.BindFarm(this,null);
            Workers.Add(worker);
        }

        private void TickWorkers(float dt)
        {
            var grass = _gm.Bindings?.grassSystem;
            float npcBaseSpeed = GetNpcMoveSpeed();
            for (int i = 0; i < Workers.Count; i++)
            {
                var worker = Workers[i];
                if (worker.buffLeft > 0f) worker.buffLeft = Mathf.Max(0f, worker.buffLeft - dt);
                float efficiency = worker.buffLeft > 0f ? 1.3f : 1f;
                float workerSpeed = npcBaseSpeed * efficiency;
                if (worker.state != "Resting") worker.stamina = Mathf.Max(0f, worker.stamina - dt * 0.22f);
                if (worker.stamina <= 0f && worker.state != "ToCanteen" && worker.state != "Resting")
                {
                    worker.state = "ToCanteen";
                    worker.snackConsumed = false;
                    worker.snackAteApple = false;
                    worker.target = CanteenSeat(i);
                    worker.motion?.TriggerWipeSweat();
                }

                if (worker.state == "ToCanteen")
                {
                    if (MoveWorker(worker, CanteenSeat(i), workerSpeed, dt))
                    {
                        worker.state = "Resting";
                        worker.motion?.TriggerOffDutyStretch();
                    }
                }
                else if (worker.state == "Resting")
                {
                    if (!worker.snackConsumed)
                    {
                        worker.snackConsumed = true;
                        worker.snackAteApple = CanteenLevel >= 3 && CanteenApples > 0;
                        if (worker.snackAteApple) CanteenApples--;
                    }
                    float recovery = RanchV10Rules.CanteenRecoveryPerSecond(CanteenLevel);
                    if (worker.snackAteApple) recovery *= 2f;
                    worker.stamina = Mathf.Min(100f, worker.stamina + recovery * dt);
                    if (worker.stamina >= 100f)
                    {
                        if (CanteenLevel >= 4) worker.buffLeft = 30f;
                        worker.state = "ToCrop";
                        worker.retargetTimer = 0f;
                        worker.motion?.TriggerVictorySpin();
                    }
                }
                else if (worker.state == "IdleFull")
                {
                    worker.motion?.SetWorking(false);
                    worker.motion?.SetCarry(worker.carried > 0);
                    worker.idleNoticeTimer -= dt;
                    if (worker.idleNoticeTimer <= 0f)
                    {
                        worker.idleNoticeTimer = 6.5f;
                        worker.motion?.TriggerWipeSweat();
                        _gm.AddPopup(worker.position + Vector3.up * 1.95f, "💤 托盘已满", new Color(1f, 0.85f, 0.42f));
                    }
                }
                else if (worker.state == "ToPallet")
                {
                    int resource = RanchV10Rules.CropResourceForGroup(worker.assignment);
                    Vector3 target = Pallets[resource].Position;
                    if (MoveWorker(worker, target, workerSpeed, dt))
                    {
                        int accepted = AddPallet(resource, worker.carried);
                        worker.carried -= accepted;
                        worker.state = worker.carried > 0 || Pallets[resource].count >= Pallets[resource].Capacity ? "IdleFull" : "ToCrop";
                        worker.retargetTimer = 0f;
                    }
                }
                else if (worker.state == "Harvest")
                {
                    int resource = RanchV10Rules.CropResourceForGroup(worker.assignment);
                    if (Pallets[resource].count + worker.carried >= Pallets[resource].Capacity)
                    {
                        worker.state = "IdleFull";
                        continue;
                    }
                    if (grass == null || worker.targetTuft < 0 || grass.Tufts == null || worker.targetTuft >= grass.Tufts.Length)
                    {
                        worker.state = "ToCrop";
                        continue;
                    }
                    Vector3 target = grass.Tufts[worker.targetTuft].WorldPos;
                    if (FlatDistance(worker.position, target) > 0.65f)
                    {
                        MoveWorker(worker, target, workerSpeed, dt);
                        continue;
                    }
                    worker.motion?.SetWorking(true);
                    worker.actionTimer -= dt * efficiency;
                    if (worker.actionTimer <= 0f)
                    {
                        worker.actionTimer = 0.65f;
                        worker.motion?.PlayFarmAction(FarmAction.Reap);
                        bool cut = grass.DamageTuftByHelper(worker.targetTuft, 10f + MowerLevel * 2f);
                        worker.stamina = Mathf.Max(0f, worker.stamina - 1.5f);
                        if (cut)
                        {
                            worker.carried++;
                            worker.motion?.SetCarry(true);
                            if (worker.carried >= 4) { worker.state = "ToPallet"; worker.motion?.SetWorking(false); }
                        }
                        if (!cut && grass.Tufts[worker.targetTuft].Hp <= 0.05f) worker.state = worker.carried > 0 ? "ToPallet" : "ToCrop";
                    }
                }
                else // ToCrop
                {
                    worker.motion?.SetWorking(false);
                    worker.motion?.SetCarry(worker.carried > 0);
                    var tile = FindWorkerTargetTile(worker.position, worker.assignment, out bool wantSow);
                    if (tile != null)
                    {
                        worker.target = tile.worldPos;
                        if (MoveWorker(worker, worker.target, workerSpeed, dt))
                        {
                            worker.motion?.SetWorking(true);
                            worker.actionTimer += dt * efficiency;
                            if (worker.actionTimer >= 0.75f)
                            {
                                worker.actionTimer = 0f;
                                WorkerCompleteFarmTile(tile, wantSow);
                                if (!wantSow)
                                {
                                    worker.carried = Mathf.Min(8, worker.carried + 3);
                                    if (worker.carried >= 6) worker.state = "ToPallet";
                                }
                            }
                        }
                        continue;
                    }
                    worker.retargetTimer -= dt;
                    if (worker.retargetTimer <= 0f || worker.targetTuft < 0)
                    {
                        worker.retargetTimer = 0.8f;
                        worker.targetTuft = grass != null ? grass.FindNearestMatureTuft(worker.position, worker.assignment) : -1;
                    }
                    if (worker.targetTuft < 0 || grass == null)
                    {
                        if (worker.carried > 0) worker.state = "ToPallet";
                        continue;
                    }
                    worker.target = grass.Tufts[worker.targetTuft].WorldPos;
                    if (MoveWorker(worker, worker.target, workerSpeed, dt)) worker.state = "Harvest";
                }
            }
        }

        private Vector3 CanteenSeat(int workerIndex)
        {
            Vector3 center = _nodes.Canteen != null ? _nodes.Canteen.position : _gm.PlayerPos;
            return center + new Vector3((workerIndex % 4 - 1.5f) * 0.45f, 0.04f, (workerIndex / 4) * 0.50f);
        }

        private bool MoveWorker(V10WorkerRuntime worker, Vector3 target, float speed, float dt)
        {
            return MoveVisual(worker.visual, ref worker.position, target, speed, dt);
        }

        private static bool MoveVisual(Transform visual, ref Vector3 position, Vector3 target, float speed, float dt)
        {
            Vector3 delta = target - position;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance <= 0.22f)
            {
                position = new Vector3(target.x, 0.04f, target.z);
                if (visual != null) visual.position = position;
                return true;
            }
            Vector3 direction = delta / distance;
            position += direction * Mathf.Min(distance, speed * dt);
            position.y = 0.04f;
            if (visual != null)
            {
                visual.position = position;
                visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(direction, Vector3.up), Mathf.Clamp01(dt * 10f));
            }
            return false;
        }

        private void UpdatePalletCollection(float dt)
        {
            for (int i = 0; i < Pallets.Count; i++)
            {
                var pallet = Pallets[i];
                if (pallet.anchor == null || pallet.resource == (int)RanchV10Resource.Barn || pallet.count <= 0 || FlatDistance(_gm.PlayerPos, pallet.Position) > 1.55f)
                {
                    pallet.collectTimer = 0f;
                    continue;
                }
                bool slotFree = RanchV10Rules.IsSlotFreeCarryMaterial(pallet.resource);
                int free = slotFree ? 1 : (BagCapacity - BagCount - _bagInbound);
                int barnFree = BarnBuilt ? RanchV10Rules.BarnCapacity - BarnTotal : 0;
                if (free <= 0 && barnFree <= 0) continue;
                pallet.collectTimer -= dt;
                if (pallet.collectTimer > 0f) continue;
                pallet.collectTimer = 0.065f;
                pallet.count--;
                SyncPalletVisual(pallet);
                int resource = pallet.resource;
                bool toBarn = !slotFree && free <= 0;
                if (!toBarn && !slotFree) _bagInbound++;
                var target = pallet;
                SpawnResourceFlight(pallet.Position + Vector3.up * 0.4f, _gm.PlayerPos + Vector3.up, resource, () =>
                {
                    if (toBarn)
                    {
                        if (BarnTotal < RanchV10Rules.BarnCapacity) Barn[resource]++;
                    }
                    else
                    {
                        if (!slotFree) _bagInbound = Mathf.Max(0, _bagInbound - 1);
                        if (!TryAddBag(resource, 1)) AddToBagOrOverflow(resource, 1);
                    }
                    WakeWorkersForResource(resource);
                }, true);
                _gm.V10PlayPop(_collectionCombo++);
                _collectionComboTimer = 0.55f;
                if (target.count == 0) WakeWorkersForResource(resource);
            }
        }

        private void WakeWorkersForResource(int resource)
        {
            for (int i = 0; i < Workers.Count; i++)
            {
                var worker = Workers[i];
                if (worker.state != "IdleFull" || RanchV10Rules.CropResourceForGroup(worker.assignment) != resource) continue;
                worker.state = worker.carried > 0 ? "ToPallet" : "ToCrop";
                worker.retargetTimer = 0f;
                worker.idleNoticeTimer = 0f;
                worker.motion?.TriggerHappyCheer();
            }
        }

        private void UpdateShelfInteractions(float dt)
        {
            for (int i = 0; i < Shelves.Count; i++)
            {
                var shelf = Shelves[i];
                if (!shelf.unlocked || shelf.pad == null || FlatDistance(_gm.PlayerPos, shelf.Position) > 1.65f) continue;
                shelf.stockTimer -= dt;
                if (shelf.stockTimer > 0f || shelf.Total + shelf.InboundTotal >= shelf.Capacity) continue;
                shelf.stockTimer = 0.075f;
                int resource = FindBagItemForShelf(shelf.id);
                if (resource < 0) continue;
                Bag[resource]--;
                shelf.inbound[resource]++;
                var target = shelf;
                SpawnResourceFlight(_gm.PlayerPos + Vector3.up, shelf.Position + Vector3.up * 0.6f, resource, () =>
                {
                    target.inbound[resource] = Mathf.Max(0, target.inbound[resource] - 1);
                    target.items[resource]++;
                    ClampShelf(target);
                    SyncShelfVisual(target);
                });
            }
        }

        private int SellableCount(int resource)
        {
            // 第一次升级之前，手动和自动补货都为镰刀预留果汁。
            if (MowerLevel == 1 && resource == (int)RanchV10Resource.TomatoJuice)
                return Mathf.Max(0, Bag[resource] - 3);
            return Bag[resource];
        }

        private int FindBagItemForShelf(int shelfId)
        {
            int best = -1;
            int bestCount = 0;
            for (int r = 0; r < Bag.Length; r++)
                if (ShelfAccepts(shelfId, r) && SellableCount(r) > bestCount) { best = r; bestCount = SellableCount(r); }
            return best;
        }

        public void StockShelfFromBag(int shelfId)
        {
            if (shelfId < 0 || shelfId >= Shelves.Count || !Shelves[shelfId].unlocked) return;
            var shelf = Shelves[shelfId];
            int moved = 0;
            for (int r = 0; r < Bag.Length && shelf.Total + shelf.InboundTotal < shelf.Capacity; r++)
            {
                if (!ShelfAccepts(shelfId, r)) continue;
                int give = Mathf.Min(SellableCount(r), shelf.Capacity - shelf.Total - shelf.InboundTotal);
                Bag[r] -= give; shelf.items[r] += give; moved += give;
            }
            SyncShelfVisual(shelf);
            _gm.ShowToast(moved > 0 ? $"货架补货 +{moved}" : "背包中没有该大类商品");
            _gm.NotifyUiDirty();
        }

        public V10CustomerRuntime QueueHeadCustomer
        {
            get
            {
                for (int i = 0; i < _customers.Count; i++)
                    if (_customers[i].state != "Leaving") return _customers[i];
                return null;
            }
        }

        public void GetFrontRowCustomers(out V10CustomerRuntime leftFront, out V10CustomerRuntime rightFront)
        {
            leftFront = null;
            rightFront = null;
            for (int i = 0; i < _customers.Count; i++)
            {
                var c = _customers[i];
                if (c.state == "Leaving") continue;
                if (c.queueLane == 0 && leftFront == null) leftFront = c;
                else if (c.queueLane == 1 && rightFront == null) rightFront = c;
                if (leftFront != null && rightFront != null) return;
            }
        }

        public int GetCustomerDisplayResource(V10CustomerRuntime c)
        {
            if (c == null || c.shelfId < 0 || c.shelfId >= Shelves.Count) return -1;
            int res = c.wantResource;
            if (res < 0 || !ShelfAccepts(c.shelfId, res))
                res = ChooseShelfProduct(Shelves[c.shelfId]);
            if (res < 0) res = GetDefaultResourceForShelf(c.shelfId);
            return res;
        }

        public string GetQueueHeadBubbleText() => GetCustomerBubbleText(QueueHeadCustomer);

        public string GetCustomerBubbleText(V10CustomerRuntime c)
        {
            if (c == null || c.shelfId < 0 || c.shelfId >= Shelves.Count) return string.Empty;
            int remaining = Mathf.Max(0, c.wantQty - c.bought);
            if (remaining <= 0) return "😊";
            int preferredRes = c.wantResource;
            if (preferredRes < 0 || !ShelfAccepts(c.shelfId, preferredRes))
                preferredRes = ChooseShelfProduct(Shelves[c.shelfId]);
            if (preferredRes < 0) preferredRes = GetDefaultResourceForShelf(c.shelfId);
            string icon = preferredRes >= 0 && preferredRes < RanchV10Rules.ResourceIcons.Length ? RanchV10Rules.ResourceIcons[preferredRes] : "🛒";
            string name = preferredRes >= 0 && preferredRes < RanchV10Rules.ResourceNames.Length ? RanchV10Rules.ResourceNames[preferredRes] : "商品";
            if (c.isVip)
                return $"🎩VIP {Mathf.CeilToInt(c.vipTimeLeft)}s · {icon}{name}×{remaining} (×2价)";
            string hotTag = c.shelfId == _hotShelfId ? "🔥" : "";
            return $"{hotTag}{icon} {name} ×{remaining}";
        }

        private int PickCustomerWantResource(int shelfId)
        {
            if (shelfId < 0 || shelfId >= Shelves.Count) return -1;
            var shelf = Shelves[shelfId];
            int stockedCount = 0;
            int prodCount = 0;
            int[] stocked = new int[12];
            int[] prod = new int[12];
            for (int r = 0; r < RanchV10Rules.ResourceCount; r++)
            {
                if (!ShelfAccepts(shelfId, r)) continue;
                if (shelf.items[r] > 0 && stockedCount < stocked.Length) stocked[stockedCount++] = r;
                if (CanProduceResource(r) && prodCount < prod.Length) prod[prodCount++] = r;
            }
            if (stockedCount > 0 && UnityEngine.Random.value < 0.70f)
                return stocked[UnityEngine.Random.Range(0, stockedCount)];
            if (prodCount > 0)
                return prod[UnityEngine.Random.Range(0, prodCount)];
            return GetDefaultResourceForShelf(shelfId);
        }

        private int GetDefaultResourceForShelf(int shelfId)
        {
            switch (shelfId)
            {
                case 0: return (int)RanchV10Resource.Tomato;
                case 1: return (int)RanchV10Resource.TomatoJuice;
                default: return (int)RanchV10Resource.Sweater;
            }
        }

        private void TickHotShelf(float dt)
        {
            _hotShelfTimer -= dt;
            if (_hotShelfTimer > 0f) return;
            _hotShelfTimer = 95f;
            int count = 0;
            for (int i = 0; i < Shelves.Count; i++)
                if (IsShelfProducible(i)) _eligibleShelfBuf[count++] = i;
            if (count <= 0) { _hotShelfId = -1; return; }
            int picked = _eligibleShelfBuf[UnityEngine.Random.Range(0, count)];
            if (count > 1 && picked == _hotShelfId)
                picked = _eligibleShelfBuf[(UnityEngine.Random.Range(1, count)) % count];
            _hotShelfId = picked;
            _gm.ShowToast($"🔥 集市热销风向标：「{GetShelfCategory(_hotShelfId)}」摊位限时 ×1.5 高价收购！");
        }

        public bool RingShopBell()
        {
            if (_shopBellCooldown > 0f)
            {
                _gm.ShowToast($"🔔 招客铜铃冷却中 ({_shopBellCooldown:0}s)");
                return false;
            }
            _shopBellCooldown = 12f;
            var cfg = RanchV103Config.Load();
            int maxQueue = Mathf.Max(8, cfg.MaxShopQueueLength * 2);
            int queued = 0;
            for (int i = 0; i < _customers.Count; i++) if (_customers[i].state != "Leaving") queued++;
            int spawned = 0;
            for (int k = 0; k < 2 && queued + spawned < maxQueue; k++)
            {
                SpawnCustomer();
                spawned++;
            }
            _customerSpawnTimer = Mathf.Min(_customerSpawnTimer, 2.0f);
            Vector3 bellPos = GetShopBellPosition();
            _gm.V10PlayPop(4);
            _gm.V10PlayProduceSparkle(bellPos + Vector3.up * 0.9f, 6);
            _gm.AddPopup(bellPos + Vector3.up * 1.4f, spawned > 0 ? $"🔔 叮当吆喝！吸引 +{spawned} 客" : "🔔 叮当吆喝！排队已满", new Color(1f, 0.88f, 0.34f));
            return true;
        }

        private Vector3 GetShopBellPosition()
        {
            Vector3 head = GetShopQueueHeadPosition();
            return new Vector3(head.x - 4.35f, 0.03f, head.z + 2.80f);
        }

        private int PickCustomerShelfId(out int eligibleCount)
        {
            eligibleCount = 0;
            int stockedCount = 0;
            for (int i = 0; i < Shelves.Count; i++)
            {
                if (!IsShelfProducible(i)) continue;
                _eligibleShelfBuf[eligibleCount++] = i;
                if (Shelves[i].Total > 0) _stockedShelfBuf[stockedCount++] = i;
            }
            if (eligibleCount == 0) return -1;
            // 80% 优先需求当前在售有货的货架，20% 需求其他已解锁可产出品类，绝不刷出前期无法提供的商品
            if (stockedCount > 0 && (stockedCount == eligibleCount || UnityEngine.Random.value < 0.80f))
                return _stockedShelfBuf[UnityEngine.Random.Range(0, stockedCount)];
            return _eligibleShelfBuf[UnityEngine.Random.Range(0, eligibleCount)];
        }

        private Vector3 GetShopQueueHeadPosition()
        {
            if (_nodes.ShopQueueOrigin != null)
            {
                Vector3 p = _nodes.ShopQueueOrigin.position;
                return new Vector3(p.x, 0.04f, p.z);
            }
            float sumX = 0f, minZ = 0f;
            int cnt = 0;
            for (int i = 0; i < Shelves.Count && i < 4; i++)
            {
                if (Shelves[i].pad == null) continue;
                Vector3 sp = Shelves[i].pad.position;
                sumX += sp.x;
                minZ = cnt == 0 ? sp.z : Mathf.Min(minZ, sp.z);
                cnt++;
            }
            if (cnt > 0) return new Vector3(sumX / cnt, 0.04f, minZ - 0.85f);
            return new Vector3(0f, 0.04f, -24.8f);
        }

        private Vector3 GetCustomerDoorPosition()
        {
            var cfg = RanchV103Config.Load();
            Vector3 head = GetShopQueueHeadPosition();
            int maxRows = Mathf.Max(4, cfg.MaxShopQueueLength);
            return new Vector3(head.x, 0.04f, Mathf.Max(-58.5f, head.z - (maxRows + 1.2f) * cfg.ShopQueueSpacing));
        }

        private void TickCustomers(float dt)
        {
            var cfg = RanchV103Config.Load();
            // 严格分左右两队独立排队：每队最多 4~5 人，前排顾客买完离店后由「本队」后方顾客顺位往前补上，绝不跨队乱串！
            const int perLaneCap = 4;
            int maxQueue = perLaneCap * 2;
            float spacing = Mathf.Max(1.50f, cfg.ShopQueueSpacing);

            int queuedCount = 0;
            for (int i = 0; i < _customers.Count; i++)
                if (_customers[i].state != "Leaving") queuedCount++;

            _customerSpawnTimer -= dt;
            if (_customerSpawnTimer <= 0f)
            {
                _customerSpawnTimer = 4.2f;
                if (queuedCount < maxQueue) SpawnCustomer();
            }

            Vector3 headPos = GetShopQueueHeadPosition();
            Vector3 exitPos = GetCustomerDoorPosition();
            int rankL = 0;
            int rankR = 0;

            for (int i = 0; i < _customers.Count; i++)
            {
                var customer = _customers[i];
                if (customer.state == "Leaving") continue;

                // 左队 (queueLane==0) 走 -1.15m 通道，右队 (queueLane==1) 走 +1.15m 通道，各自垂直向前补位
                int lane = customer.queueLane == 1 ? 1 : 0;
                int laneRank = lane == 0 ? rankL++ : rankR++;
                float xOff = lane == 0 ? -1.15f : 1.15f;
                customer.slotOffsetX = xOff;
                Vector3 slotPos = new Vector3(headPos.x + xOff, 0.04f, headPos.z - laneRank * spacing);
                bool arrived = MoveVisual(customer.visual, ref customer.position, slotPos, 2.05f, dt);
                bool isFront = laneRank == 0;
                if (arrived && customer.visual != null)
                {
                    float lookYaw = 0f;
                    if (isFront)
                    {
                        customer.waitSwayTimer += dt;
                        lookYaw = Mathf.Sin(customer.waitSwayTimer * 1.85f + lane) * 10f;
                    }
                    customer.visual.rotation = Quaternion.Slerp(customer.visual.rotation, Quaternion.Euler(0f, lookYaw, 0f), Mathf.Clamp01(dt * 10f));
                }

                // 两队各自的排头 (laneRank == 0) 同时独立购买结账！
                if (isFront && arrived)
                {
                    if (customer.shelfId < 0 || customer.shelfId >= Shelves.Count) { customer.state = "Leaving"; continue; }
                    if (customer.isVip)
                    {
                        customer.vipTimeLeft -= dt;
                        if (customer.vipTimeLeft <= 0f)
                        {
                            _gm.AddPopup(customer.position + Vector3.up * 1.85f, "🎩 VIP 赶时间先走啦", new Color(0.95f, 0.72f, 0.42f));
                            customer.state = "Leaving";
                            continue;
                        }
                    }
                    if (!IsShelfProducible(customer.shelfId))
                    {
                        int validShelf = PickCustomerShelfId(out _);
                        if (validShelf >= 0)
                        {
                            customer.shelfId = validShelf;
                            customer.wantResource = PickCustomerWantResource(validShelf);
                        }
                    }
                    var shelf = Shelves[customer.shelfId];
                    if (shelf.Total == 0)
                    {
                        customer.outOfStockTime += dt;
                        // 左列优先消化现货，右列保留原订单一小段时间。队列位置保持不变。
                        if (!customer.isVip && (lane == 0 || customer.outOfStockTime >= 4f))
                        {
                            for (int j = 0; j < Shelves.Count; j++)
                            {
                                if (!Shelves[j].unlocked || Shelves[j].Total <= 0) continue;
                                customer.shelfId = j;
                                shelf = Shelves[j];
                                customer.wantResource = ChooseShelfProduct(shelf);
                                customer.outOfStockTime = 0f;
                                customer.buyTimer = 0.45f;
                                break;
                            }
                        }
                    }
                    else customer.outOfStockTime = 0f;
                    if (shelf.Total > 0 && (customer.wantResource < 0 || shelf.items[customer.wantResource] == 0))
                        customer.wantResource = ChooseShelfProduct(shelf);
                    customer.buyTimer -= dt;
                    if (customer.buyTimer <= 0f)
                    {
                        customer.buyTimer = 0.85f;
                        int resource = (customer.wantResource >= 0 && customer.wantResource < shelf.items.Length && shelf.items[customer.wantResource] > 0)
                            ? customer.wantResource
                            : ChooseShelfProduct(shelf);
                        if (resource >= 0)
                        {
                            shelf.items[resource]--;
                            customer.bought++;
                            customer.motion?.SetCarry(true);
                            SyncShelfVisual(shelf);
                            int basePrice = RanchV10Rules.SellPrice(resource);
                            float priceMult = (customer.shelfId == _hotShelfId ? 1.5f : 1f) * (customer.isVip ? 2.0f : 1f);
                            int price = Mathf.Max(1, Mathf.RoundToInt(basePrice * priceMult));
                            _firstSale = true;
                            _gm.V10RecordSale(resource, 1, price);
                            SpawnResourceFlight(shelf.Position + Vector3.up * 0.7f, customer.position + Vector3.up * 1.1f, resource, null, false);
                            AddPendingCash(price, customer.position + Vector3.up * 0.9f);
                            if (customer.bought >= customer.wantQty)
                            {
                                if (customer.isVip)
                                {
                                    int tip = 35 + Mathf.RoundToInt(price * 0.5f);
                                    AddPendingCash(tip, customer.position + Vector3.up * 1.1f);
                                    _gm.V10PlayProduceSparkle(customer.position + Vector3.up * 1.2f, 9);
                                    _gm.AddPopup(customer.position + Vector3.up * 1.95f, $"🎩 VIP 豪爽小费 +{price * customer.bought + tip}G!", new Color(1f, 0.88f, 0.24f));
                                }
                                else if (customer.shelfId == _hotShelfId)
                                {
                                    _gm.AddPopup(customer.position + Vector3.up * 1.85f, $"🔥 热销成交 +{price * customer.bought}G", new Color(1f, 0.76f, 0.28f));
                                }
                                else
                                {
                                    _gm.AddPopup(customer.position + Vector3.up * 1.85f, $"😊 +{price * customer.bought}G", new Color(0.56f, 0.96f, 0.54f));
                                }
                                customer.motion?.TriggerHappyCheer();
                                customer.cheerTimer = 1.0f;
                                customer.state = "Leaving";
                            }
                        }
                    }
                }
            }

            // 离店顾客先播 0.25s 欢呼弹跳再从本队外侧沿 -Z 离场，绝不穿插两队队伍
            for (int i = _customers.Count - 1; i >= 0; i--)
            {
                var customer = _customers[i];
                if (customer.state != "Leaving") continue;
                if (customer.cheerTimer > 0f && customer.visual != null)
                {
                    customer.cheerTimer = Mathf.Max(0f, customer.cheerTimer - dt * 2.2f);
                    float hop = Mathf.Sin(customer.cheerTimer * Mathf.PI) * 0.26f;
                    customer.visual.position = new Vector3(customer.position.x, customer.position.y + hop, customer.position.z);
                    if (customer.cheerTimer > 0.35f) continue;
                }
                float sideDir = customer.queueLane == 1 ? 3.1f : -3.1f;
                Vector3 sideExit = new Vector3(exitPos.x + sideDir, 0.04f, exitPos.z);
                if (MoveVisual(customer.visual, ref customer.position, sideExit, 2.2f, dt) || FlatDistance(customer.position, sideExit) < 0.6f)
                {
                    ReleaseOwnedVisual(customer.visual);
                    _customers.RemoveAt(i);
                }
            }
        }

        private int ChooseShelfProduct(V10ShelfRuntime shelf)
        {
            int best = -1;
            int price = -1;
            for (int r = 0; r < shelf.items.Length; r++)
                if (shelf.items[r] > 0 && RanchV10Rules.SellPrice(r) > price) { best = r; price = RanchV10Rules.SellPrice(r); }
            return best;
        }

        private void SpawnCustomer()
        {
            int shelfId = PickCustomerShelfId(out int eligibleCount);
            if (shelfId < 0) return;
            // 分配至当前人数更少的一列，进入后固定留在该队中顺位前进，永不左右横跳
            int cntL = 0, cntR = 0;
            for (int i = 0; i < _customers.Count; i++)
            {
                if (_customers[i].state == "Leaving") continue;
                if (_customers[i].queueLane == 1) cntR++;
                else cntL++;
            }
            int lane = cntL <= cntR ? 0 : 1;
            Vector3 spawn = GetCustomerDoorPosition();
            spawn.x += lane == 0 ? -1.15f : 1.15f;
            spawn.y = 0.04f;

            _customersSpawnedCount++;
            bool isVip = _customersSpawnedCount >= 4 && _customersSpawnedCount % 5 == 0;
            int look = PickCustomerLook();
            int wantQty = isVip ? UnityEngine.Random.Range(2, 4) : (eligibleCount <= 1 ? UnityEngine.Random.Range(1, 3) : UnityEngine.Random.Range(1, 4));
            int wantResource = PickCustomerWantResource(shelfId);
            if (!_firstSale && _customersSpawnedCount == 1 && Shelves[0].unlocked && Shelves[0].pad != null)
            {
                shelfId = 0;
                wantQty = 1;
                wantResource = (int)RanchV10Resource.HayBale;
            }
            var customer = new V10CustomerRuntime
            {
                look = look,
                position = spawn, shelfId = shelfId, wantResource = wantResource, wantQty = wantQty,
                queueLane = lane, buyTimer = 0.45f, slotOffsetX = lane == 0 ? -1.15f : 1.15f, state = "Queued",
                isVip = isVip, vipTimeLeft = isVip ? 35f : 0f, vipMaxTime = isVip ? 35f : 0f
            };
            DressCustomer(customer);
            _customers.Add(customer);
        }

        /// <summary>大地图趣味突袭：淘气偷菜地鼠在已解锁田地钻出，撞上它爆绿钞+作物+疾风加速！</summary>
        private void TickGopher(float dt)
        {
            if (_gopher == null)
            {
                _gopherSpawnTimer -= dt;
                if (_gopherSpawnTimer > 0f) return;
                _gopherSpawnTimer = UnityEngine.Random.Range(48f, 68f);
                int group = 0;
                if (IsWorkerAssignmentUnlocked(2) && UnityEngine.Random.value < 0.30f) group = 2;
                else if (IsWorkerAssignmentUnlocked(1) && UnityEngine.Random.value < 0.45f) group = 1;
                int plotIdx = RanchV10Nodes.PlotIndex(group, 0);
                Bounds b = _nodes.SubPlotBounds[plotIdx];
                if (b.size.sqrMagnitude < 0.1f) return;
                Vector3 pos = new Vector3(b.center.x, 0.04f, b.center.z);
                Transform vis = Own(_gm.V10SpawnPrimitive("V10_PlayfulGopher", PrimitiveType.Sphere, pos + Vector3.up * 0.25f, new Vector3(0.48f, 0.42f, 0.56f), new Color(0.68f, 0.44f, 0.20f)));
                _gopher = new V10GopherRuntime
                {
                    visual = vis, position = pos, target = pos, cropGroup = group, life = 24f, wanderTimer = 0.2f
                };
                _gm.AddPopup(pos + Vector3.up * 1.4f, "🐹 淘气地鼠出没！撞飞它抢绿钞！", new Color(1f, 0.80f, 0.26f));
                return;
            }

            _gopher.life -= dt;
            if (_gopher.life <= 0f)
            {
                ReleaseOwnedVisual(_gopher.visual);
                _gopher = null;
                return;
            }

            // 发现玩家靠近时俏皮逃窜，被玩家追上撞到直接爆奖励！
            Vector3 playerPos = _gm.PlayerPos;
            float pDist = FlatDistance(playerPos, _gopher.position);
            if (pDist <= 1.35f)
            {
                int bonusGold = 35 + CompletedPlotZoneCount * 6;
                int cropRes = RanchV10Rules.CropResourceForGroup(_gopher.cropGroup);
                _gm.Gold += bonusGold;
                if (cropRes >= 0) AddToBagOrOverflow(cropRes, 3);
                _speedBoostLeft = Mathf.Max(_speedBoostLeft, 12f);
                _gm.V10CashPicked(_gopher.position + Vector3.up * 0.4f, bonusGold);
                _gm.V10PlayProduceSparkle(_gopher.position + Vector3.up * 0.6f, 10);
                _gm.Bindings?.cameraFollow?.AddTrauma(0.16f);
                _gm.AddPopup(_gopher.position + Vector3.up * 1.5f, $"💥 抓住淘气地鼠！+{bonusGold}G +3{RanchV10Rules.ResourceIcons[Mathf.Max(0, cropRes)]} ⚡疾跑!", new Color(1f, 0.90f, 0.24f));
                ReleaseOwnedVisual(_gopher.visual);
                _gopher = null;
                _gm.NotifyUiDirty();
                return;
            }

            Bounds area = _nodes.SubPlotBounds[RanchV10Nodes.PlotIndex(_gopher.cropGroup, 0)];
            _gopher.wanderTimer -= dt;
            if (pDist < 4.5f)
            {
                Vector3 away = _gopher.position - playerPos;
                away.y = 0f;
                if (away.sqrMagnitude > 0.01f) away.Normalize();
                _gopher.target = new Vector3(
                    Mathf.Clamp(_gopher.position.x + away.x * 2.5f, area.min.x + 0.5f, area.max.x - 0.5f),
                    0.04f,
                    Mathf.Clamp(_gopher.position.z + away.z * 2.5f, area.min.z + 0.5f, area.max.z - 0.5f));
            }
            else if (_gopher.wanderTimer <= 0f || FlatDistance(_gopher.position, _gopher.target) < 0.35f)
            {
                _gopher.wanderTimer = UnityEngine.Random.Range(1.2f, 2.5f);
                _gopher.target = new Vector3(
                    UnityEngine.Random.Range(area.min.x + 0.5f, area.max.x - 0.5f),
                    0.04f,
                    UnityEngine.Random.Range(area.min.z + 0.5f, area.max.z - 0.5f));
            }
            MoveVisual(_gopher.visual, ref _gopher.position, _gopher.target, pDist < 4.5f ? 2.6f : 1.4f, dt);
            if (_gopher.visual != null)
            {
                _gopher.hopPhase += dt * 11f;
                float hop = Mathf.Abs(Mathf.Sin(_gopher.hopPhase)) * 0.24f;
                _gopher.visual.position = new Vector3(_gopher.position.x, 0.24f + hop, _gopher.position.z);
            }
        }

        private void AddPendingCash(int amount, Vector3 from)
        {
            Vector3 zone = _nodes.CashZone != null ? _nodes.CashZone.position : from;
            SpawnCashFlight(from, zone + Vector3.up * 0.25f, () =>
            {
                PendingShopCash += amount;
                _cashBounceTimer = 1.0f;
                SyncCashVisuals();
            });
        }

        private void SyncCashVisuals()
        {
            if (_nodes.CashZone == null) return;
            int visible = PendingShopCash <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(PendingShopCash / 60f), 1, _cashVisuals.Length);
            if (visible == _cashVisibleCount) return;
            _cashVisibleCount = visible;
            for (int i = 0; i < _cashVisuals.Length; i++)
            {
                if (i >= visible)
                {
                    if (_cashVisuals[i] != null) _cashVisuals[i].gameObject.SetActive(false);
                    continue;
                }
                if (_cashVisuals[i] == null)
                {
                    Vector3 position = _nodes.CashZone.position + new Vector3((i % 3 - 1) * 0.36f, 0.10f + (i / 6) * 0.13f, ((i / 3) % 2) * 0.30f);
                    _cashVisuals[i] = Own(_gm.Bindings?.prefabCashBundle != null
                        ? _gm.V10SpawnSimple("V10_ShopCash", _gm.Bindings.prefabCashBundle, position, 0.40f, 0f, new Color(0.24f, 0.76f, 0.31f))
                        : _gm.V10SpawnPrimitive("V10_ShopCash", PrimitiveType.Cube, position, new Vector3(0.42f, 0.12f, 0.28f), new Color(0.24f, 0.76f, 0.31f)));
                }
                _cashVisuals[i].gameObject.SetActive(true);
            }
        }

        private void UpdateCashCollection()
        {
            if (_nodes.CashZone == null || PendingShopCash <= 0 || FlatDistance(_gm.PlayerPos, _nodes.CashZone.position) > 1.6f) return;
            int amount = PendingShopCash;
            PendingShopCash = 0;
            SyncCashVisuals();
            Vector3 from = _nodes.CashZone.position + Vector3.up * 0.4f;
            SpawnCashFlight(from, _gm.PlayerPos + Vector3.up, () =>
            {
                _gm.Gold += amount;
                _gm.V10CashPicked(from, amount);
                _gm.NotifyUiDirty();
            }, true);
            _gm.V10PlayPop(_collectionCombo++);
        }

        private void UpdateCanteenAppleDeposit()
        {
            if (CanteenLevel < 3 || CanteenApples >= 40 || Bag[(int)RanchV10Resource.Apple] <= 0) return;
            if (!_nodes.TryPadPosition("Pad_Canteen", out Vector3 pad) || FlatDistance(_gm.PlayerPos, pad) > 1.65f) return;
            Bag[(int)RanchV10Resource.Apple]--;
            CanteenApples++;
            _gm.V10PlayPop(CanteenApples);
        }

        private void BuildAppleTrees()
        {
            _appleTrees.Clear();
            for (int s = 0; s < 3; s++)
            {
                int plot = RanchV10Nodes.PlotIndex(3, s);
                Transform root = _nodes.SubPlots[plot];
                if (root == null) continue;
                var children = root.GetComponentsInChildren<Transform>(true);
                int found = 0;
                for (int i = 0; i < children.Length; i++)
                {
                    Transform child = children[i];
                    if (child == root || (child.name.IndexOf("Tree", StringComparison.OrdinalIgnoreCase) < 0 && child.name.IndexOf("Apple", StringComparison.OrdinalIgnoreCase) < 0)) continue;
                    if (child.GetComponentInChildren<Renderer>(true) == null) continue;
                    _appleTrees.Add(new V10AppleTreeRuntime { visual = child, plotIndex = plot, baseRotation = child.localRotation, cooldown = UnityEngine.Random.Range(0f, 3f) });
                    found++;
                }
                if (found == 0) _appleTrees.Add(new V10AppleTreeRuntime { visual = root, plotIndex = plot, baseRotation = root.localRotation });
            }
        }

        private void TickAppleTrees(float dt)
        {
            for (int i = 0; i < _appleTrees.Count; i++)
            {
                var tree = _appleTrees[i];
                if (tree.cooldown > 0f) tree.cooldown = Mathf.Max(0f, tree.cooldown - dt);
                if (tree.visual == null) continue;
                if (tree.shake > 0f)
                {
                    tree.shake = Mathf.Max(0f, tree.shake - dt);
                    tree.visual.localRotation = tree.baseRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(tree.shake * 45f) * tree.shake * 12f);
                    if (tree.shake <= 0f) tree.visual.localRotation = tree.baseRotation;
                }
            }
        }

        private void UpdateAppleCollection()
        {
            if (!IsPlotGroupBaseUnlocked(3)) return;
            for (int i = 0; i < _appleTrees.Count; i++)
            {
                var tree = _appleTrees[i];
                if (tree.cooldown > 0f || tree.visual == null || !UnlockedPlots[tree.plotIndex] || FlatDistance(_gm.PlayerPos, tree.Position) > 1.45f) continue;
                tree.cooldown = 12f;
                tree.shake = 0.65f;
                for (int a = 0; a < 4; a++)
                {
                    _bagInbound++;
                    SpawnResourceFlight(tree.Position + Vector3.up * 1.4f, _gm.PlayerPos + Vector3.up, (int)RanchV10Resource.Apple,
                        () =>
                        {
                            _bagInbound = Mathf.Max(0, _bagInbound - 1);
                            AddToBagOrOverflow((int)RanchV10Resource.Apple, 1);
                            _gm.NotifyUiDirty();
                        }, true);
                }
                _gm.V10PlayObstacleHit(tree.Position + Vector3.up, true);
                _gm.AddPopup(tree.Position + Vector3.up * 1.8f, "🍎 撞树落果 +4", new Color(1f, 0.55f, 0.32f));
            }
        }

        private void TickRiver(float dt)
        {
            _riverSpawnTimer -= dt;
            if (_riverSpawnTimer <= 0f)
            {
                _riverSpawnTimer = UnityEngine.Random.Range(16f, 24f);
                if (_riverItems.Count < 6) SpawnRiverItem();
            }
            for (int i = _riverItems.Count - 1; i >= 0; i--)
            {
                var item = _riverItems[i];
                item.life -= dt;
                item.position += item.velocity * dt;
                if (item.visual != null)
                {
                    float phase=Time.time*2.2f+i;
                    item.visual.position=item.position+Vector3.up*(Mathf.Sin(phase)*0.025f);
                    if (item.duck)
                        item.visual.rotation=Quaternion.LookRotation(item.velocity)*Quaternion.Euler(3*Mathf.Sin(phase),12*Mathf.Sin(phase*0.47f),5*Mathf.Cos(phase));
                    else item.visual.Rotate(0f,18f*dt,0f);
                }
                if (item.life <= 0f)
                {
                    ReleaseOwnedVisual(item.visual);
                    _riverItems.RemoveAt(i);
                }
            }
        }

        private void SpawnRiverItem()
        {
            Vector3 left, right;
            if (!_nodes.TryPadPosition("Pad_Bridge_Left", out left) || !_nodes.TryPadPosition("Pad_Bridge_Right", out right))
            {
                if (_nodes.WaterwheelPivot == null) return;
                left = _nodes.WaterwheelPivot.position - _nodes.WaterwheelPivot.right * 4f;
                right = _nodes.WaterwheelPivot.position + _nodes.WaterwheelPivot.right * 4f;
            }
            Vector3 flow = right - left;
            flow.y = 0f;
            if (flow.sqrMagnitude < 0.1f) return;
            flow.Normalize();
            Vector3 center = (left + right) * 0.5f;
            Vector3 position = center - flow * 3.5f;
            position.y = 0.12f;
            bool duck = UnityEngine.Random.value < 0.35f;
            Transform visual;
            if (duck)
            {
                visual=Own(new GameObject("V10_RiverDuck").transform);
                visual.position=position;
                if (_farmMeshes[DuckArt]==null) _farmMeshes[DuckArt]=StarterArt.Duck();
                AttachStarterArt(visual,_farmMeshes[DuckArt]);
            }
            else visual=Own(_gm.V10SpawnPrimitive("V10_RiverCrate", PrimitiveType.Cube, position,
                Vector3.one * 0.46f, new Color(0.55f, 0.32f, 0.14f)));
            _riverItems.Add(new V10RiverItemRuntime { visual = visual, position = position, velocity = flow * 0.45f, duck = duck, amount = duck ? UnityEngine.Random.Range(15, 46) : UnityEngine.Random.Range(2, 5), life = 28f });
        }

        private void UpdateRiverCollection()
        {
            for (int i = _riverItems.Count - 1; i >= 0; i--)
            {
                var item = _riverItems[i];
                if (FlatDistance(_gm.PlayerPos, item.position) > 1.4f) continue;
                if (item.duck)
                {
                    _gm.Gold += item.amount;
                    _gm.V10CashPicked(item.position, item.amount);
                    _gm.ShowToast($"🐤 打捞小黄鸭：绿钞 +{item.amount}G");
                }
                else
                {
                    int resource = UnityEngine.Random.value < 0.5f ? (int)RanchV10Resource.Plank : (int)RanchV10Resource.Stone;
                    AddToBagOrOverflow(resource, item.amount);
                    if (UnityEngine.Random.value < 0.45f)
                    {
                        _speedBoostLeft = Mathf.Max(_speedBoostLeft, 20f);
                        _gm.ShowToast($"📦 打捞漂流宝箱：{RanchV10Rules.ResourceNames[resource]} +{item.amount} + ⚡疾风靴 20s！");
                    }
                    else
                    {
                        _gm.ShowToast($"📦 打捞漂流木箱：{RanchV10Rules.ResourceNames[resource]} +{item.amount}");
                    }
                }
                ReleaseOwnedVisual(item.visual);
                _riverItems.RemoveAt(i);
                _gm.NotifyUiDirty();
            }
        }

        private void TickForge(float dt)
        {
            if (_forgeTimer < 0f) return;
            _forgeTimer += dt;
            float strikeTime = _forgeStrike * 0.22f;
            if (_forgeTimer + 0.0001f >= strikeTime && _forgeStrike < 3)
            {
                _gm.V10PlayForge(_nodes.PadPosition("Pad_Blacksmith") + Vector3.up, _forgeStrike);
                _forgeStrike++;
            }
            if (_forgeStrike >= 3 && _forgeTimer > 0.65f) _forgeTimer = -1f;
        }

        public void RefreshActivePads()
        {
            if (!IsInitialized && !_scenePrepared) return;
            _v10Pads.Clear();
            bool hasPlots = _nodes.PlotZones.Count > 0;
            if (!hasPlots || IsPlotZoneCompleted("plot_blacksmith_food"))
                AddPad("Pad_Blacksmith", "🔨", "露天铁匠铺", "升级工具与随身背包", 1.45f, () => _gm.OpenModal(RanchModalType.V10Blacksmith));
            if (!hasPlots || CanteenLevel > 0 || IsPlotZoneCompleted("plot_canteen_lv1"))
            {
                AddPad("Pad_Canteen", "🍲", "员工食堂", CanteenLevel > 0 ? $"Lv.{CanteenLevel} · 员工 {Workers.Count}/{WorkerCapacity}" : "建造 Lv.1 · 解锁员工", 1.50f, () => _gm.OpenModal(RanchModalType.V10Canteen));
                AddPad("Pad_Well", "💧", "许愿井", _wellCooldown > 0f ? $"恢复 {_wellCooldown:0}s" : "20G 随机返还木板或石块", 1.35f, () => _gm.OpenModal(RanchModalType.V10Well));
            }
            if (!hasPlots || IsPlotZoneCompleted("plot_fishing_cart"))
                AddPad("Pad_Waterwheel", "🌊", "水车闸门", _waterwheelLeft > 0f ? $"全机台加速 {_waterwheelLeft:0}s" : "开启全图机台 60s 加速", 1.45f, () => ActivateWaterwheel());
            if (!hasPlots || IsPlotZoneCompleted("plot_subway_station"))
                AddPad("Pad_Hub_Subway", "🚇", "暖阳小镇地铁站", "建设中 · 未来通往繁华农贸集市", 1.75f, () => _gm.ShowToast("🚇 暖阳小镇地铁站正在立项建设中，通车后直达「繁华农贸集市」！"));
            if (BarnBuilt || (hasPlots ? IsPlotZoneCompleted("plot_red_barn") : IsStep4B))
                AddPad("Pad_Barn", "🏚️", BarnBuilt ? "红谷仓" : "红谷仓 · 大中转仓库", BarnBuilt ? $"溢出缓冲 {BarnTotal}/{RanchV10Rules.BarnCapacity}" : "完成开荒立项后开放", 1.55f,
                    () => _gm.OpenModal(BarnBuilt ? RanchModalType.V10Barn : RanchModalType.V10Construction, "barn"));

            for (int i = 0; i < Constructions.Count; i++)
            {
                var c = Constructions[i];
                if (c.completed || c.definition.id == "barn" || c.pad == null || !c.pad.gameObject.activeInHierarchy) continue;
                if (c.definition.id.StartsWith("canteen_")) continue;
                if (IsLegacyConstructionManagedByPlotZone(c.definition.id)) continue;
                if (!CanAccessConstruction(c, out _)) continue;
                string id = c.definition.id;
                AddPad(c.definition.padKey, "🏗️", c.definition.title, c.started ? $"建造 {RanchV10Rules.FormatTime(c.remaining)}" : "复合投料建造", 1.50f, () => _gm.OpenModal(RanchModalType.V10Construction, id));
            }
            for (int i = 0; i < Shelves.Count; i++)
            {
                var shelf = Shelves[i];
                if (!IsShelfProducible(shelf.id)) continue;
                int id = shelf.id;
                string hotPrefix = id == _hotShelfId ? "🔥热销×1.5 · " : "";
                AddPad("Pad_Shelf_" + (id + 1), id == _hotShelfId ? "🔥" : "🏪", GetShelfCategory(id) + "摊位", $"{hotPrefix}库存 {shelf.Total}/{shelf.Capacity}", 1.45f, () => StockShelfFromBag(id));
            }
            AddVirtualPad("Pad_ShopBell", GetShopBellPosition(), "🔔", "招客铜铃",
                _shopBellCooldown > 0f ? $"冷却 {_shopBellCooldown:0}s" : "叮当吆喝 · 吸引顾客", 1.25f, () => RingShopBell());
            _gm.V10SetActivePads(_v10Pads);
        }

        private void AddVirtualPad(string key, Vector3 position, string icon, string label, string sub, float radius, Action onActivate)
        {
            if (!_v10PadPool.TryGetValue(key, out ActivePadInfo pad))
            {
                pad = new ActivePadInfo { id = "v10_" + key, radiusMeters = radius, color = new Color(0.92f, 0.68f, 0.20f), compact = true, onActivate = onActivate };
                _v10PadPool[key] = pad;
            }
            pad.worldPos = position;
            pad.icon = icon;
            pad.label = label;
            pad.sub = sub;
            pad.radiusMeters = radius;
            _v10Pads.Add(pad);
        }

        private void AddPad(string key, string icon, string label, string sub, float radius, Action onActivate)
        {
            if (!_nodes.Pads.TryGetValue(key, out Transform padTf) || padTf == null || !padTf.gameObject.activeInHierarchy) return;
            Vector3 position = padTf.position;
            if (!_v10PadPool.TryGetValue(key, out ActivePadInfo pad))
            {
                pad = new ActivePadInfo { id = "v10_" + key, radiusMeters = radius, color = new Color(0.25f, 0.62f, 0.76f), compact = true, onActivate = onActivate };
                _v10PadPool[key] = pad;
            }
            pad.worldPos = position;
            pad.icon = icon;
            pad.label = label;
            pad.sub = sub;
            pad.radiusMeters = radius;
            _v10Pads.Add(pad);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x, z = a.z - b.z;
            return Mathf.Sqrt(x * x + z * z);
        }
    }
}
