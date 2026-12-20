@echo off
rem @@TOOLBOX@@ launcher.
rem Same launch design as Ghost Toolbox (cmd /C ...\run.ghost.cmd am_admin), but in a visible folder:
rem   %ProgramFiles%\@@TOOLBOX@@\Toolbox.cmd  ->  Toolbox.ps1 (readable PowerShell, next to this file).
rem Checks whether already elevated first; otherwise asks UAC to restart elevated.
rem Extra arguments are passed to Toolbox.ps1, for example:  Toolbox.cmd -Action defender-status
setlocal
set "PS_EXE=%WINDIR%\System32\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%PS_EXE%" set "PS_EXE=powershell.exe"
if /i "%~1"=="am_admin" goto elevated
fltmc >nul 2>&1
if %errorlevel%==0 goto run_direct
set "T11_SELF=%~f0"
set "T11_ARGS=%*"
"%PS_EXE%" -NoProfile -ExecutionPolicy Bypass -Command "$q = [char]34; try { Start-Process -FilePath $env:ComSpec -ArgumentList ('/c ' + $q + $q + $env:T11_SELF + $q + ' am_admin ' + $env:T11_ARGS + $q) -Verb RunAs -ErrorAction Stop } catch { Write-Host ('Could not elevate: ' + $_.Exception.Message) -ForegroundColor Red; exit 1 }"
if errorlevel 1 (
    echo.
    echo Could not start @@TOOLBOX@@ as administrator. Right-click Toolbox.cmd and choose Run as administrator.
    pause
)
exit /b

:elevated
shift
:run_direct
set "T11_REST="
:collect
if "%~1"=="" goto run
set "T11_REST=%T11_REST% %1"
shift
goto collect

:run
title @@TOOLBOX@@
"%PS_EXE%" -NoProfile -ExecutionPolicy Bypass -File "%~dp0Toolbox.ps1"%T11_REST%
if errorlevel 1 pause
