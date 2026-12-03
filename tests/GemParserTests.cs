using System;
using System.Collections.Generic;
using GohFrameTune.Core;
using GohFrameTune.Core.Patchers;

namespace GohFrameTune.Tests
{
    /// <summary>GEM 词法、AST、括号校验与区间补丁的回归测试。</summary>
    public static class GemParserTests
    {
        /// <summary>运行全部 GEM 解析器测试。</summary>
        /// <param name="ctx">测试上下文。</param>
        public static void RunAll(TestContext ctx)
        {
            ctx.Run("注释中的括号与引号不影响 AST", delegate
            {
                string text = "; ignore { } ( ) \"unterminated quote\r\n"
                    + "{root\r\n"
                    + "  {\"value\" \"a\\\"b\"}\r\n"
                    + "  {answer 42}\r\n"
                    + "}\r\n";
                GemNode root = GemParser.Parse(text);
                GemNode block = root.Child("root");
                ctx.Check(block != null, "应找到 root 块");
                ctx.AreEqual("root", block.Key, "root 键名错误");
                GemNode value = block.Child("value");
                ctx.Check(value != null, "应找到 value 块");
                ctx.AreEqual("\"a\\\"b\"", value.Args[0].Value, "字符串 token 原文错误");
                ctx.AreEqual(42, PatchUtils.NodeInteger(block.Child("answer")), "answer 应为 42");
            });

            ctx.Run("字符串反斜杠转义按逻辑值解码", delegate
            {
                GemNode root = GemParser.Parse("{value \"a\\\\b\\\"c\"}\n");
                GemToken token = root.Child("value").Args[0];
                ctx.AreEqual("\"a\\\\b\\\"c\"", token.Value, "token 原文错误");
                ctx.AreEqual("a\\b\"c", GemParser.Unquote(token), "反转义结果错误");
            });

            ctx.Run("花括号绝不窃取父节点末尾原子", delegate
            {
                string text = "{group \"dead\" actor dead (mod \"mp\" {limit 50})}\n";
                GemNode group = GemParser.Parse(text).Child("group");
                ctx.Check(group != null, "应找到 group 块");
                List<string> args = new List<string>();
                for (int index = 0; index < group.Args.Count; index++)
                {
                    args.Add(GemParser.Unquote(group.Args[index]));
                }
                ctx.AreEqual(3, args.Count, "group 参数数量错误");
                ctx.AreEqual("dead", args[0], "group 参数 0 错误");
                ctx.AreEqual("actor", args[1], "group 参数 1 错误");
                ctx.AreEqual("dead", args[2], "group 参数 2 错误");
                GemNode mod = group.Child("mod");
                ctx.Check(mod != null, "应找到 mod 块");
                ctx.AreEqual("paren", mod.Kind, "mod 应为 paren");
                ctx.AreEqual("mp", GemParser.Unquote(mod.Args[0]), "mod 参数错误");
                ctx.AreEqual(50, PatchUtils.NodeInteger(mod.Child("limit")), "limit 应为 50");
            });

            ctx.Run("只有紧贴圆括号的原子才成为前缀键", delegate
            {
                GemNode compact = GemParser.Parse("{x d(400) d2(850)}\n");
                ctx.AreEqual(400, PatchUtils.NodeInteger(compact.Child("x").Child("d")), "d 值错误");
                ctx.AreEqual(850, PatchUtils.NodeInteger(compact.Child("x").Child("d2")), "d2 值错误");

                GemNode spaced = GemParser.Parse("{x (\"scale\" (850) d2(quick))}\n").Child("x");
                GemNode ordinary = null;
                foreach (GemNode node in spaced.Walk())
                {
                    if (string.Equals(node.Kind, "paren", StringComparison.Ordinal)
                        && string.Equals(node.Key, "850", StringComparison.Ordinal))
                    {
                        ordinary = node;
                        break;
                    }
                }
                ctx.Check(ordinary != null, "应找到键为 850 的普通括号块");
                ctx.Check(!ordinary.HasPrefixKey, "不紧贴的括号不得成为前缀键");
            });

            ctx.Run("distance 内的 d 与 d2 提取整数", delegate
            {
                GemNode root = GemParser.Parse(
                    "{distance\n  {d(400) d2(850)}\n}\n");
                GemNode d = null;
                GemNode d2 = null;
                foreach (GemNode node in root.Child("distance").Walk())
                {
                    if (string.Equals(node.Kind, "paren", StringComparison.Ordinal)
                        && string.Equals(node.Key, "d", StringComparison.Ordinal))
                    {
                        d = node;
                    }
                    if (string.Equals(node.Kind, "paren", StringComparison.Ordinal)
                        && string.Equals(node.Key, "d2", StringComparison.Ordinal))
                    {
                        d2 = node;
                    }
                }
                ctx.Check(d != null && d2 != null, "应找到 d 与 d2");
                ctx.AreEqual(400, PatchUtils.NodeInteger(d), "d 值错误");
                ctx.AreEqual(850, PatchUtils.NodeInteger(d2), "d2 值错误");
                ctx.Check(d.HasPrefixKey, "d 应带前缀键");
                ctx.Check(d2.HasPrefixKey, "d2 应带前缀键");
            });

            ctx.Run("用户给出的 distance 原始形态正确提取整数", delegate
            {
                GemNode original = GemParser.Parse("{distance (\"scale\" d(400))}\n");
                GemNode d = null;
                foreach (GemNode node in original.Walk())
                {
                    if (string.Equals(node.Kind, "paren", StringComparison.Ordinal)
                        && string.Equals(node.Key, "d", StringComparison.Ordinal))
                    {
                        d = node;
                        break;
                    }
                }
                ctx.Check(d != null, "应找到 d");
                ctx.AreEqual(400, PatchUtils.NodeInteger(d), "d 值错误");
                ctx.Check(d.HasPrefixKey, "d 应带前缀键");

                GemNode d2Root = GemParser.Parse("{distance d2(850)}\n");
                GemNode d2 = d2Root.Child("distance").Child("d2");
                ctx.Check(d2 != null, "应找到 d2");
                ctx.AreEqual(850, PatchUtils.NodeInteger(d2), "d2 值错误");
                ctx.Check(d2.HasPrefixKey, "d2 应带前缀键");

                ctx.Throws<InvalidOperationException>(delegate
                {
                    PatchUtils.NodeInteger(GemParser.Parse("{value 400.5}\n").Child("value"));
                }, "小数不得被当作整数");
            });

            ctx.Run("SpanPatcher 拒绝重叠并逐字符透传未改文本", delegate
            {
                string text = "头项\r\n{keep 1}\r\n{替换项 2}\r\n尾项\r\n";
                int start = text.IndexOf("2", StringComparison.Ordinal);
                SpanPatcher patcher = new SpanPatcher(text);
                patcher.Add(start, start + 1, "333");
                string expected = text.Substring(0, start) + "333" + text.Substring(start + 1);
                ctx.AreEqual(expected, patcher.Apply(), "补丁结果错误");
                ctx.Throws<ArgumentException>(delegate
                {
                    patcher.Add(start, start + 1, "4");
                }, "重复非空补丁应被拒绝");
                ctx.Throws<ArgumentException>(delegate
                {
                    patcher.Add(start - 1, start + 2, "x");
                }, "重叠补丁应被拒绝");
            });

            ctx.Run("SpanPatcher 零宽插入规则明确", delegate
            {
                SpanPatcher patcher = new SpanPatcher("abcd");
                patcher.Add(1, 1, "X");
                patcher.Add(1, 1, "Y");
                ctx.Throws<ArgumentException>(delegate
                {
                    patcher.Add(0, 2, "Z");
                }, "包住零宽补丁的非空区间应被拒绝");
                ctx.AreEqual("aXYbcd", patcher.Apply(), "零宽插入顺序错误");
            });

            ctx.Run("SpanPatcher 允许同一位置重复空插入", delegate
            {
                SpanPatcher patcher = new SpanPatcher("abc");
                patcher.Add(1, 1, "X");
                patcher.Add(1, 1, "X");
                ctx.AreEqual("aXXbc", patcher.Apply(), "重复空插入被静默丢弃");
            });

            ctx.Run("带 UTF-8 BOM 的输入被拒绝", delegate
            {
                ctx.Throws<GemSyntaxException>(delegate
                {
                    GemParser.VerifySyntax(new byte[] { 0xEF, 0xBB, 0xBF, 0x7B, 0x7D });
                }, "字节级 BOM 应被拒绝");
                ctx.Throws<GemSyntaxException>(delegate
                {
                    GemParser.Parse("\uFEFF{root}\n");
                }, "文本级 BOM 应被拒绝");
            });

            ctx.Run("非法 UTF-8 字节被拒绝", delegate
            {
                ctx.Throws<GemSyntaxException>(delegate
                {
                    GemParser.VerifySyntax(new byte[] { 0x7B, 0xFF, 0x7D });
                }, "非法 UTF-8 应被拒绝");
            });

            ctx.Run("未闭合引号被拒绝", delegate
            {
                ctx.Throws<GemSyntaxException>(delegate
                {
                    GemParser.Parse("{root \"unterminated}\n");
                }, "未闭合引号应被拒绝");
            });

            ctx.Run("未闭合与错配括号被拒绝", delegate
            {
                ctx.Throws<GemSyntaxException>(delegate
                {
                    GemParser.Parse("{root {child}\n");
                }, "未闭合块应被拒绝");
                ctx.Throws<GemSyntaxException>(delegate
                {
                    GemParser.Parse("{root (child}\n");
                }, "错配括号应被拒绝");
                ctx.Throws<GemSyntaxException>(delegate
                {
                    GemParser.Parse("{root}}\n");
                }, "多余右括号应被拒绝");
            });

            ctx.Run("GemPatch 保留半开区间值", delegate
            {
                GemPatch patch = new GemPatch(1, 3, "x");
                ctx.AreEqual(1, patch.Start, "起始下标错误");
                ctx.AreEqual(3, patch.End, "结束下标错误");
                ctx.AreEqual("x", patch.Replacement, "替换文本错误");
            });

            ctx.Run("token 行列号精确", delegate
            {
                GemNode root = GemParser.Parse(
                    "; comment\r\n{root\r\n  {answer 42}\r\n}\r\n");
                GemNode answer = root.Child("root").Child("answer");
                ctx.AreEqual(3, answer.Args[0].Line, "answer 参数行号错误");
                ctx.AreEqual(11, answer.Args[0].Column, "answer 参数列号错误");
            });

            ctx.Run("扫描器跳过注释与空白", delegate
            {
                List<GemToken> tokens = GemParser.Scan("; { } ( )\r\n{root 1}\r\n");
                int braces = 0;
                int atoms = 0;
                for (int index = 0; index < tokens.Count; index++)
                {
                    if (string.Equals(tokens[index].Kind, "{", StringComparison.Ordinal)
                        || string.Equals(tokens[index].Kind, "}", StringComparison.Ordinal))
                    {
                        braces++;
                    }
                    if (string.Equals(tokens[index].Kind, "atom", StringComparison.Ordinal))
                    {
                        atoms++;
                    }
                }
                ctx.AreEqual(2, braces, "注释内的花括号不应产生 token");
                ctx.AreEqual(2, atoms, "原子 token 数量错误");
            });

            ctx.Run("根节点保留完整范围与首键", delegate
            {
                string text = "header {root 1}\r\n{tail 2}\r\n";
                GemNode root = GemParser.Parse(text);
                ctx.AreEqual(0, root.Start, "根节点起始错误");
                ctx.AreEqual(text.Length, root.End, "根节点结束错误");
                ctx.AreEqual("header", root.Key, "根节点首键错误");
                ctx.AreEqual(2, root.Children.Count, "根节点子块数量错误");
            });
        }
    }
}
