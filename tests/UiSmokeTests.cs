using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GohFrameTune.App;
using GohFrameTune.Core;

namespace GohFrameTune.Tests
{
    /// <summary>
    /// 非阻塞 UI 自动化冒烟测试：只构造并操作窗体，不显示任何模态对话框。
    /// 每个用例使用 %TEMP% 中隔离的 AppConfigStore，避免污染玩家真实配置。
    /// </summary>
    public static class UiSmokeTests
    {
        /// <summary>运行全部界面冒烟用例。</summary>
        /// <param name="ctx">测试上下文。</param>
        public static void RunAll(TestContext ctx)
        {
            string root = Path.Combine(
                Path.GetTempPath(),
                "GOHFT_UiSmoke_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                RunTitleAndLanguage(ctx, root);
                RunDefaultMetaAndPathFallback(ctx, root);
                RunPresetsAndSliders(ctx, root);
                RunInstallMode(ctx, root);
                RunShareCodeImportIsolation(ctx, root);
                RunIllegalStateRecovery(ctx, root);
                RunModuleSevenReadOnly(ctx, root);
                RunScaleAndModuleFiveStructure(ctx, root);
                RunNoJsonButtonsAndNoLegacyHeader(ctx, root);
                RunDualThemePreservation(ctx, root);
                RunCollapsibleInstallAndLogTools(ctx, root);
                RunCustomProfilesAndModuleReset(ctx, root);
                RunPrecisionTrackBarAndM7DiagnosticReadOnly(ctx, root);
                RunSettingsAboutAndSponsorDialog(ctx, root);
                RunSettingsUpdateCheckOfflineStates(ctx, root);
                RunHighDpiControls(ctx);
                RunAdaptiveWindowMetrics(ctx);
            }
            finally
            {
                try
                {
                    if (Directory.Exists(root))
                    {
                        Directory.Delete(root, true);
                    }
                }
                catch (Exception)
                {
                    // 临时目录清理失败不影响 UI 冒烟测试结论。
                }
            }
        }

        /// <summary>验证窗体标题、四种主按钮精确文案与语言/模式切换后的输入保留。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunTitleAndLanguage(TestContext ctx, string root)
        {
            ctx.Run("Ui.TitleAndLanguagePreservation", delegate
            {
                using (MainForm form = NewForm(root, "language"))
                {
                    ctx.AreEqual(
                        "GOH FrameTune — 地狱之门性能优化", form.Text,
                        "中文窗体标题必须与产品顶栏标题一致");
                    ctx.AreEqual(
                        "确认并安装 Mod", form.MainActionText,
                        "默认游戏 mods 模式必须显示中文安装文案");
                    form.ModNameInput = "Preserved_Mod";
                    form.DisplayNameInput = "保留输入的显示名";
                    form.OutputDirectoryInput = Path.Combine(root, "output");
                    form.HazePushRatioInput = 0.73;

                    form.InstallToGameModsInput = false;
                    ctx.AreEqual(
                        "确认并导出 Mod", form.MainActionText,
                        "自定义目录模式必须精确切换为中文导出文案");

                    form.SwitchLanguage("en-US");

                    ctx.AreEqual("en-US", form.UiLanguage, "应切换到英文界面");
                    ctx.AreEqual(
                        "GOH FrameTune — Call to Arms - Gates of Hell: Ostfront Performance Tuner",
                        form.Text, "英文窗体标题必须与产品顶栏标题一致");
                    ctx.AreEqual(
                        "Confirm & Export Mod", form.MainActionText,
                        "英文自定义目录模式必须精确显示导出文案");
                    ctx.AreEqual(
                        "Preserved_Mod", form.ModNameInput, "语言切换必须保留 Mod 名");
                    ctx.AreEqual(
                        "保留输入的显示名", form.DisplayNameInput,
                        "语言切换必须保留显示名");
                    ctx.AreEqual(
                        false, form.InstallToGameModsInput,
                        "语言切换必须保留自定义导出模式");
                    ctx.AreEqual(
                        0.73, form.HazePushRatioInput,
                        "语言切换必须保留滑块真实值");
                    ctx.AreEqual(
                        "Export to a custom directory", form.InstallModeText,
                        "安装模式分段必须即时切换英文");

                    form.InstallToGameModsInput = true;
                    ctx.AreEqual(
                        "Confirm & Install Mod", form.MainActionText,
                        "英文游戏 mods 模式必须精确显示安装文案");

                    form.SwitchLanguage("zh-CN");
                    ctx.AreEqual(
                        "GOH FrameTune — 地狱之门性能优化", form.Text,
                        "切回中文后窗体标题必须恢复中文顶栏标题");
                    ctx.AreEqual(
                        "确认并安装 Mod", form.MainActionText,
                        "切回中文后主按钮必须恢复精确安装文案");
                    ctx.AreEqual(
                        "Preserved_Mod", form.ModNameInput,
                        "切回中文后仍必须保留输入");
                    form.InstallToGameModsInput = false;
                    ctx.AreEqual(
                        "确认并导出 Mod", form.MainActionText,
                        "切回中文自定义模式必须恢复精确导出文案");
                    ctx.AreEqual(
                        0.73, form.HazePushRatioInput,
                        "模式往返后仍必须保留滑块真实值");
                }
            });
        }

        /// <summary>验证新建窗体的 GOH FPS MAX 默认元信息与空 Mod 名路径兜底。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunDefaultMetaAndPathFallback(TestContext ctx, string root)
        {
            ctx.Run("Ui.DefaultMetaAndPathFallback", delegate
            {
                using (MainForm form = NewForm(root, "defaultmeta"))
                {
                    ctx.AreEqual("GOH_FPS_MAX", form.ModNameInput,
                        "新建窗体默认 Mod 目录名必须为 GOH_FPS_MAX");
                    ctx.AreEqual("GOH FPS MAX", form.DisplayNameInput,
                        "新建窗体默认显示名必须为 GOH FPS MAX");
                    ctx.AreEqual(
                        "Custom FPS and performance optimization mod.",
                        form.ConfigSnapshot().Meta.Description,
                        "新建窗体默认描述必须为纯功能描述");

                    form.ModNameInput = string.Empty;
                    ctx.Check(form.OutputPathText.EndsWith(
                        "\\mods\\GOH_FPS_MAX", StringComparison.Ordinal),
                        "清空 Mod 名后目标路径预览必须回退到 GOH_FPS_MAX");

                    string output = Path.Combine(root, "fallback_out");
                    form.InstallToGameModsInput = false;
                    form.OutputDirectoryInput = output;
                    ctx.AreEqual(Path.Combine(output, "GOH_FPS_MAX"),
                        form.OutputPathText,
                        "自定义导出模式下空 Mod 名也必须回退到 GOH_FPS_MAX");
                }
            });
        }

