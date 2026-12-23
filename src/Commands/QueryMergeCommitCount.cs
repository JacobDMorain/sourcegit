using System.Text;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    public class QueryMergeCommitCount : Command
    {
        public QueryMergeCommitCount(string repo, Models.Commit merge)
        {
            WorkingDirectory = repo;
            Context = repo;
            Args = $"rev-list --count {GetRange(merge)}";
        }

        public async Task<int?> GetResultAsync()
        {
            var result = await ReadToEndAsync().ConfigureAwait(false);
            return result.IsSuccess && int.TryParse(result.StdOut.Trim(), out var count) ? count : null;
        }

        public static string GetRange(Models.Commit merge)
        {
            var builder = new StringBuilder();
            for (var i = 1; i < merge.Parents.Count; i++)
                builder.Append(merge.Parents[i]).Append(' ');
            builder.Append('^').Append(merge.Parents[0]);
            return builder.ToString();
        }
    }
}
