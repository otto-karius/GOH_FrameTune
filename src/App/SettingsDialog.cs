using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using GohFrameTune.Core;
using Timer = System.Windows.Forms.Timer;

namespace GohFrameTune.App
{
    /// <summary>
    /// 三页签设置与关于窗体：常规设置、路径与安全、关于。
    /// 全部尺寸按当前 DPI 缩放，全部文本跟随中英双语，全部颜色跟随双主题。
    /// </summary>
    public sealed class SettingsDialog : Form
    {
        /// <summary>设置页签数量。</summary>
        public const int SettingsTabCount = 3;

        private readonly MainForm _mainForm;

        private readonly Timer _refreshTimer;

        private string _language;

        private float _dpiScale = 1.0f;

        private const int WmDpiChanged = 0x02E0;

        private bool _dpiRebuilding;

        private SegmentedControl _tabs;

        private Panel _pageHost;

        private Panel[] _pages;

        private int _activeTab;

        private bool _suppress;

        private bool _timerDisposed;

        private Label _statusLabel;

        private Label _gameDirValue;

        private Label _aboutStatus;

        private Label _aboutGameVersion;

        private SurfaceCard _aboutIntroCard;

        private Label _aboutIntroLabel;

        private bool _updatingIntroHeight;

        private SegmentedControl _languageSegment;

        private SegmentedControl _themeSegment;

        private SegmentedControl _defaultInstallSegment;

        private ToggleSwitch _autoScanSwitch;

        /// <summary>关于页容器与纵向堆叠宿主，用于状态切换后重算高度。</summary>
        private Panel _aboutPage;

        private FlowLayoutPanel _aboutStack;

        /// <summary>关于页四项操作按钮所在的可换行流式容器。</summary>
        private FlowLayoutPanel _aboutActions;

        /// <summary>“版本更新”卡片与内容宿主。</summary>
        private SurfaceCard _updateCard;

        private Panel _updateFlow;

        private StatusBadge _updateStatusBadge;

        private ActionButton _checkUpdateButton;

        private ActionButton _githubRepoButton;

        private ActionButton _updateSetupButton;

        private ActionButton _updatePortableButton;

        /// <summary>最近一次检测结果；语言/主题热切换时必须完整保留。</summary>
        private UpdateCheckResult _lastUpdateResult;

        /// <summary>0 表示空闲，1 表示正在检测；通过 Interlocked 防止并发重入。</summary>
        private int _updateCheckBusy;

        /// <summary>检测请求序号，用于丢弃过期或窗体已关闭的结果。</summary>
        private int _updateRequestSerial;

        /// <summary>上一次渲染更新卡片时使用的内容宽度，避免重复重建。</summary>
        private int _updateCardLayoutWidth = -1;

        /// <summary>更新卡片内部重建重入保护。</summary>
        private bool _renderingUpdateCard;

        /// <summary>关于页整体布局重算重入保护。</summary>
        private bool _refreshingAboutLayout;

        /// <summary>使用主窗体回调上下文创建设置对话框。</summary>
        /// <param name="mainForm">主窗体；不能为空。</param>
        /// <param name="language">初始界面语言。</param>
        public SettingsDialog(MainForm mainForm, string language)
        {
            if (mainForm == null)
            {
                throw new ArgumentNullException("mainForm");
            }
            _mainForm = mainForm;
            _language = Localization.NormalizeLanguage(language);
            UiTheme.ApplyForm(this);
            Screen targetScreen = UiTheme.GetTargetScreen(mainForm);
            _dpiScale = targetScreen == null
                ? 1.0f : UiTheme.GetDpiScaleForScreen(targetScreen);
            Text = T("settings.title");
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = false;
            ShowIcon = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Rectangle workingArea = targetScreen == null
                ? Rectangle.Empty : targetScreen.WorkingArea;
            AdaptiveWindowMetrics metrics = UiTheme.ClampMetricsToWorkingRatio(
                UiTheme.ComputeAdaptiveWindowMetrics(
                    workingArea, _dpiScale,
                    880, 730, 760, 620, false, 880, 730),
                workingArea, 0.92);
            ClientSize = metrics.InitialSize;
            MinimumSize = metrics.MinimumSize;
            Padding = new Padding(0);
            _pages = new Panel[SettingsTabCount];
            _activeTab = 0;
            _refreshTimer = new Timer();
            _refreshTimer.Interval = 900;
            _refreshTimer.Tick += RefreshTimerTick;
            BuildShell();
            Shown += SettingsShown;
            FormClosed += SettingsClosed;
        }

        /// <summary>页签总数；固定为 3。</summary>
        public int TabCount
        {
            get { return SettingsTabCount; }
        }

        /// <summary>当前激活页签索引，0 为常规设置。</summary>
        public int ActiveTabIndex
        {
            get { return _activeTab; }
        }

        /// <summary>当前界面语言。</summary>
        public string Language
        {
            get { return _language; }
        }

        /// <summary>当前主题模式。</summary>
        public UiThemeMode ThemeMode
        {
            get { return UiTheme.ParseTheme(_mainForm.CurrentThemeName); }
        }

        /// <summary>
        /// 关于页实时游戏版本状态文本；与主界面顶栏版本胶囊 100% 同步。
        /// </summary>
        public string AboutGameVersionText
        {
            get
            {
                return _aboutGameVersion == null
                    ? string.Empty : _aboutGameVersion.Text;
            }
        }

        /// <summary>自动化接口：关于页是否存在可用的“检测更新”按钮。</summary>
        public bool HasUpdateCheckButton
        {
            get
            {
                return _checkUpdateButton != null && !_checkUpdateButton.IsDisposed;
            }
        }

        /// <summary>自动化接口：关于页是否存在可用的“GitHub 仓库”按钮。</summary>
        public bool HasGitHubRepoButton
        {
            get
            {
                return _githubRepoButton != null && !_githubRepoButton.IsDisposed;
            }
        }

        /// <summary>自动化接口：当前更新卡片状态徽章文本；无卡片时为空字符串。</summary>
        public string UpdateStatusText
        {
            get
            {
                return _updateStatusBadge == null || _updateStatusBadge.IsDisposed
                    ? string.Empty : _updateStatusBadge.Text;
            }
        }

        /// <summary>
        /// 自动化接口：当前是否处于“发现新版本”状态且至少存在一个可下载附件。
        /// </summary>
        public bool HasUpdateDownloadButtons
        {
            get
            {
                if (_lastUpdateResult == null
                    || _lastUpdateResult.Status != UpdateCheckStatus.UpdateAvailable)
                {
                    return false;
                }
                return (_updateSetupButton != null && !_updateSetupButton.IsDisposed)
                    || (_updatePortableButton != null && !_updatePortableButton.IsDisposed);
            }
        }

        /// <summary>
        /// 自动化接口：直接把检测结果渲染到更新卡片，全程不联网、不写盘。
        /// </summary>
        /// <param name="result">检测结果；为 null 时回到未检测状态。</param>
        public void ApplyUpdateResultForTest(UpdateCheckResult result)
        {
            if (IsDisposed || Disposing)
            {
                return;
            }
            Interlocked.Increment(ref _updateRequestSerial);
            Interlocked.Exchange(ref _updateCheckBusy, 0);
            _lastUpdateResult = result;
            RenderUpdateCard();
        }

        /// <summary>
        /// 自动化接口：使用注入抓取器同步执行一次完全离线的更新检测并立即渲染。
        /// fetch 为 null 时不发起任何网络请求，直接返回当前缓存结果。
        /// </summary>
        /// <param name="fetch">只读字节抓取器；测试必须注入离线实现。</param>
        /// <returns>本次检测结果；fetch 为 null 时为当前缓存结果。</returns>
        public UpdateCheckResult TriggerUpdateCheckForTest(UpdateFetchBytes fetch)
        {
            if (fetch == null || IsDisposed || Disposing)
            {
                return _lastUpdateResult;
            }
            if (Interlocked.CompareExchange(ref _updateCheckBusy, 1, 0) != 0)
            {
                return _lastUpdateResult;
            }
            // 作废可能仍在排队中的旧后台结果，确保同步测试结果不被迟到回调覆盖。
            Interlocked.Increment(ref _updateRequestSerial);
            UpdateCheckResult result = null;
            try
            {
                result = UpdateService.CheckLatest(
                    Product.AppVersion, _language, fetch);
                _lastUpdateResult = result;
            }
            finally
            {
                Interlocked.Exchange(ref _updateCheckBusy, 0);
                RenderUpdateCard();
            }
            return result;
        }

        /// <summary>自动化接口：切换到指定页签，越界值被安全忽略。</summary>
        /// <param name="index">目标页签索引。</param>
        public void SwitchTabForTest(int index)
        {
            SwitchTab(index);
        }

        /// <summary>自动化接口：按真实设置页语言回调路径重建界面，不显示对话框。</summary>
        /// <param name="language">目标语言代码。</param>
        public void SwitchLanguageForTest(string language)
        {
            ApplyLanguage(Localization.NormalizeLanguage(language));
        }

        /// <summary>自动化接口：按真实设置页主题回调路径重建界面，不显示对话框。</summary>
        /// <param name="mode">目标主题模式。</param>
        public void SwitchThemeForTest(UiThemeMode mode)
        {
            ApplyTheme(mode);
        }

