@echo off
REM ============================================================
REM  Clickbait Headline Detector - full project launcher (Windows)
REM  Starts backend, dashboard, and frontend (once each).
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

REM --- Dashboard (port 8501) ---
netstat -ano | findstr /R /C:":8501 .*LISTENING" >nul 2>nul
if %errorlevel%==0 (
  echo [OK] Dashboard already running on http://localhost:8501 - skipping.
) else (
  if exist "%~dp0frontend\dashboard\start_windows.bat" (
    echo [START] Dashboard...
    start "Clickbait Dashboard" cmd /k call "%~dp0frontend\dashboard\start_windows.bat"
  ) else (
    echo [WARN] Dashboard launcher not found: %~dp0frontend\dashboard\start_windows.bat
  )
)

REM --- Frontend (port 5173) ---
netstat -ano | findstr /R /C:":5173 .*LISTENING" >nul 2>nul
if %errorlevel%==0 (
  echo [OK] Frontend already running on http://localhost:5173 - skipping.
) else (
  if exist "%~dp0frontend\user_frontend\start_windows.bat" (
    echo [START] Frontend...
    start "Clickbait Frontend" cmd /k call "%~dp0frontend\user_frontend\start_windows.bat" --frontend-only
  ) else (
    echo [WARN] Frontend launcher not found: %~dp0frontend\user_frontend\start_windows.bat
  )
)

echo.
echo Services:
echo   Backend:   http://localhost:8000
echo   Dashboard: http://localhost:8501
echo   Frontend:  http://localhost:5173
echo.
echo Wait for all services to load, then open http://localhost:5173
pause
