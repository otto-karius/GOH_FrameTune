# GOH FrameTune 2.2.2

**《战争号令:地狱之门》 / Call to Arms - Gates of Hell: Ostfront 性能优化 Mod 生成器**  
便携版 + 单文件安装版  
作者：otto karius

---

## 1. 这是什么？

GOH FrameTune 是一个面向《战争号令:地狱之门》（Call to Arms - Gates of Hell: Ostfront）的本地桌面工具。它读取游戏原版 `gamelogic.pak`，按你的选择生成一个独立的性能优化 Mod，并安全安装到游戏 `mods` 目录，或导出到你指定的自定义目录。

它不是“一键改游戏文件”的工具。原版 PAK、`options.set`、真实 mods 目录与备份目录均不会被本工具修改；工具只读取原版 PAK，并写入自己托管的 Mod。新增的 `options.set` 画质瓶颈体检也是严格只读的。

### v2.2.2 亮点

- **手动检测更新**：设置 → 关于新增「检测更新」，仅在用户主动点击时通过 HTTPS 只读查询 GitHub Releases 公开版本信息；绝不上传本机文件或个人隐私。
- **GitHub 仓库入口**：设置 → 关于新增「GitHub 仓库」，仅用默认浏览器打开固定项目地址。
- **方案 A 浏览器下载**：发现新版本后只提供发布页 / 安装版 / 便携版链接，由浏览器下载并由用户核对 SHA-256；应用内不下载、不执行任何远端文件，降低杀软误报风险。
- **双格式发布**：新增同源单文件图形化 Setup 安装器（含图形卸载）与 Portable ZIP 一键打包流水线。
- **关于页版本实时同步**：关于页版本行直接读取主界面顶栏版本胶囊，永远一致；关于文案采用定稿文案 A。
- **安全清理迁移**：安全清理 Mod 移至右侧主操作区，与摘要、冲突、动作、日志同列。
- **UI 方案 5 双主题**：精密光学深海蓝（默认）+ 晨雾光学浅色，一键切换且保留全部输入与日志。
- **Logo 方案 B**：精密速度表盘盾徽，`assets/app.ico` 含 16/24/32/48/64/128/256 七帧，主窗体、设置与赞赏对话框共用同一 Logo。
- **“确认”文案体系**：游戏 mods 模式显示「确认并安装 Mod」，自定义目录模式显示「确认并导出 Mod」。
- **设置与关于三页签**：常规设置 / 路径与安全 / 关于。
- **内嵌高清赞赏码**：`assets/sponsor_qr.jpg` 以资源形式编入 EXE，解码后严格 1024×1024。
- **本机 options.set 只读体检**：按最新 Profile 自动选择，14 项画质高/中/良分级，零写入。
- **折叠安装条**：默认折叠，需要时展开修改目标。
- **自绘精密滑块**：真实值与 `%` 显示分离，无 ×100 失真。
- **本地自定义方案槽位**：最多 12 条，保存/应用/删除，损坏分享码静默跳过。
- **单模块重置**：只把当前模块恢复基准预设，不影响其它模块。
- **移除 GUI JSON 入口**：界面只保留分享码；`--config` / `--export-config` / `--json` CLI 兼容完整保留。

### 核心能力

- 原生 WinForms 高 DPI 界面，中文 / English 实时切换
- 三档预设 + M1–M6 精细参数 + M7 只读红线与体检页
- 严格 `GOHFT2:` / `GOHFT1:` 分享码
- 本地与 Steam Workshop 400750 冲突预检，含 `<mod>\resource\*.pak` 内嵌归档
- staging → 独立审计 → 原子替换/回滚
- 单文件 `dist\GOHFrameTune.exe`，无需安装
- 核心功能完全离线运行；只有手动「检测更新」会进行只读 HTTPS 查询，且不下载任何安装包、不上传任何内容。

---

## 2. 运行要求

| 项目 | 要求 |
|---|---|
| 系统 | Windows 10 / 11（64 位） |
| 运行时 | .NET Framework 4.8（Windows 10/11 通常已自带） |
| 游戏 | 《战争号令:地狱之门》 / Call to Arms - Gates of Hell: Ostfront，Steam App ID `400750` |
| 目标版本 | **v1.069.0** |
| 权限 | 对游戏 `mods` 目录有写入权限（或使用自定义导出目录） |

