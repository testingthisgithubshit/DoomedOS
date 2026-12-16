@echo off
rem Tiny11 Toolbox launcher.
rem Same launch design as Ghost Toolbox (cmd /C ...\run.ghost.cmd am_admin), but in a visible folder:
rem   %ProgramFiles%\Tiny11 Toolbox\Toolbox.cmd  ->  Toolbox.ps1 (readable PowerShell, next to this file).
rem Without the am_admin marker the launcher asks UAC to restart itself elevated, then exits.
rem Extra arguments are passed to Toolbox.ps1, for example:  Toolbox.cmd -Action defender-status
setlocal
if /i "%~1"=="am_admin" goto elevated
set "T11_SELF=%~f0"
set "T11_ARGS=%*"
powershell.exe -NoProfile -Command "$q = [char]34; Start-Process -FilePath $env:ComSpec -ArgumentList ('/c ' + $q + $q + $env:T11_SELF + $q + ' am_admin ' + $env:T11_ARGS + $q) -Verb RunAs"
exit /b

:elevated
shift
set "T11_REST="
:collect
if "%~1"=="" goto run
set "T11_REST=%T11_REST% %1"
shift
goto collect

:run
title Tiny11 Toolbox
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Toolbox.ps1"%T11_REST%
if errorlevel 1 pause
