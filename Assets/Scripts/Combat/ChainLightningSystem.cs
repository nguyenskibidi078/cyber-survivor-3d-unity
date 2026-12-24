using System.Collections.Generic;
using UnityEngine;

namespace CyberSurvivor
{
    /// <summary>
    /// Periodic high-voltage chain lightning jumping across nearby enemies using jagged 3D LineRenderers.
    /// </summary>
    public sealed class ChainLightningSystem : MonoBehaviour
    {
        public static ChainLightningSystem Instance { get; private set; }

        public int Level { get; private set; }
        public int JumpCount => 2 + Level;
        public float Damage => 24f + Level * 12f;
        public float Cooldown => Mathf.Max(1.1f, 3.0f - Level * 0.32f);

        private sealed class ArcVisual
        {
            public LineRenderer Line;
            public float Life;
            public float MaxLife;
        }

        private float _timer;
        private readonly List<ArcVisual> _arcs = new List<ArcVisual>();
        private Transform _root;
        private Material _boltMat;

        private void Awake()
        {
            Instance = this;
            _root = new GameObject("LightningRoot").transform;
            _root.SetParent(transform, false);
        }

        public void ResetLightning()
        {
            Level = 0;
            _timer = 1.0f;
            for (int i = _arcs.Count - 1; i >= 0; i--)
            {
                if (_arcs[i].Line != null)
                {
                    Destroy(_arcs[i].Line.gameObject);
                }
            }
            _arcs.Clear();
        }

        public void UpgradeLevel()
        {
            Level = Mathf.Min(5, Level + 1);
            _timer = Mathf.Min(_timer, 0.35f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _arcs.Count - 1; i >= 0; i--)
            {
                ArcVisual arc = _arcs[i];
                arc.Life += dt;
                if (arc.Life >= arc.MaxLife || arc.Line == null)
                {
                    if (arc.Line != null) Destroy(arc.Line.gameObject);
                    _arcs.RemoveAt(i);
                }
                else
                {
                    float width = Mathf.Lerp(0.24f, 0.02f, arc.Life / arc.MaxLife);
                    arc.Line.startWidth = width;
                    arc.Line.endWidth = width * 0.7f;
                }
            }

            if (Level <= 0 || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            {
                return;
            }

            _timer -= dt;
            if (_timer > 0f)
            {
                return;
            }

            PlayerController player = PlayerController.Instance;
            if (player == null || EnemyController.ActiveEnemies.Count == 0)
            {
                _timer = 0.25f;
                return;
            }

            EnemyController first = FindNearest(player.transform.position, 16f, null);
            if (first == null)
            {
                _timer = 0.25f;
                return;
            }

            _timer = Cooldown;
            if (_boltMat == null)
            {
                _boltMat = MaterialLibrary.GetEmissive(
                    new Color(0.55f, 0.9f, 1f),
                    new Color(0.8f, 1.8f, 2.5f));
            }

            HashSet<int> visited = new HashSet<int>();
            Vector3 fromPos = player.transform.position + new Vector3(0f, 1.15f, 0f);
            EnemyController current = first;

            for (int jump = 0; jump < JumpCount && current != null; jump++)
            {
                visited.Add(current.EnemyId);
                Vector3 toPos = current.transform.position + new Vector3(0f, 1.0f, 0f);
                SpawnArc(fromPos, toPos);

                Vector3 pushDir = toPos - fromPos;
                pushDir.y = 0f;
                current.TakeDamage(Damage, pushDir.normalized, 3.0f, false);

                fromPos = toPos;
                current = FindNearest(toPos, 8.5f, visited);
            }

            if (ProceduralAudio.Instance != null)
            {
                ProceduralAudio.Instance.PlayLightning();
            }
        }

        private EnemyController FindNearest(Vector3 origin, float maxRange, HashSet<int> exclude)
        {
            EnemyController best = null;
            float bestSq = maxRange * maxRange;

            for (int i = 0; i < EnemyController.ActiveEnemies.Count; i++)
            {
                EnemyController e = EnemyController.ActiveEnemies[i];
                if (e == null || e.IsDead) continue;
                if (exclude != null && exclude.Contains(e.EnemyId)) continue;

                float sq = (e.transform.position - origin).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = e;
                }
            }

            return best;
        }

        private void SpawnArc(Vector3 start, Vector3 end)
        {
            GameObject go = new GameObject("LightningArc");
            go.transform.SetParent(_root, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = _boltMat;
            lr.useWorldSpace = true;
            lr.startWidth = 0.22f;
            lr.endWidth = 0.14f;
            lr.startColor = new Color(0.55f, 0.95f, 1f);
            lr.endColor = new Color(0.9f, 0.5f, 1f);

            const int segments = 6;
            lr.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float t = (float)i / (segments - 1);
                Vector3 pos = Vector3.Lerp(start, end, t);
                if (i > 0 && i < segments - 1)
                {
                    pos += new Vector3(
                        Random.Range(-0.55f, 0.55f),
                        Random.Range(-0.25f, 0.35f),
                        Random.Range(-0.55f, 0.55f));
                }
                lr.SetPosition(i, pos);
            }

            _arcs.Add(new ArcVisual
            {
                Line = lr,
                Life = 0f,
                MaxLife = 0.21f
            });
        }
    }
}
