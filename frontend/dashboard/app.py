from __future__ import annotations

import json
import os
import re
import warnings
from collections import Counter
from pathlib import Path
from typing import Any
from urllib import error, request

import numpy as np
import pandas as pd
import plotly.express as px
import plotly.graph_objects as go
import streamlit as st

try:
    import joblib
except Exception:  # Keep the analytics dashboard usable without the model dependency.
    joblib = None


# -----------------------------------------------------------------------------
# Clickbait Headline Detector - AI Analytics Dashboard
# Put project artifacts in ./data (see README.md).
# -----------------------------------------------------------------------------
ROOT = Path(__file__).resolve().parent
DATA_DIR = ROOT / "data"
DEFAULT_MODEL_PATH = DATA_DIR / "clickbait_best_model.joblib"
# Also look in the repository's shared artifacts folders so the dashboard
# connects to the real model/dataset without copying large files around.
MODEL_PATH_CANDIDATES = [
    DEFAULT_MODEL_PATH,
    ROOT.parent.parent / "models" / "clickbait_best_model.joblib",
]
DEFAULT_DATASET_CANDIDATES = [
    DATA_DIR / "clickbait_dataset.csv",
    DATA_DIR / "dataset.csv",
    ROOT / "clickbait_dataset.csv",
    ROOT / "dataset.csv",
    ROOT.parent.parent / "data" / "clickbait_data.csv",
]
DEFAULT_METRICS_PATH = DATA_DIR / "model_metrics.csv"
DEFAULT_PREDICTIONS_PATH = DATA_DIR / "test_predictions.csv"

REPORT_METRICS = pd.DataFrame(
    [
        {"model": "Linear SVM", "accuracy": 97.41, "precision": 97.55, "recall": 97.25, "f1_score": 97.40},
        {"model": "Multinomial Naive Bayes", "accuracy": 96.89, "precision": 96.92, "recall": 96.85, "f1_score": 96.88},
        {"model": "Logistic Regression", "accuracy": 96.77, "precision": 97.10, "recall": 96.41, "f1_score": 96.75},
        {"model": "Random Forest Classifier", "accuracy": 95.94, "precision": 96.20, "recall": 95.65, "f1_score": 95.92},
    ]
)

st.set_page_config(
    page_title="Clickbait AI | Analytics Dashboard",
    page_icon="🧠",
    layout="wide",
    initial_sidebar_state="expanded",
)

st.markdown(
    """
    <style>
      @import url('https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700;800&display=swap');
      html, body, [class*="css"] { font-family: Inter, sans-serif; }
      .stApp { background: #0b1220; color: #e8eef8; }
      [data-testid="stSidebar"] { background: #101a2b; border-right: 1px solid #22314a; }
      [data-testid="stHeader"] { background: rgba(11,18,32,0.85); }
      .block-container { padding-top: 1.6rem; padding-bottom: 2.5rem; max-width: 1500px; }
      .hero { padding: 1.25rem 1.4rem; border: 1px solid #263752; border-radius: 18px;
              background: linear-gradient(120deg, #14233b 0%, #111b2d 58%, #12283b 100%); margin-bottom: 1rem; }
      .hero-kicker { color: #80b7ff; font-size: .76rem; font-weight: 700; letter-spacing: .13em; text-transform: uppercase; }
      .hero-title { color: #f5f8ff; font-size: 1.8rem; line-height: 1.2; font-weight: 800; margin: .35rem 0; }
      .hero-sub { color: #aab9cf; font-size: .94rem; }
      .section-note { color: #9babc2; font-size: .85rem; margin-top: -.35rem; }
      div[data-testid="stMetric"] { background: #121e31; border: 1px solid #263752; padding: 1rem 1rem .85rem;
          border-radius: 14px; }
      div[data-testid="stMetricLabel"] { color: #9fb0c8; }
      div[data-testid="stMetricValue"] { color: #f4f7ff; }
      div[data-testid="stDataFrame"] { border: 1px solid #263752; border-radius: 12px; overflow: hidden; }
      .info-card { border: 1px solid #263752; background: #121e31; border-radius: 14px; padding: 1rem 1.1rem; }
      .info-label { color: #91a5c2; font-size: .78rem; text-transform: uppercase; letter-spacing: .08em; }
      .info-value { color: #eff5ff; font-size: 1.12rem; font-weight: 700; margin-top: .3rem; }
      .small-muted { color: #8fa1bb; font-size: .8rem; }
      .stButton > button { border-radius: 10px; }
      hr { border-color: #263752; }
    </style>
    """,
    unsafe_allow_html=True,
)


