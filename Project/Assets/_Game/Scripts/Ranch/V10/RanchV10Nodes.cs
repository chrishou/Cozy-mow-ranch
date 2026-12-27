using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>启动阶段一次性解析 V10 / V10.3 固定路径；运行期只读缓存，不执行 Find。</summary>
    public sealed class RanchV10Nodes
    {
        public const string BindingRoot = "17_V10_BindingNodes";
        public const string CanteenRoot = "16_V10_World_Terrain_And_Landmarks/Landmarks_SouthBank/StaffCanteen_Root";

        public readonly Dictionary<string, Transform> Pads = new Dictionary<string, Transform>(36);
        public readonly Dictionary<string, Transform> Pallets = new Dictionary<string, Transform>(20);
        public readonly Dictionary<string, Transform> Obstacles = new Dictionary<string, Transform>(24);
        public readonly Transform[] SubPlots = new Transform[RanchV10Rules.PlotGroupCount * RanchV10Rules.PlotsPerGroup];
        public readonly Transform[] GrassAnchors = new Transform[RanchV10Rules.CropPlotCount];
        public readonly Bounds[] SubPlotBounds = new Bounds[RanchV10Rules.PlotGroupCount * RanchV10Rules.PlotsPerGroup];
        public readonly Transform[] CanteenLevels = new Transform[4];
        public readonly List<EditablePlotZone> PlotZones = new List<EditablePlotZone>(24);
        public Transform CashZone { get; private set; }
        public Transform Canteen { get; private set; }
        public Transform WaterwheelPivot { get; private set; }
        public Transform SawBladePivot { get; private set; }
        public Transform Stage2WoodenArch { get; private set; }
        public Transform ConstructionSiteCanteen { get; private set; }
        public Transform ConstructionSiteBakery { get; private set; }
        public Transform ConstructionSiteLoom { get; private set; }
        public Transform ConstructionSiteCheese { get; private set; }
        public Transform GatherNodesRoot { get; private set; }
        public Transform HubBoatVisual { get; private set; }
        public Transform HubTrainVisual { get; private set; }
        public Transform ShopQueueOrigin { get; private set; }
        public int MissingNodeCount { get; private set; }

        public void Resolve()
        {
            Pads.Clear(); Pallets.Clear(); Obstacles.Clear(); PlotZones.Clear();
            MissingNodeCount = 0;

            string[] corePads =
            {
                "Pad_Shelf_1", "Pad_Shelf_2", "Pad_Shelf_3", "Pad_Shelf_4", "Pad_Shelf_5", "Pad_Shelf_6",
                "Pad_Feeder_Chicken", "Pad_Feeder_Sheep", "Pad_Feeder_Cow",
                "Pad_Machine_Bakery", "Pad_Machine_Sawmill", "Pad_Machine_Loom", "Pad_Machine_Cheese",
                "Pad_Blacksmith", "Pad_Canteen", "Pad_Well", "Pad_Waterwheel", "Pad_Bridge_Left", "Pad_Bridge_Right", "Pad_Barn"
            };
            for (int i = 0; i < corePads.Length; i++) Pads[corePads[i]] = Find(BindingRoot + "/Pads/" + corePads[i]);

            // V10.3 新增功能交互点（可选解析，不计入旧版 MissingNodeCount 警告）
            string[] v103Pads =
            {
                "Pad_Machine_Kiln", "Pad_Machine_Smelter", "Pad_Machine_Rope", "Pad_Machine_JamOil",
                "Pad_FishingDock", "Pad_CargoCart", "Pad_RvTrial",
                "Pad_Hub_BoatSupply", "Pad_Hub_TrainCoal", "Pad_Hub_Subway"
            };
            for (int i = 0; i < v103Pads.Length; i++)
            {
                Transform tr = FindOptional(BindingRoot + "/Pads/" + v103Pads[i]);
                if (tr != null) Pads[v103Pads[i]] = tr;
            }

            for (int i = 0; i < RanchV10Rules.PalletCount; i++)
            {
                string key = RanchV10Rules.PalletNames[i];
                Transform tr = i < 12 ? Find(BindingRoot + "/Pallets/Slot_Pallet_" + key) : FindOptional(BindingRoot + "/Pallets/Slot_Pallet_" + key);
                Pallets[key] = tr;
            }
            CashZone = Find(BindingRoot + "/Zones/Zone_Cash_Shop");
            ShopQueueOrigin = FindOptional(BindingRoot + "/Zones/Shop_Queue_Origin");
            Canteen = Find(CanteenRoot);
            for (int i = 0; i < 4; i++) CanteenLevels[i] = Find(CanteenRoot + "/Canteen_Lv" + (i + 1));

            for (int g = 0; g < RanchV10Rules.PlotGroupCount; g++)
            {
                string group = RanchV10Rules.CropGroupNames[g];
                for (int s = 0; s < 3; s++)
                {
                    int index = PlotIndex(g, s);
                    string plotName = $"SubPlot_{group}_{s + 1}";
                    SubPlots[index] = Find($"{BindingRoot}/SubPlots/PlotGroup_{group}/{plotName}");
                    if (g < 3)
                    {
                        GrassAnchors[index] = Find($"{BindingRoot}/GrassBounds/GrassBounds_{group}/Anchor_Grass_{group}_{s + 1}");
                        SubPlotBounds[index] = MeasureBounds(GrassAnchors[index] != null ? GrassAnchors[index] : SubPlots[index]);
                    }
                    else SubPlotBounds[index] = MeasureBounds(SubPlots[index]);
                    if (s > 0)
                    {
                        string obstacleName = $"Obstacles_{group}_{s + 1}";
                        Obstacles[obstacleName] = Find($"{BindingRoot}/SubPlots/PlotGroup_{group}/{obstacleName}");
                    }
                }
            }
            Obstacles["Obstacles_Bridge_Left"] = FindOptional(BindingRoot + "/SubPlots/Obstacles_Bridge_Left");
            Obstacles["Obstacles_Bridge_Right"] = FindOptional(BindingRoot + "/SubPlots/Obstacles_Bridge_Right");

            WaterwheelPivot = FindOptional("16_V10_World_Terrain_And_Landmarks/Creek_Axis/Waterwheel/Model/MeshBody/Pivot_Wheel")
                ?? FindOptional("16_V10_World_Terrain_And_Landmarks/Waterwheel/Pivot_Wheel")
                ?? FindOptional("Waterwheel/Pivot_Wheel");
            SawBladePivot = FindOptional("16_V10_World_Terrain_And_Landmarks/Landmarks_SouthBank/OpenAir_Sawmill/Model/MeshBody/Pivot_SawBlade")
                ?? FindOptional("16_V10_World_Terrain_And_Landmarks/OpenAir_Sawmill/Pivot_SawBlade")
                ?? FindOptional("OpenAir_Sawmill/Pivot_SawBlade");
            Stage2WoodenArch = FindOptional("16_V10_World_Terrain_And_Landmarks/Stage2_WoodenArch");
            ConstructionSiteCanteen = FindOptional(CanteenRoot + "/ConstructionSite_Canteen");
            ConstructionSiteBakery = FindOptional("05_Ranch_Facilities_And_Zones/ConstructionSite_Bakery");
            ConstructionSiteLoom = FindOptional("05_Ranch_Facilities_And_Zones/ConstructionSite_Loom");
            ConstructionSiteCheese = FindOptional("05_Ranch_Facilities_And_Zones/ConstructionSite_Cheese");

            GatherNodesRoot = FindOptional("16_V10_World_Terrain_And_Landmarks/V103_GatherNodes");
            HubBoatVisual = FindOptional("16_V10_World_Terrain_And_Landmarks/V103_Hubs/Hub_BoatPier/Boat_Animated");
            HubTrainVisual = FindOptional("16_V10_World_Terrain_And_Landmarks/V103_Hubs/Hub_NorthTrainStation/Train_Animated");

            // 一次性收集场景内所有 EditablePlotZone（仅运行初始化时执行一次）
            var zones = UnityEngine.Object.FindObjectsOfType<EditablePlotZone>(true);
            for (int i = 0; i < zones.Length; i++)
            {
                if (zones[i] != null && !string.IsNullOrEmpty(zones[i].plotId))
                    PlotZones.Add(zones[i]);
            }
            PlotZones.Sort((a, b) => a.unlockDay != b.unlockDay ? a.unlockDay.CompareTo(b.unlockDay) : string.CompareOrdinal(a.plotId, b.plotId));
        }

        public static int PlotIndex(int group, int subplot) => group * RanchV10Rules.PlotsPerGroup + subplot;

        public Vector3 PadPosition(string key)
        {
            return Pads.TryGetValue(key, out Transform pad) && pad != null ? pad.position : Vector3.zero;
        }

        public bool TryPadPosition(string key, out Vector3 position)
        {
            if (Pads.TryGetValue(key, out Transform pad) && pad != null)
            {
                position = pad.position;
                return true;
            }
            position = Vector3.zero;
            return false;
        }

        public Vector3 PalletPosition(int resource)
        {
            int idx = RanchV10Rules.FindPalletIndexForResource(resource);
            if (idx >= 0 && idx < RanchV10Rules.PalletNames.Length &&
                Pallets.TryGetValue(RanchV10Rules.PalletNames[idx], out Transform pallet) && pallet != null)
                return pallet.position;
            return Vector3.zero;
        }

        private Transform Find(string path)
        {
            Transform found = FindOptional(path);
            if (found == null) MissingNodeCount++;
            return found;
        }

        private static Transform FindOptional(string path)
        {
            int split = path.IndexOf('/');
            string rootName = split >= 0 ? path.Substring(0, split) : path;
            GameObject root = GameObject.Find(rootName);
            Transform found = root == null ? null : root.transform;
            if (found != null && split >= 0) found = found.Find(path.Substring(split + 1));
            return found;
        }

        public static Bounds MeasureBounds(Transform root)
        {
            if (root == null) return new Bounds(Vector3.zero, new Vector3(4f, 0.1f, 4f));
            bool found = false;
            Bounds bounds = new Bounds(root.position, Vector3.zero);
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (!found) { bounds = renderers[i].bounds; found = true; }
                else bounds.Encapsulate(renderers[i].bounds);
            }
            if (!found)
            {
                var colliders = root.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < colliders.Length; i++)
                {
                    if (colliders[i] == null) continue;
                    if (!found) { bounds = colliders[i].bounds; found = true; }
                    else bounds.Encapsulate(colliders[i].bounds);
                }
            }
            if (!found || bounds.size.x < 0.2f || bounds.size.z < 0.2f)
            {
                Vector3 size = bounds.size;
                size.x = Mathf.Max(4f, size.x);
                size.z = Mathf.Max(4f, size.z);
                size.y = Mathf.Max(0.1f, size.y);
                bounds = new Bounds(root.position, size);
            }
            bounds.center = new Vector3(bounds.center.x, root.position.y + 0.04f, bounds.center.z);
            return bounds;
        }
    }
}
