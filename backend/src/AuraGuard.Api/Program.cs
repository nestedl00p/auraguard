using System.Text;
using System.Text.Json.Serialization;
using AuraGuard.Api.Auth;
using AuraGuard.Api.Common;
using AuraGuard.Api.Data;
using AuraGuard.Api.Insights;
using AuraGuard.Api.Jobs;
using AuraGuard.Api.Notifications;
using AuraGuard.Api.Weather;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Npgsql;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("ConnectionStrings:Postgres is not configured.");

// --- Data ---
// EnableDynamicJson lets Npgsql serialize List<string> properties into jsonb columns.
var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
dataSourceBuilder.EnableDynamicJson();
var dataSource = dataSourceBuilder.Build();
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(dataSource));

// Redis is an optimization, not a dependency: abortConnect=false lets the API start
// (and WeatherService degrade gracefully) when Redis is down.
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
{
    var redisConfig = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
    return ConnectionMultiplexer.Connect($"{redisConfig},abortConnect=false");
});

// --- Options ---
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<WeatherOptions>(builder.Configuration.GetSection(WeatherOptions.SectionName));

// --- Weather provider selection ---
var weatherOptions = builder.Configuration.GetSection(WeatherOptions.SectionName).Get<WeatherOptions>() ?? new WeatherOptions();
if (weatherOptions.Provider.Equals("tomorrowio", StringComparison.OrdinalIgnoreCase)
    && !string.IsNullOrWhiteSpace(weatherOptions.ApiKey))
{
    builder.Services.AddHttpClient<IWeatherProvider, TomorrowIoWeatherProvider>();
}
else
{
    builder.Services.AddSingleton<IWeatherProvider, FakeWeatherProvider>();
}

// --- Application services ---
builder.Services.AddSingleton<TokenService>();
builder.Services.AddScoped<WeatherService>();
builder.Services.AddScoped<PremiumService>();
builder.Services.AddScoped<InsightsService>();
builder.Services.AddHttpClient<IPushSender, ExpoPushSender>();

// --- Background jobs ---
builder.Services.AddScoped<WeatherPollingJob>();
builder.Services.AddScoped<RiskRecomputeJob>();
builder.Services.AddScoped<AlertEvaluationJob>();
builder.Services.AddScoped<AccountPurgeJob>();

builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString)));
builder.Services.AddHangfireServer();

// --- Auth ---
var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Jwt options are not configured.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ClockSkew = TimeSpan.FromMinutes(1),
        };
    });
builder.Services.AddAuthorization();

// --- API ---
builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "AuraGuard API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" },
            },
            Array.Empty<string>()
        },
    });
});

builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddHealthChecks();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");
app.UseHangfireDashboard("/hangfire");

RecurringJob.AddOrUpdate<WeatherPollingJob>("weather-poll", job => job.RunAsync(CancellationToken.None), "5 * * * *");
RecurringJob.AddOrUpdate<RiskRecomputeJob>("risk-recompute", job => job.RunAsync(CancellationToken.None), "15 * * * *");
RecurringJob.AddOrUpdate<AlertEvaluationJob>("alert-evaluation", job => job.RunAsync(CancellationToken.None), "20 * * * *");
RecurringJob.AddOrUpdate<AccountPurgeJob>("account-purge", job => job.RunAsync(CancellationToken.None), "0 3 * * *");

app.Run();
