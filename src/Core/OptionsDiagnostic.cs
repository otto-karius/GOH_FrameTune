using System;
using System.Collections.Generic;
using System.IO;

namespace GohFrameTune.Core
{
    /// <summary>画质瓶颈体检分级；Good 表示安全，Medium 表示中等开销，High 表示高开销。</summary>
    public enum DiagnosticSeverity
    {
        /// <summary>安全或已关闭。</summary>
        Good,

        /// <summary>中等开销，建议按需调整。</summary>
        Medium,

        /// <summary>高开销，通常应优先降低。</summary>
        High
    }

    /// <summary>一条只读画质诊断结果，同时提供本地化键与中英双语建议。</summary>
    public sealed class OptionsDiagnosticItem
    {
        /// <summary>创建空诊断项。</summary>
        public OptionsDiagnosticItem()
        {
            Key = string.Empty;
            CurrentValue = string.Empty;
            Severity = DiagnosticSeverity.Good;
            TitleKey = string.Empty;
            AdviceKey = string.Empty;
            RecommendationZh = string.Empty;
            RecommendationEn = string.Empty;
        }

        /// <summary>options.set 中的原始键名，例如 antialiasing。</summary>
        public string Key { get; set; }

        /// <summary>当前值；裸开关块为 on 或 off。</summary>
        public string CurrentValue { get; set; }

        /// <summary>瓶颈分级。</summary>
        public DiagnosticSeverity Severity { get; set; }

        /// <summary>标题的 Localization 键。</summary>
        public string TitleKey { get; set; }

        /// <summary>建议的 Localization 键。</summary>
        public string AdviceKey { get; set; }

        /// <summary>简体中文建议，便于 CLI 或日志直接输出。</summary>
        public string RecommendationZh { get; set; }

        /// <summary>英文建议，便于 CLI 或日志直接输出。</summary>
        public string RecommendationEn { get; set; }
    }

    /// <summary>一次只读 options.set 体检的完整结果。</summary>
    public sealed class OptionsDiagnosticReport
    {
        /// <summary>创建空报告。</summary>
        public OptionsDiagnosticReport()
        {
            SourcePath = string.Empty;
            ProfileName = string.Empty;
            Adapter = string.Empty;
            ResolutionText = string.Empty;
            WindowMode = string.Empty;
            ErrorMessage = string.Empty;
            Items = new List<OptionsDiagnosticItem>();
        }

        /// <summary>是否成功解析到 options/video 节点。</summary>
        public bool Found { get; set; }

        /// <summary>实际读取的 options.set 绝对路径。</summary>
        public string SourcePath { get; set; }

        /// <summary>Profile 目录名。</summary>
        public string ProfileName { get; set; }

        /// <summary>显卡名称。</summary>
        public string Adapter { get; set; }

        /// <summary>自定义分辨率或窗口模式文本。</summary>
        public string ResolutionText { get; set; }

        /// <summary>窗口模式。</summary>
        public string WindowMode { get; set; }

        /// <summary>高开销项数量。</summary>
        public int HighCount { get; set; }

        /// <summary>中等开销项数量。</summary>
        public int MediumCount { get; set; }

        /// <summary>安全项数量。</summary>
        public int GoodCount { get; set; }

        /// <summary>读取或解析失败时的中文错误；成功时为空。</summary>
        public string ErrorMessage { get; set; }

        /// <summary>诊断项列表，按固定诊断顺序排列。</summary>
        public List<OptionsDiagnosticItem> Items { get; set; }
    }

    /// <summary>
    /// 严格只读的本机 options.set 画质瓶颈体检。
    /// 本文件只使用 FileMode.Open + FileAccess.Read + FileShare.ReadWrite 打开配置，
    /// 不包含任何写盘、创建目录、删除或移动文件的 API。
    /// </summary>
    public static class OptionsDiagnostic
    {
        private const long MaxOptionsBytes = 8L * 1024L * 1024L;

        /// <summary>使用默认 Document\my games\gates of hell\profiles 扫描最新 Profile。</summary>
        /// <returns>始终可用的体检报告。</returns>
        public static OptionsDiagnosticReport Scan()
        {
            return ScanDefault();
        }