def hero(title: str, subtitle: str, kicker: str = "AI MODEL ANALYTICS") -> None:
    st.markdown(
        f"<div class='hero'><div class='hero-kicker'>{kicker}</div>"
        f"<div class='hero-title'>{title}</div><div class='hero-sub'>{subtitle}</div></div>",
        unsafe_allow_html=True,
    )


def find_dataset_path() -> Path | None:
    for path in DEFAULT_DATASET_CANDIDATES:
        if path.exists():
            return path
    return None


def find_model_path() -> Path:
    for path in MODEL_PATH_CANDIDATES:
        if path.exists():
            return path
    return DEFAULT_MODEL_PATH


def detect_column(columns: list[str], candidates: list[str]) -> str | None:
    normalized = {str(c).strip().lower(): str(c) for c in columns}
    for candidate in candidates:
        if candidate in normalized:
            return normalized[candidate]
    for original in columns:
        lowered = str(original).strip().lower()
        if any(candidate in lowered for candidate in candidates):
            return str(original)
    return None


def normalize_label(value: Any) -> str | None:
    if pd.isna(value):
        return None
    text = str(value).strip().lower()
    if text in {"1", "1.0", "true", "clickbait", "yes", "bait"}:
        return "Clickbait"
    if text in {"0", "0.0", "false", "non-clickbait", "non clickbait", "not clickbait", "no", "legitimate", "normal"}:
        return "Non-Clickbait"
    return str(value)


def load_dataset(uploaded_file=None) -> tuple[pd.DataFrame | None, str | None]:
    try:
        if uploaded_file is not None:
            df = pd.read_csv(uploaded_file)
            return df, f"Uploaded file: {uploaded_file.name}"
        path = find_dataset_path()
        if path:
            try:
                source = str(path.relative_to(ROOT))
            except ValueError:
                try:
                    source = str(path.relative_to(ROOT.parent.parent))
                except ValueError:
                    source = str(path)
            return pd.read_csv(path), source
    except Exception as exc:
        st.warning(f"Could not read dataset: {exc}")
    return None, None


def load_metrics(uploaded_file=None) -> tuple[pd.DataFrame, str]:
    try:
        if uploaded_file is not None:
            df = pd.read_csv(uploaded_file)
            source = f"Uploaded file: {uploaded_file.name}"
        elif DEFAULT_METRICS_PATH.exists():
            df = pd.read_csv(DEFAULT_METRICS_PATH)
            source = "data/model_metrics.csv"
        else:
            return REPORT_METRICS.copy(), "Technical brief (reported evaluation results)"

        rename_map = {}
        for col in df.columns:
            key = str(col).strip().lower().replace(" ", "_").replace("-", "_")
            if key in {"model", "model_name", "classifier", "algorithm"}:
                rename_map[col] = "model"
            elif key in {"accuracy", "precision", "recall", "f1", "f1_score", "f1score"}:
                rename_map[col] = "f1_score" if key in {"f1", "f1score"} else key
        df = df.rename(columns=rename_map)
        required = ["model", "accuracy", "precision", "recall", "f1_score"]
        if not all(c in df.columns for c in required):
            st.warning("Metrics CSV needs columns: model, accuracy, precision, recall, f1_score. Using figures from the technical brief.")
            return REPORT_METRICS.copy(), "Technical brief (fallback)"
        df = df[required].copy()
        for col in required[1:]:
            df[col] = pd.to_numeric(df[col], errors="coerce")
            # Accept either percentages (97.4) or fractions (0.974).
            if df[col].dropna().max() <= 1.0:
                df[col] = df[col] * 100
        df = df.dropna(subset=required)
        return (df, source) if not df.empty else (REPORT_METRICS.copy(), "Technical brief (fallback)")
    except Exception as exc:
        st.warning(f"Could not load metrics: {exc}. Using figures from the technical brief.")
        return REPORT_METRICS.copy(), "Technical brief (fallback)"


