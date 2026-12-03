using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using GohFrameTune.Core;

namespace GohFrameTune.Tests
{
    /// <summary>
    /// 直连真实 gamelogic.pak 的沙盒发布、独立审计、Python 逐文件交叉比对
    /// 与只读输入零修改验收。
    /// </summary>
    public static class RealPakAndOracleTests
    {
        /// <summary>运行真实 PAK 端到端与跨引擎黄金基线测试。</summary>
        /// <param name="ctx">测试上下文。</param>
        public static void RunAll(TestContext ctx)
        {
            string game = FindRealGame();
            if (game == null)
            {
                ctx.Skip("缺少真实 gamelogic.pak，跳过真实 PAK、只读快照与 Python 黄金基线测试");
                return;
            }
            string pak = Path.Combine(game, "resource", "gamelogic.pak");
            List<string> optionsPaths = FindExistingOptionsPaths();
            string pythonBaseline = FindPythonBaseline();
            string backupRoot = FindBackupRoot();
            string pakBefore = Sha256File(pak);
            string optionsBefore = SnapshotOptions(optionsPaths);
            string modsBefore = SnapshotMods(
                Path.Combine(game, "mods"));
            string backupBefore = SnapshotTreeHash(backupRoot);
            string workRoot = NewTemp("realpak");
            Dictionary<string, string> targets =
                new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                using (PakReader reader = new PakReader(pak))
                {
                    string[] presets = new string[]
                    {
                        "light", "medium", "extreme"
                    };
                    for (int index = 0; index < presets.Length; index++)
                    {
                        string preset = presets[index];
                        ctx.Run("真实 PAK：发布并独立审计 " + preset, delegate
                        {
                            FrameTuneConfig cfg = Presets.GetPreset(preset);
                            if (string.Equals(preset, "extreme", StringComparison.Ordinal))
                            {
                                cfg.Env.DisableWind = false;
                                cfg.Env.DisableRimLight = false;
                            }
                            cfg.Meta.ModName = "GOH_FrameTune_" + preset;
                            cfg.Meta.InstallToGameMods = false;
                            cfg.Meta.OutputDir = workRoot;
                            PublishResult result = AtomicPublisher.Publish(cfg, reader);
                            ctx.Check(result.AuditReport.Passed,
                                "staging 审计必须通过");
                            ctx.Check(Directory.Exists(result.TargetDirectory),
                                "发布目标目录不存在");
                            string resource = Path.Combine(
                                result.TargetDirectory, "resource");
                            int environment = 0;
                            string[] files = Directory.GetFiles(
                                resource, "*.set", SearchOption.AllDirectories);
                            for (int fileIndex = 0; fileIndex < files.Length;
                                fileIndex++)
                            {
                                string relative = files[fileIndex].Substring(
                                    resource.Length).Replace('\\', '/');
                                if (relative.StartsWith(
                                    "/set/environment/", StringComparison.OrdinalIgnoreCase))
                                {
                                    environment++;
                                }
                            }
                            int expected = string.Equals(
                                preset, "light", StringComparison.Ordinal) ? 524 : 595;
                            ctx.AreEqual(expected, environment,
                                preset + " 环境文件数错误");
                            ctx.Check(result.FileCount > environment,
                                "发布文件数应大于环境文件数");
                            AuditReport finalAudit = IndependentAuditor.AuditDirectory(
                                result.TargetDirectory, reader);
                            ctx.Check(finalAudit.Passed,
                                "最终目录审计必须通过："
                                + string.Join("；", finalAudit.Errors.ToArray()));
                            ctx.AreEqual(result.TreeSha256, finalAudit.TreeSha256,
                                "最终审计树哈希与发布结果不一致");
                            targets[preset] = result.TargetDirectory;
                        });
                    }
                    if (!targets.ContainsKey("light")
                        || !targets.ContainsKey("medium")
                        || !targets.ContainsKey("extreme"))
                    {
                        ctx.Skip("三个预设未全部发布成功，跳过 Python 交叉比对");
                    }
                    else if (pythonBaseline == null)
                    {
                        ctx.Skip("未配置可用的 GOH_PYTHON_BASELINE，跳过跨引擎黄金基线比对");
                    }
                    else
                    {
                        RunPythonCrossCheck(
                            ctx, game, reader, workRoot, targets, pythonBaseline);
                    }
                }
            }
            finally
            {
                Cleanup(workRoot);
            }
            ctx.Run("只读输入：真实 PAK、options.set、游戏 mods 与备份零修改", delegate
            {
                ctx.AreEqual(pakBefore, Sha256File(pak),
                    "真实 gamelogic.pak 被修改");
                ctx.AreEqual(optionsBefore, SnapshotOptions(optionsPaths),
                    "options.set 被修改");
                ctx.AreEqual(modsBefore, SnapshotMods(
                    Path.Combine(game, "mods")), "真实游戏 mods 被修改");
                ctx.AreEqual(backupBefore, SnapshotTreeHash(backupRoot),
                    "只读备份目录被修改");
            });
        }

