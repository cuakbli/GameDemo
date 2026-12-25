using System.Collections.Generic;
using UnityEngine;

namespace Emberline
{
    /// <summary>
    /// IMGUI 自绘 UI 工具箱：动态中文字体、9 宫格圆角面板、按钮、渐变、准星、枪械剪影与血色暗角。
    /// 所有 UI 贴图都在运行时生成，风格统一为“战术终端 + 荧光黄绿”。
    /// </summary>
    public static class UiKit
    {
        public static readonly Color TextColor = Hex("#EEF4EE");
        public static readonly Color Muted = Hex("#8FA39D");
        public static readonly Color Accent = Hex("#D7FF4F");
        public static readonly Color AccentDark = Hex("#A9D22F");
        public static readonly Color Danger = Hex("#FF5B49");
        public static readonly Color Amber = Hex("#FFB145");
        public static readonly Color Teal = Hex("#57E2DD");
        public static readonly Color PanelDark = new Color(0.035f, 0.058f, 0.06f, 0.9f);
        public static readonly Color PanelMid = new Color(0.06f, 0.1f, 0.105f, 0.82f);
        public static readonly Color Ink = Hex("#071011");
        public static readonly Color Line = Hex("#294143");

        public static Font Font { get; private set; }
        public static Texture2D ReticleTex { get; private set; }
        public static Texture2D HitMarkerTex { get; private set; }
        public static Texture2D VignetteTex { get; private set; }

        static bool ready;
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
        static readonly Dictionary<string, GUIStyle> textStyles = new Dictionary<string, GUIStyle>();

        public static void Reset()
        {
            if (Font != null) Object.DestroyImmediate(Font);
            foreach (var t in textures.Values) if (t != null) Object.DestroyImmediate(t);
            textures.Clear();
            styles.Clear();
            textStyles.Clear();
            if (ReticleTex != null) Object.DestroyImmediate(ReticleTex);
            if (HitMarkerTex != null) Object.DestroyImmediate(HitMarkerTex);
            if (VignetteTex != null) Object.DestroyImmediate(VignetteTex);
            ReticleTex = null; HitMarkerTex = null; VignetteTex = null;
            ready = false;
        }

        public static void Init()
        {
            if (ready) return;
            ready = true;
            try
            {
                Font = UnityEngine.Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Source Han Sans SC", "WenQuanYi Micro Hei", "SimHei", "Arial Unicode MS", "Arial" }, 28);
            }
            catch (System.Exception)
            {
                Font = null;
            }
            if (Font == null)
            {
                Font = Resources.GetBuiltinResource<UnityEngine.Font>("LegacyRuntime.ttf");
                if (Font == null) Font = Resources.GetBuiltinResource<UnityEngine.Font>("Arial.ttf");
            }
            if (ReticleTex == null) ReticleTex = MakeReticle();
            if (HitMarkerTex == null) HitMarkerTex = MakeHitMarker();
            if (VignetteTex == null) VignetteTex = MakeVignette();
        }

        public static void EnsureReady()
        {
            if (!ready) Init();
        }

        // ---------------------------------------------------------------------
        // 颜色 / 贴图工具
        // ---------------------------------------------------------------------
        public static Color Hex(string hex, float alpha = 1f)
        {
            Color c;
            if (ColorUtility.TryParseHtmlString(hex, out c))
            {
                c.a = alpha;
                return c;
            }
            return Color.white;
        }

        public static Color Alpha(Color c, float a)
        {
            return new Color(c.r, c.g, c.b, a);
        }

        public static Color Lighten(Color c, float amount)
        {
            return new Color(Mathf.Clamp01(c.r + amount), Mathf.Clamp01(c.g + amount), Mathf.Clamp01(c.b + amount), c.a);
        }

        public static Color Darken(Color c, float amount)
        {
            return new Color(Mathf.Clamp01(c.r - amount), Mathf.Clamp01(c.g - amount), Mathf.Clamp01(c.b - amount), c.a);
        }

        static string Key(Color c, int radius)
        {
            return radius + "_" + ColorUtility.ToHtmlStringRGBA(c);
        }

