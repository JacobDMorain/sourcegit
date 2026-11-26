using System.Collections.Generic;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    public class DeleteUntrackedFiles : Popup
    {
        public List<Models.Change> Files { get; }

        public DeleteUntrackedFiles(Repository repo, List<Models.Change> files, Models.Change next)
        {
            _repo = repo;
            _next = next;
            Files = files.FindAll(c => c.IsUnstagedNew);
            Files.Sort((l, r) => Models.NumericSort.Compare(l.Path, r.Path));
        }

        public override async Task<bool> Sure()
        {
            using var lockWatcher = _repo.LockWatcher();
            ProgressDescription = $"Deleting {Files.Count} new files...";

            var log = _repo.CreateLog("Delete New Files");
            Use(log);

            var deleted = await Commands.DeleteUntrackedFiles.DeleteAsync(_repo.FullPath, Files, log);
            log.Complete();

            var remaining = _repo.WorkingCopy.SelectedUnstaged.Changes.FindAll(c => !deleted.Contains(c.Path));
            if (remaining.Count == 0 && _next != null)
                remaining.Add(_next);

            _repo.WorkingCopy.SelectedUnstaged = new ChangeSelection(remaining);
            _repo.MarkWorkingCopyDirtyManually();
            return true;
        }

        private readonly Repository _repo;
        private readonly Models.Change _next;
    }
}
