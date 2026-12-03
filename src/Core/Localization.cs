using System;
using System.Collections.Generic;

namespace GohFrameTune.Core
{
    /// <summary>
    /// GOH FrameTune 的完整 zh-CN 与 en-US 双语字符串表。
    /// 同时提供静态查表与可注入语言的实例查表，便于 CLI、审计与 GUI 共用。
    /// </summary>
    public sealed class Localization
    {
        /// <summary>默认语言；所有缺失键都回退到该语言。</summary>
        public const string DefaultLanguage = "zh-CN";

        /// <summary>当前支持的语言列表。</summary>
        public static readonly string[] SupportedLanguages =
            new string[] { "zh-CN", "en-US" };

        private static readonly Dictionary<string, string> ChineseTable =
            BuildChineseTable();

        private static readonly Dictionary<string, string> EnglishTable =
            BuildEnglishTable();

        private readonly string _language;

        /// <summary>使用默认简体中文构造本地化器。</summary>
        public Localization()
            : this(DefaultLanguage)
        {
        }

        /// <summary>使用指定语言构造本地化器；非法语言回退到简体中文。</summary>
        /// <param name="language">语言代码。</param>
        public Localization(string language)
        {
            _language = NormalizeLanguage(language);
        }

        /// <summary>当前实例的规范化语言代码。</summary>
        public string Language
        {
            get { return _language; }
        }

        /// <summary>按当前实例语言读取文本。</summary>
        /// <param name="key">字符串键。</param>
        /// <returns>本地化文本；缺失时返回键本身。</returns>
        public string Get(string key)
        {
            return Get(_language, key);
        }

        /// <summary>按当前实例语言读取文本的索引器。</summary>
        /// <param name="key">字符串键。</param>
        /// <returns>本地化文本。</returns>
        public string this[string key]
        {
            get { return Get(_language, key); }
        }

        /// <summary>创建指定语言的本地化器实例。</summary>
        /// <param name="language">语言代码。</param>
        /// <returns>新的本地化器。</returns>
        public static Localization Create(string language)
        {
            return new Localization(language);
        }

        /// <summary>判断语言代码是否在支持列表中。</summary>
        /// <param name="language">语言代码。</param>
        /// <returns>支持时返回 true。</returns>
        public static bool IsSupported(string language)
        {
            if (string.IsNullOrEmpty(language))
            {
                return false;
            }
            string value = language.Trim().Replace('_', '-').ToLowerInvariant();
            return value == "zh" || value == "zh-cn" || value == "zh-hans"
                || value == "zh-sg" || value == "en" || value == "en-us"
                || value == "en-gb";
        }

        /// <summary>把语言别名规范为 zh-CN 或 en-US；未知值回退到 zh-CN。</summary>
        /// <param name="language">原始语言代码。</param>
        /// <returns>规范化语言代码。</returns>
        public static string NormalizeLanguage(string language)
        {
            if (string.IsNullOrEmpty(language))
            {
                return DefaultLanguage;
            }
            string value = language.Trim().Replace('_', '-').ToLowerInvariant();
            if (value == "en" || value == "en-us" || value == "en-gb")
            {
                return "en-US";
            }
            if (value == "zh" || value == "zh-cn" || value == "zh-hans"
                || value == "zh-sg")
            {
                return "zh-CN";
            }
            return DefaultLanguage;
        }

        /// <summary>按语言与键读取文本；缺失时回退简体中文，最后回退键本身。</summary>
        /// <param name="language">语言代码。</param>
        /// <param name="key">字符串键。</param>
        /// <returns>本地化文本。</returns>
        public static string Get(string language, string key)
        {
            if (key == null)
            {
                return string.Empty;
            }
            string normalized = NormalizeLanguage(language);
            string value;
            if (string.Equals(normalized, "en-US", StringComparison.Ordinal))
            {
                if (EnglishTable.TryGetValue(key, out value))
                {
                    return value;
                }
            }
            if (ChineseTable.TryGetValue(key, out value))
            {
                return value;
            }
            if (EnglishTable.TryGetValue(key, out value))
            {
                return value;
            }
            return key;
        }

        /// <summary>Get 的短别名，便于界面代码紧凑调用。</summary>
        /// <param name="language">语言代码。</param>
        /// <param name="key">字符串键。</param>
        /// <returns>本地化文本。</returns>
        public static string T(string language, string key)
        {
            return Get(language, key);
        }

        /// <summary>返回指定语言的只读键值快照，便于测试与诊断。</summary>
        /// <param name="language">语言代码。</param>
        /// <returns>新的键值字典。</returns>
        public static Dictionary<string, string> Snapshot(string language)
        {
            string normalized = NormalizeLanguage(language);
            Dictionary<string, string> source =
                string.Equals(normalized, "en-US", StringComparison.Ordinal)
                ? EnglishTable : ChineseTable;
            return new Dictionary<string, string>(source, StringComparer.Ordinal);
        }

        /// <summary>构造简体中文字符串表。</summary>
        /// <returns>键值字典。</returns>
        private static Dictionary<string, string> BuildChineseTable()
        {
            Dictionary<string, string> table =
                new Dictionary<string, string>(StringComparer.Ordinal);
            AddChinese(table);
            return table;
        }

        /// <summary>构造美式英文字符串表。</summary>
        /// <returns>键值字典。</returns>
        private static Dictionary<string, string> BuildEnglishTable()
        {
            Dictionary<string, string> table =
                new Dictionary<string, string>(StringComparer.Ordinal);
            AddEnglish(table);
            return table;
        }

        /// <summary>登记一条中文文本。</summary>
        /// <param name="table">目标表。</param>
        /// <param name="key">键。</param>
        /// <param name="value">中文文本。</param>
        private static void Zh(
            Dictionary<string, string> table, string key, string value)
        {
            table.Add(key, value);
        }

        /// <summary>登记一条英文文本。</summary>
        /// <param name="table">目标表。</param>
        /// <param name="key">键。</param>
        /// <param name="value">英文文本。</param>
        private static void En(
            Dictionary<string, string> table, string key, string value)
        {
            table.Add(key, value);
        }

