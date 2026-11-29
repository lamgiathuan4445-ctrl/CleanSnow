using System;
using UnityEngine;
using CleanSnow.Snow;
using CleanSnow.Upgrades;

namespace CleanSnow.Core
{
    /// <summary>
    /// Manages the 4 Arctic map zones (128m x 128m total), unlock states, coin multipliers,
    /// per-zone 98.5% -> 100% auto-completion, and the 100% map clear completion event.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class ZoneManager : MonoBehaviour
    {
        public static ZoneManager Instance { get; private set; }

        [Serializable]
        public class SnowZoneData
        {
            public int zoneIndex;
            public string zoneNameVi;
            public string shortLabelVi;
            public Vector2 minXZ;
            public Vector2 maxXZ;
            public bool isUnlocked;
            public bool isCompleted;
            public int unlockCost;
            public int completionBonusCoins = 100;
            public float targetSnowHeight = 0.4f;
            public float coinValueMultiplier = 1f;

            [NonSerialized] public float totalInitialSnow;
            [NonSerialized] public float remainingSnow;

            public float ClearedPercent
            {
                get
                {
                    if (isCompleted)
                        return 100f;
                    if (totalInitialSnow <= 0.001f)
                        return 0f;
                    return Mathf.Clamp01(1f - (remainingSnow / totalInitialSnow)) * 100f;
                }
            }
        }

        [Header("Zones & Auto-Complete Rule")]
        [SerializeField] private SnowZoneData[] zones;
        [SerializeField] private float autoCompleteThresholdPercent = 98.5f;

        public int ZoneCount => zones != null ? zones.Length : 0;
        public float AutoCompleteThresholdPercent => autoCompleteThresholdPercent;
        public bool AllZonesCompleted { get; private set; }

        public event Action<SnowZoneData> OnZoneUnlocked;
        public event Action<SnowZoneData> OnZoneProgressChanged;
        public event Action<SnowZoneData> OnZoneCompleted;
        public event Action OnAllZonesCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            EnsureDefaultZones();
        }

        public void EnsureDefaultZones()
        {
            if (zones != null && zones.Length == 4)
                return;

            zones = new SnowZoneData[]
            {
                new SnowZoneData
                {
                    zoneIndex = 0,
                    zoneNameVi = "Khu 1 — Sân Nhà Kho",
                    shortLabelVi = "Khu 1/4",
                    minXZ = new Vector2(-64f, -24f),
                    maxXZ = new Vector2(64f, 16f),
                    isUnlocked = true,
                    isCompleted = false,
                    unlockCost = 0,
                    completionBonusCoins = 100,
                    targetSnowHeight = 0.4f,
                    coinValueMultiplier = 1.0f
                },
                new SnowZoneData
                {
                    zoneIndex = 1,
                    zoneNameVi = "Khu 2 — Bãi Tập Kết",
                    shortLabelVi = "Khu 2/4",
                    minXZ = new Vector2(-64f, 16f),
                    maxXZ = new Vector2(64f, 48f),
                    isUnlocked = false,
                    isCompleted = false,
                    unlockCost = 150,
                    completionBonusCoins = 250,
                    targetSnowHeight = 0.7f,
                    coinValueMultiplier = 1.5f
                },
                new SnowZoneData
                {
                    zoneIndex = 2,
                    zoneNameVi = "Khu 3 — Trạm Năng Lượng",
                    shortLabelVi = "Khu 3/4",
                    minXZ = new Vector2(-64f, 48f),
                    maxXZ = new Vector2(64f, 72f),
                    isUnlocked = false,
                    isCompleted = false,
                    unlockCost = 450,
                    completionBonusCoins = 500,
                    targetSnowHeight = 1.0f,
                    coinValueMultiplier = 2.2f
                },
                new SnowZoneData
                {
                    zoneIndex = 3,
                    zoneNameVi = "Khu 4 — Bãi Trực Thăng Bắc Cực",
                    shortLabelVi = "Khu 4/4",
                    minXZ = new Vector2(-64f, 72f),
                    maxXZ = new Vector2(64f, 104f),
                    isUnlocked = false,
                    isCompleted = false,
                    unlockCost = 1000,
                    completionBonusCoins = 1000,
                    targetSnowHeight = 1.3f,
                    coinValueMultiplier = 3.0f
                }
            };
        }

