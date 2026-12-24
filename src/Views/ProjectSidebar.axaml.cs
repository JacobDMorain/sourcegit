using System.IO;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SourceGit.Views
{
    public partial class ProjectSidebar : UserControl
    {
        public ProjectSidebar()
        {
            InitializeComponent();
        }

        private void OnOpenWorkspaceMenu(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && DataContext is ViewModels.Launcher launcher)
            {
                var menu = new ContextMenu();
                var preferences = ViewModels.Preferences.Instance;

                foreach (var workspace in preferences.Workspaces)
                {
                    var item = new MenuItem
                    {
                        Header = workspace.Name,
                        Icon = this.CreateMenuIcon(workspace.IsActive ? "Icons.Check" : "Icons.Workspace")
                    };
                    if (item.Icon is Avalonia.Controls.Shapes.Path icon)
                        icon.Fill = workspace.Brush;

                    item.Click += (_, ev) =>
                    {
                        if (!workspace.IsActive)
                            launcher.SwitchWorkspace(workspace);
                        ev.Handled = true;
                    };
                    menu.Items.Add(item);
                }

                menu.Items.Add(new MenuItem { Header = "-" });
                var configure = new MenuItem
                {
                    Header = App.Text("Workspace.Configure"),
                    Icon = this.CreateMenuIcon("Icons.Settings")
                };
                configure.Click += async (_, ev) =>
                {
                    await this.ShowDialogAsync(new ViewModels.ConfigureWorkspace());
                    ev.Handled = true;
                };
                menu.Items.Add(configure);
                menu.Open(button);
            }

            e.Handled = true;
        }

        private void OnClearSearch(object sender, RoutedEventArgs e)
        {
            ViewModels.Welcome.Instance.ClearSearchFilter();
            e.Handled = true;
        }

        private void OnProjectNodePressed(object sender, PointerPressedEventArgs e)
        {
            if (sender is Border { DataContext: ViewModels.RepositoryNode node } &&
                e.GetCurrentPoint(sender as Visual).Properties.IsLeftButtonPressed &&
                node.IsRepository)
            {
                node.Open();
                e.Handled = true;
            }
        }

        private void OnProjectNodeContextRequested(object sender, ContextRequestedEventArgs e)
        {
            if (sender is not Border { DataContext: ViewModels.RepositoryNode node } border)
                return;

            var menu = new ContextMenu();
            if (node.IsRepository && Directory.Exists(node.Id))
            {
                var open = new MenuItem
                {
                    Header = App.Text("Welcome.OpenOrInit"),
                    Icon = this.CreateMenuIcon("Icons.Folder.Open")
                };
                open.Click += (_, ev) =>
                {
                    node.Open();
                    ev.Handled = true;
                };
                menu.Items.Add(open);

                var explore = new MenuItem
                {
                    Header = App.Text("Repository.Explore"),
                    Icon = this.CreateMenuIcon("Icons.Explore")
                };
                explore.Click += (_, ev) =>
                {
                    node.OpenInFileManager();
                    ev.Handled = true;
                };
                menu.Items.Add(explore);

                var terminal = new MenuItem
                {
                    Header = App.Text("Repository.Terminal"),
                    Icon = this.CreateMenuIcon("Icons.Terminal")
                };
                terminal.Click += (_, ev) =>
                {
                    node.OpenTerminal();
                    ev.Handled = true;
                };
                menu.Items.Add(terminal);
                menu.Items.Add(new MenuItem { Header = "-" });

                var refreshStatus = new MenuItem
                {
                    Header = App.Text("Welcome.RefreshStatus"),
                    Icon = this.CreateMenuIcon("Icons.Loading")
                };
                refreshStatus.Click += async (_, ev) =>
                {
                    await node.UpdateStatusAsync(true, null);
                    ev.Handled = true;
                };
                menu.Items.Add(refreshStatus);
                menu.Items.Add(new MenuItem { Header = "-" });

                if (node.IsOpened && DataContext is ViewModels.Launcher launcher)
                {
                    var close = new MenuItem
                    {
                        Header = App.Text("PageTabBar.Tab.Close"),
                        Icon = this.CreateMenuIcon("Icons.Close")
                    };
                    close.Click += (_, ev) =>
                    {
                        launcher.CloseRepositoryProject(node);
                        ev.Handled = true;
                    };
                    menu.Items.Add(close);
                    menu.Items.Add(new MenuItem { Header = "-" });
                }
            }

            if (!node.IsRepository)
            {
                if (node.SubNodes.Count > 0)
                {
                    var openAll = new MenuItem
                    {
                        Header = App.Text("Welcome.OpenAllInNode"),
                        Icon = this.CreateMenuIcon("Icons.Folder.Open")
                    };
                    openAll.Click += (_, ev) =>
                    {
                        node.Open();
                        ev.Handled = true;
                    };
                    menu.Items.Add(openAll);

                    var refreshStatus = new MenuItem
                    {
                        Header = App.Text("Welcome.RefreshStatus"),
                        Icon = this.CreateMenuIcon("Icons.Loading")
                    };
                    refreshStatus.Click += async (_, ev) =>
                    {
                        await node.UpdateStatusAsync(true, null);
                        ev.Handled = true;
                    };
                    menu.Items.Add(refreshStatus);
                    menu.Items.Add(new MenuItem { Header = "-" });
                }

                var addSubFolder = new MenuItem
                {
                    Header = App.Text("Welcome.AddSubFolder"),
                    Icon = this.CreateMenuIcon("Icons.Folder.Add")
                };
                addSubFolder.Click += (_, ev) =>
                {
                    node.AddSubFolder();
                    ev.Handled = true;
                };
                menu.Items.Add(addSubFolder);
            }

            var edit = new MenuItem
            {
                Header = App.Text("Welcome.Edit"),
                Icon = this.CreateMenuIcon("Icons.Edit")
            };
            edit.Click += (_, ev) =>
            {
                node.Edit();
                ev.Handled = true;
            };
            menu.Items.Add(edit);

            var move = new MenuItem
            {
                Header = App.Text("Welcome.Move"),
                Icon = this.CreateMenuIcon("Icons.MoveTo")
            };
            move.Click += (_, ev) =>
            {
                node.Move();
                ev.Handled = true;
            };
            menu.Items.Add(move);

            var copy = new MenuItem
            {
                Header = App.Text("Copy"),
                Icon = this.CreateMenuIcon("Icons.Copy")
            };
            copy.Click += async (_, ev) =>
            {
                await this.CopyTextAsync(node.Id);
                ev.Handled = true;
            };
            menu.Items.Add(copy);
            menu.Items.Add(new MenuItem { Header = "-" });

            var delete = new MenuItem
            {
                Header = App.Text("Welcome.Delete"),
                Icon = this.CreateMenuIcon("Icons.Clear")
            };
            delete.Click += (_, ev) =>
            {
                node.Delete();
                ev.Handled = true;
            };
            menu.Items.Add(delete);

            menu.Open(border);
            e.Handled = true;
        }
    }
}
