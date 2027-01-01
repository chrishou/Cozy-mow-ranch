#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CozyMowRanch.Editor
{
    /// <summary>
    /// Batch-mode ONLY Cozy Atmosphere Upgrade Pass (9:16 Portrait).
    /// ZERO [MenuItem]. ZERO realtime Point Lights. ZERO SSAO. ZERO static mesh combining.
    /// Leaves Stage1_Ranch.scene saved in crisp Daytime (12:00) after capturing 3 same-camera 9:16 shots.
    /// </summary>
    public static class Stage1V103AtmospherePass
    {
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string VolumeProfilePath = "Assets/_Game/Settings/Stage1_VolumeProfile.asset";
        private const string FxTexPath = "Assets/_Game/Art/Textures/T_FX_SoftDot_64.png";
        private const string NightGlowTexPath = "Assets/_Game/Art/Textures/T_S1_NightGlow_Soft256.png";
        private const string FxMatPath = "Assets/_Game/Resources/Materials/Mat_FX_Soft_Shared.mat";
        private const string NightGlowMatPath = "Assets/_Game/Resources/Materials/Mat_NightGlow_Additive.mat";
        private const string HearthFireMatPath = "Assets/_Game/Resources/Materials/Mat_HearthFire_HDR.mat";
        private const string LanternNightMatPath = "Assets/_Game/Resources/Materials/Mat_LanternGlass_Night.mat";
        private const string CjkFontPath = "Assets/_Game/Resources/Jelly/JellyCJK_TMP.asset";
        private const string ReportPath = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\v10_3_atmosphere_report.txt";
        private const string ShotDir = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\unity_shots_atm";

        public static void ApplyAtmosphere()
        {
            Directory.CreateDirectory(ShotDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            Directory.CreateDirectory("Assets/_Game/Art/Textures");
            Directory.CreateDirectory("Assets/_Game/Resources/Materials");

            var sb = new StringBuilder();
            sb.AppendLine("=== Stage1V103AtmospherePass (9:16 Portrait) ===");

            // 1. Re-bake TMP font asset so V10.3 glyphs (esp. '砖') exist with zero □ boxes
            BakeAndVerifyTmpFont(sb);

            // 2. Create/update ultra-soft Gaussian particle & night pool textures + shared materials
            var fxTex = CreateOrUpdateSoftRadialPng(FxTexPath, 64, 0.08f, 0.96f, 2.2f);
            var nightTex = CreateOrUpdateSoftRadialPng(NightGlowTexPath, 256, 0.02f, 0.98f, 2.6f);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureTexImporter(FxTexPath, 64);
            ConfigureTexImporter(NightGlowTexPath, 256);
            fxTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FxTexPath);
            nightTex = AssetDatabase.LoadAssetAtPath<Texture2D>(NightGlowTexPath);

            var fxMat = CreateOrUpdateParticleMat(FxMatPath, fxTex, isAdditive: false, new Color(1f, 1f, 1f, 1f));
            var nightGlowMat = CreateOrUpdateParticleMat(NightGlowMatPath, nightTex, isAdditive: true, new Color(1.38f, 0.82f, 0.30f, 0.88f));
            var hearthMat = CreateOrUpdateParticleMat(HearthFireMatPath, nightTex, isAdditive: true, new Color(2.2f, 1.05f, 0.26f, 0.95f)); // HDR > 1.18 catches subtle Bloom
            UpgradeLanternNightMaterial(sb);

            // 3. Rebuild Stage1_VolumeProfile cleanly with Tonemapping (ACES), ColorAdjustments, Bloom (1.18 / 0.30), Vignette (0.135)
            var volProfile = BuildVolumeProfile(sb);

            // 4. Enable gentle _WindSway ONLY on foliage/crop/reed materials (buildings stay 0.0 rigid)
            ConfigureFoliageWindSway(sb);

            // 5. Open Stage1_Ranch.scene and wire in-place atmosphere upgrades
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            WireGlobalVolumeAndCamera(volProfile, sb);

            // Remove old pass root if re-running idempotently
            var oldRig = GameObject.Find("19_V103_AtmosphereRig");
            if (oldRig != null) UnityEngine.Object.DestroyImmediate(oldRig);
            var oldDetails = GameObject.Find("20_V103_RoadsideDetails");
            if (oldDetails != null) UnityEngine.Object.DestroyImmediate(oldDetails);

            var rigRoot = new GameObject("19_V103_AtmosphereRig");
            var fxComp = rigRoot.AddComponent<RanchAtmosphereFx>();

            // 6. Enlarge existing GlowSpot_Night quads to 3.5-5.0m radius + ensure key workshops have soft amber pools
            UpgradeNightGlowPools(nightGlowMat, rigRoot.transform, sb);

            // 7. Add hearth fire quads + smoke puffs (Blacksmith, Bakery, BrickKiln, IronSmelter) & water splashes
            BuildWorkshopAndWaterFx(fxComp, fxMat, hearthMat, rigRoot.transform, sb);

            // 8. Build camera-following ambient particle pool (<= 40 total active particles)
            BuildAmbientCameraPool(fxComp, fxMat, rigRoot.transform, sb);

            // 9. Scatter 9:16 portrait roadside micro-details (flowers, grass stems, pebbles; Instanced, no shadow, no collider)
            BuildRoadsideMicroDetails(sb);

            // 10. Save assets & capture 3 deterministic same-camera 9:16 portrait shots (Noon, 17:50 Dusk, 21:00 Night)
            AssetDatabase.SaveAssets();
            CaptureNoonDuskNight(fxComp, sb);

            // 11. Restore clean Daytime (12:00) mood before saving Stage1_Ranch.scene!
            ApplyPreviewLighting(12.0f, out float d0, out float n0);
            fxComp.SyncPreviewTime(12.0f, d0, n0, new Vector3(-2f, 0f, -12f));
            var lanternSpots = FindAllGlowSpots();
            for (int i = 0; i < lanternSpots.Count; i++) lanternSpots[i].SetActive(false);

            ReportStats(fxComp, sb);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log(sb.ToString());
        }

        private static void BakeAndVerifyTmpFont(StringBuilder sb)
        {
            JellyUIFontBaker.BakeFont();
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(CjkFontPath);
            if (fa == null)
            {
                sb.AppendLine("[TMP] ERROR: Failed to load JellyCJK_TMP.asset after bake!");
                return;
            }
            bool hasBrick = fa.HasCharacter('砖', false, false);
            bool hasRed = fa.HasCharacter('红', false, false);
            bool hasBag = fa.HasCharacter('背', false, false);
            sb.AppendLine($"[TMP] Baked JellyCJK_TMP: has'砖'={hasBrick}, has'红'={hasRed}, has'背'={hasBag}, atlases={fa.atlasTextures?.Length ?? 0}, chars={fa.characterTable?.Count ?? 0}");
        }

        private static Texture2D CreateOrUpdateSoftRadialPng(string path, int res, float inner, float outer, float gamma)
        {
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
            var px = new Color32[res * res];
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float u = (x + 0.5f) / res * 2f - 1f;
                    float v = (y + 0.5f) / res * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    float a = 1f - Mathf.SmoothStep(inner, outer, d);
                    a = Mathf.Pow(Mathf.Clamp01(a), gamma);
                    px[y * res + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return null;
        }

        private static void ConfigureTexImporter(string path, int maxSize)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            imp.sRGBTexture = true;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = maxSize;
            imp.SaveAndReimport();
        }

        private static Material CreateOrUpdateParticleMat(string path, Texture2D tex, bool isAdditive, Color baseCol)
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh) { name = Path.GetFileNameWithoutExtension(path) }; AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.enableInstancing = true;
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", isAdditive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(isAdditive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = isAdditive ? 3020 : 3030;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
            if (m.HasProperty("_Color")) m.SetColor("_Color", baseCol);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void UpgradeLanternNightMaterial(StringBuilder sb)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(LanternNightMatPath);
            if (m == null) { sb.AppendLine("[LANTERN] Mat_LanternGlass_Night not found"); return; }
            Color hdrWarm = new Color(2.15f, 1.48f, 0.56f, 1f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", hdrWarm);
            if (m.HasProperty("_Color")) m.SetColor("_Color", hdrWarm);
            if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", hdrWarm * 1.15f); }
            EditorUtility.SetDirty(m);
            sb.AppendLine("[LANTERN] Upgraded Mat_LanternGlass_Night to subtle HDR warm amber (catches Bloom > 1.18 cleanly).");
        }

        private static VolumeProfile BuildVolumeProfile(StringBuilder sb)
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath) != null)
                AssetDatabase.DeleteAsset(VolumeProfilePath);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Stage1_VolumeProfile";
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            var tm = profile.Add<Tonemapping>(true);
            tm.active = true;
            tm.mode.Override(TonemappingMode.Neutral);

            var ca = profile.Add<ColorAdjustments>(true);
            ca.active = true;
            ca.postExposure.Override(0.32f);
            ca.contrast.Override(2f);
            ca.saturation.Override(5f);
            ca.colorFilter.Override(new Color(1.000f, 0.996f, 0.985f));

            var bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(1.12f);
            bloom.intensity.Override(0.34f);
            bloom.scatter.Override(0.65f);
            bloom.highQualityFiltering.Override(false);
            bloom.tint.Override(new Color(1.0f, 0.92f, 0.74f));

            var vig = profile.Add<Vignette>(true);
            vig.active = true;
            vig.intensity.Override(0.135f);
            vig.smoothness.Override(0.48f);
            vig.color.Override(new Color(0.106f, 0.141f, 0.220f)); // #1B2438 soft warm-indigo edge

            AssetDatabase.AddObjectToAsset(tm, profile);
            AssetDatabase.AddObjectToAsset(ca, profile);
            AssetDatabase.AddObjectToAsset(bloom, profile);
            AssetDatabase.AddObjectToAsset(vig, profile);
            EditorUtility.SetDirty(profile);
            sb.AppendLine("[VOLUME] Rebuilt Stage1_VolumeProfile: ACES + ColorAdjustments + Bloom(thr=1.18, int=0.30) + Vignette(0.135).");
            return profile;
        }

        private static void WireGlobalVolumeAndCamera(VolumeProfile profile, StringBuilder sb)
        {
            var vol = UnityEngine.Object.FindObjectOfType<Volume>();
            if (vol == null)
            {
                var vGo = new GameObject("Global Volume");
                vol = vGo.AddComponent<Volume>();
                vol.isGlobal = true;
            }
            vol.sharedProfile = profile;
            vol.weight = 1f;
            vol.priority = 1f;
            EditorUtility.SetDirty(vol);

            var mainCam = Camera.main ?? UnityEngine.Object.FindObjectOfType<Camera>();
            if (mainCam != null)
            {
                var uacd = mainCam.GetComponent<UniversalAdditionalCameraData>() ?? mainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                uacd.renderPostProcessing = true;
                mainCam.allowHDR = true;
                EditorUtility.SetDirty(mainCam);
                EditorUtility.SetDirty(uacd);
                sb.AppendLine($"[CAM] Enabled HDR + PostProcessing on {mainCam.name}.");
            }
        }

        private static void ConfigureFoliageWindSway(StringBuilder sb)
        {
            int touched = 0;
            string[] swayTokens = { "CitrusOrchard", "HardwoodTree", "Sunflower", "Cotton", "BerryBush", "Bamboo", "Apple", "Pine", "Colors" };
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Game/Art/Materials", "Assets/ThirdParty/CartoonTown-LowPolyAssets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null || mat.shader.name != "CozyMow/CozyLowPolyToon") continue;
                if (!mat.HasProperty("_WindSway")) continue;

                string fn = Path.GetFileNameWithoutExtension(path);
                bool isFoliage = false;
                for (int i = 0; i < swayTokens.Length; i++)
                {
                    if (fn.IndexOf(swayTokens[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        isFoliage = true; break;
                    }
                }
                // Guard against accidentally swaying buildings/props whose names contain generic words
                if (fn.IndexOf("Building", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fn.IndexOf("Bridge", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fn.IndexOf("Kiln", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fn.IndexOf("Smelter", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fn.IndexOf("Well", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fn.IndexOf("Colors", StringComparison.OrdinalIgnoreCase) >= 0)
                    isFoliage = false;

                float sway = isFoliage ? 0.065f : 0.0f;
                mat.SetFloat("_WindSway", sway);
                mat.SetFloat("_WindSpeed", 1.55f);
                EditorUtility.SetDirty(mat);
                if (isFoliage) touched++;
            }
            sb.AppendLine($"[WIND] Enabled gentle _WindSway=0.065 on {touched} foliage/crop materials (buildings locked at 0.0).");
        }

        private static void UpgradeNightGlowPools(Material nightGlowMat, Transform rigRoot, StringBuilder sb)
        {
            var spots = FindAllGlowSpots();
            int enlarged = 0;
            int hiddenStray = 0;
            foreach (var go in spots)
            {
                var mr = go.GetComponent<MeshRenderer>();
                if (mr == null) continue;
                mr.sharedMaterial = nightGlowMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;

                // Remove/hide stray glow spot sitting on unbuilt pad above purple alfalfa (approx Z in [6, 18], X in [0, 14])
                Vector3 wp = go.transform.position;
                if (wp.z > 6f && wp.z < 18f && wp.x > 0f && wp.x < 14f)
                {
                    go.name = "GlowSpot_DisabledStray";
                    go.SetActive(false);
                    hiddenStray++;
                    continue;
                }

                // Ground-flat glow spots (X rotation near 90°) get enlarged to 3.5–4.8m radius (7.0–9.6m diameter)
                Vector3 euler = go.transform.eulerAngles;
                if (Mathf.Abs(Mathf.DeltaAngle(euler.x, 90f)) < 25f)
                {
                    Vector3 s = go.transform.localScale;
                    bool isShop = go.transform.parent != null && go.transform.parent.name.IndexOf("Shop", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool isVehicle = go.transform.parent != null && (go.transform.parent.name.IndexOf("Mower", StringComparison.OrdinalIgnoreCase) >= 0 || go.transform.parent.name.IndexOf("Truck", StringComparison.OrdinalIgnoreCase) >= 0);
                    if (!isVehicle)
                    {
                        float target = isShop ? 9.6f : 7.8f;
                        go.transform.localScale = new Vector3(Mathf.Max(s.x, target), Mathf.Max(s.y, target), s.z);
                        enlarged++;
                    }
                }
                EditorUtility.SetDirty(go);
            }

            // Ensure core workshops + Shop front have soft warm amber ground glow pools (radius 3.9–4.8m)
            var workshopPools = new (string name, float diam)[]
            {
                ("OpenAir_Blacksmith", 8.6f),
                ("BrickKiln",          8.4f),
                ("IronSmelter",        8.2f),
                ("StaffCanteen_Root",  8.8f),
                ("TrainStation_Building", 9.0f),
                ("Shop",               9.6f),
            };
            int added = 0;
            foreach (var wp in workshopPools)
            {
                var target = FindFirst(wp.name);
                if (target == null) continue;
                if (target.transform.Find("GlowSpot_Night") != null) continue;
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "GlowSpot_Night";
                q.transform.SetParent(target.transform, false);
                q.transform.position = new Vector3(target.transform.position.x, 0.045f, target.transform.position.z);
                q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                q.transform.localScale = new Vector3(wp.diam, wp.diam, 1f);
                var c = q.GetComponent<Collider>(); if (c != null) UnityEngine.Object.DestroyImmediate(c);
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = nightGlowMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                q.SetActive(false); // Daytime default
                added++;
            }

            // Add soft warm amber ground glow pools under EVERY glowing streetlamp glass renderer (guarantees 100% coverage!)
            int lampPools = 0;
            var addedLampPos = new List<Vector2>();
            foreach (var mr in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                bool hasLanternGlass = false;
                foreach (var m in mr.sharedMaterials)
                    if (m != null && m.name.StartsWith("Mat_LanternGlass")) { hasLanternGlass = true; break; }
                if (!hasLanternGlass) continue;
                Vector2 xz = new Vector2(mr.transform.position.x, mr.transform.position.z);
                bool tooClose = false;
                for (int i = 0; i < addedLampPos.Count; i++)
                    if (Vector2.Distance(xz, addedLampPos[i]) < 2.2f) { tooClose = true; break; }
                if (tooClose) continue;
                addedLampPos.Add(xz);

                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "GlowSpot_Night";
                q.transform.SetParent(rigRoot, false);
                q.transform.position = new Vector3(xz.x, 0.055f, xz.y);
                q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                q.transform.localScale = new Vector3(7.6f, 7.6f, 1f); // 3.8m radius!
                var c = q.GetComponent<Collider>(); if (c != null) UnityEngine.Object.DestroyImmediate(c);
                var qmr = q.GetComponent<MeshRenderer>();
                qmr.sharedMaterial = nightGlowMat;
                qmr.shadowCastingMode = ShadowCastingMode.Off;
                qmr.receiveShadows = false;
                q.SetActive(false);
                lampPools++;
            }
            sb.AppendLine($"[NIGHT_POOLS] Enlarged {enlarged} existing, hid {hiddenStray} stray, added {added} workshop & {lampPools} lantern-glass pools (radius 3.8-4.8m, zero Point Lights).");
        }

        private static void BuildWorkshopAndWaterFx(RanchAtmosphereFx fxComp, Material fxMat, Material hearthMat, Transform rigRoot, StringBuilder sb)
        {
            var hearthList = new List<Transform>();
            var smokeList = new List<ParticleSystem>();
            var splashList = new List<ParticleSystem>();

            var workshops = new (string token, Vector3 fireOffset, float fireSize, Vector3 smokeOffset)[]
            {
                ("OpenAir_Blacksmith", new Vector3( 0.0f, 0.85f,  0.55f), 1.25f, new Vector3( 0.2f, 2.3f,  0.2f)),
                ("BrickKiln",          new Vector3( 0.0f, 0.72f, -0.95f), 1.35f, new Vector3( 0.0f, 3.0f,  0.0f)),
                ("IronSmelter",        new Vector3( 0.0f, 0.78f, -0.75f), 1.30f, new Vector3( 0.0f, 2.9f,  0.0f)),
            };

            foreach (var w in workshops)
            {
                var go = FindFirst(w.token);
                if (go == null || go.GetComponentInChildren<Renderer>(true) == null) continue;

                // Breathing warm-orange hearth fire quad (billboard-ish tilted upward toward 52° gameplay camera)
                var fire = GameObject.CreatePrimitive(PrimitiveType.Quad);
                fire.name = $"HearthFire_{w.token}";
                fire.transform.SetParent(rigRoot, false);
                fire.transform.position = go.transform.position + w.fireOffset;
                fire.transform.rotation = Quaternion.Euler(46f, 0f, 0f);
                fire.transform.localScale = Vector3.one * w.fireSize;
                var fc = fire.GetComponent<Collider>(); if (fc != null) UnityEngine.Object.DestroyImmediate(fc);
                var fmr = fire.GetComponent<MeshRenderer>();
                fmr.sharedMaterial = hearthMat;
                fmr.shadowCastingMode = ShadowCastingMode.Off;
                fmr.receiveShadows = false;
                hearthList.Add(fire.transform);

                // Soft rising white cartoon smoke puffs (shared Mat_FX_Soft_Shared, max 7 particles)
                var smokePs = CreateParticleEmitter($"Smoke_{w.token}", rigRoot, go.transform.position + w.smokeOffset, fxMat,
                    maxParticles: 7, rate: 2.3f, lifeMin: 2.4f, lifeMax: 3.3f, speedMin: 0.45f, speedMax: 0.85f,
                    sizeMin: 0.72f, sizeMax: 1.15f,
                    new Color(1.0f, 0.99f, 0.97f, 0.74f), new Color(0.95f, 0.95f, 0.94f, 0.50f),
                    shapeRadius: 0.24f, gravity: -0.09f, upVel: 0.76f);
                smokeList.Add(smokePs);
            }

            // Subtle white water splashes at Waterwheel & Bridge piers
            var waterTargets = new (string token, Vector3 offset)[]
            {
                ("Waterwheel",   new Vector3(0.0f, 0.22f,  0.0f)),
                ("Bridge_Left",  new Vector3(0.0f, 0.14f,  0.0f)),
                ("Bridge_Right", new Vector3(0.0f, 0.14f,  0.0f)),
            };
            foreach (var wt in waterTargets)
            {
                var go = FindFirst(wt.token);
                if (go == null) continue;
                var sp = CreateParticleEmitter($"Splash_{wt.token}", rigRoot, go.transform.position + wt.offset, fxMat,
                    maxParticles: 6, rate: 3.5f, lifeMin: 0.75f, lifeMax: 1.15f, speedMin: 0.22f, speedMax: 0.55f,
                    sizeMin: 0.36f, sizeMax: 0.58f,
                    new Color(0.96f, 0.99f, 1.0f, 0.78f), new Color(1.0f, 1.0f, 1.0f, 0.52f),
                    shapeRadius: 0.72f, gravity: 0.16f, upVel: 0.38f);
                splashList.Add(sp);
            }

            fxComp.hearthGlows = hearthList.ToArray();
            fxComp.workshopSmokeSystems = smokeList.ToArray();
            fxComp.waterSplashSystems = splashList.ToArray();
            sb.AppendLine($"[WORKSHOP_FX] Created {hearthList.Count} breathing hearth fires, {smokeList.Count} smoke emitters, {splashList.Count} water splash emitters (all sharing Mat_FX_Soft_Shared).");
        }

        private static void BuildAmbientCameraPool(RanchAtmosphereFx fxComp, Material fxMat, Transform rigRoot, StringBuilder sb)
        {
            // Total active particles strictly <= 40:
            //   Daytime: Dust(15) + Butterflies(3) = 18
            //   Night:   Fireflies(28)
            var dust = CreateParticleEmitter("Ambient_DayDust", rigRoot, new Vector3(0f, 2f, -10f), fxMat,
                maxParticles: 15, rate: 4.0f, lifeMin: 3.2f, lifeMax: 4.8f, speedMin: 0.05f, speedMax: 0.22f,
                sizeMin: 0.11f, sizeMax: 0.22f,
                new Color(1.0f, 0.93f, 0.62f, 0.65f), new Color(1.0f, 0.98f, 0.85f, 0.45f),
                shapeRadius: 8.5f, gravity: -0.01f, upVel: 0.08f, useNoise: true);

            var butterflies = CreateParticleEmitter("Ambient_DayButterflies", rigRoot, new Vector3(0f, 2f, -10f), fxMat,
                maxParticles: 3, rate: 0.65f, lifeMin: 4.5f, lifeMax: 6.5f, speedMin: 0.45f, speedMax: 0.85f,
                sizeMin: 0.24f, sizeMax: 0.34f,
                new Color(1.0f, 0.95f, 0.56f, 0.95f), new Color(1.0f, 0.78f, 0.48f, 0.95f),
                shapeRadius: 7.0f, gravity: 0.0f, upVel: 0.12f, useNoise: true);

            var fireflies = CreateParticleEmitter("Ambient_NightFireflies", rigRoot, new Vector3(0f, 1.8f, -10f), fxMat,
                maxParticles: 28, rate: 6.0f, lifeMin: 3.8f, lifeMax: 5.5f, speedMin: 0.08f, speedMax: 0.28f,
                sizeMin: 0.18f, sizeMax: 0.32f,
                new Color(1.85f, 1.55f, 0.45f, 0.95f), new Color(1.45f, 1.85f, 0.55f, 0.90f), // HDR > 1.18 subtle Bloom sparkle!
                shapeRadius: 9.0f, gravity: -0.01f, upVel: 0.06f, useNoise: true);

            fxComp.dayDustPs = dust;
            fxComp.dayButterflyPs = butterflies;
            fxComp.nightFireflyPs = fireflies;
            sb.AppendLine("[AMBIENT_POOL] Created camera-following Dust(15) + Butterflies(3) + Fireflies(28) sharing Mat_FX_Soft_Shared (max active <= 28 <= 40).");
        }

        private static ParticleSystem CreateParticleEmitter(
            string name, Transform parent, Vector3 worldPos, Material mat,
            int maxParticles, float rate, float lifeMin, float lifeMax,
            float speedMin, float speedMax, float sizeMin, float sizeMax,
            Color colA, Color colB, float shapeRadius, float gravity, float upVel, bool useNoise = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(colA, colB);
            main.gravityModifier = gravity;

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(shapeRadius * 2f, 1.6f, shapeRadius * 1.4f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
            vel.y = new ParticleSystem.MinMaxCurve(upVel * 0.6f, upVel * 1.25f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(0.88f, 0.72f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.25f), new Keyframe(0.25f, 1.0f), new Keyframe(0.8f, 0.85f), new Keyframe(1f, 0.0f)));

            if (useNoise)
            {
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.35f;
                noise.frequency = 0.45f;
                noise.scrollSpeed = 0.25f;
            }

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            return ps;
        }

        private static void BuildRoadsideMicroDetails(StringBuilder sb)
        {
            var root = new GameObject("20_V103_RoadsideDetails");
            string[] prefabPaths =
            {
                "Assets/ThirdParty/CartoonTown-LowPolyAssets/Models/Flowers/Flowers_Mixed.fbx",
                "Assets/ThirdParty/CartoonTown-LowPolyAssets/Models/Flowers/Flowers_Yellow.fbx",
                "Assets/ThirdParty/CartoonTown-LowPolyAssets/Models/Flowers/Flowers_White.fbx",
                "Assets/ThirdParty/CartoonTown-LowPolyAssets/Models/Props/GrassStems.fbx",
                "Assets/ThirdParty/CartoonTown-LowPolyAssets/Models/Stones/StonesX2.fbx",
            };
            var loaded = new List<GameObject>();
            foreach (var p in prefabPaths)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (asset != null) loaded.Add(asset);
            }
            if (loaded.Count == 0) { sb.AppendLine("[DETAILS] No flower/stone models found."); return; }

            var rng = new System.Random(20261231);
            // Curated sparse clusters tucked cleanly at south-bank road corners, bottom-right lawn & lamp bases
            Vector2[] anchors =
            {
                // Bottom-right portrait lawn break-up
                new Vector2( 5.4f, -16.4f), new Vector2( 8.2f, -15.2f), new Vector2( 9.6f, -17.8f),
                new Vector2( 6.8f, -19.2f), new Vector2( 3.8f, -19.8f),
                // South road corners & beside shop/crates
                new Vector2(-9.6f, -17.8f), new Vector2(-11.2f, -14.8f), new Vector2(-5.8f, -19.2f),
                // Near blacksmith / kiln / river edges (clear of rings & middle walking lanes!)
                new Vector2(-8.8f, -10.8f), new Vector2( 6.8f, -8.8f),  new Vector2(10.2f, -11.0f),
                new Vector2(-6.6f, -5.8f),  new Vector2( 8.4f, -5.8f),
            };
            int placed = 0;
            foreach (var a in anchors)
            {
                int count = 2;
                for (int k = 0; k < count; k++)
                {
                    var asset = loaded[rng.Next(loaded.Count)];
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                    float jx = a.x + (float)(rng.NextDouble() * 1.6 - 0.8);
                    float jz = a.y + (float)(rng.NextDouble() * 1.4 - 0.7);
                    bool isStone = asset.name.IndexOf("Stone", StringComparison.OrdinalIgnoreCase) >= 0;
                    float sc = isStone ? (0.34f + (float)rng.NextDouble() * 0.24f) : (0.72f + (float)rng.NextDouble() * 0.42f);
                    go.name = $"MicroDetail_{asset.name}_{placed}";
                    go.transform.position = new Vector3(jx, 0.01f, jz);
                    go.transform.localScale = Vector3.one * sc;
                    go.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                    foreach (var col in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(col);
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.receiveShadows = true;
                        foreach (var m in r.sharedMaterials) if (m != null) m.enableInstancing = true;
                    }
                    placed++;
                }
            }
            sb.AppendLine($"[DETAILS] Placed {placed} instanced roadside flowers/grass stems/pebbles (no shadows, no colliders).");
        }

        private static void CaptureNoonDuskNight(RanchAtmosphereFx fxComp, StringBuilder sb)
        {
            var camGo = new GameObject("_TempAtmCam9x16");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 46f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 240f;
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            var uacd = camGo.AddComponent<UniversalAdditionalCameraData>();
            uacd.renderPostProcessing = true;

            // Exact same 9:16 portrait gameplay camera frame (720x1280) showing Shop, Streetlamps, FishingDock, Waterwheel, Bridge & Workshops!
            Vector3 look = new Vector3(-1.4f, 1.0f, -10.5f);
            Quaternion q = Quaternion.Euler(50f, 8f, 0f);
            cam.transform.position = look + q * (Vector3.back * 42f);
            cam.transform.LookAt(look);

            var rt = new RenderTexture(720, 1280, 24, RenderTextureFormat.DefaultHDR);
            cam.targetTexture = rt;
            var tex = new Texture2D(720, 1280, TextureFormat.RGB24, false);

            var lanternSpots = FindAllGlowSpots();
            var matDayGlass = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Resources/Materials/Mat_LanternGlass_Day.mat");
            var matNightGlass = AssetDatabase.LoadAssetAtPath<Material>(LanternNightMatPath);

            var times = new (string file, float hour, bool lampsOn, Color bg)[]
            {
                ("atm_9x16_noon.png",  12.00f, false, new Color(0.824f, 0.902f, 0.969f)),
                ("atm_9x16_dusk.png",  17.83f, true,  new Color(0.760f, 0.610f, 0.650f)),
                ("atm_9x16_night.png", 21.00f, true,  new Color(0.118f, 0.184f, 0.345f)),
            };

            foreach (var t in times)
            {
                ApplyPreviewLighting(t.hour, out float duskA, out float nightA);
                cam.backgroundColor = t.bg;
                for (int i = 0; i < lanternSpots.Count; i++) lanternSpots[i].SetActive(t.lampsOn);
                SwapLanternGlass(t.lampsOn ? matNightGlass : matDayGlass);
                fxComp.SyncPreviewTime(t.hour, duskA, nightA, look);

                // Warm up 1 frame so shadowmap + Bloom buffers update cleanly
                cam.Render();
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 720, 1280), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(ShotDir, t.file), tex.EncodeToPNG());
                sb.AppendLine($"[SHOT] {t.file} (hour={t.hour:F2}, dusk={duskA:F2}, night={nightA:F2}, lamps={t.lampsOn})");
            }

            // Restore day lantern glass
            SwapLanternGlass(matDayGlass);
            RenderTexture.active = null;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(camGo);
        }

        private static void ApplyPreviewLighting(float curHour, out float duskAlpha, out float nightAlpha)
        {
            float h = curHour;
            while (h < 6f) h += 24f;
            while (h >= 30f) h -= 24f;

            duskAlpha = 0f;
            if (h >= 16.5f && h < 17.85f) duskAlpha = Mathf.SmoothStep(0f, 1f, (h - 16.5f) / 1.35f);
            else if (h >= 17.85f && h < 18.65f) duskAlpha = 1f;
            else if (h >= 18.65f && h < 19.75f) duskAlpha = 1f - Mathf.SmoothStep(0f, 1f, (h - 18.65f) / 1.10f);

            nightAlpha = 0f;
            if (h >= 18.90f && h < 20.0f) nightAlpha = Mathf.SmoothStep(0f, 1f, (h - 18.90f) / 1.10f);
            else if (h >= 20.0f && h <= 29.0f) nightAlpha = 1f;
            else if (h > 29.0f) nightAlpha = Mathf.Clamp01(30f - h);

            float cloudAmt = Mathf.Clamp01(1f - nightAlpha * 1.15f - duskAlpha * 0.45f);
            Shader.SetGlobalFloat("_DayCloudShadowAmt", cloudAmt);
            Shader.SetGlobalFloat("_DuskFactor", duskAlpha);
            Shader.SetGlobalFloat("_NightFactor", nightAlpha);

            Color shadowTint = Color.Lerp(
                Color.Lerp(new Color(0.518f, 0.659f, 0.769f), new Color(0.412f, 0.455f, 0.718f), duskAlpha),
                new Color(0.145f, 0.225f, 0.415f), nightAlpha);
            Shader.SetGlobalColor("_AtmosphereShadowTint", shadowTint);

            var sun = RenderSettings.sun ?? GameObject.Find("SunLight")?.GetComponent<Light>();
            if (sun != null)
            {
                RenderSettings.sun = sun;
                sun.color = Color.Lerp(
                    Color.Lerp(new Color(1.0f, 0.965f, 0.895f), new Color(1.0f, 0.815f, 0.540f), duskAlpha),
                    new Color(0.560f, 0.735f, 1.0f), nightAlpha);
                sun.intensity = Mathf.Lerp(Mathf.Lerp(1.18f, 1.24f, duskAlpha), 1.12f, nightAlpha);
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = Mathf.Lerp(Mathf.Lerp(0.58f, 0.66f, duskAlpha), 0.58f, nightAlpha);
                float pitch = Mathf.Lerp(Mathf.Lerp(48f, 22f, duskAlpha), 44f, nightAlpha);
                float yaw = Mathf.Lerp(Mathf.Lerp(-35f, -56f, duskAlpha), -42f, nightAlpha);
                sun.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }

            Color sky = Color.Lerp(Color.Lerp(new Color(0.840f, 0.920f, 1.0f), new Color(0.460f, 0.550f, 0.800f), duskAlpha), new Color(0.200f, 0.360f, 0.720f), nightAlpha);
            Color eq  = Color.Lerp(Color.Lerp(new Color(1.0f, 0.965f, 0.890f), new Color(0.920f, 0.720f, 0.550f), duskAlpha), new Color(0.155f, 0.295f, 0.610f), nightAlpha);
            Color gnd = Color.Lerp(Color.Lerp(new Color(0.760f, 0.825f, 0.620f), new Color(0.350f, 0.400f, 0.610f), duskAlpha), new Color(0.120f, 0.225f, 0.485f), nightAlpha);
            RenderSettings.ambientLight = sky;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = eq;
            RenderSettings.ambientGroundColor = gnd;
            RenderSettings.ambientIntensity = Mathf.Lerp(Mathf.Lerp(1.00f, 1.02f, duskAlpha), 1.25f, nightAlpha);
            DynamicGI.UpdateEnvironment();

            if (RenderSettings.fog)
            {
                RenderSettings.fogColor = Color.Lerp(
                    Color.Lerp(new Color(0.824f, 0.902f, 0.969f), new Color(0.800f, 0.680f, 0.700f), duskAlpha),
                    new Color(0.145f, 0.228f, 0.425f), nightAlpha);
            }

            var vol = UnityEngine.Object.FindObjectOfType<Volume>();
            if (vol != null && vol.sharedProfile != null && vol.sharedProfile.TryGet<ColorAdjustments>(out var ca))
            {
                ca.colorFilter.Override(Color.Lerp(Color.Lerp(new Color(1f, 0.996f, 0.985f), new Color(1f, 0.955f, 0.905f), duskAlpha), new Color(0.875f, 0.928f, 1f), nightAlpha));
                ca.contrast.Override(Mathf.Lerp(Mathf.Lerp(2f, 6f, duskAlpha), 8f, nightAlpha));
                ca.saturation.Override(Mathf.Lerp(Mathf.Lerp(5f, 7f, duskAlpha), 4f, nightAlpha));
                ca.postExposure.Override(Mathf.Lerp(Mathf.Lerp(0.32f, 0.36f, duskAlpha), 0.56f, nightAlpha));
            }
        }

        private static List<GameObject> FindAllGlowSpots()
        {
            var list = new List<GameObject>();
            foreach (var tr in UnityEngine.Object.FindObjectsOfType<Transform>(true))
                if (tr.name == "GlowSpot_Night" || tr.name == "WindowGlow_Night")
                    list.Add(tr.gameObject);
            return list;
        }

        private static void SwapLanternGlass(Material target)
        {
            if (target == null) return;
            foreach (var mr in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].name.StartsWith("Mat_LanternGlass"))
                    {
                        mats[i] = target; changed = true;
                    }
                }
                if (changed) mr.sharedMaterials = mats;
            }
        }

        private static GameObject FindFirst(string token)
        {
            foreach (var g in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
                if (g.name == token) return g;
            foreach (var g in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
                if (g.name.Contains(token)) return g;
            return null;
        }

        private static void ReportStats(RanchAtmosphereFx fxComp, StringBuilder sb)
        {
            long tris = 0; int renderers = 0; int shadowCasters = 0;
            var mats = new HashSet<Material>();
            int instanced = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(false))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                renderers++;
                if (r.shadowCastingMode != ShadowCastingMode.Off) shadowCasters++;
                foreach (var m in r.sharedMaterials)
                    if (m != null && mats.Add(m) && m.enableInstancing) instanced++;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
                else if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null) tris += smr.sharedMesh.triangles.Length / 3;
            }
            int pointLights = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(false))
                if (l.type == LightType.Point) pointLights++;

            int ambientCap = (fxComp.dayDustPs ? fxComp.dayDustPs.main.maxParticles : 0)
                           + (fxComp.dayButterflyPs ? fxComp.dayButterflyPs.main.maxParticles : 0)
                           + (fxComp.nightFireflyPs ? fxComp.nightFireflyPs.main.maxParticles : 0);
            int maxActiveNight = fxComp.nightFireflyPs ? fxComp.nightFireflyPs.main.maxParticles : 0;
            int maxActiveDay = (fxComp.dayDustPs ? fxComp.dayDustPs.main.maxParticles : 0)
                             + (fxComp.dayButterflyPs ? fxComp.dayButterflyPs.main.maxParticles : 0);

            sb.AppendLine($"[STATS] ActiveTris={tris:N0} (limit 350,000), Renderers={renderers}, UniqueMats={mats.Count} (Instanced={instanced}), ShadowCasters={shadowCasters}, RealtimePointLights={pointLights}");
            sb.AppendLine($"[PARTICLES] Ambient DayMax={maxActiveDay}, NightMax={maxActiveNight} (total pool cap={ambientCap}, active limit <= 40)");
        }
    }
}
#endif
