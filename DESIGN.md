# GOH FrameTune 2.2.3 · UI 方案 5 设计规范

> 精密光学深海蓝 + 晨雾光学浅色双主题  
> 产品：GOH FrameTune  
> 版本：2.2.3.0  
> 作者：otto karius  
> 适用：《战争号令:地狱之门》 / Call to Arms - Gates of Hell: Ostfront v1.069.0  
> 技术栈：C# 5 / .NET Framework 4.8 / WinForms / 高 DPI

---

## 1. 设计意图

GOH FrameTune 是一个**操作型工具**，不是游戏宣传页。界面的成功标准不是“炫”，而是让玩家在最短时间内完成五件事：

1. 确认游戏目录与版本；
2. 选择预设并精确调整参数；
3. 看清最终写到哪里、会覆盖什么；
4. 只读体检本机 `options.set` 的画质瓶颈；
5. 安全生成、安装、预检、清理。

v2.2.3 沿用 v2.2.0 引入的 **UI 方案 5：精密光学深海蓝**，并提供配套的 **晨雾光学浅色** 双主题。视觉语言来自精密光学仪器：深海蓝画布、冷青主色、等宽数值、细结构线与低饱和状态色。所有元素服务于“可测量、可预检、可回滚”的工具感，而不是堆叠游戏纹理、迷彩或发光效果。

### v2.2.3 版本亮点

- **4K / 高 DPI 全自绘控件与窗口自适应**：标题栏、滑块、按钮、卡片与滚动区按真实字体和 DPI 实测重排；窗口在 1080p / 2K / 4K 下自动钳制到当前屏幕工作区，避免越界与内容裁切。
- **跨屏 `WM_DPICHANGED` 安全重建**：主窗体、设置对话框与安装器统一先走 WinForms 默认 DPI 消息链，再按新屏幕工作区重新钳制最小尺寸与边界，跨屏拖动不会丢失安全边距。
- **检测更新 API 403 网页只读无感降级**：`api.github.com` 匿名配额耗尽时，自动改用 `github.com/.../releases/latest` 官方网页跳转解析版本；仅在发现更高版本时才只读补齐附件与 Atom 更新说明，已是最新时立即返回。
- **GitHub Release 便携版与 SHA-256**：正式 Release 提供 `*_Portable.zip` 与同名 `.sha256`；仅有便携版时也能正确识别，并继续以浏览器下载 + 本地哈希核对为安全边界。

### 设计原则

- **先安全，再效率**：路径、模式、冲突、审计与回滚在界面中始终可见。
- **数值可信**：比例参数以真实值保存，显示层才做百分比换算，绝不把 `0.95` 误写成 `95`。
- **只读就是只读**：M7 页面没有开关、输入框或写入按钮；`options.set` 体检也只读。
- **一次切换不丢工作**：中文 / EN、暗色 / 浅色、游戏 mods / 自定义目录切换时，保留全部输入、预检、体检结果、最近一次更新检测状态与日志。
- **网络按需、只读**：核心功能完全离线运行，绝不上传本机文件或隐私；只有用户主动点击「关于 → 检测更新」时才通过 HTTPS 只读查询 GitHub Releases 公开版本信息（API 优先，403/429 时降级官方网页只读通道），且应用内不下载远端文件。
- **确认式文案**：主按钮只表达一个明确动作——“确认并安装”或“确认并导出”，不出现含糊的“生成并安装”。
- **原生桌面感**：使用 WinForms 原生输入控件与自绘卡片，保持键盘、焦点、DPI 与窗口行为可预期。

---

## 2. 双主题色板 Token

所有颜色集中在 `src/App/UiTheme.cs`，组件不得散落硬编码品牌色。`UiTheme.CurrentMode` 默认 `Dark`；`AppConfig.Theme` 只接受 `dark` / `light`，未知值安全回退 `dark`。

### 2.1 精密光学深海蓝（Dark，默认）

| Token | 色值 | 用途 |
|---|---|---|
| `Canvas` | `#161D29` | 主画布、模块滚动区 |
| `Sidebar` | `#111722` | 左侧导航栏 |
| `TopBar` | `#121925` | 顶部工具栏 |
| `Card` | `#1F2A3A` | 卡片、分段外框、日志底 |
| `CardElevated` | `#243246` | 悬浮/次级卡片 |
| `Border` | `#2E3D54` | 1px 卡片/分段/分割线 |
| `DividerStrong` | `#3B4E6B` | 强分隔线 |
| `Primary` | `#38BDF8` | 主动作、激活条、状态点 |
| `PrimaryHover` | `#0EA5E9` | 主动作悬停 |
| `PrimaryPressed` | `#0284C7` | 主动作按下 |
| `PrimarySoft` | `#1A3348` | 激活导航底、选中柔底 |
| `OnPrimary` | `#09131F` | 主色上的文字 |
| `Success` | `#10B981` | 已验证、成功 |
| `Copper` | `#F59E0B` | 警告、锁定、待预检 |
| `Danger` | `#F87171` | M7 红线、失败 |
| `Text` | `#E2E8F0` | 主文本 |
| `TextMuted` | `#94A3B8` | 说明、次标签 |
| `TextDisabled` | `#64748B` | 禁用/关闭模块 |
| `InputBack` | `#151E2C` | 输入框背景 |

