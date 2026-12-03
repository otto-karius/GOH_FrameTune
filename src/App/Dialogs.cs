using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using GohFrameTune.Core;

namespace GohFrameTune.App
{
    /// <summary>分享码对话框的工作模式；GUI 不再提供 JSON 导入或导出。</summary>
    public enum ShareCodeDialogMode
    {
        /// <summary>从 GOHFT2/GOHFT1 分享码导入。</summary>
        Import,

        /// <summary>导出 GOHFT2 分享码。</summary>
        Export
    }

    /// <summary>
    /// GOHFT2 / GOHFT1 分享码导入导出对话框。
    /// 导入失败只在本对话框内提示，绝不修改主窗口中的当前配置。
    /// </summary>
    public class ShareCodeDialog : Form
    {
        private const int MaxTransferBytes = 4 * 1024 * 1024;

        private readonly ShareCodeDialogMode _mode;

        private readonly string _language;

        private readonly FrameTuneConfig _current;

        private readonly TextBox _textBox;

        private readonly Label _statusLabel;

        private readonly ActionButton _primaryButton;

        private readonly ActionButton _fileButton;

        private readonly ActionButton _copyButton;

        /// <summary>构造时读取的 DPI 缩放比例，用于全部绝对尺寸。</summary>
        private float _dpiScale = 1.0f;

