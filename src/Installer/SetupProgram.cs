using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GohFrameTune.Setup
{
    /// <summary>安装器固定产品信息；所有标题、目录名与资源名只在此处定义。</summary>
    internal static class SetupInfo
    {
        /// <summary>语义化产品版本。</summary>
        internal const string Version = "2.2.3";

        /// <summary>产品短名称。</summary>
        internal const string ProductName = "GOH FrameTune";

        /// <summary>发布者。</summary>
        internal const string Publisher = "otto karius";

        /// <summary>中文安装标题。</summary>
        internal const string InstallTitleZh =
            "GOH FrameTune v2.2.3 安装向导 — 地狱之门性能优化";

        /// <summary>英文安装标题。</summary>
        internal const string InstallTitleEn =
            "GOH FrameTune v2.2.3 Setup — Call to Arms - Gates of Hell: Ostfront";

        /// <summary>中文卸载标题。</summary>
        internal const string UninstallTitleZh =
            "GOH FrameTune v2.2.3 卸载向导 — 地狱之门性能优化";

        /// <summary>英文卸载标题。</summary>
        internal const string UninstallTitleEn =
            "GOH FrameTune v2.2.3 Uninstall — Call to Arms - Gates of Hell: Ostfront";

        /// <summary>主程序文件名。</summary>
        internal const string ExeFileName = "GOHFrameTune.exe";

        /// <summary>主程序校验文件名。</summary>
        internal const string ShaFileName = "GOHFrameTune.exe.sha256";

        /// <summary>说明文档文件名。</summary>
        internal const string ReadmeFileName = "README.md";

        /// <summary>使用说明文件名。</summary>
        internal const string UsageFileName = "使用说明.txt";

        /// <summary>卸载程序文件名。</summary>
        internal const string UninstallFileName = "Uninstall.exe";

        /// <summary>桌面快捷方式文件名。</summary>
        internal const string DesktopLinkName = "GOH FrameTune.lnk";

        /// <summary>开始菜单文件夹名。</summary>
        internal const string StartMenuFolderName = "GOH Frame Tune";

        /// <summary>卸载快捷方式文件名。</summary>
        internal const string UninstallLinkName = "卸载 GOH FrameTune.lnk";

        /// <summary>安装内容清单（不含卸载程序）。</summary>
        internal static readonly string[] PayloadFileNames = new string[]
        {
            ExeFileName,
            ShaFileName,
            ReadmeFileName,
            UsageFileName
        };

        /// <summary>安装器写入的全部程序文件（含卸载程序）。</summary>
        internal static readonly string[] InstalledFileNames = new string[]
        {
            ExeFileName,
            ShaFileName,
            ReadmeFileName,
            UsageFileName,
            UninstallFileName
        };

        /// <summary>主程序内嵌资源名。</summary>
        internal const string ExeResourceName = "GohFrameTune.Setup.GOHFrameTune.exe";

        /// <summary>校验文件内嵌资源名。</summary>
        internal const string ShaResourceName = "GohFrameTune.Setup.GOHFrameTune.exe.sha256";

        /// <summary>README 内嵌资源名。</summary>
        internal const string ReadmeResourceName = "GohFrameTune.Setup.README.md";

        /// <summary>使用说明内嵌资源名。</summary>
        internal const string UsageResourceName = "GohFrameTune.Setup.Usage.txt";

        /// <summary>HKCU 卸载信息子键路径。</summary>
        internal const string UninstallRegistryPath =
            @"Software\Microsoft\Windows\CurrentVersion\Uninstall\GOHFrameTune";

        /// <summary>中文卸载显示名称。</summary>
        internal const string DisplayNameZh = "GOH FrameTune — 地狱之门性能优化";

        /// <summary>快捷方式描述。</summary>
        internal const string ShortcutDescription = "GOH FrameTune — 地狱之门性能优化";

        /// <summary>返回默认安装目录；位于当前用户配置目录，免 UAC。</summary>
        /// <returns>绝对安装目录。</returns>
        internal static string GetDefaultInstallDir()
        {
            string local = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(Path.Combine(local, "Programs"), ProductName);
        }
    }

    /// <summary>带清晰用户提示的安装/卸载失败。</summary>
    internal sealed class SetupException : Exception
    {
        /// <summary>使用消息创建失败。</summary>
        /// <param name="message">可展示的错误消息。</param>
        public SetupException(string message)
            : base(message)
        {
        }

        /// <summary>使用消息与内部异常创建失败。</summary>
        /// <param name="message">可展示的错误消息。</param>
        /// <param name="inner">底层异常。</param>
        public SetupException(string message, Exception inner)
            : base(message, inner)
        {
        }
    }

    /// <summary>安装或卸载的执行参数；静默模式与图形界面共用。</summary>
    internal sealed class SetupOptions
    {
        /// <summary>界面与错误消息是否使用英文。</summary>
        public bool English { get; set; }

        /// <summary>目标安装目录。</summary>
        public string InstallDir { get; set; }

        /// <summary>创建或移除桌面快捷方式。</summary>
        public bool DesktopShortcut { get; set; }

        /// <summary>创建或移除开始菜单快捷方式。</summary>
        public bool StartMenuShortcut { get; set; }

        /// <summary>写入或移除 HKCU 卸载信息。</summary>
        public bool RegistryEntry { get; set; }

        /// <summary>安装完成后是否启动主程序。</summary>
        public bool LaunchApp { get; set; }

        /// <summary>是否无界面静默运行。</summary>
        public bool Silent { get; set; }

        /// <summary>创建默认全部开启的安装参数。</summary>
        /// <returns>默认参数。</returns>
        public static SetupOptions CreateDefault()
        {
            SetupOptions options = new SetupOptions();
            options.DesktopShortcut = true;
            options.StartMenuShortcut = true;
            options.RegistryEntry = true;
            options.LaunchApp = true;
            options.InstallDir = string.Empty;
            return options;
        }
    }

    /// <summary>解析后的安装器命令行。</summary>
    internal sealed class SetupCommand
    {
        /// <summary>无界面静默模式。</summary>
        public bool Silent { get; set; }

        /// <summary>卸载模式。</summary>
        public bool Uninstall { get; set; }

        /// <summary>跳过或移除快捷方式。</summary>
        public bool NoShortcuts { get; set; }

        /// <summary>跳过或移除注册表卸载信息。</summary>
        public bool NoRegistry { get; set; }

        /// <summary>安装后不启动主程序。</summary>
        public bool NoLaunch { get; set; }

        /// <summary>版本查询。</summary>
        public bool Version { get; set; }

        /// <summary>帮助查询。</summary>
        public bool Help { get; set; }

        /// <summary>显式指定目录；允许为空。</summary>
        public string InstallDir { get; set; }

        /// <summary>创建空命令行对象。</summary>
        public SetupCommand()
        {
            InstallDir = string.Empty;
        }

        /// <summary>解析 /silent、/uninstall、/dir= 等受支持开关。</summary>
        /// <param name="args">原始参数数组。</param>
        /// <returns>解析结果。</returns>
        public static SetupCommand Parse(string[] args)
        {
            SetupCommand command = new SetupCommand();
            if (args == null)
            {
                return command;
            }
            for (int index = 0; index < args.Length; index++)
            {
                string raw = args[index];
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }
                string arg = raw.Trim();
                if (EqualsSwitch(arg, "/silent"))
                {
                    command.Silent = true;
                }
                else if (EqualsSwitch(arg, "/uninstall"))
                {
                    command.Uninstall = true;
                }
                else if (EqualsSwitch(arg, "/no-shortcuts"))
                {
                    command.NoShortcuts = true;
                }
                else if (EqualsSwitch(arg, "/no-registry"))
                {
                    command.NoRegistry = true;
                }
                else if (EqualsSwitch(arg, "/no-launch"))
                {
                    command.NoLaunch = true;
                }
                else if (EqualsSwitch(arg, "/version"))
                {
                    command.Version = true;
                }
                else if (EqualsSwitch(arg, "/help")
                    || EqualsSwitch(arg, "/?")
                    || EqualsSwitch(arg, "-h"))
                {
                    command.Help = true;
                }
                else if (EqualsSwitch(arg, "/dir"))
                {
                    if (index + 1 >= args.Length)
                    {
                        throw new SetupException(
                            "参数 /dir 缺少目录值。 /dir requires a directory value.");
                    }
                    index++;
                    command.InstallDir = args[index] == null
                        ? string.Empty : args[index].Trim();
                }
                else if (StartsWithSwitch(arg, "/dir="))
                {
                    command.InstallDir = arg.Substring(5).Trim();
                }
                else
                {
                    throw new SetupException(
                        "无法识别的参数：" + arg
                        + "。支持的参数见 /help。 / Unknown argument: " + arg);
                }
            }
            return command;
        }

        /// <summary>把命令行转换为执行参数。</summary>
        /// <returns>执行参数。</returns>
        public SetupOptions ToOptions()
        {
            SetupOptions options = SetupOptions.CreateDefault();
            options.InstallDir = InstallDir == null ? string.Empty : InstallDir;
            options.DesktopShortcut = !NoShortcuts;
            options.StartMenuShortcut = !NoShortcuts;
            options.RegistryEntry = !NoRegistry;
            options.LaunchApp = !NoLaunch;
            options.Silent = Silent;
            return options;
        }

        /// <summary>判断完整开关是否相等（不区分大小写）。</summary>
        private static bool EqualsSwitch(string value, string expected)
        {
            return string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>判断参数是否以指定开关前缀开头（不区分大小写）。</summary>
        private static bool StartsWithSwitch(string value, string prefix)
        {
            return value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// 安装路径安全校验：拒绝盘符根、系统目录、重解析点、非法字符和设备路径。
    /// 校验只读取文件系统属性，不创建任何目录。
    /// </summary>
    internal static class SetupPathGuard
    {
        /// <summary>规范化并校验目标目录。</summary>
        /// <param name="raw">用户输入或命令行目录。</param>
        /// <param name="english">是否输出英文错误。</param>
        /// <returns>规范的绝对目录（无尾部分隔符）。</returns>
        public static string Normalize(string raw, bool english)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                throw Fail(english,
                    "安装路径不能为空。",
                    "The install path cannot be empty.");
            }
            string expanded = Environment.ExpandEnvironmentVariables(raw.Trim());
            if (expanded.Length >= 2
                && expanded[0] == '"'
                && expanded[expanded.Length - 1] == '"')
            {
                expanded = expanded.Substring(1, expanded.Length - 2).Trim();
            }
            if (expanded.Length == 0)
            {
                throw Fail(english,
                    "安装路径不能为空。",
                    "The install path cannot be empty.");
            }
            if (expanded.StartsWith(@"\\?\", StringComparison.Ordinal)
                || expanded.StartsWith(@"\\.\", StringComparison.Ordinal))
            {
                throw Fail(english,
                    "不支持设备路径（\\\\?\\ 或 \\\\.\\）。",
                    "Device paths (\\\\?\\ or \\\\.\\) are not supported.");
            }
            if (!Path.IsPathRooted(expanded))
            {
                throw Fail(english,
                    "安装路径必须是绝对路径。",
                    "The install path must be absolute.");
            }
            if (expanded.Length >= 2
                && expanded[1] == ':'
                && expanded.Length > 2
                && expanded[2] != '\\'
                && expanded[2] != '/')
            {
                throw Fail(english,
                    "安装路径必须包含完整的盘符与目录。",
                    "The install path must include a drive and directory.");
            }

            string full;
            try
            {
                full = Path.GetFullPath(expanded);
            }
            catch (Exception ex)
            {
                throw new SetupException(
                    english
                        ? "Unable to resolve the installation path: " + ex.Message
                        : "安装路径无法解析：" + ex.Message, ex);
            }
            string root = Path.GetPathRoot(full);
            if (string.IsNullOrEmpty(root))
            {
                throw Fail(english,
                    "安装路径无法解析出有效根目录。",
                    "The install path has no valid root directory.");
            }
            string trimmedRoot = root.TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string trimmedFull = full.TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (string.Equals(trimmedFull, trimmedRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw Fail(english,
                    "安装路径不能是盘符根目录或共享根目录。",
                    "The install path cannot be a drive or share root.");
            }
            if (full.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                throw Fail(english,
                    "安装路径包含非法字符。",
                    "The install path contains invalid characters.");
            }
            string relative = full.Substring(root.Length);
            string[] segments = relative.Split(
                new char[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length == 0)
            {
                throw Fail(english,
                    "安装路径不能是盘符根目录或共享根目录。",
                    "The install path cannot be a drive or share root.");
            }
            char[] invalidNameChars = Path.GetInvalidFileNameChars();
            for (int index = 0; index < segments.Length; index++)
            {
                string segment = segments[index];
                if (segment == "." || segment == "..")
                {
                    throw Fail(english,
                        "安装路径不能包含相对目录段（. 或 ..）。",
                        "The install path cannot contain relative segments (.) or (..).");
                }
                if (segment.IndexOfAny(invalidNameChars) >= 0)
                {
                    throw Fail(english,
                        "安装路径的目录名包含非法字符。",
                        "A directory name in the install path contains invalid characters.");
                }
                if (segment.EndsWith(" ", StringComparison.Ordinal)
                    || segment.EndsWith(".", StringComparison.Ordinal))
                {
                    throw Fail(english,
                        "目录名不能以空格或句点结尾。",
                        "A directory name cannot end with a space or period.");
                }
            }
            if (IsSystemPath(full))
            {
                throw Fail(english,
                    "出于安全考虑，安装路径不能位于 Windows、Program Files 或 ProgramData 系统目录。",
                    "For safety, the install path cannot be inside Windows, Program Files, or ProgramData.");
            }
            if (HasReparsePoint(full))
            {
                throw Fail(english,
                    "安装路径或其上级目录包含重解析点（符号链接/联接），已拒绝写入。",
                    "The install path or one of its parents is a reparse point (symlink/junction); writing is refused.");
            }
            if (File.Exists(full))
            {
                throw Fail(english,
                    "目标路径已存在且不是文件夹。",
                    "The target path already exists and is not a folder.");
            }
            return trimmedFull;
        }

        /// <summary>判断路径是否等于或位于受保护的系统目录内。</summary>
        private static bool IsSystemPath(string full)
        {
            List<string> protectedRoots = new List<string>();
            AddProtectedRoot(protectedRoots, Environment.GetFolderPath(
                Environment.SpecialFolder.Windows));
            AddProtectedRoot(protectedRoots, Environment.SystemDirectory);
            AddProtectedRoot(protectedRoots, Environment.GetFolderPath(
                Environment.SpecialFolder.ProgramFiles));
            AddProtectedRoot(protectedRoots, Environment.GetFolderPath(
                Environment.SpecialFolder.ProgramFilesX86));
            AddProtectedRoot(protectedRoots, Environment.GetFolderPath(
                Environment.SpecialFolder.CommonApplicationData));
            for (int index = 0; index < protectedRoots.Count; index++)
            {
                if (IsSameOrUnder(full, protectedRoots[index]))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>把非空系统目录加入受保护列表。</summary>
        private static void AddProtectedRoot(List<string> roots, string path)
        {
            if (!string.IsNullOrWhiteSpace(path))
            {
                string normalized = path.TrimEnd(
                    Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (normalized.Length > 0)
                {
                    roots.Add(normalized);
                }
            }
        }

        /// <summary>判断候选路径是否等于或位于根路径之下。</summary>
        private static bool IsSameOrUnder(string candidate, string root)
        {
            string safeCandidate = candidate.TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string safeRoot = root.TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (string.Equals(
                safeCandidate, safeRoot, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return safeCandidate.StartsWith(
                safeRoot + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>逐级检查已存在的目录与目标本身是否为重解析点。</summary>
        private static bool HasReparsePoint(string full)
        {
            string current = full;
            while (!string.IsNullOrEmpty(current))
            {
                try
                {
                    if (Directory.Exists(current) || File.Exists(current))
                    {
                        FileAttributes attributes = File.GetAttributes(current);
                        if ((attributes & FileAttributes.ReparsePoint) != 0)
                        {
                            return true;
                        }
                    }
                }
                catch (Exception)
                {
                    // 无权限读取的上级目录交给后续真实写入给出明确错误。
                    return false;
                }
                string parent = Path.GetDirectoryName(current);
                if (string.IsNullOrEmpty(parent)
                    || string.Equals(parent, current, StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }
                current = parent;
            }
            return false;
        }

        /// <summary>构造双语错误。</summary>
        private static SetupException Fail(bool english, string zh, string en)
        {
            return new SetupException(english ? en : zh);
        }
    }

    /// <summary>
    /// 安装/卸载核心引擎；不依赖第三方组件，静默模式与图形界面走同一实现。
    /// </summary>
    internal static class SetupEngine
    {
        /// <summary>解析卸载目标目录。</summary>
        /// <param name="requested">命令行显式目录；允许为空。</param>
        /// <param name="english">是否输出英文错误。</param>
        /// <returns>规范的卸载目录。</returns>
        public static string ResolveUninstallDir(string requested, bool english)
        {
            string executable = SafeExecutablePath();
            string executableDir = string.Empty;
            if (!string.IsNullOrEmpty(executable))
            {
                executableDir = Path.GetDirectoryName(executable);
            }
            bool selfUninstaller = !string.IsNullOrEmpty(executableDir)
                && string.Equals(
                    Path.GetFileName(executable), SetupInfo.UninstallFileName,
                    StringComparison.OrdinalIgnoreCase)
                && File.Exists(Path.Combine(executableDir, SetupInfo.ExeFileName));
            if (selfUninstaller)
            {
                // 从 Uninstall.exe 自身运行时，目标目录固定为它所在目录。
                return SetupPathGuard.Normalize(executableDir, english);
            }
            if (!string.IsNullOrWhiteSpace(requested))
            {
                return SetupPathGuard.Normalize(requested, english);
            }
            string registered = SetupRegistry.ReadInstallLocation();
            if (!string.IsNullOrWhiteSpace(registered))
            {
                return SetupPathGuard.Normalize(registered, english);
            }
            return SetupPathGuard.Normalize(
                SetupInfo.GetDefaultInstallDir(), english);
        }

        /// <summary>判断当前进程是否正好是目标目录中的卸载程序。</summary>
        /// <param name="installDir">规范化后的安装目录。</param>
        /// <returns>是则返回 true。</returns>
        public static bool IsSelfUninstaller(string installDir)
        {
            if (string.IsNullOrWhiteSpace(installDir))
            {
                return false;
            }
            string executable = SafeExecutablePath();
            string target = Path.Combine(installDir, SetupInfo.UninstallFileName);
            return string.Equals(executable, target, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>执行安装。</summary>
        /// <param name="options">安装参数。</param>
        /// <param name="progress">进度回调；允许为 null。</param>
        public static void Install(
            SetupOptions options, Action<int, string, string> progress)
        {
            if (options == null)
            {
                throw new SetupException("安装参数不能为空。 / Install options are required.");
            }
            bool english = options.English;
            string installDir = SetupPathGuard.Normalize(options.InstallDir, english);
            options.InstallDir = installDir;
            Report(progress, 4,
                "正在检查安装路径…", "Checking install path…");
            try
            {
                Directory.CreateDirectory(installDir);
            }
            catch (Exception ex)
            {
                throw new SetupException(
                    english
                        ? "Unable to create the installation folder: " + ex.Message
                        : "无法创建安装目录：" + ex.Message, ex);
            }
            Report(progress, 10,
                "正在创建安装目录…", "Creating install directory…");

            string exePath = Path.Combine(installDir, SetupInfo.ExeFileName);
            string shaPath = Path.Combine(installDir, SetupInfo.ShaFileName);
            string readmePath = Path.Combine(installDir, SetupInfo.ReadmeFileName);
            string usagePath = Path.Combine(installDir, SetupInfo.UsageFileName);
            string uninstallPath = Path.Combine(
                installDir, SetupInfo.UninstallFileName);

            Report(progress, 18,
                "正在原子写入主程序…", "Writing main executable atomically…");
            WriteResource(SetupInfo.ExeResourceName, exePath, english);

            Report(progress, 34,
                "正在校验主程序 SHA-256…", "Verifying executable SHA-256…");
            string expectedHash = ReadResourceText(SetupInfo.ShaResourceName, english);
            string normalizedExpected = NormalizeShaLine(expectedHash, english);
            string actualHash = ComputeSha256(exePath);
            if (!string.Equals(
                normalizedExpected, actualHash, StringComparison.OrdinalIgnoreCase))
            {
                TryDeleteFile(exePath);
                throw new SetupException(english
                    ? "The extracted GOHFrameTune.exe SHA-256 does not match the embedded checksum manifest. Installation aborted."
                    : "释放出的 GOHFrameTune.exe SHA-256 与内嵌校验清单不一致，安装已中止。");
            }

            Report(progress, 42,
                "正在写入校验清单与文档…", "Writing checksum and documentation…");
            WriteResource(SetupInfo.ShaResourceName, shaPath, english);
            WriteResource(SetupInfo.ReadmeResourceName, readmePath, english);
            WriteResource(SetupInfo.UsageResourceName, usagePath, english);

            Report(progress, 56,
                "正在部署卸载程序…", "Deploying uninstaller…");
            CopySelfAsUninstaller(uninstallPath, english);

            if (options.DesktopShortcut || options.StartMenuShortcut)
            {
                Report(progress, 66,
                    "正在创建快捷方式…", "Creating shortcuts…");
                SetupShortcuts.CreateAll(
                    installDir, exePath, uninstallPath,
                    options.DesktopShortcut, options.StartMenuShortcut, english);
            }

            if (options.RegistryEntry)
            {
                Report(progress, 76,
                    "正在写入卸载信息…", "Writing uninstall registry entry…");
                int estimatedKb = EstimateSizeKb(installDir);
                SetupRegistry.Write(
                    installDir, exePath, uninstallPath, estimatedKb, english);
            }

            if (options.LaunchApp)
            {
                Report(progress, 86,
                    "正在启动 GOH FrameTune…", "Launching GOH FrameTune…");
                LaunchApplication(exePath, installDir, english);
            }
            Report(progress, 100,
                "安装完成", "Installation complete");
        }

        /// <summary>执行卸载；自身卸载时延时清理 Uninstall.exe 与空目录。</summary>
        /// <param name="options">卸载参数。</param>
        /// <param name="progress">进度回调；允许为 null。</param>
        public static void Uninstall(
            SetupOptions options, Action<int, string, string> progress)
        {
            if (options == null)
            {
                throw new SetupException("卸载参数不能为空。 / Uninstall options are required.");
            }
            bool english = options.English;
            string installDir = ResolveUninstallDir(options.InstallDir, english);
            options.InstallDir = installDir;
            Report(progress, 8,
                "正在校验卸载路径…", "Validating uninstall path…");

            bool selfMode = IsSelfUninstaller(installDir);
            List<string> failures = new List<string>();

            Report(progress, 22,
                "正在移除程序文件…", "Removing program files…");
            if (selfMode)
            {
                DeleteNamedFiles(
                    installDir, SetupInfo.PayloadFileNames, failures);
            }
            else
            {
                DeleteNamedFiles(
                    installDir, SetupInfo.InstalledFileNames, failures);
            }

            if (options.DesktopShortcut || options.StartMenuShortcut)
            {
                Report(progress, 46,
                    "正在移除快捷方式…", "Removing shortcuts…");
                SetupShortcuts.DeleteAll(
                    options.DesktopShortcut,
                    options.StartMenuShortcut,
                    failures);
            }

            if (options.RegistryEntry)
            {
                Report(progress, 66,
                    "正在移除注册表卸载信息…", "Removing uninstall registry entry…");
                try
                {
                    SetupRegistry.Delete();
                }
                catch (Exception ex)
                {
                    failures.Add(ex.Message);
                }
            }

            Report(progress, 84,
                "正在清理空目录…", "Cleaning empty directories…");
            if (options.StartMenuShortcut)
            {
                TryDeleteEmptyDirectory(SetupShortcuts.GetStartMenuFolder());
            }
            if (failures.Count > 0)
            {
                throw new SetupException(JoinFailures(failures, english));
            }
            if (selfMode)
            {
                ScheduleSelfCleanup(installDir);
            }
            else
            {
                TryDeleteEmptyDirectory(installDir);
            }
            Report(progress, 100,
                "卸载完成", "Uninstall complete");
        }

        /// <summary>读取内嵌文本资源并校验存在性。</summary>
        private static string ReadResourceText(string resourceName, bool english)
        {
            using (Stream stream = OpenResource(resourceName, english))
            using (StreamReader reader = new StreamReader(
                stream, new UTF8Encoding(false), true))
            {
                return reader.ReadToEnd();
            }
        }

        /// <summary>把内嵌资源原子写到目标文件。</summary>
        private static void WriteResource(
            string resourceName, string destination, bool english)
        {
            using (Stream source = OpenResource(resourceName, english))
            {
                AtomicWrite(source, destination);
            }
        }

        /// <summary>打开指定内嵌资源；缺失时给出可诊断错误。</summary>
        private static Stream OpenResource(string resourceName, bool english)
        {
            Stream stream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                throw new SetupException(english
                    ? "The setup package is missing an embedded resource: " + resourceName
                    : "安装包缺少内嵌资源：" + resourceName);
            }
            return stream;
        }

        /// <summary>通过同目录临时文件与 File.Replace/File.Move 原子提交。</summary>
        private static void AtomicWrite(Stream source, string destination)
        {
            string directory = Path.GetDirectoryName(destination);
            if (string.IsNullOrEmpty(directory))
            {
                throw new SetupException(
                    "目标文件缺少有效目录。 / The destination has no valid directory.");
            }
            Directory.CreateDirectory(directory);
            string temporary = Path.Combine(
                directory, ".gohft-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (FileStream output = new FileStream(
                    temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, read);
                    }
                    output.Flush(true);
                }
                if (File.Exists(destination))
                {
                    File.Replace(temporary, destination, null, true);
                }
                else
                {
                    File.Move(temporary, destination);
                }
            }
            catch
            {
                TryDeleteFile(temporary);
                throw;
            }
        }

        /// <summary>把当前安装器自身原子复制为目标目录的 Uninstall.exe。</summary>
        private static void CopySelfAsUninstaller(string uninstallPath, bool english)
        {
            string current = SafeExecutablePath();
            if (string.IsNullOrEmpty(current))
            {
                throw new SetupException(english
                    ? "Unable to locate the current setup executable."
                    : "无法定位当前安装器文件。");
            }
            if (string.Equals(
                current, uninstallPath, StringComparison.OrdinalIgnoreCase))
            {
                // 当前进程已经是目标卸载程序，同名覆盖时跳过，避免锁定自身。
                return;
            }
            try
            {
                using (FileStream source = new FileStream(
                    current, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    AtomicWrite(source, uninstallPath);
                }
            }
            catch (Exception ex)
            {
                throw new SetupException(english
                    ? "Unable to write Uninstall.exe: " + ex.Message
                    : "无法写入 Uninstall.exe：" + ex.Message, ex);
            }
        }

        /// <summary>计算文件的小写十六进制 SHA-256。</summary>
        private static string ComputeSha256(string path)
        {
            using (FileStream stream = new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(stream);
                StringBuilder builder = new StringBuilder(hash.Length * 2);
                for (int index = 0; index < hash.Length; index++)
                {
                    builder.Append(hash[index].ToString("x2", CultureInfo.InvariantCulture));
                }
                return builder.ToString();
            }
        }

        /// <summary>从 sidecar 第一行提取并验证 64 位十六进制哈希。</summary>
        private static string NormalizeShaLine(string text, bool english)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new SetupException(english
                    ? "The embedded SHA-256 manifest is empty."
                    : "内嵌 SHA-256 清单为空。");
            }
            string trimmed = text.Trim();
            if (trimmed.Length < 64)
            {
                throw new SetupException(english
                    ? "The embedded SHA-256 manifest is malformed."
                    : "内嵌 SHA-256 清单格式无效。");
            }
            string hash = trimmed.Substring(0, 64).ToLowerInvariant();
            for (int index = 0; index < hash.Length; index++)
            {
                char c = hash[index];
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f');
                if (!hex)
                {
                    throw new SetupException(english
                        ? "The embedded SHA-256 manifest is malformed."
                        : "内嵌 SHA-256 清单格式无效。");
                }
            }
            return hash;
        }

        /// <summary>统计五个程序文件的估算体积（KB，向上取整）。</summary>
        private static int EstimateSizeKb(string installDir)
        {
            long total = 0;
            for (int index = 0; index < SetupInfo.InstalledFileNames.Length; index++)
            {
                string path = Path.Combine(
                    installDir, SetupInfo.InstalledFileNames[index]);
                try
                {
                    FileInfo info = new FileInfo(path);
                    if (info.Exists)
                    {
                        total += info.Length;
                    }
                }
                catch (Exception)
                {
                    // 单个文件无法读取体积时不影响安装；仍按已读部分估算。
                }
            }
            long kilobytes = (total + 1023L) / 1024L;
            if (kilobytes < 1L)
            {
                kilobytes = 1L;
            }
            if (kilobytes > int.MaxValue)
            {
                return int.MaxValue;
            }
            return (int)kilobytes;
        }

        /// <summary>启动主程序；失败时给出清晰提示。</summary>
        private static void LaunchApplication(
            string exePath, string installDir, bool english)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = exePath;
                info.WorkingDirectory = installDir;
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch (Exception ex)
            {
                throw new SetupException(english
                    ? "Installation completed, but the app could not be launched: " + ex.Message
                    : "安装已完成，但自动启动失败：" + ex.Message, ex);
            }
        }

        /// <summary>按文件名删除程序文件，只处理精确清单。</summary>
        private static void DeleteNamedFiles(
            string installDir, string[] names, List<string> failures)
        {
            if (names == null)
            {
                return;
            }
            for (int index = 0; index < names.Length; index++)
            {
                string path = Path.Combine(installDir, names[index]);
                try
                {
                    if (File.Exists(path))
                    {
                        File.SetAttributes(path, FileAttributes.Normal);
                        File.Delete(path);
                    }
                }
                catch (Exception ex)
                {
                    failures.Add(names[index] + "：" + ex.Message);
                }
            }
        }

        /// <summary>仅当目录存在且为空时删除它，绝不递归。</summary>
        private static void TryDeleteEmptyDirectory(string path)
        {
            try
            {
                if (Directory.Exists(path)
                    && Directory.GetFileSystemEntries(path).Length == 0)
                {
                    Directory.Delete(path, false);
                }
            }
            catch (IOException)
            {
                // 目录仍被占用或非空时保留，符合安全红线。
            }
            catch (UnauthorizedAccessException)
            {
                // 无权限时保留，避免任何危险的递归删除。
            }
        }

        /// <summary>安排静默 cmd 在当前进程退出后删除自身与空目录。</summary>
        private static void ScheduleSelfCleanup(string installDir)
        {
            string command = Environment.GetEnvironmentVariable("COMSPEC");
            if (string.IsNullOrWhiteSpace(command))
            {
                command = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            }
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = command;
            info.Arguments =
                "/c ping 127.0.0.1 -n 6 >nul & del /f /q \"%GOHFT_SELF%\""
                + " & rmdir \"%GOHFT_DIR%\" 2>nul";
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.WindowStyle = ProcessWindowStyle.Hidden;
            info.EnvironmentVariables["GOHFT_SELF"] = Path.Combine(
                installDir, SetupInfo.UninstallFileName);
            info.EnvironmentVariables["GOHFT_DIR"] = installDir;
            try
            {
                Process.Start(info);
            }
            catch (Exception ex)
            {
                throw new SetupException(
                    "无法安排 Uninstall.exe 的延时清理：" + ex.Message, ex);
            }
        }

        /// <summary>安全读取当前可执行文件路径。</summary>
        private static string SafeExecutablePath()
        {
            try
            {
                string path = Application.ExecutablePath;
                return string.IsNullOrEmpty(path)
                    ? string.Empty : Path.GetFullPath(path);
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>删除单个文件；失败时静默，供错误回滚使用。</summary>
        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                    File.Delete(path);
                }
            }
            catch (Exception)
            {
                // 回滚尽力而为，不掩盖原始错误。
            }
        }

        /// <summary>把多条失败合并为可展示消息。</summary>
        private static string JoinFailures(List<string> failures, bool english)
        {
            if (failures == null || failures.Count == 0)
            {
                return english ? "Operation failed." : "操作失败。";
            }
            StringBuilder builder = new StringBuilder();
            builder.Append(english
                ? "Some items could not be removed: "
                : "以下项目未能移除：");
            for (int index = 0; index < failures.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append(" | ");
                }
                builder.Append(failures[index]);
            }
            return builder.ToString();
        }

        /// <summary>安全上报进度；回调为空时忽略。</summary>
        private static void Report(
            Action<int, string, string> progress,
            int percent, string zh, string en)
        {
            if (progress != null)
            {
                progress(percent, zh, en);
            }
        }
    }

    /// <summary>通过延迟绑定 WScript.Shell 创建标准 Windows .lnk 文件。</summary>
    internal static class SetupShortcuts
    {
        /// <summary>返回当前用户的桌面目录。</summary>
        public static string GetDesktopFolder()
        {
            return Environment.GetFolderPath(
                Environment.SpecialFolder.DesktopDirectory);
        }

        /// <summary>返回开始菜单中的 GOH FrameTune 专属子目录。</summary>
        public static string GetStartMenuFolder()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                SetupInfo.StartMenuFolderName);
        }

        /// <summary>创建桌面与/或开始菜单快捷方式。</summary>
        public static void CreateAll(
            string installDir, string exePath, string uninstallPath,
            bool desktop, bool startMenu, bool english)
        {
            if (desktop)
            {
                string folder = GetDesktopFolder();
                Directory.CreateDirectory(folder);
                WriteShortcut(
                    Path.Combine(folder, SetupInfo.DesktopLinkName),
                    exePath, string.Empty, installDir,
                    exePath + ",0", SetupInfo.ShortcutDescription, english);
            }
            if (startMenu)
            {
                string folder = GetStartMenuFolder();
                Directory.CreateDirectory(folder);
                WriteShortcut(
                    Path.Combine(folder, SetupInfo.DesktopLinkName),
                    exePath, string.Empty, installDir,
                    exePath + ",0", SetupInfo.ShortcutDescription, english);
                WriteShortcut(
                    Path.Combine(folder, SetupInfo.UninstallLinkName),
                    uninstallPath, "/uninstall", installDir,
                    uninstallPath + ",0",
                    "卸载 GOH FrameTune — 地狱之门性能优化", english);
            }
        }

        /// <summary>删除本安装器创建的精确快捷方式；其他文件绝不触碰。</summary>
        public static void DeleteAll(
            bool desktop, bool startMenu, List<string> failures)
        {
            if (desktop)
            {
                TryDeleteFile(
                    Path.Combine(GetDesktopFolder(), SetupInfo.DesktopLinkName),
                    failures);
            }
            if (startMenu)
            {
                string folder = GetStartMenuFolder();
                TryDeleteFile(
                    Path.Combine(folder, SetupInfo.DesktopLinkName), failures);
                TryDeleteFile(
                    Path.Combine(folder, SetupInfo.UninstallLinkName), failures);
            }
        }

        /// <summary>使用 WScript.Shell 延迟绑定写出一个快捷方式。</summary>
        private static void WriteShortcut(
            string linkPath, string targetPath, string arguments,
            string workingDirectory, string iconLocation, string description,
            bool english)
        {
            object shell = null;
            object shortcut = null;
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null)
                {
                    throw new SetupException(english
                        ? "WScript.Shell is not registered, so shortcuts cannot be created."
                        : "系统未注册 WScript.Shell，无法创建快捷方式。");
                }
                shell = Activator.CreateInstance(shellType);
                shortcut = shellType.InvokeMember(
                    "CreateShortcut", BindingFlags.InvokeMethod, null, shell,
                    new object[] { linkPath });
                Type shortcutType = shortcut.GetType();
                shortcutType.InvokeMember(
                    "TargetPath", BindingFlags.SetProperty, null, shortcut,
                    new object[] { targetPath });
                shortcutType.InvokeMember(
                    "Arguments", BindingFlags.SetProperty, null, shortcut,
                    new object[] { arguments });
                shortcutType.InvokeMember(
                    "WorkingDirectory", BindingFlags.SetProperty, null, shortcut,
                    new object[] { workingDirectory });
                shortcutType.InvokeMember(
                    "IconLocation", BindingFlags.SetProperty, null, shortcut,
                    new object[] { iconLocation });
                shortcutType.InvokeMember(
                    "Description", BindingFlags.SetProperty, null, shortcut,
                    new object[] { description });
                shortcutType.InvokeMember(
                    "Save", BindingFlags.InvokeMethod, null, shortcut,
                    new object[0]);
            }
            catch (SetupException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Exception inner = ex is TargetInvocationException
                    ? ((TargetInvocationException)ex).InnerException : ex;
                string detail = inner == null ? ex.Message : inner.Message;
                throw new SetupException(english
                    ? "Failed to create the shortcut: " + detail
                    : "创建快捷方式失败：" + detail, ex);
            }
            finally
            {
                if (shortcut != null && Marshal.IsComObject(shortcut))
                {
                    Marshal.FinalReleaseComObject(shortcut);
                }
                if (shell != null && Marshal.IsComObject(shell))
                {
                    Marshal.FinalReleaseComObject(shell);
                }
            }
        }

        /// <summary>删除单个快捷方式并记录失败，不存在时视为成功。</summary>
        private static void TryDeleteFile(string path, List<string> failures)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                    File.Delete(path);
                }
            }
            catch (Exception ex)
            {
                failures.Add(Path.GetFileName(path) + "：" + ex.Message);
            }
        }
    }

    /// <summary>写入与移除 HKCU 卸载信息；只操作精确子键。</summary>
    internal static class SetupRegistry
    {
        /// <summary>读取已登记的安装目录；不存在时返回空串。</summary>
        public static string ReadInstallLocation()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    SetupInfo.UninstallRegistryPath, false))
                {
                    if (key == null)
                    {
                        return string.Empty;
                    }
                    object value = key.GetValue("InstallLocation");
                    string text = value == null ? string.Empty : value.ToString();
                    return text == null ? string.Empty : text.Trim();
                }
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>写入标准“应用和功能”卸载项。</summary>
        public static void Write(
            string installDir, string exePath, string uninstallPath,
            int estimatedKb, bool english)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(
                    SetupInfo.UninstallRegistryPath))
                {
                    if (key == null)
                    {
                        throw new SetupException(english
                            ? "Unable to create the HKCU uninstall registry key."
                            : "无法创建 HKCU 卸载信息键。");
                    }
                    key.SetValue(
                        "DisplayName", SetupInfo.DisplayNameZh,
                        RegistryValueKind.String);
                    key.SetValue(
                        "DisplayVersion", SetupInfo.Version,
                        RegistryValueKind.String);
                    key.SetValue(
                        "Publisher", SetupInfo.Publisher,
                        RegistryValueKind.String);
                    key.SetValue(
                        "DisplayIcon", exePath + ",0",
                        RegistryValueKind.String);
                    key.SetValue(
                        "InstallLocation", installDir,
                        RegistryValueKind.String);
                    key.SetValue(
                        "UninstallString", "\"" + uninstallPath + "\" /uninstall",
                        RegistryValueKind.String);
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    key.SetValue(
                        "EstimatedSize", estimatedKb, RegistryValueKind.DWord);
                }
            }
            catch (SetupException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new SetupException(english
                    ? "Failed to write uninstall information: " + ex.Message
                    : "写入卸载信息失败：" + ex.Message, ex);
            }
        }

        /// <summary>删除精确卸载信息子键；不存在时视为成功。</summary>
        public static void Delete()
        {
            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(
                    SetupInfo.UninstallRegistryPath, false);
            }
            catch (Exception ex)
            {
                throw new SetupException(
                    "移除卸载信息失败：" + ex.Message, ex);
            }
        }
    }

    /// <summary>与主程序方案 5 完全一致的深海蓝设计令牌与绘图工具。</summary>
    internal static class SetupTheme
    {
        private static readonly Color CanvasColor = FromHtml("#161D29");
        private static readonly Color CardColor = FromHtml("#1F2A3A");
        private static readonly Color CardElevatedColor = FromHtml("#243246");
        private static readonly Color BorderColor = FromHtml("#2E3D54");
        private static readonly Color DangerSoftColor = FromHtml("#361C22");
        private static readonly Color PrimaryColor = FromHtml("#38BDF8");
        private static readonly Color PrimaryHoverColor = FromHtml("#0EA5E9");
        private static readonly Color PrimaryPressedColor = FromHtml("#0284C7");
        private static readonly Color PrimarySoftColor = FromHtml("#1A3348");
        private static readonly Color OnPrimaryColor = FromHtml("#09131F");
        private static readonly Color SuccessColor = FromHtml("#10B981");
        private static readonly Color DangerColor = FromHtml("#F87171");
        private static readonly Color CopperColor = FromHtml("#F59E0B");
        private static readonly Color TextColor = FromHtml("#E2E8F0");
        private static readonly Color TextMutedColor = FromHtml("#94A3B8");
        private static readonly Color TextDisabledColor = FromHtml("#64748B");
        private static readonly Color InputBackColor = FromHtml("#151E2C");
        private static readonly Color SecondaryHoverColor = FromHtml("#273549");
        private static readonly Color HeaderTopColor = FromHtml("#0E1624");
        private static readonly Color HeaderBottomColor = FromHtml("#162538");

        private static readonly string UiFamilyName = ResolveFamily(
            "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI");
        private static readonly Dictionary<string, Font> Fonts =
            new Dictionary<string, Font>(StringComparer.Ordinal);

        /// <summary>主画布。</summary>
        public static Color Canvas { get { return CanvasColor; } }

        /// <summary>标准卡片背景。</summary>
        public static Color Card { get { return CardColor; } }

        /// <summary>卡片抬升背景。</summary>
        public static Color CardElevated { get { return CardElevatedColor; } }

        /// <summary>精细边框。</summary>
        public static Color Border { get { return BorderColor; } }

        /// <summary>危险柔底。</summary>
        public static Color DangerSoft { get { return DangerSoftColor; } }

        /// <summary>主动作冰青。</summary>
        public static Color Primary { get { return PrimaryColor; } }

        /// <summary>主动作悬停。</summary>
        public static Color PrimaryHover { get { return PrimaryHoverColor; } }

        /// <summary>主动作按下。</summary>
        public static Color PrimaryPressed { get { return PrimaryPressedColor; } }

        /// <summary>柔主色底。</summary>
        public static Color PrimarySoft { get { return PrimarySoftColor; } }

        /// <summary>主色前景。</summary>
        public static Color OnPrimary { get { return OnPrimaryColor; } }

        /// <summary>成功色。</summary>
        public static Color Success { get { return SuccessColor; } }

        /// <summary>危险色。</summary>
        public static Color Danger { get { return DangerColor; } }

        /// <summary>暖铜提示。</summary>
        public static Color Copper { get { return CopperColor; } }

        /// <summary>主文本。</summary>
        public static Color Text { get { return TextColor; } }

        /// <summary>次文本。</summary>
        public static Color TextMuted { get { return TextMutedColor; } }

        /// <summary>禁用文本。</summary>
        public static Color TextDisabled { get { return TextDisabledColor; } }

        /// <summary>输入框背景。</summary>
        public static Color InputBack { get { return InputBackColor; } }

        /// <summary>次级按钮悬停。</summary>
        public static Color SecondaryHover { get { return SecondaryHoverColor; } }

        /// <summary>顶栏渐变起点。</summary>
        public static Color HeaderTop { get { return HeaderTopColor; } }

        /// <summary>顶栏渐变终点。</summary>
        public static Color HeaderBottom { get { return HeaderBottomColor; } }

        /// <summary>正文。</summary>
        public static Font Body { get { return UiFont(9.5f, FontStyle.Regular); } }

        /// <summary>正文粗体。</summary>
        public static Font BodyStrong { get { return UiFont(9.5f, FontStyle.Bold); } }

        /// <summary>说明文字。</summary>
        public static Font Caption { get { return UiFont(8.5f, FontStyle.Regular); } }

        /// <summary>说明文字粗体。</summary>
        public static Font CaptionStrong { get { return UiFont(8.5f, FontStyle.Bold); } }

        /// <summary>卡片标题。</summary>
        public static Font CardTitle { get { return UiFont(12.5f, FontStyle.Bold); } }

        /// <summary>品牌大标题。</summary>
        public static Font BrandTitle { get { return UiFont(22.0f, FontStyle.Bold); } }

        /// <summary>品牌副标题。</summary>
        public static Font BrandSubtitle { get { return UiFont(11.0f, FontStyle.Regular); } }

        /// <summary>按钮文本。</summary>
        public static Font ButtonFont { get { return UiFont(9.5f, FontStyle.Bold); } }

        /// <summary>把网页式色值转换为颜色。</summary>
        public static Color FromHtml(string html)
        {
            return ColorTranslator.FromHtml(html);
        }

        /// <summary>按比例混合颜色。</summary>
        public static Color Mix(Color from, Color to, double amount)
        {
            double weight = amount < 0.0 ? 0.0 : (amount > 1.0 ? 1.0 : amount);
            return Color.FromArgb(
                (int)Math.Round(from.R + (to.R - from.R) * weight),
                (int)Math.Round(from.G + (to.G - from.G) * weight),
                (int)Math.Round(from.B + (to.B - from.B) * weight));
        }

        /// <summary>读取控件当前 DPI 缩放；异常时回退 1.0。</summary>
        public static float GetDpiScale(Control control)
        {
            if (control == null)
            {
                return 1.0f;
            }
            float scale = 0.0f;
            if (control.IsHandleCreated)
            {
                try
                {
                    uint windowDpi = GetDpiForWindow(control.Handle);
                    if (windowDpi > 0)
                    {
                        scale = windowDpi / 96.0f;
                    }
                }
                catch (Exception)
                {
                    // 低版本 Windows 没有 GetDpiForWindow，继续回退。
                }
            }
            if (scale < 1.0f || float.IsNaN(scale) || float.IsInfinity(scale))
            {
                scale = 0.0f;
                try
                {
                    using (Graphics graphics = control.CreateGraphics())
                    {
                        scale = graphics.DpiX / 96.0f;
                    }
                }
                catch (Exception)
                {
                    // 控件尚无绘图表面时回退 100%。
                }
            }
            if (float.IsNaN(scale) || float.IsInfinity(scale) || scale < 1.0f)
            {
                return 1.0f;
            }
            return scale;
        }

        /// <summary>
        /// 读取指定屏幕的真实有效 DPI；优先 GetDpiForMonitor，失败回退主屏 DC。
        /// </summary>
        /// <param name="screen">目标屏幕；允许为 null。</param>
        /// <returns>不小于 1.0 的 DPI 缩放比例。</returns>
        public static float GetDpiScaleForScreen(Screen screen)
        {
            if (screen != null)
            {
                try
                {
                    Rectangle bounds = screen.Bounds;
                    NativePoint point = new NativePoint();
                    point.X = bounds.X + bounds.Width / 2;
                    point.Y = bounds.Y + bounds.Height / 2;
                    IntPtr monitor = MonitorFromPoint(point, 2);
                    if (monitor != IntPtr.Zero)
                    {
                        uint dpiX;
                        uint dpiY;
                        int result = GetDpiForMonitor(monitor, 0, out dpiX, out dpiY);
                        if (result == 0 && dpiX > 0)
                        {
                            float dpiScale = dpiX / 96.0f;
                            if (!float.IsNaN(dpiScale) && !float.IsInfinity(dpiScale)
                                && dpiScale >= 1.0f)
                            {
                                return dpiScale;
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    // Windows 8.1 以下没有 shcore.GetDpiForMonitor，安全回退。
                }
            }
            try
            {
                IntPtr device = GetDC(IntPtr.Zero);
                if (device != IntPtr.Zero)
                {
                    try
                    {
                        int logPixels = GetDeviceCaps(device, 88);
                        if (logPixels > 0)
                        {
                            float dpiScale = logPixels / 96.0f;
                            if (!float.IsNaN(dpiScale) && !float.IsInfinity(dpiScale)
                                && dpiScale >= 1.0f)
                            {
                                return dpiScale;
                            }
                        }
                    }
                    finally
                    {
                        ReleaseDC(IntPtr.Zero, device);
                    }
                }
            }
            catch (Exception)
            {
                // GDI 不可用时回退 100%。
            }
            return 1.0f;
        }

        /// <summary>Win32 点结构，仅用于 MonitorFromPoint。</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            /// <summary>横坐标。</summary>
            public int X;

            /// <summary>纵坐标。</summary>
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(NativePoint point, uint flags);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr handle);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr handle);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr handle, IntPtr device);

        [DllImport("gdi32.dll")]
        private static extern int GetDeviceCaps(IntPtr device, int index);

        [DllImport("shcore.dll")]
        private static extern int GetDpiForMonitor(
            IntPtr monitor, int dpiType, out uint dpiX, out uint dpiY);

        /// <summary>按当前 DPI 换算设计像素。</summary>
        public static int Scale(int px, float scale)
        {
            float safe = scale;
            if (float.IsNaN(safe) || float.IsInfinity(safe) || safe <= 0.0f)
            {
                safe = 1.0f;
            }
            return (int)Math.Round(
                px * (double)safe, MidpointRounding.AwayFromZero);
        }

        /// <summary>开启统一的高质量抗锯齿。</summary>
        public static void Smooth(Graphics graphics)
        {
            if (graphics == null)
            {
                throw new ArgumentNullException("graphics");
            }
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.CompositingQuality = CompositingQuality.HighQuality;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        }

        /// <summary>创建圆角矩形路径；调用方负责释放。</summary>
        public static GraphicsPath RoundedPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius <= 0 || rect.Width <= 1 || rect.Height <= 1)
            {
                path.AddRectangle(rect);
                path.CloseFigure();
                return path;
            }
            int safe = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2);
            int diameter = safe * 2;
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(
                rect.Right - diameter, rect.Bottom - diameter,
                diameter, diameter, 0, 90);
            path.AddArc(
                rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>创建统一风格的标签。</summary>
        public static Label CreateLabel(string text, Font font, Color color)
        {
            Label label = new Label();
            label.Text = text == null ? string.Empty : text;
            label.Font = font;
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.AutoSize = false;
            label.Margin = new Padding(0);
            label.UseMnemonic = false;
            return label;
        }

        /// <summary>按字体族、字号、字形获取缓存字体。</summary>
        private static Font UiFont(float size, FontStyle style)
        {
            string key = UiFamilyName + "|"
                + size.ToString("0.##", CultureInfo.InvariantCulture) + "|"
                + ((int)style).ToString(CultureInfo.InvariantCulture);
            lock (Fonts)
            {
                Font font;
                if (!Fonts.TryGetValue(key, out font))
                {
                    font = new Font(UiFamilyName, size, style, GraphicsUnit.Point);
                    Fonts.Add(key, font);
                }
                return font;
            }
        }

        /// <summary>解析首个可用中文字体族。</summary>
        private static string ResolveFamily(params string[] candidates)
        {
            try
            {
                using (InstalledFontCollection installed = new InstalledFontCollection())
                {
                    FontFamily[] families = installed.Families;
                    for (int candidateIndex = 0;
                        candidateIndex < candidates.Length; candidateIndex++)
                    {
                        for (int index = 0; index < families.Length; index++)
                        {
                            if (string.Equals(
                                families[index].Name, candidates[candidateIndex],
                                StringComparison.OrdinalIgnoreCase))
                            {
                                return families[index].Name;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // 受限环境无法枚举字体时使用系统消息字体。
            }
            return SystemFonts.MessageBoxFont.FontFamily.Name;
        }
    }

    /// <summary>大号矢量 Logo 方案 B：圆角六边形表盘、三段弧刻度与琥珀指针。</summary>
    internal sealed class BrandLogo : Control
    {
        /// <summary>创建双缓冲品牌标记。</summary>
        public BrandLogo()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            TabStop = false;
        }

        /// <summary>在指定矩形内绘制与主程序一致的 Logo 方案 B。</summary>
        public static void Draw(Graphics g, RectangleF bounds)
        {
            if (g == null || bounds.Width <= 2.0f || bounds.Height <= 2.0f)
            {
                return;
            }
            SetupTheme.Smooth(g);
            float size = Math.Min(bounds.Width, bounds.Height);
            float left = bounds.X + (bounds.Width - size) / 2.0f;
            float top = bounds.Y + (bounds.Height - size) / 2.0f;
            float inset = size * 0.02f;
            RectangleF outerBounds = new RectangleF(
                left + inset, top + inset, size - inset * 2.0f, size - inset * 2.0f);
            PointF[] outerPoints = HexagonPoints(
                outerBounds.X + outerBounds.Width / 2.0f,
                outerBounds.Y + outerBounds.Height / 2.0f,
                outerBounds.Width / 2.0f);
            using (GraphicsPath outerPath = RoundedPolygon(outerPoints, size * 0.13f))
            using (SolidBrush outerFill = new SolidBrush(
                ColorTranslator.FromHtml("#1E293B")))
            using (Pen outerPen = new Pen(
                ColorTranslator.FromHtml("#475569"), Math.Max(1.0f, size * 0.035f)))
            {
                outerPen.LineJoin = LineJoin.Round;
                g.FillPath(outerFill, outerPath);
                g.DrawPath(outerPen, outerPath);
            }
            float innerInset = size * 0.115f;
            RectangleF innerBounds = new RectangleF(
                outerBounds.X + innerInset, outerBounds.Y + innerInset,
                outerBounds.Width - innerInset * 2.0f,
                outerBounds.Height - innerInset * 2.0f);
            PointF[] innerPoints = HexagonPoints(
                innerBounds.X + innerBounds.Width / 2.0f,
                innerBounds.Y + innerBounds.Height / 2.0f,
                innerBounds.Width / 2.0f);
            using (GraphicsPath innerPath = RoundedPolygon(innerPoints, size * 0.09f))
            using (SolidBrush innerFill = new SolidBrush(
                ColorTranslator.FromHtml("#0F172A")))
            using (Pen innerPen = new Pen(
                ColorTranslator.FromHtml("#334155"), Math.Max(1.0f, size * 0.016f)))
            {
                g.FillPath(innerFill, innerPath);
                g.DrawPath(innerPen, innerPath);
            }
            float centerX = outerBounds.X + outerBounds.Width / 2.0f;
            float centerY = outerBounds.Y + outerBounds.Height * 0.54f;
            float radius = size * 0.255f;
            float arcWidth = Math.Max(1.4f, size * 0.052f);
            using (Pen first = new Pen(ColorTranslator.FromHtml("#64748B"), arcWidth))
            using (Pen second = new Pen(ColorTranslator.FromHtml("#38BDF8"), arcWidth))
            using (Pen third = new Pen(ColorTranslator.FromHtml("#10B981"), arcWidth))
            {
                first.StartCap = LineCap.Round;
                first.EndCap = LineCap.Round;
                second.StartCap = LineCap.Round;
                second.EndCap = LineCap.Round;
                third.StartCap = LineCap.Round;
                third.EndCap = LineCap.Round;
                RectangleF arcBounds = new RectangleF(
                    centerX - radius, centerY - radius, radius * 2.0f, radius * 2.0f);
                g.DrawArc(first, arcBounds, 150.0f, 80.0f);
                g.DrawArc(second, arcBounds, 230.0f, 80.0f);
                g.DrawArc(third, arcBounds, 310.0f, 80.0f);
            }
            using (Pen tick = new Pen(
                ColorTranslator.FromHtml("#94A3B8"), Math.Max(0.8f, size * 0.012f)))
            {
                for (int index = 0; index <= 8; index++)
                {
                    double angle = (150.0 + index * 30.0) * Math.PI / 180.0;
                    float inner = radius + arcWidth * 0.72f;
                    float outer = inner + size * 0.028f;
                    g.DrawLine(
                        tick,
                        centerX + (float)Math.Cos(angle) * inner,
                        centerY + (float)Math.Sin(angle) * inner,
                        centerX + (float)Math.Cos(angle) * outer,
                        centerY + (float)Math.Sin(angle) * outer);
                }
            }
            double pointerAngle = 300.0 * Math.PI / 180.0;
            float pointerLength = radius * 0.76f;
            using (Pen pointer = new Pen(
                ColorTranslator.FromHtml("#F59E0B"), Math.Max(1.4f, size * 0.038f)))
            using (SolidBrush tail = new SolidBrush(
                ColorTranslator.FromHtml("#F59E0B")))
            {
                pointer.StartCap = LineCap.Round;
                pointer.EndCap = LineCap.Round;
                g.DrawLine(
                    pointer, centerX, centerY,
                    centerX + (float)Math.Cos(pointerAngle) * pointerLength,
                    centerY + (float)Math.Sin(pointerAngle) * pointerLength);
                double tailAngle = pointerAngle + Math.PI;
                float tailLength = radius * 0.25f;
                g.DrawLine(
                    pointer, centerX, centerY,
                    centerX + (float)Math.Cos(tailAngle) * tailLength,
                    centerY + (float)Math.Sin(tailAngle) * tailLength);
                float hub = size * 0.078f;
                g.FillEllipse(
                    tail, centerX - hub, centerY - hub, hub * 2.0f, hub * 2.0f);
            }
            using (SolidBrush hubFill = new SolidBrush(
                ColorTranslator.FromHtml("#E2E8F0")))
            using (Pen hubRing = new Pen(
                ColorTranslator.FromHtml("#0F172A"), Math.Max(0.8f, size * 0.014f)))
            {
                float hub = size * 0.05f;
                g.FillEllipse(
                    hubFill, centerX - hub, centerY - hub, hub * 2.0f, hub * 2.0f);
                g.DrawEllipse(
                    hubRing, centerX - hub, centerY - hub, hub * 2.0f, hub * 2.0f);
            }
        }

        /// <summary>绘制当前尺寸的品牌 Logo。</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            // 背景由 WinForms 先经透明父级绘制，直接叠加矢量 Logo 即可。
            Draw(e.Graphics, new RectangleF(
                0, 0, Math.Max(1, Width), Math.Max(1, Height)));
        }

        /// <summary>生成尖顶六边形顶点。</summary>
        private static PointF[] HexagonPoints(
            float centerX, float centerY, float radius)
        {
            PointF[] points = new PointF[6];
            for (int index = 0; index < points.Length; index++)
            {
                double angle = (-90.0 + index * 60.0) * Math.PI / 180.0;
                points[index] = new PointF(
                    centerX + (float)Math.Cos(angle) * radius,
                    centerY + (float)Math.Sin(angle) * radius);
            }
            return points;
        }

        /// <summary>把普通多边形转换为圆角多边形路径。</summary>
        private static GraphicsPath RoundedPolygon(PointF[] points, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (points == null || points.Length < 3)
            {
                path.AddRectangle(new RectangleF(0, 0, 1, 1));
                return path;
            }
            int count = points.Length;
            PointF[] starts = new PointF[count];
            PointF[] ends = new PointF[count];
            for (int index = 0; index < count; index++)
            {
                PointF current = points[index];
                PointF previous = points[(index + count - 1) % count];
                PointF next = points[(index + 1) % count];
                starts[index] = MoveTowards(current, previous, radius);
                ends[index] = MoveTowards(current, next, radius);
            }
            path.AddLine(starts[0], ends[0]);
            for (int index = 1; index <= count; index++)
            {
                int safe = index % count;
                path.AddArc(
                    new RectangleF(
                        points[safe].X - radius, points[safe].Y - radius,
                        radius * 2.0f, radius * 2.0f),
                    AngleFrom(points[safe], starts[safe]),
                    ArcSweep(starts[safe], ends[safe], points[safe]));
                path.AddLine(ends[safe], starts[(safe + 1) % count]);
            }
            path.CloseFigure();
            return path;
        }

        /// <summary>沿两点方向把起点向目标移动指定距离。</summary>
        private static PointF MoveTowards(PointF from, PointF to, float distance)
        {
            float dx = to.X - from.X;
            float dy = to.Y - from.Y;
            float length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length <= 0.0001f)
            {
                return from;
            }
            float ratio = Math.Min(0.5f, distance / length);
            return new PointF(from.X + dx * ratio, from.Y + dy * ratio);
        }

        /// <summary>计算圆弧起点角度。</summary>
        private static float AngleFrom(PointF center, PointF point)
        {
            double angle = Math.Atan2(point.Y - center.Y, point.X - center.X)
                * 180.0 / Math.PI;
            return (float)angle;
        }

        /// <summary>计算经过顶点的短圆弧扫过角度。</summary>
        private static float ArcSweep(PointF start, PointF end, PointF center)
        {
            double startAngle = Math.Atan2(start.Y - center.Y, start.X - center.X)
                * 180.0 / Math.PI;
            double endAngle = Math.Atan2(end.Y - center.Y, end.X - center.X)
                * 180.0 / Math.PI;
            double sweep = endAngle - startAngle;
            while (sweep > 180.0)
            {
                sweep -= 360.0;
            }
            while (sweep < -180.0)
            {
                sweep += 360.0;
            }
            return (float)sweep;
        }
    }

    /// <summary>顶栏：深海蓝渐变、光学辉光、细网格与底部高光分隔线。</summary>
    internal sealed class HeaderPanel : Panel
    {
        /// <summary>创建双缓冲顶栏。</summary>
        public HeaderPanel()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            BackColor = SetupTheme.HeaderTop;
        }

        /// <summary>在背景阶段绘制，确保透明标签也能正确显示渐变。</summary>
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rectangle bounds = ClientRectangle;
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }
            using (LinearGradientBrush background = new LinearGradientBrush(
                bounds, SetupTheme.HeaderTop, SetupTheme.HeaderBottom,
                LinearGradientMode.Horizontal))
            {
                graphics.FillRectangle(background, bounds);
            }
            using (SolidBrush glow = new SolidBrush(
                Color.FromArgb(26, SetupTheme.Primary)))
            {
                graphics.FillEllipse(
                    glow, -Width / 5, Height / 2 - Height,
                    Width / 2, Height * 2);
            }
            using (Pen grid = new Pen(Color.FromArgb(12, 148, 163, 184), 1.0f))
            {
                int step = Math.Max(28, Width / 26);
                for (int x = Width / 3; x < Width; x += step)
                {
                    graphics.DrawLine(grid, x, 0, x, Height);
                }
            }
            using (Pen line = new Pen(Color.FromArgb(90, SetupTheme.Primary), 1.0f))
            {
                graphics.DrawLine(line, 0, Height - 1, Width, Height - 1);
            }
        }
    }

    /// <summary>方案 5 精细卡片：深色底、1px 边框与左侧主色/危险色强调线。</summary>
    internal sealed class SetupCard : Panel
    {
        private Color _accentColor;

        /// <summary>创建双缓冲卡片。</summary>
        public SetupCard()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            BackColor = SetupTheme.Card;
            _accentColor = SetupTheme.Primary;
            Padding = new Padding(0);
            Margin = new Padding(0);
        }

        /// <summary>左侧强调线颜色。</summary>
        public Color AccentColor
        {
            get { return _accentColor; }
            set
            {
                _accentColor = value;
                Invalidate();
            }
        }

        /// <summary>绘制卡片边框与强调线。</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics graphics = e.Graphics;
            SetupTheme.Smooth(graphics);
            using (Pen border = new Pen(SetupTheme.Border, 1.0f))
            {
                graphics.DrawRectangle(
                    border, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));
            }
            using (SolidBrush accent = new SolidBrush(_accentColor))
            {
                graphics.FillRectangle(accent, 0, 0, 4, Height);
            }
            using (Pen glow = new Pen(
                Color.FromArgb(40, _accentColor), 1.0f))
            {
                graphics.DrawLine(glow, 5, 0, Width - 1, 0);
            }
        }
    }

    /// <summary>按钮视觉层级。</summary>
    internal enum SetupButtonStyle
    {
        /// <summary>主动作。</summary>
        Primary,

        /// <summary>次级动作。</summary>
        Secondary,

        /// <summary>危险动作。</summary>
        Danger
    }

    /// <summary>方案 5 圆角按钮，保留 Button 的可访问性与 AcceptButton 支持。</summary>
    internal sealed class SetupButton : Button
    {
        private SetupButtonStyle _style;
        private bool _hover;
        private bool _pressed;

        /// <summary>创建自绘按钮。</summary>
        public SetupButton()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Font = SetupTheme.ButtonFont;
            ForeColor = SetupTheme.Text;
            BackColor = SetupTheme.CardElevated;
            Height = 38;
            Cursor = Cursors.Hand;
            UseMnemonic = false;
            TabStop = true;
            _style = SetupButtonStyle.Secondary;
        }

        /// <summary>按钮视觉层级。</summary>
        public SetupButtonStyle Style
        {
            get { return _style; }
            set
            {
                _style = value;
                Invalidate();
            }
        }

        /// <summary>自绘背景、文本与焦点框。</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            SetupTheme.Smooth(graphics);
            Rectangle body = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill;
            Color border;
            Color foreground;
            ResolveColors(out fill, out border, out foreground);
            using (GraphicsPath path = SetupTheme.RoundedPath(body, 8))
            using (SolidBrush background = new SolidBrush(fill))
            using (Pen outline = new Pen(border, 1.0f))
            {
                graphics.FillPath(background, path);
                graphics.DrawPath(outline, path);
            }
            TextRenderer.DrawText(
                graphics, Text, Font, body, foreground,
                TextFormatFlags.HorizontalCenter
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPadding);
            if (Focused && ShowFocusCues)
            {
                Rectangle focus = Rectangle.Inflate(body, -4, -4);
                ControlPaint.DrawFocusRectangle(graphics, focus, foreground, fill);
            }
        }

        /// <summary>按交互状态解析填充、边框与文本色。</summary>
        private void ResolveColors(
            out Color fill, out Color border, out Color foreground)
        {
            if (!Enabled)
            {
                fill = SetupTheme.CardElevated;
                border = SetupTheme.Border;
                foreground = SetupTheme.TextDisabled;
                return;
            }
            if (_style == SetupButtonStyle.Primary)
            {
                fill = _pressed
                    ? SetupTheme.PrimaryPressed
                    : (_hover ? SetupTheme.PrimaryHover : SetupTheme.Primary);
                border = fill;
                foreground = SetupTheme.OnPrimary;
            }
            else if (_style == SetupButtonStyle.Danger)
            {
                fill = _pressed
                    ? SetupTheme.Mix(SetupTheme.Danger, Color.Black, 0.22)
                    : (_hover
                        ? SetupTheme.Mix(SetupTheme.Danger, Color.White, 0.12)
                        : SetupTheme.Danger);
                border = fill;
                foreground = SetupTheme.FromHtml("#250C10");
            }
            else
            {
                fill = _pressed
                    ? SetupTheme.PrimarySoft
                    : (_hover ? SetupTheme.SecondaryHover : SetupTheme.CardElevated);
                border = _hover ? SetupTheme.Primary : SetupTheme.Border;
                foreground = SetupTheme.Text;
            }
        }

        /// <summary>跟踪悬停状态。</summary>
        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        /// <summary>跟踪离开状态。</summary>
        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        /// <summary>跟踪按下状态。</summary>
        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            _pressed = true;
            Invalidate();
            base.OnMouseDown(mevent);
        }

        /// <summary>跟踪抬起状态。</summary>
        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        /// <summary>启用状态变化时刷新。</summary>
        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }
    }

    /// <summary>方案 5 自绘复选框：圆角方框、冰青勾选与悬停柔底。</summary>
    internal sealed class SetupCheckBox : CheckBox
    {
        private bool _hover;

        private float _scale = 1.0f;

        /// <summary>创建自绘复选框。</summary>
        public SetupCheckBox()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            // 选项固定位于方案 5 卡片上，使用不透明卡片底色避免黑底伪影。
            BackColor = SetupTheme.Card;
            ForeColor = SetupTheme.Text;
            Font = SetupTheme.Body;
            AutoSize = false;
            Height = 32;
            Cursor = Cursors.Hand;
            UseMnemonic = false;
            TabStop = true;
        }

        /// <summary>句柄创建后读取真实 DPI 并同步复选框高度。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyDpiScale(SetupTheme.GetDpiScale(this));
        }

        /// <summary>父级 DPI 变化后重新读取缩放。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            ApplyDpiScale(SetupTheme.GetDpiScale(this));
        }

        /// <summary>应用 DPI 缩放并同步复选框默认高度。</summary>
        /// <param name="scale">DPI 缩放比例。</param>
        public void ApplyDpiScale(float scale)
        {
            _scale = scale;
            if (float.IsNaN(_scale) || float.IsInfinity(_scale) || _scale < 1.0f)
            {
                _scale = 1.0f;
            }
            Height = SetupTheme.Scale(32, _scale);
            Invalidate();
        }

        /// <summary>自绘方框、勾选与标签。</summary>
        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics graphics = pevent.Graphics;
            graphics.Clear(BackColor);
            SetupTheme.Smooth(graphics);
            if (_hover && Enabled)
            {
                Rectangle hover = new Rectangle(
                    SetupTheme.Scale(0, _scale), SetupTheme.Scale(1, _scale),
                    Math.Max(1, Width - SetupTheme.Scale(1, _scale)),
                    Math.Max(1, Height - SetupTheme.Scale(2, _scale)));
                using (GraphicsPath path = SetupTheme.RoundedPath(
                    hover, SetupTheme.Scale(6, _scale)))
                using (SolidBrush fill = new SolidBrush(
                    Color.FromArgb(26, SetupTheme.Primary)))
                {
                    graphics.FillPath(fill, path);
                }
            }
            int boxSize = Math.Max(1, SetupTheme.Scale(18, _scale));
            int boxX = SetupTheme.Scale(2, _scale);
            int boxY = (Height - boxSize) / 2;
            Rectangle box = new Rectangle(boxX, boxY, boxSize, boxSize);
            Color boxFill = Checked ? SetupTheme.Primary : SetupTheme.InputBack;
            Color boxBorder = Checked
                ? SetupTheme.Primary : (_hover ? SetupTheme.PrimaryHover : SetupTheme.Border);
            if (!Enabled)
            {
                boxFill = SetupTheme.CardElevated;
                boxBorder = SetupTheme.Border;
            }
            using (GraphicsPath path = SetupTheme.RoundedPath(
                box, SetupTheme.Scale(4, _scale)))
            using (SolidBrush fill = new SolidBrush(boxFill))
            using (Pen border = new Pen(boxBorder, 1.0f))
            {
                graphics.FillPath(fill, path);
                graphics.DrawPath(border, path);
            }
            if (Checked)
            {
                Color markColor = Enabled
                    ? SetupTheme.OnPrimary : SetupTheme.TextDisabled;
                using (Pen mark = new Pen(
                    markColor, Math.Max(1.0f, SetupTheme.Scale(2, _scale))))
                {
                    mark.StartCap = LineCap.Round;
                    mark.EndCap = LineCap.Round;
                    graphics.DrawLine(
                        mark, box.X + SetupTheme.Scale(4, _scale),
                        box.Y + SetupTheme.Scale(9, _scale),
                        box.X + SetupTheme.Scale(8, _scale),
                        box.Y + SetupTheme.Scale(13, _scale));
                    graphics.DrawLine(
                        mark, box.X + SetupTheme.Scale(8, _scale),
                        box.Y + SetupTheme.Scale(13, _scale),
                        box.X + SetupTheme.Scale(14, _scale),
                        box.Y + SetupTheme.Scale(5, _scale));
                }
            }
            Color textColor = Enabled ? ForeColor : SetupTheme.TextDisabled;
            int textLeft = SetupTheme.Scale(28, _scale);
            Rectangle textBounds = new Rectangle(
                textLeft, 0, Math.Max(0, Width - textLeft - SetupTheme.Scale(2, _scale)),
                Height);
            TextRenderer.DrawText(
                graphics, Text, Font, textBounds, textColor,
                TextFormatFlags.Left
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix
                | TextFormatFlags.NoPadding);
        }

        /// <summary>跟踪悬停。</summary>
        protected override void OnMouseEnter(EventArgs eventargs)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(eventargs);
        }

        /// <summary>跟踪离开。</summary>
        protected override void OnMouseLeave(EventArgs eventargs)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(eventargs);
        }

        /// <summary>选中状态变化时刷新。</summary>
        protected override void OnCheckedChanged(EventArgs e)
        {
            Invalidate();
            base.OnCheckedChanged(e);
        }
    }

    /// <summary>平滑动画进度条：圆角轨道、冰青渐变填充与轻量辉光。</summary>
    internal sealed class SetupProgressBar : Control
    {
        private readonly System.Windows.Forms.Timer _animation;
        private float _value;
        private float _target;

        /// <summary>创建进度条。</summary>
        public SetupProgressBar()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            Height = 10;
            BackColor = SetupTheme.Canvas;
            _animation = new System.Windows.Forms.Timer();
            _animation.Interval = 15;
            _animation.Tick += delegate { Animate(); };
        }

        /// <summary>目标进度 0..100；动画会平滑靠近目标。</summary>
        public int Value
        {
            get { return (int)Math.Round(_target); }
            set
            {
                float next = value < 0 ? 0.0f : (value > 100 ? 100.0f : (float)value);
                if (next < _target)
                {
                    _value = next;
                }
                _target = next;
                if (Math.Abs(_target - _value) < 0.1f)
                {
                    _value = _target;
                    _animation.Stop();
                    Invalidate();
                }
                else
                {
                    _animation.Start();
                }
            }
        }

        /// <summary>绘制轨道与渐变填充。</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            SetupTheme.Smooth(graphics);
            Rectangle track = new Rectangle(0, 0, Width - 1, Height - 1);
            if (track.Width <= 1 || track.Height <= 1)
            {
                return;
            }
            using (GraphicsPath path = SetupTheme.RoundedPath(track, Height / 2))
            using (SolidBrush background = new SolidBrush(SetupTheme.InputBack))
            using (Pen border = new Pen(SetupTheme.Border, 1.0f))
            {
                graphics.FillPath(background, path);
                graphics.DrawPath(border, path);
            }
            int fillWidth = (int)Math.Round(
                (track.Width - 2) * (_value / 100.0));
            if (fillWidth > 0)
            {
                Rectangle fill = new Rectangle(
                    1, 1, Math.Max(1, fillWidth), track.Height - 2);
                using (GraphicsPath clip = SetupTheme.RoundedPath(track, Height / 2))
                {
                    GraphicsState state = graphics.Save();
                    graphics.SetClip(clip);
                    using (LinearGradientBrush gradient = new LinearGradientBrush(
                        fill, SetupTheme.PrimaryHover, SetupTheme.Primary,
                        LinearGradientMode.Horizontal))
                    {
                        graphics.FillRectangle(gradient, fill);
                    }
                    if (fill.Width > 4)
                    {
                        using (SolidBrush highlight = new SolidBrush(
                            Color.FromArgb(90, Color.White)))
                        {
                            graphics.FillRectangle(
                                highlight, fill.X + 2, fill.Y + 1,
                                Math.Max(0, fill.Width - 4), 1);
                        }
                    }
                    graphics.Restore(state);
                }
            }
        }

        /// <summary>推进平滑动画。</summary>
        private void Animate()
        {
            float difference = _target - _value;
            if (Math.Abs(difference) <= 0.35f)
            {
                _value = _target;
                _animation.Stop();
            }
            else
            {
                float step = Math.Max(0.7f, Math.Abs(difference) * 0.16f);
                _value += difference > 0 ? step : -step;
            }
            Invalidate();
        }

        /// <summary>释放动画计时器。</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animation.Stop();
                _animation.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// 单文件图形化安装/卸载向导；与主程序共享方案 5 深海蓝视觉语言。
    /// 静默模式绕过本窗体，直接调用同一安装引擎。
    /// </summary>
    internal sealed class SetupForm : Form
    {
        private readonly SetupCommand _command;
        private readonly bool _uninstallMode;
        private float _dpiScale;
        private Screen _targetScreen;
        private bool _dpiRebuilding;
        private bool _english;
        private bool _busy;
        private bool _completed;
        private bool _selfUninstaller;
        private string _initialDir;
        private string _startupError;
        private HeaderPanel _header;
        private BrandLogo _brandLogo;
        private Label _brandTitle;
        private Label _brandSubtitle;
        private Label _officialLabel;
        private SetupButton _languageButton;
        private FlowLayoutPanel _flow;
        private SetupCard _pathCard;
        private SetupCard _optionsCard;
        private SetupCard _noticeCard;
        private SetupCard _uninstallWarningCard;
        private SetupCard _uninstallFilesCard;
        private Label _pathTitle;
        private Label _pathHint;
        private TextBox _pathBox;
        private SetupButton _browseButton;
        private Label _errorLabel;
        private Label _optionsTitle;
        private Label _optionsHint;
        private SetupCheckBox _desktopCheck;
        private SetupCheckBox _startMenuCheck;
        private SetupCheckBox _launchCheck;
        private Label _noticeTitle;
        private Label _noticeBody;
        private Label _warningTitle;
        private Label _warningBody;
        private Label _filesTitle;
        private Label _filesBody;
        private Panel _footer;
        private SetupProgressBar _progress;
        private Label _statusLabel;
        private SetupButton _primaryButton;
        private SetupButton _cancelButton;
        private System.Windows.Forms.Timer _selfCloseTimer;

        /// <summary>按命令行模式创建安装或卸载窗体。</summary>
        /// <param name="command">已解析命令行。</param>
        public SetupForm(SetupCommand command)
        {
            _command = command == null ? new SetupCommand() : command;
            _uninstallMode = _command.Uninstall;
            _english = false;
            _startupError = string.Empty;
            _initialDir = string.IsNullOrWhiteSpace(_command.InstallDir)
                ? SetupInfo.GetDefaultInstallDir() : _command.InstallDir;
            if (_uninstallMode)
            {
                try
                {
                    _initialDir = SetupEngine.ResolveUninstallDir(
                        _command.InstallDir, false);
                }
                catch (Exception ex)
                {
                    _initialDir = SetupInfo.GetDefaultInstallDir();
                    _startupError = ex.Message;
                }
            }
            _selfUninstaller = _uninstallMode
                && SetupEngine.IsSelfUninstaller(_initialDir);

            _dpiScale = 1.0f;
            UiSetupWindow();
            BuildUi();
            ApplyLanguage();
            Shown += SetupFormShown;
            FormClosing += SetupFormClosing;
            FormClosed += SetupFormClosed;
        }

        /// <summary>按 DPI 缩放设计像素。</summary>
        private int S(int px)
        {
            return SetupTheme.Scale(px, _dpiScale);
        }

        /// <summary>按当前语言选择文本。</summary>
        private string T(string zh, string en)
        {
            return _english ? en : zh;
        }

        /// <summary>应用窗体级视觉、真实屏幕 DPI 与自适应尺寸。</summary>
        private void UiSetupWindow()
        {
            SuspendLayout();
            _targetScreen = ResolveTargetScreen();
            _dpiScale = _targetScreen == null
                ? 1.0f : SetupTheme.GetDpiScaleForScreen(_targetScreen);
            // 全项目使用手动 S(px) 精确缩放，关闭 .NET 自动 DPI 缩放。
            AutoScaleMode = AutoScaleMode.None;
            BackColor = SetupTheme.Canvas;
            ForeColor = SetupTheme.Text;
            Font = SetupTheme.Body;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            DoubleBuffered = true;
            ShowIcon = true;
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch (Exception)
            {
                Icon = SystemIcons.Application;
            }
            int desiredWidth = S(940);
            int desiredHeight = S(790);
            int minWidth = S(720);
            int minHeight = S(640);
            Rectangle area = _targetScreen == null
                ? Rectangle.Empty : _targetScreen.WorkingArea;
            if (area.Width > 0 && area.Height > 0)
            {
                int maxWidth = Math.Max(1, (int)(area.Width * 0.92));
                int maxHeight = Math.Max(1, (int)(area.Height * 0.92));
                desiredWidth = Math.Min(desiredWidth, maxWidth);
                desiredHeight = Math.Min(desiredHeight, maxHeight);
                minWidth = Math.Min(minWidth, maxWidth);
                minHeight = Math.Min(minHeight, maxHeight);
            }
            ClientSize = new Size(
                Math.Max(1, desiredWidth), Math.Max(1, desiredHeight));
            MinimumSize = new Size(
                Math.Max(1, Math.Min(minWidth, desiredWidth)),
                Math.Max(1, Math.Min(minHeight, desiredHeight)));
            if (area.Width > 0 && area.Height > 0)
            {
                int left = area.X + (area.Width - Width) / 2;
                int top = area.Y + (area.Height - Height) / 2;
                left = Math.Max(area.Left, Math.Min(left, area.Right - Width));
                top = Math.Max(area.Top, Math.Min(top, area.Bottom - Height));
                Location = new Point(left, top);
            }
            ResumeLayout(false);
        }

        /// <summary>解析安装器应打开的目标屏幕；失败时安全回退主屏。</summary>
        /// <returns>目标屏幕；极端环境返回 null。</returns>
        private static Screen ResolveTargetScreen()
        {
            try
            {
                return Screen.FromPoint(Cursor.Position);
            }
            catch (Exception)
            {
                // 无交互桌面时回退主屏。
            }
            try
            {
                return Screen.PrimaryScreen;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// 处理跨屏 DPI 变化：更新缩放、重算最小尺寸并钳制窗口边界。
        /// </summary>
        /// <param name="m">Windows 消息。</param>
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x02E0 && !_dpiRebuilding)
            {
                // 先让 WinForms 完成 DPI 消息链处理，再以显式缩放重算并钳制边界，
                // 避免默认处理用系统建议矩形覆盖工作区安全边界。
                base.WndProc(ref m);
                float nextScale = ((int)(m.WParam.ToInt64() & 0xFFFFL)) / 96.0f;
                if (float.IsNaN(nextScale) || float.IsInfinity(nextScale)
                    || nextScale < 1.0f)
                {
                    nextScale = 1.0f;
                }
                if (Math.Abs(nextScale - _dpiScale) >= 0.01f)
                {
                    _dpiRebuilding = true;
                    try
                    {
                        _targetScreen = ResolveTargetScreen();
                        Rectangle area = _targetScreen == null
                            ? Rectangle.Empty : _targetScreen.WorkingArea;
                        _dpiScale = nextScale;
                        if (area.Width > 0 && area.Height > 0)
                        {
                            int maxWidth = Math.Max(
                                1, (int)(area.Width * 0.92));
                            int maxHeight = Math.Max(
                                1, (int)(area.Height * 0.92));
                            int minWidth = Math.Min(
                                SetupTheme.Scale(720, _dpiScale), maxWidth);
                            int minHeight = Math.Min(
                                SetupTheme.Scale(640, _dpiScale), maxHeight);
                            MinimumSize = new Size(minWidth, minHeight);
                            int width = Math.Min(
                                Math.Max(Width, minWidth), area.Width);
                            int height = Math.Min(
                                Math.Max(Height, minHeight), area.Height);
                            int left = Math.Max(
                                area.Left, Math.Min(
                                    Left, area.Right - width));
                            int top = Math.Max(
                                area.Top, Math.Min(
                                    Top, area.Bottom - height));
                            Bounds = new Rectangle(left, top, width, height);
                        }
                        LayoutChrome();
                    }
                    finally
                    {
                        _dpiRebuilding = false;
                    }
                    return;
                }
                return;
            }
            base.WndProc(ref m);
        }

        /// <summary>构建顶栏、内容区与底栏。</summary>
        private void BuildUi()
        {
            SuspendLayout();
            _header = BuildHeader();
            _flow = new FlowLayoutPanel();
            _flow.Dock = DockStyle.Fill;
            _flow.BackColor = SetupTheme.Canvas;
            _flow.FlowDirection = FlowDirection.TopDown;
            _flow.WrapContents = false;
            _flow.AutoScroll = true;
            _flow.Padding = new Padding(S(34), S(20), S(34), S(16));
            _flow.Margin = new Padding(0);
            if (_uninstallMode)
            {
                BuildUninstallContent();
            }
            else
            {
                BuildInstallContent();
            }
            _footer = BuildFooter();
            Controls.Add(_flow);
            Controls.Add(_footer);
            Controls.Add(_header);
            Resize += delegate { LayoutChrome(); };
            LayoutChrome();
            ResumeLayout(true);
        }

        /// <summary>构建品牌顶栏。</summary>
        private HeaderPanel BuildHeader()
        {
            HeaderPanel header = new HeaderPanel();
            header.Dock = DockStyle.Top;
            header.Height = S(148);
            header.Margin = new Padding(0);
            _brandLogo = new BrandLogo();
            _brandLogo.SetBounds(S(32), S(32), S(80), S(80));
            _brandTitle = SetupTheme.CreateLabel(
                "GOH FrameTune v2.2.3", SetupTheme.BrandTitle, SetupTheme.Text);
            _brandTitle.AutoEllipsis = true;
            _brandSubtitle = SetupTheme.CreateLabel(
                string.Empty, SetupTheme.BrandSubtitle, SetupTheme.TextMuted);
            _brandSubtitle.AutoEllipsis = true;
            _officialLabel = SetupTheme.CreateLabel(
                string.Empty, SetupTheme.Caption, SetupTheme.Copper);
            _officialLabel.AutoEllipsis = true;
            _languageButton = new SetupButton();
            _languageButton.Style = SetupButtonStyle.Secondary;
            _languageButton.Font = SetupTheme.CaptionStrong;
            _languageButton.Text = "中文 / EN";
            _languageButton.Click += delegate
            {
                if (_busy)
                {
                    return;
                }
                _english = !_english;
                ApplyLanguage();
            };
            header.Controls.Add(_brandLogo);
            header.Controls.Add(_brandTitle);
            header.Controls.Add(_brandSubtitle);
            header.Controls.Add(_officialLabel);
            header.Controls.Add(_languageButton);
            return header;
        }

        /// <summary>构建安装模式内容卡片。</summary>
        private void BuildInstallContent()
        {
            _pathCard = BuildPathCard(true);
            _flow.Controls.Add(_pathCard);

            _optionsCard = new SetupCard();
            _optionsCard.Height = S(202);
            _optionsCard.Width = S(872);
            _optionsCard.Margin = new Padding(0, 0, 0, S(14));
            _optionsTitle = SetupTheme.CreateLabel(
                string.Empty, SetupTheme.CardTitle, SetupTheme.Text);
            _optionsTitle.SetBounds(S(22), S(16), S(760), S(28));
            _optionsTitle.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _optionsHint = SetupTheme.CreateLabel(
                string.Empty, SetupTheme.Caption, SetupTheme.TextMuted);
            _optionsHint.SetBounds(S(22), S(42), S(760), S(20));
            _optionsHint.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _desktopCheck = new SetupCheckBox();
            _desktopCheck.SetBounds(S(22), S(72), S(760), S(32));
            _desktopCheck.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _desktopCheck.Checked = true;
            _startMenuCheck = new SetupCheckBox();
            _startMenuCheck.SetBounds(S(22), S(108), S(760), S(32));
            _startMenuCheck.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _startMenuCheck.Checked = true;
            _launchCheck = new SetupCheckBox();
            _launchCheck.SetBounds(S(22), S(144), S(760), S(32));
            _launchCheck.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _launchCheck.Checked = true;
            _optionsCard.Controls.Add(_optionsTitle);
            _optionsCard.Controls.Add(_optionsHint);
            _optionsCard.Controls.Add(_desktopCheck);
            _optionsCard.Controls.Add(_startMenuCheck);
            _optionsCard.Controls.Add(_launchCheck);
            _flow.Controls.Add(_optionsCard);

            _noticeCard = new SetupCard();
            _noticeCard.Height = S(96);
            _noticeCard.Width = S(872);
            _noticeCard.Margin = new Padding(0, 0, 0, S(14));
            _noticeCard.AccentColor = SetupTheme.Success;
            _noticeTitle = SetupTheme.CreateLabel(
                string.Empty, SetupTheme.CaptionStrong, SetupTheme.Success);
            _noticeTitle.SetBounds(S(22), S(14), S(760), S(20));
            _noticeTitle.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _noticeBody = SetupTheme.CreateLabel(
                string.Empty, SetupTheme.Caption, SetupTheme.TextMuted);
            _noticeBody.SetBounds(S(22), S(38), S(760), S(46));
            _noticeBody.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _noticeCard.Controls.Add(_noticeTitle);
            _noticeCard.Controls.Add(_noticeBody);
            _flow.Controls.Add(_noticeCard);
        }

        /// <summary>构建卸载确认内容卡片。</summary>
        private void BuildUninstallContent()
        {
            _uninstallWarningCard = new SetupCard();
            _uninstallWarningCard.Height = S(154);
            _uninstallWarningCard.Width = S(872);
            _uninstallWarningCard.Margin = new Padding(0, 0, 0, S(14));
            _uninstallWarningCard.AccentColor = SetupTheme.Danger;
            _warningTitle = SetupTheme.CreateLabel(
                string.Empty, SetupTheme.CardTitle, SetupTheme.Danger);
            _warningTitle.SetBounds(S(22), S(16), S(760), S(30));
            _warningTitle.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _warningBody = SetupTheme.CreateLabel(
                string.Empty, SetupTheme.Body, SetupTheme.Text);
            _warningBody.SetBounds(S(22), S(50), S(760), S(82));
            _warningBody.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _uninstallWarningCard.Controls.Add(_warningTitle);
            _uninstallWarningCard.Controls.Add(_warningBody);
            _flow.Controls.Add(_uninstallWarningCard);

            _pathCard = BuildPathCard(!_selfUninstaller);
            _flow.Controls.Add(_pathCard);

            _uninstallFilesCard = new SetupCard();
            _uninstallFilesCard.Height = S(198);
            _uninstallFilesCard.Width = S(872);
            _uninstallFilesCard.Margin = new Padding(0, 0, 0, S(14));
            _uninstallFilesCard.AccentColor = SetupTheme.Copper;
            _filesTitle = SetupTheme.CreateLabel(
                string.Empty, SetupTheme.CaptionStrong, SetupTheme.Copper);
            _filesTitle.SetBounds(S(22), S(16), S(760), S(20));
            _filesTitle.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _filesBody = SetupTheme.CreateLabel(
                string.Empty, SetupTheme.Caption, SetupTheme.TextMuted);
            _filesBody.SetBounds(S(22), S(42), S(760), S(144));
            _filesBody.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _uninstallFilesCard.Controls.Add(_filesTitle);
            _uninstallFilesCard.Controls.Add(_filesBody);
            _flow.Controls.Add(_uninstallFilesCard);
        }

        /// <summary>构建安装/卸载位置卡片。</summary>
        private SetupCard BuildPathCard(bool showBrowse)
        {
            SetupCard card = new SetupCard();
            card.Height = S(152);
            card.Width = S(872);
            card.Margin = new Padding(0, 0, 0, S(14));
            _pathTitle = SetupTheme.CreateLabel(
                string.Empty, SetupTheme.CardTitle, SetupTheme.Text);
            _pathTitle.SetBounds(S(22), S(14), S(760), S(28));
            _pathTitle.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _pathHint = SetupTheme.CreateLabel(
                string.Empty, SetupTheme.Caption, SetupTheme.TextMuted);
            _pathHint.SetBounds(S(22), S(42), S(760), S(20));
            _pathHint.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _pathBox = new TextBox();
            _pathBox.Text = _initialDir;
            _pathBox.Font = SetupTheme.Body;
            _pathBox.ForeColor = SetupTheme.Text;
            _pathBox.BackColor = SetupTheme.InputBack;
            _pathBox.BorderStyle = BorderStyle.FixedSingle;
            _pathBox.ShortcutsEnabled = true;
            _pathBox.SetBounds(
                S(22), S(70), S(showBrowse ? 704 : 828), S(34));
            _pathBox.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _pathBox.TextChanged += delegate
            {
                if (_errorLabel != null && _errorLabel.Visible)
                {
                    _errorLabel.Visible = false;
                    _errorLabel.Text = string.Empty;
                }
            };
            if (_uninstallMode && _selfUninstaller)
            {
                _pathBox.ReadOnly = true;
                _pathBox.BackColor = SetupTheme.CardElevated;
            }
            _errorLabel = SetupTheme.CreateLabel(
                string.Empty, SetupTheme.Caption, SetupTheme.Danger);
            _errorLabel.SetBounds(S(22), S(112), S(828), S(20));
            _errorLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left
                | AnchorStyles.Right;
            _errorLabel.AutoEllipsis = true;
            _errorLabel.Visible = false;
            card.Controls.Add(_pathTitle);
            card.Controls.Add(_pathHint);
            card.Controls.Add(_pathBox);
            card.Controls.Add(_errorLabel);
            if (showBrowse)
            {
                _browseButton = new SetupButton();
                _browseButton.Style = SetupButtonStyle.Secondary;
                _browseButton.Font = SetupTheme.CaptionStrong;
                _browseButton.SetBounds(S(736), S(70), S(114), S(34));
                _browseButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                _browseButton.Click += BrowseClicked;
                card.Controls.Add(_browseButton);
            }
            return card;
        }

        /// <summary>构建底栏：进度、状态与主/次动作。</summary>
        private Panel BuildFooter()
        {
            Panel footer = new Panel();
            footer.Dock = DockStyle.Bottom;
            footer.Height = S(118);
            footer.BackColor = SetupTheme.HeaderTop;
            footer.Margin = new Padding(0);
            footer.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen line = new Pen(SetupTheme.Border, 1.0f))
                {
                    e.Graphics.DrawLine(
                        line, 0, 0, footer.Width, 0);
                }
            };
            _progress = new SetupProgressBar();
            _progress.Value = 0;
            _statusLabel = SetupTheme.CreateLabel(
                string.Empty, SetupTheme.Body, SetupTheme.TextMuted);
            _statusLabel.AutoEllipsis = true;
            _primaryButton = new SetupButton();
            _primaryButton.Style = _uninstallMode
                ? SetupButtonStyle.Danger : SetupButtonStyle.Primary;
            _primaryButton.Click += PrimaryClicked;
            _cancelButton = new SetupButton();
            _cancelButton.Style = SetupButtonStyle.Secondary;
            _cancelButton.Click += delegate
            {
                if (!_busy)
                {
                    Close();
                }
            };
            footer.Controls.Add(_progress);
            footer.Controls.Add(_statusLabel);
            footer.Controls.Add(_primaryButton);
            footer.Controls.Add(_cancelButton);
            AcceptButton = _primaryButton;
            CancelButton = _cancelButton;
            return footer;
        }

        /// <summary>窗体显示后聚焦主控件并呈现启动错误。</summary>
        private void SetupFormShown(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(_startupError))
            {
                ShowError(_startupError);
            }
            if (_uninstallMode)
            {
                _primaryButton.Focus();
            }
            else
            {
                _pathBox.Focus();
                _pathBox.SelectionStart = _pathBox.TextLength;
            }
        }

        /// <summary>安装/卸载进行中禁止关闭窗体。</summary>
        private void SetupFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_busy)
            {
                e.Cancel = true;
                _statusLabel.Text = T(
                    "正在执行，请等待当前操作完成…",
                    "Working, please wait for the current operation to finish…");
                _statusLabel.ForeColor = SetupTheme.Copper;
            }
        }

        /// <summary>释放延时关闭计时器。</summary>
        private void SetupFormClosed(object sender, FormClosedEventArgs e)
        {
            if (_selfCloseTimer != null)
            {
                _selfCloseTimer.Stop();
                _selfCloseTimer.Dispose();
            }
        }

        /// <summary>按当前语言刷新全部可见文本。</summary>
        private void ApplyLanguage()
        {
            Text = _uninstallMode
                ? (_english ? SetupInfo.UninstallTitleEn : SetupInfo.UninstallTitleZh)
                : (_english ? SetupInfo.InstallTitleEn : SetupInfo.InstallTitleZh);
            if (_uninstallMode)
            {
                _brandTitle.Text = _english
                    ? "GOH FrameTune v2.2.3 · Uninstall"
                    : "GOH FrameTune v2.2.3 · 卸载向导";
            }
            else
            {
                _brandTitle.Text = _english
                    ? "GOH FrameTune v2.2.3 · Setup"
                    : "GOH FrameTune v2.2.3 · 安装向导";
            }
            if (_uninstallMode)
            {
                _brandSubtitle.Text = _english
                    ? "Uninstall — Call to Arms - Gates of Hell: Ostfront"
                    : "卸载向导 — 地狱之门性能优化";
            }
            else
            {
                _brandSubtitle.Text = _english
                    ? "Setup — Call to Arms - Gates of Hell: Ostfront"
                    : "安装向导 — 地狱之门性能优化";
            }
            _officialLabel.Text =
                "《战争号令:地狱之门》 / Call to Arms - Gates of Hell: Ostfront";
            _languageButton.Text = "中文 / EN";
            _pathTitle.Text = _uninstallMode
                ? T("卸载位置", "Uninstall location")
                : T("安装位置", "Install location");
            if (_uninstallMode)
            {
                _pathHint.Text = T(
                    "仅会移除下方列出的 5 个程序文件；游戏 Mod、options.set 与配置文件不受影响。",
                    "Only the five program files listed below are removed; game mods, options.set, and configuration stay untouched.");
            }
            else
            {
                _pathHint.Text = T(
                    "默认安装到当前用户目录，无需管理员权限；也可选择其他可写目录。",
                    "Installs under your user profile by default, with no administrator prompt; any writable folder works.");
            }
            if (_browseButton != null)
            {
                _browseButton.Text = T("浏览…", "Browse…");
            }
            if (!_uninstallMode)
            {
                _optionsTitle.Text = T("安装选项", "Install options");
                _optionsHint.Text = T(
                    "以下选项默认全部勾选，可随时取消。",
                    "All options are enabled by default and can be cleared.");
                _desktopCheck.Text = T(
                    "创建桌面快捷方式（GOH FrameTune.lnk）",
                    "Create a desktop shortcut (GOH FrameTune.lnk)");
                _startMenuCheck.Text = T(
                    "创建开始菜单快捷方式（GOH FrameTune 与 卸载 GOH FrameTune）",
                    "Create Start menu shortcuts (GOH FrameTune and Uninstall GOH FrameTune)");
                _launchCheck.Text = T(
                    "安装完成后立即启动 GOH FrameTune",
                    "Launch GOH FrameTune when installation finishes");
                _noticeTitle.Text = T("安全边界", "Safety boundaries");
                _noticeBody.Text = T(
                    "本安装器仅写入所选目录、快捷方式与 HKCU 卸载信息；绝不修改游戏目录、mods、options.set 或备份目录。config.ini 默认保留在 %LOCALAPPDATA%\\GOHFrameTune。",
                    "This setup only writes to the chosen folder, shortcuts, and the HKCU uninstall entry. It never touches the game folder, mods, options.set, or backups. config.ini stays in %LOCALAPPDATA%\\GOHFrameTune.");
            }
            else
            {
                _warningTitle.Text = T(
                    "仅移除程序文件与快捷方式",
                    "Program files and shortcuts only");
                _warningBody.Text = T(
                    "本向导绝不删除游戏 Mod、options.set、备份目录或 %LOCALAPPDATA%\\GOHFrameTune\\config.ini。若安装目录仍有其他文件，会原样保留；只有空目录才会被移除。",
                    "This wizard never deletes game mods, options.set, backups, or %LOCALAPPDATA%\\GOHFrameTune\\config.ini. Other files in the install folder are preserved, and only empty folders are removed.");
                _filesTitle.Text = T(
                    "将移除以下 5 个程序文件",
                    "The following five program files will be removed");
                _filesBody.Text = T(
                    "GOHFrameTune.exe\r\nGOHFrameTune.exe.sha256\r\nREADME.md\r\n使用说明.txt\r\nUninstall.exe\r\n\r\n对应的桌面/开始菜单快捷方式与 HKCU 卸载项会一并清理。",
                    "GOHFrameTune.exe\r\nGOHFrameTune.exe.sha256\r\nREADME.md\r\n使用说明.txt\r\nUninstall.exe\r\n\r\nThe matching desktop/Start menu shortcuts and HKCU uninstall entry are removed too.");
            }
            _cancelButton.Text = T("取消", "Cancel");
            if (_completed)
            {
                _primaryButton.Text = T("关闭", "Close");
                _statusLabel.Text = _uninstallMode
                    ? T("卸载完成", "Uninstall complete")
                    : T("安装完成", "Installation complete");
                _statusLabel.ForeColor = SetupTheme.Success;
                _primaryButton.Enabled = !(_uninstallMode && _selfUninstaller);
                _cancelButton.Visible = false;
            }
            else
            {
                _primaryButton.Text = _uninstallMode
                    ? T("确认卸载", "Uninstall")
                    : T("开始安装", "Install");
                _statusLabel.Text = _uninstallMode
                    ? T("确认后将仅移除程序文件与快捷方式。",
                        "Only program files and shortcuts will be removed.")
                    : T("准备就绪 · 单文件安装，无需管理员权限",
                        "Ready · Single-file setup, no administrator rights required");
                _statusLabel.ForeColor = SetupTheme.TextMuted;
            }
            if (_errorLabel != null)
            {
                _errorLabel.Text = string.Empty;
                _errorLabel.Visible = false;
            }
            LayoutChrome();
        }

        /// <summary>响应浏览按钮，选择自定义安装目录。</summary>
        private void BrowseClicked(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = T("选择安装目录", "Choose install folder");
                dialog.ShowNewFolderButton = true;
                string current = _pathBox.Text == null
                    ? string.Empty : _pathBox.Text.Trim();
                if (Directory.Exists(current))
                {
                    dialog.SelectedPath = current;
                }
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _pathBox.Text = dialog.SelectedPath;
                    _errorLabel.Visible = false;
                    _pathBox.Focus();
                    _pathBox.SelectionStart = _pathBox.TextLength;
                }
            }
        }

        /// <summary>主按钮：开始安装、确认卸载或关闭。</summary>
        private void PrimaryClicked(object sender, EventArgs e)
        {
            if (_busy)
            {
                return;
            }
            if (_completed)
            {
                Close();
                return;
            }
            if (!ValidatePath())
            {
                return;
            }
            if (_uninstallMode)
            {
                StartUninstall();
            }
            else
            {
                StartInstall();
            }
        }

        /// <summary>校验并规范化路径；失败时在卡片内显示双语错误。</summary>
        private bool ValidatePath()
        {
            try
            {
                string normalized = SetupPathGuard.Normalize(
                    _pathBox.Text, _english);
                _pathBox.Text = normalized;
                _errorLabel.Text = string.Empty;
                _errorLabel.Visible = false;
                return true;
            }
            catch (SetupException ex)
            {
                ShowError(ex.Message);
                _pathBox.Focus();
                return false;
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
                _pathBox.Focus();
                return false;
            }
        }

        /// <summary>在路径卡片内显示错误并播放系统提示音。</summary>
        private void ShowError(string message)
        {
            if (_errorLabel == null)
            {
                return;
            }
            _errorLabel.Text = message == null
                ? T("发生未知错误。", "An unknown error occurred.") : message;
            _errorLabel.ForeColor = SetupTheme.Danger;
            _errorLabel.Visible = true;
            try
            {
                System.Media.SystemSounds.Hand.Play();
            }
            catch (Exception)
            {
                // 无音频设备时静默。
            }
        }

        /// <summary>后台线程执行安装，保持进度动画平滑。</summary>
        private void StartInstall()
        {
            SetupOptions options = SetupOptions.CreateDefault();
            options.English = _english;
            options.InstallDir = _pathBox.Text;
            options.DesktopShortcut = _desktopCheck.Checked;
            options.StartMenuShortcut = _startMenuCheck.Checked;
            options.RegistryEntry = !_command.NoRegistry;
            options.LaunchApp = _launchCheck.Checked;
            _busy = true;
            _completed = false;
            SetBusyUi(true);
            _progress.Value = 0;
            _statusLabel.Text = T("正在准备安装…", "Preparing installation…");
            _statusLabel.ForeColor = SetupTheme.TextMuted;
            Thread worker = new Thread(delegate()
            {
                Exception failure = null;
                try
                {
                    SetupEngine.Install(options, ReportProgress);
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
                PostFinished(failure);
            });
            worker.IsBackground = true;
            worker.Name = "GOHFrameTuneSetupInstall";
            worker.Start();
        }

        /// <summary>后台线程执行卸载。</summary>
        private void StartUninstall()
        {
            SetupOptions options = SetupOptions.CreateDefault();
            options.English = _english;
            options.InstallDir = _pathBox.Text;
            options.DesktopShortcut = !_command.NoShortcuts;
            options.StartMenuShortcut = !_command.NoShortcuts;
            options.RegistryEntry = !_command.NoRegistry;
            options.LaunchApp = false;
            _busy = true;
            _completed = false;
            SetBusyUi(true);
            _progress.Value = 0;
            _statusLabel.Text = T("正在准备卸载…", "Preparing uninstall…");
            _statusLabel.ForeColor = SetupTheme.TextMuted;
            Thread worker = new Thread(delegate()
            {
                Exception failure = null;
                try
                {
                    SetupEngine.Uninstall(options, ReportProgress);
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
                PostFinished(failure);
            });
            worker.IsBackground = true;
            worker.Name = "GOHFrameTuneSetupUninstall";
            worker.Start();
        }

        /// <summary>把后台完成通知安全投递回 UI 线程。</summary>
        private void PostFinished(Exception failure)
        {
            try
            {
                BeginInvoke(new Action<Exception>(FinishOperation), failure);
            }
            catch (ObjectDisposedException)
            {
                // 窗体已关闭时忽略。
            }
            catch (InvalidOperationException)
            {
                // 句柄尚未创建或已经销毁时忽略。
            }
        }

        /// <summary>进度回调；跨线程时自动切回 UI。</summary>
        private void ReportProgress(int percent, string zh, string en)
        {
            if (IsDisposed)
            {
                return;
            }
            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(
                        new Action<int, string, string>(ReportProgress),
                        percent, zh, en);
                }
                catch (ObjectDisposedException)
                {
                    // 窗体已关闭。
                }
                catch (InvalidOperationException)
                {
                    // 句柄已销毁。
                }
                return;
            }
            _progress.Value = percent;
            _statusLabel.Text = _english ? en : zh;
            _statusLabel.ForeColor = percent >= 100
                ? SetupTheme.Success : SetupTheme.TextMuted;
        }

        /// <summary>恢复界面并呈现安装成功或失败。</summary>
        private void FinishOperation(Exception failure)
        {
            if (IsDisposed)
            {
                return;
            }
            _busy = false;
            SetBusyUi(false);
            if (failure != null)
            {
                _progress.Value = 0;
                _statusLabel.Text = _uninstallMode
                    ? T("卸载未完成", "Uninstall did not complete")
                    : T("安装未完成", "Installation did not complete");
                _statusLabel.ForeColor = SetupTheme.Danger;
                ShowError(failure.Message);
                _primaryButton.Text = _uninstallMode
                    ? T("重试卸载", "Retry uninstall")
                    : T("重试安装", "Retry installation");
                _primaryButton.Enabled = true;
                _cancelButton.Visible = true;
                _cancelButton.Enabled = true;
                MessageBox.Show(
                    this, failure.Message,
                    _uninstallMode
                        ? T("GOH FrameTune 卸载", "GOH FrameTune Uninstall")
                        : T("GOH FrameTune 安装", "GOH FrameTune Setup"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            _completed = true;
            _progress.Value = 100;
            _statusLabel.ForeColor = SetupTheme.Success;
            _statusLabel.Text = _uninstallMode
                ? T("卸载完成", "Uninstall complete")
                : T("安装完成", "Installation complete");
            _primaryButton.Text = T("关闭", "Close");
            _cancelButton.Visible = false;
            if (_uninstallMode)
            {
                _pathBox.Enabled = false;
                if (_browseButton != null)
                {
                    _browseButton.Enabled = false;
                }
            }
            else
            {
                _pathBox.Enabled = false;
                if (_browseButton != null)
                {
                    _browseButton.Enabled = false;
                }
                _desktopCheck.Enabled = false;
                _startMenuCheck.Enabled = false;
                _launchCheck.Enabled = false;
            }
            if (_uninstallMode && _selfUninstaller)
            {
                _statusLabel.Text = T(
                    "卸载完成，正在关闭并清理自身…",
                    "Uninstall complete; closing and cleaning up…");
                _primaryButton.Enabled = false;
                _cancelButton.Visible = false;
                _selfCloseTimer = new System.Windows.Forms.Timer();
                _selfCloseTimer.Interval = 1200;
                _selfCloseTimer.Tick += delegate
                {
                    _selfCloseTimer.Stop();
                    Close();
                };
                _selfCloseTimer.Start();
            }
        }

        /// <summary>切换忙碌状态下的控件可用性。</summary>
        private void SetBusyUi(bool busy)
        {
            _pathBox.Enabled = !busy;
            if (_browseButton != null)
            {
                _browseButton.Enabled = !busy;
            }
            if (_desktopCheck != null)
            {
                _desktopCheck.Enabled = !busy;
            }
            if (_startMenuCheck != null)
            {
                _startMenuCheck.Enabled = !busy;
            }
            if (_launchCheck != null)
            {
                _launchCheck.Enabled = !busy;
            }
            _languageButton.Enabled = !busy;
            _primaryButton.Enabled = !busy;
            _cancelButton.Enabled = !busy;
            if (busy)
            {
                _primaryButton.Text = _uninstallMode
                    ? T("正在卸载…", "Uninstalling…")
                    : T("正在安装…", "Installing…");
            }
            else
            {
                _primaryButton.Text = _uninstallMode
                    ? T("确认卸载", "Uninstall")
                    : T("开始安装", "Install");
            }
        }

        /// <summary>窗口尺寸变化时重排顶栏、卡片与底栏。</summary>
        private void LayoutChrome()
        {
            if (_header == null || _footer == null || _flow == null)
            {
                return;
            }
            int headerWidth = _header.ClientSize.Width;
            _brandLogo.SetBounds(S(32), S(32), S(80), S(80));
            int languageX = Math.Max(
                S(130), headerWidth - S(34) - S(116));
            _languageButton.SetBounds(
                languageX, S(30), S(116), S(32));
            int titleWidth = Math.Max(S(180), languageX - S(130) - S(18));
            _brandTitle.SetBounds(S(130), S(20), titleWidth, S(36));
            _brandSubtitle.SetBounds(S(130), S(60), titleWidth, S(26));
            _officialLabel.SetBounds(S(130), S(91), titleWidth, S(20));

            int footerWidth = _footer.ClientSize.Width;
            _progress.SetBounds(
                S(36), S(20), Math.Max(S(120), footerWidth - S(72)), S(10));
            int buttonsLeft = footerWidth - S(36) - S(142);
            _primaryButton.SetBounds(
                buttonsLeft, S(64), S(142), S(38));
            _cancelButton.SetBounds(
                Math.Max(S(36), buttonsLeft - S(10) - S(108)),
                S(64), S(108), S(38));
            _statusLabel.SetBounds(
                S(36), S(38),
                Math.Max(S(120), footerWidth - S(72) - S(286)), S(22));

            int cardWidth = _flow.ClientSize.Width
                - _flow.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth;
            cardWidth = Math.Max(S(440), cardWidth);
            for (int index = 0; index < _flow.Controls.Count; index++)
            {
                _flow.Controls[index].Width = cardWidth;
            }
            if (_pathCard != null)
            {
                int boxWidth = cardWidth - S(44)
                    - (_browseButton == null ? 0 : S(126));
                _pathBox.Width = Math.Max(S(180), boxWidth);
                _errorLabel.Width = cardWidth - S(44);
            }
        }
    }

    /// <summary>
    /// 单文件安装器入口：版本查询、静默安装/卸载与图形向导三态。
    /// </summary>
    public static class SetupProgram
    {
        private const int StdOutputHandle = -11;
        private const uint FileTypeUnknown = 0;

        /// <summary>安装器主入口。</summary>
        /// <param name="args">命令行参数。</param>
        /// <returns>成功 0，失败非 0。</returns>
        [STAThread]
        private static int Main(string[] args)
        {
            string[] safeArgs = args == null ? new string[0] : args;
            EnableHighDpi();
            if (HasExactOption(safeArgs, "/version"))
            {
                TryAttachParentConsole();
                WriteStandardLine("GOH FrameTune Setup " + SetupInfo.Version);
                return 0;
            }
            if (HasExactOption(safeArgs, "/help")
                || HasExactOption(safeArgs, "/?")
                || HasExactOption(safeArgs, "-h"))
            {
                TryAttachParentConsole();
                WriteUsage();
                return 0;
            }

            SetupCommand command;
            try
            {
                command = SetupCommand.Parse(safeArgs);
            }
            catch (Exception ex)
            {
                if (HasExactOption(safeArgs, "/silent"))
                {
                    WriteError(ex.Message);
                }
                else
                {
                    ShowStartupError(ex.Message);
                }
                return 2;
            }
            if (command.Silent)
            {
                return RunSilent(command);
            }
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(
                    UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(
                    object sender, ThreadExceptionEventArgs e)
                {
                    ShowUnhandled(e.Exception);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(
                    object sender, UnhandledExceptionEventArgs e)
                {
                    ShowUnhandled(e.ExceptionObject as Exception);
                };
                Application.Run(new SetupForm(command));
                return 0;
            }
            catch (Exception ex)
            {
                ShowUnhandled(ex);
                return 1;
            }
        }

        /// <summary>执行无界面安装或卸载。</summary>
        private static int RunSilent(SetupCommand command)
        {
            TryAttachParentConsole();
            try
            {
                SetupOptions options = command.ToOptions();
                options.Silent = true;
                if (!command.Uninstall && string.IsNullOrWhiteSpace(options.InstallDir))
                {
                    options.InstallDir = SetupInfo.GetDefaultInstallDir();
                }
                if (command.Uninstall)
                {
                    SetupEngine.Uninstall(options, null);
                    WriteStandardLine("[OK] GOH FrameTune uninstalled.");
                }
                else
                {
                    SetupEngine.Install(options, null);
                    WriteStandardLine("[OK] GOH FrameTune installed.");
                }
                return 0;
            }
            catch (Exception ex)
            {
                WriteError(ex.Message);
                return 2;
            }
        }

        /// <summary>判断原始参数中是否存在精确开关。</summary>
        private static bool HasExactOption(string[] args, string expected)
        {
            for (int index = 0; index < args.Length; index++)
            {
                if (string.Equals(
                    args[index], expected, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>输出简短英文帮助；安装向导本体仍默认中文。</summary>
        private static void WriteUsage()
        {
            WriteStandardLine("GOH FrameTune Setup " + SetupInfo.Version);
            WriteStandardLine("Usage:");
            WriteStandardLine("  Setup.exe /silent /dir=\"<path>\" [/no-shortcuts] [/no-registry] [/no-launch]");
            WriteStandardLine("  Setup.exe /uninstall /silent /dir=\"<path>\" [/no-shortcuts] [/no-registry]");
            WriteStandardLine("  Setup.exe /uninstall");
            WriteStandardLine("  Setup.exe /version");
        }

        /// <summary>无控制台时附着父控制台，便于 /version 与静默模式输出。</summary>
        private static void TryAttachParentConsole()
        {
            try
            {
                if (Console.IsOutputRedirected)
                {
                    return;
                }
                IntPtr handle = NativeMethods.GetStdHandle(StdOutputHandle);
                if (NativeMethods.GetFileType(handle) == FileTypeUnknown)
                {
                    NativeMethods.AttachConsole(-1);
                }
            }
            catch (EntryPointNotFoundException)
            {
                // 缺少控制台 API 时保持静默输出。
            }
            catch (DllNotFoundException)
            {
                // 极端受限环境没有 kernel32 时保持静默。
            }
        }

        /// <summary>以无 BOM UTF-8 写一行标准输出。</summary>
        private static void WriteStandardLine(string message)
        {
            try
            {
                using (StreamWriter writer = new StreamWriter(
                    Console.OpenStandardOutput(), new UTF8Encoding(false)))
                {
                    writer.AutoFlush = true;
                    writer.WriteLine(message);
                }
            }
            catch (Exception)
            {
                // 无标准输出句柄时只依赖退出码。
            }
        }

        /// <summary>以无 BOM UTF-8 写一行标准错误。</summary>
        private static void WriteError(string message)
        {
            try
            {
                using (StreamWriter writer = new StreamWriter(
                    Console.OpenStandardError(), new UTF8Encoding(false)))
                {
                    writer.AutoFlush = true;
                    writer.WriteLine("[ERROR] " + message);
                }
            }
            catch (Exception)
            {
                // 无标准错误句柄时只依赖退出码。
            }
        }

        /// <summary>显示参数错误。</summary>
        private static void ShowStartupError(string message)
        {
            try
            {
                MessageBox.Show(
                    message, "GOH FrameTune Setup · 参数错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception)
            {
                // 无图形环境时静默返回非零退出码。
            }
        }

        /// <summary>显示未处理异常。</summary>
        private static void ShowUnhandled(Exception ex)
        {
            string detail = ex == null ? "未知错误 / Unknown error" : ex.Message;
            try
            {
                MessageBox.Show(
                    "安装器遇到未处理的错误。\r\nSetup encountered an unexpected error.\r\n\r\n"
                    + detail,
                    "GOH FrameTune Setup",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception)
            {
                // 无法显示时保持非零退出码。
            }
        }

        /// <summary>进程级高 DPI 感知；优先 Per-Monitor V2。</summary>
        private static void EnableHighDpi()
        {
            try
            {
                if (NativeMethods.SetProcessDpiAwarenessContext(new IntPtr(-4)))
                {
                    return;
                }
            }
            catch (EntryPointNotFoundException)
            {
                // Windows 10 1703 之前没有 Per-Monitor V2。
            }
            catch (DllNotFoundException)
            {
                // 缺少 user32 时继续系统 DPI 回退。
            }
            try
            {
                NativeMethods.SetProcessDPIAware();
            }
            catch (EntryPointNotFoundException)
            {
                // 无法设置时保留系统默认。
            }
            catch (DllNotFoundException)
            {
                // 无法设置时保留系统默认。
            }
        }

        /// <summary>Win32 互操作声明。</summary>
        private static class NativeMethods
        {
            /// <summary>设置每显示器 DPI 感知上下文。</summary>
            [DllImport("user32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            internal static extern bool SetProcessDpiAwarenessContext(IntPtr context);

            /// <summary>回退到系统 DPI 感知。</summary>
            [DllImport("user32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            internal static extern bool SetProcessDPIAware();

            /// <summary>获取标准句柄。</summary>
            [DllImport("kernel32.dll", SetLastError = true)]
            internal static extern IntPtr GetStdHandle(int stdHandle);

            /// <summary>返回句柄类型。</summary>
            [DllImport("kernel32.dll", SetLastError = true)]
            internal static extern uint GetFileType(IntPtr handle);

            /// <summary>附着到父控制台。</summary>
            [DllImport("kernel32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            internal static extern bool AttachConsole(int processId);
        }
    }
}
