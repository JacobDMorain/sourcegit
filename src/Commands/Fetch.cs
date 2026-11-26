using System.Text;

namespace SourceGit.Commands
{
    public class Fetch : Command
    {
        public Fetch(string repo, Models.Remote remote, bool noTags, bool force, bool forceRefresh = false)
        {
            WorkingDirectory = repo;
            Context = repo;
            SSHKey = remote.PrivateSSHKey;

            var builder = new StringBuilder(512);
            builder.Append("fetch --progress --verbose ");
            if (forceRefresh)
            {
                // Limit forced updates and pruning to remote branches, regardless of configured refspecs.
                builder.Append("--force --prune --no-prune-tags --no-tags --refmap= ");
                builder.Append(remote.Name.Quoted()).Append(' ');
                builder.Append($"+refs/heads/*:refs/remotes/{remote.Name}/*".Quoted());
            }
            else
            {
                builder.Append(noTags ? "--no-tags " : "--tags ");
                if (force)
                    builder.Append("--force ");
                builder.Append(remote.Name.Quoted());
            }

            Args = builder.ToString();
        }

        public Fetch(string repo, Models.Remote remote)
        {
            WorkingDirectory = repo;
            Context = repo;
            SSHKey = remote.PrivateSSHKey;
            RaiseError = false;
            Args = $"fetch --progress --verbose {remote.Name}";
        }

        public Fetch(string repo, Models.Remote remote, Models.Branch remoteBranch, Models.Branch local)
        {
            WorkingDirectory = repo;
            Context = repo;
            SSHKey = remote.PrivateSSHKey;
            Args = $"fetch --progress --verbose {remote.Name} {remoteBranch.Name}:{local.Name}";
        }
    }
}
