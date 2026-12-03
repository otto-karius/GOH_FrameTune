using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using GohFrameTune.Core;

namespace GohFrameTune.Tests
{
    /// <summary>预设数值、严格 JSON、规范序列化与分享码互通测试。</summary>
    internal static class PresetsAndShareCodeTests
    {
        // 该样本由 Python 黄金基线 goh_frametune.presets.encode_share_code(get_preset("light"))
        // 实际生成，用于证明 GOHFT1 载荷与摘要逐字节兼容。
        private const string PythonLightGohft1 =
            "GOHFT1:eNp1VMuO2zAM_BVDpxYIFtm0Kba5Ftj21gLtXWAsxhGihytReewi_15KfsTedHMKh9SQHo70KtCRpou04KDBIDavYhv8AZ20rdisloshjBx-5lAhqJIbg5x5zJXoYGtQiQ2FhBz-TbrtaNZDNLBoFwkcyYDWH1FGC8ZIcEy2R2PiQGG1Q7H5yr-FaDXWKA2EBsfZplim_jRiFpVOduw-A4chejCPP5Z0k8yPddj8VOwryrzdMOWvhER-Eu-96VqsZ0jRbJkhSrtdKXgao5JcL69Z0WPeiNIxKytrb3xgiUBp14jNDkxkkYas8rtBtwFqjD_d1Rl0USod6D6jmz3JWAMRhtJiThdAO7k7352LdUC2yDbk8-j-N1x0_lSO9t6YW2UPL6ySV7xs0aa4Fz2U_3NX0izp8uFL9k1tkkJ5wkjypNuxj68R3EBxBKeNAcEK7s5Ta79pSwHqA6ua2IlGW015TcsBJ21xgFd5G02AGMs-WMF8aVgpg_1kb6hLLaucbV5zzWq1zBTGq46g5kUO2RvP0x1PpMDXpqvfJtvKFgK7EW5LmFbUwLJkf4xr554WCbqmvCfdspiONfqWInlbPf_6XXnGrH7JMruKJawadMiqo6q2l-r7zx_VcwCLf5LD6gMjnshXBwg6xY8Pouy4NXCRjouYeXaA0xbOsuFQHjHErjm4iyi3-52EVxMyOSXzidpE2b6czAuO9R4t3CgeF-KIDX9y9538nGUPKTRI7Kfgt1nn8nTlkXvD8B4atgjLPllAr6_1MV5k8PVhpaYEE3xGnJHYvxnvwLEN-eGcZIkv0N2Q1-s_xfX1oQ==.6ac4ae46";

