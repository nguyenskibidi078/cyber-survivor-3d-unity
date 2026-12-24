using System.Collections.Generic;
using UnityEngine;

namespace CyberSurvivor
{
    /// <summary>
    /// Collectible glowing XP crystal dropped by defeated enemies with magnetic attraction to the player.
    /// </summary>
    public sealed class XpGem : MonoBehaviour
    {
        public static readonly List<XpGem> ActiveGems = new List<XpGem>();

        public int XpValue { get; private set; }
        private bool _magnetized;
        private float _magnetSpeed;
        private float _seed;
        private Transform _crystal;

        public static XpGem Spawn(Vector3 position, int xpValue, bool isLarge, Transform parent)
        {
            GameObject go = new GameObject("XpGem");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(position.x, 0f, position.z);

            XpGem gem = go.AddComponent<XpGem>();
            gem.XpValue = xpValue;
            gem._seed = Random.Range(0f, 50f);

            Color col = isLarge ? new Color(0.95f, 0.35f, 1f) : new Color(0.18f, 1f, 0.68f);
            Material mat = MaterialLibrary.GetEmissive(col, col * 1.6f);
            float scale = isLarge ? 0.55f : 0.38f;
            GameObject part = MaterialLibrary.CreatePart(
                PrimitiveType.Cube,
                go.transform,
                "Crystal",
                new Vector3(0f, 0.55f, 0f),
                Vector3.one * scale,
                mat,
                true);
            part.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            gem._crystal = part.transform;

            ActiveGems.Add(gem);
            return gem;
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            {
                return;
            }

            PlayerController player = PlayerController.Instance;
            if (player == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (_crystal != null)
            {
                _crystal.Rotate(0f, 160f * dt, 0f, Space.World);
                Vector3 lp = _crystal.localPosition;
                lp.y = 0.55f + Mathf.Sin(Time.time * 4.5f + _seed) * 0.14f;
                _crystal.localPosition = lp;
            }

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (!_magnetized && dist <= player.PickupRadius)
            {
                _magnetized = true;
                _magnetSpeed = 7.5f;
            }

            if (_magnetized)
            {
                _magnetSpeed += 28f * dt;
                transform.position += (dist > 0.001f ? toPlayer / dist : Vector3.zero) * _magnetSpeed * dt;
            }

            if (dist < 1.05f)
            {
                player.AddXp(XpValue);
                if (ProceduralAudio.Instance != null)
                {
                    ProceduralAudio.Instance.PlayXp();
                }
                ActiveGems.Remove(this);
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            ActiveGems.Remove(this);
        }

        public static void ClearAllGems()
        {
            for (int i = ActiveGems.Count - 1; i >= 0; i--)
            {
                if (ActiveGems[i] != null)
                {
                    Destroy(ActiveGems[i].gameObject);
                }
            }
            ActiveGems.Clear();
        }
    }
}