> 工具会把可执行文件的 `1.0.6.9` 文件版本规范化为游戏展示版本 `v1.069.0`。如果状态胶囊显示暖铜或红色，仍可浏览游戏目录并检查版本；版本不匹配时请先更新游戏。

---

## 3. 快速开始

1. **双击 `dist\GOHFrameTune.exe`**。不会出现控制台黑框。也可运行 `dist\GOHFrameTune_v2.2.2_Setup.exe` 按向导安装，或解压 `dist\GOHFrameTune_v2.2.2_Portable.zip` 直接使用。
2. 等待顶部状态胶囊自动检测游戏目录与版本：
   - 绿色：`Call to Arms - Gates of Hell: Ostfront · v1.069.0 已验证`
   - 橙色/红色：点击「自动检测」或「浏览...」选择游戏根目录。
3. 在顶栏选择预设：**轻度 / 中度 / 极致**。
4. 在 M1–M6 中按需微调；M7 只读，不产生任何写入。
5. 展开中栏顶部「安装与输出」条，确认：
   - 安装模式：`安装到游戏 mods 目录（默认）` 或 `导出到自定义目录`；
   - 最终写入路径；
   - Mod 目录名、显示名、描述。
6. 点击右栏 **「扫描冲突 / 预检」**。此步骤只读，不写盘。
7. 点击主按钮：
   - 游戏 mods 模式：**「确认并安装 Mod」**；
   - 自定义目录模式：**「确认并导出 Mod」**。
8. 成功后会显示：目标绝对路径、安装模式、文件数 / 总字节、内容树 SHA-256、是否覆盖旧版本，并提供「打开目标目录」。
9. 按你当前使用的 Mod 管理方式启用本 Mod，然后**完全退出并重新启动游戏**；只回主菜单不一定会重新加载 Mod。

> 默认 Mod 目录名：`GOH_FPS_MAX`，默认游戏内显示名为 `GOH FPS MAX`。可在中栏修改，但必须使用合法 Windows 子目录名；`CON`、`PRN`、`NUL`、`COM1` 等保留名会被明确拒绝。

### 3.1 Portable 便携压缩包

`dist\GOHFrameTune_v2.2.2_Portable.zip` 解压即用，不写注册表、不创建快捷方式：

