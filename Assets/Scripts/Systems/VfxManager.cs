using System.Collections.Generic;
using UnityEngine;

namespace CyberSurvivor
{
    /// <summary>
    /// Lightweight WebGL-friendly 3D particle burst, shockwave ring, and floating damage dispatcher.
    /// </summary>
    public sealed class VfxManager : MonoBehaviour
    {
        public static VfxManager Instance { get; private set; }

        private sealed class BurstPiece
        {
            public Transform Transform;
            public Vector3 Velocity;
            public float Life;
            public float MaxLife;
            public float StartScale;
            public bool IsRing;
            public float EndScale;
        }

        private readonly List<BurstPiece> _pieces = new List<BurstPiece>();
        private Transform _vfxRoot;

        private void Awake()
        {
            Instance = this;
            _vfxRoot = new GameObject("VfxRoot").transform;
            _vfxRoot.SetParent(transform, false);
        }

        public void SpawnBurst(Vector3 position, Color color, int count = 8, float speed = 7f, float scale = 0.25f)
        {
            Material mat = MaterialLibrary.GetEmissive(color, color * 1.4f);
            for (int i = 0; i < count; i++)
            {
                if (_pieces.Count > 140)
                {
                    break;
                }

                GameObject go = MaterialLibrary.CreatePart(
                    PrimitiveType.Cube,
                    _vfxRoot,
                    "Spark",
                    position,
                    Vector3.one * scale,
                    mat,
                    true);

                float angle = Random.Range(0f, Mathf.PI * 2f);
                float horiz = Random.Range(0.4f, 1.0f) * speed;
                Vector3 vel = new Vector3(
                    Mathf.Cos(angle) * horiz,
                    Random.Range(2.2f, 6.2f),
                    Mathf.Sin(angle) * horiz);

                _pieces.Add(new BurstPiece
                {
                    Transform = go.transform,
                    Velocity = vel,
                    Life = 0f,
                    MaxLife = Random.Range(0.22f, 0.42f),
                    StartScale = scale,
                    IsRing = false
                });
            }
        }

        public void SpawnShockwave(Vector3 position, Color color, float endScale = 5f, float duration = 0.35f)
        {
            Material mat = MaterialLibrary.GetEmissive(color, color * 1.6f);
            GameObject go = MaterialLibrary.CreatePart(
                PrimitiveType.Cylinder,
                _vfxRoot,
                "Ring",
                new Vector3(position.x, 0.12f, position.z),
                new Vector3(0.4f, 0.04f, 0.4f),
                mat,
                true);

            _pieces.Add(new BurstPiece
            {
                Transform = go.transform,
                Velocity = Vector3.zero,
                Life = 0f,
                MaxLife = duration,
                StartScale = 0.4f,
                EndScale = endScale,
                IsRing = true
            });
        }

        public void SpawnAfterimage(Vector3 position, Color color)
        {
            Material mat = MaterialLibrary.GetEmissive(color, color * 1.2f);
            GameObject go = MaterialLibrary.CreatePart(
                PrimitiveType.Capsule,
                _vfxRoot,
                "Afterimage",
                position + new Vector3(0f, 0.9f, 0f),
                new Vector3(0.85f, 0.85f, 0.85f),
                mat,
                true);

            _pieces.Add(new BurstPiece
            {
                Transform = go.transform,
                Velocity = Vector3.zero,
                Life = 0f,
                MaxLife = 0.22f,
                StartScale = 0.85f,
                IsRing = false
            });
        }

        public void SpawnDamageNumber(Vector3 worldPos, int damage, bool isCrit)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowDamageNumber(worldPos + new Vector3(0f, 1.8f, 0f), damage, isCrit);
            }
        }

        public void ClearAll()
        {
            for (int i = _pieces.Count - 1; i >= 0; i--)
            {
                if (_pieces[i].Transform != null)
                {
                    Destroy(_pieces[i].Transform.gameObject);
                }
            }
            _pieces.Clear();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _pieces.Count - 1; i >= 0; i--)
            {
                BurstPiece p = _pieces[i];
                if (p.Transform == null)
                {
                    _pieces.RemoveAt(i);
                    continue;
                }

                p.Life += dt;
                float u = p.Life / p.MaxLife;
                if (u >= 1f)
                {
                    Destroy(p.Transform.gameObject);
                    _pieces.RemoveAt(i);
                    continue;
                }

                if (p.IsRing)
                {
                    float s = Mathf.Lerp(p.StartScale, p.EndScale, 1f - (1f - u) * (1f - u));
                    float h = Mathf.Lerp(0.06f, 0.01f, u);
                    p.Transform.localScale = new Vector3(s, h, s);
                }
                else
                {
                    p.Velocity += new Vector3(0f, -16f * dt, 0f);
                    p.Transform.position += p.Velocity * dt;
                    p.Transform.Rotate(360f * dt, 240f * dt, 0f);
                    float s = Mathf.Lerp(p.StartScale, 0.01f, u);
                    p.Transform.localScale = Vector3.one * s;
                }
            }
        }
    }
}
