using System;
using System.Collections.Generic;
using UnityEngine;
using CleanSnow.Audio;
using CleanSnow.Upgrades;

namespace CleanSnow.Core
{
    /// <summary>
    /// Tracks cumulative snowballs dug across the Ice Planet (Player + SnowBots)
    /// and unlocks tiered Achievement Milestones culminating at 6,000,000 snowballs.
    /// </summary>
    public class AchievementManager : MonoBehaviour
    {
        public static AchievementManager Instance { get; private set; }

        [Serializable]
        public struct MilestoneSpec
        {
            public string id;
            public string titleVi;
            public string descriptionVi;
            public long targetSnowballs;
            public double rewardMoney;
        }

        private static readonly MilestoneSpec[] DefaultMilestones =
        {
            new MilestoneSpec
            {
                id = "m_10",
                titleVi = "Khởi Đầu Giá Lạnh",
                descriptionVi = "Đào thành công 10 cục tuyết đầu tiên trên Hành Tinh Băng.",
                targetSnowballs = 10,
                rewardMoney = 1.0
            },
            new MilestoneSpec
            {
                id = "m_100",
                titleVi = "Tay Cào Chăm Chỉ",
                descriptionVi = "Đào tích lũy 100 cục tuyết.",
                targetSnowballs = 100,
                rewardMoney = 5.0
            },
            new MilestoneSpec
            {
                id = "m_1k",
                titleVi = "Thợ Xúc Tuyết Thực Thụ",
                descriptionVi = "Đào tích lũy 1.000 cục tuyết.",
                targetSnowballs = 1_000,
                rewardMoney = 25.0
            },
            new MilestoneSpec
            {
                id = "m_10k",
                titleVi = "Chinh Phục Bão Tuyết",
                descriptionVi = "Đào tích lũy 10.000 cục tuyết.",
                targetSnowballs = 10_000,
                rewardMoney = 120.0
            },
            new MilestoneSpec
            {
                id = "m_100k",
                titleVi = "Bậc Thầy Băng Giá",
                descriptionVi = "Đào tích lũy 100.000 cục tuyết.",
                targetSnowballs = 100_000,
                rewardMoney = 600.0
            },
            new MilestoneSpec
            {
                id = "m_1m",
                titleVi = "Triệu Phú Tuyết Trắng",
                descriptionVi = "Đào tích lũy 1.000.000 cục tuyết!",
                targetSnowballs = 1_000_000,
                rewardMoney = 2_500.0
            },
            new MilestoneSpec
            {
                id = "m_6m",
                titleVi = "Huyền Thoại 6 Triệu Cục Tuyết",
                descriptionVi = "Đào thành công 6.000.000 cục tuyết — Chinh phục Hành Tinh Băng!",
                targetSnowballs = 6_000_000,
                rewardMoney = 10_000.0
            }
        };

        private readonly HashSet<string> unlockedIds = new HashSet<string>();

        public long TotalSnowballsDug { get; private set; }
        public int UnlockedCount => unlockedIds.Count;
        public int MilestoneCount => DefaultMilestones.Length;

        public event Action<long> OnTotalSnowballsChanged;
        public event Action<MilestoneSpec> OnAchievementUnlocked;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public MilestoneSpec GetMilestone(int index)
        {
            if (index < 0 || index >= DefaultMilestones.Length)
                return default;
            return DefaultMilestones[index];
        }

        public bool IsUnlocked(int index)
        {
            if (index < 0 || index >= DefaultMilestones.Length)
                return false;
            return unlockedIds.Contains(DefaultMilestones[index].id);
        }

        public bool TryGetNextMilestone(out MilestoneSpec next)
        {
            for (int i = 0; i < DefaultMilestones.Length; i++)
            {
                if (!unlockedIds.Contains(DefaultMilestones[i].id))
                {
                    next = DefaultMilestones[i];
                    return true;
                }
            }
            next = DefaultMilestones[DefaultMilestones.Length - 1];
            return false;
        }

        public void RecordSnowballsDug(long count)
        {
            if (count <= 0)
                return;

            TotalSnowballsDug += count;
            OnTotalSnowballsChanged?.Invoke(TotalSnowballsDug);

            for (int i = 0; i < DefaultMilestones.Length; i++)
            {
                MilestoneSpec m = DefaultMilestones[i];
                if (unlockedIds.Contains(m.id))
                    continue;

                if (TotalSnowballsDug >= m.targetSnowballs)
                {
                    unlockedIds.Add(m.id);
                    if (m.rewardMoney > 0.0)
                        UpgradeManager.Instance?.AddMoney(m.rewardMoney);

                    AudioManager.Instance?.PlayKeyReveal();
                    FeedbackManager.Instance?.PlayToolUnlockFeedback();
                    OnAchievementUnlocked?.Invoke(m);
                }
            }
        }

        public static string FormatCount(long value)
        {
            if (value >= 1_000_000)
                return (value / 1_000_000.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "M";
            if (value >= 10_000)
                return (value / 1_000.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "K";
            return value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