- 顶层目录 `GOHFrameTune_v2.2.2_Portable\` 固定包含 4 个文件：`GOHFrameTune.exe`、`GOHFrameTune.exe.sha256`、`README.md`、`使用说明.txt`；
- 将整个目录放到任意可写位置，双击 `GOHFrameTune.exe` 即可；
- 用 sidecar 校验完整性：

```powershell
$expected=(Get-Content .\GOHFrameTune.exe.sha256).Split(' ')[0]
(Get-FileHash .\GOHFrameTune.exe -Algorithm SHA256).Hash.ToLower() -eq $expected
```

- 删除整个解压目录即完成“卸载”，不会残留注册表项或快捷方式。

### 3.2 Setup 安装程序（含安全卸载）

`dist\GOHFrameTune_v2.2.2_Setup.exe` 是单文件图形化安装器：

- 双击后按向导选择安装位置、桌面/开始菜单快捷方式；
- 默认安装到 `%LOCALAPPDATA%\Programs\GOHFrameTune`，无需管理员权限；安装路径不能位于 Windows、Program Files 或 ProgramData 系统目录；
- 仅写入 5 个程序文件（`GOHFrameTune.exe`、`GOHFrameTune.exe.sha256`、`README.md`、`使用说明.txt`、`Uninstall.exe`）、用户选择的快捷方式与 HKCU 卸载信息；
- **绝不删除或修改**游戏目录、`mods`、`options.set`、备份目录或 `%LOCALAPPDATA%\GOHFrameTune\config.ini`；
- 卸载入口：Windows 设置 → 应用 → 已安装的应用 → **GOH FrameTune**，或开始菜单「卸载 GOH FrameTune」；仅移除上述 5 个程序文件、快捷方式与 HKCU 卸载项，只有空安装目录才会被移除；
- 静默安装/卸载（供自动化验包，`0` 表示成功）：

```bat
GOHFrameTune_v2.2.2_Setup.exe /silent /dir="D:\Tools\GOHFrameTune" /no-shortcuts /no-registry /no-launch
GOHFrameTune_v2.2.2_Setup.exe /uninstall /silent /dir="D:\Tools\GOHFrameTune" /no-shortcuts /no-registry
```

---

## 4. 安装模式与“确认”文案

### 4.1 安装到游戏 mods 目录（默认）

最终路径：

```text
<游戏根目录>\mods\<Mod 目录名>
```

- 主按钮：**确认并安装 Mod** / **Confirm & Install Mod**
- 覆盖旧版前，工具会验证目标目录带有效 `.goh_frametune_manifest.json` 归属清单。
- **外源同名 Mod 绝不会被覆盖**。
- 写入在 staging 中完成；独立审计通过后才提交；提交失败会自动回滚。

### 4.2 导出到自定义目录

最终路径：

```text
<自定义输出目录>\<Mod 目录名>
```

- 主按钮：**确认并导出 Mod** / **Confirm & Export Mod**
- 不会写入游戏 `mods` 目录。
- 适合先检查输出、手动分发或做版本对比。
- 仍需游戏原版 PAK 作为只读输入。

> 语言、主题、安装模式任意切换后，主按钮都会按**当前模式**重新取词，不会残留上一个模式的文案。

---

## 5. 三档预设

| 预设 | Haze 推远 | 植被稀疏 | 草地距离 / 密度 | 安全装饰 LOD | 履带印数量 / 秒数 |
|---|---:|---|---:|---:|---:|
| 轻度 | 60% | 关闭 | 2200 m / 60% | 80% | 500 / 20 |
| 中度 | 85% | 树木/灌木 50%，岩石 70% | 1200 m / 30% | 60% | 250 / 12 |
| 极致 | 95% | 全部 99% | 200 m / 1% | 40% | 120 / 8 |

极致预设还会关闭风场与轮廓光（`disable_wind` / `disable_rim_light`）。预设只修改模块参数，保留你已填写的 Mod 元信息和安装模式。

---

## 6. 模块说明

### M1 环境与天气

- **雾 Haze**：原版 / 平滑推远 / 关闭。平滑推远支持 0–98% 精确比例。
- **Ocean WaveWorks**：原版 / 轻度降浪 / 极简静水。
- **后处理**：景深、光散射、辉光、镜头污渍、屏幕增亮、颜色遮蔽。
- **天气粒子**：关闭雨粒子、关闭雪粒子（保留声音）。
- **风与边缘光**：`disable_wind`、`disable_rim_light`。
- **west/wip**：可选包含西线 WIP 环境文件。

### M2 实体上限

- 9 个实体组多人/单人成对上限：尸体、损毁载具、各类碎片、掉落物、装备遗留、弹坑。
- 2 个裸 limit：`shell_auto`、`shell`。
- 可开启小碎片与弹壳即时移除。
- **`mine = 9999` 为硬锁定**，界面不提供写入控件，审计也会校验。

### M3 植被与岩石

- 树木、灌木、苔藓岩石 2D/2E、小型岩石、散布小型岩石的删除概率。
- 严格 0–99%，每档 1% 精确步长。
- 延迟模式：错峰 `0.25 0.2` / 兼容 v3 固定 `0.01`。
- 不会触碰作战单位。

### M4 3D 草地

- 草地可视距离 0–3500 m。
- 草地密度 1–100%，真实值以 0.01 保存，不会出现 ×100 失真。

### M5 非作战 LOD

- 12 类安全装饰 LOD 距离缩放：25–100%。
- 可剥离装饰法线/视差与投射阴影。
- **14 类作战 LOD 硬锁定**：`human`、`stuff_weapon`、`tracer`、`cannon`、`vehicle`、`vehicle_plane`、`stuff_grenade`、`stuff_mine`、`concrete`、`decor_building`、`decor_landmark`、`decor_trench`、`huge`、`enormous`。这些类始终使用原版距离。

### M6 履带印

- 履带印数量上限：20–1000。
- 留存秒数：3–30 秒。
- 通过 `fxmanager` 单点控制，避免与其它特效 Mod 叠加。

### M7 高危红线与画质体检（只读）

M7 **不生成任何文件**，只解释风险并展示本机画质体检：

- 禁止输出 `resource/entity/fx/` 下的任何内容；
- 大量燃烧动态点光源会显著增加 CPU/GPU 压力；
- 一张地图只保留一个动态光源总览 Mod；
- 本页没有开关、输入框或写入按钮；
- 可点击「开始只读体检 / 重新体检」，读取本机最新 Profile 的 `options.set`。

---

## 7. 双主题、设置与关于

### 7.1 双主题

- **精密光学深海蓝（默认）**：深海蓝画布、冷青高光，适合夜间与长时间调校。
- **晨雾光学浅色**：雾白画布、低对比边界，适合白天与投影环境。
- 入口：顶部「设置」→ 常规设置 → 界面主题，或直接切换主题分段。
- 主题只改变界面配色，不影响任何 Mod 输出；切换后 Mod 名、显示名、滑块值、日志、预检与体检结果完整保留。

### 7.2 设置与关于三页签

| 页签 | 内容 |
|---|---|
| 常规设置 | 界面语言、双主题、默认安装模式、确认前自动冲突提醒 |
| 路径与安全 | 游戏目录、自定义输出目录、打开 mods、只读打开 options.set、安全边界 |
| 关于 | Logo、版本、作者、运行环境、四大安全原则、「检测更新」、「GitHub 仓库」、复制环境诊断、赞赏支持 |

关于页的版本行不做缓存，而是实时读取主界面顶栏版本胶囊，因此“未验证 / 正在验证 / 已验证 / 版本不符”等状态与主界面 100% 一致。关于文案采用定稿文案 A，使用《战争号令:地狱之门》/ Call to Arms - Gates of Hell: Ostfront 官方全称，不使用与真实战斗规模不符的夸大表述。主窗体、设置对话框与赞赏对话框共用同一品牌 Logo，并统一 `ShowIcon = true`。

设置保存在 `%LOCALAPPDATA%\GOHFrameTune\config.ini`，包含 `theme`、`auto_scan_before_confirm` 与最多 12 条自定义方案槽位。

### 7.3 检测更新与 GitHub 仓库

> 核心功能完全离线运行，绝不上传本机文件或隐私；仅在用户主动点击「检测更新」时，通过 HTTPS 只读查询 GitHub Releases 公开版本信息。

- 入口：顶部「设置」→「关于」→「检测更新」或「GitHub 仓库」。
- **纯手动触发**：启动、打开设置、切换语言/主题、生成/安装 Mod 时都不会自动联网，也不存在后台定时检查。
- **只读 HTTPS**：点击后只向固定地址 `https://api.github.com/repos/otto-karius/GOH_FrameTune/releases/latest` 发起 GET，读取公开的版本号、发布说明与附件元数据；发现新版本时可再读取一个不超过 4 KB 的 `.sha256` 文本。不上传任何本机文件、配置、路径、Mod、日志或个人信息。
- **白名单与安全回退**：只接受 `api.github.com`、`github.com` 与 `*.githubusercontent.com` 的 HTTPS 地址；拒绝 `http://`、userinfo、空白/控制字符、相似域名与未知域名。超时、限流、404、畸形 JSON、非法版本等全部收敛为双语错误提示，发布页按钮安全回退到固定 GitHub Releases 页面。
- **方案 A：浏览器下载**：发现新版本后只显示「打开发布页」「下载安装版」「下载便携版」链接，全部交给系统默认浏览器处理。应用自身**不下载、不落盘、不执行**任何远端 EXE/ZIP，避免内置下载器触发杀软误报；下载后请用 Release 中的 `.sha256` 自行核对。
- 「GitHub 仓库」只会用默认浏览器打开固定项目地址 `https://github.com/otto-karius/GOH_FrameTune`，不会携带用户数据。
- 语言或主题重建界面时，最近一次检测结果与状态文本会保留；只有再次点击「检测更新」才会发起新的请求。

