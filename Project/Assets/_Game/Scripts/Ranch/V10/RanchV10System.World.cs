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

        private Transform Own(Transform visual)
        {
            if (visual != null) _ownedVisuals.Add(visual);
            return visual;
        }

        private void ClearWorldVisuals()
        {
            for (int i = 0; i < _ownedVisuals.Count; i++) if (_ownedVisuals[i] != null) UnityEngine.Object.Destroy(_ownedVisuals[i].gameObject);
            _ownedVisuals.Clear();
            _flights.Clear(); _customers.Clear(); _appleTrees.Clear(); _riverItems.Clear();
            for (int i = 0; i < Pens.Count; i++)
            {
                Pens[i].animals.Clear();
                Pens[i].groundEggs.Clear();
                Pens[i].poops.Clear();
            }
            Workers.Clear();
            Array.Clear(_cashVisuals, 0, _cashVisuals.Length);
            _cashVisibleCount = -1;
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
                    _cropUnlockBuffer[source] = UnlockedPlots[source];
                }
            }
            if (_gm.Bindings?.grassSystem != null)
            {
                _gm.Bindings.grassSystem.InitializeV10(_gm.SSOT, _cropBoundsBuffer, _cropUnlockBuffer);
            }
        }

        private void SyncGrassUnlocks()
        {
            for (int i = 0; i < _cropUnlockBuffer.Length; i++) _cropUnlockBuffer[i] = UnlockedPlots[i];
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
                if (_nodes.SubPlots[i] != null) _nodes.SubPlots[i].gameObject.SetActive(UnlockedPlots[i]);
            for (int i = 0; i < Obstacles.Count; i++)
            {
                var obstacle = Obstacles[i];
                bool managedByPlotZone = (obstacle.key == "Obstacles_Bridge_Left" && _plotZoneMap.ContainsKey("plot_bridge_left"))
                    || (obstacle.key == "Obstacles_Bridge_Right" && _plotZoneMap.ContainsKey("plot_bridge_right"));
                bool bridgeBuilt = obstacle.key == "Obstacles_Bridge_Left" && GetConstruction("bridge_left")?.completed == true
                    || obstacle.key == "Obstacles_Bridge_Right" && GetConstruction("bridge_right")?.completed == true;
                if (bridgeBuilt || managedByPlotZone) { obstacle.cleared = true; obstacle.hp = 0f; }
                if (obstacle.visual != null) obstacle.visual.gameObject.SetActive(!obstacle.cleared);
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
            if (_nodes.Pads.TryGetValue("Pad_Shelf_5", out Transform shelf5) && shelf5 != null)
                shelf5.gameObject.SetActive(IsMachineBuilt("bakery") || Shelves[4].unlocked);
            if (_nodes.Pads.TryGetValue("Pad_Shelf_6", out Transform shelf6) && shelf6 != null)
                shelf6.gameObject.SetActive((IsMachineBuilt("loom") && IsMachineBuilt("cheese")) || Shelves[5].unlocked);

            RefreshAllPenBoundsAndObstacles();
            SyncV10PenGroundRects();
            for (int i = 0; i < Pens.Count; i++) EnsureAnimalCount(Pens[i]);
            for (int i = 0; i < _nodes.PlotZones.Count; i++)
                _nodes.PlotZones[i].ApplyStageVisuals(immediate: true);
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
            pallet.visibleCount = visible;
            for (int i = 0; i < pallet.visualSlots.Length; i++)
                if (pallet.visualSlots[i] != null) pallet.visualSlots[i].gameObject.SetActive(i < visible);
        }

        private void CreateShelfSlots(V10ShelfRuntime shelf)
        {
            if (shelf.pad == null) return;
            var resources = new List<int>(2);
            for (int r = 0; r < RanchV10Rules.ResourceCount; r++) if (ShelfAccepts(shelf.id, r)) resources.Add(r);
            shelf.visualResources = resources.ToArray();
            shelf.visualSlots = new Transform[resources.Count * 8];
            for (int r = 0; r < resources.Count; r++)
            {
                for (int i = 0; i < 8; i++)
                {
                    int index = r * 8 + i;
                    Vector3 local = new Vector3(((i % 4) - 1.5f) * 0.24f, 0.25f + (i / 4) * 0.28f, r * 0.34f);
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
            for (int r = 0; r < shelf.visualResources.Length; r++)
            {
                int count = shelf.items[shelf.visualResources[r]];
                int visible = shelf.unlocked && count > 0 ? Mathf.Clamp(Mathf.CeilToInt(count / 24f * 8f), 1, 8) : 0;
                for (int i = 0; i < 8; i++)
                {
                    Transform visual = shelf.visualSlots[r * 8 + i];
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
            PrimitiveType primitive = resource == (int)RanchV10Resource.Egg || resource == (int)RanchV10Resource.Apple || resource == (int)RanchV10Resource.Stone
                ? PrimitiveType.Sphere : PrimitiveType.Cube;
            Vector3 scale = resource == (int)RanchV10Resource.Plank || resource == (int)RanchV10Resource.Log
                ? new Vector3(size * 1.6f, size * 0.42f, size * 0.55f) : Vector3.one * size;
            return _gm.V10SpawnPrimitive(name, primitive, position, scale, RanchV10Rules.ResourceColors[resource]);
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
                    flight.onArrive?.Invoke();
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
        }

        private void RefreshAllPenBoundsAndObstacles()
        {
            for (int i = 0; i < Pens.Count; i++) RefreshPenBoundsAndObstacles(Pens[i]);
        }

        private void SyncV10PenGroundRects()
        {
            // 仅鸡栏使用温暖泥地（严格贴合已解锁 SubPlot_Chicken_1..3 围栏内框），羊栏与牛栏保持自然绿草地，彻底清除北岸中轴残余泥块。
            bool hasChicken = false;
            float minX = 0f, maxX = 0f, minZ = 0f, maxZ = 0f;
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

            // 2) 解析围栏内食槽 WaterTrough 与鸡舍 ChickenCoop 障碍区。
            int baseIdx = RanchV10Nodes.PlotIndex(pen.group, 0);
            Bounds baseBounds = _nodes.SubPlotBounds[baseIdx];
            Transform plot0 = _nodes.SubPlots[baseIdx];
            bool foundTrough = false;
            if (plot0 != null)
            {
                var trs = plot0.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < trs.Length; i++)
                {
                    Transform t = trs[i];
                    if (t == null || t == plot0) continue;
                    if (t.name.IndexOf("WaterTrough", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Bounds tb = RanchV10Nodes.MeasureBounds(t);
                        pen.troughPos = new Vector3(tb.center.x, 0.04f, tb.center.z);
                        pen.obstacleRects.Add(Rect.MinMaxRect(tb.min.x - 0.20f, tb.min.z - 0.20f, tb.max.x + 0.20f, tb.max.z + 0.20f));
                        foundTrough = true;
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
            if (!foundTrough)
            {
                pen.troughPos = new Vector3(baseBounds.min.x + 1.25f, 0.04f, baseBounds.max.z - 1.25f);
            }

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
                if (IsPointInV10WalkRects(Pens[i], worldPos, 0.85f)) return true;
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
                if (woolTf != null) woolTf.localScale = runtime.woolBaseScale * 0.50f;
                pen.animals.Add(runtime);
            }
        }

        private void SpawnV10GroundEgg(V10PenRuntime pen, Vector3 pos)
        {
            ClampV10AnimalInsidePen(ref pos, pen);
            Transform vis = (_gm.Bindings != null && _gm.Bindings.prefabEgg != null)
                ? Own(_gm.V10SpawnSimple("V10_GroundEgg", _gm.Bindings.prefabEgg, new Vector3(pos.x, 0.04f, pos.z), 0.30f, UnityEngine.Random.Range(0f, 360f), new Color(1f, 0.96f, 0.84f)))
                : Own(_gm.V10SpawnPrimitive("V10_GroundEgg", PrimitiveType.Sphere, pos + Vector3.up * 0.11f, new Vector3(0.18f, 0.22f, 0.18f), new Color(1f, 0.96f, 0.84f)));
            pen.groundEggs.Add(new V10GroundToken { pos = pos, visual = vis, age = 0f });
            _gm.V10PlayProduceSparkle(pos + Vector3.up * 0.2f, 5);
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
                        bool playerCanTake = BagCount + _bagInbound < BagCapacity || (BarnBuilt && BarnTotal < RanchV10Rules.BarnCapacity);
                        if (playerCanTake && FlatDistance(playerPos, egg.pos) <= 1.45f)
                        {
                            pen.groundEggs.RemoveAt(e);
                            ReleaseOwnedVisual(egg.visual);
                            int eggRes = (int)RanchV10Resource.Egg;
                            _bagInbound++;
                            SpawnResourceFlight(egg.pos + Vector3.up * 0.2f, playerPos + Vector3.up, eggRes, () =>
                            {
                                _bagInbound = Mathf.Max(0, _bagInbound - 1);
                                AddToBagOrOverflow(eggRes, 1);
                                _gm.NotifyUiDirty();
                            }, true);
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

                    // 剪毛 / 挤奶（走近即收，羊毛瞬间缩回 50% 重长）。
                    if (a.state == "ready")
                    {
                        float harvestR = isCow ? 1.85f : 1.65f;
                        bool playerCanTake = BagCount + _bagInbound < BagCapacity || (BarnBuilt && BarnTotal < RanchV10Rules.BarnCapacity);
                        if (playerCanTake && FlatDistance(playerPos, a.position) <= harvestR)
                        {
                            int outRes = pen.outputResource;
                            _bagInbound++;
                            SpawnResourceFlight(a.position + Vector3.up * 0.7f, playerPos + Vector3.up, outRes, () =>
                            {
                                _bagInbound = Mathf.Max(0, _bagInbound - 1);
                                AddToBagOrOverflow(outRes, 1);
                                _gm.NotifyUiDirty();
                            }, true);
                            _gm.AddPopup(a.position + Vector3.up * 1.35f, $"+1{RanchV10Rules.ResourceIcons[outRes]}", new Color(1f, 0.96f, 0.72f));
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

                // 4) 同步动物动画、羊毛球动态缩放与贴地平整阴影。
                SyncV10AnimalVisuals(pen, pi, dt);
            }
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
                if (pen.pad == null || FlatDistance(_gm.PlayerPos, pen.pad.position) > 1.75f) continue;
                if (Bag[pen.inputResource] <= 0 || pen.feed + pen.feedInFlight >= pen.FeedCapacity) continue;
                pen.feedInFlight++;
                Bag[pen.inputResource]--;
                Vector3 start = _gm.PlayerPos + Vector3.up;
                Vector3 end = pen.troughPos.sqrMagnitude > 0.01f ? pen.troughPos + Vector3.up * 0.45f : pen.pad.position + Vector3.up * 0.65f;
                var target = pen;
                SpawnResourceFlight(start, end, pen.inputResource, () =>
                {
                    target.feedInFlight = Mathf.Max(0, target.feedInFlight - 1);
                    target.feed = Mathf.Min(target.FeedCapacity, target.feed + 1);
                });
                _gm.V10PlayPop(pen.feed + pen.feedInFlight);
            }
        }

        private void TickMachines(float dt)
        {
            float speed = _waterwheelLeft > 0f ? 2f : 1f;
            for (int i = 0; i < Machines.Count; i++)
            {
                var machine = Machines[i];
                machine.IsWorking = false;
                if (!machine.built) { machine.timer = 0f; continue; }
                var pallet = Pallets[machine.outputResource];
                bool hasInput = machine.inputs[machine.inputA] >= machine.amountA && (machine.inputB < 0 || machine.inputs[machine.inputB] >= machine.amountB);
                if (hasInput && pallet.count + machine.outputAmount <= pallet.Capacity)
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
                else if (!hasInput) machine.timer = 0f;
            }
        }

        private void UpdateMachineInputInteractions(float dt)
        {
            for (int i = 0; i < Machines.Count; i++)
            {
                var m = Machines[i];
                if (!m.built || m.pad == null || FlatDistance(_gm.PlayerPos, m.Position) > 1.7f) continue;
                m.inputTimer -= dt;
                if (m.inputTimer > 0f) continue;
                m.inputTimer = 0.10f;
                int resource = -1;
                if (Bag[m.inputA] > 0 && m.inputs[m.inputA] + m.inbound[m.inputA] < 12) resource = m.inputA;
                else if (m.inputB >= 0 && Bag[m.inputB] > 0 && m.inputs[m.inputB] + m.inbound[m.inputB] < 12) resource = m.inputB;
                if (resource < 0) continue;
                Bag[resource]--;
                m.inbound[resource]++;
                var target = m;
                SpawnResourceFlight(_gm.PlayerPos + Vector3.up, m.Position + Vector3.up * 0.8f, resource, () =>
                {
                    target.inbound[resource] = Mathf.Max(0, target.inbound[resource] - 1);
                    target.inputs[resource] = Mathf.Min(12, target.inputs[resource] + 1);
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
            var worker = new V10WorkerRuntime
            {
                assignment = Mathf.Clamp(assignment, 0, 2), stamina = Mathf.Clamp(stamina, 0f, 100f), buffLeft = Mathf.Max(0f, buff),
                position = position, target = position, visual = visual,
                motion = visual != null ? visual.GetComponentInChildren<CozyMeshyPlayerMotion>(true) : null
            };
            Workers.Add(worker);
        }

        private void TickWorkers(float dt)
        {
            var grass = _gm.Bindings?.grassSystem;
            for (int i = 0; i < Workers.Count; i++)
            {
                var worker = Workers[i];
                if (worker.buffLeft > 0f) worker.buffLeft = Mathf.Max(0f, worker.buffLeft - dt);
                float efficiency = worker.buffLeft > 0f ? 1.3f : 1f;
                if (worker.state != "Resting") worker.stamina = Mathf.Max(0f, worker.stamina - dt * 0.22f);
                if (worker.stamina <= 0f && worker.state != "ToCanteen" && worker.state != "Resting")
                {
                    worker.state = "ToCanteen";
                    worker.snackConsumed = false;
                    worker.snackAteApple = false;
                    worker.target = CanteenSeat(i);
                }

                if (worker.state == "ToCanteen")
                {
                    if (MoveWorker(worker, CanteenSeat(i), 2.2f * efficiency, dt)) worker.state = "Resting";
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
                    }
                }
                else if (worker.state == "IdleFull")
                {
                    worker.motion?.SetWorking(false);
                    worker.motion?.SetCarry(worker.carried > 0);
                }
                else if (worker.state == "ToPallet")
                {
                    int resource = RanchV10Rules.CropResourceForGroup(worker.assignment);
                    Vector3 target = Pallets[resource].Position;
                    if (MoveWorker(worker, target, 2.2f * efficiency, dt))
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
                        MoveWorker(worker, target, 2.2f * efficiency, dt);
                        continue;
                    }
                    worker.motion?.SetWorking(true);
                    worker.actionTimer -= dt * efficiency;
                    if (worker.actionTimer <= 0f)
                    {
                        worker.actionTimer = 0.65f;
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
                    if (MoveWorker(worker, worker.target, 2.2f * efficiency, dt)) worker.state = "Harvest";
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
                int free = BagCapacity - BagCount - _bagInbound;
                int barnFree = BarnBuilt ? RanchV10Rules.BarnCapacity - BarnTotal : 0;
                if (free <= 0 && barnFree <= 0) continue;
                pallet.collectTimer -= dt;
                if (pallet.collectTimer > 0f) continue;
                pallet.collectTimer = 0.065f;
                pallet.count--;
                SyncPalletVisual(pallet);
                int resource = pallet.resource;
                bool toBarn = free <= 0;
                if (!toBarn) _bagInbound++;
                var target = pallet;
                SpawnResourceFlight(pallet.Position + Vector3.up * 0.4f, _gm.PlayerPos + Vector3.up, resource, () =>
                {
                    if (toBarn) Barn[resource]++;
                    else
                    {
                        _bagInbound = Mathf.Max(0, _bagInbound - 1);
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

        private int FindBagItemForShelf(int shelfId)
        {
            int best = -1;
            int bestCount = 0;
            for (int r = 0; r < Bag.Length; r++)
                if (ShelfAccepts(shelfId, r) && Bag[r] > bestCount) { best = r; bestCount = Bag[r]; }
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
                int give = Mathf.Min(Bag[r], shelf.Capacity - shelf.Total - shelf.InboundTotal);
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

        public string GetQueueHeadBubbleText()
        {
            var head = QueueHeadCustomer;
            if (head == null || head.shelfId < 0 || head.shelfId >= Shelves.Count) return string.Empty;
            int remaining = Mathf.Max(0, head.wantQty - head.bought);
            if (remaining <= 0) return "😊";
            int preferredRes = ChooseShelfProduct(Shelves[head.shelfId]);
            if (preferredRes < 0) preferredRes = GetDefaultResourceForShelf(head.shelfId);
            string icon = preferredRes >= 0 && preferredRes < RanchV10Rules.ResourceIcons.Length ? RanchV10Rules.ResourceIcons[preferredRes] : "🛒";
            string name = preferredRes >= 0 && preferredRes < RanchV10Rules.ResourceNames.Length ? RanchV10Rules.ResourceNames[preferredRes] : "商品";
            return $"{icon} {name} ×{remaining}";
        }

        private static int GetDefaultResourceForShelf(int shelfId)
        {
            switch (shelfId)
            {
                case 0: return (int)RanchV10Resource.Egg;
                case 1: return (int)RanchV10Resource.Cake;
                case 2: return (int)RanchV10Resource.Sweater;
                case 3: return (int)RanchV10Resource.Cheese;
                case 4: return (int)RanchV10Resource.Apple;
                default: return (int)RanchV10Resource.BerryJam;
            }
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
            return new Vector3(head.x, 0.04f, Mathf.Max(-36.5f, head.z - (cfg.MaxShopQueueLength + 1.4f) * cfg.ShopQueueSpacing));
        }

        private void TickCustomers(float dt)
        {
            var cfg = RanchV103Config.Load();
            int maxQueue = cfg.MaxShopQueueLength; // 默认 5 人单列竖排
            float spacing = cfg.ShopQueueSpacing;  // 默认 1.4m 间距

            int queuedCount = 0;
            for (int i = 0; i < _customers.Count; i++)
                if (_customers[i].state != "Leaving") queuedCount++;

            _customerSpawnTimer -= dt;
            if (_customerSpawnTimer <= 0f)
            {
                _customerSpawnTimer = 5.5f;
                if (queuedCount < maxQueue) SpawnCustomer();
            }

            Vector3 headPos = GetShopQueueHeadPosition();
            Vector3 exitPos = GetCustomerDoorPosition();
            int queueRank = 0;

            for (int i = 0; i < _customers.Count; i++)
            {
                var customer = _customers[i];
                customer.motion?.SetCarry(customer.bought > 0);
                if (customer.state == "Leaving") continue;

                // 严格沿 -Z 轴单列竖向排队（0° 朝北面朝商店，严禁并排挤圆圈）
                Vector3 slotPos = new Vector3(headPos.x, 0.04f, headPos.z - queueRank * spacing);
                bool arrived = MoveVisual(customer.visual, ref customer.position, slotPos, 1.85f, dt);
                if (arrived && customer.visual != null)
                    customer.visual.rotation = Quaternion.Slerp(customer.visual.rotation, Quaternion.identity, Mathf.Clamp01(dt * 12f));

                // 仅排在第 1 位（队首 queueRank == 0）进行商品交付闭环
                if (queueRank == 0 && arrived)
                {
                    if (customer.shelfId < 0 || customer.shelfId >= Shelves.Count) { customer.state = "Leaving"; queueRank++; continue; }
                    var shelf = Shelves[customer.shelfId];
                    customer.buyTimer -= dt;
                    if (customer.buyTimer <= 0f)
                    {
                        customer.buyTimer = 0.85f;
                        int resource = ChooseShelfProduct(shelf);
                        if (resource >= 0)
                        {
                            shelf.items[resource]--;
                            customer.bought++;
                            customer.motion?.SetCarry(true);
                            SyncShelfVisual(shelf);
                            int price = RanchV10Rules.SellPrice(resource);
                            _gm.V10RecordSale(resource, 1, price);
                            SpawnResourceFlight(shelf.Position + Vector3.up * 0.7f, customer.position + Vector3.up * 1.1f, resource, null, false);
                            AddPendingCash(price, customer.position + Vector3.up * 0.9f);
                            if (customer.bought >= customer.wantQty)
                            {
                                _gm.AddPopup(customer.position + Vector3.up * 1.85f, $"😊 +{price * customer.bought}G", new Color(0.56f, 0.96f, 0.54f));
                                customer.state = "Leaving";
                            }
                        }
                    }
                }
                queueRank++;
            }

            // 离店顾客侧移后沿 -Z 离场，绝不穿插后排队伍
            for (int i = _customers.Count - 1; i >= 0; i--)
            {
                var customer = _customers[i];
                if (customer.state != "Leaving") continue;
                Vector3 sideExit = new Vector3(exitPos.x + (i % 2 == 0 ? 2.4f : -2.4f), 0.04f, exitPos.z);
                if (MoveVisual(customer.visual, ref customer.position, sideExit, 2.0f, dt) || FlatDistance(customer.position, sideExit) < 0.6f)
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
            int unlockedCount = 0;
            for (int i = 0; i < Shelves.Count; i++) if (Shelves[i].unlocked && Shelves[i].pad != null) unlockedCount++;
            if (unlockedCount == 0) return;
            int pick = UnityEngine.Random.Range(0, unlockedCount);
            int shelfId = -1;
            for (int i = 0; i < Shelves.Count; i++)
            {
                if (!Shelves[i].unlocked || Shelves[i].pad == null) continue;
                if (pick-- == 0) { shelfId = i; break; }
            }
            if (shelfId < 0) return;
            Vector3 spawn = GetCustomerDoorPosition();
            spawn.y = 0.04f;

            // 按主角身高 1.80m 比例校准顾客身高：女顾客 1.68m / 男顾客 1.64m / 女孩 1.56m。
            int variant = UnityEngine.Random.Range(0, 3);
            GameObject prefab = variant == 0 ? _gm.Bindings?.prefabShopperWoman
                : (variant == 1 ? _gm.Bindings?.prefabShopperBoy : _gm.Bindings?.prefabShopperGirl);
            float height = variant == 0 ? 1.68f : (variant == 1 ? 1.64f : 1.56f);
            var visual = Own(_gm.V10SpawnByHeight("V10_Customer", prefab, spawn, height, 0f, Color.white));
            _customers.Add(new V10CustomerRuntime
            {
                visual = visual, motion = visual != null ? visual.GetComponentInChildren<CozyMeshyPlayerMotion>(true) : null,
                position = spawn, shelfId = shelfId, wantQty = UnityEngine.Random.Range(1, 4),
                buyTimer = 0.45f, slotOffsetX = 0f, state = "Queued"
            });
        }

        private void AddPendingCash(int amount, Vector3 from)
        {
            Vector3 zone = _nodes.CashZone != null ? _nodes.CashZone.position : from;
            SpawnCashFlight(from, zone + Vector3.up * 0.25f, () =>
            {
                PendingShopCash += amount;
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
            for (int i = 0; i < _appleTrees.Count; i++)
            {
                var tree = _appleTrees[i];
                if (tree.cooldown > 0f || tree.visual == null || !UnlockedPlots[tree.plotIndex] || FlatDistance(_gm.PlayerPos, tree.Position) > 1.45f) continue;
                tree.cooldown = 12f;
                tree.shake = 0.65f;
                for (int a = 0; a < 4; a++)
                    SpawnResourceFlight(tree.Position + Vector3.up * 1.4f, _gm.PlayerPos + Vector3.up, (int)RanchV10Resource.Apple,
                        () => AddToBagOrOverflow((int)RanchV10Resource.Apple, 1), true);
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
                    item.visual.position = item.position + Vector3.up * (Mathf.Sin(Time.time * 2.2f + i) * 0.08f);
                    item.visual.Rotate(0f, 18f * dt, 0f);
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
            Transform visual = Own(duck
                ? _gm.V10SpawnPrimitive("V10_RiverDuck", PrimitiveType.Sphere, position, new Vector3(0.42f, 0.30f, 0.52f), new Color(1f, 0.84f, 0.16f))
                : _gm.V10SpawnPrimitive("V10_RiverCrate", PrimitiveType.Cube, position, Vector3.one * 0.46f, new Color(0.55f, 0.32f, 0.14f)));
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
                    _gm.ShowToast($"📦 打捞漂流木箱：{RanchV10Rules.ResourceNames[resource]} +{item.amount}");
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
            AddPad("Pad_Blacksmith", "🔨", "露天铁匠铺", "升级割草机 / 铁锹镐 / 斧头", 1.45f, () => _gm.OpenModal(RanchModalType.V10Blacksmith));
            AddPad("Pad_Canteen", "🍲", "员工食堂", CanteenLevel > 0 ? $"Lv.{CanteenLevel} · 员工 {Workers.Count}/{WorkerCapacity}" : "建造 Lv.1 · 解锁员工", 1.50f, () => _gm.OpenModal(RanchModalType.V10Canteen));
            AddPad("Pad_Well", "💧", "许愿井", _wellCooldown > 0f ? $"恢复 {_wellCooldown:0}s" : "20G 随机返还建材或钻石", 1.35f, () => _gm.OpenModal(RanchModalType.V10Well));
            AddPad("Pad_Waterwheel", "🌊", "水车闸门", _waterwheelLeft > 0f ? $"全机台加速 {_waterwheelLeft:0}s" : "开启全图机台 60s 加速", 1.45f, () => ActivateWaterwheel());
            AddPad("Pad_RvTrial", "🚜", "黄金割草车试用", _rvGoldenMowerLeft > 0f ? $"暴走中 {_rvGoldenMowerLeft:0}s" : "观看RV免费暴走 90 秒", 1.65f, () => ActivateRvGoldenMowerTrial());
            AddPad("Pad_Hub_Subway", "🚇", "暖阳小镇地铁站", "建设中 · 未来通往繁华农贸集市", 1.75f, () => _gm.ShowToast("🚇 暖阳小镇地铁站正在立项建设中，通车后直达「繁华农贸集市」！"));
            AddPad("Pad_Barn", "🏚️", BarnBuilt ? "红谷仓" : "红谷仓 · 大中转仓库", BarnBuilt ? $"溢出缓冲 {BarnTotal}/{RanchV10Rules.BarnCapacity}" : "完成开荒立项后开放", 1.55f,
                () => _gm.OpenModal(BarnBuilt ? RanchModalType.V10Barn : RanchModalType.V10Construction, "barn"));

            for (int i = 0; i < Constructions.Count; i++)
            {
                var c = Constructions[i];
                if (c.completed || c.definition.id == "barn" || c.pad == null || !c.pad.gameObject.activeInHierarchy) continue;
                if (c.definition.id.StartsWith("canteen_")) continue;
                if (!CanAccessConstruction(c, out _)) continue;
                string id = c.definition.id;
                AddPad(c.definition.padKey, "🏗️", c.definition.title, c.started ? $"建造 {RanchV10Rules.FormatTime(c.remaining)}" : "复合投料建造", 1.50f, () => _gm.OpenModal(RanchModalType.V10Construction, id));
            }
            for (int i = 0; i < Shelves.Count; i++)
            {
                var shelf = Shelves[i];
                if (!shelf.unlocked || shelf.pad == null) continue;
                int id = shelf.id;
                AddPad("Pad_Shelf_" + (id + 1), "🏪", GetShelfCategory(id) + "货架", $"库存 {shelf.Total}/{shelf.Capacity} · 靠近自动补货", 1.45f, () => StockShelfFromBag(id));
            }
            _gm.V10SetActivePads(_v10Pads);
        }

        private void AddPad(string key, string icon, string label, string sub, float radius, Action onActivate)
        {
            if (!_nodes.TryPadPosition(key, out Vector3 position)) return;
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
