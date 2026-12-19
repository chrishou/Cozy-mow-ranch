#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using CozyMowRanch;
using CozyRanch;

namespace CozyMowRanch.Editor
{
    public static class Stage1BlueprintInPlaceMigrator
    {
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string InteractRingMatPath = "Assets/_Game/Art/Materials/Stage1/Mat_S1_InteractRing.mat";
        private const string InteractRingPrefabPath = "Assets/_Game/Prefabs/Stage1/PF_InteractRing.prefab";

        public static void DumpAllGateAlignments()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var sb = new StringBuilder();
            string[] pens = { "Cow", "Sheep", "Chicken" };
            string[] lvs = { "LV1", "LV2", "LV3" };
            foreach (var pen in pens)
            {
                var pipe = GameObject.Find($"Pipeline_{pen}");
                if (pipe == null) continue;
                foreach (var lv in lvs)
                {
                    var fg = pipe.transform.Find($"Fences_{pen}_{lv}");
                    if (fg == null) continue;
                    sb.AppendLine($"=== Fences_{pen}_{lv} ===");
                    for (int i = 0; i < fg.childCount; i++)
                    {
                        var c = fg.GetChild(i);
                        Bounds b = GetHierarchyBounds(c);
                        sb.AppendLine($"  {c.name}: pos={c.position} boundsX=[{b.min.x:F2}..{b.max.x:F2}] boundsZ=[{b.min.z:F2}..{b.max.z:F2}]");
                    }
                }
            }

            string[] others = { "MeadowPerimeterFence", "NorthLowStoneWallAndGate", "Door_ShopNorthBack", "Door_TractorGarage" };
            foreach (var o in others)
            {
                var go = GameObject.Find(o);
                if (go == null) continue;
                sb.AppendLine($"=== {o} ===");
                for (int i = 0; i < go.transform.childCount; i++)
                {
                    var c = go.transform.GetChild(i);
                    Bounds b = GetHierarchyBounds(c);
                    sb.AppendLine($"  {c.name}: pos={c.position} boundsX=[{b.min.x:F2}..{b.max.x:F2}] boundsZ=[{b.min.z:F2}..{b.max.z:F2}]");
                }
            }

            Debug.Log("[GateAlignDump]\n" + sb.ToString());
        }

