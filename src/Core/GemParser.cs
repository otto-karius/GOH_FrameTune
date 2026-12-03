using System;
using System.Collections.Generic;
using System.Text;

namespace GohFrameTune.Core
{
    /// <summary>
    /// GEM 源码结构、编码或括号不合法时抛出的明确中文异常。
    /// </summary>
    public class GemSyntaxException : FormatException
    {
        /// <summary>使用明确的中文原因构造异常。</summary>
        /// <param name="message">面向用户的中文错误信息。</param>
        public GemSyntaxException(string message)
            : base(message)
        {
        }

        /// <summary>使用明确的中文原因与内部异常构造异常。</summary>
        /// <param name="message">面向用户的中文错误信息。</param>
        /// <param name="innerException">导致解析失败的内部异常。</param>
        public GemSyntaxException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    /// <summary>
    /// 保存 token 文本、源码半开区间与起始行列号。
    /// </summary>
    public sealed class GemToken
    {
        /// <summary>token 类型：atom、string、{、}、( 或 )。</summary>
        public string Kind { get; private set; }

        /// <summary>token 的原始文本，字符串 token 保留引号与转义。</summary>
        public string Value { get; private set; }

        /// <summary>token 在源码中的起始字符下标（包含）。</summary>
        public int Start { get; private set; }

        /// <summary>token 在源码中的结束字符下标（不包含）。</summary>
        public int End { get; private set; }

        /// <summary>token 起始的 1 基行号。</summary>
        public int Line { get; private set; }

        /// <summary>token 起始的 1 基列号。</summary>
        public int Column { get; private set; }

        /// <summary>创建不可变 token。</summary>
        /// <param name="kind">token 类型。</param>
        /// <param name="value">原始文本。</param>
        /// <param name="start">起始下标。</param>
        /// <param name="end">结束下标（不包含）。</param>
        /// <param name="line">起始行号。</param>
        /// <param name="column">起始列号。</param>
        public GemToken(string kind, string value, int start, int end, int line, int column)
        {
            Kind = kind;
            Value = value;
            Start = start;
            End = end;
            Line = line;
            Column = column;
        }
    }

    /// <summary>
    /// 表示花括号块或圆括号宏块，并保留源码区间与父节点引用。
    /// </summary>
    public sealed class GemNode
    {
        /// <summary>节点类型：brace 或 paren。</summary>
        public string Kind { get; private set; }

        /// <summary>节点键名；无键块为空字符串。</summary>
        public string Key { get; set; }

        /// <summary>节点值 token，不包含块键。</summary>
        public List<GemToken> Args { get; set; }

        /// <summary>直接子节点集合。</summary>
        public List<GemNode> Children { get; private set; }

        /// <summary>节点在源码中的起始下标。</summary>
        public int Start { get; set; }

        /// <summary>节点在源码中的结束下标（不包含）。</summary>
        public int End { get; set; }

        /// <summary>节点所在完整行的起始下标。</summary>
        public int LineStart { get; set; }

        /// <summary>节点所在完整行的结束下标（包含行尾换行符）。</summary>
        public int LineEnd { get; set; }

        /// <summary>父节点；根节点为 null。</summary>
        public GemNode Parent { get; set; }

        /// <summary>块内全部原始 token，保留值顺序。</summary>
        public List<GemToken> RawTokens { get; private set; }

        /// <summary>是否由紧贴圆括号的原子 token 提供块键，例如 d(400)。</summary>
        public bool HasPrefixKey { get; set; }

        /// <summary>创建指定类型的空节点。</summary>
        /// <param name="kind">节点类型：brace 或 paren。</param>
        /// <param name="key">节点键名。</param>
        public GemNode(string kind, string key)
        {
            Kind = kind;
            Key = key;
            Args = new List<GemToken>();
            Children = new List<GemNode>();
            RawTokens = new List<GemToken>();
        }

        /// <summary>返回第一个匹配键与可选块类型的直接子节点。</summary>
        /// <param name="key">目标键名。</param>
        /// <param name="kind">可选块类型；传 null 表示不限制。</param>
        /// <returns>匹配节点；不存在时返回 null。</returns>
        public GemNode Child(string key, string kind = null)
        {
            for (int index = 0; index < Children.Count; index++)
            {
                GemNode node = Children[index];
                if (string.Equals(node.Key, key, StringComparison.Ordinal)
                    && (kind == null || string.Equals(node.Kind, kind, StringComparison.Ordinal)))
                {
                    return node;
                }
            }
            return null;
        }

