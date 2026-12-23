using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Web;

namespace SourceGit.Models
{
    public partial class Remote
    {
        [GeneratedRegex(@"^https?://[^/]+/.+[^/\.]$")]
        private static partial Regex REG_HTTPS();

        [GeneratedRegex(@"^git://[^/]+/.+[^/\.]$")]
        private static partial Regex REG_GIT();

        [GeneratedRegex(@"^[\w\-]+@[\w\.\-]+(\:[0-9]+)?:([a-zA-z0-9~%][\w\-\./~%]*)?[a-zA-Z0-9](\.git)?$")]
        private static partial Regex REG_SSH1();

        [GeneratedRegex(@"^ssh://([\w\-]+@)?[\w\.\-]+(\:[0-9]+)?/([a-zA-z0-9~%][\w\-\./~%]*)?[a-zA-Z0-9](\.git)?$")]
        private static partial Regex REG_SSH2();

        [GeneratedRegex(@"^(?:git@(?<host>[\w.-]+):|ssh://(?:git@)?(?<host>[\w.-]+)(?::\d+)?/)(?<path>[\w./~%-]+/[\w.%-]+)/?$")]
        private static partial Regex REG_TO_VISIT_URL_CAPTURE();

        private static readonly Regex[] URL_FORMATS = [
            REG_HTTPS(),
            REG_GIT(),
            REG_SSH1(),
            REG_SSH2(),
        ];

        public string Name { get; set; }
        public string URL { get; set; }
        public string PushURL { get; set; }
        public string PrivateSSHKey { get; set; }
        public bool DisableAutoFetch { get; set; }

        public static bool IsSSH(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return false;

            if (REG_SSH1().IsMatch(url))
                return true;

            return REG_SSH2().IsMatch(url);
        }

        public static bool IsValidURL(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return false;

            foreach (var fmt in URL_FORMATS)
            {
                if (fmt.IsMatch(url))
                    return true;
            }

            return url.StartsWith("file://", StringComparison.Ordinal) ||
                url.StartsWith("./", StringComparison.Ordinal) ||
                url.StartsWith("../", StringComparison.Ordinal) ||
                Directory.Exists(url);
        }

        public bool TryGetVisitURL(out string url, bool preferHTTPSForSSH = false)
        {
            url = null;

            if (string.IsNullOrWhiteSpace(URL))
                return false;

            if (URL.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || URL.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                if (!Uri.TryCreate(URL, UriKind.Absolute, out var uri))
                    return false;

                url = $"{uri.Scheme}://{uri.Authority}{uri.AbsolutePath.TrimEnd('/')}";
            }
            else
            {
                var match = REG_TO_VISIT_URL_CAPTURE().Match(URL);
                if (!match.Success)
                    return false;

                var host = match.Groups["host"].Value;

                // The alternate SSH endpoints do not serve the web UI.
                if (host is "ssh.bitbucket.org" or "ssh.github.com")
                    host = host[4..];

                var scheme = preferHTTPSForSSH || HTTPSValidator.IsSupported(host) ? "https" : "http";
                url = $"{scheme}://{host}/{match.Groups["path"].Value}";
            }

            if (url.EndsWith(".git", StringComparison.Ordinal))
                url = url[..^4];
            return true;
        }

        public bool TryGetBranchURL(out string url, string branch)
        {
            url = null;
            if (string.IsNullOrEmpty(branch) || !TryGetVisitURL(out var baseURL, preferHTTPSForSSH: true) ||
                !Uri.TryCreate(baseURL, UriKind.Absolute, out var uri))
                return false;

            var host = uri.Host;
            var encoded = Uri.EscapeDataString(branch);
            // Preserve separators in tree paths, but encode the entire ref in a single segment or query parameter.
            var path = encoded.Replace("%2F", "/", StringComparison.Ordinal);

            if (host is "gitee.com" or "gitcode.com" || host.StartsWith("github.", StringComparison.Ordinal))
                url = $"{baseURL}/tree/{path}";
            else if (host.Contains("gitlab", StringComparison.Ordinal))
                url = $"{baseURL}/-/tree/{path}";
            else if (host == "codeberg.org" || host.Contains("gitea", StringComparison.Ordinal) || host.Contains("forgejo", StringComparison.Ordinal))
                url = $"{baseURL}/src/branch/{path}";
            else if (host == "bitbucket.org")
                url = $"{baseURL}/branch/{encoded}";
            else if (host == "dev.azure.com" || host.EndsWith(".visualstudio.com", StringComparison.Ordinal))
                url = $"{baseURL}?version=GB{encoded}";

            return url != null;
        }

        public bool TryGetCreatePullRequestURL(out string url, string mergeBranch)
        {
            url = null;

            if (!TryGetVisitURL(out var baseURL))
                return false;

            var uri = new Uri(baseURL);
            var host = uri.Host;
            var encodedBranch = HttpUtility.UrlEncode(mergeBranch);

            if (host.Contains("github.com", StringComparison.Ordinal))
            {
                url = $"{baseURL}/compare/{encodedBranch}?expand=1";
                return true;
            }

            if (host.Contains("gitlab", StringComparison.Ordinal))
            {
                url = $"{baseURL}/-/merge_requests/new?merge_request%5Bsource_branch%5D={encodedBranch}";
                return true;
            }

            if (host.Equals("gitee.com", StringComparison.Ordinal))
            {
                url = $"{baseURL}/pulls/new?source={encodedBranch}";
                return true;
            }

            if (host.Equals("bitbucket.org", StringComparison.Ordinal))
            {
                url = $"{baseURL}/pull-requests/new?source={encodedBranch}";
                return true;
            }

            if (host.Equals("gitea.org", StringComparison.Ordinal))
            {
                url = $"{baseURL}/compare/{encodedBranch}";
                return true;
            }

            if (host.Contains("azure.com", StringComparison.Ordinal) ||
                host.Contains("visualstudio.com", StringComparison.Ordinal))
            {
                url = $"{baseURL}/pullrequestcreate?sourceRef={encodedBranch}";
                return true;
            }

            return false;
        }
    }
}
