using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using GohFrameTune.Core;
using GohFrameTune.Core.Patchers;

namespace GohFrameTune.Tests
{
    /// <summary>
    /// E2 清单、独立审计、冲突扫描、原子发布、配置、本地化与 CLI 的完整测试组。
    /// </summary>
    public static class PublisherAndConflictTests
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateSymbolicLink(
            string linkPath, string targetPath, uint flags);

        /// <summary>
        /// 优先创建无特权符号链接，失败时回退到目录联接点，供重解析点测试使用。
        /// </summary>
        /// <param name="link">链接路径。</param>
        /// <param name="target">目标目录。</param>
        /// <returns>成功建立可识别链接时返回 true。</returns>
        private static bool TryCreateDirectoryLink(string link, string target)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = "cmd.exe";
                info.Arguments = "/c mklink /J \"" + link + "\" \"" + target + "\"";
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                using (Process process = Process.Start(info))
                {
                    process.WaitForExit();
                    if (process.ExitCode == 0
                        && Directory.Exists(link)
                        && ManifestService.IsReparsePoint(link))
                    {
                        return true;
                    }
                }
            }
            catch (Exception)
            {
                // 继续尝试无特权符号链接。
            }
            try
            {
                return CreateSymbolicLink(link, target, 3)
                    && Directory.Exists(link)
                    && ManifestService.IsReparsePoint(link);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>运行全部 E2 单元与真实 PAK 语义测试。</summary>
        /// <param name="ctx">测试上下文。</param>
        public static void RunAll(TestContext ctx)
        {
            RunManifestTests(ctx);
            RunAuditorTests(ctx);
            RunConflictScannerTests(ctx);
            RunPublisherTests(ctx);
            RunConfigAndLocalizationTests(ctx);
            RunOptionsDiagnosticTests(ctx);
            RunCliTests(ctx);
            RunUpdateServiceTests(ctx);
        }

        /// <summary>创建独立的临时测试根目录。</summary>
        /// <param name="label">目录标签。</param>
        /// <returns>已创建的目录绝对路径。</returns>
        private static string NewTemp(string label)
        {
            string path = Path.Combine(
                Path.GetTempPath(),
                "GOHFT_E2_" + Guid.NewGuid().ToString("N") + "_" + label);
            Directory.CreateDirectory(path);
            return path;
        }

        /// <summary>尽力递归删除临时目录，避免测试自身留下残留。</summary>
        /// <param name="directory">待删除目录。</param>
        private static void Cleanup(string directory)
        {
            if (string.IsNullOrEmpty(directory))
            {
                return;
            }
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
                    // 测试清理失败不改变测试断言结论。
                }
            }
        }

        /// <summary>创建父目录并以无 BOM UTF-8 写入文本。</summary>
        /// <param name="path">目标文件。</param>
        /// <param name="text">文本内容。</param>
        private static void Write(string path, string text)
        {
            string parent = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(parent))
            {
                Directory.CreateDirectory(parent);
            }
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }

        /// <summary>把目录内全部文件读为相对路径到字节的快照。</summary>
        /// <param name="root">根目录。</param>
        /// <returns>按路径排序的快照字典。</returns>
        private static Dictionary<string, byte[]> Snapshot(string root)
        {
            Dictionary<string, byte[]> result =
                new Dictionary<string, byte[]>(StringComparer.Ordinal);
            string[] files = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.Ordinal);
            for (int index = 0; index < files.Length; index++)
            {
                string relative = files[index].Substring(root.Length)
                    .TrimStart('\\').Replace('\\', '/');
                result[relative] = File.ReadAllBytes(files[index]);
            }
            return result;
        }

        /// <summary>比较两个文件快照的路径与逐字节内容。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="expected">期望快照。</param>
        /// <param name="actual">实际快照。</param>
        /// <param name="label">失败标签。</param>
        private static void AssertSameSnapshot(
            TestContext ctx, Dictionary<string, byte[]> expected,
            Dictionary<string, byte[]> actual, string label)
        {
            ctx.AreEqual(expected.Count, actual.Count, label + " 文件数不同");
            foreach (KeyValuePair<string, byte[]> pair in expected)
            {
                ctx.Check(actual.ContainsKey(pair.Key),
                    label + " 缺少文件：" + pair.Key);
                ctx.AreEqual(pair.Value, actual[pair.Key],
                    label + " 字节不同：" + pair.Key);
            }
        }

        /// <summary>计算字节数组的小写 SHA-256。</summary>
        /// <param name="data">待计算字节。</param>
        /// <returns>64 位十六进制。</returns>
        private static string Sha256(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                StringBuilder builder = new StringBuilder();
                byte[] digest = sha.ComputeHash(data);
                for (int index = 0; index < digest.Length; index++)
                {
                    builder.Append(digest[index].ToString(
                        "x2", CultureInfo.InvariantCulture));
                }
                return builder.ToString();
            }
        }

        /// <summary>计算文件的小写 SHA-256。</summary>
        /// <param name="path">文件路径。</param>
        /// <returns>64 位十六进制。</returns>
        private static string Sha256File(string path)
        {
            return Sha256(File.ReadAllBytes(path));
        }

        /// <summary>查找真实游戏根目录；不存在时返回 null。</summary>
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

        /// <summary>查找可做只读体检的真实 options.set；不存在时返回 null。</summary>
        /// <returns>options.set 绝对路径或 null。</returns>
        private static string FindRealOptions()
        {
            string configured = Environment.GetEnvironmentVariable("GOH_OPTIONS_PATH");
            if (!string.IsNullOrEmpty(configured))
            {
                try
                {
                    return File.Exists(configured)
                        ? Path.GetFullPath(configured) : null;
                }
                catch (Exception)
                {
                    // 环境变量路径不合法时直接跳过。
                    return null;
                }
            }
            try
            {
                OptionsDiagnosticReport report = OptionsDiagnostic.ScanDefault();
                if (report.Found && File.Exists(report.SourcePath))
                {
                    return Path.GetFullPath(report.SourcePath);
                }
            }
            catch (Exception)
            {
                // 默认 profiles 目录不可用或没有可读文件时跳过。
            }
            return null;
        }

        /// <summary>打开真实 gamelogic.pak；缺失时返回 null。</summary>
        /// <returns>只读读取器或 null。</returns>
        private static PakReader OpenRealPak()
        {
            string game = FindRealGame();
            if (game == null)
            {
                return null;
            }
            return new PakReader(Path.Combine(
                game, "resource", "gamelogic.pak"));
        }

        /// <summary>建立能通过基础审计的最小托管目录。</summary>
        /// <param name="root">模组根目录。</param>
        /// <param name="name">显示名。</param>
        private static void MakeManagedFixture(string root, string name)
        {
            Write(Path.Combine(root, "mod.info"),
                "{mod {name \"" + name + "\"} {desc \"fixture\"}}\n");
            Write(Path.Combine(root, "resource", "set", "grass", "west.inc"),
                "{\"grass\" {models \"grass\"} {density 0.5}}\n");
            ResignManifest(root);
        }

        /// <summary>重新计算内容树并写入有效归属清单。</summary>
        /// <param name="root">模组根目录。</param>
        private static void ResignManifest(string root)
        {
            FrameTuneConfig cfg = Presets.GetPreset("medium");
            TreeHashSnapshot snapshot = ManifestService.ComputeTree(root);
            ModManifest manifest = ManifestService.BuildManifest(
                cfg, snapshot, new string('0', 64),
                ManifestService.InstallModeCustomOutput);
            ManifestService.WriteManifest(root, manifest);
        }

        /// <summary>判断审计报告是否包含指定稳定错误代码。</summary>
        /// <param name="report">审计报告。</param>
        /// <param name="code">错误代码。</param>
        /// <returns>包含时返回 true。</returns>
        private static bool HasError(AuditReport report, string code)
        {
            for (int index = 0; index < report.Errors.Count; index++)
            {
                if (report.Errors[index].StartsWith(
                    code + ":", StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>判断父目录内是否残留 .gohft_ 临时目录。</summary>
        /// <param name="parent">父目录。</param>
        /// <returns>存在残留时返回 true。</returns>
        private static bool HasTempSibling(string parent)
        {
            string[] directories = Directory.GetDirectories(parent);
            for (int index = 0; index < directories.Length; index++)
            {
                if (Path.GetFileName(directories[index]).StartsWith(
                    ".gohft_", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>复制目录内全部文件到新目录，用于负向审计夹具。</summary>
        /// <param name="source">源目录。</param>
        /// <param name="destination">目标目录。</param>
        private static void CopyDirectory(string source, string destination)
        {
            string[] files = Directory.GetFiles(source, "*", SearchOption.AllDirectories);
            for (int index = 0; index < files.Length; index++)
            {
                string relative = files[index].Substring(source.Length).TrimStart('\\');
                string target = Path.Combine(destination, relative);
                string parent = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(parent))
                {
                    Directory.CreateDirectory(parent);
                }
                File.WriteAllBytes(target, File.ReadAllBytes(files[index]));
            }
        }

        /// <summary>覆盖运行清单、mod.info、树哈希与 manifest 的测试组。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunManifestTests(TestContext ctx)
        {
            ctx.Run("ManifestService：mod.info 正确转义 name/desc/min/max", delegate
            {
                FrameTuneConfig cfg = Presets.GetPreset("light");
                cfg.Meta.DisplayName = "A \"quote\" \\ slash\r\nline";
                cfg.Meta.Description = "desc \"x\" \\ y\r\n第二行";
                cfg.Meta.MinGameVersion = "1.0 \"min\"";
                cfg.Meta.MaxGameVersion = "9.9 \\ max";
                byte[] raw = ManifestService.GenerateModInfo(cfg);
                ctx.Check(!(raw.Length >= 3 && raw[0] == 0xEF
                    && raw[1] == 0xBB && raw[2] == 0xBF),
                    "mod.info 不得包含 BOM");
                GemParser.VerifySyntax(raw);
                GemNode tree = GemParser.Parse(GemParser.DecodeUtf8(raw));
                GemNode mod = tree.Child("mod");
                ctx.Check(mod != null, "mod.info 缺少 mod 根块");
                ctx.AreEqual("A \"quote\" \\ slashrnline",
                    GemParser.Unquote(mod.Child("name").Args[0]),
                    "name 转义往返错误");
                string infoText = GemParser.DecodeUtf8(raw);
                ctx.Check(infoText.IndexOf("slash\\r\\nline",
                    StringComparison.Ordinal) >= 0,
                    "name 中的 CR/LF 必须转义为 \\r\\n 文本");
                ctx.AreEqual("desc \"x\" \\ yrn第二行",
                    GemParser.Unquote(mod.Child("desc").Args[0]),
                    "desc 转义往返错误");
                ctx.AreEqual(cfg.Meta.MinGameVersion,
                    GemParser.Unquote(mod.Child("minGameVersion").Args[0]),
                    "minGameVersion 转义往返错误");
                ctx.AreEqual(cfg.Meta.MaxGameVersion,
                    GemParser.Unquote(mod.Child("maxGameVersion").Args[0]),
                    "maxGameVersion 转义往返错误");
            });

            ctx.Run("ManifestService：树哈希忽略清单且按 POSIX 路径升序", delegate
            {
                string root = NewTemp("tree");
                try
                {
                    Write(Path.Combine(root, "b.txt"), "b\n");
                    Write(Path.Combine(root, "a", "z.txt"), "z\n");
                    Write(Path.Combine(root, ManifestService.ManifestFileName), "{}");
                    TreeHashSnapshot first = ManifestService.ComputeTree(root);
                    ctx.AreEqual(2, first.FileCount, "树哈希文件数错误");
                    ctx.AreEqual("a/z.txt", first.Files[0].Path, "路径排序错误");
                    ctx.AreEqual("b.txt", first.Files[1].Path, "路径排序错误");
                    Write(Path.Combine(root, ManifestService.ManifestFileName), "changed");
                    TreeHashSnapshot second = ManifestService.ComputeTree(root);
                    ctx.AreEqual(first.Sha256, second.Sha256,
                        "清单内容变化不应改变内容树哈希");
                    Write(Path.Combine(root, "c.txt"), "c\n");
                    TreeHashSnapshot third = ManifestService.ComputeTree(root);
                    ctx.Check(third.Sha256 != first.Sha256, "新增文件后哈希应变化");

                    string manualText = first.Files[0].Path + "\0"
                        + first.Files[0].Sha256 + "\n"
                        + first.Files[1].Path + "\0"
                        + first.Files[1].Sha256 + "\n";
                    ctx.AreEqual(Sha256(Encoding.UTF8.GetBytes(manualText)),
                        first.Sha256, "聚合哈希公式与 path\\0sha\\n 不一致");
                }
                finally
                {
                    Cleanup(root);
                }
            });

            ctx.Run("ManifestService：清单字段、重算校验与篡改检测", delegate
            {
                string root = NewTemp("manifest");
                try
                {
                    MakeManagedFixture(root, "Manifest Fixture");
                    ModManifest manifest = ManifestService.ReadManifest(root);
                    ctx.AreEqual("GOH FrameTune", manifest.Generator, "generator 错误");
                    ctx.AreEqual("otto karius", manifest.Author, "author 错误");
                    ctx.AreEqual("2.2.3", manifest.Version, "version 错误");
                    ctx.AreEqual(1, manifest.SchemaVersion, "schema_version 错误");
                    ctx.Check(manifest.ConfigHash.Length == 64, "config_hash 长度错误");
                    ctx.Check(manifest.PakSha256.Length == 64, "pak_sha256 长度错误");
                    ctx.Check(manifest.TreeSha256.Length == 64, "tree_sha256 长度错误");
                    ctx.Check(manifest.Files.Count == manifest.FileCount,
                        "files 数量应等于 file_count");
                    ManifestService.VerifyManifest(root);
                    string path = Path.Combine(
                        root, ManifestService.ManifestFileName);
                    string text = File.ReadAllText(path);
                    File.WriteAllText(path, text.Replace(
                        "\"author\": \"otto karius\"",
                        "\"author\": \"other\""), new UTF8Encoding(false));
                    ctx.Throws<ManifestException>(delegate
                    {
                        ManifestService.ReadManifest(root);
                    }, "篡改 author 必须被拒绝");
                    File.WriteAllText(path, text, new UTF8Encoding(false));
                    File.WriteAllText(path, text.Replace(
                        "\"file_count\": 2", "\"file_count\": 99"),
                        new UTF8Encoding(false));
                    ctx.Throws<ManifestException>(delegate
                    {
                        ManifestService.VerifyManifest(root);
                    }, "篡改 file_count 必须被拒绝");
                }
                finally
                {
                    Cleanup(root);
                }
            });

            ctx.Run("ManifestService：2.2.3 写入并兼容 2.0.0/2.1.0/2.2.0/2.2.1/2.2.2 旧清单验证/覆盖/清理", delegate
            {
                string parent = NewTemp("manifest_legacy");
                try
                {
                    const string modName = "Legacy_Manifest";
                    string[] legacyVersions = new string[]
                    {
                        "2.0.0", "2.1.0", "2.2.0", "2.2.1", "2.2.2"
                    };
                    string root = Path.Combine(parent, modName);
                    MakeManagedFixture(root, "Legacy Manifest");
                    string manifestPath = Path.Combine(
                        root, ManifestService.ManifestFileName);
                    ModManifest current = ManifestService.ReadManifest(root);
                    ctx.AreEqual("2.2.3", current.Version,
                        "新清单必须写入 2.2.3");

                    string latestText = File.ReadAllText(manifestPath);
                    for (int index = 0; index < legacyVersions.Length; index++)
                    {
                        string versionText = latestText.Replace(
                            "\"version\": \"2.2.3\"",
                            "\"version\": \"" + legacyVersions[index] + "\"");
                        ctx.Check(!string.Equals(
                            latestText, versionText, StringComparison.Ordinal),
                            "测试夹具必须能替换清单版本：" + legacyVersions[index]);
                        File.WriteAllText(
                            manifestPath, versionText, new UTF8Encoding(false));
                        ctx.AreEqual(legacyVersions[index],
                            ManifestService.VerifyManifest(root).Version,
                            legacyVersions[index] + " 旧清单必须能通过内容树验证");
                        ctx.AreEqual(legacyVersions[index],
                            ManifestService.ReadManifest(root).Version,
                            legacyVersions[index] + " 旧清单必须能被重新读取");
                    }

                    string game = FindRealGame();
                    for (int index = 0; index < legacyVersions.Length; index++)
                    {
                        string beforeOverwrite = File.ReadAllText(manifestPath);
                        string currentVersion =
                            ManifestService.ReadManifest(root).Version;
                        string targetText = beforeOverwrite.Replace(
                            "\"version\": \"" + currentVersion + "\"",
                            "\"version\": \"" + legacyVersions[index] + "\"");
                        if (!string.Equals(
                            beforeOverwrite, targetText, StringComparison.Ordinal))
                        {
                            File.WriteAllText(
                                manifestPath, targetText, new UTF8Encoding(false));
                        }
                        ctx.AreEqual(legacyVersions[index],
                            ManifestService.ReadManifest(root).Version,
                            "覆盖前必须处于目标旧版本：" + legacyVersions[index]);
                        if (game != null)
                        {
                            FrameTuneConfig cfg = Presets.GetPreset("medium");
                            cfg.Meta.ModName = modName;
                            cfg.Meta.InstallToGameMods = false;
                            cfg.Meta.OutputDir = parent;
                            using (PakReader reader = new PakReader(Path.Combine(
                                game, "resource", "gamelogic.pak")))
                            {
                                PublishResult published =
                                    AtomicPublisher.PublishTo(cfg, reader, parent);
                                ctx.Check(published.ReplacedExisting,
                                    legacyVersions[index]
                                    + " 旧清单目录必须能被安全覆盖");
                                ctx.AreEqual("2.2.3",
                                    ManifestService.VerifyManifest(root).Version,
                                    "覆盖后清单版本必须回到 2.2.3");
                            }
                        }
                        else
                        {
                            // 无真实 PAK 时仍验证当前版本可回写覆盖旧清单。
                            ResignManifest(root);
                            ctx.AreEqual("2.2.3",
                                ManifestService.ReadManifest(root).Version,
                                "回写后清单版本必须为 2.2.3");
                        }
                    }

                    latestText = File.ReadAllText(manifestPath);
                    string legacyText = latestText.Replace(
                        "\"version\": \"2.2.3\"", "\"version\": \"2.0.0\"");
                    ctx.Check(!string.Equals(
                        latestText, legacyText, StringComparison.Ordinal),
                        "覆盖后仍必须能构造旧清单");
                    File.WriteAllText(
                        manifestPath, legacyText, new UTF8Encoding(false));

                    string[] badVersions = new string[]
                    {
                        string.Empty, "2.2", "2.2.3.0", "v2.2.3",
                        "2.2.3-beta", " 2.2.3 "
                    };
                    for (int index = 0; index < badVersions.Length; index++)
                    {
                        string badText = legacyText.Replace(
                            "\"version\": \"2.0.0\"",
                            "\"version\": \"" + badVersions[index] + "\"");
                        File.WriteAllText(
                            manifestPath, badText, new UTF8Encoding(false));
                        ctx.Throws<ManifestException>(delegate
                        {
                            ManifestService.ReadManifest(root);
                        }, "非法版本必须被拒绝：" + badVersions[index]);
                    }
                    File.WriteAllText(
                        manifestPath, legacyText, new UTF8Encoding(false));
                    ManifestService.VerifyManifest(root);

                    for (int index = 0; index < legacyVersions.Length; index++)
                    {
                        string caseRoot = Path.Combine(
                            parent,
                            "Cleanup_" + legacyVersions[index].Replace('.', '_'));
                        MakeManagedFixture(
                            caseRoot, "Legacy Cleanup " + legacyVersions[index]);
                        string caseManifest = Path.Combine(
                            caseRoot, ManifestService.ManifestFileName);
                        string caseLatest = File.ReadAllText(caseManifest);
                        string caseLegacy = caseLatest.Replace(
                            "\"version\": \"2.2.3\"",
                            "\"version\": \"" + legacyVersions[index] + "\"");
                        File.WriteAllText(
                            caseManifest, caseLegacy, new UTF8Encoding(false));
                        ctx.AreEqual(legacyVersions[index],
                            ManifestService.ReadManifest(caseRoot).Version,
                            legacyVersions[index] + " 清理前版本必须精确");
                        AtomicPublisher.RemoveManagedMod(caseRoot);
                        ctx.Check(!Directory.Exists(caseRoot),
                            legacyVersions[index] + " 旧清单目录必须能被安全清理");
                    }
                }
                finally
                {
                    Cleanup(parent);
                }
            });

            ctx.Run("ManifestService：拒绝链接/重解析点目录", delegate
            {
                string root = NewTemp("link");
                try
                {
                    string target = Path.Combine(root, "target");
                    Directory.CreateDirectory(target);
                    string link = Path.Combine(root, "linked");
                    bool created;
                    try
                    {
                        created = TryCreateDirectoryLink(link, target);
                    }
                    catch (Exception)
                    {
                        created = false;
                    }
                    if (!created)
                    {
                        ctx.Skip("当前账户无法创建目录符号链接，跳过重解析点测试");
                        return;
                    }
                    ctx.Check(ManifestService.IsReparsePoint(link),
                        "Win32 应识别目录符号链接");
                    ctx.Throws<UnsafePathException>(delegate
                    {
                        ManifestService.ComputeTree(link);
                    }, "内容树不得读取链接根目录");
                    ctx.AreEqual(0, AtomicPublisher.ListManagedMods(link).Count,
                        "链接根目录不得列出托管 Mod");
                    Directory.Delete(link, false);
                }
                finally
                {
                    Cleanup(root);
                }
            });
        }

        /// <summary>覆盖独立审计正向与全部静态/语义红线反例。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunAuditorTests(TestContext ctx)
        {
            ctx.Run("IndependentAuditor：合法最小目录通过且检查文件数正确", delegate
            {
                string root = NewTemp("audit_ok");
                try
                {
                    MakeManagedFixture(root, "Audit OK");
                    AuditReport report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(report.Passed, "合法目录应通过审计："
                        + string.Join("；", report.Errors.ToArray()));
                    ctx.Check(report.CheckedFiles >= 3,
                        "CheckedFiles 应包含 mod.info、资源与清单");
                    ctx.Check(report.TreeSha256.Length == 64,
                        "审计报告应包含内容树哈希");
                }
                finally
                {
                    Cleanup(root);
                }
            });

            RunAuditorStaticRedlines(ctx);
            RunAuditorSemanticRedlines(ctx);
            RunAuditorRealPakRedlines(ctx);
        }

        /// <summary>覆盖 BOM、UTF-8、清单、模块 7 与禁用文件等静态红线。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunAuditorStaticRedlines(TestContext ctx)
        {
            ctx.Run("IndependentAuditor：模块 7、ground/camera 与 14 环境文件红线", delegate
            {
                string parent = NewTemp("audit_redline");
                try
                {
                    string root = Path.Combine(parent, "case_entity_fx");
                    MakeManagedFixture(root, "Fx");
                    Write(Path.Combine(root, "resource", "entity", "fx", "x.set"),
                        "{x}\n");
                    ResignManifest(root);
                    AuditReport report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "entity_fx_redline"),
                        "必须拦截 resource/entity/fx/");

                    root = Path.Combine(parent, "case_ground");
                    MakeManagedFixture(root, "Ground");
                    Write(Path.Combine(root, "resource", "set", "ground.inc"),
                        "{ground}\n");
                    ResignManifest(root);
                    report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "forbidden_ground_camera"),
                        "必须拦截 ground.inc");

                    root = Path.Combine(parent, "case_camera");
                    MakeManagedFixture(root, "Camera");
                    Write(Path.Combine(root, "resource", "set", "camera.reg"),
                        "camera\n");
                    ResignManifest(root);
                    report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "forbidden_ground_camera"),
                        "必须拦截 camera.reg");

                    root = Path.Combine(parent, "case_black");
                    MakeManagedFixture(root, "Black");
                    Write(Path.Combine(
                        root, "resource", "set", "environment", "goh", "black.set"),
                        "{environment}\n");
                    ResignManifest(root);
                    report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "excluded_environment"),
                        "必须拦截 14 个非实战环境文件");

                    root = Path.Combine(parent, "case_empty_fx");
                    MakeManagedFixture(root, "EmptyFx");
                    Directory.CreateDirectory(Path.Combine(
                        root, "resource", "entity", "fx"));
                    ResignManifest(root);
                    report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "entity_fx_redline"),
                        "空的 resource/entity/fx/ 目录也必须被拦截");
                }
                finally
                {
                    Cleanup(parent);
                }
            });

            ctx.Run("IndependentAuditor：BOM、非法 UTF-8、清单篡改与 Gem 语法", delegate
            {
                string parent = NewTemp("audit_encoding");
                try
                {
                    string root = Path.Combine(parent, "case_bom");
                    MakeManagedFixture(root, "Bom");
                    string grass = Path.Combine(
                        root, "resource", "set", "grass", "west.inc");
                    File.WriteAllBytes(grass, Concat(
                        new byte[] { 0xEF, 0xBB, 0xBF },
                        File.ReadAllBytes(grass)));
                    ResignManifest(root);
                    AuditReport report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "gem_bom"), "必须拦截 GEM BOM");

                    root = Path.Combine(parent, "case_utf8");
                    MakeManagedFixture(root, "Utf8");
                    Write(Path.Combine(root, "resource", "set", "grass", "bad.inc"),
                        "{\"grass\"}\n");
                    File.WriteAllBytes(
                        Path.Combine(root, "resource", "set", "grass", "bad.inc"),
                        new byte[] { 0xFF, 0xFE, 0x00 });
                    ResignManifest(root);
                    report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "gem_syntax"),
                        "必须拦截非法 UTF-8 字节");

                    root = Path.Combine(parent, "case_manifest");
                    MakeManagedFixture(root, "Manifest");
                    File.WriteAllText(
                        Path.Combine(root, ManifestService.ManifestFileName),
                        "{bad json}\n", new UTF8Encoding(false));
                    report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "manifest"),
                        "必须拦截损坏的归属清单");

                    root = Path.Combine(parent, "case_syntax");
                    MakeManagedFixture(root, "Syntax");
                    Write(Path.Combine(root, "resource", "set", "grass", "bad.inc"),
                        "{\"grass\" {density 0.5}\n");
                    ResignManifest(root);
                    report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "gem_syntax"),
                        "必须拦截未闭合 GEM 语法");
                }
                finally
                {
                    Cleanup(parent);
                }
            });
        }

        /// <summary>把两个字节数组拼接为新数组。</summary>
        /// <param name="left">前缀。</param>
        /// <param name="right">后缀。</param>
        /// <returns>新数组。</returns>
        private static byte[] Concat(byte[] left, byte[] right)
        {
            byte[] result = new byte[left.Length + right.Length];
            Array.Copy(left, 0, result, 0, left.Length);
            Array.Copy(right, 0, result, left.Length, right.Length);
            return result;
        }

        /// <summary>覆盖实体、植被、草地、haze、LOD 等语义红线。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunAuditorSemanticRedlines(TestContext ctx)
        {
            ctx.Run("IndependentAuditor：mine 组 mp/not mp 上限必须为 9999", delegate
            {
                string parent = NewTemp("audit_entity");
                try
                {
                    string root = Path.Combine(parent, "case_entity");
                    MakeManagedFixture(root, "Entity");
                    Write(Path.Combine(
                        root, "resource", "set", "entitymanager.set"),
                        "{entitymanager\n"
                        + "\t{group \"mine\" stuff\n"
                        + "\t\t(mod \"mp\" {limit 1})\n"
                        + "\t\t(mod not \"mp\" {limit 2})\n"
                        + "\t}\n"
                        + "}\n");
                    ResignManifest(root);
                    AuditReport report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "entitymanager_mine_limit"),
                        "mine 的 mp/not mp 上限必须锁定 9999");
                }
                finally
                {
                    Cleanup(parent);
                }
            });

            ctx.Run("IndependentAuditor：植被泛化选择器、幂等锁与双参数延迟", delegate
            {
                string parent = NewTemp("audit_veg");
                try
                {
                    string root = Path.Combine(parent, "case_selector");
                    MakeManagedFixture(root, "Selector");
                    Write(Path.Combine(
                        root, "resource", "set", "interaction_entity", "skirmish.inc"),
                        "{\"stone\" {on spawn}}\n");
                    ResignManifest(root);
                    AuditReport report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "vegetation_selector"),
                        "必须拦截泛化 stone 选择器");

                    root = Path.Combine(parent, "case_marker");
                    MakeManagedFixture(root, "Marker");
                    Write(Path.Combine(
                        root, "resource", "set", "interaction_entity", "skirmish.inc"),
                        "{\"tree\" {on spawn}}\n");
                    ResignManifest(root);
                    report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "vegetation_marker"),
                        "白名单块必须带 fps_thin_checked 锁");

                    root = Path.Combine(parent, "case_delay");
                    MakeManagedFixture(root, "Delay");
                    Write(Path.Combine(
                        root, "resource", "set", "interaction_entity", "skirmish.inc"),
                        "{\"tree\"\n"
                        + "\t{on spawn\n"
                        + "\t\t{if not tagged \"fps_thin_checked\"\n"
                        + "\t\t\t{tags add \"fps_thin_checked\"}\n"
                        + "\t\t\t{delay 0.2 0.3 {delete}}\n"
                        + "\t\t}\n"
                        + "\t}\n"
                        + "}\n");
                    ResignManifest(root);
                    report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "vegetation_delay"),
                        "双参数 delay 必须满足 A > B > 0");
                }
                finally
                {
                    Cleanup(parent);
                }
            });

            ctx.Run("IndependentAuditor：草地密度下限、haze 顺序和 dummygrass", delegate
            {
                string parent = NewTemp("audit_grass");
                try
                {
                    string root = Path.Combine(parent, "case_density");
                    MakeManagedFixture(root, "Density");
                    Write(Path.Combine(
                        root, "resource", "set", "grass", "west.inc"),
                        "{\"grass\" {models \"grass\"} {density 0.001}}\n");
                    ResignManifest(root);
                    AuditReport report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "grass_density"),
                        "非 dummygrass density 不得低于 0.01");

                    root = Path.Combine(parent, "case_haze");
                    MakeManagedFixture(root, "Haze");
                    Write(Path.Combine(
                        root, "resource", "set", "environment", "test.set"),
                        "{environment {haze {enable} {start 10} {end 1}}}\n");
                    ResignManifest(root);
                    report = IndependentAuditor.AuditDirectory(root, null);
                    ctx.Check(HasError(report, "haze_order"),
                        "启用 haze 时必须 start < end");
                }
                finally
                {
                    Cleanup(parent);
                }
            });

            ctx.Run("IndependentAuditor：shadowFallOffFactor 必须对照原版", delegate
            {
                string parent = NewTemp("audit_shadow");
                try
                {
                    string pak = Path.Combine(parent, "gamelogic.pak");
                    string original =
                        "{environment {shadowFallOffFactor 1.0}}\n";
                    using (ZipArchive zip = ZipFile.Open(pak, ZipArchiveMode.Create))
                    {
                        WriteZipEntry(zip, "set/environment/test.set", original);
                    }
                    using (PakReader fake = new PakReader(pak))
                    {
                        string root = Path.Combine(parent, "mod");
                        MakeManagedFixture(root, "Shadow");
                        string environment = Path.Combine(
                            root, "resource", "set", "environment", "test.set");
                        Write(environment, original);
                        ResignManifest(root);
                        AuditReport report = IndependentAuditor.AuditDirectory(
                            root, fake);
                        ctx.Check(report.Passed, "未改动 shadow 时应通过："
                            + string.Join("；", report.Errors.ToArray()));

                        string text = File.ReadAllText(environment);
                        GemNode tree = GemParser.Parse(text);
                        GemNode shadow = null;
                        foreach (GemNode node in tree.Walk())
                        {
                            if (string.Equals(
                                node.Key, "shadowFallOffFactor", StringComparison.Ordinal)
                                && node.Args.Count > 0)
                            {
                                shadow = node;
                                break;
                            }
                        }
                        ctx.Check(shadow != null,
                            "shadowFallOffFactor 节点缺少参数");
                        GemToken token = shadow.Args[0];
                        text = text.Substring(0, token.Start) + "0.5"
                            + text.Substring(token.End);
                        File.WriteAllText(
                            environment, text, new UTF8Encoding(false));
                        ResignManifest(root);
                        report = IndependentAuditor.AuditDirectory(root, fake);
                        ctx.Check(HasError(report, "environment_shadow"),
                            "shadowFallOffFactor 改动必须被拦截");
                    }
                }
                finally
                {
                    Cleanup(parent);
                }
            });

            ctx.Run("IndependentAuditor：LOD 总览 shadowFallOffFactor 改动与删行硬拦截", delegate
            {
                string parent = NewTemp("audit_lod_shadow");
                try
                {
                    string manualOriginal =
                        "{lod\n  {manual {shadowFallOffFactor 1.0}}\n"
                        + "  {manual {shadowFallOffFactor 0.5}}\n}\n";
                    string zoomOriginal =
                        "{lod\n  {zoom {shadowFallOffFactor 0.8}}\n}\n";
                    string pak = Path.Combine(parent, "gamelogic.pak");
                    using (ZipArchive zip = ZipFile.Open(
                        pak, ZipArchiveMode.Create))
                    {
                        WriteZipEntry(zip,
                            "set/level_of_detail_manual.set", manualOriginal);
                        WriteZipEntry(zip,
                            "set/level_of_detail_zoom.set", zoomOriginal);
                    }
                    using (PakReader fake = new PakReader(pak))
                    {
                        string root = Path.Combine(parent, "mod");
                        MakeManagedFixture(root, "LOD Shadow");
                        string manualPath = Path.Combine(
                            root, "resource", "set",
                            "level_of_detail_manual.set");
                        string zoomPath = Path.Combine(
                            root, "resource", "set",
                            "level_of_detail_zoom.set");
                        Write(manualPath, manualOriginal);
                        Write(zoomPath, zoomOriginal);
                        ResignManifest(root);
                        AuditReport report = IndependentAuditor.AuditDirectory(
                            root, fake);
                        ctx.Check(report.Passed,
                            "未改动时两个 LOD 总览必须通过："
                            + string.Join("；", report.Errors.ToArray()));

                        string changedManual = manualOriginal.Replace(
                            "shadowFallOffFactor 1.0",
                            "shadowFallOffFactor 1.25");
                        ctx.Check(changedManual != manualOriginal,
                            "测试夹具必须能修改 manual 的 shadowFallOffFactor 数值");
                        Write(manualPath, changedManual);
                        ResignManifest(root);
                        report = IndependentAuditor.AuditDirectory(root, fake);
                        ctx.Check(HasError(report, "lod_shadow_falloff"),
                            "修改 manual 数值必须被 lod_shadow_falloff 硬拦截");

                        Write(manualPath, manualOriginal);
                        string deletedManual = manualOriginal.Replace(
                            "  {manual {shadowFallOffFactor 0.5}}\n",
                            string.Empty);
                        ctx.Check(deletedManual != manualOriginal,
                            "测试夹具必须能删除 manual 的 shadowFallOffFactor 整行");
                        Write(manualPath, deletedManual);
                        ResignManifest(root);
                        report = IndependentAuditor.AuditDirectory(root, fake);
                        ctx.Check(HasError(report, "lod_shadow_falloff"),
                            "删除 manual 整行必须被 lod_shadow_falloff 硬拦截");

                        Write(manualPath, manualOriginal);
                        string changedZoom = zoomOriginal.Replace(
                            "shadowFallOffFactor 0.8",
                            "shadowFallOffFactor 0.9");
                        ctx.Check(changedZoom != zoomOriginal,
                            "测试夹具必须能修改 zoom 的 shadowFallOffFactor 数值");
                        Write(zoomPath, changedZoom);
                        ResignManifest(root);
                        report = IndependentAuditor.AuditDirectory(root, fake);
                        ctx.Check(HasError(report, "lod_shadow_falloff"),
                            "修改 zoom 数值必须被 lod_shadow_falloff 硬拦截");

                        Write(zoomPath, zoomOriginal);
                        string deletedZoom = zoomOriginal.Replace(
                            "  {zoom {shadowFallOffFactor 0.8}}\n",
                            string.Empty);
                        ctx.Check(deletedZoom != zoomOriginal,
                            "测试夹具必须能删除 zoom 的 shadowFallOffFactor 整行");
                        Write(zoomPath, deletedZoom);
                        ResignManifest(root);
                        report = IndependentAuditor.AuditDirectory(root, fake);
                        ctx.Check(HasError(report, "lod_shadow_falloff"),
                            "删除 zoom 整行必须被 lod_shadow_falloff 硬拦截");

                        Write(zoomPath, zoomOriginal);
                        ResignManifest(root);
                        report = IndependentAuditor.AuditDirectory(root, fake);
                        ctx.Check(report.Passed,
                            "恢复原值后必须重新通过："
                            + string.Join("；", report.Errors.ToArray()));
                    }
                }
                finally
                {
                    Cleanup(parent);
                }
            });
        }

        /// <summary>使用真实 PAK 夹具覆盖 14 类锁定 LOD、安全装饰 LOD 与 dummygrass。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunAuditorRealPakRedlines(TestContext ctx)
        {
            string game = FindRealGame();
            if (game == null)
            {
                ctx.Skip("缺少真实 gamelogic.pak，跳过独立审计 LOD/环境红线测试");
                return;
            }
            using (PakReader reader = new PakReader(Path.Combine(
                game, "resource", "gamelogic.pak")))
            {
                FrameTuneConfig cfg = Presets.GetPreset("light");
                cfg.Meta.ModName = "GOHFT_Audit_Redline";
                cfg.Meta.InstallToGameMods = false;
                string parent = NewTemp("audit_real");
                try
                {
                    cfg.Meta.OutputDir = parent;
                    PublishResult published = AtomicPublisher.Publish(cfg, reader);
                    string baseDir = published.TargetDirectory;

                    ctx.Run("IndependentAuditor：14 类锁定 LOD 源码切片不可改动", delegate
                    {
                        string caseDir = Path.Combine(parent, "case_locked_lod");
                        CopyDirectory(baseDir, caseDir);
                        string path = Path.Combine(
                            caseDir, "resource", "set", "level_of_detail.inc");
                        string text = File.ReadAllText(path);
                        int index = text.IndexOf(
                            "{\"human\"", StringComparison.Ordinal);
                        ctx.Check(index >= 0, "真实 LOD 缺少 human 类");
                        text = text.Insert(index + 1, " ");
                        File.WriteAllText(path, text, new UTF8Encoding(false));
                        ResignManifest(caseDir);
                        AuditReport report = IndependentAuditor.AuditDirectory(
                            caseDir, reader);
                        ctx.Check(HasError(report, "lod_locked_changed"),
                            "锁定 LOD 类字节变化必须被拦截");
                    });

                    ctx.Run("IndependentAuditor：12 类安全装饰 LOD 首段 >= 100", delegate
                    {
                        string caseDir = Path.Combine(parent, "case_safe_lod");
                        CopyDirectory(baseDir, caseDir);
                        string path = Path.Combine(
                            caseDir, "resource", "set", "level_of_detail.inc");
                        string text = File.ReadAllText(path);
                        GemNode root = GemParser.Parse(text);
                        GemNode classNode = null;
                        for (int index = 0; index < root.Children.Count; index++)
                        {
                            GemNode node = root.Children[index];
                            if (string.Equals(node.Kind, "brace", StringComparison.Ordinal)
                                && LodConfig.SafeDecorLodClasses.Contains(node.Identifier)
                                && node.ChildrenNamed("distance").Count > 0)
                            {
                                classNode = node;
                                break;
                            }
                        }
                        ctx.Check(classNode != null, "真实 LOD 缺少安全装饰类");
                        GemNode firstDistance = classNode.ChildrenNamed("distance")[0];
                        GemNode number = null;
                        foreach (GemNode node in firstDistance.Walk())
                        {
                            if (string.Equals(node.Kind, "paren", StringComparison.Ordinal)
                                && (string.Equals(node.Key, "d", StringComparison.Ordinal)
                                    || string.Equals(node.Key, "d2", StringComparison.Ordinal)))
                            {
                                number = node;
                                break;
                            }
                        }
                        ctx.Check(number != null, "安全装饰 distance 缺少 d/d2");
                        GemToken token = number.Args[0];
                        text = text.Substring(0, token.Start) + "50"
                            + text.Substring(token.End);
                        File.WriteAllText(path, text, new UTF8Encoding(false));
                        ResignManifest(caseDir);
                        AuditReport report = IndependentAuditor.AuditDirectory(
                            caseDir, reader);
                        ctx.Check(HasError(report, "lod_safe_distance"),
                            "安全装饰 LOD 首段小于 100 必须被拦截");
                    });

                    ctx.Run("IndependentAuditor：dummygrass 定义不可改动", delegate
                    {
                        string caseDir = Path.Combine(parent, "case_dummy_grass");
                        CopyDirectory(baseDir, caseDir);
                        string path = Path.Combine(
                            caseDir, "resource", "set", "grass", "west.inc");
                        ctx.Check(File.Exists(path), "真实草地文件不存在");
                        string text = File.ReadAllText(path);
                        int index = text.IndexOf("dummygrass", StringComparison.Ordinal);
                        ctx.Check(index >= 0, "真实草地缺少 dummygrass");
                        int open = text.LastIndexOf('{', index);
                        ctx.Check(open >= 0, "dummygrass 缺少定义块");
                        text = text.Insert(open + 1, " ");
                        File.WriteAllText(path, text, new UTF8Encoding(false));
                        ResignManifest(caseDir);
                        AuditReport report = IndependentAuditor.AuditDirectory(
                            caseDir, reader);
                        ctx.Check(HasError(report, "grass_dummygrass_changed"),
                            "dummygrass 字节变化必须被拦截");
                    });
                }
                finally
                {
                    Cleanup(parent);
                }
            }
        }

        /// <summary>覆盖展开文件、ZIP 归档、损坏归档与自身跳过。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunConflictScannerTests(TestContext ctx)
        {
            ctx.Run("ConflictScanner：展开与 .pat/.zip 精确命中并跳过自身", delegate
            {
                string root = NewTemp("conflict");
                try
                {
                    string local = Path.Combine(root, "mods");
                    string workshop = Path.Combine(root, "workshop");
                    Directory.CreateDirectory(local);
                    Directory.CreateDirectory(workshop);

                    string expanded = Path.Combine(local, "Expanded");
                    Write(Path.Combine(expanded, "mod.info"),
                        "{mod {name \"Expanded Mod\"} {desc \"x\"}}\n");
                    Write(Path.Combine(
                        expanded, "resource", "set", "entitymanager.set"),
                        "{entitymanager}\n");
                    Write(Path.Combine(
                        expanded, "resource", "set", "environment",
                        "goh", "west", "wip", "summer", "day_1.set"),
                        "{environment}\n");
                    Write(Path.Combine(
                        expanded, "localizations", "default", "interface",
                        "text", "x.pot"), "unrelated\n");

                    string archived = Path.Combine(workshop, "123");
                    Write(Path.Combine(archived, "mod.info"),
                        "{mod {name \"Archive Mod\"} {desc \"x\"}}\n");
                    using (ZipArchive zip = ZipFile.Open(
                        Path.Combine(archived, "pack.pat"), ZipArchiveMode.Create))
                    {
                        WriteZipEntry(zip, "resource/set/fxmanager.set",
                            "{fxmanager}\n");
                        WriteZipEntry(zip, "resource/set/grass/west.inc",
                            "{\"west\"}\n");
                    }
                    using (ZipArchive zip = ZipFile.Open(
                        Path.Combine(archived, "pack.zip"), ZipArchiveMode.Create))
                    {
                        WriteZipEntry(zip, "resource/set/level_of_detail.inc",
                            "{lod}\n");
                    }
                    using (ZipArchive zip = ZipFile.Open(
                        Path.Combine(archived, "pack.pak"), ZipArchiveMode.Create))
                    {
                        WriteZipEntry(zip,
                            "resource/set/environment/archive.set",
                            "{environment}\n");
                    }
                    Directory.CreateDirectory(Path.Combine(archived, "resource"));
                    using (ZipArchive zip = ZipFile.Open(
                        Path.Combine(archived, "resource", "nested.pak"),
                        ZipArchiveMode.Create))
                    {
                        WriteZipEntry(zip, "resource/set/entitymanager.set",
                            "{nested}\n");
                    }

                    string broken = Path.Combine(workshop, "456");
                    Write(Path.Combine(broken, "mod.info"),
                        "{mod {name \"Broken\"} {desc \"x\"}}\n");
                    File.WriteAllBytes(
                        Path.Combine(broken, "bad.pak"), new byte[] { 1, 2, 3, 4 });

                    FrameTuneConfig cfg = Presets.GetPreset("medium");
                    string self = Path.Combine(local, cfg.Meta.ModName);
                    MakeManagedFixture(self, "Self");
                    Write(Path.Combine(
                        self, "resource", "set", "entitymanager.set"),
                        "{entitymanager}\n");
                    ResignManifest(self);

                    List<string> planned = new List<string>();
                    planned.Add("resource/set/entitymanager.set");
                    planned.Add("resource/set/environment/goh/west/wip/summer/day_1.set");
                    planned.Add("resource/set/fxmanager.set");
                    planned.Add("resource/set/grass/west.inc");
                    planned.Add("resource/set/level_of_detail.inc");
                    planned.Add("resource/set/environment/archive.set");
                    ConflictScanResult report = ConflictScanner.Scan(
                        cfg, null, null, local, workshop, planned);

                    ctx.AreEqual(3, report.ScannedMods,
                        "应扫描 3 个模组并跳过自身托管目录");
                    ctx.Check(report.Warnings.Count > 0,
                        "损坏归档应产生非致命警告");
                    bool badWarning = false;
                    for (int index = 0; index < report.Warnings.Count; index++)
                    {
                        if (report.Warnings[index].IndexOf(
                            "bad.pak", StringComparison.Ordinal) >= 0)
                        {
                            badWarning = true;
                        }
                    }
                    ctx.Check(badWarning, "损坏 bad.pak 应产生警告");

                    ConflictMod expandedMod = FindConflict(report, "Expanded Mod");
                    ctx.Check(expandedMod != null, "应发现 Expanded Mod");
                    ctx.AreEqual("local", expandedMod.Source, "Expanded 来源错误");
                    ctx.AreEqual(1, ModuleCount(expandedMod, "M1"), "M1 命中数错误");
                    ctx.AreEqual(1, ModuleCount(expandedMod, "M2"), "M2 命中数错误");

                    ConflictMod archiveMod = FindConflict(report, "Archive Mod");
                    ctx.Check(archiveMod != null, "应发现 Archive Mod");
                    ctx.AreEqual("workshop", archiveMod.Source, "Archive 来源错误");
                    ctx.AreEqual(1, ModuleCount(archiveMod, "M1"), "M1 命中数错误");
                    ctx.AreEqual(1, ModuleCount(archiveMod, "M4"), "M4 命中数错误");
                    ctx.AreEqual(1, ModuleCount(archiveMod, "M5"), "M5 命中数错误");
                    ctx.AreEqual(1, ModuleCount(archiveMod, "M6"), "M6 命中数错误");
                    ctx.AreEqual(1, ModuleCount(archiveMod, "M2"),
                        "resource 内嵌归档必须按 resource/ 挂载并命中 M2");
                    ctx.Check(report.TotalConflicts >= 4, "冲突总数错误");
                }
                finally
                {
                    Cleanup(root);
                }
            });

            ctx.Run("ConflictScanner：resource/*.pak 与根级 .pat 精确检出 M2/M6", delegate
            {
                string root = NewTemp("conflict_resource_archive");
                try
                {
                    string local = Path.Combine(root, "mods");
                    Directory.CreateDirectory(local);
                    string mod = Path.Combine(local, "Archived_Overhaul");
                    Write(Path.Combine(mod, "mod.info"),
                        "{mod {name \"Archived Overhaul\"} {desc \"x\"}}\n");
                    string resource = Path.Combine(mod, "resource");
                    Directory.CreateDirectory(resource);
                    using (ZipArchive zip = ZipFile.Open(
                        Path.Combine(resource, "overhaul.pak"),
                        ZipArchiveMode.Create))
                    {
                        WriteZipEntry(zip, "set/entitymanager.set",
                            "{entitymanager}\n");
                    }
                    using (ZipArchive zip = ZipFile.Open(
                        Path.Combine(mod, "patch.pat"),
                        ZipArchiveMode.Create))
                    {
                        WriteZipEntry(zip, "set/fxmanager.set",
                            "{fxmanager}\n");
                    }
                    File.WriteAllBytes(
                        Path.Combine(mod, "broken.pak"),
                        new byte[] { 1, 2, 3, 4 });

                    FrameTuneConfig cfg = Presets.GetPreset("medium");
                    List<string> planned = new List<string>();
                    planned.Add("resource/set/entitymanager.set");
                    planned.Add("resource/set/fxmanager.set");
                    ConflictScanResult report = ConflictScanner.Scan(
                        cfg, null, null, local, null, planned);

                    ctx.AreEqual(1, report.ScannedMods,
                        "应扫描 1 个归档模组");
                    ConflictMod conflict = FindConflict(
                        report, "Archived Overhaul");
                    ctx.Check(conflict != null, "应发现归档模组冲突");
                    ctx.AreEqual(1, ModuleCount(conflict, "M2"),
                        "resource/overhaul.pak 必须精确命中 M2");
                    ctx.AreEqual(1, ModuleCount(conflict, "M6"),
                        "根级 patch.pat 必须精确命中 M6");
                    ctx.AreEqual(0, ModuleCount(conflict, "M1"),
                        "不得把 M2/M6 归档误报为 M1");

                    bool brokenWarning = false;
                    for (int index = 0; index < report.Warnings.Count; index++)
                    {
                        if (report.Warnings[index].IndexOf(
                            "broken.pak", StringComparison.Ordinal) >= 0)
                        {
                            brokenWarning = true;
                            break;
                        }
                    }
                    ctx.Check(brokenWarning,
                        "损坏归档必须只记录 broken.pak 警告而不崩溃");
                }
                finally
                {
                    Cleanup(root);
                }
            });
        }

        /// <summary>把文本写入 ZIP 归档条目。</summary>
        /// <param name="archive">归档。</param>
        /// <param name="name">条目名。</param>
        /// <param name="text">文本。</param>
        private static void WriteZipEntry(ZipArchive archive, string name, string text)
        {
            ZipArchiveEntry entry = archive.CreateEntry(name);
            using (Stream stream = entry.Open())
            using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                writer.Write(text);
            }
        }

        /// <summary>按可读名称查找冲突模组。</summary>
        /// <param name="report">扫描结果。</param>
        /// <param name="name">模组名。</param>
        /// <returns>冲突模组或 null。</returns>
        private static ConflictMod FindConflict(ConflictScanResult report, string name)
        {
            for (int index = 0; index < report.Conflicts.Count; index++)
            {
                if (string.Equals(report.Conflicts[index].Name, name,
                    StringComparison.Ordinal))
                {
                    return report.Conflicts[index];
                }
            }
            return null;
        }

        /// <summary>返回某模块的冲突路径数量。</summary>
        /// <param name="mod">冲突模组。</param>
        /// <param name="code">模块代码。</param>
        /// <returns>路径数量。</returns>
        private static int ModuleCount(ConflictMod mod, string code)
        {
            for (int index = 0; index < mod.Modules.Count; index++)
            {
                if (string.Equals(mod.Modules[index].ModuleCode, code,
                    StringComparison.Ordinal))
                {
                    return mod.Modules[index].Count;
                }
            }
            return 0;
        }

        /// <summary>覆盖发布、自动建 mods、覆盖、回滚、外源拦截与安全清理。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunPublisherTests(TestContext ctx)
        {
            string game = FindRealGame();
            if (game == null)
            {
                ctx.Skip("缺少真实 gamelogic.pak，跳过原子发布测试");
                return;
            }
            using (PakReader reader = new PakReader(Path.Combine(
                game, "resource", "gamelogic.pak")))
            {
                ctx.Run("AtomicPublisher：自定义目录首次发布与覆盖发布", delegate
                {
                    string parent = NewTemp("publish_custom");
                    try
                    {
                        FrameTuneConfig cfg = Presets.GetPreset("light");
                        cfg.Meta.ModName = "GOHFT_Publish_Custom";
                        cfg.Meta.InstallToGameMods = false;
                        cfg.Meta.OutputDir = parent;
                        PublishResult first = AtomicPublisher.Publish(cfg, reader);
                        ctx.Check(first.AuditReport.Passed, "首次发布审计必须通过");
                        ctx.Check(!first.ReplacedExisting, "首次发布不应报告替换");
                        ctx.Check(Directory.Exists(first.TargetDirectory), "目标目录不存在");
                        ctx.Check(File.Exists(Path.Combine(
                            first.TargetDirectory, "mod.info")), "缺少 mod.info");
                        ctx.Check(File.Exists(Path.Combine(
                            first.TargetDirectory,
                            ManifestService.ManifestFileName)), "缺少归属清单");
                        ctx.Check(first.FileCount > 500, "发布文件数异常");
                        ctx.Check(first.TotalBytes > 0, "发布字节数异常");
                        ManifestService.VerifyManifest(first.TargetDirectory);
                        ctx.Check(!HasTempSibling(parent), "首次发布不得残留临时目录");

                        Dictionary<string, byte[]> before = Snapshot(
                            first.TargetDirectory);
                        cfg.Meta.Description = "second version";
                        PublishResult second = AtomicPublisher.Publish(cfg, reader);
                        ctx.Check(second.ReplacedExisting, "覆盖发布必须报告替换");
                        ctx.Check(second.AuditReport.Passed, "覆盖发布审计必须通过");
                        ctx.Check(Snapshot(second.TargetDirectory).Count == before.Count,
                            "覆盖后文件数异常");
                        ctx.Check(!HasTempSibling(parent), "覆盖发布不得残留临时目录");
                    }
                    finally
                    {
                        Cleanup(parent);
                    }
                });

                ctx.Run("AtomicPublisher：安装到游戏 mods 时安全自动创建目录", delegate
                {
                    string fakeGame = NewTemp("publish_game");
                    try
                    {
                        Directory.CreateDirectory(Path.Combine(
                            fakeGame, "resource"));
                        File.WriteAllBytes(Path.Combine(
                            fakeGame, "resource", "gamelogic.pak"),
                            new byte[] { 0x50, 0x4B, 0x03, 0x04 });
                        FrameTuneConfig cfg = Presets.GetPreset("light");
                        cfg.Meta.ModName = "GOHFT_Publish_Game";
                        cfg.Meta.InstallToGameMods = true;
                        PublishResult result = AtomicPublisher.Publish(
                            cfg, reader, fakeGame);
                        ctx.Check(result.AuditReport.Passed, "游戏目录发布审计必须通过");
                        ctx.Check(result.InstallMode == ManifestService.InstallModeGameMods,
                            "安装模式标记错误");
                        ctx.Check(Directory.Exists(Path.Combine(fakeGame, "mods")),
                            "应自动创建 mods 目录");
                        ctx.AreEqual(Path.Combine(fakeGame, "mods",
                            cfg.Meta.ModName), result.TargetDirectory,
                            "发布目标目录错误");
                    }
                    finally
                    {
                        Cleanup(fakeGame);
                    }
                });

                ctx.Run("AtomicPublisher：after_backup/before_commit/after_commit 回滚", delegate
                {
                    string parent = NewTemp("publish_rollback");
                    try
                    {
                        FrameTuneConfig cfg = Presets.GetPreset("light");
                        cfg.Meta.ModName = "GOHFT_Publish_Rollback";
                        cfg.Meta.InstallToGameMods = false;
                        cfg.Meta.OutputDir = parent;
                        cfg.Meta.Description = "first";
                        PublishResult first = AtomicPublisher.Publish(cfg, reader);
                        Dictionary<string, byte[]> before = Snapshot(
                            first.TargetDirectory);
                        string[] stages = new string[]
                        {
                            "after_backup", "before_commit", "after_commit"
                        };
                        for (int index = 0; index < stages.Length; index++)
                        {
                            string stage = stages[index];
                            cfg.Meta.Description = "second " + stage;
                            Action<string> hook = delegate(string current)
                            {
                                if (string.Equals(current, stage, StringComparison.Ordinal))
                                {
                                    throw new InvalidOperationException(
                                        "injected " + stage);
                                }
                            };
                            ctx.Throws<InvalidOperationException>(delegate
                            {
                                AtomicPublisher.Publish(cfg, reader, null, hook);
                            }, stage + " 故障必须向上抛出");
                            AssertSameSnapshot(ctx, before, Snapshot(
                                first.TargetDirectory), stage + " 回滚");
                            ctx.Check(!HasTempSibling(parent),
                                stage + " 回滚后不得残留临时目录");
                        }
                    }
                    finally
                    {
                        Cleanup(parent);
                    }
                });

                ctx.Run("AtomicPublisher：外源同名目录硬拦截且字节零变化", delegate
                {
                    string parent = NewTemp("publish_foreign");
                    try
                    {
                        FrameTuneConfig cfg = Presets.GetPreset("light");
                        cfg.Meta.ModName = "GOHFT_Foreign_Target";
                        cfg.Meta.InstallToGameMods = false;
                        cfg.Meta.OutputDir = parent;
                        string target = Path.Combine(parent, cfg.Meta.ModName);
                        Write(Path.Combine(target, "mod.info"),
                            "{mod {name \"foreign\"} {desc \"keep\"}}\n");
                        Write(Path.Combine(target, "resource", "foreign.set"),
                            "{keep}\n");
                        Dictionary<string, byte[]> before = Snapshot(target);
                        ctx.Throws<ForeignModDirectoryException>(delegate
                        {
                            AtomicPublisher.Publish(cfg, reader);
                        }, "外源同名目录必须被硬拦截");
                        AssertSameSnapshot(ctx, before, Snapshot(target),
                            "外源目录");
                        ctx.Check(!HasTempSibling(parent),
                            "外源拦截后不得残留临时目录");
                    }
                    finally
                    {
                        Cleanup(parent);
                    }
                });

                ctx.Run("AtomicPublisher：ListManagedMods 静默跳过与安全删除拦截", delegate
                {
                    string parent = NewTemp("publish_manage");
                    try
                    {
                        FrameTuneConfig cfg = Presets.GetPreset("light");
                        cfg.Meta.ModName = "GOHFT_Managed";
                        cfg.Meta.InstallToGameMods = false;
                        cfg.Meta.OutputDir = parent;
                        PublishResult result = AtomicPublisher.Publish(cfg, reader);
                        ctx.Check(ManifestService.IsManagedModDirectory(
                            result.TargetDirectory), "发布目录应为有效托管目录");

                        string foreign = Path.Combine(parent, "foreign");
                        Write(Path.Combine(foreign, "mod.info"), "{mod}\n");
                        string broken = Path.Combine(parent, "broken");
                        MakeManagedFixture(broken, "Broken");
                        File.WriteAllText(Path.Combine(
                            broken, ManifestService.ManifestFileName),
                            "{bad json}\n", new UTF8Encoding(false));
                        File.WriteAllText(Path.Combine(parent, "stray.txt"), "keep");

                        List<string> listed = AtomicPublisher.ListManagedMods(parent);
                        ctx.AreEqual(1, listed.Count, "只应列出有效托管目录");
                        ctx.AreEqual(result.TargetDirectory, listed[0],
                            "托管目录列表错误");
                        ctx.Throws<ForeignModDirectoryException>(delegate
                        {
                            AtomicPublisher.RemoveManagedMod(foreign);
                        }, "外源目录删除必须被拦截");
                        ctx.Throws<ForeignModDirectoryException>(delegate
                        {
                            AtomicPublisher.RemoveManagedMod(broken);
                        }, "损坏清单目录删除必须被拦截");
                        ctx.Check(Directory.Exists(foreign), "外源目录不得被删除");
                        ctx.Check(Directory.Exists(broken), "损坏目录不得被删除");
                        AtomicPublisher.RemoveManagedMod(result.TargetDirectory);
                        ctx.Check(!Directory.Exists(result.TargetDirectory),
                            "有效托管目录应被安全删除");
                    }
                    finally
                    {
                        Cleanup(parent);
                    }
                });

                ctx.Run("AtomicPublisher：链接目标与链接根目录被拒绝", delegate
                {
                    string parent = NewTemp("publish_link");
                    try
                    {
                        string actual = Path.Combine(parent, "actual");
                        Directory.CreateDirectory(actual);
                        string link = Path.Combine(parent, "linked");
                        bool created;
                        try
                        {
                            created = TryCreateDirectoryLink(link, actual);
                        }
                        catch (Exception)
                        {
                            created = false;
                        }
                        if (!created)
                        {
                            ctx.Skip("当前账户无法创建目录符号链接，跳过发布链接测试");
                            return;
                        }
                        FrameTuneConfig cfg = Presets.GetPreset("light");
                        cfg.Meta.ModName = "GOHFT_Link";
                        cfg.Meta.InstallToGameMods = false;
                        cfg.Meta.OutputDir = link;
                        ctx.Throws<UnsafePathException>(delegate
                        {
                            AtomicPublisher.Publish(cfg, reader);
                        }, "链接输出根目录必须被拒绝");
                        ctx.Throws<UnsafePathException>(delegate
                        {
                            AtomicPublisher.RemoveManagedMod(link);
                        }, "链接目录不得被安全清理");
                        if (Directory.Exists(link))
                        {
                            Directory.Delete(link, false);
                        }
                    }
                    finally
                    {
                        Cleanup(parent);
                    }
                });
            }
        }

        /// <summary>覆盖 AppConfigStore 容错与 Localization 双语契约。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunConfigAndLocalizationTests(TestContext ctx)
        {
            ctx.Run("AppConfigStore：往返、缺失、损坏与非法语言容错", delegate
            {
                string root = NewTemp("config");
                try
                {
                    string path = Path.Combine(root, "GOHFrameTune", "config.ini");
                    AppConfigStore store = new AppConfigStore(path);
                    AppConfig config = new AppConfig();
                    config.GameDir = @"C:\Games\GoH";
                    config.InstallToGameMods = false;
                    config.OutputDir = @"D:\Export\Mods";
                    config.Language = "en-US";
                    ctx.Check(store.Save(config), "保存配置应成功");
                    AppConfig loaded = store.Load();
                    ctx.AreEqual(config.GameDir, loaded.GameDir, "game_dir 往返错误");
                    ctx.AreEqual(false, loaded.InstallToGameMods,
                        "install_to_game_mods 往返错误");
                    ctx.AreEqual(config.OutputDir, loaded.OutputDir,
                        "output_dir 往返错误");
                    ctx.AreEqual("en-US", loaded.Language, "language 往返错误");
                    ctx.Check(!store.Save(null), "保存 null 应返回 false");

                    File.WriteAllBytes(path, new byte[] { 0xFF, 0xFE, 0x00 });
                    AppConfig fallback = store.Load();
                    ctx.AreEqual("zh-CN", fallback.Language, "损坏配置应回退默认语言");
                    ctx.Check(fallback.InstallToGameMods,
                        "损坏配置应回退默认安装模式");

                    File.Delete(path);
                    AppConfig missing = store.Load();
                    ctx.AreEqual(string.Empty, missing.GameDir, "缺失配置应回退空路径");
                    ctx.AreEqual(true, missing.InstallToGameMods,
                        "缺失配置应回退默认安装模式");

                    AppConfig invalid = new AppConfig();
                    invalid.Language = "fr-FR";
                    ctx.Check(store.Save(invalid), "非法语言保存应被规范化");
                    ctx.AreEqual("zh-CN", store.Load().Language,
                        "非法语言应回退 zh-CN");
                    string[] temps = Directory.GetFiles(
                        Path.GetDirectoryName(path), "*.tmp");
                    ctx.AreEqual(0, temps.Length, "原子保存不得残留临时文件");
                }
                finally
                {
                    Cleanup(root);
                }
            });

            ctx.Run("AppConfigStore：主题、确认前扫描与自定义方案槽位", delegate
            {
                string root = NewTemp("config_theme_profiles");
                try
                {
                    string path = Path.Combine(root, "config.ini");
                    AppConfigStore store = new AppConfigStore(path);
                    AppConfig defaults = store.Load();
                    ctx.AreEqual(AppConfig.ThemeDark, defaults.Theme,
                        "默认主题必须是 dark");
                    ctx.AreEqual(false, defaults.AutoScanBeforeConfirm,
                        "默认确认前扫描必须关闭");
                    ctx.Check(defaults.CustomProfiles != null
                        && defaults.CustomProfiles.Count == 0,
                        "默认自定义方案必须为空");
                    ctx.AreEqual(12, SavedProfileSlot.MaxProfiles,
                        "方案槽位上限必须是 12");
                    ctx.AreEqual(40, SavedProfileSlot.MaxNameLength,
                        "方案名称上限必须是 40 字符");

                    string goodCode = Presets.EncodeShareCode(
                        Presets.GetPreset("light"));
                    string sanitized = SavedProfileSlot.SanitizeName(
                        "  夜战\r\n高帧率\t方案   A  ");
                    ctx.AreEqual("夜战 高帧率 方案 A", sanitized,
                        "方案名称必须压平为单行并折叠空白");
                    ctx.Check(sanitized.IndexOf('\r') < 0
                        && sanitized.IndexOf('\n') < 0
                        && sanitized.IndexOf('\t') < 0,
                        "方案名称不得包含任何换行或制表符");
                    ctx.AreEqual(40,
                        SavedProfileSlot.SanitizeName(new string('X', 60)).Length,
                        "超长方案名称必须截断到 40 字符");

                    AppConfig light = new AppConfig();
                    light.Theme = AppConfig.ThemeLight;
                    light.AutoScanBeforeConfirm = true;
                    light.CustomProfiles.Add(new SavedProfileSlot(
                        "夜战高帧率", goodCode, new DateTime(
                            2026, 12, 1, 8, 30, 0, DateTimeKind.Utc)));
                    ctx.Check(store.Save(light), "主题与方案保存应成功");
                    AppConfig loaded = store.Load();
                    ctx.AreEqual(AppConfig.ThemeLight, loaded.Theme,
                        "light 主题必须能往返");
                    ctx.AreEqual(true, loaded.AutoScanBeforeConfirm,
                        "AutoScanBeforeConfirm 必须能往返");
                    ctx.AreEqual(1, loaded.CustomProfiles.Count,
                        "方案槽位数量往返错误");
                    ctx.AreEqual("夜战高帧率",
                        loaded.CustomProfiles[0].Name, "方案名称往返错误");
                    ctx.AreEqual(goodCode,
                        loaded.CustomProfiles[0].ShareCode, "方案分享码往返错误");
                    ctx.Check(light.CustomProfiles[0].SavedAtUtc
                        == loaded.CustomProfiles[0].SavedAtUtc,
                        "方案保存时间往返错误");

                    File.WriteAllText(path,
                        "[GOHFrameTune]\ntheme=neon\n", new UTF8Encoding(false));
                    ctx.AreEqual(AppConfig.ThemeDark, store.Load().Theme,
                        "未知主题必须安全回退 dark");

                    AppConfig many = new AppConfig();
                    for (int index = 0; index < 14; index++)
                    {
                        many.CustomProfiles.Add(new SavedProfileSlot(
                            "槽位" + index.ToString(CultureInfo.InvariantCulture),
                            goodCode, DateTime.UtcNow));
                    }
                    ctx.Check(store.Save(many), "超过上限的方案保存应成功截断");
                    AppConfig capped = store.Load();
                    ctx.AreEqual(12, capped.CustomProfiles.Count,
                        "持久化时必须严格限制为 12 条方案");
                    ctx.AreEqual("槽位0", capped.CustomProfiles[0].Name,
                        "截断后必须保留最早的方案");
                    ctx.AreEqual("槽位11", capped.CustomProfiles[11].Name,
                        "截断后最后一条必须是第 12 条");

                    StringBuilder tampered = new StringBuilder();
                    tampered.Append("[GOHFrameTune]\n");
                    tampered.Append("theme=LIGHT\n");
                    tampered.Append("custom_profile_count=4\n");
                    tampered.Append("custom_profile_0_name=可用方案\n");
                    tampered.Append("custom_profile_0_code=");
                    tampered.Append(goodCode);
                    tampered.Append('\n');
                    tampered.Append("custom_profile_1_name=篡改方案\n");
                    tampered.Append("custom_profile_1_code=GOHFT2:AAAA.bad\n");
                    tampered.Append("custom_profile_2_name=\n");
                    tampered.Append("custom_profile_2_code=GOHFT1:BBBB.bad\n");
                    tampered.Append("custom_profile_3_name=空代码\n");
                    tampered.Append("custom_profile_3_code=\n");
                    File.WriteAllText(
                        path, tampered.ToString(), new UTF8Encoding(false));
                    AppConfig isolated = store.Load();
                    ctx.AreEqual(AppConfig.ThemeLight, isolated.Theme,
                        "主题大小写必须规范化");
                    ctx.AreEqual(1, isolated.CustomProfiles.Count,
                        "损坏或篡改 ShareCode 必须静默跳过且不崩溃");
                    ctx.AreEqual("可用方案", isolated.CustomProfiles[0].Name,
                        "合法方案必须被保留");
                    ctx.AreEqual(goodCode, isolated.CustomProfiles[0].ShareCode,
                        "合法方案分享码不得被篡改");
                    string[] temps = Directory.GetFiles(root, "*.tmp");
                    ctx.AreEqual(0, temps.Length,
                        "配置保存不得残留临时文件");
                }
                finally
                {
                    Cleanup(root);
                }
            });

            ctx.Run("Localization：中英双语完整、按钮与安装模式文案精确", delegate
            {
                ctx.AreEqual("确认并安装 Mod",
                    Localization.Get("zh-CN", "button.generate_install"),
                    "中文主按钮文案错误");
                ctx.AreEqual("Confirm & Install Mod",
                    Localization.Get("en-US", "button.generate_install"),
                    "英文主按钮文案错误");
                ctx.AreEqual("确认并导出 Mod",
                    Localization.Get("zh-CN", "button.confirm_export"),
                    "中文自定义导出主按钮文案错误");
                ctx.AreEqual("Confirm & Export Mod",
                    Localization.Get("en-US", "button.confirm_export"),
                    "英文自定义导出主按钮文案错误");
                ctx.AreEqual("安装到游戏 mods 目录（默认）",
                    Localization.Get("zh-CN", "install_mode.game_mods"),
                    "中文默认安装模式文案错误");
                ctx.AreEqual("导出到自定义目录",
                    Localization.Get("zh-CN", "install_mode.custom_output"),
                    "中文自定义安装模式文案错误");
                ctx.AreEqual("Install to the game mods directory (default)",
                    Localization.Get("en-US", "install_mode.game_mods"),
                    "英文默认安装模式文案错误");
                ctx.AreEqual("Export to a custom directory",
                    Localization.Get("en-US", "install_mode.custom_output"),
                    "英文自定义安装模式文案错误");
                ctx.AreEqual("GOH FrameTune — 地狱之门性能优化",
                    Localization.Get("zh-CN", "app.title"),
                    "中文顶栏标题文案错误");
                ctx.AreEqual(
                    "GOH FrameTune — Call to Arms - Gates of Hell: Ostfront Performance Tuner",
                    Localization.Get("en-US", "app.title"),
                    "英文顶栏标题文案错误");
                ctx.AreEqual("战争号令:地狱之门",
                    Localization.Get("zh-CN", "game.official_name"),
                    "中文官方全称错误");
                ctx.AreEqual("Call to Arms - Gates of Hell: Ostfront",
                    Localization.Get("en-US", "game.official_name"),
                    "英文官方全称错误");
                ctx.AreEqual("作者：otto karius",
                    Localization.Get("zh-CN", "about.author.line"),
                    "中文关于页作者行错误");
                ctx.AreEqual("Author: otto karius",
                    Localization.Get("en-US", "about.author.line"),
                    "英文关于页作者行错误");
                string aboutZh = Localization.Get("zh-CN", "about.intro");
                string aboutEn = Localization.Get("en-US", "about.intro");
                ctx.Check(aboutZh.IndexOf("大规模", StringComparison.Ordinal) < 0,
                    "定稿关于文案 A 不得出现“大规模”");
                ctx.Check(aboutEn.IndexOf(
                    "large battles", StringComparison.OrdinalIgnoreCase) < 0,
                    "定稿关于文案 A 英文不得出现 large battles");
                ctx.Check(aboutZh.IndexOf(
                    "《战争号令:地狱之门》", StringComparison.Ordinal) >= 0,
                    "中文关于文案必须使用官方全称");
                ctx.Check(aboutEn.IndexOf(
                    "Call to Arms - Gates of Hell: Ostfront",
                    StringComparison.Ordinal) >= 0,
                    "英文关于文案必须使用官方全称");
                Dictionary<string, string> zh =
                    Localization.Snapshot("zh-CN");
                Dictionary<string, string> en =
                    Localization.Snapshot("en-US");
                ctx.AreEqual(zh.Count, en.Count, "中英文键数量必须一致");
                foreach (KeyValuePair<string, string> pair in zh)
                {
                    ctx.Check(en.ContainsKey(pair.Key),
                        "英文表缺少键：" + pair.Key);
                    ctx.Check(pair.Value.Length > 0,
                        "中文值不得为空：" + pair.Key);
                    ctx.Check(en[pair.Key].Length > 0,
                        "英文值不得为空：" + pair.Key);
                }
                string[] required = new string[]
                {
                    "tab.env", "tab.entity", "tab.vegetation",
                    "tab.grass_lod", "tab.fx", "button.preflight",
                    "button.scan_conflicts", "button.import_json",
                    "button.export_json", "button.cleanup",
                    "status.published", "audit.passed", "conflict.none",
                    "module7.warning"
                };
                for (int index = 0; index < required.Length; index++)
                {
                    ctx.Check(zh.ContainsKey(required[index]),
                        "中文表缺少 GUI 键：" + required[index]);
                    ctx.Check(en.ContainsKey(required[index]),
                        "英文表缺少 GUI 键：" + required[index]);
                }
                ctx.AreEqual("Confirm & Install Mod",
                    new Localization("en-US")["button.generate_install"],
                    "实例索引器读取错误");
                ctx.AreEqual("确认并安装 Mod",
                    Localization.Get("fr-FR", "button.generate_install"),
                    "未知语言应回退简体中文");
                ctx.Check(Localization.IsSupported("zh-CN"),
                    "zh-CN 应被识别");
                ctx.Check(Localization.IsSupported("en-US"),
                    "en-US 应被识别");
                ctx.Check(!Localization.IsSupported("fr-FR"),
                    "fr-FR 不应被识别");
            });
        }

        /// <summary>按原始键名查找一条体检项；不存在时返回 null。</summary>
        /// <param name="report">体检报告。</param>
        /// <param name="key">options.set 原始键名。</param>
        /// <returns>匹配项或 null。</returns>
        private static OptionsDiagnosticItem FindDiagnosticItem(
            OptionsDiagnosticReport report, string key)
        {
            if (report == null || report.Items == null)
            {
                return null;
            }
            for (int index = 0; index < report.Items.Count; index++)
            {
                OptionsDiagnosticItem item = report.Items[index];
                if (item != null && string.Equals(
                    item.Key, key, StringComparison.Ordinal))
                {
                    return item;
                }
            }
            return null;
        }

        /// <summary>覆盖只读 options.set 体检的分级、容错与零改动红线。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunOptionsDiagnosticTests(TestContext ctx)
        {
            ctx.Run("OptionsDiagnostic：高/中/良分级与裸开关识别", delegate
            {
                string root = NewTemp("diag_classify");
                try
                {
                    string path = Path.Combine(root, "options.set");
                    Write(path,
                        "{options\n"
                        + "    {video\n"
                        + "        {adapter \"NVIDIA GeForce RTX 4090\"}\n"
                        + "        {window_mode \"fullscreen\"}\n"
                        + "        {antialiasing 8x}\n"
                        + "        {_ssao medium}\n"
                        + "        {water_quality off}\n"
                        + "        {bumpType parallax}\n"
                        + "        {shadow low}\n"
                        + "        {rim_light}\n"
                        + "        {specular}\n"
                        + "        {dof 1}\n"
                        + "        {glow 0}\n"
                        + "        {grass 1}\n"
                        + "        {vertical_sync 0}\n"
                        + "        {detail high}\n"
                        + "        {model_quality low}\n"
                        + "        {fx_quality medium}\n"
                        + "        {resolution\n"
                        + "            {mode \"2560x1440\"}\n"
                        + "        }\n"
                        + "    }\n"
                        + "}\n");
                    OptionsDiagnosticReport report =
                        OptionsDiagnostic.ScanFile(path);
                    ctx.AreEqual(true, report.Found,
                        "合法 options.set 必须 Found=true");
                    ctx.AreEqual(Path.GetFileName(root), report.ProfileName,
                        "Profile 名称必须来自父目录名");
                    ctx.AreEqual("NVIDIA GeForce RTX 4090", report.Adapter,
                        "显卡名称读取错误");
                    ctx.AreEqual("2560x1440", report.ResolutionText,
                        "分辨率读取错误");
                    ctx.AreEqual("fullscreen", report.WindowMode,
                        "窗口模式读取错误");
                    ctx.AreEqual(14, report.Items.Count,
                        "固定顺序的 14 个重点画质项必须全部出现");
                    ctx.AreEqual(4, report.HighCount, "高瓶颈数量错误");
                    ctx.AreEqual(5, report.MediumCount, "中等开销数量错误");
                    ctx.AreEqual(5, report.GoodCount, "良好数量错误");

                    ctx.Check(FindDiagnosticItem(report, "antialiasing").Severity
                        == DiagnosticSeverity.High, "8x 抗锯齿必须判为高");
                    ctx.Check(FindDiagnosticItem(report, "_ssao").Severity
                        == DiagnosticSeverity.Medium, "medium SSAO 必须判为中");
                    ctx.Check(FindDiagnosticItem(report, "water_quality").Severity
                        == DiagnosticSeverity.Good, "off 水面必须判为良好");
                    ctx.Check(FindDiagnosticItem(report, "bumpType").Severity
                        == DiagnosticSeverity.High, "parallax 必须判为高");
                    ctx.Check(FindDiagnosticItem(report, "shadow").Severity
                        == DiagnosticSeverity.Good, "low 阴影必须判为良好");
                    ctx.Check(FindDiagnosticItem(report, "grass").Severity
                        == DiagnosticSeverity.High, "开启草地必须判为高");
                    ctx.Check(FindDiagnosticItem(report, "detail").Severity
                        == DiagnosticSeverity.High, "high 细节必须判为高");
                    ctx.Check(FindDiagnosticItem(report, "model_quality").Severity
                        == DiagnosticSeverity.Good, "low 模型质量必须判为良好");
                    ctx.Check(FindDiagnosticItem(report, "fx_quality").Severity
                        == DiagnosticSeverity.Medium, "medium 特效必须判为中");

                    OptionsDiagnosticItem rim =
                        FindDiagnosticItem(report, "rim_light");
                    ctx.Check(rim != null, "裸开关 rim_light 必须被识别");
                    ctx.AreEqual("on", rim.CurrentValue,
                        "裸开关无值时必须规范为 on");
                    ctx.Check(rim.Severity == DiagnosticSeverity.Medium,
                        "开启 rim_light 必须判为中");
                    OptionsDiagnosticItem specular =
                        FindDiagnosticItem(report, "specular");
                    ctx.Check(specular != null, "裸开关 specular 必须被识别");
                    ctx.AreEqual("on", specular.CurrentValue,
                        "裸开关 specular 必须规范为 on");
                    ctx.Check(specular.RecommendationZh.Length > 0
                        && specular.RecommendationEn.Length > 0,
                        "诊断建议必须同时具备中英双语");
                }
                finally
                {
                    Cleanup(root);
                }
            });

            ctx.Run("OptionsDiagnostic：缺失节点安全跳过与损坏/缺失文件容错", delegate
            {
                string root = NewTemp("diag_tolerance");
                try
                {
                    string minimal = Path.Combine(root, "minimal.set");
                    Write(minimal,
                        "{options\n    {video\n"
                        + "        {adapter \"Minimal GPU\"}\n"
                        + "    }\n}\n");
                    OptionsDiagnosticReport empty =
                        OptionsDiagnostic.ScanFile(minimal);
                    ctx.AreEqual(true, empty.Found,
                        "存在 video 节点时 Found 必须为 true");
                    ctx.AreEqual(0, empty.Items.Count,
                        "缺失节点必须安全跳过，不得补造诊断项");
                    ctx.AreEqual(0, empty.HighCount + empty.MediumCount
                        + empty.GoodCount, "缺失节点时分级计数必须为零");

                    string noVideo = Path.Combine(root, "novideo.set");
                    Write(noVideo, "{options\n    {audio\n"
                        + "        {volume 50}\n    }\n}\n");
                    OptionsDiagnosticReport missingVideo =
                        OptionsDiagnostic.ScanFile(noVideo);
                    ctx.AreEqual(false, missingVideo.Found,
                        "缺少 video 节点必须 Found=false");
                    ctx.Check(missingVideo.ErrorMessage.IndexOf(
                        "未找到 options/video 节点", StringComparison.Ordinal) >= 0,
                        "缺少 video 节点必须返回中文错误");

                    string broken = Path.Combine(root, "broken.set");
                    Write(broken, "{options\n    {video\n"
                        + "        {antialiasing 8x}\n");
                    OptionsDiagnosticReport syntax =
                        OptionsDiagnostic.ScanFile(broken);
                    ctx.AreEqual(false, syntax.Found,
                        "损坏语法必须 Found=false");
                    ctx.Check(syntax.ErrorMessage.IndexOf(
                        "解析失败", StringComparison.Ordinal) >= 0,
                        "损坏语法必须返回中文解析错误");

                    string absent = Path.Combine(root, "absent.set");
                    OptionsDiagnosticReport missing =
                        OptionsDiagnostic.ScanFile(absent);
                    ctx.AreEqual(false, missing.Found,
                        "缺失文件必须 Found=false");
                    ctx.Check(missing.ErrorMessage.IndexOf(
                        "不存在", StringComparison.Ordinal) >= 0,
                        "缺失文件必须返回中文不存在提示");

                    OptionsDiagnosticReport blank =
                        OptionsDiagnostic.ScanFile(string.Empty);
                    ctx.AreEqual(false, blank.Found,
                        "空路径必须 Found=false");
                    ctx.Check(blank.ErrorMessage.IndexOf(
                        "不能为空", StringComparison.Ordinal) >= 0,
                        "空路径必须返回中文参数错误");
                }
                finally
                {
                    Cleanup(root);
                }
            });

            ctx.Run("OptionsDiagnostic：多 Profile 按最新 LastWriteTimeUtc 自动选择", delegate
            {
                string root = NewTemp("diag_profiles");
                try
                {
                    string older = Path.Combine(root, "1001");
                    string newer = Path.Combine(root, "2002");
                    string noOptions = Path.Combine(root, "3003");
                    Directory.CreateDirectory(older);
                    Directory.CreateDirectory(newer);
                    Directory.CreateDirectory(noOptions);
                    string olderFile = Path.Combine(older, "options.set");
                    string newerFile = Path.Combine(newer, "options.set");
                    Write(olderFile,
                        "{options {video {adapter \"Older GPU\"}}}\n");
                    Write(newerFile,
                        "{options {video {adapter \"Newer GPU\"}}}\n");
                    File.SetLastWriteTimeUtc(olderFile, new DateTime(
                        2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
                    File.SetLastWriteTimeUtc(newerFile, new DateTime(
                        2024, 6, 1, 0, 0, 0, DateTimeKind.Utc));
                    OptionsDiagnosticReport report =
                        OptionsDiagnostic.ScanProfilesDirectory(root);
                    ctx.AreEqual(true, report.Found,
                        "多 Profile 扫描必须找到最新 options.set");
                    ctx.AreEqual("2002", report.ProfileName,
                        "必须选择 LastWriteTimeUtc 最新的 Profile");
                    ctx.AreEqual(Path.GetFullPath(newerFile),
                        report.SourcePath, "SourcePath 必须指向最新 Profile");
                    ctx.AreEqual("Newer GPU", report.Adapter,
                        "必须读取最新 Profile 的显卡名称");

                    string missingRoot = Path.Combine(root, "missing_root");
                    OptionsDiagnosticReport notFound =
                        OptionsDiagnostic.ScanProfilesDirectory(missingRoot);
                    ctx.AreEqual(false, notFound.Found,
                        "不存在的 profiles 目录必须安全返回 Found=false");
                    ctx.Check(notFound.ErrorMessage.Length > 0,
                        "不存在的 profiles 目录必须返回中文错误");
                }
                finally
                {
                    Cleanup(root);
                }
            });

            // 真实 options.set 只读红线：使用 GOH_OPTIONS_PATH 或默认目录中
            // 最新的真实文件；仅在文件存在时实测，不创建、不修改、不备份。
            string realOptions = FindRealOptions();
            if (realOptions == null)
            {
                ctx.Skip("未找到可读取的真实 options.set，跳过只读零改动体检");
                return;
            }
            ctx.Run("OptionsDiagnostic：本机 options.set 只读体检零改动", delegate
            {
                byte[] beforeBytes = File.ReadAllBytes(realOptions);
                string beforeHash = Sha256(beforeBytes);
                DateTime beforeStamp = File.GetLastWriteTimeUtc(realOptions);
                long beforeLength = beforeBytes.Length;
                OptionsDiagnosticReport report =
                    OptionsDiagnostic.ScanFile(realOptions);
                ctx.AreEqual(true, report.Found,
                    "本机 options.set 必须读取成功");
                ctx.Check(report.Items.Count > 0,
                    "本机 options.set 必须解析出至少一条诊断项");
                ctx.AreEqual(beforeLength, new FileInfo(realOptions).Length,
                    "体检前后文件字节长度必须 100% 不变");
                ctx.Check(beforeStamp
                    == File.GetLastWriteTimeUtc(realOptions),
                    "体检前后 LastWriteTimeUtc 必须 100% 不变");
                ctx.AreEqual(beforeHash, Sha256File(realOptions),
                    "体检前后 SHA-256 必须 100% 不变");
                ctx.Check(report.SourcePath.Length > 0,
                    "体检报告必须记录实际来源路径");
            });
        }

        /// <summary>覆盖 CLI 版本、帮助、导出、预演、发布与错误码。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunCliTests(TestContext ctx)
        {
            ctx.Run("CliRunner：--config/--export-config/--json/--output-dir/--install-to-game-mods 互斥", delegate
            {
                string root = NewTemp("cli_mutex");
                try
                {
                    StringWriter output = new StringWriter();
                    ctx.AreEqual(2, CliRunner.Run(
                        new string[] { "--config" }, output, output),
                        "--config 缺少路径必须返回 2");
                    output = new StringWriter();
                    ctx.AreEqual(2, CliRunner.Run(
                        new string[]
                        {
                            "--config", Path.Combine(root, "absent.json")
                        }, output, output),
                        "--config 指向缺失文件必须返回 2");

                    string configPath = Path.Combine(root, "light.json");
                    output = new StringWriter();
                    ctx.AreEqual(0, CliRunner.Run(
                        new string[]
                        {
                            "--preset", "light",
                            "--export-config", configPath
                        }, output, output),
                        "准备严格 JSON 夹具必须成功");
                    string shareCode = Presets.EncodeShareCode(
                        Presets.GetPreset("light"));

                    output = new StringWriter();
                    ctx.AreEqual(2, CliRunner.Run(
                        new string[]
                        {
                            "--config", configPath, "--preset", "light"
                        }, output, output),
                        "--config 与 --preset 必须互斥返回 2");
                    output = new StringWriter();
                    ctx.AreEqual(2, CliRunner.Run(
                        new string[]
                        {
                            "--config", configPath, "--share-code", shareCode
                        }, output, output),
                        "--config 与 --share-code 必须互斥返回 2");
                    output = new StringWriter();
                    ctx.AreEqual(2, CliRunner.Run(
                        new string[] { "--export-config" }, output, output),
                        "--export-config 缺少路径必须返回 2");
                    output = new StringWriter();
                    ctx.AreEqual(2, CliRunner.Run(
                        new string[] { "--export-config", string.Empty },
                        output, output),
                        "--export-config 空路径必须返回 2");
                    output = new StringWriter();
                    ctx.AreEqual(2, CliRunner.Run(
                        new string[] { "--json=true" }, output, output),
                        "--json 不接受参数值，必须返回 2");
                    output = new StringWriter();
                    ctx.AreEqual(2, CliRunner.Run(
                        new string[]
                        {
                            "--install-to-game-mods",
                            "--output-dir", root
                        }, output, output),
                        "--install-to-game-mods 与 --output-dir 必须互斥返回 2");
                    output = new StringWriter();
                    ctx.AreEqual(2, CliRunner.Run(
                        new string[]
                        {
                            "--install-to-game-mods",
                            "--no-install-to-game-mods"
                        }, output, output),
                        "相反安装模式必须互斥返回 2");
                    output = new StringWriter();
                    ctx.AreEqual(2, CliRunner.Run(
                        new string[] { "--output-dir" }, output, output),
                        "--output-dir 缺少路径必须返回 2");

                    // 互斥收紧后，既有 JSON 兼容输出必须完整保留。
                    output = new StringWriter();
                    ctx.AreEqual(0, CliRunner.Run(
                        new string[]
                        {
                            "--config", configPath, "--export-share-code",
                            "--json"
                        }, output, output),
                        "--config 合法 JSON 输出必须成功");
                    string json = output.ToString();
                    ctx.Check(json.IndexOf(
                        "\"share_code\"", StringComparison.Ordinal) >= 0,
                        "JSON 兼容输出必须保留 share_code 字段");
                    ctx.Check(json.TrimStart().StartsWith(
                        "{", StringComparison.Ordinal)
                        && json.TrimEnd().EndsWith("}", StringComparison.Ordinal),
                        "JSON 兼容输出必须是完整对象");

                    output = new StringWriter();
                    ctx.AreEqual(0, CliRunner.Run(
                        new string[]
                        {
                            "--preset", "light",
                            "--json", "--export-share-code"
                        }, output, output),
                        "--json 与 --export-share-code 组合必须成功");
                    ctx.Check(output.ToString().IndexOf(
                        shareCode, StringComparison.Ordinal) >= 0,
                        "JSON 输出必须包含精确分享码");
                }
                finally
                {
                    Cleanup(root);
                }
            });

            ctx.Run("CliRunner：版本、帮助、语言与配置来源错误", delegate
            {
                StringWriter output = new StringWriter();
                ctx.AreEqual(0, CliRunner.Run(
                    new string[] { "--version" }, output, output), "版本命令应成功");
                ctx.AreEqual("GOH FrameTune 2.2.3 — by otto karius",
                    output.ToString().Trim(), "版本行必须精确");
                output = new StringWriter();
                ctx.AreEqual(0, CliRunner.Run(
                    new string[] { "--help" }, output, output), "帮助命令应成功");
                ctx.Check(output.ToString().Contains("--install-to-game-mods"),
                    "帮助应列出安装模式参数");
                output = new StringWriter();
                ctx.AreEqual(0, CliRunner.Run(
                    new string[] { "--lang", "en-US", "--help" }, output, output),
                    "英文帮助应成功");
                ctx.Check(output.ToString().Contains("Usage:"),
                    "英文帮助应使用英文文案");
                output = new StringWriter();
                ctx.AreEqual(2, CliRunner.Run(
                    new string[] { "--preset", "bogus" }, output, output),
                    "非法预设应返回 2");
                output = new StringWriter();
                ctx.AreEqual(2, CliRunner.Run(
                    new string[] { "--preset", "light", "--share-code", "x" },
                    output, output), "互斥配置来源应返回 2");
                output = new StringWriter();
                ctx.AreEqual(2, CliRunner.Run(
                    new string[]
                    {
                        "--install-to-game-mods", "--no-install-to-game-mods"
                    }, output, output), "互斥安装模式应返回 2");
            });

            ctx.Run("CliRunner：--output-dir 自动导出、模式互斥与 2.2.3 版本行", delegate
            {
                StringWriter output = new StringWriter();
                ctx.AreEqual(0, CliRunner.Run(
                    new string[] { "--version" }, output, output),
                    "版本命令应成功");
                ctx.AreEqual("GOH FrameTune 2.2.3 — by otto karius",
                    output.ToString().Trim(), "版本行必须精确");

                output = new StringWriter();
                ctx.AreEqual(2, CliRunner.Run(
                    new string[]
                    {
                        "--install-to-game-mods",
                        "--output-dir", Path.GetTempPath()
                    }, output, output),
                    "--install-to-game-mods 与 --output-dir 必须返回 2");

                string autoGame = FindRealGame();
                if (autoGame == null)
                {
                    // 自动导出需要真实 PAK 生成内容；版本与互斥断言已在上方完成。
                    return;
                }
                string parent = NewTemp("cli_auto_export");
                try
                {
                    string modName = "GOHFT_CliAutoExport_"
                        + Guid.NewGuid().ToString("N").Substring(0, 8);
                    string realTarget = Path.Combine(autoGame, "mods", modName);
                    output = new StringWriter();
                    int exitCode = CliRunner.Run(
                        new string[]
                        {
                            "--preset", "light", "--game-dir", autoGame,
                            "--mod-name", modName,
                            "--output-dir", parent, "--json"
                        }, output, output);
                    ctx.AreEqual(0, exitCode,
                        "仅 --output-dir 必须自动导出成功：" + output.ToString());
                    string target = Path.Combine(parent, modName);
                    ctx.Check(Directory.Exists(target),
                        "必须导出到 --output-dir 指定的临时目录");
                    ctx.Check(!Directory.Exists(realTarget),
                        "仅 --output-dir 时绝不能写入真实游戏 mods");
                    ModManifest manifest = ManifestService.ReadManifest(target);
                    ctx.AreEqual(
                        ManifestService.InstallModeCustomOutput,
                        manifest.InstallMode,
                        "自动导出清单安装模式必须是 custom_output");
                    ctx.Check(output.ToString().IndexOf(
                        "\"install_mode\": \"custom_output\"",
                        StringComparison.Ordinal) >= 0,
                        "自动导出 JSON 必须声明 custom_output");
                }
                finally
                {
                    Cleanup(parent);
                }
            });

            ctx.Run("CliRunner：仅导出分享码/配置不依赖游戏目录", delegate
            {
                string root = NewTemp("cli_export");
                try
                {
                    StringWriter output = new StringWriter();
                    ctx.AreEqual(0, CliRunner.Run(
                        new string[] { "--preset", "extreme", "--export-share-code" },
                        output, output), "导出分享码应成功");
                    ctx.Check(output.ToString().Trim().StartsWith(
                        "GOHFT2:", StringComparison.Ordinal),
                        "默认分享码应为 GOHFT2");

                    string path = Path.Combine(root, "light.json");
                    output = new StringWriter();
                    ctx.AreEqual(0, CliRunner.Run(
                        new string[]
                        {
                            "--preset", "light", "--export-config", path
                        }, output, output), "导出配置应成功");
                    ctx.Check(File.Exists(path), "导出配置文件不存在");
                    string text = File.ReadAllText(path);
                    ctx.Check(text.IndexOf("\"schema_version\"",
                        StringComparison.Ordinal) >= 0,
                        "导出配置缺少 schema_version");

                    output = new StringWriter();
                    ctx.AreEqual(0, CliRunner.Run(
                        new string[]
                        {
                            "--config", path, "--export-share-code"
                        }, output, output), "导入配置并导出分享码应成功");
                    ctx.AreEqual(Presets.EncodeShareCode(Presets.GetPreset("light")),
                        output.ToString().Trim(), "配置导入后的分享码不一致");

                    string shareCode = Presets.EncodeShareCode(
                        Presets.GetPreset("medium"));
                    output = new StringWriter();
                    ctx.AreEqual(0, CliRunner.Run(
                        new string[]
                        {
                            "--share-code", shareCode, "--export-share-code"
                        }, output, output), "导入分享码并重新导出应成功");
                    ctx.AreEqual(shareCode, output.ToString().Trim(),
                        "分享码导入后的规范化结果不一致");
                }
                finally
                {
                    Cleanup(root);
                }
            });

            string game = FindRealGame();
            if (game == null)
            {
                ctx.Skip("缺少真实 gamelogic.pak，跳过 CLI 预演/发布测试");
                return;
            }
            ctx.Run("CliRunner：dry-run JSON 与自定义目录发布 JSON", delegate
            {
                StringWriter output = new StringWriter();
                ctx.AreEqual(0, CliRunner.Run(
                    new string[]
                    {
                        "--preset", "light", "--game-dir", game,
                        "--dry-run", "--json"
                    }, output, output), "dry-run JSON 应成功");
                string text = output.ToString();
                ctx.Check(text.IndexOf("\"mode\": \"dry-run\"",
                    StringComparison.Ordinal) >= 0,
                    "dry-run JSON 缺少 mode");
                ctx.Check(text.IndexOf("\"generated_files\": 532",
                    StringComparison.Ordinal) >= 0,
                    "light 预演输出数错误");
                ctx.Check(text.IndexOf("M1 环境与天气",
                    StringComparison.Ordinal) >= 0,
                    "模块计数缺少 M1");

                string parent = NewTemp("cli_publish");
                try
                {
                    output = new StringWriter();
                    ctx.AreEqual(0, CliRunner.Run(
                        new string[]
                        {
                            "--preset", "light", "--game-dir", game,
                            "--no-install-to-game-mods",
                            "--output-dir", parent,
                            "--json"
                        }, output, output), "CLI 发布应成功");
                    string target = Path.Combine(parent, "GOH_FPS_MAX");
                    ctx.Check(Directory.Exists(target), "CLI 发布目标不存在");
                    string modInfoPath = Path.Combine(target, "mod.info");
                    ctx.Check(File.Exists(modInfoPath), "CLI 发布缺少 mod.info");
                    string modInfo = File.ReadAllText(modInfoPath);
                    ctx.Check(modInfo.IndexOf("{name \"GOH FPS MAX\"}",
                        StringComparison.Ordinal) >= 0,
                        "mod.info 缺少新版默认显示名");
                    ctx.Check(modInfo.IndexOf(
                        "{desc \"Custom FPS and performance optimization mod.\"}",
                        StringComparison.Ordinal) >= 0,
                        "mod.info 缺少新版默认描述");
                    ctx.Check(output.ToString().IndexOf(
                        "\"replaced_existing\": false",
                        StringComparison.Ordinal) >= 0,
                        "首次 CLI 发布替换标记错误");

                    output = new StringWriter();
                    ctx.AreEqual(0, CliRunner.Run(
                        new string[]
                        {
                            "--preset", "light", "--game-dir", game,
                            "--no-install-to-game-mods",
                            "--output-dir", parent,
                            "--json"
                        }, output, output), "CLI 覆盖发布应成功");
                    ctx.Check(output.ToString().IndexOf(
                        "\"replaced_existing\": true",
                        StringComparison.Ordinal) >= 0,
                        "覆盖 CLI 发布替换标记错误");
                }
                finally
                {
                    Cleanup(parent);
                }
            });
        }

        /// <summary>
        /// UpdateService 全离线测试组：所有抓取都通过注入的 UpdateFetchBytes 委托模拟，
        /// 绝不发起任何真实网络请求，也不读写真实配置文件或注册表。
        /// </summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunUpdateServiceTests(TestContext ctx)
        {
            RunSemVerTests(ctx);
            RunSafeGitHubUrlTests(ctx);
            RunUpdateAvailableTests(ctx);
            RunUpdateUpToDateTests(ctx);
            RunUpdateErrorTests(ctx);
            RunUpdateWebFallbackTests(ctx);
        }

        /// <summary>验证严格 SemVer 解析、规范化与预发布优先级。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunSemVerTests(TestContext ctx)
        {
            ctx.Run("UpdateService：SemVer 严格解析与预发布优先级", delegate
            {
                ctx.Check(ParsedSemVer.CompareSemVer("v2.2.3", "2.2.1") > 0,
                    "v2.2.3 必须大于 2.2.1");
                ctx.Check(ParsedSemVer.CompareSemVer("2.3.0", "2.3.0-rc.1") > 0,
                    "正式版必须大于同版本预发布");
                ctx.Check(ParsedSemVer.CompareSemVer("2.3.0-rc.1", "2.3.0-beta.2") > 0,
                    "rc.1 必须大于 beta.2");
                ctx.Check(ParsedSemVer.CompareSemVer("2.3.0-beta.2", "2.3.0-beta.1") > 0,
                    "beta.2 必须大于 beta.1");
                ctx.Check(ParsedSemVer.CompareSemVer("2.3.0-1", "2.3.0-alpha") < 0,
                    "纯数字预发布标识必须低于字母标识");
                ctx.Check(ParsedSemVer.CompareSemVer("v2.2.3", "2.2.3") == 0,
                    "v 前缀必须被规范化为相等版本");

                ParsedSemVer parsed;
                ctx.Check(ParsedSemVer.TryParseSemVer(
                    "V2.3.0-beta.1", out parsed), "V 前缀与预发布必须可解析");
                ctx.AreEqual("2.3.0-beta.1", parsed.Normalized,
                    "规范版本必须去除 V 前缀并保留预发布");
                ctx.AreEqual(2, parsed.PrereleaseParts.Count,
                    "预发布标识必须按点拆分");

                string[] invalid = new string[]
                {
                    null, string.Empty, "2.3", "2.3.0.1",
                    "02.3.0", "2.03.0", "2.3.00", "2.3.0+meta",
                    "2.3.0-", "2.3.0-beta..1", "2.3.0-beta.01",
                    "v", " 2.3.0", "2.3.0 ", "-2.3.0", "2.3.0-rc!"
                };
                for (int index = 0; index < invalid.Length; index++)
                {
                    ParsedSemVer rejected;
                    ctx.Check(!ParsedSemVer.TryParseSemVer(
                        invalid[index], out rejected),
                        "非法版本必须被拒绝：" + (invalid[index] == null
                            ? "<null>" : invalid[index]));
                }
                ctx.Throws<ArgumentException>(delegate
                {
                    ParsedSemVer.CompareSemVer("2.3", "2.3.0");
                }, "CompareSemVer 对非法输入必须抛出 ArgumentException");
            });
        }

        /// <summary>验证 GitHub HTTPS 白名单对允许域名与常见绕过方式的判定。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunSafeGitHubUrlTests(TestContext ctx)
        {
            ctx.Run("UpdateService：IsSafeGitHubHttpsUrl 安全白名单", delegate
            {
                string[] allowed = new string[]
                {
                    "https://api.github.com/repos/otto-karius/GOH_FrameTune/releases/latest",
                    "https://github.com/otto-karius/GOH_FrameTune/releases",
                    "https://objects.githubusercontent.com/github-production-release-asset/file",
                    "https://release-assets.githubusercontent.com/github-production-release-asset/file"
                };
                for (int index = 0; index < allowed.Length; index++)
                {
                    ctx.Check(UpdateService.IsSafeGitHubHttpsUrl(allowed[index]),
                        "白名单地址必须允许：" + allowed[index]);
                }

                string[] rejected = new string[]
                {
                    null, string.Empty,
                    "http://api.github.com/repos/x",
                    "https://github.com/a b",
                    "https://github.com/\tpath",
                    "https://github.com/\npath",
                    "https://user@github.com/otto-karius/GOH_FrameTune",
                    "https://evilgithubusercontent.com/file",
                    "https://example.com/file",
                    "ftp://github.com/file",
                    "https://github.com.evil.example/file"
                };
                for (int index = 0; index < rejected.Length; index++)
                {
                    ctx.Check(!UpdateService.IsSafeGitHubHttpsUrl(rejected[index]),
                        "不安全地址必须拒绝：" + (rejected[index] == null
                            ? "<null>" : rejected[index].Replace("\n", "\\n")));
                }
            });
        }

        /// <summary>验证发现新版本时完整解析、附件过滤与第二跳 SHA-256 拉取。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunUpdateAvailableTests(TestContext ctx)
        {
            ctx.Run("UpdateService：发现 v2.3.0 并过滤非白名单附件", delegate
            {
                const string tag = "v2.3.0";
                const string htmlUrl =
                    "https://github.com/otto-karius/GOH_FrameTune/releases/tag/v2.3.0";
                string setupName = "GOHFrameTune_" + tag + "_Setup.exe";
                string portableName = "GOHFrameTune_" + tag + "_Portable.zip";
                string setupUrl = "https://github.com/otto-karius/GOH_FrameTune/"
                    + "releases/download/" + tag + "/" + setupName;
                string portableUrl = "https://objects.githubusercontent.com/"
                    + "github-production-release-asset/" + tag + "/" + portableName;
                string shaUrl = "https://release-assets.githubusercontent.com/"
                    + "github-production-release-asset/" + tag + "/"
                    + setupName + ".sha256";
                string expectedSha = Sha256(Encoding.UTF8.GetBytes("sha-payload"))
                    + "  " + setupName;

                int calls = 0;
                int firstMax = 0;
                int secondMax = 0;
                string firstUrl = null;
                string secondUrl = null;
                IDictionary<string, string> firstHeaders = null;
                UpdateFetchBytes fetch = delegate(
                    string url, IDictionary<string, string> headers,
                    int timeoutMs, int maxBytes)
                {
                    calls++;
                    if (calls == 1)
                    {
                        firstUrl = url;
                        firstMax = maxBytes;
                        firstHeaders = headers;
                        return Encoding.UTF8.GetBytes(BuildReleaseJson(
                            tag, htmlUrl, true, true, "http://example.com/evil.bin"));
                    }
                    secondUrl = url;
                    secondMax = maxBytes;
                    return Encoding.UTF8.GetBytes(expectedSha + "\r\n");
                };

                UpdateCheckResult result = UpdateService.CheckLatest(
                    "2.2.3", "zh-CN", fetch);
                ctx.Check(result.Status == UpdateCheckStatus.UpdateAvailable,
                    "v2.3.0 必须判定为发现新版本");
                ctx.AreEqual("2.3.0", result.LatestVersion,
                    "远端版本必须规范化");
                ctx.AreEqual(tag, result.TagName, "tag_name 必须保留原值");
                ctx.AreEqual("GOH FrameTune v2.3.0", result.ReleaseName,
                    "Release 名称必须完整解析");
                ctx.AreEqual(htmlUrl, result.ReleaseUrl,
                    "安全 html_url 必须保留");
                ctx.Check(result.PublishedAt.IndexOf(
                    "2026-12-03", StringComparison.Ordinal) >= 0,
                    "published_at 必须完整解析");
                ctx.Check(result.Notes.IndexOf(
                    "离线测试", StringComparison.Ordinal) >= 0,
                    "Release 正文必须完整解析");
                ctx.AreEqual(3, result.Assets.Count,
                    "非白名单 http 附件必须被过滤，只剩 3 个安全附件");
                ctx.AreEqual(setupName, result.SetupAsset.Name,
                    "Setup 附件名称必须精确");
                ctx.AreEqual(setupUrl, result.SetupAsset.DownloadUrl,
                    "Setup 附件地址必须精确");
                ctx.AreEqual(portableName, result.PortableAsset.Name,
                    "Portable 附件名称必须精确");
                ctx.AreEqual(portableUrl, result.PortableAsset.DownloadUrl,
                    "Portable 附件地址必须精确");
                ctx.AreEqual(expectedSha, result.Sha256Text,
                    "第二跳 SHA-256 文本必须自动拉取并去除尾部空白");
                for (int index = 0; index < result.Assets.Count; index++)
                {
                    ctx.Check(!result.Assets[index].DownloadUrl.StartsWith(
                        "http://", StringComparison.OrdinalIgnoreCase),
                        "结果中不得残留非 HTTPS 附件");
                }
                ctx.AreEqual(2, calls, "必须只发起 API 与 SHA-256 两次注入抓取");
                ctx.AreEqual(Product.GitHubLatestReleaseApiUrl, firstUrl,
                    "第一跳必须是固定 GitHub Releases API 地址");
                ctx.AreEqual(shaUrl, secondUrl,
                    "第二跳必须精确命中 Setup 同名 .sha256 附件");
                ctx.AreEqual(UpdateService.MaxApiResponseBytes, firstMax,
                    "API 响应上限必须传入");
                ctx.AreEqual(UpdateService.MaxSha256ResponseBytes, secondMax,
                    "SHA-256 响应上限必须传入");
                ctx.Check(firstHeaders != null, "API 请求头必须非空");
                ctx.AreEqual("GOHFrameTune/" + Product.AppVersion,
                    firstHeaders["User-Agent"], "API User-Agent 必须精确");
                ctx.AreEqual("application/vnd.github+json", firstHeaders["Accept"],
                    "API Accept 必须精确");
                ctx.AreEqual(string.Empty, result.ErrorMessage,
                    "成功结果不得携带错误消息");
                ctx.AreEqual("2.2.3", result.CurrentVersion,
                    "当前版本必须规范化");
            });
        }

        /// <summary>验证远端等于或低于当前版本时判定最新且不拉取 SHA-256。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunUpdateUpToDateTests(TestContext ctx)
        {
            ctx.Run("UpdateService：相等或更低版本判定最新且不拉取 SHA-256", delegate
            {
                string[] remoteTags = new string[] { "v2.2.3", "v2.2.0" };
                for (int index = 0; index < remoteTags.Length; index++)
                {
                    int calls = 0;
                    string tag = remoteTags[index];
                    UpdateFetchBytes fetch = delegate(
                        string url, IDictionary<string, string> headers,
                        int timeoutMs, int maxBytes)
                    {
                        calls++;
                        return Encoding.UTF8.GetBytes(BuildReleaseJson(
                            tag,
                            "https://github.com/otto-karius/GOH_FrameTune/releases/tag/"
                                + tag,
                            true, true, null));
                    };
                    UpdateCheckResult result = UpdateService.CheckLatest(
                        "2.2.3", "zh-CN", fetch);
                    ctx.Check(result.Status == UpdateCheckStatus.UpToDate,
                        tag + " 必须判定为已是最新");
                    ctx.AreEqual(tag.Substring(1), result.LatestVersion,
                        tag + " 远端版本必须规范化");
                    ctx.Check(result.Sha256Text == null,
                        tag + " 不应拉取 .sha256 文本");
                    ctx.AreEqual(1, calls,
                        tag + " 只允许一次 API 抓取，不得发起第二跳");
                    ctx.AreEqual(string.Empty, result.ErrorMessage,
                        tag + " 成功结果不得携带错误消息");
                }
            });
        }

        /// <summary>验证全部异常、畸形数据与非法 tag 均收敛为双语 Error 结果。</summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunUpdateErrorTests(TestContext ctx)
        {
            ctx.Run("UpdateService：异常与畸形响应收敛为双语 Error", delegate
            {
                string zhUnsafe = Localization.Get("zh-CN", "update.err.unsafe_url");
                string enUnsafe = Localization.Get("en-US", "update.err.unsafe_url");
                string zhTimeout = Localization.Get("zh-CN", "update.err.timeout");
                string enTimeout = Localization.Get("en-US", "update.err.timeout");
                string zhLarge = Localization.Get("zh-CN", "update.err.too_large");
                string enLarge = Localization.Get("en-US", "update.err.too_large");
                string zhParse = Localization.Get("zh-CN", "update.err.parse");
                string enParse = Localization.Get("en-US", "update.err.parse");
                string zhParseMessage = string.Format(
                    CultureInfo.InvariantCulture, zhParse, "bad-format");
                string enParseMessage = string.Format(
                    CultureInfo.InvariantCulture, enParse, "bad-format");
                string zhParsePrefix = LocalizeTemplatePrefix(
                    "zh-CN", "update.err.parse");
                string enParsePrefix = LocalizeTemplatePrefix(
                    "en-US", "update.err.parse");
                string zhBadVersion = string.Format(
                    CultureInfo.InvariantCulture,
                    Localization.Get("zh-CN", "update.err.bad_version"),
                    "not-a-semver");
                string enBadVersion = string.Format(
                    CultureInfo.InvariantCulture,
                    Localization.Get("en-US", "update.err.bad_version"),
                    "not-a-semver");

                RunOfflineErrorCase(ctx, "SecurityException",
                    delegate(string url, IDictionary<string, string> headers,
                        int timeoutMs, int maxBytes)
                    {
                        throw new SecurityException("blocked");
                    }, zhUnsafe, enUnsafe, true);

                RunOfflineErrorCase(ctx, "TimeoutException",
                    delegate(string url, IDictionary<string, string> headers,
                        int timeoutMs, int maxBytes)
                    {
                        throw new TimeoutException("timeout");
                    }, zhTimeout, enTimeout, true);

                RunOfflineErrorCase(ctx, "InvalidDataException 超限",
                    delegate(string url, IDictionary<string, string> headers,
                        int timeoutMs, int maxBytes)
                    {
                        throw new InvalidDataException("too large");
                    }, zhLarge, enLarge, true);

                RunOfflineErrorCase(ctx, "FormatException",
                    delegate(string url, IDictionary<string, string> headers,
                        int timeoutMs, int maxBytes)
                    {
                        throw new FormatException("bad-format");
                    }, zhParseMessage, enParseMessage, true);

                byte[] malformed = Encoding.UTF8.GetBytes(
                    "{\"tag_name\":\"v2.3.0\",\"assets\":[");
                RunOfflineErrorCase(ctx, "畸形 JSON",
                    delegate(string url, IDictionary<string, string> headers,
                        int timeoutMs, int maxBytes)
                    {
                        return malformed;
                    }, zhParsePrefix, enParsePrefix, false);

                string badTagJson = BuildReleaseJson(
                    "not-a-semver", "http://example.com/release",
                    false, false, null);
                byte[] badTagPayload = Encoding.UTF8.GetBytes(badTagJson);
                RunOfflineErrorCase(ctx, "非法 tag_name",
                    delegate(string url, IDictionary<string, string> headers,
                        int timeoutMs, int maxBytes)
                    {
                        return badTagPayload;
                    }, zhBadVersion, enBadVersion, true);

                RunOfflineErrorCase(ctx, "空响应体",
                    delegate(string url, IDictionary<string, string> headers,
                        int timeoutMs, int maxBytes)
                    {
                        return new byte[0];
                    }, zhParsePrefix, enParsePrefix, false);

                RunOfflineErrorCase(ctx, "WebException(Timeout)",
                    delegate(string url, IDictionary<string, string> headers,
                        int timeoutMs, int maxBytes)
                    {
                        throw new WebException(
                            "timeout", WebExceptionStatus.Timeout);
                    }, zhTimeout, enTimeout, true);
            });
        }

        /// <summary>对中英两种语言运行一个离线错误用例并断言安全回退。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="label">用例标签。</param>
        /// <param name="fetch">注入抓取器。</param>
        /// <param name="expectedZh">中文期望文本或前缀。</param>
        /// <param name="expectedEn">英文期望文本或前缀。</param>
        /// <param name="exact">true 表示全等，false 表示前缀匹配。</param>
        private static void RunOfflineErrorCase(
            TestContext ctx, string label, UpdateFetchBytes fetch,
            string expectedZh, string expectedEn, bool exact)
        {
            ctx.Check(!string.Equals(expectedZh, expectedEn, StringComparison.Ordinal),
                label + " 的中英文错误文案必须不同");
            string[] languages = new string[] { "zh-CN", "en-US" };
            string[] expected = new string[] { expectedZh, expectedEn };
            for (int index = 0; index < languages.Length; index++)
            {
                UpdateCheckResult result = UpdateService.CheckLatest(
                    "2.2.3", languages[index], fetch);
                ctx.Check(result.Status == UpdateCheckStatus.Error,
                    label + " 必须收敛为 Error");
                ctx.Check(!string.IsNullOrEmpty(result.ErrorMessage),
                    label + " 的 ErrorMessage 必须非空");
                if (exact)
                {
                    ctx.AreEqual(expected[index], result.ErrorMessage,
                        label + " 的本地化错误文本必须精确");
                }
                else
                {
                    ctx.Check(result.ErrorMessage.StartsWith(
                        expected[index], StringComparison.Ordinal),
                        label + " 的错误文本必须以本地化模板开头");
                }
                ctx.AreEqual(Product.GitHubReleasesPageUrl, result.ReleaseUrl,
                    label + " 的 ReleaseUrl 必须安全回退到固定发布页");
                ctx.AreEqual("2.2.3", result.CurrentVersion,
                    label + " 的当前版本必须保留规范化值");
            }
        }

        /// <summary>
        /// 验证 API 403 限流后的官方网页只读降级：新版本发现、仅便携版附件、
        /// SHA-256 与 Atom 纯文本说明，以及已是最新时绝不多发请求。
        /// </summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunUpdateWebFallbackTests(TestContext ctx)
        {
            ctx.Run("UpdateService：API 403 限流时自动降级网页通道并发现仅便携版新版本", delegate
            {
                const string tag = "v2.3.0";
                string redirectUrl =
                    "https://github.com/otto-karius/GOH_FrameTune/releases/tag/" + tag;
                string portableName = "GOHFrameTune_" + tag + "_Portable.zip";
                string downloadPath = "/otto-karius/GOH_FrameTune/releases/download/"
                    + tag + "/" + portableName;
                string shaName = portableName + ".sha256";
                string shaUrl = "https://github.com" + downloadPath + ".sha256";
                string expandedUrl = Product.GitHubReleasesPageUrl
                    + "/expanded_assets/" + Uri.EscapeDataString(tag);
                string expectedSha = Sha256(
                    Encoding.UTF8.GetBytes("portable-sha-payload"))
                    + "  " + portableName;
                int apiCalls = 0;
                int expandedCalls = 0;
                int atomCalls = 0;
                int shaCalls = 0;
                int resolverCalls = 0;

                UpdateFetchBytes fetch = delegate(
                    string url, IDictionary<string, string> headers,
                    int timeoutMs, int maxBytes)
                {
                    if (string.Equals(
                        url, Product.GitHubLatestReleaseApiUrl, StringComparison.Ordinal))
                    {
                        apiCalls++;
                        throw new WebException(
                            "HTTP 403 rate limit exceeded",
                            WebExceptionStatus.ProtocolError);
                    }
                    if (string.Equals(url, expandedUrl, StringComparison.Ordinal))
                    {
                        expandedCalls++;
                        ctx.AreEqual(UpdateService.MaxWebResponseBytes, maxBytes,
                            "expanded_assets 响应上限必须为 512 KB");
                        StringBuilder html = new StringBuilder();
                        html.Append("<a href=\"").Append(downloadPath)
                            .Append("\">").Append(portableName).Append("</a>");
                        html.Append("<a href=\"").Append(downloadPath)
                            .Append(".sha256\">").Append(shaName).Append("</a>");
                        return Encoding.UTF8.GetBytes(html.ToString());
                    }
                    if (string.Equals(
                        url, Product.GitHubReleasesAtomUrl, StringComparison.Ordinal))
                    {
                        atomCalls++;
                        ctx.AreEqual(UpdateService.MaxWebResponseBytes, maxBytes,
                            "releases.atom 响应上限必须为 512 KB");
                        return Encoding.UTF8.GetBytes(BuildAtomFeed(
                            tag, "GOH FrameTune " + tag,
                            "2026-12-05T08:00:00Z",
                            "&lt;h2&gt;v2.3.0&lt;/h2&gt;"
                                + "&lt;p&gt;仅便携版 &amp; 更省内存&lt;/p&gt;"
                                + "&lt;ul&gt;&lt;li&gt;新增 4K 自适应&lt;/li&gt;&lt;/ul&gt;"));
                    }
                    if (string.Equals(url, shaUrl, StringComparison.Ordinal))
                    {
                        shaCalls++;
                        ctx.AreEqual(UpdateService.MaxSha256ResponseBytes, maxBytes,
                            "Portable.zip.sha256 响应上限必须为 4 KB");
                        return Encoding.UTF8.GetBytes(expectedSha + "\r\n");
                    }
                    throw new InvalidOperationException("意外请求地址：" + url);
                };
                UpdateResolveRedirectLocation resolve = delegate(
                    string url, IDictionary<string, string> headers, int timeoutMs)
                {
                    resolverCalls++;
                    ctx.AreEqual(Product.GitHubLatestReleaseWebUrl, url,
                        "网页降级必须命中官方 /releases/latest");
                    ctx.AreEqual(UpdateService.DefaultTimeoutMs, timeoutMs,
                        "重定向解析超时必须为默认值");
                    ctx.Check(headers != null,
                        "网页降级请求头必须非空");
                    ctx.Check(headers != null && headers.ContainsKey("Accept"),
                        "网页降级请求头必须携带 Accept");
                    return redirectUrl;
                };

                UpdateCheckResult result = UpdateService.CheckLatest(
                    "2.2.3", "zh-CN", fetch, resolve);
                ctx.AreEqual(1, apiCalls, "必须先且只请求一次 API");
                ctx.AreEqual(1, resolverCalls, "必须解析一次权威跳转");
                ctx.AreEqual(1, expandedCalls,
                    "必须只读拉取一次 expanded_assets");
                ctx.AreEqual(1, atomCalls, "必须只读拉取一次 releases.atom");
                ctx.AreEqual(1, shaCalls,
                    "必须拉取一次 Portable.zip.sha256");
                ctx.Check(result.Status == UpdateCheckStatus.UpdateAvailable,
                    "403 降级后仍必须发现新版本");
                ctx.AreEqual("2.3.0", result.LatestVersion,
                    "网页 tag 必须规范化为 2.3.0");
                ctx.AreEqual(tag, result.TagName, "网页 tag 必须保留原值");
                ctx.AreEqual("GOH FrameTune " + tag, result.ReleaseName,
                    "Atom 标题必须覆盖默认展示名称");
                ctx.AreEqual(redirectUrl, result.ReleaseUrl,
                    "发布页按钮必须指向权威 tag 地址");
                ctx.Check(result.SetupAsset == null,
                    "仅便携版 Release 不得凭空产生 Setup 附件");
                ctx.Check(result.PortableAsset != null,
                    "必须识别仅有 Portable.zip 的附件结构");
                ctx.AreEqual(portableName, result.PortableAsset.Name,
                    "便携版附件名称必须精确");
                ctx.AreEqual("https://github.com" + downloadPath,
                    result.PortableAsset.DownloadUrl,
                    "便携版下载地址必须精确");
                ctx.AreEqual(expectedSha, result.Sha256Text,
                    "必须自动拉取 Portable.zip.sha256");
                ctx.Check(result.Notes.IndexOf(
                    "仅便携版 & 更省内存", StringComparison.Ordinal) >= 0,
                    "Atom 实体必须被解码为纯文本");
                ctx.Check(result.Notes.IndexOf(
                    "新增 4K 自适应", StringComparison.Ordinal) >= 0,
                    "Atom 列表内容必须被提取");
                ctx.Check(result.Notes.IndexOf('<') < 0,
                    "Notes 不得残留裸 HTML 标签");
                ctx.Check(result.Notes.IndexOf(
                    "&lt;", StringComparison.Ordinal) < 0,
                    "Notes 不得残留未解码的 HTML 实体");
                ctx.AreEqual("2026-12-05T08:00:00Z", result.PublishedAt,
                    "Atom updated 必须映射为发布时间");
                ctx.AreEqual(string.Empty, result.ErrorMessage,
                    "降级成功结果不得携带错误消息");
            });

            ctx.Run("UpdateService：API 403 限流时降级网页通道判定已是最新且不发多余请求", delegate
            {
                const string tag = "v2.2.3";
                string redirectUrl =
                    "https://github.com/otto-karius/GOH_FrameTune/releases/tag/" + tag;
                int fetchCalls = 0;
                int extraCalls = 0;
                int resolverCalls = 0;
                UpdateFetchBytes fetch = delegate(
                    string url, IDictionary<string, string> headers,
                    int timeoutMs, int maxBytes)
                {
                    fetchCalls++;
                    if (string.Equals(
                        url, Product.GitHubLatestReleaseApiUrl, StringComparison.Ordinal))
                    {
                        throw new WebException(
                            "HTTP 403 rate limit exceeded",
                            WebExceptionStatus.ProtocolError);
                    }
                    extraCalls++;
                    return new byte[] { 1, 2, 3 };
                };
                UpdateResolveRedirectLocation resolve = delegate(
                    string url, IDictionary<string, string> headers, int timeoutMs)
                {
                    resolverCalls++;
                    return redirectUrl;
                };

                UpdateCheckResult result = UpdateService.CheckLatest(
                    "2.2.3", "zh-CN", fetch, resolve);
                ctx.AreEqual(1, fetchCalls,
                    "仅允许一次 API 抓取，不得发起增强请求");
                ctx.AreEqual(1, resolverCalls,
                    "必须解析一次权威跳转");
                ctx.AreEqual(0, extraCalls,
                    "已是最新时不得请求 expanded_assets / releases.atom / .sha256");
                ctx.Check(result.Status == UpdateCheckStatus.UpToDate,
                    "v2.2.3 对当前 2.2.3 必须判定已是最新");
                ctx.AreEqual("2.2.3", result.LatestVersion,
                    "最新版本必须规范化");
                ctx.AreEqual(redirectUrl, result.ReleaseUrl,
                    "已是最新时发布页地址也必须保留权威 tag 地址");
                ctx.AreEqual(string.Empty, result.ErrorMessage,
                    "成功结果不得携带错误消息");
            });

            ctx.Run("UpdateService：API 与网页双通道均失败时收敛为双语 Error", delegate
            {
                string[] languages = new string[] { "zh-CN", "en-US" };
                string[] messages = new string[languages.Length];
                for (int index = 0; index < languages.Length; index++)
                {
                    UpdateFetchBytes fetch = delegate(
                        string url, IDictionary<string, string> headers,
                        int timeoutMs, int maxBytes)
                    {
                        throw new WebException(
                            "HTTP 403 rate limit exceeded",
                            WebExceptionStatus.ProtocolError);
                    };
                    UpdateResolveRedirectLocation resolve = delegate(
                        string url, IDictionary<string, string> headers,
                        int timeoutMs)
                    {
                        throw new WebException(
                            "web channel unavailable",
                            WebExceptionStatus.ConnectFailure);
                    };
                    UpdateCheckResult result = UpdateService.CheckLatest(
                        "2.2.3", languages[index], fetch, resolve);
                    ctx.Check(result.Status == UpdateCheckStatus.Error,
                        languages[index] + " 双通道失败必须收敛为 Error");
                    ctx.Check(!string.IsNullOrEmpty(result.ErrorMessage),
                        languages[index] + " 必须返回明确错误提示");
                    ctx.Check(result.ErrorMessage.IndexOf(
                        "403", StringComparison.Ordinal) >= 0,
                        languages[index] + " 错误提示必须保留 403 限流上下文");
                    ctx.AreEqual(Product.GitHubReleasesPageUrl,
                        result.ReleaseUrl,
                        languages[index] + " 发布页按钮必须安全回退到固定发布页");
                    ctx.AreEqual("2.2.3", result.CurrentVersion,
                        languages[index] + " 当前版本必须保留规范化值");
                    messages[index] = result.ErrorMessage;
                }
                ctx.Check(!string.Equals(
                    messages[0], messages[1], StringComparison.Ordinal),
                    "中英文双通道失败提示必须使用各自语言");
            });
        }

        /// <summary>构造离线 Atom 订阅条目，content 由调用方提供已转义的 HTML 文本。</summary>
        /// <param name="tag">Release tag。</param>
        /// <param name="title">Atom 标题。</param>
        /// <param name="updated">Atom 更新时间。</param>
        /// <param name="escapedHtml">已做 XML 实体转义的 HTML 正文。</param>
        /// <returns>Atom 文本。</returns>
        private static string BuildAtomFeed(
            string tag, string title, string updated, string escapedHtml)
        {
            StringBuilder atom = new StringBuilder();
            atom.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            atom.Append("<feed xmlns=\"http://www.w3.org/2005/Atom\">");
            atom.Append("<entry>");
            atom.Append("<id>tag:github.com,2008:Repository/1/")
                .Append(tag).Append("</id>");
            atom.Append("<updated>").Append(updated).Append("</updated>");
            atom.Append("<link rel=\"alternate\" type=\"text/html\" href=\"")
                .Append(Product.GitHubReleasesPageUrl).Append("/tag/")
                .Append(tag).Append("\"/>");
            atom.Append("<title>").Append(title).Append("</title>");
            atom.Append("<content type=\"html\">").Append(escapedHtml)
                .Append("</content>");
            atom.Append("</entry>");
            atom.Append("</feed>");
            return atom.ToString();
        }

        /// <summary>读取本地化模板中第一个占位符之前的固定前缀。</summary>
        /// <param name="language">语言。</param>
        /// <param name="key">本地化键。</param>
        /// <returns>无可替换前缀。</returns>
        private static string LocalizeTemplatePrefix(string language, string key)
        {
            string template = Localization.Get(language, key);
            int marker = template.IndexOf("{0}", StringComparison.Ordinal);
            return marker < 0 ? template : template.Substring(0, marker);
        }

        /// <summary>构造测试用 GitHub Release JSON，可控制附件组合与额外恶意附件。</summary>
        /// <param name="tag">tag_name。</param>
        /// <param name="htmlUrl">Release 页面地址。</param>
        /// <param name="includeAssets">是否包含 Setup / Portable 附件。</param>
        /// <param name="includeSha">是否包含 Setup 同名 .sha256。</param>
        /// <param name="extraAssetUrl">额外附件地址；null 表示不添加。</param>
        /// <returns>严格 JSON 文本。</returns>
        private static string BuildReleaseJson(
            string tag, string htmlUrl, bool includeAssets, bool includeSha,
            string extraAssetUrl)
        {
            StringBuilder json = new StringBuilder();
            json.Append("{");
            json.Append("\"tag_name\":\"").Append(JsonEscape(tag)).Append("\",");
            json.Append("\"name\":\"GOH FrameTune ").Append(JsonEscape(tag))
                .Append("\",");
            json.Append("\"html_url\":\"").Append(JsonEscape(htmlUrl)).Append("\",");
            json.Append("\"published_at\":\"2026-12-03T10:00:00Z\",");
            json.Append("\"body\":\"修复内容\\n- 离线测试\",");
            json.Append("\"assets\":[");
            bool first = true;
            if (includeAssets)
            {
                string setupName = "GOHFrameTune_" + tag + "_Setup.exe";
                string portableName = "GOHFrameTune_" + tag + "_Portable.zip";
                AppendJsonAsset(json, ref first, setupName,
                    "https://github.com/otto-karius/GOH_FrameTune/releases/download/"
                        + tag + "/" + setupName, 1048576L);
                AppendJsonAsset(json, ref first, portableName,
                    "https://objects.githubusercontent.com/"
                        + "github-production-release-asset/" + tag + "/"
                        + portableName, 2097152L);
                if (includeSha)
                {
                    string shaName = setupName + ".sha256";
                    AppendJsonAsset(json, ref first, shaName,
                        "https://release-assets.githubusercontent.com/"
                            + "github-production-release-asset/" + tag + "/"
                            + shaName, 76L);
                }
            }
            if (!string.IsNullOrEmpty(extraAssetUrl))
            {
                AppendJsonAsset(json, ref first, "untrusted.bin",
                    extraAssetUrl, 128L);
            }
            json.Append("]");
            json.Append("}");
            return json.ToString();
        }

        /// <summary>向 assets 数组追加一个附件对象。</summary>
        /// <param name="json">目标构建器。</param>
        /// <param name="first">是否为首个数组元素。</param>
        /// <param name="name">附件名。</param>
        /// <param name="url">下载地址。</param>
        /// <param name="size">字节数。</param>
        private static void AppendJsonAsset(
            StringBuilder json, ref bool first, string name, string url, long size)
        {
            if (!first)
            {
                json.Append(",");
            }
            first = false;
            json.Append("{\"name\":\"").Append(JsonEscape(name));
            json.Append("\",\"browser_download_url\":\"").Append(JsonEscape(url));
            json.Append("\",\"size\":").Append(size.ToString(
                CultureInfo.InvariantCulture)).Append("}");
        }

        /// <summary>转义 JSON 字符串中的引号、反斜杠、换行与控制字符。</summary>
        /// <param name="value">原始文本。</param>
        /// <returns>可嵌入双引号字符串的文本。</returns>
        private static string JsonEscape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }
            StringBuilder escaped = new StringBuilder();
            for (int index = 0; index < value.Length; index++)
            {
                char current = value[index];
                switch (current)
                {
                    case '"':
                        escaped.Append("\\\"");
                        break;
                    case '\\':
                        escaped.Append("\\\\");
                        break;
                    case '\r':
                        escaped.Append("\\r");
                        break;
                    case '\n':
                        escaped.Append("\\n");
                        break;
                    case '\t':
                        escaped.Append("\\t");
                        break;
                    default:
                        if (current < ' ')
                        {
                            escaped.Append("\\u");
                            escaped.Append(((int)current).ToString(
                                "x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            escaped.Append(current);
                        }
                        break;
                }
            }
            return escaped.ToString();
        }
    }
}
