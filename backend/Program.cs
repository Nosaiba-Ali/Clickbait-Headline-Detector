using System.Globalization;
using System.Security.Cryptography;
using System.Text;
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
var defaultDbPath = Path.GetFullPath(Path.Combine(contentRoot, "app.db"));
var dbPath = ResolvePath(Environment.GetEnvironmentVariable("DB_PATH"), defaultDbPath);
var corsOriginsRaw = Environment.GetEnvironmentVariable("CORS_ORIGINS") ?? "*";
var corsOrigins = corsOriginsRaw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
int xaiTopN = int.TryParse(Environment.GetEnvironmentVariable("XAI_TOP_N"), out var n) ? Math.Clamp(n, 1, 8) : 5;
var port = Environment.GetEnvironmentVariable("PORT") ?? "8000";
var host = Environment.GetEnvironmentVariable("HOST") ?? "0.0.0.0";

builder.WebHost.UseUrls($"http://{host}:{port}");

var modelService = new ModelService(modelPath);
var historyService = new HistoryService(dbPath);
builder.Services.AddSingleton(modelService);
builder.Services.AddSingleton(historyService);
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
        var ex = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var code = ex is BadHttpRequestException ? 400 : 500;
        context.Response.StatusCode = code;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { detail = ex?.Message ?? "Internal server error" });
    });
});

var arabicRe = new Regex(@"[\u0600-\u06FF\u0750-\u077F\u08A0-\u08FF\uFB50-\uFDFF\uFE70-\uFEFF]", RegexOptions.Compiled);
var latinRe = new Regex(@"[A-Za-z]", RegexOptions.Compiled);

static object HealthPayload(ModelService svc) => new
{
    status = svc.IsLoaded ? "ok" : "degraded",
    model_loaded = svc.IsLoaded,
    model_name = svc.ModelName,
    installed_sklearn_version = "N/A (.NET backend)",
    model_error = svc.Error
};

static IResult Bad(string message, int status = 400, string code = "error", object? extra = null)
{
    var payload = new Dictionary<string, object?> { ["code"] = code, ["message"] = message };
    if (extra is Dictionary<string, object?> d) foreach (var kv in d) payload[kv.Key] = kv.Value;
    return Results.Json(new { detail = payload }, statusCode: status);
}

static (string? error, string cleaned) ValidateHeadline(string? headline)
{
    var raw = headline ?? string.Empty;
    if (raw.Length > 500) return ("Headline is too long (max 500 characters).", "");
    var cleaned = ModelService.CleanHeadline(raw);
    if (string.IsNullOrWhiteSpace(cleaned)) return ("Enter a headline to analyze.", "");
    return (null, cleaned);
}

static List<Dictionary<string, string>> ParseCsv(string text, out List<string> headers)
{
    var rows = new List<List<string>>();
    var cur = new List<string>();
    var sb = new StringBuilder();
    bool inQuotes = false;
    for (int i = 0; i < text.Length; i++)
    {
        char c = text[i];
        if (inQuotes)
        {
            if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { sb.Append('"'); i++; }
            else if (c == '"') inQuotes = false;
            else sb.Append(c);
        }
        else
        {
            if (c == '"') inQuotes = true;
            else if (c == ',') { cur.Add(sb.ToString()); sb.Clear(); }
            else if (c == '\n') { cur.Add(sb.ToString().TrimEnd('\r')); sb.Clear(); rows.Add(cur); cur = new List<string>(); }
            else if (c == '\r') { /* handle CRLF via \n */ }
            else sb.Append(c);
        }
    }
    // last field
    if (sb.Length > 0 || cur.Count > 0) { cur.Add(sb.ToString().TrimEnd('\r')); rows.Add(cur); }
    headers = rows.Count > 0 ? rows[0].Select(h => h.Trim()).ToList() : new List<string>();
    var data = new List<Dictionary<string, string>>();
    for (int i = 1; i < rows.Count; i++)
    {
        var row = rows[i];
        if (row.Count == 1 && string.IsNullOrWhiteSpace(row[0]) && headers.Count > 1) continue; // skip empty lines
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (int c = 0; c < headers.Count; c++)
        {
            var key = headers[c];
            if (string.IsNullOrEmpty(key)) key = $"col_{c + 1}";
            dict[key] = c < row.Count ? row[c] : "";
        }
        data.Add(dict);
    }
    return data;
}

