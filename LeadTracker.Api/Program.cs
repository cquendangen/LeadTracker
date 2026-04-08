using DotNetEnv;
using LeadTracker.Api.Auth;
using LeadTracker.Api.Config;
using LeadTracker.Api.Endpoints;
using LeadTracker.Api.Services;
using Serilog;

Env.TraversePath().Load();

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File(
        path: "logs/leadtracker-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 14,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

var config = AppConfig.Load();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

builder.Services.AddSingleton(config);
builder.Services.AddSingleton<SheetsService>();
builder.Services.AddSingleton<DedupService>();
builder.Services.AddSingleton<NotesService>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseMiddleware<BearerTokenMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapSheetEndpoints();

app.Run();
