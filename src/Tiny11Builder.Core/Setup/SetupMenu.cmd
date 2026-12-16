@echo off
rem Tiny11 Builder (fork) - Windows Setup boot menu.
rem Open replacement for the Ghost Spectre WinPE launcher (LaunchBar + Explorer++ + restart prompt).
rem Runs inside boot.wim (WinPE) from winpeshl.ini after wpeinit. Nothing here touches the installed OS.
setlocal EnableExtensions
title Tiny11 Setup menu
set "SETUPEXE=%SYSTEMDRIVE%\setup.exe"
if /i "%~1"=="legacy" set "SETUPEXE=%SYSTEMDRIVE%\sources\setup.exe"
if not exist "%SETUPEXE%" set "SETUPEXE=%SYSTEMDRIVE%\sources\setup.exe"

:menu
cls
echo.
echo  ============================================================
echo    Tiny11 Setup menu
echo  ============================================================
echo.
echo    [1] Install Windows                (default, press Enter)
echo    [2] Command Prompt
echo    [3] Browse files (Notepad open dialog)
echo    [4] Load a storage/network driver (.inf)
echo    [5] Show disks and partitions      (read-only)
echo    [6] DiskPart                       (interactive, careful)
echo    [7] Registry Editor
echo    [8] Restart
echo    [9] Shut down
echo.
set "pick="
set /p "pick=  Choose 1-9: "
if "%pick%"=="" set "pick=1"
if "%pick%"=="1" goto setup
if "%pick%"=="2" goto shell
if "%pick%"=="3" goto files
if "%pick%"=="4" goto driver
if "%pick%"=="5" goto disks
if "%pick%"=="6" goto diskpart
if "%pick%"=="7" goto regedit
if "%pick%"=="8" goto restart
if "%pick%"=="9" goto shutdown
goto menu

:setup
echo  Starting Windows Setup...
start "" /wait "%SETUPEXE%"
goto menu

:shell
echo  Type EXIT to return to this menu.
cmd.exe /k "cd /d %SYSTEMDRIVE%\"
goto menu

:files
echo  Use File ^> Open, set "Files of type" to All Files, then close Notepad to return.
start "" /wait notepad.exe
goto menu

:driver
set "inf="
set /p "inf=  Full path to the driver .inf (for example D:\drivers\iaStorVD.inf): "
if "%inf%"=="" goto menu
if not exist "%inf%" (echo  File not found. & pause & goto menu)
drvload.exe "%inf%"
pause
goto menu

:disks
set "dp=%TEMP%\tiny11-list.txt"
> "%dp%" echo list disk
>> "%dp%" echo list volume
diskpart.exe /s "%dp%"
del /q "%dp%" >nul 2>&1
pause
goto menu

:diskpart
echo  DiskPart changes are immediate. Type EXIT to return.
diskpart.exe
goto menu

:regedit
start "" /wait regedit.exe
goto menu

:restart
set "ok="
set /p "ok=  Restart now? (Y/N): "
if /i not "%ok%"=="Y" goto menu
wpeutil.exe reboot
goto menu

:shutdown
set "ok="
set /p "ok=  Shut down now? (Y/N): "
if /i not "%ok%"=="Y" goto menu
wpeutil.exe shutdown
goto menu
