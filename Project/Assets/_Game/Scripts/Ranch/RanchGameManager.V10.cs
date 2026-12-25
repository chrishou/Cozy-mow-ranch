using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    public partial class RanchGameManager
    {
        private RanchV10System _v10;
        private bool _v10Started;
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
            if (bindings == null) return;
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

        public Transform V10SpawnSimple(string name, GameObject prefab, Vector3 position, float size, float yaw, Color color)
            => SpawnSimpleVisual(name, prefab, position, size, yaw, color);

        public Transform V10SpawnPrimitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
            => SpawnPrimitiveToken(name, type, position, scale, color);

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

        public void V10AddLifetimeMowed(int amount) => LifetimeMowed += Mathf.Max(0, amount);

        private bool V10TryGetGuideTarget(out Vector3 target, out string label, out Color color)
        {
            target = Vector3.zero;
            label = null;
            color = new Color(0.20f, 0.58f, 0.72f, 0.96f);
            if (!IsV10Running) return false;
            for (int i = 0; i < _v10.Constructions.Count; i++)
            {
                var construction = _v10.Constructions[i];
                if (construction.completed || construction.pad == null || !_v10.CanAccessConstruction(construction, out _)) continue;
                target = construction.Position;
                label = construction.started ? "查看建造" : "去投料";
                return true;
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
