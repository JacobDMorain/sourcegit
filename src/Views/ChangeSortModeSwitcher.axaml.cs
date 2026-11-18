using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace SourceGit.Views
{
    public partial class ChangeSortModeSwitcher : UserControl
    {
        public static readonly DirectProperty<ChangeSortModeSwitcher, Models.ChangeSortMode> SortModeProperty =
            AvaloniaProperty.RegisterDirect<ChangeSortModeSwitcher, Models.ChangeSortMode>(
                nameof(SortMode), static o => o.SortMode, static (o, v) => o.SortMode = v);

        public Models.ChangeSortMode SortMode
        {
            get => _sortMode;
            set => SetAndRaise(SortModeProperty, ref _sortMode, value);
        }

        public static readonly DirectProperty<ChangeSortModeSwitcher, bool> IsDescendingProperty =
            AvaloniaProperty.RegisterDirect<ChangeSortModeSwitcher, bool>(
                nameof(IsDescending), static o => o.IsDescending, static (o, v) => o.IsDescending = v);

        public bool IsDescending
        {
            get => _isDescending;
            set => SetAndRaise(IsDescendingProperty, ref _isDescending, value);
        }

        public ChangeSortModeSwitcher()
        {
            InitializeComponent();
        }

        public void SwitchTo(Models.ChangeSortMode mode)
        {
            if (SortMode == mode)
                IsDescending = !IsDescending;
            else
            {
                IsDescending = false;
                SortMode = mode;
            }
        }

        private void OnOpenMenu(object sender, RoutedEventArgs e)
        {
            if (sender is Button button)
            {
                var menu = new ContextMenu() { Placement = PlacementMode.BottomEdgeAlignedLeft };
                foreach (var mode in new[] { Models.ChangeSortMode.Path, Models.ChangeSortMode.Status })
                {
                    var header = App.Text(mode == Models.ChangeSortMode.Path ? "WorkingCopy.Sort.ByPath" : "WorkingCopy.Sort.ByStatus");
                    var item = new MenuItem() { Header = header };
                    if (SortMode == mode)
                    {
                        item.Header = $"{header} ({App.Text(IsDescending ? "WorkingCopy.Sort.Descending" : "WorkingCopy.Sort.Ascending")})";
                        item.Icon = this.CreateMenuIcon(IsDescending ? "Icons.Down" : "Icons.Up");
                    }

                    item.Click += (_, ev) =>
                    {
                        SwitchTo(mode);
                        ev.Handled = true;
                    };
                    menu.Items.Add(item);
                }

                menu.Open(button);
            }

            e.Handled = true;
        }

        private Models.ChangeSortMode _sortMode = Models.ChangeSortMode.Path;
        private bool _isDescending = false;
    }
}
