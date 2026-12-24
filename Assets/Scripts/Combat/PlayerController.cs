using UnityEngine;
using UnityEngine.EventSystems;

namespace CyberSurvivor
{
    /// <summary>
    /// Cyber-Marine player controller with multi-part 3D model, CharacterController movement,
    /// hybrid auto-aim/mouse-aim turret, dash with i-frames, health, and XP progression.
    /// </summary>
    public sealed class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        public const float PlayerRadius = 0.62f;

        public float MaxHp { get; private set; } = 100f;
        public float Hp { get; private set; } = 100f;
        public int Level { get; private set; } = 1;
        public int CurrentXp { get; private set; }
        public int XpToNextLevel { get; private set; } = 40;
        public float MoveSpeedMultiplier { get; private set; } = 1f;
        public float PickupRadius { get; private set; } = 4.6f;
        public bool AutoAim { get; private set; } = true;

        public float DashCooldownProgress
        {
            get
            {
                if (_dashCooldownTimer <= 0f) return 1f;
                return Mathf.Clamp01(1f - _dashCooldownTimer / DashCooldownDuration);
            }
        }

        private const float BaseMoveSpeed = 8.4f;
        private const float DashSpeed = 24f;
        private const float DashDuration = 0.18f;
        private const float DashCooldownDuration = 2.2f;

        private CharacterController _cc;
        private Transform _turret;
        private Transform _muzzlePoint;
        private Light _muzzleLight;
        private Transform _hoverRing;
        private Renderer _torsoRenderer;
        private Material _torsoMat;
        private Material _flashMat;

        private float _muzzleFlashTimer;
        private float _invulnTimer;
        private float _hitFlashTimer;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private float _afterimageTimer;
        private Vector3 _dashDir = Vector3.forward;
        private Vector3 _aimDir = Vector3.forward;
        private bool _dashRequested;

        public void RequestDash()
        {
            _dashRequested = true;
        }

        private void Awake()
        {
            Instance = this;
            _cc = gameObject.AddComponent<CharacterController>();
            _cc.radius = 0.56f;
            _cc.height = 1.9f;
            _cc.center = new Vector3(0f, 0.95f, 0f);
            _cc.skinWidth = 0.04f;
            _cc.stepOffset = 0.2f;

            BuildCyberMarineModel();
        }

