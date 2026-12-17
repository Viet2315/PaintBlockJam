using System.Collections.Generic;
using PaintBlockJam.Data;
using PaintBlockJam.UI;
using UnityEngine;

namespace PaintBlockJam.Core
{
    public enum PuzzlePlayState
    {
        LevelSelect,
        Playing,
        Win,
        TimeOut
    }

    /// <summary>
    /// Điều phối vòng lặp Paint Block Jam (12 Level):
    /// - Quản lý Đồng hồ đếm ngược, Đếm bước & Chấm 1–3 Sao theo Optimal Moves
    /// - Quản lý 3 Booster (Undo, Freeze +15s, Hammer) & Fail Offer (+20s khi hết giờ)
    /// - Khóa 120 FPS mượt mà & rung nhẹ camera khi thoát khối / nhuộm sơn!
    /// </summary>
    public class PaintBlockManager : MonoBehaviour
    {
        public static PaintBlockManager Instance { get; private set; }

        public PaintBlockBoard board;
        public PaintBlockHUD hud;
        public Camera mainCamera;

        public const int FailOfferExtraSeconds = 20;
        public const int FailOfferCost = 40;
        public const int BoosterRefillCost = 35;

        public List<LevelDefinition> Levels { get; private set; }
        public int CurrentLevelIndex { get; private set; }
        public LevelDefinition CurrentLevel => (Levels != null && CurrentLevelIndex >= 0 && CurrentLevelIndex < Levels.Count) ? Levels[CurrentLevelIndex] : null;
        public PuzzlePlayState State { get; private set; } = PuzzlePlayState.LevelSelect;

        public float TimeRemaining { get; private set; }
        public float FreezeTimer { get; private set; }

        private int _lastWarnSec = -1;
        private float _shakeIntensity;
        private Vector3 _baseCamPos;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 120;
            PuzzleProgressStore.Load();
            Levels = PaintBlockLevelCatalog.BuildAllLevels();
        }

