using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using QuickBite.Api.Common;
using QuickBite.Api.Data;
using QuickBite.Api.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Services ----------

// Controllers; enums travel as text in JSON ("MainCourse", not 1).
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// OpenAPI document + Scalar UI for trying the API in the browser.
builder.Services.AddOpenApi();

// Errors: one global handler that writes ProblemDetails JSON.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Database: PostgreSQL through EF Core. Sample data is added right after migrations run.
builder.Services.AddDbContext<QuickBiteDbContext>(options => options
    .UseNpgsql(builder.Configuration.GetConnectionString("QuickBite"))
    .UseSeeding((context, _) => SeedData.SeedAsync(context).GetAwaiter().GetResult())
    .UseAsyncSeeding((context, _, ct) => SeedData.SeedAsync(context, ct)));

// Delivery fee values come from configuration (US-10 AC8).
builder.Services.Configure<DeliveryFeeOptions>(builder.Configuration.GetSection(DeliveryFeeOptions.SectionName));

// The clock is injected so tests could control "now".
builder.Services.AddSingleton(TimeProvider.System);

// Business services, one per area.
builder.Services.AddScoped<RestaurantService>();
builder.Services.AddScoped<DishService>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<OrderService>();

var app = builder.Build();

// ---------- Database upgrade ----------

// Applies any pending migrations (creating or upgrading the database) and then seeds it.
if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<QuickBiteDbContext>();
    await db.Database.MigrateAsync();
}

// ---------- HTTP pipeline ----------

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();               // /openapi/v1.json
    app.MapScalarApiReference();    // /scalar
}

app.MapControllers();

app.Run();

// Makes Program visible to the integration tests (WebApplicationFactory<Program>).
public partial class Program;
