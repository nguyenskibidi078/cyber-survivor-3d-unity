using System.Collections.Generic;
using UnityEngine;

namespace CyberSurvivor
{
    /// <summary>
    /// Procedurally constructs the 60m x 60m neon cyber arena, grid floor, energy perimeter walls,
    /// corner beacon towers, cover pillars, and balanced three-point sci-fi lighting.
    /// </summary>
    public sealed class ArenaBuilder : MonoBehaviour
    {
        public const float HalfSize = 30f;
        public const float PlayableHalfSize = 28.6f;

        public static readonly List<Bounds> ObstacleBounds = new List<Bounds>();

        private Transform _arenaRoot;

        public void BuildArena()
        {
            if (_arenaRoot != null)
            {
                return;
            }

            ObstacleBounds.Clear();

            _arenaRoot = new GameObject("CyberArena").transform;
            _arenaRoot.SetParent(transform, false);

            SetupLightingAndAtmosphere();
            BuildFloorAndGrid();
            BuildPerimeterWalls();
            BuildCornerTowers();
            BuildCoverPillars();
        }

        public static bool HitsObstacle(Vector3 position, float radius)
        {
            for (int i = 0; i < ObstacleBounds.Count; i++)
            {
                Bounds b = ObstacleBounds[i];
                b.Expand(radius * 2f);
                if (b.Contains(position))
                {
                    return true;
                }
            }
            return false;
        }

        public static Vector3 ClampInsideArena(Vector3 pos, float margin = 0f)
        {
            float limit = PlayableHalfSize - margin;
            pos.x = Mathf.Clamp(pos.x, -limit, limit);
            pos.z = Mathf.Clamp(pos.z, -limit, limit);
            return pos;
        }

