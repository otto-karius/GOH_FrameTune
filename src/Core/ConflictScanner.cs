using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace GohFrameTune.Core
{
    /// <summary>
    /// 描述单个模块（M1-M6）在某个冲突模组中的精确 VFS 路径与规避建议。
    /// </summary>
    public sealed class ConflictModule
    {
        /// <summary>创建不可变模块冲突记录。</summary>
        /// <param name="moduleCode">模块代码 M1-M6。</param>
        /// <param name="moduleName">本地化模块名称。</param>
        /// <param name="paths">冲突 VFS 路径集合。</param>
        /// <param name="suggestion">中文规避建议。</param>
        public ConflictModule(
            string moduleCode, string moduleName,
            List<string> paths, string suggestion)
        {
            ModuleCode = moduleCode;
            ModuleName = moduleName;
            Paths = paths;
            Suggestion = suggestion;
        }

        /// <summary>模块代码 M1-M6。</summary>
        public string ModuleCode { get; private set; }

        /// <summary>本地化模块名称。</summary>
        public string ModuleName { get; private set; }

        /// <summary>ModuleName 的短名同义属性。</summary>
        public string Name
        {
            get { return ModuleName; }
        }

        /// <summary>该模块内的冲突 VFS 路径，按序数升序排列。</summary>
        public List<string> Paths { get; private set; }

        /// <summary>面向用户的规避建议。</summary>
        public string Suggestion { get; private set; }

        /// <summary>冲突路径数量。</summary>
        public int Count
        {
            get { return Paths == null ? 0 : Paths.Count; }
        }

        /// <summary>返回最多 5 条便于终端阅读的代表路径。</summary>
        public List<string> SamplePaths
        {
            get
            {
                List<string> samples = new List<string>();
                if (Paths == null)
                {
                    return samples;
                }
                int limit = Math.Min(5, Paths.Count);
                for (int index = 0; index < limit; index++)
                {
                    samples.Add(Paths[index]);
                }
                return samples;
            }
        }
    }

    /// <summary>
    /// 描述一个发生精确 VFS 冲突的本地或 Workshop 模组。
    /// </summary>
    public sealed class ConflictMod
    {
        /// <summary>创建冲突模组记录。</summary>
        /// <param name="name">可读模组名。</param>
        /// <param name="source">来源文本 local 或 workshop。</param>
        /// <param name="directory">模组目录。</param>
        /// <param name="modules">按模块分组的冲突。</param>
        public ConflictMod(
            string name, string source, string directory,
            List<ConflictModule> modules)
        {
            Name = name;
            Source = source;
            Directory = directory;
            Modules = modules;
        }

        /// <summary>可读模组名。</summary>
        public string Name { get; private set; }

        /// <summary>来源文本：local 或 workshop。</summary>
        public string Source { get; private set; }

        /// <summary>模组目录绝对路径。</summary>
        public string Directory { get; private set; }

        /// <summary>按模块代码升序分组的冲突。</summary>
        public List<ConflictModule> Modules { get; private set; }

        /// <summary>全部模块的冲突路径总数。</summary>
        public int ConflictCount
        {
            get
            {
                int total = 0;
                for (int index = 0; index < Modules.Count; index++)
                {
                    total += Modules[index].Count;
                }
                return total;
            }
        }

        /// <summary>跨模块去重后的全部冲突路径。</summary>
        public List<string> Paths
        {
            get
            {
                List<string> paths = new List<string>();
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                for (int moduleIndex = 0; moduleIndex < Modules.Count; moduleIndex++)
                {
                    List<string> modulePaths = Modules[moduleIndex].Paths;
                    for (int index = 0; index < modulePaths.Count; index++)
                    {
                        if (seen.Add(modulePaths[index]))
                        {
                            paths.Add(modulePaths[index]);
                        }
                    }
                }
                paths.Sort(StringComparer.Ordinal);
                return paths;
            }
        }

        /// <summary>跨模块去重后的最多 8 条样本路径。</summary>
        public List<string> SamplePaths
        {
            get
            {
                List<string> samples = new List<string>();
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                for (int moduleIndex = 0; moduleIndex < Modules.Count; moduleIndex++)
                {
                    List<string> paths = Modules[moduleIndex].Paths;
                    for (int index = 0; index < paths.Count && samples.Count < 8; index++)
                    {
                        if (seen.Add(paths[index]))
                        {
                            samples.Add(paths[index]);
                        }
                    }
                    if (samples.Count >= 8)
                    {
                        break;
                    }
                }
                return samples;
            }
        }
    }

    /// <summary>
    /// 汇总精确冲突、扫描来源、计划路径数与非致命归档警告。
    /// </summary>
    public sealed class ConflictScanResult
    {
        /// <summary>创建空的冲突扫描结果。</summary>
        public ConflictScanResult()
        {
            Conflicts = new List<ConflictMod>();
            Warnings = new List<string>();
        }

        /// <summary>发生冲突的模组列表。</summary>
        public List<ConflictMod> Conflicts { get; private set; }

        /// <summary>归档或目录读取过程中的非致命警告。</summary>
        public List<string> Warnings { get; private set; }

        /// <summary>实际扫描的候选模组数量（不含自身托管目录）。</summary>
        public int ScannedMods { get; set; }

        /// <summary>本次计划输出的 VFS 路径数量。</summary>
        public int PlannedPaths { get; set; }

        /// <summary>全部冲突路径总数。</summary>
        public int TotalConflicts
        {
            get
            {
                int total = 0;
                for (int index = 0; index < Conflicts.Count; index++)
                {
                    total += Conflicts[index].ConflictCount;
                }
                return total;
            }
        }

        /// <summary>不存在任何冲突时返回 true。</summary>
        public bool Ok
        {
            get { return Conflicts.Count == 0; }
        }

        /// <summary>跨全部冲突模组去重后的冲突 VFS 路径。</summary>
        public List<string> ConflictingPaths
        {
            get
            {
                List<string> paths = new List<string>();
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                for (int index = 0; index < Conflicts.Count; index++)
                {
                    List<string> itemPaths = Conflicts[index].Paths;
                    for (int pathIndex = 0; pathIndex < itemPaths.Count; pathIndex++)
                    {
                        if (seen.Add(itemPaths[pathIndex]))
                        {
                            paths.Add(itemPaths[pathIndex]);
                        }
                    }
                }
                paths.Sort(StringComparer.Ordinal);
                return paths;
            }
        }

        /// <summary>本次扫描命中的去重来源文本。</summary>
        public List<string> Sources
        {
            get
            {
                List<string> sources = new List<string>();
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                for (int index = 0; index < Conflicts.Count; index++)
                {
                    if (seen.Add(Conflicts[index].Source))
                    {
                        sources.Add(Conflicts[index].Source);
                    }
                }
                return sources;
            }
        }
    }

    /// <summary>
    /// 跨本地 mods 与 Steam Workshop 400750 的精确 VFS 冲突扫描器。
    /// </summary>
    public static class ConflictScanner
    {
        private const string WorkshopAppId = "400750";

        private static readonly string[] ArchiveSuffixes =
            new string[] { ".pat", ".pak", ".zip" };

        /// <summary>
        /// GoH 资源根目录；根级归档内这些前缀需要额外映射为 resource/ 挂载路径。
        /// </summary>
        private static readonly string[] ResourceRoots = new string[]
        {
            "set/", "entity/", "properties/", "map/", "texture/",
            "sound/", "interface/", "script/", "shader/"
        };

        private static readonly Regex ModNamePattern = new Regex(
            "\\{name[ \\t]+\\\"((?:\\\\.|[^\\\"\\\\])*)\\\"",
            RegexOptions.CultureInvariant);

        private static readonly Dictionary<string, string> ModuleNames =
            BuildModuleNames();

        private static readonly Dictionary<string, string> ModuleSuggestions =
            BuildModuleSuggestions();

        /// <summary>构造 M1-M6 的中文模块名称表。</summary>
        /// <returns>代码到名称的映射。</returns>
        private static Dictionary<string, string> BuildModuleNames()
        {
            Dictionary<string, string> names =
                new Dictionary<string, string>(StringComparer.Ordinal);
            names.Add("M1", "M1 环境与天气");
            names.Add("M2", "M2 实体上限");
            names.Add("M3", "M3 植被与岩石");
            names.Add("M4", "M4 3D 草地");
            names.Add("M5", "M5 非作战 LOD");
            names.Add("M6", "M6 履带印");
            return names;
        }

        /// <summary>构造 M1-M6 的中文规避建议表。</summary>
        /// <returns>代码到建议的映射。</returns>
        private static Dictionary<string, string> BuildModuleSuggestions()
        {
            Dictionary<string, string> suggestions =
                new Dictionary<string, string>(StringComparer.Ordinal);
            suggestions.Add("M1",
                "只保留一个环境/天气总览 Mod；若需并存，请合并环境改动或禁用当前 Mod 的 M1。");
            suggestions.Add("M2",
                "实体上限文件只能由一个总览 Mod 控制；请禁用另一份 entitymanager 覆盖。");
            suggestions.Add("M3",
                "植被与岩石事件会冲突；请将两份白名单规则合并，或只保留一个稀疏化 Mod。");
            suggestions.Add("M4",
                "草地距离与密度不可由多个 Mod 叠加；请统一草地预设后再启用。");
            suggestions.Add("M5",
                "非作战 LOD 参数应集中在一个总览 Mod；请禁用另一份 LOD 覆盖。");
            suggestions.Add("M6",
                "履带印上限由 fxmanager 单点控制；请只保留一个履带特效限制 Mod。");
            return suggestions;
        }

        /// <summary>返回模块名称；未知代码返回代码本身。</summary>
        /// <param name="code">模块代码。</param>
        /// <returns>模块名称。</returns>
        public static string GetModuleName(string code)
        {
            string value;
            return ModuleNames.TryGetValue(code, out value) ? value : code;
        }

        /// <summary>返回模块建议；未知代码返回通用建议。</summary>
        /// <param name="code">模块代码。</param>
        /// <returns>规避建议。</returns>
        public static string GetModuleSuggestion(string code)
        {
            string value;
            return ModuleSuggestions.TryGetValue(code, out value)
                ? value : "请只保留一个修改相同 VFS 路径的 Mod。";
        }

        /// <summary>
        /// 精确扫描本地与 Workshop 模组并按 M1-M6 汇总冲突。
        /// </summary>
        /// <param name="cfg">完整配置。</param>
        /// <param name="reader">只读原版 PAK 读取器。</param>
        /// <param name="gameDir">可选游戏根目录。</param>
        /// <param name="localModsDir">可选本地 mods 目录，便于单元测试。</param>
        /// <param name="workshopDir">可选 Workshop 400750 目录，便于单元测试。</param>
        /// <param name="plannedPaths">可选计划输出路径；为空时从 PAK 生成。</param>
        /// <returns>结构化冲突扫描结果。</returns>
        public static ConflictScanResult Scan(
            FrameTuneConfig cfg, PakReader reader,
            string gameDir = null, string localModsDir = null,
            string workshopDir = null, IList<string> plannedPaths = null)
        {
            if (cfg == null)
            {
                throw new ArgumentNullException("cfg");
            }
            ConfigValidator.Validate(cfg);
            string resolvedGameDir = gameDir;
            if (string.IsNullOrEmpty(resolvedGameDir) && reader != null)
            {
                resolvedGameDir = GameDirFromPak(reader.PakPath);
            }
            HashSet<string> planned = new HashSet<string>(StringComparer.Ordinal);
            if (plannedPaths == null)
            {
                if (reader == null)
                {
                    throw new GameDirectoryException(
                        "缺少只读 PakReader，无法计算计划输出路径");
                }
                List<string> paths = GenerationPipeline.PlanVfsPaths(cfg, reader);
                for (int index = 0; index < paths.Count; index++)
                {
                    planned.Add(NormalizeVfs(paths[index]));
                }
            }
            else
            {
                for (int index = 0; index < plannedPaths.Count; index++)
                {
                    planned.Add(NormalizeVfs(plannedPaths[index]));
                }
            }

            string local = localModsDir;
            if (string.IsNullOrEmpty(local))
            {
                if (string.IsNullOrEmpty(resolvedGameDir))
                {
                    throw new GameDirectoryException(
                        "无法确定本地 mods 目录，请显式传入 localModsDir");
                }
                local = Path.Combine(resolvedGameDir, "mods");
            }
            List<string> workshops = new List<string>();
            if (!string.IsNullOrEmpty(workshopDir))
            {
                workshops.Add(Path.GetFullPath(workshopDir));
            }
            else if (!string.IsNullOrEmpty(resolvedGameDir))
            {
                workshops.AddRange(FindWorkshopDirectories(resolvedGameDir));
            }

            ConflictScanResult result = new ConflictScanResult();
            result.PlannedPaths = planned.Count;
            List<CandidateMod> candidates = new List<CandidateMod>();
            candidates.AddRange(DiscoverLocal(local, result.Warnings));
            HashSet<string> seenDirectories = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < workshops.Count; index++)
            {
                string workshop = workshops[index];
                if (IsRealDirectory(workshop) && seenDirectories.Add(workshop))
                {
                    candidates.AddRange(DiscoverWorkshop(workshop, result.Warnings));
                }
            }

            HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < candidates.Count; index++)
            {
                CandidateMod candidate = candidates[index];
                if (!visited.Add(candidate.Directory))
                {
                    continue;
                }
                if (IsSelfManaged(cfg, candidate.Directory))
                {
                    continue;
                }
                HashSet<string> entries;
                try
                {
                    entries = IndexMod(candidate.Directory, result.Warnings);
                }
                catch (IOException ex)
                {
                    result.Warnings.Add(candidate.Directory + "：" + ex.Message);
                    continue;
                }
                catch (UnauthorizedAccessException ex)
                {
                    result.Warnings.Add(candidate.Directory + "：" + ex.Message);
                    continue;
                }
                result.ScannedMods++;
                List<string> hits = new List<string>();
                foreach (string entry in entries)
                {
                    if (planned.Contains(entry))
                    {
                        hits.Add(entry);
                    }
                }
                if (hits.Count == 0)
                {
                    continue;
                }
                hits.Sort(StringComparer.Ordinal);
                Dictionary<string, List<string>> grouped =
                    new Dictionary<string, List<string>>(StringComparer.Ordinal);
                for (int hitIndex = 0; hitIndex < hits.Count; hitIndex++)
                {
                    string code = ClassifyPath(hits[hitIndex]);
                    if (code == null)
                    {
                        continue;
                    }
                    List<string> paths;
                    if (!grouped.TryGetValue(code, out paths))
                    {
                        paths = new List<string>();
                        grouped.Add(code, paths);
                    }
                    paths.Add(hits[hitIndex]);
                }
                if (grouped.Count == 0)
                {
                    continue;
                }
                List<string> codes = new List<string>(grouped.Keys);
                codes.Sort(StringComparer.Ordinal);
                List<ConflictModule> modules = new List<ConflictModule>();
                for (int codeIndex = 0; codeIndex < codes.Count; codeIndex++)
                {
                    string code = codes[codeIndex];
                    modules.Add(new ConflictModule(
                        code, GetModuleName(code), grouped[code],
                        GetModuleSuggestion(code)));
                }
                result.Conflicts.Add(new ConflictMod(
                    candidate.Name, candidate.Source, candidate.Directory, modules));
            }
            result.Conflicts.Sort(delegate(ConflictMod left, ConflictMod right)
            {
                int count = right.ConflictCount.CompareTo(left.ConflictCount);
                if (count != 0)
                {
                    return count;
                }
                int source = string.CompareOrdinal(left.Source, right.Source);
                if (source != 0)
                {
                    return source;
                }
                return string.CompareOrdinal(left.Name, right.Name);
            });
            return result;
        }

        /// <summary>使用默认目录布局扫描冲突。</summary>
        /// <param name="cfg">完整配置。</param>
        /// <param name="reader">只读原版 PAK 读取器。</param>
        /// <returns>结构化冲突扫描结果。</returns>
        public static ConflictScanResult Scan(FrameTuneConfig cfg, PakReader reader)
        {
            return Scan(cfg, reader, null, null, null, null);
        }

        /// <summary>Scan 的中文命名别名，便于调用方使用统一动词。</summary>
        /// <param name="cfg">完整配置。</param>
        /// <param name="reader">只读原版 PAK 读取器。</param>
        /// <param name="gameDir">可选游戏根目录。</param>
        /// <param name="localModsDir">可选本地 mods 目录。</param>
        /// <param name="workshopDir">可选 Workshop 目录。</param>
        /// <param name="plannedPaths">可选计划路径。</param>
        /// <returns>结构化冲突扫描结果。</returns>
        public static ConflictScanResult ScanConflicts(
            FrameTuneConfig cfg, PakReader reader,
            string gameDir = null, string localModsDir = null,
            string workshopDir = null, IList<string> plannedPaths = null)
        {
            return Scan(
                cfg, reader, gameDir, localModsDir, workshopDir, plannedPaths);
        }

        /// <summary>从 gamelogic.pak 路径反推游戏根目录。</summary>
        /// <param name="pakPath">PAK 完整路径。</param>
        /// <returns>游戏根目录；无法反推时返回空字符串。</returns>
        private static string GameDirFromPak(string pakPath)
        {
            if (string.IsNullOrEmpty(pakPath))
            {
                return string.Empty;
            }
            string resource = Path.GetDirectoryName(pakPath);
            if (string.IsNullOrEmpty(resource))
            {
                return string.Empty;
            }
            string game = Path.GetDirectoryName(resource);
            return string.IsNullOrEmpty(game) ? string.Empty : game;
        }

        /// <summary>把 VFS 路径规范为小写正斜杠形式。</summary>
        /// <param name="path">原始路径。</param>
        /// <returns>规范化路径。</returns>
        private static string NormalizeVfs(string path)
        {
            return ManifestService.NormalizeRelativePath(path).ToLowerInvariant();
        }

        /// <summary>判断目录是否真实存在且不是链接。</summary>
        /// <param name="path">目录路径。</param>
        /// <returns>可读取的普通目录返回 true。</returns>
        private static bool IsRealDirectory(string path)
        {
            if (!Directory.Exists(path))
            {
                return false;
            }
            try
            {
                return !ManifestService.IsReparsePoint(path);
            }
            catch (IOException)
            {
                return false;
            }
        }

        /// <summary>从游戏目录与 Steam 库反推 Workshop 400750 内容目录。</summary>
        /// <param name="gameDir">游戏根目录。</param>
        /// <returns>去重后的候选目录。</returns>
        private static List<string> FindWorkshopDirectories(string gameDir)
        {
            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string current = Path.GetFullPath(gameDir);
                while (!string.IsNullOrEmpty(current))
                {
                    if (string.Equals(
                        Path.GetFileName(current), "steamapps",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        AddWorkshopCandidate(result, seen, Path.Combine(
                            current, "workshop", "content", WorkshopAppId));
                    }
                    DirectoryInfo parent = Directory.GetParent(current);
                    if (parent == null)
                    {
                        break;
                    }
                    current = parent.FullName;
                }
            }
            catch (Exception)
            {
                // 无法反推时继续尝试 Steam 库列表。
            }
            try
            {
                List<string> libraries = PakReader.LocateSteamLibraries();
                for (int index = 0; index < libraries.Count; index++)
                {
                    string library = libraries[index];
                    string steamapps = string.Equals(
                        Path.GetFileName(library), "steamapps",
                        StringComparison.OrdinalIgnoreCase)
                        ? library : Path.Combine(library, "steamapps");
                    AddWorkshopCandidate(result, seen, Path.Combine(
                        steamapps, "workshop", "content", WorkshopAppId));
                }
            }
            catch (Exception)
            {
                // Steam 库无法读取时只使用已反推的候选目录。
            }
            return result;
        }

        /// <summary>把存在的 Workshop 候选目录加入结果并去重。</summary>
        /// <param name="result">结果列表。</param>
        /// <param name="seen">去重集合。</param>
        /// <param name="candidate">候选目录。</param>
        private static void AddWorkshopCandidate(
            List<string> result, HashSet<string> seen, string candidate)
        {
            string full;
            try
            {
                full = Path.GetFullPath(candidate);
            }
            catch (ArgumentException)
            {
                return;
            }
            catch (NotSupportedException)
            {
                return;
            }
            if (Directory.Exists(full) && seen.Add(full))
            {
                result.Add(full);
            }
        }

        /// <summary>发现含 mod.info 或根级归档的本地模组目录。</summary>
        /// <param name="localModsDir">本地 mods 目录。</param>
        /// <param name="warnings">警告收集列表。</param>
        /// <returns>候选模组列表。</returns>
        private static List<CandidateMod> DiscoverLocal(
            string localModsDir, List<string> warnings)
        {
            List<CandidateMod> result = new List<CandidateMod>();
            if (!Directory.Exists(localModsDir))
            {
                return result;
            }
            string[] directories;
            try
            {
                directories = Directory.GetDirectories(localModsDir);
            }
            catch (IOException ex)
            {
                warnings.Add(localModsDir + "：" + ex.Message);
                return result;
            }
            catch (UnauthorizedAccessException ex)
            {
                warnings.Add(localModsDir + "：" + ex.Message);
                return result;
            }
            Array.Sort(directories, StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < directories.Length; index++)
            {
                string directory = directories[index];
                string name = Path.GetFileName(directory);
                if (name.StartsWith(".gohft_", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (!IsRealDirectory(directory))
                {
                    continue;
                }
                if (!File.Exists(Path.Combine(directory, "mod.info"))
                    && !HasRootArchive(directory)
                    && !HasResourceArchive(directory))
                {
                    continue;
                }
                result.Add(new CandidateMod(
                    ReadModName(directory, name), "local", directory));
            }
            return result;
        }

        /// <summary>发现 Workshop 下每个含 mod.info 的模组目录。</summary>
        /// <param name="workshopDir">Workshop 400750 目录。</param>
        /// <param name="warnings">警告收集列表。</param>
        /// <returns>候选模组列表。</returns>
        private static List<CandidateMod> DiscoverWorkshop(
            string workshopDir, List<string> warnings)
        {
            List<CandidateMod> result = new List<CandidateMod>();
            string[] directories;
            try
            {
                directories = Directory.GetDirectories(workshopDir);
            }
            catch (IOException ex)
            {
                warnings.Add(workshopDir + "：" + ex.Message);
                return result;
            }
            catch (UnauthorizedAccessException ex)
            {
                warnings.Add(workshopDir + "：" + ex.Message);
                return result;
            }
            Array.Sort(directories, StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < directories.Length; index++)
            {
                string directory = directories[index];
                if (!IsRealDirectory(directory)
                    || !File.Exists(Path.Combine(directory, "mod.info")))
                {
                    continue;
                }
                result.Add(new CandidateMod(
                    ReadModName(directory, Path.GetFileName(directory)),
                    "workshop", directory));
            }
            return result;
        }

        /// <summary>判断模组根目录一级是否存在 .pat/.pak/.zip 归档。</summary>
        /// <param name="modDir">模组目录。</param>
        /// <returns>存在时返回 true。</returns>
        private static bool HasRootArchive(string modDir)
        {
            try
            {
                string[] files = Directory.GetFiles(modDir);
                for (int index = 0; index < files.Length; index++)
                {
                    if (IsArchive(files[index]))
                    {
                        return true;
                    }
                }
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            return false;
        }

        /// <summary>
        /// 判断 &lt;mod&gt;\resource\ 子目录（含嵌套目录）是否含有受支持归档。
        /// </summary>
        /// <param name="modDir">模组目录。</param>
        /// <returns>存在受支持归档时返回 true。</returns>
        private static bool HasResourceArchive(string modDir)
        {
            string resource = Path.Combine(modDir, "resource");
            if (!Directory.Exists(resource))
            {
                return false;
            }
            try
            {
                if (ManifestService.IsReparsePoint(resource))
                {
                    return false;
                }
                return HasArchiveUnder(resource);
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>递归探测目录内是否存在 .pak/.pat/.zip，并跳过重解析点。</summary>
        /// <param name="directory">待探测目录。</param>
        /// <returns>存在受支持归档时返回 true。</returns>
        private static bool HasArchiveUnder(string directory)
        {
            string[] files;
            try
            {
                files = Directory.GetFiles(directory);
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            for (int index = 0; index < files.Length; index++)
            {
                if (IsArchive(files[index]))
                {
                    return true;
                }
            }
            string[] directories;
            try
            {
                directories = Directory.GetDirectories(directory);
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            for (int index = 0; index < directories.Length; index++)
            {
                try
                {
                    if (ManifestService.IsReparsePoint(directories[index]))
                    {
                        continue;
                    }
                }
                catch (IOException)
                {
                    continue;
                }
                if (HasArchiveUnder(directories[index]))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>判断文件扩展名是否为受支持的归档。</summary>
        /// <param name="path">文件路径。</param>
        /// <returns>受支持时返回 true。</returns>
        private static bool IsArchive(string path)
        {
            string extension = Path.GetExtension(path).ToLowerInvariant();
            for (int index = 0; index < ArchiveSuffixes.Length; index++)
            {
                if (string.Equals(
                    extension, ArchiveSuffixes[index], StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>尽量从 mod.info 读取可读名称，失败时使用目录名。</summary>
        /// <param name="modDir">模组目录。</param>
        /// <param name="fallback">回退名称。</param>
        /// <returns>可读名称。</returns>
        private static string ReadModName(string modDir, string fallback)
        {
            string info = Path.Combine(modDir, "mod.info");
            try
            {
                byte[] raw = File.ReadAllBytes(info);
                string text = GemParser.DecodeUtf8(raw);
                Match match = ModNamePattern.Match(text);
                if (!match.Success)
                {
                    return fallback;
                }
                string value = UnescapeGem(match.Groups[1].Value).Trim();
                return value.Length == 0 ? fallback : value;
            }
            catch (Exception)
            {
                return fallback;
            }
        }

        /// <summary>反转义 mod.info 名称中的反斜杠序列。</summary>
        /// <param name="value">转义文本。</param>
        /// <returns>逻辑文本。</returns>
        private static string UnescapeGem(string value)
        {
            StringBuilder builder = new StringBuilder(value.Length);
            bool escaped = false;
            for (int index = 0; index < value.Length; index++)
            {
                char current = value[index];
                if (escaped)
                {
                    if (current == 'r')
                    {
                        builder.Append('\r');
                    }
                    else if (current == 'n')
                    {
                        builder.Append('\n');
                    }
                    else
                    {
                        builder.Append(current);
                    }
                    escaped = false;
                }
                else if (current == '\\')
                {
                    escaped = true;
                }
                else
                {
                    builder.Append(current);
                }
            }
            if (escaped)
            {
                builder.Append('\\');
            }
            return builder.ToString();
        }

        /// <summary>判断候选目录是否为当前目标的自身有效托管目录。</summary>
        /// <param name="cfg">完整配置。</param>
        /// <param name="directory">候选目录。</param>
        /// <returns>自身托管目录返回 true。</returns>
        private static bool IsSelfManaged(FrameTuneConfig cfg, string directory)
        {
            if (!string.Equals(
                Path.GetFileName(directory).TrimEnd('\\'),
                cfg.Meta.ModName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            if (!File.Exists(Path.Combine(
                directory, ManifestService.ManifestFileName)))
            {
                return false;
            }
            return ManifestService.IsManagedModDirectory(directory);
        }

        /// <summary>合并展开文件与根级归档中的小写 VFS 路径。</summary>
        /// <param name="modDir">模组目录。</param>
        /// <param name="warnings">警告收集列表。</param>
        /// <returns>VFS 路径集合。</returns>
        private static HashSet<string> IndexMod(
            string modDir, List<string> warnings)
        {
            HashSet<string> entries = new HashSet<string>(StringComparer.Ordinal);
            IndexExpanded(modDir, "resource", entries, warnings);
            IndexExpanded(modDir, "localizations", entries, warnings);
            string[] files;
            try
            {
                files = Directory.GetFiles(modDir);
            }
            catch (IOException ex)
            {
                warnings.Add(modDir + "：" + ex.Message);
                return entries;
            }
            catch (UnauthorizedAccessException ex)
            {
                warnings.Add(modDir + "：" + ex.Message);
                return entries;
            }
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < files.Length; index++)
            {
                if (IsArchive(files[index]))
                {
                    IndexArchive(files[index], false, entries, warnings);
                }
            }
            // resource 子目录中的归档按 resource/ 挂载前缀解析，补齐 VFS 盲区。
            IndexResourceArchives(modDir, entries, warnings);
            return entries;
        }

        /// <summary>扫描 &lt;mod&gt;\resource\ 下递归的 .pak/.pat/.zip 归档。</summary>
        /// <param name="modDir">模组目录。</param>
        /// <param name="entries">路径集合。</param>
        /// <param name="warnings">警告收集列表。</param>
        private static void IndexResourceArchives(
            string modDir, HashSet<string> entries, List<string> warnings)
        {
            string resource = Path.Combine(modDir, "resource");
            if (!Directory.Exists(resource))
            {
                return;
            }
            try
            {
                if (ManifestService.IsReparsePoint(resource))
                {
                    return;
                }
                CollectResourceArchives(resource, entries, warnings);
            }
            catch (IOException ex)
            {
                warnings.Add(resource + "：" + ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                warnings.Add(resource + "：" + ex.Message);
            }
        }

        /// <summary>递归索引 resource 子目录归档，并跳过符号链接/重解析点。</summary>
        /// <param name="current">当前目录。</param>
        /// <param name="entries">路径集合。</param>
        /// <param name="warnings">警告收集列表。</param>
        private static void CollectResourceArchives(
            string current, HashSet<string> entries, List<string> warnings)
        {
            string[] files;
            try
            {
                files = Directory.GetFiles(current);
            }
            catch (IOException ex)
            {
                warnings.Add(current + "：" + ex.Message);
                return;
            }
            catch (UnauthorizedAccessException ex)
            {
                warnings.Add(current + "：" + ex.Message);
                return;
            }
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < files.Length; index++)
            {
                if (IsArchive(files[index]))
                {
                    IndexArchive(files[index], true, entries, warnings);
                }
            }
            string[] directories;
            try
            {
                directories = Directory.GetDirectories(current);
            }
            catch (IOException ex)
            {
                warnings.Add(current + "：" + ex.Message);
                return;
            }
            catch (UnauthorizedAccessException ex)
            {
                warnings.Add(current + "：" + ex.Message);
                return;
            }
            Array.Sort(directories, StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < directories.Length; index++)
            {
                try
                {
                    if (ManifestService.IsReparsePoint(directories[index]))
                    {
                        continue;
                    }
                }
                catch (IOException ex)
                {
                    warnings.Add(directories[index] + "：" + ex.Message);
                    continue;
                }
                CollectResourceArchives(directories[index], entries, warnings);
            }
        }

        /// <summary>索引 resource 与 localizations 下的展开文件。</summary>
        /// <param name="modDir">模组目录。</param>
        /// <param name="top">顶层子目录名。</param>
        /// <param name="entries">路径集合。</param>
        /// <param name="warnings">警告收集列表。</param>
        private static void IndexExpanded(
            string modDir, string top, HashSet<string> entries,
            List<string> warnings)
        {
            string baseDir = Path.Combine(modDir, top);
            if (!Directory.Exists(baseDir))
            {
                return;
            }
            try
            {
                CollectExpanded(baseDir, modDir, entries, warnings);
            }
            catch (IOException ex)
            {
                warnings.Add(baseDir + "：" + ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                warnings.Add(baseDir + "：" + ex.Message);
            }
        }

        /// <summary>递归收集展开文件的规范 VFS 路径。</summary>
        /// <param name="current">当前目录。</param>
        /// <param name="modDir">模组根目录。</param>
        /// <param name="entries">路径集合。</param>
        /// <param name="warnings">警告收集列表。</param>
        private static void CollectExpanded(
            string current, string modDir, HashSet<string> entries,
            List<string> warnings)
        {
            string[] files = Directory.GetFiles(current);
            for (int index = 0; index < files.Length; index++)
            {
                try
                {
                    string relative = RelativeToRoot(modDir, files[index]);
                    entries.Add(NormalizeVfs(relative));
                }
                catch (UnsafePathException ex)
                {
                    warnings.Add(files[index] + "：" + ex.Message);
                }
            }
            string[] directories = Directory.GetDirectories(current);
            for (int index = 0; index < directories.Length; index++)
            {
                if (ManifestService.IsReparsePoint(directories[index]))
                {
                    continue;
                }
                CollectExpanded(directories[index], modDir, entries, warnings);
            }
        }

        /// <summary>返回根目录下文件的正斜杠相对路径。</summary>
        /// <param name="root">根目录。</param>
        /// <param name="file">文件路径。</param>
        /// <returns>相对路径。</returns>
        private static string RelativeToRoot(string root, string file)
        {
            string fullRoot = Path.GetFullPath(root).TrimEnd('\\', '/');
            string fullFile = Path.GetFullPath(file);
            string prefix = fullRoot + Path.DirectorySeparatorChar;
            if (!fullFile.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnsafePathException("文件不在模组目录内：" + file);
            }
            return fullFile.Substring(prefix.Length).Replace('\\', '/');
        }

        /// <summary>
        /// 只读打开 ZIP 兼容归档并索引条目；损坏时仅记录警告，绝不抛出。
        /// </summary>
        /// <param name="archive">归档路径。</param>
        /// <param name="resourceMounted">
        /// 归档是否位于 &lt;mod&gt;\resource\ 下；为 true 时所有条目都按 resource/ 挂载。
        /// </param>
        /// <param name="entries">路径集合。</param>
        /// <param name="warnings">警告收集列表。</param>
        private static void IndexArchive(
            string archive, bool resourceMounted,
            HashSet<string> entries, List<string> warnings)
        {
            try
            {
                using (ZipArchive handle = ZipFile.OpenRead(archive))
                {
                    for (int index = 0; index < handle.Entries.Count; index++)
                    {
                        ZipArchiveEntry entry = handle.Entries[index];
                        string name = entry.FullName;
                        if (string.IsNullOrEmpty(name)
                            || name.EndsWith("/", StringComparison.Ordinal)
                            || name.EndsWith("\\", StringComparison.Ordinal))
                        {
                            continue;
                        }
                        try
                        {
                            string normalized = NormalizeVfs(name);
                            entries.Add(normalized);
                            if (normalized.StartsWith(
                                "resource/", StringComparison.Ordinal))
                            {
                                continue;
                            }
                            if (resourceMounted || StartsWithResourceRoot(normalized))
                            {
                                // 保留原始路径的同时补充真实 VFS 挂载路径。
                                entries.Add("resource/" + normalized);
                            }
                        }
                        catch (UnsafePathException ex)
                        {
                            warnings.Add(archive + "：" + ex.Message);
                        }
                    }
                }
            }
            catch (InvalidDataException ex)
            {
                warnings.Add(archive + "：归档无法读取（" + ex.Message + "）");
            }
            catch (IOException ex)
            {
                warnings.Add(archive + "：归档无法读取（" + ex.Message + "）");
            }
            catch (UnauthorizedAccessException ex)
            {
                warnings.Add(archive + "：归档无法读取（" + ex.Message + "）");
            }
            catch (NotSupportedException ex)
            {
                warnings.Add(archive + "：归档无法读取（" + ex.Message + "）");
            }
        }

        /// <summary>判断规范化路径是否以 GoH 常见资源根目录开头。</summary>
        /// <param name="path">小写正斜杠路径。</param>
        /// <returns>属于资源根时返回 true。</returns>
        private static bool StartsWithResourceRoot(string path)
        {
            for (int index = 0; index < ResourceRoots.Length; index++)
            {
                if (path.StartsWith(ResourceRoots[index], StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>把资源 VFS 路径映射到 M1-M6；未知路径返回 null。</summary>
        /// <param name="path">小写 VFS 路径。</param>
        /// <returns>模块代码或 null。</returns>
        private static string ClassifyPath(string path)
        {
            if (path.StartsWith("resource/set/environment/", StringComparison.Ordinal))
            {
                return "M1";
            }
            if (string.Equals(
                path, "resource/set/entitymanager.set", StringComparison.Ordinal))
            {
                return "M2";
            }
            if (string.Equals(
                path, "resource/set/interaction_entity/skirmish.inc",
                StringComparison.Ordinal))
            {
                return "M3";
            }
            if (path.StartsWith("resource/set/grass/", StringComparison.Ordinal))
            {
                return "M4";
            }
            if (path.StartsWith("resource/set/level_of_detail", StringComparison.Ordinal))
            {
                return "M5";
            }
            if (string.Equals(
                path, "resource/set/fxmanager.set", StringComparison.Ordinal))
            {
                return "M6";
            }
            return null;
        }

        /// <summary>保存待扫描模组的来源、名称与目录。</summary>
        private sealed class CandidateMod
        {
            /// <summary>创建候选模组。</summary>
            /// <param name="name">可读名称。</param>
            /// <param name="source">来源文本。</param>
            /// <param name="directory">目录绝对路径。</param>
            public CandidateMod(string name, string source, string directory)
            {
                Name = name;
                Source = source;
                Directory = directory;
            }

            /// <summary>可读名称。</summary>
            public string Name { get; private set; }

            /// <summary>来源文本 local 或 workshop。</summary>
            public string Source { get; private set; }

            /// <summary>目录绝对路径。</summary>
            public string Directory { get; private set; }
        }
    }
}
