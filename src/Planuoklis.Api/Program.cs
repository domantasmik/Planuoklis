using System.Text.Json.Serialization;

// The REST API. Wiring only: the endpoints are in Controllers/ClientController.cs.
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));   // "High" instead of 2
WebApplication app = builder.Build();

// The web page: wwwroot/index.html at http://localhost:8080/. It only calls the controller.
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
app.Run();

// Lets the API tests start this app.
public partial class Program;