def load_predictions(uploaded_file=None) -> tuple[pd.DataFrame | None, str | None]:
    try:
        if uploaded_file is not None:
            df = pd.read_csv(uploaded_file)
            return df, f"Uploaded file: {uploaded_file.name}"
        if DEFAULT_PREDICTIONS_PATH.exists():
            return pd.read_csv(DEFAULT_PREDICTIONS_PATH), "data/test_predictions.csv"
    except Exception as exc:
        st.warning(f"Could not read predictions file: {exc}")
    return None, None


def load_model() -> tuple[Any | None, str]:
    if joblib is None:
        return None, "joblib is not installed"
    model_path = find_model_path()
    if not model_path.exists():
        return None, "Model file not found"
    try:
        return joblib.load(model_path), "Loaded successfully"
    except Exception as exc:
        return None, f"Load failed: {exc}"


def unpack_model_artifact(artifact: Any) -> tuple[Any | None, Any | None, Any | None]:
    """Return (predictor, vectorizer, raw estimator) for common bundle layouts."""
    predictor, vectorizer, estimator = None, None, None
    if artifact is None:
        return predictor, vectorizer, estimator

    if isinstance(artifact, dict):
        for key in ("pipeline", "model", "classifier", "clf", "svm", "best_model"):
            candidate = artifact.get(key)
            if candidate is not None and hasattr(candidate, "predict"):
                predictor = candidate
                break
        for key in ("vectorizer", "tfidf", "tfidf_vectorizer", "feature_extractor"):
            candidate = artifact.get(key)
            if candidate is not None and hasattr(candidate, "transform"):
                vectorizer = candidate
                break
        estimator = predictor
    elif isinstance(artifact, (tuple, list)) and len(artifact) >= 2:
        for item in artifact:
            if hasattr(item, "transform") and hasattr(item, "fit"):
                vectorizer = item
            if hasattr(item, "predict"):
                predictor = item
        estimator = predictor
    else:
        if hasattr(artifact, "predict"):
            predictor = artifact
            estimator = artifact

    # If this is an sklearn Pipeline, identify the vectorizer and final estimator.
    if predictor is not None and hasattr(predictor, "named_steps"):
        steps = list(predictor.named_steps.values())
        for step in steps:
            if hasattr(step, "get_feature_names_out") or (hasattr(step, "transform") and hasattr(step, "vocabulary_")):
                vectorizer = step
        if steps:
            estimator = steps[-1]
    return predictor, vectorizer, estimator


def get_feature_names(vectorizer: Any) -> np.ndarray | None:
    if vectorizer is None:
        return None
    try:
        return np.asarray(vectorizer.get_feature_names_out())
    except Exception:
        try:
            vocab = vectorizer.vocabulary_
            return np.asarray([term for term, _ in sorted(vocab.items(), key=lambda x: x[1])])
        except Exception:
            return None


def top_linear_features(artifact: Any) -> tuple[pd.DataFrame | None, pd.DataFrame | None, str]:
    predictor, vectorizer, estimator = unpack_model_artifact(artifact)
    # For a pipeline, the estimator's coefficients correspond to the vectorizer output.
    if estimator is None or not hasattr(estimator, "coef_"):
        return None, None, "The loaded artifact does not expose linear coefficients."
    names = get_feature_names(vectorizer)
    if names is None:
        try:
            names = np.asarray(predictor[:-1].get_feature_names_out())
        except Exception:
            return None, None, "Could not read TF-IDF feature names from the saved artifact."
    coef = np.asarray(estimator.coef_)
    if coef.ndim == 2:
        weights = coef[0]
    else:
        weights = coef
    if len(names) != len(weights):
        return None, None, "Feature-name count does not match coefficient count."

    # In binary sklearn classifiers, positive weights point toward classes_[1].
    classes = getattr(estimator, "classes_", getattr(predictor, "classes_", None))
    positive_is_clickbait = True
    if classes is not None and len(classes) == 2:
        positive_is_clickbait = normalize_label(classes[1]) == "Clickbait"
    if not positive_is_clickbait:
        weights = -weights

    frame = pd.DataFrame({"feature": names.astype(str), "weight": weights.astype(float)})
    clickbait = frame.nlargest(15, "weight").sort_values("weight")
    non_clickbait = frame.nsmallest(15, "weight").assign(weight=lambda x: x["weight"].abs()).sort_values("weight")
    return clickbait, non_clickbait, "Feature weights extracted from the saved linear model."


