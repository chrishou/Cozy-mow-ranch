using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// Decoupled scene visual reference holder populated by Stage1ArtSceneBuilder.
    /// Keeps 3D art prefabs & transforms cleanly separated from gameplay simulation (agent.md Rule #4).
    /// </summary>
    public class RanchSceneBindings : MonoBehaviour
    {
        [Header("Core Systems")]
        public Light sunLight;
        public CozyCameraFollow cameraFollow;
        public RanchGrassSystem grassSystem;

        [Header("Player & Mower Visuals")]
        public Transform playerRoot;
        public Transform playerFootVisual;
        public Transform playerMowerVisual;
        public Transform mowerBladeVisual;
        public Transform parkedGarageMower;
        public Transform questGuideArrow;
        public ParticleSystem grassClippingFx;

        [Header("Dynamic Scene Roots")]
        public Transform dynamicEntitiesRoot;
        public Transform dynamicPadsRoot;
        public Transform wholesaleTruckVisual;
        public Transform[] penRoots;          // 0=cow, 1=sheep, 2=chicken
        public Transform[] processorVisuals;  // 0=cheese_maker, 1=loom, 2=bakery
        public WorkshopMachineAnimator[] workshopMachineAnimators; // 0=cheese_maker, 1=loom, 2=bakery (zero-rig working anim)
        public Transform[] outputPalletVisuals; // 0=cheese, 1=loom, 2=bakery independent wood pallets (E11)
        public Transform[] troughHayVisuals;  // 0=cow, 1=sheep, 2=chicken trough hay fill visuals (0%->100%)
        public Transform[] shelfVisuals;      // 0..5 stepped 3-tier shelves (E04)
        public Transform[] shelfLockOverlays; // 0..5 in-place translucent unlock frames when locked
        public Transform[] plotLockOverlays;  // 0..3

        [Header("Plan D New Systems (Feeder Truck, Back Drawer, NE Windmill)")]
        public Transform feederTruckVisual;        // F06 Red Feeder Pickup Truck
        public Transform[] feederTruckGrassTiers;  // 0=half, 1=full grass pile inside truck bed
        public Transform playerBackDrawerRoot;     // E12 Back wooden drawer (2x2 per tier stacking)
        public Transform windmillStage2Ring;       // NE Windmill glowing rotating ring on 5-star unlock

        [Header("Editor-Placed Logic Anchors & Zones (Zero Hardcoded Coords!)")]
        public BoxCollider playableAreaBounds;     // Trigger box defining player walkable X/Z bounds
        public BoxCollider grassFieldZone;         // Trigger box defining mower-mounting grass meadow
        public BoxCollider shopInteriorZone;       // Trigger box defining shop interior browse & zoom bounds
        public Transform spPlayer;                 // SP_Player
        public Transform portalStage2;             // Portal_Stage2
        public Transform parkedMowerHome;          // Parked tractor home in NE garage
        public Transform[] penCenters;             // 0=Cow, 1=Sheep, 2=Chicken
        public BoxCollider[] penSafeBounds;        // 0=Cow, 1=Sheep, 2=Chicken (11.0x3.2m safe roam boxes)
        public Transform[] penTroughs;             // 0=Cow, 1=Sheep, 2=Chicken
        public Transform[] interactionPads;        // P01..P15 (15 editable pad anchors)
        public Transform[] outputPallets;          // O01=Bakery, O02=Loom, O03=Cheese
        public Transform[] workshopPositions;      // 0=Bakery, 1=Loom, 2=Cheese
        public Transform[] shelfAnchors;           // S01..S06 (6 editable shelf anchors)
        public Transform cashierPadAnchor;         // P14 open-left cashier pad
        public Transform shopSouthDoorExit;        // Shop south front door exit
        public Transform[] queueSlots;             // WP_Queue_0..3
        public Transform spCustLeft;               // SP_Cust_L
        public Transform spCustRight;              // SP_Cust_R
        public Transform streetLaneWalk;           // South sidewalk pedestrian lane Z
        public Transform streetLaneBike;           // Street bike lane Z
        public Transform streetLaneTrike;          // Street trike lane Z
        public Transform streetLaneCar;            // Street car lane Z
        public Transform[] truckLRouteWaypoints;   // 0=Park, 1=Load, 2=Corner, 3=Chicken, 4=Sheep, 5=Cow

        [Header("Spawnable Art Prefabs (ThirdParty)")]
        public GameObject prefabCow;
        public GameObject prefabSheep;
        public GameObject prefabChicken;
        public GameObject prefabRaccoon;
        public GameObject prefabFarmer;
        public GameObject prefabHelperVet;
        public GameObject prefabHelperSecurity;
        public GameObject prefabHelperCashier;
        public GameObject prefabHelperChicken;
        public GameObject prefabHelperSheep;
        public GameObject prefabHelperCow;
        public GameObject prefabHelperMechanic;
        public GameObject prefabAppleTree;
        public GameObject prefabShopperWoman;
        public GameObject prefabShopperBoy;
        public GameObject prefabShopperGirl;
        public GameObject prefabJeep;
        public GameObject prefabPickup;
        public GameObject prefabBike;
        public GameObject prefabHayBale;
        public GameObject prefabCrate;
        public GameObject prefabTractor;
        public GameObject prefabHarvester;

        [Header("Shared Materials")]
        public Material matPadGold;
        public Material matPadBlue;
        public Material matPadGreen;
        public Material matConfirmRing;
        public Material matBlobShadow;

        [Header("Curated ArtSource Prefabs (V9.0 Upgraded)")]
        public GameObject prefabRidingMower;
        public GameObject prefabTourBus;
        public GameObject prefabRickshaw;
        public GameObject prefabCarSedan;
        public GameObject prefabEgg;
        public GameObject prefabWool;
        public GameObject prefabMilk;
        public GameObject prefabCheese;
        public GameObject prefabCake;
        public GameObject prefabSweater;
        public GameObject prefabDiamond;
        public GameObject prefabCashBundle;
        public GameObject prefabTrash;
        public GameObject prefabPoop;
        public GameObject prefabSyringe;
        public GameObject prefabMegaphone;
        public GameObject prefabBroom;
        public GameObject prefabGrassBasket;

        [Header("V10.3 Meshy Handheld Tools (Optional Scene Binding)")]
        public GameObject prefabToolSickle;
        public GameObject prefabToolAxe;
        public GameObject prefabToolPickaxe;
    }
}
