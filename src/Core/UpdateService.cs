using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;

namespace GohFrameTune.Core
{
    /// <summary>更新检测的最终状态。</summary>
    public enum UpdateCheckStatus
    {
        /// <summary>当前版本已是远端最新正式版。</summary>
        UpToDate,

        /// <summary>发现高于当前版本的正式版。</summary>
        UpdateAvailable,

        /// <summary>检测失败；具体原因见 ErrorMessage。</summary>
        Error
    }

    /// <summary>
    /// 仅供更新检测使用的只读字节抓取委托；测试与批次 2 可注入替代实现，
    /// 生产默认实现为 <see cref="UpdateService.DefaultFetchBytes"/>。
    /// </summary>
    /// <param name="url">绝对 HTTPS 地址。</param>
    /// <param name="headers">请求头；允许为 null。</param>
    /// <param name="timeoutMs">连接与读写超时毫秒数。</param>
    /// <param name="maxBytes">响应体最大字节数。</param>
    /// <returns>完整响应字节。</returns>
    public delegate byte[] UpdateFetchBytes(
        string url, IDictionary<string, string> headers, int timeoutMs, int maxBytes);

    /// <summary>
    /// 仅供更新检测使用的只读重定向解析委托；生产默认实现为
    /// <see cref="UpdateService.DefaultResolveRedirectLocation"/>，
    /// 测试可注入离线替代实现以完全避免真实网络请求。
    /// </summary>
    /// <param name="url">绝对 HTTPS 地址。</param>
    /// <param name="headers">请求头；允许为 null。</param>
    /// <param name="timeoutMs">连接与读写超时毫秒数。</param>
    /// <returns>首个白名单 HTTPS 跳转绝对地址；服务端直接返回 200 时返回 null。</returns>
    public delegate string UpdateResolveRedirectLocation(
        string url, IDictionary<string, string> headers, int timeoutMs);

    /// <summary>
    /// 严格语义化版本解析结果；支持可选 v/V 前缀与 -prerelease 后缀。
    /// </summary>
    public sealed class ParsedSemVer
    {
        private readonly ReadOnlyCollection<string> _prereleaseParts;

        /// <summary>使用已校验的主次修订号与预发布标识构造。</summary>
        /// <param name="major">主版本号。</param>
        /// <param name="minor">次版本号。</param>
        /// <param name="patch">修订号。</param>
        /// <param name="prereleaseParts">预发布标识列表；无预发布时为 null 或空。</param>
        internal ParsedSemVer(
            int major, int minor, int patch, IList<string> prereleaseParts)
        {
            Major = major;
            Minor = minor;
            Patch = patch;
            List<string> copy = new List<string>();
            if (prereleaseParts != null)
            {
                for (int index = 0; index < prereleaseParts.Count; index++)
                {
                    copy.Add(prereleaseParts[index]);
                }
            }
            _prereleaseParts = new ReadOnlyCollection<string>(copy);
            StringBuilder builder = new StringBuilder();
            builder.Append(major.ToString(CultureInfo.InvariantCulture));
            builder.Append('.');
            builder.Append(minor.ToString(CultureInfo.InvariantCulture));
            builder.Append('.');
            builder.Append(patch.ToString(CultureInfo.InvariantCulture));
            if (copy.Count > 0)
            {
                builder.Append('-');
                builder.Append(string.Join(".", copy.ToArray()));
            }
            Normalized = builder.ToString();
        }

        /// <summary>主版本号。</summary>
        public int Major { get; private set; }

        /// <summary>次版本号。</summary>
        public int Minor { get; private set; }

        /// <summary>修订号。</summary>
        public int Patch { get; private set; }

        /// <summary>预发布标识的只读列表；正式版为空。</summary>
        public ReadOnlyCollection<string> PrereleaseParts
        {
            get { return _prereleaseParts; }
        }

        /// <summary>去除 v/V 前缀后的规范三段版本文本。</summary>
        public string Normalized { get; private set; }

        /// <summary>
        /// 严格解析可选 v/V 前缀、x.y.z 与 -prerelease；任何未知字符返回 false。
        /// </summary>
        /// <param name="raw">原始版本文本。</param>
        /// <param name="parsed">解析结果；失败时为 null。</param>
        /// <returns>解析成功时返回 true。</returns>
        public static bool TryParseSemVer(string raw, out ParsedSemVer parsed)
        {
            parsed = null;
            if (string.IsNullOrEmpty(raw))
            {
                return false;
            }
            string text = raw;
            if (text[0] == 'v' || text[0] == 'V')
            {
                text = text.Substring(1);
            }
            if (text.Length == 0)
            {
                return false;
            }

            string core;
            string prerelease;
            int dash = text.IndexOf('-');
            if (dash >= 0)
            {
                core = text.Substring(0, dash);
                prerelease = text.Substring(dash + 1);
                if (prerelease.Length == 0)
                {
                    return false;
                }
            }
            else
            {
                core = text;
                prerelease = string.Empty;
            }

            string[] numbers = core.Split('.');
            if (numbers.Length != 3)
            {
                return false;
            }
            int major;
            int minor;
            int patch;
            if (!TryParseCoreNumber(numbers[0], out major)
                || !TryParseCoreNumber(numbers[1], out minor)
                || !TryParseCoreNumber(numbers[2], out patch))
            {
                return false;
            }

            List<string> parts = new List<string>();
            if (prerelease.Length > 0)
            {
                string[] rawParts = prerelease.Split('.');
                for (int index = 0; index < rawParts.Length; index++)
                {
                    if (!IsValidPrereleasePart(rawParts[index]))
                    {
                        return false;
                    }
                    parts.Add(rawParts[index]);
                }
            }
            parsed = new ParsedSemVer(major, minor, patch, parts);
            return true;
        }

        /// <summary>
        /// 比较两个语义化版本；left 大于 right 返回正数，相等返回 0，小于返回负数。
        /// 非法输入抛出 ArgumentException，null 输入抛出 ArgumentNullException。
        /// </summary>
        /// <param name="left">左版本。</param>
        /// <param name="right">右版本。</param>
        /// <returns>比较结果。</returns>
        public static int CompareSemVer(string left, string right)
        {
            ParsedSemVer leftParsed = ParseRequired(left, "left");
            ParsedSemVer rightParsed = ParseRequired(right, "right");
            int comparison = leftParsed.Major.CompareTo(rightParsed.Major);
            if (comparison != 0)
            {
                return comparison;
            }
            comparison = leftParsed.Minor.CompareTo(rightParsed.Minor);
            if (comparison != 0)
            {
                return comparison;
            }
            comparison = leftParsed.Patch.CompareTo(rightParsed.Patch);
            if (comparison != 0)
            {
                return comparison;
            }
            return ComparePrerelease(leftParsed._prereleaseParts, rightParsed._prereleaseParts);
        }

        /// <summary>解析必需版本；非法时抛出带参数名的 ArgumentException。</summary>
        private static ParsedSemVer ParseRequired(string raw, string paramName)
        {
            if (raw == null)
            {
                throw new ArgumentNullException(paramName);
            }
            ParsedSemVer parsed;
            if (!TryParseSemVer(raw, out parsed))
            {
                throw new ArgumentException(
                    "版本号不是合法的语义化版本：" + raw, paramName);
            }
            return parsed;
        }