### 2.2 晨雾光学浅色（Light）

| Token | 色值 | 用途 |
|---|---|---|
| `Canvas` | `#F3F6FA` | 主画布 |
| `Sidebar` | `#EAF0F7` | 左侧导航栏 |
| `TopBar` | `#FFFFFF` | 顶部工具栏 |
| `Card` | `#FFFFFF` | 卡片、日志底 |
| `CardElevated` | `#F8FAFC` | 次级卡片 |
| `Border` | `#CBD5E1` | 1px 结构线 |
| `DividerStrong` | `#94A3B8` | 强分隔线 |
| `Primary` | `#0284C7` | 主动作、激活条 |
| `PrimaryHover` | `#0369A1` | 主动作悬停 |
| `PrimaryPressed` | `#075985` | 主动作按下 |
| `PrimarySoft` | `#E0F2FE` | 选中柔底 |
| `OnPrimary` | `#FFFFFF` | 主色上的文字 |
| `Success` | `#059669` | 已验证、成功 |
| `Copper` | `#D97706` | 警告、锁定 |
| `Danger` | `#DC2626` | M7 红线、失败 |
| `Text` | `#0F172A` | 主文本 |
| `TextMuted` | `#475569` | 说明、次标签 |
| `TextDisabled` | `#94A3B8` | 禁用/关闭模块 |
| `InputBack` | `#FFFFFF` | 输入框背景 |

### 用色纪律

- 冷青主色只用于**可执行动作**与**当前激活状态**。
- 琥珀只用于**警告、锁定、需要预检**，不用于删除。
- 红线只用于 **M7 高危说明**与**失败**。
- 不使用渐变、迷彩、金属高光或大面积阴影；层次由边框、留白和色块完成。
- 状态不只靠颜色：状态同时配有文字、圆点、徽章或禁用态。
- 主题切换只改变配色，不改变任何 Mod 输出或 `options.set`。

---

## 3. 字体与排版

字体由 `UiTheme` 解析并缓存：

- 界面：**Microsoft YaHei UI** → Microsoft YaHei → Segoe UI 回退。
- 等宽：**Consolas** → Cascadia Mono → Courier New 回退。
- 字体实例与纯色画刷均缓存，避免重复创建 GDI 对象。

### 字号角色

| 角色 | 字号/字形 | 用途 |
|---|---|---|
| `PageTitle` | 18pt Bold | 模块页标题 |
| `BrandTitle` | 15pt Bold | 品牌标题 |
| `CardTitle` | 12pt Bold | SurfaceCard 标题 |
| `SectionTitle` | 10.5pt Bold | 工具栏/区块标题 |
| `Body` | 9.5pt Regular | 标签、输入、正文 |
| `BodyStrong` | 9.5pt Bold | 按钮、表头 |
| `Caption` | 8.25pt Regular | 说明、路径、辅助文本 |
| `CaptionStrong` | 8.25pt Bold | 徽章、列头 |
| `MonoSmall` | 9pt Consolas | 数值、路径 |
| `MonoCaption` | 8.25pt Consolas | SHA-256、长路径 |
| `MonoLog` | 8.5pt Consolas | 运行日志 |

### 排版规则

- 正文/说明保持自然句式，不使用全大写英文标题。
- 英文 `&` 在所有自绘文本中启用 `NoPrefix`，避免被误当作助记符绘制成下划线。
- 路径、版本号、文件数、字节数、SHA-256 使用等宽字体。
- 长路径优先单行省略并带 Tooltip，不强行换行撑破卡片。
- 数值列右对齐；数值文本保持稳定字宽，避免编辑时跳动。
- 说明文本不应当长到被截断：卡片 Hint 控制在单行，完整解释放在卡片内容或 Tooltip。

---

## 4. 布局系统

### 窗口

| 属性 | 值 |
|---|---|
| 默认尺寸 | 1600 × 900（受屏幕工作区约束） |
| 最小尺寸 | 1120 × 720 |
| 起始位置 | 屏幕居中 |
| 缩放 | `AutoScaleMode.Dpi` |
| DPI 感知 | Windows 10+ Per-Monitor V2，失败回退系统 DPI |
| 双击启动 | `/target:winexe`，无控制台黑框 |

### 三栏结构

```text
┌──────────────────────────────────────────────────────────────┐
│ 顶部工具栏 64px：Logo 方案 B / 品牌 / 版本胶囊 / 预设 / 设置 │
├──────────────┬───────────────────────────────┬───────────────┤
│ 左栏 232px   │ 中栏（自适应）                 │ 右栏 340px    │
│ 模块导航     │ 折叠安装与输出条               │ 摘要/冲突/动作 │
│ 自定义方案   │ 当前模块滚动参数卡             │ 清理/日志      │
│ 分享码工具   │                               │ 底部状态栏     │
└──────────────┴───────────────────────────────┴───────────────┘
```

