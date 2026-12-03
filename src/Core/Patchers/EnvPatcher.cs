using System;
using System.Collections.Generic;
using GohFrameTune.Core;

namespace GohFrameTune.Core.Patchers
{
    /// <summary>
    /// 模块 1：环境雾、后期、天气、风、轮廓光与水面优化补丁。
    /// </summary>
    public static class EnvPatcher
    {
        /// <summary>十四个必须强制排除的非实战环境文件。</summary>
        public static readonly HashSet<string> ExcludedEnvFiles =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "set/environment/goh/black.set",
                "set/environment/aerialpicture.set",
                "set/environment/conquestaerials.set",
                "set/environment/images.set",
                "set/environment/images2.set",
                "set/environment/images3.set",
                "set/environment/library.set",
                "set/environment/map_cut.set",
                "set/environment/portraits.set",
                "set/environment/shadowtester.set",
                "set/environment/test_fog.set",
                "set/environment/tree_lod3_renderer.set",
                "set/environment/unit_icon_renderer_fin.set",
                "set/environment/unit_icon_renderer_rus.set"
            };

        /// <summary>西线 WIP 环境目录前缀。</summary>
        public const string WestWipPrefix = "set/environment/goh/west/wip/";

        private static readonly HashSet<string> RainValues =
            new HashSet<string>(StringComparer.Ordinal) { "rain", "rain_night" };