        /// <summary>填充全部中文界面、CLI、审计与冲突文本。</summary>
        /// <param name="table">目标字典。</param>
        private static void AddChinese(Dictionary<string, string> table)
        {
            Zh(table, "app.title", "GOH FrameTune — 地狱之门性能优化");
            Zh(table, "app.name", "GOH FrameTune");
            Zh(table, "game.official_name", "战争号令:地狱之门");
            Zh(table, "app.author", "by otto karius");
            Zh(table, "app.version", Product.AppVersion);
            Zh(table, "app.subtitle", "《战争号令:地狱之门》性能优化 Mod 生成器");
            Zh(table, "app.language", "界面语言");
            Zh(table, "language.zh-CN", "简体中文");
            Zh(table, "language.en-US", "English");
            Zh(table, "common.yes", "是");
            Zh(table, "common.no", "否");
            Zh(table, "common.ok", "确定");
            Zh(table, "common.cancel", "取消");
            Zh(table, "common.close", "关闭");
            Zh(table, "common.browse", "浏览...");
            Zh(table, "common.error", "错误");
            Zh(table, "common.warning", "警告");
            Zh(table, "common.info", "提示");
            Zh(table, "common.none", "无");
            Zh(table, "common.unknown", "未知");

            Zh(table, "tab.env", "环境天气 M1");
            Zh(table, "tab.entity", "实体上限 M2");
            Zh(table, "tab.vegetation", "植被岩石 M3");
            Zh(table, "tab.grass_lod", "草地与 LOD M4+M5");
            Zh(table, "tab.fx", "履带与提示 M6");
            Zh(table, "tab.basic", "基础设置");
            Zh(table, "group.basic", "游戏与模组");
            Zh(table, "group.env", "环境与天气");
            Zh(table, "group.entity", "实体上限");
            Zh(table, "group.vegetation", "植被与岩石");
            Zh(table, "group.grass", "3D 草地");
            Zh(table, "group.lod", "非作战 LOD");
            Zh(table, "group.fx", "履带印与模块 7 提示");

            Zh(table, "label.game_dir", "游戏目录");
            Zh(table, "label.mod_name", "Mod 目录名");
            Zh(table, "label.display_name", "显示名称");
            Zh(table, "label.description", "描述");
            Zh(table, "label.min_game_version", "最低游戏版本");
            Zh(table, "label.max_game_version", "最高游戏版本");
            Zh(table, "label.output_dir", "自定义输出目录");
            Zh(table, "label.install_mode", "安装模式");
            Zh(table, "label.language", "语言");
            Zh(table, "label.preset", "预设");
            Zh(table, "label.share_code", "分享码");
            Zh(table, "label.haze_mode", "Haze 雾");
            Zh(table, "label.haze_push_ratio", "Haze 推远比例");
            Zh(table, "label.ocean_mode", "Ocean WaveWorks");
            Zh(table, "label.instant_remove", "即时移除小碎片与弹壳");
            Zh(table, "label.grass_distance", "草地距离");
            Zh(table, "label.density_scale", "草地密度比例");
            Zh(table, "label.decor_distance_scale", "装饰 LOD 距离比例");
            Zh(table, "label.strip_bump_parallax", "去除装饰法线/视差");
            Zh(table, "label.strip_cast_shadow", "去除装饰投射阴影");
            Zh(table, "label.track_count", "履带印数量上限");
            Zh(table, "label.track_time", "履带印留存秒数");
            Zh(table, "label.delay_mode", "稀疏延迟模式");
            Zh(table, "label.summary", "配置摘要");
            Zh(table, "label.conflicts", "冲突扫描");
            Zh(table, "label.log", "运行日志");
            Zh(table, "label.module7", "模块 7 高危提示");
            Zh(table, "entity.dead", "尸体/遗骸");
            Zh(table, "entity.broken", "损毁载具");
            Zh(table, "entity.piece", "一般碎片");
            Zh(table, "entity.piece_large", "大型碎片");
            Zh(table, "entity.piece_medium", "中型碎片");
            Zh(table, "entity.piece_small", "小型碎片");
            Zh(table, "entity.stuff", "掉落物");
            Zh(table, "entity.equip", "装备遗留");
            Zh(table, "entity.shellhole", "弹坑");
            Zh(table, "vegetation.tree", "树木");
            Zh(table, "vegetation.bush", "灌木");
            Zh(table, "vegetation.mossy_rock2d", "苔藓岩石 2D");
            Zh(table, "vegetation.mossy_rock2e", "苔藓岩石 2E");
            Zh(table, "vegetation.rocks_small", "小型岩石");
            Zh(table, "vegetation.rocks_small_spread", "散布小型岩石");
            Zh(table, "post.dof", "景深 DOF");
            Zh(table, "post.light_scattering", "镜头光散射");
            Zh(table, "post.glow", "辉光");
            Zh(table, "post.lens_dirt", "镜头污渍");
            Zh(table, "post.screen_brightening", "屏幕增亮");
            Zh(table, "post.color_shading", "颜色遮蔽");
            Zh(table, "haze.vanilla", "原版");
            Zh(table, "haze.push", "平滑推远");
            Zh(table, "haze.disable", "关闭");
            Zh(table, "ocean.vanilla", "原版");
            Zh(table, "ocean.light", "轻度降浪");
            Zh(table, "ocean.calm", "极简静水");
            Zh(table, "delay.staggered", "错峰 0.25 0.2");
            Zh(table, "delay.fixed_v3", "兼容 v3 固定 0.01");

            Zh(table, "install_mode.game_mods", "安装到游戏 mods 目录（默认）");
            Zh(table, "install_mode.custom_output", "导出到自定义目录");
            Zh(table, "install_mode.game_mods.short", "安装到游戏 mods 目录");
            Zh(table, "install_mode.custom_output.short", "导出到自定义目录");
            Zh(table, "install.mode.game_mods", "安装到游戏 mods 目录（默认）");
            Zh(table, "install.mode.custom_output", "导出到自定义目录");
            Zh(table, "install_mode.game_mods.hint",
                "确认安装到 <游戏目录>\\mods；覆盖前只接受本工具有效托管目录。");
            Zh(table, "install_mode.custom_output.hint",
                "确认导出到下方自定义目录；不会写入游戏 mods。");

            Zh(table, "button.detect", "自动检测");
            Zh(table, "button.browse", "浏览...");
            Zh(table, "button.generate_install", "确认并安装 Mod");
            Zh(table, "button.generate", "确认并安装 Mod");
            Zh(table, "button.main", "确认并安装 Mod");
            Zh(table, "button.generate_and_install", "确认并安装 Mod");
            Zh(table, "button.confirm_export", "确认并导出 Mod");
            Zh(table, "button.publish", "确认并安装 Mod");
            Zh(table, "button.generate_publish", "确认并导出 Mod");
            Zh(table, "button.preflight", "预检生成计划（不写盘）");
            Zh(table, "button.scan_conflicts", "扫描冲突");
            Zh(table, "button.import_json", "导入 JSON");
            Zh(table, "button.export_json", "导出 JSON");
            Zh(table, "button.import_share_code", "导入分享码");
            Zh(table, "button.export_share_code", "导出分享码");
            Zh(table, "button.open_output", "打开输出目录");
            Zh(table, "button.cleanup", "安全清理本工具 Mod");
            Zh(table, "button.refresh", "刷新");
            Zh(table, "button.apply_preset", "应用预设");

            Zh(table, "preset.light", "轻度优化");
            Zh(table, "preset.medium", "中度优化");
            Zh(table, "preset.extreme", "极致优化");
            Zh(table, "preset.light.short", "light");
            Zh(table, "preset.medium.short", "medium");
            Zh(table, "preset.extreme.short", "extreme");

            Zh(table, "status.ready", "就绪");
            Zh(table, "status.working", "正在处理...");
            Zh(table, "status.detecting", "正在检测游戏目录...");
            Zh(table, "status.scanning", "正在扫描冲突...");
            Zh(table, "status.publishing", "正在确认并安装 Mod...");
            Zh(table, "status.preflight_done", "预检完成，未写入任何文件。");
            Zh(table, "status.published", "Mod 已确认并安装。");
            Zh(table, "status.failed", "操作失败。");
            Zh(table, "status.cleaned", "已安全清理所选 Mod。");
            Zh(table, "status.no_managed_mods", "没有发现有效的本工具托管 Mod。");

            Zh(table, "module.M1.name", "M1 环境与天气");
            Zh(table, "module.M2.name", "M2 实体上限");
            Zh(table, "module.M3.name", "M3 植被与岩石");
            Zh(table, "module.M4.name", "M4 3D 草地");
            Zh(table, "module.M5.name", "M5 非作战 LOD");
            Zh(table, "module.M6.name", "M6 履带印");
            Zh(table, "module.M7.name", "模块 7 高危提示");
            Zh(table, "module.M1.nav", "M1 环境与天气");
            Zh(table, "module.M2.nav", "M2 实体上限");
            Zh(table, "module.M3.nav", "M3 植被与岩石");
            Zh(table, "module.M4.nav", "M4 3D 草地");
            Zh(table, "module.M5.nav", "M5 安全 LOD");
            Zh(table, "module.M6.nav", "M6 履带印");
            Zh(table, "module.M7.nav", "M7 高危提示");
            Zh(table, "module.M1.suggestion",
                "只保留一个环境/天气总览 Mod；若需并存，请合并环境改动或禁用当前 Mod 的 M1。");
            Zh(table, "module.M2.suggestion",
                "实体上限文件只能由一个总览 Mod 控制；请禁用另一份 entitymanager 覆盖。");
            Zh(table, "module.M3.suggestion",
                "植被与岩石事件会冲突；请将两份白名单规则合并，或只保留一个稀疏化 Mod。");
            Zh(table, "module.M4.suggestion",
                "草地距离与密度不可由多个 Mod 叠加；请统一草地预设后再启用。");
            Zh(table, "module.M5.suggestion",
                "非作战 LOD 参数应集中在一个总览 Mod；请禁用另一份 LOD 覆盖。");
            Zh(table, "module.M6.suggestion",
                "履带印上限由 fxmanager 单点控制；请只保留一个履带特效限制 Mod。");
            Zh(table, "module7.warning",
                "模块 7 只提供风险说明：禁止输出 resource/entity/fx/ 下的任何文件。"
                + "大量燃烧动态点光源会显著增加 CPU/GPU 压力，请只保留一个动态光源总览 Mod。");

            Zh(table, "cli.usage", "用法：GOHFrameTune [选项]");
            Zh(table, "cli.help.header",
                "GOH FrameTune " + Product.AppVersion + " — by otto karius");
            Zh(table, "cli.help.options", "可用选项：");
            Zh(table, "cli.help.version", "--version                 显示版本与作者");
            Zh(table, "cli.help.help", "--help                    显示本帮助");
            Zh(table, "cli.help.lang", "--lang <zh-CN|en-US>      界面与输出语言");
            Zh(table, "cli.help.preset", "--preset <light|medium|extreme>  使用内置预设");
            Zh(table, "cli.help.config", "--config <文件>           导入严格 JSON 配置");
            Zh(table, "cli.help.share_code", "--share-code <代码>       导入 GOHFT1/GOHFT2 分享码");
            Zh(table, "cli.help.game_dir", "--game-dir <目录>         指定游戏根目录");
            Zh(table, "cli.help.output_dir", "--output-dir <目录>       导出到自定义目录");
            Zh(table, "cli.help.install", "--install-to-game-mods    确认安装到 <游戏>\\mods（默认）");
            Zh(table, "cli.help.no_install", "--no-install-to-game-mods 导出到自定义目录");
            Zh(table, "cli.help.mod_name", "--mod-name <名称>         设置 Mod 目录名");
            Zh(table, "cli.help.display_name", "--display-name <名称>     设置游戏内显示名");
            Zh(table, "cli.help.description", "--description <文本>      设置 Mod 描述");
            Zh(table, "cli.help.dry_run", "--dry-run                 只生成计划，不写盘");
            Zh(table, "cli.help.scan_conflicts", "--scan-conflicts          扫描本地与 Workshop 冲突");
            Zh(table, "cli.help.export_share_code", "--export-share-code       输出分享码");
            Zh(table, "cli.help.export_config", "--export-config <文件>    导出严格 JSON 配置");
            Zh(table, "cli.help.json", "--json                    输出稳定 JSON");
            Zh(table, "cli.error", "错误：");
            Zh(table, "cli.unknown_option", "未知选项：");
            Zh(table, "cli.missing_value", "选项缺少参数值：");
            Zh(table, "cli.mutually_exclusive", "只能从 --preset、--config、--share-code 中选择一个配置来源");
            Zh(table, "cli.both_install_modes", "不能同时指定安装到游戏 mods 与导出到自定义目录");
            Zh(table, "cli.install_and_output_conflict",
                "不能同时指定 --install-to-game-mods 与 --output-dir");
            Zh(table, "cli.need_output_dir", "导出到自定义目录时必须提供 --output-dir");
            Zh(table, "cli.need_export_config", "--export-config 需要文件路径");
            Zh(table, "cli.exported_config", "已导出配置：");
            Zh(table, "cli.exported_share_code", "分享码：");
            Zh(table, "cli.dry_run.done", "预演完成：");
            Zh(table, "cli.dry_run.files", "个输出，");
            Zh(table, "cli.dry_run.bytes", "字节，未写入任何文件。");
            Zh(table, "cli.published", "已确认：");
            Zh(table, "cli.publish.files", "文件数：");
            Zh(table, "cli.publish.hash", "内容树 SHA-256：");
            Zh(table, "cli.publish.replaced", "已替换已有托管版本。");
            Zh(table, "cli.publish.first", "首次确认。");
            Zh(table, "cli.plan.mode", "dry-run");
            Zh(table, "cli.conflicts.summary", "冲突扫描：");
            Zh(table, "cli.conflicts.planned", "计划输出");
            Zh(table, "cli.conflicts.scanned", "扫描");
            Zh(table, "cli.conflicts.found", "发现");
            Zh(table, "cli.conflicts.mods", "个冲突模组");
            Zh(table, "cli.conflicts.item", "处冲突");
            Zh(table, "cli.conflicts.suggestion", "建议：");
            Zh(table, "cli.no_conflicts", "未发现 M1-M6 精确路径冲突。");

            Zh(table, "conflict.title", "冲突扫描结果");
            Zh(table, "conflict.none", "未发现 M1-M6 精确路径冲突。");
            Zh(table, "conflict.summary", "冲突扫描：计划输出 {0} 个路径，扫描 {1} 个模组，发现 {2} 个冲突模组。");
            Zh(table, "conflict.warning", "警告：");
            Zh(table, "conflict.source.local", "本地");
            Zh(table, "conflict.source.workshop", "Steam Workshop");
            Zh(table, "conflict.source", "来源");
            Zh(table, "conflict.paths", "冲突路径");
            Zh(table, "conflict.samples", "代表路径");
            Zh(table, "conflict.count", "冲突数量");

            Zh(table, "audit.title", "独立审计");
            Zh(table, "audit.passed", "审计通过");
            Zh(table, "audit.failed", "审计失败");
            Zh(table, "audit.checked_files", "已检查文件数");
            Zh(table, "audit.errors", "错误");
            Zh(table, "audit.warnings", "警告");
            Zh(table, "audit.tree_hash", "内容树 SHA-256");
            Zh(table, "audit.no_errors", "没有硬失败项。");
            Zh(table, "audit.failed_summary", "独立审计失败，已阻止确认。");
            Zh(table, "audit.manifest", "归属清单");
            Zh(table, "audit.mod_info", "mod.info");
            Zh(table, "audit.redline", "安全红线");

            Zh(table, "error.config", "配置不合法：");
            Zh(table, "error.game_dir", "无法定位游戏目录：");
            Zh(table, "error.pak", "gamelogic.pak 读取失败：");
            Zh(table, "error.manifest", "归属清单错误：");
            Zh(table, "error.unsafe_path", "路径不安全：");
            Zh(table, "error.foreign_mod", "目标不是本工具托管 Mod：");
            Zh(table, "error.audit", "独立审计失败：");
            Zh(table, "error.io", "文件读写失败：");
            AddUiChinese(table);
        }

