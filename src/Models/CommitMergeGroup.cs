using System.Collections.Generic;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.Models
{
    public class CommitMergeGroup : ObservableObject
    {
        public List<Commit> Commits { get; } = [];

        public int? Count
        {
            get => _count;
            set
            {
                if (SetProperty(ref _count, value))
                {
                    OnPropertyChanged(nameof(Summary));
                    OnPropertyChanged(nameof(CanToggle));
                }
            }
        }

        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (SetProperty(ref _isExpanded, value))
                {
                    OnPropertyChanged(nameof(Summary));
                    OnPropertyChanged(nameof(CanLoadMore));
                }
            }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                if (SetProperty(ref _isLoading, value))
                {
                    OnPropertyChanged(nameof(Summary));
                    OnPropertyChanged(nameof(CanToggle));
                    OnPropertyChanged(nameof(CanLoadMore));
                }
            }
        }

        public bool IsCounting { get; set; }
        public bool HasLoaded { get; set; }

        public bool HasMore
        {
            get => _hasMore;
            set
            {
                if (SetProperty(ref _hasMore, value))
                    OnPropertyChanged(nameof(CanLoadMore));
            }
        }

        public bool CanToggle => !IsLoading && Count != 0;
        public bool CanLoadMore => IsExpanded && HasMore && !IsLoading;

        public string Summary
        {
            get
            {
                if (IsLoading)
                    return App.Text("Histories.Mainline.Loading");

                if (IsExpanded)
                    return Count.HasValue ?
                        App.Text("Histories.Mainline.CollapseCount", Commits.Count, Count.Value) :
                        App.Text("Histories.Mainline.Collapse", Commits.Count);

                return Count.HasValue ?
                    App.Text("Histories.Mainline.ExpandCount", Count.Value) :
                    App.Text("Histories.Mainline.Expand");
            }
        }

        private int? _count;
        private bool _isExpanded;
        private bool _isLoading;
        private bool _hasMore;
    }
}
