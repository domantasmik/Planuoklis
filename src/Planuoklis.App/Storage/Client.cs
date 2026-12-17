namespace Planuoklis.App;

// One client: who they are and their data.
public sealed record Client
{
    // What is typed at startup, e.g. "anna". Also the file name.
    public required string Id { get; init; }

    // Shown in the app, e.g. "Plan for Anna".
    public required string Name { get; init; }

    // Checked on every API request together with the Id. Kept as plain text: a course demo, not a real secret.
    public string Password { get; init; } = "";

    public required ClientData Data { get; init; }
}
