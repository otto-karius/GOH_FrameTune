using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GohFrameTune.Core;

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
            _dpiScale = UiTheme.GetDpiScale(this);
            Text = T("settings.title");
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = false;
            ShowIcon = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(S(880), S(730));
            MinimumSize = new Size(S(760), S(620));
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

        /// <summary>自动化接口：切换到指定页签，越界值被安全忽略。</summary>
        /// <param name="index">目标页签索引。</param>
        public void SwitchTabForTest(int index)
        {
            SwitchTab(index);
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
                "settings.language", "settings.language.hint", 112);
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
                "settings.auto_scan_before_confirm", string.Empty, 104);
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
                "settings.open_mods", "settings.open_mods.hint", 112);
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
                "settings.open_options_readonly.hint", 112);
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
            RoundedPanel hero = new RoundedPanel();
            hero.FillColor = UiTheme.Card;
            hero.BorderColor = UiTheme.Border;
            hero.Radius = S(12);
            hero.Height = S(116);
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

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.FlowDirection = FlowDirection.LeftToRight;
            actions.WrapContents = false;
            actions.AutoSize = true;
            actions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            actions.BackColor = UiTheme.Canvas;
            actions.Margin = SP(0, 2, 0, 4);
            ActionButton copy = new ActionButton();
            copy.Text = T("about.copy_diagnostics");
            copy.Style = ActionButtonStyle.Secondary;
            copy.Width = S(220);
            copy.Height = S(36);
            copy.Margin = SP(0, 0, 8, 0);
            copy.Click += CopyDiagnostics;
            ActionButton sponsor = new ActionButton();
            sponsor.Text = T("button.sponsor");
            sponsor.Style = ActionButtonStyle.WarmAccent;
            sponsor.Width = S(148);
            sponsor.Height = S(36);
            sponsor.Margin = new Padding(0);
            sponsor.Click += SponsorClicked;
            actions.Controls.Add(copy);
            actions.Controls.Add(sponsor);
            stack.Controls.Add(actions);

            _aboutStatus = UiTheme.CreateLabel(string.Empty, UiTheme.Caption, UiTheme.Success);
            _aboutStatus.AutoSize = false;
            _aboutStatus.Height = S(24);
            _aboutStatus.Margin = SP(2, 0, 0, 0);
            stack.Controls.Add(_aboutStatus);
            return page;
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
            card.Height = S(height);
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
                if (_aboutStatus != null)
                {
                    _aboutStatus.ForeColor = UiTheme.Success;
                    _aboutStatus.Text = T("about.copy_diagnostics.done");
                }
            }
            catch (Exception)
            {
                if (_aboutStatus != null)
                {
                    _aboutStatus.ForeColor = UiTheme.Danger;
                    _aboutStatus.Text = T("about.copy_diagnostics.failed");
                }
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
