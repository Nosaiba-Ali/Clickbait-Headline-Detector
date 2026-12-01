using System.Text.Json.Serialization;

namespace ClickbaitBackend.Models;

public record PredictRequest(
    [property: JsonPropertyName("headline")] string? Headline
);

public record KeywordAttribution(
    [property: JsonPropertyName("word")] string Word,
    [property: JsonPropertyName("impact")] string Impact,
    [property: JsonPropertyName("weight")] double? Weight
);

public record PredictResponse(
    [property: JsonPropertyName("prediction")] int Prediction,
    [property: JsonPropertyName("label")] string Label,
    [property: JsonPropertyName("model")] string Model,
    [property: JsonPropertyName("confidence")] double? Confidence,
    [property: JsonPropertyName("keywords")] List<KeywordAttribution> Keywords,
    [property: JsonPropertyName("headline")] string Headline,
    [property: JsonPropertyName("language")] string Language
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