def theme_plot(fig: go.Figure, height: int = 340) -> go.Figure:
    fig.update_layout(
        height=height,
        paper_bgcolor="rgba(0,0,0,0)",
        plot_bgcolor="rgba(0,0,0,0)",
        font=dict(color="#dce7f7", family="Inter, sans-serif"),
        margin=dict(l=15, r=15, t=35, b=15),
        legend=dict(bgcolor="rgba(0,0,0,0)"),
    )
    fig.update_xaxes(gridcolor="#263752", zerolinecolor="#263752")
    fig.update_yaxes(gridcolor="#263752", zerolinecolor="#263752")
    return fig


def page_header(title: str, sub: str) -> None:
    st.markdown(f"## {title}")
    st.markdown(f"<div class='section-note'>{sub}</div>", unsafe_allow_html=True)


def call_backend_predict(api_base_url: str, headline: str, timeout: int = 15) -> dict[str, Any]:
    url = f"{api_base_url.rstrip('/')}/predict"
    payload = json.dumps({"headline": headline}).encode("utf-8")
    req = request.Request(url, data=payload, headers={"Content-Type": "application/json"}, method="POST")
    try:
        with request.urlopen(req, timeout=timeout) as resp:
            body = resp.read().decode("utf-8", errors="replace")
            return {"ok": True, "status": resp.status, "data": json.loads(body)}
    except error.HTTPError as exc:
        detail = exc.read().decode("utf-8", errors="replace")
        try:
            parsed = json.loads(detail)
            detail = parsed.get("detail", detail)
        except Exception:
            pass
        return {"ok": False, "status": exc.code, "error": str(detail)}
    except Exception as exc:
        return {"ok": False, "status": None, "error": str(exc)}


def check_backend_health(api_base_url: str, timeout: int = 5) -> dict[str, Any]:
    url = f"{api_base_url.rstrip('/')}/health"
    req = request.Request(url, method="GET")
    try:
        with request.urlopen(req, timeout=timeout) as resp:
            body = resp.read().decode("utf-8", errors="replace")
            return {"ok": True, "status": resp.status, "data": json.loads(body)}
    except Exception as exc:
        return {"ok": False, "status": None, "error": str(exc)}


# Sidebar and shared inputs
with st.sidebar:
    st.markdown("# 🧠 Clickbait AI")
    st.caption("Model Analytics Dashboard")
    page = st.radio(
        "NAVIGATION",
        ["Overview", "Live Analyzer", "Model Evaluation", "Dataset Explorer", "Feature Insights", "Model Details"],
        label_visibility="visible",
    )
    st.divider()
    st.markdown("**Backend / model status**")
    api_base_url = st.text_input("Backend API URL", value=os.getenv("BACKEND_API_URL", "http://localhost:8000"), help="FastAPI backend serving /predict")
    health = check_backend_health(api_base_url)
    model_artifact, model_status = load_model()
    if health.get("ok"):
        hdata = health.get("data", {})
        if hdata.get("model_loaded"):
            st.write("🟢 Backend connected")
            st.caption(f"{hdata.get('model_name', 'Model')} · {api_base_url}")
        else:
            st.write("🟡 Backend reachable, model not loaded")
            st.caption(hdata.get("error", "Model unavailable"))
    else:
        st.write("🔴 Backend not reachable")
        st.caption(str(health.get("error", "Connection failed"))[:160])
    if model_artifact is not None:
        st.caption(f"Local artifact: {find_model_path().name}")
    st.divider()
    st.markdown("**Dataset status**")
    ds_path = find_dataset_path()
    if ds_path is not None:
        st.write("🟢 Dataset found")
        st.caption(str(ds_path))
    else:
        st.write("🟡 Dataset not found")
    st.divider()
    st.caption("Baseline figures come from the technical brief. Connect the backend for live predictions.")

metrics, metrics_source = load_metrics()
dataset_path = find_dataset_path()
dataset, dataset_source = load_dataset()
predictions, predictions_source = load_predictions()

