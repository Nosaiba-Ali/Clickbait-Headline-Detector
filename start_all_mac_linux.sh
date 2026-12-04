#!/usr/bin/env bash
# ============================================================
#  Clickbait Headline Detector - full project launcher (macOS / Linux)
#  Starts backend (ASP.NET Core) and frontend (Vite/React).
# ============================================================
set -e
cd "$(dirname "$0")"

echo "Starting Clickbait Headline Detector (backend + frontend)..."
echo

bash backend/start_mac_linux.sh &
BACKEND_PID=$!

# Give the backend a moment before starting the frontend.
sleep 3

echo
echo "Backend:  http://localhost:8000 (health: /health)"
echo "Frontend: http://localhost:5173"
echo

bash frontend/start_mac_linux.sh

# Keep the backend alive while the frontend runs; stop it when this exits.
kill "$BACKEND_PID" 2>/dev/null || true