### 7.4 内嵌赞赏码

「关于」页的「赞赏支持」打开非模态赞赏对话框：

- 二维码来自 EXE 内嵌资源 `GohFrameTune.Assets.sponsor_qr.jpg`；
- 解码尺寸严格为 **1024 × 1024**；
- 以纯白圆角卡片衬托，深色主题下仍保持高扫码识别率；
- 仅限微信赞赏，不提供其它支付方式。

---

## 8. 本机 options.set 只读画质瓶颈体检

M7 页的体检会：

1. 默认扫描 `Document\my games\gates of hell\profiles`；
2. 按 `LastWriteTimeUtc` 选择**最新**的 Profile；
3. 以 `FileMode.Open + FileAccess.Read + FileShare.ReadWrite` 只读打开 `options.set`；
4. 严格 UTF-8 解码，剥离可选 BOM，上限 8 MB；
5. 解析 `{options {video ...}}`，缺失节点安全跳过；
6. 对 14 项重点画质给出高 / 中 / 良好分级与中英双语建议；
7. 裸开关 `{rim_light}` / `{specular}` 无值时按开启识别；
8. 损坏语法、缺失文件、空文件、缺失 video 节点都显示中文错误，不崩溃。

**零写入红线**：体检前后 `options.set` 的字节长度、`LastWriteTimeUtc` 与 SHA-256 必须 100% 不变。工具不创建、不修改、不备份任何 `options.set`。

