using RequestsManagement.Api;
using RequestsManagement.Api.Endpoints;
using RequestsManagement.Api.Middleware;
using RequestsManagement.Core.DB;
using RequestsManagement.Core.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// Register DB (DbContext + Repositories)
builder.Services.RegisterDB(connectionString);

// Register Services (AutoMapper + Cache + Application Services)
builder.Services.RegisterServices();

// CORS from configuration
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowedOrigins", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Global exception handling (ProblemDetails)
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Outside Development the framework answers binding failures (e.g. status=abc, malformed JSON)
// with an empty 400. This turns every empty error response into ProblemDetails, so clients
// always get the same error format.
app.UseStatusCodePages();

app.UseCors("AllowedOrigins");

// Map Minimal API Endpoints
app.MapRequestEndpoints();

// Database migrations and seeding ("dotnet run -- --reseed" re-creates the test data)
await DatabaseInitializer.InitializeAsync(app, args);

app.Run();


// Required for WebApplicationFactory in integration tests
public partial class Program { }
