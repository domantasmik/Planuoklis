namespace Planuoklis.Scheduler;

// Why an item got no time.
// NoFreeTime     = no free stretch long enough anywhere in the productive time.
// BlockedByRules = free time exists, but hard rules rejected all of it.
public enum UnplacedCause { NoFreeTime, BlockedByRules }