        /// <summary>验证三档预设、精确比例与滑块无 ×100 失真。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunPresetsAndSliders(TestContext ctx, string root)
        {
            ctx.Run("Ui.PresetRoundTripAndExactSliders", delegate
            {
                using (MainForm form = NewForm(root, "presets"))
                {
                    string error;
                    ctx.Check(form.ApplyPresetForTest("light", out error),
                        "light 预设应成功：" + error);
                    FrameTuneConfig light = form.ConfigSnapshot();
                    ctx.AreEqual(0.60, light.Env.HazePushRatio, "light Haze 比例");
                    ctx.AreEqual(0.60, light.Grass.DensityScale, "light 草地密度");
                    ctx.AreEqual(0.80, light.Lod.DecorDistanceScale, "light LOD 比例");
                    form.SelectModule("M1");
                    ctx.AreEqual("60%", form.HazeRatioDisplayText(),
                        "light 滑块应显示 60%，不能是 6000%");

                    ctx.Check(form.ApplyPresetForTest("extreme", out error),
                        "extreme 预设应成功：" + error);
                    FrameTuneConfig extreme = form.ConfigSnapshot();
                    ctx.AreEqual(0.95, extreme.Env.HazePushRatio, "extreme Haze 比例");
                    ctx.AreEqual(0.01, extreme.Grass.DensityScale, "extreme 草地密度");
                    ctx.AreEqual(0.40, extreme.Lod.DecorDistanceScale, "extreme LOD 比例");
                    ctx.AreEqual(0.99, extreme.Vegetation.TreeDeleteProb,
                        "extreme 树木删除概率");
                    ctx.AreEqual("95%", form.HazeRatioDisplayText(),
                        "extreme 滑块应显示 95%，不能是 9500%");

                    form.HazePushRatioInput = 0.60;
                    ctx.AreEqual(0.60, form.ConfigSnapshot().Env.HazePushRatio,
                        "手动写入滑块必须保存 0.60 而非 60");
                    ctx.AreEqual("60%", form.HazeRatioDisplayText(),
                        "手动写入后显示仍必须是 60%");

                    ctx.Check(form.ApplyPresetForTest("medium", out error),
                        "medium 预设应成功：" + error);
                    ctx.AreEqual(0.85, form.ConfigSnapshot().Env.HazePushRatio,
                        "medium Haze 比例");
                    ctx.Check(form.ApplyPresetForTest("light", out error),
                        "light 第二次应用应成功：" + error);
                    ctx.AreEqual(0.60, form.ConfigSnapshot().Env.HazePushRatio,
                        "预设往返后 light Haze 比例仍为 0.60");
                    ctx.AreEqual(0.60, form.ConfigSnapshot().Grass.DensityScale,
                        "预设往返后 light 草地密度仍为 0.60");
                }
            });
        }

        /// <summary>验证安装模式切换、主按钮文案与最终路径预览。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunInstallMode(TestContext ctx, string root)
        {
            ctx.Run("Ui.InstallModeAndPathPreview", delegate
            {
                using (MainForm form = NewForm(root, "install"))
                {
                    string output = Path.Combine(root, "custom_out");
                    form.ModNameInput = "Smoke_Mod";
                    form.OutputDirectoryInput = output;
                    ctx.AreEqual("确认并安装 Mod", form.MainActionText,
                        "初始游戏 mods 模式文案必须精确");
                    form.InstallToGameModsInput = false;
                    ctx.AreEqual(false, form.ConfigSnapshot().Meta.InstallToGameMods,
                        "安装模式应切换为自定义导出");
                    ctx.AreEqual(
                        "确认并导出 Mod", form.MainActionText,
                        "自定义导出模式主按钮必须精确切换");
                    ctx.AreEqual(
                        Path.Combine(output, "Smoke_Mod"), form.OutputPathText,
                        "自定义导出预览必须包含输出目录与 Mod 名");
                    ctx.Check(
                        form.InstallModeText.IndexOf(
                            "导出到自定义目录", StringComparison.Ordinal) >= 0,
                        "安装模式分段必须显示自定义导出");

                    form.InstallToGameModsInput = true;
                    ctx.AreEqual(true, form.ConfigSnapshot().Meta.InstallToGameMods,
                        "安装模式应切回游戏 mods");
                    ctx.AreEqual(
                        "确认并安装 Mod", form.MainActionText,
                        "切回游戏 mods 后主按钮必须精确恢复安装文案");
                    ctx.Check(
                        form.InstallModeText.IndexOf(
                            "安装到游戏 mods", StringComparison.Ordinal) >= 0,
                        "安装模式分段必须显示游戏 mods");
                }
            });
        }

        /// <summary>验证 GOHFT2/GOHFT1 严格校验与损坏分享码零污染。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunShareCodeImportIsolation(TestContext ctx, string root)
        {
            ctx.Run("Ui.ShareCodeGohft2AndGohft1StrictIsolation", delegate
            {
                using (MainForm form = NewForm(root, "sharecode"))
                {
                    string error;
                    FrameTuneConfig v2 = Presets.GetPreset("light");
                    v2.Meta.ModName = "Imported_Gohft2";
                    v2.Meta.DisplayName = "GOHFT2 导入";
                    string code2 = Presets.EncodeShareCode(v2);
                    ctx.Check(code2.StartsWith("GOHFT2:", StringComparison.Ordinal),
                        "编码器必须输出 GOHFT2 前缀");
                    ctx.Check(form.ImportShareCodeText(code2, out error),
                        "合法 GOHFT2 分享码必须导入成功：" + error);
                    ctx.AreEqual("Imported_Gohft2", form.ModNameInput,
                        "GOHFT2 必须恢复 Mod 名");

                    FrameTuneConfig v1 = Presets.GetPreset("medium");
                    v1.Meta.ModName = "Imported_Gohft1";
                    v1.Meta.DisplayName = "GOHFT1 导入";
                    string code1 = Presets.EncodeShareCodeV1(v1);
                    ctx.Check(code1.StartsWith("GOHFT1:", StringComparison.Ordinal),
                        "兼容编码器必须输出 GOHFT1 前缀");
                    ctx.Check(form.ImportShareCodeText(code1, out error),
                        "合法 GOHFT1 分享码必须导入成功：" + error);
                    ctx.AreEqual("Imported_Gohft1", form.ModNameInput,
                        "GOHFT1 必须恢复 Mod 名");

                    FrameTuneConfig stable = form.ConfigSnapshot();
                    string modName = form.ModNameInput;
                    string tamperedTail = code2.Substring(0, code2.Length - 1)
                        + (code2[code2.Length - 1] == '0' ? "1" : "0");
                    string[] invalid = new string[]
                    {
                        "GOHFT2:broken.bad",
                        "GOHFT1:broken.bad",
                        "GOHFT2:",
                        "GOHFT1:",
                        "GOHFT3:AAAA.deadbeef",
                        tamperedTail
                    };
                    for (int index = 0; index < invalid.Length; index++)
                    {
                        ctx.AreEqual(false,
                            form.ImportShareCodeText(invalid[index], out error),
                            "损坏分享码必须被拒绝：" + invalid[index]);
                        ctx.Check(!string.IsNullOrEmpty(error),
                            "损坏分享码必须返回中文错误：" + invalid[index]);
                        ctx.Check(stable.Equals(form.ConfigSnapshot()),
                            "损坏分享码绝不能修改当前配置：" + invalid[index]);
                        ctx.AreEqual(modName, form.ModNameInput,
                            "损坏分享码绝不能修改界面输入：" + invalid[index]);
                    }
                }
            });
        }

