using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    public struct AdQuotaStatus
    {
        public bool Available;
        public int Remaining;
        public int Cap;
        public string Reason;
    }

    /// <summary>
    /// Platform-agnostic Rewarded Video abstraction (agent.md redline: pure IAA, zero Banner/Interstitial).
    /// Editor uses MockAdService; Phase 1 swaps in Douyin/WeChat SDK; Phase 2 swaps in AppLovin MAX.
    /// </summary>
    public interface IAdService
    {
        AdQuotaStatus CheckQuota(string slotKey, bool isFieldPickup);
        float GetCooldownLeft(string slotKey);
        void ShowRewardedAd(string slotKey, bool isFieldPickup, Action<bool> onComplete);
        void TickCooldowns(float dt);
    }

    public class MockAdService : IAdService
    {
        private const string PrefsKey = "cozy_mow_ranch_realday_ads_v9";
        private readonly MonetizationAndOfflineConfig _cfg;
        private AdPersistData _data;
        private readonly Dictionary<string, float> _cds = new Dictionary<string, float>();
        private float _saveTimer;

        [Serializable]
        private class AdPersistData
        {
            public string date;
            public int settlement_2x;
            public int offline_2x;
            public int tour_bus;
            public int wholesale_2x;
            public int free_diamonds_25;
            public int field_shared;
        }

        public MockAdService(MonetizationAndOfflineConfig cfg)
        {
            _cfg = cfg;
            LoadOrResetForToday();
        }

        private static string TodayKey() => DateTime.UtcNow.ToString("yyyy-MM-dd");

        private void LoadOrResetForToday()
        {
            string today = TodayKey();
            if (PlayerPrefs.HasKey(PrefsKey))
            {
                try
                {
                    var loaded = JsonUtility.FromJson<AdPersistData>(PlayerPrefs.GetString(PrefsKey));
                    if (loaded != null && loaded.date == today)
                    {
                        _data = loaded;
                        return;
                    }
                }
                catch { }
            }
            _data = new AdPersistData { date = today };
        }

        private void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(_data));
            PlayerPrefs.Save();
        }

        private int GetCount(string slotKey, bool isField)
        {
            if (isField) return _data.field_shared;
            switch (slotKey)
            {
                case "settlement_2x": return _data.settlement_2x;
                case "offline_2x": return _data.offline_2x;
                case "tour_bus": return _data.tour_bus;
                case "wholesale_2x": return _data.wholesale_2x;
                case "free_diamonds_25": return _data.free_diamonds_25;
                default: return 0;
            }
        }

        private void IncrementCount(string slotKey, bool isField)
        {
            if (isField) { _data.field_shared++; return; }
            switch (slotKey)
            {
                case "settlement_2x": _data.settlement_2x++; break;
                case "offline_2x": _data.offline_2x++; break;
                case "tour_bus": _data.tour_bus++; break;
                case "wholesale_2x": _data.wholesale_2x++; break;
                case "free_diamonds_25": _data.free_diamonds_25++; break;
            }
        }

        private void GetCapAndCd(string slotKey, bool isField, out int cap, out float cd)
        {
            if (isField)
            {
                cap = _cfg != null && _cfg.field_pickup_ads != null ? _cfg.field_pickup_ads.shared_real_day_cap : 10;
                cd = 15f;
                return;
            }
            var m = _cfg != null ? _cfg.main_rewarded_ads : null;
            switch (slotKey)
            {
                case "settlement_2x": cap = m?.settlement_2x?.real_day_cap ?? 5; cd = m?.settlement_2x?.cooldown_sec ?? 180f; break;
                case "offline_2x":    cap = m?.offline_2x?.real_day_cap ?? 5;    cd = m?.offline_2x?.cooldown_sec ?? 180f; break;
                case "tour_bus":      cap = m?.tour_bus?.real_day_cap ?? 4;      cd = m?.tour_bus?.cooldown_sec ?? 240f; break;
                case "wholesale_2x":  cap = m?.wholesale_2x?.real_day_cap ?? 5;  cd = m?.wholesale_2x?.cooldown_sec ?? 180f; break;
                case "free_diamonds_25": cap = 5; cd = 120f; break;
                default: cap = 5; cd = 180f; break;
            }
        }

        public float GetCooldownLeft(string slotKey)
        {
            return _cds.TryGetValue(slotKey, out float cdLeft) && cdLeft > 0f ? cdLeft : 0f;
        }

        public AdQuotaStatus CheckQuota(string slotKey, bool isFieldPickup)
        {
            if (_data.date != TodayKey()) LoadOrResetForToday();

            if (_cds.TryGetValue(slotKey, out float cdLeft) && cdLeft > 0.1f)
            {
                return new AdQuotaStatus { Available = false, Reason = $"冷却中 ({Mathf.CeilToInt(cdLeft)}s)" };
            }

            GetCapAndCd(slotKey, isFieldPickup, out int cap, out _);
            int used = GetCount(slotKey, isFieldPickup);
            if (used >= cap)
            {
                return new AdQuotaStatus { Available = false, Remaining = 0, Cap = cap, Reason = $"今日次数已满 ({used}/{cap})" };
            }

            return new AdQuotaStatus { Available = true, Remaining = cap - used, Cap = cap, Reason = string.Empty };
        }

        public void ShowRewardedAd(string slotKey, bool isFieldPickup, Action<bool> onComplete)
        {
            var q = CheckQuota(slotKey, isFieldPickup);
            if (!q.Available)
            {
                onComplete?.Invoke(false);
                return;
            }

            GetCapAndCd(slotKey, isFieldPickup, out _, out float cd);
            IncrementCount(slotKey, isFieldPickup);
            _cds[slotKey] = cd;
            Save();
            onComplete?.Invoke(true);
        }

        private readonly List<string> _keysBuf = new List<string>(8);

        public void TickCooldowns(float dt)
        {
            if (_cds.Count == 0) return;
            _keysBuf.Clear();
            foreach (var kv in _cds) _keysBuf.Add(kv.Key);
            for (int i = 0; i < _keysBuf.Count; i++)
            {
                string k = _keysBuf[i];
                float v = _cds[k] - dt;
                if (v <= 0f) _cds.Remove(k);
                else _cds[k] = v;
            }
            _saveTimer += dt;
            if (_saveTimer >= 5f) { _saveTimer = 0f; }
        }
    }
}
