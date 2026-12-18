using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Planuoklis.App;

namespace Planuoklis.Api;

// Runs before every action of ClientController (see the [TypeFilter] on it).
// 1) Who is asking: the client id and password from the Authorization header ("Basic " + base64("id:password")).
// 2) May they: only if the {clientId} in the URL is that same client. Changing the id in the URL gives 403.
// Setting context.Result stops the request: the controller action never runs.
// Nothing is remembered between requests: the header is checked against the client's file every time.
public sealed class TenantAuthorizationFilter : IAuthorizationFilter
{
    private readonly string _dataFolder;

    public TenantAuthorizationFilter(IConfiguration configuration)
    {
        _dataFolder = configuration["DataFolder"]!;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        string? loggedInId = LoggedInClientId(context.HttpContext.Request.Headers.Authorization.ToString());
        if (loggedInId is null)
        {
            context.Result = new UnauthorizedResult();                              // 401
            return;
        }

        string requestedId = (string)context.RouteData.Values["clientId"]!;
        if (requestedId != loggedInId)
            context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);  // 403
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