        /// <summary>返回所有匹配键与可选块类型的直接子节点。</summary>
        /// <param name="key">目标键名。</param>
        /// <param name="kind">可选块类型；传 null 表示不限制。</param>
        /// <returns>按源码顺序排列的匹配节点列表。</returns>
        public List<GemNode> ChildrenNamed(string key, string kind = null)
        {
            List<GemNode> matches = new List<GemNode>();
            for (int index = 0; index < Children.Count; index++)
            {
                GemNode node = Children[index];
                if (string.Equals(node.Key, key, StringComparison.Ordinal)
                    && (kind == null || string.Equals(node.Kind, kind, StringComparison.Ordinal)))
                {
                    matches.Add(node);
                }
            }
            return matches;
        }

        /// <summary>按深度优先遍历本节点及其后代。</summary>
        /// <returns>节点序列。</returns>
        public IEnumerable<GemNode> Walk()
        {
            yield return this;
            for (int index = 0; index < Children.Count; index++)
            {
                foreach (GemNode descendant in Children[index].Walk())
                {
                    yield return descendant;
                }
            }
        }

        /// <summary>返回从根节点到本节点的键路径。</summary>
        /// <returns>键名数组。</returns>
        public string[] Path()
        {
            List<string> keys = new List<string>();
            GemNode current = this;
            while (current != null)
            {
                keys.Add(current.Key);
                current = current.Parent;
            }
            keys.Reverse();
            return keys.ToArray();
        }

        /// <summary>返回节点的值 token；花括号节点保留完整原始 token。</summary>
        /// <returns>新的 token 列表，调用方修改不会影响 AST。</returns>
        public List<GemToken> ValueTokens()
        {
            return new List<GemToken>(
                string.Equals(Kind, "brace", StringComparison.Ordinal) ? RawTokens : Args);
        }

        /// <summary>返回不含块键的参数 token。</summary>
        /// <returns>新的 token 列表。</returns>
        public List<GemToken> ArgumentTokens()
        {
            return new List<GemToken>(Args);
        }

        /// <summary>返回块头首个字符串或原子标识，便于查找具名块。</summary>
        public string Identifier
        {
            get
            {
                for (int index = 0; index < RawTokens.Count; index++)
                {
                    GemToken token = RawTokens[index];
                    if (string.Equals(token.Kind, "atom", StringComparison.Ordinal)
                        || string.Equals(token.Kind, "string", StringComparison.Ordinal))
                    {
                        return GemParser.Unquote(token);
                    }
                }
                return string.Empty;
            }
        }
    }

    /// <summary>
    /// 保真 GEM 词法扫描、松散块树解析与括号校验工具。
    /// </summary>
    public static class GemParser
    {
        /// <summary>判断字符是否属于 GEM 原子 token。</summary>
        /// <param name="character">待判断字符。</param>
        /// <returns>不属于空白、注释、括号或引号时返回 true。</returns>
        private static bool IsAtomChar(char character)
        {
            return !char.IsWhiteSpace(character)
                && character != ';'
                && character != '{'
                && character != '}'
                && character != '('
                && character != ')'
                && character != '"';
        }

        /// <summary>按片段更新当前行列号，正确处理 CRLF 与普通换行。</summary>
        /// <param name="fragment">已经消费的源码片段。</param>
        /// <param name="line">当前行号。</param>
        /// <param name="column">当前列号。</param>
        private static void AdvanceFragment(string fragment, ref int line, ref int column)
        {
            int lastNewline = fragment.LastIndexOf('\n');
            if (lastNewline < 0)
            {
                column += fragment.Length;
                return;
            }
            int newlineCount = 0;
            for (int index = 0; index < fragment.Length; index++)
            {
                if (fragment[index] == '\n')
                {
                    newlineCount++;
                }
            }
            line += newlineCount;
            column = fragment.Length - lastNewline;
        }

