using System;
using System.Collections.Generic;
using GohFrameTune.Core.Patchers;

namespace GohFrameTune.Core
{
    /// <summary>
    /// 记录生成过程中扫描、输出与跳过统计。
    /// </summary>
    public sealed class GenerationReport
    {
        /// <summary>创建不可变统计报告。</summary>
        /// <param name="scannedFiles">扫描的源文件数。</param>
        /// <param name="generatedFiles">实际输出的文件数。</param>
        /// <param name="unchangedFiles">扫描后无字节变化的文件数。</param>
        /// <param name="totalBytes">输出文件总字节数。</param>
        public GenerationReport(
            int scannedFiles, int generatedFiles, int unchangedFiles, int totalBytes)
        {
            ScannedFiles = scannedFiles;
            GeneratedFiles = generatedFiles;
            UnchangedFiles = unchangedFiles;
            TotalBytes = totalBytes;
        }

        /// <summary>扫描的源文件数。</summary>
        public int ScannedFiles { get; private set; }

        /// <summary>实际输出的文件数。</summary>
        public int GeneratedFiles { get; private set; }

        /// <summary>扫描后无字节变化的文件数。</summary>
        public int UnchangedFiles { get; private set; }

        /// <summary>输出文件总字节数。</summary>
        public int TotalBytes { get; private set; }
    }

    /// <summary>
    /// 以资源相对路径到字节的映射提供 mod 文件，并附带生成统计。
    /// </summary>
    public sealed class GeneratedModFiles : Dictionary<string, byte[]>
    {
        /// <summary>保存文件映射与不可变报告。</summary>
        /// <param name="items">资源相对路径到字节的映射。</param>
        /// <param name="report">生成统计。</param>
        public GeneratedModFiles(
            IDictionary<string, byte[]> items, GenerationReport report)
            : base(items, StringComparer.Ordinal)
        {
            Report = report;
        }

        /// <summary>返回不可变生成统计。</summary>
        public GenerationReport Report { get; private set; }
    }

    /// <summary>
    /// FrameTune 补丁器统一规划与生成入口。
    /// </summary>
    public static class GenerationPipeline
    {
        /// <summary>比较两个字节数组内容是否完全相同。</summary>
        /// <param name="left">左数组。</param>
        /// <param name="right">右数组。</param>
        /// <returns>长度与内容均一致时返回 true。</returns>
        private static bool ByteArraysEqual(byte[] left, byte[] right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }
            if (left == null || right == null || left.Length != right.Length)
            {
                return false;
            }
            for (int index = 0; index < left.Length; index++)
            {
                if (left[index] != right[index])
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>登记单个有变化的输出，返回未变计数。</summary>
        /// <param name="name">VFS 路径。</param>
        /// <param name="original">原始字节。</param>
        /// <param name="patched">补丁后字节。</param>
        /// <param name="outputs">输出映射。</param>
        /// <returns>无变化时返回 1，否则返回 0。</returns>
        private static int AddSingleOutput(
            string name, byte[] original, byte[] patched,
            Dictionary<string, byte[]> outputs)
        {
            if (ByteArraysEqual(original, patched))
            {
                return 1;
            }
            outputs[name] = patched;
            return 0;
        }

        /// <summary>
        /// 从只读 gamelogic.pak 生成 mod 内 resource 相对路径到字节的映射。
        /// </summary>
        /// <param name="cfg">完整配置。</param>
        /// <param name="reader">只读 gamelogic.pak 读取器。</param>
        /// <returns>带统计的生成结果。</returns>
        public static GeneratedModFiles GenerateModFiles(
            FrameTuneConfig cfg, PakReader reader)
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
            Dictionary<string, byte[]> outputs =
                new Dictionary<string, byte[]>(StringComparer.Ordinal);
            int scanned = 0;
            int unchanged = 0;

            if (cfg.Env.Enabled)
            {
                List<string> environmentNames = reader.ListFiles("set/environment");
                for (int index = 0; index < environmentNames.Count; index++)
                {
                    string name = environmentNames[index];
                    if (!EnvPatcher.ShouldPatchEnvPath(name, cfg.Env))
                    {
                        continue;
                    }
                    scanned++;
                    byte[] original = reader.ReadBytes(name);
                    byte[] patched = EnvPatcher.PatchEnvFile(original, cfg.Env);
                    if (ByteArraysEqual(original, patched))
                    {
                        unchanged++;
                    }
                    else
                    {
                        outputs[name] = patched;
                    }
                }
            }

            if (cfg.EntityManager.Enabled)
            {
                scanned++;
                string name = "set/entitymanager.set";
                byte[] original = reader.ReadBytes(name);
                byte[] patched = EntityManagerPatcher.PatchEntityManagerFile(
                    original, cfg.EntityManager);
                unchanged += AddSingleOutput(name, original, patched, outputs);
            }

            if (cfg.FxManager.Enabled)
            {
                scanned++;
                string name = "set/fxmanager.set";
                byte[] original = reader.ReadBytes(name);
                byte[] patched = FxManagerPatcher.PatchFxManagerFile(
                    original, cfg.FxManager);
                unchanged += AddSingleOutput(name, original, patched, outputs);
            }

            if (VegetationPatcher.IsActive(cfg.Vegetation))
            {
                scanned++;
                string name = "set/interaction_entity/skirmish.inc";
                byte[] original = reader.ReadBytes(name);
                byte[] patched = VegetationPatcher.PatchVegetationFile(
                    original, cfg.Vegetation);
                unchanged += AddSingleOutput(name, original, patched, outputs);
            }

            if (cfg.Grass.Enabled || cfg.Lod.Enabled)
            {
                scanned += 6;
                Dictionary<string, byte[]> grassLod =
                    GrassLodPatcher.GenerateGrassLodFiles(cfg, reader);
                foreach (KeyValuePair<string, byte[]> pair in grassLod)
                {
                    outputs[pair.Key] = pair.Value;
                }
                unchanged += 6 - grassLod.Count;
            }

            Dictionary<string, byte[]> wrapped =
                new Dictionary<string, byte[]>(StringComparer.Ordinal);
            int totalBytes = 0;
            foreach (KeyValuePair<string, byte[]> pair in outputs)
            {
                wrapped["resource/" + pair.Key] = pair.Value;
                totalBytes += pair.Value.Length;
            }
            GenerationReport report = new GenerationReport(
                scanned, wrapped.Count, unchanged, totalBytes);
            return new GeneratedModFiles(wrapped, report);
        }

        /// <summary>执行无写入规划并返回精确的 resource VFS 输出路径。</summary>
        /// <param name="cfg">完整配置。</param>
        /// <param name="reader">只读 gamelogic.pak 读取器。</param>
        /// <returns>按键升序排列的输出路径。</returns>
        public static List<string> PlanVfsPaths(FrameTuneConfig cfg, PakReader reader)
        {
            GeneratedModFiles generated = GenerateModFiles(cfg, reader);
            List<string> paths = new List<string>(generated.Keys);
            paths.Sort(StringComparer.Ordinal);
            return paths;
        }
    }
}