        /// <summary>创建指定模式的分享码导入或导出对话框。</summary>
        /// <param name="mode">工作模式。</param>
        /// <param name="language">界面语言。</param>
        /// <param name="current">导出时使用的配置副本。</param>
        public ShareCodeDialog(
            ShareCodeDialogMode mode, string language, FrameTuneConfig current)
        {
            _mode = mode;
            _language = Localization.NormalizeLanguage(language);
            _current = current == null ? null : current.Clone();
            if (IsExport && _current == null)
            {
                throw new ArgumentNullException("current", "导出配置不能为空");
            }
            UiTheme.ApplyForm(this);
            Screen targetScreen = UiTheme.GetTargetScreen(null);
            _dpiScale = targetScreen == null
                ? 1.0f : UiTheme.GetDpiScaleForScreen(targetScreen);
            Text = T(TitleKey);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Rectangle workingArea = targetScreen == null
                ? Rectangle.Empty : targetScreen.WorkingArea;
            AdaptiveWindowMetrics metrics = UiTheme.ClampMetricsToWorkingRatio(
                UiTheme.ComputeAdaptiveWindowMetrics(
                    workingArea, _dpiScale,
                    740, 520, 640, 450, false, 740, 520),
                workingArea, 0.92);
            ClientSize = metrics.InitialSize;
            MinimumSize = metrics.MinimumSize;
            Padding = new Padding(0);
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 5;
            root.BackColor = UiTheme.Canvas;
            root.Padding = new Padding(0);
            root.Margin = new Padding(0);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(3)));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(82)));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(26)));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(58)));
            Panel accent = new Panel();
            accent.Dock = DockStyle.Fill;
            accent.BackColor = IsImport ? UiTheme.Primary : UiTheme.Copper;
            accent.Margin = new Padding(0);
            root.Controls.Add(accent, 0, 0);
            root.Controls.Add(BuildHeader(), 0, 1);
            _textBox = UiTheme.CreateReadOnlyMonoBox(string.Empty, true);
            _textBox.ReadOnly = !IsImport;
            _textBox.WordWrap = false;
            _textBox.ScrollBars = ScrollBars.Both;
            _textBox.AcceptsReturn = true;
            _textBox.AcceptsTab = false;
            _textBox.Dock = DockStyle.Fill;
            _textBox.Margin = SP(20, 6, 20, 4);
            _textBox.TextChanged += TextChangedHandler;
            root.Controls.Add(_textBox, 0, 2);
            _statusLabel = new Label();
            _statusLabel.Dock = DockStyle.Fill;
            _statusLabel.Font = UiTheme.Caption;
            _statusLabel.ForeColor = UiTheme.TextMuted;
            _statusLabel.BackColor = Color.Transparent;
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            _statusLabel.Margin = SP(22, 0, 22, 0);
            _statusLabel.AutoEllipsis = true;
            root.Controls.Add(_statusLabel, 0, 3);
            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.RightToLeft;
            actions.WrapContents = false;
            actions.BackColor = UiTheme.Card;
            actions.Padding = SP(20, 10, 20, 10);
            actions.Margin = new Padding(0);
            _primaryButton = NewButton(
                IsImport ? T("dialog.json.import") : T("dialog.json.copy"),
                ActionButtonStyle.Primary, 136);
            _primaryButton.Click += PrimaryClicked;
            _copyButton = NewButton(
                T("dialog.json.copy"), ActionButtonStyle.Secondary, 122);
            _copyButton.Visible = false;
            _copyButton.Click += CopyClicked;
            _fileButton = NewButton(
                IsImport ? T("dialog.json.load_file") : T("dialog.json.save_file"),
                ActionButtonStyle.Secondary, 142);
            _fileButton.Click += FileClicked;
            ActionButton close = NewButton(
                IsImport ? T("common.cancel") : T("common.close"),
                ActionButtonStyle.Ghost, 92);
            close.DialogResult = DialogResult.Cancel;
            actions.Controls.Add(_primaryButton);
            actions.Controls.Add(_copyButton);
            actions.Controls.Add(_fileButton);
            actions.Controls.Add(close);
            root.Controls.Add(actions, 0, 4);
            Controls.Add(root);
            AcceptButton = _primaryButton;
            CancelButton = close;
            if (IsExport)
            {
                PopulateExport();
                _statusLabel.ForeColor = UiTheme.TextMuted;
                _statusLabel.Text = T("dialog.json.privacy_hint");
            }
            else
            {
                _statusLabel.Text = T("dialog.json.import_hint");
            }
        }

        /// <summary>导入成功后还原出的配置；导出或未确认时为 null。</summary>
        public FrameTuneConfig ResultConfig { get; private set; }

        /// <summary>跨屏 DPI 变化时重新钳制窗口边界，避免底栏按钮移出屏幕。</summary>
        /// <param name="m">Windows 消息。</param>
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x02E0)
            {
                base.WndProc(ref m);
                _dpiScale = UiTheme.HandleFixedDialogDpiChanged(
                    this, m, _dpiScale, 740, 520, 640, 450);
                return;
            }
            base.WndProc(ref m);
        }

        private bool IsImport
        {
            get { return _mode == ShareCodeDialogMode.Import; }
        }

        private bool IsExport
        {
            get { return !IsImport; }
        }

        private string TitleKey
        {
            get
            {
                return IsImport
                    ? "dialog.json.import_code.title" : "dialog.json.export_code.title";
            }
        }

        private string DescriptionKey
        {
            get
            {
                return IsImport
                    ? "dialog.json.import_code.desc" : "dialog.json.export_code.desc";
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

        /// <summary>读取当前语言的界面文本。</summary>
        /// <param name="key">本地化键。</param>
        /// <returns>本地化文本。</returns>
        private string T(string key)
        {
            return Localization.Get(_language, key);
        }

        /// <summary>构造顶部标题与说明区域。</summary>
        /// <returns>已配置的面板。</returns>
        private Panel BuildHeader()
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            header.BackColor = UiTheme.Card;
            header.Margin = new Padding(0);
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.BackColor = UiTheme.Card;
            layout.Padding = SP(20, 10, 24, 8);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(34)));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Label title = UiTheme.CreateLabel(
                T(TitleKey), UiTheme.CardTitle, UiTheme.Text);
            title.Dock = DockStyle.Fill;
            title.TextAlign = ContentAlignment.MiddleLeft;
            title.AutoSize = false;
            Label description = UiTheme.CreateLabel(
                T(DescriptionKey), UiTheme.Caption, UiTheme.TextMuted);
            description.Dock = DockStyle.Fill;
            description.AutoSize = false;
            description.TextAlign = ContentAlignment.TopLeft;
            description.AutoEllipsis = true;
            layout.Controls.Add(title, 0, 0);
            layout.Controls.Add(description, 0, 1);
            header.Controls.Add(layout);
            return header;
        }

        /// <summary>创建统一尺寸的动作按钮。</summary>
        /// <param name="text">按钮文本。</param>
        /// <param name="style">按钮样式。</param>
        /// <param name="width">按钮宽度。</param>
        /// <returns>已配置按钮。</returns>
        private ActionButton NewButton(
            string text, ActionButtonStyle style, int width)
        {
            ActionButton button = new ActionButton();
            button.Text = text;
            button.Style = style;
            button.Width = S(width);
            button.Height = S(34);
            button.Margin = SP(6, 0, 0, 0);
            return button;
        }

        /// <summary>把当前配置编码为 GOHFT2 分享码并填入文本框。</summary>
        private void PopulateExport()
        {
            if (_current == null)
            {
                return;
            }
            _textBox.Text = Presets.EncodeShareCode(_current);
        }

        /// <summary>处理主按钮：导入校验或复制导出内容。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void PrimaryClicked(object sender, EventArgs e)
        {
            if (IsExport)
            {
                CopyClicked(sender, e);
                return;
            }
            try
            {
                string text = _textBox.Text == null
                    ? string.Empty : _textBox.Text.Trim();
                FrameTuneConfig parsed = Presets.DecodeShareCode(text);
                ConfigValidator.Validate(parsed);
                ResultConfig = parsed;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                ShowFailure(T("dialog.json.invalid_title"), ex);
            }
        }

        /// <summary>复制文本到剪贴板并给出明确状态。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void CopyClicked(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(_textBox.Text))
                {
                    return;
                }
                Clipboard.SetText(_textBox.Text);
                SetStatus(T("dialog.json.copied"), UiTheme.Primary);
            }
            catch (Exception ex)
            {
                SetStatus(T("dialog.json.copy_failed") + " " + ex.Message, UiTheme.Danger);
            }
        }

        /// <summary>从文件读取或保存到文件。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void FileClicked(object sender, EventArgs e)
        {
            if (IsImport)
            {
                LoadFromFile();
            }
            else
            {
                SaveToFile();
            }
        }

        /// <summary>严格 UTF-8 读取分享码文本，大小受限。</summary>
        private void LoadFromFile()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = T("dialog.json.load_file");
                dialog.Filter = T("dialog.json.file_filter");
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                try
                {
                    long length = new FileInfo(dialog.FileName).Length;
                    if (length > MaxTransferBytes)
                    {
                        throw new InvalidOperationException(T("dialog.json.file_too_large"));
                    }
                    byte[] raw = File.ReadAllBytes(dialog.FileName);
                    string text = GemParser.DecodeUtf8(raw);
                    _textBox.Text = text;
                    SetStatus(T("dialog.json.file_loaded"), UiTheme.Primary);
                }
                catch (Exception ex)
                {
                    ShowFailure(T("dialog.json.read_failed"), ex);
                }
            }
        }

        /// <summary>把当前文本以无 BOM UTF-8 原子写入文件。</summary>
        private void SaveToFile()
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = T("dialog.json.save_file");
                dialog.Filter = T("dialog.json.file_filter");
                dialog.AddExtension = true;
                dialog.DefaultExt = "txt";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                try
                {
                    string text = _textBox.Text == null ? string.Empty : _textBox.Text;
                    ManifestService.WriteTextAtomic(dialog.FileName, text);
                    SetStatus(T("dialog.json.saved"), UiTheme.Primary);
                }
                catch (Exception ex)
                {
                    ShowFailure(T("dialog.json.write_failed"), ex);
                }
            }
        }

        /// <summary>在对话框内显示错误，绝不弹出会破坏主窗口的未处理异常。</summary>
        /// <param name="title">错误标题。</param>
        /// <param name="ex">异常。</param>
        private void ShowFailure(string title, Exception ex)
        {
            string message = ex == null ? string.Empty : ex.Message;
            SetStatus(message, UiTheme.Danger);
            MessageBox.Show(
                this, message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        /// <summary>更新底部状态行。</summary>
        /// <param name="text">状态文本。</param>
        /// <param name="color">状态颜色。</param>
        private void SetStatus(string text, Color color)
        {
            _statusLabel.Text = text == null ? string.Empty : text;
            _statusLabel.ForeColor = color;
        }

        /// <summary>用户编辑导入文本时清除旧错误提示。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void TextChangedHandler(object sender, EventArgs e)
        {
            if (IsImport && _statusLabel.ForeColor == UiTheme.Danger)
            {
                _statusLabel.ForeColor = UiTheme.TextMuted;
                _statusLabel.Text = T("dialog.json.import_hint");
            }
        }
    }

    /// <summary>
    /// 确认成功对话框：展示绝对路径、安装模式、文件数、字节数、内容树 SHA-256
    /// 与覆盖状态，并提供“打开目标目录”按钮。
    /// </summary>
    public sealed class PublishSuccessDialog : Form
    {
        private readonly PublishResult _result;

        private readonly string _language;

        /// <summary>构造时读取的 DPI 缩放比例，用于全部绝对尺寸。</summary>
        private float _dpiScale = 1.0f;

        /// <summary>使用确认结果构造成功对话框。</summary>
        /// <param name="result">确认结果。</param>
        /// <param name="language">界面语言。</param>
        public PublishSuccessDialog(PublishResult result, string language)
        {
            if (result == null)
            {
                throw new ArgumentNullException("result");
            }
            _result = result;
            _language = Localization.NormalizeLanguage(language);
            UiTheme.ApplyForm(this);
            Screen targetScreen = UiTheme.GetTargetScreen(null);
            _dpiScale = targetScreen == null
                ? 1.0f : UiTheme.GetDpiScaleForScreen(targetScreen);
            Text = T("dialog.publish.title");
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Rectangle workingArea = targetScreen == null
                ? Rectangle.Empty : targetScreen.WorkingArea;
            AdaptiveWindowMetrics metrics = UiTheme.ClampMetricsToWorkingRatio(
                UiTheme.ComputeAdaptiveWindowMetrics(
                    workingArea, _dpiScale,
                    700, 448, 620, 420, false, 700, 448),
                workingArea, 0.92);
            ClientSize = metrics.InitialSize;
            MinimumSize = metrics.MinimumSize;
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 4;
            root.BackColor = UiTheme.Canvas;
            root.Padding = new Padding(0);
            root.Margin = new Padding(0);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(3)));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(88)));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(58)));
            Panel accent = new Panel();
            accent.Dock = DockStyle.Fill;
            accent.BackColor = UiTheme.Success;
            accent.Margin = new Padding(0);
            root.Controls.Add(accent, 0, 0);
            root.Controls.Add(BuildHeader(), 0, 1);
            root.Controls.Add(BuildDetails(), 0, 2);
            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.RightToLeft;
            actions.WrapContents = false;
            actions.BackColor = UiTheme.Card;
            actions.Padding = SP(20, 10, 20, 10);
            actions.Margin = new Padding(0);
            ActionButton close = new ActionButton();
            close.Text = T("common.close");
            close.Style = ActionButtonStyle.Secondary;
            close.Width = S(96);
            close.Height = S(34);
            close.Margin = SP(6, 0, 0, 0);
            close.DialogResult = DialogResult.OK;
            ActionButton open = new ActionButton();
            open.Text = T("dialog.publish.open");
            open.Style = ActionButtonStyle.Primary;
            open.Width = S(160);
            open.Height = S(34);
            open.Margin = SP(6, 0, 0, 0);
            open.Click += OpenClicked;
            actions.Controls.Add(close);
            actions.Controls.Add(open);
            root.Controls.Add(actions, 0, 3);
            Controls.Add(root);
            AcceptButton = close;
            CancelButton = close;
        }

        /// <summary>跨屏 DPI 变化时重新钳制窗口边界，避免底栏按钮移出屏幕。</summary>
        /// <param name="m">Windows 消息。</param>
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x02E0)
            {
                base.WndProc(ref m);
                _dpiScale = UiTheme.HandleFixedDialogDpiChanged(
                    this, m, _dpiScale, 700, 448, 620, 420);
                return;
            }
            base.WndProc(ref m);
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

        /// <summary>构造成功标题区域。</summary>
        /// <returns>标题面板。</returns>
        private Panel BuildHeader()
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            header.BackColor = UiTheme.Card;
            header.Margin = new Padding(0);
            Label title = UiTheme.CreateLabel(
                T("dialog.publish.title"), UiTheme.PageTitle, UiTheme.Text);
            title.AutoSize = false;
            title.SetBounds(S(22), S(14), S(640), S(32));
            Label subtitle = UiTheme.CreateLabel(
                T("dialog.publish.subtitle"), UiTheme.Caption, UiTheme.TextMuted);
            subtitle.AutoSize = false;
            subtitle.SetBounds(S(23), S(49), S(640), S(22));
            StatusBadge badge = new StatusBadge();
            badge.Text = T("dialog.publish.title");
            badge.Style = BadgeStyle.Success;
            badge.ShowDot = false;
            badge.AutoSize = false;
            badge.SetBounds(S(540), S(17), S(136), S(26));
            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            header.Controls.Add(badge);
            header.Resize += delegate
            {
                badge.Left = Math.Max(
                    S(20), header.ClientSize.Width - badge.Width - S(24));
                badge.Top = S(17);
            };
            return header;
        }

        /// <summary>构造确认详情表格。</summary>
        /// <returns>详情面板。</returns>
        private Panel BuildDetails()
        {
            Panel panel = new Panel();
            panel.Dock = DockStyle.Fill;
            panel.BackColor = UiTheme.Canvas;
            panel.Padding = SP(20, 10, 20, 4);
            panel.Margin = new Padding(0);
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.RowCount = 6;
            grid.BackColor = UiTheme.Card;
            grid.Padding = SP(16, 10, 16, 10);
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(130)));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int index = 0; index < 6; index++)
            {
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, S(30)));
            }
            AddRow(grid, 0, T("dialog.publish.target"),
                _result.TargetDirectory, true);
            AddRow(grid, 1, T("dialog.publish.mode"),
                _result.InstallToGameMods
                    ? T("install_mode.game_mods") : T("install_mode.custom_output"),
                false);
            AddRow(grid, 2, T("dialog.publish.files"),
                _result.FileCount.ToString("N0"), false);
            AddRow(grid, 3, T("dialog.publish.bytes"),
                UiTheme.FormatBytes(_result.TotalBytes), false);
            AddRow(grid, 4, T("dialog.publish.hash"),
                _result.TreeSha256, true);
            AddRow(grid, 5, T("dialog.publish.replaced"),
                _result.ReplacedExisting
                    ? T("dialog.publish.replaced_yes") : T("dialog.publish.replaced_no"),
                false);
            panel.Controls.Add(grid);
            return panel;
        }

        /// <summary>向详情网格添加一行标签与值。</summary>
        /// <param name="grid">目标网格。</param>
        /// <param name="row">行索引。</param>
        /// <param name="label">标签文本。</param>
        /// <param name="value">值文本。</param>
        /// <param name="mono">是否使用等宽只读输入框。</param>
        private void AddRow(
            TableLayoutPanel grid, int row, string label, string value, bool mono)
        {
            Label caption = UiTheme.CreateLabel(label, UiTheme.Body, UiTheme.TextMuted);
            caption.Dock = DockStyle.Fill;
            caption.AutoSize = false;
            caption.TextAlign = ContentAlignment.MiddleLeft;
            caption.Margin = SP(0, 0, 8, 0);
            grid.Controls.Add(caption, 0, row);
            if (mono)
            {
                TextBox box = UiTheme.CreateReadOnlyMonoBox(value, false);
                box.Dock = DockStyle.Fill;
                box.Margin = SP(0, 2, 0, 2);
                grid.Controls.Add(box, 1, row);
            }
            else
            {
                Label content = UiTheme.CreateLabel(value, UiTheme.Body, UiTheme.Text);
                content.Dock = DockStyle.Fill;
                content.AutoSize = false;
                content.TextAlign = ContentAlignment.MiddleLeft;
                content.AutoEllipsis = true;
                content.Margin = new Padding(0);
                grid.Controls.Add(content, 1, row);
            }
        }

        /// <summary>在资源管理器中打开确认目标目录。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void OpenClicked(object sender, EventArgs e)
        {
            try
            {
                if (!Directory.Exists(_result.TargetDirectory))
                {
                    throw new DirectoryNotFoundException(_result.TargetDirectory);
                }
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = "explorer.exe";
                info.Arguments = "\"" + _result.TargetDirectory + "\"";
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this, T("dialog.publish.open_failed") + "\r\n" + ex.Message,
                    T("common.error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    /// <summary>
    /// 本工具托管 Mod 的安全清理对话框。
    /// 只列出 AtomicPublisher.ListManagedMods 认可的目录，外源 Mod 自动跳过。
    /// </summary>
    public sealed class ManagedModsCleanupDialog : Form
    {
        private readonly string _gameDir;

        private readonly string _language;

        private readonly CheckedListBox _list;

        private readonly Label _status;

        private readonly ActionButton _removeButton;

        /// <summary>构造时读取的 DPI 缩放比例，用于全部绝对尺寸。</summary>
        private float _dpiScale = 1.0f;

        /// <summary>使用已验证的游戏目录构造安全清理对话框。</summary>
        /// <param name="gameDir">游戏根目录。</param>
        /// <param name="language">界面语言。</param>
        public ManagedModsCleanupDialog(string gameDir, string language)
        {
            _gameDir = gameDir == null ? string.Empty : gameDir;
            _language = Localization.NormalizeLanguage(language);
            UiTheme.ApplyForm(this);
            Screen targetScreen = UiTheme.GetTargetScreen(null);
            _dpiScale = targetScreen == null
                ? 1.0f : UiTheme.GetDpiScaleForScreen(targetScreen);
            Text = T("dialog.cleanup.title");
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Rectangle workingArea = targetScreen == null
                ? Rectangle.Empty : targetScreen.WorkingArea;
            AdaptiveWindowMetrics metrics = UiTheme.ClampMetricsToWorkingRatio(
                UiTheme.ComputeAdaptiveWindowMetrics(
                    workingArea, _dpiScale,
                    760, 520, 680, 460, false, 760, 520),
                workingArea, 0.92);
            ClientSize = metrics.InitialSize;
            MinimumSize = metrics.MinimumSize;
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 5;
            root.BackColor = UiTheme.Canvas;
            root.Padding = new Padding(0);
            root.Margin = new Padding(0);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(3)));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(82)));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(28)));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(58)));
            Panel accent = new Panel();
            accent.Dock = DockStyle.Fill;
            accent.BackColor = UiTheme.Copper;
            accent.Margin = new Padding(0);
            root.Controls.Add(accent, 0, 0);
            root.Controls.Add(BuildHeader(), 0, 1);
            _list = new CheckedListBox();
            _list.Dock = DockStyle.Fill;
            _list.CheckOnClick = true;
            _list.Font = UiTheme.Body;
            _list.BackColor = UiTheme.InputBack;
            _list.ForeColor = UiTheme.Text;
            _list.BorderStyle = BorderStyle.FixedSingle;
            _list.IntegralHeight = false;
            _list.Margin = SP(20, 6, 20, 4);
            root.Controls.Add(_list, 0, 2);
            _status = new Label();
            _status.Dock = DockStyle.Fill;
            _status.Font = UiTheme.Caption;
            _status.ForeColor = UiTheme.TextMuted;
            _status.BackColor = Color.Transparent;
            _status.TextAlign = ContentAlignment.MiddleLeft;
            _status.Margin = SP(22, 0, 22, 0);
            _status.AutoEllipsis = true;
            root.Controls.Add(_status, 0, 3);
            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.RightToLeft;
            actions.WrapContents = false;
            actions.BackColor = UiTheme.Card;
            actions.Padding = SP(20, 10, 20, 10);
            actions.Margin = new Padding(0);
            _removeButton = new ActionButton();
            _removeButton.Text = T("dialog.cleanup.remove");
            _removeButton.Style = ActionButtonStyle.Warning;
            _removeButton.Width = S(190);
            _removeButton.Height = S(34);
            _removeButton.Margin = SP(6, 0, 0, 0);
            _removeButton.Click += RemoveClicked;
            ActionButton cancel = new ActionButton();
            cancel.Text = T("common.cancel");
            cancel.Style = ActionButtonStyle.Ghost;
            cancel.Width = S(92);
            cancel.Height = S(34);
            cancel.Margin = SP(6, 0, 0, 0);
            cancel.DialogResult = DialogResult.Cancel;
            ActionButton refresh = new ActionButton();
            refresh.Text = T("dialog.cleanup.refresh");
            refresh.Style = ActionButtonStyle.Secondary;
            refresh.Width = S(112);
            refresh.Height = S(34);
            refresh.Margin = SP(6, 0, 0, 0);
            refresh.Click += RefreshClicked;
            actions.Controls.Add(_removeButton);
            actions.Controls.Add(cancel);
            actions.Controls.Add(refresh);
            root.Controls.Add(actions, 0, 4);
            Controls.Add(root);
            CancelButton = cancel;
            RefreshList();
        }

        /// <summary>跨屏 DPI 变化时重新钳制窗口边界，避免底栏按钮移出屏幕。</summary>
        /// <param name="m">Windows 消息。</param>
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x02E0)
            {
                base.WndProc(ref m);
                _dpiScale = UiTheme.HandleFixedDialogDpiChanged(
                    this, m, _dpiScale, 760, 520, 680, 460);
                return;
            }
            base.WndProc(ref m);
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

        /// <summary>构造警告标题区域。</summary>
        /// <returns>标题面板。</returns>
        private Panel BuildHeader()
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            header.BackColor = UiTheme.Card;
            header.Margin = new Padding(0);
            Label title = UiTheme.CreateLabel(
                T("dialog.cleanup.title"), UiTheme.PageTitle, UiTheme.Text);
            title.AutoSize = false;
            title.SetBounds(S(22), S(13), S(700), S(32));
            title.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            Label subtitle = UiTheme.CreateLabel(
                T("dialog.cleanup.subtitle"), UiTheme.Caption, UiTheme.Copper);
            subtitle.AutoSize = false;
            subtitle.SetBounds(S(23), S(46), S(700), S(30));
            subtitle.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            return header;
        }

        /// <summary>返回本地 mods 根目录。</summary>
        /// <returns>绝对路径或空字符串。</returns>
        private string ModsRoot
        {
            get
            {
                if (string.IsNullOrEmpty(_gameDir))
                {
                    return string.Empty;
                }
                try
                {
                    return Path.Combine(_gameDir, "mods");
                }
                catch (Exception)
                {
                    return string.Empty;
                }
            }
        }

        /// <summary>重新加载有效托管 Mod 列表。</summary>
        private void RefreshList()
        {
            _list.Items.Clear();
            string root = ModsRoot;
            List<string> mods = AtomicPublisher.ListManagedMods(root);
            for (int index = 0; index < mods.Count; index++)
            {
                _list.Items.Add(new ManagedModEntry(mods[index]), true);
            }
            _removeButton.Enabled = mods.Count > 0;
            if (string.IsNullOrEmpty(root))
            {
                _status.ForeColor = UiTheme.Copper;
                _status.Text = T("dialog.cleanup.no_game");
            }
            else if (mods.Count == 0)
            {
                _status.ForeColor = UiTheme.TextMuted;
                _status.Text = T("status.no_managed_mods");
            }
            else
            {
                _status.ForeColor = UiTheme.TextMuted;
                _status.Text = string.Format(
                    T("dialog.cleanup.count"), mods.Count, root);
            }
        }

        /// <summary>刷新按钮事件。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void RefreshClicked(object sender, EventArgs e)
        {
            RefreshList();
        }

        /// <summary>二次确认后逐个安全删除勾选的托管目录。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void RemoveClicked(object sender, EventArgs e)
        {
            List<ManagedModEntry> selected = new List<ManagedModEntry>();
            for (int index = 0; index < _list.Items.Count; index++)
            {
                if (_list.GetItemChecked(index))
                {
                    ManagedModEntry entry = _list.Items[index] as ManagedModEntry;
                    if (entry != null)
                    {
                        selected.Add(entry);
                    }
                }
            }
            if (selected.Count == 0)
            {
                _status.ForeColor = UiTheme.Copper;
                _status.Text = T("dialog.cleanup.none_selected");
                return;
            }
            string names = string.Empty;
            for (int index = 0; index < selected.Count; index++)
            {
                if (index > 0)
                {
                    names += "\r\n";
                }
                names += "· " + selected[index].Name;
            }
            DialogResult confirm = MessageBox.Show(
                this,
                string.Format(T("dialog.cleanup.confirm"), selected.Count)
                + "\r\n\r\n" + names,
                T("dialog.cleanup.confirm_title"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (confirm != DialogResult.Yes)
            {
                return;
            }
            int removed = 0;
            List<string> failures = new List<string>();
            for (int index = 0; index < selected.Count; index++)
            {
                try
                {
                    AtomicPublisher.RemoveManagedMod(selected[index].Directory);
                    removed++;
                }
                catch (Exception ex)
                {
                    failures.Add(selected[index].Name + "：" + ex.Message);
                }
            }
            RefreshList();
            if (failures.Count == 0)
            {
                _status.ForeColor = UiTheme.Success;
                _status.Text = string.Format(T("dialog.cleanup.done"), removed);
                MessageBox.Show(
                    this, string.Format(T("dialog.cleanup.done"), removed),
                    T("common.info"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                _status.ForeColor = UiTheme.Danger;
                _status.Text = string.Format(
                    T("dialog.cleanup.partial"), removed, failures.Count);
                MessageBox.Show(
                    this, _status.Text + "\r\n\r\n" + string.Join("\r\n", failures.ToArray()),
                    T("dialog.cleanup.failed"), MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        /// <summary>CheckedListBox 中显示的托管 Mod 条目。</summary>
        private sealed class ManagedModEntry
        {
            /// <summary>保存绝对目录。</summary>
            /// <param name="directory">托管 Mod 目录。</param>
            public ManagedModEntry(string directory)
            {
                Directory = directory;
                Name = Path.GetFileName(directory);
            }

            /// <summary>显示名称。</summary>
            public string Name { get; private set; }

            /// <summary>绝对目录。</summary>
            public string Directory { get; private set; }

            /// <summary>返回列表显示文本。</summary>
            /// <returns>名称与目录。</returns>
            public override string ToString()
            {
                return Name + "    " + Directory;
            }
        }
    }

    /// <summary>
    /// 单行自定义方案名称输入弹窗；校验非空、单行且不超过 40 个字符。
    /// </summary>
    public sealed class ProfileNameDialog : Form
    {
        private readonly string _language;

        private readonly TextBox _nameBox;

        private readonly Label _error;

        private float _dpiScale = 1.0f;

        /// <summary>创建方案名称输入对话框。</summary>
        /// <param name="language">界面语言。</param>
        /// <param name="initialName">初始名称。</param>
        public ProfileNameDialog(string language, string initialName)
        {
            _language = Localization.NormalizeLanguage(language);
            UiTheme.ApplyForm(this);
            Screen targetScreen = UiTheme.GetTargetScreen(null);
            _dpiScale = targetScreen == null
                ? 1.0f : UiTheme.GetDpiScaleForScreen(targetScreen);
            Text = T("profile.slot.save_title");
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Rectangle workingArea = targetScreen == null
                ? Rectangle.Empty : targetScreen.WorkingArea;
            AdaptiveWindowMetrics metrics = UiTheme.ClampMetricsToWorkingRatio(
                UiTheme.ComputeAdaptiveWindowMetrics(
                    workingArea, _dpiScale,
                    480, 214, 420, 200, false, 480, 214),
                workingArea, 0.92);
            ClientSize = metrics.InitialSize;
            MinimumSize = metrics.MinimumSize;
            Padding = new Padding(0);
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 4;
            root.BackColor = UiTheme.Card;
            root.Padding = SP(22, 16, 22, 14);
            root.Margin = new Padding(0);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(28)));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(42)));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(28)));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Label title = UiTheme.CreateLabel(
                T("profile.slot.save_title"), UiTheme.SectionTitle, UiTheme.Text);
            title.Dock = DockStyle.Fill;
            title.AutoSize = false;
            title.TextAlign = ContentAlignment.MiddleLeft;
            _nameBox = UiTheme.CreateTextBox(
                initialName == null ? string.Empty : initialName);
            _nameBox.Dock = DockStyle.Fill;
            _nameBox.Margin = SP(0, 4, 0, 4);
            _nameBox.MaxLength = SavedProfileSlot.MaxNameLength;
            _nameBox.KeyDown += NameKeyDown;
            Label hint = UiTheme.CreateLabel(
                T("profile.slot.save_hint"), UiTheme.Caption, UiTheme.TextMuted);
            hint.Dock = DockStyle.Fill;
            hint.AutoSize = false;
            hint.TextAlign = ContentAlignment.MiddleLeft;
            _error = UiTheme.CreateLabel(string.Empty, UiTheme.Caption, UiTheme.Danger);
            _error.Dock = DockStyle.Fill;
            _error.AutoSize = false;
            _error.TextAlign = ContentAlignment.TopLeft;
            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.RightToLeft;
            actions.WrapContents = false;
            actions.BackColor = UiTheme.Card;
            actions.Margin = new Padding(0);
            ActionButton ok = new ActionButton();
            ok.Text = T("common.ok");
            ok.Style = ActionButtonStyle.Primary;
            ok.Width = S(94);
            ok.Height = S(32);
            ok.Margin = SP(6, 0, 0, 0);
            ok.Click += OkClicked;
            ActionButton cancel = new ActionButton();
            cancel.Text = T("common.cancel");
            cancel.Style = ActionButtonStyle.Ghost;
            cancel.Width = S(88);
            cancel.Height = S(32);
            cancel.Margin = new Padding(0);
            cancel.DialogResult = DialogResult.Cancel;
            actions.Controls.Add(ok);
            actions.Controls.Add(cancel);
            root.Controls.Add(title, 0, 0);
            root.Controls.Add(_nameBox, 0, 1);
            root.Controls.Add(hint, 0, 2);
            Panel lower = new Panel();
            lower.Dock = DockStyle.Fill;
            lower.BackColor = UiTheme.Card;
            lower.Margin = new Padding(0);
            actions.Dock = DockStyle.Bottom;
            actions.Height = S(34);
            _error.Dock = DockStyle.Top;
            _error.Height = S(24);
            _error.Padding = new Padding(0, 2, 0, 0);
            lower.Controls.Add(actions);
            lower.Controls.Add(_error);
            root.Controls.Add(lower, 0, 3);
            Controls.Add(root);
            AcceptButton = ok;
            CancelButton = cancel;
            Shown += delegate { _nameBox.Focus(); _nameBox.SelectAll(); };
        }

        /// <summary>确认后的规范化方案名称；取消时为空字符串。</summary>
        public string ProfileName { get; private set; }

        /// <summary>跨屏 DPI 变化时重新钳制窗口边界，避免底栏按钮移出屏幕。</summary>
        /// <param name="m">Windows 消息。</param>
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x02E0)
            {
                base.WndProc(ref m);
                _dpiScale = UiTheme.HandleFixedDialogDpiChanged(
                    this, m, _dpiScale, 480, 214, 420, 200);
                return;
            }
            base.WndProc(ref m);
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

        /// <summary>回车提交名称。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">键盘事件参数。</param>
        private void NameKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                TryAccept();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        /// <summary>确认按钮：校验并关闭。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void OkClicked(object sender, EventArgs e)
        {
            TryAccept();
        }

        /// <summary>执行非空与长度校验，保留对话框直到输入合法。</summary>
        private void TryAccept()
        {
            string raw = _nameBox.Text == null ? string.Empty : _nameBox.Text.Trim();
            if (raw.Length == 0)
            {
                _error.Text = T("profile.slot.name_required");
                _nameBox.Focus();
                return;
            }
            if (raw.Length > SavedProfileSlot.MaxNameLength)
            {
                _error.Text = T("profile.slot.name_too_long");
                _nameBox.Focus();
                return;
            }
            string safe = SavedProfileSlot.SanitizeName(raw);
            if (safe.Length == 0)
            {
                _error.Text = T("profile.slot.name_required");
                _nameBox.Focus();
                return;
            }
            ProfileName = safe;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    /// <summary>
    /// 赞赏支持对话框：用纯白圆角卡片衬托 1024×1024 微信赞赏码，
    /// 在深色主题下保持最高扫码识别率。
    /// </summary>
    public sealed class SponsorDialog : Form
    {
        private const string QrResourceName = "GohFrameTune.Assets.sponsor_qr.jpg";

        private readonly string _language;

        private readonly Image _qrImage;

        private bool _qrDisposed;

        private float _dpiScale = 1.0f;

        /// <summary>创建赞赏支持对话框。</summary>
        /// <param name="language">界面语言。</param>
        public SponsorDialog(string language)
        {
            _language = Localization.NormalizeLanguage(language);
            _qrImage = LoadSponsorQrImage();
            UiTheme.ApplyForm(this);
            Screen targetScreen = UiTheme.GetTargetScreen(null);
            _dpiScale = targetScreen == null
                ? 1.0f : UiTheme.GetDpiScaleForScreen(targetScreen);
            Text = T("sponsor.title");
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Rectangle workingArea = targetScreen == null
                ? Rectangle.Empty : targetScreen.WorkingArea;
            AdaptiveWindowMetrics metrics = UiTheme.ClampMetricsToWorkingRatio(
                UiTheme.ComputeAdaptiveWindowMetrics(
                    workingArea, _dpiScale,
                    560, 686, 500, 620, false, 560, 686),
                workingArea, 0.92);
            ClientSize = metrics.InitialSize;
            MinimumSize = metrics.MinimumSize;
            Padding = new Padding(0);
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 4;
            root.BackColor = UiTheme.Canvas;
            root.Padding = new Padding(0);
            root.Margin = new Padding(0);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(4)));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(116)));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(86)));
            Panel accent = new Panel();
            accent.Dock = DockStyle.Fill;
            accent.BackColor = UiTheme.WarmBorder;
            accent.Margin = new Padding(0);
            root.Controls.Add(accent, 0, 0);
            root.Controls.Add(BuildHeader(), 0, 1);
            SponsorQrCanvas canvas = new SponsorQrCanvas(_qrImage, _language);
            canvas.Dock = DockStyle.Fill;
            canvas.Margin = SP(28, 4, 28, 4);
            root.Controls.Add(canvas, 0, 2);
            root.Controls.Add(BuildFooter(), 0, 3);
            Controls.Add(root);
            CancelButton = null;
        }

        /// <summary>跨屏 DPI 变化时重新钳制窗口边界，避免底栏按钮移出屏幕。</summary>
        /// <param name="m">Windows 消息。</param>
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x02E0)
            {
                base.WndProc(ref m);
                _dpiScale = UiTheme.HandleFixedDialogDpiChanged(
                    this, m, _dpiScale, 560, 686, 500, 620);
                return;
            }
            base.WndProc(ref m);
        }

        /// <summary>
        /// 从程序集资源无损加载 1024×1024 赞赏码；资源缺失时返回 null。
        /// 内部先拷贝到独立 MemoryStream，彻底避免调用方持有已关闭流。
        /// </summary>
        /// <returns>新的独立 Image 或 null。</returns>
        public static Image LoadSponsorQrImage()
        {
            try
            {
                Assembly assembly = typeof(SponsorDialog).Assembly;
                Stream resource = assembly.GetManifestResourceStream(QrResourceName);
                if (resource == null)
                {
                    string[] names = assembly.GetManifestResourceNames();
                    for (int index = 0; index < names.Length; index++)
                    {
                        if (names[index] != null && names[index].EndsWith(
                            "sponsor_qr.jpg", StringComparison.OrdinalIgnoreCase))
                        {
                            resource = assembly.GetManifestResourceStream(names[index]);
                            break;
                        }
                    }
                }
                if (resource == null)
                {
                    return null;
                }
                using (resource)
                using (MemoryStream buffer = new MemoryStream())
                {
                    byte[] chunk = new byte[8192];
                    int read;
                    while ((read = resource.Read(chunk, 0, chunk.Length)) > 0)
                    {
                        buffer.Write(chunk, 0, read);
                    }
                    buffer.Position = 0;
                    // 先完整解码为独立位图，再关闭内存流，彻底杜绝流关闭异常。
                    using (Image decoded = Image.FromStream(buffer))
                    {
                        return new Bitmap(decoded);
                    }
                }
            }
            catch (Exception)
            {
                return null;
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

        /// <summary>构造顶部标题与温和致谢语。</summary>
        /// <returns>标题面板。</returns>
        private Panel BuildHeader()
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            header.BackColor = UiTheme.Canvas;
            header.Margin = new Padding(0);
            Label title = UiTheme.CreateLabel(
                T("sponsor.title"), UiTheme.PageTitle, UiTheme.Text);
            title.AutoSize = false;
            title.SetBounds(S(30), S(22), S(500), S(34));
            Label thanks = UiTheme.CreateLabel(
                T("sponsor.thanks"), UiTheme.Body, UiTheme.TextMuted);
            thanks.AutoSize = false;
            thanks.SetBounds(S(31), S(58), S(500), S(44));
            header.Controls.Add(title);
            header.Controls.Add(thanks);
            return header;
        }

        /// <summary>构造微信提示与关闭按钮区域。</summary>
        /// <returns>底部面板。</returns>
        private Panel BuildFooter()
        {
            Panel footer = new Panel();
            footer.Dock = DockStyle.Fill;
            footer.BackColor = UiTheme.Canvas;
            footer.Margin = new Padding(0);
            Label hint = UiTheme.CreateLabel(
                T("sponsor.wechat_only"), UiTheme.Caption, UiTheme.Copper);
            hint.AutoSize = false;
            hint.SetBounds(S(30), S(12), S(390), S(24));
            hint.TextAlign = ContentAlignment.MiddleLeft;
            ActionButton close = new ActionButton();
            close.Text = T("sponsor.close");
            close.Style = ActionButtonStyle.Secondary;
            close.SetBounds(S(430), S(34), S(100), S(34));
            close.DialogResult = DialogResult.Cancel;
            footer.Controls.Add(hint);
            footer.Controls.Add(close);
            footer.Resize += delegate
            {
                close.Left = Math.Max(
                    S(10), footer.ClientSize.Width - close.Width - S(30));
                close.Top = S(34);
            };
            CancelButton = close;
            return footer;
        }

        /// <summary>释放独立加载的赞赏码图片，避免隐藏窗体未走 FormClosed 时泄漏。</summary>
        /// <param name="disposing">是否释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && !_qrDisposed)
            {
                _qrDisposed = true;
                if (_qrImage != null)
                {
                    _qrImage.Dispose();
                }
            }
            base.Dispose(disposing);
        }

        /// <summary>
        /// 赞赏码画布：白色圆角卡片 + 高质量双三次插值居中绘制，绝不放大失真。
        /// </summary>
        private sealed class SponsorQrCanvas : Control
        {
            private readonly Image _image;

            private readonly string _language;

            /// <summary>创建赞赏码画布。</summary>
            /// <param name="image">已加载的赞赏码；允许为 null。</param>
            /// <param name="language">界面语言。</param>
            public SponsorQrCanvas(Image image, string language)
            {
                _image = image;
                _language = Localization.NormalizeLanguage(language);
                SetStyle(
                    ControlStyles.UserPaint
                    | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer
                    | ControlStyles.ResizeRedraw
                    | ControlStyles.SupportsTransparentBackColor, true);
                DoubleBuffered = true;
                BackColor = Color.Transparent;
                Margin = new Padding(0);
            }

            /// <summary>绘制纯白卡片与居中的高清二维码。</summary>
            /// <param name="e">绘制参数。</param>
            protected override void OnPaint(PaintEventArgs e)
            {
                Color parent = UiTheme.ResolveBackColor(this);
                e.Graphics.Clear(parent);
                UiTheme.Smooth(e.Graphics);
                int inset = Math.Max(2, Math.Min(Width, Height) / 90);
                Rectangle card = new Rectangle(
                    inset, inset, Math.Max(1, Width - inset * 2 - 1),
                    Math.Max(1, Height - inset * 2 - 1));
                using (GraphicsPath path = UiTheme.RoundedPath(card, 14))
                using (SolidBrush white = new SolidBrush(Color.White))
                using (Pen border = new Pen(UiTheme.Border, 1.4f))
                {
                    e.Graphics.FillPath(white, path);
                    e.Graphics.DrawPath(border, path);
                }
                int padding = Math.Max(10, Math.Min(card.Width, card.Height) / 26);
                Rectangle inner = new Rectangle(
                    card.X + padding, card.Y + padding,
                    Math.Max(1, card.Width - padding * 2),
                    Math.Max(1, card.Height - padding * 2));
                if (_image != null)
                {
                    float scale = Math.Min(
                        inner.Width / (float)_image.Width,
                        inner.Height / (float)_image.Height);
                    int width = Math.Max(1, (int)Math.Round(_image.Width * scale));
                    int height = Math.Max(1, (int)Math.Round(_image.Height * scale));
                    Rectangle target = new Rectangle(
                        inner.X + (inner.Width - width) / 2,
                        inner.Y + (inner.Height - height) / 2,
                        width, height);
                    InterpolationMode previous = e.Graphics.InterpolationMode;
                    PixelOffsetMode previousOffset = e.Graphics.PixelOffsetMode;
                    CompositingQuality previousQuality =
                        e.Graphics.CompositingQuality;
                    try
                    {
                        e.Graphics.InterpolationMode =
                            InterpolationMode.HighQualityBicubic;
                        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        e.Graphics.CompositingQuality =
                            CompositingQuality.HighQuality;
                        e.Graphics.DrawImage(
                            _image, target, 0, 0, _image.Width, _image.Height,
                            GraphicsUnit.Pixel);
                    }
                    finally
                    {
                        e.Graphics.InterpolationMode = previous;
                        e.Graphics.PixelOffsetMode = previousOffset;
                        e.Graphics.CompositingQuality = previousQuality;
                    }
                }
                else
                {
                    string text = Localization.Get(_language, "sponsor.qr_alt")
                        + "\r\n" + Localization.Get(_language, "diag.not_found");
                    TextRenderer.DrawText(
                        e.Graphics, text, UiTheme.Body, inner, UiTheme.TextMuted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                }
            }
        }
    }
}
