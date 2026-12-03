using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using GohFrameTune.App;
using GohFrameTune.Core;

namespace GohFrameTune
{
    /// <summary>
    /// GOH FrameTune 双入口：有参数时走标准输出 CLI，无参数时启动高 DPI WinForms 工作台。
    /// </summary>
    public static class Program
    {
        private const int StdOutputHandle = -11;

        private const uint FileTypeUnknown = 0;

        /// <summary>
        /// 设置进程级 DPI 感知；Windows 10 优先使用 Per-Monitor V2，失败时回退到系统 DPI。
        /// </summary>
        private static void EnableHighDpi()
        {
            try
            {
                // -4 = DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2。
                if (NativeMethods.SetProcessDpiAwarenessContext(new IntPtr(-4)))
                {
                    return;
                }
            }
            catch (EntryPointNotFoundException)
            {
                // 旧系统没有 Per-Monitor V2，继续尝试 SetProcessDPIAware。
            }
            catch (DllNotFoundException)
            {
                // 极端受限环境没有 user32.dll，继续安全回退。
            }
            try
            {
                NativeMethods.SetProcessDPIAware();
            }
            catch (EntryPointNotFoundException)
            {
                // 无法设置时保持系统默认，WinForms 仍可运行。
            }
            catch (DllNotFoundException)
            {
                // 无法设置时保持系统默认，WinForms 仍可运行。
            }
        }

        /// <summary>仅当标准输出没有重定向时，把 GUI 子系统进程附着到父控制台。</summary>
        private static void AttachParentConsoleWhenNeeded()
        {
            try
            {
                IntPtr handle = NativeMethods.GetStdHandle(StdOutputHandle);
                if (NativeMethods.GetFileType(handle) == FileTypeUnknown)
                {
                    NativeMethods.AttachConsole(-1);
                }
            }
            catch (EntryPointNotFoundException)
            {
                // 没有控制台 API 时继续，命令行输出仍由调用方决定。
            }
            catch (DllNotFoundException)
            {
                // 没有控制台 API 时继续，命令行输出仍由调用方决定。
            }
        }

        /// <summary>
        /// 管道或文件重定向时把标准输出切换为无 BOM 的 UTF-8，避免中文乱码。
        /// </summary>
        private static void TryUseUtf8ForRedirectedOutput()
        {
            // 不设置 Console.OutputEncoding：无控制台或 /target:winexe 管道下它会抛 IOException。
            // 直接包装标准句柄，用无 BOM 的 UTF-8 输出，并逐次写出自动刷新。
            if (Console.IsOutputRedirected)
            {
                try
                {
                    StreamWriter stdout = new StreamWriter(
                        Console.OpenStandardOutput(), new UTF8Encoding(false));
                    stdout.AutoFlush = true;
                    Console.SetOut(stdout);
                }
                catch (Exception)
                {
                    // 标准输出句柄不可用时保持默认输出，不影响 CLI 退出码。
                }
            }
            if (Console.IsErrorRedirected)
            {
                try
                {
                    StreamWriter stderr = new StreamWriter(
                        Console.OpenStandardError(), new UTF8Encoding(false));
                    stderr.AutoFlush = true;
                    Console.SetError(stderr);
                }
                catch (Exception)
                {
                    // 标准错误句柄不可用时保持默认输出，不影响 CLI 退出码。
                }
            }
        }

        /// <summary>在 CLI 结束时安全刷新标准输出与标准错误，避免管道下丢失尾部内容。</summary>
        private static void SafeFlushConsole()
        {
            try
            {
                Console.Out.Flush();
            }
            catch (Exception)
            {
                // 无控制台句柄时 Flush 可能失败，不影响 CLI 退出码。
            }
            try
            {
                Console.Error.Flush();
            }
            catch (Exception)
            {
                // 无控制台句柄时 Flush 可能失败，不影响 CLI 退出码。
            }
        }

        /// <summary>启动 CLI 或 GUI，并返回进程退出码。</summary>
        /// <param name="args">命令行参数。</param>
        /// <returns>CLI 成功返回 0，可预期错误返回 2。</returns>
        [STAThread]
        public static int Main(string[] args)
        {
            EnableHighDpi();
            if (args != null && args.Length > 0)
            {
                AttachParentConsoleWhenNeeded();
                TryUseUtf8ForRedirectedOutput();
                try
                {
                    int exitCode = CliRunner.Run(args);
                    SafeFlushConsole();
                    return exitCode;
                }
                catch (Exception ex)
                {
                    try
                    {
                        Console.Error.WriteLine("GOH FrameTune 错误：" + ex.Message);
                    }
                    catch (Exception)
                    {
                        // 无法写入标准错误时仍返回明确的非零退出码。
                    }
                    SafeFlushConsole();
                    return 2;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                ShowFriendlyException(e.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(
                object sender, UnhandledExceptionEventArgs e)
            {
                Exception ex = e.ExceptionObject as Exception;
                ShowFriendlyException(ex);
            };
            try
            {
                Application.Run(new MainForm());
                return 0;
            }
            catch (Exception ex)
            {
                ShowFriendlyException(ex);
                return 1;
            }
        }

        /// <summary>显示统一的中文未处理异常提示，说明当前配置未被写入。</summary>
        /// <param name="ex">未处理异常；允许为 null。</param>
        private static void ShowFriendlyException(Exception ex)
        {
            string detail = ex == null ? "未知错误" : ex.Message;
            try
            {
                MessageBox.Show(
                    "程序遇到未处理的错误。当前配置尚未写入游戏目录。\r\n\r\n"
                    + "错误详情：" + detail,
                    "GOH FrameTune · 需要处理",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception)
            {
                // 连消息框也无法显示时静默结束，避免二次未处理异常。
            }
        }

        /// <summary>Win32 互操作声明，全部以容错方式调用。</summary>
        private static class NativeMethods
        {
            /// <summary>设置每显示器 DPI 感知上下文（Windows 10 1703+）。</summary>
            [DllImport("user32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            internal static extern bool SetProcessDpiAwarenessContext(IntPtr context);

            /// <summary>回退到系统 DPI 感知。</summary>
            [DllImport("user32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            internal static extern bool SetProcessDPIAware();

            /// <summary>获取标准句柄。</summary>
            [DllImport("kernel32.dll", SetLastError = true)]
            internal static extern IntPtr GetStdHandle(int stdHandle);

            /// <summary>返回句柄类型；0 表示未知/无控制台。</summary>
            [DllImport("kernel32.dll", SetLastError = true)]
            internal static extern uint GetFileType(IntPtr handle);

            /// <summary>附着到父进程控制台。</summary>
            [DllImport("kernel32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            internal static extern bool AttachConsole(int processId);
        }
    }
}
