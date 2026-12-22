using System.Collections.Generic;
using UnityEngine;

namespace GuixuMo
{
    /// <summary>程序化水墨音效（无外部音频资源）：以短 PCM 合成遁光/法术/拾取/突破等提示音，低内存占用。</summary>
    public static class Sfx
    {
        static AudioSource _src;
        static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        static AudioSource Src
        {
            get
            {
                if (_src == null)
                {
                    var g = new GameObject("SfxPlayer");
                    Object.DontDestroyOnLoad(g);
                    _src = g.AddComponent<AudioSource>();
                    _src.playOnAwake = false; _src.loop = false; _src.spatialBlend = 0f; _src.volume = 0.55f;
                }
                return _src;
            }
        }

        static AudioClip Clip(string key, int sampleRate, float seconds, System.Func<float, float, float> wave, bool noise)
        {
            if (Clips.TryGetValue(key, out var c)) return c;
            int samples = Mathf.Max(1, (int)(sampleRate * seconds));
            var data = new float[samples];
            uint seed = (uint)(key.GetHashCode() ^ 0x9E3779B9);
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples; // 0..1 包络进度
                float ts = i / (float)sampleRate;
                if (noise) { seed = seed * 1664525u + 1013904223u; }
                float n = noise ? ((seed >> 9) & 0x7FFF) / 16384f - 1f : 0f;
                data[i] = wave(t, ts) + n * 0.25f * (1f - t);
            }
            c = AudioClip.Create(key, samples, 1, sampleRate, false);
            c.SetData(data, 0);
            Clips[key] = c;
            return c;
        }

        static float Env(float t) { return Mathf.Min(1f, t * 20f) * Mathf.Pow(1f - Mathf.Clamp01(t), 2.2f); }

        public static void Play(string id)
        {
            var g = Game.I; if (g == null || g.Data.muted) return;
            var clip = GetClip(id);
            if (clip == null) return;
            float v = Mathf.Clamp01(g.Data.volume);
            if (Src == null) return;
            Src.PlayOneShot(clip, v);
        }

