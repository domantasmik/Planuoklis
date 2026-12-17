using System.Text;
using Planuoklis.App;

namespace Planuoklis.Api;

// Runs before every /clients/{clientId}/... endpoint.
// 1) Who is asking: the client id and password from the Authorization header ("Basic " + base64("id:password")).
// 2) May they: only if the {clientId} in the URL is that same client. Changing the id in the URL gives 403.
// Nothing is remembered between requests: the header is checked against the client's file every time.
public sealed class TenantAuthorizationFilter : IEndpointFilter
{
    private readonly string _dataFolder;

    public TenantAuthorizationFilter(string dataFolder)
    {
        _dataFolder = dataFolder;
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        HttpRequest request = context.HttpContext.Request;

        string? loggedInId = LoggedInClientId(request.Headers.Authorization.ToString());
        if (loggedInId is null)
            return Results.Unauthorized();

        string requestedId = (string)request.RouteValues["clientId"]!;
        if (requestedId != loggedInId)
            return Results.StatusCode(StatusCodes.Status403Forbidden);

        return await next(context);
    }

    // "Basic dGVzdENsaWVudDE6dGVzdDE=" → "testClient1" if that client exists and the password matches, else null.
    private string? LoggedInClientId(string header)
    {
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
