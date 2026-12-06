namespace Planuoklis.Scheduler;

// Thrown instead of returning a plan when the input is wrong. Lists every problem found.
public sealed class InvalidInputException : Exception
{
    public List<string> Problems { get; }

    public InvalidInputException(List<string> problems)
        : base("Invalid input: " + string.Join(" ", problems))
    {
        Problems = problems;
    }
}