- 左栏固定 **232px**，保持导航稳定；底部工具随高度贴底。
- 中栏顶部为**可折叠安装与输出条**，默认折叠；展开后显示安装模式、元信息与输出目录。
- 右栏固定 **340px**；摘要、冲突、动作、日志全部可滚动，状态栏固定底部。
- 全部尺寸以 DPI 缩放为准，不写死像素到业务逻辑。
- 模块内容宽度在滚动区 `Resize` 时重算，表格、卡片和路径跟随缩放。

### 间距

- 卡片外间距：12px。
- 卡片内边距：左右 16px、标题下 52px、底部 12px。
- 工具栏左右：16 / 14px。
- 控件行高：32–44px；导航 38px；动作按钮 34–44px。
- 圆角：卡片 8px、按钮 6px、徽章胶囊 50%。

---

## 5. Logo 方案 B：精密速度表盘盾徽

`assets/app.ico` 与 `BrandMark.DrawBrandLogo` 使用同一套矢量语言：

- 外层为**圆角六边形盾徽**，填充 `#1E293B`，描边 `#475569`；
- 内层为**深色表盘**，填充 `#0F172A`，描边 `#334155`；
- 三段弧刻度分别为板岩灰 `#64748B`、冷青 `#38BDF8`、成功绿 `#10B981`；
- 8 条细刻度环与**琥珀指针** `#F59E0B`，中心为浅色轴心；
- 16/32px 下减少细齿，保留盾徽、表盘与指针轮廓，确保小尺寸可读。

ICO 为真实二进制目录 + 7 个 PNG 帧：

| 帧 | 格式 | 用途 |
|---|---|---|
| 16 × 16 | PNG | 标题栏、任务栏小图标 |
| 24 × 24 | PNG | 小尺寸任务栏/通知区域 |
| 32 × 32 | PNG | 桌面快捷方式 |
| 48 × 48 | PNG | 资源管理器常用尺寸 |
| 64 × 64 | PNG | 中尺寸预览 |
| 128 × 128 | PNG | 大图标列表 |
| 256 × 256 | PNG | 大图标/属性预览 |

构建与 `test.cmd` 都会校验 ICO ≥ 7 帧且覆盖全部 7 个尺寸；UI 冒烟测试进一步断言 `assets\app.ico` 精确为这 7 帧，并逐帧校验宽高与数据完整性。主窗体、`SettingsDialog`、`SponsorDialog` 均通过 `UiTheme.GetAppIcon()` 复用同一品牌图标，并统一 `Icon != null`、`ShowIcon == true`。

---

## 6. 主按钮“确认”文案体系

主按钮的本地化键由当前安装模式决定，并在语言切换、主题切换、安装模式切换后重新解析：

| 模式 | 中文 | English | 本地化键 |
|---|---|---|---|
| 游戏 mods | 确认并安装 Mod | Confirm & Install Mod | `button.generate_install` |
| 自定义目录 | 确认并导出 Mod | Confirm & Export Mod | `button.confirm_export` |

规则：

- `InstallToGameMods == true` → 安装文案；`false` → 导出文案。
- 切换语言后必须按**当前模式**重新取词，不能残留上一个模式的文案。
- `button.generate_publish` 仅作为历史别名保留在本地化表，界面不再引用。
- 主按钮不同时承担“生成 / 预检 / 打开目录”等多个语义；预检与扫描是独立次级动作。

---

## 7. 组件规范

### 7.1 SurfaceCard

`src/App/CustomControls.cs`

- 1px `Border` 圆角卡片，8px 圆角。
- 52px 标题栏：标题 + 可选单行 Hint + 标题底部 1px 分隔线。
- 左侧 3px 强调条，默认冷青；M7 使用危险红。
- 可选右上角 `ToggleSwitch`；不启用时**不创建隐藏开关**，保证 M7 写入控件计数为 0。
- 内容由 `Content` 宿主承载，全部内容控件使用卡片底色。
- 双缓冲 + `SmoothingMode.AntiAlias` + 高质量像素偏移。

### 7.2 SegmentedControl

- 用于安装模式、Haze、Ocean、延迟模式、语言、主题、设置页签、预设。
- 外框卡片底色细边，选中项为冷青实心胶囊，未选中悬停为柔青底。
- 支持鼠标、左右方向键、焦点框。
- 选中项变化触发 `SelectedIndexChanged`；调用方可静默同步而不触发副作用。
- 文本 `EndEllipsis`，禁止 `&` 助记符误绘制。

### 7.3 ToggleSwitch

- 42 × 22 圆角胶囊，选中冷青，关闭为低对比边框。
- 白色圆形滑块，轻微柔和阴影。
- 支持空格切换、Tab 焦点、禁用态。
- 开关旁必须有可读文本，不以颜色单独表达状态。

### 7.4 PrecisionSliderRow 与自绘滑块