        /// <summary>
        /// 扫描 GEM 文本并返回带精确源码位置的 token；注释与空白不产生 token。
        /// </summary>
        /// <param name="text">完整 GEM 源码。</param>
        /// <returns>按源码顺序排列的 token 列表。</returns>
        public static List<GemToken> Scan(string text)
        {
            if (text == null)
            {
                throw new GemSyntaxException("GEM 文本不能为 null");
            }
            List<GemToken> tokens = new List<GemToken>();
            int index = 0;
            int line = 1;
            int column = 1;
            int length = text.Length;

            while (index < length)
            {
                char current = text[index];
                if (char.IsWhiteSpace(current))
                {
                    int start = index;
                    while (index < length && char.IsWhiteSpace(text[index]))
                    {
                        index++;
                    }
                    AdvanceFragment(text.Substring(start, index - start), ref line, ref column);
                    continue;
                }

                if (current == ';')
                {
                    int start = index;
                    int newline = text.IndexOf('\n', index);
                    index = newline < 0 ? length : newline;
                    AdvanceFragment(text.Substring(start, index - start), ref line, ref column);
                    continue;
                }

                int startLine = line;
                int startColumn = column;
                if (current == '{' || current == '}' || current == '(' || current == ')')
                {
                    tokens.Add(new GemToken(
                        current.ToString(), current.ToString(), index, index + 1, line, column));
                    index++;
                    column++;
                    continue;
                }

                if (current == '"')
                {
                    int start = index;
                    index++;
                    column++;
                    bool escaped = false;
                    bool closed = false;
                    while (index < length)
                    {
                        char inside = text[index];
                        index++;
                        if (inside == '\n')
                        {
                            line++;
                            column = 1;
                        }
                        else
                        {
                            column++;
                        }
                        if (escaped)
                        {
                            escaped = false;
                        }
                        else if (inside == '\\')
                        {
                            escaped = true;
                        }
                        else if (inside == '"')
                        {
                            closed = true;
                            break;
                        }
                    }
                    if (!closed)
                    {
                        throw new GemSyntaxException(
                            string.Format(
                                System.Globalization.CultureInfo.InvariantCulture,
                                "第 {0} 行第 {1} 列的引号字符串未闭合",
                                startLine, startColumn));
                    }
                    tokens.Add(new GemToken(
                        "string", text.Substring(start, index - start),
                        start, index, startLine, startColumn));
                    continue;
                }

                int atomStart = index;
                while (index < length && IsAtomChar(text[index]))
                {
                    index++;
                }
                string fragment = text.Substring(atomStart, index - atomStart);
                tokens.Add(new GemToken(
                    "atom", fragment, atomStart, index, startLine, startColumn));
                AdvanceFragment(fragment, ref line, ref column);
            }

            return tokens;
        }

        /// <summary>返回字符串 token 的去引号值；原子 token 原样返回。</summary>
        /// <param name="token">待处理 token。</param>
        /// <returns>反转义后的逻辑值。</returns>
        public static string Unquote(GemToken token)
        {
            if (token == null || !string.Equals(token.Kind, "string", StringComparison.Ordinal))
            {
                return token == null ? string.Empty : token.Value;
            }
            if (token.Value.Length < 2)
            {
                return token.Value;
            }
            string body = token.Value.Substring(1, token.Value.Length - 2);
            StringBuilder result = new StringBuilder(body.Length);
            bool escaped = false;
            for (int index = 0; index < body.Length; index++)
            {
                char current = body[index];
                if (escaped)
                {
                    result.Append(current);
                    escaped = false;
                }
                else if (current == '\\')
                {
                    escaped = true;
                }
                else
                {
                    result.Append(current);
                }
            }
            if (escaped)
            {
                result.Append('\\');
            }
            return result.ToString();
        }

        /// <summary>把节点范围扩展到完整行，包含行首缩进与行尾换行。</summary>
        /// <param name="text">完整源码。</param>
        /// <param name="start">节点起始下标。</param>
        /// <param name="end">节点结束下标（不包含）。</param>
        /// <returns>完整行的起止下标。</returns>
        private static int[] LineBounds(string text, int start, int end)
        {
            int lastNewline = start > 0 ? text.LastIndexOf('\n', start - 1) : -1;
            int lineStart = lastNewline + 1;
            int newline = text.IndexOf('\n', end);
            int lineEnd = newline < 0 ? text.Length : newline + 1;
            return new int[] { lineStart, lineEnd };
        }

