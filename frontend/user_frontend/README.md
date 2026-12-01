# Clickbait Headline Detector — Frontend

A responsive React + Vite frontend for the **end-user Clickbait Headline Detector application**. This is the product interface used by a reader to submit an English news headline and receive a classification from the trained AI model. It is **not** the AI analytics/admin dashboard.

## Features

- Responsive landing page and headline analyzer.
- Headline input with 500-character counter and sample text buttons.
- Loading, validation, API error, and result states.
- Clear Clickbait / Non-Clickbait result presentation.
- Displays keyword attribution only when it is actually returned by the backend.
- Explains the project's TF-IDF → Linear SVM pipeline.
- Shows the reported 97.41% test-set accuracy and dataset size from the technical brief.
- No fabricated per-headline confidence score.

## Run locally

Requirements: Node.js 18+ and npm.

```bash
npm install
```

Copy `.env.example` to `.env` and set the backend URL:

```env
VITE_API_BASE_URL=http://localhost:8000
VITE_PREDICT_ENDPOINT=/predict
```

Start the frontend:

```bash
npm run dev
```

Vite will print a local URL, normally `http://localhost:5173`.

Create a production build:

```bash
npm run build
```

The production files will be generated in `dist/`.

## Backend integration contract

The frontend sends a JSON `POST` request to:

`{VITE_API_BASE_URL}{VITE_PREDICT_ENDPOINT}`

Request body:

```json
{
  "headline": "Central Bank Announces New Interest Rate Decision"
}
```

Minimum response (either numeric class or textual label is accepted):

```json
{
  "prediction": 0
}
```

or

```json
{
  "label": "Non-Clickbait"
}
```

Recommended response, if the backend's XAI layer can provide keyword attribution:

```json
{
  "prediction": 1,
  "model": "Linear SVM",
  "keywords": [
    { "word": "believe", "impact": "clickbait" },
    { "word": "you", "impact": "clickbait" }
  ]
}
```

Accepted prediction fields: `prediction`, `label`, `class`, `result`, or `predicted_class`.

Accepted attribution fields: `keywords`, `important_words`, `explanation.keywords`, `explanation.important_words`, or `feature_attributions` (array of strings or objects containing `word`, `feature`, `token`, `keyword`, or `term`). The optional impact field can be `clickbait`, `non-clickbait`, `positive`, or `negative`.

The frontend intentionally does **not** display a confidence percentage unless a future implementation explicitly adds a properly defined backend field and UI for it. Linear SVM's decision score is not automatically a calibrated probability.

### CORS

When frontend and backend run on different ports/origins, the backend must allow the frontend origin (for local development, commonly `http://localhost:5173`) through CORS.

## Project structure

```text
clickbait_web_frontend/
├── index.html
├── package.json
├── vite.config.js
├── .env.example
└── src/
    ├── App.jsx
    ├── main.jsx
    ├── styles.css
    └── lib/
        └── api.js
```

## Source-of-truth notes

The 97.41% accuracy, 32,000-headline dataset, TF-IDF unigrams/bigrams, and Linear SVM model are taken from the supplied *Clickbait Headline Detector — AI Technical Brief*. Accuracy refers to the reported held-out test set; it is not a guarantee for every newly submitted headline.
