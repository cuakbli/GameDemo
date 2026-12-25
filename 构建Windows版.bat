@echo off
rem Build only (also updates Build\Emberline_Windows_x64.zip).
rem For build + launch use the one-click script: 一键编译并运行.bat
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\BuildAndRun.ps1" -NoRun %*
set "CODE=%ERRORLEVEL%"
echo.
pause
exit /b %CODE%