        private void SetupLightingAndAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.035f, 0.047f, 0.09f);
            RenderSettings.fogDensity = 0.013f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.18f, 0.22f, 0.34f);

            GameObject keyObj = new GameObject("KeyLight");
            keyObj.transform.SetParent(_arenaRoot, false);
            keyObj.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            Light key = keyObj.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(0.86f, 0.93f, 1.0f);
            key.intensity = 1.25f;
            key.shadows = LightShadows.Soft;

            GameObject fillObj = new GameObject("FillLight");
            fillObj.transform.SetParent(_arenaRoot, false);
            fillObj.transform.rotation = Quaternion.Euler(35f, 145f, 0f);
            Light fill = fillObj.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.55f, 0.32f, 0.95f);
            fill.intensity = 0.45f;
            fill.shadows = LightShadows.None;
        }

        private void BuildFloorAndGrid()
        {
            Material floorMat = MaterialLibrary.GetLit(new Color(0.06f, 0.08f, 0.14f), 0.35f, 0.4f);
            MaterialLibrary.CreatePart(
                PrimitiveType.Cube,
                _arenaRoot,
                "FloorSlab",
                new Vector3(0f, -0.5f, 0f),
                new Vector3(HalfSize * 2f + 2f, 1f, HalfSize * 2f + 2f),
                floorMat,
                false);

            Material gridCyan = MaterialLibrary.GetEmissive(
                new Color(0.06f, 0.35f, 0.48f),
                new Color(0.05f, 0.42f, 0.58f));
            Material gridIndigo = MaterialLibrary.GetEmissive(
                new Color(0.14f, 0.14f, 0.34f),
                new Color(0.14f, 0.12f, 0.35f));

            float size = HalfSize * 2f;
            int index = 0;
            for (float pos = -HalfSize + 2f; pos <= HalfSize - 2f; pos += 4f)
            {
                bool major = (index % 2 == 0);
                Material mat = major ? gridCyan : gridIndigo;
                float thickness = major ? 0.08f : 0.05f;

                MaterialLibrary.CreatePart(
                    PrimitiveType.Cube,
                    _arenaRoot,
                    $"GridX_{index}",
                    new Vector3(pos, 0.01f, 0f),
                    new Vector3(thickness, 0.02f, size),
                    mat,
                    true);

                MaterialLibrary.CreatePart(
                    PrimitiveType.Cube,
                    _arenaRoot,
                    $"GridZ_{index}",
                    new Vector3(0f, 0.01f, pos),
                    new Vector3(size, 0.02f, thickness),
                    mat,
                    true);

                index++;
            }

            // Center reactor ring marker
            Material ringMat = MaterialLibrary.GetEmissive(
                new Color(0.08f, 0.72f, 0.95f),
                new Color(0.08f, 0.9f, 1.2f));
            MaterialLibrary.CreatePart(
                PrimitiveType.Cylinder,
                _arenaRoot,
                "CenterRingOuter",
                new Vector3(0f, 0.012f, 0f),
                new Vector3(6.8f, 0.012f, 6.8f),
                ringMat,
                true);
            MaterialLibrary.CreatePart(
                PrimitiveType.Cylinder,
                _arenaRoot,
                "CenterRingInner",
                new Vector3(0f, 0.022f, 0f),
                new Vector3(6.1f, 0.015f, 6.1f),
                floorMat,
                true);
        }

        private void BuildPerimeterWalls()
        {
            Material wallDark = MaterialLibrary.GetLit(new Color(0.09f, 0.11f, 0.19f), 0.55f, 0.65f);
            Material neonBorder = MaterialLibrary.GetEmissive(
                new Color(0.1f, 0.85f, 1f),
                new Color(0.1f, 1.3f, 1.7f));
            float len = HalfSize * 2f + 1.2f;

            Vector3[] positions =
            {
                new Vector3(0f, 0.9f, HalfSize + 0.5f),
                new Vector3(0f, 0.9f, -HalfSize - 0.5f),
                new Vector3(HalfSize + 0.5f, 0.9f, 0f),
                new Vector3(-HalfSize - 0.5f, 0.9f, 0f)
            };

            Vector3[] scales =
            {
                new Vector3(len, 1.8f, 1.0f),
                new Vector3(len, 1.8f, 1.0f),
                new Vector3(1.0f, 1.8f, len),
                new Vector3(1.0f, 1.8f, len)
            };

            Vector3[] stripScales =
            {
                new Vector3(len, 0.16f, 1.15f),
                new Vector3(len, 0.16f, 1.15f),
                new Vector3(1.15f, 0.16f, len),
                new Vector3(1.15f, 0.16f, len)
            };

            for (int i = 0; i < 4; i++)
            {
                MaterialLibrary.CreatePart(
                    PrimitiveType.Cube,
                    _arenaRoot,
                    $"Wall_{i}",
                    positions[i],
                    scales[i],
                    wallDark,
                    false);

                MaterialLibrary.CreatePart(
                    PrimitiveType.Cube,
                    _arenaRoot,
                    $"WallNeon_{i}",
                    positions[i] + new Vector3(0f, 0.72f, 0f),
                    stripScales[i],
                    neonBorder,
                    true);
            }
        }

        private void BuildCornerTowers()
        {
            Material bodyMat = MaterialLibrary.GetLit(new Color(0.12f, 0.15f, 0.25f), 0.6f, 0.7f);
            Material magentaGlow = MaterialLibrary.GetEmissive(
                new Color(0.95f, 0.25f, 0.85f),
                new Color(1.4f, 0.35f, 1.25f));
            Material cyanGlow = MaterialLibrary.GetEmissive(
                new Color(0.1f, 0.9f, 1f),
                new Color(0.15f, 1.4f, 1.6f));

            float c = HalfSize + 0.5f;
            Vector3[] corners =
            {
                new Vector3(c, 0f, c),
                new Vector3(-c, 0f, c),
                new Vector3(c, 0f, -c),
                new Vector3(-c, 0f, -c)
            };

            for (int i = 0; i < corners.Length; i++)
            {
                Transform tower = new GameObject($"CornerTower_{i}").transform;
                tower.SetParent(_arenaRoot, false);
                tower.localPosition = corners[i];

                Material glow = (i % 2 == 0) ? cyanGlow : magentaGlow;
                MaterialLibrary.CreatePart(PrimitiveType.Cube, tower, "Base", new Vector3(0f, 3.2f, 0f), new Vector3(2.8f, 6.4f, 2.8f), bodyMat, false);
                MaterialLibrary.CreatePart(PrimitiveType.Cube, tower, "Ring1", new Vector3(0f, 2.4f, 0f), new Vector3(3.1f, 0.35f, 3.1f), glow, true);
                MaterialLibrary.CreatePart(PrimitiveType.Sphere, tower, "Beacon", new Vector3(0f, 6.9f, 0f), new Vector3(1.8f, 1.8f, 1.8f), glow, true);

                GameObject lightObj = new GameObject("TowerLight");
                lightObj.transform.SetParent(tower, false);
                lightObj.transform.localPosition = new Vector3(0f, 7.2f, 0f);
                Light pt = lightObj.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.range = 24f;
                pt.intensity = 2.0f;
                pt.color = (i % 2 == 0) ? new Color(0.2f, 0.9f, 1f) : new Color(1f, 0.3f, 0.85f);
            }
        }

        private void BuildCoverPillars()
        {
            Material pillarMat = MaterialLibrary.GetLit(new Color(0.13f, 0.16f, 0.27f), 0.5f, 0.6f);
            Material trimMat = MaterialLibrary.GetEmissive(
                new Color(0.25f, 0.85f, 1f),
                new Color(0.2f, 1.0f, 1.3f));

            Vector2[] coords =
            {
                new Vector2(-11f, 11f),
                new Vector2(11f, 11f),
                new Vector2(-11f, -11f),
                new Vector2(11f, -11f),
                new Vector2(-20f, 0f),
                new Vector2(20f, 0f),
                new Vector2(0f, 20f),
                new Vector2(0f, -20f)
            };

            for (int i = 0; i < coords.Length; i++)
            {
                Vector3 pos = new Vector3(coords[i].x, 0f, coords[i].y);
                Transform pillar = new GameObject($"CoverPillar_{i}").transform;
                pillar.SetParent(_arenaRoot, false);
                pillar.localPosition = pos;

                Vector3 size = new Vector3(2.8f, 2.8f, 2.8f);
                MaterialLibrary.CreatePart(
                    PrimitiveType.Cube,
                    pillar,
                    "Body",
                    new Vector3(0f, 1.4f, 0f),
                    size,
                    pillarMat,
                    false);

                MaterialLibrary.CreatePart(
                    PrimitiveType.Cube,
                    pillar,
                    "NeonCap",
                    new Vector3(0f, 2.85f, 0f),
                    new Vector3(3.0f, 0.18f, 3.0f),
                    trimMat,
                    true);

                MaterialLibrary.CreatePart(
                    PrimitiveType.Cube,
                    pillar,
                    "NeonBase",
                    new Vector3(0f, 0.18f, 0f),
                    new Vector3(3.0f, 0.16f, 3.0f),
                    trimMat,
                    true);

                ObstacleBounds.Add(new Bounds(pos + new Vector3(0f, 1.4f, 0f), size));
            }
        }
    }
}
