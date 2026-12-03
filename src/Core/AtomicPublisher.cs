using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace GohFrameTune.Core
{
    /// <summary>
    /// staging 或最终目标未通过独立审计时抛出的异常，携带完整审计报告。
    /// </summary>
    public sealed class AuditFailedException : Exception
    {
        /// <summary>保存失败审计报告并生成可读摘要。</summary>
        /// <param name="report">独立审计报告。</param>
        public AuditFailedException(AuditReport report)
            : base(BuildMessage(report))
        {
            Report = report;
        }

        /// <summary>导致发布失败的独立审计报告。</summary>
        public AuditReport Report { get; private set; }

        /// <summary>把前五条审计错误拼接为异常消息。</summary>
        /// <param name="report">审计报告。</param>
        /// <returns>中文异常消息。</returns>
        private static string BuildMessage(AuditReport report)
        {
            if (report == null || report.Errors.Count == 0)
            {
                return "独立审计失败：未知错误";
            }
            StringBuilder builder = new StringBuilder("独立审计失败：");
            int limit = Math.Min(5, report.Errors.Count);
            for (int index = 0; index < limit; index++)
            {
                if (index > 0)
                {
                    builder.Append("；");
                }
                builder.Append(report.Errors[index]);
            }
            return builder.ToString();
        }
    }

    /// <summary>
    /// 保存发布目标、文件统计、内容树摘要、替换状态与审计结果。
    /// </summary>
    public sealed class PublishResult
    {
        /// <summary>创建完整发布结果。</summary>
        /// <param name="targetDirectory">最终模组目录。</param>
        /// <param name="fileCount">发布文件数（含 mod.info 与归属清单）。</param>
        /// <param name="totalBytes">发布文件总字节数。</param>
        /// <param name="treeSha256">内容树聚合 SHA-256。</param>
        /// <param name="replacedExisting">是否替换了已有托管版本。</param>
        /// <param name="installMode">安装模式常量。</param>
        /// <param name="auditReport">staging 独立审计报告。</param>
        public PublishResult(
            string targetDirectory, int fileCount, long totalBytes,
            string treeSha256, bool replacedExisting, string installMode,
            AuditReport auditReport)
        {
            TargetDirectory = targetDirectory;
            FileCount = fileCount;
            TotalBytes = totalBytes;
            TreeSha256 = treeSha256;
            ReplacedExisting = replacedExisting;
            InstallMode = installMode;
            AuditReport = auditReport;
        }

        /// <summary>最终模组目录绝对路径。</summary>
        public string TargetDirectory { get; private set; }

        /// <summary>TargetDirectory 的短名同义属性。</summary>
        public string TargetDir
        {
            get { return TargetDirectory; }
        }

        /// <summary>是否安装到游戏 mods 目录。</summary>
        public bool InstallToGameMods
        {
            get
            {
                return string.Equals(
                    InstallMode, ManifestService.InstallModeGameMods,
                    StringComparison.Ordinal);
            }
        }

        /// <summary>发布文件数（含 mod.info 与归属清单）。</summary>
        public int FileCount { get; private set; }

        /// <summary>发布文件总字节数（含 mod.info 与归属清单）。</summary>
        public long TotalBytes { get; private set; }

        /// <summary>内容树聚合 SHA-256（不含归属清单自身）。</summary>
        public string TreeSha256 { get; private set; }

        /// <summary>是否替换了已有托管版本。</summary>
        public bool ReplacedExisting { get; private set; }

        /// <summary>安装模式：game_mods 或 custom_output。</summary>
        public string InstallMode { get; private set; }

        /// <summary>staging 独立审计报告。</summary>
        public AuditReport AuditReport { get; private set; }
    }

    /// <summary>
    /// 以 staging、独立审计、备份与回滚保证原子发布的发布器。
    /// </summary>
    public static class AtomicPublisher
    {
        /// <summary>
        /// 依据配置解析发布根目录并原子发布；失败时自动回滚旧版本。
        /// </summary>
        /// <param name="cfg">完整配置。</param>
        /// <param name="reader">只读原版 PAK 读取器。</param>
        /// <param name="gameDir">可选游戏根目录；为空时从 PAK 路径反推。</param>
        /// <param name="failHook">测试注入的故障回调，按阶段触发。</param>
        /// <returns>发布结果。</returns>
        public static PublishResult Publish(
            FrameTuneConfig cfg, PakReader reader,
            string gameDir = null, Action<string> failHook = null)
        {
            if (cfg == null)
            {
                throw new ArgumentNullException("cfg");
            }
            if (reader == null)
            {
                throw new ArgumentNullException("reader");
            }
            ConfigValidator.Validate(cfg);
            string installMode;
            string parent;
            if (cfg.Meta.InstallToGameMods)
            {
                string resolvedGame = ResolveGameDirectory(gameDir, reader);
                ManifestService.EnsureSafeDirectory(resolvedGame, true);
                string pak = Path.Combine(
                    resolvedGame, "resource", "gamelogic.pak");
                if (!File.Exists(pak))
                {
                    throw new GameDirectoryException(
                        "缺少原版 gamelogic.pak：" + pak);
                }
                parent = Path.Combine(resolvedGame, "mods");
                PrepareRootDirectory(parent, false);
                installMode = ManifestService.InstallModeGameMods;
            }
            else
            {
                string output = cfg.Meta.OutputDir;
                if (string.IsNullOrEmpty(output) && !string.IsNullOrEmpty(gameDir))
                {
                    // 兼容测试或宿主显式传入的沙盒父目录；正式配置优先使用 meta.output_dir。
                    output = gameDir;
                }
                if (string.IsNullOrEmpty(output) || output.Trim().Length == 0)
                {
                    throw new UnsafePathException(
                        "导出到自定义目录时 meta.output_dir 不能为空");
                }
                parent = Path.GetFullPath(output.Trim());
                PrepareRootDirectory(parent, false);
                installMode = ManifestService.InstallModeCustomOutput;
            }
            return PublishCore(cfg, reader, parent, installMode, failHook);
        }

        /// <summary>
        /// 显式指定发布父目录并原子发布，主要用于沙盒与自动化测试。
        /// </summary>
        /// <param name="cfg">完整配置。</param>
        /// <param name="reader">只读原版 PAK 读取器。</param>
        /// <param name="outputParent">发布父目录。</param>
        /// <param name="failHook">测试注入的故障回调。</param>
        /// <returns>发布结果。</returns>
        public static PublishResult PublishTo(
            FrameTuneConfig cfg, PakReader reader,
            string outputParent, Action<string> failHook = null)
        {
            if (cfg == null)
            {
                throw new ArgumentNullException("cfg");
            }
            if (reader == null)
            {
                throw new ArgumentNullException("reader");
            }
            ConfigValidator.Validate(cfg);
            if (string.IsNullOrEmpty(outputParent))
            {
                throw new UnsafePathException("目标父目录不能为空");
            }
            string parent = Path.GetFullPath(outputParent);
            PrepareRootDirectory(parent, false);
            return PublishCore(
                cfg, reader, parent,
                ManifestService.InstallModeCustomOutput, failHook);
        }

        /// <summary>从显式参数或只读 PAK 路径解析游戏根目录。</summary>
        /// <param name="gameDir">显式游戏目录。</param>
        /// <param name="reader">只读 PAK 读取器。</param>
        /// <returns>游戏根目录绝对路径。</returns>
        private static string ResolveGameDirectory(string gameDir, PakReader reader)
        {
            if (!string.IsNullOrEmpty(gameDir))
            {
                return Path.GetFullPath(gameDir);
            }
            if (reader == null || string.IsNullOrEmpty(reader.PakPath))
            {
                throw new GameDirectoryException("无法从 PAK 路径反推游戏目录");
            }
            string resource = Path.GetDirectoryName(reader.PakPath);
            if (string.IsNullOrEmpty(resource))
            {
                throw new GameDirectoryException("无法从 PAK 路径反推 resource 目录");
            }
            string game = Path.GetDirectoryName(resource);
            if (string.IsNullOrEmpty(game))
            {
                throw new GameDirectoryException("无法从 PAK 路径反推游戏根目录");
            }
            return Path.GetFullPath(game);
        }

        /// <summary>确保发布根目录存在且路径链不含链接或重解析点。</summary>
        /// <param name="directory">发布根目录。</param>
        /// <param name="mustExist">是否要求目录已存在。</param>
        private static void PrepareRootDirectory(string directory, bool mustExist)
        {
            ManifestService.EnsureSafeDirectory(directory, mustExist);
            if (ManifestService.PathExists(directory))
            {
                if (!Directory.Exists(directory))
                {
                    throw new UnsafePathException("目标根路径不是目录：" + directory);
                }
                ManifestService.EnsureNotReparsePoint(directory);
                return;
            }
            if (mustExist)
            {
                throw new UnsafePathException("目标根目录不存在：" + directory);
            }
            Directory.CreateDirectory(directory);
            ManifestService.EnsureNotReparsePoint(directory);
        }

        /// <summary>
        /// 执行 staging 写入、独立审计、备份、提交与失败回滚的完整序列。
        /// </summary>
        /// <param name="cfg">完整配置。</param>
        /// <param name="reader">只读 PAK 读取器。</param>
        /// <param name="parent">发布父目录。</param>
        /// <param name="installMode">安装模式常量。</param>
        /// <param name="failHook">故障回调。</param>
        /// <returns>发布结果。</returns>
        private static PublishResult PublishCore(
            FrameTuneConfig cfg, PakReader reader, string parent,
            string installMode, Action<string> failHook)
        {
            ManifestService.EnsureSafeDirectory(parent, true);
            string target = Path.Combine(parent, cfg.Meta.ModName);
            if (ManifestService.PathExists(target))
            {
                ManifestService.EnsureNotReparsePoint(target);
                if (!Directory.Exists(target))
                {
                    throw new ForeignModDirectoryException(
                        "目标路径不是目录，拒绝覆盖：" + target);
                }
                if (!ManifestService.IsManagedModDirectory(target))
                {
                    throw new ForeignModDirectoryException(
                        "目标不是有效的 GOH FrameTune 托管模组，拒绝覆盖：" + target);
                }
            }

            string staging = ManifestService.CreateUniqueSibling(
                parent, ".gohft_staging_");
            string backup = null;
            bool backupMoved = false;
            bool committed = false;
            bool replacedExisting = false;
            AuditReport auditReport = null;
            try
            {
                Directory.CreateDirectory(staging);
                GeneratedModFiles generated =
                    GenerationPipeline.GenerateModFiles(cfg, reader);
                foreach (KeyValuePair<string, byte[]> pair in generated)
                {
                    string relative = ManifestService.ToPlatformPath(pair.Key);
                    string destination = Path.Combine(staging, relative);
                    string destinationParent = Path.GetDirectoryName(destination);
                    if (!string.IsNullOrEmpty(destinationParent))
                    {
                        Directory.CreateDirectory(destinationParent);
                    }
                    File.WriteAllBytes(destination, pair.Value);
                }
                byte[] modInfo = ManifestService.GenerateModInfo(cfg);
                File.WriteAllBytes(Path.Combine(staging, "mod.info"), modInfo);

                TreeHashSnapshot snapshot = ManifestService.ComputeTree(staging);
                ModManifest manifest = ManifestService.BuildManifest(
                    cfg, snapshot, reader.GetSha256(), installMode);
                ManifestService.WriteManifest(staging, manifest);
                TreeHashSnapshot recomputed = ManifestService.ComputeTree(staging);
                if (!string.Equals(
                        recomputed.Sha256, manifest.TreeSha256, StringComparison.Ordinal)
                    || recomputed.FileCount != manifest.FileCount)
                {
                    throw new ManifestException(
                        "staging 内容树写入后哈希或文件数发生变化");
                }
                CallHook(failHook, "after_staging");

                auditReport = IndependentAuditor.AuditDirectory(staging, reader);
                if (!auditReport.Passed)
                {
                    throw new AuditFailedException(auditReport);
                }
                CallHook(failHook, "after_audit");

                replacedExisting = Directory.Exists(target);
                if (replacedExisting)
                {
                    ManifestService.EnsureNotReparsePoint(target);
                    if (!ManifestService.IsManagedModDirectory(target))
                    {
                        throw new ForeignModDirectoryException(
                            "目标不是有效的 GOH FrameTune 托管模组，拒绝覆盖：" + target);
                    }
                    backup = ManifestService.CreateUniqueSibling(
                        parent, ".gohft_backup_");
                    Directory.Move(target, backup);
                    backupMoved = true;
                    CallHook(failHook, "after_backup");
                }

                CallHook(failHook, "before_commit");
                Directory.Move(staging, target);
                committed = true;
                CallHook(failHook, "after_commit");

                ModManifest committedManifest =
                    ManifestService.VerifyManifest(target);
                if (!string.Equals(
                    committedManifest.TreeSha256, manifest.TreeSha256,
                    StringComparison.Ordinal))
                {
                    throw new ManifestException(
                        "提交后清单哈希与 staging 审计不一致");
                }
                TreeHashSnapshot finalSnapshot = ManifestService.ComputeTree(target);
                long totalBytes = finalSnapshot.TotalBytes
                    + new FileInfo(Path.Combine(
                        target, ManifestService.ManifestFileName)).Length;
                if (backupMoved && backup != null && Directory.Exists(backup))
                {
                    try
                    {
                        ManifestService.DeleteDirectorySafely(backup);
                    }
                    catch (Exception)
                    {
                        // 新版本已通过校验；备份删除失败不撤销成功发布。
                    }
                    backup = null;
                    backupMoved = false;
                }
                return new PublishResult(
                    target, finalSnapshot.FileCount + 1, totalBytes,
                    finalSnapshot.Sha256, replacedExisting, installMode,
                    auditReport);
            }
            catch (Exception)
            {
                Rollback(target, staging, backup, backupMoved, committed);
                throw;
            }
        }

        /// <summary>按测试注入点调用故障回调。</summary>
        /// <param name="failHook">故障回调。</param>
        /// <param name="stage">阶段名称。</param>
        private static void CallHook(Action<string> failHook, string stage)
        {
            if (failHook != null)
            {
                failHook(stage);
            }
        }

        /// <summary>
        /// 回滚到发布前状态：删除未完成的新目录、恢复备份并清理 staging。
        /// </summary>
        /// <param name="target">最终目标目录。</param>
        /// <param name="staging">staging 目录。</param>
        /// <param name="backup">备份目录。</param>
        /// <param name="backupMoved">备份是否已从目标移出。</param>
        /// <param name="committed">新版本是否已提交到目标。</param>
        private static void Rollback(
            string target, string staging, string backup,
            bool backupMoved, bool committed)
        {
            try
            {
                if (committed && Directory.Exists(target))
                {
                    ManifestService.DeleteDirectorySafely(target);
                }
            }
            catch (Exception)
            {
                // 继续尝试恢复备份，最终由上层报告原始异常。
            }
            try
            {
                if (backupMoved && backup != null && Directory.Exists(backup))
                {
                    if (Directory.Exists(target))
                    {
                        ManifestService.DeleteDirectorySafely(target);
                    }
                    if (ManifestService.PathExists(target))
                    {
                        ManifestService.EnsureNotReparsePoint(target);
                        if (Directory.Exists(target))
                        {
                            ManifestService.DeleteDirectorySafely(target);
                        }
                        else
                        {
                            File.Delete(target);
                        }
                    }
                    Directory.Move(backup, target);
                }
            }
            catch (Exception)
            {
                // 备份恢复失败时保留 backup 供人工恢复，原始异常仍向上抛出。
            }
            try
            {
                if (Directory.Exists(staging))
                {
                    ManifestService.DeleteDirectorySafely(staging);
                }
            }
            catch (Exception)
            {
                // staging 清理失败不掩盖原始发布异常。
            }
        }

        /// <summary>
        /// 安全列出本工具托管模组；外源目录、链接与损坏清单静默跳过。
        /// </summary>
        /// <param name="rootDir">发布根目录。</param>
        /// <returns>有效托管目录绝对路径列表，按名称不区分大小写排序。</returns>
        public static List<string> ListManagedMods(string rootDir)
        {
            List<string> result = new List<string>();
            if (string.IsNullOrEmpty(rootDir) || !Directory.Exists(rootDir))
            {
                return result;
            }
            try
            {
                ManifestService.EnsureSafeDirectory(rootDir, true);
            }
            catch (Exception)
            {
                return result;
            }
            string[] directories;
            try
            {
                directories = Directory.GetDirectories(rootDir);
            }
            catch (Exception)
            {
                return result;
            }
            Array.Sort(directories, StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < directories.Length; index++)
            {
                string directory = directories[index];
                if (Path.GetFileName(directory).StartsWith(
                    ".gohft_", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                try
                {
                    if (ManifestService.IsReparsePoint(directory))
                    {
                        continue;
                    }
                }
                catch (Exception)
                {
                    continue;
                }
                if (ManifestService.IsManagedModDirectory(directory))
                {
                    result.Add(Path.GetFullPath(directory));
                }
            }
            return result;
        }

        /// <summary>
        /// 仅安全删除有效归属且不是链接/重解析点的本工具托管目录。
        /// </summary>
        /// <param name="modDir">待删除模组目录。</param>
        public static void RemoveManagedMod(string modDir)
        {
            if (string.IsNullOrEmpty(modDir))
            {
                throw new ForeignModDirectoryException("模组目录不能为空");
            }
            string target = Path.GetFullPath(modDir);
            if (!Directory.Exists(target))
            {
                throw new ForeignModDirectoryException("目标不是模组目录：" + target);
            }
            ManifestService.EnsureSafeDirectory(target, true);
            ManifestService.EnsureNotReparsePoint(target);
            if (!ManifestService.IsManagedModDirectory(target))
            {
                throw new ForeignModDirectoryException(
                    "拒绝删除非本工具托管模组：" + target);
            }
            ManifestService.DeleteDirectorySafely(target);
        }
    }
}
