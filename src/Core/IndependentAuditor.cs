using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using GohFrameTune.Core.Patchers;

namespace GohFrameTune.Core
{
    /// <summary>
    /// 保存一次独立读盘审计的结果、错误、警告与已检查文件数。
    /// </summary>
    public sealed class AuditReport
    {
        /// <summary>创建空的审计报告。</summary>
        public AuditReport()
            : this(string.Empty)
        {
        }

        /// <summary>创建空的审计报告。</summary>
        /// <param name="modDirectory">被审计的模组根目录。</param>
        public AuditReport(string modDirectory)
        {
            ModDirectory = modDirectory;
            Errors = new List<string>();
            Warnings = new List<string>();
            TreeSha256 = string.Empty;
        }

        /// <summary>被审计的模组根目录绝对路径。</summary>
        public string ModDirectory { get; private set; }

        /// <summary>ModDirectory 的短名同义属性。</summary>
        public string ModDir
        {
            get { return ModDirectory; }
        }

        /// <summary>全部硬失败项；为空表示审计通过。</summary>
        public List<string> Errors { get; private set; }

        /// <summary>非致命提示，例如无法取得可选的原版对照。</summary>
        public List<string> Warnings { get; private set; }

        /// <summary>实际检查的普通文件数量（含 mod.info 与归属清单）。</summary>
        public int CheckedFiles { get; set; }

        /// <summary>重算得到的内容树聚合 SHA-256；无法计算时为空字符串。</summary>
        public string TreeSha256 { get; set; }

        /// <summary>内容树中的文件数（不含归属清单自身）。</summary>
        public int FileCount { get; set; }

        /// <summary>全部硬断言均无失败项时返回 true。</summary>
        public bool Passed
        {
            get { return Errors.Count == 0; }
        }
    }

    /// <summary>
    /// 不依赖补丁器写入逻辑的独立静态与语义红线审计器。
    /// </summary>
    public static class IndependentAuditor
    {
        private const string Marker = "fps_thin_checked";

        private static readonly Regex GenericVegetationSelector = new Regex(
            "^(?:[ \\t]*)\\{\"(?:stone|rock|cliff|snow)(?:\\s|\"|\\{)",
            RegexOptions.Multiline | RegexOptions.CultureInvariant);

        private static readonly Regex DoubleDelay = new Regex(
            "\\{delay[ \\t]+([-+]?(?:\\d+(?:\\.\\d*)?|\\.\\d+))"
            + "[ \\t]+([-+]?(?:\\d+(?:\\.\\d*)?|\\.\\d+))(?=[\\s{])",
            RegexOptions.CultureInvariant);

        private static readonly HashSet<string> VegetationWhitelist =
            BuildVegetationWhitelist();

        /// <summary>构造六个白名单植被实体的集合。</summary>
        /// <returns>小写实体名集合。</returns>
        private static HashSet<string> BuildVegetationWhitelist()
        {
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            names.Add("tree");
            names.Add("bush");
            names.Add("mossy_rock2d");
            names.Add("mossy_rock2e");
            names.Add("rocks_small");
            names.Add("rocks_small_spread");
            return names;
        }

        /// <summary>登记一个硬失败项，格式固定为 code: message [path]。</summary>
        /// <param name="report">审计报告。</param>
        /// <param name="code">稳定错误代码。</param>
        /// <param name="message">中文错误说明。</param>
        /// <param name="path">可选的相对路径。</param>
        private static void Fail(
            AuditReport report, string code, string message, string path)
        {
            report.Errors.Add(FormatFinding(code, message, path));
        }

        /// <summary>登记一个非致命警告。</summary>
        /// <param name="report">审计报告。</param>
        /// <param name="code">稳定警告代码。</param>
        /// <param name="message">中文警告说明。</param>
        /// <param name="path">可选的相对路径。</param>
        private static void Warn(
            AuditReport report, string code, string message, string path)
        {
            report.Warnings.Add(FormatFinding(code, message, path));
        }

        /// <summary>把代码、说明与路径格式化为可定位文本。</summary>
        /// <param name="code">稳定代码。</param>
        /// <param name="message">说明。</param>
        /// <param name="path">可选路径。</param>
        /// <returns>单行审计文本。</returns>
        private static string FormatFinding(string code, string message, string path)
        {
            string suffix = string.IsNullOrEmpty(path) ? string.Empty : " [" + path + "]";
            return code + ": " + message + suffix;
        }

        /// <summary>
        /// 独立读取模组目录；缺少原版 PAK 时仍执行全部静态与无参考语义检查。
        /// </summary>
        /// <param name="modDir">模组根目录。</param>
        /// <returns>完整审计报告。</returns>
        public static AuditReport AuditDirectory(string modDir)
        {
            return AuditDirectory(modDir, null);
        }

