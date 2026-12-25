@echo off
rem Opens this project in the Unity Editor. ASCII-only so it works under any console code page.
setlocal
set "PROJ=%~dp0"
if "%PROJ:~-1%"=="\" set "PROJ=%PROJ:~0,-1%"
set "UNITY=D:\Unity\Editors\6000.3.26f1\Editor\Unity.exe"
if defined UNITY_EXE set "UNITY=%UNITY_EXE%"
if not exist "%UNITY%" (
  echo [ERROR] Unity Editor not found: %UNITY%
  echo Set the UNITY_EXE environment variable or edit the UNITY path in this file.
  pause
  exit /b 1
)
set "ELECTRON_RUN_AS_NODE="
start "" "%UNITY%" -projectPath "%PROJ%"
exit /b 0