- 组成：标题、**自绘 `PrecisionTrackBar`**、可编辑数值框；不使用原生 `TrackBar`。
- **真实值**由 `Value` 保存；`DisplayScale` 仅决定显示（百分比为 100），绝不回写放大值。
- 步长吸附使用 `decimal` 计算，按 `MidpointRounding.AwayFromZero` 取整后再按 `DecimalPlaces` 收口。
- 输入框接受当前区域或 Invariant 数字格式；回车/失焦提交，Esc 还原。
- 事件回环用 `_syncing` 闸门隔断：设置滑块不触发业务写回，业务写回不反向触发滑块事件。
- 百分比示例：真实 `0.37` → 显示 `37%`；输入 `0.635` → 按 1% 步长吸附为 `0.64` → 显示 `64%`。
- 距离示例：真实 `2200` → 显示 `2200 m`，步长 100。
- 自绘滑块支持键盘方向键、PageUp/PageDown、Home/End 与鼠标拖动。

### 7.5 ActionButton

- 语义：`Primary`、`Secondary`、`Warning`/`WarmAccent`、`Ghost`、`ReadOnlyActionButton`。
- Primary：冷青实心，深色字（浅色主题为白字）；悬停/按下只改变明度。
- Secondary：卡片底 1px 边，悬停浅层。
- Warning/WarmAccent：琥珀柔底 + 琥珀文字边。
- Ghost：无边框，悬停柔青底；用于左栏工具。
- `ReadOnlyActionButton` 用于 M7 的“重新体检 / 只读打开目录”，明确不计入写控件。
- 禁用态降低饱和度并改为禁用文字色；保留焦点框。

### 7.6 NavItemButton

- 左栏导航项 38px 高。
- 激活：3px 冷青左缘条 + 柔青圆角底 + 粗体文本。
- 悬停：更浅的柔青底。
- 右侧 6px 模块状态圆点：启用冷青，关闭禁用灰，M7 琥珀/红。
- 可选紧凑徽章只用于 M7“只读”；M2/M5 的锁定信息在页面卡片中完整展示。
- 支持 Tab 焦点、回车/空格激活。

### 7.7 StatusBadge

- 圆角胶囊，26px 高；左侧 6px 状态圆点 + 单行文本。
- 语义：Success、Warning、Danger、Neutral、Info。
- 用于顶部版本验证、M2 `mine=9999` 锁定、M5 `14 类作战 LOD 硬锁定`、冲突状态、M7 只读与体检状态。
- 文本过长时 `EndEllipsis`，完整信息放 Tooltip。

### 7.8 折叠安装与输出条

- 默认折叠（`IsInstallCardExpanded == false`），只显示安装模式徽章、最终路径预览与“展开安装条”。
- 展开后显示安装模式分段、当前模式说明、Mod 目录名、显示名、描述、自定义输出目录。
- 折叠状态在主题重建后保留；切换模式与语言时主按钮文案同步刷新。
- 折叠不改变任何配置，只改变可见性。

### 7.9 本地自定义方案槽位

- 最多 **12** 条；名称最多 **40** 字符，压平为单行并折叠连续空白。
- 保存时用 `GOHFT2:` 分享码持久化当前配置；读取时兼容 `GOHFT1:`。
- 重名（忽略大小写）与空名被明确拦截。
- 损坏/篡改的 ShareCode 在加载时**静默跳过**，不崩溃、不污染其它槽位。
- 支持保存、应用、删除；应用走严格分享码解码，失败不修改当前配置。

### 7.10 单模块重置

- 每个 M1–M6 页面提供“重置本模块”，M7 不提供。
- 只把当前模块恢复为当前基准预设的值，不影响其它模块、元信息或安装模式。
- 重置后模块改动计数归零，页面状态点与摘要即时刷新。

---

## 8. 三栏内容与交互

### 8.1 顶部工具栏

- 窗口标题（任务栏 / Alt+Tab）使用 `app.title`：中文 `GOH FrameTune — 地狱之门性能优化`，英文 `GOH FrameTune — Call to Arms - Gates of Hell: Ostfront Performance Tuner`。
- 左侧：Logo 方案 B + `GOH FrameTune` + `v2.2.3` 版本徽章 + `by otto karius`；版本徽章与 `Product.AppVersion` 单一来源。
- 版本胶囊：自动检测游戏目录与 `resource/gamelogic.pak`；读取 `binaries/x64/call_to_arms.exe` 文件版本并把 `v1.0.6.9` 规范化为 `v1.069.0`。
- 三档预设：轻度 / 中度 / 极致。
- 右侧：`自动检测`、`浏览`、`设置` 与 `中文 / EN` 切换。
- 语言切换后重建完整界面，但保留配置、游戏目录、预检/冲突/体检结果、日志、状态与模块选择。

### 8.2 左栏

- 模块导航 M1–M7；状态点与改动数徽章。
- 自定义方案槽位：下拉选择、保存、应用、删除。
- 底部工具：**导入 / 导出分享码**、设置、赞赏支持。安全清理已迁至右栏主操作区；v2.2.0 **移除了 GUI 的导入/导出 JSON 按钮**，JSON 仅保留在 CLI。

### 8.3 中栏

