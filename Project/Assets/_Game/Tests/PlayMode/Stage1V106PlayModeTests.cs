#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CozyMowRanch.Tests
{
    public partial class Stage1V106PlayModeTests
    {
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        static Type Game(string key) => Assembly.Load("Assembly-CSharp").GetType("CozyMowRanch." + key, true);
        static object Read(object o, string key) =>
            o.GetType().GetField(key, Flags)?.GetValue(o) ?? o.GetType().GetProperty(key, Flags)?.GetValue(o);
        static object Call(object o, string key, params object[] args) => o.GetType().GetMethod(key, Flags).Invoke(o, args);
        static void Put(object o, string key, object value) => o.GetType().GetField(key, Flags).SetValue(o, value);
        static void Move(object gm, Vector3 position) => gm.GetType().GetProperty("PlayerPos", Flags).SetValue(gm, position);
        static FieldInfo Isolation => Game("RanchSaveSystem").GetField("isolatedRun", BindingFlags.Static | BindingFlags.NonPublic);

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            var scene = SceneManager.GetSceneByName("Stage1_Ranch");
            if (scene.isLoaded)
            {
                SceneManager.CreateScene("EmptyAfterRanch");
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            Game("RanchSaveSystem").GetField("isolatedAuto", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
            Isolation.SetValue(null, false);
        }

        [UnityTest]
        public IEnumerator BuildCoopAndBridge()
        {
            Isolation.SetValue(null, true);
            yield return SceneManager.LoadSceneAsync("Stage1_Ranch", LoadSceneMode.Single);
            yield return null;
            object gm = UnityEngine.Object.FindObjectOfType(Game("RanchGameManager"));
            var game = Read(gm, "V10");
            var bag = (int[])Read(game, "Bag");
            bag[0] = 3;
            Call(game, "Tick", 0.05f, false);
            Assert.AreEqual(0, bag[0]);
            Assert.AreEqual(3, Read(game, "_storedWheat"));
            // Supply materials here to isolate the construction state machine from production times.
            gm.GetType().GetProperty("Gold", Flags).SetValue(gm, 3500);
            foreach (string id in new[] { "plot_chicken_pen", "plot_sawmill", "plot_canteen_lv1",
                "plot_blacksmith_food", "plot_quarry_clay", "plot_kiln_smelter", "plot_bridge_left" })
            {
                object zone = null;
                foreach (var z in (IList)Read(game, "PlotZones"))
                    if ((string)Read(z, "plotId") == id) zone = z;
                Assert.NotNull(zone, id);
                if (id == "plot_quarry_clay")
                {
                    foreach (string tool in new[] { "PickLevel", "AxeLevel", "MowerLevel" })
                        game.GetType().GetProperty(tool, Flags).SetValue(game, 2);
                }
                foreach (GameObject obstacle in (IList)Read(zone, "boundObstacles"))
                {
                    for (int i = 0; i < 15 && obstacle.activeSelf; i++)
                        Call(zone, "TickRuntime", 0.35f, obstacle.transform.position, game, gm, null);
                }
                Assert.AreEqual("ReadyToPay", Read(zone, "stage").ToString(), id);
                Vector3 pos = (Vector3)Read(zone, "RingWorldPos");
                if (id == "plot_bridge_left")
                {
                    Assert.AreEqual(105f, Read(zone, "buildDurationSeconds"));
                    Assert.AreEqual(2, ((IList)Read(zone, "materialCosts")).Count);
                }
                foreach (var cost in (IList)Read(zone, "materialCosts"))
                    bag[Convert.ToInt32(Read(cost, "resource"))] = (int)Read(cost, "required");
                for (int i = 0; i < 80 && Read(zone, "stage").ToString() == "ReadyToPay"; i++)
                    Call(zone, "TickRuntime", 0.25f, pos, game, gm, null);
                Assert.AreEqual("Constructing", Read(zone, "stage").ToString(), id);
                Call(zone, "TickRuntime", 110f, pos, game, gm, null);
                Assert.IsTrue((bool)Call(game, "IsPlotZoneCompleted", id), id);
                if (id == "plot_chicken_pen")
                {
                    var pen = ((IList)Read(game, "Pens"))[0];
                    Move(gm, (Vector3)Read(pen, "troughPos"));
                    Call(game, "UpdateFeederInteractions", 0.1f);
                    Call(game, "SettlePendingTransfers");
                    Assert.AreEqual(2, Read(game, "_storedWheat"));
                    Assert.IsTrue((bool)Read(game, "_chickenFed"));
                }
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-waterReview") >= 0)
            {
                yield return new WaitForSeconds(1.1f);
                yield return ReviewWater(Read(gm,"Bindings"));
            }
        }

        [UnityTest]
        public IEnumerator OpeningAndResume()
        {
            Isolation.SetValue(null, true);
            yield return SceneManager.LoadSceneAsync("Stage1_Ranch", LoadSceneMode.Single);
            yield return null;
            object gm = UnityEngine.Object.FindObjectOfType(Game("RanchGameManager"));
            var game = Read(gm, "V10");
            if (System.Array.IndexOf(Environment.GetCommandLineArgs(), "-ranchPreview") >= 0 &&
                SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                var cam = Camera.main;
                var rt = RenderTexture.GetTemporary(720, 1280, 24);
                var tex = new Texture2D(720, 1280, TextureFormat.RGB24, false);
                var old = cam.targetTexture;
                var active = RenderTexture.active;
                try
                {
                    cam.targetTexture = rt;
                    cam.aspect = 9f / 16f;
                    var follow = cam.GetComponent("CozyCameraFollow");
                    Put(follow, "_snapToTarget", true);
                    Call(follow, "LateUpdate");
                    var grass = Read(Read(gm, "Bindings"), "grassSystem");
                    Call(grass, "DrawAllBatches", cam);
                    cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, 720, 1280), 0, 0);
                    tex.Apply();
                    const string folder = "../verification/V106/";
                    System.IO.Directory.CreateDirectory(folder);
                    System.IO.File.WriteAllBytes(folder + "Opening.png", tex.EncodeToPNG());
                }
                finally
                {
                    cam.targetTexture = old;
                    cam.ResetAspect();
                    RenderTexture.active = active;
                    RenderTexture.ReleaseTemporary(rt);
                    UnityEngine.Object.Destroy(tex);
                }
            }
            Assert.AreEqual(20, ((IList)Read(game, "PlotZones")).Count);
            Assert.AreEqual(2, Call(game, "CountClearableTomatoBeds"));
            Assert.IsFalse((bool)Call(game, "IsPenUnlocked", "Chicken"));
            Assert.AreEqual("割草", Read(game, "CurrentStep"));
            Assert.AreEqual(-41.1f, ((Vector3)Read(gm, "PlayerPos")).z, 0.25f);
            Assert.IsFalse((bool)Call(game, "CanProduceResource", 39));
            Call(game, "SpawnCustomer");
            var first = ((IList)Read(game, "Customers"))[0];
            Assert.AreEqual(37, Read(first, "wantResource"));
            Assert.AreEqual(1, Read(first, "wantQty"));

            int[] bag = (int[])Read(game, "Bag");
            Move(gm, new Vector3(-3.1f, 0f, -41.6f));
            for (int i = 0; i < 20; i++) Call(game, "Tick", 0.08f, false);
            Assert.GreaterOrEqual(bag[36], 2);
            Move(gm, (Vector3)Read(game, "HayBalerPosition"));
            for (int i = 0; i < 35; i++) Call(game, "Tick", 0.08f, false);
            Assert.GreaterOrEqual(bag[37], 1);
            Call(game, "StockShelfFromBag", 0);
            for (int i = 0; i < 130; i++) Call(game, "TickCustomers", 0.08f);
            Call(game, "SettlePendingTransfers");
            Assert.IsTrue((bool)Read(game, "_firstSale"));
            Assert.Greater((int)Read(game, "PendingShopCash"), 0);

            var beds = (IList)Read(game, "TomatoBeds");
            foreach (int n in new[] { 3, 7, 3, 7, 3, 7 })
            {
                Move(gm, (Vector3)Read(beds[n], "worldPos"));
                for (int i = 0; i < 14; i++) Call(game, "TickTomatoField", 0.1f, false);
            }
            for (int i = 0; i < 140; i++) Call(game, "TickTomatoField", 0.1f, false);
            Assert.AreEqual(12, Call(game, "CountUncollectedTomatoDrops"));
            Put(game, "_hayBalerInput", 5);
            Put(game, "_hayBalerOutput", 3);
            Put(game, "_hayBalerTimer", 1.25f);
            Put(game, "_rescueNpcCarried", 2);
            Put(game, "_tomatoNpcRescued", true);
            Call(gm, "OnApplicationPause", true);
            var saved = Game("RanchSaveSystem").GetMethod("LoadAuto").Invoke(null, null);
            Call(game, "Initialize", Read(saved, "v10"));
            Assert.AreEqual(12, Call(game, "CountUncollectedTomatoDrops"));
            Assert.AreEqual(2, Read(game, "TomatoNpcCarried"));
            Assert.AreEqual(5, Read(game, "HayBalerInput"));
            Assert.AreEqual(3, Read(game, "HayBalerOutput"));
            Assert.AreEqual(1.25f, Read(game, "HayBalerTimer"));

            beds = (IList)Read(game, "TomatoBeds");
            foreach (int n in new[] { 3, 7 })
            {
                Move(gm, (Vector3)Read(beds[n], "worldPos"));
                Call(game, "TickGroundCropDrops", 0.5f, false);
                Call(game, "SettlePendingTransfers");
            }
            Assert.AreEqual(12, bag[38]);
            Assert.AreEqual(0, Call(game, "CountUncollectedTomatoDrops"));
            Move(gm, (Vector3)Read(game, "TomatoJuicerPosition"));
            for (int i = 0; i < 115; i++)
            {
                Call(game, "TickTomatoJuicer", 0.1f, false);
                Call(game, "TickFlights", 0.1f);
            }
            Call(game, "SettlePendingTransfers");
            Assert.IsTrue((bool)Read(game, "_tomatoExpansion"));
            Assert.AreEqual(6, bag[39]);
            Call(game, "StockShelfFromBag", 1);
            Assert.AreEqual(3, bag[39]);
            Call(game, "SpawnCustomer");
            Call(game, "SpawnCustomer");
            foreach (var c in (IList)Read(game, "Customers")) Put(c, "shelfId", 0);
            for (int i = 0; i < 160; i++) Call(game, "TickCustomers", 0.08f);
            var shelf = ((IList)Read(game, "Shelves"))[1];
            Assert.AreEqual(0, ((int[])Read(shelf, "items"))[39]);
            Call(game, "SettlePendingTransfers");
            Move(gm, ((Transform)Read(Read(game, "Nodes"), "CashZone")).position);
            Call(game, "UpdateCashCollection");
            Call(game, "SettlePendingTransfers");
            Move(gm, (Vector3)Read(game, "ScytheNpcPosition"));
            Call(game, "TickScytheUpgradeNpc", 0.8f, false);
            Assert.AreEqual(2, Read(game, "MowerLevel"));
            Assert.AreEqual(0, bag[39]);
            Assert.AreEqual(2, Call(game, "CountClearableTomatoBeds"));

            game.GetType().GetProperty("PickLevel", Flags).SetValue(game, 2);
            Assert.AreEqual(6, Call(game, "CountClearableTomatoBeds"));
            for (int i = 0; i < 250; i++) Call(game, "TickRescuableTomatoNpc", 0.1f, false);
            Assert.AreEqual(2, Read(game, "TomatoJuicerInput"));
            Assert.AreEqual(0, Read(game, "TomatoNpcCarried"));

            bag[36] = (int)Read(game, "BagCapacity") - 1;
            Call(game, "SpawnGroundCropDrop", Read(gm, "PlayerPos"), 38, 5, 0f, true);
            Call(game, "TickGroundCropDrops", 0.5f, false);
            Call(game, "SettlePendingTransfers");
            Assert.AreEqual(1, bag[38]);
            Assert.AreEqual(4, Call(game, "CountUncollectedTomatoDrops"));
        }
    }
}
#endif
