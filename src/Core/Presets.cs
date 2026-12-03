using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace GohFrameTune.Core
{
    /// <summary>
    /// 内置预设、严格 JSON 导入导出、规范 JSON 与分享码编解码。
    /// </summary>
    public static class Presets
    {
        private const int MaxJsonBytes = 4 * 1024 * 1024;

        private static readonly string[] EmptyFields = new string[0];

        private static readonly string[] ConfigFields = new string[]
        {
            "schema_version", "meta", "env", "entity_manager",
            "vegetation", "grass", "lod", "fx_manager"
        };

        private static readonly string[] MetaFieldsV1 = new string[]
        {
            "mod_name", "display_name", "description",
            "min_game_version", "max_game_version", "output_dir"
        };

        private static readonly string[] MetaFieldsV2 = new string[]
        {
            "mod_name", "display_name", "description", "min_game_version",
            "max_game_version", "install_to_game_mods", "output_dir"
        };

        private static readonly string[] MetaOptionalV1 = new string[]
        {
            "install_to_game_mods"
        };

        private static readonly string[] EnvFieldsV1 = new string[]
        {
            "enabled", "haze_mode", "haze_push_ratio", "disable_dof",
            "disable_light_scattering", "disable_glow", "disable_lens_dirt",
            "disable_screen_brightening", "disable_color_shading", "disable_rain_fx",
            "disable_snow_fx", "include_west_wip", "ocean_mode"
        };

        private static readonly string[] EnvFieldsV2 = new string[]
        {
            "enabled", "haze_mode", "haze_push_ratio", "disable_dof",
            "disable_light_scattering", "disable_glow", "disable_lens_dirt",
            "disable_screen_brightening", "disable_color_shading", "disable_rain_fx",
            "disable_snow_fx", "disable_wind", "disable_rim_light",
            "include_west_wip", "ocean_mode"
        };

        private static readonly string[] EnvOptionalV1 = new string[]
        {
            "disable_wind", "disable_rim_light"
        };

        private static readonly string[] EntityFields = BuildEntityFields();
        private static readonly string[] VegetationFields = new string[]
        {
            "enabled", "tree_delete_prob", "bush_delete_prob", "mossy_rock2d_prob",
            "mossy_rock2e_prob", "rocks_small_prob", "rocks_small_spread_prob",
            "delay_mode"
        };
        private static readonly string[] GrassFields = new string[]
        {
            "enabled", "grass_distance", "density_scale"
        };
        private static readonly string[] LodFields = new string[]
        {
            "enabled", "decor_distance_scale", "strip_decor_bump_parallax",
            "strip_decor_cast_shadow"
        };
        private static readonly string[] FxFields = new string[]
        {
            "enabled", "track_count_limit", "track_time_limit"
        };

        /// <summary>
        /// 返回 light、medium 或 extreme 的独立配置副本。
        /// </summary>
        /// <param name="name">预设名称，大小写与首尾空白会被忽略。</param>
        /// <returns>已通过完整校验的新配置。</returns>
        public static FrameTuneConfig GetPreset(string name)
        {
            if (name == null)
            {
                throw new ArgumentException("未知预设，仅支持：light、medium、extreme", "name");
            }
            string key = name.Trim().ToLowerInvariant();
            FrameTuneConfig cfg;
            if (string.Equals(key, "light", StringComparison.Ordinal))
            {
                cfg = BuildLightPreset();
            }
            else if (string.Equals(key, "medium", StringComparison.Ordinal))
            {
                cfg = BuildMediumPreset();
            }
            else if (string.Equals(key, "extreme", StringComparison.Ordinal))
            {
                cfg = BuildExtremePreset();
            }
            else
            {
                throw new ArgumentException("未知预设，仅支持：light、medium、extreme", "name");
            }
            ConfigValidator.Validate(cfg);
            return cfg;
        }

        /// <summary>构造 light 预设，数值与 Python 黄金基线一致。</summary>
        /// <returns>新的 light 配置。</returns>
        private static FrameTuneConfig BuildLightPreset()
        {
            FrameTuneConfig cfg = new FrameTuneConfig();
            cfg.Env.HazeMode = "push";
            cfg.Env.HazePushRatio = 0.60;
            cfg.Env.DisableDof = true;
            cfg.Env.DisableLightScattering = true;
            cfg.Env.DisableSnowFx = true;

            cfg.EntityManager.DeadMp = 40;
            cfg.EntityManager.DeadSp = 120;
            cfg.EntityManager.BrokenMp = 20;
            cfg.EntityManager.BrokenSp = 40;
            cfg.EntityManager.PieceMp = 15;
            cfg.EntityManager.PieceSp = 25;
            cfg.EntityManager.PieceLargeMp = 20;
            cfg.EntityManager.PieceLargeSp = 30;
            cfg.EntityManager.PieceMediumMp = 25;
            cfg.EntityManager.PieceMediumSp = 40;
            cfg.EntityManager.PieceSmallMp = 25;
            cfg.EntityManager.PieceSmallSp = 40;
            cfg.EntityManager.StuffMp = 80;
            cfg.EntityManager.StuffSp = 150;
            cfg.EntityManager.EquipMp = 25;
            cfg.EntityManager.EquipSp = 40;
            cfg.EntityManager.ShellholeMp = 50;
            cfg.EntityManager.ShellholeSp = 100;
            cfg.EntityManager.ShellAuto = 20;
            cfg.EntityManager.Shell = 20;
            cfg.EntityManager.InstantRemoveSmallAndShells = true;

            cfg.Vegetation.Enabled = false;
            cfg.Grass.Enabled = true;
            cfg.Grass.GrassDistance = 2200;
            cfg.Grass.DensityScale = 0.6;
            cfg.Lod.Enabled = true;
            cfg.Lod.DecorDistanceScale = 0.8;
            cfg.Lod.StripDecorBumpParallax = false;
            cfg.Lod.StripDecorCastShadow = false;
            cfg.FxManager.Enabled = true;
            cfg.FxManager.TrackCountLimit = 500;
            cfg.FxManager.TrackTimeLimit = 20;
            return cfg;
        }

        /// <summary>构造 medium 预设，数值与 Python 黄金基线一致。</summary>
        /// <returns>新的 medium 配置。</returns>
        private static FrameTuneConfig BuildMediumPreset()
        {
            FrameTuneConfig cfg = new FrameTuneConfig();
            cfg.Env.HazeMode = "push";
            cfg.Env.HazePushRatio = 0.85;
            cfg.Env.DisableDof = true;
            cfg.Env.DisableLightScattering = true;
            cfg.Env.DisableLensDirt = true;
            cfg.Env.DisableRainFx = true;
            cfg.Env.DisableSnowFx = true;
            cfg.Env.IncludeWestWip = true;
            cfg.Env.OceanMode = "light";

            cfg.EntityManager.DeadMp = 30;
            cfg.EntityManager.DeadSp = 80;
            cfg.EntityManager.BrokenMp = 12;
            cfg.EntityManager.BrokenSp = 25;
            cfg.EntityManager.PieceMp = 8;
            cfg.EntityManager.PieceSp = 15;
            cfg.EntityManager.PieceLargeMp = 12;
            cfg.EntityManager.PieceLargeSp = 20;
            cfg.EntityManager.PieceMediumMp = 15;
            cfg.EntityManager.PieceMediumSp = 25;
            cfg.EntityManager.PieceSmallMp = 15;
            cfg.EntityManager.PieceSmallSp = 25;
            cfg.EntityManager.StuffMp = 60;
            cfg.EntityManager.StuffSp = 100;
            cfg.EntityManager.EquipMp = 20;
            cfg.EntityManager.EquipSp = 25;
            cfg.EntityManager.ShellholeMp = 35;
            cfg.EntityManager.ShellholeSp = 60;
            cfg.EntityManager.ShellAuto = 10;
            cfg.EntityManager.Shell = 10;
            cfg.EntityManager.InstantRemoveSmallAndShells = true;

            cfg.Vegetation.Enabled = true;
            cfg.Vegetation.TreeDeleteProb = 0.50;
            cfg.Vegetation.BushDeleteProb = 0.50;
            cfg.Vegetation.MossyRock2dProb = 0.70;
            cfg.Vegetation.MossyRock2eProb = 0.70;
            cfg.Vegetation.RocksSmallProb = 0.70;
            cfg.Vegetation.RocksSmallSpreadProb = 0.70;
            cfg.Vegetation.DelayMode = "staggered";

            cfg.Grass.Enabled = true;
            cfg.Grass.GrassDistance = 1200;
            cfg.Grass.DensityScale = 0.3;
            cfg.Lod.Enabled = true;
            cfg.Lod.DecorDistanceScale = 0.6;
            cfg.Lod.StripDecorBumpParallax = true;
            cfg.Lod.StripDecorCastShadow = false;
            cfg.FxManager.Enabled = true;
            cfg.FxManager.TrackCountLimit = 250;
            cfg.FxManager.TrackTimeLimit = 12;
            return cfg;
        }

        /// <summary>构造 extreme 预设，数值与 Python 基线一致并开启风与轮廓光关闭。</summary>
        /// <returns>新的 extreme 配置。</returns>
        private static FrameTuneConfig BuildExtremePreset()
        {
            FrameTuneConfig cfg = new FrameTuneConfig();
            cfg.Env.HazeMode = "push";
            cfg.Env.HazePushRatio = 0.95;
            cfg.Env.DisableDof = true;
            cfg.Env.DisableLightScattering = true;
            cfg.Env.DisableLensDirt = true;
            cfg.Env.DisableGlow = true;
            cfg.Env.DisableScreenBrightening = true;
            cfg.Env.DisableColorShading = true;
            cfg.Env.DisableRainFx = true;
            cfg.Env.DisableSnowFx = true;
            cfg.Env.DisableWind = true;
            cfg.Env.DisableRimLight = true;
            cfg.Env.IncludeWestWip = true;
            cfg.Env.OceanMode = "calm";

            cfg.EntityManager.DeadMp = 20;
            cfg.EntityManager.DeadSp = 50;
            cfg.EntityManager.BrokenMp = 6;
            cfg.EntityManager.BrokenSp = 15;
            cfg.EntityManager.PieceMp = 4;
            cfg.EntityManager.PieceSp = 10;
            cfg.EntityManager.PieceLargeMp = 6;
            cfg.EntityManager.PieceLargeSp = 15;
            cfg.EntityManager.PieceMediumMp = 8;
            cfg.EntityManager.PieceMediumSp = 20;
            cfg.EntityManager.PieceSmallMp = 8;
            cfg.EntityManager.PieceSmallSp = 20;
            cfg.EntityManager.StuffMp = 40;
            cfg.EntityManager.StuffSp = 50;
            cfg.EntityManager.EquipMp = 12;
            cfg.EntityManager.EquipSp = 15;
            cfg.EntityManager.ShellholeMp = 20;
            cfg.EntityManager.ShellholeSp = 40;
            cfg.EntityManager.ShellAuto = 5;
            cfg.EntityManager.Shell = 5;
            cfg.EntityManager.InstantRemoveSmallAndShells = true;

            cfg.Vegetation.Enabled = true;
            cfg.Vegetation.TreeDeleteProb = 0.99;
            cfg.Vegetation.BushDeleteProb = 0.99;
            cfg.Vegetation.MossyRock2dProb = 0.99;
            cfg.Vegetation.MossyRock2eProb = 0.99;
            cfg.Vegetation.RocksSmallProb = 0.99;
            cfg.Vegetation.RocksSmallSpreadProb = 0.99;
            cfg.Vegetation.DelayMode = "staggered";

            cfg.Grass.Enabled = true;
            cfg.Grass.GrassDistance = 200;
            cfg.Grass.DensityScale = 0.01;
            cfg.Lod.Enabled = true;
            cfg.Lod.DecorDistanceScale = 0.4;
            cfg.Lod.StripDecorBumpParallax = true;
            cfg.Lod.StripDecorCastShadow = true;
            cfg.FxManager.Enabled = true;
            cfg.FxManager.TrackCountLimit = 120;
            cfg.FxManager.TrackTimeLimit = 8;
            return cfg;
        }

        /// <summary>
        /// 从 JSON 文本严格导入配置；拒绝 BOM、未知字段、缺字段与类型冒充。
        /// </summary>
        /// <param name="text">完整 JSON 文本。</param>
        /// <returns>已通过校验的配置。</returns>
        public static FrameTuneConfig ImportConfigJson(string text)
        {
            if (text == null)
            {
                throw new ConfigValidationException("配置 JSON 不能为 null");
            }
            if (text.Length > 0 && text[0] == '\uFEFF')
            {
                throw new ConfigValidationException("配置 JSON 不得包含 UTF-8 BOM");
            }
            JsonValue value = StrictJsonParser.Parse(text);
            return ConfigFromJsonValue(value);
        }

        /// <summary>
        /// 从已解析的 JSON 值构造配置；schema=1 时自动补全新增字段默认值。
        /// </summary>
        /// <param name="value">JSON 根值。</param>
        /// <returns>已通过校验的配置。</returns>
        private static FrameTuneConfig ConfigFromJsonValue(JsonValue value)
        {
            JsonObject root = value as JsonObject;
            if (root == null)
            {
                throw new ConfigValidationException("config 必须是 JSON 对象");
            }
            CheckFields(root, "config", ConfigFields, EmptyFields);
            int schema = RequireInt(root, "schema_version", "config.schema_version");
            if (schema != 1 && schema != 2)
            {
                throw new ConfigValidationException(
                    "config.schema_version 仅支持 1 或 2，实际为 "
                    + schema.ToString(CultureInfo.InvariantCulture));
            }
            bool isV2 = schema == 2;

            JsonObject meta = RequireObject(root, "meta", "config.meta");
            CheckFields(meta, "config.meta",
                isV2 ? MetaFieldsV2 : MetaFieldsV1,
                isV2 ? EmptyFields : MetaOptionalV1);
            JsonObject env = RequireObject(root, "env", "config.env");
            CheckFields(env, "config.env",
                isV2 ? EnvFieldsV2 : EnvFieldsV1,
                isV2 ? EmptyFields : EnvOptionalV1);
            JsonObject entity = RequireObject(root, "entity_manager", "config.entity_manager");
            CheckFields(entity, "config.entity_manager", EntityFields, EmptyFields);
            JsonObject vegetation = RequireObject(root, "vegetation", "config.vegetation");
            CheckFields(vegetation, "config.vegetation", VegetationFields, EmptyFields);
            JsonObject grass = RequireObject(root, "grass", "config.grass");
            CheckFields(grass, "config.grass", GrassFields, EmptyFields);
            JsonObject lod = RequireObject(root, "lod", "config.lod");
            CheckFields(lod, "config.lod", LodFields, EmptyFields);
            JsonObject fx = RequireObject(root, "fx_manager", "config.fx_manager");
            CheckFields(fx, "config.fx_manager", FxFields, EmptyFields);

            FrameTuneConfig cfg = new FrameTuneConfig();
            cfg.SchemaVersion = schema;
            cfg.Meta = ReadMeta(meta, isV2);
            cfg.Env = ReadEnv(env, isV2);
            cfg.EntityManager = ReadEntityManager(entity);
            cfg.Vegetation = ReadVegetation(vegetation);
            cfg.Grass = ReadGrass(grass);
            cfg.Lod = ReadLod(lod);
            cfg.FxManager = ReadFxManager(fx);
            ConfigValidator.Validate(cfg);
            return cfg;
        }

        /// <summary>读取元信息对象，并在第一版 schema 下补全新字段。</summary>
        /// <param name="meta">元信息 JSON 对象。</param>
        /// <param name="isV2">是否为第二版 schema。</param>
        /// <returns>强类型元信息。</returns>
        private static ModMetaConfig ReadMeta(JsonObject meta, bool isV2)
        {
            ModMetaConfig result = new ModMetaConfig();
            result.ModName = RequireString(meta, "mod_name", "config.meta.mod_name");
            result.DisplayName = RequireString(meta, "display_name", "config.meta.display_name");
            result.Description = RequireString(meta, "description", "config.meta.description");
            result.MinGameVersion = RequireString(
                meta, "min_game_version", "config.meta.min_game_version");
            result.MaxGameVersion = RequireString(
                meta, "max_game_version", "config.meta.max_game_version");
            result.OutputDir = RequireString(meta, "output_dir", "config.meta.output_dir");
            if (isV2)
            {
                result.InstallToGameMods = RequireBool(
                    meta, "install_to_game_mods", "config.meta.install_to_game_mods");
            }
            else if (meta.ContainsKey("install_to_game_mods"))
            {
                result.InstallToGameMods = RequireBool(
                    meta, "install_to_game_mods", "config.meta.install_to_game_mods");
            }
            else
            {
                result.InstallToGameMods = true;
            }
            return result;
        }

        /// <summary>读取环境对象，并在第一版 schema 下补全新字段。</summary>
        /// <param name="env">环境 JSON 对象。</param>
        /// <param name="isV2">是否为第二版 schema。</param>
        /// <returns>强类型环境配置。</returns>
        private static EnvConfig ReadEnv(JsonObject env, bool isV2)
        {
            EnvConfig result = new EnvConfig();
            result.Enabled = RequireBool(env, "enabled", "config.env.enabled");
            result.HazeMode = RequireString(env, "haze_mode", "config.env.haze_mode");
            result.HazePushRatio = RequireNumber(
                env, "haze_push_ratio", "config.env.haze_push_ratio");
            result.DisableDof = RequireBool(env, "disable_dof", "config.env.disable_dof");
            result.DisableLightScattering = RequireBool(
                env, "disable_light_scattering", "config.env.disable_light_scattering");
            result.DisableGlow = RequireBool(env, "disable_glow", "config.env.disable_glow");
            result.DisableLensDirt = RequireBool(
                env, "disable_lens_dirt", "config.env.disable_lens_dirt");
            result.DisableScreenBrightening = RequireBool(
                env, "disable_screen_brightening", "config.env.disable_screen_brightening");
            result.DisableColorShading = RequireBool(
                env, "disable_color_shading", "config.env.disable_color_shading");
            result.DisableRainFx = RequireBool(
                env, "disable_rain_fx", "config.env.disable_rain_fx");
            result.DisableSnowFx = RequireBool(
                env, "disable_snow_fx", "config.env.disable_snow_fx");
            result.IncludeWestWip = RequireBool(
                env, "include_west_wip", "config.env.include_west_wip");
            result.OceanMode = RequireString(env, "ocean_mode", "config.env.ocean_mode");

            if (isV2)
            {
                result.DisableWind = RequireBool(
                    env, "disable_wind", "config.env.disable_wind");
                result.DisableRimLight = RequireBool(
                    env, "disable_rim_light", "config.env.disable_rim_light");
            }
            else
            {
                result.DisableWind = env.ContainsKey("disable_wind")
                    && RequireBool(env, "disable_wind", "config.env.disable_wind");
                result.DisableRimLight = env.ContainsKey("disable_rim_light")
                    && RequireBool(env, "disable_rim_light", "config.env.disable_rim_light");
            }
            return result;
        }

        /// <summary>读取实体管理器对象。</summary>
        /// <param name="entity">实体管理器 JSON 对象。</param>
        /// <returns>强类型实体管理器配置。</returns>
        private static EntityManagerConfig ReadEntityManager(JsonObject entity)
        {
            EntityManagerConfig result = new EntityManagerConfig();
            result.Enabled = RequireBool(entity, "enabled", "config.entity_manager.enabled");
            result.DeadMp = RequireInt(entity, "dead_mp", "config.entity_manager.dead_mp");
            result.DeadSp = RequireInt(entity, "dead_sp", "config.entity_manager.dead_sp");
            result.BrokenMp = RequireInt(entity, "broken_mp", "config.entity_manager.broken_mp");
            result.BrokenSp = RequireInt(entity, "broken_sp", "config.entity_manager.broken_sp");
            result.PieceMp = RequireInt(entity, "piece_mp", "config.entity_manager.piece_mp");
            result.PieceSp = RequireInt(entity, "piece_sp", "config.entity_manager.piece_sp");
            result.PieceLargeMp = RequireInt(
                entity, "piece_large_mp", "config.entity_manager.piece_large_mp");
            result.PieceLargeSp = RequireInt(
                entity, "piece_large_sp", "config.entity_manager.piece_large_sp");
            result.PieceMediumMp = RequireInt(
                entity, "piece_medium_mp", "config.entity_manager.piece_medium_mp");
            result.PieceMediumSp = RequireInt(
                entity, "piece_medium_sp", "config.entity_manager.piece_medium_sp");
            result.PieceSmallMp = RequireInt(
                entity, "piece_small_mp", "config.entity_manager.piece_small_mp");
            result.PieceSmallSp = RequireInt(
                entity, "piece_small_sp", "config.entity_manager.piece_small_sp");
            result.StuffMp = RequireInt(entity, "stuff_mp", "config.entity_manager.stuff_mp");
            result.StuffSp = RequireInt(entity, "stuff_sp", "config.entity_manager.stuff_sp");
            result.EquipMp = RequireInt(entity, "equip_mp", "config.entity_manager.equip_mp");
            result.EquipSp = RequireInt(entity, "equip_sp", "config.entity_manager.equip_sp");
            result.ShellholeMp = RequireInt(
                entity, "shellhole_mp", "config.entity_manager.shellhole_mp");
            result.ShellholeSp = RequireInt(
                entity, "shellhole_sp", "config.entity_manager.shellhole_sp");
            result.ShellAuto = RequireInt(
                entity, "shell_auto", "config.entity_manager.shell_auto");
            result.Shell = RequireInt(entity, "shell", "config.entity_manager.shell");
            result.InstantRemoveSmallAndShells = RequireBool(
                entity, "instant_remove_small_and_shells",
                "config.entity_manager.instant_remove_small_and_shells");
            result.Mine = RequireInt(entity, "mine", "config.entity_manager.mine");
            return result;
        }

        /// <summary>读取植被对象。</summary>
        /// <param name="vegetation">植被 JSON 对象。</param>
        /// <returns>强类型植被配置。</returns>
        private static VegetationConfig ReadVegetation(JsonObject vegetation)
        {
            VegetationConfig result = new VegetationConfig();
            result.Enabled = RequireBool(vegetation, "enabled", "config.vegetation.enabled");
            result.TreeDeleteProb = RequireNumber(
                vegetation, "tree_delete_prob", "config.vegetation.tree_delete_prob");
            result.BushDeleteProb = RequireNumber(
                vegetation, "bush_delete_prob", "config.vegetation.bush_delete_prob");
            result.MossyRock2dProb = RequireNumber(
                vegetation, "mossy_rock2d_prob", "config.vegetation.mossy_rock2d_prob");
            result.MossyRock2eProb = RequireNumber(
                vegetation, "mossy_rock2e_prob", "config.vegetation.mossy_rock2e_prob");
            result.RocksSmallProb = RequireNumber(
                vegetation, "rocks_small_prob", "config.vegetation.rocks_small_prob");
            result.RocksSmallSpreadProb = RequireNumber(
                vegetation, "rocks_small_spread_prob",
                "config.vegetation.rocks_small_spread_prob");
            result.DelayMode = RequireString(
                vegetation, "delay_mode", "config.vegetation.delay_mode");
            return result;
        }

        /// <summary>读取草地对象。</summary>
        /// <param name="grass">草地 JSON 对象。</param>
        /// <returns>强类型草地配置。</returns>
        private static GrassConfig ReadGrass(JsonObject grass)
        {
            GrassConfig result = new GrassConfig();
            result.Enabled = RequireBool(grass, "enabled", "config.grass.enabled");
            result.GrassDistance = RequireInt(
                grass, "grass_distance", "config.grass.grass_distance");
            result.DensityScale = RequireNumber(
                grass, "density_scale", "config.grass.density_scale");
            return result;
        }

        /// <summary>读取 LOD 对象。</summary>
        /// <param name="lod">LOD JSON 对象。</param>
        /// <returns>强类型 LOD 配置。</returns>
        private static LodConfig ReadLod(JsonObject lod)
        {
            LodConfig result = new LodConfig();
            result.Enabled = RequireBool(lod, "enabled", "config.lod.enabled");
            result.DecorDistanceScale = RequireNumber(
                lod, "decor_distance_scale", "config.lod.decor_distance_scale");
            result.StripDecorBumpParallax = RequireBool(
                lod, "strip_decor_bump_parallax", "config.lod.strip_decor_bump_parallax");
            result.StripDecorCastShadow = RequireBool(
                lod, "strip_decor_cast_shadow", "config.lod.strip_decor_cast_shadow");
            return result;
        }

        /// <summary>读取特效管理器对象。</summary>
        /// <param name="fx">特效管理器 JSON 对象。</param>
        /// <returns>强类型特效管理器配置。</returns>
        private static FxManagerConfig ReadFxManager(JsonObject fx)
        {
            FxManagerConfig result = new FxManagerConfig();
            result.Enabled = RequireBool(fx, "enabled", "config.fx_manager.enabled");
            result.TrackCountLimit = RequireInt(
                fx, "track_count_limit", "config.fx_manager.track_count_limit");
            result.TrackTimeLimit = RequireInt(
                fx, "track_time_limit", "config.fx_manager.track_time_limit");
            return result;
        }

        /// <summary>构造当前 schema 对应的规范 JSON 文本（键升序、紧凑无空格）。</summary>
        /// <param name="cfg">已校验配置。</param>
        /// <returns>UTF-8 可直接编码的 JSON 文本。</returns>
        public static string CanonicalJsonText(FrameTuneConfig cfg)
        {
            ConfigValidator.Validate(cfg);
            JsonObject root = BuildConfigObject(cfg, cfg.SchemaVersion);
            StringBuilder builder = new StringBuilder(4096);
            WriteCanonical(builder, root);
            return builder.ToString();
        }

        /// <summary>构造当前 schema 对应的规范 JSON UTF-8 字节。</summary>
        /// <param name="cfg">已校验配置。</param>
        /// <returns>规范 JSON 字节，不含 BOM。</returns>
        public static byte[] CanonicalJson(FrameTuneConfig cfg)
        {
            return Encoding.UTF8.GetBytes(CanonicalJsonText(cfg));
        }

        /// <summary>导出带两空格缩进、键升序且以换行结尾的完整配置 JSON。</summary>
        /// <param name="cfg">已校验配置。</param>
        /// <returns>便于人工阅读的 JSON 文本。</returns>
        public static string ExportConfigJson(FrameTuneConfig cfg)
        {
            ConfigValidator.Validate(cfg);
            JsonObject root = BuildConfigObject(cfg, cfg.SchemaVersion);
            StringBuilder builder = new StringBuilder(4096);
            WritePretty(builder, root, 0);
            builder.Append('\n');
            return builder.ToString();
        }

        /// <summary>
        /// 把配置编码为 GOHFT2 分享码；固定导出 schema_version=2 的规范 JSON。
        /// </summary>
        /// <param name="cfg">已校验配置。</param>
        /// <returns>GOHFT2:&lt;base64url&gt;.&lt;8 位小写 SHA-256&gt;。</returns>
        public static string EncodeShareCode(FrameTuneConfig cfg)
        {
            ConfigValidator.Validate(cfg);
            byte[] payload = CanonicalJsonForSchema(cfg, 2);
            return BuildShareCode(payload, Product.ShareCodePrefixV2);
        }

        /// <summary>
        /// 以第一版 schema 编码分享码，仅供跨引擎互通测试与旧版导出使用。
        /// </summary>
        /// <param name="cfg">已校验配置。</param>
        /// <returns>GOHFT1:&lt;base64url&gt;.&lt;8 位小写 SHA-256&gt;。</returns>
        public static string EncodeShareCodeV1(FrameTuneConfig cfg)
        {
            ConfigValidator.Validate(cfg);
            if (!cfg.Meta.InstallToGameMods || cfg.Env.DisableWind
                || cfg.Env.DisableRimLight)
            {
                throw new InvalidOperationException(
                    "第一版分享码无法表达 install_to_game_mods/disable_wind/disable_rim_light 的非默认值");
            }
            byte[] payload = CanonicalJsonForSchema(cfg, 1);
            return BuildShareCode(payload, Product.ShareCodePrefixV1);
        }

        /// <summary>
        /// 校验并还原 GOHFT2 或 GOHFT1 分享码，失败时抛出明确中文异常。
        /// </summary>
        /// <param name="code">完整分享码。</param>
        /// <returns>还原后的配置；GOHFT1 返回 schema_version=1。</returns>
        public static FrameTuneConfig DecodeShareCode(string code)
        {
            if (code == null)
            {
                throw new ArgumentException("分享码必须是字符串", "code");
            }
            if (code.Length == 0)
            {
                throw new ArgumentException("分享码不能为空", "code");
            }
            int expectedSchema;
            int bodyStart;
            if (code.StartsWith(Product.ShareCodePrefixV2, StringComparison.Ordinal))
            {
                expectedSchema = 2;
                bodyStart = Product.ShareCodePrefixV2.Length;
            }
            else if (code.StartsWith(Product.ShareCodePrefixV1, StringComparison.Ordinal))
            {
                expectedSchema = 1;
                bodyStart = Product.ShareCodePrefixV1.Length;
            }
            else
            {
                throw new FormatException(
                    "分享码版本或前缀错误，应以 GOHFT2: 或 GOHFT1: 开头");
            }

            string body = code.Substring(bodyStart);
            int firstDot = body.IndexOf('.');
            int lastDot = body.LastIndexOf('.');
            if (firstDot < 0 || firstDot != lastDot)
            {
                throw new FormatException("分享码格式错误：缺少或重复校验分隔符");
            }
            string encoded = body.Substring(0, firstDot);
            string digest = body.Substring(firstDot + 1);
            if (encoded.Length == 0)
            {
                throw new FormatException("分享码格式错误：数据段为空");
            }
            if (!IsLowerHex8(digest))
            {
                throw new FormatException("分享码校验段必须是 8 位小写 SHA-256 十六进制");
            }

            byte[] compressed = Base64UrlDecode(encoded);
            byte[] payload = ZlibDecompress(compressed);
            string actualDigest = Sha256Hex(payload);
            if (!string.Equals(actualDigest.Substring(0, 8), digest, StringComparison.Ordinal))
            {
                throw new FormatException("分享码 SHA-256 校验失败，内容可能已损坏");
            }

            string text;
            try
            {
                UTF8Encoding encoding = new UTF8Encoding(false, true);
                text = encoding.GetString(payload);
            }
            catch (DecoderFallbackException ex)
            {
                throw new FormatException("分享码载荷不是有效 UTF-8", ex);
            }
            if (text.Length > 0 && text[0] == '\uFEFF')
            {
                throw new FormatException("分享码载荷不得包含 UTF-8 BOM");
            }

            FrameTuneConfig cfg;
            try
            {
                cfg = ConfigFromJsonValue(StrictJsonParser.Parse(text));
            }
            catch (ConfigValidationException ex)
            {
                throw new FormatException("分享码配置无效：" + ex.Message, ex);
            }
            if (cfg.SchemaVersion != expectedSchema)
            {
                throw new FormatException("分享码版本与载荷 schema_version 不一致");
            }
            byte[] verified = CanonicalJsonForSchema(cfg, cfg.SchemaVersion);
            if (!ByteArraysEqual(verified, payload))
            {
                throw new FormatException("分享码载荷不是规范 JSON");
            }
            return cfg;
        }

        /// <summary>构造指定 schema 的规范 JSON 字节，不读取 cfg.SchemaVersion。</summary>
        /// <param name="cfg">已校验配置。</param>
        /// <param name="schema">目标 schema，仅支持 1 或 2。</param>
        /// <returns>规范 JSON 字节。</returns>
        private static byte[] CanonicalJsonForSchema(FrameTuneConfig cfg, int schema)
        {
            JsonObject root = BuildConfigObject(cfg, schema);
            StringBuilder builder = new StringBuilder(4096);
            WriteCanonical(builder, root);
            return Encoding.UTF8.GetBytes(builder.ToString());
        }

        /// <summary>把配置转换为可排序序列化的 JSON 对象。</summary>
        /// <param name="cfg">已校验配置。</param>
        /// <param name="schema">目标 schema。</param>
        /// <returns>配置 JSON 对象。</returns>
        private static JsonObject BuildConfigObject(FrameTuneConfig cfg, int schema)
        {
            JsonObject root = new JsonObject();
            root.Add("schema_version", new JsonInteger(schema));
            root.Add("meta", BuildMetaObject(cfg.Meta, schema));
            root.Add("env", BuildEnvObject(cfg.Env, schema));
            root.Add("entity_manager", BuildEntityObject(cfg.EntityManager));
            root.Add("vegetation", BuildVegetationObject(cfg.Vegetation));
            root.Add("grass", BuildGrassObject(cfg.Grass));
            root.Add("lod", BuildLodObject(cfg.Lod));
            root.Add("fx_manager", BuildFxObject(cfg.FxManager));
            return root;
        }

        /// <summary>构造元信息 JSON 对象。</summary>
        /// <param name="meta">元信息。</param>
        /// <param name="schema">目标 schema。</param>
        /// <returns>JSON 对象。</returns>
        private static JsonObject BuildMetaObject(ModMetaConfig meta, int schema)
        {
            JsonObject obj = new JsonObject();
            obj.Add("mod_name", new JsonString(meta.ModName));
            obj.Add("display_name", new JsonString(meta.DisplayName));
            obj.Add("description", new JsonString(meta.Description));
            obj.Add("min_game_version", new JsonString(meta.MinGameVersion));
            obj.Add("max_game_version", new JsonString(meta.MaxGameVersion));
            if (schema >= 2)
            {
                obj.Add("install_to_game_mods", new JsonBoolean(meta.InstallToGameMods));
            }
            obj.Add("output_dir", new JsonString(meta.OutputDir));
            return obj;
        }

        /// <summary>构造环境 JSON 对象。</summary>
        /// <param name="env">环境配置。</param>
        /// <param name="schema">目标 schema。</param>
        /// <returns>JSON 对象。</returns>
        private static JsonObject BuildEnvObject(EnvConfig env, int schema)
        {
            JsonObject obj = new JsonObject();
            obj.Add("enabled", new JsonBoolean(env.Enabled));
            obj.Add("haze_mode", new JsonString(env.HazeMode));
            obj.Add("haze_push_ratio", new JsonFloat(env.HazePushRatio));
            obj.Add("disable_dof", new JsonBoolean(env.DisableDof));
            obj.Add("disable_light_scattering", new JsonBoolean(env.DisableLightScattering));
            obj.Add("disable_glow", new JsonBoolean(env.DisableGlow));
            obj.Add("disable_lens_dirt", new JsonBoolean(env.DisableLensDirt));
            obj.Add("disable_screen_brightening",
                new JsonBoolean(env.DisableScreenBrightening));
            obj.Add("disable_color_shading", new JsonBoolean(env.DisableColorShading));
            obj.Add("disable_rain_fx", new JsonBoolean(env.DisableRainFx));
            obj.Add("disable_snow_fx", new JsonBoolean(env.DisableSnowFx));
            if (schema >= 2)
            {
                obj.Add("disable_wind", new JsonBoolean(env.DisableWind));
                obj.Add("disable_rim_light", new JsonBoolean(env.DisableRimLight));
            }
            obj.Add("include_west_wip", new JsonBoolean(env.IncludeWestWip));
            obj.Add("ocean_mode", new JsonString(env.OceanMode));
            return obj;
        }

        /// <summary>构造实体管理器 JSON 对象。</summary>
        /// <param name="entity">实体管理器配置。</param>
        /// <returns>JSON 对象。</returns>
        private static JsonObject BuildEntityObject(EntityManagerConfig entity)
        {
            JsonObject obj = new JsonObject();
            obj.Add("enabled", new JsonBoolean(entity.Enabled));
            obj.Add("dead_mp", new JsonInteger(entity.DeadMp));
            obj.Add("dead_sp", new JsonInteger(entity.DeadSp));
            obj.Add("broken_mp", new JsonInteger(entity.BrokenMp));
            obj.Add("broken_sp", new JsonInteger(entity.BrokenSp));
            obj.Add("piece_mp", new JsonInteger(entity.PieceMp));
            obj.Add("piece_sp", new JsonInteger(entity.PieceSp));
            obj.Add("piece_large_mp", new JsonInteger(entity.PieceLargeMp));
            obj.Add("piece_large_sp", new JsonInteger(entity.PieceLargeSp));
            obj.Add("piece_medium_mp", new JsonInteger(entity.PieceMediumMp));
            obj.Add("piece_medium_sp", new JsonInteger(entity.PieceMediumSp));
            obj.Add("piece_small_mp", new JsonInteger(entity.PieceSmallMp));
            obj.Add("piece_small_sp", new JsonInteger(entity.PieceSmallSp));
            obj.Add("stuff_mp", new JsonInteger(entity.StuffMp));
            obj.Add("stuff_sp", new JsonInteger(entity.StuffSp));
            obj.Add("equip_mp", new JsonInteger(entity.EquipMp));
            obj.Add("equip_sp", new JsonInteger(entity.EquipSp));
            obj.Add("shellhole_mp", new JsonInteger(entity.ShellholeMp));
            obj.Add("shellhole_sp", new JsonInteger(entity.ShellholeSp));
            obj.Add("shell_auto", new JsonInteger(entity.ShellAuto));
            obj.Add("shell", new JsonInteger(entity.Shell));
            obj.Add("instant_remove_small_and_shells",
                new JsonBoolean(entity.InstantRemoveSmallAndShells));
            obj.Add("mine", new JsonInteger(entity.Mine));
            return obj;
        }

        /// <summary>构造植被 JSON 对象。</summary>
        /// <param name="vegetation">植被配置。</param>
        /// <returns>JSON 对象。</returns>
        private static JsonObject BuildVegetationObject(VegetationConfig vegetation)
        {
            JsonObject obj = new JsonObject();
            obj.Add("enabled", new JsonBoolean(vegetation.Enabled));
            obj.Add("tree_delete_prob", new JsonFloat(vegetation.TreeDeleteProb));
            obj.Add("bush_delete_prob", new JsonFloat(vegetation.BushDeleteProb));
            obj.Add("mossy_rock2d_prob", new JsonFloat(vegetation.MossyRock2dProb));
            obj.Add("mossy_rock2e_prob", new JsonFloat(vegetation.MossyRock2eProb));
            obj.Add("rocks_small_prob", new JsonFloat(vegetation.RocksSmallProb));
            obj.Add("rocks_small_spread_prob",
                new JsonFloat(vegetation.RocksSmallSpreadProb));
            obj.Add("delay_mode", new JsonString(vegetation.DelayMode));
            return obj;
        }

        /// <summary>构造草地 JSON 对象。</summary>
        /// <param name="grass">草地配置。</param>
        /// <returns>JSON 对象。</returns>
        private static JsonObject BuildGrassObject(GrassConfig grass)
        {
            JsonObject obj = new JsonObject();
            obj.Add("enabled", new JsonBoolean(grass.Enabled));
            obj.Add("grass_distance", new JsonInteger(grass.GrassDistance));
            obj.Add("density_scale", new JsonFloat(grass.DensityScale));
            return obj;
        }

        /// <summary>构造 LOD JSON 对象。</summary>
        /// <param name="lod">LOD 配置。</param>
        /// <returns>JSON 对象。</returns>
        private static JsonObject BuildLodObject(LodConfig lod)
        {
            JsonObject obj = new JsonObject();
            obj.Add("enabled", new JsonBoolean(lod.Enabled));
            obj.Add("decor_distance_scale", new JsonFloat(lod.DecorDistanceScale));
            obj.Add("strip_decor_bump_parallax",
                new JsonBoolean(lod.StripDecorBumpParallax));
            obj.Add("strip_decor_cast_shadow",
                new JsonBoolean(lod.StripDecorCastShadow));
            return obj;
        }

        /// <summary>构造特效管理器 JSON 对象。</summary>
        /// <param name="fx">特效管理器配置。</param>
        /// <returns>JSON 对象。</returns>
        private static JsonObject BuildFxObject(FxManagerConfig fx)
        {
            JsonObject obj = new JsonObject();
            obj.Add("enabled", new JsonBoolean(fx.Enabled));
            obj.Add("track_count_limit", new JsonInteger(fx.TrackCountLimit));
            obj.Add("track_time_limit", new JsonInteger(fx.TrackTimeLimit));
            return obj;
        }

        /// <summary>生成带 SHA-256 截断校验的分享码。</summary>
        /// <param name="payload">规范 JSON 字节。</param>
        /// <param name="prefix">分享码前缀。</param>
        /// <returns>完整分享码。</returns>
        private static string BuildShareCode(byte[] payload, string prefix)
        {
            string digest = Sha256Hex(payload).Substring(0, 8);
            byte[] compressed = ZlibCompress(payload);
            return prefix + Base64UrlEncode(compressed) + "." + digest;
        }

        /// <summary>按 RFC 1950 封装 CMF/FLG 头、原始 deflate 流与 Adler-32 尾。</summary>
        /// <param name="payload">待压缩字节。</param>
        /// <returns>合法 zlib 数据。</returns>
        private static byte[] ZlibCompress(byte[] payload)
        {
            using (MemoryStream output = new MemoryStream())
            {
                // 78 9C：CM=8、CINFO=7、FLEVEL=2，且 0x789C % 31 == 0。
                output.WriteByte(0x78);
                output.WriteByte(0x9C);
                using (DeflateStream deflate = new DeflateStream(
                    output, CompressionLevel.Optimal, true))
                {
                    deflate.Write(payload, 0, payload.Length);
                }
                uint adler = Adler32(payload);
                output.WriteByte((byte)((adler >> 24) & 0xFF));
                output.WriteByte((byte)((adler >> 16) & 0xFF));
                output.WriteByte((byte)((adler >> 8) & 0xFF));
                output.WriteByte((byte)(adler & 0xFF));
                return output.ToArray();
            }
        }

        /// <summary>解压合法 zlib（RFC 1950）数据并校验 Adler-32。</summary>
        /// <param name="data">完整 zlib 字节。</param>
        /// <returns>解压后的载荷。</returns>
        private static byte[] ZlibDecompress(byte[] data)
        {
            if (data == null || data.Length < 6)
            {
                throw new FormatException("分享码 zlib 数据损坏或无法解压");
            }
            int cmf = data[0];
            int flg = data[1];
            if ((cmf & 0x0F) != 8)
            {
                throw new FormatException("分享码 zlib 压缩方法不受支持");
            }
            if ((cmf >> 4) > 7)
            {
                throw new FormatException("分享码 zlib 窗口大小非法");
            }
            if (((cmf << 8) + flg) % 31 != 0)
            {
                throw new FormatException("分享码 zlib 头校验失败");
            }
            if ((flg & 0x20) != 0)
            {
                throw new FormatException("分享码 zlib 不支持预设字典");
            }

            int deflateLength = data.Length - 2 - 4;
            byte[] payload;
            try
            {
                using (MemoryStream input = new MemoryStream(data, 2, deflateLength, false))
                using (DeflateStream deflate = new DeflateStream(
                    input, CompressionMode.Decompress))
                using (MemoryStream output = new MemoryStream())
                {
                    byte[] buffer = new byte[8192];
                    int read;
                    while ((read = deflate.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        if (output.Length + read > MaxJsonBytes)
                        {
                            throw new FormatException("分享码解压后数据过大");
                        }
                        output.Write(buffer, 0, read);
                    }
                    payload = output.ToArray();
                }
            }
            catch (InvalidDataException ex)
            {
                throw new FormatException("分享码 zlib 数据损坏或无法解压", ex);
            }
            catch (IOException ex)
            {
                throw new FormatException("分享码 zlib 数据损坏或无法解压", ex);
            }

            uint expected = ((uint)data[data.Length - 4] << 24)
                | ((uint)data[data.Length - 3] << 16)
                | ((uint)data[data.Length - 2] << 8)
                | data[data.Length - 1];
            if (Adler32(payload) != expected)
            {
                throw new FormatException("分享码 zlib Adler-32 校验失败");
            }
            return payload;
        }

        /// <summary>计算 RFC 1950 使用的 Adler-32 校验值。</summary>
        /// <param name="data">待计算字节。</param>
        /// <returns>32 位无符号校验值。</returns>
        private static uint Adler32(byte[] data)
        {
            const uint Modulus = 65521;
            uint first = 1;
            uint second = 0;
            for (int index = 0; index < data.Length; index++)
            {
                first = (first + data[index]) % Modulus;
                second = (second + first) % Modulus;
            }
            return (second << 16) | first;
        }

        /// <summary>把 zlib 字节编码为保留填充的 Base64URL。</summary>
        /// <param name="data">待编码字节。</param>
        /// <returns>Base64URL 文本。</returns>
        private static string Base64UrlEncode(byte[] data)
        {
            return Convert.ToBase64String(data).Replace('+', '-').Replace('/', '_');
        }

        /// <summary>解码 Base64URL；兼容可选填充与标准 Base64 字符。</summary>
        /// <param name="encoded">Base64URL 文本。</param>
        /// <returns>解码后的字节。</returns>
        private static byte[] Base64UrlDecode(string encoded)
        {
            if (encoded == null || encoded.Length == 0)
            {
                throw new FormatException("分享码数据段不是有效 Base64URL");
            }
            int firstPadding = encoded.IndexOf('=');
            int dataLength = firstPadding < 0 ? encoded.Length : firstPadding;
            if (firstPadding >= 0)
            {
                int padding = encoded.Length - firstPadding;
                if (padding > 2)
                {
                    throw new FormatException("分享码数据段不是有效 Base64URL");
                }
                for (int index = firstPadding; index < encoded.Length; index++)
                {
                    if (encoded[index] != '=')
                    {
                        throw new FormatException("分享码数据段不是有效 Base64URL");
                    }
                }
            }
            for (int index = 0; index < dataLength; index++)
            {
                char current = encoded[index];
                bool valid = (current >= 'A' && current <= 'Z')
                    || (current >= 'a' && current <= 'z')
                    || (current >= '0' && current <= '9')
                    || current == '+' || current == '/' || current == '-' || current == '_';
                if (!valid)
                {
                    throw new FormatException("分享码数据段不是有效 Base64URL");
                }
            }
            string standard = encoded.Replace('-', '+').Replace('_', '/');
            int remainder = standard.Length % 4;
            if (remainder == 1)
            {
                throw new FormatException("分享码数据段不是有效 Base64URL");
            }
            if (remainder != 0)
            {
                standard = standard + new string('=', 4 - remainder);
            }
            try
            {
                return Convert.FromBase64String(standard);
            }
            catch (FormatException ex)
            {
                throw new FormatException("分享码数据段不是有效 Base64URL", ex);
            }
        }

        /// <summary>判断文本是否为 8 位小写十六进制。</summary>
        /// <param name="text">待判断文本。</param>
        /// <returns>完全匹配时返回 true。</returns>
        private static bool IsLowerHex8(string text)
        {
            if (text == null || text.Length != 8)
            {
                return false;
            }
            for (int index = 0; index < text.Length; index++)
            {
                char current = text[index];
                if (!((current >= '0' && current <= '9')
                    || (current >= 'a' && current <= 'f')))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>计算字节数组的小写 SHA-256 十六进制。</summary>
        /// <param name="data">待计算字节。</param>
        /// <returns>64 位小写十六进制文本。</returns>
        private static string Sha256Hex(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] digest = sha.ComputeHash(data);
                StringBuilder builder = new StringBuilder(digest.Length * 2);
                for (int index = 0; index < digest.Length; index++)
                {
                    builder.Append(digest[index].ToString("x2", CultureInfo.InvariantCulture));
                }
                return builder.ToString();
            }
        }

        /// <summary>比较两个字节数组内容是否完全相同。</summary>
        /// <param name="left">左数组。</param>
        /// <param name="right">右数组。</param>
        /// <returns>长度与内容均一致时返回 true。</returns>
        private static bool ByteArraysEqual(byte[] left, byte[] right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }
            if (left == null || right == null || left.Length != right.Length)
            {
                return false;
            }
            for (int index = 0; index < left.Length; index++)
            {
                if (left[index] != right[index])
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>写出键升序、紧凑且无空格的规范 JSON。</summary>
        /// <param name="builder">输出缓冲。</param>
        /// <param name="value">待写值。</param>
        private static void WriteCanonical(StringBuilder builder, JsonValue value)
        {
            JsonObject obj = value as JsonObject;
            if (obj != null)
            {
                builder.Append('{');
                List<string> keys = new List<string>(obj.Keys);
                keys.Sort(StringComparer.Ordinal);
                for (int index = 0; index < keys.Count; index++)
                {
                    if (index > 0)
                    {
                        builder.Append(',');
                    }
                    WriteJsonString(builder, keys[index]);
                    builder.Append(':');
                    WriteCanonical(builder, obj[keys[index]]);
                }
                builder.Append('}');
                return;
            }
            JsonArray array = value as JsonArray;
            if (array != null)
            {
                builder.Append('[');
                for (int index = 0; index < array.Items.Count; index++)
                {
                    if (index > 0)
                    {
                        builder.Append(',');
                    }
                    WriteCanonical(builder, array.Items[index]);
                }
                builder.Append(']');
                return;
            }
            WriteScalar(builder, value);
        }

        /// <summary>写出带两空格缩进、键升序的 JSON。</summary>
        /// <param name="builder">输出缓冲。</param>
        /// <param name="value">待写值。</param>
        /// <param name="indent">当前缩进层级。</param>
        private static void WritePretty(StringBuilder builder, JsonValue value, int indent)
        {
            JsonObject obj = value as JsonObject;
            if (obj != null)
            {
                if (obj.Count == 0)
                {
                    builder.Append("{}");
                    return;
                }
                builder.Append("{\n");
                List<string> keys = new List<string>(obj.Keys);
                keys.Sort(StringComparer.Ordinal);
                for (int index = 0; index < keys.Count; index++)
                {
                    builder.Append(' ', (indent + 1) * 2);
                    WriteJsonString(builder, keys[index]);
                    builder.Append(": ");
                    WritePretty(builder, obj[keys[index]], indent + 1);
                    if (index + 1 < keys.Count)
                    {
                        builder.Append(',');
                    }
                    builder.Append('\n');
                }
                builder.Append(' ', indent * 2);
                builder.Append('}');
                return;
            }
            JsonArray array = value as JsonArray;
            if (array != null)
            {
                if (array.Items.Count == 0)
                {
                    builder.Append("[]");
                    return;
                }
                builder.Append("[\n");
                for (int index = 0; index < array.Items.Count; index++)
                {
                    builder.Append(' ', (indent + 1) * 2);
                    WritePretty(builder, array.Items[index], indent + 1);
                    if (index + 1 < array.Items.Count)
                    {
                        builder.Append(',');
                    }
                    builder.Append('\n');
                }
                builder.Append(' ', indent * 2);
                builder.Append(']');
                return;
            }
            WriteScalar(builder, value);
        }

        /// <summary>写出非容器 JSON 标量。</summary>
        /// <param name="builder">输出缓冲。</param>
        /// <param name="value">待写值。</param>
        private static void WriteScalar(StringBuilder builder, JsonValue value)
        {
            JsonString text = value as JsonString;
            if (text != null)
            {
                WriteJsonString(builder, text.Value);
                return;
            }
            JsonInteger integer = value as JsonInteger;
            if (integer != null)
            {
                builder.Append(integer.Value.ToString(CultureInfo.InvariantCulture));
                return;
            }
            JsonFloat number = value as JsonFloat;
            if (number != null)
            {
                builder.Append(NumberText.FormatJsonDouble(number.Value));
                return;
            }
            JsonBoolean boolean = value as JsonBoolean;
            if (boolean != null)
            {
                builder.Append(boolean.Value ? "true" : "false");
                return;
            }
            builder.Append("null");
        }

        /// <summary>按 Python ensure_ascii=False 的规则写出 JSON 字符串。</summary>
        /// <param name="builder">输出缓冲。</param>
        /// <param name="text">原始字符串。</param>
        private static void WriteJsonString(StringBuilder builder, string text)
        {
            builder.Append('"');
            for (int index = 0; index < text.Length; index++)
            {
                char current = text[index];
                switch (current)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\b':
                        builder.Append("\\b");
                        break;
                    case '\f':
                        builder.Append("\\f");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (current < 0x20)
                        {
                            builder.Append("\\u");
                            builder.Append(((int)current).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(current);
                        }
                        break;
                }
            }
            builder.Append('"');
        }

        /// <summary>严格检查 JSON 对象的必需字段、可选字段与未知字段。</summary>
        /// <param name="obj">JSON 对象。</param>
        /// <param name="path">字段路径，用于错误信息。</param>
        /// <param name="required">必需字段。</param>
        /// <param name="optional">可选字段。</param>
        private static void CheckFields(
            JsonObject obj, string path, string[] required, string[] optional)
        {
            HashSet<string> allowed = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < required.Length; index++)
            {
                allowed.Add(required[index]);
            }
            for (int index = 0; index < optional.Length; index++)
            {
                allowed.Add(optional[index]);
            }
            List<string> unknown = new List<string>();
            foreach (string key in obj.Keys)
            {
                if (!allowed.Contains(key))
                {
                    unknown.Add(key);
                }
            }
            if (unknown.Count > 0)
            {
                unknown.Sort(StringComparer.Ordinal);
                throw new ConfigValidationException(
                    path + " 包含未知字段：" + string.Join("、", unknown.ToArray()));
            }
            List<string> missing = new List<string>();
            for (int index = 0; index < required.Length; index++)
            {
                if (!obj.ContainsKey(required[index]))
                {
                    missing.Add(required[index]);
                }
            }
            if (missing.Count > 0)
            {
                missing.Sort(StringComparer.Ordinal);
                throw new ConfigValidationException(
                    path + " 缺少字段：" + string.Join("、", missing.ToArray()));
            }
        }

        /// <summary>读取必需子对象。</summary>
        /// <param name="obj">父对象。</param>
        /// <param name="key">字段名。</param>
        /// <param name="path">字段路径。</param>
        /// <returns>JSON 对象。</returns>
        private static JsonObject RequireObject(JsonObject obj, string key, string path)
        {
            JsonValue value = RequireMember(obj, key, path);
            JsonObject result = value as JsonObject;
            if (result == null)
            {
                throw new ConfigValidationException(
                    path + " 必须是 JSON 对象，实际为 " + Describe(value.Kind));
            }
            return result;
        }

        /// <summary>读取必需字符串字段。</summary>
        /// <param name="obj">父对象。</param>
        /// <param name="key">字段名。</param>
        /// <param name="path">字段路径。</param>
        /// <returns>字符串值。</returns>
        private static string RequireString(JsonObject obj, string key, string path)
        {
            JsonValue value = RequireMember(obj, key, path);
            JsonString result = value as JsonString;
            if (result == null)
            {
                throw new ConfigValidationException(
                    path + " 类型错误：需要 string，实际为 " + Describe(value.Kind));
            }
            return result.Value;
        }

        /// <summary>读取必需布尔字段，拒绝整数冒充。</summary>
        /// <param name="obj">父对象。</param>
        /// <param name="key">字段名。</param>
        /// <param name="path">字段路径。</param>
        /// <returns>布尔值。</returns>
        private static bool RequireBool(JsonObject obj, string key, string path)
        {
            JsonValue value = RequireMember(obj, key, path);
            JsonBoolean result = value as JsonBoolean;
            if (result == null)
            {
                throw new ConfigValidationException(
                    path + " 类型错误：需要 bool，实际为 " + Describe(value.Kind));
            }
            return result.Value;
        }

        /// <summary>读取必需整数字段，拒绝布尔与小数冒充。</summary>
        /// <param name="obj">父对象。</param>
        /// <param name="key">字段名。</param>
        /// <param name="path">字段路径。</param>
        /// <returns>整数值。</returns>
        private static int RequireInt(JsonObject obj, string key, string path)
        {
            JsonValue value = RequireMember(obj, key, path);
            JsonNumber number = value as JsonNumber;
            if (number == null || !number.IsIntegerSyntax)
            {
                throw new ConfigValidationException(
                    path + " 类型错误：需要整数，实际为 " + Describe(value.Kind));
            }
            long parsed;
            if (!number.TryGetInt64(out parsed))
            {
                throw new ConfigValidationException(path + " 整数超出支持范围");
            }
            if (parsed < int.MinValue || parsed > int.MaxValue)
            {
                throw new ConfigValidationException(path + " 整数超出支持范围");
            }
            return (int)parsed;
        }

        /// <summary>读取必需数值字段；整数与浮点字面量均可用于浮点字段。</summary>
        /// <param name="obj">父对象。</param>
        /// <param name="key">字段名。</param>
        /// <param name="path">字段路径。</param>
        /// <returns>有限浮点值。</returns>
        private static double RequireNumber(JsonObject obj, string key, string path)
        {
            JsonValue value = RequireMember(obj, key, path);
            JsonNumber number = value as JsonNumber;
            if (number == null)
            {
                throw new ConfigValidationException(
                    path + " 类型错误：需要 int 或 float，实际为 " + Describe(value.Kind));
            }
            return number.DoubleValue;
        }

        /// <summary>取得必需成员；缺字段时给出明确路径。</summary>
        /// <param name="obj">父对象。</param>
        /// <param name="key">字段名。</param>
        /// <param name="path">字段路径。</param>
        /// <returns>JSON 值。</returns>
        private static JsonValue RequireMember(JsonObject obj, string key, string path)
        {
            JsonValue value;
            if (!obj.TryGetValue(key, out value))
            {
                throw new ConfigValidationException(path + " 缺少字段");
            }
            return value;
        }

        /// <summary>返回 JSON 类型的简短中文描述。</summary>
        /// <param name="kind">JSON 类型。</param>
        /// <returns>中文类型名。</returns>
        private static string Describe(JsonKind kind)
        {
            switch (kind)
            {
                case JsonKind.Object:
                    return "object";
                case JsonKind.Array:
                    return "array";
                case JsonKind.String:
                    return "string";
                case JsonKind.Integer:
                    return "integer";
                case JsonKind.Float:
                    return "number";
                case JsonKind.Boolean:
                    return "boolean";
                default:
                    return "null";
            }
        }

        /// <summary>构造实体管理器 JSON 的完整字段列表。</summary>
        /// <returns>排序后的字段数组。</returns>
        private static string[] BuildEntityFields()
        {
            List<string> fields = new List<string>();
            fields.Add("enabled");
            for (int index = 0; index < EntityManagerConfig.EntityGroups.Count; index++)
            {
                string name = EntityManagerConfig.EntityGroups[index];
                fields.Add(name + "_mp");
                fields.Add(name + "_sp");
            }
            for (int index = 0; index < EntityManagerConfig.SingleLimitGroups.Count; index++)
            {
                fields.Add(EntityManagerConfig.SingleLimitGroups[index]);
            }
            fields.Add("instant_remove_small_and_shells");
            fields.Add("mine");
            return fields.ToArray();
        }
    }

    /// <summary>JSON 值的精确类型分类。</summary>
    internal enum JsonKind
    {
        /// <summary>JSON 对象。</summary>
        Object,
        /// <summary>JSON 数组。</summary>
        Array,
        /// <summary>JSON 字符串。</summary>
        String,
        /// <summary>无小数点与指数的 JSON 整数。</summary>
        Integer,
        /// <summary>带小数点或指数的 JSON 数值。</summary>
        Float,
        /// <summary>JSON 布尔值。</summary>
        Boolean,
        /// <summary>JSON null。</summary>
        Null
    }

    /// <summary>严格 JSON 值的抽象基类。</summary>
    internal abstract class JsonValue
    {
        /// <summary>返回该值的精确 JSON 类型。</summary>
        public abstract JsonKind Kind { get; }
    }

    /// <summary>JSON 对象；保留插入顺序，序列化时另行按字典序排序。</summary>
    internal sealed class JsonObject : JsonValue
    {
        private readonly Dictionary<string, JsonValue> _members =
            new Dictionary<string, JsonValue>(StringComparer.Ordinal);

        /// <summary>返回对象类型。</summary>
        public override JsonKind Kind
        {
            get { return JsonKind.Object; }
        }

        /// <summary>返回全部成员名。</summary>
        public IEnumerable<string> Keys
        {
            get { return _members.Keys; }
        }

        /// <summary>返回成员数量。</summary>
        public int Count
        {
            get { return _members.Count; }
        }

        /// <summary>添加成员；重复键由解析器提前拒绝。</summary>
        /// <param name="key">成员名。</param>
        /// <param name="value">成员值。</param>
        public void Add(string key, JsonValue value)
        {
            _members.Add(key, value);
        }

        /// <summary>判断成员是否存在。</summary>
        /// <param name="key">成员名。</param>
        /// <returns>存在时返回 true。</returns>
        public bool ContainsKey(string key)
        {
            return _members.ContainsKey(key);
        }

        /// <summary>尝试取得成员值。</summary>
        /// <param name="key">成员名。</param>
        /// <param name="value">输出成员值。</param>
        /// <returns>存在时返回 true。</returns>
        public bool TryGetValue(string key, out JsonValue value)
        {
            return _members.TryGetValue(key, out value);
        }

        /// <summary>按成员名取得值；调用方保证键存在。</summary>
        /// <param name="key">成员名。</param>
        public JsonValue this[string key]
        {
            get { return _members[key]; }
        }
    }

    /// <summary>JSON 数组。</summary>
    internal sealed class JsonArray : JsonValue
    {
        private readonly List<JsonValue> _items = new List<JsonValue>();

        /// <summary>返回数组类型。</summary>
        public override JsonKind Kind
        {
            get { return JsonKind.Array; }
        }

        /// <summary>返回元素列表。</summary>
        public List<JsonValue> Items
        {
            get { return _items; }
        }
    }

    /// <summary>JSON 字符串。</summary>
    internal sealed class JsonString : JsonValue
    {
        private readonly string _value;

        /// <summary>使用原始字符串构造值。</summary>
        /// <param name="value">字符串内容。</param>
        public JsonString(string value)
        {
            _value = value;
        }

        /// <summary>返回字符串类型。</summary>
        public override JsonKind Kind
        {
            get { return JsonKind.String; }
        }

        /// <summary>返回字符串内容。</summary>
        public string Value
        {
            get { return _value; }
        }
    }

    /// <summary>JSON 整数字面量。</summary>
    internal sealed class JsonInteger : JsonValue
    {
        private readonly long _value;

        /// <summary>使用长整数构造值。</summary>
        /// <param name="value">整数值。</param>
        public JsonInteger(long value)
        {
            _value = value;
        }

        /// <summary>返回整数类型。</summary>
        public override JsonKind Kind
        {
            get { return JsonKind.Integer; }
        }

        /// <summary>返回整数值。</summary>
        public long Value
        {
            get { return _value; }
        }
    }

    /// <summary>JSON 浮点数，序列化时使用 Python repr 风格的稳定文本。</summary>
    internal sealed class JsonFloat : JsonValue
    {
        private readonly double _value;

        /// <summary>使用有限双精度值构造。</summary>
        /// <param name="value">浮点值。</param>
        public JsonFloat(double value)
        {
            _value = value;
        }

        /// <summary>返回数值类型。</summary>
        public override JsonKind Kind
        {
            get { return JsonKind.Float; }
        }

        /// <summary>返回浮点值。</summary>
        public double Value
        {
            get { return _value; }
        }
    }

    /// <summary>JSON 数值字面量，保留原始文本以区分整数与浮点。</summary>
    internal sealed class JsonNumber : JsonValue
    {
        private readonly string _raw;
        private readonly bool _isIntegerSyntax;
        private readonly double _doubleValue;

        /// <summary>使用原始文本、整数语法标记与浮点值构造。</summary>
        /// <param name="raw">原始数值文本。</param>
        /// <param name="isIntegerSyntax">是否不含小数点与指数。</param>
        /// <param name="doubleValue">解析后的有限浮点值。</param>
        public JsonNumber(string raw, bool isIntegerSyntax, double doubleValue)
        {
            _raw = raw;
            _isIntegerSyntax = isIntegerSyntax;
            _doubleValue = doubleValue;
        }

        /// <summary>返回数值类型。</summary>
        public override JsonKind Kind
        {
            get { return _isIntegerSyntax ? JsonKind.Integer : JsonKind.Float; }
        }

        /// <summary>返回原始数值文本。</summary>
        public string Raw
        {
            get { return _raw; }
        }

        /// <summary>返回是否使用整数语法。</summary>
        public bool IsIntegerSyntax
        {
            get { return _isIntegerSyntax; }
        }

        /// <summary>返回有限双精度值。</summary>
        public double DoubleValue
        {
            get { return _doubleValue; }
        }

        /// <summary>尝试把原始文本解析为 64 位整数。</summary>
        /// <param name="value">输出整数值。</param>
        /// <returns>解析成功时返回 true。</returns>
        public bool TryGetInt64(out long value)
        {
            return long.TryParse(
                _raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
        }
    }

    /// <summary>JSON 布尔值。</summary>
    internal sealed class JsonBoolean : JsonValue
    {
        private readonly bool _value;

        /// <summary>使用布尔值构造。</summary>
        /// <param name="value">布尔值。</param>
        public JsonBoolean(bool value)
        {
            _value = value;
        }

        /// <summary>返回布尔类型。</summary>
        public override JsonKind Kind
        {
            get { return JsonKind.Boolean; }
        }

        /// <summary>返回布尔值。</summary>
        public bool Value
        {
            get { return _value; }
        }
    }

    /// <summary>JSON null。</summary>
    internal sealed class JsonNull : JsonValue
    {
        /// <summary>返回 null 类型。</summary>
        public override JsonKind Kind
        {
            get { return JsonKind.Null; }
        }
    }

    /// <summary>
    /// 手写严格 JSON 解析器；拒绝重复键、注释、NaN、Infinity、越界数值与非法转义。
    /// </summary>
    internal sealed class StrictJsonParser
    {
        private const int MaxJsonDepth = 64;

        private readonly string _text;
        private int _index;
        private int _depth;

        /// <summary>使用完整 JSON 文本构造解析器。</summary>
        /// <param name="text">JSON 文本。</param>
        private StrictJsonParser(string text)
        {
            _text = text;
        }

        /// <summary>解析完整 JSON 文本并确保没有多余内容。</summary>
        /// <param name="text">JSON 文本。</param>
        /// <returns>JSON 根值。</returns>
        public static JsonValue Parse(string text)
        {
            if (text == null)
            {
                throw new ConfigValidationException("配置 JSON 不能为 null");
            }
            StrictJsonParser parser = new StrictJsonParser(text);
            return parser.ParseDocument();
        }

        /// <summary>解析文档级 JSON 值。</summary>
        /// <returns>JSON 根值。</returns>
        private JsonValue ParseDocument()
        {
            SkipWhitespace();
            JsonValue value = ParseValue();
            SkipWhitespace();
            if (_index != _text.Length)
            {
                throw Error("存在多余内容");
            }
            return value;
        }

        /// <summary>解析任意 JSON 值。</summary>
        /// <returns>JSON 值。</returns>
        private JsonValue ParseValue()
        {
            SkipWhitespace();
            if (_index >= _text.Length)
            {
                throw Error("意外的输入结束");
            }
            char current = _text[_index];
            switch (current)
            {
                case '{':
                    return ParseObject();
                case '[':
                    return ParseArray();
                case '"':
                    return new JsonString(ParseString());
                case 't':
                    ExpectLiteral("true");
                    return new JsonBoolean(true);
                case 'f':
                    ExpectLiteral("false");
                    return new JsonBoolean(false);
                case 'n':
                    ExpectLiteral("null");
                    return new JsonNull();
                default:
                    if (current == '-' || (current >= '0' && current <= '9'))
                    {
                        return ParseNumber();
                    }
                    throw Error("意外的字符 " + current);
            }
        }

        /// <summary>解析 JSON 对象并拒绝重复键。</summary>
        /// <returns>JSON 对象。</returns>
        private JsonValue ParseObject()
        {
            Expect('{');
            _depth++;
            if (_depth > MaxJsonDepth)
            {
                throw Error("嵌套层级过深");
            }
            JsonObject obj = new JsonObject();
            SkipWhitespace();
            if (Peek('}'))
            {
                _index++;
                _depth--;
                return obj;
            }
            while (true)
            {
                SkipWhitespace();
                if (!Peek('"'))
                {
                    throw Error("对象的键必须是字符串");
                }
                string key = ParseString();
                SkipWhitespace();
                Expect(':');
                JsonValue value = ParseValue();
                if (obj.ContainsKey(key))
                {
                    throw Error("对象包含重复键：" + key);
                }
                obj.Add(key, value);
                SkipWhitespace();
                if (Peek(','))
                {
                    _index++;
                    continue;
                }
                if (Peek('}'))
                {
                    _index++;
                    break;
                }
                throw Error("对象成员之间缺少逗号");
            }
            _depth--;
            return obj;
        }

        /// <summary>解析 JSON 数组并拒绝尾随逗号。</summary>
        /// <returns>JSON 数组。</returns>
        private JsonValue ParseArray()
        {
            Expect('[');
            _depth++;
            if (_depth > MaxJsonDepth)
            {
                throw Error("嵌套层级过深");
            }
            JsonArray array = new JsonArray();
            SkipWhitespace();
            if (Peek(']'))
            {
                _index++;
                _depth--;
                return array;
            }
            while (true)
            {
                array.Items.Add(ParseValue());
                SkipWhitespace();
                if (Peek(','))
                {
                    _index++;
                    continue;
                }
                if (Peek(']'))
                {
                    _index++;
                    break;
                }
                throw Error("数组元素之间缺少逗号");
            }
            _depth--;
            return array;
        }

        /// <summary>解析 JSON 字符串并处理全部合法转义与代理对。</summary>
        /// <returns>解码后的字符串。</returns>
        private string ParseString()
        {
            Expect('"');
            StringBuilder builder = new StringBuilder();
            while (_index < _text.Length)
            {
                char current = _text[_index];
                _index++;
                if (current == '"')
                {
                    return builder.ToString();
                }
                if (current == '\\')
                {
                    if (_index >= _text.Length)
                    {
                        throw Error("字符串转义不完整");
                    }
                    char escape = _text[_index];
                    _index++;
                    switch (escape)
                    {
                        case '"':
                            builder.Append('"');
                            break;
                        case '\\':
                            builder.Append('\\');
                            break;
                        case '/':
                            builder.Append('/');
                            break;
                        case 'b':
                            builder.Append('\b');
                            break;
                        case 'f':
                            builder.Append('\f');
                            break;
                        case 'n':
                            builder.Append('\n');
                            break;
                        case 'r':
                            builder.Append('\r');
                            break;
                        case 't':
                            builder.Append('\t');
                            break;
                        case 'u':
                            AppendUnicodeEscape(builder);
                            break;
                        default:
                            throw Error("字符串包含非法转义");
                    }
                    continue;
                }
                if (current < 0x20)
                {
                    throw Error("字符串包含未转义的控制字符");
                }
                if (char.IsHighSurrogate(current))
                {
                    if (_index >= _text.Length || !char.IsLowSurrogate(_text[_index]))
                    {
                        throw Error("字符串包含孤立代理项");
                    }
                    builder.Append(current);
                    builder.Append(_text[_index]);
                    _index++;
                    continue;
                }
                if (char.IsLowSurrogate(current))
                {
                    throw Error("字符串包含孤立代理项");
                }
                builder.Append(current);
            }
            throw Error("字符串未闭合");
        }

        /// <summary>解析 \uXXXX 并在需要时组合合法代理对。</summary>
        /// <param name="builder">输出缓冲。</param>
        private void AppendUnicodeEscape(StringBuilder builder)
        {
            int code = ParseHex4();
            if (code >= 0xD800 && code <= 0xDBFF)
            {
                if (_index + 1 >= _text.Length
                    || _text[_index] != '\\' || _text[_index + 1] != 'u')
                {
                    throw Error("字符串包含孤立代理项");
                }
                _index += 2;
                int low = ParseHex4();
                if (low < 0xDC00 || low > 0xDFFF)
                {
                    throw Error("字符串包含孤立代理项");
                }
                int scalar = 0x10000 + ((code - 0xD800) << 10) + (low - 0xDC00);
                builder.Append(char.ConvertFromUtf32(scalar));
                return;
            }
            if (code >= 0xDC00 && code <= 0xDFFF)
            {
                throw Error("字符串包含孤立代理项");
            }
            builder.Append((char)code);
        }

        /// <summary>读取四位十六进制字符。</summary>
        /// <returns>0..65535 的码元值。</returns>
        private int ParseHex4()
        {
            if (_index + 4 > _text.Length)
            {
                throw Error("Unicode 转义不完整");
            }
            int value = 0;
            for (int offset = 0; offset < 4; offset++)
            {
                char current = _text[_index + offset];
                int digit;
                if (current >= '0' && current <= '9')
                {
                    digit = current - '0';
                }
                else if (current >= 'a' && current <= 'f')
                {
                    digit = current - 'a' + 10;
                }
                else if (current >= 'A' && current <= 'F')
                {
                    digit = current - 'A' + 10;
                }
                else
                {
                    throw Error("Unicode 转义包含非法十六进制字符");
                }
                value = value * 16 + digit;
            }
            _index += 4;
            return value;
        }

        /// <summary>解析严格 JSON 数值并区分整数与浮点语法。</summary>
        /// <returns>JSON 数值。</returns>
        private JsonValue ParseNumber()
        {
            int start = _index;
            if (Peek('-'))
            {
                _index++;
            }
            if (_index >= _text.Length)
            {
                throw Error("数值不完整");
            }
            if (_text[_index] == '0')
            {
                _index++;
                if (_index < _text.Length && _text[_index] >= '0' && _text[_index] <= '9')
                {
                    throw Error("数值不允许前导零");
                }
            }
            else if (_text[_index] >= '1' && _text[_index] <= '9')
            {
                while (_index < _text.Length
                    && _text[_index] >= '0' && _text[_index] <= '9')
                {
                    _index++;
                }
            }
            else
            {
                throw Error("数值格式错误");
            }

            bool isInteger = true;
            if (Peek('.'))
            {
                isInteger = false;
                _index++;
                if (_index >= _text.Length
                    || _text[_index] < '0' || _text[_index] > '9')
                {
                    throw Error("小数部分缺少数字");
                }
                while (_index < _text.Length
                    && _text[_index] >= '0' && _text[_index] <= '9')
                {
                    _index++;
                }
            }
            if (Peek('e') || Peek('E'))
            {
                isInteger = false;
                _index++;
                if (Peek('+') || Peek('-'))
                {
                    _index++;
                }
                if (_index >= _text.Length
                    || _text[_index] < '0' || _text[_index] > '9')
                {
                    throw Error("指数部分缺少数字");
                }
                while (_index < _text.Length
                    && _text[_index] >= '0' && _text[_index] <= '9')
                {
                    _index++;
                }
            }

            string raw = _text.Substring(start, _index - start);
            double parsed;
            if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed)
                || double.IsNaN(parsed) || double.IsInfinity(parsed))
            {
                throw Error("数值超出支持范围");
            }
            double converted = parsed;
            if (isInteger)
            {
                long integerValue;
                if (long.TryParse(
                    raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture,
                    out integerValue))
                {
                    // 整数用于浮点字段时按 Python float(int) 语义转换，
                    // 确保 "-0" 得到正零而不是负零。
                    converted = (double)integerValue;
                }
            }
            return new JsonNumber(raw, isInteger, converted);
        }

        /// <summary>按 JSON 空白字符集合跳过空白。</summary>
        private void SkipWhitespace()
        {
            while (_index < _text.Length)
            {
                char current = _text[_index];
                if (current != ' ' && current != '\t' && current != '\n' && current != '\r')
                {
                    break;
                }
                _index++;
            }
        }

        /// <summary>判断当前字符是否为指定字符。</summary>
        /// <param name="expected">期望字符。</param>
        /// <returns>匹配时返回 true。</returns>
        private bool Peek(char expected)
        {
            return _index < _text.Length && _text[_index] == expected;
        }

        /// <summary>要求当前字符为指定字符并前进。</summary>
        /// <param name="expected">期望字符。</param>
        private void Expect(char expected)
        {
            if (!Peek(expected))
            {
                throw Error("应为 " + expected);
            }
            _index++;
        }

        /// <summary>要求当前文本匹配给定字面量并前进。</summary>
        /// <param name="literal">期望字面量。</param>
        private void ExpectLiteral(string literal)
        {
            if (_index + literal.Length > _text.Length
                || string.CompareOrdinal(_text, _index, literal, 0, literal.Length) != 0)
            {
                throw Error("非法字面量");
            }
            _index += literal.Length;
        }

        /// <summary>构造带行列号的中文 JSON 格式异常。</summary>
        /// <param name="message">错误说明。</param>
        /// <returns>可抛出的异常。</returns>
        private ConfigValidationException Error(string message)
        {
            int line = 1;
            int column = 1;
            int limit = Math.Min(_index, _text.Length);
            for (int index = 0; index < limit; index++)
            {
                if (_text[index] == '\n')
                {
                    line++;
                    column = 1;
                }
                else
                {
                    column++;
                }
            }
            return new ConfigValidationException(
                string.Format(
                    CultureInfo.InvariantCulture,
                    "配置 JSON 格式错误：第 {0} 行第 {1} 列 {2}", line, column, message));
        }
    }

    /// <summary>
    /// 与 Python str(float)/format_number 对齐的数字格式化工具。
    /// </summary>
    internal static class NumberText
    {
        /// <summary>
        /// 返回 Python 风格的最短往返浮点文本；整数值保留 .0，必要时使用小写科学计数法。
        /// </summary>
        /// <param name="value">有限浮点数。</param>
        /// <returns>Python repr 风格的文本。</returns>
        public static string FormatJsonDouble(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentException("JSON 浮点数必须是有限值", "value");
            }
            if (value == 0.0)
            {
                return (1.0 / value < 0.0) ? "-0.0" : "0.0";
            }
            bool negative = value < 0.0;
            double magnitude = negative ? -value : value;
            string candidate = FindShortestRoundTrip(magnitude);
            string digits;
            int exponent;
            SplitDecimal(candidate, out digits, out exponent);
            string text;
            if (exponent >= 16 || exponent <= -5)
            {
                text = BuildScientific(digits, exponent);
            }
            else
            {
                text = BuildFixed(digits, exponent);
            }
            return negative ? "-" + text : text;
        }

        /// <summary>
        /// 返回 GEM 补丁使用的紧凑十进制文本：无科学计数法、无多余尾零。
        /// </summary>
        /// <param name="value">有限浮点数。</param>
        /// <returns>稳定、无科学计数法的文本。</returns>
        public static string FormatNumber(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentException("GEM 数值必须是有限值", "value");
            }
            if (value == 0.0)
            {
                return "0";
            }
            bool negative = value < 0.0;
            double magnitude = negative ? -value : value;
            string candidate = FindShortestRoundTrip(magnitude);
            string digits;
            int exponent;
            SplitDecimal(candidate, out digits, out exponent);
            string text = BuildPlain(digits, exponent);
            int dot = text.IndexOf('.');
            if (dot >= 0)
            {
                text = text.TrimEnd('0');
                if (text.EndsWith(".", StringComparison.Ordinal))
                {
                    text = text.Substring(0, text.Length - 1);
                }
            }
            if (text.Length == 0 || text == "0")
            {
                return "0";
            }
            return negative ? "-" + text : text;
        }

        /// <summary>寻找能够精确往返的最短 G 格式候选。</summary>
        /// <param name="value">非零有限浮点数。</param>
        /// <returns>候选文本。</returns>
        private static string FindShortestRoundTrip(double value)
        {
            for (int precision = 1; precision <= 17; precision++)
            {
                string candidate = value.ToString(
                    "G" + precision.ToString(CultureInfo.InvariantCulture),
                    CultureInfo.InvariantCulture);
                double parsed;
                if (double.TryParse(
                    candidate, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed)
                    && parsed == value)
                {
                    return candidate;
                }
            }
            return value.ToString("G17", CultureInfo.InvariantCulture);
        }

        /// <summary>从候选文本提取有效数字与十进制指数。</summary>
        /// <param name="candidate">G 格式候选文本。</param>
        /// <param name="digits">输出去掉首尾零的有效数字。</param>
        /// <param name="exponent">输出十进制指数，值等于 digits × 10^exponent。</param>
        private static void SplitDecimal(string candidate, out string digits, out int exponent)
        {
            string text = candidate;
            int exponentAt = text.IndexOfAny(new char[] { 'e', 'E' });
            int explicitExponent = 0;
            if (exponentAt >= 0)
            {
                explicitExponent = int.Parse(
                    text.Substring(exponentAt + 1), CultureInfo.InvariantCulture);
                text = text.Substring(0, exponentAt);
            }
            int dot = text.IndexOf('.');
            int decimalIndex = dot < 0 ? text.Length : dot;
            string allDigits = dot < 0 ? text : text.Remove(dot, 1);
            int firstNonZero = -1;
            for (int index = 0; index < allDigits.Length; index++)
            {
                if (allDigits[index] != '0')
                {
                    firstNonZero = index;
                    break;
                }
            }
            if (firstNonZero < 0)
            {
                digits = "0";
                exponent = 0;
                return;
            }
            exponent = decimalIndex - firstNonZero - 1 + explicitExponent;
            digits = allDigits.Substring(firstNonZero).TrimEnd('0');
            if (digits.Length == 0)
            {
                digits = "0";
                exponent = 0;
            }
        }

        /// <summary>按 Python repr 的定点规则构造文本。</summary>
        /// <param name="digits">有效数字。</param>
        /// <param name="exponent">十进制指数。</param>
        /// <returns>定点文本。</returns>
        private static string BuildFixed(string digits, int exponent)
        {
            StringBuilder builder = new StringBuilder();
            if (exponent >= 0)
            {
                int integerDigits = exponent + 1;
                if (digits.Length <= integerDigits)
                {
                    builder.Append(digits);
                    builder.Append('0', integerDigits - digits.Length);
                    builder.Append(".0");
                }
                else
                {
                    builder.Append(digits.Substring(0, integerDigits));
                    builder.Append('.');
                    builder.Append(digits.Substring(integerDigits));
                }
            }
            else
            {
                builder.Append("0.");
                builder.Append('0', -exponent - 1);
                builder.Append(digits);
            }
            return builder.ToString();
        }

        /// <summary>按 Python repr 的科学计数法规则构造文本。</summary>
        /// <param name="digits">有效数字。</param>
        /// <param name="exponent">十进制指数。</param>
        /// <returns>科学计数法文本。</returns>
        private static string BuildScientific(string digits, int exponent)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append(digits[0]);
            if (digits.Length > 1)
            {
                builder.Append('.');
                builder.Append(digits.Substring(1));
            }
            builder.Append('e');
            builder.Append(exponent >= 0 ? '+' : '-');
            int absolute = Math.Abs(exponent);
            if (absolute < 10)
            {
                builder.Append('0');
            }
            builder.Append(absolute.ToString(CultureInfo.InvariantCulture));
            return builder.ToString();
        }

        /// <summary>展开为普通十进制文本，不强制保留 .0。</summary>
        /// <param name="digits">有效数字。</param>
        /// <param name="exponent">十进制指数。</param>
        /// <returns>普通十进制文本。</returns>
        private static string BuildPlain(string digits, int exponent)
        {
            StringBuilder builder = new StringBuilder();
            if (exponent >= 0)
            {
                int integerDigits = exponent + 1;
                if (digits.Length <= integerDigits)
                {
                    builder.Append(digits);
                    builder.Append('0', integerDigits - digits.Length);
                }
                else
                {
                    builder.Append(digits.Substring(0, integerDigits));
                    builder.Append('.');
                    builder.Append(digits.Substring(integerDigits));
                }
            }
            else
            {
                builder.Append("0.");
                builder.Append('0', -exponent - 1);
                builder.Append(digits);
            }
            return builder.ToString();
        }
    }
}
