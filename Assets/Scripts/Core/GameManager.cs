using UnityEngine;

namespace CyberSurvivor
{
    public enum GameState
    {
        Title,
        Playing,
        LevelUp,
        Paused,
        GameOver
    }

    /// <summary>
    /// Top-level coordinator wiring arena, player, weapons, wave spawner, audio, VFX, upgrades, and UI.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        private const string HighScoreKey = "CyberSurvivor3D_BestScore";

        public GameState State { get; private set; } = GameState.Title;
        public float ElapsedTime { get; private set; }
        public int Kills { get; private set; }
        public int Score { get; private set; }
        public int HighScore { get; private set; }

        private ArenaBuilder _arena;
        private PlayerController _player;
        private WeaponSystem _weapons;
        private OrbitalBladeSystem _orbitalBlades;
        private ChainLightningSystem _lightning;
        private WaveSpawner _spawner;
        private UpgradeManager _upgrades;
        private VfxManager _vfx;
        private ProceduralAudio _audio;
        private CameraFollow _camFollow;
        private UIManager _ui;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            HighScore = PlayerPrefs.GetInt(HighScoreKey, 0);
            InitializeSubsystems();
        }

        private void InitializeSubsystems()
        {
            MaterialLibrary.EnsureInitialized();

            _audio = gameObject.AddComponent<ProceduralAudio>();
            _vfx = gameObject.AddComponent<VfxManager>();
            _arena = gameObject.AddComponent<ArenaBuilder>();
            _arena.BuildArena();

            GameObject playerObj = new GameObject("Player");
            _player = playerObj.AddComponent<PlayerController>();

            _weapons = gameObject.AddComponent<WeaponSystem>();
            _orbitalBlades = gameObject.AddComponent<OrbitalBladeSystem>();
            _lightning = gameObject.AddComponent<ChainLightningSystem>();
            _spawner = gameObject.AddComponent<WaveSpawner>();
            _upgrades = gameObject.AddComponent<UpgradeManager>();
            _ui = gameObject.AddComponent<UIManager>();

            _camFollow = CameraFollow.EnsureCamera();
            _camFollow.Target = _player.transform;
            _camFollow.ResetToTarget(Vector3.zero);

            ResetSessionState();
            State = GameState.Title;
            _ui.SyncState(State);
        }

        private void ResetSessionState()
        {
            ElapsedTime = 0f;
            Kills = 0;
            Score = 0;

            _player.ResetPlayer();
            _weapons.ResetWeapon();
            _orbitalBlades.ResetBlades();
            _lightning.ResetLightning();
            _spawner.ResetSpawner();
            _upgrades.ResetUpgrades();
            _vfx.ClearAll();
            _camFollow.ResetToTarget(Vector3.zero);
        }

        public void StartGame()
        {
            ResetSessionState();
            State = GameState.Playing;
            _ui.SyncState(State);
            _ui.ShowBanner("SỐNG SÓT VÀ TIÊU DIỆT ĐỢT TẤN CÔNG!", 2.5f);
        }

        public void RestartGame()
        {
            StartGame();
        }

        public void TogglePause()
        {
            if (State == GameState.Playing)
            {
                State = GameState.Paused;
                _ui.SyncState(State);
            }
            else if (State == GameState.Paused)
            {
                State = GameState.Playing;
                _ui.SyncState(State);
            }
        }

        public void ToggleAutoAim()
        {
            if (_player != null)
            {
                _player.ToggleAutoAim();
            }
        }

        public void TriggerLevelUp()
        {
            State = GameState.LevelUp;
            _upgrades.RollChoices();
            _ui.ShowLevelUpChoices(_upgrades.CurrentChoices);
            _ui.SyncState(State);
        }

        public void SelectUpgrade(int index)
        {
            if (State != GameState.LevelUp)
            {
                return;
            }

            _upgrades.ApplyChoice(index);
            State = GameState.Playing;
            _ui.SyncState(State);
        }

        public void OnEnemyKilled(EnemyController enemy)
        {
            Kills++;
            Score += enemy.ScoreValue;
            if (Score > HighScore)
            {
                HighScore = Score;
                PlayerPrefs.SetInt(HighScoreKey, HighScore);
            }
        }

        public void OnPlayerDied()
        {
            State = GameState.GameOver;
            if (Score > HighScore)
            {
                HighScore = Score;
                PlayerPrefs.SetInt(HighScoreKey, HighScore);
            }
            PlayerPrefs.Save();

            if (_audio != null)
            {
                _audio.PlayGameOver();
            }
            _ui.SyncState(State);
        }

        private void Update()
        {
            if (State == GameState.Playing)
            {
                ElapsedTime += Time.deltaTime;

                if (Input.GetKeyDown(KeyCode.Q))
                {
                    ToggleAutoAim();
                }
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
                {
                    TogglePause();
                }
            }
            else if (State == GameState.Paused)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
                {
                    TogglePause();
                }
            }
            else if (State == GameState.LevelUp)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) SelectUpgrade(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) SelectUpgrade(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) SelectUpgrade(2);
            }
            else if (State == GameState.Title)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                {
                    StartGame();
                }
            }
            else if (State == GameState.GameOver)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.R))
                {
                    RestartGame();
                }
            }
        }
    }
}
