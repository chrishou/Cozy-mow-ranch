using System;
using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// 独立全局跨关存档（Stage 1–5 永久继承）：不随单关重置/换关清空。
    /// </summary>
    [Serializable]
    public class GlobalSaveData
    {
        public int version = 1;
        public int HighestUnlockedStage = 1;
        public int[] TalentLevels = new int[TalentConfigSO.TalentCount];
        public int GlobalDiamonds;
    }

    [Serializable]
    public class RanchSaveData
    {
        public int version = 1000;
        public long savedAtUnixMs;
        public string savedAtText;

        public int dayCount = 1;
        public float dayTime = 38.5f;
        public bool settledToday;
        public bool stage2Unlocked;
        public int questIdx;
        public int ranchStar = 1;
        public bool freeExploreUnlocked;

        public int gold = 60;
        public int diamonds;
        public int grassLv = 1;
        public int shopCapLv = 1;
        public int bestDailyRevenue;
        public int dailyRevenue;
        public int dailyDiamonds;
        public int[] dailySold = new int[ProductMeta.Count];
        public int[] lifetimeSold = new int[ProductMeta.Count];
        public int lifetimeMowed;
        public int lifetimeTruckOrders;
        public int[] recentNetPerMin;

        public bool hasLastSettlement;
        public int lastSettleDay;
        public int lastSettleRev;
        public int lastSettleWages;
        public int lastSettleNet;
        public int lastSettleDiamonds;
        public bool lastSettleDoubleClaimed;

        // Talents
        public int talentSpeed;
        public int talentWage;
        public int talentShelf;
        public int talentGrass;

        // Mower
        public int atkLv = 1;
        public int radLv = 1;
        public int grassBinLv = 1;
        public int cargoLv = 1;

        // Warehouse & Baler
        public int whLevel = 1;
        public int whCap = 120;
        public int[] whItems = new int[ProductMeta.Count];
        public int balerLevel = 1;
        public int balerHopper;
        public int balerOutBuf;

        // Plots, Pens, Machines, Shelves, Helpers (V9.1: strictly progressive 0 / 110 / 325 / 800G unlock + first-mow surprise)
        public bool[] plotsUnlocked = { true, false, false, false };
        public bool[] plotFirstMowClaimed = { false, false, false, false };
        public PenSaveData[] pens;
        public MachineSaveData[] machines;
        public ShelfSaveData[] shelves;
        public HelperSaveData[] helpers;

        // Player
        public float playerX;
        public float playerZ;
        public int playerGrass;
        public int playerPills;
        public int[] playerBag = new int[ProductMeta.Count];

        // Feeder pickup: preserve the complete in-flight state so loading cannot lose or duplicate grass.
        public int feederGrassStock;
        public int feederSpeedLv = 1;
        public int feederCarriedGrass;
        public string feederState = "idle";
        public float feederX;
        public float feederZ;
        public float feederYawDeg = 90f;
        public float feederDispatchTimer;
        public int feederFeedStep;
        public int[] feederAlloc = new int[3];

        // Truck & Shop trash
        public int truckTodayCount;
        public int shopTrashCount;
        public int pendingCashAmount;

        // V10 独立状态；旧 910 存档没有该字段时会自动使用安全默认值。
        public RanchV10SaveData v10;
    }

    [Serializable]
    public class PenSaveData
    {
        public string key;
        public bool unlocked;
        public int level;
        public int troughLv;
        public float troughGrass;
        public int qtyLv = 1;
        public int animalCount;
        public int groundEggCount;
        public int poopCount;
    }

    [Serializable]
    public class MachineSaveData
    {
        public string key;
        public bool unlocked;
        public int level = 1;
        public int inBuf;
        public int outBuf;
    }

    [Serializable]
    public class ShelfSaveData
    {
        public int id;
        public bool unlocked;
        public int[] items;
    }

    [Serializable]
    public class HelperSaveData
    {
        public string roleId;
        public int count;
        public int speedLv = 1;
    }

    public static class RanchSaveSystem
    {
#if UNITY_EDITOR
        // Headless regression tests must never touch the editor user's PlayerPrefs.
        internal static bool isolatedRun;
        private static string isolatedAuto;
#endif
        private const string AutoKey = "cozy_mow_ranch_unity_autosave_v9";
        private const string GlobalKey = "cozy_mow_ranch_global_save_v1";
        private static string SlotKey(int slot) => $"cozy_mow_ranch_unity_slot_{slot}_v9";

        public static void SaveGlobal(GlobalSaveData data)
        {
            if (data == null) return;
#if UNITY_EDITOR
            if (isolatedRun) return;
#endif
            PlayerPrefs.SetString(GlobalKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static GlobalSaveData LoadGlobal()
        {
#if UNITY_EDITOR
            if (isolatedRun) return new GlobalSaveData();
#endif
            if (!PlayerPrefs.HasKey(GlobalKey)) return new GlobalSaveData();
            try
            {
                var loaded = JsonUtility.FromJson<GlobalSaveData>(PlayerPrefs.GetString(GlobalKey));
                return loaded ?? new GlobalSaveData();
            }
            catch
            {
                return new GlobalSaveData();
            }
        }

        public static void SaveAuto(RanchSaveData data)
        {
            if (data == null) return;
            data.savedAtUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            data.savedAtText = DateTime.Now.ToString("HH:mm:ss");
#if UNITY_EDITOR
            if (isolatedRun) { isolatedAuto = JsonUtility.ToJson(data); return; }
#endif
            PlayerPrefs.SetString(AutoKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static RanchSaveData LoadAuto()
        {
#if UNITY_EDITOR
            if (isolatedRun) return isolatedAuto == null ? null : JsonUtility.FromJson<RanchSaveData>(isolatedAuto);
#endif
            if (!PlayerPrefs.HasKey(AutoKey)) return null;
            try { return JsonUtility.FromJson<RanchSaveData>(PlayerPrefs.GetString(AutoKey)); }
            catch { return null; }
        }

        public static void ClearAuto()
        {
#if UNITY_EDITOR
            if (isolatedRun) { isolatedAuto = null; return; }
#endif
            PlayerPrefs.DeleteKey(AutoKey);
            PlayerPrefs.Save();
        }

        public static void SaveSlot(int slot, RanchSaveData data)
        {
            if (data == null) return;
            data.savedAtUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            data.savedAtText = DateTime.Now.ToString("HH:mm:ss");
            PlayerPrefs.SetString(SlotKey(slot), JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static RanchSaveData LoadSlot(int slot)
        {
            string k = SlotKey(slot);
            if (!PlayerPrefs.HasKey(k)) return null;
            try { return JsonUtility.FromJson<RanchSaveData>(PlayerPrefs.GetString(k)); }
            catch { return null; }
        }
    }
}