- 顶部折叠安装条（见 7.8）。
- 下方滚动区：
  - 页面标题 + 模块说明 + 改动数徽章 + 重置本模块；
  - 当前模块参数卡片；
  - 卡内启用开关直接写回配置并更新左栏状态点与右栏摘要。
- M7 为纯只读体检页：显示 `options.set` 来源、显卡、分辨率、窗口模式、高/中/良计数与逐项建议；没有任何写入控件。

### 8.4 右栏

- **实时构建预演摘要**：模式、启用模块数、目标路径、输出预估、内容树哈希。
- **跨 Mod 冲突体检**：本地 mods + Steam Workshop 400750；递归解析 `<mod>\resource\*.pak/.pat/.zip` 并按 `resource/` 挂载路径比较。
- **扫描冲突 / 预检**：只读生成计划 + 精确路径冲突扫描，零写盘。
- **确认并安装 Mod / 确认并导出 Mod**：后台 staging → 独立审计 → 提交/回滚。
- **安全清理 Mod**：位于右侧主操作区，只列出带有效归属清单的托管 Mod，二次确认后逐个调用 `AtomicPublisher.RemoveManagedMod`；外源 Mod 与游戏目录永不被删除。
- **运行日志**：带时间戳的等宽日志，最多保留 400 行；支持复制全文与清空。
- **底部状态栏**：状态圆点、当前状态、`PAK 只读`。

---

## 9. 本机 options.set 只读画质瓶颈体检

`src/Core/OptionsDiagnostic.cs` 是 v2.2.0 新增、2.2.3 继续保留的只读诊断核心：

- 默认扫描 `Document\my games\gates of hell\profiles`；
- 按 `LastWriteTimeUtc` 降序选择**最新**的 `options.set`；
- 兼容显式文件路径与 profiles 目录；
- 严格使用 `FileMode.Open + FileAccess.Read + FileShare.ReadWrite`，**不包含任何写盘、创建目录、删除或移动文件的 API**；
- 只读上限 8 MB；剥离可选 UTF-8 BOM 后交给 `GemParser` 严格解码；
- 定位 `{options {video ...}}`，缺失节点安全跳过；
- 评估 14 个重点画质项：抗锯齿、SSAO、水面、法线/视差、阴影、轮廓光、高光、景深、辉光、草地、垂直同步、细节、模型质量、特效质量；
- 每项分为高 / 中 / 良好三级，并给出中英双语建议；
- 裸开关 `{rim_light}` / `{specular}` 无值时按 `on` 识别；
- 损坏语法、缺失文件、空文件、缺失 video 节点都收敛为 `Found=false` + 中文错误，不抛出到 UI；
- 体检前后必须保持文件**字节长度、LastWriteTimeUtc 与 SHA-256 100% 不变**。

M7 页面只负责展示与重新体检；体检结果不会写回 `options.set`，也不会自动改动 Mod 配置。

---

## 10. 设置与关于三页签

`src/App/SettingsDialog.cs` 固定三个页签：

| 页签 | 内容 |
|---|---|
| 常规设置 | 界面语言、双主题、默认安装模式、确认前自动冲突提醒 |
| 路径与安全 | 游戏目录、自定义输出目录、一键打开 mods、只读打开 options.set、安全边界说明 |
| 关于 | Logo、版本、作者、运行环境、四大安全原则、版本更新卡片、检测更新、GitHub 仓库、复制环境诊断信息、赞赏支持 |

- 页签使用 `SegmentedControl`，支持切换与越界安全忽略。
- 双主题与中英双语即时生效；设置保存到 `%LOCALAPPDATA%\GOHFrameTune\config.ini`。
- 关于页版本行不缓存，实时读取主窗体 `CurrentGameVersionSummaryText`（即顶栏版本胶囊），并在页签切换与定时刷新时重新同步，保证与主界面 100% 一致。
- 关于页采用定稿文案 A：使用《战争号令:地狱之门》/ Call to Arms - Gates of Hell: Ostfront 官方全称，不出现与真实战斗规模不符的夸大或失真表述。
- 主窗体、设置对话框、赞赏对话框共用 `UiTheme.GetAppIcon()` 返回的同一品牌图标，三者均满足 `Icon != null` 且 `ShowIcon == true`。
- 赞赏支持打开 `SponsorDialog`：内嵌 `assets/sponsor_qr.jpg`，解码后严格为 **1024 × 1024**，以纯白圆角卡片衬托，保证深色主题下扫码识别率。
- 资源名固定为 `GohFrameTune.Assets.sponsor_qr.jpg`；构建与测试都必须带 `/resource`，否则赞赏码为空。

### 10.1 关于页“版本更新”卡片

「四大安全原则」下方是紧凑的「版本更新」卡片，操作区固定四个按钮：**检测更新**、**GitHub 仓库**、**复制环境诊断**、**赞赏支持**。检测更新为手动主按钮，GitHub 仓库为次级按钮。

