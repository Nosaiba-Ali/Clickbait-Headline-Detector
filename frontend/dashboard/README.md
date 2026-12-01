# Clickbait Headline Detector — AI Analytics Dashboard

A standalone Streamlit dashboard for the AI/model-analysis part of the project. It is separate from the end-user Web Application that the other team is building.

## 1. Run locally

Install Python 3.10 or newer, then open a terminal in this folder and run:

```bash
python -m venv .venv
```

Activate the environment:

**Windows (PowerShell)**

```powershell
.venv\Scripts\Activate.ps1
```

**macOS / Linux**

```bash
source .venv/bin/activate
```

Install dependencies and start the dashboard:

```bash
pip install -r requirements.txt
streamlit run app.py
```

Streamlit will print a local URL (usually `http://localhost:8501`). Open it in your browser.

## 2. What is included

- **Overview:** headline counts, split, best accuracy, dataset distribution, model comparison.
- **Model Evaluation:** Accuracy, Precision, Recall, F1-Score comparison and a confusion matrix when test predictions are supplied.
- **Dataset Explorer:** inspect the CSV, class distribution, headline lengths, duplicates, and sample rows.
- **Feature Insights:** extract positive/negative feature weights from a compatible linear SVM artifact; otherwise show the example terms documented in the technical brief.
- **Model Details:** model configuration, preprocessing pipeline, and local artifact status.

## 3. Connect the real project files

Copy the files into the `data/` folder:

| File | Purpose |
|---|---|
| `clickbait_best_model.joblib` | Saved Linear SVM + TF-IDF artifact |
| `clickbait_dataset.csv` | Original labeled headlines dataset |
| `model_metrics.csv` | Optional exported results for all four models |
| `test_predictions.csv` | Optional test labels and predictions for a real confusion matrix |

The included `data/model_metrics.csv` reproduces the metrics stated in the supplied technical brief. Replace it with the actual exported metrics if your training notebook has newer/re-run results.

### Expected CSV formats

`model_metrics.csv`:

```csv
model,accuracy,precision,recall,f1_score
Linear SVM,97.41,97.55,97.25,97.40
```

Metrics may be given as percentages (97.41) or fractions (0.9741).

`test_predictions.csv`:

```csv
y_true,y_pred
0,0
1,1
1,0
```

For the dataset, the app detects common text columns (`headline`, `title`, `text`) and label columns (`label`, `target`, `class`, `is_clickbait`, `category`).

## 4. Important boundaries

- This is the **AI Analytics Dashboard**, not the end-user website.
- The **Live Analyzer** page calls the FastAPI backend (`/predict`) to test the deployed model. Set `BACKEND_API_URL` or change the URL in the sidebar if the backend is not on `http://localhost:8000`.
- The separate React Web Application also calls the same backend; the dashboard and frontend share one model-serving API.
- The supplied technical brief reports 32,000 headlines, a stratified 80/20 split, and Linear SVM accuracy of 97.41%. The dashboard labels these as report-based values until actual data/artifacts are connected.
- A confusion matrix is intentionally not generated from partial numbers. Provide `test_predictions.csv` to calculate it.
- Only load trusted `.joblib` files, because serialized Python artifacts can execute code when loaded.

## 5. Troubleshooting

- If `streamlit` is not found, activate the virtual environment and rerun `pip install -r requirements.txt`.
- If the dashboard starts but says the model is not connected, place `clickbait_best_model.joblib` inside `data/`.
- If your model artifact uses a custom object layout, adjust `unpack_model_artifact()` in `app.py` to match the exact keys/tuple order used during serialization.
