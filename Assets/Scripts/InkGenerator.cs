using System.Collections.Generic;
using UnityEngine;

namespace GuixuMo
{
    public static class InkGen
    {
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> TexCache = new Dictionary<string, Texture2D>();

        /// <summary>Shader.Find 兜底：空场景构建时 Standard/Sprites/Default 可能被剔除，
        /// 找不到就逐级降级，绝不让 new Material(null) 抛异常导致白屏。</summary>
        public static Shader SafeShader(string name)
        {
            var sh = Shader.Find(name);
            if (sh != null) return sh;
            Debug.LogWarning("[GuixuMo] Shader.Find failed: " + name + ", falling back.");
            sh = Shader.Find("Sprites/Default");
            if (sh != null) return sh;
            sh = Shader.Find("Unlit/Color");
            if (sh != null) return sh;
            return Shader.Find("Hidden/InternalErrorShader");
        }

        public static Material SafeMaterial(string shaderName)
        {
            var sh = SafeShader(shaderName);
            // InternalErrorShader 也找不到时用默认材质拷贝，避免 Material(null) 异常
            if (sh == null)
            {
                var def = Resources.GetBuiltinResource<Material>("Default-Material.mat");
                if (def != null) return new Material(def);
                Debug.LogError("[GuixuMo] No usable shader/material found.");
                return def;
            }
            return new Material(sh);
        }

        public static Texture2D PaperTex(int size = 256)
        {
            if (TexCache.TryGetValue("paper", out var t)) return t;
            t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var cols = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.045f, y * 0.045f);
                    float n2 = Mathf.PerlinNoise(x * 0.18f + 31f, y * 0.18f + 17f);
                    float v = 0.86f + (n - 0.5f) * 0.06f + (n2 - 0.5f) * 0.025f;
                    cols[y * size + x] = new Color(v, v * 0.985f, v * 0.94f, 1f);
                }
            t.SetPixels(cols); t.Apply(true); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear;
            TexCache["paper"] = t; return t;
        }

        public static Texture2D GroundTex(int seed)
        {
            string key = "ground" + seed;
            if (TexCache.TryGetValue(key, out var t)) return t;
            t = new Texture2D(256, 256, TextureFormat.RGBA32, true);
            var cols = new Color[256 * 256];
            Color baseC = GD.RegionGroundColors[Mathf.Clamp(seed, 0, GD.RegionGroundColors.Length - 1)];
            Color ink = baseC * 0.62f; ink.a = 1f;
            Color pale = Color.Lerp(baseC, new Color(0.88f, 0.86f, 0.80f), 0.35f);
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float n1 = Mathf.PerlinNoise((x + seed * 91) * 0.035f, (y + seed * 57) * 0.035f);
                    float n2 = Mathf.PerlinNoise((x + 200) * 0.11f, (y + 300) * 0.11f);
                    Color c = Color.Lerp(pale, baseC, n1);
                    float wash = Mathf.SmoothStep(0.58f, 0.82f, Mathf.PerlinNoise((x + seed * 13) * 0.018f + 8f, (y + seed * 29) * 0.018f + 4f));
                    c = Color.Lerp(c, ink, wash * 0.45f);
                    float grain = (n2 - 0.5f) * 0.045f;
                    cols[y * 256 + x] = new Color(c.r + grain, c.g + grain, c.b + grain, 1f);
                }
            t.SetPixels(cols); t.Apply(true); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear;
            TexCache[key] = t; return t;
        }

        public static Material Mat(string key, Color color, float emission = 0f, bool transparent = false)
        {
            string k = key + "_" + color.r.ToString("0.00") + "_" + color.g.ToString("0.00") + "_" + color.b.ToString("0.00") + "_" + emission.ToString("0.00") + "_" + transparent;
            if (Cache.TryGetValue(k, out var m)) return m;
            m = SafeMaterial("Standard");
            m.color = color;
            m.SetFloat("_Glossiness", 0.12f);
            if (emission > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", color * emission); }
            if (transparent || color.a < 0.999f)
            {
                m.SetFloat("_Mode", 3f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_ALPHABLEND_ON"); m.renderQueue = 3000;
            }
            Cache[k] = m; return m;
        }

        public static Material TexturedMat(string key, Texture2D tex, Color tint, Vector2 tiling)
        {
            string k = key + tint.r.ToString("0.00") + tint.g.ToString("0.00") + tint.b.ToString("0.00");
            if (Cache.TryGetValue(k, out var m)) return m;
            m = SafeMaterial("Standard");
            m.mainTexture = tex; m.mainTextureScale = tiling; m.color = tint;
            m.SetFloat("_Glossiness", 0.05f);
            Cache[k] = m; return m;
        }

        public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat, string name = "prim")
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>(); if (r != null) r.sharedMaterial = mat;
            return g;
        }

        public static void StripColliders(GameObject root)
        {
            var cols = root.GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++) Object.Destroy(cols[i]);
        }
    }

    public static class WorldText
    {
        public static TextMesh Make(GameObject g, string text, Color color, float size, int fontSize = 46)
        {
            var tm = g.AddComponent<TextMesh>();
            tm.text = text; tm.color = color; tm.characterSize = size; tm.fontSize = fontSize;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            var font = Resources.Load<Font>("GuixuSans");
            if (font != null)
            {
                tm.font = font;
                var mr = g.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = font.material;
            }
            return tm;
        }
    }

    public class LookAtCam : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null) return;
            transform.rotation = cam.transform.rotation;
        }
    }

    public class FloatText : MonoBehaviour
    {
        public TextMesh text; public float life = 1.0f, vy = 1.4f;
        public static void Spawn(Vector3 pos, string msg, Color color, float size = 1.1f)
        {
            var g = new GameObject("FloatText");
            g.transform.position = pos;
            var tm = WorldText.Make(g, msg, color, 0.18f * size, 46);
            g.AddComponent<LookAtCam>();
            var f = g.AddComponent<FloatText>(); f.text = tm;
        }
        void Update()
        {
            life -= Time.deltaTime;
            transform.position += Vector3.up * vy * Time.deltaTime;
            vy = Mathf.Max(0.2f, vy - 2.2f * Time.deltaTime);
            if (life <= 0f) Destroy(gameObject);
        }
    }
}
