using System;
using System.Collections.Generic;
using System.Text;
using GohFrameTune.Core;

namespace GohFrameTune.Core.Patchers
{
    /// <summary>
    /// 模块 4 与模块 5：草地距离、密度和安全装饰 LOD 协同补丁。
    /// </summary>
    public static class GrassLodPatcher
    {
        /// <summary>三个同步草地距离的 LOD 文件。</summary>
        public static readonly string[] LodGrassPaths = new string[]
        {
            "set/level_of_detail.inc",
            "set/level_of_detail_manual.set",
            "set/level_of_detail_zoom.set"
        };

        /// <summary>三个需要缩放密度的草地定义文件。</summary>
        public static readonly string[] GrassPaths = new string[]
        {
            "set/grass/ostfront.inc",
            "set/grass/finland.inc",
            "set/grass/west.inc"
        };

        /// <summary>同步 GrassDistance、GrassThinnerDepth 与可选 GrassFadeDepth。</summary>
        /// <param name="root">LOD AST 根节点。</param>
        /// <param name="cfg">完整配置。</param>
        /// <param name="patcher">当前补丁集合。</param>
        private static void PatchGrassValues(
            GemNode root, FrameTuneConfig cfg, SpanPatcher patcher)
        {
            if (!cfg.Grass.Enabled)
            {
                return;
            }
            int distance = cfg.Grass.GrassDistance;
            bool found = false;
            foreach (GemNode node in root.Walk())
            {
                if (string.Equals(node.Key, "GrassDistance", StringComparison.Ordinal))
                {
                    PatchUtils.ReplaceScalar(patcher, node, distance);
                    found = true;
                }
                else if (string.Equals(
                    node.Key, "GrassThinnerDepth", StringComparison.Ordinal))
                {
                    int current = PatchUtils.NodeInteger(node);
                    PatchUtils.ReplaceScalar(patcher, node, Math.Min(current, distance));
                }
                else if (string.Equals(
                    node.Key, "GrassFadeDepth", StringComparison.Ordinal) && distance == 0)
                {
                    PatchUtils.ReplaceScalar(patcher, node, 0);
                }
            }
            if (!found)
            {
                throw new InvalidOperationException("LOD 文件缺少 GrassDistance");
            }
        }

        /// <summary>判断草地定义是否包含 dummygrass 模型。</summary>
        /// <param name="definition">草地定义节点。</param>
        /// <returns>包含时返回 true。</returns>
        private static bool DefinitionHasDummyGrass(GemNode definition)
        {
            GemNode models = definition.Child("models");
            return models != null && PatchUtils.ContainsToken(models, "dummygrass");
        }

        /// <summary>缩放非 dummygrass 草地的 density 值。</summary>
        /// <param name="root">AST 根节点。</param>
        /// <param name="cfg">完整配置。</param>
        /// <param name="patcher">当前补丁集合。</param>
        private static void PatchGrassDensity(
            GemNode root, FrameTuneConfig cfg, SpanPatcher patcher)
        {
            if (!cfg.Grass.Enabled || cfg.Grass.DensityScale >= 1.0)
            {
                return;
            }
            foreach (GemNode density in root.Walk())
            {
                if (!string.Equals(density.Key, "density", StringComparison.Ordinal))
                {
                    continue;
                }
                GemNode definition = density.Parent;
                if (definition == null || DefinitionHasDummyGrass(definition))
                {
                    continue;
                }
                double original = PatchUtils.NodeNumber(density);
                double scaled = Math.Max(0.01,
                    Math.Round(original * cfg.Grass.DensityScale, 4,
                        MidpointRounding.ToEven));
                PatchUtils.ReplaceScalar(patcher, density, scaled);
            }
        }

        /// <summary>缩放单个草地文件中的非 dummygrass 密度。</summary>
        /// <param name="rawBytes">原始 GEM 字节。</param>
        /// <param name="cfg">完整配置。</param>
        /// <returns>补丁后的字节；未启用或无需缩放时原样返回。</returns>
        public static byte[] PatchGrassFile(byte[] rawBytes, FrameTuneConfig cfg)
        {
            if (rawBytes == null)
            {
                throw new ArgumentNullException("rawBytes");
            }
            if (cfg == null)
            {
                throw new ArgumentNullException("cfg");
            }
            if (!cfg.Grass.Enabled || cfg.Grass.DensityScale >= 1.0)
            {
                return rawBytes;
            }
            string text = PatchUtils.DecodeGem(rawBytes);
            GemNode root = GemParser.Parse(text);
            SpanPatcher patcher = new SpanPatcher(text);
            PatchGrassDensity(root, cfg, patcher);
            return PatchUtils.EncodeGem(patcher.Apply());
        }

        /// <summary>返回类块下按源码顺序排列的 distance 子节点。</summary>
        /// <param name="classNode">LOD 类块。</param>
        /// <returns>按起始位置排序的 distance 节点。</returns>
        private static List<GemNode> DistanceNodes(GemNode classNode)
        {
            List<GemNode> distances = classNode.ChildrenNamed("distance");
            distances.Sort(delegate(GemNode left, GemNode right)
            {
                return left.Start.CompareTo(right.Start);
            });
            return distances;
        }