        /// <summary>
        /// 扫描默认 profiles 目录，按 LastWriteTimeUtc 降序选择最新的 options.set。
        /// </summary>
        /// <returns>始终可用的体检报告。</returns>
        public static OptionsDiagnosticReport ScanDefault()
        {
            string profilesDirectory;
            try
            {
                profilesDirectory = DefaultProfilesDirectory();
            }
            catch (Exception ex)
            {
                OptionsDiagnosticReport failed = NewReport();
                failed.ErrorMessage = "无法定位默认 profiles 目录：" + ex.Message;
                return failed;
            }
            return ScanProfilesDirectory(profilesDirectory);
        }

        /// <summary>
        /// 扫描指定 profiles 目录，按 LastWriteTimeUtc 降序选择最新的 options.set。
        /// </summary>
        /// <param name="profilesDirectory">profiles 目录；允许测试注入临时目录。</param>
        /// <returns>始终可用的体检报告。</returns>
        public static OptionsDiagnosticReport ScanProfilesDirectory(
            string profilesDirectory)
        {
            OptionsDiagnosticReport report = NewReport();
            if (string.IsNullOrEmpty(profilesDirectory))
            {
                report.ErrorMessage = "profiles 目录不能为空";
                return report;
            }
            string root;
            try
            {
                root = Path.GetFullPath(profilesDirectory);
            }
            catch (Exception ex)
            {
                report.ErrorMessage = "profiles 目录不合法：" + ex.Message;
                return report;
            }
            try
            {
                if (!Directory.Exists(root))
                {
                    report.ErrorMessage = "未找到 profiles 目录：" + root;
                    return report;
                }
                string[] directories = Directory.GetDirectories(root);
                string bestPath = null;
                DateTime bestStamp = DateTime.MinValue;
                for (int index = 0; index < directories.Length; index++)
                {
                    string candidate = Path.Combine(directories[index], "options.set");
                    if (!File.Exists(candidate))
                    {
                        continue;
                    }
                    DateTime stamp;
                    try
                    {
                        stamp = File.GetLastWriteTimeUtc(candidate);
                    }
                    catch (Exception)
                    {
                        continue;
                    }
                    if (bestPath == null || stamp > bestStamp)
                    {
                        bestPath = candidate;
                        bestStamp = stamp;
                    }
                }
                if (bestPath == null)
                {
                    report.ErrorMessage = "profiles 目录下没有可读的 options.set：" + root;
                    return report;
                }
                return ScanFile(bestPath);
            }
            catch (Exception ex)
            {
                report.ErrorMessage = "扫描 profiles 目录失败：" + ex.Message;
                return report;
            }
        }

        /// <summary>
        /// 从显式 options.set 文件路径读取并体检；所有异常都收敛到 ErrorMessage。
        /// </summary>
        /// <param name="optionsPath">options.set 文件路径。</param>
        /// <returns>始终可用的体检报告。</returns>
        public static OptionsDiagnosticReport ScanFile(string optionsPath)
        {
            OptionsDiagnosticReport report = NewReport();
            if (string.IsNullOrEmpty(optionsPath))
            {
                report.ErrorMessage = "options.set 路径不能为空";
                return report;
            }
            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(optionsPath);
            }
            catch (Exception ex)
            {
                report.ErrorMessage = "options.set 路径不合法：" + ex.Message;
                return report;
            }
            report.SourcePath = fullPath;
            report.ProfileName = GetProfileName(fullPath);
            try
            {
                if (!File.Exists(fullPath))
                {
                    report.ErrorMessage = "options.set 不存在：" + fullPath;
                    return report;
                }
                byte[] raw = ReadAllBytesReadOnly(fullPath);
                if (raw.Length == 0)
                {
                    report.ErrorMessage = "options.set 为空：" + fullPath;
                    return report;
                }
                string text = DecodeOptionsText(raw);
                GemNode root = GemParser.Parse(text);
                GemNode video = FindVideoNode(root);
                if (video == null)
                {
                    report.ErrorMessage = "options.set 中未找到 options/video 节点";
                    return report;
                }
                FillMeta(video, report);
                FillItems(video, report);
                report.Found = true;
                return report;
            }
            catch (GemSyntaxException ex)
            {
                report.ErrorMessage = "options.set 解析失败：" + ex.Message;
                return report;
            }
            catch (Exception ex)
            {
                report.ErrorMessage = "读取 options.set 失败：" + ex.Message;
                return report;
            }
        }

