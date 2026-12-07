using System.Text.Json.Serialization;
using FafsaEdits.Api;
using FafsaEdits.Api.Metrics;
using FafsaEdits.Core;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(o =>
    {
        // Enums travel as readable strings ("Invalid", "Error") rather than numbers.
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddEditRules(builder.Configuration);
builder.Services.AddSingleton<ValidationMetrics>();
builder.Services.Configure<ApiOptions>(builder.Configuration.GetSection(ApiOptions.SectionName));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Exposed so integration tests can host the app with WebApplicationFactory.
public partial class Program;
