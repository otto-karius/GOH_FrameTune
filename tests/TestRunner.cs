using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GohFrameTune.Tests
{
    /// <summary>测试断言失败时抛出的内部异常。</summary>
    internal sealed class TestFailureException : Exception
    {
        /// <summary>使用失败原因构造异常。</summary>
        /// <param name="message">失败原因。</param>
        public TestFailureException(string message)
            : base(message)
        {
        }
    }

    /// <summary>
    /// 零依赖测试上下文；负责运行单个用例、统计结果并输出可读失败信息。
    /// </summary>
    public sealed class TestContext
    {
        private readonly List<string> _failures = new List<string>();

        /// <summary>已通过用例数。</summary>
        public int Passed { get; private set; }

        /// <summary>失败用例数。</summary>
        public int Failed { get; private set; }

        /// <summary>跳过用例数。</summary>
        public int Skipped { get; private set; }

        /// <summary>运行一个具名测试用例并捕获全部异常。</summary>
        /// <param name="name">用例名称。</param>
        /// <param name="body">用例主体。</param>
        public void Run(string name, Action body)
        {
            try
            {
                body();
                Passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (TestFailureException ex)
            {
                Failed++;
                string failure = name + "：" + ex.Message;
                _failures.Add(failure);
                Console.WriteLine("[FAIL] " + name);
                Console.WriteLine("       " + ex.Message);
            }
            catch (Exception ex)
            {
                Failed++;
                string failure = name + "：" + ex.GetType().Name + "：" + ex.Message;
                _failures.Add(failure);
                Console.WriteLine("[FAIL] " + name);
                Console.WriteLine("       " + ex.GetType().Name + "：" + ex.Message);
                if (!string.IsNullOrEmpty(ex.StackTrace))
                {
                    Console.WriteLine("       " + ex.StackTrace);
                }
            }
        }

        /// <summary>记录整个测试组的准备阶段失败。</summary>
        /// <param name="group">测试组名称。</param>
        /// <param name="ex">准备阶段异常。</param>
        public void FailGroup(string group, Exception ex)
        {
            Failed++;
            string failure = group + " 准备失败：" + ex.GetType().Name + "：" + ex.Message;
            _failures.Add(failure);
            Console.WriteLine("[FAIL] " + failure);
        }

        /// <summary>记录一个因环境缺失而跳过的测试组。</summary>
        /// <param name="reason">跳过原因。</param>
        public void Skip(string reason)
        {
            Skipped++;
            Console.WriteLine("[SKIP] " + reason);
        }

        /// <summary>断言条件为真。</summary>
        /// <param name="condition">待检查条件。</param>
        /// <param name="message">失败说明。</param>
        public void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new TestFailureException(message);
            }
        }

        /// <summary>断言两个整数相等。</summary>
        /// <param name="expected">期望值。</param>
        /// <param name="actual">实际值。</param>
        /// <param name="message">失败说明。</param>
        public void AreEqual(int expected, int actual, string message)
        {
            if (expected != actual)
            {
                throw new TestFailureException(
                    message + "（期望 " + expected.ToString(CultureInfo.InvariantCulture)
                    + "，实际 " + actual.ToString(CultureInfo.InvariantCulture) + "）");
            }
        }

        /// <summary>断言两个布尔值相等。</summary>
        /// <param name="expected">期望值。</param>
        /// <param name="actual">实际值。</param>
        /// <param name="message">失败说明。</param>
        public void AreEqual(bool expected, bool actual, string message)
        {
            if (expected != actual)
            {
                throw new TestFailureException(
                    message + "（期望 " + expected + "，实际 " + actual + "）");
            }
        }

        /// <summary>断言两个字符串按序数相等。</summary>
        /// <param name="expected">期望值。</param>
        /// <param name="actual">实际值。</param>
        /// <param name="message">失败说明。</param>
        public void AreEqual(string expected, string actual, string message)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
            {
                throw new TestFailureException(
                    message + "（期望 " + Quote(expected) + "，实际 " + Quote(actual) + "）");
            }
        }

        /// <summary>断言两个双精度值精确相等。</summary>
        /// <param name="expected">期望值。</param>
        /// <param name="actual">实际值。</param>
        /// <param name="message">失败说明。</param>
        public void AreEqual(double expected, double actual, string message)
        {
            if (expected != actual)
            {
                throw new TestFailureException(
                    message + "（期望 "
                    + expected.ToString("R", CultureInfo.InvariantCulture)
                    + "，实际 " + actual.ToString("R", CultureInfo.InvariantCulture) + "）");
            }
        }

        /// <summary>断言两个双精度值在容差内接近。</summary>
        /// <param name="expected">期望值。</param>
        /// <param name="actual">实际值。</param>
        /// <param name="tolerance">允许误差。</param>
        /// <param name="message">失败说明。</param>
        public void AreClose(
            double expected, double actual, double tolerance, string message)
        {
            if (Math.Abs(expected - actual) > tolerance)
            {
                throw new TestFailureException(
                    message + "（期望 "
                    + expected.ToString("R", CultureInfo.InvariantCulture)
                    + "，实际 " + actual.ToString("R", CultureInfo.InvariantCulture)
                    + "，容差 " + tolerance.ToString("R", CultureInfo.InvariantCulture) + "）");
            }
        }

        /// <summary>断言两个字节数组内容完全相同。</summary>
        /// <param name="expected">期望字节。</param>
        /// <param name="actual">实际字节。</param>
        /// <param name="message">失败说明。</param>
        public void AreEqual(byte[] expected, byte[] actual, string message)
        {
            if (ByteArraysEqual(expected, actual))
            {
                return;
            }
            throw new TestFailureException(
                message + "（期望 " + DescribeBytes(expected) + "，实际 "
                + DescribeBytes(actual) + "）");
        }

        /// <summary>断言两个字节数组内容不同。</summary>
        /// <param name="unexpected">不应出现的字节。</param>
        /// <param name="actual">实际字节。</param>
        /// <param name="message">失败说明。</param>
        public void AreNotEqual(byte[] unexpected, byte[] actual, string message)
        {
            if (!ByteArraysEqual(unexpected, actual))
            {
                return;
            }
            throw new TestFailureException(message + "（两段字节完全相同）");
        }

        /// <summary>断言执行动作抛出指定类型异常。</summary>
        /// <typeparam name="T">期望异常类型。</typeparam>
        /// <param name="action">待执行动作。</param>
        /// <param name="message">失败说明。</param>
        public void Throws<T>(Action action, string message) where T : Exception
        {
            try
            {
                action();
            }
            catch (T)
            {
                return;
            }
            catch (Exception ex)
            {
                throw new TestFailureException(
                    message + "（抛出了 " + ex.GetType().Name + " 而不是 "
                    + typeof(T).Name + "：" + ex.Message + "）");
            }
            throw new TestFailureException(
                message + "（未抛出 " + typeof(T).Name + "）");
        }

        /// <summary>断言执行动作不抛出异常。</summary>
        /// <param name="action">待执行动作。</param>
        /// <param name="message">失败说明。</param>
        public void DoesNotThrow(Action action, string message)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                throw new TestFailureException(
                    message + "（抛出了 " + ex.GetType().Name + "：" + ex.Message + "）");
            }
        }

        /// <summary>输出测试统计与失败清单。</summary>
        public void PrintSummary()
        {
            Console.WriteLine();
            Console.WriteLine("============================================================");
            Console.WriteLine("汇总：通过 " + Passed.ToString(CultureInfo.InvariantCulture)
                + "，失败 " + Failed.ToString(CultureInfo.InvariantCulture)
                + "，跳过 " + Skipped.ToString(CultureInfo.InvariantCulture));
            if (_failures.Count > 0)
            {
                Console.WriteLine("失败清单：");
                for (int index = 0; index < _failures.Count; index++)
                {
                    Console.WriteLine("  - " + _failures[index]);
                }
            }
            Console.WriteLine("============================================================");
        }

        /// <summary>判断两个字节数组是否一致。</summary>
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

        /// <summary>生成简短的字节数组描述，避免失败信息过长。</summary>
        /// <param name="data">字节数组。</param>
        /// <returns>长度、十六进制前缀与文本预览。</returns>
        private static string DescribeBytes(byte[] data)
        {
            if (data == null)
            {
                return "null";
            }
            StringBuilder hex = new StringBuilder();
            int limit = Math.Min(data.Length, 32);
            for (int index = 0; index < limit; index++)
            {
                hex.Append(data[index].ToString("x2", CultureInfo.InvariantCulture));
            }
            if (data.Length > limit)
            {
                hex.Append("...");
            }
            string text = Encoding.UTF8.GetString(data);
            if (text.Length > 80)
            {
                text = text.Substring(0, 80) + "...";
            }
            return "长度 " + data.Length.ToString(CultureInfo.InvariantCulture)
                + "，hex=" + hex + "，text=" + Quote(text);
        }

        /// <summary>把文本包装为可读的引号形式。</summary>
        /// <param name="text">原文。</param>
        /// <returns>转义后的短文本。</returns>
        private static string Quote(string text)
        {
            if (text == null)
            {
                return "null";
            }
            string escaped = text.Replace("\\", "\\\\").Replace("\r", "\\r")
                .Replace("\n", "\\n").Replace("\t", "\\t");
            if (escaped.Length > 120)
            {
                escaped = escaped.Substring(0, 120) + "...";
            }
            return "\"" + escaped + "\"";
        }
    }

    /// <summary>零依赖测试入口；按组运行全部 E1 用例并返回进程退出码。</summary>
    public static class TestRunner
    {
        /// <summary>运行全部测试并返回 0 或 1。</summary>
        /// <returns>全部通过时返回 0。</returns>
        [STAThread]
        public static int Main()
        {
            try
            {
                Console.OutputEncoding = new UTF8Encoding(false);
            }
            catch (Exception)
            {
                // 控制台不支持 UTF-8 时继续使用默认编码，不影响测试结论。
            }
            Console.WriteLine("GOH FrameTune E1 + E2 + E3 测试套件（C# 5 / .NET Framework 4.8）");
            Console.WriteLine();
            TestContext ctx = new TestContext();
            RunGroup(ctx, "GemParserTests", GemParserTests.RunAll);
            RunGroup(ctx, "PresetsAndShareCodeTests", PresetsAndShareCodeTests.RunAll);
            RunGroup(ctx, "PatchersTests", PatchersTests.RunAll);
            RunGroup(ctx, "PublisherAndConflictTests", PublisherAndConflictTests.RunAll);
            RunGroup(ctx, "RealPakAndOracleTests", RealPakAndOracleTests.RunAll);
            RunGroup(ctx, "UiSmokeTests", UiSmokeTests.RunAll);
            ctx.PrintSummary();
            return ctx.Failed == 0 ? 0 : 1;
        }

        /// <summary>运行一个测试组并捕获组级准备失败。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="name">测试组名称。</param>
        /// <param name="body">测试组主体。</param>
        private static void RunGroup(
            TestContext ctx, string name, Action<TestContext> body)
        {
            Console.WriteLine("--- " + name + " ---");
            try
            {
                body(ctx);
            }
            catch (Exception ex)
            {
                ctx.FailGroup(name, ex);
            }
            Console.WriteLine();
        }
    }
}
