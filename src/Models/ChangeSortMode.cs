namespace SourceGit.Models
{
    public enum ChangeSortMode
    {
        Path,
        Status,
    }

    public static class ChangeSort
    {
        public static int Compare(Change left, Change right, bool isUnstaged, bool descending = false)
        {
            var leftState = isUnstaged ? left.WorkTree : left.Index;
            var rightState = isUnstaged ? right.WorkTree : right.Index;
            if (leftState == ChangeState.Conflicted && rightState != ChangeState.Conflicted)
                return -1;
            if (rightState == ChangeState.Conflicted && leftState != ChangeState.Conflicted)
                return 1;

            var result = GetStatusOrder(leftState).CompareTo(GetStatusOrder(rightState));
            if (result == 0)
                result = NumericSort.Compare(left.Path, right.Path);
            return descending ? -result : result;
        }

        public static ChangeState GetGroupState(ChangeState state)
        {
            return state switch
            {
                ChangeState.TypeChanged => ChangeState.Modified,
                ChangeState.Untracked => ChangeState.Added,
                _ => state,
            };
        }

        private static int GetStatusOrder(ChangeState state)
        {
            return state switch
            {
                ChangeState.Conflicted => 0,
                ChangeState.Modified or ChangeState.TypeChanged => 1,
                ChangeState.Added or ChangeState.Untracked => 2,
                ChangeState.Deleted => 3,
                ChangeState.Renamed => 4,
                ChangeState.Copied => 5,
                _ => 6,
            };
        }
    }
}