# Resolve dataset columns and normalized labels.
headline_col = detect_column(list(dataset.columns), ["headline", "title", "text", "news_headline"]) if dataset is not None else None
label_col = detect_column(list(dataset.columns), ["label", "target", "class", "is_clickbait", "clickbait", "category"]) if dataset is not None else None
if dataset is not None and label_col:
    dataset = dataset.copy()
    dataset["_class_name"] = dataset[label_col].map(normalize_label)

# Resolve prediction columns for a confusion matrix.
true_col = detect_column(list(predictions.columns), ["y_true", "true", "actual", "actual_label"]) if predictions is not None else None
pred_col = detect_column(list(predictions.columns), ["y_pred", "pred", "prediction", "predicted", "predicted_label"]) if predictions is not None else None


if page == "Overview":
    hero("Model Overview", "A high-level view of the Clickbait Headline Detector model, evaluation results, and dataset.")
    best = metrics.sort_values("accuracy", ascending=False).iloc[0]
    total_samples = len(dataset) if dataset is not None else 32000
    class_count = dataset["_class_name"].value_counts() if dataset is not None and "_class_name" in dataset else None
    clickbait_count = int(class_count.get("Clickbait", 16000)) if class_count is not None else 16000
    non_count = int(class_count.get("Non-Clickbait", 16000)) if class_count is not None else 16000
    if dataset is not None:
        train_count = int(round(total_samples * 0.8))
        test_count = total_samples - train_count
    else:
        train_count, test_count = 25600, 6400

    c1, c2, c3, c4 = st.columns(4)
    c1.metric("Best model accuracy", f"{best['accuracy']:.2f}%", str(best["model"]))
    c2.metric("Dataset headlines", f"{total_samples:,}", "Loaded dataset" if dataset is not None else "From technical brief")
    c3.metric("Clickbait headlines", f"{clickbait_count:,}")
    c4.metric("Non-clickbait headlines", f"{non_count:,}")

    left, right = st.columns([1.35, 1])
    with left:
        st.markdown("### Model comparison")
        plot_df = metrics.sort_values("accuracy", ascending=True)
        fig = px.bar(plot_df, x="accuracy", y="model", orientation="h", text=plot_df["accuracy"].map(lambda x: f"{x:.2f}%"),
                     labels={"accuracy": "Accuracy (%)", "model": ""},)
        fig.update_traces(marker_color="#3b82f6", textposition="outside", cliponaxis=False)
        fig.update_xaxes(range=[0, 105])
        st.plotly_chart(theme_plot(fig, 360), width='stretch')
    with right:
        st.markdown("### Dataset balance")
        dist = pd.DataFrame({"Class": ["Clickbait", "Non-Clickbait"], "Headlines": [clickbait_count, non_count]})
        fig = px.pie(dist, names="Class", values="Headlines", hole=0.65,
                     color="Class", color_discrete_map={"Clickbait": "#f59e0b", "Non-Clickbait": "#38bdf8"})
        fig.update_traces(textposition="inside", textinfo="percent+label")
        st.plotly_chart(theme_plot(fig, 360), width='stretch')

    st.markdown("### Experiment snapshot")
    s1, s2, s3 = st.columns(3)
    s1.metric("Training split", f"{train_count:,}", "80%" if dataset is None else "Estimated 80/20 split")
    s2.metric("Testing split", f"{test_count:,}", "20%" if dataset is None else "Estimated 80/20 split")
    s3.metric("Models evaluated", f"{metrics['model'].nunique()}")
    st.caption(f"Metrics source: {metrics_source}. Dataset source: {dataset_source or 'No dataset file found; report figures are shown.'}")
    if dataset is not None:
        st.success(f"Loaded dataset: {len(dataset):,} rows from {dataset_source}")
    else:
        st.warning("Dataset not loaded - showing fallback report numbers. Check data/clickbait_data.csv or upload a CSV in Dataset Explorer.")
    st.info("Use the Live Analyzer page to test the deployed model through the backend API, or the separate React frontend for the end-user experience.")