        /// <summary>返回默认的 Document\my games\gates of hell\profiles 目录。</summary>
        /// <returns>默认 profiles 目录绝对路径。</returns>
        public static string DefaultProfilesDirectory()
        {
            string documents = Environment.GetFolderPath(
                Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrEmpty(documents))
            {
                string userProfile = Environment.GetFolderPath(
                    Environment.SpecialFolder.UserProfile);
                if (string.IsNullOrEmpty(userProfile))
                {
                    throw new InvalidOperationException("无法定位当前用户 Documents 目录");
                }
                documents = Path.Combine(userProfile, "Documents");
            }
            return Path.Combine(
                documents, "my games", "gates of hell", "profiles");
        }

        /// <summary>
        /// 仅以只读共享方式读取整个文件，绝不创建、截断或写入 options.set。
        /// </summary>
        /// <param name="path">文件绝对路径。</param>
        /// <returns>原始字节。</returns>
        private static byte[] ReadAllBytesReadOnly(string path)
        {
            using (FileStream stream = new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                long length = stream.Length;
                if (length <= 0)
                {
                    return new byte[0];
                }
                if (length > MaxOptionsBytes)
                {
                    throw new IOException("options.set 超过 8 MB 只读体检上限");
                }
                byte[] buffer = new byte[(int)length];
                int offset = 0;
                while (offset < buffer.Length)
                {
                    int read = stream.Read(buffer, offset, buffer.Length - offset);
                    if (read <= 0)
                    {
                        break;
                    }
                    offset += read;
                }
                if (offset != buffer.Length)
                {
                    Array.Resize(ref buffer, offset);
                }
                return buffer;
            }
        }

        /// <summary>剥离可选 UTF-8 BOM 后交给 GemParser 做严格 UTF-8 解码。</summary>
        /// <param name="raw">原始字节。</param>
        /// <returns>options.set 文本。</returns>
        private static string DecodeOptionsText(byte[] raw)
        {
            if (raw.Length >= 3 && raw[0] == 0xEF
                && raw[1] == 0xBB && raw[2] == 0xBF)
            {
                byte[] withoutBom = new byte[raw.Length - 3];
                Buffer.BlockCopy(raw, 3, withoutBom, 0, withoutBom.Length);
                return GemParser.DecodeUtf8(withoutBom);
            }
            return GemParser.DecodeUtf8(raw);
        }

        /// <summary>定位 {options {video ...}}；缺失时返回 null。</summary>
        /// <param name="root">GEM 根节点。</param>
        /// <returns>video 节点。</returns>
        private static GemNode FindVideoNode(GemNode root)
        {
            GemNode options = root.Child("options");
            if (options != null)
            {
                GemNode nested = options.Child("video");
                if (nested != null)
                {
                    return nested;
                }
            }
            GemNode direct = root.Child("video");
            if (direct != null)
            {
                return direct;
            }
            foreach (GemNode node in root.Walk())
            {
                if (string.Equals(node.Key, "video", StringComparison.Ordinal))
                {
                    return node;
                }
            }
            return null;
        }

        /// <summary>把 video 的直接子节点放入忽略大小写的查找表。</summary>
        /// <param name="video">video 节点。</param>
        /// <returns>键到节点的映射。</returns>
        private static Dictionary<string, GemNode> BuildVideoMap(GemNode video)
        {
            Dictionary<string, GemNode> map =
                new Dictionary<string, GemNode>(StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < video.Children.Count; index++)
            {
                GemNode child = video.Children[index];
                if (!string.IsNullOrEmpty(child.Key) && !map.ContainsKey(child.Key))
                {
                    map.Add(child.Key, child);
                }
            }
            return map;
        }

        /// <summary>填入显卡、分辨率与窗口模式。</summary>
        /// <param name="video">video 节点。</param>
        /// <param name="report">目标报告。</param>
        private static void FillMeta(GemNode video, OptionsDiagnosticReport report)
        {
            Dictionary<string, GemNode> map = BuildVideoMap(video);
            report.Adapter = ReadValue(map, "adapter");
            report.WindowMode = ReadValue(map, "window_mode");
            GemNode resolution;
            if (map.TryGetValue("resolution", out resolution))
            {
                string custom = ReadChildValue(resolution, "custom_mode");
                string mode = ReadChildValue(resolution, "mode");
                if (custom.Length > 0)
                {
                    report.ResolutionText = custom;
                }
                else if (mode.Length > 0)
                {
                    report.ResolutionText = mode;
                }
                else
                {
                    string direct = NodeValue(resolution);
                    if (!string.Equals(direct, "on", StringComparison.Ordinal))
                    {
                        report.ResolutionText = direct;
                    }
                }
            }
        }

