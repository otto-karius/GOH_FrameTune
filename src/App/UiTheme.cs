using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GohFrameTune.App
{
    /// <summary>界面主题模式；默认深海光学暗色。</summary>
    public enum UiThemeMode
    {
        /// <summary>深海光学暗色主题。</summary>
        Dark,

        /// <summary>晨雾光学浅色主题。</summary>
        Light
    }

    /// <summary>
    /// UI 方案 5 精密光学双主题的统一设计令牌、字体缓存与绘图工具。
    /// 全部颜色都通过 CurrentMode 动态解析，切换主题后重建界面即可整体换肤。
    /// </summary>
    public static class UiTheme
    {
        private static readonly Color DarkCanvas = FromHtml("#161D29");

        private static readonly Color DarkSidebar = FromHtml("#111722");

        private static readonly Color DarkTopBar = FromHtml("#121925");

        private static readonly Color DarkCard = FromHtml("#1F2A3A");

        private static readonly Color DarkCardElevated = FromHtml("#243246");

        private static readonly Color DarkBorder = FromHtml("#2E3D54");

        private static readonly Color DarkDividerStrong = FromHtml("#3B4E6B");

        private static readonly Color DarkPrimary = FromHtml("#38BDF8");

        private static readonly Color DarkPrimaryHover = FromHtml("#0EA5E9");

        private static readonly Color DarkPrimaryPressed = FromHtml("#0284C7");

        private static readonly Color DarkPrimarySoft = FromHtml("#1A3348");

        private static readonly Color DarkOnPrimary = FromHtml("#09131F");

        private static readonly Color DarkSuccess = FromHtml("#10B981");

        private static readonly Color DarkSuccessSoft = FromHtml("#132F2B");

        private static readonly Color DarkCopper = FromHtml("#F59E0B");

        private static readonly Color DarkCopperSoft = FromHtml("#332714");

        private static readonly Color DarkDanger = FromHtml("#F87171");

        private static readonly Color DarkDangerSoft = FromHtml("#361C22");

        private static readonly Color DarkWarmBorder = FromHtml("#F59E0B");

        private static readonly Color DarkWarmSoft = FromHtml("#2E2414");

        private static readonly Color DarkText = FromHtml("#E2E8F0");

        private static readonly Color DarkTextMuted = FromHtml("#94A3B8");

        private static readonly Color DarkTextDisabled = FromHtml("#64748B");

        private static readonly Color DarkInputBack = FromHtml("#151E2C");

        private static readonly Color DarkSecondaryHover = FromHtml("#273549");

        private static readonly Color LightCanvas = FromHtml("#F3F6FA");

        private static readonly Color LightSidebar = FromHtml("#EAF0F7");

        private static readonly Color LightTopBar = FromHtml("#FFFFFF");

        private static readonly Color LightCard = FromHtml("#FFFFFF");

        private static readonly Color LightCardElevated = FromHtml("#F8FAFC");

        private static readonly Color LightBorder = FromHtml("#CBD5E1");

        private static readonly Color LightDividerStrong = FromHtml("#94A3B8");

        private static readonly Color LightPrimary = FromHtml("#0284C7");

        private static readonly Color LightPrimaryHover = FromHtml("#0369A1");

        private static readonly Color LightPrimaryPressed = FromHtml("#075985");

        private static readonly Color LightPrimarySoft = FromHtml("#E0F2FE");

        private static readonly Color LightOnPrimary = FromHtml("#FFFFFF");

        private static readonly Color LightSuccess = FromHtml("#059669");

        private static readonly Color LightSuccessSoft = FromHtml("#ECFDF5");

        private static readonly Color LightCopper = FromHtml("#D97706");

        private static readonly Color LightCopperSoft = FromHtml("#FEF3C7");

        private static readonly Color LightDanger = FromHtml("#DC2626");

        private static readonly Color LightDangerSoft = FromHtml("#FEF2F2");

        private static readonly Color LightWarmBorder = FromHtml("#D97706");

        private static readonly Color LightWarmSoft = FromHtml("#FFFBEB");

        private static readonly Color LightText = FromHtml("#0F172A");

        private static readonly Color LightTextMuted = FromHtml("#475569");

        private static readonly Color LightTextDisabled = FromHtml("#94A3B8");

        private static readonly Color LightInputBack = FromHtml("#FFFFFF");

        private static readonly Color LightSecondaryHover = FromHtml("#F1F5F9");

        private static UiThemeMode _currentMode = UiThemeMode.Dark;

        private static readonly string UiFamilyName = ResolveFamily(
            "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI");

        private static readonly string MonoFamilyName = ResolveFamily(
            "Consolas", "Cascadia Mono", "Courier New");

        private static readonly Dictionary<string, Font> FontCache =
            new Dictionary<string, Font>(StringComparer.Ordinal);

        private static readonly Dictionary<int, SolidBrush> BrushCache =
            new Dictionary<int, SolidBrush>();

        private static readonly object SyncRoot = new object();

        private static Icon _appIcon;

        /// <summary>当前界面主题模式；默认深海光学暗色。</summary>
        public static UiThemeMode CurrentMode
        {
            get { return _currentMode; }
        }

        /// <summary>当前主题的配置标识，仅 dark 或 light。</summary>
        public static string CurrentThemeName
        {
            get { return _currentMode == UiThemeMode.Light ? "light" : "dark"; }
        }

        /// <summary>切换双主题色板；已创建的控件在重绘后读取新颜色。</summary>
        /// <param name="mode">目标主题模式。</param>
        public static void ApplyTheme(UiThemeMode mode)
        {
            lock (SyncRoot)
            {
                _currentMode = mode == UiThemeMode.Light
                    ? UiThemeMode.Light : UiThemeMode.Dark;
            }
        }

        /// <summary>按 dark/light 字符串切换主题；未知值安全回退暗色。</summary>
        /// <param name="themeName">主题标识。</param>
        public static void ApplyTheme(string themeName)
        {
            ApplyTheme(ParseTheme(themeName));
        }

        /// <summary>把主题标识规范为枚举。</summary>
        /// <param name="themeName">主题标识。</param>
        /// <returns>规范化主题模式。</returns>
        public static UiThemeMode ParseTheme(string themeName)
        {
            if (!string.IsNullOrEmpty(themeName)
                && string.Equals(themeName.Trim(), "light",
                    StringComparison.OrdinalIgnoreCase))
            {
                return UiThemeMode.Light;
            }
            return UiThemeMode.Dark;
        }

        /// <summary>主画布；暗色深海蓝 / 浅色晨雾白。</summary>
        public static Color Canvas
        {
            get { return _currentMode == UiThemeMode.Light ? LightCanvas : DarkCanvas; }
        }

        /// <summary>左侧导航栏背景。</summary>
        public static Color Sidebar
        {
            get { return _currentMode == UiThemeMode.Light ? LightSidebar : DarkSidebar; }
        }

        /// <summary>顶栏背景。</summary>
        public static Color TopBar
        {
            get { return _currentMode == UiThemeMode.Light ? LightTopBar : DarkTopBar; }
        }

        /// <summary>标准卡片背景。</summary>
        public static Color Card
        {
            get { return _currentMode == UiThemeMode.Light ? LightCard : DarkCard; }
        }

        /// <summary>抬升卡片背景，用于嵌套层级。</summary>
        public static Color CardElevated
        {
            get { return _currentMode == UiThemeMode.Light ? LightCardElevated : DarkCardElevated; }
        }

        /// <summary>1px 精细边框。</summary>
        public static Color Border
        {
            get { return _currentMode == UiThemeMode.Light ? LightBorder : DarkBorder; }
        }

        /// <summary>需要更强层级时的分隔线。</summary>
        public static Color DividerStrong
        {
            get { return _currentMode == UiThemeMode.Light ? LightDividerStrong : DarkDividerStrong; }
        }

        /// <summary>主动作冰青 / 钴蓝。</summary>
        public static Color Primary
        {
            get { return _currentMode == UiThemeMode.Light ? LightPrimary : DarkPrimary; }
        }

        /// <summary>主动作悬停态。</summary>
        public static Color PrimaryHover
        {
            get { return _currentMode == UiThemeMode.Light ? LightPrimaryHover : DarkPrimaryHover; }
        }

        /// <summary>主动作按下态。</summary>
        public static Color PrimaryPressed
        {
            get { return _currentMode == UiThemeMode.Light ? LightPrimaryPressed : DarkPrimaryPressed; }
        }

        /// <summary>柔主色底，用于激活导航与选中分段。</summary>
        public static Color PrimarySoft
        {
            get { return _currentMode == UiThemeMode.Light ? LightPrimarySoft : DarkPrimarySoft; }
        }

        /// <summary>主色上的前景色。</summary>
        public static Color OnPrimary
        {
            get { return _currentMode == UiThemeMode.Light ? LightOnPrimary : DarkOnPrimary; }
        }

        /// <summary>成功状态色。</summary>
        public static Color Success
        {
            get { return _currentMode == UiThemeMode.Light ? LightSuccess : DarkSuccess; }
        }

        /// <summary>成功柔底。</summary>
        public static Color SuccessSoft
        {
            get { return _currentMode == UiThemeMode.Light ? LightSuccessSoft : DarkSuccessSoft; }
        }

        /// <summary>暖铜警示。</summary>
        public static Color Copper
        {
            get { return _currentMode == UiThemeMode.Light ? LightCopper : DarkCopper; }
        }

        /// <summary>暖铜柔底。</summary>
        public static Color CopperSoft
        {
            get { return _currentMode == UiThemeMode.Light ? LightCopperSoft : DarkCopperSoft; }
        }

        /// <summary>高危红线。</summary>
        public static Color Danger
        {
            get { return _currentMode == UiThemeMode.Light ? LightDanger : DarkDanger; }
        }

        /// <summary>高危柔底。</summary>
        public static Color DangerSoft
        {
            get { return _currentMode == UiThemeMode.Light ? LightDangerSoft : DarkDangerSoft; }
        }

        /// <summary>暖金强调描边，用于赞赏支持按钮。</summary>
        public static Color WarmBorder
        {
            get { return _currentMode == UiThemeMode.Light ? LightWarmBorder : DarkWarmBorder; }
        }

        /// <summary>暖金柔底。</summary>
        public static Color WarmSoft
        {
            get { return _currentMode == UiThemeMode.Light ? LightWarmSoft : DarkWarmSoft; }
        }

        /// <summary>主文本。</summary>
        public static Color Text
        {
            get { return _currentMode == UiThemeMode.Light ? LightText : DarkText; }
        }

        /// <summary>次文本。</summary>
        public static Color TextMuted
        {
            get { return _currentMode == UiThemeMode.Light ? LightTextMuted : DarkTextMuted; }
        }

        /// <summary>禁用文本。</summary>
        public static Color TextDisabled
        {
            get { return _currentMode == UiThemeMode.Light ? LightTextDisabled : DarkTextDisabled; }
        }

        /// <summary>输入框背景。</summary>
        public static Color InputBack
        {
            get { return _currentMode == UiThemeMode.Light ? LightInputBack : DarkInputBack; }
        }

        /// <summary>次级按钮悬停背景。</summary>
        public static Color SecondaryHover
        {
            get { return _currentMode == UiThemeMode.Light ? LightSecondaryHover : DarkSecondaryHover; }
        }

        /// <summary>正文 9.5pt，用于绝大多数界面文本。</summary>
        public static Font Body
        {
            get { return UiFont(9.5f, FontStyle.Regular); }
        }

        /// <summary>正文强调 9.5pt 粗体。</summary>
        public static Font BodyStrong
        {
            get { return UiFont(9.5f, FontStyle.Bold); }
        }

        /// <summary>说明文字 8.25pt。</summary>
        public static Font Caption
        {
            get { return UiFont(8.25f, FontStyle.Regular); }
        }

        /// <summary>辅助强调文字 8.25pt 粗体。</summary>
        public static Font CaptionStrong
        {
            get { return UiFont(8.25f, FontStyle.Bold); }
        }

        /// <summary>区块标题 10.5pt 粗体。</summary>
        public static Font SectionTitle
        {
            get { return UiFont(10.5f, FontStyle.Bold); }
        }

        /// <summary>卡片标题 12pt 粗体。</summary>
        public static Font CardTitle
        {
            get { return UiFont(12.0f, FontStyle.Bold); }
        }

        /// <summary>页面主标题 18pt 粗体。</summary>
        public static Font PageTitle
        {
            get { return UiFont(18.0f, FontStyle.Bold); }
        }

        /// <summary>品牌标题 15pt 粗体。</summary>
        public static Font BrandTitle
        {
            get { return UiFont(15.0f, FontStyle.Bold); }
        }

        /// <summary>整数与短数值 9pt 等宽字体。</summary>
        public static Font MonoSmall
        {
            get { return MonoFont(9.0f, FontStyle.Regular); }
        }

        /// <summary>哈希与长路径 8.25pt 等宽字体。</summary>
        public static Font MonoCaption
        {
            get { return MonoFont(8.25f, FontStyle.Regular); }
        }

        /// <summary>日志正文 9pt 等宽字体。</summary>
        public static Font MonoLog
        {
            get { return MonoFont(9.0f, FontStyle.Regular); }
        }

        /// <summary>把网页式十六进制色值转换为 GDI+ 颜色。</summary>
        /// <param name="html">形如 #RRGGBB 的色值。</param>
        /// <returns>对应的颜色。</returns>
        public static Color FromHtml(string html)
        {
            return ColorTranslator.FromHtml(html);
        }

        /// <summary>按比例混合两种颜色，用于双主题派生状态色。</summary>
        /// <param name="from">起始色。</param>
        /// <param name="to">目标色。</param>
        /// <param name="amount">0..1 的目标色权重。</param>
        /// <returns>混合后的不透明颜色。</returns>
        public static Color Mix(Color from, Color to, double amount)
        {
            double weight = amount < 0.0 ? 0.0 : (amount > 1.0 ? 1.0 : amount);
            return Color.FromArgb(
                (int)Math.Round(from.R + (to.R - from.R) * weight),
                (int)Math.Round(from.G + (to.G - from.G) * weight),
                (int)Math.Round(from.B + (to.B - from.B) * weight));
        }

        /// <summary>按字体角色返回带缓存的界面字体。</summary>
        /// <param name="size">字号（pt）。</param>
        /// <param name="style">字形。</param>
        /// <returns>可复用的字体实例。</returns>
        public static Font UiFont(float size, FontStyle style)
        {
            return CachedFont(UiFamilyName, size, style);
        }

        /// <summary>按字体角色返回带缓存的等宽字体。</summary>
        /// <param name="size">字号（pt）。</param>
        /// <param name="style">字形。</param>
        /// <returns>可复用的等宽字体。</returns>
        public static Font MonoFont(float size, FontStyle style)
        {
            return CachedFont(MonoFamilyName, size, style);
        }

        /// <summary>返回当前实际可用的界面字体族名称。</summary>
        public static string UiFamily
        {
            get { return UiFamilyName; }
        }

        /// <summary>返回当前实际可用的等宽字体族名称。</summary>
        public static string MonoFamily
        {
            get { return MonoFamilyName; }
        }

        /// <summary>把品牌色应用到窗体基础属性。</summary>
        /// <param name="form">目标窗体。</param>
        public static void ApplyForm(Form form)
        {
            if (form == null)
            {
                throw new ArgumentNullException("form");
            }
            form.BackColor = Canvas;
            form.ForeColor = Text;
            form.Font = Body;
            form.AutoScaleMode = AutoScaleMode.Dpi;
            form.Icon = GetAppIcon();
            form.ShowIcon = true;
        }

        /// <summary>
        /// 返回所有窗体与子弹窗共享的品牌应用图标；首次调用后延迟缓存。
        /// 优先读取主程序 EXE 内嵌的 7 帧 ICO；测试宿主或无法提取时，
        /// 回退到 BrandMark.DrawBrandLogo 现场渲染的 32x32 透明位图。
        /// </summary>
        /// <returns>可复用的应用图标实例。</returns>
        public static Icon GetAppIcon()
        {
            lock (SyncRoot)
            {
                if (_appIcon != null)
                {
                    return _appIcon;
                }
                if (IsBrandHostExecutable())
                {
                    try
                    {
                        string executable = Application.ExecutablePath;
                        if (!string.IsNullOrEmpty(executable))
                        {
                            _appIcon = Icon.ExtractAssociatedIcon(executable);
                        }
                    }
                    catch (Exception)
                    {
                        // 非 EXE、路径不可读或资源缺失时继续走矢量兜底。
                    }
                }
                if (_appIcon == null)
                {
                    _appIcon = CreateBrandIcon();
                }
                return _appIcon;
            }
        }

        /// <summary>判断当前宿主是否为正式主程序，避免测试 EXE 的默认图标混入界面。</summary>
        /// <returns>正式 GOHFrameTune 主程序返回 true。</returns>
        private static bool IsBrandHostExecutable()
        {
            try
            {
                Assembly entry = Assembly.GetEntryAssembly();
                if (entry == null)
                {
                    return false;
                }
                return string.Equals(
                    entry.GetName().Name, "GOHFrameTune",
                    StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>用矢量 Logo 方案 B 渲染 32x32 透明图标，并妥善释放 GDI+ 与 HICON 句柄。</summary>
        /// <returns>新的品牌图标；极端失败时回退系统应用图标。</returns>
        private static Icon CreateBrandIcon()
        {
            const int IconSize = 32;
            try
            {
                using (Bitmap bitmap = new Bitmap(
                    IconSize, IconSize, PixelFormat.Format32bppArgb))
                {
                    using (Graphics graphics = Graphics.FromImage(bitmap))
                    {
                        graphics.Clear(Color.Transparent);
                        BrandMark.DrawBrandLogo(
                            graphics, new RectangleF(0, 0, IconSize, IconSize));
                    }
                    IntPtr handle = IntPtr.Zero;
                    try
                    {
                        handle = bitmap.GetHicon();
                        using (Icon temporary = Icon.FromHandle(handle))
                        {
                            return (Icon)temporary.Clone();
                        }
                    }
                    finally
                    {
                        if (handle != IntPtr.Zero)
                        {
                            DestroyIcon(handle);
                        }
                    }
                }
            }
            catch (Exception)
            {
                return SystemIcons.Application;
            }
        }

        /// <summary>释放由 Bitmap.GetHicon 创建的 Win32 图标句柄。</summary>
        /// <param name="handle">图标句柄。</param>
        /// <returns>成功释放时返回 true。</returns>
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr handle);

        /// <summary>
        /// 读取控件当前水平 DPI 并换算为缩放比例；失败或低于 96 DPI 时回退 1.0。
        /// </summary>
        /// <param name="control">用于读取 DPI 的控件；允许为 null。</param>
        /// <returns>不小于 1.0 的 DPI 缩放比例。</returns>
        public static float GetDpiScale(Control control)
        {
            if (control == null)
            {
                return 1.0f;
            }
            try
            {
                using (Graphics graphics = control.CreateGraphics())
                {
                    float scale = graphics.DpiX / 96.0f;
                    if (float.IsNaN(scale) || float.IsInfinity(scale) || scale < 1.0f)
                    {
                        return 1.0f;
                    }
                    return scale;
                }
            }
            catch (Exception)
            {
                // 控件尚未创建句柄或绘图表面不可用时安全回退到 100%。
                return 1.0f;
            }
        }

        /// <summary>
        /// 把 96 DPI 设计像素换算为当前 DPI 像素；100% 时保持精确原值。
        /// </summary>
        /// <param name="px">96 DPI 下的设计像素。</param>
        /// <param name="scale">DPI 缩放比例。</param>
        /// <returns>四舍五入后的像素值。</returns>
        public static int Scale(int px, float scale)
        {
            float safe = scale;
            if (float.IsNaN(safe) || float.IsInfinity(safe) || safe <= 0.0f)
            {
                safe = 1.0f;
            }
            return (int)Math.Round(
                px * (double)safe, MidpointRounding.AwayFromZero);
        }

        /// <summary>把四边 96 DPI 设计像素边距换算为当前 DPI 边距。</summary>
        /// <param name="left">左边距。</param>
        /// <param name="top">上边距。</param>
        /// <param name="right">右边距。</param>
        /// <param name="bottom">下边距。</param>
        /// <param name="scale">DPI 缩放比例。</param>
        /// <returns>缩放后的边距。</returns>
        public static Padding ScalePadding(
            int left, int top, int right, int bottom, float scale)
        {
            return new Padding(
                Scale(left, scale), Scale(top, scale),
                Scale(right, scale), Scale(bottom, scale));
        }

        /// <summary>创建统一风格的普通标签。</summary>
        /// <param name="text">标签文本。</param>
        /// <param name="font">字体角色。</param>
        /// <param name="color">文本颜色。</param>
        /// <returns>已配置的标签。</returns>
        public static Label CreateLabel(string text, Font font, Color color)
        {
            Label label = new Label();
            label.Text = text == null ? string.Empty : text;
            label.Font = font;
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.AutoSize = true;
            label.Margin = new Padding(0);
            label.UseMnemonic = false;
            return label;
        }

        /// <summary>创建统一风格的说明标签，并允许自动换行。</summary>
        /// <param name="text">标签文本。</param>
        /// <param name="font">字体角色。</param>
        /// <param name="color">文本颜色。</param>
        /// <param name="width">固定宽度， 表示自动宽度。</param>
        /// <returns>已配置的标签。</returns>
        public static Label CreateWrappedLabel(
            string text, Font font, Color color, int width)
        {
            Label label = CreateLabel(text, font, color);
            label.AutoSize = false;
            label.Width = width < 0 ? 0 : width;
            label.Height = 44;
            label.AutoEllipsis = false;
            return label;
        }

        /// <summary>创建输入框；背景与前景自动跟随当前主题。</summary>
        /// <param name="text">初始文本。</param>
        /// <returns>已配置的文本框。</returns>
        public static TextBox CreateTextBox(string text)
        {
            TextBox box = new TextBox();
            box.Text = text == null ? string.Empty : text;
            box.Font = Body;
            box.ForeColor = Text;
            box.BackColor = InputBack;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Margin = new Padding(0);
            box.ShortcutsEnabled = true;
            return box;
        }

        /// <summary>创建等宽只读输入框，用于绝对路径与 SHA-256。</summary>
        /// <param name="text">初始文本。</param>
        /// <param name="multiline">是否多行。</param>
        /// <returns>已配置的只读文本框。</returns>
        public static TextBox CreateReadOnlyMonoBox(string text, bool multiline)
        {
            TextBox box = new TextBox();
            box.Text = text == null ? string.Empty : text;
            box.Font = MonoSmall;
            box.ForeColor = Text;
            box.BackColor = InputBack;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.ReadOnly = true;
            box.Multiline = multiline;
            box.WordWrap = multiline;
            box.ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None;
            box.Margin = new Padding(0);
            box.ShortcutsEnabled = true;
            return box;
        }

        /// <summary>应用数字输入框的统一外观。</summary>
        /// <param name="box">数字输入框。</param>
        public static void StyleNumericUpDown(NumericUpDown box)
        {
            if (box == null)
            {
                throw new ArgumentNullException("box");
            }
            box.Font = MonoSmall;
            box.ForeColor = Text;
            box.BackColor = InputBack;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.TextAlign = HorizontalAlignment.Right;
            box.Margin = new Padding(0);
        }

        /// <summary>创建带缓存的纯色画刷。</summary>
        /// <param name="color">画刷颜色。</param>
        /// <returns>可复用的画刷。</returns>
        public static SolidBrush Brush(Color color)
        {
            lock (SyncRoot)
            {
                int key = color.ToArgb();
                SolidBrush brush;
                if (!BrushCache.TryGetValue(key, out brush))
                {
                    brush = new SolidBrush(color);
                    BrushCache.Add(key, brush);
                }
                return brush;
            }
        }

        /// <summary>创建圆角矩形路径；半径为 0 时返回普通矩形。</summary>
        /// <param name="rect">目标矩形。</param>
        /// <param name="radius">圆角半径。</param>
        /// <returns>调用方负责释放的路径。</returns>
        public static GraphicsPath RoundedPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius <= 0 || rect.Width <= 1 || rect.Height <= 1)
            {
                path.AddRectangle(rect);
                path.CloseFigure();
                return path;
            }
            int safe = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2);
            int diameter = safe * 2;
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(
                rect.Right - diameter, rect.Bottom - diameter,
                diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>填充圆角矩形，并在内部画 1px 高光边。</summary>
        /// <param name="graphics">绘图表面。</param>
        /// <param name="rect">矩形区域。</param>
        /// <param name="fill">填充颜色。</param>
        /// <param name="border">边框颜色。</param>
        /// <param name="radius">圆角半径。</param>
        public static void DrawCard(
            Graphics graphics, Rectangle rect, Color fill, Color border, int radius)
        {
            Smooth(graphics);
            Rectangle body = new Rectangle(rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
            using (GraphicsPath path = RoundedPath(body, radius))
            using (SolidBrush background = new SolidBrush(fill))
            using (Pen pen = new Pen(border, 1.0f))
            {
                graphics.FillPath(background, path);
                graphics.DrawPath(pen, path);
            }
        }

        /// <summary>开启高质量抗锯齿，供全部自绘控件复用。</summary>
        /// <param name="graphics">绘图表面。</param>
        public static void Smooth(Graphics graphics)
        {
            if (graphics == null)
            {
                throw new ArgumentNullException("graphics");
            }
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.CompositingQuality = CompositingQuality.HighQuality;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        }

        /// <summary>沿父链解析实际不透明背景色，供透明自绘子控件清屏使用。</summary>
        /// <param name="control">起始控件。</param>
        /// <returns>第一个不透明父背景色；找不到时返回卡片色。</returns>
        public static Color ResolveBackColor(Control control)
        {
            Control current = control == null ? null : control.Parent;
            while (current != null)
            {
                if (current is SurfaceCard)
                {
                    return Card;
                }
                if (current is RoundedPanel)
                {
                    RoundedPanel rounded = current as RoundedPanel;
                    if (rounded != null)
                    {
                        return rounded.FillColor;
                    }
                }
                if (current.BackColor.A == 255)
                {
                    return current.BackColor;
                }
                current = current.Parent;
            }
            return Card;
        }

        /// <summary>按当前区域宽度把文本截断为带省略号的单行。</summary>
        /// <param name="text">原始文本。</param>
        /// <param name="font">测量字体。</param>
        /// <param name="width">可用宽度。</param>
        /// <returns>可安全绘制的单行文本。</returns>
        public static string Ellipsize(string text, Font font, int width)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            if (width <= 0)
            {
                return string.Empty;
            }
            if (TextRenderer.MeasureText(
                    text, font, new Size(int.MaxValue, int.MaxValue),
                    TextFormatFlags.NoPadding).Width <= width)
            {
                return text;
            }
            const string Tail = "…";
            int low = 0;
            int high = text.Length;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                string candidate = text.Substring(0, middle) + Tail;
                int measured = TextRenderer.MeasureText(
                    candidate, font, new Size(int.MaxValue, int.MaxValue),
                    TextFormatFlags.NoPadding).Width;
                if (measured <= width)
                {
                    low = middle;
                }
                else
                {
                    high = middle - 1;
                }
            }
            return text.Substring(0, low) + Tail;
        }

        /// <summary>把字节数格式化为带千位分隔的可读文本。</summary>
        /// <param name="bytes">字节数。</param>
        /// <returns>形如 12,345 的文本。</returns>
        public static string FormatBytes(long bytes)
        {
            return bytes.ToString("N0", CultureInfo.InvariantCulture) + " 字节";
        }

        /// <summary>按 B、KB、MB 格式化容量，用于摘要与日志。</summary>
        /// <param name="bytes">字节数。</param>
        /// <returns>简短容量文本。</returns>
        public static string FormatSize(long bytes)
        {
            if (bytes >= 1024L * 1024L)
            {
                return (bytes / (1024.0 * 1024.0)).ToString(
                    "0.0", CultureInfo.InvariantCulture) + " MB";
            }
            if (bytes >= 1024L)
            {
                return (bytes / 1024.0).ToString(
                    "0.0", CultureInfo.InvariantCulture) + " KB";
            }
            return bytes.ToString(CultureInfo.InvariantCulture) + " B";
        }

        /// <summary>返回用于诊断的字体缓存数量。</summary>
        public static int CachedFontCount
        {
            get
            {
                lock (SyncRoot)
                {
                    return FontCache.Count;
                }
            }
        }

        /// <summary>按字体族、字号与字形创建或复用字体。</summary>
        /// <param name="family">字体族名称。</param>
        /// <param name="size">字号。</param>
        /// <param name="style">字形。</param>
        /// <returns>缓存字体。</returns>
        private static Font CachedFont(string family, float size, FontStyle style)
        {
            string key = family + "|"
                + size.ToString("0.##", CultureInfo.InvariantCulture) + "|"
                + ((int)style).ToString(CultureInfo.InvariantCulture);
            lock (SyncRoot)
            {
                Font font;
                if (!FontCache.TryGetValue(key, out font))
                {
                    font = new Font(family, size, style, GraphicsUnit.Point);
                    FontCache.Add(key, font);
                }
                return font;
            }
        }

        /// <summary>按优先顺序解析系统中真实存在的字体族。</summary>
        /// <param name="candidates">候选字体族名称。</param>
        /// <returns>第一个可用的字体族名称。</returns>
        private static string ResolveFamily(params string[] candidates)
        {
            try
            {
                using (InstalledFontCollection installed = new InstalledFontCollection())
                {
                    FontFamily[] families = installed.Families;
                    for (int candidateIndex = 0;
                        candidateIndex < candidates.Length; candidateIndex++)
                    {
                        for (int index = 0; index < families.Length; index++)
                        {
                            if (string.Equals(
                                families[index].Name, candidates[candidateIndex],
                                StringComparison.OrdinalIgnoreCase))
                            {
                                return families[index].Name;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // 字体枚举在受限环境中可能失败，继续走安全回退。
            }
            return SystemFonts.MessageBoxFont.FontFamily.Name;
        }
    }
}
