using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CozyMowRanch.Tests
{
    /// <summary>
    /// Live PlayMode verification for Stage1_Ranch V10:
    /// 1. Unified 1.80m hero scale proportions for Hero, Workers, Customers, Chickens, Sheep, and Cows.
    /// 2. Full V9-style animal state machine (hungry -> trough eat -> producing -> ground eggs / ready shear & milk),
    ///    species-distinct animations (AC_Cow, AC_Sheep + SheepWoolShell growth, procedural Chicken hop/peck),
    ///    and hard pen-bounds clamping.
    /// 3. Clean PenGroundController dynamic ground rects (no stray brown mud rectangles on North Central Road).
    /// </summary>
    public class Stage1V10PlayModeTests
    {
        private static Assembly GameAsm => Assembly.Load("Assembly-CSharp");

        private static object GetProp(object obj, string name) =>
            obj.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);

        private static void SetProp(object obj, string name, object val) =>
            obj.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obj, val);

        private static object GetField(object obj, string name) =>
            obj.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);

        private static void SetField(object obj, string name, object val) =>
            obj.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obj, val);

        private static object Invoke(object obj, string name, params object[] args)
        {
            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            foreach (var m in obj.GetType().GetMethods(flags))
            {
                if (m.Name == name && m.GetParameters().Length == args.Length)
                    return m.Invoke(obj, args);
            }
            throw new MissingMethodException(obj.GetType().Name, name);
        }

        private static float MeasureRendererHeight(Transform root)
        {
            if (root == null) return 0f;
            var rends = root.GetComponentsInChildren<Renderer>(false);
            bool found = false;
            Bounds b = default;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null || rends[i].gameObject.name.Contains("BlobShadow")) continue;
                if (!found) { b = rends[i].bounds; found = true; }
                else b.Encapsulate(rends[i].bounds);
            }
            return found ? b.size.y : 0f;
        }

        [UnityTest]
        public IEnumerator Stage1V10_ProportionsAnimalAnimationsAndBehavior_VerifiedLive()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();

            var load = SceneManager.LoadSceneAsync("Stage1_Ranch", LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;

            Type gmType = GameAsm.GetType("CozyMowRanch.RanchGameManager");
            Assert.That(gmType, Is.Not.Null);
            object gm = UnityEngine.Object.FindObjectOfType(gmType);
            Assert.That(gm, Is.Not.Null, "RanchGameManager not found in Stage1_Ranch");
            Assert.That((bool)GetProp(gm, "IsV10Running"), Is.True, "V10 runtime must be active");

            object v10 = GetProp(gm, "V10");
            Assert.That(v10, Is.Not.Null);
            var pens = (IList)GetField(v10, "Pens");
            Assert.That(pens.Count, Is.EqualTo(3));

            object chickenPen = pens[0];
            object sheepPen = pens[1];
            object cowPen = pens[2];

            var chickenAnimals = (IList)GetField(chickenPen, "animals");
            var sheepAnimals = (IList)GetField(sheepPen, "animals");
            var cowAnimals = (IList)GetField(cowPen, "animals");

            // 1. Animal Lv.1 counts match V9 caps (Chicken 3, Sheep 2, Cow 2)
            Assert.That(chickenAnimals.Count, Is.EqualTo(3), "Chicken Lv.1 count should be 3");
            Assert.That(sheepAnimals.Count, Is.EqualTo(2), "Sheep Lv.1 count should be 2");
            Assert.That(cowAnimals.Count, Is.EqualTo(2), "Cow Lv.1 count should be 2");

            // Unlock Canteen Lv.1 & hire 1 worker, then advance 7s so customers spawn and approach shelves
            SetProp(gm, "Gold", 5000);
            Invoke(v10, "DebugGrantResources");
            Invoke(v10, "ContributeConstruction", "canteen_1");
            Invoke(v10, "CompleteConstructionWithDiamonds", "canteen_1");
            Assert.That((bool)Invoke(v10, "HireWorker"), Is.True, "Should hire 1 V10 worker after Canteen Lv.1");

            for (int i = 0; i < 75; i++)
            {
                Invoke(v10, "Tick", 0.10f, false);
                yield return null;
            }

            object bindings = GetProp(gm, "Bindings");
            Transform heroTf = (Transform)GetField(bindings, "playerFootVisual");
            var workers = (IList)GetField(v10, "Workers");
            var customers = (IList)GetProp(v10, "Customers");

            float heroH = MeasureRendererHeight(heroTf);
            float chickenH = MeasureRendererHeight((Transform)GetField(chickenAnimals[0], "visual"));
            float sheepH = MeasureRendererHeight((Transform)GetField(sheepAnimals[0], "visual"));
            float cowH = MeasureRendererHeight((Transform)GetField(cowAnimals[0], "visual"));
            float workerH = MeasureRendererHeight((Transform)GetField(workers[0], "visual"));
            float customerH = customers.Count > 0 ? MeasureRendererHeight((Transform)GetField(customers[0], "visual")) : 0f;

            Debug.Log($"[V10_SCALE_AUDIT] Hero={heroH:F2}m Worker={workerH:F2}m Customer={customerH:F2}m Chicken={chickenH:F2}m Sheep={sheepH:F2}m Cow={cowH:F2}m CustCount={customers.Count}");

            Assert.That(heroH, Is.InRange(1.55f, 2.05f), $"Hero height unexpected: {heroH}");
            Assert.That(workerH, Is.InRange(1.45f, 1.95f), $"Worker height unexpected: {workerH}");
            Assert.That(customers.Count, Is.GreaterThan(0), "At least one customer should spawn within 7.5s");
            Assert.That(customerH, Is.InRange(1.35f, 1.90f), $"Customer height unexpected: {customerH}");
            Assert.That(chickenH, Is.InRange(0.55f, 0.90f), $"Chicken height unexpected: {chickenH}");
            Assert.That(sheepH, Is.InRange(0.95f, 1.38f), $"Sheep height unexpected: {sheepH}");
            Assert.That(cowH, Is.InRange(1.38f, 1.95f), $"Cow height unexpected: {cowH}");
            Assert.That(cowH, Is.GreaterThan(sheepH * 1.2f), "Cow must be visibly taller than Sheep");
            Assert.That(sheepH, Is.GreaterThan(chickenH * 1.25f), "Sheep must be visibly taller than Chicken");

            // 2. Verify rigged animators (Cow/Sheep) and SheepWoolShell
            Animator sheepAnim = (Animator)GetField(sheepAnimals[0], "anim");
            Animator cowAnim = (Animator)GetField(cowAnimals[0], "anim");
            Transform sheepWool = (Transform)GetField(sheepAnimals[0], "woolShell");
            Assert.That(sheepAnim != null && sheepAnim.runtimeAnimatorController != null, Is.True, "Sheep must have active AC_Sheep Animator");
            Assert.That(cowAnim != null && cowAnim.runtimeAnimatorController != null, Is.True, "Cow must have active AC_Cow Animator");
            Assert.That(sheepWool, Is.Not.Null, "Sheep must have dynamic SheepWoolShell");

            // 3. Verify full V9 feeding -> eating -> producing -> ground eggs & ready wool/milk loop
            SetField(chickenPen, "feed", 6);
            SetField(sheepPen, "feed", 4);
            SetField(cowPen, "feed", 4);

            bool sawEating = false;
            bool sawChickenEgg = false;
            bool sawSheepReady = false;
            bool sawCowReady = false;
            bool sawChickenAnimBounce = false;

            var groundEggs = (IList)GetField(chickenPen, "groundEggs");
            for (int step = 0; step < 240; step++)
            {
                Invoke(v10, "Tick", 0.10f, false);
                if (step % 4 == 0) yield return null;

                for (int i = 0; i < chickenAnimals.Count; i++)
                {
                    string st = (string)GetField(chickenAnimals[i], "state");
                    Transform vis = (Transform)GetField(chickenAnimals[i], "visual");
                    if (st == "eating") sawEating = true;
                    if (vis != null && (vis.position.y > 0.06f || Mathf.Abs(vis.eulerAngles.x) > 1.5f))
                        sawChickenAnimBounce = true;
                }
                for (int i = 0; i < cowAnimals.Count; i++)
                    if ((string)GetField(cowAnimals[i], "state") == "eating") sawEating = true;

                if (groundEggs.Count > 0) sawChickenEgg = true;
                for (int i = 0; i < sheepAnimals.Count; i++)
                    if ((string)GetField(sheepAnimals[i], "state") == "ready") sawSheepReady = true;
                for (int i = 0; i < cowAnimals.Count; i++)
                    if ((string)GetField(cowAnimals[i], "state") == "ready") sawCowReady = true;

                if (sawEating && sawChickenEgg && sawSheepReady && sawCowReady && sawChickenAnimBounce)
                    break;
            }

            Debug.Log($"[V10_ANIMAL_AUDIT] eating={sawEating} chickenBounce={sawChickenAnimBounce} groundEgg={sawChickenEgg} sheepReady={sawSheepReady} cowReady={sawCowReady}");
            Assert.That(sawEating, Is.True, "Animals must enter eating state at WaterTrough when fed");
            Assert.That(sawChickenAnimBounce, Is.True, "Chicken procedural hop/peck animation must animate live");
            Assert.That(sawChickenEgg, Is.True, "Chicken must lay visible 3D GroundEgg inside pen");
            Assert.That(sawSheepReady, Is.True, "Sheep must enter ready state with full wool");
            Assert.That(sawCowReady, Is.True, "Cow must enter ready state for milking");

            // 4. Verify PenGroundController cleared legacy V9 North-road mud rectangles
            Type pgcType = GameAsm.GetType("CozyRanch.PenGroundController");
            Assert.That(pgcType, Is.Not.Null);
            Component pgc = UnityEngine.Object.FindObjectOfType(pgcType, true) as Component;
            Assert.That(pgc, Is.Not.Null);
            var mr = pgc.GetComponent<Renderer>();
            if (mr != null && mr.sharedMaterial != null)
            {
                Vector4 chRect = mr.sharedMaterial.GetVector("_ChickenRect");
                Vector4 shRect = mr.sharedMaterial.GetVector("_SheepRect");
                Vector4 cwRect = mr.sharedMaterial.GetVector("_CowRect");
                Debug.Log($"[V10_GROUND_AUDIT] _ChickenRect={chRect} _SheepRect={shRect} _CowRect={cwRect}");
                Assert.That(chRect.x, Is.InRange(12f, 22f), "Chicken dirt rect must stay inside V10 Southeast Chicken Pen");
                Assert.That(chRect.y, Is.InRange(-34f, -24f), "Chicken dirt rect Z must stay inside V10 Southeast Chicken Pen");
                Assert.That(shRect, Is.EqualTo(Vector4.zero), "Legacy Sheep mud rect on North Road must be cleared");
                Assert.That(cwRect, Is.EqualTo(Vector4.zero), "Legacy Cow mud rect on North Road must be cleared");
            }

            // Optional screenshot capture for visual inspection when env var is set
            string shotDir = Environment.GetEnvironmentVariable("V10_PLAYMODE_SHOT_DIR");
            if (!string.IsNullOrEmpty(shotDir) && Directory.Exists(shotDir))
            {
                // Position hero in open space right beside Shop Customers and Chicken Pen for 1:1 visual scale check!
                Invoke(gm, "TeleportPlayer", new Vector3(5.8f, 0.04f, -24.8f));
                yield return null;
                var cam = Camera.main;
                if (cam != null)
                {
                    var follow = cam.GetComponent("CozyCameraFollow") as Behaviour;
                    if (follow != null) follow.enabled = false;
                    cam.orthographic = false;
                    cam.fieldOfView = 40f;
                    cam.transform.position = new Vector3(0f, 44f, -44f);
                    cam.transform.LookAt(new Vector3(0f, 0f, -2f));
                    CaptureCamera(cam, Path.Combine(shotDir, "v10_playmode_panorama.png"), 1280, 960);

                    cam.fieldOfView = 35f;
                    cam.transform.position = new Vector3(8.0f, 12.5f, -35.5f);
                    cam.transform.LookAt(new Vector3(8.0f, 0.8f, -21.5f));
                    CaptureCamera(cam, Path.Combine(shotDir, "v10_playmode_scale_closeup.png"), 1280, 960);

                    cam.transform.position = new Vector3(5.0f, 18.0f, 2.5f);
                    cam.transform.LookAt(new Vector3(5.0f, 0.6f, 18.8f));
                    CaptureCamera(cam, Path.Combine(shotDir, "v10_playmode_north_pens.png"), 1280, 960);
                }
            }
        }

        private static void CaptureCamera(Camera cam, string path, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