elif page == "Live Analyzer":
    hero("Live Analyzer", "Test a headline against the deployed model through the FastAPI backend.", kicker="LIVE MODEL TEST")

    backend_ok = health.get("ok") and bool(health.get("data", {}).get("model_loaded"))
    status_col1, status_col2, status_col3 = st.columns(3)
    status_col1.metric("Backend", "Connected" if health.get("ok") else "Offline")
    status_col2.metric("Model", health.get("data", {}).get("model_name", "Unknown") if health.get("ok") else "Unavailable")
    status_col3.metric("Endpoint", f"{api_base_url.rstrip('/')}/predict")

    if not health.get("ok"):
        st.warning(
            "The backend API is not reachable. Start it first (`cd backend` then `start_windows.bat` or `python -m uvicorn main:app --host 0.0.0.0 --port 8000`), then refresh this page."
        )
    elif not backend_ok:
        st.warning(f"Backend is reachable but the model is not loaded: {health.get('data', {}).get('error', 'unknown error')}")

    with st.form("live_analyzer_form", clear_on_submit=False):
        headline_input = st.text_area(
            "Headline",
            placeholder="Paste an English news headline here...",
            max_chars=500,
            height=110,
        )
        submitted = st.form_submit_button("Analyze headline", type="primary", disabled=not backend_ok)

    if submitted:
        cleaned = (headline_input or "").strip()
        if len(cleaned) < 8:
            st.error("Please enter a headline with at least 8 characters.")
        else:
            with st.spinner("Calling backend /predict..."):
                result = call_backend_predict(api_base_url, cleaned)
            if not result.get("ok"):
                st.error(f"Prediction failed: {result.get('error', 'Unknown error')}")
            else:
                payload = result["data"]
                label = str(payload.get("label", "")).strip()
                is_clickbait = int(payload.get("prediction", -1)) == 1 or label.lower() == "clickbait"
                conf = payload.get("confidence")
                m1, m2, m3 = st.columns(3)
                m1.metric("Prediction", label or ("Clickbait" if is_clickbait else "Non-Clickbait"))
                m2.metric("Confidence", f"{float(conf):.2f}%" if isinstance(conf, (int, float)) else "N/A")
                m3.metric("Model", str(payload.get("model", "Unknown")))

                if is_clickbait:
                    st.error("This headline was classified as **Clickbait**.")
                else:
                    st.success("This headline was classified as **Non-Clickbait**.")

                keywords = payload.get("keywords") or []
                if isinstance(keywords, list) and keywords:
                    st.markdown("#### Top keyword signals")
                    kw_rows = []
                    for kw in keywords:
                        if isinstance(kw, dict):
                            kw_rows.append({
                                "word": kw.get("word", ""),
                                "impact": kw.get("impact", ""),
                                "weight": kw.get("weight", ""),
                            })
                    if kw_rows:
                        st.dataframe(pd.DataFrame(kw_rows), width='stretch', hide_index=True)
                with st.expander("Raw API response"):
                    st.json(payload)


elif page == "Model Evaluation":
    hero("Model Evaluation", "Compare the four classifiers using the reported classification metrics.")
    st.markdown("### Evaluation metrics")
    display = metrics.copy()
    for col in ["accuracy", "precision", "recall", "f1_score"]:
        display[col] = display[col].map(lambda x: f"{x:.2f}%")
    display = display.rename(columns={"model": "Model", "accuracy": "Accuracy", "precision": "Precision", "recall": "Recall", "f1_score": "F1-Score"})
    st.dataframe(display, width='stretch', hide_index=True)
    st.caption(f"Source: {metrics_source}.")

    st.markdown("### Metric comparison")
    long_metrics = metrics.melt(id_vars="model", value_vars=["accuracy", "precision", "recall", "f1_score"],
                                var_name="Metric", value_name="Score")
    long_metrics["Metric"] = long_metrics["Metric"].map({"accuracy": "Accuracy", "precision": "Precision", "recall": "Recall", "f1_score": "F1-Score"})
    fig = px.bar(long_metrics, x="model", y="Score", color="Metric", barmode="group",
                 labels={"model": "", "Score": "Score (%)"},
                 color_discrete_sequence=["#60a5fa", "#34d399", "#fbbf24", "#c084fc"])
    fig.update_yaxes(range=[90, 100])
    st.plotly_chart(theme_plot(fig, 430), width='stretch')

    st.markdown("### Confusion matrix")
    if predictions is not None and true_col and pred_col:
        actual = predictions[true_col].map(normalize_label)
        predicted = predictions[pred_col].map(normalize_label)
        labels = ["Non-Clickbait", "Clickbait"]
        cm = np.zeros((2, 2), dtype=int)
        for a, p in zip(actual, predicted):
            if a in labels and p in labels:
                cm[labels.index(a), labels.index(p)] += 1
        fig = px.imshow(cm, text_auto=True, x=["Predicted Non-Clickbait", "Predicted Clickbait"],
                        y=["Actual Non-Clickbait", "Actual Clickbait"], color_continuous_scale="Blues",
                        labels=dict(x="Prediction", y="Actual", color="Samples"))
        st.plotly_chart(theme_plot(fig, 390), width='stretch')
        st.caption(f"Confusion matrix calculated from {predictions_source}.")
    else:
        st.warning("No test prediction file found. The technical brief does not contain all four confusion-matrix cells, so they are not fabricated.")
        st.code("data/test_predictions.csv\nRequired columns: y_true, y_pred", language="text")


