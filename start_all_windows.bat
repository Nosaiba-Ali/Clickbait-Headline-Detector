@echo off
REM ============================================================
REM  Clickbait Headline Detector - full project launcher (Windows)
REM  Starts backend (ASP.NET Core) and frontend (Vite/React).
REM ============================================================
title Clickbait Headline Detector - Launcher
cd /d "%~dp0"

echo Starting Clickbait Headline Detector...
echo.

REM --- Backend (port 8000) ---
netstat -ano | findstr /R /C:":8000 .*LISTENING" >nul 2>nul
if %errorlevel%==0 (
  echo [OK] Backend already running on http://localhost:8000 - skipping.
) else (
  if exist "%~dp0backend\start_windows.bat" (
    echo [START] Backend...
    start "Clickbait API (backend)" cmd /k call "%~dp0backend\start_windows.bat"
  ) else (
    echo [WARN] Backend launcher not found: %~dp0backend\start_windows.bat
  )
)

REM --- Frontend (port 5173) ---
netstat -ano | findstr /R /C:":5173 .*LISTENING" >nul 2>nul
if %errorlevel%==0 (
  echo [OK] Frontend already running on http://localhost:5173 - skipping.
) else (
  if exist "%~dp0frontend\start_windows.bat" (
    echo [START] Frontend...
    start "Clickbait Frontend" cmd /k call "%~dp0frontend\start_windows.bat"
  ) else (
    echo [WARN] Frontend launcher not found: %~dp0frontend\start_windows.bat
  )
)

echo.
echo Backend:  http://localhost:8000  (health: /health)
echo Frontend: http://localhost:5173
echo.
pause