        /// <summary>
        /// 独立读取模组目录并执行静态、哈希与语义硬断言。
        /// </summary>
        /// <param name="modDir">模组根目录。</param>
        /// <param name="reader">只读原版 gamelogic.pak 读取器；可为 null。</param>
        /// <returns>完整审计报告。</returns>
        public static AuditReport AuditDirectory(string modDir, PakReader reader)
        {
            if (string.IsNullOrEmpty(modDir))
            {
                AuditReport empty = new AuditReport(string.Empty);
                empty.Errors.Add("mod_directory: 模组目录不能为空");
                return empty;
            }
            string root;
            try
            {
                root = Path.GetFullPath(modDir);
            }
            catch (Exception ex)
            {
                AuditReport invalid = new AuditReport(modDir);
                invalid.Errors.Add("mod_directory: 模组目录不合法：" + ex.Message);
                return invalid;
            }
            AuditReport report = new AuditReport(root);
            if (!Directory.Exists(root))
            {
                Fail(report, "mod_directory", "模组目录不存在", string.Empty);
                return report;
            }
            try
            {
                if (ManifestService.IsReparsePoint(root))
                {
                    Fail(report, "mod_directory_link", "模组目录不得是链接或重解析点",
                        string.Empty);
                    return report;
                }
            }
            catch (IOException ex)
            {
                Fail(report, "mod_directory", ex.Message, string.Empty);
                return report;
            }

            AuditModInfo(root, report);
            AuditManifest(root, report);
            CheckLinks(root, root, report);
            CheckForbiddenDirectories(root, report);

            TreeHashSnapshot snapshot = null;
            try
            {
                snapshot = ManifestService.ComputeTree(root);
                report.TreeSha256 = snapshot.Sha256;
                report.FileCount = snapshot.FileCount;
            }
            catch (ManifestException ex)
            {
                Fail(report, "content_tree", ex.Message, string.Empty);
            }
            catch (IOException ex)
            {
                Fail(report, "content_tree", ex.Message, string.Empty);
            }
            catch (UnauthorizedAccessException ex)
            {
                Fail(report, "content_tree", ex.Message, string.Empty);
            }

            if (snapshot != null)
            {
                report.CheckedFiles = snapshot.FileCount;
                for (int index = 0; index < snapshot.Files.Count; index++)
                {
                    AuditResourceFile(root, snapshot.Files[index].Path, reader, report);
                }
                if (File.Exists(Path.Combine(root, ManifestService.ManifestFileName)))
                {
                    report.CheckedFiles++;
                }
            }
            return report;
        }

        /// <summary>检查 mod.info 的无 BOM、严格 UTF-8、GEM 语法与必需字段。</summary>
        /// <param name="root">模组根目录。</param>
        /// <param name="report">审计报告。</param>
        private static void AuditModInfo(string root, AuditReport report)
        {
            string path = Path.Combine(root, "mod.info");
            if (!File.Exists(path))
            {
                Fail(report, "mod_info_missing", "缺少 mod.info", "mod.info");
                return;
            }
            byte[] raw;
            try
            {
                raw = File.ReadAllBytes(path);
            }
            catch (IOException ex)
            {
                Fail(report, "mod_info_unreadable", ex.Message, "mod.info");
                return;
            }
            if (HasUtf8Bom(raw))
            {
                Fail(report, "mod_info_bom", "mod.info 不得包含 UTF-8 BOM", "mod.info");
            }
            GemNode tree = ParseGem(raw, "mod.info", report);
            if (tree == null)
            {
                return;
            }
            GemNode mod = tree.Child("mod");
            if (mod == null)
            {
                Fail(report, "mod_info_mod", "mod.info 缺少 {mod ...} 根块", "mod.info");
                return;
            }
            string[] required = new string[] { "name", "desc" };
            for (int index = 0; index < required.Length; index++)
            {
                GemNode field = mod.Child(required[index]);
                if (field == null || field.Args.Count == 0
                    || GemParser.Unquote(field.Args[0]).Trim().Length == 0)
                {
                    Fail(report, "mod_info_field",
                        "mod.info 缺少非空 {" + required[index] + " ...}", "mod.info");
                }
            }
        }

        /// <summary>验证归属清单结构、内容树哈希与文件数完全一致。</summary>
        /// <param name="root">模组根目录。</param>
        /// <param name="report">审计报告。</param>
        private static void AuditManifest(string root, AuditReport report)
        {
            if (!File.Exists(Path.Combine(root, ManifestService.ManifestFileName)))
            {
                Fail(report, "manifest",
                    "缺少 " + ManifestService.ManifestFileName,
                    ManifestService.ManifestFileName);
                return;
            }
            try
            {
                ManifestService.VerifyManifest(root);
            }
            catch (ManifestException ex)
            {
                Fail(report, "manifest", ex.Message,
                    ManifestService.ManifestFileName);
            }
            catch (IOException ex)
            {
                Fail(report, "manifest", ex.Message,
                    ManifestService.ManifestFileName);
            }
            catch (UnauthorizedAccessException ex)
            {
                Fail(report, "manifest", ex.Message,
                    ManifestService.ManifestFileName);
            }
        }

        /// <summary>
        /// 递归检查目录中是否存在链接或重解析点，不跟随链接内容。
        /// </summary>
        /// <param name="root">模组根目录。</param>
        /// <param name="current">当前目录。</param>
        /// <param name="report">审计报告。</param>
        private static void CheckLinks(string root, string current, AuditReport report)
        {
            string[] files;
            string[] directories;
            try
            {
                files = Directory.GetFiles(current);
                directories = Directory.GetDirectories(current);
            }
            catch (IOException ex)
            {
                Warn(report, "directory_unreadable", ex.Message,
                    RelativeOrEmpty(root, current));
                return;
            }
            for (int index = 0; index < files.Length; index++)
            {
                try
                {
                    if (ManifestService.IsReparsePoint(files[index]))
                    {
                        Fail(report, "linked_resource",
                            "resource 文件不得是链接或重解析点",
                            RelativeOrEmpty(root, files[index]));
                    }
                }
                catch (IOException ex)
                {
                    Fail(report, "linked_resource", ex.Message,
                        RelativeOrEmpty(root, files[index]));
                }
            }
            for (int index = 0; index < directories.Length; index++)
            {
                string directory = directories[index];
                bool linked;
                try
                {
                    linked = ManifestService.IsReparsePoint(directory);
                }
                catch (IOException ex)
                {
                    Fail(report, "linked_resource", ex.Message,
                        RelativeOrEmpty(root, directory));
                    continue;
                }
                if (linked)
                {
                    Fail(report, "linked_resource",
                        "resource 目录不得是链接或重解析点",
                        RelativeOrEmpty(root, directory));
                    continue;
                }
                CheckLinks(root, directory, report);
            }
        }

