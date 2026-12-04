#!/usr/bin/env bash
# ============================================================
#  Clickbait Frontend - local launcher (macOS / Linux)
# ============================================================
set -e
cd "$(dirname "$0")"

echo "Starting ClickGuard frontend..."
echo

if ! command -v node >/dev/null 2>&1; then
  echo "[ERROR] Node.js not found. Install Node.js 18+ from https://nodejs.org"
  exit 1
fi

if [ ! -d "node_modules" ]; then
  echo "[SETUP] Installing frontend dependencies..."
  npm install
fi

echo
echo "Frontend: http://localhost:5173"
echo "(Backend should be running on http://localhost:8000)"
echo
npm run dev
