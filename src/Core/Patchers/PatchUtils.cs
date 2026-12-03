using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace GohFrameTune.Core.Patchers
{
    /// <summary>
    /// 补丁器共享的 GEM 节点、数值读取、格式化与整行删除工具。
    /// </summary>
    public static class PatchUtils
    {
        private static readonly Regex IntegerPattern = new Regex(
            "^-?(?:0|[1-9][0-9]*)$", RegexOptions.CultureInvariant);

        /// <summary>
        /// 验证 GEM 字节并返回文本及其换行风格。
        /// </summary>
        /// <param name="rawBytes">原始 GEM 字节。</param>
        /// <param name="newline">输出检测到的换行符。</param>
        /// <returns>无 BOM 的 UTF-8 文本。</returns>
        public static string DecodeGem(byte[] rawBytes, out string newline)
        {
            string text = GemParser.DecodeUtf8(rawBytes);
            newline = text.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";
            return text;
        }

        /// <summary>验证 GEM 字节并返回文本，不关心换行风格。</summary>
        /// <param name="rawBytes">原始 GEM 字节。</param>
        /// <returns>无 BOM 的 UTF-8 文本。</returns>
        public static string DecodeGem(byte[] rawBytes)
        {
            string newline;
            return DecodeGem(rawBytes, out newline);
        }

        /// <summary>把补丁后的文本编码为不带 BOM 的 UTF-8。</summary>
        /// <param name="text">完整文本。</param>
        /// <returns>UTF-8 字节。</returns>
        public static byte[] EncodeGem(string text)
        {
            return new System.Text.UTF8Encoding(false).GetBytes(text);
        }

        /// <summary>
        /// 取得必需子节点，缺失时给出明确中文错误。
        /// </summary>
        /// <param name="node">父节点。</param>
        /// <param name="key">子节点键名。</param>
        /// <param name="context">错误上下文。</param>
        /// <returns>匹配的直接子节点。</returns>
        public static GemNode RequireChild(GemNode node, string key, string context)
        {
            if (node == null)
            {
                throw new InvalidOperationException(context + " 不存在");
            }
            GemNode child = node.Child(key);
            if (child == null)
            {
                throw new InvalidOperationException(context + " 缺少 " + key + " 块");
            }
            return child;
        }

        /// <summary>沿直接子节点路径查找块。</summary>
        /// <param name="node">起始节点。</param>
        /// <param name="keys">逐级键名。</param>
        /// <param name="context">错误上下文。</param>
        /// <returns>末端子节点。</returns>
        public static GemNode Descend(GemNode node, string[] keys, string context)
        {
            GemNode current = node;
            for (int index = 0; index < keys.Length; index++)
            {
                current = RequireChild(current, keys[index], context);
            }
            return current;
        }

        /// <summary>返回 token 的逻辑值。</summary>
        /// <param name="token">待处理 token。</param>
        /// <returns>去引号后的值。</returns>
        public static string TokenValue(GemToken token)
        {
            return GemParser.Unquote(token);
        }

        /// <summary>读取只有一个参数的块值。</summary>
        /// <param name="node">目标块。</param>
        /// <returns>唯一的参数逻辑值。</returns>
        public static string NodeScalar(GemNode node)
        {
            if (node.Args.Count != 1)
            {
                throw new InvalidOperationException(
                    node.Key + " 块必须恰好有一个参数");
            }
            return TokenValue(node.Args[0]);
        }

        /// <summary>读取严格整数块值。</summary>
        /// <param name="node">目标块。</param>
        /// <returns>整数参数。</returns>
        public static int NodeInteger(GemNode node)
        {
            string value = NodeScalar(node);
            if (!IntegerPattern.IsMatch(value))
            {
                throw new InvalidOperationException(
                    node.Key + " 的参数不是整数：" + value);
            }
            int parsed;
            if (!int.TryParse(value, NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out parsed))
            {
                throw new InvalidOperationException(
                    node.Key + " 的整数超出范围：" + value);
            }
            return parsed;
        }

        /// <summary>读取有限浮点块值。</summary>
        /// <param name="node">目标块。</param>
        /// <returns>有限浮点参数。</returns>
        public static double NodeNumber(GemNode node)
        {
            string value = NodeScalar(node);
            double parsed;
            if (!double.TryParse(value, NumberStyles.Float,
                CultureInfo.InvariantCulture, out parsed))
            {
                throw new InvalidOperationException(
                    node.Key + " 的参数不是数值：" + value);
            }
            if (double.IsNaN(parsed) || double.IsInfinity(parsed))
            {
                throw new InvalidOperationException(
                    node.Key + " 的参数必须是有限数：" + value);
            }
            return parsed;
        }

        /// <summary>生成稳定、无科学计数法的紧凑十进制文本。</summary>
        /// <param name="value">整数值。</param>
        /// <returns>十进制文本。</returns>
        public static string FormatNumber(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>生成稳定、无科学计数法的紧凑十进制文本。</summary>
        /// <param name="value">浮点值。</param>
        /// <returns>十进制文本。</returns>
        public static string FormatNumber(double value)
        {
            return NumberText.FormatNumber(value);
        }

        /// <summary>替换单参数块的参数 token。</summary>
        /// <param name="patcher">当前补丁集合。</param>
        /// <param name="node">目标块。</param>
        /// <param name="value">新数值。</param>
        public static void ReplaceScalar(SpanPatcher patcher, GemNode node, int value)
        {
            ReplaceScalar(patcher, node, FormatNumber(value));
        }

        /// <summary>替换单参数块的参数 token。</summary>
        /// <param name="patcher">当前补丁集合。</param>
        /// <param name="node">目标块。</param>
        /// <param name="value">新数值。</param>
        public static void ReplaceScalar(SpanPatcher patcher, GemNode node, double value)
        {
            ReplaceScalar(patcher, node, FormatNumber(value));
        }

        /// <summary>替换单参数块的参数 token。</summary>
        /// <param name="patcher">当前补丁集合。</param>
        /// <param name="node">目标块。</param>
        /// <param name="text">替换文本。</param>
        public static void ReplaceScalar(SpanPatcher patcher, GemNode node, string text)
        {
            if (node.Args.Count != 1)
            {
                throw new InvalidOperationException(
                    node.Key + " 块必须恰好有一个参数");
            }
            GemToken token = node.Args[0];
            patcher.Add(token.Start, token.End, text);
        }

        /// <summary>删除节点所在的整行，包含缩进与行尾换行。</summary>
        /// <param name="patcher">当前补丁集合。</param>
        /// <param name="node">目标块。</param>
        public static void DeleteWholeLine(SpanPatcher patcher, GemNode node)
        {
            patcher.Add(node.LineStart, node.LineEnd, string.Empty);
        }

        /// <summary>解码 GEM 并返回文本、换行风格和 AST 根节点。</summary>
        /// <param name="rawBytes">原始 GEM 字节。</param>
        /// <param name="newline">输出检测到的换行符。</param>
        /// <returns>AST 根节点。</returns>
        public static GemNode ParseRoot(byte[] rawBytes, out string newline)
        {
            string text = DecodeGem(rawBytes, out newline);
            return GemParser.Parse(text);
        }

        /// <summary>从顶层查找指定类块并要求每类恰好出现一次。</summary>
        /// <param name="root">AST 根节点。</param>
        /// <param name="names">类名列表。</param>
        /// <returns>类名到节点的映射。</returns>
        public static Dictionary<string, GemNode> ClassNodes(
            GemNode root, IList<string> names)
        {
            Dictionary<string, GemNode> result =
                new Dictionary<string, GemNode>(StringComparer.Ordinal);
            for (int nameIndex = 0; nameIndex < names.Count; nameIndex++)
            {
                string name = names[nameIndex];
                List<GemNode> matches = new List<GemNode>();
                for (int index = 0; index < root.Children.Count; index++)
                {
                    GemNode node = root.Children[index];
                    if (string.Equals(node.Kind, "brace", StringComparison.Ordinal)
                        && string.Equals(node.Identifier, name, StringComparison.Ordinal))
                    {
                        matches.Add(node);
                    }
                }
                if (matches.Count != 1)
                {
                    throw new InvalidOperationException(
                        "LOD 类 " + name + " 应恰好出现一次，实际 "
                        + matches.Count.ToString(CultureInfo.InvariantCulture) + " 次");
                }
                result[name] = matches[0];
            }
            return result;
        }

        /// <summary>检查节点及其后代是否包含指定逻辑 token。</summary>
        /// <param name="node">起始节点。</param>
        /// <param name="value">目标逻辑值。</param>
        /// <returns>存在时返回 true。</returns>
        public static bool ContainsToken(GemNode node, string value)
        {
            foreach (GemNode current in node.Walk())
            {
                for (int index = 0; index < current.Args.Count; index++)
                {
                    if (string.Equals(TokenValue(current.Args[index]), value,
                        StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
                for (int index = 0; index < current.RawTokens.Count; index++)
                {
                    if (string.Equals(TokenValue(current.RawTokens[index]), value,
                        StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>返回指定位置所在行的前导空白。</summary>
        /// <param name="text">完整文本。</param>
        /// <param name="position">源码位置。</param>
        /// <returns>由空格与制表符组成的前导空白。</returns>
        public static string LineIndent(string text, int position)
        {
            int start = position > 0 ? text.LastIndexOf('\n', position - 1) + 1 : 0;
            int end = start;
            while (end < text.Length && (text[end] == ' ' || text[end] == '\t'))
            {
                end++;
            }
            return text.Substring(start, end - start);
        }
    }
}
