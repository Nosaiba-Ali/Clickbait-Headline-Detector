const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL || 'http://localhost:8000').replace(/\/$/, '');
const PREDICT_ENDPOINT = import.meta.env.VITE_PREDICT_ENDPOINT || '/predict';

function toClickbaitLabel(value) {
  if (value === 1 || value === true) return 'clickbait';
  if (value === 0 || value === false) return 'non-clickbait';

  const normalized = String(value ?? '').trim().toLowerCase().replace(/[_\s]+/g, '-');
  if (['1', 'clickbait', 'click-bait', 'true', 'yes'].includes(normalized)) return 'clickbait';
  if (['0', 'non-clickbait', 'not-clickbait', 'nonclickbait', 'false', 'no'].includes(normalized)) return 'non-clickbait';
  return null;
}

function readKeywords(payload) {
  const candidates = [
    payload?.keywords,
    payload?.important_words,
    payload?.explanation?.keywords,
    payload?.explanation?.important_words,
    payload?.feature_attributions,
    payload?.explanation?.feature_attributions,
  ];
  const source = candidates.find((item) => Array.isArray(item));
  if (!source) return [];

  return source
    .map((item) => {
      if (typeof item === 'string') return { word: item, impact: 'neutral', weight: null };
      if (!item || typeof item !== 'object') return null;
      const word = item.word ?? item.feature ?? item.token ?? item.keyword ?? item.term;
      if (!word) return null;
      return {
        word: String(word),
        impact: String(item.impact ?? item.direction ?? 'neutral').toLowerCase(),
        weight: Number.isFinite(Number(item.weight ?? item.value ?? item.score))
          ? Number(item.weight ?? item.value ?? item.score)
          : null,
      };
    })
    .filter(Boolean)
    .slice(0, 8);
}

export function normalizePrediction(payload) {
  const rawLabel = payload?.prediction ?? payload?.label ?? payload?.class ?? payload?.result ?? payload?.predicted_class;
  const label = toClickbaitLabel(rawLabel);
  if (!label) {
    throw new Error('The API response did not include a recognized prediction. Expected 1/0 or Clickbait/Non-Clickbait.');
  }

  return {
    label,
    raw: payload,
    model: payload?.model ?? payload?.model_name ?? 'Linear SVM',
    keywords: readKeywords(payload),
  };
}

export async function analyzeHeadline(headline) {
  const url = `${API_BASE_URL}${PREDICT_ENDPOINT.startsWith('/') ? '' : '/'}${PREDICT_ENDPOINT}`;
  let response;

  try {
    response = await fetch(url, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ headline }),
    });
  } catch {
    throw new Error(`Could not reach the backend at ${url}. Make sure the API is running and the URL is correct.`);
  }

  const contentType = response.headers.get('content-type') || '';
  const body = contentType.includes('application/json')
    ? await response.json()
    : { detail: await response.text() };

  if (!response.ok) {
    const message = body?.detail ?? body?.message ?? body?.error ?? `API request failed (${response.status}).`;
    throw new Error(typeof message === 'string' ? message : JSON.stringify(message));
  }

  return normalizePrediction(body);
}

export const apiConfig = { baseUrl: API_BASE_URL, endpoint: PREDICT_ENDPOINT };