        /// <summary>解析单个核心数字，拒绝空值、前导零与 int 溢出。</summary>
        private static bool TryParseCoreNumber(string value, out int number)
        {
            number = 0;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }
            if (value.Length > 1 && value[0] == '0')
            {
                return false;
            }
            long accumulator = 0L;
            for (int index = 0; index < value.Length; index++)
            {
                char current = value[index];
                if (current < '0' || current > '9')
                {
                    return false;
                }
                accumulator = (accumulator * 10L) + (current - '0');
                if (accumulator > int.MaxValue)
                {
                    return false;
                }
            }
            number = (int)accumulator;
            return true;
        }

        /// <summary>校验预发布标识仅含字母、数字与连字符；纯数字不允许前导零。</summary>
        private static bool IsValidPrereleasePart(string part)
        {
            if (string.IsNullOrEmpty(part))
            {
                return false;
            }
            bool numeric = true;
            for (int index = 0; index < part.Length; index++)
            {
                char current = part[index];
                bool digit = current >= '0' && current <= '9';
                bool letter = (current >= 'a' && current <= 'z')
                    || (current >= 'A' && current <= 'Z');
                if (!digit && !letter && current != '-')
                {
                    return false;
                }
                if (!digit)
                {
                    numeric = false;
                }
            }
            if (numeric && part.Length > 1 && part[0] == '0')
            {
                return false;
            }
            return true;
        }

        /// <summary>按 SemVer 优先级比较预发布标识列表。</summary>
        private static int ComparePrerelease(
            ReadOnlyCollection<string> left, ReadOnlyCollection<string> right)
        {
            if (left.Count == 0 && right.Count == 0)
            {
                return 0;
            }
            // 正式版严格大于同主次修订号的任何预发布版。
            if (left.Count == 0)
            {
                return 1;
            }
            if (right.Count == 0)
            {
                return -1;
            }
            int shared = left.Count < right.Count ? left.Count : right.Count;
            for (int index = 0; index < shared; index++)
            {
                int comparison = CompareIdentifier(left[index], right[index]);
                if (comparison != 0)
                {
                    return comparison;
                }
            }
            return left.Count.CompareTo(right.Count);
        }

        /// <summary>比较单个预发布标识：纯数字按数值，其余按 ASCII 序。</summary>
        private static int CompareIdentifier(string left, string right)
        {
            bool leftNumeric = IsNumericIdentifier(left);
            bool rightNumeric = IsNumericIdentifier(right);
            if (leftNumeric && rightNumeric)
            {
                // 合法纯数字无前导零，故位数多者数值更大。
                if (left.Length != right.Length)
                {
                    return left.Length.CompareTo(right.Length);
                }
                return string.CompareOrdinal(left, right);
            }
            if (leftNumeric)
            {
                return -1;
            }
            if (rightNumeric)
            {
                return 1;
            }
            return string.CompareOrdinal(left, right);
        }

