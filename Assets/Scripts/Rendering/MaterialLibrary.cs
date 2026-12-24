using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberSurvivor
{
    /// <summary>
    /// WebGL-safe procedural material cache backed by CyberSurvivor/CyberLit in Resources
    /// (plus bundled CyberFont.ttf for full Vietnamese Unicode glyph rendering).
    /// </summary>
    public static class MaterialLibrary
    {
        private static Material _baseMaterial;
        private static readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();
        private static Font _cachedFont;

        public static void EnsureInitialized()
        {
            if (_baseMaterial != null)
            {
                return;
            }

            Material resMat = Resources.Load<Material>("Materials/CyberBase");
            if (resMat != null)
            {
                _baseMaterial = new Material(resMat);
                return;
            }

            Shader cyberShader = Resources.Load<Shader>("Shaders/CyberLit");
            if (cyberShader == null)
            {
                cyberShader = Shader.Find("CyberSurvivor/CyberLit");
            }
            if (cyberShader != null)
            {
                _baseMaterial = new Material(cyberShader);
                return;
            }

            // Final fallback only if custom Resources shader is unavailable
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Collider col = temp.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
            }

            Renderer renderer = temp.GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null)
            {
                _baseMaterial = new Material(renderer.sharedMaterial);
            }

            UnityEngine.Object.Destroy(temp);
        }

        public static Material GetLit(Color albedo, float smoothness = 0.5f, float metallic = 0.1f)
        {
            EnsureInitialized();
            string key = $"L_{Quantize(albedo)}_{Mathf.RoundToInt(smoothness * 20f)}_{Mathf.RoundToInt(metallic * 20f)}";
            if (_cache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Material mat = _baseMaterial != null ? new Material(_baseMaterial) : null;
            if (mat == null) return null;

            mat.color = albedo;
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", albedo);
            }
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", new Color(0f, 0f, 0f, 0f));
            }
            if (mat.HasProperty("_Glossiness"))
            {
                mat.SetFloat("_Glossiness", smoothness);
            }
            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", smoothness);
            }
            if (mat.HasProperty("_Metallic"))
            {
                mat.SetFloat("_Metallic", metallic);
            }

            _cache[key] = mat;
            return mat;
        }

        public static Material GetEmissive(Color albedo, Color emission)
        {
            EnsureInitialized();
            string key = $"E_{Quantize(albedo)}_{Quantize(emission)}";
            if (_cache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Material mat = _baseMaterial != null ? new Material(_baseMaterial) : null;
            if (mat == null) return null;

            mat.color = albedo;
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", albedo);
            }
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            if (mat.HasProperty("_Glossiness"))
            {
                mat.SetFloat("_Glossiness", 0.72f);
            }
            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", 0.72f);
            }

            _cache[key] = mat;
            return mat;
        }

        public static Material CreateInstance(Color albedo, Color emission)
        {
            EnsureInitialized();
            Material mat = _baseMaterial != null ? new Material(_baseMaterial) : null;
            if (mat == null) return null;

            mat.color = albedo;
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", albedo);
            }
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            return mat;
        }

        public static GameObject CreatePart(
            PrimitiveType type,
            Transform parent,
            string name,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            bool removeCollider = true)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = localScale;

            if (removeCollider)
            {
                Collider col = part.GetComponent<Collider>();
                if (col != null)
                {
                    col.enabled = false;
                    UnityEngine.Object.Destroy(col);
                }
            }

            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null && mat != null)
            {
                renderer.sharedMaterial = mat;
            }

            return part;
        }

        public static Font GetBuiltinFont()
        {
            if (_cachedFont != null)
            {
                return _cachedFont;
            }

            _cachedFont = Resources.Load<Font>("Fonts/CyberFont");
            if (_cachedFont != null)
            {
                return _cachedFont;
            }

            try
            {
                _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch (Exception)
            {
                _cachedFont = null;
            }

            if (_cachedFont == null)
            {
                try
                {
                    _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                catch (Exception)
                {
                    _cachedFont = null;
                }
            }

            return _cachedFont;
        }

        private static string Quantize(Color c)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 512);
            int g = Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 512);
            int b = Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 512);
            int a = Mathf.Clamp(Mathf.RoundToInt(c.a * 255f), 0, 255);
            return $"{r}_{g}_{b}_{a}";
        }
    }
}
