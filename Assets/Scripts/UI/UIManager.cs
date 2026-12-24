using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberSurvivor
{
    /// <summary>
    /// Responsive uGUI Canvas builder and HUD controller for title, gameplay, level-up cards,
    /// boss bar, floating damage numbers, pause, and game-over screens.
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        private Font _font;
        private Canvas _canvas;
        private RectTransform _canvasRect;

        private GameObject _titlePanel;
        private GameObject _hudPanel;
        private GameObject _levelUpPanel;
        private GameObject _pausePanel;
        private GameObject _gameOverPanel;

        private Text _titleBestText;
        private Image _xpFill;
        private Text _levelText;
        private Text _statsText;
        private Image _hpFill;
        private Text _hpText;
        private Image _dashFill;
        private Text _autoAimBtnText;
        private GameObject _bossBarRoot;
        private Image _bossHpFill;
        private Text _bannerText;
        private float _bannerTimer;

        private Text _gameOverStatsText;
        private readonly CardView[] _cards = new CardView[3];
        private readonly List<FloatingText> _damageTexts = new List<FloatingText>();
        private RectTransform _damageLayer;

        private sealed class CardView
        {
            public GameObject Root;
            public Image Border;
            public Text Title;
            public Text Desc;
            public Text LevelBadge;
            public Button Button;
        }

        private sealed class FloatingText
        {
            public Text Label;
            public RectTransform Rect;
            public Vector3 WorldPos;
            public float Life;
            public float MaxLife;
        }

        private void Awake()
        {
            Instance = this;
            _font = MaterialLibrary.GetBuiltinFont();
            EnsureEventSystem();
            BuildCanvas();
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private void BuildCanvas()
        {
            GameObject cObj = new GameObject("GameCanvas");
            _canvas = cObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            CanvasScaler scaler = cObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            cObj.AddComponent<GraphicRaycaster>();
            _canvasRect = cObj.GetComponent<RectTransform>();

            // Damage numbers layer behind modals
            _damageLayer = CreatePanel(_canvasRect, "DamageLayer", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));

            BuildHudPanel();
            BuildTitlePanel();
            BuildLevelUpPanel();
            BuildPausePanel();
            BuildGameOverPanel();
        }

        private void BuildTitlePanel()
        {
            RectTransform rt = CreatePanel(_canvasRect, "TitlePanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.045f, 0.09f, 0.86f));
            _titlePanel = rt.gameObject;

            RectTransform box = CreatePanel(rt, "TitleCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-340f, -210f), new Vector2(340f, 210f), new Color(0.06f, 0.09f, 0.17f, 0.96f));
            AddOutline(box.gameObject, new Color(0.15f, 0.9f, 1f, 0.85f), 2f);

            Text badge = CreateText(box, "UNITY 6 WEBGL • 3D ACTION SURVIVOR", 15, new Color(0.2f, 0.95f, 1f), TextAnchor.MiddleCenter);
            SetAnchored(badge.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -52f), new Vector2(-20f, -24f));

            Text title = CreateText(box, "CYBER SURVIVOR 3D", 44, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchored(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -125f), new Vector2(-20f, -52f));

            Text guide = CreateText(
                box,
                "PC: WASD / Mũi tên di chuyển  •  Space / Shift: Lướt  •  Chuột trái: Ngắm bắn\n" +
                "Điện thoại: Joystick ảo (góc trái) & nút LƯỚT (góc phải) + Tự ngắm bắn\n" +
                "Thu thập tinh thể XP để nâng cấp vũ khí & sống sót trước Boss!",
                15,
                new Color(0.78f, 0.86f, 0.96f),
                TextAnchor.MiddleCenter);
            SetAnchored(guide.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(28f, -45f), new Vector2(-28f, 55f));

            _titleBestText = CreateText(box, "Kỷ lục: 0", 18, new Color(1f, 0.85f, 0.25f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchored(_titleBestText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 108f), new Vector2(-20f, 140f));

            Button startBtn = CreateButton(box, "BẮT ĐẦU", new Color(0.08f, 0.72f, 0.95f), Color.white, 22, () =>
            {
                if (GameManager.Instance != null) GameManager.Instance.StartGame();
            });
            SetAnchored(startBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-130f, 34f), new Vector2(130f, 92f));
        }

        private void BuildHudPanel()
        {
            RectTransform rt = CreatePanel(_canvasRect, "HudPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            _hudPanel = rt.gameObject;

            // Top XP Bar
            RectTransform xpBg = CreatePanel(rt, "XpBarBg", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -34f), new Vector2(-20f, -10f), new Color(0.07f, 0.1f, 0.18f, 0.9f));
            AddOutline(xpBg.gameObject, new Color(0.2f, 0.85f, 1f, 0.55f), 1.5f);
            _xpFill = CreateFillImage(xpBg, new Color(0.18f, 0.95f, 0.72f));

            _levelText = CreateText(xpBg, "LV 1", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchored(_levelText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Top Center Stats
            RectTransform statsBg = CreatePanel(rt, "StatsBg", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-230f, -84f), new Vector2(230f, -44f), new Color(0.05f, 0.08f, 0.15f, 0.82f));
            _statsText = CreateText(statsBg, "00:00  |  ĐỢT 1  |  HẠ: 0  |  ĐIỂM: 0", 17, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchored(_statsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 0f), new Vector2(-8f, 0f));

            // Top Right Control Buttons
            Button autoBtn = CreateButton(rt, "[Q] TỰ NGẮM: BẬT", new Color(0.1f, 0.35f, 0.48f, 0.9f), new Color(0.65f, 0.98f, 1f), 13, () =>
            {
                if (GameManager.Instance != null) GameManager.Instance.ToggleAutoAim();
            });
            SetAnchored(autoBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-276f, -82f), new Vector2(-126f, -46f));
            _autoAimBtnText = autoBtn.GetComponentInChildren<Text>();

            Button pauseBtn = CreateButton(rt, "[ESC] TẠM DỪNG", new Color(0.18f, 0.22f, 0.36f, 0.9f), Color.white, 13, () =>
            {
                if (GameManager.Instance != null) GameManager.Instance.TogglePause();
            });
            SetAnchored(pauseBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-118f, -82f), new Vector2(-20f, -46f));

            // Boss Bar
            RectTransform bossBg = CreatePanel(rt, "BossBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-220f, -130f), new Vector2(220f, -96f), new Color(0.12f, 0.04f, 0.09f, 0.92f));
            AddOutline(bossBg.gameObject, new Color(1f, 0.22f, 0.5f, 0.9f), 2f);
            _bossHpFill = CreateFillImage(bossBg, new Color(1f, 0.2f, 0.48f));
            Text bossLabel = CreateText(bossBg, "BOSS OVERLORD", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchored(bossLabel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _bossBarRoot = bossBg.gameObject;
            _bossBarRoot.SetActive(false);

            // Top Left HP & Dash Bars (kept clear of bottom mobile touch controls)
            RectTransform hpBg = CreatePanel(rt, "HpBarBg", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -78f), new Vector2(260f, -46f), new Color(0.08f, 0.1f, 0.16f, 0.9f));
            AddOutline(hpBg.gameObject, new Color(1f, 0.3f, 0.35f, 0.65f), 1.5f);
            _hpFill = CreateFillImage(hpBg, new Color(0.95f, 0.25f, 0.32f));
            _hpText = CreateText(hpBg, "HP 100 / 100", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchored(_hpText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform dashBg = CreatePanel(rt, "DashBarBg", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -100f), new Vector2(200f, -82f), new Color(0.08f, 0.1f, 0.16f, 0.9f));
            _dashFill = CreateFillImage(dashBg, new Color(0.2f, 0.88f, 1f));
            Text dashLabel = CreateText(dashBg, "LƯỚT [SPACE]", 11, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchored(dashLabel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Bottom Left Mobile Circular Virtual Joystick
            RectTransform joyBg = CreatePanel(rt, "VirtualJoystick", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 36f), new Vector2(192f, 192f), Color.white);
            Image joyBgImg = joyBg.GetComponent<Image>();
            joyBgImg.sprite = CreateCircleSprite(128, new Color(0.05f, 0.13f, 0.24f, 0.48f), new Color(0.18f, 0.92f, 1f, 0.82f), 0.045f);

            RectTransform joyHandle = CreatePanel(joyBg, "JoystickHandle", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-34f, -34f), new Vector2(34f, 34f), Color.white);
            Image joyHandleImg = joyHandle.GetComponent<Image>();
            joyHandleImg.sprite = CreateCircleSprite(64, new Color(0.18f, 0.92f, 1f, 0.82f), new Color(1f, 1f, 1f, 0.95f), 0.075f);

            VirtualJoystick joystick = joyBg.gameObject.AddComponent<VirtualJoystick>();
            joystick.MaxRadius = 58f;
            joystick.Configure(joyBg, joyHandle);

            // Bottom Right Mobile Circular Touch Dash Button
            Button touchDashBtn = CreateButton(rt, "LƯỚT", Color.white, Color.white, 20, () =>
            {
                if (PlayerController.Instance != null) PlayerController.Instance.RequestDash();
            });
            RectTransform touchDashRt = touchDashBtn.GetComponent<RectTransform>();
            SetAnchored(touchDashRt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-162f, 44f), new Vector2(-42f, 164f));
            Image dashBtnImg = touchDashBtn.GetComponent<Image>();
            dashBtnImg.sprite = CreateCircleSprite(128, new Color(0.08f, 0.52f, 0.78f, 0.72f), new Color(0.25f, 0.96f, 1f, 0.95f), 0.055f);

            // Center Announcement Banner
            _bannerText = CreateText(rt, "", 24, new Color(1f, 0.88f, 0.35f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchored(_bannerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-400f, -182f), new Vector2(400f, -138f));
        }

        private void BuildLevelUpPanel()
        {
            RectTransform rt = CreatePanel(_canvasRect, "LevelUpPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.04f, 0.08f, 0.82f));
            _levelUpPanel = rt.gameObject;

            Text heading = CreateText(rt, "LÊN CẤP! CHỌN NÂNG CẤP (PHÍM 1 - 2 - 3)", 32, new Color(0.25f, 1f, 0.78f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchored(heading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-450f, 130f), new Vector2(450f, 190f));

            float cardWidth = 280f;
            float spacing = 30f;
            for (int i = 0; i < 3; i++)
            {
                int capturedIndex = i;
                float xCenter = (i - 1) * (cardWidth + spacing);

                RectTransform card = CreatePanel(rt, $"UpgradeCard_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(xCenter - cardWidth * 0.5f, -135f), new Vector2(xCenter + cardWidth * 0.5f, 105f), new Color(0.07f, 0.11f, 0.2f, 0.96f));
                Image border = card.GetComponent<Image>();
                AddOutline(card.gameObject, new Color(0.2f, 0.9f, 1f), 2.5f);

                Button btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = border;
                btn.onClick.AddListener(() =>
                {
                    if (GameManager.Instance != null) GameManager.Instance.SelectUpgrade(capturedIndex);
                });

                Text keyHint = CreateText(card, $"[{i + 1}]", 18, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleCenter, FontStyle.Bold);
                SetAnchored(keyHint.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -38f), new Vector2(-12f, -10f));

                Text title = CreateText(card, "UPGRADE", 20, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                SetAnchored(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -92f), new Vector2(-16f, -44f));

                Text desc = CreateText(card, "Description", 16, new Color(0.8f, 0.9f, 1f), TextAnchor.MiddleCenter);
                SetAnchored(desc.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(18f, -52f), new Vector2(-18f, 22f));

                Text badge = CreateText(card, "Cấp 0 -> 1", 14, new Color(0.3f, 1f, 0.72f), TextAnchor.MiddleCenter, FontStyle.Bold);
                SetAnchored(badge.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 18f), new Vector2(-12f, 46f));

                _cards[i] = new CardView
                {
                    Root = card.gameObject,
                    Border = border,
                    Title = title,
                    Desc = desc,
                    LevelBadge = badge,
                    Button = btn
                };
            }
        }

        private void BuildPausePanel()
        {
            RectTransform rt = CreatePanel(_canvasRect, "PausePanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.04f, 0.08f, 0.78f));
            _pausePanel = rt.gameObject;

            RectTransform box = CreatePanel(rt, "PauseCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-210f, -120f), new Vector2(210f, 120f), new Color(0.06f, 0.09f, 0.17f, 0.96f));
            AddOutline(box.gameObject, new Color(0.25f, 0.85f, 1f), 2f);

            Text title = CreateText(box, "TẠM DỪNG", 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchored(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -72f), new Vector2(-16f, -24f));

            Button resumeBtn = CreateButton(box, "TIẾP TỤC", new Color(0.08f, 0.72f, 0.95f), Color.white, 18, () =>
            {
                if (GameManager.Instance != null) GameManager.Instance.TogglePause();
            });
            SetAnchored(resumeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-115f, 88f), new Vector2(115f, 138f));

            Button restartBtn = CreateButton(box, "CHƠI LẠI", new Color(0.32f, 0.36f, 0.52f), Color.white, 16, () =>
            {
                if (GameManager.Instance != null) GameManager.Instance.RestartGame();
            });
            SetAnchored(restartBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-115f, 28f), new Vector2(115f, 74f));
        }

        private void BuildGameOverPanel()
        {
            RectTransform rt = CreatePanel(_canvasRect, "GameOverPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.01f, 0.03f, 0.84f));
            _gameOverPanel = rt.gameObject;

            RectTransform box = CreatePanel(rt, "GameOverCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280f, -175f), new Vector2(280f, 175f), new Color(0.09f, 0.06f, 0.14f, 0.96f));
            AddOutline(box.gameObject, new Color(1f, 0.25f, 0.42f), 2.5f);

            Text title = CreateText(box, "THẤT BẠI!", 38, new Color(1f, 0.3f, 0.45f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchored(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -84f), new Vector2(-16f, -24f));

            _gameOverStatsText = CreateText(box, "", 19, Color.white, TextAnchor.MiddleCenter);
            SetAnchored(_gameOverStatsText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(24f, -65f), new Vector2(-24f, 70f));

            Button restartBtn = CreateButton(box, "CHƠI LẠI [R]", new Color(0.95f, 0.24f, 0.44f), Color.white, 20, () =>
            {
                if (GameManager.Instance != null) GameManager.Instance.RestartGame();
            });
            SetAnchored(restartBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-130f, 34f), new Vector2(130f, 90f));
        }

        public void SyncState(GameState state)
        {
            _titlePanel.SetActive(state == GameState.Title);
            _hudPanel.SetActive(state == GameState.Playing || state == GameState.LevelUp || state == GameState.Paused);
            _levelUpPanel.SetActive(state == GameState.LevelUp);
            _pausePanel.SetActive(state == GameState.Paused);
            _gameOverPanel.SetActive(state == GameState.GameOver);

            if (GameManager.Instance != null)
            {
                _titleBestText.text = $"Kỷ lục: {GameManager.Instance.HighScore:N0}";

                if (state == GameState.GameOver)
                {
                    int mins = Mathf.FloorToInt(GameManager.Instance.ElapsedTime / 60f);
                    int secs = Mathf.FloorToInt(GameManager.Instance.ElapsedTime % 60f);
                    int wave = WaveSpawner.Instance != null ? WaveSpawner.Instance.CurrentWave : 1;
                    _gameOverStatsText.text =
                        $"Thời gian sống sót: {mins:00}:{secs:00}\n" +
                        $"Đợt quái: {wave}   •   Đã hạ: {GameManager.Instance.Kills}\n" +
                        $"Điểm: {GameManager.Instance.Score:N0}   •   Kỷ lục: {GameManager.Instance.HighScore:N0}";
                }
            }
        }

        public void ShowLevelUpChoices(IReadOnlyList<UpgradeOption> options)
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                if (i < options.Count)
                {
                    UpgradeOption opt = options[i];
                    _cards[i].Root.SetActive(true);
                    _cards[i].Title.text = opt.Title;
                    _cards[i].Title.color = opt.AccentColor;
                    _cards[i].Desc.text = opt.Description;
                    _cards[i].LevelBadge.text = $"Cấp {opt.CurrentLevel} → {opt.CurrentLevel + 1} / {opt.MaxLevel}";

                    Outline outline = _cards[i].Root.GetComponent<Outline>();
                    if (outline != null) outline.effectColor = opt.AccentColor;
                }
                else
                {
                    _cards[i].Root.SetActive(false);
                }
            }
        }

        public void ShowBanner(string message, float duration)
        {
            _bannerText.text = message;
            _bannerTimer = duration;
        }

        public void ShowDamageNumber(Vector3 worldPos, int damage, bool isCrit)
        {
            if (_damageTexts.Count > 28)
            {
                return;
            }

            GameObject go = new GameObject("DmgText");
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(_damageLayer, false);
            rt.sizeDelta = new Vector2(120f, 36f);

            Text txt = go.AddComponent<Text>();
            if (_font != null) txt.font = _font;
            txt.fontSize = isCrit ? 22 : 16;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = isCrit ? new Color(1f, 0.88f, 0.2f) : Color.white;
            txt.text = isCrit ? $"{damage}!" : damage.ToString();

            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.85f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            _damageTexts.Add(new FloatingText
            {
                Label = txt,
                Rect = rt,
                WorldPos = worldPos + new Vector3(Random.Range(-0.45f, 0.45f), 0f, Random.Range(-0.35f, 0.35f)),
                Life = 0f,
                MaxLife = 0.65f
            });
        }

        private void Update()
        {
            UpdateHudValues();
            UpdateFloatingTexts();
        }

        private void UpdateHudValues()
        {
            if (_bannerTimer > 0f)
            {
                _bannerTimer -= Time.unscaledDeltaTime;
                if (_bannerTimer <= 0f)
                {
                    _bannerText.text = "";
                }
            }

            GameManager gm = GameManager.Instance;
            PlayerController player = PlayerController.Instance;
            if (gm == null || player == null || !_hudPanel.activeSelf)
            {
                return;
            }

            float xpPct = Mathf.Clamp01((float)player.CurrentXp / Mathf.Max(1, player.XpToNextLevel));
            _xpFill.rectTransform.anchorMax = new Vector2(xpPct, 1f);
            _levelText.text = $"LV {player.Level}  ({player.CurrentXp}/{player.XpToNextLevel} XP)";

            int mins = Mathf.FloorToInt(gm.ElapsedTime / 60f);
            int secs = Mathf.FloorToInt(gm.ElapsedTime % 60f);
            int wave = WaveSpawner.Instance != null ? WaveSpawner.Instance.CurrentWave : 1;
            _statsText.text = $"{mins:00}:{secs:00}  |  ĐỢT {wave}  |  HẠ: {gm.Kills}  |  ĐIỂM: {gm.Score:N0}";

            float hpPct = Mathf.Clamp01(player.Hp / Mathf.Max(1f, player.MaxHp));
            _hpFill.rectTransform.anchorMax = new Vector2(hpPct, 1f);
            _hpText.text = $"HP {Mathf.CeilToInt(player.Hp)} / {Mathf.RoundToInt(player.MaxHp)}";

            _dashFill.rectTransform.anchorMax = new Vector2(player.DashCooldownProgress, 1f);
            _autoAimBtnText.text = player.AutoAim ? "[Q] TỰ NGẮM: BẬT" : "[Q] TỰ NGẮM: TẮT";

            EnemyController boss = WaveSpawner.Instance != null ? WaveSpawner.Instance.ActiveBoss : null;
            if (boss != null && !boss.IsDead)
            {
                _bossBarRoot.SetActive(true);
                float bossPct = Mathf.Clamp01(boss.Hp / Mathf.Max(1f, boss.MaxHp));
                _bossHpFill.rectTransform.anchorMax = new Vector2(bossPct, 1f);
            }
            else
            {
                _bossBarRoot.SetActive(false);
            }
        }

        private void UpdateFloatingTexts()
        {
            Camera cam = CameraFollow.Instance != null ? CameraFollow.Instance.UnityCamera : Camera.main;
            float dt = Time.unscaledDeltaTime;

            for (int i = _damageTexts.Count - 1; i >= 0; i--)
            {
                FloatingText ft = _damageTexts[i];
                ft.Life += dt;
                float u = ft.Life / ft.MaxLife;
                if (u >= 1f || ft.Label == null)
                {
                    if (ft.Label != null) Destroy(ft.Label.gameObject);
                    _damageTexts.RemoveAt(i);
                    continue;
                }

                ft.WorldPos += new Vector3(0f, 2.2f * dt, 0f);
                if (cam != null)
                {
                    Vector3 screen = cam.WorldToScreenPoint(ft.WorldPos);
                    ft.Rect.position = screen;
                }
                Color c = ft.Label.color;
                c.a = 1f - u * u;
                ft.Label.color = c;
            }
        }

        private RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            Image img = go.AddComponent<Image>();
            img.color = color;
            return rt;
        }

        private Image CreateFillImage(Transform parent, Color color)
        {
            GameObject go = new GameObject("Fill");
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(2f, 2f);
            rt.offsetMax = new Vector2(-2f, -2f);

            Image img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private Text CreateText(Transform parent, string content, int fontSize, Color color, TextAnchor alignment, FontStyle style = FontStyle.Normal)
        {
            GameObject go = new GameObject("Text");
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);

            Text txt = go.AddComponent<Text>();
            if (_font != null) txt.font = _font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.fontStyle = style;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private Button CreateButton(Transform parent, string label, Color bgColor, Color textColor, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject($"Btn_{label}");
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);

            Image img = go.AddComponent<Image>();
            img.color = bgColor;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            Text txt = CreateText(rt, label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchored(txt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return btn;
        }

        private void AddOutline(GameObject go, Color color, float thickness)
        {
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(thickness, -thickness);
        }

        private void SetAnchored(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private Sprite CreateCircleSprite(int size, Color fillColor, Color borderColor, float borderThicknessRatio)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            float outerR = size * 0.5f - 1.5f;
            float innerR = outerR * (1f - borderThicknessRatio);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    Color c;
                    if (dist >= outerR + 1f)
                    {
                        c = new Color(0f, 0f, 0f, 0f);
                    }
                    else if (dist >= innerR)
                    {
                        float aa = Mathf.Clamp01(outerR + 1f - dist);
                        c = borderColor;
                        c.a *= aa;
                    }
                    else
                    {
                        float blend = Mathf.Clamp01(dist - (innerR - 1f));
                        c = new Color(
                            Mathf.Lerp(fillColor.r, borderColor.r, blend),
                            Mathf.Lerp(fillColor.g, borderColor.g, blend),
                            Mathf.Lerp(fillColor.b, borderColor.b, blend),
                            Mathf.Lerp(fillColor.a, borderColor.a, blend));
                    }

                    pixels[y * size + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.a * 255f), 0, 255));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
