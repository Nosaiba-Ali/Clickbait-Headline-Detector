#!/usr/bin/env bash
# ============================================================
#  Clickbait Headline Detector - React frontend launcher (macOS / Linux)
#  Installs dependencies on first run and starts the Vite dev server.
# ============================================================
set -e
cd "$(dirname "$0")"

if ! command -v node >/dev/null 2>&1; then
  echo "Node.js 18+ is required. Install it from https://nodejs.org/"
  exit 1
fi

if [ ! -d "node_modules" ]; then
  echo "Installing frontend dependencies for the first time..."
  npm install
fi

echo "Starting the React frontend on http://localhost:5173 ..."
exec npm run dev