        private static Bounds GetHierarchyBounds(Transform root)
        {
            var rs = root.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(root.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        public static void FixPivotHierarchyAndRemoveShopBackMeadowGateInPlace()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var oldCombined = GameObject.Find("00_CombinedStaticBatches");
            if (oldCombined != null) UnityEngine.Object.DestroyImmediate(oldCombined);

            Material matWoodWarm = FindMat("Mat_S1_WoodWarm", new Color(0.76f, 0.50f, 0.25f));
            Material matWoodDark = FindMat("Mat_S1_WoodDark", new Color(0.45f, 0.28f, 0.15f));

            // 1. Place Pivot_Door_L / Pivot_Door_R as DIRECT children of SouthGate_LV* (no intermediate Gate_* wrapper!)
            string[] pens = { "Cow", "Sheep", "Chicken" };
            string[] lvs  = { "LV1", "LV2", "LV3" };
            foreach (var pen in pens)
            {
                var pipe = GameObject.Find($"Pipeline_{pen}");
                if (pipe == null) continue;
                foreach (var lv in lvs)
                {
                    var fg = pipe.transform.Find($"Fences_{pen}_{lv}");
                    if (fg == null) continue;
                    for (int i = 0; i < fg.childCount; i++)
                    {
                        var c = fg.GetChild(i);
                        if (c.name.StartsWith("SouthGate_"))
                        {
                            BuildDirectDoubleDoorPivots(c, 0.95f, 0.93f, 0.78f, matWoodWarm, matWoodDark);
                            break;
                        }
                    }
                }
            }

            // 2. MeadowNorthDoubleGate & NorthStoneGate: direct Pivot_Door_L / Pivot_Door_R children
            var meadowN = GameObject.Find("MeadowNorthDoubleGate");
            if (meadowN != null) BuildDirectDoubleDoorPivots(meadowN.transform, 1.30f, 1.28f, 0.78f, matWoodWarm, matWoodDark);

            var northStone = GameObject.Find("NorthStoneGate");
            if (northStone != null) BuildDirectDoubleDoorPivots(northStone.transform, 1.25f, 1.23f, 0.85f, matWoodWarm, matWoodDark);

            // 3. Remove the meadow gate behind the shop (MeadowSouthDoubleGate) leaving a clean open archway
            var meadowS = GameObject.Find("MeadowSouthDoubleGate");
            if (meadowS != null) UnityEngine.Object.DestroyImmediate(meadowS);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[CozyMow] FixPivotHierarchyAndRemoveShopBackMeadowGateInPlace complete!");
        }

        private static void BuildDirectDoubleDoorPivots(Transform gateRoot, float hingeOffsetX, float leafSpanX, float height, Material matWarm, Material matDark)
        {
            for (int i = gateRoot.childCount - 1; i >= 0; i--)
            {
                var c = gateRoot.GetChild(i);
                if (c.name == "WingL" || c.name == "WingR" || c.name.StartsWith("Gate_") || c.name == "Pivot_Door_L" || c.name == "Pivot_Door_R")
                    UnityEngine.Object.DestroyImmediate(c.gameObject);
            }

            BuildFenceLeaf(gateRoot, "Pivot_Door_L", -hingeOffsetX, +leafSpanX, height, matWarm, matDark);
            BuildFenceLeaf(gateRoot, "Pivot_Door_R", +hingeOffsetX, -leafSpanX, height, matWarm, matDark);
            ClearStaticRecursive(gateRoot.gameObject);
        }

        public static void FixAllGateOpeningsAndPostsInPlace()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var oldCombined = GameObject.Find("00_CombinedStaticBatches");
            if (oldCombined != null) UnityEngine.Object.DestroyImmediate(oldCombined);

            Material matWoodWarm = FindMat("Mat_S1_WoodWarm", new Color(0.76f, 0.50f, 0.25f));
            Material matWoodDark = FindMat("Mat_S1_WoodDark", new Color(0.45f, 0.28f, 0.15f));

            // 1. Meadow North & South Double Gates: opening is [-3.30 .. -0.30] (width 3.00m, center -1.80)
            FixGatePostsAndLeaves("MeadowNorthDoubleGate", "Gate_MeadowNorth", 1.40f, 1.30f, 1.28f, 0.78f, matWoodWarm, matWoodDark);
            FixGatePostsAndLeaves("MeadowSouthDoubleGate", "Gate_MeadowSouth", 1.40f, 1.30f, 1.28f, 0.78f, matWoodWarm, matWoodDark);

            // 2. North Stone Wall Gate: stone pillars are [2.85 .. 5.75] (width 2.90m, center 4.30)
            FixGatePostsAndLeaves("NorthStoneGate", "Gate_NorthStone", 1.35f, 1.25f, 1.23f, 0.85f, matWoodWarm, matWoodDark);

            // 3. Ensure Mat_S1_DynamicGround _ChickenRect matches LV1 pen width (8m) in Edit Mode
            var dynMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Stage1/Mat_S1_DynamicGround.mat");
            if (dynMat != null)
            {
                dynMat.SetVector("_ChickenRect", new Vector4(-1.55f, 4.8f, 4.0f, 2.5f));
                dynMat.SetVector("_SheepRect", new Vector4(-1.55f, 12.5f, 4.0f, 2.5f));
                dynMat.SetVector("_CowRect", new Vector4(-1.55f, 20.2f, 4.0f, 2.5f));
                EditorUtility.SetDirty(dynMat);
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[CozyMow] FixAllGateOpeningsAndPostsInPlace complete!");
        }

        private static void FixGatePostsAndLeaves(string gateObjName, string gateChildName, float postOffsetX, float hingeOffsetX, float leafSpanX, float height, Material matWarm, Material matDark)
        {
            var go = GameObject.Find(gateObjName);
            if (go == null) return;
            var postL = go.transform.Find("PostL");
            if (postL != null) postL.localPosition = new Vector3(-postOffsetX, 0.62f, 0f);
            var postR = go.transform.Find("PostR");
            if (postR != null) postR.localPosition = new Vector3(+postOffsetX, 0.62f, 0f);
            BuildWoodenFenceDoubleDoor(go.transform, gateChildName, hingeOffsetX, leafSpanX, height, matWarm, matWoodDarkFallback(matDark));
        }

        private static Material matWoodDarkFallback(Material m) => m;

        public static void AddHingedGatesAndDoorsInPlace()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var oldCombined = GameObject.Find("00_CombinedStaticBatches");
            if (oldCombined != null) UnityEngine.Object.DestroyImmediate(oldCombined);

            // Reuse existing Stage1 materials so SetPass & style stay 100% consistent
            Material matWoodWarm = FindMat("Mat_S1_WoodWarm", new Color(0.76f, 0.50f, 0.25f));
            Material matWoodDark = FindMat("Mat_S1_WoodDark", new Color(0.45f, 0.28f, 0.15f));
            Material matBarnRed  = FindMat("Mat_S1_BarnRoofRed", new Color(0.72f, 0.22f, 0.17f));
            Material matCream    = FindMat("Mat_S1_Cream", new Color(0.95f, 0.91f, 0.84f));

            int count = 0;

            // 1. Three Animal Pens (Cow / Sheep / Chicken) South Gates across LV1 / LV2 / LV3
            string[] pens = { "Cow", "Sheep", "Chicken" };
            string[] lvs  = { "LV1", "LV2", "LV3" };
            foreach (var pen in pens)
            {
                var pipeline = GameObject.Find($"Pipeline_{pen}");
                if (pipeline == null) continue;
                foreach (var lv in lvs)
                {
                    var fenceGrp = pipeline.transform.Find($"Fences_{pen}_{lv}");
                    if (fenceGrp == null) continue;
                    // Find SouthGate_* child
                    Transform southGate = null;
                    for (int i = 0; i < fenceGrp.childCount; i++)
                    {
                        var c = fenceGrp.GetChild(i);
                        if (c.name.StartsWith("SouthGate_")) { southGate = c; break; }
                    }
                    if (southGate != null)
                    {
                        BuildWoodenFenceDoubleDoor(southGate, $"Gate_{pen}_{lv}", 0.95f, 0.93f, 0.78f, matWoodWarm, matWoodDark);
                        count++;
                    }
                }
            }

            // 2. Meadow North & South Double Gates
            var meadowN = GameObject.Find("MeadowNorthDoubleGate");
            if (meadowN != null)
            {
                BuildWoodenFenceDoubleDoor(meadowN.transform, "Gate_MeadowNorth", 0.95f, 0.93f, 0.78f, matWoodWarm, matWoodDark);
                count++;
            }
            var meadowS = GameObject.Find("MeadowSouthDoubleGate");
            if (meadowS != null)
            {
                BuildWoodenFenceDoubleDoor(meadowS.transform, "Gate_MeadowSouth", 0.95f, 0.93f, 0.78f, matWoodWarm, matWoodDark);
                count++;
            }

            // 3. North Stone Wall Gate
            var northStoneGate = GameObject.Find("NorthStoneGate");
            if (northStoneGate != null)
            {
                BuildWoodenFenceDoubleDoor(northStoneGate.transform, "Gate_NorthStone", 0.95f, 0.93f, 0.85f, matWoodWarm, matWoodDark);
                count++;
            }

            // 4. Shop North Back Door (saloon-style wooden double swing doors at X=-1.80, Z=-19.20)
            var shopRoot = GameObject.Find("06_Direct_Retail_Shop");
            if (shopRoot != null)
            {
                var oldDoor = shopRoot.transform.Find("Door_ShopNorthBack");
                if (oldDoor != null) UnityEngine.Object.DestroyImmediate(oldDoor.gameObject);
                var doorGo = new GameObject("Door_ShopNorthBack");
                doorGo.transform.SetParent(shopRoot.transform, false);
                doorGo.transform.position = new Vector3(-1.80f, 0f, -19.20f);
                ClearStaticRecursive(doorGo);

                BuildSaloonDoorLeaf(doorGo.transform, "Pivot_Door_L", -1.19f, +1.17f, matWoodWarm, matWoodDark);
                BuildSaloonDoorLeaf(doorGo.transform, "Pivot_Door_R", +1.19f, -1.17f, matWoodWarm, matWoodDark);
                count++;
            }

            // 5. East Tractor Garage Double Doors (closed by default at MowerGarage_Meshy doorway)
            var barnRoot = GameObject.Find("05_Barn_And_MeadowGarage");
            var garage = GameObject.Find("MowerGarage_Meshy");
            if (barnRoot != null && garage != null)
            {
                var oldGarageDoor = barnRoot.transform.Find("Door_TractorGarage");
                if (oldGarageDoor != null) UnityEngine.Object.DestroyImmediate(oldGarageDoor.gameObject);

                // MowerGarage_Meshy has a +90deg X-axis FBX bake on its Transform, so use pure Y-axis yaw (48 deg)
                Quaternion rot = Quaternion.Euler(0f, 48f, 0f);
                Vector3 doorwayCenter = new Vector3(garage.transform.position.x, 0.03f, garage.transform.position.z) + rot * new Vector3(0f, 0f, -1.75f);

                var doorGo = new GameObject("Door_TractorGarage");
                doorGo.transform.SetParent(barnRoot.transform, false);
                doorGo.transform.position = doorwayCenter;
                doorGo.transform.rotation = rot;
                ClearStaticRecursive(doorGo);

                BuildBarnGarageDoorLeaf(doorGo.transform, "Pivot_Door_L", -1.05f, +1.03f, matBarnRed, matCream);
                BuildBarnGarageDoorLeaf(doorGo.transform, "Pivot_Door_R", +1.05f, -1.03f, matBarnRed, matCream);

                // Tuck ParkedGarageMower slightly deeper inside the garage so it doesn't clip through the closed doors
                var pm = GameObject.Find("ParkedGarageMower");
                if (pm != null) pm.transform.position = new Vector3(13.75f, 0.04f, -8.95f);
                MoveObj("ParkedMowerHome", new Vector3(13.75f, 0.04f, -8.95f));
                count++;
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[CozyMow] AddHingedGatesAndDoorsInPlace complete! Built/updated {count} hinged Gate_/Door_ assemblies.");
        }

        private static void BuildWoodenFenceDoubleDoor(Transform gatePostParent, string gateName, float hingeOffsetX, float leafSpanX, float height, Material matWarm, Material matDark)
        {
            // Remove old open WingL / WingR or previous Gate_*
            for (int i = gatePostParent.childCount - 1; i >= 0; i--)
            {
                var c = gatePostParent.GetChild(i);
                if (c.name == "WingL" || c.name == "WingR" || c.name.StartsWith("Gate_"))
                    UnityEngine.Object.DestroyImmediate(c.gameObject);
            }

            var gateRoot = new GameObject(gateName);
            gateRoot.transform.SetParent(gatePostParent, false);
            gateRoot.transform.localPosition = Vector3.zero;
            gateRoot.transform.localRotation = Quaternion.identity;

            BuildFenceLeaf(gateRoot.transform, "Pivot_Door_L", -hingeOffsetX, +leafSpanX, height, matWarm, matDark);
            BuildFenceLeaf(gateRoot.transform, "Pivot_Door_R", +hingeOffsetX, -leafSpanX, height, matWarm, matDark);
            ClearStaticRecursive(gateRoot);
        }

        private static void BuildFenceLeaf(Transform parent, string pivotName, float hingeX, float signedSpanX, float height, Material matWarm, Material matDark)
        {
            var pivot = new GameObject(pivotName);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = new Vector3(hingeX, 0f, 0f);
            pivot.transform.localRotation = Quaternion.identity;

            float dir = Mathf.Sign(signedSpanX);
            float w = Mathf.Abs(signedSpanX);
            float midX = dir * w * 0.5f;

            // Top & bottom horizontal rails
            CreateBox(pivot.transform, "RailTop",    new Vector3(midX, height * 0.82f, 0f), new Vector3(w, 0.11f, 0.08f), matWarm);
            CreateBox(pivot.transform, "RailBottom", new Vector3(midX, height * 0.30f, 0f), new Vector3(w, 0.11f, 0.08f), matWarm);
            // Vertical pickets (3 slats)
            for (int i = 0; i < 3; i++)
            {
                float px = dir * (0.16f + i * (w - 0.32f) * 0.5f);
                CreateBox(pivot.transform, $"Picket_{i}", new Vector3(px, height * 0.54f, 0f), new Vector3(0.11f, height * 0.86f, 0.07f), matDark);
            }
        }

        private static void BuildSaloonDoorLeaf(Transform parent, string pivotName, float hingeX, float signedSpanX, Material matWarm, Material matDark)
        {
            var pivot = new GameObject(pivotName);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = new Vector3(hingeX, 0f, 0f);
            pivot.transform.localRotation = Quaternion.identity;

            float dir = Mathf.Sign(signedSpanX);
            float w = Mathf.Abs(signedSpanX);
            float midX = dir * w * 0.5f;

            CreateBox(pivot.transform, "DoorPanel", new Vector3(midX, 1.12f, 0f), new Vector3(w, 1.56f, 0.08f), matWarm);
            CreateBox(pivot.transform, "TopRail",   new Vector3(midX, 1.84f, 0f), new Vector3(w, 0.12f, 0.10f), matDark);
            CreateBox(pivot.transform, "BotRail",   new Vector3(midX, 0.40f, 0f), new Vector3(w, 0.12f, 0.10f), matDark);
            CreateBox(pivot.transform, "Handle",    new Vector3(dir * (w - 0.14f), 1.05f, 0f), new Vector3(0.06f, 0.22f, 0.14f), matDark);
            ClearStaticRecursive(pivot);
        }

        private static void BuildBarnGarageDoorLeaf(Transform parent, string pivotName, float hingeX, float signedSpanX, Material matRed, Material matCream)
        {
            var pivot = new GameObject(pivotName);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = new Vector3(hingeX, 0f, 0f);
            pivot.transform.localRotation = Quaternion.identity;

            float dir = Mathf.Sign(signedSpanX);
            float w = Mathf.Abs(signedSpanX);
            float midX = dir * w * 0.5f;

            CreateBox(pivot.transform, "DoorPanel", new Vector3(midX, 0.92f, 0f), new Vector3(w, 1.84f, 0.08f), matRed);
            CreateBox(pivot.transform, "TrimTop",   new Vector3(midX, 1.80f, 0f), new Vector3(w, 0.10f, 0.11f), matCream);
            CreateBox(pivot.transform, "TrimBot",   new Vector3(midX, 0.08f, 0f), new Vector3(w, 0.10f, 0.11f), matCream);
            CreateBox(pivot.transform, "TrimOuter", new Vector3(dir * 0.05f, 0.92f, 0f), new Vector3(0.10f, 1.84f, 0.11f), matCream);
            ClearStaticRecursive(pivot);
        }

        private static void CreateBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
            GameObjectUtility.SetStaticEditorFlags(go, 0);
        }

