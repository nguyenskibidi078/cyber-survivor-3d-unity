using UnityEngine;

namespace CyberSurvivor
{
    /// <summary>
    /// Controls the player's primary plasma twin-cannon with fan multi-shot, pierce, fire rate, and crit chance.
    /// </summary>
    public sealed class WeaponSystem : MonoBehaviour
    {
        public static WeaponSystem Instance { get; private set; }

        public int ProjectileCount = 1;
        public float FireRate = 4.2f;
        public float BaseDamage = 20f;
        public int PierceCount = 0;
        public float CritChance = 0.16f;
        public float BulletSpeed = 29f;

        private float _cooldown;
        private Transform _projectilesRoot;

        private void Awake()
        {
            Instance = this;
            _projectilesRoot = new GameObject("ProjectilesRoot").transform;
            _projectilesRoot.SetParent(transform, false);
        }

        public void ResetWeapon()
        {
            Projectile.ClearAll();
            ProjectileCount = 1;
            FireRate = 4.2f;
            BaseDamage = 20f;
            PierceCount = 0;
            CritChance = 0.16f;
            BulletSpeed = 29f;
            _cooldown = 0.15f;
        }

        public void TryFire(Vector3 muzzlePos, Vector3 forwardDir)
        {
            _cooldown -= Time.deltaTime;
            if (_cooldown > 0f)
            {
                return;
            }

            _cooldown = 1f / Mathf.Max(0.5f, FireRate);
            forwardDir.y = 0f;
            if (forwardDir.sqrMagnitude < 0.001f)
            {
                forwardDir = Vector3.forward;
            }
            forwardDir.Normalize();

            float spreadStep = 9f;
            float startAngle = -spreadStep * (ProjectileCount - 1) * 0.5f;

            for (int i = 0; i < ProjectileCount; i++)
            {
                float angle = startAngle + i * spreadStep;
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * forwardDir;
                bool isCrit = Random.value < CritChance;
                float dmg = isCrit ? BaseDamage * 1.85f : BaseDamage;
                Projectile.SpawnPlayerBolt(muzzlePos, dir, BulletSpeed, dmg, PierceCount, isCrit, _projectilesRoot);
            }

            if (ProceduralAudio.Instance != null)
            {
                ProceduralAudio.Instance.PlayShot();
            }

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.TriggerMuzzleFlash();
            }
        }
    }
}
