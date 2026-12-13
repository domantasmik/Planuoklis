namespace Planuoklis.Scheduler;

// An item that got no time, and why.
public sealed record Unplaced
{
    public required Flexible Item { get; init; }
    public required UnplacedCause Cause { get; init; }

    // The rules to blame, e.g. ["HR9"]. Only filled when Cause = BlockedByRules.
    public string[] RuleIds { get; init; } = [];

    // The same rules in words, e.g. ["HR9: must end by its deadline"].
    public string[] Reasons { get; init; } = [];
}
