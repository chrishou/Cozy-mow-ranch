#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyMowRanch.Editor
{
    public static class WhiteboxSceneBuilder
    {
        private const string ArtRoot = "Assets/_Game/WhiteboxMaterials";
        private const string SettingsRoot = "Assets/_Game/Settings";
        private const string UrpAssetPath = "Assets/_Game/Settings/CozyMow_URP_Mobile.asset";
        private const string ConfigPath = "Assets/_Game/Stage1_GameConfig.asset";

        // ⚠️ AGENTS.md 铁律：此函数 NewScene 重建白盒场景，会洗掉手动调好的场景。仅限命令行批处理使用，严禁挂菜单/编辑器内调用。
        public static void BuildStage1Whitebox()
        {
            if (!Directory.Exists(ArtRoot))
            {
                Directory.CreateDirectory(ArtRoot);
                AssetDatabase.Refresh();
            }

            EnsureUrpPipelineConfigured();

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. GameConfig ScriptableObject (ensure high-contrast grass palette)
            GameConfigSO config = AssetDatabase.LoadAssetAtPath<GameConfigSO>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<GameConfigSO>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            config.meadowBaseColor = new Color(0.14f, 0.44f, 0.14f, 1f);
            config.meadowTipColor = new Color(0.36f, 0.78f, 0.20f, 1f);
            config.lavenderBaseColor = new Color(0.28f, 0.24f, 0.44f, 1f);
            config.lavenderTipColor = new Color(0.72f, 0.42f, 0.96f, 1f);
            EditorUtility.SetDirty(config);

            // 2. Materials (CozyToonURP + GrassInstancedURP)
            // Lighter pastel mowed-lawn ground so uncut dark-emerald grass contrasts sharply
            Material groundMat = CreateOrLoadToonMaterial("Mat_Ground", new Color(0.74f, 0.86f, 0.56f));
            Material ranchDirtMat = CreateOrLoadToonMaterial("Mat_RanchDirt", new Color(0.89f, 0.79f, 0.60f));
            Material lavenderSoilMat = CreateOrLoadToonMaterial("Mat_LavenderSoil", new Color(0.70f, 0.62f, 0.78f));
            Material tractorMat = CreateOrLoadToonMaterial("Mat_TractorRed", new Color(0.90f, 0.25f, 0.22f));
            Material tractorCabMat = CreateOrLoadToonMaterial("Mat_TractorCab", new Color(0.96f, 0.94f, 0.86f));
            Material wheelMat = CreateOrLoadToonMaterial("Mat_WheelDark", new Color(0.22f, 0.23f, 0.26f));
            Material bladeMat = CreateOrLoadToonMaterial("Mat_BladeSilver", new Color(0.85f, 0.88f, 0.92f));
            Material hayBaleMat = CreateOrLoadToonMaterial("Mat_HayBale", new Color(0.82f, 0.76f, 0.26f));
            Material freshHayMat = CreateOrLoadToonMaterial("Mat_FreshHay", new Color(0.52f, 0.82f, 0.24f));
            Material barnMat = CreateOrLoadToonMaterial("Mat_BarnRed", new Color(0.78f, 0.24f, 0.20f));
            Material roofMat = CreateOrLoadToonMaterial("Mat_BarnRoof", new Color(0.42f, 0.22f, 0.16f));
            Material penMat = CreateOrLoadToonMaterial("Mat_WoodPen", new Color(0.66f, 0.46f, 0.26f));
            Material feedZoneMat = CreateOrLoadToonMaterial("Mat_FeedZone", new Color(0.96f, 0.80f, 0.24f));
            Material feedRingMat = CreateOrLoadToonMaterial("Mat_FeedRing", new Color(1.0f, 0.95f, 0.70f));
            Material upgradePadMat = CreateOrLoadToonMaterial("Mat_UpgradePad", new Color(0.26f, 0.76f, 0.95f));
            Material upgradeRingMat = CreateOrLoadToonMaterial("Mat_UpgradeRing", new Color(0.78f, 0.95f, 1.0f));
            Material guideArrowMat = CreateOrLoadToonMaterial("Mat_GuideArrow", new Color(1.0f, 0.68f, 0.12f));
            Material sheepMat = CreateOrLoadToonMaterial("Mat_AnimalSheep", new Color(0.97f, 0.96f, 0.92f));
            Material cowMat = CreateOrLoadToonMaterial("Mat_AnimalCow", new Color(0.92f, 0.88f, 0.82f));
            Material chickenMat = CreateOrLoadToonMaterial("Mat_AnimalChicken", new Color(0.98f, 0.86f, 0.34f));
            Material grassMat = CreateOrLoadGrassMaterial("Mat_GrassInstanced");
            Material particleMat = CreateOrLoadParticleMaterial("Mat_GrassParticle");

            AssetDatabase.SaveAssets();

            // 3. Warm Morning Sun Light
            var lightGo = new GameObject("SunLight");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1.0f, 0.96f, 0.86f);
            dirLight.intensity = 1.2f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            // 4. Ground Zones & Markings (Mowed Meadow + Ranch Dirt Yard + Lavender Patch Pad)
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "MeadowGround";
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(40f, 1f, 26f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;

            var ranchYard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ranchYard.name = "RanchYardGround";
            ranchYard.transform.position = new Vector3(14.5f, 0.01f, 0f);
            ranchYard.transform.localScale = new Vector3(10.4f, 0.02f, 25f);
            ranchYard.GetComponent<MeshRenderer>().sharedMaterial = ranchDirtMat;
            UnityEngine.Object.DestroyImmediate(ranchYard.GetComponent<Collider>());

            var lavenderPad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lavenderPad.name = "Zone_LavenderSoil";
            lavenderPad.transform.position = new Vector3(5.5f, 0.015f, -6.3f);
            lavenderPad.transform.localScale = new Vector3(6.8f, 0.02f, 6.2f);
            lavenderPad.GetComponent<MeshRenderer>().sharedMaterial = lavenderSoilMat;
            UnityEngine.Object.DestroyImmediate(lavenderPad.GetComponent<Collider>());
            CreateWorldLabel("Label_Lavender", "薰衣草区 (HP 3)", new Vector3(5.5f, 1.35f, -9.7f), new Color(0.95f, 0.84f, 1.0f), 0.14f);

            // Wooden boundary posts separating Meadow (left) and Ranch Yard (right), with a clear middle gateway
            var borderRoot = new GameObject("MeadowBorderPosts");
            float[] postZ = { -10.5f, -8.2f, -5.9f, 7.2f, 9.5f };
            for (int i = 0; i < postZ.Length; i++)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = $"BorderPost_{i}";
                post.transform.SetParent(borderRoot.transform, false);
                post.transform.position = new Vector3(9.35f, 0.35f, postZ[i]);
                post.transform.localScale = new Vector3(0.24f, 0.7f, 0.24f);
                post.GetComponent<MeshRenderer>().sharedMaterial = penMat;
                UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());
            }

            // 5. Instanced Grass Field (~2,400 tufts)
            var fieldGo = new GameObject("GrassField");
            var grid = fieldGo.AddComponent<GrassFieldGrid>();
            grid.SetConfig(config, new Vector3(-16.5f, 0f, -11f));
            var renderer = fieldGo.AddComponent<GrassInstancedRenderer>();
            renderer.SetMaterial(grassMat);

            // 6. Compact Cute Red Tractor Mower + Rear Cargo Bale Stack + Guide Arrow
            var mowerGo = new GameObject("MowerTractor");
            mowerGo.transform.position = new Vector3(7.2f, 0f, 1.2f);

            var chassisRoot = new GameObject("Chassis");
            chassisRoot.transform.SetParent(mowerGo.transform, false);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(chassisRoot.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.34f, 0.05f);
            body.transform.localScale = new Vector3(0.76f, 0.42f, 1.08f);
            body.GetComponent<MeshRenderer>().sharedMaterial = tractorMat;

            var cab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cab.name = "Cab";
            cab.transform.SetParent(chassisRoot.transform, false);
            cab.transform.localPosition = new Vector3(0f, 0.68f, -0.12f);
            cab.transform.localScale = new Vector3(0.56f, 0.34f, 0.48f);
            cab.GetComponent<MeshRenderer>().sharedMaterial = tractorCabMat;
            UnityEngine.Object.DestroyImmediate(cab.GetComponent<Collider>());

            Vector3[] wheelOffsets =
            {
                new Vector3(-0.42f, 0.20f, -0.32f),
                new Vector3( 0.42f, 0.20f, -0.32f),
                new Vector3(-0.38f, 0.16f,  0.34f),
                new Vector3( 0.38f, 0.16f,  0.34f)
            };
            for (int w = 0; w < wheelOffsets.Length; w++)
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = $"Wheel_{w}";
                wheel.transform.SetParent(chassisRoot.transform, false);
                wheel.transform.localPosition = wheelOffsets[w];
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                float r = w < 2 ? 0.38f : 0.28f;
                wheel.transform.localScale = new Vector3(r, 0.10f, r);
                wheel.GetComponent<MeshRenderer>().sharedMaterial = wheelMat;
                UnityEngine.Object.DestroyImmediate(wheel.GetComponent<Collider>());
            }

            var bladeGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bladeGo.name = "BladeVisual";
            bladeGo.transform.SetParent(mowerGo.transform, false);
            bladeGo.transform.localPosition = new Vector3(0f, 0.09f, 0.66f);
            bladeGo.transform.localScale = new Vector3(1.32f, 0.06f, 1.32f);
            bladeGo.GetComponent<MeshRenderer>().sharedMaterial = bladeMat;
            UnityEngine.Object.DestroyImmediate(bladeGo.GetComponent<Collider>());

            // Rear grass-bale cargo stack (8 pre-allocated bales, 0 GC at runtime)
            var cargoStackRoot = new GameObject("CargoStackVisual");
            cargoStackRoot.transform.SetParent(mowerGo.transform, false);
            Transform[] cargoBales = new Transform[8];
            for (int i = 0; i < cargoBales.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                var bale = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bale.name = $"CargoBale_{i}";
                bale.transform.SetParent(cargoStackRoot.transform, false);
                bale.transform.localPosition = new Vector3(col == 0 ? -0.17f : 0.17f, 0.50f + row * 0.20f, -0.62f);
                bale.transform.localScale = new Vector3(0.30f, 0.18f, 0.38f);
                bale.GetComponent<MeshRenderer>().sharedMaterial = freshHayMat;
                UnityEngine.Object.DestroyImmediate(bale.GetComponent<Collider>());
                bale.SetActive(false);
                cargoBales[i] = bale.transform;
            }

            // Floating directional guide arrow when cargo is nearly full / full
            var arrowRoot = new GameObject("GuideArrow");
            arrowRoot.transform.SetParent(mowerGo.transform, false);
            arrowRoot.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            var arrowShaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arrowShaft.name = "ArrowShaft";
            arrowShaft.transform.SetParent(arrowRoot.transform, false);
            arrowShaft.transform.localPosition = new Vector3(0f, 0f, 0.15f);
            arrowShaft.transform.localScale = new Vector3(0.16f, 0.10f, 0.55f);
            arrowShaft.GetComponent<MeshRenderer>().sharedMaterial = guideArrowMat;
            UnityEngine.Object.DestroyImmediate(arrowShaft.GetComponent<Collider>());
            var arrowHead = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arrowHead.name = "ArrowTip";
            arrowHead.transform.SetParent(arrowRoot.transform, false);
            arrowHead.transform.localPosition = new Vector3(0f, 0f, 0.52f);
            arrowHead.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            arrowHead.transform.localScale = new Vector3(0.30f, 0.10f, 0.30f);
            arrowHead.GetComponent<MeshRenderer>().sharedMaterial = guideArrowMat;
            UnityEngine.Object.DestroyImmediate(arrowHead.GetComponent<Collider>());
            arrowRoot.SetActive(false);

            // Vibrant grass clipping particle burst
            var fxGo = new GameObject("GrassClippingFX");
            fxGo.transform.SetParent(mowerGo.transform, false);
            fxGo.transform.localPosition = new Vector3(0f, 0.22f, 0.62f);
            var ps = fxGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.startLifetime = 0.50f;
            main.startSpeed = 5.2f;
            main.startSize = 0.25f;
            main.startColor = new Color(0.36f, 0.84f, 0.20f);
            main.gravityModifier = 1.5f;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 40f;
            shape.radius = 0.55f;
            var psRenderer = fxGo.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null && particleMat != null)
            {
                psRenderer.sharedMaterial = particleMat;
            }

            // 7. Barn, 3 Animal Pens (with whitebox animals), Feed Zone + Hay Pile & Upgrade Pad
            var barn = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barn.name = "RedBarn_Whitebox";
            barn.transform.position = new Vector3(14.8f, 1.5f, 8.8f);
            barn.transform.localScale = new Vector3(4.2f, 3.0f, 3.6f);
            barn.GetComponent<MeshRenderer>().sharedMaterial = barnMat;
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "BarnRoof";
            roof.transform.SetParent(barn.transform, false);
            roof.transform.localPosition = new Vector3(0f, 0.58f, 0f);
            roof.transform.localScale = new Vector3(1.12f, 0.22f, 1.12f);
            roof.GetComponent<MeshRenderer>().sharedMaterial = roofMat;
            UnityEngine.Object.DestroyImmediate(roof.GetComponent<Collider>());
            CreateWorldLabel("Label_Barn", "红谷仓", new Vector3(14.8f, 3.8f, 8.8f), Color.white, 0.16f);

            string[] penNames = { "Pen_Sheep", "Pen_Cow", "Pen_Chicken" };
            string[] penLabels = { "绵羊围栏", "奶牛围栏", "小鸡围栏" };
            Material[] animalMats = { sheepMat, cowMat, chickenMat };
            Vector3[] animalScales =
            {
                new Vector3(0.65f, 0.52f, 0.85f),
                new Vector3(0.82f, 0.70f, 1.15f),
                new Vector3(0.36f, 0.34f, 0.42f)
            };
            for (int i = 0; i < 3; i++)
            {
                Vector3 penCenter = new Vector3(15.6f, 0f, 2.4f - i * 4.4f);
                CreateFencePen(penNames[i], penCenter, 3.6f, 3.2f, penMat);
                CreateWorldLabel($"Label_{penNames[i]}", penLabels[i], penCenter + new Vector3(0f, 1.55f, 0f), Color.white, 0.13f);

                // 2 cute whitebox animals inside each pen
                for (int a = 0; a < 2; a++)
                {
                    var animal = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    animal.name = $"{penNames[i]}_Animal_{a}";
                    animal.transform.position = penCenter + new Vector3(a == 0 ? -0.65f : 0.65f, animalScales[i].y * 0.5f, a == 0 ? 0.45f : -0.45f);
                    animal.transform.rotation = Quaternion.Euler(0f, a == 0 ? 25f : -40f, 0f);
                    animal.transform.localScale = animalScales[i];
                    animal.GetComponent<MeshRenderer>().sharedMaterial = animalMats[i];
                    UnityEngine.Object.DestroyImmediate(animal.GetComponent<Collider>());
                }
            }

            // Feed Zone (Golden Pad + Outer Ring + Growing Hay Bale Pile + 3D Label)
            Vector3 feedPos = new Vector3(11.0f, 0.04f, -1.6f);
            var feedRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            feedRing.name = "Ring_FeedAnimals";
            feedRing.transform.position = new Vector3(feedPos.x, 0.025f, feedPos.z);
            feedRing.transform.localScale = new Vector3(4.15f, 0.02f, 4.15f);
            feedRing.GetComponent<MeshRenderer>().sharedMaterial = feedRingMat;
            UnityEngine.Object.DestroyImmediate(feedRing.GetComponent<Collider>());

            var feedPad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            feedPad.name = "Zone_FeedAnimals";
            feedPad.transform.position = feedPos;
            feedPad.transform.localScale = new Vector3(3.6f, 0.05f, 3.6f);
            feedPad.GetComponent<MeshRenderer>().sharedMaterial = feedZoneMat;
            UnityEngine.Object.DestroyImmediate(feedPad.GetComponent<Collider>());
            CreateWorldLabel("Label_FeedZone", "卸草堆 / 投喂区\n[驶入换金币]", feedPos + new Vector3(0f, 1.9f, 0f), new Color(1.0f, 0.96f, 0.72f), 0.15f);

            // Visible Hay Bale Pile right beside the Feed Zone (3 starter bales visible, grows to 12)
            var hayPileRoot = new GameObject("FeedZoneHayPile");
            hayPileRoot.transform.position = new Vector3(11.0f, 0f, -4.4f);
            Transform[] feedHayBales = new Transform[12];
            Vector3[] pileOffsets =
            {
                // Layer 1 (base 6 bales)
                new Vector3(-0.75f, 0.25f, -0.35f), new Vector3(0.0f, 0.25f, -0.35f), new Vector3(0.75f, 0.25f, -0.35f),
                new Vector3(-0.75f, 0.25f,  0.35f), new Vector3(0.0f, 0.25f,  0.35f), new Vector3(0.75f, 0.25f,  0.35f),
                // Layer 2 (4 bales)
                new Vector3(-0.38f, 0.72f, -0.25f), new Vector3(0.38f, 0.72f, -0.25f),
                new Vector3(-0.38f, 0.72f,  0.25f), new Vector3(0.38f, 0.72f,  0.25f),
                // Layer 3 (top 2 bales)
                new Vector3(-0.22f, 1.18f, 0f), new Vector3(0.28f, 1.18f, 0.05f)
            };
            for (int b = 0; b < feedHayBales.Length; b++)
            {
                var bale = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bale.name = $"HayBale_{b}";
                bale.transform.SetParent(hayPileRoot.transform, false);
                bale.transform.localPosition = pileOffsets[b];
                bale.transform.localRotation = Quaternion.Euler(0f, (b % 3 - 1) * 7f, 0f);
                bale.transform.localScale = new Vector3(0.68f, 0.46f, 0.56f);
                bale.GetComponent<MeshRenderer>().sharedMaterial = hayBaleMat;
                UnityEngine.Object.DestroyImmediate(bale.GetComponent<Collider>());
                bale.SetActive(b < 3);
                feedHayBales[b] = bale.transform;
            }
            CreateWorldLabel("Label_HayPile", "草堆仓库", hayPileRoot.transform.position + new Vector3(0f, 1.85f, 0f), new Color(1.0f, 0.92f, 0.55f), 0.13f);

            // Upgrade Pad (Sky-blue Pad + Outer Ring + 3D Label)
            Vector3 upgradePos = new Vector3(11.0f, 0.04f, 4.6f);
            var upgradeRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            upgradeRing.name = "Ring_UpgradeMower";
            upgradeRing.transform.position = new Vector3(upgradePos.x, 0.025f, upgradePos.z);
            upgradeRing.transform.localScale = new Vector3(3.95f, 0.02f, 3.95f);
            upgradeRing.GetComponent<MeshRenderer>().sharedMaterial = upgradeRingMat;
            UnityEngine.Object.DestroyImmediate(upgradeRing.GetComponent<Collider>());

            var upgradePad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            upgradePad.name = "Zone_UpgradeMower";
            upgradePad.transform.position = upgradePos;
            upgradePad.transform.localScale = new Vector3(3.4f, 0.05f, 3.4f);
            upgradePad.GetComponent<MeshRenderer>().sharedMaterial = upgradePadMat;
            UnityEngine.Object.DestroyImmediate(upgradePad.GetComponent<Collider>());
            CreateWorldLabel("Label_UpgradePad", "割草车升级区\n[踩踏升级]", upgradePos + new Vector3(0f, 1.9f, 0f), new Color(0.80f, 0.96f, 1.0f), 0.15f);

            // Bind mower controller now that feedPad exists
            var mowerCtrl = mowerGo.AddComponent<MowerController>();
            mowerCtrl.BindReferences(grid, bladeGo.transform, ps, chassisRoot.transform, cargoBales, arrowRoot.transform, feedPad.transform);

            // 8. Camera Follow (Isometric 3/4 view)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.84f, 0.95f, 1.0f);
            cam.fieldOfView = 36f;
            camGo.transform.position = mowerGo.transform.position + new Vector3(0f, 15.5f, -12.5f);
            camGo.transform.LookAt(mowerGo.transform.position + new Vector3(0f, 0.5f, 0f));
            var follow = camGo.AddComponent<CozyCameraFollow>();
            follow.SetTarget(mowerGo.transform);

            // 9. Whitebox Game Loop Controller
            var loopGo = new GameObject("WhiteboxGameLoop");
            var loop = loopGo.AddComponent<WhiteboxGameLoop>();
            loop.BindReferences(config, mowerCtrl, feedPad.transform, upgradePad.transform, feedHayBales);

            Selection.activeGameObject = mowerGo;
            Debug.Log("[CozyMow] Stage 1 URP Whitebox scene created! Press Play to mow.");
        }

        private static void CreateFencePen(string penName, Vector3 center, float width, float depth, Material woodMat)
        {
            var penRoot = new GameObject(penName);
            penRoot.transform.position = center;

            float halfW = width * 0.5f;
            float halfD = depth * 0.5f;
            float railH = 0.55f;
            float thickness = 0.14f;

            CreateFenceRail(penRoot.transform, "NorthRail", new Vector3(0f, railH * 0.5f, halfD), new Vector3(width, railH, thickness), woodMat);
            CreateFenceRail(penRoot.transform, "SouthRail", new Vector3(0f, railH * 0.5f, -halfD), new Vector3(width, railH, thickness), woodMat);
            CreateFenceRail(penRoot.transform, "EastRail", new Vector3(halfW, railH * 0.5f, 0f), new Vector3(thickness, railH, depth), woodMat);
            CreateFenceRail(penRoot.transform, "WestRail", new Vector3(-halfW, railH * 0.5f, 0f), new Vector3(thickness, railH, depth), woodMat);
        }

        private static void CreateFenceRail(Transform parent, string railName, Vector3 localPos, Vector3 scale, Material mat)
        {
            var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = railName;
            rail.transform.SetParent(parent, false);
            rail.transform.localPosition = localPos;
            rail.transform.localScale = scale;
            rail.GetComponent<MeshRenderer>().sharedMaterial = mat;
            UnityEngine.Object.DestroyImmediate(rail.GetComponent<Collider>());
        }

        private static void CreateWorldLabel(string objName, string text, Vector3 position, Color color, float characterSize)
        {
            var go = new GameObject(objName);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(48f, 0f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 42;
            tm.characterSize = characterSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
        }

        private static void EnsureUrpPipelineConfigured()
        {
            if (GraphicsSettings.defaultRenderPipeline != null)
            {
                return;
            }

            if (!Directory.Exists(SettingsRoot))
            {
                Directory.CreateDirectory(SettingsRoot);
                AssetDatabase.Refresh();
            }

            RenderPipelineAsset urpAsset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(UrpAssetPath);
            if (urpAsset == null)
            {
                Type urpAssetType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime");
                Type rendererTypeEnum = Type.GetType("UnityEngine.Rendering.Universal.RendererType, Unity.RenderPipelines.Universal.Runtime");
                Type scriptableRendererDataType = Type.GetType("UnityEngine.Rendering.Universal.ScriptableRendererData, Unity.RenderPipelines.Universal.Runtime");

                if (urpAssetType == null || rendererTypeEnum == null || scriptableRendererDataType == null)
                {
                    Debug.LogWarning("[CozyMow] 未检测到 URP 包（com.unity.render-pipelines.universal），请在 Package Manager 中等待 URP 导入完成后重新执行 Build Stage 1 Whitebox Scene。");
                    return;
                }

                // Use URP's own internal CreateRendererAsset so postProcessData, layer masks & shaders reload properly
                object rendererData = null;
                MethodInfo createRendererMethod = urpAssetType.GetMethod(
                    "CreateRendererAsset",
                    BindingFlags.NonPublic | BindingFlags.Static);
                if (createRendererMethod != null)
                {
                    object universalRendererEnum = Enum.Parse(rendererTypeEnum, "UniversalRenderer");
                    rendererData = createRendererMethod.Invoke(null, new object[] { UrpAssetPath, universalRendererEnum, true, "Renderer" });
                }

                MethodInfo createMethod = urpAssetType.GetMethod(
                    "Create",
                    BindingFlags.Public | BindingFlags.Static,
                    null,
                    new[] { scriptableRendererDataType },
                    null);

                if (createMethod != null)
                {
                    urpAsset = createMethod.Invoke(null, new object[] { rendererData }) as RenderPipelineAsset;
                }

                if (urpAsset == null)
                {
                    Debug.LogWarning("[CozyMow] 自动创建 URP Asset 失败，请手动在 Assets/_Game/Settings 右键 Create -> Rendering -> URP Asset 并绑定到 Graphics / Quality 设置。");
                    return;
                }

                // Apply URP Mobile redlines from agent.md (Depth/Opaque/HDR off, 1 Cascade, 1024 shadow, 45m distance)
                var so = new SerializedObject(urpAsset);
                SetSerializedBool(so, "m_RequireDepthTexture", false);
                SetSerializedBool(so, "m_RequireOpaqueTexture", false);
                SetSerializedBool(so, "m_SupportsHDR", false);
                SetSerializedInt(so, "m_MainLightShadowmapResolution", 1024);
                SetSerializedInt(so, "m_ShadowCascadeCount", 1);
                SetSerializedFloat(so, "m_ShadowDistance", 45f);
                so.ApplyModifiedPropertiesWithoutUndo();

                AssetDatabase.CreateAsset(urpAsset, UrpAssetPath);
                AssetDatabase.SaveAssets();
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            int currentQuality = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }
            QualitySettings.SetQualityLevel(currentQuality, false);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CozyMow] 已自动绑定 URP Mobile 管线资产：{UrpAssetPath}");
        }

        private static void SetSerializedBool(SerializedObject so, string propName, bool value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.boolValue = value;
        }

        private static void SetSerializedInt(SerializedObject so, string propName, int value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.intValue = value;
        }

        private static void SetSerializedFloat(SerializedObject so, string propName, float value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.floatValue = value;
        }

        private static Shader ResolveValidShader(params string[] shaderNames)
        {
            foreach (string name in shaderNames)
            {
                Shader s = Shader.Find(name);
                if (s != null && s.isSupported)
                {
                    return s;
                }
            }
            foreach (string name in shaderNames)
            {
                Shader s = Shader.Find(name);
                if (s != null)
                {
                    return s;
                }
            }
            return Shader.Find("Standard");
        }

        private static bool IsBrokenShader(Shader shader)
        {
            return shader == null || shader.name == "Hidden/InternalErrorShader" || !shader.isSupported;
        }

        private static Material CreateOrLoadToonMaterial(string matName, Color baseColor)
        {
            string path = $"{ArtRoot}/{matName}.mat";
            Shader targetShader = ResolveValidShader("CozyMow/CozyToonURP", "Universal Render Pipeline/Lit", "Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(targetShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (IsBrokenShader(mat.shader) || (targetShader != null && mat.shader != targetShader))
            {
                mat.shader = targetShader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrLoadGrassMaterial(string matName)
        {
            string path = $"{ArtRoot}/{matName}.mat";
            Shader targetShader = ResolveValidShader("CozyMow/GrassInstancedURP", "Universal Render Pipeline/Lit", "Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(targetShader) { enableInstancing = true };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (IsBrokenShader(mat.shader) || (targetShader != null && mat.shader != targetShader))
            {
                mat.shader = targetShader;
            }

            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrLoadParticleMaterial(string matName)
        {
            string path = $"{ArtRoot}/{matName}.mat";
            Shader targetShader = ResolveValidShader("CozyMow/GrassParticleURP", "Universal Render Pipeline/Particles/Unlit", "Particles/Standard Unlit", "Sprites/Default");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(targetShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (IsBrokenShader(mat.shader) || (targetShader != null && mat.shader != targetShader))
            {
                mat.shader = targetShader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
#endif
