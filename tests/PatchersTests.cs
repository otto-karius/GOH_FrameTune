using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using GohFrameTune.Core;
using GohFrameTune.Core.Patchers;

namespace GohFrameTune.Tests
{
    /// <summary>M1~M6 补丁器、风/轮廓光与真实 gamelogic.pak 集成测试。</summary>
    internal static class PatchersTests
    {
        private const string LightTreeHash =
            "5292396c19a0f3689df41b2dc194ffacb5dba376deb8222e22fb4a34872283ea";
        private const string MediumTreeHash =
            "bb3199be3999df3c8892a60924da966f04a54b8e5eb756928312be708e126d67";
        private const string LightNonEnvHash =
            "18d38a8550390e7d859970a8cf47f082f66111dab8e38f1b369bbce97dec71e1";
        private const string MediumNonEnvHash =
            "2d698a41041d086e0c75ddffb39c05c2f17eb40bddd50d2fe3dd41a3236aed82";
        private const string ExtremeNonEnvHash =
            "84d361efcd1345d60ce77acc2ae8aa2840df63628e84131c8404c655236b8d3b";

        private const string IntroPath =
            "set/environment/dynamic_campaign/autumn/clear/evening_1.set";

        /// <summary>运行全部补丁器测试。</summary>
        /// <param name="ctx">测试上下文。</param>
        public static void RunAll(TestContext ctx)
        {
            RunEnvTests(ctx);
            RunVegetationTests(ctx);
            RunEntityTests(ctx);
            RunFxTests(ctx);
            RunGrassLodTests(ctx);
            RunRealPakTests(ctx);
        }

        /// <summary>编码 UTF-8 测试文本。</summary>
        /// <param name="text">文本。</param>
        /// <returns>UTF-8 字节。</returns>
        private static byte[] Encode(string text)
        {
            return new UTF8Encoding(false).GetBytes(text);
        }

        /// <summary>解码 UTF-8 测试文本。</summary>
        /// <param name="data">字节。</param>
        /// <returns>文本。</returns>
        private static string Decode(byte[] data)
        {
            return new UTF8Encoding(false, true).GetString(data);
        }

