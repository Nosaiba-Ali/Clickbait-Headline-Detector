# Clickbait API (C# / ASP.NET Core)

ASP.NET Core minimal API that serves the exported clickbait model and provides the endpoints used by the React frontend.

## Endpoints

- `GET /` - service info
- `GET /health` and `GET /api/health` - health + model load status
- `POST /predict` - legacy prediction endpoint
- `POST /api/predict` - predict a headline (optionally save to history)
- `POST /api/batch/inspect` - inspect a CSV upload (columns/preview)
- `POST /api/predict/batch/upload` - batch predict a CSV file
- `GET /api/history` - paginated prediction history
- `DELETE /api/history/{id}` - delete one history item
- `DELETE /api/history?confirm=true` - clear history
- `GET /api/statistics` - dashboard statistics
- `GET /api/model-info` - model/dataset/metrics metadata

## Run

```bash
dotnet restore
dotnet run
```

Windows helper: `start_windows.bat`

The API listens on `http://localhost:8000` by default.

## Configuration

Copy `.env.example` values into a `.env` file in this folder (or set environment variables):

- `MODEL_PATH` - path to `model_export.json` (default: `../models/model_export.json`)
- `DB_PATH` - SQLite history DB path (default: `./app.db`)
- `HOST` - bind host (default: `0.0.0.0`)
- `PORT` - bind port (default: `8000`)
- `CORS_ORIGINS` - comma-separated origins or `*` (default: `*`)
- `XAI_TOP_N` - number of top terms returned (default: `5`)

## Model

The backend loads `models/model_export.json` (exported from the original `models/clickbait_best_model.joblib`) and reproduces the same TF-IDF + Linear SVM inference in .NET.