        /// <summary>验证临时非法 ModName 下仍可用合法分享码恢复。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunIllegalStateRecovery(TestContext ctx, string root)
        {
            ctx.Run("Ui.IllegalStateRecoveredByStrictImport", delegate
            {
                using (MainForm form = NewForm(root, "recover"))
                {
                    FrameTuneConfig codeConfig = Presets.GetPreset("medium");
                    codeConfig.Meta.ModName = "Recovered_By_Gohft2";
                    string code = Presets.EncodeShareCode(codeConfig);

                    form.ModNameInput = "CON";
                    string error;
                    ctx.Check(form.ImportShareCodeText(code, out error),
                        "非法界面状态下合法 GOHFT2 应可恢复：" + error);
                    ctx.AreEqual("Recovered_By_Gohft2", form.ModNameInput,
                        "合法 GOHFT2 必须恢复 Mod 名");

                    FrameTuneConfig legacy = Presets.GetPreset("light");
                    legacy.Meta.ModName = "Recovered_By_Gohft1";
                    string codeV1 = Presets.EncodeShareCodeV1(legacy);
                    form.ModNameInput = "CON";
                    ctx.Check(form.ImportShareCodeText(codeV1, out error),
                        "非法界面状态下合法 GOHFT1 应可恢复：" + error);
                    ctx.AreEqual("Recovered_By_Gohft1", form.ModNameInput,
                        "合法 GOHFT1 必须恢复 Mod 名");
                }
            });
        }

        /// <summary>验证 M7 为纯只读红线页，内容区没有任何可写控件。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunModuleSevenReadOnly(TestContext ctx, string root)
        {
            ctx.Run("Ui.ModuleSevenIsReadOnly", delegate
            {
                using (MainForm form = NewForm(root, "m7"))
                {
                    form.SelectModule("M7");
                    ctx.AreEqual("M7", form.ActiveModuleCode, "当前模块应为 M7");
                    ctx.AreEqual(true, form.IsModule7ReadOnly, "M7 必须标记为只读");
                    ctx.AreEqual(0, form.ActiveModuleWriterCount,
                        "M7 内容区不得包含开关、滑块、输入框或写入按钮");
                }
            });
        }

        /// <summary>验证 DPI 缩放精确换算与 M5 卡片无冗余空行的结构。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunScaleAndModuleFiveStructure(
            TestContext ctx, string root)
        {
            ctx.Run("Ui.ScaleAndModuleFiveStructure", delegate
            {
                ctx.AreEqual(96, UiTheme.Scale(96, 1.0f),
                    "100% 必须保持 96px 原值");
                ctx.AreEqual(120, UiTheme.Scale(96, 1.25f),
                    "125% 必须把 96px 换算为 120px");
                ctx.AreEqual(144, UiTheme.Scale(96, 1.5f),
                    "150% 必须把 96px 换算为 144px");
                ctx.AreEqual(192, UiTheme.Scale(96, 2.0f),
                    "200% 必须把 96px 换算为 192px");
                ctx.AreEqual(46, UiTheme.Scale(37, 1.25f),
                    "非整数结果必须四舍五入为 46px");
                ctx.AreEqual(56, UiTheme.Scale(37, 1.5f),
                    "55.5px 必须按 AwayFromZero 进位为 56px");
                ctx.AreEqual(4, UiTheme.Scale(3, 1.25f),
                    "3.75px 必须按 AwayFromZero 进位为 4px");
                ctx.AreEqual(96, UiTheme.Scale(96, float.NaN),
                    "NaN 缩放必须安全回退 100%");
                ctx.AreEqual(96, UiTheme.Scale(96, 0.0f),
                    "非正缩放必须安全回退 100%");

                using (MainForm form = NewForm(root, "m5_structure"))
                {
                    form.SelectModule("M5");
                    ctx.AreEqual("M5", form.ActiveModuleCode,
                        "当前模块应为 M5");
                    ctx.AreEqual(0, form.ModuleFiveEmptyRowCount,
                        "M5 外层网格不得保留冗余空行");
                    ctx.AreEqual(1, form.ModuleFiveToggleRowCount,
                        "M5 两个开关必须合并为单行");
                    ctx.AreEqual(2, form.ModuleFiveToggleColumnCount,
                        "M5 开关必须保持两列");
                }
            });
        }

