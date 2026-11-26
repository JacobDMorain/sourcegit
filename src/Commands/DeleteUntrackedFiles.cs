using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    public static class DeleteUntrackedFiles
    {
        public static async Task<HashSet<string>> DeleteAsync(string repo, List<Models.Change> files, Models.ICommandLog log)
        {
            var requested = new HashSet<string>(StringComparer.Ordinal);
            foreach (var file in files)
            {
                if (file.IsUnstagedNew)
                    requested.Add(file.Path);
            }

            var deleted = new HashSet<string>(StringComparer.Ordinal);
            if (requested.Count == 0)
                return deleted;

            // The index may have changed while the confirmation popup was open.
            var current = await new QueryLocalChanges(repo).GetResultAsync().ConfigureAwait(false);
            var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(repo)) + Path.DirectorySeparatorChar;
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            foreach (var change in current)
            {
                if (!change.IsUnstagedNew || !requested.Contains(change.Path))
                    continue;

                try
                {
                    var fullPath = Path.GetFullPath(Path.Combine(root, change.Path));
                    if (!fullPath.StartsWith(root, comparison) || Directory.Exists(fullPath))
                        throw new IOException("The path is not a file inside the repository.");

                    if (change.WorkTree == Models.ChangeState.Added)
                    {
                        // Also remove the intent-to-add entry without interpreting pathspec patterns.
                        if (!await new Remove(repo, [$":(literal){change.Path}"]).Use(log).ExecAsync().ConfigureAwait(false))
                            continue;
                    }
                    else
                    {
                        File.Delete(fullPath);
                        log?.AppendLine($"Deleted {change.Path}");
                    }

                    deleted.Add(change.Path);
                }
                catch (Exception e)
                {
                    log?.AppendLine($"Failed to delete {change.Path}: {e.Message}");
                    Models.Notification.Send(repo, App.Text("DeleteUntrackedFiles.Failed", change.Path, e.Message), true);
                }
            }

            return deleted;
        }
    }
}