---

## 9. 折叠安装条、自绘滑块与方案槽位

### 9.1 折叠安装条

- 默认折叠，只显示安装模式徽章、最终路径与「展开安装条」。
- 展开后可修改安装模式、Mod 目录名、显示名、描述与自定义输出目录。
- 折叠状态在主题重建、语言切换后保留。

### 9.2 自绘精密滑块

- 不使用原生 `TrackBar`，全部为自绘 `PrecisionTrackBar`。
- 真实值以 `double` 保存，显示层才乘 100 加 `%`。
- 步长吸附使用 `decimal`，按 `MidpointRounding.AwayFromZero` 取整。
- 例：`0.37 → 37%`，`0.635 → 0.64 → 64%`，绝不会出现 `3700%`。

### 9.3 本地自定义方案槽位

- 左栏「自定义方案槽位」支持保存、应用、删除。
- 最多 **12** 条；名称最多 **40** 字符，压平为单行并折叠空白。
- 重名（忽略大小写）、空名、超长名、超上限都会被明确拦截。
- 保存内容为当前配置的 `GOHFT2:` 分享码；读取兼容 `GOHFT1:`。
- 损坏或篡改的 ShareCode 在加载时静默跳过，不崩溃、不影响其它方案。

### 9.4 单模块重置

- M1–M6 每页提供「重置本模块」；M7 不提供。
- 只恢复当前模块到基准预设，不影响其它模块、元信息与安装模式。
- 重置后模块改动计数归零。

---

## 10. 冲突预检与安全清理

### 扫描冲突 / 预检

点击右栏「扫描冲突 / 预检」会：

1. 在内存中生成计划文件清单，不写盘；
2. 扫描本地 `<game>\mods`；
3. 扫描 Steam Workshop 400750 内容；
4. 对比 M1–M6 精确 VFS 路径；
5. 递归解析 `<mod>\resource\` 下的 `.pak`/`.pat`/`.zip` 内嵌条目，统一按 `resource/` 挂载路径参与比较；
6. 在右栏显示本地/Workshop 冲突 Mod 数与代表项。损坏归档只记录警告，不中断扫描。

### 安全清理

右侧主操作区「安全清理 Mod」：

- 只列出 `AtomicPublisher.ListManagedMods` 认可、带有效归属清单且非链接的目录；
- 外源 Mod 自动跳过，不会出现在删除列表；
- 勾选后需要二次确认；
- 每个目录调用 `AtomicPublisher.RemoveManagedMod` 再次校验；
- 归属清单当前写入 `2.2.2`，同时兼容 `2.0.0` / `2.1.0` / `2.2.0` / `2.2.1` 四代旧清单，可验证、覆盖与安全清理；
- 不使用「删除整个 mods 目录」这类危险操作。

---

## 11. 分享码与 CLI JSON

### 分享码（GUI 与 CLI）

左栏底部提供：

- 导入分享码
- 导出分享码

- `GOHFT2:`：当前标准，包含 schema 2 配置。
- `GOHFT1:`：旧版兼容读取。
- 载荷为 zlib 压缩的规范 JSON，末尾带 8 位小写 SHA-256 截断校验。
- 导出对话框支持复制与保存为文本文件。
- 分享码不包含游戏文件或本机绝对路径。
- 导入失败只显示中文错误，**不会修改当前界面或配置**。
- 即使当前 Mod 目录名处于临时非法状态（例如 `CON`），导入合法分享码仍可恢复合法配置。

### GUI JSON 入口已移除

v2.2.0 移除了界面上的「导入 JSON / 导出 JSON」按钮，避免误操作与界面膨胀。JSON 能力完整保留在 CLI：

```bat
GOHFrameTune.exe --config ".\my-config.json" --dry-run --json
GOHFrameTune.exe --preset light --export-config ".\light.json"
```

CLI JSON 输出仍保持稳定字段与键排序，可用于脚本、批处理与回归测试。

---

## 12. 快捷键

| 快捷键 | 动作 |
|---|---|
| `Ctrl+O` | 选择游戏目录 |
| `Ctrl+G` | 确认并安装 / 确认并导出 Mod |
| `Ctrl+Shift+C` | 复制 GOHFT2 分享码 |

全局快捷键在任意输入框聚焦时同样生效。

---

## 13. 命令行（CLI）

同一个 EXE 支持 CLI；有参数时不会启动 GUI。标准输出被重定向时仍保留管道输出能力。

```bat
GOHFrameTune.exe --version
GOHFrameTune.exe --help