        /// <summary>验证 GUI JSON 入口、旧工作台标题与原生 TrackBar 全部移除。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunNoJsonButtonsAndNoLegacyHeader(
            TestContext ctx, string root)
        {
            ctx.Run("Ui.NoJsonButtonsAndNoLegacyHeader", delegate
            {
                using (MainForm form = NewForm(root, "no_legacy"))
                {
                    ctx.AreEqual(false, form.HasJsonGuiButtons,
                        "GUI 不得保留导入/导出 JSON 按钮");
                    ctx.AreEqual(false, form.HasLegacyWorkbenchHeader,
                        "界面不得保留旧工作台标题");
                    ctx.AreEqual(false, form.HasNativeTrackBar,
                        "界面不得使用原生 TrackBar");
                    form.SwitchLanguage("en-US");
                    ctx.AreEqual(false, form.HasJsonGuiButtons,
                        "英文界面同样不得保留 JSON 入口");
                    ctx.AreEqual(false, form.HasLegacyWorkbenchHeader,
                        "英文界面同样不得保留旧抬头");
                    ctx.AreEqual(false, form.HasNativeTrackBar,
                        "英文界面同样不得使用原生 TrackBar");
                    form.SwitchLanguage("zh-CN");
                }
            });
        }

        /// <summary>验证深海蓝/晨雾浅双主题切换完整保留输入与日志。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunDualThemePreservation(TestContext ctx, string root)
        {
            ctx.Run("Ui.DualThemePreservation", delegate
            {
                using (MainForm form = NewForm(root, "theme"))
                {
                    ctx.Check(form.UiThemeMode == UiThemeMode.Dark,
                        "默认主题必须是 UiThemeMode.Dark");
                    form.ModNameInput = "Theme_Mod";
                    form.DisplayNameInput = "双主题保留";
                    form.OutputDirectoryInput = Path.Combine(root, "theme_out");
                    form.HazePushRatioInput = 0.71;
                    form.GrassDensityInput = 0.63;
                    string logBefore = form.CopyLogText();
                    ctx.Check(logBefore.Length > 0,
                        "主题切换前必须已有运行日志");

                    form.SwitchTheme(UiThemeMode.Light);
                    ctx.Check(form.UiThemeMode == UiThemeMode.Light,
                        "必须切换到晨雾光学浅色主题");
                    ctx.AreEqual("Theme_Mod", form.ModNameInput,
                        "浅色主题必须保留 Mod 名");
                    ctx.AreEqual("双主题保留", form.DisplayNameInput,
                        "浅色主题必须保留显示名");
                    ctx.AreEqual(0.71, form.HazePushRatioInput,
                        "浅色主题必须保留滑块值");
                    ctx.AreEqual(0.63, form.GrassDensityInput,
                        "浅色主题必须保留草地密度");
                    ctx.AreEqual(logBefore, form.CopyLogText(),
                        "浅色主题必须完整保留日志");

                    form.SwitchTheme(UiThemeMode.Dark);
                    ctx.Check(form.UiThemeMode == UiThemeMode.Dark,
                        "必须切回深海光学暗色主题");
                    ctx.AreEqual("Theme_Mod", form.ModNameInput,
                        "切回暗色后必须保留 Mod 名");
                    ctx.AreEqual("双主题保留", form.DisplayNameInput,
                        "切回暗色后必须保留显示名");
                    ctx.AreEqual(0.71, form.HazePushRatioInput,
                        "切回暗色后必须保留滑块值");
                    ctx.AreEqual(0.63, form.GrassDensityInput,
                        "切回暗色后必须保留草地密度");
                    ctx.AreEqual(logBefore, form.CopyLogText(),
                        "切回暗色后必须完整保留日志");
                }
            });
        }

        /// <summary>验证安装条默认折叠、可展开收起与日志复制/清空。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunCollapsibleInstallAndLogTools(
            TestContext ctx, string root)
        {
            ctx.Run("Ui.CollapsibleInstallAndLogTools", delegate
            {
                using (MainForm form = NewForm(root, "collapse_log"))
                {
                    ctx.AreEqual(false, form.IsInstallCardExpanded,
                        "安装卡片必须默认折叠");
                    form.SetInstallCardExpandedForTest(true);
                    ctx.AreEqual(true, form.IsInstallCardExpanded,
                        "安装卡片必须可以展开");
                    form.SetInstallCardExpandedForTest(false);
                    ctx.AreEqual(false, form.IsInstallCardExpanded,
                        "安装卡片必须可以再次收起");
                    form.SetInstallCardExpandedForTest(true);
                    ctx.AreEqual(true, form.IsInstallCardExpanded,
                        "安装卡片必须可以反复展开");

                    string log = form.CopyLogText();
                    ctx.Check(log.Length > 0, "复制日志必须返回非空全文");
                    ctx.AreEqual(log, form.CopyLogText(),
                        "重复复制日志必须返回稳定全文");
                    form.ClearLogForTest();
                    ctx.AreEqual(string.Empty, form.CopyLogText(),
                        "清空日志后复制必须返回空文本");
                }
            });
        }

        /// <summary>验证自定义方案槽位与单模块重置的完整交互。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunCustomProfilesAndModuleReset(
            TestContext ctx, string root)
        {
            ctx.Run("Ui.CustomProfilesAndModuleReset", delegate
            {
                using (MainForm form = NewForm(root, "profiles_reset"))
                {
                    string error;
                    form.ModNameInput = "Profile_Mod";
                    form.DisplayNameInput = "方案测试";
                    form.HazePushRatioInput = 0.60;
                    ctx.Check(form.SaveCustomProfileForTest("方案A", out error),
                        "保存自定义方案应成功：" + error);
                    ctx.AreEqual(1, form.CustomProfileCount,
                        "保存后槽位数量必须为 1");

                    ctx.AreEqual(false,
                        form.SaveCustomProfileForTest("方案a", out error),
                        "大小写不同的重名方案必须被拦截");
                    ctx.Check(!string.IsNullOrEmpty(error),
                        "重名必须返回明确错误");
                    ctx.AreEqual(false,
                        form.SaveCustomProfileForTest("   ", out error),
                        "全空白方案名必须被拦截");
                    ctx.Check(!string.IsNullOrEmpty(error),
                        "空名必须返回明确错误");
                    ctx.AreEqual(1, form.CustomProfileCount,
                        "被拦截的方案不得增加槽位");

                    string forty = new string('N', 40);
                    ctx.Check(form.SaveCustomProfileForTest(forty, out error),
                        "40 字方案名必须允许保存：" + error);
                    ctx.AreEqual(2, form.CustomProfileCount,
                        "第二个方案必须保存");
                    ctx.AreEqual(false,
                        form.SaveCustomProfileForTest(new string('X', 41), out error),
                        "超过 40 字的方案名必须被拦截");
                    ctx.Check(!string.IsNullOrEmpty(error),
                        "超长名称必须返回明确错误");

                    form.HazePushRatioInput = 0.33;
                    ctx.Check(form.ApplyCustomProfileForTest("方案A", out error),
                        "应用自定义方案应成功：" + error);
                    ctx.AreEqual(0.60, form.HazePushRatioInput,
                        "应用方案必须恢复保存时的 Haze 比例");

                    form.SelectModule("M1");
                    form.HazePushRatioInput = 0.50;
                    ctx.Check(form.GetModuleModifiedCount("M1") > 0,
                        "修改 M1 参数后改动项数必须大于 0");
                    form.ResetActiveModuleForTest();
                    ctx.AreEqual(0, form.GetModuleModifiedCount("M1"),
                        "重置 M1 后改动项数必须归零");
                    ctx.AreEqual(0.85, form.HazePushRatioInput,
                        "重置 M1 必须恢复 medium 基准 Haze 比例");

                    ctx.Check(form.DeleteCustomProfileForTest("方案A"),
                        "删除已有方案必须成功");
                    ctx.AreEqual(1, form.CustomProfileCount,
                        "删除后槽位数量必须减少");
                    ctx.AreEqual(false,
                        form.DeleteCustomProfileForTest("方案A"),
                        "重复删除同一方案必须返回 false");

                    int guard = 0;
                    while (form.CustomProfileCount < SavedProfileSlot.MaxProfiles
                        && guard < SavedProfileSlot.MaxProfiles + 2)
                    {
                        string name = "批量" + guard.ToString(
                            System.Globalization.CultureInfo.InvariantCulture);
                        ctx.Check(form.SaveCustomProfileForTest(name, out error),
                            "批量保存方案应成功：" + name + " / " + error);
                        guard++;
                    }
                    ctx.AreEqual(SavedProfileSlot.MaxProfiles,
                        form.CustomProfileCount, "方案槽位必须达到 12 条上限");
                    ctx.AreEqual(false,
                        form.SaveCustomProfileForTest("超出上限", out error),
                        "超过 12 条上限必须被拦截");
                    ctx.Check(!string.IsNullOrEmpty(error),
                        "超上限必须返回明确错误");
                }
            });
        }

        /// <summary>
        /// 验证自绘滑块精确步长无 ×100 失真，且 M7 载入体检结果后仍严格只读。
        /// </summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunPrecisionTrackBarAndM7DiagnosticReadOnly(
            TestContext ctx, string root)
        {
            ctx.Run("Ui.PrecisionTrackBarAndM7DiagnosticReadOnly", delegate
            {
                using (MainForm form = NewForm(root, "precision_diag"))
                {
                    form.SelectModule("M1");
                    form.HazePushRatioInput = 0.37;
                    ctx.AreEqual(0.37, form.HazePushRatioInput,
                        "滑块必须保存真实值 0.37");
                    ctx.AreEqual("37%", form.HazeRatioDisplayText(),
                        "滑块必须显示 37% 而非 3700%");
                    form.HazePushRatioInput = 0.635;
                    ctx.AreEqual(0.64, form.HazePushRatioInput,
                        "滑块必须按 1% 步长精确吸附到 0.64");
                    ctx.AreEqual("64%", form.HazeRatioDisplayText(),
                        "吸附后必须显示 64%");
                    form.HazePushRatioInput = 0.98;
                    ctx.AreEqual("98%", form.HazeRatioDisplayText(),
                        "上限值必须显示 98%");
                    ctx.AreEqual(false, form.HasNativeTrackBar,
                        "精密滑块必须是自绘控件而非原生 TrackBar");

                    string optionsPath = Path.Combine(root, "m7_options.set");
                    File.WriteAllText(optionsPath,
                        "{options\n    {video\n"
                        + "        {adapter \"M7 Test GPU\"}\n"
                        + "        {antialiasing 8x}\n"
                        + "        {_ssao high}\n"
                        + "        {grass 1}\n"
                        + "        {rim_light}\n"
                        + "    }\n}\n",
                        new System.Text.UTF8Encoding(false));

                    form.SelectModule("M7");
                    ctx.Check(form.RunOptionsDiagnosticForTest(optionsPath),
                        "M7 必须能载入临时 options.set 体检结果");
                    ctx.Check(form.LastDiagnosticReport != null
                        && form.LastDiagnosticReport.Found,
                        "体检报告必须标记 Found=true");
                    ctx.Check(form.LastDiagnosticReport.Items.Count > 0,
                        "体检报告必须包含至少一条诊断项");
                    ctx.AreEqual(true, form.IsModule7ReadOnly,
                        "载入体检结果后 M7 仍必须严格只读");
                    ctx.AreEqual(0, form.ActiveModuleWriterCount,
                        "载入体检结果后 M7 内容区可写控件数必须为 0");
                }
            });
        }

        /// <summary>验证设置/关于三页签、双主题双语、赞赏码与 ICO 四帧。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunSettingsAboutAndSponsorDialog(
            TestContext ctx, string root)
        {
            ctx.Run("Ui.SettingsAboutAndSponsorDialog", delegate
            {
                using (MainForm form = NewForm(root, "settings_sponsor"))
                {
                    ctx.Check(form.Icon != null,
                        "主窗体必须加载非空品牌图标");
                    ctx.AreEqual(true, form.ShowIcon,
                        "主窗体必须显示品牌图标");
                    ctx.AreEqual(true, form.IsCleanupButtonInRightPanel,
                        "安全清理按钮必须位于右侧主操作区");
                    ctx.AreEqual(false, form.IsCleanupButtonInLeftTools,
                        "左侧底部工具区不得再包含安全清理按钮");
                    using (SettingsDialog settings =
                        form.CreateSettingsDialogForTest())
                    {
                        ctx.Check(settings.Icon != null,
                            "设置对话框必须加载非空品牌图标");
                        ctx.AreEqual(true, settings.ShowIcon,
                            "设置对话框必须显示品牌图标");
                        ctx.Check(ReferenceEquals(form.Icon, settings.Icon),
                            "设置对话框必须复用主窗体同一品牌图标");
                        ctx.AreEqual(form.CurrentGameVersionSummaryText,
                            settings.AboutGameVersionText,
                            "关于页版本必须与主窗体顶栏版本胶囊实时一致");
                        ctx.AreEqual(3, settings.TabCount,
                            "设置与关于必须固定为三个页签");
                        ctx.Check(settings.ThemeMode == UiThemeMode.Dark,
                            "设置对话框必须跟随深海光学暗色主题");
                        ctx.AreEqual("zh-CN", settings.Language,
                            "中文主窗体必须构造中文设置对话框");
                        settings.SwitchTabForTest(0);
                        ctx.AreEqual(0, settings.ActiveTabIndex,
                            "必须能切换到常规设置页签");
                        settings.SwitchTabForTest(1);
                        ctx.AreEqual(1, settings.ActiveTabIndex,
                            "必须能切换到路径与安全页签");
                        settings.SwitchTabForTest(2);
                        ctx.AreEqual(2, settings.ActiveTabIndex,
                            "必须能切换到关于页签");
                        settings.SwitchTabForTest(3);
                        ctx.AreEqual(2, settings.ActiveTabIndex,
                            "越界页签必须被安全忽略");
                    }

                    form.SwitchTheme(UiThemeMode.Light);
                    using (SettingsDialog lightSettings =
                        form.CreateSettingsDialogForTest())
                    {
                        ctx.Check(lightSettings.ThemeMode == UiThemeMode.Light,
                            "设置对话框必须跟随晨雾光学浅色主题");
                    }

                    form.SwitchLanguage("en-US");
                    using (SettingsDialog englishSettings =
                        form.CreateSettingsDialogForTest())
                    {
                        ctx.AreEqual("en-US", englishSettings.Language,
                            "英文主窗体必须构造英文设置对话框");
                        ctx.AreEqual(
                            Localization.Get("en-US", "settings.title"),
                            englishSettings.Text,
                            "英文设置标题必须精确");
                        ctx.Check(englishSettings.Icon != null,
                            "英文设置对话框必须加载非空品牌图标");
                        ctx.AreEqual(true, englishSettings.ShowIcon,
                            "英文设置对话框必须显示品牌图标");
                        ctx.AreEqual(form.CurrentGameVersionSummaryText,
                            englishSettings.AboutGameVersionText,
                            "英文关于页版本必须与主窗体顶栏版本胶囊实时一致");
                    }

                    using (SponsorDialog sponsor =
                        form.CreateSponsorDialogForTest())
                    {
                        ctx.Check(sponsor != null,
                            "赞赏对话框必须可非阻塞构造");
                        ctx.Check(sponsor.Icon != null,
                            "赞赏对话框必须加载非空品牌图标");
                        ctx.AreEqual(true, sponsor.ShowIcon,
                            "赞赏对话框必须显示品牌图标");
                        ctx.Check(ReferenceEquals(form.Icon, sponsor.Icon),
                            "赞赏对话框必须复用主窗体同一品牌图标");
                    }
                    using (Image qr = SponsorDialog.LoadSponsorQrImage())
                    {
                        ctx.Check(qr != null,
                            "必须能从嵌入资源读出赞赏码");
                        ctx.AreEqual(1024, qr.Width,
                            "赞赏码宽度必须精确为 1024");
                        ctx.AreEqual(1024, qr.Height,
                            "赞赏码高度必须精确为 1024");
                    }

                    string iconPath = Path.Combine(
                        Environment.CurrentDirectory, "assets", "app.ico");
                    ctx.Check(File.Exists(iconPath),
                        "多尺寸图标必须存在：" + iconPath);
                    byte[] icon = File.ReadAllBytes(iconPath);
                    ctx.Check(icon.Length > 6,
                        "ICO 文件头必须完整");
                    ctx.AreEqual(1, (int)BitConverter.ToUInt16(icon, 2),
                        "ICO 类型必须为 1");
                    int frameCount = (int)BitConverter.ToUInt16(icon, 4);
                    ctx.AreEqual(7, frameCount,
                        "ICO 必须精确包含 7 帧，实际 " + frameCount);
                    ctx.Check(icon.Length >= 6 + frameCount * 16,
                        "ICO 目录项必须完整");
                    int[] expectedSizeValues = new int[]
                    {
                        16, 24, 32, 48, 64, 128, 256
                    };
                    bool[] expectedSizes = new bool[expectedSizeValues.Length];
                    for (int index = 0; index < frameCount; index++)
                    {
                        int offset = 6 + index * 16;
                        int width = icon[offset];
                        int height = icon[offset + 1];
                        if (width == 0)
                        {
                            width = 256;
                        }
                        if (height == 0)
                        {
                            height = 256;
                        }
                        ctx.AreEqual(width, height,
                            "ICO 第 " + index + " 帧必须是正方形");
                        uint byteCount = BitConverter.ToUInt32(icon, offset + 8);
                        uint dataOffset = BitConverter.ToUInt32(icon, offset + 12);
                        ctx.Check((long)dataOffset + byteCount <= icon.Length,
                            "ICO 第 " + index + " 帧数据必须完整");
                        for (int sizeIndex = 0;
                            sizeIndex < expectedSizeValues.Length; sizeIndex++)
                        {
                            if (width == expectedSizeValues[sizeIndex])
                            {
                                expectedSizes[sizeIndex] = true;
                            }
                        }
                    }
                    for (int index = 0; index < expectedSizeValues.Length; index++)
                    {
                        ctx.AreEqual(true, expectedSizes[index],
                            "ICO 必须包含 " + expectedSizeValues[index] + "×"
                            + expectedSizeValues[index] + " 帧");
                    }

                    form.SwitchLanguage("zh-CN");
                    form.SwitchTheme(UiThemeMode.Dark);
                }
            });
        }

        /// <summary>
        /// 验证关于页更新入口、空闲态与全离线检测，以及语言/主题重建后状态保留。
        /// 所有抓取都通过 TriggerUpdateCheckForTest 注入，绝不发起真实网络请求。
        /// </summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="root">隔离临时目录。</param>
        private static void RunSettingsUpdateCheckOfflineStates(
            TestContext ctx, string root)
        {
            ctx.Run("Ui.SettingsUpdateCheckOfflineStates", delegate
            {
                using (MainForm form = NewForm(root, "settings_update_offline"))
                {
                    using (SettingsDialog settings =
                        form.CreateSettingsDialogForTest())
                    {
                        ctx.AreEqual(true, settings.HasUpdateCheckButton,
                            "关于页必须提供「检测更新」按钮");
                        ctx.AreEqual(true, settings.HasGitHubRepoButton,
                            "关于页必须提供「GitHub 仓库」按钮");
                        ctx.Check(!string.IsNullOrEmpty(settings.UpdateStatusText),
                            "关于页初始状态文本必须非空");
                        ctx.AreEqual(
                            Localization.Get("zh-CN", "update.status.idle"),
                            settings.UpdateStatusText,
                            "初始状态必须是纯本地空闲态，绝不自动联网");

                        int calls = 0;
                        UpdateFetchBytes fetch = delegate(
                            string url, IDictionary<string, string> headers,
                            int timeoutMs, int maxBytes)
                        {
                            calls++;
                            if (calls == 1)
                            {
                                return Encoding.UTF8.GetBytes(
                                    BuildUiReleaseJson("v2.3.0"));
                            }
                            return Encoding.UTF8.GetBytes(
                                new string('a', 64)
                                + "  GOHFrameTune_v2.3.0_Setup.exe\r\n");
                        };
                        UpdateCheckResult available =
                            settings.TriggerUpdateCheckForTest(fetch);
                        ctx.Check(available != null,
                            "离线检测必须返回完整结果");
                        ctx.Check(
                            available.Status == UpdateCheckStatus.UpdateAvailable,
                            "模拟 v2.3.0 必须判定为发现新版本");
                        ctx.AreEqual("2.3.0", available.LatestVersion,
                            "离线检测必须规范化远端版本");
                        ctx.Check(available.SetupAsset != null
                            && available.PortableAsset != null,
                            "离线检测结果必须同时包含 Setup 与 Portable");
                        ctx.Check(!string.IsNullOrEmpty(available.Sha256Text),
                            "第二跳 SHA-256 必须通过注入抓取成功");
                        ctx.AreEqual(2, calls,
                            "必须只发起 API 与 SHA-256 两次注入抓取");
                        ctx.AreEqual(true, settings.HasUpdateDownloadButtons,
                            "发现新版本后必须显示下载按钮");
                        ctx.Check(settings.UpdateStatusText.IndexOf(
                            "2.3.0", StringComparison.Ordinal) >= 0,
                            "发现新版本状态文本必须包含 2.3.0");

                        UpdateCheckResult upToDate = new UpdateCheckResult();
                        upToDate.Status = UpdateCheckStatus.UpToDate;
                        upToDate.CurrentVersion = Product.AppVersion;
                        upToDate.LatestVersion = Product.AppVersion;
                        settings.ApplyUpdateResultForTest(upToDate);
                        ctx.AreEqual(
                            string.Format(
                                CultureInfo.InvariantCulture,
                                Localization.Get("zh-CN", "update.status.up_to_date"),
                                Product.AppVersion),
                            settings.UpdateStatusText,
                            "UpToDate 状态文本必须精确切换");
                        ctx.AreEqual(false, settings.HasUpdateDownloadButtons,
                            "UpToDate 状态不得显示下载按钮");

                        UpdateCheckResult error = new UpdateCheckResult();
                        error.Status = UpdateCheckStatus.Error;
                        error.CurrentVersion = Product.AppVersion;
                        error.LatestVersion = string.Empty;
                        error.ErrorMessage = Localization.Get(
                            "zh-CN", "update.err.timeout");
                        error.ReleaseUrl = Product.GitHubReleasesPageUrl;
                        settings.ApplyUpdateResultForTest(error);
                        ctx.AreEqual(
                            Localization.Get("zh-CN", "update.status.error"),
                            settings.UpdateStatusText,
                            "Error 状态文本必须精确切换");
                        ctx.AreEqual(false, settings.HasUpdateDownloadButtons,
                            "Error 状态不得显示下载按钮");

                        settings.SwitchLanguageForTest("en-US");
                        ctx.AreEqual("en-US", settings.Language,
                            "设置对话框必须切换到英文");
                        ctx.AreEqual(
                            Localization.Get("en-US", "update.status.error"),
                            settings.UpdateStatusText,
                            "切换英文后必须保留最近一次 Error 检测状态");
                        ctx.AreEqual(true, settings.HasUpdateCheckButton,
                            "切换英文后检测更新按钮必须仍可用");
                        ctx.AreEqual(true, settings.HasGitHubRepoButton,
                            "切换英文后 GitHub 仓库按钮必须仍可用");

                        settings.SwitchThemeForTest(UiThemeMode.Light);
                        ctx.Check(settings.ThemeMode == UiThemeMode.Light,
                            "设置对话框必须切换到浅色主题");
                        ctx.AreEqual(
                            Localization.Get("en-US", "update.status.error"),
                            settings.UpdateStatusText,
                            "切换浅色主题后必须保留最近一次检测状态");

                        settings.SwitchLanguageForTest("zh-CN");
                        ctx.AreEqual("zh-CN", settings.Language,
                            "设置对话框必须切回中文");
                        ctx.AreEqual(
                            Localization.Get("zh-CN", "update.status.error"),
                            settings.UpdateStatusText,
                            "切回中文后状态文本必须即时本地化");
                        settings.SwitchThemeForTest(UiThemeMode.Dark);
                        ctx.Check(settings.ThemeMode == UiThemeMode.Dark,
                            "设置对话框必须切回深色主题");
                        ctx.AreEqual(
                            Localization.Get("zh-CN", "update.status.error"),
                            settings.UpdateStatusText,
                            "切回深色主题后必须保留最近一次检测状态");
                    }
                }
            });
        }

        /// <summary>构造关于页离线检测用的最小 GitHub Release JSON。</summary>
        /// <param name="tag">远端 tag 名称。</param>
        /// <returns>严格 JSON 文本。</returns>
        private static string BuildUiReleaseJson(string tag)
        {
            string setupName = "GOHFrameTune_" + tag + "_Setup.exe";
            string portableName = "GOHFrameTune_" + tag + "_Portable.zip";
            return "{"
                + "\"tag_name\":\"" + tag + "\","
                + "\"name\":\"GOH FrameTune " + tag + "\","
                + "\"html_url\":\"https://github.com/otto-karius/"
                + "GOH_FrameTune/releases/tag/" + tag + "\","
                + "\"published_at\":\"2026-12-03T10:00:00Z\","
                + "\"body\":\"离线 UI 冒烟测试\","
                + "\"assets\":["
                + "{\"name\":\"" + setupName + "\","
                + "\"browser_download_url\":\"https://github.com/otto-karius/"
                + "GOH_FrameTune/releases/download/" + tag + "/" + setupName
                + "\",\"size\":1048576},"
                + "{\"name\":\"" + portableName + "\","
                + "\"browser_download_url\":\"https://objects.githubusercontent.com/"
                + "github-production-release-asset/" + tag + "/" + portableName
                + "\",\"size\":2097152},"
                + "{\"name\":\"" + setupName + ".sha256\","
                + "\"browser_download_url\":\"https://release-assets.githubusercontent.com/"
                + "github-production-release-asset/" + tag + "/" + setupName
                + ".sha256\",\"size\":76}"
                + "]}";
        }

        /// <summary>
        /// 六档 DPI 下验证 SurfaceCard 标题/副标题零重叠、NavItem 徽章不裁切，
        /// 以及 ToggleSwitch、StatusBadge、PrecisionSliderRow 的尺寸缩放。
        /// </summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunHighDpiControls(TestContext ctx)
        {
            ctx.Run("Ui.HighDpiSurfaceCardAndNavNoOverlap", delegate
            {
                float[] scales = new float[]
                {
                    1.0f, 1.25f, 1.5f, 1.75f, 2.0f, 2.5f
                };
                int previousBadgeHeight = 0;
                int previousToggleHeight = 0;
                for (int index = 0; index < scales.Length; index++)
                {
                    float scale = scales[index];
                    string suffix = "（DPI " + scale.ToString(
                        CultureInfo.InvariantCulture) + "×）";
                    using (SurfaceCard plain = new SurfaceCard())
                    {
                        plain.Title = "测试标题Ag";
                        plain.Hint = "测试说明Ag";
                        plain.Width = UiTheme.Scale(420, scale);
                        plain.Height = UiTheme.Scale(320, scale);
                        plain.ApplyDpiScale(scale);
                        Rectangle title = plain.ComputeTitleBounds();
                        Rectangle hint = plain.ComputeHintBounds();
                        ctx.Check(title.Bottom <= hint.Top,
                            "普通卡片标题底部必须不高于副标题顶部" + suffix);
                        ctx.Check(hint.Bottom < plain.Padding.Top,
                            "普通卡片副标题底部必须严格位于内容区上方" + suffix);
                    }
                    using (SurfaceCard below = new SurfaceCard())
                    {
                        below.Title = "运行日志Ag";
                        below.Hint = "位于标题与动作按钮下方的独立说明行Ag";
                        below.HintBelowHeader = true;
                        below.Width = UiTheme.Scale(420, scale);
                        below.Height = UiTheme.Scale(320, scale);
                        below.ApplyDpiScale(scale);
                        Rectangle title = below.ComputeTitleBounds();
                        Rectangle hint = below.ComputeHintBounds();
                        ctx.Check(title.Bottom <= hint.Top,
                            "下方说明卡片标题底部必须不高于副标题顶部" + suffix);
                        ctx.Check(hint.Bottom < below.Padding.Top,
                            "下方说明卡片副标题底部必须严格位于内容区上方" + suffix);
                    }
                    using (NavItemButton nav = new NavItemButton())
                    {
                        nav.Width = UiTheme.Scale(232, scale);
                        nav.Height = UiTheme.Scale(38, scale);
                        nav.ShowStatusDot = true;
                        nav.BadgeText = "只读";
                        nav.ApplyDpiScale(scale);
                        Rectangle badge = nav.ComputeBadgeBounds();
                        int measuredHeight = TextRenderer.MeasureText(
                            "只读", UiTheme.CaptionStrong,
                            new Size(int.MaxValue, int.MaxValue),
                            TextFormatFlags.NoPadding
                            | TextFormatFlags.NoPrefix).Height;
                        ctx.Check(badge.Height >= measuredHeight,
                            "只读徽章高度必须完整容纳实测字体高度" + suffix);
                        ctx.Check(badge.Height > previousBadgeHeight,
                            "只读徽章高度必须随 DPI 严格单调递增" + suffix);
                        previousBadgeHeight = badge.Height;
                    }
                    using (ToggleSwitch toggle = new ToggleSwitch())
                    {
                        toggle.ApplyDpiScale(scale);
                        ctx.AreEqual(
                            UiTheme.Scale(42, scale), toggle.Width,
                            "开关宽度必须按 DPI 缩放" + suffix);
                        ctx.AreEqual(
                            UiTheme.Scale(22, scale), toggle.Height,
                            "开关高度必须按 DPI 缩放" + suffix);
                        ctx.Check(toggle.Height > previousToggleHeight,
                            "开关高度必须随 DPI 严格单调递增" + suffix);
                        previousToggleHeight = toggle.Height;
                    }
                    using (StatusBadge badge = new StatusBadge())
                    {
                        badge.Text = "已验证";
                        badge.ApplyDpiScale(scale);
                        ctx.Check(badge.Height >= UiTheme.Scale(26, scale),
                            "状态徽章默认高度不得低于 26 逻辑像素" + suffix);
                        int measuredWidth = TextRenderer.MeasureText(
                            "已验证", UiTheme.CaptionStrong,
                            new Size(int.MaxValue, int.MaxValue),
                            TextFormatFlags.NoPadding
                            | TextFormatFlags.NoPrefix).Width;
                        ctx.Check(badge.PreferredWidth()
                            >= measuredWidth + UiTheme.Scale(24, scale),
                            "状态徽章建议宽度必须包含缩放后的左右内边距" + suffix);
                    }
                    using (PrecisionSliderRow row = new PrecisionSliderRow())
                    {
                        row.ApplyDpiScale(scale);
                        ctx.AreEqual(
                            UiTheme.Scale(54, scale), row.Height,
                            "精密滑块行高度必须按 DPI 缩放" + suffix);
                        ctx.AreEqual(
                            UiTheme.Scale(2, scale), row.Margin.Top,
                            "精密滑块行上边距必须按 DPI 缩放" + suffix);
                    }
                }
            });
        }

        /// <summary>
        /// 纯数学验证方案 A 在 4K 100%/150%/200%/300% 与 1080P 150% 下
        /// 初始尺寸与最小尺寸始终完整落在工作区内。
        /// </summary>
        /// <param name="ctx">测试上下文。</param>
        private static void RunAdaptiveWindowMetrics(TestContext ctx)
        {
            ctx.Run("Ui.AdaptiveWindowMetrics4KAndHighDpi", delegate
            {
                Rectangle area4K100 = new Rectangle(0, 0, 3840, 2120);
                AdaptiveWindowMetrics metrics100 =
                    UiTheme.ComputeAdaptiveWindowMetrics(
                        area4K100, 1.0f,
                        1600, 900, 1120, 720, true, 1880, 1040);
                ctx.AreEqual(1880, metrics100.InitialSize.Width,
                    "4K 100% 主窗体宽度必须舒展到 1880 上限");
                ctx.AreEqual(1040, metrics100.InitialSize.Height,
                    "4K 100% 主窗体高度必须舒展到 1040 上限");
                ctx.Check(metrics100.CenteredLocation.X
                    + metrics100.InitialSize.Width <= area4K100.Right,
                    "4K 100% 居中位置不得越出工作区右边界");
                ctx.Check(metrics100.CenteredLocation.Y
                    + metrics100.InitialSize.Height <= area4K100.Bottom,
                    "4K 100% 居中位置不得越出工作区下边界");

                Rectangle area4K150 = new Rectangle(0, 0, 3840, 2100);
                AdaptiveWindowMetrics metrics150 =
                    UiTheme.ComputeAdaptiveWindowMetrics(
                        area4K150, 1.5f,
                        1600, 900, 1120, 720, true, 1880, 1040);
                ctx.AreEqual(2820, metrics150.InitialSize.Width,
                    "4K 150% 主窗体宽度必须舒适占满约 82% 且不超过 2820");
                ctx.AreEqual(1560, metrics150.InitialSize.Height,
                    "4K 150% 主窗体高度必须舒适占满约 84% 且不超过 1560");

                Rectangle area4K200 = new Rectangle(0, 0, 3840, 2080);
                AssertWindowFits(
                    ctx, area4K200, 2.0f, "4K 200%");
                Rectangle area4K300 = new Rectangle(0, 0, 3840, 2040);
                AssertWindowFits(
                    ctx, area4K300, 3.0f, "4K 300%");
                Rectangle area1080p150 = new Rectangle(0, 0, 1920, 1020);
                AssertWindowFits(
                    ctx, area1080p150, 1.5f, "1080P 150%");
            });
        }

        /// <summary>
        /// 断言指定模拟工作区下主窗体与弹窗的初始/最小尺寸都不溢出屏幕。
        /// </summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="area">模拟工作区。</param>
        /// <param name="scale">DPI 缩放。</param>
        /// <param name="name">场景名称。</param>
        private static void AssertWindowFits(
            TestContext ctx, Rectangle area, float scale, string name)
        {
            AdaptiveWindowMetrics main = UiTheme.ComputeAdaptiveWindowMetrics(
                area, scale,
                1600, 900, 1120, 720, true, 1880, 1040);
            AdaptiveWindowMetrics dialog = UiTheme.ComputeAdaptiveWindowMetrics(
                area, scale,
                880, 730, 760, 620, false, 880, 730);
            AssertMetricsFit(ctx, area, main, name + " 主窗体");
            AssertMetricsFit(ctx, area, dialog, name + " 弹窗");
            ctx.Check(dialog.InitialSize.Width <= main.InitialSize.Width,
                name + " 弹窗初始宽度不得大于主窗体");
            ctx.Check(dialog.InitialSize.Height <= main.InitialSize.Height,
                name + " 弹窗初始高度不得大于主窗体");
        }

        /// <summary>断言单组度量完整落在工作区内且居中位置合法。</summary>
        /// <param name="ctx">测试上下文。</param>
        /// <param name="area">模拟工作区。</param>
        /// <param name="metrics">待验证度量。</param>
        /// <param name="name">场景名称。</param>
        private static void AssertMetricsFit(
            TestContext ctx, Rectangle area,
            AdaptiveWindowMetrics metrics, string name)
        {
            ctx.Check(metrics.InitialSize.Width > 0
                && metrics.InitialSize.Height > 0,
                name + " 初始尺寸必须为正");
            ctx.Check(metrics.MinimumSize.Width > 0
                && metrics.MinimumSize.Height > 0,
                name + " 最小尺寸必须为正");
            ctx.Check(metrics.InitialSize.Width <= area.Width
                && metrics.InitialSize.Height <= area.Height,
                name + " 初始尺寸必须严格落在工作区内");
            ctx.Check(metrics.MinimumSize.Width <= area.Width
                && metrics.MinimumSize.Height <= area.Height,
                name + " 最小尺寸必须严格落在工作区内");
            ctx.Check(metrics.MinimumSize.Width <= metrics.InitialSize.Width
                && metrics.MinimumSize.Height <= metrics.InitialSize.Height,
                name + " 最小尺寸不得大于初始尺寸");
            ctx.Check(metrics.CenteredLocation.X >= area.Left
                && metrics.CenteredLocation.Y >= area.Top,
                name + " 居中位置不得越过工作区左上边界");
            ctx.Check(metrics.CenteredLocation.X + metrics.InitialSize.Width
                <= area.Right,
                name + " 居中位置不得越过工作区右边界");
            ctx.Check(metrics.CenteredLocation.Y + metrics.InitialSize.Height
                <= area.Bottom,
                name + " 居中位置不得越过工作区下边界");
        }

        /// <summary>创建使用独立临时配置文件的隐藏主窗体。</summary>
        /// <param name="root">临时根目录。</param>
        /// <param name="name">配置文件名。</param>
        /// <returns>未显示的主窗体。</returns>
        private static MainForm NewForm(string root, string name)
        {
            string configPath = Path.Combine(root, name + "_config.ini");
            return new MainForm(new AppConfigStore(configPath));
        }
    }
}