        /// <summary>创建独立临时目录。</summary>
        /// <param name="label">目录标签。</param>
        /// <returns>绝对路径。</returns>
        private static string NewTemp(string label)
        {
            string path = Path.Combine(
                Path.GetTempPath(),
                "GOHFT_E2_REAL_" + Guid.NewGuid().ToString("N") + "_" + label);
            Directory.CreateDirectory(path);
            return path;
        }

        /// <summary>尽力清理测试临时目录。</summary>
        /// <param name="directory">目录。</param>
        private static void Cleanup(string directory)
        {
            try
            {
                if (Directory.Exists(directory))
                {
                    ManifestService.DeleteDirectorySafely(directory);
                }
            }
            catch (Exception)
            {
                try
                {
                    Directory.Delete(directory, true);
                }
                catch (Exception)
                {
                    // 清理失败不改变真实 PAK 验收结论。
                }
            }
        }

        /// <summary>查找真实游戏根目录；找不到时返回 null。</summary>
        /// <returns>游戏目录或 null。</returns>
        private static string FindRealGame()
        {
            string configured = Environment.GetEnvironmentVariable("GOH_GAME_DIR");
            if (!string.IsNullOrEmpty(configured))
            {
                try
                {
                    return PakReader.FindGameDir(configured);
                }
                catch (Exception)
                {
                    // 环境变量不可用时继续尝试通用 Steam/注册表定位。
                }
            }
            try
            {
                return PakReader.FindGameDir();
            }
            catch (Exception)
            {
                // 无法自动定位时返回 null，由调用方优雅跳过。
                return null;
            }
        }

