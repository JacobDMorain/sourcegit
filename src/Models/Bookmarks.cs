namespace SourceGit.Models
{
    public class BookmarkColor
    {
        public int Index { get; }
        public string Name => App.Text($"Bookmark.Color.{_name}");
        public Avalonia.Media.IBrush LightBrush { get; }
        public Avalonia.Media.IBrush DarkBrush { get; }

        public BookmarkColor(int index, string name, uint light = 0, uint dark = 0)
        {
            Index = index;
            _name = name;
            LightBrush = light == 0 ? null : new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.FromUInt32(light));
            DarkBrush = dark == 0 ? null : new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.FromUInt32(dark));
        }

        private readonly string _name;
    }

    public static class Bookmarks
    {
        // Keep the original indices and color families for existing repository bookmarks.
        public static readonly BookmarkColor[] Colors = [
            new(0, "Default"),
            new(1, "Red", 0xFFDC2626, 0xFFFF6B6B),
            new(2, "Orange", 0xFFC65D00, 0xFFFFA13D),
            new(3, "Gold", 0xFF987300, 0xFFF2D34F),
            new(4, "Green", 0xFF16803C, 0xFF49CE79),
            new(5, "Teal", 0xFF0C807D, 0xFF3EC9BC),
            new(6, "SkyBlue", 0xFF0095CF, 0xFF4CCBF0),
            new(7, "Purple", 0xFF8545C1, 0xFFC495F5),
            new(8, "Blue", 0xFF255ED5, 0xFF79A9FF),
            new(9, "Pink", 0xFFC62C78, 0xFFFF8CBC),
            new(10, "Magenta", 0xFFA823A1, 0xFFE97AE2),
            new(11, "Lime", 0xFF63830A, 0xFFB4D94E),
            new(12, "Brown", 0xFF8D552B, 0xFFCD9D73),
            new(13, "Slate", 0xFF667085, 0xFFA7B3C5),
            new(14, "Burgundy", 0xFF8E2644, 0xFFCC6475),
            new(15, "Indigo", 0xFF4F46A5, 0xFF9B98F0),
        ];

        public static Avalonia.Media.IBrush Get(int i, bool dark = false)
        {
            if (i < 0 || i >= Colors.Length)
                return null;

            return dark ? Colors[i].DarkBrush : Colors[i].LightBrush;
        }
    }
}
