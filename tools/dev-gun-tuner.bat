@echo off
setlocal
for %%I in ("%~dp0..") do set "ROOT=%%~fI"
set "EXE=%ROOT%\Build\Windows\Emberline.exe"
if not exist "%EXE%" (
  echo [Tuner] Emberline.exe not found. Run the one-click build first.
  pause
  exit /b 1
)
start "" "%EXE%" -dev gunsmith-tune -screen-fullscreen 0 -screen-width 1600 -screen-height 900
endlocal