elif page == "Dataset Explorer":
    hero("Dataset Explorer", "Inspect headline data, class balance, and text characteristics.")
    uploaded_dataset = st.file_uploader("Upload dataset CSV for this session", type=["csv"], key="dataset_upload")
    if uploaded_dataset is not None:
        dataset, dataset_source = load_dataset(uploaded_dataset)
        headline_col = detect_column(list(dataset.columns), ["headline", "title", "text", "news_headline"])
        label_col = detect_column(list(dataset.columns), ["label", "target", "class", "is_clickbait", "clickbait", "category"])
        if label_col:
            dataset = dataset.copy()
            dataset["_class_name"] = dataset[label_col].map(normalize_label)

    if dataset is None:
        st.warning("Dataset CSV not found. Add your original CSV to data/clickbait_dataset.csv or upload it above.")
        st.markdown("### Dataset profile from the technical brief")
        a, b, c = st.columns(3)
        a.metric("Total headlines", "32,000")
        b.metric("Clickbait", "16,000")
        c.metric("Non-clickbait", "16,000")
        st.caption("These are the dataset totals reported in the supplied technical brief, not a fresh scan of the CSV.")
    else:
        a, b, c = st.columns(3)
        a.metric("Rows", f"{len(dataset):,}")
        a.metric("Columns", f"{len(dataset.columns):,}")
        a.metric("Duplicate rows", f"{int(dataset.duplicated().sum()):,}")
        if label_col:
            counts = dataset["_class_name"].value_counts(dropna=False).rename_axis("Class").reset_index(name="Headlines")
            st.markdown("### Class distribution")
            fig = px.bar(counts, x="Class", y="Headlines", color="Class", text="Headlines",
                         color_discrete_map={"Clickbait": "#f59e0b", "Non-Clickbait": "#38bdf8"})
            st.plotly_chart(theme_plot(fig, 320), width='stretch')
        else:
            st.warning("Couldn't identify the label column. Use a column named label, target, class, or is_clickbait.")
        if headline_col:
            text_series = dataset[headline_col].fillna("").astype(str)
            lengths = text_series.str.split().str.len()
            st.markdown("### Headline text statistics")
            a, b, c = st.columns(3)
            a.metric("Average words", f"{lengths.mean():.1f}")
            b.metric("Median words", f"{lengths.median():.0f}")
            c.metric("Empty headlines", f"{int((text_series.str.strip() == '').sum()):,}")
            fig = px.histogram(pd.DataFrame({"Word count": lengths}), x="Word count", nbins=30,
                               labels={"Word count": "Words per headline"})
            fig.update_traces(marker_color="#60a5fa")
            st.plotly_chart(theme_plot(fig, 300), width='stretch')
        else:
            st.warning("Couldn't identify the headline text column. Use a column named headline, title, or text.")
        st.markdown("### Data preview")
        st.dataframe(dataset.drop(columns=["_class_name"], errors="ignore").head(15), width='stretch')
        st.caption(f"Dataset source: {dataset_source}")


