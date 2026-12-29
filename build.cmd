@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
set "WG_CODE=%errorlevel%"
if not "%WG_CODE%"=="0" (
  echo.
  echo Build failed. Error details: build-error.log
  pause
)
exit /b %WG_CODE%
