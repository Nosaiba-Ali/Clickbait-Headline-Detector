# Clickbait-Headline-Detector

An AI-powered system that detects clickbait news headlines in **English** using
a TF-IDF + Linear SVM machine-learning pipeline, a **C# ASP.NET Core backend**, and a
**React web frontend**. A Streamlit analytics dashboard visualizes the model.

---

## Project Architecture & Workflow

```
Browser (React frontend)
   │  POST /predict  {"headline": "..."}
   ▼
C# ASP.NET Core backend (backend/)
   │  TF-IDF vectorization + Linear SVM prediction (from exported model JSON)
   ▼
models/model_export.json  (exported from models/clickbait_best_model.joblib)
```

1. **AI / Data layer** (`data/`, `models/`):
   - English dataset: `data/clickbait_data.csv` (32,000 annotated headlines).
   - Training notebook: `models/clickbait_ml_baseline.ipynb`
     (cleaning → TF-IDF unigrams+bigrams → 4 classifiers → Linear SVM selected).
   - Saved artifact: `models/clickbait_best_model.joblib`.
   - Exported for .NET: `models/model_export.json` (same model parameters).
2. **Backend API** (`backend/`, C# ASP.NET Core):
   - ASP.NET Core minimal API on `http://localhost:8000`.
   - `/predict` endpoint with input validation, CORS, a language router
     (Arabic-dominant text is rejected because this build serves the English
     model), and per-headline keyword attribution (XAI).
   - Health check at `http://localhost:8000/health`.
3. **Frontend** (`frontend/user_frontend/`):
   - React + Vite app on `http://localhost:5173` — paste a headline, get the
     Clickbait / Non-Clickbait result with the strongest keyword signals.
4. **Dashboard** (`frontend/dashboard/`):
   - Streamlit analytics dashboard (metrics, dataset explorer, feature
     insights, model details) on `http://localhost:8501`.
5. **Chrome Extension** (`extension/`): planned component (DOM scraping of
   news pages); placeholder folder in this build.

---

## Tech Stack

- **Machine Learning:** Python, scikit-learn (TF-IDF + LinearSVC), joblib.
- **Backend:** C#, ASP.NET Core minimal API (.NET 10).
- **Frontend:** React 18, Vite, plain CSS.
- **Dashboard:** Streamlit, Plotly, Pandas.

---

## Quick Start — run the whole project

Requirements: **.NET SDK 10+** (backend), **Node.js 18+** (frontend), and **Python 3.10+** (dashboard, optional).

### Option A — one launcher script

**Windows:** double-click `start_all_windows.bat`.

**macOS / Linux:**

```bash
./start_all_mac_linux.sh
```

### Option B — run each part in its own terminal

**1. Backend API** (port `8000`):

```bat
cd backend
start_windows.bat
```

(macOS/Linux: `cd backend && ./start_mac_linux.sh`)

**2. Frontend** (port `5173`):

```bat
cd frontend\user_frontend
npm install        (first time only)
npm run dev
```

**3. Dashboard** (port `8501`, optional):

```bat
cd frontend\dashboard
start_windows.bat
```

(macOS/Linux: `cd frontend/dashboard && ./start_mac_linux.sh`)

Then open **http://localhost:5173** in the browser and analyze a headline.

> First runs take a few minutes because each part creates its own virtual
> environment / installs dependencies.

---

## API contract (backend ↔ frontend)

```http
POST http://localhost:8000/predict
Content-Type: application/json

{ "headline": "You won't believe what happened next!" }
```

```json
{
  "prediction": 1,
  "label": "Clickbait",
  "model": "Linear SVM",
  "confidence": 83.48,
  "keywords": [
    { "word": "you",  "impact": "clickbait", "weight": 0.371234 },
    { "word": "what", "impact": "clickbait", "weight": 0.298112 }
  ],
  "headline": "You won't believe what happened next!",
  "language": "en"
}
```

Full details (validation, errors, configuration) are in
[`backend/README.md`](backend/README.md).

---

## Project structure

```text
Clickbait-Headline-Detector-main/
├── backend/                    # C# ASP.NET Core backend
│   ├── Program.cs              # API app, routes, CORS, validation
│   ├── Services/ModelService.cs# model loading + prediction + XAI keywords
│   ├── Models/ApiModels.cs     # request/response models
│   ├── ClickbaitBackend.csproj
│   ├── .env.example            # optional configuration
│   ├── start_windows.bat / start_mac_linux.sh
│   └── README.md
├── models/                     # AI artifacts
│   ├── clickbait_best_model.joblib
│   ├── model_export.json       # exported model for .NET backend
│   └── clickbait_ml_baseline.ipynb
├── data/
│   └── clickbait_data.csv      # 32,000 annotated headlines
├── frontend/
│   ├── user_frontend/          # React + Vite end-user app (port 5173)
│   └── dashboard/              # Streamlit analytics dashboard (port 8501)
├── extension/                  # Chrome extension (placeholder)
├── start_all_windows.bat       # runs backend + dashboard + frontend
├── start_all_mac_linux.sh
└── README.md
```

---

## Troubleshooting

| Problem | Fix |
|---|---|
| Frontend: *"Could not reach the backend"* | Start the backend first and keep it running on port `8000`. Check `frontend/user_frontend/.env` (`VITE_API_BASE_URL`). |
| Backend `/health` says `degraded` | The exported model was not found. It must be at `models/model_export.json` (default) or set `MODEL_PATH` in `backend/.env`. |
| Port `8000` already in use | Stop the other process, or change `PORT` in `backend/.env` **and** update `VITE_API_BASE_URL` in the frontend `.env`. |
| `dotnet` not found | Install .NET SDK 10+ from https://dotnet.microsoft.com/download and reopen the terminal. |
| Dashboard shows "Model not connected" | Start the C# backend and make sure `Backend API URL` in the dashboard sidebar points to `http://localhost:8000`. |
| Browser CORS error | Set `CORS_ORIGINS=http://localhost:5173` in `backend/.env` and restart the backend. |

---

## Team & Roles Breakdown

- **Data & Machine Learning:** Dataset collection, preprocessing, and model training.
- **Backend Developer:** C# ASP.NET Core API, model serving, language router, XAI keywords.
- **Frontend / Extension Developer:** React web app, Chrome Extension DOM scanning, Streamlit dashboard.

---

## Project Proposal

1. In English:
   [Click here to view the full Proposal Document](https://drive.google.com/file/d/1dyZzSDo9d9h30vaCN01Q86fNtixmP9fk/view?usp=sharing)
2. In Arabic:
   [Click here to view the full Proposal Document](https://drive.google.com/file/d/1qN82Lmbo7vf43EExV8SLq8_1NPRGRBzw/view?usp=drive_link)
