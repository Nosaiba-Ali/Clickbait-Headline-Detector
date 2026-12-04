using Microsoft.Data.Sqlite;
using ClickbaitBackend.Models;

namespace ClickbaitBackend.Services;

public class HistoryService
{
    private readonly string _dbPath;
    private readonly object _lock = new();

    public HistoryService(string dbPath)
    {
        _dbPath = dbPath;
        Directory.CreateDirectory(Path.GetDirectoryName(_dbPath)!);
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS predictions (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  headline TEXT NOT NULL,
  prediction INTEGER NOT NULL,
  label TEXT NOT NULL,
  score REAL NOT NULL,
  model_name TEXT NOT NULL,
  source TEXT NOT NULL,
  created_at TEXT NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_predictions_created_at ON predictions(created_at DESC);";
        cmd.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        return conn;
    }

    public HistoryItem Insert(string headline, int prediction, string label, double score, string modelName, string source, string createdAt)
    {
        lock (_lock)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO predictions(headline,prediction,label,score,model_name,source,created_at)
VALUES ($h,$p,$l,$s,$m,$src,$c); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$h", headline);
            cmd.Parameters.AddWithValue("$p", prediction);
            cmd.Parameters.AddWithValue("$l", label);
            cmd.Parameters.AddWithValue("$s", score);
            cmd.Parameters.AddWithValue("$m", modelName);
            cmd.Parameters.AddWithValue("$src", source);
            cmd.Parameters.AddWithValue("$c", createdAt);
            var id = (long)(cmd.ExecuteScalar() ?? 0L);
            return new HistoryItem(id, headline, prediction, label, score, modelName, source, createdAt);
        }
    }

    public HistoryPage Query(int page, int pageSize, string? q, string? label, string sort, string order)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var where = new List<string>();
        var args = new List<SqliteParameter>();
        if (!string.IsNullOrWhiteSpace(q)) { where.Add("headline LIKE $q"); args.Add(new SqliteParameter("$q", $"%{q.Trim()}%")); }
        if (label == "0" || label == "1") { where.Add("prediction = $p"); args.Add(new SqliteParameter("$p", int.Parse(label))); }
        var whereSql = where.Count > 0 ? "WHERE " + string.Join(" AND ", where) : "";
        var sortCol = sort switch { "headline" => "headline", "label" => "prediction", "score" => "score", _ => "created_at" };
        var dir = order?.ToLowerInvariant() == "asc" ? "ASC" : "DESC";
        lock (_lock)
        {
            using var conn = Open();
            using (var countCmd = conn.CreateCommand())
            {
                countCmd.CommandText = $"SELECT COUNT(*) FROM predictions {whereSql}";
                countCmd.Parameters.AddRange(args.ToArray());
                var total = Convert.ToInt32(countCmd.ExecuteScalar() ?? 0);
                var pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
                page = Math.Min(page, pages);
                using var cmd = conn.CreateCommand();
                cmd.CommandText = $"SELECT id,headline,prediction,label,score,model_name,source,created_at FROM predictions {whereSql} ORDER BY {sortCol} {dir}, id DESC LIMIT $lim OFFSET $off";
                foreach (var a in args) cmd.Parameters.AddWithValue(a.ParameterName, a.Value);
                cmd.Parameters.AddWithValue("$lim", pageSize);
                cmd.Parameters.AddWithValue("$off", (page - 1) * pageSize);
                var items = new List<HistoryItem>();
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    items.Add(new HistoryItem(r.GetInt64(0), r.GetString(1), r.GetInt32(2), r.GetString(3), r.GetDouble(4), r.GetString(5), r.GetString(6), r.GetString(7)));
                }
                return new HistoryPage(items, total, page, pageSize, pages);
            }
        }
    }

    public bool Delete(long id)
    {
        lock (_lock)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM predictions WHERE id=$id";
            cmd.Parameters.AddWithValue("$id", id);
            return cmd.ExecuteNonQuery() > 0;
        }
    }

    public int Clear()
    {
        lock (_lock)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM predictions";
            var n = cmd.ExecuteNonQuery();
            using var vac = conn.CreateCommand(); vac.CommandText = "VACUUM"; try { vac.ExecuteNonQuery(); } catch { }
            return n;
        }
    }

    public StatisticsResponse Stats()
    {
        lock (_lock)
        {
            using var conn = Open();
            int total = 0, cb = 0, ncb = 0;
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*), SUM(CASE WHEN prediction=1 THEN 1 ELSE 0 END), SUM(CASE WHEN prediction=0 THEN 1 ELSE 0 END) FROM predictions";
                using var r = cmd.ExecuteReader();
                if (r.Read()) { total = r.IsDBNull(0) ? 0 : r.GetInt32(0); cb = r.IsDBNull(1) ? 0 : r.GetInt32(1); ncb = r.IsDBNull(2) ? 0 : r.GetInt32(2); }
            }
            var daily = new List<DailyStat>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"SELECT substr(created_at,1,10) as d,
  SUM(CASE WHEN prediction=1 THEN 1 ELSE 0 END),
  SUM(CASE WHEN prediction=0 THEN 1 ELSE 0 END)
FROM predictions GROUP BY d ORDER BY d DESC LIMIT 14";
                using var r = cmd.ExecuteReader();
                while (r.Read()) daily.Add(new DailyStat(r.GetString(0), r.IsDBNull(1)?0:r.GetInt32(1), r.IsDBNull(2)?0:r.GetInt32(2)));
            }
            daily.Reverse();
            var recent = new List<HistoryItem>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT id,headline,prediction,label,score,model_name,source,created_at FROM predictions ORDER BY id DESC LIMIT 8";
                using var r = cmd.ExecuteReader();
                while (r.Read()) recent.Add(new HistoryItem(r.GetInt64(0), r.GetString(1), r.GetInt32(2), r.GetString(3), r.GetDouble(4), r.GetString(5), r.GetString(6), r.GetString(7)));
            }
            double? rate = total > 0 ? Math.Round((double)cb / total, 4) : null;
            return new StatisticsResponse(total, cb, ncb, rate, daily, recent);
        }
    }
}
