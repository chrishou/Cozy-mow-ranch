#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CozyMowRanch.Editor
{
    /// <summary>
    /// 暖阳割草牧场 — 可视化交互物摆放编辑器（草地 / 石头矿产 / 采集植被 / NPC / 道具 / 交互区）。
    /// 支持 Scene 视图实时预览、单点放置、连续刷子、橡皮擦、网格吸附、随机旋转缩放、Undo/Redo 与 JSON 布局导出还原。
    /// 严格遵守 agent.md：
    /// 1) 单株草零 GameObject / 零 Collider（GPU Instancing 地块 PlacedGrassPatch）；
    /// 2) 仅旋转根 Y 轴并按 Renderer.bounds.min.y 归底贴地，不覆写 Meshy 子节点直立轴向。
    /// </summary>
    public sealed class RanchPlacementEditorWindow : EditorWindow
    {
        private const string PlacementRootName = "Custom_Placed_Objects";
        private const string GatherRootPath = "16_V10_World_Terrain_And_Landmarks/V103_GatherNodes";
        private const string LayoutFolder = "Assets/_Game/Resources/Layouts";

        private enum ToolMode
        {
            SinglePlace = 0,
            BrushScatter = 1,
            Eraser = 2
        }

        private enum FilterTab
        {
            All = 0,
            Grass = 1,
            Stone = 2,
            Flora = 3,
            Npc = 4,
            Prop = 5
        }

        private sealed class PlacementTemplate
        {
            public string id;
            public string label;
            public FilterTab tab;
            public InteractableCategory category;
            public string prefabPath;
            public string namePrefix;
            public float defaultScale = 1f;
            public float targetHeight; // >0 则按目标高度等比归一化

            // Grass
            public bool isGrassPatch;
            public Vector2 grassSize = new Vector2(4f, 4f);
            public int grassCropGroup;

            // Gather
            public RanchV10Resource resource;
            public RanchV10Tool toolType;
            public int yieldPerAction = 2;
            public float regrowSeconds = 25f;
            public float interactRadius = 1.85f;

            // NPC
            public string npcRole = "Shopper";
            public string npcDialogue = "你好呀，欢迎来到暖阳牧场！";
            public float npcRoamRadius;
        }

        private static readonly PlacementTemplate[] BuiltInTemplates =
        {
            // --- 草地 (Grass) ---
            new PlacementTemplate
            {
                id = "grass_wheat", label = "🌱 GPU草地·嫩绿麦草", tab = FilterTab.Grass,
                category = InteractableCategory.GrassPatch, namePrefix = "PlacedGrass_Wheat",
                isGrassPatch = true, grassSize = new Vector2(4f, 4f), grassCropGroup = 0
            },
            new PlacementTemplate
            {
                id = "grass_clover", label = "🍀 GPU草地·翡翠三叶草", tab = FilterTab.Grass,
                category = InteractableCategory.GrassPatch, namePrefix = "PlacedGrass_Clover",
                isGrassPatch = true, grassSize = new Vector2(4f, 4f), grassCropGroup = 1
            },
            new PlacementTemplate
            {
                id = "grass_alfalfa", label = "💜 GPU草地·紫花苜蓿", tab = FilterTab.Grass,
                category = InteractableCategory.GrassPatch, namePrefix = "PlacedGrass_Alfalfa",
                isGrassPatch = true, grassSize = new Vector2(4f, 4f), grassCropGroup = 2
            },
            new PlacementTemplate
            {
                id = "decor_grass_tuft", label = "🌿 装饰草簇 (grass-basic)", tab = FilterTab.Grass,
                category = InteractableCategory.Prop, namePrefix = "Decor_GrassTuft",
                prefabPath = "Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Nature_T/Grass_T/grass-basic.prefab",
                targetHeight = 0.55f
            },
            new PlacementTemplate
            {
                id = "decor_flowers", label = "🌸 混合花簇", tab = FilterTab.Grass,
                category = InteractableCategory.Prop, namePrefix = "Decor_Flowers",
                prefabPath = "Assets/ThirdParty/CartoonTown-LowPolyAssets/Prefabs/Flowers/Flowers_Mixed.prefab",
                targetHeight = 0.45f
            },
            new PlacementTemplate
            {
                id = "decor_flowerbed", label = "🌺 牧场花坛", tab = FilterTab.Grass,
                category = InteractableCategory.Prop, namePrefix = "Decor_FlowerBed",
                prefabPath = "Assets/_Game/Prefabs/Stage1/PF_A08_FlowerBed.prefab",
                defaultScale = 1f
            },

            // --- 石头与矿产 (Stone & Ore) ---
            new PlacementTemplate
            {
                id = "gather_stone", label = "🪨 可采石块簇", tab = FilterTab.Stone,
                category = InteractableCategory.GatherNode, namePrefix = "Gather_Stone",
                prefabPath = "Assets/_Game/Prefabs/Stage1/PF_V10_WildRockCluster.prefab",
                targetHeight = 1.15f, resource = RanchV10Resource.Stone, toolType = RanchV10Tool.Pick,
                yieldPerAction = 2, regrowSeconds = 25f, interactRadius = 1.85f
            },
            new PlacementTemplate
            {
                id = "gather_ore", label = "⛏️ 铜铁矿石", tab = FilterTab.Stone,
                category = InteractableCategory.GatherNode, namePrefix = "Gather_CopperIron",
                prefabPath = "Assets/_Game/Prefabs/Stage1/V10_3/PF_V10_3_QuarryOreNode.prefab",
                targetHeight = 1.35f, resource = RanchV10Resource.CopperIron, toolType = RanchV10Tool.Pick,
                yieldPerAction = 2, regrowSeconds = 30f, interactRadius = 1.95f
            },
            new PlacementTemplate
            {
                id = "gather_coal", label = "⚫ 煤矿节点", tab = FilterTab.Stone,
                category = InteractableCategory.GatherNode, namePrefix = "Gather_Coal",
                prefabPath = "Assets/_Game/Prefabs/Stage1/V10_3/PF_V10_3_CoalNode.prefab",
                targetHeight = 1.25f, resource = RanchV10Resource.Coal, toolType = RanchV10Tool.Pick,
                yieldPerAction = 2, regrowSeconds = 30f, interactRadius = 1.90f
            },
            new PlacementTemplate
            {
                id = "gather_clay", label = "🧱 红粘土坑", tab = FilterTab.Stone,
                category = InteractableCategory.GatherNode, namePrefix = "Gather_RedClay",
                prefabPath = "Assets/_Game/Prefabs/Stage1/V10_3/PF_V10_3_RedClayPit.prefab",
                targetHeight = 1.05f, resource = RanchV10Resource.RedClay, toolType = RanchV10Tool.Pick,
                yieldPerAction = 2, regrowSeconds = 25f, interactRadius = 1.90f
            },
            new PlacementTemplate
            {
                id = "prop_stone_wall", label = "🧱 矮石墙（装饰）", tab = FilterTab.Stone,
                category = InteractableCategory.Obstacle, namePrefix = "Placed_StoneWall",
                prefabPath = "Assets/_Game/Prefabs/Stage1/PF_A09_LowStoneWall.prefab",
                defaultScale = 1f
            },

            // --- 采集植被 (Flora & Gather) ---
            new PlacementTemplate
            {
                id = "gather_pine", label = "🌲 可砍松树 (原木)", tab = FilterTab.Flora,
                category = InteractableCategory.GatherNode, namePrefix = "Gather_PineLog",
                prefabPath = "Assets/_Game/Prefabs/Stage1/PF_V10_PineTree.prefab",
                targetHeight = 3.6f, resource = RanchV10Resource.Log, toolType = RanchV10Tool.Axe,
                yieldPerAction = 2, regrowSeconds = 30f, interactRadius = 2.1f
            },
            new PlacementTemplate
            {
                id = "gather_apple", label = "🍎 苹果/柑橘树", tab = FilterTab.Flora,
                category = InteractableCategory.GatherNode, namePrefix = "Gather_Citrus",
                prefabPath = "Assets/_Game/Prefabs/Stage1/PF_V10_AppleTree.prefab",
                targetHeight = 3.6f, resource = RanchV10Resource.Apple, toolType = RanchV10Tool.Axe,
                yieldPerAction = 2, regrowSeconds = 28f, interactRadius = 2.0f
            },
            new PlacementTemplate
            {
                id = "gather_berry", label = "🫐 野生浆果丛", tab = FilterTab.Flora,
                category = InteractableCategory.GatherNode, namePrefix = "Gather_Berry",
                prefabPath = "Assets/_Game/Prefabs/Stage1/V10_3/PF_V10_3_BerryBush.prefab",
                targetHeight = 1.25f, resource = RanchV10Resource.Berry, toolType = RanchV10Tool.Axe,
                yieldPerAction = 2, regrowSeconds = 24f, interactRadius = 1.85f
            },
            new PlacementTemplate
            {
                id = "gather_bamboo", label = "🎋 竹林簇", tab = FilterTab.Flora,
                category = InteractableCategory.GatherNode, namePrefix = "Gather_Bamboo",
                prefabPath = "Assets/_Game/Prefabs/Stage1/V10_3/PF_V10_3_BambooCluster.prefab",
                targetHeight = 3.5f, resource = RanchV10Resource.Bamboo, toolType = RanchV10Tool.Axe,
                yieldPerAction = 2, regrowSeconds = 26f, interactRadius = 2.0f
            },
            new PlacementTemplate
            {
                id = "gather_reed", label = "🌾 芦苇丛", tab = FilterTab.Flora,
                category = InteractableCategory.GatherNode, namePrefix = "Gather_Reed",
                prefabPath = "Assets/_Game/Prefabs/Stage1/V10_3/PF_V10_3_ReedCluster.prefab",
                targetHeight = 1.55f, resource = RanchV10Resource.Reed, toolType = RanchV10Tool.Mower,
                yieldPerAction = 2, regrowSeconds = 22f, interactRadius = 1.85f
            },
            new PlacementTemplate
            {
                id = "gather_cotton", label = "☁️ 棉花簇", tab = FilterTab.Flora,
                category = InteractableCategory.GatherNode, namePrefix = "Gather_Cotton",
                prefabPath = "Assets/_Game/Prefabs/Stage1/V10_3/PF_V10_3_CottonCluster.prefab",
                targetHeight = 0.95f, resource = RanchV10Resource.Cotton, toolType = RanchV10Tool.Mower,
                yieldPerAction = 2, regrowSeconds = 22f, interactRadius = 1.85f
            },
            new PlacementTemplate
            {
                id = "gather_honey", label = "🍯 蜂蜜蜂箱簇", tab = FilterTab.Flora,
                category = InteractableCategory.GatherNode, namePrefix = "Gather_Honey",
                prefabPath = "Assets/_Game/Prefabs/Stage1/V10_3/PF_V10_3_BeehiveCluster.prefab",
                targetHeight = 1.15f, resource = RanchV10Resource.Honey, toolType = RanchV10Tool.Mower,
                yieldPerAction = 2, regrowSeconds = 30f, interactRadius = 1.90f
            },
            new PlacementTemplate
            {
                id = "prop_bush", label = "🌳 野生灌木（装饰）", tab = FilterTab.Flora,
                category = InteractableCategory.Prop, namePrefix = "Decor_WildBush",
                prefabPath = "Assets/_Game/Prefabs/Stage1/PF_V10_WildBush.prefab",
                targetHeight = 1.2f
            },

            // --- NPC 角色 (NPCs) ---
            new PlacementTemplate
            {
                id = "npc_shopper_1", label = "👩 集市顾客·女", tab = FilterTab.Npc,
                category = InteractableCategory.Npc, namePrefix = "NPC_Shopper_1",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Shopper_1.prefab",
                targetHeight = 1.75f, npcRole = "Shopper", npcDialogue = "今天的牧场产品真新鲜！", npcRoamRadius = 2.0f
            },
            new PlacementTemplate
            {
                id = "npc_shopper_2", label = "👦 集市顾客·男孩", tab = FilterTab.Npc,
                category = InteractableCategory.Npc, namePrefix = "NPC_Shopper_2",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Shopper_2.prefab",
                targetHeight = 1.55f, npcRole = "Shopper", npcDialogue = "我想买一块香甜芝士！", npcRoamRadius = 2.5f
            },
            new PlacementTemplate
            {
                id = "npc_shopper_3", label = "👧 集市顾客·女孩", tab = FilterTab.Npc,
                category = InteractableCategory.Npc, namePrefix = "NPC_Shopper_3",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Shopper_3.prefab",
                targetHeight = 1.55f, npcRole = "Shopper", npcDialogue = "小羊好可爱呀～", npcRoamRadius = 2.0f
            },
            new PlacementTemplate
            {
                id = "npc_helper_worker", label = "🧑‍🌾 帮手·牧场工人", tab = FilterTab.Npc,
                category = InteractableCategory.Npc, namePrefix = "NPC_Worker",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Helper_Worker.prefab",
                targetHeight = 1.80f, npcRole = "Helper_Worker", npcDialogue = "交给我来搬运草料吧！"
            },
            new PlacementTemplate
            {
                id = "npc_helper_chicken", label = "🐔 帮手·鸡舍饲养员", tab = FilterTab.Npc,
                category = InteractableCategory.Npc, namePrefix = "NPC_Helper_Chicken",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Helper_Chicken.prefab",
                targetHeight = 1.80f, npcRole = "Helper_Chicken", npcDialogue = "鸡蛋正在源源不断产出！"
            },
            new PlacementTemplate
            {
                id = "npc_helper_sheep", label = "🐑 帮手·羊群牧人", tab = FilterTab.Npc,
                category = InteractableCategory.Npc, namePrefix = "NPC_Helper_Sheep",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Helper_Sheep.prefab",
                targetHeight = 1.80f, npcRole = "Helper_Sheep", npcDialogue = "绵羊刚吃饱，羊毛长得快～"
            },
            new PlacementTemplate
            {
                id = "npc_helper_cow", label = "🐄 帮手·牛栏管家", tab = FilterTab.Npc,
                category = InteractableCategory.Npc, namePrefix = "NPC_Helper_Cow",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Helper_Cow.prefab",
                targetHeight = 1.80f, npcRole = "Helper_Cow", npcDialogue = "牛奶罐马上就要装满啦！"
            },
            new PlacementTemplate
            {
                id = "npc_helper_cashier", label = "💵 帮手·收银员", tab = FilterTab.Npc,
                category = InteractableCategory.Npc, namePrefix = "NPC_Helper_Cashier",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Helper_Cashier.prefab",
                targetHeight = 1.80f, npcRole = "Helper_Cashier", npcDialogue = "欢迎光临！需要什么牧场特产？"
            },
            new PlacementTemplate
            {
                id = "npc_helper_security", label = "🛡️ 帮手·保安", tab = FilterTab.Npc,
                category = InteractableCategory.Npc, namePrefix = "NPC_Helper_Security",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Helper_Security.prefab",
                targetHeight = 1.82f, npcRole = "Helper_Security", npcDialogue = "放心，有我在小浣熊别想偷东西！"
            },
            new PlacementTemplate
            {
                id = "npc_helper_vet", label = "🩺 帮手·兽医", tab = FilterTab.Npc,
                category = InteractableCategory.Npc, namePrefix = "NPC_Helper_Vet",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Helper_Vet.prefab",
                targetHeight = 1.80f, npcRole = "Helper_Vet", npcDialogue = "动物们都很健康充满活力！"
            },
            new PlacementTemplate
            {
                id = "npc_helper_mechanic", label = "🔧 帮手·机械师", tab = FilterTab.Npc,
                category = InteractableCategory.Npc, namePrefix = "NPC_Helper_Mechanic",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Helper_Mechanic.prefab",
                targetHeight = 1.80f, npcRole = "Helper_Mechanic", npcDialogue = "工坊机器运转良好！"
            },

            // --- 其他道具与交互物 (Props & Zones) ---
            new PlacementTemplate
            {
                id = "zone_custom", label = "⬜ 方形交互区 (EditableItemZone)", tab = FilterTab.Prop,
                category = InteractableCategory.CustomZone, namePrefix = "Zone_Custom"
            },
            new PlacementTemplate
            {
                id = "prop_fence_wood", label = "🪵 木栅栏段", tab = FilterTab.Prop,
                category = InteractableCategory.Obstacle, namePrefix = "Fence_Wood",
                prefabPath = "Assets/_Game/Prefabs/Stage1/PF_V10_FenceSeg_Wood.prefab"
            },
            new PlacementTemplate
            {
                id = "prop_fence_white", label = "⬜ 白色栅栏段", tab = FilterTab.Prop,
                category = InteractableCategory.Obstacle, namePrefix = "Fence_White",
                prefabPath = "Assets/_Game/Prefabs/Stage1/PF_V10_FenceSeg_White.prefab"
            },
            new PlacementTemplate
            {
                id = "prop_haystack", label = "🌾 圆锥草垛", tab = FilterTab.Prop,
                category = InteractableCategory.Prop, namePrefix = "Prop_Haystack",
                prefabPath = "Assets/_Game/Prefabs/Stage1/PF_A11_ConicalHaystack.prefab"
            },
            new PlacementTemplate
            {
                id = "prop_haybale", label = "🟨 干草捆", tab = FilterTab.Prop,
                category = InteractableCategory.Prop, namePrefix = "Prop_HayBale",
                prefabPath = "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/H01_Props/PF_H01_HayBale.prefab",
                targetHeight = 0.75f
            },
            new PlacementTemplate
            {
                id = "prop_bench", label = "🪑 木长椅", tab = FilterTab.Prop,
                category = InteractableCategory.Prop, namePrefix = "Prop_WoodBench",
                prefabPath = "Assets/_Game/Prefabs/Stage1/PF_A08_WoodBench.prefab"
            },
            new PlacementTemplate
            {
                id = "prop_lantern", label = "🏮 牧场灯柱", tab = FilterTab.Prop,
                category = InteractableCategory.Prop, namePrefix = "Prop_Lantern",
                prefabPath = "Assets/_Game/Prefabs/Stage1/PF_B10_LanternPost.prefab"
            },
            new PlacementTemplate
            {
                id = "prop_crate", label = "📦 木货箱", tab = FilterTab.Prop,
                category = InteractableCategory.Prop, namePrefix = "Prop_Crate",
                prefabPath = "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/H01_Props/PF_H01_Crate.prefab",
                targetHeight = 0.8f
            },
            new PlacementTemplate
            {
                id = "prop_veggie_crate", label = "🥕 蔬果箱", tab = FilterTab.Prop,
                category = InteractableCategory.Prop, namePrefix = "Prop_VeggieCrate",
                prefabPath = "Assets/_Game/Prefabs/Stage1/PF_E14_VeggieCrate.prefab"
            },
            new PlacementTemplate
            {
                id = "prop_chicken", label = "🐤 小鸡（静态/装饰）", tab = FilterTab.Prop,
                category = InteractableCategory.Prop, namePrefix = "Prop_Chicken",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Chicken.prefab",
                targetHeight = 0.72f
            },
            new PlacementTemplate
            {
                id = "prop_sheep", label = "🐑 绵羊（静态/装饰）", tab = FilterTab.Prop,
                category = InteractableCategory.Prop, namePrefix = "Prop_Sheep",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Sheep.prefab",
                targetHeight = 1.15f
            },
            new PlacementTemplate
            {
                id = "prop_cow", label = "🐄 奶牛（静态/装饰）", tab = FilterTab.Prop,
                category = InteractableCategory.Prop, namePrefix = "Prop_Cow",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Cow.prefab",
                targetHeight = 1.65f
            },
            new PlacementTemplate
            {
                id = "prop_raccoon", label = "🦝 小浣熊", tab = FilterTab.Npc,
                category = InteractableCategory.Npc, namePrefix = "NPC_Raccoon",
                prefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Raccoon.prefab",
                targetHeight = 0.90f, npcRole = "Raccoon", npcDialogue = "嘿嘿，被你发现啦！", npcRoamRadius = 3.0f
            }
        };

        private static readonly string[] TabLabels = { "全部", "草地", "石头矿产", "采集植被", "NPC 角色", "道具交互物" };
        private static readonly string[] ToolModeLabels = { "单点放置", "连续刷子", "橡皮擦" };
        private static readonly string[] GrassCropLabels = { "小麦嫩草", "翡翠三叶草", "紫花苜蓿" };

        private bool _active;
        private ToolMode _toolMode = ToolMode.SinglePlace;
        private FilterTab _filterTab = FilterTab.All;
        private int _selectedTemplateIndex;
        private GameObject _customPrefab;
        private InteractableCategory _customCategory = InteractableCategory.Prop;

        // Placement options
        private bool _snapToGrid;
        private float _gridSize = 1.0f;
        private float _brushSpacing = 2.2f;
        private float _eraserRadius = 1.8f;
        private float _yawDeg;
        private bool _randomYaw = true;
        private bool _randomScale = true;
        private Vector2 _scaleRange = new Vector2(0.90f, 1.12f);
        private float _groundYOffset = 0.02f;
        private float _fallbackGroundY = 0.02f;
        private bool _autoGroundToBounds = true;
        private bool _parentGatherToV103 = true;
        private string _overrideRequiredPlotId = "";

        // Grass Patch defaults
        private Vector2 _grassSize = new Vector2(4f, 4f);
        private float _grassPitch = 0.52f;
        private int _grassCropGroup;
        private float _grassMaxHp = 10f;
        private float _grassRegrow = 25f;

        // Gather defaults
        private RanchV10Resource _gatherResource = RanchV10Resource.Stone;
        private RanchV10Tool _gatherTool = RanchV10Tool.Pick;
        private int _gatherYield = 2;
        private float _gatherRegrow = 25f;
        private float _gatherRadius = 1.85f;

        // NPC defaults
        private string _npcRole = "Shopper";
        private string _npcDialogue = "你好呀，欢迎来到暖阳牧场！";
        private float _npcRoamRadius = 2.0f;
        private float _npcTalkRadius = 2.4f;
        private bool _npcFacePlayer = true;

        // Manager & Layout
        private Vector2 _paletteScroll;
        private Vector2 _mainScroll;
        private Vector2 _listScroll;
        private bool _showSettings = true;
        private bool _showManager = true;
        private FilterTab _managerFilter = FilterTab.All;
        private string _managerSearch = "";
        private string _layoutName = "stage1_custom_layout";

        // Scene view state
        private Vector3 _hoverPos;
        private bool _hasHover;
        private bool _isDraggingPaint;
        private Vector3 _lastPaintPos;
        private int _dragUndoGroup = -1;

        [MenuItem("CozyMow/场景：交互物摆放编辑器 (Placement Editor)", false, 20)]
        public static void Open()
        {
            var win = GetWindow<RanchPlacementEditorWindow>("交互物摆放编辑器");
            win.minSize = new Vector2(360f, 520f);
            win.Show();
        }

        private void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            SyncDefaultsFromTemplate(BuiltInTemplates[_selectedTemplateIndex]);
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            _active = false;
        }

        private void OnGUI()
        {
            DrawHeaderBar();

            _mainScroll = EditorGUILayout.BeginScrollView(_mainScroll);

            DrawToolModeBar();
            EditorGUILayout.Space(4);

            DrawTemplatePalette();
            EditorGUILayout.Space(6);

            DrawContextParameters();
            EditorGUILayout.Space(6);

            DrawLayoutPersistence();
            EditorGUILayout.Space(6);

            DrawPlacedManager();

            EditorGUILayout.EndScrollView();
        }

        private void DrawHeaderBar()
        {
            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = _active ? new Color(0.45f, 0.92f, 0.48f) : new Color(0.88f, 0.88f, 0.92f);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUI.backgroundColor = prevBg;

            EditorGUILayout.BeginHorizontal();
            string statusTxt = _active
                ? "🟢 放置模式已启用 — 在 Scene 视图点击/拖拽即可摆放"
                : "⚪ 放置模式未启用 — 点击右侧按钮开始";
            EditorGUILayout.LabelField(statusTxt, EditorStyles.boldLabel);
            GUI.backgroundColor = _active ? new Color(1f, 0.55f, 0.45f) : new Color(0.55f, 0.92f, 0.58f);
            if (GUILayout.Button(_active ? "停止 (Esc)" : "启用放置模式", GUILayout.Width(108f), GUILayout.Height(24f)))
            {
                _active = !_active;
                SceneView.RepaintAll();
            }
            GUI.backgroundColor = prevBg;
            EditorGUILayout.EndHorizontal();

            if (_active)
            {
                EditorGUILayout.LabelField("快捷键：左键放置/刷选  |  Shift+左键擦除  |  Q / E 旋转15°  |  R 随机朝向  |  Esc 退出", EditorStyles.miniLabel);
            }
            EditorGUILayout.EndVertical();
        }

        private void DrawToolModeBar()
        {
            EditorGUILayout.BeginHorizontal();
            _toolMode = (ToolMode)GUILayout.Toolbar((int)_toolMode, ToolModeLabels, GUILayout.Height(26f));
            EditorGUILayout.EndHorizontal();
        }

        private void DrawTemplatePalette()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("1. 选择要放置的物体", EditorStyles.boldLabel);
            _filterTab = (FilterTab)GUILayout.Toolbar((int)_filterTab, TabLabels, GUILayout.Height(22f));

            _paletteScroll = EditorGUILayout.BeginScrollView(_paletteScroll, GUILayout.MaxHeight(200f));
            int col = 0;
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < BuiltInTemplates.Length; i++)
            {
                var t = BuiltInTemplates[i];
                if (_filterTab != FilterTab.All && t.tab != _filterTab) continue;

                bool selected = _customPrefab == null && _selectedTemplateIndex == i;
                Color prev = GUI.backgroundColor;
                if (selected) GUI.backgroundColor = new Color(0.55f, 0.88f, 1f);
                if (GUILayout.Button(t.label, GUILayout.Height(26f), GUILayout.MinWidth(145f)))
                {
                    _customPrefab = null;
                    _selectedTemplateIndex = i;
                    SyncDefaultsFromTemplate(t);
                    SceneView.RepaintAll();
                }
                GUI.backgroundColor = prev;

                col++;
                if (col >= 2)
                {
                    col = 0;
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.BeginHorizontal();
                }
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginChangeCheck();
            var nextCustom = (GameObject)EditorGUILayout.ObjectField("自定义 Prefab", _customPrefab, typeof(GameObject), false);
            if (EditorGUI.EndChangeCheck())
            {
                _customPrefab = nextCustom;
                SceneView.RepaintAll();
            }
            if (_customPrefab != null)
            {
                _customCategory = (InteractableCategory)EditorGUILayout.EnumPopup(_customCategory, GUILayout.Width(100f));
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawContextParameters()
        {
            _showSettings = EditorGUILayout.Foldout(_showSettings, "2. 摆放与交互参数", true, EditorStyles.foldoutHeader);
            if (!_showSettings) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // Common placement controls
            EditorGUILayout.BeginHorizontal();
            _snapToGrid = EditorGUILayout.ToggleLeft("网格吸附", _snapToGrid, GUILayout.Width(76f));
            if (_snapToGrid) _gridSize = Mathf.Max(0.25f, EditorGUILayout.FloatField("间距(m)", _gridSize));
            EditorGUILayout.EndHorizontal();

            if (_toolMode == ToolMode.BrushScatter)
                _brushSpacing = EditorGUILayout.Slider("刷子最小间距 (m)", _brushSpacing, 0.6f, 8f);
            if (_toolMode == ToolMode.Eraser)
                _eraserRadius = EditorGUILayout.Slider("橡皮擦半径 (m)", _eraserRadius, 0.5f, 8f);

            EditorGUILayout.BeginHorizontal();
            _randomYaw = EditorGUILayout.ToggleLeft("随机朝向", _randomYaw, GUILayout.Width(76f));
            if (!_randomYaw) _yawDeg = EditorGUILayout.Slider("朝向 Y°", _yawDeg, 0f, 360f);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            _randomScale = EditorGUILayout.ToggleLeft("随机缩放", _randomScale, GUILayout.Width(76f));
            if (_randomScale)
            {
                _scaleRange.x = EditorGUILayout.FloatField(_scaleRange.x, GUILayout.Width(50f));
                EditorGUILayout.LabelField("~", GUILayout.Width(14f));
                _scaleRange.y = EditorGUILayout.FloatField(_scaleRange.y, GUILayout.Width(50f));
                _scaleRange.x = Mathf.Clamp(_scaleRange.x, 0.2f, 3f);
                _scaleRange.y = Mathf.Clamp(_scaleRange.y, _scaleRange.x, 4f);
            }
            EditorGUILayout.EndHorizontal();

            _autoGroundToBounds = EditorGUILayout.ToggleLeft("自动按模型底部贴地（保留 Meshy 直立轴向）", _autoGroundToBounds);
            _groundYOffset = EditorGUILayout.FloatField("地面 Y 偏移", _groundYOffset);
            _fallbackGroundY = EditorGUILayout.FloatField("无碰撞体兜底地面 Y", _fallbackGroundY);
            _overrideRequiredPlotId = EditorGUILayout.TextField("绑定解锁地块 plotId", _overrideRequiredPlotId);

            // Category-specific section
            PlacementTemplate cur = GetActiveTemplate();
            InteractableCategory activeCat = _customPrefab != null ? _customCategory : cur.category;

            if (_customPrefab == null && cur.isGrassPatch)
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("草地地块参数（GPU Instancing · 零 GameObject）", EditorStyles.boldLabel);
                _grassCropGroup = EditorGUILayout.Popup("草种类型", _grassCropGroup, GrassCropLabels);
                _grassSize = EditorGUILayout.Vector2Field("地块大小 X/Z (m)", _grassSize);
                _grassSize.x = Mathf.Max(0.8f, _grassSize.x);
                _grassSize.y = Mathf.Max(0.8f, _grassSize.y);
                _grassPitch = EditorGUILayout.Slider("草簇间距 (m)", _grassPitch, 0.28f, 1.2f);
                _grassMaxHp = EditorGUILayout.FloatField("单株血量 HP", _grassMaxHp);
                _grassRegrow = EditorGUILayout.FloatField("再生周期 (秒)", _grassRegrow);
                int est = Mathf.Min(PlacedGrassPatch.MaxTuftsPerPatch,
                    Mathf.Max(2, Mathf.FloorToInt(_grassSize.x / _grassPitch) + 1) *
                    Mathf.Max(2, Mathf.FloorToInt(_grassSize.y / _grassPitch) + 1));
                EditorGUILayout.LabelField($"预计草簇数量：{est} 株（单批上限 1023）", EditorStyles.miniLabel);
            }
            else if (activeCat == InteractableCategory.GatherNode)
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("采集交互参数（石头/矿石/树木/浆果）", EditorStyles.boldLabel);
                _gatherResource = (RanchV10Resource)EditorGUILayout.EnumPopup("产出资源", _gatherResource);
                _gatherTool = (RanchV10Tool)EditorGUILayout.EnumPopup("工具类型", _gatherTool);
                _gatherYield = EditorGUILayout.IntSlider("每次产量", _gatherYield, 1, 10);
                _gatherRegrow = EditorGUILayout.FloatField("再生秒数", _gatherRegrow);
                _gatherRadius = EditorGUILayout.Slider("交互触发半径 (m)", _gatherRadius, 0.8f, 4.5f);
                _parentGatherToV103 = EditorGUILayout.ToggleLeft("自动归入 V103_GatherNodes 节点", _parentGatherToV103);
            }
            else if (activeCat == InteractableCategory.Npc)
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("NPC 交互参数", EditorStyles.boldLabel);
                _npcRole = EditorGUILayout.TextField("角色标识", _npcRole);
                _npcDialogue = EditorGUILayout.TextField("靠近气泡台词", _npcDialogue);
                _npcRoamRadius = EditorGUILayout.Slider("巡逻漫步半径 (0=站桩)", _npcRoamRadius, 0f, 10f);
                _npcTalkRadius = EditorGUILayout.Slider("对话触发半径 (m)", _npcTalkRadius, 1.0f, 6.0f);
                _npcFacePlayer = EditorGUILayout.ToggleLeft("靠近时面向玩家", _npcFacePlayer);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawLayoutPersistence()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("3. 布局存档（重建场景后可一键还原）", EditorStyles.boldLabel);
            _layoutName = EditorGUILayout.TextField("布局文件名", _layoutName);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("💾 导出 JSON 布局", GUILayout.Height(24f)))
                ExportLayoutToJson();
            if (GUILayout.Button("📂 从 JSON 还原", GUILayout.Height(24f)))
                ImportLayoutFromJson();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawPlacedManager()
        {
            var all = CollectAllPlacedObjects();
            int grassCount = 0, totalTufts = 0, gatherCount = 0, npcCount = 0, propCount = 0;
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if (p.category == InteractableCategory.GrassPatch)
                {
                    grassCount++;
                    var gp = p.GetComponent<PlacedGrassPatch>();
                    if (gp != null) totalTufts += gp.EstimateTuftCount();
                }
                else if (p.category == InteractableCategory.GatherNode) gatherCount++;
                else if (p.category == InteractableCategory.Npc) npcCount++;
                else propCount++;
            }

            _showManager = EditorGUILayout.Foldout(_showManager, $"4. 已放置物体管理（共 {all.Count} 个）", true, EditorStyles.foldoutHeader);
            if (!_showManager) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField($"草地块 {grassCount}（约 {totalTufts} 株 GPU） | 采集点 {gatherCount} | NPC {npcCount} | 其他 {propCount}", EditorStyles.miniLabel);

            EditorGUILayout.BeginHorizontal();
            _managerFilter = (FilterTab)EditorGUILayout.EnumPopup(_managerFilter, GUILayout.Width(95f));
            _managerSearch = EditorGUILayout.TextField(_managerSearch);
            if (GUILayout.Button("清空筛选", GUILayout.Width(68f)))
                DeleteFilteredObjects(all);
            EditorGUILayout.EndHorizontal();

            _listScroll = EditorGUILayout.BeginScrollView(_listScroll, GUILayout.MaxHeight(190f));
            for (int i = 0; i < all.Count; i++)
            {
                var item = all[i];
                if (item == null || !MatchesManagerFilter(item)) continue;
                EditorGUILayout.BeginHorizontal();
                string label = string.IsNullOrEmpty(item.displayName) ? item.gameObject.name : item.displayName;
                if (GUILayout.Button($"[{item.category}] {label}", EditorStyles.label, GUILayout.ExpandWidth(true)))
                {
                    Selection.activeGameObject = item.gameObject;
                    SceneView.FrameLastActiveSceneView();
                }
                if (GUILayout.Button("定位", GUILayout.Width(42f)))
                {
                    Selection.activeGameObject = item.gameObject;
                    SceneView.FrameLastActiveSceneView();
                }
                if (GUILayout.Button("×", GUILayout.Width(24f)))
                {
                    Undo.DestroyObjectImmediate(item.gameObject);
                    EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                    break;
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void OnSceneGUI(SceneView sceneView)
        {
            if (!_active) return;

            Event e = Event.current;
            HandleHotkeys(e);
            if (!_active) return;

            // Update ground cursor projection
            _hasHover = TryRaycastGround(e.mousePosition, out _hoverPos);
            if (_snapToGrid && _hasHover)
            {
                float g = Mathf.Max(0.25f, _gridSize);
                _hoverPos.x = Mathf.Round(_hoverPos.x / g) * g;
                _hoverPos.z = Mathf.Round(_hoverPos.z / g) * g;
            }

            if (_hasHover)
            {
                bool erasing = _toolMode == ToolMode.Eraser || e.shift;
                DrawPreviewHandle(_hoverPos, erasing);

                // Consume left clicks inside Scene View while active
                int controlId = GUIUtility.GetControlID(FocusType.Passive);
                if (e.type == EventType.Layout)
                {
                    HandleUtility.AddDefaultControl(controlId);
                }
                else if (e.type == EventType.MouseDown && e.button == 0 && !e.alt)
                {
                    _isDraggingPaint = true;
                    _lastPaintPos = _hoverPos;
                    Undo.IncrementCurrentGroup();
                    _dragUndoGroup = Undo.GetCurrentGroup();
                    if (erasing) EraseAt(_hoverPos, _eraserRadius);
                    else PlaceAt(_hoverPos);
                    e.Use();
                }
                else if (e.type == EventType.MouseDrag && e.button == 0 && !e.alt && _isDraggingPaint)
                {
                    if (erasing)
                    {
                        EraseAt(_hoverPos, _eraserRadius);
                        e.Use();
                    }
                    else if (_toolMode == ToolMode.BrushScatter)
                    {
                        float d = Vector3.Distance(
                            new Vector3(_hoverPos.x, 0f, _hoverPos.z),
                            new Vector3(_lastPaintPos.x, 0f, _lastPaintPos.z));
                        if (d >= _brushSpacing)
                        {
                            _lastPaintPos = _hoverPos;
                            PlaceAt(_hoverPos);
                        }
                        e.Use();
                    }
                }
                else if (e.type == EventType.MouseUp && e.button == 0)
                {
                    if (_isDraggingPaint && _dragUndoGroup >= 0)
                    {
                        Undo.CollapseUndoOperations(_dragUndoGroup);
                        _dragUndoGroup = -1;
                    }
                    _isDraggingPaint = false;
                }
            }

            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag)
                sceneView.Repaint();
        }

        private void HandleHotkeys(Event e)
        {
            if (e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.Escape)
            {
                _active = false;
                Repaint();
                e.Use();
            }
            else if (e.keyCode == KeyCode.Q || e.keyCode == KeyCode.LeftBracket)
            {
                _randomYaw = false;
                _yawDeg = Mathf.Repeat(_yawDeg - 15f, 360f);
                Repaint();
                e.Use();
            }
            else if (e.keyCode == KeyCode.E || e.keyCode == KeyCode.RightBracket)
            {
                _randomYaw = false;
                _yawDeg = Mathf.Repeat(_yawDeg + 15f, 360f);
                Repaint();
                e.Use();
            }
            else if (e.keyCode == KeyCode.R)
            {
                _randomYaw = false;
                _yawDeg = UnityEngine.Random.Range(0f, 360f);
                Repaint();
                e.Use();
            }
        }

        private void DrawPreviewHandle(Vector3 pos, bool erasing)
        {
            if (erasing)
            {
                Handles.color = new Color(1f, 0.25f, 0.25f, 0.9f);
                Handles.DrawWireDisc(pos + Vector3.up * 0.08f, Vector3.up, _eraserRadius);
                Handles.color = new Color(1f, 0.25f, 0.25f, 0.16f);
                Handles.DrawSolidDisc(pos + Vector3.up * 0.06f, Vector3.up, _eraserRadius);
                Handles.Label(pos + Vector3.up * 0.9f, $"橡皮擦 ({_eraserRadius:0.0}m)");
                return;
            }

            PlacementTemplate t = GetActiveTemplate();
            Quaternion rot = Quaternion.Euler(0f, _yawDeg, 0f);
            if (_customPrefab == null && t.isGrassPatch)
            {
                Handles.color = new Color(0.35f, 0.96f, 0.38f, 0.95f);
                Matrix4x4 prev = Handles.matrix;
                Handles.matrix = Matrix4x4.TRS(pos + Vector3.up * 0.08f, rot, Vector3.one);
                Handles.DrawWireCube(Vector3.zero, new Vector3(_grassSize.x, 0.12f, _grassSize.y));
                Handles.matrix = prev;
                Handles.Label(pos + Vector3.up * 1.0f, $"{t.label}\n({_hoverPos.x:0.0}, {_hoverPos.z:0.0}) {_grassSize.x:0.0}×{_grassSize.y:0.0}m");
                return;
            }

            InteractableCategory cat = _customPrefab != null ? _customCategory : t.category;
            float r = cat == InteractableCategory.Npc ? _npcTalkRadius
                : cat == InteractableCategory.GatherNode ? _gatherRadius
                : (_toolMode == ToolMode.BrushScatter ? _brushSpacing * 0.5f : 0.8f);

            Color col = cat == InteractableCategory.Npc ? new Color(0.35f, 0.82f, 1f)
                : cat == InteractableCategory.GatherNode ? new Color(1f, 0.72f, 0.20f)
                : new Color(0.45f, 0.95f, 0.55f);

            Handles.color = col;
            Handles.DrawWireDisc(pos + Vector3.up * 0.08f, Vector3.up, r);
            Handles.DrawLine(pos + Vector3.up * 0.12f, pos + Vector3.up * 0.12f + rot * Vector3.forward * 1.0f);
            string nm = _customPrefab != null ? _customPrefab.name : t.label;
            Handles.Label(pos + Vector3.up * 1.1f, $"{nm}\n({_hoverPos.x:0.0}, {_hoverPos.z:0.0}) Y:{_yawDeg:0}°");
        }

        private bool TryRaycastGround(Vector2 mousePos, out Vector3 hitPoint)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(mousePos);
            RaycastHit[] hits = Physics.RaycastAll(ray, 500f);
            if (hits != null && hits.Length > 0)
            {
                Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                for (int i = 0; i < hits.Length; i++)
                {
                    var tr = hits[i].transform;
                    if (tr == null) continue;
                    // Ignore already-placed interactables so we place neatly on the terrain
                    if (tr.GetComponentInParent<PlacedInteractable>() != null) continue;
                    hitPoint = hits[i].point;
                    hitPoint.y += _groundYOffset;
                    return true;
                }
            }

            Plane groundPlane = new Plane(Vector3.up, new Vector3(0f, _fallbackGroundY, 0f));
            if (groundPlane.Raycast(ray, out float enter))
            {
                hitPoint = ray.GetPoint(enter);
                hitPoint.y = _fallbackGroundY + _groundYOffset;
                return true;
            }
            hitPoint = Vector3.zero;
            return false;
        }

        private GameObject PlaceAt(Vector3 worldPos)
        {
            float yaw = _randomYaw ? UnityEngine.Random.Range(0f, 360f) : _yawDeg;
            float scaleMul = _randomScale ? UnityEngine.Random.Range(_scaleRange.x, _scaleRange.y) : 1f;
            PlacementTemplate t = GetActiveTemplate();

            GameObject go;
            InteractableCategory cat = _customPrefab != null ? _customCategory : t.category;
            string prefabPath = _customPrefab != null ? AssetDatabase.GetAssetPath(_customPrefab) : t.prefabPath;
            Transform parent = GetTargetParent(cat);

            if (_customPrefab == null && t.isGrassPatch)
            {
                go = new GameObject($"{t.namePrefix}_{Guid.NewGuid().ToString("N").Substring(0, 4)}");
                go.transform.SetParent(parent, true);
                go.transform.position = worldPos;
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                var patch = go.AddComponent<PlacedGrassPatch>();
                patch.size = _grassSize;
                patch.tuftPitch = _grassPitch;
                patch.cropGroup = _grassCropGroup;
                patch.maxHp = _grassMaxHp;
                patch.regrowSeconds = _grassRegrow;
                patch.randomSeed = UnityEngine.Random.Range(1, 999999);
                patch.RebuildTuftsNow();
            }
            else if (_customPrefab == null && t.category == InteractableCategory.CustomZone)
            {
                go = new GameObject($"{t.namePrefix}_{Guid.NewGuid().ToString("N").Substring(0, 4)}");
                go.transform.SetParent(parent, true);
                go.transform.position = worldPos + Vector3.up * 0.04f;
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                go.transform.localScale = new Vector3(2.4f, 1f, 2.4f);
                var ez = go.AddComponent<EditableItemZone>();
                ez.zoneTag = "custom_zone";
                ez.displayLabel = "自定义交互区";
                ez.EnsureVisualChild();
            }
            else
            {
                GameObject prefab = _customPrefab != null ? _customPrefab : AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null)
                {
                    Debug.LogWarning($"[PlacementEditor] Prefab not found: {prefabPath}");
                    return null;
                }
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                string baseName = _customPrefab != null ? _customPrefab.name : t.namePrefix;
                go.name = $"{baseName}_{Guid.NewGuid().ToString("N").Substring(0, 4)}";
                // Strictly rotate root around Y only (preserves Meshy child -90° upright localRotation!)
                go.transform.position = worldPos;
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

                if (_customPrefab == null && t.targetHeight > 0.05f)
                {
                    NormalizeHeightPreservingRotation(go, t.targetHeight * scaleMul);
                }
                else
                {
                    go.transform.localScale = go.transform.localScale * ((_customPrefab == null ? t.defaultScale : 1f) * scaleMul);
                }

                if (_autoGroundToBounds)
                {
                    SnapBottomToGround(go, worldPos.y);
                }
            }

            var meta = go.GetComponent<PlacedInteractable>() ?? go.AddComponent<PlacedInteractable>();
            meta.category = cat;
            meta.templateId = _customPrefab != null ? "custom" : t.id;
            meta.displayName = _customPrefab != null ? _customPrefab.name : t.label;
            meta.prefabAssetPath = prefabPath ?? "";
            meta.requiredPlotId = _overrideRequiredPlotId ?? "";

            if (cat == InteractableCategory.GatherNode)
            {
                meta.resource = _gatherResource;
                meta.toolType = _gatherTool;
                meta.yieldPerAction = _gatherYield;
                meta.regrowSeconds = _gatherRegrow;
                meta.interactRadius = _gatherRadius;
            }
            else if (cat == InteractableCategory.Npc)
            {
                meta.npcRole = _npcRole;
                meta.npcDialogue = _npcDialogue;
                meta.npcRoamRadius = _npcRoamRadius;
                meta.npcTalkRadius = _npcTalkRadius;
                meta.npcFacePlayer = _npcFacePlayer;
            }

            Undo.RegisterCreatedObjectUndo(go, "Place Interactable");
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return go;
        }

        private void EraseAt(Vector3 pos, float radius)
        {
            var all = CollectAllPlacedObjects();
            float rSq = radius * radius;
            bool deletedAny = false;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var item = all[i];
                if (item == null) continue;
                Vector3 ip = item.transform.position;
                float dx = ip.x - pos.x;
                float dz = ip.z - pos.z;
                if (dx * dx + dz * dz <= rSq)
                {
                    Undo.DestroyObjectImmediate(item.gameObject);
                    deletedAny = true;
                }
            }
            if (deletedAny) EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        private void DeleteFilteredObjects(List<PlacedInteractable> all)
        {
            var targets = new List<GameObject>();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && MatchesManagerFilter(all[i]))
                    targets.Add(all[i].gameObject);
            }
            if (targets.Count == 0) return;
            if (!EditorUtility.DisplayDialog("清空确认", $"确定删除当前筛选下的 {targets.Count} 个已放置物体吗？\n（支持 Ctrl+Z 撤销）", "删除", "取消"))
                return;

            Undo.IncrementCurrentGroup();
            int grp = Undo.GetCurrentGroup();
            for (int i = 0; i < targets.Count; i++)
                Undo.DestroyObjectImmediate(targets[i]);
            Undo.CollapseUndoOperations(grp);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        private void ExportLayoutToJson()
        {
            string safeName = string.IsNullOrWhiteSpace(_layoutName) ? "stage1_custom_layout" : _layoutName.Trim();
            if (!Directory.Exists(LayoutFolder)) Directory.CreateDirectory(LayoutFolder);
            string path = $"{LayoutFolder}/{safeName}.json";

            var all = CollectAllPlacedObjects();
            var records = new List<PlacedInteractable.PlacementRecord>(all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if (p == null) continue;
                var tr = p.transform;
                var rec = new PlacedInteractable.PlacementRecord
                {
                    templateId = p.templateId,
                    displayName = p.displayName,
                    category = (int)p.category,
                    prefabAssetPath = p.prefabAssetPath,
                    requiredPlotId = p.requiredPlotId,
                    posX = tr.position.x,
                    posY = tr.position.y,
                    posZ = tr.position.z,
                    rotY = tr.eulerAngles.y,
                    scaleX = tr.localScale.x,
                    scaleY = tr.localScale.y,
                    scaleZ = tr.localScale.z,
                    resource = (int)p.resource,
                    toolType = (int)p.toolType,
                    toolMinLv = p.toolMinLv,
                    yieldPerAction = p.yieldPerAction,
                    regrowSeconds = p.regrowSeconds,
                    interactRadius = p.interactRadius,
                    npcRole = p.npcRole,
                    npcDialogue = p.npcDialogue,
                    npcRoamRadius = p.npcRoamRadius,
                    npcTalkRadius = p.npcTalkRadius,
                    npcFacePlayer = p.npcFacePlayer
                };

                var gp = p.GetComponent<PlacedGrassPatch>();
                if (gp != null)
                {
                    rec.isGrassPatch = true;
                    rec.grassSizeX = gp.size.x;
                    rec.grassSizeZ = gp.size.y;
                    rec.grassPitch = gp.tuftPitch;
                    rec.grassCropGroup = gp.cropGroup;
                    rec.grassMaxHp = gp.maxHp;
                    rec.grassRegrowSeconds = gp.regrowSeconds;
                    rec.grassTuftScale = gp.tuftBaseScale;
                    rec.grassHeightRatio = gp.tuftHeightRatio;
                }
                records.Add(rec);
            }

            var data = new PlacedInteractable.PlacementLayoutData
            {
                version = 1,
                layoutName = safeName,
                items = records.ToArray()
            };
            File.WriteAllText(path, JsonUtility.ToJson(data, true));
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("导出成功", $"已导出 {records.Count} 个交互物到：\n{path}", "确定");
        }

        private void ImportLayoutFromJson()
        {
            string safeName = string.IsNullOrWhiteSpace(_layoutName) ? "stage1_custom_layout" : _layoutName.Trim();
            string path = $"{LayoutFolder}/{safeName}.json";
            if (!File.Exists(path))
            {
                EditorUtility.DisplayDialog("未找到文件", $"布局文件不存在：\n{path}", "确定");
                return;
            }

            var data = JsonUtility.FromJson<PlacedInteractable.PlacementLayoutData>(File.ReadAllText(path));
            if (data == null || data.items == null) return;

            if (!EditorUtility.DisplayDialog("还原确认", $"即将从 {safeName}.json 还原 {data.items.Length} 个物体。\n是否先清空场景中现有自定义放置物？", "先清空再还原", "直接追加"))
            {
                RestoreRecords(data.items);
                return;
            }

            var existing = CollectAllPlacedObjects();
            Undo.IncrementCurrentGroup();
            int grp = Undo.GetCurrentGroup();
            for (int i = existing.Count - 1; i >= 0; i--)
                if (existing[i] != null) Undo.DestroyObjectImmediate(existing[i].gameObject);
            RestoreRecords(data.items);
            Undo.CollapseUndoOperations(grp);
        }

        private void RestoreRecords(PlacedInteractable.PlacementRecord[] items)
        {
            int count = 0;
            for (int i = 0; i < items.Length; i++)
            {
                var r = items[i];
                if (r == null) continue;
                var cat = (InteractableCategory)r.category;
                Transform parent = GetTargetParent(cat);
                GameObject go;

                if (r.isGrassPatch)
                {
                    go = new GameObject($"PlacedGrass_{i:000}");
                    go.transform.SetParent(parent, true);
                    var gp = go.AddComponent<PlacedGrassPatch>();
                    gp.size = new Vector2(r.grassSizeX, r.grassSizeZ);
                    gp.tuftPitch = r.grassPitch;
                    gp.cropGroup = r.grassCropGroup;
                    gp.maxHp = r.grassMaxHp;
                    gp.regrowSeconds = r.grassRegrowSeconds;
                    gp.tuftBaseScale = r.grassTuftScale;
                    gp.tuftHeightRatio = r.grassHeightRatio;
                    gp.RebuildTuftsNow();
                }
                else if (cat == InteractableCategory.CustomZone)
                {
                    go = new GameObject($"Zone_Custom_{i:000}");
                    go.transform.SetParent(parent, true);
                    var ez = go.AddComponent<EditableItemZone>();
                    ez.zoneTag = "custom_zone";
                    ez.displayLabel = r.displayName;
                    ez.EnsureVisualChild();
                }
                else
                {
                    var prefab = !string.IsNullOrEmpty(r.prefabAssetPath) ? AssetDatabase.LoadAssetAtPath<GameObject>(r.prefabAssetPath) : null;
                    if (prefab == null)
                    {
                        Debug.LogWarning($"[PlacementEditor] Skipped missing prefab: {r.prefabAssetPath}");
                        continue;
                    }
                    go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                    go.name = $"{prefab.name}_{i:000}";
                }

                go.transform.position = new Vector3(r.posX, r.posY, r.posZ);
                go.transform.rotation = Quaternion.Euler(0f, r.rotY, 0f);
                go.transform.localScale = new Vector3(r.scaleX, r.scaleY, r.scaleZ);

                var meta = go.GetComponent<PlacedInteractable>() ?? go.AddComponent<PlacedInteractable>();
                meta.category = cat;
                meta.templateId = r.templateId;
                meta.displayName = r.displayName;
                meta.prefabAssetPath = r.prefabAssetPath;
                meta.requiredPlotId = r.requiredPlotId;
                meta.resource = (RanchV10Resource)r.resource;
                meta.toolType = (RanchV10Tool)r.toolType;
                meta.toolMinLv = r.toolMinLv;
                meta.yieldPerAction = r.yieldPerAction;
                meta.regrowSeconds = r.regrowSeconds;
                meta.interactRadius = r.interactRadius;
                meta.npcRole = r.npcRole;
                meta.npcDialogue = r.npcDialogue;
                meta.npcRoamRadius = r.npcRoamRadius;
                meta.npcTalkRadius = r.npcTalkRadius;
                meta.npcFacePlayer = r.npcFacePlayer;

                Undo.RegisterCreatedObjectUndo(go, "Restore Layout");
                count++;
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"[PlacementEditor] Restored {count} placed objects.");
        }

        private Transform GetTargetParent(InteractableCategory cat)
        {
            if (cat == InteractableCategory.GatherNode && _parentGatherToV103)
            {
                var gatherRoot = GameObject.Find(GatherRootPath);
                if (gatherRoot != null) return gatherRoot.transform;
            }
            var root = GameObject.Find(PlacementRootName);
            if (root == null)
            {
                root = new GameObject(PlacementRootName);
                Undo.RegisterCreatedObjectUndo(root, "Create Placement Root");
            }
            return root.transform;
        }

        private void SyncDefaultsFromTemplate(PlacementTemplate t)
        {
            if (t == null) return;
            _grassSize = t.grassSize;
            _grassCropGroup = t.grassCropGroup;
            _gatherResource = t.resource;
            _gatherTool = t.toolType;
            _gatherYield = t.yieldPerAction;
            _gatherRegrow = t.regrowSeconds;
            _gatherRadius = t.interactRadius;
            _npcRole = t.npcRole;
            _npcDialogue = t.npcDialogue;
            _npcRoamRadius = t.npcRoamRadius;
        }

        private PlacementTemplate GetActiveTemplate()
        {
            _selectedTemplateIndex = Mathf.Clamp(_selectedTemplateIndex, 0, BuiltInTemplates.Length - 1);
            return BuiltInTemplates[_selectedTemplateIndex];
        }

        private bool MatchesManagerFilter(PlacedInteractable item)
        {
            if (_managerFilter == FilterTab.Grass && item.category != InteractableCategory.GrassPatch) return false;
            if (_managerFilter == FilterTab.Stone && item.category != InteractableCategory.GatherNode && item.category != InteractableCategory.Obstacle) return false;
            if (_managerFilter == FilterTab.Flora && item.category != InteractableCategory.GatherNode) return false;
            if (_managerFilter == FilterTab.Npc && item.category != InteractableCategory.Npc) return false;
            if (_managerFilter == FilterTab.Prop && item.category != InteractableCategory.Prop && item.category != InteractableCategory.CustomZone) return false;
            if (!string.IsNullOrWhiteSpace(_managerSearch))
            {
                string key = _managerSearch.Trim();
                bool hit = (item.displayName != null && item.displayName.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                    || item.gameObject.name.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0;
                if (!hit) return false;
            }
            return true;
        }

        private static List<PlacedInteractable> CollectAllPlacedObjects()
        {
            var found = FindObjectsOfType<PlacedInteractable>(true);
            var list = new List<PlacedInteractable>(found.Length);
            for (int i = 0; i < found.Length; i++)
                if (found[i] != null) list.Add(found[i]);
            list.Sort((a, b) => string.CompareOrdinal(a.gameObject.name, b.gameObject.name));
            return list;
        }

        private static bool TryMeasureWorldBounds(GameObject go, out Bounds bounds)
        {
            bounds = default;
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            bool has = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (!has) { bounds = renderers[i].bounds; has = true; }
                else bounds.Encapsulate(renderers[i].bounds);
            }
            return has;
        }

        private static void NormalizeHeightPreservingRotation(GameObject go, float targetHeight)
        {
            if (targetHeight <= 0.05f || !TryMeasureWorldBounds(go, out Bounds b)) return;
            if (b.size.y < 0.01f) return;
            float factor = targetHeight / b.size.y;
            go.transform.localScale = go.transform.localScale * factor;
        }

        private static void SnapBottomToGround(GameObject go, float groundY)
        {
            if (!TryMeasureWorldBounds(go, out Bounds b)) return;
            float dy = groundY - b.min.y;
            if (Mathf.Abs(dy) > 0.001f)
            {
                Vector3 p = go.transform.position;
                p.y += dy;
                go.transform.position = p;
            }
        }
    }
}
#endif
