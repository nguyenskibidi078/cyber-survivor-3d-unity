using System.Collections.Generic;
using UnityEngine;

namespace CyberSurvivor
{
    public enum EnemyType
    {
        SwarmDrone,
        BruiserMech,
        DasherStriker,
        BossOverlord
    }

    /// <summary>
    /// Stylized multi-part 3D enemy with distinct silhouettes, AI behaviors, hit flash, knockback, and boss nova attacks.
    /// </summary>
    public sealed class EnemyController : MonoBehaviour
    {
        public static readonly List<EnemyController> ActiveEnemies = new List<EnemyController>();

        public EnemyType Type { get; private set; }
        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        public float Radius { get; private set; }
        public float ContactDamage { get; private set; }
        public int XpValue { get; private set; }
        public int ScoreValue { get; private set; }
        public bool IsDead { get; private set; }

        private float _moveSpeed;
        private float _hitFlashTimer;
        private Vector3 _knockbackVel;
        private float _animSeed;
        private float _specialTimer;
        private float _dashTimer;
        private Vector3 _dashDir;
        private bool _isTelegraphing;
        private float _novaTimer;

        private Transform _visualRoot;
        private Transform _shieldRing;
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<Material> _baseMaterials = new List<Material>();
        private Material _flashMat;

        private static int _nextId = 1;
        public int EnemyId { get; private set; }

        public static EnemyController Spawn(EnemyType type, Vector3 position, float difficultyScale, Transform parent)
        {
            GameObject go = new GameObject($"Enemy_{type}_{_nextId}");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            EnemyController enemy = go.AddComponent<EnemyController>();
            enemy.Initialize(type, difficultyScale);
            return enemy;
        }

        private void Initialize(EnemyType type, float difficultyScale)
        {
            EnemyId = _nextId++;
            Type = type;
            _animSeed = Random.Range(0f, 100f);
            _flashMat = MaterialLibrary.GetEmissive(Color.white, new Color(1.8f, 1.8f, 1.8f));

            _visualRoot = new GameObject("Visual").transform;
            _visualRoot.SetParent(transform, false);

            switch (type)
            {
                case EnemyType.SwarmDrone:
                    MaxHp = 32f * difficultyScale;
                    _moveSpeed = 4.6f + Mathf.Min(2.0f, (difficultyScale - 1f) * 0.6f);
                    Radius = 0.65f;
                    ContactDamage = 9f;
                    XpValue = 12;
                    ScoreValue = 50;
                    BuildSwarmDrone();
                    break;

                case EnemyType.BruiserMech:
                    MaxHp = 115f * difficultyScale;
                    _moveSpeed = 2.85f + Mathf.Min(1.2f, (difficultyScale - 1f) * 0.35f);
                    Radius = 1.05f;
                    ContactDamage = 18f;
                    XpValue = 30;
                    ScoreValue = 140;
                    BuildBruiserMech();
                    break;

                case EnemyType.DasherStriker:
                    MaxHp = 58f * difficultyScale;
                    _moveSpeed = 5.4f + Mathf.Min(1.8f, (difficultyScale - 1f) * 0.5f);
                    Radius = 0.72f;
                    ContactDamage = 14f;
                    XpValue = 22;
                    ScoreValue = 100;
                    _specialTimer = Random.Range(1.8f, 3.0f);
                    BuildDasherStriker();
                    break;

                case EnemyType.BossOverlord:
                    MaxHp = 1350f * difficultyScale;
                    _moveSpeed = 2.3f;
                    Radius = 2.15f;
                    ContactDamage = 28f;
                    XpValue = 260;
                    ScoreValue = 1500;
                    _novaTimer = 3.2f;
                    BuildBossOverlord();
                    break;
            }

            Hp = MaxHp;
            ActiveEnemies.Add(this);
        }

