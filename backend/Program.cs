using System.Text.Json;
using System.Text.RegularExpressions;
using ClickbaitBackend.Models;
using ClickbaitBackend.Services;
using Microsoft.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

static void LoadDotEnv(string path)
{
    if (!File.Exists(path)) return;
    foreach (var raw in File.ReadAllLines(path))
    {
        var line = raw.Trim();
        if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#') || !line.Contains('=')) continue;
        var idx = line.IndexOf('=');
        var key = line[..idx].Trim();
        var value = line[(idx + 1)..].Trim().Trim('"', '\'');
        if (!string.IsNullOrWhiteSpace(key)) Environment.SetEnvironmentVariable(key, Environment.GetEnvironmentVariable(key) ?? value);
    }
}

var backendDir = AppContext.BaseDirectory; // publish/bin; also check content root
var contentRoot = builder.Environment.ContentRootPath;
LoadDotEnv(Path.Combine(contentRoot, ".env"));
LoadDotEnv(Path.Combine(AppContext.BaseDirectory, ".env"));

string ResolvePath(string? configured, string fallback)
{
    var value = string.IsNullOrWhiteSpace(configured) ? fallback : configured;
    if (Path.IsPathRooted(value)) return Path.GetFullPath(value);
    var fromCwd = Path.GetFullPath(value);
    if (File.Exists(fromCwd) || Directory.Exists(fromCwd)) return fromCwd;
    return Path.GetFullPath(Path.Combine(contentRoot, value));
}

var defaultModelPath = Path.GetFullPath(Path.Combine(contentRoot, "..", "models", "model_export.json"));
var modelPath = ResolvePath(Environment.GetEnvironmentVariable("MODEL_PATH"), defaultModelPath);
var corsOriginsRaw = Environment.GetEnvironmentVariable("CORS_ORIGINS") ?? "*";
var corsOrigins = corsOriginsRaw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
int xaiTopN = int.TryParse(Environment.GetEnvironmentVariable("XAI_TOP_N"), out var n) ? Math.Clamp(n, 1, 8) : 3;
var port = Environment.GetEnvironmentVariable("PORT") ?? "8000";
var host = Environment.GetEnvironmentVariable("HOST") ?? "0.0.0.0";

builder.WebHost.UseUrls($"http://{host}:{port}");

builder.Services.AddSingleton(new ModelService(modelPath));
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (corsOrigins.Length == 1 && corsOrigins[0] == "*")
            policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
        else
            policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors();
app.UseExceptionHandler(errApp =>
{
    errApp.Run(async context =>
    {
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";
        var ex = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        await context.Response.WriteAsJsonAsync(new { detail = ex?.Message ?? "Internal server error" });
    });
});

var serviceTitle = "Clickbait Headline Detector API";
var serviceVersion = "1.0.0";
var arabicRe = new Regex(@"[\u0600-\u06FF\u0750-\u077F\u08A0-\u08FF\uFB50-\uFDFF\uFE70-\uFEFF]", RegexOptions.Compiled);
var latinRe = new Regex(@"[A-Za-z]", RegexOptions.Compiled);

app.MapGet("/", (ModelService svc) => Results.Json(new
{
    service = serviceTitle,
    version = serviceVersion,
    model_loaded = svc.IsLoaded,
    model_name = svc.ModelName,
    model_path = svc.ModelPath,
    endpoints = new { health = "/health", predict = "/predict" },
    docs = "/docs"
}));

app.MapGet("/health", (ModelService svc) =>
{
    var payload = new Dictionary<string, object?>
    {
        ["status"] = svc.IsLoaded ? "ok" : "degraded",
        ["model_loaded"] = svc.IsLoaded,
        ["model_name"] = svc.ModelName,
        ["model_path"] = svc.ModelPath
    };
    if (!svc.IsLoaded) payload["error"] = svc.Error;
    return Results.Json(payload);
});

app.MapGet("/docs", () => Results.Text("<html><body style='font-family:sans-serif;padding:24px;background:#0b1220;color:#e8eef8'><h2>Clickbait Headline Detector API</h2><p>POST <code>/predict</code> with JSON: <code>{\"headline\":\"...\"}</code></p><p>GET <code>/health</code> for status.</p></body></html>", "text/html"));

app.MapPost("/predict", (PredictRequest? req, ModelService svc) =>
{
    if (!svc.IsLoaded)
        return Results.Json(new { detail = svc.Error ?? "The model is not loaded on the server." }, statusCode: 503);

    var headline = req?.Headline ?? string.Empty;
    if (headline.Length > 500)
        return Results.Json(new { detail = "headline must be at most 500 characters." }, statusCode: 422);

    var cleaned = ModelService.CleanHeadline(headline);
    if (string.IsNullOrWhiteSpace(cleaned))
        return Results.Json(new { detail = "The headline is empty after preprocessing. Send real headline text." }, statusCode: 422);

    var arabicCount = arabicRe.Matches(cleaned).Count;
    var latinCount = latinRe.Matches(cleaned).Count;
    if (arabicCount > 0 && (double)arabicCount / (arabicCount + latinCount) > 0.5)
        return Results.Json(new { detail = "Arabic headlines are not supported by the deployed model. This build serves the English Linear SVM model only." }, statusCode: 422);

    var result = svc.Predict(cleaned, xaiTopN);
    return Results.Json(result);
});

Console.WriteLine($"[backend-dotnet] Model loaded: {app.Services.GetRequiredService<ModelService>().IsLoaded} ({modelPath})");
app.Run();