| 状态 | 徽章 | 内容 |
|---|---|---|
| 空闲 | Neutral | 尚未检测，提示点击下方「检测更新」；启动时绝不自动请求 |
| 检测中 | Info | 显示“正在连接 GitHub Releases...”，检测按钮禁用防重入 |
| 发现新版本 | Warning | 显示远端版本、当前版本、发布时间、更新说明、可选官方 SHA-256，以及打开发布页 / 下载安装版 / 下载便携版链接 |
| 已是最新 | Success | 显示当前版本已是最新 |
| 失败 | Danger | 显示双语错误原因与打开发布页安全兜底按钮 |

网络与安全边界：

- **纯手动**：只有用户点击「检测更新」才进入检测；没有启动自动检查、定时检查或后台轮询。
- **只读 HTTPS GET**：只读取 GitHub Releases 公开元数据；主 API 响应上限 2 MB，可选 `.sha256` 文本上限 4 KB，网页降级与 Atom 响应上限各 512 KB，超时 10 秒。
- **API 优先、网页只读降级**：优先请求 `api.github.com`；匿名配额返回 403/429 或响应畸形时，改用 `github.com/.../releases/latest` 的 302 跳转解析 tag。已是最新时立即返回，不再请求 `expanded_assets`、`releases.atom` 或 `.sha256`；发现新版本时才只读补齐附件与纯文本说明，任一增强步骤失败都不抹杀新版本与发布页按钮。
- **域名白名单**：仅允许 `api.github.com`、`github.com` 与 `*.githubusercontent.com` 的 HTTPS 地址；拒绝 `http://`、空白/控制字符、userinfo、相似域名和未知域名，重定向逐跳校验且最多 5 跳。
- **不上传、不落盘、不执行**：不发送本机文件、配置、路径、Mod 或隐私；不在应用内下载 EXE/ZIP，不写临时安装包，不启动远端程序。
- **方案 A 浏览器下载**：所有发布页与附件链接统一交给默认浏览器；用户下载后用 Release 中的 `.sha256` 自行核对，降低内置下载器触发杀软误报的风险。
- **错误收敛**：`SecurityException`、超时、超限、`WebException`、畸形 JSON、非法 `tag_name`、空响应等全部收敛为 `Status=Error`，不向 UI 抛出未捕获异常，`ReleaseUrl` 安全回退到固定发布页。
- **重建保留**：语言与主题切换走 `RebuildUi`，`_lastUpdateResult`、忙碌标记与请求序号跨重建保留；旧控件释放前先断开关于页与更新卡片引用，避免释放期间重排。
- **外链统一拦截**：所有外链先经过 `UpdateService.IsSafeGitHubHttpsUrl`，校验失败只显示提示，绝不调用 `Process.Start`。

> 诚实边界：核心功能完全离线运行，绝不上传本机文件或隐私；仅在用户主动点击「检测更新」时，通过 HTTPS 只读查询 GitHub Releases 公开版本信息。

---

## 11. 状态、反馈与错误

| 状态 | 视觉 | 文案/行为 |
|---|---|---|
| 就绪 | 冷青圆点 | `就绪 · 原版 PAK 只读保护已启用` |
| 检测中 | 琥珀 | 版本胶囊显示“正在验证…” |
| 已验证 | 柔绿胶囊 | `Call to Arms - Gates of Hell: Ostfront · v1.069.0 已验证` |
| 版本不符 | 琥珀胶囊 | 明确显示检测版本与需求版本 |
| 预检中 | 琥珀状态 | 禁用主动作，日志写开始 |
| 预检完成 | 冷青状态 | `预检完成，未写入任何文件。` |
| 体检完成 | 柔绿/琥珀徽章 | 高 / 中 / 良好计数与逐项建议 |
| 发布中 | 琥珀状态 | 主动作禁用，防并发重入 |
| 发布成功 | 柔绿状态 + 成功对话框 | 路径、模式、文件数、字节、树 SHA-256、是否覆盖 |
| 失败 | 红线状态 + MessageBox | 中文原因；不破坏当前输入 |
| 导入失败 | 对话框内错误 + 状态行 | 当前 UI/配置零污染 |

错误文案必须说明**发生了什么、用户能做什么**，不使用裸异常堆栈。

---

## 12. 高 DPI 与原生行为

- `Program.Main` 在创建任何窗口前设置 `SetProcessDpiAwarenessContext(-4)`（Per-Monitor V2）。
- API 不存在时回退 `SetProcessDPIAware()`；均失败时保持系统默认，不崩溃。
- `AutoScaleMode.Dpi`，字体使用 pt，布局使用 DPI 缩放后的像素。
- 自绘控件开启：`UserPaint`、`AllPaintingInWmPaint`、`OptimizedDoubleBuffer`、`ResizeRedraw`、`SupportsTransparentBackColor`。
- 所有几何绘制使用 `SmoothingMode.AntiAlias`、`PixelOffsetMode.HighQuality`。
- 路径、日志、数值使用等宽字体，避免缩放后列错位。

---

## 13. 线程、导入与安全

### 13.1 背景任务

- 在 UI 线程先 `Config.Clone()` 生成纯 C# 快照。
- 后台线程只使用快照、字符串和 `PakReader`，**零 WinForms 控件访问**。
- 回写 UI 统一经过 `IsDisposed`、`Disposing`、`IsHandleCreated`、`BeginInvoke`。
- `Interlocked.CompareExchange` 防并发重入；主按钮/预检按钮在任务期间禁用。