        /// <summary>提取 distance 内的 d/d2 整数值块。</summary>
        /// <param name="distance">distance 节点。</param>
        /// <returns>按遍历顺序排列的 d/d2 节点。</returns>
        private static List<GemNode> NumericLodTokens(GemNode distance)
        {
            List<GemNode> result = new List<GemNode>();
            foreach (GemNode node in distance.Walk())
            {
                if (ReferenceEquals(node, distance))
                {
                    continue;
                }
                if (string.Equals(node.Kind, "paren", StringComparison.Ordinal)
                    && (string.Equals(node.Key, "d", StringComparison.Ordinal)
                        || string.Equals(node.Key, "d2", StringComparison.Ordinal)))
                {
                    result.Add(node);
                }
            }
            return result;
        }

        /// <summary>缩放安全装饰 LOD，并向首个 LOD1 注入材质抑制项。</summary>
        /// <param name="root">AST 根节点。</param>
        /// <param name="text">完整原文，用于定位注入缩进。</param>
        /// <param name="cfg">完整配置。</param>
        /// <param name="patcher">当前补丁集合。</param>
        private static void PatchSafeLod(
            GemNode root, string text, FrameTuneConfig cfg, SpanPatcher patcher)
        {
            if (!cfg.Lod.Enabled)
            {
                return;
            }
            Dictionary<string, GemNode> safe = PatchUtils.ClassNodes(
                root, LodConfig.SafeDecorLodClasses);
            for (int nameIndex = 0;
                nameIndex < LodConfig.SafeDecorLodClasses.Count; nameIndex++)
            {
                string className = LodConfig.SafeDecorLodClasses[nameIndex];
                GemNode classNode = safe[className];
                List<GemNode> distances = DistanceNodes(classNode);
                int previous = 0;
                for (int index = 0; index < distances.Count; index++)
                {
                    GemNode distance = distances[index];
                    List<GemNode> numbers = NumericLodTokens(distance);
                    if (numbers.Count != 1)
                    {
                        throw new InvalidOperationException(
                            classNode.Key + " 的 LOD 阶段必须恰有一个 d/d2");
                    }
                    GemNode numberNode = numbers[0];
                    int current = PatchUtils.NodeInteger(numberNode);
                    if (cfg.Lod.DecorDistanceScale < 1.0)
                    {
                        int scaled = Math.Max(100, (int)Math.Round(
                            current * cfg.Lod.DecorDistanceScale,
                            MidpointRounding.ToEven));
                        if (scaled <= previous)
                        {
                            scaled = previous + 10;
                        }
                        PatchUtils.ReplaceScalar(patcher, numberNode, scaled);
                        previous = scaled;
                    }
                    else
                    {
                        previous = current;
                    }
                }
                if (distances.Count == 0)
                {
                    throw new InvalidOperationException(classNode.Key + " 缺少 LOD distance");
                }

                GemNode first = distances[0];
                HashSet<string> existing = new HashSet<string>(StringComparer.Ordinal);
                for (int index = 0; index < first.Children.Count; index++)
                {
                    existing.Add(first.Children[index].Key);
                }
                List<string> additions = new List<string>();
                if (cfg.Lod.StripDecorBumpParallax)
                {
                    if (!existing.Contains("NoParallax"))
                    {
                        additions.Add("NoParallax");
                    }
                    if (!existing.Contains("NoBump"))
                    {
                        additions.Add("NoBump");
                    }
                }
                if (cfg.Lod.StripDecorCastShadow && !existing.Contains("NoCastShadow"))
                {
                    additions.Add("NoCastShadow");
                }
                if (additions.Count > 0)
                {
                    int closeStart = first.End - 1;
                    int closeLineStart = closeStart > 0
                        ? text.LastIndexOf('\n', closeStart - 1) + 1 : 0;
                    string closeIndent = PatchUtils.LineIndent(text, closeStart);
                    string childIndent = closeIndent + "\t";
                    string newline = text.IndexOf("\r\n", StringComparison.Ordinal) >= 0
                        ? "\r\n" : "\n";
                    StringBuilder inserted = new StringBuilder();
                    for (int index = 0; index < additions.Count; index++)
                    {
                        inserted.Append(childIndent);
                        inserted.Append('{');
                        inserted.Append(additions[index]);
                        inserted.Append('}');
                        inserted.Append(newline);
                    }
                    patcher.Add(closeLineStart, closeLineStart, inserted.ToString());
                }
            }
        }

        /// <summary>提取每个锁定作战 LOD 类的完整源码切片。</summary>
        /// <param name="text">完整 LOD 文本。</param>
        /// <returns>类名到源码切片的映射。</returns>
        private static Dictionary<string, string> LockedSlices(string text)
        {
            GemNode root = GemParser.Parse(text);
            Dictionary<string, GemNode> locked = PatchUtils.ClassNodes(
                root, LodConfig.LockedCombatLodClasses);
            Dictionary<string, string> slices =
                new Dictionary<string, string>(StringComparer.Ordinal);
            for (int index = 0;
                index < LodConfig.LockedCombatLodClasses.Count; index++)
            {
                string name = LodConfig.LockedCombatLodClasses[index];
                GemNode node = locked[name];
                slices[name] = text.Substring(node.Start, node.End - node.Start);
            }
            return slices;
        }

