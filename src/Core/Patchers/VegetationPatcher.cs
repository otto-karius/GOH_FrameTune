using System;
using System.Collections.Generic;
using System.Text;
using GohFrameTune.Core;

namespace GohFrameTune.Core.Patchers
{
    /// <summary>
    /// 模块 3：白名单植被稀疏事件追加补丁。
    /// </summary>
    public static class VegetationPatcher
    {
        /// <summary>幂等锁标记；文件一旦包含该标记就不再追加。</summary>
        public const string Marker = "fps_thin_checked";

        private sealed class VegetationTarget
        {
            public string Entity;
            public string Attribute;
            public string Label;
        }

        private static readonly VegetationTarget[] Targets = new VegetationTarget[]
        {
            NewTarget("tree", "tree_delete_prob", "树木"),
            NewTarget("bush", "bush_delete_prob", "灌木"),
            NewTarget("mossy_rock2d", "mossy_rock2d_prob", "苔藓岩石 2D"),
            NewTarget("mossy_rock2e", "mossy_rock2e_prob", "苔藓岩石 2E"),
            NewTarget("rocks_small", "rocks_small_prob", "小型岩石"),
            NewTarget("rocks_small_spread", "rocks_small_spread_prob", "散布小型岩石")
        };

        /// <summary>构造一个白名单植被目标。</summary>
        /// <param name="entity">实体名。</param>
        /// <param name="attribute">概率配置属性名。</param>
        /// <param name="label">中文标签。</param>
        /// <returns>目标描述。</returns>
        private static VegetationTarget NewTarget(
            string entity, string attribute, string label)
        {
            VegetationTarget target = new VegetationTarget();
            target.Entity = entity;
            target.Attribute = attribute;
            target.Label = label;
            return target;
        }

        /// <summary>返回指定白名单目标的删除概率。</summary>
        /// <param name="cfg">植被配置。</param>
        /// <param name="attribute">概率配置属性名。</param>
        /// <returns>删除概率。</returns>
        private static double GetProbability(VegetationConfig cfg, string attribute)
        {
            switch (attribute)
            {
                case "tree_delete_prob":
                    return cfg.TreeDeleteProb;
                case "bush_delete_prob":
                    return cfg.BushDeleteProb;
                case "mossy_rock2d_prob":
                    return cfg.MossyRock2dProb;
                case "mossy_rock2e_prob":
                    return cfg.MossyRock2eProb;
                case "rocks_small_prob":
                    return cfg.RocksSmallProb;
                case "rocks_small_spread_prob":
                    return cfg.RocksSmallSpreadProb;
                default:
                    throw new InvalidOperationException("未知植被目标：" + attribute);
            }
        }

        /// <summary>判断模块是否启用且至少一个概率为正。</summary>
        /// <param name="cfg">植被配置。</param>
        /// <returns>需要追加时返回 true。</returns>
        public static bool IsActive(VegetationConfig cfg)
        {
            if (cfg == null || !cfg.Enabled)
            {
                return false;
            }
            for (int index = 0; index < Targets.Length; index++)
            {
                if (GetProbability(cfg, Targets[index].Attribute) > 0.0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>生成延迟包装，staggered 使用双段延迟参数。</summary>
        /// <param name="cfg">植被配置。</param>
        /// <param name="probability">删除概率。</param>
        /// <param name="newline">目标文件换行符。</param>
        /// <returns>延迟表达式文本。</returns>
        private static string DelayExpression(
            VegetationConfig cfg, double probability, string newline)
        {
            string prefix = string.Equals(
                cfg.DelayMode, "staggered", StringComparison.Ordinal)
                ? "0.25 0.2" : "0.01";
            return "{delay " + prefix + newline
                + "\t\t\t\t{if rand " + PatchUtils.FormatNumber(probability)
                + " {delete}}" + newline
                + "\t\t\t}";
        }

        /// <summary>生成单个幂等锁保护的白名单植被块。</summary>
        /// <param name="target">植被目标。</param>
        /// <param name="cfg">植被配置。</param>
        /// <param name="probability">删除概率。</param>
        /// <param name="newline">目标文件换行符。</param>
        /// <returns>完整块文本。</returns>
        private static string BuildBlock(
            VegetationTarget target, VegetationConfig cfg,
            double probability, string newline)
        {
            return "; " + target.Label + "按概率稀疏，锁防止重复判定。" + newline
                + "{\"" + target.Entity + "\"" + newline
                + "\t{on spawn" + newline
                + "\t\t{if not tagged \"" + Marker + "\"" + newline
                + "\t\t\t{tags add \"" + Marker + "\"}" + newline
                + "\t\t\t" + DelayExpression(cfg, probability, newline) + newline
                + "\t\t}" + newline
                + "\t}" + newline
                + "}" + newline;
        }

        /// <summary>在 skirmish.inc 原文末尾追加稀疏块。</summary>
        /// <param name="rawBytes">原始 GEM 字节。</param>
        /// <param name="cfg">植被配置。</param>
        /// <returns>补丁后的字节；未激活或已带锁标记时原样返回。</returns>
        public static byte[] PatchVegetationFile(byte[] rawBytes, VegetationConfig cfg)
        {
            if (rawBytes == null)
            {
                throw new ArgumentNullException("rawBytes");
            }
            if (cfg == null)
            {
                throw new ArgumentNullException("cfg");
            }
            if (!IsActive(cfg))
            {
                return rawBytes;
            }
            string newline;
            string text = PatchUtils.DecodeGem(rawBytes, out newline);
            if (text.IndexOf(Marker, StringComparison.Ordinal) >= 0)
            {
                return rawBytes;
            }
            StringBuilder blocks = new StringBuilder();
            for (int index = 0; index < Targets.Length; index++)
            {
                VegetationTarget target = Targets[index];
                double probability = GetProbability(cfg, target.Attribute);
                if (probability > 0.0)
                {
                    blocks.Append(BuildBlock(target, cfg, probability, newline));
                }
            }
            if (!text.EndsWith("\n", StringComparison.Ordinal)
                && !text.EndsWith("\r", StringComparison.Ordinal))
            {
                text = text + newline;
            }
            string added = newline + "; GOH FrameTune 植被稀疏开始。" + newline
                + newline + blocks.ToString();
            return PatchUtils.EncodeGem(text + added);
        }
    }
}
