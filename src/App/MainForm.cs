using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using GohFrameTune.Core;

namespace GohFrameTune.App
{
    /// <summary>
    /// UI 方案 5 精密双主题工作台主窗体。
    /// 负责本地化、参数编辑、分享码导入导出、只读预检与后台原子确认。
    /// </summary>
    public sealed class MainForm : Form
    {
        private const string SupportedGameVersion = "v1.069.0";

        private readonly AppConfigStore _configStore;

        private readonly AppConfig _appConfig;

        private readonly ToolTip _toolTip = new ToolTip();

        private readonly Dictionary<string, NavItemButton> _navButtons =
            new Dictionary<string, NavItemButton>(StringComparer.Ordinal);

        private readonly List<string> _logLines = new List<string>();

        private FrameTuneConfig _config;

        private string _language;

        private string _gameDir;

        private string _gameVersionDisplay;

        private string _gameVersionRaw;

        private string _versionDetail;

        private bool _versionVerified;

        private string _activeModule = "M1";

        private string _selectedPreset = "medium";

        private string _statusMessage;

        private Color _statusColor = UiTheme.Primary;

        private int _busyFlag;

        private int _detectFlag;

        private bool _suppressEvents;

        private bool _autoDetectStarted;

        private bool _preflightReady;

        private int _preflightFiles;

        private long _preflightBytes;

        private string _lastTreeHash;

        private ConflictScanResult _lastConflictReport;

        private float _dpiScale = 1.0f;

        private const int WmDpiChanged = 0x02E0;

        private bool _dpiRebuilding;

        private TableLayoutPanel _m5Grid;

        private TableLayoutPanel _m5ToggleGrid;

        private TableLayoutPanel _m1Grid;

        private readonly List<SurfaceCard> _m1Cards = new List<SurfaceCard>();

        private bool _m1TwoColumn;

        private SegmentedControl _presetSegment;

        private SegmentedControl _installSegment;

        private StatusBadge _versionBadge;

        private StatusBadge _conflictBadge;

        private StatusBadge _mineBadge;

        private StatusBadge _lodBadge;

        private StatusBadge _installModeBadge;

        private StatusBadge _moduleChangeBadge;

        private StatusBadge _diagStatusBadge;

        private StatusBadge _diagHighBadge;

        private StatusBadge _diagMediumBadge;

        private StatusBadge _diagGoodBadge;

        private ActionButton _mainButton;

        private ActionButton _scanButton;

        private ActionButton _cleanupButton;

        private Panel _rightColumnPanel;

        private TableLayoutPanel _leftToolsPanel;

        private ActionButton _moduleResetButton;

        private ActionButton _installExpandButton;

        private ActionButton _profileApplyButton;

        private ActionButton _profileSaveButton;

        private ActionButton _profileDeleteButton;

        private TextBox _modNameBox;

        private TextBox _displayNameBox;

        private TextBox _descriptionBox;

        private TextBox _outputDirBox;

        private ActionButton _outputBrowseButton;

        private Label _installHint;

        private Label _outputPathLabel;

        private Label _summaryMode;

        private Label _summaryModules;

        private Label _summaryPath;

        private Label _summaryFiles;

        private Label _summaryHash;

        private Label _conflictText;

        private Label _conflictSources;

        private Label _conflictList;

        private Label _statusLabel;

        private Label _diagSource;

        private Label _diagMeta;

        private Panel _statusDot;

        private RichTextBox _logBox;

        private FlowLayoutPanel _moduleFlow;

        private Panel _moduleScroll;

        private TableLayoutPanel _centerLayout;

        private Panel _installDetails;

        private bool _installCardExpanded;

        private Panel _diagScroll;

        private FlowLayoutPanel _diagList;

        private ComboBox _profileCombo;

        private bool _suppressProfileEvents;

        private bool _pendingGenerateAfterScan;

        private string _basePresetName = "medium";

        private OptionsDiagnosticReport _lastDiagnosticReport;

        private PrecisionSliderRow _hazeSlider;

        private PrecisionSliderRow _grassDensitySlider;

        /// <summary>使用生产默认配置路径创建主窗体。</summary>
        public MainForm()
            : this(new AppConfigStore())
        {
        }

        /// <summary>使用可注入的配置存储创建主窗体，便于测试隔离。</summary>
        /// <param name="configStore">配置存储；为 null 时使用生产默认路径。</param>
        public MainForm(AppConfigStore configStore)
        {
            _configStore = configStore ?? new AppConfigStore();
            _appConfig = _configStore.Load();
            if (_appConfig.CustomProfiles == null)
            {
                _appConfig.CustomProfiles = new List<SavedProfileSlot>();
            }
            UiTheme.ApplyTheme(_appConfig.Theme);
            _language = Localization.NormalizeLanguage(_appConfig.Language);
            _config = Presets.GetPreset("medium");
            _config.Meta.InstallToGameMods = _appConfig.InstallToGameMods;
            _config.Meta.OutputDir = _appConfig.OutputDir == null
                ? string.Empty : _appConfig.OutputDir;
            _gameDir = _appConfig.GameDir == null ? string.Empty : _appConfig.GameDir;
            _statusMessage = Localization.Get(_language, "status.ready")
                + " · " + Localization.Get(_language, "ui.statusbar.pak_readonly");
            UiTheme.ApplyForm(this);
            Screen targetScreen = UiTheme.GetTargetScreen(null);
            _dpiScale = targetScreen == null
                ? 1.0f : UiTheme.GetDpiScaleForScreen(targetScreen);
            Text = Localization.Get(_language, "app.title");
            Rectangle workingArea = targetScreen == null
                ? Rectangle.Empty : targetScreen.WorkingArea;
            AdaptiveWindowMetrics metrics = UiTheme.ComputeAdaptiveWindowMetrics(
                workingArea, _dpiScale,
                1600, 900, 1120, 720, true, 1880, 1040);
            MinimumSize = metrics.MinimumSize;
            Size = metrics.InitialSize;
            StartPosition = FormStartPosition.Manual;
            Location = metrics.CenteredLocation;
            DoubleBuffered = true;
            KeyPreview = true;
            _toolTip.AutoPopDelay = 8000;
            _toolTip.InitialDelay = 450;
            _toolTip.ReshowDelay = 150;
            BuildUi();
            AddLog(Localization.Get(_language, "log.ready"));
            Shown += MainFormShown;
            FormClosing += MainFormClosing;
        }

        /// <summary>M5 开关网格行数，供界面冒烟测试验证已合并为单行。</summary>
        public int ModuleFiveToggleRowCount
        {
            get { return _m5ToggleGrid == null ? 0 : _m5ToggleGrid.RowCount; }
        }

        /// <summary>M5 开关网格列数，供界面冒烟测试验证仍为两列。</summary>
        public int ModuleFiveToggleColumnCount
        {
            get { return _m5ToggleGrid == null ? 0 : _m5ToggleGrid.ColumnCount; }
        }