        /// <summary>运行全部预设与分享码测试。</summary>
        /// <param name="ctx">测试上下文。</param>
        public static void RunAll(TestContext ctx)
        {
            ctx.Run("三个预设关键数值与 Python 基线一致", delegate
            {
                FrameTuneConfig light = Presets.GetPreset("light");
                ctx.AreEqual(0.60, light.Env.HazePushRatio, "light 雾比例错误");
                ctx.AreEqual(40, light.EntityManager.DeadMp, "light dead_mp 错误");
                ctx.AreEqual(2200, light.Grass.GrassDistance, "light 草地距离错误");
                ctx.AreEqual(0.6, light.Grass.DensityScale, "light 密度错误");
                ctx.AreEqual(500, light.FxManager.TrackCountLimit, "light 特效计数错误");
                ctx.Check(!light.Env.DisableWind, "light 不应关闭风");
                ctx.Check(!light.Env.DisableRimLight, "light 不应关闭轮廓光");

                FrameTuneConfig medium = Presets.GetPreset("medium");
                ctx.AreEqual(0.85, medium.Env.HazePushRatio, "medium 雾比例错误");
                ctx.AreEqual(80, medium.EntityManager.DeadSp, "medium dead_sp 错误");
                ctx.AreEqual(0.50, medium.Vegetation.TreeDeleteProb, "medium 树木概率错误");
                ctx.AreEqual(0.3, medium.Grass.DensityScale, "medium 密度错误");
                ctx.Check(medium.Lod.StripDecorBumpParallax, "medium 应剥离凹凸视差");
                ctx.AreEqual(250, medium.FxManager.TrackCountLimit, "medium 特效计数错误");
                ctx.Check(!medium.Env.DisableWind, "medium 不应关闭风");
                ctx.Check(!medium.Env.DisableRimLight, "medium 不应关闭轮廓光");

                FrameTuneConfig extreme = Presets.GetPreset("extreme");
                ctx.AreEqual(0.95, extreme.Env.HazePushRatio, "extreme 雾比例错误");
                ctx.AreEqual("calm", extreme.Env.OceanMode, "extreme 水面模式错误");
                ctx.AreEqual(50, extreme.EntityManager.DeadSp, "extreme dead_sp 错误");
                ctx.AreEqual(0.99, extreme.Vegetation.TreeDeleteProb, "extreme 树木概率错误");
                ctx.AreEqual(200, extreme.Grass.GrassDistance, "extreme 草地距离错误");
                ctx.AreEqual(0.01, extreme.Grass.DensityScale, "extreme 密度错误");
                ctx.AreEqual(0.4, extreme.Lod.DecorDistanceScale, "extreme LOD 缩放错误");
                ctx.AreEqual(8, extreme.FxManager.TrackTimeLimit, "extreme 特效时长错误");
                ctx.Check(extreme.Env.DisableWind, "extreme 应关闭风");
                ctx.Check(extreme.Env.DisableRimLight, "extreme 应关闭轮廓光");
                ctx.Check(extreme.Meta.InstallToGameMods, "默认应安装到游戏 mods 目录");
                ctx.AreEqual(2, extreme.SchemaVersion, "默认 schema 应为 2");
            });

            ctx.Run("默认元信息为 GOH_FPS_MAX 且分享码无损保留", delegate
            {
                ModMetaConfig defaults = new ModMetaConfig();
                AssertGohFpsMaxMeta(ctx, defaults, "new ModMetaConfig()");
                AssertNoLegacyMetaSignature(ctx, defaults.Description,
                    "new ModMetaConfig()");

                string[] presetNames = new string[] { "light", "medium", "extreme" };
                for (int index = 0; index < presetNames.Length; index++)
                {
                    string preset = presetNames[index];
                    FrameTuneConfig cfg = Presets.GetPreset(preset);
                    AssertGohFpsMaxMeta(ctx, cfg.Meta, preset + " 预设");
                    AssertNoLegacyMetaSignature(ctx, cfg.Meta.Description,
                        preset + " 预设");

                    string v2Code = Presets.EncodeShareCode(cfg);
                    FrameTuneConfig v2Restored = Presets.DecodeShareCode(v2Code);
                    AssertGohFpsMaxMeta(ctx, v2Restored.Meta,
                        preset + " 的 GOHFT2 往返");
                    ctx.Check(cfg.Equals(v2Restored),
                        preset + " 的 GOHFT2 往返后配置不一致");
                }

                FrameTuneConfig v1Source = Presets.GetPreset("light");
                v1Source.SchemaVersion = 1;
                string v1Code = Presets.EncodeShareCodeV1(v1Source);
                FrameTuneConfig v1Restored = Presets.DecodeShareCode(v1Code);
                AssertGohFpsMaxMeta(ctx, v1Restored.Meta, "GOHFT1 往返");
                ctx.Check(v1Source.Equals(v1Restored),
                    "GOHFT1 往返后新版默认元信息未无损保留");
            });

            ctx.Run("相同预设返回独立副本", delegate
            {
                FrameTuneConfig first = Presets.GetPreset("extreme");
                first.Grass.GrassDistance = 0;
                first.Env.DisableWind = false;
                FrameTuneConfig second = Presets.GetPreset("extreme");
                ctx.AreEqual(200, second.Grass.GrassDistance, "预设副本被污染");
                ctx.Check(second.Env.DisableWind, "预设布尔字段被污染");
                ctx.Check(!ReferenceEquals(first.Meta, second.Meta), "子对象未深拷贝");
            });

            ctx.Run("预设名称大小写与空白宽松", delegate
            {
                FrameTuneConfig cfg = Presets.GetPreset("  LiGhT  ");
                ctx.AreEqual(2200, cfg.Grass.GrassDistance, "大小写/空白处理错误");
                ctx.Throws<ArgumentException>(delegate
                {
                    Presets.GetPreset("nightmare");
                }, "未知预设应被拒绝");
                ctx.Throws<ArgumentException>(delegate
                {
                    Presets.GetPreset(null);
                }, "null 预设应被拒绝");
            });

            ctx.Run("JSON 浮点字段接受整数字面量", delegate
            {
                string text = Presets.CanonicalJsonText(Presets.GetPreset("medium"));
                text = ReplaceOnce(text, "\"haze_push_ratio\":0.85", "\"haze_push_ratio\":0");
                text = ReplaceOnce(text, "\"tree_delete_prob\":0.5", "\"tree_delete_prob\":0");
                text = ReplaceOnce(text, "\"density_scale\":0.3", "\"density_scale\":1");
                FrameTuneConfig cfg = Presets.ImportConfigJson(text);
                ctx.AreEqual(0.0, cfg.Env.HazePushRatio, "整数 0 未转为浮点");
                ctx.AreEqual(0.0, cfg.Vegetation.TreeDeleteProb, "整数 0 未转为浮点");
                ctx.AreEqual(1.0, cfg.Grass.DensityScale, "整数 1 未转为浮点");
                string canonical = Presets.CanonicalJsonText(cfg);
                ctx.Check(canonical.Contains("\"haze_push_ratio\":0.0"),
                    "0.0 应序列化为 0.0 而不是 0");
                ctx.Check(canonical.Contains("\"density_scale\":1.0"),
                    "1.0 应序列化为 1.0");

                string negativeZeroText = ReplaceOnce(
                    Presets.CanonicalJsonText(Presets.GetPreset("light")),
                    "\"haze_push_ratio\":0.6", "\"haze_push_ratio\":-0");
                string negativeZeroCanonical = Presets.CanonicalJsonText(
                    Presets.ImportConfigJson(negativeZeroText));
                ctx.Check(negativeZeroCanonical.Contains("\"haze_push_ratio\":0.0"),
                    "整数 -0 用于浮点字段时应按 Python float(int) 转为正零");
            });

            ctx.Run("JSON 布尔不得冒充整数或浮点", delegate
            {
                string text = Presets.CanonicalJsonText(Presets.GetPreset("medium"));
                string badFloat = ReplaceOnce(
                    text, "\"haze_push_ratio\":0.85", "\"haze_push_ratio\":true");
                ctx.Throws<ConfigValidationException>(delegate
                {
                    Presets.ImportConfigJson(badFloat);
                }, "bool 冒充浮点应被拒绝");
                string badInt = ReplaceOnce(text, "\"dead_mp\":30", "\"dead_mp\":true");
                ctx.Throws<ConfigValidationException>(delegate
                {
                    Presets.ImportConfigJson(badInt);
                }, "bool 冒充整数应被拒绝");
            });

            ctx.Run("缺字段未知字段与越界值被拒绝", delegate
            {
                string original = Presets.CanonicalJsonText(Presets.GetPreset("light"));
                string missing = ReplaceOnce(original, "\"haze_mode\":\"push\",", "");
                ctx.Throws<ConfigValidationException>(delegate
                {
                    Presets.ImportConfigJson(missing);
                }, "缺字段应被拒绝");
                string unknown = ReplaceOnce(original, "\"env\":{", "\"env\":{\"bogus\":1,");
                ctx.Throws<ConfigValidationException>(delegate
                {
                    Presets.ImportConfigJson(unknown);
                }, "未知字段应被拒绝");
                string tooLarge = ReplaceOnce(
                    original, "\"haze_push_ratio\":0.6", "\"haze_push_ratio\":0.99");
                ctx.Throws<ConfigValidationException>(delegate
                {
                    Presets.ImportConfigJson(tooLarge);
                }, "雾比例越界应被拒绝");
                string tooSmall = ReplaceOnce(
                    original, "\"density_scale\":0.6", "\"density_scale\":0.0");
                ctx.Throws<ConfigValidationException>(delegate
                {
                    Presets.ImportConfigJson(tooSmall);
                }, "密度越界应被拒绝");
            });

            ctx.Run("mine 锁定与 Windows 目录名校验", delegate
            {
                string original = Presets.CanonicalJsonText(Presets.GetPreset("light"));
                string mine = ReplaceOnce(original, "\"mine\":9999", "\"mine\":5000");
                ctx.Throws<ConfigValidationException>(delegate
                {
                    Presets.ImportConfigJson(mine);
                }, "mine 被锁定为 9999");
                string[] invalidNames = new string[]
                {
                    "CON", "nul.txt", "../escape", "bad:name", "trail.", " ",
                    "AUX", "LPT9", "COM1", "a<b", "a|b"
                };
                for (int index = 0; index < invalidNames.Length; index++)
                {
                    FrameTuneConfig cfg = Presets.GetPreset("light");
                    cfg.Meta.ModName = invalidNames[index];
                    ctx.Throws<ConfigValidationException>(delegate
                    {
                        ConfigValidator.Validate(cfg);
                    }, "非法目录名应被拒绝：" + invalidNames[index]);
                }
                FrameTuneConfig valid = Presets.GetPreset("light");
                valid.Meta.ModName = "GOH.FrameTune_2";
                ctx.DoesNotThrow(delegate
                {
                    ConfigValidator.Validate(valid);
                }, "合法目录名不应被拒绝");
            });

            ctx.Run("schema_version 必须是精确整数", delegate
            {
                string text = Presets.CanonicalJsonText(Presets.GetPreset("light"));
                string bad = ReplaceOnce(text, "\"schema_version\":2", "\"schema_version\":true");
                ctx.Throws<ConfigValidationException>(delegate
                {
                    Presets.ImportConfigJson(bad);
                }, "bool 冒充 schema_version 应被拒绝");
                string unsupported = ReplaceOnce(
                    text, "\"schema_version\":2", "\"schema_version\":3");
                ctx.Throws<ConfigValidationException>(delegate
                {
                    Presets.ImportConfigJson(unsupported);
                }, "不支持的 schema 应被拒绝");
            });

            ctx.Run("schema_version=1 缺新增字段时补全默认值", delegate
            {
                FrameTuneConfig v1 = Presets.GetPreset("light");
                v1.SchemaVersion = 1;
                string text = Presets.CanonicalJsonText(v1);
                ctx.Check(!text.Contains("install_to_game_mods"),
                    "v1 规范 JSON 不应包含 install_to_game_mods");
                ctx.Check(!text.Contains("disable_wind"),
                    "v1 规范 JSON 不应包含 disable_wind");
                ctx.Check(!text.Contains("disable_rim_light"),
                    "v1 规范 JSON 不应包含 disable_rim_light");
                FrameTuneConfig imported = Presets.ImportConfigJson(text);
                ctx.AreEqual(1, imported.SchemaVersion, "导入 schema 错误");
                ctx.Check(imported.Meta.InstallToGameMods, "install_to_game_mods 默认应为 true");
                ctx.Check(!imported.Env.DisableWind, "disable_wind 默认应为 false");
                ctx.Check(!imported.Env.DisableRimLight, "disable_rim_light 默认应为 false");
                ctx.AreEqual(40, imported.EntityManager.DeadMp, "v1 配置值错误");
            });

            ctx.Run("schema_version=1 可显式携带新增字段", delegate
            {
                FrameTuneConfig v1 = Presets.GetPreset("light");
                v1.SchemaVersion = 1;
                string text = Presets.CanonicalJsonText(v1);
                text = ReplaceOnce(text, "\"meta\":{", "\"meta\":{\"install_to_game_mods\":false,");
                text = ReplaceOnce(text, "\"env\":{",
                    "\"env\":{\"disable_wind\":true,\"disable_rim_light\":true,");
                FrameTuneConfig imported = Presets.ImportConfigJson(text);
                ctx.Check(!imported.Meta.InstallToGameMods, "显式 install_to_game_mods 丢失");
                ctx.Check(imported.Env.DisableWind, "显式 disable_wind 丢失");
                ctx.Check(imported.Env.DisableRimLight, "显式 disable_rim_light 丢失");
            });

            ctx.Run("schema_version=1 仍拒绝未知字段", delegate
            {
                FrameTuneConfig v1 = Presets.GetPreset("light");
                v1.SchemaVersion = 1;
                string text = ReplaceOnce(
                    Presets.CanonicalJsonText(v1), "\"env\":{", "\"env\":{\"bogus\":1,");
                ctx.Throws<ConfigValidationException>(delegate
                {
                    Presets.ImportConfigJson(text);
                }, "v1 未知字段应被拒绝");
            });

            ctx.Run("schema_version=2 缺新增字段被拒绝", delegate
            {
                string text = Presets.CanonicalJsonText(Presets.GetPreset("medium"));
                string missingInstall = ReplaceOnce(
                    text, "\"install_to_game_mods\":true,", "");
                ctx.Throws<ConfigValidationException>(delegate
                {
                    Presets.ImportConfigJson(missingInstall);
                }, "v2 缺 install_to_game_mods 应被拒绝");
                string missingWind = ReplaceOnce(text, "\"disable_wind\":false,", "");
                ctx.Throws<ConfigValidationException>(delegate
                {
                    Presets.ImportConfigJson(missingWind);
                }, "v2 缺 disable_wind 应被拒绝");
                string missingRim = ReplaceOnce(text, "\"disable_rim_light\":false,", "");
                ctx.Throws<ConfigValidationException>(delegate
                {
                    Presets.ImportConfigJson(missingRim);
                }, "v2 缺 disable_rim_light 应被拒绝");
            });

            ctx.Run("规范 JSON 键升序紧凑且浮点格式稳定", delegate
            {
                string text = Presets.CanonicalJsonText(Presets.GetPreset("medium"));
                ctx.Check(text.StartsWith("{\"entity_manager\":", StringComparison.Ordinal),
                    "规范 JSON 应把 entity_manager 放在首位");
                string[] orderedKeys = new string[]
                {
                    "\"entity_manager\":", "\"env\":", "\"fx_manager\":", "\"grass\":",
                    "\"lod\":", "\"meta\":", "\"schema_version\":", "\"vegetation\":"
                };
                int previous = -1;
                for (int index = 0; index < orderedKeys.Length; index++)
                {
                    int position = text.IndexOf(orderedKeys[index], StringComparison.Ordinal);
                    ctx.Check(position > previous,
                        "规范 JSON 键顺序错误：" + orderedKeys[index]);
                    previous = position;
                }
                ctx.Check(!text.Contains(": "), "规范 JSON 不得包含键值空格");
                ctx.Check(!text.Contains(", "), "规范 JSON 不得包含逗号空格");
                ctx.Check(text.Contains("\"haze_push_ratio\":0.85"), "0.85 浮点格式错误");
                ctx.Check(text.Contains("\"density_scale\":0.3"), "0.3 浮点格式错误");
                ctx.Check(text.Contains("\"tree_delete_prob\":0.5"), "0.5 浮点格式错误");
                string pretty = Presets.ExportConfigJson(Presets.GetPreset("medium"));
                ctx.Check(pretty.StartsWith("{\n  \"entity_manager\": {\n", StringComparison.Ordinal),
                    "导出 JSON 缩进错误");
                ctx.Check(pretty.EndsWith("\n", StringComparison.Ordinal),
                    "导出 JSON 应以换行结尾");
            });

            ctx.Run("导入时拒绝 UTF-8 BOM", delegate
            {
                string text = "\uFEFF" + Presets.CanonicalJsonText(Presets.GetPreset("light"));
                ctx.Throws<ConfigValidationException>(delegate
                {
                    Presets.ImportConfigJson(text);
                }, "配置 JSON BOM 应被拒绝");
            });

            ctx.Run("GOHFT2 分享码往返与 RFC1950 封装", delegate
            {
                FrameTuneConfig cfg = Presets.GetPreset("extreme");
                string code = Presets.EncodeShareCode(cfg);
                ctx.Check(code.StartsWith("GOHFT2:", StringComparison.Ordinal),
                    "默认分享码应为 GOHFT2");
                int dot = code.IndexOf('.', Product.ShareCodePrefixV2.Length);
                ctx.Check(dot > 0, "分享码缺少校验分隔符");
                string encoded = code.Substring(Product.ShareCodePrefixV2.Length,
                    dot - Product.ShareCodePrefixV2.Length);
                string digest = code.Substring(dot + 1);
                ctx.AreEqual(8, digest.Length, "校验段长度错误");
                byte[] compressed = Base64UrlDecode(encoded);
                ctx.AreEqual(0x78, compressed[0], "zlib CMF 应为 0x78");
                ctx.AreEqual(0x9C, compressed[1], "zlib FLG 应为 0x9C");
                ctx.AreEqual(0, ((compressed[0] << 8) + compressed[1]) % 31,
                    "zlib CMF/FLG 校验失败");
                byte[] payload = ZlibDecompress(compressed);
                uint expectedAdler = ((uint)compressed[compressed.Length - 4] << 24)
                    | ((uint)compressed[compressed.Length - 3] << 16)
                    | ((uint)compressed[compressed.Length - 2] << 8)
                    | compressed[compressed.Length - 1];
                ctx.AreEqual(Adler32(payload), expectedAdler, "Adler-32 尾错误");
                ctx.AreEqual(Sha256Hex(payload).Substring(0, 8), digest,
                    "分享码摘要与载荷不一致");
                ctx.AreEqual(Encoding.UTF8.GetString(Presets.CanonicalJson(cfg)),
                    Encoding.UTF8.GetString(payload), "分享码载荷不是 v2 规范 JSON");
                FrameTuneConfig restored = Presets.DecodeShareCode(code);
                ctx.Check(cfg.Equals(restored), "GOHFT2 往返后配置不一致");
            });

            ctx.Run("GOHFT2 接受省略 Base64 填充", delegate
            {
                string code = Presets.EncodeShareCode(Presets.GetPreset("medium"));
                int dot = code.IndexOf('.', Product.ShareCodePrefixV2.Length);
                string encoded = code.Substring(
                    Product.ShareCodePrefixV2.Length,
                    dot - Product.ShareCodePrefixV2.Length).TrimEnd('=');
                string unpadded = Product.ShareCodePrefixV2 + encoded + code.Substring(dot);
                FrameTuneConfig restored = Presets.DecodeShareCode(unpadded);
                ctx.Check(Presets.GetPreset("medium").Equals(restored),
                    "省略填充的分享码往返失败");
            });

            ctx.Run("Python 生成的 GOHFT1 样本可无损解析", delegate
            {
                FrameTuneConfig cfg = Presets.DecodeShareCode(PythonLightGohft1);
                ctx.AreEqual(1, cfg.SchemaVersion, "GOHFT1 应还原 schema 1");
                ctx.AreEqual(0.6, cfg.Env.HazePushRatio, "GOHFT1 雾比例错误");
                ctx.AreEqual(40, cfg.EntityManager.DeadMp, "GOHFT1 dead_mp 错误");
                ctx.AreEqual(2200, cfg.Grass.GrassDistance, "GOHFT1 草地距离错误");
                ctx.Check(cfg.Meta.InstallToGameMods, "GOHFT1 install 默认值错误");
                ctx.Check(!cfg.Env.DisableWind, "GOHFT1 disable_wind 默认值错误");
                ctx.Check(!cfg.Env.DisableRimLight, "GOHFT1 disable_rim_light 默认值错误");
                byte[] canonical = Presets.CanonicalJson(cfg);
                ctx.AreEqual("6ac4ae46",
                    Sha256Hex(canonical).Substring(0, 8),
                    "GOHFT1 规范 JSON 与 Python 载荷不一致");
                FrameTuneConfig legacyLight = Presets.GetPreset("light");
                ApplyPythonV1LegacyMeta(legacyLight);
                string ourCode = Presets.EncodeShareCodeV1(legacyLight);
                ctx.Check(ourCode.StartsWith(Product.ShareCodePrefixV1, StringComparison.Ordinal),
                    "v1 编码前缀错误");
                ctx.Check(ourCode.EndsWith(".6ac4ae46", StringComparison.Ordinal),
                    "v1 编码摘要应与 Python 一致");
                FrameTuneConfig ourDecoded = Presets.DecodeShareCode(ourCode);
                ctx.Check(cfg.Equals(ourDecoded), "v1 编码往返后配置不一致");
            });

            ctx.Run("medium 的 v1 规范 JSON 与 Python 摘要一致", delegate
            {
                FrameTuneConfig medium = Presets.GetPreset("medium");
                ApplyPythonV1LegacyMeta(medium);
                medium.SchemaVersion = 1;
                byte[] canonical = Presets.CanonicalJson(medium);
                ctx.AreEqual("a9d68cbd",
                    Sha256Hex(canonical).Substring(0, 8),
                    "medium v1 规范 JSON 与 Python 不一致");
                FrameTuneConfig legacyMedium = Presets.GetPreset("medium");
                ApplyPythonV1LegacyMeta(legacyMedium);
                string code = Presets.EncodeShareCodeV1(legacyMedium);
                ctx.Check(code.EndsWith(".a9d68cbd", StringComparison.Ordinal),
                    "medium v1 分享码摘要错误");

                FrameTuneConfig extreme = Presets.GetPreset("extreme");
                ApplyPythonV1LegacyMeta(extreme);
                extreme.SchemaVersion = 1;
                ctx.AreEqual("b1adb173",
                    Sha256Hex(Presets.CanonicalJson(extreme)).Substring(0, 8),
                    "extreme 旧参数 v1 规范 JSON 与 Python 不一致");
            });

            ctx.Run("schema=1 配置编码时仍默认输出 GOHFT2", delegate
            {
                FrameTuneConfig v1 = Presets.GetPreset("light");
                v1.SchemaVersion = 1;
                string code = Presets.EncodeShareCode(v1);
                ctx.Check(code.StartsWith(Product.ShareCodePrefixV2, StringComparison.Ordinal),
                    "EncodeShareCode 应固定输出 GOHFT2");
                FrameTuneConfig decoded = Presets.DecodeShareCode(code);
                ctx.AreEqual(2, decoded.SchemaVersion, "解码结果应为 schema 2");
                ctx.Check(Presets.GetPreset("light").Equals(decoded),
                    "schema 1 配置升级为 v2 后字段应保持等价");
            });

            ctx.Run("篡改校验段或压缩载荷被拒绝", delegate
            {
                FrameTuneConfig cfg = Presets.GetPreset("medium");
                string code = Presets.EncodeShareCode(cfg);
                int dot = code.IndexOf('.', Product.ShareCodePrefixV2.Length);
                string encoded = code.Substring(
                    Product.ShareCodePrefixV2.Length,
                    dot - Product.ShareCodePrefixV2.Length);
                string digest = code.Substring(dot + 1);
                char replacement = digest[0] == '0' ? '1' : '0';
                string badDigest = Product.ShareCodePrefixV2 + encoded + "."
                    + replacement + digest.Substring(1);
                ctx.Throws<FormatException>(delegate
                {
                    Presets.DecodeShareCode(badDigest);
                }, "篡改摘要应被拒绝");

                char[] payloadChars = encoded.ToCharArray();
                int position = 3;
                payloadChars[position] = payloadChars[position] == 'A' ? 'B' : 'A';
                string badPayload = Product.ShareCodePrefixV2
                    + new string(payloadChars) + "." + digest;
                ctx.Throws<FormatException>(delegate
                {
                    Presets.DecodeShareCode(badPayload);
                }, "篡改压缩载荷应被拒绝");
            });

            ctx.Run("畸形分享码全部被拒绝", delegate
            {
                string[] badCodes = new string[]
                {
                    "GOHFT0:abc.00000000",
                    "GOHFT1:abc",
                    "GOHFT1:.00000000",
                    "GOHFT1:abc.xyz",
                    "GOHFT1:%%%%0.00000000",
                    "GOHFT1:bm90LXpsaWI.LOCALHASH",
                    "GOHFT1:abc.00000000.extra",
                    "GOHFT2:"
                };
                for (int index = 0; index < badCodes.Length; index++)
                {
                    ctx.Throws<Exception>(delegate
                    {
                        Presets.DecodeShareCode(badCodes[index]);
                    }, "畸形分享码应被拒绝：" + badCodes[index]);
                }
                ctx.Throws<ArgumentException>(delegate
                {
                    Presets.DecodeShareCode(null);
                }, "null 分享码应被拒绝");
            });

            ctx.Run("分享码版本与载荷 schema 必须一致", delegate
            {
                string v2Text = Presets.CanonicalJsonText(Presets.GetPreset("light"));
                string mismatched = MakeShareCode(
                    Product.ShareCodePrefixV1, Encoding.UTF8.GetBytes(v2Text));
                ctx.Throws<FormatException>(delegate
                {
                    Presets.DecodeShareCode(mismatched);
                }, "GOHFT1 载荷为 schema 2 时应被拒绝");
            });

            ctx.Run("非规范 JSON 载荷被拒绝", delegate
            {
                string text = Presets.CanonicalJsonText(Presets.GetPreset("light"));
                string nonCanonical = ReplaceOnce(text, "\"enabled\":true", "\"enabled\": true");
                string code = MakeShareCode(
                    Product.ShareCodePrefixV2, Encoding.UTF8.GetBytes(nonCanonical));
                ctx.Throws<FormatException>(delegate
                {
                    Presets.DecodeShareCode(code);
                }, "非规范 JSON 载荷应被拒绝");
            });

            ctx.Run("v1 编码拒绝无法表达的新字段", delegate
            {
                ctx.Throws<InvalidOperationException>(delegate
                {
                    Presets.EncodeShareCodeV1(Presets.GetPreset("extreme"));
                }, "extreme 的风/轮廓光无法用 v1 表达");
                FrameTuneConfig light = Presets.GetPreset("light");
                light.Meta.InstallToGameMods = false;
                ctx.Throws<InvalidOperationException>(delegate
                {
                    Presets.EncodeShareCodeV1(light);
                }, "install_to_game_mods=false 无法用 v1 表达");
            });
        }