        static AudioClip GetClip(string id)
        {
            switch (id)
            {
                case "blade": return Clip("blade",22050,.23f,(t,x)=>Mathf.Sin(x*(1050f-400f*t)*6.283f)*Env(t)*.19f,true);
                case "dash": return Clip("dash", 22050, 0.28f, (t, ts) => Mathf.Sin(ts * 880f * (1f - t * 0.6f) * 6.283f) * 0.35f * Env(t) + Mathf.Sin(ts * 180f * 6.283f) * 0.25f * Env(t), true);
                case "cast": return Clip("cast", 22050, 0.34f, (t, ts) => Mathf.Sin(ts * 520f * 6.283f) * 0.28f * Env(t) + Mathf.Sin(ts * 780f * 6.283f) * 0.18f * Env(t), true);
                case "pickup": return Clip("pickup", 22050, 0.18f, (t, ts) => Mathf.Sin(ts * (660f + 880f * (1f - t)) * 6.283f) * 0.30f * Env(t), false);
                case "breakthrough": return Clip("breakthrough", 22050, 1.1f, (t, ts) => (Mathf.Sin(ts * 196f * 6.283f) * 0.30f + Mathf.Sin(ts * 294f * 6.283f) * 0.22f + Mathf.Sin(ts * 440f * 6.283f) * 0.16f) * Env(t), false);
                case "hit": return Clip("hit", 22050, 0.10f, (t, ts) => Mathf.Sin(ts * 140f * 6.283f) * 0.30f * Env(t), true);
                case "ui": return Clip("ui", 22050, 0.07f, (t, ts) => Mathf.Sin(ts * 1000f * 6.283f) * 0.16f * Env(t), false);
                default: return null;
            }
        }
    }

    /// <summary>低消耗水墨特效：对象池 + 贴图/单色小网格，粒子数上限，避免移动端 GC 与过量粒子。</summary>
    public class InkFxPool : MonoBehaviour
    {
        public static InkFxPool I;
        readonly List<InkFxItem> _items = new List<InkFxItem>();
        Transform _quad;
        Material _mistMat;
        int _maxParticles = 90;
        int _active = 0;

        void Awake() { I = this; }

        public static void SetTier(int qualityTier)
        {
            if(I) I._maxParticles=qualityTier==0?45:(qualityTier==1?90:140);
        }
        public static void Init(int qualityTier)
        {
            if (I != null) return;
            var g = new GameObject("InkFxPool");
            DontDestroyOnLoad(g);
            I = g.AddComponent<InkFxPool>();
            SetTier(qualityTier);
            I.MakeAssets();
        }

        void MakeAssets()
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var col = q.GetComponent<Collider>(); if (col != null) Destroy(col);
            q.transform.SetParent(transform, false); q.SetActive(false);
            _quad = q.transform;
            var tex = SoftInk.Cloud;
            _mistMat = new Material(Shader.Find("Sprites/Default"));
            _mistMat.mainTexture = tex;
            q.GetComponent<Renderer>().sharedMaterial = _mistMat;
        }

        public static void Mist(Vector3 pos, Color color, int count = 8, float radius = 3f)
        {
            if (I == null) return;
            int n = Mathf.Min(count, I._maxParticles - I._active);
            for (int i = 0; i < n; i++)
            {
                var item = I.Get();
                item.gameObject.transform.position = pos + Random.insideUnitSphere * 0.5f;
                item.Reset(color, radius * Random.Range(0.6f, 1.2f), Random.Range(0.45f, 0.8f), Random.insideUnitSphere * 0.8f + Vector3.up * 0.35f);
            }
        }

        public static void Trail(Vector3 pos, Vector3 dir, Color color, float size = 0.6f, float life = 0.3f)
        {
            if (I == null || I._active >= I._maxParticles) return;
            var item = I.Get();
            item.gameObject.transform.position = pos;
            item.Reset(color, size, life, Vector3.zero);
        }

        InkFxItem Get()
        {
            for (int i = 0; i < _items.Count; i++) if (!_items[i].gameObject.activeSelf) { _active++; return _items[i]; }
            var g = new GameObject("InkFx");
            g.transform.SetParent(transform, false);
            var q = new GameObject("quad");
            q.transform.SetParent(g.transform, false);
            var mesh = q.AddComponent<MeshFilter>();
            mesh.sharedMesh = MakeQuadMesh();
            var mr = q.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mistMat;
            var item = g.AddComponent<InkFxItem>();
            item.renderer = mr; item.quad = q.transform; item.pool = this;
            _items.Add(item);
            _active++;
            return item;
        }

        public void Release() { _active = Mathf.Max(0, _active - 1); }

        static Mesh MakeQuadMesh()
        {
            // 程序化 Quad：4 顶点 2 三角，避免依赖内置资源路径
            var m = new Mesh();
            m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateBounds();
            return m;
        }
    }

    public class InkFxItem : MonoBehaviour
    {
        public MeshRenderer renderer; public Transform quad; public InkFxPool pool;
        Vector3 _vel; float _life, _age, _size; bool _billboard;
        public void Reset(Color color, float size, float life, Vector3 vel)
        {
            _size = size; _life = life; _age = 0f; _vel = vel; _billboard = vel.sqrMagnitude > 0.001f;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_Color", new Color(color.r, color.g, color.b, 0.55f));
            renderer.SetPropertyBlock(mpb);
            gameObject.SetActive(true);
            quad.localScale = Vector3.one * size;
        }
        void Update()
        {
            float dt = Time.deltaTime; _age += dt;
            transform.position += _vel * dt;
            if (_billboard && Camera.main != null) transform.rotation = Camera.main.transform.rotation;
            float k = 1f - _age / Mathf.Max(0.01f, _life);
            quad.localScale = Vector3.one * _size * (0.7f + 0.6f * Mathf.Clamp01(1.2f - k));
            if (_age >= _life) { gameObject.SetActive(false); if (pool != null) pool.Release(); }
        }
    }
}
