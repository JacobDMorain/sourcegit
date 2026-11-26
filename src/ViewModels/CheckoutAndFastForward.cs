using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    public class CheckoutAndFastForward : Popup
    {
        public Models.Branch LocalBranch
        {
            get;
        }

        public Models.Branch RemoteBranch
        {
            get;
        }

        public bool HasLocalChanges
        {
            get => _repo.LocalChangesCount > 0;
        }

        public Models.DealWithLocalChanges DealWithLocalChanges
        {
            get;
            set;
        }

        public CheckoutAndFastForward(Repository repo, Models.Branch localBranch, Models.Branch remoteBranch)
        {
            _repo = repo;
            LocalBranch = localBranch;
            RemoteBranch = remoteBranch;

            DealWithLocalChanges = Preferences.Instance.UseStashAndReapplyByDefault ?
                Models.DealWithLocalChanges.StashAndReapply :
                Models.DealWithLocalChanges.DoNothing;
        }

        public override async Task<bool> Sure()
        {
            using var lockWatcher = _repo.LockWatcher();
            ProgressDescription = $"Checkout and Fast-Forward '{LocalBranch.Name}' ...";

            var log = _repo.CreateLog($"Checkout and Fast-Forward '{LocalBranch.Name}' ...");
            Use(log);

            var branches = await new Commands.QueryBranches(_repo.FullPath).GetResultAsync();
            var local = branches.Find(b => b.FullName == LocalBranch.FullName);
            var remote = branches.Find(b => b.FullName == RemoteBranch.FullName);
            if (local == null || remote == null)
            {
                _repo.SendNotification(App.Text("Checkout.RemoteBranch.Missing", remote == null ? RemoteBranch.FriendlyName : LocalBranch.Name), true);
                log.Complete();
                return false;
            }

            var mergeBase = await new Commands.MergeBase(_repo.FullPath, local.Head, remote.Head).GetResultAsync();
            if (mergeBase != local.Head)
            {
                _repo.SendNotification(App.Text("Checkout.RemoteBranch.LocalCommits"), true);
                log.Complete();
                return false;
            }

            if (_repo.CurrentBranch is { IsDetachedHead: true })
            {
                var refs = await new Commands.QueryRefsContainsCommit(_repo.FullPath, _repo.CurrentBranch.Head).GetResultAsync();
                if (refs.Count == 0)
                {
                    var msg = App.Text("Checkout.WarnLostCommits");
                    var shouldContinue = await App.AskConfirmAsync(msg);
                    if (!shouldContinue)
                        return true;
                }
            }

            var succ = false;
            var needPopStash = false;

            if (DealWithLocalChanges == Models.DealWithLocalChanges.DoNothing)
            {
                succ = await CheckoutAsync(remote.Head, false, log);
            }
            else if (DealWithLocalChanges == Models.DealWithLocalChanges.StashAndReapply)
            {
                var changes = await new Commands.CountLocalChanges(_repo.FullPath, false).GetResultAsync();
                if (changes > 0)
                {
                    succ = await new Commands.Stash(_repo.FullPath)
                        .Use(log)
                        .PushAsync("CHECKOUT_AND_FASTFORWARD_AUTO_STASH", false);
                    if (!succ)
                    {
                        log.Complete();
                        _repo.MarkWorkingCopyDirtyManually();
                        return false;
                    }

                    needPopStash = true;
                }

                succ = await CheckoutAsync(remote.Head, false, log);
            }
            else
            {
                succ = await CheckoutAsync(remote.Head, true, log);
            }

            if (succ)
            {
                await _repo.AutoUpdateSubmodulesAsync(log);

                if (needPopStash)
                    await new Commands.Stash(_repo.FullPath)
                        .Use(log)
                        .PopAsync("stash@{0}");
            }

            await _repo.RefreshBranchesAsync();
            if (_repo.CurrentBranch != null)
                _repo.RefreshAfterCheckoutBranch(_repo.CurrentBranch);

            log.Complete();
            return succ;
        }

        private async Task<bool> CheckoutAsync(string remoteHead, bool force, Models.ICommandLog log)
        {
            var succ = await new Commands.Checkout(_repo.FullPath)
                .Use(log)
                .BranchAsync(LocalBranch.Name, force);
            if (!succ)
                return false;

            return await new Commands.Merge(_repo.FullPath, remoteHead, "--ff-only", false)
                .Use(log)
                .ExecAsync();
        }

        private readonly Repository _repo;
    }
}
