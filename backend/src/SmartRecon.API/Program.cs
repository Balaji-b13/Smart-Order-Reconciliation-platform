using System.Net;
using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.Extensions.Http;
using Serilog;
using SmartRecon.API.Middleware;
using SmartRecon.Application.Interfaces.ExternalApis;
using SmartRecon.Application.Interfaces.Repositories;
using SmartRecon.Application.Interfaces.Services;
using SmartRecon.Application.Mapping;
using SmartRecon.Application.Services;
using SmartRecon.Infrastructure.Data;
using SmartRecon.Infrastructure.ExternalApis;
using SmartRecon.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Structured logging with Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/smartrecon-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7)
    .CreateLogger();

builder.Host.UseSerilog();

// --- Database ---
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
        npgsqlOptions => npgsqlOptions.EnableRetryOnFailure(3)));

// --- Repositories ---
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IReconciliationIssueRepository, ReconciliationIssueRepository>();
builder.Services.AddScoped<ISyncLogRepository, SyncLogRepository>();
builder.Services.AddScoped<IIntegrationHealthRepository, IntegrationHealthRepository>();

// --- Services ---
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ISyncService, SyncService>();
builder.Services.AddScoped<IReconciliationService, ReconciliationService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddScoped<IIntegrationHealthService, IntegrationHealthService>();

// --- AutoMapper ---
builder.Services.AddAutoMapper(typeof(MappingProfile));

// --- Polly retry policy for external HTTP clients ---
// Retries on transient failures with exponential backoff; jitter prevents thundering herd
static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy() =>
    HttpPolicyExtensions
        .HandleTransientHttpError()
        .OrResult(r => r.StatusCode == HttpStatusCode.TooManyRequests)
        .WaitAndRetryAsync(3,
            retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))
                            + TimeSpan.FromMilliseconds(Random.Shared.Next(0, 300)));

static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy() =>
    HttpPolicyExtensions
        .HandleTransientHttpError()
        .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));

// AddHttpClient<IInterface, Concrete> registers both the typed client factory AND the interface binding
// so SyncService receives a properly configured HttpClient (BaseAddress + Polly policies)
builder.Services.AddHttpClient<IDummyJsonApiClient, DummyJsonApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ExternalApis:DummyJson"] ?? "https://dummyjson.com/");
    client.Timeout = TimeSpan.FromSeconds(30);
})
.AddPolicyHandler(GetRetryPolicy())
.AddPolicyHandler(GetCircuitBreakerPolicy());

builder.Services.AddHttpClient<IFakeStoreApiClient, FakeStoreApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ExternalApis:FakeStore"] ?? "https://fakestoreapi.com/");
    client.Timeout = TimeSpan.FromSeconds(30);
})
.AddPolicyHandler(GetRetryPolicy())
.AddPolicyHandler(GetCircuitBreakerPolicy());

// --- CORS ---
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.WithOrigins(
                builder.Configuration["Cors:Origins"]?.Split(',') ?? ["http://localhost:5173", "http://localhost:80"])
              .AllowAnyMethod()
              .AllowAnyHeader());
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SmartRecon API", Version = "v1", Description = "Smart Order Reconciliation Platform API" });
});

var app = builder.Build();

// --- Ensure DB schema on startup ---
// EnsureCreated creates tables directly from the EF model (no migration files needed in Docker).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var retries = 5;
    while (retries-- > 0)
    {
        try
        {
            db.Database.EnsureCreated();
            Log.Information("Database schema ready");
            break;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "DB init failed, retrying in 5s... ({Remaining} retries left)", retries);
            Thread.Sleep(5000);
        }
    }
}

app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowFrontend");
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

Log.Information("SmartRecon API starting on {Environment}", app.Environment.EnvironmentName);
app.Run();
