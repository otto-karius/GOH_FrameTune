using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GohFrameTune.Core
{
    /// <summary>
    /// Steam 或 GoH 安装目录无法可靠定位时抛出的错误。
    /// </summary>
    public class GameDirectoryException : Exception
    {
        /// <summary>使用明确的中文原因构造异常。</summary>
        /// <param name="message">面向用户的中文错误信息。</param>
        public GameDirectoryException(string message)
            : base(message)
        {
        }

        /// <summary>使用明确的中文原因与内部异常构造异常。</summary>
        /// <param name="message">面向用户的中文错误信息。</param>
        /// <param name="innerException">导致定位失败的内部异常。</param>
        public GameDirectoryException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    /// <summary>
    /// gamelogic.pak 不存在、损坏或不是安全 ZIP 时抛出的错误。
    /// </summary>
    public class PakFormatException : Exception
    {
        /// <summary>使用明确的中文原因构造异常。</summary>
        /// <param name="message">面向用户的中文错误信息。</param>
        public PakFormatException(string message)
            : base(message)
        {
        }

        /// <summary>使用明确的中文原因与内部异常构造异常。</summary>
        /// <param name="message">面向用户的中文错误信息。</param>
        /// <param name="innerException">导致读取失败的内部异常。</param>
        public PakFormatException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    /// <summary>
    /// 定位 Steam 库、GoH 游戏目录，并只读访问 gamelogic.pak。
    /// </summary>
    public sealed class PakReader : IDisposable
    {
        /// <summary>GoH 在 Steam 中的 AppID。</summary>
        public const string GoHAppId = "400750";

        private sealed class RegistryProbe
        {
            public RegistryHive Hive;
            public string SubKey;
            public string ValueName;
        }

        private readonly string _pakPath;
        private FileStream _stream;
        private ZipArchive _archive;
        private Dictionary<string, ZipArchiveEntry> _names;
        private string _sha256;
        private bool _disposed;

        /// <summary>打开只读 ZIP，默认只校验目录，显式请求时再扫描全部 CRC。</summary>
        /// <param name="pakPath">gamelogic.pak 完整路径。</param>
        /// <param name="verifyCrc">是否完整读取全部条目以验证 CRC。</param>
        public PakReader(string pakPath, bool verifyCrc = false)
        {
            if (pakPath == null)
            {
                throw new ArgumentNullException("pakPath");
            }
            _pakPath = Path.GetFullPath(pakPath);
            if (!File.Exists(_pakPath))
            {
                throw new PakFormatException("找不到包文件：" + _pakPath);
            }
            VerifyCrc = verifyCrc;
            try
            {
                _stream = new FileStream(
                    _pakPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                _archive = new ZipArchive(_stream, ZipArchiveMode.Read, false);
                _names = LoadNames();
            }
            catch (InvalidDataException ex)
            {
                Dispose();
                throw new PakFormatException("gamelogic.pak 不是有效 ZIP：" + ex.Message, ex);
            }
            catch (IOException ex)
            {
                Dispose();
                throw new PakFormatException("gamelogic.pak 不是有效 ZIP：" + ex.Message, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                Dispose();
                throw new PakFormatException("无法读取 gamelogic.pak：" + ex.Message, ex);
            }
            catch (NotSupportedException ex)
            {
                Dispose();
                throw new PakFormatException("gamelogic.pak 不是有效 ZIP：" + ex.Message, ex);
            }
            catch (PakFormatException)
            {
                Dispose();
                throw;
            }
            if (_names.Count == 0)
            {
                Dispose();
                throw new PakFormatException("gamelogic.pak 不含有效文件目录");
            }
            if (verifyCrc)
            {
                VerifyAllCrc();
            }
        }

        /// <summary>是否在打开时执行了全包 CRC 校验。</summary>
        public bool VerifyCrc { get; private set; }

        /// <summary>返回只读包文件完整路径。</summary>
        public string PakPath
        {
            get { return _pakPath; }
        }

        /// <summary>从自动或自定义游戏目录打开 gamelogic.pak。</summary>
        /// <param name="gameDir">可选游戏根目录；为空时自动定位。</param>
        /// <param name="verifyCrc">是否完整读取全部条目以验证 CRC。</param>
        /// <returns>新的只读 PakReader。</returns>
        public static PakReader FromGameDir(string gameDir = null, bool verifyCrc = false)
        {
            string resolved = FindGameDir(gameDir);
            return new PakReader(
                Path.Combine(resolved, "resource", "gamelogic.pak"), verifyCrc);
        }

        /// <summary>
        /// 读取 binaries\x64\call_to_arms.exe 的产品版本或文件版本，供 UI 状态条显示。
        /// </summary>
        /// <param name="gameDir">GoH 游戏根目录。</param>
        /// <returns>形如 v1.0.6.9 的版本文本；无法读取时返回 null。</returns>
        public static string DetectGameVersion(string gameDir)
        {
            if (string.IsNullOrEmpty(gameDir))
            {
                return null;
            }
            string executable;
            try
            {
                executable = Path.Combine(gameDir, "binaries", "x64", "call_to_arms.exe");
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (NotSupportedException)
            {
                return null;
            }
            if (!File.Exists(executable))
            {
                return null;
            }
            string raw = string.Empty;
            try
            {
                FileVersionInfo info = FileVersionInfo.GetVersionInfo(executable);
                raw = info.ProductVersion;
                if (string.IsNullOrEmpty(raw))
                {
                    raw = info.FileVersion;
                }
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (SecurityException)
            {
                return null;
            }
            if (string.IsNullOrEmpty(raw))
            {
                return null;
            }
            raw = raw.Trim();
            int dash = raw.IndexOf('-');
            if (dash > 0)
            {
                raw = raw.Substring(0, dash).Trim();
            }
            if (raw.Length == 0)
            {
                return null;
            }
            if (raw.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                return raw;
            }
            return "v" + raw;
        }

        /// <summary>
        /// 定位 GoH 根目录并验证 resource\gamelogic.pak 存在。
        /// </summary>
        /// <param name="gameDir">可选的自定义游戏根目录。</param>
        /// <returns>规范化后的游戏根目录。</returns>
        public static string FindGameDir(string gameDir = null)
        {
            List<string> candidates = new List<string>();
            if (!string.IsNullOrEmpty(gameDir))
            {
                candidates.Add(gameDir);
            }
            else
            {
                List<string> libraries = LocateSteamLibraries();
                for (int index = 0; index < libraries.Count; index++)
                {
                    candidates.AddRange(CandidateGameDirs(libraries[index]));
                }
            }
            for (int index = 0; index < candidates.Count; index++)
            {
                string resolved;
                try
                {
                    resolved = Path.GetFullPath(candidates[index]);
                }
                catch (ArgumentException)
                {
                    continue;
                }
                catch (NotSupportedException)
                {
                    continue;
                }
                if (Directory.Exists(resolved)
                    && File.Exists(Path.Combine(
                        resolved, "resource", "gamelogic.pak")))
                {
                    return resolved;
                }
            }
            throw new GameDirectoryException(
                "无法定位有效 GoH 目录：需要存在 resource\\gamelogic.pak");
        }

        /// <summary>
        /// 定位 Steam 根目录及其 libraryfolders.vdf 声明的全部库目录。
        /// </summary>
        /// <returns>去重且实际存在的库目录列表。</returns>
        public static List<string> LocateSteamLibraries()
        {
            List<string> roots = SteamRootsFromRegistry();
            AddEnvironmentSteamRoot(roots, "PROGRAMFILES(X86)");
            AddEnvironmentSteamRoot(roots, "PROGRAMFILES");
            roots.AddRange(FallbackSteamRoots());

            List<string> uniqueRoots = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < roots.Count; index++)
            {
                string root = NormalizeExistingDirectory(roots[index]);
                if (root == null || !seen.Add(root))
                {
                    continue;
                }
                uniqueRoots.Add(root);
            }

            List<string> libraries = new List<string>();
            for (int index = 0; index < uniqueRoots.Count; index++)
            {
                string root = uniqueRoots[index];
                libraries.Add(root);
                if (Directory.Exists(Path.Combine(root, "steamapps", "common")))
                {
                    libraries.Add(Path.Combine(root, "steamapps"));
                }
                string vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                if (!File.Exists(vdf))
                {
                    string fallback = Path.Combine(root, "libraryfolders.vdf");
                    if (File.Exists(fallback))
                    {
                        vdf = fallback;
                    }
                }
                if (!File.Exists(vdf))
                {
                    continue;
                }
                string text;
                try
                {
                    text = File.ReadAllText(vdf, new UTF8Encoding(false, true));
                }
                catch (IOException)
                {
                    continue;
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }
                catch (DecoderFallbackException)
                {
                    continue;
                }
                libraries.AddRange(ExtractVdfPaths(text));
            }

            List<string> result = new List<string>();
            seen.Clear();
            for (int index = 0; index < libraries.Count; index++)
            {
                string library = NormalizeExistingDirectory(libraries[index]);
                if (library == null || !seen.Add(library))
                {
                    continue;
                }
                result.Add(library);
            }
            return result;
        }

        /// <summary>从 Steam 注册表值与 SteamExe 反推 Steam 根目录。</summary>
        /// <returns>可能存在的 Steam 根目录文本列表。</returns>
        private static List<string> SteamRootsFromRegistry()
        {
            RegistryProbe[] probes = new RegistryProbe[]
            {
                NewProbe(RegistryHive.CurrentUser, @"Software\Valve\Steam", "SteamPath"),
                NewProbe(RegistryHive.LocalMachine,
                    @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"),
                NewProbe(RegistryHive.LocalMachine,
                    @"SOFTWARE\Valve\Steam", "InstallPath"),
                NewProbe(RegistryHive.CurrentUser,
                    @"Software\WOW6432Node\Valve\Steam", "SteamPath")
            };
            List<string> roots = new List<string>();
            for (int index = 0; index < probes.Length; index++)
            {
                RegistryProbe probe = probes[index];
                try
                {
                    using (RegistryKey baseKey = RegistryKey.OpenBaseKey(
                        probe.Hive, RegistryView.Default))
                    using (RegistryKey key = baseKey.OpenSubKey(probe.SubKey))
                    {
                        if (key == null)
                        {
                            continue;
                        }
                        object value = key.GetValue(probe.ValueName);
                        string text = value as string;
                        if (!string.IsNullOrEmpty(text) && text.Trim().Length > 0)
                        {
                            roots.Add(NormalizeWindowsPath(text.Trim()));
                        }
                        if (!string.Equals(probe.ValueName, "SteamPath",
                            StringComparison.Ordinal))
                        {
                            continue;
                        }
                        object steamExe = key.GetValue("SteamExe");
                        string executable = steamExe as string;
                        if (!string.IsNullOrEmpty(executable)
                            && executable.Trim().Length > 0)
                        {
                            string normalized = NormalizeWindowsPath(executable.Trim());
                            string parent = Path.GetDirectoryName(normalized);
                            if (!string.IsNullOrEmpty(parent))
                            {
                                roots.Add(parent);
                            }
                        }
                    }
                }
                catch (SecurityException)
                {
                    continue;
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }
                catch (IOException)
                {
                    continue;
                }
            }
            return roots;
        }

        /// <summary>构造一个注册表探测项。</summary>
        /// <param name="hive">注册表根键。</param>
        /// <param name="subKey">子键路径。</param>
        /// <param name="valueName">值名称。</param>
        /// <returns>探测项。</returns>
        private static RegistryProbe NewProbe(
            RegistryHive hive, string subKey, string valueName)
        {
            RegistryProbe probe = new RegistryProbe();
            probe.Hive = hive;
            probe.SubKey = subKey;
            probe.ValueName = valueName;
            return probe;
        }

        /// <summary>清理注册表或 VDF 中可能出现的转义反斜杠。</summary>
        /// <param name="value">原始路径文本。</param>
        /// <returns>清理后的路径文本。</returns>
        private static string NormalizeWindowsPath(string value)
        {
            return value.Replace("\\\\", "\\");
        }

        /// <summary>把环境变量指向的 Steam 目录加入候选。</summary>
        /// <param name="roots">候选根目录列表。</param>
        /// <param name="variable">环境变量名。</param>
        private static void AddEnvironmentSteamRoot(List<string> roots, string variable)
        {
            string basePath = Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrEmpty(basePath))
            {
                return;
            }
            roots.Add(Path.Combine(basePath, "Steam"));
        }

        /// <summary>返回常见盘符上的 Steam 安装位置。</summary>
        /// <returns>候选根目录列表。</returns>
        private static List<string> FallbackSteamRoots()
        {
            List<string> roots = new List<string>();
            const string Drives = "CDEFGHIJKLMNOPQRSTUVWXYZ";
            for (int index = 0; index < Drives.Length; index++)
            {
                string drive = Drives[index].ToString();
                roots.Add(drive + ":\\Steam");
                roots.Add(drive + ":\\SteamLibrary");
                roots.Add(drive + ":\\Games\\Steam");
                roots.Add(drive + ":\\Program Files (x86)\\Steam");
                roots.Add(drive + ":\\Steam\\steamapps");
            }
            return roots;
        }

        /// <summary>从 libraryfolders.vdf 提取已声明的库根目录。</summary>
        /// <param name="text">VDF 文本。</param>
        /// <returns>库根目录列表。</returns>
        private static List<string> ExtractVdfPaths(string text)
        {
            Regex pattern = new Regex(
                @"""path""\s+""((?:\\.|[^""])*)""", RegexOptions.IgnoreCase);
            List<string> paths = new List<string>();
            MatchCollection matches = pattern.Matches(text);
            for (int index = 0; index < matches.Count; index++)
            {
                string raw = matches[index].Groups[1].Value.Replace("\\\\", "\\");
                if (!string.IsNullOrEmpty(raw))
                {
                    paths.Add(raw);
                }
            }
            return paths;
        }

        /// <summary>返回某个 Steam 库下 GoH 的常见目录。</summary>
        /// <param name="libraryRoot">Steam 库根目录。</param>
        /// <returns>候选游戏目录列表。</returns>
        private static List<string> CandidateGameDirs(string libraryRoot)
        {
            string common = string.Equals(
                Path.GetFileName(libraryRoot.TrimEnd('\\', '/')), "steamapps",
                StringComparison.OrdinalIgnoreCase)
                ? Path.Combine(libraryRoot, "common")
                : Path.Combine(libraryRoot, "steamapps", "common");
            List<string> candidates = new List<string>();
            candidates.Add(Path.Combine(common, "Call to Arms - Gates of Hell"));
            candidates.Add(Path.Combine(common, "Call to Arms"));
            try
            {
                if (Directory.Exists(common))
                {
                    string[] directories = Directory.GetDirectories(common);
                    for (int index = 0; index < directories.Length; index++)
                    {
                        string name = Path.GetFileName(directories[index]);
                        if (name.IndexOf("call to arms", StringComparison.OrdinalIgnoreCase) >= 0
                            && name.IndexOf("gates of hell",
                                StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            candidates.Add(directories[index]);
                        }
                    }
                }
            }
            catch (IOException)
            {
                // 目录枚举失败时仍保留精确名称候选。
            }
            catch (UnauthorizedAccessException)
            {
                // 目录枚举失败时仍保留精确名称候选。
            }
            return candidates;
        }

        /// <summary>规范化并确认目录存在；不存在时返回 null。</summary>
        /// <param name="path">候选目录。</param>
        /// <returns>完整路径或 null。</returns>
        private static string NormalizeExistingDirectory(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }
            try
            {
                string resolved = Path.GetFullPath(path);
                return Directory.Exists(resolved) ? resolved : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (NotSupportedException)
            {
                return null;
            }
        }

        /// <summary>一次读取全部文件条目并缓存规范名到条目的映射。</summary>
        /// <returns>规范名到 ZIP 条目的映射。</returns>
        private Dictionary<string, ZipArchiveEntry> LoadNames()
        {
            ZipArchive archive = RequireArchive();
            Dictionary<string, ZipArchiveEntry> names =
                new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
            for (int index = 0; index < archive.Entries.Count; index++)
            {
                ZipArchiveEntry entry = archive.Entries[index];
                if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
                {
                    continue;
                }
                string safeName = NormalizeEntryName(entry.FullName);
                names[safeName] = entry;
            }
            return names;
        }

        /// <summary>把包内条目名统一为安全 POSIX 相对名。</summary>
        /// <param name="name">ZIP 原始条目名。</param>
        /// <returns>安全 POSIX 相对名。</returns>
        private static string NormalizeEntryName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new PakFormatException("非法包内路径：空名称");
            }
            string normalized = name.Replace('\\', '/').TrimStart('/');
            string[] parts = normalized.Split('/');
            List<string> safeParts = new List<string>();
            for (int index = 0; index < parts.Length; index++)
            {
                string part = parts[index];
                if (part.Length == 0 || part == ".")
                {
                    continue;
                }
                if (part == "..")
                {
                    throw new PakFormatException("非法包内路径：" + name);
                }
                safeParts.Add(part);
            }
            if (safeParts.Count == 0)
            {
                throw new PakFormatException("非法包内路径：" + name);
            }
            return string.Join("/", safeParts.ToArray());
        }

        /// <summary>返回已打开的 ZIP，关闭后再次访问时给出明确错误。</summary>
        /// <returns>只读 ZIP。</returns>
        private ZipArchive RequireArchive()
        {
            if (_disposed || _archive == null)
            {
                throw new PakFormatException("PakReader 已关闭，不能继续读取");
            }
            return _archive;
        }

        /// <summary>列出包内文件，可按安全 POSIX 前缀过滤。</summary>
        /// <param name="prefix">可选目录前缀。</param>
        /// <returns>按键升序排列的规范文件路径。</returns>
        public List<string> ListFiles(string prefix = "")
        {
            RequireArchive();
            string basePrefix = (prefix ?? string.Empty).Replace('\\', '/').Trim('/');
            if (basePrefix.Length > 0)
            {
                basePrefix = NormalizeEntryName(basePrefix);
            }
            List<string> result = new List<string>();
            string match = basePrefix.Length == 0 ? string.Empty : basePrefix + "/";
            foreach (string name in _names.Keys)
            {
                if (match.Length == 0
                    || name.StartsWith(match, StringComparison.Ordinal))
                {
                    result.Add(name);
                }
            }
            result.Sort(StringComparer.Ordinal);
            return result;
        }

        /// <summary>读取指定条目的原始字节。</summary>
        /// <param name="name">包内文件路径。</param>
        /// <returns>文件原始字节。</returns>
        public byte[] ReadBytes(string name)
        {
            RequireArchive();
            string safeName = NormalizeEntryName(name);
            ZipArchiveEntry entry;
            if (!_names.TryGetValue(safeName, out entry))
            {
                throw new PakFormatException("包内不存在文件：" + safeName);
            }
            try
            {
                using (Stream stream = entry.Open())
                using (MemoryStream output = new MemoryStream())
                {
                    byte[] buffer = new byte[8192];
                    int read;
                    while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, read);
                    }
                    return output.ToArray();
                }
            }
            catch (InvalidDataException ex)
            {
                throw new PakFormatException(
                    "读取包内文件失败：" + safeName + "：" + ex.Message, ex);
            }
            catch (IOException ex)
            {
                throw new PakFormatException(
                    "读取包内文件失败：" + safeName + "：" + ex.Message, ex);
            }
        }

        /// <summary>读取指定条目并严格解码文本。</summary>
        /// <param name="name">包内文件路径。</param>
        /// <param name="encoding">可选编码；默认无 BOM 严格 UTF-8。</param>
        /// <returns>解码后的文本。</returns>
        public string ReadText(string name, Encoding encoding = null)
        {
            byte[] raw = ReadBytes(name);
            UTF8Encoding utf8 = new UTF8Encoding(false, true);
            Encoding effective = encoding == null ? utf8 : encoding;
            try
            {
                return effective.GetString(raw);
            }
            catch (DecoderFallbackException ex)
            {
                throw new PakFormatException(
                    "包内文件不是有效 " + effective.WebName + "：" + name, ex);
            }
        }

        /// <summary>计算并缓存整个 gamelogic.pak 的小写 SHA-256。</summary>
        /// <returns>64 位小写十六进制哈希。</returns>
        public string GetSha256()
        {
            if (_sha256 != null)
            {
                return _sha256;
            }
            using (FileStream stream = new FileStream(
                _pakPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (SHA256 sha = SHA256.Create())
            {
                byte[] digest = sha.ComputeHash(stream);
                StringBuilder builder = new StringBuilder(digest.Length * 2);
                for (int index = 0; index < digest.Length; index++)
                {
                    builder.Append(digest[index].ToString("x2", CultureInfo.InvariantCulture));
                }
                _sha256 = builder.ToString();
                return _sha256;
            }
        }

        /// <summary>完整读取全部条目以验证 ZIP CRC。</summary>
        private void VerifyAllCrc()
        {
            ZipArchive archive = RequireArchive();
            try
            {
                byte[] buffer = new byte[8192];
                for (int index = 0; index < archive.Entries.Count; index++)
                {
                    ZipArchiveEntry entry = archive.Entries[index];
                    if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
                    {
                        continue;
                    }
                    using (Stream stream = entry.Open())
                    {
                        while (stream.Read(buffer, 0, buffer.Length) > 0)
                        {
                            // 读取全部内容即可触发 ZIP 层 CRC 校验。
                        }
                    }
                }
            }
            catch (InvalidDataException ex)
            {
                Dispose();
                throw new PakFormatException(
                    "gamelogic.pak CRC 校验失败：" + ex.Message, ex);
            }
            catch (IOException ex)
            {
                Dispose();
                throw new PakFormatException(
                    "gamelogic.pak CRC 校验失败：" + ex.Message, ex);
            }
        }

        /// <summary>幂等关闭底层只读 ZIP 并释放文件句柄。</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            if (_archive != null)
            {
                _archive.Dispose();
                _archive = null;
            }
            if (_stream != null)
            {
                _stream.Dispose();
                _stream = null;
            }
            _names = null;
        }
    }
}
