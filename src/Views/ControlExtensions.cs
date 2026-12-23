using System;
using System.Threading.Tasks;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;

namespace SourceGit.Views
{
    public static class ControlExtensions
    {
        public static Control CreateFromViewModels(object data)
        {
            var dataTypeName = data.GetType().FullName;
            if (string.IsNullOrEmpty(dataTypeName) || !dataTypeName.Contains(".ViewModels.", StringComparison.Ordinal))
                return null;

            var viewTypeName = dataTypeName.Replace(".ViewModels.", ".Views.");
            var viewType = Type.GetType(viewTypeName);
            if (viewType != null)
                return Activator.CreateInstance(viewType) as Control;

            return null;
        }

        public static async Task CopyTextAsync(this Control control, string text)
        {
            var topLevel = TopLevel.GetTopLevel(control) as Window;
            if (topLevel == null)
                return;

            try
            {
                if (topLevel.Clipboard is { } clipboard)
                    await clipboard.SetTextAsync(text);
            }
            catch (Exception e)
            {
                await new Alert().ShowAsync(topLevel, "Failed to copy text to clipboard: " + e.Message, true);
            }
        }

        public static Path CreateMenuIcon(this Control control, string iconKey)
        {
            if (control?.FindResource(iconKey) is StreamGeometry geo)
            {
                return new Path()
                {
                    Data = geo,
                    Width = 12,
                    Height = 12,
                    Stretch = Stretch.Uniform
                };
            }

            return null;
        }

        public static MenuItem CreateCopyRemoteURLItem(this Control control, Models.Remote remote)
        {
            var copy = new MenuItem();
            copy.Header = App.Text("RemoteCM.CopyURL");
            copy.Icon = control.CreateMenuIcon("Icons.Copy");
            copy.Click += async (_, e) =>
            {
                await control.CopyTextAsync(remote.URL);
                e.Handled = true;
            };
            return copy;
        }

        public static void AddBranchRemoteActions(this Control control, ItemsControl menu, ViewModels.Repository repo, Models.Branch branch)
        {
            if (branch.IsLocal)
            {
                var upstream = branch.Upstream;
                if (string.IsNullOrEmpty(upstream))
                    return;

                branch = repo.Branches.Find(x => !x.IsLocal && x.FullName == upstream);
                if (branch == null)
                    return;
            }

            var remote = repo.Remotes.Find(x => x.Name == branch.Remote);
            if (string.IsNullOrEmpty(remote?.URL))
                return;

            menu.Items.Add(control.CreateCopyRemoteURLItem(remote));
            if (remote.TryGetBranchURL(out var url, branch.Name))
            {
                var visit = new MenuItem();
                visit.Header = App.Text("BranchCM.OpenInBrowser");
                visit.Icon = control.CreateMenuIcon("Icons.OpenWith");
                ToolTip.SetTip(visit, url);
                visit.Click += (_, e) =>
                {
                    Native.OS.OpenBrowser(url);
                    e.Handled = true;
                };
                menu.Items.Add(visit);
            }
        }

        public static void ShowWindow(this Control control, object data)
        {
            if (data == null)
                return;

            if (data is not ChromelessWindow window)
            {
                window = CreateFromViewModels(data) as ChromelessWindow;
                if (window == null)
                    return;

                window.DataContext = data;
            }

            do
            {
                var owner = TopLevel.GetTopLevel(control) as Window;
                if (owner != null)
                {
                    // Get the screen where current window locates.
                    var screen = owner.Screens.ScreenFromWindow(owner) ?? owner.Screens.Primary;
                    if (screen == null)
                        break;

                    // Calculate the startup position (Center Screen Mode) of target window
                    var rect = new PixelRect(PixelSize.FromSize(window.ClientSize, owner.DesktopScaling));
                    var centeredRect = screen.WorkingArea.CenterRect(rect);
                    if (owner.Screens.ScreenFromPoint(centeredRect.Position) == null)
                        break;

                    // Use the startup position
                    window.WindowStartupLocation = WindowStartupLocation.Manual;
                    window.Position = centeredRect.Position;
                }
            } while (false);

            window.Show();
        }

        public static Task ShowDialogAsync(this Control control, object data)
        {
            var owner = TopLevel.GetTopLevel(control) as Window;
            if (owner == null)
                return null;

            if (data is ChromelessWindow window)
                return window.ShowDialog(owner);

            window = CreateFromViewModels(data) as ChromelessWindow;
            if (window != null)
            {
                window.DataContext = data;
                return window.ShowDialog(owner);
            }

            return null;
        }
    }
}
