using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    public sealed partial class RanchV10System
    {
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
                bool bridgeBuilt = obstacle.key == "Obstacles_Bridge_Left" && GetConstruction("bridge_left")?.completed == true
                    || obstacle.key == "Obstacles_Bridge_Right" && GetConstruction("bridge_right")?.completed == true;
                if (bridgeBuilt) { obstacle.cleared = true; obstacle.hp = 0f; }
                if (obstacle.visual != null) obstacle.visual.gameObject.SetActive(!obstacle.cleared);
            }
            for (int i = 0; i < _nodes.CanteenLevels.Length; i++)
                if (_nodes.CanteenLevels[i] != null) _nodes.CanteenLevels[i].gameObject.SetActive(CanteenLevel == i + 1);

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
            for (int i = 0; i < slotCount; i++)
            {
                int layer = i / 4;
                int slot = i % 4;
                Vector3 local = new Vector3((slot % 2 == 0 ? -0.20f : 0.20f), 0.15f + layer * 0.22f, (slot < 2 ? -0.20f : 0.20f));
                Transform visual = Own(SpawnResourceVisual("V10_Pallet_" + RanchV10Rules.PalletNames[pallet.resource], pallet.resource, pallet.anchor.TransformPoint(local), 0.28f));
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

        private void EnsureAnimalCount(V10PenRuntime pen)
        {
            int wanted = 2;
            for (int s = 1; s < 3; s++) if (UnlockedPlots[RanchV10Nodes.PlotIndex(pen.group, s)]) wanted++;
            while (pen.animals.Count < wanted)
            {
                int index = pen.animals.Count;
                int plotIndex = RanchV10Nodes.PlotIndex(pen.group, Mathf.Min(index - 1, 2));
                if (index == 0) plotIndex = RanchV10Nodes.PlotIndex(pen.group, 0);
                Bounds bounds = _nodes.SubPlotBounds[plotIndex];
                Vector3 position = bounds.center + new Vector3((index % 2 == 0 ? -0.3f : 0.3f) * bounds.size.x, 0f, ((index / 2) - 0.5f) * 0.2f * bounds.size.z);
                position.y = 0.04f;
                GameObject prefab = pen.key == "Chicken" ? _gm.Bindings?.prefabChicken : (pen.key == "Sheep" ? _gm.Bindings?.prefabSheep : _gm.Bindings?.prefabCow);
                Transform visual = Own(_gm.V10SpawnSimple("V10_Animal_" + pen.key, prefab, position, pen.key == "Chicken" ? 0.75f : 1.15f, 0f, Color.white));
                pen.animals.Add(new V10AnimalRuntime { visual = visual, position = position, target = position, plotIndex = plotIndex, wanderTimer = UnityEngine.Random.Range(1f, 3f) });
            }
        }

        private void TickPens(float dt)
        {
            float speed = _waterwheelLeft > 0f ? 2f : 1f;
            for (int i = 0; i < Pens.Count; i++)
            {
                var pen = Pens[i];
                var pallet = Pallets[pen.outputResource];
                if (pen.feed > 0 && pallet.count < pallet.Capacity)
                {
                    float animalMultiplier = 1f + Mathf.Max(0, pen.animals.Count - 2) * 0.25f;
                    pen.timer += dt * speed * animalMultiplier;
                    if (pen.timer >= pen.processSeconds)
                    {
                        pen.timer -= pen.processSeconds;
                        pen.feed--;
                        Vector3 start = pen.pad != null ? pen.pad.position + Vector3.up : pallet.Position;
                        var target = pallet;
                        SpawnResourceFlight(start, pallet.Position + Vector3.up * 0.35f, pen.outputResource, () => { AddPallet(target.resource, 1); });
                    }
                }
                else if (pen.feed <= 0) pen.timer = 0f;

                for (int a = 0; a < pen.animals.Count; a++)
                {
                    var animal = pen.animals[a];
                    animal.wanderTimer -= dt;
                    Bounds bounds = _nodes.SubPlotBounds[animal.plotIndex];
                    if (animal.wanderTimer <= 0f || FlatDistance(animal.position, animal.target) < 0.15f)
                    {
                        animal.wanderTimer = UnityEngine.Random.Range(2f, 5f);
                        animal.target = new Vector3(UnityEngine.Random.Range(bounds.min.x + 0.35f, bounds.max.x - 0.35f), 0.04f,
                            UnityEngine.Random.Range(bounds.min.z + 0.35f, bounds.max.z - 0.35f));
                    }
                    MoveVisual(animal.visual, ref animal.position, animal.target, 0.55f, dt);
                }
            }
        }

        private void UpdateFeederInteractions(float dt)
        {
            for (int i = 0; i < Pens.Count; i++)
            {
                var pen = Pens[i];
                if (pen.pad == null || FlatDistance(_gm.PlayerPos, pen.pad.position) > 1.65f) continue;
                if (Bag[pen.inputResource] <= 0 || pen.feed + pen.feedInFlight >= pen.FeedCapacity) continue;
                pen.feedInFlight++;
                Bag[pen.inputResource]--;
                Vector3 start = _gm.PlayerPos + Vector3.up;
                Vector3 end = pen.pad.position + Vector3.up * 0.65f;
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
                        if (pen != null) EnsureAnimalCount(pen);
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
            Transform visual = Own(_gm.V10SpawnSimple("V10_Worker", _gm.Bindings?.prefabFarmer, position, 1.38f, 0f, Color.white));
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

        private void TickCustomers(float dt)
        {
            _customerSpawnTimer -= dt;
            if (_customerSpawnTimer <= 0f)
            {
                _customerSpawnTimer = 7f;
                if (_customers.Count < 6) SpawnCustomer();
            }
            Vector3 exit = _gm.Bindings?.shopSouthDoorExit != null ? _gm.Bindings.shopSouthDoorExit.position : Vector3.zero;
            for (int i = _customers.Count - 1; i >= 0; i--)
            {
                var customer = _customers[i];
                if (customer.state == "Leaving")
                {
                    if (MoveVisual(customer.visual, ref customer.position, exit, 1.7f, dt) || FlatDistance(customer.position, exit) < 0.5f)
                    {
                        ReleaseOwnedVisual(customer.visual);
                        _customers.RemoveAt(i);
                    }
                    continue;
                }
                if (customer.shelfId < 0 || customer.shelfId >= Shelves.Count) { customer.state = "Leaving"; continue; }
                var shelf = Shelves[customer.shelfId];
                if (MoveVisual(customer.visual, ref customer.position, shelf.Position + new Vector3(0f, 0f, -0.75f), 1.55f, dt))
                {
                    customer.buyTimer -= dt;
                    if (customer.buyTimer > 0f) continue;
                    customer.buyTimer = 1.05f;
                    int resource = ChooseShelfProduct(shelf);
                    if (resource < 0) continue; // 缺货时耐心原地等待，绝不因等待流失。
                    shelf.items[resource]--;
                    customer.bought++;
                    SyncShelfVisual(shelf);
                    int price = RanchV10Rules.SellPrice(resource);
                    _gm.V10RecordSale(resource, 1, price);
                    AddPendingCash(price, shelf.Position + Vector3.up * 0.7f);
                    if (customer.bought >= customer.wantQty) customer.state = "Leaving";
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
            Vector3 spawn = _gm.Bindings?.shopSouthDoorExit != null ? _gm.Bindings.shopSouthDoorExit.position : Shelves[shelfId].Position;
            spawn.y = 0.04f;
            GameObject[] prefabs = { _gm.Bindings?.prefabShopperWoman, _gm.Bindings?.prefabShopperBoy, _gm.Bindings?.prefabShopperGirl };
            var visual = Own(_gm.V10SpawnSimple("V10_Customer", prefabs[UnityEngine.Random.Range(0, prefabs.Length)], spawn, 1.32f, 0f, Color.white));
            _customers.Add(new V10CustomerRuntime
            {
                visual = visual, motion = visual != null ? visual.GetComponentInChildren<CozyMeshyPlayerMotion>(true) : null,
                position = spawn, shelfId = shelfId, wantQty = UnityEngine.Random.Range(1, 4), buyTimer = 0.5f, state = "ToShelf"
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
            AddPad("Pad_Barn", "🏚️", BarnBuilt ? "红谷仓" : "红谷仓 · Step 4B", BarnBuilt ? $"溢出缓冲 {BarnTotal}/{RanchV10Rules.BarnCapacity}" : (IsStep4B ? "复合投料建造" : "完成 Step 4A 后开放"), 1.55f,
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