        /// <summary>断言元信息为 v2.2.2 拍板的 GOH FPS MAX 默认值。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="meta">待检查的元信息。</param>
        /// <param name="label">用于失败定位的来源标签。</param>
        private static void AssertGohFpsMaxMeta(
            TestContext ctx, ModMetaConfig meta, string label)
        {
            ctx.AreEqual("GOH_FPS_MAX", meta.ModName, label + " 的 ModName 错误");
            ctx.AreEqual("GOH FPS MAX", meta.DisplayName,
                label + " 的 DisplayName 错误");
            ctx.AreEqual("Custom FPS and performance optimization mod.",
                meta.Description, label + " 的 Description 错误");
        }

        /// <summary>断言默认描述不含旧版署名或产品名残留。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="description">待检查的描述文本。</param>
        /// <param name="label">用于失败定位的来源标签。</param>
        private static void AssertNoLegacyMetaSignature(
            TestContext ctx, string description, string label)
        {
            string lower = description.ToLowerInvariant();
            ctx.Check(lower.IndexOf("otto", StringComparison.Ordinal) < 0,
                label + " 的描述不得包含 otto");
            ctx.Check(lower.IndexOf("karius", StringComparison.Ordinal) < 0,
                label + " 的描述不得包含 karius");
            ctx.Check(lower.IndexOf("frametune", StringComparison.Ordinal) < 0,
                label + " 的描述不得包含 frametune");
        }