        /// <summary>比较两组锁定 LOD 源码切片是否逐字节一致。</summary>
        /// <param name="left">补丁前切片。</param>
        /// <param name="right">补丁后切片。</param>
        /// <returns>完全一致时返回 true。</returns>
        private static bool LockedSlicesEqual(
            Dictionary<string, string> left, Dictionary<string, string> right)
        {
            if (left.Count != right.Count)
            {
                return false;
            }
            foreach (KeyValuePair<string, string> pair in left)
            {
                string other;
                if (!right.TryGetValue(pair.Key, out other)
                    || !string.Equals(pair.Value, other, StringComparison.Ordinal))
                {
                    return false;
                }
            }
            return true;
        }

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

        /// <summary>在同一补丁集合中处理 LOD 文件内的草地与安全装饰项。</summary>
        /// <param name="rawBytes">原始 GEM 字节。</param>
        /// <param name="cfg">完整配置。</param>
        /// <returns>补丁后的字节；两者均未启用时原样返回。</returns>
        public static byte[] PatchLevelOfDetailInc(byte[] rawBytes, FrameTuneConfig cfg)
        {
            if (rawBytes == null)
            {
                throw new ArgumentNullException("rawBytes");
            }
            if (cfg == null)
            {
                throw new ArgumentNullException("cfg");
            }
            if (!cfg.Grass.Enabled && !cfg.Lod.Enabled)
            {
                return rawBytes;
            }
            string text = PatchUtils.DecodeGem(rawBytes);
            GemNode root = GemParser.Parse(text);
            Dictionary<string, string> lockedBefore = cfg.Lod.Enabled
                ? LockedSlices(text) : null;
            SpanPatcher patcher = new SpanPatcher(text);
            PatchGrassValues(root, cfg, patcher);
            PatchSafeLod(root, text, cfg, patcher);
            string output = patcher.Apply();
            if (cfg.Lod.Enabled && !LockedSlicesEqual(LockedSlices(output), lockedBefore))
            {
                throw new InvalidOperationException(
                    "14 个作战锁定 LOD 类发生了字节变化");
            }
            return PatchUtils.EncodeGem(output);
        }

        /// <summary>处理 manual/zoom LOD 文件中的草地距离项。</summary>
        /// <param name="rawBytes">原始 GEM 字节。</param>
        /// <param name="cfg">完整配置。</param>
        /// <returns>补丁后的字节；草地未启用时原样返回。</returns>
        public static byte[] PatchLodAliasFile(byte[] rawBytes, FrameTuneConfig cfg)
        {
            if (rawBytes == null)
            {
                throw new ArgumentNullException("rawBytes");
            }
            if (cfg == null)
            {
                throw new ArgumentNullException("cfg");
            }
            if (!cfg.Grass.Enabled)
            {
                return rawBytes;
            }
            string text = PatchUtils.DecodeGem(rawBytes);
            GemNode root = GemParser.Parse(text);
            SpanPatcher patcher = new SpanPatcher(text);
            PatchGrassValues(root, cfg, patcher);
            return PatchUtils.EncodeGem(patcher.Apply());
        }

        /// <summary>列出模块 4 与模块 5 可能输出的全部 VFS 路径。</summary>
        /// <returns>六个目标路径。</returns>
        public static List<string> IterGrassLodTargets()
        {
            List<string> targets = new List<string>();
            targets.AddRange(LodGrassPaths);
            targets.AddRange(GrassPaths);
            return targets;
        }

        /// <summary>读取源文件并生成确有字节变化的草地与 LOD 文件。</summary>
        /// <param name="cfg">完整配置。</param>
        /// <param name="reader">只读 gamelogic.pak 读取器。</param>
        /// <returns>有变化的 VFS 路径到字节的映射。</returns>
        public static Dictionary<string, byte[]> GenerateGrassLodFiles(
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
            Dictionary<string, byte[]> outputs =
                new Dictionary<string, byte[]>(StringComparer.Ordinal);
            for (int index = 0; index < LodGrassPaths.Length; index++)
            {
                string name = LodGrassPaths[index];
                byte[] original = reader.ReadBytes(name);
                byte[] patched = name.EndsWith(
                    "level_of_detail.inc", StringComparison.Ordinal)
                    ? PatchLevelOfDetailInc(original, cfg)
                    : PatchLodAliasFile(original, cfg);
                if (!ByteArraysEqual(patched, original))
                {
                    outputs[name] = patched;
                }
            }
            for (int index = 0; index < GrassPaths.Length; index++)
            {
                string name = GrassPaths[index];
                byte[] original = reader.ReadBytes(name);
                byte[] patched = PatchGrassFile(original, cfg);
                if (!ByteArraysEqual(patched, original))
                {
                    outputs[name] = patched;
                }
            }
            return outputs;
        }
    }
}
