using System.Text.Json.Serialization;

namespace ClickbaitBackend.Models;

public record PredictRequest(
    [property: JsonPropertyName("headline")] string? Headline,
    [property: JsonPropertyName("save")] bool Save = true
);

public record TermWeight(
    [property: JsonPropertyName("term")] string Term,
    [property: JsonPropertyName("weight")] double Weight
);

public record KeywordAttribution(
    [property: JsonPropertyName("word")] string Word,
    [property: JsonPropertyName("impact")] string Impact,
    [property: JsonPropertyName("weight")] double? Weight
);

public record PredictionResult(
    [property: JsonPropertyName("id")] long? Id,
    [property: JsonPropertyName("headline")] string Headline,
    [property: JsonPropertyName("prediction")] int Prediction,
    [property: JsonPropertyName("label")] string Label,
    [property: JsonPropertyName("score")] double Score,
    [property: JsonPropertyName("confidence")] double Confidence,
    [property: JsonPropertyName("top_terms")] List<TermWeight> TopTerms,
    [property: JsonPropertyName("model_name")] string ModelName,
    [property: JsonPropertyName("created_at")] string CreatedAt,
    [property: JsonPropertyName("keywords")] List<KeywordAttribution>? Keywords = null,
    [property: JsonPropertyName("language")] string Language = "en"
);

public record HistoryItem(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("headline")] string Headline,
    [property: JsonPropertyName("prediction")] int Prediction,
    [property: JsonPropertyName("label")] string Label,
    [property: JsonPropertyName("score")] double Score,
    [property: JsonPropertyName("model_name")] string ModelName,
    [property: JsonPropertyName("source")] string Source,
    [property: JsonPropertyName("created_at")] string CreatedAt
);

public record HistoryPage(
    [property: JsonPropertyName("items")] List<HistoryItem> Items,
    [property: JsonPropertyName("total")] int Total,
    [property: JsonPropertyName("page")] int Page,
    [property: JsonPropertyName("page_size")] int PageSize,
    [property: JsonPropertyName("pages")] int Pages
);

public record StatisticsResponse(
    [property: JsonPropertyName("total")] int Total,
    [property: JsonPropertyName("clickbait")] int Clickbait,
    [property: JsonPropertyName("non_clickbait")] int NonClickbait,
    [property: JsonPropertyName("clickbait_rate")] double? ClickbaitRate,
    [property: JsonPropertyName("daily")] List<DailyStat> Daily,
    [property: JsonPropertyName("recent")] List<HistoryItem> Recent
);

public record DailyStat(
    [property: JsonPropertyName("date")] string Date,
    [property: JsonPropertyName("clickbait")] int Clickbait,
    [property: JsonPropertyName("non_clickbait")] int NonClickbait
);

public class ModelBundle
{
    [JsonPropertyName("model_name")] public string ModelName { get; set; } = "Linear SVM";
    [JsonPropertyName("classes")] public List<int> Classes { get; set; } = new();
    [JsonPropertyName("coef")] public List<double> Coef { get; set; } = new();
    [JsonPropertyName("intercept")] public double Intercept { get; set; }
    [JsonPropertyName("vocabulary")] public Dictionary<string, int> Vocabulary { get; set; } = new(StringComparer.Ordinal);
    [JsonPropertyName("idf")] public List<double> Idf { get; set; } = new();
    [JsonPropertyName("ngram_range")] public List<int> NgramRange { get; set; } = new() { 1, 2 };
    [JsonPropertyName("sublinear_tf")] public bool SublinearTf { get; set; } = true;
    [JsonPropertyName("lowercase")] public bool Lowercase { get; set; } = true;
    [JsonPropertyName("token_pattern")] public string TokenPattern { get; set; } = @"(?u)\b\w\w+\b";
    [JsonPropertyName("norm")] public string? Norm { get; set; } = "l2";
    [JsonPropertyName("smooth_idf")] public bool SmoothIdf { get; set; } = true;
    [JsonPropertyName("use_idf")] public bool UseIdf { get; set; } = true;
    [JsonPropertyName("min_df")] public object? MinDf { get; set; }
    [JsonPropertyName("max_df")] public object? MaxDf { get; set; }
}