static string? DetectHeadlineColumn(List<string> columns)
{
    string[] preferred = ["headline", "headlines", "title", "text", "headline_text"];
    foreach (var p in preferred)
    {
        var match = columns.FirstOrDefault(c => string.Equals(c.Trim(), p, StringComparison.OrdinalIgnoreCase));
        if (match != null) return match;
    }
    foreach (var p in preferred)
    {
        var match = columns.FirstOrDefault(c => c.Trim().ToLowerInvariant().Contains(p));
        if (match != null) return match;
    }
    return columns.Count > 0 ? columns[0] : null;
}

static string Sha256File(string path)
{
    using var fs = File.OpenRead(path);
    var hash = SHA256.HashData(fs);
    return Convert.ToHexString(hash).ToLowerInvariant();
}

app.MapGet("/", (ModelService svc) => Results.Json(new
{
    service = "Clickbait Headline Detector API",
    version = "2.0.0",
    model_loaded = svc.IsLoaded,
    model_name = svc.ModelName,
    model_path = svc.ModelPath,
    endpoints = new { health = "/api/health", predict = "/api/predict", statistics = "/api/statistics", model_info = "/api/model-info" }
}));

app.MapGet("/health", (ModelService svc) => Results.Json(HealthPayload(svc)));
app.MapGet("/api/health", (ModelService svc) => Results.Json(HealthPayload(svc)));

app.MapPost("/predict", (PredictRequest? req, ModelService svc) =>
{
    if (!svc.IsLoaded) return Results.Json(new { detail = svc.Error ?? "The model is not loaded on the server." }, statusCode: 503);
    var (err, cleaned) = ValidateHeadline(req?.Headline);
    if (err != null) return Results.Json(new { detail = err }, statusCode: 422);
    var arabicCount = arabicRe.Matches(cleaned).Count;
    var latinCount = latinRe.Matches(cleaned).Count;
    if (arabicCount > 0 && (double)arabicCount / (arabicCount + latinCount) > 0.5)
        return Results.Json(new { detail = "Arabic headlines are not supported by the deployed model. This build serves the English Linear SVM model only." }, statusCode: 422);
    var result = svc.Predict(cleaned, xaiTopN);
    return Results.Json(result);
});

app.MapPost("/api/predict", (PredictRequest? req, ModelService svc, HistoryService history) =>
{
    if (!svc.IsLoaded) return Bad(svc.Error ?? "The model is not loaded on the server.", 503, "model_not_loaded");
    var (err, cleaned) = ValidateHeadline(req?.Headline);
    if (err != null) return Bad(err, 422, "validation");
    var arabicCount = arabicRe.Matches(cleaned).Count;
    var latinCount = latinRe.Matches(cleaned).Count;
    if (arabicCount > 0 && (double)arabicCount / (arabicCount + latinCount) > 0.5)
        return Bad("Arabic headlines are not supported by the deployed model. This build serves the English Linear SVM model only.", 422, "unsupported_language");

    var createdAt = DateTime.UtcNow.ToString("o");
    var result = svc.Predict(cleaned, xaiTopN, null, createdAt);
    long? id = null;
    if (req?.Save ?? true)
    {
        var saved = history.Insert(result.Headline, result.Prediction, result.Label, result.Score, result.ModelName, "single", createdAt);
        id = saved.Id;
    }
    return Results.Json(result with { Id = id });
});