        /// <summary>填充全部英文界面、CLI、审计与冲突文本。</summary>
        /// <param name="table">目标字典。</param>
        private static void AddEnglish(Dictionary<string, string> table)
        {
            En(table, "app.title",
                "GOH FrameTune — Call to Arms - Gates of Hell: Ostfront Performance Tuner");
            En(table, "app.name", "GOH FrameTune");
            En(table, "game.official_name", "Call to Arms - Gates of Hell: Ostfront");
            En(table, "app.author", "by otto karius");
            En(table, "app.version", Product.AppVersion);
            En(table, "app.subtitle",
                "Performance mod generator for Call to Arms - Gates of Hell: Ostfront");
            En(table, "app.language", "Interface language");
            En(table, "language.zh-CN", "简体中文");
            En(table, "language.en-US", "English");
            En(table, "common.yes", "Yes");
            En(table, "common.no", "No");
            En(table, "common.ok", "OK");
            En(table, "common.cancel", "Cancel");
            En(table, "common.close", "Close");
            En(table, "common.browse", "Browse...");
            En(table, "common.error", "Error");
            En(table, "common.warning", "Warning");
            En(table, "common.info", "Information");
            En(table, "common.none", "None");
            En(table, "common.unknown", "Unknown");

            En(table, "tab.env", "Environment & Weather M1");
            En(table, "tab.entity", "Entity Limits M2");
            En(table, "tab.vegetation", "Vegetation & Rocks M3");
            En(table, "tab.grass_lod", "Grass & LOD M4+M5");
            En(table, "tab.fx", "Tracks & Notes M6");
            En(table, "tab.basic", "Basic Settings");
            En(table, "group.basic", "Game & Mod");
            En(table, "group.env", "Environment & Weather");
            En(table, "group.entity", "Entity Limits");
            En(table, "group.vegetation", "Vegetation & Rocks");
            En(table, "group.grass", "3D Grass");
            En(table, "group.lod", "Non-combat LOD");
            En(table, "group.fx", "Tracks & Module 7 Warning");

            En(table, "label.game_dir", "Game directory");
            En(table, "label.mod_name", "Mod folder");
            En(table, "label.display_name", "Display name");
            En(table, "label.description", "Description");
            En(table, "label.min_game_version", "Minimum game version");
            En(table, "label.max_game_version", "Maximum game version");
            En(table, "label.output_dir", "Output folder");
            En(table, "label.install_mode", "Install mode");
            En(table, "label.language", "Language");
            En(table, "label.preset", "Preset");
            En(table, "label.share_code", "Share code");
            En(table, "label.haze_mode", "Haze mode");
            En(table, "label.haze_push_ratio", "Haze push ratio");
            En(table, "label.ocean_mode", "Ocean WaveWorks");
            En(table, "label.instant_remove", "Instant removal of small debris and shells");
            En(table, "label.grass_distance", "Grass distance");
            En(table, "label.density_scale", "Grass density scale");
            En(table, "label.decor_distance_scale", "Decor LOD distance scale");
            En(table, "label.strip_bump_parallax", "Strip decor bump/parallax");
            En(table, "label.strip_cast_shadow", "Strip decor cast shadow");
            En(table, "label.track_count", "Track mark count limit");
            En(table, "label.track_time", "Track mark lifetime (seconds)");
            En(table, "label.delay_mode", "Thinning delay mode");
            En(table, "label.summary", "Configuration summary");
            En(table, "label.conflicts", "Conflict scan");
            En(table, "label.log", "Run log");
            En(table, "label.module7", "Module 7 high-risk warning");
            En(table, "entity.dead", "Corpses/Remains");
            En(table, "entity.broken", "Wrecked vehicles");
            En(table, "entity.piece", "Generic debris");
            En(table, "entity.piece_large", "Large debris");
            En(table, "entity.piece_medium", "Medium debris");
            En(table, "entity.piece_small", "Small debris");
            En(table, "entity.stuff", "Dropped items");
            En(table, "entity.equip", "Dropped equipment");
            En(table, "entity.shellhole", "Shell holes");
            En(table, "vegetation.tree", "Trees");
            En(table, "vegetation.bush", "Bushes");
            En(table, "vegetation.mossy_rock2d", "Mossy rocks 2D");
            En(table, "vegetation.mossy_rock2e", "Mossy rocks 2E");
            En(table, "vegetation.rocks_small", "Small rocks");
            En(table, "vegetation.rocks_small_spread", "Scattered small rocks");
            En(table, "post.dof", "Depth of field (DOF)");
            En(table, "post.light_scattering", "Lens light scattering");
            En(table, "post.glow", "Glow");
            En(table, "post.lens_dirt", "Lens dirt");
            En(table, "post.screen_brightening", "Screen brightening");
            En(table, "post.color_shading", "Color shading");
            En(table, "haze.vanilla", "Vanilla");
            En(table, "haze.push", "Smooth push");
            En(table, "haze.disable", "Disable");
            En(table, "ocean.vanilla", "Vanilla");
            En(table, "ocean.light", "Light waves");
            En(table, "ocean.calm", "Calm water");
            En(table, "delay.staggered", "Staggered 0.25 0.2");
            En(table, "delay.fixed_v3", "v3-compatible fixed 0.01");

            En(table, "install_mode.game_mods", "Install to the game mods directory (default)");
            En(table, "install_mode.custom_output", "Export to a custom directory");
            En(table, "install_mode.game_mods.short", "Install to game mods directory");
            En(table, "install_mode.custom_output.short", "Export to custom directory");
            En(table, "install.mode.game_mods", "Install to the game mods directory (default)");
            En(table, "install.mode.custom_output", "Export to a custom directory");
            En(table, "install_mode.game_mods.hint",
                "Confirms install to <game>\\mods; replacing only accepts valid managed GOH FrameTune folders.");
            En(table, "install_mode.custom_output.hint",
                "Confirms export to the custom directory below without writing to the game mods folder.");

            En(table, "button.detect", "Auto-detect");
            En(table, "button.browse", "Browse...");
            En(table, "button.generate_install", "Confirm & Install Mod");
            En(table, "button.generate", "Confirm & Install Mod");
            En(table, "button.main", "Confirm & Install Mod");
            En(table, "button.generate_and_install", "Confirm & Install Mod");
            En(table, "button.confirm_export", "Confirm & Export Mod");
            En(table, "button.publish", "Confirm & Install Mod");
            En(table, "button.generate_publish", "Confirm & Export Mod");
            En(table, "button.preflight", "Preflight plan (no write)");
            En(table, "button.scan_conflicts", "Scan conflicts");
            En(table, "button.import_json", "Import JSON");
            En(table, "button.export_json", "Export JSON");
            En(table, "button.import_share_code", "Import share code");
            En(table, "button.export_share_code", "Export share code");
            En(table, "button.open_output", "Open output directory");
            En(table, "button.cleanup", "Safely remove this tool's mods");
            En(table, "button.refresh", "Refresh");
            En(table, "button.apply_preset", "Apply preset");

            En(table, "preset.light", "Light optimization");
            En(table, "preset.medium", "Medium optimization");
            En(table, "preset.extreme", "Extreme optimization");
            En(table, "preset.light.short", "light");
            En(table, "preset.medium.short", "medium");
            En(table, "preset.extreme.short", "extreme");

            En(table, "status.ready", "Ready");
            En(table, "status.working", "Working...");
            En(table, "status.detecting", "Detecting game directory...");
            En(table, "status.scanning", "Scanning conflicts...");
            En(table, "status.publishing", "Confirming and installing mod...");
            En(table, "status.preflight_done", "Preflight complete; nothing was written.");
            En(table, "status.published", "Mod confirmed and installed.");
            En(table, "status.failed", "Operation failed.");
            En(table, "status.cleaned", "Selected mod was removed safely.");
            En(table, "status.no_managed_mods", "No valid managed GOH FrameTune mods were found.");

            En(table, "module.M1.name", "M1 Environment & Weather");
            En(table, "module.M2.name", "M2 Entity Limits");
            En(table, "module.M3.name", "M3 Vegetation & Rocks");
            En(table, "module.M4.name", "M4 3D Grass");
            En(table, "module.M5.name", "M5 Non-combat LOD");
            En(table, "module.M6.name", "M6 Track Marks");
            En(table, "module.M7.name", "Module 7 High-risk Warning");
            En(table, "module.M1.nav", "M1 Environment");
            En(table, "module.M2.nav", "M2 Entities");
            En(table, "module.M3.nav", "M3 Vegetation");
            En(table, "module.M4.nav", "M4 3D Grass");
            En(table, "module.M5.nav", "M5 Safe LOD");
            En(table, "module.M6.nav", "M6 Tracks");
            En(table, "module.M7.nav", "M7 Red Lines");
            En(table, "module.M1.suggestion",
                "Keep only one environment/weather overhaul; merge changes or disable M1 here.");
            En(table, "module.M2.suggestion",
                "Only one overhaul should control entity limits; disable the other entitymanager override.");
            En(table, "module.M3.suggestion",
                "Vegetation events conflict; merge both whitelist rules or keep one thinning mod.");
            En(table, "module.M4.suggestion",
                "Grass distance and density cannot stack; unify the grass preset first.");
            En(table, "module.M5.suggestion",
                "Keep non-combat LOD changes in one overhaul; disable the other LOD override.");
            En(table, "module.M6.suggestion",
                "Track limits belong to one fxmanager override; keep only one track-limit mod.");
            En(table, "module7.warning",
                "Module 7 is documentation only: never output files under resource/entity/fx/. "
                + "Many burning dynamic lights can sharply raise CPU/GPU load; keep one lighting overhaul.");

            En(table, "cli.usage", "Usage: GOHFrameTune [options]");
            En(table, "cli.help.header",
                "GOH FrameTune " + Product.AppVersion + " — by otto karius");
            En(table, "cli.help.options", "Options:");
            En(table, "cli.help.version", "--version                 Show version and author");
            En(table, "cli.help.help", "--help                    Show this help");
            En(table, "cli.help.lang", "--lang <zh-CN|en-US>      Interface and output language");
            En(table, "cli.help.preset", "--preset <light|medium|extreme>  Use a built-in preset");
            En(table, "cli.help.config", "--config <file>           Import strict JSON configuration");
            En(table, "cli.help.share_code", "--share-code <code>       Import a GOHFT1/GOHFT2 share code");
            En(table, "cli.help.game_dir", "--game-dir <dir>          Set the game root directory");
            En(table, "cli.help.output_dir", "--output-dir <dir>        Export to a custom directory");
            En(table, "cli.help.install", "--install-to-game-mods    Confirm install to <game>\\mods (default)");
            En(table, "cli.help.no_install", "--no-install-to-game-mods Export to a custom directory");
            En(table, "cli.help.mod_name", "--mod-name <name>         Set the mod folder name");
            En(table, "cli.help.display_name", "--display-name <name>     Set the in-game display name");
            En(table, "cli.help.description", "--description <text>      Set the mod description");
            En(table, "cli.help.dry_run", "--dry-run                 Generate a plan without writing");
            En(table, "cli.help.scan_conflicts", "--scan-conflicts          Scan local and Workshop conflicts");
            En(table, "cli.help.export_share_code", "--export-share-code       Print the share code");
            En(table, "cli.help.export_config", "--export-config <file>    Export strict JSON configuration");
            En(table, "cli.help.json", "--json                    Emit stable JSON");
            En(table, "cli.error", "Error: ");
            En(table, "cli.unknown_option", "Unknown option: ");
            En(table, "cli.missing_value", "Option requires a value: ");
            En(table, "cli.mutually_exclusive",
                "Choose only one configuration source: --preset, --config, or --share-code");
            En(table, "cli.both_install_modes",
                "Cannot install to game mods and export to a custom directory at the same time");
            En(table, "cli.install_and_output_conflict",
                "Cannot specify --install-to-game-mods and --output-dir at the same time");
            En(table, "cli.need_output_dir",
                "A custom export requires --output-dir");
            En(table, "cli.need_export_config", "--export-config requires a file path");
            En(table, "cli.exported_config", "Configuration exported: ");
            En(table, "cli.exported_share_code", "Share code: ");
            En(table, "cli.dry_run.done", "Dry run complete: ");
            En(table, "cli.dry_run.files", " outputs, ");
            En(table, "cli.dry_run.bytes", " bytes, nothing was written.");
            En(table, "cli.published", "Confirmed: ");
            En(table, "cli.publish.files", "Files: ");
            En(table, "cli.publish.hash", "Content tree SHA-256: ");
            En(table, "cli.publish.replaced", "Replaced an existing managed version.");
            En(table, "cli.publish.first", "First confirmation.");
            En(table, "cli.plan.mode", "dry-run");
            En(table, "cli.conflicts.summary", "Conflict scan: ");
            En(table, "cli.conflicts.planned", "planned");
            En(table, "cli.conflicts.scanned", "scanned");
            En(table, "cli.conflicts.found", "found");
            En(table, "cli.conflicts.mods", " conflicting mods");
            En(table, "cli.conflicts.item", " conflicts");
            En(table, "cli.conflicts.suggestion", "Suggestion: ");
            En(table, "cli.no_conflicts", "No exact M1-M6 path conflicts were found.");

            En(table, "conflict.title", "Conflict scan result");
            En(table, "conflict.none", "No exact M1-M6 path conflicts were found.");
            En(table, "conflict.summary",
                "Conflict scan: {0} planned paths, {1} scanned mods, {2} conflicting mods.");
            En(table, "conflict.warning", "Warning: ");
            En(table, "conflict.source.local", "Local");
            En(table, "conflict.source.workshop", "Steam Workshop");
            En(table, "conflict.source", "Source");
            En(table, "conflict.paths", "Conflict paths");
            En(table, "conflict.samples", "Sample paths");
            En(table, "conflict.count", "Conflict count");

            En(table, "audit.title", "Independent audit");
            En(table, "audit.passed", "Audit passed");
            En(table, "audit.failed", "Audit failed");
            En(table, "audit.checked_files", "Checked files");
            En(table, "audit.errors", "Errors");
            En(table, "audit.warnings", "Warnings");
            En(table, "audit.tree_hash", "Content tree SHA-256");
            En(table, "audit.no_errors", "No hard failures.");
            En(table, "audit.failed_summary", "Independent audit failed; confirmation was blocked.");
            En(table, "audit.manifest", "Manifest");
            En(table, "audit.mod_info", "mod.info");
            En(table, "audit.redline", "Safety red line");

            En(table, "error.config", "Invalid configuration: ");
            En(table, "error.game_dir", "Game directory not found: ");
            En(table, "error.pak", "Failed to read gamelogic.pak: ");
            En(table, "error.manifest", "Manifest error: ");
            En(table, "error.unsafe_path", "Unsafe path: ");
            En(table, "error.foreign_mod", "Target is not a managed GOH FrameTune mod: ");
            En(table, "error.audit", "Independent audit failed: ");
            En(table, "error.io", "File I/O failed: ");
            AddUiEnglish(table);
        }

