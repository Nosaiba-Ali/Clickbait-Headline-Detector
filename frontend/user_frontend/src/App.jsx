import { useMemo, useState } from 'react';
import { analyzeHeadline, apiConfig } from './lib/api.js';

const examples = [
  {
    type: 'Curiosity-led example',
    headline: "You Won't Believe What Happened After the Final Whistle",
    tone: 'orange',
  },
  {
    type: 'Straight-news example',
    headline: 'Central Bank Announces New Interest Rate Decision',
    tone: 'blue',
  },
];

function Icon({ name, size = 20, strokeWidth = 1.8, className = '' }) {
  const common = {
    width: size,
    height: size,
    viewBox: '0 0 24 24',
    fill: 'none',
    stroke: 'currentColor',
    strokeWidth,
    strokeLinecap: 'round',
    strokeLinejoin: 'round',
    className,
    'aria-hidden': true,
  };
  const paths = {
    arrow: <><path d="M5 12h14"/><path d="m12 5 7 7-7 7"/></>,
    arrowUp: <><path d="M7 17 17 7"/><path d="M7 7h10v10"/></>,
    check: <path d="m5 12 4 4L19 6"/>,
    chevron: <path d="m9 18 6-6-6-6"/>,
    clock: <><circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/></>,
    close: <><path d="m18 6-12 12"/><path d="m6 6 12 12"/></>,
    file: <><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><path d="M14 2v6h6M8 13h8M8 17h6"/></>,
    info: <><circle cx="12" cy="12" r="9"/><path d="M12 11v5M12 7h.01"/></>,
    layers: <><path d="m12 3 9 5-9 5-9-5 9-5Z"/><path d="m3 12 9 5 9-5M3 16l9 5 9-5"/></>,
    scan: <><path d="M4 8V5a1 1 0 0 1 1-1h3M16 4h3a1 1 0 0 1 1 1v3M20 16v3a1 1 0 0 1-1 1h-3M8 20H5a1 1 0 0 1-1-1v-3"/><path d="M8 12h8M12 8v8"/></>,
    search: <><circle cx="10.8" cy="10.8" r="6.8"/><path d="m16 16 4.5 4.5"/></>,
    shield: <><path d="M12 22s8-4 8-11V5l-8-3-8 3v6c0 7 8 11 8 11Z"/><path d="m9 12 2 2 4-4"/></>,
    spark: <><path d="m12 3 1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8L12 3Z"/><path d="m19 16 .8 2.2L22 19l-2.2.8L19 22l-.8-2.2L16 19l2.2-.8L19 16Z"/></>,
    target: <><circle cx="12" cy="12" r="9"/><circle cx="12" cy="12" r="5"/><circle cx="12" cy="12" r="1"/></>,
    warning: <><path d="m10.3 3.9-8 14A2 2 0 0 0 4 21h16a2 2 0 0 0 1.7-3.1l-8-14a2 2 0 0 0-3.4 0Z"/><path d="M12 9v4M12 17h.01"/></>,
    zap: <path d="m13 2-3 8H5l6 12 3-8h5L13 2Z"/>,
  };
  return <svg {...common}>{paths[name] || paths.spark}</svg>;
}

function BrandMark() {
  return (
    <a className="brand" href="#top" aria-label="Clickbait home">
      <span className="brand-mark"><span /><span /><span /></span>
      <span className="brand-word">clickbait<span>.</span></span>
    </a>
  );
}

function getImpactClass(impact) {
  const value = String(impact || '').toLowerCase();
  if (value.includes('clickbait') || value === 'positive' || value === '1') return 'signal-clickbait';
  if (value.includes('non') || value.includes('not-clickbait') || value === 'negative' || value === '0') return 'signal-clean';
  return 'signal-neutral';
}

