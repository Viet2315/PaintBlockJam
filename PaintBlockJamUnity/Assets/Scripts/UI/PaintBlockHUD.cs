using System.Collections.Generic;
using PaintBlockJam.Core;
using PaintBlockJam.Data;
using UnityEngine;
using UnityEngine.UI;

namespace PaintBlockJam.UI
{
    /// <summary>
    /// Giao diện Mobile 9:16 (1080x1920) cho Paint Block Jam:
    /// - Màn hình chọn 12 Level (hiển thị Sao, tag Tutorial/Mechanic/Hard/Boss)
    /// - Top HUD: Level, Đồng hồ đếm ngược (đỏ khi <=10s / xanh khi Freeze), Số bước Moves/Par, Xu, Mute/Reset
    /// - Thanh chú thích Design Onboarding gọn gàng phía trên bàn chơi
    /// - Bottom Booster Dock: Undo [Z], Freeze +15s, Hammer
    /// - Popup Thắng (1-3 Sao) & Popup Hết Giờ (Fail Offer +20s chuẩn Hybrid-casual!)
    /// </summary>
    public class PaintBlockHUD : MonoBehaviour
    {
        public PaintBlockManager manager;

        private Font _font;
        private bool _built;

        private GameObject _levelSelectPanel;
        private Transform _levelGridContainer;
        private Text _menuStatsText;

        private GameObject _gameplayPanel;
        private Text _levelTitleText;
        private Text _timerText;
        private Text _movesText;
        private Text _coinsText;
        private Text _designNoteText;
        private Text _muteBtnText;
        private Text _undoBtnText;
        private Text _freezeBtnText;
        private Text _hammerBtnText;
        private Image _hammerBtnBg;

        private GameObject _toastRoot;
        private Text _toastText;
        private float _toastTimer;

        private GameObject _winModal;
        private Text _winTitleText;
        private Text _winStarsText;
        private Text _winBodyText;

        private GameObject _timeoutModal;
        private Text _timeoutBodyText;
        private Button _failOfferBtn;
        private Text _failOfferBtnText;

        private int _lastSecDisplayed = -1;
        private bool _lastFrozenDisplayed;

        private void Awake() => EnsureBuilt();

        private void EnsureBuilt()
        {
            if (_built) return;
            _built = true;

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            var scaler = GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            BuildLevelSelectPanel();
            BuildGameplayPanel();
            BuildToastBanner();
            BuildWinModal();
            BuildTimeoutModal();
        }

