#!/usr/bin/env bash
# ============================================================
#  Clickbait Headline Detector - full project launcher (macOS / Linux)
#  Starts the backend API and the React frontend.
#  First run installs dependencies automatically in each part.
# ============================================================
set -e
cd "$(dirname "$0")"

echo "Starting the Clickbait Headline Detector (backend + frontend)..."
echo

bash backend/start_mac_linux.sh &
BACKEND_PID=$!

# Give the backend a moment before starting the frontend.
sleep 3

echo
echo "Backend API is starting on http://localhost:8000 (docs: http://localhost:8000/docs)"
echo "React frontend is starting on http://localhost:5173"
echo "Open http://localhost:5173 in your browser once it finishes loading."
echo "(Optional analytics dashboard: bash frontend/dashboard/start_mac_linux.sh)"
echo

bash frontend/user_frontend/start_mac_linux.sh

# Keep the backend alive while the frontend runs; stop it when this exits.
kill "$BACKEND_PID" 2>/dev/null || true
