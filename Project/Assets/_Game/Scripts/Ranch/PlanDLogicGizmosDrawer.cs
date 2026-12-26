using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CozyMowRanch
{
    /// <summary>
    /// Live Scene-View Gizmos & Labels visualizer driven directly by Editor-placed Transforms & Trigger Zones
    /// in RanchSceneBindings (under 14_Logic_Anchors_And_Bounds). Drag any anchor in the Hierarchy to move it live!
    /// Also ensures all rounded-square/rectangular EditableItemZone objects exist under 15_ItemDropZones_Editable
    /// so every zone is visible, movable, scalable (X/Z), and rotatable (Y) directly in Edit Mode (NEVER overwrites user edits).
    /// </summary>
    [ExecuteAlways]
    public class PlanDLogicGizmosDrawer : MonoBehaviour
    {
        public bool showGizmos = true;
        public bool showLabels = true;
        public bool autoEnsureEditableZones = true;
        public RanchSceneBindings bindings;

        private bool _zonesEnsured;

        public static readonly Vector3[] InteractionPadsP01ToP15 =
        {
            new Vector3(-7.6f, 0.08f, RanchGameplayRules.GetSouthGatePadZ(19.2f)), // P01 Cow: 0.2m outside south fence
            new Vector3(-7.6f, 0.08f, RanchGameplayRules.GetSouthGatePadZ(12.2f)), // P02 Sheep: 0.2m outside south fence
            new Vector3(-7.6f, 0.08f, RanchGameplayRules.GetSouthGatePadZ(5.1f)),  // P03 Chicken: 0.2m outside south fence
            new Vector3( 0.6f, 0.08f, 19.2f), // P04 Cow Trough
            new Vector3( 0.6f, 0.08f, 12.2f), // P05 Sheep Trough
            new Vector3( 0.6f, 0.08f,  5.1f), // P06 Chicken Trough
            new Vector3(-6.5f, 0.08f, -1.8f), // P07 Pickup Grass Bay
            new Vector3(-1.8f, 0.08f,-10.6f), // P08 Meadow Center
            new Vector3(10.8f, 0.08f, -9.8f), // P09 Tractor Garage
            new Vector3( 7.8f, 0.08f, 18.2f), // P10 Red Barn & HR
            new Vector3( 8.8f, 0.08f, 12.8f), // P11 Bakery Pad
            new Vector3( 8.8f, 0.08f,  7.0f), // P12 Loom Pad
            new Vector3( 8.8f, 0.08f,  1.2f), // P13 Cheese Pad
            new Vector3( 3.2f, 0.08f,-22.8f), // P14 Cashier Left Pad
            new Vector3(13.3f, 0.08f,-29.0f)  // P15 Wholesale Truck Pad
        };

        public static readonly Vector3[] OutputPalletsO01ToO03 =
        {
            new Vector3(8.8f, 0.08f, 14.2f), // O01 Bakery Pallet
            new Vector3(8.8f, 0.08f,  8.4f), // O02 Loom Pallet
            new Vector3(8.8f, 0.08f,  2.6f)  // O03 Cheese Pallet
        };

        public static readonly Vector3[] TruckLRouteWaypoints =
        {
            new Vector3(-13.0f, 0.25f, -1.0f),
            new Vector3( -6.5f, 0.25f, -1.0f),
            new Vector3(  4.9f, 0.25f, -1.0f),
            new Vector3(  4.9f, 0.25f,  5.1f),
            new Vector3(  4.9f, 0.25f, 12.2f),
            new Vector3(  4.9f, 0.25f, 19.2f)
        };

        public static readonly Vector3[] SpawnAndWaypoints =
        {
            new Vector3( -1.8f, 0.25f, -1.8f), // SP_Player
            new Vector3( -7.6f, 0.25f, 19.2f), // SP_Cow
            new Vector3( -7.6f, 0.25f, 12.2f), // SP_Sheep
            new Vector3( -7.6f, 0.25f,  5.1f), // SP_Chicken
            new Vector3(-16.5f, 0.25f,-28.6f), // SP_Cust_L
            new Vector3(  9.0f, 0.25f,-28.6f), // SP_Cust_R
            new Vector3(  5.2f, 0.25f,-24.2f), // WP_Queue
            new Vector3( 15.5f, 0.25f, 30.7f), // Portal_Stage2 (Windmill)
            new Vector3(-11.4f, 0.25f,-23.4f), // S01
            new Vector3( -6.4f, 0.25f,-23.4f), // S02
            new Vector3( -1.4f, 0.25f,-23.4f), // S03
            new Vector3(-11.4f, 0.25f,-25.8f), // S04
            new Vector3( -6.4f, 0.25f,-25.8f), // S05
            new Vector3( -1.4f, 0.25f,-25.8f)  // S06
        };

        private void OnEnable()
        {
            if (bindings == null) bindings = GetComponent<RanchSceneBindings>();
            if (autoEnsureEditableZones && !_zonesEnsured)
                EnsureEditableItemZonesExist();
        }

        /// <summary>
        /// Strictly additive: creates missing EditableItemZone objects under 15_ItemDropZones_Editable
        /// so every square/rectangular item zone is visible and editable (move/scale/rotate) in Edit Mode.
        /// NEVER modifies any zone that already exists!
        /// </summary>
        public void EnsureEditableItemZonesExist()
        {
            if (bindings == null) bindings = GetComponent<RanchSceneBindings>();
            if (bindings == null) return;
            _zonesEnsured = true;

            const string rootName = "15_ItemDropZones_Editable";
            var existingRoot = GameObject.Find(rootName);
            Transform root = existingRoot != null ? existingRoot.transform : null;
            if (root == null)
            {
                var go = new GameObject(rootName);
                root = go.transform;
#if UNITY_EDITOR
                if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(go, "Create Editable Item Drop Zones");
#endif
            }

            var existingZones = root.GetComponentsInChildren<EditableItemZone>(true);
            var existingSet = new HashSet<string>();
            for (int i = 0; i < existingZones.Length; i++)
                if (existingZones[i] != null && !string.IsNullOrEmpty(existingZones[i].zoneTag))
                    existingSet.Add(existingZones[i].zoneTag);

            bool createdAny = false;

            void AddIfMissing(string objName, string tag, string label, Vector3 pos, Vector2 sizeXZ, Color col)
            {
                if (existingSet.Contains(tag)) return;
                existingSet.Add(tag);
                var zGo = new GameObject(objName);
                zGo.transform.SetParent(root, false);
                zGo.transform.position = new Vector3(pos.x, 0.052f, pos.z);
                zGo.transform.rotation = Quaternion.identity;
                zGo.transform.localScale = new Vector3(sizeXZ.x, 1f, sizeXZ.y);
                var ez = zGo.AddComponent<EditableItemZone>();
                ez.zoneTag = tag;
                ez.displayLabel = label;
                ez.idleColor = new Color(col.r, col.g, col.b, 0.92f);
                ez.activeColor = new Color(col.r, col.g, col.b, 1.0f);
                ez.EnsureVisualChild();
                ez.ApplyVisualState(false, 0f, false);
                createdAny = true;
#if UNITY_EDITOR
                if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(zGo, $"Create {objName}");
#endif
            }

            Color shelfCol = Color.white;
            Color machineCol = Color.white;
            Color outputCol = Color.white;
            Color troughCol = Color.white;
            Color bayCol = Color.white;
            Color truckCol = Color.white;
            Color whCol = Color.white;

            // 1. 6 Shop Shelves
            if (bindings.shelfAnchors != null)
            {
                for (int i = 0; i < bindings.shelfAnchors.Length; i++)
                {
                    if (bindings.shelfAnchors[i] == null) continue;
                    AddIfMissing($"Zone_Shelf_{i}", $"shelf_{i}", $"货架{i + 1}上架区", bindings.shelfAnchors[i].position, new Vector2(2.9f, 2.9f), shelfCol);
                }
            }

            // 2. 3 Processing Machines + 3 Output Pallets (Machines order: 0=cheese_maker, 1=loom, 2=bakery)
            string[] mNames = { "奶酪机", "织布机", "烘焙炉" };
            int[] wsMap = { 2, 1, 0 }; // workshopPositions/outputPallets order: 0=Bakery, 1=Loom, 2=Cheese
            for (int i = 0; i < 3; i++)
            {
                Vector3 mPos = Vector3.zero;
                bool hasM = false;
                if (bindings.processorVisuals != null && i < bindings.processorVisuals.Length && bindings.processorVisuals[i] != null)
                { mPos = bindings.processorVisuals[i].position; hasM = true; }
                else if (bindings.workshopPositions != null && wsMap[i] < bindings.workshopPositions.Length && bindings.workshopPositions[wsMap[i]] != null)
                { mPos = bindings.workshopPositions[wsMap[i]].position; hasM = true; }
                if (hasM)
                    AddIfMissing($"Zone_Machine_{i}", $"machine_{i}", $"{mNames[i]}投料区", mPos + new Vector3(0f, 0f, -0.65f), new Vector2(3.3f, 3.3f), machineCol);

                Vector3 oPos = Vector3.zero;
                bool hasO = false;
                if (bindings.outputPalletVisuals != null && i < bindings.outputPalletVisuals.Length && bindings.outputPalletVisuals[i] != null)
                { oPos = bindings.outputPalletVisuals[i].position; hasO = true; }
                else if (bindings.outputPallets != null && wsMap[i] < bindings.outputPallets.Length && bindings.outputPallets[wsMap[i]] != null)
                { oPos = bindings.outputPallets[wsMap[i]].position; hasO = true; }
                if (hasO)
                    AddIfMissing($"Zone_Output_{i}", $"output_{i}", $"{mNames[i]}成品区", oPos, new Vector2(2.7f, 2.7f), outputCol);
            }

            // 3. 3 Animal Troughs (Pens order: 0=cow, 1=sheep, 2=chicken)
            string[] tNames = { "牛食槽", "羊食槽", "鸡食槽" };
            for (int i = 0; i < 3; i++)
            {
                Vector3 tPos = Vector3.zero;
                bool hasT = false;
                if (bindings.troughHayVisuals != null && i < bindings.troughHayVisuals.Length && bindings.troughHayVisuals[i] != null)
                { tPos = bindings.troughHayVisuals[i].position; hasT = true; }
                else if (bindings.penTroughs != null && i < bindings.penTroughs.Length && bindings.penTroughs[i] != null)
                { tPos = bindings.penTroughs[i].position; hasT = true; }
                else if (bindings.interactionPads != null && 3 + i < bindings.interactionPads.Length && bindings.interactionPads[3 + i] != null)
                { tPos = bindings.interactionPads[3 + i].position; hasT = true; }
                if (hasT)
                    AddIfMissing($"Zone_Trough_{i}", $"trough_{i}", $"{tNames[i]}喂草区", tPos, new Vector2(3.1f, 3.1f), troughCol);
            }

            // 4. Feeder Grass Bay (P07), Warehouse (P10), Wholesale Truck (P15)
            if (bindings.interactionPads != null)
            {
                if (bindings.interactionPads.Length > 6 && bindings.interactionPads[6] != null)
                    AddIfMissing("Zone_FeederBay_P07", "feeder_bay", "皮卡装草区", bindings.interactionPads[6].position, new Vector2(3.3f, 3.3f), bayCol);
                if (bindings.interactionPads.Length > 9 && bindings.interactionPads[9] != null)
                    AddIfMissing("Zone_Warehouse_P10", "warehouse", "红谷仓存取区", bindings.interactionPads[9].position, new Vector2(3.1f, 3.1f), whCol);
                if (bindings.interactionPads.Length > 14 && bindings.interactionPads[14] != null)
                    AddIfMissing("Zone_WholesaleTruck_P15", "truck_order", "批发车装车区", bindings.interactionPads[14].position, new Vector2(3.1f, 3.1f), truckCol);
            }

#if UNITY_EDITOR
            if (createdAny && !Application.isPlaying)
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

#if UNITY_EDITOR
        private void DrawTag(Vector3 pos, string text)
        {
            if (showLabels && !string.IsNullOrEmpty(text))
                Handles.Label(pos + Vector3.up * 0.65f, text);
        }

        private void DrawTriggerZone(BoxCollider bc, Color col, string label)
        {
            if (bc == null) return;
            Gizmos.color = col;
            Gizmos.DrawWireCube(bc.bounds.center, bc.bounds.size);
            DrawTag(bc.bounds.center, label);
        }

        private void OnDrawGizmos()
        {
            if (!showGizmos) return;
            if (bindings == null) bindings = GetComponent<RanchSceneBindings>();

            // 1. Red Static Obstacle Colliders (non-trigger BoxColliders)
            Gizmos.color = new Color(1.0f, 0.18f, 0.18f, 0.90f);
            var cols = FindObjectsOfType<BoxCollider>(false);
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                if (!c.enabled || c.isTrigger) continue;
                string n = c.gameObject.name;
                if (n.Contains("MacroTerrainPlane") || n.Contains("OuterMeadowSkirt")) continue;
                Matrix4x4 prev = Gizmos.matrix;
                Gizmos.matrix = c.transform.localToWorldMatrix;
                Gizmos.DrawWireCube(c.center, c.size);
                Gizmos.matrix = prev;
            }

            if (bindings == null) return;

            // 2. Green / Magenta Editable Trigger Zones
            DrawTriggerZone(bindings.playableAreaBounds, new Color(0.25f, 1.0f, 0.35f, 0.85f), "PlayableAreaBounds");
            DrawTriggerZone(bindings.grassFieldZone, new Color(0.45f, 0.95f, 0.20f, 0.85f), "GrassFieldZone");
            DrawTriggerZone(bindings.shopInteriorZone, new Color(1.0f, 0.45f, 0.85f, 0.85f), "ShopInteriorZone");
            if (bindings.penSafeBounds != null)
            {
                for (int i = 0; i < bindings.penSafeBounds.Length; i++)
                    if (bindings.penSafeBounds[i] != null)
                        DrawTriggerZone(bindings.penSafeBounds[i], new Color(0.10f, 0.85f, 1.0f, 0.85f), bindings.penSafeBounds[i].name);
            }

            // 3. Yellow Interaction Pads (P01-P15)
            Gizmos.color = new Color(1.0f, 0.92f, 0.15f, 0.85f);
            if (bindings.interactionPads != null)
            {
                for (int i = 0; i < bindings.interactionPads.Length; i++)
                {
                    var t = bindings.interactionPads[i];
                    if (t == null) continue;
                    Gizmos.DrawCube(t.position + Vector3.up * 0.05f, new Vector3(1.1f, 0.08f, 1.1f));
                    DrawTag(t.position, t.name);
                }
            }

            // 4. Orange Output Pallets (O01-O03)
            Gizmos.color = new Color(1.0f, 0.52f, 0.10f, 0.90f);
            if (bindings.outputPallets != null)
            {
                for (int i = 0; i < bindings.outputPallets.Length; i++)
                {
                    var t = bindings.outputPallets[i];
                    if (t == null) continue;
                    Gizmos.DrawCube(t.position + Vector3.up * 0.08f, new Vector3(1.15f, 0.12f, 1.15f));
                    DrawTag(t.position, t.name);
                }
            }

            // 5. Cyan/Blue Spawn Points, Shelves, Queue, Street Lanes & Truck L-Route
            Gizmos.color = new Color(0.10f, 0.82f, 1.0f, 0.95f);
            Transform[] singlePts =
            {
                bindings.spPlayer, bindings.portalStage2, bindings.parkedMowerHome,
                bindings.cashierPadAnchor, bindings.shopSouthDoorExit,
                bindings.spCustLeft, bindings.spCustRight,
                bindings.streetLaneWalk, bindings.streetLaneBike, bindings.streetLaneTrike, bindings.streetLaneCar
            };
            for (int i = 0; i < singlePts.Length; i++)
            {
                if (singlePts[i] == null) continue;
                Gizmos.DrawSphere(singlePts[i].position + Vector3.up * 0.25f, 0.42f);
                DrawTag(singlePts[i].position, singlePts[i].name);
            }
            if (bindings.shelfAnchors != null)
            {
                for (int i = 0; i < bindings.shelfAnchors.Length; i++)
                {
                    var t = bindings.shelfAnchors[i];
                    if (t == null) continue;
                    Gizmos.DrawSphere(t.position + Vector3.up * 0.35f, 0.35f);
                    DrawTag(t.position, t.name);
                }
            }
            if (bindings.queueSlots != null)
            {
                for (int i = 0; i < bindings.queueSlots.Length; i++)
                {
                    var t = bindings.queueSlots[i];
                    if (t == null) continue;
                    Gizmos.DrawSphere(t.position + Vector3.up * 0.25f, 0.28f);
                    DrawTag(t.position, t.name);
                }
            }
            if (bindings.truckLRouteWaypoints != null && bindings.truckLRouteWaypoints.Length > 1)
            {
                for (int i = 0; i < bindings.truckLRouteWaypoints.Length; i++)
                {
                    var t = bindings.truckLRouteWaypoints[i];
                    if (t == null) continue;
                    Gizmos.DrawSphere(t.position + Vector3.up * 0.3f, 0.32f);
                    DrawTag(t.position, t.name);
                    if (i + 1 < bindings.truckLRouteWaypoints.Length && bindings.truckLRouteWaypoints[i + 1] != null)
                        Gizmos.DrawLine(t.position + Vector3.up * 0.3f, bindings.truckLRouteWaypoints[i + 1].position + Vector3.up * 0.3f);
                }
            }
        }
#endif
    }
}
