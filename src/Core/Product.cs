using System;

namespace GohFrameTune.Core
{
    /// <summary>
    /// 产品级固定元数据；所有界面、清单与分享码均从这里读取，避免多处硬编码漂移。
    /// </summary>
    public static class Product
    {
        /// <summary>产品显示名称。</summary>
        public const string AppName = "GOH FrameTune";

        /// <summary>作者标识。</summary>
        public const string AppAuthor = "by otto karius";

        /// <summary>语义化产品版本。</summary>
        public const string AppVersion = "2.2.3";

        /// <summary>程序集文件版本，供 Windows 文件属性显示。</summary>
        public const string AssemblyFileVersion = "2.2.3.0";

        /// <summary>项目 GitHub 仓库地址。</summary>
        public const string GitHubRepoUrl =
            "https://github.com/otto-karius/GOH_FrameTune";

        /// <summary>项目 GitHub Releases 发布页地址。</summary>
        public const string GitHubReleasesPageUrl =
            "https://github.com/otto-karius/GOH_FrameTune/releases";

        /// <summary>GitHub 最新正式版 Release 的只读 API 地址。</summary>
        public const string GitHubLatestReleaseApiUrl =
            "https://api.github.com/repos/otto-karius/GOH_FrameTune/releases/latest";

        /// <summary>GitHub 官方最新正式版 Release 网页地址；API 限流时的只读降级入口。</summary>
        public const string GitHubLatestReleaseWebUrl =
            GitHubReleasesPageUrl + "/latest";

        /// <summary>GitHub 官方 Releases Atom 订阅地址；用于只读补充发布时间与更新说明。</summary>
        public const string GitHubReleasesAtomUrl =
            GitHubRepoUrl + "/releases.atom";

        /// <summary>第二版分享码前缀，载荷为 schema_version=2 的规范 JSON。</summary>
        public const string ShareCodePrefixV2 = "GOHFT2:";

        /// <summary>第一版分享码前缀，仅用于向下兼容解码。</summary>
        public const string ShareCodePrefixV1 = "GOHFT1:";

        /// <summary>本工具写入模组根目录的归属清单文件名。</summary>
        public const string ManifestFileName = ".goh_frametune_manifest.json";
    }
}
