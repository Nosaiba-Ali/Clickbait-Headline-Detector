Place your real project files in this folder:

1) clickbait_best_model.joblib
   Your trained Linear SVM + TF-IDF bundle. The app supports common layouts:
   - sklearn Pipeline
   - dict containing model/classifier and vectorizer/tfidf
   - tuple/list containing a predictor and a vectorizer

2) clickbait_dataset.csv (or dataset.csv)
   Original dataset. The app tries to detect a headline column named headline/title/text
   and a label column named label/target/class/is_clickbait/category.

3) model_metrics.csv
   Optional. Columns: model, accuracy, precision, recall, f1_score.
   The included file contains the values stated in the supplied technical brief.
   Replace it with your exported experiment results when available.

4) test_predictions.csv
   Optional. Columns: y_true, y_pred. Used to calculate a real confusion matrix.
   Values may be 1/0 or Clickbait/Non-Clickbait.

Important:
- The dashboard's baseline numbers come from the technical brief, not from re-running training.
- The confusion matrix is not guessed. It appears only when test predictions are provided.
- Only load trusted .joblib files because joblib/pickle artifacts can execute code when loaded.