        /// <summary>检查禁止存在的模块 7 目录，即使目录为空也必须拦截。</summary>
        /// <param name="root">模组根目录。</param>
        /// <param name="report">审计报告。</param>
        private static void CheckForbiddenDirectories(
            string root, AuditReport report)
        {
            string entityFx = Path.Combine(root, "resource", "entity", "fx");
            if (Directory.Exists(entityFx))
            {
                Fail(report, "entity_fx_redline",
                    "禁止存在 resource/entity/fx/ 目录", "resource/entity/fx");
            }
        }

        /// <summary>返回路径相对模组根目录的正斜杠文本；根目录返回空字符串。</summary>
        /// <param name="root">模组根目录。</param>
        /// <param name="path">文件或子目录路径。</param>
        /// <returns>相对路径。</returns>
        private static string RelativeOrEmpty(string root, string path)
        {
            try
            {
                string fullRoot = Path.GetFullPath(root).TrimEnd('\\', '/');
                string fullPath = Path.GetFullPath(path);
                if (string.Equals(fullPath, fullRoot, StringComparison.OrdinalIgnoreCase))
                {
                    return string.Empty;
                }
                string prefix = fullRoot + Path.DirectorySeparatorChar;
                if (fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return fullPath.Substring(prefix.Length).Replace('\\', '/');
                }
            }
            catch (Exception)
            {
                // 路径无法规范化时退回原文，审计仍可继续。
            }
            return path;
        }

        /// <summary>审计单个 resource 文件及其对应的语义红线。</summary>
        /// <param name="root">模组根目录。</param>
        /// <param name="relativePath">POSIX 相对路径。</param>
        /// <param name="reader">只读 PAK 读取器。</param>
        /// <param name="report">审计报告。</param>
        private static void AuditResourceFile(
            string root, string relativePath, PakReader reader, AuditReport report)
        {
            string normalized = relativePath.Replace('\\', '/');
            string lower = normalized.ToLowerInvariant();
            if (!lower.StartsWith("resource/", StringComparison.Ordinal))
            {
                return;
            }
            string sourceRelative = normalized.Substring("resource/".Length);
            string sourceLower = lower.Substring("resource/".Length);
            string entityFx = "resource/entity/fx/";
            if (lower.StartsWith(entityFx, StringComparison.Ordinal)
                || lower.IndexOf("/entity/fx/", StringComparison.Ordinal) >= 0)
            {
                Fail(report, "entity_fx_redline",
                    "禁止输出 resource/entity/fx/", normalized);
            }
            if (string.Equals(sourceLower, "set/ground.inc", StringComparison.Ordinal)
                || string.Equals(sourceLower, "set/camera.reg", StringComparison.Ordinal))
            {
                Fail(report, "forbidden_ground_camera",
                    "禁止输出 ground.inc 或 camera.reg", normalized);
            }
            if (EnvPatcher.ExcludedEnvFiles.Contains(sourceLower))
            {
                Fail(report, "excluded_environment",
                    "禁止输出非实战环境文件", normalized);
            }
            string extension = Path.GetExtension(lower);
            bool isGem = string.Equals(extension, ".set", StringComparison.Ordinal)
                || string.Equals(extension, ".inc", StringComparison.Ordinal)
                || string.Equals(extension, ".def", StringComparison.Ordinal);
            if (!isGem)
            {
                return;
            }
            byte[] raw;
            try
            {
                raw = File.ReadAllBytes(Path.Combine(
                    root, normalized.Replace('/', Path.DirectorySeparatorChar)));
            }
            catch (IOException ex)
            {
                Fail(report, "resource_unreadable", ex.Message, normalized);
                return;
            }
            GemNode tree = ParseGem(raw, normalized, report);
            if (tree == null)
            {
                return;
            }
            if (string.Equals(
                sourceLower, "set/entitymanager.set", StringComparison.Ordinal))
            {
                AuditEntityManager(tree, normalized, report);
            }
            if (string.Equals(
                sourceLower, "set/interaction_entity/skirmish.inc",
                StringComparison.Ordinal))
            {
                AuditSkirmish(raw, normalized, report);
            }
            if (string.Equals(
                sourceLower, "set/level_of_detail.inc", StringComparison.Ordinal))
            {
                AuditLod(raw, sourceRelative, normalized, reader, report);
            }
            // 四个 LOD 总览 .set 同样携带 shadowFallOffFactor，必须逐一对照原版。
            if (string.Equals(
                sourceLower, "set/level_of_detail_manual.set", StringComparison.Ordinal)
                || string.Equals(
                    sourceLower, "set/level_of_detail_zoom.set", StringComparison.Ordinal)
                || string.Equals(
                    sourceLower, "set/level_of_detail.set", StringComparison.Ordinal)
                || string.Equals(
                    sourceLower, "set/level_of_detail_scenario.set", StringComparison.Ordinal))
            {
                AuditLodSet(tree, sourceRelative, normalized, reader, report);
            }
            if (sourceLower.StartsWith("set/grass/", StringComparison.Ordinal)
                && sourceLower.EndsWith(".inc", StringComparison.Ordinal))
            {
                AuditGrass(tree, raw, sourceRelative, normalized, reader, report);
            }
            if (sourceLower.StartsWith("set/environment/", StringComparison.Ordinal)
                && sourceLower.EndsWith(".set", StringComparison.Ordinal))
            {
                AuditEnvironment(tree, sourceRelative, normalized, reader, report);
            }
        }