        public SnowZoneData GetZone(int zoneIndex)
        {
            EnsureDefaultZones();
            if (zoneIndex < 0 || zoneIndex >= zones.Length)
                return null;
            return zones[zoneIndex];
        }

        public int GetZoneIndexAtWorldPos(float wx, float wz)
        {
            EnsureDefaultZones();
            for (int i = 0; i < zones.Length; i++)
            {
                SnowZoneData z = zones[i];
                bool inZ = i == zones.Length - 1
                    ? (wz >= z.minXZ.y && wz <= z.maxXZ.y + 0.01f)
                    : (wz >= z.minXZ.y && wz < z.maxXZ.y);

                if (inZ)
                    return i;
            }

            if (zones.Length > 0 && wz < zones[0].minXZ.y)
                return 0;

            return Mathf.Max(0, zones.Length - 1);
        }

        public int GetPlayerCurrentZoneIndex(Vector3 worldPos)
        {
            return GetZoneIndexAtWorldPos(worldPos.x, worldPos.z);
        }

        public bool IsZoneUnlocked(int zoneIndex)
        {
            SnowZoneData z = GetZone(zoneIndex);
            return z != null && z.isUnlocked;
        }

        public bool IsWorldPosUnlocked(float wx, float wz)
        {
            return IsZoneUnlocked(GetZoneIndexAtWorldPos(wx, wz));
        }

        public float GetZoneTargetHeight(int zoneIndex)
        {
            SnowZoneData z = GetZone(zoneIndex);
            return z != null ? z.targetSnowHeight : 0.4f;
        }

        public float GetZoneCoinMultiplier(int zoneIndex)
        {
            SnowZoneData z = GetZone(zoneIndex);
            return z != null ? Mathf.Max(0.1f, z.coinValueMultiplier) : 1.0f;
        }

        public void ResetSnowTotals()
        {
            EnsureDefaultZones();
            AllZonesCompleted = false;

            for (int i = 0; i < zones.Length; i++)
            {
                zones[i].isCompleted = false;
                zones[i].totalInitialSnow = 0f;
                zones[i].remainingSnow = 0f;
            }
        }

        public void RegisterZoneInitialSnow(int zoneIndex, float amount)
        {
            SnowZoneData z = GetZone(zoneIndex);
            if (z == null || amount <= 0f)
                return;

            z.totalInitialSnow += amount;
            z.remainingSnow = z.totalInitialSnow;
        }

        public bool TryUnlockZone(int zoneIndex)
        {
            SnowZoneData z = GetZone(zoneIndex);
            if (z == null || z.isUnlocked)
                return false;

            if (UpgradeManager.Instance == null || !UpgradeManager.Instance.TrySpendCoins(z.unlockCost))
                return false;

            z.isUnlocked = true;
            OnZoneUnlocked?.Invoke(z);
            OnZoneProgressChanged?.Invoke(z);
            return true;
        }

        public void NotifyZoneSnowRemoved(int zoneIndex, float removedSnow)
        {
            SnowZoneData z = GetZone(zoneIndex);
            if (z == null || z.isCompleted || removedSnow <= 0f)
                return;

            z.remainingSnow = Mathf.Max(0f, z.remainingSnow - removedSnow);
            OnZoneProgressChanged?.Invoke(z);

            if (z.totalInitialSnow > 0.001f && z.ClearedPercent >= autoCompleteThresholdPercent)
            {
                CompleteZone(zoneIndex);
            }
        }

        private void CompleteZone(int zoneIndex)
        {
            SnowZoneData z = GetZone(zoneIndex);
            if (z == null || z.isCompleted)
                return;

            z.isCompleted = true;
            z.remainingSnow = 0f;

            if (SnowGridManager.Instance != null)
                SnowGridManager.Instance.ForceClearZone(zoneIndex);

            if (z.completionBonusCoins > 0)
                UpgradeManager.Instance?.AddCoins(z.completionBonusCoins);

            OnZoneProgressChanged?.Invoke(z);
            OnZoneCompleted?.Invoke(z);

            if (!AllZonesCompleted && AreAllZonesComplete())
            {
                AllZonesCompleted = true;
                OnAllZonesCompleted?.Invoke();
            }
        }

        private bool AreAllZonesComplete()
        {
            if (zones == null || zones.Length == 0)
                return false;

            for (int i = 0; i < zones.Length; i++)
            {
                if (!zones[i].isCompleted)
                    return false;
            }

            return true;
        }
    }
}