        private void BuildCyberMarineModel()
        {
            Material darkArmor = MaterialLibrary.GetLit(new Color(0.14f, 0.19f, 0.3f), 0.55f, 0.7f);
            Material cyanArmor = MaterialLibrary.GetLit(new Color(0.12f, 0.58f, 0.85f), 0.65f, 0.6f);
            Material cyanGlow = MaterialLibrary.GetEmissive(new Color(0.15f, 0.95f, 1f), new Color(0.2f, 1.5f, 1.9f));
            Material metal = MaterialLibrary.GetLit(new Color(0.32f, 0.38f, 0.48f), 0.7f, 0.85f);

            _torsoMat = cyanArmor;
            _flashMat = MaterialLibrary.GetEmissive(new Color(1f, 0.35f, 0.35f), new Color(2.0f, 0.4f, 0.4f));

            // Base hover ring
            GameObject ring = MaterialLibrary.CreatePart(
                PrimitiveType.Cylinder,
                transform,
                "HoverRing",
                new Vector3(0f, 0.08f, 0f),
                new Vector3(1.55f, 0.04f, 1.55f),
                cyanGlow);
            _hoverRing = ring.transform;

            // Legs / chassis
            MaterialLibrary.CreatePart(PrimitiveType.Cube, transform, "LegL", new Vector3(-0.24f, 0.42f, 0f), new Vector3(0.32f, 0.76f, 0.4f), darkArmor);
            MaterialLibrary.CreatePart(PrimitiveType.Cube, transform, "LegR", new Vector3(0.24f, 0.42f, 0f), new Vector3(0.32f, 0.76f, 0.4f), darkArmor);

            // Rotating upper body / turret
            _turret = new GameObject("Turret").transform;
            _turret.SetParent(transform, false);
            _turret.localPosition = new Vector3(0f, 0.95f, 0f);

            GameObject torso = MaterialLibrary.CreatePart(PrimitiveType.Cube, _turret, "Torso", new Vector3(0f, 0.22f, 0f), new Vector3(0.95f, 0.82f, 0.65f), cyanArmor);
            _torsoRenderer = torso.GetComponent<Renderer>();

            MaterialLibrary.CreatePart(PrimitiveType.Cube, _turret, "ShoulderL", new Vector3(-0.62f, 0.4f, 0f), new Vector3(0.38f, 0.42f, 0.54f), darkArmor);
            MaterialLibrary.CreatePart(PrimitiveType.Cube, _turret, "ShoulderR", new Vector3(0.62f, 0.4f, 0f), new Vector3(0.38f, 0.42f, 0.54f), darkArmor);
            MaterialLibrary.CreatePart(PrimitiveType.Cube, _turret, "Backpack", new Vector3(0f, 0.28f, -0.45f), new Vector3(0.62f, 0.6f, 0.34f), darkArmor);
            MaterialLibrary.CreatePart(PrimitiveType.Cube, _turret, "PackCore", new Vector3(0f, 0.28f, -0.63f), new Vector3(0.28f, 0.34f, 0.08f), cyanGlow);

            // Helmet & glowing visor
            MaterialLibrary.CreatePart(PrimitiveType.Sphere, _turret, "Helmet", new Vector3(0f, 0.86f, 0.02f), new Vector3(0.62f, 0.62f, 0.62f), darkArmor);
            MaterialLibrary.CreatePart(PrimitiveType.Cube, _turret, "Visor", new Vector3(0f, 0.88f, 0.28f), new Vector3(0.46f, 0.16f, 0.2f), cyanGlow);

            // Twin plasma cannon barrels
            MaterialLibrary.CreatePart(PrimitiveType.Cube, _turret, "BarrelL", new Vector3(-0.5f, 0.18f, 0.55f), new Vector3(0.2f, 0.2f, 0.95f), metal);
            MaterialLibrary.CreatePart(PrimitiveType.Cube, _turret, "BarrelR", new Vector3(0.5f, 0.18f, 0.55f), new Vector3(0.2f, 0.2f, 0.95f), metal);
            MaterialLibrary.CreatePart(PrimitiveType.Cube, _turret, "TipL", new Vector3(-0.5f, 0.18f, 1.02f), new Vector3(0.16f, 0.16f, 0.18f), cyanGlow);
            MaterialLibrary.CreatePart(PrimitiveType.Cube, _turret, "TipR", new Vector3(0.5f, 0.18f, 1.02f), new Vector3(0.16f, 0.16f, 0.18f), cyanGlow);

            _muzzlePoint = new GameObject("MuzzlePoint").transform;
            _muzzlePoint.SetParent(_turret, false);
            _muzzlePoint.localPosition = new Vector3(0f, 0.18f, 1.15f);

            GameObject flashObj = new GameObject("MuzzleLight");
            flashObj.transform.SetParent(_muzzlePoint, false);
            _muzzleLight = flashObj.AddComponent<Light>();
            _muzzleLight.type = LightType.Point;
            _muzzleLight.color = new Color(0.2f, 0.95f, 1f);
            _muzzleLight.range = 6.5f;
            _muzzleLight.intensity = 0f;
            _muzzleLight.enabled = false;
        }

        public void ResetPlayer()
        {
            _cc.enabled = false;
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;
            _cc.enabled = true;

            MaxHp = 100f;
            Hp = 100f;
            Level = 1;
            CurrentXp = 0;
            XpToNextLevel = 40;
            MoveSpeedMultiplier = 1f;
            PickupRadius = 4.6f;
            _invulnTimer = 0f;
            _hitFlashTimer = 0f;
            _dashTimer = 0f;
            _dashCooldownTimer = 0f;
            _dashRequested = false;
            _aimDir = Vector3.forward;

            if (_torsoRenderer != null && _torsoMat != null)
            {
                _torsoRenderer.sharedMaterial = _torsoMat;
            }
            if (_turret != null)
            {
                _turret.localRotation = Quaternion.identity;
            }
        }

        public void ToggleAutoAim()
        {
            AutoAim = !AutoAim;
        }