        /// <summary>计算小写 SHA-256。</summary>
        /// <param name="data">字节。</param>
        /// <returns>64 位十六进制。</returns>
        private static string Sha256Hex(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] digest = sha.ComputeHash(data);
                return Hex(digest);
            }
        }

        /// <summary>把字节数组转为小写十六进制。</summary>
        /// <param name="data">字节。</param>
        /// <returns>十六进制文本。</returns>
        private static string Hex(byte[] data)
        {
            StringBuilder builder = new StringBuilder(data.Length * 2);
            for (int index = 0; index < data.Length; index++)
            {
                builder.Append(data[index].ToString("x2", CultureInfo.InvariantCulture));
            }
            return builder.ToString();
        }

        /// <summary>按路径与文件哈希计算聚合树哈希，可排除环境目录。</summary>
        /// <param name="files">资源路径到字节的映射。</param>
        /// <param name="nonEnvOnly">是否只统计非环境文件。</param>
        /// <returns>聚合树哈希。</returns>
        private static string HashTree(
            IDictionary<string, byte[]> files, bool nonEnvOnly)
        {
            List<string> keys = new List<string>(files.Keys);
            keys.Sort(StringComparer.Ordinal);
            using (MemoryStream buffer = new MemoryStream())
            using (SHA256 sha = SHA256.Create())
            {
                for (int index = 0; index < keys.Count; index++)
                {
                    string key = keys[index];
                    if (nonEnvOnly
                        && key.StartsWith("resource/set/environment/",
                            StringComparison.Ordinal))
                    {
                        continue;
                    }
                    byte[] path = Encoding.UTF8.GetBytes(key);
                    buffer.Write(path, 0, path.Length);
                    buffer.WriteByte(0);
                    string fileHash = Hex(sha.ComputeHash(files[key]));
                    byte[] hashBytes = Encoding.ASCII.GetBytes(fileHash);
                    buffer.Write(hashBytes, 0, hashBytes.Length);
                    buffer.WriteByte(10);
                }
                return Hex(sha.ComputeHash(buffer.ToArray()));
            }
        }

        /// <summary>按首个参数查找实体组或特效组。</summary>
        /// <param name="parent">父节点。</param>
        /// <param name="name">组名称。</param>
        /// <returns>匹配节点。</returns>
        private static GemNode FindGroup(GemNode parent, string name)
        {
            List<GemNode> groups = parent.ChildrenNamed("group");
            for (int index = 0; index < groups.Count; index++)
            {
                if (groups[index].Args.Count > 0
                    && string.Equals(PatchUtils.TokenValue(groups[index].Args[0]),
                        name, StringComparison.Ordinal))
                {
                    return groups[index];
                }
            }
            return null;
        }

        /// <summary>断言文本不含独立的 LF（所有换行必须为 CRLF）。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="text">待检查文本。</param>
        /// <param name="message">失败说明。</param>
        private static void CheckCrlfOnly(TestContext ctx, string text, string message)
        {
            for (int index = 0; index < text.Length; index++)
            {
                if (text[index] == '\n' && (index == 0 || text[index - 1] != '\r'))
                {
                    throw new TestFailureException(
                        message + "（第 " + index.ToString(CultureInfo.InvariantCulture)
                        + " 个字符处出现孤立 LF）");
                }
            }
        }

        /// <summary>运行 M1 环境补丁器合成测试。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunEnvTests(TestContext ctx)
        {
            ctx.Run("环境路径 14 项排除与西线 WIP 开关", delegate
            {
                string[] exact = new string[]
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
                ctx.AreEqual(14, EnvPatcher.ExcludedEnvFiles.Count, "强制排除项数量错误");
                EnvConfig withWip = new EnvConfig();
                withWip.IncludeWestWip = true;
                for (int index = 0; index < exact.Length; index++)
                {
                    ctx.Check(!EnvPatcher.ShouldPatchEnvPath(exact[index], withWip),
                        "排除路径仍被处理：" + exact[index]);
                }
                ctx.Check(EnvPatcher.ShouldPatchEnvPath(
                    "set/environment/dynamic_campaign/day_1.set", withWip),
                    "普通环境文件应被处理");
                ctx.Check(!EnvPatcher.ShouldPatchEnvPath(
                    "set/environment/goh/west/wip/specular/day_1.set", new EnvConfig()),
                    "默认应排除西线 WIP");
                ctx.Check(EnvPatcher.ShouldPatchEnvPath(
                    "set/environment/goh/west/wip/summer/day_1.set", withWip),
                    "开启后应包含西线 WIP");
                ctx.Check(!EnvPatcher.ShouldPatchEnvPath(
                    "set/environment/foo.inc", withWip), "非 .set 文件不应处理");
            });

            ctx.Run("雾平移使用银行家舍入且负起点保持顺序", delegate
            {
                string text = "{environment\r\n\t{haze\r\n\t\t{enable}\r\n"
                    + "\t\t{start 0}\r\n\t\t{end 5}\r\n\t}\r\n}\r\n";
                EnvConfig cfg = new EnvConfig();
                cfg.HazeMode = "push";
                cfg.HazePushRatio = 0.5;
                string output = Decode(EnvPatcher.PatchEnvFile(Encode(text), cfg));
                GemNode haze = GemParser.Parse(output).Child("environment").Child("haze");
                ctx.AreEqual(2, PatchUtils.NodeInteger(haze.Child("start")),
                    "2.5 应银行家舍入为 2");
                ctx.AreEqual(7, PatchUtils.NodeInteger(haze.Child("end")),
                    "雾区间终点错误");

                string negative = "{environment\r\n\t{haze\r\n\t\t{enable}\r\n"
                    + "\t\t{start -3000}\r\n\t\t{end 6000}\r\n\t}\r\n}\r\n";
                EnvConfig negativeCfg = new EnvConfig();
                negativeCfg.HazeMode = "push";
                negativeCfg.HazePushRatio = 0.60;
                string negativeOutput = Decode(
                    EnvPatcher.PatchEnvFile(Encode(negative), negativeCfg));
                GemNode negativeHaze = GemParser.Parse(negativeOutput)
                    .Child("environment").Child("haze");
                ctx.AreEqual(2400, PatchUtils.NodeInteger(negativeHaze.Child("start")),
                    "负起点平移错误");
                ctx.AreEqual(11400, PatchUtils.NodeInteger(negativeHaze.Child("end")),
                    "负起点终点错误");
            });

            ctx.Run("雾 disable 只删除 enable 整行", delegate
            {
                string text = "{environment\r\n\t{haze\r\n\t\t{enable}\r\n"
                    + "\t\t{start 0}\r\n\t\t{end 5}\r\n\t}\r\n}\r\n";
                EnvConfig cfg = new EnvConfig();
                cfg.HazeMode = "disable";
                string output = Decode(EnvPatcher.PatchEnvFile(Encode(text), cfg));
                ctx.Check(!output.Contains("{enable}"), "enable 行未被删除");
                ctx.Check(output.Contains("{haze"), "haze 块不应被整体删除");
                ctx.Check(output.Contains("{start 0}"), "start 行不应被删除");
            });

            ctx.Run("六项后期开关整行删除并保留块", delegate
            {
                string text = "{environment\r\n"
                    + "\t{dof\r\n\t\t{enable}\r\n\t\t{\"Scenario Settings\"\r\n"
                    + "\t\t\t{enable}\r\n\t\t}\r\n\t}\r\n"
                    + "\t{light\r\n\t\t{camera_lens_effetcs\r\n"
                    + "\t\t\t{light_scattering\r\n\t\t\t\t{enable}\r\n\t\t\t}\r\n"
                    + "\t\t\t{lens_dirt\r\n\t\t\t\t{enable}\r\n\t\t\t}\r\n"
                    + "\t\t\t{screen_brightening\r\n\t\t\t\t{enable}\r\n\t\t\t}\r\n"
                    + "\t\t}\r\n\t\t{color_correction\r\n"
                    + "\t\t\t{color_shading\r\n\t\t\t\t{enable}\r\n\t\t\t}\r\n"
                    + "\t\t}\r\n\t}\r\n"
                    + "\t{glow\r\n\t\t{enable}\r\n\t}\r\n"
                    + "}\r\n";
                EnvConfig cfg = new EnvConfig();
                cfg.DisableDof = true;
                cfg.DisableLightScattering = true;
                cfg.DisableLensDirt = true;
                cfg.DisableScreenBrightening = true;
                cfg.DisableColorShading = true;
                cfg.DisableGlow = true;
                string output = Decode(EnvPatcher.PatchEnvFile(Encode(text), cfg));
                ctx.Check(!output.Contains("{enable}"), "后期 enable 行未被完全删除");
                ctx.Check(output.Contains("{dof"), "dof 块不应被整体删除");
                ctx.Check(output.Contains("{glow"), "glow 块不应被整体删除");
            });

            ctx.Run("雨雪特效独立删除且保留声音", delegate
            {
                string text = "{environment\r\n\t{weather\r\n"
                    + "\t\t{sound \"ambient\"}\r\n\t\t{fx \"rain\"}\r\n"
                    + "\t\t{fx \"snow\"}\r\n\t}\r\n}\r\n";
                EnvConfig rain = new EnvConfig();
                rain.DisableRainFx = true;
                string rainOutput = Decode(EnvPatcher.PatchEnvFile(Encode(text), rain));
                ctx.Check(!rainOutput.Contains("{fx \"rain\"}"), "雨特效未删除");
                ctx.Check(rainOutput.Contains("{fx \"snow\"}"), "雪特效不应被删除");
                ctx.Check(rainOutput.Contains("{sound \"ambient\"}"), "声音节点不应被删除");

                EnvConfig snow = new EnvConfig();
                snow.DisableSnowFx = true;
                string snowOutput = Decode(EnvPatcher.PatchEnvFile(Encode(text), snow));
                ctx.Check(snowOutput.Contains("{fx \"rain\"}"), "雨特效不应被删除");
                ctx.Check(!snowOutput.Contains("{fx \"snow\"}"), "雪特效未删除");
                ctx.Check(snowOutput.Contains("{sound \"ambient\"}"), "声音节点不应被删除");
            });

            ctx.Run("水面缩放保留四位且无浮点尾数", delegate
            {
                string text = "{environment\r\n\t{ocean_wave_works\r\n"
                    + "\t\t{sea_settings\r\n\t\t\t{waves\r\n"
                    + "\t\t\t\t{wave_amplitude 0.17}\r\n\t\t\t}\r\n"
                    + "\t\t}\r\n\t}\r\n}\r\n";
                EnvConfig cfg = new EnvConfig();
                cfg.OceanMode = "calm";
                string output = Decode(EnvPatcher.PatchEnvFile(Encode(text), cfg));
                ctx.Check(output.Contains("{wave_amplitude 0.0255}"),
                    "0.17*0.15 应格式化为 0.0255");
                ctx.Check(!output.Contains("0.025500000000000002"),
                    "不应出现浮点尾数");
            });

            ctx.Run("风与轮廓光置零并保持零 No-Op", delegate
            {
                string text = "{environment\r\n\t{wind\r\n"
                    + "\t\t{direction 0 0 0}\r\n\t\t{main_strength 0.06}\r\n"
                    + "\t\t{detail_strength 1.2}\r\n"
                    + "\t\t{height_amplification 1.3}\r\n\t}\r\n"
                    + "\t{light\r\n\t\t{rim_light\r\n"
                    + "\t\t\t{color 0xff000000}\r\n\t\t\t{strength 0.1}\r\n"
                    + "\t\t}\r\n\t}\r\n}\r\n";
                EnvConfig cfg = new EnvConfig();
                cfg.DisableWind = true;
                cfg.DisableRimLight = true;
                byte[] first = EnvPatcher.PatchEnvFile(Encode(text), cfg);
                string output = Decode(first);
                GemNode environment = GemParser.Parse(output).Child("environment");
                ctx.AreEqual(0.0, PatchUtils.NodeNumber(environment.Child("wind")
                    .Child("main_strength")), "main_strength 未置零");
                ctx.AreEqual(0.0, PatchUtils.NodeNumber(environment.Child("wind")
                    .Child("detail_strength")), "detail_strength 未置零");
                ctx.AreEqual(1.3, PatchUtils.NodeNumber(environment.Child("wind")
                    .Child("height_amplification")), "height_amplification 不应改变");
                ctx.AreEqual(0.0, PatchUtils.NodeNumber(environment.Child("light")
                    .Child("rim_light").Child("strength")), "轮廓光强度未置零");
                byte[] second = EnvPatcher.PatchEnvFile(first, cfg);
                ctx.AreEqual(first, second, "已置零的输入应保持零 No-Op");
            });

            ctx.Run("环境模块禁用或无命中时逐字节透传", delegate
            {
                string text = "{environment\r\n\t{haze\r\n\t\t{enable}\r\n"
                    + "\t\t{start 0}\r\n\t\t{end 5}\r\n\t}\r\n}\r\n";
                EnvConfig disabled = new EnvConfig();
                disabled.Enabled = false;
                ctx.AreEqual(Encode(text), EnvPatcher.PatchEnvFile(Encode(text), disabled),
                    "禁用环境模块时必须原样返回");
                EnvConfig vanilla = new EnvConfig();
                ctx.AreEqual(Encode(text), EnvPatcher.PatchEnvFile(Encode(text), vanilla),
                    "vanilla 配置不应产生任何字节变化");

                string zeroWind = "{environment\r\n\t{wind\r\n"
                    + "\t\t{main_strength 0}\r\n\t\t{detail_strength 0}\r\n\t}\r\n"
                    + "\t{light\r\n\t\t{rim_light\r\n\t\t\t{strength 0}\r\n"
                    + "\t\t}\r\n\t}\r\n}\r\n";
                EnvConfig zeroCfg = new EnvConfig();
                zeroCfg.DisableWind = true;
                zeroCfg.DisableRimLight = true;
                ctx.AreEqual(Encode(zeroWind),
                    EnvPatcher.PatchEnvFile(Encode(zeroWind), zeroCfg),
                    "零值风与轮廓光不应产生字节变化");
            });
        }

        /// <summary>运行 M3 植被补丁器合成测试。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunVegetationTests(TestContext ctx)
        {
            ctx.Run("植被追加块结构、错峰参数与 CRLF 幂等", delegate
            {
                string text = "{\"base\"\r\n\t{on spawn\r\n\t}\r\n}\r\n";
                VegetationConfig cfg = new VegetationConfig();
                cfg.Enabled = true;
                cfg.TreeDeleteProb = 0.4;
                cfg.DelayMode = "staggered";
                byte[] first = VegetationPatcher.PatchVegetationFile(Encode(text), cfg);
                string output = Decode(first);
                ctx.Check(output.Contains("fps_thin_checked"), "缺少幂等锁标记");
                ctx.Check(output.Contains("; 树木按概率稀疏，锁防止重复判定。"),
                    "缺少中文注释");
                ctx.Check(output.Contains("{delay 0.25 0.2\r\n"),
                    "缺少错峰延迟参数");
                ctx.Check(output.Contains("{if rand 0.4 {delete}}"),
                    "缺少概率判定");
                ctx.Check(output.Contains("{tags add \"fps_thin_checked\"}\r\n"),
                    "锁标记块结构错误");
                ctx.Check(!output.Contains("{{delay"), "delay 块存在重复花括号");
                CheckCrlfOnly(ctx, output, "植被追加必须保持 CRLF");
                byte[] second = VegetationPatcher.PatchVegetationFile(first, cfg);
                ctx.AreEqual(first, second, "植被追加必须幂等");
            });

            ctx.Run("植被固定延迟模式与零概率跳过", delegate
            {
                string text = "{\"base\"\r\n\t{on spawn\r\n\t}\r\n}\r\n";
                VegetationConfig fixedCfg = new VegetationConfig();
                fixedCfg.Enabled = true;
                fixedCfg.BushDeleteProb = 0.2;
                fixedCfg.DelayMode = "fixed_v3";
                string output = Decode(
                    VegetationPatcher.PatchVegetationFile(Encode(text), fixedCfg));
                ctx.Check(output.Contains("{delay 0.01\r\n"), "固定模式延迟错误");
                ctx.Check(!output.Contains("{delay 0.25 0.2"), "固定模式不得使用错峰参数");
                ctx.Check(!output.Contains("\"tree\""), "零概率目标不应追加");

                VegetationConfig inactive = new VegetationConfig();
                inactive.Enabled = false;
                ctx.AreEqual(Encode(text),
                    VegetationPatcher.PatchVegetationFile(Encode(text), inactive),
                    "未启用植被模块时应原样返回");
            });
        }

        /// <summary>构造包含全部实体组的测试 GEM。</summary>
        /// <returns>完整 entitymanager 文本。</returns>
        private static string BuildEntityManager()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("{entitymanager\r\n");
            string[] names = new string[]
            {
                "dead", "broken", "piece", "piece_large", "piece_medium",
                "piece_small", "stuff", "equip", "shellhole", "mine"
            };
            for (int index = 0; index < names.Length; index++)
            {
                builder.Append("\t{group \"" + names[index] + "\" stuff\r\n");
                builder.Append("\t\t(mod \"mp\" {limit 1})\r\n");
                builder.Append("\t\t(mod not \"mp\" {limit 2})\r\n");
                builder.Append("\t\t{remove dissolve}\r\n");
                builder.Append("\t}\r\n");
            }
            builder.Append("\t{group \"shell_auto\" stuff\r\n");
            builder.Append("\t\t{limit 50}\r\n\t\t{remove dissolve}\r\n\t}\r\n");
            builder.Append("\t{group \"shell\" stuff\r\n");
            builder.Append("\t\t{limit 50}\r\n\t\t{remove dissolve}\r\n\t}\r\n");
            builder.Append("}\r\n");
            return builder.ToString();
        }

        /// <summary>运行 M2 实体管理器合成测试。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunEntityTests(TestContext ctx)
        {
            ctx.Run("实体组上限、mine 硬锁与 instant 改写", delegate
            {
                string text = BuildEntityManager();
                EntityManagerConfig cfg = Presets.GetPreset("light").EntityManager;
                string output = Decode(
                    EntityManagerPatcher.PatchEntityManagerFile(Encode(text), cfg));
                ctx.Check(!output.Contains("{limit 1}"), "旧 MP limit 未更新");
                ctx.Check(!output.Contains("{limit 2}"), "旧 SP limit 未更新");
                ctx.Check(output.Contains("{remove instant}"), "instant 移除未生效");
                GemNode manager = GemParser.Parse(output).Child("entitymanager");
                GemNode mine = FindGroup(manager, "mine");
                ctx.Check(mine != null, "缺少 mine 组");
                List<GemNode> mods = mine.ChildrenNamed("mod");
                ctx.AreEqual(2, mods.Count, "mine 组 mod 数量错误");
                for (int index = 0; index < mods.Count; index++)
                {
                    ctx.AreEqual(9999,
                        PatchUtils.NodeInteger(mods[index].Child("limit")),
                        "mine 必须锁定为 9999");
                }
                GemNode pieceSmall = FindGroup(manager, "piece_small");
                ctx.AreEqual(25,
                    PatchUtils.NodeInteger(pieceSmall.Child("mod").Child("limit")),
                    "piece_small MP 上限错误");
                GemNode shellAuto = FindGroup(manager, "shell_auto");
                ctx.AreEqual(20, PatchUtils.NodeInteger(shellAuto.Child("limit")),
                    "shell_auto 上限错误");
            });

            ctx.Run("实体模块禁用时逐字节透传", delegate
            {
                string text = BuildEntityManager();
                EntityManagerConfig cfg = Presets.GetPreset("light").EntityManager;
                cfg.Enabled = false;
                ctx.AreEqual(Encode(text),
                    EntityManagerPatcher.PatchEntityManagerFile(Encode(text), cfg),
                    "禁用实体模块时必须原样返回");
            });
        }

        /// <summary>运行 M6 特效管理器合成测试。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunFxTests(TestContext ctx)
        {
            ctx.Run("fxmanager 更新 tracks_big 计数与时长", delegate
            {
                string text = "{fxmanager\r\n\t{group\r\n"
                    + "\t\t{fx \"other\"}\r\n\t\t{countLimit 1}\r\n\t}\r\n"
                    + "\t{group\r\n\t\t{fx \"tracks_big\"}\r\n"
                    + "\t\t{countLimit 1000}\r\n\t\t{timeLimit 30}\r\n"
                    + "\t}\r\n}\r\n";
                FxManagerConfig cfg = Presets.GetPreset("extreme").FxManager;
                string output = Decode(
                    FxManagerPatcher.PatchFxManagerFile(Encode(text), cfg));
                ctx.Check(output.Contains("{countLimit 120}"), "tracks_big 计数未更新");
                ctx.Check(output.Contains("{timeLimit 8}"), "tracks_big 时长未更新");
                ctx.Check(output.Contains("{countLimit 1}"), "其他分组不应被修改");

                cfg.Enabled = false;
                ctx.AreEqual(Encode(text),
                    FxManagerPatcher.PatchFxManagerFile(Encode(text), cfg),
                    "禁用特效模块时必须原样返回");
            });
        }

        /// <summary>构造包含锁定类与安全类的测试 LOD 文本。</summary>
        /// <returns>LOD 文本。</returns>
        private static string BuildLodText()
        {
            StringBuilder builder = new StringBuilder();
            for (int index = 0;
                index < LodConfig.LockedCombatLodClasses.Count; index++)
            {
                string name = LodConfig.LockedCombatLodClasses[index];
                int value = (index + 1) * 100;
                builder.Append("{\"" + name + "\"\r\n\t{distance\r\n"
                    + "\t\t(\"scale\" d(" + value.ToString(CultureInfo.InvariantCulture)
                    + ") d2(" + (value + 50).ToString(CultureInfo.InvariantCulture)
                    + "))\r\n\t}\r\n}\r\n");
            }
            for (int index = 0; index < LodConfig.SafeDecorLodClasses.Count; index++)
            {
                string name = LodConfig.SafeDecorLodClasses[index];
                builder.Append("{\"" + name + "\"\r\n\t{distance\r\n"
                    + "\t\t(\"scale\" d(100))\r\n\t}\r\n"
                    + "\t{distance\r\n\t\t(\"scale\" d(105))\r\n\t}\r\n}\r\n");
            }
            return builder.ToString();
        }

        /// <summary>提取指定文本中全部锁定类的源码切片。</summary>
        /// <param name="text">LOD 文本。</param>
        /// <returns>类名到源码切片的映射。</returns>
        private static Dictionary<string, string> LockedSlices(string text)
        {
            GemNode root = GemParser.Parse(text);
            Dictionary<string, GemNode> nodes = PatchUtils.ClassNodes(
                root, LodConfig.LockedCombatLodClasses);
            Dictionary<string, string> slices =
                new Dictionary<string, string>(StringComparer.Ordinal);
            for (int index = 0;
                index < LodConfig.LockedCombatLodClasses.Count; index++)
            {
                string name = LodConfig.LockedCombatLodClasses[index];
                GemNode node = nodes[name];
                slices[name] = text.Substring(node.Start, node.End - node.Start);
            }
            return slices;
        }

        /// <summary>运行 M4/M5 草地与 LOD 合成测试。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunGrassLodTests(TestContext ctx)
        {
            ctx.Run("草地距离同步与 Thinner 只缩不放", delegate
            {
                string text = "{level_of_detail\r\n\t{GrassDistance 4000}\r\n"
                    + "\t{GrassThinnerDepth 2500}\r\n\t{GrassFadeDepth 800}\r\n"
                    + "\t{GrassThinnerDepth 100}\r\n\t{GrassDistance 3000}\r\n"
                    + "\t{GrassDistance 2500}\r\n}\r\n";
                FrameTuneConfig cfg = new FrameTuneConfig();
                cfg.Lod.Enabled = false;
                cfg.Grass.GrassDistance = 1200;
                cfg.Grass.DensityScale = 0.5;
                string output = Decode(
                    GrassLodPatcher.PatchLevelOfDetailInc(Encode(text), cfg));
                ctx.AreEqual(3, CountOccurrences(output, "GrassDistance 1200"),
                    "三处 GrassDistance 应同步为 1200");
                ctx.Check(output.Contains("{GrassThinnerDepth 1200}"),
                    "较高的 Thinner 应缩小到距离");
                ctx.Check(output.Contains("{GrassThinnerDepth 100}"),
                    "较低的 Thinner 不应被放大");
                ctx.Check(output.Contains("{GrassFadeDepth 800}"),
                    "非零距离时 FadeDepth 不应改变");
            });

            ctx.Run("草密度下限与 dummygrass 保护", delegate
            {
                string text = "{\"grass\"\r\n\t{models \"grass\"}\r\n"
                    + "\t{density 0.01}\r\n}\r\n"
                    + "{\"dummy\"\r\n\t{models \"dummygrass\"}\r\n"
                    + "\t{density 1.0}\r\n}\r\n";
                FrameTuneConfig cfg = new FrameTuneConfig();
                cfg.Grass.DensityScale = 0.01;
                string output = Decode(GrassLodPatcher.PatchGrassFile(Encode(text), cfg));
                GemNode root = GemParser.Parse(output);
                ctx.AreEqual(0.01,
                    PatchUtils.NodeNumber(root.Child("grass").Child("density")),
                    "非 dummygrass 密度应保持下限 0.01");
                ctx.AreEqual(1.0,
                    PatchUtils.NodeNumber(root.Child("dummy").Child("density")),
                    "dummygrass 密度不应被缩放");
            });

            ctx.Run("安全 LOD 缩放、十步防碰撞与材质注入", delegate
            {
                string text = BuildLodText();
                FrameTuneConfig cfg = new FrameTuneConfig();
                cfg.Grass.Enabled = false;
                cfg.Lod.DecorDistanceScale = 0.25;
                cfg.Lod.StripDecorBumpParallax = true;
                cfg.Lod.StripDecorCastShadow = false;
                string output = Decode(
                    GrassLodPatcher.PatchLevelOfDetailInc(Encode(text), cfg));
                GemNode patched = GemParser.Parse(output);
                for (int index = 0;
                    index < LodConfig.SafeDecorLodClasses.Count; index++)
                {
                    string name = LodConfig.SafeDecorLodClasses[index];
                    List<GemNode> distances = patched.Child(name)
                        .ChildrenNamed("distance");
                    ctx.AreEqual(2, distances.Count, name + " distance 数量错误");
                    List<int> values = new List<int>();
                    for (int distanceIndex = 0;
                        distanceIndex < distances.Count; distanceIndex++)
                    {
                        GemNode number = null;
                        foreach (GemNode node in distances[distanceIndex].Walk())
                        {
                            if (string.Equals(node.Kind, "paren", StringComparison.Ordinal)
                                && string.Equals(node.Key, "d", StringComparison.Ordinal))
                            {
                                number = node;
                                break;
                            }
                        }
                        ctx.Check(number != null, name + " 缺少 d 值");
                        values.Add(PatchUtils.NodeInteger(number));
                    }
                    ctx.AreEqual(100, values[0], name + " 首段应被 100 下限钳制");
                    ctx.AreEqual(110, values[1], name + " 次段应 +10 防碰撞");
                }
                ctx.Check(output.Contains("{NoParallax}"), "缺少 NoParallax");
                ctx.Check(output.Contains("{NoBump}"), "缺少 NoBump");
                ctx.Check(!output.Contains("{NoCastShadow}"), "未开启时不应注入 NoCastShadow");

                Dictionary<string, string> before = LockedSlices(text);
                Dictionary<string, string> after = LockedSlices(output);
                for (int index = 0;
                    index < LodConfig.LockedCombatLodClasses.Count; index++)
                {
                    string name = LodConfig.LockedCombatLodClasses[index];
                    ctx.AreEqual(before[name], after[name],
                        "锁定作战 LOD 发生字节变化：" + name);
                }
            });

            ctx.Run("LOD 缩放为 1 时仅注入 NoCastShadow", delegate
            {
                string text = BuildLodText();
                FrameTuneConfig cfg = new FrameTuneConfig();
                cfg.Grass.Enabled = false;
                cfg.Lod.DecorDistanceScale = 1.0;
                cfg.Lod.StripDecorBumpParallax = false;
                cfg.Lod.StripDecorCastShadow = true;
                string output = Decode(
                    GrassLodPatcher.PatchLevelOfDetailInc(Encode(text), cfg));
                GemNode patched = GemParser.Parse(output);
                GemNode safe = patched.Child(LodConfig.SafeDecorLodClasses[0]);
                GemNode first = safe.ChildrenNamed("distance")[0];
                ctx.Check(first.Child("NoCastShadow") != null, "缺少 NoCastShadow");
                ctx.Check(!output.Contains("{NoParallax}"), "未开启时不应注入 NoParallax");
                ctx.Check(output.Contains("d(100)"), "缩放为 1 时距离不应变化");
                Dictionary<string, string> before = LockedSlices(text);
                Dictionary<string, string> after = LockedSlices(output);
                for (int index = 0;
                    index < LodConfig.LockedCombatLodClasses.Count; index++)
                {
                    string name = LodConfig.LockedCombatLodClasses[index];
                    ctx.AreEqual(before[name], after[name],
                        "锁定作战 LOD 发生字节变化：" + name);
                }
            });
        }

        /// <summary>统计子串出现次数。</summary>
        /// <param name="text">原文本。</param>
        /// <param name="value">子串。</param>
        /// <returns>出现次数。</returns>
        private static int CountOccurrences(string text, string value)
        {
            int count = 0;
            int index = 0;
            while (true)
            {
                int found = text.IndexOf(value, index, StringComparison.Ordinal);
                if (found < 0)
                {
                    return count;
                }
                count++;
                index = found + value.Length;
            }
        }

        /// <summary>定位真实 gamelogic.pak，找不到时返回 null。</summary>
        /// <returns>pak 路径或 null。</returns>
        private static string FindRealPak()
        {
            string configured = Environment.GetEnvironmentVariable("GOH_GAME_DIR");
            if (!string.IsNullOrEmpty(configured))
            {
                try
                {
                    return Path.Combine(
                        PakReader.FindGameDir(configured),
                        "resource", "gamelogic.pak");
                }
                catch (Exception)
                {
                    // 环境变量不可用时继续尝试通用 Steam/注册表定位。
                }
            }
            try
            {
                return Path.Combine(
                    PakReader.FindGameDir(), "resource", "gamelogic.pak");
            }
            catch (Exception)
            {
                // 无法自动定位时返回 null，由调用方优雅跳过。
                return null;
            }
        }

        /// <summary>运行真实 gamelogic.pak 的 M1~M6 集成测试。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunRealPakTests(TestContext ctx)
        {
            string pak = FindRealPak();
            if (pak == null)
            {
                ctx.Skip("缺少真实 gamelogic.pak，跳过 M1~M6 集成测试");
                return;
            }
            using (PakReader reader = new PakReader(pak))
            {
                Dictionary<string, GeneratedModFiles> generated =
                    new Dictionary<string, GeneratedModFiles>(StringComparer.Ordinal);
                generated["light"] = GenerationPipeline.GenerateModFiles(
                    Presets.GetPreset("light"), reader);
                generated["medium"] = GenerationPipeline.GenerateModFiles(
                    Presets.GetPreset("medium"), reader);
                generated["extreme"] = GenerationPipeline.GenerateModFiles(
                    Presets.GetPreset("extreme"), reader);

                ctx.Run("真实 pak：环境计数 524/595 与 71 个西线 WIP", delegate
                {
                    List<string> environment = reader.ListFiles("set/environment");
                    int westWip = 0;
                    for (int index = 0; index < environment.Count; index++)
                    {
                        if (environment[index].StartsWith(
                            "set/environment/goh/west/wip/", StringComparison.Ordinal))
                        {
                            westWip++;
                        }
                    }
                    ctx.AreEqual(71, westWip, "西线 WIP 文件数错误");
                    int[] expected = new int[] { 524, 595, 595 };
                    string[] names = new string[] { "light", "medium", "extreme" };
                    for (int presetIndex = 0; presetIndex < names.Length; presetIndex++)
                    {
                        EnvConfig cfg = Presets.GetPreset(names[presetIndex]).Env;
                        int count = 0;
                        for (int index = 0; index < environment.Count; index++)
                        {
                            if (EnvPatcher.ShouldPatchEnvPath(environment[index], cfg))
                            {
                                count++;
                            }
                        }
                        ctx.AreEqual(expected[presetIndex], count,
                            names[presetIndex] + " 环境文件数错误");
                    }
                });

                ctx.Run("真实 pak：light/medium 与 Python 黄金基线逐字节一致", delegate
                {
                    GeneratedModFiles light = generated["light"];
                    GeneratedModFiles medium = generated["medium"];
                    ctx.AreEqual(532, light.Count, "light 文件数错误");
                    ctx.AreEqual(532, light.Report.ScannedFiles, "light 扫描数错误");
                    ctx.AreEqual(0, light.Report.UnchangedFiles, "light 不应有未变化文件");
                    ctx.AreEqual(2521313, light.Report.TotalBytes, "light 总字节数错误");
                    ctx.AreEqual(LightTreeHash, HashTree(light, false),
                        "light 聚合哈希与 Python 不一致");
                    ctx.AreEqual(LightNonEnvHash, HashTree(light, true),
                        "light 非环境哈希与 Python 不一致");

                    ctx.AreEqual(604, medium.Count, "medium 文件数错误");
                    ctx.AreEqual(604, medium.Report.ScannedFiles, "medium 扫描数错误");
                    ctx.AreEqual(0, medium.Report.UnchangedFiles,
                        "medium 不应有未变化文件");
                    ctx.AreEqual(2864004, medium.Report.TotalBytes,
                        "medium 总字节数错误");
                    ctx.AreEqual(MediumTreeHash, HashTree(medium, false),
                        "medium 聚合哈希与 Python 不一致");
                    ctx.AreEqual(MediumNonEnvHash, HashTree(medium, true),
                        "medium 非环境哈希与 Python 不一致");
                });

                ctx.Run("真实 pak：extreme 非环境输出与 Python 一致", delegate
                {
                    GeneratedModFiles extreme = generated["extreme"];
                    ctx.AreEqual(604, extreme.Count, "extreme 文件数错误");
                    ctx.AreEqual(0, extreme.Report.UnchangedFiles,
                        "extreme 不应有未变化文件");
                    ctx.AreEqual(ExtremeNonEnvHash, HashTree(extreme, true),
                        "extreme 非环境哈希与 Python 不一致");
                    int environment = 0;
                    foreach (string key in extreme.Keys)
                    {
                        if (key.StartsWith("resource/set/environment/",
                            StringComparison.Ordinal))
                        {
                            environment++;
                        }
                    }
                    ctx.AreEqual(595, environment, "extreme 环境文件数错误");
                });

                ctx.Run("真实 pak：计划路径与九个目标文件齐全", delegate
                {
                    List<string> paths = GenerationPipeline.PlanVfsPaths(
                        Presets.GetPreset("medium"), reader);
                    ctx.AreEqual(604, paths.Count, "计划路径数量错误");
                    for (int index = 1; index < paths.Count; index++)
                    {
                        ctx.Check(string.CompareOrdinal(paths[index - 1], paths[index]) < 0,
                            "计划路径未严格升序");
                    }
                    string[] required = new string[]
                    {
                        "resource/set/entitymanager.set",
                        "resource/set/fxmanager.set",
                        "resource/set/interaction_entity/skirmish.inc",
                        "resource/set/level_of_detail.inc",
                        "resource/set/level_of_detail_manual.set",
                        "resource/set/level_of_detail_zoom.set",
                        "resource/set/grass/ostfront.inc",
                        "resource/set/grass/finland.inc",
                        "resource/set/grass/west.inc"
                    };
                    for (int index = 0; index < required.Length; index++)
                    {
                        ctx.Check(paths.Contains(required[index]),
                            "计划路径缺少 " + required[index]);
                    }
                    ctx.Check(paths.Contains("resource/" + IntroPath),
                        "计划路径缺少实战环境样本");
                });

                ctx.Run("真实 pak：环境风与轮廓光置零", delegate
                {
                    FrameTuneConfig extreme = Presets.GetPreset("extreme");
                    byte[] original = reader.ReadBytes(IntroPath);
                    byte[] patched = EnvPatcher.PatchEnvFile(original, extreme.Env);
                    ctx.AreNotEqual(original, patched, "环境补丁应产生字节变化");
                    GemNode environment = GemParser.Parse(Decode(patched))
                        .Child("environment");
                    ctx.AreEqual(0.0, PatchUtils.NodeNumber(environment.Child("wind")
                        .Child("main_strength")), "真实 main_strength 未置零");
                    ctx.AreEqual(0.0, PatchUtils.NodeNumber(environment.Child("wind")
                        .Child("detail_strength")), "真实 detail_strength 未置零");
                    ctx.AreEqual(0.0, PatchUtils.NodeNumber(environment.Child("light")
                        .Child("rim_light").Child("strength")), "真实轮廓光未置零");
                    ctx.AreEqual(patched,
                        generated["extreme"]["resource/" + IntroPath],
                        "单文件环境补丁与管线输出不一致");
                });

                ctx.Run("真实 pak：实体管理器与 mine 硬锁", delegate
                {
                    FrameTuneConfig extreme = Presets.GetPreset("extreme");
                    byte[] original = reader.ReadBytes("set/entitymanager.set");
                    byte[] patched = EntityManagerPatcher.PatchEntityManagerFile(
                        original, extreme.EntityManager);
                    ctx.AreNotEqual(original, patched, "实体管理器应产生字节变化");
                    GemNode manager = GemParser.Parse(Decode(patched))
                        .Child("entitymanager");
                    GemNode mine = FindGroup(manager, "mine");
                    List<GemNode> mods = mine.ChildrenNamed("mod");
                    for (int index = 0; index < mods.Count; index++)
                    {
                        ctx.AreEqual(9999,
                            PatchUtils.NodeInteger(mods[index].Child("limit")),
                            "真实 mine 未锁定 9999");
                    }
                    GemNode pieceSmall = FindGroup(manager, "piece_small");
                    ctx.Check(pieceSmall.Child("remove") != null,
                        "真实 piece_small 缺少 remove");
                    ctx.AreEqual("instant",
                        PatchUtils.TokenValue(pieceSmall.Child("remove").Args[0]),
                        "真实 piece_small 未改为 instant");
                });

                ctx.Run("真实 pak：植被追加幂等且保持 CRLF", delegate
                {
                    FrameTuneConfig medium = Presets.GetPreset("medium");
                    byte[] original = reader.ReadBytes(
                        "set/interaction_entity/skirmish.inc");
                    byte[] patched = VegetationPatcher.PatchVegetationFile(
                        original, medium.Vegetation);
                    ctx.AreNotEqual(original, patched, "植被文件应产生字节变化");
                    string text = Decode(patched);
                    ctx.Check(text.Contains("fps_thin_checked"), "真实植被缺少锁标记");
                    ctx.Check(text.Contains("{delay 0.25 0.2"), "真实植被缺少错峰参数");
                    CheckCrlfOnly(ctx, text, "真实植被追加必须保持 CRLF");
                    ctx.AreEqual(patched,
                        VegetationPatcher.PatchVegetationFile(patched, medium.Vegetation),
                        "真实植被追加必须幂等");
                });

                ctx.Run("真实 pak：草地同步、安全 LOD 缩放与 14 类锁定", delegate
                {
                    FrameTuneConfig extreme = Presets.GetPreset("extreme");
                    byte[] original = reader.ReadBytes("set/level_of_detail.inc");
                    byte[] patched = GrassLodPatcher.PatchLevelOfDetailInc(
                        original, extreme);
                    ctx.AreNotEqual(original, patched, "LOD 文件应产生字节变化");
                    string originalText = Decode(original);
                    string patchedText = Decode(patched);
                    Dictionary<string, string> before = LockedSlices(originalText);
                    Dictionary<string, string> after = LockedSlices(patchedText);
                    for (int index = 0;
                        index < LodConfig.LockedCombatLodClasses.Count; index++)
                    {
                        string name = LodConfig.LockedCombatLodClasses[index];
                        ctx.AreEqual(before[name], after[name],
                            "真实锁定作战 LOD 发生字节变化：" + name);
                    }
                    GemNode root = GemParser.Parse(patchedText);
                    int grassDistances = 0;
                    foreach (GemNode node in root.Walk())
                    {
                        if (string.Equals(node.Key, "GrassDistance",
                            StringComparison.Ordinal))
                        {
                            ctx.AreEqual(200, PatchUtils.NodeInteger(node),
                                "真实 GrassDistance 未同步");
                            grassDistances++;
                        }
                    }
                    ctx.Check(grassDistances > 0, "真实 LOD 未找到 GrassDistance");
                    ctx.Check(patchedText.Contains("{NoParallax}"),
                        "真实 LOD 缺少 NoParallax");
                    ctx.Check(patchedText.Contains("{NoBump}"), "真实 LOD 缺少 NoBump");
                    ctx.Check(patchedText.Contains("{NoCastShadow}"),
                        "真实 LOD 缺少 NoCastShadow");

                    byte[] grassOriginal = reader.ReadBytes("set/grass/ostfront.inc");
                    byte[] grassPatched = GrassLodPatcher.PatchGrassFile(
                        grassOriginal, extreme);
                    ctx.AreNotEqual(grassOriginal, grassPatched,
                        "真实草地应产生字节变化");
                    foreach (GemNode node in GemParser.Parse(Decode(grassPatched)).Walk())
                    {
                        if (string.Equals(node.Key, "density", StringComparison.Ordinal))
                        {
                            ctx.Check(PatchUtils.NodeNumber(node) >= 0.01,
                                "真实草地密度低于 0.01");
                        }
                    }
                });

                ctx.Run("真实 pak：fxmanager tracks_big", delegate
                {
                    FrameTuneConfig extreme = Presets.GetPreset("extreme");
                    byte[] original = reader.ReadBytes("set/fxmanager.set");
                    byte[] patched = FxManagerPatcher.PatchFxManagerFile(
                        original, extreme.FxManager);
                    ctx.AreNotEqual(original, patched, "fxmanager 应产生字节变化");
                    GemNode manager = GemParser.Parse(Decode(patched)).Child("fxmanager");
                    GemNode target = null;
                    List<GemNode> groups = manager.ChildrenNamed("group");
                    for (int groupIndex = 0;
                        groupIndex < groups.Count && target == null; groupIndex++)
                    {
                        List<GemNode> effects = groups[groupIndex].ChildrenNamed("fx");
                        for (int fxIndex = 0; fxIndex < effects.Count; fxIndex++)
                        {
                            if (effects[fxIndex].Args.Count > 0
                                && string.Equals(PatchUtils.TokenValue(
                                    effects[fxIndex].Args[0]), "tracks_big",
                                    StringComparison.Ordinal))
                            {
                                target = groups[groupIndex];
                                break;
                            }
                        }
                    }
                    ctx.Check(target != null, "真实 fxmanager 缺少 tracks_big");
                    ctx.AreEqual(120,
                        PatchUtils.NodeInteger(target.Child("countLimit")),
                        "真实 tracks_big 计数错误");
                    ctx.AreEqual(8,
                        PatchUtils.NodeInteger(target.Child("timeLimit")),
                        "真实 tracks_big 时长错误");
                });

                ctx.Run("真实 pak：PakReader 只读接口与版本探测", delegate
                {
                    List<string> files = reader.ListFiles("set");
                    ctx.Check(files.Contains("set/level_of_detail.inc"),
                        "PakReader 列表缺少 LOD 文件");
                    string text = reader.ReadText("set/level_of_detail.inc");
                    ctx.Check(text.Contains("GrassDistance"),
                        "PakReader 读取 LOD 文本失败");
                    byte[] bytes = reader.ReadBytes("set/level_of_detail.inc");
                    ctx.AreEqual(text.Length > 0, bytes.Length > 0,
                        "PakReader 读取字节失败");
                    string sha = reader.GetSha256();
                    ctx.AreEqual(64, sha.Length, "pak SHA-256 长度错误");
                    ctx.AreEqual(sha, reader.GetSha256(), "pak SHA-256 未缓存");
                    string gameDir = Path.GetDirectoryName(Path.GetDirectoryName(pak));
                    string version = PakReader.DetectGameVersion(gameDir);
                    ctx.Check(version != null, "版本探测失败");
                    ctx.Check(Regex.IsMatch(version, @"^v[0-9]+\.[0-9]+"),
                        "版本格式错误：" + version);

                    PakReader disposable = new PakReader(pak);
                    disposable.Dispose();
                    ctx.Throws<PakFormatException>(delegate
                    {
                        disposable.ReadBytes("set/level_of_detail.inc");
                    }, "Dispose 后读取应抛出明确异常");
                });
            }
        }
    }
}
