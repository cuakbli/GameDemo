using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Emberline.SceneModule
{
    public enum SceneLightColor
    {
        LampWarm, LampCool,
        WindowWarm, WindowCyan, WindowPink,
        NeonPink, NeonCyan, NeonAmber
    }

    /// <summary>
    /// 把 WorldBuilder 的发光材质与灯绑定到 SceneDesign 的色板；改参数时只就地更新材质/灯光，不重建地图。
    /// 旧硬编码颜色保存为各色板的默认基准，因此默认值下输出与原常量完全一致。
    /// </summary>
    public static class SceneLightingPalette
    {
        class LitBinding
        {
            public Material material;
            public SceneLightColor channel;
            public Color albedoReference;
            public Color emissionReference;
            public float emissionIntensity;
        }

        class UnlitBinding
        {
            public Material material;
            public SceneLightColor channel;
            public Color tintReference;
            public float alpha;
        }

        class LightBinding
        {
            public Light light;
            public FlickerLight flicker;
            public SceneLightColor channel;
            public Color colorReference;
            public float baseIntensity;
        }

        static readonly List<LitBinding> litBindings = new List<LitBinding>();
        static readonly List<UnlitBinding> unlitBindings = new List<UnlitBinding>();
        static readonly List<LightBinding> lightBindings = new List<LightBinding>();

        public static int LitCount { get { return litBindings.Count; } }
        public static int UnlitCount { get { return unlitBindings.Count; } }
        public static int LightCount { get { return lightBindings.Count; } }

        public static void BeginBuild()
        {
            litBindings.Clear();
            unlitBindings.Clear();
            lightBindings.Clear();
        }

        static Color ReferencePalette(SceneLightColor channel)
        {
            switch (channel)
            {
                case SceneLightColor.LampWarm: return SceneDesignTuning.DefaultLampWarmColor;
                case SceneLightColor.LampCool: return SceneDesignTuning.DefaultLampCoolColor;
                case SceneLightColor.WindowWarm: return SceneDesignTuning.DefaultWindowWarmColor;
                case SceneLightColor.WindowCyan: return SceneDesignTuning.DefaultWindowCyanColor;
                case SceneLightColor.WindowPink: return SceneDesignTuning.DefaultWindowPinkColor;
                case SceneLightColor.NeonPink: return SceneDesignTuning.DefaultNeonPinkColor;
                case SceneLightColor.NeonCyan: return SceneDesignTuning.DefaultNeonCyanColor;
                case SceneLightColor.NeonAmber: return SceneDesignTuning.DefaultNeonAmberColor;
                default: return Color.white;
            }
        }

        static Color Derive(Color reference, SceneLightColor channel, SceneDesign d)
        {
            Color basis = ReferencePalette(channel);
            Color palette = SceneDesignTuning.PaletteColor(d, channel);
            return new Color(
                reference.r * palette.r / Mathf.Max(0.0001f, basis.r),
                reference.g * palette.g / Mathf.Max(0.0001f, basis.g),
                reference.b * palette.b / Mathf.Max(0.0001f, basis.b),
                reference.a);
        }

        static Color ScaleRgb(Color c, float scale)
        {
            return new Color(c.r * scale, c.g * scale, c.b * scale, 1f);
        }

        public static Material Lit(string key, SceneLightColor channel, Color albedoReference, Color emissionReference,
            float emissionIntensity, float metallic, float smoothness)
        {
            Material material = Art.SharedLit(key, albedoReference, metallic, smoothness, null, ScaleRgb(emissionReference, emissionIntensity));
            LitBinding binding = new LitBinding
            {
                material = material,
                channel = channel,
                albedoReference = albedoReference,
                emissionReference = emissionReference,
                emissionIntensity = emissionIntensity
            };
            litBindings.Add(binding);
            ApplyLit(binding, SceneDesignTuning.Current);
            return material;
        }

        public static Material Unlit(string key, SceneLightColor channel, Color tintReference, float alpha, Texture texture)
        {
            Color initial = new Color(tintReference.r, tintReference.g, tintReference.b, alpha);
            Material material = Art.SharedUnlit(key, initial, texture, 1f, false);
            UnlitBinding binding = new UnlitBinding
            {
                material = material,
                channel = channel,
                tintReference = tintReference,
                alpha = alpha
            };
            unlitBindings.Add(binding);
            ApplyUnlit(binding, SceneDesignTuning.Current);
            return material;
        }

        public static Light PointLight(Light light, SceneLightColor channel)
        {
            if (light == null) return null;
            FlickerLight flicker = light.GetComponent<FlickerLight>();
            LightBinding binding = new LightBinding
            {
                light = light,
                flicker = flicker,
                channel = channel,
                colorReference = light.color,
                baseIntensity = flicker != null ? flicker.baseIntensity : light.intensity
            };
            lightBindings.Add(binding);
            ApplyLight(binding, SceneDesignTuning.Current);
            return light;
        }

        /// <summary>运行时 Instantiate 的物品副本保留原灯的通道/颜色基准；按相对子节点序号把克隆里的灯重新登记。</summary>
        public static int BindClonedLights(GameObject sourceRoot, GameObject cloneRoot)
        {
            if (sourceRoot == null || cloneRoot == null) return 0;
            int originalCount = lightBindings.Count;
            int added = 0;
            for (int i = 0; i < originalCount; i++)
            {
                LightBinding b = lightBindings[i];
                if (b == null || b.light == null) continue;
                if (!b.light.transform.IsChildOf(sourceRoot.transform)) continue;
                string path = ChildIndexPath(sourceRoot.transform, b.light.transform);
                Transform copied = FindByChildPath(cloneRoot.transform, path);
                if (copied == null) continue;
                Light copiedLight = copied.GetComponent<Light>();
                if (copiedLight == null) continue;
                PointLight(copiedLight, b.channel);
                added++;
            }
            return added;
        }

        /// <summary>删除运行时副本前移除它克隆出的灯绑定，避免已销毁 Light 在绑定表累积。</summary>
        public static int RemoveClonedLights(GameObject root)
        {
            if (root == null) return 0;
            return lightBindings.RemoveAll(b => b != null && b.light != null && b.light.transform.IsChildOf(root.transform));
        }

        static string ChildIndexPath(Transform root, Transform node)
        {
            List<int> indices = new List<int>();
            Transform t = node;
            while (t != null && t != root)
            {
                indices.Add(t.GetSiblingIndex());
                t = t.parent;
            }
            if (t != root) return null;
            StringBuilder builder = new StringBuilder();
            for (int i = indices.Count - 1; i >= 0; i--)
            {
                if (builder.Length > 0) builder.Append('/');
                builder.Append(indices[i]);
            }
            return builder.ToString();
        }

        static Transform FindByChildPath(Transform root, string path)
        {
            if (root == null) return null;
            if (string.IsNullOrEmpty(path)) return root;
            string[] parts = path.Split('/');
            Transform t = root;
            for (int i = 0; i < parts.Length; i++)
            {
                int index;
                if (!int.TryParse(parts[i], out index)) return null;
                if (t == null || index < 0 || index >= t.childCount) return null;
                t = t.GetChild(index);
            }
            return t;
        }

        public static void Apply(SceneDesign d)
        {
            if (d == null) return;
            for (int i = 0; i < litBindings.Count; i++) ApplyLit(litBindings[i], d);
            for (int i = 0; i < unlitBindings.Count; i++) ApplyUnlit(unlitBindings[i], d);
            for (int i = 0; i < lightBindings.Count; i++) ApplyLight(lightBindings[i], d);
        }

        static void ApplyLit(LitBinding b, SceneDesign d)
        {
            if (b == null || b.material == null) return;
            float brightness = SceneDesignTuning.PaletteBrightness(d, b.channel);
            Color color = Derive(b.albedoReference, b.channel, d);
            color = new Color(Mathf.Clamp01(color.r), Mathf.Clamp01(color.g), Mathf.Clamp01(color.b), 1f);
            Color emission = ScaleRgb(Derive(b.emissionReference, b.channel, d), b.emissionIntensity * brightness);
            b.material.SetColor("_Color", color);
            b.material.SetColor("_EmissionColor", emission);
        }

        static void ApplyUnlit(UnlitBinding b, SceneDesign d)
        {
            if (b == null || b.material == null) return;
            Color tint = Derive(b.tintReference, b.channel, d);
            float brightness = SceneDesignTuning.PaletteBrightness(d, b.channel);
            b.material.SetColor("_Color", new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(b.alpha * brightness)));
        }

        static void ApplyLight(LightBinding b, SceneDesign d)
        {
            if (b == null || b.light == null) return;
            float brightness = SceneDesignTuning.PaletteBrightness(d, b.channel);
            Color color = Derive(b.colorReference, b.channel, d);
            float intensity = b.baseIntensity * brightness;
            b.light.color = new Color(color.r, color.g, color.b, 1f);
            b.light.intensity = intensity;
            if (b.flicker != null) b.flicker.baseIntensity = intensity;
        }

        internal static bool TryGetLit(string key, out Color albedo, out Color emission)
        {
            for (int i = 0; i < litBindings.Count; i++)
            {
                Material material = litBindings[i].material;
                if (material == null || material.name != key) continue;
                albedo = material.GetColor("_Color");
                emission = material.GetColor("_EmissionColor");
                return true;
            }
            albedo = Color.clear;
            emission = Color.clear;
            return false;
        }

        internal static bool TryGetFirstLight(SceneLightColor channel, out Color color, out float intensity, out float flickerBase)
        {
            for (int i = 0; i < lightBindings.Count; i++)
            {
                LightBinding b = lightBindings[i];
                if (b.light == null || b.channel != channel) continue;
                color = b.light.color;
                intensity = b.light.intensity;
                flickerBase = b.flicker != null ? b.flicker.baseIntensity : intensity;
                return true;
            }
            color = Color.clear;
            intensity = 0f;
            flickerBase = 0f;
            return false;
        }
    }
}
