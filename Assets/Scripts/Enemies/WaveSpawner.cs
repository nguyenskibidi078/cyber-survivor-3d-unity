using UnityEngine;

namespace CyberSurvivor
{
    /// <summary>
    /// Escalating survivor wave director spawning drones, bruisers, dashers, and periodic Boss Overlords.
    /// </summary>
    public sealed class WaveSpawner : MonoBehaviour
    {
        public static WaveSpawner Instance { get; private set; }

        public int CurrentWave { get; private set; } = 1;
        public EnemyController ActiveBoss { get; private set; }

        private Transform _enemiesRoot;
        private Transform _gemsRoot;
        private float _spawnTimer;
        private float _nextBossTime = 60f;
        private int _bossCount;

        private void Awake()
        {
            Instance = this;
            _enemiesRoot = new GameObject("EnemiesRoot").transform;
            _enemiesRoot.SetParent(transform, false);
            _gemsRoot = new GameObject("GemsRoot").transform;
            _gemsRoot.SetParent(transform, false);
        }

        public void ResetSpawner()
        {
            EnemyController.ClearAllEnemies();
            XpGem.ClearAllGems();
            CurrentWave = 1;
            ActiveBoss = null;
            _spawnTimer = 0.6f;
            _nextBossTime = 60f;
            _bossCount = 0;
        }

        public void SpawnXpGem(Vector3 position, int xpValue, bool isLarge)
        {
            XpGem.Spawn(ArenaBuilder.ClampInsideArena(position, 0.8f), xpValue, isLarge, _gemsRoot);
        }

        public Transform GetEnemiesRoot() => _enemiesRoot;

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            {
                return;
            }

            float elapsed = GameManager.Instance.ElapsedTime;
            CurrentWave = 1 + Mathf.FloorToInt(elapsed / 25f);

            if (ActiveBoss != null && ActiveBoss.IsDead)
            {
                ActiveBoss = null;
            }

            // Boss every 60 seconds
            if (elapsed >= _nextBossTime)
            {
                _nextBossTime += 60f;
                _bossCount++;
                SpawnBoss();
            }

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                int maxEnemies = Mathf.Min(90, 26 + CurrentWave * 7);
                if (EnemyController.ActiveEnemies.Count < maxEnemies)
                {
                    int batch = Mathf.Clamp(2 + CurrentWave / 2, 2, 7);
                    for (int i = 0; i < batch; i++)
                    {
                        SpawnWaveEnemy(elapsed);
                    }
                }

                float interval = Mathf.Max(0.45f, 1.55f - CurrentWave * 0.11f);
                _spawnTimer = interval;
            }
        }

        private void SpawnWaveEnemy(float elapsed)
        {
            float roll = Random.value;
            EnemyType type = EnemyType.SwarmDrone;

            if (elapsed >= 40f && roll > 0.72f)
            {
                type = EnemyType.DasherStriker;
            }
            else if (elapsed >= 18f && roll > 0.48f)
            {
                type = EnemyType.BruiserMech;
            }

            float diff = 1f + (CurrentWave - 1) * 0.2f + (elapsed / 180f) * 0.4f;
            Vector3 pos = GetRingSpawnPoint(15f, 22f);
            EnemyController.Spawn(type, pos, diff, _enemiesRoot);
        }

        private void SpawnBoss()
        {
            float diff = 1f + (_bossCount - 1) * 0.65f;
            Vector3 pos = GetRingSpawnPoint(16f, 21f);
            ActiveBoss = EnemyController.Spawn(EnemyType.BossOverlord, pos, diff, _enemiesRoot);

            if (ProceduralAudio.Instance != null)
            {
                ProceduralAudio.Instance.PlayBossSpawn();
            }

            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.Shake(0.45f, 0.3f);
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowBanner("CẢNH BÁO: BOSS OVERLORD XUẤT HIỆN!", 3.2f);
            }
        }

        private Vector3 GetRingSpawnPoint(float minDist, float maxDist)
        {
            PlayerController player = PlayerController.Instance;
            Vector3 center = player != null ? player.transform.position : Vector3.zero;

            for (int attempt = 0; attempt < 8; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(minDist, maxDist);
                Vector3 candidate = center + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                candidate = ArenaBuilder.ClampInsideArena(candidate, 1.5f);
                if (!ArenaBuilder.HitsObstacle(candidate + new Vector3(0f, 1f, 0f), 1.1f))
                {
                    return candidate;
                }
            }

            return ArenaBuilder.ClampInsideArena(new Vector3(Random.Range(-22f, 22f), 0f, Random.Range(-22f, 22f)), 1.5f);
        }
    }
}
