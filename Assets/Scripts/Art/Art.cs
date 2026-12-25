using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Emberline
{
    /// <summary>
    /// 程序化美术工厂：所有贴图、材质和小道具都由代码生成，不依赖外部美术资源。
    /// 着色器放在 Resources/Shaders 下，保证打包后也能加载。
    /// </summary>
    public static class Art
    {
        public static Shader LitShader { get; private set; }
        public static Shader UnlitShader { get; private set; }
        public static Shader GlowShader { get; private set; }

        public static Texture2D White { get; private set; }
        public static Texture2D SoftCircle { get; private set; }
        public static Texture2D GlowCircle { get; private set; }
        public static Texture2D FlashStar { get; private set; }
        public static Texture2D AsphaltTex { get; private set; }
        public static Texture2D ConcreteTex { get; private set; }
        public static Texture2D BloodTexA { get; private set; }
        public static Texture2D BloodTexB { get; private set; }

        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static bool initialized;

        public static readonly Color Accent = new Color(0.84f, 1.0f, 0.31f, 1f);
        public static readonly Color Amber = new Color(1.0f, 0.62f, 0.16f, 1f);
        public static readonly Color Danger = new Color(1.0f, 0.25f, 0.19f, 1f);
        public static readonly Color Teal = new Color(0.25f, 0.88f, 0.86f, 1f);

        public static void Init()
        {
            if (initialized) return;
            initialized = true;

            LitShader = Resources.Load<Shader>("Shaders/EmberLit");
            UnlitShader = Resources.Load<Shader>("Shaders/EmberUnlit");
            GlowShader = Resources.Load<Shader>("Shaders/EmberGlow");

            if (LitShader == null) LitShader = Shader.Find("Standard");
            if (UnlitShader == null) UnlitShader = Shader.Find("Sprites/Default");
            if (GlowShader == null) GlowShader = UnlitShader;

            White = MakeSolidTexture(Color.white);
            SoftCircle = MakeRadialTexture(64, 1.0f, 1.7f, 1f);
            GlowCircle = MakeRadialTexture(64, 1.0f, 1.1f, 0.9f);
            FlashStar = MakeFlashStarTexture(128);
            AsphaltTex = MakeAsphaltTexture(256);
            ConcreteTex = MakeConcreteTexture(256);
            BloodTexA = MakeBloodTexture(256, 17);
            BloodTexB = MakeBloodTexture(256, 71);
        }

        /// <summary>关闭 Domain Reload 时，重新进入 Play 前清理静态缓存。</summary>
        public static void ResetStatics()
        {
            Cache.Clear();
            initialized = false;
            LitShader = null;
            UnlitShader = null;
            GlowShader = null;
            White = null;
            SoftCircle = null;
            GlowCircle = null;
            FlashStar = null;
            AsphaltTex = null;
            ConcreteTex = null;
            BloodTexA = null;
            BloodTexB = null;
        }

        // -------------------------------------------------------------------------
        // 材质
        // -------------------------------------------------------------------------

        public static Color Hdr(Color c, float intensity)
        {
            return new Color(c.r * intensity, c.g * intensity, c.b * intensity, 1f);
        }

        public static Material CreateLit(Color color, float metallic = 0f, float smoothness = 0.35f,
            Color? rim = null, Color? emission = null, float rimPower = 3f)
        {
            Material m = new Material(LitShader);
            m.SetColor("_Color", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Glossiness", smoothness);
            m.SetColor("_EmissionColor", emission ?? Color.black);
            m.SetColor("_RimColor", rim ?? Color.black);
            m.SetFloat("_RimPower", rimPower);
            m.SetColor("_Flash", new Color(1f, 1f, 1f, 0f));
            m.SetTexture("_MainTex", White);
            return m;
        }

        public static Material SharedLit(string key, Color color, float metallic = 0f, float smoothness = 0.35f,
            Color? rim = null, Color? emission = null, float rimPower = 3f)
        {
            if (Cache.TryGetValue(key, out Material cached)) return cached;
            Material m = CreateLit(color, metallic, smoothness, rim, emission, rimPower);
            m.name = key;
            Cache[key] = m;
            return m;
        }

        public static Material TexturedLit(Color tint, Texture texture, Vector2 tiling, float smoothness = 0.25f,
            float metallic = 0f, Color? rim = null)
        {
            Material m = CreateLit(tint, metallic, smoothness, rim, null, 2.5f);
            m.SetTexture("_MainTex", texture);
            m.SetTextureScale("_MainTex", tiling);
            return m;
        }

        public static Material CreateUnlit(Color color, Texture texture = null, float intensity = 1f, bool additive = false)
        {
            Material m = new Material(additive ? GlowShader : UnlitShader);
            m.SetColor("_Color", color);
            m.SetTexture("_MainTex", texture != null ? texture : White);
            m.SetFloat("_Intensity", intensity);
            return m;
        }

        public static Material SharedUnlit(string key, Color color, Texture texture = null, float intensity = 1f,
            bool additive = false)
        {
            if (Cache.TryGetValue(key, out Material cached)) return cached;
            Material m = CreateUnlit(color, texture, intensity, additive);
            m.name = key;
            Cache[key] = m;
            return m;
        }

        // -------------------------------------------------------------------------
        // 基础物体
        // -------------------------------------------------------------------------

        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Material material, Vector3? localEuler = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localEuler.HasValue
                ? Quaternion.Euler(localEuler.Value)
                : Quaternion.identity;
            go.transform.localScale = localScale;
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
            return go;
        }

        public static GameObject Empty(string name, Transform parent, Vector3 localPosition = default(Vector3))
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go;
        }

        public static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayer(t.gameObject, layer);
        }

        public static void NoShadows(GameObject go)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        public static GameObject CylinderX(string name, Transform parent, Vector3 localPosition, float radius,
            float length, Material material)
        {
            // Unity 默认圆柱沿 Y 轴，高 2。这里旋转 90° 让它沿 Z 轴。
            return Prim(PrimitiveType.Cylinder, name, parent, localPosition,
                new Vector3(radius * 2f, length * 0.5f, radius * 2f), material, new Vector3(90f, 0f, 0f));
        }

        // -------------------------------------------------------------------------
        // 程序化贴图
        // -------------------------------------------------------------------------

        static Texture2D MakeSolidTexture(Color color)
        {
            Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.name = "White";
            t.SetPixels(new[] { color, color, color, color });
            t.Apply();
            return t;
        }

        static Texture2D MakeRadialTexture(int size, float radiusScale, float power, float coreBoost)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.name = "Radial";
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / radiusScale;
                    float halo = Mathf.Pow(Mathf.Clamp01(1f - d), power);
                    float core = Mathf.Pow(Mathf.Clamp01(1f - d * 2.4f), 2f) * coreBoost;
                    float a = Mathf.Clamp01(halo * 0.85f + core * 0.35f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            t.SetPixels(pixels);
            t.Apply(true, false);
            return t;
        }

        /// <summary>枪口火焰用的星芒贴图：亮核心 + 四长四短尖刺，加法混合时比圆点更醒目。</summary>
        static Texture2D MakeFlashStarTexture(int size)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.name = "FlashStar";
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float core = Mathf.Pow(Mathf.Clamp01(1f - r * 1.55f), 2f);
                    float longRays = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 2f + 0.4f)), 26f)
                                   * Mathf.Pow(Mathf.Clamp01(1f - r * 0.95f), 1.1f);
                    float shortRays = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 4f - 0.6f)), 42f)
                                    * Mathf.Pow(Mathf.Clamp01(1f - r * 1.3f), 1.7f);
                    float halo = Mathf.Pow(Mathf.Clamp01(1f - r * 0.9f), 3f) * 0.35f;
                    float a = Mathf.Clamp01(core * 1.25f + longRays * 0.95f + shortRays * 0.55f + halo);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            t.SetPixels(pixels);
            t.Apply(true, false);
            return t;
        }

        static Texture2D MakeAsphaltTexture(int size)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.name = "Asphalt";
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 6;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    float v = (y + 0.5f) / size;
                    float n = TileFbm(u, v, 4, 8, 16, 32, 5);
                    float patches = TileNoise(u, v, 3, 41);
                    float darkBlotch = Mathf.SmoothStep(0.52f, 0.78f, patches);
                    float grain = Hash(x, y, 13) - 0.5f;
                    float speck = Hash(x, y, 91) > 0.987f ? 0.14f : 0f;
                    float baseValue = Mathf.Lerp(0.19f, 0.34f, n) - darkBlotch * 0.07f + grain * 0.035f + speck;
                    Color c = new Color(baseValue * 1.02f, baseValue * 1.04f, baseValue * 1.07f, 1f);
                    pixels[y * size + x] = c;
                }
            }
            t.SetPixels(pixels);
            t.Apply(true, false);
            return t;
        }

        static Texture2D MakeConcreteTexture(int size)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.name = "Concrete";
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    float v = (y + 0.5f) / size;
                    float n = TileFbm(u, v, 8, 16, 32, 64, 23);
                    float stains = TileNoise(u * 1.0f, v * 1.0f, 5, 77);
                    float streak = TileNoise(u, v, 40, 31) * 0.06f;
                    float grain = Hash(x, y, 7) - 0.5f;
                    float val = Mathf.Lerp(0.44f, 0.63f, n) - Mathf.SmoothStep(0.55f, 0.8f, stains) * 0.11f
                                - Mathf.SmoothStep(0.52f, 0.6f, streak) * 0.16f + grain * 0.035f;
                    pixels[y * size + x] = new Color(val * 0.96f, val * 0.99f, val * 1.02f, 1f);
                }
            }
            t.SetPixels(pixels);
            t.Apply(true, false);
            return t;
        }

        static Texture2D MakeBloodTexture(int size, int seed)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.name = "BloodSplat";
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            System.Random rng = new System.Random(seed);

            // 每个污渍 = 一个椭圆斑块，用 SDF 叠加出喷溅形状。
            int blobCount = 22;
            Vector2[] centers = new Vector2[blobCount];
            float[] rx = new float[blobCount];
            float[] ry = new float[blobCount];
            float[] angles = new float[blobCount];
            for (int i = 0; i < blobCount; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = i == 0 ? 0f : Mathf.Pow((float)rng.NextDouble(), 0.65f) * 0.37f;
                centers[i] = new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist);
                rx[i] = i == 0 ? 0.20f : Mathf.Lerp(0.025f, 0.13f, (float)rng.NextDouble());
                ry[i] = i == 0 ? 0.17f : rx[i] * Mathf.Lerp(0.55f, 1.4f, (float)rng.NextDouble());
                angles[i] = ang + (float)(rng.NextDouble() - 0.5) * 0.6f;
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / size - 0.5f, (y + 0.5f) / size - 0.5f);
                    float alpha = 0f;
                    for (int i = 0; i < blobCount; i++)
                    {
                        float ca = Mathf.Cos(angles[i]);
                        float sa = Mathf.Sin(angles[i]);
                        Vector2 d = p - centers[i];
                        float lx = (d.x * ca + d.y * sa) / rx[i];
                        float ly = (-d.x * sa + d.y * ca) / ry[i];
                        float dist = Mathf.Sqrt(lx * lx + ly * ly);
                        float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - dist) * 2.2f));
                        alpha = Mathf.Max(alpha, a);
                    }
                    // 边缘碎裂感
                    float edge = Hash(x, y, seed) * 0.18f;
                    alpha = Mathf.Clamp01(alpha - edge * (1f - alpha));
                    float shade = 0.34f + Hash(x, y, seed + 3) * 0.12f;
                    pixels[y * size + x] = new Color(shade, 0.025f, 0.025f, alpha * 0.92f);
                }
            }
            t.SetPixels(pixels);
            t.Apply(true, false);
            return t;
        }

        static int Wrap(int v, int period)
        {
            int m = v % period;
            return m < 0 ? m + period : m;
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) / 16777215f;
            }
        }

        static float Smooth(float t)
        {
            return t * t * (3f - 2f * t);
        }

        static float TileNoise(float u, float v, int period, int seed)
        {
            float x = u * period;
            float y = v * period;
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = Smooth(x - x0);
            float fy = Smooth(y - y0);
            int xa = Wrap(x0, period);
            int xb = Wrap(x0 + 1, period);
            int ya = Wrap(y0, period);
            int yb = Wrap(y0 + 1, period);
            float a = Hash(xa, ya, seed);
            float b = Hash(xb, ya, seed);
            float c = Hash(xa, yb, seed);
            float d = Hash(xb, yb, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float TileFbm(float u, float v, int p1, int p2, int p3, int p4, int seed)
        {
            return TileNoise(u, v, p1, seed) * 0.42f
                 + TileNoise(u, v, p2, seed + 1) * 0.28f
                 + TileNoise(u, v, p3, seed + 2) * 0.19f
                 + TileNoise(u, v, p4, seed + 3) * 0.11f;
        }
    }
}
