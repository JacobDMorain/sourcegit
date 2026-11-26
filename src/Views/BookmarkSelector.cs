using System;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SourceGit.Views
{
    public partial class BookmarkSelector : UserControl
    {
        public static readonly DirectProperty<BookmarkSelector, int> BookmarkProperty =
            AvaloniaProperty.RegisterDirect<BookmarkSelector, int>(
                nameof(Bookmark),
                static o => o.Bookmark,
                static (o, v) => o.Bookmark = v);

        public int Bookmark
        {
            get => _bookmark;
            set => SetAndRaise(BookmarkProperty, ref _bookmark, value >= 0 && value < Models.Bookmarks.Colors.Length ? value : 0);
        }

        public BookmarkSelector()
        {
            InitializeComponent();
            AddHandler(KeyDownEvent, OnColorKeyDown, RoutingStrategies.Tunnel);
        }

        private void OnColorKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyModifiers != KeyModifiers.None)
                return;

            var next = e.Key switch
            {
                Key.Left => Bookmark - 1,
                Key.Right => Bookmark + 1,
                Key.Up => Bookmark < 8 ? Bookmark : Bookmark - 8,
                Key.Down => Bookmark + 8 >= Models.Bookmarks.Colors.Length ? Bookmark : Bookmark + 8,
                Key.Home => 0,
                Key.End => Models.Bookmarks.Colors.Length - 1,
                _ => -1,
            };

            if (e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End))
                return;

            Bookmark = Math.Clamp(next, 0, Models.Bookmarks.Colors.Length - 1);
            ColorPalette.ContainerFromIndex(Bookmark)?.Focus(NavigationMethod.Directional);
            e.Handled = true;
        }

        private int _bookmark = 0;
    }
}