        private static readonly HashSet<string> SnowValues =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "snow", "snow_storm", "snow_flakes"
            };

        private static readonly HashSet<string> OceanFields =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "wave_amplitude", "foam_amount", "foam_crest_intensity",
                "foam_sss_intensity", "displacement_intensity", "foam_intensity"
            };

        private sealed class PostPath
        {
            public string Attribute;
            public string[] Keys;
        }

        private static readonly PostPath[] PostPaths = new PostPath[]
        {
            NewPost("disable_dof", new string[] { "dof", "enable" }),
            NewPost("disable_dof",
                new string[] { "dof", "Scenario Settings", "enable" }),
            NewPost("disable_light_scattering",
                new string[] { "light", "camera_lens_effetcs", "light_scattering", "enable" }),
            NewPost("disable_lens_dirt",
                new string[] { "light", "camera_lens_effetcs", "lens_dirt", "enable" }),
            NewPost("disable_screen_brightening",
                new string[] { "light", "camera_lens_effetcs", "screen_brightening", "enable" }),
            NewPost("disable_color_shading",
                new string[] { "light", "color_correction", "color_shading", "enable" }),
            NewPost("disable_glow", new string[] { "glow", "enable" })
        };

        /// <summary>构造一个后期开关路径描述。</summary>
        /// <param name="attribute">配置属性名。</param>
        /// <param name="keys">块路径。</param>
        /// <returns>路径描述。</returns>
        private static PostPath NewPost(string attribute, string[] keys)
        {
            PostPath post = new PostPath();
            post.Attribute = attribute;
            post.Keys = keys;
            return post;
        }

        /// <summary>判断某个环境 VFS 路径是否在模块 1 的处理范围内。</summary>
        /// <param name="vfsPath">包内 POSIX 路径。</param>
        /// <param name="cfg">环境配置。</param>
        /// <returns>应处理时返回 true。</returns>
        public static bool ShouldPatchEnvPath(string vfsPath, EnvConfig cfg)
        {
            if (string.IsNullOrEmpty(vfsPath) || cfg == null)
            {
                return false;
            }
            string normalized = vfsPath.Replace('\\', '/').TrimStart('/');
            if (!normalized.StartsWith("set/environment/", StringComparison.Ordinal)
                || !normalized.EndsWith(".set", StringComparison.Ordinal))
            {
                return false;
            }
            if (ExcludedEnvFiles.Contains(normalized))
            {
                return false;
            }
            if (!cfg.IncludeWestWip
                && normalized.StartsWith(WestWipPrefix, StringComparison.Ordinal))
            {
                return false;
            }
            return true;
        }

        /// <summary>沿可选块路径查找，任何一级缺失均返回 null。</summary>
        /// <param name="environment">environment 节点。</param>
        /// <param name="keys">块路径。</param>
        /// <returns>末端节点或 null。</returns>
        private static GemNode FindOptionalPath(GemNode environment, string[] keys)
        {
            GemNode current = environment;
            for (int index = 0; index < keys.Length; index++)
            {
                if (current == null)
                {
                    return null;
                }
                current = current.Child(keys[index]);
            }
            return current;
        }

        /// <summary>判断某个后期开关是否在配置中启用。</summary>
        /// <param name="cfg">环境配置。</param>
        /// <param name="attribute">配置属性名。</param>
        /// <returns>启用时返回 true。</returns>
        private static bool IsPostEnabled(EnvConfig cfg, string attribute)
        {
            switch (attribute)
            {
                case "disable_dof":
                    return cfg.DisableDof;
                case "disable_light_scattering":
                    return cfg.DisableLightScattering;
                case "disable_lens_dirt":
                    return cfg.DisableLensDirt;
                case "disable_screen_brightening":
                    return cfg.DisableScreenBrightening;
                case "disable_color_shading":
                    return cfg.DisableColorShading;
                case "disable_glow":
                    return cfg.DisableGlow;
                default:
                    return false;
            }
        }

        /// <summary>按模式删除雾开关或平移雾起止距离。</summary>
        /// <param name="environment">environment 节点。</param>
        /// <param name="cfg">环境配置。</param>
        /// <param name="patcher">当前补丁集合。</param>
        private static void PatchHaze(
            GemNode environment, EnvConfig cfg, SpanPatcher patcher)
        {
            GemNode haze = environment.Child("haze");
            if (haze == null || haze.Child("enable") == null
                || string.Equals(cfg.HazeMode, "vanilla", StringComparison.Ordinal))
            {
                return;
            }
            if (string.Equals(cfg.HazeMode, "disable", StringComparison.Ordinal))
            {
                PatchUtils.DeleteWholeLine(
                    patcher, PatchUtils.RequireChild(haze, "enable", "environment/haze"));
                return;
            }

            GemNode start = PatchUtils.RequireChild(haze, "start", "environment/haze");
            GemNode end = PatchUtils.RequireChild(haze, "end", "environment/haze");
            double startValue = PatchUtils.NodeNumber(start);
            double endValue = PatchUtils.NodeNumber(end);
            double span = endValue - startValue;
            double newStart = Math.Round(
                startValue + cfg.HazePushRatio * span, MidpointRounding.ToEven);
            double newEnd = newStart + span;
            if (newStart >= newEnd)
            {
                throw new InvalidOperationException(
                    "雾平移后区间非法：" + PatchUtils.FormatNumber(newStart)
                    + " >= " + PatchUtils.FormatNumber(newEnd));
            }
            PatchUtils.ReplaceScalar(patcher, start, PatchUtils.FormatNumber(newStart));
            PatchUtils.ReplaceScalar(patcher, end, PatchUtils.FormatNumber(newEnd));
        }

        /// <summary>整行删除已启用的后期开关。</summary>
        /// <param name="environment">environment 节点。</param>
        /// <param name="cfg">环境配置。</param>
        /// <param name="patcher">当前补丁集合。</param>
        private static void PatchPostEffects(
            GemNode environment, EnvConfig cfg, SpanPatcher patcher)
        {
            for (int index = 0; index < PostPaths.Length; index++)
            {
                PostPath post = PostPaths[index];
                if (!IsPostEnabled(cfg, post.Attribute))
                {
                    continue;
                }
                GemNode node = FindOptionalPath(environment, post.Keys);
                if (node != null)
                {
                    PatchUtils.DeleteWholeLine(patcher, node);
                }
            }
        }

        /// <summary>删除目标雨雪特效，同时保留声音与音量节点。</summary>
        /// <param name="environment">environment 节点。</param>
        /// <param name="cfg">环境配置。</param>
        /// <param name="patcher">当前补丁集合。</param>
        private static void PatchWeather(
            GemNode environment, EnvConfig cfg, SpanPatcher patcher)
        {
            GemNode weather = environment.Child("weather");
            if (weather == null)
            {
                return;
            }
            List<GemNode> effects = weather.ChildrenNamed("fx");
            for (int index = 0; index < effects.Count; index++)
            {
                GemNode fx = effects[index];
                if (fx.Args.Count == 0)
                {
                    continue;
                }
                string value = PatchUtils.TokenValue(fx.Args[0]);
                bool removeRain = cfg.DisableRainFx && RainValues.Contains(value);
                bool removeSnow = cfg.DisableSnowFx && SnowValues.Contains(value);
                if (removeRain || removeSnow)
                {
                    PatchUtils.DeleteWholeLine(patcher, fx);
                }
            }
        }

        /// <summary>按预设系数缩放三类 WaveWorks 水面参数。</summary>
        /// <param name="environment">environment 节点。</param>
        /// <param name="cfg">环境配置。</param>
        /// <param name="patcher">当前补丁集合。</param>
        private static void ScaleOcean(
            GemNode environment, EnvConfig cfg, SpanPatcher patcher)
        {
            double factor;
            if (string.Equals(cfg.OceanMode, "light", StringComparison.Ordinal))
            {
                factor = 0.5;
            }
            else if (string.Equals(cfg.OceanMode, "calm", StringComparison.Ordinal))
            {
                factor = 0.15;
            }
            else
            {
                return;
            }
            GemNode ocean = environment.Child("ocean_wave_works");
            if (ocean == null)
            {
                return;
            }
            string[] settings = new string[]
            {
                "sea_settings", "lake_settings", "river_settings"
            };
            for (int settingIndex = 0; settingIndex < settings.Length; settingIndex++)
            {
                GemNode setting = ocean.Child(settings[settingIndex]);
                if (setting == null)
                {
                    continue;
                }
                foreach (GemNode node in setting.Walk())
                {
                    if (!OceanFields.Contains(node.Key) || node.Args.Count != 1)
                    {
                        continue;
                    }
                    double value = PatchUtils.NodeNumber(node);
                    double scaled = Math.Round(
                        value * factor, 4, MidpointRounding.ToEven);
                    PatchUtils.ReplaceScalar(
                        patcher, node, PatchUtils.FormatNumber(scaled));
                }
            }
        }

        /// <summary>把环境风的主强度与细节强度置零。</summary>
        /// <param name="environment">environment 节点。</param>
        /// <param name="patcher">当前补丁集合。</param>
        private static void DisableWind(GemNode environment, SpanPatcher patcher)
        {
            GemNode wind = environment.Child("wind");
            if (wind == null)
            {
                return;
            }
            SetZeroIfPresent(wind, "main_strength", patcher);
            SetZeroIfPresent(wind, "detail_strength", patcher);
        }

        /// <summary>把轮廓光强度置零。</summary>
        /// <param name="environment">environment 节点。</param>
        /// <param name="patcher">当前补丁集合。</param>
        private static void DisableRimLight(GemNode environment, SpanPatcher patcher)
        {
            GemNode light = environment.Child("light");
            if (light == null)
            {
                return;
            }
            GemNode rim = light.Child("rim_light");
            if (rim == null)
            {
                return;
            }
            SetZeroIfPresent(rim, "strength", patcher);
        }

        /// <summary>把指定单参数子块置零；原本就是零时保持零 No-Op。</summary>
        /// <param name="parent">父节点。</param>
        /// <param name="key">子块键名。</param>
        /// <param name="patcher">当前补丁集合。</param>
        private static void SetZeroIfPresent(
            GemNode parent, string key, SpanPatcher patcher)
        {
            GemNode node = parent.Child(key);
            if (node == null)
            {
                return;
            }
            double value = PatchUtils.NodeNumber(node);
            if (value != 0.0)
            {
                PatchUtils.ReplaceScalar(patcher, node, "0");
            }
        }

        /// <summary>对单个环境文件应用模块 1 补丁。</summary>
        /// <param name="rawBytes">原始 GEM 字节。</param>
        /// <param name="cfg">环境配置。</param>
        /// <returns>补丁后的字节；未启用时原样返回。</returns>
        public static byte[] PatchEnvFile(byte[] rawBytes, EnvConfig cfg)
        {
            if (rawBytes == null)
            {
                throw new ArgumentNullException("rawBytes");
            }
            if (cfg == null)
            {
                throw new ArgumentNullException("cfg");
            }
            if (!cfg.Enabled)
            {
                return rawBytes;
            }
            string text = PatchUtils.DecodeGem(rawBytes);
            GemNode root = GemParser.Parse(text);
            GemNode environment = PatchUtils.RequireChild(
                root, "environment", "环境文件");
            SpanPatcher patcher = new SpanPatcher(text);
            PatchHaze(environment, cfg, patcher);
            PatchPostEffects(environment, cfg, patcher);
            PatchWeather(environment, cfg, patcher);
            ScaleOcean(environment, cfg, patcher);
            if (cfg.DisableWind)
            {
                DisableWind(environment, patcher);
            }
            if (cfg.DisableRimLight)
            {
                DisableRimLight(environment, patcher);
            }
            return PatchUtils.EncodeGem(patcher.Apply());
        }
    }
}