        /// <summary>
        /// 把 GEM 文本解析为保留源码位置的松散块树 AST。
        /// 词法扫描与括号栈校验在同一次扫描中完成，避免重复扫描全文。
        /// </summary>
        /// <param name="text">完整 GEM 源码。</param>
        /// <returns>根节点；根节点范围覆盖整个文本。</returns>
        public static GemNode Parse(string text)
        {
            if (text == null)
            {
                throw new GemSyntaxException("GEM 文本不能为 null");
            }
            if (text.Length > 0 && text[0] == '\uFEFF')
            {
                throw new GemSyntaxException("GEM 文件不得包含 UTF-8 BOM");
            }

            List<GemToken> tokens = Scan(text);
            GemNode root = new GemNode("brace", string.Empty);
            root.Start = 0;
            root.End = text.Length;
            root.LineStart = 0;
            root.LineEnd = text.Length;
            List<GemNode> stack = new List<GemNode>();
            stack.Add(root);

            for (int tokenIndex = 0; tokenIndex < tokens.Count; tokenIndex++)
            {
                GemToken token = tokens[tokenIndex];
                if (string.Equals(token.Kind, "atom", StringComparison.Ordinal)
                    || string.Equals(token.Kind, "string", StringComparison.Ordinal))
                {
                    stack[stack.Count - 1].RawTokens.Add(token);
                    continue;
                }

                if (string.Equals(token.Kind, "{", StringComparison.Ordinal)
                    || string.Equals(token.Kind, "(", StringComparison.Ordinal))
                {
                    GemNode parent = stack[stack.Count - 1];
                    GemToken prefixKey = null;
                    if (string.Equals(token.Kind, "(", StringComparison.Ordinal)
                        && parent.RawTokens.Count > 0)
                    {
                        GemToken previous = parent.RawTokens[parent.RawTokens.Count - 1];
                        if (string.Equals(previous.Kind, "atom", StringComparison.Ordinal)
                            && previous.End == token.Start)
                        {
                            prefixKey = previous;
                            parent.RawTokens.RemoveAt(parent.RawTokens.Count - 1);
                        }
                    }
                    GemNode node = new GemNode(
                        string.Equals(token.Kind, "{", StringComparison.Ordinal) ? "brace" : "paren",
                        prefixKey == null ? string.Empty : Unquote(prefixKey));
                    int nodeStart = prefixKey == null ? token.Start : prefixKey.Start;
                    node.Start = nodeStart;
                    node.LineStart = (nodeStart > 0 ? text.LastIndexOf('\n', nodeStart - 1) : -1) + 1;
                    node.Parent = parent;
                    node.HasPrefixKey = prefixKey != null;
                    parent.Children.Add(node);
                    stack.Add(node);
                    continue;
                }

                if (stack.Count == 1)
                {
                    throw new GemSyntaxException(
                        string.Format(
                            System.Globalization.CultureInfo.InvariantCulture,
                            "第 {0} 行存在多余的 {1}", token.Line, token.Kind));
                }
                GemNode closing = stack[stack.Count - 1];
                stack.RemoveAt(stack.Count - 1);
                string expected = string.Equals(closing.Kind, "brace", StringComparison.Ordinal)
                    ? "}" : ")";
                if (!string.Equals(token.Kind, expected, StringComparison.Ordinal))
                {
                    throw new GemSyntaxException(
                        string.Format(
                            System.Globalization.CultureInfo.InvariantCulture,
                            "第 {0} 行第 {1} 列应为 {2}，实际为 {3}",
                            token.Line, token.Column, expected, token.Kind));
                }
                if (closing.HasPrefixKey)
                {
                    closing.Args = new List<GemToken>(closing.RawTokens);
                }
                else
                {
                    closing.Key = closing.RawTokens.Count > 0
                        ? Unquote(closing.RawTokens[0]) : string.Empty;
                    closing.Args = new List<GemToken>();
                    for (int index = 1; index < closing.RawTokens.Count; index++)
                    {
                        closing.Args.Add(closing.RawTokens[index]);
                    }
                }
                closing.End = token.End;
                int[] bounds = LineBounds(text, closing.Start, closing.End);
                closing.LineStart = bounds[0];
                closing.LineEnd = bounds[1];
            }

            if (stack.Count != 1)
            {
                throw new GemSyntaxException("GEM 文本存在未闭合的块");
            }
            root.Key = root.RawTokens.Count > 0 ? Unquote(root.RawTokens[0]) : string.Empty;
            root.Args = new List<GemToken>();
            for (int index = 1; index < root.RawTokens.Count; index++)
            {
                root.Args.Add(root.RawTokens[index]);
            }
            root.End = text.Length;
            root.LineEnd = text.Length;
            return root;
        }

