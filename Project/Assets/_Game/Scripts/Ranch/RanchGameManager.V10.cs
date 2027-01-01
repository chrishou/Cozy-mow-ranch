using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    public partial class RanchGameManager
    {
        private RanchV10System _v10;
        private bool _v10Started;
        private CozyRanch.PenGroundController _v10PenGround;
        public RanchV10System V10 => _v10;
        public bool IsV10Running => _v10Started && _v10 != null && _v10.IsInitialized;
        private bool IsMowStorageFull => IsV10Running ? _v10.BagCount >= _v10.BagCapacity : PlayerGrass >= GetMaxGrassBin();

        private void InitializeV10Runtime(RanchV10SaveData save)
        {
            if (_v10 == null) _v10 = new RanchV10System(this);
            _v10Started = true;
            _v10.Initialize(save);
        }

        public void V10PrepareLegacyScene()
        {
            ClearAllDynamicVisuals();
            _activePadsCache.Clear();
            ActivePadHoldId = null;
            ActivePadHoldProgress = 0f;
            // 清除 V9 旧版 AnimalPenExpansionRig 在 Start 早期写入的北岸中轴泥地矩形，交由 V10 按真实 SubPlot 同步。
            V10SetPenGroundRect(CozyRanch.AnimalPenType.Chicken, Vector4.zero);
            V10SetPenGroundRect(CozyRanch.AnimalPenType.Sheep, Vector4.zero);
            V10SetPenGroundRect(CozyRanch.AnimalPenType.Cow, Vector4.zero);
            if (bindings == null) return;
            EnsureV10HeroHeightAnchor();
            if (bindings.feederTruckVisual != null) bindings.feederTruckVisual.gameObject.SetActive(false);
            if (bindings.wholesaleTruckVisual != null) bindings.wholesaleTruckVisual.gameObject.SetActive(false);
            if (bindings.windmillStage2Ring != null) bindings.windmillStage2Ring.gameObject.SetActive(false);
            if (bindings.portalStage2 != null) bindings.portalStage2.gameObject.SetActive(false);
            if (bindings.plotLockOverlays != null)
                for (int i = 0; i < bindings.plotLockOverlays.Length; i++)
                    if (bindings.plotLockOverlays[i] != null) bindings.plotLockOverlays[i].gameObject.SetActive(false);
            if (bindings.outputPalletVisuals != null)
                for (int i = 0; i < bindings.outputPalletVisuals.Length; i++)
                    if (bindings.outputPalletVisuals[i] != null) bindings.outputPalletVisuals[i].gameObject.SetActive(false);
            if (bindings.troughHayVisuals != null)
                for (int i = 0; i < bindings.troughHayVisuals.Length; i++)
                    if (bindings.troughHayVisuals[i] != null) bindings.troughHayVisuals[i].gameObject.SetActive(false);
            if (_floorPadVisuals != null)
                for (int i = 0; i < _floorPadVisuals.Length; i++)
                    if (_floorPadVisuals[i] != null) _floorPadVisuals[i].gameObject.SetActive(false);
            SyncPadVisuals();
        }

        private void EnsureV10HeroHeightAnchor()
        {
            if (bindings == null || bindings.playerFootVisual == null) return;
            Transform model = bindings.playerFootVisual.Find("FarmerModel_Meshy01");
            if (model == null) return;
            var rends = model.GetComponentsInChildren<Renderer>(true);
            bool found = false;
            Bounds b = default;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null || rends[i].gameObject.name.Contains("BlobShadow")) continue;
                if (!found) { b = rends[i].bounds; found = true; }
                else b.Encapsulate(rends[i].bounds);
            }
            if (found && b.size.y > 0.2f && (b.size.y < 1.65f || b.size.y > 1.95f))
            {
                float ratio = 1.80f / b.size.y;
                model.localScale *= ratio;
            }

            if (bindings.playerBackDrawerRoot != null)
            {
                bindings.playerBackDrawerRoot.localPosition = new Vector3(0f, 0.56f, -0.35f);
                bindings.playerBackDrawerRoot.localRotation = Quaternion.identity;
            }

            // 按人物真实头部网格包围盒精确贴合草帽（水平居中、零歪斜、紧贴发顶绝不悬浮）
            V10AlignCharacterHat(bindings.playerFootVisual, isWideBrim: true);
        }

        /// <summary>
        /// 按角色真实身体/头部网格包围盒精确校准头顶帽子（OccupationalHat）：
        /// 消除 FBX 骨骼旋转造成的歪斜与悬浮，水平 X=0 居中、Z 对齐头骨轴线、帽沿紧扣发顶。
        /// </summary>
        public void V10AlignCharacterHat(Transform characterRoot, bool isWideBrim)
        {
            if (characterRoot == null) return;
            Transform hat = FindTransformByName(characterRoot, "OccupationalHat");
            if (hat == null) return;

            var anim = characterRoot.GetComponentInChildren<Animator>(true);
            if (anim != null && anim.isActiveAndEnabled) anim.Update(0f);

            Quaternion savedRot = characterRoot.rotation;
            characterRoot.rotation = Quaternion.identity;

            // 1) 测量角色本体（排除帽子、脚底阴影、背后木箱及手持工具）在角色局部空间的精确包围盒
            var allRends = characterRoot.GetComponentsInChildren<Renderer>(true);
            if (!TryMeasureLocalBounds(characterRoot, allRends, hat, out Bounds bodyLocal))
            {
                characterRoot.rotation = savedRot;
                return;
            }

            // 2) 将帽子归正为角色正面水平姿态（仅微后仰 3° 不遮眼，零左右歪斜！）
            hat.rotation = Quaternion.Euler(-3f, 0f, 0f);

            var hatRends = hat.GetComponentsInChildren<Renderer>(true);
            if (!TryMeasureLocalBounds(characterRoot, hatRends, null, out Bounds hatLocal))
            {
                characterRoot.rotation = savedRot;
                return;
            }

            // 3) 按角色身高归一化帽宽（宽檐草帽 0.34×身高 ≈ 0.61m；技师护目帽 0.25×身高 ≈ 0.44m）
            float targetWidth = bodyLocal.size.y * (isWideBrim ? 0.34f : 0.25f);
            float curWidth = Mathf.Max(0.05f, hatLocal.size.x);
            float scaleRatio = Mathf.Clamp(targetWidth / curWidth, 0.35f, 2.5f);
            hat.localScale *= scaleRatio;

            if (!TryMeasureLocalBounds(characterRoot, hatRends, null, out hatLocal))
            {
                characterRoot.rotation = savedRot;
                return;
            }

            // 4) 精确定位：X 严格居中于人物中轴，Z 对齐头骨/头部中心，底部紧扣发顶（零悬空、不遮眼）
            float targetX = bodyLocal.center.x;
            float targetZ = bodyLocal.center.z;
            if (hat.parent != null && hat.parent != characterRoot &&
                hat.parent.name.IndexOf("Head", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                targetZ = characterRoot.InverseTransformPoint(hat.parent.position).z;
            }
            // 护目帽帽舌朝前突出，包围盒中心略靠前；草帽圆对称略居中
            targetZ += isWideBrim ? -0.01f : 0.045f;
            float targetBottomY = bodyLocal.max.y - (isWideBrim ? 0.11f : 0.125f);
            // The skinned culling bounds include headroom for the animation clips.
            if (isWideBrim && anim != null && anim.isHuman && anim.isActiveAndEnabled)
            {
                Transform head = anim.GetBoneTransform(HumanBodyBones.Head);
                Transform upper = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                Transform elbow = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                if (head != null && upper != null && elbow != null)
                {
                    Vector3 pivot = characterRoot.InverseTransformPoint(head.position);
                    float arm = Vector3.Distance(characterRoot.InverseTransformPoint(upper.position),
                        characterRoot.InverseTransformPoint(elbow.position));
                    targetBottomY = Mathf.Min(targetBottomY, pivot.y + arm*1.57f);
                    targetX = pivot.x;
                }
            }

            Vector3 localDelta = new Vector3(
                targetX - hatLocal.center.x,
                targetBottomY - hatLocal.min.y,
                targetZ - hatLocal.center.z);
            hat.position += characterRoot.TransformVector(localDelta);

            characterRoot.rotation = savedRot;
        }

        internal static Transform FindTransformByName(Transform root, string targetName)
        {
            var trs = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < trs.Length; i++)
                if (trs[i] != null && trs[i].name == targetName) return trs[i];
            return null;
        }

        private static bool TryMeasureLocalBounds(Transform spaceRoot, Renderer[] rends, Transform excludeSubtree, out Bounds localBounds)
        {
            localBounds = default;
            bool found = false;
            for (int i = 0; i < rends.Length; i++)
            {
                Renderer r = rends[i];
                if (r == null || !r.enabled) continue;
                Transform tf = r.transform;
                if (excludeSubtree != null && (tf == excludeSubtree || tf.IsChildOf(excludeSubtree))) continue;
                if (IsExcludedCharacterAccessory(tf, spaceRoot)) continue;

                Bounds wb = r.bounds;
                if (wb.size.sqrMagnitude < 0.00001f) continue;
                Vector3 c = wb.center;
                Vector3 e = wb.extents;
                for (int cx = -1; cx <= 1; cx += 2)
                for (int cy = -1; cy <= 1; cy += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                {
                    Vector3 lp = spaceRoot.InverseTransformPoint(new Vector3(c.x + e.x * cx, c.y + e.y * cy, c.z + e.z * cz));
                    if (!found) { localBounds = new Bounds(lp, Vector3.zero); found = true; }
                    else localBounds.Encapsulate(lp);
                }
            }
            return found;
        }

        private static bool IsExcludedCharacterAccessory(Transform tf, Transform stopAt)
        {
            Transform cur = tf;
            while (cur != null && cur != stopAt)
            {
                string n = cur.name;
                if (n.IndexOf("BlobShadow", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n == "PF_PlayerBackDrawer" ||
                    n == "H04_BackCrate_Visual" ||
                    n == "V10_PlayerBackStack" ||
                    n == "FarmGrip" || n == "V103_HandheldToolMount")
                    return true;
                cur = cur.parent;
            }
            return false;
        }

        public void V10SetPenGroundRect(CozyRanch.AnimalPenType type, Vector4 rect)
        {
            if (_v10PenGround == null) _v10PenGround = FindObjectOfType<CozyRanch.PenGroundController>(true);
            if (_v10PenGround != null) _v10PenGround.SetPenRectImmediate(type, rect);
        }

        public Transform V10SpawnSimple(string name, GameObject prefab, Vector3 position, float size, float yaw, Color color)
            => SpawnSimpleVisual(name, prefab, position, size, yaw, color);

        public Transform V10SpawnByHeight(string name, GameObject prefab, Vector3 position, float targetHeight, float yaw, Color color)
            => SpawnSimpleVisual(name, prefab, position, targetHeight, yaw, color, scaleByHeight: true);

        public Transform V10SpawnPrimitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
            => SpawnPrimitiveToken(name, type, position, scale, color);

        public void V10PlayProduceSparkle(Vector3 position, int count = 5)
        {
            if (RanchVfxController.Instance != null) RanchVfxController.Instance.PlayProduceSparkle(position, count);
        }

        public void V10SetActivePads(List<ActivePadInfo> pads)
        {
            _activePadsCache.Clear();
            for (int i = 0; i < pads.Count; i++) _activePadsCache.Add(pads[i]);
        }

        public void V10UpdatePadHold(float dt) => UpdatePadHoldInteraction(dt);
        public void V10PlayPop(int combo) => PlayDeliverPop(combo);

        public void V10PlayUpgrade(Vector3 position)
        {
            if (RanchVfxController.Instance != null) RanchVfxController.Instance.PlayUpgradeBurst(position);
            PlayDeliverPop(7);
        }

        public void V10PlayObstacleHit(Vector3 position, bool axe)
        {
            if (RanchVfxController.Instance != null) RanchVfxController.Instance.PlayProduceSparkle(position, 4);
            PlayDeliverPop(axe ? 2 : 4);
        }

        public void V10PlayForge(Vector3 position, int strike)
        {
            if (RanchVfxController.Instance != null) RanchVfxController.Instance.PlayUpgradeBurst(position);
            PlayDeliverPop(4 + strike * 3);
        }

        public void V10RecordSale(int resource, int quantity, int gold)
        {
            ProductType? product = null;
            switch ((RanchV10Resource)resource)
            {
                case RanchV10Resource.Egg: product = ProductType.Egg; break;
                case RanchV10Resource.Cake: product = ProductType.Cake; break;
                case RanchV10Resource.Wool: product = ProductType.Wool; break;
                case RanchV10Resource.Sweater: product = ProductType.Sweater; break;
                case RanchV10Resource.Milk: product = ProductType.Milk; break;
                case RanchV10Resource.Cheese: product = ProductType.Cheese; break;
            }
            RecordSale(product, quantity, gold);
        }

        public void V10CashPicked(Vector3 position, int amount)
        {
            if (RanchVfxController.Instance != null) RanchVfxController.Instance.PlayCashPop(position);
            OnCashPickedUp?.Invoke(position, amount);
        }

        private float _v10FeedTossCd;

        public void V10TriggerPlayerFeedToss()
        {
            if (Time.unscaledTime < _v10FeedTossCd) return;
            _v10FeedTossCd = Time.unscaledTime + 1.15f;
            _playerMotion?.TriggerFeedToss();
        }

        public void V10TriggerPlayerBroomSwing() => _playerMotion?.TriggerBroomSwing();
        public void V10TriggerPlayerVictorySpin() => _playerMotion?.TriggerVictorySpin();

        public void V10AddLifetimeMowed(int amount) => LifetimeMowed += Mathf.Max(0, amount);

        private bool V10TryGetGuideTarget(out Vector3 target, out string label, out Color color)
        {
            target = Vector3.zero;
            label = null;
            color = new Color(0.20f, 0.58f, 0.72f, 0.96f);
            if (!IsV10Running) return false;
            if (_v10.TryStarterGoal(out target, out label, out _)) return true;
            if (_v10.FarmTiles.Count > 0 && _v10.CountClearableLockedFarmTiles(0) > 0)
            {
                for (int i = 0; i < _v10.FarmTiles.Count; i++)
                {
                    var ft = _v10.FarmTiles[i];
                    if (ft.group == 0 && ft.state < V10FarmTileState.EmptySoil && _v10.PickLevel >= ft.requiredShovelLv)
                    {
                        target = ft.worldPos;
                        label = "先清荒地";
                        return true;
                    }
                }
            }
            if (_v10.PlotZones.Count > 0)
            {
                var nextPlot = _v10.GetNextRecommendedPlotZone();
                if (nextPlot != null)
                {
                    target = nextPlot.stage == PlotUnlockStage.ReadyToPay ? nextPlot.RingWorldPos : nextPlot.transform.position;
                    label = nextPlot.stage == PlotUnlockStage.Wilderness ? "去开荒"
                        : (nextPlot.stage == PlotUnlockStage.ReadyToPay ? "去投料" : "施工中");
                    return true;
                }
            }
            else
            {
                for (int i = 0; i < _v10.Constructions.Count; i++)
                {
                    var construction = _v10.Constructions[i];
                    if (construction.completed || construction.pad == null || !_v10.CanAccessConstruction(construction, out _)) continue;
                    target = construction.Position;
                    label = construction.started ? "查看建造" : "去投料";
                    return true;
                }
            }
            if (_v10.CanteenLevel > 0 && _v10.Workers.Count < _v10.WorkerCapacity && _v10.Nodes.TryPadPosition("Pad_Canteen", out target))
            {
                label = "雇佣员工";
                return true;
            }
            for (int i = 0; i < _v10.Pallets.Count; i++)
            {
                var pallet = _v10.Pallets[i];
                if (pallet.count <= 0 || pallet.anchor == null || pallet.resource == (int)RanchV10Resource.Barn) continue;
                target = pallet.Position;
                label = "巡视收菜";
                return true;
            }
            return false;
        }
    }
}