        private void Update()
        {
            if (_toastTimer > 0f && _toastRoot != null && _toastRoot.activeSelf)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f) _toastRoot.SetActive(false);
            }
        }

        // ==================== PUBLIC API ====================

        public void ShowLevelSelect(List<LevelDefinition> levels)
        {
            EnsureBuilt();
            _levelSelectPanel.SetActive(true);
            _gameplayPanel.SetActive(false);
            _winModal.SetActive(false);
            _timeoutModal.SetActive(false);

            var save = PuzzleProgressStore.Data;
            _menuStatsText.text = $"★ {PuzzleProgressStore.GetTotalStars()}/36 SAO   •   XU: {save.coins}";

            for (int i = _levelGridContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(_levelGridContainer.GetChild(i).gameObject);
            }

            for (int i = 0; i < levels.Count; i++)
            {
                int idx = i;
                var lvl = levels[i];
                int stars = i < save.levelStars.Length ? save.levelStars[i] : 0;

                Color cardCol = lvl.tier switch
                {
                    LevelTier.Boss => new Color(0.66f, 0.16f, 0.34f),
                    LevelTier.Hard => new Color(0.76f, 0.34f, 0.14f),
                    LevelTier.Mechanic => new Color(0.16f, 0.46f, 0.78f),
                    LevelTier.Relief => new Color(0.14f, 0.56f, 0.44f),
                    _ => new Color(0.18f, 0.28f, 0.46f)
                };

                string starStr = $"{(stars >= 1 ? "★" : "☆")}{(stars >= 2 ? "★" : "☆")}{(stars >= 3 ? "★" : "☆")}";
                string label = $"LV {lvl.id}\n[{lvl.tier}]\n{starStr}";
                var btnObj = CreateButton($"LvBtn_{lvl.id}", _levelGridContainer, label, 28, cardCol, Color.white, out var btn, out _, out _);
                btn.onClick.AddListener(() => manager?.StartLevel(idx));
            }
        }

        public void ShowGameplay(LevelDefinition def)
        {
            EnsureBuilt();
            _levelSelectPanel.SetActive(false);
            _gameplayPanel.SetActive(true);
            _winModal.SetActive(false);
            _timeoutModal.SetActive(false);

            _levelTitleText.text = def.title;
            _designNoteText.text = def.designNote;
            _lastSecDisplayed = -1;
            RefreshGameplayHUD();
            RefreshTimerOnly();
        }

        public void RefreshGameplayHUD()
        {
            if (!_built || manager == null || manager.CurrentLevel == null) return;
            var save = PuzzleProgressStore.Data;
            int moves = manager.board != null ? manager.board.MovesUsed : 0;
            int par = manager.CurrentLevel.optimalMoves;

            _movesText.text = $"BƯỚC: {moves}  (Chuẩn: {par})";
            _coinsText.text = $"XU: {save.coins}";
            _muteBtnText.text = (PaintBlockAudio.Instance != null && PaintBlockAudio.Instance.isMuted) ? "🔇" : "🔊";

            _undoBtnText.text = save.undoBoosters > 0 ? $"UNDO [Z]\n({save.undoBoosters})" : $"UNDO\n({PaintBlockManager.BoosterRefillCost} xu)";
            _freezeBtnText.text = save.freezeBoosters > 0 ? $"FREEZE +15s\n({save.freezeBoosters})" : $"FREEZE\n({PaintBlockManager.BoosterRefillCost} xu)";
            _hammerBtnText.text = (manager.board != null && manager.board.HammerModeActive)
                ? "CHỌN KHỐI\nĐỂ ĐẬP!"
                : (save.hammerBoosters > 0 ? $"BÚA ĐẬP\n({save.hammerBoosters})" : $"BÚA\n({PaintBlockManager.BoosterRefillCost} xu)");

            _hammerBtnBg.color = (manager.board != null && manager.board.HammerModeActive)
                ? new Color(0.96f, 0.28f, 0.34f)
                : new Color(0.68f, 0.32f, 0.86f);
        }

        public void RefreshTimerOnly()
        {
            if (!_built || manager == null) return;
            bool frozen = manager.FreezeTimer > 0f;
            int sec = Mathf.CeilToInt(manager.TimeRemaining);
            if (sec == _lastSecDisplayed && frozen == _lastFrozenDisplayed) return;

            _lastSecDisplayed = sec;
            _lastFrozenDisplayed = frozen;
            int m = sec / 60;
            int s = sec % 60;
            _timerText.text = frozen ? $"❄ {m:00}:{s:00}" : $"⏱ {m:00}:{s:00}";
            _timerText.color = frozen
                ? new Color(0.45f, 0.94f, 1f)
                : (sec <= 10 ? new Color(1f, 0.32f, 0.34f) : Color.white);
        }

        public void ShowToast(string msg)
        {
            EnsureBuilt();
            _toastText.text = msg;
            _toastRoot.SetActive(true);
            _toastTimer = 2.4f;
        }

        public void ShowWinModal(LevelDefinition def, int moves, float timeLeft, int stars, int rewardCoins)
        {
            EnsureBuilt();
            _winTitleText.text = $"HOÀN THÀNH LEVEL {def.id}!";
            _winStarsText.text = $"{(stars >= 1 ? "★" : "☆")}  {(stars >= 2 ? "★" : "☆")}  {(stars >= 3 ? "★" : "☆")}";
            _winBodyText.text = $"Số bước: {moves}  (Tối ưu A*: {def.optimalMoves})\nThời gian còn lại: {timeLeft:0.0}s\nThưởng: +{rewardCoins} XU";
            _winModal.SetActive(true);
        }

        public void ShowTimeoutModal(LevelDefinition def, int offerCost, int extraSeconds)
        {
            EnsureBuilt();
            bool canAfford = PuzzleProgressStore.Data.coins >= offerCost;
            _timeoutBodyText.text = $"Level {def.id} ({def.tier}) đã hết giờ!\nDùng Fail Offer +{extraSeconds}s để vượt qua ngay?";
            _failOfferBtn.interactable = canAfford;
            _failOfferBtnText.text = canAfford
                ? $"+{extraSeconds} GIÂY TIẾP TỤC ({offerCost} xu)"
                : $"CẦN {offerCost} XU ĐỂ TIẾP TỤC";
            _timeoutModal.SetActive(true);
        }

        // ==================== UI BUILDERS ====================

        private void BuildLevelSelectPanel()
        {
            _levelSelectPanel = CreatePanel("LevelSelectPanel", transform, new Color(0.06f, 0.10f, 0.19f, 1f));
            Stretch(_levelSelectPanel.GetComponent<RectTransform>());

            var title = CreateText("Title", _levelSelectPanel.transform, "PAINT BLOCK JAM", 68, FontStyle.Bold, new Color(1f, 0.84f, 0.18f), TextAnchor.MiddleCenter);
            SetRect(title.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -125f), new Vector2(960f, 96f));

            var sub = CreateText("Sub", _levelSelectPanel.transform, "Color Block Jam + Ô Nhuộm Màu (Cách 2 • 12 Level Đã Kiểm Chứng A*)", 25, FontStyle.Bold, new Color(0.64f, 0.88f, 1f), TextAnchor.MiddleCenter);
            SetRect(sub.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(980f, 44f));

            _menuStatsText = CreateText("Stats", _levelSelectPanel.transform, "★ 0/36 SAO  •  XU: 150", 30, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            SetRect(_menuStatsText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -268f), new Vector2(880f, 52f));

            var gridObj = new GameObject("LevelGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridObj.transform.SetParent(_levelSelectPanel.transform, false);
            SetRect(gridObj, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(960f, 1180f));
            var glg = gridObj.GetComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(292f, 240f);
            glg.spacing = new Vector2(28f, 28f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            glg.childAlignment = TextAnchor.UpperCenter;
            _levelGridContainer = gridObj.transform;

            var ruleHint = CreateText("RuleFooter", _levelSelectPanel.transform,
                "Luật Ô Sơn Cách 2: ∞ dùng vô hạn • [1]/[2] chỉ trừ lượt khi nhuộm khối KHÁC MÀU (chống quẹt lại xóa bẫy!)",
                21, FontStyle.Normal, new Color(0.76f, 0.86f, 0.96f), TextAnchor.MiddleCenter);
            SetRect(ruleHint.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(980f, 70f));
        }

        private void BuildGameplayPanel()
        {
            _gameplayPanel = new GameObject("GameplayHUD", typeof(RectTransform));
            _gameplayPanel.transform.SetParent(transform, false);
            Stretch(_gameplayPanel.GetComponent<RectTransform>());

            // Top Bar
            var topBar = CreatePanel("TopBar", _gameplayPanel.transform, new Color(0.08f, 0.13f, 0.24f, 0.95f));
            SetRect(topBar, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(1020f, 165f));

            CreateButton("BtnMenu", topBar.transform, "◄ MENU", 24, new Color(0.22f, 0.34f, 0.52f), Color.white, out var menuBtn, out _, out _);
            SetRect(menuBtn.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(105f, -44f), new Vector2(172f, 58f));
            menuBtn.onClick.AddListener(() => manager?.ShowLevelSelect());

            _levelTitleText = CreateText("LvTitle", topBar.transform, "Lv 1", 32, FontStyle.Bold, new Color(1f, 0.88f, 0.28f), TextAnchor.MiddleCenter);
            SetRect(_levelTitleText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(540f, 52f));

            CreateButton("BtnMute", topBar.transform, "🔊", 28, new Color(0.22f, 0.34f, 0.52f), Color.white, out var muteBtn, out _, out _muteBtnText);
            SetRect(muteBtn.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -44f), new Vector2(76f, 58f));
            muteBtn.onClick.AddListener(() => { PaintBlockAudio.Instance?.ToggleMute(); RefreshGameplayHUD(); });

            CreateButton("BtnReset", topBar.transform, "↻", 34, new Color(0.76f, 0.28f, 0.28f), Color.white, out var resetBtn, out _, out _);
            SetRect(resetBtn.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-58f, -44f), new Vector2(76f, 58f));
            resetBtn.onClick.AddListener(() => manager?.RetryLevel());

            _timerText = CreateText("Timer", topBar.transform, "⏱ 01:00", 36, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            SetRect(_timerText.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(145f, 44f), new Vector2(240f, 54f));

            _movesText = CreateText("Moves", topBar.transform, "BƯỚC: 0 (Chuẩn: 3)", 28, FontStyle.Bold, new Color(0.62f, 0.94f, 1f), TextAnchor.MiddleCenter);
            SetRect(_movesText.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(12f, 44f), new Vector2(360f, 54f));

            _coinsText = CreateText("Coins", topBar.transform, "XU: 150", 28, FontStyle.Bold, new Color(1f, 0.86f, 0.22f), TextAnchor.MiddleRight);
            SetRect(_coinsText.gameObject, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-128f, 44f), new Vector2(220f, 54f));

            // Design Onboarding Note ngay dưới Top Bar
            var noteBox = CreatePanel("DesignNoteBox", _gameplayPanel.transform, new Color(0.11f, 0.19f, 0.34f, 0.88f));
            SetRect(noteBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -242f), new Vector2(1000f, 76f));
            _designNoteText = CreateText("NoteTxt", noteBox.transform, "", 22, FontStyle.Normal, new Color(0.90f, 0.96f, 1f), TextAnchor.MiddleCenter);
            Stretch(_designNoteText.rectTransform);

            // Bottom Booster Dock
            var dock = CreatePanel("BoosterDock", _gameplayPanel.transform, new Color(0.08f, 0.13f, 0.24f, 0.95f));
            SetRect(dock, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(1000f, 148f));

            CreateButton("BtnUndo", dock.transform, "UNDO [Z]\n(3)", 25, new Color(0.20f, 0.52f, 0.84f), Color.white, out var undoBtn, out _, out _undoBtnText);
            SetRect(undoBtn.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-315f, 0f), new Vector2(290f, 112f));
            undoBtn.onClick.AddListener(() => manager?.UseUndoBooster());

            CreateButton("BtnFreeze", dock.transform, "FREEZE +15s\n(2)", 25, new Color(0.16f, 0.66f, 0.78f), Color.white, out var freezeBtn, out _, out _freezeBtnText);
            SetRect(freezeBtn.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(290f, 112f));
            freezeBtn.onClick.AddListener(() => manager?.UseFreezeBooster());

            CreateButton("BtnHammer", dock.transform, "BÚA ĐẬP\n(1)", 25, new Color(0.68f, 0.32f, 0.86f), Color.white, out var hammerBtn, out _hammerBtnBg, out _hammerBtnText);
            SetRect(hammerBtn.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(315f, 0f), new Vector2(290f, 112f));
            hammerBtn.onClick.AddListener(() => manager?.ToggleHammerBooster());

            _gameplayPanel.SetActive(false);
        }

        private void BuildToastBanner()
        {
            var toastCanvas = new GameObject("ToastCanvas", typeof(RectTransform), typeof(Canvas));
            toastCanvas.transform.SetParent(transform, false);
            Stretch(toastCanvas.GetComponent<RectTransform>());

            _toastRoot = CreatePanel("Toast", toastCanvas.transform, new Color(0.14f, 0.08f, 0.28f, 0.94f));
            _toastRoot.GetComponent<Image>().raycastTarget = false;
            SetRect(_toastRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -335f), new Vector2(920f, 68f));
            _toastText = CreateText("ToastTxt", _toastRoot.transform, "", 25, FontStyle.Bold, new Color(1f, 0.94f, 0.55f), TextAnchor.MiddleCenter);
            _toastText.raycastTarget = false;
            Stretch(_toastText.rectTransform);
            _toastRoot.SetActive(false);
        }

        private void BuildWinModal()
        {
            _winModal = CreatePanel("WinModal", transform, new Color(0f, 0f, 0f, 0.78f));
            Stretch(_winModal.GetComponent<RectTransform>());

            var card = CreatePanel("WinCard", _winModal.transform, new Color(0.09f, 0.16f, 0.30f, 0.98f));
            SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 640f));

            _winTitleText = CreateText("WinTitle", card.transform, "HOÀN THÀNH!", 46, FontStyle.Bold, new Color(1f, 0.86f, 0.22f), TextAnchor.MiddleCenter);
            SetRect(_winTitleText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(740f, 68f));

            _winStarsText = CreateText("WinStars", card.transform, "★  ★  ★", 82, FontStyle.Bold, new Color(1f, 0.84f, 0.12f), TextAnchor.MiddleCenter);
            SetRect(_winStarsText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(680f, 100f));

            _winBodyText = CreateText("WinBody", card.transform, "", 30, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
            SetRect(_winBodyText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -15f), new Vector2(720f, 175f));

            CreateButton("NextBtn", card.transform, "MÀN TIẾP THEO ▶", 32, new Color(0.18f, 0.76f, 0.44f), Color.white, out var nextBtn, out _, out _);
            SetRect(nextBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 165f), new Vector2(560f, 88f));
            nextBtn.onClick.AddListener(() => manager?.NextLevel());

            CreateButton("RetryWin", card.transform, "CHƠI LẠI", 28, new Color(0.94f, 0.68f, 0.14f), new Color(0.14f, 0.06f, 0f), out var retryBtn, out _, out _);
            SetRect(retryBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-148f, 62f), new Vector2(265f, 74f));
            retryBtn.onClick.AddListener(() => manager?.RetryLevel());

            CreateButton("MenuWin", card.transform, "CHỌN MÀN", 28, new Color(0.28f, 0.38f, 0.54f), Color.white, out var menuBtn, out _, out _);
            SetRect(menuBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(148f, 62f), new Vector2(265f, 74f));
            menuBtn.onClick.AddListener(() => manager?.ShowLevelSelect());

            _winModal.SetActive(false);
        }

        private void BuildTimeoutModal()
        {
            _timeoutModal = CreatePanel("TimeoutModal", transform, new Color(0f, 0f, 0f, 0.80f));
            Stretch(_timeoutModal.GetComponent<RectTransform>());

            var card = CreatePanel("TimeoutCard", _timeoutModal.transform, new Color(0.20f, 0.09f, 0.16f, 0.98f));
            SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 560f));

            var title = CreateText("Title", card.transform, "HẾT GIỜ!", 50, FontStyle.Bold, new Color(1f, 0.36f, 0.38f), TextAnchor.MiddleCenter);
            SetRect(title.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(720f, 70f));

            _timeoutBodyText = CreateText("Body", card.transform, "", 28, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
            SetRect(_timeoutBodyText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 45f), new Vector2(720f, 130f));

            CreateButton("FailOfferBtn", card.transform, "+20 GIÂY (40 xu)", 30, new Color(0.18f, 0.76f, 0.44f), Color.white, out _failOfferBtn, out _, out _failOfferBtnText);
            SetRect(_failOfferBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 185f), new Vector2(580f, 88f));
            _failOfferBtn.onClick.AddListener(() => manager?.AcceptFailOfferContinue());

            CreateButton("RetryFail", card.transform, "CHƠI LẠI", 28, new Color(0.94f, 0.68f, 0.14f), new Color(0.14f, 0.06f, 0f), out var rBtn, out _, out _);
            SetRect(rBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-148f, 72f), new Vector2(270f, 74f));
            rBtn.onClick.AddListener(() => manager?.RetryLevel());

            CreateButton("MenuFail", card.transform, "CHỌN MÀN", 28, new Color(0.28f, 0.38f, 0.54f), Color.white, out var mBtn, out _, out _);
            SetRect(mBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(148f, 72f), new Vector2(270f, 74f));
            mBtn.onClick.AddListener(() => manager?.ShowLevelSelect());

            _timeoutModal.SetActive(false);
        }

        // ==================== FACTORY HELPERS ====================

        private GameObject CreatePanel(string n, Transform parent, Color col)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = PaintBlockArtFactory.WhiteSprite;
            img.color = col;
            return go;
        }

        private GameObject CreateButton(string n, Transform parent, string text, int size, Color bgCol, Color txtCol, out Button btn, out Image bg, out Text lbl)
        {
            var go = CreatePanel(n, parent, bgCol);
            bg = go.GetComponent<Image>();
            btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => PaintBlockAudio.Instance?.PlayClick());
            lbl = CreateText("Lbl", go.transform, text, size, FontStyle.Bold, txtCol, TextAnchor.MiddleCenter);
            Stretch(lbl.rectTransform);
            return go;
        }

        private Text CreateText(string n, Transform parent, string text, int size, FontStyle style, Color col, TextAnchor align)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        private static void SetRect(GameObject go, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
