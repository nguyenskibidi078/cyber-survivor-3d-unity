using System.Collections.Generic;
using UnityEngine;

namespace CyberSurvivor
{
    /// <summary>
    /// Fast neon plasma bolt for both player weapons (with pierce/crit/knockback) and boss nova attacks.
    /// </summary>
    public sealed class Projectile : MonoBehaviour
    {
        public static readonly List<Projectile> ActiveProjectiles = new List<Projectile>();

        private Vector3 _direction;
        private float _speed;
        private float _damage;
        private int _pierceLeft;
        private float _lifeLeft;
        private bool _isCrit;
        private bool _isEnemy;
        private readonly HashSet<int> _hitIds = new HashSet<int>();

        public static Projectile SpawnPlayerBolt(
            Vector3 origin,
            Vector3 direction,
            float speed,
            float damage,
            int pierce,
            bool isCrit,
            Transform parent)
        {
            GameObject go = new GameObject("PlayerBolt");
            go.transform.SetParent(parent, false);
            go.transform.position = origin;
            go.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

            Color col = isCrit ? new Color(1f, 0.85f, 0.2f) : new Color(0.15f, 0.95f, 1f);
            Material mat = MaterialLibrary.GetEmissive(col, col * 2.0f);
            MaterialLibrary.CreatePart(
                PrimitiveType.Cube,
                go.transform,
                "Mesh",
                Vector3.zero,
                isCrit ? new Vector3(0.28f, 0.22f, 1.05f) : new Vector3(0.22f, 0.18f, 0.92f),
                mat,
                true);

            Projectile p = go.AddComponent<Projectile>();
            p._direction = direction.normalized;
            p._speed = speed;
            p._damage = damage;
            p._pierceLeft = pierce;
            p._lifeLeft = 1.6f;
            p._isCrit = isCrit;
            p._isEnemy = false;
            ActiveProjectiles.Add(p);
            return p;
        }

        public static Projectile SpawnEnemyBolt(
            Vector3 origin,
            Vector3 direction,
            float speed,
            float damage,
            Transform parent)
        {
            GameObject go = new GameObject("EnemyBolt");
            go.transform.SetParent(parent, false);
            go.transform.position = origin;
            go.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

            Color col = new Color(1f, 0.2f, 0.48f);
            Material mat = MaterialLibrary.GetEmissive(col, col * 2.1f);
            MaterialLibrary.CreatePart(
                PrimitiveType.Sphere,
                go.transform,
                "Mesh",
                Vector3.zero,
                new Vector3(0.55f, 0.55f, 0.55f),
                mat,
                true);

            Projectile p = go.AddComponent<Projectile>();
            p._direction = direction.normalized;
            p._speed = speed;
            p._damage = damage;
            p._pierceLeft = 0;
            p._lifeLeft = 4.2f;
            p._isEnemy = true;
            ActiveProjectiles.Add(p);
            return p;
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            _lifeLeft -= dt;
            if (_lifeLeft <= 0f)
            {
                RemoveSelf();
                return;
            }

            Vector3 nextPos = transform.position + _direction * _speed * dt;
            transform.position = nextPos;

            // Out of arena or hit pillar
            if (Mathf.Abs(nextPos.x) > ArenaBuilder.HalfSize ||
                Mathf.Abs(nextPos.z) > ArenaBuilder.HalfSize ||
                ArenaBuilder.HitsObstacle(nextPos, _isEnemy ? 0.25f : 0.16f))
            {
                if (VfxManager.Instance != null)
                {
                    VfxManager.Instance.SpawnBurst(
                        nextPos,
                        _isEnemy ? new Color(1f, 0.22f, 0.5f) : new Color(0.2f, 0.9f, 1f),
                        3,
                        4f,
                        0.14f);
                }
                RemoveSelf();
                return;
            }

            if (_isEnemy)
            {
                PlayerController player = PlayerController.Instance;
                if (player != null)
                {
                    Vector3 diff = player.transform.position - nextPos;
                    diff.y = 0f;
                    if (diff.sqrMagnitude <= (PlayerController.PlayerRadius + 0.3f) * (PlayerController.PlayerRadius + 0.3f))
                    {
                        player.TakeDamage(_damage, nextPos);
                        RemoveSelf();
                    }
                }
                return;
            }

            // Player bolt checks active enemies
            for (int i = EnemyController.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = EnemyController.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead || _hitIds.Contains(enemy.EnemyId))
                {
                    continue;
                }

                Vector3 diff = enemy.transform.position - nextPos;
                diff.y = 0f;
                float hitRadius = enemy.Radius + 0.35f;
                if (diff.sqrMagnitude <= hitRadius * hitRadius)
                {
                    _hitIds.Add(enemy.EnemyId);
                    enemy.TakeDamage(_damage, _direction, 5.2f, _isCrit);

                    if (_pierceLeft <= 0)
                    {
                        RemoveSelf();
                        return;
                    }
                    _pierceLeft--;
                }
            }
        }

        private void RemoveSelf()
        {
            ActiveProjectiles.Remove(this);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            ActiveProjectiles.Remove(this);
        }

        public static void ClearAll()
        {
            for (int i = ActiveProjectiles.Count - 1; i >= 0; i--)
            {
                if (ActiveProjectiles[i] != null)
                {
                    Destroy(ActiveProjectiles[i].gameObject);
                }
            }
            ActiveProjectiles.Clear();
        }
    }
}
