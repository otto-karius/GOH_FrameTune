using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace GohFrameTune.Core
{
    /// <summary>
    /// 一个可持久化的自定义方案槽位；最多保存 12 个，名称为单行且不超过 40 字符。
    /// </summary>
    public sealed class SavedProfileSlot
    {
        /// <summary>自定义方案槽位上限。</summary>
        public const int MaxProfiles = 12;

        /// <summary>方案名称最大字符数。</summary>
        public const int MaxNameLength = 40;

        /// <summary>创建空方案槽位。</summary>
        public SavedProfileSlot()
        {
            Name = string.Empty;
            ShareCode = string.Empty;
            SavedAtUtc = DateTime.MinValue;
        }

        /// <summary>创建并规范化方案槽位。</summary>
        /// <param name="name">方案名称。</param>
        /// <param name="shareCode">GOHFT1/GOHFT2 分享码。</param>
        /// <param name="savedAtUtc">保存时间（UTC）。</param>
        public SavedProfileSlot(string name, string shareCode, DateTime savedAtUtc)
        {
            Name = SanitizeName(name);
            ShareCode = SanitizeShareCode(shareCode);
            SavedAtUtc = savedAtUtc;
        }

        /// <summary>单行方案名称；最多 40 字符。</summary>
        public string Name { get; set; }

        /// <summary>该方案对应的分享码。</summary>
        public string ShareCode { get; set; }

        /// <summary>保存时间（UTC）。</summary>
        public DateTime SavedAtUtc { get; set; }

        /// <summary>把名称压平为单行、折叠空白并截断到 40 字符。</summary>
        /// <param name="name">原始名称。</param>
        /// <returns>规范化名称；全部为空白时返回空字符串。</returns>
        public static string SanitizeName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }
            StringBuilder builder = new StringBuilder(name.Length);
            bool previousSpace = false;
            for (int index = 0; index < name.Length; index++)
            {
                char current = name[index];
                if (current == '\r' || current == '\n' || current == '\t'
                    || char.IsControl(current))
                {
                    current = ' ';
                }
                if (current == ' ')
                {
                    if (builder.Length == 0 || previousSpace)
                    {
                        continue;
                    }
                    previousSpace = true;
                }
                else
                {
                    previousSpace = false;
                }
                builder.Append(current);
            }
            string result = builder.ToString().Trim();
            if (result.Length > MaxNameLength)
            {
                int length = MaxNameLength;
                if (char.IsHighSurrogate(result[length - 1]))
                {
                    length--;
                }
                result = result.Substring(0, length).TrimEnd();
            }
            return result;
        }

        /// <summary>去除分享码中的全部空白，避免破坏 INI 单行结构。</summary>
        /// <param name="shareCode">原始分享码。</param>
        /// <returns>无空白的单行分享码。</returns>
        public static string SanitizeShareCode(string shareCode)
        {
            if (string.IsNullOrEmpty(shareCode))
            {
                return string.Empty;
            }
            StringBuilder builder = new StringBuilder(shareCode.Length);
            for (int index = 0; index < shareCode.Length; index++)
            {
                char current = shareCode[index];
                if (!char.IsWhiteSpace(current))
                {
                    builder.Append(current);
                }
            }
            return builder.ToString();
        }

        /// <summary>创建字段完全独立的副本。</summary>
        /// <returns>新的方案槽位。</returns>
        public SavedProfileSlot Clone()
        {
            SavedProfileSlot copy = new SavedProfileSlot();
            copy.Name = Name;
            copy.ShareCode = ShareCode;
            copy.SavedAtUtc = SavedAtUtc;
            return copy;
        }
    }

    /// <summary>
    /// 可持久化的应用设置：游戏目录、安装模式、自定义输出目录、语言与界面偏好。
    /// </summary>
    public sealed class AppConfig
    {
        /// <summary>深海光学暗色主题标识。</summary>
        public const string ThemeDark = "dark";

        /// <summary>晨雾光学浅色主题标识。</summary>
        public const string ThemeLight = "light";

        /// <summary>创建带安全默认值的应用设置。</summary>
        public AppConfig()
        {
            GameDir = string.Empty;
            InstallToGameMods = true;
            OutputDir = string.Empty;
            Language = Localization.DefaultLanguage;
            Theme = ThemeDark;
            AutoScanBeforeConfirm = false;
            CustomProfiles = new List<SavedProfileSlot>();
        }

        /// <summary>游戏根目录；空字符串表示自动检测。</summary>
        public string GameDir { get; set; }

        /// <summary>是否安装到游戏 mods 目录；默认 true。</summary>
        public bool InstallToGameMods { get; set; }

        /// <summary>自定义输出目录；空字符串表示未设置。</summary>
        public string OutputDir { get; set; }

        /// <summary>界面语言，仅 zh-CN 或 en-US。</summary>
        public string Language { get; set; }

        /// <summary>界面主题，仅 dark 或 light；默认 dark。</summary>
        public string Theme { get; set; }

        /// <summary>确认前是否自动执行冲突提醒；默认 false。</summary>
        public bool AutoScanBeforeConfirm { get; set; }

        /// <summary>用户保存的自定义方案槽位；默认空列表。</summary>
        public List<SavedProfileSlot> CustomProfiles { get; set; }

        /// <summary>把主题名规范为 dark 或 light；未知值安全回退 dark。</summary>
        /// <param name="theme">原始主题名。</param>
        /// <returns>规范化主题名。</returns>
        public static string NormalizeTheme(string theme)
        {
            if (string.IsNullOrEmpty(theme))
            {
                return ThemeDark;
            }
            string value = theme.Trim().ToLowerInvariant();
            if (string.Equals(value, ThemeLight, StringComparison.Ordinal))
            {
                return ThemeLight;
            }
            return ThemeDark;
        }

        /// <summary>创建字段完全独立的副本，包括全部自定义方案槽位。</summary>
        /// <returns>新的应用设置对象。</returns>
        public AppConfig Clone()
        {
            AppConfig copy = new AppConfig();
            copy.GameDir = GameDir;
            copy.InstallToGameMods = InstallToGameMods;
            copy.OutputDir = OutputDir;
            copy.Language = Language;
            copy.Theme = Theme;
            copy.AutoScanBeforeConfirm = AutoScanBeforeConfirm;
            copy.CustomProfiles = new List<SavedProfileSlot>();
            if (CustomProfiles != null)
            {
                for (int index = 0; index < CustomProfiles.Count; index++)
                {
                    SavedProfileSlot slot = CustomProfiles[index];
                    if (slot != null)
                    {
                        copy.CustomProfiles.Add(slot.Clone());
                    }
                }
            }
            return copy;
        }
    }

    /// <summary>
    /// 持久化 %LOCALAPPDATA%\GOHFrameTune\config.ini，并允许测试注入自定义路径。
    /// </summary>
    public sealed class AppConfigStore
    {
        private const string SectionName = "GOHFrameTune";

        private readonly string _configPath;

        /// <summary>使用默认 %LOCALAPPDATA% 路径构造配置存储。</summary>
        public AppConfigStore()
            : this(DefaultConfigPath())
        {
        }

        /// <summary>使用显式配置文件路径构造配置存储，便于测试隔离。</summary>
        /// <param name="configPath">config.ini 完整路径。</param>
        public AppConfigStore(string configPath)
        {
            if (string.IsNullOrEmpty(configPath))
            {
                throw new ArgumentException("配置文件路径不能为空", "configPath");
            }
            string resolved = Path.GetFullPath(configPath);
            if (Directory.Exists(resolved))
            {
                resolved = Path.Combine(resolved, "config.ini");
            }
            _configPath = resolved;
        }

        /// <summary>当前 config.ini 的绝对路径。</summary>
        public string ConfigPath
        {
            get { return _configPath; }
        }

        /// <summary>返回默认的 %LOCALAPPDATA%\GOHFrameTune\config.ini 路径。</summary>
        /// <returns>默认配置文件绝对路径。</returns>
        public static string DefaultConfigPath()
        {
            string localAppData = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(localAppData))
            {
                localAppData = Path.GetTempPath();
            }
            return Path.Combine(localAppData, "GOHFrameTune", "config.ini");
        }

        /// <summary>
        /// 读取配置；文件缺失、不可读、损坏或字段异常时安全回退到默认值。
        /// </summary>
        /// <returns>始终可用的应用设置。</returns>
        public AppConfig Load()
        {
            AppConfig result = new AppConfig();
            try
            {
                if (!File.Exists(_configPath))
                {
                    return result;
                }
                byte[] raw = File.ReadAllBytes(_configPath);
                if (raw.Length == 0)
                {
                    return result;
                }
                string text = DecodeUtf8(raw);
                if (text.Length > 0 && text[0] == '\uFEFF')
                {
                    text = text.Substring(1);
                }
                string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n')
                    .Split('\n');
                Dictionary<string, string> values =
                    new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int index = 0; index < lines.Length; index++)
                {
                    string line = lines[index].Trim();
                    if (line.Length == 0 || line[0] == ';' || line[0] == '#')
                    {
                        continue;
                    }
                    if (line[0] == '[' && line[line.Length - 1] == ']')
                    {
                        continue;
                    }
                    int equals = line.IndexOf('=');
                    if (equals <= 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, equals).Trim();
                    string value = line.Substring(equals + 1).Trim();
                    if (key.Length > 0)
                    {
                        values[key] = value;
                    }
                }
                string gameDir;
                if (values.TryGetValue("game_dir", out gameDir))
                {
                    result.GameDir = gameDir;
                }
                string install;
                if (values.TryGetValue("install_to_game_mods", out install))
                {
                    bool parsed;
                    if (TryParseBoolean(install, out parsed))
                    {
                        result.InstallToGameMods = parsed;
                    }
                }
                string outputDir;
                if (values.TryGetValue("output_dir", out outputDir))
                {
                    result.OutputDir = outputDir;
                }
                string language;
                if (values.TryGetValue("language", out language))
                {
                    result.Language = Localization.NormalizeLanguage(language);
                }
                string theme;
                if (values.TryGetValue("theme", out theme))
                {
                    result.Theme = AppConfig.NormalizeTheme(theme);
                }
                string autoScan;
                if (values.TryGetValue("auto_scan_before_confirm", out autoScan))
                {
                    bool parsed;
                    if (TryParseBoolean(autoScan, out parsed))
                    {
                        result.AutoScanBeforeConfirm = parsed;
                    }
                }
                LoadCustomProfiles(values, result);
                return result;
            }
            catch (Exception)
            {
                return new AppConfig();
            }
        }

        /// <summary>
        /// 读取自定义方案槽位；名称或分享码无效时静默跳过，绝不抛出异常。
        /// </summary>
        /// <param name="values">已解析的 INI 键值。</param>
        /// <param name="result">目标应用设置。</param>
        private static void LoadCustomProfiles(
            Dictionary<string, string> values, AppConfig result)
        {
            string countText;
            if (!values.TryGetValue("custom_profile_count", out countText))
            {
                return;
            }
            int count;
            if (!int.TryParse(countText, NumberStyles.Integer,
                CultureInfo.InvariantCulture, out count))
            {
                return;
            }
            if (count <= 0)
            {
                return;
            }
            if (count > SavedProfileSlot.MaxProfiles)
            {
                count = SavedProfileSlot.MaxProfiles;
            }
            for (int index = 0; index < count; index++)
            {
                string prefix = "custom_profile_"
                    + index.ToString(CultureInfo.InvariantCulture) + "_";
                string name;
                string shareCode;
                if (!values.TryGetValue(prefix + "name", out name)
                    || !values.TryGetValue(prefix + "code", out shareCode))
                {
                    continue;
                }
                string safeName = SavedProfileSlot.SanitizeName(name);
                string safeCode = SavedProfileSlot.SanitizeShareCode(shareCode);
                if (safeName.Length == 0 || safeCode.Length == 0)
                {
                    continue;
                }
                try
                {
                    // 只有能通过 GOHFT1/GOHFT2 校验的分享码才进入内存模型。
                    Presets.DecodeShareCode(safeCode);
                }
                catch (Exception)
                {
                    continue;
                }
                string savedAtText;
                if (!values.TryGetValue(prefix + "saved_at", out savedAtText))
                {
                    savedAtText = string.Empty;
                }
                SavedProfileSlot slot = new SavedProfileSlot(
                    safeName, safeCode, ParseSavedAt(savedAtText));
                result.CustomProfiles.Add(slot);
            }
        }

        /// <summary>把 ISO 8601 文本解析为 UTC 时间；失败时回退 DateTime.MinValue。</summary>
        /// <param name="text">保存时间文本。</param>
        /// <returns>UTC 时间。</returns>
        private static DateTime ParseSavedAt(string text)
        {
            DateTime parsed;
            if (DateTime.TryParse(text, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out parsed))
            {
                return parsed;
            }
            return DateTime.MinValue;
        }

        /// <summary>
        /// 原子保存配置；任何异常都返回 false，绝不向调用方抛出。
        /// </summary>
        /// <param name="config">待保存设置。</param>
        /// <returns>保存成功时返回 true。</returns>
        public bool Save(AppConfig config)
        {
            if (config == null)
            {
                return false;
            }
            try
            {
                string parent = Path.GetDirectoryName(_configPath);
                if (string.IsNullOrEmpty(parent))
                {
                    return false;
                }
                Directory.CreateDirectory(parent);
                string language = Localization.NormalizeLanguage(config.Language);
                StringBuilder text = new StringBuilder();
                // 注释头跟随产品版本，避免升级后配置来源难以辨认。
                text.Append("; GOH FrameTune ");
                text.Append(Product.AppVersion);
                text.Append(" settings\n");
                text.Append('[');
                text.Append(SectionName);
                text.Append("]\n");
                text.Append("game_dir=");
                text.Append(SanitizeSingleLine(config.GameDir));
                text.Append('\n');
                text.Append("install_to_game_mods=");
                text.Append(config.InstallToGameMods ? "true" : "false");
                text.Append('\n');
                text.Append("output_dir=");
                text.Append(SanitizeSingleLine(config.OutputDir));
                text.Append('\n');
                text.Append("language=");
                text.Append(language);
                text.Append('\n');
                text.Append("theme=");
                text.Append(AppConfig.NormalizeTheme(config.Theme));
                text.Append('\n');
                text.Append("auto_scan_before_confirm=");
                text.Append(config.AutoScanBeforeConfirm ? "true" : "false");
                text.Append('\n');
                StringBuilder profiles = new StringBuilder();
                int profileCount = 0;
                if (config.CustomProfiles != null)
                {
                    for (int index = 0;
                        index < config.CustomProfiles.Count
                            && profileCount < SavedProfileSlot.MaxProfiles;
                        index++)
                    {
                        SavedProfileSlot slot = config.CustomProfiles[index];
                        if (slot == null)
                        {
                            continue;
                        }
                        string name = SavedProfileSlot.SanitizeName(slot.Name);
                        string shareCode =
                            SavedProfileSlot.SanitizeShareCode(slot.ShareCode);
                        if (name.Length == 0 || shareCode.Length == 0)
                        {
                            continue;
                        }
                        profiles.Append("custom_profile_");
                        profiles.Append(profileCount.ToString(CultureInfo.InvariantCulture));
                        profiles.Append("_name=");
                        profiles.Append(name);
                        profiles.Append('\n');
                        profiles.Append("custom_profile_");
                        profiles.Append(profileCount.ToString(CultureInfo.InvariantCulture));
                        profiles.Append("_code=");
                        profiles.Append(shareCode);
                        profiles.Append('\n');
                        profiles.Append("custom_profile_");
                        profiles.Append(profileCount.ToString(CultureInfo.InvariantCulture));
                        profiles.Append("_saved_at=");
                        profiles.Append(slot.SavedAtUtc.ToString(
                            "o", CultureInfo.InvariantCulture));
                        profiles.Append('\n');
                        profileCount++;
                    }
                }
                text.Append("custom_profile_count=");
                text.Append(profileCount.ToString(CultureInfo.InvariantCulture));
                text.Append('\n');
                text.Append(profiles.ToString());
                ManifestService.WriteTextAtomic(_configPath, text.ToString());
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Save 的显式尝试式别名。</summary>
        /// <param name="config">待保存设置。</param>
        /// <returns>保存成功时返回 true。</returns>
        public bool TrySave(AppConfig config)
        {
            return Save(config);
        }

        /// <summary>把多行文本压平为单行，避免破坏 INI 结构。</summary>
        /// <param name="value">原始文本。</param>
        /// <returns>单行文本。</returns>
        private static string SanitizeSingleLine(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }
            return value.Replace("\r", " ").Replace("\n", " ").Trim();
        }

        /// <summary>使用严格 UTF-8 解码；BOM 由调用方按需剥离。</summary>
        /// <param name="raw">原始字节。</param>
        /// <returns>解码文本。</returns>
        private static string DecodeUtf8(byte[] raw)
        {
            UTF8Encoding encoding = new UTF8Encoding(false, true);
            return encoding.GetString(raw);
        }

        /// <summary>解析 true/false、1/0、yes/no 等常见布尔文本。</summary>
        /// <param name="text">原始文本。</param>
        /// <param name="value">输出布尔值。</param>
        /// <returns>解析成功时返回 true。</returns>
        private static bool TryParseBoolean(string text, out bool value)
        {
            value = false;
            if (text == null)
            {
                return false;
            }
            string normalized = text.Trim().ToLowerInvariant();
            if (normalized == "true" || normalized == "1"
                || normalized == "yes" || normalized == "on")
            {
                value = true;
                return true;
            }
            if (normalized == "false" || normalized == "0"
                || normalized == "no" || normalized == "off")
            {
                value = false;
                return true;
            }
            return false;
        }
    }
}