        /// <summary>M5 外层网格中未承载任何控件的冗余行数。</summary>
        public int ModuleFiveEmptyRowCount
        {
            get
            {
                if (_m5Grid == null)
                {
                    return 0;
                }
                int empty = 0;
                for (int row = 0; row < _m5Grid.RowCount; row++)
                {
                    bool used = false;
                    for (int index = 0; index < _m5Grid.Controls.Count; index++)
                    {
                        if (_m5Grid.GetRow(_m5Grid.Controls[index]) == row)
                        {
                            used = true;
                            break;
                        }
                    }
                    if (!used)
                    {
                        empty++;
                    }
                }
                return empty;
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

        /// <summary>当前界面语言代码。</summary>
        public string UiLanguage
        {
            get { return _language; }
        }

        /// <summary>主按钮当前文本，绑定 button.generate_install 本地化键。</summary>
        public string MainActionText
        {
            get { return _mainButton == null ? string.Empty : _mainButton.Text; }
        }

        /// <summary>当前安装模式分段文本。</summary>
        public string InstallModeText
        {
            get
            {
                return _installSegment == null
                    ? string.Empty : _installSegment.SelectedText;
            }
        }

        /// <summary>最终写入路径预览文本。</summary>
        public string OutputPathText
        {
            get { return _outputPathLabel == null ? string.Empty : _outputPathLabel.Text; }
        }

        /// <summary>当前选中模块代码。</summary>
        public string ActiveModuleCode
        {
            get { return _activeModule; }
        }

        /// <summary>当前模块是否为 M7 只读红线页。</summary>
        public bool IsModule7ReadOnly
        {
            get { return string.Equals(_activeModule, "M7", StringComparison.Ordinal); }
        }

        /// <summary>当前模块内容区中的可写控件数量；M7 必须为 0。</summary>
        public int ActiveModuleWriterCount
        {
            get
            {
                if (_moduleFlow == null)
                {
                    return 0;
                }
                int count = 0;
                CountWriterControls(_moduleFlow, ref count);
                return count;
            }
        }

        /// <summary>返回严格校验后的当前配置快照。</summary>
        /// <returns>新的独立配置副本。</returns>
        public FrameTuneConfig ConfigSnapshot()
        {
            return _config.Clone();
        }

        /// <summary>Mod 目录名输入值；允许临时非法值，以便测试导入恢复。</summary>
        public string ModNameInput
        {
            get { return _config.Meta.ModName; }
            set
            {
                _config.Meta.ModName = value == null ? string.Empty : value;
                SyncMetaInputs();
                InvalidatePreflight();
                UpdateOutputPreview();
                UpdateSummary();
            }
        }

        /// <summary>游戏内显示名称输入值。</summary>
        public string DisplayNameInput
        {
            get { return _config.Meta.DisplayName; }
            set
            {
                _config.Meta.DisplayName = value == null ? string.Empty : value;
                SyncMetaInputs();
            }
        }

        /// <summary>自定义输出目录输入值。</summary>
        public string OutputDirectoryInput
        {
            get { return _config.Meta.OutputDir; }
            set
            {
                _config.Meta.OutputDir = value == null ? string.Empty : value;
                SyncMetaInputs();
                InvalidatePreflight();
                UpdateOutputPreview();
                UpdateSummary();
            }
        }

        /// <summary>Haze 推远比例真实值（0..0.98），用于自动化往返校验。</summary>
        public double HazePushRatioInput
        {
            get { return _config.Env.HazePushRatio; }
            set
            {
                _config.Env.HazePushRatio = value;
                if (_hazeSlider != null)
                {
                    _suppressEvents = true;
                    try
                    {
                        _hazeSlider.Value = value;
                        _config.Env.HazePushRatio = _hazeSlider.Value;
                    }
                    finally
                    {
                        _suppressEvents = false;
                    }
                }
                OnModuleConfigChanged();
            }
        }

        /// <summary>草地密度真实值（0.01..1.0），用于自动化往返校验。</summary>
        public double GrassDensityInput
        {
            get { return _config.Grass.DensityScale; }
            set
            {
                _config.Grass.DensityScale = value;
                if (_grassDensitySlider != null)
                {
                    _suppressEvents = true;
                    try
                    {
                        _grassDensitySlider.Value = value;
                        _config.Grass.DensityScale = _grassDensitySlider.Value;
                    }
                    finally
                    {
                        _suppressEvents = false;
                    }
                }
                OnModuleConfigChanged();
            }
        }

        /// <summary>安装模式真实值；true 表示安装到游戏 mods。</summary>
        public bool InstallToGameModsInput
        {
            get { return _config.Meta.InstallToGameMods; }
            set
            {
                ApplyInstallMode(value);
                PersistSettings();
            }
        }

        /// <summary>Haze 比例当前显示文本，用于验证不存在 ×100 失真。</summary>
        /// <returns>形如 95% 的显示文本。</returns>
        public string HazeRatioDisplayText()
        {
            if (_hazeSlider != null)
            {
                return _hazeSlider.ValueText;
            }
            return (_config.Env.HazePushRatio * 100.0).ToString(
                "0", CultureInfo.CurrentCulture) + "%";
        }

        /// <summary>
        /// 与主界面顶栏版本胶囊 100% 相同的实时状态文本；
        /// 供设置“关于”页与自动化测试读取。
        /// </summary>
        public string CurrentGameVersionSummaryText
        {
            get
            {
                if (_versionBadge != null)
                {
                    return _versionBadge.Text == null
                        ? string.Empty : _versionBadge.Text;
                }
                return T("version.not_checked");
            }
        }

        /// <summary>
        /// 与主界面顶栏版本胶囊完全一致的语义配色；
        /// 只会返回 Success / Warning / Danger / Neutral。
        /// </summary>
        public BadgeStyle CurrentGameVersionBadgeStyle
        {
            get
            {
                if (_versionBadge == null)
                {
                    return BadgeStyle.Neutral;
                }
                BadgeStyle style = _versionBadge.Style;
                return style == BadgeStyle.Info ? BadgeStyle.Neutral : style;
            }
        }

        /// <summary>安全清理按钮是否已迁移到右侧操作面板且可见。</summary>
        public bool IsCleanupButtonInRightPanel
        {
            get
            {
                // 窗体尚未显示时子控件的 Visible 会随父级返回 false；
                // 此时以结构归属为准，显示后再严格校验真实可见性。
                return _cleanupButton != null
                    && (_cleanupButton.Visible || !Visible)
                    && IsDescendantOf(_cleanupButton, _rightColumnPanel);
            }
        }

        /// <summary>左侧底部工具区是否已彻底移除安全清理按钮。</summary>
        public bool IsCleanupButtonInLeftTools
        {
            get
            {
                return _cleanupButton != null
                    && IsDescendantOf(_cleanupButton, _leftToolsPanel);
            }
        }

        /// <summary>当前界面主题模式。</summary>
        public GohFrameTune.App.UiThemeMode UiThemeMode
        {
            get { return UiTheme.CurrentMode; }
        }

        /// <summary>安装与输出胶囊是否展开。</summary>
        public bool IsInstallCardExpanded
        {
            get { return _installCardExpanded; }
        }

        /// <summary>当前已保存的自定义方案槽位数量。</summary>
        public int CustomProfileCount
        {
            get { return _appConfig.CustomProfiles == null ? 0 : _appConfig.CustomProfiles.Count; }
        }

        /// <summary>最近一次只读 options.set 体检报告；未体检时为 null。</summary>
        public OptionsDiagnosticReport LastDiagnosticReport
        {
            get { return _lastDiagnosticReport; }
        }

        /// <summary>切换双主题并完整重建界面，保留输入、日志与预检结果。</summary>
        /// <param name="mode">目标主题模式。</param>
        public void SwitchTheme(GohFrameTune.App.UiThemeMode mode)
        {
            if (UiTheme.CurrentMode == mode)
            {
                return;
            }
            UiTheme.ApplyTheme(mode);
            _appConfig.Theme = UiTheme.CurrentThemeName;
            BuildUi();
            SetStatus(
                T("settings.theme") + " · "
                + T(mode == GohFrameTune.App.UiThemeMode.Light
                    ? "theme.light" : "theme.dark"),
                UiTheme.Primary);
            PersistSettings();
        }

        /// <summary>遍历窗体全部控件，确认不存在 GUI JSON 导入导出按钮。</summary>
        public bool HasJsonGuiButtons
        {
            get { return ContainsForbiddenText(this, true); }
        }

        /// <summary>遍历窗体全部控件，确认不存在旧工作台文案。</summary>
        public bool HasLegacyWorkbenchHeader
        {
            get { return ContainsForbiddenText(this, false); }
        }

        /// <summary>遍历窗体全部控件，确认不存在原生 TrackBar。</summary>
        public bool HasNativeTrackBar
        {
            get { return ContainsNativeTrackBar(this); }
        }

        /// <summary>复制当前日志全文；剪贴板不可用时仍返回文本。</summary>
        /// <returns>已复制的日志文本。</returns>
        public string CopyLogText()
        {
            string text = string.Join("\r\n", _logLines.ToArray());
            try
            {
                if (text.Length > 0)
                {
                    Clipboard.SetText(text);
                }
            }
            catch (Exception)
            {
                // 剪贴板被其他进程占用时保持只读返回值，不抛出异常。
            }
            return text;
        }

        /// <summary>清空运行日志，不写入任何提示行。</summary>
        public void ClearLogForTest()
        {
            _logLines.Clear();
            if (_logBox != null)
            {
                _logBox.Clear();
            }
        }

        /// <summary>自动化接口：展开或折叠安装与输出胶囊。</summary>
        /// <param name="expanded">是否展开。</param>
        public void SetInstallCardExpandedForTest(bool expanded)
        {
            SetInstallCardExpanded(expanded);
        }

        /// <summary>自动化接口：保存当前配置为命名方案槽位。</summary>
        /// <param name="name">方案名称。</param>
        /// <param name="error">失败原因；成功时为 null。</param>
        /// <returns>成功时返回 true。</returns>
        public bool SaveCustomProfileForTest(string name, out string error)
        {
            return SaveCustomProfile(name, out error);
        }

        /// <summary>自动化接口：应用指定名称的方案槽位。</summary>
        /// <param name="name">方案名称。</param>
        /// <param name="error">失败原因；成功时为 null。</param>
        /// <returns>成功时返回 true。</returns>
        public bool ApplyCustomProfileForTest(string name, out string error)
        {
            return ApplyCustomProfile(name, out error);
        }

        /// <summary>自动化接口：删除指定名称的方案槽位。</summary>
        /// <param name="name">方案名称。</param>
        /// <returns>成功删除时返回 true。</returns>
        public bool DeleteCustomProfileForTest(string name)
        {
            return DeleteCustomProfile(name);
        }

        /// <summary>自动化接口：重置当前模块为基准预设值。</summary>
        public void ResetActiveModuleForTest()
        {
            ResetActiveModule(false);
        }

        /// <summary>返回指定模块相对基准预设的改动项数。</summary>
        /// <param name="code">M1..M7。</param>
        /// <returns>改动字段数量；M7 返回 0。</returns>
        public int GetModuleModifiedCount(string code)
        {
            if (!IsModuleCode(code)
                || string.Equals(code, "M7", StringComparison.Ordinal))
            {
                return 0;
            }
            try
            {
                FrameTuneConfig baseline = Presets.GetPreset(_basePresetName);
                if (string.Equals(code, "M1", StringComparison.Ordinal))
                {
                    return CountDifferences(_config.Env, baseline.Env);
                }
                if (string.Equals(code, "M2", StringComparison.Ordinal))
                {
                    return CountDifferences(_config.EntityManager, baseline.EntityManager);
                }
                if (string.Equals(code, "M3", StringComparison.Ordinal))
                {
                    return CountDifferences(_config.Vegetation, baseline.Vegetation);
                }
                if (string.Equals(code, "M4", StringComparison.Ordinal))
                {
                    return CountDifferences(_config.Grass, baseline.Grass);
                }
                if (string.Equals(code, "M5", StringComparison.Ordinal))
                {
                    return CountDifferences(_config.Lod, baseline.Lod);
                }
                return CountDifferences(_config.FxManager, baseline.FxManager);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        /// <summary>自动化接口：对指定路径执行只读 options.set 体检。</summary>
        /// <param name="optionsPath">options.set、profiles 目录或空字符串。</param>
        /// <returns>成功解析到 options/video 时返回 true。</returns>
        public bool RunOptionsDiagnosticForTest(string optionsPath)
        {
            RunDiagnostic(optionsPath);
            return _lastDiagnosticReport != null && _lastDiagnosticReport.Found;
        }

        /// <summary>自动化接口：构造但绝不显示设置对话框。</summary>
        /// <returns>新的设置对话框。</returns>
        public SettingsDialog CreateSettingsDialogForTest()
        {
            return new SettingsDialog(this, _language);
        }

        /// <summary>自动化接口：构造但绝不显示赞赏对话框。</summary>
        /// <returns>新的赞赏对话框。</returns>
        public SponsorDialog CreateSponsorDialogForTest()
        {
            return new SponsorDialog(_language);
        }

        /// <summary>当前游戏目录，供设置对话框只读展示。</summary>
        internal string CurrentGameDir
        {
            get { return _gameDir == null ? string.Empty : _gameDir; }
        }

        /// <summary>当前主题标识，供设置对话框读取。</summary>
        internal string CurrentThemeName
        {
            get { return UiTheme.CurrentThemeName; }
        }

        /// <summary>确认前自动冲突提醒偏好。</summary>
        internal bool AutoScanBeforeConfirmPreference
        {
            get { return _appConfig.AutoScanBeforeConfirm; }
            set
            {
                _appConfig.AutoScanBeforeConfirm = value;
                PersistSettings();
            }
        }

        /// <summary>默认安装模式偏好；切换后立即应用到当前配置。</summary>
        internal bool DefaultInstallToGameModsPreference
        {
            get { return _appConfig.InstallToGameMods; }
            set
            {
                _appConfig.InstallToGameMods = value;
                if (_config.Meta.InstallToGameMods != value)
                {
                    ApplyInstallMode(value);
                }
                PersistSettings();
            }
        }

        /// <summary>设置对话框主题回调。</summary>
        /// <param name="mode">目标主题。</param>
        internal void SwitchThemeFromSettings(GohFrameTune.App.UiThemeMode mode)
        {
            SwitchTheme(mode);
        }

        /// <summary>设置对话框自动检测回调。</summary>
        internal void RequestAutoDetectFromSettings()
        {
            StartDetect(true);
        }

        /// <summary>设置对话框浏览游戏目录回调。</summary>
        internal void RequestBrowseGameFromSettings()
        {
            BrowseGameDirectory();
        }

        /// <summary>切换界面语言并完整保留当前输入、日志与预检结果。</summary>
        /// <param name="language">语言代码。</param>
        public void SwitchLanguage(string language)
        {
            string normalized = Localization.NormalizeLanguage(language);
            if (string.Equals(normalized, _language, StringComparison.Ordinal))
            {
                return;
            }
            _language = normalized;
            _appConfig.Language = normalized;
            BuildUi();
            SetStatus(Localization.Get(_language, "status.language_changed"), UiTheme.Primary);
            AddLog(Localization.Get(_language, "log.language_changed"));
            PersistSettings();
        }

        /// <summary>切换到指定模块，M1..M7 之外的值被忽略。</summary>
        /// <param name="code">模块代码。</param>
        public void SelectModule(string code)
        {
            if (!IsModuleCode(code) || string.Equals(code, _activeModule, StringComparison.Ordinal))
            {
                return;
            }
            _activeModule = code;
            RebuildModuleContent();
            UpdateNavStatus();
            AddLog(string.Format(
                Localization.Get(_language, "log.module_selected"),
                Localization.Get(_language, "module." + code + ".name")));
        }

        /// <summary>自动化接口：应用内置预设且不弹出任何对话框。</summary>
        /// <param name="name">light、medium 或 extreme。</param>
        /// <param name="error">失败时的中文原因。</param>
        /// <returns>成功时返回 true。</returns>
        public bool ApplyPresetForTest(string name, out string error)
        {
            try
            {
                ApplyPresetByName(name, false);
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>自动化接口：严格导入 JSON，失败时不修改当前界面。</summary>
        /// <param name="text">JSON 文本。</param>
        /// <param name="error">失败时的中文原因。</param>
        /// <returns>成功时返回 true。</returns>
        public bool ImportJsonText(string text, out string error)
        {
            try
            {
                FrameTuneConfig parsed = Presets.ImportConfigJson(text);
                ApplyImportedConfig(parsed);
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>自动化接口：严格导入分享码，失败时不修改当前界面。</summary>
        /// <param name="code">GOHFT2 或 GOHFT1 分享码。</param>
        /// <param name="error">失败时的中文原因。</param>
        /// <returns>成功时返回 true。</returns>
        public bool ImportShareCodeText(string code, out string error)
        {
            try
            {
                string normalized = code == null ? string.Empty : code.Trim();
                FrameTuneConfig parsed = Presets.DecodeShareCode(normalized);
                ApplyImportedConfig(parsed);
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// 处理跨屏 DPI 变化：按系统建议矩形与新屏幕工作区重新钳制边界，
        /// 再以新缩放比例无损重建全部控件与布局。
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
                            UiTheme.ComputeAdaptiveWindowMetrics(
                                workingArea, nextScale,
                                1600, 900, 1120, 720, true, 1880, 1040);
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
                        BuildUi();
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

        /// <summary>处理全局快捷键，保证焦点在任意输入框时仍然生效。</summary>
        /// <param name="msg">Windows 消息。</param>
        /// <param name="keyData">按键组合。</param>
        /// <returns>已处理时返回 true。</returns>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.O))
            {
                BrowseGameDirectory();
                return true;
            }
            if (keyData == (Keys.Control | Keys.G))
            {
                StartGenerate();
                return true;
            }
            if (keyData == (Keys.Control | Keys.S))
            {
                ShowShareCodeDialog(ShareCodeDialogMode.Export);
                return true;
            }
            if (keyData == (Keys.Control | Keys.I))
            {
                ShowShareCodeDialog(ShareCodeDialogMode.Import);
                return true;
            }
            if (keyData == (Keys.Control | Keys.Shift | Keys.C))
            {
                CopyShareCode();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>首次显示时自动验证游戏目录与版本。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void MainFormShown(object sender, EventArgs e)
        {
            if (_autoDetectStarted)
            {
                return;
            }
            _autoDetectStarted = true;
            StartDetect(false);
        }

        /// <summary>关闭时保存语言、游戏目录与安装设置。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">关闭事件参数。</param>
        private void MainFormClosing(object sender, FormClosingEventArgs e)
        {
            PersistSettings();
        }

        /// <summary>重建整个工作台并保持配置、日志、预检与状态不丢失。</summary>
        private void BuildUi()
        {
            bool previous = _suppressEvents;
            _suppressEvents = true;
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
                _navButtons.Clear();
                _hazeSlider = null;
                _grassDensitySlider = null;
                _m1Grid = null;
                _m1Cards.Clear();
                _m1TwoColumn = false;
                _moduleChangeBadge = null;
                _moduleResetButton = null;
                _diagScroll = null;
                _diagList = null;
                _diagSource = null;
                _diagMeta = null;
                TableLayoutPanel root = new TableLayoutPanel();
                root.Dock = DockStyle.Fill;
                root.ColumnCount = 1;
                root.RowCount = 2;
                root.BackColor = UiTheme.Canvas;
                root.Padding = new Padding(0);
                root.Margin = new Padding(0);
                root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(64)));
                root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                root.Controls.Add(BuildToolbar(), 0, 0);
                TableLayoutPanel body = new TableLayoutPanel();
                body.Dock = DockStyle.Fill;
                body.ColumnCount = 3;
                body.RowCount = 1;
                body.BackColor = UiTheme.Canvas;
                body.Padding = new Padding(0);
                body.Margin = new Padding(0);
                body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(232)));
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(340)));
                body.Controls.Add(BuildSidebar(), 0, 0);
                body.Controls.Add(BuildCenter(), 1, 0);
                body.Controls.Add(BuildRightColumn(), 2, 0);
                root.Controls.Add(body, 0, 1);
                Controls.Add(root);
                Text = Localization.Get(_language, "app.title");
                ApplyAllTooltips();
                SyncPresetSegment();
                SyncInstallModeUi();
                UpdateNavStatus();
                RebuildModuleContent();
                SetInstallCardExpanded(_installCardExpanded);
                RefreshProfileCombo();
                UpdateOutputPreview();
                UpdateSummary();
                UpdateConflictCard(_lastConflictReport);
                RestoreLogs();
                ApplyStatusVisual();
                SetActionButtonsEnabled(_busyFlag == 0);
                RestoreVersionBadgeState();
            }
            finally
            {
                ResumeLayout(true);
                _suppressEvents = previous;
            }
        }

        /// <summary>构造顶栏：Logo 方案 B、全局预设、版本验证、检测/浏览与设置。</summary>
        /// <returns>顶栏面板。</returns>
        private Control BuildToolbar()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Fill;
            bar.BackColor = UiTheme.TopBar;
            bar.Margin = new Padding(0);
            bar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(UiTheme.Border, 1.0f))
                {
                    e.Graphics.DrawLine(pen, 0, bar.Height - 1, bar.Width, bar.Height - 1);
                }
            };
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 6;
            grid.RowCount = 1;
            grid.BackColor = UiTheme.TopBar;
            grid.Padding = SP(16, 8, 14, 8);
            grid.Margin = new Padding(0);
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(320)));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(296)));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(92)));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(84)));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(108)));
            Panel brand = new Panel();
            brand.Dock = DockStyle.Fill;
            brand.BackColor = UiTheme.TopBar;
            brand.Margin = new Padding(0);
            BrandMark mark = new BrandMark();
            mark.SetBounds(0, S(4), S(38), S(38));
            Label title = UiTheme.CreateLabel(
                T("app.name"), UiTheme.BrandTitle, UiTheme.Text);
            title.AutoSize = false;
            title.AutoEllipsis = true;
            title.SetBounds(S(48), S(1), S(184), S(25));
            StatusBadge appVersion = new StatusBadge();
            appVersion.Text = "v" + Product.AppVersion;
            appVersion.Style = BadgeStyle.Info;
            appVersion.ShowDot = false;
            appVersion.SetBounds(S(236), S(4), S(76), S(23));
            Label author = UiTheme.CreateLabel(
                T("app.author"), UiTheme.Caption, UiTheme.TextMuted);
            author.AutoSize = false;
            author.SetBounds(S(48), S(27), S(220), S(18));
            brand.Controls.Add(mark);
            brand.Controls.Add(title);
            brand.Controls.Add(appVersion);
            brand.Controls.Add(author);
            grid.Controls.Add(brand, 0, 0);
            _presetSegment = new SegmentedControl();
            _presetSegment.Dock = DockStyle.Fill;
            _presetSegment.Margin = SP(10, 6, 10, 6);
            _presetSegment.Font = UiTheme.UiFont(9.0f, FontStyle.Bold);
            _presetSegment.Items = new string[]
            {
                T("preset.light.tab"), T("preset.medium.tab"), T("preset.extreme.tab")
            };
            _presetSegment.SelectedIndexChanged += delegate
            {
                if (_suppressEvents || _presetSegment.SelectedIndex < 0)
                {
                    return;
                }
                string[] names = new string[] { "light", "medium", "extreme" };
                ApplyPresetByName(names[_presetSegment.SelectedIndex], true);
            };
            grid.Controls.Add(_presetSegment, 1, 0);
            _versionBadge = new StatusBadge();
            _versionBadge.Dock = DockStyle.Fill;
            _versionBadge.Margin = SP(2, 11, 10, 11);
            _versionBadge.Style = BadgeStyle.Neutral;
            _versionBadge.Text = T("version.not_checked");
            _versionBadge.ShowDot = true;
            grid.Controls.Add(_versionBadge, 2, 0);
            ActionButton detect = new ActionButton();
            detect.Text = T("button.detect");
            detect.Style = ActionButtonStyle.Secondary;
            detect.Font = UiTheme.CaptionStrong;
            detect.Dock = DockStyle.Fill;
            detect.Margin = SP(0, 7, 4, 7);
            detect.Click += delegate { StartDetect(true); };
            grid.Controls.Add(detect, 3, 0);
            ActionButton browse = new ActionButton();
            browse.Text = T("button.browse");
            browse.Style = ActionButtonStyle.Secondary;
            browse.Font = UiTheme.CaptionStrong;
            browse.Dock = DockStyle.Fill;
            browse.Margin = SP(0, 7, 4, 7);
            browse.Click += delegate { BrowseGameDirectory(); };
            grid.Controls.Add(browse, 4, 0);
            ActionButton settings = new ActionButton();
            settings.Text = "⚙ " + T("settings.title");
            settings.Style = ActionButtonStyle.Secondary;
            settings.Font = UiTheme.CaptionStrong;
            settings.Dock = DockStyle.Fill;
            settings.Margin = SP(0, 7, 0, 7);
            settings.Click += delegate { ShowSettingsDialog(); };
            grid.Controls.Add(settings, 5, 0);
            bar.Controls.Add(grid);
            return bar;
        }

        /// <summary>构造左栏：M1-M7 导航、自定义方案槽位与底部四项工具。</summary>
        /// <returns>左栏面板。</returns>
        private Control BuildSidebar()
        {
            Panel sidebar = new Panel();
            sidebar.Dock = DockStyle.Fill;
            sidebar.BackColor = UiTheme.Sidebar;
            sidebar.Padding = SP(10, 10, 10, 10);
            sidebar.Margin = new Padding(0);
            // 极矮工作区仍可纵向滚动，确保底部「赞赏支持」按钮永不被裁切。
            sidebar.AutoScroll = true;
            sidebar.AutoScrollMinSize = new Size(0, S(640));
            sidebar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(UiTheme.Border, 1.0f))
                {
                    e.Graphics.DrawLine(
                        pen, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
                }
            };
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 8;
            layout.BackColor = UiTheme.Sidebar;
            layout.Padding = new Padding(0);
            layout.Margin = new Padding(0);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(22)));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(252)));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(14)));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(22)));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(140)));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(22)));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(131)));
            Label modulesLabel = UiTheme.CreateLabel(
                T("ui.sidebar.modules"), UiTheme.CaptionStrong, UiTheme.TextMuted);
            modulesLabel.Dock = DockStyle.Fill;
            modulesLabel.TextAlign = ContentAlignment.BottomLeft;
            modulesLabel.AutoSize = false;
            modulesLabel.Margin = SP(2, 0, 0, 2);
            layout.Controls.Add(modulesLabel, 0, 0);
            TableLayoutPanel nav = new TableLayoutPanel();
            nav.Dock = DockStyle.Fill;
            nav.ColumnCount = 1;
            nav.RowCount = 7;
            nav.BackColor = UiTheme.Sidebar;
            nav.Padding = new Padding(0);
            nav.Margin = new Padding(0);
            nav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int index = 0; index < 7; index++)
            {
                nav.RowStyles.Add(new RowStyle(SizeType.Absolute, S(36)));
                string code = "M" + (index + 1).ToString(CultureInfo.InvariantCulture);
                NavItemButton item = new NavItemButton();
                item.ModuleCode = code;
                item.Caption = T("module." + code + ".nav");
                item.Dock = DockStyle.Fill;
                item.Margin = new Padding(0, 0, 0, 0);
                item.ShowStatusDot = true;
                if (string.Equals(code, "M7", StringComparison.Ordinal))
                {
                    item.BadgeText = T("ui.nav.readonly");
                }
                else
                {
                    int count = GetModuleModifiedCount(code);
                    item.BadgeText = count > 0
                        ? count.ToString(CultureInfo.InvariantCulture) : string.Empty;
                }
                item.Click += delegate(object sender, EventArgs e)
                {
                    NavItemButton clicked = sender as NavItemButton;
                    if (clicked != null)
                    {
                        SelectModule(clicked.ModuleCode);
                    }
                };
                _navButtons[code] = item;
                nav.Controls.Add(item, 0, index);
            }
            layout.Controls.Add(nav, 0, 1);
            Label profileLabel = UiTheme.CreateLabel(
                T("profile.slot.title"), UiTheme.CaptionStrong, UiTheme.TextMuted);
            profileLabel.Dock = DockStyle.Fill;
            profileLabel.TextAlign = ContentAlignment.BottomLeft;
            profileLabel.AutoSize = false;
            profileLabel.Margin = SP(2, 0, 0, 2);
            layout.Controls.Add(profileLabel, 0, 3);
            Panel profile = new Panel();
            profile.Dock = DockStyle.Fill;
            profile.BackColor = UiTheme.Sidebar;
            profile.Margin = new Padding(0);
            TableLayoutPanel profileLayout = new TableLayoutPanel();
            profileLayout.Dock = DockStyle.Fill;
            profileLayout.ColumnCount = 1;
            profileLayout.RowCount = 4;
            profileLayout.BackColor = UiTheme.Sidebar;
            profileLayout.Padding = new Padding(0);
            profileLayout.Margin = new Padding(0);
            profileLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            profileLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(28)));
            profileLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(32)));
            profileLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(32)));
            profileLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _profileCombo = new ComboBox();
            _profileCombo.Dock = DockStyle.Fill;
            _profileCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _profileCombo.FlatStyle = FlatStyle.Flat;
            _profileCombo.Font = UiTheme.Caption;
            _profileCombo.BackColor = UiTheme.InputBack;
            _profileCombo.ForeColor = UiTheme.Text;
            _profileCombo.Margin = SP(0, 1, 0, 1);
            _profileCombo.SelectedIndexChanged += ProfileSelectionChanged;
            TableLayoutPanel profileButtons = new TableLayoutPanel();
            profileButtons.Dock = DockStyle.Fill;
            profileButtons.ColumnCount = 2;
            profileButtons.RowCount = 1;
            profileButtons.BackColor = UiTheme.Sidebar;
            profileButtons.Margin = new Padding(0);
            profileButtons.Padding = new Padding(0);
            profileButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            profileButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            _profileApplyButton = SmallSidebarButton(T("profile.slot.apply"));
            _profileApplyButton.Click += delegate { ApplyProfileClicked(); };
            _profileDeleteButton = SmallSidebarButton(T("profile.slot.delete"));
            _profileDeleteButton.Click += delegate { DeleteProfileClicked(); };
            profileButtons.Controls.Add(_profileApplyButton, 0, 0);
            profileButtons.Controls.Add(_profileDeleteButton, 1, 0);
            _profileSaveButton = SmallSidebarButton(T("profile.slot.save"));
            _profileSaveButton.Click += delegate { SaveProfileClicked(); };
            Label profileHint = UiTheme.CreateLabel(
                T("profile.slot.limit.short"), UiTheme.Caption, UiTheme.TextMuted);
            profileHint.Dock = DockStyle.Fill;
            profileHint.AutoSize = false;
            profileHint.TextAlign = ContentAlignment.MiddleLeft;
            profileHint.Margin = SP(2, 0, 0, 0);
            profileLayout.Controls.Add(_profileCombo, 0, 0);
            profileLayout.Controls.Add(profileButtons, 0, 1);
            profileLayout.Controls.Add(_profileSaveButton, 0, 2);
            profileLayout.Controls.Add(profileHint, 0, 3);
            profile.Controls.Add(profileLayout);
            layout.Controls.Add(profile, 0, 4);
            Label toolsLabel = UiTheme.CreateLabel(
                T("ui.sidebar.tools"), UiTheme.CaptionStrong, UiTheme.TextMuted);
            toolsLabel.Dock = DockStyle.Fill;
            toolsLabel.TextAlign = ContentAlignment.BottomLeft;
            toolsLabel.AutoSize = false;
            toolsLabel.Margin = SP(2, 0, 0, 2);
            layout.Controls.Add(toolsLabel, 0, 6);
            TableLayoutPanel tools = new TableLayoutPanel();
            tools.Dock = DockStyle.Fill;
            tools.ColumnCount = 1;
            tools.RowCount = 4;
            tools.BackColor = UiTheme.Sidebar;
            tools.Padding = new Padding(0);
            tools.Margin = new Padding(0);
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _leftToolsPanel = tools;
            string[] toolKeys = new string[]
            {
                "button.import_share_code.short", "button.export_share_code.short",
                "settings.title", "button.sponsor"
            };
            for (int index = 0; index < toolKeys.Length; index++)
            {
                tools.RowStyles.Add(new RowStyle(SizeType.Absolute, S(31)));
                ActionButton button = new ActionButton();
                button.Text = T(toolKeys[index]);
                button.Style = index == toolKeys.Length - 1
                    ? ActionButtonStyle.WarmAccent : ActionButtonStyle.Ghost;
                button.Font = UiTheme.CaptionStrong;
                button.Dock = DockStyle.Fill;
                button.Margin = SP(0, 2, 0, 2);
                int captured = index;
                button.Click += delegate { SidebarToolClicked(captured); };
                tools.Controls.Add(button, 0, index);
            }
            layout.Controls.Add(tools, 0, 7);
            sidebar.Controls.Add(layout);
            return sidebar;
        }

        /// <summary>创建左栏紧凑按钮。</summary>
        /// <param name="text">按钮文本。</param>
        /// <returns>已配置按钮。</returns>
        private ActionButton SmallSidebarButton(string text)
        {
            ActionButton button = new ActionButton();
            button.Text = text;
            button.Style = ActionButtonStyle.Secondary;
            button.Font = UiTheme.UiFont(8.0f, FontStyle.Bold);
            button.Dock = DockStyle.Fill;
            button.Margin = SP(1, 1, 1, 1);
            return button;
        }

        /// <summary>构造中栏：安装/元信息卡片与当前模块滚动区。</summary>
        /// <returns>中栏面板。</returns>
        private Control BuildCenter()
        {
            Panel center = new Panel();
            center.Dock = DockStyle.Fill;
            center.BackColor = UiTheme.Canvas;
            center.Padding = SP(16, 12, 14, 12);
            center.Margin = new Padding(0);
            _centerLayout = new TableLayoutPanel();
            _centerLayout.Dock = DockStyle.Fill;
            _centerLayout.ColumnCount = 1;
            _centerLayout.RowCount = 2;
            _centerLayout.BackColor = UiTheme.Canvas;
            _centerLayout.Padding = new Padding(0);
            _centerLayout.Margin = new Padding(0);
            _centerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _centerLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(58)));
            _centerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Control install = BuildInstallCapsule();
            install.Dock = DockStyle.Fill;
            install.Margin = SP(0, 0, 0, 10);
            _centerLayout.Controls.Add(install, 0, 0);
            _moduleScroll = new Panel();
            _moduleScroll.Dock = DockStyle.Fill;
            _moduleScroll.BackColor = UiTheme.Canvas;
            _moduleScroll.AutoScroll = true;
            _moduleScroll.Margin = new Padding(0);
            _moduleScroll.Padding = new Padding(0);
            _moduleScroll.Resize += delegate { ResizeModuleCards(); };
            _moduleFlow = new FlowLayoutPanel();
            _moduleFlow.AutoSize = false;
            _moduleFlow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _moduleFlow.Dock = DockStyle.Top;
            _moduleFlow.FlowDirection = FlowDirection.TopDown;
            _moduleFlow.WrapContents = false;
            _moduleFlow.BackColor = UiTheme.Canvas;
            _moduleFlow.Margin = new Padding(0);
            _moduleFlow.Padding = new Padding(0);
            _moduleFlow.AutoScroll = false;
            _moduleScroll.Controls.Add(_moduleFlow);
            _centerLayout.Controls.Add(_moduleScroll, 0, 1);
            center.Controls.Add(_centerLayout);
            return center;
        }

        /// <summary>构造可折叠的单行安装与输出路径胶囊。</summary>
        /// <returns>安装胶囊控件。</returns>
        private Control BuildInstallCapsule()
        {
            RoundedPanel card = new RoundedPanel();
            card.FillColor = UiTheme.Card;
            card.BorderColor = UiTheme.Border;
            card.Radius = S(12);
            card.Margin = new Padding(0);
            card.Padding = new Padding(0);
            TableLayoutPanel outer = new TableLayoutPanel();
            outer.Dock = DockStyle.Fill;
            outer.ColumnCount = 1;
            outer.RowCount = 2;
            outer.BackColor = UiTheme.Card;
            outer.Padding = new Padding(0);
            outer.Margin = new Padding(0);
            outer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            outer.RowStyles.Add(new RowStyle(SizeType.Absolute, S(52)));
            outer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            TableLayoutPanel header = new TableLayoutPanel();
            header.Dock = DockStyle.Fill;
            header.ColumnCount = 3;
            header.RowCount = 1;
            header.BackColor = UiTheme.Card;
            header.Margin = new Padding(0);
            header.Padding = new Padding(0);
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(128)));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(124)));
            _installModeBadge = new StatusBadge();
            _installModeBadge.Dock = DockStyle.Fill;
            _installModeBadge.Margin = SP(12, 13, 6, 13);
            _installModeBadge.Style = BadgeStyle.Info;
            _installModeBadge.Text = T("install.bar.mode_game_mods");
            header.Controls.Add(_installModeBadge, 0, 0);
            _outputPathLabel = UiTheme.CreateLabel(
                string.Empty, UiTheme.MonoSmall, UiTheme.Primary);
            _outputPathLabel.AutoSize = false;
            _outputPathLabel.Dock = DockStyle.Fill;
            _outputPathLabel.TextAlign = ContentAlignment.MiddleLeft;
            _outputPathLabel.AutoEllipsis = true;
            _outputPathLabel.Margin = SP(2, 0, 8, 0);
            header.Controls.Add(_outputPathLabel, 1, 0);
            _installExpandButton = new ActionButton();
            _installExpandButton.Text = T("install.bar.expand");
            _installExpandButton.Style = ActionButtonStyle.Secondary;
            _installExpandButton.Font = UiTheme.CaptionStrong;
            _installExpandButton.Dock = DockStyle.Fill;
            _installExpandButton.Margin = SP(0, 9, 12, 9);
            _installExpandButton.Click += delegate
            {
                SetInstallCardExpanded(!_installCardExpanded);
            };
            header.Controls.Add(_installExpandButton, 2, 0);
            outer.Controls.Add(header, 0, 0);
            _installDetails = new Panel();
            _installDetails.Dock = DockStyle.Fill;
            _installDetails.BackColor = UiTheme.Card;
            _installDetails.Margin = new Padding(0);
            _installDetails.Visible = false;
            TableLayoutPanel grid = NewGrid(_installDetails, 1, 4);
            grid.RowStyles.Clear();
            grid.Padding = SP(14, 2, 14, 10);
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(38)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(20)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(126)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(40)));
            _installSegment = new SegmentedControl();
            _installSegment.Dock = DockStyle.Fill;
            _installSegment.Margin = SP(0, 0, 0, 2);
            _installSegment.Font = UiTheme.UiFont(8.75f, FontStyle.Bold);
            _installSegment.Items = new string[]
            {
                T("install_mode.game_mods"), T("install_mode.custom_output")
            };
            _installSegment.SelectedIndex = _config.Meta.InstallToGameMods ? 0 : 1;
            _installSegment.SelectedIndexChanged += delegate
            {
                if (_suppressEvents || _installSegment.SelectedIndex < 0)
                {
                    return;
                }
                ApplyInstallMode(_installSegment.SelectedIndex == 0);
                PersistSettings();
            };
            grid.Controls.Add(_installSegment, 0, 0);
            _installHint = UiTheme.CreateLabel(
                T(_config.Meta.InstallToGameMods
                    ? "install_mode.game_mods.hint" : "install_mode.custom_output.hint"),
                UiTheme.Caption, UiTheme.TextMuted);
            _installHint.Dock = DockStyle.Fill;
            _installHint.AutoSize = false;
            _installHint.AutoEllipsis = true;
            _installHint.TextAlign = ContentAlignment.MiddleLeft;
            _installHint.Margin = SP(2, 0, 0, 0);
            grid.Controls.Add(_installHint, 0, 1);
            grid.Controls.Add(BuildMetaGrid(), 0, 2);
            TableLayoutPanel outputRow = new TableLayoutPanel();
            outputRow.Dock = DockStyle.Fill;
            outputRow.ColumnCount = 3;
            outputRow.RowCount = 1;
            outputRow.BackColor = UiTheme.Card;
            outputRow.Margin = new Padding(0);
            outputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(108)));
            outputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            outputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(74)));
            Label outputLabel = UiTheme.CreateLabel(
                T("label.output_dir"), UiTheme.Body, UiTheme.TextMuted);
            outputLabel.AutoSize = false;
            outputLabel.Dock = DockStyle.Fill;
            outputLabel.TextAlign = ContentAlignment.MiddleLeft;
            outputLabel.Margin = new Padding(0);
            _outputDirBox = UiTheme.CreateTextBox(_config.Meta.OutputDir);
            _outputDirBox.Dock = DockStyle.Fill;
            _outputDirBox.Margin = SP(0, 4, 4, 4);
            _outputDirBox.TextChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                _config.Meta.OutputDir = _outputDirBox.Text;
                InvalidatePreflight();
                UpdateOutputPreview();
                UpdateSummary();
            };
            _outputBrowseButton = new ActionButton();
            _outputBrowseButton.Text = T("common.browse");
            _outputBrowseButton.Style = ActionButtonStyle.Secondary;
            _outputBrowseButton.Font = UiTheme.Caption;
            _outputBrowseButton.Dock = DockStyle.Fill;
            _outputBrowseButton.Margin = SP(0, 4, 0, 4);
            _outputBrowseButton.Click += delegate { BrowseOutputDirectory(); };
            outputRow.Controls.Add(outputLabel, 0, 0);
            outputRow.Controls.Add(_outputDirBox, 1, 0);
            outputRow.Controls.Add(_outputBrowseButton, 2, 0);
            grid.Controls.Add(outputRow, 0, 3);
            outer.Controls.Add(_installDetails, 0, 1);
            card.Controls.Add(outer);
            return card;
        }

        /// <summary>展开或折叠安装胶囊，保持配置与输入不变。</summary>
        /// <param name="expanded">是否展开。</param>
        private void SetInstallCardExpanded(bool expanded)
        {
            _installCardExpanded = expanded;
            if (_installDetails != null)
            {
                _installDetails.Visible = expanded;
            }
            if (_installExpandButton != null)
            {
                _installExpandButton.Text = T(expanded
                    ? "install.bar.collapse" : "install.bar.expand");
            }
            if (_centerLayout != null && _centerLayout.RowStyles.Count > 0)
            {
                _centerLayout.RowStyles[0].Height = S(expanded ? 306 : 58);
                _centerLayout.PerformLayout();
            }
        }

        /// <summary>构造 Mod 名称、显示名与多行描述元信息网格。</summary>
        /// <returns>元信息网格。</returns>
        private Control BuildMetaGrid()
        {
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 4;
            grid.RowCount = 2;
            grid.BackColor = UiTheme.Card;
            grid.Margin = new Padding(0);
            grid.Padding = new Padding(0);
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(92)));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(96)));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(34)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(88)));
            Label modLabel = FieldLabel(T("label.mod_name"));
            _modNameBox = UiTheme.CreateTextBox(_config.Meta.ModName);
            _modNameBox.Dock = DockStyle.Fill;
            _modNameBox.Margin = SP(0, 3, 8, 3);
            _modNameBox.TextChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                _config.Meta.ModName = _modNameBox.Text;
                InvalidatePreflight();
                UpdateOutputPreview();
                UpdateSummary();
            };
            Label displayLabel = FieldLabel(T("label.display_name"));
            _displayNameBox = UiTheme.CreateTextBox(_config.Meta.DisplayName);
            _displayNameBox.Dock = DockStyle.Fill;
            _displayNameBox.Margin = SP(0, 3, 0, 3);
            _displayNameBox.TextChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                _config.Meta.DisplayName = _displayNameBox.Text;
            };
            grid.Controls.Add(modLabel, 0, 0);
            grid.Controls.Add(_modNameBox, 1, 0);
            grid.Controls.Add(displayLabel, 2, 0);
            grid.Controls.Add(_displayNameBox, 3, 0);
            Label descriptionLabel = FieldLabel(T("label.description"));
            descriptionLabel.Margin = new Padding(0, 0, 0, 0);
            grid.Controls.Add(descriptionLabel, 0, 1);
            _descriptionBox = UiTheme.CreateTextBox(_config.Meta.Description);
            _descriptionBox.Dock = DockStyle.Fill;
            _descriptionBox.Multiline = true;
            _descriptionBox.AcceptsReturn = true;
            _descriptionBox.WordWrap = true;
            _descriptionBox.ScrollBars = ScrollBars.Vertical;
            _descriptionBox.Margin = SP(0, 3, 0, 6);
            _descriptionBox.TextChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                _config.Meta.Description = _descriptionBox.Text;
            };
            grid.SetColumnSpan(_descriptionBox, 3);
            grid.Controls.Add(_descriptionBox, 1, 1);
            return grid;
        }

        /// <summary>构造统一左对齐的表单字段标签。</summary>
        /// <param name="text">标签文本。</param>
        /// <returns>字段标签。</returns>
        private static Label FieldLabel(string text)
        {
            Label label = UiTheme.CreateLabel(text, UiTheme.Body, UiTheme.TextMuted);
            label.AutoSize = false;
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Margin = new Padding(0);
            return label;
        }

        /// <summary>构造右栏：摘要、冲突体检、操作、日志与状态栏。</summary>
        /// <returns>右栏面板。</returns>
        private Control BuildRightColumn()
        {
            Panel right = new Panel();
            right.Dock = DockStyle.Fill;
            right.BackColor = UiTheme.Canvas;
            right.Padding = SP(0, 12, 8, 12);
            right.Margin = new Padding(0);
            _rightColumnPanel = right;
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 5;
            layout.BackColor = UiTheme.Canvas;
            layout.Padding = new Padding(0);
            layout.Margin = new Padding(0);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(222)));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(188)));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(140)));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(36)));
            SurfaceCard summary = BuildSummaryCard();
            summary.Dock = DockStyle.Fill;
            summary.Margin = SP(0, 0, 0, 8);
            layout.Controls.Add(summary, 0, 0);
            SurfaceCard conflict = BuildConflictCard();
            conflict.Dock = DockStyle.Fill;
            conflict.Margin = SP(0, 0, 0, 8);
            layout.Controls.Add(conflict, 0, 1);
            layout.Controls.Add(BuildActionPanel(), 0, 2);
            SurfaceCard logCard = BuildLogCard();
            logCard.Dock = DockStyle.Fill;
            logCard.Margin = SP(0, 0, 0, 8);
            layout.Controls.Add(logCard, 0, 3);
            layout.Controls.Add(BuildStatusBar(), 0, 4);
            right.Controls.Add(layout);
            return right;
        }

        /// <summary>构造实时构建预演摘要卡片。</summary>
        /// <returns>摘要卡片。</returns>
        private SurfaceCard BuildSummaryCard()
        {
            SurfaceCard card = new SurfaceCard();
            card.Title = T("ui.summary.title");
            card.Hint = T("ui.summary.hint");
            TableLayoutPanel grid = NewGrid(card.Content, 2, 5);
            grid.RowStyles.Clear();
            grid.ColumnStyles.Clear();
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(74)));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(22)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(22)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(42)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(22)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(22)));
            _summaryMode = AddSummaryRow(grid, 0, T("ui.summary.mode"));
            _summaryModules = AddSummaryRow(grid, 1, T("ui.summary.modules"));
            _summaryPath = AddSummaryRow(grid, 2, T("ui.summary.path"));
            _summaryPath.AutoEllipsis = true;
            _summaryPath.TextAlign = ContentAlignment.MiddleLeft;
            _summaryFiles = AddSummaryRow(grid, 3, T("ui.summary.files"));
            _summaryHash = AddSummaryRow(grid, 4, T("ui.summary.hash"));
            _summaryHash.Font = UiTheme.MonoCaption;
            return card;
        }

        /// <summary>向摘要网格添加标签与值，并返回值标签。</summary>
        /// <param name="grid">目标网格。</param>
        /// <param name="row">行索引。</param>
        /// <param name="caption">标签文本。</param>
        /// <returns>值标签。</returns>
        private static Label AddSummaryRow(TableLayoutPanel grid, int row, string caption)
        {
            Label label = UiTheme.CreateLabel(caption, UiTheme.Caption, UiTheme.TextMuted);
            label.AutoSize = false;
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Margin = new Padding(0);
            Label value = UiTheme.CreateLabel(string.Empty, UiTheme.CaptionStrong, UiTheme.Text);
            value.AutoSize = false;
            value.Dock = DockStyle.Fill;
            value.TextAlign = ContentAlignment.MiddleLeft;
            value.AutoEllipsis = true;
            value.Margin = new Padding(0);
            grid.Controls.Add(label, 0, row);
            grid.Controls.Add(value, 1, row);
            return value;
        }

        /// <summary>构造跨 Mod 冲突体检卡片。</summary>
        /// <returns>冲突卡片。</returns>
        private SurfaceCard BuildConflictCard()
        {
            SurfaceCard card = new SurfaceCard();
            card.Title = T("ui.conflict.title");
            card.Hint = T("ui.conflict.hint");
            TableLayoutPanel grid = NewGrid(card.Content, 2, 3);
            grid.RowStyles.Clear();
            grid.ColumnStyles.Clear();
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(122)));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(28)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(20)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(60)));
            _conflictBadge = new StatusBadge();
            _conflictBadge.Text = T("ui.conflict.not_scanned");
            _conflictBadge.Style = BadgeStyle.Neutral;
            _conflictBadge.Dock = DockStyle.Fill;
            _conflictBadge.Margin = SP(0, 1, 6, 1);
            grid.Controls.Add(_conflictBadge, 0, 0);
            _conflictText = UiTheme.CreateLabel(
                T("ui.conflict.idle"), UiTheme.Caption, UiTheme.TextMuted);
            _conflictText.AutoSize = false;
            _conflictText.Dock = DockStyle.Fill;
            _conflictText.TextAlign = ContentAlignment.MiddleLeft;
            _conflictText.AutoEllipsis = true;
            _conflictText.Margin = new Padding(0);
            grid.Controls.Add(_conflictText, 1, 0);
            _conflictSources = UiTheme.CreateLabel(
                T("ui.conflict.sources_idle"), UiTheme.Caption, UiTheme.TextMuted);
            _conflictSources.AutoSize = false;
            _conflictSources.Dock = DockStyle.Fill;
            _conflictSources.TextAlign = ContentAlignment.MiddleLeft;
            _conflictSources.AutoEllipsis = true;
            _conflictSources.Margin = new Padding(0);
            grid.SetColumnSpan(_conflictSources, 2);
            grid.Controls.Add(_conflictSources, 0, 1);
            _conflictList = UiTheme.CreateLabel(
                T("ui.conflict.none_yet"), UiTheme.Caption, UiTheme.TextMuted);
            _conflictList.AutoSize = false;
            _conflictList.Dock = DockStyle.Fill;
            _conflictList.TextAlign = ContentAlignment.TopLeft;
            _conflictList.Margin = SP(0, 2, 0, 0);
            grid.SetColumnSpan(_conflictList, 2);
            grid.Controls.Add(_conflictList, 0, 2);
            return card;
        }

        /// <summary>构造扫描预检、生成安装与安全清理三连主操作按钮。</summary>
        /// <returns>按钮面板。</returns>
        private Control BuildActionPanel()
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.ColumnCount = 1;
            panel.RowCount = 3;
            panel.BackColor = UiTheme.Canvas;
            panel.Padding = new Padding(0);
            panel.Margin = SP(0, 0, 0, 8);
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, S(40)));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, S(44)));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, S(40)));
            _scanButton = new ActionButton();
            _scanButton.Text = T("button.scan_preflight");
            _scanButton.Style = ActionButtonStyle.Secondary;
            _scanButton.Dock = DockStyle.Fill;
            _scanButton.Margin = SP(0, 0, 0, 6);
            _scanButton.Click += delegate { StartScan(); };
            _mainButton = new ActionButton();
            _mainButton.Text = T(MainActionKey);
            _mainButton.Style = ActionButtonStyle.Primary;
            _mainButton.Font = UiTheme.UiFont(10.5f, FontStyle.Bold);
            _mainButton.Dock = DockStyle.Fill;
            _mainButton.Margin = SP(0, 0, 0, 6);
            _mainButton.Click += delegate { StartGenerate(); };
            _cleanupButton = new ActionButton();
            _cleanupButton.Text = T("button.cleanup.short");
            _cleanupButton.Style = ActionButtonStyle.Warning;
            _cleanupButton.Font = UiTheme.UiFont(9.0f, FontStyle.Bold);
            _cleanupButton.Dock = DockStyle.Fill;
            _cleanupButton.Margin = new Padding(0);
            _cleanupButton.Click += delegate { ShowCleanupDialog(); };
            panel.Controls.Add(_scanButton, 0, 0);
            panel.Controls.Add(_mainButton, 0, 1);
            panel.Controls.Add(_cleanupButton, 0, 2);
            return panel;
        }

        /// <summary>构造运行日志卡片，标题行右侧带复制与清空按钮。</summary>
        /// <returns>日志卡片。</returns>
        private SurfaceCard BuildLogCard()
        {
            SurfaceCard card = new SurfaceCard();
            card.Title = T("ui.log.title");
            card.Hint = T("ui.log.hint");
            card.HintBelowHeader = true;
            FlowLayoutPanel actions = card.HeaderActions;
            actions.Margin = new Padding(0);
            ActionButton copy = new ActionButton();
            copy.Text = T("log.copy");
            copy.Style = ActionButtonStyle.Ghost;
            copy.Font = UiTheme.CaptionStrong;
            copy.Width = S(78);
            copy.Height = S(24);
            copy.Margin = SP(0, 0, 4, 0);
            copy.Click += CopyLogClicked;
            ActionButton clear = new ActionButton();
            clear.Text = T("log.clear");
            clear.Style = ActionButtonStyle.Ghost;
            clear.Font = UiTheme.CaptionStrong;
            clear.Width = S(78);
            clear.Height = S(24);
            clear.Margin = new Padding(0);
            clear.Click += ClearLogClicked;
            actions.Controls.Add(copy);
            actions.Controls.Add(clear);
            _logBox = new RichTextBox();
            _logBox.Dock = DockStyle.Fill;
            _logBox.BackColor = UiTheme.Card;
            _logBox.ForeColor = UiTheme.Text;
            _logBox.BorderStyle = BorderStyle.None;
            _logBox.Font = UiTheme.MonoLog;
            _logBox.ReadOnly = true;
            _logBox.WordWrap = true;
            _logBox.ScrollBars = RichTextBoxScrollBars.Vertical;
            _logBox.DetectUrls = false;
            _logBox.HideSelection = false;
            _logBox.Margin = new Padding(0);
            _logBox.ShortcutsEnabled = true;
            card.Content.Controls.Add(_logBox);
            return card;
        }

        /// <summary>构造右栏底部状态栏。</summary>
        /// <returns>状态栏面板。</returns>
        private Control BuildStatusBar()
        {
            Panel status = new Panel();
            status.Dock = DockStyle.Fill;
            status.BackColor = UiTheme.Card;
            status.Margin = new Padding(0);
            status.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(UiTheme.Border, 1.0f))
                {
                    e.Graphics.DrawLine(pen, 0, 0, status.Width, 0);
                }
            };
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 3;
            grid.RowCount = 1;
            grid.BackColor = UiTheme.Card;
            grid.Padding = SP(10, 0, 10, 0);
            grid.Margin = new Padding(0);
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(16)));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(118)));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Panel dotHost = new Panel();
            dotHost.Dock = DockStyle.Fill;
            dotHost.BackColor = UiTheme.Card;
            dotHost.Margin = new Padding(0);
            _statusDot = new Panel();
            _statusDot.Size = new Size(S(7), S(7));
            _statusDot.BackColor = UiTheme.Primary;
            _statusDot.Location = new Point(S(2), S(15));
            dotHost.Controls.Add(_statusDot);
            grid.Controls.Add(dotHost, 0, 0);
            _statusLabel = UiTheme.CreateLabel(
                _statusMessage, UiTheme.Caption, UiTheme.TextMuted);
            _statusLabel.AutoSize = false;
            _statusLabel.Dock = DockStyle.Fill;
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            _statusLabel.AutoEllipsis = true;
            _statusLabel.Margin = new Padding(0);
            grid.Controls.Add(_statusLabel, 1, 0);
            Label protection = UiTheme.CreateLabel(
                T("ui.statusbar.protection"), UiTheme.Caption, UiTheme.TextMuted);
            protection.AutoSize = false;
            protection.Dock = DockStyle.Fill;
            protection.TextAlign = ContentAlignment.MiddleRight;
            protection.Margin = new Padding(0);
            grid.Controls.Add(protection, 2, 0);
            status.Controls.Add(grid);
            return status;
        }

        /// <summary>创建 Dock Fill 的固定行高网格。</summary>
        /// <param name="parent">内容宿主。</param>
        /// <param name="columns">列数。</param>
        /// <param name="rows">行数。</param>
        /// <returns>已挂载的网格。</returns>
        private TableLayoutPanel NewGrid(Control parent, int columns, int rows)
        {
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = columns;
            grid.RowCount = rows;
            grid.BackColor = UiTheme.Card;
            grid.Margin = new Padding(0);
            grid.Padding = new Padding(0);
            for (int index = 0; index < columns; index++)
            {
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
            }
            for (int index = 0; index < rows; index++)
            {
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(30)));
            }
            parent.Controls.Add(grid);
            return grid;
        }

        /// <summary>把当前选中模块的全部参数卡片重建到中栏滚动区。</summary>
        private void RebuildModuleContent()
        {
            if (_moduleFlow == null)
            {
                return;
            }
            bool previous = _suppressEvents;
            _suppressEvents = true;
            _moduleFlow.SuspendLayout();
            try
            {
                List<Control> old = new List<Control>();
                for (int index = 0; index < _moduleFlow.Controls.Count; index++)
                {
                    old.Add(_moduleFlow.Controls[index]);
                }
                _moduleFlow.Controls.Clear();
                for (int index = 0; index < old.Count; index++)
                {
                    old[index].Dispose();
                }
                _hazeSlider = null;
                _grassDensitySlider = null;
                _m5Grid = null;
                _m5ToggleGrid = null;
                _m1Grid = null;
                _m1Cards.Clear();
                _m1TwoColumn = false;
                _moduleChangeBadge = null;
                _moduleResetButton = null;
                _diagScroll = null;
                _diagList = null;
                _diagSource = null;
                _diagMeta = null;
                _diagStatusBadge = null;
                _diagHighBadge = null;
                _diagMediumBadge = null;
                _diagGoodBadge = null;
                _moduleFlow.Controls.Add(BuildModuleHeader());
                if (string.Equals(_activeModule, "M1", StringComparison.Ordinal))
                {
                    BuildModuleOne();
                }
                else if (string.Equals(_activeModule, "M2", StringComparison.Ordinal))
                {
                    BuildModuleTwo();
                }
                else if (string.Equals(_activeModule, "M3", StringComparison.Ordinal))
                {
                    BuildModuleThree();
                }
                else if (string.Equals(_activeModule, "M4", StringComparison.Ordinal))
                {
                    BuildModuleFour();
                }
                else if (string.Equals(_activeModule, "M5", StringComparison.Ordinal))
                {
                    BuildModuleFive();
                }
                else if (string.Equals(_activeModule, "M6", StringComparison.Ordinal))
                {
                    BuildModuleSix();
                }
                else
                {
                    BuildModuleSeven();
                }
            }
            finally
            {
                _moduleFlow.ResumeLayout(true);
                ResizeModuleCards();
                _suppressEvents = previous;
            }
        }

        /// <summary>构造当前模块标题、改动计数徽章与“重置本模块”按钮。</summary>
        /// <returns>标题面板。</returns>
        private Control BuildModuleHeader()
        {
            Panel panel = new Panel();
            panel.Width = ModuleContentWidth();
            panel.Height = S(64);
            panel.BackColor = UiTheme.Canvas;
            panel.Margin = SP(0, 0, 0, 8);
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 3;
            grid.RowCount = 1;
            grid.BackColor = UiTheme.Canvas;
            grid.Padding = new Padding(0);
            grid.Margin = new Padding(0);
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(128)));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(132)));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            TableLayoutPanel caption = new TableLayoutPanel();
            caption.Dock = DockStyle.Fill;
            caption.ColumnCount = 1;
            caption.RowCount = 2;
            caption.BackColor = UiTheme.Canvas;
            caption.Margin = new Padding(0);
            caption.Padding = new Padding(0);
            caption.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            caption.RowStyles.Add(new RowStyle(SizeType.Absolute, S(36)));
            caption.RowStyles.Add(new RowStyle(SizeType.Absolute, S(22)));
            Label title = UiTheme.CreateLabel(
                T("module." + _activeModule + ".name"), UiTheme.PageTitle, UiTheme.Text);
            title.Dock = DockStyle.Fill;
            title.AutoSize = false;
            title.TextAlign = ContentAlignment.MiddleLeft;
            title.AutoEllipsis = true;
            title.Margin = new Padding(0);
            Label subtitle = UiTheme.CreateLabel(
                T("ui.module.desc." + _activeModule), UiTheme.Caption, UiTheme.TextMuted);
            subtitle.Dock = DockStyle.Fill;
            subtitle.AutoSize = false;
            subtitle.TextAlign = ContentAlignment.MiddleLeft;
            subtitle.AutoEllipsis = true;
            subtitle.Margin = SP(1, 0, 0, 0);
            caption.Controls.Add(title, 0, 0);
            caption.Controls.Add(subtitle, 0, 1);
            grid.Controls.Add(caption, 0, 0);
            if (!string.Equals(_activeModule, "M7", StringComparison.Ordinal))
            {
                _moduleChangeBadge = new StatusBadge();
                _moduleChangeBadge.Dock = DockStyle.Fill;
                _moduleChangeBadge.Margin = SP(0, 13, 6, 13);
                _moduleChangeBadge.Style = BadgeStyle.Info;
                _moduleChangeBadge.ShowDot = false;
                grid.Controls.Add(_moduleChangeBadge, 1, 0);
                _moduleResetButton = new ActionButton();
                _moduleResetButton.Text = T("module.reset");
                _moduleResetButton.Style = ActionButtonStyle.Secondary;
                _moduleResetButton.Font = UiTheme.CaptionStrong;
                _moduleResetButton.Dock = DockStyle.Fill;
                _moduleResetButton.Margin = SP(0, 12, 0, 12);
                _moduleResetButton.Click += delegate { ResetActiveModule(true); };
                grid.Controls.Add(_moduleResetButton, 2, 0);
            }
            panel.Controls.Add(grid);
            if (_moduleChangeBadge != null)
            {
                int count = GetModuleModifiedCount(_activeModule);
                _moduleChangeBadge.Text = count > 0
                    ? string.Format(T("module.changed_count"), count)
                    : T("module.unchanged");
                _moduleChangeBadge.Visible = true;
                _moduleChangeBadge.Style = count > 0
                    ? BadgeStyle.Info : BadgeStyle.Neutral;
                if (_moduleResetButton != null)
                {
                    _moduleResetButton.Enabled = count > 0;
                }
            }
            return panel;
        }

        /// <summary>创建当前模块内的标准卡片，并绑定可选启用开关。</summary>
        /// <param name="titleKey">标题本地化键。</param>
        /// <param name="hintKey">说明本地化键。</param>
        /// <param name="height">固定高度。</param>
        /// <param name="showEnable">是否显示启用开关。</param>
        /// <param name="enabled">启用状态。</param>
        /// <param name="setter">启用状态写回委托。</param>
        /// <returns>已加入滚动区的卡片。</returns>
        private SurfaceCard CreateModuleCard(
            string titleKey, string hintKey, int height,
            bool showEnable, bool enabled, Action<bool> setter)
        {
            SurfaceCard card = new SurfaceCard();
            card.Title = T(titleKey);
            card.Hint = T(hintKey);
            card.Width = ModuleContentWidth();
            card.ApplyDpiScale(_dpiScale);
            // 标题栏按真实字体实测可能高于 96 DPI 基线，且 ApplyHeaderPadding 还会
            // 追加 S(4) 内容安全缝隙；两者之和必须精准补回卡片高度，
            // 确保 M1-M7 全部模块卡片的内容区高度不受标题栏放大影响。
            int extraHeader = Math.Max(
                0, card.Padding.Top - S(SurfaceCard.HeaderHeight));
            card.Height = S(height) + extraHeader;
            card.Margin = SP(0, 0, 0, 12);
            card.ShowEnableSwitch = showEnable;
            card.EnableChecked = enabled;
            if (showEnable)
            {
                card.EnableSwitch.CheckedChanged += delegate
                {
                    if (_suppressEvents)
                    {
                        return;
                    }
                    if (setter != null)
                    {
                        setter(card.EnableSwitch.Checked);
                    }
                    OnModuleConfigChanged();
                };
            }
            _moduleFlow.Controls.Add(card);
            return card;
        }

        /// <summary>构造两列开关网格。</summary>
        /// <param name="rows">行数。</param>
        /// <param name="rowHeights">各行绝对高度。</param>
        /// <returns>开关网格。</returns>
        private TableLayoutPanel NewToggleGrid(int rows, int[] rowHeights)
        {
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.RowCount = rows;
            grid.BackColor = UiTheme.Card;
            grid.Margin = new Padding(0);
            grid.Padding = new Padding(0);
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            for (int index = 0; index < rows; index++)
            {
                grid.RowStyles.Add(new RowStyle(
                    SizeType.Absolute,
                    S(index < rowHeights.Length ? rowHeights[index] : 32)));
            }
            return grid;
        }

        /// <summary>向开关网格添加带标签的深军绿开关。</summary>
        /// <param name="grid">目标网格。</param>
        /// <param name="row">行索引。</param>
        /// <param name="column">列索引。</param>
        /// <param name="label">标签。</param>
        /// <param name="value">初始值。</param>
        /// <param name="setter">值写回委托。</param>
        private void AddToggleCell(
            TableLayoutPanel grid, int row, int column,
            string label, bool value, Action<bool> setter)
        {
            Panel cell = new Panel();
            cell.Dock = DockStyle.Fill;
            cell.BackColor = UiTheme.Card;
            cell.Margin = new Padding(0);
            TableLayoutPanel inner = new TableLayoutPanel();
            inner.Dock = DockStyle.Fill;
            inner.ColumnCount = 2;
            inner.RowCount = 1;
            inner.BackColor = UiTheme.Card;
            inner.Margin = new Padding(0);
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(48)));
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ToggleSwitch toggle = new ToggleSwitch();
            toggle.Checked = value;
            toggle.AccessibleName = label;
            toggle.Dock = DockStyle.None;
            toggle.Anchor = AnchorStyles.Left;
            toggle.Margin = SP(0, 4, 0, 0);
            Label text = UiTheme.CreateLabel(label, UiTheme.Caption, UiTheme.Text);
            text.AutoSize = false;
            text.Dock = DockStyle.Fill;
            text.TextAlign = ContentAlignment.MiddleLeft;
            text.Margin = SP(0, 0, 4, 0);
            text.AutoEllipsis = true;
            toggle.CheckedChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                setter(toggle.Checked);
                OnModuleConfigChanged();
            };
            inner.Controls.Add(toggle, 0, 0);
            inner.Controls.Add(text, 1, 0);
            cell.Controls.Add(inner);
            grid.Controls.Add(cell, column, row);
        }

        /// <summary>构造 M1：雾、水面、后处理与天气粒子。</summary>
        private void BuildModuleOne()
        {
            EnvConfig env = _config.Env;
            SurfaceCard hazeCard = CreateModuleCard(
                "ui.m1.haze_ocean.title", "ui.m1.haze_ocean.hint", 254,
                true, env.Enabled, delegate(bool value) { env.Enabled = value; });
            TableLayoutPanel hazeGrid = NewGrid(hazeCard.Content, 1, 6);
            hazeGrid.RowStyles.Clear();
            hazeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(20)));
            hazeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(34)));
            hazeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(54)));
            hazeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(20)));
            hazeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(34)));
            hazeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(26)));
            hazeGrid.Controls.Add(
                SectionLabel(T("label.haze_mode")), 0, 0);
            SegmentedControl hazeMode = new SegmentedControl();
            hazeMode.Dock = DockStyle.Fill;
            hazeMode.Margin = SP(0, 0, 0, 2);
            hazeMode.Items = new string[]
            {
                T("haze.vanilla"), T("haze.push"), T("haze.disable")
            };
            hazeMode.SelectedIndex = HazeModeIndex(env.HazeMode);
            hazeGrid.Controls.Add(hazeMode, 0, 1);
            _hazeSlider = new PrecisionSliderRow();
            _hazeSlider.Caption = T("label.haze_push_ratio");
            _hazeSlider.Minimum = 0.0;
            _hazeSlider.Maximum = 0.98;
            _hazeSlider.Step = 0.01;
            _hazeSlider.DecimalPlaces = 2;
            _hazeSlider.DisplayScale = 100.0;
            _hazeSlider.DisplayDecimals = 0;
            _hazeSlider.Suffix = "%";
            _hazeSlider.Dock = DockStyle.Fill;
            _hazeSlider.Margin = new Padding(0);
            _hazeSlider.SetValueSilently(env.HazePushRatio);
            _hazeSlider.Enabled = string.Equals(env.HazeMode, "push", StringComparison.Ordinal);
            _hazeSlider.ValueChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                env.HazePushRatio = _hazeSlider.Value;
                OnModuleConfigChanged();
            };
            hazeGrid.Controls.Add(_hazeSlider, 0, 2);
            hazeMode.SelectedIndexChanged += delegate
            {
                if (_suppressEvents || hazeMode.SelectedIndex < 0)
                {
                    return;
                }
                env.HazeMode = HazeModeValue(hazeMode.SelectedIndex);
                _hazeSlider.Enabled = string.Equals(
                    env.HazeMode, "push", StringComparison.Ordinal);
                OnModuleConfigChanged();
            };
            hazeGrid.Controls.Add(
                SectionLabel(T("label.ocean_mode")), 0, 3);
            SegmentedControl ocean = new SegmentedControl();
            ocean.Dock = DockStyle.Fill;
            ocean.Margin = SP(0, 0, 0, 2);
            ocean.Items = new string[]
            {
                T("ocean.vanilla"), T("ocean.light"), T("ocean.calm")
            };
            ocean.SelectedIndex = OceanModeIndex(env.OceanMode);
            ocean.SelectedIndexChanged += delegate
            {
                if (_suppressEvents || ocean.SelectedIndex < 0)
                {
                    return;
                }
                env.OceanMode = OceanModeValue(ocean.SelectedIndex);
                OnModuleConfigChanged();
            };
            hazeGrid.Controls.Add(ocean, 0, 4);
            Label hazeHint = UiTheme.CreateLabel(
                T("ui.m1.haze.slider_hint"), UiTheme.Caption, UiTheme.TextMuted);
            hazeHint.AutoSize = false;
            hazeHint.Dock = DockStyle.Fill;
            hazeHint.TextAlign = ContentAlignment.MiddleLeft;
            hazeHint.AutoEllipsis = true;
            hazeHint.Margin = new Padding(0);
            hazeGrid.Controls.Add(hazeHint, 0, 5);

            SurfaceCard post = CreateModuleCard(
                "ui.m1.post", "ui.m1.post.hint", 188, false, true, null);
            TableLayoutPanel postGrid = NewToggleGrid(4, new int[] { 32, 32, 32, 24 });
            AddToggleCell(postGrid, 0, 0, T("post.dof"), env.DisableDof,
                delegate(bool value) { env.DisableDof = value; });
            AddToggleCell(postGrid, 0, 1, T("post.light_scattering"), env.DisableLightScattering,
                delegate(bool value) { env.DisableLightScattering = value; });
            AddToggleCell(postGrid, 1, 0, T("post.glow"), env.DisableGlow,
                delegate(bool value) { env.DisableGlow = value; });
            AddToggleCell(postGrid, 1, 1, T("post.lens_dirt"), env.DisableLensDirt,
                delegate(bool value) { env.DisableLensDirt = value; });
            AddToggleCell(postGrid, 2, 0, T("post.screen_brightening"),
                env.DisableScreenBrightening,
                delegate(bool value) { env.DisableScreenBrightening = value; });
            AddToggleCell(postGrid, 2, 1, T("post.color_shading"), env.DisableColorShading,
                delegate(bool value) { env.DisableColorShading = value; });
            Label postHint = UiTheme.CreateLabel(
                T("ui.m1.keep_sound"), UiTheme.Caption, UiTheme.TextMuted);
            postHint.AutoSize = false;
            postHint.Dock = DockStyle.Fill;
            postHint.TextAlign = ContentAlignment.MiddleLeft;
            postHint.Margin = new Padding(0);
            postGrid.SetColumnSpan(postHint, 2);
            postGrid.Controls.Add(postHint, 0, 3);
            post.Content.Controls.Add(postGrid);

            SurfaceCard weather = CreateModuleCard(
                "ui.m1.weather", "ui.m1.weather.hint", 192, false, true, null);
            TableLayoutPanel weatherGrid = NewToggleGrid(
                4, new int[] { 32, 32, 32, 28 });
            AddToggleCell(weatherGrid, 0, 0, T("label.disable_rain_fx"),
                env.DisableRainFx, delegate(bool value) { env.DisableRainFx = value; });
            AddToggleCell(weatherGrid, 0, 1, T("label.disable_snow_fx"),
                env.DisableSnowFx, delegate(bool value) { env.DisableSnowFx = value; });
            AddToggleCell(weatherGrid, 1, 0, T("label.disable_wind"),
                env.DisableWind, delegate(bool value) { env.DisableWind = value; });
            AddToggleCell(weatherGrid, 1, 1, T("label.disable_rim_light"),
                env.DisableRimLight, delegate(bool value) { env.DisableRimLight = value; });
            AddToggleCell(weatherGrid, 2, 0, T("label.include_west_wip"),
                env.IncludeWestWip, delegate(bool value) { env.IncludeWestWip = value; });
            Label weatherHint = UiTheme.CreateLabel(
                T("ui.m1.weather.note"), UiTheme.Caption, UiTheme.TextMuted);
            weatherHint.AutoSize = false;
            weatherHint.Dock = DockStyle.Fill;
            weatherHint.TextAlign = ContentAlignment.MiddleLeft;
            weatherHint.Margin = new Padding(0);
            weatherGrid.SetColumnSpan(weatherHint, 2);
            weatherGrid.Controls.Add(weatherHint, 0, 3);
            weather.Content.Controls.Add(weatherGrid);

            // UI 方案 5：宽窗口把三张卡片排成两列，窄窗口或高 DPI 自动回退单列。
            _m1Cards.Clear();
            _m1Cards.Add(hazeCard);
            _m1Cards.Add(post);
            _m1Cards.Add(weather);
            _moduleFlow.Controls.Remove(hazeCard);
            _moduleFlow.Controls.Remove(post);
            _moduleFlow.Controls.Remove(weather);
            _m1Grid = new TableLayoutPanel();
            _m1Grid.BackColor = UiTheme.Canvas;
            _m1Grid.Padding = new Padding(0);
            _m1Grid.Margin = new Padding(0);
            _m1Grid.Width = ModuleContentWidth();
            _m1Grid.Height = S(60);
            _moduleFlow.Controls.Add(_m1Grid);
            LayoutModuleOne(ModuleContentWidth());
        }

        /// <summary>按可用宽度重排 M1 卡片：宽屏双列、窄屏单列。</summary>
        /// <param name="width">主区可用宽度。</param>
        private void LayoutModuleOne(int width)
        {
            if (_m1Grid == null || _m1Cards.Count == 0)
            {
                return;
            }
            bool twoColumn = width >= UiTheme.Scale(740, _dpiScale);
            if (_m1TwoColumn == twoColumn
                && _m1Grid.Controls.Count == _m1Cards.Count
                && _m1Grid.Width == width)
            {
                return;
            }
            _m1TwoColumn = twoColumn;
            _m1Grid.SuspendLayout();
            try
            {
                _m1Grid.Controls.Clear();
                _m1Grid.ColumnStyles.Clear();
                _m1Grid.RowStyles.Clear();
                _m1Grid.ColumnCount = twoColumn ? 2 : 1;
                _m1Grid.RowCount = twoColumn ? 2 : 3;
                if (twoColumn)
                {
                    _m1Grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                    _m1Grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                    _m1Grid.RowStyles.Add(new RowStyle(
                        SizeType.Absolute, _m1Cards[0].Height + S(10)));
                    _m1Grid.RowStyles.Add(new RowStyle(
                        SizeType.Absolute, _m1Cards[2].Height + S(10)));
                }
                else
                {
                    _m1Grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                    for (int index = 0; index < _m1Cards.Count; index++)
                    {
                        _m1Grid.RowStyles.Add(new RowStyle(
                            SizeType.Absolute, _m1Cards[index].Height + S(10)));
                    }
                }
                for (int index = 0; index < _m1Cards.Count; index++)
                {
                    SurfaceCard card = _m1Cards[index];
                    card.Dock = DockStyle.Fill;
                    int column = twoColumn ? index % 2 : 0;
                    int row = twoColumn ? index / 2 : index;
                    card.Margin = SP(twoColumn && column == 1 ? 5 : 0, 0,
                        twoColumn && column == 0 ? 5 : 0, 10);
                    _m1Grid.Controls.Add(card, column, row);
                }
                int height = 0;
                for (int index = 0; index < _m1Grid.RowStyles.Count; index++)
                {
                    height += (int)_m1Grid.RowStyles[index].Height;
                }
                _m1Grid.Width = width;
                _m1Grid.Height = Math.Max(1, height);
            }
            finally
            {
                _m1Grid.ResumeLayout(true);
            }
        }

        /// <summary>构造 M2：实体组上限、即时移除与 mine 硬锁徽章。</summary>
        private void BuildModuleTwo()
        {
            EntityManagerConfig entity = _config.EntityManager;
            SurfaceCard card = CreateModuleCard(
                "ui.m2.card_title", "ui.m2.hint", 538,
                true, entity.Enabled, delegate(bool value) { entity.Enabled = value; });
            TableLayoutPanel grid = NewGrid(card.Content, 3, 15);
            grid.RowStyles.Clear();
            grid.ColumnStyles.Clear();
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            for (int row = 0; row < 15; row++)
            {
                int height = row == 0 ? 30 : (row < 12 ? 32 : (row == 12 ? 32 : 34));
                if (row == 13)
                {
                    height = 34;
                }
                if (row == 14)
                {
                    height = 22;
                }
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(height)));
            }
            TableLayoutPanel badgeRow = new TableLayoutPanel();
            badgeRow.Dock = DockStyle.Fill;
            badgeRow.ColumnCount = 2;
            badgeRow.RowCount = 1;
            badgeRow.BackColor = UiTheme.Card;
            badgeRow.Margin = new Padding(0);
            badgeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(164)));
            badgeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _mineBadge = new StatusBadge();
            _mineBadge.Text = T("ui.m2.mine_lock");
            _mineBadge.Style = BadgeStyle.Warning;
            _mineBadge.Dock = DockStyle.Fill;
            _mineBadge.Margin = SP(0, 1, 8, 1);
            Label mineHint = UiTheme.CreateLabel(
                T("ui.m2.mine_hint"), UiTheme.Caption, UiTheme.TextMuted);
            mineHint.AutoSize = false;
            mineHint.Dock = DockStyle.Fill;
            mineHint.TextAlign = ContentAlignment.MiddleLeft;
            mineHint.AutoEllipsis = true;
            mineHint.Margin = new Padding(0);
            badgeRow.Controls.Add(_mineBadge, 0, 0);
            badgeRow.Controls.Add(mineHint, 1, 0);
            grid.SetColumnSpan(badgeRow, 3);
            grid.Controls.Add(badgeRow, 0, 0);
            grid.Controls.Add(TableHeaderLabel(T("ui.m2.group_col")), 0, 1);
            grid.Controls.Add(TableHeaderLabel(T("ui.m2.mp_col")), 1, 1);
            grid.Controls.Add(TableHeaderLabel(T("ui.m2.sp_col")), 2, 1);
            AddEntityPairRow(grid, 2, T("entity.dead"), entity.DeadMp, entity.DeadSp,
                delegate(int mp, int sp) { entity.DeadMp = mp; entity.DeadSp = sp; });
            AddEntityPairRow(grid, 3, T("entity.broken"), entity.BrokenMp, entity.BrokenSp,
                delegate(int mp, int sp) { entity.BrokenMp = mp; entity.BrokenSp = sp; });
            AddEntityPairRow(grid, 4, T("entity.piece"), entity.PieceMp, entity.PieceSp,
                delegate(int mp, int sp) { entity.PieceMp = mp; entity.PieceSp = sp; });
            AddEntityPairRow(grid, 5, T("entity.piece_large"),
                entity.PieceLargeMp, entity.PieceLargeSp,
                delegate(int mp, int sp) { entity.PieceLargeMp = mp; entity.PieceLargeSp = sp; });
            AddEntityPairRow(grid, 6, T("entity.piece_medium"),
                entity.PieceMediumMp, entity.PieceMediumSp,
                delegate(int mp, int sp)
                {
                    entity.PieceMediumMp = mp;
                    entity.PieceMediumSp = sp;
                });
            AddEntityPairRow(grid, 7, T("entity.piece_small"),
                entity.PieceSmallMp, entity.PieceSmallSp,
                delegate(int mp, int sp)
                {
                    entity.PieceSmallMp = mp;
                    entity.PieceSmallSp = sp;
                });
            AddEntityPairRow(grid, 8, T("entity.stuff"), entity.StuffMp, entity.StuffSp,
                delegate(int mp, int sp) { entity.StuffMp = mp; entity.StuffSp = sp; });
            AddEntityPairRow(grid, 9, T("entity.equip"), entity.EquipMp, entity.EquipSp,
                delegate(int mp, int sp) { entity.EquipMp = mp; entity.EquipSp = sp; });
            AddEntityPairRow(grid, 10, T("entity.shellhole"),
                entity.ShellholeMp, entity.ShellholeSp,
                delegate(int mp, int sp) { entity.ShellholeMp = mp; entity.ShellholeSp = sp; });
            AddSingleEntityRow(grid, 11, T("label.shell_auto"), entity.ShellAuto,
                delegate(int value) { entity.ShellAuto = value; });
            AddSingleEntityRow(grid, 12, T("label.shell"), entity.Shell,
                delegate(int value) { entity.Shell = value; });
            TableLayoutPanel instant = new TableLayoutPanel();
            instant.Dock = DockStyle.Fill;
            instant.ColumnCount = 2;
            instant.RowCount = 1;
            instant.BackColor = UiTheme.Card;
            instant.Margin = new Padding(0);
            instant.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(48)));
            instant.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ToggleSwitch instantToggle = new ToggleSwitch();
            instantToggle.Checked = entity.InstantRemoveSmallAndShells;
            instantToggle.Anchor = AnchorStyles.Left;
            instantToggle.Margin = SP(0, 4, 0, 0);
            Label instantLabel = UiTheme.CreateLabel(
                T("label.instant_remove"), UiTheme.Body, UiTheme.Text);
            instantLabel.AutoSize = false;
            instantLabel.Dock = DockStyle.Fill;
            instantLabel.TextAlign = ContentAlignment.MiddleLeft;
            instantLabel.Margin = new Padding(0);
            instantToggle.CheckedChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                entity.InstantRemoveSmallAndShells = instantToggle.Checked;
                OnModuleConfigChanged();
            };
            instant.Controls.Add(instantToggle, 0, 0);
            instant.Controls.Add(instantLabel, 1, 0);
            grid.SetColumnSpan(instant, 3);
            grid.Controls.Add(instant, 0, 13);
            Label note = UiTheme.CreateLabel(
                T("ui.m2.shell_hint"), UiTheme.Caption, UiTheme.TextMuted);
            note.AutoSize = false;
            note.Dock = DockStyle.Fill;
            note.TextAlign = ContentAlignment.MiddleLeft;
            note.Margin = new Padding(0);
            grid.SetColumnSpan(note, 3);
            grid.Controls.Add(note, 0, 14);
        }

        /// <summary>向 M2 网格添加一对多人/单人上限数字框。</summary>
        /// <param name="grid">目标网格。</param>
        /// <param name="row">行索引。</param>
        /// <param name="label">实体组名称。</param>
        /// <param name="mp">多人上限初值。</param>
        /// <param name="sp">单人上限初值。</param>
        /// <param name="setter">写回委托。</param>
        private void AddEntityPairRow(
            TableLayoutPanel grid, int row, string label, int mp, int sp,
            Action<int, int> setter)
        {
            Label name = UiTheme.CreateLabel(label, UiTheme.Body, UiTheme.Text);
            name.AutoSize = false;
            name.Dock = DockStyle.Fill;
            name.TextAlign = ContentAlignment.MiddleLeft;
            name.AutoEllipsis = true;
            name.Margin = new Padding(0);
            NumericUpDown mpBox = CreateLimitBox(mp);
            NumericUpDown spBox = CreateLimitBox(sp);
            mpBox.ValueChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                setter((int)mpBox.Value, (int)spBox.Value);
                OnModuleConfigChanged();
            };
            spBox.ValueChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                setter((int)mpBox.Value, (int)spBox.Value);
                OnModuleConfigChanged();
            };
            grid.Controls.Add(name, 0, row);
            grid.Controls.Add(mpBox, 1, row);
            grid.Controls.Add(spBox, 2, row);
        }

        /// <summary>向 M2 网格添加只使用一个裸 limit 的实体行。</summary>
        /// <param name="grid">目标网格。</param>
        /// <param name="row">行索引。</param>
        /// <param name="label">实体组名称。</param>
        /// <param name="value">初始上限。</param>
        /// <param name="setter">写回委托。</param>
        private void AddSingleEntityRow(
            TableLayoutPanel grid, int row, string label, int value, Action<int> setter)
        {
            Label name = UiTheme.CreateLabel(label, UiTheme.Body, UiTheme.Text);
            name.AutoSize = false;
            name.Dock = DockStyle.Fill;
            name.TextAlign = ContentAlignment.MiddleLeft;
            name.Margin = new Padding(0);
            NumericUpDown box = CreateLimitBox(value);
            box.ValueChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                setter((int)box.Value);
                OnModuleConfigChanged();
            };
            Label dash = UiTheme.CreateLabel(
                T("ui.m2.single_limit"), UiTheme.Caption, UiTheme.TextMuted);
            dash.AutoSize = false;
            dash.Dock = DockStyle.Fill;
            dash.TextAlign = ContentAlignment.MiddleCenter;
            dash.Margin = new Padding(0);
            grid.Controls.Add(name, 0, row);
            grid.Controls.Add(box, 1, row);
            grid.Controls.Add(dash, 2, row);
        }

        /// <summary>创建 1..9999 的紧凑整数输入框。</summary>
        /// <param name="value">初值。</param>
        /// <returns>数字输入框。</returns>
        private NumericUpDown CreateLimitBox(int value)
        {
            NumericUpDown box = new NumericUpDown();
            box.Minimum = 1;
            box.Maximum = 9999;
            box.Value = Math.Max(1, Math.Min(9999, value));
            box.Increment = 1;
            box.ThousandsSeparator = true;
            UiTheme.StyleNumericUpDown(box);
            box.Dock = DockStyle.Fill;
            box.Margin = SP(3, 2, 3, 2);
            return box;
        }

        /// <summary>构造 M3：六类白名单植被删除概率与延迟模式。</summary>
        private void BuildModuleThree()
        {
            VegetationConfig vegetation = _config.Vegetation;
            SurfaceCard card = CreateModuleCard(
                "ui.m3.card_title", "ui.m3.hint", 466,
                true, vegetation.Enabled, delegate(bool value) { vegetation.Enabled = value; });
            TableLayoutPanel grid = NewGrid(card.Content, 2, 9);
            grid.RowStyles.Clear();
            grid.ColumnStyles.Clear();
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int row = 0; row < 6; row++)
            {
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(54)));
            }
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(20)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(34)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(22)));
            AddProbabilitySlider(grid, 0, T("vegetation.tree"),
                vegetation.TreeDeleteProb,
                delegate(double value) { vegetation.TreeDeleteProb = value; });
            AddProbabilitySlider(grid, 1, T("vegetation.bush"),
                vegetation.BushDeleteProb,
                delegate(double value) { vegetation.BushDeleteProb = value; });
            AddProbabilitySlider(grid, 2, T("vegetation.mossy_rock2d"),
                vegetation.MossyRock2dProb,
                delegate(double value) { vegetation.MossyRock2dProb = value; });
            AddProbabilitySlider(grid, 3, T("vegetation.mossy_rock2e"),
                vegetation.MossyRock2eProb,
                delegate(double value) { vegetation.MossyRock2eProb = value; });
            AddProbabilitySlider(grid, 4, T("vegetation.rocks_small"),
                vegetation.RocksSmallProb,
                delegate(double value) { vegetation.RocksSmallProb = value; });
            AddProbabilitySlider(grid, 5, T("vegetation.rocks_small_spread"),
                vegetation.RocksSmallSpreadProb,
                delegate(double value) { vegetation.RocksSmallSpreadProb = value; });
            Label delayLabel = SectionLabel(T("label.delay_mode"));
            grid.SetColumnSpan(delayLabel, 2);
            grid.Controls.Add(delayLabel, 0, 6);
            SegmentedControl delay = new SegmentedControl();
            delay.Dock = DockStyle.Fill;
            delay.Margin = SP(0, 0, 0, 2);
            delay.Items = new string[]
            {
                T("delay.staggered"), T("delay.fixed_v3")
            };
            delay.SelectedIndex = string.Equals(
                vegetation.DelayMode, "fixed_v3", StringComparison.Ordinal) ? 1 : 0;
            delay.SelectedIndexChanged += delegate
            {
                if (_suppressEvents || delay.SelectedIndex < 0)
                {
                    return;
                }
                vegetation.DelayMode = delay.SelectedIndex == 1 ? "fixed_v3" : "staggered";
                OnModuleConfigChanged();
            };
            grid.SetColumnSpan(delay, 2);
            grid.Controls.Add(delay, 0, 7);
            Label hint = UiTheme.CreateLabel(
                T("ui.m3.prob_hint"), UiTheme.Caption, UiTheme.TextMuted);
            hint.AutoSize = false;
            hint.Dock = DockStyle.Fill;
            hint.TextAlign = ContentAlignment.MiddleLeft;
            hint.Margin = new Padding(0);
            grid.SetColumnSpan(hint, 2);
            grid.Controls.Add(hint, 0, 8);
        }

        /// <summary>添加 0..99% 精确删除概率滑块，真实值保持为 0..0.99。</summary>
        /// <param name="grid">目标网格。</param>
        /// <param name="row">行索引。</param>
        /// <param name="label">名称。</param>
        /// <param name="value">真实概率。</param>
        /// <param name="setter">写回委托。</param>
        private void AddProbabilitySlider(
            TableLayoutPanel grid, int row, string label,
            double value, Action<double> setter)
        {
            PrecisionSliderRow slider = new PrecisionSliderRow();
            slider.Caption = label + " · " + T("ui.m3.prob_suffix");
            slider.Minimum = 0.0;
            slider.Maximum = 0.99;
            slider.Step = 0.01;
            slider.DecimalPlaces = 2;
            slider.DisplayScale = 100.0;
            slider.DisplayDecimals = 0;
            slider.Suffix = "%";
            slider.Dock = DockStyle.Fill;
            slider.Margin = new Padding(0);
            slider.SetValueSilently(value);
            slider.ValueChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                setter(slider.Value);
                OnModuleConfigChanged();
            };
            grid.SetColumnSpan(slider, 2);
            grid.Controls.Add(slider, 0, row);
        }

        /// <summary>构造 M4：草地距离与密度精确比例。</summary>
        private void BuildModuleFour()
        {
            GrassConfig grass = _config.Grass;
            SurfaceCard card = CreateModuleCard(
                "ui.m4.card_title", "ui.m4.hint", 200,
                true, grass.Enabled, delegate(bool value) { grass.Enabled = value; });
            TableLayoutPanel grid = NewGrid(card.Content, 1, 3);
            grid.RowStyles.Clear();
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(54)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(54)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(24)));
            PrecisionSliderRow distance = new PrecisionSliderRow();
            distance.Caption = T("label.grass_distance");
            distance.Minimum = 0.0;
            distance.Maximum = 3500.0;
            distance.Step = 100.0;
            distance.DecimalPlaces = 0;
            distance.DisplayScale = 1.0;
            distance.DisplayDecimals = 0;
            distance.Suffix = " m";
            distance.Dock = DockStyle.Fill;
            distance.Margin = new Padding(0);
            distance.SetValueSilently(grass.GrassDistance);
            distance.ValueChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                grass.GrassDistance = (int)Math.Round(distance.Value);
                OnModuleConfigChanged();
            };
            grid.Controls.Add(distance, 0, 0);
            _grassDensitySlider = new PrecisionSliderRow();
            _grassDensitySlider.Caption = T("label.density_scale");
            _grassDensitySlider.Minimum = 0.01;
            _grassDensitySlider.Maximum = 1.0;
            _grassDensitySlider.Step = 0.01;
            _grassDensitySlider.DecimalPlaces = 2;
            _grassDensitySlider.DisplayScale = 100.0;
            _grassDensitySlider.DisplayDecimals = 0;
            _grassDensitySlider.Suffix = "%";
            _grassDensitySlider.Dock = DockStyle.Fill;
            _grassDensitySlider.Margin = new Padding(0);
            _grassDensitySlider.SetValueSilently(grass.DensityScale);
            _grassDensitySlider.ValueChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                grass.DensityScale = _grassDensitySlider.Value;
                OnModuleConfigChanged();
            };
            grid.Controls.Add(_grassDensitySlider, 0, 1);
            Label hint = UiTheme.CreateLabel(
                T("ui.m4.note"), UiTheme.Caption, UiTheme.TextMuted);
            hint.AutoSize = false;
            hint.Dock = DockStyle.Fill;
            hint.TextAlign = ContentAlignment.MiddleLeft;
            hint.Margin = new Padding(0);
            grid.Controls.Add(hint, 0, 2);
        }

        /// <summary>构造 M5：安全装饰 LOD 缩放、材质剥离与 14 类硬锁展示。</summary>
        private void BuildModuleFive()
        {
            LodConfig lod = _config.Lod;
            SurfaceCard card = CreateModuleCard(
                "ui.m5.card_title", "ui.m5.hint", 250,
                true, lod.Enabled, delegate(bool value) { lod.Enabled = value; });
            // 删除原先只占位、不承载控件的空行，卡片高度同步收紧。
            TableLayoutPanel grid = NewGrid(card.Content, 2, 5);
            _m5Grid = grid;
            grid.RowStyles.Clear();
            grid.ColumnStyles.Clear();
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(30)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(54)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(32)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(44)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(22)));
            _lodBadge = new StatusBadge();
            _lodBadge.Text = T("ui.m5.lock_badge");
            _lodBadge.Style = BadgeStyle.Warning;
            _lodBadge.Dock = DockStyle.Fill;
            _lodBadge.Margin = SP(0, 1, 6, 1);
            grid.Controls.Add(_lodBadge, 0, 0);
            Label lockHint = UiTheme.CreateLabel(
                T("ui.m5.lock_hint"), UiTheme.Caption, UiTheme.TextMuted);
            lockHint.AutoSize = false;
            lockHint.Dock = DockStyle.Fill;
            lockHint.TextAlign = ContentAlignment.MiddleLeft;
            lockHint.AutoEllipsis = true;
            lockHint.Margin = new Padding(0);
            grid.Controls.Add(lockHint, 1, 0);
            PrecisionSliderRow scale = new PrecisionSliderRow();
            scale.Caption = T("label.decor_distance_scale");
            scale.Minimum = 0.25;
            scale.Maximum = 1.0;
            scale.Step = 0.01;
            scale.DecimalPlaces = 2;
            scale.DisplayScale = 100.0;
            scale.DisplayDecimals = 0;
            scale.Suffix = "%";
            scale.Dock = DockStyle.Fill;
            scale.Margin = new Padding(0);
            scale.SetValueSilently(lod.DecorDistanceScale);
            scale.ValueChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                lod.DecorDistanceScale = scale.Value;
                OnModuleConfigChanged();
            };
            grid.SetColumnSpan(scale, 2);
            grid.Controls.Add(scale, 0, 1);
            // 两个开关合并为单行 2 列，消除原第 2 行的无用空白。
            TableLayoutPanel toggles = NewToggleGrid(1, new int[] { 32 });
            _m5ToggleGrid = toggles;
            AddToggleCell(toggles, 0, 0, T("label.strip_bump_parallax"),
                lod.StripDecorBumpParallax,
                delegate(bool value) { lod.StripDecorBumpParallax = value; });
            AddToggleCell(toggles, 0, 1, T("label.strip_cast_shadow"),
                lod.StripDecorCastShadow,
                delegate(bool value) { lod.StripDecorCastShadow = value; });
            grid.SetColumnSpan(toggles, 2);
            grid.Controls.Add(toggles, 0, 2);
            Label locked = UiTheme.CreateLabel(
                string.Join(" · ", LodConfig.LockedCombatLodClasses),
                UiTheme.Caption, UiTheme.TextMuted);
            locked.AutoSize = false;
            locked.Dock = DockStyle.Fill;
            locked.TextAlign = ContentAlignment.TopLeft;
            locked.Margin = new Padding(0);
            grid.SetColumnSpan(locked, 2);
            grid.Controls.Add(locked, 0, 3);
            Label note = UiTheme.CreateLabel(
                T("ui.m5.lock_note"), UiTheme.Caption, UiTheme.TextMuted);
            note.AutoSize = false;
            note.Dock = DockStyle.Fill;
            note.TextAlign = ContentAlignment.MiddleLeft;
            note.Margin = new Padding(0);
            grid.SetColumnSpan(note, 2);
            grid.Controls.Add(note, 0, 4);
        }

        /// <summary>构造 M6：履带印数量与留存秒数。</summary>
        private void BuildModuleSix()
        {
            FxManagerConfig fx = _config.FxManager;
            SurfaceCard card = CreateModuleCard(
                "ui.m6.card_title", "ui.m6.hint", 200,
                true, fx.Enabled, delegate(bool value) { fx.Enabled = value; });
            TableLayoutPanel grid = NewGrid(card.Content, 1, 3);
            grid.RowStyles.Clear();
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(54)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(54)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(24)));
            PrecisionSliderRow count = new PrecisionSliderRow();
            count.Caption = T("label.track_count");
            count.Minimum = 20.0;
            count.Maximum = 1000.0;
            count.Step = 1.0;
            count.DecimalPlaces = 0;
            count.DisplayScale = 1.0;
            count.DisplayDecimals = 0;
            count.Suffix = " " + T("ui.unit.items");
            count.Dock = DockStyle.Fill;
            count.Margin = new Padding(0);
            count.SetValueSilently(fx.TrackCountLimit);
            count.ValueChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                fx.TrackCountLimit = (int)Math.Round(count.Value);
                OnModuleConfigChanged();
            };
            grid.Controls.Add(count, 0, 0);
            PrecisionSliderRow time = new PrecisionSliderRow();
            time.Caption = T("label.track_time");
            time.Minimum = 3.0;
            time.Maximum = 30.0;
            time.Step = 1.0;
            time.DecimalPlaces = 0;
            time.DisplayScale = 1.0;
            time.DisplayDecimals = 0;
            time.Suffix = " " + T("ui.unit.seconds");
            time.Dock = DockStyle.Fill;
            time.Margin = new Padding(0);
            time.SetValueSilently(fx.TrackTimeLimit);
            time.ValueChanged += delegate
            {
                if (_suppressEvents)
                {
                    return;
                }
                fx.TrackTimeLimit = (int)Math.Round(time.Value);
                OnModuleConfigChanged();
            };
            grid.Controls.Add(time, 0, 1);
            Label hint = UiTheme.CreateLabel(
                T("ui.m6.note"), UiTheme.Caption, UiTheme.TextMuted);
            hint.AutoSize = false;
            hint.Dock = DockStyle.Fill;
            hint.TextAlign = ContentAlignment.MiddleLeft;
            hint.Margin = new Padding(0);
            grid.Controls.Add(hint, 0, 2);
        }

        /// <summary>构造 M7：高危红线说明与本机 options.set 只读画质体检。</summary>
        private void BuildModuleSeven()
        {
            SurfaceCard card = CreateModuleCard(
                "ui.m7.card_title", "ui.m7.hint", 246, false, true, null);
            card.AccentColor = UiTheme.Danger;
            TableLayoutPanel grid = NewGrid(card.Content, 1, 4);
            grid.RowStyles.Clear();
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(32)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(72)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(54)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(30)));
            StatusBadge badge = new StatusBadge();
            badge.Text = T("ui.m7.badge");
            badge.Style = BadgeStyle.Danger;
            badge.Width = S(300);
            badge.Dock = DockStyle.Left;
            badge.Margin = SP(0, 1, 0, 1);
            grid.Controls.Add(badge, 0, 0);
            Label body = UiTheme.CreateWrappedLabel(
                T("ui.m7.body"), UiTheme.Body, UiTheme.Text, 420);
            body.AutoSize = false;
            body.Dock = DockStyle.Fill;
            body.TextAlign = ContentAlignment.TopLeft;
            body.Margin = new Padding(0);
            grid.Controls.Add(body, 0, 1);
            Label rule = UiTheme.CreateWrappedLabel(
                T("ui.m7.rule"), UiTheme.BodyStrong, UiTheme.Danger, 420);
            rule.AutoSize = false;
            rule.Dock = DockStyle.Fill;
            rule.TextAlign = ContentAlignment.TopLeft;
            rule.Margin = new Padding(0);
            grid.Controls.Add(rule, 0, 2);
            Label note = UiTheme.CreateLabel(
                T("ui.m7.readonly"), UiTheme.Caption, UiTheme.TextMuted);
            note.AutoSize = false;
            note.Dock = DockStyle.Fill;
            note.TextAlign = ContentAlignment.MiddleLeft;
            note.Margin = new Padding(0);
            grid.Controls.Add(note, 0, 3);

            SurfaceCard diag = CreateModuleCard(
                "diag.title", "diag.subtitle", 438, false, true, null);
            diag.AccentColor = UiTheme.Copper;
            TableLayoutPanel dg = NewGrid(diag.Content, 1, 4);
            dg.RowStyles.Clear();
            dg.RowStyles.Add(new RowStyle(SizeType.Absolute, S(38)));
            dg.RowStyles.Add(new RowStyle(SizeType.Absolute, S(30)));
            dg.RowStyles.Add(new RowStyle(SizeType.Absolute, S(34)));
            dg.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            TableLayoutPanel head = new TableLayoutPanel();
            head.Dock = DockStyle.Fill;
            head.ColumnCount = 4;
            head.RowCount = 1;
            head.BackColor = UiTheme.Card;
            head.Margin = new Padding(0);
            head.Padding = new Padding(0);
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(140)));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(108)));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(182)));
            _diagStatusBadge = new StatusBadge();
            _diagStatusBadge.Text = T("diag.never_checked");
            _diagStatusBadge.Style = BadgeStyle.Neutral;
            _diagStatusBadge.Dock = DockStyle.Fill;
            _diagStatusBadge.Margin = SP(0, 2, 6, 2);
            head.Controls.Add(_diagStatusBadge, 0, 0);
            _diagSource = UiTheme.CreateLabel(
                string.Empty, UiTheme.MonoCaption, UiTheme.TextMuted);
            _diagSource.AutoSize = false;
            _diagSource.Dock = DockStyle.Fill;
            _diagSource.TextAlign = ContentAlignment.MiddleLeft;
            _diagSource.AutoEllipsis = true;
            _diagSource.Margin = SP(0, 0, 6, 0);
            head.Controls.Add(_diagSource, 1, 0);
            ReadOnlyActionButton rescan = new ReadOnlyActionButton();
            rescan.Text = T("diag.rescan");
            rescan.Style = ActionButtonStyle.Secondary;
            rescan.Font = UiTheme.CaptionStrong;
            rescan.Dock = DockStyle.Fill;
            rescan.Margin = SP(0, 3, 6, 3);
            rescan.Click += delegate { RunDiagnostic(null); };
            head.Controls.Add(rescan, 2, 0);
            ReadOnlyActionButton openDir = new ReadOnlyActionButton();
            openDir.Text = T("settings.open_options_readonly");
            openDir.Style = ActionButtonStyle.Ghost;
            openDir.Font = UiTheme.CaptionStrong;
            openDir.Dock = DockStyle.Fill;
            openDir.Margin = SP(0, 3, 0, 3);
            openDir.Click += delegate { OpenOptionsDirectoryReadOnly(); };
            head.Controls.Add(openDir, 3, 0);
            dg.Controls.Add(head, 0, 0);
            _diagMeta = UiTheme.CreateLabel(
                T("diag.never_checked"), UiTheme.Caption, UiTheme.TextMuted);
            _diagMeta.AutoSize = false;
            _diagMeta.Dock = DockStyle.Fill;
            _diagMeta.TextAlign = ContentAlignment.MiddleLeft;
            _diagMeta.AutoEllipsis = true;
            _diagMeta.Margin = new Padding(0);
            dg.Controls.Add(_diagMeta, 0, 1);
            FlowLayoutPanel counts = new FlowLayoutPanel();
            counts.Dock = DockStyle.Fill;
            counts.FlowDirection = FlowDirection.LeftToRight;
            counts.WrapContents = false;
            counts.BackColor = UiTheme.Card;
            counts.Margin = new Padding(0);
            counts.Padding = new Padding(0);
            _diagHighBadge = new StatusBadge();
            _diagHighBadge.Text = T("diag.summary.high") + " 0";
            _diagHighBadge.Style = BadgeStyle.Danger;
            _diagHighBadge.AutoSize = false;
            _diagHighBadge.SetBounds(0, S(2), S(132), S(26));
            _diagHighBadge.Margin = SP(0, 2, 6, 2);
            _diagMediumBadge = new StatusBadge();
            _diagMediumBadge.Text = T("diag.summary.medium") + " 0";
            _diagMediumBadge.Style = BadgeStyle.Warning;
            _diagMediumBadge.AutoSize = false;
            _diagMediumBadge.SetBounds(0, S(2), S(120), S(26));
            _diagMediumBadge.Margin = SP(0, 2, 6, 2);
            _diagGoodBadge = new StatusBadge();
            _diagGoodBadge.Text = T("diag.summary.good") + " 0";
            _diagGoodBadge.Style = BadgeStyle.Success;
            _diagGoodBadge.AutoSize = false;
            _diagGoodBadge.SetBounds(0, S(2), S(120), S(26));
            _diagGoodBadge.Margin = SP(0, 2, 0, 2);
            counts.Controls.Add(_diagHighBadge);
            counts.Controls.Add(_diagMediumBadge);
            counts.Controls.Add(_diagGoodBadge);
            dg.Controls.Add(counts, 0, 2);
            _diagScroll = new Panel();
            _diagScroll.Dock = DockStyle.Fill;
            _diagScroll.BackColor = UiTheme.Card;
            _diagScroll.AutoScroll = true;
            _diagScroll.Margin = new Padding(0);
            _diagScroll.Padding = new Padding(0);
            _diagList = new FlowLayoutPanel();
            _diagList.Dock = DockStyle.Top;
            _diagList.FlowDirection = FlowDirection.TopDown;
            _diagList.WrapContents = false;
            _diagList.AutoSize = true;
            _diagList.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _diagList.BackColor = UiTheme.Card;
            _diagList.Margin = new Padding(0);
            _diagList.Padding = new Padding(0);
            _diagScroll.Controls.Add(_diagList);
            _diagScroll.Resize += delegate { ResizeDiagnosticRows(); };
            dg.Controls.Add(_diagScroll, 0, 3);
            RefreshDiagnosticUi();
        }

        /// <summary>执行只读 options.set 体检并刷新 M7 卡片。</summary>
        /// <param name="path">options.set、profiles 目录或空字符串。</param>
        private void RunDiagnostic(string path)
        {
            OptionsDiagnosticReport report;
            try
            {
                if (string.IsNullOrEmpty(path))
                {
                    report = OptionsDiagnostic.ScanDefault();
                }
                else if (Directory.Exists(path))
                {
                    report = OptionsDiagnostic.ScanProfilesDirectory(path);
                }
                else
                {
                    report = OptionsDiagnostic.ScanFile(path);
                }
            }
            catch (Exception ex)
            {
                report = new OptionsDiagnosticReport();
                report.ErrorMessage = ex.Message;
            }
            _lastDiagnosticReport = report;
            RefreshDiagnosticUi();
            AddLog(T("diag.title") + " · "
                + (report.Found ? T("diag.found") : T("diag.not_found")));
        }

        /// <summary>把最近一次体检报告渲染到 M7 只读卡片。</summary>
        private void RefreshDiagnosticUi()
        {
            if (_diagStatusBadge == null)
            {
                return;
            }
            OptionsDiagnosticReport report = _lastDiagnosticReport;
            if (report == null)
            {
                _diagStatusBadge.Text = T("diag.never_checked");
                _diagStatusBadge.Style = BadgeStyle.Neutral;
                try
                {
                    _diagSource.Text = OptionsDiagnostic.DefaultProfilesDirectory();
                }
                catch (Exception)
                {
                    _diagSource.Text = string.Empty;
                }
                _toolTip.SetToolTip(_diagSource, _diagSource.Text);
                _diagMeta.Text = T("diag.subtitle");
                _diagHighBadge.Text = T("diag.summary.high") + " 0";
                _diagMediumBadge.Text = T("diag.summary.medium") + " 0";
                _diagGoodBadge.Text = T("diag.summary.good") + " 0";
                FillDiagnosticList(null);
                return;
            }
            if (report.Found)
            {
                _diagStatusBadge.Text = T("diag.found");
                _diagStatusBadge.Style = BadgeStyle.Success;
            }
            else if (string.IsNullOrEmpty(report.ErrorMessage))
            {
                _diagStatusBadge.Text = T("diag.not_found");
                _diagStatusBadge.Style = BadgeStyle.Neutral;
            }
            else
            {
                _diagStatusBadge.Text = T("diag.error");
                _diagStatusBadge.Style = BadgeStyle.Warning;
            }
            _diagSource.Text = string.IsNullOrEmpty(report.SourcePath)
                ? string.Empty
                : (string.IsNullOrEmpty(report.ProfileName)
                    ? "options.set" : report.ProfileName + " · options.set");
            _toolTip.SetToolTip(_diagSource, report.SourcePath);
            string adapter = string.IsNullOrEmpty(report.Adapter)
                ? T("diag.value_missing") : report.Adapter;
            string resolution = string.IsNullOrEmpty(report.ResolutionText)
                ? T("diag.value_missing") : report.ResolutionText;
            string windowMode = string.IsNullOrEmpty(report.WindowMode)
                ? T("diag.value_missing") : report.WindowMode;
            _diagMeta.Text = T("diag.adapter") + " " + adapter
                + " · " + T("diag.resolution") + " " + resolution
                + " · " + T("diag.window_mode") + " " + windowMode;
            _diagHighBadge.Text = T("diag.summary.high") + " "
                + report.HighCount.ToString(CultureInfo.InvariantCulture);
            _diagMediumBadge.Text = T("diag.summary.medium") + " "
                + report.MediumCount.ToString(CultureInfo.InvariantCulture);
            _diagGoodBadge.Text = T("diag.summary.good") + " "
                + report.GoodCount.ToString(CultureInfo.InvariantCulture);
            FillDiagnosticList(report);
        }

        /// <summary>填充逐项红/黄/绿分级建议列表。</summary>
        /// <param name="report">体检报告；null 表示尚未体检。</param>
        private void FillDiagnosticList(OptionsDiagnosticReport report)
        {
            if (_diagList == null)
            {
                return;
            }
            _diagList.SuspendLayout();
            try
            {
                _diagList.Controls.Clear();
                if (report == null)
                {
                    AddDiagnosticMessage(T("diag.never_checked"));
                }
                else if (!report.Found)
                {
                    AddDiagnosticMessage(string.IsNullOrEmpty(report.ErrorMessage)
                        ? T("diag.not_found.hint") : report.ErrorMessage);
                }
                else if (report.Items.Count == 0)
                {
                    AddDiagnosticMessage(T("diag.no_items"));
                }
                else
                {
                    for (int index = 0; index < report.Items.Count; index++)
                    {
                        AddDiagnosticRow(report.Items[index]);
                    }
                }
            }
            finally
            {
                _diagList.ResumeLayout(true);
            }
            ResizeDiagnosticRows();
        }

        /// <summary>添加一条只读提示文本。</summary>
        /// <param name="text">提示文本。</param>
        private void AddDiagnosticMessage(string text)
        {
            Label label = UiTheme.CreateLabel(
                text, UiTheme.Body, UiTheme.TextMuted);
            label.AutoSize = false;
            label.Width = DiagnosticRowWidth();
            label.Height = S(46);
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Margin = SP(0, 0, 0, 6);
            _diagList.Controls.Add(label);
        }

        /// <summary>添加一条带红/黄/绿圆点的诊断建议行。</summary>
        /// <param name="item">诊断项。</param>
        private void AddDiagnosticRow(OptionsDiagnosticItem item)
        {
            if (item == null)
            {
                return;
            }
            Color color = DiagnosticSeverityColor(item.Severity);
            string severityKey = item.Severity == DiagnosticSeverity.High
                ? "diag.severity.high"
                : (item.Severity == DiagnosticSeverity.Medium
                    ? "diag.severity.medium" : "diag.severity.good");
            string value = string.IsNullOrEmpty(item.CurrentValue)
                ? T("diag.value_missing") : item.CurrentValue;
            RoundedPanel row = new RoundedPanel();
            row.FillColor = UiTheme.CardElevated;
            row.BorderColor = UiTheme.Border;
            row.Radius = S(6);
            row.Width = DiagnosticRowWidth();
            row.Height = S(54);
            row.Margin = SP(0, 0, 0, 6);
            row.Padding = SP(10, 5, 10, 5);
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.RowCount = 2;
            grid.BackColor = Color.Transparent;
            grid.Margin = new Padding(0);
            grid.Padding = new Padding(0);
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(16)));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(22)));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Label dot = UiTheme.CreateLabel("●", UiTheme.CaptionStrong, color);
            dot.AutoSize = false;
            dot.Dock = DockStyle.Fill;
            dot.TextAlign = ContentAlignment.TopCenter;
            dot.Margin = new Padding(0);
            grid.SetRowSpan(dot, 2);
            Label title = UiTheme.CreateLabel(
                T(item.TitleKey) + " · " + T("diag.current") + " " + value
                + " · " + T(severityKey),
                UiTheme.BodyStrong, UiTheme.Text);
            title.AutoSize = false;
            title.Dock = DockStyle.Fill;
            title.TextAlign = ContentAlignment.MiddleLeft;
            title.AutoEllipsis = true;
            title.Margin = new Padding(0);
            Label advice = UiTheme.CreateLabel(
                T(item.AdviceKey), UiTheme.Caption, UiTheme.TextMuted);
            advice.AutoSize = false;
            advice.Dock = DockStyle.Fill;
            advice.TextAlign = ContentAlignment.TopLeft;
            advice.AutoEllipsis = true;
            advice.Margin = new Padding(0);
            grid.Controls.Add(dot, 0, 0);
            grid.Controls.Add(title, 1, 0);
            grid.Controls.Add(advice, 1, 1);
            row.Controls.Add(grid);
            _diagList.Controls.Add(row);
        }

        /// <summary>返回当前诊断列表可用宽度。</summary>
        /// <returns>像素宽度。</returns>
        private int DiagnosticRowWidth()
        {
            int width = _diagScroll == null
                ? S(420)
                : _diagScroll.ClientSize.Width
                    - SystemInformation.VerticalScrollBarWidth - S(4);
            return Math.Max(S(240), width);
        }

        /// <summary>滚动区尺寸变化时同步全部诊断行宽度。</summary>
        private void ResizeDiagnosticRows()
        {
            if (_diagList == null)
            {
                return;
            }
            int width = DiagnosticRowWidth();
            _diagList.Width = width;
            for (int index = 0; index < _diagList.Controls.Count; index++)
            {
                _diagList.Controls[index].Width = width;
            }
            _diagScroll.AutoScrollMinSize = new Size(0, _diagList.Height + S(2));
        }

        /// <summary>按诊断分级返回红/黄/绿语义色。</summary>
        /// <param name="severity">分级。</param>
        /// <returns>显示颜色。</returns>
        private static Color DiagnosticSeverityColor(DiagnosticSeverity severity)
        {
            if (severity == DiagnosticSeverity.High)
            {
                return UiTheme.Danger;
            }
            if (severity == DiagnosticSeverity.Medium)
            {
                return UiTheme.Copper;
            }
            return UiTheme.Success;
        }

        /// <summary>
        /// 只读定位 options.set：在资源管理器中选中文件或打开 profiles 目录，绝不写入。
        /// </summary>
        private void OpenOptionsDirectoryReadOnly()
        {
            try
            {
                string path = _lastDiagnosticReport == null
                    ? string.Empty : _lastDiagnosticReport.SourcePath;
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    ProcessStartInfo select = new ProcessStartInfo();
                    select.FileName = "explorer.exe";
                    select.Arguments = "/select,\"" + path + "\"";
                    select.UseShellExecute = true;
                    Process.Start(select);
                    return;
                }
                string profiles = OptionsDiagnostic.DefaultProfilesDirectory();
                if (Directory.Exists(profiles))
                {
                    ProcessStartInfo open = new ProcessStartInfo();
                    open.FileName = "explorer.exe";
                    open.Arguments = "\"" + profiles + "\"";
                    open.UseShellExecute = true;
                    Process.Start(open);
                }
                else
                {
                    ShowError(T("diag.not_found"), T("diag.not_found.hint"));
                }
            }
            catch (Exception ex)
            {
                ShowError(T("diag.error"), ex.Message);
            }
        }

        /// <summary>创建参数区块的小标题标签。</summary>
        /// <param name="text">标题文本。</param>
        /// <returns>标签。</returns>
        private static Label SectionLabel(string text)
        {
            Label label = UiTheme.CreateLabel(text, UiTheme.CaptionStrong, UiTheme.Text);
            label.AutoSize = false;
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Margin = new Padding(0);
            return label;
        }

        /// <summary>创建 M2 表格列标题标签。</summary>
        /// <param name="text">标题文本。</param>
        /// <returns>列标题。</returns>
        private static Label TableHeaderLabel(string text)
        {
            Label label = UiTheme.CreateLabel(text, UiTheme.CaptionStrong, UiTheme.TextMuted);
            label.AutoSize = false;
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Margin = new Padding(0);
            return label;
        }

        /// <summary>计算当前模块卡片可用宽度。</summary>
        /// <returns>像素宽度。</returns>
        private int ModuleContentWidth()
        {
            if (_moduleScroll == null)
            {
                return S(700);
            }
            int width = _moduleScroll.ClientSize.Width
                - SystemInformation.VerticalScrollBarWidth - S(2);
            return Math.Max(S(420), width);
        }

        /// <summary>把滚动区内全部卡片与标题同步到当前可用宽度。</summary>
        private void ResizeModuleCards()
        {
            if (_moduleFlow == null)
            {
                return;
            }
            int width = ModuleContentWidth();
            _moduleFlow.SuspendLayout();
            _moduleFlow.Width = width;
            if (_m1Grid != null)
            {
                LayoutModuleOne(width);
            }
            int total = S(4);
            for (int index = 0; index < _moduleFlow.Controls.Count; index++)
            {
                Control child = _moduleFlow.Controls[index];
                child.Width = width;
                total += child.Height + child.Margin.Top + child.Margin.Bottom;
            }
            _moduleFlow.Height = Math.Max(1, total);
            _moduleScroll.AutoScrollMinSize = new Size(0, _moduleFlow.Height + S(4));
            _moduleFlow.ResumeLayout(true);
            _moduleFlow.PerformLayout();
        }

        /// <summary>执行预设切换并重建当前模块。</summary>
        /// <param name="name">预设名称。</param>
        /// <param name="writeLog">是否写入日志。</param>
        private void ApplyPresetByName(string name, bool writeLog)
        {
            FrameTuneConfig preset = Presets.GetPreset(name);
            preset.Meta = _config.Meta.Clone();
            _config = preset;
            _selectedPreset = name.Trim().ToLowerInvariant();
            _basePresetName = _selectedPreset;
            InvalidatePreflight();
            SyncPresetSegment();
            RebuildModuleContent();
            UpdateNavStatus();
            UpdateOutputPreview();
            UpdateSummary();
            if (writeLog)
            {
                AddLog(string.Format(
                    T("log.preset_applied"),
                    T("preset." + _selectedPreset)));
            }
        }

        /// <summary>把导入成功的配置整体应用到界面，保留游戏目录与日志。</summary>
        /// <param name="parsed">已严格校验的配置。</param>
        private void ApplyImportedConfig(FrameTuneConfig parsed)
        {
            if (parsed == null)
            {
                throw new ArgumentNullException("parsed");
            }
            ConfigValidator.Validate(parsed);
            _config = parsed.Clone();
            _selectedPreset = null;
            InvalidatePreflight();
            SyncPresetSegment();
            SyncInstallModeUi();
            SyncMetaInputs();
            RebuildModuleContent();
            UpdateNavStatus();
            UpdateOutputPreview();
            UpdateSummary();
            AddLog(T("log.imported"));
            PersistSettings();
        }

        /// <summary>标记参数已偏离预设并清除分段选择。</summary>
        private void MarkPresetCustom()
        {
            _selectedPreset = null;
            SyncPresetSegment();
        }

        /// <summary>把预设分段选择同步到 _selectedPreset。</summary>
        private void SyncPresetSegment()
        {
            if (_presetSegment == null)
            {
                return;
            }
            bool previous = _suppressEvents;
            _suppressEvents = true;
            try
            {
                int index = -1;
                if (string.Equals(_selectedPreset, "light", StringComparison.Ordinal))
                {
                    index = 0;
                }
                else if (string.Equals(_selectedPreset, "medium", StringComparison.Ordinal))
                {
                    index = 1;
                }
                else if (string.Equals(_selectedPreset, "extreme", StringComparison.Ordinal))
                {
                    index = 2;
                }
                _presetSegment.SelectedIndex = index;
            }
            finally
            {
                _suppressEvents = previous;
            }
        }

        /// <summary>参数变化后的统一刷新：清除预检结果、更新导航与摘要。</summary>
        private void OnModuleConfigChanged()
        {
            if (_suppressEvents)
            {
                return;
            }
            MarkPresetCustom();
            InvalidatePreflight();
            UpdateNavStatus();
            UpdateOutputPreview();
            UpdateSummary();
        }

        /// <summary>清除上一次预检的文件数、大小与内容树哈希。</summary>
        private void InvalidatePreflight()
        {
            _preflightReady = false;
            _preflightFiles = 0;
            _preflightBytes = 0;
            _lastTreeHash = null;
            _lastConflictReport = null;
            UpdateConflictCard(null);
        }

        /// <summary>更新 M1..M7 导航激活条、改动计数徽章与状态圆点。</summary>
        private void UpdateNavStatus()
        {
            if (_navButtons.Count == 0)
            {
                UpdateModuleHeaderState();
                return;
            }
            for (int index = 1; index <= 7; index++)
            {
                string code = "M" + index.ToString(CultureInfo.InvariantCulture);
                NavItemButton item;
                if (!_navButtons.TryGetValue(code, out item))
                {
                    continue;
                }
                item.Active = string.Equals(code, _activeModule, StringComparison.Ordinal);
                if (string.Equals(code, "M7", StringComparison.Ordinal))
                {
                    item.StatusColor = UiTheme.Copper;
                    item.BadgeText = T("ui.nav.readonly");
                }
                else
                {
                    item.StatusColor = ModuleEnabled(code)
                        ? UiTheme.Primary : UiTheme.TextDisabled;
                    int count = GetModuleModifiedCount(code);
                    item.BadgeText = count > 0
                        ? count.ToString(CultureInfo.InvariantCulture) : string.Empty;
                }
            }
            UpdateModuleHeaderState();
        }

        /// <summary>同步当前模块标题行的改动计数与重置按钮可用性。</summary>
        private void UpdateModuleHeaderState()
        {
            if (_moduleChangeBadge == null)
            {
                return;
            }
            int count = GetModuleModifiedCount(_activeModule);
            _moduleChangeBadge.Text = count > 0
                ? string.Format(T("module.changed_count"), count)
                : T("module.unchanged");
            _moduleChangeBadge.Visible = true;
            _moduleChangeBadge.Style = count > 0
                ? BadgeStyle.Info : BadgeStyle.Neutral;
            if (_moduleResetButton != null)
            {
                _moduleResetButton.Enabled = count > 0;
            }
        }

        /// <summary>返回指定模块是否启用。</summary>
        /// <param name="code">模块代码。</param>
        /// <returns>启用时返回 true。</returns>
        private bool ModuleEnabled(string code)
        {
            if (string.Equals(code, "M1", StringComparison.Ordinal))
            {
                return _config.Env.Enabled;
            }
            if (string.Equals(code, "M2", StringComparison.Ordinal))
            {
                return _config.EntityManager.Enabled;
            }
            if (string.Equals(code, "M3", StringComparison.Ordinal))
            {
                return _config.Vegetation.Enabled;
            }
            if (string.Equals(code, "M4", StringComparison.Ordinal))
            {
                return _config.Grass.Enabled;
            }
            if (string.Equals(code, "M5", StringComparison.Ordinal))
            {
                return _config.Lod.Enabled;
            }
            if (string.Equals(code, "M6", StringComparison.Ordinal))
            {
                return _config.FxManager.Enabled;
            }
            return false;
        }

        /// <summary>按当前配置刷新安装模式分段、胶囊徽章、提示与输出目录状态。</summary>
        private void SyncInstallModeUi()
        {
            bool previous = _suppressEvents;
            _suppressEvents = true;
            try
            {
                if (_installSegment != null)
                {
                    _installSegment.SelectedIndex = _config.Meta.InstallToGameMods ? 0 : 1;
                }
                if (_installModeBadge != null)
                {
                    _installModeBadge.Text = T(_config.Meta.InstallToGameMods
                        ? "install.bar.mode_game_mods" : "install.bar.mode_custom");
                    _installModeBadge.Style = _config.Meta.InstallToGameMods
                        ? BadgeStyle.Info : BadgeStyle.Warning;
                }
                if (_installHint != null)
                {
                    _installHint.Text = T(_config.Meta.InstallToGameMods
                        ? "install_mode.game_mods.hint" : "install_mode.custom_output.hint");
                }
                if (_outputDirBox != null)
                {
                    _outputDirBox.Enabled = !_config.Meta.InstallToGameMods;
                }
                if (_outputBrowseButton != null)
                {
                    _outputBrowseButton.Enabled = !_config.Meta.InstallToGameMods;
                }
                if (_mainButton != null)
                {
                    _mainButton.Text = T(MainActionKey);
                }
            }
            finally
            {
                _suppressEvents = previous;
            }
        }

        /// <summary>
        /// 主操作按钮的规范本地化键：游戏 mods 模式为 button.generate_install，
        /// 自定义目录模式为 button.confirm_export；语言切换后始终按当前模式重新解析。
        /// </summary>
        private string MainActionKey
        {
            get
            {
                return _config.Meta.InstallToGameMods
                    ? "button.generate_install" : "button.confirm_export";
            }
        }

        /// <summary>切换安装模式并刷新路径预览。</summary>
        /// <param name="installToGameMods">是否安装到游戏 mods。</param>
        private void ApplyInstallMode(bool installToGameMods)
        {
            _config.Meta.InstallToGameMods = installToGameMods;
            _appConfig.InstallToGameMods = installToGameMods;
            SyncInstallModeUi();
            InvalidatePreflight();
            UpdateOutputPreview();
            UpdateSummary();
            AddLog(T(installToGameMods
                ? "log.install_mode_game" : "log.install_mode_custom"));
        }

        /// <summary>把配置中的元信息同步到输入框，不触发事件。</summary>
        private void SyncMetaInputs()
        {
            bool previous = _suppressEvents;
            _suppressEvents = true;
            try
            {
                if (_modNameBox != null)
                {
                    _modNameBox.Text = _config.Meta.ModName;
                }
                if (_displayNameBox != null)
                {
                    _displayNameBox.Text = _config.Meta.DisplayName;
                }
                if (_descriptionBox != null)
                {
                    _descriptionBox.Text = _config.Meta.Description;
                }
                if (_outputDirBox != null)
                {
                    _outputDirBox.Text = _config.Meta.OutputDir;
                }
            }
            finally
            {
                _suppressEvents = previous;
            }
        }

        /// <summary>计算最终写入路径，无法确定时给出明确的中文占位提示。</summary>
        /// <returns>绝对路径或提示文本。</returns>
        private string ComputeTargetPath()
        {
            string modName = _config.Meta.ModName;
            if (string.IsNullOrEmpty(modName))
            {
                modName = "GOH_FPS_MAX";
            }
            try
            {
                if (_config.Meta.InstallToGameMods)
                {
                    if (string.IsNullOrEmpty(_gameDir))
                    {
                        return T("ui.install.path_need_game") + "\\mods\\" + modName;
                    }
                    return Path.Combine(_gameDir, "mods", modName);
                }
                if (string.IsNullOrEmpty(_config.Meta.OutputDir))
                {
                    return T("ui.install.path_need_output");
                }
                return Path.Combine(_config.Meta.OutputDir, modName);
            }
            catch (Exception)
            {
                return T("ui.install.path_invalid");
            }
        }

        /// <summary>刷新最终写入路径标签。</summary>
        private void UpdateOutputPreview()
        {
            if (_outputPathLabel != null)
            {
                _outputPathLabel.Text = ComputeTargetPath();
                _toolTip.SetToolTip(_outputPathLabel, _outputPathLabel.Text);
            }
        }

        /// <summary>刷新右栏构建预演与冲突摘要。</summary>
        private void UpdateSummary()
        {
            if (_summaryMode == null)
            {
                return;
            }
            _summaryMode.Text = T(_config.Meta.InstallToGameMods
                ? "install_mode.game_mods.short" : "install_mode.custom_output.short");
            int enabled = 0;
            enabled += _config.Env.Enabled ? 1 : 0;
            enabled += _config.EntityManager.Enabled ? 1 : 0;
            enabled += _config.Vegetation.Enabled ? 1 : 0;
            enabled += _config.Grass.Enabled ? 1 : 0;
            enabled += _config.Lod.Enabled ? 1 : 0;
            enabled += _config.FxManager.Enabled ? 1 : 0;
            _summaryModules.Text = string.Format(
                T("ui.summary.module_format"), enabled);
            _summaryPath.Text = ComputeTargetPath();
            _toolTip.SetToolTip(_summaryPath, _summaryPath.Text);
            if (_preflightReady)
            {
                _summaryFiles.Text = string.Format(
                    T("ui.summary.file_format"), _preflightFiles,
                    UiTheme.FormatSize(_preflightBytes));
            }
            else
            {
                _summaryFiles.Text = T("ui.summary.not_preflighted");
            }
            _summaryHash.Text = string.IsNullOrEmpty(_lastTreeHash)
                ? T("ui.summary.hash_pending")
                : _lastTreeHash.Substring(0, Math.Min(16, _lastTreeHash.Length)) + "…";
            _toolTip.SetToolTip(_summaryHash, _lastTreeHash);
        }

        /// <summary>用冲突扫描结果更新右栏体检卡片。</summary>
        /// <param name="report">扫描报告；null 表示尚未扫描。</param>
        private void UpdateConflictCard(ConflictScanResult report)
        {
            if (_conflictBadge == null)
            {
                return;
            }
            if (report == null)
            {
                _conflictBadge.Text = T("ui.conflict.not_scanned");
                _conflictBadge.Style = BadgeStyle.Neutral;
                _conflictText.Text = T("ui.conflict.idle");
                _conflictSources.Text = T("ui.conflict.sources_idle");
                _conflictList.Text = T("ui.conflict.none_yet");
                return;
            }
            int local = 0;
            int workshop = 0;
            for (int index = 0; index < report.Conflicts.Count; index++)
            {
                if (string.Equals(
                    report.Conflicts[index].Source, "workshop", StringComparison.Ordinal))
                {
                    workshop++;
                }
                else
                {
                    local++;
                }
            }
            if (report.Conflicts.Count == 0)
            {
                _conflictBadge.Text = T("ui.conflict.clean");
                _conflictBadge.Style = BadgeStyle.Success;
                _conflictText.Text = T("ui.conflict.clean_detail");
            }
            else
            {
                _conflictBadge.Text = string.Format(
                    T("ui.conflict.found"), report.Conflicts.Count);
                _conflictBadge.Style = BadgeStyle.Warning;
                _conflictText.Text = string.Format(
                    T("ui.conflict.warning_detail"), report.TotalConflicts);
            }
            _conflictSources.Text = string.Format(
                T("ui.conflict.sources"), local, workshop, report.ScannedMods);
            string list = string.Empty;
            int limit = Math.Min(3, report.Conflicts.Count);
            for (int index = 0; index < limit; index++)
            {
                ConflictMod item = report.Conflicts[index];
                if (index > 0)
                {
                    list += "\r\n";
                }
                list += "• " + item.Name + "  ·  "
                    + item.ConflictCount.ToString(CultureInfo.InvariantCulture) + " "
                    + T("ui.conflict.hits");
            }
            _conflictList.Text = list.Length == 0 ? T("ui.conflict.none_yet") : list;
            _conflictList.ForeColor = report.Conflicts.Count == 0
                ? UiTheme.TextMuted : UiTheme.Copper;
        }

        /// <summary>应用当前状态文本与圆点颜色。</summary>
        private void ApplyStatusVisual()
        {
            if (_statusLabel != null)
            {
                _statusLabel.Text = _statusMessage;
                _statusLabel.ForeColor = _statusColor;
            }
            if (_statusDot != null)
            {
                _statusDot.BackColor = _statusColor;
            }
        }

        /// <summary>设置底部状态栏文本和语义颜色。</summary>
        /// <param name="text">状态文本。</param>
        /// <param name="color">状态颜色。</param>
        private void SetStatus(string text, Color color)
        {
            _statusMessage = text == null ? string.Empty : text;
            _statusColor = color;
            ApplyStatusVisual();
        }

        /// <summary>向运行日志追加带时间戳的一行，并限制总行数。</summary>
        /// <param name="message">日志文本。</param>
        private void AddLog(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }
            string line = "[" + DateTime.Now.ToString(
                "HH:mm:ss", CultureInfo.InvariantCulture) + "] " + message;
            _logLines.Add(line);
            if (_logLines.Count > 400)
            {
                _logLines.RemoveAt(0);
            }
            if (_logBox != null)
            {
                _logBox.AppendText(line + "\r\n");
                _logBox.SelectionStart = _logBox.TextLength;
                _logBox.ScrollToCaret();
            }
        }

        /// <summary>在语言切换重建界面后恢复已保存的日志文本。</summary>
        private void RestoreLogs()
        {
            if (_logBox == null)
            {
                return;
            }
            _logBox.Clear();
            for (int index = 0; index < _logLines.Count; index++)
            {
                _logBox.AppendText(_logLines[index] + "\r\n");
            }
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.ScrollToCaret();
        }

        /// <summary>为关键按钮附加中文或英文悬浮说明与快捷键提示。</summary>
        private void ApplyAllTooltips()
        {
            if (_versionBadge != null)
            {
                _toolTip.SetToolTip(_versionBadge, T("tooltip.version"));
            }
            if (_mainButton != null)
            {
                _toolTip.SetToolTip(_mainButton, T("tooltip.main"));
            }
            if (_scanButton != null)
            {
                _toolTip.SetToolTip(_scanButton, T("tooltip.scan"));
            }
            if (_outputBrowseButton != null)
            {
                _toolTip.SetToolTip(_outputBrowseButton, T("tooltip.output_browse"));
            }
            if (_cleanupButton != null)
            {
                _toolTip.SetToolTip(_cleanupButton, T("tooltip.cleanup"));
            }
            if (_moduleResetButton != null)
            {
                _toolTip.SetToolTip(_moduleResetButton, T("module.reset.tooltip"));
            }
        }

        /// <summary>启用或禁用后台动作按钮，防止并发重入。</summary>
        /// <param name="enabled">是否允许操作。</param>
        private void SetActionButtonsEnabled(bool enabled)
        {
            if (_mainButton != null)
            {
                _mainButton.Enabled = enabled;
            }
            if (_scanButton != null)
            {
                _scanButton.Enabled = enabled;
            }
            if (_cleanupButton != null)
            {
                _cleanupButton.Enabled = enabled;
            }
        }

        /// <summary>尝试占用后台操作令牌，防止生成/预检并发重入。</summary>
        /// <returns>成功占用时返回 true。</returns>
        private bool TryEnterBusy()
        {
            return Interlocked.CompareExchange(ref _busyFlag, 1, 0) == 0;
        }

        /// <summary>释放后台操作令牌并恢复按钮。</summary>
        private void ExitBusy()
        {
            Interlocked.Exchange(ref _busyFlag, 0);
            SetActionButtonsEnabled(true);
        }

        /// <summary>切换左栏底部工具按钮对应的动作。</summary>
        /// <param name="index">工具索引。</param>
        private void SidebarToolClicked(int index)
        {
            switch (index)
            {
                case 0:
                    ShowShareCodeDialog(ShareCodeDialogMode.Import);
                    break;
                case 1:
                    ShowShareCodeDialog(ShareCodeDialogMode.Export);
                    break;
                case 2:
                    ShowSettingsDialog();
                    break;
                default:
                    ShowSponsorDialog();
                    break;
            }
        }

        /// <summary>打开 GOHFT2 / GOHFT1 分享码导入导出对话框。</summary>
        /// <param name="mode">导入或导出模式。</param>
        private void ShowShareCodeDialog(ShareCodeDialogMode mode)
        {
            using (ShareCodeDialog dialog = new ShareCodeDialog(
                mode, _language, _config.Clone()))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK
                    && dialog.ResultConfig != null)
                {
                    try
                    {
                        ApplyImportedConfig(dialog.ResultConfig);
                        SetStatus(T("status.imported"), UiTheme.Primary);
                    }
                    catch (Exception ex)
                    {
                        ShowError(T("error.import_failed"), ex.Message);
                    }
                }
            }
        }

        /// <summary>打开三页签设置与关于对话框。</summary>
        private void ShowSettingsDialog()
        {
            using (SettingsDialog dialog = new SettingsDialog(this, _language))
            {
                dialog.ShowDialog(this);
            }
        }

        /// <summary>打开赞赏支持对话框。</summary>
        private void ShowSponsorDialog()
        {
            using (SponsorDialog dialog = new SponsorDialog(_language))
            {
                dialog.ShowDialog(this);
            }
        }

        /// <summary>刷新自定义方案下拉框与三个操作按钮状态。</summary>
        private void RefreshProfileCombo()
        {
            if (_profileCombo == null)
            {
                return;
            }
            _suppressProfileEvents = true;
            try
            {
                _profileCombo.Items.Clear();
                for (int index = 0; index < _appConfig.CustomProfiles.Count; index++)
                {
                    SavedProfileSlot slot = _appConfig.CustomProfiles[index];
                    if (slot != null && !string.IsNullOrEmpty(slot.Name))
                    {
                        _profileCombo.Items.Add(slot.Name);
                    }
                }
                if (_profileCombo.Items.Count > 0)
                {
                    _profileCombo.SelectedIndex = 0;
                }
            }
            finally
            {
                _suppressProfileEvents = false;
            }
            UpdateProfileButtons();
        }

        /// <summary>方案下拉选择变化时刷新按钮可用性。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void ProfileSelectionChanged(object sender, EventArgs e)
        {
            if (_suppressProfileEvents)
            {
                return;
            }
            UpdateProfileButtons();
        }

        /// <summary>根据槽位数量与当前选择刷新方案按钮。</summary>
        private void UpdateProfileButtons()
        {
            bool hasSelection = _profileCombo != null
                && _profileCombo.SelectedIndex >= 0
                && _profileCombo.Items.Count > 0;
            if (_profileApplyButton != null)
            {
                _profileApplyButton.Enabled = hasSelection;
            }
            if (_profileDeleteButton != null)
            {
                _profileDeleteButton.Enabled = hasSelection;
            }
            if (_profileSaveButton != null)
            {
                _profileSaveButton.Enabled = CustomProfileCount < SavedProfileSlot.MaxProfiles;
            }
        }

        /// <summary>打开单行名称弹窗并保存当前方案。</summary>
        private void SaveProfileClicked()
        {
            if (CustomProfileCount >= SavedProfileSlot.MaxProfiles)
            {
                MessageBox.Show(
                    this, T("profile.slot.limit"), T("common.info"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (ProfileNameDialog dialog = new ProfileNameDialog(_language, string.Empty))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                string error;
                if (!SaveCustomProfile(dialog.ProfileName, out error))
                {
                    MessageBox.Show(
                        this, error, T("profile.slot.save_title"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                AddLog(string.Format(T("profile.slot.saved"), dialog.ProfileName));
                SetStatus(string.Format(
                    T("profile.slot.saved"), dialog.ProfileName), UiTheme.Success);
            }
        }

        /// <summary>应用下拉框中选中的方案。</summary>
        private void ApplyProfileClicked()
        {
            if (_profileCombo == null || _profileCombo.SelectedItem == null)
            {
                return;
            }
            string name = _profileCombo.SelectedItem as string;
            string error;
            if (!ApplyCustomProfile(name, out error))
            {
                MessageBox.Show(
                    this, error, T("common.error"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            SetStatus(string.Format(T("profile.slot.applied"), name), UiTheme.Primary);
        }

        /// <summary>二次确认后删除下拉框中选中的方案。</summary>
        private void DeleteProfileClicked()
        {
            if (_profileCombo == null || _profileCombo.SelectedItem == null)
            {
                return;
            }
            string name = _profileCombo.SelectedItem as string;
            DialogResult confirm = MessageBox.Show(
                this, string.Format(T("profile.slot.delete_confirm"), name),
                T("profile.slot.delete_title"), MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (confirm != DialogResult.Yes)
            {
                return;
            }
            if (DeleteCustomProfile(name))
            {
                AddLog(T("profile.slot.deleted"));
                SetStatus(T("profile.slot.deleted"), UiTheme.Primary);
            }
        }

        /// <summary>保存当前配置为命名方案槽位。</summary>
        /// <param name="name">方案名称。</param>
        /// <param name="error">失败原因；成功时为 null。</param>
        /// <returns>成功时返回 true。</returns>
        private bool SaveCustomProfile(string name, out string error)
        {
            error = null;
            string raw = name == null ? string.Empty : name.Trim();
            if (raw.Length == 0)
            {
                error = T("profile.slot.name_required");
                return false;
            }
            if (raw.Length > SavedProfileSlot.MaxNameLength)
            {
                error = T("profile.slot.name_too_long");
                return false;
            }
            string safe = SavedProfileSlot.SanitizeName(raw);
            if (safe.Length == 0)
            {
                error = T("profile.slot.name_required");
                return false;
            }
            if (CustomProfileCount >= SavedProfileSlot.MaxProfiles)
            {
                error = T("profile.slot.limit");
                return false;
            }
            for (int index = 0; index < _appConfig.CustomProfiles.Count; index++)
            {
                SavedProfileSlot existing = _appConfig.CustomProfiles[index];
                if (existing != null && string.Equals(
                    existing.Name, safe, StringComparison.OrdinalIgnoreCase))
                {
                    error = T("profile.slot.duplicate");
                    return false;
                }
            }
            try
            {
                ConfigValidator.Validate(_config);
                string code = Presets.EncodeShareCode(_config);
                SavedProfileSlot slot = new SavedProfileSlot(
                    safe, code, DateTime.UtcNow);
                _appConfig.CustomProfiles.Add(slot);
                PersistSettings();
                RefreshProfileCombo();
                SelectProfileName(safe);
                return true;
            }
            catch (Exception ex)
            {
                error = T("profile.slot.save_failed") + " " + ex.Message;
                return false;
            }
        }

        /// <summary>应用命名方案槽位。</summary>
        /// <param name="name">方案名称。</param>
        /// <param name="error">失败原因；成功时为 null。</param>
        /// <returns>成功时返回 true。</returns>
        private bool ApplyCustomProfile(string name, out string error)
        {
            error = null;
            SavedProfileSlot slot = FindCustomProfile(name);
            if (slot == null)
            {
                error = T("profile.slot.invalid_code");
                return false;
            }
            try
            {
                FrameTuneConfig parsed = Presets.DecodeShareCode(slot.ShareCode);
                ApplyImportedConfig(parsed);
                AddLog(string.Format(T("profile.slot.applied"), slot.Name));
                return true;
            }
            catch (Exception ex)
            {
                error = T("profile.slot.invalid_code") + " " + ex.Message;
                return false;
            }
        }

        /// <summary>删除命名方案槽位。</summary>
        /// <param name="name">方案名称。</param>
        /// <returns>成功删除时返回 true。</returns>
        private bool DeleteCustomProfile(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }
            for (int index = 0; index < _appConfig.CustomProfiles.Count; index++)
            {
                SavedProfileSlot slot = _appConfig.CustomProfiles[index];
                if (slot != null && string.Equals(
                    slot.Name, name, StringComparison.Ordinal))
                {
                    _appConfig.CustomProfiles.RemoveAt(index);
                    PersistSettings();
                    RefreshProfileCombo();
                    return true;
                }
            }
            return false;
        }

        /// <summary>按名称查找方案槽位。</summary>
        /// <param name="name">方案名称。</param>
        /// <returns>槽位或 null。</returns>
        private SavedProfileSlot FindCustomProfile(string name)
        {
            if (string.IsNullOrEmpty(name) || _appConfig.CustomProfiles == null)
            {
                return null;
            }
            for (int index = 0; index < _appConfig.CustomProfiles.Count; index++)
            {
                SavedProfileSlot slot = _appConfig.CustomProfiles[index];
                if (slot != null && string.Equals(
                    slot.Name, name, StringComparison.Ordinal))
                {
                    return slot;
                }
            }
            return null;
        }

        /// <summary>在下拉框中选中指定方案名称。</summary>
        /// <param name="name">方案名称。</param>
        private void SelectProfileName(string name)
        {
            if (_profileCombo == null || string.IsNullOrEmpty(name))
            {
                return;
            }
            for (int index = 0; index < _profileCombo.Items.Count; index++)
            {
                string item = _profileCombo.Items[index] as string;
                if (string.Equals(item, name, StringComparison.Ordinal))
                {
                    _suppressProfileEvents = true;
                    try
                    {
                        _profileCombo.SelectedIndex = index;
                    }
                    finally
                    {
                        _suppressProfileEvents = false;
                    }
                    UpdateProfileButtons();
                    return;
                }
            }
        }

        /// <summary>重置当前模块为基准预设对应值，不影响其它模块。</summary>
        /// <param name="confirm">是否弹出二次确认。</param>
        private void ResetActiveModule(bool confirm)
        {
            if (!IsModuleCode(_activeModule)
                || string.Equals(_activeModule, "M7", StringComparison.Ordinal))
            {
                return;
            }
            if (confirm)
            {
                DialogResult result = MessageBox.Show(
                    this, T("module.reset.confirm"), T("module.reset"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);
                if (result != DialogResult.Yes)
                {
                    return;
                }
            }
            try
            {
                FrameTuneConfig baseline = Presets.GetPreset(_basePresetName);
                if (string.Equals(_activeModule, "M1", StringComparison.Ordinal))
                {
                    _config.Env = baseline.Env.Clone();
                }
                else if (string.Equals(_activeModule, "M2", StringComparison.Ordinal))
                {
                    _config.EntityManager = baseline.EntityManager.Clone();
                }
                else if (string.Equals(_activeModule, "M3", StringComparison.Ordinal))
                {
                    _config.Vegetation = baseline.Vegetation.Clone();
                }
                else if (string.Equals(_activeModule, "M4", StringComparison.Ordinal))
                {
                    _config.Grass = baseline.Grass.Clone();
                }
                else if (string.Equals(_activeModule, "M5", StringComparison.Ordinal))
                {
                    _config.Lod = baseline.Lod.Clone();
                }
                else
                {
                    _config.FxManager = baseline.FxManager.Clone();
                }
                MarkPresetCustom();
                InvalidatePreflight();
                RebuildModuleContent();
                UpdateNavStatus();
                UpdateOutputPreview();
                UpdateSummary();
                AddLog(T("module.reset.done"));
                SetStatus(T("module.reset.done"), UiTheme.Primary);
            }
            catch (Exception ex)
            {
                ShowError(T("common.error"), ex.Message);
            }
        }

        /// <summary>统计两个模块配置对象中不同的公开标量属性数量。</summary>
        /// <param name="left">当前模块配置。</param>
        /// <param name="right">基准预设模块配置。</param>
        /// <returns>不同字段数量。</returns>
        private static int CountDifferences(object left, object right)
        {
            if (left == null || right == null)
            {
                return 0;
            }
            PropertyInfo[] properties = left.GetType().GetProperties(
                BindingFlags.Public | BindingFlags.Instance);
            int count = 0;
            for (int index = 0; index < properties.Length; index++)
            {
                PropertyInfo property = properties[index];
                if (!property.CanRead)
                {
                    continue;
                }
                Type type = property.PropertyType;
                if (!type.IsPrimitive && !type.IsEnum
                    && type != typeof(string))
                {
                    continue;
                }
                object a = property.GetValue(left, null);
                object b = property.GetValue(right, null);
                if (!object.Equals(a, b))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>递归检查禁用文案：JSON 按钮或旧工作台标题。</summary>
        /// <param name="root">起始控件。</param>
        /// <param name="json">true 检查 JSON 按钮，false 检查旧标题。</param>
        /// <returns>存在禁用文案时返回 true。</returns>
        private static bool ContainsForbiddenText(Control root, bool json)
        {
            if (root == null)
            {
                return false;
            }
            string text = root.Text == null ? string.Empty : root.Text;
            if (json)
            {
                string compact = text.Replace(" ", string.Empty)
                    .Replace("\t", string.Empty).ToLowerInvariant();
                if (compact.IndexOf("导入json", StringComparison.Ordinal) >= 0
                    || compact.IndexOf("导出json", StringComparison.Ordinal) >= 0
                    || compact.IndexOf("importjson", StringComparison.Ordinal) >= 0
                    || compact.IndexOf("exportjson", StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }
            else
            {
                string compact = text.Replace(" ", string.Empty);
                if (compact.IndexOf("方案B", StringComparison.OrdinalIgnoreCase) >= 0
                    || compact.IndexOf("精密调校工作台", StringComparison.Ordinal) >= 0
                    || compact.IndexOf("矿灰工业工作台", StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }
            for (int index = 0; index < root.Controls.Count; index++)
            {
                if (ContainsForbiddenText(root.Controls[index], json))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>判断控件是否位于指定祖先容器内。</summary>
        /// <param name="child">待检查控件。</param>
        /// <param name="ancestor">目标祖先。</param>
        /// <returns>位于该祖先内时返回 true。</returns>
        private static bool IsDescendantOf(Control child, Control ancestor)
        {
            if (child == null || ancestor == null)
            {
                return false;
            }
            Control current = child;
            while (current != null)
            {
                if (object.ReferenceEquals(current, ancestor))
                {
                    return true;
                }
                current = current.Parent;
            }
            return false;
        }

        /// <summary>递归检查是否存在原生 TrackBar。</summary>
        /// <param name="root">起始控件。</param>
        /// <returns>存在原生 TrackBar 时返回 true。</returns>
        private static bool ContainsNativeTrackBar(Control root)
        {
            if (root == null)
            {
                return false;
            }
            if (root is TrackBar)
            {
                return true;
            }
            for (int index = 0; index < root.Controls.Count; index++)
            {
                if (ContainsNativeTrackBar(root.Controls[index]))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>复制日志按钮事件。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void CopyLogClicked(object sender, EventArgs e)
        {
            string text = CopyLogText();
            SetStatus(text.Length > 0 ? T("log.copied") : T("log.empty"),
                text.Length > 0 ? UiTheme.Success : UiTheme.TextMuted);
        }

        /// <summary>清空日志按钮事件。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void ClearLogClicked(object sender, EventArgs e)
        {
            ClearLogForTest();
            SetStatus(T("log.cleared"), UiTheme.Primary);
        }

        /// <summary>打开本工具托管 Mod 安全清理对话框。</summary>
        private void ShowCleanupDialog()
        {
            if (string.IsNullOrEmpty(_gameDir))
            {
                ShowError(T("error.no_game_dir"), T("error.no_game_dir_hint"));
                return;
            }
            using (ManagedModsCleanupDialog dialog =
                new ManagedModsCleanupDialog(_gameDir, _language))
            {
                dialog.ShowDialog(this);
            }
            AddLog(T("log.cleanup_closed"));
        }

        /// <summary>浏览游戏根目录并立即验证。</summary>
        private void BrowseGameDirectory()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = T("dialog.browse_game");
                dialog.ShowNewFolderButton = false;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                _gameDir = dialog.SelectedPath;
                StartDetect(true);
            }
        }

        /// <summary>浏览自定义输出目录。</summary>
        private void BrowseOutputDirectory()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = T("dialog.browse_output");
                dialog.ShowNewFolderButton = true;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                _config.Meta.OutputDir = dialog.SelectedPath;
                SyncMetaInputs();
                InvalidatePreflight();
                UpdateOutputPreview();
                UpdateSummary();
            }
        }

        /// <summary>编码当前配置并复制 GOHFT2 分享码。</summary>
        private void CopyShareCode()
        {
            try
            {
                string code = Presets.EncodeShareCode(_config);
                Clipboard.SetText(code);
                SetStatus(T("status.share_copied"), UiTheme.Primary);
                AddLog(T("log.share_copied"));
            }
            catch (Exception ex)
            {
                ShowError(T("error.copy_share"), ex.Message);
            }
        }

        /// <summary>以非阻塞方式自动检测游戏目录并验证 v1.069.0。</summary>
        /// <param name="userInitiated">是否由用户主动触发。</param>
        private void StartDetect(bool userInitiated)
        {
            if (Interlocked.CompareExchange(ref _detectFlag, 1, 0) != 0)
            {
                return;
            }
            string initial = _gameDir;
            SetStatus(T("status.detecting"), UiTheme.Copper);
            if (_versionBadge != null)
            {
                _versionBadge.Text = T("version.checking");
                _versionBadge.Style = BadgeStyle.Neutral;
            }
            AddLog(T("log.detecting"));
            ThreadPool.QueueUserWorkItem(delegate
            {
                DetectOutcome outcome = new DetectOutcome();
                try
                {
                    string resolved;
                    try
                    {
                        resolved = PakReader.FindGameDir(initial);
                    }
                    catch (GameDirectoryException)
                    {
                        if (string.IsNullOrEmpty(initial))
                        {
                            throw;
                        }
                        resolved = PakReader.FindGameDir();
                    }
                    outcome.GameDir = resolved;
                    outcome.RawVersion = PakReader.DetectGameVersion(resolved);
                    outcome.DisplayVersion = NormalizeGameVersion(outcome.RawVersion);
                }
                catch (Exception ex)
                {
                    outcome.Error = DescribeException(ex);
                }
                PostToUi(delegate { CompleteDetect(outcome, userInitiated); });
            });
        }

        /// <summary>在 UI 线程应用自动检测结果。</summary>
        /// <param name="outcome">检测结果。</param>
        /// <param name="userInitiated">是否由用户主动触发。</param>
        private void CompleteDetect(DetectOutcome outcome, bool userInitiated)
        {
            Interlocked.Exchange(ref _detectFlag, 0);
            if (outcome.Error != null)
            {
                _versionVerified = false;
                _gameVersionDisplay = null;
                _versionDetail = outcome.Error;
                SetVersionBadge(false, null, outcome.Error);
                SetStatus(T("status.detect_failed"), UiTheme.Danger);
                AddLog(T("log.detect_failed") + outcome.Error);
                if (userInitiated)
                {
                    ShowError(T("error.detect_failed"), outcome.Error);
                }
                return;
            }
            _gameDir = outcome.GameDir;
            _gameVersionRaw = outcome.RawVersion;
            _gameVersionDisplay = outcome.DisplayVersion;
            _versionDetail = outcome.GameDir;
            _versionVerified = string.Equals(
                outcome.DisplayVersion, SupportedGameVersion, StringComparison.Ordinal);
            SetVersionBadge(
                _versionVerified, outcome.DisplayVersion, outcome.GameDir);
            if (_versionVerified)
            {
                SetStatus(T("status.detected"), UiTheme.Primary);
                AddLog(string.Format(
                    T("log.detected"), SupportedGameVersion, _gameDir));
            }
            else
            {
                SetStatus(T("status.version_mismatch"), UiTheme.Copper);
                AddLog(string.Format(
                    T("log.version_mismatch"),
                    string.IsNullOrEmpty(outcome.DisplayVersion)
                        ? T("common.unknown") : outcome.DisplayVersion));
            }
            UpdateOutputPreview();
            UpdateSummary();
            PersistSettings();
        }

        /// <summary>界面重建后恢复上一次版本验证胶囊状态，避免语言切换丢失结果。</summary>
        private void RestoreVersionBadgeState()
        {
            if (!_versionVerified && string.IsNullOrEmpty(_gameVersionDisplay))
            {
                if (!string.IsNullOrEmpty(_versionDetail))
                {
                    SetVersionBadge(false, null, _versionDetail);
                }
                return;
            }
            SetVersionBadge(
                _versionVerified, _gameVersionDisplay,
                string.IsNullOrEmpty(_versionDetail) ? _gameDir : _versionDetail);
        }

        /// <summary>更新版本验证胶囊的文案、语义色与路径提示。</summary>
        /// <param name="verified">是否验证通过。</param>
        /// <param name="displayVersion">规范化版本文本。</param>
        /// <param name="detail">目录或错误详情。</param>
        private void SetVersionBadge(
            bool verified, string displayVersion, string detail)
        {
            if (_versionBadge == null)
            {
                return;
            }
            string game = T("game.official_name");
            if (verified)
            {
                _versionBadge.Text = string.Format(
                    T("version.verified"), game, SupportedGameVersion);
                _versionBadge.Style = BadgeStyle.Success;
            }
            else if (!string.IsNullOrEmpty(displayVersion))
            {
                _versionBadge.Text = string.Format(
                    T("version.mismatch"), game, displayVersion, SupportedGameVersion);
                _versionBadge.Style = BadgeStyle.Warning;
            }
            else
            {
                _versionBadge.Text = T("version.notfound");
                _versionBadge.Style = BadgeStyle.Danger;
            }
            _toolTip.SetToolTip(_versionBadge, detail);
        }

        /// <summary>把可执行文件版本规范化为游戏展示版本，例如 v1.0.6.9 → v1.069.0。</summary>
        /// <param name="raw">原始版本文本。</param>
        /// <returns>规范化版本；无法解析时返回原文本。</returns>
        private static string NormalizeGameVersion(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return null;
            }
            string text = raw.Trim();
            if (text.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                text = text.Substring(1);
            }
            int dash = text.IndexOf('-');
            if (dash > 0)
            {
                text = text.Substring(0, dash);
            }
            string[] parts = text.Split('.');
            int[] numbers = new int[parts.Length];
            for (int index = 0; index < parts.Length; index++)
            {
                int value;
                if (!int.TryParse(
                    parts[index], NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out value))
                {
                    return raw;
                }
                numbers[index] = value;
            }
            if (numbers.Length >= 4 && numbers[0] == 1 && numbers[1] == 0)
            {
                int patch = numbers[2] * 10 + numbers[3];
                return "v1." + patch.ToString("000", CultureInfo.InvariantCulture) + ".0";
            }
            if (numbers.Length == 3 && numbers[0] == 1 && numbers[1] >= 1)
            {
                return "v1." + numbers[1].ToString(
                    "000", CultureInfo.InvariantCulture) + ".0";
            }
            return raw.StartsWith("v", StringComparison.OrdinalIgnoreCase)
                ? raw : "v" + raw;
        }

        /// <summary>启动后台冲突扫描与只读预检。</summary>
        private void StartScan()
        {
            if (!TryEnterBusy())
            {
                AddLog(T("log.busy"));
                return;
            }
            FrameTuneConfig snapshot = _config.Clone();
            string gameDir = _gameDir;
            SetActionButtonsEnabled(false);
            SetStatus(T("status.scanning"), UiTheme.Copper);
            AddLog(T("log.scan_started"));
            ThreadPool.QueueUserWorkItem(delegate
            {
                ScanOutcome outcome = new ScanOutcome();
                try
                {
                    string resolved = PakReader.FindGameDir(gameDir);
                    using (PakReader reader = new PakReader(
                        Path.Combine(resolved, "resource", "gamelogic.pak")))
                    {
                        GeneratedModFiles generated =
                            GenerationPipeline.GenerateModFiles(snapshot, reader);
                        List<string> paths = new List<string>(generated.Keys);
                        outcome.Report = ConflictScanner.Scan(
                            snapshot, reader, resolved, null, null, paths);
                        outcome.Files = generated.Report.GeneratedFiles;
                        outcome.Bytes = generated.Report.TotalBytes;
                        outcome.GameDir = resolved;
                    }
                }
                catch (Exception ex)
                {
                    outcome.Error = DescribeException(ex);
                }
                PostToUi(delegate { CompleteScan(outcome); });
            });
        }

        /// <summary>在 UI 线程应用只读预检与冲突扫描结果。</summary>
        /// <param name="outcome">扫描结果。</param>
        private void CompleteScan(ScanOutcome outcome)
        {
            ExitBusy();
            if (outcome.Error != null)
            {
                _pendingGenerateAfterScan = false;
                SetStatus(T("status.failed"), UiTheme.Danger);
                AddLog(T("log.scan_failed") + outcome.Error);
                ShowError(T("error.scan_failed"), outcome.Error);
                return;
            }
            _preflightReady = true;
            _preflightFiles = outcome.Files;
            _preflightBytes = outcome.Bytes;
            _lastConflictReport = outcome.Report;
            if (!string.IsNullOrEmpty(outcome.GameDir))
            {
                _gameDir = outcome.GameDir;
            }
            UpdateConflictCard(outcome.Report);
            UpdateSummary();
            UpdateOutputPreview();
            SetStatus(T("status.preflight_done"), UiTheme.Primary);
            AddLog(string.Format(
                T("log.scan_done"), outcome.Files, UiTheme.FormatSize(outcome.Bytes)));
            PersistSettings();
            if (_pendingGenerateAfterScan)
            {
                _pendingGenerateAfterScan = false;
                if (outcome.Report != null && outcome.Report.Conflicts.Count > 0)
                {
                    DialogResult confirm = MessageBox.Show(
                        this,
                        string.Format(T("ui.conflict.warning_detail"),
                            outcome.Report.TotalConflicts)
                        + "\r\n\r\n" + T("settings.auto_scan_before_confirm.hint"),
                        T("ui.conflict.title"),
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                        MessageBoxDefaultButton.Button2);
                    if (confirm != DialogResult.Yes)
                    {
                        AddLog(string.Format(
                            T("ui.conflict.warning_detail"),
                            outcome.Report.TotalConflicts));
                        SetStatus(T("status.ready"), UiTheme.Copper);
                        return;
                    }
                }
                StartGenerate();
            }
        }

        /// <summary>启动后台生成并原子安装 Mod，UI 线程仅读取纯配置快照。</summary>
        private void StartGenerate()
        {
            if (_appConfig.AutoScanBeforeConfirm && !_preflightReady)
            {
                if (_busyFlag != 0)
                {
                    AddLog(T("log.busy"));
                    return;
                }
                _pendingGenerateAfterScan = true;
                AddLog(T("settings.auto_scan_before_confirm"));
                StartScan();
                return;
            }
            if (!TryEnterBusy())
            {
                AddLog(T("log.busy"));
                return;
            }
            FrameTuneConfig snapshot = _config.Clone();
            string gameDir = _gameDir;
            try
            {
                ConfigValidator.Validate(snapshot);
            }
            catch (Exception ex)
            {
                ExitBusy();
                ShowError(T("error.config"), ex.Message);
                return;
            }
            SetActionButtonsEnabled(false);
            SetStatus(T("status.publishing"), UiTheme.Copper);
            AddLog(T("log.publish_started"));
            ThreadPool.QueueUserWorkItem(delegate
            {
                PublishOutcome outcome = new PublishOutcome();
                try
                {
                    string resolved = PakReader.FindGameDir(gameDir);
                    using (PakReader reader = new PakReader(
                        Path.Combine(resolved, "resource", "gamelogic.pak")))
                    {
                        outcome.Result = AtomicPublisher.Publish(snapshot, reader, resolved);
                        outcome.GameDir = resolved;
                    }
                }
                catch (Exception ex)
                {
                    outcome.Error = DescribeException(ex);
                }
                PostToUi(delegate { CompleteGenerate(outcome); });
            });
        }

        /// <summary>在 UI 线程应用发布结果并打开成功详情对话框。</summary>
        /// <param name="outcome">发布结果。</param>
        private void CompleteGenerate(PublishOutcome outcome)
        {
            ExitBusy();
            if (outcome.Error != null)
            {
                SetStatus(T("status.failed"), UiTheme.Danger);
                AddLog(T("log.publish_failed") + outcome.Error);
                ShowError(T("error.publish_failed"), outcome.Error);
                return;
            }
            if (!string.IsNullOrEmpty(outcome.GameDir))
            {
                _gameDir = outcome.GameDir;
            }
            _lastTreeHash = outcome.Result.TreeSha256;
            _preflightReady = true;
            _preflightFiles = outcome.Result.FileCount;
            _preflightBytes = outcome.Result.TotalBytes;
            UpdateSummary();
            UpdateOutputPreview();
            SetStatus(T("status.published"), UiTheme.Primary);
            AddLog(string.Format(
                T("log.publish_done"),
                outcome.Result.TargetDirectory,
                outcome.Result.FileCount));
            PersistSettings();
            try
            {
                using (PublishSuccessDialog dialog = new PublishSuccessDialog(
                    outcome.Result, _language))
                {
                    dialog.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                ShowError(T("error.publish_failed"), ex.Message);
            }
        }

        /// <summary>以 ThreadPool 之外的 UI 线程安全方式回写控件，并检查生命周期。</summary>
        /// <param name="action">UI 线程动作。</param>
        private void PostToUi(Action action)
        {
            if (action == null || IsDisposed || Disposing || !IsHandleCreated)
            {
                return;
            }
            try
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    if (!IsDisposed && !Disposing)
                    {
                        action();
                    }
                }));
            }
            catch (ObjectDisposedException)
            {
                // 窗体在后台任务完成前关闭，安全忽略回写。
                }
            catch (InvalidOperationException)
            {
                // 句柄正在销毁，安全忽略本次回写。
                }
        }

        /// <summary>弹出明确的中文错误对话框，不破坏主窗口状态。</summary>
        /// <param name="title">错误标题。</param>
        /// <param name="message">错误详情。</param>
        private void ShowError(string title, string message)
        {
            string body = string.IsNullOrEmpty(message) ? T("common.unknown") : message;
            MessageBox.Show(this, body, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        /// <summary>提取最内层异常消息，避免向用户展示冗长堆栈。</summary>
        /// <param name="ex">异常。</param>
        /// <returns>可读中文消息。</returns>
        private static string DescribeException(Exception ex)
        {
            Exception current = ex;
            while (current != null && current.InnerException != null)
            {
                current = current.InnerException;
            }
            return current == null ? string.Empty : current.Message;
        }

        /// <summary>保存语言、主题、游戏目录、安装模式、自动扫描与方案槽位。</summary>
        private void PersistSettings()
        {
            _appConfig.GameDir = _gameDir == null ? string.Empty : _gameDir;
            _appConfig.InstallToGameMods = _config.Meta.InstallToGameMods;
            _appConfig.OutputDir = _config.Meta.OutputDir == null
                ? string.Empty : _config.Meta.OutputDir;
            _appConfig.Language = _language;
            _appConfig.Theme = UiTheme.CurrentThemeName;
            AppConfig settings = _appConfig.Clone();
            if (_appConfig.CustomProfiles == null)
            {
                settings.CustomProfiles = new List<SavedProfileSlot>();
            }
            _configStore.Save(settings);
        }

        /// <summary>读取本地化文本。</summary>
        /// <param name="key">键。</param>
        /// <returns>本地化文本。</returns>
        private string T(string key)
        {
            return Localization.Get(_language, key);
        }

        /// <summary>把 M1..M7 模块代码映射为 Haze 分段索引。</summary>
        /// <param name="mode">Haze 模式。</param>
        /// <returns>分段索引。</returns>
        private static int HazeModeIndex(string mode)
        {
            if (string.Equals(mode, "push", StringComparison.Ordinal))
            {
                return 1;
            }
            if (string.Equals(mode, "disable", StringComparison.Ordinal))
            {
                return 2;
            }
            return 0;
        }

        /// <summary>把 Haze 分段索引映射为配置值。</summary>
        /// <param name="index">分段索引。</param>
        /// <returns>Haze 模式。</returns>
        private static string HazeModeValue(int index)
        {
            if (index == 1)
            {
                return "push";
            }
            if (index == 2)
            {
                return "disable";
            }
            return "vanilla";
        }

        /// <summary>把 Ocean 分段索引映射为配置值。</summary>
        /// <param name="mode">Ocean 模式。</param>
        /// <returns>分段索引。</returns>
        private static int OceanModeIndex(string mode)
        {
            if (string.Equals(mode, "light", StringComparison.Ordinal))
            {
                return 1;
            }
            if (string.Equals(mode, "calm", StringComparison.Ordinal))
            {
                return 2;
            }
            return 0;
        }

        /// <summary>把 Ocean 分段索引映射为配置值。</summary>
        /// <param name="index">分段索引。</param>
        /// <returns>Ocean 模式。</returns>
        private static string OceanModeValue(int index)
        {
            if (index == 1)
            {
                return "light";
            }
            if (index == 2)
            {
                return "calm";
            }
            return "vanilla";
        }

        /// <summary>判断文本是否为 M1..M7。</summary>
        /// <param name="code">模块代码。</param>
        /// <returns>合法时返回 true。</returns>
        private static bool IsModuleCode(string code)
        {
            return string.Equals(code, "M1", StringComparison.Ordinal)
                || string.Equals(code, "M2", StringComparison.Ordinal)
                || string.Equals(code, "M3", StringComparison.Ordinal)
                || string.Equals(code, "M4", StringComparison.Ordinal)
                || string.Equals(code, "M5", StringComparison.Ordinal)
                || string.Equals(code, "M6", StringComparison.Ordinal)
                || string.Equals(code, "M7", StringComparison.Ordinal);
        }

        /// <summary>递归统计可写控件数量，用于验证 M7 纯只读。</summary>
        /// <param name="parent">父控件。</param>
        /// <param name="count">累计数量。</param>
        private static void CountWriterControls(Control parent, ref int count)
        {
            for (int index = 0; index < parent.Controls.Count; index++)
            {
                Control child = parent.Controls[index];
                // 只读查看按钮明确排除：M7 的“刷新体检 / 只读打开目录”绝不写盘。
                bool readOnlyViewer = child is ReadOnlyActionButton;
                if (!readOnlyViewer
                    && (child is ToggleSwitch
                        || child is PrecisionSliderRow
                        || child is NumericUpDown
                        || child is TextBox
                        || child is ComboBox
                        || child is CheckBox
                        || child is RadioButton
                        || child is TrackBar
                        || child is Button))
                {
                    count++;
                }
                CountWriterControls(child, ref count);
            }
        }

        /// <summary>自动检测任务结果，始终为纯数据且不引用任何控件。</summary>
        private sealed class DetectOutcome
        {
            /// <summary>解析出的游戏目录。</summary>
            public string GameDir;

            /// <summary>原始文件版本。</summary>
            public string RawVersion;

            /// <summary>规范化展示版本。</summary>
            public string DisplayVersion;

            /// <summary>错误消息。</summary>
            public string Error;
        }

        /// <summary>只读预检任务结果。</summary>
        private sealed class ScanOutcome
        {
            /// <summary>冲突报告。</summary>
            public ConflictScanResult Report;

            /// <summary>计划输出文件数。</summary>
            public int Files;

            /// <summary>计划输出字节数。</summary>
            public long Bytes;

            /// <summary>解析出的游戏目录。</summary>
            public string GameDir;

            /// <summary>错误消息。</summary>
            public string Error;
        }

        /// <summary>生成发布任务结果。</summary>
        private sealed class PublishOutcome
        {
            /// <summary>发布结果。</summary>
            public PublishResult Result;

            /// <summary>解析出的游戏目录。</summary>
            public string GameDir;

            /// <summary>错误消息。</summary>
            public string Error;
        }
    }
}

