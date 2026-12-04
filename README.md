# Clickbait-Headline-Detector

An AI-powered system that detects clickbait news headlines in **English** using a TF-IDF + Linear SVM machine-learning pipeline, a **C# ASP.NET Core** backend, and a **React (Vite + TypeScript)** frontend.

## What it does

- Classifies a headline as **Clickbait** or **Non-Clickbait**.
- Returns a model score/confidence and top influential terms (explainability).
- Supports batch CSV analysis, prediction history, dashboard statistics, and model info.
- Frontend includes **dark / light mode** (no Arabic toggle; English UI).

## Architecture

```
React frontend (frontend/, Vite)
   │  /api/*  (Vite proxy -> backend in dev)
   ▼
C# ASP.NET Core backend (backend/)
   │  TF-IDF vectorization + Linear SVM inference (in .NET)
   ▼
models/model_export.json  (exported from models/clickbait_best_model.joblib)
```

## Project structure

- `backend/` - C# ASP.NET Core API (model inference, history SQLite DB, batch CSV, stats).
- `frontend/` - React + TypeScript + Tailwind dashboard UI.
- `models/`
  - `clickbait_best_model.joblib` - original trained scikit-learn model artifact.
  - `model_export.json` - exported model parameters used by the .NET backend.
  - `clickbait_ml_baseline.ipynb` - training/evaluation notebook.
- `data/clickbait_data.csv` - English dataset (32,000 labeled headlines).
- `extension/` - placeholder.
- `start_all_windows.bat` / `start_all_mac_linux.sh` - launch backend + frontend.

## Run (recommended)

### Prerequisites
- **.NET SDK 10+** (backend)
- **Node.js 18+** (frontend)

### Windows
```bat
start_all_windows.bat
```
This starts:
- Backend: `http://localhost:8000` (health: `/health` or `/api/health`)
- Frontend: `http://localhost:5173`

### macOS / Linux
```bash
./start_all_mac_linux.sh
```

## Run manually

### Backend
```bash
cd backend
dotnet restore
dotnet run
```
(or `backend/start_windows.bat`)

### Frontend
```bash
cd frontend
npm install
npm run dev
```
(or `frontend/start_windows.bat`)

> The frontend calls `/api/...` and Vite proxies it to `http://127.0.0.1:8000` during development (see `frontend/vite.config.ts`).

## API (main)

- `GET /api/health` - health/model status
- `POST /api/predict` - predict one headline
  ```json
  { "headline": "You won't believe what happened next!", "save": true }
  ```
- `POST /api/batch/inspect` - inspect uploaded CSV columns/preview
- `POST /api/predict/batch/upload` - batch prediction from CSV
- `GET /api/history?page=1&page_size=10&sort=created_at&order=desc`
- `DELETE /api/history/{id}` / `DELETE /api/history?confirm=true`
- `GET /api/statistics`
- `GET /api/model-info`

Legacy endpoint (still supported): `POST /predict`.

## Backend configuration

`backend/.env` (see `backend/.env.example`):

- `MODEL_PATH` - path to `model_export.json` (default `../models/model_export.json`)
- `DB_PATH` - SQLite DB path for history (default `./app.db`)
- `HOST` / `PORT` - server bind (default `0.0.0.0:8000`)
- `CORS_ORIGINS` - CORS origins (`*` default)
- `XAI_TOP_N` - number of top terms returned

## Notes

- The deployed classifier is the **English** Linear SVM model (TF-IDF 1-2 ngrams). Arabic headlines are not supported by this model.
- The .NET backend reproduces the original model's TF-IDF + Linear SVM inference using the exported JSON parameters (no Python runtime required for serving).

