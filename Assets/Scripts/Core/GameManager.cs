using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using CleanSnow.Audio;
using CleanSnow.Snow;
using CleanSnow.UI;

namespace CleanSnow.Core
{
    /// <summary>
    /// Central game loop, mission state, cursor lock management, and victory/restart flow.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public enum GameState
        {
            Playing,
            Victory
        }

        public enum MissionState
        {
            FindCarKey,
            KeySpawned,
            ReturnToCar,
            Completed
        }

        [Header("Scene References")]
        [SerializeField] private UpgradePanelUI upgradePanelUI;
        [SerializeField] private FabricatorTerminal fabricatorTerminal;
        [SerializeField] private VictoryPanelUI victoryPanelUI;
        [SerializeField] private HiddenCarKey hiddenCarKey;
        [SerializeField] private ParkedCar parkedCar;

        public GameState CurrentState { get; private set; } = GameState.Playing;
        public MissionState CurrentMission { get; private set; } = MissionState.FindCarKey;
        public bool HasCarKey { get; private set; }
        public float ElapsedTime { get; private set; }
        public bool IsUpgradePanelOpen { get; private set; }
        public bool IsGameplayInputLocked => CurrentState != GameState.Playing || IsUpgradePanelOpen;

        public event Action<MissionState> OnMissionChanged;
        public event Action OnVictory;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            CurrentState = GameState.Playing;
            CurrentMission = MissionState.FindCarKey;
            HasCarKey = false;
            ElapsedTime = 0f;
            IsUpgradePanelOpen = false;

            if (upgradePanelUI != null)
                upgradePanelUI.SetVisible(false);

            if (fabricatorTerminal == null)
                fabricatorTerminal = FindFirstObjectByType<FabricatorTerminal>();

            if (victoryPanelUI != null)
                victoryPanelUI.Hide();

            if (parkedCar != null)
                parkedCar.gameObject.SetActive(false);

            if (hiddenCarKey != null)
                hiddenCarKey.gameObject.SetActive(false);

            if (SnowGridManager.Instance != null)
            {
                SnowGridManager.Instance.OnMapCleared100Percent -= HandleMapCleared100Percent;
                SnowGridManager.Instance.OnMapCleared100Percent += HandleMapCleared100Percent;
            }

            if (AchievementManager.Instance != null)
            {
                AchievementManager.Instance.OnAchievementUnlocked -= HandleAchievementUnlocked;
                AchievementManager.Instance.OnAchievementUnlocked += HandleAchievementUnlocked;
            }

            SetCursorLocked(true);
            OnMissionChanged?.Invoke(CurrentMission);
        }

        private void OnDestroy()
        {
            if (SnowGridManager.Instance != null)
                SnowGridManager.Instance.OnMapCleared100Percent -= HandleMapCleared100Percent;
            if (AchievementManager.Instance != null)
                AchievementManager.Instance.OnAchievementUnlocked -= HandleAchievementUnlocked;
        }

        private void HandleAchievementUnlocked(AchievementManager.MilestoneSpec milestone)
        {
            if (milestone.targetSnowballs >= 6_000_000 && CurrentState == GameState.Playing)
            {
                HasCarKey = true;
                CompleteIcePlanetVictory();
            }
        }

        private void HandleMapCleared100Percent()
        {
            if (CurrentState != GameState.Playing)
                return;

            HasCarKey = true;
            CompleteIcePlanetVictory();
        }

        private void CompleteIcePlanetVictory()
        {
            if (CurrentState != GameState.Playing)
                return;

            AudioManager.Instance?.PlayKeyReveal();
            TryCompleteGame();
        }

        private void Update()
        {
            if (CurrentState == GameState.Playing)
                ElapsedTime += Time.deltaTime;

            Keyboard kb = Keyboard.current;
            if (kb != null && CurrentState == GameState.Playing)
            {
                if (kb.tabKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame)
                {
                    ToggleUpgradePanel();
                }
                else if (kb.escapeKey.wasPressedThisFrame && IsUpgradePanelOpen)
                {
                    CloseUpgradePanel();
                }
            }

            if (IsGameplayInputLocked)
            {
                if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
                    SetCursorLocked(false);
            }
            else if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                    SetCursorLocked(true);
            }
        }

        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void OpenUpgradePanel()
        {
            if (CurrentState != GameState.Playing)
                return;

            IsUpgradePanelOpen = true;
            if (upgradePanelUI != null)
                upgradePanelUI.SetVisible(true);

            SetCursorLocked(false);
        }

        public void CloseUpgradePanel()
        {
            IsUpgradePanelOpen = false;
            if (upgradePanelUI != null)
                upgradePanelUI.SetVisible(false);

            if (fabricatorTerminal == null)
                fabricatorTerminal = FindFirstObjectByType<FabricatorTerminal>();

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            if (CurrentState == GameState.Playing)
                SetCursorLocked(true);
        }

        public void ToggleUpgradePanel()
        {
            if (IsUpgradePanelOpen)
            {
                CloseUpgradePanel();
                return;
            }

            if (fabricatorTerminal != null)
            {
                Camera cam = Camera.main;
                Vector3 pos = cam != null ? cam.transform.position : Vector3.zero;
                bool insideWarehouse = Mathf.Abs(pos.x) <= 5.5f && pos.z >= -13.5f && pos.z <= 2.5f;
                if (insideWarehouse)
                {
                    fabricatorTerminal.BeginTerminalView();
                    return;
                }
            }

            OpenUpgradePanel();
        }

        public void NotifyKeyCollected()
        {
            if (HasCarKey)
                return;

            HasCarKey = true;
            CurrentMission = MissionState.ReturnToCar;

            if (parkedCar != null)
                parkedCar.SetKeyReadyBeacon(true);

            OnMissionChanged?.Invoke(CurrentMission);
        }

        public void TryCompleteGame()
        {
            if (!HasCarKey || CurrentState != GameState.Playing)
                return;

            CurrentState = GameState.Victory;
            CurrentMission = MissionState.Completed;
            IsUpgradePanelOpen = false;

            if (upgradePanelUI != null)
                upgradePanelUI.SetVisible(false);

            if (fabricatorTerminal == null)
                fabricatorTerminal = FindFirstObjectByType<FabricatorTerminal>();

            SetCursorLocked(false);

            float clearedPct = SnowGridManager.Instance != null ? SnowGridManager.Instance.ClearedPercent : 100f;
            if (victoryPanelUI != null)
                victoryPanelUI.Show(clearedPct, ElapsedTime);

            AudioManager.Instance?.PlayVictory();
            FeedbackManager.Instance?.PlayVictoryFeedback();

            OnMissionChanged?.Invoke(CurrentMission);
            OnVictory?.Invoke();
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SetCursorLocked(true);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
