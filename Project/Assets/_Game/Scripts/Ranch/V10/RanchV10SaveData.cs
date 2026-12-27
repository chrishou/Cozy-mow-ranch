using System;

namespace CozyMowRanch
{
    [Serializable]
    public sealed class RanchV10SaveData
    {
        public int version = 1030;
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
}