        /// <summary>把配置的元信息设为 Python 黄金基线使用的历史三项值。</summary>
        /// <param name="cfg">待设置的配置。</param>
        private static void ApplyPythonV1LegacyMeta(FrameTuneConfig cfg)
        {
            cfg.Meta.ModName = "GOH_FrameTune";
            cfg.Meta.DisplayName = "GOH FrameTune";
            cfg.Meta.Description =
                "Custom FPS optimization mod generated by GOH FrameTune (by otto karius).";
        }

        /// <summary>把文本中第一次出现的片段替换为新片段。</summary>
        /// <param name="text">原文本。</param>
        /// <param name="oldValue">待替换片段。</param>
        /// <param name="newValue">新片段。</param>
        /// <returns>替换后的文本。</returns>
        private static string ReplaceOnce(string text, string oldValue, string newValue)
        {
            int index = text.IndexOf(oldValue, StringComparison.Ordinal);
            if (index < 0)
            {
                throw new TestFailureException("测试文本缺少片段：" + oldValue);
            }
            return text.Substring(0, index) + newValue
                + text.Substring(index + oldValue.Length);
        }

        /// <summary>构造带摘要的分享码，用于测试解码失败路径。</summary>
        /// <param name="prefix">分享码前缀。</param>
        /// <param name="payload">原始 JSON 字节。</param>
        /// <returns>完整分享码。</returns>
        private static string MakeShareCode(string prefix, byte[] payload)
        {
            string digest = Sha256Hex(payload).Substring(0, 8);
            byte[] compressed = ZlibCompress(payload);
            return prefix + Convert.ToBase64String(compressed)
                .Replace('+', '-').Replace('/', '_') + "." + digest;
        }