elif page == "Feature Insights":
    hero("Feature Insights", "Understand which text features are associated with each class.")
    clickbait_features, non_features, feature_status = top_linear_features(model_artifact)
    if clickbait_features is not None and non_features is not None:
        left, right = st.columns(2)
        with left:
            st.markdown("### Strongest Clickbait-associated features")
            fig = px.bar(clickbait_features, x="weight", y="feature", orientation="h", labels={"weight": "Model weight", "feature": ""})
            fig.update_traces(marker_color="#f59e0b")
            st.plotly_chart(theme_plot(fig, 440), width='stretch')
        with right:
            st.markdown("### Strongest Non-Clickbait-associated features")
            fig = px.bar(non_features, x="weight", y="feature", orientation="h", labels={"weight": "Absolute model weight", "feature": ""})
            fig.update_traces(marker_color="#38bdf8")
            st.plotly_chart(theme_plot(fig, 440), width='stretch')
        st.caption(feature_status)
        st.info("These are linear model coefficient signals, not a guaranteed explanation for every individual prediction.")
    else:
        st.warning(feature_status)
        st.markdown("### Examples documented in the technical brief")
        left, right = st.columns(2)
        with left:
            st.markdown("**Clickbait-associated examples**")
            st.write(["you", "these", "your", "why"])
        with right:
            st.markdown("**Non-Clickbait-associated examples**")
            st.write(["announces", "wins", "says", "launches"])
        st.caption("The brief mentions these examples but does not provide their numeric coefficient rankings. Add the trained Linear SVM artifact to show actual model weights.")


elif page == "Model Details":
    hero("Model Details", "Technical configuration, preprocessing workflow, and artifact availability.")
    predictor, vectorizer, estimator = unpack_model_artifact(model_artifact)
    left, right = st.columns([1.1, 1])
    with left:
        st.markdown("### Model configuration")
        details = pd.DataFrame(
            [
                ("Task", "Binary text classification"),
                ("Language", "English"),
                ("Best model", "Linear Support Vector Machine"),
                ("Feature extraction", "TF-IDF"),
                ("N-grams", "Unigrams and Bigrams"),
                ("Training / Test split", "80% / 20%"),
                ("Training samples", "25,600"),
                ("Testing samples", "6,400"),
                ("Dataset size", "32,000"),
                ("Artifact filename", "clickbait_best_model.joblib"),
            ], columns=["Property", "Value"]
        )
        st.dataframe(details, hide_index=True, width='stretch')
    with right:
        st.markdown("### Local artifact status")
        st.markdown(f"<div class='info-card'><div class='info-label'>Model file</div><div class='info-value'>{'Available' if model_artifact is not None else 'Not found'}</div><div class='small-muted'>{find_model_path()}</div></div>", unsafe_allow_html=True)
        st.write("")
        st.markdown(f"<div class='info-card'><div class='info-label'>Loader status</div><div class='info-value'>{model_status}</div></div>", unsafe_allow_html=True)
        if model_artifact is not None:
            st.write("")
            st.markdown("**Detected components**")
            st.write({
                "predictor": type(predictor).__name__ if predictor is not None else "Not detected",
                "vectorizer": type(vectorizer).__name__ if vectorizer is not None else "Not detected separately / may be inside pipeline",
                "estimator": type(estimator).__name__ if estimator is not None else "Not detected",
            })

    st.markdown("### Processing pipeline")
    steps = [
        ("01", "Load dataset", "32,000 annotated English headlines"),
        ("02", "Preprocessing", "Lowercase, strip URLs and extra whitespace, remove empty and duplicate entries; preserve digits, ? and !"),
        ("03", "TF-IDF", "Unigrams and bigrams; fit on training data only"),
        ("04", "Model training", "Four supervised classifiers evaluated"),
        ("05", "Model selection", "Linear SVM selected with 97.41% accuracy and 97.40% F1-score"),
        ("06", "Serialization", "Model and TF-IDF vectorizer saved in clickbait_best_model.joblib"),
    ]
    for number, title, description in steps:
        st.markdown(
            f"<div class='info-card' style='display:flex;gap:1rem;align-items:flex-start;margin:.45rem 0;'>"
            f"<div style='color:#60a5fa;font-weight:800;font-size:1.1rem'>{number}</div>"
            f"<div><b>{title}</b><div class='small-muted'>{description}</div></div></div>",
            unsafe_allow_html=True,
        )
    st.caption("Project configuration and values are based on the supplied one-page technical brief. Actual loaded-artifact details are detected from the local file.")


st.markdown("<hr><div class='small-muted'>Clickbait Headline Detector · AI Analytics Dashboard · Local project build</div>", unsafe_allow_html=True)
