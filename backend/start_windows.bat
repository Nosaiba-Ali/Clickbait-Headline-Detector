@echo off
REM ============================================================
REM  Clickbait Headline Detector - Backend API launcher (Windows)
REM  ASP.NET Core backend serving the exported Linear SVM model.
REM ============================================================
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET SDK is required. Install from https://dotnet.microsoft.com/download
  pause
  exit /b 1
)

if not exist ".env" (
  if exist ".env.example" copy /Y ".env.example" ".env" >nul
)

echo Restoring and starting backend (ASP.NET Core)...
echo.
dotnet run --project .\ClickbaitBackend.csproj
pause