        /// <summary>
        /// 把无 BOM 的 UTF-8 字节严格解码为文本，并验证可无损往返。
        /// </summary>
        /// <param name="rawBytes">原始 GEM 字节。</param>
        /// <returns>解码后的文本。</returns>
        public static string DecodeUtf8(byte[] rawBytes)
        {
            if (rawBytes == null)
            {
                throw new GemSyntaxException("GEM 字节不能为 null");
            }
            if (rawBytes.Length >= 3 && rawBytes[0] == 0xEF
                && rawBytes[1] == 0xBB && rawBytes[2] == 0xBF)
            {
                throw new GemSyntaxException("GEM 文件不得包含 UTF-8 BOM");
            }
            UTF8Encoding encoding = new UTF8Encoding(false, true);
            string text;
            try
            {
                text = encoding.GetString(rawBytes);
            }
            catch (DecoderFallbackException ex)
            {
                throw new GemSyntaxException("GEM 文件不是有效 UTF-8：" + ex.Message, ex);
            }
            byte[] roundTrip = encoding.GetBytes(text);
            if (roundTrip.Length != rawBytes.Length)
            {
                throw new GemSyntaxException("GEM 文件无法无损往返 UTF-8 编码");
            }
            for (int index = 0; index < rawBytes.Length; index++)
            {
                if (roundTrip[index] != rawBytes[index])
                {
                    throw new GemSyntaxException("GEM 文件无法无损往返 UTF-8 编码");
                }
            }
            return text;
        }

        /// <summary>
        /// 校验无 BOM、可无损 UTF-8 解码且括号与引号完整。
        /// </summary>
        /// <param name="rawBytes">原始 GEM 字节。</param>
        public static void VerifySyntax(byte[] rawBytes)
        {
            string text = DecodeUtf8(rawBytes);
            List<GemToken> stack = new List<GemToken>();
            List<GemToken> tokens = Scan(text);
            for (int index = 0; index < tokens.Count; index++)
            {
                GemToken token = tokens[index];
                if (string.Equals(token.Kind, "{", StringComparison.Ordinal)
                    || string.Equals(token.Kind, "(", StringComparison.Ordinal))
                {
                    stack.Add(token);
                }
                else if (string.Equals(token.Kind, "}", StringComparison.Ordinal)
                    || string.Equals(token.Kind, ")", StringComparison.Ordinal))
                {
                    string expected = string.Equals(token.Kind, "}", StringComparison.Ordinal)
                        ? "{" : "(";
                    if (stack.Count == 0
                        || !string.Equals(stack[stack.Count - 1].Kind, expected,
                            StringComparison.Ordinal))
                    {
                        throw new GemSyntaxException(
                            string.Format(
                                System.Globalization.CultureInfo.InvariantCulture,
                                "第 {0} 行第 {1} 列括号不匹配", token.Line, token.Column));
                    }
                    stack.RemoveAt(stack.Count - 1);
                }
            }
            if (stack.Count > 0)
            {
                GemToken token = stack[stack.Count - 1];
                throw new GemSyntaxException(
                    string.Format(
                        System.Globalization.CultureInfo.InvariantCulture,
                        "第 {0} 行第 {1} 列存在未闭合括号", token.Line, token.Column));
            }
        }
    }

    /// <summary>
    /// 保存一个半开字符区间的替换补丁。
    /// </summary>
    public sealed class GemPatch
    {
        /// <summary>补丁起始下标（包含）。</summary>
        public int Start { get; private set; }

        /// <summary>补丁结束下标（不包含）。</summary>
        public int End { get; private set; }

        /// <summary>替换文本；空字符串表示删除。</summary>
        public string Replacement { get; private set; }

        /// <summary>创建不可变补丁值。</summary>
        /// <param name="start">起始下标。</param>
        /// <param name="end">结束下标（不包含）。</param>
        /// <param name="replacement">替换文本。</param>
        public GemPatch(int start, int end, string replacement)
        {
            Start = start;
            End = end;
            Replacement = replacement;
        }
    }

