# Clickbait Headline Detector — Backend (ASP.NET Core)

C# / ASP.NET Core minimal API that serves the trained **TF-IDF + Linear SVM** clickbait model to the frontend and dashboard.

It preserves the same API contract used by the React frontend: `/health` and `/predict`.

## How it works

The original training artifact is `models/clickbait_best_model.joblib` (scikit-learn).  
To run the backend in pure .NET, we export the trained model parameters to `models/model_export.json` and load that in C#.

The C# `ModelService` reproduces the same preprocessing and TF-IDF+LinearSVC inference:
- clean URL/whitespace, lowercase tokenization (`\b\w\w+\b`)
- uni/bigram TF-IDF with `sublinear_tf`, IDF, L2 norm
- linear decision = intercept + coef·x
- sigmoid(confidence) for display, same as previous backend

## Run

Requirements: **.NET SDK 10+** (or compatible installed SDK).

### Windows

```bat
cd backend
start_windows.bat
```

### Manual

```bash
cd backend
dotnet run --project ClickbaitBackend.csproj
```

API: `http://localhost:8000`  
Health: `http://localhost:8000/health`

## Configuration (`.env`)

| Variable | Default | Description |
|---|---|---|
| `MODEL_PATH` | `../models/model_export.json` | Exported model JSON |
| `XAI_TOP_N` | `3` | Number of keyword signals |
| `CORS_ORIGINS` | `*` | Allowed origins |
| `HOST` / `PORT` | `0.0.0.0` / `8000` | Bind address |

## API

`POST /predict` body: `{ "headline": "..." }`

Response includes `prediction`, `label`, `model`, `confidence`, `keywords`, `headline`, `language` — same shape as the previous FastAPI backend.