        private void Start()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera != null) _baseCamPos = mainCamera.transform.position;

            board.Initialize(mainCamera);
            board.OnMovesChanged += m => hud?.RefreshGameplayHUD();
            board.OnFeedbackToast += msg => hud?.ShowToast(msg);
            board.OnLevelCleared += HandleLevelCleared;
            board.OnScreenShake += amt => _shakeIntensity = Mathf.Max(_shakeIntensity, amt);
            board.OnHammerConsumed += HandleHammerConsumed;

            ShowLevelSelect();
        }

        public void ShowLevelSelect()
        {
            State = PuzzlePlayState.LevelSelect;
            board.InputLocked = true;
            board.HammerModeActive = false;
            hud?.ShowLevelSelect(Levels);
        }

        public void StartLevel(int index)
        {
            if (Levels == null || Levels.Count == 0) return;
            CurrentLevelIndex = Mathf.Clamp(index, 0, Levels.Count - 1);
            var def = CurrentLevel;

            State = PuzzlePlayState.Playing;
            TimeRemaining = def.timeLimitSeconds;
            FreezeTimer = 0f;
            _lastWarnSec = -1;

            board.LoadLevel(def);
            board.InputLocked = false;
            hud?.ShowGameplay(def);
            hud?.RefreshGameplayHUD();
        }

        public void RetryLevel() => StartLevel(CurrentLevelIndex);

        public void NextLevel()
        {
            if (CurrentLevelIndex + 1 < Levels.Count) StartLevel(CurrentLevelIndex + 1);
            else ShowLevelSelect();
        }

        public void UseUndoBooster()
        {
            if (State != PuzzlePlayState.Playing) return;
            if (board.UndoStackCount == 0)
            {
                hud?.ShowToast("Chưa có nước đi nào để hoàn tác!");
                return;
            }

            var save = PuzzleProgressStore.Data;
            if (save.undoBoosters > 0)
            {
                save.undoBoosters--;
                PuzzleProgressStore.Save();
                board.UndoLastMove();
                hud?.RefreshGameplayHUD();
            }
            else if (save.coins >= BoosterRefillCost)
            {
                save.coins -= BoosterRefillCost;
                PuzzleProgressStore.Save();
                board.UndoLastMove();
                hud?.ShowToast($"Dùng Undo (-{BoosterRefillCost} xu)");
                hud?.RefreshGameplayHUD();
            }
            else
            {
                hud?.ShowToast($"Hết lượt Undo (cần {BoosterRefillCost} xu)!");
            }
        }

        public void UseFreezeBooster()
        {
            if (State != PuzzlePlayState.Playing) return;
            var save = PuzzleProgressStore.Data;
            if (save.freezeBoosters > 0)
            {
                save.freezeBoosters--;
            }
            else if (save.coins >= BoosterRefillCost)
            {
                save.coins -= BoosterRefillCost;
            }
            else
            {
                hud?.ShowToast($"Hết Freeze (cần {BoosterRefillCost} xu)!");
                return;
            }

            PuzzleProgressStore.Save();
            FreezeTimer = 15f;
            PaintBlockAudio.Instance?.PlayFreeze();
            hud?.ShowToast("❄ ĐÓNG BĂNG ĐỒNG HỒ 15 GIÂY!");
            hud?.RefreshGameplayHUD();
        }

        public void ToggleHammerBooster()
        {
            if (State != PuzzlePlayState.Playing) return;
            if (board.HammerModeActive)
            {
                board.HammerModeActive = false;
                hud?.ShowToast("Đã hủy chọn Búa.");
                hud?.RefreshGameplayHUD();
                return;
            }

            var save = PuzzleProgressStore.Data;
            if (save.hammerBoosters <= 0 && save.coins < BoosterRefillCost)
            {
                hud?.ShowToast($"Hết Búa (cần {BoosterRefillCost} xu)!");
                return;
            }

            board.HammerModeActive = true;
            hud?.ShowToast("🔨 CHẠM VÀO 1 KHỐI BẤT KỲ ĐỂ ĐẬP VỠ!");
            hud?.RefreshGameplayHUD();
        }

        private void HandleHammerConsumed()
        {
            var save = PuzzleProgressStore.Data;
            if (save.hammerBoosters > 0) save.hammerBoosters--;
            else if (save.coins >= BoosterRefillCost) save.coins -= BoosterRefillCost;
            PuzzleProgressStore.Save();
            hud?.RefreshGameplayHUD();
        }

        public void AcceptFailOfferContinue()
        {
            if (State != PuzzlePlayState.TimeOut) return;
            var save = PuzzleProgressStore.Data;
            if (save.coins < FailOfferCost)
            {
                hud?.ShowToast($"Không đủ {FailOfferCost} xu!");
                return;
            }
            save.coins -= FailOfferCost;
            PuzzleProgressStore.Save();

            TimeRemaining = FailOfferExtraSeconds;
            _lastWarnSec = -1;
            State = PuzzlePlayState.Playing;
            board.InputLocked = false;
            PaintBlockAudio.Instance?.PlayFreeze();
            hud?.ShowGameplay(CurrentLevel);
            hud?.ShowToast($"+{FailOfferExtraSeconds} GIÂY TIẾP TỤC!");
            hud?.RefreshGameplayHUD();
        }

        private void HandleLevelCleared()
        {
            if (State != PuzzlePlayState.Playing) return;
            State = PuzzlePlayState.Win;
            board.InputLocked = true;
            PaintBlockAudio.Instance?.PlayWin();

            var def = CurrentLevel;
            int moves = board.MovesUsed;
            int stars = moves <= def.optimalMoves + 2 ? 3 : (moves <= def.optimalMoves + 5 ? 2 : 1);
            int rewardCoins = 25 + stars * 10 + (def.tier == LevelTier.Boss ? 40 : (def.tier == LevelTier.Hard ? 15 : 0));

            var save = PuzzleProgressStore.Data;
            save.coins += rewardCoins;
            if (CurrentLevelIndex < save.levelStars.Length && stars > save.levelStars[CurrentLevelIndex])
            {
                save.levelStars[CurrentLevelIndex] = stars;
            }
            PuzzleProgressStore.Save();

            hud?.ShowWinModal(def, moves, TimeRemaining, stars, rewardCoins);
        }

        private void Update()
        {
            UpdateCameraShake();

            if (Input.GetKeyDown(KeyCode.M))
            {
                PaintBlockAudio.Instance?.ToggleMute();
                hud?.RefreshGameplayHUD();
            }

            if (State != PuzzlePlayState.Playing) return;

            if (Input.GetKeyDown(KeyCode.Z)) UseUndoBooster();
            if (Input.GetKeyDown(KeyCode.R)) RetryLevel();

            if (FreezeTimer > 0f)
            {
                FreezeTimer = Mathf.Max(0f, FreezeTimer - Time.deltaTime);
            }
            else
            {
                TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);
                int secCeil = Mathf.CeilToInt(TimeRemaining);
                if (secCeil > 0 && secCeil <= 10 && secCeil != _lastWarnSec)
                {
                    _lastWarnSec = secCeil;
                    PaintBlockAudio.Instance?.PlayTimeWarn();
                }

                if (TimeRemaining <= 0f)
                {
                    State = PuzzlePlayState.TimeOut;
                    board.InputLocked = true;
                    PaintBlockAudio.Instance?.PlayLose();
                    hud?.ShowTimeoutModal(CurrentLevel, FailOfferCost, FailOfferExtraSeconds);
                }
            }

            hud?.RefreshTimerOnly();
        }

        private void UpdateCameraShake()
        {
            if (mainCamera == null) return;
            if (_shakeIntensity > 0.001f)
            {
                Vector2 r = Random.insideUnitCircle * _shakeIntensity;
                mainCamera.transform.position = _baseCamPos + new Vector3(r.x, r.y, 0f);
                _shakeIntensity = Mathf.Max(0f, _shakeIntensity - 2.4f * Time.unscaledDeltaTime);
            }
            else if (mainCamera.transform.position != _baseCamPos)
            {
                mainCamera.transform.position = _baseCamPos;
            }
        }
    }
}