        private static void ClearStaticRecursive(GameObject root)
        {
            GameObjectUtility.SetStaticEditorFlags(root, 0);
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        }

        private static Material FindMat(string matName, Color fallbackColor)
        {
            string path = $"Assets/_Game/Art/Materials/Stage1/{matName}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            string[] guids = AssetDatabase.FindAssets($"{matName} t:Material");
            if (guids != null && guids.Length > 0)
            {
                m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guids[0]));
                if (m != null) return m;
            }
            Shader s = Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            m = new Material(s);
            m.SetColor("_BaseColor", fallbackColor);
            EnsureFolder("Assets/_Game/Art/Materials/Stage1");
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        public static void ApplyDualHandPaintedMapsInPlace()
        {
            const string v2Path = "Assets/_Game/Art/Textures/Environment/T_Map_MacroAlbedo_V2.png";
            const string streetPath = "Assets/_Game/Art/Textures/Environment/T_SouthStreet_Albedo.png";
            ConfigureEnvTexture(v2Path);
            ConfigureEnvTexture(streetPath);

            var v2Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(v2Path);
            var streetTex = AssetDatabase.LoadAssetAtPath<Texture2D>(streetPath);
            var dynMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Stage1/Mat_S1_DynamicGround.mat");
            if (dynMat != null)
            {
                if (v2Tex != null) dynMat.SetTexture("_BaseMap", v2Tex);
                if (streetTex != null) dynMat.SetTexture("_SouthStreetTex", streetTex);
                dynMat.SetColor("_BaseColor", Color.white);
                dynMat.SetTextureScale("_BaseMap", new Vector2(0.868f, 1.0007f));
                dynMat.SetTextureOffset("_BaseMap", new Vector2(0.0623f, -0.0076f));
                EditorUtility.SetDirty(dynMat);
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var oldCombined = GameObject.Find("00_CombinedStaticBatches");
            if (oldCombined != null) UnityEngine.Object.DestroyImmediate(oldCombined);

            // Extend PlanD_MacroTerrainPlane to Z: -36.6 .. +32.0 so 4:1 SouthStreet (9.0m) fits cleanly below Z=-27.6
            var terrain = GameObject.Find("PlanD_MacroTerrainPlane");
            if (terrain != null)
            {
                terrain.transform.position = new Vector3(0f, 0.02f, -2.3f);
                terrain.transform.localScale = new Vector3(1f, 1f, 68.6f / 64.0f);
                var mr = terrain.GetComponent<MeshRenderer>();
                if (mr != null) mr.receiveShadows = true;
            }

            // Align street traffic, pedestrian lanes & bounds to T_SouthStreet_Albedo (Sidewalk -30.97..-27.6, Asphalt -35.52..-30.97)
            var traffic = GameObject.Find("StreetPreviewTraffic");
            if (traffic != null)
            {
                SetChildPos(traffic.transform, "StreetBike_W", new Vector3(-10.5f, 0.05f, -31.8f));
                SetChildPos(traffic.transform, "BlobShadow_Traffic_bike_W", new Vector3(-10.4f, 0.07f, -31.8f));
                SetChildPos(traffic.transform, "StreetBike_E", new Vector3(4.3f, 0.05f, -31.8f));
                SetChildPos(traffic.transform, "BlobShadow_Traffic_bike_E", new Vector3(4.2f, 0.07f, -31.8f));
                SetChildPos(traffic.transform, "StreetCar_White", new Vector3(-5.0f, 0.04f, -32.4f));
                SetChildPos(traffic.transform, "BlobShadow_Traffic_car_White", new Vector3(-5.0f, 0.06f, -32.4f));
                SetChildPos(traffic.transform, "StreetCar_Mint", new Vector3(7.5f, 0.04f, -34.2f));
                SetChildPos(traffic.transform, "BlobShadow_Traffic_car_Mint", new Vector3(7.5f, 0.06f, -34.2f));
            }
            var lanes = GameObject.Find("07_Street_And_TrafficLanes");
            if (lanes != null)
            {
                SetChildPos(lanes.transform, "SP_Cust_L", new Vector3(-16.5f, 0.04f, -29.0f));
                SetChildPos(lanes.transform, "SP_Cust_R", new Vector3(8.8f, 0.04f, -29.0f));
                SetChildPos(lanes.transform, "Lane_Walk", new Vector3(0f, 0.04f, -29.0f));
                SetChildPos(lanes.transform, "Lane_Bike", new Vector3(0f, 0.04f, -31.8f));
                SetChildPos(lanes.transform, "Lane_Trike", new Vector3(0f, 0.04f, -32.8f));
                SetChildPos(lanes.transform, "Lane_Car", new Vector3(0f, 0.04f, -34.2f));
            }
            var southCurb = GameObject.Find("SouthRoadCurbCollider");
            if (southCurb != null) southCurb.transform.position = new Vector3(0f, 1f, -36.0f);
            var playBounds = GameObject.Find("PlayableAreaBounds");
            if (playBounds != null)
            {
                playBounds.transform.position = new Vector3(0f, 1f, -5.4f);
                var bc = playBounds.GetComponent<BoxCollider>();
                if (bc != null) { bc.center = Vector3.zero; bc.size = new Vector3(35.4f, 2.0f, 60.8f); }
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[CozyMow] ApplyDualHandPaintedMapsInPlace complete!");
        }

        private static void ConfigureEnvTexture(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 2048;
            ti.mipmapEnabled = true;
            ti.mipMapBias = -0.5f;
            ti.isReadable = false;

            var webgl = ti.GetPlatformTextureSettings("WebGL");
            webgl.overridden = true;
            webgl.maxTextureSize = 2048;
            webgl.format = TextureImporterFormat.ASTC_6x6;
            ti.SetPlatformTextureSettings(webgl);

            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 2048;
            android.format = TextureImporterFormat.ASTC_6x6;
            ti.SetPlatformTextureSettings(android);

            ti.SaveAndReimport();
        }

        public static void ApplyMacroAlbedoV2InPlace()
        {
            const string v2Path = "Assets/_Game/Art/Textures/Environment/T_Map_MacroAlbedo_V2.png";
            AssetDatabase.ImportAsset(v2Path, ImportAssetOptions.ForceUpdate);
            var ti = AssetImporter.GetAtPath(v2Path) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.anisoLevel = 4;
                ti.maxTextureSize = 2048;
                ti.mipmapEnabled = true;
                ti.mipMapBias = -0.5f;
                ti.isReadable = false;

                var webgl = ti.GetPlatformTextureSettings("WebGL");
                webgl.overridden = true;
                webgl.maxTextureSize = 2048;
                webgl.format = TextureImporterFormat.ASTC_6x6;
                ti.SetPlatformTextureSettings(webgl);

                var android = ti.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = 2048;
                android.format = TextureImporterFormat.ASTC_6x6;
                ti.SetPlatformTextureSettings(android);

                ti.SaveAndReimport();
            }

            var v2Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(v2Path);
            var dynMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Stage1/Mat_S1_DynamicGround.mat");
            if (dynMat != null && v2Tex != null)
            {
                dynMat.SetTexture("_BaseMap", v2Tex);
                dynMat.SetColor("_BaseColor", Color.white);
                dynMat.SetTextureScale("_BaseMap", new Vector2(0.868f, 0.9777f));
                dynMat.SetTextureOffset("_BaseMap", new Vector2(0.0623f, 0.0156f));
                EditorUtility.SetDirty(dynMat);
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var oldCombined = GameObject.Find("00_CombinedStaticBatches");
            if (oldCombined != null) UnityEngine.Object.DestroyImmediate(oldCombined);

            // Re-enable A09_CobblestonePlaza in NE Processing Plaza
            var plaza = GameObject.Find("A09_CobblestonePlaza");
            if (plaza != null)
            {
                plaza.transform.position = new Vector3(11.4f, 0.025f, 16.5f);
                plaza.transform.localScale = new Vector3(9.2f / 7.6f, 1f, 14.0f / 16.0f);
                var mr = plaza.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = true;
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[CozyMow] ApplyMacroAlbedoV2InPlace complete!");
        }

        public static void CaptureDaytimeVerificationShots()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            string outDir = @"C:\Users\Administrator\.gemini\antigravity\brain\d29f8f9b-c33b-4d2e-a5bb-0c334e2cd667\scratch";
            Directory.CreateDirectory(outDir);

            var camGo = new GameObject("TempVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.70f, 0.87f, 0.98f, 1f);
            cam.fieldOfView = 36f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 200f;

            // 1. Daytime Full Overview (9:16, covering full 36x68m map)
            RenderCamToPng(cam, new Vector3(0.0f, 62f, -58f), Quaternion.Euler(50f, 0f, 0f), 1080, 1920, Path.Combine(outDir, "verify_day_overview.png"));

            // 2. Close-up of Pens & North Stone Gate
            RenderCamToPng(cam, new Vector3(0.5f, 22f, -10f), Quaternion.Euler(50f, 0f, 0f), 1080, 1440, Path.Combine(outDir, "verify_gates_pens.png"));

            UnityEngine.Object.DestroyImmediate(camGo);
            Debug.Log("[CozyMow] CaptureDaytimeVerificationShots complete!");
        }

        private static void RenderCamToPng(Camera cam, Vector3 pos, Quaternion rot, int w, int h, string path)
        {
            cam.transform.position = pos;
            cam.transform.rotation = rot;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        public static void ApplyVisualPolishAndExpandInPlace()
        {
            // 1. Bind all 6 seamless hand-painted textures & rich non-overexposed colors to Mat_S1_DynamicGround
            var dynMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Stage1/Mat_S1_DynamicGround.mat");
            if (dynMat != null)
            {
                dynMat.SetTexture("_GrassTex",    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/Environment/T_Env_GrassBase_512.png"));
                dynMat.SetTexture("_DirtTex",     AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/Environment/T_Env_DirtPath_512.png"));
                dynMat.SetTexture("_StoneTex",    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/Environment/T_Env_Cobblestone_512.png"));
                dynMat.SetTexture("_WoodTex",     AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/Environment/T_Env_ShopWoodFloor_512.png"));
                dynMat.SetTexture("_SidewalkTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/Environment/T_Env_SidewalkBrick_512.png"));
                dynMat.SetTexture("_AsphaltTex",  AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/Environment/T_Env_AsphaltGrain_512.png"));
                dynMat.SetColor("_GrassColorA",   new Color(0.482f, 0.714f, 0.231f, 1f)); // #7BB63B
                dynMat.SetColor("_GrassColorB",   new Color(0.557f, 0.784f, 0.271f, 1f)); // #8EC845
                dynMat.SetColor("_ChickenDirtA",  new Color(0.769f, 0.561f, 0.314f, 1f)); // #C48F50
                dynMat.SetColor("_ChickenDirtB",  new Color(0.690f, 0.475f, 0.243f, 1f)); // #B0793E
                EditorUtility.SetDirty(dynMat);
            }

            // 2. Fix PF_InteractRing to crisp hollow ring (single quad, transparent center)
            var ringMat = EnsureInteractRingMaterial();
            EnsureInteractRingPrefab(ringMat);

            // 3. Open Stage1_Ranch.scene in-place to expand East Meadow & tone down SunLight
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var oldCombined = GameObject.Find("00_CombinedStaticBatches");
            if (oldCombined != null) UnityEngine.Object.DestroyImmediate(oldCombined);

            var fenceRoot = GameObject.Find("MeadowPerimeterFence");
            if (fenceRoot != null)
            {
                ShiftFenceByBounds(fenceRoot.transform.Find("MeadowFenceE"), targetCenterX: 11.6f, targetCenterZ: -10.6f, scaleZFactor: 1.0f);
                RepositionSegmentGroup(fenceRoot.transform.Find("MeadowFenceN_E"), -0.3f, 11.6f, -3.9f);
                RepositionSegmentGroup(fenceRoot.transform.Find("MeadowFenceS_E"), -0.3f, 11.6f, -17.3f);
            }
            var zone = GameObject.Find("GrassFieldZone");
            if (zone != null)
            {
                zone.transform.position = new Vector3(-2.0f, 1f, -10.6f);
                var bc = zone.GetComponent<BoxCollider>();
                if (bc != null) { bc.center = Vector3.zero; bc.size = new Vector3(27.2f, 2.0f, 13.2f); }
            }
            var garage = GameObject.Find("MowerGarage_Meshy");
            if (garage != null) garage.transform.position = new Vector3(14.0f, 1.29f, -8.8f);
            var pm = GameObject.Find("ParkedGarageMower");
            if (pm != null) pm.transform.position = new Vector3(13.0f, 0.04f, -9.5f);
            MoveObj("ParkedMowerHome", new Vector3(13.0f, 0.04f, -9.5f));

            var sunGo = GameObject.Find("SunLight");
            if (sunGo != null)
            {
                var l = sunGo.GetComponent<Light>();
                if (l != null) l.intensity = 1.02f;
            }
            RenderSettings.ambientIntensity = 0.95f;

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[CozyMow] ApplyVisualPolishAndExpandInPlace complete!");
        }

        public static void ApplyBlueprintLayoutInPlace()
        {
            // 1. Ensure PF_InteractRing Material & Prefab
            var ringMat = EnsureInteractRingMaterial();
            var ringPrefab = EnsureInteractRingPrefab(ringMat);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Safety: never keep 00_CombinedStaticBatches in Edit Mode
            var oldCombined = GameObject.Find("00_CombinedStaticBatches");
            if (oldCombined != null) UnityEngine.Object.DestroyImmediate(oldCombined);

            // 2. Ground plane & DynamicGround material
            ApplyGroundAndRoadsUpdate();

            // 3. Meadow Perimeter Fences + GrassFieldZone
            ApplyExpandedMeadowFencesAndZone();

            // 4. Animal Pens (shift right to eastFixedX=2.45, space vertically, all mud)
            ApplyAnimalPensUpdate();

            // 5. Swap Red Barn (south) & NE Processing Plaza (north)
            ApplyBarnAndWorkshopsSwap();

            // 6. Feeder Loading Bay & 6 Street Lamps (B10)
            ApplyLoadingBayAndStreetLamps();

            // 7. Expand Shop Northward, Widen South Street, Dual Queue, Cash Pile
            ApplyShopAndSouthStreetUpdate();

            // 8. Replace all 15 FloorPad_1..15 with PF_InteractRing aligned to doorways
            ApplyInteractRingsAndSyncBindings(ringPrefab);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[CozyMow] ApplyBlueprintLayoutInPlace complete! Scene saved in-place without 00_CombinedStaticBatches.");
        }

        private static Material EnsureInteractRingMaterial()
        {
            Shader s = Shader.Find("CozyMow/URP/InteractRing");
            if (s == null) throw new Exception("Shader CozyMow/URP/InteractRing not found!");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(InteractRingMatPath);
            if (mat == null)
            {
                EnsureFolder(Path.GetDirectoryName(InteractRingMatPath).Replace("\\", "/"));
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, InteractRingMatPath);
            }
            else
            {
                mat.shader = s;
            }
            mat.SetColor("_BaseColor", new Color(0.20f, 0.80f, 0.36f, 0.98f));
            mat.SetColor("_BgColor", new Color(1.0f, 0.98f, 0.88f, 0.92f));
            mat.SetColor("_OutlineColor", new Color(0.29f, 0.19f, 0.11f, 0.72f));
            mat.SetFloat("_FillAmount", 0f);
            mat.SetFloat("_InnerRadius", 0.355f);
            mat.SetFloat("_OuterRadius", 0.455f);
            mat.SetFloat("_PulseSpeed", 2.4f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject EnsureInteractRingPrefab(Material ringMat)
        {
            EnsureFolder(Path.GetDirectoryName(InteractRingPrefabPath).Replace("\\", "/"));
            var temp = new GameObject("PF_InteractRing");

            // Single crisp hollow ground quad (100% transparent center, no URP Decal)
            var outer = GameObject.CreatePrimitive(PrimitiveType.Quad);
            outer.name = "RingQuad_Outer";
            outer.transform.SetParent(temp.transform, false);
            outer.transform.localPosition = new Vector3(0f, 0.025f, 0f);
            outer.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            outer.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
            UnityEngine.Object.DestroyImmediate(outer.GetComponent<Collider>());
            var mr1 = outer.GetComponent<MeshRenderer>();
            mr1.sharedMaterial = ringMat;
            mr1.shadowCastingMode = ShadowCastingMode.Off;
            mr1.receiveShadows = false;

            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, InteractRingPrefabPath);
            UnityEngine.Object.DestroyImmediate(temp);
            return prefab;
        }

        private static void ApplyGroundAndRoadsUpdate()
        {
            var terrain = GameObject.Find("PlanD_MacroTerrainPlane");
            if (terrain != null)
            {
                // Extend slightly southward from Z=-32 to Z=-35 to cover widened street
                terrain.transform.position = new Vector3(0f, 0.02f, -1.5f);
                terrain.transform.localScale = new Vector3(1f, 1f, 67f / 64f);
            }

            // Disable legacy noisy cobblestone mesh (DynamicGround shader now renders crisp large-block flagstones in NE)
            var oldPlaza = GameObject.Find("A09_CobblestonePlaza");
            if (oldPlaza != null)
            {
                var mr = oldPlaza.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
                oldPlaza.transform.position = new Vector3(11.4f, 0.02f, 16.5f);
            }

            var dynMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Stage1/Mat_S1_DynamicGround.mat");
            if (dynMat != null)
            {
                dynMat.SetVector("_ChickenRect", new Vector4(-1.55f, 4.8f, 4.0f, 2.5f));
                dynMat.SetVector("_SheepRect", new Vector4(-1.55f, 12.5f, 4.0f, 2.5f));
                dynMat.SetVector("_CowRect", new Vector4(-1.55f, 20.2f, 4.0f, 2.5f));
                EditorUtility.SetDirty(dynMat);
            }

            // SouthRoadCurbCollider moved south for widened street
            var southCurb = GameObject.Find("SouthRoadCurbCollider");
            if (southCurb != null) southCurb.transform.position = new Vector3(0f, 1f, -34.2f);
        }

        private static void ApplyExpandedMeadowFencesAndZone()
        {
            // Expanded 4 grass plots: X in [-15.4, -2.9] & [-0.7, +10.4], Z in [-17.0, -11.7] & [-9.5, -4.2]
            // Perimeter fences: W=-15.7, E=+10.7, N=-3.9, S=-17.3, double gates at X=-1.8
            var fenceRoot = GameObject.Find("MeadowPerimeterFence");
            if (fenceRoot != null)
            {
                ShiftFenceByBounds(fenceRoot.transform.Find("MeadowFenceW"), targetCenterX: -15.7f, targetCenterZ: -10.6f, scaleZFactor: 1.0f);
                ShiftFenceByBounds(fenceRoot.transform.Find("MeadowFenceE"), targetCenterX: 10.7f, targetCenterZ: -10.6f, scaleZFactor: 1.0f);
                RepositionSegmentGroup(fenceRoot.transform.Find("MeadowFenceN_W"), -15.7f, -3.3f, -3.9f);
                RepositionSegmentGroup(fenceRoot.transform.Find("MeadowFenceN_E"), -0.3f, 10.7f, -3.9f);
                RepositionSegmentGroup(fenceRoot.transform.Find("MeadowFenceS_W"), -15.7f, -3.3f, -17.3f);
                RepositionSegmentGroup(fenceRoot.transform.Find("MeadowFenceS_E"), -0.3f, 10.7f, -17.3f);

                var ng = fenceRoot.transform.Find("MeadowNorthDoubleGate");
                if (ng != null) ng.position = new Vector3(-1.8f, 0f, -3.9f);
                var sg = fenceRoot.transform.Find("MeadowSouthDoubleGate");
                if (sg != null) sg.position = new Vector3(-1.8f, 0f, -17.3f);
            }

            var zone = GameObject.Find("GrassFieldZone");
            if (zone != null)
            {
                zone.transform.position = new Vector3(-2.5f, 1f, -10.6f);
                var bc = zone.GetComponent<BoxCollider>();
                if (bc != null)
                {
                    bc.center = Vector3.zero;
                    bc.size = new Vector3(26.2f, 2.0f, 13.2f);
                }
            }
        }

        private static void ShiftFenceByBounds(Transform t, float targetCenterX, float targetCenterZ, float scaleZFactor)
        {
            if (t == null) return;
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            t.position += new Vector3(targetCenterX - b.center.x, 0f, targetCenterZ - b.center.z);
        }

        private static void RepositionSegmentGroup(Transform t, float minX, float maxX, float targetZ)
        {
            if (t == null) return;
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            float curW = Mathf.Max(0.1f, b.size.x);
            float targetW = Mathf.Max(0.5f, maxX - minX);
            float targetCx = (minX + maxX) * 0.5f;
            float sx = targetW / curW;
            t.localScale = new Vector3(t.localScale.x * sx, t.localScale.y, t.localScale.z);

            // Recompute bounds after scale
            Physics.SyncTransforms();
            b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            t.position += new Vector3(targetCx - b.center.x, 0f, targetZ - b.center.z);
        }

        private static void ApplyAnimalPensUpdate()
        {
            const float newEastX = 2.45f;
            const float oldEastX = -0.45f;
            float dx = newEastX - oldEastX; // +2.90m

            UpdateSinglePen("Pipeline_Cow", "Cow", dx, 20.2f - 19.2f, newEastX, 20.2f);
            UpdateSinglePen("Pipeline_Sheep", "Sheep", dx, 12.5f - 12.2f, newEastX, 12.5f);
            UpdateSinglePen("Pipeline_Chicken", "Chicken", dx, 4.8f - 5.1f, newEastX, 4.8f);

            // Preview animals
            var prevRoot = GameObject.Find("PreviewPenAnimals");
            if (prevRoot != null)
            {
                for (int i = 0; i < prevRoot.transform.childCount; i++)
                {
                    var c = prevRoot.transform.GetChild(i);
                    if (c.name.StartsWith("PreviewCow")) c.position += new Vector3(dx, 0f, 1.0f);
                    else if (c.name.StartsWith("PreviewSheep")) c.position += new Vector3(dx, 0f, 0.3f);
                    else if (c.name.StartsWith("PreviewChicken")) c.position += new Vector3(dx, 0f, -0.3f);
                }
            }

            // Logic anchors in 14_Logic_Anchors_And_Bounds/03_Pens
            var pensLogic = GameObject.Find("03_Pens");
            if (pensLogic != null)
            {
                SetChildPos(pensLogic.transform, "SP_Cow", new Vector3(-1.55f, 0.04f, 20.2f));
                SetChildPos(pensLogic.transform, "Trough_Cow", new Vector3(1.80f, 0.04f, 20.2f));
                SetSafeBounds(pensLogic.transform, "SafeBounds_Cow", new Vector3(-1.55f, 0.5f, 20.2f), new Vector3(6.8f, 1.0f, 3.8f));

                SetChildPos(pensLogic.transform, "SP_Sheep", new Vector3(-1.55f, 0.04f, 12.5f));
                SetChildPos(pensLogic.transform, "Trough_Sheep", new Vector3(1.80f, 0.04f, 12.5f));
                SetSafeBounds(pensLogic.transform, "SafeBounds_Sheep", new Vector3(-1.55f, 0.5f, 12.5f), new Vector3(6.8f, 1.0f, 3.8f));

                SetChildPos(pensLogic.transform, "SP_Chicken", new Vector3(-1.55f, 0.04f, 4.8f));
                SetChildPos(pensLogic.transform, "Trough_Chicken", new Vector3(1.80f, 0.04f, 4.8f));
                SetSafeBounds(pensLogic.transform, "SafeBounds_Chicken", new Vector3(-1.55f, 0.5f, 4.8f), new Vector3(6.8f, 1.0f, 3.8f));
            }
        }

        private static void UpdateSinglePen(string pipelineName, string key, float dx, float dz, float newEastX, float newCenterZ)
        {
            var go = GameObject.Find(pipelineName);
            if (go == null) return;

            var rig = go.GetComponent<AnimalPenExpansionRig>();
            if (rig != null)
            {
                rig.eastFixedX = newEastX;
                rig.centerZ = newCenterZ;
                EditorUtility.SetDirty(rig);
            }

            for (int i = 0; i < go.transform.childCount; i++)
            {
                var c = go.transform.GetChild(i);
                // Do NOT move Processor_* or PF_OutputPallet_* here; they move to NE Processing Plaza
                if (c.name.StartsWith("Processor_") || c.name.StartsWith("PF_OutputPallet_")) continue;
                c.position += new Vector3(dx, 0f, dz);
            }
        }

        private static void SetSafeBounds(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var t = parent.Find(name);
            if (t == null) return;
            t.position = pos;
            var bc = t.GetComponent<BoxCollider>();
            if (bc != null)
            {
                bc.center = Vector3.zero;
                bc.size = size;
            }
        }

        private static void ApplyBarnAndWorkshopsSwap()
        {
            // NE Processing Plaza (above Red Barn, below north stone wall & windmill)
            MoveObj("Processor_Chicken", new Vector3(13.6f, 0.03f, 20.8f));
            MoveObj("Workshop_Bakery", new Vector3(13.6f, 0.04f, 20.8f));
            MoveObj("PF_OutputPallet_Chicken", new Vector3(9.2f, 0.03f, 20.8f));
            MoveObj("O01_BakeryPallet", new Vector3(9.2f, 0.04f, 20.8f));

            MoveObj("Processor_Sheep", new Vector3(13.6f, 0.03f, 16.2f));
            MoveObj("Workshop_Loom", new Vector3(13.6f, 0.04f, 16.2f));
            MoveObj("PF_OutputPallet_Sheep", new Vector3(9.2f, 0.03f, 16.2f));
            MoveObj("O02_LoomPallet", new Vector3(9.2f, 0.04f, 16.2f));

            MoveObj("Processor_Cow", new Vector3(13.6f, 0.03f, 11.6f));
            MoveObj("Workshop_Cheese", new Vector3(13.6f, 0.04f, 11.6f));
            MoveObj("PF_OutputPallet_Cow", new Vector3(9.2f, 0.03f, 11.6f));
            MoveObj("O03_CheesePallet", new Vector3(9.2f, 0.04f, 11.6f));

            // Red Barn Warehouse moved south below processing plaza
            var barnRoot = GameObject.Find("05_Barn_And_MeadowGarage");
            if (barnRoot != null)
            {
                var barn = barnRoot.transform.Find("BigBarn_Warehouse");
                if (barn != null) barn.position = new Vector3(11.8f, 2.08f, 3.6f);
                var bs = barnRoot.transform.Find("BlobShadow");
                if (bs != null) bs.position = new Vector3(11.8f, 0.02f, 3.6f);
                var garage = barnRoot.transform.Find("MowerGarage_Meshy");
                if (garage != null) garage.position = new Vector3(13.2f, 1.29f, -8.8f);
                var pm = barnRoot.transform.Find("ParkedGarageMower");
                if (pm != null) pm.position = new Vector3(12.2f, 0.04f, -9.5f);
            }
            MoveObj("ParkedMowerHome", new Vector3(12.2f, 0.04f, -9.5f));

            // Truck L-Route aligned to narrowed main road X=4.6 & new pen centerZ
            var route = GameObject.Find("08_Truck_L_Route");
            if (route != null)
            {
                SetChildPos(route.transform, "WP_0_Park", new Vector3(-13.0f, 0.25f, -1.0f));
                SetChildPos(route.transform, "WP_1_Load", new Vector3(-7.6f, 0.25f, -1.0f));
                SetChildPos(route.transform, "WP_2_Corner", new Vector3(4.6f, 0.25f, -1.0f));
                SetChildPos(route.transform, "WP_3_ChickenTrough", new Vector3(4.6f, 0.25f, 4.8f));
                SetChildPos(route.transform, "WP_4_SheepTrough", new Vector3(4.6f, 0.25f, 12.5f));
                SetChildPos(route.transform, "WP_5_CowTrough", new Vector3(4.6f, 0.25f, 20.2f));
            }
        }

        private static void ApplyLoadingBayAndStreetLamps()
        {
            var bay = GameObject.Find("PF_GrassLoadingBay");
            if (bay != null)
            {
                bay.transform.position = new Vector3(-7.6f, 0.03f, -2.35f);
                bay.transform.localScale = new Vector3(0.72f, 0.72f, 0.72f);
                // Remove fixed fake hay bales (Kimi spawns real dynamic hay stacks here)
                for (int i = bay.transform.childCount - 1; i >= 0; i--)
                {
                    var c = bay.transform.GetChild(i);
                    if (c.name.StartsWith("GrassBale_"))
                        UnityEngine.Object.DestroyImmediate(c.gameObject);
                }
            }

            // Place all 6 B10 street lamps cleanly along road/plaza edges & south sidewalk
            MoveObj("StreetLamp_ShopL", new Vector3(-8.0f, 0.04f, -27.8f));
            MoveObj("StreetLamp_ShopR", new Vector3(1.2f, 0.04f, -27.8f));
            MoveObj("StreetLamp_MeadowNW", new Vector3(-3.15f, 0.03f, -3.55f));
            MoveObj("StreetLamp_MeadowSE", new Vector3(6.15f, 0.03f, -1.20f));
            MoveObj("StreetLamp_NorthPens", new Vector3(2.85f, 0.03f, 12.50f));
            MoveObj("StreetLamp_NorthPlaza", new Vector3(6.35f, 0.03f, 16.20f));
        }

        private static void ApplyShopAndSouthStreetUpdate()
        {
            var shop = GameObject.Find("06_Direct_Retail_Shop");
            if (shop != null)
            {
                var floor = shop.transform.Find("ShopFloor");
                if (floor != null)
                {
                    floor.position = new Vector3(-3.6f, 0.03f, -23.4f);
                    floor.localScale = new Vector3(23.0f, 0.04f, 8.4f);
                }

                // Shift north wall, backdoor & awnings northward by +1.4m (from -20.6 to -19.2)
                for (int i = 0; i < shop.transform.childCount; i++)
                {
                    var c = shop.transform.GetChild(i);
                    if (c.name.StartsWith("ShopAwning") || c.name.StartsWith("ShopBackDoor") || c.name.StartsWith("ShopNorthWall"))
                    {
                        c.position += new Vector3(0f, 0f, 1.4f);
                    }
                    else if (c.name == "ShopWestWall" || c.name == "ShopEastWall")
                    {
                        c.position = new Vector3(c.position.x, c.position.y, -23.4f);
                        c.localScale = new Vector3(c.localScale.x, c.localScale.y, 8.4f);
                    }
                    else if (c.name == "ShopSouthLipL" || c.name == "ShopSouthLipR")
                    {
                        c.position = new Vector3(c.position.x, c.position.y, -27.55f);
                    }
                    else if (c.name == "GlowSpot_Night")
                    {
                        c.position = new Vector3(c.position.x, c.position.y, -23.4f);
                    }
                }

                // North wall crates
                var decor = shop.transform.Find("SupermarketPerimeterDecor");
                if (decor != null)
                {
                    for (int i = 0; i < decor.childCount; i++)
                    {
                        var c = decor.GetChild(i);
                        if (c.name.StartsWith("NorthWallCrate_"))
                            c.position = new Vector3(c.position.x, c.position.y, -19.95f);
                        else if (c.name == "CashierBonusCashPile")
                            c.position = new Vector3(6.35f, 0.04f, -21.40f);
                    }
                }

                // Spread 6 shelves in expanded shop
                for (int s = 1; s <= 6; s++)
                {
                    float dz = s <= 3 ? 1.4f : 0.8f; // Row 1: -23.4 -> -22.0; Row 2: -25.8 -> -25.0
                    var sh = shop.transform.Find($"ShopShelf_{s}");
                    if (sh != null) sh.position += new Vector3(0f, 0f, dz);
                    var ov = shop.transform.Find($"ShelfLockOverlay_{s}");
                    if (ov != null) ov.position += new Vector3(0f, 0f, dz);
                }

                // Cashier Counter & Dual-Column Queue
                var cashier = shop.transform.Find("CashierCounter");
                if (cashier != null) cashier.position = new Vector3(4.4f, 0.04f, -21.2f);

                var q1 = shop.transform.Find("CashierRedRopeQueue");
                if (q1 != null)
                {
                    q1.position = new Vector3(3.6f, 0.04f, -24.4f);
                    var oldQ2 = shop.transform.Find("CashierRedRopeQueue_Row2");
                    if (oldQ2 != null) UnityEngine.Object.DestroyImmediate(oldQ2.gameObject);
                    var q2 = UnityEngine.Object.Instantiate(q1.gameObject, shop.transform);
                    q2.name = "CashierRedRopeQueue_Row2";
                    q2.transform.position = new Vector3(5.2f, 0.04f, -24.4f);
                    q2.SetActive(false); // Hidden by default; enabled by Kimi on cashier queue upgrade
                }
            }

            // Shop logic anchors & queue slots
            var shopAnchors = GameObject.Find("06_Shop_Shelves_And_Queue");
            if (shopAnchors != null)
            {
                for (int s = 1; s <= 3; s++) SetChildPos(shopAnchors.transform, $"S0{s}_Shelf", new Vector3(-11.4f + (s - 1) * 5.0f, 0.04f, -22.0f));
                for (int s = 4; s <= 6; s++) SetChildPos(shopAnchors.transform, $"S0{s}_Shelf", new Vector3(-11.4f + (s - 4) * 5.0f, 0.04f, -25.0f));
                SetChildPos(shopAnchors.transform, "ShopSouthDoorExit", new Vector3(-3.6f, 0.04f, -28.55f));
                SetChildPos(shopAnchors.transform, "WP_Queue_0", new Vector3(3.6f, 0.04f, -22.80f));
                SetChildPos(shopAnchors.transform, "WP_Queue_1", new Vector3(3.6f, 0.04f, -23.85f));
                SetChildPos(shopAnchors.transform, "WP_Queue_2", new Vector3(3.6f, 0.04f, -24.90f));
                SetChildPos(shopAnchors.transform, "WP_Queue_3", new Vector3(3.6f, 0.04f, -25.95f));
            }

            var shopZone = GameObject.Find("ShopInteriorZone");
            if (shopZone != null)
            {
                shopZone.transform.position = new Vector3(-3.6f, 1.0f, -23.4f);
                var bc = shopZone.GetComponent<BoxCollider>();
                if (bc != null) { bc.center = Vector3.zero; bc.size = new Vector3(22.6f, 2.0f, 8.0f); }
            }

            // Widen South Sidewalk (Z: -29.5 .. -27.6) & Two-Way Asphalt Road (Z: -34.2 .. -29.5)
            var street = GameObject.Find("08_Front_Street_Traffic");
            if (street != null)
            {
                for (int i = 0; i < street.transform.childCount; i++)
                {
                    var c = street.transform.GetChild(i);
                    if (c.name.StartsWith("ShopPlanter_") || c.name.StartsWith("ShopBench_"))
                        c.position = new Vector3(c.position.x, c.position.y, -27.95f);
                }
                var traffic = street.transform.Find("StreetPreviewTraffic");
                if (traffic != null)
                {
                    SetChildPos(traffic, "StreetBike_W", new Vector3(-10.5f, 0.05f, -30.1f));
                    SetChildPos(traffic, "BlobShadow_Traffic_bike_W", new Vector3(-10.4f, 0.07f, -30.1f));
                    SetChildPos(traffic, "StreetBike_E", new Vector3(4.3f, 0.05f, -30.1f));
                    SetChildPos(traffic, "BlobShadow_Traffic_bike_E", new Vector3(4.2f, 0.07f, -30.1f));
                    SetChildPos(traffic, "StreetCar_White", new Vector3(-5.0f, 0.04f, -31.8f));
                    SetChildPos(traffic, "BlobShadow_Traffic_car_White", new Vector3(-5.0f, 0.06f, -31.8f));
                    SetChildPos(traffic, "StreetCar_Mint", new Vector3(7.5f, 0.04f, -33.0f));
                    SetChildPos(traffic, "BlobShadow_Traffic_car_Mint", new Vector3(7.5f, 0.06f, -33.0f));
                }
            }

            var lanes = GameObject.Find("07_Street_And_TrafficLanes");
            if (lanes != null)
            {
                SetChildPos(lanes.transform, "SP_Cust_L", new Vector3(-16.5f, 0.04f, -28.55f));
                SetChildPos(lanes.transform, "SP_Cust_R", new Vector3(8.8f, 0.04f, -28.55f));
                SetChildPos(lanes.transform, "Lane_Walk", new Vector3(0f, 0.04f, -28.55f));
                SetChildPos(lanes.transform, "Lane_Bike", new Vector3(0f, 0.04f, -30.10f));
                SetChildPos(lanes.transform, "Lane_Trike", new Vector3(0f, 0.04f, -31.20f));
                SetChildPos(lanes.transform, "Lane_Car", new Vector3(0f, 0.04f, -32.80f));
            }

            var playBounds = GameObject.Find("PlayableAreaBounds");
            if (playBounds != null)
            {
                playBounds.transform.position = new Vector3(0f, 1.0f, -4.5f);
                var bc = playBounds.GetComponent<BoxCollider>();
                if (bc != null) { bc.center = Vector3.zero; bc.size = new Vector3(35.4f, 2.0f, 59.0f); }
            }

            var truck = GameObject.Find("Wholesale_Truck");
            if (truck != null) truck.transform.position = new Vector3(13.3f, 1.36f, -26.2f);
        }

        private static void ApplyInteractRingsAndSyncBindings(GameObject ringPrefab)
        {
            // Exact 15 pad world positions aligned to doorways & anchors
            var padTargets = new (string logicName, string visualName, Vector3 pos, float scale)[]
            {
                ("P01_CowSouthGate",      "FloorPad_1",  new Vector3(-1.55f, 0.03f, 16.95f), 1.00f),
                ("P02_SheepSouthGate",    "FloorPad_2",  new Vector3(-1.55f, 0.03f,  9.25f), 1.00f),
                ("P03_ChickenSouthGate",  "FloorPad_3",  new Vector3(-1.55f, 0.03f,  1.55f), 1.00f),
                ("P04_CowTrough",         "FloorPad_4",  new Vector3( 3.25f, 0.03f, 20.20f), 1.00f),
                ("P05_SheepTrough",       "FloorPad_5",  new Vector3( 3.25f, 0.03f, 12.50f), 1.00f),
                ("P06_ChickenTrough",     "FloorPad_6",  new Vector3( 3.25f, 0.03f,  4.80f), 1.00f),
                ("P07_PickupGrassBay",    "FloorPad_7",  new Vector3(-6.80f, 0.03f, -2.35f), 0.90f),
                ("P08_MeadowCenter",      "FloorPad_8",  new Vector3(-1.80f, 0.03f,-10.60f), 1.00f),
                ("P09_TractorGarage",     "FloorPad_9",  new Vector3(11.20f, 0.03f, -9.80f), 1.00f),
                ("P10_RedBarnHR",         "FloorPad_10", new Vector3( 8.20f, 0.03f,  2.60f), 1.00f),
                ("P11_BakeryPad",         "FloorPad_11", new Vector3( 7.80f, 0.03f, 20.80f), 1.00f),
                ("P12_LoomPad",           "FloorPad_12", new Vector3( 7.80f, 0.03f, 16.20f), 1.00f),
                ("P13_CheesePad",         "FloorPad_13", new Vector3( 7.80f, 0.03f, 11.60f), 1.00f),
                ("P14_CashierPad",        "FloorPad_14", new Vector3( 6.35f, 0.03f,-20.15f), 0.78f),
                ("P15_WholesaleTruckPad", "FloorPad_15", new Vector3(13.30f, 0.03f,-29.80f), 1.00f),
            };

            var padsLogicRoot = GameObject.Find("04_InteractionPads_P01_P15");
            var padsVisualRoot = GameObject.Find("06b_Beveled_Floor_Pads_PlanD");
            var labelsRoot = GameObject.Find("06c_WorldPadLabelsCanvas");

            for (int i = 0; i < padTargets.Length; i++)
            {
                var (logicName, visualName, pos, scale) = padTargets[i];
                if (padsLogicRoot != null)
                {
                    var lp = padsLogicRoot.transform.Find(logicName);
                    if (lp != null) lp.position = new Vector3(pos.x, 0.08f, pos.z);
                }

                if (padsVisualRoot != null)
                {
                    var oldPad = padsVisualRoot.transform.Find(visualName);
                    if (oldPad != null) UnityEngine.Object.DestroyImmediate(oldPad.gameObject);
                    var ring = (GameObject)PrefabUtility.InstantiatePrefab(ringPrefab, padsVisualRoot.transform);
                    ring.name = visualName;
                    ring.transform.position = pos;
                    ring.transform.localScale = new Vector3(scale, 1f, scale);
                }

                if (labelsRoot != null)
                {
                    var lbl = labelsRoot.transform.Find($"PadLabel_{visualName}");
                    if (lbl != null) lbl.position = new Vector3(pos.x, 0.12f, pos.z - 0.25f);
                }
            }
        }

        private static void MoveObj(string name, Vector3 pos)
        {
            var go = GameObject.Find(name);
            if (go != null) go.transform.position = pos;
        }

        private static void SetChildPos(Transform parent, string name, Vector3 pos)
        {
            var c = parent.Find(name);
            if (c != null) c.position = pos;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string[] parts = folder.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
#endif
