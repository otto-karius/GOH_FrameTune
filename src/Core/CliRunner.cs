using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace GohFrameTune.Core
{
    /// <summary>
    /// GOH FrameTune 的标准命令行入口，支持全部 E2 参数、双语输出与稳定 JSON。
    /// </summary>
    public static class CliRunner
    {
        private static readonly HashSet<string> BooleanOptions = BuildBooleanOptions();

        private static readonly HashSet<string> ValueOptions = BuildValueOptions();

        /// <summary>构造全部无参数开关集合。</summary>
        /// <returns>开关名集合。</returns>
        private static HashSet<string> BuildBooleanOptions()
        {
            HashSet<string> options = new HashSet<string>(StringComparer.Ordinal);
            options.Add("--version");
            options.Add("--help");
            options.Add("--install-to-game-mods");
            options.Add("--no-install-to-game-mods");
            options.Add("--dry-run");
            options.Add("--scan-conflicts");
            options.Add("--export-share-code");
            options.Add("--json");
            options.Add("-h");
            options.Add("-v");
            return options;
        }

        /// <summary>构造全部需要参数值的选项集合。</summary>
        /// <returns>选项名集合。</returns>
        private static HashSet<string> BuildValueOptions()
        {
            HashSet<string> options = new HashSet<string>(StringComparer.Ordinal);
            options.Add("--lang");
            options.Add("--preset");
            options.Add("--config");
            options.Add("--share-code");
            options.Add("--game-dir");
            options.Add("--output-dir");
            options.Add("--mod-name");
            options.Add("--display-name");
            options.Add("--description");
            options.Add("--export-config");
            return options;
        }

        /// <summary>使用控制台输出运行命令行并返回退出码。</summary>
        /// <param name="args">命令行参数。</param>
        /// <returns>0 表示成功，2 表示可预期错误。</returns>
        public static int Run(string[] args)
        {
            return Run(args, Console.Out, Console.Error);
        }

        /// <summary>使用注入的标准输出运行命令行，错误也写入同一写入器。</summary>
        /// <param name="args">命令行参数。</param>
        /// <param name="output">输出与错误写入器。</param>
        /// <returns>0 表示成功，2 表示可预期错误。</returns>
        public static int Run(string[] args, TextWriter output)
        {
            return Run(args, output, output);
        }

        /// <summary>
        /// 使用注入的文本写入器运行命令行，便于单元测试零控制台依赖。
        /// </summary>
        /// <param name="args">命令行参数。</param>
        /// <param name="output">标准输出写入器。</param>
        /// <param name="error">标准错误写入器。</param>
        /// <returns>0 表示成功，2 表示可预期错误。</returns>
        public static int Run(string[] args, TextWriter output, TextWriter error)
        {
            if (output == null)
            {
                throw new ArgumentNullException("output");
            }
            if (error == null)
            {
                throw new ArgumentNullException("error");
            }
            string[] safeArgs = args == null ? new string[0] : args;
            Dictionary<string, string> parsed;
            try
            {
                parsed = ParseArguments(safeArgs);
            }
            catch (ArgumentException ex)
            {
                error.WriteLine(Localization.Get(
                    Localization.DefaultLanguage, "cli.error") + ex.Message);
                return 2;
            }
            string language = Localization.DefaultLanguage;
            string requested;
            if (parsed.TryGetValue("--lang", out requested))
            {
                language = Localization.NormalizeLanguage(requested);
            }
            if (parsed.ContainsKey("--version") || parsed.ContainsKey("-v"))
            {
                output.WriteLine(
                    Product.AppName + " " + Product.AppVersion + " — "
                    + Product.AppAuthor);
                return 0;
            }
            if (parsed.ContainsKey("--help") || parsed.ContainsKey("-h"))
            {
                PrintHelp(output, language);
                return 0;
            }
            PakReader reader = null;
            try
            {
                return Execute(parsed, language, output, error, ref reader);
            }
            catch (Exception ex)
            {
                error.WriteLine(
                    Localization.Get(language, "cli.error") + ex.Message);
                return 2;
            }
            finally
            {
                if (reader != null)
                {
                    reader.Dispose();
                }
            }
        }

        /// <summary>
        /// 解析 --key value 与 --key=value 两种形式，拒绝未知选项与缺失值。
        /// </summary>
        /// <param name="args">原始参数。</param>
        /// <returns>选项到值的字典；无参数开关值为空字符串。</returns>
        private static Dictionary<string, string> ParseArguments(string[] args)
        {
            Dictionary<string, string> result =
                new Dictionary<string, string>(StringComparer.Ordinal);
            for (int index = 0; index < args.Length; index++)
            {
                string argument = args[index];
                if (string.IsNullOrEmpty(argument) || argument[0] != '-')
                {
                    throw new ArgumentException("无法识别的参数：" + argument);
                }
                string key = argument;
                string value = null;
                int equals = argument.IndexOf('=');
                if (equals > 0)
                {
                    key = argument.Substring(0, equals);
                    value = argument.Substring(equals + 1);
                }
                if (BooleanOptions.Contains(key))
                {
                    if (value != null)
                    {
                        throw new ArgumentException("选项不接受参数值：" + key);
                    }
                    result[key] = string.Empty;
                    continue;
                }
                if (!ValueOptions.Contains(key))
                {
                    throw new ArgumentException("未知选项：" + key);
                }
                if (value == null)
                {
                    if (index + 1 >= args.Length)
                    {
                        throw new ArgumentException("选项缺少参数值：" + key);
                    }
                    index++;
                    value = args[index];
                }
                result[key] = value;
            }
            if (result.ContainsKey("--install-to-game-mods")
                && result.ContainsKey("--no-install-to-game-mods"))
            {
                throw new ArgumentException(
                    "不能同时指定 --install-to-game-mods 与 --no-install-to-game-mods");
            }
            if (result.ContainsKey("--install-to-game-mods")
                && result.ContainsKey("--output-dir"))
            {
                // 两种目标互斥，显式冲突直接按可预期错误退出，绝不猜测用户意图。
                throw new ArgumentException(Localization.Get(
                    Localization.DefaultLanguage, "cli.install_and_output_conflict"));
            }
            int sources = 0;
            if (result.ContainsKey("--preset"))
            {
                sources++;
            }
            if (result.ContainsKey("--config"))
            {
                sources++;
            }
            if (result.ContainsKey("--share-code"))
            {
                sources++;
            }
            if (sources > 1)
            {
                throw new ArgumentException(
                    "只能从 --preset、--config、--share-code 中选择一个配置来源");
            }
            return result;
        }

        /// <summary>输出完整中英文帮助与全部公开参数。</summary>
        /// <param name="output">标准输出。</param>
        /// <param name="language">输出语言。</param>
        private static void PrintHelp(TextWriter output, string language)
        {
            output.WriteLine(Localization.Get(language, "cli.help.header"));
            output.WriteLine(Localization.Get(language, "cli.usage"));
            output.WriteLine();
            output.WriteLine(Localization.Get(language, "cli.help.options"));
            output.WriteLine(Localization.Get(language, "cli.help.version"));
            output.WriteLine(Localization.Get(language, "cli.help.help"));
            output.WriteLine(Localization.Get(language, "cli.help.lang"));
            output.WriteLine(Localization.Get(language, "cli.help.preset"));
            output.WriteLine(Localization.Get(language, "cli.help.config"));
            output.WriteLine(Localization.Get(language, "cli.help.share_code"));
            output.WriteLine(Localization.Get(language, "cli.help.game_dir"));
            output.WriteLine(Localization.Get(language, "cli.help.output_dir"));
            output.WriteLine(Localization.Get(language, "cli.help.install"));
            output.WriteLine(Localization.Get(language, "cli.help.no_install"));
            output.WriteLine(Localization.Get(language, "cli.help.mod_name"));
            output.WriteLine(Localization.Get(language, "cli.help.display_name"));
            output.WriteLine(Localization.Get(language, "cli.help.description"));
            output.WriteLine(Localization.Get(language, "cli.help.dry_run"));
            output.WriteLine(Localization.Get(language, "cli.help.scan_conflicts"));
            output.WriteLine(Localization.Get(language, "cli.help.export_share_code"));
            output.WriteLine(Localization.Get(language, "cli.help.export_config"));
            output.WriteLine(Localization.Get(language, "cli.help.json"));
        }

        /// <summary>执行配置载入、导出、预演、冲突扫描或发布工作流。</summary>
        /// <param name="args">已解析参数。</param>
        /// <param name="language">输出语言。</param>
        /// <param name="output">标准输出。</param>
        /// <param name="error">标准错误。</param>
        /// <param name="reader">输出参数；成功打开后由调用方释放。</param>
        /// <returns>退出码。</returns>
        private static int Execute(
            Dictionary<string, string> args, string language,
            TextWriter output, TextWriter error, ref PakReader reader)
        {
            FrameTuneConfig cfg = LoadConfiguration(args);
            ApplyOverrides(cfg, args);
            ConfigValidator.Validate(cfg);
            bool exportShare = args.ContainsKey("--export-share-code");
            bool exportConfig = args.ContainsKey("--export-config");
            bool dryRun = args.ContainsKey("--dry-run");
            bool scan = args.ContainsKey("--scan-conflicts");
            bool json = args.ContainsKey("--json");
            string shareCode = Presets.EncodeShareCode(cfg);
            StringBuilder payload = new StringBuilder();
            payload.Append("{\n");
            payload.Append("  \"share_code\": ");
            payload.Append(QuoteJson(shareCode));

            if (exportShare && !json)
            {
                output.WriteLine(shareCode);
            }
            if (exportConfig)
            {
                string exportPath = args["--export-config"];
                if (string.IsNullOrEmpty(exportPath))
                {
                    throw new ArgumentException(
                        Localization.Get(language, "cli.need_export_config"));
                }
                string text = Presets.ExportConfigJson(cfg);
                ManifestService.WriteTextAtomic(exportPath, text);
                payload.Append(",\n  \"exported_config\": ");
                payload.Append(QuoteJson(Path.GetFullPath(exportPath)));
                if (!json)
                {
                    output.WriteLine(
                        Localization.Get(language, "cli.exported_config")
                        + Path.GetFullPath(exportPath));
                }
            }
            bool onlyExport = (exportShare || exportConfig) && !dryRun && !scan;
            if (onlyExport)
            {
                if (json)
                {
                    payload.Append("\n}\n");
                    output.Write(payload.ToString());
                }
                return 0;
            }

            string gameDir;
            string explicitGame = null;
            args.TryGetValue("--game-dir", out explicitGame);
            if (string.IsNullOrEmpty(explicitGame))
            {
                gameDir = PakReader.FindGameDir();
            }
            else
            {
                gameDir = PakReader.FindGameDir(explicitGame);
            }
            reader = new PakReader(Path.Combine(
                gameDir, "resource", "gamelogic.pak"));
            GeneratedModFiles generated = null;
            if (dryRun || scan)
            {
                generated = GenerationPipeline.GenerateModFiles(cfg, reader);
            }
            if (scan)
            {
                List<string> planned = new List<string>(generated.Keys);
                ConflictScanResult conflicts = ConflictScanner.Scan(
                    cfg, reader, gameDir, Path.Combine(gameDir, "mods"),
                    null, planned);
                payload.Append(",\n  \"conflicts\": ");
                payload.Append(BuildConflictJson(conflicts, language));
                if (!json)
                {
                    PrintConflicts(conflicts, language, output);
                }
            }
            if (dryRun)
            {
                string plan = BuildPlanJson(cfg, generated, language);
                payload.Append(",\n  \"plan\": ");
                payload.Append(plan);
                if (json)
                {
                    payload.Append("\n}\n");
                    output.Write(payload.ToString());
                }
                else
                {
                    output.WriteLine(
                        Localization.Get(language, "cli.dry_run.done")
                        + generated.Report.GeneratedFiles.ToString(
                            CultureInfo.InvariantCulture)
                        + Localization.Get(language, "cli.dry_run.files")
                        + generated.Report.TotalBytes.ToString(
                            CultureInfo.InvariantCulture)
                        + Localization.Get(language, "cli.dry_run.bytes"));
                    PrintModuleCounts(cfg, generated, language, output);
                }
                return 0;
            }
            if (scan && !dryRun)
            {
                if (json)
                {
                    payload.Append("\n}\n");
                    output.Write(payload.ToString());
                }
                return 0;
            }

            if (!cfg.Meta.InstallToGameMods
                && string.IsNullOrEmpty(cfg.Meta.OutputDir))
            {
                throw new ArgumentException(
                    Localization.Get(language, "cli.need_output_dir"));
            }
            PublishResult result = AtomicPublisher.Publish(
                cfg, reader, gameDir, null);
            payload.Append(",\n  \"publish\": ");
            payload.Append(BuildPublishJson(result));
            if (json)
            {
                payload.Append("\n}\n");
                output.Write(payload.ToString());
            }
            else
            {
                output.WriteLine(
                    Localization.Get(language, "cli.published")
                    + result.TargetDirectory);
                output.WriteLine(
                    Localization.Get(language, "cli.publish.files")
                    + result.FileCount.ToString(CultureInfo.InvariantCulture));
                output.WriteLine(
                    Localization.Get(language, "cli.publish.hash")
                    + result.TreeSha256);
                output.WriteLine(Localization.Get(
                    language,
                    result.ReplacedExisting
                        ? "cli.publish.replaced" : "cli.publish.first"));
            }
            return 0;
        }

        /// <summary>按互斥来源载入配置，默认 medium 预设。</summary>
        /// <param name="args">已解析参数。</param>
        /// <returns>完整配置。</returns>
        private static FrameTuneConfig LoadConfiguration(
            Dictionary<string, string> args)
        {
            string shareCode;
            if (args.TryGetValue("--share-code", out shareCode))
            {
                return Presets.DecodeShareCode(shareCode);
            }
            string configPath;
            if (args.TryGetValue("--config", out configPath))
            {
                byte[] raw = File.ReadAllBytes(configPath);
                string text = GemParser.DecodeUtf8(raw);
                return Presets.ImportConfigJson(text);
            }
            string preset;
            if (!args.TryGetValue("--preset", out preset)
                || string.IsNullOrEmpty(preset))
            {
                preset = "medium";
            }
            return Presets.GetPreset(preset);
        }

        /// <summary>把命令行覆盖项应用到配置，并校验安装模式组合。</summary>
        /// <param name="cfg">完整配置。</param>
        /// <param name="args">已解析参数。</param>
        private static void ApplyOverrides(
            FrameTuneConfig cfg, Dictionary<string, string> args)
        {
            string value;
            if (args.TryGetValue("--mod-name", out value))
            {
                cfg.Meta.ModName = value;
            }
            if (args.TryGetValue("--display-name", out value))
            {
                cfg.Meta.DisplayName = value;
            }
            if (args.TryGetValue("--description", out value))
            {
                cfg.Meta.Description = value;
            }
            if (args.TryGetValue("--output-dir", out value))
            {
                cfg.Meta.OutputDir = value;
                // 只给 --output-dir 时必须自动切换为自定义导出，避免误写真实游戏 mods。
                if (!args.ContainsKey("--install-to-game-mods"))
                {
                    cfg.Meta.InstallToGameMods = false;
                }
            }
            if (args.ContainsKey("--install-to-game-mods"))
            {
                cfg.Meta.InstallToGameMods = true;
            }
            if (args.ContainsKey("--no-install-to-game-mods"))
            {
                cfg.Meta.InstallToGameMods = false;
            }
        }

        /// <summary>构造 dry-run 计划 JSON 对象文本。</summary>
        /// <param name="cfg">完整配置。</param>
        /// <param name="generated">生成结果。</param>
        /// <param name="language">输出语言。</param>
        /// <returns>JSON 对象文本。</returns>
        private static string BuildPlanJson(
            FrameTuneConfig cfg, GeneratedModFiles generated, string language)
        {
            List<string> paths = new List<string>(generated.Keys);
            paths.Sort(StringComparer.Ordinal);
            StringBuilder builder = new StringBuilder();
            builder.Append("{\n");
            builder.Append("    \"mode\": ");
            builder.Append(QuoteJson(Localization.Get(language, "cli.plan.mode")));
            builder.Append(",\n    \"config\": ");
            builder.Append(QuoteJson(cfg.Meta.ModName));
            builder.Append(",\n    \"generated_files\": ");
            builder.Append(generated.Report.GeneratedFiles.ToString(
                CultureInfo.InvariantCulture));
            builder.Append(",\n    \"scanned_files\": ");
            builder.Append(generated.Report.ScannedFiles.ToString(
                CultureInfo.InvariantCulture));
            builder.Append(",\n    \"unchanged_files\": ");
            builder.Append(generated.Report.UnchangedFiles.ToString(
                CultureInfo.InvariantCulture));
            builder.Append(",\n    \"total_bytes\": ");
            builder.Append(generated.Report.TotalBytes.ToString(
                CultureInfo.InvariantCulture));
            builder.Append(",\n    \"module_counts\": {\n");
            string[] codes = new string[] { "M1", "M2", "M3", "M4", "M5", "M6" };
            for (int index = 0; index < codes.Length; index++)
            {
                if (index > 0)
                {
                    builder.Append(",\n");
                }
                builder.Append("      ");
                builder.Append(QuoteJson(
                    Localization.Get(language, "module." + codes[index] + ".name")));
                builder.Append(": ");
                builder.Append(CountModule(generated, codes[index]).ToString(
                    CultureInfo.InvariantCulture));
            }
            builder.Append("\n    },\n    \"module_counts_by_code\": {\n");
            for (int index = 0; index < codes.Length; index++)
            {
                if (index > 0)
                {
                    builder.Append(",\n");
                }
                builder.Append("      ");
                builder.Append(QuoteJson(codes[index]));
                builder.Append(": ");
                builder.Append(CountModule(generated, codes[index]).ToString(
                    CultureInfo.InvariantCulture));
            }
            builder.Append("\n    },\n    \"paths\": [");
            if (paths.Count == 0)
            {
                builder.Append(']');
            }
            else
            {
                builder.Append('\n');
                for (int index = 0; index < paths.Count; index++)
                {
                    builder.Append("      ");
                    builder.Append(QuoteJson(paths[index]));
                    if (index + 1 < paths.Count)
                    {
                        builder.Append(',');
                    }
                    builder.Append('\n');
                }
                builder.Append("    ]");
            }
            builder.Append("\n  }");
            return builder.ToString();
        }

        /// <summary>统计某模块在生成结果中的文件数。</summary>
        /// <param name="generated">生成结果。</param>
        /// <param name="code">模块代码 M1-M6。</param>
        /// <returns>文件数量。</returns>
        private static int CountModule(GeneratedModFiles generated, string code)
        {
            int count = 0;
            foreach (string key in generated.Keys)
            {
                if (string.Equals(code, "M1", StringComparison.Ordinal)
                    && key.StartsWith(
                        "resource/set/environment/", StringComparison.Ordinal))
                {
                    count++;
                }
                else if (string.Equals(code, "M2", StringComparison.Ordinal)
                    && string.Equals(
                        key, "resource/set/entitymanager.set",
                        StringComparison.Ordinal))
                {
                    count++;
                }
                else if (string.Equals(code, "M3", StringComparison.Ordinal)
                    && string.Equals(
                        key, "resource/set/interaction_entity/skirmish.inc",
                        StringComparison.Ordinal))
                {
                    count++;
                }
                else if (string.Equals(code, "M4", StringComparison.Ordinal)
                    && key.StartsWith(
                        "resource/set/grass/", StringComparison.Ordinal))
                {
                    count++;
                }
                else if (string.Equals(code, "M5", StringComparison.Ordinal)
                    && key.IndexOf(
                        "level_of_detail", StringComparison.Ordinal) >= 0)
                {
                    count++;
                }
                else if (string.Equals(code, "M6", StringComparison.Ordinal)
                    && string.Equals(
                        key, "resource/set/fxmanager.set",
                        StringComparison.Ordinal))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>构造冲突扫描 JSON 对象文本。</summary>
        /// <param name="report">冲突扫描结果。</param>
        /// <param name="language">输出语言。</param>
        /// <returns>JSON 对象文本。</returns>
        private static string BuildConflictJson(
            ConflictScanResult report, string language)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("{\n");
            builder.Append("    \"planned_paths\": ");
            builder.Append(report.PlannedPaths.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\n    \"scanned_mods\": ");
            builder.Append(report.ScannedMods.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\n    \"total_conflicts\": ");
            builder.Append(report.TotalConflicts.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\n    \"warnings\": [");
            if (report.Warnings.Count == 0)
            {
                builder.Append(']');
            }
            else
            {
                builder.Append('\n');
                for (int index = 0; index < report.Warnings.Count; index++)
                {
                    builder.Append("      ");
                    builder.Append(QuoteJson(report.Warnings[index]));
                    if (index + 1 < report.Warnings.Count)
                    {
                        builder.Append(',');
                    }
                    builder.Append('\n');
                }
                builder.Append("    ]");
            }
            builder.Append(",\n    \"conflicts\": [");
            if (report.Conflicts.Count == 0)
            {
                builder.Append(']');
            }
            else
            {
                builder.Append('\n');
                for (int index = 0; index < report.Conflicts.Count; index++)
                {
                    ConflictMod item = report.Conflicts[index];
                    builder.Append("      {\n        \"name\": ");
                    builder.Append(QuoteJson(item.Name));
                    builder.Append(",\n        \"source\": ");
                    builder.Append(QuoteJson(item.Source));
                    builder.Append(",\n        \"directory\": ");
                    builder.Append(QuoteJson(item.Directory));
                    builder.Append(",\n        \"conflict_count\": ");
                    builder.Append(item.ConflictCount.ToString(
                        CultureInfo.InvariantCulture));
                    builder.Append(",\n        \"samples\": [");
                    AppendStringArray(builder, item.SamplePaths);
                    builder.Append("],\n        \"modules\": [");
                    if (item.Modules.Count == 0)
                    {
                        builder.Append(']');
                    }
                    else
                    {
                        builder.Append('\n');
                        for (int moduleIndex = 0;
                            moduleIndex < item.Modules.Count; moduleIndex++)
                        {
                            ConflictModule module = item.Modules[moduleIndex];
                            builder.Append("          {\"code\": ");
                            builder.Append(QuoteJson(module.ModuleCode));
                            builder.Append(", \"name\": ");
                            builder.Append(QuoteJson(Localization.Get(
                                language, "module." + module.ModuleCode + ".name")));
                            builder.Append(", \"count\": ");
                            builder.Append(module.Count.ToString(
                                CultureInfo.InvariantCulture));
                            builder.Append(", \"suggestion\": ");
                            builder.Append(QuoteJson(Localization.Get(
                                language,
                                "module." + module.ModuleCode + ".suggestion")));
                            builder.Append(", \"samples\": [");
                            AppendStringArray(builder, module.SamplePaths);
                            builder.Append("]}");
                            if (moduleIndex + 1 < item.Modules.Count)
                            {
                                builder.Append(',');
                            }
                            builder.Append('\n');
                        }
                        builder.Append("        ]");
                    }
                    builder.Append("\n      }");
                    if (index + 1 < report.Conflicts.Count)
                    {
                        builder.Append(',');
                    }
                    builder.Append('\n');
                }
                builder.Append("    ]");
            }
            builder.Append("\n  }");
            return builder.ToString();
        }

        /// <summary>把字符串列表写成单行 JSON 数组。</summary>
        /// <param name="builder">输出缓冲。</param>
        /// <param name="values">字符串列表。</param>
        private static void AppendStringArray(
            StringBuilder builder, List<string> values)
        {
            for (int index = 0; index < values.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append(", ");
                }
                builder.Append(QuoteJson(values[index]));
            }
        }

        /// <summary>构造发布结果 JSON 对象文本。</summary>
        /// <param name="result">发布结果。</param>
        /// <returns>JSON 对象文本。</returns>
        private static string BuildPublishJson(PublishResult result)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("{\n");
            builder.Append("    \"target_dir\": ");
            builder.Append(QuoteJson(result.TargetDirectory));
            builder.Append(",\n    \"file_count\": ");
            builder.Append(result.FileCount.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\n    \"total_bytes\": ");
            builder.Append(result.TotalBytes.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\n    \"tree_sha256\": ");
            builder.Append(QuoteJson(result.TreeSha256));
            builder.Append(",\n    \"replaced_existing\": ");
            builder.Append(result.ReplacedExisting ? "true" : "false");
            builder.Append(",\n    \"install_mode\": ");
            builder.Append(QuoteJson(result.InstallMode));
            builder.Append(",\n    \"audit_passed\": ");
            builder.Append(result.AuditReport.Passed ? "true" : "false");
            builder.Append(",\n    \"audit_checked_files\": ");
            builder.Append(result.AuditReport.CheckedFiles.ToString(
                CultureInfo.InvariantCulture));
            builder.Append("\n  }");
            return builder.ToString();
        }

        /// <summary>以本地化文本打印模块计数。</summary>
        /// <param name="cfg">完整配置。</param>
        /// <param name="generated">生成结果。</param>
        /// <param name="language">语言。</param>
        /// <param name="output">标准输出。</param>
        private static void PrintModuleCounts(
            FrameTuneConfig cfg, GeneratedModFiles generated,
            string language, TextWriter output)
        {
            string[] codes = new string[] { "M1", "M2", "M3", "M4", "M5", "M6" };
            for (int index = 0; index < codes.Length; index++)
            {
                output.WriteLine(
                    "  " + Localization.Get(
                        language, "module." + codes[index] + ".name")
                    + "：" + CountModule(generated, codes[index]).ToString(
                        CultureInfo.InvariantCulture));
            }
        }

        /// <summary>打印按模块分组的冲突摘要与建议。</summary>
        /// <param name="report">冲突扫描结果。</param>
        /// <param name="language">语言。</param>
        /// <param name="output">标准输出。</param>
        private static void PrintConflicts(
            ConflictScanResult report, string language, TextWriter output)
        {
            output.WriteLine(
                Localization.Get(language, "cli.conflicts.summary")
                + Localization.Get(language, "cli.conflicts.planned") + " "
                + report.PlannedPaths.ToString(CultureInfo.InvariantCulture) + "，"
                + Localization.Get(language, "cli.conflicts.scanned") + " "
                + report.ScannedMods.ToString(CultureInfo.InvariantCulture) + "，"
                + Localization.Get(language, "cli.conflicts.found") + " "
                + report.Conflicts.Count.ToString(CultureInfo.InvariantCulture) + " "
                + Localization.Get(language, "cli.conflicts.mods") + "。");
            for (int index = 0; index < report.Conflicts.Count; index++)
            {
                ConflictMod item = report.Conflicts[index];
                output.WriteLine(
                    "[" + item.Source + "] " + item.Name + "："
                    + item.ConflictCount.ToString(CultureInfo.InvariantCulture) + " "
                    + Localization.Get(language, "cli.conflicts.item"));
                for (int moduleIndex = 0; moduleIndex < item.Modules.Count;
                    moduleIndex++)
                {
                    ConflictModule module = item.Modules[moduleIndex];
                    output.WriteLine(
                        "  " + Localization.Get(
                            language, "module." + module.ModuleCode + ".name")
                        + "：" + module.Count.ToString(CultureInfo.InvariantCulture));
                    for (int sampleIndex = 0;
                        sampleIndex < module.SamplePaths.Count; sampleIndex++)
                    {
                        output.WriteLine("    - " + module.SamplePaths[sampleIndex]);
                    }
                    output.WriteLine(
                        "    " + Localization.Get(
                            language, "cli.conflicts.suggestion")
                        + Localization.Get(
                            language,
                            "module." + module.ModuleCode + ".suggestion"));
                }
            }
            for (int index = 0; index < report.Warnings.Count; index++)
            {
                output.WriteLine(
                    Localization.Get(language, "conflict.warning")
                    + report.Warnings[index]);
            }
            if (report.Conflicts.Count == 0)
            {
                output.WriteLine(Localization.Get(language, "cli.no_conflicts"));
            }
        }

        /// <summary>把文本转义为带双引号的 JSON 字符串。</summary>
        /// <param name="value">原始文本。</param>
        /// <returns>JSON 字符串字面量。</returns>
        private static string QuoteJson(string value)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append('"');
            if (value != null)
            {
                for (int index = 0; index < value.Length; index++)
                {
                    char current = value[index];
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
                            if (current < 32)
                            {
                                builder.Append("\\u");
                                builder.Append(((int)current).ToString(
                                    "x4", CultureInfo.InvariantCulture));
                            }
                            else
                            {
                                builder.Append(current);
                            }
                            break;
                    }
                }
            }
            builder.Append('"');
            return builder.ToString();
        }
    }
}