        /// <summary>按固定顺序评估 14 个重点画质项；缺失项安全跳过。</summary>
        /// <param name="video">video 节点。</param>
        /// <param name="report">目标报告。</param>
        private static void FillItems(GemNode video, OptionsDiagnosticReport report)
        {
            Dictionary<string, GemNode> map = BuildVideoMap(video);

            string antialiasing = ReadValue(map, "antialiasing");
            if (antialiasing != null)
            {
                string value = NormalizeValue(antialiasing);
                DiagnosticSeverity severity;
                if (IsOff(value))
                {
                    severity = DiagnosticSeverity.Good;
                }
                else if (value == "8x" || value == "4x"
                    || value == "8" || value == "4")
                {
                    severity = DiagnosticSeverity.High;
                }
                else if (value == "2x" || value == "2" || value == "on"
                    || value == "true" || value == "1")
                {
                    severity = DiagnosticSeverity.Medium;
                }
                else
                {
                    severity = DiagnosticSeverity.Medium;
                }
                AddItem(report, "antialiasing", antialiasing, severity,
                    "diag.item.antialiasing.title", "diag.item.antialiasing.advice");
            }

            string ssao = ReadValue(map, "_ssao");
            if (ssao != null)
            {
                string value = NormalizeValue(ssao);
                DiagnosticSeverity severity;
                if (IsOff(value))
                {
                    severity = DiagnosticSeverity.Good;
                }
                else if (value == "high" || value == "ultra")
                {
                    severity = DiagnosticSeverity.High;
                }
                else if (value == "medium" || value == "low")
                {
                    severity = DiagnosticSeverity.Medium;
                }
                else
                {
                    severity = DiagnosticSeverity.Medium;
                }
                AddItem(report, "_ssao", ssao, severity,
                    "diag.item.ssao.title", "diag.item.ssao.advice");
            }

            string water = ReadValue(map, "water_quality");
            if (water != null)
            {
                string value = NormalizeValue(water);
                DiagnosticSeverity severity;
                if (IsOff(value) || value == "low")
                {
                    severity = DiagnosticSeverity.Good;
                }
                else if (value == "high" || value == "ultra")
                {
                    severity = DiagnosticSeverity.High;
                }
                else
                {
                    severity = DiagnosticSeverity.Medium;
                }
                AddItem(report, "water_quality", water, severity,
                    "diag.item.water_quality.title", "diag.item.water_quality.advice");
            }

            string bump = ReadValue(map, "bumpType");
            if (bump != null)
            {
                string value = NormalizeValue(bump);
                DiagnosticSeverity severity;
                if (IsOff(value) || value == "none")
                {
                    severity = DiagnosticSeverity.Good;
                }
                else if (value == "parallax")
                {
                    severity = DiagnosticSeverity.High;
                }
                else if (value == "bump")
                {
                    severity = DiagnosticSeverity.Medium;
                }
                else
                {
                    severity = DiagnosticSeverity.Medium;
                }
                AddItem(report, "bumpType", bump, severity,
                    "diag.item.bump_type.title", "diag.item.bump_type.advice");
            }

            string shadow = ReadValue(map, "shadow");
            if (shadow != null)
            {
                string value = NormalizeValue(shadow);
                DiagnosticSeverity severity;
                if (IsOff(value) || value == "low")
                {
                    severity = DiagnosticSeverity.Good;
                }
                else if (value == "ultra" || value == "high")
                {
                    severity = DiagnosticSeverity.High;
                }
                else
                {
                    severity = DiagnosticSeverity.Medium;
                }
                AddItem(report, "shadow", shadow, severity,
                    "diag.item.shadow.title", "diag.item.shadow.advice");
            }

            AddSwitchItem(report, map, "rim_light", "diag.item.rim_light.title",
                "diag.item.rim_light.advice", DiagnosticSeverity.Medium);

            AddSwitchItem(report, map, "specular", "diag.item.specular.title",
                "diag.item.specular.advice", DiagnosticSeverity.Medium);

            AddPostItem(report, map, "dof", "diag.item.dof.title",
                "diag.item.dof.advice", false);

            AddPostItem(report, map, "glow", "diag.item.glow.title",
                "diag.item.glow.advice", false);

            AddPostItem(report, map, "grass", "diag.item.grass.title",
                "diag.item.grass.advice", true);

            string vsync = ReadValue(map, "vertical_sync");
            if (vsync != null)
            {
                string value = NormalizeValue(vsync);
                DiagnosticSeverity severity = IsOff(value)
                    ? DiagnosticSeverity.Good : DiagnosticSeverity.Medium;
                AddItem(report, "vertical_sync", vsync, severity,
                    "diag.item.vertical_sync.title",
                    "diag.item.vertical_sync.advice");
            }

            string detail = ReadValue(map, "detail");
            if (detail != null)
            {
                string value = NormalizeValue(detail);
                DiagnosticSeverity severity;
                if (IsOff(value) || value == "low")
                {
                    severity = DiagnosticSeverity.Good;
                }
                else if (value == "high" || value == "ultra"
                    || value == "detail_above_medium")
                {
                    severity = DiagnosticSeverity.High;
                }
                else
                {
                    severity = DiagnosticSeverity.Medium;
                }
                AddItem(report, "detail", detail, severity,
                    "diag.item.detail.title", "diag.item.detail.advice");
            }

            AddQualityItem(report, map, "model_quality",
                "diag.item.model_quality.title", "diag.item.model_quality.advice");

            AddQualityItem(report, map, "fx_quality",
                "diag.item.fx_quality.title", "diag.item.fx_quality.advice");
        }

