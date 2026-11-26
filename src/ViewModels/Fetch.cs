using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    public class Fetch : Popup
    {
        public List<Models.Remote> Remotes
        {
            get => _repo.Remotes;
        }

        public bool IsFetchAllRemoteVisible
        {
            get;
        }

        public bool ForceRefresh
        {
            get;
        }

        public bool FetchAllRemotes
        {
            get => _fetchAllRemotes;
            set
            {
                if (!ForceRefresh && SetProperty(ref _fetchAllRemotes, value) && IsFetchAllRemoteVisible)
                    _repo.UIStates.FetchAllRemotes = value;
            }
        }

        public Models.Remote SelectedRemote
        {
            get;
            set;
        }

        public bool NoTags
        {
            get => ForceRefresh || _repo.UIStates.FetchWithoutTags;
            set
            {
                if (!ForceRefresh)
                    _repo.UIStates.FetchWithoutTags = value;
            }
        }

        public bool Force
        {
            get => ForceRefresh || _repo.UIStates.EnableForceOnFetch;
            set
            {
                if (!ForceRefresh)
                    _repo.UIStates.EnableForceOnFetch = value;
            }
        }

        public Fetch(Repository repo, Models.Remote preferredRemote = null, bool forceRefresh = false)
        {
            _repo = repo;
            ForceRefresh = forceRefresh;
            IsFetchAllRemoteVisible = repo.Remotes.Count > 1 && preferredRemote == null;
            _fetchAllRemotes = IsFetchAllRemoteVisible && (forceRefresh || _repo.UIStates.FetchAllRemotes);
            CanTerminate = true;

            if (preferredRemote != null)
            {
                SelectedRemote = preferredRemote;
            }
            else if (!string.IsNullOrEmpty(_repo.Settings.DefaultRemote))
            {
                var def = _repo.Remotes.Find(r => r.Name == _repo.Settings.DefaultRemote);
                SelectedRemote = def ?? _repo.Remotes[0];
            }
            else
            {
                SelectedRemote = _repo.Remotes[0];
            }
        }

        public override async Task<bool> Sure()
        {
            using var lockWatcher = _repo.LockWatcher();

            var navigateToUpstreamHEAD = _repo.IsDashboardVisible &&
                _repo.Histories?.SelectedCommits.Count == 1 &&
                _repo.Histories.SelectedCommits[0].IsCurrentHead;

            var log = _repo.CreateLog(ForceRefresh ? "Force Refresh Remote Branches" : "Fetch");
            Use(log);

            using var cancellation = new CancellationTokenSource();
            _cancellation = cancellation;
            var token = _cancellation.Token;
            var succ = true;

            if (FetchAllRemotes)
            {
                foreach (var remote in _repo.Remotes)
                {
                    succ &= await new Commands.Fetch(_repo.FullPath, remote, NoTags, Force, ForceRefresh)
                        .WithCancellation(token)
                        .Use(log)
                        .ExecAsync();

                    if (token.IsCancellationRequested)
                        break;
                }
            }
            else
            {
                succ = await new Commands.Fetch(_repo.FullPath, SelectedRemote, NoTags, Force, ForceRefresh)
                    .WithCancellation(token)
                    .Use(log)
                    .ExecAsync();
            }

            log.Complete();

            await _repo.RefreshBranchesAsync();
            if (!NoTags)
                _repo.RefreshTags();

            if (succ && navigateToUpstreamHEAD && !token.IsCancellationRequested)
            {
                var upstream = _repo.CurrentBranch?.Upstream;
                if (!string.IsNullOrEmpty(upstream))
                {
                    var upstreamHead = await new Commands.QueryRevisionByRefName(_repo.FullPath, upstream.Substring(13)).GetResultAsync();
                    _repo.NavigateToCommit(upstreamHead, true);
                }
            }

            if (succ && !token.IsCancellationRequested)
            {
                _repo.MarkFetched();
                if (ForceRefresh)
                    _repo.SendNotification(App.Text("Fetch.ForceRefresh.Success"));
            }

            _repo.RefreshCommits();
            _cancellation = null;
            return succ || token.IsCancellationRequested;
        }

        public override void Terminate()
        {
            // Just fire cancel event and UI will auto wait the `Sure` complete
            var _ = _cancellation?.CancelAsync();
        }

        private readonly Repository _repo = null;
        private bool _fetchAllRemotes = false;
        private CancellationTokenSource _cancellation = null;
    }
}