REM 导出极致预设分享码
GOHFrameTune.exe --preset extreme --export-share-code

REM 只读预演，不写盘
GOHFrameTune.exe --preset medium --game-dir "C:\Program Files (x86)\Steam\steamapps\common\Call to Arms - Gates of Hell" --dry-run

REM 扫描冲突并以稳定 JSON 输出
GOHFrameTune.exe --preset light --scan-conflicts --json

REM 导出到自定义目录；单独给出 --output-dir 即自动自定义导出
GOHFrameTune.exe --preset light --output-dir "D:\GOH_Mods"

REM 等价写法：显式关闭游戏 mods 安装
GOHFrameTune.exe --preset light --no-install-to-game-mods --output-dir "D:\GOH_Mods"

REM 严格导入 JSON
GOHFrameTune.exe --config ".\my-config.json" --dry-run --json

REM 导出严格 JSON
GOHFrameTune.exe --preset light --export-config ".\light.json" --json
```

常用参数：

| 参数 | 说明 |
|---|---|
| `--lang zh-CN` / `--lang en-US` | 输出语言 |
| `--preset light/medium/extreme` | 内置预设 |
| `--config <文件>` | 严格 JSON |
| `--share-code <代码>` | GOHFT2/GOHFT1 |
| `--game-dir <目录>` | 游戏根目录 |
| `--output-dir <目录>` | 自定义导出目录；未同时指定 `--install-to-game-mods` 时自动切换为自定义导出 |
| `--install-to-game-mods` | 安装到游戏 mods（默认）；与 `--output-dir` 互斥 |
| `--no-install-to-game-mods` | 自定义导出 |
| `--dry-run` | 只生成计划，不写盘 |
| `--scan-conflicts` | 扫描冲突 |
| `--export-share-code` | 输出分享码 |
| `--export-config <文件>` | 导出严格 JSON |
| `--json` | 稳定 JSON 输出；不接受参数值 |

退出码：`0` 成功；`2` 可预期错误（未知参数、配置无效、路径错误、`--config` 与 `--preset`/`--share-code` 冲突、`--install-to-game-mods` 与 `--output-dir` 冲突等）。

---

## 14. 构建与验证（开发者）

### 构建

```bat
build.cmd
```

产物：

```text
dist\GOHFrameTune.exe
dist\GOHFrameTune.exe.sha256
```

- `csc.exe`：C# 5 / .NET Framework 4.8
- 编译参数：`/target:winexe /platform:anycpu /langversion:5 /warn:4 /warnaserror+ /optimize+ /codepage:65001 /win32icon:assets\app.ico`
- 嵌入赞赏码：`/resource:"assets\sponsor_qr.jpg",GohFrameTune.Assets.sponsor_qr.jpg`
- 构建前检查 `assets\app.ico` 与 `assets\sponsor_qr.jpg` 均存在。
- `dist\GOHFrameTune.exe.sha256` 内容为 `<64 位小写 sha256>  GOHFrameTune.exe`
- 构建脚本会清理 `obj\`，不留下临时编译产物。

### 打包（Portable + Setup）

```bat
package.cmd
```

`package.cmd` 先调用 `build.cmd`，再生成 Portable ZIP 与同源单文件 Setup：

```text
dist\GOHFrameTune.exe
dist\GOHFrameTune.exe.sha256
dist\GOHFrameTune_v2.2.2_Portable.zip
dist\GOHFrameTune_v2.2.2_Portable.zip.sha256
dist\GOHFrameTune_v2.2.2_Setup.exe
dist\GOHFrameTune_v2.2.2_Setup.exe.sha256
```

- Portable ZIP 顶层目录固定为 `GOHFrameTune_v2.2.2_Portable\`，内含 4 个交付文件；
- Setup 安装器由 `src\Installer\SetupAssemblyInfo.cs` 与 `SetupProgram.cs` 以 C# 5 编译，嵌入主程序、SHA-256、README 与使用说明；
- 三份产物的 sidecar 均为 `<64 位小写 sha256>  <文件名>`。

### 全量测试

```bat
test.cmd
```

流程：

1. 在 `%TEMP%` 隔离目录编译 Core（含 `UpdateService.cs` 与 `OptionsDiagnostic.cs`）；
2. 编译测试 Runner（含 `SettingsDialog.cs`，并嵌入赞赏码资源）；
3. 运行全部 E1 + E2 + UI 冒烟用例，其中 UpdateService 用例全部通过注入抓取器模拟，绝不发起真实网络请求；
4. 调用 `build.cmd`，校验 EXE SHA-256 sidecar、ICO ≥ 7 帧并覆盖 16/24/32/48/64/128/256、赞赏码存在且非空；
5. 复制 EXE 到 `%TEMP%`，验证 `--version` 严格 UTF-8 输出 `GOH FrameTune 2.2.2 — by otto karius`（em dash U+2014 精确存在且无 U+FFFD），以及 `--preset extreme --export-share-code`；
6. 调用 `package.cmd`，校验 ZIP / Setup 及其 sidecar，在 `%TEMP%` 沙盒解压 Portable ZIP 验证 4 文件，再静默安装 Setup 到隔离目录并校验 EXE SHA-256，最后静默卸载并确认沙盒目录彻底清理；
7. 清理临时目录与工作区任何 `obj\`。

当前基线：**128 个用例全部通过，0 失败，0 跳过，0 编译警告**。

### 目录结构

```text
GOH_FrameTune_EXE\
├─ assets\app.ico              七帧 16–256px 图标
├─ assets\sponsor_qr.jpg       1024×1024 微信赞赏码（编译时嵌入）
├─ src\Core\                   纯 C# 核心：解析、补丁、审计、发布、体检、按需更新检测、CLI
├─ src\App\                    WinForms 界面、双主题、控件、设置、对话框、入口
├─ src\Installer\              同源单文件图形化 Setup 安装/卸载器
├─ tests\                      核心测试、真实 PAK 基线、UI 冒烟测试
├─ build.cmd                   单文件便携构建
├─ package.cmd                 便携 ZIP + Setup EXE 双格式打包
├─ test.cmd                    全量测试与 EXE 验证
├─ dist\GOHFrameTune.exe       交付产物
├─ dist\GOHFrameTune.exe.sha256
├─ dist\GOHFrameTune_v2.2.2_Portable.zip
├─ dist\GOHFrameTune_v2.2.2_Portable.zip.sha256
├─ dist\GOHFrameTune_v2.2.2_Setup.exe
├─ dist\GOHFrameTune_v2.2.2_Setup.exe.sha256
├─ DESIGN.md                   UI 方案 5 设计规范
└─ README.md                   本玩家指南
```

---

## 15. 安全边界

- 原版 `resource\gamelogic.pak` **只读**打开。
- 不修改原版游戏根目录下的任何文件。
- 不修改 `options.set`：体检只使用只读共享打开，零写入、零备份。
- 不修改真实 mods 目录中的外源 Mod。
- 不修改既有备份目录、`GOH_FPS_MAX`。
- 只读取 PAK 生成自己的 Mod 内容，再写入自己的托管目录。
- M7 不写入 `resource/entity/fx/` 下的任何文件。
- 目标被占用的覆盖操作受归属清单保护；外源目录硬拒绝。
- Portable 版不写注册表、不创建快捷方式；Setup 版只写 5 个程序文件、用户选择的快捷方式与 HKCU 卸载信息，绝不触碰游戏目录、`mods`、`options.set`、备份目录或 `config.ini`。
- Setup 卸载只移除上述程序文件、快捷方式与 HKCU 卸载项；安装目录中若有其它文件会原样保留，只有空目录才会被移除。
- **网络边界**：核心生成、审计、发布、冲突扫描、分享码、`options.set` 体检均完全离线，不访问网络、不上传任何内容；唯一的联网入口是用户主动点击「设置 → 关于 → 检测更新」，通过 HTTPS 只读查询 GitHub Releases 公开版本信息，且不在应用内下载或执行任何远端文件。

---

## 16. 常见问题

### Q：顶部一直显示“未找到游戏目录”？

点击「浏览...」，选择包含以下结构的根目录：

```text
Call to Arms - Gates of Hell\
├─ binaries\
│  └─ x64\call_to_arms.exe
└─ resource\
   └─ gamelogic.pak
