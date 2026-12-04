using System.Text.Json;
using System.Text.RegularExpressions;
using ClickbaitBackend.Models;

namespace ClickbaitBackend.Services;

public class ModelService
{
    private static readonly Regex UrlPattern = new(@"http\S+|www\S+|https\S+", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex WhitespacePattern = new(@"\s+", RegexOptions.Compiled);
    private static readonly Regex TokenPattern = new(@"\b\w\w+\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly object _lock = new();
    public string ModelPath { get; }
    public bool IsLoaded { get; private set; }
    public string? Error { get; private set; }
    public string? ModelName { get; private set; }

    private ModelBundle? _bundle;
    private Dictionary<int, string>? _indexToTerm;

    public ModelService(string modelPath)
    {
        ModelPath = modelPath;
        Load();
    }

    public ModelBundle? Bundle => _bundle;

    public static string CleanHeadline(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var cleaned = UrlPattern.Replace(text, string.Empty);
        cleaned = WhitespacePattern.Replace(cleaned, " ").Trim();
        return cleaned;
    }

    private void Load()
    {
        lock (_lock)
        {
            try
            {
                if (!File.Exists(ModelPath))
                {
                    Error = $"Model file not found at {ModelPath}. Set MODEL_PATH to the location of model_export.json.";
                    IsLoaded = false;
                    return;
                }

                var json = File.ReadAllText(ModelPath);
                var bundle = JsonSerializer.Deserialize<ModelBundle>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                if (bundle == null) throw new InvalidOperationException("Model export JSON is empty or invalid.");
                if (bundle.Coef.Count == 0 || bundle.Idf.Count == 0 || bundle.Vocabulary.Count == 0)
                    throw new InvalidOperationException("Model export is missing coef/idf/vocabulary.");

                _bundle = bundle;
                _indexToTerm = bundle.Vocabulary.ToDictionary(kv => kv.Value, kv => kv.Key);
                ModelName = string.IsNullOrWhiteSpace(bundle.ModelName) ? "Linear SVM" : bundle.ModelName;
                IsLoaded = true;
                Error = null;
            }
            catch (Exception ex)
            {
                IsLoaded = false;
                ModelName = null;
                _bundle = null;
                _indexToTerm = null;
                Error = $"Could not load the model from {ModelPath}: {ex.Message}";
            }
        }
    }

    public PredictionResult Predict(string headline, int topN = 5, long? id = null, string? createdAt = null)
    {
        if (!IsLoaded || _bundle == null) throw new InvalidOperationException(Error ?? "Model is not loaded.");

        var cleaned = CleanHeadline(headline);
        var tfidf = Vectorize(cleaned, out var presentIndices);

        double decision = _bundle.Intercept;
        foreach (var idx in presentIndices)
        {
            decision += _bundle.Coef[idx] * tfidf[idx];
        }

        int prediction = decision >= 0 ? 1 : 0;
        if (_bundle.Classes.Count == 2 && _bundle.Classes.Contains(0) && _bundle.Classes.Contains(1))
            prediction = decision >= 0 ? 1 : 0;

        string label = prediction == 1 ? "Clickbait" : "Non-Clickbait";
        double probClickbait = 1.0 / (1.0 + Math.Exp(-decision));
        double confidence = Math.Round((prediction == 1 ? probClickbait : 1.0 - probClickbait) * 100.0, 4);
        double score = Math.Round(decision, 6);

        var topTerms = Explain(tfidf, presentIndices, prediction, topN)
            .Select(k => new TermWeight(k.Word, k.Weight ?? 0)).ToList();
        var keywords = topTerms.Select(k => new KeywordAttribution(k.Term, prediction == 1 ? "clickbait" : "non-clickbait", k.Weight)).ToList();

        return new PredictionResult(
            Id: id,
            Headline: cleaned,
            Prediction: prediction,
            Label: label,
            Score: score,
            Confidence: confidence,
            TopTerms: topTerms,
            ModelName: ModelName ?? "Linear SVM",
            CreatedAt: createdAt ?? DateTime.UtcNow.ToString("o"),
            Keywords: keywords,
            Language: "en"
        );
    }

    private Dictionary<int, double> Vectorize(string cleaned, out List<int> presentIndices)
    {
        var b = _bundle!;
        var text = b.Lowercase ? cleaned.ToLowerInvariant() : cleaned;
        var tokens = TokenPattern.Matches(text).Select(m => m.Value).Where(t => t.Length >= 2).ToList();

        var tfCounts = new Dictionary<int, double>();
        void AddNgrams(int n)
        {
            if (tokens.Count < n) return;
            for (int i = 0; i <= tokens.Count - n; i++)
            {
                string term = n == 1 ? tokens[i] : string.Join(" ", tokens.Skip(i).Take(n));
                if (b.Vocabulary.TryGetValue(term, out int idx))
                {
                    tfCounts[idx] = tfCounts.TryGetValue(idx, out var c) ? c + 1.0 : 1.0;
                }
            }
        }

        int minN = b.NgramRange.Count > 0 ? b.NgramRange[0] : 1;
        int maxN = b.NgramRange.Count > 1 ? b.NgramRange[1] : minN;
        for (int n = minN; n <= maxN; n++) AddNgrams(n);

        presentIndices = tfCounts.Keys.ToList();
        var tfidf = new Dictionary<int, double>(tfCounts.Count);
        foreach (var kv in tfCounts)
        {
            double tf = kv.Value;
            if (b.SublinearTf) tf = 1.0 + Math.Log(tf);
            double idf = (kv.Key >= 0 && kv.Key < b.Idf.Count) ? b.Idf[kv.Key] : 1.0;
            tfidf[kv.Key] = tf * idf;
        }

        if (string.Equals(b.Norm, "l2", StringComparison.OrdinalIgnoreCase) && tfidf.Count > 0)
        {
            double norm = Math.Sqrt(tfidf.Values.Sum(vv => vv * vv));
            if (norm > 0)
            {
                var keys = tfidf.Keys.ToList();
                foreach (var k in keys) tfidf[k] /= norm;
            }
        }

        return tfidf;
    }

    private List<KeywordAttribution> Explain(Dictionary<int, double> tfidf, List<int> presentIndices, int prediction, int topN)
    {
        var b = _bundle!;
        var contribs = new List<(string word, double score)>();
        foreach (var idx in presentIndices)
        {
            if (idx < 0 || idx >= b.Coef.Count) continue;
            double score = tfidf[idx] * b.Coef[idx];
            string word = _indexToTerm != null && _indexToTerm.TryGetValue(idx, out var t) ? t : $"feature_{idx}";
            contribs.Add((word, score));
        }

        string impact;
        List<(string word, double score)> selected;
        if (prediction == 1)
        {
            selected = contribs.Where(c => c.score > 0).OrderByDescending(c => c.score).Take(topN).ToList();
            impact = "clickbait";
        }
        else
        {
            selected = contribs.Where(c => c.score < 0).OrderBy(c => c.score).Take(topN).ToList();
            impact = "non-clickbait";
        }

        return selected.Select(s => new KeywordAttribution(s.word, impact, Math.Round(s.score, 6))).ToList();
    }

    public (List<TermWeight> clickbait, List<TermWeight> nonClickbait) TopGlobalFeatures(int n = 20)
    {
        if (_bundle == null || _indexToTerm == null) return (new(), new());
        var pairs = _indexToTerm.Select(kv => new { term = kv.Value, weight = kv.Key < _bundle.Coef.Count ? _bundle.Coef[kv.Key] : 0.0 }).ToList();
        var cb = pairs.OrderByDescending(p => p.weight).Take(n).Select(p => new TermWeight(p.term, Math.Round(p.weight, 6))).ToList();
        var ncb = pairs.OrderBy(p => p.weight).Take(n).Select(p => new TermWeight(p.term, Math.Round(p.weight, 6))).ToList();
        return (cb, ncb);
    }
}
