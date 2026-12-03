using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace GohFrameTune.App
{
    /// <summary>
    /// 双主题圆角面板；用于安装路径胶囊与赞赏码白色衬底等自绘容器。
    /// </summary>
    public class RoundedPanel : Panel
    {
        private Color _fillColor = UiTheme.Card;

        private Color _borderColor = UiTheme.Border;

        private int _radius = 10;

        /// <summary>创建支持双缓冲与透明父背景的圆角面板。</summary>
        public RoundedPanel()
        {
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

        /// <summary>圆角内部的填充色。</summary>
        public Color FillColor
        {
            get { return _fillColor; }
            set
            {
                _fillColor = value;
                Invalidate();
            }
        }

        /// <summary>1px 边框色。</summary>
        public Color BorderColor
        {
            get { return _borderColor; }
            set
            {
                _borderColor = value;
                Invalidate();
            }
        }

        /// <summary>圆角半径。</summary>
        public int Radius
        {
            get { return _radius; }
            set
            {
                _radius = value < 0 ? 0 : value;
                Invalidate();
            }
        }

        /// <summary>绘制圆角底色与边框。</summary>
        /// <param name="e">绘制参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            Color parent = UiTheme.ResolveBackColor(this);
            e.Graphics.Clear(parent);
            UiTheme.Smooth(e.Graphics);
            Rectangle body = new Rectangle(0, 0, Width - 1, Height - 1);
            if (body.Width > 1 && body.Height > 1)
            {
                using (GraphicsPath path = UiTheme.RoundedPath(body, _radius))
                using (SolidBrush fill = new SolidBrush(_fillColor))
                using (Pen border = new Pen(_borderColor, 1.0f))
                {
                    e.Graphics.FillPath(fill, path);
                    e.Graphics.DrawPath(border, path);
                }
            }
            base.OnPaint(e);
        }
    }

    /// <summary>
    /// 双主题精密卡片，1px 圆角边框、标题栏、可选启用开关与右侧标题动作宿主。
    /// </summary>
    public class SurfaceCard : Panel
    {
        /// <summary>卡片标题栏固定高度，保证全部卡片基线一致。</summary>
        public const int HeaderHeight = 52;

        private string _title = string.Empty;

        private string _hint = string.Empty;

        private bool _hintBelowHeader;

        private Color _accentColor = UiTheme.Primary;

        private bool _showEnableSwitch;

        private ToggleSwitch _enableSwitch;

        private FlowLayoutPanel _headerActions;

        /// <summary>创建支持双缓冲与抗锯齿的自绘卡片。</summary>
        public SurfaceCard()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Margin = new Padding(0);
            Padding = new Padding(16, HeaderHeight, 16, 12);
            Content = new Panel();
            Content.BackColor = UiTheme.Card;
            Content.Dock = DockStyle.Fill;
            Content.Margin = new Padding(0);
            Content.Padding = new Padding(0);
            Controls.Add(Content);
        }

        /// <summary>卡片标题。</summary>
        public string Title
        {
            get { return _title; }
            set
            {
                _title = value == null ? string.Empty : value;
                Invalidate();
            }
        }

        /// <summary>标题下方的短说明。</summary>
        public string Hint
        {
            get { return _hint; }
            set
            {
                _hint = value == null ? string.Empty : value;
                Invalidate();
            }
        }

        /// <summary>
        /// 是否把说明文字放到标题与右侧动作按钮下方的独立宽行；
        /// 用于运行日志等需要避免按钮遮挡长副标题的卡片。
        /// </summary>
        public bool HintBelowHeader
        {
            get { return _hintBelowHeader; }
            set
            {
                if (_hintBelowHeader == value)
                {
                    return;
                }
                _hintBelowHeader = value;
                Padding = new Padding(16, HeaderHeight + (value ? 26 : 0), 16, 12);
                Invalidate();
            }
        }

        /// <summary>标题栏左侧的强调色。</summary>
        public Color AccentColor
        {
            get { return _accentColor; }
            set
            {
                _accentColor = value;
                Invalidate();
            }
        }

        /// <summary>卡片内容宿主；子控件应添加到此面板。</summary>
        public Panel Content { get; private set; }

        /// <summary>标题行右侧的动作宿主；无动作时返回 null。</summary>
        public FlowLayoutPanel HeaderActions
        {
            get
            {
                if (_headerActions == null)
                {
                    _headerActions = new FlowLayoutPanel();
                    _headerActions.FlowDirection = FlowDirection.LeftToRight;
                    _headerActions.WrapContents = false;
                    _headerActions.AutoSize = true;
                    _headerActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                    _headerActions.BackColor = Color.Transparent;
                    _headerActions.Margin = new Padding(0);
                    _headerActions.Padding = new Padding(0);
                    Controls.Add(_headerActions);
                    _headerActions.BringToFront();
                    PositionHeaderActions();
                }
                return _headerActions;
            }
        }

        /// <summary>是否显示右上角模块启用开关。</summary>
        public bool ShowEnableSwitch
        {
            get { return _showEnableSwitch; }
            set
            {
                if (_showEnableSwitch == value)
                {
                    return;
                }
                _showEnableSwitch = value;
                if (value)
                {
                    EnsureEnableSwitch();
                }
                else if (_enableSwitch != null)
                {
                    Controls.Remove(_enableSwitch);
                    _enableSwitch.Dispose();
                    _enableSwitch = null;
                }
                Invalidate();
            }
        }

        /// <summary>右上角启用开关的当前状态；无开关时返回 false。</summary>
        public bool EnableChecked
        {
            get { return _enableSwitch != null && _enableSwitch.Checked; }
            set
            {
                if (value && _showEnableSwitch)
                {
                    EnsureEnableSwitch();
                }
                if (_enableSwitch != null)
                {
                    _enableSwitch.Checked = value;
                }
            }
        }

        /// <summary>启用开关实例；未显示开关时返回 null。</summary>
        public ToggleSwitch EnableSwitch
        {
            get { return _enableSwitch; }
        }

        /// <summary>按需创建右上角启用开关，避免只读卡片藏有不可见写入控件。</summary>
        private void EnsureEnableSwitch()
        {
            if (_enableSwitch != null)
            {
                return;
            }
            _enableSwitch = new ToggleSwitch();
            _enableSwitch.TabStop = true;
            _enableSwitch.AccessibleName = "启用此模块";
            Controls.Add(_enableSwitch);
            _enableSwitch.BringToFront();
            PositionHeaderActions();
        }

        /// <summary>绘制卡片底色、标题与 1px 细边框。</summary>
        /// <param name="e">绘制参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            Color parentColor = UiTheme.ResolveBackColor(this);
            e.Graphics.Clear(parentColor);
            UiTheme.Smooth(e.Graphics);
            Rectangle body = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = UiTheme.RoundedPath(body, 10))
            using (SolidBrush background = new SolidBrush(UiTheme.Card))
            using (Pen border = new Pen(UiTheme.Border, 1.0f))
            {
                e.Graphics.FillPath(background, path);
                e.Graphics.DrawPath(border, path);
            }
            if (Width > 32)
            {
                using (Pen accent = new Pen(_accentColor, 3.0f))
                {
                    accent.StartCap = LineCap.Round;
                    accent.EndCap = LineCap.Round;
                    e.Graphics.DrawLine(accent, 1, 15, 1, 38);
                }
            }
            int reserved = _headerActions == null
                ? 0 : Math.Max(0, _headerActions.Width + 10);
            TextRenderer.DrawText(
                e.Graphics, _title, UiTheme.CardTitle,
                new Rectangle(16, 10, Math.Max(20, Width - 92 - reserved), 24),
                UiTheme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            if (_hint.Length > 0)
            {
                Rectangle hintBounds = _hintBelowHeader
                    ? new Rectangle(16, 39, Math.Max(20, Width - 32), 18)
                    : new Rectangle(16, 31, Math.Max(20, Width - 92 - reserved), 18);
                TextRenderer.DrawText(
                    e.Graphics, _hint, UiTheme.Caption,
                    hintBounds,
                    UiTheme.TextMuted, TextFormatFlags.Left
                    | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
            int headerBottom = HeaderHeight + (_hintBelowHeader ? 26 : 0) - 1;
            using (Pen divider = new Pen(UiTheme.Border, 1.0f))
            {
                e.Graphics.DrawLine(
                    divider, 16, headerBottom, Width - 16, headerBottom);
            }
            base.OnPaint(e);
        }

        /// <summary>在尺寸变化时把开关与标题动作固定在右上角。</summary>
        /// <param name="e">尺寸事件参数。</param>
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PositionHeaderActions();
        }

        /// <summary>按当前宽度重新摆放右上角动作与启用开关。</summary>
        private void PositionHeaderActions()
        {
            int right = Math.Max(16, Width - 16);
            if (_enableSwitch != null)
            {
                _enableSwitch.Location = new Point(
                    Math.Max(16, right - _enableSwitch.Width), 15);
                right -= _enableSwitch.Width + 8;
            }
            if (_headerActions != null)
            {
                _headerActions.Location = new Point(
                    Math.Max(16, right - _headerActions.Width), 14);
                _headerActions.BringToFront();
            }
        }
    }

    /// <summary>
    /// 分段切换按钮；用于预设、安装模式、雾、海浪、延迟模式与设置页签。
    /// </summary>
    public class SegmentedControl : Control
    {
        private string[] _items = new string[0];

        private int _selectedIndex = -1;

        private int _hoverIndex = -1;

        /// <summary>创建双缓冲抗锯齿分段控件。</summary>
        public SegmentedControl()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Font = UiTheme.BodyStrong;
            Height = 34;
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.Grouping;
        }

        /// <summary>分段文本数组。</summary>
        public string[] Items
        {
            get { return _items; }
            set
            {
                _items = value == null ? new string[0] : (string[])value.Clone();
                if (_selectedIndex >= _items.Length)
                {
                    _selectedIndex = _items.Length - 1;
                }
                _hoverIndex = -1;
                Invalidate();
            }
        }

        /// <summary>当前选中项索引；-1 表示没有选中项。</summary>
        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int next = value < -1 ? -1 : value;
                if (next >= _items.Length)
                {
                    next = _items.Length - 1;
                }
                if (_selectedIndex == next)
                {
                    return;
                }
                _selectedIndex = next;
                Invalidate();
                OnSelectedIndexChanged(EventArgs.Empty);
            }
        }

        /// <summary>当前选中项文本。</summary>
        public string SelectedText
        {
            get
            {
                return _selectedIndex >= 0 && _selectedIndex < _items.Length
                    ? _items[_selectedIndex] : string.Empty;
            }
        }

        /// <summary>选中项变化时触发。</summary>
        public event EventHandler SelectedIndexChanged;

        /// <summary>绘制外框、分段与选中胶囊。</summary>
        /// <param name="e">绘制参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            Color parent = UiTheme.ResolveBackColor(this);
            e.Graphics.Clear(parent);
            UiTheme.Smooth(e.Graphics);
            Rectangle body = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = UiTheme.RoundedPath(body, 8))
            using (SolidBrush background = new SolidBrush(UiTheme.InputBack))
            using (Pen border = new Pen(UiTheme.Border, 1.0f))
            {
                e.Graphics.FillPath(background, path);
                e.Graphics.DrawPath(border, path);
            }
            if (_items.Length == 0 || Width < 18 || Height < 10)
            {
                return;
            }
            int innerWidth = Width - 6;
            int segmentWidth = innerWidth / _items.Length;
            for (int index = 0; index < _items.Length; index++)
            {
                int left = 3 + index * segmentWidth;
                int width = index == _items.Length - 1
                    ? Width - 3 - left : segmentWidth;
                Rectangle cell = new Rectangle(left, 3, width, Height - 6);
                if (index == _selectedIndex)
                {
                    using (GraphicsPath selected = UiTheme.RoundedPath(cell, 6))
                    using (SolidBrush fill = new SolidBrush(UiTheme.Primary))
                    {
                        e.Graphics.FillPath(fill, selected);
                    }
                }
                else if (index == _hoverIndex && Enabled)
                {
                    using (GraphicsPath hover = UiTheme.RoundedPath(cell, 6))
                    using (SolidBrush fill = new SolidBrush(UiTheme.PrimarySoft))
                    {
                        e.Graphics.FillPath(fill, hover);
                    }
                }
                if (index > 0)
                {
                    using (Pen divider = new Pen(UiTheme.Border, 1.0f))
                    {
                        e.Graphics.DrawLine(
                            divider, left, 8, left, Height - 9);
                    }
                }
                Color textColor = index == _selectedIndex
                    ? UiTheme.OnPrimary
                    : (Enabled ? UiTheme.Text : UiTheme.TextDisabled);
                TextRenderer.DrawText(
                    e.Graphics, _items[index], Font,
                    new Rectangle(cell.X + 4, cell.Y, Math.Max(1, cell.Width - 8),
                        cell.Height),
                    textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix
                    | TextFormatFlags.SingleLine);
            }
            if (Focused && Enabled)
            {
                Rectangle focus = new Rectangle(2, 1, Width - 4, Height - 3);
                ControlPaint.DrawFocusRectangle(e.Graphics, focus);
            }
        }

        /// <summary>处理鼠标移动时的分段悬停反馈。</summary>
        /// <param name="e">鼠标事件参数。</param>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int next = HitTest(e.X);
            if (next != _hoverIndex)
            {
                _hoverIndex = next;
                Invalidate();
            }
        }

        /// <summary>离开控件时清除悬停。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverIndex != -1)
            {
                _hoverIndex = -1;
                Invalidate();
            }
        }

        /// <summary>按下时记录状态并聚焦。</summary>
        /// <param name="e">鼠标事件参数。</param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left)
            {
                return;
            }
            Focus();
            int index = HitTest(e.X);
            if (index >= 0)
            {
                SelectedIndex = index;
            }
            Invalidate();
        }

        /// <summary>抬起时结束按下状态。</summary>
        /// <param name="e">鼠标事件参数。</param>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            Invalidate();
        }

        /// <summary>用左右方向键切换当前分段。</summary>
        /// <param name="e">键盘事件参数。</param>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Enabled || _items.Length == 0)
            {
                return;
            }
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Up)
            {
                SelectedIndex = _selectedIndex <= 0
                    ? _items.Length - 1 : _selectedIndex - 1;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Down)
            {
                SelectedIndex = _selectedIndex < 0
                    || _selectedIndex >= _items.Length - 1
                    ? 0 : _selectedIndex + 1;
                e.Handled = true;
            }
        }

        /// <summary>根据鼠标横坐标计算分段索引。</summary>
        /// <param name="x">控件内横坐标。</param>
        /// <returns>分段索引；空白区域返回 -1。</returns>
        private int HitTest(int x)
        {
            if (_items.Length == 0 || x < 0 || x >= Width)
            {
                return -1;
            }
            int innerWidth = Math.Max(1, Width - 6);
            int index = (x - 3) * _items.Length / innerWidth;
            if (index < 0 || index >= _items.Length)
            {
                return -1;
            }
            return index;
        }

        /// <summary>触发选中项变化事件。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnSelectedIndexChanged(EventArgs e)
        {
            EventHandler handler = SelectedIndexChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }
    }

    /// <summary>
    /// 双主题圆角开关；固定 42×22，支持键盘空格切换。
    /// </summary>
    public class ToggleSwitch : Control
    {
        private bool _checked;

        private bool _hover;

        /// <summary>创建开启双缓冲与抗锯齿的开关。</summary>
        public ToggleSwitch()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Size = new Size(42, 22);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.CheckButton;
        }

        /// <summary>开关状态。</summary>
        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value)
                {
                    return;
                }
                _checked = value;
                Invalidate();
                OnCheckedChanged(EventArgs.Empty);
            }
        }

        /// <summary>开关状态变化时触发。</summary>
        public event EventHandler CheckedChanged;

        /// <summary>绘制圆角轨道与高对比滑块。</summary>
        /// <param name="e">绘制参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            Color parent = UiTheme.ResolveBackColor(this);
            e.Graphics.Clear(parent);
            UiTheme.Smooth(e.Graphics);
            Rectangle body = new Rectangle(0, 0, Width - 1, Height - 1);
            Color track = _checked ? UiTheme.Primary : UiTheme.Border;
            if (!Enabled)
            {
                track = _checked
                    ? UiTheme.Mix(UiTheme.Primary, UiTheme.Canvas, 0.55)
                    : UiTheme.Border;
            }
            else if (_hover)
            {
                track = _checked ? UiTheme.PrimaryHover : UiTheme.DividerStrong;
            }
            using (GraphicsPath path = UiTheme.RoundedPath(body, Height / 2))
            using (SolidBrush fill = new SolidBrush(track))
            using (Pen border = new Pen(
                _checked ? UiTheme.PrimaryHover : UiTheme.DividerStrong, 1.0f))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
            }
            int knob = Height - 6;
            int left = _checked ? Width - knob - 3 : 3;
            Rectangle knobRect = new Rectangle(left, 3, knob, knob);
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(36, UiTheme.Text)))
            {
                e.Graphics.FillEllipse(
                    shadow, knobRect.X, knobRect.Y + 1, knobRect.Width, knobRect.Height);
            }
            using (SolidBrush fill = new SolidBrush(
                Enabled ? UiTheme.Text : UiTheme.TextDisabled))
            {
                e.Graphics.FillEllipse(fill, knobRect);
            }
            if (Focused && Enabled)
            {
                ControlPaint.DrawFocusRectangle(
                    e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1));
            }
        }

        /// <summary>鼠标进入时增强轨道对比。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        /// <summary>鼠标离开时恢复正常轨道。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        /// <summary>点击切换开关并聚焦。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnClick(EventArgs e)
        {
            if (Enabled)
            {
                Focus();
                Checked = !Checked;
            }
            base.OnClick(e);
        }

        /// <summary>用空格键切换开关。</summary>
        /// <param name="e">键盘事件参数。</param>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (Enabled && e.KeyCode == Keys.Space)
            {
                Checked = !Checked;
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        /// <summary>触发开关变化事件。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnCheckedChanged(EventArgs e)
        {
            EventHandler handler = CheckedChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }
    }

    /// <summary>
    /// 高 DPI 自绘双缓冲轨道滑块，彻底替代原生 TrackBar。
    /// 支持点击跳转、拖拽、键盘步进、悬停/拖动放大与焦点外环。
    /// </summary>
    public class PrecisionTrackBar : Control
    {
        private int _minimum;

        private int _maximum = 100;

        private int _value;

        private int _smallChange = 1;

        private int _largeChange = 10;

        private bool _hover;

        private bool _dragging;

        private float _scale = 1.0f;

        /// <summary>创建开启双缓冲与抗锯齿的自绘滑块。</summary>
        public PrecisionTrackBar()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Height = 26;
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.Slider;
        }

        /// <summary>滑块最小值。</summary>
        public int Minimum
        {
            get { return _minimum; }
            set
            {
                _minimum = value;
                if (_maximum < _minimum)
                {
                    _maximum = _minimum;
                }
                ApplyValue(_value, false);
                Invalidate();
            }
        }

        /// <summary>滑块最大值。</summary>
        public int Maximum
        {
            get { return _maximum; }
            set
            {
                _maximum = value < _minimum ? _minimum : value;
                ApplyValue(_value, false);
                Invalidate();
            }
        }

        /// <summary>滑块当前值。</summary>
        public int Value
        {
            get { return _value; }
            set { ApplyValue(value, true); }
        }

        /// <summary>键盘与方向键的单步增量。</summary>
        public int SmallChange
        {
            get { return _smallChange; }
            set { _smallChange = value < 1 ? 1 : value; }
        }

        /// <summary>PageUp/PageDown 的增量。</summary>
        public int LargeChange
        {
            get { return _largeChange; }
            set { _largeChange = value < 1 ? 1 : value; }
        }

        /// <summary>当前值变化时触发。</summary>
        public event EventHandler ValueChanged;

        /// <summary>静默写入值，不触发 ValueChanged，供组合控件同步使用。</summary>
        /// <param name="value">目标值。</param>
        public void SetValueSilently(int value)
        {
            ApplyValue(value, false);
        }

        /// <summary>句柄创建后读取当前 DPI 并刷新高度。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _scale = UiTheme.GetDpiScale(this);
            Height = UiTheme.Scale(26, _scale);
            Invalidate();
        }

        /// <summary>父级 DPI 变化后重新读取缩放并刷新高度。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            _scale = UiTheme.GetDpiScale(this);
            Height = UiTheme.Scale(26, _scale);
            Invalidate();
        }

        /// <summary>绘制底轨、主题填充轨、圆形手柄与焦点外环。</summary>
        /// <param name="e">绘制参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            Color parent = UiTheme.ResolveBackColor(this);
            e.Graphics.Clear(parent);
            UiTheme.Smooth(e.Graphics);
            Rectangle track = TrackBounds();
            int radius = Math.Max(2, track.Height / 2);
            using (GraphicsPath basePath = UiTheme.RoundedPath(track, radius))
            using (SolidBrush baseFill = new SolidBrush(
                Enabled ? UiTheme.CardElevated : UiTheme.Canvas))
            using (Pen baseBorder = new Pen(UiTheme.Border, 1.0f))
            {
                e.Graphics.FillPath(baseFill, basePath);
                e.Graphics.DrawPath(baseBorder, basePath);
            }
            float ratio = Ratio();
            int fillWidth = (int)Math.Round(track.Width * (double)ratio);
            if (fillWidth > 1)
            {
                Rectangle fillRect = new Rectangle(
                    track.X, track.Y, Math.Min(track.Width, fillWidth), track.Height);
                using (GraphicsPath fillPath = UiTheme.RoundedPath(fillRect, radius))
                using (SolidBrush fill = new SolidBrush(
                    Enabled ? UiTheme.Primary : UiTheme.TextDisabled))
                {
                    e.Graphics.FillPath(fill, fillPath);
                }
            }
            int handleRadius = UiTheme.Scale(
                _hover || _dragging ? 9 : 8, _scale);
            float centerX = track.X + (float)(track.Width * ratio);
            float centerY = track.Y + track.Height / 2.0f;
            RectangleF handle = new RectangleF(
                centerX - handleRadius, centerY - handleRadius,
                handleRadius * 2.0f, handleRadius * 2.0f);
            if (Focused && Enabled)
            {
                float ring = handleRadius + UiTheme.Scale(3, _scale);
                using (Pen focus = new Pen(UiTheme.Primary, 2.0f))
                {
                    e.Graphics.DrawEllipse(
                        focus, centerX - ring, centerY - ring, ring * 2.0f, ring * 2.0f);
                }
            }
            using (SolidBrush handleFill = new SolidBrush(
                Enabled ? UiTheme.Text : UiTheme.TextDisabled))
            using (Pen handleBorder = new Pen(UiTheme.Primary, 2.0f))
            {
                e.Graphics.FillEllipse(handleFill, handle);
                e.Graphics.DrawEllipse(handleBorder, handle);
            }
            float dot = handleRadius * 0.36f;
            using (SolidBrush inner = new SolidBrush(
                Enabled ? UiTheme.Primary : UiTheme.Card))
            {
                e.Graphics.FillEllipse(
                    inner, centerX - dot, centerY - dot, dot * 2.0f, dot * 2.0f);
            }
        }

        /// <summary>鼠标按下时立即跳转并开始拖拽。</summary>
        /// <param name="e">鼠标事件参数。</param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left)
            {
                return;
            }
            Focus();
            _dragging = true;
            Capture = true;
            SetFromX(e.X);
            Invalidate();
        }

        /// <summary>拖拽过程中实时更新值。</summary>
        /// <param name="e">鼠标事件参数。</param>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_hover)
            {
                _hover = true;
                Invalidate();
            }
            if (_dragging)
            {
                SetFromX(e.X);
            }
        }

        /// <summary>抬起时结束拖拽。</summary>
        /// <param name="e">鼠标事件参数。</param>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && _dragging)
            {
                _dragging = false;
                Capture = false;
                Invalidate();
            }
        }

        /// <summary>离开时清除悬停；仍拖拽时保持放大手柄。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        /// <summary>处理方向键、Home/End 与 PageUp/PageDown 精确步进。</summary>
        /// <param name="e">键盘事件参数。</param>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Enabled)
            {
                return;
            }
            int next = _value;
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down)
            {
                next -= _smallChange;
            }
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up)
            {
                next += _smallChange;
            }
            else if (e.KeyCode == Keys.PageDown)
            {
                next -= _largeChange;
            }
            else if (e.KeyCode == Keys.PageUp)
            {
                next += _largeChange;
            }
            else if (e.KeyCode == Keys.Home)
            {
                next = _minimum;
            }
            else if (e.KeyCode == Keys.End)
            {
                next = _maximum;
            }
            else
            {
                return;
            }
            Value = next;
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        /// <summary>返回轨道矩形；左右为手柄留出安全边距。</summary>
        /// <returns>当前 DPI 下的轨道矩形。</returns>
        private Rectangle TrackBounds()
        {
            int pad = UiTheme.Scale(10, _scale);
            int height = UiTheme.Scale(6, _scale);
            int y = Math.Max(1, (Height - height) / 2);
            return new Rectangle(pad, y, Math.Max(1, Width - pad * 2), height);
        }

        /// <summary>当前值在 0..1 区间中的比例。</summary>
        /// <returns>比例；范围为 0 时返回 0。</returns>
        private float Ratio()
        {
            if (_maximum <= _minimum)
            {
                return 1.0f;
            }
            double ratio = (_value - (double)_minimum) / (_maximum - (double)_minimum);
            if (ratio < 0.0)
            {
                return 0.0f;
            }
            if (ratio > 1.0)
            {
                return 1.0f;
            }
            return (float)ratio;
        }

        /// <summary>把鼠标横坐标映射为目标值。</summary>
        /// <param name="x">控件内横坐标。</param>
        private void SetFromX(int x)
        {
            if (_maximum <= _minimum)
            {
                return;
            }
            Rectangle track = TrackBounds();
            double ratio = (x - track.X) / (double)Math.Max(1, track.Width);
            if (ratio < 0.0)
            {
                ratio = 0.0;
            }
            if (ratio > 1.0)
            {
                ratio = 1.0;
            }
            int range = _maximum - _minimum;
            int next = _minimum + (int)Math.Round(
                ratio * range, MidpointRounding.AwayFromZero);
            Value = next;
        }

        /// <summary>吸附并应用值，可选择是否触发变化事件。</summary>
        /// <param name="value">目标值。</param>
        /// <param name="fireEvent">是否触发 ValueChanged。</param>
        private void ApplyValue(int value, bool fireEvent)
        {
            int next = value < _minimum ? _minimum : value;
            if (next > _maximum)
            {
                next = _maximum;
            }
            bool changed = next != _value;
            _value = next;
            Invalidate();
            if (fireEvent && changed)
            {
                EventHandler handler = ValueChanged;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
        }
    }

    /// <summary>
    /// 标签 + 自绘滑块 + 精确数值输入的组合控件。
    /// 内部始终保存真实物理值，显示比例仅用于 UI，彻底杜绝 ×100 失真与事件回环。
    /// </summary>
    public class PrecisionSliderRow : UserControl
    {
        private readonly Label _caption;

        private readonly PrecisionTrackBar _track;

        private readonly TextBox _valueBox;

        private double _minimum;

        private double _maximum = 100.0;

        private double _step = 1.0;

        private double _value;

        private int _decimalPlaces;

        private int _displayDecimals = -1;

        private double _displayScale = 1.0;

        private string _suffix = string.Empty;

        private bool _syncing;

        private float _scale = 1.0f;

        /// <summary>创建带真实值映射的精密滑块行。</summary>
        public PrecisionSliderRow()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            AutoScaleMode = AutoScaleMode.None;
            Height = 54;
            Margin = new Padding(0, 2, 0, 2);
            _caption = new Label();
            _caption.AutoSize = false;
            _caption.Height = 20;
            _caption.ForeColor = UiTheme.Text;
            _caption.BackColor = Color.Transparent;
            _caption.Font = UiTheme.Body;
            _caption.UseMnemonic = false;
            _caption.TextAlign = ContentAlignment.MiddleLeft;
            _caption.AutoEllipsis = true;
            Controls.Add(_caption);
            _track = new PrecisionTrackBar();
            _track.Minimum = 0;
            _track.Maximum = 100;
            _track.SmallChange = 1;
            _track.LargeChange = 10;
            _track.TabStop = true;
            _track.ValueChanged += TrackValueChanged;
            Controls.Add(_track);
            _valueBox = new TextBox();
            _valueBox.TextAlign = HorizontalAlignment.Right;
            _valueBox.Font = UiTheme.MonoSmall;
            _valueBox.ForeColor = UiTheme.Text;
            _valueBox.BackColor = UiTheme.InputBack;
            _valueBox.BorderStyle = BorderStyle.FixedSingle;
            _valueBox.Text = "0";
            _valueBox.KeyDown += ValueBoxKeyDown;
            _valueBox.Leave += ValueBoxLeave;
            Controls.Add(_valueBox);
            LayoutChildren();
        }

        /// <summary>滑块物理最小值。</summary>
        public double Minimum
        {
            get { return _minimum; }
            set
            {
                _minimum = value;
                NormalizeRange();
            }
        }

        /// <summary>滑块物理最大值。</summary>
        public double Maximum
        {
            get { return _maximum; }
            set
            {
                _maximum = value;
                NormalizeRange();
            }
        }

        /// <summary>严格物理步长。</summary>
        public double Step
        {
            get { return _step; }
            set
            {
                if (value <= 0.0 || double.IsNaN(value) || double.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException("value", "步长必须大于零");
                }
                _step = value;
                NormalizeRange();
            }
        }

        /// <summary>真实物理值；读写均会按步长吸附。</summary>
        public double Value
        {
            get { return _value; }
            set { ApplyValue(value, true); }
        }

        /// <summary>物理值的小数位数，仅用于吸附与内部精度。</summary>
        public int DecimalPlaces
        {
            get { return _decimalPlaces; }
            set
            {
                _decimalPlaces = value < 0 ? 0 : (value > 6 ? 6 : value);
                ApplyValue(_value, false);
            }
        }

        /// <summary>显示的小数位数；-1 表示沿用物理精度。</summary>
        public int DisplayDecimals
        {
            get { return _displayDecimals; }
            set
            {
                _displayDecimals = value < -1 ? -1 : (value > 6 ? 6 : value);
                RefreshText();
            }
        }

        /// <summary>显示比例；百分比 UI 设为 100，真实值保持 0..1。</summary>
        public double DisplayScale
        {
            get { return _displayScale; }
            set
            {
                if (value <= 0.0 || double.IsNaN(value) || double.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException("value", "显示比例必须大于零");
                }
                _displayScale = value;
                RefreshText();
            }
        }

        /// <summary>数值后缀，例如 % 或 m。</summary>
        public string Suffix
        {
            get { return _suffix; }
            set
            {
                _suffix = value == null ? string.Empty : value;
                RefreshText();
            }
        }

        /// <summary>行标题。</summary>
        public string Caption
        {
            get { return _caption.Text; }
            set
            {
                _caption.Text = value == null ? string.Empty : value;
                _caption.AccessibleName = _caption.Text;
                RefreshText();
                LayoutChildren();
            }
        }

        /// <summary>当前显示的完整数值文本。</summary>
        public string ValueText
        {
            get { return _valueBox.Text; }
        }

        /// <summary>当前显示文本的只读别名，便于自动化断言。</summary>
        public string DisplayText
        {
            get { return _valueBox.Text; }
        }

        /// <summary>内部自绘滑块，供需要精确断言的调用方读取。</summary>
        public PrecisionTrackBar TrackControl
        {
            get { return _track; }
        }

        /// <summary>真实值变化时触发。</summary>
        public event EventHandler ValueChanged;

        /// <summary>设置真实值但不触发变化事件，便于初始化。</summary>
        /// <param name="value">真实物理值。</param>
        public void SetValueSilently(double value)
        {
            ApplyValue(value, false);
        }

        /// <summary>只刷新数值文本，不改变真实值。</summary>
        public void RefreshText()
        {
            _valueBox.Text = FormatDisplay(_value);
            _valueBox.AccessibleName = _caption.Text + " " + _valueBox.Text;
        }

        /// <summary>句柄创建后读取 DPI 并重新布局。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _scale = UiTheme.GetDpiScale(this);
            LayoutChildren();
        }

        /// <summary>父级 DPI 变化后重新布局。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            _scale = UiTheme.GetDpiScale(this);
            LayoutChildren();
        }

        /// <summary>重排标题、滑块与数值框。</summary>
        /// <param name="e">布局事件参数。</param>
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutChildren();
        }

        /// <summary>对组合控件表面启用统一抗锯齿设置。</summary>
        /// <param name="e">绘制参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            UiTheme.Smooth(e.Graphics);
        }

        /// <summary>按控件宽度与 DPI 排列三个子元素。</summary>
        private void LayoutChildren()
        {
            if (_caption == null || _track == null || _valueBox == null)
            {
                return;
            }
            float scale = _scale <= 0.0f ? 1.0f : _scale;
            int boxWidth = UiTheme.Scale(88, scale);
            int boxHeight = UiTheme.Scale(24, scale);
            int captionHeight = UiTheme.Scale(21, scale);
            int trackTop = UiTheme.Scale(24, scale);
            _valueBox.SetBounds(
                Math.Max(0, Width - boxWidth), 0, boxWidth, boxHeight);
            _caption.SetBounds(
                0, UiTheme.Scale(1, scale),
                Math.Max(40, Width - boxWidth - UiTheme.Scale(10, scale)),
                captionHeight);
            _track.SetBounds(
                0, trackTop, Math.Max(20, Width),
                Math.Max(UiTheme.Scale(26, scale), Height - trackTop));
        }

        /// <summary>保证最小值、最大值和步长组合合法。</summary>
        private void NormalizeRange()
        {
            if (_maximum <= _minimum)
            {
                _maximum = _minimum + _step;
            }
            if (_step > _maximum - _minimum)
            {
                _step = _maximum - _minimum;
            }
            int ticks = (int)Math.Round(
                (_maximum - _minimum) / _step, MidpointRounding.AwayFromZero);
            ticks = Math.Max(1, ticks);
            _syncing = true;
            try
            {
                _track.Maximum = ticks;
                _track.LargeChange = Math.Max(1, ticks / 10);
                _track.SetValueSilently(Math.Max(0, Math.Min(ticks, TickFromValue(_value))));
            }
            finally
            {
                _syncing = false;
            }
            ApplyValue(_value, false);
        }

        /// <summary>吸附并应用真实值，可选择是否触发事件。</summary>
        /// <param name="value">原始真实值。</param>
        /// <param name="fireEvent">是否触发 ValueChanged。</param>
        private void ApplyValue(double value, bool fireEvent)
        {
            double snapped = Snap(value);
            bool changed = snapped != _value;
            _value = snapped;
            _syncing = true;
            try
            {
                int tick = TickFromValue(snapped);
                if (tick < _track.Minimum)
                {
                    tick = _track.Minimum;
                }
                if (tick > _track.Maximum)
                {
                    tick = _track.Maximum;
                }
                if (_track.Value != tick)
                {
                    _track.SetValueSilently(tick);
                }
                RefreshText();
            }
            finally
            {
                _syncing = false;
            }
            if (fireEvent && changed)
            {
                OnValueChanged(EventArgs.Empty);
            }
        }

        /// <summary>把浮点值严格吸附到最小值和步长网格。</summary>
        /// <param name="value">原始值。</param>
        /// <returns>吸附后的真实值。</returns>
        private double Snap(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                return _minimum;
            }
            double clamped = Math.Max(_minimum, Math.Min(_maximum, value));
            try
            {
                decimal minimum = (decimal)_minimum;
                decimal step = (decimal)_step;
                decimal raw = (decimal)clamped;
                decimal ticks = Math.Round(
                    (raw - minimum) / step, 0, MidpointRounding.AwayFromZero);
                decimal actual = minimum + ticks * step;
                return Math.Round(
                    (double)actual, _decimalPlaces, MidpointRounding.AwayFromZero);
            }
            catch (OverflowException)
            {
                double ticks = Math.Round(
                    (clamped - _minimum) / _step, 0, MidpointRounding.AwayFromZero);
                return Math.Round(
                    _minimum + ticks * _step, _decimalPlaces,
                    MidpointRounding.AwayFromZero);
            }
        }

        /// <summary>把真实值换算为滑块刻度。</summary>
        /// <param name="value">真实值。</param>
        /// <returns>刻度值。</returns>
        private int TickFromValue(double value)
        {
            double ticks = Math.Round(
                (value - _minimum) / _step, 0, MidpointRounding.AwayFromZero);
            if (ticks > int.MaxValue)
            {
                return int.MaxValue;
            }
            if (ticks < int.MinValue)
            {
                return int.MinValue;
            }
            return (int)ticks;
        }

        /// <summary>把滑块刻度换算回真实值。</summary>
        /// <param name="tick">刻度值。</param>
        /// <returns>真实值。</returns>
        private double ValueFromTick(int tick)
        {
            return Snap(_minimum + tick * _step);
        }

        /// <summary>按显示比例格式化真实值，避免误乘 100。</summary>
        /// <param name="value">真实值。</param>
        /// <returns>带后缀的显示文本。</returns>
        private string FormatDisplay(double value)
        {
            int decimals = _displayDecimals >= 0
                ? _displayDecimals
                : Math.Max(0, _decimalPlaces);
            double display = value * _displayScale;
            return display.ToString(
                "F" + decimals.ToString(CultureInfo.InvariantCulture),
                CultureInfo.CurrentCulture) + _suffix;
        }

        /// <summary>解析用户输入，先还原显示比例再吸附真实值。</summary>
        private void CommitText()
        {
            string raw = _valueBox.Text == null ? string.Empty : _valueBox.Text.Trim();
            if (_suffix.Length > 0 && raw.EndsWith(_suffix, StringComparison.Ordinal))
            {
                raw = raw.Substring(0, raw.Length - _suffix.Length).Trim();
            }
            double display;
            bool parsed = double.TryParse(
                raw, NumberStyles.Float, CultureInfo.CurrentCulture, out display);
            if (!parsed)
            {
                parsed = double.TryParse(
                    raw, NumberStyles.Float, CultureInfo.InvariantCulture, out display);
            }
            if (!parsed)
            {
                RefreshText();
                return;
            }
            ApplyValue(display / _displayScale, true);
        }

        /// <summary>滑块移动时把刻度映射为真实值。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void TrackValueChanged(object sender, EventArgs e)
        {
            if (_syncing)
            {
                return;
            }
            ApplyValue(ValueFromTick(_track.Value), true);
        }

        /// <summary>数值框按回车时立即提交。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">键盘事件参数。</param>
        private void ValueBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                CommitText();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                RefreshText();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        /// <summary>离开数值框时提交输入。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="e">事件参数。</param>
        private void ValueBoxLeave(object sender, EventArgs e)
        {
            CommitText();
        }

        /// <summary>触发真实值变化事件。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnValueChanged(EventArgs e)
        {
            EventHandler handler = ValueChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }
    }

    /// <summary>
    /// 动作按钮样式：主动作、次级、暖铜警示、暖金赞赏与低强调幽灵按钮。
    /// </summary>
    public enum ActionButtonStyle
    {
        /// <summary>冰青/钴蓝实心主动作。</summary>
        Primary,

        /// <summary>卡片细边框次级动作。</summary>
        Secondary,

        /// <summary>暖铜柔底警示动作。</summary>
        Warning,

        /// <summary>柔和暖金描边与暖金底悬停的赞赏动作。</summary>
        WarmAccent,

        /// <summary>无边框低强调动作。</summary>
        Ghost
    }

    /// <summary>
    /// 自绘圆角动作按钮，具有清晰的悬停、按下、焦点与禁用状态，并完全跟随双主题。
    /// </summary>
    public class ActionButton : Button
    {
        private ActionButtonStyle _style = ActionButtonStyle.Secondary;

        private bool _hover;

        private bool _pressed;

        /// <summary>创建双缓冲自绘按钮。</summary>
        public ActionButton()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            BackColor = Color.Transparent;
            Font = UiTheme.BodyStrong;
            ForeColor = UiTheme.Text;
            Height = 34;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        /// <summary>按钮视觉样式。</summary>
        public ActionButtonStyle Style
        {
            get { return _style; }
            set
            {
                _style = value;
                Invalidate();
            }
        }

        /// <summary>绘制按钮背景、边框、文本与焦点框。</summary>
        /// <param name="e">绘制参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            Color parent = UiTheme.ResolveBackColor(this);
            e.Graphics.Clear(parent);
            UiTheme.Smooth(e.Graphics);
            Rectangle body = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill;
            Color border;
            Color text;
            ResolveColors(out fill, out border, out text);
            using (GraphicsPath path = UiTheme.RoundedPath(body, 7))
            using (SolidBrush background = new SolidBrush(fill))
            {
                e.Graphics.FillPath(background, path);
                if (border != Color.Transparent)
                {
                    using (Pen pen = new Pen(border, 1.0f))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            }
            TextRenderer.DrawText(
                e.Graphics, Text, Font,
                new Rectangle(8, 0, Math.Max(1, Width - 16), Height), text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix
                | TextFormatFlags.SingleLine);
            if (Focused && Enabled)
            {
                ControlPaint.DrawFocusRectangle(
                    e.Graphics, new Rectangle(3, 3, Width - 7, Height - 7));
            }
        }

        /// <summary>按样式与状态解析填充、边框与文字颜色。</summary>
        /// <param name="fill">输出填充色。</param>
        /// <param name="border">输出边框色。</param>
        /// <param name="text">输出文字色。</param>
        private void ResolveColors(out Color fill, out Color border, out Color text)
        {
            if (!Enabled)
            {
                fill = _style == ActionButtonStyle.Primary
                    ? UiTheme.Mix(UiTheme.Primary, UiTheme.Canvas, 0.45)
                    : UiTheme.CardElevated;
                border = _style == ActionButtonStyle.Ghost
                    ? Color.Transparent : UiTheme.Border;
                text = UiTheme.TextDisabled;
                return;
            }
            switch (_style)
            {
                case ActionButtonStyle.Primary:
                    fill = _pressed ? UiTheme.PrimaryPressed
                        : (_hover ? UiTheme.PrimaryHover : UiTheme.Primary);
                    border = fill;
                    text = UiTheme.OnPrimary;
                    break;
                case ActionButtonStyle.Warning:
                    fill = _pressed
                        ? UiTheme.Mix(UiTheme.CopperSoft, UiTheme.Copper, 0.28)
                        : (_hover
                            ? UiTheme.Mix(UiTheme.CopperSoft, UiTheme.Copper, 0.16)
                            : UiTheme.CopperSoft);
                    border = UiTheme.Copper;
                    text = UiTheme.Copper;
                    break;
                case ActionButtonStyle.WarmAccent:
                    fill = _pressed
                        ? UiTheme.Mix(UiTheme.WarmSoft, UiTheme.WarmBorder, 0.34)
                        : (_hover
                            ? UiTheme.Mix(UiTheme.WarmSoft, UiTheme.WarmBorder, 0.22)
                            : UiTheme.WarmSoft);
                    border = UiTheme.WarmBorder;
                    text = UiTheme.Copper;
                    break;
                case ActionButtonStyle.Ghost:
                    fill = _pressed ? UiTheme.PrimarySoft
                        : (_hover ? UiTheme.SecondaryHover : Color.Transparent);
                    border = Color.Transparent;
                    text = UiTheme.TextMuted;
                    break;
                default:
                    fill = _pressed ? UiTheme.PrimarySoft
                        : (_hover ? UiTheme.SecondaryHover : UiTheme.Card);
                    border = UiTheme.Border;
                    text = UiTheme.Text;
                    break;
            }
        }

        /// <summary>鼠标进入时刷新悬停态。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        /// <summary>鼠标离开时清除悬停与按下态。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            _pressed = false;
            Invalidate();
        }

        /// <summary>按下时显示按下态。</summary>
        /// <param name="e">鼠标事件参数。</param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
        }

        /// <summary>抬起时恢复悬停态。</summary>
        /// <param name="e">鼠标事件参数。</param>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _pressed = false;
            Invalidate();
        }

        /// <summary>禁用状态变化时立即重绘。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    /// <summary>
    /// 只读查看按钮标记：用于 M7 刷新体检与只读打开目录，
    /// 不参与可写控件计数，且绝不写盘。
    /// </summary>
    public class ReadOnlyActionButton : ActionButton
    {
    }

    /// <summary>
    /// 左侧导航项：激活条、模块标题、改动计数徽章与状态圆点。
    /// </summary>
    public class NavItemButton : Control
    {
        private bool _active;

        private bool _hover;

        private Color _statusColor = UiTheme.TextDisabled;

        private string _badgeText = string.Empty;

        /// <summary>创建双缓冲自绘导航项。</summary>
        public NavItemButton()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Font = UiTheme.Body;
            ForeColor = UiTheme.Text;
            Height = 38;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
        }

        /// <summary>模块代码，例如 M1。</summary>
        public string ModuleCode { get; set; }

        /// <summary>导航项标题。</summary>
        public string Caption
        {
            get { return Text; }
            set
            {
                Text = value == null ? string.Empty : value;
                AccessibleName = Text;
                Invalidate();
            }
        }

        /// <summary>是否为当前激活模块。</summary>
        public bool Active
        {
            get { return _active; }
            set
            {
                _active = value;
                Invalidate();
            }
        }

        /// <summary>模块状态圆点颜色。</summary>
        public Color StatusColor
        {
            get { return _statusColor; }
            set
            {
                _statusColor = value;
                Invalidate();
            }
        }

        /// <summary>是否显示状态圆点。</summary>
        public bool ShowStatusDot { get; set; }

        /// <summary>右侧紧凑徽章文本，例如改动数或只读。</summary>
        public string BadgeText
        {
            get { return _badgeText; }
            set
            {
                _badgeText = value == null ? string.Empty : value;
                Invalidate();
            }
        }

        /// <summary>绘制激活条、悬停底、标题、徽章与状态点。</summary>
        /// <param name="e">绘制参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            Color parent = UiTheme.ResolveBackColor(this);
            e.Graphics.Clear(parent);
            UiTheme.Smooth(e.Graphics);
            Rectangle body = new Rectangle(1, 2, Width - 2, Height - 4);
            Color fill = _active ? UiTheme.PrimarySoft
                : (_hover ? UiTheme.SecondaryHover : Color.Transparent);
            if (fill != Color.Transparent)
            {
                using (GraphicsPath path = UiTheme.RoundedPath(body, 6))
                using (SolidBrush brush = new SolidBrush(fill))
                {
                    e.Graphics.FillPath(brush, path);
                }
            }
            if (_active)
            {
                using (SolidBrush bar = new SolidBrush(UiTheme.Primary))
                {
                    e.Graphics.FillRectangle(bar, 1, 8, 3, Height - 16);
                }
            }
            int right = Width - 12;
            if (ShowStatusDot)
            {
                using (SolidBrush dot = new SolidBrush(_statusColor))
                {
                    e.Graphics.FillEllipse(dot, right - 6, Height / 2 - 3, 6, 6);
                }
                right -= 16;
            }
            if (_badgeText.Length > 0)
            {
                Size badgeSize = TextRenderer.MeasureText(
                    _badgeText, UiTheme.CaptionStrong,
                    new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                Rectangle badge = new Rectangle(
                    Math.Max(40, right - badgeSize.Width - 8), Height / 2 - 8,
                    badgeSize.Width + 8, 16);
                using (GraphicsPath path = UiTheme.RoundedPath(badge, 8))
                using (SolidBrush brush = new SolidBrush(UiTheme.PrimarySoft))
                {
                    e.Graphics.FillPath(brush, path);
                }
                TextRenderer.DrawText(
                    e.Graphics, _badgeText, UiTheme.CaptionStrong, badge,
                    UiTheme.Primary, TextFormatFlags.HorizontalCenter
                    | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                right = badge.Left - 6;
            }
            int textWidth = Math.Max(10, right - 18);
            TextRenderer.DrawText(
                e.Graphics, Text, _active ? UiTheme.BodyStrong : UiTheme.Body,
                new Rectangle(14, 2, textWidth, Height - 4), UiTheme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix
                | TextFormatFlags.SingleLine);
            if (Focused)
            {
                ControlPaint.DrawFocusRectangle(
                    e.Graphics, new Rectangle(3, 3, Width - 7, Height - 7));
            }
        }

        /// <summary>鼠标进入时显示柔和悬停底。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        /// <summary>鼠标离开时清除悬停态。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        /// <summary>空格或回车触发导航项点击。</summary>
        /// <param name="e">键盘事件参数。</param>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }
    }

    /// <summary>
    /// 圆角胶囊状态徽章；用于版本验证、mine 锁定、LOD 硬锁定与 M7 只读提示。
    /// </summary>
    public class StatusBadge : Control
    {
        private BadgeStyle _style;

        private bool _showDot = true;

        /// <summary>创建双缓冲抗锯齿状态徽章。</summary>
        public StatusBadge()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Font = UiTheme.CaptionStrong;
            Height = 26;
            Width = 220;
            TabStop = false;
            AccessibleRole = AccessibleRole.StaticText;
        }

        /// <summary>徽章语义样式。</summary>
        public BadgeStyle Style
        {
            get { return _style; }
            set
            {
                _style = value;
                Invalidate();
            }
        }

        /// <summary>是否绘制左侧状态圆点。</summary>
        public bool ShowDot
        {
            get { return _showDot; }
            set
            {
                _showDot = value;
                Invalidate();
            }
        }

        /// <summary>根据文本与字体计算建议宽度。</summary>
        /// <returns>包含内边距的像素宽度。</returns>
        public int PreferredWidth()
        {
            int measured = TextRenderer.MeasureText(
                Text == null ? string.Empty : Text, Font,
                new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
            return measured + (_showDot ? 35 : 24);
        }

        /// <summary>绘制胶囊背景、圆点与单行文本。</summary>
        /// <param name="e">绘制参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            Color parent = UiTheme.ResolveBackColor(this);
            e.Graphics.Clear(parent);
            UiTheme.Smooth(e.Graphics);
            Rectangle body = new Rectangle(0, 1, Width - 1, Height - 3);
            Color fill;
            Color border;
            Color text;
            Color dot;
            ResolveColors(out fill, out border, out text, out dot);
            using (GraphicsPath path = UiTheme.RoundedPath(body, body.Height / 2))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(border, 1.0f))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }
            int textLeft = 12;
            if (_showDot)
            {
                using (SolidBrush brush = new SolidBrush(dot))
                {
                    e.Graphics.FillEllipse(brush, 10, Height / 2 - 3, 6, 6);
                }
                textLeft = 23;
            }
            TextRenderer.DrawText(
                e.Graphics, Text, Font,
                new Rectangle(textLeft, 1, Math.Max(1, Width - textLeft - 9), Height - 2),
                text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix
                | TextFormatFlags.SingleLine);
        }

        /// <summary>文本变化时立即重绘。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            AccessibleName = Text;
            Invalidate();
        }

        /// <summary>按语义样式解析双主题填充、边框、文本与圆点颜色。</summary>
        /// <param name="fill">输出填充色。</param>
        /// <param name="border">输出边框色。</param>
        /// <param name="text">输出文字色。</param>
        /// <param name="dot">输出圆点色。</param>
        private void ResolveColors(
            out Color fill, out Color border, out Color text, out Color dot)
        {
            switch (_style)
            {
                case BadgeStyle.Warning:
                    fill = UiTheme.WarmSoft;
                    border = UiTheme.WarmBorder;
                    text = UiTheme.Copper;
                    dot = UiTheme.Copper;
                    break;
                case BadgeStyle.Danger:
                    fill = UiTheme.DangerSoft;
                    border = UiTheme.Danger;
                    text = UiTheme.Danger;
                    dot = UiTheme.Danger;
                    break;
                case BadgeStyle.Neutral:
                    fill = UiTheme.CardElevated;
                    border = UiTheme.Border;
                    text = UiTheme.TextMuted;
                    dot = UiTheme.TextMuted;
                    break;
                case BadgeStyle.Info:
                    fill = UiTheme.PrimarySoft;
                    border = UiTheme.Primary;
                    text = UiTheme.Primary;
                    dot = UiTheme.Primary;
                    break;
                default:
                    fill = UiTheme.SuccessSoft;
                    border = UiTheme.Success;
                    text = UiTheme.Success;
                    dot = UiTheme.Success;
                    break;
            }
        }
    }

    /// <summary>状态徽章语义。</summary>
    public enum BadgeStyle
    {
        /// <summary>成功/已验证。</summary>
        Success,

        /// <summary>暖铜警示。</summary>
        Warning,

        /// <summary>高危红线。</summary>
        Danger,

        /// <summary>中性未验证。</summary>
        Neutral,

        /// <summary>信息提示。</summary>
        Info
    }

    /// <summary>
    /// 品牌速度表盘盾徽：与 assets\app.ico 同源的四帧 Logo 方案 B。
    /// 供顶栏、侧栏与设置“关于”页共用同一矢量绘制实现。
    /// </summary>
    public class BrandMark : Control
    {
        /// <summary>创建双缓冲品牌标记。</summary>
        public BrandMark()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Size = new Size(36, 36);
            TabStop = false;
        }

        /// <summary>
        /// 在指定矩形内绘制 Logo 方案 B：圆角六边形表盘、三段弧刻度与琥珀指针。
        /// </summary>
        /// <param name="g">绘图表面。</param>
        /// <param name="bounds">目标矩形。</param>
        public static void DrawBrandLogo(Graphics g, RectangleF bounds)
        {
            if (g == null || bounds.Width <= 2.0f || bounds.Height <= 2.0f)
            {
                return;
            }
            UiTheme.Smooth(g);
            float size = Math.Min(bounds.Width, bounds.Height);
            float left = bounds.X + (bounds.Width - size) / 2.0f;
            float top = bounds.Y + (bounds.Height - size) / 2.0f;
            float inset = size * 0.02f;
            RectangleF outerBounds = new RectangleF(
                left + inset, top + inset, size - inset * 2.0f, size - inset * 2.0f);
            PointF[] outerPoints = HexagonPoints(
                outerBounds.X + outerBounds.Width / 2.0f,
                outerBounds.Y + outerBounds.Height / 2.0f,
                outerBounds.Width / 2.0f);
            using (GraphicsPath outerPath = RoundedPolygon(outerPoints, size * 0.13f))
            using (SolidBrush outerFill = new SolidBrush(
                ColorTranslator.FromHtml("#1E293B")))
            using (Pen outerPen = new Pen(
                ColorTranslator.FromHtml("#475569"), Math.Max(1.0f, size * 0.035f)))
            {
                outerPen.LineJoin = LineJoin.Round;
                g.FillPath(outerFill, outerPath);
                g.DrawPath(outerPen, outerPath);
            }
            float innerInset = size * 0.115f;
            RectangleF innerBounds = new RectangleF(
                outerBounds.X + innerInset, outerBounds.Y + innerInset,
                outerBounds.Width - innerInset * 2.0f,
                outerBounds.Height - innerInset * 2.0f);
            PointF[] innerPoints = HexagonPoints(
                innerBounds.X + innerBounds.Width / 2.0f,
                innerBounds.Y + innerBounds.Height / 2.0f,
                innerBounds.Width / 2.0f);
            using (GraphicsPath innerPath = RoundedPolygon(innerPoints, size * 0.09f))
            using (SolidBrush innerFill = new SolidBrush(
                ColorTranslator.FromHtml("#0F172A")))
            using (Pen innerPen = new Pen(
                ColorTranslator.FromHtml("#334155"), Math.Max(1.0f, size * 0.016f)))
            {
                g.FillPath(innerFill, innerPath);
                g.DrawPath(innerPen, innerPath);
            }
            float centerX = outerBounds.X + outerBounds.Width / 2.0f;
            float centerY = outerBounds.Y + outerBounds.Height * 0.54f;
            float radius = size * 0.255f;
            float arcWidth = Math.Max(1.4f, size * 0.052f);
            using (Pen first = new Pen(ColorTranslator.FromHtml("#64748B"), arcWidth))
            using (Pen second = new Pen(ColorTranslator.FromHtml("#38BDF8"), arcWidth))
            using (Pen third = new Pen(ColorTranslator.FromHtml("#10B981"), arcWidth))
            {
                first.StartCap = LineCap.Round;
                first.EndCap = LineCap.Round;
                second.StartCap = LineCap.Round;
                second.EndCap = LineCap.Round;
                third.StartCap = LineCap.Round;
                third.EndCap = LineCap.Round;
                RectangleF arcBounds = new RectangleF(
                    centerX - radius, centerY - radius, radius * 2.0f, radius * 2.0f);
                g.DrawArc(first, arcBounds, 150.0f, 80.0f);
                g.DrawArc(second, arcBounds, 230.0f, 80.0f);
                g.DrawArc(third, arcBounds, 310.0f, 80.0f);
            }
            using (Pen tick = new Pen(
                ColorTranslator.FromHtml("#94A3B8"), Math.Max(0.8f, size * 0.012f)))
            {
                for (int index = 0; index <= 8; index++)
                {
                    double angle = (150.0 + index * 30.0) * Math.PI / 180.0;
                    float inner = radius + arcWidth * 0.72f;
                    float outer = inner + size * 0.028f;
                    g.DrawLine(
                        tick,
                        centerX + (float)Math.Cos(angle) * inner,
                        centerY + (float)Math.Sin(angle) * inner,
                        centerX + (float)Math.Cos(angle) * outer,
                        centerY + (float)Math.Sin(angle) * outer);
                }
            }
            double pointerAngle = 300.0 * Math.PI / 180.0;
            float pointerLength = radius * 0.76f;
            using (Pen pointer = new Pen(
                ColorTranslator.FromHtml("#F59E0B"), Math.Max(1.4f, size * 0.038f)))
            using (SolidBrush tail = new SolidBrush(
                ColorTranslator.FromHtml("#F59E0B")))
            {
                pointer.StartCap = LineCap.Round;
                pointer.EndCap = LineCap.Round;
                g.DrawLine(
                    pointer, centerX, centerY,
                    centerX + (float)Math.Cos(pointerAngle) * pointerLength,
                    centerY + (float)Math.Sin(pointerAngle) * pointerLength);
                double tailAngle = pointerAngle + Math.PI;
                float tailLength = radius * 0.25f;
                g.DrawLine(
                    pointer, centerX, centerY,
                    centerX + (float)Math.Cos(tailAngle) * tailLength,
                    centerY + (float)Math.Sin(tailAngle) * tailLength);
                float hub = size * 0.078f;
                g.FillEllipse(
                    tail, centerX - hub, centerY - hub, hub * 2.0f, hub * 2.0f);
            }
            using (SolidBrush hubFill = new SolidBrush(
                ColorTranslator.FromHtml("#E2E8F0")))
            using (Pen hubRing = new Pen(
                ColorTranslator.FromHtml("#0F172A"), Math.Max(0.8f, size * 0.014f)))
            {
                float hub = size * 0.05f;
                g.FillEllipse(
                    hubFill, centerX - hub, centerY - hub, hub * 2.0f, hub * 2.0f);
                g.DrawEllipse(
                    hubRing, centerX - hub, centerY - hub, hub * 2.0f, hub * 2.0f);
            }
        }

        /// <summary>绘制当前尺寸下的品牌 Logo。</summary>
        /// <param name="e">绘制参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            Color parent = UiTheme.ResolveBackColor(this);
            e.Graphics.Clear(parent);
            DrawBrandLogo(
                e.Graphics,
                new RectangleF(0, 0, Math.Max(1, Width), Math.Max(1, Height)));
        }

        /// <summary>生成尖顶六边形的六个顶点。</summary>
        /// <param name="centerX">中心横坐标。</param>
        /// <param name="centerY">中心纵坐标。</param>
        /// <param name="radius">外接圆半径。</param>
        /// <returns>六个顶点。</returns>
        private static PointF[] HexagonPoints(
            float centerX, float centerY, float radius)
        {
            PointF[] points = new PointF[6];
            for (int index = 0; index < points.Length; index++)
            {
                double angle = (-90.0 + index * 60.0) * Math.PI / 180.0;
                points[index] = new PointF(
                    centerX + (float)Math.Cos(angle) * radius,
                    centerY + (float)Math.Sin(angle) * radius);
            }
            return points;
        }

        /// <summary>把普通多边形转换为圆角多边形路径。</summary>
        /// <param name="points">顶点数组。</param>
        /// <param name="radius">圆角半径。</param>
        /// <returns>调用方负责释放的路径。</returns>
        private static GraphicsPath RoundedPolygon(PointF[] points, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (points == null || points.Length < 3)
            {
                path.AddRectangle(new RectangleF(0, 0, 1, 1));
                return path;
            }
            int count = points.Length;
            PointF[] starts = new PointF[count];
            PointF[] ends = new PointF[count];
            for (int index = 0; index < count; index++)
            {
                PointF current = points[index];
                PointF previous = points[(index + count - 1) % count];
                PointF next = points[(index + 1) % count];
                float previousLength = Distance(current, previous);
                float nextLength = Distance(current, next);
                float safe = Math.Min(
                    radius, Math.Min(previousLength, nextLength) * 0.45f);
                starts[index] = PointAlong(current, previous, safe);
                ends[index] = PointAlong(current, next, safe);
            }
            path.StartFigure();
            path.AddLine(starts[0], starts[0]);
            for (int index = 0; index < count; index++)
            {
                PointF current = points[index];
                if (index > 0)
                {
                    path.AddLine(ends[(index + count - 1) % count], starts[index]);
                }
                path.AddBezier(
                    starts[index], current, current, ends[index]);
            }
            path.AddLine(ends[count - 1], starts[0]);
            path.CloseFigure();
            return path;
        }

        /// <summary>返回从起点向目标方向移动指定距离后的点。</summary>
        /// <param name="from">起点。</param>
        /// <param name="to">方向目标点。</param>
        /// <param name="distance">移动距离。</param>
        /// <returns>移动后的点。</returns>
        private static PointF PointAlong(PointF from, PointF to, float distance)
        {
            float length = Distance(from, to);
            if (length <= 0.0001f)
            {
                return from;
            }
            float ratio = distance / length;
            return new PointF(
                from.X + (to.X - from.X) * ratio,
                from.Y + (to.Y - from.Y) * ratio);
        }

        /// <summary>计算两点距离。</summary>
        /// <param name="a">点 A。</param>
        /// <param name="b">点 B。</param>
        /// <returns>欧氏距离。</returns>
        private static float Distance(PointF a, PointF b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
