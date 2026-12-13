namespace Planuoklis.Scheduler;

// Explains why an item got no time (design document, section 3).
// No free stretch long enough anywhere → NoFreeTime.
// Otherwise only free times are looked at: a rule that is the only one rejecting some free time is a reason,
// because without it that time would work. If no free time is rejected by just one rule,
// every rule that rejected any free time is a reason.
public static class ReasonFinder
{
    public static Unplaced Find(Flexible item, Grid grid, Settings settings, IHardRule[] rules)
    {
        bool anyFreeTime = false;
        HashSet<string> onlyBlockers = new HashSet<string>();
        HashSet<string> allBlockers = new HashSet<string>();

        foreach (DateTime start in grid.CellStarts)
        {
            DateTime end = start.AddMinutes(item.Minutes);
            if (!grid.IsFree(start, end))
                continue;
            anyFreeTime = true;

            List<string> failed = new List<string>();
            foreach (IHardRule rule in rules)
                if (!rule.Allows(item, start, end, grid, settings))
                    failed.Add(rule.Id);

            if (failed.Count == 1)
                onlyBlockers.Add(failed[0]);
            allBlockers.UnionWith(failed);
        }

        if (!anyFreeTime)
            return new Unplaced { Item = item, Cause = UnplacedCause.NoFreeTime };

        HashSet<string> blamedIds = onlyBlockers.Count > 0 ? onlyBlockers : allBlockers;

        // Same order as the rule list, so the result is always the same.
        IHardRule[] blamed = rules.Where(rule => blamedIds.Contains(rule.Id)).ToArray();
        return new Unplaced
        {
            Item = item,
            Cause = UnplacedCause.BlockedByRules,
            RuleIds = blamed.Select(rule => rule.Id).ToArray(),
            Reasons = blamed.Select(rule => $"{rule.Id}: {rule.Description}").ToArray()
        };
    }
}