        /// <summary>添加裸开关诊断项：存在且无值即视为开启。</summary>
        /// <param name="report">目标报告。</param>
        /// <param name="map">video 子节点映射。</param>
        /// <param name="key">原始键名。</param>
        /// <param name="titleKey">标题键。</param>
        /// <param name="adviceKey">建议键。</param>
        /// <param name="onSeverity">开启时的分级。</param>
        private static void AddSwitchItem(
            OptionsDiagnosticReport report,
            Dictionary<string, GemNode> map,
            string key,
            string titleKey,
            string adviceKey,
            DiagnosticSeverity onSeverity)
        {
            string raw = ReadValue(map, key);
            if (raw == null)
            {
                return;
            }
            string value = NormalizeValue(raw);
            DiagnosticSeverity severity = IsOff(value)
                ? DiagnosticSeverity.Good : onSeverity;
            AddItem(report, key, raw, severity, titleKey, adviceKey);
        }

        /// <summary>添加后处理或草地的非零诊断项。</summary>
        /// <param name="report">目标报告。</param>
        /// <param name="map">video 子节点映射。</param>
        /// <param name="key">原始键名。</param>
        /// <param name="titleKey">标题键。</param>
        /// <param name="adviceKey">建议键。</param>
        /// <param name="grassLike">true 表示草地类高开销；false 表示普通后处理。</param>
        private static void AddPostItem(
            OptionsDiagnosticReport report,
            Dictionary<string, GemNode> map,
            string key,
            string titleKey,
            string adviceKey,
            bool grassLike)
        {
            string raw = ReadValue(map, key);
            if (raw == null)
            {
                return;
            }
            string value = NormalizeValue(raw);
            DiagnosticSeverity severity = DiagnosticSeverity.Good;
            if (!IsOff(value))
            {
                if (value == "low")
                {
                    severity = DiagnosticSeverity.Medium;
                }
                else
                {
                    severity = grassLike
                        ? DiagnosticSeverity.High : DiagnosticSeverity.Medium;
                }
            }
            AddItem(report, key, raw, severity, titleKey, adviceKey);
        }

        /// <summary>添加 high/medium/low 三档质量诊断项。</summary>
        /// <param name="report">目标报告。</param>
        /// <param name="map">video 子节点映射。</param>
        /// <param name="key">原始键名。</param>
        /// <param name="titleKey">标题键。</param>
        /// <param name="adviceKey">建议键。</param>
        private static void AddQualityItem(
            OptionsDiagnosticReport report,
            Dictionary<string, GemNode> map,
            string key,
            string titleKey,
            string adviceKey)
        {
            string raw = ReadValue(map, key);
            if (raw == null)
            {
                return;
            }
            string value = NormalizeValue(raw);
            DiagnosticSeverity severity;
            if (IsOff(value) || value == "low")
            {
                severity = DiagnosticSeverity.Good;
            }
            else if (value == "high" || value == "ultra")
            {
                severity = DiagnosticSeverity.High;
            }
            else
            {
                severity = DiagnosticSeverity.Medium;
            }
            AddItem(report, key, raw, severity, titleKey, adviceKey);
        }

