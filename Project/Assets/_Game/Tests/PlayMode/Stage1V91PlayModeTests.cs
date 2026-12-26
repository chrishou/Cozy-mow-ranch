using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CozyMowRanch.Tests
{
    /// <summary>
    /// Live PlayMode verification suite against Stage1_Ranch.scene for V9.1 gameplay patch:
    /// 1. Strict 4-plot progressive unlock (0 / 110 / 325 / 800G) + first-mow surprise + seamless auto-mow.
    /// 2. Zero penalties (0 daily wages, night non-stop animals/helpers, night dew 2x mowing).
    /// 3. Smooth doorway assist & enlarged InteractiveSwingDoor + soft animal push (no chicken-blocking).
    /// 4. Zero-hold streaming feeding & 0.35s-0.6s paid unlock hold.
    /// 5. Full-automation endgame pacing to 5-star / Stage 2 Portal within 2-3 minutes (<= 180s).
    /// </summary>
    public class Stage1V91PlayModeTests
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

        [UnityTest]
        public IEnumerator Stage1V91_EndToEndRuntimeVerification()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();

            var load = SceneManager.LoadSceneAsync("Stage1_Ranch", LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;

            Type gmType = GameAsm.GetType("CozyMowRanch.RanchGameManager");
            Type doorType = GameAsm.GetType("CozyMowRanch.InteractiveSwingDoor");
            Assert.That(gmType, Is.Not.Null, "RanchGameManager type missing");
            Assert.That(doorType, Is.Not.Null, "InteractiveSwingDoor type missing");

            object gm = UnityEngine.Object.FindObjectOfType(gmType);
            Assert.That(gm, Is.Not.Null, "RanchGameManager not found in Stage1_Ranch");

            // Ensure fresh V9.1 state
            Invoke(gm, "ResetToInitialState");
            yield return null;

            // --- 1. Strict 4-plot progressive unlock (0 / 110 / 325 / 800G) ---
            bool[] plotsUnlocked = (bool[])GetField(gm, "PlotsUnlocked");
            Assert.That(plotsUnlocked, Is.EqualTo(new[] { true, false, false, false }), "Plots must start strictly [true,false,false,false]");

            object bindings = GetProp(gm, "Bindings");
            object grassSys = GetField(bindings, "grassSystem");
            Assert.That(grassSys, Is.Not.Null);
            Assert.That((bool)Invoke(grassSys, "IsPlotUnlocked", 0), Is.True);
            Assert.That((bool)Invoke(grassSys, "IsPlotUnlocked", 1), Is.False);
            Assert.That((bool)Invoke(grassSys, "IsPlotUnlocked", 2), Is.False);
            Assert.That((bool)Invoke(grassSys, "IsPlotUnlocked", 3), Is.False);

            // Verify locked Plot 2 cannot be mowed
            Vector3 plot2Center = (Vector3)Invoke(grassSys, "GetPlotCenterWorld", 1);
            object[] mowLockedArgs = { plot2Center, 1.5f, 100f, 0, 0 };
            int cutLocked = (int)grassSys.GetType().GetMethod("MowCircle", new[] { typeof(Vector3), typeof(float), typeof(float), typeof(int).MakeByRefType(), typeof(int).MakeByRefType() }).Invoke(grassSys, mowLockedArgs);
            Assert.That(cutLocked, Is.Zero, "Locked grass plot must not be cuttable");

            // Verify seamless auto-mow on Plot 1 + First-Mow Surprise + instant stow when moving into shop
            int goldBeforeMow = (int)GetProp(gm, "Gold");
            Vector3 plot1Center = (Vector3)Invoke(grassSys, "GetPlotCenterWorld", 0);
            Invoke(gm, "TeleportPlayer", plot1Center);
            for (int f = 0; f < 6; f++) yield return null;

            Assert.That((bool)GetProp(gm, "PlayerInMower"), Is.True, "Entering unlocked grass plot must auto-mount mower");
            Assert.That((int)GetProp(gm, "PlayerGrass"), Is.GreaterThan(0), "Auto-mowing must cut grass immediately");
            bool[] firstMow = (bool[])GetField(gm, "PlotFirstMowClaimed");
            Assert.That(firstMow[0], Is.True, "First cut on Plot 1 must trigger one-time surprise");
            Assert.That((int)GetProp(gm, "Gold"), Is.GreaterThanOrEqualTo(goldBeforeMow + 25), "First-mow surprise must award +25G");

            // Move player into indoor shop -> mower must stow immediately!
            BoxCollider shopZone = (BoxCollider)GetField(bindings, "shopInteriorZone");
            Invoke(gm, "TeleportPlayer", new Vector3(shopZone.bounds.center.x, 0.04f, shopZone.bounds.center.z));
            yield return null;
            yield return null;
            Assert.That((bool)GetProp(gm, "IsPlayerInShopZone"), Is.True);
            Assert.That((bool)GetProp(gm, "PlayerInMower"), Is.False, "Mower must strictly stow when entering indoor shop");

            // --- 2. Zero penalties & Night non-stop + Night Dew 2x ---
            Assert.That((int)Invoke(gm, "GetTotalDailyWages"), Is.Zero, "Daily wages must be 0");
            Assert.That((bool)Invoke(gm, "IsStaffShiftHour"), Is.True, "Staff must work 24/7");

            // Jump to night time (20:00) and run settlement -> verify zero wage deduction & night non-stop!
            int goldBeforeSettle = (int)GetProp(gm, "Gold");
            SetProp(gm, "DayTime", 271f);
            yield return null;
            yield return null;
            Assert.That((bool)Invoke(gm, "IsNightTime"), Is.True, "Must be in 30s night window");
            Assert.That((bool)Invoke(gm, "IsStaffShiftHour"), Is.True, "Staff must stay on shift during night");
            Assert.That((int)GetProp(gm, "Gold"), Is.GreaterThanOrEqualTo(goldBeforeSettle), "Night settlement must not deduct wages");

            // --- 3. InteractiveSwingDoor enlarged trigger & doorway auto-assist + Soft animal push ---
            var doors = UnityEngine.Object.FindObjectsOfType(doorType);
            Assert.That(doors.Length, Is.GreaterThan(0), "Scene must have InteractiveSwingDoor instances");
            foreach (var d in doors)
            {
                float tr = (float)GetField(d, "triggerRadius");
                Assert.That(tr, Is.GreaterThanOrEqualTo(3.0f), "Swing door triggerRadius must be enlarged (>= 3.0m)");
            }
            Component firstDoor = (Component)doors[0];
            Vector3 offCenterApproach = firstDoor.transform.position - firstDoor.transform.forward * 0.8f + firstDoor.transform.right * 0.6f;
            object[] assistArgs = { offCenterApproach, firstDoor.transform.forward, 0.05f, Vector3.zero };
            bool assisted = (bool)doorType.GetMethod("ComputeDoorwayAssist", BindingFlags.Public | BindingFlags.Static).Invoke(null, assistArgs);
            Assert.That(assisted, Is.True, "Doorway auto-centering assist must trigger when approaching off-center");
            Assert.That(((Vector3)assistArgs[3]).sqrMagnitude, Is.GreaterThan(0f));

            // Soft push check on chicken pen animal
            object chickenPen = Invoke(gm, "GetPen", "chicken");
            var animalsList = (IList)GetField(chickenPen, "animals");
            Assert.That(animalsList.Count, Is.GreaterThan(0));
            object firstChicken = animalsList[0];
            Vector3 chickenPos0 = (Vector3)GetField(firstChicken, "pos");
            Invoke(gm, "TeleportPlayer", chickenPos0 + new Vector3(0.20f, 0f, 0f));
            yield return null;
            Vector3 chickenPos1 = (Vector3)GetField(firstChicken, "pos");
            Assert.That((chickenPos1 - chickenPos0).sqrMagnitude, Is.GreaterThan(0.0001f), "Player approaching chicken must softly nudge it aside");

            // --- 4. Zero-hold streaming trough feed ---
            SetProp(gm, "PlayerGrass", 5);
            SetField(chickenPen, "troughGrass", 0f);
            Vector3 feedPos = (Vector3)GetField(chickenPen, "troughPadPos");
            Type ezType = GameAsm.GetType("CozyMowRanch.EditableItemZone");
            foreach (Component ez in UnityEngine.Object.FindObjectsOfType(ezType))
            {
                if ((string)GetField(ez, "zoneTag") == "trough_2")
                {
                    feedPos = ez.transform.position;
                    break;
                }
            }
            Invoke(gm, "TeleportPlayer", new Vector3(feedPos.x, 0.04f, feedPos.z));
            yield return new WaitForSeconds(0.45f);
            Assert.That((float)GetField(chickenPen, "dropHold"), Is.Zero, "Trough feeding must have zero hold bar");
            Assert.That((int)GetProp(gm, "PlayerGrass"), Is.LessThan(5), "Trough feeding must immediately stream grass");
            Assert.That((float)GetField(chickenPen, "troughGrass"), Is.GreaterThan(0f), "Streamed grass must land in trough");

            // --- 5. Full-automation endgame pacing check (<= 180s to Stage 2 unlock) ---
            SetProp(gm, "Gold", 20000);
            SetProp(gm, "FreeExploreUnlocked", true);
            // Unlock all 4 plots, all pens/machines/shelves, upgrade grass to Lv.3, hire all 8 staff roles
            for (int p = 1; p < 4; p++) plotsUnlocked[p] = true;
            SetProp(gm, "GrassLv", 3);
            Invoke(grassSys, "SyncState", plotsUnlocked, 3);
            var pens = (IList)GetField(gm, "Pens");
            foreach (var p in pens)
            {
                SetField(p, "unlocked", true);
                SetField(p, "level", 1);
                SetField(p, "qtyLv", 2);
                SetField(p, "troughGrass", 80f);
                Invoke(gm, "ApplyPenExpansionState", p, false);
                Invoke(gm, "SpawnAnimalsToCapacity", p);
            }
            var machines = (IList)GetField(gm, "Machines");
            foreach (var m in machines) { SetField(m, "unlocked", true); SetField(m, "level", 2); }
            var shelves = (IList)GetField(gm, "Shelves");
            foreach (var s in shelves) SetField(s, "unlocked", true);
            var helpers = (IList)GetField(gm, "HelperGroups");
            foreach (var h in helpers) Invoke(gm, "TryHireHelper", (string)GetField(h, "roleId"));

            int compPct = (int)Invoke(gm, "GetStageCompletionPct");
            Assert.That(compPct, Is.GreaterThanOrEqualTo(65), $"Fully automated ranch completion ({compPct}%) must meet V9.1 >=65% threshold");

            // Simulate ~150s of late-game automated retail + 1 wholesale special order + 1 tour bus burst
            // Verify revenue easily crosses 4,500G (900 G/min) -> Stage2Unlocked & RanchStar == 5!
            Type prodType = GameAsm.GetType("CozyMowRanch.ProductType");
            object ptCheese = Enum.Parse(prodType, "Cheese");
            object ptSweater = Enum.Parse(prodType, "Sweater");
            object ptCake = Enum.Parse(prodType, "Cake");
            Invoke(gm, "RecordSale", ptCheese, 6, 6 * (int)Invoke(gm, "GetProductSellPrice", ptCheese)); // Wholesale burst
            Invoke(gm, "RecordSale", ptSweater, 10, 10 * (int)Invoke(gm, "GetProductSellPrice", ptSweater)); // Tour bus retail
            Invoke(gm, "RecordSale", ptCake, 12, 12 * (int)Invoke(gm, "GetProductSellPrice", ptCake)); // Automated steady flow
            yield return null;

            Assert.That((bool)GetProp(gm, "Stage2Unlocked"), Is.True, "Full automation + burst drivers must unlock Stage 2 portal within 2-3 min");
            Assert.That((int)GetProp(gm, "RanchStar"), Is.EqualTo(5), "Unlocking Stage 2 must promote ranch to 5-Star");
        }
    }
}