function App() {
  const [headline, setHeadline] = useState('');
  const [result, setResult] = useState(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const remaining = useMemo(() => Math.max(0, 500 - headline.length), [headline]);

  function handleChange(event) {
    setHeadline(event.target.value.slice(0, 500));
    if (result) setResult(null);
    if (error) setError('');
  }

  function chooseExample(value) {
    setHeadline(value);
    setResult(null);
    setError('');
    document.getElementById('headline-input')?.focus();
  }

  async function handleAnalyze(event) {
    event.preventDefault();
    const cleaned = headline.trim();
    if (!cleaned) {
      setError('Enter a headline first, then run the analysis.');
      return;
    }
    if (cleaned.length < 8) {
      setError('Add a little more context. The headline should be at least 8 characters.');
      return;
    }
    setLoading(true);
    setError('');
    setResult(null);
    try {
      const prediction = await analyzeHeadline(cleaned);
      setResult(prediction);
    } catch (err) {
      setError(err.message || 'Something went wrong while analyzing this headline.');
    } finally {
      setLoading(false);
    }
  }

  const isClickbait = result?.label === 'clickbait';
  const resultTitle = isClickbait ? 'Clickbait detected' : 'Looks like a standard headline';
  const resultDescription = isClickbait
    ? 'The model classified this headline as clickbait based on patterns learned from the training data.'
    : 'The model classified this headline as non-clickbait based on patterns learned from the training data.';

  return (
    <div className="site-shell" id="top">
      <div className="announcement-bar">
        <span className="announcement-dot" />
        <span>Headline clarity, powered by machine learning</span>
        <span className="announcement-divider">·</span>
        <a href="#how-it-works">See how it works <Icon name="arrowUp" size={13} /></a>
      </div>

      <header className="site-header">
        <div className="header-inner container">
          <BrandMark />
          <nav className="main-nav" aria-label="Main navigation">
            <a href="#analyzer">Analyzer</a>
            <a href="#how-it-works">How it works</a>
            <a href="#model">Our model</a>
          </nav>
          <a className="header-cta" href="#analyzer">Analyze a headline <Icon name="arrowUp" size={15} /></a>
        </div>
      </header>

      <main>
        <section className="hero-section container">
          <div className="hero-copy">
            <div className="eyebrow"><span className="eyebrow-icon"><Icon name="spark" size={14} /></span> THE HEADLINE REALITY CHECK</div>
            <h1>Not every headline<br />deserves <span>the click.</span></h1>
            <p className="hero-description">Spot the difference between a compelling headline and clickbait. Paste an English news headline and let our AI model take a closer look.</p>
            <div className="hero-proof">
              <div className="proof-avatars" aria-hidden="true"><span>AI</span><span>ML</span><span>✓</span></div>
              <div><strong>Built on language patterns</strong><small>TF-IDF features · Linear SVM classifier</small></div>
            </div>
          </div>
          <div className="hero-visual" aria-label="Illustration of a headline being analyzed">
            <div className="visual-orbit orbit-one" />
            <div className="visual-orbit orbit-two" />
            <div className="visual-card visual-card-back"><span className="visual-mini-label">HEADLINE SIGNAL</span><div className="skeleton-line long"/><div className="skeleton-line medium"/><div className="skeleton-line short"/></div>
            <div className="visual-card visual-card-main">
              <div className="visual-card-top"><span className="visual-tag"><span className="tiny-dot"/> SAMPLE ANALYSIS</span><span className="visual-menu">•••</span></div>
              <p className="visual-headline">“The one thing you need to know before tomorrow…”</p>
              <div className="visual-divider" />
              <div className="visual-result-row"><span className="visual-result-icon"><Icon name="scan" size={17} /></span><div><strong>Pattern detected</strong><small>Curiosity-led phrasing</small></div><span className="visual-arrow"><Icon name="arrowUp" size={15}/></span></div>
            </div>
            <div className="visual-float visual-float-top"><span className="float-icon"><Icon name="target" size={16}/></span><span><strong>Text analysis</strong><small>In seconds</small></span></div>
            <div className="visual-float visual-float-bottom"><span className="float-check"><Icon name="check" size={17}/></span><span><strong>Two clear outcomes</strong><small>Clickbait or non-clickbait</small></span></div>
            <div className="visual-spark spark-a">✳</div><div className="visual-spark spark-b">✧</div>
          </div>
        </section>

        <section className="analyzer-wrap container" id="analyzer">
          <div className="analyzer-card">
            <div className="analyzer-heading">
              <div><div className="section-kicker">START YOUR ANALYSIS</div><h2>Put the headline to the test.</h2><p>Enter one English news headline below. Our classifier will assess its language patterns.</p></div>
              <div className="analyzer-heading-icon"><Icon name="scan" size={23}/></div>
            </div>
            <form onSubmit={handleAnalyze}>
              <label className="input-label" htmlFor="headline-input">YOUR HEADLINE <span>ENGLISH ONLY</span></label>
              <div className={`textarea-shell ${error ? 'has-error' : ''}`}>
                <textarea id="headline-input" value={headline} onChange={handleChange} placeholder="Paste or type a news headline here…" maxLength={500} rows={4} aria-describedby="input-helper" />
                <div className="textarea-footer"><span id="input-helper"><Icon name="file" size={14}/> One headline at a time</span><span className={remaining < 50 ? 'count count-warning' : 'count'}>{headline.length}/500</span></div>
              </div>
              <div className="form-bottom">
                <div className="privacy-note"><Icon name="shield" size={15}/> Your text is sent to the analysis API for classification.</div>
                <button className="analyze-button" type="submit" disabled={loading || !headline.trim()}>
                  {loading ? <><span className="button-spinner"/> Analyzing headline</> : <>Analyze headline <Icon name="arrow" size={17}/></>}
                </button>
              </div>
            </form>

            {error && <div className="message-box error-box" role="alert"><Icon name="warning" size={18}/><div><strong>Analysis couldn't be completed</strong><p>{error}</p><small>API: {apiConfig.baseUrl}{apiConfig.endpoint}</small></div></div>}

            {result && (
              <section className={`result-panel ${isClickbait ? 'result-clickbait' : 'result-clean'}`} aria-live="polite">
                <div className="result-topline"><span className="result-overline"><Icon name="spark" size={14}/> ANALYSIS COMPLETE</span><span className="result-model">{result.model}</span></div>
                <div className="result-main">
                  <div className="result-symbol"><Icon name={isClickbait ? 'warning' : 'check'} size={23}/></div>
                  <div className="result-copy"><h3>{resultTitle}</h3><p>{resultDescription}</p></div>
                  <span className="result-label">{isClickbait ? 'CLICKBAIT' : 'NON-CLICKBAIT'}</span>
                </div>
                <div className="result-divider" />
                <div className="signals-heading"><div><strong>Words & signals</strong><small>Feature cues returned by the model's explanation layer</small></div><span className="signals-count">{result.keywords.length ? `${result.keywords.length} signals` : 'No signals returned'}</span></div>
                {result.keywords.length > 0 ? (
                  <div className="signal-list">{result.keywords.map((item, index) => <span className={`signal-chip ${getImpactClass(item.impact)}`} key={`${item.word}-${index}`}>{item.word}</span>)}</div>
                ) : (
                  <p className="no-signals">The classifier returned a prediction, but the API did not return keyword attribution for this result.</p>
                )}
                <p className="result-footnote"><Icon name="info" size={14}/> This is an automated classification, not a fact-check or a judgment about the article's accuracy.</p>
              </section>
            )}

            <div className="examples-row"><span className="examples-label">NEED A STARTING POINT?</span>{examples.map((item) => <button className={`example-button example-${item.tone}`} key={item.type} type="button" onClick={() => chooseExample(item.headline)}><span>{item.type}</span><Icon name="arrowUp" size={13}/></button>)}</div>
          </div>
        </section>

        <section className="trust-strip container" aria-label="Model facts">
          <div className="trust-item"><span className="trust-icon"><Icon name="target" size={19}/></span><div><strong>97.41%</strong><small>Test-set accuracy</small></div></div>
          <div className="trust-separator" />
          <div className="trust-item"><span className="trust-icon"><Icon name="layers" size={19}/></span><div><strong>32,000</strong><small>Annotated headlines</small></div></div>
          <div className="trust-separator" />
          <div className="trust-item"><span className="trust-icon"><Icon name="zap" size={19}/></span><div><strong>Linear SVM</strong><small>Selected best model</small></div></div>
        </section>

        <section className="how-section" id="how-it-works">
          <div className="container">
            <div className="section-intro"><div className="section-kicker">BEHIND THE RESULT</div><h2>Simple on the surface.<br/><span>Smart under the hood.</span></h2><p>Each headline passes through a focused machine-learning pipeline before a prediction is returned.</p></div>
            <div className="steps-grid">
              <article className="step-card"><span className="step-number">01</span><div className="step-icon"><Icon name="file" size={22}/></div><h3>Headline input</h3><p>Your headline is normalized by the text preprocessing pipeline. Unnecessary URLs and whitespace are cleaned.</p><span className="step-foot">TEXT PREPROCESSING</span></article>
              <article className="step-card step-card-featured"><span className="step-number">02</span><div className="step-icon"><Icon name="layers" size={22}/></div><h3>Language features</h3><p>TF-IDF converts the headline into numerical features using unigrams and bigrams.</p><span className="step-foot">TF-IDF VECTORIZATION</span></article>
              <article className="step-card"><span className="step-number">03</span><div className="step-icon"><Icon name="spark" size={22}/></div><h3>AI classification</h3><p>The selected Linear SVM classifier predicts one of two classes: clickbait or non-clickbait.</p><span className="step-foot">LINEAR SVM MODEL</span></article>
            </div>
          </div>
        </section>

        <section className="model-section container" id="model">
          <div className="model-copy"><div className="section-kicker">THE MODEL BEHIND THE TOOL</div><h2>Trained to recognize<br/><span>the patterns that pull you in.</span></h2><p>We evaluated four classical machine-learning classifiers on a held-out test set. Linear Support Vector Machine achieved the strongest overall result in the project evaluation.</p><div className="model-meta"><div><small>FEATURE EXTRACTION</small><strong>TF-IDF · Uni + Bigrams</strong></div><div><small>TRAIN / TEST SPLIT</small><strong>80% / 20%</strong></div></div></div>
          <div className="model-score-card"><div className="score-card-top"><span>BEST MODEL PERFORMANCE</span><span className="score-dot"/></div><div className="score-number">97<span>.41</span><small>%</small></div><div className="score-label">Linear SVM · Accuracy</div><div className="score-rule"><span/></div><div className="score-bottom"><span><Icon name="check" size={14}/> Evaluated on unseen test data</span><span>6,400 headlines</span></div></div>
        </section>

        <section className="closing-cta container"><div className="closing-icon"><Icon name="spark" size={21}/></div><div><h2>Read beyond the headline.</h2><p>Run an analysis and see what the language is telling you.</p></div><a href="#analyzer" className="closing-button">Try the analyzer <Icon name="arrow" size={16}/></a></section>
      </main>

      <footer className="site-footer"><div className="container footer-inner"><BrandMark /><p>Helping readers look at headlines a little closer.</p><span>© {new Date().getFullYear()} Clickbait Headline Detector</span></div><div className="container footer-note">Model performance reflects the project's reported test-set evaluation. Predictions on new headlines may differ.</div></footer>
    </div>
  );
}

export default App;
