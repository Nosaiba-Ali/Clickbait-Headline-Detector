# Clickbait-Headline-Detector

An AI-powered system designed to detect and highlight clickbait news headlines in both **Arabic** and **English** using Deep Learning (Transformers), ASP.NET Core Web API, and a Chrome Browser Extension.

---

## Project Architecture & Workflow

1. **Data Pipeline:**
   - **English Dataset:** Pre-classified clickbait and non-clickbait headlines (Kaggle).
   - **Arabic Dataset:** News headlines from SANAD Dataset + translated clickbait data for balance.
   - **Text Preprocessing:** Cleaning, tokenization, and formatting.

2. **Model Training (Dual-Model System):**
   - **Arabic Model:** Fine-tuned AraBERT / MarBERT model on Google Colab (GPU).
   - **English Model:** Fine-tuned RoBERTa / DistilBERT model.
   - Evaluation using Accuracy, Precision, and F1-Score metrics.

3. **Backend & API Layer:**
   - Built with **ASP.NET Core Web API**.
   - Includes a **Language Router** to automatically direct incoming requests (Arabic vs. English) to the corresponding model endpoint.

4. **Client Interface & Extension:**
   - **Chrome Extension:** Scans news headlines on loaded web pages in real-time (DOM Scraping) and flags/highlights clickbait items.
   - **Dashboard:** Displays user statistics and site summary scores.

---

##  **Tech Stack & Tools**

- **Machine Learning / NLP:** Python, Hugging Face Transformers, PyTorch, AraBERT, RoBERTa, Pandas, Google Colab.
- **Backend:** C#, ASP.NET Core Web API.
- **Frontend / Extension:** JavaScript, HTML/CSS, Web Extension APIs.
- **Version Control:** Git & GitHub.

---

##  **Team & Roles Breakdown**

- **Data & Machine Learning:** Dataset collection, preprocessing, and model fine-tuning.
- **Backend Developer:** ASP.NET Core Web API & Language Router implementation.
- **Frontend / Extension Developer:** Chrome Extension DOM manipulation & User Dashboard.

  ---
  
## **Project Proposal:**
1. In English:
   [Click here to view the full Proposal Document](https://drive.google.com/file/d/1afhgF_CT_0Q4tWs9HTZvfqNrrn_oAQGO/view?usp=drive_link)
2. In Arabic:
   [Click here to view the full Proposal Document](https://drive.google.com/file/d/16NG3haGtLiKEPGvg7jO2AiGEZS-E825E/view?usp=sharing)
