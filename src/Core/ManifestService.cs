using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace GohFrameTune.Core
{
    /// <summary>
    /// 归属清单缺失、损坏或内容不一致时抛出的明确中文异常。
    /// </summary>
    public class ManifestException : FormatException
    {
        /// <summary>使用明确的中文原因构造异常。</summary>
        /// <param name="message">面向用户的中文错误信息。</param>
        public ManifestException(string message)
            : base(message)
        {
        }

        /// <summary>使用中文原因与内部异常构造异常。</summary>
        /// <param name="message">面向用户的中文错误信息。</param>
        /// <param name="innerException">导致失败的内部异常。</param>
        public ManifestException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    /// <summary>
    /// 路径包含链接、重解析点、路径穿越或不安全目录名时抛出的异常。
    /// </summary>
    public class UnsafePathException : Exception
    {
        /// <summary>使用明确的中文原因构造异常。</summary>
        /// <param name="message">面向用户的中文错误信息。</param>
        public UnsafePathException(string message)
            : base(message)
        {
        }
    }

    /// <summary>
    /// 目标目录不是本工具拥有且可安全替换的托管模组目录时抛出的异常。
    /// </summary>
    public class ForeignModDirectoryException : Exception
    {
        /// <summary>使用明确的中文原因构造异常。</summary>
        /// <param name="message">面向用户的中文错误信息。</param>
        public ForeignModDirectoryException(string message)
            : base(message)
        {
        }
    }

    /// <summary>
    /// 内容树中的单个文件记录：POSIX 相对路径、小写 SHA-256 与字节数。
    /// </summary>
    public sealed class TreeHashEntry
    {
        /// <summary>创建不可变的内容树文件记录。</summary>
        /// <param name="path">POSIX 相对路径。</param>
        /// <param name="sha256">小写 SHA-256 十六进制。</param>
        /// <param name="size">文件字节数。</param>
        public TreeHashEntry(string path, string sha256, long size)
        {
            Path = path;
            Sha256 = sha256;
            Size = size;
        }

        /// <summary>POSIX 相对路径，使用正斜杠分隔。</summary>
        public string Path { get; private set; }

        /// <summary>文件内容的小写 SHA-256 十六进制。</summary>
        public string Sha256 { get; private set; }

        /// <summary>文件字节数。</summary>
        public long Size { get; private set; }
    }

    /// <summary>
    /// 规范化目录树快照；保存聚合哈希、文件数、总字节数与逐文件记录。
    /// </summary>
    public sealed class TreeHashSnapshot
    {
        /// <summary>创建内容树快照。</summary>
        /// <param name="sha256">聚合 SHA-256。</param>
        /// <param name="files">按路径升序排列的文件记录。</param>
        /// <param name="totalBytes">全部文件字节数之和。</param>
        public TreeHashSnapshot(string sha256, List<TreeHashEntry> files, long totalBytes)
        {
            Sha256 = sha256;
            Files = files;
            TotalBytes = totalBytes;
        }

        /// <summary>按 path、NUL、sha256、换行聚合得到的小写 SHA-256。</summary>
        public string Sha256 { get; private set; }

        /// <summary>按 POSIX 相对路径升序排列的文件记录。</summary>
        public List<TreeHashEntry> Files { get; private set; }

        /// <summary>内容树中全部文件的字节数之和。</summary>
        public long TotalBytes { get; private set; }

        /// <summary>内容树中的文件数量。</summary>
        public int FileCount
        {
            get { return Files == null ? 0 : Files.Count; }
        }
    }

    /// <summary>
    /// 归属清单内记录的单个文件条目。
    /// </summary>
    public sealed class ManifestFileEntry
    {
        /// <summary>创建清单文件条目。</summary>
        /// <param name="path">POSIX 相对路径。</param>
        /// <param name="sha256">小写 SHA-256 十六进制。</param>
        /// <param name="size">文件字节数。</param>
        public ManifestFileEntry(string path, string sha256, long size)
        {
            Path = path;
            Sha256 = sha256;
            Size = size;
        }

        /// <summary>POSIX 相对路径。</summary>
        public string Path { get; private set; }

        /// <summary>文件内容的小写 SHA-256 十六进制。</summary>
        public string Sha256 { get; private set; }

        /// <summary>文件字节数。</summary>
        public long Size { get; private set; }
    }

    /// <summary>
    /// 已解析的 .goh_frametune_manifest.json 归属清单。
    /// </summary>
    public sealed class ModManifest
    {
        /// <summary>创建字段均已初始化的空清单对象。</summary>
        public ModManifest()
        {
            Generator = Product.AppName;
            Author = ManifestService.ManifestAuthor;
            Version = Product.AppVersion;
            SchemaVersion = ManifestService.ManifestSchemaVersion;
            ConfigHash = new string('0', 64);
            TreeSha256 = new string('0', 64);
            PakSha256 = new string('0', 64);
            CreatedAtUtc = string.Empty;
            InstallMode = ManifestService.InstallModeGameMods;
            Files = new List<ManifestFileEntry>();
        }

        /// <summary>清单生成器，固定为 GOH FrameTune。</summary>
        public string Generator { get; set; }

        /// <summary>作者标识，固定为 otto karius。</summary>
        public string Author { get; set; }

        /// <summary>
        /// 产品版本；写入时固定为当前 2.2.3，读取时兼容历史三段语义化版本（如 2.0.0、2.1.0、2.2.0、2.2.1、2.2.2）。
        /// </summary>
        public string Version { get; set; }

        /// <summary>清单结构版本，当前固定为 1。</summary>
        public int SchemaVersion { get; set; }

        /// <summary>完整配置规范 JSON 的 SHA-256。</summary>
        public string ConfigHash { get; set; }

        /// <summary>忽略清单自身后的内容树聚合 SHA-256。</summary>
        public string TreeSha256 { get; set; }

        /// <summary>生成所依据 gamelogic.pak 的 SHA-256。</summary>
        public string PakSha256 { get; set; }

        /// <summary>内容树中的文件数量。</summary>
        public int FileCount { get; set; }

        /// <summary>UTC 创建时间，格式为 yyyy-MM-ddTHH:mm:ssZ。</summary>
        public string CreatedAtUtc { get; set; }

        /// <summary>安装模式：game_mods 或 custom_output。</summary>
        public string InstallMode { get; set; }

        /// <summary>内容树逐文件记录，按路径升序排列。</summary>
        public List<ManifestFileEntry> Files { get; set; }
    }

    /// <summary>
    /// 归属清单、规范树哈希、安全路径与原子写盘的共享实现。
    /// </summary>
    public static class ManifestService
    {
        /// <summary>清单结构版本；后续结构变更时递增。</summary>
        public const int ManifestSchemaVersion = 1;

        /// <summary>安装到游戏 mods 目录的清单安装模式。</summary>
        public const string InstallModeGameMods = "game_mods";

        /// <summary>导出到自定义目录的清单安装模式。</summary>
        public const string InstallModeCustomOutput = "custom_output";

        /// <summary>作者标识；与 Python 黄金基线保持完全一致。</summary>
        public const string ManifestAuthor = "otto karius";

        /// <summary>内容树哈希使用的固定清单文件名。</summary>
        public const string ManifestFileName = ".goh_frametune_manifest.json";

        /// <summary>
        /// 归属清单允许的三段语义化版本格式；兼容历史 2.0.0、2.1.0、2.2.0、2.2.1、2.2.2 与当前 2.2.3。
        /// </summary>
        private static readonly Regex SemanticVersionPattern = new Regex(
            @"^\d+\.\d+\.\d+$", RegexOptions.CultureInvariant);

        private const uint FileAttributeReparsePoint = 0x0400;
        private const uint InvalidFileAttributes = 0xFFFFFFFF;
        private const int ErrorFileNotFound = 2;
        private const int ErrorPathNotFound = 3;
        private const uint MoveFileReplaceExisting = 0x00000001;
        private const uint MoveFileWriteThrough = 0x00000008;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetFileAttributesW(string fileName);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool MoveFileExW(
            string existingFileName, string newFileName, uint flags);

        /// <summary>
        /// 使用 Win32 GetFileAttributesW 判断路径本身是否带重解析点属性。
        /// </summary>
        /// <param name="path">待检查的绝对或相对路径。</param>
        /// <returns>路径存在且带 FILE_ATTRIBUTE_REPARSE_POINT 时返回 true。</returns>
        public static bool IsReparsePoint(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }
            if (Path.DirectorySeparatorChar != '\\')
            {
                FileAttributes attributes = File.GetAttributes(path);
                return (attributes & FileAttributes.ReparsePoint) != 0;
            }
            uint value = GetFileAttributesW(path);
            if (value == InvalidFileAttributes)
            {
                int error = Marshal.GetLastWin32Error();
                if (error == ErrorFileNotFound || error == ErrorPathNotFound)
                {
                    return false;
                }
                throw new IOException(
                    "无法读取路径属性：" + path + "（Win32 错误 "
                    + error.ToString(CultureInfo.InvariantCulture) + "）");
            }
            return (value & FileAttributeReparsePoint) != 0;
        }

        /// <summary>
        /// 判断文件或目录是否存在，包括损坏但仍占位的链接与重解析点。
        /// </summary>
        /// <param name="path">待检查路径。</param>
        /// <returns>路径存在时返回 true。</returns>
        public static bool PathExists(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }
            if (Path.DirectorySeparatorChar != '\\')
            {
                return File.Exists(path) || Directory.Exists(path);
            }
            uint value = GetFileAttributesW(path);
            if (value != InvalidFileAttributes)
            {
                return true;
            }
            int error = Marshal.GetLastWin32Error();
            if (error == ErrorFileNotFound || error == ErrorPathNotFound)
            {
                return false;
            }
            throw new IOException(
                "无法读取路径属性：" + path + "（Win32 错误 "
                + error.ToString(CultureInfo.InvariantCulture) + "）");
        }

        /// <summary>
        /// 拒绝符号链接、Windows 重解析点以及包含链接祖先的目录路径。
        /// </summary>
        /// <param name="directory">待检查目录。</param>
        /// <param name="mustExist">是否要求目录本身已经存在。</param>
        public static void EnsureSafeDirectory(string directory, bool mustExist)
        {
            if (string.IsNullOrEmpty(directory))
            {
                throw new UnsafePathException("目录路径不能为空");
            }
            string fullPath = Path.GetFullPath(directory);
            if (mustExist && !Directory.Exists(fullPath))
            {
                throw new UnsafePathException("目录不存在：" + fullPath);
            }
            string current = fullPath;
            while (!string.IsNullOrEmpty(current))
            {
                if (PathExists(current) && IsReparsePoint(current))
                {
                    throw new UnsafePathException(
                        "路径包含符号链接或重解析点：" + current);
                }
                DirectoryInfo parent = Directory.GetParent(current);
                if (parent == null)
                {
                    break;
                }
                current = parent.FullName;
            }
        }

        /// <summary>若路径本身是链接或重解析点则立即拒绝。</summary>
        /// <param name="path">待检查路径。</param>
        public static void EnsureNotReparsePoint(string path)
        {
            if (PathExists(path) && IsReparsePoint(path))
            {
                throw new UnsafePathException(
                    "拒绝访问符号链接或重解析点：" + path);
            }
        }

        /// <summary>
        /// 把相对路径安全规范化为正斜杠形式，拒绝空路径、绝对路径与 .. 穿越。
        /// </summary>
        /// <param name="value">待规范化的相对路径。</param>
        /// <returns>使用正斜杠的相对路径。</returns>
        public static string NormalizeRelativePath(string value)
        {
            if (value == null)
            {
                throw new UnsafePathException("相对路径不能为 null");
            }
            string replaced = value.Replace('\\', '/');
            if (replaced.Length == 0)
            {
                throw new UnsafePathException("相对路径不能为空");
            }
            if (replaced[0] == '/' || Path.IsPathRooted(value))
            {
                throw new UnsafePathException("相对路径不能是绝对路径：" + value);
            }
            string[] parts = replaced.Split('/');
            for (int index = 0; index < parts.Length; index++)
            {
                string part = parts[index];
                if (part.Length == 0 || part == "." || part == "..")
                {
                    throw new UnsafePathException("不安全的相对路径：" + value);
                }
                if (part.IndexOf('\0') >= 0)
                {
                    throw new UnsafePathException("相对路径不能包含 NUL 字符");
                }
                if (part.IndexOf(':') >= 0)
                {
                    throw new UnsafePathException(
                        "相对路径不能包含冒号或 NTFS 数据流：" + value);
                }
            }
            return string.Join("/", parts);
        }

        /// <summary>把相对路径转换为当前平台的目录分隔形式。</summary>
        /// <param name="relativePath">POSIX 或反斜杠相对路径。</param>
        /// <returns>平台原生相对路径。</returns>
        public static string ToPlatformPath(string relativePath)
        {
            string normalized = NormalizeRelativePath(relativePath);
            return normalized.Replace('/', Path.DirectorySeparatorChar);
        }

        /// <summary>计算字节数组的小写 SHA-256 十六进制。</summary>
        /// <param name="data">待计算字节。</param>
        /// <returns>64 位小写十六进制文本。</returns>
        public static string ComputeSha256(byte[] data)
        {
            if (data == null)
            {
                throw new ArgumentNullException("data");
            }
            using (SHA256 sha = SHA256.Create())
            {
                return ToHex(sha.ComputeHash(data));
            }
        }

        /// <summary>流式计算单个文件的小写 SHA-256。</summary>
        /// <param name="path">文件路径。</param>
        /// <returns>64 位小写十六进制文本。</returns>
        public static string ComputeFileSha256(string path)
        {
            using (FileStream stream = new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (SHA256 sha = SHA256.Create())
            {
                return ToHex(sha.ComputeHash(stream));
            }
        }

        /// <summary>把字节数组转换为小写十六进制文本。</summary>
        /// <param name="data">字节数组。</param>
        /// <returns>小写十六进制文本。</returns>
        private static string ToHex(byte[] data)
        {
            StringBuilder builder = new StringBuilder(data.Length * 2);
            for (int index = 0; index < data.Length; index++)
            {
                builder.Append(data[index].ToString("x2", CultureInfo.InvariantCulture));
            }
            return builder.ToString();
        }

        /// <summary>
        /// 递归收集目录内的全部普通文件，拒绝链接与重解析点，并忽略根清单自身。
        /// </summary>
        /// <param name="root">内容树根目录。</param>
        /// <param name="current">当前递归目录。</param>
        /// <param name="files">收集结果。</param>
        private static void CollectFiles(
            string root, string current, List<string> files)
        {
            string[] children = Directory.GetFiles(current);
            for (int index = 0; index < children.Length; index++)
            {
                string file = children[index];
                if (string.Equals(
                    Path.GetFileName(file), ManifestFileName, StringComparison.Ordinal)
                    && string.Equals(
                        Path.GetFullPath(current), Path.GetFullPath(root),
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (IsReparsePoint(file))
                {
                    throw new ManifestException(
                        "内容树不得包含符号链接或重解析点：" + file);
                }
                files.Add(file);
            }
            string[] directories = Directory.GetDirectories(current);
            for (int index = 0; index < directories.Length; index++)
            {
                string directory = directories[index];
                if (IsReparsePoint(directory))
                {
                    throw new ManifestException(
                        "内容树不得包含符号链接或重解析点：" + directory);
                }
                CollectFiles(root, directory, files);
            }
        }

        /// <summary>
        /// 按 POSIX 相对路径升序计算内容树快照；清单自身不参与聚合。
        /// </summary>
        /// <param name="rootDirectory">模组根目录。</param>
        /// <returns>内容树快照。</returns>
        public static TreeHashSnapshot ComputeTree(string rootDirectory)
        {
            if (string.IsNullOrEmpty(rootDirectory))
            {
                throw new ArgumentException("根目录不能为空", "rootDirectory");
            }
            string root = Path.GetFullPath(rootDirectory);
            if (!Directory.Exists(root))
            {
                throw new DirectoryNotFoundException("目录不存在：" + root);
            }
            EnsureNotReparsePoint(root);
            List<string> files = new List<string>();
            CollectFiles(root, root, files);
            List<TreeHashEntry> entries = new List<TreeHashEntry>(files.Count);
            long totalBytes = 0;
            for (int index = 0; index < files.Count; index++)
            {
                string file = files[index];
                string relative = RelativeToRoot(root, file);
                string hash = ComputeFileSha256(file);
                long size = new FileInfo(file).Length;
                entries.Add(new TreeHashEntry(relative, hash, size));
                totalBytes += size;
            }
            entries.Sort(delegate(TreeHashEntry left, TreeHashEntry right)
            {
                return string.CompareOrdinal(left.Path, right.Path);
            });
            using (SHA256 digest = SHA256.Create())
            {
                for (int index = 0; index < entries.Count; index++)
                {
                    TreeHashEntry entry = entries[index];
                    byte[] pathBytes = Encoding.UTF8.GetBytes(entry.Path);
                    digest.TransformBlock(pathBytes, 0, pathBytes.Length, null, 0);
                    byte[] zero = new byte[] { 0 };
                    digest.TransformBlock(zero, 0, zero.Length, null, 0);
                    byte[] hashBytes = Encoding.ASCII.GetBytes(entry.Sha256);
                    digest.TransformBlock(hashBytes, 0, hashBytes.Length, null, 0);
                    byte[] newline = new byte[] { (byte)'\n' };
                    digest.TransformBlock(newline, 0, newline.Length, null, 0);
                }
                digest.TransformFinalBlock(new byte[0], 0, 0);
                return new TreeHashSnapshot(ToHex(digest.Hash), entries, totalBytes);
            }
        }

        /// <summary>把根目录下的绝对文件路径转换为正斜杠相对路径。</summary>
        /// <param name="root">已规范化的根目录绝对路径。</param>
        /// <param name="file">位于根目录下的文件绝对路径。</param>
        /// <returns>POSIX 相对路径。</returns>
        private static string RelativeToRoot(string root, string file)
        {
            string trimmed = root.TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string prefix = trimmed + Path.DirectorySeparatorChar;
            if (!file.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new ManifestException("文件不在内容树根目录内：" + file);
            }
            return file.Substring(prefix.Length).Replace('\\', '/');
        }

        /// <summary>
        /// 计算忽略清单自身、按 POSIX 路径升序聚合的内容树 SHA-256。
        /// </summary>
        /// <param name="rootDirectory">模组根目录。</param>
        /// <returns>64 位小写十六进制聚合哈希。</returns>
        public static string ComputeDirectoryTreeHash(string rootDirectory)
        {
            return ComputeTree(rootDirectory).Sha256;
        }

        /// <summary>计算内容树哈希并输出文件数。</summary>
        /// <param name="rootDirectory">模组根目录。</param>
        /// <param name="fileCount">输出文件数（不含清单自身）。</param>
        /// <returns>64 位小写十六进制聚合哈希。</returns>
        public static string ComputeDirectoryTreeHash(
            string rootDirectory, out int fileCount)
        {
            TreeHashSnapshot snapshot = ComputeTree(rootDirectory);
            fileCount = snapshot.FileCount;
            return snapshot.Sha256;
        }

        /// <summary>计算内容树哈希并输出文件数与总字节数。</summary>
        /// <param name="rootDirectory">模组根目录。</param>
        /// <param name="fileCount">输出文件数（不含清单自身）。</param>
        /// <param name="totalBytes">输出总字节数。</param>
        /// <returns>64 位小写十六进制聚合哈希。</returns>
        public static string ComputeDirectoryTreeHash(
            string rootDirectory, out int fileCount, out long totalBytes)
        {
            TreeHashSnapshot snapshot = ComputeTree(rootDirectory);
            fileCount = snapshot.FileCount;
            totalBytes = snapshot.TotalBytes;
            return snapshot.Sha256;
        }

        /// <summary>ComputeTree 的同义方法，返回完整内容树快照。</summary>
        /// <param name="rootDirectory">模组根目录。</param>
        /// <returns>内容树快照。</returns>
        public static TreeHashSnapshot ComputeDirectoryTree(string rootDirectory)
        {
            return ComputeTree(rootDirectory);
        }

        /// <summary>
        /// 以配置的规范 JSON 计算清单 config_hash。
        /// </summary>
        /// <param name="cfg">完整配置。</param>
        /// <returns>规范 JSON 的小写 SHA-256。</returns>
        public static string ComputeConfigHash(FrameTuneConfig cfg)
        {
            if (cfg == null)
            {
                throw new ArgumentNullException("cfg");
            }
            return ComputeSha256(Presets.CanonicalJson(cfg));
        }

        /// <summary>生成带 UTC 时区、秒级精度的 ISO-8601 时间文本。</summary>
        /// <returns>形如 2026-01-01T00:00:00Z 的时间文本。</returns>
        public static string UtcNowIso()
        {
            return DateTime.UtcNow.ToString(
                "yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 生成 GoH 原版兼容、无 BOM 的 UTF-8 GEM mod.info。
        /// </summary>
        /// <param name="cfg">完整配置。</param>
        /// <returns>mod.info 字节。</returns>
        public static byte[] GenerateModInfo(FrameTuneConfig cfg)
        {
            if (cfg == null)
            {
                throw new ArgumentNullException("cfg");
            }
            ConfigValidator.Validate(cfg);
            StringBuilder text = new StringBuilder();
            text.Append("{mod\n");
            text.Append("\t{name ");
            text.Append(QuoteGem(cfg.Meta.DisplayName));
            text.Append("}\n");
            text.Append("\t{tags \"Mod\"}\n");
            text.Append("\t{desc ");
            text.Append(QuoteGem(cfg.Meta.Description));
            text.Append("}\n");
            text.Append("\t{minGameVersion ");
            text.Append(QuoteGem(cfg.Meta.MinGameVersion));
            text.Append("}\n");
            text.Append("\t{maxGameVersion ");
            text.Append(QuoteGem(cfg.Meta.MaxGameVersion));
            text.Append("}\n");
            text.Append("}\n");
            return new UTF8Encoding(false).GetBytes(text.ToString());
        }

        /// <summary>
        /// 把文本转义为双引号 GEM 字符串，仅转义反斜杠、引号、回车与换行。
        /// </summary>
        /// <param name="value">原始文本。</param>
        /// <returns>带双引号的 GEM 字符串。</returns>
        private static string QuoteGem(string value)
        {
            StringBuilder escaped = new StringBuilder(value.Length + 2);
            escaped.Append('"');
            for (int index = 0; index < value.Length; index++)
            {
                char current = value[index];
                if (current == '\\')
                {
                    escaped.Append("\\\\");
                }
                else if (current == '"')
                {
                    escaped.Append("\\\"");
                }
                else if (current == '\r')
                {
                    escaped.Append("\\r");
                }
                else if (current == '\n')
                {
                    escaped.Append("\\n");
                }
                else
                {
                    escaped.Append(current);
                }
            }
            escaped.Append('"');
            return escaped.ToString();
        }

        /// <summary>
        /// 依据内容树快照构造归属清单，写入固定作者、版本、配置哈希与安装模式。
        /// </summary>
        /// <param name="cfg">完整配置。</param>
        /// <param name="snapshot">内容树快照。</param>
        /// <param name="pakSha256">gamelogic.pak 的 SHA-256。</param>
        /// <param name="installMode">安装模式常量。</param>
        /// <returns>已填充的归属清单。</returns>
        public static ModManifest BuildManifest(
            FrameTuneConfig cfg, TreeHashSnapshot snapshot,
            string pakSha256, string installMode)
        {
            if (cfg == null)
            {
                throw new ArgumentNullException("cfg");
            }
            if (snapshot == null)
            {
                throw new ArgumentNullException("snapshot");
            }
            if (!IsLowerHex64(pakSha256))
            {
                throw new ManifestException("gamelogic.pak 的 SHA-256 必须是 64 位小写十六进制");
            }
            if (!string.Equals(installMode, InstallModeGameMods, StringComparison.Ordinal)
                && !string.Equals(installMode, InstallModeCustomOutput, StringComparison.Ordinal))
            {
                throw new ManifestException("未知安装模式：" + installMode);
            }
            ModManifest manifest = new ModManifest();
            manifest.Generator = Product.AppName;
            manifest.Author = ManifestAuthor;
            manifest.Version = Product.AppVersion;
            manifest.SchemaVersion = ManifestSchemaVersion;
            manifest.ConfigHash = ComputeConfigHash(cfg);
            manifest.TreeSha256 = snapshot.Sha256;
            manifest.PakSha256 = pakSha256;
            manifest.FileCount = snapshot.FileCount;
            manifest.CreatedAtUtc = UtcNowIso();
            manifest.InstallMode = installMode;
            for (int index = 0; index < snapshot.Files.Count; index++)
            {
                TreeHashEntry entry = snapshot.Files[index];
                manifest.Files.Add(
                    new ManifestFileEntry(entry.Path, entry.Sha256, entry.Size));
            }
            return manifest;
        }

        /// <summary>
        /// 把归属清单序列化为键升序、两空格缩进、以换行结尾的 UTF-8 JSON。
        /// </summary>
        /// <param name="manifest">待序列化清单。</param>
        /// <returns>规范 JSON 文本。</returns>
        public static string SerializeManifest(ModManifest manifest)
        {
            if (manifest == null)
            {
                throw new ArgumentNullException("manifest");
            }
            List<ManifestFileEntry> files =
                manifest.Files == null
                ? new List<ManifestFileEntry>()
                : new List<ManifestFileEntry>(manifest.Files);
            files.Sort(delegate(ManifestFileEntry left, ManifestFileEntry right)
            {
                return string.CompareOrdinal(left.Path, right.Path);
            });
            StringBuilder builder = new StringBuilder(4096);
            builder.Append("{\n");
            AppendJsonString(builder, "author", manifest.Author, 2, true);
            AppendJsonString(builder, "config_hash", manifest.ConfigHash, 2, true);
            AppendJsonString(builder, "created_at_utc", manifest.CreatedAtUtc, 2, true);
            builder.Append("  \"file_count\": ");
            builder.Append(manifest.FileCount.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\n");
            builder.Append("  \"files\": [");
            if (files.Count == 0)
            {
                builder.Append("],\n");
            }
            else
            {
                builder.Append('\n');
                for (int index = 0; index < files.Count; index++)
                {
                    ManifestFileEntry entry = files[index];
                    builder.Append("    {\n");
                    AppendJsonString(builder, "path", entry.Path, 6, true);
                    AppendJsonString(builder, "sha256", entry.Sha256, 6, true);
                    builder.Append("      \"size\": ");
                    builder.Append(entry.Size.ToString(CultureInfo.InvariantCulture));
                    builder.Append('\n');
                    builder.Append("    }");
                    if (index + 1 < files.Count)
                    {
                        builder.Append(',');
                    }
                    builder.Append('\n');
                }
                builder.Append("  ],\n");
            }
            AppendJsonString(builder, "generator", manifest.Generator, 2, true);
            AppendJsonString(builder, "install_mode", manifest.InstallMode, 2, true);
            AppendJsonString(builder, "pak_sha256", manifest.PakSha256, 2, true);
            builder.Append("  \"schema_version\": ");
            builder.Append(manifest.SchemaVersion.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\n");
            AppendJsonString(builder, "tree_sha256", manifest.TreeSha256, 2, true);
            AppendJsonString(builder, "version", manifest.Version, 2, false);
            builder.Append("}\n");
            return builder.ToString();
        }

        /// <summary>追加一个两空格缩进的 JSON 字符串成员。</summary>
        /// <param name="builder">输出缓冲。</param>
        /// <param name="key">成员名。</param>
        /// <param name="value">成员值。</param>
        /// <param name="indent">键前空格数。</param>
        /// <param name="comma">是否追加逗号。</param>
        private static void AppendJsonString(
            StringBuilder builder, string key, string value, int indent, bool comma)
        {
            builder.Append(' ', indent);
            builder.Append('"');
            builder.Append(EscapeJson(key));
            builder.Append("\": \"");
            builder.Append(EscapeJson(value));
            builder.Append('"');
            if (comma)
            {
                builder.Append(',');
            }
            builder.Append('\n');
        }

        /// <summary>转义 JSON 字符串中的特殊字符与控制字符。</summary>
        /// <param name="value">原始文本。</param>
        /// <returns>不含外层引号的转义文本。</returns>
        private static string EscapeJson(string value)
        {
            if (value == null)
            {
                return string.Empty;
            }
            StringBuilder builder = new StringBuilder(value.Length + 8);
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
            return builder.ToString();
        }

        /// <summary>
        /// 以同目录临时文件加原子替换写入 UTF-8 无 BOM 文本。
        /// </summary>
        /// <param name="path">目标文件路径。</param>
        /// <param name="text">待写入文本。</param>
        public static void WriteTextAtomic(string path, string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException("text");
            }
            WriteFileAtomic(path, new UTF8Encoding(false).GetBytes(text));
        }

        /// <summary>
        /// 以同目录临时文件加原子替换写入字节，失败时清理临时文件。
        /// </summary>
        /// <param name="path">目标文件路径。</param>
        /// <param name="data">待写入字节。</param>
        public static void WriteFileAtomic(string path, byte[] data)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("目标路径不能为空", "path");
            }
            if (data == null)
            {
                throw new ArgumentNullException("data");
            }
            string fullPath = Path.GetFullPath(path);
            string parent = Path.GetDirectoryName(fullPath);
            if (string.IsNullOrEmpty(parent))
            {
                throw new UnsafePathException("目标文件缺少父目录：" + path);
            }
            Directory.CreateDirectory(parent);
            EnsureSafeDirectory(parent, true);
            EnsureNotReparsePoint(fullPath);
            string temporary = Path.Combine(
                parent, "." + Path.GetFileName(fullPath) + "."
                + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (FileStream stream = new FileStream(
                    temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(data, 0, data.Length);
                    stream.Flush(true);
                }
                if (File.Exists(fullPath))
                {
                    if (Path.DirectorySeparatorChar == '\\')
                    {
                        bool moved = MoveFileExW(
                            temporary, fullPath,
                            MoveFileReplaceExisting | MoveFileWriteThrough);
                        if (!moved)
                        {
                            int error = Marshal.GetLastWin32Error();
                            throw new IOException(
                                "无法原子替换文件：" + fullPath + "（Win32 错误 "
                                + error.ToString(CultureInfo.InvariantCulture) + "）");
                        }
                    }
                    else
                    {
                        File.Delete(fullPath);
                        File.Move(temporary, fullPath);
                    }
                }
                else
                {
                    File.Move(temporary, fullPath);
                }
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    File.Delete(temporary);
                }
            }
        }

        /// <summary>
        /// 以原子方式写入模组根目录中的归属清单。
        /// </summary>
        /// <param name="modDir">模组根目录。</param>
        /// <param name="manifest">待写入清单。</param>
        public static void WriteManifest(string modDir, ModManifest manifest)
        {
            if (string.IsNullOrEmpty(modDir))
            {
                throw new ArgumentException("模组目录不能为空", "modDir");
            }
            WriteTextAtomic(
                Path.Combine(modDir, ManifestFileName),
                SerializeManifest(manifest));
        }

        /// <summary>WriteManifest 的同义方法，明确原子写入语义。</summary>
        /// <param name="modDir">模组根目录。</param>
        /// <param name="manifest">待写入清单。</param>
        public static void WriteManifestAtomic(string modDir, ModManifest manifest)
        {
            WriteManifest(modDir, manifest);
        }

        /// <summary>WriteFileAtomic 的同义方法，便于按字节数组调用。</summary>
        /// <param name="path">目标文件路径。</param>
        /// <param name="data">待写入字节。</param>
        public static void WriteAllBytesAtomic(string path, byte[] data)
        {
            WriteFileAtomic(path, data);
        }

        /// <summary>
        /// 读取并做结构与类型校验的归属清单，不做内容树重算。
        /// </summary>
        /// <param name="modDir">模组根目录。</param>
        /// <returns>已解析清单。</returns>
        public static ModManifest ReadManifest(string modDir)
        {
            if (string.IsNullOrEmpty(modDir))
            {
                throw new ManifestException("模组目录不能为空");
            }
            string path = Path.Combine(modDir, ManifestFileName);
            if (!File.Exists(path))
            {
                throw new ManifestException("缺少归属清单：" + path);
            }
            if (IsReparsePoint(modDir) || IsReparsePoint(path))
            {
                throw new ManifestException("归属清单不得是链接或重解析点");
            }
            byte[] raw;
            try
            {
                raw = File.ReadAllBytes(path);
            }
            catch (IOException ex)
            {
                throw new ManifestException("无法读取归属清单：" + path, ex);
            }
            string text = DecodeUtf8Strict(raw, "归属清单");
            JsonValue root;
            try
            {
                root = StrictJsonParser.Parse(text);
            }
            catch (ConfigValidationException ex)
            {
                throw new ManifestException("归属清单不是有效 JSON：" + ex.Message, ex);
            }
            JsonObject obj = root as JsonObject;
            if (obj == null)
            {
                throw new ManifestException("归属清单必须是 JSON 对象");
            }
            ModManifest manifest = new ModManifest();
            manifest.Generator = RequireString(obj, "generator");
            manifest.Author = RequireString(obj, "author");
            manifest.Version = RequireString(obj, "version");
            manifest.SchemaVersion = RequireInt(obj, "schema_version");
            manifest.ConfigHash = RequireString(obj, "config_hash");
            manifest.TreeSha256 = RequireString(obj, "tree_sha256");
            manifest.PakSha256 = RequireString(obj, "pak_sha256");
            manifest.FileCount = RequireInt(obj, "file_count");
            manifest.CreatedAtUtc = RequireString(obj, "created_at_utc");
            manifest.InstallMode = RequireString(obj, "install_mode");
            if (!string.Equals(manifest.Generator, Product.AppName, StringComparison.Ordinal))
            {
                throw new ManifestException("归属清单 generator 不是 GOH FrameTune");
            }
            if (!string.Equals(manifest.Author, ManifestAuthor, StringComparison.Ordinal))
            {
                throw new ManifestException("归属清单 author 必须为 otto karius");
            }
            // 只校验三段语义化版本格式，使 2.0.0 / 2.1.0 / 2.2.0 / 2.2.1 / 2.2.2 旧清单可继续被识别与覆盖。
            if (manifest.Version.Length == 0
                || !SemanticVersionPattern.IsMatch(manifest.Version))
            {
                throw new ManifestException(
                    "归属清单 version 必须是三段语义化版本，例如 2.0.0、2.1.0、2.2.0、2.2.1、2.2.2 或 2.2.3");
            }
            if (manifest.Author.Length == 0)
            {
                throw new ManifestException("归属清单 author 不能为空");
            }
            if (manifest.SchemaVersion != ManifestSchemaVersion)
            {
                throw new ManifestException("归属清单 schema_version 必须为 1");
            }
            if (!IsLowerHex64(manifest.ConfigHash))
            {
                throw new ManifestException("归属清单 config_hash 必须是 64 位小写 SHA-256");
            }
            if (!IsLowerHex64(manifest.TreeSha256))
            {
                throw new ManifestException("归属清单 tree_sha256 必须是 64 位小写 SHA-256");
            }
            if (!IsLowerHex64(manifest.PakSha256))
            {
                throw new ManifestException("归属清单 pak_sha256 必须是 64 位小写 SHA-256");
            }
            if (manifest.FileCount < 0)
            {
                throw new ManifestException("归属清单 file_count 必须是非负整数");
            }
            if (manifest.CreatedAtUtc.Length == 0)
            {
                throw new ManifestException("归属清单 created_at_utc 不能为空");
            }
            if (!string.Equals(
                manifest.InstallMode, InstallModeGameMods, StringComparison.Ordinal)
                && !string.Equals(
                    manifest.InstallMode, InstallModeCustomOutput, StringComparison.Ordinal))
            {
                throw new ManifestException("归属清单 install_mode 不合法");
            }
            if (!obj.ContainsKey("files"))
            {
                throw new ManifestException("归属清单缺少 files");
            }
            JsonArray files = obj["files"] as JsonArray;
            if (files == null)
            {
                throw new ManifestException("归属清单 files 必须是数组");
            }
            HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < files.Items.Count; index++)
            {
                JsonObject item = files.Items[index] as JsonObject;
                if (item == null)
                {
                    throw new ManifestException("归属清单 files 的元素必须是对象");
                }
                string itemPath;
                try
                {
                    itemPath = NormalizeRelativePath(RequireString(item, "path"));
                }
                catch (UnsafePathException ex)
                {
                    throw new ManifestException("归属清单 files.path 不合法：" + ex.Message);
                }
                string itemHash = RequireString(item, "sha256");
                long itemSize = RequireLong(item, "size");
                if (!IsLowerHex64(itemHash))
                {
                    throw new ManifestException("归属清单 files.sha256 必须是 64 位小写 SHA-256");
                }
                if (itemSize < 0)
                {
                    throw new ManifestException("归属清单 files.size 必须是非负整数");
                }
                if (!paths.Add(itemPath))
                {
                    throw new ManifestException("归属清单 files 包含重复路径：" + itemPath);
                }
                manifest.Files.Add(new ManifestFileEntry(itemPath, itemHash, itemSize));
            }
            if (manifest.FileCount != manifest.Files.Count)
            {
                throw new ManifestException("归属清单 file_count 与 files 数量不一致");
            }
            return manifest;
        }

        /// <summary>
        /// 读取归属清单并重算内容树，验证哈希、文件数与逐文件记录一致。
        /// </summary>
        /// <param name="modDir">模组根目录。</param>
        /// <returns>已验证清单。</returns>
        public static ModManifest VerifyManifest(string modDir)
        {
            ModManifest manifest = ReadManifest(modDir);
            TreeHashSnapshot snapshot = ComputeTree(modDir);
            if (!string.Equals(manifest.TreeSha256, snapshot.Sha256, StringComparison.Ordinal))
            {
                throw new ManifestException("归属清单 tree_sha256 与实际内容不一致");
            }
            if (manifest.FileCount != snapshot.FileCount)
            {
                throw new ManifestException("归属清单 file_count 与实际文件数不一致");
            }
            if (manifest.Files.Count != snapshot.Files.Count)
            {
                throw new ManifestException("归属清单 files 数量与实际文件数不一致");
            }
            for (int index = 0; index < snapshot.Files.Count; index++)
            {
                TreeHashEntry actual = snapshot.Files[index];
                bool found = false;
                for (int fileIndex = 0; fileIndex < manifest.Files.Count; fileIndex++)
                {
                    ManifestFileEntry expected = manifest.Files[fileIndex];
                    if (string.Equals(expected.Path, actual.Path, StringComparison.Ordinal))
                    {
                        if (!string.Equals(
                            expected.Sha256, actual.Sha256, StringComparison.Ordinal)
                            || expected.Size != actual.Size)
                        {
                            throw new ManifestException(
                                "归属清单文件记录与内容不一致：" + actual.Path);
                        }
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    throw new ManifestException(
                        "归属清单缺少内容文件记录：" + actual.Path);
                }
            }
            return manifest;
        }

        /// <summary>VerifyManifest 的同义方法，强调校验语义。</summary>
        /// <param name="modDir">模组根目录。</param>
        /// <returns>已验证清单。</returns>
        public static ModManifest ValidateManifest(string modDir)
        {
            return VerifyManifest(modDir);
        }

        /// <summary>
        /// 仅在归属清单完全有效且目录不是链接或重解析点时返回真。
        /// </summary>
        /// <param name="modDir">模组根目录。</param>
        /// <returns>有效托管目录返回 true。</returns>
        public static bool IsManagedModDirectory(string modDir)
        {
            if (string.IsNullOrEmpty(modDir) || !Directory.Exists(modDir))
            {
                return false;
            }
            try
            {
                if (IsReparsePoint(modDir))
                {
                    return false;
                }
                VerifyManifest(modDir);
                return true;
            }
            catch (ManifestException)
            {
                return false;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
        }

        /// <summary>IsManagedModDirectory 的短名同义方法。</summary>
        /// <param name="modDir">模组根目录。</param>
        /// <returns>有效托管目录返回 true。</returns>
        public static bool IsManagedModDir(string modDir)
        {
            return IsManagedModDirectory(modDir);
        }

        /// <summary>生成同目录中不会与现有文件或目录冲突的唯一名称。</summary>
        /// <param name="parent">父目录。</param>
        /// <param name="prefix">名称前缀。</param>
        /// <returns>不存在的完整路径。</returns>
        public static string CreateUniqueSibling(string parent, string prefix)
        {
            for (int attempt = 0; attempt < 1000; attempt++)
            {
                string candidate = Path.Combine(
                    parent, prefix + Guid.NewGuid().ToString("N"));
                if (!PathExists(candidate))
                {
                    return candidate;
                }
            }
            throw new IOException("无法生成唯一临时目录名：" + parent);
        }

        /// <summary>
        /// 安全递归删除目录；根或任意子项为链接/重解析点时拒绝或只删除链接本身。
        /// </summary>
        /// <param name="directory">待删除目录。</param>
        public static void DeleteDirectorySafely(string directory)
        {
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            {
                return;
            }
            EnsureNotReparsePoint(directory);
            string[] files = Directory.GetFiles(directory);
            for (int index = 0; index < files.Length; index++)
            {
                if (IsReparsePoint(files[index]))
                {
                    throw new UnsafePathException(
                        "拒绝删除包含链接的目录：" + files[index]);
                }
                File.Delete(files[index]);
            }
            string[] children = Directory.GetDirectories(directory);
            for (int index = 0; index < children.Length; index++)
            {
                if (IsReparsePoint(children[index]))
                {
                    throw new UnsafePathException(
                        "拒绝删除包含链接的目录：" + children[index]);
                }
                DeleteDirectorySafely(children[index]);
            }
            Directory.Delete(directory, false);
        }

        /// <summary>校验文本是否为 64 位小写十六进制 SHA-256。</summary>
        /// <param name="value">待校验文本。</param>
        /// <returns>格式正确时返回 true。</returns>
        private static bool IsLowerHex64(string value)
        {
            if (value == null || value.Length != 64)
            {
                return false;
            }
            for (int index = 0; index < value.Length; index++)
            {
                char current = value[index];
                if (!((current >= '0' && current <= '9')
                    || (current >= 'a' && current <= 'f')))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>严格解码无 BOM 的 UTF-8 字节并验证可无损往返。</summary>
        /// <param name="raw">原始字节。</param>
        /// <param name="label">错误信息中的文件类型标签。</param>
        /// <returns>解码文本。</returns>
        private static string DecodeUtf8Strict(byte[] raw, string label)
        {
            if (raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF)
            {
                throw new ManifestException(label + "不得包含 UTF-8 BOM");
            }
            UTF8Encoding encoding = new UTF8Encoding(false, true);
            string text;
            try
            {
                text = encoding.GetString(raw);
            }
            catch (DecoderFallbackException ex)
            {
                throw new ManifestException(label + "不是有效 UTF-8：" + ex.Message, ex);
            }
            byte[] roundTrip = encoding.GetBytes(text);
            if (roundTrip.Length != raw.Length)
            {
                throw new ManifestException(label + "无法无损往返 UTF-8 编码");
            }
            for (int index = 0; index < raw.Length; index++)
            {
                if (roundTrip[index] != raw[index])
                {
                    throw new ManifestException(label + "无法无损往返 UTF-8 编码");
                }
            }
            return text;
        }

        /// <summary>从 JSON 对象读取必需的非空字符串成员。</summary>
        /// <param name="obj">JSON 对象。</param>
        /// <param name="key">成员名。</param>
        /// <returns>字符串值。</returns>
        private static string RequireString(JsonObject obj, string key)
        {
            JsonValue value;
            if (!obj.TryGetValue(key, out value))
            {
                throw new ManifestException("归属清单缺少字段：" + key);
            }
            JsonString text = value as JsonString;
            if (text == null)
            {
                throw new ManifestException("归属清单字段 " + key + " 必须是字符串");
            }
            return text.Value;
        }

        /// <summary>从 JSON 对象读取必需的精确整数成员。</summary>
        /// <param name="obj">JSON 对象。</param>
        /// <param name="key">成员名。</param>
        /// <returns>整数值。</returns>
        private static int RequireInt(JsonObject obj, string key)
        {
            long value = RequireLong(obj, key);
            if (value < int.MinValue || value > int.MaxValue)
            {
                throw new ManifestException("归属清单字段 " + key + " 超出整数范围");
            }
            return (int)value;
        }

        /// <summary>从 JSON 对象读取必需的精确长整数成员。</summary>
        /// <param name="obj">JSON 对象。</param>
        /// <param name="key">成员名。</param>
        /// <returns>长整数值。</returns>
        private static long RequireLong(JsonObject obj, string key)
        {
            JsonValue value;
            if (!obj.TryGetValue(key, out value))
            {
                throw new ManifestException("归属清单缺少字段：" + key);
            }
            JsonNumber number = value as JsonNumber;
            long parsed;
            if (number == null || !number.IsIntegerSyntax
                || !number.TryGetInt64(out parsed))
            {
                throw new ManifestException("归属清单字段 " + key + " 必须是整数");
            }
            return parsed;
        }
    }
}