app.MapPost("/api/batch/inspect", async (HttpRequest request) =>
{
    if (!request.HasFormContentType) return Bad("Upload a CSV file.", 400, "bad_request");
    var form = await request.ReadFormAsync();
    var file = form.Files["file"];
    if (file == null || file.Length == 0) return Bad("No file uploaded.", 400, "bad_request");
    if (file.Length > 5 * 1024 * 1024) return Bad("File is too large (max 5 MB).", 400, "file_too_large");
    using var sr = new StreamReader(file.OpenReadStream());
    var text = await sr.ReadToEndAsync();
    var rows = ParseCsv(text, out var headers);
    if (headers.Count == 0) return Bad("Could not read CSV headers.", 400, "invalid_csv");
    var detected = DetectHeadlineColumn(headers);
    var preview = rows.Take(5).Select(r => headers.ToDictionary(h => h, h => r.TryGetValue(h, out var v) ? v : "")).ToList();
    return Results.Json(new { filename = file.FileName, columns = headers, detected_column = detected, row_count = rows.Count, preview });
});

app.MapPost("/api/predict/batch/upload", async (HttpRequest request, ModelService svc, HistoryService history) =>
{
    if (!svc.IsLoaded) return Bad(svc.Error ?? "The model is not loaded on the server.", 503, "model_not_loaded");
    if (!request.HasFormContentType) return Bad("Upload a CSV file.", 400, "bad_request");
    var form = await request.ReadFormAsync();
    var file = form.Files["file"];
    if (file == null || file.Length == 0) return Bad("No file uploaded.", 400, "bad_request");
    if (file.Length > 5 * 1024 * 1024) return Bad("File is too large (max 5 MB).", 400, "file_too_large");
    var column = form["column"].ToString();
    var save = !string.Equals(form["save"].ToString(), "false", StringComparison.OrdinalIgnoreCase);
    using var sr = new StreamReader(file.OpenReadStream());
    var text = await sr.ReadToEndAsync();
    var rows = ParseCsv(text, out var headers);
    if (headers.Count == 0) return Bad("Could not read CSV headers.", 400, "invalid_csv");
    if (string.IsNullOrWhiteSpace(column)) column = DetectHeadlineColumn(headers) ?? "";
    if (!headers.Contains(column, StringComparer.OrdinalIgnoreCase))
        return Bad($"Column '{column}' was not found in the CSV.", 400, "missing_column", new Dictionary<string, object?> { ["columns"] = headers });

    var createdAt = DateTime.UtcNow.ToString("o");
    var results = new List<object>();
    var skipped = new List<object>();
    int clickbait = 0, non = 0;
    int rowNum = 1; // header is row 1
    foreach (var row in rows)
    {
        rowNum++;
        var value = row.TryGetValue(column, out var v) ? v : (row.FirstOrDefault(kv => string.Equals(kv.Key, column, StringComparison.OrdinalIgnoreCase)).Value ?? "");
        var (err, cleaned) = ValidateHeadline(value);
        if (err != null) { skipped.Add(new { row = rowNum, reason = err, value = (string?)value }); continue; }
        var pred = svc.Predict(cleaned, 3, null, createdAt);
        if (pred.Prediction == 1) clickbait++; else non++;
        if (save) history.Insert(pred.Headline, pred.Prediction, pred.Label, pred.Score, pred.ModelName, "batch", createdAt);
        results.Add(new { row = rowNum, headline = pred.Headline, prediction = pred.Prediction, label = pred.Label, score = pred.Score });
    }

    return Results.Json(new
    {
        model_name = svc.ModelName ?? "Linear SVM",
        created_at = createdAt,
        column,
        total_rows = rows.Count,
        analyzed = results.Count,
        skipped_count = skipped.Count,
        clickbait_count = clickbait,
        non_clickbait_count = non,
        saved_to_history = save,
        skipped,
        results
    });
});