        /// <summary>填充主窗体、对话框与运行日志的简体中文文本。</summary>
        /// <param name="table">目标字典。</param>
        private static void AddUiChinese(Dictionary<string, string> table)
        {
            Zh(table, "ui.workbench.title", "GOH FrameTune");
            Zh(table, "ui.workbench.subtitle", "《战争号令:地狱之门》性能优化 Mod 生成器");
            Zh(table, "ui.sidebar.presets", "预设方案");
            Zh(table, "ui.sidebar.modules", "模块导航");
            Zh(table, "ui.sidebar.tools", "工具");
            Zh(table, "ui.nav.readonly", "只读");
            Zh(table, "ui.statusbar.pak_readonly", "原版 PAK 只读保护已启用");
            Zh(table, "ui.statusbar.protection", "PAK 只读");

            Zh(table, "preset.light.tab", "轻度");
            Zh(table, "preset.medium.tab", "中度");
            Zh(table, "preset.extreme.tab", "极致");

            Zh(table, "version.checking", "正在验证游戏目录与版本…");
            Zh(table, "version.not_checked", "游戏目录尚未验证 · 点击自动检测");
            Zh(table, "version.verified", "{0} · {1} 已验证");
            Zh(table, "version.mismatch", "{0} · {1}（需要 {2}）");
            Zh(table, "version.notfound", "未找到游戏目录 · 请浏览");

            Zh(table, "tooltip.version", "显示游戏目录、gamelogic.pak 与版本验证状态。");
            Zh(table, "tooltip.main", "快捷键 Ctrl+G。staging 审计通过后才原子替换目标。");
            Zh(table, "tooltip.scan", "只读扫描本地 mods 与 Workshop 400750，不写入任何文件。");
            Zh(table, "tooltip.output_browse", "选择自定义导出目录。");
            Zh(table, "tooltip.language", "一键切换完整界面语言，保留全部输入与结果。");
            Zh(table, "tooltip.cleanup", "仅列出并删除带有效归属清单的本工具托管 Mod。");

            Zh(table, "button.scan_preflight", "扫描冲突 / 预检");
            Zh(table, "button.import_json.short", "导入 JSON");
            Zh(table, "button.export_json.short", "导出 JSON");
            Zh(table, "button.import_share_code.short", "导入分享码");
            Zh(table, "button.export_share_code.short", "导出分享码");
            Zh(table, "button.cleanup.short", "安全清理 Mod");

            Zh(table, "ui.install.title", "安装与输出");
            Zh(table, "ui.install.hint", "先确认写入目标，再编辑下方模块参数。");
            Zh(table, "ui.install.final_path", "最终写入路径");
            Zh(table, "ui.install.path_need_game", "（请先验证游戏目录）");
            Zh(table, "ui.install.path_need_output", "（请选择自定义输出目录）");
            Zh(table, "ui.install.path_invalid", "（路径包含非法字符）");

            Zh(table, "ui.summary.title", "实时构建预演摘要");
            Zh(table, "ui.summary.hint", "参数改动即时汇总；预检后显示精确文件数。");
            Zh(table, "ui.summary.mode", "模式");
            Zh(table, "ui.summary.modules", "模块");
            Zh(table, "ui.summary.path", "目标路径");
            Zh(table, "ui.summary.files", "输出预估");
            Zh(table, "ui.summary.hash", "内容树");
            Zh(table, "ui.summary.module_format", "已启用 {0}/6");
            Zh(table, "ui.summary.file_format", "{0} 个文件 · {1}");
            Zh(table, "ui.summary.not_preflighted", "未预检 · 点击扫描预检");
            Zh(table, "ui.summary.hash_pending", "确认后生成");

            Zh(table, "ui.conflict.title", "跨 Mod 冲突体检");
            Zh(table, "ui.conflict.hint", "本地 mods + Steam Workshop 400750");
            Zh(table, "ui.conflict.not_scanned", "未扫描");
            Zh(table, "ui.conflict.idle", "尚未扫描。");
            Zh(table, "ui.conflict.sources_idle", "本地 · Workshop 400750");
            Zh(table, "ui.conflict.none_yet", "尚无扫描结果。");
            Zh(table, "ui.conflict.clean", "无冲突");
            Zh(table, "ui.conflict.clean_detail", "未发现 M1–M6 精确路径冲突。");
            Zh(table, "ui.conflict.found", "{0} 个 Mod 冲突");
            Zh(table, "ui.conflict.warning_detail", "共 {0} 处路径冲突，请先处理再安装。");
            Zh(table, "ui.conflict.sources", "本地 {0} · Workshop {1} · 已扫描 {2} 个 Mod");
            Zh(table, "ui.conflict.hits", "处");

            Zh(table, "ui.log.title", "运行日志");
            Zh(table, "ui.log.hint", "所有写盘操作均先审计；失败自动回滚。");
            Zh(table, "ui.unit.items", "个");
            Zh(table, "ui.unit.seconds", "秒");

            Zh(table, "ui.m1.haze_ocean.title", "雾与水面");
            Zh(table, "ui.m1.haze_ocean.hint", "雾、水面与精确推远比例");
            Zh(table, "ui.m1.post", "后处理与画面特效");
            Zh(table, "ui.m1.post.hint", "关闭高成本效果；不改变武器与单位逻辑。");
            Zh(table, "ui.m1.keep_sound", "雨雪粒子保留声音；只移除屏幕可见粒子。");
            Zh(table, "ui.m1.weather", "天气粒子、风与轮廓光");
            Zh(table, "ui.m1.weather.hint", "可分别关闭风场与边缘光。");
            Zh(table, "ui.m1.weather.note",
                "关闭风场会同时归零环境风与细节风；轮廓光归零不影响光照方向。");
            Zh(table, "ui.m1.haze.slider_hint",
                "平滑推远使用 0–98% 线性比例，内部按 0.01 精确步长换算。");

            Zh(table, "label.disable_rain_fx", "关闭雨粒子（保留声音）");
            Zh(table, "label.disable_snow_fx", "关闭雪粒子（保留声音）");
            Zh(table, "label.disable_wind", "关闭风场 Wind");
            Zh(table, "label.disable_rim_light", "关闭边缘光 Rim Light");
            Zh(table, "label.include_west_wip", "包含 west/wip 环境文件");
            Zh(table, "label.shell_auto", "shell_auto 弹壳上限");
            Zh(table, "label.shell", "shell 弹壳上限");

            Zh(table, "ui.m2.hint", "九个实体组成对限制 + 两个裸 limit；mine 永久锁定。");
            Zh(table, "ui.m2.card_title", "实体组限制");
            Zh(table, "ui.m2.group_col", "实体组");
            Zh(table, "ui.m2.mp_col", "多人 MP");
            Zh(table, "ui.m2.sp_col", "单人 SP");
            Zh(table, "ui.m2.mine_lock", "mine = 9999 已锁定");
            Zh(table, "ui.m2.mine_hint", "地雷组上限为硬锁，界面不提供写入控件。");
            Zh(table, "ui.m2.shell_hint",
                "shell_auto 与 shell 使用单一裸 limit，不存在 MP/SP 配对。");
            Zh(table, "ui.m2.single_limit", "单值");

            Zh(table, "ui.m3.hint", "白名单删除概率，严格 0–99%；不会触碰作战单位。");
            Zh(table, "ui.m3.card_title", "删除概率与延迟");
            Zh(table, "ui.m3.prob_suffix", "删除概率");
            Zh(table, "ui.m3.prob_hint", "每档 1% 精确步长；滑块值与最终 JSON 数值一一对应。");
            Zh(table, "ui.m4.hint", "草地距离与密度；0–3500 m / 1–100%。");
            Zh(table, "ui.m4.card_title", "草地距离与密度");
            Zh(table, "ui.m4.note", "草地密度按 1% 精确步长换算，不会出现 ×100 失真。");
            Zh(table, "ui.m5.hint", "仅缩放 12 类安全装饰；14 类作战 LOD 始终锁定。");
            Zh(table, "ui.m5.card_title", "安全装饰 LOD");
            Zh(table, "ui.m5.lock_badge", "14 类作战 LOD 硬锁定");
            Zh(table, "ui.m5.lock_hint", "human / vehicle / tracer 等始终按原版距离渲染。");
            Zh(table, "ui.m5.lock_note", "锁定类只读展示，不写入任何覆盖参数。");
            Zh(table, "ui.m6.hint", "履带印数量与留存时间；上限 1000 / 30 秒。");
            Zh(table, "ui.m6.card_title", "履带印参数");
            Zh(table, "ui.m6.note", "履带印由 fxmanager 单点控制，避免与其它特效 Mod 叠加。");

            Zh(table, "ui.m7.hint", "高危红线说明 · 不提供任何写入开关");
            Zh(table, "ui.m7.card_title", "高危红线说明");
            Zh(table, "ui.m7.badge", "只读红线 · 禁止写入");
            Zh(table, "ui.m7.body",
                "模块 7 仅解释风险：resource/entity/fx/ 下的动态光源与燃烧特效"
                + "不在本工具任何输出范围内。");
            Zh(table, "ui.m7.rule",
                "红线：禁止生成 resource/entity/fx/ 下的任何文件；"
                + "一张地图只保留一个动态光源总览 Mod。");
            Zh(table, "ui.m7.readonly", "此页无开关、无输入框、无写入按钮。");

            Zh(table, "ui.module.desc.M1",
                "环境雾、后处理、天气粒子、风场、水面与新增 disable_wind / disable_rim_light。");
            Zh(table, "ui.module.desc.M2", "实体组上限与即时移除；mine=9999 锁定徽章。");
            Zh(table, "ui.module.desc.M3", "六类植被/岩石删除概率与兼容延迟模式。");
            Zh(table, "ui.module.desc.M4", "3D 草地距离与密度比例。");
            Zh(table, "ui.module.desc.M5", "12 类安全装饰 LOD；14 类作战 LOD 硬锁定。");
            Zh(table, "ui.module.desc.M6", "履带印数量与留存秒数。");
            Zh(table, "ui.module.desc.M7", "高危红线只读说明页：无任何写入开关。");

            Zh(table, "status.detected", "游戏目录与版本验证通过。");
            Zh(table, "status.detect_failed", "游戏目录检测失败。");
            Zh(table, "status.version_mismatch", "游戏版本不匹配，请确认 v1.069.0。");
            Zh(table, "status.imported", "配置已导入并应用。");
            Zh(table, "status.language_changed", "界面语言已切换，输入与结果已保留。");
            Zh(table, "status.share_copied", "GOHFT2 分享码已复制。");

            Zh(table, "error.detect_failed", "无法验证游戏目录");
            Zh(table, "error.no_game_dir", "尚未定位游戏目录");
            Zh(table, "error.no_game_dir_hint",
                "请先点击「自动检测」或「浏览」选择《战争号令:地狱之门》根目录。");
            Zh(table, "error.import_failed", "导入失败");
            Zh(table, "error.publish_failed", "生成或安装失败");
            Zh(table, "error.scan_failed", "预检失败");
            Zh(table, "error.copy_share", "无法复制分享码");

            Zh(table, "dialog.browse_game", "选择《战争号令:地狱之门》根目录");
            Zh(table, "dialog.browse_output", "选择 Mod 导出目录");
            Zh(table, "dialog.json.import_json.title", "导入严格 JSON");
            Zh(table, "dialog.json.import_json.desc",
                "粘贴完整配置 JSON。未知字段、缺字段或类型错误都会被拒绝。");
            Zh(table, "dialog.json.export_json.title", "导出严格 JSON");
            Zh(table, "dialog.json.export_json.desc",
                "只读格式，键已排序；可复制或保存为无 BOM UTF-8 文件。");
            Zh(table, "dialog.json.import_code.title", "导入 GOHFT2 / GOHFT1 分享码");
            Zh(table, "dialog.json.import_code.desc",
                "粘贴完整分享码。SHA-256 校验失败时不会修改当前配置。");
            Zh(table, "dialog.json.export_code.title", "导出 GOHFT2 分享码");
            Zh(table, "dialog.json.export_code.desc",
                "分享码只包含配置，不包含游戏文件或本机绝对路径。");
            Zh(table, "dialog.json.import", "导入");
            Zh(table, "dialog.json.copy", "复制");
            Zh(table, "dialog.json.load_file", "从文件读取...");
            Zh(table, "dialog.json.save_file", "保存到文件...");
            Zh(table, "dialog.json.file_filter",
                "分享码文本 (*.txt)|*.txt|所有文件 (*.*)|*.*");
            Zh(table, "dialog.json.privacy_hint",
                "分享码只包含配置；不包含游戏文件或本机绝对路径。");
            Zh(table, "dialog.json.import_hint",
                "粘贴后点击导入；校验失败不会修改当前配置。");
            Zh(table, "dialog.json.invalid_title", "内容无效");
            Zh(table, "dialog.json.copied", "已复制到剪贴板。");
            Zh(table, "dialog.json.copy_failed", "复制失败：");
            Zh(table, "dialog.json.file_too_large", "文件超过 4 MB 限制。");
            Zh(table, "dialog.json.file_loaded", "文件内容已载入，请确认后导入。");
            Zh(table, "dialog.json.read_failed", "读取文件失败");
            Zh(table, "dialog.json.write_failed", "写入文件失败");
            Zh(table, "dialog.json.saved", "已保存。");

            Zh(table, "dialog.publish.title", "操作已确认");
            Zh(table, "dialog.publish.subtitle", "原子审计已通过，目标目录已就绪。");
            Zh(table, "dialog.publish.target", "目标绝对路径");
            Zh(table, "dialog.publish.mode", "安装模式");
            Zh(table, "dialog.publish.files", "文件数");
            Zh(table, "dialog.publish.bytes", "总字节");
            Zh(table, "dialog.publish.hash", "内容树 SHA-256");
            Zh(table, "dialog.publish.replaced", "覆盖旧版");
            Zh(table, "dialog.publish.replaced_yes", "是，已安全替换托管版本");
            Zh(table, "dialog.publish.replaced_no", "否，首次确认");
            Zh(table, "dialog.publish.open", "打开目标目录");
            Zh(table, "dialog.publish.open_failed", "无法打开目标目录");

            Zh(table, "dialog.cleanup.title", "安全清理本工具 Mod");
            Zh(table, "dialog.cleanup.subtitle",
                "只显示归属清单有效且非链接的本工具目录；外源 Mod 自动跳过。");
            Zh(table, "dialog.cleanup.refresh", "刷新");
            Zh(table, "dialog.cleanup.remove", "删除所选托管 Mod");
            Zh(table, "dialog.cleanup.no_game", "请先验证游戏目录。");
            Zh(table, "dialog.cleanup.count", "发现 {0} 个托管 Mod · {1}");
            Zh(table, "dialog.cleanup.none_selected", "请至少勾选一个托管 Mod。");
            Zh(table, "dialog.cleanup.confirm_title", "二次确认删除");
            Zh(table, "dialog.cleanup.confirm",
                "将永久删除 {0} 个本工具托管的 Mod 目录。外源 Mod 不会被触碰。继续吗？");
            Zh(table, "dialog.cleanup.done", "已安全删除 {0} 个托管 Mod。");
            Zh(table, "dialog.cleanup.partial", "已删除 {0} 个，失败 {1} 个。");
            Zh(table, "dialog.cleanup.failed", "部分清理失败");

            Zh(table, "log.ready", "界面就绪；原版 PAK 仅只读访问。");
            Zh(table, "log.detecting", "正在自动检测游戏目录与版本...");
            Zh(table, "log.detected", "已匹配《战争号令:地狱之门》 {0}：{1}");
            Zh(table, "log.detect_failed", "游戏目录检测失败：");
            Zh(table, "log.version_mismatch", "检测到 {0}；需要 v1.069.0。");
            Zh(table, "log.preset_applied", "已应用预设：{0}。");
            Zh(table, "log.imported", "配置已通过严格校验并应用。");
            Zh(table, "log.module_selected", "已切换到 {0}。");
            Zh(table, "log.language_changed", "界面语言已切换。");
            Zh(table, "log.install_mode_game", "安装模式：游戏 mods 目录。");
            Zh(table, "log.install_mode_custom", "安装模式：自定义输出目录。");
            Zh(table, "log.scan_started", "开始只读预检与冲突扫描...");
            Zh(table, "log.scan_done", "预检完成：{0} 个文件，{1}；未写入任何文件。");
            Zh(table, "log.scan_failed", "预检失败：");
            Zh(table, "log.publish_started", "开始后台生成；确认通过后原子写入...");
            Zh(table, "log.publish_done", "已确认并写入 {0}（{1} 个文件）。");
            Zh(table, "log.publish_failed", "确认失败：");
            Zh(table, "log.busy", "已有后台任务正在运行，请稍候。");
            Zh(table, "log.share_copied", "GOHFT2 分享码已复制到剪贴板。");
            Zh(table, "log.cleanup_closed", "安全清理对话框已关闭。");

            // 批次 2：主题、设置、关于与安全原则。
            Zh(table, "theme.dark", "深海光学暗色");
            Zh(table, "theme.light", "晨雾光学浅色");
            Zh(table, "theme.dark.hint", "深色底与冷色高光，适合夜间与长时间调校。");
            Zh(table, "theme.light.hint", "雾白底与低对比边界，适合白天与投影环境。");
            Zh(table, "settings.title", "设置");
            Zh(table, "settings.language", "界面语言");
            Zh(table, "settings.language.hint", "切换语言会保留全部输入、预检与体检结果。");
            Zh(table, "settings.theme", "界面主题");
            Zh(table, "settings.theme.hint", "主题只改变界面配色，不影响任何 Mod 输出。");
            Zh(table, "settings.install_mode", "默认安装模式");
            Zh(table, "settings.default_install_mode", "默认安装模式偏好");
            Zh(table, "settings.default_install_mode.hint",
                "新建配置时默认选中；仍可在安装条中临时切换。");
            Zh(table, "settings.auto_scan_before_confirm", "确认前自动冲突提醒");
            Zh(table, "settings.auto_scan_before_confirm.hint",
                "开启后，点击确认前会先执行只读冲突扫描；不会写入任何文件。");
            Zh(table, "settings.open_mods", "一键打开 mods");
            Zh(table, "settings.open_mods.hint",
                "在资源管理器中打开 <游戏目录>\\mods；目录不存在时不会自动创建。");
            Zh(table, "settings.open_options_readonly", "只读打开 options.set");
            Zh(table, "settings.open_options_readonly.hint",
                "定位最新的本机 options.set 并以只读方式打开；绝不修改游戏设置。");
            Zh(table, "settings.game_dir", "游戏目录");
            Zh(table, "settings.output_dir", "自定义输出目录");
            Zh(table, "settings.paths.hint",
                "路径只影响本工具输出；原版游戏目录、真实 options.set 与备份目录始终只读。");
            Zh(table, "settings.paths.open_game", "打开游戏目录");
            Zh(table, "settings.paths.reset", "恢复默认路径");
            Zh(table, "settings.paths.need_game", "请先验证游戏目录。");
            Zh(table, "settings.save", "保存设置");
            Zh(table, "settings.saved", "设置已保存。");
            Zh(table, "settings.save_failed", "设置保存失败。");
            Zh(table, "settings.safety.title", "安全边界");
            Zh(table, "settings.safety.body",
                "本工具只写入带有效归属清单的托管输出；不修改游戏 PAK、真实 options.set、备份目录或 Python 黄金基线。");
            Zh(table, "tab.settings.general", "常规设置");
            Zh(table, "tab.settings.paths", "路径与安全");
            Zh(table, "tab.settings.about", "关于");
            Zh(table, "about.title", "关于 GOH FrameTune");
            Zh(table, "about.intro",
                "GOH FrameTune 是专为《战争号令:地狱之门》打造的可视化性能优化 Mod 生成工具。"
                + "通过无损读取原版游戏资源，按你的硬件与画质偏好生成独立、可审计、可随时清理的优化 Mod，"
                + "在不触碰原版文件与核心战斗平衡的前提下，稳定提升战场帧率。");
            Zh(table, "about.version", "版本");
            Zh(table, "about.author", "作者");
            Zh(table, "about.author.line", "作者：otto karius");
            Zh(table, "about.runtime", "运行环境");
            Zh(table, "about.safety.title", "四大安全原则");
            Zh(table, "about.safety.1.title", "原版只读");
            Zh(table, "about.safety.1.body",
                "原版游戏目录、真实 options.set、备份目录与 Python 黄金基线均只读，本工具绝不改写。");
            Zh(table, "about.safety.2.title", "原子写入");
            Zh(table, "about.safety.2.body",
                "所有输出先进入 staging，独立审计通过后才原子替换；失败自动回滚旧版本。");
            Zh(table, "about.safety.3.title", "托管归属");
            Zh(table, "about.safety.3.body",
                "只覆盖带有效归属清单的本工具目录；外源 Mod 一律跳过，绝不误删。");
            Zh(table, "about.safety.4.title", "零依赖可复现");
            Zh(table, "about.safety.4.body",
                "纯 .NET Framework 4.8 / C# 5 实现，零第三方依赖，输出稳定可复现。");
            Zh(table, "about.copy_diagnostics", "复制环境诊断信息");
            Zh(table, "about.copy_diagnostics.done", "环境诊断信息已复制。");
            Zh(table, "about.copy_diagnostics.failed", "无法复制环境诊断信息。");

            // 批次 2：赞赏支持。
            Zh(table, "button.sponsor", "赞赏支持");
            Zh(table, "button.sponsor.short", "赞赏支持");
            Zh(table, "sponsor.title", "赞赏支持");
            Zh(table, "sponsor.thanks",
                "感谢你使用 GOH FrameTune。若它为你节省了时间，欢迎通过微信赞赏支持后续维护。");
            Zh(table, "sponsor.wechat_only", "仅限微信赞赏；请使用微信扫描下方二维码。");
            Zh(table, "sponsor.qr_alt", "微信赞赏二维码");
            Zh(table, "sponsor.close", "关闭");

            // 批次 2：折叠安装条与日志工具。
            Zh(table, "install.bar.expand", "展开安装条");
            Zh(table, "install.bar.collapse", "收起安装条");
            Zh(table, "install.bar.change_target", "修改目标");
            Zh(table, "install.bar.summary", "安装目标：{0}");
            Zh(table, "install.bar.mode_game_mods", "游戏 mods");
            Zh(table, "install.bar.mode_custom", "自定义目录");
            Zh(table, "log.copy", "复制日志");
            Zh(table, "log.clear", "清空日志");
            Zh(table, "log.copied", "日志已复制到剪贴板。");
            Zh(table, "log.cleared", "日志已清空。");
            Zh(table, "log.copy_failed", "无法复制日志。");
            Zh(table, "log.empty", "暂无日志。");

            // 批次 2：自定义方案槽位。
            Zh(table, "profile.slot.title", "自定义方案槽位");
            Zh(table, "profile.slot.hint",
                "保存常用方案，最多 12 个；仅保存名称、分享码与保存时间。");
            Zh(table, "profile.slot.dropdown", "选择已保存方案");
            Zh(table, "profile.slot.empty", "尚未保存任何方案");
            Zh(table, "profile.slot.save", "保存当前方案");
            Zh(table, "profile.slot.save_title", "保存当前方案");
            Zh(table, "profile.slot.save_hint",
                "输入单行名称（最多 40 个字符）。分享码由当前配置生成，不包含本机路径。");
            Zh(table, "profile.slot.name", "方案名称");
            Zh(table, "profile.slot.name_placeholder", "例如：夜战高帧率");
            Zh(table, "profile.slot.name_required", "方案名称不能为空。");
            Zh(table, "profile.slot.name_too_long", "方案名称最多 40 个字符。");
            Zh(table, "profile.slot.duplicate", "已存在同名方案，请换一个名称。");
            Zh(table, "profile.slot.apply", "应用");
            Zh(table, "profile.slot.delete", "删除");
            Zh(table, "profile.slot.rename", "重命名");
            Zh(table, "profile.slot.rename_title", "重命名方案");
            Zh(table, "profile.slot.delete_title", "删除方案");
            Zh(table, "profile.slot.delete_confirm", "确定删除方案「{0}」吗？");
            Zh(table, "profile.slot.limit",
                "最多保存 12 个自定义方案槽位；请先删除一个。");
            Zh(table, "profile.slot.limit.short", "最多 12 个");
            Zh(table, "profile.slot.saved", "方案「{0}」已保存。");
            Zh(table, "profile.slot.deleted", "方案已删除。");
            Zh(table, "profile.slot.renamed", "方案已重命名。");
            Zh(table, "profile.slot.invalid_code", "该方案的分享码无效，已安全跳过。");
            Zh(table, "profile.slot.applied", "已应用方案「{0}」。");
            Zh(table, "profile.slot.save_failed", "无法保存方案。");

            // 批次 2：单模块重置与改动计数。
            Zh(table, "module.reset", "重置本模块");
            Zh(table, "module.reset.confirm", "将本模块恢复为当前预设的默认值，继续吗？");
            Zh(table, "module.reset.done", "已重置本模块。");
            Zh(table, "module.reset.tooltip", "只重置当前模块，不影响其它模块。");
            Zh(table, "module.changed_count", "已改 {0} 项");
            Zh(table, "module.unchanged", "与预设一致");

            // 批次 2：M7 只读风险说明。
            Zh(table, "m7.title", "M7 高危红线");
            Zh(table, "m7.subtitle", "只读风险说明；本工具不会写入以下任何路径。");
            Zh(table, "m7.factor.lights.title", "动态点光源");
            Zh(table, "m7.factor.lights.body",
                "大量燃烧、爆炸与枪口动态光会显著增加 CPU/GPU 压力。");
            Zh(table, "m7.factor.fx.title", "燃烧与粒子特效");
            Zh(table, "m7.factor.fx.body",
                "resource/entity/fx/ 下的燃烧与粒子特效不在本工具输出范围内。");
            Zh(table, "m7.factor.overdraw.title", "半透明过绘制");
            Zh(table, "m7.factor.overdraw.body",
                "烟尘、火焰与镜头光叠加时会放大填充率开销，低端显卡尤其明显。");
            Zh(table, "m7.advice",
                "建议：一张地图只保留一个动态光源总览 Mod，并优先降低阴影与后处理。");
            Zh(table, "m7.readonly_note", "本页无开关、无输入框、无写入按钮。");
            Zh(table, "m7.path_redline", "红线路径：resource/entity/fx/");

            // 批次 2：本机 options.set 只读画质瓶颈体检。
            Zh(table, "diag.title", "本机 options.set 画质瓶颈体检");
            Zh(table, "diag.subtitle", "只读分析当前游戏的视频设置，不修改 options.set。");
            Zh(table, "diag.scan", "开始只读体检");
            Zh(table, "diag.rescan", "重新体检");
            Zh(table, "diag.readonly_badge", "只读 · 不写入");
            Zh(table, "diag.source", "配置来源");
            Zh(table, "diag.profile", "Profile");
            Zh(table, "diag.adapter", "显卡");
            Zh(table, "diag.resolution", "分辨率");
            Zh(table, "diag.window_mode", "窗口模式");
            Zh(table, "diag.found", "已找到 options.set");
            Zh(table, "diag.not_found", "未找到 options.set");
            Zh(table, "diag.not_found.hint",
                "请先启动一次游戏，或确认 Documents\\my games\\gates of hell\\profiles 存在。");
            Zh(table, "diag.error", "读取失败");
            Zh(table, "diag.no_items", "没有可评估的画质项。");
            Zh(table, "diag.summary", "高 {0} · 中 {1} · 良好 {2}");
            Zh(table, "diag.summary.high", "高瓶颈");
            Zh(table, "diag.summary.medium", "中等");
            Zh(table, "diag.summary.good", "良好");
            Zh(table, "diag.severity.good", "良好");
            Zh(table, "diag.severity.medium", "中等");
            Zh(table, "diag.severity.high", "高");
            Zh(table, "diag.current", "当前值");
            Zh(table, "diag.recommendation", "建议");
            Zh(table, "diag.value_missing", "未设置");
            Zh(table, "diag.value_on", "开启");
            Zh(table, "diag.value_off", "关闭");
            Zh(table, "diag.copy", "复制体检报告");
            Zh(table, "diag.copy.done", "体检报告已复制。");
            Zh(table, "diag.copy.failed", "无法复制体检报告。");
            Zh(table, "diag.last_checked", "上次体检：{0}");
            Zh(table, "diag.never_checked", "尚未体检");
            Zh(table, "diag.item.not_present", "该节点未出现，按安全/未知处理。");
            Zh(table, "diag.item.antialiasing.title", "抗锯齿");
            Zh(table, "diag.item.antialiasing.advice",
                "8x/4x 对 GPU 填充率压力很大；建议 2x 或关闭。");
            Zh(table, "diag.item.ssao.title", "SSAO 环境光遮蔽");
            Zh(table, "diag.item.ssao.advice",
                "high/ultra 开销明显；建议 medium 或关闭。");
            Zh(table, "diag.item.water_quality.title", "水面质量");
            Zh(table, "diag.item.water_quality.advice",
                "high/ultra 会增加水面着色成本；建议 medium 或 low。");
            Zh(table, "diag.item.bump_type.title", "法线/视差");
            Zh(table, "diag.item.bump_type.advice",
                "parallax 需要更多采样；建议 bump 或 none。");
            Zh(table, "diag.item.shadow.title", "阴影");
            Zh(table, "diag.item.shadow.advice",
                "ultra/high 阴影会增加 CPU/GPU 开销；建议 medium 或 low。");
            Zh(table, "diag.item.rim_light.title", "轮廓光");
            Zh(table, "diag.item.rim_light.advice",
                "轮廓光会增加额外光照计算；帧率紧张时建议关闭。");
            Zh(table, "diag.item.specular.title", "高光");
            Zh(table, "diag.item.specular.advice",
                "高光会增加材质计算；帧率紧张时建议关闭。");
            Zh(table, "diag.item.dof.title", "景深");
            Zh(table, "diag.item.dof.advice", "景深非 0 会增加后处理开销；建议设为 0。");
            Zh(table, "diag.item.glow.title", "辉光");
            Zh(table, "diag.item.glow.advice", "辉光非 0 会增加后处理开销；建议设为 0。");
            Zh(table, "diag.item.grass.title", "3D 草地");
            Zh(table, "diag.item.grass.advice",
                "3D 草地非 0 会显著增加绘制调用；建议设为 0。");
            Zh(table, "diag.item.vertical_sync.title", "垂直同步");
            Zh(table, "diag.item.vertical_sync.advice",
                "垂直同步会限制帧率并增加输入延迟；竞技场景建议关闭。");
            Zh(table, "diag.item.detail.title", "细节等级");
            Zh(table, "diag.item.detail.advice",
                "detail_above_medium/high 会增加场景细节；建议 medium 或 low。");
            Zh(table, "diag.item.model_quality.title", "模型质量");
            Zh(table, "diag.item.model_quality.advice",
                "high/ultra 会增加几何与绘制开销；建议 medium 或 low。");
            Zh(table, "diag.item.fx_quality.title", "特效质量");
            Zh(table, "diag.item.fx_quality.advice",
                "high/ultra 会增加粒子与特效开销；建议 medium 或 low。");

            // 批次 1：检测更新与按需联网说明。
            Zh(table, "about.check_update", "检测更新");
            Zh(table, "about.checking_update", "正在检测...");
            Zh(table, "about.open_github", "GitHub 仓库");
            Zh(table, "update.card.title", "版本更新");
            Zh(table, "update.card.hint",
                "核心功能完全离线；仅在点击「检测更新」时通过 HTTPS 只读查询 GitHub Releases。");
            Zh(table, "update.status.idle", "尚未检测 · 点击下方「检测更新」查看新版本");
            Zh(table, "update.status.checking", "正在连接 GitHub Releases 检测更新...");
            Zh(table, "update.status.up_to_date", "已是最新版本：v{0}");
            Zh(table, "update.status.available", "发现新版本：v{0}（当前 v{1}）");
            Zh(table, "update.status.error", "检测更新失败");
            Zh(table, "update.published_at", "发布时间：{0}");
            Zh(table, "update.notes", "更新内容");
            Zh(table, "update.notes.empty", "（该版本未填写更新说明）");
            Zh(table, "update.sha256", "官方 SHA-256：{0}");
            Zh(table, "update.open_release", "打开发布页");
            Zh(table, "update.download_setup", "下载安装版");
            Zh(table, "update.download_portable", "下载便携版");
            Zh(table, "update.open_url_failed", "无法打开链接：{0}");
            Zh(table, "update.open_url_blocked",
                "出于安全原因，已阻止打开非受信任的 GitHub HTTPS 链接。");
            Zh(table, "update.err.no_release", "仓库暂无正式发布的 Release 版本。");
            Zh(table, "update.err.rate_limit",
                "GitHub API 访问受限，请稍后重试或点击「打开发布页」。");
            Zh(table, "update.err.http",
                "GitHub 返回 HTTP {0}，请稍后重试或直接打开发布页。");
            Zh(table, "update.err.timeout",
                "连接 GitHub 超时，请检查网络设置或直接打开发布页。");
            Zh(table, "update.err.network", "无法连接 GitHub：{0}");
            Zh(table, "update.err.unsafe_url",
                "已拦截不安全的非 HTTPS 或非 GitHub 白名单响应地址。");
            Zh(table, "update.err.too_large", "更新响应体超过安全上限，已中止。");
            Zh(table, "update.err.parse", "GitHub 更新响应解析失败：{0}");
            Zh(table, "update.err.bad_version", "无法识别远端版本号：{0}");
            Zh(table, "update.err.unknown", "检测更新时发生异常：{0}");
        }

