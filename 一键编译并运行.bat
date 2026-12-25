@echo off
rem One-click build + launch wrapper. All logic lives in tools\BuildAndRun.ps1.
rem Double-click to build, update the zip, and launch the new Emberline.exe.
rem Optional: -NoRun   (build only)   -UnityExe "C:\path\to\Unity.exe"
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\BuildAndRun.ps1" %*
set "CODE=%ERRORLEVEL%"
if not "%CODE%"=="0" (
  echo.
  echo Build failed. See the messages above.
  pause
)
exit /b %CODE%