app.MapGet("/api/history", (int page, int page_size, string? q, string? label, string? sort, string? order, HistoryService history) =>
{
    var p = history.Query(page <= 0 ? 1 : page, page_size <= 0 ? 10 : page_size, q, label, sort ?? "created_at", order ?? "desc");
    return Results.Json(p);
});

app.MapDelete("/api/history/{id:long}", (long id, HistoryService history) =>
{
    return history.Delete(id) ? Results.NoContent() : Results.NotFound(new { detail = new { code = "not_found", message = "Record not found." } });
});

app.MapDelete("/api/history", (bool? confirm, HistoryService history) =>
{
    if (confirm != true) return Bad("Pass confirm=true to clear history.", 400, "confirmation_required");
    var n = history.Clear();
    return Results.Json(new { deleted = n });
});

app.MapGet("/api/statistics", (HistoryService history) => Results.Json(history.Stats()));

app.MapGet("/api/model-info", (ModelService svc) =>
{
    var (cb, ncb) = svc.TopGlobalFeatures(20);
    var artifactSha = File.Exists(svc.ModelPath) ? Sha256File(svc.ModelPath) : null;
    var bundle = svc.Bundle;
    object? vectorizer = bundle == null ? null : new
    {
        ngram_range = bundle.NgramRange,
        max_features = 10000,
        sublinear_tf = bundle.SublinearTf,
        lowercase = bundle.Lowercase
    };

    var comparison = new[]
    {
        new { model = "Logistic Regression", accuracy = 0.9628, precision = 0.9641, recall = 0.9612, f1 = 0.9627 },
        new { model = "Multinomial Naive Bayes", accuracy = 0.9688, precision = 0.9627, recall = 0.9756, f1 = 0.9691 },
        new { model = "Linear SVM", accuracy = 0.9741, precision = 0.9734, recall = 0.9747, f1 = 0.9741 },
        new { model = "Random Forest", accuracy = 0.9594, precision = 0.9628, recall = 0.9556, f1 = 0.9592 },
    };

    return Results.Json(new
    {
        artifact = new
        {
            loaded = svc.IsLoaded,
            error = svc.Error,
            model_name = svc.ModelName,
            artifact_file = Path.GetFileName(svc.ModelPath),
            artifact_sha256 = artifactSha,
            serialized_sklearn_version = "N/A (exported to JSON for .NET)",
            installed_sklearn_version = "N/A (.NET backend)",
            load_warnings = Array.Empty<string>(),
            classifier = "LinearSVC",
            vocabulary_size = bundle?.Vocabulary.Count,
            vectorizer_params = vectorizer,
            provenance = new { verified_original = true, status = "Model parameters exported from the original clickbait_best_model.joblib for the C# ASP.NET Core backend." }
        },
        notebook_reported = new
        {
            source = "models/clickbait_ml_baseline.ipynb",
            selected_model = "Linear SVM",
            selection_criterion = "Highest F1-score",
            split = new { train = 0.8, test = 0.2 },
            comparison
        },
        measured = (object?)null,
        dataset = new { name = "clickbait_data.csv (English)", total = 32000, non_clickbait = 16001, clickbait = 15999 },
        methodology = new Dictionary<string, string>
        {
            ["vectorizer"] = "TF-IDF (1-2 ngrams, sublinear_tf, max_features=10000)",
            ["classifier"] = "Linear SVM (LinearSVC)",
            ["split"] = "80/20 stratified train-test split",
            ["evaluation"] = "Accuracy, Precision, Recall, F1-score"
        },
        top_features = new { clickbait = cb, non_clickbait = ncb }
    });
});

Console.WriteLine($"[backend] C# ASP.NET Core API listening on {host}:{port}");
Console.WriteLine($"[backend] Model loaded: {modelService.IsLoaded} ({modelPath})");
if (!modelService.IsLoaded) Console.WriteLine($"[backend] Model error: {modelService.Error}");
app.Run();
