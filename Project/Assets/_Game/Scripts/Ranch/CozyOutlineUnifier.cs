using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// Single source of truth for unified warm-brown cartoon outlines across characters, animals,
    /// props, fences, doors, vehicles, machines, trees, and buildings (0 extra SetPass calls:
    /// reuses the existing CozyOutline_Bold on Layer 8 and CozyOutline_Fine on Layer 9).
    /// Excludes only flat ground/roads, hills/mountains, clouds, shadows, glass, glows, VFX, pads, zones, and eyes.
    /// </summary>
    public static class CozyOutlineUnifier
    {
        public const int LayerDefault = 0;
        public const int LayerOutlinedBold = 8; // 0.015 warm brown outline (buildings, vehicles, trees, hero machines)
        public const int LayerOutlinedFine = 9; // 0.0115 warm brown outline (characters, animals, fences, doors, props, items)

        public static int ClassifyRenderer(Renderer r)
        {
            if (r == null) return LayerDefault;
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) return LayerDefault;

            string goName = r.gameObject.name;

            // 1. Exclude transparent / UI / glowing materials (URP RenderObjects outline runs on Opaque queue only anyway)
            Material[] mats = r.sharedMaterials;
            if (mats != null && mats.Length > 0)
            {
                bool hasOpaque = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null) continue;
                    if (m.renderQueue >= 2450) continue;
                    string mn = m.name;
                    if (mn.Contains("Glow") || mn.Contains("LanternGlass") || mn.Contains("Cloud")
                        || mn.Contains("BlobShadow") || mn.Contains("InteractRing") || mn.Contains("SquareZone"))
                        continue;
                    hasOpaque = true;
                    break;
                }
                if (!hasOpaque) return LayerDefault;
            }

            // 2. Check object name + up to 5 ancestor names (zero string allocation for full path!)
            if (ShouldExcludeName(goName)) return LayerDefault;

            bool isBold = IsBoldName(goName);
            Transform p = r.transform.parent;
            for (int depth = 0; depth < 5 && p != null; depth++, p = p.parent)
            {
                string pn = p.name;
                if (ShouldExcludeName(pn)) return LayerDefault;
                if (!isBold && IsBoldName(pn)) isBold = true;
            }

            // 3. Keep tiny attached details on Fine so they don't bloat into solid brown blobs
            if (goName.StartsWith("Apple_") || goName == "OccupationalHat" || goName.Contains("Hat_")
                || goName.StartsWith("Item_") || goName.StartsWith("Cash") || goName.StartsWith("Egg")
                || goName.StartsWith("Poop") || goName.StartsWith("Trash") || goName.StartsWith("PalletSample"))
            {
                return LayerOutlinedFine;
            }

            return isBold ? LayerOutlinedBold : LayerOutlinedFine;
        }

        private static bool ShouldExcludeName(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            return n.Contains("BlobShadow")
                || n.Contains("ContactShadow")
                || n.Contains("GlowSpot")
                || n.Contains("NightGlow")
                || n.Contains("LanternGlass")
                || n.Contains("OvenMouthGlow")
                || n.Contains("WorkingFX")
                || n.Contains("SmokePuff")
                || n.Contains("GrassClippingFX")
                || n.Contains("LowPolyCloud")
                || n.Contains("CloudShadow")
                || n.Contains("01_Environment_Ground")
                || n.Contains("06b_Beveled_Floor_Pads")
                || n.Contains("06c_WorldPadLabelsCanvas")
                || n.Contains("09_GrassField_Instanced")
                || n.Contains("15_ItemDropZones_Editable")
                || n.Contains("PlanD_MacroTerrainPlane")
                || n.Contains("OuterMeadowSkirt")
                || n.Contains("A09_CobblestonePlaza")
                || n.Contains("A12_AnimalPad")
                || n.Contains("PenFloor_")
                || n.Contains("ShopFloor")
                || n.Contains("TruckBay")
                || n.Contains("BayFloor")
                || n.Contains("NorthSidewalk")
                || n.Contains("AsphaltRoad")
                || n.Contains("SouthRoadExtension")
                || n.Contains("RoadDash_")
                || n.Contains("SunnyHill")
                || n.Contains("DistantHill")
                || n.Contains("Mountain")
                || n.Contains("Foothill")
                || n.Contains("SnowCap")
                || n.Contains("PadIcon_")
                || n.Contains("PadLabel_")
                || n.Contains("FloorPad_")
                || n.Contains("ZoneVisualQuad")
                || n.Contains("FX_")
                || n.Contains("ShelfLockOverlay")
                || n.Contains("PlotLockOverlay")
                || n.Contains("QuestGuideArrow")
                || n.Contains("Stage2GateBase")
                || n.Contains("PortalGlowPad")
                || n.Contains("Windmill_Stage2_Ring")
                || n.Contains("RingSeg_")
                || n.Contains("BeanEye")
                || n.Contains("Eye_L")
                || n.Contains("Eye_R")
                || n.Contains("Pupil")
                || n == "Shadow"
                || n == "Mesh_LanternGlass"
                || n.StartsWith("Puff_");
        }

        private static bool IsBoldName(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            return n.Contains("BigBarn")
                || n.Contains("RedBarn")
                || n.Contains("Warehouse")
                || n.Contains("Silo")
                || n.Contains("Windmill")
                || n.Contains("WorkshopShell")
                || n.Contains("ChickenCoop")
                || n.Contains("BlueRoofGarage")
                || n.Contains("BlueGarage")
                || n.Contains("MowerGarage")
                || n.Contains("TractorBarn")
                || n.Contains("FeederPickup")
                || n.Contains("GrassPickup")
                || n.Contains("Wholesale_Truck")
                || n.Contains("BlueTruck")
                || n.Contains("ParkedGarageMower")
                || n.Contains("RidingMower")
                || n.Contains("CombineHarvester")
                || n.Contains("GoldenHarvester")
                || n.Contains("TourBus")
                || n.Contains("StreetCar")
                || n.Contains("CarSedan")
                || n.Contains("Processor_")
                || n.Contains("BakeryOven")
                || n.Contains("LoomMachine")
                || n.Contains("CheeseMachine")
                || n.Contains("ShopAwning")
                || n.Contains("ShopNorthWall")
                || n.Contains("ShopWestWall")
                || n.Contains("ShopEastWall")
                || n.Contains("ShopShell")
                || n.Contains("E03_ShopShell")
                || n.Contains("NorthTree_")
                || n.Contains("AppleTree")
                || n.Contains("WestEdgeTree")
                || n.Contains("EastEdgeTree")
                || n.Contains("ThatchAwning")
                || n.Contains("ShopShelf")
                || n.Contains("CashierCounter");
        }

        public static void ApplyToSingle(Renderer r)
        {
            if (r == null) return;
            int target = ClassifyRenderer(r);
            if (r.gameObject.layer != target) r.gameObject.layer = target;
        }

        public static void ApplyToHierarchy(Transform root, string rootNameHint = null)
        {
            if (root == null) return;
            var rends = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                ApplyToSingle(rends[i]);
            }
        }

        /// <summary>One-shot startup pass unifying every opaque character, animal, prop, fence, door, vehicle & building.</summary>
        public static int ApplyToScene()
        {
            int changed = 0;
            var rends = Object.FindObjectsOfType<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                Renderer r = rends[i];
                if (r == null) continue;
                int target = ClassifyRenderer(r);
                if (r.gameObject.layer != target)
                {
                    r.gameObject.layer = target;
                    changed++;
                }
            }
            return changed;
        }
    }
}