        /// <summary>判断标识是否为纯数字。</summary>
        private static bool IsNumericIdentifier(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }
            for (int index = 0; index < value.Length; index++)
            {
                if (value[index] < '0' || value[index] > '9')
                {
                    return false;
                }
            }
            return true;
        }
    }

    /// <summary>GitHub Release 中的单个附件信息。</summary>
    public sealed class ReleaseAssetInfo
    {
        /// <summary>创建空附件信息，供反序列化与测试使用。</summary>
        public ReleaseAssetInfo()
        {
            Name = string.Empty;
            DownloadUrl = string.Empty;
        }

        /// <summary>使用名称、下载直链与体积构造附件信息。</summary>
        /// <param name="name">附件文件名。</param>
        /// <param name="downloadUrl">已验证的 HTTPS 下载直链。</param>
        /// <param name="size">附件字节数；未知时为 0。</param>
        public ReleaseAssetInfo(string name, string downloadUrl, long size)
        {
            Name = name == null ? string.Empty : name;
            DownloadUrl = downloadUrl == null ? string.Empty : downloadUrl;
            Size = size;
        }

        /// <summary>附件文件名。</summary>
        public string Name { get; set; }

        /// <summary>已验证的 HTTPS 下载直链。</summary>
        public string DownloadUrl { get; set; }

        /// <summary>附件字节数；未知时为 0。</summary>
        public long Size { get; set; }
    }

    /// <summary>一次更新检测的完整、只读结果模型。</summary>
    public sealed class UpdateCheckResult
    {
        /// <summary>创建带安全默认值的空结果。</summary>
        public UpdateCheckResult()
        {
            Status = UpdateCheckStatus.Error;
            CurrentVersion = string.Empty;
            LatestVersion = string.Empty;
            TagName = string.Empty;
            ReleaseName = string.Empty;
            ReleaseUrl = Product.GitHubReleasesPageUrl;
            PublishedAt = string.Empty;
            Notes = string.Empty;
            Sha256Text = null;
            SetupAsset = null;
            PortableAsset = null;
            Assets = new ReadOnlyCollection<ReleaseAssetInfo>(
                new List<ReleaseAssetInfo>());
            ErrorMessage = string.Empty;
        }

        /// <summary>最终检测状态。</summary>
        public UpdateCheckStatus Status { get; set; }

        /// <summary>当前程序版本（规范化三段文本）。</summary>
        public string CurrentVersion { get; set; }

        /// <summary>远端版本（规范化三段文本）；解析失败时为原始 tag。</summary>
        public string LatestVersion { get; set; }

        /// <summary>GitHub Release 的原始 tag_name。</summary>
        public string TagName { get; set; }

        /// <summary>Release 展示名称；缺失时回退 tag_name。</summary>
        public string ReleaseName { get; set; }

        /// <summary>可信的 Release 页面地址；异常时回退固定发布页。</summary>
        public string ReleaseUrl { get; set; }

        /// <summary>GitHub published_at 原始文本。</summary>
        public string PublishedAt { get; set; }

        /// <summary>Release 更新说明正文。</summary>
        public string Notes { get; set; }

        /// <summary>官方 .sha256 文本；仅在发现新版本且拉取成功时非 null。</summary>
        public string Sha256Text { get; set; }

        /// <summary>首个匹配的 *_Setup.exe 附件；没有时为 null。</summary>
        public ReleaseAssetInfo SetupAsset { get; set; }

        /// <summary>首个匹配的 *_Portable.zip 附件；没有时为 null。</summary>
        public ReleaseAssetInfo PortableAsset { get; set; }

        /// <summary>全部通过 HTTPS 白名单校验的附件。</summary>
        public ReadOnlyCollection<ReleaseAssetInfo> Assets { get; set; }

        /// <summary>失败时的本地化清晰提示；成功时为空。</summary>
        public string ErrorMessage { get; set; }
    }

    /// <summary>
    /// 纯手动、只读的 GitHub Releases 更新检测服务。
    /// 不在静态构造函数或任何后台位置发起联网；只有显式调用 CheckLatest 才执行 HTTP GET，
    /// 且绝不下载或写盘任何 .exe / .zip。
    /// </summary>
    public static class UpdateService
    {
        /// <summary>默认连接与读写超时，单位毫秒。</summary>
        public const int DefaultTimeoutMs = 10000;

        /// <summary>GitHub Releases API JSON 响应体安全上限：2 MB。</summary>
        public const int MaxApiResponseBytes = 2 * 1024 * 1024;

        /// <summary>.sha256 校验文本安全上限：4 KB。</summary>
        public const int MaxSha256ResponseBytes = 4 * 1024;

        /// <summary>单次检测允许的最大重定向跳数。</summary>
        public const int MaxRedirectCount = 5;

        /// <summary>官方网页与 Atom 订阅响应的安全上限：512 KB。</summary>
        public const int MaxWebResponseBytes = 512 * 1024;

        private const string ApiAccept = "application/vnd.github+json";
        private const string WebAccept = "text/html";
        private const string AtomAccept =
            "application/atom+xml, application/xml;q=0.9, */*;q=0.8";
        private const string ReleaseTagMarker = "/releases/tag/";

        /// <summary>精确匹配本项目 Release 下载路径的 href。</summary>
        private static readonly Regex ExactDownloadHrefPattern = new Regex(
            "href=\"(/otto-karius/GOH_FrameTune/releases/download/[^\"]+)\"",
            RegexOptions.CultureInvariant);

        /// <summary>通用匹配任意仓库 Release 下载路径的 href，作为精确匹配的兜底。</summary>
        private static readonly Regex GenericDownloadHrefPattern = new Regex(
            "href=\"(/[^\"]+/releases/download/[^\"]+)\"",
            RegexOptions.CultureInvariant);

        private static readonly Regex AtomEntryPattern = new Regex(
            "<entry\\b[^>]*>(.*?)</entry>",
            RegexOptions.Singleline | RegexOptions.CultureInvariant);

        private static readonly Regex AtomUpdatedPattern = new Regex(
            "<updated\\b[^>]*>(.*?)</updated>",
            RegexOptions.Singleline | RegexOptions.CultureInvariant
                | RegexOptions.IgnoreCase);

        private static readonly Regex AtomTitlePattern = new Regex(
            "<title\\b[^>]*>(.*?)</title>",
            RegexOptions.Singleline | RegexOptions.CultureInvariant
                | RegexOptions.IgnoreCase);

        private static readonly Regex AtomContentPattern = new Regex(
            "<content\\b[^>]*>(.*?)</content>",
            RegexOptions.Singleline | RegexOptions.CultureInvariant
                | RegexOptions.IgnoreCase);

        /// <summary>
        /// 判断地址是否为可信的 GitHub HTTPS 直链：
        /// 仅允许 https、非空 Host、无空白/控制字符、无 userinfo，
        /// 且 Host 严格等于 api.github.com / github.com 或安全地以 .githubusercontent.com 结尾。
        /// </summary>
        /// <param name="url">待校验地址。</param>
        /// <returns>安全时返回 true。</returns>
        public static bool IsSafeGitHubHttpsUrl(string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return false;
            }
            for (int index = 0; index < url.Length; index++)
            {
                char current = url[index];
                if (char.IsWhiteSpace(current) || char.IsControl(current))
                {
                    return false;
                }
            }
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri))
            {
                return false;
            }
            if (!string.Equals(
                uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            if (string.IsNullOrEmpty(uri.Host))
            {
                return false;
            }
            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                return false;
            }
            string host = uri.Host.ToLowerInvariant();
            if (string.Equals(host, "api.github.com", StringComparison.Ordinal)
                || string.Equals(host, "github.com", StringComparison.Ordinal))
            {
                return true;
            }
            // 必须有前导点，确保 evilgithubusercontent.com 之类的域名无法绕过。
            return host.EndsWith(".githubusercontent.com", StringComparison.Ordinal);
        }

        /// <summary>
        /// 默认只读抓取实现：启用 TLS 1.2/1.3，手动处理最多 5 跳重定向，
        /// 逐跳校验 HTTPS GitHub 白名单，并严格限制响应体字节数。
        /// </summary>
        /// <param name="url">初始绝对 HTTPS 地址。</param>
        /// <param name="headers">请求头；允许为 null。</param>
        /// <param name="timeoutMs">超时毫秒数；非正数时使用默认值。</param>
        /// <param name="maxBytes">响应体最大字节数；必须为正数。</param>
        /// <returns>完整响应字节。</returns>
        public static byte[] DefaultFetchBytes(
            string url, IDictionary<string, string> headers, int timeoutMs, int maxBytes)
        {
            if (!IsSafeGitHubHttpsUrl(url))
            {
                throw new SecurityException("已拦截不安全的非 HTTPS 或非 GitHub 白名单地址。");
            }
            if (maxBytes <= 0)
            {
                throw new ArgumentOutOfRangeException("maxBytes");
            }
            if (timeoutMs <= 0)
            {
                timeoutMs = DefaultTimeoutMs;
            }
            EnableModernTls();

            Uri current = new Uri(url, UriKind.Absolute);
            int redirects = 0;
            while (true)
            {
                HttpWebRequest request = CreateRequest(current, headers, timeoutMs);
                HttpWebResponse response = null;
                try
                {
                    response = (HttpWebResponse)request.GetResponse();
                    int status = (int)response.StatusCode;
                    if (IsRedirectStatus(status))
                    {
                        string location = response.Headers["Location"];
                        if (string.IsNullOrWhiteSpace(location))
                        {
                            throw new WebException(
                                "GitHub 重定向缺少 Location 响应头。",
                                WebExceptionStatus.ProtocolError);
                        }
                        Uri next;
                        if (!Uri.TryCreate(current, location, out next)
                            || !IsSafeGitHubHttpsUrl(next.AbsoluteUri))
                        {
                            throw new SecurityException(
                                "已拦截不安全的非 HTTPS 或非 GitHub 白名单重定向地址。");
                        }
                        redirects++;
                        if (redirects > MaxRedirectCount)
                        {
                            throw new WebException(
                                "GitHub 重定向次数超过安全上限。",
                                WebExceptionStatus.ProtocolError);
                        }
                        current = next;
                        continue;
                    }
                    if (status < 200 || status > 299)
                    {
                        throw new WebException(
                            "GitHub 返回 HTTP " + status.ToString(CultureInfo.InvariantCulture),
                            WebExceptionStatus.ProtocolError);
                    }
                    return ReadResponseBody(response, maxBytes);
                }
                finally
                {
                    if (response != null)
                    {
                        response.Close();
                    }
                }
            }
        }

        /// <summary>
        /// 生产默认重定向解析实现：发起一次只读 GET，禁止自动跟随，仅返回首个
        /// 白名单 HTTPS 跳转地址；官方网页直接返回 200 时返回 null。
        /// 不读取、不下载发布页正文，避免为解析一个 tag 而拉取大网页。
        /// </summary>
        /// <param name="url">初始绝对 HTTPS 地址。</param>
        /// <param name="headers">请求头；允许为 null。</param>
        /// <param name="timeoutMs">超时毫秒数；非正数时使用默认值。</param>
        /// <returns>重定向绝对地址；直接返回 200 时返回 null。</returns>
        public static string DefaultResolveRedirectLocation(
            string url, IDictionary<string, string> headers, int timeoutMs)
        {
            if (!IsSafeGitHubHttpsUrl(url))
            {
                throw new SecurityException("已拦截不安全的非 HTTPS 或非 GitHub 白名单地址。");
            }
            if (timeoutMs <= 0)
            {
                timeoutMs = DefaultTimeoutMs;
            }
            EnableModernTls();

            Uri current = new Uri(url, UriKind.Absolute);
            HttpWebRequest request = CreateRequest(current, headers, timeoutMs);
            HttpWebResponse response = null;
            try
            {
                response = (HttpWebResponse)request.GetResponse();
                int status = (int)response.StatusCode;
                if (IsRedirectStatus(status))
                {
                    string location = response.Headers["Location"];
                    if (string.IsNullOrWhiteSpace(location))
                    {
                        throw new WebException(
                            "GitHub 重定向缺少 Location 响应头。",
                            WebExceptionStatus.ProtocolError);
                    }
                    Uri next;
                    if (!Uri.TryCreate(current, location, out next)
                        || !IsSafeGitHubHttpsUrl(next.AbsoluteUri))
                    {
                        throw new SecurityException(
                            "已拦截不安全的非 HTTPS 或非 GitHub 白名单重定向地址。");
                    }
                    return next.AbsoluteUri;
                }
                if (status == 200)
                {
                    // 仓库无正式 Release 时 /releases/latest 直接返回 200 列表页。
                    return null;
                }
                throw new WebException(
                    "GitHub 返回 HTTP " + status.ToString(CultureInfo.InvariantCulture),
                    WebExceptionStatus.ProtocolError);
            }
            finally
            {
                if (response != null)
                {
                    response.Close();
                }
            }
        }

        /// <summary>
        /// 执行一次纯手动更新检测；只有本方法会发起 HTTP GET。
        /// 所有网络、HTTP 与解析异常都收敛为 Status=Error，绝不向外抛出未捕获异常。
        /// </summary>
        /// <param name="currentVersion">当前程序版本。</param>
        /// <param name="language">错误消息语言；默认简体中文。</param>
        /// <returns>完整检测结果。</returns>
        public static UpdateCheckResult CheckLatest(
            string currentVersion, string language = Localization.DefaultLanguage)
        {
            return CheckLatest(currentVersion, language, null);
        }

        /// <summary>
        /// 使用可注入抓取器执行更新检测；仅供测试或离线验证。
        /// 三参数重载不注入网页重定向解析器，旧离线测试绝不会触发真实网络请求。
        /// </summary>
        /// <param name="currentVersion">当前程序版本。</param>
        /// <param name="language">错误消息语言。</param>
        /// <param name="fetch">字节抓取器；为 null 时使用默认 HTTPS 实现。</param>
        /// <returns>完整检测结果。</returns>
        public static UpdateCheckResult CheckLatest(
            string currentVersion, string language, UpdateFetchBytes fetch)
        {
            return CheckLatest(currentVersion, language, fetch, null);
        }

        /// <summary>
        /// 使用可注入抓取器与重定向解析器执行更新检测。API 匿名限流或响应畸形时，
        /// 自动尝试 GitHub 官方网页只读降级通道；生产模式才默认绑定真实解析器。
        /// </summary>
        /// <param name="currentVersion">当前程序版本。</param>
        /// <param name="language">错误消息语言。</param>
        /// <param name="fetch">字节抓取器；为 null 时使用默认 HTTPS 实现。</param>
        /// <param name="resolveRedirect">重定向解析器；为 null 时禁用网页降级通道。</param>
        /// <returns>完整检测结果。</returns>
        public static UpdateCheckResult CheckLatest(
            string currentVersion, string language, UpdateFetchBytes fetch,
            UpdateResolveRedirectLocation resolveRedirect)
        {
            Localization text = new Localization(language);
            UpdateCheckResult result = new UpdateCheckResult();
            result.CurrentVersion = currentVersion == null ? string.Empty : currentVersion;
            ParsedSemVer current;
            if (!ParsedSemVer.TryParseSemVer(currentVersion, out current))
            {
                return Fail(result, Format(
                    text, "update.err.bad_version",
                    currentVersion == null ? string.Empty : currentVersion));
            }
            result.CurrentVersion = current.Normalized;

            // 只有生产模式（未注入 fetch）才默认绑定真实网页重定向解析器；
            // 旧离线测试即使只注入 fetch，也绝不会意外发起真实网络请求。
            if (fetch == null)
            {
                fetch = new UpdateFetchBytes(DefaultFetchBytes);
                if (resolveRedirect == null)
                {
                    resolveRedirect = new UpdateResolveRedirectLocation(
                        DefaultResolveRedirectLocation);
                }
            }

            try
            {
                Dictionary<string, string> headers =
                    new Dictionary<string, string>(StringComparer.Ordinal);
                headers["User-Agent"] = "GOHFrameTune/" + Product.AppVersion;
                headers["Accept"] = ApiAccept;

                byte[] payload = fetch(
                    Product.GitHubLatestReleaseApiUrl, headers,
                    DefaultTimeoutMs, MaxApiResponseBytes);
                if (payload == null || payload.Length == 0)
                {
                    throw new FormatException("GitHub 返回了空响应体");
                }
                string json = new UTF8Encoding(false, true).GetString(payload);
                FillReleaseResult(result, json, current, text, fetch);
                if (result.Status == UpdateCheckStatus.Error
                    && resolveRedirect != null)
                {
                    // 畸形 tag 等解析失败同样允许一次只读网页降级。
                    UpdateCheckResult webResult = TryCheckViaGitHubWeb(
                        current, fetch, resolveRedirect);
                    if (webResult != null)
                    {
                        return webResult;
                    }
                }
                return result;
            }
            catch (SecurityException)
            {
                return Fail(result, text.Get("update.err.unsafe_url"));
            }
            catch (WebException ex)
            {
                // 先判断是否值得降级，再生成原始错误提示；DescribeWebException 会关闭响应。
                bool tryWeb = resolveRedirect != null
                    && ShouldTryGitHubWebFallback(ex);
                string message = DescribeWebException(ex, text);
                if (tryWeb)
                {
                    UpdateCheckResult webResult = TryCheckViaGitHubWeb(
                        current, fetch, resolveRedirect);
                    if (webResult != null)
                    {
                        return webResult;
                    }
                }
                return Fail(result, message);
            }
            catch (TimeoutException)
            {
                return Fail(result, text.Get("update.err.timeout"));
            }
            catch (InvalidDataException)
            {
                return Fail(result, text.Get("update.err.too_large"));
            }
            catch (DecoderFallbackException ex)
            {
                return FailAfterWebFallback(
                    result, current, text, fetch, resolveRedirect,
                    Format(text, "update.err.parse", ex.Message));
            }
            catch (ConfigValidationException ex)
            {
                return FailAfterWebFallback(
                    result, current, text, fetch, resolveRedirect,
                    Format(text, "update.err.parse", ex.Message));
            }
            catch (FormatException ex)
            {
                return FailAfterWebFallback(
                    result, current, text, fetch, resolveRedirect,
                    Format(text, "update.err.parse", ex.Message));
            }
            catch (IOException ex)
            {
                return Fail(result, Format(text, "update.err.network", ex.Message));
            }
            catch (Exception ex)
            {
                return Fail(result, Format(text, "update.err.unknown", ex.Message));
            }
        }

        /// <summary>
        /// 解析类失败后的统一收口：先尝试网页只读降级，仍失败则返回原始解析错误。
        /// </summary>
        private static UpdateCheckResult FailAfterWebFallback(
            UpdateCheckResult result, ParsedSemVer current, Localization text,
            UpdateFetchBytes fetch, UpdateResolveRedirectLocation resolveRedirect,
            string message)
        {
            if (resolveRedirect != null)
            {
                UpdateCheckResult webResult = TryCheckViaGitHubWeb(
                    current, fetch, resolveRedirect);
                if (webResult != null)
                {
                    return webResult;
                }
            }
            return Fail(result, message);
        }

        /// <summary>
        /// 判断 API 的 WebException 是否应触发网页降级：优先读取真实 HTTP 状态码，
        /// 403/429 等一切非 200 都降级；无法读取响应时仅协议错误降级，超时不降级。
        /// </summary>
        private static bool ShouldTryGitHubWebFallback(WebException ex)
        {
            HttpWebResponse response = ex.Response as HttpWebResponse;
            if (response == null)
            {
                return ex.Status == WebExceptionStatus.ProtocolError;
            }
            try
            {
                return (int)response.StatusCode != 200;
            }
            catch (Exception)
            {
                return true;
            }
        }

        /// <summary>
        /// 官方网页只读降级通道：先解析 /releases/latest 的权威跳转取得 tag，
        /// 再按需只读补充附件与 Atom 更新说明；任何增强步骤失败都不抹杀新版本。
        /// </summary>
        /// <param name="current">当前版本。</param>
        /// <param name="fetch">字节抓取器。</param>
        /// <param name="resolveRedirect">重定向解析器。</param>
        /// <returns>降级成功时返回结果；通道失败时返回 null。</returns>
        private static UpdateCheckResult TryCheckViaGitHubWeb(
            ParsedSemVer current, UpdateFetchBytes fetch,
            UpdateResolveRedirectLocation resolveRedirect)
        {
            try
            {
                Dictionary<string, string> headers = CreateReadOnlyHeaders(WebAccept);
                string redirectUrl = resolveRedirect(
                    Product.GitHubLatestReleaseWebUrl, headers, DefaultTimeoutMs);
                UpdateCheckResult result = new UpdateCheckResult();
                result.CurrentVersion = current.Normalized;
                if (redirectUrl == null)
                {
                    // 仓库尚无正式 Release：当前版本即视为最新，不再发起任何请求。
                    result.Status = UpdateCheckStatus.UpToDate;
                    result.LatestVersion = current.Normalized;
                    result.ReleaseName = Product.AppName + " " + current.Normalized;
                    result.ReleaseUrl = Product.GitHubReleasesPageUrl;
                    return result;
                }
                if (!IsSafeGitHubHttpsUrl(redirectUrl))
                {
                    return null;
                }
                Uri redirectUri;
                if (!Uri.TryCreate(redirectUrl, UriKind.Absolute, out redirectUri))
                {
                    return null;
                }
                string tag = ExtractReleaseTag(redirectUri.AbsolutePath);
                ParsedSemVer latest;
                if (tag.Length == 0
                    || !ParsedSemVer.TryParseSemVer(tag, out latest))
                {
                    return null;
                }

                result.TagName = tag;
                result.LatestVersion = latest.Normalized;
                result.ReleaseName = Product.AppName + " " + tag;
                result.ReleaseUrl = redirectUrl;
                if (ParsedSemVer.CompareSemVer(
                    latest.Normalized, current.Normalized) <= 0)
                {
                    // 已是最新时立即返回，绝不再请求 expanded_assets / Atom / SHA。
                    result.Status = UpdateCheckStatus.UpToDate;
                    return result;
                }

                result.Status = UpdateCheckStatus.UpdateAvailable;
                TryFillWebAssets(result, tag, fetch);
                TryFillWebNotes(result, tag, fetch);
                return result;
            }
            catch (Exception)
            {
                // 网页通道失败由调用方回退到原始 API 限流或网络错误提示。
                return null;
            }
        }

        /// <summary>构造只读 GitHub 请求头。</summary>
        private static Dictionary<string, string> CreateReadOnlyHeaders(string accept)
        {
            Dictionary<string, string> headers =
                new Dictionary<string, string>(StringComparer.Ordinal);
            headers["User-Agent"] = "GOHFrameTune/" + Product.AppVersion;
            headers["Accept"] = accept;
            return headers;
        }

        /// <summary>从 /releases/tag/ 路径中提取并 URL 解码末尾 tag。</summary>
        private static string ExtractReleaseTag(string absolutePath)
        {
            if (string.IsNullOrEmpty(absolutePath))
            {
                return string.Empty;
            }
            int marker = absolutePath.IndexOf(
                ReleaseTagMarker, StringComparison.OrdinalIgnoreCase);
            if (marker < 0)
            {
                return string.Empty;
            }
            string raw = absolutePath.Substring(marker + ReleaseTagMarker.Length);
            int slash = raw.IndexOf('/');
            if (slash >= 0)
            {
                raw = raw.Substring(0, slash);
            }
            if (raw.Length == 0)
            {
                return string.Empty;
            }
            try
            {
                return Uri.UnescapeDataString(raw);
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// 只读拉取 expanded_assets 页面并解析下载路径；失败时静默保留新版本。
        /// </summary>
        private static void TryFillWebAssets(
            UpdateCheckResult result, string tag, UpdateFetchBytes fetch)
        {
            try
            {
                string url = Product.GitHubReleasesPageUrl
                    + "/expanded_assets/" + Uri.EscapeDataString(tag);
                byte[] payload = fetch(
                    url, CreateReadOnlyHeaders(WebAccept),
                    DefaultTimeoutMs, MaxWebResponseBytes);
                if (payload == null || payload.Length == 0)
                {
                    return;
                }
                string html = new UTF8Encoding(false, true).GetString(payload);
                List<ReleaseAssetInfo> assets = ParseExpandedAssets(html);
                if (assets.Count == 0)
                {
                    return;
                }
                result.Assets = new ReadOnlyCollection<ReleaseAssetInfo>(assets);
                SelectReleaseAssets(result, assets);
                TryFetchSha256(result, assets, fetch);
            }
            catch (Exception)
            {
                // 附件增强只是可选信息，任何失败都不得抹杀已发现的新版本。
            }
        }

        /// <summary>用精确 href 正则解析 Release 下载路径，并逐条做白名单校验与去重。</summary>
        private static List<ReleaseAssetInfo> ParseExpandedAssets(string html)
        {
            List<ReleaseAssetInfo> assets = new List<ReleaseAssetInfo>();
            if (string.IsNullOrEmpty(html))
            {
                return assets;
            }
            MatchCollection matches = ExactDownloadHrefPattern.Matches(html);
            if (matches.Count == 0)
            {
                matches = GenericDownloadHrefPattern.Matches(html);
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < matches.Count; index++)
            {
                string path = matches[index].Groups[1].Value;
                if (path.Length == 0)
                {
                    continue;
                }
                // HTML 属性中的 &amp; 还原为查询串分隔符，再拼成绝对地址。
                path = path.Replace("&amp;", "&");
                string absolute = "https://github.com" + path;
                if (!IsSafeGitHubHttpsUrl(absolute))
                {
                    continue;
                }
                if (!seen.Add(absolute))
                {
                    continue;
                }
                string name = ExtractAssetFileName(absolute);
                if (name.Length == 0)
                {
                    continue;
                }
                assets.Add(new ReleaseAssetInfo(name, absolute, 0L));
            }
            return assets;
        }

        /// <summary>从下载地址末尾提取 URL 解码后的文件名。</summary>
        private static string ExtractAssetFileName(string absoluteUrl)
        {
            Uri uri;
            if (!Uri.TryCreate(absoluteUrl, UriKind.Absolute, out uri))
            {
                return string.Empty;
            }
            string path = uri.AbsolutePath;
            int slash = path.LastIndexOf('/');
            string raw = slash < 0 ? path : path.Substring(slash + 1);
            if (raw.Length == 0)
            {
                return string.Empty;
            }
            try
            {
                return Uri.UnescapeDataString(raw);
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// 只读拉取 releases.atom 并补充发布时间、展示名称与纯文本更新说明；
        /// 不使用 System.Xml，任何失败均静默保留已有结果。
        /// </summary>
        private static void TryFillWebNotes(
            UpdateCheckResult result, string tag, UpdateFetchBytes fetch)
        {
            try
            {
                byte[] payload = fetch(
                    Product.GitHubReleasesAtomUrl,
                    CreateReadOnlyHeaders(AtomAccept),
                    DefaultTimeoutMs, MaxWebResponseBytes);
                if (payload == null || payload.Length == 0)
                {
                    return;
                }
                string atom = new UTF8Encoding(false, true).GetString(payload);
                string entry = FindAtomEntry(atom, tag);
                if (entry == null)
                {
                    return;
                }
                Match updated = AtomUpdatedPattern.Match(entry);
                if (updated.Success)
                {
                    string publishedAt = updated.Groups[1].Value.Trim();
                    if (publishedAt.Length > 0)
                    {
                        result.PublishedAt = publishedAt;
                    }
                }
                Match title = AtomTitlePattern.Match(entry);
                if (title.Success)
                {
                    string releaseName = CleanAtomText(title.Groups[1].Value);
                    if (releaseName.Length > 0)
                    {
                        result.ReleaseName = releaseName;
                    }
                }
                Match content = AtomContentPattern.Match(entry);
                if (content.Success)
                {
                    string notes = ConvertHtmlToPlainText(
                        DecodeHtmlEntities(content.Groups[1].Value));
                    if (notes.Length > 0)
                    {
                        result.Notes = notes;
                    }
                }
            }
            catch (Exception)
            {
                // 更新说明只是增强信息，解析失败时保留新版本与已解析的附件。
            }
        }

        /// <summary>在 Atom 中查找包含目标 tag 链接的 entry 正文。</summary>
        private static string FindAtomEntry(string atom, string tag)
        {
            if (string.IsNullOrEmpty(atom) || string.IsNullOrEmpty(tag))
            {
                return null;
            }
            string marker = ReleaseTagMarker + tag;
            string encodedMarker = ReleaseTagMarker + Uri.EscapeDataString(tag);
            MatchCollection entries = AtomEntryPattern.Matches(atom);
            for (int index = 0; index < entries.Count; index++)
            {
                string entry = entries[index].Groups[1].Value;
                if (entry.IndexOf(marker, StringComparison.Ordinal) >= 0
                    || entry.IndexOf(encodedMarker, StringComparison.Ordinal) >= 0)
                {
                    return entry;
                }
            }
            return null;
        }

        /// <summary>解码 XML/HTML 实体；支持命名实体与十进制/十六进制数字实体。</summary>
        private static string DecodeHtmlEntities(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }
            string text = value;
            text = text.Replace("&lt;", "<");
            text = text.Replace("&gt;", ">");
            text = text.Replace("&quot;", "\"");
            text = text.Replace("&apos;", "'");
            text = text.Replace("&#39;", "'");
            text = Regex.Replace(
                text, "&#x([0-9a-fA-F]{1,6});", DecodeHexEntity,
                RegexOptions.CultureInvariant);
            text = Regex.Replace(
                text, "&#([0-9]{1,7});", DecodeDecimalEntity,
                RegexOptions.CultureInvariant);
            text = text.Replace("&amp;", "&");
            return text;
        }

        /// <summary>解码单个十六进制数字实体。</summary>
        private static string DecodeHexEntity(Match match)
        {
            return DecodeCodePoint(
                match, NumberStyles.HexNumber, match.Groups[1].Value);
        }

        /// <summary>解码单个十进制数字实体。</summary>
        private static string DecodeDecimalEntity(Match match)
        {
            return DecodeCodePoint(
                match, NumberStyles.Integer, match.Groups[1].Value);
        }

        /// <summary>把合法 Unicode 码点转换为字符串；越界或代理区保留原实体。</summary>
        private static string DecodeCodePoint(
            Match match, NumberStyles style, string raw)
        {
            try
            {
                int code = int.Parse(raw, style, CultureInfo.InvariantCulture);
                if (code <= 0 || code > 0x10FFFF)
                {
                    return match.Value;
                }
                return char.ConvertFromUtf32(code);
            }
            catch (Exception)
            {
                return match.Value;
            }
        }

        /// <summary>
        /// 把 Atom 中的 HTML 正文转换为干净纯文本：换行标签转行、剥离其余标签、
        /// 折叠多余空行与行尾空白。
        /// </summary>
        private static string ConvertHtmlToPlainText(string html)
        {
            if (string.IsNullOrEmpty(html))
            {
                return string.Empty;
            }
            RegexOptions options =
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
            string text = Regex.Replace(html, "<br\\s*/?>", "\n", options);
            text = Regex.Replace(text, "<li\\b[^>]*>", "\n", options);
            text = Regex.Replace(text, "<p\\b[^>]*>", "\n\n", options);
            text = Regex.Replace(
                text,
                "</(?:p|li|h[1-6]|ul|ol|div|blockquote|tr)\\s*>",
                "\n", options);
            text = Regex.Replace(text, "<[^>]+>", string.Empty, options);
            text = text.Replace("\r\n", "\n").Replace('\r', '\n');
            text = Regex.Replace(text, "[ \t]+\n", "\n", options);
            text = Regex.Replace(text, "\n{3,}", "\n\n", options);
            return text.Trim();
        }

        /// <summary>解码实体并剥离标签，把 Atom 标题收敛为单行纯文本。</summary>
        private static string CleanAtomText(string value)
        {
            string text = Regex.Replace(
                DecodeHtmlEntities(value), "<[^>]+>", string.Empty,
                RegexOptions.CultureInvariant);
            return Regex.Replace(
                text, "\\s+", " ", RegexOptions.CultureInvariant).Trim();
        }

        /// <summary>把 GitHub Release JSON 填充为结果；版本非法时直接返回失败。</summary>
        private static void FillReleaseResult(
            UpdateCheckResult result, string json, ParsedSemVer current,
            Localization text, UpdateFetchBytes fetch)
        {
            JsonObject root = StrictJsonParser.Parse(json) as JsonObject;
            if (root == null)
            {
                throw new FormatException("GitHub Release JSON 根节点必须是对象");
            }

            string tag = RequireString(root, "tag_name");
            result.TagName = tag;
            result.LatestVersion = tag;

            string releaseName = OptionalString(root, "name");
            result.ReleaseName = releaseName.Length == 0 ? tag : releaseName;
            result.PublishedAt = OptionalString(root, "published_at");
            result.Notes = OptionalString(root, "body");

            string htmlUrl = OptionalString(root, "html_url");
            result.ReleaseUrl = IsSafeGitHubHttpsUrl(htmlUrl)
                ? htmlUrl : Product.GitHubReleasesPageUrl;

            List<ReleaseAssetInfo> assets = ParseAssets(root);
            result.Assets = new ReadOnlyCollection<ReleaseAssetInfo>(assets);
            SelectReleaseAssets(result, assets);

            ParsedSemVer latest;
            if (!ParsedSemVer.TryParseSemVer(tag, out latest))
            {
                Fail(result, Format(text, "update.err.bad_version", tag));
                return;
            }
            result.LatestVersion = latest.Normalized;
            if (ParsedSemVer.CompareSemVer(latest.Normalized, current.Normalized) > 0)
            {
                result.Status = UpdateCheckStatus.UpdateAvailable;
                TryFetchSha256(result, assets, fetch);
            }
            else
            {
                result.Status = UpdateCheckStatus.UpToDate;
            }
        }

        /// <summary>从全部合法附件中识别安装版、便携版与 .sha256 校验文本。</summary>
        private static void SelectReleaseAssets(
            UpdateCheckResult result, List<ReleaseAssetInfo> assets)
        {
            for (int index = 0; index < assets.Count; index++)
            {
                ReleaseAssetInfo asset = assets[index];
                if (result.SetupAsset == null && IsSetupAssetName(asset.Name))
                {
                    result.SetupAsset = asset;
                }
                if (result.PortableAsset == null && IsPortableAssetName(asset.Name))
                {
                    result.PortableAsset = asset;
                }
            }
        }

        /// <summary>仅在新版本可用时静默尝试拉取官方 SHA-256 文本。</summary>
        private static void TryFetchSha256(
            UpdateCheckResult result, List<ReleaseAssetInfo> assets,
            UpdateFetchBytes fetch)
        {
            ReleaseAssetInfo shaAsset = FindSha256Asset(
                assets, result.SetupAsset, result.PortableAsset);
            if (shaAsset == null)
            {
                return;
            }
            try
            {
                Dictionary<string, string> headers =
                    new Dictionary<string, string>(StringComparer.Ordinal);
                headers["User-Agent"] = "GOHFrameTune/" + Product.AppVersion;
                headers["Accept"] = "application/octet-stream";
                byte[] payload = fetch(
                    shaAsset.DownloadUrl, headers,
                    DefaultTimeoutMs, MaxSha256ResponseBytes);
                if (payload == null || payload.Length == 0)
                {
                    return;
                }
                string shaText = new UTF8Encoding(false, true)
                    .GetString(payload).Trim();
                if (shaText.Length > 0)
                {
                    result.Sha256Text = shaText;
                }
            }
            catch (Exception)
            {
                // 校验文本只是增强信息；任何失败都静默降级为 null，不影响主结果。
                result.Sha256Text = null;
            }
        }

        /// <summary>
        /// 优先匹配 Setup 同名 .sha256，其次匹配 Portable 同名 .sha256，
        /// 最后回退首个合规小体积 .sha256；兼容仅有便携版的 Release。
        /// </summary>
        private static ReleaseAssetInfo FindSha256Asset(
            List<ReleaseAssetInfo> assets, ReleaseAssetInfo setupAsset,
            ReleaseAssetInfo portableAsset)
        {
            ReleaseAssetInfo companion = FindCompanionSha256(assets, setupAsset);
            if (companion != null)
            {
                return companion;
            }
            companion = FindCompanionSha256(assets, portableAsset);
            if (companion != null)
            {
                return companion;
            }
            for (int index = 0; index < assets.Count; index++)
            {
                ReleaseAssetInfo asset = assets[index];
                if (IsSha256Asset(asset))
                {
                    return asset;
                }
            }
            return null;
        }

        /// <summary>查找与指定附件同名的 .sha256 附件。</summary>
        private static ReleaseAssetInfo FindCompanionSha256(
            List<ReleaseAssetInfo> assets, ReleaseAssetInfo companion)
        {
            if (companion == null)
            {
                return null;
            }
            string wanted = companion.Name + ".sha256";
            for (int index = 0; index < assets.Count; index++)
            {
                ReleaseAssetInfo asset = assets[index];
                if (IsSha256Asset(asset)
                    && string.Equals(
                        asset.Name, wanted, StringComparison.OrdinalIgnoreCase))
                {
                    return asset;
                }
            }
            return null;
        }

        /// <summary>判断附件是否为白名单内且体积不超过 4 KB 的 .sha256。</summary>
        private static bool IsSha256Asset(ReleaseAssetInfo asset)
        {
            if (asset == null || string.IsNullOrEmpty(asset.Name))
            {
                return false;
            }
            if (!asset.Name.EndsWith(".sha256", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return asset.Size >= 0L && asset.Size <= MaxSha256ResponseBytes;
        }

        /// <summary>判断附件名是否为安装版：含 _Setup.exe 且以 .exe 结尾。</summary>
        private static bool IsSetupAssetName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }
            return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                && name.IndexOf("_Setup.exe", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>判断附件名是否为便携版：含 _Portable.zip 且以 .zip 结尾。</summary>
        private static bool IsPortableAssetName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }
            return name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
                && name.IndexOf("_Portable.zip", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>解析 assets 数组，仅保留名称、直链合法且通过 HTTPS 白名单的附件。</summary>
        private static List<ReleaseAssetInfo> ParseAssets(JsonObject root)
        {
            List<ReleaseAssetInfo> assets = new List<ReleaseAssetInfo>();
            JsonValue node;
            if (!root.TryGetValue("assets", out node) || node is JsonNull)
            {
                return assets;
            }
            JsonArray array = node as JsonArray;
            if (array == null)
            {
                throw new FormatException("GitHub Release assets 必须是数组");
            }
            for (int index = 0; index < array.Items.Count; index++)
            {
                JsonObject item = array.Items[index] as JsonObject;
                if (item == null)
                {
                    continue;
                }
                string name = OptionalString(item, "name");
                string downloadUrl = OptionalString(item, "browser_download_url");
                if (name.Length == 0 || downloadUrl.Length == 0)
                {
                    continue;
                }
                if (!IsSafeGitHubHttpsUrl(downloadUrl))
                {
                    continue;
                }
                assets.Add(new ReleaseAssetInfo(
                    name, downloadUrl, OptionalSize(item, "size")));
            }
            return assets;
        }

        /// <summary>读取可选非负体积；缺失或越界时按 0 处理。</summary>
        private static long OptionalSize(JsonObject obj, string key)
        {
            JsonValue value;
            if (!obj.TryGetValue(key, out value) || value is JsonNull)
            {
                return 0L;
            }
            JsonNumber number = value as JsonNumber;
            if (number != null)
            {
                long parsed;
                if (number.TryGetInt64(out parsed) && parsed >= 0L)
                {
                    return parsed;
                }
                return 0L;
            }
            JsonInteger integer = value as JsonInteger;
            if (integer != null && integer.Value >= 0L)
            {
                return integer.Value;
            }
            return 0L;
        }

        /// <summary>读取必需字符串字段；缺失或类型错误时抛出格式异常。</summary>
        private static string RequireString(JsonObject obj, string key)
        {
            JsonValue value;
            if (!obj.TryGetValue(key, out value))
            {
                throw new FormatException("GitHub Release 缺少字段：" + key);
            }
            JsonString text = value as JsonString;
            if (text == null)
            {
                throw new FormatException("GitHub Release 字段类型错误：" + key);
            }
            return text.Value;
        }

        /// <summary>读取可选字符串字段；缺失或 null 时返回空串，类型错误时抛出异常。</summary>
        private static string OptionalString(JsonObject obj, string key)
        {
            JsonValue value;
            if (!obj.TryGetValue(key, out value) || value is JsonNull)
            {
                return string.Empty;
            }
            JsonString text = value as JsonString;
            if (text == null)
            {
                throw new FormatException("GitHub Release 字段类型错误：" + key);
            }
            return text.Value;
        }

        /// <summary>构建只读 HTTP 请求；显式关闭自动重定向并写入超时与请求头。</summary>
        private static HttpWebRequest CreateRequest(
            Uri uri, IDictionary<string, string> headers, int timeoutMs)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(uri);
            request.Method = "GET";
            request.AllowAutoRedirect = false;
            request.Timeout = timeoutMs;
            request.ReadWriteTimeout = timeoutMs;
            request.UserAgent = "GOHFrameTune/" + Product.AppVersion;
            request.Accept = ApiAccept;
            if (headers != null)
            {
                foreach (KeyValuePair<string, string> header in headers)
                {
                    if (string.IsNullOrEmpty(header.Key) || header.Value == null)
                    {
                        continue;
                    }
                    ValidateHeaderValue(header.Key, header.Value);
                    if (string.Equals(
                        header.Key, "User-Agent", StringComparison.OrdinalIgnoreCase))
                    {
                        request.UserAgent = header.Value;
                    }
                    else if (string.Equals(
                        header.Key, "Accept", StringComparison.OrdinalIgnoreCase))
                    {
                        request.Accept = header.Value;
                    }
                    else
                    {
                        request.Headers[header.Key] = header.Value;
                    }
                }
            }
            return request;
        }

        /// <summary>拒绝包含 CR/LF 的请求头值，避免头注入。</summary>
        private static void ValidateHeaderValue(string key, string value)
        {
            for (int index = 0; index < value.Length; index++)
            {
                char current = value[index];
                if (current == '\r' || current == '\n')
                {
                    throw new ArgumentException("请求头包含非法换行：" + key, "headers");
                }
            }
        }

        /// <summary>启用 TLS 1.2/1.3；设置失败时回退到 TLS 1.2 保底。</summary>
        private static void EnableModernTls()
        {
            const int Tls12 = 3072;
            const int Tls13 = 12288;
            try
            {
                ServicePointManager.SecurityProtocol =
                    (SecurityProtocolType)(Tls12 | Tls13);
            }
            catch (Exception)
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)Tls12;
            }
        }

        /// <summary>判断状态码是否属于需要手动跟随的重定向。</summary>
        private static bool IsRedirectStatus(int status)
        {
            return status == 301 || status == 302 || status == 303
                || status == 307 || status == 308;
        }

        /// <summary>分块读取响应体，严格限制最大字节数并防止溢出。</summary>
        private static byte[] ReadResponseBody(HttpWebResponse response, int maxBytes)
        {
            long limit = maxBytes;
            if (response.ContentLength > limit)
            {
                throw new InvalidDataException("GitHub 响应体超过安全上限。");
            }
            using (Stream stream = response.GetResponseStream())
            {
                if (stream == null)
                {
                    return new byte[0];
                }
                using (MemoryStream memory = new MemoryStream())
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        // 使用 long 比较，避免 maxBytes + 1 时发生 int 溢出。
                        if (memory.Length + (long)read > limit)
                        {
                            throw new InvalidDataException("GitHub 响应体超过安全上限。");
                        }
                        memory.Write(buffer, 0, read);
                    }
                    return memory.ToArray();
                }
            }
        }

        /// <summary>把 WebException 收敛为清晰的双语可本地化提示，并关闭错误响应。</summary>
        private static string DescribeWebException(WebException ex, Localization text)
        {
            HttpWebResponse response = ex.Response as HttpWebResponse;
            try
            {
                if (response != null)
                {
                    int status;
                    try
                    {
                        status = (int)response.StatusCode;
                    }
                    catch (Exception)
                    {
                        return Format(text, "update.err.network", ex.Message);
                    }
                    if (status == 404)
                    {
                        return text.Get("update.err.no_release");
                    }
                    if (status == 403 || status == 429)
                    {
                        return text.Get("update.err.rate_limit");
                    }
                    if (status == 408)
                    {
                        return text.Get("update.err.timeout");
                    }
                    return Format(text, "update.err.http", status);
                }
                if (ex.Status == WebExceptionStatus.Timeout)
                {
                    return text.Get("update.err.timeout");
                }
                return Format(text, "update.err.network", ex.Message);
            }
            catch (Exception)
            {
                // 错误处理路径本身也绝不向外抛出异常。
                return Format(text, "update.err.network", ex.Message);
            }
            finally
            {
                if (response != null)
                {
                    try
                    {
                        response.Close();
                    }
                    catch (Exception)
                    {
                        // 关闭失败不影响已经确定的错误提示。
                    }
                }
            }
        }

        /// <summary>把结果标记为失败并保留安全的发布页回退地址。</summary>
        private static UpdateCheckResult Fail(UpdateCheckResult result, string message)
        {
            result.Status = UpdateCheckStatus.Error;
            result.ErrorMessage = message;
            if (string.IsNullOrEmpty(result.ReleaseUrl)
                || !IsSafeGitHubHttpsUrl(result.ReleaseUrl))
            {
                result.ReleaseUrl = Product.GitHubReleasesPageUrl;
            }
            return result;
        }

        /// <summary>按当前语言读取模板并格式化；格式错误时安全回退模板。</summary>
        private static string Format(Localization text, string key, params object[] args)
        {
            string template = text.Get(key);
            try
            {
                return string.Format(CultureInfo.InvariantCulture, template, args);
            }
            catch (FormatException)
            {
                return template;
            }
        }
    }
}