        private void RegisterRenderer(GameObject go)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                _renderers.Add(r);
                _baseMaterials.Add(r.sharedMaterial);
            }
        }

        private void BuildSwarmDrone()
        {
            Material hull = MaterialLibrary.GetLit(new Color(0.75f, 0.14f, 0.2f), 0.6f, 0.5f);
            Material eye = MaterialLibrary.GetEmissive(new Color(1f, 0.3f, 0.3f), new Color(1.9f, 0.3f, 0.2f));
            Material wing = MaterialLibrary.GetLit(new Color(0.28f, 0.08f, 0.14f), 0.5f, 0.6f);

            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Sphere, _visualRoot, "Core", new Vector3(0f, 0.9f, 0f), new Vector3(0.95f, 0.7f, 1.15f), hull));
            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Cube, _visualRoot, "WingL", new Vector3(-0.62f, 0.9f, -0.05f), new Vector3(0.55f, 0.12f, 0.45f), wing));
            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Cube, _visualRoot, "WingR", new Vector3(0.62f, 0.9f, -0.05f), new Vector3(0.55f, 0.12f, 0.45f), wing));
            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Sphere, _visualRoot, "Eye", new Vector3(0f, 0.92f, 0.48f), new Vector3(0.35f, 0.22f, 0.25f), eye));
        }

        private void BuildBruiserMech()
        {
            Material armor = MaterialLibrary.GetLit(new Color(0.42f, 0.16f, 0.58f), 0.45f, 0.65f);
            Material trim = MaterialLibrary.GetEmissive(new Color(1f, 0.5f, 0.1f), new Color(1.6f, 0.7f, 0.1f));
            Material dark = MaterialLibrary.GetLit(new Color(0.18f, 0.12f, 0.26f), 0.4f, 0.7f);

            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Cube, _visualRoot, "Torso", new Vector3(0f, 1.25f, 0f), new Vector3(1.55f, 1.3f, 1.15f), armor));
            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Cube, _visualRoot, "ShoulderL", new Vector3(-0.98f, 1.55f, 0f), new Vector3(0.55f, 0.75f, 0.85f), dark));
            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Cube, _visualRoot, "ShoulderR", new Vector3(0.98f, 1.55f, 0f), new Vector3(0.55f, 0.75f, 0.85f), dark));
            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Cube, _visualRoot, "LegL", new Vector3(-0.46f, 0.4f, 0f), new Vector3(0.45f, 0.8f, 0.55f), dark));
            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Cube, _visualRoot, "LegR", new Vector3(0.46f, 0.4f, 0f), new Vector3(0.45f, 0.8f, 0.55f), dark));
            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Cube, _visualRoot, "CoreVisor", new Vector3(0f, 1.38f, 0.58f), new Vector3(1.05f, 0.34f, 0.18f), trim));
        }

        private void BuildDasherStriker()
        {
            Material body = MaterialLibrary.GetLit(new Color(0.95f, 0.72f, 0.12f), 0.7f, 0.5f);
            Material accent = MaterialLibrary.GetEmissive(new Color(1f, 0.25f, 0.12f), new Color(1.8f, 0.4f, 0.1f));

            GameObject nose = MaterialLibrary.CreatePart(PrimitiveType.Cube, _visualRoot, "Chassis", new Vector3(0f, 0.85f, 0f), new Vector3(0.8f, 0.45f, 1.45f), body);
            RegisterRenderer(nose);
            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Cube, _visualRoot, "FinL", new Vector3(-0.56f, 0.85f, -0.35f), new Vector3(0.45f, 0.12f, 0.75f), accent));
            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Cube, _visualRoot, "FinR", new Vector3(0.56f, 0.85f, -0.35f), new Vector3(0.45f, 0.12f, 0.75f), accent));
            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Sphere, _visualRoot, "Thruster", new Vector3(0f, 0.85f, -0.78f), new Vector3(0.45f, 0.35f, 0.35f), accent));
        }

        private void BuildBossOverlord()
        {
            Material darkArmor = MaterialLibrary.GetLit(new Color(0.18f, 0.08f, 0.24f), 0.65f, 0.8f);
            Material coreGlow = MaterialLibrary.GetEmissive(new Color(1f, 0.16f, 0.42f), new Color(2.2f, 0.25f, 0.65f));
            Material goldTrim = MaterialLibrary.GetEmissive(new Color(1f, 0.78f, 0.2f), new Color(1.5f, 1.0f, 0.2f));

            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Sphere, _visualRoot, "Core", new Vector3(0f, 2.3f, 0f), new Vector3(2.8f, 2.8f, 2.8f), darkArmor));
            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Sphere, _visualRoot, "Heart", new Vector3(0f, 2.3f, 1.15f), new Vector3(1.2f, 1.0f, 0.8f), coreGlow));
            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Cube, _visualRoot, "Crown", new Vector3(0f, 3.85f, 0f), new Vector3(2.2f, 0.45f, 2.2f), goldTrim));
            RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Cylinder, _visualRoot, "Base", new Vector3(0f, 0.6f, 0f), new Vector3(3.4f, 0.6f, 3.4f), darkArmor));

            _shieldRing = new GameObject("ShieldRing").transform;
            _shieldRing.SetParent(_visualRoot, false);
            _shieldRing.localPosition = new Vector3(0f, 2.2f, 0f);

            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * 2.55f, 0f, Mathf.Sin(angle) * 2.55f);
                RegisterRenderer(MaterialLibrary.CreatePart(PrimitiveType.Cube, _shieldRing, $"ShieldNode_{i}", pos, new Vector3(0.75f, 1.2f, 0.75f), coreGlow));
            }
        }

        public void TakeDamage(float amount, Vector3 knockbackDir, float knockbackForce, bool isCrit)
        {
            if (IsDead)
            {
                return;
            }

            Hp -= amount;
            _hitFlashTimer = 0.085f;
            SetFlash(true);

            float resist = Type == EnemyType.BossOverlord ? 0.1f : (Type == EnemyType.BruiserMech ? 0.45f : 1f);
            knockbackDir.y = 0f;
            if (knockbackDir.sqrMagnitude > 0.001f)
            {
                _knockbackVel += knockbackDir.normalized * knockbackForce * resist;
            }

            if (VfxManager.Instance != null)
            {
                VfxManager.Instance.SpawnDamageNumber(transform.position, Mathf.RoundToInt(amount), isCrit);
                VfxManager.Instance.SpawnBurst(
                    transform.position + new Vector3(0f, 1.0f, 0f),
                    isCrit ? new Color(1f, 0.85f, 0.2f) : new Color(0.35f, 0.9f, 1f),
                    isCrit ? 6 : 3,
                    5.5f,
                    0.16f);
            }

            if (ProceduralAudio.Instance != null)
            {
                ProceduralAudio.Instance.PlayHit();
            }

            if (Hp <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            if (IsDead)
            {
                return;
            }

            IsDead = true;
            ActiveEnemies.Remove(this);

            Color burstColor = Type switch
            {
                EnemyType.SwarmDrone => new Color(1f, 0.28f, 0.28f),
                EnemyType.BruiserMech => new Color(0.8f, 0.3f, 1f),
                EnemyType.DasherStriker => new Color(1f, 0.78f, 0.2f),
                _ => new Color(1f, 0.2f, 0.55f)
            };

            if (VfxManager.Instance != null)
            {
                bool isBoss = Type == EnemyType.BossOverlord;
                VfxManager.Instance.SpawnBurst(
                    transform.position + new Vector3(0f, 1f, 0f),
                    burstColor,
                    isBoss ? 26 : 10,
                    isBoss ? 12f : 7.5f,
                    isBoss ? 0.42f : 0.24f);
                VfxManager.Instance.SpawnShockwave(
                    transform.position,
                    burstColor,
                    isBoss ? 11f : 3.4f,
                    isBoss ? 0.55f : 0.28f);
            }

            if (ProceduralAudio.Instance != null)
            {
                ProceduralAudio.Instance.PlayExplosion();
            }

            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.Shake(Type == EnemyType.BossOverlord ? 0.95f : 0.14f, Type == EnemyType.BossOverlord ? 0.45f : 0.1f);
            }

            // Drop XP crystals
            if (WaveSpawner.Instance != null)
            {
                int drops = Type == EnemyType.BossOverlord ? 6 : 1;
                int xpEach = Mathf.Max(1, XpValue / drops);
                for (int i = 0; i < drops; i++)
                {
                    Vector3 offset = drops > 1
                        ? new Vector3(Random.Range(-1.6f, 1.6f), 0f, Random.Range(-1.6f, 1.6f))
                        : Vector3.zero;
                    WaveSpawner.Instance.SpawnXpGem(transform.position + offset, xpEach, Type != EnemyType.SwarmDrone);
                }
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnEnemyKilled(this);
            }

            Destroy(gameObject);
        }

        private void SetFlash(bool flash)
        {
            for (int i = 0; i < _renderers.Count; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].sharedMaterial = flash ? _flashMat : _baseMaterials[i];
                }
            }
        }

        private void Update()
        {
            if (IsDead || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= dt;
                if (_hitFlashTimer <= 0f)
                {
                    SetFlash(false);
                }
            }

            PlayerController player = PlayerController.Instance;
            if (player == null)
            {
                return;
            }

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            Vector3 dir = dist > 0.001f ? toPlayer / dist : Vector3.forward;

            // Movement velocity per archetype
            Vector3 move = dir * _moveSpeed;

            if (Type == EnemyType.DasherStriker)
            {
                if (_dashTimer > 0f)
                {
                    _dashTimer -= dt;
                    move = _dashDir * (_moveSpeed * 3.1f);
                }
                else
                {
                    _specialTimer -= dt;
                    if (_specialTimer <= 0.45f && dist < 13f)
                    {
                        _isTelegraphing = true;
                        move = dir * (_moveSpeed * 0.2f);
                        if (_specialTimer <= 0f)
                        {
                            _isTelegraphing = false;
                            _dashDir = dir;
                            _dashTimer = 0.28f;
                            _specialTimer = Random.Range(2.8f, 4.0f);
                        }
                    }
                    else
                    {
                        _isTelegraphing = false;
                    }
                }
            }

            if (Type == EnemyType.BossOverlord)
            {
                if (_shieldRing != null)
                {
                    _shieldRing.Rotate(0f, 110f * dt, 0f);
                }

                _novaTimer -= dt;
                if (_novaTimer <= 0f)
                {
                    _novaTimer = 3.8f;
                    FireBossNova();
                }
            }

            // Soft separation from neighbors so swarms fan out organically
            Vector3 separation = Vector3.zero;
            int sepCount = 0;
            for (int i = 0; i < ActiveEnemies.Count; i++)
            {
                EnemyController other = ActiveEnemies[i];
                if (other == this || other == null || other.IsDead) continue;
                Vector3 diff = transform.position - other.transform.position;
                diff.y = 0f;
                float minDist = Radius + other.Radius;
                float sq = diff.sqrMagnitude;
                if (sq > 0.0001f && sq < minDist * minDist)
                {
                    float d = Mathf.Sqrt(sq);
                    separation += (diff / d) * ((minDist - d) / minDist);
                    sepCount++;
                    if (sepCount >= 5) break;
                }
            }
            if (sepCount > 0)
            {
                move += separation * 4.5f;
            }

            // Apply knockback decay
            move += _knockbackVel;
            _knockbackVel = Vector3.Lerp(_knockbackVel, Vector3.zero, Mathf.Clamp01(10f * dt));

            Vector3 nextPos = transform.position + move * dt;
            nextPos = ArenaBuilder.ClampInsideArena(nextPos, Radius * 0.6f);

            if (Type != EnemyType.BossOverlord && ArenaBuilder.HitsObstacle(nextPos + new Vector3(0f, 1f, 0f), Radius * 0.65f))
            {
                Vector3 slideX = new Vector3(nextPos.x, transform.position.y, transform.position.z);
                Vector3 slideZ = new Vector3(transform.position.x, transform.position.y, nextPos.z);
                if (!ArenaBuilder.HitsObstacle(slideX + new Vector3(0f, 1f, 0f), Radius * 0.65f))
                {
                    nextPos = slideX;
                }
                else if (!ArenaBuilder.HitsObstacle(slideZ + new Vector3(0f, 1f, 0f), Radius * 0.65f))
                {
                    nextPos = slideZ;
                }
                else
                {
                    nextPos = transform.position;
                }
            }

            nextPos.y = 0f;
            transform.position = nextPos;

            Vector3 faceDir = (_dashTimer > 0f) ? _dashDir : dir;
            if (faceDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(faceDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Mathf.Clamp01(10f * dt));
            }

            // Subtle hover/bob animation
            float bob = Type == EnemyType.SwarmDrone
                ? Mathf.Sin(Time.time * 7f + _animSeed) * 0.16f
                : Mathf.Sin(Time.time * 3.5f + _animSeed) * 0.06f;
            if (_visualRoot != null)
            {
                _visualRoot.localPosition = new Vector3(0f, bob, 0f);
                if (_isTelegraphing)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 35f) * 0.12f;
                    _visualRoot.localScale = Vector3.one * pulse;
                }
                else
                {
                    _visualRoot.localScale = Vector3.one;
                }
            }

            // Check contact damage against player
            if (dist < Radius + PlayerController.PlayerRadius)
            {
                player.TakeDamage(ContactDamage, transform.position);
            }
        }

        private void FireBossNova()
        {
            const int count = 12;
            float baseAngle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 origin = transform.position + new Vector3(0f, 1.0f, 0f);

            if (VfxManager.Instance != null)
            {
                VfxManager.Instance.SpawnShockwave(transform.position, new Color(1f, 0.2f, 0.55f), 6.5f, 0.35f);
            }

            for (int i = 0; i < count; i++)
            {
                float angle = baseAngle + i * (Mathf.PI * 2f / count);
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Projectile.SpawnEnemyBolt(origin, dir, 10.5f, 14f, transform.parent);
            }
        }

        private void OnDestroy()
        {
            ActiveEnemies.Remove(this);
        }

        public static void ClearAllEnemies()
        {
            for (int i = ActiveEnemies.Count - 1; i >= 0; i--)
            {
                if (ActiveEnemies[i] != null)
                {
                    Destroy(ActiveEnemies[i].gameObject);
                }
            }
            ActiveEnemies.Clear();
        }
    }
}