        /// <summary>按 RFC 1950 封装测试用 zlib 数据。</summary>
        /// <param name="payload">原始字节。</param>
        /// <returns>zlib 字节。</returns>
        private static byte[] ZlibCompress(byte[] payload)
        {
            using (MemoryStream output = new MemoryStream())
            {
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

        /// <summary>解压测试用 zlib 数据。</summary>
        /// <param name="data">zlib 字节。</param>
        /// <returns>解压后的载荷。</returns>
        private static byte[] ZlibDecompress(byte[] data)
        {
            using (MemoryStream input = new MemoryStream(
                data, 2, data.Length - 6, false))
            using (DeflateStream deflate = new DeflateStream(
                input, CompressionMode.Decompress))
            using (MemoryStream output = new MemoryStream())
            {
                byte[] buffer = new byte[8192];
                int read;
                while ((read = deflate.Read(buffer, 0, buffer.Length)) > 0)
                {
                    output.Write(buffer, 0, read);
                }
                return output.ToArray();
            }
        }

        /// <summary>解码 Base64URL 文本。</summary>
        /// <param name="encoded">Base64URL 文本。</param>
        /// <returns>解码后的字节。</returns>
        private static byte[] Base64UrlDecode(string encoded)
        {
            string standard = encoded.Replace('-', '+').Replace('_', '/');
            int remainder = standard.Length % 4;
            if (remainder != 0)
            {
                standard = standard + new string('=', 4 - remainder);
            }
            return Convert.FromBase64String(standard);
        }

        /// <summary>计算 RFC 1950 的 Adler-32。</summary>
        /// <param name="data">待计算字节。</param>
        /// <returns>32 位校验值。</returns>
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

        /// <summary>计算小写 SHA-256 十六进制。</summary>
        /// <param name="data">待计算字节。</param>
        /// <returns>64 位十六进制文本。</returns>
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
    }
}