### 13.2 严格导入

- GUI 仅保留分享码入口；JSON 导入/导出移到 CLI，避免误操作与界面膨胀。
- 分享码支持 `GOHFT2:` 与旧版 `GOHFT1:`；SHA-256 截断校验 + zlib Adler-32。
- 失败只返回中文错误，**不修改当前配置**。
- 即使当前 ModName 临时非法（如 `CON`），合法分享码仍可恢复状态。
- 本地方案槽位加载时对损坏/篡改 ShareCode 静默跳过。

### 13.3 写入安全

- 原版 `gamelogic.pak` 只读打开。
- 生成先写 staging，独立审计通过后才替换目标；失败自动回滚。
- 覆盖只接受有效归属清单的托管目录；外源同名 Mod 硬拒绝。
- 清理只调用 `AtomicPublisher.RemoveManagedMod`，自动跳过外源 Mod。
- 归属清单当前写入 `2.2.3`，同时兼容 `2.0.0` / `2.1.0` / `2.2.0` / `2.2.1` / `2.2.2` 五代旧清单：可验证、可覆盖、可安全清理，并拒绝空值或非法版本。
- CLI 单独指定 `--output-dir` 时自动切换为自定义导出；与 `--install-to-game-mods` 同时出现时以退出码 `2` 拒绝。
- M7 不生成 `resource/entity/fx/` 下任何文件。

### 13.4 按需只读网络

- 核心生成、审计、发布、冲突扫描、分享码与 `options.set` 体检路径均不包含 HTTP 调用。
- 唯一联网入口为关于页「检测更新」，且必须由用户点击；`UpdateService.CheckLatest` 不在静态构造函数、启动路径或后台定时器中调用。
- `UpdateService.DefaultFetchBytes` 只执行 HTTPS GET：TLS 1.2/1.3、手动重定向、逐跳白名单、2 MB / 4 KB 上限与 10 秒超时。
- 测试通过注入 `UpdateFetchBytes` 与 `UpdateResolveRedirectLocation` 完全离线模拟 JSON、网页 302、SHA-256、超时、超限、403 限流、仅便携版附件与双通道失败；自动化测试绝不请求 `api.github.com` 或任何真实网络地址。
- 更新结果只包含公开版本元数据，不采集主机名、用户名、路径、IP、Mod 列表或配置；应用内不下载、不写盘、不执行远端文件。

> 核心功能完全离线运行，绝不上传本机文件或隐私；仅在用户主动点击「检测更新」时，通过 HTTPS 只读查询 GitHub Releases 公开版本信息。

---

## 14. 可访问性与键盘

- 所有交互控件可获得焦点，按钮/分段/开关/导航均有可见焦点框。
- `Tab` 顺序遵循：左栏预设/导航 → 中栏安装条/元信息 → 模块内容 → 右栏动作。
- 快捷键：

| 快捷键 | 动作 |
|---|---|
| `Ctrl+O` | 选择游戏目录 |
| `Ctrl+G` | 确认并安装 / 确认并导出 Mod |
| `Ctrl+Shift+C` | 复制 GOHFT2 分享码 |

- 状态不只靠颜色：文字、圆点、徽章、禁用态共同表达。
- 最小 1120×720 下，中栏和右栏保留滚动，不裁掉关键动作。

---

## 15. 验收基线

- 编译：C# 5，`/warn:4 /warnaserror+ /optimize+ /codepage:65001`，0 警告。
- UI 冒烟测试（14 项，隔离 `%TEMP%` 配置，全部非阻塞、绝不 `ShowDialog`）：
  - 中文 `GOH FrameTune — 地狱之门性能优化` / 英文 `GOH FrameTune — Call to Arms - Gates of Hell: Ostfront Performance Tuner` 窗体标题；
  - 中/英主按钮在游戏 mods / 自定义目录两种模式下的四种精确文案；
  - 语言与模式切换保留全部输入；
  - 三预设往返；
  - 滑块真实值与 `%` 显示无 ×100 失真；
  - 折叠安装条默认折叠、可展开收起；
  - 日志复制与清空；
  - 双主题切换保留 Mod 名、显示名、滑块值与日志；
  - 自定义方案保存/应用/删除、重名/超上限/空名拦截；
  - M1 改动计数与单模块重置归零；
  - GUI 无 JSON 按钮、无旧工作台标题、无原生 TrackBar；
  - GOHFT2 / GOHFT1 严格导入与损坏隔离；
  - M7 载入体检结果后仍 `IsModule7ReadOnly == true`、`ActiveModuleWriterCount == 0`；
  - 设置对话框三页签、双主题、双语；
  - 赞赏码非空且精确 1024×1024；
  - 主窗体 / `SettingsDialog` / `SponsorDialog` 均 `Icon != null`、`ShowIcon == true`，且复用同一品牌图标；
  - 关于页 `AboutGameVersionText` 与主窗体 `CurrentGameVersionSummaryText` 实时完全一致；
  - 关于页存在「检测更新」「GitHub 仓库」按钮，初始为空闲态且不自动联网；
  - 注入 v2.3.0 离线响应后返回 `UpdateAvailable`、显示下载按钮且状态含 `2.3.0`；随后 `UpToDate` / `Error` 状态文本正确切换；
  - 语言（en-US / zh-CN）与主题（Light / Dark）重建后保留最近检测状态；
  - `IsCleanupButtonInRightPanel == true` 且 `IsCleanupButtonInLeftTools == false`；
  - `assets/app.ico` 精确 7 帧（16/24/32/48/64/128/256），逐帧宽高与数据完整。
