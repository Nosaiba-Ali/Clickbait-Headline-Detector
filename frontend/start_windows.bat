@echo off
REM ============================================================
REM  Clickbait Frontend - local launcher (Windows)
REM ============================================================
title ClickGuard Frontend
cd /d "%~dp0"

echo Starting ClickGuard frontend...
echo.

where node >nul 2>nul
if %errorlevel% neq 0 (
  echo [ERROR] Node.js not found. Install Node.js 18+ from https://nodejs.org
  pause
  exit /b 1
)

if not exist "node_modules" (
  echo [SETUP] Installing frontend dependencies...
  call npm install
  if %errorlevel% neq 0 (
    echo [ERROR] npm install failed.
    pause
    exit /b 1
  )
)

echo.
echo Frontend: http://localhost:5173
echo (Backend should be running on http://localhost:8000)
echo.
call npm run dev
