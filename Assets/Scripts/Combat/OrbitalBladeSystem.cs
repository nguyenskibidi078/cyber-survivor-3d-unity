using System.Collections.Generic;
using UnityEngine;

namespace CyberSurvivor
{
    /// <summary>
    /// Spinning neon energy blades orbiting the player that slice enemies on contact.
    /// </summary>
    public sealed class OrbitalBladeSystem : MonoBehaviour
    {
        public static OrbitalBladeSystem Instance { get; private set; }

        public int BladeCount { get; private set; }
        public float Damage = 26f;
        public float OrbitRadius = 3.25f;
        public float SpinSpeed = 195f;

        private readonly List<Transform> _blades = new List<Transform>();
        private readonly Dictionary<int, float> _hitCooldowns = new Dictionary<int, float>();
        private float _angleOffset;
        private Transform _bladeRoot;

        private void Awake()
        {
            Instance = this;
            _bladeRoot = new GameObject("OrbitalBladesRoot").transform;
            _bladeRoot.SetParent(transform, false);
        }

        public void ResetBlades()
        {
            BladeCount = 0;
            Damage = 26f;
            SpinSpeed = 195f;
            _hitCooldowns.Clear();
            RebuildBlades();
        }

        public void AddBlade()
        {
            BladeCount = Mathf.Min(6, BladeCount + 1);
            Damage += 6f;
            SpinSpeed += 14f;
            RebuildBlades();
        }

        private void RebuildBlades()
        {
            for (int i = _blades.Count - 1; i >= 0; i--)
            {
                if (_blades[i] != null)
                {
                    Destroy(_blades[i].gameObject);
                }
            }
            _blades.Clear();

            Material mat = MaterialLibrary.GetEmissive(
                new Color(0.2f, 1f, 0.85f),
                new Color(0.2f, 1.9f, 1.5f));

            for (int i = 0; i < BladeCount; i++)
            {
                GameObject blade = MaterialLibrary.CreatePart(
                    PrimitiveType.Cube,
                    _bladeRoot,
                    $"OrbitalBlade_{i}",
                    Vector3.zero,
                    new Vector3(0.32f, 0.18f, 1.35f),
                    mat,
                    true);
                _blades.Add(blade.transform);
            }
        }

        private void Update()
        {
            if (BladeCount <= 0 || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            {
                return;
            }

            PlayerController player = PlayerController.Instance;
            if (player == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            _angleOffset += SpinSpeed * dt;
            Vector3 center = player.transform.position + new Vector3(0f, 1.0f, 0f);

            // Decay per-enemy cooldowns
            List<int> expired = null;
            List<int> keys = new List<int>(_hitCooldowns.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                int id = keys[i];
                float next = _hitCooldowns[id] - dt;
                if (next <= 0f)
                {
                    if (expired == null) expired = new List<int>();
                    expired.Add(id);
                }
                else
                {
                    _hitCooldowns[id] = next;
                }
            }
            if (expired != null)
            {
                for (int i = 0; i < expired.Count; i++) _hitCooldowns.Remove(expired[i]);
            }

            for (int i = 0; i < _blades.Count; i++)
            {
                Transform blade = _blades[i];
                if (blade == null) continue;

                float rad = (_angleOffset + i * (360f / _blades.Count)) * Mathf.Deg2Rad;
                Vector3 pos = center + new Vector3(Mathf.Cos(rad) * OrbitRadius, 0f, Mathf.Sin(rad) * OrbitRadius);
                blade.position = pos;
                blade.rotation = Quaternion.Euler(0f, -rad * Mathf.Rad2Deg, 0f);

                for (int e = EnemyController.ActiveEnemies.Count - 1; e >= 0; e--)
                {
                    EnemyController enemy = EnemyController.ActiveEnemies[e];
                    if (enemy == null || enemy.IsDead || _hitCooldowns.ContainsKey(enemy.EnemyId))
                    {
                        continue;
                    }

                    Vector3 diff = enemy.transform.position - pos;
                    diff.y = 0f;
                    float hitR = enemy.Radius + 0.72f;
                    if (diff.sqrMagnitude <= hitR * hitR)
                    {
                        _hitCooldowns[enemy.EnemyId] = 0.35f;
                        enemy.TakeDamage(Damage, diff.normalized, 6.5f, false);
                    }
                }
            }
        }
    }
}