        /// <summary>创建诊断项并累计分级计数。</summary>
        /// <param name="report">目标报告。</param>
        /// <param name="key">原始键名。</param>
        /// <param name="rawValue">原始值。</param>
        /// <param name="severity">分级。</param>
        /// <param name="titleKey">标题键。</param>
        /// <param name="adviceKey">建议键。</param>
        private static void AddItem(
            OptionsDiagnosticReport report,
            string key,
            string rawValue,
            DiagnosticSeverity severity,
            string titleKey,
            string adviceKey)
        {
            OptionsDiagnosticItem item = new OptionsDiagnosticItem();
            item.Key = key;
            item.CurrentValue = rawValue;
            item.Severity = severity;
            item.TitleKey = titleKey;
            item.AdviceKey = adviceKey;
            item.RecommendationZh = Localization.Get("zh-CN", adviceKey);
            item.RecommendationEn = Localization.Get("en-US", adviceKey);
            report.Items.Add(item);
            if (severity == DiagnosticSeverity.High)
            {
                report.HighCount++;
            }
            else if (severity == DiagnosticSeverity.Medium)
            {
                report.MediumCount++;
            }
            else
            {
                report.GoodCount++;
            }
        }

        /// <summary>读取 video 直接子节点的值；缺失时返回 null。</summary>
        /// <param name="map">video 子节点映射。</param>
        /// <param name="key">键名。</param>
        /// <returns>原始值；缺失时为 null。</returns>
        private static string ReadValue(Dictionary<string, GemNode> map, string key)
        {
            GemNode node;
            if (!map.TryGetValue(key, out node))
            {
                return null;
            }
            return NodeValue(node);
        }

        /// <summary>读取嵌套节点的首个值；缺失或为块时返回空字符串。</summary>
        /// <param name="parent">父节点。</param>
        /// <param name="key">子节点键。</param>
        /// <returns>值文本；缺失时为空字符串。</returns>
        private static string ReadChildValue(GemNode parent, string key)
        {
            if (parent == null)
            {
                return string.Empty;
            }
            GemNode child = parent.Child(key);
            if (child == null)
            {
                return string.Empty;
            }
            string value = NodeValue(child);
            return string.Equals(value, "on", StringComparison.Ordinal)
                ? string.Empty : value;
        }

        /// <summary>
        /// 把节点转为值文本：无值裸开关块返回 on，否则返回首个原子/字符串 token。
        /// </summary>
        /// <param name="node">目标节点。</param>
        /// <returns>值文本。</returns>
        private static string NodeValue(GemNode node)
        {
            if (node == null)
            {
                return string.Empty;
            }
            for (int index = 0; index < node.Args.Count; index++)
            {
                GemToken token = node.Args[index];
                if (string.Equals(token.Kind, "atom", StringComparison.Ordinal)
                    || string.Equals(token.Kind, "string", StringComparison.Ordinal))
                {
                    return GemParser.Unquote(token);
                }
            }
            return "on";
        }

        /// <summary>把值规范为小写并去除首尾空白。</summary>
        /// <param name="value">原始值。</param>
        /// <returns>规范化值。</returns>
        private static string NormalizeValue(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }
            return value.Trim().ToLowerInvariant();
        }

        /// <summary>判断值是否代表关闭。</summary>
        /// <param name="value">已规范化值。</param>
        /// <returns>关闭时返回 true。</returns>
        private static bool IsOff(string value)
        {
            return string.Equals(value, "0", StringComparison.Ordinal)
                || string.Equals(value, "off", StringComparison.Ordinal)
                || string.Equals(value, "false", StringComparison.Ordinal)
                || string.Equals(value, "none", StringComparison.Ordinal)
                || string.Equals(value, "disabled", StringComparison.Ordinal)
                || string.Equals(value, "no", StringComparison.Ordinal);
        }

        /// <summary>返回 Profile 目录名。</summary>
        /// <param name="optionsPath">options.set 绝对路径。</param>
        /// <returns>目录名；无法判断时为空字符串。</returns>
        private static string GetProfileName(string optionsPath)
        {
            try
            {
                string directory = Path.GetDirectoryName(optionsPath);
                if (string.IsNullOrEmpty(directory))
                {
                    return string.Empty;
                }
                return Path.GetFileName(directory);
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>创建带空列表的报告。</summary>
        /// <returns>新报告。</returns>
        private static OptionsDiagnosticReport NewReport()
        {
            return new OptionsDiagnosticReport();
        }
    }
}