        public void AddMaxHpAndHeal(float bonusHp, float healFraction)
        {
            MaxHp += bonusHp;
            Hp = Mathf.Min(MaxHp, Hp + MaxHp * healFraction);
        }

        public void AddMoveSpeedAndMagnet(float speedBonus, float magnetBonus)
        {
            MoveSpeedMultiplier += speedBonus;
            PickupRadius += magnetBonus;
        }

        public void AddXp(int amount)
        {
            CurrentXp += amount;
            while (CurrentXp >= XpToNextLevel)
            {
                CurrentXp -= XpToNextLevel;
                Level++;
                XpToNextLevel = Mathf.RoundToInt(XpToNextLevel * 1.38f + 16);

                if (ProceduralAudio.Instance != null)
                {
                    ProceduralAudio.Instance.PlayLevelUp();
                }
                if (VfxManager.Instance != null)
                {
                    VfxManager.Instance.SpawnShockwave(transform.position, new Color(0.25f, 1f, 0.72f), 7f, 0.45f);
                }
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.TriggerLevelUp();
                    break; // Show one upgrade screen cleanly at a time
                }
            }
        }

        public void TakeDamage(float amount, Vector3 sourcePos)
        {
            if (_invulnTimer > 0f || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            {
                return;
            }

            Hp = Mathf.Max(0f, Hp - amount);
            _invulnTimer = 0.42f;
            _hitFlashTimer = 0.14f;
            if (_torsoRenderer != null && _flashMat != null)
            {
                _torsoRenderer.sharedMaterial = _flashMat;
            }

            if (ProceduralAudio.Instance != null)
            {
                ProceduralAudio.Instance.PlayPlayerHit();
            }
            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.Shake(0.45f, 0.18f);
            }
            if (VfxManager.Instance != null)
            {
                VfxManager.Instance.SpawnBurst(transform.position + new Vector3(0f, 1.1f, 0f), new Color(1f, 0.2f, 0.3f), 8, 6.5f, 0.2f);
            }

            if (Hp <= 0f)
            {
                GameManager.Instance.OnPlayerDied();
            }
        }

        public void TriggerMuzzleFlash()
        {
            _muzzleFlashTimer = 0.055f;
            if (_muzzleLight != null)
            {
                _muzzleLight.enabled = true;
                _muzzleLight.intensity = 2.8f;
            }
        }

        private void Update()
        {
            if (_muzzleFlashTimer > 0f)
            {
                _muzzleFlashTimer -= Time.unscaledDeltaTime;
                if (_muzzleFlashTimer <= 0f && _muzzleLight != null)
                {
                    _muzzleLight.enabled = false;
                    _muzzleLight.intensity = 0f;
                }
            }

            if (_hoverRing != null)
            {
                float pulse = 1.5f + Mathf.Sin(Time.unscaledTime * 5f) * 0.08f;
                _hoverRing.localScale = new Vector3(pulse, 0.04f, pulse);
            }

            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (_invulnTimer > 0f) _invulnTimer -= dt;
            if (_dashCooldownTimer > 0f) _dashCooldownTimer -= dt;
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= dt;
                if (_hitFlashTimer <= 0f && _torsoRenderer != null && _torsoMat != null)
                {
                    _torsoRenderer.sharedMaterial = _torsoMat;
                }
            }

            HandleMovementAndDash(dt);
            HandleAimAndFire(dt);
        }

        private void HandleMovementAndDash(float dt)
        {
            float moveX = 0f;
            float moveZ = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) moveX -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) moveX += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) moveZ += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) moveZ -= 1f;

            if (VirtualJoystick.Instance != null)
            {
                Vector2 joy = VirtualJoystick.Instance.InputVector;
                moveX += joy.x;
                moveZ += joy.y;
            }

            Vector3 inputDir = new Vector3(moveX, 0f, moveZ);
            if (inputDir.sqrMagnitude > 1f)
            {
                inputDir.Normalize();
            }

            bool dashPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift) || _dashRequested;
            _dashRequested = false;

            if (dashPressed && _dashCooldownTimer <= 0f && _dashTimer <= 0f)
            {
                _dashTimer = DashDuration;
                _dashCooldownTimer = DashCooldownDuration;
                _invulnTimer = Mathf.Max(_invulnTimer, 0.34f);
                _dashDir = inputDir.sqrMagnitude > 0.01f ? inputDir : _aimDir;
                _afterimageTimer = 0f;

                if (ProceduralAudio.Instance != null)
                {
                    ProceduralAudio.Instance.PlayDash();
                }
            }

            Vector3 velocity;
            if (_dashTimer > 0f)
            {
                _dashTimer -= dt;
                velocity = _dashDir * DashSpeed;
                _afterimageTimer -= dt;
                if (_afterimageTimer <= 0f && VfxManager.Instance != null)
                {
                    _afterimageTimer = 0.045f;
                    VfxManager.Instance.SpawnAfterimage(transform.position, new Color(0.15f, 0.9f, 1f));
                }
            }
            else
            {
                velocity = inputDir * (BaseMoveSpeed * MoveSpeedMultiplier);
            }

            _cc.Move(velocity * dt);
            Vector3 clamped = ArenaBuilder.ClampInsideArena(transform.position, PlayerRadius * 0.4f);
            clamped.y = 0f;
            if ((clamped - transform.position).sqrMagnitude > 0.0001f)
            {
                _cc.enabled = false;
                transform.position = clamped;
                _cc.enabled = true;
            }
        }

        private bool IsPointerOrTouchOverUi()
        {
            if (VirtualJoystick.Instance != null && VirtualJoystick.Instance.IsDragging)
            {
                return true;
            }

            if (EventSystem.current == null)
            {
                return false;
            }

            if (EventSystem.current.IsPointerOverGameObject())
            {
                return true;
            }

            for (int i = 0; i < Input.touchCount; i++)
            {
                if (EventSystem.current.IsPointerOverGameObject(Input.GetTouch(i).fingerId))
                {
                    return true;
                }
            }

            return false;
        }

        private void HandleAimAndFire(float dt)
        {
            bool pointerOverUi = IsPointerOrTouchOverUi();
            bool hasTouches = Input.touchCount > 0;
            bool manualHold = hasTouches ? false : (Input.GetMouseButton(0) && !pointerOverUi);
            bool shouldFire = false;

            if (manualHold || !AutoAim)
            {
                if (TryGetMouseGroundDir(out Vector3 mouseDir))
                {
                    _aimDir = mouseDir;
                    shouldFire = manualHold || !AutoAim && EnemyController.ActiveEnemies.Count > 0;
                }
            }
            else
            {
                EnemyController target = FindNearestEnemy(24f);
                if (target != null)
                {
                    Vector3 d = target.transform.position - transform.position;
                    d.y = 0f;
                    if (d.sqrMagnitude > 0.01f)
                    {
                        _aimDir = d.normalized;
                        shouldFire = true;
                    }
                }
            }

            if (_turret != null && _aimDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(_aimDir, Vector3.up);
                _turret.rotation = Quaternion.Slerp(_turret.rotation, targetRot, Mathf.Clamp01(18f * dt));
            }

            if (shouldFire && WeaponSystem.Instance != null && _muzzlePoint != null)
            {
                WeaponSystem.Instance.TryFire(_muzzlePoint.position, _aimDir);
            }
        }

        private bool TryGetMouseGroundDir(out Vector3 dir)
        {
            dir = _aimDir;
            Camera cam = CameraFollow.Instance != null ? CameraFollow.Instance.UnityCamera : Camera.main;
            if (cam == null) return false;

            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            Plane ground = new Plane(Vector3.up, new Vector3(0f, 0.8f, 0f));
            if (ground.Raycast(ray, out float enter))
            {
                Vector3 hit = ray.GetPoint(enter);
                Vector3 d = hit - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.04f)
                {
                    dir = d.normalized;
                    return true;
                }
            }
            return false;
        }

        private EnemyController FindNearestEnemy(float range)
        {
            EnemyController best = null;
            float bestSq = range * range;

            for (int i = 0; i < EnemyController.ActiveEnemies.Count; i++)
            {
                EnemyController e = EnemyController.ActiveEnemies[i];
                if (e == null || e.IsDead) continue;
                float sq = (e.transform.position - transform.position).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = e;
                }
            }
            return best;
        }
    }
}