- 核心测试：
  - 归属清单 2.2.3 写入，兼容 2.0.0 / 2.1.0 / 2.2.0 / 2.2.1 / 2.2.2 验证、覆盖与清理；
  - `UpdateService` SemVer 预发布权重与非法版本拒绝、GitHub HTTPS 白名单、v2.3.0 完整解析与附件过滤、第二跳 SHA-256、同版本/低版本不拉取 `.sha256`；
  - `UpdateService` 对 `SecurityException`、超时、超限、`FormatException`、畸形 JSON、非法 tag、空响应与 `WebException(Timeout)` 全部收敛为双语 `Error`，`ReleaseUrl` 安全回退；
  - Localization 精确断言中英顶栏标题、官方全称、作者行与定稿关于文案 A（不含被禁用的夸大表述）；
  - `AppConfigStore` 主题默认/往返/未知回退、确认前扫描、方案槽位上限/名称清洗/损坏 ShareCode 跳过；
  - `OptionsDiagnostic` 高/中/良分级、裸开关、缺失节点、损坏/缺失文件、多 Profile 最新选择、真实 `options.set` 零改动；
  - CLI `--config` / `--export-config` / `--json` / `--output-dir` / `--install-to-game-mods` 互斥退出码 2，JSON 兼容输出完整保留。
- 构建：`dist\GOHFrameTune.exe` 单文件；`dist\GOHFrameTune.exe.sha256` 为 64 位小写 SHA-256。
- 打包：`package.cmd` 产出 Portable ZIP、Setup EXE 与各自 sidecar；`test.cmd` 校验哈希格式、沙盒解压 4 文件、静默安装后 EXE 哈希严格匹配、静默卸载后沙盒目录彻底清理。
- 便携验证：复制 EXE 到 `%TEMP%` 后 `--version` 精确输出 `GOH FrameTune 2.2.3 — by otto karius`，严格 UTF-8，em dash 精确存在且无 U+FFFD。
- 测试基线：**135 个用例，134 通过、1 条跨引擎基线按 `GOH_PYTHON_BASELINE` 环境变量跳过，0 失败，0 编译警告**。
- 工作区：无 `obj\`、无临时脚本/日志；仅保留交付源码、资产、测试、构建与文档。

---

## 16. 发布形态：Portable 与 Setup

### 16.1 Portable 便携压缩包

`dist\GOHFrameTune_v2.2.3_Portable.zip` 顶层为 `GOHFrameTune_v2.2.3_Portable\`，固定 4 个文件：

```text
GOHFrameTune_v2.2.3_Portable\
├─ GOHFrameTune.exe
├─ GOHFrameTune.exe.sha256
├─ README.md
└─ 使用说明.txt
```

- 解压即用，不写注册表、不创建快捷方式；
- 删除解压目录即完成卸载，不残留系统状态；
- `test.cmd` 会在 `%TEMP%` 沙盒内解压并断言 4 个文件齐全。

### 16.2 Setup 安装程序与安全卸载

`dist\GOHFrameTune_v2.2.3_Setup.exe` 是同源单文件图形化安装器：

- 默认安装到 `%LOCALAPPDATA%\Programs\GOHFrameTune`，免 UAC；
- 仅写 5 个程序文件、用户选择的桌面/开始菜单快捷方式与 HKCU 卸载信息；
- 卸载入口：Windows 设置 → 应用 → 已安装的应用 → **GOH FrameTune**，或开始菜单「卸载 GOH FrameTune」；
- 卸载只移除上述 5 个程序文件、快捷方式与 HKCU 卸载项；游戏目录、`mods`、`options.set`、备份目录与 `%LOCALAPPDATA%\GOHFrameTune\config.ini` 均不受影响；安装目录中若有其它文件会保留，只有空目录才移除；
- 静默验包命令（`0` 成功）：

```bat
GOHFrameTune_v2.2.3_Setup.exe /silent /dir="%TEMP%\setup_sandbox" /no-shortcuts /no-registry /no-launch
GOHFrameTune_v2.2.3_Setup.exe /uninstall /silent /dir="%TEMP%\setup_sandbox" /no-shortcuts /no-registry
```

`test.cmd` 会将 Setup 复制到 `%TEMP%` 沙盒，依次执行上述命令，断言退出码为 `0`、安装后的 `GOHFrameTune.exe` SHA-256 与 `dist` 主程序严格一致，并确认卸载后沙盒目录彻底消失。
