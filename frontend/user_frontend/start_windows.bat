@echo off
REM ============================================================
REM  Clickbait Headline Detector - frontend launcher
REM  Usage:
REM    start_windows.bat              -> starts backend+dashboard+frontend
REM    start_windows.bat --frontend-only -> starts frontend only
REM ============================================================
cd /d "%~dp0"

if /I "%~1"=="--frontend-only" goto :frontend_only

where node >nul 2>nul
if errorlevel 1 (
  echo Node.js is required. Install Node.js 18 or newer from https://nodejs.org/
  pause
  exit /b 1
)

set "ROOT=%~dp0..\.."
for %%I in ("%ROOT%") do set "ROOT=%%~fI"
set "BACKEND=%ROOT%\backend"
set "DASHBOARD=%ROOT%\frontend\dashboard"
set "FRONTEND=%ROOT%\frontend\user_frontend"

echo Starting Clickbait Headline Detector...
echo.

REM --- Backend (port 8000) ---
netstat -ano | findstr /R /C:":8000 .*LISTENING" >nul 2>nul
if %errorlevel%==0 (
  echo [OK] Backend already running on http://localhost:8000 - skipping.
) else (
  if exist "%BACKEND%\start_windows.bat" (
    echo [START] Backend...
    start "Clickbait API (backend)" cmd /k call "%BACKEND%\start_windows.bat"
  ) else (
    echo [WARN] Backend launcher not found: %BACKEND%\start_windows.bat
  )
)

REM --- Dashboard (port 8501) ---
netstat -ano | findstr /R /C:":8501 .*LISTENING" >nul 2>nul
if %errorlevel%==0 (
  echo [OK] Dashboard already running on http://localhost:8501 - skipping.
) else (
  if exist "%DASHBOARD%\start_windows.bat" (
    echo [START] Dashboard...
    start "Clickbait Dashboard" cmd /k call "%DASHBOARD%\start_windows.bat"
  ) else (
    echo [WARN] Dashboard launcher not found: %DASHBOARD%\start_windows.bat
  )
)

:frontend_only
cd /d "%~dp0"

where node >nul 2>nul
if errorlevel 1 (
  echo Node.js is required. Install Node.js 18 or newer from https://nodejs.org/
  pause
  exit /b 1
)

if not exist node_modules (
  echo Installing frontend dependencies for the first time...
  call npm install
  if errorlevel 1 (
    echo Dependency installation failed. Check your internet connection and try npm install manually.
    pause
    exit /b 1
  )
)

echo.
echo Services:
echo   Backend:   http://localhost:8000
echo   Dashboard: http://localhost:8501
echo   Frontend:  http://localhost:5173
echo.

netstat -ano | findstr /R /C:":5173 .*LISTENING" >nul 2>nul
if %errorlevel%==0 (
  echo [OK] Frontend already running on http://localhost:5173 - skipping npm run dev.
  pause
  exit /b 0
)

call npm run dev
pause