        /// <summary>查找可选的外部 Python 黄金基线目录。</summary>
        /// <returns>可用目录或 null。</returns>
        private static string FindPythonBaseline()
        {
            string configured =
                Environment.GetEnvironmentVariable("GOH_PYTHON_BASELINE");
            if (string.IsNullOrEmpty(configured))
            {
                return null;
            }
            try
            {
                string full = Path.GetFullPath(configured);
                return File.Exists(Path.Combine(full, "run_cli.py"))
                    && Directory.Exists(Path.Combine(full, "src", "goh_frametune"))
                    ? full : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// 收集 GOH_OPTIONS_PATH 与默认 profiles 目录中最新存在的真实 options.set。
        /// 只记录路径与哈希，绝不写入。
        /// </summary>
        /// <returns>已存在的 options.set 去重列表。</returns>
        private static List<string> FindExistingOptionsPaths()
        {
            List<string> paths = new List<string>();
            HashSet<string> seen =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AddExistingFile(paths, seen, Environment.GetEnvironmentVariable(
                "GOH_OPTIONS_PATH"));
            try
            {
                OptionsDiagnosticReport report = OptionsDiagnostic.ScanDefault();
                if (report.Found)
                {
                    AddExistingFile(paths, seen, report.SourcePath);
                }
            }
            catch (Exception)
            {
                // 默认 profiles 目录不可用或没有可读文件时保持空快照。
            }
            return paths;
        }

        /// <summary>把一个实际存在的文件去重加入列表。</summary>
        /// <param name="paths">目标列表。</param>
        /// <param name="seen">已加入路径集合。</param>
        /// <param name="path">候选路径。</param>
        private static void AddExistingFile(
            List<string> paths, HashSet<string> seen, string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }
            try
            {
                string full = Path.GetFullPath(path);
                if (File.Exists(full) && seen.Add(full))
                {
                    paths.Add(full);
                }
            }
            catch (Exception)
            {
                // 非法路径直接忽略，不影响其余只读快照。
            }
        }

        /// <summary>查找可选的真实备份根目录。</summary>
        /// <returns>已存在目录或 null。</returns>
        private static string FindBackupRoot()
        {
            string configured =
                Environment.GetEnvironmentVariable("GOH_BACKUP_ROOT");
            if (string.IsNullOrEmpty(configured))
            {
                return null;
            }
            try
            {
                string full = Path.GetFullPath(configured);
                return Directory.Exists(full) ? full : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>计算文件的小写 SHA-256。</summary>
        /// <param name="path">文件路径。</param>
        /// <returns>64 位十六进制。</returns>
        private static string Sha256File(string path)
        {
            return ManifestService.ComputeFileSha256(path);
        }

        /// <summary>记录动态发现的真实 options.set 路径与哈希快照。</summary>
        /// <param name="paths">已存在的 options.set 列表。</param>
        /// <returns>可比较的快照文本。</returns>
        private static string SnapshotOptions(List<string> paths)
        {
            if (paths.Count == 0)
            {
                return "<none>";
            }
            StringBuilder builder = new StringBuilder();
            for (int index = 0; index < paths.Count; index++)
            {
                builder.Append(paths[index]);
                builder.Append('=');
                if (File.Exists(paths[index]))
                {
                    builder.Append(Sha256File(paths[index]));
                }
                else
                {
                    builder.Append("<missing>");
                }
                builder.Append('\n');
            }
            return builder.ToString();
        }

        /// <summary>记录游戏 mods 下全部文件的路径、长度与最后写入时间。</summary>
        /// <param name="modsDir">游戏 mods 目录。</param>
        /// <returns>可比较的元数据快照。</returns>
        private static string SnapshotMods(string modsDir)
        {
            if (!Directory.Exists(modsDir))
            {
                return "<missing>";
            }
            string[] files = Directory.GetFiles(
                modsDir, "*", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            StringBuilder builder = new StringBuilder();
            for (int index = 0; index < files.Length; index++)
            {
                FileInfo info = new FileInfo(files[index]);
                builder.Append(files[index].Substring(modsDir.Length));
                builder.Append('|');
                builder.Append(info.Length.ToString(CultureInfo.InvariantCulture));
                builder.Append('|');
                builder.Append(info.LastWriteTimeUtc.Ticks.ToString(
                    CultureInfo.InvariantCulture));
                builder.Append('\n');
            }
            return builder.ToString();
        }

        /// <summary>计算只读备份目录的内容树哈希；未配置或缺失时返回占位文本。</summary>
        /// <param name="directory">备份目录。</param>
        /// <returns>内容树哈希或缺失标记。</returns>
        private static string SnapshotTreeHash(string directory)
        {
            if (string.IsNullOrEmpty(directory))
            {
                return "<unset>";
            }
            if (!Directory.Exists(directory))
            {
                return "<missing>";
            }
            return ManifestService.ComputeDirectoryTreeHash(directory);
        }

        /// <summary>统计发布目录 resource 下的文件数。</summary>
        /// <param name="target">发布目录。</param>
        /// <returns>文件数量。</returns>
        private static int CountResourceFiles(string target)
        {
            string resource = Path.Combine(target, "resource");
            if (!Directory.Exists(resource))
            {
                return 0;
            }
            return Directory.GetFiles(resource, "*", SearchOption.AllDirectories).Length;
        }

        /// <summary>
        /// 以 python -I 运行只读黄金基线，逐文件逐字节比对并验证 GOHFT1 互解。
        /// </summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="game">真实游戏目录。</param>
        /// <param name="reader">只读 PAK 读取器。</param>
        /// <param name="workRoot">测试临时根目录。</param>
        /// <param name="targets">三个预设的发布目录。</param>
        /// <param name="pythonBaseline">外部 Python 黄金基线目录。</param>
        private static void RunPythonCrossCheck(
            TestContext ctx, string game, PakReader reader,
            string workRoot, Dictionary<string, string> targets,
            string pythonBaseline)
        {
            ctx.Run("Python 黄金基线：逐文件逐字节与 GOHFT1 跨引擎互解", delegate
            {
                string work = Path.Combine(workRoot, "oracle");
                Directory.CreateDirectory(work);
                string script = Path.Combine(work, "oracle.py");
                File.WriteAllText(script, PythonScript, new UTF8Encoding(false));
                Dictionary<string, FrameTuneConfig> codeConfigs =
                    new Dictionary<string, FrameTuneConfig>(StringComparer.Ordinal);
                string[] presets = new string[] { "light", "medium", "extreme" };
                for (int index = 0; index < presets.Length; index++)
                {
                    string preset = presets[index];
                    FrameTuneConfig cfg = Presets.GetPreset(preset);
                    if (string.Equals(preset, "extreme", StringComparison.Ordinal))
                    {
                        cfg.Env.DisableWind = false;
                        cfg.Env.DisableRimLight = false;
                    }
                    ApplyPythonV1LegacyMeta(cfg);
                    cfg.Meta.InstallToGameMods = true;
                    cfg.SchemaVersion = 1;
                    string code = Presets.EncodeShareCodeV1(cfg);
                    File.WriteAllText(
                        Path.Combine(work, "csharp_" + preset + ".gohft1"),
                        code, new UTF8Encoding(false));
                    codeConfigs[preset] = cfg;
                }

                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = "python";
                info.Arguments = "-I " + Quote(script) + " " + Quote(game)
                    + " " + Quote(work) + " " + Quote(pythonBaseline);
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                info.WorkingDirectory = work;
                int exitCode;
                try
                {
                    using (Process process = Process.Start(info))
                    {
                        process.WaitForExit();
                        exitCode = process.ExitCode;
                    }
                }
                catch (Exception ex)
                {
                    ctx.Skip("无法启动 python -I：" + ex.Message);
                    return;
                }
                if (exitCode != 0)
                {
                    string errorFile = Path.Combine(work, "oracle_error.txt");
                    string detail = File.Exists(errorFile)
                        ? File.ReadAllText(errorFile) : string.Empty;
                    throw new InvalidOperationException(
                        "Python 黄金基线执行失败，退出码 "
                        + exitCode.ToString(CultureInfo.InvariantCulture)
                        + "：" + detail);
                }

                for (int index = 0; index < presets.Length; index++)
                {
                    string preset = presets[index];
                    string pythonDir = Path.Combine(
                        Path.Combine(work, "python"), preset);
                    string target = targets[preset];
                    string[] lines = File.ReadAllLines(
                        Path.Combine(pythonDir, "manifest.tsv"));
                    int count = 0;
                    for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
                    {
                        string line = lines[lineIndex];
                        if (line.Length == 0)
                        {
                            continue;
                        }
                        string[] fields = line.Split('\t');
                        ctx.AreEqual(3, fields.Length,
                            "Python 清单行格式错误：" + line);
                        string relative = fields[0];
                        string pythonPath = Path.Combine(
                            pythonDir, relative.Replace('/', '\\'));
                        string currentPath = Path.Combine(
                            target, relative.Replace('/', '\\'));
                        ctx.Check(File.Exists(currentPath),
                            preset + " 缺少 Python 输出文件：" + relative);
                        ctx.AreEqual(File.ReadAllBytes(pythonPath),
                            File.ReadAllBytes(currentPath),
                            preset + " 与 Python 黄金基线字节不同：" + relative);
                        count++;
                    }
                    ctx.AreEqual(count, CountResourceFiles(target),
                        preset + " 资源文件数与 Python 不一致");
                    string pythonCode = File.ReadAllText(
                        Path.Combine(pythonDir, "python.code")).Trim();
                    string csharpCode = File.ReadAllText(Path.Combine(
                        work, "csharp_" + preset + ".gohft1")).Trim();
                    ctx.Check(pythonCode.EndsWith(
                        csharpCode.Substring(csharpCode.Length - 9),
                        StringComparison.Ordinal),
                        preset + " 的 GOHFT1 摘要不一致");

                    string pythonCanonical = File.ReadAllText(
                        Path.Combine(pythonDir, "canonical.json"));
                    FrameTuneConfig decoded = Presets.DecodeShareCode(pythonCode);
                    ctx.AreEqual(pythonCanonical,
                        Presets.CanonicalJsonText(decoded),
                        preset + " 解码后的规范 JSON 与 Python 不一致");

                    string decodedCsharp = File.ReadAllText(
                        Path.Combine(pythonDir, "decoded_csharp.json"));
                    ctx.AreEqual(Presets.CanonicalJsonText(codeConfigs[preset]),
                        decodedCsharp,
                        preset + " C# 分享码未被 Python 无损解码");
                }
            });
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

        /// <summary>把命令行参数安全包成双引号形式。</summary>
        /// <param name="value">原始参数。</param>
        /// <returns>带引号的参数。</returns>
        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        /// <summary>
        /// 只读 Python 黄金基线脚本；不写入黄金基线目录，只读取 PAK 并输出到临时目录。
        /// </summary>
        private const string PythonScript =
            "import sys\n"
            + "import os\n"
            + "import hashlib\n"
            + "from pathlib import Path\n"
            + "baseline = sys.argv[3]\n"
            + "sys.path.insert(0, os.path.join(baseline, 'src'))\n"
            + "from goh_frametune.pak_reader import PakReader\n"
            + "from goh_frametune.presets import (\n"
            + "    get_preset, encode_share_code, canonical_json, decode_share_code,\n"
            + ")\n"
            + "from goh_frametune.patchers import generate_mod_files\n"
            + "game = sys.argv[1]\n"
            + "work = Path(sys.argv[2])\n"
            + "out_root = work / 'python'\n"
            + "out_root.mkdir(parents=True, exist_ok=True)\n"
            + "reader = PakReader(Path(game) / 'resource' / 'gamelogic.pak')\n"
            + "try:\n"
            + "    for preset in ('light', 'medium', 'extreme'):\n"
            + "        cfg = get_preset(preset)\n"
            + "        files = generate_mod_files(cfg, reader)\n"
            + "        out = out_root / preset\n"
            + "        lines = []\n"
            + "        for rel, data in sorted(files.items()):\n"
            + "            target = out / rel\n"
            + "            target.parent.mkdir(parents=True, exist_ok=True)\n"
            + "            target.write_bytes(data)\n"
            + "            lines.append(rel + '\\t' + hashlib.sha256(data).hexdigest()\n"
            + "                         + '\\t' + str(len(data)))\n"
            + "        (out / 'manifest.tsv').write_text(\n"
            + "            '\\n'.join(lines) + '\\n', encoding='utf-8')\n"
            + "        (out / 'python.code').write_text(\n"
            + "            encode_share_code(cfg), encoding='utf-8')\n"
            + "        (out / 'canonical.json').write_text(\n"
            + "            canonical_json(cfg).decode('utf-8'), encoding='utf-8')\n"
            + "        csharp = work / ('csharp_' + preset + '.gohft1')\n"
            + "        if csharp.is_file():\n"
            + "            decoded = decode_share_code(\n"
            + "                csharp.read_text(encoding='utf-8').strip())\n"
            + "            (out / 'decoded_csharp.json').write_text(\n"
            + "                canonical_json(decoded).decode('utf-8'),\n"
            + "                encoding='utf-8')\n"
            + "except Exception:\n"
            + "    import traceback\n"
            + "    (work / 'oracle_error.txt').write_text(\n"
            + "        traceback.format_exc(), encoding='utf-8')\n"
            + "    raise\n"
            + "finally:\n"
            + "    reader.close()\n";
    }
}
