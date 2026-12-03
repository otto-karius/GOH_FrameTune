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

        private bool _radiusExplicit;

        private float _scale = 1.0f;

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
                _radiusExplicit = true;
                Invalidate();
            }
        }

        /// <summary>句柄创建后读取当前屏幕 DPI 并同步默认圆角半径。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>父级 DPI 变化后同步默认圆角半径。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>应用 DPI 缩放；已显式设置的圆角半径不会被二次缩放。</summary>
        /// <param name="scale">DPI 缩放比例。</param>
        public void ApplyDpiScale(float scale)
        {
            _scale = scale;
            if (!_radiusExplicit)
            {
                _radius = UiTheme.Scale(10, _scale);
            }
            Invalidate();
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

        private float _scale = 1.0f;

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
            ApplyHeaderPadding();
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
                ApplyHeaderPadding();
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
                ApplyHeaderPadding();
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
                ApplyHeaderPadding();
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
                    _headerActions.SizeChanged += delegate { PositionHeaderActions(); };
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
                ApplyHeaderPadding();
                PositionHeaderActions();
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
            _enableSwitch.ApplyDpiScale(_scale);
            Controls.Add(_enableSwitch);
            _enableSwitch.BringToFront();
            PositionHeaderActions();
        }

        /// <summary>当前 DPI 下实际生效的完整标题栏高度，含下方说明扩展行。</summary>
        public int ScaledHeaderHeight
        {
            get { return MeasureHeader().HeaderHeight; }
        }

        /// <summary>应用 DPI 缩放并立即刷新标题栏内边距与右侧动作位置。</summary>
        /// <param name="scale">DPI 缩放比例。</param>
        public void ApplyDpiScale(float scale)
        {
            _scale = scale;
            if (float.IsNaN(_scale) || float.IsInfinity(_scale) || _scale < 1.0f)
            {
                _scale = 1.0f;
            }
            if (_enableSwitch != null)
            {
                _enableSwitch.ApplyDpiScale(_scale);
            }
            ApplyHeaderPadding();
            PositionHeaderActions();
            Invalidate();
        }

        /// <summary>计算标题文本矩形，供绘制与自动化断言复用。</summary>
        /// <returns>当前 DPI 下的标题矩形。</returns>
        public Rectangle ComputeTitleBounds()
        {
            HeaderGeometry geometry = MeasureHeader();
            int left = UiTheme.Scale(16, _scale);
            int right = Width - UiTheme.Scale(16, _scale)
                - ReservedHeaderWidth();
            return new Rectangle(
                left, geometry.TitleTop,
                Math.Max(UiTheme.Scale(20, _scale), right - left),
                geometry.TitleHeight);
        }

        /// <summary>计算副标题文本矩形；无副标题时返回空矩形。</summary>
        /// <returns>当前 DPI 下的副标题矩形。</returns>
        public Rectangle ComputeHintBounds()
        {
            if (_hint.Length == 0)
            {
                return Rectangle.Empty;
            }
            HeaderGeometry geometry = MeasureHeader();
            int left = UiTheme.Scale(16, _scale);
            int right = _hintBelowHeader
                ? Width - UiTheme.Scale(16, _scale)
                : Width - UiTheme.Scale(16, _scale) - ReservedHeaderWidth();
            return new Rectangle(
                left, geometry.HintTop,
                Math.Max(UiTheme.Scale(20, _scale), right - left),
                geometry.HintHeight);
        }

        /// <summary>句柄创建后读取真实 DPI 并刷新卡片标题栏布局。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>父级 DPI 变化后重新读取缩放并刷新卡片布局。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>绘制卡片底色、标题、副标题与 1px 细边框。</summary>
        /// <param name="e">绘制参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            Color parentColor = UiTheme.ResolveBackColor(this);
            e.Graphics.Clear(parentColor);
            UiTheme.Smooth(e.Graphics);
            HeaderGeometry geometry = MeasureHeader();
            Rectangle body = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = UiTheme.RoundedPath(
                body, UiTheme.Scale(10, _scale)))
            using (SolidBrush background = new SolidBrush(UiTheme.Card))
            using (Pen border = new Pen(UiTheme.Border, 1.0f))
            {
                e.Graphics.FillPath(background, path);
                e.Graphics.DrawPath(border, path);
            }
            if (Width > UiTheme.Scale(32, _scale))
            {
                int accentLeft = UiTheme.Scale(1, _scale);
                int accentTop = geometry.TitleTop + UiTheme.Scale(2, _scale);
                int accentBottom = geometry.TitleTop + geometry.TitleHeight
                    - UiTheme.Scale(2, _scale);
                if (accentBottom > accentTop)
                {
                    using (Pen accent = new Pen(
                        _accentColor, Math.Max(1.0f, UiTheme.Scale(3, _scale))))
                    {
                        accent.StartCap = LineCap.Round;
                        accent.EndCap = LineCap.Round;
                        e.Graphics.DrawLine(
                            accent, accentLeft, accentTop, accentLeft, accentBottom);
                    }
                }
            }
            TextRenderer.DrawText(
                e.Graphics, _title, UiTheme.CardTitle, ComputeTitleBounds(),
                UiTheme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            Rectangle hintBounds = ComputeHintBounds();
            if (!hintBounds.IsEmpty)
            {
                TextRenderer.DrawText(
                    e.Graphics, _hint, UiTheme.Caption,
                    hintBounds,
                    UiTheme.TextMuted, TextFormatFlags.Left
                    | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
            int headerBottom = geometry.HeaderHeight - 1;
            using (Pen divider = new Pen(UiTheme.Border, 1.0f))
            {
                e.Graphics.DrawLine(
                    divider, UiTheme.Scale(16, _scale), headerBottom,
                    Width - UiTheme.Scale(16, _scale), headerBottom);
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

        /// <summary>按当前宽度重新摆放右上角动作与启用开关，并与标题行垂直居中。</summary>
        private void PositionHeaderActions()
        {
            HeaderGeometry geometry = MeasureHeader();
            int right = Math.Max(
                UiTheme.Scale(16, _scale), Width - UiTheme.Scale(16, _scale));
            if (_enableSwitch != null)
            {
                int left = Math.Max(
                    UiTheme.Scale(16, _scale),
                    right - _enableSwitch.Width);
                int top = geometry.TitleTop + Math.Max(
                    0, (geometry.TitleHeight - _enableSwitch.Height) / 2);
                _enableSwitch.Location = new Point(left, top);
                right = left - UiTheme.Scale(8, _scale);
            }
            if (_headerActions != null)
            {
                int left = Math.Max(
                    UiTheme.Scale(16, _scale),
                    right - _headerActions.Width);
                int top = geometry.TitleTop + Math.Max(
                    0, (geometry.TitleHeight - _headerActions.Height) / 2);
                _headerActions.Location = new Point(left, top);
                _headerActions.BringToFront();
            }
        }

        /// <summary>同步 Content 内边距，确保内容始终位于分割线下方且不裁切副标题。</summary>
        private void ApplyHeaderPadding()
        {
            int headerHeight = MeasureHeader().HeaderHeight;
            Padding = new Padding(
                UiTheme.Scale(16, _scale),
                headerHeight + UiTheme.Scale(4, _scale),
                UiTheme.Scale(16, _scale),
                UiTheme.Scale(12, _scale));
        }

        /// <summary>计算右上角启用开关与标题动作实际占用的横向保留宽度。</summary>
        /// <returns>当前 DPI 下需要从标题行右侧扣除的像素宽度。</returns>
        private int ReservedHeaderWidth()
        {
            int reserved = 0;
            if (_enableSwitch != null)
            {
                reserved += _enableSwitch.Width + UiTheme.Scale(8, _scale);
            }
            if (_headerActions != null)
            {
                reserved += _headerActions.Width + UiTheme.Scale(10, _scale);
            }
            return Math.Max(0, reserved);
        }

        /// <summary>
        /// 按真实字体像素高度与当前 DPI 计算标题、副标题与分割线几何；
        /// 三种排版分支均为数学级零重叠。
        /// </summary>
        /// <returns>标题栏几何。</returns>
        private HeaderGeometry MeasureHeader()
        {
            int titleTextH = TextRenderer.MeasureText(
                "测试Ag", UiTheme.CardTitle,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Height;
            int hintTextH = TextRenderer.MeasureText(
                "测试Ag", UiTheme.Caption,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Height;
            HeaderGeometry geometry = new HeaderGeometry();
            geometry.TitleTop = UiTheme.Scale(9, _scale);
            geometry.TitleHeight = Math.Max(
                UiTheme.Scale(22, _scale),
                titleTextH + UiTheme.Scale(2, _scale));
            if (_hint.Length == 0)
            {
                geometry.HintTop = 0;
                geometry.HintHeight = 0;
                geometry.HeaderHeight = Math.Max(
                    UiTheme.Scale(44, _scale),
                    geometry.TitleTop + geometry.TitleHeight
                    + UiTheme.Scale(10, _scale));
                return geometry;
            }
            if (!_hintBelowHeader)
            {
                geometry.HintTop = geometry.TitleTop + geometry.TitleHeight
                    + UiTheme.Scale(2, _scale);
                geometry.HintHeight = Math.Max(
                    UiTheme.Scale(16, _scale),
                    hintTextH + UiTheme.Scale(2, _scale));
                geometry.HeaderHeight = Math.Max(
                    UiTheme.Scale(54, _scale),
                    geometry.HintTop + geometry.HintHeight
                    + UiTheme.Scale(8, _scale));
                return geometry;
            }
            int actionRowBottom = Math.Max(
                geometry.TitleTop + geometry.TitleHeight,
                UiTheme.Scale(10, _scale) + UiTheme.Scale(26, _scale));
            geometry.HintTop = actionRowBottom + UiTheme.Scale(4, _scale);
            geometry.HintHeight = Math.Max(
                UiTheme.Scale(16, _scale),
                hintTextH + UiTheme.Scale(2, _scale));
            geometry.HeaderHeight = Math.Max(
                UiTheme.Scale(76, _scale),
                geometry.HintTop + geometry.HintHeight
                + UiTheme.Scale(8, _scale));
            return geometry;
        }

        /// <summary>标题栏几何的私有值对象，避免绘制与断言各自重复推算。</summary>
        private struct HeaderGeometry
        {
            /// <summary>标题行顶部。</summary>
            public int TitleTop;

            /// <summary>标题行高度。</summary>
            public int TitleHeight;

            /// <summary>副标题行顶部。</summary>
            public int HintTop;

            /// <summary>副标题行高度。</summary>
            public int HintHeight;

            /// <summary>含副标题的完整标题栏高度。</summary>
            public int HeaderHeight;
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

        private float _scale = 1.0f;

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

        /// <summary>句柄创建后读取真实 DPI 并同步默认高度。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>父级 DPI 变化后重新读取缩放。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>应用 DPI 缩放；仅未停靠时同步默认高度。</summary>
        /// <param name="scale">DPI 缩放比例。</param>
        public void ApplyDpiScale(float scale)
        {
            _scale = scale;
            if (float.IsNaN(_scale) || float.IsInfinity(_scale) || _scale < 1.0f)
            {
                _scale = 1.0f;
            }
            if (Dock == DockStyle.None)
            {
                Height = UiTheme.Scale(34, _scale);
            }
            Invalidate();
        }

        /// <summary>绘制外框、分段与选中胶囊。</summary>
        /// <param name="e">绘制参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            Color parent = UiTheme.ResolveBackColor(this);
            e.Graphics.Clear(parent);
            UiTheme.Smooth(e.Graphics);
            int inset = UiTheme.Scale(3, _scale);
            int bodyRadius = UiTheme.Scale(8, _scale);
            int cellRadius = UiTheme.Scale(6, _scale);
            Rectangle body = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = UiTheme.RoundedPath(body, bodyRadius))
            using (SolidBrush background = new SolidBrush(UiTheme.InputBack))
            using (Pen border = new Pen(UiTheme.Border, 1.0f))
            {
                e.Graphics.FillPath(background, path);
                e.Graphics.DrawPath(border, path);
            }
            if (_items.Length == 0
                || Width < UiTheme.Scale(18, _scale)
                || Height < UiTheme.Scale(10, _scale))
            {
                return;
            }
            int innerWidth = Width - inset * 2;
            int segmentWidth = innerWidth / _items.Length;
            for (int index = 0; index < _items.Length; index++)
            {
                int left = inset + index * segmentWidth;
                int width = index == _items.Length - 1
                    ? Width - inset - left : segmentWidth;
                Rectangle cell = new Rectangle(
                    left, inset, width, Height - inset * 2);
                if (index == _selectedIndex)
                {
                    using (GraphicsPath selected = UiTheme.RoundedPath(cell, cellRadius))
                    using (SolidBrush fill = new SolidBrush(UiTheme.Primary))
                    {
                        e.Graphics.FillPath(fill, selected);
                    }
                }
                else if (index == _hoverIndex && Enabled)
                {
                    using (GraphicsPath hover = UiTheme.RoundedPath(cell, cellRadius))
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
                            divider, left, UiTheme.Scale(8, _scale),
                            left, Height - UiTheme.Scale(9, _scale));
                    }
                }
                Color textColor = index == _selectedIndex
                    ? UiTheme.OnPrimary
                    : (Enabled ? UiTheme.Text : UiTheme.TextDisabled);
                int textInset = UiTheme.Scale(4, _scale);
                TextRenderer.DrawText(
                    e.Graphics, _items[index], Font,
                    new Rectangle(cell.X + textInset, cell.Y,
                        Math.Max(1, cell.Width - textInset * 2), cell.Height),
                    textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix
                    | TextFormatFlags.SingleLine);
            }
            if (Focused && Enabled)
            {
                Rectangle focus = new Rectangle(
                    UiTheme.Scale(2, _scale), UiTheme.Scale(1, _scale),
                    Width - UiTheme.Scale(4, _scale), Height - UiTheme.Scale(3, _scale));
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
            int inset = UiTheme.Scale(3, _scale);
            int innerWidth = Math.Max(1, Width - inset * 2);
            int index = (x - inset) * _items.Length / innerWidth;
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

        private float _scale = 1.0f;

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

        /// <summary>句柄创建后读取真实 DPI 并同步开关尺寸。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>父级 DPI 变化后重新读取缩放并同步开关尺寸。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>应用 DPI 缩放并同步 42×22 轨道尺寸。</summary>
        /// <param name="scale">DPI 缩放比例。</param>
        public void ApplyDpiScale(float scale)
        {
            _scale = scale;
            if (float.IsNaN(_scale) || float.IsInfinity(_scale) || _scale < 1.0f)
            {
                _scale = 1.0f;
            }
            Size = new Size(
                UiTheme.Scale(42, _scale), UiTheme.Scale(22, _scale));
            Invalidate();
        }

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
            int knobMargin = UiTheme.Scale(3, _scale);
            int knob = Math.Max(1, Height - knobMargin * 2);
            int left = _checked ? Width - knob - knobMargin : knobMargin;
            Rectangle knobRect = new Rectangle(left, knobMargin, knob, knob);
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
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>父级 DPI 变化后重新布局。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>应用 DPI 缩放并同步整行高度、外边距与内部布局。</summary>
        /// <param name="scale">DPI 缩放比例。</param>
        public void ApplyDpiScale(float scale)
        {
            _scale = scale;
            if (float.IsNaN(_scale) || float.IsInfinity(_scale) || _scale < 1.0f)
            {
                _scale = 1.0f;
            }
            Height = UiTheme.Scale(54, _scale);
            Margin = UiTheme.ScalePadding(0, 2, 0, 2, _scale);
            LayoutChildren();
            Invalidate();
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

        private float _scale = 1.0f;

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

        /// <summary>句柄创建后读取真实 DPI 并刷新圆角与内边距。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>父级 DPI 变化后重新读取缩放。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>应用 DPI 缩放；不改变调用方按布局设置的按钮高度。</summary>
        /// <param name="scale">DPI 缩放比例。</param>
        public void ApplyDpiScale(float scale)
        {
            _scale = scale;
            if (float.IsNaN(_scale) || float.IsInfinity(_scale) || _scale < 1.0f)
            {
                _scale = 1.0f;
            }
            Invalidate();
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
            using (GraphicsPath path = UiTheme.RoundedPath(
                body, UiTheme.Scale(7, _scale)))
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
            int textInset = UiTheme.Scale(8, _scale);
            TextRenderer.DrawText(
                e.Graphics, Text, Font,
                new Rectangle(textInset, 0, Math.Max(1, Width - textInset * 2), Height), text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix
                | TextFormatFlags.SingleLine);
            if (Focused && Enabled)
            {
                ControlPaint.DrawFocusRectangle(
                    e.Graphics, new Rectangle(
                        UiTheme.Scale(3, _scale), UiTheme.Scale(3, _scale),
                        Width - UiTheme.Scale(7, _scale),
                        Height - UiTheme.Scale(7, _scale)));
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

        private float _scale = 1.0f;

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

        /// <summary>句柄创建后读取真实 DPI 并同步导航项高度。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>父级 DPI 变化后重新读取缩放。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>应用 DPI 缩放并同步导航项默认高度。</summary>
        /// <param name="scale">DPI 缩放比例。</param>
        public void ApplyDpiScale(float scale)
        {
            _scale = scale;
            if (float.IsNaN(_scale) || float.IsInfinity(_scale) || _scale < 1.0f)
            {
                _scale = 1.0f;
            }
            if (Dock == DockStyle.None)
            {
                Height = UiTheme.Scale(38, _scale);
            }
            Invalidate();
        }

        /// <summary>计算右侧徽章胶囊矩形；无徽章文本时返回空矩形。</summary>
        /// <returns>当前 DPI 下完整容纳文字的徽章矩形。</returns>
        public Rectangle ComputeBadgeBounds()
        {
            if (_badgeText.Length == 0)
            {
                return Rectangle.Empty;
            }
            Size badgeTextSize = MeasureBadgeText();
            int badgeWidth = badgeTextSize.Width + UiTheme.Scale(10, _scale);
            int badgeHeight = Math.Max(
                UiTheme.Scale(18, _scale),
                badgeTextSize.Height + UiTheme.Scale(4, _scale));
            int right = ComputeBadgeRight();
            int left = Math.Max(
                UiTheme.Scale(40, _scale), right - badgeWidth);
            return new Rectangle(
                left, Math.Max(0, (Height - badgeHeight) / 2),
                Math.Max(1, badgeWidth), Math.Max(1, badgeHeight));
        }

        /// <summary>实测徽章文本像素尺寸。</summary>
        /// <returns>不含内边距的文本尺寸。</returns>
        private Size MeasureBadgeText()
        {
            return TextRenderer.MeasureText(
                _badgeText, UiTheme.CaptionStrong,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        /// <summary>计算徽章右侧可用边界，并先为状态圆点让出空间。</summary>
        /// <returns>徽章可用的最右像素坐标。</returns>
        private int ComputeBadgeRight()
        {
            int right = Width - UiTheme.Scale(12, _scale);
            if (ShowStatusDot)
            {
                right -= UiTheme.Scale(6, _scale) + UiTheme.Scale(10, _scale);
            }
            return right;
        }

        /// <summary>绘制激活条、悬停底、标题、徽章与状态点。</summary>
        /// <param name="e">绘制参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            Color parent = UiTheme.ResolveBackColor(this);
            e.Graphics.Clear(parent);
            UiTheme.Smooth(e.Graphics);
            int inset = UiTheme.Scale(2, _scale);
            Rectangle body = new Rectangle(
                UiTheme.Scale(1, _scale), inset,
                Width - UiTheme.Scale(2, _scale),
                Height - inset * 2);
            Color fill = _active ? UiTheme.PrimarySoft
                : (_hover ? UiTheme.SecondaryHover : Color.Transparent);
            if (fill != Color.Transparent)
            {
                using (GraphicsPath path = UiTheme.RoundedPath(
                    body, UiTheme.Scale(6, _scale)))
                using (SolidBrush brush = new SolidBrush(fill))
                {
                    e.Graphics.FillPath(brush, path);
                }
            }
            if (_active)
            {
                int barWidth = Math.Max(1, UiTheme.Scale(3, _scale));
                int barTop = UiTheme.Scale(8, _scale);
                using (SolidBrush bar = new SolidBrush(UiTheme.Primary))
                {
                    e.Graphics.FillRectangle(
                        bar, UiTheme.Scale(1, _scale), barTop, barWidth,
                        Math.Max(1, Height - barTop * 2));
                }
            }
            int right = Width - UiTheme.Scale(12, _scale);
            if (ShowStatusDot)
            {
                int dotSize = Math.Max(1, UiTheme.Scale(6, _scale));
                using (SolidBrush dot = new SolidBrush(_statusColor))
                {
                    e.Graphics.FillEllipse(
                        dot, right - dotSize, Height / 2 - dotSize / 2,
                        dotSize, dotSize);
                }
                right -= dotSize + UiTheme.Scale(10, _scale);
            }
            if (_badgeText.Length > 0)
            {
                Rectangle badge = ComputeBadgeBounds();
                using (GraphicsPath path = UiTheme.RoundedPath(
                    badge, badge.Height / 2))
                using (SolidBrush brush = new SolidBrush(UiTheme.PrimarySoft))
                {
                    e.Graphics.FillPath(brush, path);
                }
                TextRenderer.DrawText(
                    e.Graphics, _badgeText, UiTheme.CaptionStrong, badge,
                    UiTheme.Primary, TextFormatFlags.HorizontalCenter
                    | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                right = badge.Left - UiTheme.Scale(6, _scale);
            }
            int textLeft = UiTheme.Scale(14, _scale);
            int textWidth = Math.Max(
                UiTheme.Scale(10, _scale), right - textLeft);
            TextRenderer.DrawText(
                e.Graphics, Text, _active ? UiTheme.BodyStrong : UiTheme.Body,
                new Rectangle(
                    textLeft, inset, textWidth, Height - inset * 2), UiTheme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix
                | TextFormatFlags.SingleLine);
            if (Focused)
            {
                ControlPaint.DrawFocusRectangle(
                    e.Graphics, new Rectangle(
                        UiTheme.Scale(3, _scale), UiTheme.Scale(3, _scale),
                        Width - UiTheme.Scale(7, _scale),
                        Height - UiTheme.Scale(7, _scale)));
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

        private float _scale = 1.0f;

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
            return measured + (_showDot
                ? UiTheme.Scale(35, _scale)
                : UiTheme.Scale(24, _scale));
        }

        /// <summary>句柄创建后读取真实 DPI 并同步默认高度。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>父级 DPI 变化后重新读取缩放。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            ApplyDpiScale(UiTheme.GetDpiScale(this));
        }

        /// <summary>应用 DPI 缩放并同步默认高度，停靠时保留父级布局高度。</summary>
        /// <param name="scale">DPI 缩放比例。</param>
        public void ApplyDpiScale(float scale)
        {
            _scale = scale;
            if (float.IsNaN(_scale) || float.IsInfinity(_scale) || _scale < 1.0f)
            {
                _scale = 1.0f;
            }
            if (Dock == DockStyle.None)
            {
                int fontHeight = Font == null ? 0 : Font.Height;
                Height = Math.Max(
                    UiTheme.Scale(26, _scale), fontHeight + UiTheme.Scale(8, _scale));
            }
            Invalidate();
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
            int textLeft = UiTheme.Scale(12, _scale);
            if (_showDot)
            {
                int dotSize = Math.Max(1, UiTheme.Scale(6, _scale));
                using (SolidBrush brush = new SolidBrush(dot))
                {
                    e.Graphics.FillEllipse(
                        brush, UiTheme.Scale(10, _scale),
                        Height / 2 - dotSize / 2, dotSize, dotSize);
                }
                textLeft = UiTheme.Scale(22, _scale);
            }
            TextRenderer.DrawText(
                e.Graphics, Text, Font,
                new Rectangle(
                    textLeft, 1,
                    Math.Max(1, Width - textLeft - UiTheme.Scale(9, _scale)),
                    Height - 2),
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