        /// <summary>填充主窗体、对话框与运行日志的英文文本。</summary>
        /// <param name="table">目标字典。</param>
        private static void AddUiEnglish(Dictionary<string, string> table)
        {
            En(table, "ui.workbench.title", "GOH FrameTune");
            En(table, "ui.workbench.subtitle",
                "Performance mod generator for Call to Arms - Gates of Hell: Ostfront");
            En(table, "ui.sidebar.presets", "Presets");
            En(table, "ui.sidebar.modules", "Modules");
            En(table, "ui.sidebar.tools", "Tools");
            En(table, "ui.nav.readonly", "VIEW");
            En(table, "ui.statusbar.pak_readonly", "Original PAK read-only protection enabled");
            En(table, "ui.statusbar.protection", "PAK READ-ONLY");

            En(table, "preset.light.tab", "Light");
            En(table, "preset.medium.tab", "Medium");
            En(table, "preset.extreme.tab", "Extreme");

            En(table, "version.checking", "Verifying game folder and version…");
            En(table, "version.not_checked", "Game folder not verified · Auto-detect");
            En(table, "version.verified", "{0} · {1} verified");
            En(table, "version.mismatch", "{0} · {1} (requires {2})");
            En(table, "version.notfound", "Game folder not found · Browse");

            En(table, "tooltip.version",
                "Shows the game folder, gamelogic.pak and version verification state.");
            En(table, "tooltip.main",
                "Ctrl+G. The target is replaced atomically only after staging audit passes.");
            En(table, "tooltip.scan",
                "Read-only scan of local mods and Workshop 400750; nothing is written.");
            En(table, "tooltip.output_browse", "Choose a custom export folder.");
            En(table, "tooltip.language",
                "Switch the complete UI language while preserving every input and result.");
            En(table, "tooltip.cleanup",
                "Lists and removes only this tool's managed mods with a valid manifest.");

            En(table, "button.scan_preflight", "Scan conflicts / Preflight");
            En(table, "button.import_json.short", "Import JSON");
            En(table, "button.export_json.short", "Export JSON");
            En(table, "button.import_share_code.short", "Import Share Code");
            En(table, "button.export_share_code.short", "Export Share Code");
            En(table, "button.cleanup.short", "Clean Managed Mods");

            En(table, "ui.install.title", "Install & Output");
            En(table, "ui.install.hint",
                "Confirm the write target first, then edit module parameters below.");
            En(table, "ui.install.final_path", "Final path");
            En(table, "ui.install.path_need_game", "(verify the game folder first)");
            En(table, "ui.install.path_need_output", "(choose a custom output folder)");
            En(table, "ui.install.path_invalid", "(path contains invalid characters)");

            En(table, "ui.summary.title", "Live Build Preview");
            En(table, "ui.summary.hint",
                "Live totals; preflight adds exact counts.");
            En(table, "ui.summary.mode", "Mode");
            En(table, "ui.summary.modules", "Modules");
            En(table, "ui.summary.path", "Target path");
            En(table, "ui.summary.files", "Output estimate");
            En(table, "ui.summary.hash", "Tree");
            En(table, "ui.summary.module_format", "{0}/6 enabled");
            En(table, "ui.summary.file_format", "{0} files · {1}");
            En(table, "ui.summary.not_preflighted", "Not preflighted · Scan to estimate");
            En(table, "ui.summary.hash_pending", "Generated after confirmation");

            En(table, "ui.conflict.title", "Cross-mod Conflict Check");
            En(table, "ui.conflict.hint", "Local mods + Steam Workshop 400750");
            En(table, "ui.conflict.not_scanned", "Not scanned");
            En(table, "ui.conflict.idle", "Not scanned yet.");
            En(table, "ui.conflict.sources_idle", "Local · Workshop 400750");
            En(table, "ui.conflict.none_yet", "No scan results yet.");
            En(table, "ui.conflict.clean", "No conflicts");
            En(table, "ui.conflict.clean_detail", "No exact M1–M6 path conflicts were found.");
            En(table, "ui.conflict.found", "{0} mod conflicts");
            En(table, "ui.conflict.warning_detail",
                "{0} path conflicts; resolve them before installing.");
            En(table, "ui.conflict.sources", "Local {0} · Workshop {1} · {2} mods scanned");
            En(table, "ui.conflict.hits", "hits");

            En(table, "ui.log.title", "Run Log");
            En(table, "ui.log.hint", "Audited writes; automatic rollback.");
            En(table, "ui.unit.items", "items");
            En(table, "ui.unit.seconds", "sec");

            En(table, "ui.m1.haze_ocean.title", "Haze & Ocean");
            En(table, "ui.m1.haze_ocean.hint", "Haze, ocean and precise push ratio");
            En(table, "ui.m1.post", "Post-processing & Screen FX");
            En(table, "ui.m1.post.hint",
                "Disable costly effects without changing weapon or unit logic.");
            En(table, "ui.m1.keep_sound", "Rain/snow keep audio; only visible particles are removed.");
            En(table, "ui.m1.weather", "Weather Particles, Wind & Rim Light");
            En(table, "ui.m1.weather.hint", "Wind and rim light can be disabled independently.");
            En(table, "ui.m1.weather.note",
                "Disabling wind zeroes ambient and detail wind; rim light does not change light direction.");
            En(table, "ui.m1.haze.slider_hint",
                "Smooth push uses a 0–98% linear ratio mapped with exact 0.01 steps.");

            En(table, "label.disable_rain_fx", "Disable rain particles (keep audio)");
            En(table, "label.disable_snow_fx", "Disable snow particles (keep audio)");
            En(table, "label.disable_wind", "Disable wind");
            En(table, "label.disable_rim_light", "Disable rim light");
            En(table, "label.include_west_wip", "Include west/wip environment files");
            En(table, "label.shell_auto", "shell_auto shell limit");
            En(table, "label.shell", "shell shell limit");

            En(table, "ui.m2.hint",
                "Nine paired entity limits plus two bare limits; mine is permanently locked.");
            En(table, "ui.m2.card_title", "Entity Limits");
            En(table, "ui.m2.group_col", "Entity group");
            En(table, "ui.m2.mp_col", "Multiplayer MP");
            En(table, "ui.m2.sp_col", "Single-player SP");
            En(table, "ui.m2.mine_lock", "mine = 9999 locked");
            En(table, "ui.m2.mine_hint",
                "The mine cap is hard-locked; the UI exposes no write control.");
            En(table, "ui.m2.shell_hint",
                "shell_auto and shell use a single bare limit rather than MP/SP pairs.");
            En(table, "ui.m2.single_limit", "single");

            En(table, "ui.m3.hint",
                "Whitelisted delete probabilities, strictly 0–99%; combat units are untouched.");
            En(table, "ui.m3.card_title", "Probabilities & Delay");
            En(table, "ui.m3.prob_suffix", "delete probability");
            En(table, "ui.m3.prob_hint",
                "Exact 1% steps; slider values map one-to-one to final JSON values.");
            En(table, "ui.m4.hint", "Grass distance and density; 0–3500 m / 1–100%.");
            En(table, "ui.m4.card_title", "Grass Distance & Density");
            En(table, "ui.m4.note",
                "Grass density is converted with exact 1% steps, never distorted by ×100.");
            En(table, "ui.m5.hint",
                "Only 12 safe decor classes scale; all 14 combat LOD classes stay locked.");
            En(table, "ui.m5.card_title", "Safe Decor LOD");
            En(table, "ui.m5.lock_badge", "14 combat LOD classes hard-locked");
            En(table, "ui.m5.lock_hint",
                "human / vehicle / tracer and peers always keep original distances.");
            En(table, "ui.m5.lock_note", "Locked classes are read-only and never overridden.");
            En(table, "ui.m6.hint", "Track mark count and lifetime; caps 1000 / 30 seconds.");
            En(table, "ui.m6.card_title", "Track Mark Limits");
            En(table, "ui.m6.note",
                "Track marks are controlled only through fxmanager to avoid stacking.");

            En(table, "ui.m7.hint", "High-risk red-line notes · no write switches");
            En(table, "ui.m7.card_title", "High-risk Red-line Notice");
            En(table, "ui.m7.badge", "READ-ONLY RED LINE · NO WRITES");
            En(table, "ui.m7.body",
                "Module 7 explains risk only: dynamic lights and burning FX under "
                + "resource/entity/fx/ are outside every output this tool produces.");
            En(table, "ui.m7.rule",
                "Red line: never generate any file under resource/entity/fx/; keep one "
                + "dynamic-lighting overhaul per map.");
            En(table, "ui.m7.readonly",
                "This page has no switch, no input field and no write button.");

            En(table, "ui.module.desc.M1",
                "Haze, post FX, weather particles, wind, ocean and new disable_wind / disable_rim_light.");
            En(table, "ui.module.desc.M2",
                "Entity limits and instant removal; mine=9999 lock badge.");
            En(table, "ui.module.desc.M3",
                "Six whitelisted vegetation/rock delete probabilities and delay mode.");
            En(table, "ui.module.desc.M4", "3D grass distance and density ratio.");
            En(table, "ui.module.desc.M5",
                "12 safe decor LOD classes; 14 combat LOD classes hard-locked.");
            En(table, "ui.module.desc.M6", "Track mark count and lifetime.");
            En(table, "ui.module.desc.M7",
                "High-risk read-only red-line page with no write switches.");

            En(table, "status.detected", "Game folder and version verified.");
            En(table, "status.detect_failed", "Game folder detection failed.");
            En(table, "status.version_mismatch",
                "Game version mismatch; v1.069.0 is required.");
            En(table, "status.imported", "Configuration imported and applied.");
            En(table, "status.language_changed",
                "Language switched; inputs and results are preserved.");
            En(table, "status.share_copied", "GOHFT2 share code copied.");

            En(table, "error.detect_failed", "Unable to verify game folder");
            En(table, "error.no_game_dir", "Game folder not located");
            En(table, "error.no_game_dir_hint",
                "Use Auto-detect or Browse to choose the Call to Arms - Gates of Hell: Ostfront root folder.");
            En(table, "error.import_failed", "Import failed");
            En(table, "error.publish_failed", "Generate or install failed");
            En(table, "error.scan_failed", "Preflight failed");
            En(table, "error.copy_share", "Unable to copy share code");

            En(table, "dialog.browse_game",
                "Choose the Call to Arms - Gates of Hell: Ostfront root folder");
            En(table, "dialog.browse_output", "Choose the mod export folder");
            En(table, "dialog.json.import_json.title", "Import Strict JSON");
            En(table, "dialog.json.import_json.desc",
                "Paste a complete configuration JSON. Unknown, missing or mistyped fields are rejected.");
            En(table, "dialog.json.export_json.title", "Export Strict JSON");
            En(table, "dialog.json.export_json.desc",
                "Read-only canonical output with sorted keys; copy or save as BOM-free UTF-8.");
            En(table, "dialog.json.import_code.title", "Import GOHFT2 / GOHFT1 Share Code");
            En(table, "dialog.json.import_code.desc",
                "Paste a complete code. A failed SHA-256 check never modifies the current configuration.");
            En(table, "dialog.json.export_code.title", "Export GOHFT2 Share Code");
            En(table, "dialog.json.export_code.desc",
                "Share codes contain configuration only, never game files or absolute local paths.");
            En(table, "dialog.json.import", "Import");
            En(table, "dialog.json.copy", "Copy");
            En(table, "dialog.json.load_file", "Load from file...");
            En(table, "dialog.json.save_file", "Save to file...");
            En(table, "dialog.json.file_filter",
                "Share code text (*.txt)|*.txt|All files (*.*)|*.*");
            En(table, "dialog.json.privacy_hint",
                "Share codes contain configuration only, never game files or absolute local paths.");
            En(table, "dialog.json.import_hint",
                "Paste, then import. A failed validation never changes the current configuration.");
            En(table, "dialog.json.invalid_title", "Invalid content");
            En(table, "dialog.json.copied", "Copied to clipboard.");
            En(table, "dialog.json.copy_failed", "Copy failed: ");
            En(table, "dialog.json.file_too_large", "File exceeds the 4 MB limit.");
            En(table, "dialog.json.file_loaded", "File loaded. Review it before importing.");
            En(table, "dialog.json.read_failed", "Unable to read file");
            En(table, "dialog.json.write_failed", "Unable to write file");
            En(table, "dialog.json.saved", "Saved.");

            En(table, "dialog.publish.title", "Action Confirmed");
            En(table, "dialog.publish.subtitle",
                "Atomic audit passed and the target folder is ready.");
            En(table, "dialog.publish.target", "Absolute target");
            En(table, "dialog.publish.mode", "Install mode");
            En(table, "dialog.publish.files", "Files");
            En(table, "dialog.publish.bytes", "Total bytes");
            En(table, "dialog.publish.hash", "Content tree SHA-256");
            En(table, "dialog.publish.replaced", "Replaced existing");
            En(table, "dialog.publish.replaced_yes", "Yes, replaced a managed version");
            En(table, "dialog.publish.replaced_no", "No, first confirmation");
            En(table, "dialog.publish.open", "Open target folder");
            En(table, "dialog.publish.open_failed", "Unable to open target folder");

            En(table, "dialog.cleanup.title", "Safely Remove Managed Mods");
            En(table, "dialog.cleanup.subtitle",
                "Only non-link folders with a valid manifest are listed; foreign mods are skipped.");
            En(table, "dialog.cleanup.refresh", "Refresh");
            En(table, "dialog.cleanup.remove", "Remove selected mods");
            En(table, "dialog.cleanup.no_game", "Verify the game folder first.");
            En(table, "dialog.cleanup.count", "Found {0} managed mods · {1}");
            En(table, "dialog.cleanup.none_selected", "Select at least one managed mod.");
            En(table, "dialog.cleanup.confirm_title", "Confirm removal");
            En(table, "dialog.cleanup.confirm",
                "Permanently remove {0} managed mod folders? Foreign mods are never touched.");
            En(table, "dialog.cleanup.done", "Safely removed {0} managed mods.");
            En(table, "dialog.cleanup.partial", "Removed {0}; {1} failed.");
            En(table, "dialog.cleanup.failed", "Partial cleanup failed");

            En(table, "log.ready", "UI ready; the original PAK is opened read-only.");
            En(table, "log.detecting", "Auto-detecting game folder and version...");
            En(table, "log.detected",
                "Matched Call to Arms - Gates of Hell: Ostfront {0}: {1}");
            En(table, "log.detect_failed", "Game folder detection failed: ");
            En(table, "log.version_mismatch", "Detected {0}; v1.069.0 is required.");
            En(table, "log.preset_applied", "Preset applied: {0}.");
            En(table, "log.imported", "Configuration passed strict validation and was applied.");
            En(table, "log.module_selected", "Switched to {0}.");
            En(table, "log.language_changed", "Interface language switched.");
            En(table, "log.install_mode_game", "Install mode: game mods folder.");
            En(table, "log.install_mode_custom", "Install mode: custom output folder.");
            En(table, "log.scan_started", "Starting read-only preflight and conflict scan...");
            En(table, "log.scan_done",
                "Preflight complete: {0} files, {1}; nothing was written.");
            En(table, "log.scan_failed", "Preflight failed: ");
            En(table, "log.publish_started", "Starting background generation; writing atomically after confirmation...");
            En(table, "log.publish_done", "Confirmed and wrote to {0} ({1} files).");
            En(table, "log.publish_failed", "Confirmation failed: ");
            En(table, "log.busy", "Another background task is running. Please wait.");
            En(table, "log.share_copied", "GOHFT2 share code copied to the clipboard.");
            En(table, "log.cleanup_closed", "Managed-mod cleanup dialog closed.");

            // 批次 2：主题、设置、关于与安全原则。
            En(table, "theme.dark", "Deep Sea Optical Dark");
            En(table, "theme.light", "Morning Mist Optical Light");
            En(table, "theme.dark.hint",
                "Dark surfaces with cool highlights, suited to night and long tuning sessions.");
            En(table, "theme.light.hint",
                "Mist-white surfaces with low-contrast borders, suited to daylight and projectors.");
            En(table, "settings.title", "Settings");
            En(table, "settings.language", "Interface language");
            En(table, "settings.language.hint",
                "Switching language preserves all inputs, preflight results and diagnostic results.");
            En(table, "settings.theme", "Interface theme");
            En(table, "settings.theme.hint",
                "The theme only changes interface colors and never affects mod output.");
            En(table, "settings.install_mode", "Default install mode");
            En(table, "settings.default_install_mode", "Default install mode preference");
            En(table, "settings.default_install_mode.hint",
                "Preselected for new configurations; the install bar can still switch it temporarily.");
            En(table, "settings.auto_scan_before_confirm",
                "Automatically check conflicts before confirmation");
            En(table, "settings.auto_scan_before_confirm.hint",
                "When enabled, a read-only conflict scan runs before confirmation; no files are written.");
            En(table, "settings.open_mods", "Open mods folder");
            En(table, "settings.open_mods.hint",
                "Opens <game>\\mods in Explorer; a missing folder is never created automatically.");
            En(table, "settings.open_options_readonly", "Open options.set read-only");
            En(table, "settings.open_options_readonly.hint",
                "Locates the latest local options.set and opens it read-only; game settings are never modified.");
            En(table, "settings.game_dir", "Game folder");
            En(table, "settings.output_dir", "Custom output folder");
            En(table, "settings.paths.hint",
                "Paths affect only this tool's output; the original game folder, real options.set and backup folders stay read-only.");
            En(table, "settings.paths.open_game", "Open game folder");
            En(table, "settings.paths.reset", "Reset paths");
            En(table, "settings.paths.need_game", "Verify the game folder first.");
            En(table, "settings.save", "Save settings");
            En(table, "settings.saved", "Settings saved.");
            En(table, "settings.save_failed", "Unable to save settings.");
            En(table, "settings.safety.title", "Safety boundaries");
            En(table, "settings.safety.body",
                "This tool writes only managed output with a valid manifest; it never modifies the game PAK, real options.set, backup folders or the Python golden baseline.");
            En(table, "tab.settings.general", "General");
            En(table, "tab.settings.paths", "Paths & Safety");
            En(table, "tab.settings.about", "About");
            En(table, "about.title", "About GOH FrameTune");
            En(table, "about.intro",
                "GOH FrameTune is a visual performance mod generator built for Call to Arms - Gates of Hell: Ostfront. "
                + "It reads vanilla game assets non-destructively to build standalone, auditable, and safely removable "
                + "optimization mods—delivering smoother frame rates in battle without altering original game files or combat balance.");
            En(table, "about.version", "Version");
            En(table, "about.author", "Author");
            En(table, "about.author.line", "Author: otto karius");
            En(table, "about.runtime", "Runtime");
            En(table, "about.safety.title", "Four safety principles");
            En(table, "about.safety.1.title", "Original files stay read-only");
            En(table, "about.safety.1.body",
                "The original game folder, real options.set, backup folders and Python golden baseline are read-only and never rewritten.");
            En(table, "about.safety.2.title", "Atomic writes");
            En(table, "about.safety.2.body",
                "All output goes to staging first; the target is replaced atomically only after independent audit passes, and failures roll back.");
            En(table, "about.safety.3.title", "Managed ownership");
            En(table, "about.safety.3.body",
                "Only this tool's folders with a valid manifest are replaced; foreign mods are skipped and never deleted.");
            En(table, "about.safety.4.title", "Zero dependencies, reproducible");
            En(table, "about.safety.4.body",
                "Implemented with .NET Framework 4.8 / C# 5 only, with zero third-party dependencies and reproducible output.");
            En(table, "about.copy_diagnostics", "Copy environment diagnostics");
            En(table, "about.copy_diagnostics.done", "Environment diagnostics copied.");
            En(table, "about.copy_diagnostics.failed", "Unable to copy environment diagnostics.");

            // 批次 2：赞赏支持。
            En(table, "button.sponsor", "Support");
            En(table, "button.sponsor.short", "Support");
            En(table, "sponsor.title", "Support the Project");
            En(table, "sponsor.thanks",
                "Thank you for using GOH FrameTune. If it saved you time, a WeChat tip helps support future maintenance.");
            En(table, "sponsor.wechat_only",
                "WeChat tips only; scan the QR code below with WeChat.");
            En(table, "sponsor.qr_alt", "WeChat support QR code");
            En(table, "sponsor.close", "Close");

            // 批次 2：折叠安装条与日志工具。
            En(table, "install.bar.expand", "Expand install bar");
            En(table, "install.bar.collapse", "Collapse install bar");
            En(table, "install.bar.change_target", "Change target");
            En(table, "install.bar.summary", "Install target: {0}");
            En(table, "install.bar.mode_game_mods", "Game mods");
            En(table, "install.bar.mode_custom", "Custom folder");
            En(table, "log.copy", "Copy log");
            En(table, "log.clear", "Clear log");
            En(table, "log.copied", "Log copied to clipboard.");
            En(table, "log.cleared", "Log cleared.");
            En(table, "log.copy_failed", "Unable to copy log.");
            En(table, "log.empty", "No log entries yet.");

            // 批次 2：自定义方案槽位。
            En(table, "profile.slot.title", "Custom profile slots");
            En(table, "profile.slot.hint",
                "Save frequently used setups, up to 12; only names, share codes and save times are stored.");
            En(table, "profile.slot.dropdown", "Choose a saved profile");
            En(table, "profile.slot.empty", "No saved profiles yet");
            En(table, "profile.slot.save", "Save current profile");
            En(table, "profile.slot.save_title", "Save Current Profile");
            En(table, "profile.slot.save_hint",
                "Enter a single-line name (40 characters max). The share code is generated from the current configuration and contains no local paths.");
            En(table, "profile.slot.name", "Profile name");
            En(table, "profile.slot.name_placeholder", "e.g. Night Battle High FPS");
            En(table, "profile.slot.name_required", "Profile name cannot be empty.");
            En(table, "profile.slot.name_too_long",
                "Profile name must be 40 characters or fewer.");
            En(table, "profile.slot.duplicate",
                "A profile with this name already exists; choose another name.");
            En(table, "profile.slot.apply", "Apply");
            En(table, "profile.slot.delete", "Delete");
            En(table, "profile.slot.rename", "Rename");
            En(table, "profile.slot.rename_title", "Rename Profile");
            En(table, "profile.slot.delete_title", "Delete Profile");
            En(table, "profile.slot.delete_confirm", "Delete profile \"{0}\"?");
            En(table, "profile.slot.limit",
                "Up to 12 custom profile slots; delete one first.");
            En(table, "profile.slot.limit.short", "Up to 12");
            En(table, "profile.slot.saved", "Profile \"{0}\" saved.");
            En(table, "profile.slot.deleted", "Profile deleted.");
            En(table, "profile.slot.renamed", "Profile renamed.");
            En(table, "profile.slot.invalid_code",
                "This profile has an invalid share code and was skipped safely.");
            En(table, "profile.slot.applied", "Applied profile \"{0}\".");
            En(table, "profile.slot.save_failed", "Unable to save profile.");

            // 批次 2：单模块重置与改动计数。
            En(table, "module.reset", "Reset this module");
            En(table, "module.reset.confirm",
                "Reset this module to the current preset defaults?");
            En(table, "module.reset.done", "This module was reset.");
            En(table, "module.reset.tooltip",
                "Resets only the current module without affecting others.");
            En(table, "module.changed_count", "{0} changed");
            En(table, "module.unchanged", "Matches preset");

            // 批次 2：M7 只读风险说明。
            En(table, "m7.title", "M7 High-risk Red Lines");
            En(table, "m7.subtitle",
                "Read-only risk notes; this tool never writes any of the paths below.");
            En(table, "m7.factor.lights.title", "Dynamic point lights");
            En(table, "m7.factor.lights.body",
                "Many burning, explosion and muzzle dynamic lights sharply raise CPU/GPU load.");
            En(table, "m7.factor.fx.title", "Burning & particle FX");
            En(table, "m7.factor.fx.body",
                "Burning and particle FX under resource/entity/fx/ are outside this tool's output scope.");
            En(table, "m7.factor.overdraw.title", "Transparent overdraw");
            En(table, "m7.factor.overdraw.body",
                "Stacked smoke, fire and lens flare amplify fill-rate cost, especially on low-end GPUs.");
            En(table, "m7.advice",
                "Advice: keep one dynamic-lighting overhaul per map and lower shadows and post-processing first.");
            En(table, "m7.readonly_note",
                "This page has no switch, no input field and no write button.");
            En(table, "m7.path_redline", "Red-line path: resource/entity/fx/");

            // 批次 2：本机 options.set 只读画质瓶颈体检。
            En(table, "diag.title", "Local options.set Bottleneck Check");
            En(table, "diag.subtitle",
                "Read-only analysis of the game's current video settings; options.set is never modified.");
            En(table, "diag.scan", "Run read-only check");
            En(table, "diag.rescan", "Check again");
            En(table, "diag.readonly_badge", "READ-ONLY · NO WRITES");
            En(table, "diag.source", "Source");
            En(table, "diag.profile", "Profile");
            En(table, "diag.adapter", "GPU");
            En(table, "diag.resolution", "Resolution");
            En(table, "diag.window_mode", "Window mode");
            En(table, "diag.found", "options.set found");
            En(table, "diag.not_found", "options.set not found");
            En(table, "diag.not_found.hint",
                "Launch the game once, or verify Documents\\my games\\gates of hell\\profiles exists.");
            En(table, "diag.error", "Read failed");
            En(table, "diag.no_items", "No assessable video settings.");
            En(table, "diag.summary", "High {0} · Medium {1} · Good {2}");
            En(table, "diag.summary.high", "High");
            En(table, "diag.summary.medium", "Medium");
            En(table, "diag.summary.good", "Good");
            En(table, "diag.severity.good", "Good");
            En(table, "diag.severity.medium", "Medium");
            En(table, "diag.severity.high", "High");
            En(table, "diag.current", "Current");
            En(table, "diag.recommendation", "Advice");
            En(table, "diag.value_missing", "Not set");
            En(table, "diag.value_on", "On");
            En(table, "diag.value_off", "Off");
            En(table, "diag.copy", "Copy check report");
            En(table, "diag.copy.done", "Check report copied.");
            En(table, "diag.copy.failed", "Unable to copy check report.");
            En(table, "diag.last_checked", "Last checked: {0}");
            En(table, "diag.never_checked", "Not checked yet");
            En(table, "diag.item.not_present",
                "This node is absent and is treated as safe/unknown.");
            En(table, "diag.item.antialiasing.title", "Anti-aliasing");
            En(table, "diag.item.antialiasing.advice",
                "8x/4x heavily pressures GPU fill rate; use 2x or off.");
            En(table, "diag.item.ssao.title", "SSAO");
            En(table, "diag.item.ssao.advice",
                "high/ultra is costly; use medium or off.");
            En(table, "diag.item.water_quality.title", "Water quality");
            En(table, "diag.item.water_quality.advice",
                "high/ultra raises water shading cost; use medium or low.");
            En(table, "diag.item.bump_type.title", "Bump/parallax");
            En(table, "diag.item.bump_type.advice",
                "parallax needs more samples; use bump or none.");
            En(table, "diag.item.shadow.title", "Shadows");
            En(table, "diag.item.shadow.advice",
                "ultra/high shadows raise CPU/GPU cost; use medium or low.");
            En(table, "diag.item.rim_light.title", "Rim light");
            En(table, "diag.item.rim_light.advice",
                "Rim light adds extra lighting work; turn it off when frame rate is tight.");
            En(table, "diag.item.specular.title", "Specular");
            En(table, "diag.item.specular.advice",
                "Specular adds material work; turn it off when frame rate is tight.");
            En(table, "diag.item.dof.title", "Depth of field");
            En(table, "diag.item.dof.advice",
                "Non-zero DOF adds post-processing cost; set it to 0.");
            En(table, "diag.item.glow.title", "Glow");
            En(table, "diag.item.glow.advice",
                "Non-zero glow adds post-processing cost; set it to 0.");
            En(table, "diag.item.grass.title", "3D grass");
            En(table, "diag.item.grass.advice",
                "Non-zero 3D grass sharply increases draw calls; set it to 0.");
            En(table, "diag.item.vertical_sync.title", "V-Sync");
            En(table, "diag.item.vertical_sync.advice",
                "V-Sync caps frame rate and adds input latency; turn it off for competitive play.");
            En(table, "diag.item.detail.title", "Detail level");
            En(table, "diag.item.detail.advice",
                "detail_above_medium/high adds scene detail; use medium or low.");
            En(table, "diag.item.model_quality.title", "Model quality");
            En(table, "diag.item.model_quality.advice",
                "high/ultra adds geometry and draw cost; use medium or low.");
            En(table, "diag.item.fx_quality.title", "FX quality");
            En(table, "diag.item.fx_quality.advice",
                "high/ultra adds particle and effect cost; use medium or low.");

            // 批次 1：检测更新与按需联网说明。
            En(table, "about.check_update", "Check for updates");
            En(table, "about.checking_update", "Checking...");
            En(table, "about.open_github", "GitHub repo");
            En(table, "update.card.title", "Updates");
            En(table, "update.card.hint",
                "Core features work offline; HTTPS queries GitHub Releases read-only only when you click Check.");
            En(table, "update.status.idle",
                "Not checked yet · Click Check for updates below");
            En(table, "update.status.checking", "Checking GitHub Releases...");
            En(table, "update.status.up_to_date", "Up to date: v{0}");
            En(table, "update.status.available", "Update available: v{0} (current v{1})");
            En(table, "update.status.error", "Update check failed");
            En(table, "update.published_at", "Published: {0}");
            En(table, "update.notes", "Release notes");
            En(table, "update.notes.empty", "(No release notes provided)");
            En(table, "update.sha256", "Official SHA-256: {0}");
            En(table, "update.open_release", "Open release page");
            En(table, "update.download_setup", "Download Setup");
            En(table, "update.download_portable", "Download Portable");
            En(table, "update.open_url_failed", "Unable to open URL: {0}");
            En(table, "update.open_url_blocked",
                "Blocked an untrusted or non-HTTPS link for safety.");
            En(table, "update.err.no_release",
                "No published GitHub Releases were found yet.");
            En(table, "update.err.rate_limit",
                "GitHub API rate limit reached; try again later or open the release page.");
            En(table, "update.err.http",
                "GitHub returned HTTP {0}; try again later or open the release page.");
            En(table, "update.err.timeout",
                "Connection to GitHub timed out; check your network or open the release page.");
            En(table, "update.err.network", "Unable to reach GitHub: {0}");
            En(table, "update.err.unsafe_url",
                "Blocked an unsafe non-HTTPS or non-GitHub URL.");
            En(table, "update.err.too_large",
                "Update response exceeded the safety size limit.");
            En(table, "update.err.parse",
                "Failed to parse GitHub release response: {0}");
            En(table, "update.err.bad_version",
                "Unrecognized remote release version: {0}");
            En(table, "update.err.unknown",
                "Unexpected error while checking for updates: {0}");
        }
    }
}