    /// <summary>
    /// 收集无重叠替换并保持未命中文本逐字节不变。
    /// </summary>
    public sealed class SpanPatcher
    {
        private sealed class OrderedPatch
        {
            public GemPatch Patch;
            public int Sequence;
        }

        private readonly string _text;
        private readonly List<OrderedPatch> _patches = new List<OrderedPatch>();

        /// <summary>保存待补丁原文。</summary>
        /// <param name="text">原始文本。</param>
        public SpanPatcher(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException("text");
            }
            _text = text;
        }

        /// <summary>添加一个合法且不重复的半开区间补丁。</summary>
        /// <param name="start">起始下标。</param>
        /// <param name="end">结束下标（不包含）。</param>
        /// <param name="replacement">替换文本。</param>
        public void Add(int start, int end, string replacement)
        {
            if (start < 0 || end < start || end > _text.Length)
            {
                throw new ArgumentException(
                    string.Format(
                        System.Globalization.CultureInfo.InvariantCulture,
                        "非法补丁区间 [{0}, {1})", start, end));
            }
            if (replacement == null)
            {
                throw new ArgumentNullException("replacement");
            }
            for (int index = 0; index < _patches.Count; index++)
            {
                GemPatch existing = _patches[index].Patch;
                if (start == end && existing.Start == existing.End && start == existing.Start)
                {
                    continue;
                }
                bool overlaps = Math.Max(start, existing.Start)
                    < Math.Min(end, existing.End);
                bool emptyInside = start == end
                    && existing.Start < start && start < existing.End;
                bool existingEmptyInside = existing.Start == existing.End
                    && start < existing.Start && existing.Start < end;
                if (overlaps || emptyInside || existingEmptyInside)
                {
                    throw new ArgumentException(
                        string.Format(
                            System.Globalization.CultureInfo.InvariantCulture,
                            "补丁区间重叠：[{0}, {1}) 与 [{2}, {3})",
                            existing.Start, existing.End, start, end));
                }
            }
            OrderedPatch ordered = new OrderedPatch();
            ordered.Patch = new GemPatch(start, end, replacement);
            ordered.Sequence = _patches.Count;
            _patches.Add(ordered);
        }

        /// <summary>返回按源码顺序排列的补丁快照。</summary>
        /// <returns>不可变数组。</returns>
        public GemPatch[] Patches()
        {
            List<OrderedPatch> sorted = SortedPatches();
            GemPatch[] result = new GemPatch[sorted.Count];
            for (int index = 0; index < sorted.Count; index++)
            {
                result[index] = sorted[index].Patch;
            }
            return result;
        }

        /// <summary>按起点、终点与登记顺序稳定排序内部补丁。</summary>
        /// <returns>排序后的补丁列表。</returns>
        private List<OrderedPatch> SortedPatches()
        {
            List<OrderedPatch> sorted = new List<OrderedPatch>(_patches);
            sorted.Sort(delegate(OrderedPatch left, OrderedPatch right)
            {
                int compare = left.Patch.Start.CompareTo(right.Patch.Start);
                if (compare != 0)
                {
                    return compare;
                }
                compare = left.Patch.End.CompareTo(right.Patch.End);
                if (compare != 0)
                {
                    return compare;
                }
                return left.Sequence.CompareTo(right.Sequence);
            });
            return sorted;
        }

        /// <summary>
        /// 从文本尾部向前应用补丁，避免前面替换影响后续偏移。
        /// </summary>
        /// <returns>完成替换后的文本。</returns>
        public string Apply()
        {
            List<OrderedPatch> sorted = SortedPatches();
            for (int index = 1; index < sorted.Count; index++)
            {
                GemPatch left = sorted[index - 1].Patch;
                GemPatch right = sorted[index].Patch;
                if (Math.Max(left.Start, right.Start) < Math.Min(left.End, right.End))
                {
                    throw new InvalidOperationException("SpanPatcher 检测到重叠补丁");
                }
            }
            string output = _text;
            for (int index = sorted.Count - 1; index >= 0; index--)
            {
                GemPatch patch = sorted[index].Patch;
                output = output.Substring(0, patch.Start)
                    + patch.Replacement
                    + output.Substring(patch.End);
            }
            return output;
        }
    }
}