        static Texture2D GetRounded(Color fill, int radius, int size = 40)
        {
            string key = Key(fill, radius) + "_" + size;
            Texture2D t;
            if (textures.TryGetValue(key, out t) && t != null) return t;
            t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.name = "Rounded_" + radius;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.hideFlags = HideFlags.HideAndDontSave;
            float half = size * 0.5f;
            float r = Mathf.Min(radius, half - 0.5f);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - half;
                    float py = y + 0.5f - half;
                    float qx = Mathf.Abs(px) - (half - r);
                    float qy = Mathf.Abs(py) - (half - r);
                    float d = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                              + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                    float coverage = Mathf.Clamp01(0.5f - d);
                    pixels[y * size + x] = new Color(fill.r, fill.g, fill.b, fill.a * coverage);
                }
            }
            t.SetPixels(pixels);
            t.Apply(true, false);
            textures[key] = t;
            return t;
        }

        public static GUIStyle BoxStyle(Color color, int radius = 12)
        {
            EnsureReady();
            string key = "box_" + Key(color, radius);
            GUIStyle s;
            if (styles.TryGetValue(key, out s)) return s;
            int size = 40;
            int border = Mathf.Min(radius + 2, size / 2);
            s = new GUIStyle();
            s.normal.background = GetRounded(color, radius, size);
            s.border = new RectOffset(border, border, border, border);
            s.margin = new RectOffset(0, 0, 0, 0);
            s.padding = new RectOffset(0, 0, 0, 0);
            styles[key] = s;
            return s;
        }

        public static void Panel(Rect rect, Color color, int radius = 12)
        {
            GUI.Box(rect, GUIContent.none, BoxStyle(color, radius));
        }

        public static void PanelOutlined(Rect rect, Color fill, Color outline, int radius = 12, float thickness = 1.5f)
        {
            Panel(rect, outline, radius);
            Panel(new Rect(rect.x + thickness, rect.y + thickness, rect.width - thickness * 2f, rect.height - thickness * 2f),
                fill, Mathf.Max(2, radius - 1));
        }

        public static void Solid(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static void SolidRotated(Rect rect, Color color, float angle, Vector2 pivot)
        {
            Matrix4x4 oldMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, pivot);
            Solid(rect, color);
            GUI.matrix = oldMatrix;
        }

        public static void DrawTexture(Rect rect, Texture texture, Color tint)
        {
            Color old = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        public static void Gradient(Rect rect, Color left, Color right, bool horizontal = true)
        {
            string key = "grad_" + ColorUtility.ToHtmlStringRGBA(left) + "_" + ColorUtility.ToHtmlStringRGBA(right) + (horizontal ? "H" : "V");
            Texture2D t;
            if (!textures.TryGetValue(key, out t) || t == null)
            {
                int w = horizontal ? 128 : 2;
                int h = horizontal ? 2 : 128;
                t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                t.hideFlags = HideFlags.HideAndDontSave;
                Color[] pixels = new Color[w * h];
                if (horizontal)
                {
                    for (int x = 0; x < 128; x++)
                    {
                        Color c = Color.Lerp(left, right, x / 127f);
                        pixels[x] = c;
                        pixels[128 + x] = c;
                    }
                }
                else
                {
                    for (int y = 0; y < 128; y++)
                    {
                        Color c = Color.Lerp(right, left, y / 127f);
                        pixels[y * 2] = c;
                        pixels[y * 2 + 1] = c;
                    }
                }
                t.SetPixels(pixels);
                t.Apply(true, false);
                textures[key] = t;
            }
            Color old = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(rect, t, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        // ---------------------------------------------------------------------
        // 文本
        // ---------------------------------------------------------------------
        public static GUIStyle TextStyle(int size, Color color, TextAnchor anchor, bool bold)
        {
            EnsureReady();
            string key = size + "_" + anchor + "_" + (bold ? "b" : "n") + "_" + ColorUtility.ToHtmlStringRGBA(color);
            GUIStyle s;
            if (textStyles.TryGetValue(key, out s)) return s;
            s = new GUIStyle();
            s.font = Font;
            s.fontSize = size;
            s.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            s.alignment = anchor;
            s.normal.textColor = color;
            s.wordWrap = false;
            s.richText = false;
            s.clipping = TextClipping.Overflow;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.margin = new RectOffset(0, 0, 0, 0);
            s.contentOffset = Vector2.zero;
            textStyles[key] = s;
            return s;
        }

        public static void Label(Rect rect, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft,
            bool bold = false, bool shadow = true)
        {
            GUIStyle s = TextStyle(size, color, anchor, bold);
            if (shadow && color.a > 0.01f)
            {
                Color old = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.72f * color.a);
                GUI.Label(new Rect(rect.x + 1.5f, rect.y + 2f, rect.width, rect.height), text, s);
                GUI.color = old;
            }
            GUI.Label(rect, text, s);
        }

        /// <summary>带透明度的动态文本（用于飘字、淡入淡出）。style 里使用白色基础色，用 GUI.color 调色。</summary>
        public static void LabelTinted(Rect rect, string text, int size, Color color, TextAnchor anchor, bool bold, bool shadow = true)
        {
            GUIStyle s = TextStyle(size, Color.white, anchor, bold);
            Color old = GUI.color;
            if (shadow)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.68f * color.a);
                GUI.Label(new Rect(rect.x + 1.5f, rect.y + 2f, rect.width, rect.height), text, s);
            }
            GUI.color = color;
            GUI.Label(rect, text, s);
            GUI.color = old;
        }

        public static GUIStyle ButtonStyle(string key, Color normal, Color hover, Color active, Color textColor,
            int fontSize, int radius = 12, bool bold = true, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            EnsureReady();
            string styleKey = "btn_" + key;
            GUIStyle s;
            if (styles.TryGetValue(styleKey, out s)) return s;
            s = new GUIStyle();
            s.font = Font;
            s.fontSize = fontSize;
            s.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            s.alignment = alignment;
            s.wordWrap = false;
            s.richText = false;
            s.clipping = TextClipping.Clip;
            s.padding = new RectOffset(18, 18, 0, 2);
            s.margin = new RectOffset(0, 0, 0, 0);
            int border = Mathf.Min(radius + 2, 18);
            s.border = new RectOffset(border, border, border, border);
            s.normal.background = GetRounded(normal, radius, 40);
            s.hover.background = GetRounded(hover, radius, 40);
            s.active.background = GetRounded(active, radius, 40);
            s.focused.background = s.normal.background;
            s.normal.textColor = textColor;
            s.hover.textColor = textColor;
            s.active.textColor = textColor;
            s.focused.textColor = textColor;
            styles[styleKey] = s;
            return s;
        }

        // ---------------------------------------------------------------------
        // 准星 / 命中标记 / 暗角
        // ---------------------------------------------------------------------
        public static void DrawReticle(Vector2 center, float size, Color tint)
        {
            if (ReticleTex == null) return;
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f * tint.a);
            GUI.DrawTexture(new Rect(center.x - size * 0.5f + 1.5f, center.y - size * 0.5f + 2f, size, size), ReticleTex);
            GUI.color = tint;
            GUI.DrawTexture(new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size), ReticleTex);
            GUI.color = old;
        }

        public static void DrawHitMarker(Vector2 center, float size, Color tint)
        {
            if (HitMarkerTex == null) return;
            Color old = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size), HitMarkerTex);
            GUI.color = old;
        }

        public static void DrawVignette(Rect fullRect, float alpha, Color tint)
        {
            if (VignetteTex == null || alpha <= 0.001f) return;
            Color old = GUI.color;
            GUI.color = new Color(tint.r, tint.g, tint.b, alpha);
            GUI.DrawTexture(fullRect, VignetteTex, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        public static void GunIcon(Rect r, WeaponId id, Color color)
        {
            // 用纯色矩形拼出紧凑的枪械侧面剪影；所有部件都限制在 0.26h~0.82h 之间，避免压到卡片文字。
            float x = r.x, y = r.y, w = r.width, h = r.height;
            // 只使用图标区域上方约 2/3 的高度，和下方名称留出安全间距
            y = r.y + r.height * 0.03f;
            h = r.height * 0.62f;
            System.Func<float, float, float, float, Rect> part = (fx, fy, fw, fh) => new Rect(x + fx * w, y + fy * h, fw * w, fh * h);
            System.Func<float, float, Vector2> pivot = (fx, fy) => new Vector2(x + fx * w, y + fy * h);
            if (id == WeaponId.Pistol)
            {
                Solid(part(0.28f, 0.31f, 0.47f, 0.15f), color);                 // 套筒
                Solid(part(0.75f, 0.35f, 0.08f, 0.075f), color);                // 消音器
                Solid(part(0.33f, 0.45f, 0.29f, 0.085f), color);                // 枪身
                Solid(part(0.52f, 0.50f, 0.035f, 0.09f), color);                // 扳机护圈
                SolidRotated(part(0.385f, 0.51f, 0.115f, 0.25f), color, -12f, pivot(0.4425f, 0.52f)); // 握把
                Solid(part(0.295f, 0.255f, 0.03f, 0.06f), color);               // 照门
                Solid(part(0.70f, 0.255f, 0.03f, 0.06f), color);                // 准星
            }
            else if (id == WeaponId.Rifle)
            {
                Solid(part(0.05f, 0.41f, 0.19f, 0.12f), color);                 // 枪托
                Solid(part(0.225f, 0.39f, 0.30f, 0.15f), color);                // 机匣
                Solid(part(0.52f, 0.42f, 0.24f, 0.11f), color);                 // 护木
                Solid(part(0.76f, 0.465f, 0.18f, 0.045f), color);               // 枪管
                Solid(part(0.945f, 0.425f, 0.04f, 0.12f), color);               // 枪口制退器
                SolidRotated(part(0.385f, 0.53f, 0.08f, 0.22f), color, 18f, pivot(0.425f, 0.545f)); // 弹匣
                SolidRotated(part(0.295f, 0.54f, 0.065f, 0.18f), color, -16f, pivot(0.3275f, 0.555f)); // 握把
                Solid(part(0.365f, 0.31f, 0.10f, 0.085f), color);               // 瞄具
                Solid(part(0.415f, 0.27f, 0.025f, 0.13f), color);
                Solid(part(0.705f, 0.36f, 0.03f, 0.10f), color);                // 准星
            }
            else
            {
                Solid(part(0.05f, 0.39f, 0.20f, 0.13f), color);                 // 枪托
                Solid(part(0.24f, 0.37f, 0.22f, 0.17f), color);                 // 机匣
                Solid(part(0.46f, 0.425f, 0.50f, 0.05f), color);                // 枪管
                Solid(part(0.46f, 0.50f, 0.40f, 0.05f), color);                 // 管式弹仓
                Solid(part(0.50f, 0.50f, 0.17f, 0.12f), color);                 // 泵动护木
                SolidRotated(part(0.245f, 0.54f, 0.06f, 0.18f), color, -18f, pivot(0.275f, 0.555f)); // 握把
                Solid(part(0.895f, 0.365f, 0.03f, 0.06f), color);               // 准星珠
                Solid(part(0.32f, 0.335f, 0.055f, 0.05f), color);               // 顶部照门
            }
        }

        static Texture2D MakeReticle()
        {
            int n = 96;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.name = "Reticle";
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.hideFlags = HideFlags.HideAndDontSave;
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - n * 0.5f;
                    float dy = y + 0.5f - n * 0.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = 0f;
                    // 四段圆弧
                    float ring = Mathf.Clamp01(r - 23f) * Mathf.Clamp01(27f - r);
                    bool gap = Mathf.Abs(dx) < 4.5f || Mathf.Abs(dy) < 4.5f;
                    if (!gap) alpha = Mathf.Max(alpha, Mathf.Clamp01(ring));
                    // 四向刻度
                    float absDx = Mathf.Abs(dx);
                    float absDy = Mathf.Abs(dy);
                    float tickH = Mathf.Clamp01(1.5f - absDy) * Mathf.Clamp01(absDx - 30f) * Mathf.Clamp01(43f - absDx);
                    float tickV = Mathf.Clamp01(1.5f - absDx) * Mathf.Clamp01(absDy - 30f) * Mathf.Clamp01(43f - absDy);
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(tickH) * 0.95f);
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(tickV) * 0.95f);
                    // 中心点
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(3.2f - r));
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                }
            }
            t.SetPixels(px);
            t.Apply(true, false);
            return t;
        }

        static Texture2D MakeHitMarker()
        {
            int n = 64;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.name = "HitMarker";
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.hideFlags = HideFlags.HideAndDontSave;
            Color[] px = new Color[n * n];
            float inv = 1f / Mathf.Sqrt(2f);
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - 32f;
                    float dy = y + 0.5f - 32f;
                    float u = (dx + dy) * inv;
                    float v = (dx - dy) * inv;
                    float a1 = Mathf.Clamp01(2.2f - Mathf.Abs(u)) * Mathf.Clamp01(Mathf.Abs(v) - 8f) * Mathf.Clamp01(24f - Mathf.Abs(v));
                    float a2 = Mathf.Clamp01(2.2f - Mathf.Abs(v)) * Mathf.Clamp01(Mathf.Abs(u) - 8f) * Mathf.Clamp01(24f - Mathf.Abs(u));
                    float a = Mathf.Clamp01(Mathf.Max(a1, a2));
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            }
            t.SetPixels(px);
            t.Apply(true, false);
            return t;
        }

        static Texture2D MakeVignette()
        {
            int n = 128;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.name = "Vignette";
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.hideFlags = HideFlags.HideAndDontSave;
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f;
                    float dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx * 0.82f + dy * dy * 0.92f);
                    float a = Mathf.SmoothStep(0.25f, 0.95f, Mathf.Clamp01(d));
                    a = a * a;
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            }
            t.SetPixels(px);
            t.Apply(true, false);
            return t;
        }
    }
}
