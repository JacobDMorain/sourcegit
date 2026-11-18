using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    public class QueryBlockedFiles : Command
    {
        private QueryBlockedFiles(string repo, string options)
        {
            WorkingDirectory = repo;
            Editor = EditorType.None;
            RaiseError = false;
            Args = $"--no-optional-locks diff --no-ext-diff --no-textconv --name-only -z {options} --";
        }

        public static async Task<string> AppendToErrorAsync(string repo, string error)
        {
            if (string.IsNullOrEmpty(repo) || string.IsNullOrEmpty(error))
                return error;

            var unstaged = error.Contains("you have unstaged changes", StringComparison.OrdinalIgnoreCase);
            var staged = error.Contains("your index contains uncommitted changes", StringComparison.OrdinalIgnoreCase);
            var conflicts = error.Contains("unmerged files", StringComparison.OrdinalIgnoreCase) ||
                            error.Contains("unresolved conflict", StringComparison.OrdinalIgnoreCase) ||
                            error.Contains("CONFLICT (", StringComparison.Ordinal) ||
                            error.Contains("needs merge", StringComparison.OrdinalIgnoreCase) ||
                            error.Contains("resolve your current index", StringComparison.OrdinalIgnoreCase) ||
                            error.Contains("edit all merge conflicts", StringComparison.OrdinalIgnoreCase);
            if (!unstaged && !staged && !conflicts)
                return error;

            try
            {
                var builder = new StringBuilder(error);
                if (unstaged)
                    await AppendPathsAsync(builder, repo, string.Empty, "Repository.Notifications.UnstagedFiles").ConfigureAwait(false);
                if (staged)
                    await AppendPathsAsync(builder, repo, "--cached", "Repository.Notifications.StagedFiles").ConfigureAwait(false);
                if (conflicts)
                    await AppendPathsAsync(builder, repo, "--diff-filter=U", "Repository.Notifications.ConflictedFiles").ConfigureAwait(false);
                return builder.ToString();
            }
            catch
            {
                // Keep the original error if the read-only diagnostic query fails.
                return error;
            }
        }

        private static async Task AppendPathsAsync(StringBuilder builder, string repo, string options, string title)
        {
            var result = await new QueryBlockedFiles(repo, options).ReadToEndAsync().ConfigureAwait(false);
            if (!result.IsSuccess)
                return;

            var paths = new List<string>(new HashSet<string>(result.StdOut.Split('\0', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal));
            if (paths.Count == 0)
                return;

            paths.Sort(Models.NumericSort.Compare);
            builder.Append("\n\n").Append(App.Text(title, paths.Count));
            foreach (var path in paths)
            {
                var displayPath = path.Replace("\r", "\\r", StringComparison.Ordinal)
                    .Replace("\n", "\\n", StringComparison.Ordinal)
                    .Replace("\t", "\\t", StringComparison.Ordinal);
                builder.Append("\n  ").Append(displayPath);
            }
        }
    }
}
