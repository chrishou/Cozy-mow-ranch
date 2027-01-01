using System;

namespace CozyMowRanch
{
    [Serializable]
    public sealed class RanchV10SaveData
    {
        public int version = 1060;
        public bool chickenFed, firstSale, juiceProduced, tomatoHarvested, tomatoExpansion;
        public int hayInput, hayOutput, helperCarried, storedWheat, rescueMask;
        public float hayTimer, juiceTimer;
        public V10DropSave[] groundDrops;
        public V10WorkshopSave[] workshops;
        public int mowerLevel = 1;
        public int pickLevel = 1;
        public int axeLevel = 1;
        public int canteenLevel;
        public int canteenApples;
        public int[] bag = new int[RanchV10Rules.ResourceCount];
        public int[] barn = new int[RanchV10Rules.ResourceCount];
        public float bagYieldCarry;
        public bool[] unlockedPlots = new bool[RanchV10Rules.PlotGroupCount * RanchV10Rules.PlotsPerGroup];
        public string[] clearedObstacles = Array.Empty<string>();
        public RanchV10PalletSave[] pallets;
        public RanchV10PenSave[] pens;
        public RanchV10MachineSave[] machines;
        public RanchV10ShelfSave[] shelves;
        public RanchV10ConstructionSave[] constructions;
        public RanchV10WorkerSave[] workers;
        public EditablePlotZoneSnapshot[] plotZones;
        public V10FarmTileSave[] farmTiles;
        public bool tomatoNpcRescued;
        public float tomatoNpcStamina = 100f;
        public int tomatoDropZoneCount;
        public int tomatoJuicerInput;
        public int tomatoJuicerOutput;
        public V10TomatoPlantSave[] tomatoPlants;
        public int pendingShopCash;
        public float waterwheelLeft;
        public float riverSpawnTimer = 12f;
        public float wellCooldown;
        public int appleShakeSerial;
        public bool barnBuilt;
        public int cargoOrdersCompleted;
        public int boatVoyagesCompleted;
        public int trainVoyagesCompleted;
        public int goldMowerParts;
    }

    [Serializable]
    public sealed class RanchV10PalletSave
    {
        public string key;
        public int count;
    }

    [Serializable]
    public sealed class RanchV10PenSave
    {
        public string key;
        public int feed;
        public float productionTimer;
    }

    [Serializable]
    public sealed class RanchV10MachineSave
    {
        public string key;
        public bool built;
        public int[] inputs = new int[RanchV10Rules.ResourceCount];
        public float timer;
    }

    [Serializable]
    public sealed class RanchV10ShelfSave
    {
        public int id;
        public bool unlocked;
        public int[] items = new int[RanchV10Rules.ResourceCount];
    }

    [Serializable]
    public sealed class RanchV10ConstructionSave
    {
        public string id;
        public int goldDeposited;
        public int[] deposited = new int[RanchV10Rules.ResourceCount];
        public bool started;
        public bool completed;
        public float remaining;
        public float duration;
        public bool adHalved;
    }

    [Serializable]
    public sealed class RanchV10WorkerSave
    {
        public int assignment;
        public float stamina = 100f;
        public float buffLeft;
    }

    [Serializable]
    public sealed class V10FarmTileSave
    {
        public int group;
        public int tileIndex;
        public int state;
        public float growthProgress;
    }

    [Serializable]
    public sealed class V10DropSave
    {
        public int resource, qty;
        public float x, z;
    }

    [Serializable]
    public sealed class V10WorkshopSave
    {
        public string key;
        public int[] inputs;
        public int activeRecipe;
        public float timer;
    }

    [Serializable]
    public sealed class V10TomatoPlantSave
    {
        public int index;
        public int droppedMask;
        public int stage; // 0=LockedRock, 1=Empty, 2=Seeded, 3=Growing
        public float growth;
    }
}
