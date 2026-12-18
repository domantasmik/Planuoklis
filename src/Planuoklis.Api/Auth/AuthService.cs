using System.Text;
using Planuoklis.App;

namespace Planuoklis.Api;

// Every controller method calls IsLoggedIn, then CanAccess, before doing anything.
// 1) Who is asking: the client id and password from the Authorization header ("Basic " + base64("id:password")).
// 2) May they: only if the {clientId} in the URL is that same client. Changing the id in the URL gives 403.
// Nothing is remembered between requests: the header is checked against the client's file every time.
public sealed class AuthService
{
    private readonly string _dataFolder;

    public AuthService(string dataFolder)
    {
        _dataFolder = dataFolder;
    }

    // Who are you: true if the header holds an existing client id with its correct password. False → 401.
    public bool IsLoggedIn(HttpRequest request) => LoggedInClientId(request) is not null;

    // Can you touch this: true if the {clientId} in the URL is the logged-in client. False → 403.
    public bool CanAccess(HttpRequest request, string clientId) => LoggedInClientId(request) == clientId;

    // "Basic dGVzdENsaWVudDE6dGVzdDE=" → "testClient1" if that client exists and the password matches, else null.
    private string? LoggedInClientId(HttpRequest request)
    {
        string header = request.Headers.Authorization.ToString();
        if (!header.StartsWith("Basic "))
            return null;

        string idAndPassword;
        try
        {
            idAndPassword = Encoding.UTF8.GetString(Convert.FromBase64String(header["Basic ".Length..]));
        }
        catch (FormatException)
        {
            return null;
        }

        string[] parts = idAndPassword.Split(':', 2);
        if (parts.Length != 2)
            return null;

        try
        {
            JsonClientRepository repository = new JsonClientRepository(_dataFolder, parts[0]);
            if (!repository.Exists())
                return null;

            Client client = repository.Load();
            return client.Password != "" && client.Password == parts[1] ? client.Id : null;
        }
        catch (ArgumentException)   // an id like "../x"
        {
            return null;
        }
    }
}