        /// <summary>判断字节数组是否以 UTF-8 BOM 开头。</summary>
        /// <param name="raw">原始字节。</param>
        /// <returns>带 BOM 时返回 true。</returns>
        private static bool HasUtf8Bom(byte[] raw)
        {
            return raw != null && raw.Length >= 3
                && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
        }

        /// <summary>严格解码并解析 GEM 字节，失败时登记 gem_syntax 或 gem_bom。</summary>
        /// <param name="raw">原始字节。</param>
        /// <param name="relativePath">相对路径。</param>
        /// <param name="report">审计报告。</param>
        /// <returns>AST 根节点；失败时返回 null。</returns>
        private static GemNode ParseGem(
            byte[] raw, string relativePath, AuditReport report)
        {
            if (HasUtf8Bom(raw))
            {
                Fail(report, "gem_bom", "GEM 文件不得包含 UTF-8 BOM", relativePath);
            }
            try
            {
                string text = GemParser.DecodeUtf8(raw);
                GemParser.VerifySyntax(raw);
                return GemParser.Parse(text);
            }
            catch (GemSyntaxException ex)
            {
                Fail(report, "gem_syntax", ex.Message, relativePath);
                return null;
            }
        }

        /// <summary>找出直接子节点中键与首个逻辑参数值均匹配的节点。</summary>
        /// <param name="node">父节点。</param>
        /// <param name="key">子节点键。</param>
        /// <param name="value">首个参数的不区分大小写值。</param>
        /// <returns>匹配节点；不存在时返回 null。</returns>
        private static GemNode ChildWithValue(GemNode node, string key, string value)
        {
            for (int index = 0; index < node.Children.Count; index++)
            {
                GemNode child = node.Children[index];
                if (!string.Equals(child.Key, key, StringComparison.Ordinal)
                    || child.Args.Count == 0)
                {
                    continue;
                }
                if (string.Equals(
                    GemParser.Unquote(child.Args[0]), value,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return child;
                }
            }
            return null;
        }

        /// <summary>把节点首个参数解析为有限数值。</summary>
        /// <param name="node">待解析节点。</param>
        /// <param name="value">输出数值。</param>
        /// <returns>解析成功时返回 true。</returns>
        private static bool TryNodeNumber(GemNode node, out double value)
        {
            value = 0.0;
            if (node == null || node.Args.Count == 0)
            {
                return false;
            }
            string text = GemParser.Unquote(node.Args[0]).Trim();
            if (!double.TryParse(
                text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                return false;
            }
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        /// <summary>收集节点子树中所有指定键的首参数文本。</summary>
        /// <param name="root">AST 根节点。</param>
        /// <param name="key">目标键。</param>
        /// <returns>按源码顺序排列的文本列表。</returns>
        private static List<string> CollectScalarValues(GemNode root, string key)
        {
            List<GemNode> nodes = new List<GemNode>();
            foreach (GemNode node in root.Walk())
            {
                if (string.Equals(node.Key, key, StringComparison.Ordinal))
                {
                    nodes.Add(node);
                }
            }
            nodes.Sort(delegate(GemNode left, GemNode right)
            {
                return left.Start.CompareTo(right.Start);
            });
            List<string> values = new List<string>(nodes.Count);
            for (int index = 0; index < nodes.Count; index++)
            {
                GemNode node = nodes[index];
                values.Add(node.Args.Count == 0
                    ? string.Empty : GemParser.Unquote(node.Args[0]));
            }
            return values;
        }

        /// <summary>验证 mine 组 mp 与 not mp 上限均为 9999，且实体组下界合法。</summary>
        /// <param name="tree">entitymanager 文件 AST。</param>
        /// <param name="relativePath">相对路径。</param>
        /// <param name="report">审计报告。</param>
        private static void AuditEntityManager(
            GemNode tree, string relativePath, AuditReport report)
        {
            GemNode manager = tree.Child("entitymanager");
            if (manager == null)
            {
                Fail(report, "entitymanager_root",
                    "缺少 entitymanager 根块", relativePath);
                return;
            }
            GemNode mine = ChildWithValue(manager, "group", "mine");
            if (mine == null)
            {
                Fail(report, "entitymanager_mine",
                    "entitymanager 缺少 mine 组", relativePath);
            }
            else
            {
                bool hasMp = false;
                bool hasNotMp = false;
                List<GemNode> mods = mine.ChildrenNamed("mod");
                for (int index = 0; index < mods.Count; index++)
                {
                    GemNode mod = mods[index];
                    string[] values = UnquotedArgs(mod);
                    bool isMp = values.Length == 1
                        && string.Equals(values[0], "mp", StringComparison.Ordinal);
                    bool isNotMp = values.Length == 2
                        && string.Equals(values[0], "not", StringComparison.Ordinal)
                        && string.Equals(values[1], "mp", StringComparison.Ordinal);
                    if (!isMp && !isNotMp)
                    {
                        continue;
                    }
                    hasMp |= isMp;
                    hasNotMp |= isNotMp;
                    GemNode limit = mod.Child("limit");
                    double value;
                    if (limit == null || !TryNodeNumber(limit, out value)
                        || value != 9999.0)
                    {
                        Fail(report, "entitymanager_mine_limit",
                            "mine 的 " + string.Join(" ", values) + " limit 必须为 9999",
                            relativePath);
                    }
                }
                if (!hasMp)
                {
                    Fail(report, "entitymanager_mine_mod",
                        "mine 缺少 mp limit", relativePath);
                }
                if (!hasNotMp)
                {
                    Fail(report, "entitymanager_mine_mod",
                        "mine 缺少 not mp limit", relativePath);
                }
            }
            List<GemNode> groups = manager.ChildrenNamed("group");
            for (int groupIndex = 0; groupIndex < groups.Count; groupIndex++)
            {
                foreach (GemNode node in groups[groupIndex].Walk())
                {
                    if (!string.Equals(node.Key, "limit", StringComparison.Ordinal))
                    {
                        continue;
                    }
                    double value;
                    if (!TryNodeNumber(node, out value) || value < 1.0)
                    {
                        Fail(report, "entitymanager_limit",
                            "实体组 limit 必须为不小于 1 的数值", relativePath);
                    }
                }
            }
        }

        /// <summary>返回节点的全部参数去引号文本。</summary>
        /// <param name="node">目标节点。</param>
        /// <returns>文本数组。</returns>
        private static string[] UnquotedArgs(GemNode node)
        {
            string[] values = new string[node.Args.Count];
            for (int index = 0; index < node.Args.Count; index++)
            {
                values[index] = GemParser.Unquote(node.Args[index]);
            }
            return values;
        }

        /// <summary>
        /// 验证植被追加块仅含六个白名单实体、带幂等锁且双参数延迟满足 A &gt; B &gt; 0。
        /// </summary>
        /// <param name="raw">skirmish.inc 原始字节。</param>
        /// <param name="relativePath">相对路径。</param>
        /// <param name="report">审计报告。</param>
        private static void AuditSkirmish(
            byte[] raw, string relativePath, AuditReport report)
        {
            string text;
            try
            {
                text = GemParser.DecodeUtf8(raw);
            }
            catch (GemSyntaxException ex)
            {
                Fail(report, "gem_syntax", ex.Message, relativePath);
                return;
            }
            int markedBlocks = 0;
            GemNode tree;
            try
            {
                tree = GemParser.Parse(text);
            }
            catch (GemSyntaxException ex)
            {
                Fail(report, "gem_syntax", ex.Message, relativePath);
                return;
            }
            if (GenericVegetationSelector.IsMatch(text))
            {
                Fail(report, "vegetation_selector",
                    "出现禁止的泛化石/岩石/悬崖/雪选择器", relativePath);
            }
            bool hasMarker = text.IndexOf(Marker, StringComparison.Ordinal) >= 0;
            for (Match match = DoubleDelay.Match(text);
                match.Success; match = match.NextMatch())
            {
                double first = 0.0;
                double second = 0.0;
                bool parsed = double.TryParse(
                    match.Groups[1].Value, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out first)
                    && double.TryParse(
                        match.Groups[2].Value, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out second);
                if (!parsed || !(first > second && second > 0.0))
                {
                    Fail(report, "vegetation_delay",
                        "双参数 delay 必须满足 A > B > 0，实际为 "
                        + match.Groups[1].Value + " " + match.Groups[2].Value,
                        relativePath);
                }
            }
            if (!hasMarker)
            {
                Fail(report, "vegetation_marker",
                    "缺少 fps_thin_checked 幂等锁", relativePath);
                return;
            }
            for (int index = 0; index < tree.Children.Count; index++)
            {
                GemNode node = tree.Children[index];
                if (!string.Equals(node.Kind, "brace", StringComparison.Ordinal))
                {
                    continue;
                }
                if (node.Start < 0 || node.End > text.Length || node.End <= node.Start)
                {
                    continue;
                }
                string slice = text.Substring(node.Start, node.End - node.Start);
                if (slice.IndexOf(Marker, StringComparison.Ordinal) < 0)
                {
                    continue;
                }
                markedBlocks++;
                string identifier = node.Identifier.ToLowerInvariant();
                if (!VegetationWhitelist.Contains(identifier))
                {
                    Fail(report, "vegetation_selector",
                        "植被追加块只允许六个白名单实体，实际为 " + identifier,
                        relativePath);
                }
                if (slice.IndexOf("if not tagged", StringComparison.Ordinal) < 0
                    || slice.IndexOf("tags add", StringComparison.Ordinal) < 0)
                {
                    Fail(report, "vegetation_marker",
                        "白名单植被块缺少 fps_thin_checked 幂等锁结构",
                        relativePath);
                }
            }
            if (markedBlocks == 0)
            {
                Fail(report, "vegetation_marker",
                    "fps_thin_checked 未出现在任何白名单植被块中", relativePath);
            }
        }

        /// <summary>收集顶层花括号类块的首个同名节点。</summary>
        /// <param name="root">AST 根节点。</param>
        /// <returns>类名到节点的映射。</returns>
        private static Dictionary<string, GemNode> TopLevelClasses(GemNode root)
        {
            Dictionary<string, GemNode> result =
                new Dictionary<string, GemNode>(StringComparer.Ordinal);
            for (int index = 0; index < root.Children.Count; index++)
            {
                GemNode node = root.Children[index];
                if (!string.Equals(node.Kind, "brace", StringComparison.Ordinal))
                {
                    continue;
                }
                string identifier = node.Identifier;
                if (identifier.Length > 0 && !result.ContainsKey(identifier))
                {
                    result.Add(identifier, node);
                }
            }
            return result;
        }

        /// <summary>
        /// 对照原版逐字节锁定 14 类作战 LOD，并验证 12 类安全装饰距离严格递增。
        /// </summary>
        /// <param name="raw">当前 LOD 文件字节。</param>
        /// <param name="sourceRelative">相对 resource 的路径。</param>
        /// <param name="relativePath">模组内相对路径。</param>
        /// <param name="reader">只读 PAK 读取器。</param>
        /// <param name="report">审计报告。</param>
        private static void AuditLod(
            byte[] raw, string sourceRelative, string relativePath,
            PakReader reader, AuditReport report)
        {
            if (reader == null)
            {
                Fail(report, "lod_original_missing",
                    "缺少只读 PakReader，无法对照原版 LOD", relativePath);
                return;
            }
            string originalText;
            GemNode currentRoot;
            GemNode originalRoot;
            try
            {
                string currentText = GemParser.DecodeUtf8(raw);
                currentRoot = GemParser.Parse(currentText);
                originalText = GemParser.DecodeUtf8(reader.ReadBytes(sourceRelative));
                originalRoot = GemParser.Parse(originalText);
                Dictionary<string, GemNode> current =
                    TopLevelClasses(currentRoot);
                Dictionary<string, GemNode> original =
                    TopLevelClasses(originalRoot);
                for (int index = 0; index < LodConfig.LockedCombatLodClasses.Count;
                    index++)
                {
                    string name = LodConfig.LockedCombatLodClasses[index];
                    GemNode currentNode;
                    GemNode originalNode;
                    if (!current.TryGetValue(name, out currentNode))
                    {
                        Fail(report, "lod_locked_missing",
                            "锁定 LOD 类缺失：" + name, relativePath);
                        continue;
                    }
                    if (!original.TryGetValue(name, out originalNode))
                    {
                        Fail(report, "lod_locked_missing",
                            "原版缺少锁定 LOD 类：" + name, relativePath);
                        continue;
                    }
                    string currentSlice = Slice(
                        currentText, currentNode.Start, currentNode.End);
                    string originalSlice = Slice(
                        originalText, originalNode.Start, originalNode.End);
                    if (!string.Equals(
                        currentSlice, originalSlice, StringComparison.Ordinal))
                    {
                        Fail(report, "lod_locked_changed",
                            "锁定 LOD 类源码字节发生变化：" + name, relativePath);
                    }
                }
                for (int index = 0; index < LodConfig.SafeDecorLodClasses.Count;
                    index++)
                {
                    string name = LodConfig.SafeDecorLodClasses[index];
                    GemNode classNode;
                    if (!current.TryGetValue(name, out classNode))
                    {
                        Fail(report, "lod_safe_missing",
                            "安全装饰 LOD 类缺失：" + name, relativePath);
                        continue;
                    }
                    AuditSafeLodDistances(classNode, name, relativePath, report);
                }
            }
            catch (GemSyntaxException ex)
            {
                Fail(report, "gem_syntax", ex.Message, relativePath);
            }
            catch (IOException ex)
            {
                Fail(report, "lod_original_missing", ex.Message, relativePath);
            }
            catch (Exception ex)
            {
                Fail(report, "lod_original_missing", ex.Message, relativePath);
            }
        }

        /// <summary>安全截取源码半开区间，越界时返回空字符串。</summary>
        /// <param name="text">完整源码。</param>
        /// <param name="start">起始下标。</param>
        /// <param name="end">结束下标。</param>
        /// <returns>源码切片。</returns>
        private static string Slice(string text, int start, int end)
        {
            if (start < 0 || end > text.Length || end < start)
            {
                return string.Empty;
            }
            return text.Substring(start, end - start);
        }

        /// <summary>验证单个安全装饰类的 distance 阶段严格递增且首段不小于 100。</summary>
        /// <param name="classNode">类块节点。</param>
        /// <param name="name">类名。</param>
        /// <param name="relativePath">相对路径。</param>
        /// <param name="report">审计报告。</param>
        private static void AuditSafeLodDistances(
            GemNode classNode, string name, string relativePath, AuditReport report)
        {
            List<GemNode> distances = classNode.ChildrenNamed("distance");
            distances.Sort(delegate(GemNode left, GemNode right)
            {
                return left.Start.CompareTo(right.Start);
            });
            if (distances.Count == 0)
            {
                Fail(report, "lod_safe_distance",
                    "安全装饰 LOD 缺少 distance 阶段：" + name, relativePath);
                return;
            }
            int previous = 0;
            for (int index = 0; index < distances.Count; index++)
            {
                List<GemNode> numbers = new List<GemNode>();
                foreach (GemNode node in distances[index].Walk())
                {
                    if (ReferenceEquals(node, distances[index]))
                    {
                        continue;
                    }
                    if (string.Equals(node.Kind, "paren", StringComparison.Ordinal)
                        && (string.Equals(node.Key, "d", StringComparison.Ordinal)
                            || string.Equals(node.Key, "d2", StringComparison.Ordinal)))
                    {
                        numbers.Add(node);
                    }
                }
                if (numbers.Count != 1)
                {
                    Fail(report, "lod_safe_distance",
                        "安全装饰 LOD 阶段必须恰有一个 d/d2：" + name,
                        relativePath);
                    continue;
                }
                double value;
                if (!TryNodeNumber(numbers[0], out value))
                {
                    Fail(report, "lod_safe_distance",
                        "安全装饰 LOD distance 不是数值：" + name, relativePath);
                    continue;
                }
                int current = (int)Math.Round(value, MidpointRounding.AwayFromZero);
                if (index == 0 && current < 100)
                {
                    Fail(report, "lod_safe_distance",
                        "安全装饰 LOD 首段必须不小于 100：" + name, relativePath);
                }
                if (index > 0 && current <= previous)
                {
                    Fail(report, "lod_safe_distance",
                        "安全装饰 LOD distance 必须严格递增：" + name, relativePath);
                }
                previous = current;
            }
            if (previous < 100)
            {
                Fail(report, "lod_safe_distance",
                    "安全装饰 LOD 距离阶段过小：" + name, relativePath);
            }
        }

        /// <summary>检查草地定义直接 models 块是否包含 dummygrass。</summary>
        /// <param name="definition">草地定义节点。</param>
        /// <returns>包含时返回 true。</returns>
        private static bool ContainsDummyGrass(GemNode definition)
        {
            GemNode models = definition.Child("models");
            if (models == null)
            {
                return false;
            }
            foreach (GemNode node in models.Walk())
            {
                for (int index = 0; index < node.Args.Count; index++)
                {
                    if (string.Equals(
                        GemParser.Unquote(node.Args[index]), "dummygrass",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                for (int index = 0; index < node.RawTokens.Count; index++)
                {
                    if (string.Equals(
                        GemParser.Unquote(node.RawTokens[index]), "dummygrass",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>按顶层块出现顺序建立标识符与序号到节点的映射。</summary>
        /// <param name="root">AST 根节点。</param>
        /// <returns>稳定键到节点映射。</returns>
        private static Dictionary<string, GemNode> OccurrenceMap(GemNode root)
        {
            Dictionary<string, GemNode> result =
                new Dictionary<string, GemNode>(StringComparer.Ordinal);
            Dictionary<string, int> counts =
                new Dictionary<string, int>(StringComparer.Ordinal);
            for (int index = 0; index < root.Children.Count; index++)
            {
                GemNode node = root.Children[index];
                if (!string.Equals(node.Kind, "brace", StringComparison.Ordinal))
                {
                    continue;
                }
                string identifier = node.Identifier;
                int count;
                counts.TryGetValue(identifier, out count);
                counts[identifier] = count + 1;
                result[identifier + "#" + count.ToString(CultureInfo.InvariantCulture)] =
                    node;
            }
            return result;
        }

        /// <summary>
        /// 验证非 dummygrass 草地密度下限，并逐字节核对 dummygrass 定义未改动。
        /// </summary>
        /// <param name="tree">当前草地文件 AST。</param>
        /// <param name="raw">当前草地文件原始字节。</param>
        /// <param name="sourceRelative">相对 resource 的路径。</param>
        /// <param name="relativePath">模组内相对路径。</param>
        /// <param name="reader">只读 PAK 读取器。</param>
        /// <param name="report">审计报告。</param>
        private static void AuditGrass(
            GemNode tree, byte[] raw, string sourceRelative, string relativePath,
            PakReader reader, AuditReport report)
        {
            string currentText;
            try
            {
                currentText = GemParser.DecodeUtf8(raw);
            }
            catch (GemSyntaxException ex)
            {
                Fail(report, "gem_syntax", ex.Message, relativePath);
                return;
            }
            Dictionary<string, GemNode> originalMap = null;
            string originalText = null;
            if (reader != null)
            {
                try
                {
                    originalText = GemParser.DecodeUtf8(
                        reader.ReadBytes(sourceRelative));
                    originalMap = OccurrenceMap(GemParser.Parse(originalText));
                }
                catch (GemSyntaxException ex)
                {
                    Warn(report, "grass_original", ex.Message, relativePath);
                }
                catch (IOException ex)
                {
                    Warn(report, "grass_original", ex.Message, relativePath);
                }
                catch (Exception ex)
                {
                    Warn(report, "grass_original", ex.Message, relativePath);
                }
            }
            for (int index = 0; index < tree.Children.Count; index++)
            {
                GemNode definition = tree.Children[index];
                if (!string.Equals(definition.Kind, "brace", StringComparison.Ordinal))
                {
                    continue;
                }
                bool dummy = ContainsDummyGrass(definition);
                if (dummy)
                {
                    if (originalMap != null)
                    {
                        string key = OccurrenceKey(tree, definition);
                        GemNode originalNode;
                        if (!originalMap.TryGetValue(key, out originalNode))
                        {
                            Fail(report, "grass_dummygrass_changed",
                                "dummygrass 定义在原版中不存在：" + definition.Identifier,
                                relativePath);
                        }
                        else
                        {
                            string originalSlice = Slice(
                                originalText, originalNode.Start, originalNode.End);
                            string currentSlice = Slice(
                                currentText, definition.Start, definition.End);
                            if (string.IsNullOrEmpty(currentText))
                            {
                                Warn(report, "grass_original",
                                    "无法读取当前草地源码切片", relativePath);
                            }
                            else if (!string.Equals(
                                originalSlice, currentSlice, StringComparison.Ordinal))
                            {
                                Fail(report, "grass_dummygrass_changed",
                                    "dummygrass 定义发生字节变化：" + definition.Identifier,
                                    relativePath);
                            }
                        }
                    }
                    continue;
                }
                List<GemNode> densities = new List<GemNode>();
                foreach (GemNode node in definition.Walk())
                {
                    if (!ReferenceEquals(node, definition)
                        && string.Equals(node.Key, "density", StringComparison.Ordinal))
                    {
                        densities.Add(node);
                    }
                }
                for (int densityIndex = 0; densityIndex < densities.Count;
                    densityIndex++)
                {
                    double value;
                    if (!TryNodeNumber(densities[densityIndex], out value)
                        || value < 0.01)
                    {
                        Fail(report, "grass_density",
                            "非 dummygrass 的 density 必须不小于 0.01",
                            relativePath);
                    }
                }
            }
        }

        /// <summary>返回顶层块在同标识符序列中的稳定键。</summary>
        /// <param name="root">AST 根节点。</param>
        /// <param name="target">目标顶层块。</param>
        /// <returns>identifier#序号 键。</returns>
        private static string OccurrenceKey(GemNode root, GemNode target)
        {
            string identifier = target.Identifier;
            int count = 0;
            for (int index = 0; index < root.Children.Count; index++)
            {
                GemNode node = root.Children[index];
                if (!string.Equals(node.Kind, "brace", StringComparison.Ordinal)
                    || !string.Equals(node.Identifier, identifier, StringComparison.Ordinal))
                {
                    continue;
                }
                if (ReferenceEquals(node, target))
                {
                    return identifier + "#"
                        + count.ToString(CultureInfo.InvariantCulture);
                }
                count++;
            }
            return identifier + "#0";
        }

        /// <summary>
        /// 对照原版验证 shadowFallOffFactor 未改动，并验证启用 haze 的 start &lt; end。
        /// </summary>
        /// <param name="tree">当前环境文件 AST。</param>
        /// <param name="sourceRelative">相对 resource 的路径。</param>
        /// <param name="relativePath">模组内相对路径。</param>
        /// <param name="reader">只读 PAK 读取器。</param>
        /// <param name="report">审计报告。</param>
        private static void AuditEnvironment(
            GemNode tree, string sourceRelative, string relativePath,
            PakReader reader, AuditReport report)
        {
            if (reader != null)
            {
                try
                {
                    string originalText = GemParser.DecodeUtf8(
                        reader.ReadBytes(sourceRelative));
                    GemNode originalTree = GemParser.Parse(originalText);
                    List<string> currentValues =
                        CollectScalarValues(tree, "shadowFallOffFactor");
                    List<string> originalValues =
                        CollectScalarValues(originalTree, "shadowFallOffFactor");
                    bool equal = currentValues.Count == originalValues.Count;
                    if (equal)
                    {
                        for (int index = 0; index < currentValues.Count; index++)
                        {
                            if (!string.Equals(
                                currentValues[index], originalValues[index],
                                StringComparison.Ordinal))
                            {
                                equal = false;
                                break;
                            }
                        }
                    }
                    if (!equal)
                    {
                        Fail(report, "environment_shadow",
                            "shadowFallOffFactor 不得改动", relativePath);
                    }
                }
                catch (GemSyntaxException ex)
                {
                    Warn(report, "environment_original", ex.Message, relativePath);
                }
                catch (IOException ex)
                {
                    Warn(report, "environment_original", ex.Message, relativePath);
                }
                catch (Exception ex)
                {
                    Warn(report, "environment_original", ex.Message, relativePath);
                }
            }
            GemNode environment = tree.Child("environment");
            if (environment == null)
            {
                return;
            }
            GemNode haze = environment.Child("haze");
            if (haze == null)
            {
                return;
            }
            GemNode enable = haze.Child("enable");
            if (enable == null || !IsEnabled(enable))
            {
                return;
            }
            GemNode start = haze.Child("start");
            GemNode end = haze.Child("end");
            double startValue;
            double endValue;
            if (start == null || end == null
                || !TryNodeNumber(start, out startValue)
                || !TryNodeNumber(end, out endValue)
                || !(startValue < endValue))
            {
                Fail(report, "haze_order",
                    "启用 haze 时必须满足 start < end", relativePath);
            }
        }

        /// <summary>
        /// 对照原版锁定 LOD 总览 .set 中全部 shadowFallOffFactor 的数量与逐项数值。
        /// </summary>
        /// <param name="tree">当前 LOD 文件 AST。</param>
        /// <param name="sourceRelative">相对 resource 的路径。</param>
        /// <param name="relativePath">模组内相对路径。</param>
        /// <param name="reader">只读 PAK 读取器；可为 null。</param>
        /// <param name="report">审计报告。</param>
        private static void AuditLodSet(
            GemNode tree, string sourceRelative, string relativePath,
            PakReader reader, AuditReport report)
        {
            if (reader == null)
            {
                // 没有原版读取器时只提示，不把合法本地检查结果误判为硬失败。
                Warn(report, "lod_shadow_original_missing",
                    "缺少只读 PakReader，无法对照原版 LOD shadowFallOffFactor",
                    relativePath);
                return;
            }
            try
            {
                string originalText = GemParser.DecodeUtf8(
                    reader.ReadBytes(sourceRelative));
                GemNode originalTree = GemParser.Parse(originalText);
                List<string> currentValues =
                    CollectScalarValues(tree, "shadowFallOffFactor");
                List<string> originalValues =
                    CollectScalarValues(originalTree, "shadowFallOffFactor");
                bool equal = currentValues.Count == originalValues.Count;
                if (equal)
                {
                    for (int index = 0; index < currentValues.Count; index++)
                    {
                        if (!string.Equals(
                            currentValues[index], originalValues[index],
                            StringComparison.Ordinal))
                        {
                            equal = false;
                            break;
                        }
                    }
                }
                if (!equal)
                {
                    // 修改数值或整行删除都会导致数量/逐项值不一致。
                    Fail(report, "lod_shadow_falloff",
                        "shadowFallOffFactor 的数量或逐项数值与原版不一致",
                        relativePath);
                }
            }
            catch (GemSyntaxException ex)
            {
                Warn(report, "lod_shadow_original_missing", ex.Message, relativePath);
            }
            catch (IOException ex)
            {
                Warn(report, "lod_shadow_original_missing", ex.Message, relativePath);
            }
            catch (Exception ex)
            {
                Warn(report, "lod_shadow_original_missing", ex.Message, relativePath);
            }
        }

        /// <summary>判断 enable 节点是否表示启用。</summary>
        /// <param name="enable">enable 节点。</param>
        /// <returns>未带参数或参数非假值时返回 true。</returns>
        private static bool IsEnabled(GemNode enable)
        {
            if (enable.Args.Count == 0)
            {
                return true;
            }
            string value = GemParser.Unquote(enable.Args[0]).Trim().ToLowerInvariant();
            return !(value == "0" || value == "false" || value == "no"
                || value == "off");
        }
    }
}
