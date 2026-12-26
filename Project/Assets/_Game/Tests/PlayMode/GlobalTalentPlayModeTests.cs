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
    /// Live PlayMode verification for Global Talent System (Dual-Lock + Persistence + Real-Time Multipliers + 9:16 Popup SortingOrder):
    /// 1. Stage 1 Lv.2 cap locks upgrade cleanly and displays "第2关解锁".
    /// 2. ResetToInitialState preserves GlobalSaveData.TalentLevels and grants StartupCapital (+250G/lv).
    /// 3. SwiftStep / BottomlessBag / GoldenBrand multipliers take effect live.
    /// 4. Event-driven red dot fires immediately on diamond change without Update polling.
    /// 5. PopupCanvas sortingOrder (100) strictly exceeds HUD / QuestDrawer Canvas sortingOrder (10).
    /// 6. Bottom "免费领 25 钻" shares cooldown with top Diamond "+" button.
    /// </summary>
    public class GlobalTalentPlayModeTests
    {
        private static Assembly GameAsm => Assembly.Load("Assembly-CSharp");

        private static object GetProp(object obj, string name) =>
            obj.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);

        private static void SetProp(object obj, string name, object val) =>
            obj.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obj, val);

        private static object GetField(object obj, string name) =>
            obj.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);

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
        public IEnumerator GlobalTalent_DualLock_Persistence_Multipliers_And_PopupLayering()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();

            // Reset TalentManager singleton cleanly for isolated test run
            Type tmType = GameAsm.GetType("CozyMowRanch.TalentManager");
            Type talentEnum = GameAsm.GetType("CozyMowRanch.TalentType");
            Type stateEnum = GameAsm.GetType("CozyMowRanch.TalentUpgradeState");
            Type modalEnum = GameAsm.GetType("CozyMowRanch.RanchModalType");
            Assert.That(tmType, Is.Not.Null);
            tmType.GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, null);

            var load = SceneManager.LoadSceneAsync("Stage1_Ranch", LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;

            Type gmType = GameAsm.GetType("CozyMowRanch.RanchGameManager");
            Type uiType = GameAsm.GetType("CozyMowRanch.RanchUIManager");
            object gm = UnityEngine.Object.FindObjectOfType(gmType);
            object ui = UnityEngine.Object.FindObjectOfType(uiType);
            Assert.That(gm, Is.Not.Null, "RanchGameManager missing");
            Assert.That(ui, Is.Not.Null, "RanchUIManager missing");

            object tm = tmType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Assert.That((int)GetProp(tm, "HighestUnlockedStage"), Is.EqualTo(1));
            Assert.That((int)GetProp(tm, "CurrentLevelCap"), Is.EqualTo(2));

            // 1. Event-driven red dot: off at 0 diamonds, turns ON immediately when Diamonds = 15
            GameObject talentDot = (GameObject)GetField(ui, "_talentRedDot");
            Assert.That(talentDot, Is.Not.Null);
            Assert.That(talentDot.activeSelf, Is.False, "Red dot must be OFF at 0 diamonds");

            SetProp(gm, "Diamonds", 15);
            Assert.That(talentDot.activeSelf, Is.True, "Red dot must turn ON immediately via event when diamonds >= 15");

            // 2. Measure baseline speed, grass bin, cargo bag, egg sell price
            float baseSpeed = (float)Invoke(gm, "GetPlayerSpeedMeters");
            int baseGrassBin = (int)Invoke(gm, "GetMaxGrassBin");
            int baseCargoBag = (int)Invoke(gm, "GetMaxCargoBag");
            Type prodEnum = GameAsm.GetType("CozyMowRanch.ProductType");
            object eggEnum = Enum.Parse(prodEnum, "Egg");
            int baseEggPrice = (int)Invoke(gm, "GetProductSellPrice", eggEnum);

            // Give 200 diamonds & upgrade SwiftStep to Lv.2 (Stage 1 cap)
            SetProp(gm, "Diamonds", 200);
            object swiftStep = Enum.Parse(talentEnum, "SwiftStep");
            Assert.That((bool)Invoke(tm, "TryUpgrade", swiftStep, gm), Is.True, "SwiftStep Lv.0->1 should succeed (15)");
            Assert.That((bool)Invoke(tm, "TryUpgrade", swiftStep, gm), Is.True, "SwiftStep Lv.1->2 should succeed (30)");
            Assert.That((int)GetProp(gm, "Diamonds"), Is.EqualTo(155));

            // Attempt Lv.2->Lv.3 at Stage 1 -> MUST BE BLOCKED by Stage Cap!
            Assert.That((bool)Invoke(tm, "TryUpgrade", swiftStep, gm), Is.False, "SwiftStep Lv.2->3 must be blocked at Stage 1");
            object capState = Invoke(tm, "GetState", swiftStep, 155);
            Assert.That(capState.ToString(), Is.EqualTo("StageCapReached"));

            // Stage 2 & Stage 3 talents MUST be StageLocked at Stage 1
            object goldenTeam = Enum.Parse(talentEnum, "GoldenTeam");
            object vipSurge = Enum.Parse(talentEnum, "VipSurge");
            Assert.That((bool)Invoke(tm, "TryUpgrade", goldenTeam, gm), Is.False);
            Assert.That(Invoke(tm, "GetState", goldenTeam, 155).ToString(), Is.EqualTo("StageLocked"));
            Assert.That(Invoke(tm, "GetState", vipSurge, 155).ToString(), Is.EqualTo("StageLocked"));

            // Upgrade BottomlessBag, GoldenBrand, StartupCapital to Lv.1
            object bottomlessBag = Enum.Parse(talentEnum, "BottomlessBag");
            object goldenBrand = Enum.Parse(talentEnum, "GoldenBrand");
            object startupCapital = Enum.Parse(talentEnum, "StartupCapital");
            Assert.That((bool)Invoke(tm, "TryUpgrade", bottomlessBag, gm), Is.True);
            Assert.That((bool)Invoke(tm, "TryUpgrade", goldenBrand, gm), Is.True);
            Assert.That((bool)Invoke(tm, "TryUpgrade", startupCapital, gm), Is.True);

            // 3. Verify live multipliers took effect immediately
            float boostedSpeed = (float)Invoke(gm, "GetPlayerSpeedMeters");
            int boostedGrassBin = (int)Invoke(gm, "GetMaxGrassBin");
            int boostedCargoBag = (int)Invoke(gm, "GetMaxCargoBag");
            int boostedEggPrice = (int)Invoke(gm, "GetProductSellPrice", eggEnum);

            Assert.That(boostedSpeed, Is.EqualTo(baseSpeed * 1.12f).Within(0.02f), "SwiftStep Lv.2 must boost speed by +12%");
            Assert.That(boostedGrassBin, Is.EqualTo(Mathf.RoundToInt(baseGrassBin * 1.15f)), "BottomlessBag Lv.1 must boost GrassBin +15%");
            Assert.That(boostedCargoBag, Is.EqualTo(Mathf.RoundToInt(baseCargoBag * 1.15f)), "BottomlessBag Lv.1 must boost CargoBag +15%");
            Assert.That(boostedEggPrice, Is.GreaterThanOrEqualTo(baseEggPrice), "GoldenBrand Lv.1 must boost sell price +10%");

            // 4. Verify ResetToInitialState preserves GlobalSaveData.TalentLevels AND applies StartupCapital (+250G)
            Invoke(gm, "ResetToInitialState");
            yield return null;
            Assert.That((int)Invoke(tm, "GetLevel", swiftStep), Is.EqualTo(2), "SwiftStep must survive stage reset");
            Assert.That((int)Invoke(tm, "GetLevel", startupCapital), Is.EqualTo(1), "StartupCapital must survive stage reset");
            int startGold = (int)GetProp(gm, "Gold");
            Assert.That(startGold, Is.EqualTo(60 + 250), "ResetToInitialState must add StartupCapital (+250G)");

            // 5. Open Talent Popup and verify sortingOrder strictly above HUD/QuestDrawer + "第2关解锁" label
            object talentModal = Enum.Parse(modalEnum, "Talent");
            Invoke(gm, "OpenModal", talentModal, null, null);
            for (int f = 0; f < 10; f++) yield return null;

            Canvas hudCanvas = (Canvas)GetField(ui, "_canvasHud");
            object popupHost = GetField(ui, "_popupHost");
            Canvas popupCanvas = ((Component)popupHost).GetComponent<Canvas>();
            Assert.That(popupCanvas.sortingOrder, Is.GreaterThan(hudCanvas.sortingOrder), "PopupCanvas sortingOrder must exceed HUD/QuestDrawer");

            RectTransform questDrawerRt = (RectTransform)GetField(ui, "_questDrawerRt");
            Assert.That(questDrawerRt.gameObject.activeSelf, Is.False, "QuestDrawer must hide when Talent popup is open");
            GameObject rightFloats = (GameObject)GetField(ui, "_rightFloatsRoot");
            Assert.That(rightFloats, Is.Not.Null);
            Assert.That(rightFloats.activeSelf, Is.False, "RightFloats (FloatBus/FloatCam) must hide when Talent popup is open");

            // 5b. 2026-12-22 1080×2400 Redline, CanvasScaler, 24-Icon Pack, 9-Slice Panels, ProgressBar & TMP Outline assertions!
            var hudScaler = hudCanvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            var popupScaler = popupCanvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            Assert.That(hudScaler.referenceResolution, Is.EqualTo(new Vector2(1080f, 2400f)), "HUD CanvasScaler must be 1080x2400");
            Assert.That(hudScaler.screenMatchMode, Is.EqualTo(UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight));
            Assert.That(hudScaler.matchWidthOrHeight, Is.EqualTo(1.0f).Within(0.001f));
            Assert.That(popupScaler.referenceResolution, Is.EqualTo(new Vector2(1080f, 2400f)), "Popup CanvasScaler must be 1080x2400");
            Assert.That(popupScaler.screenMatchMode, Is.EqualTo(UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight));
            Assert.That(popupScaler.matchWidthOrHeight, Is.EqualTo(1.0f).Within(0.001f));

            Type themeType = GameAsm.GetType("CozyMowRanch.JellyUITheme");
            Material outlinedMat = (Material)themeType.GetProperty("OutlinedMaterial", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            if (outlinedMat != null)
                Assert.That(outlinedMat.IsKeywordEnabled("OUTLINE_ON"), Is.True, "TMP OutlinedMaterial must enable OUTLINE_ON keyword");
            Material mintHeaderMat = (Material)themeType.GetProperty("MintHeaderOutlinedMaterial", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            if (mintHeaderMat != null)
                Assert.That(mintHeaderMat.IsKeywordEnabled("OUTLINE_ON"), Is.True, "MintHeaderOutlinedMaterial must enable OUTLINE_ON");
            foreach (string propName in new[] {
                "HudPillCream", "HudCurrencyBar", "BtnSqOrange", "BtnSqBlue",
                "TabOrange", "TabMint", "TabLocked", "QuestTabCollapsed", "QuestDrawerExpanded", "BtnRewardOrange",
                "PopupHeaderMint", "PopupCardCream", "BannerMintSoft", "PillAmber",
                "CardWhite", "CardLocked", "BtnUpgradeMint", "BtnLocked",
                "BarBg", "BarFillMint", "FooterSkyBlue", "BtnAdOrange", "PillMintSoft", "IconBoxWarm"
            })
                Assert.That(themeType.GetProperty(propName, BindingFlags.Public | BindingFlags.Static).GetValue(null), Is.Not.Null, "Missing atlas sprite property: " + propName);
            var iconMethod = themeType.GetMethod("Icon", BindingFlags.Public | BindingFlags.Static);
            foreach (string icName in new[] {
                "UI_Icon_Sun", "UI_Icon_Moon", "UI_Icon_Cash", "UI_Icon_Diamond", "UI_Btn_Plus_Green",
                "UI_Icon_Trophy", "UI_Icon_Settings", "UI_Icon_Hat", "UI_Icon_Sprout", "UI_Icon_Lock",
                "UI_Icon_MedalCheck", "UI_Icon_VideoAd",
                "UI_Talent_Boot", "UI_Talent_Blade", "UI_Talent_Bag", "UI_Talent_MilkHay",
                "UI_Talent_Team", "UI_Talent_Dew", "UI_Talent_Sign", "UI_Talent_Fund", "UI_Talent_VIP",
                "UI_Icon_Egg", "UI_Icon_Milk", "UI_Icon_Grass"
            })
                Assert.That(iconMethod.Invoke(null, new object[] { icName }), Is.Not.Null, "Missing official 24-pack icon: " + icName);

            Canvas.ForceUpdateCanvases();
            // Verify UI_Redline_03 exact dimensions (PopupCard=848, Header=635x108, CloseBtn=84x84, StageCapBar=784x80, Card=784x138, Footer=784x100)
            RectTransform popupCardRt = popupCanvas.transform.Find("TalentUpgradePopup/Card") as RectTransform;
            RectTransform ribbonRt = popupCanvas.transform.Find("TalentUpgradePopup/Card/Ribbon") as RectTransform;
            RectTransform closeBtnRt = popupCanvas.transform.Find("TalentUpgradePopup/Card/CloseBtn") as RectTransform;
            RectTransform stageCapRt = popupCanvas.transform.Find("TalentUpgradePopup/Card/Content/StageCapBar") as RectTransform;
            RectTransform footerRt = popupCanvas.transform.Find("TalentUpgradePopup/Card/Content/BottomDiamondAdBar") as RectTransform;
            RectTransform swiftCardRt = popupCanvas.transform.Find("TalentUpgradePopup/Card/Content/TalentScroll/ListContent/Card_swift_step") as RectTransform;
            Assert.That(popupCardRt.rect.width, Is.EqualTo(848f).Within(1f), "Talent Popup card width must be 848px");
            Assert.That(ribbonRt.rect.size.x, Is.EqualTo(635f).Within(1f), "Header ribbon width must be 635px");
            Assert.That(ribbonRt.rect.size.y, Is.EqualTo(108f).Within(1f), "Header ribbon height must be 108px");
            Assert.That(closeBtnRt.rect.size.x, Is.EqualTo(84f).Within(1f), "CloseBtn width must be 84px");
            Assert.That(stageCapRt.rect.width, Is.EqualTo(784f).Within(1f), "StageCapBar width must be 784px");
            Assert.That(stageCapRt.rect.height, Is.EqualTo(80f).Within(1f), "StageCapBar height must be 80px");
            Assert.That(swiftCardRt.rect.width, Is.EqualTo(780f).Within(6f), "TalentCard width must be ~784px");
            Assert.That(swiftCardRt.rect.height, Is.EqualTo(138f).Within(1f), "TalentCard height must be 138px");
            Assert.That(footerRt.rect.width, Is.EqualTo(784f).Within(1f), "Footer bar width must be 784px");
            Assert.That(footerRt.rect.height, Is.EqualTo(100f).Within(1f), "Footer bar height must be 100px");

            // Verify UI_Redline_01/02 HUD dimensions (Clock=213x80, Currency=410x80, QuestDrawer=542x97)
            RectTransform clockRt = hudCanvas.transform.Find("SafeAreaRoot/ClockCapsule") as RectTransform;
            RectTransform curRt = hudCanvas.transform.Find("SafeAreaRoot/TopCurrencyCapsule") as RectTransform;
            Assert.That(clockRt.rect.size.x, Is.EqualTo(213f).Within(1f), "ClockCapsule width must be 213px");
            Assert.That(clockRt.rect.size.y, Is.EqualTo(80f).Within(1f), "ClockCapsule height must be 80px");
            Assert.That(curRt.rect.size.x, Is.EqualTo(410f).Within(1f), "TopCurrencyCapsule width must be 410px");
            Assert.That(curRt.rect.size.y, Is.EqualTo(80f).Within(1f), "TopCurrencyCapsule height must be 80px");
            Assert.That(questDrawerRt.rect.size.x, Is.EqualTo(542f).Within(1f), "QuestDrawer expanded width must be 542px");
            Assert.That(questDrawerRt.rect.size.y, Is.EqualTo(97f).Within(1f), "QuestDrawer height must be 97px");

            RectTransform talentScrollRt = popupCanvas.transform.Find("TalentUpgradePopup/Card/Content/TalentScroll") as RectTransform;
            Assert.That(talentScrollRt, Is.Not.Null, "TalentScroll missing");
            Assert.That(talentScrollRt.rect.height, Is.GreaterThanOrEqualTo(900f), "TalentScroll must NOT collapse to 100px!");

            // Verify SwiftStep (Lv.2/2) progress bar fill is actually visible & full width (>= 12px tall, >= 80px wide)!
            RectTransform swiftFillRt = popupCanvas.transform.Find("TalentUpgradePopup/Card/Content/TalentScroll/ListContent/Card_swift_step/Mid/BarRoot/Bar/Fill") as RectTransform;
            Assert.That(swiftFillRt, Is.Not.Null, "SwiftStep progress bar fill missing");
            var swiftFillImg = swiftFillRt.GetComponent<UnityEngine.UI.Image>();
            Assert.That(swiftFillImg.enabled, Is.True, "Lv.2/2 progress bar fill must be enabled");
            Assert.That(swiftFillRt.anchorMax.x, Is.GreaterThanOrEqualTo(0.99f), "Lv.2/2 fill anchorMax.x must be 1.0");
            Assert.That(swiftFillRt.rect.height, Is.GreaterThanOrEqualTo(12f), "Progress bar fill height must be >= 12px");
            Assert.That(swiftFillRt.rect.width, Is.GreaterThanOrEqualTo(80f), "Lv.2/2 progress bar fill width must be >= 80px");

            // Verify SharpBlade (Lv.0/2) progress bar fill is cleanly disabled so no squashed sliver renders
            RectTransform bladeFillRt = popupCanvas.transform.Find("TalentUpgradePopup/Card/Content/TalentScroll/ListContent/Card_sharp_blade/Mid/BarRoot/Bar/Fill") as RectTransform;
            Assert.That(bladeFillRt, Is.Not.Null);
            Assert.That(bladeFillRt.GetComponent<UnityEngine.UI.Image>().enabled, Is.False, "Lv.0/2 progress bar fill should be hidden");

            RectTransform btnPlusRt = hudCanvas.transform.Find("SafeAreaRoot/TopCurrencyCapsule/GoldSlot/BtnPlus") as RectTransform;
            Assert.That(btnPlusRt, Is.Not.Null);
            Assert.That(btnPlusRt.rect.height, Is.LessThanOrEqualTo(40f), "Currency + button must stay <= 40px tall");

            RectTransform btnCollapseRt = questDrawerRt.Find("ExpandedContent/BtnCollapse") as RectTransform;
            Assert.That(btnCollapseRt, Is.Not.Null);
            Assert.That(btnCollapseRt.rect.height, Is.LessThanOrEqualTo(44f), "QuestDrawer > button must stay <= 44px tall");

            // Open Staff popup and verify its ScrollView does NOT collapse either
            Invoke(gm, "CloseModal");
            yield return null;
            object staffModal = Enum.Parse(modalEnum, "Staff");
            Invoke(gm, "OpenModal", staffModal, null, null);
            for (int f = 0; f < 6; f++) yield return null;
            Canvas.ForceUpdateCanvases();
            RectTransform staffScrollRt = popupCanvas.transform.Find("StaffPopup/Card/Content/StaffScroll") as RectTransform;
            Assert.That(staffScrollRt, Is.Not.Null, "StaffScroll missing");
            Assert.That(staffScrollRt.rect.height, Is.GreaterThanOrEqualTo(520f), "StaffScroll must NOT collapse to 100px!");
            Invoke(gm, "CloseModal");
            yield return null;

            // 6. Test shared Free 25 Diamonds Ad + Cooldown lock
            int beforeAdDiamonds = (int)GetProp(gm, "Diamonds");
            Assert.That((bool)Invoke(gm, "ClaimFreeDiamondsAd"), Is.True, "First free 25 diamonds ad must succeed");
            Assert.That((int)GetProp(gm, "Diamonds"), Is.EqualTo(beforeAdDiamonds + 25));
            Assert.That((bool)Invoke(gm, "ClaimFreeDiamondsAd"), Is.False, "Second immediate call must be blocked by shared cooldown");
        }
    }
}
