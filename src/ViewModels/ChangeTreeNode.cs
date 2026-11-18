using System.Collections.Generic;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    public class ChangeTreeNode : ObservableObject
    {
        public string FullPath { get; set; }
        public string DisplayName { get; set; }
        public int Depth { get; private set; } = 0;
        public Models.Change Change { get; set; } = null;
        public List<ChangeTreeNode> Children { get; set; } = new List<ChangeTreeNode>();
        public bool IsGroup { get; private set; } = false;
        public string GroupCountInfo { get; private set; } = string.Empty;
        public string FolderKey { get; private set; }
        public string DirectoryName { get; private set; } = string.Empty;

        public bool IsFolder
        {
            get => Change == null && !IsGroup;
        }

        public bool ShowConflictMarker
        {
            get => Change is { IsConflicted: true };
        }

        public string ConflictMarker
        {
            get => Change?.ConflictMarker ?? string.Empty;
        }

        public bool IsExpanded
        {
            get => _isExpanded;
            set => SetProperty(ref _isExpanded, value);
        }

        public ChangeTreeNode(Models.Change c, Models.ChangeViewMode viewMode = Models.ChangeViewMode.Tree)
        {
            FullPath = c.Path;
            FolderKey = FullPath;
            DisplayName = viewMode == Models.ChangeViewMode.List ? c.Path : Path.GetFileName(c.Path);
            DirectoryName = viewMode == Models.ChangeViewMode.Grid ? Path.GetDirectoryName(c.Path) : string.Empty;
            Change = c;
            IsExpanded = false;
        }

        public ChangeTreeNode(string path, bool isExpanded)
        {
            FullPath = path;
            FolderKey = FullPath;
            DisplayName = Path.GetFileName(path);
            IsExpanded = isExpanded;
        }

        public static List<ChangeTreeNode> Build(IList<Models.Change> changes, HashSet<string> folded, bool compactFolders,
            Models.ChangeSortMode sortMode = Models.ChangeSortMode.Path, bool isUnstaged = false, bool descending = false)
        {
            var nodes = new List<ChangeTreeNode>();
            var folders = new Dictionary<string, ChangeTreeNode>();

            foreach (var c in changes)
            {
                var sepIdx = c.Path.IndexOf('/');
                if (sepIdx == -1)
                {
                    nodes.Add(new ChangeTreeNode(c));
                }
                else
                {
                    ChangeTreeNode lastFolder = null;

                    while (sepIdx != -1)
                    {
                        var folder = c.Path.Substring(0, sepIdx);
                        if (folders.TryGetValue(folder, out var value))
                        {
                            lastFolder = value;
                        }
                        else if (lastFolder == null)
                        {
                            lastFolder = new ChangeTreeNode(folder, !folded.Contains(folder));
                            folders.Add(folder, lastFolder);
                            InsertFolder(nodes, lastFolder);
                        }
                        else
                        {
                            var cur = new ChangeTreeNode(folder, !folded.Contains(folder));
                            folders.Add(folder, cur);
                            InsertFolder(lastFolder.Children, cur);
                            lastFolder = cur;
                        }

                        sepIdx = c.Path.IndexOf('/', sepIdx + 1);
                    }

                    lastFolder?.Children.Add(new ChangeTreeNode(c));
                }
            }

            if (compactFolders)
            {
                foreach (var node in nodes)
                    Compact(node);
            }

            SortAndSetDepth(nodes, 0, sortMode, isUnstaged, descending);

            folders.Clear();
            return nodes;
        }

        public static List<ChangeTreeNode> BuildGrouped(IList<Models.Change> changes, HashSet<string> folded,
            bool compactFolders, Models.ChangeViewMode viewMode, bool isUnstaged, bool descending)
        {
            var sorted = new List<Models.Change>(changes);
            sorted.Sort((l, r) => Models.ChangeSort.Compare(l, r, isUnstaged, descending));
            var groups = new List<ChangeTreeNode>();
            var offset = 0;
            while (offset < sorted.Count)
            {
                var state = Models.ChangeSort.GetGroupState(isUnstaged ? sorted[offset].WorkTree : sorted[offset].Index);
                var end = offset + 1;
                while (end < sorted.Count && Models.ChangeSort.GetGroupState(isUnstaged ? sorted[end].WorkTree : sorted[end].Index) == state)
                    end++;

                var files = sorted.GetRange(offset, end - offset);
                var group = new ChangeTreeNode($"\0status/{state}", true)
                {
                    IsGroup = true,
                    Depth = -1,
                    DisplayName = App.Text($"WorkingCopy.Group.{state}"),
                    GroupCountInfo = $"({files.Count})",
                };

                if (viewMode == Models.ChangeViewMode.Tree)
                {
                    group.Children = Build(files, [], compactFolders, Models.ChangeSortMode.Path, isUnstaged, descending);
                    SetGroupFolderKeys(group.Children, group.FullPath, folded);
                }
                else
                {
                    foreach (var file in files)
                        group.Children.Add(new ChangeTreeNode(file, viewMode));
                }

                groups.Add(group);
                offset = end;
            }

            return groups;
        }

        private static void SetGroupFolderKeys(List<ChangeTreeNode> nodes, string groupKey, HashSet<string> folded)
        {
            foreach (var node in nodes)
            {
                if (!node.IsFolder)
                    continue;

                node.FolderKey = $"{groupKey}/{node.FullPath}";
                node.IsExpanded = !folded.Contains(node.FolderKey) && !folded.Contains(node.FullPath);
                SetGroupFolderKeys(node.Children, groupKey, folded);
            }
        }

        private static void InsertFolder(List<ChangeTreeNode> collection, ChangeTreeNode subFolder)
        {
            for (int i = 0; i < collection.Count; i++)
            {
                if (!collection[i].IsFolder)
                {
                    collection.Insert(i, subFolder);
                    return;
                }
            }

            collection.Add(subFolder);
        }

        private static void Compact(ChangeTreeNode node)
        {
            var childrenCount = node.Children.Count;
            if (childrenCount == 0)
                return;

            if (childrenCount > 1)
            {
                foreach (var c in node.Children)
                    Compact(c);
                return;
            }

            var child = node.Children[0];
            if (child.Change != null)
                return;

            node.FullPath = $"{node.FullPath}/{child.DisplayName}";
            node.FolderKey = node.FullPath;
            node.DisplayName = $"{node.DisplayName} / {child.DisplayName}";
            node.IsExpanded = child.IsExpanded;
            node.Children = child.Children;
            Compact(node);
        }

        private static void SortAndSetDepth(List<ChangeTreeNode> nodes, int depth, Models.ChangeSortMode sortMode, bool isUnstaged, bool descending)
        {
            foreach (var node in nodes)
            {
                node.Depth = depth;
                if (node.IsFolder)
                    SortAndSetDepth(node.Children, depth + 1, sortMode, isUnstaged, descending);
            }

            nodes.Sort((l, r) =>
            {
                if (!l.IsFolder && !r.IsFolder && sortMode == Models.ChangeSortMode.Status)
                    return Models.ChangeSort.Compare(l.Change, r.Change, isUnstaged, descending);

                if (l.IsFolder == r.IsFolder)
                {
                    var result = Models.NumericSort.Compare(l.DisplayName, r.DisplayName);
                    return descending ? -result : result;
                }
                return l.IsFolder ? -1 : 1;
            });
        }

        private bool _isExpanded = true;
    }
}