```

若游戏在非 Steam 目录，仍可使用「浏览」直接指定。

### Q：显示“需要 v1.069.0”怎么办？

先更新游戏到目标版本。工具会读取 `call_to_arms.exe` 的文件版本并规范化显示；旧版本可能仍可被识别，但不保证补丁路径一致。

### Q：点「确认并安装 Mod」后失败？

查看右栏「运行日志」与弹窗中的中文原因。常见原因：

- 游戏目录不可写：把 EXE 放在有权限的位置，或改用自定义导出；
- 目标 `mods\<ModName>` 是外源 Mod：改名或先移走；
- `gamelogic.pak` 被其它程序占用/损坏；
- ModName 非法（空、`CON`、含 `..`/`/`/`\` 等）。

发布采用 staging + 审计 + 回滚，失败不会留下半成品目标目录。

### Q：安装成功但进游戏看不到 Mod？

1. 确认右栏日志中的目标路径；
2. 按你当前版本/启动器的 Mod 管理流程启用本 Mod；
3. 完全退出游戏并重新启动（不要只回主菜单）；
4. 检查是否与其它环境/实体/LOD Mod 冲突，先运行「扫描冲突 / 预检」。

### Q：切换中文 / EN 或双主题会丢参数吗？

不会。切换时会保留：

- 全部模块输入；
- Mod 元信息；
- 安装模式与输出目录；
- 折叠安装条状态；
- 已运行的预检文件数 / 哈希；
- 冲突扫描与 `options.set` 体检结果；
- 最近一次「检测更新」结果与状态；
- 运行日志与状态。

### Q：工具会自动联网吗？

不会自动联网。核心功能完全离线运行，绝不上传任何本机文件或个人隐私；仅在用户主动点击「设置 → 关于 → 检测更新」时，通过 HTTPS 只读查询 GitHub Releases 公开版本信息。启动、切换语言/主题、生成或安装 Mod 都不会触发网络请求。

### Q：检测更新会替我下载新版 EXE 吗？

不会。采用方案 A：应用只读取公开版本信息，并提供「打开发布页 / 下载安装版 / 下载便携版」链接，由系统默认浏览器完成下载。应用内不下载、不写临时安装包、不自动执行远端文件，可降低杀软误报；下载后请用 Release 提供的 `.sha256` 核对完整性。

### Q：M7 体检会不会改我的 `options.set`？

不会。体检使用 `FileMode.Open + FileAccess.Read + FileShare.ReadWrite`，不包含任何写盘 API。自动化测试会在真实文件上严格断言体检前后字节长度、`LastWriteTimeUtc` 与 SHA-256 完全一致。

### Q：赞赏码在哪里？

顶部「设置」→「关于」→「赞赏支持」。赞赏码以 1024×1024 JPEG 资源编入 EXE，不需要联网，也不会释放到磁盘。

### Q：如何确认下载的 EXE 没被改过？

```powershell
$expected = (Get-Content .\dist\GOHFrameTune.exe.sha256).Split(' ')[0]
$actual = (Get-FileHash .\dist\GOHFrameTune.exe -Algorithm SHA256).Hash.ToLower()
$actual -eq $expected
```

---

## 17. 已知限制

- 仅支持 Windows 与 .NET Framework 4.8。
- 工具生成的是 Mod 文件，不替代游戏自身的 Mod 启用/启动流程。
- 游戏大版本更新后，原版文件结构变化可能导致补丁器需要同步升级；版本胶囊会提示不匹配。
- 冲突扫描基于精确 VFS 路径，不分析“逻辑上等价但路径不同”的 Mod 行为。
- M7 只提供风险说明与只读体检，不提供任何“关闭动态光源”的自动写入。
- GUI 不再提供 JSON 导入/导出；需要 JSON 时请使用 CLI。

---

## 18. 致谢

- 产品、核心补丁、审计、UI 与文档：**otto karius**
- 设计语言：UI 方案 5「精密光学深海蓝」+「晨雾光学浅色」
- Logo：方案 B「精密速度表盘盾徽」
- 技术：C# 5 / .NET Framework 4.8 / WinForms
- 特别说明：本工具不附带、不重分发任何《战争号令:地狱之门》/ Call to Arms - Gates of Hell: Ostfront 原始游戏资源。

---

**GOH FrameTune v2.2.2 · by otto karius**  
精确、可预检、可回滚。