        /// <summary>切换到指定页签。</summary>
        /// <param name="index">目标页签索引。</param>
        public void SwitchTab(int index)
        {
            if (index < 0 || index >= SettingsTabCount || _pages == null)
            {
                return;
            }
            _activeTab = index;
            for (int pageIndex = 0; pageIndex < _pages.Length; pageIndex++)
            {
                Panel page = _pages[pageIndex];
                if (page != null)
                {
                    page.Visible = pageIndex == index;
                }
            }
            if (_tabs != null && _tabs.SelectedIndex != index)
            {
                bool previous = _suppress;
                _suppress = true;
                try
                {
                    _tabs.SelectedIndex = index;
                }
                finally
                {
                    _suppress = previous;
                }
            }
            if (index == 1)
            {
                RefreshGameDirLabel();
            }
            if (index == 2)
            {
                RefreshAboutGameVersion();
            }
        }

        /// <summary>按 96 DPI 设计像素创建控件尺寸。</summary>
        /// <param name="px">96 DPI 下的设计像素。</param>
        /// <returns>当前 DPI 下的像素值。</returns>
        private int S(int px)
        {
            return UiTheme.Scale(px, _dpiScale);
        }

        /// <summary>
        /// 处理跨屏 DPI 变化：更新缩放、钳制窗口边界并重建三页签内容。
        /// </summary>
        /// <param name="m">Windows 消息。</param>
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmDpiChanged && !_dpiRebuilding)
            {
                // 先让 WinForms 完成 DPI 消息链处理，再以显式缩放重建并钳制边界，
                // 避免默认处理用系统建议矩形覆盖工作区安全边界。
                base.WndProc(ref m);
                float nextScale = UiTheme.ReadDpiScaleFromWParam(m.WParam);
                if (Math.Abs(nextScale - _dpiScale) >= 0.01f)
                {
                    _dpiRebuilding = true;
                    try
                    {
                        Screen screen = UiTheme.GetTargetScreen(this);
                        Rectangle workingArea = screen == null
                            ? Rectangle.Empty : screen.WorkingArea;
                        AdaptiveWindowMetrics metrics =
                            UiTheme.ClampMetricsToWorkingRatio(
                                UiTheme.ComputeAdaptiveWindowMetrics(
                                    workingArea, nextScale,
                                    880, 730, 760, 620, false, 880, 730),
                                workingArea, 0.92);
                        MinimumSize = metrics.MinimumSize;
                        Rectangle suggested =
                            UiTheme.ReadSuggestedBoundsFromLParam(m.LParam);
                        if (suggested.Width <= 0 || suggested.Height <= 0)
                        {
                            suggested = Bounds;
                        }
                        _dpiScale = nextScale;
                        Bounds = UiTheme.ClampWindowBounds(
                            suggested, workingArea, metrics.MinimumSize);
                        RebuildUi();
                    }
                    finally
                    {
                        _dpiRebuilding = false;
                    }
                    return;
                }
                return;
            }
            base.WndProc(ref m);
        }

        /// <summary>按 96 DPI 设计像素创建四边边距。</summary>
        /// <param name="left">左边距。</param>
        /// <param name="top">上边距。</param>
        /// <param name="right">右边距。</param>
        /// <param name="bottom">下边距。</param>
        /// <returns>当前 DPI 下的边距。</returns>
        private Padding SP(int left, int top, int right, int bottom)
        {
            return UiTheme.ScalePadding(left, top, right, bottom, _dpiScale);
        }

        /// <summary>读取当前语言文本。</summary>
        /// <param name="key">本地化键。</param>
        /// <returns>本地化文本。</returns>
        private string T(string key)
        {
            return Localization.Get(_language, key);
        }

        /// <summary>构造窗体外壳、顶部分段页签与底部关闭按钮。</summary>
        private void BuildShell()
        {
            SuspendLayout();
            try
            {
                TableLayoutPanel root = new TableLayoutPanel();
                root.Dock = DockStyle.Fill;
                root.ColumnCount = 1;
                root.RowCount = 5;
                root.BackColor = UiTheme.Canvas;
                root.Padding = new Padding(0);
                root.Margin = new Padding(0);
                root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(4)));
                root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(86)));
                root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(50)));
                root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(60)));
                Panel accent = new Panel();
                accent.Dock = DockStyle.Fill;
                accent.BackColor = UiTheme.Primary;
                accent.Margin = new Padding(0);
                root.Controls.Add(accent, 0, 0);
                root.Controls.Add(BuildHeader(), 0, 1);
                Panel tabHost = new Panel();
                tabHost.Dock = DockStyle.Fill;
                tabHost.BackColor = UiTheme.Canvas;
                tabHost.Margin = SP(24, 2, 24, 4);
                _tabs = new SegmentedControl();
                _tabs.Dock = DockStyle.Fill;
                _tabs.Font = UiTheme.BodyStrong;
                _tabs.Items = new string[]
                {
                    T("tab.settings.general"),
                    T("tab.settings.paths"),
                    T("tab.settings.about")
                };
                _tabs.SelectedIndex = _activeTab;
                _tabs.SelectedIndexChanged += TabsChanged;
                tabHost.Controls.Add(_tabs);
                root.Controls.Add(tabHost, 0, 2);
                _pageHost = new Panel();
                _pageHost.Dock = DockStyle.Fill;
                _pageHost.BackColor = UiTheme.Canvas;
                _pageHost.Margin = SP(24, 4, 24, 4);
                _pages[0] = BuildGeneralPage();
                _pages[1] = BuildPathsPage();
                _pages[2] = BuildAboutPage();
                for (int index = 0; index < _pages.Length; index++)
                {
                    _pages[index].Dock = DockStyle.Fill;
                    _pages[index].Visible = index == _activeTab;
                    _pageHost.Controls.Add(_pages[index]);
                }
                root.Controls.Add(_pageHost, 0, 3);
                root.Controls.Add(BuildFooter(), 0, 4);
                Controls.Add(root);
            }
            finally
            {
                ResumeLayout(true);
            }
        }

        /// <summary>构造标题与说明。</summary>
        /// <returns>标题面板。</returns>
        private Panel BuildHeader()
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            header.BackColor = UiTheme.Canvas;
            header.Margin = new Padding(0);
            Label title = UiTheme.CreateLabel(
                T("settings.title"), UiTheme.PageTitle, UiTheme.Text);
            title.AutoSize = false;
            title.SetBounds(S(26), S(16), S(600), S(34));
            Label subtitle = UiTheme.CreateLabel(
                Product.AppName + " v" + Product.AppVersion + " · " + Product.AppAuthor,
                UiTheme.Caption, UiTheme.TextMuted);
            subtitle.AutoSize = false;
            subtitle.SetBounds(S(27), S(51), S(700), S(22));
            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            return header;
        }

        /// <summary>构造底部状态与关闭按钮。</summary>
        /// <returns>底部面板。</returns>
        private Panel BuildFooter()
        {
            Panel footer = new Panel();
            footer.Dock = DockStyle.Fill;
            footer.BackColor = UiTheme.Card;
            footer.Margin = new Padding(0);
            footer.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(UiTheme.Border, 1.0f))
                {
                    e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
                }
            };
            _statusLabel = UiTheme.CreateLabel(
                T("settings.saved"), UiTheme.Caption, UiTheme.TextMuted);
            _statusLabel.AutoSize = false;
            _statusLabel.SetBounds(S(24), 0, S(600), S(58));
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            ActionButton close = new ActionButton();
            close.Text = T("common.close");
            close.Style = ActionButtonStyle.Secondary;
            close.SetBounds(S(752), S(13), S(104), S(34));
            close.DialogResult = DialogResult.OK;
            footer.Controls.Add(_statusLabel);
            footer.Controls.Add(close);
            footer.Resize += delegate
            {
                close.Left = Math.Max(
                    S(10), footer.ClientSize.Width - close.Width - S(24));
                close.Top = S(13);
            };
            AcceptButton = close;
            CancelButton = close;
            return footer;
        }

        /// <summary>创建带滚动条的页签容器。</summary>
        /// <returns>页面容器。</returns>
        private Panel CreatePage()
        {
            Panel page = new Panel();
            page.BackColor = UiTheme.Canvas;
            page.Margin = new Padding(0);
            page.Padding = new Padding(0);
            page.AutoScroll = true;
            return page;
        }

        /// <summary>在页面内创建一个纵向堆叠的流式布局。</summary>
        /// <param name="page">目标页面。</param>
        /// <returns>已挂载的堆叠容器。</returns>
        private FlowLayoutPanel AddStack(Panel page)
        {
            FlowLayoutPanel stack = new FlowLayoutPanel();
            stack.FlowDirection = FlowDirection.TopDown;
            stack.WrapContents = false;
            stack.AutoSize = true;
            stack.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            stack.Dock = DockStyle.Top;
            stack.BackColor = UiTheme.Canvas;
            stack.Padding = new Padding(0, 0, 0, S(8));
            stack.Margin = new Padding(0);
            page.Controls.Add(stack);
            page.Resize += delegate { ResizeStack(page, stack); };
            ResizeStack(page, stack);
            return stack;
        }

        /// <summary>把堆叠容器与全部卡片同步到页面可用宽度。</summary>
        /// <param name="page">页面容器。</param>
        /// <param name="stack">纵向堆叠容器。</param>
        private void ResizeStack(Panel page, FlowLayoutPanel stack)
        {
            int width = page.ClientSize.Width
                - (page.VerticalScroll.Visible
                    ? SystemInformation.VerticalScrollBarWidth : 0) - S(2);
            if (width < S(320))
            {
                width = Math.Max(S(280), page.ClientSize.Width - S(2));
            }
            stack.Width = width;
            for (int index = 0; index < stack.Controls.Count; index++)
            {
                stack.Controls[index].Width = width;
            }
        }

        /// <summary>构造常规设置页。</summary>
        /// <returns>页面容器。</returns>
        private Panel BuildGeneralPage()
        {
            Panel page = CreatePage();
            FlowLayoutPanel stack = AddStack(page);
            SurfaceCard languageCard = CreateSettingCard(
                "settings.language", "settings.language.hint", 120);
            _languageSegment = new SegmentedControl();
            _languageSegment.Dock = DockStyle.Top;
            _languageSegment.Height = S(34);
            _languageSegment.Items = new string[]
            {
                T("language.zh-CN"), T("language.en-US")
            };
            _languageSegment.SelectedIndex = string.Equals(
                _language, "en-US", StringComparison.Ordinal) ? 1 : 0;
            _languageSegment.SelectedIndexChanged += LanguageChanged;
            languageCard.Content.Controls.Add(_languageSegment);
            stack.Controls.Add(languageCard);

            SurfaceCard themeCard = CreateSettingCard(
                "settings.theme", "settings.theme.hint", 128);
            _themeSegment = new SegmentedControl();
            _themeSegment.Dock = DockStyle.Top;
            _themeSegment.Height = S(34);
            _themeSegment.Items = new string[]
            {
                T("theme.dark"), T("theme.light")
            };
            _themeSegment.SelectedIndex = UiTheme.ParseTheme(
                _mainForm.CurrentThemeName) == UiThemeMode.Light ? 1 : 0;
            _themeSegment.SelectedIndexChanged += ThemeChanged;
            Label themeHint = UiTheme.CreateLabel(
                _themeSegment.SelectedIndex == 1
                    ? T("theme.light.hint") : T("theme.dark.hint"),
                UiTheme.Caption, UiTheme.TextMuted);
            themeHint.AutoSize = false;
            themeHint.Dock = DockStyle.Top;
            themeHint.Height = S(22);
            themeHint.TextAlign = ContentAlignment.MiddleLeft;
            themeCard.Content.Controls.Add(themeHint);
            themeCard.Content.Controls.Add(_themeSegment);
            stack.Controls.Add(themeCard);

            SurfaceCard installCard = CreateSettingCard(
                "settings.default_install_mode",
                "settings.default_install_mode.hint", 118);
            _defaultInstallSegment = new SegmentedControl();
            _defaultInstallSegment.Dock = DockStyle.Top;
            _defaultInstallSegment.Height = S(34);
            _defaultInstallSegment.Items = new string[]
            {
                T("install.mode.game_mods"), T("install.mode.custom_output")
            };
            _defaultInstallSegment.SelectedIndex =
                _mainForm.DefaultInstallToGameModsPreference ? 0 : 1;
            _defaultInstallSegment.SelectedIndexChanged += InstallModeChanged;
            installCard.Content.Controls.Add(_defaultInstallSegment);
            stack.Controls.Add(installCard);

            SurfaceCard autoCard = CreateSettingCard(
                "settings.auto_scan_before_confirm", string.Empty, 116);
            TableLayoutPanel autoRow = new TableLayoutPanel();
            autoRow.Dock = DockStyle.Fill;
            autoRow.ColumnCount = 2;
            autoRow.RowCount = 1;
            autoRow.BackColor = UiTheme.Card;
            autoRow.Margin = new Padding(0);
            autoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(58)));
            autoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _autoScanSwitch = new ToggleSwitch();
            _autoScanSwitch.Checked = _mainForm.AutoScanBeforeConfirmPreference;
            _autoScanSwitch.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            _autoScanSwitch.Margin = SP(0, 3, 0, 0);
            _autoScanSwitch.CheckedChanged += AutoScanChanged;
            Label autoText = UiTheme.CreateLabel(
                T("settings.auto_scan_before_confirm.hint"),
                UiTheme.Body, UiTheme.Text);
            autoText.AutoSize = false;
            autoText.Dock = DockStyle.Fill;
            autoText.TextAlign = ContentAlignment.MiddleLeft;
            autoRow.Controls.Add(_autoScanSwitch, 0, 0);
            autoRow.Controls.Add(autoText, 1, 0);
            autoCard.Content.Controls.Add(autoRow);
            stack.Controls.Add(autoCard);
            return page;
        }

        /// <summary>构造路径与安全页。</summary>
        /// <returns>页面容器。</returns>
        private Panel BuildPathsPage()
        {
            Panel page = CreatePage();
            FlowLayoutPanel stack = AddStack(page);
            SurfaceCard gameCard = CreateSettingCard(
                "settings.game_dir", "settings.paths.hint", 164);
            _gameDirValue = UiTheme.CreateLabel(string.Empty, UiTheme.MonoSmall, UiTheme.Primary);
            _gameDirValue.AutoSize = false;
            _gameDirValue.Dock = DockStyle.Top;
            _gameDirValue.Height = S(28);
            _gameDirValue.TextAlign = ContentAlignment.MiddleLeft;
            _gameDirValue.AutoEllipsis = true;
            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Top;
            buttons.Height = S(38);
            buttons.FlowDirection = FlowDirection.LeftToRight;
            buttons.WrapContents = false;
            buttons.BackColor = UiTheme.Card;
            buttons.Margin = new Padding(0);
            ActionButton detect = SmallButton(T("button.detect"), 104);
            detect.Click += delegate
            {
                _mainForm.RequestAutoDetectFromSettings();
                SetStatus(T("status.detecting"), UiTheme.Copper);
                RefreshAboutGameVersion();
            };
            ActionButton browse = SmallButton(T("button.browse"), 104);
            browse.Click += delegate
            {
                _mainForm.RequestBrowseGameFromSettings();
                RefreshGameDirLabel();
                RefreshAboutGameVersion();
            };
            ActionButton openGame = SmallButton(T("settings.paths.open_game"), 128);
            openGame.Click += delegate { OpenGameDirectory(); };
            buttons.Controls.Add(detect);
            buttons.Controls.Add(browse);
            buttons.Controls.Add(openGame);
            gameCard.Content.Controls.Add(buttons);
            gameCard.Content.Controls.Add(_gameDirValue);
            stack.Controls.Add(gameCard);
            RefreshGameDirLabel();

            SurfaceCard modsCard = CreateSettingCard(
                "settings.open_mods", "settings.open_mods.hint", 120);
            FlowLayoutPanel modsRow = new FlowLayoutPanel();
            modsRow.Dock = DockStyle.Fill;
            modsRow.FlowDirection = FlowDirection.LeftToRight;
            modsRow.WrapContents = false;
            modsRow.BackColor = UiTheme.Card;
            modsRow.Margin = new Padding(0);
            ActionButton openMods = SmallButton(T("settings.open_mods"), 170);
            openMods.Click += delegate { OpenModsDirectory(); };
            modsRow.Controls.Add(openMods);
            modsCard.Content.Controls.Add(modsRow);
            stack.Controls.Add(modsCard);

            SurfaceCard optionsCard = CreateSettingCard(
                "settings.open_options_readonly",
                "settings.open_options_readonly.hint", 120);
            FlowLayoutPanel optionsRow = new FlowLayoutPanel();
            optionsRow.Dock = DockStyle.Fill;
            optionsRow.FlowDirection = FlowDirection.LeftToRight;
            optionsRow.WrapContents = false;
            optionsRow.BackColor = UiTheme.Card;
            optionsRow.Margin = new Padding(0);
            ActionButton openOptions = SmallButton(
                T("settings.open_options_readonly"), 210);
            openOptions.Click += delegate { OpenOptionsReadOnly(); };
            optionsRow.Controls.Add(openOptions);
            optionsCard.Content.Controls.Add(optionsRow);
            stack.Controls.Add(optionsCard);

            SurfaceCard safety = CreateSettingCard(
                "settings.safety.title", string.Empty, 136);
            safety.AccentColor = UiTheme.Copper;
            Label body = UiTheme.CreateLabel(
                T("settings.safety.body"), UiTheme.Body, UiTheme.TextMuted);
            body.AutoSize = false;
            body.Dock = DockStyle.Fill;
            body.TextAlign = ContentAlignment.TopLeft;
            safety.Content.Controls.Add(body);
            stack.Controls.Add(safety);
            return page;
        }

        /// <summary>构造关于页。</summary>
        /// <returns>页面容器。</returns>
        private Panel BuildAboutPage()
        {
            Panel page = CreatePage();
            FlowLayoutPanel stack = AddStack(page);
            _aboutPage = page;
            _aboutStack = stack;
            RoundedPanel hero = new RoundedPanel();
            hero.FillColor = UiTheme.Card;
            hero.BorderColor = UiTheme.Border;
            hero.Radius = S(12);
            hero.Height = S(126);
            hero.Margin = SP(0, 0, 0, 10);
            BrandLogoView logo = new BrandLogoView();
            logo.SetBounds(S(20), S(18), S(92), S(92));
            Label name = UiTheme.CreateLabel(
                Product.AppName + " v" + Product.AppVersion,
                UiTheme.PageTitle, UiTheme.Text);
            name.AutoSize = false;
            name.SetBounds(S(132), S(16), S(520), S(34));
            name.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            Label author = UiTheme.CreateLabel(
                T("about.author.line"), UiTheme.Body, UiTheme.TextMuted);
            author.AutoSize = false;
            author.SetBounds(S(133), S(50), S(520), S(22));
            author.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            _aboutGameVersion = UiTheme.CreateLabel(
                string.Empty, UiTheme.Caption, UiTheme.TextMuted);
            _aboutGameVersion.AutoSize = false;
            _aboutGameVersion.AutoEllipsis = true;
            _aboutGameVersion.SetBounds(S(133), S(74), S(520), S(20));
            _aboutGameVersion.Anchor =
                AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            Label runtime = UiTheme.CreateLabel(
                ".NET Framework 4.8", UiTheme.Caption, UiTheme.TextMuted);
            runtime.AutoSize = false;
            runtime.SetBounds(S(133), S(94), S(520), S(18));
            runtime.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            hero.Controls.Add(logo);
            hero.Controls.Add(name);
            hero.Controls.Add(author);
            hero.Controls.Add(_aboutGameVersion);
            hero.Controls.Add(runtime);
            stack.Controls.Add(hero);

            SurfaceCard introCard = CreateSettingCard(
                "about.title", string.Empty, 132);
            Label intro = UiTheme.CreateLabel(
                T("about.intro"), UiTheme.Body, UiTheme.TextMuted);
            intro.AutoSize = false;
            intro.Dock = DockStyle.Fill;
            intro.TextAlign = ContentAlignment.TopLeft;
            introCard.Content.Controls.Add(intro);
            _aboutIntroCard = introCard;
            _aboutIntroLabel = intro;
            introCard.SizeChanged += delegate { UpdateAboutIntroCardHeight(); };
            stack.Controls.Add(introCard);
            UpdateAboutIntroCardHeight();
            RefreshAboutGameVersion();

            Label safetyTitle = UiTheme.CreateLabel(
                T("about.safety.title"), UiTheme.SectionTitle, UiTheme.Text);
            safetyTitle.AutoSize = false;
            safetyTitle.Height = S(24);
            safetyTitle.Margin = SP(2, 2, 0, 4);
            stack.Controls.Add(safetyTitle);
            TableLayoutPanel safetyGrid = new TableLayoutPanel();
            safetyGrid.ColumnCount = 2;
            safetyGrid.RowCount = 2;
            safetyGrid.Height = S(176);
            safetyGrid.BackColor = UiTheme.Canvas;
            safetyGrid.Margin = SP(0, 0, 0, 10);
            safetyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            safetyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            safetyGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            safetyGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            for (int index = 1; index <= 4; index++)
            {
                RoundedPanel card = CreateSafetyCard(
                    T("about.safety." + index + ".title"),
                    T("about.safety." + index + ".body"));
                card.Dock = DockStyle.Fill;
                card.Margin = SP(index % 2 == 1 ? 0 : 5, 0,
                    index % 2 == 1 ? 5 : 0, 8);
                safetyGrid.Controls.Add(card, (index - 1) % 2, (index - 1) / 2);
            }
            stack.Controls.Add(safetyGrid);

            // 紧凑“版本更新”卡片位于操作按钮上方，提示文案中的“下方”即指操作区。
            SurfaceCard updateCard = BuildUpdateCard();
            stack.Controls.Add(updateCard);

            _aboutActions = BuildAboutActions();
            stack.Controls.Add(_aboutActions);

            _aboutStatus = UiTheme.CreateLabel(string.Empty, UiTheme.Caption, UiTheme.Success);
            _aboutStatus.AutoSize = false;
            _aboutStatus.AutoEllipsis = true;
            _aboutStatus.Height = S(24);
            _aboutStatus.Margin = SP(2, 0, 0, 0);
            stack.Controls.Add(_aboutStatus);

            RenderUpdateCard();
            RefreshAboutLayout();
            return page;
        }

        /// <summary>
        /// 创建“版本更新”卡片骨架；内部状态内容由 <see cref="RenderUpdateCard"/> 动态重建。
        /// </summary>
        /// <returns>已挂载内容宿主的紧凑卡片。</returns>
        private SurfaceCard BuildUpdateCard()
        {
            SurfaceCard card = new SurfaceCard();
            card.Title = T("update.card.title");
            card.Hint = T("update.card.hint");
            // 长提示必须在标题下方独占一行，避免被右侧动作区截断。
            card.HintBelowHeader = true;
            card.AccentColor = UiTheme.Primary;
            card.Margin = SP(0, 0, 0, 10);
            card.ApplyDpiScale(_dpiScale);
            // ApplyHeaderPadding 的内边距同时包含实测标题栏高度与 S(4) 内容安全缝隙，
            // 这里按 Padding.Top 精准补回，避免高 DPI 下正文被压缩。
            int extraHeader = Math.Max(
                0, card.Padding.Top - S(SurfaceCard.HeaderHeight));
            card.Height = S(124) + extraHeader;

            Panel flow = new Panel();
            flow.Dock = DockStyle.Top;
            flow.BackColor = UiTheme.Card;
            flow.Margin = new Padding(0);
            flow.Padding = new Padding(0);
            flow.Height = 0;
            card.Content.Controls.Add(flow);

            _updateCard = card;
            _updateFlow = flow;
            _updateCardLayoutWidth = -1;
            card.SizeChanged += UpdateCardSizeChanged;
            return card;
        }

        /// <summary>创建关于页四项操作按钮，并启用随宽度自动换行的高度自适应。</summary>
        /// <returns>操作按钮流式容器。</returns>
        private FlowLayoutPanel BuildAboutActions()
        {
            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.FlowDirection = FlowDirection.LeftToRight;
            actions.WrapContents = true;
            actions.AutoSize = false;
            actions.AutoScroll = false;
            actions.BackColor = UiTheme.Canvas;
            actions.Margin = SP(0, 2, 0, 4);
            actions.Padding = new Padding(0);
            actions.Height = S(44);

            _checkUpdateButton = CreateAboutActionButton(
                T("about.check_update"), ActionButtonStyle.Primary, 118);
            _checkUpdateButton.Click += CheckUpdateClicked;
            _githubRepoButton = CreateAboutActionButton(
                T("about.open_github"), ActionButtonStyle.Secondary, 118);
            _githubRepoButton.Click += delegate
            {
                OpenSafeGitHubUrl(Product.GitHubRepoUrl);
            };
            ActionButton copy = CreateAboutActionButton(
                T("about.copy_diagnostics"), ActionButtonStyle.Secondary, 190);
            copy.Click += CopyDiagnostics;
            ActionButton sponsor = CreateAboutActionButton(
                T("button.sponsor"), ActionButtonStyle.WarmAccent, 124);
            sponsor.Click += SponsorClicked;

            actions.Controls.Add(_checkUpdateButton);
            actions.Controls.Add(_githubRepoButton);
            actions.Controls.Add(copy);
            actions.Controls.Add(sponsor);
            actions.Resize += delegate { UpdateWrapRowHeight(actions); };
            UpdateWrapRowHeight(actions);
            return actions;
        }

        /// <summary>创建关于页操作按钮，宽度按当前语言实测文本并保留最小宽度。</summary>
        /// <param name="text">按钮文本。</param>
        /// <param name="style">按钮视觉样式。</param>
        /// <param name="minWidth">96 DPI 下的最小设计宽度。</param>
        /// <returns>已配置按钮。</returns>
        private ActionButton CreateAboutActionButton(
            string text, ActionButtonStyle style, int minWidth)
        {
            ActionButton button = new ActionButton();
            button.Text = text;
            button.Style = style;
            button.Font = UiTheme.BodyStrong;
            button.Height = S(36);
            button.Width = Math.Max(
                S(minWidth), MeasureButtonTextWidth(text, button.Font) + S(28));
            button.Margin = SP(0, 0, 8, 8);
            return button;
        }

        /// <summary>实测按钮单行文本宽度，避免中英文切换或高 DPI 下文字被截断。</summary>
        /// <param name="text">按钮文本。</param>
        /// <param name="font">按钮字体。</param>
        /// <returns>不含内边距的文本像素宽度。</returns>
        private int MeasureButtonTextWidth(string text, Font font)
        {
            return TextRenderer.MeasureText(
                text == null ? string.Empty : text, font,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix
                | TextFormatFlags.SingleLine).Width;
        }

        /// <summary>
        /// 按当前可用宽度计算可换行按钮行的行数与高度，保证 DPI 缩放后不挤出容器。
        /// </summary>
        /// <param name="row">可换行 FlowLayoutPanel。</param>
        private void UpdateWrapRowHeight(FlowLayoutPanel row)
        {
            if (row == null || row.IsDisposed)
            {
                return;
            }
            int available = row.ClientSize.Width;
            if (available <= 0)
            {
                available = row.Width;
            }
            if (available <= 0)
            {
                return;
            }
            int cursor = row.Padding.Left;
            int rows = 1;
            int itemHeight = 0;
            for (int index = 0; index < row.Controls.Count; index++)
            {
                Control child = row.Controls[index];
                if (child == null || !child.Visible)
                {
                    continue;
                }
                int itemWidth = child.Width + child.Margin.Horizontal;
                int height = child.Height + child.Margin.Vertical;
                if (height > itemHeight)
                {
                    itemHeight = height;
                }
                if (cursor > row.Padding.Left && cursor + itemWidth > available)
                {
                    rows++;
                    cursor = row.Padding.Left;
                }
                cursor += itemWidth;
            }
            if (itemHeight <= 0)
            {
                itemHeight = S(36);
            }
            int target = rows * itemHeight + row.Padding.Vertical;
            if (target < S(36))
            {
                target = S(36);
            }
            if (row.Height != target)
            {
                row.Height = target;
            }
        }

        /// <summary>重新计算关于页卡片高度、换行行高与滚动区可用宽度。</summary>
        private void RefreshAboutLayout()
        {
            if (_refreshingAboutLayout || _aboutPage == null || _aboutStack == null
                || _aboutPage.IsDisposed || _aboutStack.IsDisposed)
            {
                return;
            }
            _refreshingAboutLayout = true;
            try
            {
                UpdateAboutIntroCardHeight();
                UpdateWrapRowHeight(_aboutActions);
                ResizeStack(_aboutPage, _aboutStack);
                _aboutStack.PerformLayout();
                _aboutPage.PerformLayout();
            }
            finally
            {
                _refreshingAboutLayout = false;
            }
        }

        /// <summary>卡片宽度变化时按新宽度重排更新内容；仅在内容宽度真正变化时执行。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void UpdateCardSizeChanged(object sender, EventArgs e)
        {
            if (_renderingUpdateCard || _updateCard == null || _updateCard.IsDisposed)
            {
                return;
            }
            if (UpdateContentWidth() == _updateCardLayoutWidth)
            {
                return;
            }
            RenderUpdateCard();
        }

        /// <summary>计算更新卡片内部可用内容宽度，并保证极端窄宽下仍可排版。</summary>
        /// <returns>当前 DPI 下的内容像素宽度。</returns>
        private int UpdateContentWidth()
        {
            int width = _updateCard.Width;
            if (width <= 0)
            {
                width = _updateCard.ClientSize.Width;
            }
            width -= _updateCard.Padding.Horizontal;
            int minimum = S(240);
            return width < minimum ? minimum : width;
        }

        /// <summary>按当前语言、主题、检测状态与缓存结果重建更新卡片内容并重算高度。</summary>
        private void RenderUpdateCard()
        {
            if (_updateCard == null || _updateCard.IsDisposed
                || _updateFlow == null || _updateFlow.IsDisposed)
            {
                return;
            }
            if (_renderingUpdateCard)
            {
                return;
            }
            _renderingUpdateCard = true;
            _updateCard.SuspendLayout();
            _updateFlow.SuspendLayout();
            try
            {
                ClearUpdateFlow();
                int width = UpdateContentWidth();
                _updateCardLayoutWidth = width;
                _updateFlow.Width = width;
                int y = 0;
                bool checking =
                    Interlocked.CompareExchange(ref _updateCheckBusy, 0, 0) != 0;
                if (checking)
                {
                    AddUpdateStatus(
                        T("update.status.checking"), BadgeStyle.Info, width, ref y);
                }
                else if (_lastUpdateResult == null)
                {
                    AddUpdateStatus(
                        T("update.status.idle"), BadgeStyle.Neutral, width, ref y);
                }
                else
                {
                    RenderUpdateResult(_lastUpdateResult, width, ref y);
                }
                _updateFlow.Height = Math.Max(0, y);
                int target = _updateCard.Padding.Top + y + _updateCard.Padding.Bottom;
                if (_updateCard.Height != target)
                {
                    _updateCard.Height = target;
                }
            }
            finally
            {
                _updateFlow.ResumeLayout(false);
                _updateCard.ResumeLayout(true);
                _renderingUpdateCard = false;
            }
            UpdateCheckButtonState();
            RefreshAboutLayout();
        }

        /// <summary>清空更新卡片内容并释放旧控件，避免语言/主题热切换后残留。</summary>
        private void ClearUpdateFlow()
        {
            _updateStatusBadge = null;
            _updateSetupButton = null;
            _updatePortableButton = null;
            while (_updateFlow.Controls.Count > 0)
            {
                Control child = _updateFlow.Controls[0];
                _updateFlow.Controls.RemoveAt(0);
                child.Dispose();
            }
        }

        /// <summary>渲染单次检测结果；五种状态的高度与内容在此集中决定。</summary>
        /// <param name="result">检测结果。</param>
        /// <param name="width">内容宽度。</param>
        /// <param name="y">当前纵向游标。</param>
        private void RenderUpdateResult(UpdateCheckResult result, int width, ref int y)
        {
            string current = string.IsNullOrEmpty(result.CurrentVersion)
                ? Product.AppVersion : result.CurrentVersion;
            string latest = string.IsNullOrEmpty(result.LatestVersion)
                ? (string.IsNullOrEmpty(result.TagName) ? "?" : result.TagName)
                : result.LatestVersion;
            switch (result.Status)
            {
                case UpdateCheckStatus.UpToDate:
                    AddUpdateStatus(
                        string.Format(T("update.status.up_to_date"), current),
                        BadgeStyle.Success, width, ref y);
                    return;
                case UpdateCheckStatus.UpdateAvailable:
                    AddUpdateStatus(
                        string.Format(T("update.status.available"), latest, current),
                        BadgeStyle.Warning, width, ref y);
                    RenderAvailableUpdate(result, width, ref y);
                    return;
                default:
                    AddUpdateStatus(
                        T("update.status.error"), BadgeStyle.Danger, width, ref y);
                    RenderFailedUpdate(result, width, ref y);
                    return;
            }
        }

        /// <summary>渲染“发现新版本”：发布时间、更新说明、SHA-256 与下载快捷按钮。</summary>
        /// <param name="result">检测结果。</param>
        /// <param name="width">内容宽度。</param>
        /// <param name="y">当前纵向游标。</param>
        private void RenderAvailableUpdate(
            UpdateCheckResult result, int width, ref int y)
        {
            if (!string.IsNullOrEmpty(result.PublishedAt))
            {
                AddUpdateWrappedLabel(
                    string.Format(T("update.published_at"), result.PublishedAt),
                    UiTheme.Caption, UiTheme.TextMuted, width, ref y, S(6));
            }
            AddUpdateWrappedLabel(
                T("update.notes"), UiTheme.BodyStrong, UiTheme.Text,
                width, ref y, S(4));
            AddUpdateNotesBox(result.Notes, width, ref y);
            if (!string.IsNullOrEmpty(result.Sha256Text))
            {
                AddUpdateShaLabel(
                    string.Format(T("update.sha256"), result.Sha256Text),
                    width, ref y);
            }

            FlowLayoutPanel links = CreateUpdateButtonRow(width);
            string releaseUrl = string.IsNullOrEmpty(result.ReleaseUrl)
                ? Product.GitHubReleasesPageUrl : result.ReleaseUrl;
            ActionButton release = CreateUpdateLinkButton(
                T("update.open_release"), 118);
            release.Click += delegate { OpenSafeGitHubUrl(releaseUrl); };
            links.Controls.Add(release);
            if (result.SetupAsset != null)
            {
                _updateSetupButton = CreateUpdateLinkButton(
                    T("update.download_setup"), 118);
                string setupUrl = result.SetupAsset.DownloadUrl;
                _updateSetupButton.Click += delegate
                {
                    OpenSafeGitHubUrl(setupUrl);
                };
                links.Controls.Add(_updateSetupButton);
            }
            if (result.PortableAsset != null)
            {
                _updatePortableButton = CreateUpdateLinkButton(
                    T("update.download_portable"), 118);
                string portableUrl = result.PortableAsset.DownloadUrl;
                _updatePortableButton.Click += delegate
                {
                    OpenSafeGitHubUrl(portableUrl);
                };
                links.Controls.Add(_updatePortableButton);
            }
            AttachUpdateButtonRow(links, ref y);
        }

        /// <summary>渲染“检测失败”：错误详情与发布页兜底按钮。</summary>
        /// <param name="result">检测结果。</param>
        /// <param name="width">内容宽度。</param>
        /// <param name="y">当前纵向游标。</param>
        private void RenderFailedUpdate(
            UpdateCheckResult result, int width, ref int y)
        {
            string detail = string.IsNullOrEmpty(result.ErrorMessage)
                ? T("update.status.error") : result.ErrorMessage;
            AddUpdateWrappedLabel(
                detail, UiTheme.Body, UiTheme.TextMuted, width, ref y, S(8));
            string releaseUrl = string.IsNullOrEmpty(result.ReleaseUrl)
                ? Product.GitHubReleasesPageUrl : result.ReleaseUrl;
            FlowLayoutPanel links = CreateUpdateButtonRow(width);
            ActionButton release = CreateUpdateLinkButton(
                T("update.open_release"), 118);
            release.Click += delegate { OpenSafeGitHubUrl(releaseUrl); };
            links.Controls.Add(release);
            AttachUpdateButtonRow(links, ref y);
        }

        /// <summary>添加状态徽章行；宽度按文本实测并受卡片可用宽度约束。</summary>
        /// <param name="text">状态文本。</param>
        /// <param name="style">徽章语义样式。</param>
        /// <param name="width">内容宽度。</param>
        /// <param name="y">当前纵向游标。</param>
        private void AddUpdateStatus(
            string text, BadgeStyle style, int width, ref int y)
        {
            StatusBadge badge = new StatusBadge();
            badge.Font = UiTheme.CaptionStrong;
            badge.Style = style;
            badge.ShowDot = true;
            badge.Text = text == null ? string.Empty : text;
            badge.Height = S(28);
            int preferred = badge.PreferredWidth();
            int badgeWidth = preferred > width ? width : preferred;
            int minimum = Math.Min(width, S(120));
            if (badgeWidth < minimum)
            {
                badgeWidth = minimum;
            }
            badge.SetBounds(0, y, badgeWidth, badge.Height);
            _updateFlow.Controls.Add(badge);
            _updateStatusBadge = badge;
            y += badge.Height + S(8);
        }

        /// <summary>添加自动换行标签，并按实测文本高度精确扩展卡片。</summary>
        /// <param name="text">标签文本。</param>
        /// <param name="font">字体。</param>
        /// <param name="color">文本颜色。</param>
        /// <param name="width">内容宽度。</param>
        /// <param name="y">当前纵向游标。</param>
        /// <param name="gapAfter">行后备留间距。</param>
        /// <returns>已添加标签。</returns>
        private Label AddUpdateWrappedLabel(
            string text, Font font, Color color, int width, ref int y, int gapAfter)
        {
            Label label = UiTheme.CreateLabel(text, font, color);
            label.AutoSize = false;
            label.Width = width;
            label.Height = MeasureWrappedTextHeight(text, font, width);
            label.TextAlign = ContentAlignment.TopLeft;
            label.SetBounds(0, y, width, label.Height);
            _updateFlow.Controls.Add(label);
            y += label.Height + gapAfter;
            return label;
        }

        /// <summary>实测指定宽度下换行文本所需高度，防止中英文长句被裁切。</summary>
        /// <param name="text">文本。</param>
        /// <param name="font">字体。</param>
        /// <param name="width">可用宽度。</param>
        /// <returns>所需像素高度。</returns>
        private int MeasureWrappedTextHeight(string text, Font font, int width)
        {
            if (string.IsNullOrEmpty(text))
            {
                return Math.Max(1, font.Height);
            }
            Size measured = TextRenderer.MeasureText(
                text, font, new Size(Math.Max(1, width), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding
                | TextFormatFlags.NoPrefix);
            int height = measured.Height + S(4);
            return height < font.Height ? font.Height : height;
        }

        /// <summary>添加只读、多行、可纵向滚动的更新说明框。</summary>
        /// <param name="notes">更新说明原文。</param>
        /// <param name="width">内容宽度。</param>
        /// <param name="y">当前纵向游标。</param>
        private void AddUpdateNotesBox(string notes, int width, ref int y)
        {
            TextBox box = new TextBox();
            box.Text = string.IsNullOrEmpty(notes) ? T("update.notes.empty") : notes;
            box.Font = UiTheme.Body;
            box.ForeColor = UiTheme.Text;
            box.BackColor = UiTheme.InputBack;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Multiline = true;
            box.ReadOnly = true;
            box.WordWrap = true;
            box.ScrollBars = ScrollBars.Vertical;
            box.ShortcutsEnabled = true;
            box.HideSelection = false;
            box.Margin = new Padding(0);
            box.TabStop = true;
            box.SetBounds(0, y, width, S(150));
            _updateFlow.Controls.Add(box);
            y += box.Height + S(8);
        }

        /// <summary>添加等宽、只读、可横向省略的官方 SHA-256 展示行。</summary>
        /// <param name="text">已带本地化前缀的 SHA-256 文本。</param>
        /// <param name="width">内容宽度。</param>
        /// <param name="y">当前纵向游标。</param>
        private void AddUpdateShaLabel(string text, int width, ref int y)
        {
            Label label = UiTheme.CreateLabel(
                text, UiTheme.MonoCaption, UiTheme.TextMuted);
            label.AutoSize = false;
            label.AutoEllipsis = true;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Height = UiTheme.MonoCaption.Height + S(2);
            label.SetBounds(0, y, width, label.Height);
            _updateFlow.Controls.Add(label);
            y += label.Height + S(6);
        }

        /// <summary>创建可换行的更新快捷按钮行容器。</summary>
        /// <param name="width">内容宽度。</param>
        /// <returns>尚未挂载按钮的流式容器。</returns>
        private FlowLayoutPanel CreateUpdateButtonRow(int width)
        {
            FlowLayoutPanel row = new FlowLayoutPanel();
            row.FlowDirection = FlowDirection.LeftToRight;
            row.WrapContents = true;
            row.AutoSize = false;
            row.AutoScroll = false;
            row.BackColor = UiTheme.Card;
            row.Margin = new Padding(0);
            row.Padding = new Padding(0);
            row.SetBounds(0, 0, width, S(36));
            return row;
        }

        /// <summary>创建更新卡片内的快捷跳转按钮。</summary>
        /// <param name="text">按钮文本。</param>
        /// <param name="minWidth">96 DPI 下的最小设计宽度。</param>
        /// <returns>已配置按钮。</returns>
        private ActionButton CreateUpdateLinkButton(string text, int minWidth)
        {
            ActionButton button = new ActionButton();
            button.Text = text;
            button.Style = ActionButtonStyle.Secondary;
            button.Font = UiTheme.CaptionStrong;
            button.Height = S(32);
            button.Width = Math.Max(
                S(minWidth), MeasureButtonTextWidth(text, button.Font) + S(26));
            button.Margin = SP(0, 0, 8, 8);
            return button;
        }

        /// <summary>把快捷按钮行挂到内容游标处，并按实际行数扩展高度。</summary>
        /// <param name="links">按钮行。</param>
        /// <param name="y">当前纵向游标。</param>
        private void AttachUpdateButtonRow(FlowLayoutPanel links, ref int y)
        {
            UpdateWrapRowHeight(links);
            links.Top = y;
            _updateFlow.Controls.Add(links);
            y += links.Height + S(4);
        }

        /// <summary>同步“检测更新”按钮的忙碌文案与可用状态。</summary>
        private void UpdateCheckButtonState()
        {
            if (_checkUpdateButton == null || _checkUpdateButton.IsDisposed)
            {
                return;
            }
            bool checking =
                Interlocked.CompareExchange(ref _updateCheckBusy, 0, 0) != 0;
            _checkUpdateButton.Text = checking
                ? T("about.checking_update") : T("about.check_update");
            _checkUpdateButton.Enabled = !checking;
        }

        /// <summary>纯手动触发一次后台更新检测，绝不在启动或重建时自动联网。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void CheckUpdateClicked(object sender, EventArgs e)
        {
            if (Interlocked.CompareExchange(ref _updateCheckBusy, 1, 0) != 0)
            {
                return;
            }
            int requestId = 0;
            string language = _language;
            try
            {
                requestId = Interlocked.Increment(ref _updateRequestSerial);
                RenderUpdateCard();
                ThreadPool.QueueUserWorkItem(delegate(object state)
                {
                    RunUpdateCheck(requestId, language);
                });
            }
            catch (Exception)
            {
                // 线程池排队失败时恢复按钮，绝不让界面卡在“检测中”。
                Interlocked.Exchange(ref _updateCheckBusy, 0);
                RenderUpdateCard();
            }
        }

        /// <summary>后台线程执行检测，并在安全的 UI 线程边界应用结果。</summary>
        /// <param name="requestId">请求序号。</param>
        /// <param name="language">发起检测时的界面语言。</param>
        private void RunUpdateCheck(int requestId, string language)
        {
            UpdateCheckResult result = null;
            try
            {
                result = UpdateService.CheckLatest(Product.AppVersion, language);
            }
            catch (Exception ex)
            {
                result = new UpdateCheckResult();
                result.CurrentVersion = Product.AppVersion;
                result.Status = UpdateCheckStatus.Error;
                result.ErrorMessage = ex.Message;
            }
            finally
            {
                Interlocked.Exchange(ref _updateCheckBusy, 0);
            }
            if (IsDisposed || Disposing || !IsHandleCreated)
            {
                return;
            }
            try
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    ApplyUpdateResultOnUiThread(requestId, result);
                }));
            }
            catch (ObjectDisposedException)
            {
                // 窗体在检测期间释放时静默丢弃结果。
            }
            catch (InvalidOperationException)
            {
                // 窗体在检测期间关闭时静默丢弃结果。
            }
        }

        /// <summary>UI 线程应用检测结果；窗体已释放或结果过期时静默丢弃。</summary>
        /// <param name="requestId">请求序号。</param>
        /// <param name="result">检测结果。</param>
        private void ApplyUpdateResultOnUiThread(
            int requestId, UpdateCheckResult result)
        {
            if (IsDisposed || Disposing)
            {
                return;
            }
            if (requestId != _updateRequestSerial)
            {
                return;
            }
            _lastUpdateResult = result;
            RenderUpdateCard();
        }

        /// <summary>
        /// 统一拦截全部外链：仅允许可信 GitHub HTTPS 地址，校验失败只提示绝不拉起进程。
        /// </summary>
        /// <param name="url">待打开地址。</param>
        private void OpenSafeGitHubUrl(string url)
        {
            if (!UpdateService.IsSafeGitHubHttpsUrl(url))
            {
                SetAboutStatus(T("update.open_url_blocked"), UiTheme.Danger);
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                SetAboutStatus(
                    string.Format(T("update.open_url_failed"), ex.Message),
                    UiTheme.Copper);
            }
        }

        /// <summary>更新关于页底部状态文本与颜色；控件缺失时安全忽略。</summary>
        /// <param name="text">状态文本。</param>
        /// <param name="color">状态颜色。</param>
        private void SetAboutStatus(string text, Color color)
        {
            if (_aboutStatus == null || _aboutStatus.IsDisposed)
            {
                return;
            }
            _aboutStatus.Text = text == null ? string.Empty : text;
            _aboutStatus.ForeColor = color;
        }

        /// <summary>创建带标题与说明的标准设置卡片。</summary>
        /// <param name="titleKey">标题键。</param>
        /// <param name="hintKey">说明键；空字符串表示无说明。</param>
        /// <param name="height">设计高度。</param>
        /// <returns>已配置卡片。</returns>
        private SurfaceCard CreateSettingCard(string titleKey, string hintKey, int height)
        {
            SurfaceCard card = new SurfaceCard();
            card.Title = T(titleKey);
            card.Hint = string.IsNullOrEmpty(hintKey) ? string.Empty : T(hintKey);
            card.Width = Math.Max(S(320), _pageHost == null ? S(820) : _pageHost.Width);
            card.ApplyDpiScale(_dpiScale);
            // ApplyHeaderPadding 的内边距同时包含实测标题栏高度与 S(4) 内容安全缝隙，
            // 这里按 Padding.Top 精准补回，避免高 DPI 下正文被压缩。
            int extraHeader = Math.Max(
                0, card.Padding.Top - S(SurfaceCard.HeaderHeight));
            card.Height = S(height) + extraHeader;
            card.Margin = SP(0, 0, 0, 10);
            return card;
        }

        /// <summary>创建紧凑动作按钮。</summary>
        /// <param name="text">按钮文本。</param>
        /// <param name="width">设计宽度。</param>
        /// <returns>已配置按钮。</returns>
        private ActionButton SmallButton(string text, int width)
        {
            ActionButton button = new ActionButton();
            button.Text = text;
            button.Style = ActionButtonStyle.Secondary;
            button.Font = UiTheme.CaptionStrong;
            button.Width = S(width);
            button.Height = S(32);
            button.Margin = SP(0, 2, 8, 2);
            return button;
        }

        /// <summary>创建一条安全原则卡片。</summary>
        /// <param name="title">标题。</param>
        /// <param name="body">正文。</param>
        /// <returns>圆角卡片。</returns>
        private RoundedPanel CreateSafetyCard(string title, string body)
        {
            RoundedPanel card = new RoundedPanel();
            card.FillColor = UiTheme.CardElevated;
            card.BorderColor = UiTheme.Border;
            card.Radius = S(9);
            card.Padding = SP(12, 8, 12, 8);
            Label titleLabel = UiTheme.CreateLabel(
                title, UiTheme.BodyStrong, UiTheme.Success);
            titleLabel.AutoSize = false;
            titleLabel.Dock = DockStyle.Top;
            titleLabel.Height = S(24);
            titleLabel.TextAlign = ContentAlignment.MiddleLeft;
            Label bodyLabel = UiTheme.CreateLabel(
                body, UiTheme.Caption, UiTheme.TextMuted);
            bodyLabel.AutoSize = false;
            bodyLabel.Dock = DockStyle.Fill;
            bodyLabel.TextAlign = ContentAlignment.TopLeft;
            card.Controls.Add(bodyLabel);
            card.Controls.Add(titleLabel);
            return card;
        }

        /// <summary>顶部页签切换。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void TabsChanged(object sender, EventArgs e)
        {
            if (_suppress || _tabs == null || _tabs.SelectedIndex < 0)
            {
                return;
            }
            SwitchTab(_tabs.SelectedIndex);
        }

        /// <summary>语言切换：立即回调主窗体并重建设置界面。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void LanguageChanged(object sender, EventArgs e)
        {
            if (_suppress || _languageSegment == null
                || _languageSegment.SelectedIndex < 0)
            {
                return;
            }
            string requested = _languageSegment.SelectedIndex == 1
                ? "en-US" : "zh-CN";
            if (string.Equals(requested, _language, StringComparison.Ordinal))
            {
                return;
            }
            if (IsHandleCreated)
            {
                BeginInvoke(new MethodInvoker(delegate { ApplyLanguage(requested); }));
            }
            else
            {
                ApplyLanguage(requested);
            }
        }

        /// <summary>执行语言回调并重建设置界面。</summary>
        /// <param name="requested">目标语言。</param>
        private void ApplyLanguage(string requested)
        {
            if (IsDisposed || Disposing)
            {
                return;
            }
            _mainForm.SwitchLanguage(requested);
            _language = _mainForm.UiLanguage;
            RebuildUi();
        }

        /// <summary>主题切换：立即回调主窗体并重建设置界面。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void ThemeChanged(object sender, EventArgs e)
        {
            if (_suppress || _themeSegment == null
                || _themeSegment.SelectedIndex < 0)
            {
                return;
            }
            UiThemeMode mode = _themeSegment.SelectedIndex == 1
                ? UiThemeMode.Light : UiThemeMode.Dark;
            if (IsHandleCreated)
            {
                BeginInvoke(new MethodInvoker(delegate { ApplyTheme(mode); }));
            }
            else
            {
                ApplyTheme(mode);
            }
        }

        /// <summary>执行主题回调并重建设置界面。</summary>
        /// <param name="mode">目标主题。</param>
        private void ApplyTheme(UiThemeMode mode)
        {
            if (IsDisposed || Disposing)
            {
                return;
            }
            _mainForm.SwitchThemeFromSettings(mode);
            RebuildUi();
        }

        /// <summary>默认安装模式偏好变化。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void InstallModeChanged(object sender, EventArgs e)
        {
            if (_suppress || _defaultInstallSegment == null
                || _defaultInstallSegment.SelectedIndex < 0)
            {
                return;
            }
            _mainForm.DefaultInstallToGameModsPreference =
                _defaultInstallSegment.SelectedIndex == 0;
            SetStatus(T("settings.saved"), UiTheme.Success);
        }

        /// <summary>确认前自动冲突提醒开关变化。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void AutoScanChanged(object sender, EventArgs e)
        {
            if (_suppress || _autoScanSwitch == null)
            {
                return;
            }
            _mainForm.AutoScanBeforeConfirmPreference = _autoScanSwitch.Checked;
            SetStatus(T("settings.saved"), UiTheme.Success);
        }

        /// <summary>更新底部状态文本与颜色。</summary>
        /// <param name="text">状态文本。</param>
        /// <param name="color">状态颜色。</param>
        private void SetStatus(string text, Color color)
        {
            if (_statusLabel == null)
            {
                return;
            }
            _statusLabel.Text = text == null ? string.Empty : text;
            _statusLabel.ForeColor = color;
        }

        /// <summary>重建整个设置界面并保持当前页签。</summary>
        private void RebuildUi()
        {
            int active = _activeTab;
            _suppress = true;
            SuspendLayout();
            try
            {
                // 先断开关于页与更新卡片引用，避免释放旧控件时触发重排；
                // _lastUpdateResult、忙碌标记与请求序号必须跨重建保留。
                _aboutPage = null;
                _aboutStack = null;
                _aboutActions = null;
                _updateCard = null;
                _updateFlow = null;
                _updateStatusBadge = null;
                _checkUpdateButton = null;
                _githubRepoButton = null;
                _updateSetupButton = null;
                _updatePortableButton = null;
                _updateCardLayoutWidth = -1;
                _renderingUpdateCard = false;
                _refreshingAboutLayout = false;
                List<Control> old = new List<Control>();
                for (int index = 0; index < Controls.Count; index++)
                {
                    old.Add(Controls[index]);
                }
                Controls.Clear();
                for (int index = 0; index < old.Count; index++)
                {
                    old[index].Dispose();
                }
                _pages = new Panel[SettingsTabCount];
                _languageSegment = null;
                _themeSegment = null;
                _defaultInstallSegment = null;
                _autoScanSwitch = null;
                _statusLabel = null;
                _gameDirValue = null;
                _aboutStatus = null;
                _aboutGameVersion = null;
                _aboutIntroCard = null;
                _aboutIntroLabel = null;
                _updatingIntroHeight = false;
                _activeTab = active < 0 || active >= SettingsTabCount ? 0 : active;
                BuildShell();
                SwitchTab(_activeTab);
            }
            finally
            {
                _suppress = false;
                ResumeLayout(true);
            }
        }

        /// <summary>窗口显示后启动目录刷新计时器。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void SettingsShown(object sender, EventArgs e)
        {
            RefreshGameDirLabel();
            RefreshAboutGameVersion();
            _refreshTimer.Start();
        }

        /// <summary>窗口关闭时停止并释放计时器。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">关闭事件参数。</param>
        private void SettingsClosed(object sender, FormClosedEventArgs e)
        {
            DisposeRefreshTimer();
        }

        /// <summary>释放刷新计时器，防止隐藏窗体未触发 FormClosed 时泄漏。</summary>
        /// <param name="disposing">是否释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeRefreshTimer();
            }
            base.Dispose(disposing);
        }

        /// <summary>幂等停止并释放目录刷新计时器。</summary>
        private void DisposeRefreshTimer()
        {
            if (_timerDisposed)
            {
                return;
            }
            _timerDisposed = true;
            _refreshTimer.Stop();
            _refreshTimer.Dispose();
        }

        /// <summary>计时器刷新异步检测后的游戏目录展示。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void RefreshTimerTick(object sender, EventArgs e)
        {
            RefreshGameDirLabel();
            RefreshAboutGameVersion();
        }

        /// <summary>
        /// 刷新关于页游戏版本标签，使其文本与配色实时跟随主界面顶栏版本胶囊。
        /// </summary>
        private void RefreshAboutGameVersion()
        {
            if (_aboutGameVersion == null)
            {
                return;
            }
            _aboutGameVersion.Text = _mainForm.CurrentGameVersionSummaryText;
            switch (_mainForm.CurrentGameVersionBadgeStyle)
            {
                case BadgeStyle.Success:
                    _aboutGameVersion.ForeColor = UiTheme.Success;
                    break;
                case BadgeStyle.Warning:
                    _aboutGameVersion.ForeColor = UiTheme.Copper;
                    break;
                case BadgeStyle.Danger:
                    _aboutGameVersion.ForeColor = UiTheme.Danger;
                    break;
                default:
                    _aboutGameVersion.ForeColor = UiTheme.TextMuted;
                    break;
            }
        }

        /// <summary>
        /// 按当前卡片宽度与字体实测介绍文案高度，保证中英文在 100%-150% DPI 下零裁切。
        /// </summary>
        private void UpdateAboutIntroCardHeight()
        {
            if (_aboutIntroCard == null || _aboutIntroLabel == null
                || _updatingIntroHeight)
            {
                return;
            }
            int width = _aboutIntroCard.ClientSize.Width - S(36);
            if (width < S(240))
            {
                width = S(240);
            }
            int measured = TextRenderer.MeasureText(
                _aboutIntroLabel.Text, _aboutIntroLabel.Font,
                new Size(width, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height;
            int target = Math.Max(S(132), S(72) + measured);
            if (_aboutIntroCard.Height == target)
            {
                return;
            }
            _updatingIntroHeight = true;
            try
            {
                _aboutIntroCard.Height = target;
            }
            finally
            {
                _updatingIntroHeight = false;
            }
        }

        /// <summary>刷新游戏目录标签。</summary>
        private void RefreshGameDirLabel()
        {
            if (_gameDirValue == null)
            {
                return;
            }
            string directory = _mainForm.CurrentGameDir;
            _gameDirValue.Text = string.IsNullOrEmpty(directory)
                ? T("settings.paths.need_game") : directory;
            _gameDirValue.ForeColor = string.IsNullOrEmpty(directory)
                ? UiTheme.Copper : UiTheme.Primary;
        }

        /// <summary>打开游戏根目录。</summary>
        private void OpenGameDirectory()
        {
            string directory = _mainForm.CurrentGameDir;
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            {
                MessageBox.Show(
                    this, T("settings.paths.need_game"),
                    T("common.info"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            OpenExplorer("\"" + directory + "\"");
        }

        /// <summary>打开 &lt;游戏目录&gt;\mods；缺失时只提示，绝不创建目录。</summary>
        private void OpenModsDirectory()
        {
            string directory = _mainForm.CurrentGameDir;
            if (string.IsNullOrEmpty(directory))
            {
                MessageBox.Show(
                    this, T("settings.paths.need_game"),
                    T("common.info"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string mods;
            try
            {
                mods = Path.Combine(directory, "mods");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this, ex.Message, T("common.error"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!Directory.Exists(mods))
            {
                MessageBox.Show(
                    this, T("settings.open_mods.hint") + "\r\n" + mods,
                    T("common.info"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            OpenExplorer("\"" + mods + "\"");
        }

        /// <summary>
        /// 只读定位本机 options.set：仅在资源管理器中选中文件，绝不写入或修改。
        /// </summary>
        private void OpenOptionsReadOnly()
        {
            string profiles;
            try
            {
                profiles = OptionsDiagnostic.DefaultProfilesDirectory();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this, ex.Message, T("common.error"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!Directory.Exists(profiles))
            {
                MessageBox.Show(
                    this, T("diag.not_found.hint"),
                    T("diag.not_found"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string newest = FindNewestOptionsFile(profiles);
            if (!string.IsNullOrEmpty(newest))
            {
                OpenExplorer("/select,\"" + newest + "\"");
            }
            else
            {
                OpenExplorer("\"" + profiles + "\"");
            }
        }

        /// <summary>在 profiles 目录下按写入时间查找最新的 options.set。</summary>
        /// <param name="profiles">profiles 目录。</param>
        /// <returns>最新文件路径；未找到时为空字符串。</returns>
        private static string FindNewestOptionsFile(string profiles)
        {
            try
            {
                string[] directories = Directory.GetDirectories(profiles);
                string best = string.Empty;
                DateTime stamp = DateTime.MinValue;
                for (int index = 0; index < directories.Length; index++)
                {
                    string candidate = Path.Combine(directories[index], "options.set");
                    if (!File.Exists(candidate))
                    {
                        continue;
                    }
                    DateTime current = File.GetLastWriteTimeUtc(candidate);
                    if (best.Length == 0 || current > stamp)
                    {
                        best = candidate;
                        stamp = current;
                    }
                }
                return best;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>调用资源管理器打开目录或选中文件。</summary>
        /// <param name="arguments">资源管理器参数。</param>
        private void OpenExplorer(string arguments)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = "explorer.exe";
                info.Arguments = arguments;
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this, ex.Message, T("common.error"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>复制包含产品、系统与本机只读体检摘要的诊断信息。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void CopyDiagnostics(object sender, EventArgs e)
        {
            try
            {
                Clipboard.SetText(BuildDiagnosticsText());
                SetAboutStatus(T("about.copy_diagnostics.done"), UiTheme.Success);
            }
            catch (Exception)
            {
                SetAboutStatus(T("about.copy_diagnostics.failed"), UiTheme.Danger);
            }
        }

        /// <summary>打开赞赏支持对话框。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void SponsorClicked(object sender, EventArgs e)
        {
            using (SponsorDialog dialog = new SponsorDialog(_language))
            {
                dialog.ShowDialog(this);
            }
        }

        /// <summary>构造可复制的环境诊断信息文本。</summary>
        /// <returns>多行纯文本。</returns>
        internal string BuildDiagnosticsText()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append(Product.AppName);
            builder.Append(' ');
            builder.Append(Product.AppVersion);
            builder.Append(" — ");
            builder.Append(Product.AppAuthor);
            builder.AppendLine();
            builder.Append("OS: ");
            builder.AppendLine(Environment.OSVersion.VersionString);
            builder.Append(".NET: ");
            builder.AppendLine(Environment.Version.ToString());
            builder.Append("Arch: ");
            builder.AppendLine(IntPtr.Size == 8 ? "x64" : "x86");
            builder.Append("Language: ");
            builder.AppendLine(_language);
            builder.Append("Theme: ");
            builder.AppendLine(UiTheme.CurrentThemeName);
            builder.Append("GameDir: ");
            builder.AppendLine(_mainForm.CurrentGameDir);
            builder.Append("InstallMode: ");
            builder.AppendLine(_mainForm.DefaultInstallToGameModsPreference
                ? "game mods" : "custom output");
            builder.Append("OptionsProfile: ");
            try
            {
                OptionsDiagnosticReport report = OptionsDiagnostic.ScanDefault();
                if (report.Found)
                {
                    builder.Append(report.ProfileName);
                    builder.Append(" · ");
                    builder.Append(report.Adapter);
                    builder.Append(" · ");
                    builder.Append(report.ResolutionText);
                    builder.Append(" · high=");
                    builder.Append(report.HighCount);
                    builder.Append(" medium=");
                    builder.Append(report.MediumCount);
                    builder.Append(" good=");
                    builder.Append(report.GoodCount);
                }
                else
                {
                    builder.Append(string.IsNullOrEmpty(report.ErrorMessage)
                        ? "options.set not found" : report.ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                builder.Append(ex.Message);
            }
            builder.AppendLine();
            return builder.ToString();
        }
    }

    /// <summary>关于页使用的大号矢量 Logo 视图，与 assets\app.ico 同源。</summary>
    public sealed class BrandLogoView : Control
    {
        /// <summary>创建透明背景的大号 Logo 视图。</summary>
        public BrandLogoView()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            TabStop = false;
        }

        /// <summary>绘制 Logo 方案 B。</summary>
        /// <param name="e">绘制参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(UiTheme.ResolveBackColor(this));
            BrandMark.DrawBrandLogo(
                e.Graphics,
                new RectangleF(0, 0, Math.Max(1, Width), Math.Max(1, Height)));
        }
    }
}
